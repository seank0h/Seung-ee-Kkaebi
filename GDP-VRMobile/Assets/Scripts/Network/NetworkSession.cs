using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;

namespace SeungeeKkaebi.Network
{
    public enum SessionState
    {
        Connecting,
        Connected,
        Closed,
    }

    public delegate void SessionDataHandler(PlayerInfo sender, byte message, PacketReader payload);

    /// <summary>
    /// One room. The host owns the player list and relays every game message to the other players, so clients
    /// only ever talk to the host. Everything runs inside <see cref="Update"/>; there are no threads.
    /// Heartbeats and timeouts are handled by Unity Transport.
    /// </summary>
    public sealed class NetworkSession : IDisposable
    {
        public const ushort ProtocolVersion = 1;
        public const byte HostId = 0;
        public const ushort DefaultPort = 47778;

        // Loading the village blocks the main thread for seconds, which must not count as a disconnect.
        private const int DisconnectTimeoutMs = 15000;
        private const int ConnectTimeoutMs = 500;
        private const int MaxConnectAttempts = 12;
        private const double HelloTimeout = 5;
        private const double RejectLinger = 0.5;
        private const int MaxPendingReliable = 2048;

        private enum Packet : byte
        {
            Hello = 1,
            Welcome = 2,
            Reject = 3,
            PlayerJoined = 4,
            PlayerLeft = 5,
            Data = 6,
        }

        private sealed class Peer
        {
            public NetworkConnection Connection;
            public PlayerInfo Info;
            public bool Joined;
            /// <summary>Closed when reached, unless the peer has joined by then.</summary>
            public double Deadline;
            public bool Rejected;
            public readonly Queue<byte[]> Pending = new Queue<byte[]>();
        }

        private readonly List<Peer> peers = new List<Peer>();
        private readonly List<PlayerInfo> players = new List<PlayerInfo>();
        private readonly PacketWriter control = new PacketWriter();
        private readonly PacketWriter data = new PacketWriter();
        private readonly byte[] receiveBuffer = new byte[PacketWriter.Capacity];
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly RoomSettings settings;
        private readonly PlayerRole localRole;

        private NetworkDriver driver;
        private NetworkPipeline reliable;
        private NetworkPipeline unreliable;

        public bool IsHost { get; }
        public string Code { get; }
        public SessionState State { get; private set; } = SessionState.Connecting;
        public string CloseReason { get; private set; }
        /// <summary>True when the host refused us, so trying again with the same code is pointless.</summary>
        public bool WasRejected { get; private set; }
        public PlayerInfo LocalPlayer { get; private set; }
        /// <summary>All players in the room, including the local one.</summary>
        public IReadOnlyList<PlayerInfo> Players => players;
        public ushort Port { get; private set; }

        public event Action<PlayerInfo> PlayerJoined;
        public event Action<PlayerInfo> PlayerLeft;
        public event SessionDataHandler DataReceived;

        public static NetworkSession Host(string code, PlayerRole role, RoomSettings settings, ushort port = DefaultPort)
        {
            var session = new NetworkSession(true, code, role, settings);
            try
            {
                session.Listen(port);
                return session;
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        public static NetworkSession Join(IPEndPoint host, string code, PlayerRole role)
        {
            var session = new NetworkSession(false, code, role, new RoomSettings());
            NetworkEndpoint endpoint = NetworkEndpoint.Parse(host.Address.ToString(), (ushort)host.Port);
            session.peers.Add(new Peer { Connection = session.driver.Connect(endpoint), Deadline = double.MaxValue });
            return session;
        }

        private NetworkSession(bool isHost, string code, PlayerRole role, RoomSettings settings)
        {
            IsHost = isHost;
            Code = code;
            localRole = role;
            this.settings = settings;

            var networkSettings = new NetworkSettings();
            networkSettings.WithNetworkConfigParameters(
                connectTimeoutMS: ConnectTimeoutMs,
                maxConnectAttempts: MaxConnectAttempts,
                disconnectTimeoutMS: DisconnectTimeoutMs);
            driver = NetworkDriver.Create(networkSettings);
            networkSettings.Dispose();
            reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
            unreliable = driver.CreatePipeline(typeof(UnreliableSequencedPipelineStage));
        }

        public void Update()
        {
            if (!driver.IsCreated)
                return;

            driver.ScheduleUpdate().Complete();

            if (IsHost)
            {
                NetworkConnection incoming;
                while ((incoming = driver.Accept()) != default)
                    peers.Add(new Peer { Connection = incoming, Deadline = Now + HelloTimeout });
            }

            for (int i = peers.Count - 1; i >= 0; i--)
            {
                Peer peer = peers[i];
                if (!ReadEvents(peer))
                {
                    // A handler may already have closed the whole session.
                    if (!driver.IsCreated)
                        return;
                    Remove(peer);
                    continue;
                }
                if (!driver.IsCreated)
                    return;
                if (!peer.Joined && Now > peer.Deadline)
                {
                    driver.Disconnect(peer.Connection);
                    Remove(peer);
                    continue;
                }
                if (!FlushPending(peer))
                {
                    driver.Disconnect(peer.Connection);
                    Remove(peer);
                }
            }

            if (driver.IsCreated)
                driver.ScheduleFlushSend().Complete();
        }

        /// <summary>Sends a game message to every other player. Ignored while not connected.</summary>
        public void Send(byte message, PacketWriter payload, bool isReliable)
        {
            if (State != SessionState.Connected)
                return;
            BuildData(LocalPlayer.Id, message, payload.Buffer, 0, payload.Length, isReliable);
            Broadcast(data, isReliable, null);
        }

        public void Dispose()
        {
            if (!driver.IsCreated)
                return;
            foreach (Peer peer in peers)
                driver.Disconnect(peer.Connection);
            driver.ScheduleUpdate().Complete();
            driver.Dispose();
            peers.Clear();
            players.Clear();
            Close("Left the room.");
        }

        private double Now => clock.Elapsed.TotalSeconds;

        private void Listen(ushort port)
        {
            if (driver.Bind(NetworkEndpoint.AnyIpv4.WithPort(port)) != 0 &&
                driver.Bind(NetworkEndpoint.AnyIpv4.WithPort(0)) != 0)
                throw new IOException("Could not open a network port for the room.");
            if (driver.Listen() != 0)
                throw new IOException("Could not start listening for players.");

            Port = driver.GetLocalEndpoint().Port;
            LocalPlayer = new PlayerInfo(HostId, localRole);
            players.Add(LocalPlayer);
            State = SessionState.Connected;
        }

        /// <summary>Returns false when the peer is gone.</summary>
        private bool ReadEvents(Peer peer)
        {
            NetworkEvent.Type type;
            while ((type = driver.PopEventForConnection(peer.Connection, out DataStreamReader stream)) != NetworkEvent.Type.Empty)
            {
                switch (type)
                {
                    case NetworkEvent.Type.Connect:
                        SendHello(peer);
                        break;
                    case NetworkEvent.Type.Disconnect:
                        return false;
                    case NetworkEvent.Type.Data:
                        int length = stream.Length;
                        if (length == 0 || length > receiveBuffer.Length)
                            break;
                        stream.ReadBytes(new Span<byte>(receiveBuffer, 0, length));
                        try
                        {
                            Handle(peer, new PacketReader(receiveBuffer, 0, length), length);
                        }
                        catch (InvalidDataException e)
                        {
                            UnityEngine.Debug.LogWarning("Ignored a malformed packet: " + e.Message);
                        }
                        if (!driver.IsCreated || State == SessionState.Closed)
                            return false;
                        break;
                }
            }
            return true;
        }

        private void Handle(Peer peer, PacketReader r, int length)
        {
            var packet = (Packet)r.Byte();
            if (packet == Packet.Data)
            {
                HandleData(peer, r, length);
                return;
            }

            if (IsHost)
            {
                if (packet == Packet.Hello && !peer.Joined && !peer.Rejected)
                    HandleHello(peer, r);
                return;
            }

            switch (packet)
            {
                case Packet.Welcome:
                    HandleWelcome(peer, r);
                    break;
                case Packet.Reject:
                    WasRejected = true;
                    Close(r.String());
                    break;
                case Packet.PlayerJoined:
                    AddPlayer(ReadPlayer(ref r));
                    break;
                case Packet.PlayerLeft:
                    RemovePlayer(r.Byte());
                    break;
            }
        }

        private void HandleData(Peer peer, PacketReader r, int length)
        {
            if (!peer.Joined)
                return;
            bool isReliable = r.Bool();
            byte senderId = r.Byte();
            byte message = r.Byte();
            int offset = r.Position;

            PlayerInfo sender;
            if (IsHost)
            {
                // Never trust the id a client claims.
                sender = peer.Info;
                if (peers.Count > 1)
                {
                    BuildData(sender.Id, message, receiveBuffer, offset, length - offset, isReliable);
                    Broadcast(data, isReliable, peer);
                }
            }
            else if (!TryGetPlayer(senderId, out sender))
            {
                return;
            }
            DataReceived?.Invoke(sender, message, r);
        }

        private void SendHello(Peer peer)
        {
            control.Reset().Byte((byte)Packet.Hello);
            control.UShort(ProtocolVersion);
            control.String(Code);
            control.Byte((byte)localRole);
            SendReliable(peer, control);
        }

        private void HandleHello(Peer peer, PacketReader r)
        {
            ushort version = r.UShort();
            if (version != ProtocolVersion)
            {
                Reject(peer, "The two devices run different game versions.");
                return;
            }
            string code = r.String();
            var role = (PlayerRole)r.Byte();
            if (code != Code)
            {
                Reject(peer, "The room code is wrong.");
                return;
            }
            if (role != PlayerRole.VR && role != PlayerRole.Mobile)
                throw new InvalidDataException("Unknown player role.");
            if (CountPlayers(role) >= settings.LimitFor(role))
            {
                Reject(peer, "The room is full.");
                return;
            }

            var info = new PlayerInfo(NextFreeId(), role);
            peer.Info = info;

            control.Reset().Byte((byte)Packet.Welcome);
            control.Byte(info.Id);
            control.Byte((byte)players.Count);
            foreach (PlayerInfo player in players)
                WritePlayer(control, player);
            SendReliable(peer, control);

            control.Reset().Byte((byte)Packet.PlayerJoined);
            WritePlayer(control, info);
            Broadcast(control, true, peer);

            peer.Joined = true;
            AddPlayer(info);
        }

        private void HandleWelcome(Peer peer, PacketReader r)
        {
            if (peer.Joined)
                return;
            byte id = r.Byte();
            int count = r.Byte();
            var others = new List<PlayerInfo>(count);
            for (int i = 0; i < count; i++)
                others.Add(ReadPlayer(ref r));

            peer.Joined = true;
            LocalPlayer = new PlayerInfo(id, localRole);
            players.Add(LocalPlayer);
            State = SessionState.Connected;
            foreach (PlayerInfo other in others)
                AddPlayer(other);
        }

        private void Reject(Peer peer, string reason)
        {
            control.Reset().Byte((byte)Packet.Reject);
            control.String(reason);
            SendReliable(peer, control);
            // Leaves time for the reason to arrive before the connection closes.
            peer.Rejected = true;
            peer.Deadline = Now + RejectLinger;
        }

        private void Remove(Peer peer)
        {
            peers.Remove(peer);
            if (!IsHost)
            {
                Close(State == SessionState.Connected ? "Lost the connection to the VR player." : "Could not connect to the room.");
                return;
            }
            if (!peer.Joined)
                return;
            control.Reset().Byte((byte)Packet.PlayerLeft);
            control.Byte(peer.Info.Id);
            Broadcast(control, true, null);
            RemovePlayer(peer.Info.Id);
        }

        private void Close(string reason)
        {
            if (State == SessionState.Closed)
                return;
            State = SessionState.Closed;
            CloseReason = reason;
        }

        private void BuildData(byte senderId, byte message, byte[] payload, int offset, int count, bool isReliable)
        {
            data.Reset().Byte((byte)Packet.Data);
            data.Bool(isReliable);
            data.Byte(senderId);
            data.Byte(message);
            data.Bytes(payload, offset, count);
        }

        private void Broadcast(PacketWriter packet, bool isReliable, Peer except)
        {
            foreach (Peer peer in peers)
            {
                if (peer == except || !peer.Joined)
                    continue;
                if (isReliable)
                    SendReliable(peer, packet);
                else
                    TrySend(unreliable, peer, packet.Buffer, packet.Length);
            }
        }

        private void SendReliable(Peer peer, PacketWriter packet)
        {
            // The reliable window holds 32 packets. Anything beyond waits here, in order.
            if (peer.Pending.Count == 0 && TrySend(reliable, peer, packet.Buffer, packet.Length))
                return;
            var copy = new byte[packet.Length];
            Buffer.BlockCopy(packet.Buffer, 0, copy, 0, packet.Length);
            peer.Pending.Enqueue(copy);
        }

        private bool FlushPending(Peer peer)
        {
            while (peer.Pending.Count > 0)
            {
                byte[] next = peer.Pending.Peek();
                if (!TrySend(reliable, peer, next, next.Length))
                    break;
                peer.Pending.Dequeue();
            }
            return peer.Pending.Count <= MaxPendingReliable;
        }

        private bool TrySend(NetworkPipeline pipeline, Peer peer, byte[] bytes, int length)
        {
            if (driver.BeginSend(pipeline, peer.Connection, out DataStreamWriter writer, length) != 0)
                return false;
            if (!writer.WriteBytes(new Span<byte>(bytes, 0, length)))
            {
                driver.AbortSend(writer);
                return false;
            }
            return driver.EndSend(writer) >= 0;
        }

        private void AddPlayer(PlayerInfo player)
        {
            if (TryGetPlayer(player.Id, out _))
                return;
            players.Add(player);
            PlayerJoined?.Invoke(player);
        }

        private void RemovePlayer(byte id)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id != id)
                    continue;
                PlayerInfo player = players[i];
                players.RemoveAt(i);
                PlayerLeft?.Invoke(player);
                return;
            }
        }

        private bool TryGetPlayer(byte id, out PlayerInfo player)
        {
            foreach (PlayerInfo candidate in players)
            {
                if (candidate.Id != id)
                    continue;
                player = candidate;
                return true;
            }
            player = default;
            return false;
        }

        private int CountPlayers(PlayerRole role)
        {
            int count = 0;
            foreach (PlayerInfo player in players)
            {
                if (player.Role == role)
                    count++;
            }
            return count;
        }

        private byte NextFreeId()
        {
            byte id = HostId + 1;
            while (TryGetPlayer(id, out _))
                id++;
            return id;
        }

        private static void WritePlayer(PacketWriter w, PlayerInfo player)
        {
            w.Byte(player.Id);
            w.Byte((byte)player.Role);
        }

        private static PlayerInfo ReadPlayer(ref PacketReader r) => new PlayerInfo(r.Byte(), (PlayerRole)r.Byte());
    }
}
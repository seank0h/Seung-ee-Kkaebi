using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SeungeeKkaebi.Network
{
    internal static class DiscoveryProtocol
    {
        public const int DefaultPort = 47777;
        private const int QueryMagic = 0x31514B53;    // "SKQ1"
        private const int ResponseMagic = 0x31524B53; // "SKR1"

        public static void WriteQuery(PacketWriter w, string code)
        {
            w.Reset().Int(QueryMagic);
            w.String(code);
        }

        public static void WriteResponse(PacketWriter w, string code, ushort gamePort)
        {
            w.Reset().Int(ResponseMagic);
            w.String(code);
            w.UShort(gamePort);
        }

        public static bool IsQueryFor(byte[] data, int count, string code)
        {
            try
            {
                var r = new PacketReader(data, 0, count);
                return r.Int() == QueryMagic && r.String() == code;
            }
            catch (System.IO.InvalidDataException) { return false; }
        }

        public static bool TryReadResponse(byte[] data, int count, string code, out ushort gamePort)
        {
            gamePort = 0;
            try
            {
                var r = new PacketReader(data, 0, count);
                if (r.Int() != ResponseMagic || r.String() != code)
                    return false;
                gamePort = r.UShort();
                return gamePort != 0;
            }
            catch (System.IO.InvalidDataException) { return false; }
        }

        public static Socket CreateSocket(int port)
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                socket.Blocking = false;
                socket.EnableBroadcast = true;
                socket.Bind(new IPEndPoint(IPAddress.Any, port));
                return socket;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        /// <summary>Returns false once there is nothing left to read.</summary>
        public static bool TryReceive(Socket socket, byte[] buffer, out int count, out EndPoint sender)
        {
            sender = new IPEndPoint(IPAddress.Any, 0);
            count = 0;
            try
            {
                if (socket.Available == 0)
                    return false;
                count = socket.ReceiveFrom(buffer, ref sender);
                return true;
            }
            catch (SocketException e)
            {
                // Windows reports an unreachable target of an earlier send here. The socket stays usable.
                return e.SocketErrorCode == SocketError.ConnectionReset || e.SocketErrorCode == SocketError.MessageSize;
            }
        }
    }

    /// <summary>Host side: answers "who owns room 1234?" on the local network.</summary>
    public sealed class RoomAdvertiser : IDisposable
    {
        private readonly Socket socket;
        private readonly string code;
        private readonly PacketWriter response = new PacketWriter();
        private readonly byte[] buffer = new byte[PacketWriter.Capacity];

        public RoomAdvertiser(string code, ushort gamePort, int discoveryPort = DiscoveryProtocol.DefaultPort)
        {
            this.code = code;
            DiscoveryProtocol.WriteResponse(response, code, gamePort);
            socket = DiscoveryProtocol.CreateSocket(discoveryPort);
        }

        public void Update()
        {
            for (int i = 0; i < 64 && DiscoveryProtocol.TryReceive(socket, buffer, out int count, out EndPoint sender); i++)
            {
                if (!DiscoveryProtocol.IsQueryFor(buffer, count, code))
                    continue;
                try { socket.SendTo(response.Buffer, 0, response.Length, SocketFlags.None, sender); }
                catch (SocketException) { /* The finder keeps asking, so a lost answer is harmless. */ }
            }
        }

        public void Dispose() => socket.Dispose();
    }

    /// <summary>
    /// Client side: finds the address of a room from its code. Asks by broadcast first. Some routers drop
    /// broadcasts between Wi-Fi devices, so after a moment it also asks each address of the subnet directly.
    /// </summary>
    public sealed class RoomFinder : IDisposable
    {
        private const double QueryInterval = 0.5;
        private const double SweepStart = 1.5;
        private const int SweepPerUpdate = 16;

        private readonly Socket socket;
        private readonly string code;
        private readonly int discoveryPort;
        private readonly double timeout;
        private readonly PacketWriter query = new PacketWriter();
        private readonly byte[] buffer = new byte[PacketWriter.Capacity];
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly List<IPAddress> broadcastTargets = new List<IPAddress>();
        private readonly List<IPAddress> sweepTargets = new List<IPAddress>();
        private double nextQuery;
        private int sweepIndex;

        public IPEndPoint Result { get; private set; }
        public bool TimedOut => Result == null && clock.Elapsed.TotalSeconds > timeout;

        public RoomFinder(string code, double timeoutSeconds = 8, int discoveryPort = DiscoveryProtocol.DefaultPort)
        {
            this.code = code;
            this.discoveryPort = discoveryPort;
            timeout = timeoutSeconds;
            DiscoveryProtocol.WriteQuery(query, code);
            socket = DiscoveryProtocol.CreateSocket(0);
            CollectTargets();
        }

        public void Update()
        {
            while (Result == null && DiscoveryProtocol.TryReceive(socket, buffer, out int count, out EndPoint sender))
            {
                if (DiscoveryProtocol.TryReadResponse(buffer, count, code, out ushort gamePort))
                    Result = new IPEndPoint(((IPEndPoint)sender).Address, gamePort);
            }
            if (Result != null || TimedOut)
                return;

            double now = clock.Elapsed.TotalSeconds;
            if (now >= nextQuery)
            {
                nextQuery = now + QueryInterval;
                foreach (IPAddress target in broadcastTargets)
                    Ask(target);
            }
            if (now >= SweepStart)
            {
                for (int i = 0; i < SweepPerUpdate && sweepIndex < sweepTargets.Count; i++)
                    Ask(sweepTargets[sweepIndex++]);
            }
        }

        public void Dispose() => socket.Dispose();

        private void Ask(IPAddress address)
        {
            try { socket.SendTo(query.Buffer, 0, query.Length, SocketFlags.None, new IPEndPoint(address, discoveryPort)); }
            catch (SocketException) { /* This interface has no route. Others may. */ }
        }

        private void CollectTargets()
        {
            broadcastTargets.Add(IPAddress.Loopback);
            broadcastTargets.Add(IPAddress.Broadcast);
            foreach (IPAddress local in LocalAddresses())
            {
                byte[] bytes = local.GetAddressBytes();
                bytes[3] = 255;
                broadcastTargets.Add(new IPAddress(bytes));
                for (int host = 1; host < 255; host++)
                {
                    bytes[3] = (byte)host;
                    sweepTargets.Add(new IPAddress(bytes));
                }
            }
        }

        private static List<IPAddress> LocalAddresses()
        {
            var result = new List<IPAddress>();
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus == OperationalStatus.Down || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;
                    foreach (UnicastIPAddressInformation info in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (IsPrivate(info.Address))
                            result.Add(info.Address);
                    }
                }
            }
            catch (Exception e) when (e is NetworkInformationException || e is NotImplementedException || e is NotSupportedException)
            {
                UnityEngine.Debug.LogWarning("Could not list network interfaces, using broadcast only: " + e.Message);
            }
            return result;
        }

        /// <summary>Only private ranges are searched, so a phone on mobile data never scans the internet.</summary>
        private static bool IsPrivate(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork)
                return false;
            byte[] b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }
    }
}
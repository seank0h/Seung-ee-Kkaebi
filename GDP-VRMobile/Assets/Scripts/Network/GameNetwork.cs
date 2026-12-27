using System;
using System.IO;
using System.Net.Sockets;
using UnityEngine;

namespace SeungeeKkaebi.Network
{
    public enum NetworkStatus
    {
        Offline,
        WaitingForPlayers,
        Searching,
        Connecting,
        Connected,
        Reconnecting,
        Failed,
    }

    /// <summary>
    /// Keeps the room alive across scenes. The VR player calls <see cref="HostRoom"/>, which starts the server
    /// inside the game itself. The mobile player calls <see cref="JoinRoom"/> with the code shown in VR.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameNetwork : MonoBehaviour
    {
        private const int MaxReconnectAttempts = 10;
        private const float ReconnectDelay = 1.5f;

        private static GameNetwork instance;

        private readonly RoomSettings settings = new RoomSettings();
        private NetworkSession session;
        private RoomAdvertiser advertiser;
        private RoomFinder finder;
        private PlayerRole role;
        private bool wasConnected;
        private int reconnectAttempts;
        private float reconnectAt;

        public static GameNetwork Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject(nameof(GameNetwork)).AddComponent<GameNetwork>();
                    DontDestroyOnLoad(instance.gameObject);
                }
                return instance;
            }
        }

        public NetworkStatus Status { get; private set; }
        /// <summary>Text that can be shown to the player as it is.</summary>
        public string StatusText { get; private set; } = string.Empty;
        public string Code { get; private set; } = string.Empty;
        /// <summary>False while a menu shows the status itself.</summary>
        public bool ShowOverlay { get; set; } = true;
        /// <summary>Translates the text of the overlay, when set.</summary>
        public static Func<string, string> TranslateStatus { get; set; }

        public event Action StatusChanged;
        public event Action<PlayerInfo> PlayerJoined;
        public event Action<PlayerInfo> PlayerLeft;
        public event SessionDataHandler DataReceived;

        /// <summary>Starts a server on this computer and returns its room code.</summary>
        public string HostRoom()
        {
            Leave();
            role = PlayerRole.VR;
            Code = RoomCode.Generate();
            try
            {
                Attach(NetworkSession.Host(Code, role, settings));
                advertiser = new RoomAdvertiser(Code, session.Port);
                SetStatus(NetworkStatus.WaitingForPlayers, "Waiting for the mobile player");
            }
            catch (Exception e) when (e is IOException || e is SocketException)
            {
                Debug.LogError("Could not create a room: " + e.Message);
                CloseConnections();
                SetStatus(NetworkStatus.Failed, "Could not create a room. Is another game open?");
            }
            return Code;
        }

        public void JoinRoom(string code)
        {
            Leave();
            role = PlayerRole.Mobile;
            Code = RoomCode.Normalize(code);
            if (!RoomCode.IsValid(Code))
            {
                SetStatus(NetworkStatus.Failed, "Enter the " + RoomCode.Length + "-digit code shown in VR");
                return;
            }
            Search();
        }

        public void Leave()
        {
            CloseConnections();
            wasConnected = false;
            reconnectAttempts = 0;
            Code = string.Empty;
            SetStatus(NetworkStatus.Offline, string.Empty);
        }

        /// <summary>Sends to every other player in the room.</summary>
        public void Send(GameMessage message, PacketWriter payload, bool reliable) =>
            session?.Send((byte)message, payload, reliable);

        private void Update()
        {
            advertiser?.Update();
            UpdateSearch();
            UpdateSession();
            if (Status == NetworkStatus.Reconnecting && finder == null && session == null && Time.unscaledTime >= reconnectAt)
                Search();
        }

        private void OnDestroy()
        {
            CloseConnections();
            if (instance == this)
                instance = null;
        }

        private void Search()
        {
            try
            {
                finder = new RoomFinder(Code);
                if (!wasConnected)
                    SetStatus(NetworkStatus.Searching, "Looking for room " + Code);
            }
            catch (SocketException e)
            {
                Debug.LogWarning("Could not search for the room: " + e.Message);
                Retry("Check that Wi-Fi is on");
            }
        }

        private void UpdateSearch()
        {
            if (finder == null)
                return;
            finder.Update();
            if (finder.Result != null)
            {
                var host = finder.Result;
                CloseFinder();
                Attach(NetworkSession.Join(host, Code, role));
                if (!wasConnected)
                    SetStatus(NetworkStatus.Connecting, "Connecting to room " + Code);
            }
            else if (finder.TimedOut)
            {
                CloseFinder();
                Retry("Room " + Code + " was not found. Use the same Wi-Fi as the VR computer");
            }
        }

        private void UpdateSession()
        {
            if (session == null)
                return;
            session.Update();
            // A handler may have left the room.
            if (session == null)
                return;

            if (session.State == SessionState.Closed)
            {
                string reason = session.CloseReason;
                bool rejected = session.WasRejected;
                CloseConnections();
                if (rejected)
                    wasConnected = false;
                Retry(reason);
            }
            else if (session.State == SessionState.Connected && !session.IsHost && Status != NetworkStatus.Connected)
            {
                wasConnected = true;
                reconnectAttempts = 0;
                SetStatus(NetworkStatus.Connected, "Connected");
            }
        }

        /// <summary>Only a connection that worked before is retried. A first attempt reports its error.</summary>
        private void Retry(string reason)
        {
            if (!wasConnected || ++reconnectAttempts > MaxReconnectAttempts)
            {
                SetStatus(NetworkStatus.Failed, reason);
                return;
            }
            reconnectAt = Time.unscaledTime + ReconnectDelay;
            SetStatus(NetworkStatus.Reconnecting, "Connection lost. Reconnecting");
        }

        private void Attach(NetworkSession next)
        {
            session = next;
            session.PlayerJoined += OnPlayerJoined;
            session.PlayerLeft += OnPlayerLeft;
            session.DataReceived += OnDataReceived;
        }

        private void OnPlayerJoined(PlayerInfo player)
        {
            if (session.IsHost)
                SetStatus(NetworkStatus.Connected, "Mobile player connected");
            PlayerJoined?.Invoke(player);
        }

        private void OnPlayerLeft(PlayerInfo player)
        {
            if (session.IsHost && session.Players.Count <= 1)
                SetStatus(NetworkStatus.WaitingForPlayers, "The mobile player left. Waiting for a player");
            PlayerLeft?.Invoke(player);
        }

        private void OnDataReceived(PlayerInfo sender, byte message, PacketReader payload) =>
            DataReceived?.Invoke(sender, message, payload);

        private void CloseFinder()
        {
            finder?.Dispose();
            finder = null;
        }

        private void CloseConnections()
        {
            CloseFinder();
            advertiser?.Dispose();
            advertiser = null;
            NetworkSession closing = session;
            session = null;
            closing?.Dispose();
        }

        private void SetStatus(NetworkStatus status, string text)
        {
            if (Status == status && StatusText == text)
                return;
            Status = status;
            StatusText = text;
            StatusChanged?.Invoke();
        }

        // Drawn on the computer screen and on the phone, never inside the headset.
        private void OnGUI()
        {
            if (!ShowOverlay || Status == NetworkStatus.Offline || Status == NetworkStatus.Connected)
                return;
            float scale = Mathf.Max(0.5f, Mathf.Min(Screen.width / 440f, Screen.height / 540f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            string status = TranslateStatus != null ? TranslateStatus(StatusText) : StatusText;
            string text = role == PlayerRole.VR && Code.Length > 0 ? "Room " + Code + "  |  " + status : status;
            GUI.Box(new Rect(10, 10, 420, 44), text, new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleCenter });
        }
    }
}
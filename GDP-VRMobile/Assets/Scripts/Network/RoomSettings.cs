using System.Text;

namespace SeungeeKkaebi.Network
{
    public enum PlayerRole : byte
    {
        VR = 0,
        Mobile = 1,
    }

    public readonly struct PlayerInfo
    {
        public readonly byte Id;
        public readonly PlayerRole Role;

        public PlayerInfo(byte id, PlayerRole role)
        {
            Id = id;
            Role = role;
        }
    }

    /// <summary>
    /// Room size. The game is one VR player against one mobile player today. The session layer already
    /// identifies and relays between any number of players, so N:N play starts by raising these limits.
    /// </summary>
    public sealed class RoomSettings
    {
        public int MaxVrPlayers = 1;
        public int MaxMobilePlayers = 1;

        public int LimitFor(PlayerRole role) => role == PlayerRole.VR ? MaxVrPlayers : MaxMobilePlayers;
    }

    public static class RoomCode
    {
        public const int Length = 4;

        public static string Generate() => UnityEngine.Random.Range(0, 10000).ToString("D4");

        /// <summary>Drops spaces and other separators a player may type.</summary>
        public static string Normalize(string input)
        {
            var digits = new StringBuilder(Length);
            foreach (char c in input ?? string.Empty)
            {
                if (c >= '0' && c <= '9')
                    digits.Append(c);
            }
            return digits.ToString();
        }

        public static bool IsValid(string code) => code != null && code.Length == Length && Normalize(code) == code;
    }
}
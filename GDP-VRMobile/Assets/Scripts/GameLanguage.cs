using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SeungeeKkaebi.Network;
using UnityEngine;

/// <summary>The language of the game. The choice is kept on the device.</summary>
public static class GameLanguage
{
    private const string Key = "language";

    // Connection messages are written in English by the network code. {0} is the room code.
    private static readonly Dictionary<string, string> Korean = new Dictionary<string, string>
    {
        { "Enter the 4-digit code shown in VR", "VR 화면에 나온 숫자 4자리를 입력하세요" },
        { "Looking for room {0}", "{0}번 방을 찾는 중" },
        { "Connecting to room {0}", "{0}번 방에 접속하는 중" },
        { "Room {0} was not found. Use the same Wi-Fi as the VR computer", "{0}번 방을 찾지 못했습니다. VR 컴퓨터와 같은 Wi-Fi인지 확인하세요" },
        { "Check that Wi-Fi is on", "Wi-Fi가 켜져 있는지 확인하세요" },
        { "Waiting for the mobile player", "모바일 플레이어를 기다리는 중" },
        { "Mobile player connected", "모바일 플레이어가 접속했습니다" },
        { "The mobile player left. Waiting for a player", "모바일 플레이어가 나가서 다시 기다리는 중" },
        { "Could not create a room. Is another game open?", "방을 만들지 못했습니다. 게임이 이미 열려 있는지 확인하세요" },
        { "Connected", "접속했습니다" },
        { "Connection lost. Reconnecting", "연결이 끊겨 다시 접속하는 중" },
        { "The two devices run different game versions.", "두 기기의 게임 버전이 다릅니다" },
        { "The room code is wrong.", "방 번호가 맞지 않습니다" },
        { "The room is full.", "방이 가득 찼습니다" },
        { "Lost the connection to the VR player.", "VR 플레이어와 연결이 끊겼습니다" },
        { "Could not connect to the room.", "방에 접속하지 못했습니다" },
    };

    private static readonly Regex RoomNumber = new Regex(@"\b\d{4}\b");
    private static bool? isKorean;

    public static event Action Changed;

    public static bool IsKorean
    {
        get
        {
            if (isKorean == null)
            {
                int fallback = Application.systemLanguage == SystemLanguage.Korean ? 1 : 0;
                isKorean = PlayerPrefs.GetInt(Key, fallback) == 1;
            }
            return isKorean.Value;
        }
        set
        {
            if (IsKorean == value)
                return;
            isKorean = value;
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>Translates a connection message. An unknown one is returned as it is.</summary>
    public static string Translate(string english)
    {
        if (!IsKorean || string.IsNullOrEmpty(english))
            return english;
        Match room = RoomNumber.Match(english);
        string key = room.Success ? english.Replace(room.Value, "{0}") : english;
        return Korean.TryGetValue(key, out string korean) ? korean.Replace("{0}", room.Value) : english;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void TranslateNetworkMessages() => GameNetwork.TranslateStatus = Translate;
}

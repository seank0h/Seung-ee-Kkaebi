#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Runtime.InteropServices;
using SeungeeKkaebi.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Asks when the VR game starts, until phones are let through the firewall of this computer.</summary>
public static class PhoneConnectionPrompt
{
    private const uint YesNo = 0x4;
    private const uint QuestionIcon = 0x20;
    private const uint OnTop = 0x40000;
    private const int Yes = 6;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr window, string text, string caption, uint type);

    public static string Question(bool korean) => korean
        ? "휴대폰이 이 컴퓨터의 게임에 접속하려면 Windows 방화벽 허용이 필요합니다.\n\n같은 공유기에 연결된 기기만, 게임이 쓰는 포트(UDP 47777, 47778)로 들어올 수 있게 합니다. 이어서 Windows가 관리자 권한을 묻습니다.\n\n지금 허용할까요?"
        : "Phones can join the game on this computer only if the Windows firewall allows it.\n\nThis lets in devices of the same local network, on the ports of the game only (UDP 47777, 47778). Windows then asks for administrator permission.\n\nAllow it now?";

    // The editor asks when the project is opened.
#if !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Ask()
    {
        if (Application.isBatchMode || SceneManager.GetActiveScene().name != "MainMenuVR" ||
            WindowsFirewall.IsAllowed())
            return;
        if (MessageBoxW(IntPtr.Zero, Question(GameLanguage.IsKorean), Application.productName, YesNo | QuestionIcon | OnTop) == Yes)
            WindowsFirewall.Allow();
    }
#endif
}
#endif
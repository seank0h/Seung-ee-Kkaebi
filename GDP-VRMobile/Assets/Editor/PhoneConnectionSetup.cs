#if UNITY_EDITOR_WIN
using SeungeeKkaebi.Network;
using UnityEditor;
using UnityEngine;

/// <summary>Offers to let phones through the Windows firewall when the project is opened on a new computer.</summary>
[InitializeOnLoad]
public static class PhoneConnectionSetup
{
    private const string Title = "승이&깨비";
    private const string AskedKey = "SeungeeKkaebi.FirewallAsked";

    static PhoneConnectionSetup()
    {
        if (!Application.isBatchMode)
            EditorApplication.delayCall += AskOnce;
    }

    // Once each time the editor is opened.
    private static void AskOnce()
    {
        if (UnityEditor.SessionState.GetBool(AskedKey, false) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        UnityEditor.SessionState.SetBool(AskedKey, true);
        if (!WindowsFirewall.IsAllowed())
            Ask();
    }

    [MenuItem("Seungee and Kkaebi/Allow Phone Connection (Windows Firewall)")]
    private static void AllowFromMenu()
    {
        if (WindowsFirewall.IsAllowed())
            EditorUtility.DisplayDialog(Title, "이 컴퓨터는 이미 휴대폰 접속이 허용되어 있습니다.", "확인");
        else
            Ask();
    }

    private static void Ask()
    {
        if (!EditorUtility.DisplayDialog(Title, PhoneConnectionPrompt.Question(true), "허용", "나중에"))
            return;
        bool allowed = WindowsFirewall.Allow();
        EditorUtility.DisplayDialog(Title, allowed
            ? "설정했습니다. 이제 같은 공유기의 휴대폰이 접속할 수 있습니다."
            : "설정하지 못했습니다. 메뉴의 Seungee and Kkaebi > Allow Phone Connection에서 다시 할 수 있습니다.", "확인");
    }
}
#endif
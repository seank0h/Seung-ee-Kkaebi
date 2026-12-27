using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>The VR game runs on the PC and the mobile game on a phone, so each has its own scenes.</summary>
public static class GameBuilder
{
    private static readonly string[] VrScenes = { "Assets/Scenes/MainMenuVR.unity", "Assets/Scenes/GreyboxV3.unity" };
    private static readonly string[] MobileScenes = { "Assets/Scenes/MainMenuMobile.unity", "Assets/Scenes/Greybox_mobile.unity" };

    [MenuItem("Seungee and Kkaebi/Build VR (Windows)")]
    public static void BuildVr() =>
        Build(VrScenes, BuildTarget.StandaloneWindows64, "Builds/VR/SeungeeKkaebiVR.exe");

    [MenuItem("Seungee and Kkaebi/Build Mobile (Android)")]
    public static void BuildMobile() =>
        Build(MobileScenes, BuildTarget.Android, "Builds/Mobile/SeungeeKkaebiMobile.apk");

    private static void Build(string[] scenes, BuildTarget target, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        // Written again by every build, which reports an error if the previous one is still there.
        File.Delete(Path.Combine(Path.GetDirectoryName(path), "RuntimeActionBindings.json"));
        BuildReport report = BuildPipeline.BuildPlayer(scenes, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Build failed with " + report.summary.totalErrors + " errors.");
        if (!UnityEngine.Application.isBatchMode)
            EditorUtility.RevealInFinder(path);
    }
}
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// The Meta SDK writes the address of this computer and an access token for its developer tools into every build,
/// even when the tools are off. The game does not use them, so they are taken out before the build is made.
/// </summary>
public class PrivateBuildSettings : IPreprocessBuildWithReport
{
    // After DevAgentBuildProcessor of the SDK, which has order 1 and restores the values after the build.
    public int callbackOrder => 2;

    public void OnPreprocessBuild(BuildReport report)
    {
        Object settings = Resources.Load("DevAgentSettings");
        if (settings == null)
            return;
        var fields = new SerializedObject(settings);
        foreach (string field in new[] { "serverAddress", "accessToken" })
        {
            SerializedProperty property = fields.FindProperty(field);
            if (property != null)
                property.stringValue = "";
        }
        fields.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssetIfDirty(settings);
    }
}
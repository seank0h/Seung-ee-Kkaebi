using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.XR.Management;

/// <summary>
/// The Android build of this project is the phone game, but the Meta SDK marks every Android build as a headset
/// app. This takes those entries out again, unless an XR loader is enabled for Android. It also lets the game vibrate.
/// </summary>
public class PhoneManifest : IPostGenerateGradleAndroidProject
{
    private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

    // After the Meta SDK.
    public int callbackOrder => int.MaxValue;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        var manifest = new XmlDocument();
        manifest.Load(file);
        AllowVibration(manifest);
        manifest.Save(file);

        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (xr != null && xr.Manager != null && xr.Manager.activeLoaders.Count > 0)
            return;

        var headsetOnly = new List<XmlElement>();
        foreach (XmlElement element in manifest.GetElementsByTagName("*"))
        {
            string name = element.GetAttribute("name", AndroidNamespace);
            if (element.Prefix == "horizonos" || name.StartsWith("com.oculus.") || name.StartsWith("oculus.") ||
                name == "android.hardware.vr.headtracking")
                headsetOnly.Add(element);
        }
        foreach (XmlElement element in headsetOnly)
            element.ParentNode?.RemoveChild(element);
        manifest.Save(file);
    }

    // Unity adds this only for its own Handheld.Vibrate, and Android refuses to vibrate without it.
    private static void AllowVibration(XmlDocument manifest)
    {
        XmlElement permission = manifest.CreateElement("uses-permission");
        permission.SetAttribute("name", AndroidNamespace, "android.permission.VIBRATE");
        manifest.DocumentElement.AppendChild(permission);
    }
}
using UnityEngine;
using UnityEngine.XR.OpenXR;

/// <summary>
/// Picture settings for the headset. They are set here because the project settings depend on the platform that is
/// selected in the editor, and because the Meta setup tool changes them.
/// </summary>
public class VRDisplayQuality : MonoBehaviour
{
    private const int Samples = 4;

    private void Awake()
    {
        QualitySettings.antiAliasing = Samples;

#if UNITY_EDITOR
        // The editor draws an effect in plain cyan until its shader is compiled. This makes it wait for the shader.
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif

        // Several effects do not support drawing both eyes at once: they show in one eye only, or broken.
        if (OpenXRSettings.Instance != null)
            OpenXRSettings.Instance.renderMode = OpenXRSettings.RenderMode.MultiPass;
    }

    // Soft particles and decals read the depth picture. Without this it exists only while a decal is in the scene.
    private void Start() => Camera.main.depthTextureMode |= DepthTextureMode.Depth;
}
using UnityEngine;

/// <summary>Vibrates the phone. A phone that cannot vibrate must not stop the game, so failures are only logged.</summary>
public static class Vibration
{
    public static void Vibrate(long milliseconds)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                vibrator.Call("vibrate", milliseconds);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("The phone did not vibrate: " + e.Message);
        }
#endif
    }
}
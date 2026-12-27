using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides whether Kkaebi is nearly invisible or plain to see. Alarmed villagers and flares each reveal Kkaebi, and
/// Kkaebi fades again only when none of them does so any more.
/// </summary>
public class KkaebiReveal : MonoBehaviour
{
    private static KkaebiReveal instance;

    private readonly HashSet<Object> sources = new HashSet<Object>();
    private float revealedUntil;

    private void Awake() => instance = this;

    public static void Show(Object source)
    {
        if (instance != null)
            instance.sources.Add(source);
    }

    /// <param name="delay">Seconds for which this source still reveals Kkaebi.</param>
    public static void Hide(Object source, float delay = 0f)
    {
        if (instance != null && instance.sources.Remove(source))
            instance.revealedUntil = Mathf.Max(instance.revealedUntil, Time.time + delay);
    }

    private void Update()
    {
        int visible = sources.Count > 0 || Time.time < revealedUntil ? 1 : 0;
        if (mobileClient.cl.getPlayerMat() != visible)
            mobileClient.cl.setPlayerMat(visible);
    }
}
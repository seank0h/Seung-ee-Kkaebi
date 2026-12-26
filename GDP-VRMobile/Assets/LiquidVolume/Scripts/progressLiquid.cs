using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A gauge of flames that share a level from 0 to 100. Each flame drains from the top and leaves its grey outline.
/// </summary>
public class progressLiquid : MonoBehaviour
{
    public Texture full;
    public Texture empty;
    [Tooltip("In the order in which they fill up")]
    public RawImage[] objs = new RawImage[4];

    [Range(0, 100)]
    public float startVal;

    private RawImage[] fills;
    private float level;
    private float shownLevel = -1f;

    private void Awake()
    {
        level = startVal;
        fills = new RawImage[objs.Length];
        for (int i = 0; i < objs.Length; i++)
        {
            objs[i].texture = empty;
            var fill = new GameObject("Fill", typeof(RectTransform)).AddComponent<RawImage>();
            fill.texture = full;
            fill.raycastTarget = false;
            fill.rectTransform.SetParent(objs[i].transform, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fills[i] = fill;
        }
    }

    private void Update()
    {
        if (shownLevel == level)
            return;
        shownLevel = level;
        float share = 100f / fills.Length;
        for (int i = 0; i < fills.Length; i++)
        {
            float amount = Mathf.Clamp01((level - i * share) / share);
            fills[i].uvRect = new Rect(0f, 0f, 1f, amount);
            fills[i].rectTransform.anchorMax = new Vector2(1f, amount);
        }
    }

    public void setLevel(int value) => level = value;
    public void increaseLevel(int amount) => level += amount;
    public void decreaseLevel(int amount) => level -= amount;
    public float getLevel() => level;
}
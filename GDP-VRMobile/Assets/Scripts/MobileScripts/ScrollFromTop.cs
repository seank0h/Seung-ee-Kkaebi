using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the top of a scrolling page every time the page is opened.</summary>
[RequireComponent(typeof(ScrollRect))]
public class ScrollFromTop : MonoBehaviour
{
    private void OnEnable()
    {
        var scroll = GetComponent<ScrollRect>();
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }
}
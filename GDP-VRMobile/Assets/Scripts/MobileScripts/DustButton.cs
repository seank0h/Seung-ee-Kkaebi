using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Starts the dust storm. Grey while a storm blows and until the next one is ready.</summary>
public class DustButton : MonoBehaviour, IPointerDownHandler
{
    public Graphic icon;

    public void OnPointerDown(PointerEventData eventData) => Raycast.rc.dust(true);

    private void Update() =>
        icon.color = Raycast.rc != null && Raycast.rc.DustReady ? Color.white : InteractionButton.Unavailable;
}
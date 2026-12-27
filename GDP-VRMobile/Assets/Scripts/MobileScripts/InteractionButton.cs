using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the interaction button grey and see-through while there is nothing to interact with.</summary>
public class InteractionButton : MonoBehaviour
{
    public static readonly Color Unavailable = new Color(0.55f, 0.55f, 0.55f, 0.35f);

    public Graphic icon;

    private void Update() =>
        icon.color = Raycast.rc != null && Raycast.rc.CanInteract ? Color.white : Unavailable;
}
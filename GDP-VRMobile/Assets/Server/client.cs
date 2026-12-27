using SeungeeKkaebi.Network;
using UnityEngine;

/// <summary>
/// Lets a game scene be played straight from the editor. Normally the menu has already created or joined a room.
/// </summary>
public class client : MonoBehaviour
{
    private void Start()
    {
        if (GameNetwork.Instance.Status != NetworkStatus.Offline)
            return;
        if (GetComponent<vrClient>() != null)
            Debug.Log("Room code: " + GameNetwork.Instance.HostRoom());
        else if (GetComponent<mobileClient>() != null)
            Debug.LogWarning("Not connected. Start from MainMenuMobile to enter a room code.");
    }
}
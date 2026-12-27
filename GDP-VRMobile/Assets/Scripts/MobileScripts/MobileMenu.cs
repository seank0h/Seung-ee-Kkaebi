using SeungeeKkaebi.Network;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The parts of the main menu that only the phone has: back, language and the connection message.</summary>
public class MobileMenu : MonoBehaviour
{
    [SerializeField] private Text statusText;
    [SerializeField] private Font englishFont;
    [SerializeField] private Font koreanFont;

    // Kept, because asking for the instance while the game closes would create a new one.
    private GameNetwork network;

    private void OnEnable()
    {
        // The message is shown inside the join panel instead.
        network = GameNetwork.Instance;
        network.ShowOverlay = false;
        network.StatusChanged += ShowStatus;
        GameLanguage.Changed += ShowStatus;
        ShowStatus();
    }

    private void OnDisable()
    {
        network.ShowOverlay = true;
        network.StatusChanged -= ShowStatus;
        GameLanguage.Changed -= ShowStatus;
    }

    private void Update()
    {
        // The back button or back gesture of the phone.
        if (Input.GetKeyDown(KeyCode.Escape))
            GoBack();
    }

    public void GoBack() => MainMenuController.mc.BackToHome();

    public void SwitchLanguage() => GameLanguage.IsKorean = !GameLanguage.IsKorean;

    private void ShowStatus()
    {
        statusText.font = GameLanguage.IsKorean ? koreanFont : englishFont;
        statusText.text = GameLanguage.Translate(GameNetwork.Instance.StatusText);
    }
}

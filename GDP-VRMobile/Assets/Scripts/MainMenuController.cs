using SeungeeKkaebi.Network;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public static MainMenuController mc;

    [Header("Common Main Menu Object")]
    public Text serialNumberTextUser;

    [Header("VR Main Menu Objects")]
    public GameObject playTag;
    [FormerlySerializedAs("exitTag")]
    public GameObject languageTag;
    public GameObject instructionTag;
    public GameObject enterGameTag;
    public GameObject incrementTag;
    public GameObject decrementTag;
    public Text serialNumberText;

    [Header("Mobile Menu Objects")]
    public GameObject instructionPanel;
    public GameObject mobilePanel;
    public bool instructionPanelStatus;

    private InputField codeInput;
    private bool isJoining;

    // Long enough to read that the other player has joined.
    private const float AutoStartDelay = 1.5f;

    private void Awake()
    {
        if (mc && mc != this)
        {
            Destroy(this);
            return;
        }
        mc = this;
        instructionPanelStatus = false;

        codeInput = serialNumberTextUser.GetComponentInParent<InputField>(true);
        if (codeInput != null)
        {
            codeInput.contentType = InputField.ContentType.IntegerNumber;
            codeInput.characterLimit = RoomCode.Length;
        }
    }

    // Kept, because asking for the instance while the game closes would create a new one.
    private GameNetwork network;

    private void OnEnable()
    {
        network = GameNetwork.Instance;
        network.StatusChanged += OnNetworkStatusChanged;
    }

    private void OnDisable() => network.StatusChanged -= OnNetworkStatusChanged;

    // ---- VR ----

    /// <summary>Play: starts the server on this computer and shows the code the mobile player has to enter.</summary>
    public void SetUpGameVR()
    {
        playTag.SetActive(false);
        languageTag.SetActive(false);
        instructionTag.SetActive(false);
        // The code is generated now, so there is nothing to count up or down.
        incrementTag.SetActive(false);
        decrementTag.SetActive(false);

        string code = GameNetwork.Instance.HostRoom();
        serialNumberTextUser.text = GameNetwork.Instance.Status == NetworkStatus.Failed ? "Error" : code;
        serialNumberText.gameObject.SetActive(true);
        serialNumberTextUser.gameObject.SetActive(true);
        enterGameTag.SetActive(true);
        OnNetworkStatusChanged();
    }

    /// <summary>While the text is open its tag turns into the back button and the other tags are hidden.</summary>
    public void ToggleInstructionsVR(AboutPages about)
    {
        bool open = !about.gameObject.activeSelf;
        if (open)
            about.Open();
        else
            about.Close();
        playTag.SetActive(!open);
        languageTag.SetActive(!open);
        var label = instructionTag.GetComponentInChildren<LocalizedText>(true);
        if (open)
            label.Set("Back", "뒤로가기");
        else
            label.Set("About", "게임 소개");
    }

    public void LoadGameVR() => SceneManager.LoadScene("GreyboxV3");

    // ---- Mobile ----

    public void OpenSerialInputPanelMobile() => mobilePanel.SetActive(true);
    public void ActiveMobileSerialNumberInput() => mobilePanel.SetActive(true);

    /// <summary>Called when editing ends. Joining waits for the start button.</summary>
    public void InputSerialNumberMobile() { }

    /// <summary>Closes the open panel and stops looking for a room.</summary>
    public void BackToHome()
    {
        if (mobilePanel.activeSelf)
        {
            isJoining = false;
            GameNetwork.Instance.Leave();
            mobilePanel.SetActive(false);
        }
        if (instructionPanelStatus)
            InstructionPanelActivation();
    }

    public void LoadGameMobile()
    {
        NetworkStatus status = GameNetwork.Instance.Status;
        if (status == NetworkStatus.Searching || status == NetworkStatus.Connecting)
            return;
        isJoining = true;
        GameNetwork.Instance.JoinRoom(codeInput != null ? codeInput.text : serialNumberTextUser.text);
    }

    // ---- Shared ----

    public void InstructionPanelActivation()
    {
        instructionPanelStatus = !instructionPanelStatus;
        instructionPanel.SetActive(instructionPanelStatus);
    }

    public void QuitGame() => Application.Quit();

    private void OnNetworkStatusChanged()
    {
        bool connected = GameNetwork.Instance.Status == NetworkStatus.Connected;
        if (serialNumberText != null)
        {
            var label = serialNumberText.GetComponent<LocalizedText>();
            if (connected)
                label.Set("Player Ready:", "상대 접속 완료:");
            else
                label.Set("Room Code:", "방 번호:");
        }
        // Only the VR menu has this tag. The match starts there by itself once the phone has joined.
        if (playTag != null)
        {
            CancelInvoke(nameof(LoadGameVR));
            if (connected)
                Invoke(nameof(LoadGameVR), AutoStartDelay);
        }
        if (isJoining && connected)
        {
            isJoining = false;
            SceneManager.LoadScene("Greybox_mobile");
        }
    }
}
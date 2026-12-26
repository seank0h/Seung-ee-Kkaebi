using SeungeeKkaebi.Network;
using StarterAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Ends the match on the phone: shows the result, tells the VR player and returns to the home screen.</summary>
public class gameOver : MonoBehaviour
{
    public const float SecondsUntilHome = 15f;

    private const int KkaebiDefeated = 66;
    private const int KkaebiWon = 99;
    private const float WinDelay = 3f;

    public GameObject panel;
    public GameObject healthbar;
    public GameObject cursebar;
    public GameObject player;
    [Tooltip("Shown when Kkaebi, the player of this phone, wins")]
    public RawImage Kkaebi;
    [Tooltip("Shown when Seung-ee, the VR player, wins")]
    public RawImage Seung_ee;
    public Button status;

    private progressLiquid health;
    private progressLiquid curse;
    private bool ended;

    private void Start()
    {
        health = healthbar.GetComponent<progressLiquid>();
        curse = cursebar.GetComponent<progressLiquid>();
    }

    private void Update()
    {
        if (ended)
            return;
        if (health.getLevel() <= 1)
        {
            ended = true;
            player.GetComponent<ThirdPersonController>().MoveSpeed = 0;
            ShowResult(Seung_ee, KkaebiDefeated);
        }
        else if (curse.getLevel() >= 103)
        {
            ended = true;
            Invoke(nameof(Win), WinDelay);
        }
    }

    private void Win() => ShowResult(Kkaebi, KkaebiWon);

    private void ShowResult(RawImage picture, int result)
    {
        status.gameObject.SetActive(false);
        mobileClient.cl.setstartNPCMove(result);
        panel.SetActive(true);
        picture.gameObject.SetActive(true);
        Vibration.Vibrate(3000);
        Invoke(nameof(GoHome), SecondsUntilHome);
    }

    private void GoHome()
    {
        GameNetwork.Instance.Leave();
        SceneManager.LoadScene("MainMenuMobile");
    }
}
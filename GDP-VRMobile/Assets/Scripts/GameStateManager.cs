using SeungeeKkaebi.Network;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ends the match in VR: shows the result the phone reports and returns to the home screen.</summary>
public class GameStateManager : MonoBehaviour
{
    public float curseProgress;
    public int dokkaebiLives;
    public bool winLose;
    public bool playing;
    public GameObject BGMManagerEntity;

    public GameObject gaugeBall;

    public GameObject gameWin;
    public GameObject gameLose;
    public GameObject gameConditionCanvas;

    private void Start() => playing = true;

    private void Update()
    {
        if (!playing)
            return;
        if (mobile2vr.mobileToVRCl.GameWin())
            ShowResult(gameWin);
        else if (mobile2vr.mobileToVRCl.GameLose())
            ShowResult(gameLose);
    }

    private void ShowResult(GameObject picture)
    {
        playing = false;
        gaugeBall.GetComponent<MeshRenderer>().enabled = false;
        gameConditionCanvas.SetActive(true);
        picture.SetActive(true);
        Invoke(nameof(GoHome), gameOver.SecondsUntilHome);
    }

    private void GoHome()
    {
        GameNetwork.Instance.Leave();
        SceneManager.LoadScene("MainMenuVR");
    }
}
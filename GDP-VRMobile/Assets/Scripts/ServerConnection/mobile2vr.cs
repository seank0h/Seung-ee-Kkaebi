using System.Collections.Generic;
using UnityEngine;

/// <summary>Turns the state received from the mobile player into events of the VR scene.</summary>
public class mobile2vr : MonoBehaviour
{
    private const int KkaebiDefeated = 66;
    private const int KkaebiWon = 99;

    public static mobile2vr mobileToVRCl;

    public int life, startNPC, prop;
    public List<GameObject> NPCList;
    public bool dustStormState;
    public bool changePlayerMat;
    public bool gameWin;
    public bool gameLose;

    private NPCStunHandler[] stunHandlers;
    private NPCAlertHandler[] alertHandlers;
    private bool[] stunned;
    private string npcMaterial;
    private int dustStorm;
    private int playerMaterial;

    private void Awake()
    {
        if (mobileToVRCl && mobileToVRCl != this)
        {
            Destroy(this);
            return;
        }
        mobileToVRCl = this;

        int count = NPCList.Count;
        stunned = new bool[count];
        stunHandlers = new NPCStunHandler[count];
        alertHandlers = new NPCAlertHandler[count];
        for (int i = 0; i < count; i++)
        {
            stunHandlers[i] = NPCList[i].GetComponent<NPCStunHandler>();
            alertHandlers[i] = NPCList[i].GetComponent<NPCAlertHandler>();
        }
    }

    private void Start()
    {
        dustStorm = vrClient.cl.getDustStrom();
        playerMaterial = vrClient.cl.getPlayerMat();
        npcMaterial = vrClient.cl.getNPCMat();
    }

    private void Update()
    {
        life = vrClient.cl.getLife();
        prop = vrClient.cl.getProp();
        startNPC = vrClient.cl.getstartNPCMove();
        if (startNPC == KkaebiDefeated)
            gameWin = true;
        if (startNPC == KkaebiWon)
            gameLose = true;

        UpdatePlayerMaterial();
        UpdateDustStorm();
        UpdateNpcs();
    }

    private void UpdatePlayerMaterial()
    {
        int next = vrClient.cl.getPlayerMat();
        if (next == playerMaterial)
            return;
        playerMaterial = next;
        changePlayerMat = next != 0;
    }

    private void UpdateDustStorm()
    {
        int next = vrClient.cl.getDustStrom();
        if (next == dustStorm)
            return;
        dustStorm = next;
        dustStormState = next == 1;
        if (next == 0)
            vrClient.cl.setDustClean(0);
    }

    private void UpdateNpcs()
    {
        string next = vrClient.cl.getNPCMat();
        if (next == npcMaterial)
            return;
        npcMaterial = next;

        int count = Mathf.Min(NPCList.Count, next.Length);
        for (int i = 0; i < count; i++)
        {
            switch (next[i])
            {
                case '0':
                    alertHandlers[i].PatrolState();
                    break;
                case '1' when !stunned[i]:
                    stunned[i] = true;
                    stunHandlers[i].StunState();
                    break;
                case '2':
                    alertHandlers[i].AlertState();
                    break;
            }
        }
    }

    public int GetPropState() => prop;
    public bool DustStormInteraction() => dustStormState;
    public bool GhostBeingSeen() => changePlayerMat;
    public bool GameWin() => gameWin;
    public bool GameLose() => gameLose;
}
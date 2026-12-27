using SeungeeKkaebi.Network;
using UnityEngine;

/// <summary>VR side of the match: sends the VR player and mirrors the mobile player and the NPCs.</summary>
[DefaultExecutionOrder(-500)]
public class vrClient : MonoBehaviour
{
    private const float PoseInterval = 1f / 30f;
    private static readonly Vector3 PlayerOffset = new Vector3(0, 0.5f, 0);
    private static readonly Quaternion PlayerTurn = Quaternion.Euler(0, 180, 0);

    public static vrClient cl;

    [Header("VR to mobile")]
    public GameObject lHand;
    public GameObject rHand;
    public GameObject flare;
    public GameObject bat;

    [Header("Mobile to VR")]
    public GameObject player;
    public GameObject[] NPCs = new GameObject[5];

    private readonly PacketWriter writer = new PacketWriter();
    private readonly StateSync<VrState> outgoing = new StateSync<VrState>();
    private readonly StateSync<MobileState> incoming = new StateSync<MobileState>();
    private VrState local;
    private MobileState remote = new MobileState { Life = 2, NpcMove = -1, Curse = "0000", NpcMaterial = "00000" };
    private SmoothedPose playerPose;
    private SmoothedPose[] npcPoses;
    private byte? remoteId;
    private float nextPose;
    private float time;

    private void Awake()
    {
        if (cl && cl != this)
        {
            Destroy(this);
            return;
        }
        cl = this;
        npcPoses = new SmoothedPose[NPCs.Length];
    }

    private void OnEnable()
    {
        GameNetwork.Instance.DataReceived += OnData;
        GameNetwork.Instance.PlayerLeft += OnPlayerLeft;
    }

    private void OnDisable()
    {
        GameNetwork.Instance.DataReceived -= OnData;
        GameNetwork.Instance.PlayerLeft -= OnPlayerLeft;
    }

    private void Update()
    {
        if (incoming.TryTakeNext(out MobileState next))
            remote = next;

        playerPose.Advance(Time.deltaTime);
        playerPose.ApplyTo(player.transform);
        for (int i = 0; i < NPCs.Length; i++)
        {
            npcPoses[i].Advance(Time.deltaTime);
            npcPoses[i].ApplyTo(NPCs[i].transform);
        }
    }

    // After the game scripts, so that this frame's events and hand poses are the ones that are sent.
    private void LateUpdate()
    {
        local.BatEnabled = bat.activeSelf ? 1 : 0;
        local.FlareVector = flare.transform.position;
        if (outgoing.ShouldSend(local, Time.unscaledTime))
        {
            local.Write(writer.Reset());
            GameNetwork.Instance.Send(GameMessage.VrState, writer, true);
        }

        if (Time.unscaledTime < nextPose)
            return;
        nextPose = Time.unscaledTime + PoseInterval;
        new VrPose
        {
            LeftHandPosition = lHand.transform.position,
            RightHandPosition = rHand.transform.position,
            RightHandRotation = rHand.transform.rotation,
            BatPosition = bat.transform.position,
            BatRotation = bat.transform.rotation,
            Time = time,
        }.Write(writer.Reset());
        GameNetwork.Instance.Send(GameMessage.VrPose, writer, false);
    }

    private void OnData(PlayerInfo sender, byte message, PacketReader payload)
    {
        // One mobile player for now. With more, keep one remote state per sender id.
        if (sender.Role != PlayerRole.Mobile || (remoteId.HasValue && remoteId != sender.Id))
            return;
        remoteId = sender.Id;

        switch ((GameMessage)message)
        {
            case GameMessage.MobileState:
                MobileState state = MobileState.Read(ref payload);
                if (state.Curse.Length == 4 && state.NpcMaterial.Length == NPCs.Length)
                    incoming.Receive(state);
                break;
            case GameMessage.MobilePose:
                ReadPoses(ref payload);
                break;
        }
    }

    private void ReadPoses(ref PacketReader payload)
    {
        playerPose.SetTarget(payload.Vector3() + PlayerOffset, PlayerTurn * payload.Quaternion());
        int count = Mathf.Min(payload.Byte(), npcPoses.Length);
        for (int i = 0; i < count; i++)
            npcPoses[i].SetTarget(payload.Vector3(), payload.Quaternion());
    }

    private void OnPlayerLeft(PlayerInfo left)
    {
        if (remoteId != left.Id)
            return;
        remoteId = null;
        incoming.Reset();
    }

    public float getTime() => time;
    public void setTime(float value) => time = value;

    // Written by the mobile player.
    public string getNPCMat() => remote.NpcMaterial;
    public string getCurse() => remote.Curse;
    public int getstartNPCMove() => remote.NpcMove;
    public int getDustStrom() => remote.DustStorm;
    public int getLife() => remote.Life;
    public int getProp() => remote.Prop;
    public int getPlayerMat() => remote.PlayerMaterial;

    // Written by the VR player.
    public void setVRPos(int value) => local.VrPosition = value;
    public int getVRPos() => local.VrPosition;
    public void setIsFlare(int value) => local.Flare = value;
    public int getIsFlare() => local.Flare;
    public void setDustClean(int value) => local.DustClean = value;
    public int getDustClean() => local.DustClean;
    public void setCatchEvent(int value) => local.CatchEvent = value;
    public int getCatchEvent() => local.CatchEvent;
    public void setBulletCollision(int value) => local.BulletCollision = value;
    public int getBulletCollision() => local.BulletCollision;
}
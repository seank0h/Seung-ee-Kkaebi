using SeungeeKkaebi.Network;
using UnityEngine;

/// <summary>Mobile side of the match: sends the mobile player and the NPCs and mirrors the VR player.</summary>
[DefaultExecutionOrder(-500)]
public class mobileClient : MonoBehaviour
{
    private const float PoseInterval = 1f / 30f;

    public static mobileClient cl;

    [Header("Mobile to VR")]
    public GameObject player;
    public GameObject[] NPCs = new GameObject[5];

    [Header("VR to mobile")]
    public GameObject lHand;
    public GameObject rHand;
    public GameObject flare;
    public GameObject bat;

    private readonly PacketWriter writer = new PacketWriter();
    private readonly StateSync<MobileState> outgoing = new StateSync<MobileState>();
    private readonly StateSync<VrState> incoming = new StateSync<VrState>();
    private MobileState local = new MobileState { Life = 2, NpcMove = -1, Curse = "0000", NpcMaterial = "00000" };
    private VrState remote;
    private SmoothedPose leftHand;
    private SmoothedPose rightHand;
    private SmoothedPose batPose;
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
        if (incoming.TryTakeNext(out VrState next))
            remote = next;

        leftHand.Advance(Time.deltaTime);
        rightHand.Advance(Time.deltaTime);
        batPose.Advance(Time.deltaTime);
        if (leftHand.HasValue)
            lHand.transform.position = leftHand.Position;
        if (rightHand.HasValue)
            rHand.transform.position = rightHand.Position;
    }

    private void LateUpdate()
    {
        if (outgoing.ShouldSend(local, Time.unscaledTime))
        {
            local.Write(writer.Reset());
            GameNetwork.Instance.Send(GameMessage.MobileState, writer, true);
        }

        if (Time.unscaledTime < nextPose)
            return;
        nextPose = Time.unscaledTime + PoseInterval;
        WritePose(writer.Reset(), player.transform);
        writer.Byte((byte)NPCs.Length);
        foreach (GameObject npc in NPCs)
            WritePose(writer, npc.transform);
        GameNetwork.Instance.Send(GameMessage.MobilePose, writer, false);
    }

    private static void WritePose(PacketWriter w, Transform source)
    {
        w.Vector3(source.position);
        w.Quaternion(source.rotation);
    }

    private void OnData(PlayerInfo sender, byte message, PacketReader payload)
    {
        // One VR player for now. With more, keep one remote state per sender id.
        if (sender.Role != PlayerRole.VR || (remoteId.HasValue && remoteId != sender.Id))
            return;
        remoteId = sender.Id;

        switch ((GameMessage)message)
        {
            case GameMessage.VrState:
                VrState state = VrState.Read(ref payload);
                if (state.VrPosition >= 0 && state.VrPosition < 4)
                    incoming.Receive(state);
                break;
            case GameMessage.VrPose:
                VrPose pose = VrPose.Read(ref payload);
                leftHand.SetTarget(pose.LeftHandPosition, Quaternion.identity);
                rightHand.SetTarget(pose.RightHandPosition, pose.RightHandRotation);
                batPose.SetTarget(pose.BatPosition, pose.BatRotation);
                time = pose.Time;
                break;
        }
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
    public string getNPCMat() => local.NpcMaterial;
    public void setNPCMat(string value) => local.NpcMaterial = value;
    public string getCurse() => local.Curse;
    public void setCurse(string value) => local.Curse = value;
    public int getstartNPCMove() => local.NpcMove;
    public void setstartNPCMove(int value) => local.NpcMove = value;
    public int getDustStrom() => local.DustStorm;
    public void setDustStrom(int value) => local.DustStorm = value;
    public int getLife() => local.Life;
    public void setLife(int value) => local.Life = value;
    public int getProp() => local.Prop;
    public void setProp(int value) => local.Prop = value;
    public int getPlayerMat() => local.PlayerMaterial;
    public void setPlayerMat(int value) => local.PlayerMaterial = value;

    // Written by the VR player.
    public int getBatEnabled() => remote.BatEnabled;
    public Vector3 getBatPos() => batPose.Position;
    public Vector3 getBatRot() => batPose.HasValue ? batPose.Rotation.eulerAngles : Vector3.zero;
    public Vector3 getRHandRotation() => rightHand.HasValue ? rightHand.Rotation.eulerAngles : Vector3.zero;
    public Vector3 getLHand() => leftHand.Position;
    public Vector3 getRHand() => rightHand.Position;
    public Vector3 getFlare() => remote.FlareVector;
    public int getVRPos() => remote.VrPosition;
    public int getIsFlare() => remote.Flare;
    public int getDustClean() => remote.DustClean;
    public int getCatchEvent() => remote.CatchEvent;
    public int getBulletCollision() => remote.BulletCollision;
}
using UnityEngine;

/// <summary>
/// Adds Touch controllers next to hand tracking. The headset switches between them by itself, separately for
/// each hand. Touch buttons call the same actions as the hand gestures:
///   left index trigger  = bullet (hold to repeat)
///   left grip           = flare
///   right index trigger = bat
/// Teleport, menu tags and the dust storm work by touch, so they only need the hand objects to line up.
/// </summary>
public class VRControllerInput : MonoBehaviour
{
    private const float PressThreshold = 0.6f;

    // A tracked hand points its fingers along its x axis, a controller points along z. These turn everything
    // attached to the hand (touch volume, bat, muzzle, gauges) into a natural grip on the controller.
    private static readonly Quaternion LeftGrip = Quaternion.LookRotation(Vector3.up, Vector3.right);
    private static readonly Quaternion RightGrip = Quaternion.LookRotation(Vector3.down, Vector3.right);

    [Header("OVRHandPrefab objects below the hand anchors")]
    public Transform leftHand;
    public Transform rightHand;

    [Header("Actions (empty in the menu)")]
    public GestureShootBullet bullet;
    public GestureShootFlare flare;
    public GestureSpawner bat;

    private void Update()
    {
        bool leftHeld = IsHeld(OVRInput.Handedness.LeftHanded, OVRInput.Controller.LTouch);
        bool rightHeld = IsHeld(OVRInput.Handedness.RightHanded, OVRInput.Controller.RTouch);
        leftHand.localRotation = leftHeld ? LeftGrip : Quaternion.identity;
        rightHand.localRotation = rightHeld ? RightGrip : Quaternion.identity;

        if (leftHeld)
        {
            if (bullet != null && IsPressed(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.LTouch))
                bullet.OnShoot();
            if (flare != null && IsPressed(OVRInput.Axis1D.PrimaryHandTrigger, OVRInput.Controller.LTouch))
                flare.OnShoot();
        }
        if (rightHeld && bat != null && IsPressed(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch))
            bat.OnActivate();
    }

    private static bool IsHeld(OVRInput.Handedness hand, OVRInput.Controller touch) =>
        OVRInput.GetActiveControllerForHand(hand) == touch;

    private static bool IsPressed(OVRInput.Axis1D axis, OVRInput.Controller controller) =>
        OVRInput.Get(axis, controller) > PressThreshold;
}
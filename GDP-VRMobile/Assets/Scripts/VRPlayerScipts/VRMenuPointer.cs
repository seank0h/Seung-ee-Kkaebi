using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chooses the wisps of the VR menu, with tracked hands and with controllers: point at one and pinch (or pull the
/// index trigger), or touch it with the index finger (or the front of the controller).
/// </summary>
public class VRMenuPointer : MonoBehaviour
{
    [Serializable]
    public class Hand
    {
        public OVRInput.Handedness side;
        public OVRInput.Controller touch;
        public OVRHand hand;
        public OVRSkeleton skeleton;
        public Transform controllerAnchor;
        public LineRenderer line;
        public Transform dot;

        [NonSerialized] public bool wasPressed;
        [NonSerialized] public GameObject touched;
    }

    private const float RayLength = 4f;
    private const float FreeRayLength = 0.7f;
    private const float RayStart = 0.05f;
    private const float TouchDistance = 0.01f;
    // The ray hides this close to a wisp, where the finger is meant to touch.
    private const float NearDistance = 0.08f;
    private const float TriggerThreshold = 0.6f;
    private const float ControllerTip = 0.04f;
    // Keeps one gesture from also choosing what appears in its place.
    private const float PressInterval = 0.6f;
    private const float HoverScale = 1.18f;

    private static readonly Color Idle = new Color(1f, 0.96f, 0.84f, 0.45f);
    private static readonly Color Hover = new Color(1f, 0.76f, 0.2f, 1f);

    public MainMenuController menu;
    public AboutPages about;
    public Transform trackingSpace;
    public Hand[] hands;

    private readonly Dictionary<GameObject, Vector3> tags = new Dictionary<GameObject, Vector3>();
    private readonly HashSet<GameObject> hovered = new HashSet<GameObject>();
    private float nextPress;

    private void Start()
    {
        foreach (GameObject wisp in new[] { menu.playTag, menu.languageTag, menu.instructionTag, menu.enterGameTag,
                     about.previousTag, about.nextTag })
            tags[wisp] = wisp.transform.localScale;
    }

    private void Update()
    {
        hovered.Clear();
        foreach (Hand hand in hands)
        {
            bool hasRay = TryGetRay(hand, out Ray ray, out bool pressed);
            bool hasTip = TryGetTip(hand, out Vector3 tip);
            Process(hand, hasRay, ray, pressed, hasTip, tip);
        }
        foreach (KeyValuePair<GameObject, Vector3> wisp in tags)
        {
            Vector3 size = hovered.Contains(wisp.Key) ? wisp.Value * HoverScale : wisp.Value;
            wisp.Key.transform.localScale = Vector3.Lerp(wisp.Key.transform.localScale, size, Time.unscaledDeltaTime * 12f);
        }
    }

    private static bool HoldsController(Hand hand) => OVRInput.GetActiveControllerForHand(hand.side) == hand.touch;

    private bool TryGetRay(Hand hand, out Ray ray, out bool pressed)
    {
        if (HoldsController(hand))
        {
            ray = new Ray(hand.controllerAnchor.position, hand.controllerAnchor.forward);
            pressed = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, hand.touch) > TriggerThreshold;
            return true;
        }

        // The pointer pose is given in tracking space.
        Transform pose = hand.hand.PointerPose;
        ray = new Ray(trackingSpace.TransformPoint(pose.localPosition),
            trackingSpace.TransformDirection(pose.localRotation * Vector3.forward));
        pressed = hand.hand.GetFingerIsPinching(OVRHand.HandFinger.Index);
        return hand.hand.IsTracked && hand.hand.IsPointerPoseValid && !hand.hand.IsSystemGestureInProgress;
    }

    private static bool TryGetTip(Hand hand, out Vector3 tip)
    {
        tip = Vector3.zero;
        if (HoldsController(hand))
        {
            tip = hand.controllerAnchor.position + hand.controllerAnchor.forward * ControllerTip;
            return true;
        }
        if (!hand.hand.IsTracked || !hand.skeleton.IsInitialized || !hand.skeleton.IsDataValid)
            return false;

        OVRSkeleton.SkeletonType type = hand.skeleton.GetSkeletonType();
        bool openXr = type == OVRSkeleton.SkeletonType.XRHandLeft || type == OVRSkeleton.SkeletonType.XRHandRight;
        OVRSkeleton.BoneId wanted = openXr ? OVRSkeleton.BoneId.XRHand_IndexTip : OVRSkeleton.BoneId.Hand_IndexTip;
        foreach (OVRBone bone in hand.skeleton.Bones)
        {
            if (bone.Id != wanted)
                continue;
            tip = bone.Transform.position;
            return true;
        }
        return false;
    }

    private void Process(Hand hand, bool hasRay, Ray ray, bool pressed, bool hasTip, Vector3 tip)
    {
        GameObject touched = null;
        bool near = false;
        GameObject aimed = null;
        float length = RayLength;
        foreach (GameObject wisp in tags.Keys)
        {
            if (!wisp.activeInHierarchy)
                continue;
            Collider shape = wisp.GetComponent<Collider>();
            if (hasTip)
            {
                float distance = Vector3.Distance(shape.ClosestPoint(tip), tip);
                near |= distance < NearDistance;
                if (distance < TouchDistance)
                    touched = wisp;
            }
            if (hasRay && shape.Raycast(ray, out RaycastHit hit, length))
            {
                aimed = wisp;
                length = hit.distance;
            }
        }

        bool newTouch = touched != null && touched != hand.touched;
        bool newPress = pressed && !hand.wasPressed;
        hand.touched = touched;
        hand.wasPressed = pressed;

        bool showRay = hasRay && !near;
        Draw(hand, showRay, ray, aimed != null, length);
        if (touched != null)
            hovered.Add(touched);
        else if (showRay && aimed != null)
            hovered.Add(aimed);

        if (newTouch)
            Press(touched);
        else if (newPress && showRay && aimed != null)
            Press(aimed);
    }

    private static void Draw(Hand hand, bool visible, Ray ray, bool hits, float length)
    {
        hand.line.enabled = visible;
        hand.dot.gameObject.SetActive(visible && hits);
        if (!visible)
            return;
        Vector3 end = ray.GetPoint(hits ? length : FreeRayLength);
        hand.line.SetPosition(0, ray.GetPoint(RayStart));
        hand.line.SetPosition(1, end);
        Color color = hits ? Hover : Idle;
        hand.line.startColor = color;
        hand.line.endColor = hits ? color : new Color(color.r, color.g, color.b, 0f);
        hand.dot.position = end;
    }

    private void Press(GameObject wisp)
    {
        if (Time.unscaledTime < nextPress)
            return;
        nextPress = Time.unscaledTime + PressInterval;

        if (wisp == menu.playTag)
            menu.SetUpGameVR();
        else if (wisp == menu.languageTag)
            GameLanguage.IsKorean = !GameLanguage.IsKorean;
        else if (wisp == menu.instructionTag)
            menu.ToggleInstructionsVR(about);
        else if (wisp == about.previousTag)
            about.Previous();
        else if (wisp == about.nextTag)
            about.Next();
        else if (wisp == menu.enterGameTag)
            menu.LoadGameVR();
    }
}
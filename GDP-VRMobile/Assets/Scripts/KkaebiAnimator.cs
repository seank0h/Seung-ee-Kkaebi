using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Walk, run and idle motion for Kkaebi. The model has a skeleton but no animation clips, so the bones are
/// posed here from the speed the character really moves at. That works for the player on the phone and for the
/// copy in VR alike, without sending anything over the network.
/// </summary>
[DefaultExecutionOrder(100)]
public class KkaebiAnimator : MonoBehaviour
{
    private sealed class Bone
    {
        public Transform Transform;
        public Quaternion Rest;
    }

    [Tooltip("Speed in metres per second at which the full run is reached")]
    public float runSpeed = 5f;
    [Tooltip("Step cycles per second at full run")]
    public float runCadence = 2.4f;

    private const float TeleportSpeed = 30f;

    private readonly List<Bone> bones = new List<Bone>();
    private Bone hips, spine, chest, head;
    private Bone thighL, shinL, footL, thighR, shinR, footR;
    private Bone armL, foreArmL, armR, foreArmR;
    private Bone[] hair;
    private Vector3 hipsRestPosition;
    private Vector3 lastPosition;
    private float speed;
    private float phase;

    private void Awake()
    {
        var byName = new Dictionary<string, Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            byName[t.name] = t;

        // Parents before children, because the rotations are applied in world space.
        hips = Find(byName, "Bone");
        spine = Find(byName, "Bone.011");
        chest = Find(byName, "Bone.012");
        head = Find(byName, "Bone.020");
        hair = new[] { Find(byName, "Bone.026"), Find(byName, "Bone.027"), Find(byName, "Bone.028") };
        armL = Find(byName, "Bone.013");
        foreArmL = Find(byName, "Bone.015");
        armR = Find(byName, "Bone.014");
        foreArmR = Find(byName, "Bone.016");
        thighL = Find(byName, "Bone.006");
        shinL = Find(byName, "Bone.008");
        footL = Find(byName, "Bone.010");
        thighR = Find(byName, "Bone.005");
        shinR = Find(byName, "Bone.007");
        footR = Find(byName, "Bone.009");

        if (bones.Contains(null))
        {
            Debug.LogError("Kkaebi skeleton is incomplete, animation is off.", this);
            enabled = false;
            return;
        }
        hipsRestPosition = hips.Transform.localPosition;
    }

    private void OnEnable() => lastPosition = transform.position;

    private Bone Find(Dictionary<string, Transform> byName, string boneName)
    {
        Bone bone = byName.TryGetValue(boneName, out Transform t) ? new Bone { Transform = t, Rest = t.localRotation } : null;
        bones.Add(bone);
        return bone;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;
        moved.y = 0;
        float measured = moved.magnitude / dt;
        if (measured < TeleportSpeed)
            speed = Mathf.Lerp(speed, measured, 1f - Mathf.Exp(-10f * dt));
        Pose(speed, dt);
    }

    /// <summary>Poses the skeleton for one frame at the given speed.</summary>
    public void Pose(float metresPerSecond, float dt)
    {
        float run = Mathf.Clamp01(metresPerSecond / runSpeed);
        // Short, quick steps start early so that slow walking does not look like gliding.
        float move = Mathf.Clamp01(metresPerSecond / (runSpeed * 0.25f));
        phase = Mathf.Repeat(phase + dt * Mathf.Lerp(1.1f, runCadence, run) * move, 1f);

        foreach (Bone bone in bones)
            bone.Transform.localRotation = bone.Rest;

        // The model is imported facing backwards.
        Vector3 forward = -transform.forward;
        Vector3 up = transform.up;
        Vector3 right = Vector3.Cross(up, forward);

        float cycle = phase * Mathf.PI * 2f;
        float swing = Mathf.Sin(cycle) * move;
        float stride = Mathf.Lerp(24f, 42f, run);
        float breath = Mathf.Sin(Time.time * 2.2f) * (1f - move);

        // Lowest when the feet are apart, highest when they pass.
        float bob = -Mathf.Abs(Mathf.Sin(cycle)) * move * Mathf.Lerp(0.03f, 0.07f, run) + breath * 0.008f;
        hips.Transform.localPosition = hipsRestPosition;
        hips.Transform.position += up * bob;

        Turn(hips, right, Mathf.Lerp(0f, 10f, run) * move);
        Turn(spine, up, swing * 7f);
        Turn(chest, right, breath * 1.5f);
        Turn(head, right, -Mathf.Lerp(0f, 8f, run) * move - breath * 2f);
        Turn(head, up, -swing * 6f);
        for (int i = 0; i < hair.Length; i++)
        {
            float lag = cycle * 2f - 0.7f * (i + 1);
            Turn(hair[i], right, Mathf.Sin(lag) * 6f * move + run * 7f + Mathf.Sin(Time.time * 1.7f - i) * 2f);
        }

        Leg(thighL, shinL, footL, right, cycle, stride * move, move);
        Leg(thighR, shinR, footR, right, cycle + Mathf.PI, stride * move, move);
        Arm(armL, foreArmL, right, swing * stride, run, move);
        Arm(armR, foreArmR, right, -swing * stride, run, move);
    }

    private static void Leg(Bone thigh, Bone shin, Bone foot, Vector3 right, float cycle, float stride, float move)
    {
        // A negative angle around the right axis brings the leg forward.
        float thighAngle = -Mathf.Sin(cycle) * stride;
        // The knee bends while the leg travels forward.
        float knee = Mathf.Max(0f, Mathf.Cos(cycle)) * stride * 1.5f + 4f * move;
        Turn(thigh, right, thighAngle);
        Turn(shin, right, knee);
        Turn(foot, right, -thighAngle * 0.4f - knee * 0.4f);
    }

    private static void Arm(Bone arm, Bone foreArm, Vector3 right, float angle, float run, float move)
    {
        Turn(arm, right, angle * 0.9f);
        Turn(foreArm, right, -Mathf.Lerp(8f, 45f, run) * move);
    }

    private static void Turn(Bone bone, Vector3 axis, float angle) =>
        bone.Transform.rotation = Quaternion.AngleAxis(angle, axis) * bone.Transform.rotation;
}
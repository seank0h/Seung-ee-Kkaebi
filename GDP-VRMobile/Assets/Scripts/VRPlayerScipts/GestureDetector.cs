using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public struct Gesture
{
    public string name;
    /// <summary>Bone positions relative to the hand root, in OVR hand skeleton order.</summary>
    public List<Vector3> fingerDatas;
    public UnityEvent onRecognized;
}

/// <summary>Compares the tracked hand with recorded poses and fires the event of the closest match.</summary>
public class GestureDetector : MonoBehaviour
{
    [Header("Largest distance of a bone from the recorded pose, in metres")]
    public float threshold = 0.05f;

    [Header("Hand Skeleton")]
    public OVRSkeleton skeleton;

    [Header("List of Gestures")]
    public List<Gesture> gestures;

    [Header("Press Space in play mode to record the current hand pose")]
    public bool debugMode = true;

    [Header("Not Recognized Event")]
    public UnityEvent notRecognize;

    private Vector3[] pose = new Vector3[0];
    private int current = -1;

    private void Update()
    {
        // While a controller is held, or tracking is lost, the bones keep their last pose and must not fire.
        int match = -1;
        if (skeleton.IsInitialized && skeleton.IsDataValid)
        {
            ReadPose();
            if (debugMode && Input.GetKeyDown(KeyCode.Space))
                Record();
            match = FindMatch();
        }

        if (match >= 0)
        {
            if (match != current)
                Debug.Log("Gesture: " + gestures[match].name);
            // Fires every frame while the pose is held. The actions have their own cooldowns.
            gestures[match].onRecognized?.Invoke();
        }
        else if (current >= 0)
        {
            notRecognize?.Invoke();
        }
        current = match;
    }

    private void ReadPose()
    {
        IList<OVRBone> bones = skeleton.Bones;
        if (pose.Length != bones.Count)
            pose = new Vector3[bones.Count];
        Transform root = skeleton.transform;
        for (int i = 0; i < pose.Length; i++)
            pose[i] = root.InverseTransformPoint(bones[i].Transform.position);
    }

    private int FindMatch()
    {
        int best = -1;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < gestures.Count; i++)
        {
            float distance = DistanceTo(gestures[i].fingerDatas);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Sum of the bone distances, or infinity when any bone is further away than the threshold.</summary>
    private float DistanceTo(List<Vector3> recorded)
    {
        if (pose.Length == 0 || recorded.Count != pose.Length)
            return float.PositiveInfinity;
        float sum = 0;
        for (int i = 0; i < pose.Length; i++)
        {
            float distance = Vector3.Distance(pose[i], recorded[i]);
            if (distance > threshold)
                return float.PositiveInfinity;
            sum += distance;
        }
        return sum;
    }

    private void Record() =>
        gestures.Add(new Gesture { name = "New Gesture", fingerDatas = new List<Vector3>(pose), onRecognized = new UnityEvent() });
}
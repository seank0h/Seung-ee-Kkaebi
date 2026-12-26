using System.Collections;
using UnityEngine;

/// <summary>Turns the index fingertip physics capsule of a tracked hand into a trigger.</summary>
public class FingerTipPokeInteraction : MonoBehaviour
{
    [SerializeField] private OVRSkeleton handSkeleton;

    private IEnumerator Start()
    {
        if (handSkeleton == null)
            handSkeleton = GetComponentInParent<OVRSkeleton>();
        if (handSkeleton == null)
            yield break;

        while (!handSkeleton.IsInitialized)
            yield return null;

        foreach (var capsule in handSkeleton.Capsules)
        {
            if (capsule.BoneIndex != (short)OVRSkeleton.BoneId.Hand_Index3)
                continue;
            capsule.CapsuleCollider.gameObject.AddComponent<BoneTriggerLogic>();
            capsule.CapsuleCollider.isTrigger = true;
        }
    }
}
using UnityEngine;

/// <summary>
/// Keeps its children where the player can reach them: this object sits at the headset, turned the way the player
/// faces. It stays still during normal head movement, so that something can be touched while looking around, and
/// catches up when the player moves away or turns around.
/// </summary>
public class HeadAnchor : MonoBehaviour
{
    [Tooltip("CenterEyeAnchor of the camera rig")]
    public Transform head;
    [Tooltip("Metres the head may move before this follows")]
    public float moveTolerance = 0.2f;
    [Tooltip("Degrees the head may turn before this follows")]
    public float turnTolerance = 75f;
    [Tooltip("Do not move while the player is clearing the dust storm")]
    public bool holdInDustStorm;

    private const float FollowSpeed = 5f;

    private bool placed;
    private bool following;
    private OVRDisplay display;

    private void Start()
    {
        display = OVRManager.display;
        if (display != null)
            display.RecenteredPose += PlaceAgain;
        OVRManager.HMDMounted += PlaceAgain;
    }

    private void OnDestroy()
    {
        if (display != null)
            display.RecenteredPose -= PlaceAgain;
        OVRManager.HMDMounted -= PlaceAgain;
    }

    /// <summary>Moves to the head at once in the next frame.</summary>
    public void PlaceAgain() => placed = false;

    private void LateUpdate()
    {
        // Without a tracked headset the layout stays as it is in the scene.
        if (head.localPosition == Vector3.zero && head.localRotation == Quaternion.identity)
            return;
        if (holdInDustStorm && VRDustParticleEffect.VRdpe != null && VRDustParticleEffect.VRdpe.effectOn)
            return;

        Vector3 position = transform.parent.InverseTransformPoint(head.position);
        Vector3 forward = transform.parent.InverseTransformDirection(head.forward);
        forward.y = 0f;
        // Looking straight up or down says nothing about the direction of the body.
        Quaternion rotation = forward.sqrMagnitude > 0.05f ? Quaternion.LookRotation(forward) : transform.localRotation;

        if (!placed)
        {
            transform.localPosition = position;
            transform.localRotation = rotation;
            placed = true;
            following = false;
            return;
        }

        float distance = Vector3.Distance(transform.localPosition, position);
        float angle = Quaternion.Angle(transform.localRotation, rotation);
        if (distance > moveTolerance || angle > turnTolerance)
            following = true;
        if (!following)
            return;

        float step = 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, position, step);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, rotation, step);
        if (distance < 0.02f && angle < 3f)
            following = false;
    }
}
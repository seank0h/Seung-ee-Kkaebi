using UnityEngine;

/// <summary>A flare of the VR player. Kkaebi can be seen inside its light and for a moment after leaving it.</summary>
public class flare : MonoBehaviour
{
    private const float Lifetime = 10f;
    private const float RevealAfterLeaving = 5f;

    private AudioSource flareAudio;
    private bool revealing;

    private void Start()
    {
        flareAudio = GetComponent<AudioSource>();
        Destroy(gameObject, Lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Dokkaebi"))
            return;
        revealing = true;
        KkaebiReveal.Show(this);
        if (flareAudio != null)
            flareAudio.Play();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Dokkaebi"))
            StopRevealing();
    }

    // A flare that burns out around Kkaebi gets no exit event.
    private void OnDestroy() => StopRevealing();

    private void StopRevealing()
    {
        if (!revealing)
            return;
        revealing = false;
        KkaebiReveal.Hide(this, RevealAfterLeaving);
    }
}
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    // Plays one of several clips at random, at a slightly random pitch, so a sound that repeats (scribbles, clicks,
    // footsteps) doesn't sound the same each time. Call Play from a UnityEvent.
    [RequireComponent(typeof(AudioSource))]
    public class RandomSound : MonoBehaviour
    {
        [Tooltip("One is picked at random each time.")]
        [SerializeField] private AudioClip[] clips;
        [Tooltip("The pitch is picked between these each time. 1 is the clip's own pitch.")]
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        [Tooltip("Never plays the same clip twice in a row (when there's more than one).")]
        [SerializeField] private bool avoidRepeat = true;

        private AudioSource source;
        private int lastIndex = -1;

        private AudioSource Source => source != null ? source : source = GetComponent<AudioSource>();

        [ContextMenu("Play")]
        public void Play()
        {
            if (clips == null || clips.Length == 0) return;

            int index = Random.Range(0, clips.Length);
            if (avoidRepeat && clips.Length > 1 && index == lastIndex)
                index = (index + Random.Range(1, clips.Length)) % clips.Length;
            lastIndex = index;

            var clip = clips[index];
            if (clip == null) return;
            Source.pitch = Random.Range(pitchRange.x, pitchRange.y);
            Source.PlayOneShot(clip);
        }
    }
}

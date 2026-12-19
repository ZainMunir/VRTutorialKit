using System;
using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// A reminder that plays when something calls Play(), but only while this object is active, at most once per
    /// cooldown and up to a set number of times. Several nudges can listen to the same event: put each in the
    /// Active During Beat list of the beat it belongs to, and only the current beat's nudge plays.
    /// </summary>
    public class Nudge : MonoBehaviour
    {
        [Tooltip("Least time between two plays, in seconds. Calls in between are ignored.")]
        [SerializeField, Min(0f)] private float cooldown = 15f;

        [Tooltip("Most times it plays; 0 for no limit.")]
        [SerializeField, Min(0)] private int maxPlays;

        [Tooltip("Raised when the nudge plays, e.g. to a narration line or guidance.")]
        public UnityEvent onPlay;

        private float lastPlayed = float.NegativeInfinity;

        public int Plays { get; private set; }

        public static event Action<Nudge> AnyPlayed;

        // A UnityEvent still calls into inactive objects, so the check is here.
        public void Play()
        {
            if (!isActiveAndEnabled) return;
            if (maxPlays > 0 && Plays >= maxPlays) return;
            if (Time.unscaledTime < lastPlayed + cooldown) return;

            lastPlayed = Time.unscaledTime;
            Plays++;
            AnyPlayed?.Invoke(this);
            onPlay?.Invoke();
        }

        [ContextMenu("Play")]
        private void PlayFromMenu() => Play();
    }
}

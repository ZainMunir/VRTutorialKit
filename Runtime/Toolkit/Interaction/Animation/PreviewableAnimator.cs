using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Shared sequencing for components that animate a transform between a closed and an open
    /// pose: the same animation runs from a coroutine in play mode and from
    /// <see cref="EditorPreviewDriver"/> in the editor, so a pose can be previewed and reverted
    /// while authoring.
    ///
    /// Subclasses decide what a pose is and how to interpolate towards it; everything about
    /// sequencing — timing, easing hand-off, events, undo, the preview hold and revert, and not
    /// letting two animations run at once — lives here.
    /// </summary>
    public abstract class PreviewableAnimator : MonoBehaviour
    {
        [Header("Animation")]
        [Tooltip("Animations per second: a pose change takes 1/speed seconds. 0 snaps instantly.")]
        public float speed = 2f;
        [Tooltip("Let a new state cut into an animation that is still playing, turning it around from wherever it is. " +
                 "Leave off for doors, where a second press mid-swing should be ignored. Turn on for anything that " +
                 "follows a held input, such as a trigger, so letting go early is never missed, and for buttons " +
                 "driven by Pulse, so a press while one is springing back is counted.")]
        public bool interruptible = false;

        [Header("Preview")]
        [Tooltip("Seconds the preview holds the open pose before reverting.")]
        public float previewHoldDuration = 1f;

        [Header("Events")]
        public UnityEvent OnOpened;
        public UnityEvent OnClosed;
        public UnityEvent<bool> OnOpenChanged;

        protected bool isOpen = false;
        protected bool isAnimating = false;

        private Coroutine activeRoutine;
        // Set by Pulse: close again as soon as the open pose is reached.
        private bool closeWhenOpened;

        public bool IsOpen => isOpen;

        protected float Duration => speed > 0f ? 1f / speed : 0f;

        /// <summary>Label for the editor undo entry when a pose is kept rather than reverted.</summary>
        protected abstract string UndoLabel { get; }

        /// <summary>
        /// Resolve whatever the animation needs and cache the start and end poses. Return false to
        /// abort, having reported why. Called before every animation, so inspector edits take effect.
        /// </summary>
        protected abstract bool BeginAnimation(bool open);

        /// <summary>Apply linear progress in 0..1. Easing is the subclass's business.</summary>
        protected abstract void ApplyProgress(float progress);

        protected abstract object CaptureRevertState();
        protected abstract void ApplyRevertState(object state);

        /// <summary>False once the animation can no longer be applied, which stops a preview.</summary>
        protected virtual bool IsAlive => this != null;

        public void Toggle() => SetState(!isOpen);

        [ContextMenu("Preview")]
        public void Preview() => Play(true, revertAfterwards: true);

        public void SetState(bool open)
        {
            if (isOpen == open) return;
            // Subclasses start each animation from the current pose, so cutting in never drifts.
            if (isAnimating && !interruptible) return;
            isOpen = open;
            if (!open) closeWhenOpened = false;
            Play(open, revertAfterwards: false);
        }

        /// <summary>
        /// Opens, then closes again as soon as the open pose is reached: a press that always plays out in full,
        /// however short the input, such as a button. Raises OnOpened as it starts down, like SetState(true).
        /// Pulsing while it is opening changes nothing; pulsing while it closes turns it around if Interruptible
        /// is on and is ignored if not. In edit mode it plays the preview instead.
        /// </summary>
        public void Pulse()
        {
            if (!Application.isPlaying)
            {
                Preview();
                return;
            }

            SetState(true);
            closeWhenOpened = isOpen; // false if the open was refused (closing and not Interruptible)

            // Already resting open, e.g. left there by SetState(true): it has arrived, so close now.
            if (closeWhenOpened && !isAnimating) CloseAfterPulse();
        }

        private void CloseAfterPulse()
        {
            closeWhenOpened = false;
            SetState(false);
        }

        protected void Play(bool open, bool revertAfterwards)
        {
            if (Application.isPlaying)
            {
                if (activeRoutine != null) StopCoroutine(activeRoutine);
                activeRoutine = StartCoroutine(AnimateRoutine(open, revertAfterwards));
                return;
            }

#if UNITY_EDITOR
            EditorPlay(open, revertAfterwards);
#endif
        }

        private void InvokeStateEvent(bool open)
        {
            if (open) OnOpened.Invoke(); else OnClosed.Invoke();
            OnOpenChanged?.Invoke(open);
        }

        private IEnumerator AnimateRoutine(bool open, bool revertAfterwards)
        {
            if (!BeginAnimation(open))
            {
                activeRoutine = null;
                yield break;
            }

            object revertState = CaptureRevertState();
            float duration = Duration;

            isAnimating = true;
            if (!revertAfterwards) InvokeStateEvent(open);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                ApplyProgress(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            ApplyProgress(1f);
            isAnimating = false;
            activeRoutine = null;

            if (!revertAfterwards)
            {
                if (open && closeWhenOpened) CloseAfterPulse();
                yield break;
            }

            yield return new WaitForSeconds(previewHoldDuration);
            ApplyRevertState(revertState);
        }

        private void OnDisable()
        {
            // Turning the object off stops its coroutines; without this an animation that was cut short would
            // count as still playing, and a non-interruptible animator would refuse every state after.
            activeRoutine = null;
            isAnimating = false;
            closeWhenOpened = false;
#if UNITY_EDITOR
            StopEditorPlay();
#endif
        }

#if UNITY_EDITOR
        private readonly EditorPreviewDriver preview = new EditorPreviewDriver();

        private void EditorPlay(bool open, bool revertAfterwards)
        {
            StopEditorPlay();

            if (!BeginAnimation(open)) return;

            object revertState = CaptureRevertState();

            isAnimating = true;
            if (!revertAfterwards)
            {
                // The pose survives the animation, so keep it undoable.
                UnityEditor.Undo.RecordObject(transform, UndoLabel);
                InvokeStateEvent(open);
            }

            preview.Play(
                Duration,
                previewHoldDuration,
                revertAfterwards,
                isAlive: () => IsAlive,
                apply: ApplyProgress,
                revert: () => ApplyRevertState(revertState),
                onStopped: StopEditorPlay);
        }

        private void StopEditorPlay()
        {
            isAnimating = false;
            preview.Stop();
        }
#endif
    }
}

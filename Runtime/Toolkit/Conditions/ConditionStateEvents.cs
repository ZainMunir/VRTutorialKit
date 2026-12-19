using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Follows a condition both ways: onMet when it becomes met, onUnmet when it stops being met, and onChanged with
    /// the new state either way. A condition's own onAction fires only when it becomes met; this also follows it back,
    /// e.g. a pad that turns while the player is on the balcony and turns back when they leave
    /// (bind onChanged to HingeAnimator.SetState, dynamic bool).
    /// Put this on the object it drives, not on the condition's object: when both turn off together, Unity doesn't
    /// say which goes first, and this could stop listening before the condition reports that it's no longer met.
    /// </summary>
    public class ConditionStateEvents : MonoBehaviour
    {
        [SerializeField] private ConditionSourceBase condition;
        [Tooltip("Swap met and unmet, e.g. to drive something while the player is NOT in a volume.")]
        [SerializeField] private bool invert;
        [Tooltip("Raise the current state when this is turned on, so whatever it drives starts in step. " +
                 "Untick to raise only changes.")]
        [SerializeField] private bool raiseOnEnable = true;

        [Header("Events")]
        [Tooltip("The condition became met (unmet if Invert is ticked).")]
        public UnityEvent onMet;
        [Tooltip("The condition stopped being met (became met if Invert is ticked).")]
        public UnityEvent onUnmet;
        [Tooltip("True when met, false when not. Bind one call here, e.g. HingeAnimator.SetState (dynamic bool), " +
                 "instead of the two above.")]
        public UnityEvent<bool> onChanged;

        private ConditionSourceBase subscribed;

        private void OnEnable()
        {
            if (condition == null)
            {
                KitLog.Error(this, "has no condition assigned.");
                return;
            }

            subscribed = condition;
            subscribed.ConditionStateChanged += OnConditionStateChanged;
            if (raiseOnEnable) Raise(subscribed.IsConditionMet);
        }

        private void OnDisable()
        {
            // ReferenceEquals, not ==: a destroyed component's managed event is still safe to unsubscribe from.
            if (ReferenceEquals(subscribed, null)) return;
            subscribed.ConditionStateChanged -= OnConditionStateChanged;
            subscribed = null;
        }

        private void OnConditionStateChanged(bool met) => Raise(met);

        private void Raise(bool met)
        {
            bool state = invert ^ met;
            (state ? onMet : onUnmet).Invoke();
            onChanged.Invoke(state);
        }
    }
}

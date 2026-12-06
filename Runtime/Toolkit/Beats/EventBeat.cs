using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    public class EventBeat : Beat
    {
        [SerializeField] private UnityEvent onEnter;
        [SerializeField] private UnityEvent onCompleted;
        [SerializeField] private UnityEvent onExit;

        [Tooltip("Complete as soon as the beat is entered, after onEnter. For beats that only set something up.")]
        [SerializeField] private bool completeOnEnter = false;

        public override void OnEnter()
        {
            onEnter.Invoke();
            if (completeOnEnter)
            {
                Complete();
            }
        }

        protected override void OnComplete() => onCompleted.Invoke();

        public override void OnExit() => onExit.Invoke();
    }
}

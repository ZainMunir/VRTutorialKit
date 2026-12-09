using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class EventBeat : Beat
    {
        [Tooltip("Complete as soon as the beat is entered, after onEnter. For beats that only set something up.")]
        [SerializeField] private bool completeOnEnter = false;

        public override void OnEnter()
        {
            if (completeOnEnter)
            {
                Complete();
            }
        }
    }
}

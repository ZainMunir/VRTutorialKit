using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ParticleGuidance : GuidanceProvider
    {
        [SerializeField] private ParticleSystem particles;

        [SerializeField] private float delayAfterPrevious = 10f;
        public override float DelayAfterPrevious => delayAfterPrevious;

        public override void EnableGuidance()
        {
            if (particles != null) particles.Play();
        }

        public override void DisableGuidance()
        {
            if (particles != null) particles.Stop();
        }
    }
}

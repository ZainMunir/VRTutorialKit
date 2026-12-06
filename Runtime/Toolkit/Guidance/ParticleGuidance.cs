using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ParticleGuidance : GuidanceProvider
    {
        [SerializeField] private ParticleSystem particles;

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

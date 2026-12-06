using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ProgressFlipper : MonoBehaviour, IProgressProvider
    {
        private float progress = 0f;
        public float Progress => progress;
        public void FlipProgress()
        {
            KitLog.Info(this, $"flipping progress from {progress} to {1f - progress}.");
            progress = 1f - progress;
        }
    }
}
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ProgressDrivenEffect : MonoBehaviour
    {
        [SerializeField, RequireInterface(typeof(IProgressProvider))] private MonoBehaviour progressProvider;
        [SerializeField] private ProgressEffect[] effects;

        private IProgressProvider cachedProvider;

        private void Awake()
        {
            if (progressProvider == null)
            {
                KitLog.Error(this, "is missing a progress provider reference.");
                return;
            }

            cachedProvider = progressProvider as IProgressProvider;
            if (cachedProvider == null)
            {
                KitLog.Error(this, $"needs a component implementing {nameof(IProgressProvider)}.");
            }
        }

        private void Update()
        {
            if (cachedProvider == null) return;

            float progress = cachedProvider.Progress;
            foreach (var effect in effects)
            {
                if (effect != null)
                {
                    effect.ApplyProgress(progress);
                }
            }
        }
    }
}
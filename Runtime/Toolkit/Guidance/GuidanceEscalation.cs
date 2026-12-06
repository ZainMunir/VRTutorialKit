using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class GuidanceEscalation : MonoBehaviour
    {
        [Tooltip("Turned on in order, each after its own delay. Earlier levels stay on.")]
        [FormerlySerializedAs("guidanceProviders")]
        [SerializeField] private GuidanceProvider[] providers;

        [Tooltip("Start when this object is enabled, e.g. as part of a beat's Active During Beat. Always stops when disabled.")]
        [SerializeField] private bool startOnEnable = false;

        private Coroutine escalation;
        private int level;

        public bool IsRunning => escalation != null;

        public static event Action<GuidanceEscalation> AnyStarted;
        public static event Action<GuidanceEscalation, int, GuidanceProvider> AnyEscalated;
        public static event Action<GuidanceEscalation, int> AnyStopped;

        private void Awake() => DisableAll();

        private void OnEnable()
        {
            if (startOnEnable) StartGuidance();
        }

        private void OnDisable() => StopGuidance();

        [ContextMenu("Start Guidance")]
        public void StartGuidance()
        {
            StopGuidance();
            level = 0;
            AnyStarted?.Invoke(this);
            escalation = StartCoroutine(Escalate());
        }

        [ContextMenu("Stop Guidance")]
        public void StopGuidance()
        {
            if (escalation != null)
            {
                StopCoroutine(escalation);
                escalation = null;
                AnyStopped?.Invoke(this, level);
            }
            DisableAll();
        }

        private IEnumerator Escalate()
        {
            if (providers == null) yield break;

            for (int i = 0; i < providers.Length; i++)
            {
                if (providers[i] == null) continue;

                yield return new WaitForSeconds(providers[i].DelayAfterPrevious);
                providers[i].EnableGuidance();
                level = i + 1;
                AnyEscalated?.Invoke(this, i, providers[i]);
            }
        }

        private void DisableAll()
        {
            if (providers == null) return;

            foreach (var provider in providers)
            {
                if (provider != null) provider.DisableGuidance();
            }
        }
    }
}

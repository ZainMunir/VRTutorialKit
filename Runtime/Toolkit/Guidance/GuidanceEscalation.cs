using System;
using System.Collections;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class GuidanceEscalation : MonoBehaviour
    {
        [SerializeField] private GuidanceProvider[] guidanceProviders;
        private Coroutine _escalationCoroutine;
        private int _level;

        public static event Action<GuidanceEscalation> AnyStarted;
        public static event Action<GuidanceEscalation, int, GuidanceProvider> AnyEscalated;
        public static event Action<GuidanceEscalation, int> AnyStopped;

        private void Start()
        {
            DisableAll();
        }

        public void EnableEffect()
        {
            DisableAll();
            _level = 0;
            AnyStarted?.Invoke(this);
            _escalationCoroutine = StartCoroutine(Escalate());
        }

        public void DisableEffect()
        {
            if (_escalationCoroutine != null)
            {
                StopCoroutine(_escalationCoroutine);
                _escalationCoroutine = null;
                AnyStopped?.Invoke(this, _level);
            }

            DisableAll();
        }

        private IEnumerator Escalate()
        {
            if (guidanceProviders == null) yield break;

            for (int i = 0; i < guidanceProviders.Length; i++)
            {
                if (guidanceProviders[i] == null) continue;

                yield return new WaitForSeconds(guidanceProviders[i].DelayAfterPrevious);
                guidanceProviders[i].EnableGuidance();
                _level = i + 1;
                AnyEscalated?.Invoke(this, i, guidanceProviders[i]);
            }
        }

        private void DisableAll()
        {
            if (guidanceProviders == null) return;

            for (int i = 0; i < guidanceProviders.Length; i++)
            {
                if (guidanceProviders[i] == null) continue;

                guidanceProviders[i].DisableGuidance();
            }
        }
    }
}

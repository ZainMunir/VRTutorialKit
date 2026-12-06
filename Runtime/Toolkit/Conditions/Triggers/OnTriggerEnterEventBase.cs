using System;
using UnityEngine;
using UnityEngine.Events;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(Collider))]
    public abstract class OnTriggerEnterEventBase : MonoBehaviour
    {
        public static event Action<OnTriggerEnterEventBase, GameObject> AnyTriggered;

        private Collider triggerCollider;

        [Tooltip("Time in seconds to wait after enabling before checking for collisions. Prevents triggering on spawn.")]
        [SerializeField] private float startDelay = 0.5f;
        private float timeEnabled;

        public UnityEvent onTriggered;
        public UnityEvent<GameObject> onTriggeredWith;

        protected virtual void Awake()
        {
            triggerCollider = GetComponent<Collider>();
            if (!triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{GetType().Name}] Collider on '{name}' is not a trigger; setting isTrigger.", this);
                triggerCollider.isTrigger = true;
            }
        }

        protected virtual void OnEnable()
        {
            timeEnabled = Time.time;
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (Time.time < timeEnabled + startDelay) return;

            GameObject matched = Match(other);
            if (matched != null)
            {
                onTriggered?.Invoke();
                onTriggeredWith?.Invoke(matched);
                AnyTriggered?.Invoke(this, matched);
            }
        }

        // Returns the object that satisfied the condition, or null if the collider doesn't match.
        protected abstract GameObject Match(Collider other);
    }
}

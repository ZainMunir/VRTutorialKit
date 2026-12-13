using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(Collider))]
    public abstract class OnTriggerEnterEventBase : MonoBehaviour
    {
        public enum HoldRequirement
        {
            Any,
            Held,
            NotHeld
        }

        public static event Action<OnTriggerEnterEventBase, GameObject> AnyTriggered;

        private Collider triggerCollider;

        [Tooltip("Time in seconds to wait after enabling before checking for collisions. Prevents triggering on spawn.")]
        [SerializeField] private float startDelay = 0.5f;
        private float timeEnabled;

        [Tooltip("Any: fire on entry. Held / NotHeld: fire once the matched object is inside AND held by a hand (or not). " +
                 "Re-checked whenever it is grabbed or released while inside; fires at most once per entry. " +
                 "Socket selection does not count as held.")]
        [SerializeField] private HoldRequirement holdRequirement = HoldRequirement.Any;

        public UnityEvent onTriggered;
        public UnityEvent<GameObject> onTriggeredWith;

        // Only used when holdRequirement != Any.
        private class Occupant
        {
            public GameObject matched;
            public XRGrabInteractable interactable;
            public int colliderCount;
            public bool fired; // also set for objects that entered during startDelay, so they never fire this stay
        }

        private readonly Dictionary<GameObject, Occupant> occupants = new Dictionary<GameObject, Occupant>();
        private readonly List<Occupant> scratch = new List<Occupant>();
        private bool reevaluate;

        protected virtual void Awake()
        {
            triggerCollider = GetComponent<Collider>();
            if (!triggerCollider.isTrigger)
            {
                KitLog.Warn(this, "collider is not a trigger; setting isTrigger.");
                triggerCollider.isTrigger = true;
            }
        }

        protected virtual void OnEnable()
        {
            timeEnabled = Time.time;
        }

        protected virtual void OnDisable()
        {
            ClearOccupants();
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            if (holdRequirement == HoldRequirement.Any)
            {
                if (Time.time < timeEnabled + startDelay) return;

                GameObject matched = Match(other);
                if (matched != null) Fire(matched);
                return;
            }

            // Unity sends trigger messages to disabled components; don't track while disabled.
            if (!isActiveAndEnabled) return;

            GameObject match = Match(other);
            if (match == null) return;

            if (occupants.TryGetValue(match, out Occupant existing))
            {
                existing.colliderCount++;
                return;
            }

            var occupant = new Occupant
            {
                matched = match,
                interactable = match.GetComponentInParent<XRGrabInteractable>(),
                colliderCount = 1,
                fired = Time.time < timeEnabled + startDelay
            };

            if (occupant.interactable != null)
            {
                occupant.interactable.selectEntered.AddListener(OnSelectChanged);
                occupant.interactable.selectExited.AddListener(OnSelectChanged);
            }
            else if (holdRequirement == HoldRequirement.Held)
            {
                KitLog.Warn(this, $"'{match.name}' has no XRGrabInteractable, so it can never be held; this trigger will not fire for it.", match);
            }

            occupants.Add(match, occupant);
            Evaluate(occupant);
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            if (holdRequirement == HoldRequirement.Any) return;

            GameObject match = Match(other);
            if (match == null || !occupants.TryGetValue(match, out Occupant occupant)) return;

            if (--occupant.colliderCount > 0) return;
            RemoveOccupant(occupant);
        }

        protected virtual void LateUpdate()
        {
            if (occupants.Count == 0) return;

            // Disabled/destroyed objects never send OnTriggerExit; drop them so a later re-entry starts fresh.
            scratch.Clear();
            foreach (var occupant in occupants.Values)
            {
                if (occupant.matched == null || !occupant.matched.activeInHierarchy)
                    scratch.Add(occupant);
            }
            foreach (var stale in scratch) RemoveOccupant(stale);

            if (!reevaluate) return;
            reevaluate = false;

            scratch.Clear();
            scratch.AddRange(occupants.Values);
            foreach (var occupant in scratch) Evaluate(occupant);
        }

        // Deferred to LateUpdate: a hand-to-hand or socket-to-hand handoff exits the old selection before
        // entering the new one, which would otherwise briefly read as "not held".
        private void OnSelectChanged(BaseInteractionEventArgs _) => reevaluate = true;

        private void Evaluate(Occupant occupant)
        {
            if (occupant.fired) return;

            bool held = IsHeldByHand(occupant.interactable);
            if (held != (holdRequirement == HoldRequirement.Held)) return;

            occupant.fired = true;
            Fire(occupant.matched);
        }

        private void Fire(GameObject matched)
        {
            onTriggered?.Invoke();
            onTriggeredWith?.Invoke(matched);
            AnyTriggered?.Invoke(this, matched);
        }

        private void RemoveOccupant(Occupant occupant)
        {
            Unsubscribe(occupant);
            occupants.Remove(occupant.matched);
        }

        private void ClearOccupants()
        {
            foreach (var occupant in occupants.Values) Unsubscribe(occupant);
            occupants.Clear();
            reevaluate = false;
        }

        private void Unsubscribe(Occupant occupant)
        {
            // ReferenceEquals, not ==: a destroyed component's managed events are still safe to unsubscribe from.
            if (ReferenceEquals(occupant.interactable, null)) return;
            occupant.interactable.selectEntered.RemoveListener(OnSelectChanged);
            occupant.interactable.selectExited.RemoveListener(OnSelectChanged);
        }

        // Held = selected by a hand/controller interactor. Sockets also select, but don't count.
        private static bool IsHeldByHand(XRGrabInteractable interactable)
        {
            if (interactable == null || !interactable.isSelected) return false;

            foreach (var interactor in interactable.interactorsSelecting)
            {
                if (interactor is XRBaseInputInteractor) return true;
            }
            return false;
        }

        // Returns the object that satisfied the condition, or null if the collider doesn't match.
        protected abstract GameObject Match(Collider other);
    }
}

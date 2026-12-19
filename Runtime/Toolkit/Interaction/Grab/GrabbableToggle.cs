using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Turns grabbing this object on and off. It is grabbable while its own setting (Set Grabbable) is on and nothing
    /// locks it. Locks are kept per reason (a beat, a GrabbableGroup, any object), so lifting one lock never undoes
    /// another, or the object's own setting. A lock that lands while a hand holds the object makes the hand let go.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class GrabbableToggle : MonoBehaviour, IXRSelectFilter
    {
        private XRGrabInteractable grabInteractable;

        [SerializeField] private bool grabbable = true;
        [SerializeField] private InteractionLayerMask grabbableLayers = 1;
        [SerializeField] private InteractionLayerMask notGrabbableLayers = 0;
        [SerializeField] private GameObject[] physicsLayerTargets;
        [SerializeField, UnityLayer] private string grabbablePhysicsLayer = "Default";
        [SerializeField, UnityLayer] private string notGrabbablePhysicsLayer = "Ignore Raycast";
        [SerializeField] private bool disableCollisionsWhileSocketed = true;

        [Tooltip("While locked, hands can still reach this (hover it, try to take it) but not take it, so a RefusedGrabEvent " +
                 "can hear the attempt. Untick to make it fully unreachable while locked, as when its own setting is off.")]
        [SerializeField] private bool reachableWhileLocked;

        public UnityEvent<bool> onGrabbableChanged;

        [Tooltip("Raised the frame after a hand had to let go because this stopped being grabbable. " +
                 "Wire to RespawnableObject.Respawn to send it back instead of dropping it where it is.")]
        public UnityEvent onDroppedByLock;

        private readonly HashSet<Object> locks = new HashSet<Object>();
        private Rigidbody body;
        private bool dropPending;

        public XRGrabInteractable GrabInteractable => grabInteractable;

        /// <summary>Its own setting is on and nothing locks it.</summary>
        public bool IsGrabbable => grabbable && locks.Count == 0;

        public bool IsLocked => locks.Count > 0;
        public bool ReachableWhileLocked => reachableWhileLocked;

        // Locked objects that stay reachable keep their grabbable layers; the select filter refuses them instead.
        private bool Reachable => grabbable && (locks.Count == 0 || reachableWhileLocked);

        public bool canProcess => isActiveAndEnabled && reachableWhileLocked;

        public bool IsSocketed
        {
            get
            {
                if (grabInteractable == null)
                    return false;

                var interactors = grabInteractable.interactorsSelecting;
                for (int i = 0; i < interactors.Count; i++)
                {
                    if (interactors[i] is XRSocketInteractor)
                        return true;
                }

                return false;
            }
        }

        private bool IsHeldByHand
        {
            get
            {
                if (grabInteractable == null)
                    return false;

                var interactors = grabInteractable.interactorsSelecting;
                for (int i = 0; i < interactors.Count; i++)
                {
                    if (!(interactors[i] is XRSocketInteractor))
                        return true;
                }

                return false;
            }
        }

        private void Reset()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();

            if (grabInteractable != null)
                grabbableLayers = grabInteractable.interactionLayers;
        }

        private void Awake()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();

            // Joins every group above it, so objects spawned under a locked group start locked.
            foreach (var group in GetComponentsInParent<GrabbableGroup>(true))
                group.Add(this);

            Apply();
        }

        private void OnEnable()
        {
            if (grabInteractable == null)
                return;

            grabInteractable.selectEntered.AddListener(HandleSelectEntered);
            grabInteractable.selectExited.AddListener(HandleSelectExited);
            grabInteractable.selectFilters.Add(this);
        }

        private void OnDisable()
        {
            if (grabInteractable == null)
                return;

            grabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
            grabInteractable.selectExited.RemoveListener(HandleSelectExited);
            grabInteractable.selectFilters.Remove(this);
            dropPending = false;
        }

        public void SetGrabbable(bool value)
        {
            grabbable = value;
            Apply();
        }

        /// <summary>Stops grabbing until every reason that locked it has unlocked it again.</summary>
        public void Lock(Object reason)
        {
            if (reason == null)
            {
                KitLog.Warn(this, "was asked to lock without a reason; ignoring.");
                return;
            }

            if (locks.Add(reason)) Apply();
        }

        public void Unlock(Object reason)
        {
            if (reason != null && locks.Remove(reason)) Apply();
        }

        public void SetLocked(Object reason, bool locked)
        {
            if (locked) Lock(reason);
            else Unlock(reason);
        }

        // Sockets don't count as hands: a locked object can still be taken or kept by a socket.
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
            !IsLocked || interactor is XRSocketInteractor;

        private void Apply()
        {
            bool held = IsHeldByHand;

            if (grabInteractable != null)
                grabInteractable.interactionLayers = Reachable ? grabbableLayers : notGrabbableLayers;

            ApplyPhysicsLayer();
            ApplyCollisions();

            // XRI ends the hold on its next update; HandleSelectExited sees it happen.
            dropPending = held && !IsGrabbable;

            onGrabbableChanged?.Invoke(IsGrabbable);
        }

        private void ApplyPhysicsLayer()
        {
            if (physicsLayerTargets == null || physicsLayerTargets.Length == 0)
                return;

            string layerName = Reachable ? grabbablePhysicsLayer : notGrabbablePhysicsLayer;
            int layer = LayerMask.NameToLayer(layerName);

            if (layer < 0)
            {
                KitLog.Warn(this, $"physics layer '{layerName}' does not exist. Add it under Tags & Layers.");
                return;
            }

            foreach (GameObject target in physicsLayerTargets)
            {
                if (target != null)
                    target.layer = layer;
            }
        }

        private void ApplyCollisions()
        {
            if (!disableCollisionsWhileSocketed || body == null)
                return;

            // A locked object that stays reachable keeps its collisions: hands find it through its colliders.
            body.detectCollisions = Reachable || !IsSocketed;
        }

        private void HandleSelectEntered(SelectEnterEventArgs args)
        {
            ApplyCollisions();
        }

        private void HandleSelectExited(SelectExitEventArgs args)
        {
            ApplyCollisions();

            if (!dropPending || IsHeldByHand || args.interactorObject is XRSocketInteractor)
                return;

            dropPending = false;
            StartCoroutine(RaiseDroppedByLock());
        }

        // A frame later, once XRI has applied the release, so a respawn isn't undone by the throw.
        private IEnumerator RaiseDroppedByLock()
        {
            yield return null;
            onDroppedByLock?.Invoke();
        }
    }
}

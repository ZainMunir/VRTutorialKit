using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ECDA.VRTutorialKit
{
    /// <summary>
    /// Raises On Refused when a hand tries to grab this while a lock stops it: the hand hovers it and presses grab.
    /// Needs Hoverable While Locked on the GrabbableToggle; otherwise a locked object can't be hovered and nothing is heard.
    /// </summary>
    [RequireComponent(typeof(GrabbableToggle))]
    public class RefusedGrabEvent : MonoBehaviour
    {
        public UnityEvent onRefused;

        public static event Action<RefusedGrabEvent> AnyRefused;

        private GrabbableToggle toggle;
        private XRGrabInteractable grabInteractable;
        private readonly List<XRBaseInputInteractor> hovering = new List<XRBaseInputInteractor>();

        private void Awake()
        {
            toggle = GetComponent<GrabbableToggle>();
            grabInteractable = toggle.GrabInteractable != null ? toggle.GrabInteractable : GetComponent<XRGrabInteractable>();

            if (!toggle.HoverableWhileLocked)
                KitLog.Warn(this, "needs Hoverable While Locked on the GrabbableToggle; without it a locked object can't be hovered and no attempt is heard.");
        }

        private void OnEnable()
        {
            if (grabInteractable == null) return;
            grabInteractable.hoverEntered.AddListener(OnHoverEntered);
            grabInteractable.hoverExited.AddListener(OnHoverExited);
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.hoverEntered.RemoveListener(OnHoverEntered);
                grabInteractable.hoverExited.RemoveListener(OnHoverExited);
            }
            hovering.Clear();
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            // Hands only: sockets aren't input interactors.
            if (args.interactorObject is XRBaseInputInteractor hand && !hovering.Contains(hand))
                hovering.Add(hand);
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            if (args.interactorObject is XRBaseInputInteractor hand)
                hovering.Remove(hand);
        }

        private void Update()
        {
            if (hovering.Count == 0 || !toggle.IsLocked) return;

            for (int i = 0; i < hovering.Count; i++)
            {
                var hand = hovering[i];
                if (hand == null || !hand.logicalSelectState.wasPerformedThisFrame) continue;

                AnyRefused?.Invoke(this);
                onRefused?.Invoke();
                return;
            }
        }
    }
}

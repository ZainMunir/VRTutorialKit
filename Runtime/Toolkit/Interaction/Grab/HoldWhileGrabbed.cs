using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ECDA.VRTutorialKit
{
    // Turns holding the trigger of the hand that grabbed this object into a start and an end, e.g. a scanner beam
    // that's on only while the trigger is held. The hold ends when the trigger is let go, the object is dropped
    // or this component is turned off, so whatever it started never stays on by mistake.
    // Like ActionWhileGrabbed, but for a held trigger rather than a single press.
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HoldWhileGrabbed : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference leftTriggerAction;
        [SerializeField] private InputActionReference rightTriggerAction;

        [Header("Events")]
        [Tooltip("The trigger was pressed while the object is held.")]
        public UnityEvent onHoldStarted;
        [Tooltip("The trigger was let go, the object was dropped, or this component was turned off.")]
        public UnityEvent onHoldEnded;
        [Tooltip("True when the hold starts, false when it ends. Bind one call here, e.g. GameObject.SetActive (dynamic bool), instead of the two above.")]
        public UnityEvent<bool> onHoldChanged;

        private XRGrabInteractable grabInteractable;
        private InputAction currentAction;

        public bool IsHolding { get; private set; }

        private void Awake()
        {
            grabInteractable = GetComponent<XRGrabInteractable>();
            grabInteractable.selectEntered.AddListener(OnGrab);
            grabInteractable.selectExited.AddListener(OnRelease);
        }

        private void OnDestroy()
        {
            grabInteractable.selectEntered.RemoveListener(OnGrab);
            grabInteractable.selectExited.RemoveListener(OnRelease);
            SetCurrentAction(null);
        }

        // The grab's action stays subscribed so the hold can start again if this is turned back on while held,
        // but a hold never carries over: a fresh press is needed.
        private void OnDisable() => EndHold();

        private void OnGrab(SelectEnterEventArgs args)
        {
            if (args.interactorObject is not XRBaseInputInteractor interactor)
                return;

            var action = interactor.handedness switch
            {
                InteractorHandedness.Left => leftTriggerAction?.action,
                InteractorHandedness.Right => rightTriggerAction?.action,
                _ => null
            };
            SetCurrentAction(action);
        }

        private void OnRelease(SelectExitEventArgs args)
        {
            SetCurrentAction(null);
            EndHold();
        }

        private void SetCurrentAction(InputAction action)
        {
            if (currentAction != null)
            {
                currentAction.performed -= OnTriggerPerformed;
                currentAction.canceled -= OnTriggerCanceled;
            }

            currentAction = action;

            if (currentAction != null)
            {
                currentAction.performed += OnTriggerPerformed;
                currentAction.canceled += OnTriggerCanceled;
            }
        }

        private void OnTriggerPerformed(InputAction.CallbackContext context)
        {
            if (isActiveAndEnabled) StartHold();
        }

        private void OnTriggerCanceled(InputAction.CallbackContext context) => EndHold();

        private void StartHold()
        {
            if (IsHolding) return;
            IsHolding = true;
            onHoldStarted?.Invoke();
            onHoldChanged?.Invoke(true);
        }

        // Safe to call any time; only raises the events if a hold was going.
        public void EndHold()
        {
            if (!IsHolding) return;
            IsHolding = false;
            onHoldEnded?.Invoke();
            onHoldChanged?.Invoke(false);
        }
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(XRSocketInteractor))]
    public class SocketFilterByTag : MonoBehaviour, IXRSelectFilter, IXRHoverFilter
    {
        [Tooltip("The tag required for an object to be accepted.")]
        [SerializeField] private TargetTag requiredTag;

        [Tooltip("Event invoked when the valid object enters the socket.")]
        public UnityEvent<IXRInteractable> onValidEntry;
        public UnityEvent<IXRInteractable> onValidExit;
        public UnityEvent<GameObject> onObjectSocketed;
        public UnityEvent<GameObject> onObjectRemoved;
        private XRSocketInteractor socketInteractor;
        public bool canProcess => isActiveAndEnabled;
        public IXRSelectInteractable SocketedInteractable { get; private set; }
        public GameObject SocketedObject
        {
            get
            {
                Transform socketedTransform = SocketedInteractable?.transform;
                return socketedTransform != null ? socketedTransform.gameObject : null;
            }
        }

        public bool HasItem => SocketedObject != null;

        void Awake()
        {
            socketInteractor = GetComponent<XRSocketInteractor>();

            if (socketInteractor != null)
            {
                socketInteractor.selectFilters.Add(this);
                socketInteractor.hoverFilters.Add(this);
            }
        }

        void OnDestroy()
        {
            if (socketInteractor != null)
            {
                socketInteractor.selectFilters.Remove(this);
                socketInteractor.hoverFilters.Remove(this);
            }
        }

        void OnEnable()
        {
            if (socketInteractor == null)
                return;

            socketInteractor.selectEntered.AddListener(OnSelectEntered);
            socketInteractor.selectExited.AddListener(OnSelectExited);

            var held = socketInteractor.interactablesSelected;
            SocketedInteractable = held.Count > 0 ? held[0] : null;
        }

        void OnDisable()
        {
            if (socketInteractor == null)
                return;

            socketInteractor.selectEntered.RemoveListener(OnSelectEntered);
            socketInteractor.selectExited.RemoveListener(OnSelectExited);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            // Since we are filtering, if something enters, it obeys the filter.
            SocketedInteractable = args.interactableObject;

            onValidEntry?.Invoke(args.interactableObject);
            onObjectSocketed?.Invoke(SocketedObject);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            // Since we are filtering, if something exits, it obeys the filter.
            Transform leavingTransform = args.interactableObject?.transform;
            GameObject leaving = leavingTransform != null ? leavingTransform.gameObject : null;

            if (SocketedInteractable == args.interactableObject)
                SocketedInteractable = null;

            onValidExit?.Invoke(args.interactableObject);
            onObjectRemoved?.Invoke(leaving);
        }

        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            return Validate(interactable);
        }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
        {
            return Validate(interactable);
        }

        private bool Validate(IXRInteractable interactable)
        {
            if (requiredTag == null) return true;

            if (interactable.transform.TryGetComponent<SocketInteractableTag>(out var interactableTag))
            {
                return interactableTag.enabled && interactableTag.HasTag(requiredTag);
            }

            return false;
        }
    }
}
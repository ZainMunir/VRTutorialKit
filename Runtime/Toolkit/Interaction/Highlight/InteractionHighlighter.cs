using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;


namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(XRBaseInteractable))]
    public class InteractionHighlighter : MonoBehaviour
    {
        [SerializeField] private List<GameObject> linkedObjects = new List<GameObject>();
        private XRBaseInteractable interactable;

        public List<GameObject> LinkedObjects
        {
            get => linkedObjects;
        }

        public void UpdateLinkedObjects(List<GameObject> newList)
        {
            if (interactable == null || !interactable.isSelected)
            {
                linkedObjects = newList;
                return;
            }

            // unhighlight any removed objects
            HashSet<GameObject> newSet = new HashSet<GameObject>(newList);
            foreach (var oldObj in linkedObjects)
            {
                if (!newSet.Contains(oldObj))
                {
                    HighlightObject highlightable = oldObj.GetComponent<HighlightObject>();
                    if (highlightable != null)
                    {
                        highlightable.Unhighlight();
                    }
                }
            }

            linkedObjects = newList;
            SetHighlightState(true);
        }

        private void Awake()
        {
            interactable = GetComponent<XRBaseInteractable>();
        }

        private void OnEnable()
        {
            if (interactable != null)
            {
                interactable.selectEntered.AddListener(OnSelectEntered);
                interactable.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            if (interactable != null)
            {
                interactable.selectEntered.RemoveListener(OnSelectEntered);
                interactable.selectExited.RemoveListener(OnSelectExited);
            }
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            SetHighlightState(true);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            SetHighlightState(false);
        }

        private void SetHighlightState(bool active)
        {
            foreach (var obj in linkedObjects)
            {
                HighlightObject highlightable = obj.GetComponent<HighlightObject>();
                if (highlightable == null)
                {
                    highlightable = obj.AddComponent<HighlightObject>();
                }

                if (active) highlightable.Highlight();
                else highlightable.Unhighlight();
            }
        }
    }
}
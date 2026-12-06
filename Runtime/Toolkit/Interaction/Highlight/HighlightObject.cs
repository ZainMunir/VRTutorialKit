using System;
using System.Collections;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class HighlightObject : MonoBehaviour
    {
        [SerializeField] private Color highlightColor = Color.yellow;
        [SerializeField, Range(0f, 20f)] private float outlineWidth = 10f;
        [SerializeField] private bool startHighlighted = false;
        [SerializeField] private int highlightDelaySeconds = 1;
        private SimpleOutline outline;

        private void Awake()
        {
            outline = GetComponent<SimpleOutline>() ?? gameObject.AddComponent<SimpleOutline>();
            outline.UpdateProperties(highlightColor, outlineWidth);
        }

        private void Start()
        {
            if (startHighlighted)
                StartCoroutine(WaitAndExecute(Highlight, highlightDelaySeconds));
        }

        private void OnValidate()
        {
            if (outline != null)
                outline.UpdateProperties(highlightColor, outlineWidth);
        }

        private IEnumerator WaitAndExecute(Action action, int delay)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }

        [ContextMenu("Highlight Object")]
        public void Highlight() => outline.SetOutlineActive(true);
        [ContextMenu("Unhighlight Object")]
        public void Unhighlight() => outline.SetOutlineActive(false);
    }
}
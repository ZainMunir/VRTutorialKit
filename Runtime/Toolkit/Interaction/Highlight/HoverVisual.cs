using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ECDA.VRTutorialKit
{
    public class HoverVisual : MonoBehaviour
    {
        private struct BrightenedMaterial
        {
            public Renderer renderer;
            public int index;
            public Material material;
            public Color originalColor;
        }

        private Renderer[] renderers = new Renderer[0];
        private readonly List<BrightenedMaterial> brightened = new List<BrightenedMaterial>();
        private bool isHovered;
        private bool hoverRequested;

        [SerializeField] private GameObject gameObjectsToHighlightRoot;

        [Tooltip("Only brighten while the object is grabbable, so a locked object that hands can still reach doesn't look takeable.")]
        [SerializeField] private bool highlightOnlyWhileGrabbable;

        [Tooltip("The GrabbableToggle that Highlight Only While Grabbable checks. Leave empty to use the one on this object or above it.")]
        [SerializeField] private GrabbableToggle grabbableToggle;

        private void Awake()
        {
            if (!highlightOnlyWhileGrabbable || grabbableToggle != null) return;
            grabbableToggle = GetComponentInParent<GrabbableToggle>();
            if (grabbableToggle == null)
                KitLog.Warn(this, "has Highlight Only While Grabbable on but no GrabbableToggle to check; it highlights as usual.");
        }

        private void OnEnable()
        {
            if (highlightOnlyWhileGrabbable && grabbableToggle != null) grabbableToggle.onGrabbableChanged.AddListener(OnGrabbableChanged);
        }

        private void OnDisable()
        {
            if (grabbableToggle != null) grabbableToggle.onGrabbableChanged.RemoveListener(OnGrabbableChanged);
        }

        private void OnGrabbableChanged(bool grabbable) => ApplyHover();

        void Start()
        {
            if (gameObjectsToHighlightRoot == null)
            {
                gameObjectsToHighlightRoot = this.gameObject;
            }
            renderers = gameObjectsToHighlightRoot.GetComponentsInChildren<Renderer>();
        }

        public void SetHover(bool hovered)
        {
            hoverRequested = hovered;
            ApplyHover();
        }

        private void ApplyHover()
        {
            bool hovered = hoverRequested &&
                (!highlightOnlyWhileGrabbable || grabbableToggle == null || grabbableToggle.IsGrabbable);
            if (isHovered == hovered) return;
            isHovered = hovered;

            if (hovered) Brighten();
            else Restore();
        }

        private void Brighten()
        {
            brightened.Clear();
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                var materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var mat = materials[i];
                    if (!mat.HasProperty("_Color") || mat.name.Contains("Outline")) continue;  // Skip outline materials

                    brightened.Add(new BrightenedMaterial
                    {
                        renderer = renderer,
                        index = i,
                        material = mat,
                        originalColor = mat.color
                    });
                    mat.color *= 1.2f;
                }
            }
        }

        // Skips any slot whose material was swapped while hovered, so the new material keeps its own color.
        private void Restore()
        {
            foreach (var entry in brightened)
            {
                if (entry.renderer == null) continue;

                var current = entry.renderer.sharedMaterials;
                if (entry.index < current.Length && current[entry.index] == entry.material)
                    entry.material.color = entry.originalColor;
            }
            brightened.Clear();
        }
    }
}

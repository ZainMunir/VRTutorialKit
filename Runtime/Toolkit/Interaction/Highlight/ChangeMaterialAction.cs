using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class ChangeMaterialAction : MonoBehaviour
    {
        public Material newMaterial;
        [Tooltip("The renderer to change. Leave empty to use the one on this GameObject.")]
        [SerializeField] private Renderer targetRenderer;
        [Tooltip("Which of the renderer's material slots to replace.")]
        [SerializeField, Min(0)] private int materialIndex;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        }

        public void ChangeMaterial()
        {
            if (targetRenderer == null || newMaterial == null) return;

            Material[] materials = targetRenderer.sharedMaterials;
            if (materialIndex >= materials.Length)
            {
                Debug.LogWarning($"{targetRenderer.name} has no material slot {materialIndex}.", this);
                return;
            }
            materials[materialIndex] = newMaterial;
            targetRenderer.sharedMaterials = materials;
        }
    }
}

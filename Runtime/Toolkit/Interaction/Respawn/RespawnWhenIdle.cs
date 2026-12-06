using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ECDA.VRTutorialKit
{
    [RequireComponent(typeof(RespawnableObject), typeof(Rigidbody))]
    public class RespawnWhenIdle : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("m_IdleDelay")] private float idleDelay = 2.0f;
        [SerializeField, FormerlySerializedAs("m_IdleSpeed")] private float idleSpeed = 0.05f;
        [SerializeField, FormerlySerializedAs("m_MinDistance")] private float minDistance = 0.5f;

        private RespawnableObject respawnable;
        private Rigidbody body;
        private XRGrabInteractable interactable;
        private float idleTime;

        private void Awake()
        {
            respawnable = GetComponent<RespawnableObject>();
            body = GetComponent<Rigidbody>();
            interactable = GetComponentInParent<XRGrabInteractable>();
        }

        private void OnEnable()
        {
            idleTime = 0f;
        }

        private void Update()
        {
            if (!IsIdle())
            {
                idleTime = 0f;
                return;
            }

            idleTime += Time.deltaTime;
            if (idleTime < idleDelay) return;

            idleTime = 0f;
            respawnable.Respawn(RespawnableObject.Cause.Idle);
        }

        private bool IsIdle()
        {
            if (body.isKinematic) return false;
            if (interactable != null && interactable.isSelected) return false;
            if (body.linearVelocity.sqrMagnitude > idleSpeed * idleSpeed) return false;

            return (transform.position - respawnable.SpawnPosition).sqrMagnitude > minDistance * minDistance;
        }
    }
}

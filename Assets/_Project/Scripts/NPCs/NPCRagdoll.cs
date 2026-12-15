using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>
    /// Keeps a bone ragdoll frozen while the Animator is in control, then turns it loose on death.
    /// Bone colliders stay off until then, so the root capsule is what the player aims at.
    /// </summary>
    [DisallowMultipleComponent]
    public class NPCRagdoll : MonoBehaviour
    {
        private Animator animator;
        private Rigidbody[] bodies;
        private Collider[] boneColliders;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            bodies = GetComponentsInChildren<Rigidbody>(true);

            int count = 0;
            foreach (Rigidbody body in bodies)
            {
                if (body.GetComponent<Collider>() != null)
                    count++;
            }

            boneColliders = new Collider[count];
            int index = 0;
            foreach (Rigidbody body in bodies)
            {
                Collider boneCollider = body.GetComponent<Collider>();
                if (boneCollider != null)
                    boneColliders[index++] = boneCollider;
            }

            SetRagdoll(false);
        }

        public void Activate()
        {
            if (IsActive)
                return;

            if (animator != null)
                animator.enabled = false;
            SetRagdoll(true);
        }

        private void SetRagdoll(bool enabled)
        {
            IsActive = enabled;
            foreach (Rigidbody body in bodies)
            {
                body.isKinematic = !enabled;
                body.detectCollisions = enabled;
                if (enabled)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }

            foreach (Collider boneCollider in boneColliders)
                boneCollider.enabled = enabled;
        }
    }
}

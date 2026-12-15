using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>
    /// Hit points for an NPC. At zero health the NPC stops talking and the ragdoll takes over.
    /// </summary>
    [DisallowMultipleComponent]
    public class NPCHealth : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 60f;

        private NPCDialogue dialogue;
        private NPCRagdoll ragdoll;
        private CapsuleCollider hitbox;

        public float MaxHealth => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        private void Awake()
        {
            Current = maxHealth;
            dialogue = GetComponent<NPCDialogue>();
            ragdoll = GetComponent<NPCRagdoll>();
            hitbox = GetComponent<CapsuleCollider>();
        }

        public void ApplyDamage(float amount)
        {
            if (IsDead || amount <= 0f)
                return;

            Current = Mathf.Max(0f, Current - amount);
            if (IsDead)
                Die();
        }

        private void Die()
        {
            if (dialogue != null)
                dialogue.enabled = false;

            Transform nameplate = transform.Find("Nameplate");
            if (nameplate != null)
                nameplate.gameObject.SetActive(false);

            if (hitbox != null)
                hitbox.enabled = false;

            if (ragdoll != null)
                ragdoll.Activate();
        }
    }
}

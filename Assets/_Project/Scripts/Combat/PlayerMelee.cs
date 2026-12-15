using Rush.NPCs;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rush.Combat
{
    /// <summary>
    /// Left click plays the punch. Damage is applied from the punch animation event, and only if the
    /// crosshair is on a living NPC in range at that moment.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public class PlayerMelee : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.1f)] private float range = 2.5f;
        [SerializeField, Min(0f)] private float damage = 20f;

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private readonly RaycastHit[] hits = new RaycastHit[16];

        public bool IsAttacking { get; private set; }
        public float Damage => damage;

        private void Awake()
        {
            if (viewCamera == null)
                viewCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            if (IsAttacking || animator == null || !AttackPressed() || Cursor.lockState != CursorLockMode.Locked)
                return;

            IsAttacking = true;
            animator.ResetTrigger(AttackHash);
            animator.SetTrigger(AttackHash);
        }

        /// <summary>Animation event at the moment the fist lands.</summary>
        public void OnPunchHit()
        {
            NPCHealth target = FindTarget();
            if (target != null)
                target.ApplyDamage(damage);
        }

        /// <summary>Animation event at the end of the punch, so another swing can start.</summary>
        public void OnPunchFinished() => IsAttacking = false;

        private NPCHealth FindTarget()
        {
            if (viewCamera == null)
                return null;

            Transform view = viewCamera.transform;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, hits, range, ~0, QueryTriggerInteraction.Ignore);
            SortHits(count);

            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i].collider;
                if (hit.transform.IsChildOf(transform))
                    continue;

                NPCHealth health = hit.GetComponentInParent<NPCHealth>();
                if (health != null)
                    return health.IsDead ? null : health;

                return null;
            }

            return null;
        }

        private void SortHits(int count)
        {
            for (int i = 1; i < count; i++)
            {
                RaycastHit value = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > value.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = value;
            }
        }

        private static bool AttackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
    }
}

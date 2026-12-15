using Rush.Player;
using Rush.UI;
using UnityEngine;

namespace Rush.Interaction
{
    /// <summary>
    /// Finds the <see cref="IInteractable"/> under the crosshair, shows its prompt, and starts or ends
    /// interactions when the player presses interact.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonInput))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Rays are cast from the centre of this camera. Defaults to the camera under the player.")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private InteractionPromptUI prompt;
        [Tooltip("Metres from the camera.")]
        [SerializeField, Min(0.1f)] private float reach = 2.5f;
        [SerializeField] private LayerMask layers = ~0;

        private readonly RaycastHit[] hits = new RaycastHit[8];
        private FirstPersonInput input;

        /// <summary>What the player is looking at and could interact with right now, or null.</summary>
        public IInteractable Target { get; private set; }

        /// <summary>The interaction that is still open, such as a conversation, or null.</summary>
        public IInteractable ActiveInteraction { get; private set; }

        public bool IsInteracting => ActiveInteraction != null;

        private void Reset() => viewCamera = GetComponentInChildren<Camera>();

        private void Awake()
        {
            input = GetComponent<FirstPersonInput>();
            if (viewCamera == null)
                viewCamera = GetComponentInChildren<Camera>();
            if (viewCamera == null)
            {
                Debug.LogError($"{nameof(PlayerInteractor)}: assign a view camera.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            EndInteraction();
            Target = null;
            RefreshPrompt();
        }

        private void Update()
        {
            if (IsDestroyed(ActiveInteraction))
                EndInteraction();

            Target = IsInteracting ? null : FindTarget();

            if (input.InteractPressed)
                Interact();

            RefreshPrompt();
        }

        /// <summary>Same as pressing interact: closes the open interaction, or starts one with <see cref="Target"/>.</summary>
        public void Interact()
        {
            if (IsInteracting)
            {
                EndInteraction();
                return;
            }

            IInteractable target = Target;
            if (target != null && target.BeginInteraction(this))
            {
                ActiveInteraction = target;
                Target = null;
                input.SetGameplayInputBlocked(true);
            }
        }

        /// <summary>
        /// Closes the open interaction, if any, and gives control back to the player. Interactables call this to
        /// close themselves, e.g. when the player picks "Goodbye".
        /// </summary>
        public void EndInteraction()
        {
            IInteractable active = ActiveInteraction;
            if (active == null)
                return;

            ActiveInteraction = null;
            input.SetGameplayInputBlocked(false);
            if (!IsDestroyed(active))
                active.EndInteraction(this);
        }

        private IInteractable FindTarget()
        {
            Transform view = viewCamera.transform;
            int count = Physics.RaycastNonAlloc(view.position, view.forward, hits, reach, layers, QueryTriggerInteraction.Ignore);

            Collider nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i].collider;
                if (hit.transform.IsChildOf(transform) || hits[i].distance >= nearestDistance)
                    continue;
                nearest = hit;
                nearestDistance = hits[i].distance;
            }

            if (nearest == null)
                return null;

            IInteractable interactable = nearest.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract(this) ? interactable : null;
        }

        private void RefreshPrompt()
        {
            if (prompt == null)
                return;
            if (Target != null)
                prompt.Show(Target.InteractionVerb);
            else
                prompt.Hide();
        }

        private static bool IsDestroyed(IInteractable interactable) => interactable is Object obj && obj == null;
    }
}

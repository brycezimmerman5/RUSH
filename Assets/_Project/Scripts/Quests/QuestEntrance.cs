using Rush.Interaction;
using UnityEngine;

namespace Rush.Quests
{
    /// <summary>
    /// An interactable destination. Completes its quest on use, and only while that quest is active.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuestEntrance : MonoBehaviour, IInteractable
    {
        [SerializeField] private Quest quest;

        public string InteractionVerb => "Enter";

        public bool CanInteract(PlayerInteractor interactor) => quest != null && quest.State == QuestState.Active;

        public bool BeginInteraction(PlayerInteractor interactor)
        {
            if (quest != null)
                quest.TryComplete();
            return false;
        }

        public void EndInteraction(PlayerInteractor interactor)
        {
        }
    }
}

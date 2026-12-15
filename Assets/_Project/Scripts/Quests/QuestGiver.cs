using Rush.NPCs;
using UnityEngine;

namespace Rush.Quests
{
    /// <summary>
    /// Activates a quest when a conversation with this NPC ends. Does nothing if the quest already started.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NPCDialogue))]
    public class QuestGiver : MonoBehaviour
    {
        [SerializeField] private NPCDialogue dialogue;
        [SerializeField] private Quest quest;

        private void Awake()
        {
            if (dialogue == null)
                dialogue = GetComponent<NPCDialogue>();
        }

        private void OnEnable()
        {
            if (dialogue != null)
                dialogue.ConversationEnded += GiveQuest;
        }

        private void OnDisable()
        {
            if (dialogue != null)
                dialogue.ConversationEnded -= GiveQuest;
        }

        private void GiveQuest() => quest?.TryActivate();
    }
}

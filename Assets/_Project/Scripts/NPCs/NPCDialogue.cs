using System;
using System.Collections.Generic;
using Rush.Interaction;
using Rush.UI;
using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>
    /// Lets the player talk to an NPC. Opens with the greeting and offers each topic as a choice plus a goodbye.
    /// Picking a topic shows the NPC's response and keeps the conversation going; goodbye or interact closes it.
    /// Each NPC gets its own greeting, topics and goodbye in the Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NPC))]
    public class NPCDialogue : MonoBehaviour, IInteractable
    {
        [Tooltip("Defaults to the DialogueUI in the scene.")]
        [SerializeField] private DialogueUI dialogueUI;
        [SerializeField, TextArea(2, 5)] private string greeting = "Hey.";
        [SerializeField] private List<DialogueTopic> topics = new List<DialogueTopic>();
        [Tooltip("Last choice, which ends the conversation.")]
        [SerializeField] private string goodbyeChoice = "Goodbye.";

        private readonly List<string> choices = new List<string>();
        private NPC npc;
        private NPCRelationship relationship;
        private PlayerInteractor currentInteractor;

        public string InteractionVerb => "Talk";
        public string Greeting => greeting;
        public IReadOnlyList<DialogueTopic> Topics => topics;
        public bool IsTalking => currentInteractor != null;

        /// <summary>Raised when an open conversation closes, whether by goodbye or by pressing interact again.</summary>
        public event Action ConversationEnded;

        private void Awake()
        {
            npc = GetComponent<NPC>();
            relationship = GetComponent<NPCRelationship>();
            if (dialogueUI == null)
                dialogueUI = FindAnyObjectByType<DialogueUI>();
            if (dialogueUI == null)
                Debug.LogError($"{nameof(NPCDialogue)}: no {nameof(DialogueUI)} in the scene.", this);
        }

        public bool CanInteract(PlayerInteractor interactor) => isActiveAndEnabled && dialogueUI != null;

        public bool BeginInteraction(PlayerInteractor interactor)
        {
            currentInteractor = interactor;

            choices.Clear();
            foreach (DialogueTopic topic in topics)
                choices.Add(topic.Choice);
            choices.Add(goodbyeChoice);

            Say(greeting);
            return true;
        }

        public void EndInteraction(PlayerInteractor interactor)
        {
            bool ended = currentInteractor != null;
            currentInteractor = null;
            if (dialogueUI != null)
                dialogueUI.Hide();
            if (ended)
                ConversationEnded?.Invoke();
        }

        private void Say(string line)
        {
            dialogueUI.Show(SpeakerLabel, line, choices, OnChoiceSelected);
            if (relationship != null)
                dialogueUI.ShowRelationship(relationship.Normalized, relationship.Standing);
        }

        /// <summary>Name, with the personality label after it when the NPC has one.</summary>
        private string SpeakerLabel =>
            string.IsNullOrEmpty(npc.Personality) ? npc.DisplayName : $"{npc.DisplayName}  ·  {npc.Personality}";

        private void OnChoiceSelected(int index)
        {
            if (index < topics.Count)
            {
                relationship?.Add(topics[index].RelationshipChange);
                Say(topics[index].Response);
            }
            else if (currentInteractor != null)
            {
                currentInteractor.EndInteraction();
            }
            else
            {
                dialogueUI.Hide();
            }
        }
    }
}

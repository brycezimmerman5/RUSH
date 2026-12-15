using System;
using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>Something the player can ask an NPC about, and how the NPC answers.</summary>
    [Serializable]
    public class DialogueTopic
    {
        [Tooltip("What the player says, shown as a choice.")]
        [SerializeField] private string choice;
        [Tooltip("What the NPC says back.")]
        [SerializeField, TextArea(2, 5)] private string response;
        [Tooltip("Relationship points this reply adds. Negative lowers it. 0 leaves the bar where it is.")]
        [SerializeField] private float relationshipChange;

        public string Choice => choice;
        public string Response => response;

        /// <summary>Points added to the NPC's relationship when this reply is picked. 0 changes nothing.</summary>
        public float RelationshipChange => relationshipChange;
    }
}

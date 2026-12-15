using UnityEngine;

namespace Rush.NPCs
{
    /// <summary>
    /// Who an NPC is. Other NPC components (dialogue now, relationships and routines later) read from this,
    /// and none of them depend on the NPC's model, so a placeholder can be swapped for a character freely.
    /// </summary>
    [DisallowMultipleComponent]
    public class NPC : MonoBehaviour
    {
        [SerializeField] private string displayName = "Stranger";
        [Tooltip("Short label for how this person comes across, e.g. Outgoing. Shown with their name.")]
        [SerializeField] private string personality;

        public string DisplayName => displayName;

        /// <summary>Empty when no personality has been set.</summary>
        public string Personality => personality;
    }
}

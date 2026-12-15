using UnityEngine;
using UnityEngine.UI;

namespace Rush.NPCs
{
    /// <summary>
    /// Name and personality shown above an NPC. Both come from <see cref="NPC"/>, so renaming the NPC updates the label.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NPC))]
    public class NPCNameplate : MonoBehaviour
    {
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text personalityLabel;

        private void Awake() => Refresh();

        public void Refresh()
        {
            NPC npc = GetComponent<NPC>();
            if (npc == null)
                return;
            if (nameLabel != null)
                nameLabel.text = npc.DisplayName;
            if (personalityLabel != null)
                personalityLabel.text = npc.Personality;
        }
    }
}

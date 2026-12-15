using UnityEngine;

namespace Rush.Quests
{
    /// <summary>Shows a marker object only while its quest is active.</summary>
    [DisallowMultipleComponent]
    public class QuestMarker : MonoBehaviour
    {
        [SerializeField] private Quest quest;
        [SerializeField] private GameObject marker;

        private void OnEnable()
        {
            if (quest != null)
                quest.StateChanged += Refresh;
        }

        private void OnDisable()
        {
            if (quest != null)
                quest.StateChanged -= Refresh;
        }

        private void Start() => Refresh();

        private void Refresh(Quest _) => Refresh();

        private void Refresh()
        {
            if (marker != null && quest != null)
                marker.SetActive(quest.State == QuestState.Active);
        }
    }
}

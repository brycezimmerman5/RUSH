using UnityEngine;
using UnityEngine.UI;

namespace Rush.Quests
{
    /// <summary>
    /// Shows the active quest in the corner, and a short completion notice when it finishes.
    /// Shows the first active quest if more than one is ever active.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuestTrackerUI : MonoBehaviour
    {
        [SerializeField] private GameObject trackerRoot;
        [SerializeField] private Text titleLabel;
        [SerializeField] private Text objectiveLabel;
        [SerializeField] private GameObject notificationRoot;
        [SerializeField] private Text notificationLabel;
        [SerializeField, Min(0.5f)] private float notificationSeconds = 4f;

        private Quest[] quests;
        private float notificationUntil;

        public bool IsTrackerVisible => trackerRoot != null && trackerRoot.activeSelf;
        public bool IsNotificationVisible => notificationRoot != null && notificationRoot.activeSelf;
        public string TitleText => titleLabel != null ? titleLabel.text : string.Empty;
        public string ObjectiveText => objectiveLabel != null ? objectiveLabel.text : string.Empty;
        public string NotificationText => notificationLabel != null ? notificationLabel.text : string.Empty;

        private void Awake()
        {
            if (trackerRoot != null)
                trackerRoot.SetActive(false);
            if (notificationRoot != null)
                notificationRoot.SetActive(false);
        }

        private void Start()
        {
            quests = FindObjectsByType<Quest>(FindObjectsSortMode.None);
            foreach (Quest quest in quests)
                quest.StateChanged += OnQuestChanged;
            Refresh();
        }

        private void OnDestroy()
        {
            if (quests == null)
                return;
            foreach (Quest quest in quests)
            {
                if (quest != null)
                    quest.StateChanged -= OnQuestChanged;
            }
        }

        private void Update()
        {
            if (notificationRoot != null && notificationRoot.activeSelf && Time.time >= notificationUntil)
                notificationRoot.SetActive(false);
        }

        private void OnQuestChanged(Quest quest)
        {
            if (quest.State == QuestState.Completed)
                ShowNotification(quest);
            Refresh();
        }

        private void Refresh()
        {
            Quest active = null;
            if (quests != null)
            {
                foreach (Quest quest in quests)
                {
                    if (quest != null && quest.State == QuestState.Active)
                    {
                        active = quest;
                        break;
                    }
                }
            }

            if (trackerRoot != null)
                trackerRoot.SetActive(active != null);
            if (active == null)
                return;
            if (titleLabel != null)
                titleLabel.text = active.Title;
            if (objectiveLabel != null)
                objectiveLabel.text = active.Objective;
        }

        private void ShowNotification(Quest quest)
        {
            if (notificationRoot == null)
                return;
            if (notificationLabel != null)
                notificationLabel.text = $"Quest complete: {quest.Title}";
            notificationRoot.SetActive(true);
            notificationUntil = Time.time + notificationSeconds;
        }
    }
}

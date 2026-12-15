using System;
using UnityEngine;

namespace Rush.Quests
{
    public enum QuestState
    {
        NotStarted,
        Active,
        Completed
    }

    /// <summary>
    /// One quest. Drop another of these in the scene to add a quest; something else calls <see cref="TryActivate"/>
    /// and <see cref="TryComplete"/>. A quest can only become active once, and only completes while it is active.
    /// </summary>
    [DisallowMultipleComponent]
    public class Quest : MonoBehaviour
    {
        [SerializeField] private string questId = "quest";
        [SerializeField] private string title = "Quest";
        [SerializeField, TextArea(1, 3)] private string objective = "Objective";

        public string QuestId => questId;
        public string Title => title;
        public string Objective => objective;
        public QuestState State { get; private set; } = QuestState.NotStarted;

        public event Action<Quest> StateChanged;

        /// <summary>Starts the quest. Returns false if it was already started or already finished.</summary>
        public bool TryActivate()
        {
            if (State != QuestState.NotStarted)
                return false;
            SetState(QuestState.Active);
            return true;
        }

        /// <summary>Finishes the quest. Returns false unless it is currently active.</summary>
        public bool TryComplete()
        {
            if (State != QuestState.Active)
                return false;
            SetState(QuestState.Completed);
            return true;
        }

        private void SetState(QuestState state)
        {
            State = state;
            StateChanged?.Invoke(this);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rush.UI
{
    /// <summary>
    /// Dialogue box showing who is speaking, what they say, and clickable replies. Hidden until something calls
    /// <see cref="Show"/>. Knows nothing about NPCs; callers supply the text and react to the chosen index.
    /// </summary>
    [DisallowMultipleComponent]
    public class DialogueUI : MonoBehaviour
    {
        [Tooltip("Shown and hidden with the dialogue. Use a child object, not this one.")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Text speakerLabel;
        [SerializeField] private Text messageLabel;

        [Header("Relationship")]
        [Tooltip("Shown only during a conversation that has a relationship. A child of the panel.")]
        [SerializeField] private GameObject relationshipRoot;
        [Tooltip("Track of the bar. A left-to-right red-to-green gradient is drawn on it at runtime.")]
        [SerializeField] private Image relationshipFill;
        [Tooltip("Tick marking the current standing. Anchored across the track.")]
        [SerializeField] private RectTransform relationshipMarker;
        [SerializeField] private Text relationshipLabel;

        [Header("Choices")]
        [Tooltip("Parent for the choice buttons, usually with a VerticalLayoutGroup.")]
        [SerializeField] private RectTransform choiceContainer;
        [Tooltip("Inactive button cloned for each choice. Its child Text shows the choice.")]
        [SerializeField] private Button choiceTemplate;

        private readonly List<Button> choiceButtons = new List<Button>();
        private readonly List<Text> choiceLabels = new List<Text>();
        private Action<int> choiceSelected;

        public bool IsOpen => panel != null && panel.activeSelf;
        public string Speaker => speakerLabel != null ? speakerLabel.text : string.Empty;
        public string Message => messageLabel != null ? messageLabel.text : string.Empty;

        /// <summary>Number of choices currently offered.</summary>
        public int ChoiceCount { get; private set; }

        public bool IsRelationshipVisible => relationshipRoot != null && relationshipRoot.activeSelf;
        public string RelationshipStanding { get; private set; } = string.Empty;

        /// <summary>Where the tick sits on the bar, 0 at the left and 1 at the right.</summary>
        public float RelationshipMarker => relationshipMarker != null ? relationshipMarker.anchorMin.x : 0f;

        private void Awake()
        {
            if (choiceTemplate != null)
                choiceTemplate.gameObject.SetActive(false);
            PaintGradient();
            Hide();
        }

        /// <summary>
        /// Shows a line of dialogue. <paramref name="onChoiceSelected"/> receives the index of the clicked choice.
        /// </summary>
        public void Show(string speaker, string message, IReadOnlyList<string> choices = null, Action<int> onChoiceSelected = null)
        {
            if (speakerLabel != null)
                speakerLabel.text = speaker;
            if (messageLabel != null)
                messageLabel.text = message;

            choiceSelected = onChoiceSelected;
            SetChoices(choices);

            if (panel != null)
                panel.SetActive(true);
            HideRelationship();
        }

        /// <summary>
        /// Shows the relationship bar for the open conversation. <paramref name="normalized"/> is 0 at the worst
        /// standing and 1 at the best, so 0.5 is neutral.
        /// </summary>
        public void ShowRelationship(float normalized, string standing)
        {
            if (relationshipRoot != null)
                relationshipRoot.SetActive(true);
            if (relationshipMarker != null)
            {
                float x = Mathf.Clamp01(normalized);
                relationshipMarker.anchorMin = new Vector2(x, 0f);
                relationshipMarker.anchorMax = new Vector2(x, 1f);
                relationshipMarker.anchoredPosition = Vector2.zero;
            }
            RelationshipStanding = standing ?? string.Empty;
            if (relationshipLabel != null)
            {
                relationshipLabel.text = string.IsNullOrEmpty(RelationshipStanding)
                    ? "Relationship"
                    : $"Relationship: {RelationshipStanding}";
                relationshipLabel.color = ColorAt(Mathf.Clamp01(normalized));
            }
        }

        public void Hide()
        {
            choiceSelected = null;
            HideRelationship();
            if (panel != null)
                panel.SetActive(false);
        }

        private void HideRelationship()
        {
            if (relationshipRoot != null)
                relationshipRoot.SetActive(false);
        }

        private void PaintGradient()
        {
            if (relationshipFill == null)
                return;

            const int width = 64;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, 0, ColorAt(x / (width - 1f)));
            texture.Apply();
            relationshipFill.sprite = Sprite.Create(texture, new Rect(0f, 0f, width, 1f), new Vector2(0.5f, 0.5f), 100f);
            relationshipFill.color = Color.white;
        }

        private static Color ColorAt(float t)
        {
            Color bad = new Color(0.78f, 0.16f, 0.13f);
            Color mid = new Color(0.95f, 0.78f, 0.18f);
            Color good = new Color(0.18f, 0.68f, 0.28f);
            return t < 0.5f ? Color.Lerp(bad, mid, t * 2f) : Color.Lerp(mid, good, (t - 0.5f) * 2f);
        }

        /// <summary>Same as clicking the choice at <paramref name="index"/>.</summary>
        public void SelectChoice(int index)
        {
            if (index >= 0 && index < ChoiceCount)
                choiceSelected?.Invoke(index);
        }

        public string GetChoiceText(int index) =>
            index >= 0 && index < ChoiceCount && choiceLabels[index] != null ? choiceLabels[index].text : string.Empty;

        private void SetChoices(IReadOnlyList<string> choices)
        {
            ChoiceCount = choices != null && choiceTemplate != null ? choices.Count : 0;

            while (choiceButtons.Count < ChoiceCount)
                AddChoiceButton();

            for (int i = 0; i < choiceButtons.Count; i++)
            {
                bool used = i < ChoiceCount;
                choiceButtons[i].gameObject.SetActive(used);
                if (used && choiceLabels[i] != null)
                    choiceLabels[i].text = $"{i + 1}. {choices[i]}";
            }

            if (choiceContainer != null)
                choiceContainer.gameObject.SetActive(ChoiceCount > 0);
        }

        private void AddChoiceButton()
        {
            int index = choiceButtons.Count;
            Transform parent = choiceContainer != null ? choiceContainer : choiceTemplate.transform.parent;
            Button button = Instantiate(choiceTemplate, parent);
            button.name = $"Choice {index + 1}";
            button.onClick.AddListener(() => SelectChoice(index));
            choiceButtons.Add(button);
            choiceLabels.Add(button.GetComponentInChildren<Text>(true));
        }
    }
}

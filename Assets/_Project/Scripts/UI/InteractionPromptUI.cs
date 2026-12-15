using UnityEngine;
using UnityEngine.UI;

namespace Rush.UI
{
    /// <summary>
    /// On-screen prompt such as "Press E to Talk". Hidden until something calls <see cref="Show"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class InteractionPromptUI : MonoBehaviour
    {
        [Tooltip("Shown and hidden with the prompt. Use a child object, not this one.")]
        [SerializeField] private GameObject root;
        [SerializeField] private Text label;
        [Tooltip("{0} is replaced by the action, e.g. \"Talk\".")]
        [SerializeField] private string format = "Press E to {0}";

        private string currentAction;

        public bool IsVisible => root != null && root.activeSelf;
        public string LabelText => label != null ? label.text : string.Empty;

        private void Awake() => Hide();

        public void Show(string action)
        {
            if (action != currentAction)
            {
                currentAction = action;
                if (label != null)
                    label.text = string.Format(format, action);
            }

            if (root != null && !root.activeSelf)
                root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null && root.activeSelf)
                root.SetActive(false);
        }
    }
}

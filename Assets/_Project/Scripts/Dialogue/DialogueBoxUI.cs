using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Dialogue
{
    /// <summary>
    /// Visual novel-style bottom dialogue box with typewriter text and choice buttons.
    /// </summary>
    public sealed class DialogueBoxUI : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text speakerLabel;
        [SerializeField] TMP_Text bodyLabel;
        [SerializeField] Image portraitImage;
        [SerializeField] Image portraitFrame;
        [SerializeField] Transform choiceRoot;
        [SerializeField] Button choiceButtonPrefab;
        [SerializeField] TMP_Text continueHint;

        public bool IsVisible => root != null && root.activeSelf;

        public void Configure(
            GameObject panelRoot,
            TMP_Text speaker,
            TMP_Text body,
            Image portrait,
            Image frame,
            Transform choices,
            Button choicePrefab,
            TMP_Text hint)
        {
            root = panelRoot;
            speakerLabel = speaker;
            bodyLabel = body;
            portraitImage = portrait;
            portraitFrame = frame;
            choiceRoot = choices;
            choiceButtonPrefab = choicePrefab;
            continueHint = hint;
            Hide();
        }

        public void Show()
        {
            if (root != null)
            {
                root.SetActive(true);
            }
        }

        public void Hide()
        {
            ClearChoices();
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        public void SetSpeaker(string speaker)
        {
            if (speakerLabel != null)
            {
                speakerLabel.text = speaker;
            }
        }

        public void SetBody(string text)
        {
            if (bodyLabel != null)
            {
                bodyLabel.text = text;
            }
        }

        public void SetPortrait(Sprite sprite, Color tint)
        {
            if (portraitImage == null)
            {
                return;
            }

            portraitImage.sprite = sprite;
            portraitImage.color = sprite != null ? Color.white : tint;
            portraitImage.enabled = true;
            if (portraitFrame != null)
            {
                portraitFrame.color = Color.Lerp(tint, Color.white, 0.35f);
            }
        }

        public void SetContinueHintVisible(bool visible)
        {
            if (continueHint != null)
            {
                continueHint.gameObject.SetActive(visible);
            }
        }

        public void ClearChoices()
        {
            if (choiceRoot == null)
            {
                return;
            }

            for (int i = choiceRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(choiceRoot.GetChild(i).gameObject);
            }

            choiceRoot.gameObject.SetActive(false);
        }

        public void ShowChoices(DialogueChoice[] choices, System.Action<int> onChosen)
        {
            ClearChoices();
            if (choiceRoot == null || choices == null || choices.Length == 0)
            {
                return;
            }

            choiceRoot.gameObject.SetActive(true);
            for (int i = 0; i < choices.Length; i++)
            {
                int captured = i;
                Button button = CreateChoiceButton();
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = choices[i].label;
                }

                button.onClick.AddListener(() => onChosen?.Invoke(captured));
            }
        }

        Button CreateChoiceButton()
        {
            if (choiceButtonPrefab != null)
            {
                Button instance = Instantiate(choiceButtonPrefab, choiceRoot);
                instance.gameObject.SetActive(true);
                return instance;
            }

            GameObject go = new GameObject("Choice", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(choiceRoot, false);
            Image image = go.GetComponent<Image>();
            image.color = new Color(0.12f, 0.16f, 0.24f, 0.92f);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(420f, 42f);

            GameObject textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 22f;
            tmp.color = Color.white;
            RectTransform textRect = tmp.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }
    }
}

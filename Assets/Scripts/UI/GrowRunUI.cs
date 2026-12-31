using Grow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    public class GrowRunUI : MonoBehaviour
    {
        [SerializeField] float thriveDuration = 3.4f;
        [SerializeField] float thriveFadeDuration = 0.55f;

        GrowRunController runController;
        bool subscribed;
        GameObject thrivePanel;
        Text thriveText;
        CanvasGroup thriveGroup;
        float thriveTimer;
        bool thriveActive;

        GameObject lossPanel;
        CanvasGroup lossGroup;
        Text lossTitleText;
        Text lossDetailText;
        Button restartButton;

        GameObject winPanel;
        CanvasGroup winGroup;
        Text winTitleText;
        Text winDetailText;
        Button winRestartButton;

        GameObject warnPanel;
        Text warnText;

        void Awake()
        {
            BuildUi();
        }

        void OnEnable()
        {
            TrySubscribe();
        }

        void OnDisable()
        {
            if (runController != null && subscribed)
            {
                Unsubscribe(runController);
                subscribed = false;
            }
        }

        void Update()
        {
            TrySubscribe();
            UpdateThriveToast();
            UpdateStarveWarning();
        }

        void TrySubscribe()
        {
            if (subscribed)
            {
                return;
            }

            runController = FindFirstObjectByType<GrowRunController>();
            if (runController == null)
            {
                return;
            }

            Subscribe(runController);
            subscribed = true;
        }

        void Subscribe(GrowRunController controller)
        {
            controller.OnThrive += ShowThrive;
            controller.OnPlantDied += OnPlantDied;
            controller.OnRunLost += ShowLossOverlay;

        }

        void Unsubscribe(GrowRunController controller)
        {
            controller.OnThrive -= ShowThrive;
            controller.OnPlantDied -= OnPlantDied;
            controller.OnRunLost -= ShowLossOverlay;

        }

        void BuildUi()
        {
            ClearStalePanels();

            thrivePanel = CreatePanel("ThriveToast", transform);
            RectTransform thriveRect = thrivePanel.GetComponent<RectTransform>();
            thriveRect.anchorMin = new Vector2(0.5f, 1f);
            thriveRect.anchorMax = new Vector2(0.5f, 1f);
            thriveRect.pivot = new Vector2(0.5f, 1f);
            thriveRect.anchoredPosition = new Vector2(0f, -120f);
            thriveRect.sizeDelta = new Vector2(720f, 64f);

            thriveGroup = thrivePanel.AddComponent<CanvasGroup>();
            thriveGroup.alpha = 0f;
            thrivePanel.SetActive(false);

            thriveText = CreateLabel(thrivePanel.transform, "ThriveText", 22, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.72f, 1f));

            warnPanel = CreatePanel("StarveWarning", transform);
            RectTransform warnRect = warnPanel.GetComponent<RectTransform>();
            warnRect.anchorMin = new Vector2(0.5f, 1f);
            warnRect.anchorMax = new Vector2(0.5f, 1f);
            warnRect.pivot = new Vector2(0.5f, 1f);
            warnRect.anchoredPosition = new Vector2(0f, -196f);
            warnRect.sizeDelta = new Vector2(760f, 44f);
            warnPanel.GetComponent<Image>().color = new Color(0.28f, 0.1f, 0.08f, 0.78f);
            warnPanel.SetActive(false);

            warnText = CreateLabel(warnPanel.transform, "WarnText", 17, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.68f, 1f));

            lossPanel = CreatePanel("LossOverlay", transform);
            RectTransform lossRect = lossPanel.GetComponent<RectTransform>();
            lossRect.anchorMin = Vector2.zero;
            lossRect.anchorMax = Vector2.one;
            lossRect.offsetMin = Vector2.zero;
            lossRect.offsetMax = Vector2.zero;
            lossPanel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.02f, 0.82f);
            lossPanel.SetActive(false);

            lossGroup = lossPanel.AddComponent<CanvasGroup>();
            lossGroup.alpha = 1f;
            lossGroup.interactable = false;
            lossGroup.blocksRaycasts = false;

            GameObject card = CreatePanel("LossCard", lossPanel.transform);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(520f, 280f);
            card.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.07f, 0.96f);

            lossTitleText = CreateLabel(card.transform, "LossTitle", 30, TextAnchor.UpperCenter, new Color(0.92f, 0.55f, 0.48f, 1f));
            RectTransform titleRect = lossTitleText.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.55f);
            titleRect.anchorMax = new Vector2(1f, 0.92f);
            titleRect.offsetMin = new Vector2(24f, 0f);
            titleRect.offsetMax = new Vector2(-24f, 0f);
            lossTitleText.text = "Your plant wilted";

            lossDetailText = CreateLabel(card.transform, "LossDetail", 18, TextAnchor.UpperCenter, new Color(0.86f, 0.86f, 0.8f, 1f));
            RectTransform detailRect = lossDetailText.GetComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(0f, 0.28f);
            detailRect.anchorMax = new Vector2(1f, 0.55f);
            detailRect.offsetMin = new Vector2(28f, 0f);
            detailRect.offsetMax = new Vector2(-28f, 0f);
            lossDetailText.text = "Keep sun, water, and nutrients above 10.";

            restartButton = CreateButton(card.transform, "Restart", OnRestartClicked);
            RectTransform buttonRect = restartButton.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 28f);
            buttonRect.sizeDelta = new Vector2(220f, 52f);

            winPanel = CreatePanel("WinOverlay", transform);
            RectTransform winRect = winPanel.GetComponent<RectTransform>();
            winRect.anchorMin = Vector2.zero;
            winRect.anchorMax = Vector2.one;
            winRect.offsetMin = Vector2.zero;
            winRect.offsetMax = Vector2.zero;
            winPanel.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.04f, 0.78f);
            winPanel.SetActive(false);

            winGroup = winPanel.AddComponent<CanvasGroup>();
            winGroup.alpha = 1f;
            winGroup.interactable = false;
            winGroup.blocksRaycasts = false;

            GameObject winCard = CreatePanel("WinCard", winPanel.transform);
            RectTransform winCardRect = winCard.GetComponent<RectTransform>();
            winCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            winCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            winCardRect.pivot = new Vector2(0.5f, 0.5f);
            winCardRect.sizeDelta = new Vector2(540f, 300f);
            winCard.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.08f, 0.96f);

            winTitleText = CreateLabel(winCard.transform, "WinTitle", 30, TextAnchor.UpperCenter, new Color(0.78f, 0.95f, 0.58f, 1f));
            RectTransform winTitleRect = winTitleText.GetComponent<RectTransform>();
            winTitleRect.anchorMin = new Vector2(0f, 0.55f);
            winTitleRect.anchorMax = new Vector2(1f, 0.92f);
            winTitleRect.offsetMin = new Vector2(24f, 0f);
            winTitleRect.offsetMax = new Vector2(-24f, 0f);
            winTitleText.text = "Garden seeded!";

            winDetailText = CreateLabel(winCard.transform, "WinDetail", 18, TextAnchor.UpperCenter, new Color(0.86f, 0.9f, 0.82f, 1f));
            RectTransform winDetailRect = winDetailText.GetComponent<RectTransform>();
            winDetailRect.anchorMin = new Vector2(0f, 0.24f);
            winDetailRect.anchorMax = new Vector2(1f, 0.55f);
            winDetailRect.offsetMin = new Vector2(28f, 0f);
            winDetailRect.offsetMax = new Vector2(-28f, 0f);
            winDetailText.text = "Your flower spread allelopathic seeds and slowed nearby weeds.";

            winRestartButton = CreateButton(winCard.transform, "Play Again", OnRestartClicked);
            RectTransform winButtonRect = winRestartButton.GetComponent<RectTransform>();
            winButtonRect.anchorMin = new Vector2(0.5f, 0f);
            winButtonRect.anchorMax = new Vector2(0.5f, 0f);
            winButtonRect.pivot = new Vector2(0.5f, 0f);
            winButtonRect.anchoredPosition = new Vector2(0f, 28f);
            winButtonRect.sizeDelta = new Vector2(220f, 52f);
        }

        void ShowThrive(string message)
        {
            if (thriveText != null)
            {
                thriveText.text = message;
            }

            thriveActive = true;
            thriveTimer = 0f;
            thrivePanel.SetActive(true);
            thriveGroup.alpha = 1f;
        }

        void UpdateThriveToast()
        {
            if (!thriveActive || thriveGroup == null)
            {
                return;
            }

            thriveTimer += Time.deltaTime;
            if (thriveTimer >= thriveDuration)
            {
                float fadeT = (thriveTimer - thriveDuration) / thriveFadeDuration;
                thriveGroup.alpha = Mathf.Clamp01(1f - fadeT);
                if (fadeT >= 1f)
                {
                    thriveActive = false;
                    thrivePanel.SetActive(false);
                }
            }
        }

        void UpdateStarveWarning()
        {
            if (warnPanel == null || runController == null || !runController.IsRunActive || runController.HasLost)
            {
                if (warnPanel != null)
                {
                    warnPanel.SetActive(false);
                }

                return;
            }

            if (runController.IsStarving)
            {
                warnPanel.SetActive(true);
                string cause = GrowRunController.FormatStarveCause(runController.StarveCause);
                int secondsLeft = Mathf.CeilToInt(runController.StarveSecondsRemaining);
                string hint = cause == "nutrients"
                    ? "Raise it above 10 or your plant will wilt"
                    : $"Raise {cause} above 10 or your plant will wilt";
                warnText.text = $"{hint} in ~{secondsLeft}s";
            }
            else
            {
                warnPanel.SetActive(false);
            }
        }

        void OnPlantDied(string cause)
        {
            if (lossDetailText != null)
            {
                string label = GrowRunController.FormatStarveCause(cause);
                lossDetailText.text = $"Your plant starved — {label} stayed too low for too long.\nKeep sun, water, and nutrients above 10.";
            }
        }

        void ShowWinOverlay(int seedCount)
        {
            if (winDetailText != null)
            {
                winDetailText.text =
                    $"You released {seedCount} seed packets.\n" +
                    "Each landing suppresses nearby weeds and earns +1 GP — prototype garden dominance achieved.";
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            if (winGroup != null)
            {
                winGroup.interactable = true;
                winGroup.blocksRaycasts = true;
            }

            if (warnPanel != null)
            {
                warnPanel.SetActive(false);
            }

            if (thrivePanel != null)
            {
                thriveActive = false;
                thrivePanel.SetActive(false);
            }
        }

        void ShowLossOverlay()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (lossPanel != null)
            {
                lossPanel.SetActive(true);
            }

            if (lossGroup != null)
            {
                lossGroup.interactable = true;
                lossGroup.blocksRaycasts = true;
            }

            if (warnPanel != null)
            {
                warnPanel.SetActive(false);
            }

            if (thrivePanel != null)
            {
                thriveActive = false;
                thrivePanel.SetActive(false);
            }
        }

        void OnRestartClicked()
        {
            if (runController != null)
            {
                runController.RestartRun();
            }
        }

        void ClearStalePanels()
        {
            string[] panelNames = { "ThriveToast", "StarveWarning", "LossOverlay", "WinOverlay" };
            foreach (string panelName in panelNames)
            {
                Transform stale = transform.Find(panelName);
                if (stale != null)
                {
                    Destroy(stale.gameObject);
                }
            }
        }

        static GameObject CreatePanel(string name, Transform parent)
        {
            GameObject panel = new(name);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, new Color(0.05f, 0.05f, 0.05f, 0.86f));
            return panel;
        }

        static Text CreateLabel(Transform parent, string name, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject labelObject = new(name);
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new(label + "Button");
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.22f, 0.42f, 0.2f, 1f);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            GameObject textObject = new("Text");
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 20;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;

            return button;
        }
    }
}
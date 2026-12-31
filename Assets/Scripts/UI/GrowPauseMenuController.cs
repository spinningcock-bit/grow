using Grow.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Grow.UI
{
    public class GrowPauseMenuController : MonoBehaviour
    {
        [SerializeField] bool allowDuringTitle = false;

        public static GrowPauseMenuController Instance { get; private set; }

        Canvas pauseCanvas;
        CanvasGroup menuGroup;
        GameObject menuRoot;
        Text statusText;
        bool isOpen;
        float previousTimeScale = 1f;

        public bool IsOpen => isOpen;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureEventSystem();
            BuildMenu();
            CloseImmediate();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!isOpen && Time.timeScale <= 0f)
            {
                // Don't force-unpause if something else legitimately froze time.
                // Only repair a stuck zero timescale when the pause menu is closed.
                if (FindFirstObjectByType<TitleMenuController>() is TitleMenuController title
                    && title != null && !title.IsDismissed)
                {
                    // Title is fine with normal time.
                }

                Time.timeScale = 1f;
            }

            if (!WasEscapePressedThisFrame())
            {
                return;
            }

            TogglePause();
        }

        /// <summary>HUD / Esc / build-safe entry point.</summary>
        public void TogglePause()
        {
            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            if (titleMenu != null && !titleMenu.IsDismissed && !allowDuringTitle)
            {
                return;
            }

            // Don't steal Esc while seed placement is still choosing a spot.
            SeedPlacementController seed = FindFirstObjectByType<SeedPlacementController>();
            if (seed != null && seed.AwaitingPlacement && !isOpen)
            {
                return;
            }

            if (isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        static bool WasEscapePressedThisFrame()
        {
            // Input System only - avoid UnityEngine.Input / Grow.Input name clashes entirely.
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        public void Open()
        {
            if (menuRoot == null)
            {
                BuildMenu();
            }

            if (menuRoot == null)
            {
                return;
            }

            isOpen = true;
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            menuRoot.SetActive(true);
            if (menuGroup != null)
            {
                menuGroup.alpha = 1f;
                menuGroup.interactable = true;
                menuGroup.blocksRaycasts = true;
            }

            if (pauseCanvas != null)
            {
                pauseCanvas.enabled = true;
                pauseCanvas.sortingOrder = 900;
            }

            if (statusText != null)
            {
                int saveCount = GrowSaveSystem.GetOrderedSlots().Count;
                statusText.text = saveCount > 0
                    ? $"{saveCount} saved garden{(saveCount == 1 ? string.Empty : "s")} on disk"
                    : "No saved games yet - Esc or Menu button anytime";
            }
        }

        void Close()
        {
            if (!isOpen)
            {
                return;
            }

            CloseImmediate();
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        }

        void CloseImmediate()
        {
            isOpen = false;
            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }

            if (menuGroup != null)
            {
                menuGroup.interactable = false;
                menuGroup.blocksRaycasts = false;
            }
        }

        void OnResumeClicked()
        {
            Close();
        }

        void OnSaveAndExitClicked()
        {
            if (menuRoot == null)
            {
                return;
            }

            GrowSaveMenuPanels.ShowSaveNamePanel(
                menuRoot.transform.parent,
                saveName =>
                {
                    if (GrowSaveSystem.SaveNamed(saveName))
                    {
                        ExitGame();
                    }
                },
                () => { });
        }

        void OnLoadGameClicked()
        {
            if (menuRoot == null)
            {
                return;
            }

            GrowSaveMenuPanels.ShowLoadPanel(
                menuRoot.transform.parent,
                slot => GrowSaveSystem.RequestLoadAndReloadScene(slot.id),
                () => { });
        }

        void OnMainMenuClicked()
        {
            CloseImmediate();
            GrowSaveSystem.RequestReturnToTitle();
        }

        void OnExitClicked()
        {
            ExitGame();
        }

        static void ExitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void BuildMenu()
        {
            // Always use a dedicated high-sort canvas. Parenting under TitleCanvas broke Esc menu
            // in player builds (title raycaster disabled / canvas torn down).
            GameObject canvasObject = GameObject.Find("PauseCanvas");
            if (canvasObject == null)
            {
                canvasObject = new GameObject("PauseCanvas");
            }

            pauseCanvas = canvasObject.GetComponent<Canvas>();
            if (pauseCanvas == null)
            {
                pauseCanvas = canvasObject.AddComponent<Canvas>();
            }

            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 900;
            pauseCanvas.overrideSorting = true;

            if (canvasObject.GetComponent<CanvasScaler>() == null)
            {
                CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (canvasObject.GetComponent<GraphicRaycaster>() == null)
            {
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            if (menuRoot != null)
            {
                Destroy(menuRoot);
            }

            menuRoot = new GameObject("PauseMenu");
            menuRoot.transform.SetParent(canvasObject.transform, false);
            RectTransform rootRect = menuRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            menuGroup = menuRoot.AddComponent<CanvasGroup>();
            Image backdrop = menuRoot.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.06f, 0.78f);

            GameObject card = CreatePanel("PauseCard", menuRoot.transform);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(420f, 560f);
            card.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.08f, 0.96f);

            Text title = CreateLabel(card.transform, "Paused", 34, TextAnchor.UpperCenter, new Color(0.9f, 0.92f, 0.82f, 1f));
            RectTransform titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0.78f);
            titleRect.anchorMax = new Vector2(1f, 0.96f);
            titleRect.offsetMin = new Vector2(20f, 0f);
            titleRect.offsetMax = new Vector2(-20f, 0f);

            statusText = CreateLabel(card.transform, string.Empty, 15, TextAnchor.UpperCenter, new Color(0.7f, 0.76f, 0.68f, 1f));
            RectTransform statusRect = statusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 0.7f);
            statusRect.anchorMax = new Vector2(1f, 0.78f);
            statusRect.offsetMin = new Vector2(20f, 0f);
            statusRect.offsetMax = new Vector2(-20f, 0f);

            CreateMenuButton(card.transform, "Resume", new Vector2(0f, 140f), OnResumeClicked);
            CreateMenuButton(card.transform, "Controls", new Vector2(0f, 76f), OnControlsClicked, new Color(0.22f, 0.34f, 0.4f, 1f));
            CreateMenuButton(card.transform, "Main Menu", new Vector2(0f, 12f), OnMainMenuClicked, new Color(0.28f, 0.3f, 0.34f, 1f));
            CreateMenuButton(card.transform, "Load Game", new Vector2(0f, -52f), OnLoadGameClicked);
            CreateMenuButton(card.transform, "Save & Exit", new Vector2(0f, -116f), OnSaveAndExitClicked);
            CreateMenuButton(card.transform, "Exit Without Saving", new Vector2(0f, -180f), OnExitClicked);
        }

        void OnControlsClicked()
        {
            if (menuRoot == null)
            {
                return;
            }

            Transform parent = menuRoot.transform.parent;
            GameObject panel = new("ControlsPanel");
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.04f, 0.06f, 0.9f);

            GameObject card = CreatePanel("ControlsCard", panel.transform);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(520f, 480f);
            card.GetComponent<Image>().color = new Color(0.07f, 0.09f, 0.08f, 0.98f);

            Text title = CreateLabel(card.transform, "Controls", 30, TextAnchor.UpperCenter, new Color(0.9f, 0.92f, 0.82f, 1f));
            RectTransform titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.86f);
            titleRect.anchorMax = new Vector2(1f, 0.98f);
            titleRect.offsetMin = new Vector2(16f, 0f);
            titleRect.offsetMax = new Vector2(-16f, 0f);

            const string body =
                "Left click tip - aim root growth\n" +
                "Shift + click tip - split root or shoot (1 GP)\n" +
                "  (30% chance a shoot split grows two opposite stems)\n" +
                "Hold Z + drag lateral tip - redirect stem (1 GP)\n" +
                "Caps Lock + click any stem tip - start flower\n" +
                "F - release seeds (when bloom is ready, Surface view)\n" +
                "P - pause / resume a lateral shoot (1 GP)\n" +
                "V - toggle Underground / Surface\n" +
                "WASD - pan camera\n" +
                "Right mouse - orbit   Scroll - zoom\n" +
                "Esc - pause / cancel placement\n" +
                "\n" +
                "Tip: stem must be tall enough to flower (laterals a bit sooner).\n" +
                "Keep Sun / Water / Nutrients above 25% or growth stalls.";

            Text bodyText = CreateLabel(card.transform, body, 16, TextAnchor.UpperLeft, new Color(0.82f, 0.86f, 0.8f, 1f));
            RectTransform bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0.06f, 0.16f);
            bodyRect.anchorMax = new Vector2(0.94f, 0.84f);
            bodyRect.offsetMin = Vector2.zero;
            bodyRect.offsetMax = Vector2.zero;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            CreateMenuButton(card.transform, "Back", new Vector2(0f, -190f), () => Destroy(panel));
        }

        void CreateMenuButton(
            Transform parent,
            string label,
            Vector2 offset,
            UnityEngine.Events.UnityAction onClick,
            Color? backgroundColor = null)
        {
            GameObject buttonObject = new(label.Replace(" ", string.Empty) + "Button");
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(300f, 52f);

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, backgroundColor ?? new Color(0.18f, 0.38f, 0.2f, 1f));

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
        }

        static GameObject CreatePanel(string name, Transform parent)
        {
            GameObject panel = new(name);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, new Color(0.05f, 0.05f, 0.05f, 0.86f));
            return panel;
        }

        static Text CreateLabel(Transform parent, string value, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject labelObject = new("Label");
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
            text.text = value;
            return text;
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObject = new("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }
    }
}
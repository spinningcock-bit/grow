using System.Collections;
using Grow.Audio;
using Grow.CameraSystem;
using Grow.Core;
using Grow.Plant;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Grow.UI
{
    [DefaultExecutionOrder(-110)]
    public class TitleMenuController : MonoBehaviour
    {
        [SerializeField] bool showOnStart = true;
        [SerializeField] float fadeDuration = 0.85f;
        [SerializeField] float bootLoadMinSeconds = 0.55f;
        [SerializeField] float bootLoadFadeSeconds = 0.65f;

        CanvasGroup canvasGroup;
        GameObject titleRoot;
        GameObject bootLoadRoot;
        CanvasGroup bootLoadGroup;
        Text bootStatusLabel;
        bool isDismissed;
        bool autoResumePending;
        bool titleInteractive;
        float fadeTimer;
        SeedPlacementController seedPlacement;
        GrowHudUI hud;
        ResourceBarUI resourceBar;
        CameraModeController cameraController;

        public bool IsDismissed => isDismissed;

        void Awake()
        {
            if (GrowSaveSystem.ShouldAutoResume)
            {
                GrowSaveSystem.ClearAutoResume();
                isDismissed = true;
                autoResumePending = true;
                showOnStart = false;
                return;
            }

            if (!showOnStart)
            {
                isDismissed = true;
                return;
            }

            EnsureEventSystem();
            BuildTitleMenu();
            // Lock buttons until music beds are prewarmed (avoids freeze-on-click / mute title).
            SetTitleInteractive(false);
            BuildBootLoadScreen();
            HideGameplayUi();
        }

        void Start()
        {
            if (autoResumePending)
            {
                autoResumePending = false;
                seedPlacement = FindFirstObjectByType<SeedPlacementController>();
                if (seedPlacement != null)
                {
                    seedPlacement.enabled = true;
                }

                BeginGameFlow();
                return;
            }

            if (isDismissed)
            {
                return;
            }

            HideGameplayUi();

            cameraController = FindFirstObjectByType<CameraModeController>();
            cameraController?.EnterPlacementMode(Vector3.zero);

            seedPlacement = FindFirstObjectByType<SeedPlacementController>();
            if (seedPlacement != null)
            {
                seedPlacement.enabled = false;
            }

            StartCoroutine(BootLoadRoutine());
        }

        IEnumerator BootLoadRoutine()
        {
            float started = Time.unscaledTime;
            GrowAudioDirector audio = GrowAudioDirector.Instance
                ?? FindFirstObjectByType<GrowAudioDirector>();

            if (audio != null)
            {
                // Generate title/day/night/battle across frames; title music starts when ready.
                yield return StartCoroutine(audio.PrewarmForTitleBoot());
                UpdateBootStatus(1f);
            }
            else
            {
                UpdateBootStatus(1f);
                yield return null;
            }

            // Brief brand beat so the splash always reads, even on fast machines.
            float elapsed = Time.unscaledTime - started;
            if (elapsed < bootLoadMinSeconds)
            {
                yield return new WaitForSecondsRealtime(bootLoadMinSeconds - elapsed);
            }

            UpdateBootStatus(1f);

            // Fade brand splash away → interactive title.
            float fade = 0f;
            float fadeLen = Mathf.Max(0.15f, bootLoadFadeSeconds);
            while (fade < fadeLen)
            {
                fade += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(fade / fadeLen);
                t = t * t * (3f - 2f * t);
                if (bootLoadGroup != null)
                {
                    bootLoadGroup.alpha = 1f - t;
                }

                yield return null;
            }

            if (bootLoadRoot != null)
            {
                Destroy(bootLoadRoot);
                bootLoadRoot = null;
                bootLoadGroup = null;
            }

            SetTitleInteractive(true);
        }

        void UpdateBootStatus(float progress01)
        {
            if (bootStatusLabel == null)
            {
                return;
            }

            int pct = Mathf.Clamp(Mathf.RoundToInt(progress01 * 100f), 0, 100);
            if (pct < 30)
            {
                bootStatusLabel.text = "Tuning the garden…";
            }
            else if (pct < 60)
            {
                bootStatusLabel.text = "Warming the day…";
            }
            else if (pct < 90)
            {
                bootStatusLabel.text = "Settling the night…";
            }
            else
            {
                bootStatusLabel.text = "Ready to grow";
            }
        }

        void SetTitleInteractive(bool on)
        {
            titleInteractive = on;
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.interactable = on;
            canvasGroup.blocksRaycasts = on;
        }

        void BuildBootLoadScreen()
        {
            if (titleRoot == null)
            {
                return;
            }

            Transform canvas = titleRoot.transform.parent;
            bootLoadRoot = new GameObject("BrandBootLoad");
            bootLoadRoot.transform.SetParent(canvas, false);
            RectTransform rootRect = bootLoadRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Sit above the title menu so clicks never leak through mid-load.
            Canvas bootCanvas = bootLoadRoot.AddComponent<Canvas>();
            bootCanvas.overrideSorting = true;
            bootCanvas.sortingOrder = 520;
            bootLoadRoot.AddComponent<GraphicRaycaster>();

            bootLoadGroup = bootLoadRoot.AddComponent<CanvasGroup>();
            bootLoadGroup.alpha = 1f;
            bootLoadGroup.interactable = true;
            bootLoadGroup.blocksRaycasts = true;

            Image backdrop = bootLoadRoot.AddComponent<Image>();
            backdrop.color = new Color(0.05f, 0.09f, 0.12f, 1f);
            backdrop.raycastTarget = true;

            // Soft vignette ring
            GameObject glow = new("BrandGlow");
            glow.transform.SetParent(bootLoadRoot.transform, false);
            RectTransform glowRect = glow.AddComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(0.5f, 0.5f);
            glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            glowRect.sizeDelta = new Vector2(520f, 520f);
            Image glowImage = glow.AddComponent<Image>();
            glowImage.sprite = GrowUiChrome.CircleSprite;
            glowImage.color = new Color(0.18f, 0.42f, 0.28f, 0.22f);
            glowImage.raycastTarget = false;

            CreateBootLabel(bootLoadRoot.transform, "GROW", 132, new Color(0.95f, 0.86f, 0.42f), new Vector2(0f, 48f));
            CreateBootLabel(bootLoadRoot.transform, "Subsoil", 36, new Color(0.62f, 0.78f, 0.95f), new Vector2(0f, -28f));

            GameObject status = new("BootStatus");
            status.transform.SetParent(bootLoadRoot.transform, false);
            RectTransform statusRect = status.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0.5f);
            statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(0f, -110f);
            statusRect.sizeDelta = new Vector2(640f, 36f);
            bootStatusLabel = status.AddComponent<Text>();
            bootStatusLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bootStatusLabel.fontSize = 22;
            bootStatusLabel.alignment = TextAnchor.MiddleCenter;
            bootStatusLabel.color = new Color(0.72f, 0.78f, 0.74f, 0.95f);
            bootStatusLabel.text = "Tuning the garden…";
            bootStatusLabel.raycastTarget = false;

            // Thin progress bar under status
            GameObject barBg = new("BootBarBg");
            barBg.transform.SetParent(bootLoadRoot.transform, false);
            RectTransform barBgRect = barBg.AddComponent<RectTransform>();
            barBgRect.anchorMin = new Vector2(0.5f, 0.5f);
            barBgRect.anchorMax = new Vector2(0.5f, 0.5f);
            barBgRect.pivot = new Vector2(0.5f, 0.5f);
            barBgRect.anchoredPosition = new Vector2(0f, -150f);
            barBgRect.sizeDelta = new Vector2(280f, 6f);
            Image barBgImage = barBg.AddComponent<Image>();
            barBgImage.color = new Color(1f, 1f, 1f, 0.12f);
            barBgImage.raycastTarget = false;

            GameObject barFill = new("BootBarFill");
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform barFillRect = barFill.AddComponent<RectTransform>();
            barFillRect.anchorMin = new Vector2(0f, 0f);
            barFillRect.anchorMax = new Vector2(0f, 1f);
            barFillRect.pivot = new Vector2(0f, 0.5f);
            barFillRect.anchoredPosition = Vector2.zero;
            barFillRect.sizeDelta = new Vector2(0f, 0f);
            Image barFillImage = barFill.AddComponent<Image>();
            barFillImage.color = new Color(0.45f, 0.78f, 0.42f, 0.95f);
            barFillImage.raycastTarget = false;
            bootLoadRoot.AddComponent<BootLoadBarDriver>().Bind(barFillRect, () =>
            {
                GrowAudioDirector a = GrowAudioDirector.Instance;
                return a != null ? a.MusicPrewarmProgress : 1f;
            });
        }

        static void CreateBootLabel(Transform parent, string text, int size, Color color, Vector2 offset)
        {
            GameObject labelObject = new(text + "BootLabel");
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(900f, size + 28f);

            Text label = labelObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
        }

        /// <summary>Tiny helper so the brand bar tracks prewarm without cluttering Update.</summary>
        sealed class BootLoadBarDriver : MonoBehaviour
        {
            RectTransform fill;
            System.Func<float> progress;

            public void Bind(RectTransform fillRect, System.Func<float> progressGetter)
            {
                fill = fillRect;
                progress = progressGetter;
            }

            void Update()
            {
                if (fill == null || progress == null)
                {
                    return;
                }

                float p = Mathf.Clamp01(progress());
                // Parent bar is 280 wide — stretch fill by anchor.
                fill.anchorMax = new Vector2(p, 1f);
                fill.sizeDelta = Vector2.zero;
            }
        }

        void Update()
        {
            if (!isDismissed || canvasGroup == null)
            {
                return;
            }

            fadeTimer += Time.deltaTime;
            float t = Mathf.Clamp01(fadeTimer / fadeDuration);
            canvasGroup.alpha = 1f - t;

            if (t >= 1f)
            {
                titleRoot.SetActive(false);
                enabled = false;
            }
        }

        void OnStartClicked()
        {
            if (titleRoot == null)
            {
                return;
            }

            FlowerSpeciesPickerPanel.Show(
                titleRoot.transform.parent,
                species =>
                {
                    SpeciesSession.Set(species);
                    // How-to before seed place — fixes the old "extra click then OK" friction.
                    HowToPlayPanel.Show(
                        titleRoot.transform.parent,
                        onLetGrow: BeginGameFlow,
                        onBack: null);
                },
                () => { });
        }

        void OnLoadGameClicked()
        {
            if (titleRoot == null)
            {
                return;
            }

            GrowSaveMenuPanels.ShowLoadPanel(
                titleRoot.transform.parent,
                slot =>
                {
                    GrowSaveSystem.QueueLoadSlot(slot.id);
                    if (!string.IsNullOrEmpty(slot.data?.speciesId))
                    {
                        SpeciesSession.SetById(slot.data.speciesId);
                    }

                    BeginGameFlow();
                },
                () => { });
        }

        void BeginGameFlow()
        {
            if (isDismissed)
            {
                return;
            }

            isDismissed = true;
            fadeTimer = 0f;

            // Stop blocking world/UI clicks during the fade (was the "must click once first" bug).
            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (titleRoot != null)
            {
                Canvas titleCanvas = titleRoot.GetComponentInParent<Canvas>();
                if (titleCanvas != null)
                {
                    GraphicRaycaster raycaster = titleCanvas.GetComponent<GraphicRaycaster>();
                    if (raycaster != null)
                    {
                        raycaster.enabled = false;
                    }
                }
            }

            HideHelp();

            GrowAudioDirector audioDirector = GrowAudioDirector.Instance;
            if (audioDirector == null)
            {
                audioDirector = FindFirstObjectByType<GrowAudioDirector>();
            }

            audioDirector?.EnterGardenMusic();

            hud = GrowGameplayCanvas.EnsureHud();

            if (resourceBar != null)
            {
                resourceBar.gameObject.SetActive(true);
            }

            if (seedPlacement != null)
            {
                seedPlacement.enabled = true;
                seedPlacement.BeginPlacementFlow();
            }
        }

        void HideGameplayUi()
        {
            hud = GrowGameplayCanvas.EnsureHud();
            if (hud != null)
            {
                hud.HideGameplayHud();
            }

            GrowRunUI runUi = FindFirstObjectByType<GrowRunUI>();
            if (runUi != null)
            {
                runUi.enabled = false;
            }

            resourceBar = FindFirstObjectByType<ResourceBarUI>();
            if (resourceBar != null)
            {
                resourceBar.gameObject.SetActive(false);
            }
        }

        void BuildTitleMenu()
        {
            GameObject staleCanvas = GameObject.Find("TitleCanvas");
            if (staleCanvas != null)
            {
                Destroy(staleCanvas);
            }

            Canvas mainCanvas = FindFirstObjectByType<Canvas>();
            if (mainCanvas != null)
            {
                Transform staleMenu = mainCanvas.transform.Find("TitleMenu");
                if (staleMenu != null)
                {
                    Destroy(staleMenu.gameObject);
                }
            }

            GameObject canvasObject = new("TitleCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            titleRoot = new GameObject("TitleMenu");
            titleRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = titleRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            canvasGroup = titleRoot.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            Image backdrop = titleRoot.AddComponent<Image>();
            backdrop.sprite = GrowTitleBackground.GetSprite();
            backdrop.type = Image.Type.Simple;
            backdrop.preserveAspect = false;
            backdrop.color = Color.white;
            backdrop.raycastTarget = true;

            GameObject scrim = new("TitleScrim");
            scrim.transform.SetParent(titleRoot.transform, false);
            RectTransform scrimRect = scrim.AddComponent<RectTransform>();
            scrimRect.anchorMin = Vector2.zero;
            scrimRect.anchorMax = Vector2.one;
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;
            Image scrimImage = scrim.AddComponent<Image>();
            scrimImage.color = new Color(0.04f, 0.08f, 0.12f, 0.38f);
            scrimImage.raycastTarget = false;

            CreateAccentBar(titleRoot.transform, new Vector2(0.5f, 0.72f), new Color(0.35f, 0.62f, 0.92f, 0.55f), 420f);
            CreateAccentBar(titleRoot.transform, new Vector2(0.5f, 0.28f), new Color(0.28f, 0.48f, 0.22f, 0.35f), 520f);

            CreateTitleLabel(titleRoot.transform, "GROW", 118, new Color(0.95f, 0.86f, 0.42f), new Vector2(0f, 120f));
            CreateTitleLabel(titleRoot.transform, "Subsoil", 42, new Color(0.62f, 0.78f, 0.95f), new Vector2(0f, 36f));
            CreateTitleLabel(titleRoot.transform, "Reach down · Rise up", 22, new Color(0.78f, 0.82f, 0.74f), new Vector2(0f, -12f));

            CreateSeedEmblem(titleRoot.transform);
            CreateDisplayModeToggle(titleRoot.transform);
            CreateLoadGameButton(titleRoot.transform);
            CreateStartButton(titleRoot.transform, new Vector2(0f, -318f));

            CreateHowToPlayButton(titleRoot.transform);
            CreateFooter(titleRoot.transform, "Prototype — underground roots, surface shoots, living weather");
        }

        void CreateHowToPlayButton(Transform parent)
        {
            CreateMenuButton(parent, "HowToPlayButton", "HOW TO PLAY", new Vector2(0f, 292f),
                new Color(0.2f, 0.28f, 0.38f, 0.92f), ShowHelp);
        }

        void ShowHelp()
        {
            if (titleRoot == null)
            {
                return;
            }

            HowToPlayPanel.Show(
                titleRoot.transform.parent,
                onLetGrow: () =>
                {
                    // Already saw how-to — pick flower then plant (no second tutorial).
                    FlowerSpeciesPickerPanel.Show(
                        titleRoot.transform.parent,
                        species =>
                        {
                            SpeciesSession.Set(species);
                            BeginGameFlow();
                        },
                        () => { });
                },
                onBack: () => { });
        }

        void HideHelp()
        {
            // Legacy help panel removed — how-to is HowToPlayPanel now.
        }

        static void CreateAccentBar(Transform parent, Vector2 anchorY, Color color, float width)
        {
            GameObject bar = new("Accent");
            bar.transform.SetParent(parent, false);
            RectTransform rect = bar.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, anchorY.y);
            rect.anchorMax = new Vector2(0.5f, anchorY.y);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, 3f);
            Image image = bar.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        static void CreateTitleLabel(Transform parent, string text, int size, Color color, Vector2 offset)
        {
            GameObject labelObject = new(text + "Label");
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(900f, size + 24f);

            Text label = labelObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
        }

        void CreateSeedEmblem(Transform parent)
        {
            GameObject emblem = new("SeedEmblem");
            emblem.transform.SetParent(parent, false);
            RectTransform rect = emblem.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -110f);
            rect.sizeDelta = new Vector2(54f, 54f);

            Image image = emblem.AddComponent<Image>();
            image.sprite = GrowUiChrome.CircleSprite;
            image.color = new Color(0.72f, 0.48f, 0.14f, 1f);
            image.raycastTarget = false;

            GameObject glow = new("SeedGlow");
            glow.transform.SetParent(emblem.transform, false);
            RectTransform glowRect = glow.AddComponent<RectTransform>();
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = new Vector2(-16f, -16f);
            glowRect.offsetMax = new Vector2(16f, 16f);
            Image glowImage = glow.AddComponent<Image>();
            glowImage.sprite = GrowUiChrome.CircleSprite;
            glowImage.color = new Color(0.95f, 0.72f, 0.2f, 0.22f);
            glowImage.raycastTarget = false;
            glow.transform.SetAsFirstSibling();

            emblem.AddComponent<TitleSeedPulse>();
        }

        void CreateDisplayModeToggle(Transform parent)
        {
            GameObject row = new("DisplayModeRow");
            row.transform.SetParent(parent, false);
            RectTransform rowRect = row.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0.5f, 0.5f);
            rowRect.anchoredPosition = new Vector2(0f, -178f);
            rowRect.sizeDelta = new Vector2(420f, 52f);

            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            bool fullscreen = DisplaySettings.CurrentMode == DisplaySettings.Mode.Fullscreen;
            CreateDisplayModeButton(row.transform, "WindowedButton", "WINDOWED", !fullscreen,
                () => DisplaySettings.CurrentMode = DisplaySettings.Mode.Windowed);
            CreateDisplayModeButton(row.transform, "FullscreenButton", "FULLSCREEN", fullscreen,
                () => DisplaySettings.CurrentMode = DisplaySettings.Mode.Fullscreen);
        }

        static void CreateDisplayModeButton(
            Transform parent,
            string objectName,
            string label,
            bool selected,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new(objectName);
            buttonObject.transform.SetParent(parent, false);

            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            layout.minWidth = 190f;
            layout.preferredHeight = 44f;

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, selected
                ? new Color(0.22f, 0.44f, 0.58f, 0.95f)
                : new Color(0.12f, 0.16f, 0.22f, 0.88f));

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
            text.fontSize = 18;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.88f, 0.94f, 0.98f, 1f);
            text.text = label;
        }

        void CreateLoadGameButton(Transform parent)
        {
            CreateMenuButton(parent, "LoadGameButton", "LOAD GAME", new Vector2(0f, -252f),
                new Color(0.16f, 0.34f, 0.52f, 0.95f), OnLoadGameClicked);
        }

        void CreateStartButton(Transform parent, Vector2 position)
        {
            CreateMenuButton(parent, "StartButton", "NEW GAME", position,
                new Color(0.18f, 0.42f, 0.2f, 0.95f), OnStartClicked);
        }

        void CreateMenuButton(
            Transform parent,
            string objectName,
            string label,
            Vector2 position,
            Color color,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new(objectName);
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(280f, 68f);

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, color);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = new Color(color.r + 0.06f, color.g + 0.08f, color.b + 0.06f, 1f);
            colors.pressedColor = new Color(color.r - 0.06f, color.g - 0.06f, color.b - 0.06f, 1f);
            button.colors = colors;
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
            text.fontSize = 30;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.92f, 0.98f, 0.86f, 1f);
            text.text = label;
        }

        static void CreateFooter(Transform parent, string textValue)
        {
            GameObject footer = new("Footer");
            footer.transform.SetParent(parent, false);
            RectTransform rect = footer.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 36f);
            rect.sizeDelta = new Vector2(900f, 28f);

            Text text = footer.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.62f, 0.68f, 0.72f, 0.9f);
            text.text = textValue;
            text.raycastTarget = false;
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
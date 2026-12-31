using Grow.CameraSystem;
using Grow.Core;
using Grow.Input;
using Grow.Plant;
using Grow.Roots;
using Grow.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Grow.UI
{
    public class GrowHudUI : MonoBehaviour
    {
        [SerializeField] Color buttonColor = new(0.18f, 0.18f, 0.18f, 1f);
        [SerializeField] Color activeButtonColor = new(0.25f, 0.45f, 0.22f, 1f);

        CameraModeController cameraController;
        Text statusText;
        Text hintsText;
        Text windText;
        Text growthPointsText;
        Text placementNutrientText;
        Text victoryBuffText;
        GameObject victoryBuffPanel;
        Button undergroundButton;
        Button surfaceButton;
        GameObject modeToolbar;
        GameObject statusPanel;
        GameObject windPanel;
        GameObject splitsPanel;
        GameObject placementNutrientPanel;
        GameObject placementIntroOverlay;
        Button placementIntroOkButton;
        GameObject seedStockpilePanel;
        Button seedStockpileButton;
        Text seedStockpileText;
        bool placementMode;
        bool placementIntroDismissed;
        bool placementIntroEverDismissed;
        bool consumeIntroDismissClickRelease;
        bool undergroundHintActive;
        float undergroundHintUntil;
        bool hudBuilt;

        static readonly Color UndergroundHintPulseColor = new(0.42f, 0.82f, 0.38f, 1f);

        public bool IsPlacementIntroOpen =>
            placementIntroOverlay != null
            && placementIntroOverlay.activeSelf
            && !placementIntroDismissed;

        /// <summary>How-to already covered controls — go straight to seed placement UI.</summary>
        public void SkipPlacementIntro()
        {
            placementIntroDismissed = true;
            placementIntroEverDismissed = true;
            consumeIntroDismissClickRelease = false;
            if (placementIntroOverlay != null)
            {
                placementIntroOverlay.SetActive(false);
            }

            if (placementNutrientPanel != null && placementMode)
            {
                placementNutrientPanel.SetActive(true);
            }

            RefreshPlacementNutrientBar();
        }

        bool seedInventorySubscribed;

        void Awake()
        {
            EnsureHudLayout();
            EnsureEventSystem();
            EnsureHudBuilt();

            TitleMenuController titleMenu = FindFirstObjectByType<TitleMenuController>();
            if (titleMenu != null && !titleMenu.IsDismissed)
            {
                HideGameplayHud();
            }
        }

        public void EnsureHudBuilt()
        {
            if (hudBuilt && modeToolbar != null && statusPanel != null)
            {
                return;
            }

            BuildHud();
            hudBuilt = true;
        }

        public void HideGameplayHud()
        {
            placementIntroDismissed = false;
            placementIntroEverDismissed = false;
            SetPlacementMode(false);
            enabled = false;
            gameObject.SetActive(false);
        }

        public void ShowGameplayHud(bool placementActive = false)
        {
            EnsureHudBuilt();
            gameObject.SetActive(true);
            enabled = true;
            if (placementActive)
            {
                BeginPlacementUi();
            }
            else
            {
                SetPlacementMode(false);
            }
        }

        public void ShowUndergroundViewHint(float durationSeconds = 14f)
        {
            EnsureHudBuilt();
            undergroundHintActive = true;
            undergroundHintUntil = Time.time + durationSeconds;
        }

        void ClearUndergroundViewHint()
        {
            undergroundHintActive = false;
            undergroundHintUntil = 0f;
        }

        public void BeginPlacementUi()
        {
            EnsureHudBuilt();
            placementIntroDismissed = placementIntroEverDismissed;
            SetPlacementMode(true);

            if (!placementIntroDismissed)
            {
                ShowPlacementIntroOverlay();
            }
        }

        bool growthPointsSubscribed;

        void Start()
        {
            EnsureGrowthPointsSubscription();
            EnsureSeedInventorySubscription();
        }

        void OnDestroy()
        {
            if (growthPointsSubscribed && GrowthPoints.Instance != null)
            {
                GrowthPoints.Instance.PointsChanged -= RefreshGrowthPoints;
            }

            if (seedInventorySubscribed && PlayerSeedInventory.Instance != null)
            {
                PlayerSeedInventory.Instance.SeedsChanged -= RefreshSeedStockpile;
            }
        }

        void EnsureGrowthPointsSubscription()
        {
            if (growthPointsSubscribed || GrowthPoints.Instance == null)
            {
                return;
            }

            GrowthPoints.Instance.PointsChanged += RefreshGrowthPoints;
            growthPointsSubscribed = true;
            RefreshGrowthPoints();
        }

        void Update()
        {
            DisableUiKeyboardNavigation();
            EnsureGameplayPlacementUiState();
            RefreshStatus();
            RefreshHints();
            RefreshWind();
            RefreshGrowthPoints();
            RefreshVictoryBuff();
            RefreshSeedStockpile();
            RefreshButtons();
        }

        static void DisableUiKeyboardNavigation()
        {
            if (EventSystem.current == null)
            {
                return;
            }

            InputSystemUIInputModule module = EventSystem.current.GetComponent<InputSystemUIInputModule>();
            if (module == null)
            {
                return;
            }

            if (module.move != null)
            {
                module.move = null;
            }
        }

        static bool HasMovementKeyPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            return keyboard.wKey.isPressed
                || keyboard.aKey.isPressed
                || keyboard.sKey.isPressed
                || keyboard.dKey.isPressed
                || keyboard.qKey.isPressed
                || keyboard.eKey.isPressed;
        }

        void EnsureGameplayPlacementUiState()
        {
            SeedPlacementController seedPlacement = FindFirstObjectByType<SeedPlacementController>();
            SatelliteSeedPlacementController satellitePlacement = FindFirstObjectByType<SatelliteSeedPlacementController>();
            bool initialPlacementUi = seedPlacement != null && seedPlacement.AwaitingPlacement;
            bool actuallyPlacing = initialPlacementUi
                || (satellitePlacement != null && satellitePlacement.IsPlacing);

            if (placementMode && !initialPlacementUi)
            {
                SetPlacementMode(false);
            }

            if (!actuallyPlacing && HasMovementKeyPressed() && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void EnsureHudLayout()
        {
            transform.localScale = Vector3.one;

            RectTransform rect = GetComponent<RectTransform>();
            if (rect == null)
            {
                rect = gameObject.AddComponent<RectTransform>();
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystemObject = new("EventSystem");
                eventSystemObject.AddComponent<EventSystem>();
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
            }

            Canvas canvas = GrowGameplayCanvas.GetCanvas();
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        void BuildHud()
        {
            cameraController = FindFirstObjectByType<CameraModeController>();
            ClearStaleHudChildren();

            modeToolbar = CreatePanel("ModeToolbar", transform);
            RectTransform toolbarRect = modeToolbar.GetComponent<RectTransform>();
            toolbarRect.anchorMin = new Vector2(0.5f, 0f);
            toolbarRect.anchorMax = new Vector2(0.5f, 0f);
            toolbarRect.pivot = new Vector2(0.5f, 0f);
            toolbarRect.anchoredPosition = new Vector2(0f, 24f);
            toolbarRect.sizeDelta = new Vector2(420f, 72f);

            HorizontalLayoutGroup layout = modeToolbar.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;

            undergroundButton = CreateButton(modeToolbar.transform, "Underground", OnUndergroundClicked);
            surfaceButton = CreateButton(modeToolbar.transform, "Surface", OnSurfaceClicked);

            statusPanel = CreatePanel("StatusPanel", transform);
            RectTransform statusRect = statusPanel.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 0f);
            statusRect.anchorMax = new Vector2(0.5f, 0f);
            statusRect.pivot = new Vector2(0.5f, 0f);
            statusRect.anchoredPosition = new Vector2(0f, 108f);
            statusRect.sizeDelta = new Vector2(680f, 38f);

            GameObject statusLabel = new("StatusText");
            statusLabel.transform.SetParent(statusPanel.transform, false);
            RectTransform labelRect = statusLabel.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 4f);
            labelRect.offsetMax = new Vector2(-12f, -4f);

            statusText = statusLabel.AddComponent<Text>();
            statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            statusText.fontSize = 17;
            statusText.alignment = TextAnchor.MiddleCenter;
            statusText.color = new Color(0.92f, 0.92f, 0.88f, 1f);
            statusText.text = "Grow — Subsoil";

            // Bottom-left how-to panel removed — covered by HowToPlayPanel before planting.
            hintsText = null;

            windPanel = CreatePanel("WindPanel", transform);
            RectTransform windRect = windPanel.GetComponent<RectTransform>();
            windRect.anchorMin = new Vector2(1f, 1f);
            windRect.anchorMax = new Vector2(1f, 1f);
            windRect.pivot = new Vector2(1f, 1f);
            windRect.anchoredPosition = new Vector2(-20f, -20f);
            windRect.sizeDelta = new Vector2(220f, 52f);

            GameObject windLabel = new("WindText");
            windLabel.transform.SetParent(windPanel.transform, false);
            RectTransform windLabelRect = windLabel.AddComponent<RectTransform>();
            windLabelRect.anchorMin = Vector2.zero;
            windLabelRect.anchorMax = Vector2.one;
            windLabelRect.offsetMin = new Vector2(12f, 6f);
            windLabelRect.offsetMax = new Vector2(-12f, -6f);

            windText = windLabel.AddComponent<Text>();
            windText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            windText.fontSize = 17;
            windText.alignment = TextAnchor.MiddleRight;
            windText.color = new Color(0.88f, 0.93f, 1f, 1f);
            windText.text = "Wind —";

            splitsPanel = CreatePanel("SplitsPanel", transform);
            RectTransform splitsRect = splitsPanel.GetComponent<RectTransform>();
            splitsRect.anchorMin = new Vector2(1f, 1f);
            splitsRect.anchorMax = new Vector2(1f, 1f);
            splitsRect.pivot = new Vector2(1f, 1f);
            splitsRect.anchoredPosition = new Vector2(-20f, -82f);
            splitsRect.sizeDelta = new Vector2(200f, 44f);

            growthPointsText = CreateSplitLabel(splitsPanel.transform, "GrowthPointsText", Vector2.zero, Vector2.one, new Color(0.92f, 0.78f, 0.38f, 1f));
            growthPointsText.text = "GP —";

            victoryBuffPanel = CreatePanel("VictoryBuffPanel", transform);
            RectTransform buffRect = victoryBuffPanel.GetComponent<RectTransform>();
            buffRect.anchorMin = new Vector2(1f, 1f);
            buffRect.anchorMax = new Vector2(1f, 1f);
            buffRect.pivot = new Vector2(1f, 1f);
            buffRect.anchoredPosition = new Vector2(-20f, -136f);
            buffRect.sizeDelta = new Vector2(220f, 44f);
            victoryBuffPanel.GetComponent<Image>().color = new Color(0.22f, 0.38f, 0.16f, 0.92f);
            victoryBuffText = CreateSplitLabel(
                victoryBuffPanel.transform,
                "VictoryBuffText",
                Vector2.zero,
                Vector2.one,
                new Color(0.85f, 1f, 0.55f, 1f));
            victoryBuffText.text = "Dig boost!";
            victoryBuffPanel.SetActive(false);

            placementNutrientPanel = CreatePanel("PlacementNutrientPanel", transform);
            RectTransform nutrientRect = placementNutrientPanel.GetComponent<RectTransform>();
            nutrientRect.anchorMin = new Vector2(0.5f, 1f);
            nutrientRect.anchorMax = new Vector2(0.5f, 1f);
            nutrientRect.pivot = new Vector2(0.5f, 1f);
            nutrientRect.anchoredPosition = new Vector2(0f, -18f);
            nutrientRect.sizeDelta = new Vector2(820f, 52f);
            placementNutrientPanel.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.08f, 0.94f);

            GameObject nutrientLabel = new("NutrientNeedsText");
            nutrientLabel.transform.SetParent(placementNutrientPanel.transform, false);
            RectTransform nutrientLabelRect = nutrientLabel.AddComponent<RectTransform>();
            nutrientLabelRect.anchorMin = Vector2.zero;
            nutrientLabelRect.anchorMax = Vector2.one;
            nutrientLabelRect.offsetMin = new Vector2(16f, 6f);
            nutrientLabelRect.offsetMax = new Vector2(-16f, -6f);

            placementNutrientText = nutrientLabel.AddComponent<Text>();
            placementNutrientText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placementNutrientText.fontSize = 20;
            placementNutrientText.fontStyle = FontStyle.Bold;
            placementNutrientText.alignment = TextAnchor.MiddleCenter;
            placementNutrientText.color = new Color(0.92f, 0.96f, 0.9f, 1f);
            placementNutrientText.supportRichText = true;
            placementNutrientText.text = string.Empty;

            placementNutrientPanel.SetActive(false);
            BuildPlacementIntroOverlay();
            BuildSeedStockpilePanel();
        }

        void BuildSeedStockpilePanel()
        {
            seedStockpilePanel = CreatePanel("SeedStockpilePanel", transform);
            RectTransform panelRect = seedStockpilePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-24f, 0f);
            panelRect.sizeDelta = new Vector2(140f, 56f);
            seedStockpilePanel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.07f, 0.92f);

            GameObject buttonObject = new("SeedStockpileButton");
            buttonObject.transform.SetParent(seedStockpilePanel.transform, false);
            RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.one;
            buttonRect.offsetMin = Vector2.zero;
            buttonRect.offsetMax = Vector2.zero;

            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.24f, 0.38f, 0.18f, 1f);
            seedStockpileButton = buttonObject.AddComponent<Button>();
            seedStockpileButton.targetGraphic = buttonImage;
            seedStockpileButton.onClick.AddListener(OnSeedStockpileClicked);

            GameObject labelObject = new("SeedStockpileText");
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);

            seedStockpileText = labelObject.AddComponent<Text>();
            seedStockpileText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            seedStockpileText.fontSize = 18;
            seedStockpileText.fontStyle = FontStyle.Bold;
            seedStockpileText.alignment = TextAnchor.MiddleCenter;
            seedStockpileText.color = new Color(0.94f, 0.9f, 0.62f, 1f);
            seedStockpileText.text = "Seed 0";
        }

        void EnsureSeedInventorySubscription()
        {
            if (seedInventorySubscribed || PlayerSeedInventory.Instance == null)
            {
                return;
            }

            PlayerSeedInventory.Instance.SeedsChanged += RefreshSeedStockpile;
            seedInventorySubscribed = true;
            RefreshSeedStockpile();
        }

        void EnsureSeedStockpileLayout()
        {
            if (seedStockpilePanel == null)
            {
                return;
            }

            RectTransform panelRect = seedStockpilePanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 0.5f);
            panelRect.pivot = new Vector2(1f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-24f, 0f);
            panelRect.sizeDelta = new Vector2(140f, 56f);
        }

        void RefreshSeedStockpile()
        {
            EnsureSeedInventorySubscription();
            EnsureSeedStockpileLayout();

            SatelliteSeedPlacementController satellitePlacement = FindFirstObjectByType<SatelliteSeedPlacementController>();
            bool satellitePlacing = satellitePlacement != null && satellitePlacement.IsPlacing;

            if (placementMode || satellitePlacing || seedStockpilePanel == null || seedStockpileText == null)
            {
                if (seedStockpilePanel != null)
                {
                    seedStockpilePanel.SetActive(false);
                }

                return;
            }

            PlayerSeedInventory inventory = PlayerSeedInventory.Instance;
            int count = inventory != null ? inventory.SeedCount : 0;
            seedStockpilePanel.SetActive(true);
            seedStockpileText.text = $"Seed {count}";

            if (seedStockpileButton != null)
            {
                seedStockpileButton.interactable = count > 0;
                Image image = seedStockpileButton.GetComponent<Image>();
                if (image != null)
                {
                    image.color = count > 0
                        ? new Color(0.28f, 0.48f, 0.22f, 1f)
                        : new Color(0.18f, 0.2f, 0.16f, 0.85f);
                }
            }
        }

        void OnSeedStockpileClicked()
        {
            ClearSelectedUi();

            SatelliteSeedPlacementController placement = FindFirstObjectByType<SatelliteSeedPlacementController>();
            if (placement == null || !placement.TryBeginPlacement())
            {
                return;
            }

            if (seedStockpilePanel != null)
            {
                seedStockpilePanel.SetActive(false);
            }
        }

        static void ClearSelectedUi()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void SetPlacementMode(bool active)
        {
            placementMode = active;

            if (statusPanel != null)
            {
                statusPanel.SetActive(!active);
            }

            if (modeToolbar != null)
            {
                modeToolbar.SetActive(!active);
            }

            if (windPanel != null)
            {
                windPanel.SetActive(!active);
            }

            Transform staleHints = transform.Find("HintsPanel");
            if (staleHints != null)
            {
                Destroy(staleHints.gameObject);
            }

            if (splitsPanel != null)
            {
                splitsPanel.SetActive(!active);
            }

            if (victoryBuffPanel != null && active)
            {
                victoryBuffPanel.SetActive(false);
            }

            if (seedStockpilePanel != null)
            {
                seedStockpilePanel.SetActive(!active);
            }

            if (placementNutrientPanel != null)
            {
                placementNutrientPanel.SetActive(!active || placementIntroDismissed);
            }

            if (placementIntroOverlay != null)
            {
                placementIntroOverlay.SetActive(active && !placementIntroDismissed);
            }

            if (!active || placementIntroDismissed)
            {
                RefreshPlacementNutrientBar();
            }
        }

        void RefreshWind()
        {
            if (placementMode || windText == null)
            {
                return;
            }

            EnvironmentController environment = FindFirstObjectByType<EnvironmentController>();
            if (environment == null)
            {
                windText.text = "Wind —";
                return;
            }

            windText.text = $"Wind {environment.WindSpeed:0.0}";
        }

        void RefreshGrowthPoints()
        {
            EnsureGrowthPointsSubscription();

            if (placementMode || growthPointsText == null)
            {
                return;
            }

            GrowthPoints gp = GrowthPoints.Instance;
            if (gp == null)
            {
                growthPointsText.text = "GP —";
                return;
            }

            growthPointsText.text = $"GP {gp.Points}";
        }

        void RefreshVictoryBuff()
        {
            if (victoryBuffPanel == null || victoryBuffText == null)
            {
                return;
            }

            if (placementMode)
            {
                victoryBuffPanel.SetActive(false);
                return;
            }

            PlantCore player = PlantCore.Player;
            RootVictoryBuff buff = player != null ? player.GetComponent<RootVictoryBuff>() : null;
            if (buff == null || !buff.IsActive)
            {
                victoryBuffPanel.SetActive(false);
                return;
            }

            victoryBuffPanel.SetActive(true);
            int secs = Mathf.CeilToInt(buff.SecondsRemaining);
            victoryBuffText.text = $"Dig boost! {secs}s";
        }

        static Text CreateSplitLabel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject labelObject = new(name);
            labelObject.transform.SetParent(parent, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(12f, 2f);
            rect.offsetMax = new Vector2(-12f, -2f);

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.alignment = TextAnchor.MiddleRight;
            text.color = color;
            return text;
        }

        void ClearStaleHudChildren()
        {
            string[] staleNames =
            {
                "ModeToolbar",
                "StatusPanel",
                "HintsPanel",
                "WindPanel",
                "SplitsPanel",
                "VictoryBuffPanel",
                "PlacementPrompt",
                "PlacementNutrientPanel",
                "PlacementIntroOverlay",
                "SeedStockpilePanel",
            };

            for (int i = 0; i < staleNames.Length; i++)
            {
                Transform stale = transform.Find(staleNames[i]);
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
            GrowUiChrome.StyleRoundedPanel(image, new Color(0.05f, 0.05f, 0.05f, 0.82f));
            return panel;
        }

        Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject buttonObject = new(label + "Button");
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, buttonColor);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            layout.minWidth = 180f;
            layout.preferredHeight = 48f;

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

        void OnUndergroundClicked()
        {
            ClearSelectedUi();
            ClearUndergroundViewHint();
            cameraController?.SetViewMode(CameraViewMode.Underground);
        }

        void OnSurfaceClicked()
        {
            ClearSelectedUi();
            cameraController?.SetViewMode(CameraViewMode.Surface);
        }

        void RefreshButtons()
        {
            if (placementMode || cameraController == null || undergroundButton == null || surfaceButton == null)
            {
                return;
            }

            if (undergroundHintActive && Time.time >= undergroundHintUntil)
            {
                ClearUndergroundViewHint();
            }

            bool underground = cameraController.ViewMode == CameraViewMode.Underground;
            if (underground && undergroundHintActive)
            {
                ClearUndergroundViewHint();
            }

            bool pulseUndergroundHint = undergroundHintActive && !underground;
            SetButtonActive(undergroundButton, underground);
            SetButtonActive(surfaceButton, !underground);

            if (pulseUndergroundHint)
            {
                Image undergroundImage = undergroundButton.GetComponent<Image>();
                if (undergroundImage != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
                    undergroundImage.color = Color.Lerp(activeButtonColor, UndergroundHintPulseColor, pulse);
                }
            }
        }

        void SetButtonActive(Button button, bool active)
        {
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = active ? activeButtonColor : buttonColor;
            }
        }

        static string FormatNetRate(float netPerSecond)
        {
            if (Mathf.Abs(netPerSecond) < 0.05f)
            {
                return "~0/s";
            }

            return netPerSecond >= 0f ? $"+{netPerSecond:0.0}/s" : $"{netPerSecond:0.0}/s";
        }

        void RefreshHints()
        {
            if (placementMode || hintsText == null)
            {
                return;
            }

            int efficiency = 0;
            if (GrowthResourceManager.Instance != null)
            {
                efficiency = Mathf.RoundToInt(GrowthResourceManager.Instance.GetGrowthFactor() * 100f);
            }

            EnvironmentController environment = FindFirstObjectByType<EnvironmentController>();
            string weatherLine = environment != null && environment.IsRaining
                ? $"Light rain — moist soil (+water) for ~{Mathf.CeilToInt(environment.RainTimeRemaining)}s"
                : "Soil drying — water regen slowed; find underground nutrients";

            hintsText.text =
                "Grow — Subsoil\n" +
                "Left drag on root tip: set growth direction\n" +
                "Shift + click orb: new lateral root or shoot (1 GP; 30% twin opposite stems)\n" +
                "Hold Z + drag lateral tip: redirect growth (1 GP)\n" +
                "WASD: pan   Right/Middle drag: orbit   Scroll: zoom\n" +
                "V: underground view   Tab: toggle above-ground\n" +
                $"Growth efficiency: {efficiency}% (sun x water x nutrients)\n" +
                weatherLine;
        }

        void RefreshStatus()
        {
            if (statusText == null)
            {
                return;
            }

            if (placementMode)
            {
                return;
            }

            string mode = cameraController != null && cameraController.ViewMode == CameraViewMode.Underground
                ? "Underground"
                : "Surface";

            int efficiency = 0;
            if (GrowthResourceManager.Instance != null)
            {
                efficiency = Mathf.RoundToInt(GrowthResourceManager.Instance.GetGrowthFactor() * 100f);
            }

            EnvironmentController environment = FindFirstObjectByType<EnvironmentController>();
            DayNightCycle dayNight = FindFirstObjectByType<DayNightCycle>();
            string weather = GetWeatherLabel(environment);
            string timePhase = dayNight != null ? GetTimePhaseLabel(dayNight.TimeOfDay) : string.Empty;
            string timeLabel = string.IsNullOrEmpty(timePhase) ? string.Empty : $" | {timePhase}";

            string testNote = GrowthResourceManager.Instance != null && GrowthResourceManager.Instance.TestingFastGrowth
                ? " [TEST speed]"
                : string.Empty;

            string economy = string.Empty;
            if (GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager resources = GrowthResourceManager.Instance;
                economy =
                    $" | Sun {FormatNetRate(resources.SunlightNetRate)} Water {FormatNetRate(resources.WaterNetRate)}";
            }

            string splitHint = mode == "Underground"
                ? "Follow roots · WASD · Q/E depth · R recenter · Shift+fork"
                : "Shift+branch · Hold Z redirect · P pause";

            string shadeLabel = string.Empty;
            if (mode == "Surface" && CanopyShadeSystem.Instance != null)
            {
                int shadePercent = Mathf.RoundToInt(CanopyShadeSystem.Instance.AverageShade01 * 100f);
                if (shadePercent >= 6)
                {
                    shadeLabel = $" · Shade {shadePercent}%";
                }
            }

            string flowerLabel = string.Empty;
            if (mode == "Surface")
            {
                PlantFloweringSystem flowering = FindFirstObjectByType<PlantFloweringSystem>();
                if (flowering != null && !string.IsNullOrEmpty(flowering.StatusLabel))
                {
                    flowerLabel = $" · {flowering.StatusLabel}";
                }
            }

            string splitHintWithFlower = mode == "Surface" && flowerLabel.Contains("press F")
                ? "F release seeds · Shift+branch · Hold Z redirect · P pause"
                : splitHint;

            statusText.text =
                $"{mode} · Growth {efficiency}%{testNote}{shadeLabel}{flowerLabel} · {weather}{timeLabel}{economy} · {splitHintWithFlower}";
        }

        static string GetWeatherLabel(EnvironmentController environment)
        {
            if (environment == null)
            {
                return "Weather —";
            }

            return environment.Weather switch
            {
                WeatherState.Rain => "Rain",
                WeatherState.Cloudy => "Cloudy",
                _ => "Clear"
            };
        }

        static string GetTimePhaseLabel(float timeOfDay)
        {
            if (timeOfDay < 0.2f || timeOfDay >= 0.88f)
            {
                return "Night";
            }

            if (timeOfDay < 0.3f)
            {
                return "Dawn";
            }

            if (timeOfDay < 0.68f)
            {
                return "Day";
            }

            if (timeOfDay < 0.8f)
            {
                return "Dusk";
            }

            return "Night";
        }

        void BuildPlacementIntroOverlay()
        {
            placementIntroOverlay = new GameObject("PlacementIntroOverlay");
            placementIntroOverlay.transform.SetParent(transform, false);
            RectTransform overlayRect = placementIntroOverlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;

            Image backdrop = placementIntroOverlay.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.06f, 0.78f);
            backdrop.raycastTarget = true;

            GameObject card = CreatePanel("IntroCard", placementIntroOverlay.transform);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(580f, 300f);
            Image cardImage = card.GetComponent<Image>();
            cardImage.color = new Color(0.08f, 0.11f, 0.1f, 0.98f);
            cardImage.raycastTarget = false;

            GameObject titleObject = new("IntroTitle");
            titleObject.transform.SetParent(card.transform, false);
            RectTransform titleRect = titleObject.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -28f);
            titleRect.sizeDelta = new Vector2(520f, 44f);

            Text titleText = titleObject.AddComponent<Text>();
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 30;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(0.92f, 0.84f, 0.48f, 1f);
            titleText.text = "Plant Your Seed";
            titleText.raycastTarget = false;

            GameObject bodyObject = new("IntroBody");
            bodyObject.transform.SetParent(card.transform, false);
            RectTransform bodyRect = bodyObject.AddComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
            bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
            bodyRect.pivot = new Vector2(0.5f, 0.5f);
            bodyRect.anchoredPosition = new Vector2(0f, 18f);
            bodyRect.sizeDelta = new Vector2(500f, 96f);

            Text bodyText = bodyObject.AddComponent<Text>();
            bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyText.fontSize = 22;
            bodyText.alignment = TextAnchor.MiddleCenter;
            bodyText.color = new Color(0.88f, 0.92f, 0.86f, 1f);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.text = "Move your seed over the soil, then click to plant it.";
            bodyText.raycastTarget = false;

            GameObject buttonObject = new("OkButton");
            buttonObject.transform.SetParent(card.transform, false);
            RectTransform buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0f);
            buttonRect.anchorMax = new Vector2(0.5f, 0f);
            buttonRect.pivot = new Vector2(0.5f, 0f);
            buttonRect.anchoredPosition = new Vector2(0f, 28f);
            buttonRect.sizeDelta = new Vector2(200f, 52f);

            Image buttonImage = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(buttonImage, new Color(0.22f, 0.42f, 0.28f, 0.98f));

            Button okButton = buttonObject.AddComponent<Button>();
            okButton.targetGraphic = buttonImage;
            okButton.onClick.AddListener(DismissPlacementIntro);
            placementIntroOkButton = okButton;

            GameObject buttonLabelObject = new("Text");
            buttonLabelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform buttonLabelRect = buttonLabelObject.AddComponent<RectTransform>();
            buttonLabelRect.anchorMin = Vector2.zero;
            buttonLabelRect.anchorMax = Vector2.one;
            buttonLabelRect.offsetMin = Vector2.zero;
            buttonLabelRect.offsetMax = Vector2.zero;

            Text buttonLabel = buttonLabelObject.AddComponent<Text>();
            buttonLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            buttonLabel.fontSize = 22;
            buttonLabel.fontStyle = FontStyle.Bold;
            buttonLabel.alignment = TextAnchor.MiddleCenter;
            buttonLabel.color = Color.white;
            buttonLabel.text = "OK";
            buttonLabel.raycastTarget = false;

            placementIntroOverlay.SetActive(false);
        }

        void ShowPlacementIntroOverlay()
        {
            if (placementIntroOverlay == null)
            {
                return;
            }

            consumeIntroDismissClickRelease = false;
            placementIntroOverlay.SetActive(true);
            placementIntroOverlay.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();

            if (placementIntroOkButton != null)
            {
                placementIntroOkButton.interactable = true;
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        void DismissPlacementIntro()
        {
            if (placementIntroDismissed)
            {
                return;
            }

            placementIntroDismissed = true;
            placementIntroEverDismissed = true;
            consumeIntroDismissClickRelease = true;

            if (placementIntroOverlay != null)
            {
                placementIntroOverlay.SetActive(false);
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (placementNutrientPanel != null)
            {
                placementNutrientPanel.SetActive(placementMode);
            }

            RefreshPlacementNutrientBar();
        }

        void RefreshPlacementNutrientBar()
        {
            if (placementNutrientText == null)
            {
                return;
            }

            FlowerSpeciesDefinition species = SpeciesSession.Current;
            if (species == null)
            {
                placementNutrientText.text = string.Empty;
                return;
            }

            string beneficialA = NutrientTypeLabels.FormatColoredName(
                species.beneficialNutrientA,
                FlowerSpeciesArt.GetNutrientColor(species.beneficialNutrientA));
            string beneficialB = NutrientTypeLabels.FormatColoredName(
                species.beneficialNutrientB,
                FlowerSpeciesArt.GetNutrientColor(species.beneficialNutrientB));
            string stagnating = NutrientTypeLabels.FormatColoredName(
                species.stagnatingNutrient,
                FlowerSpeciesArt.GetNutrientColor(species.stagnatingNutrient));

            placementNutrientText.text =
                $"Needs {beneficialA} + {beneficialB}   ·   Stagnates with {stagnating}";
        }
    }
}
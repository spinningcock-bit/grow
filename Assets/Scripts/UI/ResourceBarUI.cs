using Grow.Core;
using Grow.Plant;
using Grow.Roots;
using Grow.World;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Top-left resource HUD for the focused plant (#N), with low warnings and an All Plants toggle.
    /// </summary>
    public class ResourceBarUI : MonoBehaviour
    {
        const float BarWidth = 300f;
        const float BarHeight = 26f;
        const float BarRowStep = 40f;
        const float LeftMargin = 18f;
        const float TopMargin = 52f;
        const int LabelFontSize = 16;
        static readonly Color LabelColor = new(0.06f, 0.06f, 0.06f, 0.96f);
        static readonly Color WarnYellow = new(0.95f, 0.78f, 0.18f, 1f);
        static readonly Color WarnRed = new(0.95f, 0.28f, 0.22f, 1f);

        [SerializeField] Image sunlightFill;
        [SerializeField] Image waterFill;
        [SerializeField] Image nutrientsFill;

        Text sunlightLabel;
        Text waterLabel;
        Text nutrientsLabel;
        Text plantHeaderLabel;
        Text warningLabel;
        Text allPlantsBody;
        GameObject allPlantsPanel;
        Button allPlantsToggle;
        Text allPlantsToggleLabel;
        bool showAllPlants;

        static Sprite barSprite;

        public void Initialize()
        {
            if (TryGetComponent(out Canvas canvas))
            {
                GrowGameplayCanvas.FixCanvasTransform(canvas);
            }
            else if (transform.parent != null && transform.parent.TryGetComponent(out Canvas parentCanvas))
            {
                GrowGameplayCanvas.FixCanvasTransform(parentCanvas);
            }

            EnsureBarSprite();
            LayoutResourceBars();
            EnsureLabels();
            EnsurePlantHeader();
            EnsureWarningLabel();
            EnsureAllPlantsUi();
            ConfigureFill(sunlightFill);
            ConfigureFill(waterFill);
            ConfigureFill(nutrientsFill);

            if (GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager.Instance.ResourcesChanged += Refresh;
                Refresh();
            }

            SpeciesSession.SpeciesChanged += OnSpeciesChanged;
            if (PlayerPlantRegistry.Instance != null)
            {
                PlayerPlantRegistry.Instance.ActivePlantChanged += OnActivePlantChanged;
            }
        }

        void OnDestroy()
        {
            if (GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager.Instance.ResourcesChanged -= Refresh;
            }

            SpeciesSession.SpeciesChanged -= OnSpeciesChanged;
            if (PlayerPlantRegistry.Instance != null)
            {
                PlayerPlantRegistry.Instance.ActivePlantChanged -= OnActivePlantChanged;
            }
        }

        void OnSpeciesChanged(FlowerSpeciesDefinition species) => Refresh();

        void OnActivePlantChanged(PlantCore plant) => Refresh();

        void Update()
        {
            // Warnings / all-plants list need a light tick when resources are quiet.
            if (showAllPlants || warningLabel != null)
            {
                RefreshWarningsAndAllList();
            }
        }

        void LayoutResourceBars()
        {
            LayoutBar(sunlightFill, 0);
            LayoutBar(waterFill, 1);
            LayoutBar(nutrientsFill, 2);
        }

        static void LayoutBar(Image fillImage, int row)
        {
            if (fillImage == null || fillImage.transform.parent is not RectTransform background)
            {
                return;
            }

            background.anchorMin = new Vector2(0f, 1f);
            background.anchorMax = new Vector2(0f, 1f);
            background.pivot = new Vector2(0f, 1f);
            background.anchoredPosition = new Vector2(LeftMargin, -TopMargin - row * BarRowStep);
            background.sizeDelta = new Vector2(BarWidth, BarHeight);
        }

        static void EnsureBarSprite()
        {
            if (barSprite != null)
            {
                return;
            }

            Texture2D texture = Texture2D.whiteTexture;
            barSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0f, 0.5f), 4f);
        }

        void EnsureLabels()
        {
            sunlightLabel = EnsureLabel(sunlightFill, "Sunlight", LabelColor);
            waterLabel = EnsureLabel(waterFill, "Water", LabelColor);
            nutrientsLabel = EnsureLabel(nutrientsFill, "Nutrients", LabelColor);
        }

        void EnsurePlantHeader()
        {
            if (plantHeaderLabel != null)
            {
                return;
            }

            Transform host = transform;
            GameObject go = new("PlantHeader");
            go.transform.SetParent(host, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(LeftMargin, -12f);
            rect.sizeDelta = new Vector2(360f, 32f);

            plantHeaderLabel = go.AddComponent<Text>();
            plantHeaderLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            plantHeaderLabel.fontSize = 20;
            plantHeaderLabel.fontStyle = FontStyle.Bold;
            plantHeaderLabel.alignment = TextAnchor.MiddleLeft;
            plantHeaderLabel.color = new Color(0.12f, 0.18f, 0.12f, 0.95f);
            plantHeaderLabel.raycastTarget = false;
            plantHeaderLabel.text = "Plant #1";
        }

        void EnsureWarningLabel()
        {
            if (warningLabel != null)
            {
                return;
            }

            GameObject go = new("ResourceWarnings");
            go.transform.SetParent(transform, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(LeftMargin, -TopMargin - 3 * BarRowStep - 6f);
            rect.sizeDelta = new Vector2(420f, 72f);

            warningLabel = go.AddComponent<Text>();
            warningLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            warningLabel.fontSize = 15;
            warningLabel.fontStyle = FontStyle.Bold;
            warningLabel.alignment = TextAnchor.UpperLeft;
            warningLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            warningLabel.verticalOverflow = VerticalWrapMode.Overflow;
            warningLabel.color = WarnYellow;
            warningLabel.raycastTarget = false;
            warningLabel.text = string.Empty;
        }

        void EnsureAllPlantsUi()
        {
            if (allPlantsToggle != null)
            {
                return;
            }

            GameObject btnGo = new("AllPlantsToggle");
            btnGo.transform.SetParent(transform, false);
            RectTransform btnRect = btnGo.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0f, 1f);
            btnRect.anchorMax = new Vector2(0f, 1f);
            btnRect.pivot = new Vector2(0f, 1f);
            btnRect.anchoredPosition = new Vector2(LeftMargin + BarWidth + 12f, -12f);
            btnRect.sizeDelta = new Vector2(120f, 34f);

            Image btnBg = btnGo.AddComponent<Image>();
            btnBg.color = new Color(0.12f, 0.22f, 0.16f, 0.88f);
            allPlantsToggle = btnGo.AddComponent<Button>();
            allPlantsToggle.targetGraphic = btnBg;
            allPlantsToggle.onClick.AddListener(ToggleAllPlants);

            GameObject labelGo = new("Label");
            labelGo.transform.SetParent(btnGo.transform, false);
            RectTransform labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            allPlantsToggleLabel = labelGo.AddComponent<Text>();
            allPlantsToggleLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            allPlantsToggleLabel.fontSize = 14;
            allPlantsToggleLabel.fontStyle = FontStyle.Bold;
            allPlantsToggleLabel.alignment = TextAnchor.MiddleCenter;
            allPlantsToggleLabel.color = new Color(0.9f, 0.96f, 0.88f, 1f);
            allPlantsToggleLabel.text = "All plants";
            allPlantsToggleLabel.raycastTarget = false;

            allPlantsPanel = new GameObject("AllPlantsPanel");
            allPlantsPanel.transform.SetParent(transform, false);
            RectTransform panelRect = allPlantsPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(LeftMargin, -TopMargin - 3 * BarRowStep - 88f);
            panelRect.sizeDelta = new Vector2(360f, 220f);
            Image panelBg = allPlantsPanel.AddComponent<Image>();
            panelBg.color = new Color(0.06f, 0.1f, 0.08f, 0.82f);

            GameObject bodyGo = new("Body");
            bodyGo.transform.SetParent(allPlantsPanel.transform, false);
            RectTransform bodyRect = bodyGo.AddComponent<RectTransform>();
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(10f, 8f);
            bodyRect.offsetMax = new Vector2(-10f, -8f);
            allPlantsBody = bodyGo.AddComponent<Text>();
            allPlantsBody.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            allPlantsBody.fontSize = 14;
            allPlantsBody.alignment = TextAnchor.UpperLeft;
            allPlantsBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            allPlantsBody.verticalOverflow = VerticalWrapMode.Overflow;
            allPlantsBody.color = new Color(0.9f, 0.94f, 0.88f, 1f);
            allPlantsBody.raycastTarget = false;

            allPlantsPanel.SetActive(false);
        }

        void ToggleAllPlants()
        {
            showAllPlants = !showAllPlants;
            if (allPlantsPanel != null)
            {
                allPlantsPanel.SetActive(showAllPlants);
            }

            if (allPlantsToggleLabel != null)
            {
                allPlantsToggleLabel.text = showAllPlants ? "One plant" : "All plants";
            }

            RefreshWarningsAndAllList();
        }

        static void ConfigureFill(Image fillImage)
        {
            if (fillImage == null)
            {
                return;
            }

            fillImage.sprite = barSprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.preserveAspect = false;
            fillImage.raycastTarget = false;
        }

        static Text EnsureLabel(Image fillImage, string title, Color color)
        {
            if (fillImage == null)
            {
                return null;
            }

            Transform background = fillImage.transform.parent;
            if (background == null)
            {
                return null;
            }

            Transform existing = background.Find(title + "Label");
            if (existing != null && existing.TryGetComponent(out Text cached))
            {
                PositionLabel(cached.rectTransform);
                cached.fontSize = LabelFontSize;
                cached.color = color;
                return cached;
            }

            GameObject labelObject = new(title + "Label");
            labelObject.transform.SetParent(background, false);
            RectTransform rect = labelObject.AddComponent<RectTransform>();
            PositionLabel(rect);

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = LabelFontSize;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.raycastTarget = false;
            text.text = title;
            return text;
        }

        static void PositionLabel(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 3f);
            rect.offsetMax = new Vector2(-8f, -3f);
        }

        void Refresh()
        {
            GrowthResourceManager manager = GrowthResourceManager.Instance;
            if (manager == null)
            {
                return;
            }

            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            PlantCore plant = registry != null ? registry.ActivePlant : PlantCore.Player;
            int number = registry != null ? registry.GetPlantNumber(plant) : 1;
            if (number <= 0)
            {
                number = 1;
            }

            if (plantHeaderLabel != null)
            {
                int total = registry != null ? Mathf.Max(1, registry.PlantCount) : 1;
                plantHeaderLabel.text = total > 1
                    ? $"Plant #{number}  ·  {total} in garden"
                    : $"Plant #{number}";
            }

            // Per-plant sunlight: garden pool × local light (shade). Water/nutrients are shared.
            float localShade = 0f;
            if (CanopyShadeSystem.Instance != null && plant != null)
            {
                localShade = CanopyShadeSystem.Instance.GetShadeForPlant(plant);
            }
            else
            {
                localShade = manager.CanopyShade01;
            }

            float sunDisplay = manager.Sunlight * (1f - localShade * 0.55f);
            sunDisplay = Mathf.Max(sunDisplay, manager.GetSunlightFloor01() * manager.MaxSunlight * (1f - localShade * 0.4f));

            SetBar(sunlightFill, sunlightLabel, "Sunlight", sunDisplay, manager.MaxSunlight,
                manager.SunlightIncomeRate, manager.SunlightDrainPerSecond);
            SetBar(waterFill, waterLabel, "Water", manager.Water, manager.MaxWater,
                manager.WaterIncomeRate, manager.WaterDrainPerSecond);
            string nutrientTitle = BuildNutrientTitle(manager);
            SetBar(nutrientsFill, nutrientsLabel, nutrientTitle, manager.Nutrients, manager.MaxNutrients,
                manager.NutrientIncomeRate, manager.NutrientDrainPerSecond);

            RefreshWarningsAndAllList();
        }

        void RefreshWarningsAndAllList()
        {
            GrowthResourceManager manager = GrowthResourceManager.Instance;
            if (manager == null)
            {
                return;
            }

            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            PlantCore plant = registry != null ? registry.ActivePlant : PlantCore.Player;

            float sun01 = manager.Sunlight01;
            float water01 = manager.Water01;
            float nut01 = manager.Nutrients01;
            if (CanopyShadeSystem.Instance != null && plant != null)
            {
                float shade = CanopyShadeSystem.Instance.GetShadeForPlant(plant);
                sun01 *= 1f - shade * 0.55f;
            }

            if (warningLabel != null)
            {
                warningLabel.text = BuildWarnings(sun01, water01, nut01, out Color warnColor);
                warningLabel.color = warnColor;
            }

            if (showAllPlants && allPlantsBody != null && registry != null)
            {
                System.Text.StringBuilder sb = new();
                sb.AppendLine("All plants");
                for (int i = 0; i < registry.Plants.Count; i++)
                {
                    PlantCore p = registry.Plants[i];
                    if (p == null)
                    {
                        continue;
                    }

                    int n = i + 1;
                    float shade = CanopyShadeSystem.Instance != null
                        ? CanopyShadeSystem.Instance.GetShadeForPlant(p)
                        : 0f;
                    float localSun = manager.Sunlight01 * (1f - shade * 0.55f);
                    string mark = p == plant ? " ▶" : string.Empty;
                    string flag = localSun < 0.3f || water01 < 0.3f || nut01 < 0.3f
                        ? " ⚠"
                        : localSun < 0.5f || water01 < 0.5f || nut01 < 0.5f
                            ? " ·"
                            : string.Empty;
                    int tips = p.RootNetwork != null ? p.RootNetwork.ActiveBranchCount : 0;
                    sb.AppendLine($"#{n}{mark}  sun {Mathf.RoundToInt(localSun * 100f)}%  tips {tips}{flag}");
                }

                allPlantsBody.text = sb.ToString();
            }
        }

        static string BuildWarnings(float sun01, float water01, float nut01, out Color color)
        {
            color = WarnYellow;
            System.Text.StringBuilder sb = new();
            bool red = false;

            AppendWarn(sb, "Sunlight", sun01, ref red);
            AppendWarn(sb, "Water", water01, ref red);
            AppendWarn(sb, "Nutrients", nut01, ref red);

            if (red)
            {
                color = WarnRed;
            }
            else if (sb.Length == 0)
            {
                color = new Color(0.2f, 0.45f, 0.25f, 0.85f);
            }

            return sb.ToString();
        }

        static void AppendWarn(System.Text.StringBuilder sb, string name, float pct01, ref bool anyRed)
        {
            if (pct01 < 0.3f)
            {
                anyRed = true;
                if (sb.Length > 0)
                {
                    sb.Append('\n');
                }

                sb.Append($"⚠ {name} critical ({Mathf.RoundToInt(pct01 * 100f)}%)");
            }
            else if (pct01 < 0.5f)
            {
                if (sb.Length > 0)
                {
                    sb.Append('\n');
                }

                sb.Append($"● {name} low ({Mathf.RoundToInt(pct01 * 100f)}%)");
            }
        }

        static string BuildNutrientTitle(GrowthResourceManager manager)
        {
            string title = "Nutrients";
            FlowerSpeciesDefinition species = manager.ActiveSpecies;
            if (species != null)
            {
                title += $" · {NutrientTypeLabels.FormatPairSymbols(species.beneficialNutrientA, species.beneficialNutrientB)}";
            }

            if (manager.IsNutrientMismatchActive)
            {
                title += $" (stagnated {Mathf.CeilToInt(manager.NutrientMismatchSecondsRemaining)}s)";
            }

            return title;
        }

        static void SetBar(Image fill, Text label, string title, float current, float max, float incomeRate, float drainRate)
        {
            float pct = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (fill != null)
            {
                fill.fillAmount = pct;
            }

            if (label != null)
            {
                string rateText = FormatRate(incomeRate, drainRate);
                label.text = $"{title} {Mathf.RoundToInt(pct * 100f)}% {rateText}";
            }
        }

        static string FormatRate(float income, float drain)
        {
            if (income <= 0.01f && drain <= 0.01f)
            {
                return string.Empty;
            }

            if (drain <= 0.01f)
            {
                return $"(+{income:0.0}/s)";
            }

            if (income <= 0.01f)
            {
                return $"(-{drain:0.0}/s)";
            }

            return $"(+{income:0.0} -{drain:0.0}/s)";
        }
    }
}

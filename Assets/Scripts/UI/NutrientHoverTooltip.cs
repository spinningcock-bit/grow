using Grow.Input;
using Grow.Plant;
using Grow.World;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    public class NutrientHoverTooltip : MonoBehaviour
    {
        const float HoverSeconds = 5f;
        const float ScreenPickRadius = 42f;

        Canvas tooltipCanvas;
        RectTransform tooltipRoot;
        Text tooltipText;
        NutrientNode hoveredNode;
        float hoverTimer;

        void Awake()
        {
            BuildTooltipUi();
            HideTooltip();
        }

        void Update()
        {
            NutrientNode candidate = FindHoveredNode();
            if (candidate != hoveredNode)
            {
                hoveredNode = candidate;
                hoverTimer = 0f;
                HideTooltip();
            }

            if (hoveredNode == null)
            {
                return;
            }

            hoverTimer += Time.unscaledDeltaTime;
            if (hoverTimer < HoverSeconds)
            {
                return;
            }

            ShowTooltip(hoveredNode);
        }

        NutrientNode FindHoveredNode()
        {
            GrowInputReader input = GrowInputReader.Instance;
            Camera camera = Camera.main;
            if (input == null || camera == null)
            {
                return null;
            }

            Vector2 pointer = input.PointerPosition;
            NutrientNode[] nodes = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
            NutrientNode best = null;
            float bestDistance = ScreenPickRadius;

            for (int i = 0; i < nodes.Length; i++)
            {
                NutrientNode node = nodes[i];
                if (node == null
                    || (node.State != NutrientNode.VisibilityState.Hint
                        && node.State != NutrientNode.VisibilityState.Revealed))
                {
                    continue;
                }

                Vector3 screen = camera.WorldToScreenPoint(node.transform.position);
                if (screen.z <= 0f)
                {
                    continue;
                }

                float distance = Vector2.Distance(pointer, new Vector2(screen.x, screen.y));
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = node;
                }
            }

            return best;
        }

        void ShowTooltip(NutrientNode node)
        {
            if (tooltipRoot == null || tooltipText == null)
            {
                return;
            }

            NutrientType type = node.NutrientType;
            tooltipText.text =
                $"{NutrientTypeLabels.GetDisplayName(type)} ({NutrientTypeLabels.GetSymbol(type)})\n" +
                NutrientTypeLabels.GetShortHint(type);
            tooltipText.color = FlowerSpeciesArt.GetNutrientColor(type);

            Vector2 pointer = GrowInputReader.Instance != null
                ? GrowInputReader.Instance.PointerPosition
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            tooltipRoot.SetAsLastSibling();
            tooltipRoot.gameObject.SetActive(true);
            tooltipRoot.position = pointer + new Vector2(18f, 18f);
        }

        void HideTooltip()
        {
            if (tooltipRoot != null)
            {
                tooltipRoot.gameObject.SetActive(false);
            }
        }

        void BuildTooltipUi()
        {
            GameObject canvasObject = new("NutrientTooltipCanvas");
            canvasObject.transform.SetParent(transform, false);
            tooltipCanvas = canvasObject.AddComponent<Canvas>();
            tooltipCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            tooltipCanvas.sortingOrder = 850;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject panel = new("NutrientTooltip");
            panel.transform.SetParent(canvasObject.transform, false);
            tooltipRoot = panel.AddComponent<RectTransform>();
            tooltipRoot.pivot = new Vector2(0f, 1f);
            tooltipRoot.sizeDelta = new Vector2(240f, 56f);

            Image background = panel.AddComponent<Image>();
            background.color = new Color(0.05f, 0.08f, 0.1f, 0.92f);
            background.raycastTarget = false;

            GameObject textObject = new("Text");
            textObject.transform.SetParent(panel.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10f, 6f);
            textRect.offsetMax = new Vector2(-10f, -6f);

            tooltipText = textObject.AddComponent<Text>();
            tooltipText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tooltipText.fontSize = 15;
            tooltipText.fontStyle = FontStyle.Bold;
            tooltipText.alignment = TextAnchor.MiddleLeft;
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipText.verticalOverflow = VerticalWrapMode.Overflow;
            tooltipText.raycastTarget = false;
        }
    }
}
using System;
using System.Collections.Generic;
using Grow.Plant;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    public static class FlowerSpeciesPickerPanel
    {
        public static void Show(Transform canvasParent, Action<FlowerSpeciesDefinition> onSelected, Action onCancel = null)
        {
            if (canvasParent == null)
            {
                return;
            }

            GameObject root = CreateOverlayRoot(canvasParent, "FlowerSpeciesPicker");
            GameObject card = CreateCard(root.transform, new Vector2(780f, 720f));

            CreateHeader(card.transform, "Choose Your Flower", "Browse blooms, then tap the plant to pick it.");

            IReadOnlyList<FlowerSpeciesDefinition> species = FlowerSpeciesRegistry.Species;
            if (species == null || species.Count == 0)
            {
                CreateFooterButton(card.transform, "Back", () =>
                {
                    DestroyPanelImmediate(root);
                    onCancel?.Invoke();
                });
                return;
            }

            int index = 0;

            // Large portrait
            GameObject portrait = new("Portrait");
            portrait.transform.SetParent(card.transform, false);
            RectTransform portraitRect = portrait.AddComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0.5f, 0.5f);
            portraitRect.anchorMax = new Vector2(0.5f, 0.5f);
            portraitRect.pivot = new Vector2(0.5f, 0.5f);
            portraitRect.anchoredPosition = new Vector2(0f, 36f);
            portraitRect.sizeDelta = new Vector2(420f, 480f);

            Image portraitBg = portrait.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(portraitBg, new Color(0.07f, 0.1f, 0.09f, 0.95f));

            Button pickButton = portrait.AddComponent<Button>();
            pickButton.targetGraphic = portraitBg;
            pickButton.onClick.AddListener(() =>
            {
                FlowerSpeciesDefinition chosen = species[Mathf.Clamp(index, 0, species.Count - 1)];
                DestroyPanelImmediate(root);
                onSelected?.Invoke(chosen);
            });

            GameObject artObject = new("Art");
            artObject.transform.SetParent(portrait.transform, false);
            RectTransform artRect = artObject.AddComponent<RectTransform>();
            artRect.anchorMin = Vector2.zero;
            artRect.anchorMax = Vector2.one;
            artRect.offsetMin = new Vector2(18f, 56f);
            artRect.offsetMax = new Vector2(-18f, -18f);
            Image artImage = artObject.AddComponent<Image>();
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;

            GameObject nameObject = new("Name");
            nameObject.transform.SetParent(portrait.transform, false);
            RectTransform nameRect = nameObject.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 0f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 10f);
            nameRect.sizeDelta = new Vector2(0f, 40f);
            Text nameText = nameObject.AddComponent<Text>();
            nameText.font = GrowUiChrome.MenuFont();
            nameText.fontSize = 26;
            nameText.fontStyle = FontStyle.Bold;
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = new Color(0.92f, 0.96f, 0.88f, 1f);
            nameText.raycastTarget = false;

            GameObject hintObject = new("NutrientHint");
            hintObject.transform.SetParent(card.transform, false);
            RectTransform hintRect = hintObject.AddComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0.5f, 0.5f);
            hintRect.anchorMax = new Vector2(0.5f, 0.5f);
            hintRect.pivot = new Vector2(0.5f, 0.5f);
            hintRect.anchoredPosition = new Vector2(0f, -230f);
            hintRect.sizeDelta = new Vector2(640f, 36f);
            Text nutrientHint = hintObject.AddComponent<Text>();
            nutrientHint.font = GrowUiChrome.MenuFont();
            nutrientHint.fontSize = 15;
            nutrientHint.alignment = TextAnchor.MiddleCenter;
            nutrientHint.color = new Color(0.72f, 0.78f, 0.7f, 1f);
            nutrientHint.raycastTarget = false;

            // Arrow row
            GameObject arrowRow = new("ArrowRow");
            arrowRow.transform.SetParent(card.transform, false);
            RectTransform arrowRowRect = arrowRow.AddComponent<RectTransform>();
            arrowRowRect.anchorMin = new Vector2(0.5f, 0f);
            arrowRowRect.anchorMax = new Vector2(0.5f, 0f);
            arrowRowRect.pivot = new Vector2(0.5f, 0f);
            arrowRowRect.anchoredPosition = new Vector2(0f, 64f);
            arrowRowRect.sizeDelta = new Vector2(420f, 56f);

            Button leftArrow = CreateArrowButton(arrowRow.transform, "LeftArrow", "◀", new Vector2(-120f, 0f));
            Button rightArrow = CreateArrowButton(arrowRow.transform, "RightArrow", "▶", new Vector2(120f, 0f));

            void Refresh()
            {
                index = Mathf.Clamp(index, 0, species.Count - 1);
                FlowerSpeciesDefinition entry = species[index];
                artImage.sprite = FlowerSpeciesArt.GetPreviewSprite(entry);
                nameText.text = entry.displayName;
                nutrientHint.text =
                    $"Uses {NutrientTypeLabels.FormatPairSymbols(entry.beneficialNutrientA, entry.beneficialNutrientB)} · avoids {NutrientTypeLabels.GetSymbol(entry.stagnatingNutrient)}";

                // First plant: only right arrow. Last: only left. Middle: both.
                leftArrow.gameObject.SetActive(index > 0);
                rightArrow.gameObject.SetActive(index < species.Count - 1);
            }

            leftArrow.onClick.AddListener(() =>
            {
                if (index <= 0)
                {
                    return;
                }

                index--;
                Refresh();
            });

            rightArrow.onClick.AddListener(() =>
            {
                if (index >= species.Count - 1)
                {
                    return;
                }

                index++;
                Refresh();
            });

            CreateFooterButton(card.transform, "Back", () =>
            {
                DestroyPanelImmediate(root);
                onCancel?.Invoke();
            });

            Refresh();
        }

        static Button CreateArrowButton(Transform parent, string name, string label, Vector2 pos)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(72f, 56f);

            Image image = go.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, new Color(0.16f, 0.28f, 0.22f, 0.95f));

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;

            GameObject textObject = new("Text");
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text text = textObject.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.9f, 0.98f, 0.85f, 1f);
            text.text = label;
            text.raycastTarget = false;

            return button;
        }

        static GameObject CreateOverlayRoot(Transform canvasParent, string name)
        {
            Canvas canvas = canvasParent.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = canvasParent.GetComponentInParent<Canvas>();
            }

            Transform host = canvas != null ? canvas.transform : canvasParent;
            GameObject root = new(name);
            root.transform.SetParent(host, false);
            root.transform.SetAsLastSibling();

            RectTransform rootRect = root.AddComponent<RectTransform>();
            StretchRect(rootRect, Vector2.zero, Vector2.zero);

            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;

            Image backdrop = root.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.06f, 1f);
            backdrop.raycastTarget = true;
            return root;
        }

        static GameObject CreateCard(Transform parent, Vector2 size)
        {
            GameObject card = new("Card");
            card.transform.SetParent(parent, false);
            RectTransform cardRect = card.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = size;

            Image cardImage = card.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(cardImage, new Color(0.08f, 0.11f, 0.1f, 1f));
            cardImage.raycastTarget = true;
            return card;
        }

        static void CreateHeader(Transform parent, string title, string subtitle)
        {
            GameObject header = new("Header");
            header.transform.SetParent(parent, false);
            header.transform.SetAsLastSibling();
            RectTransform headerRect = header.AddComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 88f);
            headerRect.offsetMin = new Vector2(24f, headerRect.offsetMin.y);
            headerRect.offsetMax = new Vector2(-24f, headerRect.offsetMax.y);

            Image headerBg = header.AddComponent<Image>();
            headerBg.color = new Color(0.08f, 0.11f, 0.1f, 0.01f);
            headerBg.raycastTarget = false;

            VerticalLayoutGroup layout = header.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(8, 8, 14, 4);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            CreateHeaderLabel(header.transform, title, 32, FontStyle.Bold, new Color(0.92f, 0.84f, 0.48f, 1f));
            CreateHeaderLabel(header.transform, subtitle, 16, FontStyle.Normal, new Color(0.78f, 0.84f, 0.76f, 1f));
        }

        static void CreateHeaderLabel(Transform parent, string value, int fontSize, FontStyle style, Color color)
        {
            GameObject labelObject = new("Label");
            labelObject.transform.SetParent(parent, false);
            labelObject.AddComponent<LayoutElement>().preferredHeight = fontSize + 10f;

            Text text = labelObject.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
        }

        static void CreateFooterButton(Transform parent, string label, Action onClick)
        {
            GameObject buttonObject = new(label.Replace(" ", string.Empty) + "Button");
            buttonObject.transform.SetParent(parent, false);
            buttonObject.transform.SetAsLastSibling();
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 12f);
            rect.sizeDelta = new Vector2(200f, 44f);

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, new Color(0.22f, 0.24f, 0.28f, 0.95f));

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());

            GameObject textObject = new("Text");
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            StretchRect(textRect, Vector2.zero, Vector2.zero);

            Text text = textObject.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = 18;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            text.raycastTarget = false;
        }

        static void StretchRect(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        static void DestroyPanelImmediate(GameObject root)
        {
            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

    }
}

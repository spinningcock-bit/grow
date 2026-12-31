using System;
using Grow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Shared save-name and load-game overlays for title and pause menus.
    /// </summary>
    public static class GrowSaveMenuPanels
    {
        public static void ShowSaveNamePanel(
            Transform canvasParent,
            Action<string> onConfirm,
            Action onCancel,
            string defaultName = null)
        {
            if (canvasParent == null)
            {
                return;
            }

            GameObject root = CreateOverlayRoot(canvasParent, "SaveNamePanel");
            GameObject card = CreateCard(root.transform, new Vector2(560f, 340f));

            CreateHeader(
                card.transform,
                "Name Your Save",
                "Type your name or garden name so everyone knows which save is theirs.");

            InputField input = CreateInputField(card.transform);
            RectTransform inputRect = input.GetComponent<RectTransform>();
            StretchRect(inputRect, new Vector2(48f, 128f), new Vector2(-48f, -128f));
            // Prefer empty / fresh suggestion so the previous player's name isn't forced.
            input.text = defaultName ?? string.Empty;
            if (string.IsNullOrWhiteSpace(input.text))
            {
                input.text = GrowSaveSystem.SuggestFreshSaveName();
            }

            // Focus so people can type immediately (works while pause freezes timeScale).
            input.Select();
            input.ActivateInputField();

            CreateFooterButton(card.transform, "Save & Exit", 0.18f, () =>
            {
                string value = input != null ? input.text : string.Empty;
                DestroyPanel(root);
                onConfirm?.Invoke(value);
            });

            CreateFooterButton(card.transform, "Cancel", 0.82f, () =>
            {
                DestroyPanel(root);
                onCancel?.Invoke();
            });
        }

        public static void ShowLoadPanel(
            Transform canvasParent,
            Action<GrowSaveSlotEntry> onLoad,
            Action onCancel,
            bool allowDelete = true)
        {
            if (canvasParent == null)
            {
                return;
            }

            GameObject root = CreateOverlayRoot(canvasParent, "LoadGamePanel");
            GameObject card = CreateCard(root.transform, new Vector2(680f, 560f));

            CreateHeader(card.transform, "Load Game", "Pick a named save — each person can keep their own garden.");

            var slots = GrowSaveSystem.GetOrderedSlots();
            if (slots.Count == 0)
            {
                CreateBodyMessage(card.transform, "No saved games yet.\nPlay, then use Save & Exit from the pause menu.");
                CreateFooterButton(card.transform, "Back", 0.5f, () =>
                {
                    DestroyPanel(root);
                    onCancel?.Invoke();
                });
                return;
            }

            GameObject scrollObject = new("SaveScroll");
            scrollObject.transform.SetParent(card.transform, false);
            RectTransform scrollRect = scrollObject.AddComponent<RectTransform>();
            StretchRect(scrollRect, new Vector2(32f, 96f), new Vector2(-32f, -96f));

            Image scrollBackground = scrollObject.AddComponent<Image>();
            scrollBackground.color = new Color(0.04f, 0.06f, 0.08f, 0.72f);

            ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            GameObject viewport = new("Viewport");
            viewport.transform.SetParent(scrollObject.transform, false);
            RectTransform viewportRect = viewport.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(8f, 8f);
            viewportRect.offsetMax = new Vector2(-8f, -8f);
            Image viewportImage = viewport.AddComponent<Image>();
            viewportImage.color = Color.clear;
            viewport.AddComponent<Mask>().showMaskGraphic = false;

            GameObject content = new("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;

            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportRect;
            scroll.content = contentRect;

            for (int i = 0; i < slots.Count; i++)
            {
                GrowSaveSlotEntry slot = slots[i];
                CreateSaveRow(content.transform, slot, allowDelete, () =>
                {
                    DestroyPanel(root);
                    onLoad?.Invoke(slot);
                }, () =>
                {
                    GrowSaveSystem.DeleteSlot(slot.id);
                    DestroyPanel(root);
                    ShowLoadPanel(canvasParent, onLoad, onCancel, allowDelete);
                });
            }

            CreateFooterButton(card.transform, "Back", 0.5f, () =>
            {
                DestroyPanel(root);
                onCancel?.Invoke();
            });
        }

        static void CreateSaveRow(
            Transform parent,
            GrowSaveSlotEntry slot,
            bool allowDelete,
            Action onLoad,
            Action onDelete)
        {
            GameObject row = new($"SaveRow_{slot.id}");
            row.transform.SetParent(parent, false);

            LayoutElement rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 72f;
            rowLayout.preferredHeight = 72f;

            Image rowBackground = row.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(rowBackground, new Color(0.1f, 0.14f, 0.12f, 0.92f));

            HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
            rowGroup.padding = new RectOffset(14, 10, 10, 10);
            rowGroup.spacing = 10f;
            rowGroup.childAlignment = TextAnchor.MiddleLeft;
            rowGroup.childControlWidth = true;
            rowGroup.childControlHeight = true;
            rowGroup.childForceExpandWidth = false;
            rowGroup.childForceExpandHeight = true;

            GameObject textColumn = new("TextColumn");
            textColumn.transform.SetParent(row.transform, false);
            LayoutElement textLayout = textColumn.AddComponent<LayoutElement>();
            textLayout.flexibleWidth = 1f;
            textLayout.minWidth = 220f;

            VerticalLayoutGroup textGroup = textColumn.AddComponent<VerticalLayoutGroup>();
            textGroup.spacing = 2f;
            textGroup.childAlignment = TextAnchor.MiddleLeft;
            textGroup.childControlWidth = true;
            textGroup.childControlHeight = true;
            textGroup.childForceExpandWidth = true;
            textGroup.childForceExpandHeight = false;

            string title = string.IsNullOrWhiteSpace(slot.displayName) ? "Untitled Save" : slot.displayName.Trim();
            Text nameText = CreateRowLabel(textColumn.transform, title, 22, FontStyle.Bold,
                new Color(0.92f, 0.96f, 0.88f, 1f), TextAnchor.MiddleLeft);
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap;

            Text dateText = CreateRowLabel(
                textColumn.transform,
                $"Saved {GrowSaveSystem.FormatSavedAt(slot.savedAtUtc)}",
                15,
                FontStyle.Normal,
                new Color(0.68f, 0.74f, 0.66f, 1f),
                TextAnchor.MiddleLeft);

            CreateRowActionButton(row.transform, "Load", 84f, new Color(0.16f, 0.34f, 0.52f, 0.95f), onLoad);

            if (allowDelete)
            {
                CreateRowActionButton(row.transform, "Del", 64f, new Color(0.42f, 0.18f, 0.16f, 0.95f), onDelete);
            }
        }

        static Text CreateRowLabel(
            Transform parent,
            string value,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            GameObject labelObject = new("Label");
            labelObject.transform.SetParent(parent, false);
            labelObject.AddComponent<LayoutElement>().preferredHeight = fontSize + 8f;

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        static void CreateRowActionButton(
            Transform parent,
            string label,
            float width,
            Color color,
            Action onClick)
        {
            GameObject buttonObject = new(label + "Button");
            buttonObject.transform.SetParent(parent, false);

            LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.minHeight = 40f;
            layout.preferredHeight = 40f;

            Image image = buttonObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, color);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());

            GameObject textObject = new("Text");
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            StretchRect(textRect, Vector2.zero, Vector2.zero);

            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 15;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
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
            rootRect.localScale = Vector3.one;

            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;

            Image backdrop = root.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.06f, 0.82f);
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
            GrowUiChrome.StyleRoundedPanel(cardImage, new Color(0.08f, 0.11f, 0.1f, 0.98f));
            return card;
        }

        static void CreateHeader(Transform parent, string title, string subtitle)
        {
            GameObject header = new("Header");
            header.transform.SetParent(parent, false);
            RectTransform headerRect = header.AddComponent<RectTransform>();
            StretchRect(headerRect, new Vector2(24f, -24f), new Vector2(-24f, -108f));

            VerticalLayoutGroup layout = header.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Text titleText = CreateHeaderLabel(header.transform, title, 32, FontStyle.Bold,
                new Color(0.92f, 0.84f, 0.48f, 1f));
            titleText.alignment = TextAnchor.MiddleCenter;

            Text subtitleText = CreateHeaderLabel(header.transform, subtitle, 16, FontStyle.Normal,
                new Color(0.72f, 0.78f, 0.7f, 1f));
            subtitleText.alignment = TextAnchor.MiddleCenter;
        }

        static Text CreateHeaderLabel(Transform parent, string value, int fontSize, FontStyle style, Color color)
        {
            GameObject labelObject = new("Label");
            labelObject.transform.SetParent(parent, false);
            labelObject.AddComponent<LayoutElement>().preferredHeight = fontSize + 10f;

            Text text = labelObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.text = value;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }

        static void CreateBodyMessage(Transform parent, string message)
        {
            GameObject body = new("BodyMessage");
            body.transform.SetParent(parent, false);
            RectTransform bodyRect = body.AddComponent<RectTransform>();
            StretchRect(bodyRect, new Vector2(40f, 120f), new Vector2(-40f, -120f));

            Text text = body.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.78f, 0.82f, 0.76f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.lineSpacing = 1.1f;
            text.text = message;
        }

        static void CreateFooterButton(Transform parent, string label, float anchorX, Action onClick)
        {
            GameObject buttonObject = new(label.Replace(" ", string.Empty) + "Button");
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(anchorX, 0f);
            rect.anchorMax = new Vector2(anchorX, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 24f);
            rect.sizeDelta = new Vector2(220f, 48f);

            Image image = buttonObject.AddComponent<Image>();
            Color btnColor = label == "Cancel" || label == "Back"
                ? new Color(0.22f, 0.24f, 0.28f, 0.95f)
                : new Color(0.18f, 0.42f, 0.2f, 0.95f);
            GrowUiChrome.StyleRoundedPanel(image, btnColor);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());

            GameObject textObject = new("Text");
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            StretchRect(textRect, Vector2.zero, Vector2.zero);

            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
        }

        static InputField CreateInputField(Transform parent)
        {
            GameObject inputObject = new("SaveNameInput");
            inputObject.transform.SetParent(parent, false);

            Image background = inputObject.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(background, new Color(0.14f, 0.16f, 0.18f, 1f));

            GameObject textObject = new("Text");
            textObject.transform.SetParent(inputObject.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            StretchRect(textRect, new Vector2(12f, 6f), new Vector2(-12f, -6f));

            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 20;
            text.color = new Color(0.92f, 0.96f, 0.9f, 1f);
            text.supportRichText = false;

            GameObject placeholderObject = new("Placeholder");
            placeholderObject.transform.SetParent(inputObject.transform, false);
            RectTransform placeholderRect = placeholderObject.AddComponent<RectTransform>();
            StretchRect(placeholderRect, new Vector2(12f, 6f), new Vector2(-12f, -6f));

            Text placeholder = placeholderObject.AddComponent<Text>();
            placeholder.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placeholder.fontSize = 20;
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.color = new Color(0.55f, 0.6f, 0.58f, 0.9f);
            placeholder.text = "e.g. Taylor's Garden";

            InputField input = inputObject.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 40;
            input.shouldHideMobileInput = false;
            return input;
        }

        static void StretchRect(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        static void DestroyPanel(GameObject root)
        {
            if (root != null)
            {
                UnityEngine.Object.Destroy(root);
            }
        }
    }
}
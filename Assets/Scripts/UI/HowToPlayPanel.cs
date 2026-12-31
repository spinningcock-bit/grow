using System;
using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Title-styled how-to pages shown before first seed placement (and from the title menu).
    /// </summary>
    public static class HowToPlayPanel
    {
        struct Page
        {
            public string ArtId;
            public string Title;
            public string Body;
        }

        static readonly Page[] Pages =
        {
            new()
            {
                ArtId = "seed",
                Title = "Plant Your Seed",
                Body =
                    "Move the floating seed over open soil.\n" +
                    "Left click to plant.\n" +
                    "Esc cancels placement."
            },
            new()
            {
                ArtId = "roots",
                Title = "Grow Roots Underground",
                Body =
                    "Press V or Underground to go below.\n" +
                    "Drag a root tip to aim growth.\n" +
                    "Hold Shift + click the blue orb to fork (1 GP)."
            },
            new()
            {
                ArtId = "battle",
                Title = "Root Rage",
                Body =
                    "When your roots touch another plant's roots, both stop and fight!\n" +
                    "Stronger plants hit harder and more often.\n" +
                    "The loser greys out and blocks soil. Winner gets a short dig boost."
            },
            new()
            {
                ArtId = "resources",
                Title = "Sun, Water & Nutrients",
                Body =
                    "Bars fuel every growth action.\n" +
                    "Pick up matching nutrient gems for GP.\n" +
                    "You start with 5 Growth Points (GP)."
            },
            new()
            {
                ArtId = "stems",
                Title = "Stems on the Surface",
                Body =
                    "Shift + green orb: new branch (1 GP).\n" +
                    "~30% chance of twin opposite stems.\n" +
                    "Hold Z + drag amber tip: redirect new growth (1 GP).\n" +
                    "P on a lateral tip: pause / resume (1 GP)."
            },
            new()
            {
                ArtId = "flowers",
                Title = "Flower & Seeds",
                Body =
                    "Hold Caps Lock + click a tall stem tip to flower.\n" +
                    "When blooming, press F to release seeds.\n" +
                    "Use the seed icon later to plant satellites."
            },
            new()
            {
                ArtId = "camera",
                Title = "Camera & Views",
                Body =
                    "WASD pan  |  Scroll zoom  |  Right-drag orbit.\n" +
                    "V underground  |  Surface button topside.\n" +
                    "Q / E depth  |  R recenter on your plant."
            }
        };

        public static void Show(Transform canvasParent, Action onLetGrow, Action onBack = null)
        {
            if (canvasParent == null)
            {
                return;
            }

            Canvas canvas = canvasParent.GetComponent<Canvas>()
                ?? canvasParent.GetComponentInParent<Canvas>();
            Transform host = canvas != null ? canvas.transform : canvasParent;

            GameObject root = new("HowToPlayPanel");
            root.transform.SetParent(host, false);
            root.transform.SetAsLastSibling();

            RectTransform rootRect = root.AddComponent<RectTransform>();
            Stretch(rootRect);

            Image backdrop = root.AddComponent<Image>();
            backdrop.sprite = GrowTitleBackground.GetSprite();
            backdrop.type = Image.Type.Simple;
            backdrop.color = Color.white;
            backdrop.raycastTarget = true;

            GameObject scrim = new("Scrim");
            scrim.transform.SetParent(root.transform, false);
            RectTransform scrimRect = scrim.AddComponent<RectTransform>();
            Stretch(scrimRect);
            Image scrimImage = scrim.AddComponent<Image>();
            scrimImage.color = new Color(0.04f, 0.08f, 0.12f, 0.42f);
            scrimImage.raycastTarget = false;

            GameObject card = new("Card");
            card.transform.SetParent(root.transform, false);
            RectTransform cardRect = card.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            // Taller card so art, body copy, and nav never stack on each other.
            cardRect.sizeDelta = new Vector2(920f, 720f);
            Image cardImage = card.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(cardImage, new Color(0.08f, 0.11f, 0.16f, 0.97f));

            // Lets Grow! - hero CTA on every page (top of card)
            CreateLetsGrowButton(
                card.transform,
                () =>
                {
                    UnityEngine.Object.Destroy(root);
                    onLetGrow?.Invoke();
                });

            Text titleLabel = CreateLabel(card.transform, "PageTitle", 30, FontStyle.Bold,
                new Color(0.92f, 0.84f, 0.48f, 1f), new Vector2(0f, 210f), new Vector2(820f, 36f));

            // Art sits mid-upper with room below for instructions.
            GameObject artObject = new("PageArt");
            artObject.transform.SetParent(card.transform, false);
            RectTransform artRect = artObject.AddComponent<RectTransform>();
            artRect.anchorMin = new Vector2(0.5f, 0.5f);
            artRect.anchorMax = new Vector2(0.5f, 0.5f);
            artRect.pivot = new Vector2(0.5f, 0.5f);
            artRect.anchoredPosition = new Vector2(0f, 70f);
            artRect.sizeDelta = new Vector2(380f, 200f);
            Image artImage = artObject.AddComponent<Image>();
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;

            // Soft rounded frame around art
            GameObject artFrame = new("ArtFrame");
            artFrame.transform.SetParent(card.transform, false);
            artFrame.transform.SetSiblingIndex(artObject.transform.GetSiblingIndex());
            RectTransform frameRect = artFrame.AddComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.anchoredPosition = new Vector2(0f, 70f);
            frameRect.sizeDelta = new Vector2(400f, 220f);
            Image frameImage = artFrame.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(frameImage, new Color(0.05f, 0.07f, 0.1f, 0.95f));
            frameImage.raycastTarget = false;

            // Body fully below the art frame (was overlapping at y=-130 with tall art).
            Text bodyLabel = CreateLabel(card.transform, "PageBody", 19, FontStyle.Normal,
                new Color(0.86f, 0.9f, 0.94f, 1f), new Vector2(0f, -145f), new Vector2(800f, 150f));
            bodyLabel.alignment = TextAnchor.UpperCenter;
            bodyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyLabel.verticalOverflow = VerticalWrapMode.Overflow;

            Text pageIndexLabel = CreateLabel(card.transform, "PageIndex", 16, FontStyle.Normal,
                new Color(0.7f, 0.76f, 0.8f, 1f), new Vector2(0f, -245f), new Vector2(200f, 28f));

            int page = 0;

            void Refresh()
            {
                page = Mathf.Clamp(page, 0, Pages.Length - 1);
                Page p = Pages[page];
                titleLabel.text = p.Title;
                bodyLabel.text = p.Body;
                pageIndexLabel.text = $"{page + 1} / {Pages.Length}";
                artImage.sprite = HowToPlayArt.GetPageSprite(p.ArtId);
            }

            CreateButton(
                card.transform,
                "PrevButton",
                "<  PREVIOUS",
                new Vector2(-220f, -300f),
                new Vector2(200f, 52f),
                new Color(0.18f, 0.28f, 0.4f, 0.95f),
                () =>
                {
                    page = (page - 1 + Pages.Length) % Pages.Length;
                    Refresh();
                });

            CreateButton(
                card.transform,
                "NextButton",
                "NEXT  >",
                new Vector2(220f, -300f),
                new Vector2(200f, 52f),
                new Color(0.18f, 0.34f, 0.48f, 0.95f),
                () =>
                {
                    page = (page + 1) % Pages.Length;
                    Refresh();
                });

            if (onBack != null)
            {
                CreateButton(
                    card.transform,
                    "BackButton",
                    "BACK",
                    new Vector2(0f, -300f),
                    new Vector2(140f, 52f),
                    new Color(0.28f, 0.18f, 0.2f, 0.95f),
                    () =>
                    {
                        UnityEngine.Object.Destroy(root);
                        onBack.Invoke();
                    });
            }

            Refresh();
        }

        static Text CreateLabel(
            Transform parent,
            string name,
            int size,
            FontStyle style,
            Color color,
            Vector2 pos,
            Vector2 sizeDelta)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sizeDelta;

            Text text = go.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void CreateLetsGrowButton(Transform parent, Action onClick)
        {
            // Words only - solid letters + black border; soft green halo flashes outside the border.
            GameObject go = new("LetsGrowButton");
            go.transform.SetParent(parent, false);
            go.transform.SetAsLastSibling();
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 300f);
            rect.sizeDelta = new Vector2(560f, 88f);

            // Invisible hit target (no visible plate).
            Image hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onClick?.Invoke());

            // Outer halo layer (behind) - only this flashes; letters stay solid.
            Text[] halos = new Text[3];
            Vector2[] haloDistances =
            {
                new Vector2(6f, -6f),
                new Vector2(10f, -10f),
                new Vector2(14f, -14f)
            };
            float[] haloAlphas = { 0.35f, 0.22f, 0.12f };
            for (int i = 0; i < 3; i++)
            {
                GameObject haloObject = new($"Halo_{i}");
                haloObject.transform.SetParent(go.transform, false);
                RectTransform haloRect = haloObject.AddComponent<RectTransform>();
                Stretch(haloRect);

                Text halo = haloObject.AddComponent<Text>();
                halo.font = GrowUiChrome.MenuFont();
                halo.fontSize = 52;
                halo.fontStyle = FontStyle.Bold;
                halo.alignment = TextAnchor.MiddleCenter;
                halo.color = new Color(0.45f, 1f, 0.4f, haloAlphas[i]);
                halo.text = "Lets Grow!";
                halo.raycastTarget = false;

                Outline haloOutline = haloObject.AddComponent<Outline>();
                haloOutline.effectColor = new Color(0.4f, 1f, 0.35f, haloAlphas[i]);
                haloOutline.effectDistance = haloDistances[i];
                halos[i] = halo;
            }

            // Solid letter layer on top
            GameObject textObject = new("Text");
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            Stretch(textRect);

            Text text = textObject.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = 52;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            // Solid green fill - no alpha flash on the glyphs themselves.
            text.color = new Color(0.55f, 0.95f, 0.42f, 1f);
            text.text = "Lets Grow!";
            text.raycastTarget = false;

            // Crisp black border around letters
            Outline blackBorder = textObject.AddComponent<Outline>();
            blackBorder.effectColor = new Color(0.02f, 0.04f, 0.02f, 1f);
            blackBorder.effectDistance = new Vector2(2.6f, -2.6f);

            Outline blackBorder2 = textObject.AddComponent<Outline>();
            blackBorder2.effectColor = new Color(0f, 0f, 0f, 0.95f);
            blackBorder2.effectDistance = new Vector2(-2.2f, 2.2f);

            LetsGrowPulse pulse = go.AddComponent<LetsGrowPulse>();
            pulse.Bind(text, blackBorder, blackBorder2, halos, haloAlphas, haloDistances);
        }

        static void CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            Color color,
            Action onClick)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image image = go.AddComponent<Image>();
            GrowUiChrome.StyleRoundedPanel(image, color);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick?.Invoke());

            GameObject textObject = new("Text");
            textObject.transform.SetParent(go.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            Stretch(textRect);

            Text text = textObject.AddComponent<Text>();
            text.font = GrowUiChrome.MenuFont();
            text.fontSize = 22;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.94f, 0.98f, 0.9f, 1f);
            text.text = label;
            text.raycastTarget = false;
        }

        /// <summary>
        /// Letters + black border stay solid; only outer green halo flashes/pops.
        /// </summary>
        sealed class LetsGrowPulse : MonoBehaviour
        {
            Text label;
            Outline blackBorder;
            Outline blackBorder2;
            Text[] halos;
            float[] haloBaseAlphas;
            Vector2[] haloBaseDistances;
            float seed;

            public void Bind(
                Text text,
                Outline border,
                Outline border2,
                Text[] haloTexts,
                float[] baseAlphas,
                Vector2[] baseDistances)
            {
                label = text;
                blackBorder = border;
                blackBorder2 = border2;
                halos = haloTexts;
                haloBaseAlphas = baseAlphas;
                haloBaseDistances = baseDistances;
                seed = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            }

            void Update()
            {
                float twinkle = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f + seed);
                float shimmer = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.8f + seed * 1.6f);
                float pulse = Mathf.Clamp01(twinkle * shimmer);

                // Solid letters + black border never fade - only gentle pop scale.
                if (label != null)
                {
                    float scale = 0.94f + pulse * 0.1f;
                    label.rectTransform.localScale = Vector3.one * scale;
                    Color c = label.color;
                    c.a = 1f;
                    label.color = c;
                }

                if (blackBorder != null)
                {
                    Color bc = blackBorder.effectColor;
                    bc.a = 1f;
                    blackBorder.effectColor = bc;
                }

                if (blackBorder2 != null)
                {
                    Color bc = blackBorder2.effectColor;
                    bc.a = 0.95f;
                    blackBorder2.effectColor = bc;
                }

                if (halos == null)
                {
                    return;
                }

                for (int i = 0; i < halos.Length; i++)
                {
                    Text halo = halos[i];
                    if (halo == null)
                    {
                        continue;
                    }

                    float baseA = haloBaseAlphas != null && i < haloBaseAlphas.Length
                        ? haloBaseAlphas[i]
                        : 0.2f;
                    Color hc = new(0.45f, 1f, 0.4f, baseA * (0.25f + pulse * 0.9f));
                    halo.color = hc;
                    halo.rectTransform.localScale = Vector3.one * (0.94f + pulse * 0.12f);

                    Outline ho = halo.GetComponent<Outline>();
                    if (ho != null && haloBaseDistances != null && i < haloBaseDistances.Length)
                    {
                        Vector2 d = haloBaseDistances[i];
                        float expand = 1f + pulse * 0.35f;
                        ho.effectDistance = new Vector2(d.x * expand, d.y * expand);
                        Color oc = ho.effectColor;
                        oc.a = hc.a;
                        ho.effectColor = oc;
                    }
                }
            }
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }
    }
}

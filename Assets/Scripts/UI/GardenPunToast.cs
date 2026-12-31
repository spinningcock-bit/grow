using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Garden pun as bare text at the bottom of the screen — bounce/fade in above other bottom UI.
    /// </summary>
    public class GardenPunToast : MonoBehaviour
    {
        public static GardenPunToast Instance { get; private set; }

        [SerializeField] float holdSeconds = 3.2f;
        [SerializeField] float fadeInSeconds = 0.35f;
        [SerializeField] float fadeOutSeconds = 0.65f;
        [SerializeField] float bounceSeconds = 0.45f;
        // Bottom anchors: rest sits above mode toolbar + status strip.
        [SerializeField] float restY = 158f;
        [SerializeField] float startY = -40f;

        RectTransform panelRect;
        CanvasGroup group;
        Text label;
        float timer;
        float delayRemaining;
        bool active;
        bool waitingDelay;
        string pendingText;
        Canvas overlayCanvas;

        public static GardenPunToast Ensure()
        {
            if (Instance != null)
            {
                return Instance;
            }

            // Own high-sort canvas so puns always sit above nutrient bars / HUD.
            GameObject canvasObject = GameObject.Find("GardenPunCanvas");
            if (canvasObject == null)
            {
                canvasObject = new GameObject("GardenPunCanvas");
                Canvas canvas = canvasObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 450;
                CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                // No GraphicRaycaster — text only, never blocks clicks.
            }

            Transform existing = canvasObject.transform.Find("GardenPunToast");
            if (existing != null)
            {
                Instance = existing.GetComponent<GardenPunToast>();
                if (Instance == null)
                {
                    Instance = existing.gameObject.AddComponent<GardenPunToast>();
                }

                return Instance;
            }

            GameObject root = new("GardenPunToast");
            root.transform.SetParent(canvasObject.transform, false);
            Instance = root.AddComponent<GardenPunToast>();
            return Instance;
        }

        public static void ShowRandomDelayed(float delaySeconds = 1.4f)
        {
            GardenPunToast toast = Ensure();
            toast?.QueueShow(GardenPunLibrary.Next(), delaySeconds);
        }

        public static void ShowRandomNow()
        {
            GardenPunToast toast = Ensure();
            toast?.QueueShow(GardenPunLibrary.Next(), 0f);
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            overlayCanvas = GetComponentInParent<Canvas>();
            BuildIfNeeded();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void BuildIfNeeded()
        {
            if (panelRect != null)
            {
                return;
            }

            RectTransform rootRect = gameObject.GetComponent<RectTransform>();
            if (rootRect == null)
            {
                rootRect = gameObject.AddComponent<RectTransform>();
            }

            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            rootRect.pivot = new Vector2(0.5f, 0.5f);

            // Words only — no background box.
            GameObject panel = new("PunTextRoot");
            panel.transform.SetParent(transform, false);
            panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, startY);
            panelRect.sizeDelta = new Vector2(900f, 72f);

            group = panel.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            GameObject textObject = new("PunText");
            textObject.transform.SetParent(panel.transform, false);
            RectTransform textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            label = textObject.AddComponent<Text>();
            label.font = GrowUiChrome.MenuFont();
            label.fontSize = 30;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.98f, 0.94f, 0.55f, 1f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            // Soft drop shadow for readability over any background.
            Outline outline = textObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.04f, 0.02f, 0.85f);
            outline.effectDistance = new Vector2(2.2f, -2.2f);

            Shadow shadow = textObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -3f);

            panel.SetActive(false);
        }

        void QueueShow(string text, float delay)
        {
            BuildIfNeeded();
            pendingText = text;
            delayRemaining = Mathf.Max(0f, delay);
            waitingDelay = delayRemaining > 0.001f;
            if (!waitingDelay)
            {
                BeginShow(pendingText);
            }
        }

        void BeginShow(string text)
        {
            if (label != null)
            {
                label.text = text;
            }

            timer = 0f;
            active = true;
            waitingDelay = false;
            panelRect.gameObject.SetActive(true);
            panelRect.anchoredPosition = new Vector2(0f, startY);
            group.alpha = 0f;

            // Stay on top of any other bottom UI.
            if (overlayCanvas != null)
            {
                overlayCanvas.sortingOrder = 450;
                overlayCanvas.transform.SetAsLastSibling();
            }

            transform.SetAsLastSibling();
        }

        void Update()
        {
            if (waitingDelay)
            {
                delayRemaining -= Time.unscaledDeltaTime;
                if (delayRemaining <= 0f)
                {
                    BeginShow(pendingText);
                }

                return;
            }

            if (!active || group == null || panelRect == null)
            {
                return;
            }

            // Keep canvas above other UI while visible.
            if (overlayCanvas != null && overlayCanvas.sortingOrder < 450)
            {
                overlayCanvas.sortingOrder = 450;
            }

            timer += Time.unscaledDeltaTime;
            float total = fadeInSeconds + holdSeconds + fadeOutSeconds;

            if (timer >= total)
            {
                active = false;
                group.alpha = 0f;
                panelRect.gameObject.SetActive(false);
                return;
            }

            // Fade + bounce up from below
            if (timer < fadeInSeconds)
            {
                float bounceT = Mathf.Clamp01(timer / Mathf.Max(0.001f, bounceSeconds));
                float bounce = 1f - Mathf.Pow(1f - bounceT, 2f);
                float overshoot = Mathf.Sin(bounceT * Mathf.PI) * 12f * (1f - bounceT);
                float y = Mathf.Lerp(startY, restY, bounce) + overshoot;
                panelRect.anchoredPosition = new Vector2(0f, y);
                group.alpha = 1f - Mathf.Pow(1f - Mathf.Clamp01(timer / fadeInSeconds), 3f);
                return;
            }

            // Hold with tiny bob
            if (timer < fadeInSeconds + holdSeconds)
            {
                group.alpha = 1f;
                float bob = Mathf.Sin((timer - fadeInSeconds) * 3.2f) * 2.5f;
                panelRect.anchoredPosition = new Vector2(0f, restY + bob);
                return;
            }

            // Fade out + drift down slightly
            float fadeT = (timer - fadeInSeconds - holdSeconds) / Mathf.Max(0.001f, fadeOutSeconds);
            group.alpha = 1f - Mathf.Clamp01(fadeT);
            panelRect.anchoredPosition = new Vector2(0f, restY - fadeT * 22f);
        }
    }
}

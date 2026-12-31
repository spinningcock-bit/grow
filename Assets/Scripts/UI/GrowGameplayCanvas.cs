using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Keeps the gameplay UI canvas healthy and hosts the HUD on a dedicated child root.
    /// </summary>
    public static class GrowGameplayCanvas
    {
        const string GameplayCanvasName = "UI";
        const string HudRootName = "GameplayHud";

        static readonly string[] OrphanHudPanelNames =
        {
            "ModeToolbar",
            "StatusPanel",
            "HintsPanel",
            "WindPanel",
            "SplitsPanel",
            "PlacementNutrientPanel",
            "PlacementIntroOverlay",
        };

        public static Canvas GetCanvas()
        {
            GameObject uiObject = GameObject.Find(GameplayCanvasName);
            if (uiObject != null && uiObject.TryGetComponent(out Canvas uiCanvas))
            {
                return uiCanvas;
            }

            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas != null && canvas.gameObject.name != "TitleCanvas")
                {
                    return canvas;
                }
            }

            return null;
        }

        public static void FixCanvasTransform(Canvas canvas)
        {
            if (canvas == null)
            {
                return;
            }

            RectTransform rect = canvas.GetComponent<RectTransform>();
            if (rect == null)
            {
                return;
            }

            if (rect.localScale == Vector3.zero)
            {
                rect.localScale = Vector3.one;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        public static GrowHudUI EnsureHud()
        {
            Canvas canvas = GetCanvas();
            if (canvas == null)
            {
                return null;
            }

            FixCanvasTransform(canvas);
            CleanupMisplacedHud();

            Transform hudRoot = canvas.transform.Find(HudRootName);
            if (hudRoot == null)
            {
                GameObject hudObject = new(HudRootName);
                hudObject.transform.SetParent(canvas.transform, false);
                hudRoot = hudObject.transform;
                StretchRect(hudRoot as RectTransform);
            }

            hudRoot.SetAsLastSibling();

            GrowHudUI hud = hudRoot.GetComponent<GrowHudUI>();
            if (hud == null)
            {
                hud = hudRoot.gameObject.AddComponent<GrowHudUI>();
            }

            return hud;
        }

        static void CleanupMisplacedHud()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas == null || canvas.gameObject.name != "TitleCanvas")
                {
                    continue;
                }

                GrowHudUI misplaced = canvas.GetComponent<GrowHudUI>();
                if (misplaced != null)
                {
                    Object.Destroy(misplaced);
                }
            }

            Canvas gameplayCanvas = GetCanvas();
            if (gameplayCanvas == null)
            {
                return;
            }

            GrowHudUI rootHud = gameplayCanvas.GetComponent<GrowHudUI>();
            if (rootHud != null)
            {
                Object.Destroy(rootHud);
            }

            RemoveOrphanHudPanels(gameplayCanvas.transform);
            RemoveDuplicateHudRoots(gameplayCanvas.transform);
            RemoveLegacyHintComponents(gameplayCanvas.gameObject);
        }

        static void RemoveOrphanHudPanels(Transform canvasTransform)
        {
            for (int i = 0; i < OrphanHudPanelNames.Length; i++)
            {
                Transform orphan = canvasTransform.Find(OrphanHudPanelNames[i]);
                if (orphan != null)
                {
                    Object.Destroy(orphan.gameObject);
                }
            }
        }

        static void RemoveDuplicateHudRoots(Transform canvasTransform)
        {
            Transform kept = canvasTransform.Find(HudRootName);
            for (int i = canvasTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasTransform.GetChild(i);
                if (child == null || child.name != HudRootName || child == kept)
                {
                    continue;
                }

                Object.Destroy(child.gameObject);
            }
        }

        static void RemoveLegacyHintComponents(GameObject canvasObject)
        {
            PrototypeHintsUI[] legacyHints = canvasObject.GetComponents<PrototypeHintsUI>();
            for (int i = 0; i < legacyHints.Length; i++)
            {
                if (legacyHints[i] != null)
                {
                    Object.Destroy(legacyHints[i]);
                }
            }
        }

        static void StretchRect(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}
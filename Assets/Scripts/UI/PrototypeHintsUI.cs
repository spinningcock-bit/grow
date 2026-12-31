using Grow.Core;
using UnityEngine;

namespace Grow.UI
{
    public class PrototypeHintsUI : MonoBehaviour
    {
        const int FontSize = 20;
        const float AreaWidth = 760f;
        const float AreaHeight = 210f;
        const float BottomMargin = 16f;
        const float LeftMargin = 16f;

        GUIStyle labelStyle;

        void OnGUI()
        {
            labelStyle ??= CreateLabelStyle();

            float top = Screen.height - AreaHeight - BottomMargin;
            GUILayout.BeginArea(new Rect(LeftMargin, top, AreaWidth, AreaHeight));
            GUILayout.Label("Grow — Subsoil", labelStyle);
            GUILayout.Label("Left drag on root tip: set growth direction", labelStyle);
            GUILayout.Label("WASD: pan   Right/Middle drag: orbit   Scroll: zoom", labelStyle);
            GUILayout.Label("V: underground view   Tab: toggle above-ground", labelStyle);

            if (GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager resources = GrowthResourceManager.Instance;
                int efficiency = Mathf.RoundToInt(resources.GetGrowthFactor() * 100f);
                GUILayout.Label($"Growth efficiency: {efficiency}% (sun x water x nutrients)", labelStyle);
            }

            EnvironmentController environment = FindFirstObjectByType<EnvironmentController>();
            if (environment != null && environment.IsRaining)
            {
                int seconds = Mathf.CeilToInt(environment.RainTimeRemaining);
                GUILayout.Label($"Light rain — moist soil (+water) for ~{seconds}s", labelStyle);
            }
            else
            {
                GUILayout.Label("Soil drying — water regen slowed; find underground nutrients", labelStyle);
            }

            GUILayout.EndArea();
        }

        static GUIStyle CreateLabelStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = FontSize,
                wordWrap = true,
                richText = false
            };
            style.normal.textColor = new Color(0.96f, 0.96f, 0.92f, 0.92f);
            return style;
        }
    }
}
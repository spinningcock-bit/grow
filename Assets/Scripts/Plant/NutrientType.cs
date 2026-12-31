using UnityEngine;

namespace Grow.Plant
{
    public enum NutrientType
    {
        Nitrogen,
        Phosphorus,
        Potassium
    }

    public static class NutrientTypeLabels
    {
        public static string GetDisplayName(NutrientType type) => type switch
        {
            NutrientType.Nitrogen => "Nitrogen",
            NutrientType.Phosphorus => "Phosphorus",
            NutrientType.Potassium => "Potassium",
            _ => "Nutrient"
        };

        public static string GetSymbol(NutrientType type) => type switch
        {
            NutrientType.Nitrogen => "N",
            NutrientType.Phosphorus => "P",
            NutrientType.Potassium => "K",
            _ => "?"
        };

        public static string GetShortHint(NutrientType type) => type switch
        {
            NutrientType.Nitrogen => "Leaf & stem growth",
            NutrientType.Phosphorus => "Roots & flowering",
            NutrientType.Potassium => "Strength & resilience",
            _ => string.Empty
        };

        public static string FormatPair(NutrientType first, NutrientType second)
        {
            return $"{GetDisplayName(first)} + {GetDisplayName(second)}";
        }

        public static string FormatPairSymbols(NutrientType first, NutrientType second)
        {
            return $"{GetSymbol(first)} + {GetSymbol(second)}";
        }

        public static string FormatColoredName(NutrientType type, Color color)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);
            return $"<color=#{hex}>{GetDisplayName(type)}</color>";
        }
    }
}
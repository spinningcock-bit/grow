using Grow.Core;
using UnityEditor;
using UnityEngine;

namespace Grow.Editor
{
    public static class GrowShaderSetup
    {
        [MenuItem("Grow/Refresh Concept Shaders & Materials")]
        public static void RefreshConceptShaders()
        {
            AssetDatabase.ImportAsset("Assets/Shaders/Grow", ImportAssetOptions.ImportRecursive);
            GrowStylizedMaterials.InvalidateCache();
            GrowStylizedMaterials.WarmCache();

            GrowVisualDirector director = Object.FindFirstObjectByType<GrowVisualDirector>();
            if (director != null)
            {
                director.ApplyVisualPack();
            }
            else
            {
                GrowVisualStartup.ApplyWorldSurfaces();
            }

            string plant = Shader.Find(GrowShaderLibrary.PlantClayShaderName) != null ? "OK" : "MISSING";
            string root = Shader.Find(GrowShaderLibrary.RootClayShaderName) != null ? "OK" : "MISSING";
            string soil = Shader.Find(GrowShaderLibrary.SoilShaderName) != null ? "OK" : "MISSING";
            string under = Shader.Find(GrowShaderLibrary.UndergroundSoilShaderName) != null ? "OK" : "MISSING";
            string crystal = Shader.Find(GrowShaderLibrary.NutrientCrystalShaderName) != null ? "OK" : "MISSING";
            string tip = Shader.Find(GrowShaderLibrary.RootTipGlowShaderName) != null ? "OK" : "MISSING";

            EditorUtility.DisplayDialog(
                "Grow Concept Shaders",
                "Soft-clay shaders refreshed.\n\n" +
                $"PlantClay: {plant}\nRootClay: {root}\nSoil: {soil}\nUndergroundSoil: {under}\nNutrientCrystal: {crystal}\nRootTipGlow: {tip}\n\n" +
                "Press Play to see them in-game.",
                "OK");

            Debug.Log("[Grow:Art] Concept shaders refreshed.");
        }
    }
}

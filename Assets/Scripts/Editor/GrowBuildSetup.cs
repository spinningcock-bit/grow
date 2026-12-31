using Grow.Core;
using UnityEditor;
using UnityEngine;

namespace Grow.Editor
{
    public static class GrowBuildSetup
    {
        const string Folder = "Assets/Resources/GrowMaterials";

        [MenuItem("Grow/Apply Stylized Visual Pack")]
        public static void ApplyStylizedVisualPack()
        {
            if (!Application.isPlaying)
            {
                GrowVisualDirector director = Object.FindFirstObjectByType<GrowVisualDirector>();
                if (director == null)
                {
                    GameObject systems = GameObject.Find("GameSystems") ?? new GameObject("GameSystems");
                    director = systems.GetComponent<GrowVisualDirector>();
                    if (director == null)
                    {
                        director = systems.AddComponent<GrowVisualDirector>();
                    }
                }

                director.ApplyVisualPack();
            }

            Debug.Log("[Grow] Stylized visual pack applied. Enter Play mode to see stems, leaves, and materials refresh.");
        }

        // Menu lives in GrowValidateBuildMenu (self-contained). Keep this public for other tools.
        public static void EnsureBuildMaterials()
        {
            EnsureFolder();
            CreateMaterial("Lit", "Universal Render Pipeline/Lit");
            CreateMaterial("Unlit", "Universal Render Pipeline/Unlit");
            CreateMaterial("ParticlesUnlit", "Universal Render Pipeline/Particles/Unlit");
            // Runtime Shader.Find() strips these from player builds unless a material references them.
            CreateMaterial("PlantClay", GrowShaderLibrary.PlantClayShaderName);
            CreateMaterial("RootClay", GrowShaderLibrary.RootClayShaderName);
            CreateMaterial("Soil", GrowShaderLibrary.SoilShaderName);
            CreateMaterial("UndergroundSoil", GrowShaderLibrary.UndergroundSoilShaderName);
            CreateMaterial("NutrientCrystal", GrowShaderLibrary.NutrientCrystalShaderName);
            CreateMaterial("RootTipGlow", GrowShaderLibrary.RootTipGlowShaderName);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Grow] Build materials created under Resources/GrowMaterials (includes Grow/* shaders). Rebuild player.");
        }

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "GrowMaterials");
            }
        }

        static void CreateMaterial(string assetName, string shaderName)
        {
            string path = $"{Folder}/{assetName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning($"Grow: Shader not found: {shaderName}");
                return;
            }

            if (existing != null)
            {
                existing.shader = shader;
                EditorUtility.SetDirty(existing);
                return;
            }

            Material material = new(shader)
            {
                name = assetName
            };
            AssetDatabase.CreateAsset(material, path);
        }
    }
}
using UnityEngine;

namespace Grow.Core
{
    public static class GrowShaderLibrary
    {
        const string LitPath = "GrowMaterials/Lit";
        const string UnlitPath = "GrowMaterials/Unlit";
        const string ParticlesUnlitPath = "GrowMaterials/ParticlesUnlit";

        // Concept soft-clay shaders (URP HLSL — same look a Shader Graph would compile to).
        public const string PlantClayShaderName = "Grow/PlantClay";
        public const string RootClayShaderName = "Grow/RootClay";
        public const string SoilShaderName = "Grow/Soil";
        public const string UndergroundSoilShaderName = "Grow/UndergroundSoil";
        public const string NutrientCrystalShaderName = "Grow/NutrientCrystal";
        public const string RootTipGlowShaderName = "Grow/RootTipGlow";

        static Material litTemplate;
        static Material unlitTemplate;
        static Material particlesUnlitTemplate;

        public static Material CreateLitMaterial(string materialName = "GrowLit")
        {
            Material material = CreateFromTemplate(ref litTemplate, LitPath);
            if (material != null && !string.IsNullOrEmpty(materialName))
            {
                material.name = materialName;
            }

            return material;
        }

        public static Material CreateUnlitMaterial(string materialName = "GrowUnlit")
        {
            Material material = CreateFromTemplate(ref unlitTemplate, UnlitPath);
            if (material != null && !string.IsNullOrEmpty(materialName))
            {
                material.name = materialName;
            }

            return material;
        }

        public static Material CreateParticlesUnlitMaterial(string materialName = "GrowParticlesUnlit")
        {
            Material material = CreateFromTemplate(ref particlesUnlitTemplate, ParticlesUnlitPath);
            if (material != null && !string.IsNullOrEmpty(materialName))
            {
                material.name = materialName;
            }

            return material;
        }

        public static Material CreatePlantClayMaterial(string materialName = "GrowPlantClay")
        {
            return CreateFromShader(PlantClayShaderName, materialName, fallbackLit: true);
        }

        public static Material CreateRootClayMaterial(string materialName = "GrowRootClay")
        {
            return CreateFromShader(RootClayShaderName, materialName, fallbackLit: true);
        }

        public static Material CreateSoilMaterial(string materialName = "GrowSoil")
        {
            return CreateFromShader(SoilShaderName, materialName, fallbackLit: true);
        }

        public static Material CreateUndergroundSoilMaterial(string materialName = "GrowUndergroundSoil")
        {
            return CreateFromShader(UndergroundSoilShaderName, materialName, fallbackLit: true);
        }

        public static Material CreateNutrientCrystalMaterial(string materialName = "GrowNutrientCrystal")
        {
            return CreateFromShader(NutrientCrystalShaderName, materialName, fallbackLit: true);
        }

        public static Material CreateRootTipGlowMaterial(string materialName = "GrowRootTipGlow")
        {
            return CreateFromShader(RootTipGlowShaderName, materialName, fallbackLit: true);
        }

        static Material CreateFromShader(string shaderName, string materialName, bool fallbackLit)
        {
            // Prefer Resources materials so player builds keep the shader (Shader.Find alone is stripped).
            Material fromResources = TryLoadGrowShaderMaterial(shaderName);
            if (fromResources != null)
            {
                Material copy = new Material(fromResources);
                if (!string.IsNullOrEmpty(materialName))
                {
                    copy.name = materialName;
                }

                return copy;
            }

            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning(
                    $"[Grow:Art] Shader '{shaderName}' missing in this build — using URP Lit fallback. " +
                    "In Unity run Grow/Ensure Build Materials, then rebuild.");
                return fallbackLit ? CreateLitMaterial(materialName) : CreateUnlitMaterial(materialName);
            }

            Material material = new Material(shader);
            if (!string.IsNullOrEmpty(materialName))
            {
                material.name = materialName;
            }

            return material;
        }

        static Material TryLoadGrowShaderMaterial(string shaderName)
        {
            // Map shader → Resources/GrowMaterials asset created by Grow/Ensure Build Materials.
            string resourceName = shaderName switch
            {
                PlantClayShaderName => "GrowMaterials/PlantClay",
                RootClayShaderName => "GrowMaterials/RootClay",
                SoilShaderName => "GrowMaterials/Soil",
                UndergroundSoilShaderName => "GrowMaterials/UndergroundSoil",
                NutrientCrystalShaderName => "GrowMaterials/NutrientCrystal",
                RootTipGlowShaderName => "GrowMaterials/RootTipGlow",
                _ => null
            };

            if (string.IsNullOrEmpty(resourceName))
            {
                return null;
            }

            return Resources.Load<Material>(resourceName);
        }

        static Material CreateFromTemplate(ref Material cache, string resourcePath)
        {
            Material template = GetTemplate(ref cache, resourcePath);
            if (template == null)
            {
                return null;
            }

            return new Material(template);
        }

        static Material GetTemplate(ref Material cache, string resourcePath)
        {
            if (cache != null)
            {
                return cache;
            }

            cache = Resources.Load<Material>(resourcePath);
            if (cache == null)
            {
                Debug.LogError(
                    $"Grow: Missing Resources/{resourcePath}.mat — open Unity and run Grow/Ensure Build Materials before exporting a build.");
            }

            return cache;
        }
    }
}

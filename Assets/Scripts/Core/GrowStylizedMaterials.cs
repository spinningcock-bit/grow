using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Core
{
    /// <summary>
    /// Concept soft-clay material presets using Grow/* stylized shaders.
    /// </summary>
    public static class GrowStylizedMaterials
    {
        static Material stemTemplate;
        static Material stemLineTemplate;
        static Material leafTemplate;
        static Material rootTemplate;
        static Material groundTemplate;
        static Material undergroundTemplate;
        static Material nutrientTemplate;
        static Material rootTipTemplate;

        public static Material Stem => Create(ref stemTemplate, CreateStem);
        public static Material StemLine => Create(ref stemLineTemplate, CreateStemLine);
        public static Material Leaf => Create(ref leafTemplate, CreateLeaf);
        public static Material Root => Create(ref rootTemplate, CreateRoot);
        public static Material Ground => Create(ref groundTemplate, CreateGround);
        public static Material Underground => Create(ref undergroundTemplate, CreateUnderground);
        public static Material Nutrient => Create(ref nutrientTemplate, CreateNutrient);
        public static Material RootTip => Create(ref rootTipTemplate, CreateRootTip);

        public static void WarmCache()
        {
            GrowTextureLibrary.EnsureBuilt();
            _ = Stem;
            _ = StemLine;
            _ = Leaf;
            _ = Root;
            _ = Ground;
            _ = Underground;
            _ = Nutrient;
            _ = RootTip;
        }

        /// <summary>Drop cached templates so the next create picks up code / shader changes.</summary>
        public static void InvalidateCache()
        {
            DestroyTemplate(ref stemTemplate);
            DestroyTemplate(ref stemLineTemplate);
            DestroyTemplate(ref leafTemplate);
            DestroyTemplate(ref rootTemplate);
            DestroyTemplate(ref groundTemplate);
            DestroyTemplate(ref undergroundTemplate);
            DestroyTemplate(ref nutrientTemplate);
            DestroyTemplate(ref rootTipTemplate);
        }

        static void DestroyTemplate(ref Material template)
        {
            if (template != null)
            {
                Object.Destroy(template);
                template = null;
            }
        }

        static Material Create(ref Material cache, System.Func<Material> factory)
        {
            if (cache == null)
            {
                cache = factory();
            }

            return new Material(cache);
        }

        static Material CreateStem()
        {
            Material material = GrowShaderLibrary.CreatePlantClayMaterial("GrowStemStylized");
            // High-contrast sunflower stalk: darker base, strong ridge tiling.
            ApplyPlantClay(
                material,
                new Color(0.38f, 0.68f, 0.24f),
                new Color(0.55f, 0.88f, 0.32f),
                new Color(0.48f, 0.78f, 0.28f),
                emission: new Color(0.08f, 0.18f, 0.05f),
                wrap: 0.42f,
                sss: 0.35f,
                rimStrength: 0.55f,
                GrowTextureLibrary.Stem,
                new Vector2(3.5f, 6f));
            material.SetFloat("_Cull", (float)CullMode.Off);
            if (material.HasProperty("_BumpScale"))
            {
                material.SetFloat("_BumpScale", 0.35f);
            }

            return material;
        }

        static Material CreateStemLine()
        {
            Material material = GrowShaderLibrary.CreateUnlitMaterial("GrowStemLineStylized");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", new Color(0.4f, 0.72f, 0.28f, 1f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.35f, 0.6f, 0.22f) * 0.25f);
            if (GrowTextureLibrary.Stem != null)
            {
                material.SetTexture("_BaseMap", GrowTextureLibrary.Stem);
                material.SetTextureScale("_BaseMap", new Vector2(2f, 4f));
            }

            return material;
        }

        static Material CreateLeaf()
        {
            Material material = GrowShaderLibrary.CreatePlantClayMaterial("GrowLeafStylized");
            ApplyPlantClay(
                material,
                new Color(0.58f, 0.9f, 0.4f),
                new Color(0.9f, 1f, 0.55f),
                new Color(0.85f, 1f, 0.5f),
                emission: new Color(0.15f, 0.35f, 0.1f),
                wrap: 0.52f,
                sss: 0.6f,
                rimStrength: 0.65f,
                GrowTextureLibrary.Leaf,
                Vector2.one);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_BumpScale", 0.16f);
            return material;
        }

        static Material CreateRoot()
        {
            Material material = GrowShaderLibrary.CreateRootClayMaterial("GrowRootStylized");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", new Color(0.92f, 0.82f, 0.68f));
            material.SetColor("_SssColor", new Color(1f, 0.78f, 0.48f));
            material.SetFloat("_SssStrength", 0.55f);
            material.SetFloat("_Wrap", 0.55f);
            material.SetColor("_RimColor", new Color(1f, 0.92f, 0.75f));
            material.SetFloat("_RimPower", 2.2f);
            material.SetFloat("_RimStrength", 0.42f);
            material.SetFloat("_VeinContrast", 0.14f);
            material.SetColor("_EmissionColor", new Color(0.1f, 0.06f, 0.03f));
            material.SetFloat("_Cull", (float)CullMode.Off);
            ApplyAlbedo(material, GrowTextureLibrary.Root, new Vector2(2f, 1f));
            return material;
        }

        static Material CreateGround()
        {
            // URP Lit — previous dirt ground (no procedural green stripes).
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowGroundStylized");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", new Color(0.92f, 0.96f, 0.88f));
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.68f, 0.5f, 0.28f) * 0.01f);
            ApplyAlbedo(material, GrowTextureLibrary.Ground, new Vector2(8f, 8f));
            return material;
        }

        static Material CreateUnderground()
        {
            // Transparent brown dirt volume — textured soil you can still see roots through.
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowUndergroundStylized");
            if (material == null)
            {
                return null;
            }

            // Dark transparent brown soil volume.
            material.SetColor("_BaseColor", new Color(0.42f, 0.26f, 0.14f, 0.5f));
            material.SetFloat("_Smoothness", 0.04f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.22f, 0.13f, 0.06f) * 0.14f);
            ApplyAlbedo(material, GrowTextureLibrary.Underground, new Vector2(4.5f, 3.2f));

            material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        static Material CreateNutrient()
        {
            Material material = GrowShaderLibrary.CreateNutrientCrystalMaterial("GrowNutrientStylized");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", new Color(1f, 0.92f, 0.45f, 0.88f));
            material.SetColor("_CoreColor", new Color(1f, 0.98f, 0.85f, 1f));
            material.SetFloat("_FresnelPower", 2.3f);
            material.SetFloat("_FresnelBoost", 1.7f);
            material.SetFloat("_InternalGlow", 1.0f);
            material.SetColor("_EmissionColor", new Color(1.4f, 1.0f, 0.35f));
            material.SetFloat("_SparkleScale", 9f);
            material.SetFloat("_SparkleStrength", 0.4f);
            ApplyAlbedo(material, GrowTextureLibrary.Nutrient, Vector2.one);
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        static Material CreateRootTip()
        {
            Material material = GrowShaderLibrary.CreateRootTipGlowMaterial("GrowRootTipStylized");
            if (material == null)
            {
                return null;
            }

            material.SetColor("_BaseColor", new Color(0.45f, 1f, 0.62f, 0.92f));
            material.SetColor("_EmissionColor", new Color(0.45f, 1.3f, 0.7f));
            material.SetFloat("_FresnelPower", 1.7f);
            material.SetFloat("_Pulse", 1.1f);
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        static void ApplyPlantClay(
            Material material,
            Color baseColor,
            Color rimColor,
            Color sssColor,
            Color emission,
            float wrap,
            float sss,
            float rimStrength,
            Texture2D albedo,
            Vector2 tiling)
        {
            if (material == null)
            {
                return;
            }

            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_RimColor", rimColor);
            material.SetColor("_SssColor", sssColor);
            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_Wrap", wrap);
            material.SetFloat("_SssStrength", sss);
            material.SetFloat("_RimPower", 2.7f);
            material.SetFloat("_RimStrength", rimStrength);
            material.SetFloat("_BumpScale", 0.12f);
            ApplyAlbedo(material, albedo, tiling);
        }

        static void ApplyAlbedo(Material material, Texture2D albedo, Vector2 tiling)
        {
            if (material == null || albedo == null)
            {
                return;
            }

            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
        }
    }
}

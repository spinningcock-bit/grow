using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Grow.Core
{
    /// <summary>
    /// Forces critical Resources / shaders / package types into the player build dependency graph
    /// so they cannot be stripped. Runs once before the first scene loads.
    /// </summary>
    public static class GrowBuildRetention
    {
        static readonly string[] MaterialResources =
        {
            "GrowMaterials/Lit",
            "GrowMaterials/Unlit",
            "GrowMaterials/ParticlesUnlit",
            "GrowMaterials/PlantClay",
            "GrowMaterials/RootClay",
            "GrowMaterials/Soil",
            "GrowMaterials/UndergroundSoil",
            "GrowMaterials/NutrientCrystal",
            "GrowMaterials/RootTipGlow",
        };

        static readonly string[] AudioResources =
        {
            "Audio/dig",
            "Audio/rustle",
            "Audio/thunder",
            "Audio/rain_loop",
            "Audio/bird_chirp",
            "Audio/lab_music",
            "Audio/garden_music",
            "Audio/nutrient_collect",
        };

        static readonly string[] ArtResources =
        {
            "GrowArt/Leaf",
            "GrowArt/RootSegment",
            "GrowArt/Seed",
            "GrowArt/Nutrient",
            "GrowArt/Ground",
            "GrowArt/WeedSprout",
            "GrowArt/PassiveFlower",
            "GrowArt/BushCluster",
            "GrowArt/CartoonTree",
            "GrowArt/FencePost",
            "GrowArt/FenceRail",
            "GrowArt/GrassTuft",
            "GrowArt/Mailbox",
            "GrowArt/NeighborHouse",
        };

        static readonly string[] TextureResources =
        {
            "GrowTextures/ground_cartoon",
        };

        static readonly string[] GrowShaderNames =
        {
            GrowShaderLibrary.PlantClayShaderName,
            GrowShaderLibrary.RootClayShaderName,
            GrowShaderLibrary.SoilShaderName,
            GrowShaderLibrary.UndergroundSoilShaderName,
            GrowShaderLibrary.NutrientCrystalShaderName,
            GrowShaderLibrary.RootTipGlowShaderName,
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Universal Render Pipeline/Particles/Unlit",
            "Sprites/Default",
            "UI/Default",
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RetainCriticalAssets()
        {
            // Touch every Resources asset Grow loads by path.
            RetainMaterials();
            RetainAudio();
            RetainArt();
            RetainTextures();
            RetainShaders();
            RetainPackageTypes();
            GrowTextureLibrary.EnsureBuilt();
            GrowStylizedMaterials.WarmCache();
        }

        static void RetainMaterials()
        {
            for (int i = 0; i < MaterialResources.Length; i++)
            {
                Material mat = Resources.Load<Material>(MaterialResources[i]);
                if (mat == null)
                {
                    Debug.LogWarning($"[Grow:Build] Missing Resources/{MaterialResources[i]}.mat — run Grow/Ensure Build Materials.");
                    continue;
                }

                // Keep material + its shader alive for the session.
                if (mat.shader != null)
                {
                    _ = mat.shader.name;
                }
            }
        }

        static void RetainAudio()
        {
            for (int i = 0; i < AudioResources.Length; i++)
            {
                _ = Resources.Load<AudioClip>(AudioResources[i]);
            }
        }

        static void RetainArt()
        {
            for (int i = 0; i < ArtResources.Length; i++)
            {
                _ = Resources.Load<GameObject>(ArtResources[i]);
            }

            // Touch mesh accessors so FBX meshes stay linked.
            _ = GrowArtLibrary.LeafMesh;
            _ = GrowArtLibrary.RootSegmentMesh;
            _ = GrowArtLibrary.SeedMesh;
            _ = GrowArtLibrary.NutrientMesh;
            _ = GrowArtLibrary.GroundMesh;
        }

        static void RetainTextures()
        {
            for (int i = 0; i < TextureResources.Length; i++)
            {
                _ = Resources.Load<Texture2D>(TextureResources[i]);
            }
        }

        // Keep probes rooted so they are not GC'd mid-session after warm-up.
        static Material[] shaderProbes;

        static void RetainShaders()
        {
            shaderProbes = new Material[GrowShaderNames.Length];
            for (int i = 0; i < GrowShaderNames.Length; i++)
            {
                Shader shader = Shader.Find(GrowShaderNames[i]);
                if (shader == null)
                {
                    // Non-fatal — Resources materials above are the real guarantee for Grow/* shaders.
                    continue;
                }

                shaderProbes[i] = new Material(shader) { name = $"GrowRetain_{shader.name}" };
                shaderProbes[i].hideFlags = HideFlags.HideAndDontSave;
            }
        }

        static void RetainPackageTypes()
        {
            // URP volume components are created via profile.Add<T>() at runtime — keep the types.
            VolumeProfile probe = ScriptableObject.CreateInstance<VolumeProfile>();
            probe.hideFlags = HideFlags.HideAndDontSave;
            _ = probe.Add<Bloom>(true);
            _ = probe.Add<ColorAdjustments>(true);
            _ = probe.Add<Vignette>(true);
            _ = probe.Add<Tonemapping>(true);
            _ = probe.Add<WhiteBalance>(true);
            Object.Destroy(probe);

            // Font used by all runtime UI.
            _ = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Used by Grow/Validate Build Retention in the editor.</summary>
        public static string[] GetExpectedMaterialPaths() => MaterialResources;

        public static string[] GetExpectedAudioPaths() => AudioResources;

        public static string[] GetExpectedArtPaths() => ArtResources;

        public static string[] GetExpectedShaderNames() => GrowShaderNames;
    }
}

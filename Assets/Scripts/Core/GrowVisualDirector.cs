using Grow.Plant;
using Grow.Roots;
using Grow.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Core
{
    /// <summary>
    /// Applies concept-art visual polish at runtime: materials, lighting, post-FX, scene refresh.
    /// Target look: soft clay garden above, glowing root cavern below.
    /// </summary>
    [DefaultExecutionOrder(-120)]
    public class GrowVisualDirector : MonoBehaviour
    {
        [SerializeField] bool applyOnAwake = true;
        [SerializeField] Color ambientSurface = new(0.42f, 0.48f, 0.52f);
        [SerializeField] Color ambientUnderground = new(0.28f, 0.22f, 0.18f);

        public static GrowVisualDirector Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            if (GetComponent<GrowPostFxController>() == null)
            {
                gameObject.AddComponent<GrowPostFxController>();
            }

            if (applyOnAwake)
            {
                ApplyVisualPack();
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ApplyVisualPack()
        {
            // Force fresh templates so concept palette reloads after code changes.
            GrowArtLibrary.Reload();
            GrowTextureLibrary.Reload();
            GrowStylizedMaterials.InvalidateCache();
            GrowStylizedMaterials.WarmCache();
            // Stem materials pick up the rebuilt sunflower-stalk texture.
            ApplyAmbient();
            RefreshWorldMaterials();
            RefreshPlantMaterials();
            RefreshNutrientMaterials();

            if (GrowArtLibrary.HasBlenderArt)
            {
                Debug.Log("[Grow:Art] Concept visual pack applied (materials + post-FX).");
            }
            else
            {
                Debug.Log("[Grow:Art] Concept visual pack applied (procedural materials + post-FX).");
            }
        }

        void ApplyAmbient()
        {
            // Flat ambient — more predictable soil lighting (less crushed blacks underground).
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientSurface;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.35f;
        }

        void RefreshWorldMaterials()
        {
            WorldSurfaceVisuals surface = FindFirstObjectByType<WorldSurfaceVisuals>();
            if (surface != null)
            {
                surface.ApplyStylizedMaterials();
                return;
            }

            GrowGroundVisuals.ApplyToScene();
            ApplyMaterialToObject("Ground", GrowStylizedMaterials.Ground);
            ApplyMaterialToObject("UndergroundSoil", GrowStylizedMaterials.Underground);
        }

        void RefreshPlantMaterials()
        {
            Material stemMaterial = GrowStylizedMaterials.Stem;
            Material rootMaterial = GrowStylizedMaterials.Root;

            StemGrowth[] stems = FindObjectsByType<StemGrowth>(FindObjectsSortMode.None);
            for (int i = 0; i < stems.Length; i++)
            {
                StemGrowth stem = stems[i];
                if (stem == null)
                {
                    continue;
                }

                StemTubeVisual tube = stem.GetComponent<StemTubeVisual>();
                if (tube == null)
                {
                    tube = stem.gameObject.AddComponent<StemTubeVisual>();
                }

                tube.EnsureConfigured(stemMaterial);
                LineRenderer line = stem.GetComponent<LineRenderer>();
                if (line != null)
                {
                    StemLineVisual.ApplyStemLineMaterial(line);
                }
            }

            LateralStemLine[] laterals = FindObjectsByType<LateralStemLine>(FindObjectsSortMode.None);
            for (int i = 0; i < laterals.Length; i++)
            {
                LateralStemLine lateral = laterals[i];
                if (lateral == null)
                {
                    continue;
                }

                StemTubeVisual tube = lateral.GetComponent<StemTubeVisual>();
                if (tube == null)
                {
                    tube = lateral.gameObject.AddComponent<StemTubeVisual>();
                }

                tube.EnsureConfigured(stemMaterial);
            }

            RootNetwork[] networks = FindObjectsByType<RootNetwork>(FindObjectsSortMode.None);
            for (int i = 0; i < networks.Length; i++)
            {
                networks[i]?.ApplyStylizedRootMaterial(rootMaterial);
            }
        }

        void RefreshNutrientMaterials()
        {
            NutrientNode[] nodes = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
            Material nutrientMaterial = GrowStylizedMaterials.Nutrient;
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i]?.ApplyStylizedMaterial(nutrientMaterial);
            }
        }

        static void ApplyMaterialToObject(string objectName, Material material)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null || material == null)
            {
                return;
            }

            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
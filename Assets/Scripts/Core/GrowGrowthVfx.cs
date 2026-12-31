using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Lightweight growth juice: dirt puffs when roots dig, sparkles on nutrient pickup.
    /// Built at runtime so no particle prefabs are required.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class GrowGrowthVfx : MonoBehaviour
    {
        [SerializeField] float digCooldown = 0.12f;
        [SerializeField] int digBurstCount = 6;
        [SerializeField] int nutrientBurstCount = 18;

        ParticleSystem digDust;
        ParticleSystem nutrientSpark;

        public static GrowGrowthVfx Instance { get; private set; }

        /// <summary>Per-root dig spacing so branched tips each get dust, not just the first tip.</summary>
        public float DigCooldown => digCooldown;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            EnsureSystems();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayDig(Vector3 worldPosition, Vector3 growDirection)
        {
            EnsureSystems();
            if (digDust == null)
            {
                return;
            }

            digDust.transform.position = worldPosition;
            if (growDirection.sqrMagnitude > 0.0001f)
            {
                digDust.transform.rotation = Quaternion.LookRotation(growDirection.normalized);
            }

            digDust.Emit(digBurstCount);
        }

        public void PlayNutrientCollect(Vector3 worldPosition, Color tint)
        {
            EnsureSystems();
            if (nutrientSpark == null)
            {
                return;
            }

            var main = nutrientSpark.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                Color.Lerp(tint, Color.white, 0.35f),
                tint);

            nutrientSpark.transform.position = worldPosition;
            nutrientSpark.Emit(nutrientBurstCount);
        }

        void EnsureSystems()
        {
            if (digDust == null)
            {
                digDust = CreateDigDustSystem();
            }

            if (nutrientSpark == null)
            {
                nutrientSpark = CreateNutrientSparkSystem();
            }
        }

        ParticleSystem CreateDigDustSystem()
        {
            GameObject go = new("Vfx_RootDigDust");
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            // Light tan dust so it reads against dark brown soil.
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.82f, 0.68f, 0.48f, 0.95f),
                new Color(0.95f, 0.86f, 0.68f, 0.75f));
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.05f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fade = new();
            fade.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.92f, 0.8f, 0.58f), 0f),
                    new GradientColorKey(new Color(0.72f, 0.58f, 0.4f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = fade;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));

            ApplyParticleMaterial(ps, new Color(0.9f, 0.78f, 0.55f, 0.95f), "GrowDigDustMat");
            return ps;
        }

        ParticleSystem CreateNutrientSparkSystem()
        {
            GameObject go = new("Vfx_NutrientSpark");
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startColor = Color.white;
            main.gravityModifier = 0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fade = new();
            fade.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(1f, 0.9f, 0.5f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = fade;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            ApplyParticleMaterial(ps, new Color(1f, 0.95f, 0.7f, 1f), "GrowNutrientSparkMat");
            return ps;
        }

        static void ApplyParticleMaterial(ParticleSystem ps, Color color, string materialName)
        {
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer == null)
            {
                return;
            }

            Material material = GrowShaderLibrary.CreateParticlesUnlitMaterial(materialName);
            if (material == null)
            {
                material = GrowShaderLibrary.CreateUnlitMaterial(materialName);
            }

            if (material != null)
            {
                material.SetColor("_BaseColor", color);
                material.SetColor("_Color", color);
                renderer.sharedMaterial = material;
            }

            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }
    }
}

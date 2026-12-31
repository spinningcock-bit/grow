using Grow.Core;
using Grow.Plant;
using UnityEngine;

namespace Grow.World
{
    /// <summary>
    /// Sun-direction canopy shade: rivals and tall neighbors block light; growing taller escapes shade.
    /// </summary>
    [DefaultExecutionOrder(-44)]
    public class CanopyShadeSystem : MonoBehaviour
    {
        struct ShadeSource
        {
            public Vector3 BasePosition;
            public float CanopyHeight;
            public float CanopyRadius;
            public float Strength;
        }

        [SerializeField] float maxTotalShade = 0.58f;
        [SerializeField] float rivalShadeStrength = 1f;
        [SerializeField] float passiveFlowerShadeStrength = 0.38f;
        [SerializeField] float radiusPerHeight = 0.44f;
        [SerializeField] float baseCanopyRadius = 0.4f;
        [SerializeField] float escapeHeightBuffer = 0.3f;
        [SerializeField] float escapeHeightRange = 1.75f;
        [SerializeField] float directionalWeight = 0.78f;
        [SerializeField] float ambientOmnidirectional = 0.14f;
        [SerializeField] float shadeAvoidanceThreshold = 0.12f;
        [SerializeField] float shadeAvoidanceMaxBonus = 0.14f;

        readonly ShadeSource[] sources = new ShadeSource[16];
        int sourceCount;

        DayNightCycle dayNight;
        GardenPopulation gardenPopulation;

        public static CanopyShadeSystem Instance { get; private set; }

        public float AmbientRetention { get; private set; } = 1f;
        public float AverageShade01 { get; private set; }
        public float ShadeAvoidanceShootMultiplier { get; private set; } = 1f;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            dayNight = FindFirstObjectByType<DayNightCycle>();
            gardenPopulation = FindFirstObjectByType<GardenPopulation>();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Refresh()
        {
            PlantCore player = ResolvePrimaryPlayer();
            if (player == null)
            {
                AmbientRetention = 1f;
                AverageShade01 = 0f;
                ShadeAvoidanceShootMultiplier = 1f;
                return;
            }

            if (gardenPopulation == null)
            {
                gardenPopulation = FindFirstObjectByType<GardenPopulation>();
            }

            if (dayNight == null)
            {
                dayNight = FindFirstObjectByType<DayNightCycle>();
            }

            GatherSources();

            // Sample the focused plant (or primary) for HUD + sun floor.
            Vector3 playerBase = player.transform.position;
            float ambientShade = ComputeShadeAt(playerBase + Vector3.up * 0.25f, 0.25f);
            AmbientRetention = 1f - ambientShade;
            AverageShade01 = ambientShade;

            PlantShootGrowth shootGrowth = player.GetComponentInChildren<PlantShootGrowth>(true);
            if (shootGrowth != null && shootGrowth.MainStem != null)
            {
                StemGrowth mainStem = shootGrowth.MainStem;
                float mainShade = ComputeShadeAt(mainStem.GetTipWorldPosition(), mainStem.CurrentHeight);
                AverageShade01 = Mathf.Clamp01((ambientShade + mainShade) * 0.5f);
            }

            if (AverageShade01 > shadeAvoidanceThreshold)
            {
                float t = Mathf.InverseLerp(shadeAvoidanceThreshold, maxTotalShade, AverageShade01);
                ShadeAvoidanceShootMultiplier = 1f + t * shadeAvoidanceMaxBonus;
            }
            else
            {
                ShadeAvoidanceShootMultiplier = 1f;
            }
        }

        public float ComputeShadeAt(Vector3 sampleWorldPosition, float sampleHeight)
        {
            if (sourceCount == 0 || dayNight == null || dayNight.SunElevation01 < 0.04f)
            {
                return 0f;
            }

            float total = 0f;
            Vector3 lightDir = dayNight.GetSunlightDirection(sampleWorldPosition);
            Vector3 lightFlat = new Vector3(lightDir.x, 0f, lightDir.z);
            if (lightFlat.sqrMagnitude < 0.0001f)
            {
                lightFlat = Vector3.forward;
            }
            else
            {
                lightFlat.Normalize();
            }

            for (int i = 0; i < sourceCount; i++)
            {
                ShadeSource source = sources[i];
                if (source.Strength <= 0f || source.CanopyHeight < 0.2f)
                {
                    continue;
                }

                Vector3 toCaster = source.BasePosition - sampleWorldPosition;
                Vector3 toCasterFlat = new Vector3(toCaster.x, 0f, toCaster.z);
                float horizontalDistance = toCasterFlat.magnitude;
                float canopyRadius = source.CanopyRadius + source.CanopyHeight * radiusPerHeight * 0.15f;

                if (horizontalDistance > canopyRadius * 1.35f)
                {
                    continue;
                }

                float footprint = 1f - Mathf.Clamp01(horizontalDistance / Mathf.Max(0.2f, canopyRadius));
                footprint *= footprint;

                float directional = ambientOmnidirectional;
                if (toCasterFlat.sqrMagnitude > 0.0004f)
                {
                    float sunward = Vector3.Dot(toCasterFlat.normalized, lightFlat);
                    directional = Mathf.Lerp(ambientOmnidirectional, 1f, Mathf.Clamp01(sunward) * directionalWeight);
                }

                float canopyTop = source.CanopyHeight;
                float heightDelta = sampleHeight - canopyTop;
                float escape = heightDelta > escapeHeightBuffer
                    ? Mathf.Clamp01((heightDelta - escapeHeightBuffer) / escapeHeightRange)
                    : 0f;

                float heightFactor = Mathf.Clamp01(source.CanopyHeight / 3.5f);
                float contribution = footprint * directional * (1f - escape) * heightFactor * source.Strength;
                total += contribution;
            }

            return Mathf.Clamp(total, 0f, maxTotalShade);
        }

        static PlantCore ResolvePrimaryPlayer()
        {
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            PlantCore player = registry != null ? registry.ActivePlant : null;
            if (player != null && player.isActiveAndEnabled && player.IsPlayer)
            {
                return player;
            }

            player = registry != null ? registry.GetPrimaryPlant() : null;
            if (player != null)
            {
                return player;
            }

            player = PlantCore.Player;
            if (player != null && player.isActiveAndEnabled && player.IsPlayer)
            {
                return player;
            }

            return null;
        }

        void GatherSources()
        {
            sourceCount = 0;
            if (gardenPopulation == null)
            {
                return;
            }

            for (int i = 0; i < gardenPopulation.Rivals.Count && sourceCount < sources.Length; i++)
            {
                PlantCore rival = gardenPopulation.Rivals[i];
                if (rival == null || !rival.isActiveAndEnabled)
                {
                    continue;
                }

                float height = 0f;
                RivalAboveGroundGrowth above = rival.GetComponentInChildren<RivalAboveGroundGrowth>(true);
                if (above != null)
                {
                    height = above.CanopyHeight;
                }
                else if (rival.Stem != null)
                {
                    height = rival.Stem.CurrentHeight;
                }

                if (height < 0.35f)
                {
                    continue;
                }

                sources[sourceCount++] = new ShadeSource
                {
                    BasePosition = rival.transform.position,
                    CanopyHeight = height,
                    CanopyRadius = baseCanopyRadius + height * radiusPerHeight,
                    Strength = rivalShadeStrength,
                };
            }

            // Other player plants can cast shade on each other in a crowded garden.
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            PlantCore focused = registry != null ? registry.ActivePlant : ResolvePrimaryPlayer();
            if (registry != null)
            {
                for (int i = 0; i < registry.Plants.Count && sourceCount < sources.Length; i++)
                {
                    PlantCore other = registry.Plants[i];
                    if (other == null || other == focused || !other.isActiveAndEnabled)
                    {
                        continue;
                    }

                    float height = 0f;
                    PlantShootGrowth shoots = other.GetComponentInChildren<PlantShootGrowth>(true);
                    if (shoots?.MainStem != null)
                    {
                        height = shoots.MainStem.CurrentHeight;
                    }
                    else if (other.Stem != null)
                    {
                        height = other.Stem.CurrentHeight;
                    }

                    if (height < 0.55f)
                    {
                        continue;
                    }

                    sources[sourceCount++] = new ShadeSource
                    {
                        BasePosition = other.transform.position,
                        CanopyHeight = height,
                        CanopyRadius = baseCanopyRadius + height * radiusPerHeight,
                        Strength = rivalShadeStrength * 0.85f,
                    };
                }
            }

            for (int i = 0; i < gardenPopulation.PassiveFlowers.Count && sourceCount < sources.Length; i++)
            {
                PassiveGardenFlower flower = gardenPopulation.PassiveFlowers[i];
                if (flower == null || !flower.isActiveAndEnabled)
                {
                    continue;
                }

                float height = flower.CanopyHeight;
                if (height < 0.5f)
                {
                    continue;
                }

                sources[sourceCount++] = new ShadeSource
                {
                    BasePosition = flower.transform.position,
                    CanopyHeight = height,
                    CanopyRadius = flower.CanopyRadius,
                    Strength = passiveFlowerShadeStrength,
                };
            }
        }

        /// <summary>Shade 0–1 at a specific player plant (for per-plant HUD).</summary>
        public float GetShadeForPlant(PlantCore plant)
        {
            if (plant == null)
            {
                return AverageShade01;
            }

            GatherSources();
            Vector3 basePos = plant.transform.position;
            float ambient = ComputeShadeAt(basePos + Vector3.up * 0.25f, 0.25f);
            PlantShootGrowth shoots = plant.GetComponentInChildren<PlantShootGrowth>(true);
            if (shoots?.MainStem != null)
            {
                float tipShade = ComputeShadeAt(shoots.MainStem.GetTipWorldPosition(), shoots.MainStem.CurrentHeight);
                return Mathf.Clamp01((ambient + tipShade) * 0.5f);
            }

            return ambient;
        }
    }
}
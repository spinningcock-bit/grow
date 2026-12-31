using Grow.Plant;
using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Core
{
    [DefaultExecutionOrder(-45)]
    public class PlantGrowthSystems : MonoBehaviour
    {
        [SerializeField] PlantCore plant;
        [SerializeField] float waterPerActiveTip = 0.2f;
        [SerializeField] float waterPerRootLength = 0.028f;
        [SerializeField] float maxRootWaterUptake = 2.6f;
        [SerializeField] float biomassPerRootLength = 0.11f;
        [SerializeField] float biomassPerRootTip = 0.62f;
        [SerializeField] float biomassPerGrowingShoot = 0.85f;
        [SerializeField] float biomassPerStemHeight = 0.24f;
        [SerializeField] float biomassDrainScale = 0.62f;
        GrowthResourceManager resources;
        EnvironmentController environment;
        DayNightCycle dayNight;
        CanopyShadeSystem canopyShade;

        void Awake()
        {
            resources = GetComponent<GrowthResourceManager>();
            if (resources == null)
            {
                resources = FindFirstObjectByType<GrowthResourceManager>();
            }

            environment = FindFirstObjectByType<EnvironmentController>();
            dayNight = FindFirstObjectByType<DayNightCycle>();
            canopyShade = FindFirstObjectByType<CanopyShadeSystem>();
            ResolveBootstrapPlant();
        }

        void Update()
        {
            if (resources == null)
            {
                return;
            }

            PlantCore primaryPlant = ResolvePrimaryPlant();
            bool hasLivingPlayer = primaryPlant != null && primaryPlant.isActiveAndEnabled && primaryPlant.IsPlayer;
            if (!hasLivingPlayer)
            {
                resources.SetRootWaterUptake(0f);
                resources.SetLeafSunlightHarvest(0f);
                resources.SetAmbientSunlightRetention(1f);
                resources.SetShadeAvoidanceShootMultiplier(1f);
                resources.SetBiomassDrainMultiplier(1f);
                resources.UpdateGrowthDrainEstimate(0, 0);
                return;
            }

            if (canopyShade == null)
            {
                canopyShade = CanopyShadeSystem.Instance != null
                    ? CanopyShadeSystem.Instance
                    : FindFirstObjectByType<CanopyShadeSystem>();
            }

            float shadeForFloor = 0f;
            if (canopyShade != null)
            {
                canopyShade.Refresh();
                resources.SetAmbientSunlightRetention(canopyShade.AmbientRetention);
                resources.SetShadeAvoidanceShootMultiplier(canopyShade.ShadeAvoidanceShootMultiplier);
                shadeForFloor = canopyShade.AverageShade01;
                GrowRunController.Instance?.NotifyShadePressure(shadeForFloor);
            }
            else
            {
                resources.SetAmbientSunlightRetention(1f);
                resources.SetShadeAvoidanceShootMultiplier(1f);
            }

            // Night flag for sun floor (30–50% band); shade can still push lower.
            bool night = dayNight != null && dayNight.SunElevation01 < 0.12f;
            resources.SetSunlightEnvironment(night, shadeForFloor);

            PublishLeafSunlightHarvest(primaryPlant);

            int totalRootTips = 0;
            float totalUptake = 0f;
            float totalBiomass = 0f;
            int totalGrowingShoots = 0;
            int plantCount = 0;
            AccumulatePlayerPlants(
                primaryPlant,
                ref totalRootTips,
                ref totalUptake,
                ref totalBiomass,
                ref totalGrowingShoots,
                ref plantCount);

            plantCount = Mathf.Max(1, plantCount);

            // Shared garden pool: drain like an average plant (plus a soft multi-plant tax),
            // so 10 plants don't 10× melt sun/water/nutrients.
            float avgTips = totalRootTips / (float)plantCount;
            float avgShoots = totalGrowingShoots / (float)plantCount;
            float avgBiomass = totalBiomass / plantCount;
            float multiTax = 1f + Mathf.Max(0, plantCount - 1) * 0.08f;

            totalUptake = Mathf.Min(maxRootWaterUptake, totalUptake);
            resources.SetRootWaterUptake(totalUptake);
            resources.SetBiomassDrainMultiplier(1f + avgBiomass * biomassDrainScale * multiTax);
            resources.UpdateGrowthDrainEstimate(
                Mathf.Max(1, Mathf.RoundToInt(avgTips * multiTax)),
                Mathf.Max(0, Mathf.RoundToInt(avgShoots * multiTax)));
        }

        void ResolveBootstrapPlant()
        {
            if (plant != null && plant.IsPlayer)
            {
                return;
            }

            plant = PlantCore.Player;
        }

        PlantCore ResolvePrimaryPlant()
        {
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry != null)
            {
                PlantCore registered = registry.GetPrimaryPlant();
                if (registered != null)
                {
                    plant = registered;
                    return registered;
                }
            }

            if (PlantCore.Player != null && PlantCore.Player.isActiveAndEnabled && PlantCore.Player.IsPlayer)
            {
                plant = PlantCore.Player;
                return PlantCore.Player;
            }

            if (plant != null && plant.isActiveAndEnabled && plant.IsPlayer)
            {
                return plant;
            }

            PlantCore[] candidates = FindObjectsByType<PlantCore>(FindObjectsSortMode.None);
            for (int i = 0; i < candidates.Length; i++)
            {
                PlantCore candidate = candidates[i];
                if (candidate != null && candidate.isActiveAndEnabled && candidate.IsPlayer)
                {
                    plant = candidate;
                    return candidate;
                }
            }

            return null;
        }

        void PublishLeafSunlightHarvest(PlantCore primaryPlant)
        {
            float windFactor = environment != null ? environment.WindFactor : 0.35f;
            float weatherFactor = environment != null ? environment.SunlightWeatherFactor : 0.65f;
            float dayFactor = dayNight != null ? dayNight.SunElevation01 : 1f;
            float totalHarvest = 0f;

            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry != null && registry.Plants.Count > 0)
            {
                for (int i = 0; i < registry.Plants.Count; i++)
                {
                    totalHarvest += ComputePlantSunlightHarvest(registry.Plants[i], windFactor, weatherFactor, dayFactor);
                }
            }
            else
            {
                totalHarvest = ComputePlantSunlightHarvest(primaryPlant, windFactor, weatherFactor, dayFactor);
            }

            resources.SetLeafSunlightHarvest(totalHarvest);
        }

        void AccumulatePlayerPlants(
            PlantCore fallbackPlant,
            ref int totalRootTips,
            ref float totalUptake,
            ref float totalBiomass,
            ref int totalGrowingShoots,
            ref int plantCount)
        {
            bool counted = false;
            PlayerPlantRegistry registry = PlayerPlantRegistry.Instance;
            if (registry != null && registry.Plants.Count > 0)
            {
                for (int i = 0; i < registry.Plants.Count; i++)
                {
                    PlantCore playerPlant = registry.Plants[i];
                    if (playerPlant == null || !playerPlant.isActiveAndEnabled || !playerPlant.IsPlayer)
                    {
                        continue;
                    }

                    AccumulatePlant(playerPlant, ref totalRootTips, ref totalUptake, ref totalBiomass, ref totalGrowingShoots);
                    plantCount++;
                    counted = true;
                }
            }

            if (!counted && fallbackPlant != null && fallbackPlant.isActiveAndEnabled && fallbackPlant.IsPlayer)
            {
                AccumulatePlant(fallbackPlant, ref totalRootTips, ref totalUptake, ref totalBiomass, ref totalGrowingShoots);
                plantCount = 1;
            }
        }

        static float ComputePlantSunlightHarvest(
            PlantCore playerPlant,
            float windFactor,
            float weatherFactor,
            float dayFactor)
        {
            if (playerPlant == null || !playerPlant.isActiveAndEnabled || !playerPlant.IsPlayer)
            {
                return 0f;
            }

            PlantShootGrowth shootGrowth = playerPlant.GetComponentInChildren<PlantShootGrowth>(true);
            return shootGrowth != null
                ? shootGrowth.ComputeLeafSunlightHarvest(windFactor, weatherFactor, dayFactor)
                : 0f;
        }

        void AccumulatePlant(
            PlantCore plantCore,
            ref int totalRootTips,
            ref float totalUptake,
            ref float totalBiomass,
            ref int totalGrowingShoots)
        {
            RootNetwork roots = plantCore.RootNetwork;
            if (roots == null)
            {
                return;
            }

            int activeTips = roots.ActiveBranchCount;
            totalRootTips += activeTips;
            totalUptake += activeTips * waterPerActiveTip + roots.TotalRootLength * waterPerRootLength;

            PlantShootGrowth shootGrowth = plantCore.GetComponentInChildren<PlantShootGrowth>(true);
            StemGrowth mainStem = shootGrowth != null ? shootGrowth.MainStem : plantCore.Stem;

            if (plantCore.IsPlayer && shootGrowth != null)
            {
                totalGrowingShoots += shootGrowth.GrowingShootCount;
            }

            float rootMass = roots.TotalRootLength * biomassPerRootLength + activeTips * biomassPerRootTip;
            float shootMass = 0f;
            if (plantCore.IsPlayer && shootGrowth != null)
            {
                shootMass += shootGrowth.GrowingShootCount * biomassPerGrowingShoot;
            }

            if (mainStem != null)
            {
                shootMass += mainStem.CurrentHeight * biomassPerStemHeight;
            }

            totalBiomass += rootMass + shootMass;
        }
    }
}
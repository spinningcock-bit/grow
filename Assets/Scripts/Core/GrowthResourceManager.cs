using System;
using Grow.Plant;
using UnityEngine;

namespace Grow.Core
{
    [DefaultExecutionOrder(-50)]
    public class GrowthResourceManager : MonoBehaviour
    {
        public static GrowthResourceManager Instance { get; private set; }

        [Header("Caps")]
        [SerializeField] float maxSunlight = 100f;
        [SerializeField] float maxWater = 100f;
        [SerializeField] float maxNutrients = 100f;

        [Header("Starting levels (0-1)")]
        [SerializeField] float startSunlight = 0.5f;
        [SerializeField] float startWater = 0.72f;
        [SerializeField] float startNutrients = 0.65f;
        [SerializeField] float rainyStartWater = 1f;
        [SerializeField] Vector2 openingSunlightRange = new(0.4f, 0.6f);
        [SerializeField] Vector2 openingNutrientsRange = new(0.6f, 0.78f);
        [SerializeField] Vector2 openingDryWaterRange = new(0.65f, 0.8f);

        [Header("Growth")]
        [SerializeField] float baseRootGrowthSpeed = 0.082f;
        [SerializeField] float aboveGroundGrowthScale = 0.38f;
        [SerializeField] float rootGrowthScale = 0.92f;
        [SerializeField] float minGrowthFactor = 0.18f;
        [SerializeField] float lowNutrientGrowthFloor = 0.38f;
        [SerializeField] float rootSunCostPerSecond = 0.038f;
        [SerializeField] float rootWaterCostPerSecond = 0.048f;
        // Higher nutrient burn to match denser gem fields.
        [SerializeField] float rootNutrientCostPerSecond = 0.052f;
        [SerializeField] float shootSunCostPerSecond = 0.034f;
        [SerializeField] float shootWaterCostPerSecond = 0.042f;
        [SerializeField] float shootNutrientCostPerSecond = 0.042f;
        [SerializeField] float earlyShootDrainMultiplier = 1.22f;
        [SerializeField, Range(0.1f, 1f)] float passiveDrainScale = 0.42f;
        [SerializeField] float growthReserveFloor = 5f;

        [Header("Sunlight floor (never fully dark without heavy shade)")]
        [SerializeField, Range(0f, 1f)] float daylightSunFloor = 0.25f;
        [SerializeField, Range(0f, 1f)] float nightSunFloor = 0.38f;
        [SerializeField, Range(0f, 1f)] float heavyShadeSunFloor = 0.06f;

        [Header("Branching")]
        [SerializeField] float branchNutrientCost = 26f;
        [SerializeField] float branchSunlightCost = 8f;
        [SerializeField] float branchWaterCost = 10f;
        [Header("Flowering / seeding")]
        [SerializeField] float seedSunlightCost = 12f;
        [SerializeField] float seedWaterCost = 8f;
        [SerializeField] float seedNutrientCost = 28f;

        [Header("Shoot branching (apical dominance)")]
        [SerializeField] float shootBranchNutrientCost = 30f;
        [SerializeField] float shootBranchSunlightCost = 12f;
        [SerializeField] float shootBranchWaterCost = 14f;
        [SerializeField] float secondaryShootBranchCostScale = 1.45f;

        [Header("Testing")]
        [SerializeField] bool testingFastGrowth;
        [SerializeField] float testingRootGrowthSpeed = 0.1f;
        [SerializeField] bool testingFreeGrowthCost;

        float waterRegenBonus;
        float soilMoistureRate;
        float rootWaterUptake;
        float leafSunlightHarvest;
        float ambientSunlightIncome;
        float windFactor;
        float biomassDrainMultiplier = 1f;
        float ambientSunlightRetention = 1f;
        float shadeAvoidanceShootMultiplier = 1f;
        float earlyShootPhase;
        int activeRootTipCount;
        int activeGrowingShootCount;
        float estimatedRootDrainPerSecond;
        float estimatedShootDrainPerSecond;
        FlowerSpeciesDefinition activeSpecies;
        float nutrientMismatchUntil;
        float nutrientMismatchGrowthScale = 1f;
        float vitalityGrowthScale = 1f;
        float canopyShade01;
        bool isNightTime;

        public float Sunlight { get; private set; }
        public FlowerSpeciesDefinition ActiveSpecies => activeSpecies;
        public bool IsNutrientMismatchActive => Time.time < nutrientMismatchUntil;
        public float NutrientMismatchSecondsRemaining =>
            IsNutrientMismatchActive ? Mathf.Max(0f, nutrientMismatchUntil - Time.time) : 0f;
        public float Water { get; private set; }
        public float Nutrients { get; private set; }
        public bool TestingFastGrowth => testingFastGrowth;

        public float MaxSunlight => maxSunlight;
        public float MaxWater => maxWater;
        public float MaxNutrients => maxNutrients;

        public float AmbientSunlightIncome => ambientSunlightIncome;
        public float SunlightIncomeRate => leafSunlightHarvest + ambientSunlightIncome * ambientSunlightRetention;
        public float ShadeAvoidanceShootMultiplier => shadeAvoidanceShootMultiplier;
        public float SoilMoistureRate => soilMoistureRate;
        public float WaterRegenBonus => waterRegenBonus;
        public float WaterIncomeRate => soilMoistureRate + waterRegenBonus + rootWaterUptake;
        public float NutrientIncomeRate => 0f;
        public float LeafSunlightHarvest => leafSunlightHarvest;
        public float RootWaterUptake => rootWaterUptake;
        public int ActiveRootTipCount => activeRootTipCount;
        public int ActiveGrowingShootCount => activeGrowingShootCount;
        public float RootDrainPerSecond => estimatedRootDrainPerSecond;
        public float ShootDrainPerSecond => estimatedShootDrainPerSecond;
        public float BiomassDrainMultiplier => biomassDrainMultiplier;

        public float SunlightDrainPerSecond => ComputePassiveSunDrainPerSecond() * PassiveDrainScale;

        public float WaterDrainPerSecond => ComputePassiveWaterDrainPerSecond() * PassiveDrainScale;

        public float NutrientDrainPerSecond => ComputePassiveNutrientDrainPerSecond() * PassiveDrainScale;

        float PassiveDrainScale => passiveDrainScale * Mathf.Max(1f, biomassDrainMultiplier);

        public float SunlightNetRate => SunlightIncomeRate - SunlightDrainPerSecond;
        public float WaterNetRate => WaterIncomeRate - WaterDrainPerSecond;
        public float NutrientNetRate => NutrientIncomeRate - NutrientDrainPerSecond;

        public event Action ResourcesChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ApplyOpeningLevels(raining: false, randomize: false);
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (testingFastGrowth && testingFreeGrowthCost)
            {
                Sunlight = Mathf.Min(maxSunlight, Sunlight + SunlightIncomeRate * dt);
                Water = Mathf.Min(maxWater, Water + WaterIncomeRate * dt);
                ResourcesChanged?.Invoke();
                return;
            }

            Sunlight = Mathf.Clamp(
                Sunlight + SunlightIncomeRate * dt - SunlightDrainPerSecond * dt,
                0f,
                maxSunlight);
            // Soft floor: night holds ~38%, day ~25%; heavy canopy shade can push lower.
            float sunFloor = GetSunlightFloor01() * maxSunlight;
            if (Sunlight < sunFloor)
            {
                Sunlight = sunFloor;
            }

            Water = Mathf.Clamp(
                Water + WaterIncomeRate * dt - WaterDrainPerSecond * dt,
                0f,
                maxWater);
            Nutrients = Mathf.Clamp(
                Nutrients - NutrientDrainPerSecond * dt,
                0f,
                maxNutrients);

            ResourcesChanged?.Invoke();
        }

        /// <summary>
        /// Minimum sunlight as 0–1. Night stays dim-but-usable; only heavy shade approaches zero.
        /// </summary>
        public float GetSunlightFloor01()
        {
            float baseFloor = isNightTime ? nightSunFloor : daylightSunFloor;
            // Shade 0 → base floor; shade 1 → heavyShadeSunFloor.
            return Mathf.Lerp(baseFloor, heavyShadeSunFloor, Mathf.Clamp01(canopyShade01));
        }

        public void SetSunlightEnvironment(bool night, float shade01)
        {
            isNightTime = night;
            canopyShade01 = Mathf.Clamp01(shade01);
        }

        public float CanopyShade01 => canopyShade01;
        public bool IsNightTime => isNightTime;

        float GetPassiveDrainFactor() => GetDrainFactor();

        float GetShootPassiveDrainMultiplier() =>
            Mathf.Lerp(earlyShootDrainMultiplier, 1f, earlyShootPhase);

        float ComputePassiveSunDrainPerSecond()
        {
            float factor = GetPassiveDrainFactor();
            float shootDrain = activeGrowingShootCount * shootSunCostPerSecond * GetShootPassiveDrainMultiplier();
            return factor * (activeRootTipCount * rootSunCostPerSecond + shootDrain);
        }

        float ComputePassiveWaterDrainPerSecond()
        {
            float factor = GetPassiveDrainFactor();
            float shootDrain = activeGrowingShootCount * shootWaterCostPerSecond * GetShootPassiveDrainMultiplier();
            return factor * (activeRootTipCount * rootWaterCostPerSecond + shootDrain);
        }

        float ComputePassiveNutrientDrainPerSecond()
        {
            float factor = GetPassiveDrainFactor();
            float shootDrain = activeGrowingShootCount * shootNutrientCostPerSecond * GetShootPassiveDrainMultiplier();
            return factor * (activeRootTipCount * rootNutrientCostPerSecond + shootDrain);
        }

        public void ApplyOpeningLevels(bool raining, bool randomize = true)
        {
            float sunlightNorm = randomize
                ? UnityEngine.Random.Range(openingSunlightRange.x, openingSunlightRange.y)
                : startSunlight;
            float nutrientsNorm = randomize
                ? UnityEngine.Random.Range(openingNutrientsRange.x, openingNutrientsRange.y)
                : startNutrients;
            float waterNorm = raining
                ? rainyStartWater
                : randomize
                    ? UnityEngine.Random.Range(openingDryWaterRange.x, openingDryWaterRange.y)
                    : startWater;

            Sunlight = maxSunlight * sunlightNorm;
            Nutrients = maxNutrients * nutrientsNorm;
            Water = maxWater * waterNorm;
            ResourcesChanged?.Invoke();
        }

        public void SetSoilMoistureRate(float perSecond)
        {
            soilMoistureRate = Mathf.Max(0f, perSecond);
        }

        public void SetWaterRegenBonus(float bonus)
        {
            waterRegenBonus = Mathf.Max(0f, bonus);
        }

        public void SetRootWaterUptake(float perSecond)
        {
            rootWaterUptake = Mathf.Max(0f, perSecond);
        }

        public void SetLeafSunlightHarvest(float perSecond)
        {
            leafSunlightHarvest = Mathf.Max(0f, perSecond);
        }

        public void SetAmbientSunlightIncome(float perSecond)
        {
            ambientSunlightIncome = Mathf.Max(0f, perSecond);
        }

        public void SetBiomassDrainMultiplier(float multiplier)
        {
            biomassDrainMultiplier = Mathf.Max(1f, multiplier);
        }

        public void SetAmbientSunlightRetention(float retainedFraction)
        {
            ambientSunlightRetention = Mathf.Clamp01(retainedFraction);
        }

        public void SetShadeAvoidanceShootMultiplier(float multiplier)
        {
            shadeAvoidanceShootMultiplier = Mathf.Max(1f, multiplier);
        }

        public void SetEarlyShootPhase(float phase01)
        {
            earlyShootPhase = Mathf.Clamp01(phase01);
        }

        public void SetActiveRootTipCount(int count)
        {
            activeRootTipCount = Mathf.Max(0, count);
        }

        public void UpdateGrowthDrainEstimate(int rootTips, int growingShoots = 0)
        {
            activeRootTipCount = Mathf.Max(0, rootTips);
            activeGrowingShootCount = Mathf.Max(0, growingShoots);

            if (testingFastGrowth && testingFreeGrowthCost)
            {
                estimatedRootDrainPerSecond = 0f;
                estimatedShootDrainPerSecond = 0f;
                return;
            }

            float factor = GetGrowthFactor();
            estimatedRootDrainPerSecond = activeRootTipCount
                * (rootSunCostPerSecond + rootWaterCostPerSecond + rootNutrientCostPerSecond)
                * factor;
            estimatedShootDrainPerSecond = activeGrowingShootCount
                * (shootSunCostPerSecond + shootWaterCostPerSecond + shootNutrientCostPerSecond)
                * factor;
        }

        float GetDrainFactor()
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return 0f;
            }

            return GetGrowthFactor();
        }

        public void SetWindFactor(float factor)
        {
            windFactor = Mathf.Clamp01(factor);
        }

        public float GetSunlightFactor() => Sunlight / maxSunlight;
        public float GetWaterFactor() => Water / maxWater;
        public float GetNutrientFactor() => Nutrients / maxNutrients;

        public void SetActiveSpecies(FlowerSpeciesDefinition species)
        {
            activeSpecies = species;
            nutrientMismatchUntil = 0f;
            nutrientMismatchGrowthScale = 1f;
            ResourcesChanged?.Invoke();
        }

        public float GetGrowthFactor()
        {
            float combined = GetSunlightFactor() * GetWaterFactor() * GetNutrientFactor();
            return Mathf.Max(minGrowthFactor, combined) * GetNutrientMismatchScale();
        }

        public float GetRootGrowthFactor()
        {
            float nutrientFactor = Mathf.Max(GetNutrientFactor(), lowNutrientGrowthFloor);
            float combined = GetSunlightFactor() * GetWaterFactor() * nutrientFactor;
            return Mathf.Max(minGrowthFactor, combined) * GetNutrientMismatchScale();
        }

        public float GetRootGrowthSpeed()
        {
            if (testingFastGrowth)
            {
                return Mathf.Max(0.05f, testingRootGrowthSpeed);
            }

            float speciesScale = activeSpecies != null ? activeSpecies.rootGrowthMultiplier : 1f;
            return baseRootGrowthSpeed * GetRootGrowthFactor() * speciesScale * rootGrowthScale * vitalityGrowthScale;
        }

        public float GetShootGrowthMultiplier()
        {
            float speciesScale = activeSpecies != null ? activeSpecies.shootGrowthMultiplier : 1f;
            return speciesScale * aboveGroundGrowthScale * vitalityGrowthScale;
        }

        /// <summary>0 = halted, 0.5 = half speed recovery, 1 = normal (from plant stress/vitality).</summary>
        public void SetVitalityGrowthScale(float scale)
        {
            vitalityGrowthScale = Mathf.Clamp(scale, 0f, 1.5f);
        }

        public float Sunlight01 => MaxSunlight > 0.01f ? Sunlight / MaxSunlight : 0f;
        public float Water01 => MaxWater > 0.01f ? Water / MaxWater : 0f;
        public float Nutrients01 => MaxNutrients > 0.01f ? Nutrients / MaxNutrients : 0f;

        float GetNutrientMismatchScale() =>
            Time.time < nutrientMismatchUntil ? nutrientMismatchGrowthScale : 1f;

        public float EstimateRootDrainPerSecond() => estimatedRootDrainPerSecond;

        public void AddNutrients(float amount)
        {
            AddNutrients(amount, NutrientType.Phosphorus);
        }

        public void AddNutrients(float amount, NutrientType type)
        {
            if (amount <= 0f)
            {
                return;
            }

            if (activeSpecies != null)
            {
                if (activeSpecies.IsBeneficial(type))
                {
                    amount *= activeSpecies.nutrientPickupBonus;
                }
                else if (activeSpecies.IsStagnating(type))
                {
                    amount *= activeSpecies.stagnatingNutrientAmountScale;
                    nutrientMismatchUntil = Time.time + activeSpecies.stagnatingNutrientStifleSeconds;
                    nutrientMismatchGrowthScale = activeSpecies.stagnatingNutrientGrowthScale;
                }
                else
                {
                    amount *= activeSpecies.neutralNutrientAmountScale;
                }
            }

            Nutrients = Mathf.Min(maxNutrients, Nutrients + amount);
            ResourcesChanged?.Invoke();
        }

        public void RestoreLevels(float sunlight, float water, float nutrients)
        {
            Sunlight = Mathf.Clamp(sunlight, 0f, maxSunlight);
            Water = Mathf.Clamp(water, 0f, maxWater);
            Nutrients = Mathf.Clamp(nutrients, 0f, maxNutrients);
            ResourcesChanged?.Invoke();
        }

        public bool TrySpendForGrowth(float growthSeconds)
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            return CanAffordOngoingGrowth(GetRootGrowthFactor());
        }

        public bool TrySpendForShootGrowth(float growthSeconds)
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            return CanAffordOngoingGrowth(GetGrowthFactor());
        }

        bool CanAffordOngoingGrowth(float growthFactor)
        {
            if (growthFactor < minGrowthFactor)
            {
                return false;
            }

            return Sunlight > growthReserveFloor
                && Water > growthReserveFloor
                && Nutrients > growthReserveFloor;
        }

        public bool TrySpendForBranch()
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            if (Sunlight < branchSunlightCost || Water < branchWaterCost || Nutrients < branchNutrientCost)
            {
                return false;
            }

            Sunlight -= branchSunlightCost;
            Water -= branchWaterCost;
            Nutrients -= branchNutrientCost;
            ResourcesChanged?.Invoke();
            return true;
        }

        public void RefundBranchCost()
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return;
            }

            Sunlight = Mathf.Min(maxSunlight, Sunlight + branchSunlightCost);
            Water = Mathf.Min(maxWater, Water + branchWaterCost);
            Nutrients = Mathf.Min(maxNutrients, Nutrients + branchNutrientCost);
            ResourcesChanged?.Invoke();
        }

        public bool CanAffordShootBranch(int branchDepth)
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            GetShootBranchCosts(branchDepth, out float sun, out float water, out float nutrients);
            return Sunlight >= sun && Water >= water && Nutrients >= nutrients;
        }

        public bool CanAffordSeeding()
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            return Sunlight >= seedSunlightCost
                && Water >= seedWaterCost
                && Nutrients >= seedNutrientCost;
        }

        public bool TrySpendForSeeding()
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            if (!CanAffordSeeding())
            {
                return false;
            }

            Sunlight -= seedSunlightCost;
            Water -= seedWaterCost;
            Nutrients -= seedNutrientCost;
            ResourcesChanged?.Invoke();
            return true;
        }

        public bool TrySpendForShootBranch(int branchDepth)
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return true;
            }

            GetShootBranchCosts(branchDepth, out float sun, out float water, out float nutrients);
            if (Sunlight < sun || Water < water || Nutrients < nutrients)
            {
                return false;
            }

            Sunlight -= sun;
            Water -= water;
            Nutrients -= nutrients;
            ResourcesChanged?.Invoke();
            return true;
        }

        public void RefundShootBranch(int branchDepth)
        {
            if (testingFastGrowth && testingFreeGrowthCost)
            {
                return;
            }

            GetShootBranchCosts(branchDepth, out float sun, out float water, out float nutrients);
            Sunlight = Mathf.Min(maxSunlight, Sunlight + sun);
            Water = Mathf.Min(maxWater, Water + water);
            Nutrients = Mathf.Min(maxNutrients, Nutrients + nutrients);
            ResourcesChanged?.Invoke();
        }

        void GetShootBranchCosts(int branchDepth, out float sun, out float water, out float nutrients)
        {
            float scale = branchDepth > 0 ? secondaryShootBranchCostScale : 1f;
            sun = shootBranchSunlightCost * scale;
            water = shootBranchWaterCost * scale;
            nutrients = shootBranchNutrientCost * scale;
        }
    }
}
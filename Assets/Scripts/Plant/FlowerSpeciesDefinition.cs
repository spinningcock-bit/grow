using System;
using UnityEngine;

namespace Grow.Plant
{
    [Serializable]
    public class FlowerSpeciesDefinition
    {
        public string id;
        public string displayName;
        public string tagline;
        public NutrientType beneficialNutrientA;
        public NutrientType beneficialNutrientB;
        public NutrientType stagnatingNutrient;

        public Color stemColor = new(0.28f, 0.48f, 0.22f);
        public Color flowerColor = new(0.95f, 0.82f, 0.2f);
        public Color seedTint = new(0.62f, 0.42f, 0.14f);

        public float rootGrowthMultiplier = 1f;
        public float shootGrowthMultiplier = 1f;
        public float maxStemHeight = 4f;

        public float nutrientPickupBonus = 1.35f;
        public float neutralNutrientAmountScale = 0.85f;
        public float stagnatingNutrientAmountScale = 0.35f;
        public float stagnatingNutrientStifleSeconds = 6f;
        public float stagnatingNutrientGrowthScale = 0.55f;

        public int seedsPerMainFlower = 2;
        public int seedsPerLateralFlower = 1;
        public float flowerSeedMultiplier = 1f;

        public bool IsBeneficial(NutrientType type) =>
            type == beneficialNutrientA || type == beneficialNutrientB;

        public bool IsStagnating(NutrientType type) =>
            type == stagnatingNutrient;
    }
}
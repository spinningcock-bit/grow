using System.Collections.Generic;
using UnityEngine;

namespace Grow.Plant
{
    public static class FlowerSpeciesRegistry
    {
        static readonly List<FlowerSpeciesDefinition> All = BuildSpecies();
        static readonly Dictionary<string, FlowerSpeciesDefinition> ById = BuildLookup(All);

        public static IReadOnlyList<FlowerSpeciesDefinition> Species => All;

        public static FlowerSpeciesDefinition GetById(string id)
        {
            if (!string.IsNullOrEmpty(id) && ById.TryGetValue(id, out FlowerSpeciesDefinition species))
            {
                return species;
            }

            return All[0];
        }

        static Dictionary<string, FlowerSpeciesDefinition> BuildLookup(List<FlowerSpeciesDefinition> species)
        {
            var lookup = new Dictionary<string, FlowerSpeciesDefinition>(species.Count);
            for (int i = 0; i < species.Count; i++)
            {
                FlowerSpeciesDefinition entry = species[i];
                lookup[entry.id] = entry;
            }

            return lookup;
        }

        static List<FlowerSpeciesDefinition> BuildSpecies()
        {
            return new List<FlowerSpeciesDefinition>
            {
                new()
                {
                    id = "sunflower",
                    displayName = "Sunflower",
                    tagline = "Tall bloom — Phosphorus & Potassium",
                    beneficialNutrientA = NutrientType.Phosphorus,
                    beneficialNutrientB = NutrientType.Potassium,
                    stagnatingNutrient = NutrientType.Nitrogen,
                    stemColor = new Color(0.3f, 0.5f, 0.2f),
                    flowerColor = new Color(0.98f, 0.82f, 0.12f),
                    seedTint = new Color(0.28f, 0.2f, 0.08f),
                    rootGrowthMultiplier = 0.85f,
                    shootGrowthMultiplier = 0.95f,
                    maxStemHeight = 5.2f,
                    // Keep seed yield low so satellite plant spam stays in check.
                    flowerSeedMultiplier = 1f
                },
                new()
                {
                    id = "delphinium",
                    displayName = "Delphinium",
                    tagline = "Skyward spires — Nitrogen & Phosphorus",
                    beneficialNutrientA = NutrientType.Nitrogen,
                    beneficialNutrientB = NutrientType.Phosphorus,
                    stagnatingNutrient = NutrientType.Potassium,
                    stemColor = new Color(0.22f, 0.42f, 0.34f),
                    flowerColor = new Color(0.34f, 0.48f, 0.95f),
                    seedTint = new Color(0.16f, 0.22f, 0.42f),
                    rootGrowthMultiplier = 1.2f,
                    shootGrowthMultiplier = 1f,
                    maxStemHeight = 4.8f,
                    flowerSeedMultiplier = 1f
                },
                new()
                {
                    id = "hollyhock",
                    displayName = "Hollyhock",
                    tagline = "Steady tower — Phosphorus & Potassium",
                    beneficialNutrientA = NutrientType.Phosphorus,
                    beneficialNutrientB = NutrientType.Potassium,
                    stagnatingNutrient = NutrientType.Nitrogen,
                    stemColor = new Color(0.34f, 0.46f, 0.24f),
                    flowerColor = new Color(0.92f, 0.42f, 0.58f),
                    seedTint = new Color(0.42f, 0.2f, 0.28f),
                    rootGrowthMultiplier = 1f,
                    shootGrowthMultiplier = 1f,
                    maxStemHeight = 4.5f,
                    flowerSeedMultiplier = 1f
                },
                new()
                {
                    id = "foxglove",
                    displayName = "Foxglove",
                    tagline = "Fast shoots — Nitrogen & Phosphorus",
                    beneficialNutrientA = NutrientType.Nitrogen,
                    beneficialNutrientB = NutrientType.Phosphorus,
                    stagnatingNutrient = NutrientType.Potassium,
                    stemColor = new Color(0.26f, 0.44f, 0.3f),
                    flowerColor = new Color(0.78f, 0.34f, 0.82f),
                    seedTint = new Color(0.24f, 0.14f, 0.32f),
                    rootGrowthMultiplier = 0.95f,
                    shootGrowthMultiplier = 1.02f,
                    maxStemHeight = 4.2f,
                    flowerSeedMultiplier = 1f
                },
                new()
                {
                    id = "snapdragon",
                    displayName = "Snapdragon",
                    tagline = "Root runner — Nitrogen & Potassium",
                    beneficialNutrientA = NutrientType.Nitrogen,
                    beneficialNutrientB = NutrientType.Potassium,
                    stagnatingNutrient = NutrientType.Phosphorus,
                    stemColor = new Color(0.32f, 0.5f, 0.28f),
                    flowerColor = new Color(0.98f, 0.46f, 0.38f),
                    seedTint = new Color(0.48f, 0.22f, 0.16f),
                    rootGrowthMultiplier = 1.1f,
                    shootGrowthMultiplier = 0.9f,
                    maxStemHeight = 3.8f,
                    flowerSeedMultiplier = 1f
                }
            };
        }
    }
}
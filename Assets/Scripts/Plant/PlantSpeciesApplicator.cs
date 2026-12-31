using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    public static class PlantSpeciesApplicator
    {
        public static void Apply(PlantCore plant, FlowerSpeciesDefinition species)
        {
            if (species == null)
            {
                return;
            }

            SpeciesSession.Set(species);
            GrowthResourceManager.Instance?.SetActiveSpecies(species);

            if (plant == null)
            {
                return;
            }

            PlantShootGrowth shootGrowth = plant.AboveGroundRoot.GetComponent<PlantShootGrowth>();
            shootGrowth?.ApplySpecies(species);

            if (plant.Stem != null)
            {
                plant.Stem.ApplySpecies(species);
            }
        }
    }
}
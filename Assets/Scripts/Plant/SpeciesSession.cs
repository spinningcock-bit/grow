using System;

namespace Grow.Plant
{
    public static class SpeciesSession
    {
        static FlowerSpeciesDefinition current;

        public static FlowerSpeciesDefinition Current => current;
        public static bool HasSelection => current != null;

        public static event Action<FlowerSpeciesDefinition> SpeciesChanged;

        public static void Set(FlowerSpeciesDefinition species)
        {
            current = species;
            SpeciesChanged?.Invoke(current);
        }

        public static void Clear()
        {
            current = null;
        }

        public static void SetById(string speciesId)
        {
            Set(FlowerSpeciesRegistry.GetById(speciesId));
        }
    }
}
using System;
using Grow.Plant;
using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Collected seeds from flowering — spent to place satellite player plants.
    /// </summary>
    public class PlayerSeedInventory : MonoBehaviour
    {
        public static PlayerSeedInventory Instance { get; private set; }

        [SerializeField] string storedSpeciesId;

        int seedCount;

        public int SeedCount => seedCount;
        public FlowerSpeciesDefinition StoredSpecies =>
            !string.IsNullOrEmpty(storedSpeciesId)
                ? FlowerSpeciesRegistry.GetById(storedSpeciesId)
                : SpeciesSession.Current;

        public event Action SeedsChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetForNewRun()
        {
            seedCount = 0;
            storedSpeciesId = null;
            SeedsChanged?.Invoke();
        }

        public void AddSeeds(int amount, FlowerSpeciesDefinition species)
        {
            if (amount <= 0)
            {
                return;
            }

            if (species != null)
            {
                storedSpeciesId = species.id;
            }

            seedCount += amount;
            SeedsChanged?.Invoke();
        }

        public bool CanSpendSeed() => seedCount > 0;

        public bool TryConsumeSeed(out FlowerSpeciesDefinition species)
        {
            species = StoredSpecies;
            if (seedCount <= 0)
            {
                return false;
            }

            seedCount--;
            SeedsChanged?.Invoke();
            return true;
        }
    }
}
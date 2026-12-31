using System;
using System.Collections.Generic;
using Grow.Plant;
using Grow.Roots;
using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Tracks all player-controlled plants in the garden and which one is focused for UI/control.
    /// </summary>
    public class PlayerPlantRegistry : MonoBehaviour
    {
        public static PlayerPlantRegistry Instance { get; private set; }

        readonly List<PlantCore> plants = new();

        Transform plantsRoot;
        Vector3 gardenAnchor;
        bool hasGardenAnchor;
        PlantCore activePlant;

        public IReadOnlyList<PlantCore> Plants => plants;
        public Vector3 GardenAnchor => hasGardenAnchor ? gardenAnchor : Vector3.zero;
        public PlantCore ActivePlant => activePlant != null ? activePlant : GetPrimaryPlant();
        public int PlantCount => plants.Count;

        public event Action<PlantCore> ActivePlantChanged;

        public PlantCore GetPrimaryPlant()
        {
            if (activePlant != null && activePlant.isActiveAndEnabled && activePlant.IsPlayer)
            {
                return activePlant;
            }

            for (int i = 0; i < plants.Count; i++)
            {
                PlantCore candidate = plants[i];
                if (candidate != null && candidate.isActiveAndEnabled && candidate.IsPlayer)
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>1-based garden number for HUD labels (0 if not registered).</summary>
        public int GetPlantNumber(PlantCore plant)
        {
            if (plant == null)
            {
                return 0;
            }

            int index = plants.IndexOf(plant);
            return index >= 0 ? index + 1 : 0;
        }

        public void SetActivePlant(PlantCore plant)
        {
            if (plant == null || !plant.IsPlayer)
            {
                return;
            }

            if (!plants.Contains(plant))
            {
                Register(plant, setAsActive: false);
            }

            if (activePlant == plant)
            {
                PlantCore.SetActivePlayer(plant);
                return;
            }

            activePlant = plant;
            PlantCore.SetActivePlayer(plant);
            ActivePlantChanged?.Invoke(plant);
        }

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
            plants.Clear();
            hasGardenAnchor = false;
            activePlant = null;

            if (plantsRoot != null)
            {
                Destroy(plantsRoot.gameObject);
                plantsRoot = null;
            }
        }

        /// <summary>
        /// Clears tracking only — never destroys plant GameObjects (safe before first seed placement).
        /// </summary>
        public void ClearTracking()
        {
            plants.Clear();
            hasGardenAnchor = false;
            plantsRoot = null;
            activePlant = null;
        }

        public void Register(PlantCore plant, bool setAsActive = true, bool isGardenAnchor = false)
        {
            if (plant == null || !plant.IsPlayer)
            {
                return;
            }

            if (plants.Contains(plant))
            {
                if (isGardenAnchor)
                {
                    gardenAnchor = plant.transform.position;
                    hasGardenAnchor = true;
                }

                if (setAsActive)
                {
                    SetActivePlant(plant);
                }

                return;
            }

            EnsureRoot();
            if (plant.transform.parent != plantsRoot)
            {
                plant.transform.SetParent(plantsRoot, true);
            }

            plants.Add(plant);
            if (isGardenAnchor || !hasGardenAnchor)
            {
                gardenAnchor = plant.transform.position;
                hasGardenAnchor = true;
            }

            if (setAsActive || activePlant == null)
            {
                SetActivePlant(plant);
            }
        }

        public void Unregister(PlantCore plant)
        {
            if (plant == null)
            {
                return;
            }

            plants.Remove(plant);
            if (activePlant == plant || PlantCore.Player == plant)
            {
                PlantCore next = plants.Count > 0 ? plants[plants.Count - 1] : null;
                activePlant = null;
                if (next != null)
                {
                    SetActivePlant(next);
                }
                else
                {
                    PlantCore.SetActivePlayer(null);
                    ActivePlantChanged?.Invoke(null);
                }
            }
        }

        public void CollectPlayerRootNetworks(List<RootNetwork> destination)
        {
            destination.Clear();
            for (int i = 0; i < plants.Count; i++)
            {
                PlantCore plant = plants[i];
                if (plant == null || !plant.isActiveAndEnabled || plant.RootNetwork == null)
                {
                    continue;
                }

                destination.Add(plant.RootNetwork);
            }
        }

        void EnsureRoot()
        {
            if (plantsRoot != null)
            {
                return;
            }

            GameObject rootObject = new("PlayerPlants");
            plantsRoot = rootObject.transform;
            plantsRoot.SetParent(transform, false);
        }
    }
}
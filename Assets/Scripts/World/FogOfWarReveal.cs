using System.Collections.Generic;
using Grow.Core;
using Grow.Plant;
using Grow.Roots;
using UnityEngine;

namespace Grow.World
{
    public class FogOfWarReveal : MonoBehaviour
    {
        [SerializeField] float revealRadius = 2.6f;
        [SerializeField] float collectRadius = 0.5f;
        [SerializeField] float hintRadius = 11f;
        [SerializeField] float plantHintRadius = 16f;

        RootNetwork network;
        readonly List<RootNetwork> playerNetworks = new();
        NutrientNode[] nutrients;
        Transform plantOrigin;
        int cachedNutrientCount = -1;
        float nextNutrientRefreshTime;

        public void Initialize(RootNetwork rootNetwork)
        {
            playerNetworks.Clear();
            RegisterPlayerNetwork(rootNetwork);
            network = rootNetwork;
            nutrients = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
            cachedNutrientCount = nutrients != null ? nutrients.Length : 0;
            nextNutrientRefreshTime = 0f;

            PlantCore plant = PlantCore.Player != null
                ? PlantCore.Player
                : FindFirstObjectByType<PlantCore>();
            plantOrigin = plant != null ? plant.transform : network.transform;
            HintNearbyPlantNutrients();
        }

        public void RegisterPlayerNetwork(RootNetwork rootNetwork)
        {
            if (rootNetwork == null || playerNetworks.Contains(rootNetwork))
            {
                return;
            }

            playerNetworks.Add(rootNetwork);
            network = rootNetwork;
        }

        void HintNearbyPlantNutrients()
        {
            if (nutrients == null || plantOrigin == null)
            {
                return;
            }

            foreach (NutrientNode nutrient in nutrients)
            {
                if (nutrient == null || nutrient.State == NutrientNode.VisibilityState.Collected)
                {
                    continue;
                }

                float distance = Vector3.Distance(nutrient.transform.position, plantOrigin.position);
                if (distance <= plantHintRadius)
                {
                    nutrient.SetVisibility(NutrientNode.VisibilityState.Hint);
                }
            }
        }

        void Update()
        {
            RefreshPlayerNetworks();
            if (playerNetworks.Count == 0 && network == null)
            {
                return;
            }

            RefreshNutrientCacheIfNeeded();

            if (nutrients == null || nutrients.Length == 0)
            {
                return;
            }

            List<Vector3> samplePoints = new();
            for (int n = 0; n < playerNetworks.Count; n++)
            {
                RootNetwork playerNetwork = playerNetworks[n];
                if (playerNetwork == null)
                {
                    continue;
                }

                foreach (Vector3 point in playerNetwork.GetRevealSamplePoints())
                {
                    samplePoints.Add(point);
                }
            }

            if (samplePoints.Count == 0 && network != null)
            {
                foreach (Vector3 point in network.GetRevealSamplePoints())
                {
                    samplePoints.Add(point);
                }
            }

            foreach (NutrientNode nutrient in nutrients)
            {
                if (nutrient == null || nutrient.State == NutrientNode.VisibilityState.Collected)
                {
                    continue;
                }

                float closest = float.MaxValue;
                foreach (Vector3 point in samplePoints)
                {
                    float distance = Vector3.Distance(nutrient.transform.position, point);
                    if (distance < closest)
                    {
                        closest = distance;
                    }
                }

                if (closest <= revealRadius)
                {
                    nutrient.SetVisibility(NutrientNode.VisibilityState.Revealed);

                    float pickupRadius = nutrient.CollectRadius > 0f ? nutrient.CollectRadius : collectRadius;
                    foreach (Vector3 point in samplePoints)
                    {
                        if (Vector3.Distance(nutrient.transform.position, point) <= pickupRadius)
                        {
                            nutrient.Collect();
                            break;
                        }
                    }
                }
                else if (closest <= hintRadius)
                {
                    nutrient.SetVisibility(NutrientNode.VisibilityState.Hint);
                }
            }
        }

        void RefreshPlayerNetworks()
        {
            if (PlayerPlantRegistry.Instance == null)
            {
                return;
            }

            PlayerPlantRegistry.Instance.CollectPlayerRootNetworks(playerNetworks);
            if (playerNetworks.Count > 0)
            {
                network = playerNetworks[0];
            }
        }

        void RefreshNutrientCacheIfNeeded()
        {
            if (Time.time < nextNutrientRefreshTime)
            {
                return;
            }

            nextNutrientRefreshTime = Time.time + 0.35f;
            NutrientNode[] found = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
            if (found.Length != cachedNutrientCount)
            {
                nutrients = found;
                cachedNutrientCount = found.Length;
            }
        }
    }
}
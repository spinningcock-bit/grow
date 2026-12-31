using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Lets weed and rival roots claim nutrient nodes before the player can reach them.
    /// Awards GP into this plant's private <see cref="NpcGrowthPoints"/> wallet only.
    /// </summary>
    public class EnemyNutrientCollector : MonoBehaviour
    {
        [SerializeField] float collectRadius = 0.5f;

        RootNetwork network;
        NpcGrowthPoints growthPoints;
        NutrientNode[] nutrients = System.Array.Empty<NutrientNode>();
        float nextNutrientRefreshTime;

        void Awake()
        {
            network = GetComponent<RootNetwork>();
            growthPoints = GetComponent<NpcGrowthPoints>();
        }

        void Update()
        {
            if (network == null || !network.HasRoots)
            {
                return;
            }

            growthPoints ??= GetComponent<NpcGrowthPoints>();

            RefreshNutrientsIfNeeded();
            if (nutrients.Length == 0)
            {
                return;
            }

            foreach (Vector3 point in network.GetRevealSamplePoints())
            {
                for (int i = 0; i < nutrients.Length; i++)
                {
                    NutrientNode node = nutrients[i];
                    if (node == null || node.State == NutrientNode.VisibilityState.Collected)
                    {
                        continue;
                    }

                    float pickupRadius = node.CollectRadius > 0f ? node.CollectRadius : collectRadius;
                    if (Vector3.Distance(node.transform.position, point) <= pickupRadius)
                    {
                        node.ConsumeByRival();
                        // Private wallet — never GrowthPoints.Instance (player).
                        growthPoints?.RegisterNutrientPickup();
                    }
                }
            }
        }

        void RefreshNutrientsIfNeeded()
        {
            if (Time.time < nextNutrientRefreshTime)
            {
                return;
            }

            nextNutrientRefreshTime = Time.time + 0.35f;
            nutrients = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
        }
    }
}
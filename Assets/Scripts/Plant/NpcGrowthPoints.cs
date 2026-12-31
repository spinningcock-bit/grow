using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Per-NPC growth point wallet. Same split costs as the player, but each plant
    /// keeps its own balance (half the player's starting GP). Never shares with
    /// GrowthPoints.Instance or other NPCs.
    /// </summary>
    public class NpcGrowthPoints : MonoBehaviour
    {
        int wallet;
        int nutrientPickupTally;
        bool initialized;

        public int Points => wallet;
        public bool IsInitialized => initialized;

        public int CostRootSplit
        {
            get
            {
                var playerGp = global::Grow.Core.GrowthPoints.Instance;
                return playerGp != null ? playerGp.CostRootSplit : 1;
            }
        }

        public int CostShootSplit
        {
            get
            {
                var playerGp = global::Grow.Core.GrowthPoints.Instance;
                return playerGp != null ? playerGp.CostShootSplit : 1;
            }
        }

        public int NodesPerPoint
        {
            get
            {
                var playerGp = global::Grow.Core.GrowthPoints.Instance;
                return playerGp != null ? Mathf.Max(1, playerGp.NodesPerPoint) : 3;
            }
        }

        /// <summary>Half of the player's starting GP, floored, minimum 1.</summary>
        public static int ComputeStartingBudget()
        {
            var playerGp = global::Grow.Core.GrowthPoints.Instance;
            int playerStart = playerGp != null ? playerGp.StartingPoints : 5;
            return Mathf.Max(1, playerStart / 2);
        }

        void Awake()
        {
            // Safe default if builder forgets Initialize - still unique per instance.
            if (!initialized)
            {
                Initialize();
            }
        }

        public void Initialize()
        {
            wallet = ComputeStartingBudget();
            nutrientPickupTally = 0;
            initialized = true;
            Debug.Log("[Grow:NpcGP] " + name + " wallet ready - GP=" + wallet + " (private, half player start)", this);
        }

        public bool CanAfford(int cost) => wallet >= Mathf.Max(0, cost);

        public bool TrySpend(int cost)
        {
            if (cost <= 0)
            {
                return true;
            }

            if (wallet < cost)
            {
                return false;
            }

            wallet -= cost;
            return true;
        }

        public void Refund(int cost)
        {
            if (cost <= 0)
            {
                return;
            }

            wallet += cost;
        }

        /// <summary>Same nutrient-to-GP cadence as the player, into this plant's wallet only.</summary>
        public void RegisterNutrientPickup()
        {
            nutrientPickupTally++;
            if (nutrientPickupTally < NodesPerPoint)
            {
                return;
            }

            nutrientPickupTally = 0;
            wallet++;
        }
    }
}

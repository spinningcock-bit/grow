using System;
using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Growth points (GP) — earned from nutrient pickups, spent on growth control actions.
    /// </summary>
    public class GrowthPoints : MonoBehaviour
    {
        public static GrowthPoints Instance { get; private set; }

        [SerializeField] int startingPoints = 5;
        [SerializeField] int nodesPerPoint = 3;
        [SerializeField] int costRootSplit = 1;
        [SerializeField] int costShootSplit = 1;
        [SerializeField] int costShootRedirect = 1;
        [SerializeField] int costShootToggle = 1;

        int points;
        int nutrientPickupTally;

        public int Points => points;
        public int StartingPoints => startingPoints;
        public int NodesPerPoint => nodesPerPoint;
        public int CostRootSplit => costRootSplit;
        public int CostShootSplit => costShootSplit;
        public int CostShootRedirect => costShootRedirect;
        public int CostShootToggle => costShootToggle;

        public event Action PointsChanged;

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

        public void RegisterSeedLanded()
        {
            points++;
            PointsChanged?.Invoke();
        }

        public void RegisterNutrientPickup()
        {
            nutrientPickupTally++;
            if (nutrientPickupTally < Mathf.Max(1, nodesPerPoint))
            {
                return;
            }

            nutrientPickupTally = 0;
            points++;
            PointsChanged?.Invoke();
        }

        public bool CanAfford(int cost) => points >= Mathf.Max(0, cost);

        public int GetShootSplitCost(int branchDepth) => costShootSplit;

        public bool TrySpend(int cost)
        {
            if (cost <= 0 || points < cost)
            {
                return false;
            }

            points -= cost;
            PointsChanged?.Invoke();
            return true;
        }

        public void ResetForNewRun()
        {
            points = Mathf.Max(0, startingPoints);
            nutrientPickupTally = 0;
            PointsChanged?.Invoke();
        }

        public void Refund(int cost)
        {
            if (cost <= 0)
            {
                return;
            }

            points += cost;
            PointsChanged?.Invoke();
        }

        public void Restore(int value)
        {
            points = Mathf.Max(0, value);
            PointsChanged?.Invoke();
        }
    }
}
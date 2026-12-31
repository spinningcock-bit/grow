using Grow.Core;
using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Drives rival roots toward nutrients and the player plant — branches more aggressively than weeds.
    /// </summary>
    public class RivalAutoGrowth : MonoBehaviour
    {
        [SerializeField] float directionChangeIntervalMin = 3.2f;
        [SerializeField] float directionChangeIntervalMax = 5.8f;
        [SerializeField] float branchAttemptIntervalMin = 12f;
        [SerializeField] float branchAttemptIntervalMax = 18f;
        [SerializeField] float nutrientSeekWeight = 0.72f;
        [SerializeField] float playerSeekWeight = 0.22f;
        [SerializeField] float wanderWeight = 0.18f;
        [SerializeField] float maxYawJitter = 24f;
        [SerializeField] float downwardBias = 0.28f;
        [SerializeField] float nutrientScanRadius = 22f;

        RootNetwork network;
        float directionTimer;
        float branchTimer;
        NutrientNode[] nutrients = System.Array.Empty<NutrientNode>();
        float nextNutrientRefreshTime;

        void Awake()
        {
            network = GetComponent<RootNetwork>();
            ResetTimers();
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            PlantCore plant = GetComponent<PlantCore>();
            if (plant != null && plant.IsDead)
            {
                return;
            }

            if (network == null || network.ActiveBranchCount == 0)
            {
                return;
            }

            directionTimer -= Time.deltaTime;
            if (directionTimer <= 0f)
            {
                SteerActiveTip();
                directionTimer = Random.Range(directionChangeIntervalMin, directionChangeIntervalMax);
            }

            branchTimer -= Time.deltaTime;
            if (branchTimer <= 0f)
            {
                TryBranch();
                branchTimer = Random.Range(branchAttemptIntervalMin, branchAttemptIntervalMax);
            }
        }

        void SteerActiveTip()
        {
            RefreshNutrientsIfNeeded();
            RootPathFollower tip = EnemyRootSteering.PickTipToSteer(network, nutrients, nutrientScanRadius);
            if (tip == null)
            {
                return;
            }

            network.SetGrowingFollower(tip);

            Vector3 tipWorld = tip.TipSegment != null
                ? tip.TipSegment.TipWorldPosition
                : transform.position;
            Vector3 playerDir = Vector3.zero;
            PlantCore player = PlantCore.Player;
            if (player != null)
            {
                Vector3 toPlayer = player.transform.position - tipWorld;
                toPlayer.y = Mathf.Min(toPlayer.y, -0.15f);
                if (toPlayer.sqrMagnitude > 0.04f)
                {
                    playerDir = toPlayer.normalized;
                }
            }

            Vector3 desired = EnemyRootSteering.BlendSeekDirection(
                tipWorld,
                tip.GrowDirection,
                nutrients,
                nutrientScanRadius,
                nutrientSeekWeight,
                wanderWeight,
                downwardBias,
                maxYawJitter,
                playerDir,
                playerSeekWeight);
            tip.CommitDirectionChange(desired);
        }

        void RefreshNutrientsIfNeeded()
        {
            if (Time.time < nextNutrientRefreshTime)
            {
                return;
            }

            nextNutrientRefreshTime = Time.time + 0.5f;
            nutrients = FindObjectsByType<NutrientNode>(FindObjectsSortMode.None);
        }

        void TryBranch()
        {
            if (network.RemainingRootBranches <= 0 || network.ActiveTips.Count == 0)
            {
                return;
            }

            // Same as player: root splits cost this plant's private GP (never the player pool).
            NpcGrowthPoints gp = GetComponent<NpcGrowthPoints>();
            int cost = gp != null ? gp.CostRootSplit : 1;
            if (gp == null || !gp.CanAfford(cost))
            {
                return;
            }

            RootPathFollower tip = network.ActiveTips[Random.Range(0, network.ActiveTips.Count)];
            if (tip == null || tip.IsBattleDead || !network.CanBranch(tip))
            {
                return;
            }

            if (!gp.TrySpend(cost))
            {
                return;
            }

            RootPathFollower split = network.TryHorizontalBranch(tip);
            if (split == null)
            {
                gp.Refund(cost);
                return;
            }

            Debug.Log(
                $"[Grow:NpcGP] {name} root split — spent {cost} GP (left={gp.Points})",
                this);
        }

        void ResetTimers()
        {
            directionTimer = Random.Range(0.8f, directionChangeIntervalMax);
            branchTimer = Random.Range(3f, branchAttemptIntervalMax);
        }
    }
}
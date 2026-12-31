using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    static class EnemyRootSteering
    {
        public static NutrientNode FindNearestAvailableNutrient(Vector3 tipWorld, NutrientNode[] nutrients, float scanRadius)
        {
            NutrientNode best = null;
            float bestDistance = scanRadius;

            for (int i = 0; i < nutrients.Length; i++)
            {
                NutrientNode node = nutrients[i];
                if (node == null || node.State == NutrientNode.VisibilityState.Collected)
                {
                    continue;
                }

                float distance = Vector3.Distance(node.transform.position, tipWorld);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = node;
                }
            }

            return best;
        }

        public static RootPathFollower PickTipToSteer(RootNetwork network, NutrientNode[] nutrients, float scanRadius)
        {
            if (network == null || network.ActiveTips.Count == 0)
            {
                return null;
            }

            RootPathFollower bestTip = null;
            float bestDistance = scanRadius;

            for (int i = 0; i < network.ActiveTips.Count; i++)
            {
                RootPathFollower tip = network.ActiveTips[i];
                if (tip?.TipSegment == null)
                {
                    continue;
                }

                Vector3 tipWorld = tip.TipSegment.TipWorldPosition;
                NutrientNode nearest = FindNearestAvailableNutrient(tipWorld, nutrients, scanRadius);
                if (nearest == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(nearest.transform.position, tipWorld);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTip = tip;
                }
            }

            if (bestTip != null)
            {
                return bestTip;
            }

            RootPathFollower growing = network.GrowingFollower;
            if (growing != null)
            {
                return growing;
            }

            return network.ActiveTips[Random.Range(0, network.ActiveTips.Count)];
        }

        public static Vector3 BlendSeekDirection(
            Vector3 tipWorld,
            Vector3 currentDirection,
            NutrientNode[] nutrients,
            float scanRadius,
            float nutrientSeekWeight,
            float wanderWeight,
            float downwardBias,
            float maxYawJitter,
            Vector3 optionalBiasDirection,
            float optionalBiasWeight)
        {
            Vector3 nutrientDir = Vector3.zero;
            NutrientNode nearest = FindNearestAvailableNutrient(tipWorld, nutrients, scanRadius);
            if (nearest != null)
            {
                nutrientDir = (nearest.transform.position - tipWorld).normalized;
            }

            float yaw = Random.Range(-maxYawJitter, maxYawJitter);
            Vector3 wander = Quaternion.Euler(0f, yaw, 0f) * currentDirection;

            Vector3 blended = Vector3.zero;
            float weightSum = wanderWeight;
            blended += wander * wanderWeight;

            if (nutrientDir.sqrMagnitude > 0.01f)
            {
                blended += nutrientDir * nutrientSeekWeight;
                weightSum += nutrientSeekWeight;
            }

            if (optionalBiasDirection.sqrMagnitude > 0.01f && optionalBiasWeight > 0f)
            {
                blended += optionalBiasDirection * optionalBiasWeight;
                weightSum += optionalBiasWeight;
            }

            Vector3 direction = weightSum > 0.01f ? blended / weightSum : wander;
            float bias = nutrientDir.sqrMagnitude > 0.01f ? downwardBias * 0.3f : downwardBias;
            return Vector3.Slerp(direction, Vector3.down, bias).normalized;
        }
    }
}
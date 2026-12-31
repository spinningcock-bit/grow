using Grow.Core;
using Grow.Plant;
using UnityEngine;

namespace Grow.Roots
{
    /// <summary>
    /// Shared combat stat helpers for root duels.
    /// </summary>
    public static class RootBattleCombat
    {
        // Any part of a root near any part of another plant's root.
        // Radii already expand the effective gap; keep a small pad so real crossings always register
        // (too tight caused missed re-contacts after a prior fight).
        public const float ContactDistance = 0.12f;
        public const float GreyBlockDistance = 0.1f;
        public const float DaySeconds = 90f;
        public const float GreyFadeDays = 5f;

        public struct Stats
        {
            public float Health;
            public float Attack;
            public float Defense;
            public float AttackInterval;
        }

        public static Stats BuildStats(RootPathFollower tip, PlantCore plant)
        {
            float legLen = tip != null ? Mathf.Max(0.05f, tip.GetPathLength()) : 0.2f;
            float legRadius = tip?.TipSegment != null ? Mathf.Max(0.04f, tip.TipSegment.SegmentRadius) : 0.08f;
            float totalRoots = 0.5f;
            float stemHeight = 0.2f;
            int stemCount = 1;
            float resources01 = 0.45f;
            bool weed = plant != null && plant.IsWeed;
            bool rival = plant != null && plant.IsRival;

            if (plant != null)
            {
                if (plant.RootNetwork != null)
                {
                    totalRoots = Mathf.Max(0.2f, plant.RootNetwork.TotalRootLength);
                }

                if (plant.Stem != null)
                {
                    stemHeight = Mathf.Max(0.1f, plant.Stem.CurrentHeight);
                }

                PlantShootGrowth shoots = plant.GetComponentInChildren<PlantShootGrowth>(true);
                if (shoots != null)
                {
                    stemCount = Mathf.Max(1, shoots.ShootCount);
                }
            }

            if (plant != null && plant.IsPlayer && GrowthResourceManager.Instance != null)
            {
                GrowthResourceManager r = GrowthResourceManager.Instance;
                resources01 = (r.Sunlight01 + r.Water01 + r.Nutrients01) / 3f;
            }
            else if (rival)
            {
                resources01 = 0.55f;
            }
            else if (weed)
            {
                resources01 = 0.4f;
            }

            float mass = legLen * 2.2f + legRadius * 18f + totalRoots * 0.55f + stemHeight * 1.4f;
            float vitality = Mathf.Lerp(0.55f, 1.35f, Mathf.Clamp01(resources01));

            Stats stats = new()
            {
                Health = (28f + mass * 9f) * vitality,
                Attack = (4.5f + legLen * 1.8f + legRadius * 12f + stemHeight * 0.9f) * vitality,
                Defense = (2.2f + legRadius * 20f + totalRoots * 0.35f) * vitality,
                AttackInterval = ResolveAttackInterval(plant, stemCount)
            };

            // Weeds designed weaker (and they dig a bit faster elsewhere).
            if (weed)
            {
                stats.Health *= 0.55f;
                stats.Attack *= 0.5f;
                stats.Defense *= 0.55f;
            }
            else if (rival)
            {
                stats.Health *= 0.9f;
                stats.Attack *= 0.85f;
                stats.Defense *= 0.9f;
            }

            return stats;
        }

        public static float ResolveAttackInterval(PlantCore plant, int stemCount)
        {
            if (HasFullUnseededFlower(plant))
            {
                return 2f;
            }

            if (stemCount <= 1)
            {
                return 5f;
            }

            if (stemCount <= 3)
            {
                return 4f;
            }

            return 3f;
        }

        public static bool HasFullUnseededFlower(PlantCore plant)
        {
            if (plant == null)
            {
                return false;
            }

            PlantFloweringSystem flowering = plant.GetComponentInChildren<PlantFloweringSystem>(true);
            if (flowering == null)
            {
                return false;
            }

            // Bloom ready, not yet seeded — apex power.
            return flowering.Phase == FloweringPhase.Blooming;
        }

        public static bool IsBuddingFlower(PlantCore plant)
        {
            if (plant == null)
            {
                return false;
            }

            PlantFloweringSystem flowering = plant.GetComponentInChildren<PlantFloweringSystem>(true);
            return flowering != null && flowering.Phase == FloweringPhase.Budding;
        }

        /// <summary>
        /// Defense can fully shrug an attack (a "miss") — not pure back-and-forth chip.
        /// Higher defense vs attack = higher miss chance; always a floor of risk for both sides.
        /// </summary>
        public static bool RollHit(float attack, float defense)
        {
            float atk = Mathf.Max(0.5f, attack);
            float def = Mathf.Max(0.5f, defense);
            // ~25–72% miss depending on defense weight.
            float missChance = Mathf.Clamp(def / (def + atk * 1.15f) * 0.85f, 0.18f, 0.62f);
            return Random.value > missChance;
        }

        public static float ComputeDamage(float attack, float defense)
        {
            // On a successful hit, defense still softens damage.
            float raw = attack - defense * 0.28f;
            raw = Mathf.Max(1.2f, raw);
            return raw * Random.Range(0.88f, 1.12f);
        }
    }
}

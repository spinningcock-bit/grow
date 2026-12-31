using System.Collections.Generic;
using Grow.CameraSystem;
using Grow.Plant;
using UnityEngine;

namespace Grow.World
{
    /// <summary>
    /// Starts with two companion plants (1 weed + 1 rival). Extra weeds may appear
    /// later when a mature weed seeds (20–30% chance via WeedSeedSpawner).
    /// </summary>
    public class GardenPopulation : MonoBehaviour
    {
        [SerializeField] float gardenHalfSize = 12f;
        [SerializeField] int maxTotalWeeds = 6;

        // Opposite sides of the player so weed + rival never share a crown.
        static readonly Vector3 WeedOffset = new(-6.5f, 0f, 3.5f);
        static readonly Vector3 RivalOffset = new(6.5f, 0f, -3.5f);
        const float MinNpcSeparation = 5.5f;
        const string RivalSpeciesId = "foxglove";

        Transform populationRoot;
        readonly List<PlantCore> weeds = new();
        readonly List<PlantCore> rivals = new();
        readonly List<PassiveGardenFlower> passiveFlowers = new();
        Vector3 playerAnchor;

        public IReadOnlyList<PlantCore> Weeds => weeds;
        public IReadOnlyList<PlantCore> Rivals => rivals;
        public IReadOnlyList<PassiveGardenFlower> PassiveFlowers => passiveFlowers;

        public void PopulateAround(Vector3 anchor)
        {
            ClearPopulation();
            EnsureRoot();
            playerAnchor = anchor;
            playerAnchor.y = 0f;

            GardenNeighborhoodVisuals neighborhood = FindFirstObjectByType<GardenNeighborhoodVisuals>();
            float half = neighborhood != null ? neighborhood.GardenHalfSize : gardenHalfSize;

            // Start with exactly two plants on opposite sides of the seed.
            Vector3 weedPos = ClampToGarden(playerAnchor + WeedOffset, playerAnchor, half);
            weedPos.y = 0f;
            Vector3 rivalPos = ClampToGarden(playerAnchor + RivalOffset, playerAnchor, half);
            rivalPos.y = 0f;

            // If clamping squished them together, push rival onto the far side of the player.
            if (HorizontalDistance(weedPos, rivalPos) < MinNpcSeparation)
            {
                Vector3 away = (rivalPos - weedPos);
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                {
                    away = Vector3.right;
                }

                rivalPos = ClampToGarden(
                    weedPos + away.normalized * MinNpcSeparation,
                    playerAnchor,
                    half);
                rivalPos.y = 0f;

                // Still too close (tiny garden) — place across the player anchor.
                if (HorizontalDistance(weedPos, rivalPos) < MinNpcSeparation)
                {
                    Vector3 fromPlayer = weedPos - playerAnchor;
                    fromPlayer.y = 0f;
                    if (fromPlayer.sqrMagnitude < 0.01f)
                    {
                        fromPlayer = Vector3.left * 4f;
                    }

                    rivalPos = ClampToGarden(
                        playerAnchor - fromPlayer.normalized * Mathf.Max(MinNpcSeparation * 0.6f, fromPlayer.magnitude),
                        playerAnchor,
                        half);
                    rivalPos.y = 0f;
                }
            }

            PlantCore weed = GardenPlantBuilder.CreateWeedClump(populationRoot, weedPos);
            weeds.Add(weed);
            NutrientField.EnsurePocketAround(weedPos);
            SnapPlantWorld(weed, weedPos);

            FlowerSpeciesDefinition rivalSpecies = FlowerSpeciesRegistry.GetById(RivalSpeciesId);
            PlantCore rival = GardenPlantBuilder.CreateRival(populationRoot, rivalPos, rivalSpecies);
            rivals.Add(rival);
            NutrientField.EnsurePocketAround(rivalPos);
            SnapPlantWorld(rival, rivalPos);

            Debug.Log(
                $"[Grow:Garden] NPCs placed — weed@{weedPos} rival@{rivalPos} " +
                $"(sep={HorizontalDistance(weedPos, rivalPos):0.0}m, player@{playerAnchor})",
                this);

            CameraModeController camera = FindFirstObjectByType<CameraModeController>();
            camera?.RefreshAboveGroundVisibility();
        }

        static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        /// <summary>Force world XZ after parenting so stems and roots share the same crown.</summary>
        static void SnapPlantWorld(PlantCore plant, Vector3 worldPosition)
        {
            if (plant == null)
            {
                return;
            }

            worldPosition.y = 0f;
            plant.transform.position = worldPosition;
            Transform above = plant.AboveGroundRoot;
            if (above != null && above != plant.transform)
            {
                above.localPosition = Vector3.zero;
                above.localRotation = Quaternion.identity;
            }

            StemGrowth stem = plant.Stem;
            if (stem != null)
            {
                stem.transform.localPosition = Vector3.zero;
                stem.transform.localRotation = Quaternion.identity;
                stem.ResetAtSoil(pinLocalIdentity: true);
            }
        }

        /// <summary>
        /// Spawns one extra weed of the same type (used by WeedSeedSpawner).
        /// </summary>
        public bool TrySpawnExtraWeed(Vector3 worldPosition)
        {
            PruneDeadWeeds();
            if (weeds.Count >= maxTotalWeeds)
            {
                return false;
            }

            EnsureRoot();
            GardenNeighborhoodVisuals neighborhood = FindFirstObjectByType<GardenNeighborhoodVisuals>();
            float half = neighborhood != null ? neighborhood.GardenHalfSize : gardenHalfSize;

            Vector3 pos = ClampToGarden(worldPosition, playerAnchor, half);
            pos.y = 0f;

            // Keep away from existing plants a little.
            if (IsTooCloseToExisting(pos, 1.6f))
            {
                Vector2 push = Random.insideUnitCircle.normalized * 2.2f;
                pos = ClampToGarden(pos + new Vector3(push.x, 0f, push.y), playerAnchor, half);
                pos.y = 0f;
            }

            PlantCore weed = GardenPlantBuilder.CreateWeedClump(populationRoot, pos);
            weeds.Add(weed);
            // Seeded offspring also get a local nutrient field to dig into.
            NutrientField.EnsurePocketAround(pos);

            CameraModeController camera = FindFirstObjectByType<CameraModeController>();
            camera?.RefreshAboveGroundVisibility();
            return weed != null;
        }

        void PruneDeadWeeds()
        {
            for (int i = weeds.Count - 1; i >= 0; i--)
            {
                if (weeds[i] == null)
                {
                    weeds.RemoveAt(i);
                }
            }
        }

        bool IsTooCloseToExisting(Vector3 pos, float minDistance)
        {
            for (int i = 0; i < weeds.Count; i++)
            {
                if (weeds[i] != null && Vector3.Distance(weeds[i].transform.position, pos) < minDistance)
                {
                    return true;
                }
            }

            for (int i = 0; i < rivals.Count; i++)
            {
                if (rivals[i] != null && Vector3.Distance(rivals[i].transform.position, pos) < minDistance)
                {
                    return true;
                }
            }

            return false;
        }

        public void ClearPopulation()
        {
            weeds.Clear();
            rivals.Clear();
            passiveFlowers.Clear();

            if (populationRoot != null)
            {
                Destroy(populationRoot.gameObject);
                populationRoot = null;
            }
        }

        void EnsureRoot()
        {
            if (populationRoot != null)
            {
                return;
            }

            GameObject rootObject = new("GardenPopulation");
            populationRoot = rootObject.transform;
            populationRoot.SetParent(transform, false);
        }

        static Vector3 ClampToGarden(Vector3 worldPosition, Vector3 anchor, float halfSize)
        {
            float limit = halfSize - 1.4f;
            Vector3 local = worldPosition - anchor;
            local.x = Mathf.Clamp(local.x, -limit, limit);
            local.z = Mathf.Clamp(local.z, -limit, limit);
            local.y = 0f;
            return anchor + local;
        }
    }
}

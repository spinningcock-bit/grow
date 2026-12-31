using Grow.Core;
using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// When a weed matures (enough root mass), it may drop a seed that has a
    /// 20–30% chance to sprout one more weed of the same type nearby.
    /// </summary>
    public class WeedSeedSpawner : MonoBehaviour
    {
        [SerializeField] float minRootLengthToSeed = 3.4f;
        [SerializeField] float minAliveSeconds = 28f;
        [SerializeField] float spawnChanceMin = 0.2f;
        [SerializeField] float spawnChanceMax = 0.3f;
        [SerializeField] float checkInterval = 4.5f;
        [SerializeField] float spawnRadiusMin = 2.2f;
        [SerializeField] float spawnRadiusMax = 5.5f;
        [SerializeField] int maxOffspring = 1;

        PlantCore plant;
        RootNetwork network;
        float aliveTimer;
        float nextCheckTime;
        int offspringSpawned;
        bool rolled;

        void Awake()
        {
            plant = GetComponent<PlantCore>();
            network = GetComponent<RootNetwork>();
            nextCheckTime = Time.time + Random.Range(2f, checkInterval);
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (rolled || offspringSpawned >= maxOffspring)
            {
                return;
            }

            if (plant != null && plant.IsDead)
            {
                return;
            }

            aliveTimer += Time.deltaTime;
            if (Time.time < nextCheckTime)
            {
                return;
            }

            nextCheckTime = Time.time + checkInterval;

            if (aliveTimer < minAliveSeconds)
            {
                return;
            }

            float rootLength = network != null ? network.TotalRootLength : 0f;
            if (rootLength < minRootLengthToSeed)
            {
                return;
            }

            // One maturity roll per weed.
            rolled = true;
            float chance = Random.Range(spawnChanceMin, spawnChanceMax);
            if (Random.value > chance)
            {
                return;
            }

            TrySpawnOffspring();
        }

        void TrySpawnOffspring()
        {
            GardenPopulation population = FindFirstObjectByType<GardenPopulation>();
            if (population == null)
            {
                return;
            }

            Vector2 ring = Random.insideUnitCircle.normalized;
            if (ring.sqrMagnitude < 0.01f)
            {
                ring = Vector2.right;
            }

            float dist = Random.Range(spawnRadiusMin, spawnRadiusMax);
            Vector3 offset = new Vector3(ring.x, 0f, ring.y) * dist;
            Vector3 spawnPos = transform.position + offset;
            spawnPos.y = 0f;

            if (population.TrySpawnExtraWeed(spawnPos))
            {
                offspringSpawned++;
            }
        }
    }
}

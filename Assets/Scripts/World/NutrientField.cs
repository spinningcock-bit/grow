using System.Collections.Generic;
using Grow.Core;
using Grow.Plant;
using Grow.Roots;
using UnityEngine;

namespace Grow.World
{
    public class NutrientField : MonoBehaviour
    {
        [SerializeField] Material nutrientMaterial;
        // Initial field: still rich, but seed clear zone stops instant crown auto-pick beeps.
        [SerializeField] int targetCount = 88;
        [SerializeField] float scatterRadius = 10.5f;
        [SerializeField] float minDepth = 0.85f;
        [SerializeField] float maxDepth = 9f;
        [SerializeField] float minDepthBelowSurface = 0.2f;
        // No ultra-tight under-seed ring (that caused the beep spam); near ring starts outside clear zone.
        [SerializeField] int stemTightCount = 0;
        [SerializeField] float stemTightMinRadius = 0.7f;
        [SerializeField] float stemTightMaxRadius = 1.0f;
        [SerializeField] int stemNearCount = 11;
        [SerializeField] float stemNearMinRadius = 0.7f;
        [SerializeField] float stemNearMaxRadius = 1.2f;
        [SerializeField] float stemMinDepth = 0.55f;
        [SerializeField] float stemMaxDepth = 1.05f;
        [SerializeField] int shallowNodeCount = 15;
        [SerializeField] float shallowMinDepth = 0.55f;
        [SerializeField] float shallowMaxDepth = 1.45f;
        [SerializeField] float shallowMaxRadius = 2.5f;
        [SerializeField] int midTierNodeCount = 17;
        [SerializeField] float midMinDepth = 1.2f;
        [SerializeField] float midMaxDepth = 3.4f;
        [SerializeField] float midMinRadius = 0.8f;
        [SerializeField] float midMaxRadius = 5.8f;
        [SerializeField] float nutrientScale = 0.28f;
        [Header("Seed clear zone (no gems under the planting crown)")]
        [SerializeField] float seedClearRadius = 0.65f;
        [SerializeField] float seedClearDepth = 0.75f;
        [Header("Dynamic expansion (follows root depth)")]
        [SerializeField] float depthBandSize = 1.1f;
        [SerializeField] int nodesPerDepthBand = 16;
        [SerializeField] int extraNodesPerDeeperBand = 2;
        [SerializeField] int maxNodesPerDepthBand = 28;
        [SerializeField] float explorationSpawnRadiusMin = 0.7f;
        [SerializeField] float explorationSpawnRadiusMax = 4.2f;
        [SerializeField] float firstDynamicBandDepth = 1.75f;
        [SerializeField] int maxTotalNodes = 420;
        [SerializeField] float dynamicTickInterval = 0.28f;

        bool fieldBuilt;
        int nextNodeIndex;
        int lastSpawnedDepthBand = -1;
        int liveNodeCount;
        float nextDynamicTick;
        float nextPlantRefreshTime;
        readonly List<RootNetwork> playerNetworks = new();
        readonly List<RootNetwork> allPlantNetworks = new();
        readonly Dictionary<int, int> depthBandByNetworkId = new();
        NutrientType beneficialA = NutrientType.Phosphorus;
        NutrientType beneficialB = NutrientType.Potassium;
        NutrientType stagnating = NutrientType.Nitrogen;

        /// <summary>Companion / satellite pocket size (full starter field is denser for the first plant).</summary>
        public const int CompanionPocketCount = 50;

        public bool IsBuilt => fieldBuilt;

        /// <summary>Find or create the scene NutrientField under "Nutrients".</summary>
        public static NutrientField Resolve()
        {
            GameObject nutrients = GameObject.Find("Nutrients");
            if (nutrients == null)
            {
                nutrients = new GameObject("Nutrients");
            }

            NutrientField field = nutrients.GetComponent<NutrientField>();
            if (field == null)
            {
                field = nutrients.AddComponent<NutrientField>();
            }

            return field;
        }

        /// <summary>
        /// Spawn a nutrient pocket under any plant (NPC, satellite seed, weed offspring).
        /// Safe before or after the main field is built.
        /// </summary>
        public static void EnsurePocketAround(Vector3 surfaceWorldPosition, int nodeCount = CompanionPocketCount)
        {
            NutrientField field = Resolve();
            if (field == null)
            {
                return;
            }

            surfaceWorldPosition.y = 0f;
            if (!field.fieldBuilt)
            {
                // First plant of the session — full starter field.
                field.BuildField(surfaceWorldPosition);
                return;
            }

            field.ExpandFieldAround(surfaceWorldPosition, nodeCount > 0 ? nodeCount : CompanionPocketCount);
        }

        public void ConfigureForSpecies(FlowerSpeciesDefinition species)
        {
            if (species == null)
            {
                beneficialA = NutrientType.Phosphorus;
                beneficialB = NutrientType.Potassium;
                stagnating = NutrientType.Nitrogen;
                return;
            }

            beneficialA = species.beneficialNutrientA;
            beneficialB = species.beneficialNutrientB;
            stagnating = species.stagnatingNutrient;
        }

        void Awake()
        {
            EnsureMaterial();
            ClearNodes();
        }

        public void BuildField(Vector3 surfaceWorldPosition)
        {
            EnsureMaterial();
            transform.position = new Vector3(surfaceWorldPosition.x, surfaceWorldPosition.y, surfaceWorldPosition.z);
            transform.localScale = Vector3.one;
            ClearNodes();
            depthBandByNetworkId.Clear();
            liveNodeCount = 0;

            for (int i = 0; i < targetCount; i++)
            {
                SpawnNode(i);
            }

            nextNodeIndex = targetCount;
            lastSpawnedDepthBand = Mathf.FloorToInt(firstDynamicBandDepth / Mathf.Max(0.1f, depthBandSize)) - 1;
            fieldBuilt = true;
        }

        /// <summary>
        /// Adds a nutrient pocket around a satellite / NPC plant without wiping existing nodes.
        /// </summary>
        public void ExpandFieldAround(Vector3 surfaceWorldPosition, int extraCount = -1)
        {
            EnsureMaterial();
            if (!fieldBuilt)
            {
                BuildField(surfaceWorldPosition);
                return;
            }

            int count = extraCount > 0 ? extraCount : CompanionPocketCount;
            Vector3 fieldOrigin = transform.position;
            // Offsets for Expand are relative to the new plant, not field origin index 0.
            for (int i = 0; i < count; i++)
            {
                if (liveNodeCount >= maxTotalNodes)
                {
                    break;
                }

                // Skip stem-tight indices (0..stemTightCount) — keep clear under the new plant too.
                int slot = i + stemTightCount + 2;
                Vector3 localFromPlant = GetPositionForIndex(slot);
                localFromPlant = EnforceSeedClearance(localFromPlant);
                Vector3 world = surfaceWorldPosition + localFromPlant;
                Vector3 local = world - fieldOrigin;
                local = EnforceBelowSurface(local);
                SpawnNodeAt(nextNodeIndex, local);
                nextNodeIndex++;
            }
        }

        void Update()
        {
            if (!fieldBuilt)
            {
                return;
            }

            if (Time.time < nextDynamicTick)
            {
                return;
            }

            nextDynamicTick = Time.time + Mathf.Max(0.15f, dynamicTickInterval);

            // Spawn deeper clusters as ANY living plant digs (player + NPCs).
            TickDynamicExpansionForAllPlants();
        }

        void TickDynamicExpansionForAllPlants()
        {
            if (liveNodeCount >= maxTotalNodes)
            {
                return;
            }

            RefreshAllPlantNetworks();
            float bandSize = Mathf.Max(0.1f, depthBandSize);
            // Cap catch-up bands when AFK digging (halfway: not unlimited, not a hard crawl).
            const int maxBandsPerPlantPerTick = 2;

            for (int i = 0; i < allPlantNetworks.Count; i++)
            {
                if (liveNodeCount >= maxTotalNodes)
                {
                    break;
                }

                RootNetwork network = allPlantNetworks[i];
                if (network == null || !network.HasRoots)
                {
                    continue;
                }

                float deepestDepth = network.GetDeepestDepthBelowSurface();
                if (deepestDepth < firstDynamicBandDepth)
                {
                    continue;
                }

                int networkId = network.GetInstanceID();
                int currentBand = Mathf.FloorToInt(deepestDepth / bandSize);
                if (!depthBandByNetworkId.TryGetValue(networkId, out int lastBand))
                {
                    lastBand = Mathf.FloorToInt(firstDynamicBandDepth / bandSize) - 1;
                }

                int bandsSpawned = 0;
                while (lastBand < currentBand && bandsSpawned < maxBandsPerPlantPerTick)
                {
                    lastBand++;
                    SpawnExplorationCluster(network, lastBand);
                    bandsSpawned++;
                    if (liveNodeCount >= maxTotalNodes)
                    {
                        break;
                    }
                }

                depthBandByNetworkId[networkId] = lastBand;
            }

            if (TryGetLeadingPlayerNetwork(out _, out float playerDepth) && playerDepth >= firstDynamicBandDepth)
            {
                lastSpawnedDepthBand = Mathf.Max(
                    lastSpawnedDepthBand,
                    Mathf.FloorToInt(playerDepth / bandSize));
            }
        }

        void RefreshPlayerNetworks()
        {
            playerNetworks.Clear();

            if (PlayerPlantRegistry.Instance != null)
            {
                PlayerPlantRegistry.Instance.CollectPlayerRootNetworks(playerNetworks);
            }

            if (playerNetworks.Count == 0)
            {
                PlantCore active = PlantCore.Player;
                if (active?.RootNetwork != null)
                {
                    playerNetworks.Add(active.RootNetwork);
                }
            }
        }

        void RefreshAllPlantNetworks()
        {
            // Don't scan the whole scene every tick — cache for a short window.
            if (Time.time < nextPlantRefreshTime && allPlantNetworks.Count > 0)
            {
                return;
            }

            nextPlantRefreshTime = Time.time + 1.1f;
            allPlantNetworks.Clear();
            RefreshPlayerNetworks();
            for (int i = 0; i < playerNetworks.Count; i++)
            {
                if (playerNetworks[i] != null && !allPlantNetworks.Contains(playerNetworks[i]))
                {
                    allPlantNetworks.Add(playerNetworks[i]);
                }
            }

            PlantCore[] plants = FindObjectsByType<PlantCore>(FindObjectsSortMode.None);
            for (int i = 0; i < plants.Length; i++)
            {
                PlantCore plant = plants[i];
                if (plant == null || plant.IsDead)
                {
                    continue;
                }

                RootNetwork network = plant.RootNetwork;
                if (network == null || !network.HasRoots)
                {
                    continue;
                }

                if (!allPlantNetworks.Contains(network))
                {
                    allPlantNetworks.Add(network);
                }
            }
        }

        bool TryGetLeadingPlayerNetwork(out RootNetwork leadingNetwork, out float deepestDepth)
        {
            leadingNetwork = null;
            deepestDepth = 0f;
            RefreshPlayerNetworks();

            for (int i = 0; i < playerNetworks.Count; i++)
            {
                RootNetwork network = playerNetworks[i];
                if (network == null || !network.HasRoots)
                {
                    continue;
                }

                float depth = network.GetDeepestDepthBelowSurface();
                if (depth > deepestDepth)
                {
                    deepestDepth = depth;
                    leadingNetwork = network;
                }
            }

            return leadingNetwork != null;
        }

        void EnsureMaterial()
        {
            if (nutrientMaterial != null)
            {
                return;
            }

            Renderer existingRenderer = GetComponentInChildren<Renderer>();
            if (existingRenderer != null)
            {
                nutrientMaterial = existingRenderer.sharedMaterial;
            }
            else
            {
                nutrientMaterial = CreateFallbackMaterial();
            }
        }

        void ClearNodes()
        {
            NutrientNode[] nodes = GetComponentsInChildren<NutrientNode>(true);
            foreach (NutrientNode node in nodes)
            {
                if (node != null)
                {
                    Destroy(node.gameObject);
                }
            }

            liveNodeCount = 0;
        }

        /// <summary>
        /// Push gems out of the clear cylinder under a plant crown so the first dig
        /// doesn't auto-vacuum a pile of nutrients (and SFX).
        /// </summary>
        Vector3 EnforceSeedClearance(Vector3 localOffset)
        {
            float depth = -localOffset.y;
            Vector2 flat = new(localOffset.x, localOffset.z);
            float radial = flat.magnitude;
            if (depth > seedClearDepth || radial >= seedClearRadius)
            {
                return localOffset;
            }

            if (radial < 0.001f)
            {
                float angle = RangeForIndex(nextNodeIndex, 77, 0f, Mathf.PI * 2f);
                flat = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * seedClearRadius;
            }
            else
            {
                flat = flat.normalized * seedClearRadius;
            }

            localOffset.x = flat.x;
            localOffset.z = flat.y;
            localOffset.y = -Mathf.Max(depth, seedClearDepth * 0.85f);
            return localOffset;
        }

        int StemZoneCount => stemTightCount + stemNearCount;
        int StructuredZoneCount => StemZoneCount + shallowNodeCount + midTierNodeCount;

        bool IsStemTightSlot(int index) => index < stemTightCount;

        bool IsStemNearSlot(int index) => index >= stemTightCount && index < StemZoneCount;

        bool IsShallowSlot(int index)
        {
            if (shallowNodeCount <= 0 || index < StemZoneCount)
            {
                return false;
            }

            int shallowIndex = index - StemZoneCount;
            return shallowIndex < shallowNodeCount;
        }

        bool IsMidTierSlot(int index)
        {
            if (midTierNodeCount <= 0 || index < StemZoneCount + shallowNodeCount)
            {
                return false;
            }

            int midIndex = index - StemZoneCount - shallowNodeCount;
            return midIndex < midTierNodeCount;
        }

        static float Hash01(int index, int salt)
        {
            float value = Mathf.Sin(index * 12.9898f + salt * 78.233f) * 43758.5453f;
            return value - Mathf.Floor(value);
        }

        static float RangeForIndex(int index, int salt, float min, float max)
        {
            return Mathf.Lerp(min, max, Hash01(index, salt));
        }

        float GetMinimumCenterDepth()
        {
            float verticalScale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.y));
            float worldRadius = nutrientScale * verticalScale * 0.5f;
            return minDepthBelowSurface + worldRadius / verticalScale;
        }

        Vector3 EnforceBelowSurface(Vector3 localOffset)
        {
            float minimumDepth = GetMinimumCenterDepth();
            localOffset.y = -Mathf.Max(minimumDepth, -localOffset.y);
            return EnforceSeedClearance(localOffset);
        }

        Vector3 GetPositionForIndex(int index)
        {
            Vector3 offset;

            if (IsStemTightSlot(index))
            {
                // Kept for index math; stemTightCount is 0 by default (clear under seed).
                float angle = (360f / Mathf.Max(1, stemTightCount)) * index + RangeForIndex(index, 1, -18f, 18f);
                float radius = RangeForIndex(index, 2, stemTightMinRadius, stemTightMaxRadius);
                float depth = RangeForIndex(index, 3, stemMinDepth, stemMaxDepth);
                offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                offset.y = -depth;
                return EnforceBelowSurface(offset);
            }

            if (IsStemNearSlot(index))
            {
                int nearIndex = index - stemTightCount;
                float angle = (360f / Mathf.Max(1, stemNearCount)) * nearIndex + RangeForIndex(index, 4, -22f, 22f);
                float radius = RangeForIndex(index, 5, stemNearMinRadius, stemNearMaxRadius);
                float depth = RangeForIndex(index, 6, stemMinDepth, stemMaxDepth);
                offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                offset.y = -depth;
                return EnforceBelowSurface(offset);
            }

            if (IsShallowSlot(index))
            {
                int shallowIndex = index - StemZoneCount;
                float angle = (360f / Mathf.Max(1, shallowNodeCount)) * shallowIndex + RangeForIndex(index, 7, -20f, 20f);
                float radius = RangeForIndex(index, 8, 0.45f, shallowMaxRadius);
                float depth = RangeForIndex(index, 9, shallowMinDepth, shallowMaxDepth);
                offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                offset.y = -depth;
                return EnforceBelowSurface(offset);
            }

            if (IsMidTierSlot(index))
            {
                int midIndex = index - StemZoneCount - shallowNodeCount;
                float angle = (360f / Mathf.Max(1, midTierNodeCount)) * midIndex + RangeForIndex(index, 10, -24f, 24f);
                float radius = RangeForIndex(index, 11, midMinRadius, midMaxRadius);
                float depth = RangeForIndex(index, 12, midMinDepth, midMaxDepth);
                offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                offset.y = -depth;
                return EnforceBelowSurface(offset);
            }

            float scatterAngle = (360f / Mathf.Max(1, targetCount - StructuredZoneCount)) * (index - StructuredZoneCount)
                + RangeForIndex(index, 13, -14f, 14f);
            float scatterRadiusValue = RangeForIndex(index, 14, scatterRadius * 0.3f, scatterRadius * 0.78f);
            float scatterDepth = GetDeepScatterDepth(index);

            offset = Quaternion.Euler(0f, scatterAngle, 0f) * Vector3.forward * scatterRadiusValue;
            offset.y = -scatterDepth;
            return EnforceBelowSurface(offset);
        }

        float GetDeepScatterDepth(int index)
        {
            int scatterIndex = index - StructuredZoneCount;
            int scatterTotal = Mathf.Max(1, targetCount - StructuredZoneCount);
            float depthProgress = scatterIndex / (float)scatterTotal;
            float biased = depthProgress * depthProgress;
            float depth = Mathf.Lerp(minDepth + 1.2f, maxDepth, biased);
            depth += RangeForIndex(index, 15, -0.35f, 0.35f);
            return Mathf.Clamp(depth, minDepth, maxDepth);
        }

        void SpawnExplorationCluster(RootNetwork leadingNetwork, int depthBand)
        {
            if (leadingNetwork == null || liveNodeCount >= maxTotalNodes)
            {
                return;
            }

            Vector3 anchor = leadingNetwork.GetDeepestTipWorldPosition();
            float surfaceY = leadingNetwork.GetSurfaceWorldY();
            float bandDepth = depthBand * depthBandSize;

            int nodesThisBand = Mathf.Min(
                maxNodesPerDepthBand,
                nodesPerDepthBand + Mathf.Max(0, depthBand) * extraNodesPerDeeperBand);
            nodesThisBand = Mathf.Min(nodesThisBand, maxTotalNodes - liveNodeCount);

            float depthRadiusBonus = Mathf.Clamp01(bandDepth / 8f) * 0.8f;
            float radiusMin = explorationSpawnRadiusMin;
            float radiusMax = explorationSpawnRadiusMax + depthRadiusBonus;

            for (int i = 0; i < nodesThisBand; i++)
            {
                float angle = RangeForIndex(nextNodeIndex, 20, 0f, Mathf.PI * 2f);
                float radius = RangeForIndex(nextNodeIndex, 21, radiusMin, radiusMax);
                float depthJitter = RangeForIndex(nextNodeIndex, 22, -0.25f, 0.45f);
                float depthBelowSurface = bandDepth + depthJitter;

                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                Vector3 world = anchor + offset;
                world.y = surfaceY - depthBelowSurface;

                Vector3 local = transform.InverseTransformPoint(world);
                local = EnforceBelowSurface(local);
                SpawnNodeAt(nextNodeIndex, local);
                nextNodeIndex++;
            }
        }

        void SpawnNode(int index)
        {
            SpawnNodeAt(index, GetPositionForIndex(index));
        }

        void SpawnNodeAt(int index, Vector3 localOffset)
        {
            if (liveNodeCount >= maxTotalNodes)
            {
                return;
            }

            localOffset = EnforceSeedClearance(localOffset);

            GameObject nodeObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            nodeObject.name = $"NutrientNode_{index}";
            nodeObject.transform.SetParent(transform, false);
            nodeObject.transform.localPosition = localOffset;
            nodeObject.transform.localScale = Vector3.one * nutrientScale;

            Collider collider = nodeObject.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = nodeObject.GetComponent<Renderer>();
            if (renderer != null && nutrientMaterial != null)
            {
                renderer.sharedMaterial = nutrientMaterial;
            }

            NutrientNode node = nodeObject.AddComponent<NutrientNode>();
            node.Initialize(RollNutrientType(index));
            liveNodeCount++;
        }

        /// <summary>Call when a node is destroyed/collected so the cap can free up.</summary>
        public void NotifyNodeRemoved()
        {
            liveNodeCount = Mathf.Max(0, liveNodeCount - 1);
        }

        NutrientType RollNutrientType(int index)
        {
            float roll = RangeForIndex(index, 30, 0f, 1f);
            if (roll < 0.4f)
            {
                return beneficialA;
            }

            if (roll < 0.8f)
            {
                return beneficialB;
            }

            return stagnating;
        }

        static Material CreateFallbackMaterial()
        {
            Material material = GrowShaderLibrary.CreateLitMaterial("GrowNutrient");
            if (material == null)
            {
                return null;
            }
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.SetFloat("_Smoothness", 0.85f);
            material.SetColor("_BaseColor", new Color(1f, 0.97f, 0.85f, 0.1f));
            material.EnableKeyword("_EMISSION");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.75f) * 0.9f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return material;
        }
    }
}
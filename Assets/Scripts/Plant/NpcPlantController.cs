using System.Collections.Generic;
using Grow.Core;
using Grow.Roots;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// NPC rival upper-stem branching. Spends from this plant's private
    /// <see cref="NpcGrowthPoints"/> (same cost rules as the player).
    /// Root forks are charged separately by RivalAutoGrowth against the same wallet.
    /// Collapse/death is handled by PlantSupportCollapse (shared with the player).
    /// </summary>
    public class NpcPlantController : MonoBehaviour
    {
        [Header("Extra upper stems")]
        [SerializeField] float branchChance = 0.72f;
        [SerializeField] float minRootLengthToBranch = 1.6f;
        [SerializeField] float minStemHeightToBranch = 0.75f;
        [SerializeField] float extraStemRootLengthStep = 1.1f;
        [SerializeField] float extraStemHeightStep = 0.45f;
        [SerializeField] int maxExtraStems = 2;
        [SerializeField] float branchCheckIntervalMin = 4.5f;
        [SerializeField] float branchCheckIntervalMax = 8.5f;

        PlantCore plant;
        RootNetwork network;
        NpcGrowthPoints growthPoints;
        FlowerSpeciesDefinition species;
        Transform aboveGround;
        readonly List<StemGrowth> extraStems = new();
        readonly List<Transform> extraBlooms = new();
        readonly List<Vector3> extraStemLocalOffsets = new();

        float nextBranchCheckTime;
        float lastRootLengthForCredit;

        public int Points => growthPoints != null ? growthPoints.Points : 0;
        public int ExtraStemCount => extraStems.Count;
        public bool IsDead => plant != null && plant.IsDead;
        public bool IsCollapsing
        {
            get
            {
                PlantSupportCollapse support = GetComponent<PlantSupportCollapse>();
                return support != null && support.IsCollapsing;
            }
        }

        public void Initialize(FlowerSpeciesDefinition flowerSpecies)
        {
            plant = GetComponent<PlantCore>();
            network = GetComponent<RootNetwork>();
            growthPoints = GetComponent<NpcGrowthPoints>();
            if (growthPoints == null)
            {
                growthPoints = gameObject.AddComponent<NpcGrowthPoints>();
                growthPoints.Initialize();
            }

            species = flowerSpecies;
            aboveGround = plant != null ? plant.AboveGroundRoot : transform;

            nextBranchCheckTime = Time.time + Random.Range(3f, 6f);
            lastRootLengthForCredit = network != null ? network.TotalRootLength : 0f;

            Debug.Log(
                $"[Grow:Npc] {name} stem AI ready - private GP={Points} " +
                $"(root + stem splits both cost; not shared)",
                this);
        }

        void Update()
        {
            if (GrowRunController.Instance != null && !GrowRunController.Instance.AllowsGrowth)
            {
                return;
            }

            if (IsDead || IsCollapsing)
            {
                return;
            }

            // Keep host ref if ConfigureAboveGround ran after Initialize in some spawn path.
            if (aboveGround == null && plant != null)
            {
                aboveGround = plant.AboveGroundRoot;
            }

            if (Time.time >= nextBranchCheckTime)
            {
                nextBranchCheckTime = Time.time + Random.Range(branchCheckIntervalMin, branchCheckIntervalMax);
                TryBranchStem();
            }
        }

        void TryBranchStem()
        {
            if (extraStems.Count >= maxExtraStems)
            {
                return;
            }

            growthPoints ??= GetComponent<NpcGrowthPoints>();
            if (growthPoints == null)
            {
                return;
            }

            int cost = growthPoints.CostShootSplit;
            if (!growthPoints.CanAfford(cost))
            {
                return;
            }

            StemGrowth main = plant != null ? plant.Stem : null;
            float rootLen = network != null ? network.TotalRootLength : 0f;
            float stemH = main != null ? main.CurrentHeight : 0f;

            // Each extra stem needs a bit more mass so they don't all pop at once.
            int nextIndex = extraStems.Count;
            float needRoots = minRootLengthToBranch + nextIndex * extraStemRootLengthStep;
            float needStem = minStemHeightToBranch + nextIndex * extraStemHeightStep;
            if (rootLen < needRoots || stemH < needStem)
            {
                return;
            }

            // Failed rolls retry later - do NOT lock forever (old bug).
            if (Random.value > branchChance)
            {
                return;
            }

            if (!growthPoints.TrySpend(cost))
            {
                return;
            }

            SpawnExtraStem();
            Debug.Log(
                $"[Grow:NpcGP] {name} spent {cost} GP on extra stem " +
                $"#{extraStems.Count} (GP left={growthPoints.Points}, roots={rootLen:0.0}m, stem={stemH:0.0}m)",
                this);
        }

        void SpawnExtraStem()
        {
            if (aboveGround == null)
            {
                // Fall back to plant AboveGround so laterals always parent to THIS plant.
                aboveGround = plant != null ? plant.AboveGroundRoot : transform;
            }

            if (aboveGround == null)
            {
                return;
            }

            GameObject stemObject = new($"NpcStem_{extraStems.Count + 1}");
            // Parent under this plant's AboveGround only - never a shared global host.
            stemObject.transform.SetParent(aboveGround, false);

            // Spread around THIS plant's root crown. Keep upright (no lean) so tube mesh stays clean.
            float yaw = (extraStems.Count * 137.5f) + Random.Range(-20f, 20f);
            float radial = Random.Range(0.28f, 0.45f);
            Vector3 localOffset = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * radial;
            localOffset.y = 0f;
            stemObject.transform.localPosition = localOffset;
            stemObject.transform.localRotation = Quaternion.identity;

            LineRenderer line = stemObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(line, worldSpace: true);
            StemGrowth stem = stemObject.AddComponent<StemGrowth>();
            if (species != null)
            {
                stem.ApplySpecies(species);
                // Laterals a bit shorter than main, but still readable.
                stem.SetMaxHeight(Mathf.Max(1.6f, species.maxStemHeight * 0.85f));
                stem.ConfigureGrowthPhases(0.38f, 0.04f, 0.11f, 0.42f);
            }

            // Keep offset - do not pin to local zero.
            stem.ResetAtSoil(pinLocalIdentity: false);
            stemObject.transform.localPosition = localOffset;
            stemObject.transform.localRotation = Quaternion.identity;

            // Seed so the new stalk is immediately visible above soil.
            stem.AddGrowthCredit(0.7f);
            stem.SetHeight(0.35f);
            extraStems.Add(stem);
            extraStemLocalOffsets.Add(localOffset);

            FlowerBloomBuilder.BloomBuildResult built = FlowerBloomBuilder.Build(
                stemObject.transform,
                species,
                0.16f,
                "NpcLateralBloom");
            if (built.Root != null)
            {
                extraBlooms.Add(built.Root);
            }

            // Respect current surface/underground view.
            if (!AboveGroundVisibility.SurfaceVisible)
            {
                AboveGroundVisibility.Apply(false);
            }
        }

        void LateUpdate()
        {
            if (IsDead)
            {
                return;
            }

            // Keep AboveGround + main stem locked over THIS plant's roots.
            PinAboveGroundToPlant();
            FeedExtraStemsFromRootGrowth();
            UpdateExtraBloomPositions();
        }

        void PinAboveGroundToPlant()
        {
            if (plant == null)
            {
                return;
            }

            Vector3 p = plant.transform.position;
            p.y = 0f;
            plant.transform.position = p;

            if (aboveGround != null)
            {
                aboveGround.localPosition = Vector3.zero;
                if (!IsCollapsing)
                {
                    aboveGround.localRotation = Quaternion.identity;
                }
            }

            // Re-assert lateral offsets every frame so nothing collapses them onto the main stem.
            for (int i = 0; i < extraStems.Count && i < extraStemLocalOffsets.Count; i++)
            {
                StemGrowth extra = extraStems[i];
                if (extra == null)
                {
                    continue;
                }

                extra.transform.localPosition = extraStemLocalOffsets[i];
                if (!IsCollapsing)
                {
                    extra.transform.localRotation = Quaternion.identity;
                }
            }

            // Main stem only - never zero extra lateral offsets.
            StemGrowth main = plant.Stem;
            if (main != null && !IsCollapsing)
            {
                main.transform.localPosition = Vector3.zero;
                main.transform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// Share root-length growth with extra stems (main stem is fed by RivalAboveGroundGrowth).
        /// Always tracks length so the first lateral doesn't get a huge catch-up dump.
        /// </summary>
        void FeedExtraStemsFromRootGrowth()
        {
            if (network == null)
            {
                return;
            }

            float totalLength = network.TotalRootLength;
            float delta = Mathf.Max(0f, totalLength - lastRootLengthForCredit);
            lastRootLengthForCredit = totalLength;

            if (extraStems.Count == 0 || IsCollapsing || delta <= 0f)
            {
                return;
            }

            // Laterals get a solid share so they visibly grow, not a trickle.
            float credit = delta * 0.14f / extraStems.Count;
            for (int i = 0; i < extraStems.Count; i++)
            {
                StemGrowth stem = extraStems[i];
                if (stem != null && stem.CanAcceptGrowthCredit)
                {
                    stem.AddGrowthCredit(credit);
                }
            }
        }

        void UpdateExtraBloomPositions()
        {
            for (int i = 0; i < extraStems.Count && i < extraBlooms.Count; i++)
            {
                StemGrowth stem = extraStems[i];
                Transform bloom = extraBlooms[i];
                if (stem == null || bloom == null)
                {
                    continue;
                }

                bloom.position = stem.GetTipWorldPosition() + Vector3.up * 0.12f;
            }
        }
    }
}

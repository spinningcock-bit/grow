using System.Collections.Generic;
using Grow.Core;
using Grow.Roots;
using Grow.World;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Orchestrates above-ground growth: root credit distribution, leaves, lateral shoots.
    /// Main stem geometry and growth live on StemGrowth (root-fed reservoir).
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class PlantShootGrowth : MonoBehaviour
    {
        [SerializeField] RootNetwork rootNetwork;
        [SerializeField] int maxShoots = 20;
        [SerializeField] float maxStemHeight = 4f;
        [SerializeField] float branchStemHeight = 3.2f;
        [SerializeField] float shootSpeedFactor = 0.052f;
        [SerializeField] float rootCreditMultiplier = 0.44f;
        [SerializeField] float shootLoadPerBranch = 1f;
        [Header("Apical dominance")]
        [SerializeField] float apicalCreditPriority = 2.2f;
        [SerializeField] float lateralCreditWeight = 0.38f;
        [SerializeField] float lateralGrowthPenalty = 0.62f;
        [SerializeField] float secondaryBranchGrowthScale = 0.78f;
        [SerializeField] float parentReservoirTax = 0.28f;
        [SerializeField] float mainStemReservoirTaxOnBranch = 0.08f;
        [SerializeField] int maxBranchDepth = 2;
        [SerializeField] float minStemWidth = 0.065f;
        [SerializeField] float maxStemWidth = 0.2f;
        [SerializeField] float minBranchHeight = 0.55f;
        [SerializeField] float branchSpreadYaw = 52f;
        [SerializeField] float branchUpwardBias = 0.5f;
        [SerializeField] float branchPitchSpread = 22f;
        [SerializeField] float branchStartReservoir = 0.18f;
        [Tooltip("Chance a single branch action also spawns a second stem on the opposite side.")]
        [SerializeField] [Range(0f, 1f)] float oppositeTwinBranchChance = 0.3f;

        int branchPreviewSourceId = int.MinValue;
        float branchPreviewAzimuth;
        [Header("Shoot height / width phases")]
        [SerializeField] float shootHeightPhaseLength = 0.62f;
        [SerializeField] float shootWidthGrowthRatio = 0.45f;
        [SerializeField] bool debugLogStemCredit;

        [Header("Stem foliage rings")]
        [SerializeField] float firstLeafRingHeight = 0.45f;
        [SerializeField] float leafRingSpacing = 0.55f;
        [SerializeField] int maxLeafRings = 8;

        StemGrowth mainStem;
        LeafPair mainLeaves;
        ShootBranch mainBranch;
        readonly List<ShootBranch> lateralShoots = new();
        readonly List<ShootBranch> combinedShoots = new();
        readonly List<LeafPair> mainStemLeafRings = new();
        EnvironmentController environment;
        DayNightCycle dayNight;
        float lastTotalRootLength;

        Material stemMaterial;
        float stemStartWidth = 0.04f;
        float stemEndWidth = 0.025f;

        public IReadOnlyList<ShootBranch> Shoots
        {
            get
            {
                if (mainBranch == null)
                {
                    return lateralShoots;
                }

                combinedShoots.Clear();
                combinedShoots.Add(mainBranch);
                combinedShoots.AddRange(lateralShoots);
                return combinedShoots;
            }
        }

        public int ShootCount => (mainBranch != null ? 1 : 0) + lateralShoots.Count;
        public float BranchStemMaxHeight => branchStemHeight;
        public int MaxShoots => maxShoots;
        public int RemainingLateralShoots => Mathf.Max(0, maxShoots - ShootCount);
        public ShootBranch MainBranch => mainBranch;
        public StemGrowth MainStem => mainStem;

        public bool MainStemActivelyGrowing =>
            mainStem != null && mainStem.IsActivelyGrowing;

        public bool MainStemEligibleForCredit =>
            mainStem != null && mainStem.CanAcceptGrowthCredit && mainStem.HasRootSupport;

        public int LateralEligibleShootCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < lateralShoots.Count; i++)
                {
                    ShootBranch shoot = lateralShoots[i];
                    if (shoot != null && shoot.EligibleForGrowth(branchStemHeight))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int GrowingShootCount
        {
            get
            {
                int count = LateralEligibleShootCount;
                if (mainStem != null && mainStem.CanAcceptGrowthCredit)
                {
                    count++;
                }

                return count;
            }
        }

        float ComputeGrowthLoad()
        {
            int lateralEligible = LateralEligibleShootCount;
            float load = 1f + lateralEligible * lateralGrowthPenalty;
            return Mathf.Max(1f, load) * Mathf.Max(0.5f, shootLoadPerBranch);
        }

        void Awake()
        {
            if (rootNetwork == null)
            {
                rootNetwork = GetComponentInParent<RootNetwork>();
            }

            environment = FindFirstObjectByType<EnvironmentController>();
            dayNight = FindFirstObjectByType<DayNightCycle>();
            CacheStemTemplate();
            ResolveMainStem();
        }

        void Start()
        {
            if (rootNetwork != null)
            {
                lastTotalRootLength = rootNetwork.TotalRootLength;
            }

            ResolveMainStem();
            EnsureMainLeaves();
            EnsureMainBranch();
            ConfigureShootPhases();
        }

        void LateUpdate()
        {
            SyncBranchAnchors();
            // Stem sway is applied in StemGrowth.LateUpdate; refresh foliage after so leaves ride the stem.
            RefreshFoliageVisuals();
        }

        void RefreshFoliageVisuals()
        {
            if (mainStem == null)
            {
                return;
            }

            float windFactor = environment != null ? environment.WindFactor : PlantWindMotion.GetWindFactor();
            float mainHeight = mainStem.CurrentHeight;
            float girth = mainStem.CurrentGirth;

            mainLeaves?.UpdateWithStem(mainHeight, windFactor, girth, mainStem.transform);
            UpdateMainStemLeafRings(mainHeight, windFactor);

            if (mainBranch != null)
            {
                mainBranch.RefreshLeafVisuals(windFactor);
            }

            for (int i = 0; i < lateralShoots.Count; i++)
            {
                lateralShoots[i]?.RefreshLeafVisuals(windFactor);
            }
        }

        void SyncBranchAnchors()
        {
            if (mainStem == null || lateralShoots.Count == 0)
            {
                return;
            }

            int maxPasses = lateralShoots.Count;
            var synced = new bool[lateralShoots.Count];
            int syncedCount = 0;

            for (int pass = 0; pass < maxPasses && syncedCount < lateralShoots.Count; pass++)
            {
                for (int i = 0; i < lateralShoots.Count; i++)
                {
                    if (synced[i])
                    {
                        continue;
                    }

                    ShootBranch shoot = lateralShoots[i];
                    if (shoot == null)
                    {
                        synced[i] = true;
                        syncedCount++;
                        continue;
                    }

                    ShootBranch parent = shoot.AnchorParentShoot;
                    if (parent != null && !IsSyncedShoot(parent, synced))
                    {
                        continue;
                    }

                    shoot.SyncAnchorPosition();
                    synced[i] = true;
                    syncedCount++;
                }
            }
        }

        bool IsSyncedShoot(ShootBranch shoot, bool[] synced)
        {
            if (shoot == null || shoot == mainBranch)
            {
                return true;
            }

            for (int i = 0; i < lateralShoots.Count; i++)
            {
                if (lateralShoots[i] == shoot)
                {
                    return synced[i];
                }
            }

            return true;
        }

        void Update()
        {
            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (GrowthResourceManager.Instance == null)
            {
                return;
            }

            if (mainStem == null)
            {
                ResolveMainStem();
            }

            if (mainStem == null)
            {
                GrowthResourceManager.Instance.SetEarlyShootPhase(0f);
                return;
            }

            DistributeRootCredit();

            float windFactor = environment != null ? environment.WindFactor : 0.35f;

            float mainHeight = mainStem.CurrentHeight;
            float earlyPhase = Mathf.Clamp01(1f - mainHeight / 1.35f);
            GrowthResourceManager.Instance.SetEarlyShootPhase(earlyPhase);

            float resourceFactor = GrowthResourceManager.Instance.GetGrowthFactor();
            float linkedSpeed = ComputeLinkedShootSpeed(resourceFactor);
            float shadeAvoidance = GrowthResourceManager.Instance != null
                ? GrowthResourceManager.Instance.ShadeAvoidanceShootMultiplier
                : 1f;
            mainStem.SetEffectiveShootSpeed(linkedSpeed * shadeAvoidance);

            // Leaf placement runs in LateUpdate so it matches stem wind sway.
            mainBranch?.TickGrowth(windFactor, linkedSpeed, maxStemHeight, minStemWidth, maxStemWidth);

            for (int i = 0; i < lateralShoots.Count; i++)
            {
                ShootBranch shoot = lateralShoots[i];
                if (shoot == null)
                {
                    continue;
                }

                float dominanceScale = GetApicalGrowthScale(shoot);
                shoot.TickGrowth(
                    windFactor,
                    linkedSpeed * dominanceScale,
                    branchStemHeight,
                    minStemWidth,
                    maxStemWidth);
            }

        }

        public float ComputeLeafSunlightHarvest(float windFactor, float weatherFactor, float dayFactor)
        {
            CanopyShadeSystem shadeSystem = CanopyShadeSystem.Instance;
            if (mainStem == null)
            {
                ResolveMainStem();
            }

            if (mainLeaves == null)
            {
                EnsureMainLeaves();
            }

            float leafHarvest = 0f;
            if (mainLeaves != null && mainStem != null)
            {
                float shade = shadeSystem != null
                    ? shadeSystem.ComputeShadeAt(mainStem.GetTipWorldPosition(), mainStem.CurrentHeight)
                    : 0f;
                leafHarvest += mainLeaves.GetSunlightPerSecond(windFactor, weatherFactor, dayFactor)
                    * (1f - shade);
            }

            foreach (ShootBranch shoot in lateralShoots)
            {
                if (shoot?.Leaves == null)
                {
                    continue;
                }

                float shootHeight = shoot.CurrentHeight;
                float shade = shadeSystem != null
                    ? shadeSystem.ComputeShadeAt(shoot.GetTipWorldPosition(), shootHeight)
                    : 0f;
                leafHarvest += shoot.Leaves.GetSunlightPerSecond(windFactor, weatherFactor, dayFactor)
                    * (1f - shade);
            }

            return leafHarvest;
        }

        public void EnsureMainStemSetup()
        {
            ResolveMainStem();
            mainStem?.ResetAtSoil();

            if (rootNetwork != null)
            {
                lastTotalRootLength = rootNetwork.TotalRootLength;
            }

            EnsureMainLeaves();
            EnsureMainBranch();
            ConfigureShootPhases();
        }

        public float ComputeLinkedShootSpeed(float resourceFactor)
        {
            float load = ComputeGrowthLoad();
            float speciesScale = GrowthResourceManager.Instance != null
                ? GrowthResourceManager.Instance.GetShootGrowthMultiplier()
                : 1f;
            return shootSpeedFactor * speciesScale * Mathf.Clamp01(resourceFactor) / load;
        }

        public void ApplySpecies(FlowerSpeciesDefinition species)
        {
            if (species == null)
            {
                return;
            }

            maxStemHeight = species.maxStemHeight;
            branchStemHeight = Mathf.Max(minBranchHeight + 0.2f, species.maxStemHeight * 0.78f);

            if (mainStem != null)
            {
                mainStem.ApplySpecies(species);
            }

            Material stemMat = GrowStylizedMaterials.Stem;
            if (stemMat != null)
            {
                stemMat.SetColor("_BaseColor", species.stemColor);
                stemMat.SetColor("_Color", species.stemColor);
            }
        }

        void ConfigureShootPhases()
        {
            mainStem?.ConfigureGrowthPhases(
                shootHeightPhaseLength,
                minStemWidth,
                maxStemWidth,
                shootWidthGrowthRatio);

            for (int i = 0; i < lateralShoots.Count; i++)
            {
                ShootBranch shoot = lateralShoots[i];
                if (shoot == null)
                {
                    continue;
                }

                shoot.ConfigureGrowthPhases(shootHeightPhaseLength, shootWidthGrowthRatio);
            }
        }

        public int GetBranchDepth(ShootBranch source)
        {
            if (source == null || source == mainBranch)
            {
                return 0;
            }

            int depth = 0;
            ShootBranch current = source;
            while (current != null && current != mainBranch)
            {
                depth++;
                current = current.AnchorParentShoot;
            }

            return depth;
        }

        public void ConfigureForPlayer()
        {
            maxShoots = 0;
        }

        public bool CanBranch(ShootBranch source)
        {
            return source != null
                && source.CanGrow
                && source.CurrentHeight >= minBranchHeight
                && (maxShoots <= 0 || ShootCount < maxShoots)
                && GetBranchDepth(source) < maxBranchDepth;
        }

        public Vector3 GetUpwardBranchDirection(ShootBranch source)
        {
            return PeekBranchPlacement(source).GrowDirection;
        }

        public BranchPlacement PeekBranchPlacement(ShootBranch source)
        {
            if (source == null)
            {
                return default;
            }

            int sourceId = source.GetInstanceID();
            if (sourceId != branchPreviewSourceId)
            {
                branchPreviewSourceId = sourceId;
                branchPreviewAzimuth = StemBranchPlacement.PickAzimuthRadians();
            }

            return StemBranchPlacement.Compute(
                source,
                mainStem,
                mainBranch,
                branchPreviewAzimuth,
                branchUpwardBias);
        }

        public BranchPlacement RollBranchPlacement(ShootBranch source)
        {
            branchPreviewAzimuth = StemBranchPlacement.PickAzimuthRadians();
            branchPreviewSourceId = source != null ? source.GetInstanceID() : int.MinValue;
            return StemBranchPlacement.Compute(
                source,
                mainStem,
                mainBranch,
                branchPreviewAzimuth,
                branchUpwardBias);
        }

        public ShootBranch TryBranch(ShootBranch source)
        {
            if (!CanBranch(source))
            {
                return null;
            }

            ApplyApicalBranchTax(source);

            BranchPlacement placement = RollBranchPlacement(source);
            float inheritGirth = Mathf.Max(minStemWidth, source.CurrentGirth * 0.94f);
            ShootBranch first = CreateLateralShootAt(
                source,
                placement,
                ShootCount,
                branchStartReservoir,
                inheritGirth);

            // 30% chance: also grow a matching stem on the opposite side (one GP action).
            if (first != null
                && oppositeTwinBranchChance > 0f
                && Random.value < oppositeTwinBranchChance
                && CanBranch(source))
            {
                float oppositeAzimuth = placement.AzimuthRadians + Mathf.PI;
                BranchPlacement opposite = StemBranchPlacement.Compute(
                    source,
                    mainStem,
                    mainBranch,
                    oppositeAzimuth,
                    branchUpwardBias);
                CreateLateralShootAt(
                    source,
                    opposite,
                    ShootCount,
                    branchStartReservoir,
                    inheritGirth);
            }

            return first;
        }

        void ApplyApicalBranchTax(ShootBranch source)
        {
            if (source == null)
            {
                return;
            }

            if (source == mainBranch)
            {
                mainStem?.DrainGrowthReservoir(parentReservoirTax);
                return;
            }

            source.DrainReservoir(parentReservoirTax);
            mainStem?.DrainGrowthReservoir(mainStemReservoirTaxOnBranch);
        }

        float GetApicalGrowthScale(ShootBranch shoot)
        {
            int depth = GetBranchDepth(shoot);
            if (depth <= 1)
            {
                return 1f;
            }

            return Mathf.Pow(secondaryBranchGrowthScale, depth - 1);
        }

        void ResolveMainStem()
        {
            PlantCore plant = GetComponentInParent<PlantCore>();
            if (plant != null && plant.Stem != null)
            {
                mainStem = plant.Stem;
                return;
            }

            foreach (StemGrowth stem in GetComponentsInChildren<StemGrowth>(true))
            {
                if (stem.transform.parent == transform)
                {
                    mainStem = stem;
                    return;
                }
            }
        }

        void DistributeRootCredit()
        {
            if (rootNetwork == null)
            {
                return;
            }

            float totalLength = rootNetwork.TotalRootLength;
            float delta = Mathf.Max(0f, totalLength - lastTotalRootLength);
            lastTotalRootLength = totalLength;

            if (delta <= 0f)
            {
                return;
            }

            float credit = delta * rootCreditMultiplier;
            int lateralEligible = LateralEligibleShootCount;
            bool mainEligible = MainStemEligibleForCredit;

            if (!mainEligible && lateralEligible <= 0)
            {
                return;
            }

            float mainWeight = mainEligible ? apicalCreditPriority : 0f;
            float lateralWeight = lateralEligible * lateralCreditWeight;
            float totalWeight = mainWeight + lateralWeight;

            float mainShare = 0f;
            float perLateral = 0f;
            if (totalWeight <= 0.0001f)
            {
                return;
            }

            if (mainEligible)
            {
                mainShare = credit * (mainWeight / totalWeight);
            }

            if (lateralEligible > 0)
            {
                perLateral = (credit - mainShare) / lateralEligible;
            }

            if (mainEligible)
            {
                mainStem.AddGrowthCredit(mainShare);
            }

            for (int i = 0; i < lateralShoots.Count; i++)
            {
                ShootBranch shoot = lateralShoots[i];
                if (shoot != null && shoot.EligibleForGrowth(branchStemHeight))
                {
                    shoot.AddReservoir(perLateral);
                }
            }

            LogCredit(delta, credit, mainShare, perLateral, lateralEligible, mainEligible);
        }

        void LogCredit(
            float delta,
            float credit,
            float mainShare,
            float perLateral,
            int lateralCount,
            bool mainEligible)
        {
            if (!debugLogStemCredit)
            {
                return;
            }

            Debug.Log(
                $"[Grow:Shoot] Root credit delta={delta:F3} credit={credit:F3} " +
                $"main={mainShare:F3} perLateral={perLateral:F3} laterals={lateralCount} mainEligible={mainEligible}",
                this);
        }

        void PublishLeafSunlightHarvest(float windFactor)
        {
            float weatherFactor = environment != null ? environment.SunlightWeatherFactor : 0.65f;
            float dayFactor = dayNight != null ? dayNight.SunElevation01 : 1f;
            GrowthResourceManager.Instance.SetLeafSunlightHarvest(
                ComputeLeafSunlightHarvest(windFactor, weatherFactor, dayFactor));
        }

        void CacheStemTemplate()
        {
            StemGrowth template = GetComponentInChildren<StemGrowth>();
            if (template == null)
            {
                return;
            }

            LineRenderer templateLine = template.GetComponent<LineRenderer>();
            if (templateLine == null)
            {
                return;
            }

            if (templateLine.sharedMaterial != null)
            {
                stemMaterial = templateLine.sharedMaterial;
            }

            stemStartWidth = templateLine.startWidth;
            stemEndWidth = templateLine.endWidth;
        }

        void EnsureMainLeaves()
        {
            if (mainLeaves != null)
            {
                return;
            }

            foreach (LeafPair leaves in GetComponentsInChildren<LeafPair>(true))
            {
                if (leaves.transform.parent == transform && leaves.name == "Leaves")
                {
                    mainLeaves = leaves;
                    mainLeaves.SetHeightFraction(0.28f);
                    return;
                }
            }

            GameObject leafObject = new("Leaves");
            leafObject.transform.SetParent(transform, false);
            mainLeaves = leafObject.AddComponent<LeafPair>();
            mainLeaves.SetHeightFraction(0.28f);
        }

        void UpdateMainStemLeafRings(float mainHeight, float windFactor)
        {
            if (mainStem == null || mainHeight < firstLeafRingHeight)
            {
                return;
            }

            // How many rings should exist along the stem (first pair is mainLeaves at low fraction).
            int desiredExtra = Mathf.Clamp(
                Mathf.FloorToInt((mainHeight - firstLeafRingHeight) / Mathf.Max(0.2f, leafRingSpacing)),
                0,
                maxLeafRings - 1);

            while (mainStemLeafRings.Count < desiredExtra)
            {
                int index = mainStemLeafRings.Count;
                float frac = Mathf.Clamp01((firstLeafRingHeight + (index + 1) * leafRingSpacing) / Mathf.Max(0.5f, maxStemHeight));
                // Alternate around the stem a bit by using different fractions + yaw baked in LeafPair phases.
                frac = Mathf.Clamp(0.22f + (index + 1) * 0.12f, 0.22f, 0.9f);

                GameObject leafObject = new($"LeafRing_{index + 1}");
                leafObject.transform.SetParent(transform, false);
                LeafPair pair = leafObject.AddComponent<LeafPair>();
                pair.SetHeightFraction(frac);
                mainStemLeafRings.Add(pair);
            }

            float girth = mainStem.CurrentGirth;
            for (int i = 0; i < mainStemLeafRings.Count; i++)
            {
                LeafPair pair = mainStemLeafRings[i];
                if (pair == null)
                {
                    continue;
                }

                // Only show rings that are below the current tip.
                float frac = 0.22f + (i + 1) * 0.12f;
                float needHeight = frac * Mathf.Max(mainHeight, 0.5f);
                if (mainHeight < needHeight * 0.85f)
                {
                    pair.gameObject.SetActive(false);
                    continue;
                }

                pair.gameObject.SetActive(true);
                pair.UpdateWithStem(mainHeight, windFactor, girth, mainStem.transform);
            }
        }

        void EnsureMainBranch()
        {
            if (mainStem == null || mainBranch != null)
            {
                return;
            }

            GameObject hostObject = new("MainStemTip");
            hostObject.transform.SetParent(transform, false);
            mainBranch = hostObject.AddComponent<ShootBranch>();
            mainBranch.ConfigureGrowthPhases(shootHeightPhaseLength, shootWidthGrowthRatio);
            mainBranch.Initialize(
                mainStem,
                mainLeaves,
                managedExternally: true,
                minStemWidth: minStemWidth,
                maxStemWidth: maxStemWidth);
        }

        ShootBranch CreateLateralShootAt(
            ShootBranch source,
            BranchPlacement placement,
            int index,
            float startReservoir,
            float inheritGirth)
        {
            Vector3 forkWorld = placement.ForkWorld;
            Vector3 branchUp = placement.GrowDirection.sqrMagnitude > 0.0001f
                ? placement.GrowDirection.normalized
                : Vector3.up;
            Vector3 parentGrowDir = placement.ParentGrowDirection.sqrMagnitude > 0.0001f
                ? placement.ParentGrowDirection.normalized
                : Vector3.up;
            Quaternion shootRotation = Quaternion.FromToRotation(Vector3.up, branchUp);

            GameObject shootObject = new($"Shoot_{index}");
            shootObject.transform.SetParent(transform, false);
            shootObject.transform.SetPositionAndRotation(forkWorld, shootRotation);

            float parentGirth = source != null ? source.CurrentGirth : inheritGirth;
            float bridgeDepth = Mathf.Max(parentGirth * 0.85f, inheritGirth * 0.65f, 0.08f);
            StemForkBridge.Create(shootObject.transform, parentGrowDir, parentGirth, bridgeDepth);
            StemForkJunction.Create(shootObject.transform, Mathf.Max(inheritGirth, parentGirth * 0.9f));
            LateralStemLine stem = CreateLateralStem(shootObject.transform);
            stem.BindFork(forkWorld, branchUp);
            stem.SetForkOverlap(Mathf.Max(parentGirth * 0.35f, inheritGirth * 0.25f, 0.03f));
            LeafPair leaves = CreateLeaves(shootObject.transform);

            ShootBranch branch = shootObject.AddComponent<ShootBranch>();
            branch.ConfigureGrowthPhases(shootHeightPhaseLength, shootWidthGrowthRatio);
            branch.Initialize(
                stem,
                leaves,
                startReservoir,
                minStemWidth: minStemWidth,
                maxStemWidth: maxStemWidth,
                inheritGirth: inheritGirth);
            bool fromMainStem = source == mainBranch;
            float parentGirthAtFork = source != null ? source.CurrentGirth : inheritGirth;
            branch.BindAnchor(
                mainStem,
                fromMainStem ? null : source,
                source != null ? source.CurrentHeight : 0f,
                fromMainStem,
                placement.AzimuthRadians,
                parentGirthAtFork);
            lateralShoots.Add(branch);
            GrowRunController.Instance?.NotifyShootBranched(ShootCount);
            return branch;
        }

        LateralStemLine CreateLateralStem(Transform parent)
        {
            GameObject stemObject = new("Stem");
            stemObject.transform.SetParent(parent, false);

            LineRenderer line = stemObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(line, worldSpace: false);
            line.startWidth = stemStartWidth;
            line.endWidth = stemEndWidth;
            Material stylizedStem = GrowStylizedMaterials.StemLine;
            line.sharedMaterial = stylizedStem;
            stemMaterial = stylizedStem;

            return stemObject.AddComponent<LateralStemLine>();
        }

        static LeafPair CreateLeaves(Transform parent)
        {
            GameObject leafObject = new("Leaves");
            leafObject.transform.SetParent(parent, false);
            return leafObject.AddComponent<LeafPair>();
        }

    }
}
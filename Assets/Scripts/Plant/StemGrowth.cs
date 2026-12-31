using Grow.Audio;
using Grow.Core;
using Grow.Roots;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Main vertical stem only. Base pinned to soil; tip rises from root-fed reservoir.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class StemGrowth : MonoBehaviour, IStemVisual
    {
        [SerializeField] float shootSpeedFactor = 0.052f;
        [SerializeField] float maxHeight = 4f;
        [SerializeField] float minRootLengthBeforeGrowth = 0.28f;
        [SerializeField] float heightPhaseLength = 0.62f;
        [SerializeField] float widthGrowthRatio = 0.45f;
        [SerializeField] bool debugLog;
        [SerializeField] float debugLogInterval = 0.75f;

        LineRenderer line;
        StemTubeVisual stemTube;
        RootNetwork rootNetwork;
        readonly ShootGrowthPhase growthPhase = new();
        Vector3 soilWorld;
        float height;
        float growthReservoir;
        float effectiveShootSpeed;
        float nextDebugLogTime;
        bool surfaceViewVisible = true;
        bool phasesConfigured;
        float phaseMinWidth = 0.035f;
        float phaseMaxWidth = 0.13f;
        Vector3 tipSwayWorld;

        public float CurrentHeight => height;
        public float CurrentGirth => growthPhase.CurrentGirth;
        public bool IsThickening => growthPhase.IsThickening;
        public float MaxHeight => maxHeight;
        public float GrowthReservoir => growthReservoir;
        public bool CanAcceptGrowthCredit =>
            HasRootSupport && growthPhase.WantsGrowth(height, maxHeight);
        public bool HasRootSupport =>
            rootNetwork != null && rootNetwork.TotalRootLength >= minRootLengthBeforeGrowth;
        public bool IsActivelyGrowing =>
            HasRootSupport && growthReservoir > 0.001f && growthPhase.WantsGrowth(height, maxHeight);

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            StemLineVisual.Configure(line, worldSpace: false);
            stemTube = GetComponent<StemTubeVisual>();
            if (stemTube == null)
            {
                stemTube = gameObject.AddComponent<StemTubeVisual>();
            }

            stemTube.EnsureConfigured(GrowStylizedMaterials.Stem);

            growthPhase.Reset(phaseMinWidth, phaseMaxWidth, heightPhaseLength);
            phasesConfigured = true;
            ResolveRootNetwork();
            Log("Awake — stem component ready.");
        }

        public void SetSurfaceViewVisible(bool visible)
        {
            surfaceViewVisible = visible;
            ApplyAnimatedVisual();
        }

        void Update()
        {
            PlantCore ownerPlant = GetComponentInParent<PlantCore>();
            if (ownerPlant != null && ownerPlant.IsDead)
            {
                return;
            }

            if (!IsActivelyGrowing)
            {
                return;
            }

            GrowRunController run = GrowRunController.Instance;
            if (run != null && !run.AllowsGrowth)
            {
                return;
            }

            if (GrowthResourceManager.Instance == null)
            {
                return;
            }

            float resourceFactor = GrowthResourceManager.Instance.GetGrowthFactor();
            float speed = effectiveShootSpeed > 0f
                ? effectiveShootSpeed
                : shootSpeedFactor * resourceFactor;
            float growthDelta = Mathf.Min(growthReservoir, speed * Time.deltaTime);
            if (growthDelta <= 0f || !GrowthResourceManager.Instance.TrySpendForShootGrowth(Time.deltaTime))
            {
                return;
            }

            float previousHeight = height;
            ShootGrowthPhase.GrowthStep step = growthPhase.Apply(
                ref height,
                maxHeight,
                growthDelta,
                widthGrowthRatio,
                out float consumed);
            if (consumed <= 0.0001f)
            {
                return;
            }

            growthReservoir -= consumed;
            ApplyAnimatedVisual();

            if (step == ShootGrowthPhase.GrowthStep.Height && height > previousHeight + 0.0001f)
            {
                GrowAudioDirector.Instance?.PlayRustleForGrowth(height);
                MaybeLogGrowth(previousHeight);
            }
        }

        public void SetEffectiveShootSpeed(float speed)
        {
            effectiveShootSpeed = Mathf.Max(0f, speed);
        }

        public void ApplySpecies(FlowerSpeciesDefinition species)
        {
            if (species == null)
            {
                return;
            }

            maxHeight = species.maxStemHeight;
        }

        public void SetMaxHeight(float value)
        {
            maxHeight = Mathf.Max(0.2f, value);
            height = Mathf.Min(height, maxHeight);
        }

        public void ConfigureGrowthPhases(float heightSegmentLength, float minStemWidth, float maxStemWidth, float widthSpeedRatio)
        {
            heightPhaseLength = Mathf.Max(0.12f, heightSegmentLength);
            widthGrowthRatio = Mathf.Max(0.2f, widthSpeedRatio);
            phaseMinWidth = minStemWidth;
            phaseMaxWidth = maxStemWidth;
            growthPhase.Reset(phaseMinWidth, phaseMaxWidth, heightPhaseLength);
            phasesConfigured = true;
            SetGirth(growthPhase.CurrentGirth);
        }

        void LateUpdate()
        {
            Vector3 anchor = ResolveSoilWorld();
            if ((anchor - soilWorld).sqrMagnitude > 0.000001f)
            {
                Log($"Soil anchor moved {soilWorld} -> {anchor}");
                soilWorld = anchor;
            }

            if (surfaceViewVisible)
            {
                ApplyAnimatedVisual();
            }
        }

        /// <param name="pinLocalIdentity">
        /// Main stems pin to local zero on the plant crown. Lateral/NPC extras pass false
        /// so their intentional offset from the root origin is preserved.
        /// </param>
        public void ResetAtSoil(bool pinLocalIdentity = true)
        {
            height = 0f;
            growthReservoir = 0f;
            if (phasesConfigured)
            {
                growthPhase.Reset(phaseMinWidth, phaseMaxWidth, heightPhaseLength);
            }

            if (pinLocalIdentity)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
            }

            soilWorld = ResolveSoilWorld();
            ResolveRootNetwork();
            tipSwayWorld = Vector3.zero;
            ApplyAnimatedVisual();
            nextDebugLogTime = Time.time + 0.1f;

            Log(
                $"ResetAtSoil — soilWorld={soilWorld} plantPos={transform.root.position} " +
                $"stemLocalPos={transform.localPosition} lossyScale={transform.lossyScale}");
            LogLineEndpoints("after reset");
        }

        public void AddGrowthCredit(float amount)
        {
            if (amount <= 0f || !CanAcceptGrowthCredit)
            {
                return;
            }

            growthReservoir += amount;
            Log($"Root credit +{amount:F3} reservoir={growthReservoir:F3}");
        }

        public void DrainGrowthReservoir(float fraction)
        {
            if (fraction <= 0f)
            {
                return;
            }

            growthReservoir *= 1f - Mathf.Clamp01(fraction);
        }

        public void SetHeight(float value)
        {
            height = Mathf.Clamp(value, 0f, maxHeight);
            ApplyAnimatedVisual();
            LogLineEndpoints("SetHeight");
        }

        public void SetGirth(float baseWidth)
        {
            if (line == null)
            {
                return;
            }

            float pulse = PlantWindMotion.ComputeThickenPulse(growthPhase.IsThickening, GetInstanceID());
            float baseW = Mathf.Max(0.001f, baseWidth * pulse);
            float tipW = Mathf.Lerp(baseW * 0.8f, baseW * 0.92f, Mathf.Clamp01(height / 2.5f));
            StemLineVisual.SetTaperedThickness(line, baseW, tipW);
        }

        public void SetThickness(float baseWidth)
        {
            SetGirth(baseWidth);
        }

        public Vector3 GetTipWorldPosition()
        {
            // Always skyward from the crown — laterals use XZ offset, not lean, so tubes stay clean.
            return soilWorld + Vector3.up * GetWorldHeight() + tipSwayWorld;
        }

        public Vector3 GetSoilWorldPosition()
        {
            return soilWorld;
        }

        float GetWorldHeight()
        {
            return height * transform.lossyScale.y;
        }

        void ResolveRootNetwork()
        {
            if (rootNetwork != null)
            {
                return;
            }

            PlantCore plant = GetComponentInParent<PlantCore>();
            if (plant != null)
            {
                rootNetwork = plant.RootNetwork;
            }

            if (rootNetwork == null)
            {
                rootNetwork = GetComponentInParent<RootNetwork>();
            }
        }

        Vector3 ResolveSoilWorld()
        {
            // Always anchor to THIS plant's world origin + this stem's local XZ offset.
            // That keeps weed / rival / player crowns from collapsing onto one shared point.
            PlantCore plant = GetComponentInParent<PlantCore>();
            Vector3 plantPos;
            if (plant != null)
            {
                plantPos = plant.transform.position;
            }
            else
            {
                RootNetwork network = GetComponentInParent<RootNetwork>();
                plantPos = network != null ? network.transform.position : transform.position;
            }

            plantPos.y = 0f;

            Vector3 local = transform.localPosition;
            local.y = 0f;

            // If parented under AboveGround (local to plant), localPosition is the crown offset.
            // If nested deeper, still use horizontal offset from plant world pos.
            Vector3 world = transform.position;
            world.y = 0f;
            Vector3 offset = world - plantPos;
            offset.y = 0f;

            // Prefer explicit local offset when this stem is a direct/near child of AboveGround.
            if (local.sqrMagnitude > 0.0004f)
            {
                return plantPos + local;
            }

            if (offset.sqrMagnitude > 0.0004f)
            {
                return plantPos + offset;
            }

            return plantPos;
        }

        void ApplyAnimatedVisual()
        {
            if (!surfaceViewVisible)
            {
                line.enabled = false;
                stemTube?.Hide();
                return;
            }

            soilWorld = ResolveSoilWorld();

            float windFactor = PlantWindMotion.GetWindFactor();
            float worldHeight = GetWorldHeight();
            tipSwayWorld = PlantWindMotion.ComputeWorldTipSway(GetInstanceID(), worldHeight, windFactor);
            float baseRadius = Mathf.Max(0.002f, growthPhase.CurrentGirth * 0.5f);
            float tipRadius = Mathf.Max(0.002f, baseRadius * 0.82f);

            // Straight up from each stem's crown. Laterals separate via XZ offset only —
            // leaning the transform made StemTubeVisual look half-size / skewed.
            Vector3 tipWorld = soilWorld + Vector3.up * worldHeight + tipSwayWorld;
            stemTube?.SetWorldTube(soilWorld, tipWorld, baseRadius, tipRadius);

            StemLineVisual.ApplyStemLineMaterial(line);
            StemLineVisual.ApplySoilAnchored(line, soilWorld, worldHeight, tipSwayWorld);
            SetGirth(growthPhase.CurrentGirth);
            line.enabled = surfaceViewVisible && worldHeight > 0.001f;
        }

        void MaybeLogGrowth(float previousHeight)
        {
            if (!debugLog || Time.time < nextDebugLogTime)
            {
                return;
            }

            nextDebugLogTime = Time.time + debugLogInterval;
            Log(
                $"Growing — height {previousHeight:F3}->{height:F3} worldHeight={GetWorldHeight():F3} " +
                $"reservoir={growthReservoir:F3} rootLen={(rootNetwork != null ? rootNetwork.TotalRootLength : 0f):F3}");
            LogLineEndpoints("during growth");
        }

        void LogLineEndpoints(string context)
        {
            if (!debugLog || line == null || line.positionCount < 2)
            {
                return;
            }

            Vector3 basePos = line.GetPosition(0);
            Vector3 tipPos = line.GetPosition(1);
            float lineLength = Vector3.Distance(basePos, tipPos);
            Log(
                $"Line [{context}] useWorldSpace={line.useWorldSpace} " +
                $"base={basePos} tip={tipPos} length={lineLength:F3} " +
                $"baseBelowSoil={(basePos.y < soilWorld.y - 0.001f)}");
        }

        void Log(string message)
        {
            if (debugLog)
            {
                Debug.Log($"[Grow:Stem] {message}", this);
            }
        }
    }
}
using Grow.Audio;
using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    public class ShootBranch : MonoBehaviour
    {
        IStemVisual stem;
        LeafPair leaves;
        ShootTipHandle tipHandle;
        ShootGrowthPhase growthPhase = new();
        float shootReservoir;
        bool canGrow = true;
        bool growthPaused;
        bool externalGrowth;
        float heightPhaseLength = 0.45f;
        float widthGrowthRatio = 0.45f;
        float phaseMinWidth = 0.035f;
        float phaseMaxWidth = 0.13f;
        StemGrowth anchorMainStem;
        ShootBranch anchorParentShoot;
        float anchorHeightOnParent;
        float anchorAzimuthRadians;
        float anchorParentGirth;
        bool anchoredOnMainStem;
        bool hasAnchor;

        public IStemVisual Stem => stem;
        public ShootBranch AnchorParentShoot => anchorParentShoot;
        public LeafPair Leaves => leaves;
        public float CurrentHeight => stem != null ? stem.CurrentHeight : 0f;
        public float CurrentGirth => growthPhase.CurrentGirth;
        public bool IsThickening => growthPhase.IsThickening;
        public bool CanGrow => canGrow;
        public bool GrowthPaused => growthPaused;
        public float ShootReservoir => shootReservoir;
        public bool UsesExternalGrowth => externalGrowth;

        public bool EligibleForGrowth(float maxHeight) =>
            canGrow
            && !growthPaused
            && stem != null
            && !externalGrowth
            && growthPhase.WantsGrowth(stem.CurrentHeight, maxHeight);

        public bool IsActivelyGrowing(float maxHeight) =>
            EligibleForGrowth(maxHeight) && shootReservoir > 0.001f;

        public void ConfigureGrowthPhases(float heightSegmentLength, float widthSpeedRatio)
        {
            heightPhaseLength = Mathf.Max(0.12f, heightSegmentLength);
            widthGrowthRatio = Mathf.Max(0.15f, widthSpeedRatio);
        }

        public void Initialize(
            IStemVisual stemVisual,
            LeafPair leafPair,
            float startReservoir = 0f,
            bool managedExternally = false,
            float minStemWidth = 0.035f,
            float maxStemWidth = 0.13f,
            float inheritGirth = -1f)
        {
            stem = stemVisual;
            leaves = leafPair;
            shootReservoir = Mathf.Max(0f, startReservoir);
            externalGrowth = managedExternally;
            growthPaused = false;
            phaseMinWidth = minStemWidth;
            phaseMaxWidth = maxStemWidth;
            float startGirth = inheritGirth > 0f ? inheritGirth : minStemWidth;
            growthPhase.Begin(minStemWidth, maxStemWidth, heightPhaseLength, startGirth);
            stem?.SetGirth(growthPhase.CurrentGirth);
            EnsureTipHandle();
            RefreshLeaves(windFactor: 0f);
        }

        public void AddReservoir(float amount)
        {
            if (amount > 0f)
            {
                shootReservoir += amount;
            }
        }

        public void DrainReservoir(float fraction)
        {
            if (fraction <= 0f || externalGrowth)
            {
                return;
            }

            shootReservoir *= 1f - Mathf.Clamp01(fraction);
        }

        public void SetGrowthPaused(bool paused)
        {
            growthPaused = paused;
        }

        /// <summary>
        /// Change where *new* growth goes. Existing lateral path stays locked (no whole-stem pivot).
        /// </summary>
        public void CommitGrowDirection(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector3 dir = worldDirection.normalized;
            if (stem is LateralStemLine lateral)
            {
                // Path-based bend at the current tip — do not rotate the shoot root
                // (that was swinging the entire existing stem around the fork).
                lateral.CommitDirectionChange(dir);
                return;
            }

            transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        }

        public Vector3 GetTipWorldPosition()
        {
            if (stem != null)
            {
                return stem.GetTipWorldPosition();
            }

            return transform.position;
        }

        public Vector3 GetGrowDirection()
        {
            if (stem is LateralStemLine lateral)
            {
                return lateral.GetActiveGrowDirection();
            }

            return transform.up;
        }

        public void BindAnchor(
            StemGrowth mainStem,
            ShootBranch parentShoot,
            float heightOnParentAxis,
            bool onMainStem,
            float azimuthRadians,
            float parentGirthAtFork)
        {
            anchorMainStem = mainStem;
            anchorParentShoot = parentShoot;
            anchorHeightOnParent = heightOnParentAxis;
            anchorAzimuthRadians = azimuthRadians;
            anchorParentGirth = Mathf.Max(0.001f, parentGirthAtFork);
            anchoredOnMainStem = onMainStem;
            hasAnchor = onMainStem || parentShoot != null;
        }

        public void SyncAnchorPosition()
        {
            if (externalGrowth || !hasAnchor)
            {
                return;
            }

            float parentGirth = ResolveLiveParentGirth();
            transform.position = StemAnchor.ComputeWorld(
                anchorMainStem,
                anchorParentShoot,
                anchorHeightOnParent,
                anchoredOnMainStem,
                anchorAzimuthRadians,
                parentGirth);
        }

        float ResolveLiveParentGirth()
        {
            if (anchoredOnMainStem && anchorMainStem != null)
            {
                return anchorMainStem.CurrentGirth;
            }

            if (anchorParentShoot != null)
            {
                return anchorParentShoot.CurrentGirth;
            }

            return anchorParentGirth;
        }

        void LateUpdate()
        {
            UpdateTipHandle();
        }

        public void TickGrowth(
            float windFactor,
            float shootSpeedFactor,
            float maxHeight,
            float minStemWidth,
            float maxStemWidth)
        {
            if (stem == null)
            {
                return;
            }

            if (externalGrowth)
            {
                RefreshLeaves(windFactor);
                UpdateTipHandle();
                return;
            }

            float height = stem.CurrentHeight;

            if (canGrow
                && !growthPaused
                && shootReservoir > 0f
                && growthPhase.WantsGrowth(height, maxHeight)
                && GrowthResourceManager.Instance != null)
            {
                float speed = shootSpeedFactor;
                float growthDelta = Mathf.Min(shootReservoir, speed * Time.deltaTime);
                if (growthDelta > 0f && GrowthResourceManager.Instance.TrySpendForShootGrowth(Time.deltaTime))
                {
                    ShootGrowthPhase.GrowthStep step = growthPhase.Apply(
                        ref height,
                        maxHeight,
                        growthDelta,
                        widthGrowthRatio,
                        out float consumed);
                    if (consumed > 0.0001f)
                    {
                        shootReservoir -= consumed;
                        stem.SetHeight(height);
                        ApplyGirthToStem(windFactor, minStemWidth, maxStemWidth);

                        if (step == ShootGrowthPhase.GrowthStep.Height)
                        {
                            GrowAudioDirector.Instance?.PlayRustleForGrowth(height);
                        }
                    }
                }
            }

            ApplyGirthToStem(windFactor, minStemWidth, maxStemWidth);
            RefreshLeaves(windFactor);
            UpdateTipHandle();
        }

        public void RefreshLeafVisuals(float windFactor)
        {
            RefreshLeaves(windFactor);
        }

        void RefreshLeaves(float windFactor)
        {
            if (leaves == null || stem == null)
            {
                return;
            }

            float leafHeight = Mathf.Max(stem.CurrentHeight, 0.22f);
            float leafGirth = externalGrowth ? stem.CurrentGirth : growthPhase.CurrentGirth;
            // Use this shoot's transform so StemAnchor can resolve parent-shoot sway.
            leaves.UpdateWithStem(leafHeight, windFactor, leafGirth, transform);
        }

        void ApplyGirthToStem(float windFactor, float minStemWidth, float maxStemWidth)
        {
            if (stem == null)
            {
                return;
            }

            float girth = growthPhase.CurrentGirth;
            float windScale = Mathf.Lerp(0.94f, 1.06f, Mathf.Clamp01(windFactor));
            float thickenPulse = PlantWindMotion.ComputeThickenPulse(growthPhase.IsThickening, GetInstanceID());
            float baseWidth = girth * windScale * thickenPulse;
            float tipWidth = Mathf.Lerp(baseWidth * 0.78f, baseWidth * 0.9f, Mathf.Clamp01(stem.CurrentHeight / 2f));
            stem.SetGirth(baseWidth);
            if (stem is LateralStemLine lateral)
            {
                lateral.SetTaperedGirth(baseWidth, tipWidth);
            }
            else
            {
                stem.SetThickness(baseWidth);
            }
        }

        void ApplyStemThickness(float windFactor, float minStemWidth, float maxStemWidth)
        {
            ApplyGirthToStem(windFactor, minStemWidth, maxStemWidth);
        }

        void EnsureTipHandle()
        {
            if (tipHandle != null)
            {
                return;
            }

            GameObject tipObject = new("ShootTip");
            tipObject.transform.SetParent(transform, false);

            SphereCollider collider = tipObject.AddComponent<SphereCollider>();
            collider.radius = 0.28f;
            collider.isTrigger = true;

            tipHandle = tipObject.AddComponent<ShootTipHandle>();
            tipHandle.Bind(this);
            UpdateTipHandle();
        }

        void UpdateTipHandle()
        {
            if (tipHandle == null)
            {
                return;
            }

            tipHandle.transform.position = GetTipWorldPosition();
        }
    }
}
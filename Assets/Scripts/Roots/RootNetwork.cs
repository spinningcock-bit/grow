using System;
using System.Collections.Generic;
using Grow.Core;
using UnityEngine;

namespace Grow.Roots
{
    [DefaultExecutionOrder(-40)]
    public class RootNetwork : MonoBehaviour
    {
        [SerializeField] Material rootMaterial;
        [SerializeField] float segmentLength = 0.5f;
        [SerializeField] float segmentRadius = 0.14f;
        [SerializeField] int startingRootCount = 1;
        [SerializeField] float startSpreadAngle = 0f;
        [SerializeField] float initialRootLength = 0.06f;
        [SerializeField] float newTipLength = 0.06f;
        [SerializeField] bool splitSegmentsWhileGrowing;
        [SerializeField] int maxActiveBranches = 20;
        [SerializeField] float minBranchAngle = 6f;
        [SerializeField] bool autoBuildOnAwake;
        [Header("Surface detail")]
        [SerializeField] float squiggleRerollLength = 0.85f;

        public bool SplitSegmentsWhileGrowing => splitSegmentsWhileGrowing;
        public bool HasRoots => segments.Count > 0;
        public int MaxActiveBranches => maxActiveBranches;
        public int ActiveBranchCount => activeTips.Count;
        public int RemainingRootBranches => Mathf.Max(0, maxActiveBranches - activeTips.Count);
        public float InitialRootLength => initialRootLength;
        public float NewTipLength => newTipLength;
        /// <summary>Changes as total root length grows so squiggle marks re-roll.</summary>
        public int SquigglePatternSeed => squigglePatternSeed;

        readonly List<RootSegment> segments = new();
        readonly List<RootPathFollower> activeTips = new();
        RootPathFollower growingFollower;
        int squigglePatternSeed = 1;
        int lastSquiggleMilestone = -1;

        public IReadOnlyList<RootSegment> Segments => segments;
        public IReadOnlyList<RootPathFollower> ActiveTips => activeTips;
        public RootPathFollower GrowingFollower => growingFollower;
        public float SegmentLength => segmentLength;

        public event Action<RootPathFollower> BranchCreated;

        public float TotalRootLength
        {
            get
            {
                float total = 0f;
                foreach (RootSegment segment in segments)
                {
                    if (segment != null)
                    {
                        total += segment.FullLength;
                    }
                }

                return total;
            }
        }

        public bool IsGrowingFollower(RootPathFollower follower) => follower != null && follower == growingFollower;

        /// <summary>True if at least one tip can still dig (not battle-dead).</summary>
        public bool HasLivingTips()
        {
            for (int i = 0; i < activeTips.Count; i++)
            {
                RootPathFollower tip = activeTips[i];
                if (tip == null || tip.IsBattleDead || tip.TipSegment == null || tip.TipSegment.IsBattleDead)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        void Awake()
        {
            if (autoBuildOnAwake)
            {
                BuildStartingRoots();
            }
        }

        void LateUpdate()
        {
            UpdateSquigglePatternFromTotalLength();
        }

        void UpdateSquigglePatternFromTotalLength()
        {
            float interval = Mathf.Max(0.25f, squiggleRerollLength);
            int milestone = Mathf.FloorToInt(TotalRootLength / interval);
            if (milestone == lastSquiggleMilestone)
            {
                return;
            }

            lastSquiggleMilestone = milestone;
            // Stable but changing seed as the network grows longer.
            squigglePatternSeed = 17 + milestone * 131 + segments.Count * 7;
            for (int i = 0; i < segments.Count; i++)
            {
                segments[i]?.RefreshSquiggleMarks();
            }
        }

        public void ConfigureForWeed()
        {
            startingRootCount = 1;
            maxActiveBranches = 3;
            autoBuildOnAwake = false;
            segmentLength = 0.42f;
            segmentRadius = 0.1f;
            initialRootLength = 0.14f;
            newTipLength = 0.08f;
            startSpreadAngle = 0f;
            splitSegmentsWhileGrowing = false;
            minBranchAngle = 5f;
        }

        public void ConfigureForPlayer()
        {
            startingRootCount = 1;
            maxActiveBranches = 0;
            autoBuildOnAwake = false;
            segmentLength = 0.5f;
            segmentRadius = 0.14f;
            initialRootLength = 0.06f;
            newTipLength = 0.06f;
            startSpreadAngle = 0f;
            splitSegmentsWhileGrowing = false;
            minBranchAngle = 6f;
        }

        public void ConfigureForRival()
        {
            startingRootCount = 1;
            maxActiveBranches = 5;
            autoBuildOnAwake = false;
            segmentLength = 0.45f;
            segmentRadius = 0.11f;
            initialRootLength = 0.18f;
            newTipLength = 0.09f;
            startSpreadAngle = 0f;
            splitSegmentsWhileGrowing = false;
            minBranchAngle = 4f;
        }

        public void BuildStartingRoots()
        {
            ClearRoots();

            for (int i = 0; i < startingRootCount; i++)
            {
                Vector3 direction = Vector3.down;
                if (startingRootCount > 1)
                {
                    float angleStep = 360f / startingRootCount;
                    float yaw = angleStep * i;
                    Vector3 spreadDirection = Quaternion.Euler(0f, yaw, 0f) * Vector3.down;
                    direction = Vector3.Slerp(Vector3.down, spreadDirection, startSpreadAngle / 90f).normalized;
                }

                // Always spawn roots from plant world origin on the soil plane.
                Vector3 baseWorld = transform.position;
                baseWorld.y = 0f;
                RootSegment first = CreateSegmentAtJoint(baseWorld, direction, initialRootLength, null);
                RootPathFollower follower = first.gameObject.AddComponent<RootPathFollower>();
                follower.Initialize(this, first, direction);
                activeTips.Add(follower);
            }

            if (activeTips.Count > 0)
            {
                SetGrowingFollower(activeTips[0]);
            }
        }

        public void SetGrowingFollower(RootPathFollower follower)
        {
            if (follower == null || !activeTips.Contains(follower))
            {
                return;
            }

            growingFollower = follower;
        }

        public RootSegment CreateSegment(RootSegment parent, Vector3 growDirection)
        {
            return CreateSegmentAt(parent, parent.TipWorldPosition, growDirection);
        }

        public RootSegment CreateSegmentAt(RootSegment parent, Vector3 jointWorld, Vector3 growDirection)
        {
            return CreateSegmentAtJoint(jointWorld, growDirection, newTipLength, parent);
        }

        RootSegment CreateSegmentAtJoint(Vector3 jointWorld, Vector3 direction, float length, RootSegment parent)
        {
            Vector3 growDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.down;

            GameObject segmentObject = new(parent == null ? "RootSegment_Start" : "RootSegment");
            segmentObject.transform.SetParent(transform, false);

            Mesh artMesh = GrowArtLibrary.RootSegmentMesh;
            if (artMesh != null)
            {
                MeshFilter meshFilter = segmentObject.AddComponent<MeshFilter>();
                meshFilter.sharedMesh = artMesh;
                MeshRenderer meshRenderer = segmentObject.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = ResolveRootMaterial();
            }
            else
            {
                segmentObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                segmentObject.name = parent == null ? "RootSegment_Start" : "RootSegment";
                segmentObject.transform.SetParent(transform, false);
                Collider collider = segmentObject.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }
            }

            Light light = segmentObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.82f, 0.68f, 0.42f);
            light.intensity = 0.9f;
            light.range = 2.6f;
            light.shadows = LightShadows.None;

            RootSegment segment = segmentObject.AddComponent<RootSegment>();
            Material material = ResolveRootMaterial();
            Renderer segmentRenderer = segmentObject.GetComponent<Renderer>();
            if (segmentRenderer != null)
            {
                segmentRenderer.sharedMaterial = material;
            }

            segment.Configure(this, parent, length, segmentRadius, material);
            segment.SetPose(jointWorld, growDirection, length);

            if (parent != null)
            {
                parent.AttachChild(segment);
            }

            segment.SetAsTip(true);
            segments.Add(segment);
            return segment;
        }

        public void RegisterTip(RootPathFollower follower)
        {
            if (!activeTips.Contains(follower))
            {
                activeTips.Add(follower);
            }
        }

        public bool CanBranch(RootPathFollower sourceFollower)
        {
            return sourceFollower != null
                && sourceFollower.TipSegment != null
                && sourceFollower.TipSegment.IsTip
                && (maxActiveBranches <= 0 || activeTips.Count < maxActiveBranches);
        }

        public Vector3 GetHorizontalBranchDirection(RootPathFollower sourceFollower)
        {
            Vector3 growDirection = sourceFollower != null ? sourceFollower.GrowDirection.normalized : Vector3.down;
            Vector3 sideways = Vector3.Cross(Vector3.up, growDirection).normalized;
            if (sideways.sqrMagnitude < 0.01f)
            {
                sideways = Vector3.right;
            }

            int tipIndex = activeTips.IndexOf(sourceFollower);
            if (tipIndex % 2 == 1)
            {
                sideways = -sideways;
            }

            return (sideways + growDirection * 0.2f + Vector3.down * 0.45f).normalized;
        }

        public RootPathFollower TryHorizontalBranch(RootPathFollower sourceFollower)
        {
            return TryBranch(sourceFollower, GetHorizontalBranchDirection(sourceFollower));
        }

        public RootPathFollower TryBranch(RootPathFollower sourceFollower, Vector3 branchDirection)
        {
            if (!CanBranch(sourceFollower))
            {
                return null;
            }

            Vector3 originalDirection = sourceFollower.GrowDirection;
            Vector3 newDirection = branchDirection.sqrMagnitude > 0.0001f ? branchDirection.normalized : Vector3.down;
            float splitAngle = Vector3.Angle(originalDirection, newDirection);
            if (splitAngle < minBranchAngle)
            {
                return null;
            }

            RootSegment forkSegment = sourceFollower.TipSegment;
            Vector3 jointWorld = forkSegment.TipWorldPosition;
            forkSegment.SetLengthFromBase(forkSegment.FullLength);
            forkSegment.SetAsTip(false);

            RootSegment originalBranch = CreateSegmentAt(forkSegment, jointWorld, originalDirection);
            sourceFollower.ContinueFromFork(originalBranch, originalDirection);

            RootSegment newBranch = CreateSegmentAt(forkSegment, jointWorld, newDirection);
            RootPathFollower branchFollower = newBranch.gameObject.AddComponent<RootPathFollower>();
            branchFollower.Initialize(this, newBranch, newDirection);

            SetGrowingFollower(branchFollower);
            BranchCreated?.Invoke(branchFollower);
            return branchFollower;
        }

        public void ClearRoots()
        {
            foreach (RootSegment segment in segments)
            {
                if (segment != null)
                {
                    DestroyImmediate(segment.gameObject);
                }
            }

            foreach (RootSegment segment in GetComponentsInChildren<RootSegment>(true))
            {
                if (segment != null)
                {
                    DestroyImmediate(segment.gameObject);
                }
            }

            segments.Clear();
            activeTips.Clear();
            growingFollower = null;
        }

        public IEnumerable<Vector3> GetRevealSamplePoints()
        {
            foreach (RootSegment segment in segments)
            {
                if (segment == null)
                {
                    continue;
                }

                yield return segment.BaseWorldPosition;
                yield return segment.TipWorldPosition;
            }
        }

        public float GetSurfaceWorldY() => transform.position.y;

        public float GetDeepestDepthBelowSurface()
        {
            float surfaceY = GetSurfaceWorldY();
            float deepest = 0f;

            for (int i = 0; i < segments.Count; i++)
            {
                RootSegment segment = segments[i];
                if (segment == null)
                {
                    continue;
                }

                float baseDepth = surfaceY - segment.BaseWorldPosition.y;
                float tipDepth = surfaceY - segment.TipWorldPosition.y;
                deepest = Mathf.Max(deepest, baseDepth, tipDepth);
            }

            return Mathf.Max(0f, deepest);
        }

        public Vector3 GetDeepestTipWorldPosition()
        {
            float surfaceY = GetSurfaceWorldY();
            Vector3 deepestTip = transform.position;
            float maxDepth = 0f;

            for (int i = 0; i < segments.Count; i++)
            {
                RootSegment segment = segments[i];
                if (segment == null)
                {
                    continue;
                }

                Vector3 tip = segment.TipWorldPosition;
                float depth = surfaceY - tip.y;
                if (depth > maxDepth)
                {
                    maxDepth = depth;
                    deepestTip = tip;
                }
            }

            return deepestTip;
        }

        public Vector3 GetExplorationCenterWorld()
        {
            if (activeTips.Count == 0)
            {
                return transform.position;
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < activeTips.Count; i++)
            {
                RootPathFollower follower = activeTips[i];
                if (follower?.TipSegment == null)
                {
                    continue;
                }

                sum += follower.TipSegment.TipWorldPosition;
                count++;
            }

            return count > 0 ? sum / count : transform.position;
        }

        /// <summary>
        /// World point the underground camera should track — horizontal center of tips, vertical lead on deepest tip.
        /// </summary>
        public Vector3 GetExplorationCameraTarget(float verticalLead = 1.6f)
        {
            Vector3 center = GetExplorationCenterWorld();
            Vector3 deepestTip = GetDeepestTipWorldPosition();
            float targetY = deepestTip.y + verticalLead;
            float surfaceY = GetSurfaceWorldY();
            targetY = Mathf.Min(surfaceY - 0.35f, targetY);
            return new Vector3(center.x, targetY, center.z);
        }

        public void ApplyStylizedRootMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            rootMaterial = material;
            for (int i = 0; i < segments.Count; i++)
            {
                RootSegment segment = segments[i];
                if (segment == null)
                {
                    continue;
                }

                Renderer renderer = segment.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = material;
                }
            }
        }

        Material ResolveRootMaterial()
        {
            rootMaterial = GrowStylizedMaterials.Root;
            return rootMaterial;
        }
    }
}
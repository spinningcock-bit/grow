using System.Collections.Generic;
using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Lateral shoot stem rendered in world space from an anchored fork.
    /// Supports mid-growth direction changes: existing path stays locked; only new length follows the new heading.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class LateralStemLine : MonoBehaviour, IStemVisual
    {
        LineRenderer line;
        StemTubeVisual stemTube;
        float height;
        float baseGirth;
        float tipGirth;
        float baseOverlap;
        Vector3 forkWorld;
        Vector3 growDirectionWorld = Vector3.up;
        Vector3 tipSwayWorld;
        bool forkBound;
        bool surfaceViewVisible = true;

        /// <summary>
        /// Locked polyline offsets from the live fork (world axes). First point is always the fork (0).
        /// After a redirect, the tip at that moment is appended and further growth extends from there.
        /// </summary>
        readonly List<Vector3> lockedOffsets = new();

        /// <summary>Internal height already baked into <see cref="lockedOffsets"/>.</summary>
        float lockedHeight;

        const float MinVisibleWorldLength = 0.04f;
        const float MinBendDistance = 0.02f;

        // Scratch for building the live path without reallocating every frame when small.
        readonly List<Vector3> pathScratch = new(8);
        Vector3[] linePointsScratch = new Vector3[8];

        public float CurrentHeight => height;
        public float CurrentGirth => baseGirth;
        public bool IsThickening => false;

        public Vector3 GetActiveGrowDirection() =>
            growDirectionWorld.sqrMagnitude > 0.0001f ? growDirectionWorld.normalized : Vector3.up;

        public void SetSurfaceViewVisible(bool visible)
        {
            surfaceViewVisible = visible;
            ApplyAnimatedVisual();
        }

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            StemLineVisual.Configure(line, worldSpace: true);
            stemTube = GetComponent<StemTubeVisual>();
            if (stemTube == null)
            {
                stemTube = gameObject.AddComponent<StemTubeVisual>();
            }

            stemTube.EnsureConfigured(GrowStylizedMaterials.Stem);
            BindForkFromParent();
            ApplyAnimatedVisual();
        }

        void LateUpdate()
        {
            if (!forkBound)
            {
                BindForkFromParent();
            }

            ApplyAnimatedVisual();
        }

        public void BindFork(Vector3 worldFork, Vector3 worldGrowDirection)
        {
            forkWorld = worldFork;
            growDirectionWorld = worldGrowDirection.sqrMagnitude > 0.0001f
                ? worldGrowDirection.normalized
                : Vector3.up;
            forkBound = true;
            // Fresh bind keeps any existing bends relative to the new fork position.
            ApplyAnimatedVisual();
        }

        public void SetHeight(float value)
        {
            height = Mathf.Max(0f, value);
            ApplyAnimatedVisual();
        }

        public void SetGirth(float baseWidth)
        {
            baseGirth = Mathf.Max(0.001f, baseWidth);
            tipGirth = baseGirth * 0.84f;
            ApplyThickness();
            ApplyAnimatedVisual();
        }

        public void SetTaperedGirth(float baseWidth, float tipWidth)
        {
            baseGirth = Mathf.Max(0.001f, baseWidth);
            tipGirth = Mathf.Max(0.001f, tipWidth);
            ApplyThickness();
            ApplyAnimatedVisual();
        }

        public void SetThickness(float baseWidth)
        {
            SetGirth(baseWidth);
        }

        public void SetForkOverlap(float overlap)
        {
            baseOverlap = Mathf.Max(0f, overlap);
            ApplyAnimatedVisual();
        }

        /// <summary>
        /// Lock the current stem shape and grow only future length along <paramref name="worldDirection"/>.
        /// Does not rotate prior segments.
        /// </summary>
        public void CommitDirectionChange(Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector3 newDir = worldDirection.normalized;
            Vector3 tipOffset = GetTipOffsetNoSway();

            if (lockedOffsets.Count == 0)
            {
                lockedOffsets.Add(Vector3.zero);
            }

            Vector3 last = lockedOffsets[lockedOffsets.Count - 1];
            if ((tipOffset - last).sqrMagnitude >= MinBendDistance * MinBendDistance)
            {
                lockedOffsets.Add(tipOffset);
            }

            lockedHeight = height;
            growDirectionWorld = newDir;
            ApplyAnimatedVisual();
        }

        public Vector3 GetTipWorldPosition()
        {
            Vector3 fork = ResolveForkPosition();
            return fork + GetTipOffsetNoSway() + tipSwayWorld;
        }

        void BindForkFromParent()
        {
            Transform shootRoot = transform.parent;
            if (shootRoot == null)
            {
                return;
            }

            forkWorld = shootRoot.position;
            // Only seed the initial direction once — later redirects own growDirectionWorld.
            if (lockedOffsets.Count == 0 && height < 0.001f)
            {
                growDirectionWorld = shootRoot.up.sqrMagnitude > 0.0001f
                    ? shootRoot.up.normalized
                    : Vector3.up;
            }

            forkBound = true;
        }

        float GetStemScale()
        {
            return Mathf.Max(
                Mathf.Abs(transform.lossyScale.x),
                Mathf.Abs(transform.lossyScale.y),
                Mathf.Abs(transform.lossyScale.z),
                0.001f);
        }

        float GetWorldLength()
        {
            return height * GetStemScale();
        }

        Vector3 ResolveForkPosition()
        {
            Transform shootRoot = transform.parent;
            if (shootRoot != null)
            {
                return shootRoot.position;
            }

            return forkWorld;
        }

        Vector3 GetTipOffsetNoSway()
        {
            float scale = GetStemScale();
            Vector3 dir = GetActiveGrowDirection();

            if (lockedOffsets.Count == 0)
            {
                return dir * Mathf.Max(0f, height * scale);
            }

            Vector3 last = lockedOffsets[lockedOffsets.Count - 1];
            float extraHeight = Mathf.Max(0f, height - lockedHeight);
            return last + dir * (extraHeight * scale);
        }

        void BuildPathOffsets(List<Vector3> into)
        {
            into.Clear();
            if (lockedOffsets.Count == 0)
            {
                into.Add(Vector3.zero);
                into.Add(GetTipOffsetNoSway());
                return;
            }

            for (int i = 0; i < lockedOffsets.Count; i++)
            {
                into.Add(lockedOffsets[i]);
            }

            Vector3 tip = GetTipOffsetNoSway();
            Vector3 last = into[into.Count - 1];
            if ((tip - last).sqrMagnitude > 0.000001f)
            {
                into.Add(tip);
            }
        }

        void ApplyThickness()
        {
            if (line != null)
            {
                StemLineVisual.SetTaperedThickness(line, baseGirth, tipGirth);
            }
        }

        void ApplyAnimatedVisual()
        {
            if (!surfaceViewVisible || AboveGroundVisibility.SurfaceVisible == false)
            {
                if (line != null)
                {
                    line.enabled = false;
                }

                stemTube?.Hide();
                return;
            }

            if (!forkBound && transform.parent == null)
            {
                return;
            }

            Vector3 fork = ResolveForkPosition();
            BuildPathOffsets(pathScratch);

            float windFactor = PlantWindMotion.GetWindFactor();
            float worldLength = Mathf.Max(GetWorldLength(), MinVisibleWorldLength);
            tipSwayWorld = PlantWindMotion.ComputeWorldTipSway(GetInstanceID(), worldLength, windFactor);

            int count = pathScratch.Count;
            if (count < 2)
            {
                if (line != null)
                {
                    line.enabled = false;
                }

                stemTube?.Hide();
                return;
            }

            EnsureScratch(count);

            Vector3 dir0 = GetActiveGrowDirection();
            if (pathScratch.Count >= 2 && (pathScratch[1] - pathScratch[0]).sqrMagnitude > 0.0001f)
            {
                dir0 = (pathScratch[1] - pathScratch[0]).normalized;
            }

            // Slight pull-back at base for fork blend, along first segment only.
            linePointsScratch[0] = fork + pathScratch[0] - dir0 * baseOverlap;
            for (int i = 1; i < count; i++)
            {
                linePointsScratch[i] = fork + pathScratch[i];
            }

            // Tip sway only — keeps locked body stable.
            linePointsScratch[count - 1] += tipSwayWorld;

            float baseRadius = Mathf.Max(0.001f, baseGirth * 0.5f);
            float tipRadius = Mathf.Max(0.001f, tipGirth * 0.5f);

            stemTube?.SetWorldPolyline(linePointsScratch, count, baseRadius, tipRadius);

            StemLineVisual.ApplyStemLineMaterial(line);
            line.useWorldSpace = true;
            line.enabled = worldLength + baseOverlap > 0.001f;
            line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                line.SetPosition(i, linePointsScratch[i]);
            }

            ApplyThickness();
        }

        void EnsureScratch(int count)
        {
            if (linePointsScratch.Length < count)
            {
                linePointsScratch = new Vector3[count + 4];
            }
        }
    }
}

using UnityEngine;

namespace Grow.Plant
{
    public struct BranchPlacement
    {
        public Vector3 ForkWorld;
        public Vector3 GrowDirection;
        public Vector3 ParentGrowDirection;
        public float AzimuthRadians;
    }

    /// <summary>
    /// Picks a radial slot around the parent stem and builds fork pose + grow direction.
    /// </summary>
    public static class StemBranchPlacement
    {
        const float QuarterTurn = Mathf.PI * 0.5f;
        const float AzimuthJitter = 0.14f;

        public static float PickAzimuthRadians()
        {
            int side = Random.Range(0, 4);
            float baseAngle = side * QuarterTurn;
            return baseAngle + Random.Range(-AzimuthJitter, AzimuthJitter);
        }

        public static BranchPlacement Compute(
            ShootBranch source,
            StemGrowth mainStem,
            ShootBranch mainBranch,
            float azimuthRadians,
            float upwardBias = 0.5f)
        {
            BranchPlacement placement = new()
            {
                AzimuthRadians = azimuthRadians
            };

            float parentGirth = source != null ? source.CurrentGirth : 0.048f;
            float stemScale = ResolveStemScale(source, mainStem, mainBranch);
            float surfaceRadius = Mathf.Max(0.001f, parentGirth * 0.5f * stemScale);

            ResolveStemBasis(source, mainStem, mainBranch, out Vector3 stemUp, out Vector3 stemRight, out Vector3 stemForward);
            Vector3 radial = (stemRight * Mathf.Cos(azimuthRadians) + stemForward * Mathf.Sin(azimuthRadians)).normalized;

            Vector3 centerFork = ResolveCenterFork(source, mainStem, mainBranch);
            placement.ForkWorld = centerFork + radial * surfaceRadius;
            placement.GrowDirection = BuildGrowDirection(stemUp, radial, upwardBias);
            placement.ParentGrowDirection = ResolveParentGrowDirection(
                source,
                mainBranch,
                placement.ForkWorld,
                centerFork,
                radial);
            return placement;
        }

        public static Vector3 BuildGrowDirection(Vector3 stemUp, Vector3 outward, float upwardBias = 0.55f)
        {
            Vector3 up = stemUp.sqrMagnitude > 0.0001f ? stemUp.normalized : Vector3.up;
            Vector3 outNorm = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.forward;
            float upward = Mathf.Clamp01(upwardBias);
            return (up * upward + outNorm * (1f - upward)).normalized;
        }

        static Vector3 ResolveCenterFork(ShootBranch source, StemGrowth mainStem, ShootBranch mainBranch)
        {
            if (source == null)
            {
                return Vector3.zero;
            }

            float windFactor = PlantWindMotion.GetWindFactor();
            float anchorHeight = source.CurrentHeight;

            if (source == mainBranch && mainStem != null)
            {
                return StemAnchor.ComputeOnMainStem(mainStem, anchorHeight, windFactor);
            }

            return StemAnchor.ComputeOnParentShoot(source, anchorHeight, windFactor);
        }

        static float ResolveStemScale(ShootBranch source, StemGrowth mainStem, ShootBranch mainBranch)
        {
            if (source == mainBranch && mainStem != null)
            {
                return Mathf.Max(Mathf.Abs(mainStem.transform.lossyScale.y), 0.001f);
            }

            return source != null
                ? Mathf.Max(
                    Mathf.Abs(source.transform.lossyScale.x),
                    Mathf.Abs(source.transform.lossyScale.y),
                    Mathf.Abs(source.transform.lossyScale.z),
                    0.001f)
                : 1f;
        }

        static void ResolveStemBasis(
            ShootBranch source,
            StemGrowth mainStem,
            ShootBranch mainBranch,
            out Vector3 stemUp,
            out Vector3 stemRight,
            out Vector3 stemForward)
        {
            if (source == mainBranch || source == null)
            {
                stemUp = Vector3.up;
                stemForward = Quaternion.Euler(0f, mainStem != null ? mainStem.transform.eulerAngles.y : 0f, 0f) * Vector3.forward;
                if (stemForward.sqrMagnitude < 0.0001f)
                {
                    stemForward = Vector3.forward;
                }

                stemForward.Normalize();
                stemRight = Vector3.Cross(stemUp, stemForward).normalized;
                return;
            }

            Transform frame = source.transform;
            stemUp = frame.up.sqrMagnitude > 0.0001f ? frame.up.normalized : Vector3.up;
            Vector3 forward = Vector3.Cross(stemUp, frame.right);
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.Cross(stemUp, Vector3.forward);
            }

            forward.Normalize();
            stemRight = Vector3.Cross(stemUp, forward).normalized;
            stemForward = forward;
        }

        static Vector3 ResolveParentGrowDirection(
            ShootBranch source,
            ShootBranch mainBranch,
            Vector3 forkWorld,
            Vector3 centerFork,
            Vector3 radial)
        {
            if (source == null)
            {
                return Vector3.up;
            }

            if (source == mainBranch)
            {
                Vector3 inward = centerFork - forkWorld;
                if (inward.sqrMagnitude > 0.0001f)
                {
                    return inward.normalized;
                }

                return -radial.sqrMagnitude > 0.0001f ? -radial.normalized : Vector3.up;
            }

            return source.GetGrowDirection();
        }
    }
}
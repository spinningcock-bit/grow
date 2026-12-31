using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Computes world anchor points along a stem axis including wind sway.
    /// </summary>
    public static class StemAnchor
    {
        public static Vector3 ComputeWorld(
            StemGrowth mainStem,
            ShootBranch parentShoot,
            float heightOnParentAxis,
            bool anchoredOnMainStem,
            float azimuthRadians = 0f,
            float parentGirth = 0.048f)
        {
            float windFactor = PlantWindMotion.GetWindFactor();
            Vector3 center;

            if (anchoredOnMainStem && mainStem != null)
            {
                center = ComputeOnMainStem(mainStem, heightOnParentAxis, windFactor);
                ApplyRadialOffset(
                    mainStem.transform,
                    true,
                    mainStem,
                    azimuthRadians,
                    parentGirth,
                    ref center);
                return center;
            }

            if (parentShoot != null)
            {
                center = ComputeOnParentShoot(parentShoot, heightOnParentAxis, windFactor);
                ApplyRadialOffset(
                    parentShoot.transform,
                    false,
                    mainStem,
                    azimuthRadians,
                    parentGirth,
                    ref center);
                return center;
            }

            return Vector3.zero;
        }

        static void ApplyRadialOffset(
            Transform parentFrame,
            bool onMainStem,
            StemGrowth mainStem,
            float azimuthRadians,
            float parentGirth,
            ref Vector3 center)
        {
            if (parentGirth <= 0.001f)
            {
                return;
            }

            float stemScale = onMainStem && mainStem != null
                ? Mathf.Max(Mathf.Abs(mainStem.transform.lossyScale.y), 0.001f)
                : Mathf.Max(
                    Mathf.Abs(parentFrame.lossyScale.x),
                    Mathf.Abs(parentFrame.lossyScale.y),
                    Mathf.Abs(parentFrame.lossyScale.z),
                    0.001f);
            float surfaceRadius = Mathf.Max(0.001f, parentGirth * 0.5f * stemScale);

            ResolveStemBasis(parentFrame, onMainStem, mainStem, out Vector3 stemUp, out Vector3 stemRight, out Vector3 stemForward);
            Vector3 radial = (stemRight * Mathf.Cos(azimuthRadians) + stemForward * Mathf.Sin(azimuthRadians)).normalized;
            center += radial * surfaceRadius;
        }

        static void ResolveStemBasis(
            Transform frame,
            bool onMainStem,
            StemGrowth mainStem,
            out Vector3 stemUp,
            out Vector3 stemRight,
            out Vector3 stemForward)
        {
            if (onMainStem)
            {
                stemUp = Vector3.up;
                float yaw = mainStem != null ? mainStem.transform.eulerAngles.y : frame.eulerAngles.y;
                stemForward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                if (stemForward.sqrMagnitude < 0.0001f)
                {
                    stemForward = Vector3.forward;
                }

                stemForward.Normalize();
                stemRight = Vector3.Cross(stemUp, stemForward).normalized;
                return;
            }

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

        public static Vector3 ComputeOnMainStem(StemGrowth mainStem, float internalHeight, float windFactor)
        {
            float stemScale = Mathf.Max(Mathf.Abs(mainStem.transform.lossyScale.y), 0.001f);
            float worldHeight = internalHeight * stemScale;
            Vector3 sway = PlantWindMotion.ComputeWorldTipSway(mainStem.GetInstanceID(), worldHeight, windFactor);
            return mainStem.GetSoilWorldPosition() + Vector3.up * worldHeight + sway;
        }

        public static Vector3 ComputeOnParentShoot(ShootBranch parentShoot, float internalHeight, float windFactor)
        {
            Transform parent = parentShoot.transform;
            float stemScale = Mathf.Max(
                Mathf.Abs(parent.lossyScale.x),
                Mathf.Abs(parent.lossyScale.y),
                Mathf.Abs(parent.lossyScale.z),
                0.001f);
            float worldHeight = internalHeight * stemScale;
            int swayId = ResolveSwayInstanceId(parent);
            Vector3 sway = PlantWindMotion.ComputeWorldTipSway(swayId, worldHeight, windFactor);
            return parent.position + parent.up * worldHeight + sway;
        }

        public static int ResolveSwayInstanceId(Transform frame)
        {
            if (frame == null)
            {
                return 0;
            }

            StemGrowth mainStem = frame.GetComponent<StemGrowth>();
            if (mainStem != null)
            {
                return mainStem.GetInstanceID();
            }

            ShootBranch shoot = frame.GetComponent<ShootBranch>();
            if (shoot?.Stem is Component stemComponent)
            {
                return stemComponent.GetInstanceID();
            }

            LateralStemLine lateral = frame.GetComponentInChildren<LateralStemLine>();
            if (lateral != null)
            {
                return lateral.GetInstanceID();
            }

            return frame.GetInstanceID();
        }
    }
}
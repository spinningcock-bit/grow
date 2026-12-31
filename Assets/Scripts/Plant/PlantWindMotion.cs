using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Shared procedural wind / growth motion helpers for plant visuals.
    /// </summary>
    public static class PlantWindMotion
    {
        public static float GetWindFactor()
        {
            EnvironmentController environment = Object.FindFirstObjectByType<EnvironmentController>();
            return environment != null ? environment.WindFactor : 0.35f;
        }

        public static float PhaseSeed(Component component) =>
            component != null ? component.GetInstanceID() * 0.013f : 0f;

        public static Vector3 ComputeWorldTipSway(int instanceId, float height, float windFactor, float strength = 0.09f)
        {
            if (height <= 0.001f)
            {
                return Vector3.zero;
            }

            float phase = instanceId * 0.013f;
            float time = Time.time;
            float scale = strength * height * Mathf.Lerp(0.3f, 1f, windFactor);
            float x = Mathf.Sin(time * (1.05f + windFactor * 1.6f) + phase) * scale;
            float z = Mathf.Sin(time * (0.82f + windFactor * 1.25f) + phase + 1.65f) * scale * 0.72f;
            return new Vector3(x, 0f, z);
        }

        public static Vector3 ComputeLocalTipSway(Transform stemTransform, float height, float windFactor, float strength = 0.09f)
        {
            if (stemTransform == null || height <= 0.001f)
            {
                return Vector3.zero;
            }

            Vector3 worldSway = ComputeWorldTipSway(stemTransform.GetInstanceID(), height, windFactor, strength);
            return stemTransform.InverseTransformDirection(worldSway);
        }

        public static float ComputeThickenPulse(bool thickening, int instanceId)
        {
            if (!thickening)
            {
                return 1f;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f + instanceId * 0.02f);
            return Mathf.Lerp(1f, 1.09f, pulse);
        }

        public static float ComputeRustleBoost(float rustleTimer) =>
            rustleTimer > 0f ? Mathf.Exp(-rustleTimer * 3.8f) * 14f : 0f;
    }
}
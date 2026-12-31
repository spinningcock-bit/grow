using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Short world-space stem segment that extends from a fork back into the parent shoot axis.
    /// </summary>
    public class StemForkBridge : MonoBehaviour
    {
        Vector3 parentGrowDir = Vector3.up;
        float depth = 0.04f;
        float girth = 0.05f;
        LineRenderer line;
        StemTubeVisual tube;

        public static StemForkBridge Create(Transform shootRoot, Vector3 parentGrowDirection, float girth, float depth)
        {
            GameObject bridgeObject = new("ForkBridge");
            bridgeObject.transform.SetParent(shootRoot, false);
            bridgeObject.transform.localPosition = Vector3.zero;
            bridgeObject.transform.localRotation = Quaternion.identity;

            StemForkBridge bridge = bridgeObject.AddComponent<StemForkBridge>();
            bridge.parentGrowDir = parentGrowDirection.sqrMagnitude > 0.0001f
                ? parentGrowDirection.normalized
                : Vector3.up;
            bridge.depth = Mathf.Max(0.02f, depth);
            bridge.girth = Mathf.Max(0.02f, girth);
            bridge.EnsureVisuals();
            bridge.ApplyVisual();
            return bridge;
        }

        void EnsureVisuals()
        {
            line = gameObject.AddComponent<LineRenderer>();
            StemLineVisual.Configure(line, worldSpace: true);
            tube = gameObject.AddComponent<StemTubeVisual>();
            tube.EnsureConfigured(GrowStylizedMaterials.Stem);
        }

        void LateUpdate()
        {
            ApplyVisual();
        }

        void ApplyVisual()
        {
            Transform shootRoot = transform.parent;
            Vector3 forkWorld = shootRoot != null ? shootRoot.position : transform.position;
            Vector3 axis = parentGrowDir.sqrMagnitude > 0.0001f ? parentGrowDir.normalized : Vector3.up;
            Vector3 baseWorld = forkWorld - axis * depth;
            float baseRadius = girth * 0.5f;
            float tipRadius = baseRadius * 0.94f;

            tube?.SetWorldTube(baseWorld, forkWorld, baseRadius, tipRadius);
            StemLineVisual.ApplyStemLineMaterial(line);
            StemLineVisual.SetTaperedThickness(line, girth, tipRadius * 2f);
            line.useWorldSpace = true;
            line.enabled = true;
            line.SetPosition(0, baseWorld);
            line.SetPosition(1, forkWorld);
        }
    }
}
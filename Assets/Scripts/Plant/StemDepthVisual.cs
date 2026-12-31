using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Adds cross-section depth lines so stems read rounder instead of paper-thin.
    /// </summary>
    [DisallowMultipleComponent]
    public class StemDepthVisual : MonoBehaviour
    {
        [SerializeField] float widthScale = 0.82f;
        [SerializeField] float depthColorScale = 0.68f;
        [SerializeField] float[] depthYaws = { 45f, 90f, 135f };

        LineRenderer primary;
        LineRenderer[] depthLines;

        void Awake()
        {
            primary = GetComponent<LineRenderer>();
            EnsureDepthLines();
        }

        void LateUpdate()
        {
            if (primary == null || depthLines == null)
            {
                return;
            }

            for (int i = 0; i < depthLines.Length; i++)
            {
                LineRenderer depth = depthLines[i];
                if (depth == null)
                {
                    continue;
                }

                depth.enabled = primary.enabled;
                depth.useWorldSpace = primary.useWorldSpace;
                depth.positionCount = primary.positionCount;
                for (int p = 0; p < primary.positionCount; p++)
                {
                    depth.SetPosition(p, primary.GetPosition(p));
                }

                depth.startWidth = primary.startWidth * widthScale;
                depth.endWidth = primary.endWidth * widthScale;
                depth.startColor = ScaleColor(primary.startColor, depthColorScale);
                depth.endColor = ScaleColor(primary.endColor, depthColorScale);
                StemLineVisual.ApplyStemLineMaterial(depth);
            }
        }

        static Color ScaleColor(Color color, float scale)
        {
            return new Color(color.r * scale, color.g * scale, color.b * scale, color.a);
        }

        void EnsureDepthLines()
        {
            if (depthYaws == null || depthYaws.Length == 0)
            {
                depthYaws = new[] { 0f, 60f, 120f };
            }

            depthLines = new LineRenderer[depthYaws.Length];
            for (int i = 0; i < depthYaws.Length; i++)
            {
                string childName = $"StemDepth_{i}";
                Transform existing = transform.Find(childName);
                LineRenderer depth;
                if (existing != null)
                {
                    depth = existing.GetComponent<LineRenderer>();
                }
                else
                {
                    GameObject depthObject = new(childName);
                    depthObject.transform.SetParent(transform, false);
                    depthObject.transform.localRotation = Quaternion.Euler(0f, depthYaws[i], 0f);
                    depth = depthObject.AddComponent<LineRenderer>();
                }

                if (depth != null && primary != null)
                {
                    StemLineVisual.Configure(depth, primary.useWorldSpace);
                    depth.sortingOrder = primary.sortingOrder - 1;
                }

                depthLines[i] = depth;
            }
        }
    }
}
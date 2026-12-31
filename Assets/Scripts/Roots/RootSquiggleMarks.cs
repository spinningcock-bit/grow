using Grow.Core;
using UnityEngine;

namespace Grow.Roots
{
    /// <summary>
    /// Cute little curly tendrils that stick OUT from the root surface —
    /// light cream/peach root-color squiggles with a tiny tip bead.
    /// </summary>
    [DisallowMultipleComponent]
    public class RootSquiggleMarks : MonoBehaviour
    {
        [SerializeField] int markCount = 3;
        [SerializeField] int pointsPerMark = 10;
        [SerializeField] float width = 0.014f;
        [SerializeField] float stickOut = 0.1f;
        [SerializeField] float curlAmp = 0.055f;
        [SerializeField] float lighten = 0.55f;

        readonly System.Collections.Generic.List<LineRenderer> lines = new();
        readonly System.Collections.Generic.List<Transform> tipBeads = new();
        int lastPatternSeed = int.MinValue;
        Material sharedMarkMaterial;
        Material sharedBeadMaterial;

        public void Rebuild(RootSegment segment, int patternSeed)
        {
            if (segment == null)
            {
                return;
            }

            lastPatternSeed = patternSeed;
            EnsureMarkCount(markCount);
            EnsureMaterial(segment);

            float length = Mathf.Max(0.04f, segment.FullLength);
            float rootRadius = Mathf.Max(0.03f, segment.SegmentRadius);
            Vector3 basePos = segment.BaseWorldPosition;
            Vector3 axis = segment.GrowAxisWorld.sqrMagnitude > 0.0001f
                ? segment.GrowAxisWorld.normalized
                : Vector3.down;

            Vector3 side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 0.01f)
            {
                side = Vector3.Cross(axis, Vector3.right);
            }

            side.Normalize();
            Vector3 binormal = Vector3.Cross(axis, side).normalized;

            for (int m = 0; m < lines.Count; m++)
            {
                LineRenderer line = lines[m];
                if (line == null)
                {
                    continue;
                }

                int seed = patternSeed * 73856093 ^ segment.GetInstanceID() * 19349663 ^ (m + 1) * 83492791;

                float anchorT = Mathf.Lerp(0.15f, 0.9f, Hash01(seed, 1));
                float angle = Hash01(seed, 2) * Mathf.PI * 2f;
                Vector3 outward = (side * Mathf.Cos(angle) + binormal * Mathf.Sin(angle)).normalized;

                // Start clearly outside the root surface.
                float surfaceR = rootRadius * 1.12f + 0.018f;

                // Random size mix: short nubs, medium whiskers, occasional longer curls.
                float sizeRoll = Hash01(seed, 3);
                float lengthScale = sizeRoll < 0.35f
                    ? Mathf.Lerp(0.45f, 0.75f, Hash01(seed, 10))   // short
                    : sizeRoll < 0.75f
                        ? Mathf.Lerp(0.85f, 1.25f, Hash01(seed, 11)) // medium
                        : Mathf.Lerp(1.4f, 2.15f, Hash01(seed, 12)); // longer ones
                float reach = stickOut * lengthScale;
                float phase = Hash01(seed, 4) * Mathf.PI * 2f;
                float freq = Mathf.Lerp(2.2f, 4.4f, Hash01(seed, 5));
                float amp = curlAmp * lengthScale * Mathf.Lerp(0.75f, 1.2f, Hash01(seed, 6));
                Vector3 along = Vector3.Cross(axis, outward).normalized;
                if (along.sqrMagnitude < 0.01f)
                {
                    along = side;
                }

                // Longer marks get a few more points so they stay smooth.
                int points = Mathf.Clamp(Mathf.RoundToInt(pointsPerMark * Mathf.Lerp(0.75f, 1.35f, lengthScale / 2f)), 6, 14);
                line.positionCount = points;
                float widthScale = Mathf.Lerp(0.75f, 1.25f, Hash01(seed, 7)) * Mathf.Lerp(0.85f, 1.15f, lengthScale / 2f);
                line.widthMultiplier = width * widthScale;
                // Thick at root, thin at tip — little whisker.
                line.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.55f, 0.85f),
                    new Keyframe(1f, 0.35f));

                Vector3 tipPos = surfaceStart(basePos, axis, length, anchorT, outward, surfaceR);
                for (int i = 0; i < points; i++)
                {
                    float u = i / (float)(points - 1);
                    float outDist = surfaceR + u * reach;
                    float swirl = Mathf.Sin(u * freq * Mathf.PI * 2f + phase) * amp * (0.4f + u * 0.9f);
                    float swirl2 = Mathf.Cos(u * freq * 1.55f * Mathf.PI + phase * 0.8f) * amp * 0.65f * u;
                    float alongRoot = Mathf.Sin(u * Mathf.PI) * (Hash01(seed, 8) - 0.5f) * 0.1f * length;

                    Vector3 pos = basePos
                        + axis * (anchorT * length + alongRoot)
                        + outward * outDist
                        + along * swirl
                        + axis * swirl2 * 0.55f;
                    line.SetPosition(i, pos);
                    tipPos = pos;
                }

                bool show = length > 0.08f;
                line.enabled = show;

                if (m < tipBeads.Count && tipBeads[m] != null)
                {
                    tipBeads[m].gameObject.SetActive(show);
                    tipBeads[m].position = tipPos;
                    // Bead scales with mark size.
                    float bead = Mathf.Lerp(0.022f, 0.045f, lengthScale / 2.15f) * Mathf.Lerp(0.9f, 1.15f, Hash01(seed, 9));
                    tipBeads[m].localScale = Vector3.one * bead;
                }
            }
        }

        static Vector3 surfaceStart(
            Vector3 basePos,
            Vector3 axis,
            float length,
            float anchorT,
            Vector3 outward,
            float surfaceR)
        {
            return basePos + axis * (anchorT * length) + outward * surfaceR;
        }

        public void RefreshIfSeed(RootSegment segment, int patternSeed)
        {
            Rebuild(segment, patternSeed);
        }

        void EnsureMarkCount(int count)
        {
            while (lines.Count < count)
            {
                GameObject go = new($"RootSquiggle_{lines.Count}");
                go.transform.SetParent(transform, false);
                LineRenderer line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.loop = false;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.numCapVertices = 3;
                line.numCornerVertices = 3;
                line.alignment = LineAlignment.View;
                line.textureMode = LineTextureMode.Stretch;
                lines.Add(line);

                GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bead.name = $"RootSquiggleBead_{tipBeads.Count}";
                bead.transform.SetParent(transform, false);
                Object.Destroy(bead.GetComponent<Collider>());
                tipBeads.Add(bead.transform);
            }

            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i] != null)
                {
                    lines[i].gameObject.SetActive(i < count);
                }

                if (i < tipBeads.Count && tipBeads[i] != null)
                {
                    tipBeads[i].gameObject.SetActive(i < count);
                }
            }
        }

        void EnsureMaterial(RootSegment segment)
        {
            if (sharedMarkMaterial == null)
            {
                sharedMarkMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowRootSquiggle");
            }

            if (sharedBeadMaterial == null)
            {
                sharedBeadMaterial = GrowShaderLibrary.CreateUnlitMaterial("GrowRootSquiggleBead");
            }

            Color baseColor = new(0.92f, 0.82f, 0.68f);
            Renderer rootRenderer = segment.GetComponent<Renderer>();
            if (rootRenderer != null && rootRenderer.sharedMaterial != null)
            {
                if (rootRenderer.sharedMaterial.HasProperty("_BaseColor"))
                {
                    baseColor = rootRenderer.sharedMaterial.GetColor("_BaseColor");
                }
                else if (rootRenderer.sharedMaterial.HasProperty("_Color"))
                {
                    baseColor = rootRenderer.sharedMaterial.GetColor("_Color");
                }
            }

            // Soft peachy-cream highlight of the root color.
            Color markColor = Color.Lerp(baseColor, new Color(1f, 0.94f, 0.86f), lighten);
            markColor.a = 1f;
            Color beadColor = Color.Lerp(markColor, Color.white, 0.35f);

            if (sharedMarkMaterial != null)
            {
                sharedMarkMaterial.SetColor("_BaseColor", markColor);
                sharedMarkMaterial.SetColor("_Color", markColor);
                sharedMarkMaterial.EnableKeyword("_EMISSION");
                sharedMarkMaterial.SetColor("_EmissionColor", markColor * 0.35f);
            }

            if (sharedBeadMaterial != null)
            {
                sharedBeadMaterial.SetColor("_BaseColor", beadColor);
                sharedBeadMaterial.SetColor("_Color", beadColor);
                sharedBeadMaterial.EnableKeyword("_EMISSION");
                sharedBeadMaterial.SetColor("_EmissionColor", beadColor * 0.55f);
            }

            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i] != null && sharedMarkMaterial != null)
                {
                    lines[i].sharedMaterial = sharedMarkMaterial;
                    lines[i].startColor = markColor;
                    lines[i].endColor = beadColor;
                }

                if (i < tipBeads.Count && tipBeads[i] != null)
                {
                    MeshRenderer r = tipBeads[i].GetComponent<MeshRenderer>();
                    if (r != null && sharedBeadMaterial != null)
                    {
                        r.sharedMaterial = sharedBeadMaterial;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
        }

        static float Hash01(int seed, int salt)
        {
            float v = Mathf.Sin(seed * 0.0001f + salt * 12.9898f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }
}

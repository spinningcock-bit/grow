using Grow.Core;
using UnityEngine;

namespace Grow.Plant
{
    /// <summary>
    /// Rounded 3D stem tube layered on the LineRenderer for a cartoony mesh look.
    /// </summary>
    [DisallowMultipleComponent]
    public class StemTubeVisual : MonoBehaviour
    {
        [SerializeField] int sides = 10;

        MeshFilter meshFilter;
        MeshRenderer meshRenderer;
        Mesh mesh;
        bool configured;

        public void EnsureConfigured(Material material)
        {
            if (configured)
            {
                if (material != null && meshRenderer != null)
                {
                    meshRenderer.sharedMaterial = material;
                }

                return;
            }

            meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null)
            {
                meshFilter = gameObject.AddComponent<MeshFilter>();
            }

            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null)
            {
                meshRenderer = gameObject.AddComponent<MeshRenderer>();
            }

            mesh = new Mesh { name = "StemTube" };
            meshFilter.sharedMesh = mesh;
            meshRenderer.sharedMaterial = material != null ? material : GrowStylizedMaterials.Stem;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            meshRenderer.receiveShadows = true;

            configured = true;
        }

        public void SetWorldTube(Vector3 basePos, Vector3 tipPos, float baseRadius, float tipRadius)
        {
            Vector3 baseLocal = transform.InverseTransformPoint(basePos);
            Vector3 tipLocal = transform.InverseTransformPoint(tipPos);
            SetLocalTube(baseLocal, tipLocal, baseRadius, tipRadius);
        }

        /// <summary>
        /// Multi-segment tube (for bent laterals). World-space points; radii taper base → tip.
        /// </summary>
        public void SetWorldPolyline(Vector3[] worldPoints, int count, float baseRadius, float tipRadius)
        {
            if (worldPoints == null || count < 2)
            {
                Hide();
                return;
            }

            EnsureConfigured(GrowStylizedMaterials.Stem);

            // Densify long spans so corners don't look polygonal.
            int estimated = Mathf.Max(count, count * 2);
            var locals = new Vector3[estimated + count];
            var radii = new float[estimated + count];
            int write = 0;

            for (int i = 0; i < count; i++)
            {
                Vector3 local = transform.InverseTransformPoint(worldPoints[i]);
                float t = count <= 1 ? 0f : i / (float)(count - 1);
                float radius = Mathf.Lerp(baseRadius, tipRadius, t);

                if (write > 0)
                {
                    Vector3 prev = locals[write - 1];
                    float span = Vector3.Distance(prev, local);
                    int mids = span > 0.35f ? 2 : span > 0.18f ? 1 : 0;
                    for (int m = 1; m <= mids; m++)
                    {
                        float u = m / (float)(mids + 1);
                        locals[write] = Vector3.Lerp(prev, local, u);
                        radii[write] = Mathf.Lerp(radii[write - 1], radius, u);
                        write++;
                    }
                }

                if (write >= locals.Length)
                {
                    break;
                }

                locals[write] = local;
                radii[write] = radius;
                write++;
            }

            if (write < 2)
            {
                Hide();
                return;
            }

            // Trim arrays for BuildTube
            if (write != locals.Length)
            {
                var trimPos = new Vector3[write];
                var trimRad = new float[write];
                System.Array.Copy(locals, trimPos, write);
                System.Array.Copy(radii, trimRad, write);
                locals = trimPos;
                radii = trimRad;
            }

            GrowProceduralMeshes.BuildTube(mesh, locals, radii, Mathf.Max(6, sides));
            if (meshRenderer != null)
            {
                meshRenderer.enabled = true;
            }
        }

        public void SetLocalTube(Vector3 basePos, Vector3 tipPos, float baseRadius, float tipRadius)
        {
            EnsureConfigured(GrowStylizedMaterials.Stem);
            Vector3 mid = Vector3.Lerp(basePos, tipPos, 0.5f);
            float midRadius = Mathf.Lerp(baseRadius, tipRadius, 0.5f);
            var positions = new[] { basePos, mid, tipPos };
            var radii = new[] { baseRadius, midRadius, tipRadius };
            GrowProceduralMeshes.BuildTube(mesh, positions, radii, Mathf.Max(6, sides));
            SetVisible(tipPos, basePos, baseRadius, tipRadius);
        }

        public void Hide()
        {
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }
        }

        void SetVisible(Vector3 tipPos, Vector3 basePos, float baseRadius, float tipRadius)
        {
            float length = Vector3.Distance(basePos, tipPos);
            bool show = length > 0.001f && (baseRadius > 0.0005f || tipRadius > 0.0005f);
            if (meshRenderer != null)
            {
                meshRenderer.enabled = show;
            }
        }
    }
}
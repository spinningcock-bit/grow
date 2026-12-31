using UnityEngine;

namespace Grow.Plant
{
    public static class GrowProceduralMeshes
    {
        public static Mesh CreateLeafMesh()
        {
            // Blade grows along +Z from a narrow base at origin (attaches to petiole).
            const int lengthSegments = 7;
            const int widthSegments = 4;
            int vertexCount = (lengthSegments + 1) * (widthSegments + 1);
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            var triangles = new int[lengthSegments * widthSegments * 6];

            int vert = 0;
            for (int z = 0; z <= lengthSegments; z++)
            {
                float t = z / (float)lengthSegments;
                // Wide mid, pointed tip, narrow attach base.
                // Clamp Sin before Pow: Sin(π) can be a tiny negative due to float error,
                // and Pow(negative, 0.85) yields NaN (which poisons mesh X bounds).
                float widthProfile = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                widthProfile = Mathf.Pow(widthProfile, 0.85f);
                float lengthTaper = Mathf.Lerp(0.22f, 1f, widthProfile) * Mathf.Lerp(1f, 0.08f, Mathf.Pow(t, 1.6f));
                float arch = Mathf.Sin(t * Mathf.PI) * 0.1f;

                for (int x = 0; x <= widthSegments; x++)
                {
                    float u = x / (float)widthSegments;
                    float xPos = (u - 0.5f) * lengthTaper;
                    float yPos = arch + (1f - Mathf.Abs(u - 0.5f) * 2f) * 0.025f;
                    vertices[vert] = new Vector3(xPos, yPos, t);
                    normals[vert] = new Vector3(0f, 1f, 0.12f).normalized;
                    uvs[vert] = new Vector2(u, t);
                    vert++;
                }
            }

            int tri = 0;
            for (int z = 0; z < lengthSegments; z++)
            {
                for (int x = 0; x < widthSegments; x++)
                {
                    int a = z * (widthSegments + 1) + x;
                    int b = a + widthSegments + 1;
                    triangles[tri++] = a;
                    triangles[tri++] = b;
                    triangles[tri++] = a + 1;
                    triangles[tri++] = a + 1;
                    triangles[tri++] = b;
                    triangles[tri++] = b + 1;
                }
            }

            Mesh mesh = new()
            {
                name = "GrowLeaf",
                vertices = vertices,
                normals = normals,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        public static void BuildTube(
            Mesh mesh,
            Vector3[] ringPositions,
            float[] ringRadii,
            int sides)
        {
            int ringCount = ringPositions.Length;
            int vertexCount = ringCount * sides;
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var triangles = new int[(ringCount - 1) * sides * 6];

            for (int ring = 0; ring < ringCount; ring++)
            {
                Vector3 forward = ring < ringCount - 1
                    ? (ringPositions[ring + 1] - ringPositions[ring]).normalized
                    : (ringPositions[ring] - ringPositions[ring - 1]).normalized;
                if (forward.sqrMagnitude < 0.0001f)
                {
                    forward = Vector3.up;
                }

                Vector3 right = Vector3.Cross(forward, Vector3.forward);
                if (right.sqrMagnitude < 0.01f)
                {
                    right = Vector3.Cross(forward, Vector3.right);
                }

                right.Normalize();
                Vector3 up = Vector3.Cross(right, forward);

                for (int side = 0; side < sides; side++)
                {
                    float angle = side / (float)sides * Mathf.PI * 2f;
                    Vector3 offset = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * ringRadii[ring];
                    int index = ring * sides + side;
                    vertices[index] = ringPositions[ring] + offset;
                    normals[index] = offset.normalized;
                }
            }

            int tri = 0;
            for (int ring = 0; ring < ringCount - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int next = (side + 1) % sides;
                    int a = ring * sides + side;
                    int b = ring * sides + next;
                    int c = (ring + 1) * sides + side;
                    int d = (ring + 1) * sides + next;
                    triangles[tri++] = a;
                    triangles[tri++] = c;
                    triangles[tri++] = b;
                    triangles[tri++] = b;
                    triangles[tri++] = c;
                    triangles[tri++] = d;
                }
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }
    }
}
using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Core
{
    /// <summary>
    /// Applies Blender ground mesh and matte rendering settings to the scene Ground object.
    /// </summary>
    public static class GrowGroundVisuals
    {
        public static void ApplyToScene()
        {
            GameObject ground = GameObject.Find("Ground");
            if (ground == null)
            {
                return;
            }

            ground.transform.localRotation = Quaternion.identity;
            ApplyMesh(ground);
            ApplyMatteRendering(ground);
            ApplyMaterial(ground);
        }

        static void ApplyMesh(GameObject ground)
        {
            Mesh mesh = GrowArtLibrary.GroundMesh;
            if (mesh == null)
            {
                return;
            }

            MeshFilter filter = ground.GetComponent<MeshFilter>();
            if (filter != null)
            {
                filter.sharedMesh = mesh;
            }

            MeshCollider collider = ground.GetComponent<MeshCollider>();
            if (collider != null)
            {
                collider.sharedMesh = mesh;
            }
        }

        static void ApplyMatteRendering(GameObject ground)
        {
            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        static void ApplyMaterial(GameObject ground)
        {
            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            GrowTextureLibrary.EnsureBuilt();
            renderer.sharedMaterial = GrowStylizedMaterials.Ground;
        }
    }
}
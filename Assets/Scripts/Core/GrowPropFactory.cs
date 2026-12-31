using UnityEngine;
using UnityEngine.Rendering;

namespace Grow.Core
{
    /// <summary>
    /// Spawns neighborhood and plant props from Blender meshes with primitive fallbacks.
    /// </summary>
    public static class GrowPropFactory
    {
        public static GameObject SpawnMeshFit(
            string name,
            Mesh mesh,
            Transform parent,
            Material material,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 targetSize,
            bool pivotAtBottom = false)
        {
            Vector3 fitScale = ComputeFitScale(mesh, targetSize);
            Vector3 position = localPosition;
            if (pivotAtBottom)
            {
                position += Vector3.up * (-mesh.bounds.min.y * fitScale.y);
            }

            return SpawnMesh(name, mesh, parent, material, position, localRotation, fitScale);
        }

        public static Vector3 ComputeFitScale(Mesh mesh, Vector3 targetSize)
        {
            Vector3 meshSize = mesh.bounds.size;
            return new Vector3(
                targetSize.x / Mathf.Max(meshSize.x, 1e-4f),
                targetSize.y / Mathf.Max(meshSize.y, 1e-4f),
                targetSize.z / Mathf.Max(meshSize.z, 1e-4f));
        }

        public static GameObject SpawnMesh(
            string name,
            Mesh mesh,
            Transform parent,
            Material material,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale)
        {
            GameObject obj = new(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = localRotation;
            obj.transform.localScale = localScale;

            MeshFilter filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            MeshRenderer renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            ConfigureRenderer(renderer);
            return obj;
        }

        public static GameObject SpawnPrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Material material,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localRotation = localRotation;
            obj.transform.localScale = localScale;

            Collider collider = obj.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            ConfigureRenderer(renderer);
            return obj;
        }

        static void ConfigureRenderer(Renderer renderer)
        {
            if (renderer == null)
            {
                return;
            }

            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
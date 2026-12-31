using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Applies world materials before gameplay Awake to prevent ground color flashing.
    /// </summary>
    public static class GrowVisualStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyOnSceneLoad()
        {
            GrowTextureLibrary.EnsureBuilt();
            GrowStylizedMaterials.WarmCache();
            ApplyWorldSurfaces();
        }

        public static void ApplyWorldSurfaces()
        {
            GrowGroundVisuals.ApplyToScene();
            ApplyMaterialToObject("Ground", GrowStylizedMaterials.Ground);
            ApplyMaterialToObject("UndergroundSoil", GrowStylizedMaterials.Underground);
        }

        static void ApplyMaterialToObject(string objectName, Material material)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null || material == null)
            {
                return;
            }

            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
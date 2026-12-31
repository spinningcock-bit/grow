using Grow.Plant;
using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Loads Blender-exported plant meshes from Resources/GrowArt with procedural fallbacks.
    /// Neighborhood props stay procedural — Blender is for in-game plant/ground art only.
    /// </summary>
    public static class GrowArtLibrary
    {
        const string ArtFolder = "GrowArt";

        static Mesh leafMesh;
        static Mesh rootMesh;
        static Mesh seedMesh;
        static Mesh nutrientMesh;
        static Mesh groundMesh;
        static bool loggedMissingArt;

        public static bool HasBlenderArt => Resources.Load<GameObject>($"{ArtFolder}/Leaf") != null;
        public static bool HasGroundArt => Resources.Load<GameObject>($"{ArtFolder}/Ground") != null;

        public static Mesh LeafMesh => leafMesh ??= LoadMesh("Leaf", GrowProceduralMeshes.CreateLeafMesh);
        public static Mesh RootSegmentMesh => rootMesh ??= LoadMesh("RootSegment", () => null);
        public static Mesh SeedMesh => seedMesh ??= LoadMesh("Seed", () => null);
        public static Mesh NutrientMesh => nutrientMesh ??= LoadMesh("Nutrient", () => null);
        public static Mesh GroundMesh => groundMesh ??= LoadMesh("Ground", () => null);

        public static void Reload()
        {
            leafMesh = null;
            rootMesh = null;
            seedMesh = null;
            nutrientMesh = null;
            groundMesh = null;
            loggedMissingArt = false;
        }

        static Mesh LoadMesh(string assetName, System.Func<Mesh> fallback)
        {
            GameObject model = Resources.Load<GameObject>($"{ArtFolder}/{assetName}");
            if (model != null)
            {
                MeshFilter filter = model.GetComponentInChildren<MeshFilter>(true);
                if (filter != null && filter.sharedMesh != null)
                {
                    return filter.sharedMesh;
                }
            }

            Mesh procedural = fallback?.Invoke();
            if (procedural == null && !loggedMissingArt)
            {
                loggedMissingArt = true;
                Debug.Log(
                    $"[Grow:Art] No Blender mesh at Resources/{ArtFolder}/{assetName}. " +
                    "Run Grow > Generate Blender Art, or use the manual Blender guide.");
            }

            return procedural;
        }
    }
}
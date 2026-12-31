using UnityEngine;

namespace Grow.Core
{
    public static class GrowTextureLibrary
    {
        static Texture2D ground;
        static Texture2D underground;
        static Texture2D stem;
        static Texture2D leaf;
        static Texture2D root;
        static Texture2D nutrient;
        static bool built;

        public static Texture2D Ground => ground;
        public static Texture2D Underground => underground;
        public static Texture2D Stem => stem;
        public static Texture2D Leaf => leaf;
        public static Texture2D Root => root;
        public static Texture2D Nutrient => nutrient;

        public static void Reload()
        {
            built = false;
            ground = null;
            underground = null;
            stem = null;
            leaf = null;
            root = null;
            nutrient = null;
        }

        public static void EnsureBuilt()
        {
            if (built)
            {
                return;
            }

            ground = LoadOrCreate("GrowTextures/ground_cartoon", () => GrowProceduralTextures.CreateGround(512));
            // Always bake a higher-res dirt texture so underground soil reads clearly.
            underground = GrowProceduralTextures.CreateUnderground(256);
            underground.name = "underground_dirt";
            // Always rebuild stem texture so sunflower-stalk ridges stay current.
            stem = GrowProceduralTextures.CreateStem(256);
            stem.name = "stem_sunflower";
            leaf = LoadOrCreate("GrowTextures/leaf_cartoon", () => GrowProceduralTextures.CreateLeaf());
            root = LoadOrCreate("GrowTextures/root_cartoon", () => GrowProceduralTextures.CreateRoot());
            nutrient = LoadOrCreate("GrowTextures/nutrient_cartoon", () => GrowProceduralTextures.CreateNutrient());
            built = true;
        }

        static Texture2D LoadOrCreate(string resourcePath, System.Func<Texture2D> fallback)
        {
            Texture2D loaded = Resources.Load<Texture2D>(resourcePath);
            if (loaded != null)
            {
                return loaded;
            }

            Texture2D created = fallback();
            created.name = resourcePath.Substring(resourcePath.LastIndexOf('/') + 1);
            return created;
        }
    }
}
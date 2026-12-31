using UnityEngine;

namespace Grow.Core
{
    /// <summary>
    /// Tileable flat-cartoon albedo textures generated at runtime (no image assets required).
    /// </summary>
    public static class GrowProceduralTextures
    {
        const int DefaultSize = 128;

        public static Texture2D CreateGround(int size = DefaultSize)
        {
            Color dirt = new(0.58f, 0.4f, 0.24f);
            Color dirtDark = new(0.44f, 0.3f, 0.17f);
            Color grass = new(0.5f, 0.74f, 0.34f);
            Color grassLight = new(0.62f, 0.84f, 0.42f);
            Color pebble = new(0.52f, 0.48f, 0.42f);
            Color stick = new(0.38f, 0.28f, 0.16f);

            return BuildTileable(size, (u, v) =>
            {
                float patch = TileNoise(u, v, 5f);
                float speck = TileNoise(u, v, 17f);
                float clump = TileNoise(u + 0.31f, v + 0.17f, 3f);
                float grain = TileNoise(u, v, 41f);

                Color baseColor = patch > 0.52f
                    ? Color.Lerp(grass, grassLight, Mathf.Clamp01((patch - 0.52f) * 2.4f))
                    : Color.Lerp(dirtDark, dirt, Mathf.Clamp01(patch * 1.8f));

                if (speck > 0.86f)
                {
                    baseColor = Color.Lerp(baseColor, dirtDark, 0.42f);
                }
                else if (speck < 0.12f && patch > 0.45f)
                {
                    baseColor = Color.Lerp(baseColor, grassLight, 0.28f);
                }

                if (clump < 0.18f)
                {
                    baseColor = Color.Lerp(baseColor, dirtDark, 0.18f);
                }

                float stone = TileNoise(u + 0.07f, v + 0.19f, 29f);
                if (stone > 0.93f)
                {
                    baseColor = Color.Lerp(baseColor, pebble, 0.72f);
                }
                else if (stone > 0.9f)
                {
                    baseColor = Color.Lerp(baseColor, pebble, 0.38f);
                }

                float twig = TileNoise(u + 0.53f, v + 0.41f, 23f);
                if (twig > 0.945f)
                {
                    baseColor = Color.Lerp(baseColor, stick, 0.65f);
                }
                else if (twig > 0.92f)
                {
                    baseColor = Color.Lerp(baseColor, stick, 0.28f);
                }

                baseColor = Color.Lerp(
                    baseColor,
                    grain > 0.5f ? dirtDark : grassLight,
                    0.06f);

                return baseColor;
            });
        }

        public static Texture2D CreateUnderground(int size = DefaultSize)
        {
            // Dark dirt cross-section (deep brown).
            Color soil = new(0.4f, 0.26f, 0.14f);
            Color soilDark = new(0.24f, 0.14f, 0.08f);
            Color soilLight = new(0.52f, 0.36f, 0.22f);
            Color clay = new(0.44f, 0.28f, 0.16f);
            Color pebble = new(0.52f, 0.4f, 0.28f);
            Color grit = new(0.32f, 0.2f, 0.12f);

            return BuildTileable(size, (u, v) =>
            {
                // Gentle horizontal soil strata (looks like real dirt when viewed from side).
                float band = Mathf.Sin(v * Mathf.PI * 5f + u * 1.2f) * 0.5f + 0.5f;
                float clump = TileNoise(u, v, 4.5f);
                float speck = TileNoise(u + 0.13f, v + 0.07f, 18f);
                float fine = TileNoise(u + 0.41f, v + 0.29f, 36f);
                float stone = TileNoise(u + 0.22f, v + 0.55f, 11f);

                Color baseColor = Color.Lerp(soilDark, soil, band * 0.55f + 0.2f);
                baseColor = Color.Lerp(baseColor, clay, clump * 0.28f);
                baseColor = Color.Lerp(baseColor, soilLight, Mathf.Clamp01((fine - 0.55f) * 0.9f));

                if (speck > 0.88f)
                {
                    baseColor = Color.Lerp(baseColor, grit, 0.45f);
                }
                else if (speck < 0.12f)
                {
                    baseColor = Color.Lerp(baseColor, soilLight, 0.2f);
                }

                if (stone > 0.93f)
                {
                    baseColor = Color.Lerp(baseColor, pebble, 0.7f);
                }
                else if (stone > 0.9f)
                {
                    baseColor = Color.Lerp(baseColor, pebble, 0.35f);
                }

                return baseColor;
            });
        }

        public static Texture2D CreateStem(int size = DefaultSize)
        {
            // Sunflower-style stalk: deeper green ridges + fine "hairy" flecks along the length.
            Color baseTone = new(0.42f, 0.72f, 0.28f);
            Color ridge = new(0.34f, 0.62f, 0.22f);
            Color ridgeDark = new(0.26f, 0.48f, 0.16f);
            Color hair = new(0.55f, 0.78f, 0.38f);

            return BuildTileable(size, (u, v) =>
            {
                // Vertical ridges around the stalk (u wraps).
                float ridges = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f));
                float lengthGrain = Mathf.Sin(v * Mathf.PI * 14f) * 0.5f + 0.5f;
                float n = TileNoise(u, v, 22f);
                float n2 = TileNoise(u + 0.3f, v * 2f, 41f);

                Color c = Color.Lerp(ridgeDark, ridge, ridges);
                c = Color.Lerp(c, baseTone, 0.35f + lengthGrain * 0.2f);
                c = Color.Lerp(c, ridgeDark, n * 0.18f);

                // Sparse pale flecks like rough sunflower stalk hairs.
                if (n2 > 0.88f)
                {
                    c = Color.Lerp(c, hair, 0.55f);
                }

                return c;
            });
        }

        public static Texture2D CreateLeaf(int size = DefaultSize)
        {
            Color center = new(0.58f, 0.88f, 0.4f);
            Color edge = new(0.34f, 0.68f, 0.26f);
            Color vein = new(0.28f, 0.56f, 0.2f);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "GrowLeafTex"
            };

            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half * 0.9f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy * 1.35f);
                    if (r > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color c = Color.Lerp(center, edge, Mathf.Clamp01(r));
                    float veinBand = Mathf.Abs(dx) < 0.08f + dy * 0.05f ? 1f : 0f;
                    c = Color.Lerp(c, vein, veinBand * 0.55f);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        public static Texture2D CreateRoot(int size = DefaultSize)
        {
            Color baseTone = new(0.72f, 0.56f, 0.34f);
            Color ring = new(0.56f, 0.42f, 0.24f);
            Color ringDark = new(0.46f, 0.34f, 0.2f);

            return BuildTileable(size, (u, v) =>
            {
                float band = Mathf.Sin(v * Mathf.PI * 8f) * 0.5f + 0.5f;
                Color c = Color.Lerp(ringDark, ring, band);
                c = Color.Lerp(c, baseTone, 0.4f);
                float n = TileNoise(u, v, 11f);
                return Color.Lerp(c, ringDark, n * 0.15f);
            });
        }

        public static Texture2D CreateWood(int size = DefaultSize)
        {
            Color grainLight = new(0.58f, 0.4f, 0.24f);
            Color grainDark = new(0.4f, 0.26f, 0.14f);
            Color knot = new(0.32f, 0.2f, 0.1f);

            return BuildTileable(size, (u, v) =>
            {
                float ring = Mathf.Sin(v * Mathf.PI * 14f) * 0.5f + 0.5f;
                float grain = TileNoise(u, v, 23f);
                Color c = Color.Lerp(grainDark, grainLight, ring * 0.7f + grain * 0.3f);
                float knotMask = TileNoise(u + 0.2f, v + 0.4f, 7f);
                if (knotMask > 0.92f)
                {
                    c = Color.Lerp(c, knot, 0.55f);
                }

                return c;
            });
        }

        public static Texture2D CreateMeadowGrass(int size = DefaultSize)
        {
            Color grass = new(0.42f, 0.7f, 0.3f);
            Color grassLight = new(0.56f, 0.84f, 0.38f);
            Color grassDark = new(0.3f, 0.56f, 0.22f);
            Color soil = new(0.48f, 0.36f, 0.2f);

            return BuildTileable(size, (u, v) =>
            {
                float patch = TileNoise(u, v, 6f);
                float blade = TileNoise(u + 0.11f, v + 0.07f, 28f);
                float clump = TileNoise(u + 0.33f, v + 0.21f, 4f);
                Color c = patch > 0.48f
                    ? Color.Lerp(grass, grassLight, Mathf.Clamp01((patch - 0.48f) * 2.2f))
                    : Color.Lerp(grassDark, grass, patch * 1.6f);

                if (blade > 0.82f)
                {
                    c = Color.Lerp(c, grassLight, 0.35f);
                }
                else if (blade < 0.18f)
                {
                    c = Color.Lerp(c, grassDark, 0.22f);
                }

                if (clump < 0.14f)
                {
                    c = Color.Lerp(c, soil, 0.12f);
                }

                return c;
            });
        }

        public static Texture2D CreateFoliage(int size = DefaultSize)
        {
            Color core = new(0.28f, 0.58f, 0.24f);
            Color highlight = new(0.48f, 0.82f, 0.34f);
            Color shadow = new(0.16f, 0.38f, 0.16f);
            Color speck = new(0.62f, 0.9f, 0.42f);

            return BuildTileable(size, (u, v) =>
            {
                float blob = TileNoise(u, v, 5f);
                float detail = TileNoise(u + 0.17f, v + 0.29f, 19f);
                Color c = Color.Lerp(shadow, core, blob);
                c = Color.Lerp(c, highlight, Mathf.Clamp01((detail - 0.45f) * 1.8f));
                if (detail > 0.9f)
                {
                    c = Color.Lerp(c, speck, 0.4f);
                }

                return c;
            });
        }

        public static Texture2D CreateBark(int size = DefaultSize)
        {
            Color bark = new(0.4f, 0.26f, 0.15f);
            Color barkDark = new(0.28f, 0.17f, 0.09f);
            Color barkLight = new(0.52f, 0.34f, 0.2f);

            return BuildTileable(size, (u, v) =>
            {
                float vertical = Mathf.Sin(u * Mathf.PI * 18f) * 0.5f + 0.5f;
                float n = TileNoise(u, v, 15f);
                Color c = Color.Lerp(barkDark, barkLight, vertical * 0.55f + n * 0.25f);
                if (n > 0.88f)
                {
                    c = Color.Lerp(c, barkDark, 0.35f);
                }

                return c;
            });
        }

        public static Texture2D CreateHouseSiding(int size = DefaultSize)
        {
            Color plank = new(0.9f, 0.84f, 0.7f);
            Color plankShadow = new(0.72f, 0.66f, 0.52f);
            Color plankLight = new(0.96f, 0.92f, 0.8f);

            return BuildTileable(size, (u, v) =>
            {
                float plankBand = Mathf.Repeat(v * 12f, 1f);
                float edge = plankBand < 0.08f ? 0f : 1f;
                float n = TileNoise(u, v, 21f);
                Color c = Color.Lerp(plankShadow, plankLight, edge * 0.65f + n * 0.2f);
                c = Color.Lerp(c, plank, 0.45f);
                return c;
            });
        }

        public static Texture2D CreateRoofShingles(int size = DefaultSize)
        {
            Color shingle = new(0.58f, 0.26f, 0.2f);
            Color shingleDark = new(0.42f, 0.18f, 0.14f);
            Color shingleLight = new(0.72f, 0.34f, 0.26f);

            return BuildTileable(size, (u, v) =>
            {
                float row = Mathf.Repeat(v * 10f, 1f);
                float col = Mathf.Repeat(u * 6f + row * 0.5f, 1f);
                float edge = row < 0.12f || col < 0.1f ? 0f : 1f;
                float n = TileNoise(u, v, 17f);
                Color c = Color.Lerp(shingleDark, shingleLight, edge * 0.7f);
                c = Color.Lerp(c, shingle, 0.35f + n * 0.15f);
                return c;
            });
        }

        public static Texture2D CreateNutrient(int size = DefaultSize)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "GrowNutrientTex"
            };

            float half = size * 0.5f;
            Color gold = new(1f, 0.9f, 0.45f);
            Color goldBright = new(1f, 0.98f, 0.7f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float star = Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx) * 5f)) * 0.35f;
                    float glow = Mathf.Clamp01(1f - r * 1.1f + star);
                    Color c = Color.Lerp(gold, goldBright, glow);
                    c.a = glow;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        static Texture2D BuildTileable(int size, System.Func<float, float, Color> sample)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                name = "GrowTileTex"
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    tex.SetPixel(x, y, sample(u, v));
                }
            }

            tex.Apply();
            return tex;
        }

        static float TileNoise(float u, float v, float frequency)
        {
            float x = u * frequency;
            float y = v * frequency;
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            float a = Hash(ix, iy);
            float b = Hash(ix + 1, iy);
            float c = Hash(ix, iy + 1);
            float d = Hash(ix + 1, iy + 1);
            float ux = fx * fx * (3f - 2f * fx);
            float uy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uy);
        }

        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
using Grow.Plant;
using UnityEngine;

namespace Grow.UI
{
    /// <summary>
    /// Higher-res soft portraits for the flower picker (procedural; replace with real art later).
    /// Uses Unity texture space: y = 0 at bottom.
    /// </summary>
    public static class FlowerSpeciesArt
    {
        static readonly System.Collections.Generic.Dictionary<string, Sprite> SpriteCache = new();

        public static Sprite GetPreviewSprite(FlowerSpeciesDefinition species)
        {
            if (species == null)
            {
                return null;
            }

            // Bump cache key when art style changes.
            string cacheKey = species.id + "_v4hq";
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached))
            {
                return cached;
            }

            const int width = 320;
            const int height = 420;
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Soft sky → soil backdrop
            FillBackdrop(texture);

            int centerX = width / 2;
            DrawSoilMound(texture, centerX, 28);
            DrawStem(texture, centerX, 36, 150, species.stemColor);
            DrawLeaves(texture, centerX, 90, 130, species.stemColor);
            DrawSpeciesFlower(texture, species, centerX, 265);

            texture.Apply(false, false);
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.08f),
                100f);
            SpriteCache[cacheKey] = sprite;
            return sprite;
        }

        public static Color GetNutrientColor(NutrientType type) => type switch
        {
            NutrientType.Nitrogen => new Color(0.35f, 1f, 0.55f, 1f),
            NutrientType.Phosphorus => new Color(1f, 0.78f, 0.22f, 1f),
            NutrientType.Potassium => new Color(0.78f, 0.45f, 1f, 1f),
            _ => Color.white
        };

        static void FillBackdrop(Texture2D texture)
        {
            int w = texture.width;
            int h = texture.height;
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                // Bottom warm soil haze → soft sky
                Color soilHaze = new(0.16f, 0.12f, 0.08f, 0.35f);
                Color mid = new(0.12f, 0.18f, 0.14f, 0.2f);
                Color sky = new(0.22f, 0.32f, 0.38f, 0.28f);
                Color row = t < 0.22f
                    ? Color.Lerp(soilHaze, mid, t / 0.22f)
                    : Color.Lerp(mid, sky, (t - 0.22f) / 0.78f);

                for (int x = 0; x < w; x++)
                {
                    float edge = SoftEdge(x, y, w, h);
                    Color c = row;
                    c.a *= edge;
                    // Soft vignette brighten center
                    float cx = (x - w * 0.5f) / (w * 0.5f);
                    float cy = (y - h * 0.55f) / (h * 0.55f);
                    float glow = Mathf.Exp(-(cx * cx + cy * cy) * 0.65f) * 0.08f;
                    c.r = Mathf.Clamp01(c.r + glow);
                    c.g = Mathf.Clamp01(c.g + glow * 1.1f);
                    c.b = Mathf.Clamp01(c.b + glow);
                    texture.SetPixel(x, y, c);
                }
            }
        }

        static float SoftEdge(int x, int y, int w, int h)
        {
            float mx = Mathf.Min(x, w - 1 - x) / 12f;
            float my = Mathf.Min(y, h - 1 - y) / 12f;
            return Mathf.Clamp01(Mathf.Min(mx, my));
        }

        static void DrawSpeciesFlower(Texture2D texture, FlowerSpeciesDefinition species, int centerX, int centerY)
        {
            switch (species.id)
            {
                case "sunflower":
                    DrawSunflower(texture, centerX, centerY, species.flowerColor);
                    break;
                case "delphinium":
                    DrawDelphinium(texture, centerX, centerY, species.flowerColor);
                    break;
                case "hollyhock":
                    DrawHollyhock(texture, centerX, centerY, species.flowerColor);
                    break;
                case "foxglove":
                    DrawFoxglove(texture, centerX, centerY, species.flowerColor);
                    break;
                case "snapdragon":
                    DrawSnapdragon(texture, centerX, centerY, species.flowerColor);
                    break;
                default:
                    DrawSunflower(texture, centerX, centerY, species.flowerColor);
                    break;
            }
        }

        static void DrawSunflower(Texture2D texture, int cx, int cy, Color color)
        {
            Color petalDeep = Color.Lerp(color, new Color(0.75f, 0.4f, 0.05f), 0.35f);
            Color petalTip = Color.Lerp(color, Color.white, 0.35f);
            Color disk = new(0.32f, 0.2f, 0.08f, 1f);
            Color diskRim = new(0.48f, 0.3f, 0.1f, 1f);

            // Outer petal ring
            const int petals = 20;
            for (int i = 0; i < petals; i++)
            {
                float angle = i * Mathf.PI * 2f / petals - Mathf.PI * 0.5f;
                float reach = 48f + (i % 2) * 4f;
                int px = cx + Mathf.RoundToInt(Mathf.Cos(angle) * reach * 0.55f);
                int py = cy + Mathf.RoundToInt(Mathf.Sin(angle) * reach * 0.5f);
                Color p = i % 2 == 0 ? color : petalTip;
                DrawSoftEllipse(texture, px, py, 12f, 26f, angle, p, 0.9f);
                DrawSoftEllipse(texture, px, py, 7f, 16f, angle, Color.Lerp(p, petalDeep, 0.4f), 0.55f);
            }

            DrawSoftDisc(texture, cx, cy, 28f, diskRim, 1f);
            DrawSoftDisc(texture, cx, cy, 22f, disk, 1f);

            // Seed spiral dots
            for (int i = 0; i < 28; i++)
            {
                float a = i * 2.399f;
                float r = 4f + (i % 7) * 2.2f;
                int px = cx + Mathf.RoundToInt(Mathf.Cos(a) * r);
                int py = cy + Mathf.RoundToInt(Mathf.Sin(a) * r);
                DrawSoftDisc(texture, px, py, 2.2f, Color.Lerp(disk, diskRim, (i % 3) / 2f), 0.9f);
            }

            // Soft highlight
            DrawSoftDisc(texture, cx - 6, cy + 8, 8f, new Color(1f, 1f, 1f, 0.18f), 0.5f);
        }

        static void DrawDelphinium(Texture2D texture, int cx, int cy, Color color)
        {
            Color accent = Color.Lerp(color, Color.white, 0.4f);
            Color deep = Color.Lerp(color, new Color(0.15f, 0.1f, 0.35f), 0.35f);
            Color eye = new(0.98f, 0.92f, 0.45f, 1f);

            DrawSoftCapsule(texture, cx, cy - 20, cx, cy + 70, 5f, Color.Lerp(color, deep, 0.3f));

            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                int y = cy + Mathf.RoundToInt(Mathf.Lerp(-10f, 68f, t));
                int side = (i % 2 == 0 ? -1 : 1) * Mathf.RoundToInt(Mathf.Lerp(14f, 6f, t));
                int x = cx + side;
                float rad = Mathf.Lerp(12f, 7f, t);
                DrawSoftDisc(texture, x, y, rad, color, 0.95f);
                DrawSoftDisc(texture, x, y + 3, rad * 0.65f, accent, 0.75f);
                DrawSoftDisc(texture, x + (side > 0 ? 2 : -2), y + 1, 2.5f, eye, 0.9f);
                // Soft petal lobes
                DrawSoftDisc(texture, x - 5, y - 2, rad * 0.45f, Color.Lerp(color, deep, 0.25f), 0.6f);
                DrawSoftDisc(texture, x + 5, y - 2, rad * 0.45f, Color.Lerp(color, deep, 0.25f), 0.6f);
            }

            DrawSoftDisc(texture, cx, cy + 74, 6f, accent, 0.9f);
        }

        static void DrawHollyhock(Texture2D texture, int cx, int cy, Color color)
        {
            Color inner = Color.Lerp(color, Color.white, 0.5f);
            Color throat = Color.Lerp(color, new Color(0.6f, 0.1f, 0.25f), 0.35f);
            Color rim = Color.Lerp(color, Color.white, 0.15f);

            // Layered ruffled petals
            for (int ring = 0; ring < 2; ring++)
            {
                float reach = 34f - ring * 8f;
                int petals = 6 + ring;
                for (int i = 0; i < petals; i++)
                {
                    float angle = i * Mathf.PI * 2f / petals - Mathf.PI * 0.5f + ring * 0.2f;
                    int px = cx + Mathf.RoundToInt(Mathf.Cos(angle) * reach * 0.55f);
                    int py = cy + Mathf.RoundToInt(Mathf.Sin(angle) * reach * 0.5f);
                    DrawSoftEllipse(texture, px, py, 14f - ring * 2f, 22f - ring * 3f, angle, ring == 0 ? color : rim, 0.92f);
                    DrawSoftEllipse(texture, px, py, 8f, 12f, angle, Color.Lerp(color, inner, 0.45f), 0.55f);
                }
            }

            DrawSoftDisc(texture, cx, cy, 16f, throat, 1f);
            DrawSoftDisc(texture, cx, cy, 10f, inner, 0.95f);
            DrawSoftDisc(texture, cx, cy + 2, 4f, new Color(0.95f, 0.85f, 0.4f, 1f), 0.9f);
            DrawSoftDisc(texture, cx - 5, cy + 6, 5f, new Color(1f, 1f, 1f, 0.22f), 0.5f);
        }

        static void DrawFoxglove(Texture2D texture, int cx, int cy, Color color)
        {
            Color lip = Color.Lerp(color, Color.white, 0.35f);
            Color deep = Color.Lerp(color, new Color(0.35f, 0.05f, 0.4f), 0.4f);
            Color spot = new(0.98f, 0.88f, 0.4f, 1f);

            DrawSoftCapsule(texture, cx, cy - 10, cx, cy + 90, 4.5f, Color.Lerp(color, deep, 0.25f));

            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                int y = cy + Mathf.RoundToInt(Mathf.Lerp(8f, 82f, t));
                float scale = Mathf.Lerp(1.05f, 0.72f, t);
                // Bell body
                DrawSoftEllipse(texture, cx, y, 16f * scale, 12f * scale, 0f, color, 0.95f);
                DrawSoftEllipse(texture, cx, y - 6, 14f * scale, 9f * scale, 0f, lip, 0.85f);
                // Open mouth
                DrawSoftDisc(texture, cx, y - 10, 8f * scale, deep, 0.7f);
                DrawSoftDisc(texture, cx + 3, y - 8, 2.5f * scale, spot, 0.85f);
                DrawSoftDisc(texture, cx - 2, y - 7, 2f * scale, spot, 0.7f);
            }

            DrawSoftDisc(texture, cx, cy + 94, 5f, lip, 0.9f);
        }

        static void DrawSnapdragon(Texture2D texture, int cx, int cy, Color color)
        {
            Color upper = Color.Lerp(color, Color.white, 0.3f);
            Color lower = Color.Lerp(color, new Color(0.7f, 0.15f, 0.1f), 0.25f);
            Color throat = new(0.98f, 0.78f, 0.28f, 1f);

            // Stack of dragon mouths
            for (int i = 0; i < 4; i++)
            {
                int y = cy + i * 22;
                float s = 1f - i * 0.08f;
                DrawSoftEllipse(texture, cx, y + 6, 26f * s, 11f * s, 0f, upper, 0.95f);
                DrawSoftEllipse(texture, cx, y - 4, 22f * s, 10f * s, 0f, lower, 0.95f);
                DrawSoftEllipse(texture, cx, y + 1, 14f * s, 7f * s, 0f, throat, 0.85f);
                // Side "jaws"
                DrawSoftEllipse(texture, cx - 16, y + 2, 10f * s, 8f * s, 0.55f, upper, 0.8f);
                DrawSoftEllipse(texture, cx + 16, y + 2, 10f * s, 8f * s, -0.55f, upper, 0.8f);
                DrawSoftDisc(texture, cx - 4, y + 8, 3f * s, new Color(1f, 1f, 1f, 0.2f), 0.5f);
            }
        }

        static void DrawStem(Texture2D texture, int centerX, int bottomY, int stemHeight, Color color)
        {
            Color light = Color.Lerp(color, Color.white, 0.25f);
            Color deep = Color.Lerp(color, Color.black, 0.25f);
            for (int y = bottomY; y < bottomY + stemHeight; y++)
            {
                float t = (y - bottomY) / (float)stemHeight;
                float half = Mathf.Lerp(9f, 5.5f, t);
                // Gentle lean
                float lean = Mathf.Sin(t * Mathf.PI) * 3f;
                int cx = centerX + Mathf.RoundToInt(lean);
                for (int dx = -Mathf.CeilToInt(half + 2); dx <= half + 2; dx++)
                {
                    float n = Mathf.Abs(dx) / (half + 0.01f);
                    if (n > 1.15f)
                    {
                        continue;
                    }

                    float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((n - 0.55f) / 0.6f));
                    Color c = Color.Lerp(light, deep, (dx + half) / (half * 2f));
                    c.a = a;
                    BlendPixel(texture, cx + dx, y, c);
                }
            }
        }

        static void DrawLeaves(Texture2D texture, int centerX, int lowY, int highY, Color stemColor)
        {
            Color leaf = Color.Lerp(stemColor, new Color(0.25f, 0.7f, 0.28f), 0.55f);
            Color leafLight = Color.Lerp(leaf, Color.white, 0.25f);
            DrawSoftEllipse(texture, centerX - 28, lowY + 10, 18f, 10f, 0.6f, leaf, 0.9f);
            DrawSoftEllipse(texture, centerX - 28, lowY + 10, 10f, 5f, 0.6f, leafLight, 0.45f);
            DrawSoftEllipse(texture, centerX + 30, lowY + 28, 20f, 11f, -0.55f, leaf, 0.9f);
            DrawSoftEllipse(texture, centerX + 30, lowY + 28, 11f, 5f, -0.55f, leafLight, 0.45f);
            DrawSoftEllipse(texture, centerX - 22, highY - 20, 14f, 8f, 0.4f, leaf, 0.75f);
        }

        static void DrawSoilMound(Texture2D texture, int centerX, int baseY)
        {
            Color soil = new(0.32f, 0.22f, 0.12f, 1f);
            Color soilDark = new(0.2f, 0.14f, 0.08f, 1f);
            Color soilLight = new(0.42f, 0.3f, 0.16f, 1f);
            DrawSoftEllipse(texture, centerX, baseY, 70f, 22f, 0f, soil, 1f);
            DrawSoftEllipse(texture, centerX - 18, baseY + 4, 28f, 10f, 0.1f, soilLight, 0.5f);
            DrawSoftEllipse(texture, centerX + 22, baseY - 2, 24f, 9f, -0.1f, soilDark, 0.55f);
            // Specks
            for (int i = 0; i < 12; i++)
            {
                int x = centerX + Mathf.RoundToInt(Mathf.Sin(i * 1.7f) * 50f);
                int y = baseY + Mathf.RoundToInt(Mathf.Cos(i * 2.1f) * 8f);
                DrawSoftDisc(texture, x, y, 1.8f, soilDark, 0.7f);
            }
        }

        static void DrawSoftCapsule(Texture2D texture, int x0, int y0, int x1, int y1, float radius, Color color)
        {
            int steps = Mathf.Max(8, Mathf.RoundToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) / 2f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                DrawSoftDisc(texture, x, y, radius, color, 0.95f);
            }
        }

        static void DrawSoftDisc(Texture2D texture, int centerX, int centerY, float radius, Color color, float alphaScale)
        {
            int r = Mathf.CeilToInt(radius + 2f);
            for (int y = centerY - r; y <= centerY + r; y++)
            {
                for (int x = centerX - r; x <= centerX + r; x++)
                {
                    if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
                    {
                        continue;
                    }

                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(centerX, centerY));
                    float edge = Mathf.Clamp01(1f - (dist - (radius - 1.2f)) / 2.2f);
                    if (edge <= 0.01f)
                    {
                        continue;
                    }

                    // Soft center shading
                    float shade = Mathf.Clamp01(1f - dist / (radius + 0.01f) * 0.22f);
                    Color c = color * (0.88f + shade * 0.12f);
                    c.a = color.a * edge * alphaScale;
                    BlendPixel(texture, x, y, c);
                }
            }
        }

        static void DrawSoftEllipse(
            Texture2D texture,
            int centerX,
            int centerY,
            float radiusX,
            float radiusY,
            float angle,
            Color color,
            float alphaScale)
        {
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            int maxR = Mathf.CeilToInt(Mathf.Max(radiusX, radiusY) + 3f);
            for (int y = centerY - maxR; y <= centerY + maxR; y++)
            {
                for (int x = centerX - maxR; x <= centerX + maxR; x++)
                {
                    if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
                    {
                        continue;
                    }

                    float lx = x + 0.5f - centerX;
                    float ly = y + 0.5f - centerY;
                    float rx = lx * cos + ly * sin;
                    float ry = -lx * sin + ly * cos;
                    float nx = rx / (radiusX + 0.001f);
                    float ny = ry / (radiusY + 0.001f);
                    float d = nx * nx + ny * ny;
                    if (d > 1.25f)
                    {
                        continue;
                    }

                    float edge = Mathf.Clamp01(1f - (Mathf.Sqrt(d) - 0.82f) / 0.28f);
                    if (edge <= 0.01f)
                    {
                        continue;
                    }

                    float shade = Mathf.Clamp01(1f - d * 0.3f);
                    Color c = color * (0.86f + shade * 0.14f);
                    c.a = color.a * edge * alphaScale;
                    BlendPixel(texture, x, y, c);
                }
            }
        }

        static void BlendPixel(Texture2D texture, int x, int y, Color src)
        {
            if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
            {
                return;
            }

            Color dst = texture.GetPixel(x, y);
            float a = Mathf.Clamp01(src.a);
            float outA = a + dst.a * (1f - a);
            if (outA < 0.001f)
            {
                return;
            }

            Color outC;
            outC.r = (src.r * a + dst.r * dst.a * (1f - a)) / outA;
            outC.g = (src.g * a + dst.g * dst.a * (1f - a)) / outA;
            outC.b = (src.b * a + dst.b * dst.a * (1f - a)) / outA;
            outC.a = outA;
            texture.SetPixel(x, y, outC);
        }
    }
}

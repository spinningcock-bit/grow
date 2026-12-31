using UnityEngine;

namespace Grow.UI
{
    /// <summary>
    /// Procedural cartoony title-screen backdrop (sky, hills, plants, roots).
    /// </summary>
    public static class GrowTitleBackground
    {
        static Sprite cachedSprite;

        public static Sprite GetSprite()
        {
            if (cachedSprite != null)
            {
                return cachedSprite;
            }

            const int width = 1920;
            const int height = 1080;
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "GrowTitleBackground"
            };

            Color skyTop = new(0.42f, 0.72f, 0.95f);
            Color skyBottom = new(0.72f, 0.9f, 0.82f);
            Color hillFar = new(0.34f, 0.58f, 0.3f);
            Color hillNear = new(0.28f, 0.5f, 0.24f);
            Color soil = new(0.5f, 0.34f, 0.18f);
            Color soilLight = new(0.62f, 0.44f, 0.24f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)height;
                Color sky = Color.Lerp(skyBottom, skyTop, Mathf.Pow(v, 0.85f));
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, sky);
                }
            }

            DrawSun(texture, 1520, 820, 110f, new Color(1f, 0.92f, 0.45f));
            DrawCloud(texture, 280, 780, 220f, new Color(1f, 1f, 1f, 0.55f));
            DrawCloud(texture, 620, 860, 180f, new Color(1f, 1f, 1f, 0.42f));
            DrawCloud(texture, 1180, 800, 200f, new Color(1f, 1f, 1f, 0.48f));

            DrawHill(texture, 0, 0, width, 360, hillFar, 0.18f);
            DrawHill(texture, 0, 0, width, 260, hillNear, 0.28f);
            DrawSoilBand(texture, height * 0.18f, soil, soilLight);

            DrawPlantSilhouette(texture, 180, 210, 1.1f, new Color(0.18f, 0.42f, 0.2f));
            DrawPlantSilhouette(texture, 420, 180, 0.85f, new Color(0.16f, 0.38f, 0.18f));
            DrawPlantSilhouette(texture, 1480, 230, 1.25f, new Color(0.17f, 0.4f, 0.19f));
            DrawPlantSilhouette(texture, 1680, 190, 0.95f, new Color(0.15f, 0.36f, 0.17f));
            DrawTallGrassClump(texture, 260, 150, new Color(0.22f, 0.48f, 0.22f));
            DrawTallGrassClump(texture, 1560, 165, new Color(0.2f, 0.45f, 0.2f));
            DrawRootTendrils(texture, new Color(0.42f, 0.28f, 0.16f, 0.75f));

            texture.Apply();
            cachedSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f);
            return cachedSprite;
        }

        static void DrawSun(Texture2D texture, int cx, int cy, float radius, Color color)
        {
            int minX = Mathf.Max(0, cx - Mathf.CeilToInt(radius) - 2);
            int maxX = Mathf.Min(texture.width - 1, cx + Mathf.CeilToInt(radius) + 2);
            int minY = Mathf.Max(0, cy - Mathf.CeilToInt(radius) - 2);
            int maxY = Mathf.Min(texture.height - 1, cy + Mathf.CeilToInt(radius) + 2);
            Vector2 center = new(cx, cy);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist > radius + 18f)
                    {
                        continue;
                    }

                    float glow = Mathf.Clamp01(1f - (dist - radius) / 18f);
                    Color pixel = texture.GetPixel(x, y);
                    Color sun = dist <= radius ? color : Color.Lerp(pixel, color, glow * 0.35f);
                    texture.SetPixel(x, y, sun);
                }
            }
        }

        static void DrawCloud(Texture2D texture, int cx, int cy, float size, Color color)
        {
            DrawBlob(texture, cx, cy, size * 0.42f, color);
            DrawBlob(texture, cx - (int)(size * 0.28f), cy - 8, size * 0.3f, color);
            DrawBlob(texture, cx + (int)(size * 0.3f), cy - 10, size * 0.34f, color);
        }

        static void DrawBlob(Texture2D texture, int cx, int cy, float radius, Color color)
        {
            int range = Mathf.CeilToInt(radius);
            for (int y = cy - range; y <= cy + range; y++)
            {
                if (y < 0 || y >= texture.height)
                {
                    continue;
                }

                for (int x = cx - range; x <= cx + range; x++)
                {
                    if (x < 0 || x >= texture.width)
                    {
                        continue;
                    }

                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (dist > radius)
                    {
                        continue;
                    }

                    float alpha = color.a * Mathf.Clamp01(1f - dist / radius);
                    Color baseColor = texture.GetPixel(x, y);
                    texture.SetPixel(x, y, Color.Lerp(baseColor, color, alpha));
                }
            }
        }

        static void DrawHill(Texture2D texture, int startX, int startY, int width, float height, Color color, float waveScale)
        {
            for (int x = 0; x < width; x++)
            {
                float t = x / (float)width;
                float wave = Mathf.Sin(t * Mathf.PI * 2.4f) * 0.08f + Mathf.Sin(t * Mathf.PI * 5.2f + 0.8f) * 0.04f;
                int hillTop = startY + Mathf.RoundToInt(height * (0.55f + wave));
                for (int y = startY; y < hillTop && y < texture.height; y++)
                {
                    float fade = (y - startY) / Mathf.Max(1f, hillTop - startY);
                    Color baseColor = texture.GetPixel(x, y);
                    texture.SetPixel(x, y, Color.Lerp(baseColor, color, 0.35f + fade * 0.65f));
                }
            }
        }

        static void DrawSoilBand(Texture2D texture, float bandHeight, Color soil, Color soilLight)
        {
            int band = Mathf.RoundToInt(bandHeight);
            for (int y = 0; y < band; y++)
            {
                float t = y / (float)band;
                Color ground = Color.Lerp(soil, soilLight, Mathf.Sin(t * Mathf.PI) * 0.25f + 0.25f);
                for (int x = 0; x < texture.width; x++)
                {
                    float speck = Mathf.PerlinNoise(x * 0.02f, y * 0.04f);
                    Color pixel = Color.Lerp(ground, soil * 0.85f, speck > 0.72f ? 0.2f : 0f);
                    texture.SetPixel(x, y, pixel);
                }
            }
        }

        static void DrawPlantSilhouette(Texture2D texture, int baseX, int baseY, float scale, Color color)
        {
            int stemHeight = Mathf.RoundToInt(180f * scale);
            int stemWidth = Mathf.Max(8, Mathf.RoundToInt(16f * scale));
            FillRect(texture, baseX - stemWidth / 2, baseY, stemWidth, stemHeight, color);

            DrawLeaf(texture, baseX - 50, baseY + stemHeight - 70, 72f * scale, 34f * scale, -28f, color * 1.08f);
            DrawLeaf(texture, baseX + 42, baseY + stemHeight - 110, 78f * scale, 36f * scale, 24f, color);
            DrawLeaf(texture, baseX - 34, baseY + stemHeight - 20, 64f * scale, 30f * scale, -12f, color * 1.05f);
        }

        static void DrawLeaf(
            Texture2D texture,
            int cx,
            int cy,
            float width,
            float height,
            float angleDeg,
            Color color)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            int rangeX = Mathf.CeilToInt(width);
            int rangeY = Mathf.CeilToInt(height);

            for (int y = -rangeY; y <= rangeY; y++)
            {
                for (int x = -rangeX; x <= rangeX; x++)
                {
                    float localX = x / width;
                    float localY = y / height;
                    float ellipse = localX * localX + localY * localY;
                    if (ellipse > 1f)
                    {
                        continue;
                    }

                    int px = cx + Mathf.RoundToInt(x * cos - y * sin);
                    int py = cy + Mathf.RoundToInt(x * sin + y * cos);
                    if (px < 0 || py < 0 || px >= texture.width || py >= texture.height)
                    {
                        continue;
                    }

                    texture.SetPixel(px, py, color);
                }
            }
        }

        static void DrawTallGrassClump(Texture2D texture, int baseX, int baseY, Color color)
        {
            for (int i = -3; i <= 3; i++)
            {
                int x = baseX + i * 10;
                int h = 90 + Mathf.Abs(i) * 8;
                FillRect(texture, x, baseY, 5, h, color);
            }
        }

        static void DrawRootTendrils(Texture2D texture, Color color)
        {
            int baseY = 40;
            int[] anchors = { 220, 520, 960, 1280, 1620 };
            for (int i = 0; i < anchors.Length; i++)
            {
                int x = anchors[i];
                DrawRootCurve(texture, x, baseY, x - 50, 8, color);
                DrawRootCurve(texture, x + 12, baseY, x + 80, 14, color);
            }
        }

        static void DrawRootCurve(Texture2D texture, int startX, int startY, int endX, int thickness, Color color)
        {
            int steps = 28;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(startX, endX, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(startY, startY + 70, t) + Mathf.Sin(t * Mathf.PI) * 18f);
                FillRect(texture, x, y, thickness, thickness + 2, color);
            }
        }

        static void FillRect(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int py = y; py < y + height; py++)
            {
                if (py < 0 || py >= texture.height)
                {
                    continue;
                }

                for (int px = x; px < x + width; px++)
                {
                    if (px < 0 || px >= texture.width)
                    {
                        continue;
                    }

                    texture.SetPixel(px, py, color);
                }
            }
        }
    }
}
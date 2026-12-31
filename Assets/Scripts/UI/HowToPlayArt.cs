using UnityEngine;

namespace Grow.UI
{
    /// <summary>
    /// Cute procedural illustrations for how-to pages (swap later for real screenshots).
    /// </summary>
    public static class HowToPlayArt
    {
        static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache = new();

        public static Sprite GetPageSprite(string pageId)
        {
            if (string.IsNullOrEmpty(pageId))
            {
                pageId = "seed";
            }

            // v3: top-left origin drawing (earlier versions were upside-down in UI).
            string cacheKey = pageId + "_v3";
            if (Cache.TryGetValue(cacheKey, out Sprite cached))
            {
                return cached;
            }

            Sprite sprite = pageId switch
            {
                "seed" => DrawSeedPlacement(),
                "roots" => DrawRoots(),
                "battle" => DrawRootBattle(),
                "resources" => DrawResources(),
                "stems" => DrawStems(),
                "flowers" => DrawFlowers(),
                "camera" => DrawCamera(),
                _ => DrawSeedPlacement()
            };

            Cache[cacheKey] = sprite;
            return sprite;
        }

        static Sprite DrawSeedPlacement()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            // Sky / soil split
            FillRect(tex, 0, 0, w, h / 2, new Color(0.55f, 0.78f, 0.95f));
            FillRect(tex, 0, h / 2, w, h / 2, new Color(0.42f, 0.3f, 0.18f));
            // Soft grass line
            FillRect(tex, 0, h / 2 - 6, w, 12, new Color(0.35f, 0.55f, 0.28f));
            // Floating seed
            FillCircle(tex, w / 2, h / 2 - 28, 22, new Color(0.72f, 0.48f, 0.16f));
            FillCircle(tex, w / 2 - 4, h / 2 - 34, 8, new Color(0.9f, 0.7f, 0.35f));
            // Click cursor
            DrawCursor(tex, w / 2 + 48, h / 2 - 10);
            // Hint ring
            DrawRing(tex, w / 2, h / 2 + 40, 36, 3, new Color(0.95f, 0.85f, 0.35f, 0.85f));
            return Finish(tex, w, h);
        }

        static Sprite DrawRoots()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            FillRect(tex, 0, 0, w, 70, new Color(0.4f, 0.62f, 0.9f));
            FillRect(tex, 0, 70, w, h - 70, new Color(0.28f, 0.2f, 0.12f));
            FillRect(tex, 0, 64, w, 12, new Color(0.32f, 0.5f, 0.24f));
            // Root network
            Color root = new(0.92f, 0.82f, 0.62f);
            DrawLine(tex, w / 2, 70, w / 2, 200, 5, root);
            DrawLine(tex, w / 2, 120, w / 2 - 70, 180, 4, root);
            DrawLine(tex, w / 2, 120, w / 2 + 80, 190, 4, root);
            DrawLine(tex, w / 2 - 70, 180, w / 2 - 110, 220, 3, root);
            DrawLine(tex, w / 2 + 80, 190, w / 2 + 40, 240, 3, root);
            // Tips / orbs
            FillCircle(tex, w / 2, 200, 8, new Color(0.45f, 0.85f, 1f));
            FillCircle(tex, w / 2 - 110, 220, 7, new Color(0.45f, 0.85f, 1f));
            FillCircle(tex, w / 2 + 40, 240, 7, new Color(0.45f, 0.85f, 1f));
            DrawCursor(tex, w / 2 + 55, 205);
            return Finish(tex, w, h);
        }

        static Sprite DrawRootBattle()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            // Underground soil bed
            FillRect(tex, 0, 0, w, 48, new Color(0.38f, 0.58f, 0.88f));
            FillRect(tex, 0, 48, w, h - 48, new Color(0.26f, 0.18f, 0.1f));
            FillRect(tex, 0, 44, w, 10, new Color(0.3f, 0.48f, 0.24f));

            Color playerRoot = new(0.92f, 0.82f, 0.58f);
            Color enemyRoot = new(0.72f, 0.55f, 0.78f);
            Color clash = new(1f, 0.45f, 0.2f);

            // Player roots from left
            DrawLine(tex, 40, 50, 120, 140, 6, playerRoot);
            DrawLine(tex, 120, 140, 190, 170, 5, playerRoot);
            DrawLine(tex, 120, 140, 150, 210, 4, playerRoot);
            FillCircle(tex, 190, 170, 9, new Color(0.4f, 1f, 0.55f));
            FillCircle(tex, 150, 210, 7, new Color(0.4f, 1f, 0.55f));

            // Enemy roots from right
            DrawLine(tex, 380, 50, 300, 130, 6, enemyRoot);
            DrawLine(tex, 300, 130, 230, 168, 5, enemyRoot);
            DrawLine(tex, 300, 130, 280, 205, 4, enemyRoot);
            FillCircle(tex, 230, 168, 9, new Color(0.95f, 0.45f, 0.9f));
            FillCircle(tex, 280, 205, 7, new Color(0.95f, 0.45f, 0.9f));

            // Clash spark at contact
            FillCircle(tex, 210, 170, 16, clash);
            FillCircle(tex, 210, 170, 10, new Color(1f, 0.85f, 0.35f));
            FillCircle(tex, 210, 170, 5, Color.white);
            DrawLine(tex, 198, 158, 190, 148, 3, clash);
            DrawLine(tex, 222, 158, 232, 146, 3, clash);
            DrawLine(tex, 210, 186, 210, 200, 3, clash);

            // Floating damage hint
            FillRounded(tex, 175, 95, 70, 28, 8, new Color(0.9f, 0.2f, 0.15f));
            // Mini "12" blocks as number stand-in
            FillRect(tex, 190, 102, 8, 16, Color.white);
            FillRect(tex, 202, 102, 8, 16, Color.white);
            FillRect(tex, 214, 102, 12, 6, Color.white);
            FillRect(tex, 214, 112, 12, 6, Color.white);

            // Grey loser stump (hint)
            DrawLine(tex, 280, 205, 310, 235, 4, new Color(0.45f, 0.45f, 0.43f));
            FillCircle(tex, 310, 235, 6, new Color(0.4f, 0.4f, 0.38f));

            return Finish(tex, w, h);
        }

        static Sprite DrawResources()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            FillRect(tex, 0, 0, w, h, new Color(0.1f, 0.14f, 0.12f));
            // Three bars
            DrawBar(tex, 50, 70, 320, 28, new Color(1f, 0.85f, 0.25f), 0.75f);
            DrawBar(tex, 50, 120, 320, 28, new Color(0.35f, 0.7f, 1f), 0.55f);
            DrawBar(tex, 50, 170, 320, 28, new Color(0.45f, 0.95f, 0.5f), 0.4f);
            // GP chip
            FillRounded(tex, 150, 210, 120, 36, 10, new Color(0.92f, 0.78f, 0.38f));
            return Finish(tex, w, h);
        }

        static Sprite DrawStems()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            FillRect(tex, 0, 0, w, h, new Color(0.55f, 0.78f, 0.95f));
            FillRect(tex, 0, 180, w, 80, new Color(0.4f, 0.3f, 0.16f));
            FillRect(tex, 0, 174, w, 10, new Color(0.34f, 0.52f, 0.26f));
            Color stem = new(0.32f, 0.62f, 0.28f);
            DrawLine(tex, w / 2, 180, w / 2, 60, 8, stem);
            // Lateral with bend
            DrawLine(tex, w / 2, 110, w / 2 + 70, 80, 6, stem);
            DrawLine(tex, w / 2 + 70, 80, w / 2 + 110, 40, 5, stem);
            FillCircle(tex, w / 2, 60, 9, new Color(0.55f, 0.95f, 0.42f));
            FillCircle(tex, w / 2 + 110, 40, 9, new Color(1f, 0.78f, 0.28f));
            // Leaves
            FillCircle(tex, w / 2 - 28, 100, 14, new Color(0.4f, 0.75f, 0.35f));
            FillCircle(tex, w / 2 + 28, 100, 14, new Color(0.4f, 0.75f, 0.35f));
            return Finish(tex, w, h);
        }

        static Sprite DrawFlowers()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            FillRect(tex, 0, 0, w, h, new Color(0.55f, 0.78f, 0.95f));
            FillRect(tex, 0, 190, w, 70, new Color(0.4f, 0.3f, 0.16f));
            DrawLine(tex, w / 2, 190, w / 2, 90, 7, new Color(0.32f, 0.62f, 0.28f));
            // Sunflower-ish head
            Color petal = new(0.98f, 0.82f, 0.15f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                int px = w / 2 + Mathf.RoundToInt(Mathf.Cos(a) * 28f);
                int py = 78 + Mathf.RoundToInt(Mathf.Sin(a) * 28f);
                FillCircle(tex, px, py, 10, petal);
            }

            FillCircle(tex, w / 2, 78, 16, new Color(0.42f, 0.28f, 0.1f));
            DrawCursor(tex, w / 2 + 50, 70);
            return Finish(tex, w, h);
        }

        static Sprite DrawCamera()
        {
            const int w = 420;
            const int h = 260;
            Texture2D tex = Blank(w, h);
            // Split view: surface | underground
            FillRect(tex, 0, 0, w / 2 - 2, h, new Color(0.55f, 0.78f, 0.95f));
            FillRect(tex, w / 2 + 2, 0, w / 2 - 2, h, new Color(0.22f, 0.16f, 0.1f));
            FillRect(tex, 0, 150, w / 2 - 2, 20, new Color(0.34f, 0.52f, 0.26f));
            DrawLine(tex, w / 4, 150, w / 4, 60, 6, new Color(0.32f, 0.62f, 0.28f));
            FillCircle(tex, w / 4, 55, 14, new Color(0.98f, 0.82f, 0.2f));
            DrawLine(tex, w * 3 / 4, 40, w * 3 / 4, 200, 5, new Color(0.9f, 0.8f, 0.6f));
            FillCircle(tex, w * 3 / 4, 200, 8, new Color(0.45f, 0.85f, 1f));
            // WASD hint boxes
            FillRounded(tex, 30, 210, 36, 28, 6, new Color(0.15f, 0.2f, 0.28f));
            FillRounded(tex, 72, 210, 36, 28, 6, new Color(0.15f, 0.2f, 0.28f));
            FillRounded(tex, 114, 210, 36, 28, 6, new Color(0.15f, 0.2f, 0.28f));
            return Finish(tex, w, h);
        }

        static Texture2D Blank(int w, int h)
        {
            Texture2D tex = new(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color clear = new(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, clear);
                }
            }

            return tex;
        }

        static Sprite Finish(Texture2D tex, int w, int h)
        {
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static void FillRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            for (int yy = y; yy < y + h && yy < tex.height; yy++)
            {
                if (yy < 0)
                {
                    continue;
                }

                for (int xx = x; xx < x + w && xx < tex.width; xx++)
                {
                    if (xx >= 0)
                    {
                        SetPixelSafe(tex, xx, yy, c);
                    }
                }
            }
        }

        static void FillCircle(Texture2D tex, int cx, int cy, int r, Color c)
        {
            int r2 = r * r;
            for (int y = -r; y <= r; y++)
            {
                for (int x = -r; x <= r; x++)
                {
                    if (x * x + y * y <= r2)
                    {
                        SetPixelSafe(tex, cx + x, cy + y, c);
                    }
                }
            }
        }

        static void DrawRing(Texture2D tex, int cx, int cy, int r, int thickness, Color c)
        {
            int outer2 = r * r;
            int inner = Mathf.Max(0, r - thickness);
            int inner2 = inner * inner;
            for (int y = -r; y <= r; y++)
            {
                for (int x = -r; x <= r; x++)
                {
                    int d = x * x + y * y;
                    if (d <= outer2 && d >= inner2)
                    {
                        SetPixelSafe(tex, cx + x, cy + y, c);
                    }
                }
            }
        }

        static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, int thickness, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                FillCircle(tex, x, y, thickness / 2, c);
            }
        }

        static void DrawCursor(Texture2D tex, int x, int y)
        {
            Color white = new(0.95f, 0.95f, 0.95f);
            Color edge = new(0.1f, 0.1f, 0.12f);
            for (int i = 0; i < 16; i++)
            {
                for (int j = 0; j <= i / 2 + 1; j++)
                {
                    SetPixelSafe(tex, x + j, y + i, edge);
                }
            }

            for (int i = 1; i < 14; i++)
            {
                for (int j = 1; j < i / 2 + 1; j++)
                {
                    SetPixelSafe(tex, x + j, y + i, white);
                }
            }
        }

        static void DrawBar(Texture2D tex, int x, int y, int w, int h, Color fill, float amount)
        {
            FillRounded(tex, x, y, w, h, 8, new Color(0.18f, 0.2f, 0.22f));
            int fillW = Mathf.RoundToInt(w * Mathf.Clamp01(amount));
            if (fillW > 8)
            {
                FillRounded(tex, x + 2, y + 2, fillW - 4, h - 4, 6, fill);
            }
        }

        static void FillRounded(Texture2D tex, int x, int y, int w, int h, int radius, Color c)
        {
            for (int yy = 0; yy < h; yy++)
            {
                for (int xx = 0; xx < w; xx++)
                {
                    float dx = Mathf.Max(Mathf.Abs(xx + 0.5f - w * 0.5f) - (w * 0.5f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(yy + 0.5f - h * 0.5f) - (h * 0.5f - radius), 0f);
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        SetPixelSafe(tex, x + xx, y + yy, c);
                    }
                }
            }
        }

        static void SetPixelSafe(Texture2D tex, int x, int y, Color c)
        {
            // Callers use top-left origin (y down); Unity textures are bottom-left (y up).
            int uy = tex.height - 1 - y;
            if (x >= 0 && uy >= 0 && x < tex.width && uy < tex.height)
            {
                tex.SetPixel(x, uy, c);
            }
        }
    }
}

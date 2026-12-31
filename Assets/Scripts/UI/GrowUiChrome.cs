using UnityEngine;
using UnityEngine.UI;

namespace Grow.UI
{
    /// <summary>
    /// Shared UI sprites / chrome so panels and text boxes match across menus.
    /// </summary>
    public static class GrowUiChrome
    {
        static Sprite roundedSprite;
        static Sprite circleSprite;

        public static Sprite RoundedSprite
        {
            get
            {
                if (roundedSprite != null)
                {
                    return roundedSprite;
                }

                const int size = 64;
                Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };

                Color clear = new(0f, 0f, 0f, 0f);
                float radius = 14f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f);
                        float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        texture.SetPixel(x, y, dist <= radius ? Color.white : clear);
                    }
                }

                texture.Apply();
                roundedSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, size, size),
                    new Vector2(0.5f, 0.5f),
                    size,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius));
                return roundedSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (circleSprite != null)
                {
                    return circleSprite;
                }

                const int size = 64;
                Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
                Color clear = new(0f, 0f, 0f, 0f);
                float radius = size * 0.5f - 1f;
                Vector2 center = new(radius, radius);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), center);
                        texture.SetPixel(x, y, dist <= radius ? Color.white : clear);
                    }
                }

                texture.Apply();
                circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
                return circleSprite;
            }
        }

        public static void StyleRoundedPanel(Image image, Color color)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = RoundedSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static Font MenuFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                return font;
            }

            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 18);
        }
    }
}

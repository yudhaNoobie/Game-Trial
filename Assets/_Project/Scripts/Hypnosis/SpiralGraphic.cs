using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Builds a simple purple spiral sprite at runtime so the phone UI needs no imported art.
    /// </summary>
    public static class SpiralGraphic
    {
        public static Sprite CreateSprite(int size = 256)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color[] pixels = new Color[size * size];
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > maxR)
                    {
                        pixels[y * size + x] = clear;
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx);
                    float spiral = Mathf.Sin(angle * 3f + r * 0.18f);
                    float band = Mathf.SmoothStep(0.15f, 0.85f, spiral * 0.5f + 0.5f);
                    float fade = 1f - Mathf.Clamp01((r - maxR * 0.82f) / (maxR * 0.18f));
                    Color color = Color.Lerp(new Color(0.28f, 0.08f, 0.48f, 0.15f), new Color(0.78f, 0.42f, 1f, 0.95f), band);
                    color.a *= fade;
                    pixels[y * size + x] = color;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static void Apply(Image image)
        {
            if (image == null)
            {
                return;
            }

            image.sprite = CreateSprite();
            image.color = Color.white;
            image.preserveAspect = true;
        }
    }
}

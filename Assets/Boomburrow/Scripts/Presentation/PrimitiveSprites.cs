using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Small runtime-generated sprites used by effects and UI.</summary>
    public static class PrimitiveSprites
    {
        private static readonly Dictionary<int, Sprite> _circles = new Dictionary<int, Sprite>();
        private static Sprite _square;

        public static Sprite Circle(int size = 64)
        {
            if (_circles.TryGetValue(size, out var existing) && existing != null) return existing;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float r = size * 0.5f;
            float r2 = r * r;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float d2 = dx * dx + dy * dy;
                    // Filled disc with a 1px feathered edge for a clean look.
                    float a = d2 <= r2 ? Mathf.Clamp01(r - Mathf.Sqrt(d2)) : 0f;
                    byte alpha = (byte)(a * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _circles[size] = sprite;
            return sprite;
        }

        private static Sprite _rounded;

        /// <summary>A white rounded-rect sprite with 9-slice borders, for UI panels/buttons.</summary>
        public static Sprite RoundedRect(int size = 64, int radius = 16)
        {
            if (_rounded != null) return _rounded;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, radius, size - 1 - radius);
                    float cy = Mathf.Clamp(y, radius, size - 1 - radius);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _rounded;
        }

        public static Sprite Square()
        {
            if (_square != null) return _square;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return _square;
        }

        // ---------------------------------------------------------------------------------------
        // White procedural sprites used by the menu and HUD.
        // ---------------------------------------------------------------------------------------

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <summary>Soft radial glow: white at the centre fading to transparent at the rim.
        /// Higher <paramref name="power"/> = tighter, more concentrated core.</summary>
        public static Sprite RadialGlow(int size = 256, float power = 2.2f)
        {
            string key = "glow_" + size + "_" + power.ToString("0.00");
            if (_cache.TryGetValue(key, out var hit) && hit != null) return hit;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - r) / r;
                    float dy = (y + 0.5f - r) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), power);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _cache[key] = sp; return sp;
        }

        /// <summary>Simple linear gradient sprite for stretched UI images.</summary>
        public static Sprite Gradient(Color a, Color b, bool horizontal = false, int n = 256)
        {
            string key = "grad_" + a + "_" + b + "_" + horizontal + "_" + n;
            if (_cache.TryGetValue(key, out var hit) && hit != null) return hit;

            int w = horizontal ? n : 4;
            int h = horizontal ? 4 : n;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float t = horizontal ? x / (float)(w - 1) : y / (float)(h - 1);
                    px[y * w + x] = Color.Lerp(a, b, t);
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sp; return sp;
        }

        /// <summary>Vignette sprite for full-screen overlays.</summary>
        public static Sprite Vignette(int size = 512, float inner = 0.35f, float power = 1.7f, float maxAlpha = 0.92f)
        {
            string key = "vig_" + size + "_" + inner.ToString("0.00") + "_" + power.ToString("0.00") + "_" + maxAlpha.ToString("0.00");
            if (_cache.TryGetValue(key, out var hit) && hit != null) return hit;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - r) / r;
                    float dy = (y + 0.5f - r) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01((d - inner) / (1f - inner));
                    float a = Mathf.Pow(t, power) * maxAlpha;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _cache[key] = sp; return sp;
        }

        /// <summary>Soft rounded rectangle sprite for shadows and glows.</summary>
        public static Sprite RoundedRectSoft(int size = 128, int radius = 40)
        {
            string key = "rrsoft_" + size + "_" + radius;
            if (_cache.TryGetValue(key, out var hit) && hit != null) return hit;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, radius, size - 1 - radius);
                    float cy = Mathf.Clamp(y, radius, size - 1 - radius);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01(1f - d / radius);
                    a *= a; // ease so the falloff reads as a soft blur
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            _cache[key] = sp; return sp;
        }

        /// <summary>A thin ring/outline circle, for reticles and decorative accents.</summary>
        public static Sprite Ring(int size = 128, float thickness = 6f)
        {
            string key = "ring_" + size + "_" + thickness.ToString("0.0");
            if (_cache.TryGetValue(key, out var hit) && hit != null) return hit;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - (r - thickness * 0.5f)) / (thickness * 0.5f));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _cache[key] = sp; return sp;
        }
    }
}

using UnityEngine;

namespace Game.Runtime.UI
{
    /// <summary>Anti-aliased UI icons generated at runtime, so the sample needs no image files.</summary>
    public static class ProceduralSprites
    {
        public static Sprite CreateGear(int size = 128, int teeth = 8)
        {
            float radius = size * 0.5f - 1f;
            float holeRadius = radius * 0.3f;

            return CreateSprite("Gear", size, (dx, dy) =>
            {
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                float tooth = Mathf.Clamp01(Mathf.Cos(angle * teeth) * 2.5f + 0.5f); // 1 on a tooth, 0 between
                float outer = radius * (0.72f + 0.25f * tooth);
                return Mathf.Clamp01(outer - distance + 0.5f) * Mathf.Clamp01(distance - holeRadius + 0.5f);
            });
        }

        public static Sprite CreateCircle(int size = 64)
        {
            float radius = size * 0.5f - 1f;
            return CreateSprite("Circle", size, (dx, dy) => Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
        }

        /// <summary>Soft white glow: alpha falls smoothly from the centre to 0 at the edge (no hard rim).</summary>
        public static Sprite CreateGlow(int size = 64)
        {
            float radius = size * 0.5f;
            return CreateSprite("Glow", size, (dx, dy) =>
            {
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / radius);
                float falloff = 1f - d * d * (3f - 2f * d); // smoothstep from 1 at the centre to 0 at the edge
                return falloff * falloff;
            });
        }

        /// <summary>Two vertical bars.</summary>
        public static Sprite CreatePause(int size = 128)
        {
            float r = size * 0.5f;
            return CreateSprite("Pause", size, (dx, dy) =>
            {
                float bar = Mathf.Abs(Mathf.Abs(dx) - r * 0.32f) - r * 0.15f; // two bars, mirrored around the centre
                return Mathf.Clamp01(0.5f - Mathf.Max(bar, Mathf.Abs(dy) - r * 0.62f));
            });
        }

        /// <summary>Right-pointing triangle, nudged right so it looks optically centred.</summary>
        public static Sprite CreatePlay(int size = 128)
        {
            float r = size * 0.5f;
            var a = new Vector2(-0.42f * r, 0.66f * r);
            var b = new Vector2(0.66f * r, 0f);
            var c = new Vector2(-0.42f * r, -0.66f * r);

            return CreateSprite("Play", size, (dx, dy) =>
            {
                var p = new Vector2(dx, dy);
                float inside = Mathf.Min(EdgeDistance(a, b, p), Mathf.Min(EdgeDistance(b, c, p), EdgeDistance(c, a, p)));
                return Mathf.Clamp01(inside + 0.5f);
            });
        }

        /// <summary>Tileable grey grain, used to make the pause glass look frosted.</summary>
        public static Texture2D CreateNoise(int size = 128, int seed = 7)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Noise",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
            };

            var random = new System.Random(seed);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)random.Next(256);
                pixels[i] = new Color32(v, v, v, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Signed distance from <paramref name="p"/> to the edge a→b; positive on the inside of a clockwise triangle.</summary>
        static float EdgeDistance(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 edge = b - a;
            Vector2 inward = new Vector2(-edge.y, edge.x).normalized * -1f;
            return Vector2.Dot(p - a, inward);
        }

        static Sprite CreateSprite(string name, int size, System.Func<float, float, float> alphaAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte alpha = (byte)(alphaAt(x - center, y - center) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

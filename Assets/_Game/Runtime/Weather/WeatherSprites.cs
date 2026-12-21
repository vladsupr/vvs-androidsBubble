using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// Textures for the sky and the weather, drawn in code once at startup (no image files). Every sprite is one world
    /// unit wide (pixels per unit = the texture's width), so a uniform scale sets its width directly.
    /// </summary>
    public static class WeatherSprites
    {
        // The volcano's outline, as fractions of its texture height and width.
        const float PeakHeight = 0.84f;
        const float CraterHalfWidth = 0.05f;
        const float CraterDepth = 0.035f;

        public static SpriteRenderer CreateRenderer(Transform parent, string name, Sprite sprite, int sortingOrder)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>Destroys a sprite made here together with its texture.</summary>
        public static void Destroy(Sprite sprite)
        {
            if (sprite == null) return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }

        /// <summary>Opacity ramp for the sky's top colour: clear at the bottom, opaque at the top (smoothstep).</summary>
        public static Texture2D CreateSkyRamp()
        {
            const int height = 256;
            var pixels = new Color32[height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                pixels[y] = new Color32(255, 255, 255, ToByte(t * t * (3f - 2f * t)));
            }

            var texture = NewTexture("Sky Ramp", 1, height);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>The sun: a soft-edged disc in a wide, faint halo. No rays, no glare and no hard edge.</summary>
        public static Sprite CreateSun(int size = 128)
        {
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - centre) / centre, dy = (y - centre) / centre;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float disc = 1f - Smoothstep(0.12f, 0.24f, r);
                float halo = r < 1f ? Mathf.Pow(1f - r, 2.6f) * 0.42f : 0f;
                pixels[y * size + x] = new Color32(255, 255, 255, ToByte(disc * 0.85f + halo));
            }
            return NewSprite("Sun", size, size, pixels, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// The storm ceiling: a band of soft cloud, opaque along the top with a billowy lower edge and gentle light and
        /// shade inside. It tiles left to right, and its pivot is the top centre.
        /// </summary>
        public static Sprite CreateCeiling(int width = 256, int height = 96, int seed = 11)
        {
            var random = new System.Random(seed);
            var octaves = new PeriodicNoise[4];
            for (int i = 0; i < octaves.Length; i++) octaves[i] = new PeriodicNoise(random, 5 << i, 2 << i);

            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width; // wraps: the last column meets the first
                float edge = 0.42f + 0.55f * (Fbm(octaves, u, 0.5f, 2) - 0.5f);
                for (int y = 0; y < height; y++)
                {
                    float v = y / (height - 1f);
                    float n = Contrast(Fbm(octaves, u, v, octaves.Length), 2.2f);
                    float alpha = Smoothstep(edge - 0.16f, edge + 0.16f, v + (n - 0.5f) * 0.3f);
                    float shade = (0.66f + 0.34f * n) * (0.8f + 0.2f * Smoothstep(edge, edge + 0.35f, v)); // darker underside
                    pixels[y * width + x] = new Color32(ToByte(shade), ToByte(shade), ToByte(shade), ToByte(alpha));
                }
            }
            return NewSprite("Storm Ceiling", width, height, pixels, new Vector2(0.5f, 1f));
        }

        /// <summary>One rain streak: thin, with a bright head at the bottom and a long fading tail above.</summary>
        public static Sprite CreateRainStreak()
        {
            const int width = 8, height = 64;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f); // 0 = the head
                float along = t < 0.1f ? t / 0.1f : Mathf.Pow(1f - (t - 0.1f) / 0.9f, 1.5f);
                for (int x = 0; x < width; x++)
                {
                    float across = 1f - Mathf.Abs((x - (width - 1) * 0.5f) / (width * 0.5f));
                    pixels[y * width + x] = new Color32(255, 255, 255, ToByte(along * across * across));
                }
            }
            return NewSprite("Rain Streak", width, height, pixels, new Vector2(0.5f, 0.5f));
        }

        /// <summary>A jagged lightning bolt with a thin bright core, a soft glow and one branch. Its pivot is the top centre.</summary>
        public static Sprite CreateBolt(int seed)
        {
            const int width = 64, height = 256;
            var random = new System.Random(seed);
            var core = new float[width * height];
            var glow = new float[width * height];

            var main = new List<Vector2>
            {
                new Vector2(width * 0.5f, height - 2f),
                new Vector2(width * 0.5f + Range(random, -12f, 12f), 8f),
            };
            Jag(main, random, 16f, 5, width);
            Stroke(core, glow, width, height, main, 1.6f, 0.7f, 1f, 0.8f, 2.6f);

            int from = (int)(main.Count * Range(random, 0.3f, 0.55f));
            Vector2 start = main[from];
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            var branch = new List<Vector2>
            {
                start,
                start + new Vector2(side * Range(random, 10f, 18f), -Range(random, 50f, 90f)),
            };
            Jag(branch, random, 7f, 4, width);
            Stroke(core, glow, width, height, branch, 0.9f, 0.4f, 0.8f, 0.5f, 2f);

            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, ToByte(core[i] + glow[i] * 0.5f * (1f - core[i])));
            return NewSprite("Lightning Bolt", width, height, pixels, new Vector2(0.5f, 1f));
        }

        /// <summary>
        /// A volcano on the horizon: a dark cone with concave slopes and a shallow crater, faintly lit red along its upper
        /// outline. Its pivot is the bottom centre. <paramref name="crater"/> is the crater's centre relative to the pivot,
        /// in sprite units (1 = the sprite's width).
        /// </summary>
        public static Sprite CreateVolcano(int seed, out Vector2 crater)
        {
            const int width = 256, height = 128;
            float[] profile = VolcanoProfile(width, seed);
            var foot = new Color(0.05f, 0.02f, 0.025f);
            var summit = new Color(0.12f, 0.035f, 0.035f);
            var rim = new Color(0.42f, 0.08f, 0.03f);

            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float top = profile[x] * (height - 1);
                for (int y = 0; y < height; y++)
                {
                    float alpha = Mathf.Clamp01(top - y + 0.5f);
                    if (alpha <= 0f) continue;
                    float v = y / (height - 1f);
                    Color color = Color.Lerp(foot, summit, v / PeakHeight);
                    color = Color.Lerp(color, rim, Smoothstep(top - 6f, top, y) * Smoothstep(0.5f, 0.8f, v) * 0.6f);
                    pixels[y * width + x] = new Color32(ToByte(color.r), ToByte(color.g), ToByte(color.b), ToByte(alpha));
                }
            }

            crater = new Vector2(0f, profile[width / 2] * (height - 1) / width);
            return NewSprite("Volcano", width, height, pixels, new Vector2(0.5f, 0f));
        }

        /// <summary>
        /// Glowing lava for the volcano of the same <paramref name="seed"/> (same frame and pivot, drawn over it): a bright
        /// crater rim and streams running down the slopes, dimmer as they cool.
        /// </summary>
        public static Sprite CreateLava(int seed)
        {
            const int width = 256, height = 128;
            float[] profile = VolcanoProfile(width, seed);
            var random = new System.Random(seed + 1);
            var core = new float[width * height];
            var glow = new float[width * height];

            // The crater rim: a flat, glowing ellipse.
            float cx = width * 0.5f, cy = profile[width / 2] * (height - 1);
            for (int y = Mathf.Max(0, (int)cy - 12); y < Mathf.Min(height, (int)cy + 12); y++)
            for (int x = (int)cx - 30; x < (int)cx + 30; x++)
            {
                float ex = (x - cx) / 15f, ey = (y - cy) / 4.5f;
                float g = Mathf.Exp(-(ex * ex + ey * ey) * 1.2f);
                int index = y * width + x;
                glow[index] = Mathf.Max(glow[index], g);
                core[index] = Mathf.Max(core[index], Mathf.Clamp01(g * 1.6f - 0.6f));
            }

            // Streams down the front of the cone, inside its outline.
            var points = new List<Vector2>();
            for (int s = 0; s < 4; s++)
            {
                float side = s % 2 == 0 ? -1f : 1f;
                float spread = Range(random, 0.06f, 0.18f);
                float length = Range(random, 0.55f, 0.95f);
                float phase = Range(random, 0f, 6.28f);
                points.Clear();
                for (int i = 0; i <= 24; i++)
                {
                    float t = i / 24f * length;
                    float u = 0.5f + side * (0.012f + spread * Mathf.Pow(t, 1.3f)) + 0.01f * Mathf.Sin(t * 11f + phase);
                    float outline = profile[Mathf.Clamp((int)(u * (width - 1)), 0, width - 1)];
                    float v = Mathf.Min(outline - 0.02f, PeakHeight - 0.04f - 0.62f * t);
                    points.Add(new Vector2(u * (width - 1), v * (height - 1)));
                }
                Stroke(core, glow, width, height, points, 1.6f, 0.6f, 1f, 0.35f, 2.4f);
            }

            var hot = new Color(1f, 0.86f, 0.4f);
            var warm = new Color(1f, 0.3f, 0.05f);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color color = Color.Lerp(warm, hot, core[i]);
                pixels[i] = new Color32(ToByte(color.r), ToByte(color.g), ToByte(color.b), ToByte(core[i] + glow[i] * 0.7f));
            }
            return NewSprite("Lava", width, height, pixels, new Vector2(0.5f, 0f));
        }

        /// <summary>
        /// A tongue of flame with a broad, rounded base and a tip that leans a little to one side: yellow-white at the
        /// heart, through orange to a dark red tip, with soft edges. Its pivot is the bottom centre.
        /// </summary>
        public static Sprite CreateFlame()
        {
            const int width = 64, height = 128;
            var tip = new Color(0.7f, 0.1f, 0.04f);
            var body = new Color(1f, 0.48f, 0.08f);
            var heart = new Color(1f, 0.88f, 0.5f);

            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (height - 1f);
                float halfWidth = 0.62f * Mathf.Pow(1f - v, 0.75f) * Mathf.Sqrt(Mathf.Clamp01(v / 0.12f + 0.35f));
                if (halfWidth <= 0.002f) continue;
                float centre = 0.12f * Mathf.Sin(v * 3.6f) * v; // the lean of the tip
                for (int x = 0; x < width; x++)
                {
                    float u = Mathf.Abs((x - (width - 1) * 0.5f) / (width * 0.5f) - centre);
                    float inside = 1f - Smoothstep(halfWidth * 0.3f, halfWidth, u);
                    if (inside <= 0f) continue;
                    float heat = Mathf.Clamp01(1f - u / halfWidth) * Mathf.Pow(1f - v, 1.2f);
                    Color color = heat > 0.45f ? Color.Lerp(body, heart, (heat - 0.45f) / 0.55f) : Color.Lerp(tip, body, heat / 0.45f);
                    float alpha = inside * (1f - Mathf.Pow(v, 2.5f));
                    pixels[y * width + x] = new Color32(ToByte(color.r), ToByte(color.g), ToByte(color.b), ToByte(alpha));
                }
            }
            return NewSprite("Flame", width, height, pixels, new Vector2(0.5f, 0f));
        }

        // ---- Helpers --------------------------------------------------------------------------------

        /// <summary>The volcano's outline: its height (0 to 1 of the texture height) at each column.</summary>
        static float[] VolcanoProfile(int width, int seed)
        {
            var bumps = new PeriodicNoise(new System.Random(seed), 24, 1);
            var heights = new float[width];
            for (int x = 0; x < width; x++)
            {
                float u = x / (width - 1f);
                float d = Mathf.Abs(u - 0.5f);
                float h;
                if (d < CraterHalfWidth)
                {
                    float k = d / CraterHalfWidth;
                    h = PeakHeight - CraterDepth * (1f - k * k); // a shallow dip between two rims
                }
                else
                {
                    h = PeakHeight * Mathf.Pow(1f - (d - CraterHalfWidth) / (0.5f - CraterHalfWidth), 1.7f); // concave slopes
                }
                h += (bumps.Sample(u, 0.5f) - 0.5f) * 0.05f * (1f - h); // rugged lower slopes
                heights[x] = Mathf.Clamp01(h);
            }
            return heights;
        }

        /// <summary>Midpoint displacement: splits every segment <paramref name="levels"/> times, pushing each new point sideways.</summary>
        static void Jag(List<Vector2> points, System.Random random, float displacement, int levels, int width)
        {
            for (int level = 0; level < levels; level++)
            {
                for (int i = points.Count - 1; i > 0; i--)
                {
                    Vector2 mid = (points[i - 1] + points[i]) * 0.5f;
                    mid.x = Mathf.Clamp(mid.x + Range(random, -displacement, displacement), 8f, width - 9f);
                    mid.y += Range(random, -displacement, displacement) * 0.25f;
                    points.Insert(i, mid);
                }
                displacement *= 0.55f;
            }
        }

        /// <summary>
        /// Draws a polyline into a core (sharp, anti-aliased) and a glow (exponential falloff) layer, keeping the
        /// brightest value per pixel. Width and brightness taper from the first point to the last.
        /// </summary>
        static void Stroke(float[] core, float[] glow, int width, int height, List<Vector2> points,
            float startHalfWidth, float endHalfWidth, float startBrightness, float endBrightness, float glowSize)
        {
            float reach = glowSize * 3.5f;
            for (int i = 1; i < points.Count; i++)
            {
                float k = i / (float)(points.Count - 1);
                float halfWidth = Mathf.Lerp(startHalfWidth, endHalfWidth, k);
                float brightness = Mathf.Lerp(startBrightness, endBrightness, k);
                Vector2 a = points[i - 1], b = points[i];
                int xMin = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - reach));
                int xMax = Mathf.Min(width - 1, (int)(Mathf.Max(a.x, b.x) + reach) + 1);
                int yMin = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - reach));
                int yMax = Mathf.Min(height - 1, (int)(Mathf.Max(a.y, b.y) + reach) + 1);
                for (int y = yMin; y <= yMax; y++)
                for (int x = xMin; x <= xMax; x++)
                {
                    float d = DistanceToSegment(new Vector2(x, y), a, b);
                    int index = y * width + x;
                    float c = Mathf.Clamp01(halfWidth - d + 0.5f) * brightness;
                    float g = Mathf.Exp(-d / glowSize) * brightness;
                    if (c > core[index]) core[index] = c;
                    if (g > glow[index]) glow[index] = g;
                }
            }
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Smooth value noise that wraps left to right (across <c>u</c> = 0..1), for tileable textures.</summary>
        sealed class PeriodicNoise
        {
            readonly float[] _values;
            readonly int _cellsX;
            readonly int _cellsY;

            public PeriodicNoise(System.Random random, int cellsX, int cellsY)
            {
                _cellsX = cellsX;
                _cellsY = cellsY;
                _values = new float[cellsX * (cellsY + 1)];
                for (int i = 0; i < _values.Length; i++) _values[i] = (float)random.NextDouble();
            }

            /// <param name="u">Across; wraps every 1.</param>
            /// <param name="v">Up, 0 to 1.</param>
            public float Sample(float u, float v)
            {
                float x = (u - Mathf.Floor(u)) * _cellsX;
                float y = Mathf.Clamp01(v) * _cellsY;
                int x0 = Mathf.Min((int)x, _cellsX - 1), y0 = Mathf.Min((int)y, _cellsY - 1);
                int x1 = (x0 + 1) % _cellsX, y1 = y0 + 1;
                float fx = Fade(x - x0), fy = Fade(y - y0);
                float bottom = Mathf.Lerp(_values[y0 * _cellsX + x0], _values[y0 * _cellsX + x1], fx);
                float top = Mathf.Lerp(_values[y1 * _cellsX + x0], _values[y1 * _cellsX + x1], fx);
                return Mathf.Lerp(bottom, top, fy);
            }

            static float Fade(float t) => t * t * (3f - 2f * t);
        }

        static float Fbm(PeriodicNoise[] octaves, float u, float v, int count)
        {
            float sum = 0f, total = 0f, amplitude = 0.5f;
            for (int i = 0; i < count; i++)
            {
                sum += octaves[i].Sample(u, v) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
            }
            return sum / total;
        }

        static float Contrast(float value, float amount) => Mathf.Clamp01((value - 0.5f) * amount + 0.5f);

        /// <summary>GLSL-style smoothstep: 0 below <paramref name="edge0"/>, 1 above <paramref name="edge1"/>.</summary>
        static float Smoothstep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        static byte ToByte(float value) => (byte)(Mathf.Clamp01(value) * 255f + 0.5f);

        static Texture2D NewTexture(string name, int width, int height) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

        static Sprite NewSprite(string name, int width, int height, Color32[] pixels, Vector2 pivot)
        {
            var texture = NewTexture(name, width, height);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, width, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}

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

        /// <summary>Thin soft-edged ring (shockwaves). <paramref name="thickness"/> is a fraction of the radius.</summary>
        public static Sprite CreateRing(int size = 128, float thickness = 0.14f)
        {
            float radius = size * 0.5f - 1f;
            float inner = radius * (1f - thickness);
            return CreateSprite("Ring", size, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return Mathf.Clamp01(radius - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
            });
        }

        /// <summary>Fan of soft light rays from the centre, fading outwards.</summary>
        public static Sprite CreateRays(int size = 256, int rays = 12)
        {
            float radius = size * 0.5f;
            return CreateSprite("Rays", size, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                if (d >= 1f) return 0f;
                float ray = Mathf.Clamp01((Mathf.Cos(Mathf.Atan2(dy, dx) * rays) - 0.55f) * 3f);
                return ray * (1f - d) * Mathf.Clamp01(d * 6f);
            });
        }

        /// <summary>Four-point twinkle star with a soft core.</summary>
        public static Sprite CreateSparkle(int size = 64)
        {
            float radius = size * 0.5f;
            return CreateSprite("Sparkle", size, (dx, dy) =>
            {
                float ax = Mathf.Abs(dx) / radius, ay = Mathf.Abs(dy) / radius;
                float arms = Mathf.Clamp01(1f - ax / 0.12f) * Mathf.Clamp01(1f - ay) +
                             Mathf.Clamp01(1f - ay / 0.12f) * Mathf.Clamp01(1f - ax);
                float d = Mathf.Sqrt(ax * ax + ay * ay);
                float core = Mathf.Clamp01(1f - d / 0.35f);
                return Mathf.Clamp01(arms + core * core);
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

        /// <summary>
        /// Heart built from two circles on a 45°-rotated square. <paramref name="side"/> 0 gives the whole heart;
        /// -1 / +1 give its left / right half, split along a zig-zag crack (for the breaking-heart animation).
        /// </summary>
        public static Sprite CreateHeart(int size = 128, int side = 0)
        {
            float scale = size * 0.5f - 1f; // pixels per unit; the heart spans about -0.95..0.95
            const float r = 0.5565f;        // lobe radius = half the square's side
            const float cy = -0.082f;       // square centre, chosen so the heart is vertically centred
            float h = r * 1.41421356f;      // half-diagonal of the square
            var leftLobe = new Vector2(-h * 0.5f, cy + h * 0.5f);
            var rightLobe = new Vector2(h * 0.5f, cy + h * 0.5f);
            const float halfGap = 0.025f;

            return CreateSprite(side == 0 ? "Heart" : side < 0 ? "Heart Left" : "Heart Right", size, (dx, dy) =>
            {
                var p = new Vector2(dx, dy) / scale;
                float qx = (p.x + (p.y - cy)) * 0.70710678f; // rotate by -45° about the square centre
                float qy = ((p.y - cy) - p.x) * 0.70710678f;
                float square = Mathf.Max(Mathf.Abs(qx), Mathf.Abs(qy)) - r;
                float lobes = Mathf.Min(Vector2.Distance(p, leftLobe), Vector2.Distance(p, rightLobe)) - r;
                float alpha = Mathf.Clamp01(0.5f - Mathf.Min(square, lobes) * scale);
                if (side == 0) return alpha;

                float crack = CrackX(p.y);
                float across = side < 0 ? crack - halfGap - p.x : p.x - crack - halfGap;
                return alpha * Mathf.Clamp01(across * scale + 0.5f);
            });
        }

        /// <summary>
        /// Soft glow along all four edges and clear in the middle, as a 9-sliced sprite: draw it with
        /// <c>Image.Type.Sliced</c> stretched over the screen, and the glow keeps the same width on every side.
        /// </summary>
        public static Sprite CreateEdgeGlow(int size = 64)
        {
            float half = size * 0.5f;
            var sprite = CreateSprite("Edge Glow", size, (dx, dy) =>
            {
                float x = 1f - Mathf.Clamp01((half - Mathf.Abs(dx)) / half); // 1 at the left/right edge, 0 in the middle
                float y = 1f - Mathf.Clamp01((half - Mathf.Abs(dy)) / half);
                float edge = Mathf.Max(x, y);
                return edge * edge * edge;
            }, new Vector4(half - 1f, half - 1f, half - 1f, half - 1f));
            return sprite;
        }

        /// <summary>White rounded square with a 9-slice border, for panels of any size (<c>Image.Type.Sliced</c>).</summary>
        public static Sprite CreateRoundedRect(int size = 128, float radius = 44f)
        {
            float inner = size * 0.5f - radius; // half-size of the straight part
            return CreateSprite("Rounded Rect", size, (dx, dy) =>
            {
                float qx = Mathf.Abs(dx) - inner;
                float qy = Mathf.Abs(dy) - inner;
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                return Mathf.Clamp01(0.5f - outside);
            }, new Vector4(radius, radius, radius, radius));
        }

        /// <summary>A gold coin: a darker rim, an embossed inner ring, a slot mark and a shine (the "steals points" badge).</summary>
        public static Sprite CreateCoin(int size = 64)
        {
            float radius = size * 0.5f - 1f;
            var gold = new Color(1f, 0.8f, 0.2f);
            var rim = new Color(0.72f, 0.46f, 0.05f);
            var shine = new Color(1f, 0.96f, 0.7f);

            return CreateColorSprite("Coin", size, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                float alpha = Mathf.Clamp01((1f - d) * radius + 0.5f);
                Color color = gold;
                if (d > 0.8f) color = rim;                                                   // outer rim
                else if (Mathf.Abs(d - 0.62f) < 0.05f) color = rim;                           // embossed ring
                else if (Mathf.Abs(dx) < radius * 0.09f && Mathf.Abs(dy) < radius * 0.36f) color = rim; // slot mark
                float glint = Mathf.Clamp01(1f - new Vector2(dx / radius + 0.35f, dy / radius - 0.35f).magnitude / 0.3f);
                color = Color.Lerp(color, shine, glint * 0.8f);
                color.a = alpha;
                return color;
            });
        }

        /// <summary>Zig-zag line down the middle of the heart, as an x offset for a given y.</summary>
        static float CrackX(float y)
        {
            float t = Mathf.Repeat(y / 0.36f, 1f);
            return 0.09f * (t < 0.5f ? 4f * t - 1f : 3f - 4f * t);
        }

        /// <summary>Signed distance from <paramref name="p"/> to the edge a→b; positive on the inside of a clockwise triangle.</summary>
        static float EdgeDistance(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 edge = b - a;
            Vector2 inward = new Vector2(-edge.y, edge.x).normalized * -1f;
            return Vector2.Dot(p - a, inward);
        }

        static Sprite CreateSprite(string name, int size, System.Func<float, float, float> alphaAt, Vector4 border = default) =>
            CreateColorSprite(name, size, (dx, dy) => new Color(1f, 1f, 1f, alphaAt(dx, dy)), border);

        static Sprite CreateColorSprite(string name, int size, System.Func<float, float, Color> colorAt, Vector4 border = default)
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
                pixels[y * size + x] = colorAt(x - center, y - center);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var rect = new Rect(0, 0, size, size);
            return border == default
                ? Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f)
                : Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}

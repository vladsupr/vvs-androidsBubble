using System;
using System.Collections.Generic;
using Game.Runtime.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.Evil
{
    /// <summary>How one evil type looks: colours, its face sprite and presentation flags.</summary>
    public sealed class EvilStyle
    {
        /// <summary>Colour of the lit 3D body (dark red, purple or black).</summary>
        public Color Body;
        public float Smoothness = 0.75f;
        /// <summary>Glow behind the bubble; also used for its shards and spawn flash.</summary>
        public Color Aura;
        public Color Outline = new Color(0.04f, 0f, 0.04f, 1f);
        /// <summary>Colour of its "+N" popup.</summary>
        public Color Popup = new Color(1f, 0.78f, 0.25f);

        /// <summary>Face (and horns, tail, heads...) drawn in front of the body, <see cref="EvilArt.FaceExtent"/> radii wide.</summary>
        public Sprite Face;
        /// <summary>Optional movable pupil that follows the last tap (Watcher Eye).</summary>
        public Sprite Pupil;

        /// <summary>No 3D body: the face sprite is the whole translucent bubble (Wraith).</summary>
        public bool SpriteBody;
        /// <summary>Shows the whole seconds left and glows brighter as they run out (Hellbomb).</summary>
        public bool Countdown;
        /// <summary>Flickering fire aura and fiery popups (Lucifer). Its hellfire sky comes from the boss's <c>WeatherKey</c>.</summary>
        public bool Infernal;
    }

    /// <summary>
    /// Placeholder art for evil bubbles, drawn in code and looked up by the definition's <c>VisualKey</c>.
    /// To use real art, return a style with your own sprites for that key; nothing else changes.
    /// Unknown keys get a generic little devil, so a new type is visible before it has art.
    /// </summary>
    public sealed class EvilArt : IDisposable
    {
        /// <summary>The face sprite spans this many body radii from the centre to each edge (room for horns and tails).</summary>
        public const float FaceExtent = 1.7f;

        const int FaceSize = 256;

        static readonly Color Black = new Color(0.03f, 0.01f, 0.03f);
        static readonly Color White = new Color(0.97f, 0.95f, 0.9f);
        static readonly Color Yellow = new Color(1f, 0.86f, 0.15f);
        static readonly Color Ember = new Color(1f, 0.5f, 0.08f);
        static readonly Color SerpentGreen = new Color(0.22f, 0.5f, 0.2f);

        readonly Dictionary<string, EvilStyle> _styles = new Dictionary<string, EvilStyle>();
        readonly List<Texture2D> _textures = new List<Texture2D>();

        public EvilArt()
        {
            // Re-wrapped so that, like every sprite here, one unit spans the whole texture.
            var glow = ProceduralSprites.CreateGlow(64);
            Glow = Track(Sprite.Create(glow.texture, glow.rect, new Vector2(0.5f, 0.5f), glow.rect.width));
            Object.Destroy(glow);
            Outline = Create("Evil Outline", 128, 1f, p => p.Ring(0f, 0f, 0.93f, 0.14f, Color.white));
            Crack = Create("Evil Crack", FaceSize, FaceExtent, DrawCracks);
        }

        /// <summary>Soft white radial glow for auras.</summary>
        public Sprite Glow { get; }
        /// <summary>White ring whose outer edge is the sprite's edge; inner edge at 86%.</summary>
        public Sprite Outline { get; }
        /// <summary>Light jagged cracks over the body, same extent as the faces.</summary>
        public Sprite Crack { get; }

        public EvilStyle Get(string visualKey)
        {
            visualKey ??= string.Empty;
            if (!_styles.TryGetValue(visualKey, out var style))
            {
                style = CreateStyle(visualKey);
                _styles.Add(visualKey, style);
            }
            return style;
        }

        public void Dispose()
        {
            foreach (var texture in _textures) Object.Destroy(texture);
            _textures.Clear();
        }

        EvilStyle CreateStyle(string key)
        {
            switch (key)
            {
                case "evil.imp":
                    return new EvilStyle
                    {
                        Body = new Color(0.45f, 0.04f, 0.05f), Aura = new Color(1f, 0.2f, 0.1f),
                        Face = Create("Imp", FaceSize, FaceExtent, DrawImp),
                    };
                case "evil.wraith":
                    return new EvilStyle
                    {
                        Body = new Color(0.8f, 0.85f, 0.95f), Aura = new Color(0.6f, 0.75f, 1f),
                        Outline = new Color(0.15f, 0.2f, 0.32f, 0.85f), Popup = new Color(0.75f, 0.9f, 1f),
                        SpriteBody = true, Face = Create("Wraith", FaceSize, FaceExtent, DrawWraith),
                    };
                case "evil.hydra":
                    return new EvilStyle
                    {
                        Body = new Color(0.22f, 0.05f, 0.32f), Aura = new Color(0.55f, 0.2f, 0.9f),
                        Face = Create("Hydra", FaceSize, FaceExtent, DrawHydra),
                    };
                case "evil.miniHydra":
                    return new EvilStyle
                    {
                        Body = new Color(0.26f, 0.07f, 0.36f), Aura = new Color(0.55f, 0.2f, 0.9f),
                        Face = Create("Mini-Hydra", FaceSize / 2, FaceExtent, DrawMiniHydra),
                    };
                case "evil.hellbomb":
                    return new EvilStyle
                    {
                        Body = new Color(0.07f, 0.06f, 0.07f), Smoothness = 0.85f, Aura = Ember,
                        Countdown = true, Face = Create("Hellbomb", FaceSize, FaceExtent, DrawHellbomb),
                    };
                case "evil.watcherEye":
                    return new EvilStyle
                    {
                        Body = new Color(0.3f, 0.03f, 0.14f), Aura = new Color(0.9f, 0.1f, 0.35f),
                        Popup = new Color(1f, 0.85f, 0.3f),
                        Face = Create("Watcher Eye", FaceSize, FaceExtent, DrawWatcherEye),
                        Pupil = Create("Watcher Pupil", 128, FaceExtent * 0.5f, DrawWatcherPupil),
                    };
                case "evil.lucifer":
                    return new EvilStyle
                    {
                        Body = new Color(0.55f, 0.02f, 0.02f), Smoothness = 0.8f, Aura = new Color(1f, 0.4f, 0.05f),
                        Popup = new Color(1f, 0.6f, 0.1f), Infernal = true,
                        Face = Create("Lucifer", FaceSize, FaceExtent, DrawLucifer),
                    };
                default:
                    return new EvilStyle
                    {
                        Body = new Color(0.3f, 0.02f, 0.08f), Aura = new Color(0.9f, 0.15f, 0.25f),
                        Face = Create("Devil " + key, FaceSize, FaceExtent, DrawImp),
                    };
            }
        }

        // ---- Faces (coordinates in body radii: the body circle has radius 1, y points up) ----------

        static void DrawImp(Painter p)
        {
            Color horn = new Color(0.28f, 0.03f, 0.03f);

            // Pitchfork tail curling out at the lower right.
            p.Line(0.6f, -0.75f, 1.0f, -1.05f, 0.1f, horn);
            p.Line(1.0f, -1.05f, 1.3f, -0.9f, 0.1f, horn);
            p.Triangle(1.18f, -0.78f, 1.48f, -1.05f, 1.46f, -0.68f, horn);

            // Horns.
            p.Triangle(-0.62f, 0.62f, -0.2f, 0.9f, -0.78f, 1.5f, horn);
            p.Triangle(0.62f, 0.62f, 0.2f, 0.9f, 0.78f, 1.5f, horn);

            // Slanted yellow eyes with slit pupils and angry brows.
            p.Ellipse(-0.36f, 0.2f, 0.22f, 0.14f, -20f, Yellow);
            p.Ellipse(0.36f, 0.2f, 0.22f, 0.14f, 20f, Yellow);
            p.Ellipse(-0.33f, 0.19f, 0.05f, 0.12f, 0f, Black);
            p.Ellipse(0.33f, 0.19f, 0.05f, 0.12f, 0f, Black);
            p.Line(-0.62f, 0.48f, -0.16f, 0.33f, 0.09f, Black);
            p.Line(0.62f, 0.48f, 0.16f, 0.33f, 0.09f, Black);

            // Wide grin with two fangs.
            p.Arc(0f, 0.05f, 0.55f, 0.1f, 205f, 335f, Black);
            p.Triangle(-0.3f, -0.42f, -0.16f, -0.47f, -0.25f, -0.62f, White);
            p.Triangle(0.3f, -0.42f, 0.16f, -0.47f, 0.25f, -0.62f, White);
        }

        static void DrawWraith(Painter p)
        {
            Color mist = new Color(0.86f, 0.9f, 1f, 0.92f);

            // Wispy trail: three tapering tongues of mist hanging below the head.
            p.Triangle(-0.95f, -0.2f, -0.35f, -0.3f, -0.8f, -1.55f, mist);
            p.Triangle(-0.45f, -0.4f, 0.35f, -0.4f, -0.05f, -1.65f, mist);
            p.Triangle(0.35f, -0.3f, 0.95f, -0.2f, 0.75f, -1.45f, mist);

            // The translucent head itself, a little brighter in the middle.
            p.Disc(0f, 0f, 1f, mist);
            p.Disc(0.12f, 0.15f, 0.7f, new Color(1f, 1f, 1f, 0.35f));

            // Hollow eyes and a moaning mouth.
            p.Ellipse(-0.36f, 0.15f, 0.18f, 0.29f, 8f, Black);
            p.Ellipse(0.36f, 0.15f, 0.18f, 0.29f, -8f, Black);
            p.Ellipse(0f, -0.4f, 0.15f, 0.22f, 0f, Black);
        }

        static void DrawHydra(Painter p)
        {
            // Three serpent necks rising out of the body, each ending in a head.
            DrawSerpentNeck(p, -0.45f, 0.55f, -0.85f, 1.15f);
            DrawSerpentNeck(p, 0f, 0.65f, 0f, 1.3f);
            DrawSerpentNeck(p, 0.45f, 0.55f, 0.85f, 1.15f);
            DrawSerpentHead(p, -0.85f, 1.15f, 0.3f);
            DrawSerpentHead(p, 0f, 1.3f, 0.3f);
            DrawSerpentHead(p, 0.85f, 1.15f, 0.3f);

            // Scales on the body.
            Color scale = new Color(0.45f, 0.2f, 0.55f, 0.8f);
            for (int row = 0; row < 3; row++)
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.32f + (row % 2) * 0.16f, y = -0.05f - row * 0.28f;
                if (x * x + y * y < 0.75f) p.Arc(x, y + 0.12f, 0.15f, 0.05f, 200f, 340f, scale);
            }
        }

        static void DrawSerpentNeck(Painter p, float x0, float y0, float x1, float y1) =>
            p.Line(x0, y0, x1, y1, 0.24f, new Color(0.17f, 0.4f, 0.16f));

        static void DrawSerpentHead(Painter p, float x, float y, float size)
        {
            float s = size / 0.3f;
            p.Line(x, y - 0.22f * s, x - 0.06f * s, y - 0.4f * s, 0.035f * s, new Color(0.9f, 0.1f, 0.15f)); // forked tongue
            p.Line(x, y - 0.22f * s, x + 0.06f * s, y - 0.4f * s, 0.035f * s, new Color(0.9f, 0.1f, 0.15f));
            p.Ellipse(x, y, 0.3f * s, 0.24f * s, 0f, SerpentGreen);
            p.Ellipse(x - 0.12f * s, y + 0.06f * s, 0.08f * s, 0.06f * s, -15f, Yellow);
            p.Ellipse(x + 0.12f * s, y + 0.06f * s, 0.08f * s, 0.06f * s, 15f, Yellow);
            p.Ellipse(x - 0.12f * s, y + 0.06f * s, 0.02f * s, 0.055f * s, 0f, Black);
            p.Ellipse(x + 0.12f * s, y + 0.06f * s, 0.02f * s, 0.055f * s, 0f, Black);
        }

        static void DrawMiniHydra(Painter p)
        {
            // A single little serpent: spiky crest, slit eyes and a forked tongue on the body itself.
            Color crest = new Color(0.17f, 0.4f, 0.16f);
            p.Triangle(-0.55f, 0.7f, -0.2f, 0.92f, -0.55f, 1.3f, crest);
            p.Triangle(-0.18f, 0.95f, 0.18f, 0.95f, 0f, 1.45f, crest);
            p.Triangle(0.55f, 0.7f, 0.2f, 0.92f, 0.55f, 1.3f, crest);
            p.Ellipse(-0.35f, 0.2f, 0.24f, 0.17f, -15f, Yellow);
            p.Ellipse(0.35f, 0.2f, 0.24f, 0.17f, 15f, Yellow);
            p.Ellipse(-0.35f, 0.2f, 0.06f, 0.16f, 0f, Black);
            p.Ellipse(0.35f, 0.2f, 0.06f, 0.16f, 0f, Black);
            Color tongue = new Color(0.95f, 0.15f, 0.2f);
            p.Line(0f, -0.3f, 0f, -0.7f, 0.08f, tongue);
            p.Line(0f, -0.7f, -0.14f, -0.95f, 0.07f, tongue);
            p.Line(0f, -0.7f, 0.14f, -0.95f, 0.07f, tongue);
        }

        static void DrawHellbomb(Painter p)
        {
            // Fuse with a spark on top.
            p.Line(0.3f, 0.85f, 0.42f, 1.15f, 0.12f, new Color(0.35f, 0.25f, 0.15f));
            p.Line(0.42f, 1.15f, 0.65f, 1.3f, 0.1f, new Color(0.35f, 0.25f, 0.15f));
            p.Disc(0.68f, 1.33f, 0.2f, new Color(1f, 0.6f, 0.1f, 0.5f));
            p.Disc(0.68f, 1.33f, 0.1f, Yellow);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                p.Line(0.68f, 1.33f, 0.68f + Mathf.Cos(a) * 0.28f, 1.33f + Mathf.Sin(a) * 0.28f, 0.035f, Yellow);
            }

            // Glowing cracks around the edge (the countdown digit sits in the middle).
            Color glow = new Color(1f, 0.45f, 0.05f, 0.45f);
            DrawJagged(p, new[] { -0.95f, 0.2f, -0.65f, 0.3f, -0.55f, 0.05f, -0.35f, 0.12f }, 0.16f, glow);
            DrawJagged(p, new[] { -0.95f, 0.2f, -0.65f, 0.3f, -0.55f, 0.05f, -0.35f, 0.12f }, 0.055f, Ember);
            DrawJagged(p, new[] { 0.9f, -0.35f, 0.62f, -0.25f, 0.55f, -0.5f, 0.3f, -0.45f }, 0.16f, glow);
            DrawJagged(p, new[] { 0.9f, -0.35f, 0.62f, -0.25f, 0.55f, -0.5f, 0.3f, -0.45f }, 0.055f, Ember);
            DrawJagged(p, new[] { -0.2f, -0.98f, -0.1f, -0.72f, -0.28f, -0.6f }, 0.14f, glow);
            DrawJagged(p, new[] { -0.2f, -0.98f, -0.1f, -0.72f, -0.28f, -0.6f }, 0.05f, Ember);
        }

        static void DrawWatcherEye(Painter p)
        {
            // A big bloodshot eyeball filling most of the body; the iris is a separate sprite that moves.
            p.Disc(0f, 0f, 0.84f, new Color(0.35f, 0.05f, 0.1f));
            p.Disc(0f, 0f, 0.8f, new Color(0.96f, 0.93f, 0.9f));
            Color vein = new Color(0.8f, 0.08f, 0.1f, 0.85f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f + 0.3f;
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                float x0 = cos * 0.8f, y0 = sin * 0.8f, x1 = cos * 0.55f, y1 = sin * 0.55f;
                p.Line(x0, y0, x1 + sin * 0.05f, y1 - cos * 0.05f, 0.03f, vein);
                p.Line(x1 + sin * 0.05f, y1 - cos * 0.05f, cos * 0.42f, sin * 0.42f, 0.02f, vein);
                p.Line(cos * 0.62f, sin * 0.62f, cos * 0.5f - sin * 0.1f, sin * 0.5f + cos * 0.1f, 0.018f, vein);
            }
            // Heavy upper lid.
            p.Arc(0f, -0.35f, 1.15f, 0.12f, 50f, 130f, Black);
        }

        static void DrawWatcherPupil(Painter p)
        {
            p.Disc(0f, 0f, 0.36f, new Color(0.75f, 0.12f, 0.05f));
            p.Disc(0f, 0f, 0.27f, new Color(0.95f, 0.45f, 0.08f));
            p.Disc(0f, 0f, 0.16f, Black);
            p.Disc(0.09f, 0.1f, 0.05f, White);
        }

        static void DrawLucifer(Painter p)
        {
            Color horn = new Color(0.13f, 0.07f, 0.07f);

            // Tail with an arrow tip.
            p.Line(0.65f, -0.7f, 1.05f, -1.1f, 0.11f, new Color(0.45f, 0.02f, 0.02f));
            p.Line(1.05f, -1.1f, 1.38f, -0.95f, 0.1f, new Color(0.45f, 0.02f, 0.02f));
            p.Triangle(1.25f, -0.8f, 1.6f, -1.1f, 1.58f, -0.68f, new Color(0.45f, 0.02f, 0.02f));

            // Curled ram horns: discs along a tapering curve.
            DrawCurledHorn(p, -1f, horn);
            DrawCurledHorn(p, 1f, horn);

            // Glowing yellow eyes under heavy brows.
            p.Disc(-0.34f, 0.2f, 0.3f, new Color(1f, 0.7f, 0.1f, 0.35f));
            p.Disc(0.34f, 0.2f, 0.3f, new Color(1f, 0.7f, 0.1f, 0.35f));
            p.Ellipse(-0.34f, 0.2f, 0.2f, 0.12f, -18f, Yellow);
            p.Ellipse(0.34f, 0.2f, 0.2f, 0.12f, 18f, Yellow);
            p.Ellipse(-0.34f, 0.2f, 0.09f, 0.06f, -18f, new Color(1f, 1f, 0.75f));
            p.Ellipse(0.34f, 0.2f, 0.09f, 0.06f, 18f, new Color(1f, 1f, 0.75f));
            p.Line(-0.65f, 0.5f, -0.08f, 0.3f, 0.12f, Black);
            p.Line(0.65f, 0.5f, 0.08f, 0.3f, 0.12f, Black);

            // Sly grin and a pointed goatee.
            p.Arc(0f, 0.02f, 0.5f, 0.09f, 215f, 325f, Black);
            p.Triangle(-0.2f, -0.43f, -0.1f, -0.46f, -0.15f, -0.57f, White);
            p.Triangle(0.2f, -0.43f, 0.1f, -0.46f, 0.15f, -0.57f, White);
            p.Triangle(-0.2f, -0.68f, 0.2f, -0.68f, 0f, -1.25f, Black);
        }

        static void DrawCurledHorn(Painter p, float side, Color color)
        {
            // From the top of the head up and outwards, then curling back down and in.
            const int steps = 40;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = Mathf.Lerp(-0.2f, 3.6f, t);                 // sweep
                float radius = Mathf.Lerp(0.5f, 0.18f, t);                 // spiral inwards
                float cx = side * 1.02f, cy = 0.95f;
                float x = cx - side * Mathf.Cos(angle) * radius;
                float y = cy + Mathf.Sin(angle) * radius;
                p.Disc(x, y, Mathf.Lerp(0.2f, 0.05f, t), color);
            }
        }

        static void DrawCracks(Painter p)
        {
            Color crack = new Color(0.92f, 0.82f, 1f, 0.95f);
            DrawJagged(p, new[] { 0.05f, 0.95f, -0.1f, 0.55f, 0.12f, 0.3f, -0.05f, 0f, 0.15f, -0.3f }, 0.06f, crack);
            DrawJagged(p, new[] { -0.1f, 0.55f, -0.45f, 0.45f, -0.6f, 0.62f }, 0.045f, crack);
            DrawJagged(p, new[] { 0.12f, 0.3f, 0.45f, 0.2f, 0.62f, 0.35f, 0.85f, 0.25f }, 0.045f, crack);
            DrawJagged(p, new[] { -0.05f, 0f, -0.4f, -0.2f, -0.5f, -0.5f, -0.75f, -0.55f }, 0.045f, crack);
        }

        /// <summary>A polyline through x0,y0,x1,y1,...</summary>
        static void DrawJagged(Painter p, float[] points, float thickness, Color color)
        {
            for (int i = 0; i + 3 < points.Length; i += 2)
                p.Line(points[i], points[i + 1], points[i + 2], points[i + 3], thickness, color);
        }

        // ---- Rasteriser ---------------------------------------------------------------------------

        Sprite Track(Sprite sprite)
        {
            _textures.Add(sprite.texture);
            return sprite;
        }

        Sprite Create(string name, int size, float extent, Action<Painter> draw)
        {
            var painter = new Painter(size, extent);
            draw(painter);
            return Track(painter.ToSprite(name));
        }

        /// <summary>
        /// Tiny anti-aliased vector painter. Shapes are given in units where the texture spans [-extent, extent];
        /// each shape is a signed-distance function, composited "over" the pixels drawn before it.
        /// </summary>
        sealed class Painter
        {
            readonly int _size;
            readonly float _extent;
            readonly float _pixelsPerUnit;
            readonly Color[] _pixels;

            public Painter(int size, float extent)
            {
                _size = size;
                _extent = extent;
                _pixelsPerUnit = size / (2f * extent);
                _pixels = new Color[size * size];
            }

            public void Disc(float cx, float cy, float r, Color color) =>
                Shape(cx - r, cy - r, cx + r, cy + r, color, (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r);

            public void Ellipse(float cx, float cy, float rx, float ry, float degrees, Color color)
            {
                float a = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                float reach = Mathf.Max(rx, ry);
                float minR = Mathf.Min(rx, ry);
                Shape(cx - reach, cy - reach, cx + reach, cy + reach, color, (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    float u = (dx * cos + dy * sin) / rx, v = (-dx * sin + dy * cos) / ry;
                    return (Mathf.Sqrt(u * u + v * v) - 1f) * minR;
                });
            }

            public void Line(float x0, float y0, float x1, float y1, float thickness, Color color)
            {
                float h = thickness * 0.5f;
                float bx = x1 - x0, by = y1 - y0, lengthSq = Mathf.Max(1e-8f, bx * bx + by * by);
                Shape(Mathf.Min(x0, x1) - h, Mathf.Min(y0, y1) - h, Mathf.Max(x0, x1) + h, Mathf.Max(y0, y1) + h, color, (x, y) =>
                {
                    float px = x - x0, py = y - y0;
                    float t = Mathf.Clamp01((px * bx + py * by) / lengthSq);
                    float dx = px - bx * t, dy = py - by * t;
                    return Mathf.Sqrt(dx * dx + dy * dy) - h;
                });
            }

            public void Triangle(float ax, float ay, float bx, float by, float cx, float cy, Color color)
            {
                // Make the winding counter-clockwise so "inside" is to the left of every edge.
                if ((bx - ax) * (cy - ay) - (by - ay) * (cx - ax) < 0f)
                {
                    (bx, cx) = (cx, bx);
                    (by, cy) = (cy, by);
                }

                Shape(Mathf.Min(ax, Mathf.Min(bx, cx)), Mathf.Min(ay, Mathf.Min(by, cy)),
                    Mathf.Max(ax, Mathf.Max(bx, cx)), Mathf.Max(ay, Mathf.Max(by, cy)), color, (x, y) =>
                        Mathf.Max(EdgeDistance(x, y, ax, ay, bx, by),
                            Mathf.Max(EdgeDistance(x, y, bx, by, cx, cy), EdgeDistance(x, y, cx, cy, ax, ay))));
            }

            /// <summary>Part of a ring, counter-clockwise from <paramref name="fromDegrees"/> to <paramref name="toDegrees"/>.</summary>
            public void Arc(float cx, float cy, float r, float thickness, float fromDegrees, float toDegrees, Color color)
            {
                float from = fromDegrees * Mathf.Deg2Rad, to = toDegrees * Mathf.Deg2Rad;
                float h = thickness * 0.5f, reach = r + h;
                Shape(cx - reach, cy - reach, cx + reach, cy + reach, color, (x, y) =>
                {
                    float angle = Mathf.Atan2(y - cy, x - cx);
                    if (angle < from) angle += 2f * Mathf.PI;
                    if (angle > to)
                    {
                        // Beyond the ends: distance to the nearer end cap.
                        float e1x = cx + Mathf.Cos(from) * r, e1y = cy + Mathf.Sin(from) * r;
                        float e2x = cx + Mathf.Cos(to) * r, e2y = cy + Mathf.Sin(to) * r;
                        float d1 = Mathf.Sqrt((x - e1x) * (x - e1x) + (y - e1y) * (y - e1y));
                        float d2 = Mathf.Sqrt((x - e2x) * (x - e2x) + (y - e2y) * (y - e2y));
                        return Mathf.Min(d1, d2) - h;
                    }
                    return Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - h;
                });
            }

            public void Ring(float cx, float cy, float r, float thickness, Color color) =>
                Arc(cx, cy, r, thickness, -180f, 180f, color);

            /// <summary>Signed distance to the line through a→b; negative on its left (inside a CCW triangle).</summary>
            static float EdgeDistance(float x, float y, float ax, float ay, float bx, float by)
            {
                float ex = bx - ax, ey = by - ay;
                float length = Mathf.Max(1e-6f, Mathf.Sqrt(ex * ex + ey * ey));
                return -((x - ax) * ey * -1f + (y - ay) * ex) / length;
            }

            void Shape(float minX, float minY, float maxX, float maxY, Color color, Func<float, float, float> distance)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(ToPixel(minX)) - 2), x1 = Mathf.Min(_size - 1, Mathf.CeilToInt(ToPixel(maxX)) + 2);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(ToPixel(minY)) - 2), y1 = Mathf.Min(_size - 1, Mathf.CeilToInt(ToPixel(maxY)) + 2);

                for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float x = (px + 0.5f) / _pixelsPerUnit - _extent;
                    float y = (py + 0.5f) / _pixelsPerUnit - _extent;
                    float coverage = Mathf.Clamp01(0.5f - distance(x, y) * _pixelsPerUnit);
                    if (coverage <= 0f) continue;

                    int index = py * _size + px;
                    Color dst = _pixels[index];
                    float a = color.a * coverage;
                    float outA = a + dst.a * (1f - a);
                    if (outA <= 0f) continue;
                    Color rgb = (color * a + dst * (dst.a * (1f - a))) / outA;
                    rgb.a = outA;
                    _pixels[index] = rgb;
                }
            }

            float ToPixel(float units) => (units + _extent) * _pixelsPerUnit;

            public Sprite ToSprite(string name)
            {
                var texture = new Texture2D(_size, _size, TextureFormat.RGBA32, false)
                {
                    name = name,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                texture.SetPixels(_pixels);
                texture.Apply(false, true);
                // One sprite unit = the whole texture, so a localScale of N makes it N units wide.
                return Sprite.Create(texture, new Rect(0f, 0f, _size, _size), new Vector2(0.5f, 0.5f), _size);
            }
        }
    }
}

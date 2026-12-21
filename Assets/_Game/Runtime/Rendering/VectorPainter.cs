using System;
using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Tiny anti-aliased vector painter. Shapes are given in units where the texture spans [-extent, extent];
    /// each shape is a signed-distance function, composited "over" the pixels drawn before it. Shared by the evil faces
    /// and the regular bubbles' expressions.
    /// </summary>
    internal sealed class VectorPainter
    {
        readonly int _size;
        readonly float _extent;
        readonly float _pixelsPerUnit;
        readonly Color[] _pixels;

        public VectorPainter(int size, float extent)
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

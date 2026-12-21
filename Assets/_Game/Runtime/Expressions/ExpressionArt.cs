using System;
using System.Collections.Generic;
using Game.Runtime.Rendering;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Runtime.Expressions
{
    /// <summary>Mouth sprites for the regular bubbles' expressions, drawn once in code (one sprite unit = the whole texture).</summary>
    public sealed class ExpressionArt : IDisposable
    {
        const int Size = 128;
        const float Extent = 1f;

        static readonly Color Lip = new Color(0.16f, 0.04f, 0.07f);
        static readonly Color Inside = new Color(0.36f, 0.05f, 0.1f);
        static readonly Color Throat = new Color(0.2f, 0.02f, 0.05f);
        static readonly Color Teeth = new Color(0.98f, 0.97f, 0.92f);
        static readonly Color TongueColor = new Color(1f, 0.45f, 0.55f);
        static readonly Color TongueLine = new Color(0.85f, 0.3f, 0.4f);

        readonly List<Texture2D> _textures = new List<Texture2D>();

        public ExpressionArt()
        {
            Smile = Create("Mouth Smile", p => p.Arc(0f, 0.75f, 0.95f, 0.26f, 215f, 325f, Lip));
            Grin = Create("Mouth Grin", DrawGrin);
            Open = Create("Mouth Open", DrawOpen);
            Tongue = Create("Mouth Tongue", DrawTongue);
        }

        /// <summary>A happy curve.</summary>
        public Sprite Smile { get; }
        /// <summary>A wide mouth baring two rows of teeth.</summary>
        public Sprite Grin { get; }
        /// <summary>A round open mouth with a tongue at the bottom (yawn, surprise); scale it to open wider.</summary>
        public Sprite Open { get; }
        /// <summary>A smile with the tongue sticking out.</summary>
        public Sprite Tongue { get; }

        public void Dispose()
        {
            foreach (var texture in _textures)
                if (texture != null) Object.Destroy(texture);
            _textures.Clear();
        }

        static void DrawGrin(VectorPainter p)
        {
            p.Ellipse(0f, 0f, 0.95f, 0.6f, 0f, Lip);
            p.Ellipse(0f, 0f, 0.82f, 0.47f, 0f, Inside);
            p.Ellipse(0f, 0.17f, 0.74f, 0.2f, 0f, Teeth);   // upper teeth
            p.Ellipse(0f, -0.19f, 0.6f, 0.16f, 0f, Teeth);  // lower teeth
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 0.25f;
                p.Line(x, 0.02f, x, 0.34f, 0.035f, Inside);
                if (i > -2 && i < 2) p.Line(x, -0.04f, x, -0.32f, 0.035f, Inside);
            }
        }

        static void DrawOpen(VectorPainter p)
        {
            p.Ellipse(0f, 0f, 0.9f, 0.9f, 0f, Lip);
            p.Ellipse(0f, 0f, 0.74f, 0.74f, 0f, Inside);
            p.Ellipse(0f, 0.2f, 0.4f, 0.32f, 0f, Throat);
            p.Ellipse(0f, -0.48f, 0.5f, 0.26f, 0f, TongueColor);
        }

        static void DrawTongue(VectorPainter p)
        {
            p.Ellipse(0f, -0.42f, 0.36f, 0.5f, 0f, TongueColor);
            p.Line(0f, -0.15f, 0f, -0.62f, 0.05f, TongueLine);
            p.Arc(0f, 0.85f, 0.95f, 0.26f, 220f, 320f, Lip);
        }

        Sprite Create(string name, Action<VectorPainter> draw)
        {
            var painter = new VectorPainter(Size, Extent);
            draw(painter);
            var sprite = painter.ToSprite(name);
            _textures.Add(sprite.texture);
            return sprite;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.Accolades
{
    /// <summary>
    /// Per-letter text colouring and motion for uGUI Text: vertical gradient, cycling rainbow, travelling wave.
    /// Edits the generated mesh in place (4 vertices per glyph), so it allocates nothing per frame.
    /// Must sit before Outline/Shadow on the GameObject so they copy the already-coloured glyphs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TextFx : BaseMeshEffect
    {
        public Color Top = Color.white;
        public Color Bottom = Color.white;
        public bool Rainbow;
        public bool Wave;
        public float WaveAmplitude = 16f;

        /// <summary>Animation clock in seconds; set every frame while animating, then call <see cref="Graphic.SetVerticesDirty"/>.</summary>
        public float Time;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            int count = vh.currentVertCount;
            if (count == 0) return;

            var vertex = new UIVertex();
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                if (vertex.position.y < minY) minY = vertex.position.y;
                if (vertex.position.y > maxY) maxY = vertex.position.y;
            }
            float height = Mathf.Max(1f, maxY - minY);

            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                int glyph = i / 4;
                float y01 = (vertex.position.y - minY) / height;

                Color color = Rainbow
                    ? Color.HSVToRGB(Mathf.Repeat(Time * 0.5f + glyph * 0.07f, 1f), 0.7f, Mathf.Lerp(0.85f, 1f, y01))
                    : Color.Lerp(Bottom, Top, y01);

                if (Wave) vertex.position.y += Mathf.Sin(Time * 9f - glyph * 0.6f) * WaveAmplitude;

                vertex.color = color * (Color)vertex.color;
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}

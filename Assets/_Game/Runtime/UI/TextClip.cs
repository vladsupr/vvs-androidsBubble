using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.UI
{
    /// <summary>
    /// Clips uGUI text to one side of a vertical line (local x = <see cref="Cut"/>), so two copies of the same text
    /// can act as its left and right halves (the breaking level number). Works on the 4-vertex glyph quads uGUI
    /// generates, re-mapping UVs along each quad's horizontal edges, so it handles rotated atlas glyphs too.
    /// Must sit before Outline/Shadow on the GameObject so they copy the already-clipped glyphs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TextClip : BaseMeshEffect
    {
        /// <summary>Keep the part left of the cut (true) or right of it (false).</summary>
        public bool KeepLeft = true;

        /// <summary>Local x of the cut line.</summary>
        public float Cut;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            int count = vh.currentVertCount - vh.currentVertCount % 4;

            // Text quads are ordered top-left, top-right, bottom-right, bottom-left: 0-1 and 3-2 are horizontal edges.
            var a = new UIVertex();
            var b = new UIVertex();
            for (int q = 0; q < count; q += 4)
            {
                ClipEdge(vh, q, q + 1, ref a, ref b);
                ClipEdge(vh, q + 3, q + 2, ref a, ref b);
            }
        }

        void ClipEdge(VertexHelper vh, int left, int right, ref UIVertex a, ref UIVertex b)
        {
            vh.PopulateUIVertex(ref a, left);
            vh.PopulateUIVertex(ref b, right);
            float x0 = a.position.x, x1 = b.position.x;
            float width = x1 - x0;

            float lo = KeepLeft ? x0 : Mathf.Max(x0, Cut);
            float hi = KeepLeft ? Mathf.Min(x1, Cut) : x1;
            if (hi < lo) hi = lo = Cut; // fully clipped: collapse to a zero-width sliver

            float t0 = Mathf.Abs(width) < 1e-5f ? 0f : (lo - x0) / width;
            float t1 = Mathf.Abs(width) < 1e-5f ? 1f : (hi - x0) / width;
            Vector4 uv0 = a.uv0, uv1 = b.uv0;

            a.position.x = lo;
            b.position.x = hi;
            a.uv0 = Vector4.LerpUnclamped(uv0, uv1, t0);
            b.uv0 = Vector4.LerpUnclamped(uv0, uv1, t1);
            vh.SetUIVertex(a, left);
            vh.SetUIVertex(b, right);
        }
    }
}

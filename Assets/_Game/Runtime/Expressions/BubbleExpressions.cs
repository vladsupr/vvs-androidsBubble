using System.Collections.Generic;
using Game.Core.Expressions;
using UnityEngine;

namespace Game.Runtime.Expressions
{
    /// <summary>
    /// The looks of the regular bubbles' expressions, by key. To add one: an entry in
    /// <see cref="ExpressionSettings.Entries"/> plus an <see cref="IBubbleExpression"/> registered here. A key without a
    /// look shows nothing.
    /// </summary>
    public sealed class BubbleExpressions
    {
        readonly Dictionary<string, IBubbleExpression> _byKey = new Dictionary<string, IBubbleExpression>();

        public void Register(IBubbleExpression expression) => _byKey[expression.Key] = expression;

        public bool TryGet(string key, out IBubbleExpression expression)
        {
            if (key == null)
            {
                expression = null;
                return false;
            }
            return _byKey.TryGetValue(key, out expression);
        }

        public static BubbleExpressions CreateDefault(ExpressionArt art)
        {
            var looks = new BubbleExpressions();
            looks.Register(new Blink());
            looks.Register(new Wink(art));
            looks.Register(new Smile(art));
            looks.Register(new Grin(art));
            looks.Register(new Yawn(art));
            looks.Register(new Surprised(art));
            looks.Register(new Tongue(art));
            looks.Register(new LookAround());
            return looks;
        }

        /// <summary>0 → 1 over the first <paramref name="rise"/> of the time, 1 → 0 over the last <paramref name="fall"/>.</summary>
        public static float Envelope(float t, float rise = 0.2f, float fall = 0.2f)
        {
            float up = rise > 0f ? Mathf.Clamp01(t / rise) : 1f;
            float down = fall > 0f ? Mathf.Clamp01((1f - t) / fall) : 1f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(up, down));
        }
    }

    /// <summary>Both eyes close and open again, quickly.</summary>
    public sealed class Blink : IBubbleExpression
    {
        public string Key => ExpressionKeys.Blink;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float shut = BubbleExpressions.Envelope(t, 0.35f, 0.4f);
            pose.EyeOpenLeft = pose.EyeOpenRight = 1f - shut;
        }
    }

    /// <summary>One eye closes with a small smile and a tilt.</summary>
    public sealed class Wink : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Wink(ExpressionArt art) => _mouth = art.Smile;
        public string Key => ExpressionKeys.Wink;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.25f, 0.3f);
            pose.EyeOpenRight = 1f - e;
            pose.EyeOpenLeft = 1f - 0.15f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.3f, 0.17f) * e;
            pose.Tilt = -7f * e;
        }
    }

    /// <summary>A happy smile with squinting eyes.</summary>
    public sealed class Smile : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Smile(ExpressionArt art) => _mouth = art.Smile;
        public string Key => ExpressionKeys.Smile;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t);
            pose.EyeOpenLeft = pose.EyeOpenRight = 1f - 0.35f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.4f, 0.22f) * e;
            pose.Stretch = 1f + 0.03f * e;
        }
    }

    /// <summary>Bared teeth with narrowed eyes and a little shake: cheeky.</summary>
    public sealed class Grin : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Grin(ExpressionArt art) => _mouth = art.Grin;
        public string Key => ExpressionKeys.Grin;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.15f, 0.25f);
            pose.EyeOpenLeft = pose.EyeOpenRight = 1f - 0.45f * e;
            pose.PupilScale = 1f - 0.2f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.42f, 0.24f) * e;
            pose.Tilt = 4f * e * Mathf.Sin(t * 30f + seed);
        }
    }

    /// <summary>Eyes close, the mouth opens wide and slowly closes, the body stretches.</summary>
    public sealed class Yawn : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Yawn(ExpressionArt art) => _mouth = art.Open;
        public string Key => ExpressionKeys.Yawn;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.15f, 0.25f);
            float open = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.1f)), 0.8f);
            pose.EyeOpenLeft = pose.EyeOpenRight = 1f - 0.92f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.2f + 0.06f * open, 0.08f + 0.26f * open) * e;
            pose.MouthDrop = 0.03f * open;
            pose.Stretch = 1f + 0.1f * open;
            pose.Tilt = 5f * open;
        }
    }

    /// <summary>Wide eyes, small pupils and a little round mouth, with a quick hop.</summary>
    public sealed class Surprised : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Surprised(ExpressionArt art) => _mouth = art.Open;
        public string Key => ExpressionKeys.Surprised;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.08f, 0.3f);
            pose.EyeWiden = 1f + 0.25f * e;
            pose.PupilScale = 1f - 0.35f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.14f, 0.16f) * e;
            pose.Stretch = 1f + 0.07f * e;
        }
    }

    /// <summary>Tongue out with one eye shut: teasing.</summary>
    public sealed class Tongue : IBubbleExpression
    {
        readonly Sprite _mouth;
        public Tongue(ExpressionArt art) => _mouth = art.Tongue;
        public string Key => ExpressionKeys.Tongue;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.2f, 0.25f);
            pose.EyeOpenLeft = 1f - 0.9f * e;
            pose.Mouth = _mouth;
            pose.MouthSize = new Vector2(0.34f, 0.3f) * e;
            pose.MouthDrop = 0.02f * e;
            pose.Tilt = 8f * e;
        }
    }

    /// <summary>The eyes roll from side to side, ignoring the finger for a moment.</summary>
    public sealed class LookAround : IBubbleExpression
    {
        public string Key => ExpressionKeys.LookAround;

        public void Pose(ref FacePose pose, float t, float seed)
        {
            float e = BubbleExpressions.Envelope(t, 0.15f, 0.2f);
            float phase = t * Mathf.PI * 2f * 1.25f;
            pose.PupilOffset = new Vector2(Mathf.Sin(phase) * 0.055f, 0.02f * Mathf.Sin(phase * 2f));
            pose.PupilOverride = e;
            pose.Tilt = 5f * e * Mathf.Sin(phase);
        }
    }
}

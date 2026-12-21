using UnityEngine;

namespace Game.Runtime.Expressions
{
    /// <summary>
    /// How a regular bubble's face looks this frame. Expressions change it from <see cref="Neutral"/> (today's googly
    /// face, no mouth); <see cref="Rendering.TargetViews"/> applies it. Sizes are in the bubble's local units (diameter 1).
    /// </summary>
    public struct FacePose
    {
        /// <summary>1 = eye open, 0 = shut.</summary>
        public float EyeOpenLeft;
        public float EyeOpenRight;

        /// <summary>Eye size multiplier (wide eyes when surprised).</summary>
        public float EyeWiden;

        /// <summary>Pupil size multiplier.</summary>
        public float PupilScale;

        /// <summary>Where the pupils look instead of at the finger, weighted by <see cref="PupilOverride"/> (0 to 1).</summary>
        public Vector2 PupilOffset;
        public float PupilOverride;

        /// <summary>Mouth sprite (null = no mouth), its width and height, and how far below its usual place.</summary>
        public Sprite Mouth;
        public Vector2 MouthSize;
        public float MouthDrop;

        /// <summary>Vertical body stretch (1 = none); the body gets a little thinner to keep its volume.</summary>
        public float Stretch;

        /// <summary>Extra sideways tilt, in degrees.</summary>
        public float Tilt;

        public static FacePose Neutral => new FacePose
        {
            EyeOpenLeft = 1f,
            EyeOpenRight = 1f,
            EyeWiden = 1f,
            PupilScale = 1f,
            Stretch = 1f,
        };
    }

    /// <summary>
    /// The look of one expression, found by its key (see <see cref="Game.Core.Expressions.ExpressionKeys"/>). Called every
    /// frame while it runs, with <paramref name="t"/> going from 0 to 1; it must not allocate.
    /// </summary>
    public interface IBubbleExpression
    {
        string Key { get; }

        void Pose(ref FacePose pose, float t, float seed);
    }
}

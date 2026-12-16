using UnityEngine;

namespace Game.Runtime.Accolades
{
    public enum TextAnimation
    {
        FadeUp,     // gentle rise and fade
        PunchIn,    // pops in with an overshoot
        SlideIn,    // whooshes in from the left, out to the right
        SpinIn,     // spins in while growing
        ZoomSlam,   // falls from huge and slams into place
        Wobble,     // pops in, then rocks side to side
        Shake,      // pops in, then trembles with energy
    }

    /// <summary>
    /// How one accolade tier looks: a recipe combining text animation, text colouring and background effects.
    /// Variety comes from combining these pieces; intensity grows with the tier.
    /// </summary>
    public sealed class AccoladeStyle
    {
        public float Duration = 1.2f;
        public TextAnimation Animation = TextAnimation.FadeUp;
        public int MaxFontSize = 120;

        public Color Top = Color.white;       // vertical gradient: top colour...
        public Color Bottom = Color.white;    // ...and bottom colour
        public bool Rainbow;                  // per-letter cycling hues instead of the gradient
        public bool LetterWave;               // letters bob in a travelling wave
        public Color Outline = new Color(0.1f, 0.2f, 0.45f, 0.9f);

        public int Rings;                     // shockwave rings, staggered
        public Color RingColor = Color.white;
        public bool Rays;                     // rotating light rays behind the text
        public Color RayColor = Color.white;
        public int Confetti;                  // confetti pieces bursting from the text
        public int Sparkles;                  // twinkling stars around the text
        public float SkyFlash;                // 0..1 strength of a brief full-screen flash behind the bubbles
        public Color SkyFlashColor = Color.white;
        public float Shake;                   // camera shake strength (only the top tiers)

        /// <summary>The 16 tier recipes, lowest first. Built on demand (no shared mutable state).</summary>
        public static AccoladeStyle[] CreateLadder()
        {
            Color gold = new Color(1f, 0.82f, 0.25f);
            Color deepGold = new Color(1f, 0.55f, 0.1f);

            return new[]
            {
                // 0 Good!
                new AccoladeStyle { Duration = 1.2f, Animation = TextAnimation.FadeUp, MaxFontSize = 110 },
                // 1 Great!
                new AccoladeStyle { Duration = 1.3f, Animation = TextAnimation.PunchIn, MaxFontSize = 120,
                    Top = new Color(1f, 0.95f, 0.5f), Bottom = new Color(1f, 0.8f, 0.2f), Sparkles = 6 },
                // 2 Excellent!
                new AccoladeStyle { Duration = 1.4f, Animation = TextAnimation.PunchIn, MaxFontSize = 125,
                    Top = Color.white, Bottom = new Color(0.4f, 0.9f, 1f), Rings = 1, RingColor = new Color(0.6f, 0.95f, 1f) },
                // 3 Awesome!
                new AccoladeStyle { Duration = 1.45f, Animation = TextAnimation.SlideIn, MaxFontSize = 130,
                    Top = new Color(1f, 0.85f, 0.4f), Bottom = new Color(1f, 0.45f, 0.15f), Sparkles = 10,
                    SkyFlash = 0.12f, SkyFlashColor = new Color(1f, 0.8f, 0.5f) },
                // 4 Super Combo!
                new AccoladeStyle { Duration = 1.5f, Animation = TextAnimation.SpinIn, MaxFontSize = 130,
                    Top = new Color(1f, 0.6f, 0.95f), Bottom = new Color(0.85f, 0.2f, 0.8f), Confetti = 25 },
                // 5 Fantastic!
                new AccoladeStyle { Duration = 1.6f, Animation = TextAnimation.Wobble, MaxFontSize = 135,
                    Top = new Color(0.85f, 1f, 0.4f), Bottom = new Color(0.25f, 0.85f, 0.3f),
                    Rays = true, RayColor = new Color(0.7f, 1f, 0.6f), Sparkles = 12 },
                // 6 Incredible!
                new AccoladeStyle { Duration = 1.65f, Animation = TextAnimation.ZoomSlam, MaxFontSize = 140,
                    Top = new Color(1f, 0.7f, 0.3f), Bottom = new Color(1f, 0.25f, 0.2f), Rings = 2, RingColor = new Color(1f, 0.6f, 0.4f),
                    SkyFlash = 0.2f },
                // 7 Unstoppable!
                new AccoladeStyle { Duration = 1.75f, Animation = TextAnimation.Shake, MaxFontSize = 140,
                    Top = new Color(1f, 0.55f, 0.2f), Bottom = new Color(0.9f, 0.1f, 0.15f), Rings = 2, RingColor = new Color(1f, 0.5f, 0.3f),
                    Confetti = 30, Rays = true, RayColor = new Color(1f, 0.6f, 0.3f) },
                // 8 Legendary!
                new AccoladeStyle { Duration = 1.85f, Animation = TextAnimation.PunchIn, MaxFontSize = 145,
                    Top = new Color(1f, 0.95f, 0.6f), Bottom = deepGold, Outline = new Color(0.35f, 0.15f, 0f, 0.95f),
                    Rays = true, RayColor = gold, Sparkles = 20 },
                // 9 GODLIKE!
                new AccoladeStyle { Duration = 1.95f, Animation = TextAnimation.ZoomSlam, MaxFontSize = 160,
                    Top = Color.white, Bottom = gold, Outline = new Color(0.35f, 0.15f, 0f, 0.95f),
                    Rays = true, RayColor = Color.white, Rings = 3, SkyFlash = 0.35f, Shake = 0.25f },
                // 10 Mind-Blowing!
                new AccoladeStyle { Duration = 2.0f, Animation = TextAnimation.PunchIn, MaxFontSize = 145,
                    Rainbow = true, LetterWave = true, Rings = 2, RingColor = new Color(0.9f, 0.6f, 1f), Confetti = 40, Shake = 0.2f },
                // 11 Mega Smash!
                new AccoladeStyle { Duration = 2.1f, Animation = TextAnimation.ZoomSlam, MaxFontSize = 150,
                    Top = new Color(1f, 0.9f, 0.3f), Bottom = new Color(1f, 0.2f, 0.1f), Outline = new Color(0.3f, 0f, 0f, 0.95f),
                    Rings = 3, RingColor = new Color(1f, 0.7f, 0.3f), Confetti = 50, SkyFlash = 0.3f,
                    SkyFlashColor = new Color(1f, 0.6f, 0.3f), Shake = 0.35f },
                // 12 Ultra Streak!
                new AccoladeStyle { Duration = 2.2f, Animation = TextAnimation.SlideIn, MaxFontSize = 150,
                    Rainbow = true, Rays = true, RayColor = new Color(0.6f, 0.95f, 1f), Sparkles = 25, Confetti = 40, Shake = 0.25f },
                // 13 Out of This World!
                new AccoladeStyle { Duration = 2.3f, Animation = TextAnimation.SpinIn, MaxFontSize = 140,
                    Top = new Color(0.55f, 1f, 1f), Bottom = new Color(0.6f, 0.3f, 1f), Outline = new Color(0.15f, 0f, 0.3f, 0.95f),
                    Rays = true, RayColor = new Color(0.75f, 0.55f, 1f), Rings = 2, RingColor = new Color(0.6f, 0.9f, 1f),
                    Sparkles = 30, SkyFlash = 0.3f, SkyFlashColor = new Color(0.7f, 0.5f, 1f), Shake = 0.25f },
                // 14 Beyond Epic!
                new AccoladeStyle { Duration = 2.4f, Animation = TextAnimation.Wobble, MaxFontSize = 155,
                    Rainbow = true, LetterWave = true, Rays = true, RayColor = gold, Rings = 4, Confetti = 60,
                    SkyFlash = 0.3f, Shake = 0.35f },
                // 15 LEGENDARY!!!
                new AccoladeStyle { Duration = 2.5f, Animation = TextAnimation.ZoomSlam, MaxFontSize = 170,
                    Rainbow = true, LetterWave = true, Outline = new Color(0.4f, 0.2f, 0f, 1f),
                    Rays = true, RayColor = gold, Rings = 4, RingColor = gold, Confetti = 80, Sparkles = 30,
                    SkyFlash = 0.45f, SkyFlashColor = gold, Shake = 0.5f },
            };
        }
    }
}

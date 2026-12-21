using System.Collections.Generic;
using Game.Core.Drops;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Drops
{
    /// <summary>
    /// Pooled world views for <see cref="Drop"/>s: during the warning, a glow over the drop's column at the top of the
    /// play area; while falling, a small blinking heart (red for the health drop) with a halo and a short trail of sparkles. Views follow
    /// the game's drop list each frame. A drop that leaves the list after being collected is hidden at once
    /// (<see cref="Collect"/>), and any other drop fades out quickly. Nothing is allocated per frame once warmed up.
    /// </summary>
    public sealed class DropViews
    {
        /// <summary>Drawn in front of the bubbles (spheres reach about one radius toward the camera).</summary>
        const float FrontOffset = 1.2f;

        const int TrailLength = 7;
        const float TrailInterval = 0.045f;  // seconds between sparkles
        const float TrailLife = 0.32f;
        const float HaloPulseHz = 1.6f;
        const float MissFade = 0.25f;

        /// <summary>The look of one kind of drop, picked by <see cref="DropDefinition.VisualKey"/>.</summary>
        public sealed class Look
        {
            public Sprite Icon;
            public Color Body;      // the icon's colour between blinks
            public Color Blink;     // the colour at the bright end of a blink
            public float BlinkHz;   // full Body → Blink → Body cycles per second
            public bool Smooth;     // an even colour shift; otherwise a short bright flash
            public Color Halo;
            public Color Warning;   // the top glow
        }

        sealed class View
        {
            public Transform Root;
            public SpriteRenderer Icon, Halo, Glow;
            public readonly SpriteRenderer[] Trail = new SpriteRenderer[TrailLength];
            public readonly float[] TrailAge = new float[TrailLength];
            public int TrailNext;
            public float TrailClock;
            public int DropId;
            public Drop Drop;      // null once the drop has left the game's list
            public Look Look;
            public float Age;
            public float FadeAge;  // >= 0 while fading out after a miss
            public float Phase;    // so two drops never blink in step
        }

        readonly Transform _parent;
        readonly Sprite _glow, _sparkle;
        readonly float _glowUnit, _sparkleUnit; // scale that makes each sprite one unit wide
        readonly Look _fallback;
        readonly Dictionary<string, Look> _looks = new Dictionary<string, Look>();
        readonly List<View> _live = new List<View>();
        readonly Stack<View> _free = new Stack<View>();

        public DropViews(Transform parent)
        {
            _parent = parent;
            _glow = ProceduralSprites.CreateGlow();
            _sparkle = ProceduralSprites.CreateSparkle();
            _glowUnit = UnitScale(_glow);
            _sparkleUnit = UnitScale(_sparkle);

            // Unknown keys get a plain gold disc, so a new kind is visible before it has its own art.
            _fallback = GoldLook(ProceduralSprites.CreateCircle());
            _looks["drop.health"] = RedHeartLook(ProceduralSprites.CreateHeart());
        }

        /// <summary>The health drop: red like the HUD hearts, so it reads as "a life" at a glance.</summary>
        static Look RedHeartLook(Sprite icon) => new Look
        {
            Icon = icon,
            Body = new Color(1f, 0.16f, 0.24f),
            Blink = new Color(1f, 0.55f, 0.18f), // a yellowish red: a slow, even shift, not a flash
            BlinkHz = 1.2f,
            Smooth = true,
            Halo = new Color(1f, 0.25f, 0.3f, 0.6f),
            Warning = new Color(1f, 0.2f, 0.25f, 0.75f),
        };

        static Look GoldLook(Sprite icon) => new Look
        {
            Icon = icon,
            Body = new Color(1f, 0.78f, 0.18f),
            Blink = new Color(1f, 0.97f, 0.75f),
            BlinkHz = 7f,
            Halo = new Color(1f, 0.85f, 0.3f, 0.55f),
            Warning = new Color(1f, 0.86f, 0.35f, 0.75f),
        };

        public Look LookFor(DropDefinition definition) =>
            definition?.VisualKey != null && _looks.TryGetValue(definition.VisualKey, out var look) ? look : _fallback;

        /// <summary>Hides the view of a collected drop at once (the collect effects take over).</summary>
        public void Collect(Drop drop)
        {
            for (int i = 0; i < _live.Count; i++)
            {
                if (_live[i].DropId != drop.Id) continue;
                Release(_live[i]);
                _live.RemoveAt(i);
                return;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _live.Count; i++) Release(_live[i]);
            _live.Clear();
        }

        /// <param name="drops">The game's drops (play-area coordinates).</param>
        /// <param name="origin">World position of the play area's bottom-left corner.</param>
        /// <param name="cameraPosition">Used to draw the drop in front of the bubbles without moving it on screen.</param>
        public void Sync(IReadOnlyList<Drop> drops, Vector2 origin, Vector3 cameraPosition, float deltaTime)
        {
            for (int i = 0; i < _live.Count; i++) _live[i].Drop = null;

            for (int d = 0; d < drops.Count; d++)
            {
                var drop = drops[d];
                var view = Find(drop.Id) ?? Rent(drop);
                view.Drop = drop;
            }

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var view = _live[i];
                view.Age += deltaTime;
                if (view.Drop == null && view.FadeAge < 0f) view.FadeAge = 0f; // missed: fade out where it is

                if (view.FadeAge >= 0f)
                {
                    view.FadeAge += deltaTime;
                    if (view.FadeAge >= MissFade)
                    {
                        Release(view);
                        _live.RemoveAt(i);
                        continue;
                    }
                }

                if (view.Drop != null) Place(view, view.Drop, origin, cameraPosition);
                Animate(view, deltaTime);
            }
        }

        View Find(int dropId)
        {
            for (int i = 0; i < _live.Count; i++)
                if (_live[i].DropId == dropId) return _live[i];
            return null;
        }

        void Place(View view, Drop drop, Vector2 origin, Vector3 cameraPosition)
        {
            // Pull the view toward the camera along its line of sight, shrinking it to match, so on screen it sits
            // exactly where the game (and the tap test on z = 0) thinks it is.
            var onPlane = new Vector3(origin.x + drop.X, origin.y + drop.Y, 0f);
            float distance = Mathf.Max(0.01f, -cameraPosition.z);
            float k = Mathf.Max(0.05f, (distance - FrontOffset) / distance);
            view.Root.position = cameraPosition + (onPlane - cameraPosition) * k;
            view.Root.localScale = Vector3.one * (drop.Radius * 2f * k);
        }

        void Animate(View view, float deltaTime)
        {
            var drop = view.Drop;
            var look = view.Look;
            float fade = view.FadeAge >= 0f ? 1f - view.FadeAge / MissFade : 1f;
            bool warning = drop != null && drop.State == DropState.Warning;

            // Warning: the top glow brightens over the whole warning, flickering a little near the end.
            view.Glow.enabled = warning;
            if (warning)
            {
                float p = drop.WarningProgress;
                float flicker = 1f - 0.25f * p * (0.5f + 0.5f * Mathf.Sin(view.Age * 2f * Mathf.PI * 9f));
                SetColor(view.Glow, look.Warning, look.Warning.a * Mathf.SmoothStep(0f, 1f, p) * flicker);
                view.Glow.transform.localScale = new Vector3(5.5f, 3.2f, 1f) * (_glowUnit * (0.8f + 0.4f * p));
            }

            bool falling = !warning;
            view.Icon.enabled = falling;
            view.Halo.enabled = falling;
            if (falling)
            {
                float blink = 0.5f + 0.5f * Mathf.Sin((view.Age + view.Phase) * 2f * Mathf.PI * look.BlinkHz);
                var body = Color.Lerp(look.Body, look.Blink, look.Smooth ? blink : blink * blink);
                SetColor(view.Icon, body, fade);

                float pulse = 0.5f + 0.5f * Mathf.Sin((view.Age + view.Phase) * 2f * Mathf.PI * HaloPulseHz);
                SetColor(view.Halo, look.Halo, look.Halo.a * (0.6f + 0.4f * pulse) * fade);
                view.Halo.transform.localScale = Vector3.one * (_glowUnit * (2.6f + 0.5f * pulse));
            }

            AnimateTrail(view, falling && view.FadeAge < 0f, deltaTime);
        }

        void AnimateTrail(View view, bool emit, float deltaTime)
        {
            if (emit)
            {
                view.TrailClock += deltaTime;
                if (view.TrailClock >= TrailInterval)
                {
                    view.TrailClock = 0f;
                    var spark = view.Trail[view.TrailNext];
                    view.TrailAge[view.TrailNext] = 0f;
                    // Sparkles live in world space so they stay behind as the drop falls.
                    var jitter = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.2f, 0.2f), 0f) * view.Root.localScale.x;
                    spark.transform.position = view.Root.position + jitter;
                    spark.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
                    view.TrailNext = (view.TrailNext + 1) % TrailLength;
                }
            }

            float size = view.Root.localScale.x * 0.55f * _sparkleUnit;
            for (int i = 0; i < TrailLength; i++)
            {
                var spark = view.Trail[i];
                float age = view.TrailAge[i];
                if (age >= TrailLife)
                {
                    spark.enabled = false;
                    continue;
                }

                view.TrailAge[i] = age + deltaTime;
                float t = age / TrailLife;
                spark.enabled = true;
                spark.transform.localScale = Vector3.one * (size * (1f - t * 0.7f));
                SetColor(spark, view.Look.Blink, 1f - t);
            }
        }

        static void SetColor(SpriteRenderer renderer, Color color, float alpha)
        {
            color.a = alpha;
            renderer.color = color;
        }

        View Rent(Drop drop)
        {
            var view = _free.Count > 0 ? _free.Pop() : Create();
            view.Root.gameObject.SetActive(true);
            view.DropId = drop.Id;
            view.Look = LookFor(drop.Definition);
            view.Icon.sprite = view.Look.Icon;
            view.Icon.transform.localScale = Vector3.one * UnitScale(view.Look.Icon);
            view.Age = 0f;
            view.FadeAge = -1f;
            view.Phase = Random.value;
            view.TrailClock = 0f;
            view.TrailNext = 0;
            for (int i = 0; i < TrailLength; i++)
            {
                view.TrailAge[i] = TrailLife;
                view.Trail[i].enabled = false;
            }
            _live.Add(view);
            return view;
        }

        View Create()
        {
            var root = new GameObject("Drop").transform;
            root.SetParent(_parent, false);

            // The root is scaled to the drop's diameter, so child sizes are in diameters (see UnitScale).
            var view = new View
            {
                Root = root,
                Glow = CreateSprite(root, "Top Glow", _glow, 0.02f, 1),
                Halo = CreateSprite(root, "Halo", _glow, 0.01f, 2),
                Icon = CreateSprite(root, "Icon", null, 0f, 4),
            };
            for (int i = 0; i < TrailLength; i++)
            {
                // Trail sparkles are world-space: parented to the drops' parent, not the moving root.
                view.Trail[i] = CreateSprite(_parent, "Drop Sparkle", _sparkle, 0f, 3);
                view.Trail[i].enabled = false;
            }
            return view;
        }

        static float UnitScale(Sprite sprite) => sprite != null && sprite.bounds.size.x > 0f ? 1f / sprite.bounds.size.x : 1f;

        static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, float z, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = new Vector3(0f, 0f, z);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        void Release(View view)
        {
            view.Drop = null;
            view.Root.gameObject.SetActive(false);
            for (int i = 0; i < TrailLength; i++) view.Trail[i].enabled = false;
            _free.Push(view);
        }
    }
}

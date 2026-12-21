using System.Collections.Generic;
using Game.Core;
using Game.Core.Evil;
using Game.Runtime.Rendering;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Evil
{
    /// <summary>
    /// Pooled views for the evil bubbles in <see cref="VSTapGame.Targets"/> (normal ones are drawn by
    /// <see cref="TargetViews"/>). Each view is a dark, lit sphere with a dark outline and a glowing aura behind it, its
    /// type's face in front, and state on top: cracks, a countdown, a fading Wraith, a Watcher pupil that follows your
    /// finger, a red flash before Lucifer dashes, and a coin badge on bubbles that steal points if they get away.
    /// Faces are unlit sprites, so glowing eyes stay bright.
    /// </summary>
    public sealed class EvilBubbleViews
    {
        const float SpawnDuration = 0.35f;
        const float FaceZ = -0.62f;           // in front of the unit sphere (radius 0.5) even while it sways
        const float AuraZ = 0.6f;             // behind it
        const float OutlineScale = 1.13f;     // ring outer edge just outside the sphere's silhouette
        const float AuraScale = 2.4f;
        const float PhasedAlpha = 0.2f;
        const float FadeSpeed = 5f;           // alpha per second while a Wraith fades in or out
        const float PupilTravel = 0.16f;
        const float BadgeDiameter = 0.34f;    // fraction of the bubble's diameter
        static readonly Vector3 BadgePosition = new Vector3(0.36f, -0.3f, FaceZ - 0.03f); // lower right, over the rim

        static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        sealed class View
        {
            public Transform Root;
            public MeshRenderer Body;
            public SpriteRenderer Outline;
            public SpriteRenderer Aura;
            public SpriteRenderer Face;
            public SpriteRenderer Crack;
            public SpriteRenderer Pupil;
            public SpriteRenderer Badge;
            public TextMesh Countdown;
            public EvilStyle Style;
            public float Seed;
            public float Alpha;
            public int ShownDigit;
            public float VisualRadius;
        }

        readonly RenderAssets _assets;
        readonly EvilArt _art;
        readonly Transform _root;
        readonly Font _font;
        readonly Sprite _coin;
        readonly Dictionary<int, View> _active = new Dictionary<int, View>();
        readonly Stack<View> _free = new Stack<View>();
        readonly HashSet<int> _seen = new HashSet<int>();
        readonly List<int> _stale = new List<int>();
        Vector3 _lookTarget;

        public EvilBubbleViews(Transform parent, RenderAssets assets, EvilArt art)
        {
            _assets = assets;
            _art = art;
            _font = UiFactory.GetFont();
            _coin = ProceduralSprites.CreateCoin();
            _root = new GameObject("Evil Bubbles").transform;
            _root.SetParent(parent, false);
        }

        /// <summary>True while a bubble whose style darkens the sky (Lucifer) is on screen.</summary>
        public bool SkyDarkened { get; private set; }

        /// <summary>World point the Watcher Eye stares at (the player's last tap).</summary>
        public void LookAt(Vector3 world) => _lookTarget = world;

        public EvilStyle StyleFor(Target target) => _art.Get(target.Evil.Definition.VisualKey);

        public void Sync(IReadOnlyList<Target> targets, Vector2 origin, float time, float deltaTime)
        {
            _seen.Clear();
            bool darkSky = false;

            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (!target.IsEvil) continue;
                _seen.Add(target.Id);

                if (!_active.TryGetValue(target.Id, out var view))
                {
                    view = Rent();
                    Configure(view, _art.Get(target.Evil.Definition.VisualKey), target);
                    _active.Add(target.Id, view);
                }

                darkSky |= view.Style.Infernal;
                UpdateView(view, target, new Vector3(origin.x + target.X, origin.y + target.Y, 0f), time, deltaTime);
            }

            SkyDarkened = darkSky;

            _stale.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _stale.Add(pair.Key);

            foreach (int id in _stale)
            {
                Release(_active[id]);
                _active.Remove(id);
            }
        }

        /// <summary>Appends the evil bubbles on screen (for the game-over explosion).</summary>
        public void AppendActive(List<TargetVisual> results)
        {
            foreach (var view in _active.Values)
                results.Add(new TargetVisual { Position = view.Root.position, Radius = view.VisualRadius, Color = view.Style.Aura });
        }

        void Configure(View view, EvilStyle style, Target target)
        {
            view.Style = style;
            view.Seed = target.Id * 1.37f;
            view.Alpha = target.Evil.Phased ? PhasedAlpha : 1f;
            view.ShownDigit = -1;

            view.Body.enabled = !style.SpriteBody;
            _assets.SetColor(view.Body, style.Body, style.Smoothness);

            view.Face.sprite = style.Face;
            view.Outline.enabled = !style.SpriteBody;
            view.Crack.enabled = false;
            view.Pupil.enabled = style.Pupil != null;
            if (style.Pupil != null) view.Pupil.sprite = style.Pupil;
            view.Countdown.gameObject.SetActive(style.Countdown);
            view.Badge.enabled = target.Evil.EscapePenalty == EscapePenalty.Points;
        }

        void UpdateView(View view, Target target, Vector3 position, float time, float deltaTime)
        {
            var state = target.Evil;
            var style = view.Style;

            float appear = EaseOutBack(Mathf.Clamp01(target.Age / SpawnDuration));
            float wobble = 1f + 0.04f * Mathf.Sin(time * 7f + view.Seed);
            float diameter = target.CurrentRadius * 2f * appear;

            // Teleport: shrink to a flickering speck, then pop back in at the new place.
            float teleport = state.Teleporting ? 0.35f + 0.15f * Mathf.PingPong(time * 30f, 1f) : 1f;
            diameter *= teleport;

            view.VisualRadius = diameter * 0.5f;
            view.Root.localPosition = position;
            view.Root.localScale = new Vector3(diameter * wobble, diameter / wobble, diameter);
            view.Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.7f + view.Seed) * (state.Rage ? 10f : 6f));

            // Wraith: fades to 20% while phased out, and back.
            float targetAlpha = state.Phased ? PhasedAlpha : 1f;
            view.Alpha = Mathf.MoveTowards(view.Alpha, targetAlpha, FadeSpeed * deltaTime);

            // Body colour: flashes white while invincible, red before a dash, glows hotter as a bomb's fuse burns.
            Color body = style.Body;
            float auraStrength = 0.45f + 0.1f * Mathf.Sin(time * 3f + view.Seed);
            float auraSize = AuraScale;

            if (style.Countdown)
            {
                float heat = target.Progress * target.Progress;
                float pulse = Mathf.PingPong(time * (2f + 8f * heat), 1f);
                body = Color.Lerp(body, new Color(0.9f, 0.25f, 0.02f), heat * (0.4f + 0.6f * pulse));
                auraStrength = 0.35f + 0.6f * heat * (0.6f + 0.4f * pulse);
                auraSize = AuraScale * (1f + 0.4f * heat);
                UpdateCountdown(view, target);
            }

            if (style.Infernal)
            {
                // Fire aura: a restless flicker, wilder in rage.
                float flicker = Mathf.Sin(time * 13f + view.Seed) * 0.5f + Mathf.Sin(time * 23f) * 0.3f;
                auraStrength = (state.Rage ? 0.75f : 0.55f) + 0.15f * flicker;
                auraSize = AuraScale * (1.1f + 0.08f * flicker);
            }

            if (state.DashWarning) body = Color.Lerp(body, new Color(1f, 0.08f, 0.04f), Mathf.PingPong(time * 16f, 1f));
            if (state.IsInvincible && !state.Teleporting) body = Color.Lerp(body, Color.white, 0.5f * Mathf.PingPong(time * 10f, 1f));

            if (view.Body.enabled) _assets.SetColor(view.Body, body, style.Smoothness);

            float alpha = view.Alpha;
            view.Face.color = new Color(1f, 1f, 1f, style.SpriteBody ? 0.85f * alpha : alpha);
            view.Outline.color = WithAlpha(style.Outline, style.Outline.a * alpha);
            view.Aura.color = WithAlpha(style.Aura, auraStrength * alpha);
            view.Aura.transform.localScale = Vector3.one * auraSize;

            if (state.Cracked != view.Crack.enabled) view.Crack.enabled = state.Cracked;
            if (view.Badge.enabled) view.Badge.color = new Color(1f, 1f, 1f, alpha);

            if (view.Pupil.enabled)
            {
                Vector2 look = _lookTarget - position;
                look = look.sqrMagnitude > 1e-4f ? look.normalized * PupilTravel : Vector2.zero;
                view.Pupil.transform.localPosition = new Vector3(look.x, look.y, FaceZ - 0.01f);
                view.Pupil.color = view.Face.color;
            }
        }

        void UpdateCountdown(View view, Target target)
        {
            int seconds = Mathf.Clamp(Mathf.CeilToInt(target.Lifetime - target.Age), 0, 9);
            if (seconds == view.ShownDigit) return;
            view.ShownDigit = seconds;
            view.Countdown.text = Digits[seconds];
        }

        View Rent()
        {
            if (_free.Count > 0)
            {
                var pooled = _free.Pop();
                pooled.Root.gameObject.SetActive(true);
                return pooled;
            }

            var root = new GameObject("Evil Bubble").transform;
            root.SetParent(_root, false);

            var view = new View
            {
                Root = root,
                Body = _assets.CreatePiece(root, "Body", _assets.Sphere, Color.black),
                Aura = CreateSprite(root, "Aura", _art.Glow, AuraZ, AuraScale, 0),
                Outline = CreateSprite(root, "Outline", _art.Outline, 0f, OutlineScale, 1),
                Face = CreateSprite(root, "Face", null, FaceZ, EvilArt.FaceExtent, 3),
                Crack = CreateSprite(root, "Crack", _art.Crack, FaceZ - 0.005f, EvilArt.FaceExtent, 4),
                Pupil = CreateSprite(root, "Pupil", null, FaceZ - 0.01f, EvilArt.FaceExtent * 0.5f, 5),
                Badge = CreateSprite(root, "Coin Badge", _coin, 0f, BadgeDiameter / (_coin.rect.width / _coin.pixelsPerUnit), 7),
            };
            view.Badge.transform.localPosition = BadgePosition;

            var countdown = new GameObject("Countdown").AddComponent<TextMesh>();
            countdown.transform.SetParent(root, false);
            countdown.transform.localPosition = new Vector3(0f, -0.02f, FaceZ - 0.02f);
            countdown.font = _font;
            countdown.fontSize = 96;
            countdown.characterSize = 0.06f;
            countdown.fontStyle = FontStyle.Bold;
            countdown.anchor = TextAnchor.MiddleCenter;
            countdown.alignment = TextAlignment.Center;
            countdown.color = new Color(1f, 0.88f, 0.35f);
            var textRenderer = countdown.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = _font.material;
            textRenderer.sortingOrder = 6;
            view.Countdown = countdown;
            return view;
        }

        static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, float z, float scale, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localPosition = new Vector3(0f, 0f, z);
            renderer.transform.localScale = Vector3.one * scale;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        void Release(View view)
        {
            view.Root.gameObject.SetActive(false);
            _free.Push(view);
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 2.2f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}

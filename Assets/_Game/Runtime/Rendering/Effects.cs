using System.Collections.Generic;
using Game.Runtime.UI;
using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Pooled cartoon physics effects: shatter (shards + dust + flying googly eyes) when a target is
    /// popped, a sad deflate when one expires, and a soft "poof" when a harmless one gets away. No physics engine: simple ballistic motion.
    /// </summary>
    public sealed class Effects
    {
        enum Kind { Shard, Puff, Eye, Blob, Cloud }
        enum ScaleCurve { ShrinkLate, Puff, Deflate, Vanish }

        sealed class Piece
        {
            public Kind Kind;
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Gravity;
            public float Age;
            public float Life;
            public Vector3 BaseScale;
            public ScaleCurve Curve;
            public SpriteRenderer Sprite; // Cloud pieces: a soft translucent sprite that fades instead of a lit mesh
            public Color SpriteColor;
            public float Drag;            // 1/s: clouds slow down as they spread
        }

        /// <summary>Glow sprite size in world units at scale 1 (64 px at 100 px per unit).</summary>
        const float CloudSpriteSize = 0.64f;
        const float CloudZ = -0.6f; // in front of the bubble's position, relative to its radius

        readonly RenderAssets _assets;
        readonly Transform _root;
        readonly List<Piece> _live = new List<Piece>();
        readonly Dictionary<Kind, Stack<Piece>> _pools = new Dictionary<Kind, Stack<Piece>>();
        Sprite _cloudSprite;

        public Effects(Transform parent, RenderAssets assets)
        {
            _assets = assets;
            _root = new GameObject("Effects").transform;
            _root.SetParent(parent, false);
        }

        public void Shatter(Vector3 center, float radius, Color color)
        {
            // Chunky shards, flung outward and toward the camera.
            for (int i = 0; i < 12; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.z = -Mathf.Abs(dir.z) * 0.8f;
                dir.Normalize();

                float size = radius * Random.Range(0.35f, 0.6f);
                Spawn(Kind.Shard, center + dir * (radius * 0.4f),
                    color: Color.Lerp(color, Color.white, Random.Range(0f, 0.35f)),
                    velocity: dir * (Random.Range(5f, 10f) * Mathf.Max(0.6f, radius)) + Vector3.up * 2f,
                    spin: Random.insideUnitSphere * 900f,
                    gravity: 20f,
                    life: Random.Range(0.6f, 0.95f),
                    scale: new Vector3(size, size * Random.Range(0.4f, 1f), size * Random.Range(0.3f, 0.8f)),
                    curve: ScaleCurve.ShrinkLate,
                    rotation: Random.rotation);
            }

            // Little dust puffs.
            for (int i = 0; i < 6; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Spawn(Kind.Puff, center + (Vector3)(dir * radius * 0.6f),
                    color: Color.Lerp(color, Color.white, 0.7f),
                    velocity: (Vector3)(dir * 2.5f) + Vector3.back,
                    spin: Vector3.zero,
                    gravity: -1.5f,
                    life: 0.35f,
                    scale: Vector3.one * radius * 0.6f,
                    curve: ScaleCurve.Puff,
                    rotation: Quaternion.identity);
            }

            // The googly eyes pop off and tumble away.
            for (int side = -1; side <= 1; side += 2)
            {
                Spawn(Kind.Eye, center + new Vector3(side * 0.34f * radius, 0.24f * radius, -0.72f * radius),
                    color: Color.white,
                    velocity: new Vector3(side * Random.Range(2f, 4f), Random.Range(7f, 10f), -Random.Range(2f, 5f)),
                    spin: new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), side) * 720f,
                    gravity: 22f,
                    life: 1.3f,
                    scale: Vector3.one * radius * 0.6f,
                    curve: ScaleCurve.ShrinkLate,
                    rotation: Quaternion.identity);
            }
        }

        public void Deflate(Vector3 center, float radius, Color color)
        {
            float diameter = radius * 2f;
            Spawn(Kind.Blob, center,
                color: Color.Lerp(color, new Color(0.45f, 0.45f, 0.5f), 0.6f),
                velocity: new Vector3(0f, -1f, 1.5f),
                spin: Vector3.zero,
                gravity: 0f,
                life: 0.45f,
                scale: Vector3.one * diameter,
                curve: ScaleCurve.Deflate,
                rotation: Quaternion.identity);

            // Eyes drop limply.
            for (int side = -1; side <= 1; side += 2)
            {
                Spawn(Kind.Eye, center + new Vector3(side * 0.34f * radius, 0.24f * radius, -0.72f * radius),
                    color: Color.white,
                    velocity: new Vector3(side * 0.6f, 1.5f, 0f),
                    spin: new Vector3(0f, 0f, side * 200f),
                    gravity: 15f,
                    life: 0.9f,
                    scale: Vector3.one * radius * 0.6f,
                    curve: ScaleCurve.ShrinkLate,
                    rotation: Quaternion.identity);
            }
        }

        /// <summary>Glowing embers bursting outward and drifting up (evil hits and deaths).</summary>
        public void Embers(Vector3 center, float radius, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                float size = radius * Random.Range(0.12f, 0.25f);
                Spawn(Kind.Puff, center + (Vector3)(dir * radius * 0.5f),
                    color: Color.Lerp(color, new Color(1f, 0.9f, 0.4f), Random.Range(0f, 0.6f)),
                    velocity: (Vector3)(dir * Random.Range(2f, 6f)) + Vector3.back * 1.5f,
                    spin: Vector3.zero,
                    gravity: -4f, // rises like sparks
                    life: Random.Range(0.4f, 0.8f),
                    scale: Vector3.one * size,
                    curve: ScaleCurve.ShrinkLate,
                    rotation: Quaternion.identity);
            }
        }

        /// <summary>A ring of fire racing outward to <paramref name="reach"/> (Lucifer's fire ring, Hellbomb blasts).</summary>
        public void FireRing(Vector3 center, float reach, Color color)
        {
            const int count = 28;
            const float life = 0.45f;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2f * Mathf.PI / count);
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Spawn(Kind.Puff, center + dir * (reach * 0.2f),
                    color: Color.Lerp(color, new Color(1f, 0.85f, 0.3f), Random.Range(0f, 0.5f)),
                    velocity: dir * (reach * 0.8f / life * 1.6f),
                    spin: Vector3.zero,
                    gravity: -2f,
                    life: life,
                    scale: Vector3.one * Mathf.Max(0.25f, reach * 0.12f),
                    curve: ScaleCurve.Puff,
                    rotation: Quaternion.identity);
            }
        }

        /// <summary>An escaping evil bubble zooms off upward and shrinks away.</summary>
        public void FlyOff(Vector3 center, float radius, Color color)
        {
            Spawn(Kind.Blob, center,
                color: color,
                velocity: new Vector3(Random.Range(-1.5f, 1.5f), 14f, -1f),
                spin: new Vector3(0f, 0f, Random.Range(-400f, 400f)),
                gravity: -10f,
                life: 0.6f,
                scale: Vector3.one * radius * 2f,
                curve: ScaleCurve.ShrinkLate,
                rotation: Quaternion.identity);
        }

        /// <summary>
        /// A harmless bubble gets away: it turns into a small pale cloud that spreads out, drifts up and thins away
        /// like smoke. Calm on purpose, so it reads as "no loss".
        /// </summary>
        public void Poof(Vector3 center, float radius, Color color)
        {
            // The bubble itself vanishes quickly behind the cloud.
            Spawn(Kind.Blob, center,
                color: Color.Lerp(color, Color.white, 0.35f),
                velocity: Vector3.zero,
                spin: Vector3.zero,
                gravity: 0f,
                life: 0.2f,
                scale: Vector3.one * radius * 2f,
                curve: ScaleCurve.Vanish,
                rotation: Quaternion.identity);

            // A cluster of soft puffs filling the bubble's outline, each drifting its own way.
            var tint = Color.Lerp(new Color(0.9f, 0.92f, 0.96f), color, 0.15f);
            const int puffs = 11;
            for (int i = 0; i < puffs; i++)
            {
                Vector2 offset = Random.insideUnitCircle * (radius * 0.6f);
                Vector2 drift = offset.sqrMagnitude > 1e-6f ? offset.normalized : Random.insideUnitCircle.normalized;
                SpawnCloud(center + new Vector3(offset.x, offset.y, radius * CloudZ - i * 0.002f),
                    color: Color.Lerp(tint, Color.white, Random.Range(0f, 0.4f)),
                    alpha: Random.Range(0.55f, 0.8f),
                    velocity: (Vector3)(drift * Random.Range(1.2f, 2.2f) * Mathf.Max(0.6f, radius)) + Vector3.up * 0.6f,
                    life: Random.Range(0.8f, 1.1f),
                    size: radius * Random.Range(1f, 1.4f));
            }
        }

        void SpawnCloud(Vector3 position, Color color, float alpha, Vector3 velocity, float life, float size)
        {
            var p = Rent(Kind.Cloud);
            p.Transform.localPosition = position;
            p.Transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            p.BaseScale = Vector3.one * (size / CloudSpriteSize);
            p.Transform.localScale = p.BaseScale;
            p.Velocity = velocity;
            p.Spin = new Vector3(0f, 0f, Random.Range(-40f, 40f));
            p.Gravity = -0.5f; // drifts up, like smoke
            p.Drag = 2.5f;
            p.Age = 0f;
            p.Life = life;
            color.a = alpha;
            p.SpriteColor = color;
            p.Sprite.color = color;
            _live.Add(p);
        }

        public void Update(float deltaTime)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += deltaTime;
                float t = p.Age / p.Life;
                if (t >= 1f)
                {
                    Release(p);
                    _live.RemoveAt(i);
                    continue;
                }

                p.Velocity.y -= p.Gravity * deltaTime;
                if (p.Drag > 0f) p.Velocity *= Mathf.Exp(-p.Drag * deltaTime);
                p.Transform.localPosition += p.Velocity * deltaTime;
                p.Transform.Rotate(p.Spin * deltaTime, Space.Self);

                if (p.Kind == Kind.Cloud)
                {
                    // Spreads out fast at first, then slowly, while it thins away.
                    float grow = 1f + 1.1f * (1f - (1f - t) * (1f - t));
                    p.Transform.localScale = p.BaseScale * grow;
                    var c = p.SpriteColor;
                    c.a *= Mathf.Pow(1f - t, 1.6f);
                    p.Sprite.color = c;
                    continue;
                }

                p.Transform.localScale = Evaluate(p.Curve, p.BaseScale, t);
            }
        }

        static Vector3 Evaluate(ScaleCurve curve, Vector3 baseScale, float t)
        {
            switch (curve)
            {
                case ScaleCurve.Puff:
                    return baseScale * (Mathf.Sin(t * Mathf.PI) * (1f + t));
                case ScaleCurve.Deflate:
                    float spread = 1f + 0.7f * t;
                    return new Vector3(baseScale.x * spread, baseScale.y * Mathf.Max(0.02f, 1f - t), baseScale.z * spread);
                case ScaleCurve.Vanish: // a small swell, then a quick ease-in shrink to nothing
                    return baseScale * (t < 0.25f ? 1f + 0.12f * (t / 0.25f) : 1.12f * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.75f)));
                default: // ShrinkLate: full size, then shrink away over the last 40%
                    return baseScale * (t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f);
            }
        }

        void Spawn(Kind kind, Vector3 position, Color color, Vector3 velocity, Vector3 spin, float gravity,
            float life, Vector3 scale, ScaleCurve curve, Quaternion rotation)
        {
            var p = Rent(kind);
            p.Transform.localPosition = position;
            p.Transform.localRotation = rotation;
            p.Transform.localScale = scale;
            p.Velocity = velocity;
            p.Spin = spin;
            p.Gravity = gravity;
            p.Age = 0f;
            p.Life = life;
            p.BaseScale = scale;
            p.Curve = curve;
            _assets.SetColor(p.Renderer, color);
            _live.Add(p);
        }

        Piece Rent(Kind kind)
        {
            if (_pools.TryGetValue(kind, out var pool) && pool.Count > 0)
            {
                var pooled = pool.Pop();
                pooled.Transform.gameObject.SetActive(true);
                return pooled;
            }

            if (kind == Kind.Cloud)
            {
                if (_cloudSprite == null) _cloudSprite = ProceduralSprites.CreateGlow(64);
                var sprite = new GameObject("Cloud").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(_root, false);
                sprite.sprite = _cloudSprite;
                sprite.sortingOrder = 8; // over bubble faces and badges (sprites sort by order before distance)
                return new Piece { Kind = kind, Transform = sprite.transform, Sprite = sprite };
            }

            var renderer = _assets.CreatePiece(_root, kind.ToString(), kind == Kind.Shard ? _assets.Cube : _assets.Sphere, Color.white);
            if (kind == Kind.Eye)
            {
                var pupil = _assets.CreatePiece(renderer.transform, "Pupil", _assets.Sphere, new Color(0.05f, 0.05f, 0.08f)).transform;
                pupil.localPosition = new Vector3(0f, 0f, -0.42f);
                pupil.localScale = Vector3.one * 0.5f;
            }

            return new Piece { Kind = kind, Transform = renderer.transform, Renderer = renderer };
        }

        void Release(Piece piece)
        {
            piece.Transform.gameObject.SetActive(false);
            if (!_pools.TryGetValue(piece.Kind, out var pool))
            {
                pool = new Stack<Piece>();
                _pools.Add(piece.Kind, pool);
            }
            pool.Push(piece);
        }
    }
}

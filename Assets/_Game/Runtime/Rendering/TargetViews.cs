using System.Collections.Generic;
using Game.Core;
using Game.Core.Expressions;
using Game.Runtime.Expressions;
using UnityEngine;

namespace Game.Runtime.Rendering
{
    public struct TargetVisual
    {
        public Vector3 Position;
        public float Radius;
        public Color Color;
    }

    /// <summary>
    /// Pooled 3D "creatures" mirroring <see cref="VSTapGame.Targets"/>: a lit sphere with googly eyes
    /// that follow the last tap, a bouncy spawn, idle wobble, and panic shaking before expiring. Now and then one of them
    /// makes a face (<see cref="ExpressionDirector"/> decides when, <see cref="BubbleExpressions"/> how it looks).
    /// Evil bubbles are skipped: <see cref="Game.Runtime.Evil.EvilBubbleViews"/> draws those.
    /// </summary>
    public sealed class TargetViews
    {
        const float SpawnDuration = 0.35f;
        const float WarningProgress = 0.7f;

        // Face layout in the unit sphere's local space (radius 0.5, camera looks along +z).
        const float EyeX = 0.17f, EyeY = 0.12f, EyeZ = -0.36f, EyeScale = 0.3f;
        const float PupilZ = -0.5f, PupilScale = 0.15f, PupilTravel = 0.05f;
        const float MouthY = -0.13f, MouthZ = -0.56f;
        const float ClosedEye = 0.08f; // a shut eye keeps this much of its height: a thin lid line

        sealed class View
        {
            public Transform Root;
            public MeshRenderer Body;
            public Transform EyeLeft;
            public Transform EyeRight;
            public Transform PupilLeft;
            public Transform PupilRight;
            public SpriteRenderer Mouth;
            public Color Color;
            public float Seed;
            public float VisualRadius;
        }

        readonly RenderAssets _assets;
        readonly Transform _root;
        readonly Camera _camera;
        readonly ExpressionDirector _expressions;
        readonly BubbleExpressions _looks;
        readonly Dictionary<int, View> _active = new Dictionary<int, View>();
        readonly Stack<View> _free = new Stack<View>();
        readonly HashSet<int> _seen = new HashSet<int>();
        readonly List<int> _stale = new List<int>();
        Vector3 _lookTarget;

        public TargetViews(Transform parent, RenderAssets assets, Camera camera, ExpressionDirector expressions, BubbleExpressions looks)
        {
            _expressions = expressions;
            _looks = looks;
            _camera = camera;
            _assets = assets;
            _root = new GameObject("Targets").transform;
            _root.SetParent(parent, false);
        }

        public static Color ColorFor(int id) => Color.HSVToRGB((id * 0.618034f) % 1f, 0.6f, 1f);

        /// <summary>World point every pair of eyes stares at (the player's last tap).</summary>
        public void LookAt(Vector3 world) => _lookTarget = world;

        public void Sync(IReadOnlyList<Target> targets, Vector2 origin, float time)
        {
            _seen.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target.IsEvil) continue;
                _seen.Add(target.Id);

                if (!_active.TryGetValue(target.Id, out var view))
                {
                    view = Rent();
                    view.Color = ColorFor(target.Id);
                    view.Seed = target.Id * 1.37f;
                    _assets.SetColor(view.Body, view.Color);
                    _active.Add(target.Id, view);
                }

                UpdateView(view, target, new Vector3(origin.x + target.X, origin.y + target.Y, 0f), time);
            }

            _stale.Clear();
            foreach (var pair in _active)
                if (!_seen.Contains(pair.Key)) _stale.Add(pair.Key);

            foreach (int id in _stale)
            {
                Release(_active[id]);
                _active.Remove(id);
            }
        }

        public void CollectActive(List<TargetVisual> results)
        {
            results.Clear();
            foreach (var view in _active.Values)
            {
                results.Add(new TargetVisual
                {
                    Position = view.Root.position,
                    Radius = view.VisualRadius,
                    Color = view.Color,
                });
            }
        }

        void UpdateView(View view, Target target, Vector3 position, float time)
        {
            float appear = EaseOutBack(Mathf.Clamp01(target.Age / SpawnDuration));
            float panic = target.Progress > WarningProgress
                ? (target.Progress - WarningProgress) / (1f - WarningProgress)
                : 0f;

            // Squash & stretch wobble; faster and stronger when about to expire.
            float wobble = 1f + (0.05f + 0.12f * panic) * Mathf.Sin(time * (8f + 14f * panic) + view.Seed);
            float diameter = target.CurrentRadius * 2f * appear;

            var pose = FacePose.Neutral;
            if (_expressions.TryGet(target.Id, out string key, out float t) && _looks.TryGet(key, out var look)) look.Pose(ref pose, t, view.Seed);

            view.VisualRadius = target.CurrentRadius * appear;
            float stretch = Mathf.Max(0.5f, pose.Stretch);
            var scale = new Vector3(diameter * wobble / Mathf.Sqrt(stretch), diameter / wobble * stretch, diameter);
            BubbleDepth.Place(view.Root, position, scale, target.EscapePenalty, _root.InverseTransformPoint(_camera.transform.position));
            view.Root.localRotation = Quaternion.Euler(
                Mathf.Sin(time * 1.9f + view.Seed) * 10f,
                Mathf.Sin(time * 1.3f + view.Seed * 2f) * 14f,
                Mathf.Sin(time * (2f + 10f * panic) + view.Seed) * (4f + 10f * panic) + pose.Tilt);

            // Googly eyes: look at the last tap, jitter nervously when in danger.
            Vector2 gaze = _lookTarget - position;
            gaze = gaze.sqrMagnitude > 1e-4f ? gaze.normalized * PupilTravel : Vector2.zero;
            if (panic > 0f) gaze += Random.insideUnitCircle * (PupilTravel * 0.6f * panic);
            gaze = Vector2.Lerp(gaze, pose.PupilOffset, Mathf.Clamp01(pose.PupilOverride));
            PoseEye(view.EyeLeft, view.PupilLeft, -EyeX, pose.EyeOpenLeft, pose, gaze);
            PoseEye(view.EyeRight, view.PupilRight, EyeX, pose.EyeOpenRight, pose, gaze);

            bool mouth = pose.Mouth != null && pose.MouthSize.x > 0.01f && pose.MouthSize.y > 0.01f;
            view.Mouth.enabled = mouth;
            if (mouth)
            {
                view.Mouth.sprite = pose.Mouth;
                view.Mouth.transform.localPosition = new Vector3(0f, MouthY - pose.MouthDrop, MouthZ);
                view.Mouth.transform.localScale = new Vector3(pose.MouthSize.x, pose.MouthSize.y, 1f);
            }

            if (panic > 0f)
            {
                float blink = Mathf.PingPong(time * 6f, 1f) * panic;
                _assets.SetColor(view.Body, Color.Lerp(view.Color, Color.white, blink * 0.6f));
            }
        }

        /// <summary>An eye that can close (squashed to a lid line) and widen; its pupil follows the gaze.</summary>
        static void PoseEye(Transform eye, Transform pupil, float x, float open, in FacePose pose, Vector2 gaze)
        {
            float openness = Mathf.Lerp(ClosedEye, 1f, Mathf.Clamp01(open));
            float size = EyeScale * pose.EyeWiden;
            eye.localScale = new Vector3(size, size * openness, size);
            float pupilSize = PupilScale * pose.PupilScale * pose.EyeWiden;
            pupil.localScale = new Vector3(pupilSize, pupilSize * openness, pupilSize);
            pupil.localPosition = new Vector3(x + gaze.x, EyeY + gaze.y * openness, PupilZ);
        }

        View Rent()
        {
            if (_free.Count > 0)
            {
                var pooled = _free.Pop();
                pooled.Root.gameObject.SetActive(true);
                return pooled;
            }

            var root = new GameObject("Target").transform;
            root.SetParent(_root, false);

            var view = new View
            {
                Root = root,
                Body = _assets.CreatePiece(root, "Body", _assets.Sphere, Color.white),
            };

            view.EyeLeft = CreateEye(root, -EyeX);
            view.EyeRight = CreateEye(root, EyeX);
            view.PupilLeft = CreatePupil(root, -EyeX);
            view.PupilRight = CreatePupil(root, EyeX);

            view.Mouth = new GameObject("Mouth").AddComponent<SpriteRenderer>();
            view.Mouth.transform.SetParent(root, false);
            view.Mouth.enabled = false;
            return view;
        }

        Transform CreateEye(Transform root, float x)
        {
            var eye = _assets.CreatePiece(root, "Eye", _assets.Sphere, Color.white).transform;
            eye.localPosition = new Vector3(x, EyeY, EyeZ);
            eye.localScale = Vector3.one * EyeScale;
            return eye;
        }

        Transform CreatePupil(Transform root, float x)
        {
            var pupil = _assets.CreatePiece(root, "Pupil", _assets.Sphere, new Color(0.05f, 0.05f, 0.08f)).transform;
            pupil.localPosition = new Vector3(x, EyeY, PupilZ);
            pupil.localScale = Vector3.one * PupilScale;
            return pupil;
        }

        void Release(View view)
        {
            view.Root.gameObject.SetActive(false);
            _free.Push(view);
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

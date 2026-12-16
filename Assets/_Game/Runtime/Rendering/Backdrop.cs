using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Sky behind the play plane: a soft vertical gradient plus hazy clouds drifting sideways.
    /// Everything here is kept low in contrast and out of focus so it never competes with the bubbles: the gradient is
    /// gentle, and each cloud is a cluster of unlit, feathered puffs tinted towards the sky colour (a cheap stand-in
    /// for depth-of-field blur, with no post-processing).
    /// The gradient is a camera-space canvas at the far plane: the UI shader always ships in builds,
    /// and opaque 3D objects in front hide it through the depth test.
    /// </summary>
    public sealed class Backdrop
    {
        public static readonly Color SkyTop = new Color(0.52f, 0.71f, 0.93f);
        public static readonly Color SkyBottom = new Color(0.74f, 0.86f, 0.96f);

        const float MinDepth = 6f;   // distance of the nearest clouds behind the play plane
        const float MaxDepth = 22f;
        const float CloudHaze = 0.4f;          // how far even the nearest clouds blend into the sky colour
        const float AtmosphereFade = 0.35f;    // extra blend for the farthest clouds
        const float PuffAlpha = 0.55f;         // overlapping puffs build up a denser middle with soft edges
        const float PuffSpriteScale = 1.6f;    // the feathered sprite is mostly edge: draw it larger than the puff
        const int CloudSortingOrder = -75;     // after the sky (-100), before the accolades (-50) and bubbles

        /// <summary>Sky tint at full darkness (Lucifer on screen): a dusky, ominous purple.</summary>
        static readonly Color DarkTint = new Color(0.5f, 0.38f, 0.5f);

        sealed class Cloud
        {
            public Transform Transform;
            public float X;
            public float BaseY;
            public float Speed;
            public float HalfWidth;
            public float Phase;
        }

        readonly Camera _camera;
        readonly Cloud[] _clouds;
        readonly RawImage _sky;
        readonly List<SpriteRenderer> _puffs = new List<SpriteRenderer>();
        readonly List<Color> _puffColors = new List<Color>();
        float _darkness;
        float _targetDarkness;

        public Backdrop(Transform parent, Camera camera, int count = 9)
        {
            _camera = camera;

            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);
            _sky = CreateSkyGradient(root, camera);

            Sprite puff = CreateSoftPuff();
            _clouds = new Cloud[count];
            for (int i = 0; i < count; i++)
            {
                // Spread clouds evenly in depth and height so the sky never looks empty or clumped.
                float depth01 = (i + Random.value) / count;
                float z = Mathf.Lerp(MinDepth, MaxDepth, depth01);
                float halfHeight = VisibleHalfHeight(z);
                float y = Mathf.Lerp(-halfHeight, halfHeight, (i * 0.618f + Random.value * 0.2f) % 1f);

                var cloud = CreateCloud(root, puff, Random.Range(2.2f, 3.6f), depth01, out float halfWidth);
                cloud.localPosition = new Vector3(0f, y, z);

                _clouds[i] = new Cloud
                {
                    Transform = cloud,
                    X = Random.Range(-1f, 1f) * VisibleHalfWidth(z),
                    BaseY = y,
                    // Far clouds move slower: parallax.
                    Speed = Random.Range(0.25f, 0.45f) * Mathf.Lerp(1f, 0.5f, depth01),
                    HalfWidth = halfWidth,
                    Phase = Random.Range(0f, 10f),
                };
            }
        }

        /// <summary>Darkens the sky gradually towards <paramref name="amount"/> (0 = normal, 1 = full tint).</summary>
        public void SetDarkness(float amount) => _targetDarkness = Mathf.Clamp01(amount);

        public void Update(float time, float deltaTime)
        {
            if (!Mathf.Approximately(_darkness, _targetDarkness))
            {
                _darkness = Mathf.MoveTowards(_darkness, _targetDarkness, deltaTime * 1.5f);
                Color tint = Color.Lerp(Color.white, DarkTint, _darkness);
                _sky.color = tint;
                for (int i = 0; i < _puffs.Count; i++) _puffs[i].color = _puffColors[i] * tint;
            }

            foreach (var c in _clouds)
            {
                float z = c.Transform.localPosition.z;
                float limit = VisibleHalfWidth(z) + c.HalfWidth;

                c.X += c.Speed * deltaTime;
                if (c.X > limit) c.X = -limit; // wrap around behind the left edge

                float bob = Mathf.Sin(time * 0.3f + c.Phase) * 0.25f;
                c.Transform.localPosition = new Vector3(c.X, c.BaseY + bob, z);
            }
        }

        float VisibleHalfHeight(float z)
        {
            float distance = z - _camera.transform.position.z;
            return distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        float VisibleHalfWidth(float z) => VisibleHalfHeight(z) * _camera.aspect;

        Transform CreateCloud(Transform parent, Sprite puff, float size, float depth01, out float halfWidth)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(parent, false);

            // Hazy white, closer to the sky colour the farther away it is (aerial perspective).
            Color sky = Color.Lerp(SkyBottom, SkyTop, 0.5f);
            Color color = Color.Lerp(Color.white, sky, CloudHaze + depth01 * AtmosphereFade);
            color.a = PuffAlpha;

            // A flat-bottomed row of puffs, bigger in the middle, with a couple of puffs on top.
            int puffs = Random.Range(4, 7);
            float spacing = size * 0.42f;
            float start = -(puffs - 1) * spacing * 0.5f;
            halfWidth = -start + size * PuffSpriteScale * 0.5f;

            for (int i = 0; i < puffs; i++)
            {
                float centre01 = puffs == 1 ? 0.5f : (float)i / (puffs - 1);
                float bulge = Mathf.Sin(centre01 * Mathf.PI); // 0 at the ends, 1 in the middle
                float puffSize = size * Mathf.Lerp(0.55f, 1f, bulge) * Random.Range(0.9f, 1.1f);

                AddPuff(cloud, puff, color, new Vector3(start + i * spacing, puffSize * 0.35f, 0f), puffSize);
            }

            int topPuffs = Random.Range(1, 3);
            for (int i = 0; i < topPuffs; i++)
            {
                float puffSize = size * Random.Range(0.75f, 0.95f);
                float x = Random.Range(-0.35f, 0.35f) * (halfWidth - size);
                AddPuff(cloud, puff, color, new Vector3(x, size * 0.65f, 0f), puffSize);
            }

            return cloud;
        }

        void AddPuff(Transform cloud, Sprite sprite, Color color, Vector3 position, float size)
        {
            var puff = new GameObject("Puff").AddComponent<SpriteRenderer>();
            puff.transform.SetParent(cloud, false);
            puff.transform.localPosition = position;
            puff.transform.localScale = new Vector3(size, size * 0.85f, 1f) * PuffSpriteScale; // slightly squashed
            puff.sprite = sprite;
            puff.color = color;
            puff.sortingOrder = CloudSortingOrder;
            _puffs.Add(puff);
            _puffColors.Add(color);
        }

        /// <summary>White disc with a wide feathered edge: solid only in the middle, so clouds look out of focus.</summary>
        static Sprite CreateSoftPuff()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Soft Puff",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - centre) / centre, dy = (y - centre) / centre;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp01((d - 0.3f) / 0.7f);        // solid core to 30%, then a long fade
                float alpha = 1f - t * t * (3f - 2f * t);            // smoothstep
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            // One sprite unit = the whole texture.
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static RawImage CreateSkyGradient(Transform parent, Camera camera)
        {
            var go = new GameObject("Sky", typeof(Canvas), typeof(RawImage));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.farClipPlane * 0.98f;
            canvas.sortingOrder = -100;

            var image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = CreateGradientTexture();
            return image;
        }

        static Texture2D CreateGradientTexture()
        {
            const int height = 128;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                name = "Sky Gradient",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[height];
            for (int y = 0; y < height; y++)
            {
                float t = y / (height - 1f);
                pixels[y] = Color.Lerp(SkyBottom, SkyTop, t * t * (3f - 2f * t)); // smoothstep
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Sky behind the play plane: a vertical gradient plus fluffy 3D clouds drifting sideways.
    /// Each cloud is a cluster of matte, lit spheres, so it matches the game's toy-like 3D look.
    /// The gradient is a camera-space canvas at the far plane: the UI shader always ships in builds,
    /// and opaque 3D objects in front hide it through the depth test.
    /// </summary>
    public sealed class Backdrop
    {
        public static readonly Color SkyTop = new Color(0.30f, 0.55f, 0.92f);
        public static readonly Color SkyBottom = new Color(0.72f, 0.86f, 0.98f);

        const float MinDepth = 6f;   // distance of the nearest clouds behind the play plane
        const float MaxDepth = 22f;
        const float AtmosphereFade = 0.45f; // how much the farthest clouds blend into the sky colour

        sealed class Cloud
        {
            public Transform Transform;
            public float X;
            public float BaseY;
            public float Speed;
            public float HalfWidth;
            public float Phase;
        }

        /// <summary>Sky tint at full darkness (Lucifer on screen): a dusky, ominous purple.</summary>
        static readonly Color DarkTint = new Color(0.5f, 0.38f, 0.5f);

        readonly Camera _camera;
        readonly Cloud[] _clouds;
        readonly RawImage _sky;
        float _darkness;
        float _targetDarkness;

        public Backdrop(Transform parent, RenderAssets assets, Camera camera, int count = 9)
        {
            _camera = camera;

            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);
            _sky = CreateSkyGradient(root, camera);

            _clouds = new Cloud[count];
            for (int i = 0; i < count; i++)
            {
                // Spread clouds evenly in depth and height so the sky never looks empty or clumped.
                float depth01 = (i + Random.value) / count;
                float z = Mathf.Lerp(MinDepth, MaxDepth, depth01);
                float halfHeight = VisibleHalfHeight(z);
                float y = Mathf.Lerp(-halfHeight, halfHeight, (i * 0.618f + Random.value * 0.2f) % 1f);

                var cloud = CreateCloud(root, assets, Random.Range(2.2f, 3.6f), depth01, out float halfWidth);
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
                _sky.color = Color.Lerp(Color.white, DarkTint, _darkness);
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

        static Transform CreateCloud(Transform parent, RenderAssets assets, float size, float depth01, out float halfWidth)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(parent, false);

            // Distant clouds take on the sky colour (aerial perspective), which also reads as depth.
            Color color = Color.Lerp(Color.white, Color.Lerp(SkyBottom, SkyTop, 0.5f), depth01 * AtmosphereFade);

            // A flat-bottomed row of puffs, bigger in the middle, with a couple of puffs on top.
            int puffs = Random.Range(4, 7);
            float spacing = size * 0.42f;
            float start = -(puffs - 1) * spacing * 0.5f;
            halfWidth = -start + size * 0.5f;

            for (int i = 0; i < puffs; i++)
            {
                float centre01 = puffs == 1 ? 0.5f : (float)i / (puffs - 1);
                float bulge = Mathf.Sin(centre01 * Mathf.PI); // 0 at the ends, 1 in the middle
                float puffSize = size * Mathf.Lerp(0.55f, 1f, bulge) * Random.Range(0.9f, 1.1f);

                AddPuff(cloud, assets, color,
                    new Vector3(start + i * spacing, puffSize * 0.35f, 0f), puffSize);
            }

            int topPuffs = Random.Range(1, 3);
            for (int i = 0; i < topPuffs; i++)
            {
                float puffSize = size * Random.Range(0.75f, 0.95f);
                float x = Random.Range(-0.35f, 0.35f) * (halfWidth - size * 0.5f);
                AddPuff(cloud, assets, color, new Vector3(x, size * 0.65f, -0.1f), puffSize);
            }

            return cloud;
        }

        static void AddPuff(Transform cloud, RenderAssets assets, Color color, Vector3 position, float size)
        {
            var puff = assets.CreatePiece(cloud, "Puff", assets.Sphere, color, smoothness: 0f);
            puff.transform.localPosition = position;
            puff.transform.localScale = new Vector3(size, size * 0.85f, size * 0.8f); // slightly squashed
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

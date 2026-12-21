using System;
using Game.Runtime.Weather;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// The sky behind the play plane, drawn as the weather asks (<see cref="Apply"/>): a vertical gradient, a soft sun,
    /// hazy clouds that drift with the wind and form or dissolve as the cloud cover changes, and an overcast ceiling of
    /// scrolling soft noise for storms.
    /// Everything is kept low in contrast and out of focus so it never competes with the bubbles: each cloud is a
    /// cluster of unlit, feathered puffs tinted towards the sky colour (a cheap stand-in for depth-of-field blur, with
    /// no post-processing), and the sun is a dim glow with no rays.
    /// The gradient is a camera-space canvas at the far plane: the UI shader always ships in builds, and opaque 3D
    /// objects in front hide it through the depth test. A weather change only sets colours, scales and positions:
    /// nothing is allocated or redrawn per frame.
    /// </summary>
    public sealed class Backdrop : IDisposable
    {
        /// <summary>The partly cloudy sky's colours. The camera clears to the bottom one.</summary>
        public static readonly Color SkyTop = new Color(0.52f, 0.71f, 0.93f);
        public static readonly Color SkyBottom = new Color(0.74f, 0.86f, 0.96f);

        const float MinDepth = 6f;   // distance of the nearest clouds behind the play plane
        const float MaxDepth = 22f;
        const float CloudHaze = 0.4f;          // how far even the nearest clouds blend into the sky colour
        const float AtmosphereFade = 0.35f;    // extra blend for the farthest clouds
        const float PuffAlpha = 0.55f;         // overlapping puffs build up a denser middle with soft edges
        const float PuffSpriteScale = 1.6f;    // the feathered sprite is mostly edge: draw it larger than the puff
        const float CoverageFade = 0.15f;      // a cloud fades in over this much cover as the cover rises past its rank
        const float CloudFlash = 0.6f;         // how much a lightning flash lights the clouds, relative to the sky
        const int CloudSortingOrder = -75;     // after the sky (-100), the sun and the ceiling; before the accolades (-50)

        const float SunDepth = 24f;            // behind the farthest clouds, so they pass in front of it
        const float SunSize = 9f;
        const float SunMaxAlpha = 0.5f;        // a dim glow, never glare
        const int SunSortingOrder = -90;

        const int CeilingSortingOrder = -80;
        const float CeilingHeight = 1.15f;     // in visible half-heights: the band reaches a little past the middle

        const float MaxFlash = 0.45f;          // lightning brightens the sky at most this far towards the flash colour

        static readonly Color SunColor = new Color(1f, 0.96f, 0.84f);
        static readonly Color FlashColor = new Color(0.86f, 0.9f, 1f);

        sealed class Cloud
        {
            public Transform Transform;
            public SpriteRenderer[] Puffs;
            public float X;
            public float BaseY;
            public float Z;
            public float Depth01;
            public float Speed;
            public float HalfWidth;
            public float Phase;
            public float Rank;     // the cover (0 to 1) at which the cloud starts to appear
            public bool Visible;
        }

        sealed class CeilingLayer
        {
            public SpriteRenderer Left;
            public SpriteRenderer Right;
            public float Z;
            public float Speed;
            public float Alpha;
            public float Width;
            public float Top;
            public float Offset;
        }

        readonly Camera _camera;
        readonly Texture2D _skyRamp;
        readonly RawImage _skyBottom;
        readonly RawImage _skyTop;
        readonly Sprite _sunSprite;
        readonly SpriteRenderer _sun;
        readonly Sprite _ceilingSprite;
        readonly CeilingLayer[] _ceiling;
        readonly Sprite _puff;
        readonly Cloud[] _clouds;
        float _wind = 1f;
        float _cloudScale = 1f;
        bool _ceilingVisible = true;
        float _layoutAspect;

        // The cloud look last applied: clouds are recoloured only when it changes.
        Color _appliedCloudColor;
        Color _appliedSkyMid;
        float _appliedOpacity = -1f;
        float _appliedCoverage = -1f;
        float _appliedHaze = -1f;

        public Backdrop(Transform parent, Camera camera, int count = 14)
        {
            _camera = camera;
            var view = new SkyView(camera);

            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);

            _skyRamp = WeatherSprites.CreateSkyRamp();
            var sky = CreateSkyCanvas(root, camera);
            _skyBottom = CreateSkyLayer(sky, "Sky Bottom", null);
            _skyTop = CreateSkyLayer(sky, "Sky Top", _skyRamp);
            _skyBottom.color = SkyBottom;
            _skyTop.color = SkyTop;

            _sunSprite = WeatherSprites.CreateSun();
            _sun = WeatherSprites.CreateRenderer(root, "Sun", _sunSprite, SunSortingOrder);
            _sun.transform.localScale = new Vector3(SunSize, SunSize, 1f);
            _sun.enabled = false;

            _ceilingSprite = WeatherSprites.CreateCeiling();
            _ceiling = new[]
            {
                CreateCeilingLayer(root, z: 19f, speed: 0.22f, alpha: 1f, flip: false),
                CreateCeilingLayer(root, z: 12f, speed: 0.38f, alpha: 0.7f, flip: true),
            };
            SetCeilingVisible(false);

            // Clouds join the sky in a shuffled order as the cover rises, so a light cover is spread over depth and height.
            int[] order = Shuffled(count);
            _puff = CreateSoftPuff();
            _clouds = new Cloud[count];
            for (int i = 0; i < count; i++)
            {
                // Spread clouds evenly in depth and height so the sky never looks empty or clumped.
                float depth01 = (i + Random.value) / count;
                float z = Mathf.Lerp(MinDepth, MaxDepth, depth01);
                float halfHeight = view.HalfHeight(z);
                float y = Mathf.Lerp(-halfHeight, halfHeight, (i * 0.618f + Random.value * 0.2f) % 1f);

                var cloud = CreateCloud(root, _puff, Random.Range(2.2f, 3.6f), out float halfWidth, out var puffs);
                _clouds[i] = new Cloud
                {
                    Transform = cloud,
                    Puffs = puffs,
                    X = Random.Range(-1f, 1f) * view.HalfWidth(z),
                    BaseY = y,
                    Z = z,
                    Depth01 = depth01,
                    // Far clouds move slower: parallax.
                    Speed = Random.Range(0.25f, 0.45f) * Mathf.Lerp(1f, 0.5f, depth01),
                    HalfWidth = halfWidth,
                    Phase = Random.Range(0f, 10f),
                    Rank = order[i] / (float)count * (1f - CoverageFade),
                };
                cloud.localPosition = new Vector3(_clouds[i].X, y, z);
            }

            Layout(view);
        }

        /// <summary>
        /// Shows <paramref name="weather"/> (usually a blend of presets). <paramref name="flash"/> (0 to 1) is a lightning
        /// flash: it brightens the sky and lights the clouds, capped well below white.
        /// </summary>
        public void Apply(WeatherPreset weather, float flash)
        {
            float lit = Mathf.Clamp01(flash) * MaxFlash;
            Color top = Color.Lerp(weather.SkyTop, FlashColor, lit);
            Color bottom = Color.Lerp(weather.SkyBottom, FlashColor, lit);
            _skyTop.color = top;       // UI graphics only rebuild when the colour really changes
            _skyBottom.color = bottom;
            _wind = weather.Wind;

            float sun = Mathf.Clamp01(weather.Sun) * SunMaxAlpha;
            bool sunVisible = sun > 0.003f;
            if (_sun.enabled != sunVisible) _sun.enabled = sunVisible;
            if (sunVisible) _sun.color = new Color(SunColor.r, SunColor.g, SunColor.b, sun);

            float ceiling = Mathf.Clamp01(weather.Ceiling);
            bool ceilingVisible = ceiling > 0.003f;
            if (ceilingVisible != _ceilingVisible) SetCeilingVisible(ceilingVisible);
            if (ceilingVisible)
            {
                Color tint = Color.Lerp(weather.CeilingColor, FlashColor, lit * CloudFlash);
                for (int i = 0; i < _ceiling.Length; i++)
                {
                    tint.a = ceiling * _ceiling[i].Alpha;
                    _ceiling[i].Left.color = tint;
                    _ceiling[i].Right.color = tint;
                }
            }

            ApplyClouds(weather, Color.Lerp(bottom, top, 0.5f), Color.Lerp(weather.CloudColor, FlashColor, lit * CloudFlash));
        }

        /// <summary>Moves the clouds, the sun and the ceiling. Scaled time: everything holds still while paused.</summary>
        public void Update(float time, float deltaTime)
        {
            var view = new SkyView(_camera);
            if (!Mathf.Approximately(view.Aspect, _layoutAspect)) Layout(view);

            for (int i = 0; i < _clouds.Length; i++)
            {
                var c = _clouds[i];
                float limit = view.HalfWidth(c.Z) + c.HalfWidth * _cloudScale;

                c.X += c.Speed * _wind * deltaTime;
                if (c.X > limit) c.X = -limit; // wrap around behind the left edge

                float bob = Mathf.Sin(time * 0.3f + c.Phase) * 0.25f;
                c.Transform.localPosition = new Vector3(c.X, c.BaseY + bob, c.Z);
            }

            if (_sun.enabled)
            {
                // A very slow drift across the upper left of the sky.
                float halfWidth = view.HalfWidth(SunDepth), halfHeight = view.HalfHeight(SunDepth);
                _sun.transform.localPosition = new Vector3(
                    halfWidth * (-0.32f + 0.12f * Mathf.Sin(time * 0.011f)),
                    halfHeight * (0.56f + 0.04f * Mathf.Sin(time * 0.017f + 1f)),
                    SunDepth);
            }

            if (_ceilingVisible)
            {
                for (int i = 0; i < _ceiling.Length; i++)
                {
                    var layer = _ceiling[i];
                    layer.Offset += layer.Speed * _wind * deltaTime;
                    if (layer.Offset >= layer.Width * 0.5f) layer.Offset -= layer.Width;
                    PlaceCeiling(layer);
                }
            }
        }

        public void Dispose()
        {
            Object.Destroy(_skyRamp);
            WeatherSprites.Destroy(_sunSprite);
            WeatherSprites.Destroy(_ceilingSprite);
            WeatherSprites.Destroy(_puff);
        }

        void ApplyClouds(WeatherPreset weather, Color skyMid, Color cloudColor)
        {
            if (!Mathf.Approximately(weather.CloudScale, _cloudScale))
            {
                _cloudScale = weather.CloudScale;
                var scale = new Vector3(_cloudScale, _cloudScale, 1f);
                for (int i = 0; i < _clouds.Length; i++) _clouds[i].Transform.localScale = scale;
            }

            if (cloudColor == _appliedCloudColor && skyMid == _appliedSkyMid && weather.CloudOpacity == _appliedOpacity &&
                weather.Coverage == _appliedCoverage && weather.Haze == _appliedHaze)
                return; // a steady weather: nothing to recolour
            _appliedCloudColor = cloudColor;
            _appliedSkyMid = skyMid;
            _appliedOpacity = weather.CloudOpacity;
            _appliedCoverage = weather.Coverage;
            _appliedHaze = weather.Haze;

            float alpha = Mathf.Clamp01(PuffAlpha * weather.CloudOpacity);
            for (int i = 0; i < _clouds.Length; i++)
            {
                var c = _clouds[i];
                float shown = Mathf.Clamp01((weather.Coverage - c.Rank) / CoverageFade);
                bool visible = shown > 0.003f;
                if (visible != c.Visible)
                {
                    c.Visible = visible;
                    for (int p = 0; p < c.Puffs.Length; p++) c.Puffs[p].enabled = visible;
                }
                if (!visible) continue;

                // Hazy, closer to the sky colour the farther away it is (aerial perspective).
                Color color = Color.Lerp(cloudColor, skyMid, (CloudHaze + c.Depth01 * AtmosphereFade) * weather.Haze);
                color.a = alpha * shown;
                for (int p = 0; p < c.Puffs.Length; p++) c.Puffs[p].color = color;
            }
        }

        void Layout(SkyView view)
        {
            _layoutAspect = view.Aspect;
            float spriteHeight = _ceilingSprite.bounds.size.y;
            for (int i = 0; i < _ceiling.Length; i++)
            {
                var layer = _ceiling[i];
                float halfWidth = view.HalfWidth(layer.Z), halfHeight = view.HalfHeight(layer.Z);
                layer.Width = halfWidth * 2.3f; // two tiles always cover the view while they scroll
                layer.Top = halfHeight * 1.04f;
                var scale = new Vector3(layer.Width, halfHeight * CeilingHeight / spriteHeight, 1f);
                layer.Left.transform.localScale = scale;
                layer.Right.transform.localScale = scale;
                PlaceCeiling(layer);
            }
        }

        static void PlaceCeiling(CeilingLayer layer)
        {
            // The texture tiles left to right: two copies side by side, wrapping by one width.
            layer.Left.transform.localPosition = new Vector3(layer.Offset - layer.Width * 0.5f, layer.Top, layer.Z);
            layer.Right.transform.localPosition = new Vector3(layer.Offset + layer.Width * 0.5f, layer.Top, layer.Z);
        }

        CeilingLayer CreateCeilingLayer(Transform parent, float z, float speed, float alpha, bool flip)
        {
            var layer = new CeilingLayer
            {
                Left = WeatherSprites.CreateRenderer(parent, "Storm Ceiling", _ceilingSprite, CeilingSortingOrder),
                Right = WeatherSprites.CreateRenderer(parent, "Storm Ceiling", _ceilingSprite, CeilingSortingOrder),
                Z = z,
                Speed = speed,
                Alpha = alpha,
                Offset = Random.Range(-0.5f, 0.5f),
            };
            layer.Left.flipX = flip;
            layer.Right.flipX = flip;
            return layer;
        }

        void SetCeilingVisible(bool visible)
        {
            _ceilingVisible = visible;
            for (int i = 0; i < _ceiling.Length; i++)
            {
                _ceiling[i].Left.enabled = visible;
                _ceiling[i].Right.enabled = visible;
            }
        }

        static int[] Shuffled(int count)
        {
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        }

        static Transform CreateCloud(Transform parent, Sprite puff, float size, out float halfWidth, out SpriteRenderer[] renderers)
        {
            var cloud = new GameObject("Cloud").transform;
            cloud.SetParent(parent, false);

            // A flat-bottomed row of puffs, bigger in the middle, with a couple of puffs on top.
            int puffs = Random.Range(4, 7);
            int topPuffs = Random.Range(1, 3);
            renderers = new SpriteRenderer[puffs + topPuffs];
            float spacing = size * 0.42f;
            float start = -(puffs - 1) * spacing * 0.5f;
            halfWidth = -start + size * PuffSpriteScale * 0.5f;

            for (int i = 0; i < puffs; i++)
            {
                float centre01 = puffs == 1 ? 0.5f : (float)i / (puffs - 1);
                float bulge = Mathf.Sin(centre01 * Mathf.PI); // 0 at the ends, 1 in the middle
                float puffSize = size * Mathf.Lerp(0.55f, 1f, bulge) * Random.Range(0.9f, 1.1f);
                renderers[i] = AddPuff(cloud, puff, new Vector3(start + i * spacing, puffSize * 0.35f, 0f), puffSize);
            }

            for (int i = 0; i < topPuffs; i++)
            {
                float puffSize = size * Random.Range(0.75f, 0.95f);
                float x = Random.Range(-0.35f, 0.35f) * (halfWidth - size);
                renderers[puffs + i] = AddPuff(cloud, puff, new Vector3(x, size * 0.65f, 0f), puffSize);
            }

            return cloud;
        }

        static SpriteRenderer AddPuff(Transform cloud, Sprite sprite, Vector3 position, float size)
        {
            var puff = WeatherSprites.CreateRenderer(cloud, "Puff", sprite, CloudSortingOrder);
            puff.transform.localPosition = position;
            puff.transform.localScale = new Vector3(size, size * 0.85f, 1f) * PuffSpriteScale; // slightly squashed
            puff.enabled = false; // shown once the weather's cover reaches the cloud
            return puff;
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

        static Transform CreateSkyCanvas(Transform parent, Camera camera)
        {
            var go = new GameObject("Sky", typeof(Canvas));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.farClipPlane * 0.98f;
            canvas.sortingOrder = -100;
            return go.transform;
        }

        /// <summary>A full-screen layer of the sky: a plain colour, or a texture tinted by its colour.</summary>
        static RawImage CreateSkyLayer(Transform canvas, string name, Texture texture)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = go.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture; // null: plain white, tinted by the colour
            return image;
        }
    }
}

using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>Big, dim spheres drifting far behind the play plane: cheap depth and parallax.</summary>
    public sealed class Backdrop
    {
        sealed class Bubble
        {
            public Transform Transform;
            public Vector3 Home;
            public float Speed;
            public float Phase;
        }

        readonly Bubble[] _bubbles;

        public Backdrop(Transform parent, RenderAssets assets, int count = 10)
        {
            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);

            _bubbles = new Bubble[count];
            for (int i = 0; i < count; i++)
            {
                float hue = Random.value;
                var renderer = assets.CreatePiece(root, "Bubble", assets.Sphere, Color.HSVToRGB(hue, 0.35f, 0.3f));
                var t = renderer.transform;
                t.localPosition = new Vector3(Random.Range(-8f, 8f), Random.Range(-12f, 12f), Random.Range(6f, 16f));
                t.localScale = Vector3.one * Random.Range(2f, 6f);

                _bubbles[i] = new Bubble
                {
                    Transform = t,
                    Home = t.localPosition,
                    Speed = Random.Range(0.15f, 0.4f),
                    Phase = Random.Range(0f, 10f),
                };
            }
        }

        public void Update(float time)
        {
            foreach (var b in _bubbles)
            {
                float a = time * b.Speed + b.Phase;
                b.Transform.localPosition = b.Home + new Vector3(Mathf.Sin(a) * 0.6f, Mathf.Cos(a * 0.7f) * 0.8f, 0f);
            }
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Shared meshes + one lit material for all 3D visuals. Colors are set per renderer with a
    /// MaterialPropertyBlock, so the whole game uses a single material asset.
    /// </summary>
    public sealed class RenderAssets : IDisposable
    {
        /// <summary>Resources path of the lit material; the asset is created by the editor setup.</summary>
        public const string LitMaterialResourcePath = "Materials/GameLit";

        readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        readonly int _colorId = Shader.PropertyToID("_Color");
        readonly bool _ownsMaterial;

        public RenderAssets()
        {
            Sphere = GetPrimitiveMesh(PrimitiveType.Sphere);
            Cube = GetPrimitiveMesh(PrimitiveType.Cube);

            // Loading a material asset (rather than Shader.Find) guarantees the shader ships in mobile builds.
            Lit = Resources.Load<Material>(LitMaterialResourcePath);
            if (Lit == null)
            {
                Debug.LogWarning($"[Game] Missing Resources/{LitMaterialResourcePath}; using a runtime material (Editor only).");
                Lit = new Material(Shader.Find("Standard"));
                _ownsMaterial = true;
            }
        }

        public Mesh Sphere { get; }
        public Mesh Cube { get; }
        public Material Lit { get; }

        public MeshRenderer CreatePiece(Transform parent, string name, Mesh mesh, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Lit;
            renderer.shadowCastingMode = ShadowCastingMode.Off; // cheap on mobile
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            SetColor(renderer, color);
            return renderer;
        }

        public void SetColor(Renderer renderer, Color color)
        {
            _block.SetColor(_colorId, color);
            renderer.SetPropertyBlock(_block);
        }

        public void Dispose()
        {
            if (_ownsMaterial && Lit != null) Object.Destroy(Lit);
        }

        static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            go.SetActive(false);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return mesh;
        }
    }
}

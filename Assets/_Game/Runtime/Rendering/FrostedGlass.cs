using System;
using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Blurred snapshot of the 3D scene for the pause overlay ("frosted glass").
    /// Renders the camera once, then blurs by repeatedly halving the image with bilinear filtering and scaling it
    /// back up. No custom shader, so it looks the same on every Android and iOS GPU, and it costs nothing per
    /// frame while paused because the snapshot is static.
    /// </summary>
    public sealed class FrostedGlass : IDisposable
    {
        const int DownsampleSteps = 3; // from half resolution down to 1/16 of the screen: a soft, readable blur
        const int UpsampleSteps = 2;   // scaling back up in steps hides the blocky look of the tiny image

        RenderTexture _result;

        public Texture Capture(Camera camera)
        {
            int width = Mathf.Max(1, Screen.width / 2);
            int height = Mathf.Max(1, Screen.height / 2);

            var image = RenderTexture.GetTemporary(width, height, 24);
            var previousTarget = camera.targetTexture;
            camera.targetTexture = image;
            camera.Render();
            camera.targetTexture = previousTarget;

            for (int i = 0; i < DownsampleSteps; i++)
            {
                width = Mathf.Max(1, width / 2);
                height = Mathf.Max(1, height / 2);
                image = Resample(image, width, height);
            }

            for (int i = 0; i < UpsampleSteps; i++)
            {
                width *= 2;
                height *= 2;
                image = Resample(image, width, height);
            }

            if (_result == null || _result.width != width || _result.height != height)
            {
                ReleaseResult();
                _result = new RenderTexture(width, height, 0)
                {
                    name = "Frosted Glass",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            image.filterMode = FilterMode.Bilinear;
            Graphics.Blit(image, _result);
            RenderTexture.ReleaseTemporary(image);
            return _result;
        }

        public void Dispose() => ReleaseResult();

        static RenderTexture Resample(RenderTexture source, int width, int height)
        {
            source.filterMode = FilterMode.Bilinear;
            var target = RenderTexture.GetTemporary(width, height, 0);
            Graphics.Blit(source, target);
            RenderTexture.ReleaseTemporary(source);
            return target;
        }

        void ReleaseResult()
        {
            if (_result == null) return;
            _result.Release();
            UnityEngine.Object.Destroy(_result);
            _result = null;
        }
    }
}

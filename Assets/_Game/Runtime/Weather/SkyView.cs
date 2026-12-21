using UnityEngine;

namespace Game.Runtime.Weather
{
    /// <summary>
    /// How much of the world the camera shows at a depth behind the play plane, for placing sky and weather pieces.
    /// The camera looks straight down +z from x = y = 0. A value type: build one per frame, it allocates nothing.
    /// </summary>
    public readonly struct SkyView
    {
        readonly float _cameraZ;
        readonly float _tanHalfFov;

        public SkyView(Camera camera)
        {
            _cameraZ = camera.transform.position.z;
            _tanHalfFov = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Aspect = camera.aspect;
        }

        public float Aspect { get; }

        /// <summary>Half the visible height at depth <paramref name="z"/> (world units).</summary>
        public float HalfHeight(float z) => (z - _cameraZ) * _tanHalfFov;

        /// <summary>Half the visible width at depth <paramref name="z"/> (world units).</summary>
        public float HalfWidth(float z) => HalfHeight(z) * Aspect;
    }
}

using UnityEngine;

namespace Game.Runtime.Rendering
{
    /// <summary>
    /// Perspective camera looking at the gameplay plane z = 0, plus screen shake.
    /// Taps are mapped onto that plane, so hit-testing stays exact despite the 3D view.
    /// </summary>
    public sealed class CameraRig
    {
        const float FieldOfView = 40f;

        readonly Vector3 _basePosition;
        float _shakeStrength;
        float _shakeDuration;
        float _shakeTimeLeft;

        public CameraRig(Camera camera, float halfVisibleHeight, Color background)
        {
            Camera = camera;
            camera.orthographic = false;
            camera.fieldOfView = FieldOfView;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;

            float distance = halfVisibleHeight / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = distance + 40f;

            _basePosition = new Vector3(0f, 0f, -distance);
            camera.transform.SetPositionAndRotation(_basePosition, Quaternion.identity);
        }

        public Camera Camera { get; }

        float CurrentStrength => _shakeTimeLeft > 0f ? _shakeStrength * (_shakeTimeLeft / _shakeDuration) : 0f;

        public void Shake(float strength, float duration)
        {
            _shakeStrength = Mathf.Max(CurrentStrength, strength);
            _shakeDuration = _shakeTimeLeft = Mathf.Max(_shakeTimeLeft, duration);
        }

        public void ResetShake()
        {
            _shakeTimeLeft = 0f;
            Camera.transform.position = _basePosition;
        }

        public void Update(float deltaTime)
        {
            if (_shakeTimeLeft <= 0f)
            {
                Camera.transform.position = _basePosition;
                return;
            }

            _shakeTimeLeft -= deltaTime;
            Camera.transform.position = _basePosition + (Vector3)(Random.insideUnitCircle * CurrentStrength);
        }

        /// <summary>Projects a screen point onto the gameplay plane z = 0.</summary>
        public bool TryScreenToPlane(Vector2 screenPosition, out Vector3 world)
        {
            Ray ray = Camera.ScreenPointToRay(screenPosition);
            if (Mathf.Abs(ray.direction.z) < 1e-5f)
            {
                world = default;
                return false;
            }

            float t = -ray.origin.z / ray.direction.z;
            world = ray.origin + ray.direction * t;
            return t > 0f;
        }
    }
}

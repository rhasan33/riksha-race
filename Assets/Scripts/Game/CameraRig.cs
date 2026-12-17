using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// A steep, almost top-down chase camera. The distance adapts to the screen's aspect so
    /// the whole road always fits across a portrait phone.
    /// </summary>
    public sealed class CameraRig
    {
        private const float Pitch = 52f;
        private const float VisibleWidth = 15f;
        private const float LookAhead = 11f;

        private readonly Camera camera;
        private float shake;
        private float time;
        private Vector3 smoothedTarget;

        public CameraRig(Camera camera)
        {
            this.camera = camera;
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 300f;
        }

        public void AddShake(float amount) => shake = Mathf.Clamp01(shake + amount);

        public void Follow(Vector3 target, float dt)
        {
            time += dt;
            shake = Mathf.Max(0f, shake - 1.8f * dt);
            smoothedTarget = smoothedTarget == Vector3.zero
                ? target
                : new Vector3(Mathf.Lerp(smoothedTarget.x, target.x * 0.35f, 1f - Mathf.Exp(-4f * dt)), 0f, target.z);

            var halfH = Mathf.Atan(Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * camera.aspect);
            var distance = Mathf.Max(18f, VisibleWidth * 0.5f / Mathf.Tan(halfH));
            var focus = smoothedTarget + new Vector3(0, 0, LookAhead);
            var rotation = Quaternion.Euler(Pitch, 0, 0);
            var offset = rotation * new Vector3(0, 0, -distance);

            var s = shake * shake * 0.6f;
            var jitter = new Vector3(Mathf.Sin(time * 71f), Mathf.Sin(time * 53f + 1.3f), 0) * s;
            camera.transform.SetPositionAndRotation(focus + offset + jitter, rotation);
        }
    }
}

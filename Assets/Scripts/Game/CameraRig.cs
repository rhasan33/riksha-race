using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// A low racing-game chase camera behind the rickshaw. It trails the rickshaw's lane changes
    /// with a little lag and roll, widens its field of view as speed rises and shakes on hits.
    /// </summary>
    public sealed class CameraRig
    {
        private const float Height = 3.2f;
        private const float Behind = 6.8f;
        private const float LookAhead = 12f;
        private const float LookHeight = 1.0f;
        private const float BaseFov = 58f;
        private const float MaxFovKick = 14f;

        private readonly Camera camera;
        private float shake;
        private float time;
        private float x;
        private float roll;
        private bool started;

        public CameraRig(Camera camera)
        {
            this.camera = camera;
            camera.fieldOfView = BaseFov;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 220f;
        }

        public void AddShake(float amount) => shake = Mathf.Clamp01(shake + amount);

        /// <param name="target">The rickshaw's position on the road.</param>
        /// <param name="speedFraction">0 at start speed, 1 at top speed.</param>
        public void Follow(Vector3 target, float speedFraction, float dt)
        {
            time += dt;
            shake = Mathf.Max(0f, shake - 1.8f * dt);
            if (!started)
            {
                x = target.x;
                started = true;
            }

            var previous = x;
            x = Mathf.Lerp(x, target.x, 1f - Mathf.Exp(-5f * dt));
            var lateral = dt > 0f ? (x - previous) / dt : 0f;
            roll = Mathf.Lerp(roll, -lateral * 1.6f, 1f - Mathf.Exp(-6f * dt));

            var fov = BaseFov + MaxFovKick * Mathf.Clamp01(speedFraction);
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, fov, 1f - Mathf.Exp(-2f * dt));

            // a faint high-frequency rumble at speed, like riding on rough asphalt
            var rumble = 0.012f * speedFraction;
            var s = shake * shake * 0.5f + rumble;
            var jitter = new Vector3(Mathf.Sin(time * 71f), Mathf.Sin(time * 53f + 1.3f), 0) * s;

            var position = new Vector3(x, Height, target.z - Behind) + jitter;
            var lookAt = new Vector3(x * 0.85f, LookHeight, target.z + LookAhead);
            var rotation = Quaternion.LookRotation(lookAt - position) * Quaternion.Euler(0, 0, roll);
            camera.transform.SetPositionAndRotation(position, rotation);
        }

        public void Reset() => started = false;
    }
}

using UnityEngine;

namespace MazeParty.Polarity
{
    internal sealed class PolarityCamera
    {
        public readonly Camera View;
        public float Yaw { get; private set; }
        private float pitch = 4f;
        public float Pitch => pitch;
        private float distance;
        private const float FollowDistance = 3.5f;

        public PolarityCamera(Camera view)
        {
            View = view;
            distance = FollowDistance;
        }

        public void Look(Vector2 delta, float sensitivity)
        {
            Yaw = Mathf.Repeat(Yaw + delta.x * sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -76f, 72f);
        }

        public void Follow(Vector3 feet, int environmentMask, float dt)
        {
            Ray ray = AimRay(feet, Yaw, pitch, environmentMask);
            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 focus = feet + Vector3.up * 1.32f;
            Vector3 offset = ray.origin - focus;
            float safeDistance = offset.magnitude;
            distance = safeDistance < distance ? safeDistance : Mathf.MoveTowards(distance, safeDistance, 9f * dt);
            View.transform.SetPositionAndRotation(focus + offset.normalized * distance, rotation);
        }

        public static Ray AimRay(Vector3 feet, float yaw, float pitch, int environmentMask)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = feet + Vector3.up * 1.32f;
            Vector3 offset = rotation * new Vector3(0.92f, 0f, -FollowDistance);
            offset.y = Mathf.Min(offset.y, 0.20f);
            if (pitch > 0f)
            {
                offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.92f, offset.y,
                    -Mathf.Lerp(FollowDistance, 0.85f, pitch / 72f));
            }
            float safeDistance = Physics.SphereCast(focus, 0.22f, offset.normalized, out RaycastHit hit,
                offset.magnitude, environmentMask, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(0f, hit.distance - 0.035f)
                : offset.magnitude;
            return new Ray(focus + offset.normalized * safeDistance, rotation * Vector3.forward);
        }
    }
}

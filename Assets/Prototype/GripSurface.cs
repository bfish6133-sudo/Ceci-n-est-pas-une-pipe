using UnityEngine;

namespace Pipe.Prototype
{
    public sealed class GripSurface : MonoBehaviour
    {
        public enum Profile { Pad, Bridge, Trunk }

        public readonly struct Contact
        {
            public readonly Vector3 Point;
            public readonly Vector3 Normal;
            public readonly float CameraAngle;

            public Contact(Vector3 point, Vector3 normal, float cameraAngle)
            {
                Point = point;
                Normal = normal;
                CameraAngle = cameraAngle;
            }
        }

        [SerializeField] private Profile profile;
        [SerializeField] private float length;
        [SerializeField] private float radius;
        [SerializeField] private float width;

        private float HalfArc => Mathf.PI * radius;
        public Profile Kind => profile;

        public void Configure(Profile kind, float surfaceLength, float surfaceRadius, float usableWidth)
        {
            profile = kind;
            length = surfaceLength;
            radius = surfaceRadius;
            width = usableWidth;
        }

        public Vector2 Limit(Vector2 coordinate)
        {
            switch (profile)
            {
                case Profile.Bridge:
                    return new Vector2(Mathf.Repeat(coordinate.x, 2f * (length + HalfArc)),
                        Mathf.Clamp(coordinate.y, -width, width));
                case Profile.Trunk:
                    return new Vector2(Mathf.Repeat(coordinate.x, 2f * HalfArc),
                        Mathf.Clamp(coordinate.y, .18f, length - .18f));
                default:
                    return new Vector2(Mathf.Clamp(coordinate.x, -length / 2f, length / 2f),
                        Mathf.Clamp(coordinate.y, -width, width));
            }
        }

        public Contact Sample(Vector2 coordinate)
        {
            Vector2 position = Limit(coordinate);
            Vector3 point;
            Vector3 normal;
            float angle = 0f;

            if (profile == Profile.Bridge)
            {
                SampleBridge(position.x, out point, out normal, out angle);
                point.z = position.y;
            }
            else if (profile == Profile.Trunk)
            {
                float radians = position.x / radius;
                normal = new Vector3(Mathf.Sin(radians), 0f, -Mathf.Cos(radians));
                point = radius * normal + position.y * Vector3.up;
                angle = -radians * Mathf.Rad2Deg;
            }
            else
            {
                point = new Vector3(position.x, 0f, position.y);
                normal = Vector3.up;
            }

            return new Contact(transform.TransformPoint(point), transform.TransformDirection(normal), angle);
        }

        private void SampleBridge(float distance, out Vector3 point, out Vector3 normal, out float roll)
        {
            if (distance <= length)
            {
                point = new Vector3(distance, radius, 0f);
                normal = Vector3.up;
                roll = 0f;
                return;
            }

            distance -= length;
            if (distance <= HalfArc)
            {
                BridgeCorner(length, distance / HalfArc, 0f, out point, out normal, out roll);
                return;
            }

            distance -= HalfArc;
            if (distance <= length)
            {
                point = new Vector3(length - distance, -radius, 0f);
                normal = Vector3.down;
                roll = -180f;
                return;
            }

            BridgeCorner(0f, (distance - length) / HalfArc, 180f, out point, out normal, out roll);
        }

        private void BridgeCorner(float center, float progress, float startAngle,
            out Vector3 point, out Vector3 normal, out float roll)
        {
            float radians = (startAngle + 180f * progress) * Mathf.Deg2Rad;
            normal = new Vector3(Mathf.Sin(radians), Mathf.Cos(radians), 0f);
            point = new Vector3(center, 0f, 0f) + radius * normal;
            roll = -startAngle - 180f * Mathf.SmoothStep(0f, 1f, progress);
        }

        public Vector2 ClosestCoordinate(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            if (profile == Profile.Trunk)
            {
                float polar = Mathf.Atan2(local.x, -local.z);
                return Limit(new Vector2(polar * radius, local.y));
            }

            if (profile == Profile.Pad)
                return Limit(new Vector2(local.x, local.z));

            float across = Mathf.Clamp(local.x, 0f, length);
            float side = local.x - across;
            float distance = local.y >= 0f ? across : length + HalfArc + (length - across);
            if (side > 0f)
                distance = length + Mathf.Atan2(side, local.y) * radius;
            else if (side < 0f)
                distance = 2f * length + HalfArc + Mathf.Atan2(-side, -local.y) * radius;

            return Limit(new Vector2(distance, local.z));
        }
    }
}

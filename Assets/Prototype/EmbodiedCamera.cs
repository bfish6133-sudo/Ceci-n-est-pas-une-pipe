using UnityEngine;

namespace Pipe.Prototype
{
    [RequireComponent(typeof(Camera))]
    public sealed class EmbodiedCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 21f;
        [SerializeField] private float followTime = .14f;

        private Quaternion orientation;
        private Vector3 center;
        private Vector3 followVelocity;

        public Vector3 Right => orientation * Vector3.right;
        public Vector3 Up => orientation * Vector3.up;
        public Vector3 Forward => orientation * Vector3.forward;

        public void SetTarget(Transform value)
        {
            target = value;
            Snap();
        }

        private void Awake() => Snap();

        private void Snap()
        {
            orientation = transform.rotation;
            if (target == null)
                return;
            center = target.position;
            transform.SetPositionAndRotation(center - Forward * distance, orientation);
        }

        public void ApplyTravel(GripSurface.Profile surface, float angle)
        {
            if (surface == GripSurface.Profile.Bridge)
                orientation *= Quaternion.AngleAxis(angle, Vector3.forward);
            else if (surface == GripSurface.Profile.Trunk)
                orientation = Quaternion.AngleAxis(angle, Vector3.up) * orientation;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            center = Vector3.SmoothDamp(center, target.position, ref followVelocity, followTime);
            transform.SetPositionAndRotation(center - Forward * distance, orientation);
        }
    }
}

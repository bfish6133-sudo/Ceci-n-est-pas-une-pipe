using UnityEngine;

namespace Pipe.Prototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class HumanController : MonoBehaviour
    {
        [SerializeField] private float speed = 4.5f;
        [SerializeField] private float jumpSpeed = 5.6f;
        [SerializeField] private LayerMask terrain = 1;

        private CharacterController body;
        private Vector3 velocity;
        private Vector3 lastRight = Vector3.right;

        public bool Grounded { get; private set; }
        public float Radius => Body.radius;
        public float HalfHeight => Body.height * .5f;
        private CharacterController Body => body != null ? body : (body = GetComponent<CharacterController>());

        public bool RoomAt(Vector3 position)
        {
            float radius = Radius - .025f;
            float segment = HalfHeight - Radius;
            return !Physics.CheckCapsule(position - segment * Vector3.up, position + segment * Vector3.up,
                radius, terrain, QueryTriggerInteraction.Ignore);
        }

        public void SetActiveBody(bool active)
        {
            Body.enabled = active;
            velocity = Vector3.zero;
            Grounded = false;
        }

        public void Step(float horizontal, bool jump, float deltaTime, EmbodiedCamera view)
        {
            Vector3 screenRight = Vector3.ProjectOnPlane(view.Right, Vector3.up);
            if (screenRight.sqrMagnitude > .01f)
                lastRight = screenRight.normalized;

            if (Grounded)
                velocity = (jump ? jumpSpeed : -1.5f) * Vector3.up;
            velocity += Physics.gravity * deltaTime;
            CollisionFlags collision = Body.Move((lastRight * (horizontal * speed) + velocity) * deltaTime);
            Grounded = (collision & CollisionFlags.Below) != 0;
            if ((collision & CollisionFlags.Above) != 0 && velocity.y > 0f)
                velocity = Vector3.zero;
        }
    }
}

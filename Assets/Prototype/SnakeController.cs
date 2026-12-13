using UnityEngine;

namespace Pipe.Prototype
{
    public sealed class SnakeController : MonoBehaviour
    {
        [SerializeField] private GripSurface[] surfaces;
        [SerializeField] private Transform[] segments;
        [SerializeField] private float speed = 2.45f;
        [SerializeField] private float reach = .78f;
        [SerializeField] private LayerMask terrain = 1;

        private GripSurface surface;
        private Vector2 coordinate;
        private Vector2 heading = Vector2.right;
        private float horizontalSign = 1f;
        public GripSurface CurrentSurface => surface;

        public void Configure(GripSurface[] availableSurfaces, Transform[] modelSegments)
        {
            surfaces = availableSurfaces;
            segments = modelSegments;
        }

        public bool TryAttach(HumanController human, EmbodiedCamera view)
        {
            GripSurface closest = null;
            Vector2 entry = Vector2.zero;
            float best = reach * reach;
            foreach (GripSurface candidate in surfaces)
            {
                Vector2 location = candidate.ClosestCoordinate(transform.position);
                GripSurface.Contact contact = candidate.Sample(location);
                Vector3 anchor = Anchor(contact, human);
                float squareDistance = (anchor - transform.position).sqrMagnitude;
                if (squareDistance >= best || !Clear(contact, anchor))
                    continue;
                closest = candidate;
                entry = location;
                best = squareDistance;
            }

            if (closest == null)
                return false;

            surface = closest;
            coordinate = entry;
            Vector3 tangent = surface.Sample(entry + Vector2.right * .04f).Point
                - surface.Sample(entry - Vector2.right * .04f).Point;
            horizontalSign = Vector3.Dot(tangent, view.Right) >= 0f ? 1f : -1f;
            heading = new Vector2(horizontalSign, 0f);
            human.SetActiveBody(false);
            Place(human);
            return true;
        }

        public void Detach() => surface = null;

        public void Step(Vector2 input, float deltaTime, HumanController human, EmbodiedCamera view)
        {
            input.x *= horizontalSign;
            if (input.sqrMagnitude == 0f)
                return;

            Vector2 travel = Vector2.ClampMagnitude(input, 1f) * (deltaTime * speed);
            Vector2 next = surface.Limit(coordinate + travel);
            GripSurface.Contact previous = surface.Sample(coordinate);
            GripSurface.Contact contact = surface.Sample(next);
            if ((contact.Point - previous.Point).sqrMagnitude < .00000001f)
                return;

            if (!Clear(contact, Anchor(contact, human)))
            {
                next = surface.Limit(coordinate + new Vector2(travel.x, 0f));
                contact = surface.Sample(next);
                if (!Clear(contact, Anchor(contact, human)))
                {
                    next = surface.Limit(coordinate + new Vector2(0f, travel.y));
                    contact = surface.Sample(next);
                    if (!Clear(contact, Anchor(contact, human)))
                        return;
                }
            }

            Vector3 displacement = contact.Point - previous.Point;
            if (displacement.sqrMagnitude < .00000001f)
                return;
            Vector3 along = (surface.Sample(next + Vector2.right * .035f).Point
                - surface.Sample(next - Vector2.right * .035f).Point).normalized;
            Vector3 across = (surface.Sample(next + Vector2.up * .035f).Point
                - surface.Sample(next - Vector2.up * .035f).Point).normalized;
            heading = new Vector2(Vector3.Dot(displacement, along), Vector3.Dot(displacement, across)).normalized;
            coordinate = next;
            view.ApplyTravel(surface.Kind, Mathf.DeltaAngle(previous.CameraAngle, contact.CameraAngle));
            Place(human);
        }

        private static Vector3 Anchor(GripSurface.Contact contact, HumanController human)
        {
            float support = human.Radius + (human.HalfHeight - human.Radius) * Mathf.Abs(contact.Normal.y);
            return contact.Point + contact.Normal * (support + .095f);
        }

        private bool Clear(GripSurface.Contact contact, Vector3 anchor)
        {
            return !Physics.CheckSphere(contact.Point + contact.Normal * .15f, .10f, terrain,
                       QueryTriggerInteraction.Ignore)
                && !Physics.CheckSphere(anchor, .19f, terrain, QueryTriggerInteraction.Ignore);
        }

        private void Place(HumanController human)
        {
            transform.position = Anchor(surface.Sample(coordinate), human);
            for (int index = 0; index < segments.Length; ++index)
            {
                Vector2 sample = coordinate - heading * (.155f * index);
                GripSurface.Contact contact = surface.Sample(sample);
                segments[index].position = contact.Point + contact.Normal * .145f;
            }
        }
    }
}

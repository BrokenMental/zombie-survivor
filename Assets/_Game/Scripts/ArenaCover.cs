using UnityEngine;

namespace ZombieSurvivor
{
    internal static class ArenaCover
    {
        private static readonly int Mask = LayerMask.GetMask("ArenaCover");
        private const float BodyRadius = .48f;
        private const float Skin = .02f;
        private static readonly Vector3 Feet = Vector3.down * (1f - BodyRadius);
        private static readonly Vector3 Shoulders = Vector3.up * .41f;

        public static bool Blocks(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, Mask, QueryTriggerInteraction.Ignore);

        public static bool Occupies(Vector3 point) =>
            Physics.CheckCapsule(point + Feet, point + Shoulders, BodyRadius, Mask, QueryTriggerInteraction.Ignore);

        public static float StopDistance(Vector3 origin, Vector3 direction, float distance) =>
            Physics.Raycast(origin, direction, out var hit, distance, Mask, QueryTriggerInteraction.Ignore)
                ? hit.distance : float.PositiveInfinity;

        public static bool FindObstacle(Vector3 origin, Vector3 heading, float distance, out RaycastHit hit) =>
            Physics.SphereCast(origin, BodyRadius, heading, out hit, distance, Mask, QueryTriggerInteraction.Ignore);

        public static Vector3 CameraPosition(Vector3 anchor, Vector3 desired)
        {
            Vector3 offset = desired - anchor;
            float distance = offset.magnitude;
            if (distance < .001f) return desired;
            Vector3 direction = offset / distance;
            return Physics.SphereCast(anchor, .25f, direction, out var hit, distance, Mask, QueryTriggerInteraction.Ignore)
                ? anchor + direction * Mathf.Max(0, hit.distance - .12f) : desired;
        }

        public static Vector3 Move(Vector3 origin, Vector3 displacement, Bounds ground)
        {
            Vector3 position = origin;
            for (int pass = 0; pass < 2; pass++)
            {
                float distance = displacement.magnitude;
                if (distance < .0001f) break;
                Vector3 direction = displacement / distance;
                if (!CastBody(position, direction, distance + Skin, out var hit))
                {
                    position += displacement;
                    break;
                }
                float allowed = Mathf.Clamp(hit.distance - Skin, 0, distance);
                position += direction * allowed;
                Vector3 normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
                displacement = Vector3.ProjectOnPlane(direction * (distance - allowed), normal);
            }
            position.x = Mathf.Clamp(position.x, ground.min.x + 1, ground.max.x - 1);
            position.z = Mathf.Clamp(position.z, ground.min.z + 1, ground.max.z - 1);
            return position;
        }

        public static float MoveVertically(Vector3 position, float displacement, float floor, out bool blocked)
        {
            bool rising = displacement > 0;
            float distance = Mathf.Abs(displacement);
            blocked = CastBody(position, rising ? Vector3.up : Vector3.down, distance + Skin, out var hit);
            if (blocked) distance = Mathf.Clamp(hit.distance - Skin, 0, distance);
            float height = position.y + (rising ? distance : -distance);
            if (height > floor) return height;
            blocked = true;
            return floor;
        }

        private static bool CastBody(Vector3 position, Vector3 direction, float distance, out RaycastHit hit) =>
            Physics.CapsuleCast(position + Feet, position + Shoulders, BodyRadius, direction, out hit, distance,
                Mask, QueryTriggerInteraction.Ignore);
    }
}

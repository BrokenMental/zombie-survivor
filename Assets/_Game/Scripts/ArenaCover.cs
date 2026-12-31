using UnityEngine;

namespace ZombieSurvivor
{
    internal static class ArenaCover
    {
        internal static readonly int Mask = LayerMask.GetMask("ArenaCover");
        internal const float BodyRadius = .48f;
        internal const float BodyHeight = 1.85f;
        internal const float BruteRadius = .57f;
        private const float Skin = .02f;
        private const float StepHeight = .34f;
        private static readonly Vector3 Feet = Vector3.down * (1f - BodyRadius);
        private static readonly Vector3 Shoulders = Vector3.up * .41f;

        public static bool Blocks(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, Mask, QueryTriggerInteraction.Ignore);

        internal static bool Reaches(Vector3 from, Vector3 to, Transform target) =>
            !Physics.Linecast(from, to, out var hit, Mask, QueryTriggerInteraction.Ignore) || hit.transform == target;

        internal static bool OccludesActor(Vector3 from, Vector3 point, float radius)
        {
            Vector3 across = Vector3.Cross(Vector3.up, point - from).normalized * radius;
            return Hidden(point + Vector3.up * .76f) && Hidden(point - Vector3.up * .82f)
                && Hidden(point + across + Vector3.up * .42f) && Hidden(point - across + Vector3.up * .42f)
                && Hidden(point + across - Vector3.up * .34f) && Hidden(point - across - Vector3.up * .34f)
                && Hidden(point);

            bool Hidden(Vector3 sample)
            {
                if (!Physics.Linecast(from, sample, out var hit, Mask, QueryTriggerInteraction.Ignore)) return false;
                if (hit.collider.TryGetComponent(out Renderer cover) && (!cover.enabled || cover.forceRenderingOff)) return false;
                // Thin panes and rails cannot safely hide the silhouette.
                if (hit.collider is BoxCollider box)
                {
                    Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                    if (Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) < .15f) return false;
                }
                return true;
            }
        }

        internal static float IndoorFloorNear(Vector3 street)
        {
            var ray = new Ray(street + Vector3.up * .23f, Vector3.down);
            return Physics.Raycast(ray, out var hit, .27f, Mask, QueryTriggerInteraction.Ignore) && hit.normal.y > .8f
                ? Mathf.Max(street.y, hit.point.y) : street.y;
        }

        public static bool Occupies(Vector3 point) =>
            Physics.CheckCapsule(point + Feet, point + Shoulders, BodyRadius, Mask, QueryTriggerInteraction.Ignore);

        internal static bool CanTraverse(Vector3 from, Vector3 to)
        {
            if (Occupies(to)) return false;
            Vector3 movement = to - from;
            float distance = movement.magnitude;
            return distance < .001f || !CastBody(from, movement / distance, distance, out _);
        }

        internal static bool CanVault(Vector3 from, Vector3 to)
        {
            const float radius = .34f;
            Vector3 bottom = Vector3.down * .09f;
            Vector3 top = Vector3.up * .08f;
            if (Physics.CheckCapsule(to + bottom, to + top, radius, Mask, QueryTriggerInteraction.Ignore)) return false;
            Vector3 offset = to - from;
            float distance = offset.magnitude;
            return distance < .001f || !Physics.CapsuleCast(from + bottom, from + top, radius,
                offset / distance, distance, Mask, QueryTriggerInteraction.Ignore);
        }

        // Resolve the actual top of a parapet, a balcony bar or a stair handrail.
        // A second probe below the feet also works on unguarded rock and roof edges.
        internal static bool TryFindLedge(Vector3 position, Vector3 heading, out Vector3 hold, out Vector3 outward)
        {
            hold = outward = default;
            Vector3 foot = position - Vector3.up;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            if (Physics.Raycast(foot + Vector3.up * 1.025f, heading, out var front, 1.18f, Mask, ignore)
                || Physics.Raycast(foot + Vector3.up * .56f, heading, out front, 1.18f, Mask, ignore)
                || Physics.SphereCast(foot + Vector3.up * .76f, .16f, heading, out front, 1.18f, Mask, ignore))
            {
                outward = Vector3.ProjectOnPlane(-front.normal, Vector3.up).normalized;
                if (Vector3.Dot(outward, heading) < .77f) return false;
                Vector3 probe = front.point + outward * .035f;
                probe.y = foot.y + 1.32f;
                // A round, sloping handrail can be thinner than the post below it.
                if (!Physics.Raycast(probe, Vector3.down, out var top, .92f, Mask, ignore)
                    || top.normal.y < .45f)
                {
                    if (!Physics.SphereCast(probe, .045f, Vector3.down, out top, .92f, Mask, ignore)
                        || top.normal.y < .4f) return false;
                }
                hold = top.point + Vector3.up * .025f;
                return true;
            }

            // Cast back towards the supporting face, never across a map boundary.
            Vector3 beyond = foot + heading * 1.04f - Vector3.up * .09f;
            if (!Physics.Raycast(beyond, -heading, out var edge, 1.06f, Mask, ignore)) return false;
            outward = Vector3.ProjectOnPlane(edge.normal, Vector3.up).normalized;
            if (Vector3.Dot(outward, heading) < .77f) return false;
            if (!Physics.Raycast(edge.point - outward * .08f + Vector3.up * .35f, Vector3.down,
                out var lip, .52f, Mask, ignore) || lip.normal.y < .72f) return false;
            hold = edge.point;
            hold.y = lip.point.y + .025f;
            return true;
        }

        // Striking is a short walk at the current height, never a jump down to a lower floor.
        internal static bool SupportsStep(Vector3 root, Collider ground)
        {
            Ray down = new(root - Vector3.up * .83f, Vector3.down);
            return (Physics.Raycast(down, out var hit, .38f, Mask, QueryTriggerInteraction.Ignore)
                    || (ground && ground.Raycast(down, out hit, .38f))) && hit.normal.y >= .75f;
        }

        internal static bool HasDrop(Vector3 position, Collider ground)
        {
            Ray down = new(position + Vector3.up * .12f, Vector3.down);
            return !Physics.Raycast(down, 1.17f, Mask, QueryTriggerInteraction.Ignore)
                && (ground == null || !ground.Raycast(down, out _, 1.17f));
        }

        internal static bool TryFindLowObstacle(Vector3 position, Vector3 heading, out Vector3 near,
            out Vector3 far, out Vector3 hold)
        {
            near = far = hold = default;
            Vector3 foot = position - Vector3.up;
            if (!Physics.Raycast(foot + Vector3.up * .42f, heading, out var front, 1.15f, Mask,
                QueryTriggerInteraction.Ignore) || front.collider is not BoxCollider
                || Vector3.Dot(front.normal, -heading) < .78f) return false;

            var down = new Ray(front.point + heading * .12f + Vector3.up * .81f, Vector3.down);
            if (!front.collider.Raycast(down, out var surface, .84f) || surface.normal.y < .85f
                || surface.point.y - foot.y < .45f || surface.point.y - foot.y > 1.18f) return false;
            var back = new Ray(front.point + heading * 1.42f, -heading);
            if (!front.collider.Raycast(back, out var rear, 1.36f)) return false;

            near = front.point - heading * .64f;
            far = rear.point + heading * .68f;
            near.y = far.y = surface.point.y + .47f;
            hold = surface.point + Vector3.up * .035f;
            return true;
        }

        internal static bool TryVaultLanding(Vector3 candidate, Collider ground, out Vector3 landing)
        {
            landing = default;
            const float range = .95f;
            var ray = new Ray(candidate - Vector3.up * .60f, Vector3.down);
            bool onCover = Physics.Raycast(ray, out var coverHit, range, Mask, QueryTriggerInteraction.Ignore);
            RaycastHit groundHit = default;
            bool onGround = ground != null && ground.Raycast(ray, out groundHit, range);
            if (!onCover && !onGround) return false;
            RaycastHit support = onCover && (!onGround || coverHit.distance < groundHit.distance) ? coverHit : groundHit;
            if (support.normal.y < .75f) return false;
            landing = support.point + Vector3.up * 1.025f;
            return !Occupies(landing);
        }

        public static float StopDistance(Vector3 origin, Vector3 direction, float distance) =>
            Physics.Raycast(origin, direction, out var hit, distance, Mask, QueryTriggerInteraction.Ignore)
                ? hit.distance : float.PositiveInfinity;

        public static bool FindObstacle(Vector3 origin, Vector3 heading, float distance, out RaycastHit hit) =>
            Physics.SphereCast(origin, BodyRadius, heading, out hit, distance, Mask, QueryTriggerInteraction.Ignore);

        public static bool FindNearbyWall(Vector3 position, Vector3 preferredDirection, float maxDistance,
            out Vector3 wallPoint, out Vector3 wallNormal)
        {
            wallPoint = default;
            wallNormal = default;
            Vector3 chest = position + Vector3.up * .15f;
            Vector3 shoulder = position + Vector3.up * .65f;
            float best = maxDistance;
            bool found = false;
            Vector3 baseDir = preferredDirection.sqrMagnitude > .01f
                ? Vector3.ProjectOnPlane(preferredDirection, Vector3.up).normalized : Vector3.forward;
            for (int i = 0; i < 8; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) * baseDir;
                if (!Physics.Raycast(chest, dir, out var lowHit, best, Mask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(lowHit.normal.y) > .2f) continue;
                if (!Physics.Raycast(shoulder, dir, out var highHit, lowHit.distance + .25f, Mask, QueryTriggerInteraction.Ignore))
                    continue;
                if (Mathf.Abs(highHit.normal.y) > .2f) continue;
                best = lowHit.distance;
                wallPoint = new Vector3(lowHit.point.x, position.y, lowHit.point.z);
                wallNormal = Vector3.ProjectOnPlane(lowHit.normal, Vector3.up).normalized;
                found = wallNormal.sqrMagnitude > .01f;
            }
            return found;
        }

        private static readonly RaycastHit[] CameraHits = new RaycastHit[8];

        public static Vector3 CameraPosition(Vector3 anchor, Vector3 desired, Collider hiddenPanel = null, float radius = .25f)
        {
            Vector3 offset = desired - anchor;
            float distance = offset.magnitude;
            if (distance < .001f) return desired;
            Vector3 direction = offset / distance;
            if (hiddenPanel != null)
            {
                int count = Physics.SphereCastNonAlloc(anchor, radius, direction, CameraHits, distance, Mask, QueryTriggerInteraction.Ignore);
                if (count < CameraHits.Length)
                {
                    float limit = distance;
                    for (int i = 0; i < count; i++)
                        if (CameraHits[i].collider != hiddenPanel)
                            limit = Mathf.Min(limit, Mathf.Max(0f, CameraHits[i].distance - .12f));
                    return anchor + direction * limit;
                }
            }
            return Physics.SphereCast(anchor, radius, direction, out var hit, distance, Mask, QueryTriggerInteraction.Ignore)
                ? anchor + direction * Mathf.Max(0, hit.distance - .12f) : desired;
        }

        public static Vector3 Move(Vector3 origin, Vector3 displacement, Bounds ground, EncounterSession session,
            EnemyController enemy = null, bool companion = false)
        {
            Vector3 position = origin;
            Vector3 min = ground.min + Vector3.one;
            Vector3 max = ground.max - Vector3.one;
            for (int pass = 0; pass < 2; pass++)
            {
                displacement.x = Mathf.Clamp(position.x + displacement.x, min.x, max.x) - position.x;
                displacement.z = Mathf.Clamp(position.z + displacement.z, min.z, max.z) - position.z;
                float distance = displacement.magnitude;
                if (distance < .0001f) break;
                Vector3 direction = displacement / distance;
                bool wallHit = CastBody(position, direction, distance + Skin, out var hit);
                if (wallHit && enemy == null && !companion
                    && (hit.point.y <= position.y - 1f + StepHeight || hit.normal.y > .35f))
                {
                    // On a rail edge the remaining rise can be smaller than the usual step
                    // allowance. Use only the headroom available under the balcony above.
                    float lift = Mathf.Clamp(hit.point.y - (position.y - 1f) + .06f, .10f, StepHeight);
                    if (CastBody(position, Vector3.up, lift + Skin, out var ceiling))
                        lift = Mathf.Max(0f, ceiling.distance - Skin);
                    Vector3 lifted = position + Vector3.up * lift;
                    if (lift > .0001f && !Occupies(lifted))
                    {
                        bool upperHit = CastBody(lifted, direction, distance + Skin, out var upHit);
                        float upStop = upperHit ? upHit.distance : distance + Skin;
                        // A slow frame of movement may itself be shorter than the margin.
                        if (!upperHit || upStop > hit.distance + .015f)
                        {
                            float stepAllowed = Mathf.Clamp(upStop - Skin, 0f, distance);
                            Vector3 stepped = lifted + direction * stepAllowed;
                            float landedY = MoveVertically(stepped, -(lift + .06f), position.y - .04f, out _);
                            position = new Vector3(stepped.x, landedY, stepped.z);
                            displacement = direction * Mathf.Max(0f, distance - stepAllowed);
                            continue;
                        }
                    }
                }
                float stop = wallHit ? hit.distance : distance + Skin;
                Vector3 normal = wallHit ? hit.normal : Vector3.zero;
                if (session != null) session.LimitActorMovement(enemy, position, direction, ref stop, ref normal, companion);
                float allowed = Mathf.Clamp(stop - Skin, 0, distance);
                position += direction * allowed;
                displacement = Vector3.ProjectOnPlane(direction * (distance - allowed), Vector3.ProjectOnPlane(normal, Vector3.up));
            }
            return position;
        }

        internal static void LimitBodySweep(Vector3 position, Vector3 direction, Vector3 other, float combinedRadius,
            ref float distance, ref Vector3 normal)
        {
            if (Mathf.Abs(position.y - other.y) >= BodyHeight) return;
            Vector3 offset = Vector3.ProjectOnPlane(position - other, Vector3.up);
            float forward = -Vector3.Dot(offset, direction);
            if (forward <= 0f) return;
            float clearance = offset.sqrMagnitude - combinedRadius * combinedRadius;
            float discriminant = forward * forward - clearance;
            if (discriminant <= 0f) return;
            float hit = Mathf.Max(0f, forward - Mathf.Sqrt(discriminant));
            if (hit >= distance) return;
            distance = hit;
            normal = offset + direction * hit;
            if (normal.sqrMagnitude < .0001f) normal = -direction;
        }

        internal static bool BodiesOverlap(Vector3 a, Vector3 b, float combinedRadius) =>
            Mathf.Abs(a.y - b.y) < BodyHeight
            && (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z) < combinedRadius * combinedRadius;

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

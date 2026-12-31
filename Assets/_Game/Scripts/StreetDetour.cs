using UnityEngine;

namespace ZombieSurvivor
{
    // Local A* on the current floor. The caller owns stairs and destination selection.
    // Keep scratch space across requests and check the shortcut again using the body capsule.
    internal sealed class StreetDetour
    {
        private const int Radius = 12, Width = Radius * 2 + 1, Center = Width * Radius + Radius;
        private readonly int[] parent = new int[Width * Width];
        private readonly byte[] state = new byte[Width * Width];
        private readonly float[] score = new float[Width * Width];
        private readonly int[] open = new int[Width * Width];
        private static readonly int[] Step = { 1, -1, Width, -Width };

        public bool Find(Vector3 start, Vector3 goal, Bounds area, Collider ground, int budget, out Vector3 turn)
        {
            turn = default;
            goal.y = start.y;
            float initial = Vector3.Distance(start, goal);
            if (initial < 1f) return false;
            System.Array.Clear(state, 0, state.Length);
            int count = 1, best = Center;
            float closest = initial;
            open[0] = Center;
            state[Center] = 1;
            score[Center] = initial;
            int remaining = budget;
            while (count > 0 && remaining-- > 0)
            {
                int slot = 0;
                for (int i = 1; i < count; i++)
                    if (score[open[i]] < score[open[slot]]) slot = i;
                int current = open[slot];
                open[slot] = open[--count];
                state[current] = 2;
                Vector3 point = Position(current);
                float distance = Vector3.Distance(point, goal);
                if (distance < closest) { closest = distance; best = current; }
                if (distance < 1.25f || (distance < initial && current != Center &&
                    Vector3.Distance(start, point) > 5 && ArenaCover.CanTraverse(point, goal)))
                { best = current; break; }
                if (current % Width == 0 || current % Width == Width - 1 ||
                    current < Width || current >= Width * (Width - 1)) continue;
                foreach (int delta in Step)
                {
                    int next = current + delta;
                    if (state[next] == 2) continue;
                    var p = Position(next);
                    float cost = score[current] - distance + 1 + Vector3.Distance(p, goal);
                    if (state[next] == 1 && cost >= score[next]) continue;
                    if (!area.Contains(new Vector3(p.x, area.center.y, p.z)) ||
                        ArenaCover.HasDrop(p, ground) || !ArenaCover.CanTraverse(point, p)) continue;
                    if (state[next] == 0) open[count++] = next;
                    state[next] = 1;
                    parent[next] = current;
                    score[next] = cost;
                }
            }
            // Never direct actors through an unsupported gap when string-pulling.
            for (int k = best; k != Center; k = parent[k])
            {
                var p = Position(k);
                float d = Vector3.Distance(start, p);
                if (d > 6 || !ArenaCover.CanTraverse(start, p)) continue;
                bool floor = true;
                for (float t = 1; t < d; t++)
                    if (ArenaCover.HasDrop(Vector3.Lerp(start, p, t / d), ground)) { floor = false; break; }
                if (floor) { turn = p; return true; }
            }
            return false;

            Vector3 Position(int index) => start + new Vector3(index % Width - Radius, 0, index / Width - Radius);
        }
    }

    public sealed partial class EncounterSession
    {
        private readonly StreetDetour routeSearch = new();
        private int lastActorSearch = -1;

        internal bool RouteActor(Vector3 from, Vector3 goal, out Vector3 turn)
        {
            turn = default;
            if (Time.frameCount == lastActorSearch || Mathf.Abs(goal.y - from.y) > 1.2f) return false;
            lastActorSearch = Time.frameCount;
            return routeSearch.Find(from, goal, GroundBounds, Ground, 30, out turn);
        }
    }
}

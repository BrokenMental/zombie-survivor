using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        internal const float PackInterval = .35f;
        private float nextPackUpdate;
        private readonly List<EnemyController> pursuitGroup = new(24);
        private readonly List<EnemyController> engineListeners = new(64);
        private readonly List<EnemyController> doorAttackers = new(8);

        private void CoordinatePursuit()
        {
            if (activeEnemies.Count < 3 || Time.time < nextPackUpdate) return;
            nextPackUpdate = Time.time + PackInterval;
            Vector3 center = Player.transform.position;
            GatherRoadTargets(center, 10f, pursuitGroup);
            int count = 0;
            float nearest = float.PositiveInfinity;
            EnemyController lead = null;
            Vector3 forward = Vector3.zero;
            foreach (var enemy in pursuitGroup)
            {
                if (!enemy.HasPlayerInSight) continue;
                Vector3 delta = center - enemy.transform.position;
                if (delta.sqrMagnitude > 100f || Mathf.Abs(delta.y) > 1.25f) continue;
                count++;
                if (delta.sqrMagnitude >= nearest) continue;
                nearest = delta.sqrMagnitude;
                lead = enemy;
                forward = Vector3.ProjectOnPlane(delta, Vector3.up).normalized;
            }
            if (count < 3 || forward == Vector3.zero) return;

            // Keep the closest pursuer on a direct path. Send the outermost pair around it.
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            int pairs = count >= 6 ? 2 : 1;
            for (int pair = 0; pair < pairs; pair++)
            {
                int leftIndex = -1, rightIndex = -1;
                float leftEdge = float.PositiveInfinity, rightEdge = float.NegativeInfinity;
                for (int i = 0; i < pursuitGroup.Count; i++)
                {
                    var member = pursuitGroup[i];
                    if (member == null || member == lead || !member.CanFlank) continue;
                    Vector3 offset = member.transform.position - center;
                    if (offset.sqrMagnitude > 100f || Mathf.Abs(offset.y) > 1.25f) continue;
                    float side = Vector3.Dot(offset, right);
                    if (side < leftEdge) { leftEdge = side; leftIndex = i; }
                    if (side >= rightEdge) { rightEdge = side; rightIndex = i; }
                }
                if (leftIndex == rightIndex) break;
                float width = pair == 0 ? 2.35f : 3.6f;
                Vector3 past = forward * (pair == 0 ? .35f : 2.2f);
                pursuitGroup[leftIndex].ApproachSide(past - right * width);
                pursuitGroup[rightIndex].ApproachSide(past + right * width);
                pursuitGroup[leftIndex] = pursuitGroup[rightIndex] = null;
            }
        }

        internal ArenaDistrict.BuildingDoor SearchEntrance(Vector3 from, Vector3 clue)
        {
            if (district == null) return null;
            ArenaDistrict.BuildingDoor best = null;
            float distance = float.PositiveInfinity;
            var doors = district.BuildingDoors;
            for (int i = 0; i < doors.Count; i++)
            {
                var door = doors[i];
                if (!door.LeadsTo(clue) || Mathf.Abs(door.Target.y - from.y) > 1.5f) continue;
                float cost = (door.Target - from).sqrMagnitude;
                if (cost >= distance) continue;
                distance = cost;
                best = door;
            }
            return best;
        }

        private EnemyController warnedAttacker;
        private ArenaDistrict.BuildingDoor warnedDoor;
        private float warnedRamAt;
        private string breachWarning;

        internal void EndRamWarning(EnemyController attacker)
        {
            if (warnedAttacker != attacker) return;
            warnedAttacker = null;
            warnedDoor = null;
            warnedRamAt = 0f;
        }

        internal EnemyController FindRamPartner(EnemyController attacker, ArenaDistrict.BuildingDoor door)
        {
            GatherRoadTargets(door.Target, 2f, doorAttackers);
            foreach (var other in doorAttackers)
            {
                if (other == attacker || !other.ReadyToRam(door)) continue;
                if ((Player.transform.position - door.Target).sqrMagnitude < 144f)
                {
                    warnedAttacker = attacker;
                    warnedDoor = door;
                    warnedRamAt = Time.time + EnemyController.RamWindup;
                    breachWarning = DecoyCount > 0
                        ? $"문 돌파 임박!  {SurvivorInput.Hint("T")} 유인기로 저지"
                        : "문 돌파 임박! 출입구에서 벗어나세요.";
                    Audio?.PlayBreachCue(door.Target);
                }
                return other;
            }
            return null;
        }

        internal bool HasBreachPartner(EnemyController attacker, ArenaDistrict.MovableProp prop)
        {
            if (prop.Entry == null || !prop.CoversDoor || prop.Entry.IsClosed || !attacker.Pressing(prop)) return false;
            GatherRoadTargets(prop.Target, 2f, doorAttackers);
            foreach (var enemy in doorAttackers)
            {
                if (enemy == attacker || !enemy.Pressing(prop)) continue;
                if ((enemy.transform.position.z - prop.Target.z) *
                    (attacker.transform.position.z - prop.Target.z) > 0f) return true;
            }
            return false;
        }
    }
}

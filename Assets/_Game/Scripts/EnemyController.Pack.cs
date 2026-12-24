using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EnemyController
    {
        private Vector3 lastEngine, flankOffset;
        private float lastEngineAt, flankUntil, closeInUntil;
        private ArenaDistrict.BuildingDoor searchEntry;
        private bool sweeping;
        private EnemyController ramPartner;
        private ArenaDistrict.BuildingDoor ramDoor;
        private float ramAt, distractedUntil;
        internal const float RamWindup = 1.4f;

        private void ResetPursuit()
        {
            CancelRam();
            distractedUntil = 0;
            lastEngineAt = float.NegativeInfinity;
            flankUntil = closeInUntil = 0f;
            flankOffset = Vector3.zero;
            searchEntry = null;
            sweeping = false;
        }

        private Vector3 FollowEngine(Vector3 source)
        {
            float interval = Time.time - lastEngineAt;
            Vector3 displacement = Vector3.ProjectOnPlane(source - lastEngine, Vector3.up);
            lastEngineAt = Time.time;
            lastEngine = source;
            if (interval < .1f || interval > .85f || displacement.sqrMagnitude < .25f) return source;
            // Extrapolate only from two audible pulses. Never read the car's live steering or speed.
            Vector3 lead = Vector3.ClampMagnitude(displacement * (.65f / interval), 4.5f);
            Vector3 target = source + lead;
            return ArenaCover.Blocks(source, target) || ArenaCover.Occupies(target) ? source : target;
        }

        internal bool CanFlank => HasPlayerInSight && !inShelter && !IsGrabbingPlayer && !attackPending
            && settings.kind != EnemySettings.EnemyKind.Charger && prepareUntil == 0f
            && Time.time >= stunnedUntil && Time.time >= closeInUntil
            && FlatDistanceSquared(transform.position, lastSeenPlayer) > 6.25f;

        internal void ApproachSide(Vector3 offset)
        {
            Vector3 destination = lastSeenPlayer + offset + intercept;
            if (FlatDistanceSquared(transform.position, destination) < 1.44f)
            {
                closeInUntil = Time.time + 2f;
                flankUntil = 0;
                return;
            }
            if (ArenaCover.Occupies(destination) || ArenaCover.Blocks(transform.position, destination)
                || ArenaCover.Blocks(lastSeenPlayer, destination)) return;
            flankOffset = offset;
            flankUntil = Time.time + EncounterSession.PackInterval;
        }

        private void CancelRam()
        {
            if (ramDoor != null) session.EndRamWarning(this);
            if (ramPartner != null && ramPartner.ramPartner == this)
            {
                session.EndRamWarning(ramPartner);
                ramPartner.ramPartner = null;
                ramPartner.ramDoor = null;
            }
            ramPartner = null;
            ramDoor = null;
        }

        private bool PressingDoor(ArenaDistrict.BuildingDoor door)
        {
            // A later arrival can recruit a recovering partner if it will be ready at impact.
            if (!IsInvestigating || searchEntry != door || door.Inside(transform.position) || !door.IsClosed
                || door.IsMoving || IsGrabbingPlayer || attackPending || Time.time < stunnedUntil
                || Time.time < distractedUntil || Time.time < lookTowardHitUntil || HasPlayerInSight
                || Time.time - attackStarted + RamWindup < settings.attackWindup + settings.attackRecovery) return false;
            Vector3 offset = door.Target - transform.position;
            return offset.sqrMagnitude <= 1.55f * 1.55f && Vector3.Dot(transform.forward, offset.normalized) > .2f
                && ArenaCover.Reaches(transform.position, door.Target, door.ClosedPanel.transform);
        }

        internal bool ReadyToRam(ArenaDistrict.BuildingDoor door) => ramPartner == null && PressingDoor(door);

        private bool BeginRam(ArenaDistrict.BuildingDoor door)
        {
            if (!ReadyToRam(door)) return false;
            var partner = session.FindRamPartner(this, door);
            if (partner == null) return false;
            ramPartner = partner;
            partner.ramPartner = this;
            ramDoor = partner.ramDoor = door;
            ramAt = partner.ramAt = Time.time + RamWindup;
            return true;
        }

        private bool ContinueRam()
        {
            if (ramDoor == null) return false;
            if (ramPartner == null || !PressingDoor(ramDoor) || !ramPartner.PressingDoor(ramDoor))
            {
                CancelRam();
                return false;
            }
            if (Time.time < ramAt)
            {
                SetPose(0f, .42f * (1f - (ramAt - Time.time) / RamWindup));
                return true;
            }
            // Commit both recoveries before either participant can deliver another blow.
            attackStarted = Time.time - settings.attackWindup;
            ramPartner.attackStarted = Time.time - ramPartner.settings.attackWindup;
            int damage = settings.contactDamage + ramPartner.settings.contactDamage + 25;
            session.DamageDoor(ramDoor, damage);
            CancelRam();
            SetPose(0f, .5f);
            return true;
        }

        internal bool Pressing(ArenaDistrict.MovableProp prop)
        {
            if (!alive || !IsInvestigating || searchEntry != prop.Entry || Time.time < stunnedUntil || IsGrabbingPlayer)
                return false;
            Vector3 delta = prop.Target - transform.position;
            return delta.sqrMagnitude < 1.85f * 1.85f && Vector3.Dot(transform.forward, delta.normalized) > .25f
                && ArenaCover.Reaches(transform.position, prop.Target, prop.Transform);
        }

        private Vector3 EntryGoal(Vector3 position)
        {
            Vector3 outward = Vector3.forward * searchEntry.OutsideSign;
            Vector3 door = searchEntry.Target;
            float depth = Vector3.Dot(door - position, outward);
            if (depth < -.5f && Mathf.Abs(position.x - door.x) > .55f) return door + outward * 1.15f;
            if (depth < 1.3f) return door - outward * 1.8f;
            return searchEntry.Inside(heardPosition) ? heardPosition : door - outward * 2.4f;
        }

        private bool SearchRoom(Vector3 position)
        {
            if (sweeping) return false;
            // Do not declare arrival on the other side of a closed door.
            if (Vector3.Dot(searchEntry.Target - position, Vector3.forward * searchEntry.OutsideSign) < 1.3f
                || FlatDistanceSquared(position, EntryGoal(position)) > 1.25f * 1.25f) return true;

            sweeping = true;
            if (settings.blind)
            {
                searchEntry = null;
                return false;
            }
            float side = (ActiveIndex & 1) == 0 ? 1f : -1f;
            for (int i = 0; i < 2; i++, side = -side)
            {
                Vector3 point = position + new Vector3(side * 2.6f, 0, -searchEntry.OutsideSign * 1.35f);
                if (!searchEntry.LeadsTo(point) || ArenaCover.Occupies(point) || ArenaCover.Blocks(position, point)) continue;
                heardPosition = point;
                hasDetour = false;
                heardUntil = Mathf.Min(heardUntil, Time.time + 3f);
                return true;
            }
            heardUntil = 0f;
            searchEntry = null;
            return false;
        }
    }
}

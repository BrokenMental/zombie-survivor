using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static Mesh ThrowingStone()
        {
            var model = new ModelBuilder();
            model.ChippedStone();
            return model.Build("Chipped stone");
        }
    }

    public sealed partial class ArenaDistrict
    {
        internal Transform ThrownStone { get; private set; }

        private void PlaceStones()
        {
            var mesh = KeepDistrict(ArenaModels.ThrowingStone());
            ThrownStone = Place(districtRoot, mesh, Vector3.zero, name: "Thrown stone").transform;
            ThrownStone.gameObject.SetActive(false);
            // Loose fragments beside the traffic cones, separated from the solid rubble.
            foreach (var point in new[] { new Vector3(3.45f,0,8.1f), new Vector3(4.1f,0,7.65f),
                new Vector3(3.05f,0,16.55f), new Vector3(-9.85f,0,-4.8f) })
            {
                Vector3 groundPoint = At(point.x, 0, point.z);
                PlaceLooseSupply(districtRoot, groundPoint - Vector3.up * mesh.bounds.min.y, InventoryItem.Stone, mesh);
            }
        }
    }

    public sealed partial class PlayerController
    {
        private const float ReleaseTime = .29f;
        private bool throwingStone;
        private float throwAge;

        internal bool StartStoneThrow()
        {
            if (!CanStartObstacle || IsTripping || IsProne || arena.Driving || arena.Weapons.Supply?.Reloading == true)
                return false;
            PrepareObstaclePose(TravelFacing);
            arena.BeginHoldStone();
            throwAge = 0;
            throwingStone = true;
            return true;
        }

        private static Vector3 ThrowHand(float t)
        {
            Vector3 guard = new(.21f, .05f, .26f);
            Vector3 windup = new(.36f, .51f, -.14f);
            Vector3 release = new(.18f, .40f, .55f);
            Vector3 follow = new(-.05f, .03f, .39f);
            Vector3 point = Vector3.Lerp(guard, windup, Phase(t, 0f, .17f));
            float swing = Phase(t, .17f, ReleaseTime);
            point = Vector3.Lerp(point, release, swing) + Vector3.up * (.19f * Mathf.Sin(swing * Mathf.PI));
            point = Vector3.Lerp(point, follow, Phase(t, ReleaseTime, .41f));
            return Vector3.Lerp(point, guard, Phase(t, .41f, .59f));
        }

        private void UpdateStoneThrow(float dt)
        {
            float before = throwAge;
            throwAge += dt;
            if (before < ReleaseTime && throwAge >= ReleaseTime)
                arena.ReleaseStone(BodyVisual.TransformPoint(ThrowHand(ReleaseTime)), TravelFacing);
            else if (throwAge < ReleaseTime)
                arena.HoldStone(BodyVisual.TransformPoint(ThrowHand(throwAge) + new Vector3(0f, .038f, .024f)));
            if (throwAge >= .59f) throwingStone = false;
        }
    }

    public sealed partial class EncounterSession
    {
        private bool stoneFlying;
        private Vector3 stoneVelocity, stoneSource;
        private float stoneAge;
        private const float StoneRadius = .06f;

        private void ThrowStone()
        {
            if (inventory.IndexOf(InventoryItem.Stone) < 0) return;
            if (stoneFlying || !Player.StartStoneThrow())
                ShowInteractionTooltip("동작이 끝나면 돌을 던질 수 있습니다.");
        }

        internal void BeginHoldStone()
        {
            district.ThrownStone.rotation = Player.BodyVisual.rotation;
        }

        internal void HoldStone(Vector3 point)
        {
            Transform stone = district.ThrownStone;
            stone.position = point;
            if (!stone.gameObject.activeSelf) stone.gameObject.SetActive(true);
        }

        internal void ReleaseStone(Vector3 point, Vector3 direction)
        {
            // Consume only at release. An interrupted windup leaves the stone in the bag.
            int slot = inventory.IndexOf(InventoryItem.Stone);
            if (slot < 0) return;
            inventory.ConsumeAt(slot);
            stoneSource = Player.transform.position;
            stoneAge = 0f;
            stoneVelocity = direction * 9f + Vector3.up * 1.8f;
            stoneFlying = true;
            Vector3 origin = stoneSource + Vector3.up * .33f;
            HoldStone(origin);
            MoveStone(point - origin);
        }

        private void FlyStone(float dt)
        {
            const float gravity = 9.81f;
            while (stoneFlying && dt > 0f)
            {
                float step = Mathf.Min(dt, 1f / 60f);
                dt -= step;
                stoneAge += step;
                Vector3 travel = stoneVelocity * step - Vector3.up * (.5f * gravity * step * step);
                stoneVelocity.y -= gravity * step;
                district.ThrownStone.Rotate(520f * step, 160f * step, 0f);
                MoveStone(travel);
                if (stoneAge >= 4f) ResetStone();
            }
        }

        private void MoveStone(Vector3 travel)
        {
            float length = travel.magnitude;
            if (length < .00001f) return;
            Vector3 dir = travel / length;
            Transform stone = district.ThrownStone;
            Ray ray = new(stone.position, dir);
            float nearest = Physics.SphereCast(ray, StoneRadius, out var hit, length, ArenaCover.Mask,
                QueryTriggerInteraction.Ignore) ? hit.distance : float.PositiveInfinity;
            if (Ground && Ground.Raycast(ray, out var ground, length)) nearest = Mathf.Min(nearest, ground.distance);
            EnemyController target = null;
            foreach (var enemy in activeEnemies)
            {
                if (enemy.Health.IsDead) continue;
                float distance = Projectile.HitDistance(enemy.transform.position - ray.origin, dir);
                if (distance > length || distance >= nearest) continue;
                nearest = distance;
                target = enemy;
            }
            stone.position = ray.GetPoint(Mathf.Min(nearest, length));
            if (nearest > length) return;
            Vector3 impact = stone.position;
            ResetStone();
            if (target) target.TakeHit(6, stoneSource, .18f, dir);
            Audio.PlayImpact(impact, melee: true);
            EmitNoise(impact, 12f);
        }

        internal void CancelHeldStone()
        {
            if (!stoneFlying) ResetStone();
        }

        private void ResetStone()
        {
            stoneFlying = false;
            if (district && district.ThrownStone) district.ThrownStone.gameObject.SetActive(false);
        }
    }
}

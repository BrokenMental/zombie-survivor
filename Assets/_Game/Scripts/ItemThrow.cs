using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    // A selection is not removed until the traveler's hand opens.
    internal readonly struct ThrowSelection
    {
        internal readonly InventoryItem? Item;
        internal readonly WeaponSettings Weapon;
        internal readonly int Slot;
        private readonly WeaponSettings.WeaponModel model;
        internal readonly string Name;

        internal ThrowSelection(InventoryItem item, int slot = -1)
        {
            Item = item;
            Weapon = null;
            model = default;
            Slot = slot;
            Name = SurvivorInventory.Name(item);
        }

        internal ThrowSelection(WeaponController weapons, int slot)
        {
            Item = null;
            Weapon = weapons.WeaponAt(slot);
            model = weapons.ModelFor(Weapon);
            Slot = slot;
            Name = Weapon.campaignReward ? Weapon.displayName : WeaponController.WeaponName(model);
        }

        internal static ThrowSelection Light => new("손전등");
        private ThrowSelection(string label) { Name = label; model = default; Item = null; Weapon = null; Slot = -1; }

        internal bool Strenuous => Item is InventoryItem.Fuel or InventoryItem.RepairKit;
        internal bool Bulky => Strenuous || (Weapon && model != WeaponSettings.WeaponModel.Pistol) ||
            Item is InventoryItem.Bag or InventoryItem.Outfit or InventoryItem.TraumaKit or InventoryItem.Medkit;
        internal bool Soft => Item is InventoryItem.Cloth or InventoryItem.Brochure or InventoryItem.Outfit
            or InventoryItem.Cap or InventoryItem.Snack or InventoryItem.Bag;
        internal int Damage => Soft ? 0 : Weapon ? 9 : Item == InventoryItem.Stone ? 6 : Bulky ? 5 : 2;
        internal float Noise => Soft ? 4f : Bulky ? 16f : Item == InventoryItem.Stone ? 12f : 8f;
    }

    public sealed partial class ArenaDistrict
    {
        private readonly Dictionary<InventoryItem, Mesh> throwMeshes = new();
        private readonly List<PickableItem> drops = new();
        private readonly Stack<MeshFilter> spareDrops = new();
        internal MeshFilter ThrowVisual { get; private set; }

        internal Mesh SupplyModel(InventoryItem item)
        {
            if (throwMeshes.TryGetValue(item, out Mesh mesh)) return mesh;
            mesh = item switch
            {
                InventoryItem.Battery => batteryMesh,
                InventoryItem.Medkit => medkitMesh,
                InventoryItem.Decoy => decoyMesh,
                InventoryItem.Water => KeepDistrict(ArenaModels.WaterBottle()),
                InventoryItem.Snack => KeepDistrict(ArenaModels.SnackBar()),
                InventoryItem.Fuel => KeepDistrict(ArenaModels.FuelCan()),
                InventoryItem.RepairKit => KeepDistrict(ArenaModels.RepairKit()),
                InventoryItem.Stone => KeepDistrict(ArenaModels.ThrowingStone()),
                _ => KeepDistrict(ArenaModels.HotelLoot(item))
            };
            throwMeshes[item] = mesh;
            return mesh;
        }

        private void ClearDrops()
        {
            foreach (var drop in drops)
            {
                pickables.Remove(drop);
                drop.SetState(false, false);
                spareDrops.Push(drop.Visual);
            }
            drops.Clear();
        }

        internal void DropItem(Vector3 floor, string label, System.Func<EncounterSession, bool> collect)
        {
            var mesh = ThrowVisual.sharedMesh;
            var filter = spareDrops.Count > 0 ? spareDrops.Pop()
                : Place(districtRoot, mesh, floor, name: "Dropped item").GetComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var t = filter.transform;
            t.localScale = ThrowVisual.transform.localScale;
            var bounds = mesh.bounds;
            // Rest the broad face on the ground, including long guns with off-centre pivots.
            Vector3 ext = bounds.extents;
            float tilt = ext.x < ext.y && ext.x < ext.z ? 90f : 0f;
            float pitch = ext.z < ext.y && ext.z <= ext.x ? 90f : 0f;
            t.rotation = Quaternion.Euler(pitch, 32f, tilt);
            t.position = floor + Vector3.up * (.012f + Mathf.Min(ext.x, ext.y, ext.z) * t.localScale.x)
                - t.TransformVector(bounds.center);
            PickableItem pickup = null;
            pickup = new PickableItem(label, t, bounds.center, filter, session =>
            {
                if (!collect(session)) return false;
                pickables.Remove(pickup);
                drops.Remove(pickup);
                spareDrops.Push(filter);
                return true;
            });
            drops.Add(pickup);
            pickables.Add(pickup);
        }
    }

    public sealed partial class PlayerController
    {
        private bool twoHandThrow, strenuousThrow;
        private float handSpan;
        private float ReleaseTime => strenuousThrow ? 1.12f : twoHandThrow ? .57f : .29f;
        private float FinishTime => ReleaseTime + (strenuousThrow ? .52f : .30f);
        private Vector2 ThrowGrasp => new Vector2(1f, twoHandThrow ? 1f : 0f) *
            (.84f - .8f * Phase(throwAge, ReleaseTime - .035f, ReleaseTime + .045f));

        // Squat, try to lift, settle back under the load, then drive up with both legs.
        internal float ThrowBend
        {
            get
            {
                if (!throwingItem || !twoHandThrow) return 0;
                float t = throwAge;
                if (!strenuousThrow)
                    return .51f * Phase(t, 0, .31f) * (1f - Phase(t, .32f, .58f));
                float squat = .94f * Phase(t, 0, .29f) * (1f - Phase(t, .82f, 1.12f));
                float heave = Phase(t, .30f, .50f) * (1f - Phase(t, .51f, .72f));
                float catchBalance = Phase(t, 1.12f, 1.29f) * (1f - Phase(t, 1.29f, FinishTime));
                return squat - .41f * heave + .39f * catchBalance;
            }
        }

        private Vector3 CarryCenter(float t)
        {
            float push = Phase(t, ReleaseTime - (strenuousThrow ? .32f : .23f), ReleaseTime);
            float settle = Phase(t, ReleaseTime, FinishTime);
            float strain = strenuousThrow ? Phase(t, .27f, .4f) * (1f - Phase(t, .76f, .91f)) : 0f;
            Vector3 load = new(0, .15f - .235f * ThrowBend + .008f * strain * Mathf.Sin(43f * t),
                .355f + .09f * ThrowBend);
            Vector3 held = Vector3.Lerp(load, new Vector3(0, .34f, .51f), push);
            return Vector3.Lerp(held, new Vector3(0, -.045f, .24f), settle);
        }

        private void ThrowHands(out Vector3 right, out Vector3 left)
        {
            if (!twoHandThrow)
            {
                right = ThrowHand(throwAge);
                left = new Vector3(-.26f, .06f, .24f);
                return;
            }
            Vector3 center = CarryCenter(throwAge);
            float open = Phase(throwAge, ReleaseTime, ReleaseTime + .12f);
            float relax = Phase(throwAge, ReleaseTime + .12f, FinishTime);
            float span = Mathf.Lerp(handSpan + open * .09f, .23f, relax);
            right = center + Vector3.right * span;
            left = center - Vector3.right * span;
        }
        private bool throwingItem;
        private float throwAge;

        internal bool StartThrow(ThrowSelection selection, float span)
        {
            if (!CanStartObstacle || IsTripping || IsProne || arena.Driving || arena.Weapons.Supply?.Reloading == true)
                return false;
            PrepareObstaclePose(TravelFacing);
            twoHandThrow = selection.Bulky;
            strenuousThrow = selection.Strenuous;
            handSpan = span;
            throwAge = 0;
            throwingItem = true;
            return true;
        }

        private Vector3 ThrowHand(float t)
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

        private void UpdateThrow(float dt)
        {
            float before = throwAge;
            throwAge += dt;
            if (strenuousThrow)
            {
                if (before < .32f && throwAge >= .32f) arena.Audio.PlayLift(false);
                if (before < .88f && throwAge >= .88f) arena.Audio.PlayLift(true);
            }
            if (before < ReleaseTime)
            {
                float t = Mathf.Min(throwAge, ReleaseTime);
                Vector3 grip = twoHandThrow ? CarryCenter(t)
                    : ThrowHand(t) + new Vector3(0f, .038f, .024f);
                Vector3 world = BodyVisual.TransformPoint(grip);
                if (throwAge >= ReleaseTime) arena.ReleaseThrow(world, TravelFacing);
                else arena.HoldThrow(world);
            }
            if (throwAge >= FinishTime) throwingItem = false;
        }
    }

    public sealed partial class EncounterSession
    {
        internal bool ThrowingLight => pendingThrow.Name != null && !pendingThrow.Item.HasValue && !pendingThrow.Weapon;
        private ThrowSelection pendingThrow;
        private WeaponSupply thrownSupply;
        private float thrownReadyAt;
        private bool itemFlying;
        private Vector3 flightVelocity, throwSource, flightCenter, gripOffset;
        private float flightAge, impactRadius;
        private Transform FlyingModel => district.ThrowVisual.transform;

        private void QuickThrow()
        {
            if (!Weapons.IsUnarmed)
            {
                BeginThrow(new ThrowSelection(Weapons, Weapons.ActiveSlot));
                return;
            }
            int stone = inventory.IndexOf(InventoryItem.Stone);
            if (stone >= 0) BeginThrow(new ThrowSelection(InventoryItem.Stone, stone));
            else if (Vision.HoldingFlashlight) BeginThrow(ThrowSelection.Light);
            else ShowInteractionTooltip("소지품에서 던질 물건을 선택하세요.");
        }

        private void BeginThrow(ThrowSelection selection)
        {
            if (selection.Item == InventoryItem.Bag && !inventory.CanRemoveBag)
            {
                inventoryNotice = "가방을 던지려면 소지품 칸을 먼저 비우세요.";
                return;
            }
            if (InventoryOpen) CloseInventory();
            if (itemFlying || Player.IsTraversing)
            {
                ShowInteractionTooltip("동작이 끝나면 던질 수 있습니다.");
                return;
            }
            Mesh mesh;
            WeaponSupply supply = null;
            Vector3 grip;
            float scale = 1f;
            if (selection.Weapon)
            {
                var weapon = selection.Weapon;
                var model = Weapons.ModelFor(weapon);
                supply = Weapons.SupplyFor(weapon);
                if (supply == null) return;
                mesh = supply.Part != GunPart.None
                    ? ArenaModels.ModifiedGun(model, weapon.campaignReward, supply.Part)
                    : weapon.campaignReward ? ArenaModels.RewardWeapon(model) : ArenaModels.Weapon(model);
                scale = ArenaModels.HeldScale(model);
                grip = ArenaModels.WeaponGrip(model, false) * scale;
            }
            else
            {
                mesh = selection.Item.HasValue ? district.SupplyModel(selection.Item.Value) : ArenaModels.Flashlight;
                grip = mesh.bounds.center;
            }
            float span = selection.Weapon ? Mathf.Clamp(mesh.bounds.extents.z * scale * .63f, .13f, .25f)
                : Mathf.Clamp(mesh.bounds.extents.x - .014f, .10f, .26f);
            if (!Player.StartThrow(selection, span))
            {
                ShowInteractionTooltip("동작이 끝나면 던질 수 있습니다.");
                return;
            }
            pendingThrow = selection;
            thrownSupply = supply;
            var rotation = Quaternion.identity;
            if (selection.Weapon)
            {
                rotation = selection.Bulky ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(-25f, 18f, 0f);
                if (selection.Bulky)
                    grip = (Weapons.ModelFor(selection.Weapon) == WeaponSettings.WeaponModel.Club
                        ? mesh.bounds.center : new Vector3(0f, 0f, mesh.bounds.center.z)) * scale;
            }
            if (selection.Item is InventoryItem carried)
            {
                var pieces = SurvivorInventory.Pieces(carried);
                if (pieces != Clothing.None || carried == InventoryItem.Bag)
                    Player.SetOutfit(carried == InventoryItem.Bag ? inventory.HasSpareBag : inventory.HasBag,
                        inventory.Worn & ~pieces);
            }
            gripOffset = grip;
            district.ThrowVisual.sharedMesh = mesh;
            FlyingModel.localScale = Vector3.one * scale;
            FlyingModel.rotation = Player.BodyVisual.rotation * rotation;
            impactRadius = Mathf.Clamp(mesh.bounds.extents.magnitude * scale * .6f, .045f, .23f);
        }

        internal void HoldThrow(Vector3 grip)
        {
            var t = FlyingModel;
            t.position = grip - t.rotation * gripOffset;
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
        }

        private bool RemoveThrownItem()
        {
            if (pendingThrow.Weapon)
                return Weapons.ReleaseWeapon(pendingThrow.Weapon, thrownSupply, out thrownReadyAt);
            if (pendingThrow.Item is not InventoryItem item) return Vision.ReleaseFlashlight();
            if (!inventory.Release(item, pendingThrow.Slot)) return false;
            if (item == InventoryItem.Bag || SurvivorInventory.Pieces(item) != Clothing.None)
                Player.SetOutfit(inventory.HasBag, inventory.Worn);
            return true;
        }

        internal void ReleaseThrow(Vector3 grip, Vector3 direction)
        {
            if (!RemoveThrownItem()) { ResetThrow(); return; }
            HoldThrow(grip);
            Vector3 release = FlyingModel.TransformPoint(district.ThrowVisual.sharedMesh.bounds.center);
            throwSource = Player.transform.position;
            flightAge = 0f;
            flightVelocity = direction * (pendingThrow.Strenuous ? 4.3f : pendingThrow.Bulky ? 6.6f : pendingThrow.Soft ? 7.6f : 9f)
                + Vector3.up * 1.8f;
            itemFlying = true;
            flightCenter = throwSource + Vector3.up * .33f;
            MoveThrow(release - flightCenter);
        }

        private void FlyItem(float dt)
        {
            const float gravity = 9.81f;
            while (itemFlying && dt > 0f)
            {
                float step = Mathf.Min(dt, 1f / 60f);
                dt -= step;
                flightAge += step;
                Vector3 travel = flightVelocity * step - Vector3.up * (.5f * gravity * step * step);
                flightVelocity.y -= gravity * step;
                FlyingModel.Rotate((pendingThrow.Strenuous ? 180f : pendingThrow.Bulky ? 310f : 520f) * step, 160f * step, 0f);
                MoveThrow(travel);
                if (itemFlying && flightAge >= 4f) LandThrow();
            }
        }

        private void MoveThrow(Vector3 travel)
        {
            float length = travel.magnitude;
            if (length < .00001f) return;
            Vector3 dir = travel / length;
            Ray ray = new(flightCenter, dir);
            float nearest = Physics.SphereCast(ray, impactRadius, out var hit, length, ArenaCover.Mask,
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
            flightCenter = ray.GetPoint(Mathf.Min(nearest, length));
            var t = FlyingModel;
            t.position = flightCenter - t.TransformVector(district.ThrowVisual.sharedMesh.bounds.center);
            if (nearest > length) return;
            if (target && pendingThrow.Damage > 0)
                target.TakeHit(pendingThrow.Damage, throwSource, .18f, dir);
            if (!pendingThrow.Soft) Audio.PlayImpact(flightCenter, melee: true);
            EmitNoise(flightCenter, pendingThrow.Noise);
            LandThrow();
        }

        private bool FloorBelow(Vector3 point, out Vector3 floor)
        {
            Ray down = new(point + Vector3.up * .12f, Vector3.down);
            if ((Physics.Raycast(down, out var hit, 80f, ArenaCover.Mask, QueryTriggerInteraction.Ignore)
                || Ground && Ground.Raycast(down, out hit, 80f)) && hit.normal.y >= .65f)
            {
                floor = hit.point;
                return true;
            }
            floor = default;
            return false;
        }

        private void LandThrow()
        {
            var item = pendingThrow;
            var supply = thrownSupply;
            float ready = thrownReadyAt;
            Vector3 near = flightCenter - Vector3.ProjectOnPlane(flightVelocity, Vector3.up).normalized * impactRadius;
            if (!FloorBelow(near, out Vector3 floor) && !FloorBelow(throwSource, out floor))
                floor = throwSource - Vector3.up;
            district.DropItem(floor, item.Name, session =>
            {
                if (item.Weapon) return session.Weapons.RetrieveWeapon(item.Weapon, supply, ready);
                if (item.Item is InventoryItem carried) return session.CollectInventoryItem(carried);
                return session.Vision.TryAcquireFlashlight();
            });
            ResetThrow();
        }

        internal void CancelHeldThrow()
        {
            if (itemFlying) return;
            Audio?.StopLift();
            if (pendingThrow.Item is InventoryItem item && (item == InventoryItem.Bag || SurvivorInventory.Pieces(item) != Clothing.None))
                Player.SetOutfit(inventory.HasBag, inventory.Worn);
            ResetThrow();
        }

        private void ResetThrow()
        {
            pendingThrow = default;
            thrownSupply = null;
            itemFlying = false;
            if (district && district.ThrowVisual) FlyingModel.gameObject.SetActive(false);
        }
    }
}

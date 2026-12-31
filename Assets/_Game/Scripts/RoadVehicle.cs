using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class RoadVehicle
    {
        internal readonly Transform Body;
        internal readonly bool Electric;
        internal readonly BoxCollider Hull;
        private readonly Vector3 parking;
        private readonly Transform frontAxle, rearAxle;
        private readonly Transform chassis;
        private readonly MeshRenderer paint;
        internal readonly CarCabin Cabin;
        private readonly MaterialPropertyBlock damage;
        internal int FrontWear { get; private set; }
        internal int RearWear { get; private set; }
        internal bool Flat => Mathf.Max(FrontWear, RearWear) >= 32;
        internal string Fault => Flat ? (FrontWear >= RearWear ? "앞 타이어" : "뒤 타이어")
            : FrontWear >= 15 ? "동력 저하" : RearWear >= 15 ? "후방 손상" : "";
        internal float TopSpeed => (Electric ? 12f : 15f) * (Flat ? .62f : 1f) * (FrontWear >= 15 ? .85f : 1f);
        internal float Acceleration => Electric ? 11f : 7f;
        internal float TurnPerMeter => (Electric ? 11f : 8f) * (Flat ? .68f : 1f);
        internal float Braking => (Electric ? 19f : 16f) * (Flat ? .78f : 1f);
        internal float Energy, Speed;
        internal int Integrity { get; private set; }
        internal int Capacity => Electric ? 3 : 4;
        internal const int RepairAmount = 50;
        private readonly List<InventoryItem> cargo = new(4);
        internal IReadOnlyList<InventoryItem> Cargo => cargo;
        internal bool Powered => Integrity > 0 && Energy > 0;
        private readonly List<EnemyController> nearby = new(24);
        internal Vector3 Anchor => Body.position + Vector3.up * 1.53f;
        internal InventoryItem Supply => Electric ? InventoryItem.Battery : InventoryItem.Fuel;
        internal RoadVehicle(GameObject model, bool electric, Transform front, Transform rear)
        {
            Body = model.transform;
            frontAxle = front;
            rearAxle = rear;
            Hull = model.GetComponent<BoxCollider>();
            parking = Body.position;
            Electric = electric;
            if (VisualTrial.CarBody)
            {
                // Body, trunk and both axles remain in the physics frame.
                var shell = new GameObject("Suspended chassis", typeof(MeshFilter), typeof(MeshRenderer));
                chassis = shell.transform;
                chassis.SetParent(Body, false);
                shell.layer = model.layer;
                shell.GetComponent<MeshFilter>().sharedMesh = model.GetComponent<MeshFilter>().sharedMesh;
                var original = model.GetComponent<MeshRenderer>();
                paint = shell.GetComponent<MeshRenderer>();
                paint.sharedMaterials = original.sharedMaterials;
                original.enabled = false;
                damage = new MaterialPropertyBlock();
                if (VisualTrial.Vehicles)
                {
                    Cabin=shell.AddComponent<CarCabin>();
                    Cabin.Prepare(electric);
                }
            }
            Reset();
        }

        internal void Reset()
        {
            Cabin?.ResetCabin();
            Speed = 0;
            Integrity = 100;
            FrontWear = RearWear = 0;
            cargo.Clear();
            nearby.Clear();
            Energy = 35;
            frontAxle.localRotation = rearAxle.localRotation = Quaternion.identity;
            contactEnd = 0;
            foreach (var axle in new[] { frontAxle, rearAxle })
                for (int i = 0; i < axle.childCount; i++)
                    axle.GetChild(i).SetLocalPositionAndRotation(Vector3.right * (i == 0 ? -.84f : .84f), Quaternion.identity);
            if (VisualTrial.Vehicles)
            {
                wheelAngle = steeringAngle = 0;
                frontAxle.localPosition = new Vector3(0,.32f,1.25f);
                rearAxle.localPosition = new Vector3(0,.32f,-1.25f);
            }
            Body.SetPositionAndRotation(parking, Quaternion.identity);
            Settle();
            ShowCondition();
        }

        internal void Settle()
        {
            if (chassis != null) chassis.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        private void ShowCondition(int end = 0)
        {
            if (paint == null) return;
            float wear = 1f - Integrity * .01f;
            Cabin?.Damage(wear, end);
            damage.SetColor("_BaseColor", Color.Lerp(Color.white, VisualTrial.Vehicles ? new Color(.53f,.45f,.39f) : new Color(.32f,.28f,.25f), wear));
            damage.SetFloat("_Smoothness", Mathf.Lerp(.56f, .12f, wear));
            paint.SetPropertyBlock(damage, 0);
            Cabin?.SetFinish(damage);
        }

        private void Tilt(float before, float steer, float dt)
        {
            if (chassis == null || dt <= 0f) return;
            float braking = Mathf.Clamp((Mathf.Abs(before) - Mathf.Abs(Speed)) / (dt * Braking), -.4f, 1f);
            float pitch = Mathf.Sign(before) * braking * 1.5f;
            float roll = steer * Mathf.Clamp01(Mathf.Abs(Speed) / TopSpeed) * 2f;
            Quaternion rotation = Quaternion.Slerp(chassis.localRotation, Quaternion.Euler(pitch, 0, roll),
                1f - Mathf.Exp(-9f * dt));
            Vector3 pivot = Vector3.up * .47f;
            float bounce=VisualTrial.Vehicles && !Electric && Powered && Cabin.InUse
                ? .0024f*Mathf.Sin(Time.time*37f) : 0f;
            chassis.SetLocalPositionAndRotation(pivot - rotation * pivot+Vector3.up*bounce, rotation);
        }

        internal bool AtRear(Vector3 position)
        {
            Vector3 local = Body.InverseTransformPoint(position) - Hull.center;
            return local.z < -Hull.size.z * .5f && Mathf.Abs(local.x) <= Hull.size.x * .5f + .4f;
        }

        internal bool Store(SurvivorInventory inventory, int slot)
        {
            if (Integrity == 0 || cargo.Count >= Capacity || slot < 0 || slot >= inventory.Items.Count) return false;
            cargo.Add(inventory.Items[slot]);
            inventory.ConsumeAt(slot);
            return true;
        }

        internal bool Retrieve(SurvivorInventory inventory, int slot)
        {
            if (slot < 0 || slot >= cargo.Count || !inventory.TryCollect(cargo[slot])) return false;
            cargo.RemoveAt(slot);
            return true;
        }

        // A wreck may hold the only kit, even when every backpack slot is full.
        internal bool Repair(SurvivorInventory inventory)
        {
            if (Integrity >= 100) return false;
            int carried = inventory.IndexOf(InventoryItem.RepairKit);
            if (carried >= 0) inventory.ConsumeAt(carried);
            else if (!cargo.Remove(InventoryItem.RepairKit)) return false;
            int front = Mathf.Clamp(RepairAmount - RearWear, 0, FrontWear);
            if (FrontWear >= RearWear) front = Mathf.Min(RepairAmount, FrontWear);
            FrontWear -= front;
            RearWear = Mathf.Max(0, RearWear - (RepairAmount - front));
            Integrity = Mathf.Min(100, Integrity + RepairAmount);
            Settle();
            ShowCondition();
            return true;
        }

        internal bool Refill(SurvivorInventory inventory)
        {
            int slot = inventory.IndexOf(Supply);
            if (Integrity <= 0 || Energy >= 100 || slot < 0) return false;
            inventory.ConsumeAt(slot);
            Energy = Mathf.Min(100, Energy + 50);
            return true;
        }

        private readonly Collider[] contacts = new Collider[8];
        internal void Move(float throttle, float steer, float dt, EncounterSession session)
        {
            if (!Powered) { Speed = 0; Settle(); return; }
            if (Speed == 0 && throttle == 0)
            {
                Cabin?.Brake(false);
                session.Effects?.Wheels(this);
                Tilt(0,0,dt);
                return;
            }
            float before = Speed, duration = dt;
            Cabin?.Brake(throttle*Speed<0 || (throttle==0 && Mathf.Abs(Speed)>.2f));
            session.Effects?.Wheels(this);
            // Snapshot candidates before any lethal hit swaps the active list's last entry.
            session.GatherRoadTargets(Body.position, 3f + TopSpeed * dt, nearby);
            // Bound translation and rotation together so a slow frame cannot skip a wall.
            float wet = session.Storm;
            float distance = 0;
            while (dt > 0)
            {
                float step = Mathf.Min(dt, .01f);
                dt -= step;
                float decel = throttle * Speed < 0 ? Braking * 1.25f : (throttle == 0 ? Braking : Acceleration);
                if (throttle == 0 || throttle * Speed < 0) decel *= 1f - wet * .24f;
                Speed = Mathf.MoveTowards(Speed, throttle * (throttle < 0 ? 5 : TopSpeed), step * decel);
                if (Speed == 0) break;
                float travel = Mathf.Clamp(Speed * step, -Energy * 3, Energy * 3);
                float speedRatio = Mathf.Clamp01(Mathf.Abs(Speed) / TopSpeed);
                float steerScale = Electric ? Mathf.Lerp(.85f, .58f, speedRatio) : Mathf.Lerp(1f, .52f, speedRatio);
                Quaternion rotation = Body.rotation * Quaternion.Euler(0, steer * travel * TurnPerMeter * steerScale * (1f - wet * .12f), 0);
                Vector3 next = Body.position + rotation * Vector3.forward * travel;
                next.y = session.StreetHeight(next);
                if (session.WorkerBlocksCar(next, rotation))
                {
                    Speed = 0f;
                    session.ShowInteractionTooltip("앞에 생존자가 있습니다.");
                    break;
                }
                if (!Clear(next, rotation, session))
                {
                    float speed = Mathf.Abs(Speed);
                    if (speed >= 3)
                    {
                        DamageHull(Mathf.RoundToInt(speed * speed * .20f), session);
                        session.Audio.PlayDoorThud(Body.position);
                        session.EmitNoise(Body.position, 45f);
                    }
                    Speed = 0;
                    break;
                }
                if (!PushTargets(next, rotation, session) || Integrity == 0)
                {
                    Speed = 0;
                    break;
                }
                Body.SetPositionAndRotation(next, rotation);
                distance += travel;
                Energy = Mathf.Max(0, Energy - Mathf.Abs(travel) / 3);
                if (Energy < .0001f) { Energy = Speed = 0; break; }
            }
            Tilt(before, steer, duration);
            var spin = Quaternion.AngleAxis(distance * Mathf.Rad2Deg / .31f, Vector3.right);
            if (!VisualTrial.Vehicles) frontAxle.localRotation = rearAxle.localRotation *= spin;
            else
            {
                wheelAngle = Mathf.Repeat(wheelAngle + distance * Mathf.Rad2Deg / .31f, 360f);
                steeringAngle = Mathf.MoveTowards(steeringAngle, steer * 21f, 140f * duration);
                Cabin?.Steer(steeringAngle);
                PoseAxle(session, frontAxle, 1.25f, duration);
                PoseAxle(session, rearAxle, -1.25f, duration);
            }
        }

        private float wheelAngle, steeringAngle;

        private float contactEnd;

        // Each pivot is centred on its tyre, so steering does not orbit the axle midpoint.
        private void PoseAxle(EncounterSession session, Transform axle, float z, float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                var wheel = axle.GetChild(i);
                var center = wheel.localPosition;
                float rise = session.StreetHeight(Body.TransformPoint(center.x, 0, z)) - Body.position.y;
                float sag = (z > 0 ? FrontWear : RearWear) >= 32 ? .033f : 0;
                center.y = Mathf.Lerp(center.y, Mathf.Clamp(rise - sag, -.13f, .13f), 1 - Mathf.Exp(-38 * dt));
                wheel.SetLocalPositionAndRotation(center, Quaternion.Euler(0, z > 0 ? steeringAngle : 0, 0)
                    * Quaternion.AngleAxis(wheelAngle, Vector3.right));
            }
        }

        private bool Clear(Vector3 next, Quaternion rotation, EncounterSession session)
        {
            contactEnd = 0;
            Bounds bounds = session.GroundBounds;
            if (next.x < bounds.min.x + 2.3f || next.x > bounds.max.x - 2.3f ||
                next.z < bounds.min.z + 2.3f || next.z > bounds.max.z - 2.3f) return false;
            int count = Physics.OverlapBoxNonAlloc(next + Vector3.up * .81f, contactsHalf, contacts,
                rotation, 1 << Body.gameObject.layer, QueryTriggerInteraction.Ignore);
            if (count == contacts.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var hit = contacts[i];
                if (hit == Hull) continue;
                Vector3 origin = next + Vector3.up * .81f;
                if (hit is BoxCollider || hit is SphereCollider || hit is CapsuleCollider || hit is MeshCollider { convex: true })
                    contactEnd = Vector3.Dot(hit.ClosestPoint(origin) - origin, rotation * Vector3.forward);
                return false;
            }
            return true;
        }

        private void DamageHull(int damage, EncounterSession session, int hits = 0, int kills = 0)
        {
            damage = Mathf.Min(Integrity, damage);
            bool rear = Mathf.Abs(contactEnd) > .08f ? contactEnd < 0 : Speed < 0;
            contactEnd = 0;
            if (rear) RearWear += damage;
            else FrontWear += damage;
            Integrity -= damage;
            ShowCondition(rear ? -1 : 1);
            if (Integrity == 0)
            {
                session.ShowInteractionTooltip("내구도 0%");
                return;
            }
            string impact = kills > 0 ? $"좀비 {kills}마리 처치" : hits > 0 ? $"좀비 {hits}마리 충돌" : "차체 충돌";
            session.ShowInteractionTooltip($"{impact} · 내구도 -{damage}");
        }

        private bool PushTargets(Vector3 next, Quaternion rotation, EncounterSession session)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            bool clear = true;
            float speed = Mathf.Abs(Speed);
            int impacts = 0, previousKills = session.Kills;
            foreach (var enemy in nearby)
            {
                if (enemy.Health.IsDead) continue;
                Vector3 pos = enemy.transform.position;
                Vector3 local = inverse * (pos - next);
                if (Mathf.Abs(local.y - 1f) >= 1.6f) continue;
                // Circle against oriented rectangle, including the two rounded corner contacts.
                Vector3 nearest = new(Mathf.Clamp(local.x, -1f, 1f), local.y, Mathf.Clamp(local.z, -2f, 2f));
                Vector3 offset = local - nearest;
                float radius = enemy.BodyRadius;
                if (offset.sqrMagnitude >= radius * radius) continue;
                Vector3 normal = offset.sqrMagnitude > .000001f ? offset.normalized : Vector3.forward * Mathf.Sign(Speed);
                Vector3 outward = rotation * normal;
                float closing = Mathf.Max(0, normal.z * Speed);
                // Deflect a surviving enemy away from the centre of the bumper.
                Vector3 throwDir = (outward + rotation * Vector3.right * (.65f * Mathf.Sign(local.x))).normalized;
                if (enemy.VehicleContact(next, throwDir, closing)) { impacts++; contactEnd += nearest.z; }
                if (enemy.Health.IsDead) continue;

                // Resolve the immediate overlap before the next physics frame. A trapped
                // survivor stops the car, even if there is more knockback queued.
                float penetration = radius - offset.magnitude;
                Vector3 moved = ArenaCover.Move(pos, outward * (penetration + .025f), session.GroundBounds, session, enemy);
                session.FollowStreet(pos, ref moved);
                enemy.transform.position = moved;
                session.MarkRoadDisplacement(moved - pos);
                if (Vector3.Dot(moved - pos, outward) + .001f < penetration) clear = false;
            }
            if (impacts > 0)
            {
                DamageHull(impacts * Mathf.CeilToInt(speed * .3f), session, impacts, session.Kills - previousKills);
                Speed *= Mathf.Pow(.84f, impacts);
                session.EmitNoise(next, 30f);
            }
            return clear;
        }

        private static readonly Vector3 contactsHalf = new(.99f, .71f, 2f);
    }

    public sealed partial class ArenaDistrict
    {
        internal readonly List<RoadVehicle> Cars = new();

        private Material[] carFinishes;

        private void SetCarMaterials(GameObject car)
        {
            if (!VisualTrial.CarBody) return;
            if (carFinishes == null)
            {
                Material Finish(float metallic, float smoothness)
                {
                    var mat = new Material(palette);
                    mat.SetFloat("_Metallic", metallic);
                    mat.SetFloat("_Smoothness", smoothness);
                    return mat;
                }
                carFinishes = new[] {Finish(.08f,.56f), Finish(.76f,.43f),
                    VisualTrial.Vehicles ? new Material(Resources.Load<Shader>("Glazing")) : Finish(0,.81f),
                    Finish(0,.14f)};
            }
            car.GetComponent<MeshRenderer>().sharedMaterials = carFinishes;
        }

        private void ParkCars()
        {
            Cars.Clear();
            var leftWheel = KeepDistrict(ArenaModels.RoadWheel(-1));
            var rightWheel = KeepDistrict(ArenaModels.RoadWheel(1));
            var petrol = KeepDistrict(ArenaModels.RoadCar(false));
            var electric = KeepDistrict(ArenaModels.RoadCar(true));
            var tools = KeepDistrict(ArenaModels.RepairKit());
            for (int lane = -2; lane <= 2; lane++)
            for (int side = -1; side <= 1; side += 2)
            {
                bool ev = side < 0;
                for (int offset = 12; offset <= 62; offset += 5)
                {
                    var pos = At(lane * StreetSpacing + side * 2.4f, 0, side * offset);
                    if (StreetHeight(pos) < pos.y - .02f ||
                        Physics.CheckBox(pos + Vector3.up, new Vector3(2.1f, .96f, 3.65f),
                            Quaternion.identity, 1 << coverLayer, QueryTriggerInteraction.Ignore)) continue;
                    var body = Place(districtRoot, ev ? electric : petrol, pos, new Vector3(1.96f, 1.52f, 4));
                    Transform WheelPair(float z)
                    {
                        var axle = new GameObject(z > 0 ? "Front suspension" : "Rear suspension").transform;
                        axle.SetParent(body.transform, false);
                        axle.localPosition = new Vector3(0, .32f, z);
                        Place(axle, leftWheel, axle.position - Vector3.right * .84f);
                        Place(axle, rightWheel, axle.position + Vector3.right * .84f);
                        return axle;
                    }
                    SetCarMaterials(body);
                    var car = new RoadVehicle(body, ev, WheelPair(1.25f), WheelPair(-1.25f));
                    Cars.Add(car);
                    PlaceLooseSupply(districtRoot, pos - Vector3.forward * 2.75f, car.Supply);
                    var kit = pos + new Vector3(-side * .74f, 0f, 2.8f);
                    kit.y = StreetHeight(kit);
                    if (Mathf.Abs(kit.y - pos.y) < .06f)
                        PlaceLooseSupply(districtRoot, kit, InventoryItem.RepairKit, tools);
                    break;
                }
            }
        }
    }

    internal static partial class ArenaModels
    {
        internal static Mesh RepairKit()
        {
            var m = new ModelBuilder();
            m.RoundedBox(0, .102f, 0, .50f, .204f, .265f, Paint.Rust, .036f);
            m.RoundedBox(0, .18f, 0, .513f, .033f, .276f, Paint.Boots, .012f);
            m.RoundedBox(0, .229f, 0, .50f, .079f, .265f, Paint.Amber, .028f);
            for (int side = -1; side <= 1; side += 2)
            {
                m.RoundedBox(side * .103f, .298f, 0, .034f, .078f, .045f, Paint.Steel, .012f);
                m.RoundedBox(side * .16f, .181f, -.141f, .056f, .089f, .018f, Paint.Silver, .007f);
                m.RoundedBox(side * .16f, .16f, -.152f, .033f, .035f, .009f, Paint.Boots, .004f);
                m.RoundedBox(0, .097f, side * .132f, .232f, .092f, .012f, Paint.Navy, .006f);
                float z = side * .143f;
                m.Limb(new Vector3(-.073f, .084f, z), new Vector3(.064f, .11f, z), .012f, Paint.Silver);
                for (int tine = -1; tine <= 1; tine += 2)
                    m.Limb(new Vector3(.047f, .106f, z), new Vector3(.079f, .108f + tine * .024f, z),
                        .010f, Paint.Silver);
            }
            m.RoundedBox(0, .332f, 0, .24f, .043f, .052f, Paint.Boots, .017f);
            return m.Build("Vehicle repair tools");
        }

        internal static Mesh FuelCan()
        {
            var m = new ModelBuilder();
            m.RoundedBox(0,.24f,0,.36f,.48f,.21f,Paint.Rust,.045f);
            m.RoundedBox(-.12f,.49f,0,.092f,.065f,.10f,Paint.Amber,.018f);
            foreach (int side in new[]{-1,1})
            {
                m.RoundedBox(.05f+side*.085f,.515f,0,.038f,.10f,.055f,Paint.Boots,.014f);
                m.Limb(new Vector3(-.11f,.12f,side*.105f),new Vector3(.11f,.35f,side*.105f),.014f,Paint.Amber);
                m.Limb(new Vector3(.11f,.12f,side*.105f),new Vector3(-.11f,.35f,side*.105f),.014f,Paint.Amber);
            }
            m.RoundedBox(.05f,.56f,0,.21f,.04f,.055f,Paint.Boots,.018f);
            return m.Build("Fuel can");
        }

        internal static Mesh RoadWheel(int side)
        {
            var model = new ModelBuilder();
            model.WreckWheel(side, 0, false);
            var mesh = model.Build("Road wheels");
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] -= new Vector3(side * .84f, .33f, 0);
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh RoadCar(bool electric)
        {
            var m = new ModelBuilder();
            Paint finish = electric ? Paint.Cyan : Paint.Amber;
            if (VisualTrial.Vehicles)
            {
                // Leave a real footwell between the engine compartment and the rear deck.
                m.RoundedBox(0,.173f,0,1.84f,.112f,3.85f,Paint.Boots,.052f);
                m.RoundedBox(0,.58f,1.29f,1.82f,.63f,1.33f,finish,.14f);
                m.RoundedBox(0,.58f,-1.28f,1.82f,.63f,1.35f,finish,.14f);
                for (int side=-1;side<=1;side+=2)
                {
                    m.RoundedBox(side*.864f,.377f,0,.10f,.24f,1.68f,finish,.036f);
                    m.RoundedBox(side*.87f,.642f,-.46f,.084f,.50f,.59f,finish,.034f);
                }
            }
            else
            {
                m.RoundedBox(0,.58f,0,1.82f,.63f,3.91f,finish,.20f);
                m.RoundedBox(0,.36f,0,1.85f,.14f,3.95f,Paint.Boots,.06f);
            }
            if (VisualTrial.Vehicles)
            {
                m.RoundedBox(0,1.11f,-.16f,1.65f,.62f,electric ? 2.45f : 2.18f,Paint.Navy,.18f);
                for (int side=-1;side<=1;side+=2)
                {
                    float x=side*.736f;
                    m.Pipe(new Vector3(x,.86f,.91f),new Vector3(x,.1f+1.32f,.66f),.045f,finish);
                    m.Pipe(new Vector3(x,.84f,-1.21f),new Vector3(x,1.42f,-.96f),.056f,finish);
                    float seat = side*.35f;
                    // The passenger's shorter seated pose rests on a raised footboard.
                    float matHeight = side<0 ? .009f : .047f;
                    m.RoundedBox(seat,.229f+matHeight*.5f,.27f,.46f,matHeight,.41f,
                        Paint.Ink,Mathf.Min(.004f,matHeight*.45f));
                    m.RoundedBox(seat,.427f,-.092f,.385f,.222f,.33f,Paint.Ink,.043f);
                    m.RoundedBox(seat,side<0 ? .574f : .576f,-.09f,.47f,.096f,.34f,Paint.Boots,.039f);
                    m.RoundedBox(seat,.885f,-.315f,.465f,.60f,.097f,Paint.Boots,.042f);
                    m.RoundedBox(seat,1.245f,-.336f,.25f,.145f,.107f,Paint.Boots,.037f);
                    for(int border=-1;border<=1;border+=2)
                    {
                        float edge=seat+border*.205f;
                        m.RoundedBox(edge,.597f,-.09f,.054f,.072f,.345f,Paint.Ink,.024f);
                        m.Pipe(new Vector3(edge,.66f,-.263f),new Vector3(edge,1.09f,-.263f),.008f,Paint.Steel);
                    }
                }
                m.RoundedBox(0,.90f,.74f,1.52f,.098f,.24f,Paint.Ink,.043f);
                Vector3 hub = CarCabin.Hub;
                m.Pipe(hub,hub+new Vector3(0,-.09f,.48f),.033f,Paint.Ink);
                m.RoundedBox(hub.x,hub.y,hub.z,.101f,.076f,.04f,Paint.Ink,.014f);
                for (int i=0;i<24;i++)
                    m.Pipe(CarCabin.Rim(i*15f),CarCabin.Rim((i+1)*15f),CarCabin.RimRadius,Paint.Boots);
            }
            else m.RoundedBox(0,1.04f,-.16f,1.65f,.88f,electric ? 2.45f : 2.18f,Paint.Navy,.31f);
            m.RoundedBox(0,1.445f,-.19f,1.42f,.10f,electric ? 1.98f : 1.71f,finish,.05f);
            m.RoundedBox(0,.61f,1.95f,.77f,.17f,.04f,electric ? Paint.Silver : Paint.Ink,.018f);
            m.RoundedBox(0,.59f,-1.96f,.46f,.16f,.032f,Paint.Ivory,.012f);
            m.RoundedBox(0,.81f,-1.942f,1.36f,.05f,.05f,Paint.Rust,.02f);
            for (int side=-1;side<=1;side+=2)
            {
                m.RoundedBox(side*.63f,.72f,1.913f,.40f,.14f,.105f,Paint.Ivory,.046f);
                m.RoundedBox(side*.63f,.70f,-1.925f,.40f,.17f,.09f,Paint.Rust,.04f);
                m.RoundedBox(side*.82f,1.11f,-.17f,.04f,.54f,.09f,finish,.018f);
                m.RoundedBox(side*.90f,1f,.68f,.21f,.10f,.15f,Paint.Steel,.04f);
                for(int door=0;door<(VisualTrial.Vehicles ? 1 : 2);door++)
                    m.RoundedBox(side*.91f,.76f,-.86f+door*.9f,.055f,.055f,.19f,Paint.Silver,.02f);
            }
            Mesh shell = m.Build(electric ? "Electric hatchback" : "Petrol sedan");
            if (!VisualTrial.CarBody) return shell;
            // The palette index is constant across every triangle on the car body.
            var groups = new[] {new List<int>(), new List<int>(), new List<int>(), new List<int>()};
            var triangles = shell.triangles;
            var uv = shell.uv;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Paint swatch = (Paint)Mathf.FloorToInt(uv[triangles[i]].x * 16);
                int group = swatch == Paint.Navy ? 2 : swatch == Paint.Boots || swatch == Paint.Ink ? 3
                    : swatch == Paint.Steel || swatch == Paint.Silver ? 1 : 0;
                for (int j = 0; j < 3; j++) groups[group].Add(triangles[i+j]);
            }
            shell.subMeshCount = groups.Length;
            for (int i = 0; i < groups.Length; i++) shell.SetTriangles(groups[i], i, false);
            return shell;
        }
    }
}

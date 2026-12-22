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
        internal float Energy, Speed;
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
            Reset();
        }

        internal void Reset()
        {
            Speed = 0;
            Energy = 35;
            frontAxle.localRotation = rearAxle.localRotation = Quaternion.identity;
            Body.SetPositionAndRotation(parking, Quaternion.identity);
        }

        internal bool Refill(SurvivorInventory inventory)
        {
            int slot = inventory.IndexOf(Supply);
            if (Energy >= 100 || slot < 0) return false;
            inventory.ConsumeAt(slot);
            Energy = Mathf.Min(100, Energy + 50);
            return true;
        }

        private readonly Collider[] contacts = new Collider[8];
        internal void Move(float throttle, float steer, float dt, EncounterSession session)
        {
            if (Energy <= 0) { Speed = 0; return; }
            // Bound translation and rotation together so a slow frame cannot skip a wall.
            float distance = 0;
            while (dt > 0)
            {
                float step = Mathf.Min(dt, .01f);
                dt -= step;
                Speed = Mathf.MoveTowards(Speed, throttle * (throttle < 0 ? 5 : 13),
                    step * (throttle * Speed <= 0 ? 16 : 8));
                if (Speed == 0) break;
                float travel = Mathf.Clamp(Speed * step, -Energy * 3, Energy * 3);
                Quaternion rotation = Body.rotation * Quaternion.Euler(0, steer * travel * 9, 0);
                Vector3 next = Body.position + rotation * Vector3.forward * travel;
                next.y = session.StreetHeight(next);
                if (!Clear(next, rotation, session)) { Speed = 0; break; }
                Body.SetPositionAndRotation(next, rotation);
                distance += travel;
                Energy = Mathf.Max(0, Energy - Mathf.Abs(travel) / 3);
                if (Energy < .0001f) { Energy = Speed = 0; break; }
            }
            var spin = Quaternion.AngleAxis(distance * Mathf.Rad2Deg / .31f, Vector3.right);
            frontAxle.localRotation = rearAxle.localRotation *= spin;
        }

        private bool Clear(Vector3 next, Quaternion rotation, EncounterSession session)
        {
            Bounds bounds = session.GroundBounds;
            if (next.x < bounds.min.x + 2.3f || next.x > bounds.max.x - 2.3f ||
                next.z < bounds.min.z + 2.3f || next.z > bounds.max.z - 2.3f) return false;
            int count = Physics.OverlapBoxNonAlloc(next + Vector3.up * .81f, contactsHalf, contacts,
                rotation, 1 << Body.gameObject.layer, QueryTriggerInteraction.Ignore);
            if (count == contacts.Length) return false;
            for (int i = 0; i < count; i++) if (contacts[i] != Hull) return false;
            foreach (var enemy in session.ActiveEnemies)
            {
                Vector3 p = Quaternion.Inverse(rotation) * (enemy.transform.position - next);
                if (Mathf.Abs(p.y - 1f) < 1.6f && Mathf.Abs(p.x) < 1 + enemy.BodyRadius
                    && Mathf.Abs(p.z) < 2 + enemy.BodyRadius) return false;
            }
            return true;
        }
        private static readonly Vector3 contactsHalf = new(.99f, .71f, 2f);
    }

    public sealed partial class ArenaDistrict
    {
        internal readonly List<RoadVehicle> Cars = new();

        private void ParkCars()
        {
            Cars.Clear();
            var axle = KeepDistrict(ArenaModels.RoadAxle());
            var petrol = KeepDistrict(ArenaModels.RoadCar(false));
            var electric = KeepDistrict(ArenaModels.RoadCar(true));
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
                    Transform WheelPair(float z) => Place(body.transform, axle,
                        pos + new Vector3(0, .32f, z)).transform;
                    var car = new RoadVehicle(body, ev, WheelPair(1.25f), WheelPair(-1.25f));
                    Cars.Add(car);
                    PlaceLooseSupply(districtRoot, pos - Vector3.forward * 2.75f, car.Supply);
                    break;
                }
            }
        }
    }

    internal static partial class ArenaModels
    {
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

        internal static Mesh RoadAxle()
        {
            var model = new ModelBuilder();
            model.WreckWheel(-1, 0, false);
            model.WreckWheel(1, 0, false);
            var mesh = model.Build("Road wheels");
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i].y -= .33f;
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh RoadCar(bool electric)
        {
            var m = new ModelBuilder();
            Paint finish = electric ? Paint.Cyan : Paint.Amber;
            m.RoundedBox(0,.58f,0,1.82f,.63f,3.91f,finish,.20f);
            m.RoundedBox(0,.36f,0,1.85f,.14f,3.95f,Paint.Boots,.06f);
            m.RoundedBox(0,1.04f,-.16f,1.65f,.88f,electric ? 2.45f : 2.18f,Paint.Navy,.31f);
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
                for(int door=0;door<2;door++)
                    m.RoundedBox(side*.91f,.76f,-.86f+door*.9f,.055f,.055f,.19f,Paint.Silver,.02f);
            }
            return m.Build(electric ? "Electric hatchback" : "Petrol sedan");
        }
    }
}

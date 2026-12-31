using System.Collections.Generic;
using UnityEngine;
using Support = ZombieSurvivor.CampaignSettings.Support;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private Transform facilities, helicopter, rotor, pump, charger;
        private float departure;

        private void FlyHome()
        {
            float age = Time.unscaledTime - departure;
            rotor.Rotate(Vector3.up, 470f * Time.unscaledDeltaTime);
            float lift = Mathf.SmoothStep(0, 1, (age - .35f) / 3f);
            var origin = RescuePoint;
            helicopter.position = origin + Vector3.up * (5.8f * lift) + helicopter.forward * (2f * lift * lift);
            Player.transform.position = helicopter.position + Vector3.up * 1.15f;
            Vector3 focus = helicopter.position + Vector3.up * 1.45f - helicopter.forward * .91f;
            // Leave the right-hand results card clear at both 4:3 and 16:9.
            float margin = Mathf.Lerp(5.78f, 3.70f, Mathf.InverseLerp(4f / 3f, 16f / 9f, Screen.width / (float)Screen.height));
            Vector3 view = helicopter.right * 12 + helicopter.forward * 8;
            Vector3 across = Vector3.Cross(view.normalized, Vector3.up);
            followCamera.SetCinematicShot(focus + view + Vector3.up * (3 - lift * 4),
                focus + across * margin, true, 48);
        }
        private int recruits, party;
        private readonly Ally[] team = new Ally[3];
        private bool metSupport;
        private float coverUntil;

        private Transform CampaignModel(string title, Mesh mesh, Transform parent)
        {
            var actor = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            actor.transform.SetParent(parent, false);
            actor.GetComponent<MeshFilter>().sharedMesh = mesh;
            actor.GetComponent<MeshRenderer>().sharedMaterial = Player.BodyVisual.GetComponent<MeshRenderer>().sharedMaterial;
            return actor.transform;
        }

        private void PlaceFacilities()
        {
            if (facilities == null)
            {
                facilities = new GameObject("Route services").transform;
                facilities.SetParent(transform, false);
                pump = Dispenser(false);
                charger = Dispenser(true);
                helicopter = CampaignModel("Return flight", ArenaModels.Helicopter, facilities);
                rotor = CampaignModel("Rotor", ArenaModels.Rotor, helicopter);
                rotor.localPosition = Vector3.up * 3.10f;
                var hull = helicopter.gameObject.AddComponent<BoxCollider>();
                hull.center = new Vector3(0,1.25f,0);
                hull.size = new Vector3(2.1f,2.4f,4.2f);
                helicopter.gameObject.layer = LayerMask.NameToLayer("ArenaCover");
            }
            facilities.gameObject.SetActive(true);
            helicopter.gameObject.SetActive(false);
            var inward = RescuePoint.x > GroundBounds.max.x - 10 ? Vector3.left : Vector3.forward;
            helicopter.SetPositionAndRotation(RescuePoint, Quaternion.LookRotation(inward));
            PlaceStation(pump, false);
            PlaceStation(charger, true);

            Transform Dispenser(bool electric)
            {
                var rack = CampaignModel(electric ? "Charge" : "Petrol", ArenaModels.ServicePoint(electric), facilities);
                rack.gameObject.layer = LayerMask.NameToLayer("ArenaCover");
                var box = rack.gameObject.AddComponent<BoxCollider>();
                box.center = Vector3.up * .9f;
                box.size = new Vector3(.9f,1.8f,.68f);
                return rack;
            }
        }

        private void PlaceStation(Transform station, bool electric)
        {
            station.gameObject.SetActive(false);
            if (stageNumber < 2) return;
            foreach (var car in district.Cars)
            {
                if (car.Electric != electric) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    var point = car.Body.position + car.Body.right * (side * 3.2f);
                    point.y = StreetHeight(point) + 1;
                    if (ArenaCover.Occupies(point) || ArenaCover.HasDrop(point, Ground)
                        || (point - Player.transform.position).sqrMagnitude < 9
                        || !ArenaCover.CanTraverse(point, point - car.Body.right * side * 1.25f)) continue;
                    station.SetPositionAndRotation(point - Vector3.up, Quaternion.LookRotation(-side * car.Body.right));
                    station.gameObject.SetActive(true);
                    Physics.SyncTransforms();
                    return;
                }
            }
        }

        private Transform Station => driverCar.Electric ? charger : pump;
        private bool AtStation => Station.gameObject.activeSelf && (Station.position - driverCar.Body.position).sqrMagnitude < 25;

        private void TickFacilities()
        {
            if (helicopter.gameObject.activeSelf) rotor.Rotate(Vector3.up, 185f * Time.deltaTime);
            if (stageNumber < 2 || !Driving || !AtStation || Mathf.Abs(driverCar.Speed) > .25f
                || driverCar.Integrity <= 0 || !RequestSupport) return;
            int before = Mathf.RoundToInt(driverCar.Energy);
            driverCar.Energy = 100;
            ShowInteractionTooltip($"{(driverCar.Electric ? "충전" : "주유")} 완료  {before}% → 100%");
        }

        private sealed class Ally
        {
            internal Transform body, face, weapon, kit;
            internal Vector3 sight;
            internal float aimUntil, shotTime;
            internal TravelerRig rig;
            internal TravelerArms arms;
            internal MeshFilter mesh;
            internal readonly List<Vector3> trail = new(64);
            internal float nextShot, evadeUntil, nextRoute;
            internal Vector3 corner;
            internal Vector3 evade;
            internal bool mounted;
            internal WeaponSettings.WeaponModel gun;
            internal void Dispose()
            {
                rig.Dispose();
                arms.Dispose();
                Object.Destroy(face.GetComponent<MeshRenderer>().sharedMaterial);
            }
        }

        private Ally CreateAlly()
        {
            var body = CampaignModel("Rescuer", ArenaModels.DockWorker.Idle, transform);
            var mesh = body.GetComponent<MeshFilter>();
            var mat = body.GetComponent<MeshRenderer>().sharedMaterial;
            return new Ally
            {
                body = body, mesh = mesh,
                kit = CampaignModel("Support equipment", null, body),
                rig = new TravelerRig(body, ArenaModels.DockWorker),
                arms = new TravelerArms(body, mat, dockWorker: true),
                face = ArenaModels.AddTravelerFace(body, mat, ArenaModels.DockWorker.Face, "Rescuer face").transform,
                weapon = CampaignModel("Cover weapon", null, body)
            };
        }

        private void PlaceTeam()
        {
            coverUntil = 0;
            metSupport = false;
            for (int i = 0; i < team.Length; i++)
            {
                if (i < 2 && (party & (1 << i)) == 0) continue;
                if (i == 2 && (Stage.support == Support.None || (Stage.support == Support.Scout && (party & 1) != 0)
                    || (Stage.support == Support.Gunner && (party & 2) != 0))) continue;
                SpawnAlly(i, Player.transform.position);
            }
        }

        private bool AllyAt(Vector3 point, float radius)
        {
            if (!Campaign) return false;
            if (survivor != null && survivor.body.gameObject.activeSelf &&
                ArenaCover.BodiesOverlap(point, survivor.body.position, radius + ArenaCover.BodyRadius)) return true;
            foreach (var ally in team)
                if (ally != null && ally.body.gameObject.activeSelf &&
                    ArenaCover.BodiesOverlap(point, ally.body.position, radius + ArenaCover.BodyRadius)) return true;
            return false;
        }

        private void SpawnAlly(int i, Vector3 start)
        {
            for (int n = 0; n < 12; n++)
            {
                Vector3 point = start + Quaternion.Euler(0, n * 30f, 0) *
                    (i == 2 ? Vector3.forward * 4 : new Vector3(i == 0 ? 1.4f : -1.4f, 0, -1.2f));
                point.y = StreetHeight(point) + 1;
                if (!ArenaCover.CanTraverse(start, point) || ArenaCover.HasDrop(point, Ground)) continue;
                if (!IsPlayerSpaceFree(point)) continue;
                var a = team[i] ??= CreateAlly();
                a.trail.Clear();
                a.nextShot = a.aimUntil = a.nextRoute = a.evadeUntil = 0;
                a.corner = a.evade = Vector3.zero;
                a.shotTime = -1;
                a.sight = Vector3.zero;
                var role = i == 0 ? Support.Scout : i == 1 ? Support.Gunner : Stage.support;
                a.kit.GetComponent<MeshFilter>().sharedMesh = ArenaModels.SupportKit(role);
                a.gun = role == Support.Scout ? WeaponSettings.WeaponModel.Smg : WeaponSettings.WeaponModel.Rifle;
                a.weapon.localScale = Vector3.one * ArenaModels.HeldScale(a.gun);
                a.weapon.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Weapon(a.gun);
                a.mounted = false;
                a.body.gameObject.SetActive(true);
                a.body.SetPositionAndRotation(point, i == 2 ? Quaternion.LookRotation(start - point) : Player.transform.rotation);
                a.rig.Reset(point, a.body.eulerAngles.y);
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", i == 0 ? Color.cyan : i == 1 ? new Color(1,.62f,.3f) : Color.white);
                if (i == 2)
                    tint.SetColor("_BaseColor", Stage.support switch
                    {
                        Support.Military => new Color(.55f,.77f,.42f),
                        Support.Civilian => new Color(1f,.77f,.85f),
                        Support.Scout => Color.cyan,
                        _ => new Color(1,.62f,.3f)
                    });
                a.body.GetComponent<MeshRenderer>().SetPropertyBlock(tint);
                PoseAlly(a, i, Vector3.zero, .01f);
                return;
            }
        }

        private void TickTeam(float dt)
        {
            Vector3 player = Player.transform.position;
            for (int i = 0; i < team.Length; i++)
            {
                var a = team[i];
                if (a == null) continue;
                if (a.mounted && !Driving) SpawnAlly(i, player);
                if (!a.body.gameObject.activeSelf) continue;
                Vector3 from = a.body.position;
                if (i == 2 && !metSupport)
                {
                    if (Driving || (player - from).sqrMagnitude > 6.25f || ArenaCover.Blocks(from, player)
                        || !RequestSupport) continue;
                    metSupport = true;
                    if (Stage.support == Support.Civilian)
                    {
                        if (inventory.TryCollect(InventoryItem.Medkit))
                            ShowInteractionTooltip("민간 구조자 · 응급 키트 1개 획득");
                        else if (PlayerHealth.Heal(35) || wounds > 0)
                        {
                            wounds = 0;
                            ShowInteractionTooltip("민간 구조자 · 현장 치료 완료");
                        }
                        else
                        {
                            metSupport = false;
                            ShowInteractionTooltip("가방에 한 칸을 비운 뒤 다시 요청하세요");
                            continue;
                        }
                        coverUntil = Elapsed + 1.35f;
                        continue;
                    }
                    if (Stage.support == Support.Military)
                    {
                        coverUntil = Elapsed + 18;
                        ShowInteractionTooltip("군 구조대 · 18초 엄호");
                    }
                    else
                    {
                        int slot = Stage.support == Support.Scout ? 0 : 1;
                        recruits |= 1 << slot;
                        party |= 1 << slot;
                        a.body.gameObject.SetActive(false);
                        SpawnAlly(slot, player);
                        ShowInteractionTooltip(slot == 0 ? "정찰대원 합류" : "전투대원 합류");
                        continue;
                    }
                }
                if (i == 2 && Elapsed >= coverUntil)
                {
                    a.body.gameObject.SetActive(false);
                    continue;
                }
                if (i == 2 && Stage.support == Support.Civilian)
                {
                    PoseAlly(a, i, Vector3.zero, dt);
                    continue;
                }
                if (Driving)
                {
                    if (i < 2 && order != Order.Wait && (from - player).sqrMagnitude < 25)
                    {
                        a.body.gameObject.SetActive(false);
                        a.mounted = true;
                    }
                    continue;
                }
                // The military escort keeps a short moving perimeter for the 18 second support window.
                Vector3 travel = i < 2 && order == Order.Wait ? Vector3.zero : FollowAlly(a, player, i, dt);
                bool covering = i < 2 && order == Order.Cover;
                if (Elapsed >= a.nextShot && !Player.IsHiding && !Player.IsHiddenInShrub)
                {
                    EnemyController nearest = null;
                    float range = covering ? 324 : i == 0 ? 100 : 225;
                    foreach (var enemy in activeEnemies)
                    {
                        var point = enemy.transform.position;
                        float d = (point - from).sqrMagnitude;
                        if (!enemy.VisibleToPlayer || d >= range || ArenaCover.Blocks(from, point)) continue;
                        range = d;
                        nearest = enemy;
                    }
                    a.nextShot = Elapsed + .21f;
                    if (nearest != null)
                    {
                        a.sight = Vector3.ProjectOnPlane(nearest.transform.position - from, Vector3.up).normalized;
                        if (i < 2 && range < 6.25f)
                        {
                            a.evade = from - a.sight * 1.85f;
                            a.evadeUntil = Elapsed + .28f;
                        }
                        a.aimUntil = Elapsed + .43f;
                        if (Vector3.Dot(a.body.forward, a.sight) >= .94f)
                        {
                            nearest.TakeHit(i == 0 ? 7 : i == 1 ? 15 : 24, from, .12f, a.sight);
                            EmitNoise(from, 17);
                            a.shotTime = Elapsed;
                            a.nextShot = Elapsed + (i == 0 ? 1.6f : i == 1 ? 1.1f : .52f) * (covering ? .72f : 1f);
                        }
                        else a.nextShot = Elapsed + .085f;
                    }
                }
                Vector3 aim = Elapsed < a.aimUntil ? a.sight : Vector3.ProjectOnPlane(travel, Vector3.up);
                if (aim.sqrMagnitude > .00001f)
                    a.body.rotation = Quaternion.RotateTowards(a.body.rotation, Quaternion.LookRotation(aim), dt * 470);
                PoseAlly(a, i, travel, dt);
            }
        }

        private Vector3 FollowAlly(Ally a, Vector3 player, int i, float dt)
        {
            var from = a.body.position;
            var trail = a.trail;
            if (Player.IsGrounded && (trail.Count == 0 || (trail[trail.Count - 1] - player).sqrMagnitude > .49f))
            {
                if (trail.Count == 64) trail.RemoveAt(0);
                trail.Add(player);
            }
            Vector3 goal = player;
            if (ArenaCover.CanTraverse(from, player))
            {
                trail.Clear();
                var rear = player + Player.transform.TransformDirection(new Vector3(i == 0 ? 1.45f : i == 1 ? -1.45f : 0, 0, i == 2 ? -3 : -1.6f));
                if (ArenaCover.CanTraverse(from, rear) && !ArenaCover.HasDrop(rear, Ground)) goal = rear;
                else if ((from - player).sqrMagnitude < 2) return Vector3.zero;
            }
            else
                for (int k = trail.Count - 1; k >= 0; k--)
                    if (ArenaCover.CanTraverse(from, trail[k])) { goal = trail[k]; break; }
            if (goal == player && !ArenaCover.CanTraverse(from, player))
            {
                if (Elapsed >= a.nextRoute)
                {
                    a.nextRoute = Elapsed + .4f + i * .047f;
                    RouteActor(from, player, out a.corner);
                }
                if (a.corner != default && (a.corner - from).sqrMagnitude > .18f &&
                    ArenaCover.CanTraverse(from, a.corner)) goal = a.corner;
            }
            foreach (var peer in team)
            {
                if (peer == null || peer == a || peer.mounted || !peer.body.gameObject.activeSelf) continue;
                var gap = Vector3.ProjectOnPlane(from - peer.body.position, Vector3.up);
                if (gap.sqrMagnitude > 1.15f || Mathf.Abs(from.y - peer.body.position.y) > 1.5f) continue;
                var shifted = goal + gap.normalized * .68f;
                if (ArenaCover.CanTraverse(from, shifted) && !ArenaCover.HasDrop(shifted, Ground)) goal = shifted;
            }
            if ((player - from).sqrMagnitude < 1.55f)
            {
                Vector3 away = Vector3.ProjectOnPlane(from - player, Vector3.up).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, away);
                goal = from + away * .55f + side;
                if (!ArenaCover.CanTraverse(from, goal)) goal = from + away * .55f - side;
            }
            if (Elapsed < a.evadeUntil && ArenaCover.CanTraverse(from, a.evade) && !ArenaCover.HasDrop(a.evade, Ground))
                goal = a.evade;
            else if (i < 2 && order == Order.Cover && Elapsed < a.aimUntil && (player - from).sqrMagnitude < 25)
                return Vector3.zero;
            Vector3 step = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(goal - from, Vector3.up), 6.5f * Mathf.Min(dt, .1f));
            if (step.sqrMagnitude < .00001f) return Vector3.zero;
            Vector3 next = ArenaCover.Move(from, step, GroundBounds, this, companion: true);
            FollowStreet(from, ref next);
            if (ArenaCover.HasDrop(next, Ground) || ArenaCover.Occupies(next)) return Vector3.zero;
            a.body.position = next;
            return next - from;
        }

        private void PoseAlly(Ally a, int i, Vector3 travel, float dt)
        {
            a.mesh.sharedMesh = a.rig.Advance(a.body.position, travel, a.body.eulerAngles.y, travel.magnitude > 4 * dt, false, dt);
            var pose = a.rig.RunTorso;
            var pivot = TravelerRig.Pivot;
            a.face.SetLocalPositionAndRotation(pivot + pose.position - pose.rotation * pivot, pose.rotation);
            a.kit.SetLocalPositionAndRotation(a.face.localPosition, pose.rotation);
            bool armed = i != 2 || Stage.support != Support.Civilian;
            a.weapon.gameObject.SetActive(armed);
            var model = a.gun;
            float recoil = Mathf.Clamp01(1 - (Elapsed - a.shotTime) / .18f);
            a.weapon.SetLocalPositionAndRotation(new Vector3(.09f,.14f,.19f - .047f * recoil) + pose.position,
                pose.rotation * Quaternion.Euler(-8 * recoil, 0, 0));
            float aid = !armed && metSupport ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((coverUntil - Elapsed) / 1.35f)) : 0;
            Vector3 Wrist(bool left) => armed ? a.weapon.localPosition + a.weapon.localRotation * (ArenaModels.WeaponGrip(model, left) * a.weapon.localScale.x)
                : new Vector3((left ? -1 : 1) * (.26f - .19f * aid), -.21f + .31f * aid, .12f + .28f * aid);
            a.arms.Pose(Wrist(false), Wrist(true), 0, true, torsoOffset: pose.position, torsoTurn: pose.rotation, grasp: armed ? Vector2.one : Vector2.zero);
        }
    }
}

using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private RoadVehicle nearbyCar, driverCar;

        internal void DrawTyres(Mesh patch, Material shade)
        {
            if(district==null || ArenaCamera==null) return;
            foreach(var car in district.Cars)
            {
                var t=car.Body;
                if((t.position-Player.transform.position).sqrMagnitude>196f) continue;
                for(int side=-1;side<=1;side+=2)
                for(int end=-1;end<=1;end+=2)
                {
                    Vector3 point=t.TransformPoint(side*.84f,.012f,end*1.25f);
                    point.y = StreetHeight(point) + .009f;
                    Graphics.DrawMesh(patch,Matrix4x4.TRS(point,t.rotation,new Vector3(.22f,1,.39f)),
                        shade,0,ArenaCamera,0,null,UnityEngine.Rendering.ShadowCastingMode.Off,false);
                }
            }
        }
        internal bool Driving => driverCar != null;
        internal float ForwardSpeedRatio => Driving ? Mathf.Clamp01(driverCar.Speed / driverCar.TopSpeed) : 0f;

        internal void GatherRoadTargets(Vector3 center, float range, System.Collections.Generic.List<EnemyController> result)
        {
            result.Clear();
            if (gridDirty || gridFrame != Time.frameCount) RebuildSpatialGrid();
            if (gridCount == 0) return;
            float reach = range + gridEnemyTravel;
            int right = GridX(center.x + reach), top = GridZ(center.z + reach);
            for (int z = GridZ(center.z - reach); z <= top; z++)
                for (int x = GridX(center.x - reach); x <= right; x++)
                    for (int i = gridHead[z * gridWidth + x]; i >= 0; i = gridNext[i])
                        result.Add(activeEnemies[i]);
        }

        internal void MarkRoadDisplacement(Vector3 delta) => gridEnemyTravel += delta.magnitude;

        private RoadVehicle FindCar()
        {
            if (Driving || district == null || !Player.IsGrounded || Player.IsRolling || Player.IsCrouching) return null;
            Vector3 position = Player.transform.position;
            foreach (var car in district.Cars)
            {
                Vector3 surface = car.Hull.ClosestPoint(position);
                Vector3 outward = position - surface;
                if (outward.sqrMagnitude > 1.6f * 1.6f || Mathf.Abs(position.y - car.Body.position.y - 1) > .65f) continue;
                Vector3 target = surface + outward.normalized * .05f;
                if (followCamera?.Mode == FollowCamera.CameraMode.FirstPerson)
                    target.y = car.Body.position.y + 1.40f;
                if (IsLookingAtTarget(target) && !ArenaCover.Blocks(position, target)) return car;
            }
            return null;
        }

        private void Board(RoadVehicle car)
        {
            if (car.Integrity == 0)
            {
                ShowInteractionTooltip("파손되어 운전할 수 없습니다.");
                return;
            }
            interactionTooltipUntil = pickupNoticeUntil = 0;
            bool companionLeftBehind = false;
            if (joined && WorkerOnFoot)
            {
                if ((worker.transform.position - Player.transform.position).sqrMagnitude < 16f
                    && !ArenaCover.Blocks(worker.transform.position, Player.transform.position))
                {
                    passenger = true;
                    worker.gameObject.SetActive(false);
                }
                else companionLeftBehind = true;
            }
            car.Cabin?.Enter(Player, passenger, worker ? worker.transform.position : Player.transform.position);
            driverCar = car;
            nextEngineNoise = 0;
            nearbyCar = null;
            Player.BodyVisual.gameObject.SetActive(false);
            Player.transform.SetPositionAndRotation(car.Body.position + Vector3.up, car.Body.rotation);
            actionRect = lootRect = default;
            if (companionLeftBehind) ShowInteractionTooltip("동료가 멀어 탑승하지 못했습니다.");
        }

        private void LeaveCar()
        {
            if (!Driving) return;
            driverCar.Cabin?.Leave(Player.transform.position);
            driverCar.Speed = 0;
            driverCar.Settle();
            interactionTooltipUntil = 0;
            driverCar = null;
            Audio?.StopEngine();
            Player.BodyVisual.gameObject.SetActive(true);
            followCamera?.SnapToTarget();
        }

        private void ExitVehicle()
        {
            Transform body = driverCar.Body;
            for (int i = 0; i < 4; i++)
            {
                Vector3 axis = (i < 2 ? body.right : body.forward) * (i % 2 == 0 ? -1 : 1);
                Vector3 point = body.position + axis * (i < 2 ? 1.65f : 2.65f);
                point.y = StreetHeight(point) + 1.02f;
                if (ArenaCover.Occupies(point) || !IsPlayerSpaceFree(point)
                    || ArenaCover.Blocks(point, point - axis * .55f)) continue;
                Player.transform.position = lastFootstepPosition = point;
                Player.FaceTravel(body.forward);
                if (VisualTrial.Vehicles) Player.BeginDismount(axis);
                LeaveCar();
                return;
            }
            ShowInteractionTooltip("내릴 공간이 없습니다.");
        }

        private float nextEngineNoise;
        private void Drive(float dt)
        {
            if (SurvivorInput.Use) { ExitVehicle(); return; }
            if (driverCar.Integrity > 0 && SurvivorInput.Retry)
            {
                string item = SurvivorInventory.Name(driverCar.Supply);
                bool full = driverCar.Energy >= 100;
                ShowInteractionTooltip(driverCar.Refill(inventory)
                    ? (driverCar.Electric ? "충전 완료" : "주유 완료")
                    : full ? "이미 가득 찼습니다." : item + " 필요");
            }
            Vector2 axes = SurvivorInput.DriveAxes();
            driverCar.Move(axes.y, axes.x, Mathf.Min(dt, .1f), this);
            Player.transform.SetPositionAndRotation(driverCar.Body.position + Vector3.up, driverCar.Body.rotation);
            Audio.UpdateEngine(driverCar, dt);
            if (driverCar.Powered && Time.time >= nextEngineNoise)
            {
                nextEngineNoise = Time.time + .5f;
                float load = Mathf.Abs(driverCar.Speed) / driverCar.TopSpeed;
                float radius = driverCar.Electric ? 3 + 17 * load : 12 + 28 * load;
                Vector3 source = Player.transform.position;
                GatherRoadTargets(source, radius, engineListeners);
                foreach (var enemy in engineListeners) enemy.Hear(source, radius, engine: true);
            }
        }

        private void DrawDriver(float width, float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            var panel = new Rect(width * .5f - 135, height - 75, 270, 67);
            HudPaint.DialoguePanel(panel);
            if (driverCar.Integrity == 0)
            {
                PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 6, 238, 22),
                    "차량 파손 · 운행 불가", PrototypeGUI.ObjectiveTask);
                PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 32, 238, 22),
                    SurvivorInput.Hint("F") + " 하차 후 차량을 보고 수리 · 회수", PrototypeGUI.ObjectiveTask);
                if (Time.time < interactionTooltipUntil) PrototypeGUI.Tooltip(interactionTooltip, 210, panel.y - 3);
                return;
            }
            string type = driverCar.Electric ? "전기차 · 전력" : "내연차 · 연료";
            string supply = driverCar.Electric ? "건전지 충전" : "연료통 주유";
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 2, 238, 20),
                $"{type} {Mathf.CeilToInt(driverCar.Energy)}%    {SurvivorInput.Hint("R")} {supply} ({inventory.Count(driverCar.Supply)})", PrototypeGUI.ObjectiveTask);
            HudPaint.Meter(new Rect(panel.x + 16, panel.y + 22, 238, 4), driverCar.Energy / 100,
                driverCar.Electric ? Color.cyan : HudPaint.Amber);
            string condition = $"{(driverCar.Electric ? "민첩형" : "고속형")} {driverCar.Fault}  내구도 {driverCar.Integrity}%    속도 {Mathf.RoundToInt(Mathf.Abs(driverCar.Speed) * 3.6f)} km/h";
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 26, 238, 17), condition, PrototypeGUI.ObjectiveTask);
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 44, 238, 20),
                SurvivorInput.UsingPad ? "LS 전진·후진 및 조향    X 하차" : "W/S 전진·후진    A/D 조향    " + SurvivorInput.Hint("F") + " 하차", PrototypeGUI.ObjectiveTask);
            if (Time.time < interactionTooltipUntil) PrototypeGUI.Tooltip(interactionTooltip, 210, panel.y - 3);
        }
    }
}

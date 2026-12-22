using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private RoadVehicle nearbyCar, driverCar;
        internal bool Driving => driverCar != null;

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
                if (IsLookingAtTarget(target) && !ArenaCover.Blocks(position, target)) return car;
            }
            return null;
        }

        private void Board(RoadVehicle car)
        {
            driverCar = car;
            nearbyCar = null;
            Player.BodyVisual.gameObject.SetActive(false);
            Player.transform.SetPositionAndRotation(car.Body.position + Vector3.up, car.Body.rotation);
            actionRect = lootRect = default;
        }

        private void LeaveCar()
        {
            if (!Driving) return;
            driverCar.Speed = 0;
            driverCar = null;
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
                LeaveCar();
                return;
            }
            ShowInteractionTooltip("내릴 공간이 없습니다.");
        }

        private void Drive(Keyboard keyboard, float dt)
        {
            if (keyboard == null) return;
            if (keyboard.fKey.wasPressedThisFrame) { ExitVehicle(); return; }
            if (keyboard.rKey.wasPressedThisFrame)
            {
                string item = SurvivorInventory.Name(driverCar.Supply);
                bool full = driverCar.Energy >= 100;
                ShowInteractionTooltip(driverCar.Refill(inventory)
                    ? (driverCar.Electric ? "충전 완료" : "주유 완료")
                    : full ? "이미 가득 찼습니다." : item + " 필요");
            }
            float gas = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            float turn = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
            driverCar.Move(gas, turn, Mathf.Min(dt, .1f), this);
            Player.transform.SetPositionAndRotation(driverCar.Body.position + Vector3.up, driverCar.Body.rotation);
        }

        private void DrawDriver(float width, float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            var panel = new Rect(width * .5f - 135, height - 58, 270, 50);
            HudPaint.DialoguePanel(panel);
            string type = driverCar.Electric ? "전기차 · 전력" : "내연차 · 연료";
            string supply = driverCar.Electric ? "건전지 충전" : "연료통 주유";
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 2, 238, 20),
                $"{type} {Mathf.CeilToInt(driverCar.Energy)}%    R {supply} ({inventory.Count(driverCar.Supply)})", PrototypeGUI.ObjectiveTask);
            HudPaint.Meter(new Rect(panel.x + 16, panel.y + 22, 238, 4), driverCar.Energy / 100,
                driverCar.Electric ? Color.cyan : HudPaint.Amber);
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 27, 238, 20), "W/S 전진·후진    A/D 조향    F 하차", PrototypeGUI.ObjectiveTask);
            if (Time.time < interactionTooltipUntil) PrototypeGUI.Tooltip(interactionTooltip, 210, panel.y - 3);
        }
    }
}

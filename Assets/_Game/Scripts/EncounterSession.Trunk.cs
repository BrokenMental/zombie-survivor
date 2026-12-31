using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private RoadVehicle trunkCar;
        private bool cargoSelected;
        private int bagCursor, cargoCursor;
        private string trunkNotice;
        private const int TrunkRows = 4;

        private bool WantsTrunk(RoadVehicle car) =>
            car.Integrity == 0 || car.AtRear(Player.transform.position) || SurvivorInput.Sprint;

        private string CarPrompt(RoadVehicle car)
        {
            if (car.Integrity == 0) return "파손 차량 · 수리와 회수";
            if (WantsTrunk(car)) return $"트렁크 · 수리  {car.Cargo.Count}/{car.Capacity}";
            string type = car.Electric ? "전기차" : "내연차";
            return $"{type} 탑승 · {SurvivorInput.Hint("Shift")}+{SurvivorInput.Hint("F")} 트렁크";
        }

        private void OpenTrunk(RoadVehicle car)
        {
            if (!IsRunning || Driving) return;
            OpenInventory();
            if (!InventoryOpen) return;
            trunkCar = car;
            cargoSelected = car.Integrity == 0 || inventory.Items.Count == 0;
            bagCursor = cargoCursor = 0;
            trunkNotice = null;
        }

        private void ClampTrunkSelection()
        {
            bagCursor = Mathf.Clamp(bagCursor, 0, Mathf.Max(0, inventory.Items.Count - 1));
            cargoCursor = Mathf.Clamp(cargoCursor, 0, Mathf.Max(0, trunkCar.Cargo.Count - 1));
        }

        private void TransferCargo(bool withdraw, int slot)
        {
            cargoSelected = withdraw;
            var source = withdraw ? trunkCar.Cargo : inventory.Items;
            if (slot < 0 || slot >= source.Count) return;
            string name = SurvivorInventory.Name(source[slot]);
            if (withdraw)
            {
                cargoCursor = slot;
                trunkNotice = trunkCar.Retrieve(inventory, slot)
                    ? name + " 꺼냄" : "가방이 가득 찼습니다.";
            }
            else
            {
                bagCursor = slot;
                trunkNotice = trunkCar.Store(inventory, slot) ? name + " 보관"
                    : trunkCar.Integrity == 0 ? "차량을 수리해야 새 물품을 넣을 수 있습니다." : "트렁크가 가득 찼습니다.";
            }
            ClampTrunkSelection();
        }

        private void RepairVehicle()
        {
            int before = trunkCar.Integrity;
            if (!trunkCar.Repair(inventory))
            {
                trunkNotice = before == 100 ? "이미 내구도가 가득 찼습니다." : "가방이나 트렁크에 수리 공구가 필요합니다.";
                return;
            }
            trunkNotice = $"수리 완료   {before}% → {trunkCar.Integrity}%    공구 1개 사용";
            ClampTrunkSelection();
        }

        private void ReadTrunkInput()
        {
            var pad = SurvivorInput.Pad;
            if (SurvivorInput.Use) { CloseInventory(); return; }
            if (SurvivorInput.Retry) { RepairVehicle(); return; }
            if (SurvivorInput.Press(Key.LeftArrow, pad?.dpad.left)) cargoSelected = false;
            if (SurvivorInput.Press(Key.RightArrow, pad?.dpad.right)) cargoSelected = true;
            int step = SurvivorInput.Press(Key.UpArrow, pad?.dpad.up) ? -1
                : SurvivorInput.Press(Key.DownArrow, pad?.dpad.down) ? 1 : 0;
            if (cargoSelected) cargoCursor += step;
            else bagCursor += step;
            ClampTrunkSelection();
            if (SurvivorInput.Confirm) TransferCargo(cargoSelected, cargoSelected ? cargoCursor : bagCursor);
        }

        private void DrawTrunk(float width, float height)
        {
            var panel = new Rect((width - 436f) * .5f, (height - 322f) * .5f, 436, 322);
            float x = panel.x + 14, y = panel.y;
            PrototypeGUI.Fill(new Rect(0, 0, width, height), PrototypeGUI.Backdrop);
            HudPaint.SettingsBackdrop(panel);
            string type = trunkCar.Electric ? "전기차" : "내연차";
            bool broken = trunkCar.Integrity == 0;
            string state = broken ? "파손 · 수리와 회수" : "트렁크";
            PrototypeGUI.Label(new Rect(x, y + 6, 330, 25), type + "   /   " + state + "    " + trunkCar.Fault, PrototypeGUI.Heading);
            if (PrototypeGUI.Button(new Rect(x + 343, y + 7, 65, 26), "닫기", compact: true, shortcut: SurvivorInput.Hint("Esc")))
            {
                CloseInventory();
                return;
            }
            PrototypeGUI.Label(new Rect(x, y + 39, 94, 19), $"내구도  {trunkCar.Integrity}%", PrototypeGUI.ObjectiveTask);
            HudPaint.Meter(new Rect(x + 93, y + 45, 129, 6), trunkCar.Integrity * .01f,
                broken ? HudPaint.Coral : HudPaint.Amber);
            int tools = inventory.Count(InventoryItem.RepairKit);
            foreach (var item in trunkCar.Cargo) if (item == InventoryItem.RepairKit) tools++;
            int repair = Mathf.Min(100 - trunkCar.Integrity, RoadVehicle.RepairAmount);
            string repairLabel = repair == 0 ? "수리 불필요" : $"수리 +{repair}%";
            if (PrototypeGUI.Button(new Rect(x + 234, y + 37, 174, 25),
                $"{repairLabel}  ·  공구 {tools}개", tools > 0 && repair > 0, true, "R")) RepairVehicle();

            DrawTrunkColumn(x, y + 69, false);
            DrawTrunkColumn(x + 210, y + 69, true);
            if (inventory.Items.Count > TrunkRows)
            {
                int page = bagCursor / TrunkRows;
                int pages = (inventory.Items.Count + TrunkRows - 1) / TrunkRows;
                if (page > 0 && PrototypeGUI.Button(new Rect(x, y + 226, 57, 21), "이전", compact: true))
                    bagCursor = (page - 1) * TrunkRows;
                PrototypeGUI.Label(new Rect(x + 58, y + 226, 80, 21), $"{page + 1} / {pages}", PrototypeGUI.Caption);
                if (page + 1 < pages && PrototypeGUI.Button(new Rect(x + 139, y + 226, 57, 21), "다음", compact: true))
                    bagCursor = (page + 1) * TrunkRows;
            }
            PrototypeGUI.Label(new Rect(x, y + 251, 408, 20), trunkNotice ??
                (broken ? "수리 전에는 트렁크에서 꺼내기만 가능합니다." : "수리할 때 가방의 공구를 먼저 사용합니다."), PrototypeGUI.Caption);
            PrototypeGUI.Label(new Rect(x, y + 276, 408, 15),
                SurvivorInput.UsingPad ? "방향키 선택   ·   A 이동   ·   Y 수리   ·   B 닫기"
                : "항목 클릭 또는 방향키 + Enter로 이동   ·   R 수리   ·   Esc 닫기", PrototypeGUI.Clock);
            PrototypeGUI.Label(new Rect(x, y + 294, 408, 15), "수리 시 공구 1개 사용   ·   다음 구역으로 이동하면 트렁크가 비워집니다.", PrototypeGUI.Clock);
        }

        private void DrawTrunkColumn(float x, float y, bool cargo)
        {
            var items = cargo ? trunkCar.Cargo : inventory.Items;
            int capacity = cargo ? trunkCar.Capacity : inventory.Capacity;
            int cursor = cargo ? cargoCursor : bagCursor;
            int first = cursor / TrunkRows * TrunkRows;
            string title = cargo ? "트렁크   /   꺼내기" : trunkCar.Integrity == 0 ? "가방   /   보관 불가" : "가방   /   넣기";
            PrototypeGUI.Label(new Rect(x, y, 198, 20), $"{title}    {items.Count}/{capacity}", PrototypeGUI.Caption);
            for (int row = 0; row < TrunkRows; row++)
            {
                int slot = first + row;
                var rect = new Rect(x, y + 23 + row * 33, 198, 29);
                if (slot >= capacity) break;
                if (slot >= items.Count) { PrototypeGUI.Panel(rect); continue; }
                bool selected = cargoSelected == cargo && slot == cursor;
                if (PrototypeGUI.Button(rect, SurvivorInventory.Name(items[slot]), selected, compact: true))
                {
                    TransferCargo(cargo, slot);
                    return;
                }
                if (selected) PrototypeGUI.Fill(new Rect(rect.x, rect.y + 2, 3, rect.height - 4), HudPaint.Amber);
            }
        }
    }
}

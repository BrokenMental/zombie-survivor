using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private static readonly (Clothing piece, string label, string name)[] ClothingSlots =
        {
            (Clothing.Cap, "모자", "야구 모자"),
            (Clothing.Jacket, "상의", "재킷"),
            (Clothing.Trousers, "하의", "긴바지"),
            (Clothing.Shoes, "신발", "운동화")
        };

        private void ToggleClothing(int slot)
        {
            var (piece, _, name) = ClothingSlots[slot];
            if (!inventory.Toggle(piece))
            {
                inventoryNotice = name + " 미획득";
                return;
            }
            Player.SetOutfit(inventory.HasBag, inventory.Worn);
            inventoryNotice = ((inventory.Worn & piece) == 0 ? "해제 · " : "착용 · ") + name;
        }

        private void DrawClothing(float left, float top, float width)
        {
            PrototypeGUI.Label(new Rect(left, top, width, 30f), "옷차림", PrototypeGUI.SmallHeading);
            for (int i = 0; i < ClothingSlots.Length; i++)
            {
                var (piece, label, name) = ClothingSlots[i];
                bool owned = (inventory.Owned & piece) != 0;
                bool worn = (inventory.Worn & piece) != 0;
                var cell = new Rect(left, top + 38f + i * 46f, width, 41f);
                bool hover = owned && cell.Contains(Event.current.mousePosition);
                PrototypeGUI.HudFrame(cell, worn || hover);
                if (SurvivorInput.UsingPad && selectingGear && gearIndex == i)
                    HudPaint.FocusRing(cell);
                HudPaint.ClothingIcon(new Rect(left + 6f, cell.y + 8f, 24f, 24f), piece, owned, worn);
                PrototypeGUI.Label(new Rect(left + 35f, cell.y + 4f, width - 38f, 16f), label, PrototypeGUI.ObjectiveTask);
                PrototypeGUI.Label(new Rect(left + 35f, cell.y + 20f, width - 38f, 15f),
                    owned ? name : "미획득", PrototypeGUI.HudDetail);
                if (!owned) continue;
                PrototypeGUI.Label(new Rect(cell.xMax - 44f, cell.y + 12f, 36f, 17f),
                    hover ? (worn ? "해제" : "착용") : (worn ? "착용 중" : "보관"), PrototypeGUI.VitalValue);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) ToggleClothing(i);
            }
            PrototypeGUI.Label(new Rect(left, top + 225f, width, 17f), SurvivorInput.UsingPad ? "LB 옷차림 · A 착용/해제" : "클릭 또는 1~4 · 착용/해제", PrototypeGUI.HudDetail);
        }

        private readonly List<ThrowSelection> equipment = new();
        private bool showEquipment;
        private bool RegularTab => !showProgressItems && !showEquipment;
        private int TabCount => showEquipment ? equipment.Count :
            showProgressItems ? inventory.Progress.Count : inventory.Items.Count;

        private void ListEquipment()
        {
            equipment.Clear();
            for (int i = 1; i < Weapons.SlotCount; i++) equipment.Add(new ThrowSelection(Weapons, i));
            if (Vision.HasFlashlight) equipment.Add(ThrowSelection.Light);
            if (inventory.HasBag) equipment.Add(new ThrowSelection(InventoryItem.Bag));
            AddClothing(InventoryItem.Cap);
            AddClothing(InventoryItem.Outfit);
            AddClothing(InventoryItem.Shoes);

            void AddClothing(InventoryItem item)
            {
                var pieces = SurvivorInventory.Pieces(item);
                if ((inventory.Owned & pieces) == pieces) equipment.Add(new ThrowSelection(item));
            }
        }

        private void ThrowSelected()
        {
            int i = selectedInventorySlot;
            if (i < 0 || i >= TabCount) return;
            BeginThrow(showEquipment ? equipment[i] :
                new ThrowSelection(showProgressItems ? inventory.Progress[i] : inventory.Items[i], i));
        }

        private void DrawInventory(float width, float height)
        {
            const float rowHeight = 46f;
            int rowsPerPage = RowsPerPage(height);
            IReadOnlyList<InventoryItem> contents = showProgressItems ? inventory.Progress : inventory.Items;
            int slots = RegularTab ? inventory.Capacity : Mathf.Max(TabCount, SurvivorInventory.Columns);
            int totalRows = (slots + SurvivorInventory.Columns - 1) / SurvivorInventory.Columns;
            int pageCount = (totalRows + rowsPerPage - 1) / rowsPerPage;
            inventoryPage = Mathf.Clamp(inventoryPage, 0, pageCount - 1);
            int firstSlot = inventoryPage * rowsPerPage * SurvivorInventory.Columns;
            int visibleRows = Mathf.Min(rowsPerPage, totalRows - inventoryPage * rowsPerPage);
            float panelWidth = Mathf.Min(572f, width - 20f);
            float panelHeight = Mathf.Max(266f, 142f + visibleRows * rowHeight);
            var panel = new Rect((width - panelWidth) * .5f, (height - panelHeight) * .5f, panelWidth, panelHeight);
            PrototypeGUI.Fill(new Rect(0f, 0f, width, height), PrototypeGUI.Backdrop);
            PrototypeGUI.Panel(panel, true);
            float top = panel.y + 12f;
            float gearWidth = Mathf.Clamp(panelWidth * .28f, 136f, 156f);
            DrawClothing(panel.x + 12f, top, gearWidth);
            float left = panel.x + gearWidth + 34f;
            float right = panel.xMax - 12f;
            PrototypeGUI.Fill(new Rect(left - 11f, top, 1f, panel.height - 24f), new Color(.67f, .68f, .70f, .35f));
            float tabWidth = Mathf.Min(74f, (right - left - 74f) / 3f - 4f);
            if (PrototypeGUI.Button(new Rect(left, top, tabWidth, 30f), "아이템", RegularTab, compact: true))
            { SelectInventoryTab(false); return; }
            if (PrototypeGUI.Button(new Rect(left + tabWidth + 4f, top, tabWidth, 30f), "장비", showEquipment, compact: true))
            { SelectInventoryTab(false, true); return; }
            if (PrototypeGUI.Button(new Rect(left + 2 * (tabWidth + 4f), top, tabWidth, 30f), "진행", showProgressItems, compact: true))
            { SelectInventoryTab(true); return; }
            if (PrototypeGUI.Button(new Rect(right - 66f, top, 66f, 30f), "닫기", compact: true, shortcut: SurvivorInput.UsingPad ? "B" : "I"))
            {
                CloseInventory();
                return;
            }
            PrototypeGUI.Label(new Rect(left, top + 37f, right - left, 19f), showEquipment
                ? $"장비 {TabCount}개" : showProgressItems ? $"진행 아이템 {TabCount}개"
                : $"{contents.Count} / {inventory.Capacity}칸", PrototypeGUI.Caption);

            const float gap = 5f;
            float cellWidth = (right - left - gap * (SurvivorInventory.Columns - 1)) / SurvivorInventory.Columns;
            for (int i = 0; i < visibleRows * SurvivorInventory.Columns; i++)
            {
                int slot = firstSlot + i;
                int column = i % SurvivorInventory.Columns;
                int row = i / SurvivorInventory.Columns;
                var cell = new Rect(left + column * (cellWidth + gap), top + 58f + row * rowHeight, cellWidth, rowHeight - gap);
                if (slot >= TabCount)
                    PrototypeGUI.Panel(cell);
                else if (PrototypeGUI.Button(cell, showEquipment ? equipment[slot].Name : SurvivorInventory.Name(contents[slot]), slot == selectedInventorySlot, compact: true))
                {
                    selectedInventorySlot = slot;
                    inventoryNotice = null;
                }
                if (slot == selectedInventorySlot)
                    HudPaint.FocusRing(cell);
            }

            float footer = panel.yMax - 63f;
            if (pageCount > 1)
            {
                if (inventoryPage > 0 && PrototypeGUI.Button(new Rect(right - 133f, top + 33f, 43f, 22f), "이전", compact: true))
                    MoveInventoryPage(-1);
                PrototypeGUI.Label(new Rect(right - 85f, top + 35f, 42f, 20f), $"{inventoryPage + 1}/{pageCount}", PrototypeGUI.Caption);
                if (inventoryPage + 1 < pageCount && PrototypeGUI.Button(new Rect(right - 43f, top + 33f, 43f, 22f), "다음", compact: true))
                    MoveInventoryPage(1);
            }
            if (selectedInventorySlot >= 0 && selectedInventorySlot < TabCount)
            {
                float x = RegularTab ? right - 176f : right - 64f;
                if (PrototypeGUI.Button(new Rect(x, footer, 60f, 24f), "던지기", true, compact: true))
                {
                    ThrowSelected();
                    return;
                }
            }
            if (RegularTab && selectedInventorySlot >= 0 && selectedInventorySlot < contents.Count)
            {
                InventoryItem selected = contents[selectedInventorySlot];
                if (selected == InventoryItem.Water && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = WaterNotice();
                if (selected == InventoryItem.Snack && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = SnackNotice();
                if (selected == InventoryItem.Stone && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = "정면으로 던져 소리 내기";
                if (selected == InventoryItem.RepairKit && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = $"차 뒤에서 {SurvivorInput.Hint("F")} · 내구도 최대 +{RoadVehicle.RepairAmount}%";
                if (selected == InventoryItem.TraumaKit && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = "특수 구급함 · 체력 최대 70 회복";
                if (selected != InventoryItem.Stone && SurvivorInventory.CanUse(selected)
                    && PrototypeGUI.Button(new Rect(right - 112f, footer, 52f, 24f), "사용", true, compact: true))
                {
                    UseSelectedInventoryItem(selected);
                    if (!InventoryOpen) return;
                }
                if (selectedInventorySlot >= 0
                    && PrototypeGUI.Button(new Rect(right - 54f, footer, 54f, 24f), "버리기", compact: true))
                {
                    inventory.ConsumeAt(selectedInventorySlot);
                    selectedInventorySlot = -1;
                    inventoryNotice = null;
                }
            }
            if (!SurvivorInput.UsingPad && string.IsNullOrEmpty(inventoryNotice) && ActionBindings.ThrowShortcutAvailable)
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29f, right - left, 21f),
                    selectedInventorySlot >= 0 ? "B · 선택한 물건 던지기" :
                    "플레이 중 B · 장착 무기 또는 맨손일 때 돌멩이", PrototypeGUI.Caption);
            if (SurvivorInput.UsingPad && string.IsNullOrEmpty(inventoryNotice))
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29, right - left, 21), "RB 탭 · X 던지기 · A 사용 · Y 버리기", PrototypeGUI.Clock);
            if (!string.IsNullOrEmpty(inventoryNotice))
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29f, right - left, 21f), inventoryNotice, PrototypeGUI.Caption);
        }

        private void SelectInventoryTab(bool progress, bool gear = false)
        {
            showEquipment = gear;
            showProgressItems = progress;
            inventoryPage = 0;
            selectedInventorySlot = -1;
            inventoryNotice = null;
        }

        private void MoveInventoryPage(int direction)
        {
            inventoryPage += direction;
            selectedInventorySlot = -1;
            inventoryNotice = null;
        }

        private bool BeforeStreet => CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !leftStartingHotel;

        private string SnackNotice() => BeforeStreet ? "거리로 나간 뒤 사용할 수 있습니다."
            : SnackRemaining > 0f ? "간식 효과가 남아 있습니다."
            : $"간식 · {SnackDuration}초간 달리기 소모 25% 감소";

        private string WaterNotice() => BeforeStreet ? "거리로 나간 뒤 사용할 수 있습니다."
            : Campaign && water < 100 ? "생수 · 수분 +60 / 스태미나 회복"
            : Player.WaterRecovery <= 0f ? "스태미나가 가득 찼습니다."
            : $"생수 · 스태미나 +{Player.WaterRecovery:0.#}";

        private void UseSelectedInventoryItem(InventoryItem item)
        {
            if (selectedInventorySlot < 0 || selectedInventorySlot >= inventory.Items.Count
                || inventory.Items[selectedInventorySlot] != item) return;
            if (item == InventoryItem.Stone)
            {
                ThrowSelected();
                return;
            }
            if (item == InventoryItem.Decoy)
            {
                CloseInventory();
                DeployDecoy(selectedInventorySlot);
                return;
            }
            switch (item)
            {
                case InventoryItem.Snack:
                    inventoryNotice = SnackNotice();
                    if (!TryEatSnack()) return;
                    inventoryNotice = "사용 · " + inventoryNotice;
                    break;
                case InventoryItem.Water:
                    inventoryNotice = WaterNotice();
                    if (BeforeStreet || (!Player.DrinkWater() && !(Campaign && water < 100))) return;
                    if (Campaign) water = Mathf.Min(100, water + 60);
                    inventoryNotice = "사용 · " + inventoryNotice;
                    break;
                case InventoryItem.Battery:
                    if (!Vision.TryAddBattery(50f)) { inventoryNotice = "손전등 배터리가 가득 찼습니다."; return; }
                    inventoryNotice = "사용 · 건전지";
                    break;
                case InventoryItem.Medkit:
                case InventoryItem.TraumaKit:
                    if (!PlayerHealth.Heal(item == InventoryItem.TraumaKit ? 70 : 35) && !(Campaign && wounds > 0))
                    {
                        inventoryNotice = "체력이 가득 찼습니다.";
                        return;
                    }
                    if (Campaign) wounds = 0;
                    inventoryNotice = "사용 · " + SurvivorInventory.Name(item);
                    break;
                default:
                    return;
            }
            inventory.ConsumeAt(selectedInventorySlot);
            Player.QueueItemGesture(item);
            selectedInventorySlot = -1;
        }

        private void DrawFullMap(float width, float height)
        {
            Rect map = explorationMap.FullRect;
            PrototypeGUI.Fill(new Rect(0, 0, width, height), PrototypeGUI.Backdrop);
            var header = new Rect(map.x, map.y - 25f, map.width, 23f);
            PrototypeGUI.Panel(header, true);
            PrototypeGUI.Label(new Rect(header.x + 7f, header.y, 80f, header.height), ArenaDistrict.ThemeName(CurrentTheme), PrototypeGUI.ObjectiveTask);
            PrototypeGUI.Label(header, SurvivorInput.UsingPad ? "LT/RT 확대 · LS 이동" : Application.isMobilePlatform ? "두 손가락 확대 · 드래그 이동" : "휠 확대 · 드래그 이동", PrototypeGUI.Clock);
            PrototypeGUI.Label(new Rect(header.xMax - 32f, header.y, 29f, header.height), "북 ↑", PrototypeGUI.HudDetail);
            explorationMap.Draw(map, Player.transform.position, true, routeReceived ? RescuePoint : null);
            Rect close = PrototypeGUI.MapCloseButton;
            PrototypeGUI.HudFrame(close, true);
            PrototypeGUI.ControlLabel(close, "닫기", false, SurvivorInput.UsingPad ? "B" : "M / " + PrototypeGUI.EscapeKeyLabel);
        }
    }
}

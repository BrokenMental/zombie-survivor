using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    // Labels for the new controls live together so translations can replace them later.
    internal static class OptionText
    {
        internal static readonly string[] Names = { "그래픽 품질", "큰 글자", "고대비 배경", "섬광 완화", "시점 감도", "상하 반전", "성능 표시" };
        internal static readonly string[] Quality = { "자동", "절전", "균형", "고화질" };
        internal const string Title = "화면 및 조작";
        internal const string Continue = "구역 시작부터 이어하기";
        internal static string Toggle(bool value) => value ? "켬" : "끔";
    }

    public sealed partial class EncounterSession
    {
        private bool optionsOpen;
        private bool bindingsOpen;
        private int bindingSlot = -1;
        private int bindingIndex;
        private static readonly string[] Actions = { "상호작용·하차", "줍기", "구르기", "점프", "앉기", "무기 교체", "엎드리기" };
        private int optionIndex;
        private int gearIndex;
        private bool selectingGear;
        private float sampleTime;
        private int sampleCount;
        private string metricsLabel;

        private void ReadPanelControls()
        {
            var pad = SurvivorInput.Pad;
            if (bindingsOpen)
            {
                if (SurvivorInput.Back)
                {
                    if (bindingSlot < 0) bindingsOpen = false;
                    bindingSlot = -1;
                }
                else if (bindingSlot >= 0)
                {
                    var keyboard = Keyboard.current;
                    if (keyboard != null)
                        foreach (var key in keyboard.allKeys)
                            if (key.wasPressedThisFrame && ActionBindings.Assign(bindingSlot, key.keyCode))
                            {
                                ActionBindings.Save();
                                bindingSlot = -1;
                                break;
                            }
                }
                else
                {
                    int length = ActionBindings.Count;
                    if (SurvivorInput.Press(Key.UpArrow, pad?.dpad.up)) bindingIndex = (bindingIndex + length - 1) % length;
                    if (SurvivorInput.Press(Key.DownArrow, pad?.dpad.down)) bindingIndex = (bindingIndex + 1) % length;
                    if (SurvivorInput.Confirm) bindingSlot = bindingIndex;
                }
                return;
            }
            if (optionsOpen)
            {
                if (SurvivorInput.Back) { optionsOpen = false; return; }
                if (SurvivorInput.Press(Key.Tab, null)) { bindingsOpen = true; return; }
                int count = OptionText.Names.Length;
                if (SurvivorInput.Press(Key.UpArrow, pad?.dpad.up)) optionIndex = (optionIndex + count - 1) % count;
                if (SurvivorInput.Press(Key.DownArrow, pad?.dpad.down)) optionIndex = (optionIndex + 1) % count;
                if (SurvivorInput.Confirm || SurvivorInput.Press(Key.RightArrow, pad?.dpad.right))
                    RuntimeOptions.Change(optionIndex);
                return;
            }
            if (SurvivorInput.Back) { CloseSettings(); return; }
            if (SurvivorInput.Press(Key.Tab, pad?.buttonNorth))
            {
                optionsOpen = true;
                cameraMenuOpen = false;
                volumeMouseDrag = false;
                volumeTouch = -1;
                return;
            }
            if (pad != null)
            {
                if (pad.buttonSouth.wasPressedThisFrame) { CloseSettings(); return; }
                if (pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame)
                    Audio.SetMasterVolume(Mathf.Clamp(Audio.MasterVolume + (pad.dpad.right.wasPressedThisFrame ? 5 : -5), 0, 100));
                if (pad.buttonWest.wasPressedThisFrame) Audio.SetMuted(!Audio.Muted);
                if (pad.rightShoulder.wasPressedThisFrame && followCamera != null)
                    followCamera.SetMode(CameraModes[((int)followCamera.Mode + 1) % CameraModes.Length]);
                if (Vision.HasFlashlight && pad.leftTrigger.wasPressedThisFrame) Vision.CycleFlashlightMount();
                if (Vision.HasFlashlight && pad.rightTrigger.wasPressedThisFrame) Vision.CycleFlashlightStrength();
            }
            ReadSettingsInput();
        }

        private void DrawOptions(float width, float height)
        {
            var panel = new Rect((width - 312) * .5f, (height - 330) * .5f, 312, 330);
            HudPaint.SettingsBackdrop(panel);
            if (bindingsOpen)
            {
                PrototypeGUI.Label(new Rect(panel.x, panel.y + 6, 312, 26), "키보드 설정", PrototypeGUI.Heading);
                for (int i = 0; i < ActionBindings.Count; i++)
                {
                    var button = new Rect(panel.x + 12, panel.y + 35 + i * 32, 288, 29);
                    string key = bindingSlot == i ? "키 입력 대기" : ActionBindings.Name(i);
                    if (PrototypeGUI.Button(button, Actions[i] + "    " + key, i == bindingIndex))
                        bindingSlot = bindingIndex = i;
                    if (i == bindingIndex) PrototypeGUI.Fill(new Rect(button.x, button.y, 3, button.height), HudPaint.Amber);
                }
                PrototypeGUI.Label(new Rect(panel.x, panel.y + 259, 312, 20),
                    bindingSlot < 0 ? "Enter 선택 · 중복 키는 서로 교환" : "미사용 영문 키 · Ctrl · Space / Esc 취소", PrototypeGUI.Clock);
                if (PrototypeGUI.Button(new Rect(panel.x + 12, panel.y + 287, 140, 30), "기본값 복원"))
                {
                    bindingSlot = -1;
                    ActionBindings.Reset();
                    ActionBindings.Save();
                }
                if (PrototypeGUI.Button(new Rect(panel.x + 160, panel.y + 287, 140, 30), "돌아가기"))
                {
                    bindingSlot = -1;
                    bindingsOpen = false;
                }
                return;
            }
            PrototypeGUI.Label(new Rect(panel.x, panel.y + 6, panel.width, 26), OptionText.Title, PrototypeGUI.Heading);
            for (int i = 0; i < OptionText.Names.Length; i++)
            {
                var row = new Rect(panel.x + 12, panel.y + 38 + i * 32, 288, 28);
                string value = i switch
                {
                    0 => RuntimeOptions.Selected == RuntimeOptions.Quality.Automatic
                        ? $"자동 ({OptionText.Quality[(int)RuntimeOptions.Effective]})" : OptionText.Quality[(int)RuntimeOptions.Selected],
                    1 => OptionText.Toggle(RuntimeOptions.LargeText),
                    2 => OptionText.Toggle(RuntimeOptions.Contrast),
                    3 => OptionText.Toggle(RuntimeOptions.Steady),
                    4 => $"{50 + RuntimeOptions.LookSpeed * 25}%",
                    5 => OptionText.Toggle(RuntimeOptions.Invert),
                    _ => OptionText.Toggle(RuntimeOptions.Metrics)
                };
                PrototypeGUI.HudFrame(row, false);
                if (i == optionIndex) PrototypeGUI.Fill(new Rect(row.x, row.y, 3, row.height), HudPaint.Amber);
                PrototypeGUI.Label(new Rect(row.x + 10, row.y, 148, 28), OptionText.Names[i], PrototypeGUI.ObjectiveTask);
                PrototypeGUI.Label(new Rect(row.x + 155, row.y, 120, 28), value, PrototypeGUI.Caption);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                {
                    optionIndex = i;
                    RuntimeOptions.Change(i);
                }
            }
            PrototypeGUI.Label(new Rect(panel.x, panel.y + 263, 312, 18), SurvivorInput.UsingPad
                ? "방향키 선택 · A 변경 · B 돌아가기" : "↑ ↓ 선택 · Enter 변경 · Esc 돌아가기", PrototypeGUI.Clock);
            if (PrototypeGUI.Button(new Rect(panel.x + 12, panel.y + 287, 140, 30), "키 설정 (Tab)")) bindingsOpen = true;
            if (PrototypeGUI.Button(new Rect(panel.x + 160, panel.y + 287, 140, 30), "돌아가기")) optionsOpen = false;
        }

        private void UpdatePerformanceDisplay()
        {
            if (!RuntimeOptions.Metrics || !IsRunning) { sampleCount = 0; sampleTime = 0; return; }
            sampleTime += Time.unscaledDeltaTime;
            sampleCount++;
            if (sampleTime < .5f) return;
            metricsLabel = $"{sampleCount / sampleTime:F0} FPS   {sampleTime * 1000 / sampleCount:F1} ms   {ActiveCount}마리";
            sampleCount = 0;
            sampleTime = 0;
        }

        private void ReadPadInventory(Gamepad pad)
        {
            if (pad == null) return;
            if (pad.leftShoulder.wasPressedThisFrame)
            {
                selectingGear = !selectingGear;
                selectedInventorySlot = -1;
                inventoryNotice = null;
            }
            if (pad.rightShoulder.wasPressedThisFrame)
            {
                selectingGear = false;
                SelectInventoryTab(!showProgressItems);
            }
            int dx = pad.dpad.right.wasPressedThisFrame ? 1 : pad.dpad.left.wasPressedThisFrame ? -1 : 0;
            int dy = pad.dpad.down.wasPressedThisFrame ? 1 : pad.dpad.up.wasPressedThisFrame ? -1 : 0;
            if (selectingGear)
            {
                gearIndex = Mathf.Clamp(gearIndex + dy, 0, ClothingSlots.Length - 1);
                if (pad.buttonSouth.wasPressedThisFrame) ToggleClothing(gearIndex);
                return;
            }
            int perPage = RowsPerPage(PrototypeGUI.Height) * SurvivorInventory.Columns;
            if (showProgressItems)
            {
                inventoryPage = Mathf.Clamp(inventoryPage + dx, 0, Mathf.Max(0, (inventory.Progress.Count - 1) / perPage));
                return;
            }
            if (inventory.Items.Count == 0) return;
            int previousSlot = selectedInventorySlot;
            if (selectedInventorySlot < 0) selectedInventorySlot = 0;
            else selectedInventorySlot = Mathf.Clamp(selectedInventorySlot + dx + dy * SurvivorInventory.Columns,
                0, inventory.Items.Count - 1);
            if (previousSlot != selectedInventorySlot) inventoryNotice = null;
            inventoryPage = selectedInventorySlot / perPage;
            var item = inventory.Items[selectedInventorySlot];
            if (pad.buttonSouth.wasPressedThisFrame && SurvivorInventory.CanUse(item))
                UseSelectedInventoryItem(item);
            else if (pad.buttonNorth.wasPressedThisFrame)
            {
                inventory.ConsumeAt(selectedInventorySlot);
                selectedInventorySlot = -1;
                inventoryNotice = null;
            }
        }

        private static int RowsPerPage(float height) => Mathf.Max(1, Mathf.FloorToInt((height - 166f) / 46f));
    }
}

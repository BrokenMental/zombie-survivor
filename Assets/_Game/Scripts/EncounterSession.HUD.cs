using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private void OnGUI()
        {
            if (PlayerHealth == null) return;
            if (State == SessionState.Ready || lightsOnRemaining > 0f)
            {
                PrototypeGUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 1f - OpeningBrightness));
                if (!SettingsOpen && !WaitingForQuakeReaction) return;
            }
            playerHit.Draw();
            using (new PrototypeGUI(true))
            {
                if (IsRunning && Event.current.type == EventType.Repaint)
                {
                    DrawEnemyHealthBars();
                    DrawStructureHealthBars();
                }
                DrawHUD();
            }
        }

        private void DrawEnemyHealthBars()
        {
            const float width = 28f;
            const float height = 6f;
            Vector3 cameraPos = ArenaCamera.transform.position;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                var enemy = activeEnemies[i];
                if (enemy.Health.IsDead || !enemy.VisibleToPlayer || !Vision.CanShowEnemyMarker(enemy.transform.position)) continue;
                Vector3 head = enemy.transform.position + Vector3.up * 1.35f;
                Vector3 screen = ArenaCamera.WorldToScreenPoint(head);
                if (screen.z <= 0) continue;
                Vector2 point = PrototypeGUI.FromScreen(screen);
                if (point.x < 0 || point.x > PrototypeGUI.Width || point.y < 0 || point.y > PrototypeGUI.Height)
                    continue;
                if (ArenaCover.Blocks(cameraPos, head)) continue;

                var bar = new Rect(point.x - width / 2f, point.y - height, width, height);
                float fraction = (float)enemy.Health.Current / enemy.Health.Maximum;
                HudPaint.Meter(bar, fraction, HudPaint.Coral);
            }
        }

        private void DrawHUD()
        {
            float width = PrototypeGUI.Width;
            float height = PrototypeGUI.Height;
            if (SettingsOpen)
            {
                DrawSettings(width, height);
                return;
            }
            if (ShowContinue)
            {
                DrawContinue(width, height);
                return;
            }
            if (WaitingForQuakeReaction)
            {
                if (checkpoints?.Unavailable == true)
                    PrototypeGUI.Label(new Rect(0, 32, width, 30), "저장 기록을 읽을 수 없습니다 · 파일 또는 버전을 확인하세요", PrototypeGUI.Caption);
                DrawDialogueBox(width, height, "주인공", openingDialogue.Visible, showControls: true);
                return;
            }
            if (MapOpen)
            {
                DrawFullMap(width, height);
                return;
            }
            if (InventoryOpen)
            {
                if (trunkCar != null) DrawTrunk(width, height);
                else DrawInventory(width, height);
                return;
            }
            if (IsRunning && IsLobbyScenePlaying)
            {
                if (lobbyStage == LobbyStage.Speaking)
                    DrawDialogueBox(width, height, "주인공", openingDialogue.Visible, showControls: true);
                return;
            }
            if (IsRunning && IntroPlaying)
            {
                DrawIntroOverlay(width, height);
                return;
            }
            int currentHp = PlayerHealth.Current;
            int maxHp = PlayerHealth.Maximum;
            int elapsedSec = Mathf.FloorToInt(Elapsed);
            if (currentHp != hudHp || maxHp != hudMaxHp)
            {
                // Keep the solid fill exact. Only the lost portion lingers, on the combat clock.
                damageTrailStart = currentHp < hudHp && maxHp == hudMaxHp ? (float)hudHp / maxHp : 0f;
                damageTrailTime = Time.time;
                hudHp = currentHp;
                hudMaxHp = maxHp;
                hudHealthText = $"{currentHp}/{maxHp}";
            }
            int stamina = Mathf.CeilToInt(100f * Player.Stamina / PlayerController.MaxStamina);
            int snackSeconds = Mathf.CeilToInt(SnackRemaining);
            if (hudSnackSeconds != snackSeconds)
            {
                hudSnackSeconds = snackSeconds;
                hudSnackText = snackSeconds > 0 ? $"{snackSeconds}초" : null;
            }
            if (hudStamina != stamina)
            {
                hudStamina = stamina;
                hudStaminaText = $"{stamina}%";
            }
            if (elapsedSec != hudTime)
            {
                hudTime = elapsedSec;
                hudTimeText = $"{elapsedSec / 60:00}:{elapsedSec % 60:00}";
                int remaining = Mathf.Max(0, Mathf.CeilToInt(SurvivalDuration) - elapsedSec);
                objectiveTimer = remaining == 0 ? "구조 가능" : $"남은 시간  {remaining / 60:00}:{remaining % 60:00}";
            }
            DrawStatus(currentHp, maxHp);
            if (IsRunning && biteVignetteActive)
            {
                DrawBiteVignetteOverlay(width, height);
                return;
            }
            if (IsRunning)
            {
                Rect settings = PrototypeGUI.SettingsButton;
                PrototypeGUI.StatusControl(settings, "설정", PrototypeGUI.EscapeKeyLabel);
                if (GUI.Button(settings, GUIContent.none, GUIStyle.none)) OpenSettings();
                PrototypeGUI.StatusControl(PrototypeGUI.InventoryButton, "아이템", "I");
                DrawMiniMap();
                if (RuntimeOptions.Metrics && metricsLabel != null)
                {
                    var stats = new Rect(width * .5f - 66, PrototypeGUI.MiniMap.y, 132, 17);
                    HudPaint.DialoguePanel(stats);
                    PrototypeGUI.Label(stats, metricsLabel, PrototypeGUI.Clock);
                }
                if (routeDisplay > 0 && Event.current.type == EventType.Repaint)
                    DrawRouteMessage(width, height, false);
                if (Driving)
                {
                    if (GUI.Button(PrototypeGUI.InventoryButton, GUIContent.none, GUIStyle.none)) OpenInventory();
                    if (GUI.Button(PrototypeGUI.MiniMap, GUIContent.none, GUIStyle.none)) OpenMap();
                    DrawDriver(width, height);
                    return;
                }
                if (ShowSupply && Event.current.type == EventType.Repaint) DrawSupply();
                bool low = Player.IsCrouching || Player.IsHiding || Player.IsResting;
                PrototypeGUI.HudControl(PrototypeGUI.CrouchButton, low ? "일어서기" : "앉기", low, shortcut: "C");
                PrototypeGUI.HudControl(PrototypeGUI.JumpButton, Player.IsHanging ? "손 놓기" : "점프", shortcut: PrototypeGUI.ControlKeyLabel);
                float recovery = Player.FallRecoveryRemaining;
                int rollTenths = Mathf.CeilToInt(Mathf.Max(recovery, Player.RollCooldownRemaining) * 10f);
                if (rollTenths != hudRollTenths)
                {
                    hudRollTenths = rollTenths;
                    hudRollStatus = rollTenths > 0 ? $"{rollTenths * .1f:F1}초" : null;
                }
                PrototypeGUI.HudControl(PrototypeGUI.SprintButton, "달리기", shortcut: PrototypeGUI.ShiftKeyLabel,
                    status: recovery > 0f ? hudRollStatus : null);
                PrototypeGUI.HudControl(PrototypeGUI.RollButton, "구르기", shortcut: "X", status: hudRollStatus);
                if (Vision.CanToggleFlashlight || (Vision.HasFlashlight && Vision.IsNight))
                {
                    int pct = Mathf.CeilToInt(Vision.Battery);
                    string lampLabel = !Vision.HasBattery ? "배터리 방전"
                        : Vision.FlashlightOn ? $"손전등 끄기 {pct}%" : $"손전등 켜기 {pct}%";
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightButton, lampLabel,
                        Vision.FlashlightOn, shortcut: "L");
                }
                if (DecoyCount > 0)
                    PrototypeGUI.HudControl(PrototypeGUI.DecoyButton, $"유인기 ({DecoyCount})", true, shortcut: "T");
                if (Vision.HasFlashlight)
                {
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightMountButton, "위치 · " + FlashlightMountLabel(Vision.Mount),
                        Vision.FlashlightOn, shortcut: "K");
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightStrengthButton, "세기 · " + FlashlightStrengthLabel(Vision.Strength),
                        Vision.FlashlightOn, shortcut: "J");
                }
                if (Weapons != null) weaponSwitchDisplay.Draw(PrototypeGUI.SwitchButton, Weapons);
                if (Event.current.type == EventType.Repaint)
                {
                    if (!IsPlayerGrabbed) DrawBottomGuidance(width, height);
                }
                if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson)
                    PrototypeGUI.Fill(new Rect(width * .5f - 2f, height * .5f - 2f, 4f, 4f), PrototypeGUI.Accent);
                if (IsPlayerGrabbed) DrawGrabPrompt(width, height);
            }
            if (!IsRunning)
            {
                string result = State == SessionState.Won ? (CanAdvance ? "구역 통과" : "대사관 구조 완료") : "생존 실패";
                float left = width * .5f - 140f;
                float top = height * .5f - 102f;
                PrototypeGUI.Panel(new Rect(left, top, 280f, 211f), true);
                PrototypeGUI.Label(new Rect(left + 18f, top + 9f, 240f, 25f), result, PrototypeGUI.Heading);
                PrototypeGUI.Label(new Rect(left + 18f, top + 34f, 240f, 21f), $"생존 {Elapsed:F1}초   처치 {Kills}마리", PrototypeGUI.Caption);
                if (CanAdvance && PrototypeGUI.Button(new Rect(left + 18f, top + 61f, 244f, 35f), "다음 구역", true, shortcut: PrototypeGUI.EnterKeyLabel)) AdvanceToNextMap();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 104f, 244f, 39f), "다시 시작", shortcut: "R")) Restart();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 151f, 244f, 39f), "처음부터", shortcut: SurvivorInput.UsingPad ? "B" : null)) ReturnToTitle();
            }
        }

        public static Rect KeyboardPanel => PrototypeGUI.ShortcutPanel((KeyboardHelp.Length + 1) / 2);

        private bool OverlapsGuidance(Rect rect)
        {
            if (rect.Overlaps(PrototypeGUI.ObjectivePanel)) return true;
            if (Application.isMobilePlatform)
                return rect.yMax > PrototypeGUI.ObjectivePanel.yMin
                    && (rect.yMax > PrototypeGUI.Height - 31f || rect.xMax > PrototypeGUI.CrouchButton.xMin);
            return (ShowsMovementHelp && rect.Overlaps(KeyboardPanel))
                || rect.Overlaps(actionRect) || rect.Overlaps(lootRect)
                || rect.yMax > PrototypeGUI.Height - 31f
                || (rect.yMax > PrototypeGUI.CrouchButton.yMin && rect.xMax > PrototypeGUI.CrouchButton.xMin);
        }

        private void DrawBottomGuidance(float width, float height)
        {
            var interaction = FindInteraction();
            var pickup = FindPickup();
            DrawNearbyIndicators(interaction, pickup);
            Vector3 pos = Player.transform.position;
            Vector3 anchor = facingService ? district.ServiceButton : facingWorker ? WorkerAnchor :
                interaction.container?.Target ?? interaction.rest?.Target ?? interaction.light?.Target
                ?? interaction.vertical?.ControlTarget(pos) ?? interaction.window?.ApproachTarget(pos)
                ?? interaction.door?.Target ?? interaction.generator?.ButtonTarget ?? interaction.prop?.Target
                ?? (interaction.television ? district.TvButtonTarget : nearbyCar?.Anchor ?? pos);
            actionRect = ObjectPrompt(anchor, interaction.prompt, "F", default);
            lootRect = ObjectPrompt(pickup.item?.Target ?? pos, pickup.prompt, "G", actionRect);
            if (interaction.prompt != null)
                PrototypeGUI.PromptControl(actionRect, "F", interaction.prompt);
            if (pickup.item != null)
                PrototypeGUI.PromptControl(lootRect, "G", pickup.prompt);
            if (district != null && Player.IsGrounded
                && (!Application.isMobilePlatform || (interaction.prompt == null && pickup.item == null))) DrawObjective();
            if (PowerOn && Player.transform.position.y >= 4.5f)
            {
                Vector3 beacon = ArenaCamera.WorldToScreenPoint(RescuePoint + Vector3.up * 13.5f);
                if (beacon.z > 0f)
                {
                    Vector2 point = PrototypeGUI.FromScreen(beacon);
                    if (Application.isMobilePlatform ? point.y < PrototypeGUI.ObjectivePanel.yMin
                        : !OverlapsGuidance(new Rect(point.x - 3f, point.y - 3f, 6f, 6f)))
                        HudPaint.Dot(point, 6f, HudPaint.Amber);
                }
            }

            // Short notices replace the key guide, keeping clickable actions available.
            float bottom = height - (Application.isMobilePlatform ? 115f : 6f);
            if (warnedAttacker != null) PrototypeGUI.Tooltip(breachWarning, 320f, bottom);
            else if (Time.unscaledTime < vitalTipUntil) DrawVitalTip(bottom);
            else if (Time.time < interactionTooltipUntil) PrototypeGUI.Tooltip(interactionTooltip, 320f, bottom);
            else if (Player.IsElevatorWaiting) PrototypeGUI.Tooltip("엘리베이터 문 닫히는 중…", 250f, bottom);
            else if (Time.time < dialogueUntil && !string.IsNullOrEmpty(timedDialogue.Visible))
            {
                if (dialogueSpeaker == "나레이션") PrototypeGUI.Tooltip(timedDialogue.Visible, 340f, bottom);
                else DrawDialogueBox(width, height, dialogueSpeaker, timedDialogue.Visible, showControls: false);
            }
            else if (Time.time < pickupNoticeUntil) PrototypeGUI.Tooltip(pickupNotice, 240f, bottom);
            else if (ShowsMovementHelp) DrawMovementHelp(bottom);
        }

        private void LateUpdate()
        {
            // Keep the advance key consumed through WeaponController.Update (Space switches weapons).
            if (lobbyStage == LobbyStage.Closing && IsRunning) FinishLobbyScene();
            if (IsRunning)
            {
                explorationMap.Track(Player.transform.position);
                explorationMap.Discover(this, district);
                if (Weapons != null) weaponSwitchDisplay.Advance(Weapons, Time.unscaledDeltaTime);
                Audio.UpdatePositions();
            }
            if (district != null && followCamera != null)
                district.UpdateStoreyCutaway(Player.transform.position, followCamera.Mode == FollowCamera.CameraMode.Overview);
        }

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
                    PrototypeGUI.Fill(new Rect(cell.x, cell.y, 3, cell.height), HudPaint.Amber);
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

        private void DrawInventory(float width, float height)
        {
            const float rowHeight = 46f;
            int rowsPerPage = RowsPerPage(height);
            IReadOnlyList<InventoryItem> contents = showProgressItems ? inventory.Progress : inventory.Items;
            int slots = showProgressItems ? Mathf.Max(contents.Count, SurvivorInventory.Columns) : inventory.Capacity;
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
            if (PrototypeGUI.Button(new Rect(left, top, 74f, 30f), "아이템", !showProgressItems, compact: true))
                SelectInventoryTab(false);
            if (PrototypeGUI.Button(new Rect(left + 80f, top, 74f, 30f), "진행", showProgressItems, compact: true))
                SelectInventoryTab(true);
            if (PrototypeGUI.Button(new Rect(right - 66f, top, 66f, 30f), "닫기", compact: true, shortcut: SurvivorInput.UsingPad ? "B" : "I"))
            {
                CloseInventory();
                return;
            }
            // Repaint the selected tab with its own grid on the next GUI event.
            if (contents != (showProgressItems ? inventory.Progress : inventory.Items)) return;
            PrototypeGUI.Label(new Rect(left, top + 37f, right - left, 19f), showProgressItems
                ? (contents.Count == 0 ? "진행 아이템 없음" : $"진행 아이템 {contents.Count}개")
                : $"{contents.Count} / {inventory.Capacity}칸", PrototypeGUI.Caption);

            const float gap = 5f;
            float cellWidth = (right - left - gap * (SurvivorInventory.Columns - 1)) / SurvivorInventory.Columns;
            for (int i = 0; i < visibleRows * SurvivorInventory.Columns; i++)
            {
                int slot = firstSlot + i;
                int column = i % SurvivorInventory.Columns;
                int row = i / SurvivorInventory.Columns;
                var cell = new Rect(left + column * (cellWidth + gap), top + 58f + row * rowHeight, cellWidth, rowHeight - gap);
                if (slot >= contents.Count)
                    PrototypeGUI.Panel(cell);
                else if (showProgressItems)
                    PrototypeGUI.Control(cell, SurvivorInventory.Name(contents[slot]), compact: true);
                else if (PrototypeGUI.Button(cell, SurvivorInventory.Name(contents[slot]), slot == selectedInventorySlot, compact: true))
                {
                    selectedInventorySlot = slot;
                    inventoryNotice = null;
                }
                if (!showProgressItems && slot == selectedInventorySlot)
                    PrototypeGUI.Fill(new Rect(cell.x + 4, cell.yMax - 4, cell.width - 8, 2), HudPaint.Amber);
            }

            float footer = panel.yMax - 63f;
            if (pageCount > 1)
            {
                if (inventoryPage > 0 && PrototypeGUI.Button(new Rect(left, footer, 43f, 24f), "이전", compact: true))
                    MoveInventoryPage(-1);
                PrototypeGUI.Label(new Rect(left + 48f, footer + 3f, 42f, 20f), $"{inventoryPage + 1}/{pageCount}", PrototypeGUI.Caption);
                if (inventoryPage + 1 < pageCount && PrototypeGUI.Button(new Rect(left + 90f, footer, 43f, 24f), "다음", compact: true))
                    MoveInventoryPage(1);
            }
            if (!showProgressItems && selectedInventorySlot >= 0 && selectedInventorySlot < contents.Count)
            {
                InventoryItem selected = contents[selectedInventorySlot];
                if (selected == InventoryItem.Water && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = WaterNotice();
                if (selected == InventoryItem.Snack && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = SnackNotice();
                if (selected == InventoryItem.RepairKit && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = $"차 뒤에서 {SurvivorInput.Hint("F")} · 내구도 최대 +{RoadVehicle.RepairAmount}%";
                if (selected == InventoryItem.TraumaKit && string.IsNullOrEmpty(inventoryNotice))
                    inventoryNotice = "특수 구급함 · 체력 최대 70 회복";
                if (SurvivorInventory.CanUse(selected)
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
            if (SurvivorInput.UsingPad && string.IsNullOrEmpty(inventoryNotice))
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29, right - left, 21), "방향키 선택 · RB 탭 · A 사용 · Y 버리기", PrototypeGUI.Clock);
            if (!string.IsNullOrEmpty(inventoryNotice))
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29f, right - left, 21f), inventoryNotice, PrototypeGUI.Caption);
        }

        private void SelectInventoryTab(bool progress)
        {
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
            : Player.WaterRecovery <= 0f ? "스태미나가 가득 찼습니다."
            : $"생수 · 스태미나 +{Player.WaterRecovery:0.#}";

        private void UseSelectedInventoryItem(InventoryItem item)
        {
            if (selectedInventorySlot < 0 || selectedInventorySlot >= inventory.Items.Count
                || inventory.Items[selectedInventorySlot] != item) return;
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
                    if (BeforeStreet || !Player.DrinkWater()) return;
                    inventoryNotice = "사용 · " + inventoryNotice;
                    break;
                case InventoryItem.Battery:
                    if (!Vision.TryAddBattery(50f)) { inventoryNotice = "손전등 배터리가 가득 찼습니다."; return; }
                    inventoryNotice = "사용 · 건전지";
                    break;
                case InventoryItem.Medkit:
                case InventoryItem.TraumaKit:
                    if (!PlayerHealth.Heal(item == InventoryItem.TraumaKit ? 70 : 35))
                    {
                        inventoryNotice = "체력이 가득 찼습니다.";
                        return;
                    }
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

        private int lastMapDistance = -1;
        private string mapDistance;

        private Rect SupplyPanel => new(PrototypeGUI.MiniMap.x,
            PrototypeGUI.MiniMap.yMax + (routeDisplay > 0 ? 151 : 4), 98, 36);
        private bool ShowSupply => Weapons != null && !Weapons.IsUnarmed && !Driving;
        private (WeaponSettings weapon, int loaded, int spare, int condition, bool reload, bool pad) lastSupply;
        private string supplyTitle, supplyDetail;

        private void DrawSupply()
        {
            var supply = Weapons.Supply;
            var panel = SupplyPanel;
            var key = (Weapons.ActiveWeapon, supply.Loaded, supply.Reserve, supply.Condition, supply.Reloading, SurvivorInput.UsingPad);
            if (key != lastSupply)
            {
                lastSupply = key;
                var weapon = Weapons.ActiveWeapon;
                string button = SurvivorInput.UsingPad ? "↓" : "R";
                supplyTitle = WeaponController.WeaponName(Weapons.ModelFor(weapon)) +
                    (weapon.magazineSize > 0 ? $"   {supply.Loaded} / {supply.Reserve}" : "   휩쓸기");
                supplyDetail = Weapons.Broken ? $"파손 · {button} 공구 수리" : supply.Reloading ? "재장전 중" :
                    weapon.magazineSize > 0 && supply.Loaded + supply.Reserve == 0 ? "탄약 소진 · 교체" :
                    $"내구 {supply.Condition}" + (supply.Loaded < weapon.magazineSize && supply.Reserve > 0 ? $"   {button} 장전" : "");
            }
            HudPaint.DialoguePanel(panel);
            PrototypeGUI.Label(new Rect(panel.x + 6, panel.y + 1, 88, 15), supplyTitle, PrototypeGUI.ObjectiveTask);
            PrototypeGUI.Label(new Rect(panel.x + 6, panel.y + 15, 88, 14), supplyDetail, PrototypeGUI.HudDetail);
            HudPaint.Meter(new Rect(panel.x + 6, panel.yMax - 6, 86, 3),
                supply.Reloading ? supply.ReloadProgress : (float)supply.Condition / Weapons.ActiveWeapon.durability,
                supply.Reloading ? Color.cyan : supply.Condition < 4 ? HudPaint.Coral : HudPaint.Amber);
        }

        private void DrawMiniMap()
        {
            Rect mini = PrototypeGUI.MiniMap;
            float size = PrototypeGUI.MiniMapSize;
            PrototypeGUI.HudFrame(mini, false);
            explorationMap.Draw(new Rect(mini.x + 4, mini.y + 4, size, size),
                Player.transform.position, false, routeReceived ? RescuePoint : null);
            if (routeReceived)
            {
                int meters = Mathf.CeilToInt(Vector3.ProjectOnPlane(RescuePoint - Player.transform.position, Vector3.up).magnitude);
                if (lastMapDistance != meters)
                {
                    lastMapDistance = meters;
                    mapDistance = $"{meters}m";
                }
                PrototypeGUI.Label(new Rect(mini.x, mini.yMax - 17, mini.width - 39, 15), mapDistance, PrototypeGUI.Clock);
            }
            var map = new Rect(mini.xMax - 40, mini.yMax - 17, 38, 15);
            PrototypeGUI.HudFrame(map, mini.Contains(Event.current.mousePosition));
            PrototypeGUI.ControlLabel(map, "지도", true, "M");
        }

        private void DrawStatus(int currentHp, int maxHp)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect panel = PrototypeGUI.VitalsPanel;
            PrototypeGUI.HudFrame(panel, false);
            float health = (float)currentHp / maxHp;
            float progress = Mathf.InverseLerp(.12f, .60f, Time.time - damageTrailTime);
            float trail = Mathf.SmoothStep(damageTrailStart, health, progress);
            var half = new Rect(panel.x, panel.y, panel.width * .5f, panel.height);
            DrawVital(half, true, hudHealthText, health, trail, health <= .25f);
            half.x = panel.center.x;
            DrawVital(half, false, hudStaminaText,
                Player.Stamina / PlayerController.MaxStamina, 0f, Player.StaminaExhausted);

            Rect weather = PrototypeGUI.WeatherPanel;
            PrototypeGUI.HudFrame(weather, false);
            PrototypeGUI.Label(PrototypeGUI.StatusClock, hudTimeText, PrototypeGUI.StatusText);
            DrawSkyIcons();
        }

        private void DrawVitalTip(float bottom)
        {
            string name = showHealthTip ? "체력" : Player.StaminaExhausted ? "스태미나 소진" : "스태미나";
            if (!showHealthTip && SnackRemaining > 0f) name += " · 간식 · 달리기 소모 25% 감소";
            float size = 22f + name.Length * 9f;
            float left = (PrototypeGUI.Width - size) * .5f;
            var tip = new Rect(left, bottom - 20f, size, 20f);
            PrototypeGUI.HudFrame(tip, false);
            Color tint = showHealthTip ? HudPaint.Coral : Player.StaminaExhausted ? HudPaint.Amber : HudPaint.Silver;
            PrototypeGUI.Fill(new Rect(left + 7f, tip.y + 6f, 2f, 8f), tint);
            PrototypeGUI.Label(new Rect(left + 14f, tip.y, tip.width - 16f, tip.height), name, PrototypeGUI.HudDetail);
        }

        private void DrawVital(Rect panel, bool health, string value, float fraction, float trail, bool warning)
        {
            float y = panel.center.y;
            var bar = new Rect(panel.x + 20f, y - 2f, panel.width - 63f, 4f);
            if (!health && hudSnackSeconds > 0)
            {
                PrototypeGUI.Label(new Rect(bar.x, y - 6f, 26f, 12f), hudSnackText, PrototypeGUI.VitalValue);
                bar.xMin += 29f;
            }
            if (health) bar.position += Audio.HeartbeatShake;
            float pulse = warning && IsRunning ? .5f + .5f * Mathf.Sin(Time.time * 7f) : 0f;
            HudPaint.Vital(bar, new Vector2(panel.x + 10f, y), health, fraction, trail, warning, pulse);
            Color before = GUI.color;
            if (warning) GUI.color = health ? HudPaint.Coral : HudPaint.Amber;
            PrototypeGUI.Label(new Rect(panel.xMax - 39f, y - 5.5f, 32f, 11f), value, PrototypeGUI.VitalValue);
            GUI.color = before;
        }

        private void DrawSkyIcons()
        {
            if (hudSkyIcons == null) hudSkyIcons = Resources.Load<Texture2D>("HudSkyIcons");
            if (hudSkyIcons == null) return;

            float phase = PlayerVision.TimeIconPhase(Elapsed);
            int first = Mathf.FloorToInt(phase);
            float blend = phase - first;
            Rect icon = PrototypeGUI.SkyIconRect(Elapsed);
            Color previous = GUI.color;
            DrawSkyIcon(icon, first, new Color(1f, 1f, 1f, 1f - blend));
            if (blend > 0f) DrawSkyIcon(icon, first + 1, new Color(1f, 1f, 1f, blend));
            if (CurrentTheme != ArenaDistrict.Theme.SeasidePromenade)
            {
                int weatherIcon = CurrentTheme == ArenaDistrict.Theme.HarborMarket ? 4 : 5;
                Rect badge = PrototypeGUI.WeatherBadgeRect(icon);
                DrawSkyIcon(badge, weatherIcon, Color.Lerp(Color.white, new Color(.68f, .81f, 1f), Mathf.Clamp01(phase - 2f)));
            }
            GUI.color = previous;
        }

        private void DrawSkyIcon(Rect rect, int index, Color tint)
        {
            const float tile = 1f / 6f;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, hudSkyIcons, new Rect(index * tile, 0f, tile, 1f), true);
        }

        private static readonly (string input, string action)[] KeyboardHelp =
        {
            ("WASD", "이동"),
            ("Q/E", "시점"),
            ("Shift", "달리기"),
            ("X", "구르기"),
            ("Ctrl", "점프"),
            ("C", "앉기"),
            ("Z", "엎드리기"),
            ("F", "열기 · 사용"),
            ("G", "줍기"),
            ("Space", "무기 교체"),
            ("M", "지도"),
            ("I", "아이템"),
            ("L", "손전등")
        };

        private static readonly (string input, string action)[] TouchHelp =
        {
            ("왼쪽 드래그", "이동"),
            ("오른쪽 드래그", "시점 조절"),
            ("달리기 누르기", "이동 중 달리기"),
            ("가까이서 열기", "물건 찾기"),
            ("바라보고 줍기", "물건 획득")
        };

        private bool ShowsMovementHelp =>
            (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteCompleted)
            || (Player.IsMoving && !IsPlayerGrabbed && Time.time >= dialogueUntil);

        private void DrawMovementHelp(float bottom)
        {
            bool touch = Application.isMobilePlatform && !SurvivorInput.UsingPad;
            var help = touch ? TouchHelp : KeyboardHelp;
            const int columns = 2;
            float row = touch ? 10f : PrototypeGUI.ShortcutRowHeight;
            int rows = (help.Length + 1) / columns;
            float height = 4f + row * rows;
            var panel = touch ? new Rect(PrototypeGUI.Width * .5f - 120f, bottom - height, 240f, height) : KeyboardPanel;
            float cell = (panel.width - (touch ? 0f : 6f)) / columns;
            HudPaint.GuidancePanel(panel);
            for (int i = 0; i < help.Length; i++)
            {
                float x = panel.x + (touch ? 0f : 4f) + cell * (touch ? i % columns : i / rows);
                float y = panel.y + (touch ? 2f : 3f) + row * (touch ? i / columns : i % rows);
                float key = touch ? 48f : 24f;
                PrototypeGUI.Label(new Rect(x, y, key, row), SurvivorInput.Hint(help[i].input), PrototypeGUI.HelpKey);
                string action = Player.IsHanging && help[i].input == "Ctrl" ? "손 놓기" : help[i].action;
                PrototypeGUI.Label(new Rect(x + key + 4f, y, cell - key - 5f, row), action, PrototypeGUI.HelpAction);
            }
        }

        internal bool TryStartGrab(EnemyController enemy)
        {
            if (enemy == null || !CanGrabPlayer) return false;
            Player.StopCrawlForGrab();
            GrabbingEnemy = enemy;
            GrabStruggle = .12f;
            grabStartedAt = Time.time;
            nextBiteAt = Time.time + .65f;
            lastStruggleTapAt = float.NegativeInfinity;
            Vector3 toEnemy = Vector3.ProjectOnPlane(enemy.transform.position - Player.transform.position, Vector3.up);
            grabFacing = toEnemy.sqrMagnitude > .001f ? toEnemy.normalized : Player.transform.forward;
            Player.FaceTravel(grabFacing);
            Vector3 holdPos = Player.transform.position + grabFacing * .72f;
            holdPos.y = enemy.transform.position.y;
            enemy.transform.SetPositionAndRotation(holdPos, Quaternion.LookRotation(-grabFacing));
            Audio?.PlayZombieAttack(enemy);
            return true;
        }

        public void RegisterStruggleTap()
        {
            if (!IsPlayerGrabbed) return;
            GrabStruggle = Mathf.Clamp01(GrabStruggle + .20f);
            lastStruggleTapAt = Time.time;
            Audio?.PlayImpact(GrabbingEnemy.transform.position, melee: true);
            if (GrabStruggle >= 1f) ReleaseGrab(shoved: true);
        }

        internal void ReleaseGrab(bool shoved)
        {
            var enemy = GrabbingEnemy;
            GrabbingEnemy = null;
            GrabStruggle = 0f;
            if (shoved && enemy != null)
            {
                enemy.ApplyGrabBreak(grabFacing, knockback: 2.6f, stunDuration: 1.35f);
                nextGrabAllowedAt = Time.time + 3.5f;
            }
        }

        private void UpdateGrab(float dt)
        {
            if (GrabbingEnemy == null) return;
            if (!IsRunning || !GrabbingEnemy.gameObject.activeSelf || GrabbingEnemy.Health.IsDead)
            {
                ReleaseGrab(false);
                return;
            }
            GrabStruggle = Mathf.Max(0f, GrabStruggle - .14f * dt);
            Player.FaceTravel(grabFacing);
            Vector3 holdPos = Player.transform.position + grabFacing * (.72f + StrugglePulse * .12f);
            holdPos.y = GrabbingEnemy.transform.position.y;
            GrabbingEnemy.transform.SetPositionAndRotation(holdPos, Quaternion.LookRotation(-grabFacing));
            if (Time.time >= nextBiteAt)
            {
                nextBiteAt = Time.time + .95f;
                Audio?.PlayZombieAttack(GrabbingEnemy);
                PlayerHealth.TakeDamage(GrabbingEnemy.ContactDamage, Health.HitRegion.UpperBody);
                if (!IsRunning) ReleaseGrab(false);
            }
        }

        private static Rect GrabButtonRect(float width, float height)
        {
            if (!Application.isMobilePlatform)
                return new Rect(width * .5f - 58f, height - 42f, 116f, 30f);
            float bw = Mathf.Min(210f, width - 48f);
            return new Rect((width - bw) * .5f, height - (height >= 520f ? 214f : 112f), bw, 44f);
        }

        private void DrawGrabPrompt(float width, float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect btn = GrabButtonRect(width, height);
            bool mobile = Application.isMobilePlatform;
            Rect panel = mobile ? new Rect(btn.x - 16f, btn.y - 54f, btn.width + 32f, btn.height + 66f)
                : new Rect(btn.x - 8f, btn.y - 34f, btn.width + 16f, btn.height + 42f);
            PrototypeGUI.HudFrame(panel, false);
            PrototypeGUI.Fill(new Rect(panel.x + 8f, panel.y + 1f, panel.width - 16f, 1.5f), HudPaint.Coral);
            PrototypeGUI.Label(new Rect(btn.x, panel.y + 5f, btn.width, 16f),
                "좀비에게 붙잡혔습니다!", mobile ? PrototypeGUI.SmallHeading : PrototypeGUI.ObjectiveTask);
            Rect bar = new Rect(btn.x, panel.y + (mobile ? 30f : 23f), btn.width, mobile ? 12f : 6f);
            HudPaint.Meter(bar, GrabStruggle, Color.Lerp(new Color(.95f, .42f, .24f), PrototypeGUI.Accent, GrabStruggle));
            float pulse = StrugglePulse * 3f;
            Rect animatedBtn = new Rect(btn.x - pulse, btn.y - pulse * .5f, btn.width + pulse * 2f, btn.height + pulse);
            PrototypeGUI.HudControl(animatedBtn, "뿌리치기 (연타)", true, SurvivorInput.UsingPad ? "A / X" :
                SurvivorInput.Hint("F") + " / " + SurvivorInput.Hint(PrototypeGUI.SpaceKeyLabel));
        }

        private bool TryFindBiteRoute(out Vector3 victimStart, out Vector3 biterStart, out Vector3 direction)
        {
            // Prefer the player's view. Behind a corner, cut to a clear tracking shot.
            biteTrackingOffset = Vector3.zero;
            return FindStreetRun(false, out victimStart, out biterStart, out direction)
                || FindStreetRun(true, out victimStart, out biterStart, out direction);
        }

        private bool FindStreetRun(bool tracking, out Vector3 victimStart, out Vector3 biterStart, out Vector3 direction)
        {
            victimStart = biterStart = direction = default;
            Vector3 playerPosition = Player.transform.position;
            Vector3 viewer = ArenaCamera.transform.position;
            Vector3 eye = playerPosition + Vector3.up * .5f;
            Vector3 facing = Vector3.ProjectOnPlane(ArenaCamera.transform.forward, Vector3.up).normalized;
            if (facing == Vector3.zero) facing = Player.TravelFacing;
            // Search beyond the next block only when the nearby streets are obstructed.
            for (int ring = 0; ring < (tracking ? 11 : 5); ring++)
            {
                int distance = ring < 5 ? 25 - ring * 3 : 28 + (ring - 5) * 3;
                for (int angle = 0; angle < 12; angle++)
                {
                    int alternating = (angle + 1) / 2 * (angle % 2 == 0 ? -1 : 1);
                    Vector3 radial = Quaternion.AngleAxis(alternating * 30f, Vector3.up) * facing;
                    if (!TryActorFloor(playerPosition + radial * distance, false, out Vector3 end)) continue;
                    if (!tracking)
                    {
                        if (ArenaCover.Blocks(eye, end + Vector3.up * .4f)) continue;
                        Vector3 screen = ArenaCamera.WorldToViewportPoint(end + Vector3.up * .2f);
                        if (screen.z <= 0f || screen.x < .12f || screen.x > .88f || screen.y < .12f || screen.y > .88f) continue;
                    }
                    for (int lane = 0; lane < 8; lane++)
                    {
                        // Prefer a crossing route; also consider diagonals around street corners.
                        Vector3 along = Quaternion.AngleAxis(90f + lane * 45f, Vector3.up) * radial;
                        if (!TryActorFloor(end - along * 11.2f, false, out Vector3 biter)
                            || Vector3.ProjectOnPlane(biter - playerPosition, Vector3.up).sqrMagnitude
                                < BiteSpawnMinDistance * BiteSpawnMinDistance
                            || ArenaCover.Occupies(biter) || !Concealed(biter)
                            || !TryActorFloor(biter + along * 2.4f, false, out Vector3 victim)
                            || !Concealed(victim)
                            || !ArenaCover.CanTraverse(biter, victim) || !ArenaCover.CanTraverse(victim, end)) continue;
                        if (tracking)
                        {
                            Vector3 side = Vector3.Cross(Vector3.up, along) * 4.5f;
                            if (!ClearTrackingLane(biter, end, side))
                            {
                                side = -side;
                                if (!ClearTrackingLane(biter, end, side)) continue;
                            }
                            biteTrackingOffset = side + Vector3.up * .8f;
                        }
                        else
                        {
                            Vector3 reveal = Vector3.Lerp(biter, end, .70f);
                            if (ArenaCover.OccludesActor(viewer, reveal, ArenaCover.BodyRadius)
                                || ArenaCover.OccludesActor(viewer, reveal + along, ArenaCover.BodyRadius)) continue;
                        }
                        victimStart = victim;
                        biterStart = biter;
                        direction = along;
                        return true;
                    }
                }
            }
            return false;

            bool Concealed(Vector3 point) =>
                (tracking && Vector3.Dot(ArenaCamera.transform.forward, point - viewer) < -2f)
                || ArenaCover.OccludesActor(viewer, point, ArenaCover.BodyRadius);
        }

        private static bool ClearTrackingLane(Vector3 start, Vector3 end, Vector3 side)
        {
            return ArenaCover.CanTraverse(start, start + side)
                && ArenaCover.CanTraverse(start + side, end + side)
                && ArenaCover.CanTraverse(end, end + side)
                && ArenaCover.CanTraverse(start, end + side)
                && ArenaCover.CanTraverse(end, start + side);
        }

        private bool TryStartBiteVignette()
        {
            if (EnemyPrefab == null || Player.BodyVisual == null || !Player.BodyVisual.TryGetComponent(out MeshRenderer bodyRenderer)
                || !TryFindBiteRoute(out Vector3 victimStart, out Vector3 biterStart, out biteVignetteDir)) return false;
            Material mat = bodyRenderer.sharedMaterial;

            vignetteVictim = new GameObject("Vignette survivor", typeof(MeshFilter), typeof(MeshRenderer));
            vignetteVictim.transform.SetParent(transform, false);
            vignetteVictim.transform.SetPositionAndRotation(victimStart, Quaternion.LookRotation(biteVignetteDir));
            vignetteVictimMesh = vignetteVictim.GetComponent<MeshFilter>();
            vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
            vignetteVictim.GetComponent<MeshRenderer>().sharedMaterial = mat;
            vignetteVictimArms = new TravelerArms(vignetteVictim.transform, mat, dockWorker: true);
            vignetteVictimRig = new TravelerRig(vignetteVictim.transform, ArenaModels.DockWorker);
            var face = ArenaModels.AddTravelerFace(vignetteVictim.transform, mat, ArenaModels.DockWorker.Face, "Survivor face");
            vignetteVictimFace = face.sharedMaterial;
            vignetteVictimFaceTransform = face.transform;

            vignetteZombie = RentEnemy();
            vignetteZombie.Spawn(this, FastSettings != null ? FastSettings : Settings, biterStart, cinematic: true);
            vignetteZombie.transform.rotation = Quaternion.LookRotation(biteVignetteDir);
            vignetteZombiePhase = 0f;
            Player.SetSurprisedExpression(false);
            Player.SetPhonePose(PlayerController.PhonePoseMode.None);

            biteVignetteTriggered = true;
            biteVignetteActive = true;
            biteActorsRevealed = false;
            biteRevealViewpoint = ArenaCamera.transform.position;
            biteVignetteElapsed = 0f;
            biteVignetteStage = 0;
            timedDialogue.Begin(null);
            typedBiteStage = -1;
            UpdateBiteDialogue(0f);
            TraceEnemyArrival("vignette concealed entry", vignetteZombie);
            return true;
        }

        private void UpdateBiteVignette(float dt)
        {
            if (vignetteVictim == null || vignetteZombie == null)
            {
                FinishBiteVignette();
                return;
            }
            biteVignetteElapsed += dt;
            if (biteVignetteElapsed < BiteRunTime)
            {
                // Beat 1: Fleeing civilian sprints across the street with a fast zombie chasing.
                Vector3 victimTravel = MoveVignetteActor(vignetteVictim.transform, biteVignetteDir * (4f * dt));
                Vector3 victim = vignetteVictim.transform.position;
                var rig = vignetteVictimRig;
                vignetteVictimMesh.sharedMesh = rig.Advance(victim, victimTravel, vignetteVictim.transform.eulerAngles.y, true, false, dt);
                PoseVignetteFace(rig.RunTorso);
                float stride = Mathf.Sin(rig.Phase * Mathf.PI * 2f) * .28f;
                vignetteVictimArms.Pose(new Vector3(.27f, -.12f + stride * .42f, .16f + stride),
                    new Vector3(-.27f, -.12f - stride * .42f, .16f - stride), 0f, true,
                    torsoOffset: rig.RunTorso.position, torsoTurn: rig.RunTorso.rotation);

                Vector3 toVictim = Vector3.ProjectOnPlane(victim - vignetteZombie.transform.position, Vector3.up);
                Vector3 zDir = toVictim.sqrMagnitude > .01f ? toVictim.normalized : biteVignetteDir;
                float step = Mathf.Min(5.2f * dt, Mathf.Max(0f, toVictim.magnitude - BiteContactDistance));
                Vector3 zombieTravel = MoveVignetteActor(vignetteZombie.transform, zDir * step);
                vignetteZombie.transform.rotation = Quaternion.LookRotation(zDir);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombiePose(EnemySettings.EnemyKind.Runner, zombieTravel.magnitude, ref vignetteZombiePhase));

                Vector3 biter = vignetteZombie.transform.position;
                if (biteTrackingOffset != Vector3.zero)
                {
                    Vector3 center = (victim + biter) * .5f;
                    followCamera?.SetCinematicShot(center + biteTrackingOffset, center, snap: !biteActorsRevealed);
                    biteActorsRevealed = true;
                    return;
                }
                bool victimVisible = biteActorsRevealed || !ArenaCover.OccludesActor(biteRevealViewpoint, victim, ArenaCover.BodyRadius);
                if (!biteActorsRevealed && victimVisible && !ArenaCover.OccludesActor(biteRevealViewpoint, biter, ArenaCover.BodyRadius))
                {
                    biteActorsRevealed = true;
                    biteRevealTime = biteVignetteElapsed;
                    TraceEnemyArrival("vignette actors entering view", vignetteZombie);
                }
                if (victimVisible)
                {
                    Vector3 aim = (biteActorsRevealed ? (victim + biter) * .5f : victim) + Vector3.up * .18f;
                    float zoom = biteActorsRevealed
                        ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .72f, biteVignetteElapsed - biteRevealTime))
                        : 0f;
                    followCamera?.SetCinematicShot(biteRevealViewpoint, aim, fieldOfView: Mathf.Lerp(48f, 18f, zoom));
                }
                return;
            }
            if (biteVignetteElapsed < 4.4f)
            {
                // Beat 2: Zombie grabs and bites the civilian, who then collapses.
                bool cutToBite = biteVignetteStage < 1;
                if (cutToBite)
                {
                    biteVignetteStage = 1;
                    Audio?.PlayImpact(vignetteVictim.transform.position, melee: true);
                }
                Vector3 vPos = vignetteVictim.transform.position;
                Vector3 zPos = vPos - biteVignetteDir * BiteContactDistance;
                Vector3 approach = Vector3.ProjectOnPlane(zPos - vignetteZombie.transform.position, Vector3.up);
                MoveVignetteActor(vignetteZombie.transform, Vector3.ClampMagnitude(approach, 2.8f * dt));
                vignetteZombie.transform.rotation = Quaternion.LookRotation(biteVignetteDir);
                float biteCycle = Mathf.Repeat((biteVignetteElapsed - BiteRunTime) * 1.7f, 1f);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombieGrabPose(EnemySettings.EnemyKind.Runner, biteCycle));
                float shake = Mathf.Sin(biteVignetteElapsed * 30f) * 10f;
                if (biteVignetteElapsed < 3.86f)
                {
                    vignetteVictim.transform.rotation = Quaternion.LookRotation(-biteVignetteDir) * Quaternion.Euler(-12f, shake, shake * .5f);
                    vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
                    PoseVignetteFace(Pose.identity);
                    vignetteVictimArms.Pose(new Vector3(.16f, .20f + .06f * biteCycle, .47f),
                        new Vector3(-.18f, .11f, .38f + .06f * biteCycle), 0f, true);
                }
                else CollapseVignetteVictim(Mathf.InverseLerp(3.86f, 4.4f, biteVignetteElapsed));
                Vector3 center = (vPos + vignetteZombie.transform.position) * .5f;
                Vector3 side = Vector3.Cross(Vector3.up, biteVignetteDir);
                if (Vector3.Dot(side, ArenaCamera.transform.position - center) < 0f) side = -side;
                Vector3 aim = center - Vector3.up * .16f;
                Vector3 shot = ArenaCover.CameraPosition(aim, center + side * 3.85f + Vector3.up * .8f);
                if ((shot - aim).sqrMagnitude < 4f)
                    shot = ArenaCover.CameraPosition(aim, center - side * 3.85f + Vector3.up * .8f);
                followCamera?.SetCinematicShot(shot, aim, snap: cutToBite);
                return;
            }
            if (biteVignetteElapsed < 6.4f)
            {
                // Beat 3: Civilian stays collapsed on the street; biting zombie snaps toward player and roars ("캬악!") in close-up.
                bool cutToRoar = biteVignetteStage < 2;
                if (cutToRoar)
                {
                    biteVignetteStage = 2;
                    CollapseVignetteVictim(1f);
                    Audio?.PlayImpact(vignetteZombie.transform.position, melee: false);
                }
                Vector3 zPos = vignetteZombie.transform.position;
                Vector3 towardPlayer = Vector3.ProjectOnPlane(Player.transform.position - zPos, Vector3.up);
                Vector3 zForward = towardPlayer.sqrMagnitude > .01f ? towardPlayer.normalized : Vector3.back;
                vignetteZombie.transform.rotation = Quaternion.LookRotation(zForward);
                float roarPhase = Mathf.Clamp01((biteVignetteElapsed - 4.4f) / 1.4f);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombieAttackPose(EnemySettings.EnemyKind.Runner, .28f + roarPhase * .22f));
                Vector3 zHead = zPos + Vector3.up * .48f;
                followCamera?.SetCinematicShot(zHead + zForward * 1.45f + Vector3.up * .06f, zHead, snap: cutToRoar);
                return;
            }
            if (biteVignetteElapsed < 8.1f)
            {
                // Beat 4: Silent close-up of the protagonist's surprised expression (no self-talk).
                bool cutToPlayer = biteVignetteStage < 3;
                if (cutToPlayer)
                {
                    biteVignetteStage = 3;
                    Vector3 toZombie = Vector3.ProjectOnPlane(vignetteZombie.transform.position - Player.transform.position, Vector3.up);
                    if (toZombie.sqrMagnitude > .01f) Player.FaceTravel(toZombie);
                    Player.SetSurprisedExpression(true);
                }
                Vector3 face = Player.transform.position + Vector3.up * .46f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.forward;
                followCamera?.SetCinematicShot(face + front * .95f + Vector3.up * .02f, face - Vector3.up * .02f, snap: cutToPlayer);
                return;
            }
            if (biteVignetteElapsed < 10.8f)
            {
                // Beat 5: Emergency SMS arrives on the smartphone showing the evacuation location.
                if (biteVignetteStage < 4)
                {
                    biteVignetteStage = 4;
                    ReceiveRoute();
                    Player.SetPhonePose(PlayerController.PhonePoseMode.LookAtScreen);
                    Audio?.PlaySwitchClick(Player.transform.position);
                }
                Vector3 face = Player.transform.position + Vector3.up * .40f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, front).normalized;
                followCamera?.SetCinematicShot(face + front * 1.05f + side * .28f + Vector3.up * .05f, face - Vector3.up * .08f);
                return;
            }
            FinishBiteVignette();
        }

        private static readonly (string speaker, string text)[] BiteLines =
        {
            ("생존자", "살려주세요!! 제발 누가 좀 도와줘요—!"),
            ("생존자", "으아악!! 놔— 물렸어…!"),
            ("좀비", "캬악—!!"),
            default,
            ("긴급 재난문자 · 탈출 위치", "[대피 안내] 생존자 확인. 구조 지점으로 이동하십시오. 첨부 약도의 깃발을 확인하세요.")
        };

        private void UpdateBiteDialogue(float dt)
        {
            if (typedBiteStage != biteVignetteStage)
            {
                typedBiteStage = biteVignetteStage;
                biteDialogue.Begin(BiteLines[typedBiteStage].text);
            }
            // Leave time to read the evacuation message before the cinematic ends.
            biteDialogue.Advance(biteVignetteStage == 4 ? dt * 1.7f : dt);
        }

        private void DrawBiteVignetteOverlay(float width, float height)
        {
            if (biteVignetteStage == 4 && Event.current.type == EventType.Repaint)
            {
                DrawRouteMessage(width, height, true);
                const float pillW = 240f;
                HudPaint.DialoguePanel(new Rect((width - pillW) * .5f, 40f, pillW, 28f));
                PrototypeGUI.Label(new Rect((width - pillW) * .5f + 12f, 44f, pillW - 24f, 20f), "긴급 재난문자 수신 · 대사관 구조팀", PrototypeGUI.Caption);
            }
            if (typedBiteStage == biteVignetteStage && biteVignetteStage != 3)
                DrawDialogueBox(width, height, BiteLines[biteVignetteStage].speaker, biteDialogue.Visible, showControls: false);
            if (PrototypeGUI.Button(new Rect(width - 82f, 40f, 66f, 24f), "건너뛰기", compact: true))
                FinishBiteVignette();
        }

        private void FinishBiteVignette()
        {
            if (!biteVignetteActive) return;
            if (vignetteVictim != null && biteVignetteStage < 2)
                CollapseVignetteVictim(1f);
            EnemyController biter = vignetteZombie;
            vignetteZombie = null;
            CleanupBiteVignette(destroyVictim: false);
            biteVignetteCompleted = true;
            if (!routeReceived) ReceiveRoute();
            followCamera?.ClearCinematicShot();
            if (Player != null)
            {
                Player.SetSurprisedExpression(false);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
            }
            if (biter != null && IsRunning && Player != null)
            {
                spawnCount++;
                biter.ContinueVignetteChase(Player.transform.position, vignetteZombiePhase);
                TraceEnemyArrival("vignette handoff", biter);
            }
            else if (biter != null) biter.gameObject.SetActive(false);
            nextSpawn = 1.2f;
        }

        private Vector3 MoveVignetteActor(Transform actor, Vector3 displacement)
        {
            Vector3 from = actor.position;
            Vector3 to = ArenaCover.Move(from, displacement, GroundBounds, null);
            FollowStreet(from, ref to);
            actor.position = to;
            return Vector3.ProjectOnPlane(to - from, Vector3.up);
        }

        private void CollapseVignetteVictim(float progress)
        {
            if (!vignetteVictimFalling)
            {
                vignetteVictimFalling = true;
                vignetteFallStart = vignetteVictim.transform.position;
                vignetteFallRotation = vignetteVictim.transform.rotation;
            }
            Vector3 groundPose = vignetteFallStart + Vector3.down * .84f;
            Quaternion lying = Quaternion.LookRotation(biteVignetteDir) * Quaternion.Euler(88f, 0f, 12f);
            float t = Mathf.SmoothStep(0f, 1f, progress);
            vignetteVictim.transform.SetPositionAndRotation(Vector3.Lerp(vignetteFallStart, groundPose, t),
                Quaternion.Slerp(vignetteFallRotation, lying, t));
            vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
            PoseVignetteFace(Pose.identity);
            vignetteVictimArms.Pose(Vector3.Lerp(new Vector3(.16f, .20f, .47f), new Vector3(.41f, -.22f, .07f), t),
                Vector3.Lerp(new Vector3(-.18f, .11f, .38f), new Vector3(-.35f, -.08f, .10f), t), 0f, true);
        }

        private void PoseVignetteFace(Pose torso)
        {
            Vector3 hip = TravelerRig.Pivot;
            vignetteVictimFaceTransform.SetLocalPositionAndRotation(hip + torso.position - torso.rotation * hip, torso.rotation);
        }

        private void CleanupBiteVignette(bool destroyVictim)
        {
            biteVignetteActive = false;
            biteVignetteElapsed = 0f;
            biteVignetteStage = 0;
            if (destroyVictim)
            {
                if (vignetteVictim != null) Destroy(vignetteVictim);
                vignetteVictim = null;
                vignetteVictimMesh = null;
                vignetteVictimArms?.Dispose();
                vignetteVictimArms = null;
                vignetteVictimRig?.Dispose();
                vignetteVictimRig = null;
                if (vignetteVictimFace != null) Destroy(vignetteVictimFace);
                vignetteVictimFace = null;
                vignetteVictimFaceTransform = null;
                vignetteVictimFalling = false;
            }
            if (vignetteZombie != null) vignetteZombie.gameObject.SetActive(false);
            vignetteZombie = null;
        }

        private bool IntroLineReady => introStep == 0 ? !seatedLineRead && roomScan >= 1.90f
            : (introStep != 1 || district.TvIsOn)
            && (introStep != 3 || Player.HasAnsweredPhone);

        private void AdvanceIntroStep()
        {
            if (introStep == 0 && !seatedLineRead)
            {
                if (!introLineStarted)
                {
                    introStepElapsed = SeatTime;
                    return;
                }
                if (openingDialogue.Complete()) return;
                seatedLineRead = true;
                introLineStarted = false;
                return;
            }
            if (introStep != 0 && (!introLineStarted || openingDialogue.Complete())) return;
            introLineStarted = false;
            introStep++;
            introStepElapsed = 0f;
            if (introStep >= IntroLines.Length)
            {
                SkipIntro();
                return;
            }
            ApplyIntroBeatChoreography();
        }

        private void ApplyIntroBeatChoreography()
        {
            if (district == null || Player == null) return;
            if (introStep == 0)
            {
                // Start asleep in bed with TV turned OFF.
                roomScan = 0f;
                seatedLineRead = false;
                windowLookStart = -1f;
                introWakeTriggered = introYawnTriggered = introYawnFinished = false;
                district.SetTvOn(false);
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.BeginWakeUp();
                Player.SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
            }
            else if (introStep == 1)
            {
                // Turn the TV ON after stretching and watch the breaking news broadcast.
                if (Player.IsResting) Player.FinishWakeUp();
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                Player.ReachForIntroTv(district.Remote);
            }
            else if (introStep == 2)
            {
                if (district.TvIsOn) Audio.PlaySwitchClick(district.TvButtonTarget);
                district.SetTvOn(false);
                if (Player.IsResting) Player.TryStandUp();
                Player.FaceTravel(Vector3.back);
                district.ReturnRemote();
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Surprised);
            }
            else if (introStep == 3)
            {
                if (Player.IsResting) Player.TryStandUp();
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Audio.PlayPhoneRing(district.SuitePhone.position);
                Player.AnswerDeskPhone(district.SuitePhone);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
            }
            else if (introStep == 4)
            {
                // Keep the same grip through the traveler's reply.
                Player.SetFaceExpression(ArenaModels.FaceExpression.Surprised);
                Audio.PlaySwitchClick(Player.transform.position);
            }
            UpdateIntroCamera();
        }

        private void UpdateIntroBeat()
        {
            if (district == null || Player == null) return;
            if (introStep == 1)
                Player.UpdateRemote(district.Remote, district.TvScreenCenter, introStepElapsed);
            if (introStep == 1 && introStepElapsed >= PlayerController.TvPressTime
                && introStepElapsed - Time.deltaTime < PlayerController.TvPressTime)
            {
                district.SetTvOn(true);
                Audio.PlaySwitchClick(district.TvButtonTarget);
            }
            if (introStep == 0)
            {
                if (!introWakeTriggered && introStepElapsed >= WakeDelay)
                {
                    introWakeTriggered = true;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                }
                if (introWakeTriggered && Player.IsWakingUp) Player.UpdateWakeUp(introStepElapsed - WakeDelay, roomScan);
                if (introWakeTriggered && !introYawnTriggered && !Player.IsResting)
                {
                    if (windowLookStart < 0f) windowLookStart = introStepElapsed;
                    Player.FaceTravel(Vector3.forward);
                    if (introStepElapsed - windowLookStart < .68f) return;
                    introYawnTriggered = true;
                    introYawnStart = introStepElapsed;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Yawning);
                    Player.SetCinematicArmMode(PlayerController.CinematicArmMode.YawnAndStretch);
                }
                if (introYawnTriggered && !introYawnFinished && introStepElapsed - introYawnStart >= 1.65f)
                {
                    introYawnFinished = true;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                }
            }
        }

        private void UpdateIntroCamera()
        {
            if (followCamera == null || district == null || Player == null) return;
            if (introStep == 0)
            {
                Vector3 p = Player.transform.position;
                float seated = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.65f, 3.4f, introStepElapsed));
                float stand = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.24f, 5.47f, introStepElapsed));
                // Keep the seated shot inside the room as the player steps towards the camera.
                Vector3 edge = district.StartingBed?.EdgePosition ?? p;
                Vector3 bedside = Vector3.Lerp(p + new Vector3(1.85f, 1.38f, -1.44f),
                    edge + new Vector3(2.50f, .55f, -.62f), seated);
                Vector3 closeWake = Vector3.Lerp(bedside, p + new Vector3(1.55f, .96f, -2.05f), stand);
                Vector3 aim = Vector3.Lerp(Vector3.down * .14f, new Vector3(.25f, -.44f, 0f), seated);
                Vector3 focus = p + Vector3.Lerp(aim, Vector3.up * .26f, stand);
                followCamera.SetCinematicShot(closeWake, focus, snap: introStepElapsed == 0f,
                    fieldOfView: 55f + 4f * stand);
            }
            else if (introStep == 1)
            {
                Vector3 tv = district.TvScreenCenter;
                Vector3 p = Player.transform.position;
                if (introStepElapsed >= PlayerController.TvPressTime)
                {
                    followCamera.SetCinematicShot(tv + new Vector3(0f, .10f, 2.35f), tv, snap: true);
                    return;
                }
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .99f, introStepElapsed));
                Vector3 nearPlayer = p + Vector3.Lerp(new Vector3(1.55f, .96f, -2.05f),
                    new Vector3(-1.21f, .88f, -1.56f), close);
                Vector3 focus = p + Vector3.Lerp(Vector3.up * .26f, new Vector3(-.28f, .012f, -.21f), close);
                followCamera.SetCinematicShot(nearPlayer, focus, fieldOfView: Mathf.Lerp(59f, 48f, close));
            }
            else if (introStep == 2)
            {
                Vector3 face = Player.transform.position + Vector3.up * .49f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.back;
                float zoom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .55f, introStepElapsed));
                float distance = Mathf.Lerp(1.28f, .92f, zoom);
                followCamera.SetCinematicShot(face + front * distance + Vector3.up * .03f, face - Vector3.up * .03f,
                    snap: introStepElapsed == 0f);
            }
            else if (introStep == 3)
            {
                Vector3 p = Player.transform.position;
                Vector3 desk = district.SuitePhone.position;
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.55f, 2.7f, introStepElapsed));
                Vector3 eye = Vector3.Lerp(desk + new Vector3(.20f, .89f, -1.44f), p + new Vector3(1.18f, .42f, -.81f), lift);
                followCamera.SetCinematicShot(eye, Vector3.Lerp(desk + new Vector3(-.22f, .14f, .10f),
                    p + new Vector3(.08f, .32f, -.06f), lift), snap: introStepElapsed == 0f);
            }
            else if (introStep == 4)
            {
                Vector3 p = Player.transform.position;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.back;
                Vector3 right = Vector3.Cross(Vector3.up, front);
                followCamera.SetCinematicShot(p + front * 1.05f + right * .58f + Vector3.up * .49f,
                    p + right * .06f + Vector3.up * .35f);
            }
        }

        private void DrawIntroOverlay(float width, float height)
        {
            var beat = IntroLines[introStep];
            if (!introLineStarted)
            {
                if (PrototypeGUI.Button(new Rect(width - 82f, 16f, 66f, 24f), "건너뛰기", compact: true))
                    SkipIntro();
                return;
            }
            DrawDialogueBox(width, height, beat.speaker, openingDialogue.Visible, showControls: true);
        }

        private void DrawStructureHealthBars()
        {
            if (district == null || ArenaCamera == null) return;
            foreach (var door in district.BuildingDoors)
                if (door.IsClosed && !door.IsBroken && door.Health < ArenaDistrict.BuildingDoor.MaxHealth)
                    DrawWorldBar(door.Target + Vector3.up * .95f, door.Health / (float)ArenaDistrict.BuildingDoor.MaxHealth, new Color(.98f, .72f, .28f));
            foreach (var prop in district.MovableProps)
                if (!prop.IsBroken && prop.Health < prop.MaxHealth)
                    DrawWorldBar(prop.Target + Vector3.up * .85f, prop.Health / (float)prop.MaxHealth, new Color(.98f, .72f, .28f));
            foreach (var gen in district.PowerGenerators)
                if (gen.IsRunning)
                    DrawWorldBar(gen.Target + Vector3.up * .85f, gen.Health / (float)ArenaDistrict.PowerGenerator.MaxHealth, PrototypeGUI.Accent);
        }

        private void DrawWorldBar(Vector3 worldPoint, float fraction, Color fill)
        {
            Vector3 screen = ArenaCamera.WorldToScreenPoint(worldPoint);
            if (screen.z <= 0f) return;
            Vector2 point = PrototypeGUI.FromScreen(screen);
            if (point.x < 0f || point.x > PrototypeGUI.Width || point.y < 0f || point.y > PrototypeGUI.Height) return;
            if (ArenaCover.Blocks(ArenaCamera.transform.position, worldPoint)) return;
            const float w = 34f;
            const float h = 5f;
            var bar = new Rect(point.x - w * .5f, point.y - h, w, h);
            HudPaint.Meter(bar, fraction, fill);
        }

        private static bool DialoguePressed(Rect rect)
        {
            var mouse = Mouse.current;
            if (Application.isMobilePlatform || mouse == null)
                return GUI.Button(rect, GUIContent.none, GUIStyle.none);
            // IMGUI can draw several passes per frame. Read the PC press only once.
            return Event.current.type == EventType.Repaint && mouse.leftButton.wasPressedThisFrame
                && rect.Contains(PrototypeGUI.FromScreen(mouse.position.ReadValue()));
        }

        private void DrawDialogueBox(float width, float height, string speaker, string line, bool showControls)
        {
            float boxWidth = Mathf.Min(width - 28f, showControls ? 440f : 380f);
            float boxHeight = showControls ? 112f : 66f;
            float left = (width - boxWidth) * .5f;
            float bottom = showControls || biteVignetteActive ? height - 20f
                : height - (Application.isMobilePlatform ? 198f : 75f);
            float top = bottom - boxHeight;
            Rect boxRect = new Rect(left, top, boxWidth, boxHeight);
            float footerTop = boxRect.yMax - 30f;
            HudPaint.DialoguePanel(boxRect, showControls ? footerTop : null);
            var nameRect = new Rect(left + 14f, top + 7f, boxWidth - 28f, 16f);
            PrototypeGUI.Label(nameRect, string.IsNullOrEmpty(speaker) ? "나레이션" : speaker, PrototypeGUI.DialogueSpeaker);
            openingText ??= new GUIStyle(PrototypeGUI.Caption)
            {
                wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = Color.white }
            };
            float textBottom = (showControls ? footerTop : boxRect.yMax) - 7f;
            PrototypeGUI.Label(Rect.MinMaxRect(nameRect.xMin, nameRect.yMax + 2f, nameRect.xMax, textBottom),
                line, WaitingForQuakeReaction ? PrototypeGUI.Heading : openingText);
            if (!showControls) return;
            var skip = new Rect(boxRect.xMax - 74f, footerTop + 4f, 62f, 22f);
            PrototypeGUI.Label(new Rect(left + 16f, footerTop, boxWidth - 96f, boxRect.yMax - footerTop),
                SurvivorInput.UsingPad ? "A · 전체 보기 / 계속" : openingDialogue.Typing ? "클릭 · Enter / Space로 전체 보기" : "대사창 클릭 · Enter / Space로 계속",
                PrototypeGUI.DialogueHint);
            if (!WaitingForQuakeReaction)
            {
                PrototypeGUI.ControlFrame(skip, skip.Contains(Event.current.mousePosition));
                PrototypeGUI.Label(skip, "건너뛰기", PrototypeGUI.DialogueSkip);
                if (DialoguePressed(skip))
                {
                    if (IsLobbyScenePlaying) lobbyStage = LobbyStage.Closing;
                    else SkipIntro();
                    return;
                }
            }
            if (!DialoguePressed(boxRect)) return;
            if (WaitingForQuakeReaction) ContinueAfterQuake();
            else if (IsLobbyScenePlaying) AdvanceLobbyLine();
            else AdvanceIntroStep();
        }

        private void DrawObjective()
        {
            Rect panel = PrototypeGUI.ObjectivePanel;
            HudPaint.GuidancePanel(panel);
            PrototypeGUI.Label(new Rect(panel.x + 8f, panel.y + 4f, 44f, 12f), "현재 목표", PrototypeGUI.ObjectiveTitle);
            var context = new Rect(panel.x + 64f, panel.y + 4f, panel.width - 72f, 12f);
            var task = new Rect(panel.x + 8f, panel.y + 16f, panel.width - 16f, 16f);
            Vector3 position = Player.transform.position;
            int floor = !leftStartingHotel && CurrentTheme == ArenaDistrict.Theme.SeasidePromenade
                ? district.HotelFloorAt(position) : 0;
            if (floor > 0)
            {
                if (shownHotelFloor != floor)
                {
                    shownHotelFloor = floor;
                    hotelLocation = floor == 1 ? "호텔 1층 로비" : $"호텔 {floor}층";
                }
                PrototypeGUI.Label(context, hotelLocation, PrototypeGUI.ObjectiveContext);
                PrototypeGUI.Label(task, floor == 1 ? "출입구로 나가기" : "계단으로 로비 내려가기", PrototypeGUI.ObjectiveTask);
                return;
            }

            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteCompleted)
            {
                PrototypeGUI.Label(context, "해안 산책로", PrototypeGUI.ObjectiveContext);
                PrototypeGUI.ObjectiveLabel(task, "주변에 사람이 있는지 살펴보기");
                return;
            }
            if (PowerOn && position.y >= 4.5f && CurrentTheme != ArenaDistrict.Theme.BotanicalGarden)
            {
                int distance = Mathf.CeilToInt(Vector3.ProjectOnPlane(RescuePoint - position, Vector3.up).magnitude);
                PrototypeGUI.Label(context, $"신호 {distance}m", PrototypeGUI.ObjectiveContext);
            }
            else PrototypeGUI.Label(context, objectiveTimer, PrototypeGUI.ObjectiveContext);
            if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden)
                DrawRescueObjective(task);
            else
                PrototypeGUI.ObjectiveLabel(task, CurrentTheme == ArenaDistrict.Theme.HarborMarket
                    ? "항구 시장에서 생존하기" : "해안 산책로에서 생존하기");

            string tower = district.TowerFloorLabel(position);
            if (tower != null)
            {
                var location = Application.isMobilePlatform
                    ? new Rect(panel.center.x - 27f, panel.yMin - 20f, 54f, 18f)
                    : new Rect(panel.xMin - 58f, panel.y, 54f, 18f);
                PrototypeGUI.HudFrame(location, false);
                PrototypeGUI.Label(location, tower, PrototypeGUI.Clock);
            }
        }

        private void DrawRescueObjective(Rect task)
        {
            Vector3 offset = RescuePoint - Player.transform.position;
            Vector3 flatOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
            int distance = Mathf.CeilToInt(flatOffset.magnitude);
            bool atDock = IsAtRescuePoint(offset);
            Vector3 forward = Vector3.ProjectOnPlane(ArenaCamera.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(forward, flatOffset, Vector3.up);
            string direction = atDock ? "현재 위치" : Mathf.Abs(angle) < 35f ? "앞"
                : Mathf.Abs(angle) > 145f ? "뒤" : angle > 0f ? "오른쪽" : "왼쪽";
            if (distance != shownRescueDistance || direction != shownRescueDirection)
            {
                shownRescueDistance = distance;
                shownRescueDirection = direction;
                rescueHudText = atDock ? "구조 부두 도착" : $"구조 부두 · {direction} {distance}m";
            }
            var center = new Vector2(task.x + 6f, task.center.y);
            if (!atDock) task.xMin += 16f;
            PrototypeGUI.ObjectiveLabel(task, rescueHudText);
            if (atDock) return;

            // Map camera-relative forward to screen up, including targets behind the camera.
            float radians = angle * Mathf.Deg2Rad;
            var axis = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            var wing = new Vector2(-axis.y, axis.x) * 3.5f;
            Vector2 tip = center + axis * 6f;
            Vector2 basePoint = tip - axis * 4.5f;
            PrototypeGUI.Segment(center - axis * 5f, tip, PrototypeGUI.Accent, 1.7f);
            PrototypeGUI.Segment(tip, basePoint + wing, PrototypeGUI.Accent, 1.7f);
            PrototypeGUI.Segment(tip, basePoint - wing, PrototypeGUI.Accent, 1.7f);
        }

        private Rect SettingsPanel(float width, float height)
        {
            float panelHeight = 171f;
            if (State == SessionState.Playing) panelHeight += 20f;
            if (Vision.HasFlashlight && !cameraMenuOpen) panelHeight += 66f;
            if (cameraMenuOpen) panelHeight += CameraMenuHeight;
            return new Rect((width - 280f) * .5f, (height - panelHeight) * .5f, 280f, panelHeight);
        }

        private static (Rect slider, Rect mute) SettingsAudioButtons(Rect panel)
        {
            float left = panel.x + 12f;
            float y = panel.yMax - 98f;
            return (new Rect(left, y, 211f, 38f), new Rect(left + 218f, y, 38f, 38f));
        }

        private static Rect CameraMenuButton(Rect panel) => new Rect(panel.x + 12f, panel.y + 37f, 256f, 32f);

        private static Rect CameraMenuOption(Rect panel, int option) => new Rect(panel.x + 12f, panel.y + 73f + option * 29f, 256f, 26f);

        private static string CameraLabel(FollowCamera.CameraMode mode) => mode switch
        {
            FollowCamera.CameraMode.FollowFacing => "3인칭 · 방향 추적",
            FollowCamera.CameraMode.FirstPerson => "1인칭",
            FollowCamera.CameraMode.Overview => "위에서 보기 · 24도",
            _ => "3인칭 · 자유 회전"
        };

        private void DrawSettings(float width, float height)
        {
            if (optionsOpen) { DrawOptions(width, height); return; }
            Rect panel = SettingsPanel(width, height);
            float left = panel.x + 12f;
            float top = panel.y;
            HudPaint.SettingsBackdrop(panel);
            PrototypeGUI.Label(new Rect(left, top + 8, 256, 25), "설정", PrototypeGUI.Heading);
            if (PrototypeGUI.Button(new Rect(left + 166, top + 5, 102, 26), OptionText.Title, compact: true,
                shortcut: SurvivorInput.UsingPad ? "Y" : "Tab"))
            {
                optionsOpen = true;
                cameraMenuOpen = false;
                return;
            }
            if (followCamera != null)
            {
                Rect cameraButton = CameraMenuButton(panel);
                PrototypeGUI.Choice(cameraButton, (SurvivorInput.UsingPad ? "RB  " : "") + "카메라 · " + CameraLabel(followCamera.Mode), true);
                Vector2 arrow = new Vector2(cameraButton.xMax - 15f, cameraButton.center.y);
                float tip = cameraMenuOpen ? -2f : 2f;
                PrototypeGUI.Segment(arrow + new Vector2(-4f, -tip), arrow + Vector2.up * tip, PrototypeGUI.Accent);
                PrototypeGUI.Segment(arrow + Vector2.up * tip, arrow + new Vector2(4f, -tip), PrototypeGUI.Accent);
                if (cameraMenuOpen)
                    for (int i = 0; i < CameraModes.Length; i++)
                        PrototypeGUI.Choice(CameraMenuOption(panel, i), CameraLabel(CameraModes[i]), followCamera.Mode == CameraModes[i]);
            }
            var buttons = SettingsAudioButtons(panel);
            if (State == SessionState.Playing)
                PrototypeGUI.Label(new Rect(left + 4, top + 73 + (cameraMenuOpen ? CameraMenuHeight : 0f), 248, 17),
                    $"활동 중인 좀비 {ActiveCount}마리 · 처치 {Kills}마리", PrototypeGUI.Caption);
            if (Vision.HasFlashlight && !cameraMenuOpen)
            {
                if (PrototypeGUI.Button(new Rect(left, buttons.slider.y - 66f, 256f, 28f), "손전등 위치 · " + FlashlightMountLabel(Vision.Mount)))
                    Vision.CycleFlashlightMount();
                if (PrototypeGUI.Button(new Rect(left, buttons.slider.y - 33f, 256f, 28f), "손전등 세기 · " + FlashlightStrengthLabel(Vision.Strength)))
                    Vision.CycleFlashlightStrength();
            }
            DrawVolumeControls(buttons.slider, buttons.mute);
            if (PrototypeGUI.Button(new Rect(left + 42, panel.yMax - 44, 172, 34), State == SessionState.Playing ? "계속하기" : "돌아가기", shortcut: PrototypeGUI.EscapeKeyLabel))
                CloseSettings();
        }

        private void DrawVolumeControls(Rect slider, Rect mute)
        {
            PrototypeGUI.ControlFrame(slider, false);
            PrototypeGUI.Label(new Rect(slider.x + 8f, slider.y + 1f, slider.width - 16f, 17f),
                SurvivorInput.UsingPad ? $"← → 음량 {Audio.MasterVolume}% · X 음소거" : $"전체 음량 {Audio.MasterVolume}%", PrototypeGUI.Caption);
            var track = new Rect(slider.x + 8f, slider.y + 26f, slider.width - 16f, 3f);
            PrototypeGUI.Fill(track, HealthTrack);
            float filled = track.width * Audio.MasterVolume / 100f;
            Color indicator = Audio.Muted ? Color.gray : PrototypeGUI.Accent;
            PrototypeGUI.Fill(new Rect(track.x, track.y, filled, track.height), indicator);
            PrototypeGUI.Fill(new Rect(track.x + filled - 3f, track.y - 3f, 6f, 9f), indicator);

            PrototypeGUI.ControlFrame(mute, !Audio.Muted);
            if (Event.current.type != EventType.Repaint) return;
            Vector2 center = mute.center;
            PrototypeGUI.Fill(new Rect(center.x - 10f, center.y - 3f, 4f, 6f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-6f, -3f), center + new Vector2(-1f, -7f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-6f, 3f), center + new Vector2(-1f, 7f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-1f, -7f), center + new Vector2(-1f, 7f), indicator);
            if (Audio.Muted)
            {
                PrototypeGUI.Segment(center + new Vector2(3f, -3f), center + new Vector2(9f, 3f), indicator);
                PrototypeGUI.Segment(center + new Vector2(3f, 3f), center + new Vector2(9f, -3f), indicator);
                return;
            }
            PrototypeGUI.Segment(center + new Vector2(3f, -4f), center + new Vector2(6f, 0f), indicator);
            PrototypeGUI.Segment(center + new Vector2(6f, 0f), center + new Vector2(3f, 4f), indicator);
            PrototypeGUI.Segment(center + new Vector2(6f, -7f), center + new Vector2(11f, 0f), indicator);
            PrototypeGUI.Segment(center + new Vector2(11f, 0f), center + new Vector2(6f, 7f), indicator);
        }
    }
}

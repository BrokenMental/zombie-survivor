using UnityEngine;
using UnityEngine.InputSystem;
using Support = ZombieSurvivor.CampaignSettings.Support;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private bool ReadCampaignMenu(Keyboard keyboard)
        {
            if (SettingsOpen || MapOpen || InventoryOpen) return false;
            if (choosing)
            {
                if (keyboard?.digit1Key.wasPressedThisFrame == true) Upgrade(0);
                else if (keyboard?.digit2Key.wasPressedThisFrame == true) Upgrade(1);
                else if (keyboard?.digit3Key.wasPressedThisFrame == true) Upgrade(2);
                return true;
            }
            if (Campaign && CanAdvance)
            {
                if (keyboard?.digit1Key.wasPressedThisFrame == true) ToggleAlly(1);
                if (keyboard?.digit2Key.wasPressedThisFrame == true) ToggleAlly(2);
            }
            return false;
        }

        private void ToggleAlly(int slot)
        {
            if ((recruits & slot) == 0) return;
            party ^= slot;
            RecordShelter();
        }

        private static readonly Color JourneyBlue = new(.31f, .87f, .93f);
        private static readonly Color JourneyGold = new(1f, .73f, .32f);
        private static readonly Color JourneyInk = new(.023f, .06f, .086f, .94f);

        private static void Track(Rect area, float fraction, Color tint)
        {
            PrototypeGUI.Fill(area, new Color(.23f, .29f, .32f));
            area.width *= Mathf.Clamp01(fraction);
            PrototypeGUI.Fill(area, tint);
        }

        private string Choice(int index)
        {
            int rank = upgrades[index];
            if (rank >= campaign.upgradeLimit)
                return index switch
                {
                    0 => PlayerHealth.Current < PlayerHealth.Maximum ? "응급 처치   ·   체력 35 회복" : "예비 붕대   ·   부상 1회 방지",
                    1 => $"포만감 100   ·   {ReserveSeconds}초 유지",
                    _ => $"수분 100   ·   {ReserveSeconds}초 유지"
                };
            return index switch
            {
                0 => $"공격력    +{15 * rank}%  →  +{15 * (rank + 1)}%",
                1 => $"이동 속도    +{5 * rank}%  →  +{5 * (rank + 1)}%",
                _ => $"수집 거리    {GatherRadius:F2} → {GatherRadius + .65f:F2}m"
            };
        }

        private bool campaignMenuOpen;

        private static Rect CampaignButton(Rect panel) =>
            new(panel.x + 12, panel.yMax - 44, 122, 34);

        private static Rect CampaignChoice(int row) =>
            new(PrototypeGUI.Width * .5f - 120f, PrototypeGUI.Height * .5f - 31f + row * 39f, 240f, 34f);

        private void ReadCampaignSettings()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 point = click ? PrototypeGUI.FromScreen(mouse.position.ReadValue()) : default;
            if (SurvivorInput.Back || (click && CampaignChoice(2).Contains(point)))
                campaignMenuOpen = false;
            else if (shelters?.Latest != null && (keyboard?.vKey.wasPressedThisFrame == true ||
                click && CampaignChoice(0).Contains(point)))
            {
                CloseSettings();
                ContinueCampaign();
            }
            else if (keyboard?.cKey.wasPressedThisFrame == true || click && CampaignChoice(1).Contains(point))
            {
                CloseSettings();
                StartCampaign();
            }
        }

        private void DrawCampaignSettings(float width, float height)
        {
            var panel = new Rect(width * .5f - 136, height * .5f - 101, 272, 202);
            HudPaint.SettingsBackdrop(panel);
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 8, 240, 26), "귀국 캠페인", PrototypeGUI.Heading);
            PrototypeGUI.Label(new Rect(panel.x + 16, panel.y + 37, 240, 24), State == SessionState.Playing
                ? "시작하면 현재 플레이가 종료됩니다." : "구조소를 거쳐 헬기로 탈출하세요.", PrototypeGUI.Caption);
            if (shelters?.Latest != null)
            {
                if (PrototypeGUI.Button(CampaignChoice(0), $"{shelters.Latest.shelter.next}단계 이어하기", true, shortcut: "V"))
                {
                    CloseSettings();
                    ContinueCampaign();
                    return;
                }
            }
            else PrototypeGUI.Label(CampaignChoice(0), "저장된 구조소 기록 없음", PrototypeGUI.Caption);
            if (PrototypeGUI.Button(CampaignChoice(1), "새 캠페인", shortcut: "C"))
            {
                CloseSettings();
                StartCampaign();
                return;
            }
            if (PrototypeGUI.Button(CampaignChoice(2), "돌아가기", shortcut: PrototypeGUI.EscapeKeyLabel))
                campaignMenuOpen = false;
        }

        private void DrawCampaignMenu(float width, float height)
        {
            bool boarding = State == SessionState.Won && FinalStage;
            float left = boarding ? width - 298 : width * .5f - 141;
            float y = height * .5f - 130;
            var panel = new Rect(left, y, 282, 260);
            PrototypeGUI.Fill(panel, JourneyInk);
            PrototypeGUI.Panel(panel, true);
            Color accent = State == SessionState.Lost ? HudPaint.Coral : JourneyBlue;
            Rect Row(float offset, float h = 32) => new Rect(left + 14, y + offset, 254, h);
            for (int i = 0; i < campaign.stages.Length; i++)
            {
                int end = State == SessionState.Won ? stageNumber : stageNumber - 1;
                float step = 254f / campaign.stages.Length;
                PrototypeGUI.Fill(new Rect(left + 14 + i * step, y + 12, step - 2, 3),
                    i < end ? accent : i == end ? JourneyGold : Color.gray);
            }
            if (choosing)
            {
                PrototypeGUI.Label(Row(22), $"레벨 {level}   ·   강화 선택", PrototypeGUI.Heading);
                PrototypeGUI.Label(Row(52, 20), "전투 일시정지   /   하나를 선택하세요", PrototypeGUI.Caption);
                for (int i = 0; i < 3; i++)
                {
                    var card = Row(82 + 56 * i, 42);
                    if (PrototypeGUI.Button(card, Choice(i), shortcut: (i + 1).ToString()))
                    {
                        Upgrade(i);
                        return;
                    }
                    int limit = campaign.upgradeLimit;
                    for (int n = 0; n < limit; n++)
                    {
                        float step = (card.width - 14) / limit;
                        PrototypeGUI.Fill(new Rect(card.x + 8 + step * n, card.yMax - 4, step - 3, 2),
                            n < upgrades[i] ? accent : n == upgrades[i] ? JourneyGold : Color.gray);
                    }
                }
                return;
            }
            string header = CanAdvance ? $"구조소  ·  {stageNumber}단계 통과"
                : boarding ? "헬기 탑승  ·  귀국 성공" : $"{stageNumber}단계  ·  생존 실패";
            PrototypeGUI.Label(Row(22), header, PrototypeGUI.Heading);
            int seconds = (int)campaignTime;
            PrototypeGUI.Label(Row(52, 20), $"{seconds / 60:00}분 {seconds % 60:00}초    ·    처치 {campaignKills}    ·    레벨 {level}", PrototypeGUI.Caption);
            if (CanAdvance)
            {
                var next = campaign.stages[stageNumber];
                for (int i = 1; i <= 2; i++)
                {
                    string role = i == 1 ? "정찰  ·  발소리 -30%" : "전투  ·  소총 엄호";
                    bool joined = (recruits & i) != 0;
                    bool active = (party & i) != 0;
                    var row = Row(78 + (i - 1) * 35);
                    if (!joined) PrototypeGUI.Control(row, role + "    미합류", false, true);
                    else if (PrototypeGUI.Button(row, role + (active ? "    동행" : "    대기"), active,
                        shortcut: i.ToString())) ToggleAlly(i);
                }
                string mission = next.boss != null ? next.bossName + " 처치" : $"최소 {next.holdSeconds}초 생존";
                if (next.reward != null) mission += "  ·  " + next.reward.displayName + " 지급";
                PrototypeGUI.Label(Row(147, 20), shelterWriteFailed ? "저장 실패 · 기록과 공간 확인" : mission, PrototypeGUI.Caption);
                if (PrototypeGUI.Button(Row(171, 38), $"{stageNumber + 1}단계  {next.title} 출발", true,
                    shortcut: PrototypeGUI.EnterKeyLabel)) { AdvanceToNextMap(); return; }
            }
            else
            {
                PrototypeGUI.Label(Row(86, 22), $"{stageNumber} / {campaign.stages.Length}   {Stage.title}", PrototypeGUI.SmallHeading);
                PrototypeGUI.Label(Row(114, 22), $"공격 +{upgrades[0]*15}%    이동 +{upgrades[1]*5}%    수집 {GatherRadius:F2}m", PrototypeGUI.Caption);
                if (PrototypeGUI.Button(Row(166, 43), "캠페인 다시 시작", true, shortcut: "R")) { Restart(); return; }
            }
            if (PrototypeGUI.Button(Row(216), "시작 화면으로")) ReturnToTitle();
        }

        private void DrawJourney()
        {
            float right = Mathf.Min(PrototypeGUI.ObjectivePanel.x - 4, PrototypeGUI.Width * .5f + 91);
            var rect = new Rect(right - 182, PrototypeGUI.StatusPanel.yMax + 6, 182, 44);
            if (RuntimeOptions.Metrics) rect.y += 19;
            HudPaint.GuidancePanel(rect);
            string status = wounds >= 3 ? "부상 · 이동 -15%" : fieldDressings > 0 ? $"붕대 {fieldDressings}개" : $"피격 {wounds}/3";
            var line = new Rect(rect.x + 5, rect.y + 1, 172, 15);
            string gain = Elapsed < pickupUntil ? " +1" : "";
            PrototypeGUI.Label(line, $"Lv.{level}   경험치 {experience}/{RequiredExperience}{gain}    {status}", PrototypeGUI.Clock);
            Track(new Rect(line.x, rect.y + 16, 172, 2), (float)experience / RequiredExperience, JourneyBlue);
            for (int i = 0; i < 2; i++)
            {
                float value = i == 0 ? food : water;
                float reserve = i == 0 ? foodReserve : waterReserve;
                var label = new Rect(line.x + i * 89, rect.y + 19, 83, 17);
                if (value <= 20)
                    PrototypeGUI.Fill(label, value <= 0 ? new Color(.55f,.108f,.08f,.85f) : new Color(.43f,.24f,.05f,.93f));
                string text = i == 0 ? "포만감" : "수분";
                if (value <= 0) text = i == 0 ? "허기 · 이동 -12%" : "갈증 · 회복 -45%";
                else text += $" {Mathf.CeilToInt(value)}" + (reserve > 0 ? $"  {Mathf.CeilToInt(reserve)}초" : value <= 20 ? " !" : "");
                PrototypeGUI.Label(label, text, PrototypeGUI.Clock);
                Track(new Rect(label.x, rect.y + 37, 83, 3), value / 100, value <= 20 ? HudPaint.Coral : i == 0 ? JourneyGold : JourneyBlue);
            }
            string hint = null;
            bool alert = boss != null && boss.VisibleToPlayer && boss.Warning != null;
            if (alert) hint = boss.EvasionHint;
            else if (Driving && stageNumber >= 2 && Station.gameObject.activeSelf)
            {
                var offset = Station.position - driverCar.Body.position;
                float angle = Vector3.SignedAngle(driverCar.Body.forward, offset, Vector3.up);
                string turn = Mathf.Abs(angle) > 145 ? "뒤" : Mathf.Abs(angle) < 35 ? "앞" : angle < 0 ? "왼쪽" : "오른쪽";
                hint = AtStation ? (driverCar.Electric ? $"정차 후 {SupportKey} 충전" : $"정차 후 {SupportKey} 주유")
                    : $"{(driverCar.Electric ? "충전소" : "주유소")} · {turn} {offset.magnitude:F0}m";
            }
            else if (!metSupport && team[2] != null && team[2].body.gameObject.activeSelf)
            {
                float distance = Vector3.Distance(team[2].body.position, Player.transform.position);
                if (distance < 10)
                {
                    string who = Stage.support == Support.Civilian ? "민간 구조자" : Stage.support == Support.Military ?
                        "군 구조대" : Stage.support == Support.Scout ? "정찰대원" : "전투대원";
                    hint = distance <= 2.5f ? $"{who} · {SupportKey} 지원 요청" : $"{who} · {distance:F0}m";
                }
            }
            if (hint == null && wounds >= 3) hint = "부상 치료  ·  아이템에서 키트 사용";
            if (hint == null && metSupport && Stage.support == Support.Military && Elapsed < coverUntil)
                hint = $"군 구조대 엄호  ·  {Mathf.CeilToInt(coverUntil - Elapsed)}초";
            if (hint == null && (party & 1) != 0 && Elapsed < 6) hint = "정찰 동행  ·  발소리 반경 -30%";
            if (!alert && !Driving && NearbySite() >= 0) hint = $"{SurvivorInput.Hint("G")} 수색  ·  현장 물자";
            hint ??= $"Tab 수첩  ·  재료 {materials}  ·  {WeatherName}";
            rect.y += 46;
            rect.height = 18;
            if (alert) PrototypeGUI.Fill(rect, new Color(.55f,.108f,.08f,.94f));
            else HudPaint.GuidancePanel(rect);
            PrototypeGUI.Label(rect, hint, PrototypeGUI.Clock);
        }
    }
}

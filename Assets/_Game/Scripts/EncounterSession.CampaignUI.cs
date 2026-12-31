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
            if (WaitingForQuakeReaction && keyboard?.cKey.wasPressedThisFrame == true)
            {
                StartCampaign();
                return true;
            }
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
            if ((recruits & slot) != 0) party ^= slot;
        }

        private void DrawCampaignMenu(float width, float height)
        {
            float left = width * .5f - 152;
            float y = height * .5f - 119;
            var panel = new Rect(left, y, 304, 238);
            PrototypeGUI.Fill(panel, new Color(.018f, .032f, .049f, .88f));
            PrototypeGUI.Panel(panel, true);
            Rect Row(float offset, float h = 32) => new Rect(left + 16, y + offset, 272, h);
            if (choosing)
            {
                PrototypeGUI.Label(Row(10), $"레벨 {level}   ·   강화 선택", PrototypeGUI.Heading);
                PrototypeGUI.Label(Row(42, 20), "전투가 멈췄습니다. 한 가지를 선택하세요.", PrototypeGUI.Caption);
                for (int i = 0; i < 3; i++)
                {
                    string title = i == 0 ? "공격력 +15%" : i == 1 ? "이동 속도 +5%" : "수집 거리 +0.65m";
                    if (upgrades[i] >= campaign.upgradeLimit)
                        title = i == 0 ? "체력 35 회복" : i == 1 ? "포만감 채우기" : "수분 채우기";
                    else title += $"    {upgrades[i]} / {campaign.upgradeLimit}";
                    if (PrototypeGUI.Button(Row(78 + 49 * i, 38), title, shortcut: (i + 1).ToString()))
                    {
                        Upgrade(i);
                        return;
                    }
                }
                return;
            }
            string header = CanAdvance ? $"구조소  ·  {stageNumber}단계 통과"
                : State == SessionState.Won ? "헬기 탑승  ·  귀국 성공" : $"{stageNumber}단계  ·  생존 실패";
            PrototypeGUI.Label(Row(6), header, PrototypeGUI.Heading);
            PrototypeGUI.Label(Row(35, 20), $"누적 {campaignTime:F0}초   ·   {campaignKills}명 처치   ·   레벨 {level}", PrototypeGUI.Caption);
            if (CanAdvance)
            {
                var next = campaign.stages[stageNumber];
                for (int i = 1; i <= 2; i++)
                {
                    string role = i == 1 ? "정찰대원 · 발소리 감소" : "전투대원 · 엄호 사격";
                    string state = (recruits & i) == 0 ? "미합류" : (party & i) != 0 ? "동행" : "대기";
                    if (PrototypeGUI.Button(Row(60 + (i - 1) * 36), role + "    " + state, (party & i) != 0,
                        shortcut: i.ToString())) ToggleAlly(i);
                }
                string extra = next.reward != null ? " · " + next.reward.displayName : next.boss == null ? "" : " · " + next.bossName;
                if (PrototypeGUI.Button(Row(140, 38), $"{stageNumber + 1}단계  {next.title}{extra}", true,
                    shortcut: PrototypeGUI.EnterKeyLabel)) { AdvanceToNextMap(); return; }
            }
            else if (PrototypeGUI.Button(Row(100, 42), "캠페인 다시 시작", true, shortcut: "R")) { Restart(); return; }
            if (PrototypeGUI.Button(Row(189), "시작 화면으로")) ReturnToTitle();
        }

        private void DrawJourney()
        {
            var rect = new Rect(PrototypeGUI.Width * .5f - 88, PrototypeGUI.StatusPanel.yMax + 6, 176, 36);
            if (RuntimeOptions.Metrics) rect.y += 19;
            HudPaint.GuidancePanel(rect);
            string status = wounds >= 3 ? "부상 · 키트 필요" : $"피격 {wounds}/3";
            PrototypeGUI.Label(new Rect(rect.x, rect.y + 2, rect.width, 15),
                $"Lv.{level}   경험치 {experience}/{RequiredExperience}    {status}", PrototypeGUI.Clock);
            string hunger = food <= 0 ? "허기 · 감속" : $"포만감 {Mathf.CeilToInt(food)}";
            string thirst = water <= 0 ? "갈증 · 회복 저하" : $"수분 {Mathf.CeilToInt(water)}";
            PrototypeGUI.Label(new Rect(rect.x, rect.y + 17, rect.width, 15), hunger + "    " + thirst, PrototypeGUI.Clock);
            string hint = null;
            if (Driving && stageNumber >= 2 && Station.gameObject.activeSelf)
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
            if (hint == null) return;
            rect.y += 38;
            rect.height = 18;
            HudPaint.GuidancePanel(rect);
            PrototypeGUI.Label(rect, hint, PrototypeGUI.Clock);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private enum Order { Follow, Wait, Cover }
        private Order order;
        private int materials, scrapCount, unlockedParts, incident, rescued;
        private bool fieldOpen, tracking, resolved;
        private string fieldMessage;
        private readonly HashSet<int> searched = new();
        private readonly System.Random fieldRandom = new();
        private static readonly string[] PartNames = { "기본", "소음기", "조준경", "확장 탄창" };
        private static readonly string[] SiteNames = { "", "2층 작업실", "3층 치료실", "옥상 무전기" };
        private static readonly string[] Emergencies = { "", "발전기 고장", "부상자 고립", "구조 신호 두절" };

        internal bool Expedition => Campaign;
        private bool OnRescueTrip => Campaign && tracking && !resolved && incident >= 0;
        private Vector3 RoutePoint(out bool stair)
        {
            var site = district.FieldSites[incident];
            Vector3 player = Player.transform.position;
            stair = false;
            if ((player - site.point).sqrMagnitude > 19f * 19f) return site.point;
            for (int i = 0; i < site.floor; i++)
            {
                var access = district.VerticalAccesses[site.stairs + i];
                if (player.y >= access.TopPoint.y - .28f) continue;
                stair = true;
                return player.y > access.BottomPoint.y + .2f || (access.BottomPoint - player).sqrMagnitude < 1.2f
                    ? access.TopPoint : access.BottomPoint;
            }
            return site.point;
        }

        private string IncidentName => SiteNames[district.FieldSites[incident].floor];

        // Time comes from the encounter clock, including its pauses.
        private float WeatherClock => (Elapsed + (stageNumber - 1) * 19f) % 96f;
        private float Front(float center, float radius) =>
            Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(WeatherClock - center) / radius);
        internal float Storm => Campaign ? Front(28f, 24f) : 0;
        internal float Mist => Campaign ? Front(68f, 22f) : 0;
        internal float Lightning => Campaign && !RuntimeOptions.Steady
            ? .18f * (Front(23, .35f) + Front(34, .48f)) : 0;
        private string WeatherName => Storm > .4f ? "폭우" : Mist > .4f ? "짙은 안개" :
            CurrentTheme == ArenaDistrict.Theme.BotanicalGarden ? "비" :
            CurrentTheme == ArenaDistrict.Theme.HarborMarket ? "흐림" : "맑음";

        private void ResetField()
        {
            order = Order.Follow;
            materials = campaign.modificationCost;
            scrapCount = unlockedParts = rescued = 0;
        }

        private void PrepareField()
        {
            searched.Clear();
            incident = -1;
            fieldMessage = null;
            tracking = resolved = false;
            nextHint = 0;
            int floor = fieldRandom.Next(1, 4);
            float best = float.PositiveInfinity;
            var sites = district.FieldSites;
            for (int i = 0; i < sites.Count; i++)
            {
                if (sites[i].floor != floor) continue;
                float distance = (sites[i].point - Player.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                incident = i;
            }
        }

        private void AddMaterials(int amount) => materials = Mathf.Min(99, materials + amount);

        private int NearbySite()
        {
            if (!Campaign || Driving || !Player.IsGrounded) return -1;
            var sites = district.FieldSites;
            Vector3 from = Player.transform.position;
            for (int i = 0; i < sites.Count; i++)
            {
                Vector3 point = sites[i].point + Vector3.up * .33f;
                if ((point - from).sqrMagnitude > 4.84f || Mathf.Abs(point.y - from.y) > 1.2f
                    || searched.Contains(i) || ArenaCover.Blocks(from + Vector3.up * .35f, point)) continue;
                return i;
            }
            return -1;
        }

        private bool SearchSite()
        {
            int i = NearbySite();
            if (i < 0) return false;
            searched.Add(i);
            bool saved = i == incident && !resolved;
            int before = materials;
            AddMaterials(saved ? campaign.rescueMaterials : 2);
            if (saved)
            {
                resolved = true;
                rescued++;
                fieldDressings++;
                tracking = false;
                detour = default;
                nextHint = 0;
                fieldMessage = $"구조 성공  ·  누적 {rescued}팀  ·  붕대 1개 확보";
            }
            ShowInteractionTooltip($"{(saved ? "구조 성공 · 붕대 +1" : "수색 완료")}  ·  재료 +{materials - before}");
            return true;
        }

        private void ReadField(Keyboard keyboard)
        {
            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame) { CloseInventory(); return; }
            for (int i = 1; i <= 9; i++)
                if (keyboard[(Key)((int)Key.Digit1 + i - 1)].wasPressedThisFrame) { FieldAction(i); return; }
            if (keyboard.digit0Key.wasPressedThisFrame) FieldAction(0);
            else if (keyboard.minusKey.wasPressedThisFrame) FieldAction(10);
        }

        private void FieldAction(int action)
        {
            if (!fieldOpen || !Campaign) return;
            if (action == 0 || action == 10)
            {
                if (resolved || incident < 0) return;
                tracking = action == 0 && !tracking;
                nextHint = 0;
                detour = default;
                if (action == 10)
                {
                    resolved = true;
                    food = Mathf.Min(100, food + 20);
                    water = Mathf.Min(100, water + 20);
                    AddMaterials(1);
                    fieldMessage = "직행 선택  ·  식량과 물 보충  ·  재료 1개 확보";
                }
                else fieldMessage = tracking ? $"{IncidentName}에서 {SurvivorInput.Hint("G")} 수색" : "기본 경로로 복귀";
                return;
            }
            if (action >= 7)
            {
                order = (Order)(action - 7);
                fieldMessage = order == Order.Wait ? "현재 위치에서 대기하며 방어" :
                    order == Order.Cover ? "위험을 피하며 원거리 집중 사격" : "일행과 간격을 유지하며 추종";
                return;
            }
            bool gun = action <= 3;
            if (gun && !Weapons.CanModify) { fieldMessage = "총기를 먼저 장착하세요."; return; }
            int cost = gun ? ((unlockedParts & (1 << action)) != 0 ? 0 : campaign.modificationCost) : campaign.fieldKitCost;
            if (materials < cost) { fieldMessage = "재료 부족  ·  층별 수색이나 경험치 수집으로 보충"; return; }
            if (gun)
            {
                GunPart part = (GunPart)action;
                Weapons.Fit(Weapons.Supply.Part == part ? GunPart.None : part);
                unlockedParts |= 1 << action;
                fieldMessage = "현재 총기  ·  " + PartNames[(int)Weapons.Supply.Part] + "  ·  해제한 부품은 무료로 재장착";
            }
            else if (action == 4)
            {
                if (!PlayerHealth.Heal(25) && wounds == 0) { fieldMessage = "치료할 상처가 없습니다."; return; }
                wounds = Mathf.Max(0, wounds - 1);
                fieldMessage = "응급처치 완료  ·  체력 최대 25 회복과 부상 1단계 완화";
            }
            else
            {
                if (!inventory.TryCollect(action == 5 ? InventoryItem.Decoy : InventoryItem.RepairKit))
                { fieldMessage = "가방에 빈칸이 필요합니다."; return; }
                fieldMessage = action == 5 ? "유인기 제작 완료" : "수리 공구 제작 완료";
            }
            materials -= cost;
        }

        private void DrawField(float width, float height)
        {
            var panel = new Rect((width - 444) * .5f, (height - 336) * .5f, 444, 336);
            float x = panel.x + 14, y = panel.y;
            PrototypeGUI.Fill(new Rect(0, 0, width, height), PrototypeGUI.Backdrop);
            HudPaint.SettingsBackdrop(panel);
            PrototypeGUI.Label(new Rect(x, y + 6, 342, 24), $"현장 수첩    /    재료 {materials}    ·    {WeatherName}", PrototypeGUI.Heading);
            if (PrototypeGUI.Button(new Rect(x+350,y+6,66,25),"닫기", compact:true, shortcut:"Tab"))
            { CloseInventory(); return; }
            int part = Weapons.CanModify ? (int)Weapons.Supply.Part : -1;
            Line(36, $"총기  ·  {(part < 0 ? "미장착" : PartNames[part])}    /    부품당 재료 {campaign.modificationCost}  ·  교체 무료");
            Row(57, 1, "소음기", "조준경", "확장 탄창", part);
            for (int i = 0; i < 3; i++)
                PrototypeGUI.Label(new Rect(x+i*141,y+89,134,20), i==0 ? "총성 범위 -58%" : i==1 ? "사거리 +25%" : "장탄량 +50%", PrototypeGUI.Clock);
            Line(114, $"제작    /    각 재료 {campaign.fieldKitCost}개    ·    부상 {wounds}단계");
            Row(135, 4, "응급처치", "유인기", "수리 공구", -1);
            Line(171, "동료 명령    /    합류한 대원에게 적용");
            Row(192, 7, "추종", "대기", "엄호", 7 + (int)order);
            if (!resolved && incident >= 0)
            {
                Line(230, $"{Emergencies[district.FieldSites[incident].floor]}  ·  {IncidentName}    /    구조 시 재료 {campaign.rescueMaterials}개와 붕대");
                if (PrototypeGUI.Button(new Rect(x,y+252,203,30), tracking ? "길 안내 끄기" : "구조하러 가기", tracking, true,"0")) FieldAction(0);
                if (PrototypeGUI.Button(new Rect(x+212,y+252,204,30),"직행 · 즉시 보급",false,true,"-")) FieldAction(10);
            }
            else Line(240, $"현재 단계의 구조 요청 없음    /    누적 구조 {rescued}팀");
            Line(299, fieldMessage ?? $"경험치 {campaign.salvageInterval}개마다 재료 1개  ·  현장 수색 {SurvivorInput.Hint("G")}");
            void Line(float dy, string label) =>
                PrototypeGUI.Label(new Rect(x,y+dy,416,20),label,PrototypeGUI.ObjectiveTask);
            void Row(float dy, int first, string a, string b, string c, int selected)
            {
                for (int i = 0; i < 3; i++)
                {
                    var rect = new Rect(x + i * 141, y + dy, 134, 30);
                    if (PrototypeGUI.Button(rect, i == 0 ? a : i == 1 ? b : c, first + i == selected, true, (first + i).ToString()))
                        FieldAction(first + i);
                    if (first + i == selected) PrototypeGUI.Fill(new Rect(rect.x,rect.y+2,3,26),HudPaint.Amber);
                }
            }
        }
    }
}

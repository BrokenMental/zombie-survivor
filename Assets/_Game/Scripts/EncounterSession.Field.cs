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

        // Weather advances in occupied rooms even while the escape timer is waiting.
        private readonly System.Random weatherRandom = new();
        private enum FrontKind { Sunny, Storm, Fog }
        private FrontKind front;
        private float frontAge, frontDuration, exertion;
        internal float Exposure { get; private set; }
        internal float Thermal { get; private set; }
        private float FrontStrength => Mathf.SmoothStep(0f, 1f, Mathf.Min(frontAge, frontDuration - frontAge) / 12f);
        internal float Storm => front == FrontKind.Storm ? FrontStrength : 0f;
        internal float Mist => front == FrontKind.Fog ? FrontStrength : 0f;
        internal float Rain => Mathf.Max(CurrentTheme == ArenaDistrict.Theme.BotanicalGarden ? 1f : 0f, Storm * 2f);
        internal float Lightning => RuntimeOptions.Steady ? 0f : Storm * .18f *
            (Mathf.Max(0, 1 - Mathf.Abs(frontAge - 15) / .35f) + Mathf.Max(0, 1 - Mathf.Abs(frontAge - 25) / .48f));

#if UNITY_EDITOR
        internal int? ForecastRollForTest;
#endif
        private void NextFront()
        {
            int roll = weatherRandom.Next(10);
#if UNITY_EDITOR
            roll = ForecastRollForTest ?? roll;
#endif
            front = roll < 4 ? FrontKind.Storm : roll < 7 ? FrontKind.Fog : FrontKind.Sunny;
            frontDuration = weatherRandom.Next(39, 56);
        }

        private void TickWeather(float dt)
        {
            float before = frontAge;
            frontAge += dt;
            if (frontAge >= frontDuration)
            {
                frontAge %= frontDuration;
                NextFront();
                before = 0;
            }
            if (Player == null) return;
            Exposure = CurrentBuilding == null ? 1f : .14f;
            if (Exposure < 1f && district != null)
            {
                foreach (var door in district.BuildingDoors)
                {
                    if (door.WindowOpening <= 0f) continue;
                    float distance = Vector3.Distance(Player.transform.position, door.Target);
                    if (distance < 3f && !ArenaCover.Blocks(Player.transform.position, door.Target))
                        Exposure = Mathf.Max(Exposure, .14f + .86f * door.WindowOpening * Mathf.InverseLerp(3f, .55f, distance));
                }
            }
            if (front == FrontKind.Storm && ((before < 16.4f && frontAge >= 16.4f) ||
                (before < 27.1f && frontAge >= 27.1f))) Audio?.Thunder(Exposure);

            exertion = Mathf.MoveTowards(exertion, Player.IsSprinting ? 1f : 0f, dt * (Player.IsSprinting ? .22f : .08f));
            bool jacket = (Player.Wardrobe & Clothing.Jacket) != 0;
            float night = Mathf.InverseLerp(90f, 120f, Elapsed);
            float sun = front == FrontKind.Sunny && Rain == 0 ? FrontStrength * (1 - night) : 0;
            float air = sun - .75f * Rain - .77f * Mist - .74f * night;
            float feel = air * Exposure + exertion * .72f + (jacket ? .29f : -.1f);
            Thermal = Mathf.MoveTowards(Thermal, Mathf.Clamp(feel, -1, 1), dt * .26f);
        }

        private string WeatherName => Storm > .4f ? "폭우" : Mist > .4f ? "짙은 안개" :
            CurrentTheme == ArenaDistrict.Theme.BotanicalGarden ? "비" :
            CurrentTheme == ArenaDistrict.Theme.HarborMarket ? "흐림" : "맑음";

        private void ResetField()
        {
            order = Order.Follow;
            materials = campaign.modificationCost;
            scrapCount = unlockedParts = rescued = 0;
        }

        private Ally survivor;
        private float farewellUntil;

        private void PlaceSurvivor()
        {
            farewellUntil = 0;
            if (survivor != null) survivor.body.gameObject.SetActive(false);
            if (incident < 0) return;
            var site = district.FieldSites[incident];
            var center = site.point;
            center.y += 1.025f - (site.floor == 1 ? .92f : site.floor == 2 ? .50f : .79f);
            // Stand beside the station and leave the front free for the search action.
            for (int i = 0; i < 8; i++)
            {
                var direction = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
                var point = center + 1.16f * direction;
                if (ArenaCover.Occupies(point) || ArenaCover.HasDrop(point, Ground)
                    || ArenaCover.Blocks(point + Vector3.up * .35f, site.point + Vector3.up * .33f)
                    || !IsPlayerSpaceFree(point)) continue;
                survivor ??= CreateAlly();
                survivor.body.name = "Stranded civilian";
                survivor.weapon.gameObject.SetActive(false);
                survivor.kit.GetComponent<MeshFilter>().sharedMesh = ArenaModels.SupportKit(CampaignSettings.Support.Civilian);
                survivor.body.SetPositionAndRotation(point, Quaternion.LookRotation(-direction));
                survivor.rig.Reset(point, survivor.body.eulerAngles.y);
                survivor.body.gameObject.SetActive(true);
                AnimateSurvivor(0);
                break;
            }
        }

        private void AnimateSurvivor(float dt)
        {
            var a = survivor;
            if (a == null || !a.body.gameObject.activeSelf) return;
            if (resolved && Elapsed >= farewellUntil)
            {
                a.body.gameObject.SetActive(false);
                return;
            }
            Vector3 toPlayer = Player.transform.position - a.body.position;
            if (dt > 0 && toPlayer.sqrMagnitude > 225) return;
            toPlayer.y = 0;
            if (toPlayer.sqrMagnitude > .04f)
                a.body.rotation = Quaternion.RotateTowards(a.body.rotation, Quaternion.LookRotation(toPlayer), 150 * dt);
            a.mesh.sharedMesh = a.rig.Advance(a.body.position, Vector3.zero, a.body.eulerAngles.y, false, false, dt);
            var pose = a.rig.RunTorso;
            var pivot = TravelerRig.Pivot;
            a.face.SetLocalPositionAndRotation(pivot + pose.position - pose.rotation * pivot, pose.rotation);
            a.kit.SetLocalPositionAndRotation(a.face.localPosition, pose.rotation);
            float wave = Mathf.Sin(Elapsed * 6f);
            float thanks = resolved ? Mathf.SmoothStep(0, 1, (1.6f - farewellUntil + Elapsed) * 2) : 0;
            var right = Vector3.Lerp(new Vector3(.31f + .11f * wave, .53f, .21f), new Vector3(.03f,.16f,.23f), thanks);
            a.arms.Pose(right, new Vector3(-.22f,-.15f,.19f), 0, true,
                torsoOffset: pose.position, torsoTurn: pose.rotation, grasp: Vector2.zero);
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
            PlaceSurvivor();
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
            int floor = district.FieldSites[i].floor;
            AddMaterials(saved ? campaign.rescueMaterials : floor == 1 ? 3 : 2);
            string bonus = "";
            if (!saved && floor == 2 && fieldDressings < 2)
            {
                fieldDressings++;
                bonus = " · 붕대 +1";
            }
            else if (!saved && floor == 3 && !resolved && incident >= 0 && !tracking)
            {
                tracking = true;
                nextHint = 0;
                bonus = " · 구조 신호 추적";
            }
            if (saved)
            {
                resolved = true;
                farewellUntil = Elapsed + 1.6f;
                rescued++;
                fieldDressings++;
                tracking = false;
                detour = default;
                nextHint = 0;
                fieldMessage = $"구조 성공  ·  누적 {rescued}팀  ·  붕대 1개 확보";
            }
            ShowInteractionTooltip($"{(saved ? "구조 성공 · 붕대 +1" : "수색 완료")}  ·  재료 +{materials - before}{bonus}");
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
                fieldMessage = party == 0 ? "합류할 동료에게 명령을 예약했습니다" :
                    order == Order.Wait ? "대원  ·  이 위치를 지키겠습니다." :
                    order == Order.Cover ? "대원  ·  제가 엄호할게요. 먼저 가세요." :
                    (party & 1) != 0 ? "정찰 대원  ·  발소리를 낮추고 따라갈게요." : "전투 대원  ·  뒤를 맡겠습니다.";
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
            var gun = Weapons.CanModify ? Weapons.ActiveWeapon : null;
            for (int i = 0; i < 3; i++)
            {
                string description = i == 0 ? "총성 범위 -58%" : i == 1 ? "사거리 +25%" : "장탄량 +50%";
                if (gun != null)
                {
                    float sound = gun.pellets > 1 ? 54f : 44f;
                    int capacity = gun.magazineSize;
                    description = i == 0 ? $"소리 {sound:0}→{sound*.42f:0.#}m" :
                        i == 1 ? $"거리 {gun.range:0.#}→{gun.range*1.25f:0.#}m" :
                        $"탄창 {capacity}→{capacity + (capacity+1)/2}발";
                }
                PrototypeGUI.Label(new Rect(x+i*141,y+89,134,20), description, PrototypeGUI.Clock);
            }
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
                    if (first + i == selected) HudPaint.FocusRing(rect);
                }
            }
        }
    }
}

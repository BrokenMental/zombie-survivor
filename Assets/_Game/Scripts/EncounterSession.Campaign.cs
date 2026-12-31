using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed partial class EncounterSession
    {
        private CampaignSettings campaign;
        private int stageNumber;
        internal int BossTier => stageNumber / 5;
        internal bool InFlight => Campaign && FinalStage && State == SessionState.Won;
        private ArenaDistrict.WeaponContainer tutorialChest;
        private static bool UseEnterForSupport
        {
            get
            {
                for (int i = 0; i < ActionBindings.Count; i++)
                    if (ActionBindings.Name(i) == "H") return true;
                return false;
            }
        }
        private static string SupportKey => UseEnterForSupport ? "Enter" : "H";
        private static bool RequestSupport => Keyboard.current?[UseEnterForSupport ? Key.Enter : Key.H].wasPressedThisFrame == true;
        private bool Campaign => stageNumber > 0;
        private CampaignSettings.Stage Stage => campaign.stages[stageNumber - 1];
        private bool FinalStage => stageNumber == campaign.stages.Length;
        private EnemyController boss;
        private bool bossDefeated;
        private float nextRaider, nextBossAttempt;
        private int experience, level, wounds, campaignKills;
        private float food, water, campaignTime, foodReserve, waterReserve, pickupUntil;
        private int fieldDressings;
        private float GatherRadius => 2.35f + .65f * upgrades[2];
        private const float ReserveSeconds = 45;
        private bool choosing;
        private readonly int[] upgrades = new int[3];
        private readonly List<Transform> drops = new();
        private int dropCount;
        private int RequiredExperience => campaign.firstLevel + (level - 1) / 2;
        internal float TravelFactor => Campaign ? (1 + upgrades[1] * .05f) * (food <= 0 ? .88f : 1)
            * (wounds >= 3 ? .85f : 1) : 1;
        internal float RecoveryFactor => Campaign && water <= 0 ? .55f : 1;
        internal int AttackPower(int damage) => Campaign ? Mathf.RoundToInt(damage * (1 + upgrades[0] * .15f)) : damage;
        internal bool IsBoss(EnemySettings data) => Campaign && data != null && data == Stage.boss;
        internal bool IsCommander(EnemySettings data) => IsBoss(data) && FinalStage;
        internal bool CanRush(EnemySettings data) => IsBoss(data) && (stageNumber == 5 || FinalStage);
        internal bool IsRaider(EnemySettings data) => Campaign && data == campaign.raider;

        internal bool HasReward(WeaponSettings weapon)
        {
            for (int i = 0; i < stageNumber; i++)
                if (campaign.stages[i].reward == weapon) return true;
            return false;
        }

        private void StartCampaign()
        {
            SurvivorInput.ConsumeMenuPress();
            campaign = Resources.Load<CampaignSettings>("Homecoming");
            shelterWriteFailed = false;
            stageNumber = level = 1;
            experience = wounds = campaignKills = party = recruits = 0;
            campaignTime = foodReserve = waterReserve = 0;
            fieldDressings = 0;
            ResetField();
            food = water = 100;
            System.Array.Clear(upgrades, 0, upgrades.Length);
            LoadStage(false);
        }

        private void LoadStage(bool carry)
        {
            CurrentTheme = Stage.theme;
            ResetEncounter(true, false, carry);
            leftStartingHotel = biteVignetteTriggered = biteVignetteCompleted = true;
            routeReceived = true;
            routeDisplay = 0;
            nextBossAttempt = pickupUntil = nextHint = 0;
            detour = default;
            nextRaider = campaign.lateArrival;
            bossDefeated = Stage.boss == null;
            if (carry)
            {
                food = Mathf.Min(100, food + 12);
                water = Mathf.Min(100, water + 12);
                wounds = 0;
                inventory.TryCollect(InventoryItem.Water);
                inventory.TryCollect(InventoryItem.Snack);
                Weapons.TryAcquire(Weapons.Club);
                Weapons.SwitchWeapon();
            }
            for (int i = 0; i < stageNumber; i++)
                if (campaign.stages[i].reward != null) Weapons.TryAcquire(campaign.stages[i].reward);
            PlaceFacilities();
            PlaceTeam();
            PrepareField();
            if (!bossDefeated) TryPlaceBoss();
            if (stageNumber != 1) return;
            foreach (var container in district.WeaponContainers)
                if (container.Weapon == Weapons.Club) { tutorialChest = container; break; }
            ShowInteractionTooltip($"WASD 이동 · {SurvivorInput.Hint("X")} 구르기 · {SurvivorInput.Hint("F")} 열기 · {SurvivorInput.Hint("G")} 획득 · 자동 공격");
        }

        private void ClearStage()
        {
            EndChoice();
            if (survivor != null) survivor.body.gameObject.SetActive(false);
            boss = null;
            tutorialChest = null;
            while (dropCount > 0) drops[--dropCount].gameObject.SetActive(false);
            if (facilities != null)
            {
                if (helicopter.gameObject.activeSelf && State == SessionState.Won)
                {
                    Player.BodyVisual.gameObject.SetActive(true);
                    followCamera?.ClearCinematicShot();
                }
                facilities.gameObject.SetActive(false);
            }
            foreach (var member in team)
            {
                if (member == null) continue;
                member.mounted = false;
                member.body.gameObject.SetActive(false);
            }
        }

        private void TryPlaceBoss()
        {
            if (ActiveCount >= CurrentWave.populationLimit || !TryPlaceInShelter(Stage.boss, null))
            {
                nextBossAttempt = Elapsed + 1;
                return;
            }
            boss = activeEnemies[activeEnemies.Count - 1];
            EmitNoise(Player.transform.position, 40);
        }

        private void TickCampaign(float dt)
        {
            campaignTime += dt;
            Drain(ref food, ref foodReserve, campaign.foodSeconds, dt);
            Drain(ref water, ref waterReserve, campaign.waterSeconds, dt);
            FindApproach();
            if (!bossDefeated && boss == null && Elapsed >= nextBossAttempt) TryPlaceBoss();
            if (Elapsed >= nextRaider && ActiveCount < CurrentWave.populationLimit)
                nextRaider = Elapsed + (TryPlaceInShelter(campaign.raider, null) ? 40 : 3);
            TickFacilities();
            TickTeam(dt);
            AnimateSurvivor(dt);
            if (Driving || IsPlayerGrabbed || Player.IsTraversing || Player.IsResting) return;
            GatherExperience();
            if (choosing || !bossDefeated || Elapsed < Stage.holdSeconds || !Player.IsGrounded
                || !IsAtRescuePoint(Player.transform.position - RescuePoint)) return;
            if (FinalStage && (!RequestSupport ||
                !ArenaCover.Reaches(Player.transform.position, helicopter.position + Vector3.up, helicopter))) return;
            if (FinalStage)
            {
                departure = Time.unscaledTime;
                Player.BodyVisual.gameObject.SetActive(false);
                foreach (var member in team)
                    if (member != null) member.body.gameObject.SetActive(false);
                FlyHome();
            }
            Finish(SessionState.Won);
        }

        private static void Drain(ref float value, ref float reserve, float period, float dt)
        {
            float covered = Mathf.Min(reserve, dt);
            reserve -= covered;
            value = Mathf.Max(0, value - 100 * (dt - covered) / period);
        }

        private Vector3 detour;
        private float nextHint;

        // Keep the true objective and total distance on the map during a detour.
        private void FindApproach()
        {
            if (Elapsed < nextHint) return;
            nextHint = Elapsed + .35f;
            Vector3 previous = detour;
            detour = default;
            if (Driving || !Player.IsGrounded || Player.IsTraversing || Player.IsResting) return;
            Vector3 from = Player.transform.position;
            Vector3 target = OnRescueTrip ? RoutePoint(out _) : boss != null ? boss.transform.position : stageNumber == 1 && tutorialChest != null
                && Weapons.SlotCount == 1 && Elapsed < 35 ? tutorialChest.Target : RescuePoint;
            Vector3 forward = Vector3.ProjectOnPlane(target - from, Vector3.up);
            if (forward.sqrMagnitude < 36) return;
            forward.Normalize();
            if (Clear(from + forward * 5)) return;
            if (previous != default && (previous - from).sqrMagnitude > 2.25f
                && Vector3.Dot(previous - from, forward) > -.25f && Clear(previous))
            {
                detour = previous;
                return;
            }
            if (routeSearch.Find(from, target, GroundBounds, Ground, 96, out detour)) return;
            for (int a = 30; a <= 90; a += 30)
                for (int s = -1; s <= 1; s += 2)
                {
                    var turn = from + Quaternion.Euler(0, a * s, 0) * forward * 4f;
                    if (!Clear(turn)) continue;
                    var exit = turn + forward * 3;
                    if (!ArenaCover.CanTraverse(turn, exit) || ArenaCover.HasDrop(exit, Ground)) continue;
                    detour = turn;
                    return;
                }

            bool Clear(Vector3 end) => GroundBounds.Contains(new Vector3(end.x, GroundBounds.center.y, end.z))
                && ArenaCover.CanTraverse(from, end) && !ArenaCover.HasDrop(end, Ground);
        }

        internal void DropExperience(EnemyController enemy)
        {
            if (!Campaign || !IsRunning) return;
            campaignKills++;
            if (enemy == boss)
            {
                bossDefeated = true;
                boss = null;
                if (FinalStage) helicopter.gameObject.SetActive(true);
                detour = default;
            }
            if (dropCount == drops.Count)
                drops.Add(CampaignModel("Experience", ArenaModels.Experience, transform));
            var drop = drops[dropCount++];
            drop.position = enemy.transform.position - Vector3.up * .7f;
            drop.gameObject.SetActive(true);
        }

        private void GatherExperience()
        {
            Vector3 player = Player.transform.position;
            float range = GatherRadius;
            for (int i = dropCount - 1; i >= 0; i--)
            {
                Vector3 point = drops[i].position;
                if ((point - player).sqrMagnitude < 225)
                    drops[i].rotation = Quaternion.Euler(0, Elapsed * 74f, 0);
                if ((point - player).sqrMagnitude > range * range || Mathf.Abs(point.y - player.y) > 1.8f
                    || ArenaCover.Blocks(player, point)) continue;
                var collected = drops[i];
                collected.gameObject.SetActive(false);
                drops[i] = drops[--dropCount];
                drops[dropCount] = collected;
                pickupUntil = Elapsed + 1.05f;
                if (++scrapCount >= campaign.salvageInterval)
                {
                    scrapCount = 0;
                    AddMaterials(1);
                }
                if (++experience < RequiredExperience) continue;
                experience = 0;
                level++;
                choosing = true;
                resumeTimeScale = Time.timeScale;
                Time.timeScale = 0;
                SetAudioPaused(true);
                return;
            }
        }

        private void EndChoice()
        {
            if (!choosing) return;
            choosing = false;
            Time.timeScale = resumeTimeScale;
            SetAudioPaused(false);
            SurvivorInput.ConsumeMenuPress();
        }

        private void Upgrade(int index)
        {
            if (!choosing) return;
            if (upgrades[index] < campaign.upgradeLimit) upgrades[index]++;
            else if (index == 0)
            {
                if (!PlayerHealth.Heal(35)) fieldDressings++;
            }
            else if (index == 1)
            {
                food = 100;
                foodReserve += ReserveSeconds;
            }
            else
            {
                water = 100;
                waterReserve += ReserveSeconds;
            }
            EndChoice();
        }
    }
}

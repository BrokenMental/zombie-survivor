using System;
using UnityEngine;

namespace ZombieSurvivor
{
    [Serializable]
    internal sealed class ShelterProgress
    {
        public int next, level, experience, kills, party, recruits, dressings, materials, scraps, parts, rescued, order;
        public int[] upgrades;
        public float food, water, elapsed, foodReserve, waterReserve;

        internal bool Valid(CampaignSettings rules)
        {
            if (rules == null || next < 2 || next > rules.stages.Length || level < 1 || level > 1000000
                || experience < 0 || experience >= rules.firstLevel + (level - 1) / 2 || kills < 0
                || recruits < 0 || recruits > 3 || (party & ~recruits) != 0 || dressings < 0
                || materials < 0 || materials > 99 || scraps < 0 || scraps >= rules.salvageInterval
                || (parts & ~14) != 0 || rescued < 0 || rescued >= next || order < 0 || order > 2
                || !(food >= 0 && food <= 100 && water >= 0 && water <= 100)
                || !Duration(elapsed) || !Duration(foodReserve) || !Duration(waterReserve)
                || upgrades == null || upgrades.Length != 3) return false;
            foreach (int value in upgrades)
                if (value < 0 || value > rules.upgradeLimit) return false;
            return true;
        }

        private static bool Duration(float seconds) => seconds >= 0 && float.IsFinite(seconds);
    }

    public sealed partial class EncounterSession
    {
        private CheckpointStore shelters;
        private bool shelterWriteFailed;

        private void RecordShelter()
        {
            if (shelters == null || !Campaign || !CanAdvance) return;
            var data = new ArrivalCheckpoint { theme = CurrentTheme, isShelter = true };
            inventory.Capture(data);
            // District keys do not travel. Leave the current inventory untouched.
            data.progress = Array.FindAll(data.progress, item => item == InventoryItem.RoomKey);
            data.shelter = new ShelterProgress
            {
                next = stageNumber + 1, level = level, experience = experience, kills = campaignKills,
                party = party, recruits = recruits, dressings = fieldDressings, materials = materials,
                scraps = scrapCount, parts = unlockedParts, rescued = rescued, order = (int)order,
                upgrades = (int[])upgrades.Clone(), food = food, water = water, elapsed = campaignTime,
                foodReserve = foodReserve, waterReserve = waterReserve
            };
            shelterWriteFailed = !shelters.Write(data);
        }

        private void ContinueCampaign()
        {
            var data = shelters?.Latest;
            if (data?.shelter == null) return;
            campaign = Resources.Load<CampaignSettings>("Homecoming");
            var saved = data.shelter;
            if (!data.Valid() || !saved.Valid(campaign)) return;
            SurvivorInput.ConsumeMenuPress();
            inventory.Restore(data);
            stageNumber = saved.next;
            level = saved.level;
            experience = saved.experience;
            campaignKills = saved.kills;
            party = saved.party;
            recruits = saved.recruits;
            fieldDressings = saved.dressings;
            materials = saved.materials;
            scrapCount = saved.scraps;
            unlockedParts = saved.parts;
            rescued = saved.rescued;
            order = (Order)saved.order;
            Array.Copy(saved.upgrades, upgrades, upgrades.Length);
            food = saved.food;
            water = saved.water;
            campaignTime = saved.elapsed;
            foodReserve = saved.foodReserve;
            waterReserve = saved.waterReserve;
            shelterWriteFailed = false;
            LoadStage(true);
        }
    }
}

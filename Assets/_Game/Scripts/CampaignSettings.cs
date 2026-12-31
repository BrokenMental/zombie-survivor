using UnityEngine;

namespace ZombieSurvivor
{
    [CreateAssetMenu(menuName = "Zombie Survivor/Campaign")]
    public sealed class CampaignSettings : ScriptableObject
    {
        public enum Support { None, Scout, Gunner, Civilian, Military }

        [System.Serializable]
        public sealed class Stage
        {
            public string title;
            public ArenaDistrict.Theme theme;
            public Support support;
            public int holdSeconds;
            public EnemySettings boss;
            public string bossName;
            public WeaponSettings reward;
        }

        public Stage[] stages;
        public EnemySettings[] veterans;
        public EnemySettings raider;
        public int lateArrival = 180;
        [Min(1)] public int salvageInterval = 4;
        [Min(1)] public int modificationCost = 3;
        [Min(1)] public int fieldKitCost = 2;
        [Min(1)] public int rescueMaterials = 5;
        public int upgradeLimit = 5;
        public int firstLevel = 3;
        public float foodSeconds = 240f;
        public float waterSeconds = 180f;
    }
}

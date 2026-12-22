using UnityEngine;

namespace ZombieSurvivor
{
    [CreateAssetMenu(menuName = "Zombie Survivor/Enemy Settings")]
    public sealed class EnemySettings : ScriptableObject
    {
        public enum EnemyKind { Walker, Runner, Brute, Ambusher, Croucher, Tracker, Brawler, Charger, Armored, Lunger }
        public enum HearingBehavior { Investigate, LookOnly, Deaf }
        public EnemyKind kind;
        public bool blind;
        public HearingBehavior hearing;
        [Min(1)] public int health = 30;
        [Min(0)] public float speed = 2f;
        [Min(1)] public int contactDamage = 10;
        [Min(.1f)] public float contactRadius = 1f;
        [Min(1)] public float minimumSpawnDistance = 8f;
        [Min(1)] public float sightDistance = 10f;
        [Range(1, 180)] public float fieldOfView = 120f;
        [Min(0)] public float chaseMemory = 4f;
        [Min(0)] public float sprintMinDistance;
        [Min(0)] public float sprintDistance;
        [Min(1)] public float sprintMultiplier = 1f;
        [Min(0)] public float interceptSeconds = .55f;
        [Min(0)] public float callRadius = 22f;
        [Min(.1f)] public float pursuitWindup = .65f;
        [Min(1)] public float pursuitCooldown = 8f;
        [Min(.01f)] public float attackWindup = .24f;
        [Min(.01f)] public float attackRecovery = .24f;
        [Range(0, 1)] public float knockbackMultiplier = 1f;
        public Color color = new Color(.25f, .55f, .2f);

        internal float BodyRadius => kind == EnemyKind.Brute || kind == EnemyKind.Armored
            ? ArenaCover.BruteRadius : ArenaCover.BodyRadius;
    }
}

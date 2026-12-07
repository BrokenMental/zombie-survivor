using UnityEngine;

namespace ZombieSurvivor
{
    [CreateAssetMenu(menuName = "Zombie Survivor/Weapon Settings")]
    public sealed class WeaponSettings : ScriptableObject
    {
        public enum WeaponModel { Default, Pistol, Shotgun, Smg, Rifle, Club, Fists }
        public WeaponModel model;
        public string displayName = "Pistol";
        [Min(1)] public int damage = 15;
        [Min(.05f)] public float interval = .45f;
        [Min(.1f)] public float range = 21f;
        [Min(.1f)] public float projectileSpeed = 25;
        [Min(1)] public int pellets = 1;
        [Range(0, 180)] public float spread = 0;
        public AudioClip shotSound;
        [Range(.5f, 2f)] public float shotPitch = 1f;
        [Min(0f)] public float knockback = .3f;
        [Min(0f)] public float recoilPushback = 0f;
    }
}

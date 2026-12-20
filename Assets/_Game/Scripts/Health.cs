using System;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class Health : MonoBehaviour
    {
        internal enum HitRegion { Abdomen, UpperBody, LowerBody }
        internal HitRegion LastHitRegion { get; private set; }
        public int Current { get; private set; }
        public int Maximum { get; private set; }
        public bool IsDead => Current <= 0;
        public event Action Died;
        public event Action Damaged;
        private float invulnerability;
        private float nextDamageTime;

        public void ResetHealth(int maximum, float immunitySeconds)
        {
            Maximum = Mathf.Max(1, maximum);
            Current = Maximum;
            LastHitRegion = HitRegion.Abdomen;
            invulnerability = Mathf.Max(0, immunitySeconds);
            nextDamageTime = float.NegativeInfinity;
        }

        public bool Heal(int amount)
        {
            if (amount <= 0 || IsDead || Current >= Maximum) return false;
            Current = Mathf.Min(Maximum, Current + amount);
            return true;
        }

        public bool TakeDamage(int damage) => TakeDamage(damage, HitRegion.Abdomen);

        internal bool TakeDamage(int damage, HitRegion region)
        {
            if (Time.time < nextDamageTime) return false;
            return ApplyDamage(damage, region);
        }

        // Contact immunity suppresses repeated attacks, not a separate landing impact.
        internal bool TakeFallDamage(int damage) => ApplyDamage(damage, HitRegion.LowerBody);

        private bool ApplyDamage(int damage, HitRegion region)
        {
            if (damage <= 0 || IsDead) return false;
            Current = Mathf.Max(0, Current - damage);
            nextDamageTime = Time.time + invulnerability;
            LastHitRegion = region;
            Damaged?.Invoke();
            if (IsDead) Died?.Invoke();
            return true;
        }
    }
}

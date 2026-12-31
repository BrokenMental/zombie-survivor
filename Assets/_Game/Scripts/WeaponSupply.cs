using UnityEngine;

namespace ZombieSurvivor
{
    internal enum GunPart { None, Suppressor, Sight, Magazine }

    // One instance per acquired slot. The shared settings remain unchanged on restart.
    internal sealed class WeaponSupply
    {
        private readonly WeaponSettings settings;
        private float remaining;
        internal int Loaded { get; private set; }
        internal int Reserve { get; private set; }
        internal int Condition { get; private set; }
        internal GunPart Part { get; private set; }
        internal int Capacity => settings.magazineSize +
            (Part == GunPart.Magazine ? (settings.magazineSize + 1) / 2 : 0);

        internal void Fit(GunPart part)
        {
            if (settings.magazineSize <= 0 || part == Part) return;
            CancelReload();
            Part = part;
            int surplus = Mathf.Max(0, Loaded - Capacity);
            Reserve += surplus;
            Loaded -= surplus;
        }

        internal bool Reloading => remaining > 0f;
        internal float ReloadProgress => 1f - remaining / settings.reloadSeconds;

        internal WeaponSupply(WeaponSettings weapon)
        {
            settings = weapon;
            Loaded = settings.magazineSize;
            Reserve = settings.reserveRounds;
            Repair();
        }

        internal void Repair() => Condition = settings.durability;
        internal void CancelReload() => remaining = 0f;

        internal void SpendCondition() => Condition = Mathf.Max(0, Condition - 1);

        internal void SpendUse()
        {
            if (Condition == 0) return;
            if (settings.magazineSize > 0)
            {
                if (Loaded == 0) return;
                Loaded--;
            }
            SpendCondition();
        }

        internal bool ReadyToFire(float dt, bool requested)
        {
            if (Condition == 0) return false;
            int transfer = Mathf.Min(Capacity - Loaded, Reserve);
            if (Reloading)
            {
                remaining = Mathf.Max(0f, remaining - dt);
                if (Reloading) return false;
                Loaded += transfer;
                Reserve -= transfer;
            }
            else if ((requested || Loaded == 0) && transfer > 0)
            {
                remaining = settings.reloadSeconds;
                return false;
            }
            return Loaded > 0;
        }
    }
}

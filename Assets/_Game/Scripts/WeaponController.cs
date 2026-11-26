using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [DefaultExecutionOrder(10)]
    public sealed class WeaponController : MonoBehaviour
    {
        public EncounterSession Session;
        public WeaponSettings Pistol;
        public WeaponSettings Shotgun;
        public Projectile ProjectilePrefab;
        public Transform GunVisual;
        public int ActiveSlot { get; private set; }
        public int ShotsFired { get; private set; }
        public int ActiveProjectiles
        {
            get { int count = 0; foreach (var bullet in bullets) if (bullet.gameObject.activeSelf) count++; return count; }
        }
        public WeaponSettings ActiveWeapon => ActiveSlot == 0 ? Pistol : Shotgun;
        private readonly List<Projectile> bullets = new List<Projectile>();
        private readonly float[] readyAt = new float[2];
        private float nextShot;
        private float nextScan;
        private MeshFilter gunModel;
        private Renderer muzzleFlash;
        private AudioSource shotAudio;
        private float lastVisualShot = float.NegativeInfinity;

        private void Awake()
        {
            shotAudio = gameObject.AddComponent<AudioSource>();
            shotAudio.playOnAwake = false;
            shotAudio.spatialBlend = 0;
            shotAudio.volume = .65f;
            if (GunVisual == null) return;
            gunModel = GunVisual.GetComponentInChildren<MeshFilter>();
            if (gunModel == null) return;

            var flash = new GameObject("Muzzle Flash", typeof(MeshFilter), typeof(MeshRenderer));
            flash.transform.SetParent(gunModel.transform, false);
            flash.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Flash;
            muzzleFlash = flash.GetComponent<Renderer>();
            muzzleFlash.sharedMaterial = gunModel.GetComponent<Renderer>().sharedMaterial;
            muzzleFlash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            RefreshWeaponModel();
        }

        private void RefreshWeaponModel()
        {
            if (gunModel == null) return;
            bool longGun = ActiveSlot == 1;
            gunModel.sharedMesh = ArenaModels.Weapon(longGun);
            muzzleFlash.transform.localPosition = Vector3.forward * (longGun ? .79f : .44f);
            muzzleFlash.enabled = false;
            lastVisualShot = float.NegativeInfinity;
        }

        public void StopShotEffects()
        {
            lastVisualShot = float.NegativeInfinity;
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            if (shotAudio != null) shotAudio.Stop();
        }

        private void OnDisable() => StopShotEffects();

        public void ResetWeapons()
        {
            foreach (var bullet in bullets) bullet.gameObject.SetActive(false);
            ActiveSlot = 0;
            ShotsFired = 0;
            readyAt[0] = readyAt[1] = nextShot = nextScan = 0;
            StopShotEffects();
            RefreshWeaponModel();
        }
        public void SwitchWeapon()
        {
            if (!Session.IsRunning) return;
            ActiveSlot = 1 - ActiveSlot;
            nextScan = 0;
            RefreshWeaponModel();
            // Both the fired weapon's cooldown and the shared fire gate survive switching.
        }
        private void Update()
        {
            if (!Session.IsRunning) return;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) SwitchWeapon();
            if (Time.time < nextShot || Time.time < readyAt[ActiveSlot] || Time.time < nextScan) return;
            nextScan = Time.time + .15f;
            var settings = ActiveWeapon;
            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            if (!HasTarget(settings, origin, forward)) return;

            for (int i = 0; i < settings.pellets; i++)
            {
                Projectile bullet = null;
                foreach (var candidate in bullets) if (!candidate.gameObject.activeSelf) { bullet = candidate; break; }
                if (bullet == null) { bullet = Instantiate(ProjectilePrefab, Session.transform); bullets.Add(bullet); }
                bullet.Launch(Session, origin, PelletDirection(settings, forward, i), settings);
            }
            ShotsFired++;
            nextShot = readyAt[ActiveSlot] = Time.time + settings.interval;
            lastVisualShot = Time.time;
            if (muzzleFlash != null) muzzleFlash.enabled = true;
            if (settings.shotSound != null) shotAudio.PlayOneShot(settings.shotSound);
        }

        private bool HasTarget(WeaponSettings settings, Vector3 origin, Vector3 forward)
        {
            float rangeSquared = settings.range * settings.range;
            for (int i = 0; i < settings.pellets; i++)
            {
                Vector3 heading = PelletDirection(settings, forward, i);
                foreach (var enemy in Session.Enemies)
                {
                    if (!enemy.gameObject.activeSelf || enemy.Health.IsDead) continue;
                    Vector3 enemyPosition = enemy.transform.position;
                    Vector3 delta = enemyPosition - origin;
                    if (delta.sqrMagnitude > rangeSquared || Vector3.Dot(delta, forward) < 0) continue;
                    if (Projectile.HitDistance(delta, heading) <= settings.range && !ArenaCover.Blocks(origin, enemyPosition))
                        return true;
                }
            }
            return false;
        }

        internal static Vector3 PelletDirection(WeaponSettings settings, Vector3 forward, int pellet)
        {
            if (settings.pellets == 1) return forward;
            float angle = Mathf.Lerp(-settings.spread / 2, settings.spread / 2, (float)pellet / (settings.pellets - 1));
            return Quaternion.AngleAxis(angle, Vector3.up) * forward;
        }

        private void LateUpdate()
        {
            if (GunVisual == null) return;
            float age = Time.time - lastVisualShot;
            float kick = Mathf.Clamp01(1 - age / .14f);
            GunVisual.localPosition = Vector3.back * (.18f * kick);
            GunVisual.localRotation = Quaternion.Euler(-12f * kick, 0, 0);
            if (muzzleFlash != null) muzzleFlash.enabled = age < .075f;
        }
    }
}

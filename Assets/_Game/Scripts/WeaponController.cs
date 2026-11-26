using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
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
        private EnemyController target;
        private Vector3 aim = Vector3.forward;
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
            target = null;
            aim = Vector3.forward;
            StopShotEffects();
            RefreshWeaponModel();
        }
        public void SwitchWeapon()
        {
            if (!Session.IsRunning) return;
            ActiveSlot = 1 - ActiveSlot;
            target = null;
            nextScan = 0;
            RefreshWeaponModel();
            // Both the fired weapon's cooldown and the shared fire gate survive switching.
        }
        private void Update()
        {
            if (!Session.IsRunning) return;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) SwitchWeapon();
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + .15f;
                target = null;
                float nearest = ActiveWeapon.range * ActiveWeapon.range;
                foreach (var enemy in Session.Enemies)
                {
                    if (!enemy.gameObject.activeSelf || enemy.Health.IsDead) continue;
                    float distance = (enemy.transform.position - transform.position).sqrMagnitude;
                    if (distance <= nearest) { nearest = distance; target = enemy; }
                }
            }
            if (target == null || !target.gameObject.activeSelf || target.Health.IsDead) return;
            Vector3 delta = target.transform.position - transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude > ActiveWeapon.range * ActiveWeapon.range) return;
            if (delta.sqrMagnitude > .001f) aim = delta.normalized;
            if (Time.time < nextShot || Time.time < readyAt[ActiveSlot]) return;
            var settings = ActiveWeapon;
            for (int i = 0; i < settings.pellets; i++)
            {
                float angle = settings.pellets == 1 ? 0 : Mathf.Lerp(-settings.spread / 2, settings.spread / 2, (float)i / (settings.pellets - 1));
                Projectile bullet = null;
                foreach (var candidate in bullets) if (!candidate.gameObject.activeSelf) { bullet = candidate; break; }
                if (bullet == null) { bullet = Instantiate(ProjectilePrefab, Session.transform); bullets.Add(bullet); }
                bullet.Launch(Session, transform.position, Quaternion.Euler(0, angle, 0) * aim, settings);
            }
            ShotsFired++;
            nextShot = readyAt[ActiveSlot] = Time.time + settings.interval;
            lastVisualShot = Time.time;
            if (muzzleFlash != null) muzzleFlash.enabled = true;
            if (settings.shotSound != null) shotAudio.PlayOneShot(settings.shotSound);
        }
        private void LateUpdate()
        {
            if (GunVisual == null) return;
            float age = Time.time - lastVisualShot;
            float kick = Mathf.Clamp01(1 - age / .14f);
            GunVisual.SetPositionAndRotation(transform.position - aim * (.18f * kick),
                Quaternion.LookRotation(aim) * Quaternion.Euler(-12f * kick, 0, 0));
            if (muzzleFlash != null) muzzleFlash.enabled = age < .075f;
        }
    }
}

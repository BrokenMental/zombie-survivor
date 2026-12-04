using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [DefaultExecutionOrder(10)]
    public sealed class WeaponController : MonoBehaviour
    {
        public EncounterSession Session;
        public WeaponSettings Club;
        public WeaponSettings Pistol;
        public WeaponSettings Shotgun;
        public WeaponSettings[] ExtraWeapons = System.Array.Empty<WeaponSettings>();
        public Projectile ProjectilePrefab;
        public Transform GunVisual;
        public int ActiveSlot { get; private set; }
        public int ShotsFired { get; private set; }
        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        public int ActiveProjectiles
        {
            get { int count = 0; foreach (var bullet in bullets) if (bullet.gameObject.activeSelf) count++; return count; }
        }
        public WeaponSettings ActiveWeapon => loadout[ActiveSlot];
        public WeaponSettings NextWeapon => loadout[NextSlot];
        public int SlotCount => loadout.Count;
        private int NextSlot => (ActiveSlot + 1) % SlotCount;
        internal int SwitchSequence { get; private set; }
        internal Texture2D ModelPalette { get; private set; }
        internal WeaponSettings WeaponAt(int slot) => loadout[slot];
        internal IReadOnlyList<WeaponSettings> Firearms => firearms;
        private readonly List<Projectile> bullets = new List<Projectile>();
        private readonly List<WeaponSettings> loadout = new List<WeaponSettings>(5);
        private readonly List<WeaponSettings> firearms = new List<WeaponSettings>(4);
        private float[] readyAt;
        private float nextShot;
        private float nextScan;
        private EnemyController target;
        private MeshFilter gunModel;
        private MeshFilter handsModel;
        private MeshRenderer handsRenderer;
        private Renderer muzzleFlash;
        private AudioSource shotAudio;
        private FollowCamera view;
        private float lastVisualShot = float.NegativeInfinity;

        private void Awake()
        {
            if (Pistol != null) firearms.Add(Pistol);
            if (Shotgun != null && !firearms.Contains(Shotgun)) firearms.Add(Shotgun);
            foreach (var weapon in ExtraWeapons ?? System.Array.Empty<WeaponSettings>())
                if (weapon != null && weapon != Club && !firearms.Contains(weapon)) firearms.Add(weapon);
            loadout.Add(Club);
            readyAt = new float[firearms.Count + 1];
            if (Session != null && Session.ArenaCamera != null) Session.ArenaCamera.TryGetComponent(out view);
            shotAudio = gameObject.AddComponent<AudioSource>();
            shotAudio.playOnAwake = false;
            shotAudio.spatialBlend = 0;
            shotAudio.volume = .65f;
            if (GunVisual == null) return;
            gunModel = GunVisual.GetComponentInChildren<MeshFilter>();
            if (gunModel == null) return;
            Material modelMaterial = gunModel.GetComponent<Renderer>().sharedMaterial;
            ModelPalette = modelMaterial.mainTexture as Texture2D;

            var hands = new GameObject("Weapon Hands", typeof(MeshFilter), typeof(MeshRenderer));
            hands.transform.SetParent(gunModel.transform, false);
            handsModel = hands.GetComponent<MeshFilter>();
            handsRenderer = hands.GetComponent<MeshRenderer>();
            handsRenderer.sharedMaterial = modelMaterial;
            handsRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            handsRenderer.enabled = false;

            var flash = new GameObject("Muzzle Flash", typeof(MeshFilter), typeof(MeshRenderer));
            flash.transform.SetParent(gunModel.transform, false);
            flash.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Flash;
            muzzleFlash = flash.GetComponent<Renderer>();
            muzzleFlash.sharedMaterial = modelMaterial;
            muzzleFlash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            RefreshWeaponModel();
        }

        private void RefreshWeaponModel()
        {
            if (gunModel == null) return;
            var model = ModelFor(ActiveWeapon);
            gunModel.sharedMesh = ArenaModels.Weapon(model);
            handsModel.sharedMesh = ArenaModels.WeaponHands(model);
            float muzzle = model switch
            {
                WeaponSettings.WeaponModel.Shotgun => .79f,
                WeaponSettings.WeaponModel.Smg => .66f,
                WeaponSettings.WeaponModel.Rifle => 1f,
                _ => .44f
            };
            muzzleFlash.transform.localPosition = Vector3.forward * muzzle;
            muzzleFlash.enabled = false;
            lastVisualShot = float.NegativeInfinity;
        }

        internal WeaponSettings.WeaponModel ModelFor(WeaponSettings weapon) =>
            weapon.model == WeaponSettings.WeaponModel.Default
                ? (weapon == Shotgun ? WeaponSettings.WeaponModel.Shotgun : WeaponSettings.WeaponModel.Pistol)
                : weapon.model;

        public bool TryAcquire(WeaponSettings weapon)
        {
            if (!Session.IsRunning || !firearms.Contains(weapon) || loadout.Contains(weapon)) return false;
            loadout.Add(weapon);
            return true;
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
            loadout.Clear();
            loadout.Add(Club);
            ActiveSlot = 0;
            SwitchSequence = 0;
            ShotsFired = 0;
            System.Array.Clear(readyAt, 0, readyAt.Length);
            nextShot = nextScan = 0;
            target = null;
            AimDirection = transform.forward;
            StopShotEffects();
            RefreshWeaponModel();
        }
        public void SwitchWeapon()
        {
            if (!Session.IsRunning || SlotCount < 2) return;
            ActiveSlot = NextSlot;
            SwitchSequence++;
            target = null;
            nextScan = 0;
            RefreshWeaponModel();
            // Both the fired weapon's cooldown and the shared fire gate survive switching.
        }
        private void Update()
        {
            if (!Session.IsRunning) return;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) SwitchWeapon();
            var settings = ActiveWeapon;
            Vector3 origin = transform.position;
            UpdateTarget(origin, settings.range);
            AimDirection = transform.forward;
            if (target == null) return;

            Vector3 towardTarget = target.transform.position - origin;
            Vector3 horizontal = Vector3.ProjectOnPlane(towardTarget, Vector3.up);
            if (horizontal.sqrMagnitude > .0001f) transform.forward = horizontal;
            if (towardTarget.sqrMagnitude > .0001f) AimDirection = towardTarget.normalized;
            if (Time.time < nextShot || Time.time < readyAt[ActiveSlot]) return;
            nextShot = readyAt[ActiveSlot] = Time.time + settings.interval;
            lastVisualShot = Time.time;
            if (settings == Club)
            {
                target.TakeHit(settings.damage, origin);
                return;
            }

            for (int i = 0; i < settings.pellets; i++)
            {
                Projectile bullet = null;
                foreach (var candidate in bullets) if (!candidate.gameObject.activeSelf) { bullet = candidate; break; }
                if (bullet == null) { bullet = Instantiate(ProjectilePrefab, Session.transform); bullets.Add(bullet); }
                bullet.Launch(Session, origin, PelletDirection(settings, AimDirection, i), settings);
            }
            ShotsFired++;
            Session.EmitNoise(origin, settings.pellets > 1 ? 54f : 44f);
            if (muzzleFlash != null) muzzleFlash.enabled = true;
            if (settings.shotSound != null)
            {
                shotAudio.pitch = settings.shotPitch;
                shotAudio.PlayOneShot(settings.shotSound);
            }
        }

        private void UpdateTarget(Vector3 origin, float range)
        {
            float rangeSquared = range * range;
            if (target != null)
            {
                Vector3 position = target.transform.position;
                if (!target.gameObject.activeSelf || target.Health.IsDead || (position - origin).sqrMagnitude > rangeSquared
                    || ArenaCover.Blocks(origin, position) || !Session.Vision.CanSee(position))
                    nextScan = 0;
            }
            if (Time.time < nextScan) return;
            nextScan = Time.time + .08f;
            target = null;
            float bestDistance = rangeSquared;
            var active = Session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                if (enemy.Health.IsDead) continue;
                Vector3 position = enemy.transform.position;
                float distance = (position - origin).sqrMagnitude;
                if (distance > bestDistance || (target != null && distance == bestDistance) || ArenaCover.Blocks(origin, position)
                    || !Session.Vision.CanSee(position))
                    continue;
                bestDistance = distance;
                target = enemy;
            }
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
            bool firstPerson = view != null && view.Mode == FollowCamera.CameraMode.FirstPerson;
            Vector3 carryOffset = Vector3.zero;
            if (firstPerson)
            {
                float wide = Mathf.InverseLerp(.5f, 1.3f, Session.ArenaCamera.aspect);
                carryOffset = Vector3.Lerp(new Vector3(.11f, -.105f, .25f), new Vector3(.25f, -.16f, .04f), wide);
            }
            if (handsRenderer != null) handsRenderer.enabled = firstPerson;
            bool melee = ActiveWeapon == Club;
            float flinch = firstPerson ? Session.Player.HitReaction : 0f;
            GunVisual.localPosition = carryOffset + Vector3.back * (melee ? 0f : .18f * kick) + Vector3.down * (.08f * flinch);
            float pitch = -Mathf.Asin(Mathf.Clamp(AimDirection.y, -1f, 1f)) * Mathf.Rad2Deg;
            pitch += 16f * flinch;
            GunVisual.localRotation = melee
                ? Quaternion.Euler(pitch - 22f + 58f * kick, 12f - 42f * kick, -18f)
                : Quaternion.Euler(pitch - 12f * kick, 0, 0);
            if (muzzleFlash != null) muzzleFlash.enabled = !melee && age < .075f;
        }
    }
}

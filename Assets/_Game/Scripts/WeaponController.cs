using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [DefaultExecutionOrder(10)]
    public sealed class WeaponController : MonoBehaviour
    {
        private const float ClubRaisedAt = .065f;
        private const float ClubImpactAt = .14f;
        private const float ClubFollowThroughAt = .215f;
        private const float ClubRecoveredAt = .42f;
        private const float PunchWindupAt = .055f;
        private const float PunchImpactAt = .105f;
        private const float PunchFollowThroughAt = .18f;
        private const float PunchRecoveredAt = .30f;
        internal static string WeaponName(WeaponSettings.WeaponModel model) => model switch
        {
            WeaponSettings.WeaponModel.Fists => "주먹",
            WeaponSettings.WeaponModel.Club => "몽둥이",
            WeaponSettings.WeaponModel.Shotgun => "산탄총",
            WeaponSettings.WeaponModel.Smg => "기관단총",
            WeaponSettings.WeaponModel.Rifle => "소총",
            _ => "권총"
        };
        public EncounterSession Session;
        public WeaponSettings Fists;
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
        internal MeshFilter VisibleWeapon => gunRenderer != null && gunRenderer.enabled && !gunRenderer.forceRenderingOff
            && gunRenderer.gameObject.activeInHierarchy ? gunModel : null;
        internal WeaponSettings WeaponAt(int slot) => loadout[slot];
        internal IReadOnlyList<WeaponSettings> Firearms => firearms;
        private readonly List<Projectile> bullets = new List<Projectile>();
        private readonly List<WeaponSettings> loadout = new List<WeaponSettings>(5);
        private readonly List<WeaponSettings> firearms = new List<WeaponSettings>(4);
        private float[] readyAt;
        private WeaponSupply[] supplies;
        internal int ServiceFrame { get; set; } = -1;
        internal WeaponSupply Supply => supplies[ActiveSlot];
        internal WeaponSupply NextSupply => supplies[NextSlot];
        internal bool Broken => !IsUnarmed && Supply.Condition == 0;
        internal bool CanStrike => !IsUnarmed && !Broken;
        private float nextShot;
        private float nextScan;
        private EnemyController target;
        private MeshFilter gunModel;
        private Vector3 originalWeaponScale;
        private MeshRenderer gunRenderer;
        private MaterialPropertyBlock weaponTint;
        private int lastTintState = -1;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MeshFilter handsModel;
        private MeshRenderer handsRenderer;
        private MeshFilter reloadAmmo;
        private MeshRenderer reloadAmmoRenderer, reloadHand;
        private Renderer muzzleFlash;
        private const float ShotVolume = .65f;
        private AudioSource shotAudio;
        private FollowCamera view;
        private float lastVisualShot = float.NegativeInfinity;
        private ShotMotion shotMotion;

        internal readonly struct ShotMotion
        {
            internal readonly float MuzzleDegrees, Retreat, ShoulderDegrees, CameraDegrees, Recovery;

            private ShotMotion(float muzzle, float retreat, float shoulder, float camera, float recovery)
            {
                MuzzleDegrees = muzzle;
                Retreat = retreat;
                ShoulderDegrees = shoulder;
                CameraDegrees = camera;
                Recovery = recovery;
            }

            internal static ShotMotion For(WeaponSettings.WeaponModel model) => model switch
            {
                WeaponSettings.WeaponModel.Pistol => new ShotMotion(13f, .085f, 1.6f, .34f, .18f),
                WeaponSettings.WeaponModel.Smg => new ShotMotion(4f, .055f, 1.1f, .18f, .13f),
                WeaponSettings.WeaponModel.Rifle => new ShotMotion(7f, .105f, 3.6f, .52f, .22f),
                WeaponSettings.WeaponModel.Shotgun => new ShotMotion(11f, .15f, 6f, .82f, .28f),
                _ => default
            };

            // The wrist moves on discharge. The shoulder absorbs the kick slightly later.
            internal float Wrist(float age) => age >= Recovery ? 0f :
                (.55f + .45f * Phase(age, 0f, .025f)) * (1f - Phase(age, .025f, Recovery * .85f));

            internal float Shoulder(float age) => age >= Recovery ? 0f :
                ShoulderDegrees * Phase(age, 0f, .05f) * (1f - Phase(age, .05f, Recovery));
        }

        internal float ShoulderRecoil => shotMotion.Shoulder(Time.time - lastVisualShot);
        private float attackBlend;
        private float clubStarted = float.NegativeInfinity;
        private bool clubImpactPending;
        private int punchSide = 1;
        private float ClubAge => Time.time - clubStarted;
        public bool IsUnarmed => ActiveWeapon == Fists || ModelFor(ActiveWeapon) == WeaponSettings.WeaponModel.Fists;
        private bool IsMeleeWeapon(WeaponSettings weapon) =>
            weapon == Fists || weapon == Club
            || (weapon != null && (weapon.model == WeaponSettings.WeaponModel.Club || weapon.model == WeaponSettings.WeaponModel.Fists));
        internal Quaternion ClubTorsoRotation
        {
            get
            {
                float age = ClubAge;
                if (IsUnarmed)
                {
                    if (age >= PunchRecoveredAt) return Quaternion.identity;
                    float windup = Phase(age, 0f, PunchWindupAt);
                    float jab = Phase(age, PunchWindupAt, PunchImpactAt);
                    float recover = 1f - Phase(age, PunchFollowThroughAt, PunchRecoveredAt);
                    return Quaternion.Euler(7f * jab * recover, punchSide * (12f * windup - 28f * jab) * recover, 0f);
                }
                if (age >= ClubRecoveredAt) return Quaternion.identity;
                float raise = Phase(age, 0f, ClubRaisedAt);
                float strike = Phase(age, ClubRaisedAt - .018f, ClubFollowThroughAt - .018f);
                float recoverClub = 1f - Phase(age, ClubFollowThroughAt, ClubRecoveredAt);
                return Quaternion.Euler(9f * strike * recoverClub, (26f * raise - 54f * strike) * recoverClub, 6f * strike * recoverClub);
            }
        }

        private void Awake()
        {
            if (Fists == null)
            {
                Fists = ScriptableObject.CreateInstance<WeaponSettings>();
                Fists.name = "Fists";
                Fists.model = WeaponSettings.WeaponModel.Fists;
                Fists.displayName = "Fists";
                Fists.damage = 10;
                Fists.interval = .48f;
                Fists.range = 1.65f;
                Fists.knockback = .30f;
                Fists.pellets = 1;
                Fists.recoilPushback = 0f;
            }
            if (Pistol != null) firearms.Add(Pistol);
            if (Shotgun != null && !firearms.Contains(Shotgun)) firearms.Add(Shotgun);
            foreach (var weapon in ExtraWeapons ?? System.Array.Empty<WeaponSettings>())
                if (weapon != null && weapon != Club && weapon != Fists && !firearms.Contains(weapon)) firearms.Add(weapon);
            loadout.Add(Fists);
            readyAt = new float[firearms.Count + 4];
            supplies = new WeaponSupply[readyAt.Length];
            if (Session != null && Session.ArenaCamera != null) Session.ArenaCamera.TryGetComponent(out view);
            shotAudio = gameObject.AddComponent<AudioSource>();
            shotAudio.playOnAwake = false;
            shotAudio.spatialBlend = 0;
            shotAudio.volume = ShotVolume;
            if (GunVisual == null) return;
            gunModel = GunVisual.GetComponentInChildren<MeshFilter>();
            if (gunModel == null) return;
            originalWeaponScale = gunModel.transform.localScale;
            gunRenderer = gunModel.GetComponent<MeshRenderer>();
            weaponTint = new MaterialPropertyBlock();
            Material modelMaterial = gunRenderer.sharedMaterial;
            ModelPalette = modelMaterial.mainTexture as Texture2D;

            var hands = new GameObject("Weapon Hands", typeof(MeshFilter), typeof(MeshRenderer));
            hands.transform.SetParent(gunModel.transform, false);
            handsModel = hands.GetComponent<MeshFilter>();
            handsRenderer = hands.GetComponent<MeshRenderer>();
            handsRenderer.sharedMaterial = modelMaterial;
            handsRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            handsRenderer.enabled = false;
            reloadHand = ReloadPart("Loading hand", ArenaModels.ReloadPalm());
            reloadAmmoRenderer = ReloadPart("Loading ammunition", null);
            reloadAmmo = reloadAmmoRenderer.GetComponent<MeshFilter>();

            MeshRenderer ReloadPart(string name, Mesh mesh)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(hands.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = modelMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.enabled = false;
                return renderer;
            }

            var flash = new GameObject("Muzzle Flash", typeof(MeshFilter), typeof(MeshRenderer));
            flash.transform.SetParent(gunModel.transform, false);
            flash.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Flash;
            muzzleFlash = flash.GetComponent<Renderer>();
            muzzleFlash.sharedMaterial = modelMaterial;
            muzzleFlash.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            RefreshWeaponModel();
        }

        internal bool CanModify => !IsUnarmed && !IsMeleeWeapon(ActiveWeapon) && Supply != null && ActiveWeapon.magazineSize > 0;
        private bool Suppressed => Supply?.Part == GunPart.Suppressor;
        internal float EffectiveRange(WeaponSettings weapon) =>
            weapon.range * (weapon == ActiveWeapon && Supply?.Part == GunPart.Sight ? 1.25f : 1f);

        internal void Fit(GunPart part)
        {
            if (!CanModify) return;
            Supply.Fit(part);
            RefreshWeaponModel();
        }

        private void RefreshWeaponModel()
        {
            if (gunModel == null) return;
            var model = ModelFor(ActiveWeapon);
            float scale = ArenaModels.HeldScale(model);
            gunModel.transform.localScale = originalWeaponScale * scale;
            handsModel.transform.localScale = Vector3.one / scale;
            gunModel.sharedMesh = Supply != null && Supply.Part != GunPart.None
                ? ArenaModels.ModifiedGun(model, ActiveWeapon.campaignReward, Supply.Part)
                : ActiveWeapon.campaignReward ? ArenaModels.RewardWeapon(model) : ArenaModels.Weapon(model);
            handsModel.sharedMesh = ArenaModels.WeaponHands(model, false);
            var (height, muzzle) = model switch
            {
                WeaponSettings.WeaponModel.Shotgun => (.084f, .735f),
                WeaponSettings.WeaponModel.Smg => (.078f, .58f),
                WeaponSettings.WeaponModel.Rifle => (.078f, ActiveWeapon.campaignReward ? .74f : .88f),
                _ => (.086f, .382f)
            };
            // The burst mesh is centered .10 above its pivot. Keep it on the bore when scaled.
            if (Suppressed) muzzle += .16f;
            const float burst = .46f;
            muzzleFlash.transform.localScale = Vector3.one * burst;
            muzzleFlash.transform.localPosition = new Vector3(0f, height - .10f * burst, muzzle);
            muzzleFlash.enabled = false;
            lastVisualShot = float.NegativeInfinity;
            lastTintState = -1;
            CancelClubSwing();
        }

        internal WeaponSettings.WeaponModel ModelFor(WeaponSettings weapon) =>
            weapon.model == WeaponSettings.WeaponModel.Default
                ? (weapon == Shotgun ? WeaponSettings.WeaponModel.Shotgun : WeaponSettings.WeaponModel.Pistol)
                : weapon.model;

        public bool TryAcquire(WeaponSettings weapon)
        {
            if (!Session.IsRunning || weapon == null) return false;
            bool allowed = weapon == Club || firearms.Contains(weapon) || (weapon.campaignReward && Session.HasReward(weapon));
            if (!allowed || SlotCount >= supplies.Length || loadout.Contains(weapon)) return false;
            supplies[SlotCount] = new WeaponSupply(weapon);
            loadout.Add(weapon);
            return true;
        }

        internal WeaponSupply SupplyFor(WeaponSettings weapon)
        {
            int slot = loadout.IndexOf(weapon);
            return slot > 0 ? supplies[slot] : null;
        }

        internal bool ReleaseWeapon(WeaponSettings weapon, WeaponSupply supply, out float ready)
        {
            ready = 0;
            int slot = loadout.IndexOf(weapon);
            if (slot <= 0 || supply == null || supplies[slot] != supply) return false;
            ready = readyAt[slot];
            supply.CancelReload();
            loadout.RemoveAt(slot);
            int remaining = SlotCount - slot;
            System.Array.Copy(supplies, slot + 1, supplies, slot, remaining);
            System.Array.Copy(readyAt, slot + 1, readyAt, slot, remaining);
            supplies[SlotCount] = null;
            readyAt[SlotCount] = 0f;
            if (ActiveSlot == slot)
            {
                ActiveSlot = 0;
                StopShotEffects();
                RefreshWeaponModel();
            }
            else if (ActiveSlot > slot) ActiveSlot--;
            return true;
        }

        internal bool RetrieveWeapon(WeaponSettings weapon, WeaponSupply supply, float ready)
        {
            if (!Session.IsRunning || supply == null || SlotCount >= supplies.Length || loadout.Contains(weapon))
                return false;
            supplies[SlotCount] = supply;
            readyAt[SlotCount] = ready;
            loadout.Add(weapon);
            return true;
        }

        public void StopShotEffects()
        {
            lastVisualShot = float.NegativeInfinity;
            CancelClubSwing();
            target = null;
            attackBlend = 0f;
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            if (shotAudio != null) shotAudio.Stop();
        }

        internal void SetShotGain(float gain)
        {
            if (shotAudio != null) shotAudio.volume = ShotVolume * gain;
        }

        internal void SetShotAudioPaused(bool paused)
        {
            if (shotAudio == null) return;
            if (paused) shotAudio.Pause();
            else shotAudio.UnPause();
        }

        private void OnDisable() => StopShotEffects();

        // Keep LateUpdate running for the traveler's arms and first-person visibility.
        internal bool SuppressAttacksForBenchmark { get; set; }

        public void ResetWeapons()
        {
            SuppressAttacksForBenchmark = false;
            foreach (var bullet in bullets) bullet.gameObject.SetActive(false);
            loadout.Clear();
            loadout.Add(Fists);
            ActiveSlot = 0;
            SwitchSequence = 0;
            ShotsFired = 0;
            System.Array.Clear(readyAt, 0, readyAt.Length);
            System.Array.Clear(supplies, 0, supplies.Length);
            nextShot = nextScan = 0;
            target = null;
            AimDirection = transform.forward;
            StopShotEffects();
            RefreshWeaponModel();
        }
        public void SwitchWeapon()
        {
            if (!Session.IsRunning || Session.Player.IsUsingObstacle || SlotCount < 2) return;
            Supply?.CancelReload();
            ActiveSlot = NextSlot;
            SwitchSequence++;
            CancelClubSwing();
            target = null;
            nextScan = 0;
            RefreshWeaponModel();
            // Both the fired weapon's cooldown and the shared fire gate survive switching.
        }
        private void Update()
        {
            if (SuppressAttacksForBenchmark) return;
            if (!Session.IsRunning || Session.Driving || Session.IsCinematicPlaying || Session.IsPlayerGrabbed) return;
            if (Session.Player.IsTripping || Session.Player.IsResting || Session.Player.IsHiding || Session.Player.IsClimbingLadder || Session.Player.IsUsingObstacle)
            {
                CancelClubSwing();
                target = null;
                nextScan = 0f;
                return;
            }
            if (SurvivorInput.Switch) SwitchWeapon();
            var settings = ActiveWeapon;
            bool melee = IsMeleeWeapon(settings);
            bool fists = settings == Fists || ModelFor(settings) == WeaponSettings.WeaponModel.Fists;
            bool service = ServiceFrame == Time.frameCount || SurvivorInput.Press(Key.R, SurvivorInput.Pad?.dpad.down);
            if (Broken)
            {
                if (service && Session.TryRepairWeapon()) Supply.Repair();
                target = null;
                return;
            }
            if (!melee && !Supply.ReadyToFire(Time.deltaTime, service))
            {
                target = null;
                nextScan = 0f;
                return;
            }
            if (melee && Session.Player.IsRolling)
            {
                CancelClubSwing();
                target = null;
                nextScan = 0f;
                return;
            }
            Vector3 origin = transform.position;
            float impactAt = fists ? PunchImpactAt : ClubImpactAt;
            bool impact = melee && clubImpactPending && ClubAge >= impactAt;
            if (impact) nextScan = 0f;
            UpdateTarget(origin, EffectiveRange(settings));
            AimDirection = transform.forward;
            if (impact) clubImpactPending = false;
            if (target == null) return;

            Vector3 towardTarget = target.transform.position - origin;
            Vector3 horizontal = Vector3.ProjectOnPlane(towardTarget, Vector3.up);
            if (horizontal.sqrMagnitude > .0001f) transform.forward = horizontal;
            if (towardTarget.sqrMagnitude > .0001f) AimDirection = towardTarget.normalized;
            if (impact)
            {
                // Death can swap-remove the primary from the enemy list. Pick both before applying damage.
                var secondary = settings.sweepDamage > 0 ? SweepTarget(origin, settings.range) : null;
                target.TakeHit(Session.AttackPower(settings.damage), origin, settings.knockback, AimDirection, melee: true);
                if (secondary != null)
                {
                    secondary.TakeHit(Session.AttackPower(settings.sweepDamage), origin, settings.knockback,
                        (secondary.transform.position - origin).normalized, melee: true);
                    Session.ShowInteractionTooltip("휩쓸기 · 두 번째 적 타격");
                }
                Supply?.SpendUse();
                return;
            }
            if (Time.time < nextShot || Time.time < readyAt[ActiveSlot]) return;
            nextShot = readyAt[ActiveSlot] = Time.time + settings.interval;
            if (melee)
            {
                if (fists) punchSide = -punchSide;
                clubStarted = Time.time;
                clubImpactPending = true;
                return;
            }
            Supply.SpendUse();
            lastVisualShot = Time.time;
            shotMotion = ShotMotion.For(ModelFor(settings));

            for (int i = 0; i < settings.pellets; i++)
            {
                Projectile bullet = null;
                foreach (var candidate in bullets) if (!candidate.gameObject.activeSelf) { bullet = candidate; break; }
                if (bullet == null) { bullet = Instantiate(ProjectilePrefab, Session.transform); bullets.Add(bullet); }
                bullet.Launch(Session, origin, PelletDirection(settings, AimDirection, i), settings);
            }
            ShotsFired++;
            if (VisualTrial.CameraWork) Session.ShotKick(shotMotion.CameraDegrees);
            if (settings.recoilPushback > 0f && Session.Player != null)
                Session.Player.ApplyRecoilPushback(-AimDirection, settings.recoilPushback);
            Session.EmitNoise(origin, (settings.pellets > 1 ? 54f : 44f) * (Suppressed ? .42f : 1f));
            if (muzzleFlash != null) muzzleFlash.enabled = true;
            if (settings.shotSound != null)
            {
                shotAudio.pitch = settings.shotPitch;
                shotAudio.PlayOneShot(settings.shotSound, Suppressed ? .42f : 1f);
            }
        }

        private EnemyController SweepTarget(Vector3 origin, float range)
        {
            EnemyController nearest = null;
            float best = range * range;
            foreach (var enemy in Session.ActiveEnemies)
            {
                if (enemy == target || enemy.Health.IsDead) continue;
                Vector3 point = enemy.transform.position;
                Vector3 delta = point - origin;
                if (delta.sqrMagnitude > best || Vector3.Dot(delta.normalized, AimDirection) < .707107f
                    || ArenaCover.Blocks(origin, point) || !Session.Vision.CanSee(point)) continue;
                best = delta.sqrMagnitude;
                nearest = enemy;
            }
            return nearest;
        }

        private void CancelClubSwing()
        {
            clubStarted = float.NegativeInfinity;
            clubImpactPending = false;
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
            if (gunModel == null || Session == null) return;
            var player = Session.Player;
            var model = ModelFor(ActiveWeapon);
            bool fists = model == WeaponSettings.WeaponModel.Fists;
            bool melee = model == WeaponSettings.WeaponModel.Club || fists;
            float age = Time.time - lastVisualShot;
            float kick = shotMotion.Wrist(age);
            bool hideWeapon = Session.InFlight || Session.Driving || Session.IsCinematicPlaying || Session.State == EncounterSession.SessionState.Ready || fists
                || player.IsClimbingLadder || (player.IsUsingObstacle && !player.IsStrikingWindow);
            bool firstPerson = !Session.Driving && !Session.IsCinematicPlaying && view != null && view.Mode == FollowCamera.CameraMode.FirstPerson;
            bool passivePose = player.IsResting || player.IsHiding;
            bool loading = !melee && Supply.Reloading && !passivePose && !player.IsTripping && !hideWeapon && !Session.IsPlayerGrabbed && !player.IsRolling;
            bool firearmLowReady = !melee && !firstPerson;
            float carryBlend = player.IsHiding ? 1f : player.RestGripBlend;
            float clubAge = ClubAge;
            bool clubSwing = model == WeaponSettings.WeaponModel.Club && !passivePose && clubAge < ClubRecoveredAt;
            bool punchSwing = fists && !passivePose && clubAge < PunchRecoveredAt;
            bool attacking = !passivePose && !player.IsTripping && !loading && (melee ? (clubSwing || punchSwing) : Session.IsRunning && (target != null || age < .20f));
            bool usingItem = player.UpdateItemGesture(loading || attacking || player.IsUsingObstacle || Session.IsPlayerGrabbed || Session.Driving ||
                Session.IsCinematicPlaying || player.HitReaction > 0f, firstPerson);
            hideWeapon |= usingItem || player.ShrubHideBlend > 0f;
            // Commit the attack pose with the shot. Drawing early and returning to carry use the same hand path.
            if (attacking && age < .075f) attackBlend = 1f;
            else attackBlend = Mathf.MoveTowards(attackBlend, attacking ? 1f : 0f, Time.deltaTime / (attacking ? .14f : .32f));
            float draw = Mathf.SmoothStep(0f, 1f, attackBlend) * (1f - carryBlend);
            if (melee) draw = clubSwing ? Phase(clubAge, 0f, ClubRaisedAt)
                * (1f - Phase(clubAge, ClubFollowThroughAt, ClubRecoveredAt)) : 0f;
            float flinch = firstPerson ? player.HitReaction : 0f;
            float pitch = -Mathf.Asin(Mathf.Clamp(AimDirection.y, -1f, 1f)) * Mathf.Rad2Deg + 16f * flinch;
            Quaternion aim = Quaternion.Euler(pitch - shotMotion.MuzzleDegrees * kick, 0f, 0f);
            Vector3 barrel = gunModel.transform.localPosition;
            Vector3 ready = aim * barrel + Vector3.back * (shotMotion.Retreat * kick) + Vector3.down * (.08f * flinch);
            Pose standingCarry = CarryPose(model, player.ArmSwing, false, firearmLowReady);
            float running = player.RunPoseWeight;
            Pose runTorso = player.TorsoPose;
            Vector3 torsoPivot = TravelerRig.Pivot;
            bool movingTorso = runTorso.position != Vector3.zero || runTorso.rotation != Quaternion.identity;
            if (movingTorso)
            {
                float swing = player.ArmSwing;
                if (melee)
                {
                    standingCarry.position += new Vector3(0f, .09f + swing * .23f, swing * .50f) * running;
                    standingCarry.rotation *= Quaternion.Euler(swing * 40f * running, 0f, 0f);
                }
                if (!firstPerson)
                {
                    standingCarry.position = torsoPivot + runTorso.position + runTorso.rotation * (standingCarry.position - torsoPivot);
                    standingCarry.rotation = runTorso.rotation * standingCarry.rotation;
                }
            }
            Pose restingCarry = CarryPose(model, 0f, true, false);
            if (player.LieBlend > 0f)
                restingCarry = BlendCarry(restingCarry, new Pose(new Vector3(.38f, -.38f, -.18f), Quaternion.identity), player.LieBlend);
            Pose carry = BlendCarry(standingCarry, restingCarry, carryBlend);
            if (!passivePose && player.CrouchPoseBlend > 0f)
            {
                Vector3 crouchOffset = ArenaModels.CrouchTorsoOffset * player.CrouchPoseBlend;
                carry.position += crouchOffset;
                ready += crouchOffset;
            }
            if (firstPerson && !passivePose)
            {
                float wide = Mathf.InverseLerp(.5f, 1.3f, Session.ArenaCamera.aspect);
                Vector3 eyeOffset = Vector3.Lerp(new Vector3(.11f, -.105f, .25f), new Vector3(.25f, -.16f, .04f), wide);
                // Keep short barrels visible through the return stroke, clear of the action row.
                if (model == WeaponSettings.WeaponModel.Pistol) eyeOffset += new Vector3(-.07f, .095f, .06f);
                else if (model == WeaponSettings.WeaponModel.Smg) eyeOffset += new Vector3(-.05f, .045f, 0f);
                ready += eyeOffset;
                if (melee) carry.position += new Vector3(eyeOffset.x * .55f, .04f, .32f + eyeOffset.z);
            }
            Vector3 mount = Vector3.Lerp(carry.position, ready, draw);
            bool oneHandedCarry = model == WeaponSettings.WeaponModel.Club && !passivePose;
            if (VisualTrial.View && firstPerson && oneHandedCarry && player.IsMoving && !RuntimeOptions.Steady
                && !clubSwing && !player.IsStrikingWindow && !passivePose && !player.IsRolling && draw <= 0f)
            {
                float step = player.StepAngle;
                mount += new Vector3(.012f * Mathf.Sin(step), -.009f * Mathf.Cos(2f * step), 0f);
            }
            if (VisualTrial.CameraWork && firstPerson && !RuntimeOptions.Steady && draw<=0 && !passivePose && !clubSwing)
                mount.y += .004f*Mathf.Sin(Time.time*2.6f);
            float reachAround = Mathf.Sin(draw * Mathf.PI);
            mount += reachAround * new Vector3(firearmLowReady ? .035f : .12f, .04f, 0f);
            Quaternion rotation = Quaternion.Slerp(carry.rotation, aim, draw);
            if (clubSwing)
            {
                Vector3 viewOffset = firstPerson ? new Vector3(.05f, -.12f, .25f) : Vector3.zero;
                Vector3 crouchOffset = ArenaModels.CrouchTorsoOffset * player.CrouchPoseBlend;
                Pose strike = ClubSwingPose(clubAge, carry, viewOffset + crouchOffset, pitch);
                mount = strike.position;
                rotation = strike.rotation;
            }
            float progress = loading ? Supply.ReloadProgress : 0;
            float lift = Phase(progress, 0, .21f) * (1 - Phase(progress, .80f, 1));
            if (loading)
            {
                // Present the feed port, seat the round, then bring the muzzle back on line.
                float seat = Phase(progress, .61f, .70f) * (1 - Phase(progress, .70f, .78f));
                // Eye height changes when crouching or looking downhill.
                Transform parent = GunVisual.parent;
                Vector3 chest = firstPerson ? parent.InverseTransformPoint(
                    view.transform.TransformPoint(new Vector3(.14f, -.105f, .54f))) :
                    new Vector3(.105f, .08f, .36f) + ArenaModels.CrouchTorsoOffset * player.CrouchPoseBlend;
                mount = Vector3.Lerp(mount, chest + Vector3.up * (.026f * seat), lift);
                Quaternion tilt = Quaternion.Euler(-14 - seat * 6, -23, -48);
                if (firstPerson) tilt = Quaternion.Inverse(parent.rotation) * view.transform.rotation * tilt;
                rotation = Quaternion.Slerp(rotation, tilt, lift);
            }
            float tuck = player.RollTuck;
            if (tuck > 0f)
            {
                Vector3 tuckedGrip = firstPerson ? new Vector3(.23f, -.41f, .19f) : new Vector3(.16f, -.065f, .23f);
                mount = Vector3.Lerp(mount, tuckedGrip, tuck);
                rotation = Quaternion.Slerp(rotation, Quaternion.Euler(22f, -64f, -20f), tuck);
            }
            Transform body = player.BodyVisual;
            bool followBody = body != null && !firstPerson;
            Quaternion hitTilt = player.HitTilt;
            if (followBody && hitTilt != Quaternion.identity)
            {
                mount = PlayerController.TiltPoint(mount, hitTilt);
                rotation = hitTilt * rotation;
            }
            Quaternion bodyRotation = Quaternion.identity;
            if (followBody)
                bodyRotation = melee || player.IsRolling ? body.localRotation
                    : Quaternion.Slerp(body.localRotation, player.StanceRotation, draw);
            Vector3 bodyOffset = followBody ? body.localPosition : Vector3.zero;
            GunVisual.SetLocalPositionAndRotation(bodyOffset + bodyRotation * (mount - rotation * barrel), bodyRotation * rotation);
            if ((tuck > 0f || player.LandingWeight > 0f) && followBody) KeepWeaponAboveFloor(player.transform.position.y - 1f);
            bool showFirstPersonWeapon = !hideWeapon && !passivePose && (oneHandedCarry || lift > .04f || draw > .04f || player.IsStrikingWindow);
            bool showFirstPersonPunch = firstPerson && punchSwing && !Session.IsCinematicPlaying && Session.State != EncounterSession.SessionState.Ready;
            gunRenderer.forceRenderingOff = hideWeapon || (firstPerson && !showFirstPersonWeapon);
            int tintState = IsUnarmed || Supply == null ? 0 : Broken ? 2
                : (ActiveWeapon.durability > 0 && Supply.Condition * 4 <= ActiveWeapon.durability) ? 1 : 0;
            if (tintState != lastTintState && weaponTint != null)
            {
                lastTintState = tintState;
                Color tint = tintState == 2 ? new Color(.56f, .44f, .44f, 1f)
                    : tintState == 1 ? new Color(.84f, .78f, .74f, 1f) : Color.white;
                weaponTint.SetColor(BaseColorId, tint);
                gunRenderer.SetPropertyBlock(weaponTint);
            }
            handsRenderer.enabled = (firstPerson && showFirstPersonWeapon && !player.IsStrikingWindow) || showFirstPersonPunch;
            bool holdsFlashlight = Session.Vision.HoldingFlashlight;
            bool feed = loading && !hideWeapon && !holdsFlashlight;
            Vector3 loadingWrist = Vector3.zero;
            float reach = Phase(progress, .12f, .40f) * (1 - Phase(progress, .74f, .94f));
            reloadHand.enabled = feed && firstPerson && handsRenderer.enabled;
            reloadAmmoRenderer.enabled = feed && progress >= .37f && progress < .69f;
            if (feed)
            {
                bool shell = model == WeaponSettings.WeaponModel.Shotgun;
                float forward = model switch
                {
                    WeaponSettings.WeaponModel.Smg => .246f,
                    WeaponSettings.WeaponModel.Rifle => .172f,
                    WeaponSettings.WeaponModel.Shotgun => .16f,
                    _ => 0f
                };
                Vector3 socket = new Vector3(0, shell ? -.068f : -.175f, forward) * ArenaModels.HeldScale(model);
                Vector3 approach = socket + new Vector3(-.04f, -.18f, -.04f);
                Vector3 pocket = new Vector3(-.20f, -.36f, -.10f);
                Vector3 cartridge = Vector3.Lerp(pocket, approach, Phase(progress, .38f, .57f));
                cartridge = Vector3.Lerp(cartridge, socket, Phase(progress, .57f, .71f));
                reloadAmmo.sharedMesh = ArenaModels.ReloadAmmo(shell);
                reloadAmmo.transform.localPosition = cartridge;
                Vector3 support = ArenaModels.WeaponGrip(model, true) * ArenaModels.HeldScale(model);
                Vector3 wrist = Vector3.Lerp(support, cartridge + new Vector3(-.052f, -.032f, -.018f), reach);
                reloadHand.transform.localPosition = wrist;
                loadingWrist = body.InverseTransformPoint(reloadHand.transform.position);
            }
            if (handsRenderer.enabled)
            {
                if (showFirstPersonPunch)
                {
                    float punchExtend = Phase(clubAge, 0f, PunchImpactAt) * (1f - Phase(clubAge, PunchFollowThroughAt, PunchRecoveredAt));
                    Vector3 punchPos = new Vector3(punchSide * .14f, -.12f, .24f + punchExtend * .36f);
                    GunVisual.SetLocalPositionAndRotation(punchPos, Quaternion.Euler(pitch, punchSide * -10f * punchExtend, 0f));
                    handsModel.sharedMesh = ArenaModels.WeaponHands(WeaponSettings.WeaponModel.Fists, false);
                }
                else
                {
                    handsModel.sharedMesh = ArenaModels.WeaponHands(model, !loading && draw > .65f && !holdsFlashlight);
                }
            }
            if (muzzleFlash != null)
            {
                muzzleFlash.enabled = !hideWeapon && !melee && age < .075f && !passivePose;
                if (muzzleFlash.enabled)
                {
                    float size = Mathf.SmoothStep(.375f, .038f, age / .064f) * (Suppressed ? .28f : 1f) * (RuntimeOptions.Steady ? .48f : 1f);
                    Vector3 p = muzzleFlash.transform.localPosition;
                    p.y += (muzzleFlash.transform.localScale.x - size) * .1f;
                    muzzleFlash.transform.localPosition = p;
                    muzzleFlash.transform.localScale = Vector3.one * size;
                }
            }
            if (player.Arms != null)
            {
                float swing = player.ArmSwing;
                Vector3 freeRight = new Vector3(TravelerRig.RestWristX, TravelerRig.WristY, .055f + swing);
                Vector3 freeLeft = new Vector3(-TravelerRig.RestWristX, TravelerRig.WristY, .055f - swing);
                float torsoPitch = 0f;
                Vector2 plant = default;
                Vector3 torsoOffset = player.RestTorsoOffset;
                if (movingTorso)
                {
                    // Raise the wrist at each end of its arc to keep the elbow bent.
                    freeRight.y += freeRight.z * freeRight.z;
                    freeLeft.y += freeLeft.z * freeLeft.z;
                    Vector3 rightPump = new Vector3(.235f - swing * .19f, -.105f + swing * .66f, .17f + swing);
                    Vector3 leftPump = new Vector3(-.235f - swing * .19f, -.105f - swing * .66f, .17f - swing);
                    freeRight = torsoPivot + runTorso.position + runTorso.rotation * (Vector3.Lerp(freeRight, rightPump, running) - torsoPivot);
                    freeLeft = torsoPivot + runTorso.position + runTorso.rotation * (Vector3.Lerp(freeLeft, leftPump, running) - torsoPivot);
                    torsoOffset = runTorso.position;
                }
                if (player.SitBlend > .001f)
                {
                    freeRight = Vector3.Lerp(freeRight, new Vector3(.16f, -.39f, .31f), player.SitBlend);
                    freeLeft = Vector3.Lerp(freeLeft, new Vector3(-.16f, -.39f, .31f), player.SitBlend);
                }
                if (player.IsWakingUp)
                {
                    torsoPitch = player.WakePitch;
                }
                else if (player.LieBlend > .001f)
                {
                    torsoPitch = -90f * player.LieBlend;
                    Vector3 braceRight = new Vector3(.28f, -.44f, -.22f);
                    Vector3 braceLeft = new Vector3(-.28f, -.44f, -.22f);
                    Vector3 flatRight = new Vector3(.28f, -.38f, -.04f);
                    Vector3 flatLeft = new Vector3(-.28f, -.38f, -.04f);
                    Vector3 bedRight = Vector3.Lerp(flatRight, braceRight, player.BedMountBlend);
                    Vector3 bedLeft = Vector3.Lerp(flatLeft, braceLeft, player.BedMountBlend);
                    freeRight = Vector3.Lerp(freeRight, bedRight, player.LieBlend);
                    freeLeft = Vector3.Lerp(freeLeft, bedLeft, player.LieBlend);
                }
                else if (player.IsHiding)
                {
                    var pose = player.CoverPose;
                    (torsoPitch, torsoOffset) = ArenaModels.CoverTorso(pose);
                    switch (pose)
                    {
                        case ArenaModels.CoverPose.Wall:
                            freeRight = new Vector3(.22f, -.36f, -.04f);
                            freeLeft = new Vector3(-.22f, -.36f, -.04f);
                            break;
                        case ArenaModels.CoverPose.Crouch:
                            freeRight = new Vector3(.22f, -.52f, .20f);
                            freeLeft = new Vector3(-.22f, -.52f, .20f);
                            break;
                        case ArenaModels.CoverPose.Kneel:
                            freeRight = new Vector3(.24f, TravelerArms.PalmOnGround, .52f);
                            freeLeft = new Vector3(-.24f, TravelerArms.PalmOnGround, .52f);
                            plant = holdsFlashlight ? Vector2.right : Vector2.one;
                            break;
                        case ArenaModels.CoverPose.Prone:
                            float stride = player.IsProne ? player.CrawlStride : 0f;
                            int lateral = player.IsProne ? player.CrawlSide : 0;
                            freeRight = CrawlWrist(1, stride, lateral);
                            freeLeft = CrawlWrist(-1, stride, lateral);
                            plant = holdsFlashlight ? Vector2.right : Vector2.one;
                            break;
                    }
                }
                else if (player.CrouchPoseBlend > 0f)
                {
                    float cb = player.CrouchPoseBlend;
                    torsoPitch = ArenaModels.CrouchTorsoPitch * cb;
                    torsoOffset = ArenaModels.CrouchTorsoOffset * cb;
                    freeRight = Vector3.Lerp(freeRight, new Vector3(.25f, -.44f, .24f + swing), cb);
                    freeLeft = Vector3.Lerp(freeLeft, new Vector3(-.25f, -.44f, .24f - swing), cb);
                }
                if (tuck > 0f)
                {
                    torsoPitch = TravelerRig.RollTorsoPitch * tuck;
                    torsoOffset = Vector3.down * (.075f * tuck);
                    freeRight = Vector3.Lerp(freeRight, new Vector3(.22f, -.055f, .32f), tuck);
                    freeLeft = Vector3.Lerp(freeLeft, new Vector3(-.14f, .02f, .25f), tuck);
                }
                float fold = 0f;
                if (fists && !player.IsMoving && !attacking && !firstPerson && !passivePose && !holdsFlashlight && !movingTorso
                    && player.IsGrounded && !player.IsRolling && !player.IsTraversing && !player.IsCrouching
                    && !player.IsTripping && !player.IsWakingUp && !Session.IsPlayerGrabbed && !player.HasReach(out _, out _))
                {
                    float t = Time.time;
                    float chill = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .85f, -Session.Thermal));
                    fold = chill;
                    float tremor = .012f * Mathf.Sin(t * 32f) * Mathf.Max(0, Mathf.Sin(t * 3f));
                    freeRight = Vector3.Lerp(freeRight, new Vector3(-.12f, .19f + tremor, .224f), chill);
                    freeLeft = Vector3.Lerp(freeLeft, new Vector3(.12f, .104f + tremor, .218f), chill);
                    float hot = Mathf.InverseLerp(.34f, .84f, Session.Thermal);
                    float fan = Mathf.SmoothStep(0, 1, Mathf.Clamp01(1.6f * Mathf.Sin(t * 1.13f)));
                    freeRight = Vector3.Lerp(freeRight, new Vector3(.157f, .34f, .245f + .072f * Mathf.Sin(t * 12f)), hot * fan);
                }
                float rightGrip = (model == WeaponSettings.WeaponModel.Club || firearmLowReady) ? 1f : fists ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .22f, draw));
                float leftGrip = model == WeaponSettings.WeaponModel.Club ? draw : firearmLowReady ? 1f
                    : fists ? 0f : attacking ? Mathf.InverseLerp(.58f, .96f, draw) : Mathf.InverseLerp(.78f, 1f, draw);
                leftGrip *= 1f - tuck;
                float gripBlend = hideWeapon ? 0f : 1f - carryBlend;
                rightGrip *= gripBlend;
                leftGrip *= gripBlend;
                Vector3 right = body.InverseTransformPoint(gunModel.transform.TransformPoint(ArenaModels.WeaponGrip(model, false)));
                Vector3 left = body.InverseTransformPoint(gunModel.transform.TransformPoint(ArenaModels.WeaponGrip(model, true)));
                // The weapon grips already include the tilt through GunVisual.
                freeRight = PlayerController.TiltPoint(freeRight, hitTilt);
                freeLeft = PlayerController.TiltPoint(freeLeft, hitTilt);
                Vector3 finalRight = Vector3.Lerp(freeRight, right, rightGrip);
                Vector3 finalLeft = holdsFlashlight ? Session.Vision.FlashlightGrip : Vector3.Lerp(freeLeft, left, leftGrip);
                if (feed && !firstPerson) finalLeft = loadingWrist;
                if (punchSwing)
                {
                    float windup = Phase(clubAge, 0f, PunchWindupAt);
                    float jab = Phase(clubAge, PunchWindupAt, PunchImpactAt);
                    float recover = 1f - Phase(clubAge, PunchFollowThroughAt, PunchRecoveredAt);
                    float crouchY = ArenaModels.CrouchTorsoOffset.y * player.CrouchPoseBlend;
                    Vector3 strikeHand = new Vector3(punchSide * (.21f - .14f * jab),
                        .38f + crouchY + .225f * jab + .04f * Mathf.Sin(jab * Mathf.PI), .22f - .05f * windup + .30f * jab);
                    Vector3 guardHand = new Vector3(-punchSide * .18f, .37f + crouchY, .24f);
                    if (punchSide > 0)
                    {
                        finalRight = Vector3.Lerp(finalRight, strikeHand, recover);
                        if (!holdsFlashlight) finalLeft = Vector3.Lerp(finalLeft, guardHand, recover * .85f);
                    }
                    else
                    {
                        if (!holdsFlashlight) finalLeft = Vector3.Lerp(finalLeft, strikeHand, recover);
                        finalRight = Vector3.Lerp(finalRight, guardHand, recover * .85f);
                    }
                }
                Vector2 grasp = default;
                Pose? phone = null;
                float phoneGrip = 0f;
                float yawn = 0f;
                if (Session.IsPlayerGrabbed)
                {
                    float push = Session.StrugglePulse;
                    float sway = Mathf.Sin(Time.time * 26f) * .04f;
                    finalRight = new Vector3(.18f + sway, .22f + push * .04f, .29f + push * .14f);
                    finalLeft = new Vector3(-.18f + sway, .19f + push * .04f, .30f + push * .14f);
                }
                else if (player.TryGetLadderHands(out Vector3 ladderRight, out Vector3 ladderLeft))
                {
                    finalRight = ladderRight;
                    finalLeft = ladderLeft;
                }
                else if (player.TryGetObstacleHands(out Vector3 obstacleRight, out Vector3 obstacleLeft))
                {
                    grasp = player.ObstacleGrasp;
                    finalRight = obstacleRight;
                    finalLeft = obstacleLeft;
                    if (player.IsStrikingWindow && !fists)
                    {
                        // Keep the weapon in the moving hand, including the first-person strike.
                        GunVisual.rotation = body.rotation * Quaternion.Euler(-68f, 0f, 0f);
                        GunVisual.position += body.TransformPoint(finalRight)
                            - gunModel.transform.TransformPoint(ArenaModels.WeaponGrip(model, false));
                        finalLeft = body.InverseTransformPoint(gunModel.transform.TransformPoint(ArenaModels.WeaponGrip(model, true)));
                    }
                }
                else if (player.TryGetCinematicArmPose(out Vector3 cinRight, out Vector3 cinLeft, out yawn))
                {
                    finalRight = cinRight;
                    finalLeft = cinLeft;
                    phoneGrip = player.RemoteGrip;
                }
                else if (player.TryGetPhoneHandPose(finalRight, out Vector3 phoneWrist, out Pose phonePose, out phoneGrip))
                {
                    finalRight = phoneWrist;
                    phone = phonePose;
                }
                else
                {
                    grasp = punchSwing ? Vector2.one : new Vector2(rightGrip, holdsFlashlight ? 1f : leftGrip);
                    if (!loading && !attacking && !passivePose && player.HasReach(out Vector3 reachWorld, out float reachBlend))
                    {
                        Vector3 reachLocal = body.InverseTransformPoint(reachWorld);
                        reachLocal = Vector3.ClampMagnitude(reachLocal - TravelerRig.Shoulder, .66f)
                            + TravelerRig.Shoulder;
                        grasp.x = Mathf.Lerp(grasp.x,player.FollowingHandle ? .6f : 0f,reachBlend);
                        finalRight = Vector3.Lerp(finalRight, reachLocal, reachBlend);
                    }
                }
                float jump = player.JumpTuck;
                if (jump > 0f && !attacking && !firstPerson)
                {
                    if (fists) finalRight = Vector3.Lerp(finalRight, new Vector3(.28f, .22f, .33f), jump);
                    if (melee && !holdsFlashlight) finalLeft = Vector3.Lerp(finalLeft, new Vector3(-.37f, -.02f, -.24f), jump);
                }
                float fall = jump > 0f ? 0f : Mathf.Max(player.FallBlend, player.LandingReach);
                if (fall > 0f && !attacking && !firstPerson)
                {
                    // Keep occupied hands on the weapon or lamp.
                    float brace = player.FallBrace;
                    if (fists)
                        finalRight = Vector3.Lerp(finalRight, new Vector3(.69f - .20f * brace, .55f - .32f * brace, .18f + .27f * brace), fall);
                    if (!holdsFlashlight && melee)
                        finalLeft = Vector3.Lerp(finalLeft, new Vector3(-.72f + .22f * brace, .39f - .22f * brace, .21f + .27f * brace), fall);
                }
                if (player.LandingWeight > 0f && !firstPerson && !Session.IsPlayerGrabbed && phone == null)
                {
                    float weight = player.LandingWeight;
                    if (!holdsFlashlight)
                    {
                        finalLeft = Vector3.Lerp(finalLeft, player.Arms.SupportWrist(-1f, weight), weight);
                        grasp.y *= 1f - weight;
                        plant.y = weight;
                    }
                    else if (fists)
                    {
                        finalRight = Vector3.Lerp(finalRight, player.Arms.SupportWrist(1f, weight), weight);
                        grasp.x *= 1f - weight;
                        plant.x = weight;
                    }
                    if (fists && !holdsFlashlight)
                        finalRight = Vector3.Lerp(finalRight, new Vector3(.46f, -.47f, .025f), weight);
                }
                if (usingItem) player.PoseItemHands(ref finalRight, ref finalLeft, ref grasp, holdsFlashlight);
                player.UpdatePhoneVisual(phone);
                // A tucked shoulder crosses the eye during a vault. Keep the striking and hanging arms.
                player.Arms.Pose(finalRight, finalLeft, 0f, !firstPerson || usingItem || (player.IsUsingObstacle && !player.IsVaultingObstacle),
                    torsoPitch, torsoOffset, hitTilt * runTorso.rotation, phoneGrip, phone?.rotation ?? player.RemoteGripRotation, yawn, grasp, plant, fold);
            }
        }

        private static Vector3 CrawlWrist(int side, float stride, int lateral)
        {
            // Reach opposite the bent knee. The supporting palm stays on the ground.
            float advance = -side * stride;
            float pull = Mathf.Max(0f, advance);
            float sideways = lateral * pull * (lateral == side ? .16f : .065f);
            float lift = Mathf.Sin(pull * Mathf.PI) * .055f;
            return new Vector3(side * .24f + sideways, TravelerArms.PalmOnGround + lift,
                .69f + advance * (lateral == 0 ? .15f : .055f));
        }

        private static float Phase(float age, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));

        private static Pose ClubSwingPose(float age, Pose carry, Vector3 offset, float aimPitch)
        {
            // One continuous arc: peak angular speed at contact instead of easing to a stop there.
            float sweep = Phase(age, ClubRaisedAt, ClubFollowThroughAt);
            float angle = Mathf.Lerp(58f, -58f, sweep) * Mathf.Deg2Rad;
            var pivot = new Vector3(.052f + .242f * Mathf.Sin(angle), .235f - .32f * sweep,
                .045f + .386f * Mathf.Cos(angle));
            var rotation = Quaternion.Euler(aimPitch + Mathf.Lerp(-32f, 30f, sweep),
                Mathf.Lerp(82f, -88f, sweep), Mathf.Lerp(12f, -27f, sweep));
            Pose follow = new Pose(offset + pivot, rotation);
            if (age < ClubRaisedAt)
            {
                float draw = Phase(age, 0f, ClubRaisedAt);
                Pose ready = BlendCarry(carry, follow, draw);
                ready.position += new Vector3(.045f, .018f, -.045f) * (4f * draw * (1f - draw));
                return ready;
            }
            if (age <= ClubFollowThroughAt) return follow;
            float recovery = Phase(age, ClubFollowThroughAt, ClubRecoveredAt);
            Pose returning = BlendCarry(follow, carry, recovery);
            float arc = 4f * recovery * (1f - recovery);
            returning.position += arc * new Vector3(.018f, -.041f, .063f);
            returning.rotation *= Quaternion.Euler(9f * arc, 0, -12f * arc);
            return returning;
        }

        private void KeepWeaponAboveFloor(float floor)
        {
            Bounds bounds = gunModel.sharedMesh.bounds;
            Matrix4x4 localToWorld = gunModel.transform.localToWorldMatrix;
            Vector3 extents = bounds.extents;
            float verticalRadius = Mathf.Abs(localToWorld.m10) * extents.x + Mathf.Abs(localToWorld.m11) * extents.y
                + Mathf.Abs(localToWorld.m12) * extents.z;
            float lowest = localToWorld.MultiplyPoint3x4(bounds.center).y - verticalRadius;
            if (lowest < floor + .025f) GunVisual.position += Vector3.up * (floor + .025f - lowest);
        }

        private static Pose BlendCarry(Pose from, Pose to, float weight) =>
            new Pose(Vector3.Lerp(from.position, to.position, weight), Quaternion.Slerp(from.rotation, to.rotation, weight));

        private static Pose CarryPose(WeaponSettings.WeaponModel model, float swing, bool resting, bool firearmLowReady)
        {
            if (firearmLowReady)
            {
                float forward = model == WeaponSettings.WeaponModel.Pistol ? .43f : .32f;
                return new Pose(new Vector3(.14f, -.065f + swing * .08f, forward),
                    Quaternion.Euler(24f + swing * 6f, -19f, -8f));
            }
            return model switch
            {
                WeaponSettings.WeaponModel.Club when !resting =>
                    new Pose(new Vector3(.26f, -.11f, .33f + swing * .12f), Quaternion.Euler(-28f + swing * 10f, -22f, -13f)),
                WeaponSettings.WeaponModel.Club =>
                    new Pose(new Vector3(.32f, -.16f, -.17f), Quaternion.LookRotation(Vector3.up, Vector3.back)),
                WeaponSettings.WeaponModel.Pistol =>
                    new Pose(new Vector3(.24f, -.26f, -.028f), Quaternion.Euler(82f, 0f, -8f)),
                WeaponSettings.WeaponModel.Smg =>
                    new Pose(new Vector3(.12f, -.25f, -.43f), Quaternion.LookRotation(new Vector3(-.37f, .93f, 0f), Vector3.back)),
                _ => new Pose(new Vector3(-.23f, -.24f, -.44f), Quaternion.LookRotation(new Vector3(.70f, .72f, 0f), Vector3.back))
            };
        }
    }
}

using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Health))]
    public sealed partial class EnemyController : MonoBehaviour
    {
        public Health Health { get; private set; }
        private EncounterSession session;
        private EnemySettings settings;
        public EnemySettings Definition => settings;
        private MaterialPropertyBlock appearance;
        [SerializeField] private bool useCharacterModel;
        private MeshFilter model;
        internal Vector3 HealthMarker => useCharacterModel && model && model.sharedMesh &&
            ArenaModels.TryHealthAnchor(model.sharedMesh, out var marker)
            ? model.transform.TransformPoint(marker) : transform.position + Vector3.up * 1.12f;
        private EnemySettings.EnemyKind modelKind;
        private float walkPhase;
        private float lastStride, settlePhase;
        private int impactSide;
        private Vector3 impactDirection;
        private float impactLevel;
        private Renderer modelRenderer;
        private static Material undeadSurface;
        private int damageStage;
        private bool showsDamage;

        private void UpdateDamage()
        {
            if (!showsDamage) return;
            int hp = Health.Current * 4;
            int stage = hp <= Health.Maximum ? 3 : hp <= Health.Maximum * 2 ? 2 : hp <= Health.Maximum * 3 ? 1 : 0;
            if (stage == damageStage) return;
            damageStage = stage;
            modelRenderer.sharedMaterial = stage == 0 ? undeadSurface :
                session.DamagedSurface(undeadSurface, modelKind == EnemySettings.EnemyKind.Armored, stage);
        }
        private Material equipmentMaterial;
        private Renderer weaponRenderer, badge;
        private bool pipe;
        internal string Warning => rushUntil > Time.time ? "돌진 중"
            : prepareUntil > Time.time ? (session.CanRush(settings) ? "돌진 준비" : "무리 호출")
            : attackPending ? (pipe ? "파이프 공격" : "근접 공격") : null;
        internal string EvasionHint => rushUntil > Time.time || (prepareUntil > Time.time && session.CanRush(settings))
            ? "돌진  ·  옆으로 피하세요" : prepareUntil > Time.time ? "호출  ·  무리가 모입니다"
            : "근접 공격  ·  거리를 벌리세요";
        private bool alive;
        private bool cinematicControl;
        private bool revealedSinceSpawn;
        private float renderUntil;
        private const float SightInterval = .16f;
        private const float HitLookDuration = .65f;
        private const float MinimumInvestigationTime = 11f;
        private const float InvestigationDetourTime = 6f;
        private const float InvestigationRadius = 1.25f;
        private const float LightLostPauseDuration = 1.6f;
        private const float SoundLookDuration = .9f;
        private const float SoundLookCooldown = 1.2f;
        private float sightDot;
        private float nextSight;
        private float nextWanderTurn;
        private float lookTowardHitUntil;
        private float lightPauseUntil;
        private float chaseUntil;
        private bool seesPlayer;
        private bool investigatingLight;
        private Vector3 lastSeenPlayer;
        private Vector3 intercept, rushDirection;
        private float lieLowUntil, obstruction, bypassUntil;
        private Vector3 bypass;
        private float lastObservation, prepareUntil, rushUntil, nextPursuit;
        private Vector3 wanderHeading;
        private Vector3 heardPosition;
        private float heardUntil;
        private float lookTowardSoundUntil;
        private float canLookTowardSoundAt;
        private ArenaDistrict.Shelter shelter;
        private bool inShelter;
        private bool alignedWithDoor;
        private Vector3 detour;
        private bool hasDetour;
        private float lastVehicleTouch;
        private const float KnockbackSpeed = 6.5f;
        private const float MaxKnockbackQueued = 1.2f;
        private float attackStarted;
        private float hitStarted;
        private float nextStairClimb;
        private bool attackPending;
        private Vector3 knockbackRemaining;
        public bool IsChasing { get; private set; }
        internal bool HasPlayerInSight => alive && seesPlayer;
        public bool IsInvestigating => alive && Time.time < heardUntil;
        public bool IsPausedByLostLight => alive && Time.time < lightPauseUntil;
        public bool HasWeapon { get; private set; }
        internal int ContactDamage => settings != null ? settings.contactDamage : 10;
        internal bool IsGrabbingPlayer => session != null && session.GrabbingEnemy == this;
        private float stunnedUntil;
        public bool CanBreakProps => HasWeapon || settings.kind == EnemySettings.EnemyKind.Brute
            || settings.kind == EnemySettings.EnemyKind.Armored || settings.kind == EnemySettings.EnemyKind.Charger;
        public bool VisibleToPlayer { get; private set; }
        internal int ActiveIndex = -1;
        internal float BodyRadius => settings.BodyRadius;
        private float TouchRange => BodyRadius + ArenaCover.BodyRadius + .1f;
        internal float FrameTravelLimit => (settings.speed * Mathf.Max(1f, settings.sprintMultiplier)
            + (knockbackRemaining.sqrMagnitude > .0001f ? KnockbackSpeed : 0f)) * Time.deltaTime;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Health.Died += OnDeath;
            Health.Damaged += ShowHitReaction;
            model = GetComponent<MeshFilter>();
            modelRenderer = GetComponent<Renderer>();
            equipmentMaterial = modelRenderer.sharedMaterial;
            if (VisualTrial.Surfaces && useCharacterModel)
            {
                if (undeadSurface == null) undeadSurface = Resources.Load<Material>("UndeadSurface");
                if (undeadSurface != null) modelRenderer.sharedMaterial = undeadSurface;
            }
            modelRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private void OnDestroy()
        {
            if (Health == null) return;
            Health.Died -= OnDeath;
            Health.Damaged -= ShowHitReaction;
        }

        private void ShowHitReaction()
        {
            UpdateDamage();
            hitStarted = Time.time;
            prepareUntil = rushUntil = 0f;
        }

        public void Spawn(EncounterSession owner, EnemySettings data, Vector3 position)
        {
            Spawn(owner, data, position, cinematic: false);
        }

        internal void Spawn(EncounterSession owner, EnemySettings data, Vector3 position, bool cinematic)
        {
            session = owner;
            settings = data;
            transform.position = position;
            Health.ResetHealth(data.health, 0);
            lastVehicleTouch = float.NegativeInfinity;
            impactSide=-1;
            impactLevel = settlePhase = 0;
            lastStride=float.NegativeInfinity;
            impactDirection=Vector3.zero;
            alive = true;
            NearPose = false;
            cinematicControl = cinematic;
            revealedSinceSpawn = false;
            renderUntil = 0f;
            IsChasing = false;
            seesPlayer = false;
            investigatingLight = false;
            chaseUntil = 0;
            lastObservation = prepareUntil = rushUntil = nextPursuit = 0f;
            intercept = rushDirection = Vector3.zero;
            lieLowUntil = obstruction = bypassUntil = 0;
            ResetPursuit();
            inShelter = false;
            alignedWithDoor = false;
            hasDetour = false;
            heardUntil = 0;
            lightPauseUntil = 0;
            lookTowardSoundUntil = 0;
            canLookTowardSoundAt = 0;
            attackStarted = float.NegativeInfinity;
            hitStarted = float.NegativeInfinity;
            nextStairClimb = 0f;
            stunnedUntil = 0f;
            attackPending = false;
            knockbackRemaining = Vector3.zero;
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            walkPhase = transform.eulerAngles.y / 360f;
            fray=VisualTrial.Horde ? Mathf.FloorToInt(Mathf.Repeat(walkPhase*13.9f,1f)*3)-1 : 0;
            wanderHeading = transform.forward;
            nextWanderTurn = Time.time + Random.Range(1.2f, 2.6f);
            lookTowardHitUntil = 0;
            nextSight = Time.time + Random.Range(0f, SightInterval);
            sightDot = Mathf.Cos(data.fieldOfView * .5f * Mathf.Deg2Rad);
            if (damageStage != 0) modelRenderer.sharedMaterial = undeadSurface;
            damageStage = 0;
            PrepareAppearance(owner, data);
            showsDamage = useCharacterModel && VisualTrial.Surfaces && undeadSurface &&
                (modelKind == EnemySettings.EnemyKind.Armored || data.health >= 40);
            HasWeapon = data.kind == EnemySettings.EnemyKind.Brawler || (owner.IsBoss(data) && data.kind == EnemySettings.EnemyKind.Armored)
                || (data.kind == EnemySettings.EnemyKind.Walker && (owner.SpawnedCount % 4 == 0));
            UpdateWeaponVisual();
            lastRendered = null;
            SetPlayerVisibility(cinematic || owner.Vision == null || owner.Vision.CanSee(position));
            gameObject.SetActive(true);
            if (!cinematic) owner.RegisterActiveEnemy(this);
        }

        // Safe on a pooled, inactive object. Spawn applies the actual kind and random tint again.
        internal void PrepareAppearance(EncounterSession owner, EnemySettings data)
        {
            if (appearance == null) appearance = new MaterialPropertyBlock();
            if (useCharacterModel)
            {
                modelKind = data == owner.FastSettings ? EnemySettings.EnemyKind.Runner : data.kind;
                model.sharedMesh = ArenaModels.ZombiePose(modelKind, 0, ref walkPhase);
                float tint = VisualTrial.Detailed(modelKind) ? .12f + .16f * walkPhase : .2f;
                if (VisualTrial.Horde) tint = .065f + .30f * Mathf.Repeat(walkPhase*17.23f,1f);
                appearance.SetColor("_BaseColor", Color.Lerp(Color.white, data.color, owner.IsBoss(data) ? .79f : tint));
            }
            else appearance.SetColor("_BaseColor", data.color);
            modelRenderer.SetPropertyBlock(appearance);
        }

        private bool? lastRendered;

        internal void SetPlayerVisibility(bool visible)
        {
            if (visible && damageStage != 0) UpdateDamage();
            VisibleToPlayer = visible;
            if (!visible && (VisualTrial.SunShadows || VisualTrial.LampShadows)) CastShadow(false);
            if (visible)
            {
                renderUntil = Time.time + .20f;
                if (!cinematicControl && !revealedSinceSpawn)
                {
                    revealedSinceSpawn = true;
                    session.TraceEnemyArrival("visibility reveal", this);
                }
            }
            bool render = visible || Time.time < renderUntil;
            if (lastRendered == render) return;
            lastRendered = render;
            modelRenderer.forceRenderingOff = !render;
            if (badge != null) badge.forceRenderingOff = !render;
            if (weaponRenderer != null) weaponRenderer.forceRenderingOff = !render || !HasWeapon;
        }

        internal void SetCinematicPose(Mesh mesh)
        {
            if (cinematicControl && useCharacterModel && model.sharedMesh != mesh) model.sharedMesh = mesh;
        }

        internal void ContinueVignetteChase(Vector3 playerPosition, float phase)
        {
            if (!cinematicControl) return;
            cinematicControl = false;
            revealedSinceSpawn = true;
            renderUntil = Time.time + .25f;
            walkPhase = phase;
            IsChasing = true;
            lastSeenPlayer = playerPosition;
            chaseUntil = Time.time + settings.chaseMemory;
            wanderHeading = transform.forward;
            nextSight = Time.time;
            session.RegisterActiveEnemy(this);
        }

        private void UpdateWeaponVisual()
        {
            pipe = HasWeapon && (session.IsRaider(settings) || session.IsBoss(settings));
            bool armoredBoss = session.IsBoss(settings) && useCharacterModel;
            if (armoredBoss)
            {
                if (badge == null)
                {
                    var mount = new GameObject("Shoulder armor", typeof(MeshFilter), typeof(MeshRenderer));
                    mount.transform.SetParent(transform, false);
                    badge = mount.GetComponent<MeshRenderer>();
                    badge.sharedMaterial = equipmentMaterial;
                    badge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                badge.GetComponent<MeshFilter>().sharedMesh = ArenaModels.BossArmor(session.BossTier);
                badge.transform.localPosition = ArenaModels.Collar(model.sharedMesh);
            }
            if (badge != null) badge.enabled = armoredBoss;
            if (weaponRenderer == null && HasWeapon && useCharacterModel)
            {
                var club = new GameObject("Zombie weapon", typeof(MeshFilter), typeof(MeshRenderer));
                club.transform.SetParent(transform, false);
                club.transform.localRotation = Quaternion.Euler(34f, 10f, -12f);
                club.transform.localScale = Vector3.one * .74f;
                club.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Weapon(WeaponSettings.WeaponModel.Club);
                weaponRenderer = club.GetComponent<MeshRenderer>();
                weaponRenderer.sharedMaterial = equipmentMaterial;
                weaponRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (weaponRenderer != null)
            {
                weaponRenderer.enabled = HasWeapon;
                if (HasWeapon) weaponRenderer.GetComponent<MeshFilter>().sharedMesh =
                    pipe ? ArenaModels.PipeWeapon
                        : ArenaModels.Weapon(WeaponSettings.WeaponModel.Club);
            }
            if (HasWeapon && useCharacterModel) AlignClub(model.sharedMesh);
        }

        private void AlignClub(Mesh pose, float swing = -1)
        {
            Transform club = weaponRenderer.transform;
            float rest = pipe ? -18f : 34f;
            float wind = Mathf.SmoothStep(0, 1, swing / .29f);
            float recover = Mathf.SmoothStep(0, 1, (swing - .71f) / .29f);
            float weight = wind * (1 - recover);
            float arc = Mathf.SmoothStep(0, 1, (swing - .30f) / .40f);
            // Rotate about the grip, not the mesh origin. The head crosses forward at the hit.
            float pitch = Mathf.Lerp(rest, Mathf.Lerp(-38f, 32f, arc), weight);
            float yaw = Mathf.Lerp(10f, Mathf.Lerp(106f, -106f, arc), weight);
            club.localRotation = Quaternion.Euler(pitch, yaw, -12f - 24f * weight * arc);
            club.localPosition = ArenaModels.ZombieGrip(pose)
                - club.localRotation * (ArenaModels.WeaponGrip(WeaponSettings.WeaponModel.Club, false) * club.localScale.x);
        }

        internal bool CanChangeShelter => alive && inShelter && !cinematicControl && !revealedSinceSpawn
            && !VisibleToPlayer && !IsChasing && !IsInvestigating && !IsGrabbingPlayer && !attackPending
            && Health.Current == Health.Maximum && Time.time >= lookTowardHitUntil && Time.time >= lookTowardSoundUntil;

        internal void HideIn(ArenaDistrict.Shelter source)
        {
            shelter = source;
            alignedWithDoor = false;
            inShelter = true;
        }

        internal void Hear(Vector3 source, float range, bool engine = false, bool decoy = false)
        {
            if (!alive || (IsChasing && (seesPlayer || (!engine && !decoy))) || settings.hearing == EnemySettings.HearingBehavior.Deaf) return;
            float distance = (source - transform.position).sqrMagnitude;
            if (distance > range * range) return;
            if (distance > range * range * .56f && ArenaCover.Blocks(transform.position, source)) return;
            if (settings.hearing == EnemySettings.HearingBehavior.LookOnly)
            {
                if (Time.time < canLookTowardSoundAt || Time.time < lookTowardHitUntil) return;
                heardPosition = source;
                if (session.Expedition && settings.kind == EnemySettings.EnemyKind.Ambusher && !VisibleToPlayer)
                    lieLowUntil = Time.time + SoundLookDuration + 1.15f;
                lookTowardSoundUntil = Time.time + SoundLookDuration;
                canLookTowardSoundAt = lookTowardSoundUntil + SoundLookCooldown;
                return;
            }
            investigatingLight = false;
            lightPauseUntil = 0f;
            if (decoy)
            {
                CancelRam();
                IsChasing = false;
                distractedUntil = Time.time + 1.5f;
            }
            if (engine)
            {
                IsChasing = false;
                source = FollowEngine(source);
            }
            else lastEngineAt = float.NegativeInfinity;
            if (session.Expedition && !engine && !decoy && distance > 16)
            {
                // Spread the approach lanes without sending a listener through a wall.
                Vector3 side = Vector3.Cross(Vector3.up, source - transform.position).normalized;
                int lane = Mathf.Abs(ActiveIndex % 5) - 2;
                Vector3 flank = source + side * (lane * .68f);
                if (ArenaCover.CanTraverse(source, flank) && !ArenaCover.HasDrop(flank, session.Ground))
                    source = flank;
            }
            else lieLowUntil = 0;
            BeginInvestigation(source, distance);
            searchEntry = engine ? null : session.SearchEntrance(transform.position, source);
            sweeping = false;
        }

        private void BeginInvestigation(Vector3 source, float distanceSquared)
        {
            if (!IsInvestigating || FlatDistanceSquared(source, heardPosition) > 16f) hasDetour = false;
            heardPosition = source;
            float travelTime = Mathf.Sqrt(distanceSquared) / Mathf.Max(.1f, settings.speed);
            heardUntil = Time.time + Mathf.Max(MinimumInvestigationTime, travelTime + InvestigationDetourTime);
        }

        private void Update()
        {
            if (!alive || cinematicControl || session == null || !session.IsRunning) return;
            if (IsGrabbingPlayer)
            {
                SetGrabPose(session.GrabBitePhase);
                return;
            }
            Vector3 position = transform.position;
            if (knockbackRemaining.sqrMagnitude > .00001f)
            {
                Vector3 pushStep = Vector3.ClampMagnitude(knockbackRemaining, KnockbackSpeed * Time.deltaTime);
                knockbackRemaining -= pushStep;
                Vector3 pushed = ArenaCover.Move(position, pushStep, session.GroundBounds, session, this);
                session.FollowStreet(position, ref pushed);
                position = pushed;
                transform.position = position;
            }
            if (Time.time < stunnedUntil)
            {
                SetPose(0f);
                return;
            }
            Vector3 playerPosition = session.Player.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(playerPosition - position, Vector3.up);
            UpdateAwareness(position, playerPosition);
            if (ContinueRam()) return;
            float attackAge = Time.time - attackStarted;
            float windup = settings.attackWindup;
            float recovery = settings.attackRecovery;
            if (attackPending || attackAge < windup + recovery)
            {
                // The strike pose stays aligned with the hit when wind-up and recovery differ.
                float progress = attackAge < windup ? .5f * Mathf.InverseLerp(0f, windup, attackAge)
                    : .5f + .5f * Mathf.InverseLerp(windup, windup + recovery, attackAge);
                SetPose(0f, progress);
                if (attackPending && attackAge >= windup)
                {
                    attackPending = false;
                    if (InAttackRange(position, playerPosition, delta)
                        && (delta.sqrMagnitude < .0001f || Vector3.Dot(transform.forward, delta.normalized) >= .25f))
                    {
                        float wristY = ArenaModels.StrikeWristY(useCharacterModel ? modelKind : settings.kind);
                        if (session.DamagePlayerAtHeight(settings.contactDamage, transform.TransformPoint(0f, wristY, 0f).y))
                            session.Incoming(position);
                    }
                }
                return;
            }
            // Blind zombies can strike when they physically contact the player.
            bool sensesTarget = settings.blind ? delta.sqrMagnitude <= TouchRange * TouchRange : seesPlayer;
            if (sensesTarget && InAttackRange(position, playerPosition, delta)
                && (settings.blind || CanSee(playerPosition)))
            {
                prepareUntil = rushUntil = 0f;
                bool canGrab = !HasWeapon
                    && settings.kind != EnemySettings.EnemyKind.Brute
                    && settings.kind != EnemySettings.EnemyKind.Armored
                    && settings.kind != EnemySettings.EnemyKind.Charger
                    && delta.sqrMagnitude <= 1.25f * 1.25f;
                if (canGrab && session.TryStartGrab(this))
                {
                    SetGrabPose(0f);
                    return;
                }
                attackStarted = Time.time;
                attackPending = true;
                session.Audio?.PlayZombieAttack(this);
                if (delta.sqrMagnitude > .0001f) transform.forward = delta;
                SetPose(0f, 0f);
                return;
            }

            if (Pursue(position, delta)) return;
            bool turningTowardImpact = Time.time < lookTowardHitUntil;
            if (!IsChasing && !turningTowardImpact && Time.time < lookTowardSoundUntil)
            {
                Vector3 towardSound = Vector3.ProjectOnPlane(heardPosition - position, Vector3.up);
                if (towardSound.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(towardSound), 540f * Time.deltaTime);
                SetPose(0f);
                return;
            }
            bool alerted = IsChasing || (IsInvestigating && !turningTowardImpact);
            if (seesPlayer || turningTowardImpact) lieLowUntil = bypassUntil = 0;
            if (!IsChasing && Time.time < lieLowUntil) { SetPose(0f); return; }
            float targetHeight = IsChasing ? lastSeenPlayer.y : heardPosition.y;
            if (alerted && Time.time >= nextStairClimb && Mathf.Abs(targetHeight - position.y) > 2.5f)
            {
                if (session.TryFindStairClimb(position, targetHeight, out Vector3 landing))
                {
                    transform.position = landing;
                    nextStairClimb = Time.time + 2.5f;
                    hasDetour = false;
                    return;
                }
            }
            if (alerted && attackAge >= windup + recovery)
            {
                var door = Time.time < distractedUntil ? null : session.FindBlockingDoor(position, transform.forward);
                if (door != null)
                {
                    if (BeginRam(door)) return;
                    attackStarted = Time.time;
                    session.DamageDoor(door, settings.contactDamage);
                    SetPose(0f, .25f);
                    return;
                }
                var generator = session.FindAlertingGenerator(position);
                if (generator != null)
                {
                    attackStarted = Time.time;
                    session.DamageGenerator(generator, settings.contactDamage);
                    SetPose(0f, .25f);
                    return;
                }
                if (CanBreakProps || searchEntry?.Barricade?.CoversDoor == true)
                {
                    var prop = session.FindBlockingProp(position, transform.forward);
                    if (prop != null && (CanBreakProps || prop == searchEntry?.Barricade &&
                        session.HasBreachPartner(this, prop)))
                    {
                        attackStarted = Time.time;
                        int propDamage = CanBreakProps ? settings.contactDamage + (HasWeapon ? 8 : 14)
                            : Mathf.Max(1, settings.contactDamage / 2);
                        session.DamageProp(prop, propDamage, HasWeapon, !CanBreakProps);
                        SetPose(0f, .25f);
                        return;
                    }
                }
            }
            if (!alerted && !turningTowardImpact && Time.time < lightPauseUntil)
            {
                SetPose(0f);
                return;
            }
            if (!alerted && Time.time >= nextWanderTurn) ChooseWanderHeading();
            Vector3 heading = alerted ? AlertedHeading(position) : wanderHeading;
            if (alerted && !seesPlayer && Time.time < bypassUntil) heading = bypass;
            if (!alerted && !turningTowardImpact && inShelter
                && (position - shelter.Center).sqrMagnitude > (shelter.Indoors ? 3.3f : 1.8f))
                heading = Vector3.ProjectOnPlane(shelter.Center - position, Vector3.up);
            if (heading.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 540f * Time.deltaTime);
                float distance = settings.speed * Time.deltaTime * (alerted ? 1f : .45f);
                float targetDistance = FlatDistanceSquared(position, lastSeenPlayer);
                if (IsChasing && settings.kind != EnemySettings.EnemyKind.Charger
                    && targetDistance <= settings.sprintDistance * settings.sprintDistance
                    && targetDistance >= settings.sprintMinDistance * settings.sprintMinDistance)
                    distance *= settings.sprintMultiplier;
                if (alerted) distance = Mathf.Min(distance, heading.magnitude);
                Vector3 forward = transform.forward;
                Vector3 direction = Vector3.ClampMagnitude(forward + session.ComputeSeparation(this, position), 1);
                Vector3 moved = ArenaCover.Move(position, direction * distance, session.GroundBounds, session, this);
                session.FollowStreet(position, ref moved);
                transform.position = moved;
                float movedSqr = (moved - position).sqrMagnitude;
                if (session.Expedition && alerted && !seesPlayer && Time.time >= bypassUntil
                    && movedSqr < distance * distance * .08f)
                {
                    obstruction += Time.deltaTime;
                    if (obstruction > .32f)
                    {
                        obstruction = 0;
                        bypass = Vector3.Cross(Vector3.up, forward) * ((ActiveIndex & 2) == 0 ? 1 : -1);
                        if (session.RouteActor(position, IsChasing ? lastSeenPlayer : heardPosition, out var turn))
                            bypass = (turn - position).normalized;
                        if (!ArenaCover.CanTraverse(position, position + bypass)) bypass = -bypass;
                        if (ArenaCover.CanTraverse(position, position + bypass) && !ArenaCover.HasDrop(position + bypass, session.Ground))
                            bypassUntil = Time.time + .46f;
                    }
                }
                else obstruction = 0;
                if (!alerted && Time.time >= lookTowardHitUntil && Vector3.Dot(forward, wanderHeading) > .98f
                    && movedSqr < distance * distance * .12f)
                    ChooseWanderHeading();
                SetPose(Mathf.Sqrt(movedSqr));
            }
            else SetPose(0f);
        }

        private bool Pursue(Vector3 position, Vector3 delta)
        {
            bool charger = settings.kind == EnemySettings.EnemyKind.Charger || session.CanRush(settings);
            if (!charger && settings.kind != EnemySettings.EnemyKind.Tracker) return false;
            float now = Time.time;
            if (rushUntil > 0f)
            {
                float step = settings.speed * settings.sprintMultiplier * Time.deltaTime;
                Vector3 moved = ArenaCover.Move(position, rushDirection * step, session.GroundBounds, session, this);
                session.FollowStreet(position, ref moved);
                transform.position = moved;
                SetPose(Vector3.Distance(position, moved));
                if (now >= rushUntil || Vector3.Dot(moved - position, rushDirection) < step * .6f)
                {
                    rushUntil = 0f;
                    stunnedUntil = now + .85f;
                    hitStarted = now;
                }
                return true;
            }
            if (prepareUntil > 0f)
            {
                if (now < prepareUntil)
                {
                    SetPose(0f, .37f * (1f - (prepareUntil - now) / settings.pursuitWindup));
                    return true;
                }
                prepareUntil = 0f;
                if (charger)
                {
                    rushUntil = now + 1.45f;
                    if (session.IsCommander(settings) && Health.Current <= Health.Maximum / 2)
                    {
                        session.EmitNoise(position, settings.callRadius);
                        session.ShowInteractionTooltip("지휘관의 포효 · 무리가 접근합니다");
                    }
                }
                else if (seesPlayer && CanSee(session.Player.transform.position))
                {
                    session.EmitNoise(position, settings.callRadius);
                    session.Audio?.PlayZombieAttack(this);
                    session.ShowInteractionTooltip(session.IsBoss(settings) ? "호출자의 포효 · 주변 좀비가 모입니다" : "추적형이 주변 좀비를 부릅니다.");
                }
                return true;
            }
            if (!seesPlayer || now < nextPursuit || now < lookTowardHitUntil || delta.sqrMagnitude < 9f) return false;
            if (charger && (delta.sqrMagnitude > settings.sprintDistance * settings.sprintDistance
                || delta.sqrMagnitude < settings.sprintMinDistance * settings.sprintMinDistance)) return false;
            rushDirection = Vector3.ProjectOnPlane(lastSeenPlayer - position, Vector3.up).normalized;
            if (rushDirection == Vector3.zero || ArenaCover.Blocks(position, lastSeenPlayer)) return false;
            transform.forward = rushDirection;
            prepareUntil = now + settings.pursuitWindup;
            nextPursuit = now + settings.pursuitCooldown;
            if (charger) session.Audio?.PlayZombieAttack(this);
            return true;
        }

        private void UpdateAwareness(Vector3 position, Vector3 playerPosition)
        {
            if (Time.time >= nextSight)
            {
                nextSight = Time.time + SightInterval;
                bool tracked = seesPlayer;
                seesPlayer = CanSee(playerPosition);
                intercept = Vector3.zero;
                if (seesPlayer)
                {
                    searchEntry = null;
                    sweeping = false;
                    if (tracked && settings.kind == EnemySettings.EnemyKind.Runner
                        && FlatDistanceSquared(position, playerPosition) > 6.25f)
                    {
                        float dt = Mathf.Max(.01f, Time.time - lastObservation);
                        var velocity = Vector3.ProjectOnPlane(playerPosition - lastSeenPlayer, Vector3.up) / dt;
                        var lead = Vector3.ClampMagnitude(velocity * settings.interceptSeconds, 2.8f);
                        if (lead.sqrMagnitude > .04f && !ArenaCover.Blocks(position, playerPosition + lead))
                            intercept = lead;
                    }
                    lastObservation = Time.time;
                    if (!IsChasing) hasDetour = false;
                    IsChasing = true;
                    investigatingLight = false;
                    lightPauseUntil = 0f;
                    lastSeenPlayer = playerPosition;
                    chaseUntil = Time.time + settings.chaseMemory;
                    heardUntil = 0;
                    lookTowardSoundUntil = 0;
                }
                else if (tracked && IsChasing)
                {
                    var entry = session.SearchEntrance(position, lastSeenPlayer);
                    if (entry != null)
                    {
                        IsChasing = false;
                        searchEntry = entry;
                        BeginInvestigation(lastSeenPlayer, FlatDistanceSquared(position, lastSeenPlayer));
                    }
                }
                else if (!IsChasing && !settings.blind && session.Vision.BeamAlerts(position, transform.forward))
                {
                    searchEntry = null;
                    sweeping = false;
                    investigatingLight = true;
                    lightPauseUntil = 0f;
                    BeginInvestigation(playerPosition, FlatDistanceSquared(position, playerPosition));
                }
            }
            if (IsInvestigating && investigatingLight && !IsChasing && !session.Vision.FlashlightOn)
            {
                heardUntil = 0f;
                investigatingLight = false;
                hasDetour = false;
                lightPauseUntil = Time.time + LightLostPauseDuration;
                nextWanderTurn = lightPauseUntil;
            }
            if (IsChasing && !seesPlayer && (Time.time >= chaseUntil || FlatDistanceSquared(position, lastSeenPlayer) <= .36f))
            {
                IsChasing = false;
                hasDetour = false;
                nextWanderTurn = lookTowardHitUntil;
            }
            if (!IsInvestigating)
            {
                searchEntry = null;
                sweeping = false;
            }
            if (searchEntry != null && SearchRoom(position)) return;
            float arrivalRadius = settings.blind ? Mathf.Min(TouchRange, settings.contactRadius) : InvestigationRadius;
            if (IsInvestigating && FlatDistanceSquared(position, heardPosition) <= arrivalRadius * arrivalRadius)
            {
                heardUntil = 0f;
                investigatingLight = false;
                hasDetour = false;
                searchEntry = null;
                sweeping = false;
                wanderHeading = transform.forward;
                nextWanderTurn = Time.time;
            }
        }

        private void SetGrabPose(float bitePhase)
        {
            if (!useCharacterModel) return;
            Mesh pose = ArenaModels.ZombieGrabPose(modelKind, bitePhase);
            if (model.sharedMesh != pose) model.sharedMesh = pose;
            if (badge != null && badge.enabled) badge.transform.localPosition = ArenaModels.Collar(pose);
        }

        internal void ApplyGrabBreak(Vector3 pushDirection, float knockback, float stunDuration)
        {
            CancelRam();
            stunnedUntil = Time.time + stunDuration;
            attackPending = false;
            attackStarted = float.NegativeInfinity;
            hitStarted = Time.time;
            Vector3 push = Vector3.ProjectOnPlane(pushDirection, Vector3.up);
            if (push.sqrMagnitude > .0001f)
                knockbackRemaining = Vector3.ClampMagnitude(knockbackRemaining + push.normalized * knockback, MaxKnockbackQueued * 2f);
        }

        private void SetPose(float distance, float attackProgress = -1f)
        {
            if (!useCharacterModel) return;
            float hitAge = Time.time - hitStarted;
            bool stopping=false;
            if (VisualTrial.Horde && modelKind == EnemySettings.EnemyKind.Runner)
            {
                if (distance > .06f * Time.deltaTime) { lastStride=Time.time; settlePhase=walkPhase; }
                else if (attackProgress < 0f && hitAge >= ArenaModels.HitDuration && Time.time-lastStride<.19f)
                {
                    float progress = (Time.time-lastStride)/.19f;
                    float planted = Mathf.Ceil(settlePhase * 2f + .1f) * .5f;
                    float phase = Mathf.Repeat(Mathf.SmoothStep(settlePhase, planted, progress), 1f);
                    var step=ArenaModels.ZombiePose(modelKind,.002f,ref phase,false,NearPose);
                    if (model.sharedMesh != step)
                    {
                        model.sharedMesh = step;
                        if (HasWeapon) AlignClub(step);
                    }
                    stopping=true;
                }
                else lastStride=float.NegativeInfinity;
            }
            if(stopping) return;
            Mesh pose = hitAge < ArenaModels.HitDuration ? ArenaModels.ZombieHitPose(modelKind, hitAge, impactSide)
                : attackProgress >= 0f ? ArenaModels.ZombieAttackPose(modelKind, attackProgress, NearPose, HasWeapon)
                : ArenaModels.ZombiePose(modelKind, distance, ref walkPhase, IsChasing || rushUntil > 0f, NearPose);
            if (HasWeapon && (model.sharedMesh != pose || attackProgress >= 0f)) AlignClub(pose, hitAge < ArenaModels.HitDuration ? -1 : attackProgress);
            if (model.sharedMesh == pose) return;
            model.sharedMesh = pose;
            if (badge != null && badge.enabled) badge.transform.localPosition = ArenaModels.Collar(pose);
        }

        private static float FlatDistanceSquared(Vector3 from, Vector3 to) =>
            Vector3.ProjectOnPlane(to - from, Vector3.up).sqrMagnitude;

        private bool InAttackRange(Vector3 position, Vector3 playerPosition, Vector3 delta) =>
            delta.sqrMagnitude <= settings.contactRadius * settings.contactRadius
            && Mathf.Abs(playerPosition.y - position.y) < .95f && !ArenaCover.Blocks(position, playerPosition);

        private Vector3 AlertedHeading(Vector3 position)
        {
            Vector3 goal = IsChasing ? lastSeenPlayer + intercept : heardPosition;
            if (seesPlayer && Time.time < flankUntil && FlatDistanceSquared(position, lastSeenPlayer) > 6.25f)
                goal += flankOffset;
            if (searchEntry != null && !sweeping) goal = EntryGoal(position);
            if (searchEntry != null && !sweeping && !inShelter &&
                Mathf.Abs(position.x - searchEntry.Target.x) <= .55f &&
                Mathf.Abs(position.z - searchEntry.Target.z) <= 2.5f)
                return Vector3.ProjectOnPlane(goal - position, Vector3.up);
            if (inShelter)
            {
                if ((position - shelter.Exit).sqrMagnitude <= .85f)
                    inShelter = false;
                else if (!IsChasing || ArenaCover.Blocks(position, goal))
                {
                    if (shelter.Indoors && (position - shelter.DoorApproach).sqrMagnitude < .45f) alignedWithDoor = true;
                    goal = shelter.Indoors && !alignedWithDoor ? shelter.DoorApproach : shelter.Exit;
                }
            }

            Vector3 heading = Vector3.ProjectOnPlane(goal - position, Vector3.up);
            if (heading.sqrMagnitude <= .04f) return Vector3.zero;
            if (!ArenaCover.FindObstacle(position, heading.normalized, Mathf.Min(heading.magnitude, 14f), out var hit))
            {
                hasDetour = false;
                return heading;
            }

            if (!hasDetour || (position - detour).sqrMagnitude < .4f)
            {
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized;
                if (side == Vector3.zero) return heading;
                Bounds wall = hit.collider.bounds;
                float halfWidth = Mathf.Abs(side.x) * wall.extents.x + Mathf.Abs(side.z) * wall.extents.z;
                Vector3 edge = hit.point + hit.normal * .85f;
                edge += side * Vector3.Dot(wall.center - edge, side);
                Vector3 a = edge + side * (halfWidth + .8f);
                Vector3 b = edge - side * (halfWidth + .8f);
                detour = (position - a).sqrMagnitude + (goal - a).sqrMagnitude
                    <= (position - b).sqrMagnitude + (goal - b).sqrMagnitude ? a : b;
                detour.y = position.y;
                hasDetour = true;
            }
            return detour - position;
        }

        internal bool VehicleContact(Vector3 source, Vector3 direction, float closingSpeed)
        {
            // Keep refreshing the contact time while pinned, even at crawling speed.
            bool newImpact = Time.time - lastVehicleTouch > .4f;
            lastVehicleTouch = Time.time;
            if (!alive || !newImpact || closingSpeed < 2f) return false;
            int damage = Mathf.RoundToInt(.5f * closingSpeed * closingSpeed);
            TakeHit(damage, source, melee: true);
            if (alive)
            {
                float force = Mathf.Clamp(settings.knockbackMultiplier, .35f, 1f);
                if (settings.kind == EnemySettings.EnemyKind.Brute) force *= .55f;
                ApplyGrabBreak(direction, closingSpeed * .22f * force, .2f + .045f * closingSpeed);
            }
            return true;
        }

        internal void TakeHit(int damage, Vector3 source, float knockback = 0f, Vector3 pushDirection = default,
            bool melee = false)
        {
            if (alive && VisualTrial.Horde)
            {
                impactDirection = Vector3.ProjectOnPlane(transform.position-source,Vector3.up).normalized;
                float side=Vector3.Dot(transform.right,impactDirection);
                impactSide = Mathf.Abs(side) > .42f ? (side<0 ? 1 : 0) : impactLevel>.18f ? 2 : impactLevel<-.25f ? 3 : -1;
                impactLevel=0;
            }
            if (!alive || !Health.TakeDamage(damage)) return;
            session.Audio?.PlayImpact(transform.position, melee);
            if (Health.IsDead) return;
            if (knockback > 0f)
            {
                Vector3 push = pushDirection.sqrMagnitude > .0001f
                    ? Vector3.ProjectOnPlane(pushDirection, Vector3.up)
                    : Vector3.ProjectOnPlane(transform.position - source, Vector3.up);
                if (push.sqrMagnitude > .0001f)
                {
                    float resistance = settings.knockbackMultiplier;
                    if (settings.kind == EnemySettings.EnemyKind.Brute) resistance *= .5f;
                    knockbackRemaining = Vector3.ClampMagnitude(
                        knockbackRemaining + push.normalized * (knockback * resistance), MaxKnockbackQueued);
                }
            }
            if (settings.blind) return;
            Vector3 towardSource = Vector3.ProjectOnPlane(source - transform.position, Vector3.up);
            if (towardSource.sqrMagnitude < .0001f) return;
            wanderHeading = towardSource.normalized;
            transform.forward = wanderHeading;
            lightPauseUntil = 0f;
            lookTowardHitUntil = Time.time + HitLookDuration;
            nextWanderTurn = lookTowardHitUntil;
            nextSight = 0;
        }

        public bool CanSee(Vector3 point)
        {
            if (!alive || settings.blind) return false;
            Vector3 position = transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(point - position, Vector3.up);
            float sightRange = settings.sightDistance;
            if (session != null && session.Player != null && FlatDistanceSquared(point, session.Player.transform.position) < .25f)
                sightRange *= session.Player.VisibilityScale;
            if (session != null && session.Expedition && session.Mist > 0 && session.CurrentBuilding == null)
                sightRange *= 1f - .32f * session.Mist;
            return delta.sqrMagnitude <= sightRange * sightRange
                && (delta.sqrMagnitude < .01f || Vector3.Dot(transform.forward, delta.normalized) >= sightDot)
                && !ArenaCover.Blocks(position, point);
        }

        private void ChooseWanderHeading()
        {
            nextWanderTurn = Time.time + Random.Range(1.2f, 2.6f);
            float turn = Random.Range(45f, 130f) * (Random.value < .5f ? -1f : 1f);
            wanderHeading = Quaternion.Euler(0, turn, 0) * wanderHeading;
        }

        internal void ImpactHeight(float height) => impactLevel=height-transform.position.y;

        private void OnDeath()
        {
            if (!alive) return;
            CancelRam();
            alive = false;
            IsChasing = false;
            if(VisualTrial.Horde && VisibleToPlayer && model.sharedMesh != null)
                session.Effects?.Fall(transform,model.sharedMesh,modelRenderer.sharedMaterial,impactDirection);
            session.UnregisterActiveEnemy(this);
            session.DropExperience(this);
            session.RegisterKill();
            gameObject.SetActive(false);
        }
    }
}

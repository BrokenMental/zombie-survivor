using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float speed = 2.6f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float rollSpeed = 18f;
        [SerializeField] private float rollDuration = .25f;
        [SerializeField] private float rollCooldown = .9f;
        private const float JumpSpeed = 7f;
        private const float Gravity = 18f;
        private const float RollRecoveryDuration = .17f;
        public const float MaxStamina = 100f;
        private const float SprintCostPerSecond = 16f;
        private const float StaminaRecoveryPerSecond = 18f;
        private const float StaminaRecoveryDelay = .7f;
        private const float SprintRecoveryThreshold = 25f;
        private const float CrouchSpeed = 1.85f;
        private const float WallCreepSpeed = 1.8f;
        private const float SitTransitionDuration = .38f;
        private const float LieTransitionDuration = .78f;
        private const float StandFromSitDuration = .32f;
        private const float StandFromLieDuration = .64f;
        private const float CrouchTransitionDuration = .22f;
        private const float HideTransitionDuration = .34f;
        private const float ReachDuration = .30f;
        private const float WindowImpactTime = .28f;
        private const float HandRecoveryTime = 1.58f;
        private bool bareStrike;
        private float HandPain => bareStrike && IsStrikingWindow
            ? Phase(strikeElapsed, .33f, .63f) * (1f - Phase(strikeElapsed, 1.20f, HandRecoveryTime)) : 0f;
        internal Vector2 ObstacleGrasp => IsStrikingWindow && bareStrike
            ? new Vector2(1f - .85f * Phase(strikeElapsed, .34f, .48f), .55f * HandPain)
            : IsHanging ? Vector2.one * .68f : Vector2.zero;
        private const float WindowStrikeDuration = .53f;
        private const float VaultDuration = .74f;
        private const float RecoilSpeed = 5.5f;
        private const float MaxRecoilQueued = .85f;
        private enum RestPhase { None, Entering, Resting, Exiting }
        private enum HideMode { None, WallCover, ShrubProne }
        public Transform BodyVisual;
        [SerializeField] private GameObject humanoidPrefab;
        private CharacterAvatarRig avatarRig;
        public CharacterAvatarRig AvatarRig => avatarRig;
        private InputAction move;
        private Transform view;
        private FollowCamera followCamera;
        private EncounterSession arena;
        private Bounds groundBounds => arena != null ? arena.GroundBounds : fallbackGround;
        private Bounds fallbackGround;
        private MeshFilter bodyModel;
        private TravelerRig travelerRig;
        private ArenaModels.TravelerPoses poses = ArenaModels.Outfit(Clothing.None, false);
        private Vector3 gaitTravel;
        private bool useStandingRig;
        private bool canTurnInPlace;
        internal TravelerArms Arms { get; private set; }
        private Health health;
        private float hitStarted = float.NegativeInfinity;
        private Mesh hitMesh;
        private Quaternion hitTilt;
        internal Quaternion HitTilt => hitMesh != null && bodyModel.sharedMesh == hitMesh ? hitTilt : Quaternion.identity;
        internal static Vector3 TiltPoint(Vector3 point, Quaternion tilt) =>
            TravelerRig.Pivot + tilt * (point - TravelerRig.Pivot);
        private float walkPhase;
        private Vector2 origin;
        private int touchId = -1;
        private int sprintTouchId = -1;
        private bool sprintMouseHeld;
        private Vector3 rollDirection;
        private float rollRemaining;
        private float rollVisualRemaining;
        private float staminaRecoveryRemaining;
        private bool rollRequested;
        private bool jumpRequested;
        private float verticalSpeed;
        private float fallDistance;
        internal float FallBlend => IsGrounded || IsTraversing ? 0f : Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(.04f, 1.1f, fallDistance));
        internal float FallBrace => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.1f, 9f, fallDistance));
        private int elevatorDamagePaid;
        public float FallRecoveryRemaining { get; private set; }
        private float injurySpeed = 1f;
        private ArenaDistrict.RestSpot? furniture;
        private RestPhase restPhase;
        private float restProgress;
        private Vector3 previousStandingPoint;
        private Vector3 restStartPosition;
        private Vector3 restExitPoint;
        private Quaternion restStartRotation;
        private HideMode hideMode;
        private RestPhase hidePhase;
        private float hideProgress;
        private Vector3 wallCoverNormal;
        private Vector3 hideStartPosition;
        private Vector3 hideTargetPosition;
        private Vector3 hideExitPosition;
        private Quaternion hideStartRotation;
        private Quaternion hideTargetRotation;
        private MeshFilter hideFoliage;
        private float moveLean;
        private float visualYaw;
        private float idleBlend;
        private Quaternion stanceRotation = Quaternion.identity;
        private Vector3 reachTarget;
        private float reachStarted = float.NegativeInfinity;
        private Vector3 recoilRemaining;
        private Vector3 traversalStart;
        private Vector3 traversalEnd;
        private Vector3[] traversalRoute;
        private float traversalRouteLength;
        private float traversalDuration;
        private float traversalElapsed;
        private float traversalDelay;
        private bool traversalIsElevator;
        private ArenaDistrict.BuildingWindow strikeWindow;
        private float strikeElapsed;
        private Vector3 strikeStart, strikeStep, strikeTarget;
        internal bool IsStrikingWindow => strikeWindow != null;
        private Vector3 vaultStart, vaultNear, vaultFar, vaultLanding, vaultHold;
        private float vaultElapsed = -1f;
        private bool vaultReturning;
        private ArenaDistrict.VerticalAccess climbingLadder;
        private Vector3[] ladderRoute;
        private float ladderDistance, ladderMinimum, ladderMaximum, ladderLength;
        internal enum PhonePoseMode { None, DrawAndAnswer, LookAtScreen }
        private const float PhoneDrawStart = 1.68f;
        private const float PhoneLiftStart = 2.10f;
        private const float PhoneAnswerTime = 2.64f;
        private static readonly Pose PhonePocket = new(new Vector3(.215f, -.092f, .088f),
            Quaternion.LookRotation(new Vector3(-1f, .08f, .12f), new Vector3(0f, -.48f, 1f)));
        private static readonly Pose PhoneAtEar = new(new Vector3(.108f, .456f, .017f),
            Quaternion.LookRotation(new Vector3(-1f, -.04f, .05f), new Vector3(0f, 1f, -.13f)));
        private static readonly Pose PhoneInView = new(new Vector3(.115f, .225f, .317f),
            Quaternion.LookRotation(new Vector3(-.25f, .67f, -.70f), new Vector3(0f, .72f, .69f)));
        internal bool HasAnsweredPhone => phonePoseMode == PhonePoseMode.DrawAndAnswer && Time.time - phonePoseStarted >= PhoneAnswerTime;
        internal enum CinematicArmMode { None, YawnAndStretch, TvReach }
        private Vector3 tvRightStart, tvLeftStart, tvWrist;
        private Pose remoteRest;
        private Quaternion tvStartFacing;
        internal float RemoteGrip { get; private set; }
        internal Quaternion RemoteGripRotation { get; private set; }
        private float tvYawnStart;
        internal const float TvPressTime = 2.08f;
        private ArenaModels.FaceExpression faceExpression = ArenaModels.FaceExpression.Normal;
        private PhonePoseMode phonePoseMode;
        private float phonePoseStarted = float.NegativeInfinity;
        private bool lowerPhoneFromEar;
        private CinematicArmMode cinematicArmMode;
        private float cinematicArmStarted = float.NegativeInfinity;
        private float bedLyingElapsed;
        private GameObject bedShoesVisual;
        private ArenaModels.WakeUpRig wakeRig;
        internal bool IsWakingUp { get; private set; }
        internal float WakePitch => wakeRig.Pitch;
        private Transform phoneVisual;
        private MeshRenderer phoneRenderer;
        private Transform faceOverlay;
        private MeshRenderer faceRenderer;
        private Material faceMaterial;
        private Material travelerMaterial;
        private (Renderer renderer, UnityEngine.Rendering.ShadowCastingMode mode)[] shadowCasters;
        private bool indoorShadows;
        public bool IsTraversing => traversalDuration > 0f || IsClimbingLadder || IsUsingObstacle;
        internal bool IsUsingObstacle => strikeWindow != null || IsVaultingObstacle || ledgeActive;
        internal bool IsVaultingObstacle => vaultElapsed >= 0f;
        internal float VaultTuck => Phase(vaultElapsed, .08f, .28f) * (1f - Phase(vaultElapsed, .49f, VaultDuration));
        internal bool IsClimbingLadder => climbingLadder != null;
        private float LadderContactWeight
        {
            get
            {
                float edgeDistance = Mathf.Abs(Vector3.Dot(transform.position - climbingLadder.BottomPoint,
                    climbingLadder.LadderFacing));
                return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .60f, edgeDistance));
            }
        }
        public bool IsRidingElevator => traversalDuration > 0f && traversalIsElevator;
        public bool IsElevatorWaiting => traversalDuration > 0f && traversalIsElevator && traversalDelay > 0f;
        public bool IsResting => furniture.HasValue;
        internal bool IsLyingDown => furniture.HasValue && furniture.Value.Lying && restProgress >= .70f;
        public bool IsRestTransitioning => restPhase == RestPhase.Entering || restPhase == RestPhase.Exiting;
        public bool IsCrouching { get; private set; }
        public float CrouchBlend { get; private set; }
        public bool IsInWallCover => hideMode == HideMode.WallCover;
        public bool IsHiddenInShrub => hideMode == HideMode.ShrubProne;
        public bool IsHiding => hideMode != HideMode.None;
        public float WallCoverBlend => hideMode == HideMode.WallCover ? hideProgress : 0f;
        public float ShrubHideBlend => hideMode == HideMode.ShrubProne ? hideProgress : 0f;
        public float VisibilityScale =>
            IsHiddenInShrub && hideProgress >= .45f ? .20f
            : IsInWallCover && hideProgress >= .5f ? .38f
            : CrouchBlend >= .5f ? .55f
            : 1f;
        internal float SitBlend { get; private set; }
        internal Vector3 RestTorsoOffset => IsWakingUp ? Vector3.zero
            : TravelerRig.SeatOffset * (BedMountBlend > 0f || LieBlend > 0f ? 1f : SitBlend);
        internal float LieBlend { get; private set; }
        internal float CrouchPoseBlend => !IsGrounded || HitReaction > 0f ? 0f : ArenaModels.CrouchPoseWeight(CrouchBlend);
        internal float RestGripBlend => furniture.HasValue
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(restProgress / (furniture.Value.Lying ? .35f : 1f)))
            : 0f;
        internal float BedMountBlend { get; private set; }
        internal MeshFilter UsedFurniture => furniture?.Furniture ?? hideFoliage;
        internal float ArmSwing { get; private set; }
        internal bool IsRolling => rollVisualRemaining > 0f && IsGrounded;
        internal float RunPoseWeight => useStandingRig && RollProgress == 0f && travelerRig != null ? travelerRig.RunWeight : 0f;
        internal Pose RunTorso => useStandingRig && RollProgress == 0f && travelerRig != null && bodyModel.sharedMesh == travelerRig.Mesh
            ? travelerRig.RunTorso : Pose.identity;
        internal float RollTuck { get; private set; }
        internal float RollProgress => rollVisualRemaining > 0f ? 1f - rollVisualRemaining / (rollDuration + RollRecoveryDuration) : 0f;
        internal Quaternion StanceRotation => stanceRotation;
        public bool IsGrounded { get; private set; } = true;
        public bool IsSprinting { get; private set; }
        internal bool IsMoving { get; private set; }
        public float Stamina { get; private set; } = MaxStamina;
        internal bool StaminaExhausted { get; private set; }
        public float RollCooldownRemaining { get; private set; }
        public Vector3 TravelFacing { get; private set; } = Vector3.forward;
        internal float HitReaction => 1f - Mathf.Clamp01((Time.time - hitStarted) / ArenaModels.HitDuration);

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");
            var mainCamera = Camera.main;
            if (mainCamera != null)
            {
                view = mainCamera.transform;
                mainCamera.TryGetComponent(out followCamera);
            }
            fallbackGround = new Bounds(Vector3.zero, new Vector3(EncounterSession.InitialSize.x, 0, EncounterSession.InitialSize.y));
            if (BodyVisual != null && BodyVisual.TryGetComponent(out bodyModel))
            {
                bodyModel.sharedMesh = poses.Idle;
                travelerRig = new TravelerRig(BodyVisual, poses);
                if (BodyVisual.TryGetComponent<MeshRenderer>(out var body))
                {
                    var fabric = Resources.Load<Texture2D>("TravelerFabrics");
                    if (fabric != null && body.sharedMaterial != null)
                    {
                        travelerMaterial = new Material(body.sharedMaterial) { name = "Traveler fabric", mainTexture = fabric };
                        body.sharedMaterial = travelerMaterial;
                    }
                    Arms = new TravelerArms(BodyVisual, body.sharedMaterial);
                    Arms.SetSleepwear((worn & Clothing.Jacket) == 0);
                    var phoneObj = new GameObject("Intro Smartphone", typeof(MeshFilter), typeof(MeshRenderer));
                    phoneObj.transform.SetParent(BodyVisual, false);
                    phoneObj.GetComponent<MeshFilter>().sharedMesh = ArenaModels.Smartphone();
                    phoneRenderer = phoneObj.GetComponent<MeshRenderer>();
                    phoneRenderer.sharedMaterial = body.sharedMaterial;
                    phoneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    phoneRenderer.enabled = false;
                    phoneVisual = phoneObj.transform;

                    faceRenderer = ArenaModels.AddTravelerFace(BodyVisual, body.sharedMaterial, ArenaModels.TravelerFaceNormal, "Traveler Face");
                    faceMaterial = faceRenderer.sharedMaterial;
                    faceOverlay = faceRenderer.transform;
                }
                if (humanoidPrefab != null)
                {
                    var instance = Instantiate(humanoidPrefab, BodyVisual);
                    instance.transform.SetLocalPositionAndRotation(Vector3.down, Quaternion.identity);
                    avatarRig = gameObject.AddComponent<CharacterAvatarRig>();
                    avatarRig.Bind(instance);
                    if (avatarRig.IsValid && BodyVisual.TryGetComponent<MeshRenderer>(out var procRenderer))
                    {
                        procRenderer.forceRenderingOff = true;
                        if (faceRenderer != null) faceRenderer.enabled = false;
                    }
                }
            }
            if (TryGetComponent(out health)) health.Damaged += ShowHitReaction;
        }

        private void OnEnable() => move.Enable();
        private void OnDisable()
        {
            move.Disable();
            ResetMovement();
        }
        private void OnDestroy()
        {
            if (health != null) health.Damaged -= ShowHitReaction;
            if (faceMaterial != null) Destroy(faceMaterial);
            if (travelerMaterial != null) Destroy(travelerMaterial);
            Arms?.Dispose();
            travelerRig?.Dispose();
            if (wakeRig != null) Destroy(wakeRig.Mesh);
            if (bedShoesVisual != null) Destroy(bedShoesVisual);
            move.Dispose();
        }

        private void ShowHitReaction()
        {
            hitStarted = Time.time;
            strikeWindow = null;
            avatarRig?.TriggerHit();
            if (IsResting) TryStandUp();
            if (IsHiding) ExitHide();
        }

        private Clothing worn;
        internal void SetOutfit(bool hasBag, Clothing clothing)
        {
            worn = clothing;
            var next = ArenaModels.Outfit(clothing, hasBag);
            if (poses == next) return;
            poses = next;
            Arms?.SetSleepwear((worn & Clothing.Jacket) == 0);
            if (bodyModel == null) return;

            travelerRig?.Dispose();
            travelerRig = new TravelerRig(BodyVisual, poses);
            travelerRig.Reset(transform.position, visualYaw);
            bodyModel.sharedMesh = poses.Idle;
        }

        public void ResetMovement()
        {
            IsMoving = false;
            touchId = -1;
            sprintTouchId = -1;
            sprintMouseHeld = false;
            IsSprinting = false;
            Stamina = MaxStamina;
            StaminaExhausted = false;
            staminaRecoveryRemaining = 0f;
            IsCrouching = false;
            CrouchBlend = 0f;
            rollRequested = false;
            jumpRequested = false;
            verticalSpeed = 0;
            fallDistance = FallRecoveryRemaining = 0f;
            elevatorDamagePaid = 0;
            injurySpeed = 1f;
            IsGrounded = true;
            rollRemaining = 0;
            rollVisualRemaining = RollTuck = 0f;
            RollCooldownRemaining = 0;
            walkPhase = 0;
            ArmSwing = 0f;
            furniture?.Blanket?.SetBlend(0f);
            IsWakingUp = false;
            furniture = null;
            restPhase = RestPhase.None;
            restProgress = 0f;
            hideMode = HideMode.None;
            hidePhase = RestPhase.None;
            hideProgress = 0f;
            hideFoliage = null;
            moveLean = 0f;
            visualYaw = transform.eulerAngles.y;
            travelerRig?.Reset(transform.position, visualYaw);
            gaitTravel = Vector3.zero;
            useStandingRig = false;
            canTurnInPlace = false;
            idleBlend = 0f;
            stanceRotation = Quaternion.identity;
            SitBlend = 0f;
            LieBlend = 0f;
            BedMountBlend = 0f;
            reachStarted = float.NegativeInfinity;
            recoilRemaining = Vector3.zero;
            traversalDuration = traversalElapsed = traversalDelay = 0f;
            traversalRoute = null;
            climbingLadder = null;
            ladderRoute = null;
            traversalIsElevator = false;
            strikeWindow = null;
            ledgeActive = pullingUp = false;
            vaultElapsed = -1f;
            faceExpression = ArenaModels.FaceExpression.Normal;
            phonePoseMode = PhonePoseMode.None;
            phonePoseStarted = float.NegativeInfinity;
            deskPhone = null;
            RemoteGrip = 0f;
            cinematicArmMode = CinematicArmMode.None;
            cinematicArmStarted = float.NegativeInfinity;
            bedLyingElapsed = 0f;
            SetBedShoesVisible(false, default, Quaternion.identity);
            if (phoneRenderer != null) phoneRenderer.enabled = false;
            ApplyFaceTexture(ArenaModels.FaceExpression.Normal);
            hitStarted = float.NegativeInfinity;
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
        }

        public void ToggleCrouch()
        {
            if (!isActiveAndEnabled || !IsGrounded || rollRemaining > 0f || IsTraversing) return;
            if (IsResting) { TryStandUp(); return; }
            if (IsHiding) { ExitHide(); return; }
            if (IsCrouching) { IsCrouching = false; return; }
            if (arena == null || !arena.TryEnterStealth()) IsCrouching = true;
        }

        public void RequestRoll()
        {
            if (IsTraversing || FallRecoveryRemaining > 0f) return;
            if (IsResting && !TryStandUp()) return;
            if (IsHiding) ExitHide();
            if (isActiveAndEnabled && IsGrounded && rollRemaining <= 0 && RollCooldownRemaining <= 0)
            {
                IsCrouching = false;
                rollRequested = true;
            }
        }

        public void RequestJump()
        {
            if (IsHanging)
            {
                ledgeActive = false;
                if (BodyVisual != null) BodyVisual.localPosition = Vector3.zero;
                verticalSpeed = -1f;
                return;
            }
            if (IsClimbingLadder)
            {
                Vector3 away = -climbingLadder.LadderFacing;
                ReleaseLadder(false);
                recoilRemaining = away * .82f;
                verticalSpeed = JumpSpeed * .72f;
                return;
            }
            if (IsTraversing) return;
            if (IsResting && !TryStandUp()) return;
            if (IsHiding) ExitHide();
            if (isActiveAndEnabled && IsGrounded && rollRemaining <= 0)
            {
                IsCrouching = false;
                jumpRequested = true;
            }
        }

        public void FaceTravel(Vector3 direction)
        {
            TravelFacing = direction.normalized;
            if (!IsResting && !IsHiding) transform.forward = TravelFacing;
        }

        internal void TriggerReach(Vector3 worldPoint)
        {
            reachTarget = worldPoint;
            reachStarted = Time.time;
        }

        internal bool HasReach(out Vector3 worldPoint, out float blend)
        {
            float age = Time.time - reachStarted;
            if (age < 0f || age >= ReachDuration)
            {
                worldPoint = default;
                blend = 0f;
                return false;
            }
            worldPoint = reachTarget;
            blend = Mathf.Sin((age / ReachDuration) * Mathf.PI);
            return true;
        }

        internal void ApplyRecoilPushback(Vector3 direction, float distance)
        {
            if (IsResting || distance <= 0f) return;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flat.sqrMagnitude < .0001f) return;
            recoilRemaining = Vector3.ClampMagnitude(recoilRemaining + flat.normalized * distance, MaxRecoilQueued);
        }

        internal bool TryEnterWallCover(Vector3 wallPoint, Vector3 wallNormal)
        {
            if (IsResting || IsHiding || !IsGrounded || rollRemaining > 0f) return false;
            Vector3 target = wallPoint + wallNormal * (ArenaCover.BodyRadius + .03f);
            target.y = transform.position.y;
            if (ArenaCover.Occupies(target) || (arena != null && !arena.IsPlayerSpaceFree(target))) return false;
            hideMode = HideMode.WallCover;
            hidePhase = RestPhase.Entering;
            hideProgress = 0f;
            wallCoverNormal = wallNormal;
            hideStartPosition = transform.position;
            hideTargetPosition = target;
            hideExitPosition = target + wallNormal * .22f;
            hideStartRotation = transform.rotation;
            hideTargetRotation = Quaternion.LookRotation(wallNormal);
            hideFoliage = null;
            IsCrouching = false;
            IsSprinting = false;
            ArmSwing = 0f;
            recoilRemaining = Vector3.zero;
            FaceTravel(wallNormal);
            return true;
        }

        internal bool TryHideInShrub(ArenaDistrict.ShrubSpot spot)
        {
            if (IsResting || IsHiding || !IsGrounded || rollRemaining > 0f) return false;
            Vector3 target = spot.HidePosition(transform.position);
            if (ArenaCover.Occupies(target) || (arena != null && !arena.IsPlayerSpaceFree(target))) return false;
            Vector3 facing = Vector3.Dot(TravelFacing, spot.Tangent) >= 0f ? spot.Tangent : -spot.Tangent;
            hideMode = HideMode.ShrubProne;
            hidePhase = RestPhase.Entering;
            hideProgress = 0f;
            hideStartPosition = transform.position;
            hideTargetPosition = target;
            hideExitPosition = spot.StandPosition(transform.position);
            hideStartRotation = transform.rotation;
            hideTargetRotation = Quaternion.LookRotation(facing);
            hideFoliage = spot.Foliage;
            IsCrouching = false;
            IsSprinting = false;
            ArmSwing = 0f;
            recoilRemaining = Vector3.zero;
            FaceTravel(facing);
            return true;
        }

        public void ExitHide()
        {
            if (!IsHiding || hidePhase == RestPhase.Exiting) return;
            if (hideMode == HideMode.WallCover)
            {
                Vector3 candidate = transform.position + wallCoverNormal * .22f;
                hideExitPosition = ArenaCover.Occupies(candidate) || (arena != null && !arena.IsPlayerSpaceFree(candidate))
                    ? transform.position : candidate;
            }
            hidePhase = RestPhase.Exiting;
        }

        private void UpdateHideTransition(float dt, Vector3 moveDirection)
        {
            float duration = hideMode == HideMode.WallCover ? .22f : HideTransitionDuration;
            if (hidePhase == RestPhase.Entering)
            {
                hideProgress = Mathf.Min(1f, hideProgress + dt / duration);
                if (hideProgress >= 1f) hidePhase = RestPhase.Resting;
            }
            else if (hidePhase == RestPhase.Exiting)
            {
                hideProgress = Mathf.Max(0f, hideProgress - dt / duration);
                if (hideProgress <= 0f)
                {
                    transform.position = hideExitPosition;
                    hideMode = HideMode.None;
                    hidePhase = RestPhase.None;
                    hideFoliage = null;
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
                    return;
                }
            }

            float t = Mathf.SmoothStep(0f, 1f, hideProgress);
            if (hideMode == HideMode.WallCover)
            {
                if (hidePhase == RestPhase.Resting)
                {
                    if (Vector3.Dot(moveDirection, wallCoverNormal) > .45f)
                    {
                        ExitHide();
                        return;
                    }
                    Vector3 tangent = Vector3.Cross(Vector3.up, wallCoverNormal);
                    float slide = Vector3.Dot(moveDirection, tangent);
                    if (Mathf.Abs(slide) > .1f)
                    {
                        Vector3 next = ArenaCover.Move(transform.position, tangent * (slide * WallCreepSpeed * injurySpeed * dt), groundBounds, arena);
                        if (ArenaCover.FindNearbyWall(next, -wallCoverNormal, .85f, out Vector3 newWall, out Vector3 newNormal)
                            && Vector3.Dot(newNormal, wallCoverNormal) > .8f)
                        {
                            wallCoverNormal = newNormal;
                            next = newWall + newNormal * (ArenaCover.BodyRadius + .03f);
                            next.y = transform.position.y;
                            transform.position = next;
                            hideTargetPosition = next;
                            hideTargetRotation = Quaternion.LookRotation(newNormal);
                            FaceTravel(newNormal);
                        }
                    }
                    transform.rotation = hideTargetRotation;
                }
                else
                {
                    Vector3 anchor = hidePhase == RestPhase.Exiting ? hideExitPosition : hideStartPosition;
                    transform.SetPositionAndRotation(Vector3.Lerp(anchor, hideTargetPosition, t),
                        Quaternion.Slerp(hidePhase == RestPhase.Exiting ? hideTargetRotation : hideStartRotation, hideTargetRotation, t));
                }
                if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (bodyModel != null) bodyModel.sharedMesh = t > .35f ? poses.WallCover : poses.Idle;
            }
            else
            {
                if (hidePhase == RestPhase.Resting && moveDirection.sqrMagnitude > .05f) ExitHide();
                Vector3 anchor = hidePhase == RestPhase.Exiting ? hideExitPosition : hideStartPosition;
                transform.SetPositionAndRotation(Vector3.Lerp(anchor, hideTargetPosition, t),
                    Quaternion.Slerp(hidePhase == RestPhase.Exiting ? hideTargetRotation : hideStartRotation, hideTargetRotation, t));
                if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (bodyModel != null)
                    bodyModel.sharedMesh = t >= .50f ? poses.Prone : t >= .15f ? poses.Crouch : poses.Idle;
            }
        }

        internal void StartTraversal(Vector3 start, Vector3 end, float duration, bool isElevator = false,
            Vector3[] route = null)
        {
            if (IsResting) TryStandUp();
            if (IsHiding) ExitHide();
            traversalStart = start;
            traversalEnd = end;
            traversalRoute = route;
            traversalRouteLength = 0f;
            if (route != null)
            {
                Vector3 from = start;
                foreach (Vector3 point in route)
                {
                    traversalRouteLength += Vector3.Distance(from, point);
                    from = point;
                }
            }
            traversalDuration = Mathf.Max(.15f, duration);
            traversalElapsed = 0f;
            traversalDelay = isElevator ? .70f : 0f;
            traversalIsElevator = isElevator;
            climbingLadder = null;
            verticalSpeed = 0f;
            IsGrounded = true;
            IsCrouching = false;
            IsSprinting = false;
            rollRemaining = rollVisualRemaining = RollTuck = 0f;
            recoilRemaining = Vector3.zero;
            Vector3 flat = Vector3.ProjectOnPlane(end - start, Vector3.up);
            if (flat.sqrMagnitude > .01f) FaceTravel(flat);
        }

        private bool CanStartObstacle => IsGrounded && !IsTraversing && !IsRolling && !IsResting && !IsHiding
            && arena != null && arena.IsRunning && !arena.IsCinematicPlaying && !arena.IsPlayerGrabbed;

        internal bool TryStrikeWindow(ArenaDistrict.BuildingWindow window)
        {
            if (!CanStartObstacle || window.IsBroken || arena.Weapons == null) return false;
            Vector3 position = transform.position;
            Vector3 target = window.ApproachTarget(position);
            Vector3 inward = (window.InsidePoint - window.OutsidePoint).normalized;
            bool outside = Vector3.Dot(position - target, inward) < 0f;
            Vector3 facing = outside ? inward : -inward;
            // The projecting sill extends further into the room than the exterior trim.
            Vector3 step = new Vector3(target.x, position.y, target.z) - facing * (outside ? .74f : .95f);
            if (facing == Vector3.zero || Vector3.Distance(position, step) > 1.4f
                || !ArenaCover.CanTraverse(position, step) || !HasWindowStrikeAccess(step, target, facing)) return false;
            bareStrike = arena.Weapons.IsUnarmed;
            strikeWindow = window;
            strikeTarget = target;
            strikeStart = position;
            strikeStep = step;
            strikeElapsed = 0f;
            PrepareObstaclePose(facing);
            return true;
        }

        internal bool TryVaultWindow(ArenaDistrict.BuildingWindow window)
        {
            if (!CanStartObstacle || !window.IsBroken) return false;
            Vector3 from = transform.position;
            if (window.Width < ArenaCover.BodyRadius * 2f || window.Height < .9f) return false;
            Vector3 target = window.ApproachTarget(from);
            Vector3 destination = window.VaultDestination(from) + (target - window.Target);
            Vector3 heading = Vector3.ProjectOnPlane(destination - target, Vector3.up).normalized;
            Vector3 near = target - heading * .76f;
            Vector3 far = target + heading * .76f;
            Vector3 hold = target - Vector3.up * (window.Height * .5f - .03f);
            if (Vector3.Distance(from, new Vector3(near.x, from.y, near.z)) > .95f) return false;
            if (ArenaCover.HasDrop(destination - Vector3.up, arena.Ground))
                return BeginHang(hold + heading * .045f, heading, true);
            return TryStartVault(near, far, destination, hold);
        }

        private const float HangDuration = 1.06f;
        private bool ledgeActive, pullingUp;
        private float ledgeTime;
        private Vector3 ledgeStart, ledgeNear, ledgeFar, ledgeEnd, ledgeHold, ledgeOut;
        public bool IsHanging => ledgeActive && !pullingUp && ledgeTime >= HangDuration;
        internal bool OnLedge => ledgeActive;
        internal bool PunchingGlass => IsStrikingWindow && bareStrike;
        internal Vector3 LedgeOut => ledgeOut;

        private float ledgeSlope;

        internal bool CanHang(Vector3 heading) => FindLedge(heading, out var hold, out var outward, out var slope)
            && PlanHang(hold, outward, false, slope, out _, out _, out _);

        internal bool TryHang(Vector3 heading) => FindLedge(heading, out var hold, out var outward, out var slope)
            && BeginHang(hold, outward, false, slope);

        private bool FindLedge(Vector3 heading, out Vector3 hold, out Vector3 outward, out float slope)
        {
            hold = outward = default;
            slope = 0f;
            Vector3 pos = transform.position;
            if (!CanStartObstacle || pos.y <= arena.StreetHeight(pos) + 1.3f) return false;
            if (heading.x >= .77f && arena.StairAt(pos) is { IsExteriorStair: true } stairs
                && stairs.TryOuterRail(pos.z, out hold, out slope))
            {
                outward = Vector3.right;
                return true;
            }
            return ArenaCover.TryFindLedge(pos, heading, out hold, out outward);
        }

        private bool PlanHang(Vector3 hold, Vector3 outward, bool window, float slope,
            out Vector3 near, out Vector3 far, out Vector3 end)
        {
            Vector3 start = transform.position;
            float crest = .45f + Mathf.Abs(slope) * .21f;
            near = hold - outward * (window ? .805f : .46f) + Vector3.up * crest;
            // The outer lip may project beyond the grip. Clear it with the full movement capsule.
            end = hold + outward * .62f - Vector3.up * .665f;
            for (int i = 0; i < 4 && ArenaCover.Occupies(end); i++) end += outward * .06f;
            far = end + Vector3.up * (.665f + crest);
            Vector3 footprint = new(end.x, groundBounds.center.y, end.z);
            if (!groundBounds.Contains(footprint) || end.y - 1f < arena.StreetHeight(end)
                || ArenaCover.Occupies(end) || arena.IsVaultLandingOccupied(end)) return false;
            if (!window && !ArenaCover.HasDrop(new Vector3(end.x, start.y - 1f, end.z), arena.Ground)) return false;
            // At a bare cliff the player lowers from standing instead of diving into the slab.
            if (hold.y < start.y - .76f) near.y = start.y;
            return ArenaCover.CanVault(start, near) && ArenaCover.CanVault(near, far)
                && ArenaCover.CanVault(far, end);
        }

        private bool BeginHang(Vector3 hold, Vector3 outward, bool window, float slope = 0f)
        {
            if (!PlanHang(hold, outward, window, slope, out ledgeNear, out ledgeFar, out ledgeEnd)) return false;
            ledgeStart = transform.position;
            ledgeHold = hold;
            ledgeSlope = slope;
            ledgeOut = outward;
            ledgeTime = 0f;
            ledgeActive = true;
            pullingUp = IsGrounded = false;
            PrepareObstaclePose(outward);
            return true;
        }

        internal void PullUp()
        {
            if (!IsHanging) return;
            // Restore the original capsule height. On stairs it can rest across two treads.
            ArenaCover.MoveVertically(ledgeStart, -.16f, arena.StreetHeight(ledgeStart) + 1f, out bool supported);
            if (!supported || ArenaCover.Occupies(ledgeStart) || arena.IsVaultLandingOccupied(ledgeStart))
            {
                arena.ShowVaultBlocked();
                return;
            }
            pullingUp = true;
        }

        private void UpdateLedge(float dt)
        {
            if (IsHanging) return;
            float t = Mathf.Clamp(ledgeTime + (pullingUp ? -dt : dt), 0f, HangDuration);
            Vector3 next = t < .30f ? Vector3.Lerp(ledgeStart, ledgeNear, Phase(t, 0f, .30f))
                : t < .70f ? Vector3.Lerp(ledgeNear, ledgeFar, Phase(t, .30f, .70f))
                : Vector3.Lerp(ledgeFar, ledgeEnd, Phase(t, .70f, HangDuration));
            if (!ArenaCover.CanVault(transform.position, next) || arena.IsVaultLandingOccupied(next)
                || (t <= 0f && ArenaCover.Occupies(next)))
            {
                // Reverse towards the last safe endpoint. At either end keep the original state.
                if (ledgeTime <= 0f)
                {
                    ledgeActive = false;
                    IsGrounded = true;
                }
                else pullingUp = !pullingUp;
                arena.ShowVaultBlocked();
                return;
            }
            ledgeTime = t;
            transform.position = next;
            FaceTravel(Quaternion.AngleAxis(180f * Phase(t, .29f, .77f), Vector3.up) * ledgeOut);
            if (t > 0f) return;
            ledgeActive = pullingUp = false;
            if (BodyVisual != null) BodyVisual.localPosition = Vector3.zero;
            IsGrounded = true;
        }

        private bool TryVaultLowObstacle(Vector3 heading)
        {
            Vector3 position = transform.position;
            if (!CanStartObstacle || !ArenaCover.TryFindLowObstacle(position, heading, out var near, out var far, out var hold))
                return false;
            Vector3 destination = new Vector3(far.x, position.y, far.z);
            if (!TryStartVault(near, far, destination, hold)) arena.ShowVaultBlocked();
            return true;
        }

        private bool TryStartVault(Vector3 near, Vector3 far, Vector3 destination, Vector3 hold)
        {
            Vector3 start = transform.position;
            Vector3 footprint = new(destination.x, groundBounds.center.y, destination.z);
            if (!groundBounds.Contains(footprint) || !ArenaCover.TryVaultLanding(destination, arena.Ground, out Vector3 landing)
                || arena.IsVaultLandingOccupied(landing) || !ArenaCover.CanVault(start, near) || !ArenaCover.CanVault(near, far)
                || !ArenaCover.CanVault(far, landing)) return false;
            vaultStart = start;
            vaultNear = near;
            vaultFar = far;
            vaultLanding = landing;
            vaultHold = hold;
            vaultElapsed = 0f;
            vaultReturning = false;
            IsGrounded = false;
            PrepareObstaclePose(Vector3.ProjectOnPlane(far - near, Vector3.up).normalized);
            return true;
        }

        private void PrepareObstaclePose(Vector3 facing)
        {
            IsCrouching = IsSprinting = false;
            CrouchBlend = ArmSwing = verticalSpeed = 0f;
            recoilRemaining = gaitTravel = Vector3.zero;
            jumpRequested = rollRequested = false;
            FaceTravel(facing);
            if (followCamera != null && followCamera.UsesFacing) followCamera.SnapToTarget();
        }

        private void UpdateWindowStrike(float dt)
        {
            float previous = strikeElapsed;
            strikeElapsed += dt;
            Vector3 step = Vector3.Lerp(strikeStart, strikeStep, Phase(strikeElapsed, 0f, .15f));
            if (!ArenaCover.CanTraverse(transform.position, step))
            {
                strikeWindow = null;
                return;
            }
            transform.position = step;
            if (previous < WindowImpactTime && strikeElapsed >= WindowImpactTime
                && HasWindowStrikeAccess(step, strikeTarget, TravelFacing))
            {
                if (bareStrike) arena.ShowDialogue("주인공", "아야! 맨손으론 안 되겠어.", 2f);
                else arena.StrikeWindowAtContact(strikeWindow);
            }
            if (strikeElapsed >= (bareStrike ? HandRecoveryTime : WindowStrikeDuration)) strikeWindow = null;
        }

        private static bool HasWindowStrikeAccess(Vector3 step, Vector3 target, Vector3 facing) =>
            !ArenaCover.Blocks(step + Vector3.up * .24f, target - facing * .10f);

        private void UpdateVault(float dt)
        {
            float time = Mathf.Clamp(vaultElapsed + (vaultReturning ? -dt : dt), 0f, VaultDuration);
            Vector3 position = time <= .24f ? Vector3.Lerp(vaultStart, vaultNear, Phase(time, 0f, .24f))
                : time <= .49f ? Vector3.Lerp(vaultNear, vaultFar, Phase(time, .24f, .49f))
                : Vector3.Lerp(vaultFar, vaultLanding, Phase(time, .49f, VaultDuration));
            bool ending = time <= 0f || time >= VaultDuration;
            if (!ArenaCover.CanVault(transform.position, position)
                || (ending && (ArenaCover.Occupies(position) || arena.IsVaultLandingOccupied(position))))
            {
                vaultReturning = true;
                return;
            }
            transform.position = position;
            vaultElapsed = ending ? -1f : time;
            IsGrounded = ending;
        }

        internal bool TryGetObstacleHands(out Vector3 right, out Vector3 left)
        {
            right = left = default;
            if (!IsUsingObstacle || BodyVisual == null) return false;
            Vector3 guard = new(.20f, .05f, .24f);
            if (ledgeActive)
            {
                Vector3 grip = BodyVisual.InverseTransformPoint(ledgeHold);
                grip -= new Vector3(0f, .062f, .052f) * Phase(ledgeTime, .70f, HangDuration);
                float reach = Phase(ledgeTime, 0f, .30f);
                Vector3 Wrist(float side)
                {
                    Vector3 shoulder = new(side * TravelerRig.Shoulder.x, TravelerRig.ShoulderY, 0f);
                    float spread = ledgeSlope == 0f ? .23f : .165f;
                    Vector3 delta = grip + new Vector3(1f, ledgeSlope, 0f) * (spread * side) - shoulder;
                    return shoulder + Vector3.ClampMagnitude(delta, TravelerRig.ArmLength);
                }
                right = Vector3.Lerp(guard, Wrist(1f), reach);
                left = Vector3.Lerp(new Vector3(-.2f, .05f, .24f), Wrist(-1f), reach);
                return true;
            }
            if (strikeWindow != null)
            {
                if (bareStrike)
                {
                    float flinch = Phase(strikeElapsed, WindowImpactTime, .43f);
                    float shake = .038f * Mathf.Sin(34f * (strikeElapsed - .43f)) * flinch * (1f - HandPain);
                    Vector3 fist = BodyVisual.InverseTransformPoint(strikeTarget - TravelFacing * .115f);
                    fist.y = Mathf.Clamp(fist.y, .17f, .39f);
                    right = Vector3.Lerp(guard, new Vector3(.29f, .24f, .03f), Phase(strikeElapsed, 0f, .19f));
                    right = Vector3.Lerp(right, fist, Phase(strikeElapsed, .19f, WindowImpactTime));
                    right = Vector3.Lerp(right, new Vector3(.19f, .19f + shake, .32f), flinch);
                    right = Vector3.Lerp(right, new Vector3(.102f, .14f, .41f), HandPain);
                    left = Vector3.Lerp(new Vector3(-.20f, .11f, .22f), right + new Vector3(-.077f, -.068f, -.012f), HandPain);
                    float release = Phase(strikeElapsed, 1.24f, HandRecoveryTime);
                    right = Vector3.Lerp(right, guard, release);
                    left = Vector3.Lerp(left, new Vector3(-.2f, .05f, .24f), release);
                    return true;
                }
                Vector3 drawBack = new(.28f, .27f, -.09f);
                Vector3 impact = BodyVisual.InverseTransformPoint(strikeTarget - TravelFacing * .27f);
                right = Vector3.Lerp(guard, drawBack, Phase(strikeElapsed, 0f, .16f));
                right = Vector3.Lerp(right, impact, Phase(strikeElapsed, .16f, WindowImpactTime));
                right = Vector3.Lerp(right, guard, Phase(strikeElapsed, WindowImpactTime, WindowStrikeDuration));
                left = new Vector3(-.19f, .08f, .26f);
            }
            else
            {
                Vector3 contact = BodyVisual.InverseTransformPoint(vaultHold);
                float plant = Phase(vaultElapsed, .10f, .27f) * (1f - Phase(vaultElapsed, .35f, .52f));
                right = Vector3.Lerp(guard, ReachHold(.16f), plant);
                left = Vector3.Lerp(new Vector3(-.21f, .05f, .24f), ReachHold(-.16f), plant);

                Vector3 ReachHold(float side)
                {
                    Vector3 shoulder = new(side, .15f, .07f);
                    return shoulder + Vector3.ClampMagnitude(contact + Vector3.right * side - shoulder, .63f);
                }
            }
            return true;
        }

        private static float Phase(float time, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        internal bool TryStartLadder(ArenaDistrict.VerticalAccess ladder)
        {
            if (IsTraversing || !IsGrounded || IsRolling || IsHiding) return false;
            Vector3 start = transform.position;
            Vector3[] route = ladder.LadderRoute();
            bool fromBottom = ladder.IsAtBottom(start);
            Vector3 entry = fromBottom ? route[0] : route[3];
            if (!ArenaCover.CanTraverse(start, entry)) return false;
            float vertical = route[1].y - route[0].y;
            float length = vertical + Vector3.Distance(route[1], route[2]) + route[2].y - route[3].y;
            Vector2 gap = ladder.LadderGap;
            float minimum = !fromBottom && gap != Vector2.zero ? gap.y - .17f : 0f;
            float maximum = fromBottom && gap != Vector2.zero ? gap.x - 1.29f : length;
            Vector3 outsideEnd = route[0] + Vector3.up * (fromBottom ? Mathf.Min(maximum, vertical) : minimum);
            if (fromBottom)
            {
                if (!ArenaCover.CanTraverse(entry, outsideEnd)) return false;
                if (gap == Vector2.zero && (!ArenaCover.CanTraverse(route[1], route[2])
                    || !ArenaCover.CanTraverse(route[2], route[3]))) return false;
            }
            else if (!ArenaCover.CanTraverse(entry, route[2]) || !ArenaCover.CanTraverse(route[2], route[1])
                || !ArenaCover.CanTraverse(route[1], outsideEnd)) return false;

            climbingLadder = ladder;
            ladderRoute = route;
            ladderLength = length;
            ladderMinimum = minimum;
            ladderMaximum = maximum;
            ladderDistance = fromBottom ? 0f : length;
            transform.position = entry;
            verticalSpeed = 0f;
            recoilRemaining = Vector3.zero;
            IsGrounded = false;
            IsCrouching = IsSprinting = false;
            jumpRequested = rollRequested = false;
            CrouchBlend = ArmSwing = 0f;
            gaitTravel = Vector3.zero;
            FaceTravel(ladder.LadderFacing);
            if (followCamera != null && followCamera.UsesFacing) followCamera.SnapToTarget();
            return true;
        }

        private void MoveOnLadder(float input, float dt)
        {
            if (Mathf.Abs(input) < .12f) return;
            float elevation = ladderRoute[1].y - ladderRoute[0].y;
            float acrossEnd = elevation + Vector3.Distance(ladderRoute[1], ladderRoute[2]);
            float next = Mathf.Clamp(ladderDistance + input * 1.65f * dt, ladderMinimum, ladderMaximum);
            if (Mathf.Approximately(next, ladderDistance)) return;

            // Check the bend as a separate move so a long frame does not cut through the parapet.
            if (next > ladderDistance)
            {
                if (!MoveToCorner(elevation) || !MoveToCorner(acrossEnd)) return;
            }
            else if (!MoveToCorner(acrossEnd) || !MoveToCorner(elevation)) return;
            if (!MoveTo(next)) return;
            if (ladderDistance <= 0f || ladderDistance >= ladderLength) ReleaseLadder(true);

            bool MoveToCorner(float corner)
            {
                if (next > ladderDistance ? ladderDistance < corner && next > corner : ladderDistance > corner && next < corner)
                    return MoveTo(corner);
                return true;
            }

            bool MoveTo(float distance)
            {
                Vector3 position = distance <= elevation ? ladderRoute[0] + Vector3.up * distance
                    : distance <= acrossEnd ? Vector3.Lerp(ladderRoute[1], ladderRoute[2], (distance - elevation) / (acrossEnd - elevation))
                    : ladderRoute[2] - Vector3.up * (distance - acrossEnd);
                if (!ArenaCover.CanTraverse(transform.position, position)) return false;
                transform.position = position;
                ladderDistance = distance;
                return true;
            }
        }

        private void ReleaseLadder(bool grounded)
        {
            climbingLadder = null;
            ladderRoute = null;
            IsGrounded = grounded;
            verticalSpeed = 0f;
        }

        internal bool TryGetLadderHands(out Vector3 right, out Vector3 left)
        {
            right = left = default;
            if (!IsClimbingLadder || BodyVisual == null) return false;
            float contact = LadderContactWeight;
            right = Hand(.18f, .25f);
            left = Hand(-.18f, -.25f);
            return true;

            Vector3 Hand(float side, float phase)
            {
                Vector3 shoulder = new Vector3(side, .20f, 0f);
                Vector3 grip = LadderContact(side, .28f, phase, 0f);
                grip = shoulder + Vector3.ClampMagnitude(grip - shoulder, .61f);
                return Vector3.Lerp(new Vector3(side, -.23f, .20f), grip, contact);
            }
        }

        private Vector3 LadderContact(float side, float heightOffset, float phase, float toeClearance)
        {
            Vector3 bottom = climbingLadder.BottomPoint;
            Vector3 facing = climbingLadder.LadderFacing;
            float height = climbingLadder.TopPoint.y - bottom.y;
            float spacing = height / ArenaModels.LadderIntervals(height);
            float ladderBase = bottom.y - 1.025f;
            float step = (transform.position.y + heightOffset - ladderBase) / spacing + phase;
            float rung = Mathf.Floor(step);
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.58f, .96f, step - rung));
            float y = ladderBase + Mathf.Clamp((rung + lift) * spacing, spacing, height + spacing);
            Vector2 gap = climbingLadder.LadderGap;
            if (gap != Vector2.zero)
                y = ladderMinimum > 0f ? Mathf.Max(y, ladderBase + gap.y) : Mathf.Min(y, ladderBase + gap.x);
            Vector3 contact = new Vector3(bottom.x, y, bottom.z) + facing * (.54f - toeClearance)
                + Vector3.Cross(Vector3.up, facing) * side + Vector3.up * (toeClearance * .55f);
            return BodyVisual.InverseTransformPoint(contact);
        }

        internal void TriggerElevatorFall()
        {
            if (!IsRidingElevator) return;
            traversalDuration = traversalElapsed = traversalDelay = 0f;
            traversalIsElevator = false;
            faceExpression = ArenaModels.FaceExpression.Normal;
            phonePoseMode = PhonePoseMode.None;
            phonePoseStarted = float.NegativeInfinity;
            deskPhone = null;
            RemoteGrip = 0f;
            cinematicArmMode = CinematicArmMode.None;
            cinematicArmStarted = float.NegativeInfinity;
            bedLyingElapsed = 0f;
            SetBedShoesVisible(false, default, Quaternion.identity);
            if (phoneRenderer != null) phoneRenderer.enabled = false;
            ApplyFaceTexture(ArenaModels.FaceExpression.Normal);
            IsGrounded = false;
            verticalSpeed = -9f;
            // Credit the initial elevator impact against any damage due on landing.
            elevatorDamagePaid = health.TakeDamage(25, Health.HitRegion.LowerBody) ? 25 : 0;
            hitStarted = Time.time;
        }

        internal void SetSurprisedExpression(bool surprised) =>
            SetFaceExpression(surprised ? ArenaModels.FaceExpression.Surprised : ArenaModels.FaceExpression.Normal);

        internal void SetFaceExpression(ArenaModels.FaceExpression expression)
        {
            faceExpression = expression;
            ApplyFaceTexture(expression);
            if (bodyModel != null && !IsResting && !IsHiding && !IsRolling)
                bodyModel.sharedMesh = poses.Idle;
        }

        private void ApplyFaceTexture(ArenaModels.FaceExpression expression)
        {
            if (faceMaterial == null) return;
            Texture2D tex = expression switch
            {
                ArenaModels.FaceExpression.Surprised => ArenaModels.TravelerFaceSurprised,
                ArenaModels.FaceExpression.Sleeping => ArenaModels.TravelerFaceSleeping,
                ArenaModels.FaceExpression.Yawning => ArenaModels.TravelerFaceYawning,
                _ => ArenaModels.TravelerFaceNormal
            };
            faceMaterial.mainTexture = tex;
            if (faceMaterial.HasProperty("_BaseMap")) faceMaterial.SetTexture("_BaseMap", tex);
        }

        internal void SetCinematicArmMode(CinematicArmMode mode)
        {
            if (cinematicArmMode == CinematicArmMode.TvReach)
            {
                CrouchBlend = 0f;
                RemoteGrip = 0f;
            }
            cinematicArmMode = mode;
            cinematicArmStarted = Time.time;
        }

        internal void ReachForIntroTv(Transform remote)
        {
            if (!TryGetCinematicArmPose(out tvRightStart, out tvLeftStart, out tvYawnStart))
            {
                tvRightStart = new Vector3(TravelerRig.RestWristX, TravelerRig.WristY, .055f);
                tvLeftStart = new Vector3(-TravelerRig.RestWristX, TravelerRig.WristY, .055f);
            }
            remoteRest = new Pose(remote.position, remote.rotation);
            tvStartFacing = transform.rotation;
            SetCinematicArmMode(CinematicArmMode.TvReach);
        }

        internal void UpdateRemote(Transform remote, Vector3 screen, float age)
        {
            float bend = PhonePhase(age, .46f, 1.15f) * (1f - PhonePhase(age, 1.28f, 1.95f));
            float putBack = PhonePhase(age, 2.35f, 3.01f) * (1f - PhonePhase(age, 3.12f, 3.72f));
            float raise = PhonePhase(age, 1.28f, 1.98f) * (1f - PhonePhase(age, 2.30f, 3.01f));
            CrouchBlend = .96f * (bend + putBack);
            Quaternion towardBed = Quaternion.Euler(0f, 220f, 0f);
            Quaternion towardTv = Quaternion.LookRotation(Vector3.ProjectOnPlane(screen - transform.position, Vector3.up));
            Quaternion turn = Quaternion.Slerp(tvStartFacing, towardBed, PhonePhase(age, .08f, .78f));
            FaceTravel(Quaternion.Slerp(turn, towardTv, raise + PhonePhase(age, 3.12f, 3.77f)) * Vector3.forward);

            // Carry one object from the mattress to the aim pose and back. Grip it from above.
            Vector3 aim = BodyVisual.TransformPoint(new Vector3(.24f, .115f, .513f));
            Vector3 arc = Vector3.up * (.115f * Mathf.Sin(Mathf.PI * raise));
            remote.SetPositionAndRotation(Vector3.Lerp(remoteRest.position, aim, raise) + arc,
                Quaternion.Slerp(remoteRest.rotation, Quaternion.LookRotation(screen - aim), raise));
            float close = PhonePhase(age, 1.07f, 1.25f) * (1f - PhonePhase(age, 3.02f, 3.20f));
            RemoteGrip = close;
            RemoteGripRotation = Quaternion.Inverse(BodyVisual.rotation) * remote.rotation * Quaternion.Euler(90f, 0f, 0f);
            tvWrist = BodyVisual.InverseTransformPoint(remote.position) + RemoteGripRotation * ArenaModels.PhoneGripWrist;
        }

        internal bool TryGetCinematicArmPose(out Vector3 rightHandLocal, out Vector3 leftHandLocal, out float yawn)
        {
            yawn = 0f;
            if (IsWakingUp)
            {
                rightHandLocal = wakeRig.RightHand;
                leftHandLocal = wakeRig.LeftHand;
                return true;
            }
            float age = Mathf.Max(0f, Time.time - cinematicArmStarted);
            if (cinematicArmMode == CinematicArmMode.TvReach)
            {
                float lower = PhonePhase(age, 0f, .59f);
                float reach = PhonePhase(age, .59f, 1.19f) * (1f - PhonePhase(age, 3.12f, 3.77f));
                yawn = tvYawnStart * (1f - lower);
                var rest = new Vector3(TravelerRig.RestWristX, TravelerRig.WristY, .055f);
                float high = Mathf.InverseLerp(.28f, .68f, tvRightStart.y);
                Vector3 ready = Arc(tvRightStart, rest, new Vector3(.11f + .19f * high, 0f, .22f), lower);
                rightHandLocal = Arc(ready, tvWrist, new Vector3(.07f, .16f, .04f), reach);
                leftHandLocal = Arc(tvLeftStart, new Vector3(-.216f, -.224f, .055f),
                    new Vector3(-.26f, 0f, .20f) * high, lower) + new Vector3(-.05f, -.11f, .18f) * CrouchBlend;
                return true;
            }
            if (cinematicArmMode != CinematicArmMode.YawnAndStretch)
            {
                rightHandLocal = leftHandLocal = default;
                return false;
            }
            float lift = Mathf.SmoothStep(0f, 1f, age / .48f);
            float up = Mathf.SmoothStep(0f, 1f, (age - 1.25f) / .65f);
            float down = Mathf.SmoothStep(0f, 1f, (age - 2.55f) / .65f);
            float arch = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(1.65f, 2.55f, age)) * .035f;
            yawn = lift * (1f - up);
            rightHandLocal = Wrist(1f, new Vector3(.062f, .377f, .170f));
            leftHandLocal = Wrist(-1f, new Vector3(-.290f, -.055f, .122f));
            return true;

            Vector3 Wrist(float side, Vector3 mouthOrHip)
            {
                Vector3 rest = new(side * TravelerRig.RestWristX, TravelerRig.WristY, .055f);
                Vector3 high = new(side * .36f, .743f + arch, .056f);
                // Sweep forward before folding the right forearm, then open both
                // arms out to the sides so neither wrist passes near its shoulder.
                if (up == 0f)
                    return Arc(rest, mouthOrHip, side > 0f ? new Vector3(.098f, 0f, .223f)
                        : new Vector3(-.035f, 0f, .04f), lift);
                if (down == 0f)
                    return Arc(mouthOrHip, high, new Vector3(side * .21f, 0f, .235f), up);
                return Arc(high, rest, new Vector3(side * .345f, 0f, .183f), down);
            }

            static Vector3 Arc(Vector3 from, Vector3 to, Vector3 offset, float t) =>
                Vector3.Lerp(from, to, t) + offset * (4f * t * (1f - t));
        }

        private Transform deskPhone;
        private Vector3 approachStart;
        private Quaternion approachFacing;

        internal void AnswerDeskPhone(Transform phone)
        {
            deskPhone = phone;
            approachStart = transform.position;
            approachFacing = transform.rotation;
            SetPhonePose(PhonePoseMode.DrawAndAnswer);
        }

        private void ApproachDesk()
        {
            float t = PhonePhase(PhonePoseAge, .27f, 1.08f);
            Vector3 end = deskPhone.position + new Vector3(-.53f, 0f, .27f);
            end.y = approachStart.y;
            Vector3 next = Vector3.Lerp(approachStart, end, t);
            Vector3 step = next - transform.position;
            transform.position = next;
            FaceTravel(Quaternion.Slerp(approachFacing, Quaternion.LookRotation(Vector3.right),
                PhonePhase(PhonePoseAge, .08f, .61f)) * Vector3.forward);
            bodyModel.sharedMesh = PhonePoseAge < 1.18f
                ? travelerRig.Advance(next, step, transform.eulerAngles.y, false, false, Time.deltaTime)
                : travelerRig.LookAtPhone(PhoneHeadRotation);
        }

        internal void SetPhonePose(PhonePoseMode mode)
        {
            if (mode != PhonePoseMode.DrawAndAnswer) deskPhone = null;
            lowerPhoneFromEar = mode == PhonePoseMode.LookAtScreen && HasAnsweredPhone;
            phonePoseMode = mode;
            phonePoseStarted = Time.time;
            if (mode == PhonePoseMode.None && phoneRenderer != null)
                phoneRenderer.enabled = false;
        }

        private float PhonePoseAge => Mathf.Max(0f, Time.time - phonePoseStarted);
        private float PhoneLookDuration => lowerPhoneFromEar ? .56f : .75f;
        private Quaternion PhoneHeadRotation
        {
            get
            {
                if (deskPhone != null)
                {
                    float tilt = PhonePhase(PhonePoseAge, 1.18f, 1.51f) * (1f - PhonePhase(PhonePoseAge, 1.73f, 2.38f));
                    return Quaternion.Euler(30f * tilt, 18f * tilt, 0f);
                }
                float look = PhonePhase(PhonePoseAge, PhoneLookDuration * .24f, PhoneLookDuration);
                return Quaternion.Euler(24f * look, 17f * look, 0f);
            }
        }

        internal bool TryGetPhoneHandPose(Vector3 restingWrist, out Vector3 wrist, out Pose phone, out float grip)
        {
            wrist = restingWrist;
            phone = Pose.identity;
            grip = 0f;
            if (phonePoseMode == PhonePoseMode.None)
                return false;

            float age = PhonePoseAge;
            if (phonePoseMode == PhonePoseMode.DrawAndAnswer)
            {
                Pose lifted = new(new Vector3(.234f, .093f, .205f),
                    Quaternion.LookRotation(new Vector3(-.9f, .28f, -.32f), Vector3.up));
                Pose desk = new(BodyVisual.InverseTransformPoint(deskPhone.position),
                    Quaternion.Inverse(BodyVisual.rotation) * deskPhone.rotation);
                if (age < PhoneDrawStart)
                {
                    float reach = PhonePhase(age, .94f, 1.60f);
                    grip = PhonePhase(age, 1.48f, PhoneDrawStart);
                    wrist = Vector3.Lerp(restingWrist, desk.position + desk.rotation * ArenaModels.PhoneGripWrist, reach)
                        + Vector3.up * (.12f * Mathf.Sin(Mathf.PI * reach));
                    phone = desk;
                    return true;
                }

                phone = age < PhoneLiftStart
                    ? MovePhone(desk, new Vector3(.24f, .05f, .43f), lifted,
                        PhonePhase(age, PhoneDrawStart, PhoneLiftStart))
                    : MovePhone(lifted, new Vector3(.242f, .336f, .155f), PhoneAtEar,
                        PhonePhase(age, PhoneLiftStart, PhoneAnswerTime));
            }
            else
            {
                float progress = PhonePhase(age, 0f, PhoneLookDuration);
                phone = lowerPhoneFromEar
                    ? MovePhone(PhoneAtEar, new Vector3(.23f, .32f, .28f), PhoneInView, progress)
                    : MovePhone(PhonePocket, new Vector3(.25f, .04f, .18f), PhoneInView, progress);
                grip = lowerPhoneFromEar ? 1f : PhonePhase(age, 0f, .16f);
                wrist = Vector3.Lerp(restingWrist, phone.position + phone.rotation * ArenaModels.PhoneGripWrist, grip);
                return true;
            }

            grip = 1f;
            wrist = phone.position + phone.rotation * ArenaModels.PhoneGripWrist;
            return true;
        }

        private static float PhonePhase(float age, float start, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, age));

        private static Pose MovePhone(Pose start, Vector3 through, Pose end, float t) =>
            new(Vector3.Lerp(Vector3.Lerp(start.position, through, t), Vector3.Lerp(through, end.position, t), t),
                Quaternion.Slerp(start.rotation, end.rotation, t));

        internal void UpdatePhoneVisual(Pose? phone)
        {
            if (phoneVisual == null || phoneRenderer == null) return;
            phoneRenderer.enabled = phone.HasValue && PhonePoseAge >=
                (phonePoseMode == PhonePoseMode.DrawAndAnswer ? PhoneDrawStart : lowerPhoneFromEar ? 0f : .16f);
            if (deskPhone != null && phoneRenderer.enabled && deskPhone.gameObject.activeSelf)
                deskPhone.gameObject.SetActive(false);
            if (phone.HasValue)
                phoneVisual.SetLocalPositionAndRotation(phone.Value.position, phone.Value.rotation);
        }

        private void SetBedShoesVisible(bool visible, Vector3 standPoint, Quaternion facing)
        {
            if (!visible)
            {
                if (bedShoesVisual != null) bedShoesVisual.SetActive(false);
                return;
            }
            if (bedShoesVisual == null && bodyModel != null)
            {
                bedShoesVisual = new GameObject("Taken-off shoes", typeof(MeshFilter), typeof(MeshRenderer));
                bedShoesVisual.GetComponent<MeshFilter>().sharedMesh = ArenaModels.TakenOffShoes;
                var mr = bedShoesVisual.GetComponent<MeshRenderer>();
                mr.sharedMaterial = bodyModel.GetComponent<MeshRenderer>()?.sharedMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (bedShoesVisual == null) return;
            bedShoesVisual.SetActive(true);
            bedShoesVisual.transform.SetPositionAndRotation(
                new Vector3(standPoint.x, standPoint.y - 1.0f, standPoint.z), facing);
        }

        internal void StartLyingInBed(ArenaDistrict.RestSpot spot)
        {
            ResetMovement();
            previousStandingPoint = spot.StandPoint;
            restStartPosition = spot.StandPoint;
            restStartRotation = Quaternion.LookRotation(spot.Forward);
            restExitPoint = spot.StandPoint;
            furniture = spot;
            restPhase = RestPhase.Resting;
            restProgress = 1f;
            bedLyingElapsed = 3.5f;
            FaceTravel(spot.Forward);
            transform.SetPositionAndRotation(spot.Position, Quaternion.LookRotation(spot.Forward));
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            UpdateBedPose(1f);
            SetBedShoesVisible(false, default, Quaternion.identity);
            SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
        }

        internal void BeginWakeUp()
        {
            if (!furniture.HasValue || !TryStandUp() || bodyModel == null) return;
            wakeRig ??= new ArenaModels.WakeUpRig();
            IsWakingUp = true;
            SetBedShoesVisible(false, default, Quaternion.identity);
            UpdateWakeUp(0f);
        }

        internal void UpdateWakeUp(float age, float scan = 0f)
        {
            if (!IsWakingUp) return;
            if (age >= ArenaModels.WakeUpRig.Duration)
            {
                FinishWakeUp();
                return;
            }
            wakeRig.Pose(transform, furniture.Value, age, scan);
            LieBlend = Mathf.Clamp01(-WakePitch / 90f);
            bodyModel.sharedMesh = wakeRig.Mesh;
        }

        internal void FinishWakeUp()
        {
            if (!furniture.HasValue || !TryStandUp()) return;
            furniture.Value.Blanket?.FoldDown(1f, 1f);
            CompleteStandUp();
            SyncFaceOverlay();
        }

        private void CompleteStandUp()
        {
            IsWakingUp = false;
            transform.SetPositionAndRotation(restExitPoint, Quaternion.LookRotation(TravelFacing));
            if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
            furniture = null;
            restPhase = RestPhase.None;
            restProgress = SitBlend = LieBlend = BedMountBlend = 0f;
            bedLyingElapsed = 0f;
            SetBedShoesVisible(false, default, Quaternion.identity);
        }

        internal void TryUseFurniture(ArenaDistrict.RestSpot spot)
        {
            if (IsResting || IsHiding || !IsGrounded || rollRemaining > 0f || !arena.IsPlayerSpaceFree(spot.Position)) return;
            previousStandingPoint = transform.position;
            restStartPosition = transform.position;
            restStartRotation = transform.rotation;
            restExitPoint = previousStandingPoint;
            FaceTravel(spot.Forward);
            furniture = spot;
            restPhase = RestPhase.Entering;
            restProgress = 0f;
            bedLyingElapsed = 0f;
            if (spot.Lying && (worn & Clothing.Shoes) != 0) SetBedShoesVisible(true, spot.StandPoint, Quaternion.LookRotation(spot.Forward));
            IsCrouching = false;
            IsSprinting = false;
            ArmSwing = 0f;
            rollRequested = jumpRequested = false;
            verticalSpeed = 0f;
            recoilRemaining = Vector3.zero;
        }

        internal bool TryStandUp()
        {
            if (!furniture.HasValue) return true;
            if (restPhase == RestPhase.Exiting) return true;
            Vector3 exit = previousStandingPoint;
            if (ArenaCover.Occupies(exit) || !arena.IsPlayerSpaceFree(exit))
            {
                exit = furniture.Value.StandPoint;
                if (ArenaCover.Occupies(exit) || !arena.IsPlayerSpaceFree(exit)) return false;
            }
            restExitPoint = exit;
            restPhase = RestPhase.Exiting;
            bedLyingElapsed = 0f;
            if (faceExpression == ArenaModels.FaceExpression.Sleeping)
                SetFaceExpression(ArenaModels.FaceExpression.Normal);
            return true;
        }

        private void UpdateRestTransition(float dt, Vector3 moveDirection)
        {
            if (IsWakingUp) return; // The opening beat owns the pose, including the initial sleep.
            if (restPhase == RestPhase.Resting && moveDirection.sqrMagnitude > .01f) TryStandUp();
            var spot = furniture.Value;
            if (restPhase == RestPhase.Entering)
            {
                float duration = spot.Lying ? LieTransitionDuration : SitTransitionDuration;
                restProgress = Mathf.Min(1f, restProgress + dt / duration);
                if (restProgress >= 1f) restPhase = RestPhase.Resting;
            }
            else if (restPhase == RestPhase.Resting && spot.Lying)
            {
                bedLyingElapsed += dt;
                if (bedLyingElapsed >= 3f && faceExpression == ArenaModels.FaceExpression.Normal)
                    SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
            }
            else if (restPhase == RestPhase.Exiting)
            {
                float duration = spot.Lying ? StandFromLieDuration : StandFromSitDuration;
                restProgress = Mathf.Max(0f, restProgress - dt / duration);
                if (restProgress <= 0f)
                {
                    spot.Blanket?.SetBlend(0f);
                    CompleteStandUp();
                    return;
                }
            }

            Vector3 standPos = restPhase == RestPhase.Exiting ? restExitPoint : restStartPosition;
            Quaternion targetRot = Quaternion.LookRotation(spot.Forward);
            if (!spot.Lying)
            {
                float t = Mathf.SmoothStep(0f, 1f, restProgress);
                SitBlend = t;
                LieBlend = 0f;
                BedMountBlend = 0f;
                Vector3 pos = Vector3.Lerp(standPos, spot.Position, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * .06f;
                Quaternion rot = restPhase == RestPhase.Exiting ? targetRot : Quaternion.Slerp(restStartRotation, targetRot, t);
                transform.SetPositionAndRotation(pos, rot);
                if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * 14f, 0f, 0f));
                if (bodyModel != null) bodyModel.sharedMesh = poses.SitPose(t);
            }
            else
            {
                // 3 articulated stages with zero bed clipping:
                // 1) Sit on bed edge facing outward (legs outside bed)
                // 2) Pivot & swing tucked knees up over the mattress
                // 3) Recline torso flat onto pillow and stretch legs along the blanket
                Quaternion edgeRot = Quaternion.LookRotation(spot.EdgeForward);
                if (restProgress <= .35f)
                {
                    spot.Blanket?.SetBlend(0f);
                    float s1 = Mathf.SmoothStep(0f, 1f, restProgress / .35f);
                    SitBlend = s1;
                    LieBlend = 0f;
                    BedMountBlend = 0f;
                    Vector3 pos = Vector3.Lerp(standPos, spot.EdgePosition, s1);
                    pos.y += Mathf.Sin(s1 * Mathf.PI) * .08f;
                    Quaternion rot = restPhase == RestPhase.Exiting ? edgeRot : Quaternion.Slerp(restStartRotation, edgeRot, s1);
                    transform.SetPositionAndRotation(pos, rot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(Mathf.Sin(s1 * Mathf.PI) * 10f, 0f, 0f));
                    if (bodyModel != null) bodyModel.sharedMesh = poses.SitPose(s1);
                }
                else if (restProgress <= .70f)
                {
                    float s2 = Mathf.SmoothStep(0f, 1f, (restProgress - .35f) / .35f);
                    SitBlend = 1f - s2;
                    BedMountBlend = s2;
                    Vector3 pos = Vector3.Lerp(spot.EdgePosition, spot.Position, s2);
                    pos.y += Mathf.Sin(s2 * Mathf.PI) * .08f;
                    Quaternion rot = Quaternion.Slerp(edgeRot, targetRot, s2);
                    transform.SetPositionAndRotation(pos, rot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    UpdateBedPose(s2 * .5f);
                }
                else
                {
                    float s3 = Mathf.SmoothStep(0f, 1f, (restProgress - .70f) / .30f);
                    SitBlend = 0f;
                    BedMountBlend = 1f - s3;
                    transform.SetPositionAndRotation(spot.Position, targetRot);
                    if (BodyVisual != null) BodyVisual.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    UpdateBedPose(.5f + s3 * .5f);
                }
            }
        }

        private void UpdateBedPose(float progress)
        {
            furniture?.Blanket?.SetBlend(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, .96f, progress)));
            if (bodyModel == null) return;
            bodyModel.sharedMesh = poses.BedPose(progress, out float recline);
            LieBlend = recline;
        }

        internal void SetArena(EncounterSession session)
        {
            arena = session;
            var renderers = GetComponentsInChildren<Renderer>(true);
            shadowCasters = new (Renderer, UnityEngine.Rendering.ShadowCastingMode)[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                shadowCasters[i] = (renderers[i], renderers[i].shadowCastingMode);
        }

        internal void SetIndoorShadows(bool indoors)
        {
            if (indoorShadows == indoors || shadowCasters == null) return;
            indoorShadows = indoors;
            foreach (var (renderer, mode) in shadowCasters)
                if (renderer != null)
                    renderer.shadowCastingMode = indoors ? UnityEngine.Rendering.ShadowCastingMode.Off : mode;
        }

        private Quaternion lobbyHead;

        private void LookAroundLobby(float time)
        {
            IsSprinting = false;
            rollRequested = jumpRequested = false;
            gaitTravel = Vector3.zero;
            ArmSwing = 0f;
            stanceRotation = Quaternion.identity;
            CrouchBlend = 0f;
            if (!arena.LookingAroundLobby || travelerRig == null)
            {
                lobbyHead = Quaternion.identity;
                if (bodyModel != null) bodyModel.sharedMesh = poses.Idle;
                return;
            }
            useStandingRig = true;
            if (time == 0f)
            {
                travelerRig.Reset(transform.position, transform.eulerAngles.y);
                BodyVisual.localPosition = Vector3.zero;
            }
            // Lead each glance with the head, then let the shoulders catch up.
            float Glance(float t) => -Phase(t, .10f, .62f) + 2f * Phase(t, .89f, 1.66f) - Phase(t, 1.93f, 2.32f);
            float gaze = Glance(time);
            lobbyHead = Quaternion.Euler(-3f * Mathf.Abs(gaze), 42f * gaze, -3f * gaze);
            bodyModel.sharedMesh = travelerRig.PoseUpperBody(Quaternion.Euler(0, 18f * Glance(time - .12f), 0), lobbyHead);
        }

        private void Update()
        {
            IsMoving = false;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            canTurnInPlace = false;
            useStandingRig = false;
            if (FallRecoveryRemaining > 0f)
            {
                FallRecoveryRemaining = Mathf.Max(0f, FallRecoveryRemaining - dt);
                if (FallRecoveryRemaining <= 0f) injurySpeed = 1f;
            }
            RollCooldownRemaining = Mathf.Max(0, RollCooldownRemaining - dt);
            rollVisualRemaining = Mathf.Max(0f, rollVisualRemaining - dt);
            if (arena != null && arena.IsLobbyScenePlaying)
            {
                LookAroundLobby(arena.LobbyLookTime);
                return;
            }
            Vector2 input = move.ReadValue<Vector2>();
            bool sprintTouchHeld = false;
            var screen = Touchscreen.current;
            if (screen != null)
            {
                bool found = false;
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    Vector2 position = touch.position.ReadValue();
                    Vector2 pressedAt = touch.startPosition.ReadValue();
                    int id = touch.touchId.ReadValue();
                    if (touch.press.wasPressedThisFrame && PrototypeGUI.SprintButton.Contains(PrototypeGUI.FromScreen(pressedAt)))
                        sprintTouchId = id;
                    if (id == sprintTouchId)
                    {
                        sprintTouchHeld = true;
                        continue;
                    }
                    if (touchId < 0 && touch.press.wasPressedThisFrame && pressedAt.x < Screen.width * .5f)
                    {
                        Vector2 point = PrototypeGUI.FromScreen(pressedAt);
                        if (!PrototypeGUI.MiniMap.Contains(point) && !(arena != null && arena.CoversInteractionControl(point)))
                        {
                            touchId = id;
                            origin = pressedAt;
                        }
                    }
                    if (id != touchId) continue;
                    found = true;
                    input = Vector2.ClampMagnitude((position - origin) / (Screen.dpi > 0 ? Screen.dpi * .4f : 100f), 1f);
                }
                if (!found) touchId = -1;
            }
            if (!sprintTouchHeld) sprintTouchId = -1;
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) sprintMouseHeld = false;
            else if (mouse.leftButton.wasPressedThisFrame)
                sprintMouseHeld = PrototypeGUI.SprintButton.Contains(PrototypeGUI.FromScreen(mouse.position.ReadValue()));

            Vector3 forward = followCamera != null ? followCamera.Heading
                : view == null ? Vector3.forward : Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = Vector3.ClampMagnitude(input.x * right + input.y * forward, 1f);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.xKey.wasPressedThisFrame) RequestRoll();
            if (keyboard != null && (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame))
                RequestJump();
            if (keyboard != null && keyboard.cKey.wasPressedThisFrame) ToggleCrouch();
            if (arena != null && arena.IsPlayerGrabbed)
            {
                ArmSwing = 0f;
                gaitTravel = Vector3.zero;
                useStandingRig = true;
                canTurnInPlace = true;
                float shake = Mathf.Sin(Time.time * 28f) * (2.5f + arena.StrugglePulse * 7f);
                stanceRotation = Quaternion.Euler(-7f - arena.StrugglePulse * 6f, shake, shake * .6f);
                return;
            }
            if (arena != null && arena.IsCinematicPlaying)
            {
                if (traversalDuration > 0f)
                {
                    traversalElapsed += dt;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(traversalElapsed / traversalDuration));
                    transform.position = Vector3.Lerp(traversalStart, traversalEnd, t);
                    if (traversalElapsed >= traversalDuration)
                    {
                        transform.position = traversalEnd;
                        traversalDuration = traversalElapsed = 0f;
                    }
                    return;
                }
                if (furniture.HasValue) UpdateRestTransition(dt, Vector3.zero);
                else if (bodyModel != null)
                {
                    if (cinematicArmMode == CinematicArmMode.TvReach)
                        bodyModel.sharedMesh = poses.CrouchPose(CrouchPoseBlend, 0f, ref walkPhase);
                    else if (deskPhone != null) ApproachDesk();
                    else bodyModel.sharedMesh = phonePoseMode == PhonePoseMode.LookAtScreen && travelerRig != null
                        ? travelerRig.LookAtPhone(PhoneHeadRotation)
                        : poses.Idle;
                    SyncFaceOverlay();
                }
                return;
            }
            if (IsClimbingLadder)
            {
                MoveOnLadder(input.y, dt);
                return;
            }
            if (ledgeActive)
            {
                if (arena.IsRunning) UpdateLedge(dt);
                return;
            }
            if (strikeWindow != null)
            {
                if (arena.IsRunning) UpdateWindowStrike(dt);
                return;
            }
            if (vaultElapsed >= 0f)
            {
                if (arena.IsRunning) UpdateVault(dt);
                return;
            }
            if (traversalDuration > 0f)
            {
                if (traversalDelay > 0f)
                {
                    traversalDelay = Mathf.Max(0f, traversalDelay - dt);
                    return;
                }
                Vector3 prevPos = transform.position;
                traversalElapsed += dt;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(traversalElapsed / traversalDuration));
                Vector3 pos = TraversalPosition(t);
                Vector3 travelDirection = Vector3.ProjectOnPlane(pos - prevPos, Vector3.up);
                if (travelDirection.sqrMagnitude > .00001f) FaceTravel(travelDirection);
                transform.position = pos;
                IsGrounded = true;
                if (!traversalIsElevator)
                {
                    useStandingRig = true;
                    gaitTravel = travelDirection;
                    if (travelerRig != null)
                        ArmSwing = Mathf.Sin(travelerRig.Phase * Mathf.PI * 2f) * .45f;
                }
                if (traversalElapsed >= traversalDuration)
                {
                    transform.position = traversalEnd;
                    traversalDuration = traversalElapsed = 0f;
                    traversalRoute = null;
                    climbingLadder = null;
                    traversalIsElevator = false;
                    IsGrounded = true;
                    ArmSwing = 0f;
                }
                return;
            }
            if (furniture.HasValue)
            {
                UpdateStamina(dt, false);
                UpdateRestTransition(dt, direction);
                return;
            }
            if (hideMode != HideMode.None)
            {
                UpdateStamina(dt, false);
                UpdateHideTransition(dt, direction);
                return;
            }
            if (jumpRequested)
            {
                jumpRequested = false;
                rollRequested = false;
                Vector3 heading = direction.sqrMagnitude > .01f ? direction.normalized : TravelFacing;
                if (TryHang(heading) || TryVaultLowObstacle(heading)) return;
                IsGrounded = false;
                verticalSpeed = JumpSpeed;
            }
            if (rollRequested)
            {
                rollRequested = false;
                rollDirection = direction.sqrMagnitude > .01f ? direction.normalized : TravelFacing;
                FaceTravel(rollDirection);
                rollRemaining = rollDuration;
                rollVisualRemaining = Mathf.Max(0f, rollDuration + RollRecoveryDuration - dt);
                RollCooldownRemaining = Mathf.Max(rollCooldown, rollDuration);
            }

            float rollingTime = Mathf.Min(dt, rollRemaining);
            if (rollingTime > 0)
            {
                rollRemaining -= rollingTime;
                moveLean = 0f;
                idleBlend = 0f;
                stanceRotation = Quaternion.identity;
                visualYaw = transform.eulerAngles.y;
            }
            else if (direction.sqrMagnitude > .01f
                && (followCamera == null || !followCamera.UsesFacing))
            {
                FaceTravel(direction);
            }
            else transform.forward = TravelFacing;

            bool sprintKeyHeld = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            bool wantsSprint = FallRecoveryRemaining <= 0f && (sprintKeyHeld || sprintTouchHeld || sprintMouseHeld);
            if (wantsSprint) IsCrouching = false;
            CrouchBlend = Mathf.MoveTowards(CrouchBlend, IsCrouching && IsGrounded && rollingTime <= 0f ? 1f : 0f,
                dt / CrouchTransitionDuration);
            IsSprinting = rollingTime <= 0 && !IsCrouching && !StaminaExhausted && direction.sqrMagnitude > .01f
                && wantsSprint;
            float moveSpeed = IsSprinting ? sprintSpeed : Mathf.Lerp(speed, CrouchSpeed, CrouchBlend) * injurySpeed;
            Vector3 recoilStep = Vector3.ClampMagnitude(recoilRemaining, RecoilSpeed * dt);
            recoilRemaining -= recoilStep;
            Vector3 displacement = rollDirection * (rollSpeed * rollingTime) + direction * (moveSpeed * (dt - rollingTime)) + recoilStep;
            Vector3 startPosition = transform.position;
            Vector3 nextPosition = startPosition;
            float rise = (verticalSpeed - Gravity * dt * .5f) * dt;
            verticalSpeed -= Gravity * dt;
            if (rise > 0) ApplyVerticalMove(ref nextPosition, rise);
            nextPosition = ArenaCover.Move(nextPosition, displacement, groundBounds, arena);
            if (rise <= 0f && IsGrounded)
            {
                arena?.FollowStreet(startPosition, ref nextPosition);
                // Stick smoothly to stairs and ramps when walking downward.
                if (nextPosition.y <= startPosition.y + .02f)
                {
                    float street = arena != null ? arena.StreetHeight(nextPosition) : groundBounds.max.y;
                    float steppedY = ArenaCover.MoveVertically(nextPosition, -.36f, street + 1f, out bool hitStep);
                    if (hitStep && nextPosition.y - steppedY <= .36f)
                        nextPosition.y = steppedY;
                }
            }
            if (rise <= 0)
            {
                bool wasInAir = !IsGrounded;
                float beforeFall = nextPosition.y;
                float landingSpeed = -verticalSpeed;
                ApplyVerticalMove(ref nextPosition, rise);
                // Count only free descent after stairs, scripted movement and collision clipping.
                fallDistance += Mathf.Max(0f, beforeFall - nextPosition.y);
                if (IsGrounded)
                {
                    if (wasInAir && landingSpeed > 4f) arena?.Audio?.PlayStep(BattleAudio.StepSound.Land);
                    if (fallDistance >= 3f) ApplyFallImpact(fallDistance);
                    fallDistance = 0f;
                    elevatorDamagePaid = 0;
                }
            }
            transform.position = nextPosition;
            Vector3 travel = Vector3.ProjectOnPlane(nextPosition - startPosition, Vector3.up);
            IsMoving = direction.sqrMagnitude > .01f && Vector3.Dot(travel, direction) > .001f;
            UpdateStamina(dt, IsSprinting && IsGrounded && Vector3.Dot(travel, direction.normalized) > .1f * dt);

            if (bodyModel != null)
            {
                float moved = travel.magnitude;
                float walked = rollingTime > 0 || direction.sqrMagnitude <= .01f ? 0f : moved;
                float hitAge = Time.time - hitStarted;
                bool posingRoll = rollVisualRemaining > 0f && IsGrounded;
                useStandingRig = IsGrounded && rollingTime <= 0f && CrouchBlend <= .01f
                    && hitAge >= ArenaModels.HitDuration;
                canTurnInPlace = moved <= .001f;
                gaitTravel = walked > .001f ? travel : Vector3.zero;
                if (!useStandingRig && !posingRoll)
                {
                    if (hitAge < ArenaModels.HitDuration)
                    {
                        hitMesh = poses.Hit(hitAge, out hitTilt);
                        bodyModel.sharedMesh = hitMesh;
                    }
                    else if (FallBlend > 0f && travelerRig != null)
                        bodyModel.sharedMesh = travelerRig.Fall(FallBlend, FallBrace);
                    else bodyModel.sharedMesh = !IsGrounded ? poses.Air
                        : CrouchPoseBlend > 0f ? poses.CrouchPose(CrouchPoseBlend, walked, ref walkPhase)
                        : poses.Idle;
                }
                bool onFoot = walked > .001f && IsGrounded && hitAge >= ArenaModels.HitDuration;
                float stepAngle = (useStandingRig ? travelerRig.Phase : walkPhase) * Mathf.PI * 2f;
                float armTarget = onFoot
                    ? (CrouchBlend >= .5f ? Mathf.Sin(stepAngle) * .085f
                        : Mathf.Cos(stepAngle) * (IsSprinting ? .28f : .185f))
                    : 0f;
                ArmSwing = Mathf.MoveTowards(ArmSwing, armTarget, dt * (IsSprinting ? 5f : 3.6f));
                if (rollingTime <= 0f && !posingRoll && BodyVisual != null)
                {
                    float targetLean = onFoot ? (IsSprinting ? 16f : CrouchBlend >= .5f ? 2f : 2.2f) : 0f;
                    moveLean = Mathf.MoveTowards(moveLean, targetLean, dt * 45f);
                    float sway = onFoot ? Mathf.Sin(stepAngle) * (IsSprinting ? 1.5f : 1.0f) : 0f;
                    float breathingTarget = IsGrounded && !onFoot && hitAge >= ArenaModels.HitDuration ? 1f : 0f;
                    idleBlend = Mathf.MoveTowards(idleBlend, breathingTarget, dt * 4f);
                    float breath = Mathf.Sin(Time.time * (2f * Mathf.PI / 3.6f)) * idleBlend;
                    stanceRotation = Quaternion.Euler(moveLean + breath * .8f, 0f, sway);
                    // Keep the bottom of the breathing cycle within the 4 mm sole gap,
                    // allowing for the heel dipping as the torso rocks back.
                    BodyVisual.localPosition = Vector3.up * (breath * .005f + idleBlend * .0022f);
                }
            }
        }

        private void UpdateStamina(float dt, bool sprinting)
        {
            if (sprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - SprintCostPerSecond * dt);
                StaminaExhausted = Stamina <= 0f;
                staminaRecoveryRemaining = StaminaRecoveryDelay;
                return;
            }
            float recoveryTime = Mathf.Max(0f, dt - staminaRecoveryRemaining);
            staminaRecoveryRemaining = Mathf.Max(0f, staminaRecoveryRemaining - dt);
            Stamina = Mathf.Min(MaxStamina, Stamina + StaminaRecoveryPerSecond * recoveryTime);
            if (Stamina >= SprintRecoveryThreshold) StaminaExhausted = false;
        }

        private void LateUpdate()
        {
            if (BodyVisual == null || Time.deltaTime <= 0f) return;
            float yaw = transform.eulerAngles.y;
            if (IsResting || IsHiding)
            {
                RollTuck = 0f;
                visualYaw = yaw;
                travelerRig?.Reset(transform.position, yaw);
                SyncFaceOverlay();
                return;
            }
            if (IsRolling && travelerRig != null)
            {
                PoseShoulderRoll(yaw);
                SyncFaceOverlay();
                return;
            }
            RollTuck = 0f;

            if (IsClimbingLadder && travelerRig != null)
            {
                visualYaw = yaw;
                BodyVisual.localRotation = Quaternion.identity;
                bodyModel.sharedMesh = travelerRig.Climb(LadderContact(-.10f, -.78f, .25f, .15f),
                    LadderContact(.10f, -.78f, -.25f, .15f), LadderContactWeight);
                SyncFaceOverlay();
                return;
            }
            if (IsUsingObstacle)
            {
                visualYaw = yaw;
                if (ledgeActive && travelerRig != null)
                {
                    float lift = Phase(ledgeTime, 0f, .28f);
                    float lower = Phase(ledgeTime, .72f, HangDuration);
                    float clearance = Vector3.Dot(ledgeEnd - ledgeHold, ledgeOut);
                    BodyVisual.localPosition = Vector3.forward * ((clearance - .41f) * lower)
                        - Vector3.up * (.09f * lift * (1f - lower));
                    BodyVisual.localRotation = Quaternion.Euler(29f * lift * (1f - lower), 0f, 0f);
                    bodyModel.sharedMesh = travelerRig.Vault(lift * (1f - .87f * lower), Phase(ledgeTime, .3f, .7f));
                    SyncFaceOverlay();
                    return;
                }
                float tuck = VaultTuck;
                if (IsStrikingWindow && bareStrike && travelerRig != null)
                {
                    float punch = Phase(strikeElapsed, .17f, WindowImpactTime) * (1f - Phase(strikeElapsed, .29f, .43f));
                    float recoil = Phase(strikeElapsed, .28f, .39f) * (1f - Phase(strikeElapsed, .39f, .57f));
                    useStandingRig = true;
                    BodyVisual.localRotation = Quaternion.identity;
                    Quaternion turn = Quaternion.Euler(23f * punch - 11f * recoil + 18f * HandPain,
                        17f * Phase(strikeElapsed, 0f, .16f) * (1f - Phase(strikeElapsed, .16f, .27f)) - 26f * punch, -6f * HandPain);
                    bodyModel.sharedMesh = travelerRig.PoseUpperBody(turn, Quaternion.identity);
                    SyncFaceOverlay();
                    return;
                }
                else BodyVisual.localRotation = Quaternion.Euler(strikeWindow != null ? 4f : Mathf.Lerp(8f, 44f, tuck), 0f, 0f);
                if (bodyModel != null && travelerRig != null)
                {
                    if (vaultElapsed >= 0f) bodyModel.sharedMesh = travelerRig.Vault(tuck, Phase(vaultElapsed, .27f, .47f));
                    else bodyModel.sharedMesh = poses.Idle;
                }
                SyncFaceOverlay();
                return;
            }

            float fall = FallBlend;
            if (fall > 0f && travelerRig != null && HitReaction <= 0f)
            {
                visualYaw = yaw;
                BodyVisual.localRotation = Quaternion.Euler(9f * fall + 7f * FallBrace, 0f, -4f * fall + 6f * FallBrace);
                SyncFaceOverlay();
                return;
            }

            float weight = 1f - Mathf.Exp(-13f * Time.deltaTime);
            visualYaw = Mathf.LerpAngle(visualYaw, yaw, weight);
            float localYaw = Mathf.DeltaAngle(yaw, visualYaw);
            Quaternion swing = arena != null && arena.Weapons != null ? arena.Weapons.ClubTorsoRotation : Quaternion.identity;
            BodyVisual.localRotation = Quaternion.Euler(0f, localYaw, 0f) * stanceRotation * swing;
            if (travelerRig == null || (arena != null && arena.IsLobbyScenePlaying))
            {
                SyncFaceOverlay();
                return;
            }

            float renderedYaw = yaw + localYaw;
            if (!useStandingRig)
            {
                travelerRig.Reset(transform.position, renderedYaw);
                SyncFaceOverlay();
                return;
            }
            Vector3 rigRoot = transform.position;
            var stairs = arena != null ? arena.StairAt(rigRoot) : null;
            if (stairs != null)
            {
                // Only lower the rendered body. Movement and combat use the capsule.
                rigRoot.y = stairs.FloorY(rigRoot.z, gaitTravel.sqrMagnitude > .000001f) + 1f;
                BodyVisual.localPosition = Vector3.up * (rigRoot.y - transform.position.y);
            }
            Mesh pose = travelerRig.Advance(rigRoot, gaitTravel, renderedYaw, IsSprinting,
                canTurnInPlace, Time.deltaTime, stairs);
            if (bodyModel.sharedMesh != pose) bodyModel.sharedMesh = pose;
            SyncFaceOverlay();
            if (avatarRig != null && avatarRig.IsValid)
            {
                float planarSpeed = Time.deltaTime > 0f ? gaitTravel.magnitude / Time.deltaTime : 0f;
                avatarRig.SyncState(planarSpeed, IsSprinting, IsCrouching || IsHiding, IsGrounded, IsRolling, IsResting,
                    faceExpression == ArenaModels.FaceExpression.Surprised);
            }
            if (travelerRig.FootPlanted)
                arena?.Audio?.PlayStep(IsSprinting ? BattleAudio.StepSound.Run : BattleAudio.StepSound.Walk);
        }

        private void SyncFaceOverlay()
        {
            if (faceOverlay == null || faceRenderer == null) return;
            bool hiddenByAvatar = avatarRig != null && avatarRig.IsValid;
            bool firstPerson = followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson
                && (arena == null || !arena.IsCinematicPlaying);
            bool show = !hiddenByAvatar && !firstPerson;
            faceRenderer.enabled = show;
            if (!show) return;

            if (HitTilt != Quaternion.identity)
            {
                faceOverlay.SetLocalPositionAndRotation(TiltPoint(Vector3.zero, hitTilt), hitTilt);
                return;
            }
            Vector3 hip = TravelerRig.Pivot;
            Vector3 offset = RestTorsoOffset;
            Quaternion rot = Quaternion.identity;
            if (IsWakingUp)
            {
                rot = Quaternion.Euler(WakePitch, 0f, 0f);
            }
            else if (LieBlend > .001f)
            {
                rot = Quaternion.Euler(-90f * LieBlend, 0f, 0f);
            }
            else if (WallCoverBlend > .001f)
            {
                rot = Quaternion.Euler(-7f * WallCoverBlend, 0f, 0f);
                offset = new Vector3(0f, -.16f, -.08f) * WallCoverBlend;
            }
            else if (ShrubHideBlend > .001f)
            {
                bool prone = ShrubHideBlend >= .5f;
                rot = Quaternion.Euler(prone ? 82f : 22f, 0f, 0f);
                offset = prone ? TravelerRig.ProneOffset : new Vector3(0f, -.24f, .04f);
            }
            else if (CrouchPoseBlend > .001f)
            {
                rot = Quaternion.Euler(ArenaModels.CrouchTorsoPitch * CrouchPoseBlend, 0f, 0f);
                offset = ArenaModels.CrouchTorsoOffset * CrouchPoseBlend;
            }
            else if (RollTuck > .001f)
            {
                rot = Quaternion.Euler(TravelerRig.RollTorsoPitch * RollTuck, 0f, 0f);
                offset = Vector3.down * (.075f * RollTuck);
            }
            else if (useStandingRig)
            {
                Pose gait = RunTorso;
                rot = gait.rotation;
                offset = gait.position;
            }
            Quaternion head = phonePoseMode != PhonePoseMode.None && travelerRig != null
                && bodyModel.sharedMesh == travelerRig.Mesh ? PhoneHeadRotation : Quaternion.identity;
            if (IsWakingUp) head = wakeRig.Head;
            if (arena != null && arena.IsLobbyScenePlaying) head = lobbyHead;
            Vector3 headOffset = TravelerRig.PhoneHeadPivot - head * TravelerRig.PhoneHeadPivot;
            if (RollTuck > 0f)
            {
                Pose folded = TravelerRig.RollHead(RollTuck);
                head = folded.rotation;
                headOffset = folded.position;
            }
            faceOverlay.SetLocalPositionAndRotation(hip + offset + rot * (headOffset - hip), rot * head);
        }

        private void PoseShoulderRoll(float yaw)
        {
            float progress = RollProgress;
            float entry = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .24f, progress));
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .72f, progress));
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .96f, progress));
            RollTuck = entry * (1f - rise);
            float rollYaw = Mathf.Atan2(rollDirection.x, rollDirection.z) * Mathf.Rad2Deg;
            float shoulder = Mathf.Sin(turn * Mathf.PI);
            float angle = 62f * entry + 251f * turn + 47f * rise;
            Quaternion travel = Quaternion.Euler(0f, Mathf.DeltaAngle(yaw, rollYaw) * (1f - rise), 0f);
            Quaternion rotation = travel * Quaternion.AngleAxis(angle, Vector3.right)
                * Quaternion.Euler(0f, -23f * shoulder, -40f * shoulder);
            travelerRig.Reset(transform.position, yaw);
            bodyModel.sharedMesh = travelerRig.Roll(RollTuck, rotation, out float height);
            Vector3 shift = travel * new Vector3(.06f * shoulder, 0f, .13f * entry * (1f - turn));
            BodyVisual.SetLocalPositionAndRotation(shift + Vector3.up * height, rotation);
            visualYaw = yaw;
        }

        private void ApplyFallImpact(float distance)
        {
            if (arena == null || !arena.IsRunning || health == null || health.IsDead) return;
            float severity = Mathf.InverseLerp(3f, 13f, distance);
            int damage = Mathf.Max(0, Mathf.RoundToInt(15f + (distance - 3f) * 7f) - elevatorDamagePaid);
            if (damage > 0) health.TakeFallDamage(damage);
            if (health.IsDead) return;

            IsSprinting = false;
            injurySpeed = Mathf.Min(injurySpeed, Mathf.Lerp(.6f, .35f, severity));
            FallRecoveryRemaining = Mathf.Max(FallRecoveryRemaining, Mathf.Lerp(3f, 8f, severity));
            arena.ShowInteractionTooltip($"낙하 피해 {damage} · {FallRecoveryRemaining:F1}초간 이동 둔화");
        }

        private void ApplyVerticalMove(ref Vector3 position, float displacement)
        {
            float street = arena != null ? arena.StreetHeight(position) : groundBounds.max.y;
            float height = ArenaCover.MoveVertically(position, displacement, street + 1f, out bool blocked);
            position.y = arena != null && height != position.y ? arena.LimitPlayerHeight(position, height) : height;
            blocked |= position.y != height;
            IsGrounded = displacement <= 0 && blocked;
            if (blocked) verticalSpeed = 0;
        }

        private Vector3 TraversalPosition(float progress)
        {
            if (traversalRoute == null) return Vector3.Lerp(traversalStart, traversalEnd, progress);
            float remaining = traversalRouteLength * progress;
            Vector3 from = traversalStart;
            foreach (Vector3 to in traversalRoute)
            {
                float length = Vector3.Distance(from, to);
                if (remaining < length) return Vector3.Lerp(from, to, remaining / length);
                remaining -= length;
                from = to;
            }
            return traversalEnd;
        }

        private void OnGUI()
        {
            if (touchId < 0 || Time.timeScale <= 0f) return;
            using (new PrototypeGUI(true))
            {
                Vector2 point = PrototypeGUI.FromScreen(origin);
                point.x = Mathf.Clamp(point.x, 35, PrototypeGUI.Width - 35);
                point.y = Mathf.Clamp(point.y, 35, PrototypeGUI.Height - 35);
                PrototypeGUI.Control(new Rect(point.x - 35, point.y - 35, 70, 70), "이동", shortcut: "WASD / ↑↓←→");
            }
        }
    }
}

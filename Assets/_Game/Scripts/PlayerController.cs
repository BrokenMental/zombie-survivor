using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float speed = 4f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float rollSpeed = 18f;
        [SerializeField] private float rollDuration = .25f;
        [SerializeField] private float rollCooldown = .9f;
        private const float JumpSpeed = 7f;
        private const float Gravity = 18f;
        private const float SitTransitionDuration = .38f;
        private const float LieTransitionDuration = .58f;
        private const float StandFromSitDuration = .32f;
        private const float StandFromLieDuration = .48f;
        private const float ReachDuration = .30f;
        private const float RecoilSpeed = 5.5f;
        private const float MaxRecoilQueued = .85f;
        private enum RestPhase { None, Entering, Resting, Exiting }
        public Transform BodyVisual;
        private InputAction move;
        private Transform view;
        private FollowCamera followCamera;
        private EncounterSession arena;
        private Bounds groundBounds;
        private MeshFilter bodyModel;
        internal TravelerArms Arms { get; private set; }
        private Health health;
        private float hitStarted = float.NegativeInfinity;
        private float walkPhase;
        private Vector2 origin;
        private int touchId = -1;
        private int sprintTouchId = -1;
        private bool sprintMouseHeld;
        private Vector3 rollDirection;
        private float rollRemaining;
        private bool rollRequested;
        private bool jumpRequested;
        private float verticalSpeed;
        private ArenaDistrict.RestSpot? furniture;
        private RestPhase restPhase;
        private float restProgress;
        private Vector3 previousStandingPoint;
        private Vector3 restStartPosition;
        private Vector3 restExitPoint;
        private Quaternion restStartRotation;
        private Vector3 reachTarget;
        private float reachStarted = float.NegativeInfinity;
        private Vector3 recoilRemaining;
        public bool IsResting => furniture.HasValue;
        internal bool IsLyingDown => furniture.HasValue && furniture.Value.Lying && restProgress >= .45f;
        public bool IsRestTransitioning => restPhase == RestPhase.Entering || restPhase == RestPhase.Exiting;
        internal float SitBlend { get; private set; }
        internal float LieBlend { get; private set; }
        internal MeshFilter UsedFurniture => furniture?.Furniture;
        internal float ArmSwing { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSprinting { get; private set; }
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
            groundBounds = new Bounds(Vector3.zero, new Vector3(EncounterSession.ArenaHalfSize * 2, 0, EncounterSession.ArenaHalfSize * 2));
            if (BodyVisual != null && BodyVisual.TryGetComponent(out bodyModel))
            {
                bodyModel.sharedMesh = ArenaModels.Survivor;
                if (BodyVisual.TryGetComponent<MeshRenderer>(out var body))
                    Arms = new TravelerArms(BodyVisual, body.sharedMaterial);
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
            Arms?.Dispose();
            move.Dispose();
        }

        private void ShowHitReaction()
        {
            hitStarted = Time.time;
            if (IsResting) TryStandUp();
        }

        public void ResetMovement()
        {
            touchId = -1;
            sprintTouchId = -1;
            sprintMouseHeld = false;
            IsSprinting = false;
            rollRequested = false;
            jumpRequested = false;
            verticalSpeed = 0;
            IsGrounded = true;
            rollRemaining = 0;
            RollCooldownRemaining = 0;
            walkPhase = 0;
            ArmSwing = 0f;
            furniture = null;
            restPhase = RestPhase.None;
            restProgress = 0f;
            SitBlend = 0f;
            LieBlend = 0f;
            reachStarted = float.NegativeInfinity;
            recoilRemaining = Vector3.zero;
            hitStarted = float.NegativeInfinity;
            if (BodyVisual != null) BodyVisual.localRotation = Quaternion.identity;
            if (bodyModel != null) bodyModel.sharedMesh = ArenaModels.Survivor;
        }

        public void RequestRoll()
        {
            if (IsResting && !TryStandUp()) return;
            if (isActiveAndEnabled && IsGrounded && rollRemaining <= 0 && RollCooldownRemaining <= 0)
                rollRequested = true;
        }

        public void RequestJump()
        {
            if (IsResting && !TryStandUp()) return;
            if (isActiveAndEnabled && IsGrounded && rollRemaining <= 0) jumpRequested = true;
        }

        internal void FaceTravel(Vector3 direction)
        {
            TravelFacing = direction.normalized;
            if (!IsResting) transform.forward = TravelFacing;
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

        internal void TryUseFurniture(ArenaDistrict.RestSpot spot)
        {
            if (IsResting || !IsGrounded || rollRemaining > 0f || !arena.IsPlayerSpaceFree(spot.Position)) return;
            previousStandingPoint = transform.position;
            restStartPosition = transform.position;
            restStartRotation = transform.rotation;
            restExitPoint = previousStandingPoint;
            FaceTravel(spot.Forward);
            furniture = spot;
            restPhase = RestPhase.Entering;
            restProgress = 0f;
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
            return true;
        }

        private void UpdateRestTransition(float dt, Vector3 moveDirection)
        {
            if (restPhase == RestPhase.Resting && moveDirection.sqrMagnitude > .01f) TryStandUp();
            var spot = furniture.Value;
            if (restPhase == RestPhase.Entering)
            {
                float duration = spot.Lying ? LieTransitionDuration : SitTransitionDuration;
                restProgress = Mathf.Min(1f, restProgress + dt / duration);
                if (restProgress >= 1f) restPhase = RestPhase.Resting;
            }
            else if (restPhase == RestPhase.Exiting)
            {
                float duration = spot.Lying ? StandFromLieDuration : StandFromSitDuration;
                restProgress = Mathf.Max(0f, restProgress - dt / duration);
                if (restProgress <= 0f)
                {
                    transform.SetPositionAndRotation(restExitPoint, Quaternion.LookRotation(TravelFacing));
                    if (BodyVisual != null) BodyVisual.localRotation = Quaternion.identity;
                    if (bodyModel != null) bodyModel.sharedMesh = ArenaModels.Survivor;
                    furniture = null;
                    restPhase = RestPhase.None;
                    SitBlend = 0f;
                    LieBlend = 0f;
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
                Vector3 pos = Vector3.Lerp(standPos, spot.Position, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * .06f;
                Quaternion rot = restPhase == RestPhase.Exiting ? targetRot : Quaternion.Slerp(restStartRotation, targetRot, t);
                transform.SetPositionAndRotation(pos, rot);
                if (BodyVisual != null) BodyVisual.localRotation = Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * 14f, 0f, 0f);
                if (bodyModel != null) bodyModel.sharedMesh = ArenaModels.SurvivorSitPose(t);
            }
            else
            {
                float s1 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(restProgress / .45f));
                float s2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((restProgress - .45f) / .55f));
                SitBlend = s1 * (1f - s2);
                LieBlend = s2;
                Vector3 sitPos = Vector3.Lerp(standPos, spot.Position, .78f) + Vector3.up * .08f;
                Vector3 pos = restProgress <= .45f ? Vector3.Lerp(standPos, sitPos, s1) : Vector3.Lerp(sitPos, spot.Position, s2);
                Quaternion rot = restPhase == RestPhase.Exiting ? targetRot : Quaternion.Slerp(restStartRotation, targetRot, s1);
                transform.SetPositionAndRotation(pos, rot);
                if (BodyVisual != null)
                {
                    float pitch = restProgress <= .45f ? Mathf.Sin(s1 * Mathf.PI) * 10f : -90f * s2;
                    BodyVisual.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
                if (bodyModel != null)
                    bodyModel.sharedMesh = s2 > .35f ? ArenaModels.SurvivorLying : ArenaModels.SurvivorSitPose(s1);
            }
        }

        internal void SetArena(EncounterSession session)
        {
            arena = session;
            groundBounds = session.GroundBounds;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            RollCooldownRemaining = Mathf.Max(0, RollCooldownRemaining - dt);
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
                    { touchId = id; origin = pressedAt; }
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
            if (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
                RequestRoll();
            if (keyboard != null && keyboard.xKey.wasPressedThisFrame) RequestJump();
            if (furniture.HasValue)
            {
                UpdateRestTransition(dt, direction);
                return;
            }
            if (jumpRequested)
            {
                jumpRequested = false;
                rollRequested = false;
                IsGrounded = false;
                verticalSpeed = JumpSpeed;
            }
            if (rollRequested)
            {
                rollRequested = false;
                rollDirection = direction.sqrMagnitude > .01f ? direction.normalized : TravelFacing;
                FaceTravel(rollDirection);
                rollRemaining = rollDuration;
                RollCooldownRemaining = Mathf.Max(rollCooldown, rollDuration);
            }

            float rollingTime = Mathf.Min(dt, rollRemaining);
            if (rollingTime > 0)
            {
                rollRemaining -= rollingTime;
                if (BodyVisual != null)
                    BodyVisual.localRotation = Quaternion.AngleAxis(360f * (1f - rollRemaining / rollDuration), Vector3.right);
            }
            else if (direction.sqrMagnitude > .01f
                && (followCamera == null || !followCamera.UsesFacing))
            {
                FaceTravel(direction);
            }
            else transform.forward = TravelFacing;

            bool sprintKeyHeld = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
            IsSprinting = rollingTime <= 0 && direction.sqrMagnitude > .01f && (sprintKeyHeld || sprintTouchHeld || sprintMouseHeld);
            float moveSpeed = IsSprinting ? sprintSpeed : speed;
            Vector3 recoilStep = Vector3.ClampMagnitude(recoilRemaining, RecoilSpeed * dt);
            recoilRemaining -= recoilStep;
            Vector3 displacement = rollDirection * (rollSpeed * rollingTime) + direction * (moveSpeed * (dt - rollingTime)) + recoilStep;
            Vector3 startPosition = transform.position;
            Vector3 nextPosition = startPosition;
            float rise = (verticalSpeed - Gravity * dt * .5f) * dt;
            verticalSpeed -= Gravity * dt;
            if (rise > 0) ApplyVerticalMove(ref nextPosition, rise);
            nextPosition = ArenaCover.Move(nextPosition, displacement, groundBounds, arena);
            if (rise <= 0) ApplyVerticalMove(ref nextPosition, rise);
            transform.position = nextPosition;

            if (bodyModel != null)
            {
                float walked = rollingTime > 0 || direction.sqrMagnitude <= .01f
                    ? 0 : Vector3.ProjectOnPlane(nextPosition - startPosition, Vector3.up).magnitude;
                float hitAge = Time.time - hitStarted;
                Mesh pose = hitAge < ArenaModels.HitDuration
                    ? ArenaModels.SurvivorHitPose(hitAge)
                    : IsGrounded ? ArenaModels.SurvivorPose(walked, ref walkPhase) : ArenaModels.SurvivorAir;
                ArmSwing = walked > .001f && IsGrounded ? Mathf.Sin(walkPhase * Mathf.PI * 2f) * .18f : 0f;
                if (bodyModel.sharedMesh != pose) bodyModel.sharedMesh = pose;
            }
        }

        private void ApplyVerticalMove(ref Vector3 position, float displacement)
        {
            float height = ArenaCover.MoveVertically(position, displacement, groundBounds.max.y + 1, out bool blocked);
            position.y = arena != null && height != position.y ? arena.LimitPlayerHeight(position, height) : height;
            blocked |= position.y != height;
            IsGrounded = displacement <= 0 && blocked;
            if (blocked) verticalSpeed = 0;
        }

        private void OnGUI()
        {
            if (touchId < 0 || Time.timeScale <= 0f) return;
            using (new PrototypeGUI(true))
            {
                Vector2 point = PrototypeGUI.FromScreen(origin);
                point.x = Mathf.Clamp(point.x, 35, PrototypeGUI.Width - 35);
                point.y = Mathf.Clamp(point.y, 35, PrototypeGUI.Height - 35);
                PrototypeGUI.Control(new Rect(point.x - 35, point.y - 35, 70, 70), "Move");
            }
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float speed = 6f;
        [SerializeField] private float rollSpeed = 18f;
        [SerializeField] private float rollDuration = .25f;
        [SerializeField] private float rollCooldown = .9f;
        public Transform BodyVisual;
        private InputAction move;
        private Transform view;
        private FollowCamera followCamera;
        private Bounds groundBounds;
        private MeshFilter bodyModel;
        private float walkPhase;
        private Vector2 origin;
        private int touchId = -1;
        private Vector3 rollDirection;
        private float rollRemaining;
        private bool rollRequested;
        public float RollCooldownRemaining { get; private set; }
        public Vector3 TravelFacing { get; private set; } = Vector3.forward;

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
                bodyModel.sharedMesh = ArenaModels.Survivor;
        }

        private void OnEnable() => move.Enable();
        private void OnDisable()
        {
            move.Disable();
            ResetMovement();
        }
        private void OnDestroy() => move.Dispose();

        public void ResetMovement()
        {
            touchId = -1;
            rollRequested = false;
            rollRemaining = 0;
            RollCooldownRemaining = 0;
            walkPhase = 0;
            if (BodyVisual != null) BodyVisual.localRotation = Quaternion.identity;
            if (bodyModel != null) bodyModel.sharedMesh = ArenaModels.Survivor;
        }

        public void RequestRoll()
        {
            if (isActiveAndEnabled && rollRemaining <= 0 && RollCooldownRemaining <= 0)
                rollRequested = true;
        }

        internal void FaceTravel(Vector3 direction)
        {
            TravelFacing = direction.normalized;
            transform.forward = TravelFacing;
        }

        internal void SetGroundBounds(Bounds bounds) => groundBounds = bounds;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            RollCooldownRemaining = Mathf.Max(0, RollCooldownRemaining - dt);
            Vector2 input = move.ReadValue<Vector2>();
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
                    if (touchId < 0 && touch.press.wasPressedThisFrame && pressedAt.x < Screen.width * .5f)
                    { touchId = id; origin = pressedAt; }
                    if (id != touchId) continue;
                    found = true;
                    input = Vector2.ClampMagnitude((position - origin) / (Screen.dpi > 0 ? Screen.dpi * .4f : 100f), 1f);
                }
                if (!found) touchId = -1;
            }

            Vector3 forward = followCamera != null ? followCamera.Heading
                : view == null ? Vector3.forward : Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = Vector3.ClampMagnitude(input.x * right + input.y * forward, 1f);
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
                RequestRoll();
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
                && (followCamera == null || followCamera.Mode == FollowCamera.CameraMode.Orbit))
            {
                FaceTravel(direction);
            }
            else transform.forward = TravelFacing;

            Vector3 displacement = rollDirection * (rollSpeed * rollingTime) + direction * (speed * (dt - rollingTime));
            Vector3 startPosition = transform.position;
            transform.position = ArenaCover.Move(startPosition, displacement, groundBounds);
            if (bodyModel != null)
            {
                float walked = rollingTime > 0 ? 0 : Vector3.Distance(startPosition, transform.position);
                Mesh pose = ArenaModels.SurvivorPose(walked, ref walkPhase);
                if (bodyModel.sharedMesh != pose) bodyModel.sharedMesh = pose;
            }
        }

        private void OnGUI()
        {
            using (new PrototypeGUI(true))
            {
                GUI.Label(new Rect(16, 16, 448, 32), "Move: WASD | Look: Q/E or right drag");
                if (touchId >= 0)
                {
                    Vector2 point = PrototypeGUI.FromScreen(origin);
                    point.x = Mathf.Clamp(point.x, 35, PrototypeGUI.Width - 35);
                    point.y = Mathf.Clamp(point.y, 35, PrototypeGUI.Height - 35);
                    GUI.Box(new Rect(point.x - 35, point.y - 35, 70, 70), "Move");
                }
            }
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-20)]
    public sealed class FollowCamera : MonoBehaviour
    {
        public enum CameraMode { Orbit, FollowFacing, Overview, FirstPerson }

        public Transform target;
        public const float FieldOfView = 60f;
        private const string ModePreference = "CameraMode";
        private const float DefaultPitch = 16f;
        private const float BoomLength = 4.8f;
        public const float OverviewPitch = 24f;
        private const float OverviewYawOffset = 32f;
        private const float OverviewDistance = 61f;
        private PlayerController player;
        private Renderer bodyRenderer;
        private Vector3 focus;
        private Vector3 velocity;
        private float yaw;
        private float yawVelocity;
        private float doorwayBlend;
        private Renderer hiddenPanel;
        private float pitch = DefaultPitch;
        private int lookTouch = -1;
        private bool wasFacingLocked;
        private bool cinematicActive;
        private Vector3 cinematicPosition;
        private Vector3 cinematicLookAt;
        private float cinematicFieldOfView;
        private Vector2 lastLookPosition;
        public CameraMode Mode { get; private set; }
        public bool UsesFacing => Mode == CameraMode.FollowFacing || Mode == CameraMode.FirstPerson;
        public Vector3 Heading => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        internal EncounterSession Session { get; set; }

        private void Awake()
        {
            int saved = PlayerPrefs.GetInt(ModePreference);
            Mode = saved >= 0 && saved <= (int)CameraMode.FirstPerson ? (CameraMode)saved : CameraMode.Orbit;
            if (Mode == CameraMode.FirstPerson) pitch = 0;
        }

        public void SetMode(CameraMode mode, bool save = true)
        {
            if (mode != Mode)
            {
                if (mode == CameraMode.Overview) yaw += OverviewYawOffset;
                else if (Mode == CameraMode.Overview) yaw -= OverviewYawOffset;
                if (mode == CameraMode.FirstPerson || Mode == CameraMode.FirstPerson)
                    pitch = mode == CameraMode.FirstPerson ? 0f : DefaultPitch;
                if (mode == CameraMode.FirstPerson && player != null) player.FaceTravel(Heading);
            }
            Mode = mode;
            yawVelocity = 0;
            lookTouch = -1;
            ApplyProjection();
            UpdateBodyVisibility();
            if (target != null) PlaceCamera();
            if (!save) return;
            PlayerPrefs.SetInt(ModePreference, (int)mode);
            PlayerPrefs.Save();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            ApplyProjection();
            yaw = target.eulerAngles.y + (Mode == CameraMode.Overview ? OverviewYawOffset : 0);
            yawVelocity = 0;
            lookTouch = -1;
            wasFacingLocked = false;
            velocity = Vector3.zero;
            focus = target.position;
            doorwayBlend = 0f;
            UpdateBodyVisibility();
            PlaceCamera();
        }

        internal void SetCinematicShot(Vector3 position, Vector3 lookAt, bool snap = false, float fieldOfView = 48f)
        {
            cinematicActive = true;
            cinematicPosition = position;
            cinematicLookAt = lookAt;
            cinematicFieldOfView = fieldOfView;
            if (snap)
                transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
        }

        internal void ClearCinematicShot()
        {
            if (!cinematicActive) return;
            cinematicActive = false;
            ApplyProjection();
            UpdateBodyVisibility();
            if (target != null) PlaceCamera();
        }

        private void ApplyProjection()
        {
            var view = GetComponent<Camera>();
            view.orthographic = Mode == CameraMode.Overview;
            view.orthographicSize = 15f;
            view.fieldOfView = Mode == CameraMode.FirstPerson ? 73f : FieldOfView;
            view.nearClipPlane = Mode == CameraMode.FirstPerson ? .035f : .12f;
            view.farClipPlane = view.orthographic ? 230f : 130f;
        }

        private void Update()
        {
            if (target == null) return;
            if (player == null) target.TryGetComponent(out player);
            if (player == null || !player.enabled || Time.deltaTime <= 0) { lookTouch = -1; return; }
            bool facingLocked = player.IsHiding || player.IsClimbingLadder || player.IsUsingObstacle;
            if (UsesFacing && wasFacingLocked && !facingLocked)
                player.FaceTravel(Heading);
            wasFacingLocked = facingLocked;

            Vector2 look = ReadLookTouch();
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float turn = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
                look.x += turn * (120f * Time.deltaTime);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) look += mouse.delta.ReadValue() * .22f;
            if (look.x != 0)
            {
                if (UsesFacing && !facingLocked)
                    player.FaceTravel(Quaternion.AngleAxis(look.x, Vector3.up) * player.TravelFacing);
                else yaw = Mathf.Repeat(yaw + look.x, 360);
            }
            if (Mode == CameraMode.FirstPerson) pitch = Mathf.Clamp(pitch - look.y, -57f, 64f);
            else if (Mode != CameraMode.Overview) pitch = Mathf.Clamp(pitch - look.y, 6, 52);
        }

        private Vector2 ReadLookTouch()
        {
            var screen = Touchscreen.current;
            if (screen == null) return Vector2.zero;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 position = touch.position.ReadValue();
                Vector2 start = touch.startPosition.ReadValue();
                int id = touch.touchId.ReadValue();
                if (lookTouch < 0 && touch.press.wasPressedThisFrame && start.x >= Screen.width * .5f)
                {
                    Vector2 point = PrototypeGUI.FromScreen(start);
                    if (!PrototypeGUI.RollButton.Contains(point) && !PrototypeGUI.SwitchButton.Contains(point) && !PrototypeGUI.SprintButton.Contains(point)
                        && !PrototypeGUI.JumpButton.Contains(point) && !PrototypeGUI.CrouchButton.Contains(point)
                        && !PrototypeGUI.SettingsButton.Contains(point)
                        && !(PrototypeGUI.FlashlightButton.Contains(point) && Session != null && Session.Vision.CanToggleFlashlight)
                        && !((PrototypeGUI.FlashlightMountButton.Contains(point) || PrototypeGUI.FlashlightStrengthButton.Contains(point))
                            && Session != null && Session.Vision.HasFlashlight)
                        && !(PrototypeGUI.DecoyButton.Contains(point) && Session != null && Session.DecoyCount > 0)
                        && !PrototypeGUI.MiniMap.Contains(point)
                        && !(Session != null && Session.CoversInteractionControl(point)))
                    {
                        lookTouch = id;
                        lastLookPosition = start;
                    }
                }
                if (id != lookTouch) continue;
                Vector2 delta = position - lastLookPosition;
                lastLookPosition = position;
                return new Vector2(delta.x * 135f / Mathf.Max(1, Screen.width),
                    delta.y * 100f / Mathf.Max(1, Screen.height));
            }
            lookTouch = -1;
            return Vector2.zero;
        }

        private void LateUpdate()
        {
            if (cinematicActive)
            {
                SetCutaway(null);
                float blend = 1f - Mathf.Exp(-7.5f * Time.unscaledDeltaTime);
                var view = GetComponent<Camera>();
                if (view != null)
                {
                    view.orthographic = false;
                    view.fieldOfView = Mathf.Lerp(view.fieldOfView, cinematicFieldOfView, blend);
                }
                if (bodyRenderer != null) bodyRenderer.forceRenderingOff = false;
                Vector3 desiredPos = cinematicPosition;
                Quaternion desiredRot = Quaternion.LookRotation(cinematicLookAt - cinematicPosition);
                transform.SetPositionAndRotation(
                    Vector3.Lerp(transform.position, desiredPos, blend),
                    Quaternion.Slerp(transform.rotation, desiredRot, blend));
                return;
            }
            if (target == null) return;
            if (Time.deltaTime > 0)
            {
                focus = Vector3.SmoothDamp(focus, target.position, ref velocity, .10f);
                if (UsesFacing && player != null && !player.IsHiding && !player.IsClimbingLadder && !player.IsUsingObstacle)
                {
                    Vector3 facing = player.TravelFacing;
                    float desiredYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                    yaw = Mode == CameraMode.FirstPerson ? desiredYaw : Mathf.SmoothDampAngle(yaw, desiredYaw, ref yawVelocity, .12f);
                }
            }
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            if (Mode == CameraMode.Overview)
            {
                SetCutaway(null);
                var overview = Quaternion.Euler(OverviewPitch, yaw, 0);
                transform.SetPositionAndRotation(focus - overview * Vector3.forward * OverviewDistance, overview);
                return;
            }
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            if (Mode == CameraMode.FirstPerson)
            {
                SetCutaway(null);
                float drop = player != null
                    ? player.SitBlend * .18f + player.CrouchBlend * .28f + player.WallCoverBlend * .16f
                        + player.ShrubHideBlend * .74f + player.RollTuck * .50f + player.VaultTuck * .30f
                    : 0f;
                Vector3 standEye = target.position + Vector3.up * (.54f - drop);
                Vector3 lieEye = target.position - target.forward * .53f + Vector3.down * .22f;
                Vector3 eye = player != null && player.LieBlend > 0f
                    ? Vector3.Lerp(standEye, lieEye, player.LieBlend) : standEye;
                transform.SetPositionAndRotation(ArenaCover.CameraPosition(eye, eye + Heading * .09f), rotation);
                return;
            }
            if (player != null && player.IsUsingObstacle)
            {
                SetCutaway(null);
                // Keep the camera boom inside the same opening as the player during a vault.
                Vector3 forward = player.TravelFacing;
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                Vector3 pivot = target.position + Vector3.up * (player.IsVaultingObstacle ? .04f : .43f);
                float shoulder = player.IsVaultingObstacle ? .24f : .60f;
                Vector3 cameraPosition = ArenaCover.CameraPosition(pivot,
                    pivot - forward * 2.08f + side * shoulder + Vector3.up * .34f);
                Vector3 subject = pivot + forward * .34f;
                transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(subject - cameraPosition));
                return;
            }
            float low = player == null ? 0f : Mathf.Max(Mathf.Max(player.CrouchBlend, player.WallCoverBlend), Mathf.Max(player.ShrubHideBlend, player.RollTuck));
            // Aim just below the collar so the feet clear the bottom row of controls.
            Vector3 aimPoint = focus + Heading * .6f + Vector3.up * (.33f - .25f * low)
                + Vector3.Cross(Vector3.up, Heading) * .62f;
            Vector3 desired = aimPoint - rotation * Vector3.forward * BoomLength;
            Vector3 anchor = target.position + Vector3.up * (.17f - .25f * low);
            // A high boom hits the lintel even when the doorway is open. Bring both
            // ends below the lintel and keep the player's chosen pitch through the crossing.
            float proximity = Session != null ? Session.DoorwayProximity(target.position) : 0f;
            doorwayBlend = Mathf.Max(proximity, doorwayBlend - Time.deltaTime * 2.5f);
            if (doorwayBlend > 0f)
            {
                // Keep some distance from the back even when a nearby door is fully open.
                Vector3 pivot = target.position + Vector3.up * (.43f - .25f * low);
                anchor = Vector3.Lerp(anchor, pivot, doorwayBlend);
                desired = Vector3.Lerp(desired, pivot - Heading * 2.5f, doorwayBlend);
            }
            // Room 501 locks behind the traveler. Cut away only its panel while
            // looking out into the corridor, retaining the physical door and jambs.
            Collider panel = doorwayBlend > 0f ? Session?.ClosedSuitePanel : null;
            Renderer cutaway = null;
            if (panel != null)
            {
                Vector3 center = panel.bounds.center;
                if (anchor.z < center.z && desired.z > anchor.z && desired.z > center.z - .25f
                    && Mathf.Abs(anchor.x - center.x) < .75f && Mathf.Abs(anchor.y - center.y) < 1f)
                    panel.TryGetComponent(out cutaway);
                if (cutaway == null) panel = null;
            }
            SetCutaway(cutaway);
            Vector3 position = ArenaCover.CameraPosition(anchor, desired, panel, Mathf.Lerp(.25f, .15f, doorwayBlend));
            float clearance = Vector3.ProjectOnPlane(position - target.position, Vector3.up).magnitude;
            if (clearance < 1.4f && doorwayBlend < 1f)
            {
                // Keep the traveler in view when the wall behind the shoulder shortens the camera boom.
                float lift = (1f - doorwayBlend) * Mathf.SmoothStep(0f, 1f, 1f - Mathf.InverseLerp(.8f, 1.4f, clearance));
                Vector3 raised = ArenaCover.CameraPosition(position, position + Vector3.up * 1.65f);
                position = Vector3.Lerp(position, raised, lift);
                Vector3 subject = target.position + Vector3.up * (.2f - .38f * low);
                Vector3 lookAt = subject - position;
                if (lookAt.sqrMagnitude > .01f)
                {
                    float steepPitch = Mathf.Atan2(-lookAt.y, Vector3.ProjectOnPlane(lookAt, Vector3.up).magnitude) * Mathf.Rad2Deg;
                    rotation = Quaternion.Euler(Mathf.Lerp(pitch, steepPitch, lift), yaw, 0);
                }
            }
            transform.SetPositionAndRotation(position, rotation);
        }

        private void UpdateBodyVisibility()
        {
            if (target == null) return;
            if (player == null) target.TryGetComponent(out player);
            if (bodyRenderer == null && player != null && player.BodyVisual != null)
                player.BodyVisual.TryGetComponent(out bodyRenderer);
            if (bodyRenderer != null) bodyRenderer.forceRenderingOff = Mode == CameraMode.FirstPerson;
        }

        private void SetCutaway(Renderer panel)
        {
            if (hiddenPanel == panel) return;
            if (hiddenPanel != null) hiddenPanel.enabled = true;
            hiddenPanel = panel;
            if (hiddenPanel != null) hiddenPanel.enabled = false;
        }

        private void OnDisable()
        {
            SetCutaway(null);
            if (bodyRenderer != null) bodyRenderer.forceRenderingOff = false;
        }
    }
}

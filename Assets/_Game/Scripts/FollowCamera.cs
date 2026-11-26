using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-20)]
    public sealed class FollowCamera : MonoBehaviour
    {
        public enum CameraMode { Orbit, FollowFacing, Overview }

        public Transform target;
        public const float FieldOfView = 60f;
        private const string ModePreference = "CameraMode";
        private const float DefaultPitch = 16f;
        private const float BoomLength = 11.2f;
        public const float OverviewPitch = 24f;
        private const float OverviewYawOffset = 32f;
        private const float OverviewDistance = 61f;
        private PlayerController player;
        private Vector3 focus;
        private Vector3 velocity;
        private float yaw;
        private float yawVelocity;
        private float pitch = DefaultPitch;
        private int lookTouch = -1;
        private Vector2 lastLookPosition;
        public CameraMode Mode { get; private set; }
        public Vector3 Heading => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        private void Awake()
        {
            int saved = PlayerPrefs.GetInt(ModePreference);
            Mode = saved >= 0 && saved <= (int)CameraMode.Overview ? (CameraMode)saved : CameraMode.Orbit;
        }

        public void SetMode(CameraMode mode, bool save = true)
        {
            if (mode != Mode)
            {
                if (mode == CameraMode.Overview) yaw += OverviewYawOffset;
                else if (Mode == CameraMode.Overview) yaw -= OverviewYawOffset;
            }
            Mode = mode;
            yawVelocity = 0;
            lookTouch = -1;
            ApplyProjection();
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
            velocity = Vector3.zero;
            focus = target.position;
            PlaceCamera();
        }

        private void ApplyProjection()
        {
            var view = GetComponent<Camera>();
            view.orthographic = Mode == CameraMode.Overview;
            view.orthographicSize = 15f;
            view.fieldOfView = FieldOfView;
            view.nearClipPlane = .12f;
            view.farClipPlane = view.orthographic ? 230f : 130f;
        }

        private void Update()
        {
            if (target == null) return;
            if (player == null) target.TryGetComponent(out player);
            if (player == null || !player.enabled || Time.deltaTime <= 0) { lookTouch = -1; return; }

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
                if (Mode == CameraMode.FollowFacing)
                    player.FaceTravel(Quaternion.AngleAxis(look.x, Vector3.up) * player.TravelFacing);
                else yaw = Mathf.Repeat(yaw + look.x, 360);
            }
            if (Mode != CameraMode.Overview) pitch = Mathf.Clamp(pitch - look.y, 6, 52);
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
                    if (!PrototypeGUI.RollButton.Contains(point) && !PrototypeGUI.SwitchButton.Contains(point)
                        && !PrototypeGUI.JumpButton.Contains(point) && !PrototypeGUI.SettingsButton.Contains(point))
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
            if (target == null) return;
            if (Time.deltaTime > 0)
            {
                focus = Vector3.SmoothDamp(focus, target.position, ref velocity, .10f);
                if (Mode == CameraMode.FollowFacing && player != null)
                {
                    Vector3 facing = player.TravelFacing;
                    float desiredYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                    yaw = Mathf.SmoothDampAngle(yaw, desiredYaw, ref yawVelocity, .12f);
                }
            }
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            if (Mode == CameraMode.Overview)
            {
                var overview = Quaternion.Euler(OverviewPitch, yaw, 0);
                transform.SetPositionAndRotation(focus - overview * Vector3.forward * OverviewDistance, overview);
                return;
            }
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 aimPoint = focus + Heading * 3.5f + Vector3.up * .55f;
            Vector3 desired = aimPoint - rotation * Vector3.forward * BoomLength;
            Vector3 anchor = target.position + Vector3.up * .9f;
            transform.SetPositionAndRotation(ArenaCover.CameraPosition(anchor, desired), rotation);
        }
    }
}

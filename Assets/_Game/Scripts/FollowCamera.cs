using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-20)]
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public const float FieldOfView = 60f;
        private const float Pitch = 16f;
        private const float BoomLength = 10f;
        private PlayerController player;
        private Vector3 focus;
        private Vector3 velocity;
        private float yaw;
        private int lookTouch = -1;
        private Vector2 lastLookPosition;
        public Vector3 Heading => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        public void SnapToTarget()
        {
            if (target == null) return;
            var view = GetComponent<Camera>();
            view.orthographic = false;
            view.fieldOfView = FieldOfView;
            view.nearClipPlane = .12f;
            yaw = target.eulerAngles.y;
            lookTouch = -1;
            velocity = Vector3.zero;
            focus = target.position;
            PlaceCamera();
        }

        private void Update()
        {
            if (target == null) return;
            if (player == null) target.TryGetComponent(out player);
            if (player == null || !player.enabled) { lookTouch = -1; return; }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float turn = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
                yaw += turn * (120f * Time.deltaTime);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) yaw += mouse.delta.ReadValue().x * .22f;
            ReadLookTouch();
        }

        private void ReadLookTouch()
        {
            var screen = Touchscreen.current;
            if (screen == null) return;
            bool found = false;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 position = touch.position.ReadValue();
                Vector2 start = touch.startPosition.ReadValue();
                int id = touch.touchId.ReadValue();
                if (lookTouch < 0 && touch.press.wasPressedThisFrame && start.x >= Screen.width * .5f)
                {
                    Vector2 point = PrototypeGUI.FromScreen(start);
                    if (!PrototypeGUI.RollButton.Contains(point) && !PrototypeGUI.SwitchButton.Contains(point))
                    {
                        lookTouch = id;
                        lastLookPosition = start;
                    }
                }
                if (id != lookTouch) continue;
                found = true;
                yaw += (position.x - lastLookPosition.x) * 135f / Mathf.Max(1, Screen.width);
                lastLookPosition = position;
            }
            if (!found) lookTouch = -1;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            focus = Vector3.SmoothDamp(focus, target.position, ref velocity, .10f);
            PlaceCamera();
        }

        private void PlaceCamera()
        {
            var rotation = Quaternion.Euler(Pitch, yaw, 0);
            Vector3 aimPoint = focus + Heading * 3.5f + Vector3.up * .55f;
            Vector3 desired = aimPoint - rotation * Vector3.forward * BoomLength;
            Vector3 anchor = target.position + Vector3.up * .9f;
            transform.SetPositionAndRotation(ArenaCover.CameraPosition(anchor, desired), rotation);
        }
    }
}

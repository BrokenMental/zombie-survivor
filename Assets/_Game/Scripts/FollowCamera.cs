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
        private int vehicleCameraMask;
        private Camera view;
        private Vector3 focus;
        private Vector3 velocity;
        private float yaw;
        private float yawVelocity;
        private float doorwayBlend;
        private Vector3 walkLead, lastPosition;
        private float driveLead, brakeHold, lastSpeed, shoulderShift, cabinBlend;
        private Vector2 kick;
        private float shotStart, shotLift;

        // Replace the last pulse, never integrate into the player's look angles.
        internal void ShotKick(float degrees)
        {
            shotStart = Time.time;
            shotLift = RuntimeOptions.Steady || Mode == CameraMode.Overview ? 0f :
                Mode == CameraMode.FirstPerson ? degrees * .45f : degrees;
        }

        internal float ShotPitch => RuntimeOptions.Steady ? 0f :
            shotLift * Mathf.SmoothStep(1f, 0f, (Time.time - shotStart) / .135f);

        internal void Kick(float vertical, float horizontal)
        {
            if (RuntimeOptions.Steady || Mode==CameraMode.FirstPerson || Mode==CameraMode.Overview) return;
            kick=Vector2.ClampMagnitude(kick+new Vector2(-vertical,horizontal),1.4f);
        }
        private bool boomReady;
        private Vector3 boomOffset;
        private Vector3 lastAnchor, lastRequest;
        private float boomLift, boomPitch;
        private float releaseDelay, retractSpeed, extendSpeed;
        private Vector3 coverNormal, coverTangent;
        private float introReturn;
        private float introFieldOfView;
        private float introYawOffset, introPitch;
        private Vector3 introLocalOffset;
        private Renderer hiddenPanel;
        private float pitch = DefaultPitch;
        private int lookTouch = -1;
        private bool wasFacingLocked, freeLook;
        private bool hangingView;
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
            vehicleCameraMask = LayerMask.GetMask("ArenaCover");
            view = GetComponent<Camera>();
            terrainLayer = LayerMask.NameToLayer("DistantTerrain");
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
                if (mode == CameraMode.FirstPerson && player != null && !player.IsUsingObstacle) player.FaceTravel(Heading);
            }
            if (mode != Mode)
            {
                hangingView = false;
                kick = Vector2.zero;
            }
            Mode = mode;
            ResetBoom();
            yawVelocity = 0;
            lookTouch = -1;
            ApplyProjection();
            UpdateBodyVisibility();
            if (target != null) PlaceCamera();
            if (!save || EncounterSession.AutomatedRun) return;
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
            ResetBoom();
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

        internal void ClearCinematicShot(bool returnFromIntro = false)
        {
            if (!cinematicActive) return;
            cinematicActive = false;
            ResetBoom();
            introFieldOfView = view.fieldOfView;
            ApplyProjection();
            UpdateBodyVisibility();
            if (target == null) return;
            focus = target.position;
            velocity = Vector3.zero;
            if (returnFromIntro && (Mode == CameraMode.Orbit || Mode == CameraMode.FollowFacing))
            {
                introReturn = 1f;
                introLocalOffset = Quaternion.Inverse(transform.rotation) * (transform.position - focus);
                if (Mode == CameraMode.FollowFacing && player != null)
                {
                    Vector3 facing = player.TravelFacing;
                    yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                    yawVelocity = 0f;
                }
                // Choose the turn direction once, even if input crosses 180 degrees during the return.
                introYawOffset = Mathf.DeltaAngle(yaw, transform.eulerAngles.y);
                introPitch = transform.eulerAngles.x;
            }
            PlaceCamera();
        }

        private void ResetBoom()
        {
            if (introReturn > 0f) view.fieldOfView = FieldOfView;
            boomReady = false;
            releaseDelay = retractSpeed = extendSpeed = 0f;
            kick=Vector2.zero;
            shotLift = 0f;
            lastSpeed=brakeHold=shoulderShift=cabinBlend=0;
            walkLead = Vector3.zero;
            driveLead = 0f;
            if (target != null) lastPosition = target.position;
            coverNormal = coverTangent = Vector3.zero;
            introReturn = 0f;
        }

        private void ApplyProjection()
        {
            view.orthographic = Mode == CameraMode.Overview;
            view.orthographicSize = 15f;
            view.fieldOfView = Mode == CameraMode.FirstPerson ? 73f : FieldOfView;
            view.nearClipPlane = Mode == CameraMode.FirstPerson ? .035f : .12f;
            UpdateDrawDistance();
        }

        private readonly float[] cullDistances = new float[32];
        private int terrainLayer;

        private void UpdateDrawDistance()
        {
            // Use the player's height, independent of camera boom collisions and pitch.
            float ground = Session != null && target != null ? Session.StreetHeight(target.position) : 0f;
            float height = target != null ? target.position.y - ground : 0f;
            float rise = Mathf.InverseLerp(2.5f, 1f + 4f * ArenaModels.HotelStoreyHeight, height);
            float distance = view.orthographic ? 230f : Mathf.SmoothStep(130f, 290f, rise);
            // Include the outer sea even across the diagonal of the largest district.
            const float horizon = 920f;
            if (Mathf.Approximately(view.farClipPlane, horizon) && Mathf.Approximately(cullDistances[0], distance)) return;
            view.farClipPlane = horizon;
            for (int i = 0; i < cullDistances.Length; i++)
                cullDistances[i] = i == terrainLayer ? 0f : distance;
            view.layerCullDistances = cullDistances;
            Shader.SetGlobalFloat("_DistrictDrawRange", distance);
        }

        private void Update()
        {
            if (target == null || (Session != null && (Session.Driving || Session.IsLobbyScenePlaying))) return;
            if (player == null) target.TryGetComponent(out player);
            if (player == null || !player.enabled || Time.deltaTime <= 0) { lookTouch = -1; return; }
            bool orbitLedge = player.IsHanging && (Mode == CameraMode.Orbit || Mode == CameraMode.FollowFacing);
            if (orbitLedge && !hangingView)
            {
                yaw = Mathf.Atan2(-player.LedgeOut.x, -player.LedgeOut.z) * Mathf.Rad2Deg - 31f;
                pitch = 7f;
            }
            if (!orbitLedge && hangingView && Mode != CameraMode.FirstPerson) pitch = Mathf.Clamp(pitch, 6f, 52f);
            hangingView = orbitLedge;
            bool facingLocked = player.IsHiding || player.IsClimbingLadder || player.IsUsingObstacle;
            if (UsesFacing && wasFacingLocked && !facingLocked)
                player.FaceTravel(Heading);
            wasFacingLocked = facingLocked;

            Vector2 look = ReadLookTouch();
            var keyboard = Keyboard.current;
            freeLook = Mode == CameraMode.FollowFacing && keyboard != null && keyboard.leftAltKey.isPressed;
            if (keyboard != null)
            {
                float turn = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
                look.x += turn * (120f * Time.deltaTime);
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) look += mouse.delta.ReadValue() * .22f;
            look += SurvivorInput.Look * (145f * Time.deltaTime);
            look *= .5f + RuntimeOptions.LookSpeed * .25f;
            if (RuntimeOptions.Invert) look.y = -look.y;
            if (look.x != 0)
            {
                if (UsesFacing && !facingLocked && !freeLook)
                    player.FaceTravel(Quaternion.AngleAxis(look.x, Vector3.up) * player.TravelFacing);
                else yaw = Mathf.Repeat(yaw + look.x, 360);
            }
            if (orbitLedge)
            {
                float inward = Mathf.Atan2(-player.LedgeOut.x, -player.LedgeOut.z) * Mathf.Rad2Deg;
                yaw = inward + Mathf.Clamp(Mathf.DeltaAngle(inward, yaw), -78f, 78f);
                pitch = Mathf.Clamp(pitch - look.y, -40f, 65f);
            }
            else if (Mode == CameraMode.FirstPerson) pitch = Mathf.Clamp(pitch - look.y, -57f, 64f);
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
                        && !(Session != null && Session.DecoyCount > 0 && PrototypeGUI.DecoyArea(Session.Vision.HasFlashlight).Contains(point))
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
            UpdateDrawDistance();
            if (Session != null && Session.Driving && target != null)
            {
                SetCutaway(null);
                view.orthographic = false;
                view.fieldOfView = 60;
                var pivot = target.position + Vector3.up * (VisualTrial.CameraWork ? .61f : .95f);
                var arm = Vector3.up * 3.4f - target.forward * 6.6f;
                float distance = arm.magnitude;
                if (Physics.SphereCast(pivot, .2f, arm.normalized, out var obstruction, distance,
                    vehicleCameraMask, QueryTriggerInteraction.Ignore))
                    distance = Mathf.Max(.2f, obstruction.distance - .1f);
                Vector3 eye = pivot + arm.normalized * distance;
                if (VisualTrial.View)
                {
                    float desiredLead = RuntimeOptions.Steady ? 0f : .5f * Session.ForwardSpeedRatio;
                    if (VisualTrial.CameraWork)
                    {
                        float speed=Session.ForwardSpeedRatio;
                        brakeHold=speed<lastSpeed-.0001f ? .19f : Mathf.Max(0,brakeHold-Time.deltaTime);
                        if(brakeHold>0) desiredLead=0;
                        lastSpeed=speed;
                    }
                    driveLead = Mathf.MoveTowards(driveLead, desiredLead, Time.deltaTime * 2.5f);
                    walkLead = Vector3.zero;
                    lastPosition = target.position;
                }
                transform.SetPositionAndRotation(eye, Quaternion.LookRotation(driveLead > 0f ? pivot + target.forward * driveLead - eye : -arm));
                return;
            }
            driveLead = 0f;
            if (cinematicActive)
            {
                SetCutaway(null);
                float dt = Mathf.Min(Time.deltaTime, .05f);
                float blend = 1f - Mathf.Exp(-7.5f * dt);
                view.orthographic = false;
                view.fieldOfView = Mathf.Lerp(view.fieldOfView, cinematicFieldOfView, blend);
                if (bodyRenderer != null) bodyRenderer.forceRenderingOff = false;
                Vector3 desiredPos = cinematicPosition;
                Quaternion desiredRot = Quaternion.LookRotation(cinematicLookAt - cinematicPosition);
                transform.SetPositionAndRotation(
                    Vector3.MoveTowards(transform.position, Vector3.Lerp(transform.position, desiredPos, blend), 6f * dt),
                    Quaternion.RotateTowards(transform.rotation, Quaternion.Slerp(transform.rotation, desiredRot, blend), 180f * dt));
                return;
            }
            if (target == null) return;
            if (Time.deltaTime > 0)
            {
                if (VisualTrial.Lead > 0f)
                {
                    Vector3 motion = Vector3.ProjectOnPlane(target.position - lastPosition, Vector3.up);
                    lastPosition = target.position;
                    bool lead = Mode == CameraMode.FollowFacing && !RuntimeOptions.Steady && player != null
                        && player.IsSprinting && player.IsGrounded && player.IsMoving && !player.IsHiding
                        && !player.IsRolling && !player.IsUsingObstacle && !player.IsClimbingLadder;
                    float speedWeight = VisualTrial.CameraWork
                        ? Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, motion.magnitude / (Time.deltaTime * 4.2f))) : 1f;
                    Vector3 goal = lead ? motion.normalized * (VisualTrial.Lead * speedWeight) : Vector3.zero;
                    walkLead = Vector3.Lerp(walkLead, goal, 1f - Mathf.Exp(-21f * Time.deltaTime));
                }
                TrackPosition(target.position);
                if (player != null && player.FallBlend > 0f && focus.y > target.position.y + .12f)
                {
                    focus.y = target.position.y + .12f;
                    velocity.y = 0f;
                }
                if (UsesFacing && !freeLook && player != null && !player.IsHiding && !player.IsClimbingLadder && !player.IsUsingObstacle)
                {
                    Vector3 facing = player.TravelFacing;
                    float desiredYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                    if (Mode == CameraMode.FirstPerson) yaw = desiredYaw;
                    else if (VisualTrial.CameraWork)
                    {
                        // The boom already limits fast turns. Don't carry angular velocity through a reversal.
                        yaw = Mathf.LerpAngle(yaw, desiredYaw, 1f - Mathf.Exp(-34f * Time.deltaTime));
                    }
                    else yaw = Mathf.SmoothDampAngle(yaw, desiredYaw, ref yawVelocity, .12f);
                }
            }
            PlaceCamera();
        }

        private void TrackPosition(Vector3 position)
        {
            if (!VisualTrial.CameraWork || Mode == CameraMode.FirstPerson)
            {
                focus = Vector3.SmoothDamp(focus, position, ref velocity, .10f);
                return;
            }
            // Keep the existing vertical response over stairs and landings.
            focus.x = Mathf.SmoothDamp(focus.x, position.x, ref velocity.x, .055f);
            focus.z = Mathf.SmoothDamp(focus.z, position.z, ref velocity.z, .055f);
            focus.y = Mathf.SmoothDamp(focus.y, position.y, ref velocity.y, .10f);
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
                        + player.ThrowBend * (RuntimeOptions.Steady ? .10f : .24f)
                        + player.ShrubHideBlend * 1.15f + player.RollTuck * .50f + player.VaultTuck * .30f
                        + (player.IsTripping ? player.LandingWeight * (RuntimeOptions.Steady ? .22f : .62f) : 0f)
                    : 0f;
                Vector3 standEye = target.position + Vector3.up * (.54f - drop);
                Vector3 lieEye = target.position - target.forward * .53f + Vector3.down * .22f;
                Vector3 eye = player != null && player.LieBlend > 0f
                    ? Vector3.Lerp(standEye, lieEye, player.LieBlend) : standEye;
                transform.SetPositionAndRotation(ArenaCover.CameraPosition(eye, eye + Heading * .09f),
                    Quaternion.Euler(pitch - ShotPitch, yaw, 0f));
                return;
            }
            if (player != null && player.IsUsingObstacle)
            {
                ResetBoom();
                SetCutaway(null);
                if (player.IsHanging && hangingView)
                {
                    Vector3 center = target.position + Vector3.up * .16f;
                    Vector3 eye = ArenaCover.CameraPosition(center, center - rotation * Vector3.forward * 2.65f);
                    transform.SetPositionAndRotation(eye, rotation);
                    return;
                }
                // Keep the camera boom inside the same opening as the player during a vault.
                Vector3 forward = player.OnLedge ? -player.LedgeOut : player.TravelFacing;
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                Vector3 pivot = target.position + Vector3.up * (player.IsVaultingObstacle ? .04f : .43f);
                if (player.OnLedge) pivot = target.position + Vector3.up * .04f;
                float shoulder = player.OnLedge ? 1.48f : player.IsVaultingObstacle ? .24f : .60f;
                if (player.PunchingGlass)
                {
                    pivot = target.position + Vector3.up * .21f;
                    shoulder = 1.55f;
                }
                float back = player.PunchingGlass ? .32f : 2.08f;
                Vector3 cameraPosition = ArenaCover.CameraPosition(pivot,
                    pivot - forward * back + side * shoulder + Vector3.up * .34f);
                Vector3 subject = pivot + forward * .34f;
                transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(subject - cameraPosition));
                return;
            }
            float low = player == null ? 0f : Mathf.Max(Mathf.Max(player.CrouchBlend, player.WallCoverBlend), Mathf.Max(player.ShrubHideBlend, player.RollTuck));
            // Aim just below the collar so the feet clear the bottom row of controls.
            Vector3 aimPoint = focus + Heading * .6f + Vector3.up * (.33f - .25f * low)
                + Vector3.Cross(Vector3.up, Heading) * .62f;
            if (VisualTrial.CameraWork)
            {
                float pressure = Session?.Vision?.ThreatProximity ?? 0f;
                float shift = RuntimeOptions.Steady ? 0f : .42f * pressure;
                shoulderShift=Mathf.MoveTowards(shoulderShift,shift,Time.deltaTime*1.2f);
                var room = Session?.CurrentBuilding;
                float indoor = room == null ? 0f : Mathf.Lerp(1.28f, .68f,
                    Mathf.InverseLerp(3f, 9f, Mathf.Min(room.Interior.size.x, room.Interior.size.z)));
                cabinBlend = Mathf.MoveTowards(cabinBlend, indoor, Time.deltaTime*3f);
                aimPoint+=Vector3.Cross(Vector3.up,Heading)*(shoulderShift-.12f*cabinBlend);
            }
            Vector3 desired = aimPoint - rotation * Vector3.forward * (BoomLength-.64f*cabinBlend);
            Vector3 anchor = target.position + Vector3.up * (.17f - .25f * low);
            // A high boom hits the lintel even when the doorway is open. Bring both
            // ends below the lintel and keep the player's chosen pitch through the crossing.
            float proximity = Session != null ? Session.DoorwayProximity(target.position) : 0f;
            doorwayBlend = Mathf.Max(proximity, doorwayBlend - Time.deltaTime * 2.5f);
            // Apply before the cover and boom sweeps. Input still reads the unsmoothed heading.
            desired += walkLead * (1f - doorwayBlend);
            if (doorwayBlend > 0f)
            {
                // Keep some distance from the back even when a nearby door is fully open.
                Vector3 pivot = target.position + Vector3.up * (.43f - .25f * low);
                anchor = Vector3.Lerp(anchor, pivot, doorwayBlend);
                desired = Vector3.Lerp(desired, pivot - Heading * 2.5f, doorwayBlend);
            }
            // A closing panel can swing across the boom from either side of room 501.
            // Cut away only that panel, retaining the physical door and jambs.
            var suiteDoor = doorwayBlend > 0f ? Session?.SuiteDoor : null;
            Collider panel = suiteDoor?.ClosedPanel;
            Renderer cutaway = null;
            if (panel != null)
            {
                Bounds sweep = panel.bounds;
                sweep.Expand(.30f);
                Vector3 boom = desired - anchor;
                bool lookingOut = anchor.z < suiteDoor.Target.z && boom.z > 0f;
                if ((lookingOut || suiteDoor.IsMoving) && (sweep.Contains(anchor)
                    || (sweep.IntersectRay(new Ray(anchor, boom), out float entry) && entry <= boom.magnitude)))
                    panel.TryGetComponent(out cutaway);
                if (cutaway == null) panel = null;
            }
            SetCutaway(cutaway);
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (introReturn > 0f)
            {
                // Orbit around the traveler instead of passing through them from the face close-up.
                float t = Mathf.SmoothStep(0f, 1f, introReturn);
                Vector3 local = Quaternion.Inverse(rotation) * (desired - target.position);
                rotation = Quaternion.Euler(Mathf.LerpAngle(pitch, introPitch, t), yaw + introYawOffset * t, 0f);
                desired = target.position + rotation * Vector3.Lerp(local, introLocalOffset, t);
                introReturn = Mathf.MoveTowards(introReturn, 0f, dt / .8f);
                view.fieldOfView = Mathf.Lerp(FieldOfView, introFieldOfView,
                    Mathf.SmoothStep(0f, 1f, introReturn));
            }
            // When the back faces a wall, film along it from the open side. Let the usual
            // boom limit angular velocity, shorten at corners and ease out after leaving.
            bool wallView = player != null && player.IsInWallCover;
            if (wallView)
            {
                coverNormal = player.TravelFacing;
                // Fold the blocked half of the orbit onto the open side of the wall.
                // Keep lateral input continuous, including a front view at neutral yaw.
                Vector3 tangent = Vector3.Cross(Vector3.up, coverNormal);
                float lateral = Vector3.Dot(Heading, tangent);
                float outward = Mathf.Max(.16f, Mathf.Abs(Vector3.Dot(Heading, coverNormal)));
                Vector3 orbit = (coverNormal * outward - tangent * lateral).normalized;
                desired = anchor + orbit * (3.15f * Mathf.Cos(pitch * Mathf.Deg2Rad))
                    + Vector3.up * (3.15f * Mathf.Sin(pitch * Mathf.Deg2Rad));
                rotation = Quaternion.LookRotation(anchor - desired);
            }
            if (coverNormal != Vector3.zero)
            {
                Vector3 normal = coverNormal;
                float behind = Vector3.Dot(anchor - desired, normal);
                if (behind > 0f)
                {
                    Vector3 tangent = Vector3.Cross(Vector3.up, normal);
                    if (Vector3.Dot(coverTangent == Vector3.zero ? desired - anchor : coverTangent, tangent) < 0f)
                        tangent = -tangent;
                    Vector3 side = anchor + normal * 1.12f + Vector3.up * .76f;
                    Vector3 candidate = side + tangent * 2.85f;
                    if ((ArenaCover.CameraPosition(anchor, candidate) - anchor).sqrMagnitude < 1.44f)
                        tangent = -tangent;
                    coverTangent = tangent;
                    // Retain the side view until the normal boom clears the wall.
                    // A shop awning extends beyond the wall collider. Check past the camera
                    // and turn back only once the shoulder view has room for that overhang.
                    Vector3 outward = (desired - anchor).normalized;
                    float clear = (ArenaCover.CameraPosition(anchor, desired + outward * 1.1f, panel) - anchor).magnitude;
                    float weight = Mathf.Clamp01(behind / .65f) * (wallView ? 1f :
                        1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.25f, 4.6f, clear)));
                    desired = Vector3.Lerp(desired, side + tangent * 2.85f, weight);
                    if (weight > 0f) rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(anchor - desired), weight);
                    else coverNormal = coverTangent = Vector3.zero;
                }
                else coverNormal = coverTangent = Vector3.zero;
            }
            float radius = Mathf.Lerp(.25f, .15f, doorwayBlend);
            Vector3 position = ResolveBoom(anchor, desired, panel, radius, dt);
            if (!wallView && coverNormal != Vector3.zero)
            {
                Vector3 ray = position - anchor;
                float towardsWall = -Vector3.Dot(ray.normalized, coverNormal);
                if (towardsWall > .1f)
                {
                    float margin = .8f * towardsWall;
                    Vector3 limit = ArenaCover.CameraPosition(anchor, position + ray.normalized * margin, panel, radius);
                    float length = Mathf.Max(.5f, Vector3.Distance(limit, anchor) - margin);
                    boomOffset = Vector3.ClampMagnitude(ray, length);
                    position = anchor + boomOffset;
                }
            }
            float clearance = Vector3.ProjectOnPlane(position - target.position, Vector3.up).magnitude;
            // Even at a closed sliding window the camera must not settle inside the head.
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.6f, .38f, clearance));
            float desiredPitch = rotation.eulerAngles.x;
            if (clearance < 1.4f && doorwayBlend < 1f)
            {
                // Keep the traveler in view when the wall behind the shoulder shortens the camera boom.
                lift = Mathf.Max(lift, (1f - doorwayBlend) * Mathf.SmoothStep(0f, 1f,
                    1f - Mathf.InverseLerp(.8f, 1.4f, clearance)));
            }
            boomLift = boomReady ? Mathf.MoveTowards(boomLift, lift, 4f * dt) : lift;
            if (boomLift > 0f)
            {
                position = ArenaCover.CameraPosition(position, position + Vector3.up * (1.65f * boomLift), panel);
                Vector3 subject = target.position + Vector3.up * (.2f - .38f * low);
                Vector3 lookAt = subject - position;
                if (lookAt.sqrMagnitude > .01f)
                {
                    float steepPitch = Mathf.Atan2(-lookAt.y, Vector3.ProjectOnPlane(lookAt, Vector3.up).magnitude) * Mathf.Rad2Deg;
                    desiredPitch = Mathf.LerpAngle(desiredPitch, steepPitch, boomLift);
                }
            }
            if (coverNormal != Vector3.zero) desiredPitch = Mathf.Min(38f, Mathf.DeltaAngle(0f, desiredPitch));
            boomPitch = boomReady ? Mathf.MoveTowardsAngle(boomPitch, desiredPitch, 150f * dt) : desiredPitch;
            if (VisualTrial.CameraWork && boomLift > 0f && introReturn <= 0f)
            {
                // A wall can shorten the boom faster than pitch can follow. Keep the chest in frame
                // during the lift without overwriting the player's chosen pitch on exit.
                float elevation = Mathf.Atan2(position.y - anchor.y, clearance) * Mathf.Rad2Deg;
                float margin = FieldOfView * .25f;
                boomPitch = elevation + Mathf.Clamp(Mathf.DeltaAngle(elevation, boomPitch), -margin, margin);
            }
            boomReady = true;
            // A fast drag can turn the requested view faster than the collision-safe boom can orbit.
            // Keep the traveler framed until the boom catches up, preserving the shoulder offset.
            float viewYaw = rotation.eulerAngles.y;
            Vector3 toPlayer = Vector3.ProjectOnPlane(anchor - position, Vector3.up);
            if (toPlayer.sqrMagnitude > .001f && introReturn <= 0f)
            {
                float bearing = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
                float offset = Mathf.DeltaAngle(bearing, viewYaw);
                float margin = Mathf.SmoothStep(0f, 12f, Mathf.InverseLerp(.5f, 1.5f, clearance));
                viewYaw = bearing + Mathf.Clamp(offset, -margin, margin);
            }
            if (VisualTrial.CameraWork)
                kick = RuntimeOptions.Steady || kick.sqrMagnitude < .0001f ? Vector2.zero : kick*Mathf.Exp(-16f*dt);
            transform.SetPositionAndRotation(position, Quaternion.Euler(boomPitch+kick.x-ShotPitch, viewYaw+kick.y, 0f));
        }

        // Retract before the outer end of a turning boom crosses a corner. These
        // probes can only shorten the request. ResolveBoom still checks the actual ray.
        private Vector3 AnticipateCorner(Vector3 anchor, Vector3 request, Collider panel, float radius, float dt)
        {
            Vector3 movement = Vector3.ProjectOnPlane(anchor - lastAnchor, Vector3.up);
            float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(lastRequest, Vector3.up),
                Vector3.ProjectOnPlane(request, Vector3.up), Vector3.up) / dt;
            if (Mathf.Abs(turn) < 15f || Mathf.Abs(turn) > 300f || movement.magnitude > 9f * dt)
            {
                retractSpeed = 0f;
                return request;
            }

            float limit = request.magnitude;
            for (int i = 1; i <= 6; i++)
            {
                float ahead = i * .05f;
                Vector3 pivot = anchor + Quaternion.Euler(0, turn * ahead * .5f, 0) * movement * (ahead / dt);
                Vector3 next = pivot + Quaternion.Euler(0, turn * ahead, 0) * request;
                Vector3 hit = ArenaCover.CameraPosition(pivot, next, panel, radius + .04f);
                // The corner may start anywhere between this sample and the last.
                limit = Mathf.Min(limit, Vector3.Distance(pivot, hit) + (ahead - .05f) * 5.5f);
            }
            // A forecast must never activate the emergency retreat along the old
            // bearing. Only an obstruction on the live ray can force that fallback.
            float previous = boomOffset.magnitude;
            // Ramp the radial velocity so an intermittent preview hit does not
            // start and stop the zoom in one frame. Leave close framing to the live ray.
            float targetSpeed = Mathf.Clamp((previous - limit) * 32f, 0f, 9.5f);
            retractSpeed = Mathf.MoveTowards(retractSpeed, targetSpeed, 195f * dt);
            if (retractSpeed <= 0f) return request;
            releaseDelay = Mathf.Max(releaseDelay, .075f);
            return Vector3.ClampMagnitude(request, Mathf.Max(1.5f, previous - retractSpeed * dt));
        }

        private Vector3 ResolveBoom(Vector3 anchor, Vector3 desired, Collider panel, float radius, float dt)
        {
            Vector3 offset = desired - anchor;
            float previous = boomOffset.magnitude;
            if (boomReady && dt > .0001f && introReturn <= 0f && coverNormal == Vector3.zero)
                offset = AnticipateCorner(anchor, offset, panel, radius, dt);
            else retractSpeed = 0f;
            lastAnchor = anchor;
            lastRequest = desired - anchor;
            if (boomReady && previous > .001f)
            {
                // Limit arc length as well as angle when catching up on a long boom.
                float arcSpeed = VisualTrial.CameraWork ? 24f : 12f;
                float turnSpeed = Mathf.Min(360f * Mathf.Deg2Rad, arcSpeed / previous);
                offset = Vector3.RotateTowards(boomOffset, offset, turnSpeed * dt, float.MaxValue);
            }
            Vector3 safe = ArenaCover.CameraPosition(anchor, anchor + offset, panel, radius) - anchor;
            float distance = safe.magnitude;
            releaseDelay = Mathf.Max(0f, releaseDelay - dt);
            bool obstructed = distance < offset.magnitude - .001f;
            if (boomReady && obstructed && distance <= previous + .015f)
                releaseDelay = Mode == CameraMode.Orbit ? VisualTrial.WallDelay : .06f;
            if (distance <= previous || releaseDelay > 0f) extendSpeed = 0f;
            if (boomReady && distance < previous - 10f * dt)
            {
                // Retract on the last clear bearing before rounding a sharp edge.
                // Test it again because the anchor or the obstacle may have moved.
                Vector3 shorter = boomOffset.normalized * (previous - 10f * dt);
                safe = ArenaCover.CameraPosition(anchor, anchor + shorter, panel, radius) - anchor;
            }
            else if (boomReady && distance > previous)
            {
                // Ignore tiny releases at contact and ease back only along a tested ray.
                float gap = distance - previous;
                float speed = VisualTrial.CameraWork ? Mathf.Lerp(3.2f, 7f, Mathf.InverseLerp(.05f, .95f, gap)) : 7f;
                extendSpeed = Mathf.MoveTowards(extendSpeed, speed, 85f * dt);
                float step = Mathf.Min(extendSpeed * dt, gap * (1f - Mathf.Exp(-14f * dt)));
                if (releaseDelay > 0f) step = 0f;
                safe *= (previous + step) / distance;
            }
            boomOffset = safe;
            return anchor + safe;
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

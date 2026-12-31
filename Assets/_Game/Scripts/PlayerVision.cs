using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(EncounterSession))]
    [DefaultExecutionOrder(15)]
    public sealed class PlayerVision : MonoBehaviour
    {
        public enum FlashlightMount { Head, Shoulder, Hand }
        public enum FlashlightStrength { Low, Medium, High }

        public const float SightRadius = 58f;
        public const float FieldOfView = 120f;
        private const float DayConeOffset = .36f;
        private const float NearNightRadius = 11.5f;
        private const float FlashlightLensOffset = .10f;
        private const float FlashlightRadius = 18f;
        private const float FlashlightFieldOfView = 50f;
        private const float MorningEnd = 30f;
        private const float SunsetStart = 90f;
        private const float NightStart = 120f;
        private const int RayCount = 256;
        private static readonly int SightOrigin = Shader.PropertyToID("_SurvivorSightOrigin");
        private static readonly int SightForward = Shader.PropertyToID("_SurvivorSightForward");
        private static readonly int SightRays = Shader.PropertyToID("_SurvivorSightRays");
        private static readonly int SightLighting = Shader.PropertyToID("_SurvivorSightLighting");
        private static readonly int NearSight = Shader.PropertyToID("_SurvivorNearSight");
        private static readonly int DarkHaze = Shader.PropertyToID("_SurvivorDarkHaze");
        private static readonly int WeatherHaze = Shader.PropertyToID("_SurvivorWeatherHaze");
        private static readonly int BuildingLightId = Shader.PropertyToID("_SurvivorBuildingLight");
        private static readonly int BuildingBoundsId = Shader.PropertyToID("_SurvivorBuildingBounds");
        private static readonly int BuildingHeightId = Shader.PropertyToID("_SurvivorBuildingHeight");
        private static readonly int BeaconId = Shader.PropertyToID("_SurvivorBeacon");
        private static readonly int StartingHouse = Shader.PropertyToID("_SurvivorStartingHouse");
        private static readonly int SunDirection = Shader.PropertyToID("_SurvivorSunDirection");
        private static readonly int ArenaEdges = Shader.PropertyToID("_SurvivorArenaEdges");
        private static readonly Color MorningLight = new Color(1f, .90f, .76f);
        private static readonly Color Daylight = new Color(1f, .97f, .90f);
        private static readonly Color SunsetLight = new Color(1f, .48f, .24f);

        private readonly Color32[] rayLengths = new Color32[RayCount];
        private readonly Vector3[] directions = new Vector3[RayCount];
        private EncounterSession session;
        private Light flashlight;
        private Light nearbyLight;
        private MeshFilter flashlightModel;
        private MeshRenderer flashlightRenderer;
        private Texture2D rayTexture;
        private Vector3 sampledEye;
        private float nextSample;
        private bool hasSample;

        private Vector3 Eye => session.Player.transform.position + Vector3.up * .50f;
        private float NightBlend => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SunsetStart, NightStart, session.Elapsed));
        private float WeatherHazeAmount => Mathf.Max(BaseHaze,
            Mathf.Max(session.Storm * .88f, session.Mist));
        private float BaseHaze => session.CurrentTheme switch
        {
            ArenaDistrict.Theme.HarborMarket => .42f,
            ArenaDistrict.Theme.BotanicalGarden => .72f,
            _ => 0f
        };
        private float NearbySightRadius => NearNightRadius - WeatherHazeAmount * 2.5f;

        public bool HasFlashlight { get; private set; }
        public bool IsNight => session.Elapsed >= NightStart;
        public bool FlashlightOn { get; private set; }
        internal Transform BeamTransform => flashlight.transform;
        public float Battery { get; private set; } = 100f;
        public bool HasBattery => Battery > .01f;
        public bool CanToggleFlashlight => HasFlashlight && IsNight && session.IsRunning && (FlashlightOn || HasBattery);
        public FlashlightMount Mount { get; private set; } = FlashlightMount.Shoulder;
        public FlashlightStrength Strength { get; private set; } = FlashlightStrength.Medium;
        public float BeamRadius => Strength switch
        {
            FlashlightStrength.Low => 12f,
            FlashlightStrength.High => 25f,
            _ => FlashlightRadius
        };
        public float BeamFieldOfView => Strength switch
        {
            FlashlightStrength.Low => 44f,
            FlashlightStrength.High => 58f,
            _ => FlashlightFieldOfView
        };
        public float BeamIntensity => Strength switch
        {
            FlashlightStrength.Low => 18f,
            FlashlightStrength.High => 52f,
            _ => 32f
        };
        private float BatteryDrainPerSecond => Strength switch
        {
            FlashlightStrength.Low => 1.2f,
            FlashlightStrength.High => 4.5f,
            _ => 2.4f
        };
        internal bool HoldingFlashlight => FlashlightOn && Mount == FlashlightMount.Hand;
        internal Vector3 FlashlightGrip => session.Player.CoverPose switch
        {
            ArenaModels.CoverPose.Kneel => new Vector3(-.29f, -.72f, .65f),
            ArenaModels.CoverPose.Prone => new Vector3(-.29f, -.80f, .78f),
            _ => FollowTorso(new Vector3(-.27f, -.08f, .36f)
                + ArenaModels.CrouchTorsoOffset * session.Player.CrouchPoseBlend)
        };

        private Vector3 FollowTorso(Vector3 local)
        {
            var player = session.Player;
            Pose gait = player.TorsoPose;
            return gait.position + PlayerController.TiltPoint(local, player.HitTilt * gait.rotation);
        }
        internal MeshFilter VisibleFlashlight => flashlightRenderer != null && !flashlightRenderer.forceRenderingOff ? flashlightModel : null;

        public string TimeOfDay => session.Elapsed switch
        {
            < MorningEnd => "아침",
            < SunsetStart => "낮",
            < NightStart => "해질녘",
            _ => "밤"
        };

        public static float TimeIconPhase(float elapsed) =>
            IconTransition(elapsed, MorningEnd) + IconTransition(elapsed, SunsetStart) + IconTransition(elapsed, NightStart);

        private static float IconTransition(float elapsed, float boundary) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(boundary - 4f, boundary + 4f, elapsed));

        internal bool ReleaseFlashlight()
        {
            if (!HasFlashlight) return false;
            HasFlashlight = FlashlightOn = false;
            flashlight.enabled = false;
            flashlightRenderer.forceRenderingOff = true;
            hasSample = false;
            return true;
        }

        internal bool TryAcquireFlashlight()
        {
            if (HasFlashlight) return false;
            HasFlashlight = true;
            return true;
        }

        internal bool TryAddBattery(float amount)
        {
            if (Battery >= 99.9f) return false;
            Battery = Mathf.Min(100f, Battery + amount);
            return true;
        }

        public void ToggleFlashlight()
        {
            if (!CanToggleFlashlight) return;
            FlashlightOn = !FlashlightOn;
            hasSample = false;
        }

        public void SetFlashlightMount(FlashlightMount mount)
        {
            if (mount < FlashlightMount.Head || mount > FlashlightMount.Hand || Mount == mount) return;
            Mount = mount;
            hasSample = false;
        }

        public void CycleFlashlightMount()
        {
            if (!HasFlashlight) return;
            SetFlashlightMount((FlashlightMount)(((int)Mount + 1) % 3));
        }

        public void SetFlashlightStrength(FlashlightStrength strength)
        {
            if (strength < FlashlightStrength.Low || strength > FlashlightStrength.High || Strength == strength) return;
            Strength = strength;
            hasSample = false;
        }

        public void CycleFlashlightStrength()
        {
            if (!HasFlashlight) return;
            SetFlashlightStrength((FlashlightStrength)(((int)Strength + 1) % 3));
        }

        public Vector3 Facing
        {
            get
            {
                Vector3 facing = session != null && session.Player != null ? session.Player.TravelFacing : Vector3.forward;
                facing.y = 0;
                return facing.sqrMagnitude > .0001f ? facing.normalized : Vector3.forward;
            }
        }

        private void Awake()
        {
            session = GetComponent<EncounterSession>();
            var lamp = new GameObject("Flashlight");
            lamp.transform.SetParent(transform, false);
            flashlight = lamp.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.range = FlashlightRadius;
            flashlight.spotAngle = FlashlightFieldOfView + 8f;
            flashlight.innerSpotAngle = FlashlightFieldOfView - 8f;
            flashlight.color = new Color(.86f, .92f, 1f);
            flashlight.shadows = LightShadows.None;
            flashlight.enabled = false;
            var glow = new GameObject("Night proximity light");
            glow.transform.SetParent(transform, false);
            nearbyLight = glow.AddComponent<Light>();
            nearbyLight.type = LightType.Point;
            nearbyLight.color = new Color(.54f, .65f, .85f);
            nearbyLight.range = NearNightRadius + .5f;
            nearbyLight.enabled = false;
            nearbyLight.shadows = LightShadows.None;
            var model = new GameObject("Equipped flashlight", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(transform, false);
            flashlightModel = model.GetComponent<MeshFilter>();
            flashlightModel.sharedMesh = ArenaModels.Flashlight;
            flashlightRenderer = model.GetComponent<MeshRenderer>();
            flashlightRenderer.forceRenderingOff = true;
            rayTexture = new Texture2D(RayCount, 1, TextureFormat.RGBA32, false, true)
            {
                name = "Player sight distances",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            for (int i = 0; i < directions.Length; i++)
            {
                float angle = (i + .5f) * (2 * Mathf.PI / RayCount);
                directions[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            }
        }

        public bool CanSee(Vector3 point) => CanSee(point, includeHead: false);

        internal bool CanSeeSpawn(Vector3 point) => CanSee(point, includeHead: true);

        private bool CanSee(Vector3 point, bool includeHead)
        {
            float night = NightBlend;
            Vector3 facing = Facing;
            GetSightLimits(night, out float radius, out float halfAngle);
            GetSightOrigins(facing, out Vector3 rayOrigin, out Vector3 coneApex);
            float rangeSquared = radius * radius;
            float coneCos = CosDegrees(halfAngle);
            var room = session.CurrentBuilding;
            return CanSeeFrom(rayOrigin, coneApex, facing, point, rangeSquared, coneCos, night, room)
                || (includeHead && CanSeeFrom(rayOrigin, coneApex, facing, point + Vector3.up * .70f, rangeSquared, coneCos, night, room));
        }

        internal bool CanShowEnemyMarker(Vector3 point)
        {
            var room = session.BuildingAt(point);
            if (room != null && !room.IsOn && !FlashlightOn)
            {
                Vector3 roomOffset = point - session.Player.transform.position;
                roomOffset.y = 0f;
                return roomOffset.sqrMagnitude < 3.0f * 3.0f;
            }
            bool darkWithoutLamp = !FlashlightOn && NightBlend > .2f;
            if (!darkWithoutLamp) return true;
            Vector3 offset = point - session.Player.transform.position;
            offset.y = 0f;
            float radius = NearbySightRadius;
            return offset.sqrMagnitude < radius * radius;
        }

        internal bool BeamAlerts(Vector3 position, Vector3 forward)
        {
            if (!FlashlightOn) return false;
            Vector3 facing = Facing;
            GetSightOrigins(facing, out Vector3 lens, out _);
            Vector3 eyes = position + Vector3.up * .32f;
            Vector3 ray = eyes - lens;
            Vector3 flat = Vector3.ProjectOnPlane(ray, Vector3.up);
            float distanceSquared = flat.sqrMagnitude;
            float beamRadius = BeamRadius;
            if (distanceSquared < .01f || distanceSquared > beamRadius * beamRadius) return false;
            float distance = Mathf.Sqrt(distanceSquared);
            float halfAngleCos = CosDegrees(BeamFieldOfView * .5f);
            return Vector3.Dot(facing, flat) >= halfAngleCos * distance
                && Vector3.Dot(forward, -flat) >= .35f * distance && !ArenaCover.Blocks(lens, eyes);
        }

        private static float CosDegrees(float degrees) => Mathf.Cos(degrees * Mathf.Deg2Rad);

        private void GetSightLimits(float night, out float radius, out float halfAngle)
        {
            float weather = WeatherHazeAmount;
            radius = Mathf.Lerp(SightRadius - 22f * weather, FlashlightOn ? BeamRadius - 2f * weather : 0f, night);
            halfAngle = Mathf.Lerp(FieldOfView, BeamFieldOfView, night) * .5f;
        }

        private Vector3 MountPosition()
        {
            var player = session.Player;
            if (player.AvatarRig != null && player.AvatarRig.IsValid)
            {
                Transform socket = Mount switch
                {
                    FlashlightMount.Head => player.AvatarRig.HeadSocket,
                    FlashlightMount.Shoulder => player.AvatarRig.ShoulderSocket,
                    _ => player.AvatarRig.LeftHandSocket
                };
                if (socket != null) return socket.position;
            }
            if (player.BodyVisual == null) return Eye;
            var local = Mount switch
            {
                FlashlightMount.Head => new Vector3(0f, .565f, .118f),
                FlashlightMount.Shoulder => new Vector3(-.160f, .21f, .089f),
                _ => FlashlightGrip
            };
            if (Mount != FlashlightMount.Hand)
            {
                Vector3 hip = Vector3.down * .36f;
                float crouch = player.CrouchPoseBlend;
                float tilt = ArenaModels.CrouchTorsoPitch * crouch - 90f * player.LieBlend;
                Vector3 shift = ArenaModels.CrouchTorsoOffset * crouch;
                if (player.IsHiding)
                {
                    hip = TravelerRig.Pivot;
                    (tilt, shift) = ArenaModels.CoverTorso(player.CoverPose);
                }
                local = hip + shift + Quaternion.Euler(tilt, 0f, 0f) * (local - hip);
                local = FollowTorso(local);
            }
            return player.BodyVisual.TransformPoint(local);
        }

        private void GetSightOrigins(Vector3 facing, out Vector3 rayOrigin, out Vector3 coneApex)
        {
            rayOrigin = Eye;
            coneApex = rayOrigin + DayConeOffset * facing;
            if (!FlashlightOn) return;
            Vector3 lens = MountPosition() + facing * FlashlightLensOffset;
            if (!ArenaCover.Blocks(rayOrigin, lens)) rayOrigin = lens;
            coneApex = rayOrigin;
        }

        private bool CanSeeFrom(Vector3 rayOrigin, Vector3 coneApex, Vector3 facing, Vector3 point,
            float sqrRadius, float coneCos, float night, ArenaDistrict.BuildingLight playerRoom)
        {
            point.y = rayOrigin.y;
            // With no beam at full night only a shared lit room can extend near sight.
            // Reject distant outdoor targets before scanning the building list.
            if (sqrRadius == 0f && playerRoom == null)
            {
                Vector3 offset = point - session.Player.transform.position;
                if (offset.x * offset.x + offset.z * offset.z >= NearNightRadius * NearNightRadius)
                    return false;
            }
            var targetRoom = session.BuildingAt(point);
            if (targetRoom != null && targetRoom.IsOn && playerRoom == targetRoom)
                return !ArenaCover.Blocks(rayOrigin, point);
            if (targetRoom != null && !targetRoom.IsOn && !FlashlightOn)
            {
                Vector3 roomNear = point - session.Player.transform.position;
                roomNear.y = 0f;
                float dist = roomNear.magnitude;
                float back = dist > .001f ? Vector3.Dot(roomNear / dist, facing) : 1f;
                float limit = Mathf.Lerp(3.0f, 2.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, -.85f, back)));
                return dist < limit && !ArenaCover.Blocks(rayOrigin, point);
            }
            if (night < .05f)
                return (WeatherHazeAmount <= 0f || (point - coneApex).sqrMagnitude < sqrRadius)
                    && !ArenaCover.Blocks(rayOrigin, point);
            Vector3 delta = point - coneApex;
            float sqrDistance = delta.sqrMagnitude;
            float forward = Vector3.Dot(facing, delta);
            if (forward > 0 && sqrDistance < sqrRadius && forward >= coneCos * Mathf.Sqrt(sqrDistance))
                return !ArenaCover.Blocks(rayOrigin, point);
            Vector3 near = point - session.Player.transform.position;
            near.y = 0f;
            float nearDistance = near.magnitude;
            float backDot = nearDistance > .001f ? Vector3.Dot(near / nearDistance, facing) : 1f;
            float backFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, -.85f, backDot));
            float nearRadius = NearbySightRadius * Mathf.Lerp(1f, .92f, backFactor);
            return nearDistance < nearRadius && !ArenaCover.Blocks(rayOrigin, point);
        }

        internal void ResetSight()
        {
            adaptedRoom = null;
            roomBlend = 0;
            resetExposure = true;
            ThreatProximity = 0;
            HasFlashlight = false;
            FlashlightOn = false;
            Battery = 100f;
            flashlight.enabled = false;
            flashlightRenderer.forceRenderingOff = true;
            hasSample = false;
            nextSample = 0;
        }

        private ContactShadows contacts;
        private ArenaDistrict.BuildingLight adaptedRoom;
        private float roomBlend;
        private bool resetExposure;

        // Retain the departing bounds only for shading. AI, rain and visibility use the actual room.
        private void AdaptToRoom(ArenaDistrict.BuildingLight room)
        {
            float target = room == null ? 0f : 1f;
            if (room != null) adaptedRoom = room;
            roomBlend = !VisualTrial.DoorLight || resetExposure || session.IntroPlaying
                ? target : Mathf.MoveTowards(roomBlend, target, Time.deltaTime * 3.5f);
            if (roomBlend <= 0 && room == null) adaptedRoom = null;
            resetExposure = false;
        }
        internal float ThreatProximity { get; private set; }
        internal bool CloseThreatAhead => ThreatProximity > 0;

        private void LateUpdate()
        {
            if (FlashlightOn && session.IsRunning && !session.IsCinematicPlaying && Time.deltaTime > 0f)
            {
                Battery = Mathf.Max(0f, Battery - BatteryDrainPerSecond * Time.deltaTime);
                if (Battery <= 0f)
                {
                    FlashlightOn = false;
                    hasSample = false;
                }
            }
            float night = NightBlend;
            if (VisualTrial.Lighting)
            {
                Shader.SetGlobalVector("_DistrictEffects", VisualTrial.ScreenEffects);
                Shader.SetGlobalVector("_DistrictFinish", new Vector4(
                    (int)RuntimeOptions.Effective, VisualTrial.Refinement, Time.time, session.IntroPlaying ? (session.Player.HasAnsweredPhone ? 2.2f : session.Player.IsWakingUp ? 3.4f : 4.6f) : 0f));
            }
            Vector3 facing = Facing;
            GetSightOrigins(facing, out Vector3 rayOrigin, out Vector3 coneApex);
            var currentRoom = session.CurrentBuilding;
            AdaptToRoom(currentRoom);
            UpdateLighting(night, facing, rayOrigin);
            if (session.State == EncounterSession.SessionState.Ready)
            {
                Shader.SetGlobalVector(SightOrigin, Vector4.zero);
                Shader.SetGlobalVector(SightForward, Vector4.zero);
                return;
            }

            // Keep the visibility mask close to moving edges without reraycasting a stationary view.
            bool fastSight = Application.platform == RuntimePlatform.WindowsPlayer
                && RuntimeOptions.Effective != RuntimeOptions.Quality.Economy;
            float threshold = fastSight ? .03f * .03f : .012f;
            if (!hasSample || (Time.time >= nextSample && (rayOrigin - sampledEye).sqrMagnitude > threshold))
            {
                nextSample = Time.time + (fastSight ? 1f / 100f : .075f);
                sampledEye = rayOrigin;
                hasSample = true;
                for (int i = 0; i < rayLengths.Length; i++)
                {
                    float distance = Mathf.Min(SightRadius, ArenaCover.StopDistance(rayOrigin, directions[i], SightRadius));
                    rayLengths[i] = new Color32((byte)Mathf.RoundToInt(distance * 255 / SightRadius), 0, 0, 255);
                }
                rayTexture.SetPixels32(rayLengths);
                rayTexture.Apply(false);
                Shader.SetGlobalTexture(SightRays, rayTexture);
            }

            GetSightLimits(night, out float radius, out float halfAngle);
            Shader.SetGlobalVector(SightOrigin, new Vector4(sampledEye.x, sampledEye.z, SightRadius, RayCount));
            Shader.SetGlobalVector(SightForward, new Vector4(facing.x, facing.z, CosDegrees(halfAngle - 6f), CosDegrees(halfAngle + 2f)));
            Shader.SetGlobalVector(SightLighting, new Vector4(radius, night, coneApex.x, coneApex.z));
            Vector3 playerPosition = session.Player.transform.position;
            float darkInterior = adaptedRoom != null && !adaptedRoom.IsOn ? roomBlend : 0f;
            float litInterior = adaptedRoom != null && adaptedRoom.IsOn ? roomBlend : 0f;
            Shader.SetGlobalVector(BuildingLightId, new Vector4(darkInterior, litInterior,
                FlashlightOn ? 1f : 0f, session.IntroPlaying ? 1f : 0f));
            Shader.SetGlobalVector(BuildingBoundsId, adaptedRoom != null
                ? new Vector4(adaptedRoom.Interior.center.x, adaptedRoom.Interior.center.z,
                    adaptedRoom.Interior.extents.x, adaptedRoom.Interior.extents.z)
                : Vector4.zero);
            Shader.SetGlobalVector(BuildingHeightId, adaptedRoom != null
                ? new Vector4(adaptedRoom.Interior.min.y, adaptedRoom.Interior.max.y, roomBlend, currentRoom != null ? 1 : 0) : Vector4.zero);
            Vector3 rescue = session.RescuePoint;
            float elevated = playerPosition.y >= 4.5f ? 1f : 0f;
            Shader.SetGlobalVector(BeaconId, new Vector4(rescue.x, rescue.z, session.PowerOn ? 1f : 0f, elevated));
            float noLampDarkness = FlashlightOn ? 0f : night;
            Shader.SetGlobalVector(NearSight, new Vector4(playerPosition.x, playerPosition.z, NearbySightRadius, 0f));
            Shader.SetGlobalVector(DarkHaze, new Vector4(noLampDarkness, 0f, night, 0f));
            Shader.SetGlobalVector(WeatherHaze, new Vector4(WeatherHazeAmount,
                Mathf.Max(session.CurrentTheme == ArenaDistrict.Theme.BotanicalGarden ? 1f : 0f, 2f * session.Storm),
                VisualTrial.Stage >= 6 ? 1f : 0f, session.Lightning));
            Bounds ground = session.GroundBounds;
            Shader.SetGlobalVector(ArenaEdges, new Vector4(ground.center.x, ground.center.z, ground.extents.x, ground.extents.z));

            float sqrRadius = radius * radius;
            float coneCos = CosDegrees(halfAngle);
            // Cache a shoulder cue for the next camera update during the existing sight pass.
            ThreatProximity = 0;
            bool checkShoulder = VisualTrial.CameraWork && !RuntimeOptions.Steady && session.ArenaCamera;
            Vector3 heading = checkShoulder
                ? Vector3.ProjectOnPlane(session.ArenaCamera.transform.forward, Vector3.up).normalized
                : Vector3.zero;
            Vector3 origin = checkShoulder ? session.Player.transform.position : Vector3.zero;
            var active = session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                Vector3 position = enemy.transform.position;
                enemy.SetPlayerVisibility(CanSeeFrom(rayOrigin, coneApex, facing, position, sqrRadius, coneCos, night, currentRoom));
                if (!checkShoulder || ThreatProximity >= 1 || !enemy.VisibleToPlayer) continue;
                Vector3 delta = position - origin;
                if (delta.sqrMagnitude < 14f && Vector3.Dot(delta, heading) > .15f)
                    ThreatProximity = Mathf.Max(ThreatProximity, Mathf.InverseLerp(14f, 4f, delta.sqrMagnitude));
            }
            if ((VisualTrial.Contacts || VisualTrial.Horde || VisualTrial.Stage >= 5) && session.ArenaCamera != null && session.Ground != null)
                (contacts ??= new ContactShadows()).Draw(session);
        }

        private float beamExposure;

        private void UpdateLighting(float night, Vector3 facing, Vector3 lampPosition)
        {
            bool intro = session.IntroPlaying;
            float elapsed = session.Elapsed;
            float morning = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, MorningEnd, elapsed));
            float descent = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MorningEnd, NightStart, elapsed));
            float elevation = Mathf.Lerp(42f, 62f, morning) * (1f - descent);
            elevation = Mathf.Lerp(elevation, 30f, night);
            float azimuth = Mathf.Lerp(-75f, 75f, Mathf.InverseLerp(0f, NightStart, elapsed));
            Quaternion rotation = Quaternion.Euler(elevation, azimuth, 0f);
            Vector3 direction = rotation * Vector3.back;
            float warmth = Mathf.Max((1f - morning) * .55f, Mathf.InverseLerp(60f, NightStart, elapsed));
            Shader.SetGlobalVector(SunDirection, new Vector4(direction.x, direction.y, direction.z, warmth));

            if (session.Sun != null)
            {
                session.Sun.transform.rotation = rotation;
                var sunColor = Color.Lerp(Color.Lerp(MorningLight, Daylight, morning), SunsetLight, warmth * morning);
                sunColor = Color.Lerp(sunColor, new Color(.68f, .78f, 1f), WeatherHazeAmount * .50f);
                session.Sun.color = Color.Lerp(sunColor, new Color(.78f, .86f, 1f), night);
                float daylightIntensity = intro ? .72f : Mathf.Lerp(1.25f, 1.45f, morning);
                session.Sun.intensity = Mathf.Lerp(daylightIntensity * (1f - WeatherHazeAmount * .34f), .36f, night);
                session.Sun.shadowStrength = Mathf.Lerp(intro ? .14f : Mathf.Lerp(.30f, .40f, morning), .12f, night)
                    * (1f - WeatherHazeAmount * .45f);
                session.Sun.enabled = true;
            }
            var ambient = Color.Lerp(new Color(.56f, .60f, .67f), new Color(.28f, .34f, .44f), night);
            if (VisualTrial.StreetLighting && night > 0f)
            {
                // Cool skylight separates rooftops and shoulders from the dark side of the street.
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Color.Lerp(ambient, new Color(.39f, .48f, .61f), night);
                RenderSettings.ambientEquatorColor = Color.Lerp(ambient, new Color(.334f, .37f, .43f), night);
                RenderSettings.ambientGroundColor = Color.Lerp(ambient, new Color(.215f, .235f, .27f), night);
            }
            else
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = ambient;
            }

            session.UpdateRoomLamps(night);
            bool indoors = session.CurrentBuilding != null;
            session.Player.SetIndoorShadows(indoors);
            float localLight = session.PowerOn ? Mathf.Max(night, .85f) : night;
            nearbyLight.enabled = roomBlend < 1f && localLight > 0f;
            if (VisualTrial.DoorLight)
                nearbyLight.color = Color.Lerp(new Color(.48f, .62f, .86f), new Color(.92f, .80f, .66f), roomBlend);
            nearbyLight.range = NearbySightRadius + (session.PowerOn ? 5f : 3f);
            nearbyLight.intensity = (session.PowerOn ? 1.75f : 1.55f) * localLight * (1f - roomBlend);
            // Keep the point light away from the crown to avoid a clipped highlight at night.
            if (nearbyLight.enabled)
                nearbyLight.transform.position = session.Player.transform.position
                    + Vector3.up * (VisualTrial.StreetLighting ? 2.18f : .85f);
            flashlight.enabled = FlashlightOn && !session.ThrowingLight;
            flashlightRenderer.forceRenderingOff = !flashlight.enabled;
            if (!flashlight.enabled)
            {
                beamExposure = 0f;
                return;
            }
            float fov = BeamFieldOfView;
            flashlight.range = BeamRadius;
            flashlight.spotAngle = fov + 8f;
            flashlight.innerSpotAngle = fov - 16f;
            Quaternion aim = Quaternion.LookRotation(facing - Vector3.up * .10f);
            // Adapt to nearby panes and walls without feeding exposure back into AI visibility.
            Vector3 axis = aim * Vector3.forward;
            float distance = ArenaCover.StopDistance(lampPosition, axis, 5f);
            if (indoors && distance > 2.1f && distance < 5f)
            {
                // The edge of a wide beam can reach a near wall before its centre does.
                var offset = Quaternion.AngleAxis(fov * .40f, Vector3.up);
                float left = ArenaCover.StopDistance(lampPosition, Quaternion.Inverse(offset) * axis, 5f);
                float right = ArenaCover.StopDistance(lampPosition, offset * axis, 5f);
                float nearest = Mathf.Min(distance, Mathf.Min(left, right));
                // Let a long sightline stay bright when only the edges graze a doorway.
                distance = Mathf.Lerp(nearest, distance, Mathf.InverseLerp(4f, 5f, distance));
            }
            float target = Mathf.SmoothStep(.028f, 1f, Mathf.InverseLerp(2.1f, 5f, distance));
            float response = target < beamExposure ? (indoors ? 48f : 22f) : 8f;
            beamExposure = beamExposure <= 0f ? target :
                Mathf.Lerp(beamExposure, target, 1f - Mathf.Exp(-response * Time.deltaTime));
            float low = Mathf.InverseLerp(20f, 0f, Battery);
            float pulse = RuntimeOptions.Steady ? 0f : .035f * Mathf.Sin(Time.time * 3.2f);
            flashlight.intensity = BeamIntensity * beamExposure * (1f - low * (.18f + pulse));
            flashlight.transform.SetPositionAndRotation(lampPosition, aim);
            Transform body = session.Player.BodyVisual;
            if (flashlightRenderer.sharedMaterial == null && body != null && body.TryGetComponent<Renderer>(out var bodyRenderer))
                flashlightRenderer.sharedMaterial = bodyRenderer.sharedMaterial;
            var camera = session.ArenaCamera;
            bool firstPerson = camera != null && camera.TryGetComponent<FollowCamera>(out var view)
                && view.Mode == FollowCamera.CameraMode.FirstPerson;
            if (firstPerson && HoldingFlashlight)
            {
                flashlightModel.sharedMesh = ArenaModels.HandheldFlashlight;
                var viewTransform = camera.transform;
                flashlightModel.transform.SetPositionAndRotation(viewTransform.TransformPoint(new Vector3(-.15f, -.15f, .39f)),
                    viewTransform.rotation);
            }
            else
            {
                flashlightModel.sharedMesh = ArenaModels.Flashlight;
                flashlightModel.transform.SetPositionAndRotation(MountPosition(), aim);
            }
            flashlightRenderer.forceRenderingOff = firstPerson && !HoldingFlashlight;
        }

        private void OnDestroy()
        {
            contacts?.Release();
            Shader.SetGlobalVector(SightOrigin, Vector4.zero);
            Shader.SetGlobalVector(SightForward, Vector4.zero);
            Shader.SetGlobalVector(DarkHaze, Vector4.zero);
            Shader.SetGlobalVector(BuildingLightId, Vector4.zero);
            Shader.SetGlobalVector(BuildingBoundsId, Vector4.zero);
            Shader.SetGlobalVector(BuildingHeightId, Vector4.zero);
            Shader.SetGlobalVector(BeaconId, Vector4.zero);
            if (rayTexture != null) Destroy(rayTexture);
        }
    }
}

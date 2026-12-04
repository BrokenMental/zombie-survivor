using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(EncounterSession))]
    [DefaultExecutionOrder(15)]
    public sealed class PlayerVision : MonoBehaviour
    {
        public const float SightRadius = 32f;
        public const float FieldOfView = 120f;
        private const float DayConeOffset = .36f;
        private const float FlashlightHeelOffset = -.32f;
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
        private static readonly int SunDirection = Shader.PropertyToID("_SurvivorSunDirection");
        private static readonly int ArenaEdges = Shader.PropertyToID("_SurvivorArenaEdges");
        private static readonly Color MorningLight = new Color(1f, .74f, .53f);
        private static readonly Color Daylight = new Color(1f, .94f, .84f);
        private static readonly Color SunsetLight = new Color(1f, .48f, .24f);

        private readonly Color32[] rayLengths = new Color32[RayCount];
        private readonly Vector3[] directions = new Vector3[RayCount];
        private EncounterSession session;
        private Light flashlight;
        private Texture2D rayTexture;
        private Vector3 sampledEye;
        private float nextSample;
        private bool hasSample;

        private Vector3 Eye => session.Player.transform.position + Vector3.up * .55f;
        private float NightBlend => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SunsetStart, NightStart, session.Elapsed));

        public string TimeOfDay => session.Elapsed switch
        {
            < MorningEnd => "Morning",
            < SunsetStart => "Day",
            < NightStart => "Sunset",
            _ => "Night / Flashlight"
        };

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

        public bool CanSee(Vector3 point)
        {
            float night = NightBlend;
            Vector3 facing = Facing;
            GetSightLimits(night, out float radius, out float halfAngle);
            GetSightOrigins(night, facing, out Vector3 rayOrigin, out Vector3 coneApex);
            return CanSeeFrom(rayOrigin, coneApex, facing, point, radius * radius, CosDegrees(halfAngle));
        }

        private static float CosDegrees(float degrees) => Mathf.Cos(degrees * Mathf.Deg2Rad);

        private static void GetSightLimits(float night, out float radius, out float halfAngle)
        {
            radius = Mathf.Lerp(SightRadius, FlashlightRadius, night);
            halfAngle = Mathf.Lerp(FieldOfView, FlashlightFieldOfView, night) * .5f;
        }

        private void GetSightOrigins(float night, Vector3 facing, out Vector3 rayOrigin, out Vector3 coneApex)
        {
            Vector3 eye = Eye;
            // The heel offset stays inside the player's collision body, including when backed against a wall.
            Vector3 rear = eye + facing * FlashlightHeelOffset;
            rayOrigin = Vector3.Lerp(eye, rear, night);
            coneApex = Vector3.Lerp(eye + facing * DayConeOffset, rear, night);
        }

        private static bool CanSeeFrom(Vector3 rayOrigin, Vector3 coneApex, Vector3 facing, Vector3 point,
            float sqrRadius, float coneCos)
        {
            point.y = rayOrigin.y;
            Vector3 delta = point - coneApex;
            float sqrDistance = delta.sqrMagnitude;
            if (sqrDistance > sqrRadius) return false;
            float forward = Vector3.Dot(facing, delta);
            if (forward <= 0 || forward < coneCos * Mathf.Sqrt(sqrDistance)) return false;
            return !ArenaCover.Blocks(rayOrigin, point);
        }

        internal void ResetSight()
        {
            hasSample = false;
            nextSample = 0;
        }

        private void LateUpdate()
        {
            float night = NightBlend;
            Vector3 facing = Facing;
            GetSightOrigins(night, facing, out Vector3 rayOrigin, out Vector3 coneApex);
            UpdateLighting(night, facing, rayOrigin);
            if (session.State == EncounterSession.SessionState.Ready)
            {
                Shader.SetGlobalVector(SightOrigin, Vector4.zero);
                Shader.SetGlobalVector(SightForward, Vector4.zero);
                return;
            }

            if (!hasSample || (Time.time >= nextSample && (rayOrigin - sampledEye).sqrMagnitude > .012f))
            {
                nextSample = Time.time + .075f;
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
            Shader.SetGlobalVector(SightOrigin, new Vector4(sampledEye.x, sampledEye.z, SightRadius, 1));
            Shader.SetGlobalVector(SightForward, new Vector4(facing.x, facing.z, CosDegrees(halfAngle - 6f), CosDegrees(halfAngle + 2f)));
            Shader.SetGlobalVector(SightLighting, new Vector4(radius, night, coneApex.x, coneApex.z));
            Bounds ground = session.GroundBounds;
            Shader.SetGlobalVector(ArenaEdges, new Vector4(ground.center.x, ground.center.z, ground.extents.x, ground.extents.z));

            float sqrRadius = radius * radius;
            float coneCos = CosDegrees(halfAngle);
            var active = session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                enemy.SetPlayerVisibility(CanSeeFrom(rayOrigin, coneApex, facing, enemy.transform.position, sqrRadius, coneCos));
            }
        }

        private void UpdateLighting(float night, Vector3 facing, Vector3 lampPosition)
        {
            float elapsed = session.Elapsed;
            float morning = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, MorningEnd, elapsed));
            float descent = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MorningEnd, NightStart, elapsed));
            float elevation = Mathf.Lerp(14f, 58f, morning) * (1f - descent);
            elevation -= 8f * night;
            float azimuth = Mathf.Lerp(-75f, 75f, Mathf.InverseLerp(0f, NightStart, elapsed));
            Quaternion rotation = Quaternion.Euler(elevation, azimuth, 0f);
            Vector3 direction = rotation * Vector3.back;
            float warmth = Mathf.Max((1f - morning) * .55f, Mathf.InverseLerp(60f, NightStart, elapsed));
            Shader.SetGlobalVector(SunDirection, new Vector4(direction.x, direction.y, direction.z, warmth));

            if (session.Sun != null)
            {
                session.Sun.transform.rotation = rotation;
                session.Sun.color = Color.Lerp(Color.Lerp(MorningLight, Daylight, morning), SunsetLight, warmth * morning);
                session.Sun.intensity = Mathf.Lerp(.85f, 1.2f, morning) * (1f - night);
                session.Sun.enabled = night < 1f;
            }

            flashlight.enabled = night > 0f;
            if (!flashlight.enabled) return;
            flashlight.intensity = 32f * night;
            flashlight.transform.SetPositionAndRotation(lampPosition, Quaternion.LookRotation(facing - Vector3.up * .10f));
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(SightOrigin, Vector4.zero);
            Shader.SetGlobalVector(SightForward, Vector4.zero);
            if (rayTexture != null) Destroy(rayTexture);
        }
    }
}

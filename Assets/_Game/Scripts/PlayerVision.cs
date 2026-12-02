using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(EncounterSession))]
    [DefaultExecutionOrder(15)]
    public sealed class PlayerVision : MonoBehaviour
    {
        public const float SightRadius = 32f;
        public const float FieldOfView = 120f;
        private const int RayCount = 256;
        private static readonly float SightCosHalfAngle = Mathf.Cos(FieldOfView * .5f * Mathf.Deg2Rad);
        private static readonly float ConeInnerCos = Mathf.Cos((FieldOfView * .5f - 6f) * Mathf.Deg2Rad);
        private static readonly float ConeOuterCos = Mathf.Cos((FieldOfView * .5f + 2f) * Mathf.Deg2Rad);
        private static readonly int SightOrigin = Shader.PropertyToID("_SurvivorSightOrigin");
        private static readonly int SightForward = Shader.PropertyToID("_SurvivorSightForward");
        private static readonly int SightRays = Shader.PropertyToID("_SurvivorSightRays");

        private readonly Color32[] rayLengths = new Color32[RayCount];
        private readonly Vector3[] directions = new Vector3[RayCount];
        private EncounterSession session;
        private Texture2D rayTexture;
        private Vector3 sampledEye;
        private float nextSample;
        private bool hasSample;

        private Vector3 Eye => session.Player.transform.position + Vector3.up * .55f;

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

        public bool CanSee(Vector3 point) => CanSeeFrom(Eye, Facing, point);

        private static bool CanSeeFrom(Vector3 eye, Vector3 facing, Vector3 point)
        {
            point.y = eye.y;
            Vector3 delta = point - eye;
            float sqrDistance = delta.sqrMagnitude;
            if (sqrDistance > SightRadius * SightRadius) return false;
            if (sqrDistance > .01f && Vector3.Dot(facing, delta / Mathf.Sqrt(sqrDistance)) < SightCosHalfAngle)
                return false;
            return !ArenaCover.Blocks(eye, point);
        }

        internal void ResetSight()
        {
            hasSample = false;
            nextSample = 0;
        }

        private void LateUpdate()
        {
            if (session.State == EncounterSession.SessionState.Ready)
            {
                Shader.SetGlobalVector(SightOrigin, Vector4.zero);
                Shader.SetGlobalVector(SightForward, Vector4.zero);
                return;
            }

            Vector3 eye = Eye;
            if (!hasSample || (Time.time >= nextSample && (eye - sampledEye).sqrMagnitude > .012f))
            {
                nextSample = Time.time + .075f;
                sampledEye = eye;
                hasSample = true;
                for (int i = 0; i < rayLengths.Length; i++)
                {
                    float distance = Mathf.Min(SightRadius, ArenaCover.StopDistance(eye, directions[i], SightRadius));
                    rayLengths[i] = new Color32((byte)Mathf.RoundToInt(distance * 255 / SightRadius), 0, 0, 255);
                }
                rayTexture.SetPixels32(rayLengths);
                rayTexture.Apply(false);
                Shader.SetGlobalTexture(SightRays, rayTexture);
                Shader.SetGlobalVector(SightOrigin, new Vector4(eye.x, eye.z, SightRadius, 1));
            }

            Vector3 facing = Facing;
            Shader.SetGlobalVector(SightForward, new Vector4(facing.x, facing.z, ConeInnerCos, ConeOuterCos));

            var active = session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                enemy.SetPlayerVisibility(CanSeeFrom(eye, facing, enemy.transform.position));
            }
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(SightOrigin, Vector4.zero);
            Shader.SetGlobalVector(SightForward, Vector4.zero);
            if (rayTexture != null) Destroy(rayTexture);
        }
    }
}

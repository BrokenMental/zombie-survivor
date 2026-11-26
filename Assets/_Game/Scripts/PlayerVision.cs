using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(EncounterSession))]
    [DefaultExecutionOrder(15)]
    public sealed class PlayerVision : MonoBehaviour
    {
        public const float SightRadius = 32f;
        private const int RayCount = 256;
        private static readonly int SightOrigin = Shader.PropertyToID("_SurvivorSightOrigin");
        private static readonly int SightRays = Shader.PropertyToID("_SurvivorSightRays");

        private readonly Color32[] rayLengths = new Color32[RayCount];
        private readonly Vector3[] directions = new Vector3[RayCount];
        private EncounterSession session;
        private Texture2D rayTexture;
        private Vector3 sampledEye;
        private float nextSample;
        private bool hasSample;

        private Vector3 Eye => session.Player.transform.position + Vector3.up * .55f;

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

        public bool CanSee(Vector3 point)
        {
            Vector3 eye = Eye;
            point.y = eye.y;
            return (point - eye).sqrMagnitude <= SightRadius * SightRadius && !ArenaCover.Blocks(eye, point);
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

            foreach (var enemy in session.Enemies)
                if (enemy.gameObject.activeSelf) enemy.SetPlayerVisibility(CanSee(enemy.transform.position));
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(SightOrigin, Vector4.zero);
            if (rayTexture != null) Destroy(rayTexture);
        }
    }
}

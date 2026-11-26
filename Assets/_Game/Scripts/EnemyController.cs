using UnityEngine;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(Health))]
    public sealed class EnemyController : MonoBehaviour
    {
        public Health Health { get; private set; }
        private EncounterSession session;
        private EnemySettings settings;
        public EnemySettings Definition => settings;
        private MaterialPropertyBlock appearance;
        [SerializeField] private bool useCharacterModel;
        private MeshFilter model;
        private EnemySettings.EnemyKind modelKind;
        private float walkPhase;
        private Renderer modelRenderer;
        private bool alive;
        private const float SightInterval = .16f;
        private const float HitLookDuration = .65f;
        private float sightDot;
        private float nextSight;
        private float nextWanderTurn;
        private float lookTowardHitUntil;
        private Vector3 lastSeenPlayer;
        private Vector3 wanderHeading;
        public bool IsChasing { get; private set; }
        public bool VisibleToPlayer { get; private set; }

        private void Awake()
        {
            Health = GetComponent<Health>();
            Health.Died += OnDeath;
            model = GetComponent<MeshFilter>();
            modelRenderer = GetComponent<Renderer>();
            modelRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        private void OnDestroy() { if (Health != null) Health.Died -= OnDeath; }

        public void Spawn(EncounterSession owner, EnemySettings data, Vector3 position)
        {
            session = owner;
            settings = data;
            transform.position = position;
            Health.ResetHealth(data.health, 0);
            alive = true;
            IsChasing = false;
            walkPhase = 0;
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            wanderHeading = transform.forward;
            nextWanderTurn = Time.time + Random.Range(1.2f, 2.6f);
            lookTowardHitUntil = 0;
            nextSight = Time.time + Random.Range(0f, SightInterval);
            sightDot = Mathf.Cos(data.fieldOfView * .5f * Mathf.Deg2Rad);
            if (appearance == null) appearance = new MaterialPropertyBlock();
            if (useCharacterModel)
            {
                modelKind = data == owner.FastSettings ? EnemySettings.EnemyKind.Runner : data.kind;
                model.sharedMesh = ArenaModels.ZombiePose(modelKind, 0, ref walkPhase);
                appearance.SetColor("_BaseColor", Color.Lerp(Color.white, data.color, .2f));
            }
            else appearance.SetColor("_BaseColor", data.color);
            modelRenderer.SetPropertyBlock(appearance);
            SetPlayerVisibility(owner.Vision == null || owner.Vision.CanSee(position));
            gameObject.SetActive(true);
        }

        internal void SetPlayerVisibility(bool visible)
        {
            VisibleToPlayer = visible;
            modelRenderer.forceRenderingOff = !visible;
        }

        internal void FaceEntrance(Vector3 point)
        {
            Vector3 direction = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (direction.sqrMagnitude < .01f) return;
            wanderHeading = direction.normalized;
            transform.forward = wanderHeading;
        }

        private void Update()
        {
            if (!alive || session == null || !session.IsRunning) return;
            Vector3 position = transform.position;
            Vector3 playerPosition = session.Player.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(playerPosition - position, Vector3.up);
            if (Time.time >= nextSight)
            {
                nextSight = Time.time + SightInterval;
                bool visible = CanSee(playerPosition);
                if (visible) lastSeenPlayer = playerPosition;
                if (IsChasing && !visible) nextWanderTurn = lookTowardHitUntil;
                IsChasing = visible;
            }

            if (!IsChasing && Time.time >= nextWanderTurn) ChooseWanderHeading();
            Vector3 heading = IsChasing
                ? Vector3.ProjectOnPlane(lastSeenPlayer - position, Vector3.up)
                : wanderHeading;
            if (heading.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 540f * Time.deltaTime);
                float distance = settings.speed * Time.deltaTime * (IsChasing ? 1f : .45f);
                if (IsChasing && delta.sqrMagnitude <= settings.sprintDistance * settings.sprintDistance)
                    distance *= settings.sprintMultiplier;
                if (IsChasing) distance = Mathf.Min(distance, heading.magnitude);
                Vector3 direction = Vector3.ClampMagnitude(transform.forward + Separation(position), 1);
                Vector3 moved = ArenaCover.Move(position, direction * distance, session.GroundBounds);
                transform.position = moved;
                if (!IsChasing && Time.time >= lookTowardHitUntil && Vector3.Dot(transform.forward, wanderHeading) > .98f
                    && (moved - position).sqrMagnitude < distance * distance * .12f)
                    ChooseWanderHeading();
            }

            if (useCharacterModel)
            {
                Mesh pose = ArenaModels.ZombiePose(modelKind, Vector3.Distance(position, transform.position), ref walkPhase);
                if (model.sharedMesh != pose) model.sharedMesh = pose;
            }

            if (delta.sqrMagnitude <= settings.contactRadius * settings.contactRadius && Mathf.Abs(playerPosition.y - position.y) < .95f)
            {
                if (!ArenaCover.Blocks(position, playerPosition)) session.PlayerHealth.TakeDamage(settings.contactDamage);
            }
        }

        internal void TakeHit(int damage, Vector3 source)
        {
            if (!alive || !Health.TakeDamage(damage) || Health.IsDead) return;
            Vector3 towardSource = Vector3.ProjectOnPlane(source - transform.position, Vector3.up);
            if (towardSource.sqrMagnitude < .0001f) return;
            wanderHeading = towardSource.normalized;
            transform.forward = wanderHeading;
            lookTowardHitUntil = Time.time + HitLookDuration;
            nextWanderTurn = lookTowardHitUntil;
            nextSight = 0;
        }

        public bool CanSee(Vector3 point)
        {
            Vector3 position = transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(point - position, Vector3.up);
            return alive && delta.sqrMagnitude <= settings.sightDistance * settings.sightDistance
                && (delta.sqrMagnitude < .01f || Vector3.Dot(transform.forward, delta.normalized) >= sightDot)
                && !ArenaCover.Blocks(position, point);
        }

        private void ChooseWanderHeading()
        {
            nextWanderTurn = Time.time + Random.Range(1.2f, 2.6f);
            float turn = Random.Range(45f, 130f) * (Random.value < .5f ? -1f : 1f);
            wanderHeading = Quaternion.Euler(0, turn, 0) * wanderHeading;
        }

        private Vector3 Separation(Vector3 position)
        {
            Vector3 separation = Vector3.zero;
            foreach (var other in session.Enemies)
            {
                if (other == this || !other.gameObject.activeSelf) continue;
                Vector3 away = position - other.transform.position;
                away.y = 0;
                float distance = away.sqrMagnitude;
                if (distance > .001f && distance < 1f) separation += away.normalized * (1f - distance);
            }
            return separation;
        }

        private void OnDeath()
        {
            if (!alive) return;
            alive = false;
            IsChasing = false;
            session.RegisterKill();
            gameObject.SetActive(false);
        }
    }
}

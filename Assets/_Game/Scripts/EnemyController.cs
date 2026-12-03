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
        private Vector3 heardPosition;
        private float heardUntil;
        private ArenaDistrict.Shelter shelter;
        private bool inShelter;
        private bool alignedWithDoor;
        private Vector3 detour;
        private bool hasDetour;
        private const float AttackWindup = .24f;
        private const float AttackDuration = .48f;
        private float attackStarted;
        private bool attackPending;
        public bool IsChasing { get; private set; }
        public bool IsInvestigating => alive && Time.time < heardUntil;
        public bool VisibleToPlayer { get; private set; }
        internal int ActiveIndex = -1;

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
            inShelter = false;
            alignedWithDoor = false;
            hasDetour = false;
            heardUntil = 0;
            walkPhase = 0;
            attackStarted = float.NegativeInfinity;
            attackPending = false;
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
            owner.RegisterActiveEnemy(this);
        }

        internal void SetPlayerVisibility(bool visible)
        {
            VisibleToPlayer = visible;
            modelRenderer.forceRenderingOff = !visible;
        }

        internal void HideIn(ArenaDistrict.Shelter source)
        {
            shelter = source;
            inShelter = true;
        }

        internal void Hear(Vector3 source, float range)
        {
            float distance = (source - transform.position).sqrMagnitude;
            if (distance > range * range) return;
            if (distance > range * range * .56f && ArenaCover.Blocks(transform.position, source)) return;
            heardPosition = source;
            heardUntil = Time.time + 11f;
        }

        private void Update()
        {
            if (!alive || session == null || !session.IsRunning) return;
            Vector3 position = transform.position;
            Vector3 playerPosition = session.Player.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(playerPosition - position, Vector3.up);
            float attackAge = Time.time - attackStarted;
            if (attackPending || attackAge < AttackDuration)
            {
                if (useCharacterModel)
                    model.sharedMesh = ArenaModels.ZombieAttackPose(modelKind, attackAge / AttackDuration);
                if (attackPending && attackAge >= AttackWindup)
                {
                    attackPending = false;
                    if (InAttackRange(position, playerPosition, delta)
                        && (delta.sqrMagnitude < .0001f || Vector3.Dot(transform.forward, delta.normalized) >= .25f))
                        session.PlayerHealth.TakeDamage(settings.contactDamage);
                }
                return;
            }
            if (InAttackRange(position, playerPosition, delta))
            {
                attackStarted = Time.time;
                attackPending = true;
                if (delta.sqrMagnitude > .0001f) transform.forward = delta;
                return;
            }
            if (Time.time >= nextSight)
            {
                nextSight = Time.time + SightInterval;
                bool visible = CanSee(playerPosition);
                if (visible) lastSeenPlayer = playerPosition;
                if (IsChasing && !visible) nextWanderTurn = lookTowardHitUntil;
                IsChasing = visible;
            }

            bool turningTowardImpact = Time.time < lookTowardHitUntil;
            bool alerted = IsChasing || (IsInvestigating && !turningTowardImpact);
            if (!alerted && Time.time >= nextWanderTurn) ChooseWanderHeading();
            Vector3 heading = alerted ? AlertedHeading(position) : wanderHeading;
            if (!alerted && !turningTowardImpact && inShelter
                && (position - shelter.Center).sqrMagnitude > (shelter.Indoors ? 3.3f : 1.8f))
                heading = Vector3.ProjectOnPlane(shelter.Center - position, Vector3.up);
            if (heading.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 540f * Time.deltaTime);
                float distance = settings.speed * Time.deltaTime * (alerted ? 1f : .45f);
                if (IsChasing && delta.sqrMagnitude <= settings.sprintDistance * settings.sprintDistance)
                    distance *= settings.sprintMultiplier;
                if (alerted) distance = Mathf.Min(distance, heading.magnitude);
                Vector3 forward = transform.forward;
                Vector3 direction = Vector3.ClampMagnitude(forward + session.ComputeSeparation(this, position), 1);
                Vector3 moved = ArenaCover.Move(position, direction * distance, session.GroundBounds);
                transform.position = moved;
                float movedSqr = (moved - position).sqrMagnitude;
                if (!alerted && Time.time >= lookTowardHitUntil && Vector3.Dot(forward, wanderHeading) > .98f
                    && movedSqr < distance * distance * .12f)
                    ChooseWanderHeading();
                if (useCharacterModel)
                {
                    float step = movedSqr > 0 ? Mathf.Sqrt(movedSqr) : 0;
                    Mesh pose = ArenaModels.ZombiePose(modelKind, step, ref walkPhase);
                    if (model.sharedMesh != pose) model.sharedMesh = pose;
                }
            }
            else if (useCharacterModel)
            {
                Mesh pose = ArenaModels.ZombiePose(modelKind, 0, ref walkPhase);
                if (model.sharedMesh != pose) model.sharedMesh = pose;
            }

        }

        private bool InAttackRange(Vector3 position, Vector3 playerPosition, Vector3 delta) =>
            delta.sqrMagnitude <= settings.contactRadius * settings.contactRadius
            && Mathf.Abs(playerPosition.y - position.y) < .95f && !ArenaCover.Blocks(position, playerPosition);

        private Vector3 AlertedHeading(Vector3 position)
        {
            Vector3 goal = IsChasing ? lastSeenPlayer : heardPosition;
            if (inShelter)
            {
                if ((position - shelter.Exit).sqrMagnitude <= .85f)
                    inShelter = false;
                else if (!IsChasing || ArenaCover.Blocks(position, goal))
                {
                    if (shelter.Indoors && (position - shelter.DoorApproach).sqrMagnitude < .45f) alignedWithDoor = true;
                    goal = shelter.Indoors && !alignedWithDoor ? shelter.DoorApproach : shelter.Exit;
                }
            }

            Vector3 heading = Vector3.ProjectOnPlane(goal - position, Vector3.up);
            if (heading.sqrMagnitude <= .04f) return Vector3.zero;
            if (!ArenaCover.FindObstacle(position, heading.normalized, Mathf.Min(heading.magnitude, 14f), out var hit))
            {
                hasDetour = false;
                return heading;
            }

            if (!hasDetour || (position - detour).sqrMagnitude < .4f)
            {
                Vector3 side = Vector3.Cross(Vector3.up, hit.normal).normalized;
                if (side == Vector3.zero) return heading;
                Bounds wall = hit.collider.bounds;
                float halfWidth = Mathf.Abs(side.x) * wall.extents.x + Mathf.Abs(side.z) * wall.extents.z;
                Vector3 edge = hit.point + hit.normal * .85f;
                edge += side * Vector3.Dot(wall.center - edge, side);
                Vector3 a = edge + side * (halfWidth + .8f);
                Vector3 b = edge - side * (halfWidth + .8f);
                detour = (position - a).sqrMagnitude + (goal - a).sqrMagnitude
                    <= (position - b).sqrMagnitude + (goal - b).sqrMagnitude ? a : b;
                detour.y = position.y;
                hasDetour = true;
            }
            return detour - position;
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

        private void OnDeath()
        {
            if (!alive) return;
            alive = false;
            IsChasing = false;
            session.UnregisterActiveEnemy(this);
            session.RegisterKill();
            gameObject.SetActive(false);
        }
    }
}

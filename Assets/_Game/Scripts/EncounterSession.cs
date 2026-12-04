using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [DefaultExecutionOrder(-5)]
    public sealed class EncounterSession : MonoBehaviour
    {
        public enum SessionState { Ready, Playing, Won, Lost }
        public const float SurvivalDuration = 180;
        public const float ArenaHalfSize = 120f;
        private static readonly Color HealthTrack = new Color(.13f, .18f, .24f, .80f);
        private static readonly Color HealthFill = new Color(.98f, .40f, .43f);
        public PlayerController Player;
        public Camera ArenaCamera;
        public Light Sun;
        public Collider Ground;
        public EnemyController EnemyPrefab;
        public EnemySettings Settings;
        public EnemySettings FastSettings;
        public EnemySettings BruteSettings;
        public EnemySettings AmbusherSettings;
        public WaveSettings Waves;
        public WeaponController Weapons;
        public Health PlayerHealth { get; private set; }
        public PlayerVision Vision { get; private set; }
        public Bounds GroundBounds { get; private set; }
        public bool ShowCombatDiagnostics => rangeOverlay != null && rangeOverlay.DiagnosticsVisible;
        public SessionState State { get; private set; }
        public bool SettingsOpen { get; private set; }
        public bool MapOpen { get; private set; }
        public bool IsRunning => State == SessionState.Playing && !SettingsOpen && !MapOpen;
        internal bool ShowsInteractionControl => IsRunning && FindInteraction().prompt != null;
        internal bool ShowsPickupControl => IsRunning && (Elapsed < pickupNoticeUntil || FindPickup().prompt != null);
        public ArenaDistrict.Theme CurrentTheme { get; private set; }
        public bool CanAdvance => State == SessionState.Won && CurrentTheme != ArenaDistrict.Theme.BotanicalGarden;
        public Vector3 RescuePoint => ArenaDistrict.RescuePoint(GroundBounds);
        public WaveSettings.Phase CurrentWave => Waves.At(Elapsed);
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        public int SpawnedCount => spawnCount;
        public int DeferredSpawns { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        internal List<EnemyController> ActiveEnemies => activeEnemies;
        public int ActiveCount => activeEnemies.Count;
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<EnemyController> activeEnemies = new List<EnemyController>(128);
        private const float GridCellSize = 2f;
        private const float InvGridCellSize = 1f / GridCellSize;
        private int gridWidth;
        private int gridDepth;
        private Vector3 gridOrigin;
        private int[] gridHead;
        private int[] gridNext = new int[128];
        private Vector3[] gridPositions = new Vector3[128];
        private int gridCount;
        private int gridFrame = -1;
        private bool gridDirty = true;
        private float gridEnemyTravel;
        private int hudHp = -1;
        private int hudMaxHp = -1;
        private int hudTime = -1;
        private int hudActive = -1;
        private int hudKills = -1;
        private string hudStatsText = string.Empty;
        private string hudHealthText = string.Empty;
        private string hudTimeText = string.Empty;
        private int hudRollTenths = -1;
        private string hudRollText = "Roll\n[Shift]";
        private readonly WeaponSwitchDisplay weaponSwitchDisplay = new WeaponSwitchDisplay();
        private string pickupNotice;
        private float pickupNoticeUntil;
        private int lastInteractionFrame = -1;
        private int lastPickupFrame = -1;
        private GUIStyle openingText;
        private int shownRescueDistance = -1;
        private string shownRescueDirection;
        private string rescueHudText;
        private bool shownRescueReady;
        private float nextSpawn;
        private int spawnCount;
        private float resumeTimeScale;
        private ArenaDistrict district;
        private FollowCamera followCamera;
        private BattleRangeOverlay rangeOverlay;
        private readonly Plane[] spawnPlanes = new Plane[6];
        private Vector3 lastFootstepPosition;
        private float footstepDistance;
        private ExplorationMap explorationMap;
        private PlayerHitFeedback playerHit;

        public void OpenSettings()
        {
            if (SettingsOpen || MapOpen || (State != SessionState.Ready && State != SessionState.Playing)) return;
            SettingsOpen = true;
            if (State == SessionState.Playing)
            {
                resumeTimeScale = Time.timeScale;
                Time.timeScale = 0;
            }
        }

        public void CloseSettings()
        {
            if (!SettingsOpen) return;
            if (State == SessionState.Playing) Time.timeScale = resumeTimeScale;
            SettingsOpen = false;
        }

        private void OpenMap()
        {
            if (!IsRunning) return;
            MapOpen = true;
            resumeTimeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        private void CloseMap()
        {
            if (!MapOpen) return;
            Time.timeScale = resumeTimeScale;
            MapOpen = false;
        }

        private void Awake()
        {
            if (!TryGetComponent(out rangeOverlay)) rangeOverlay = gameObject.AddComponent<BattleRangeOverlay>();
            if (ArenaCamera != null) ArenaCamera.TryGetComponent(out followCamera);
            if (followCamera != null) followCamera.Session = this;
            Vision = GetComponent<PlayerVision>();
            if (Vision == null) Vision = gameObject.AddComponent<PlayerVision>();
            if (Ground == null)
            {
                var arena = GameObject.Find("Arena");
                if (arena != null) Ground = arena.GetComponent<Collider>();
            }
            GroundBounds = Ground != null
                ? Ground.bounds : new Bounds(Vector3.zero, new Vector3(ArenaHalfSize * 2, 0, ArenaHalfSize * 2));
            gridOrigin = GroundBounds.min - new Vector3(4f, 0f, 4f);
            gridWidth = Mathf.CeilToInt((GroundBounds.size.x + 8f) * InvGridCellSize);
            gridDepth = Mathf.CeilToInt((GroundBounds.size.z + 8f) * InvGridCellSize);
            gridHead = new int[gridWidth * gridDepth];
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Player.SetArena(this);
            if (Ground != null && Player.BodyVisual != null && Player.BodyVisual.TryGetComponent<Renderer>(out var body))
            {
                district = gameObject.AddComponent<ArenaDistrict>();
                district.Build(Ground, body.sharedMaterial);
                Physics.SyncTransforms();
            }
            PlayerHealth = Player.GetComponent<Health>();
            PlayerHealth.Died += OnPlayerDeath;
            explorationMap = new ExplorationMap();
            playerHit = new PlayerHitFeedback(gameObject);
            PlayerHealth.Damaged += playerHit.Play;
            ResetEncounter(false);
        }

        private void OnDestroy()
        {
            if (PlayerHealth != null)
            {
                PlayerHealth.Died -= OnPlayerDeath;
                PlayerHealth.Damaged -= playerHit.Play;
            }
            playerHit?.Dispose();
            explorationMap?.Dispose();
            weaponSwitchDisplay.Dispose();
        }

        private void OnDisable()
        {
            CloseSettings();
            CloseMap();
        }
        private void OnPlayerDeath() => Finish(SessionState.Lost);

        private void Finish(SessionState result)
        {
            if (!IsRunning) return;
            State = result;
            Player.enabled = false;
            if (Weapons != null) Weapons.StopShotEffects();
        }

        public void Restart() => ResetEncounter(true);
        public void ReturnToTitle()
        {
            CurrentTheme = ArenaDistrict.Theme.SeasidePromenade;
            ResetEncounter(false);
        }

        public void AdvanceToNextMap()
        {
            if (!CanAdvance) return;
            CurrentTheme++;
            ResetEncounter(true);
        }

        private void ResetEncounter(bool play)
        {
            CloseSettings();
            CloseMap();
            for (int i = 0; i < enemies.Count; i++)
            {
                enemies[i].ActiveIndex = -1;
                enemies[i].gameObject.SetActive(false);
            }
            activeEnemies.Clear();
            if (district != null)
            {
                district.SetTheme(CurrentTheme, Weapons);
                district.ResetWeaponContainers();
            }
            gridCount = 0;
            gridFrame = -1;
            gridDirty = true;
            Vector3 start = district != null ? district.StartPosition
                : new Vector3(GroundBounds.center.x, GroundBounds.max.y + 1, GroundBounds.center.z);
            Player.transform.SetPositionAndRotation(start, Quaternion.identity);
            lastFootstepPosition = Player.transform.position;
            footstepDistance = 0;
            Player.ResetMovement();
            Player.FaceTravel(Vector3.forward);
            if (followCamera != null) followCamera.SnapToTarget();
            PlayerHealth.ResetHealth(100, .75f);
            playerHit.Reset();
            explorationMap.Reset(GroundBounds, district, start);
            Player.enabled = play;
            Elapsed = 0;
            Kills = 0;
            nextSpawn = Waves.At(0).spawnInterval;
            spawnCount = 0;
            DeferredSpawns = 0;
            Vision.ResetSight();
            State = play ? SessionState.Playing : SessionState.Ready;
            weaponSwitchDisplay.Reset();
            if (Weapons != null) Weapons.ResetWeapons();
            pickupNoticeUntil = 0f;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (MapOpen)
            {
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.mKey.wasPressedThisFrame))
                    CloseMap();
                else
                    ReadActionButtons();
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SettingsOpen) CloseSettings();
                else OpenSettings();
                return;
            }
            if (SettingsOpen) return;
            if (!IsRunning)
            {
                if (keyboard != null)
                {
                    if (State == SessionState.Ready && keyboard.enterKey.wasPressedThisFrame) Restart();
                    else if (CanAdvance && keyboard.enterKey.wasPressedThisFrame) AdvanceToNextMap();
                    else if (State != SessionState.Ready && keyboard.rKey.wasPressedThisFrame) Restart();
                }
                return;
            }
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                OpenMap();
                return;
            }
            ReadActionButtons();
            if (!IsRunning) return;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame) Interact();
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame) PickUp();
            ListenToMovement();
            Advance(Time.deltaTime);
        }

        private (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
            ArenaDistrict.ShrubSpot? shrub, bool wallCover, Vector3 wallPoint, Vector3 wallNormal) FindInteraction()
        {
            if (Player.IsResting) return ("Get up\n[F]", null, null, null, false, default, default);
            if (Player.IsHiddenInShrub) return ("Stand up\n[F]", null, null, null, false, default, default);
            if (Player.IsInWallCover) return ("Leave\ncover [F]", null, null, null, false, default, default);
            if (district == null) return default;

            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestDistance = reachSquared;
            (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
                ArenaDistrict.ShrubSpot? shrub, bool wallCover, Vector3 wallPoint, Vector3 wallNormal) nearest = default;
            foreach (var container in district.WeaponContainers)
            {
                if (container.IsOpen) continue;
                float distance = (container.Target - position).sqrMagnitude;
                if (distance > bestDistance || ArenaCover.Blocks(eye, container.Target)) continue;
                bestDistance = distance;
                nearest = (container.OpenPrompt, container, null, null, false, default, default);
            }
            foreach (var rest in district.RestSpots)
            {
                float distance = (rest.Target - position).sqrMagnitude;
                if (distance > bestDistance || ArenaCover.Blocks(eye, rest.Target)) continue;
                bestDistance = distance;
                nearest = (rest.Prompt, null, rest, null, false, default, default);
            }
            if (nearest.prompt != null) return nearest;

            float bestShrub = reachSquared;
            foreach (var shrub in district.ShrubSpots)
            {
                Vector3 target = shrub.TargetFor(position);
                float distance = (target - position).sqrMagnitude;
                if (distance > bestShrub) continue;
                bestShrub = distance;
                nearest = (shrub.Prompt, null, null, shrub, false, default, default);
            }
            if (nearest.prompt != null) return nearest;

            if (Player.IsGrounded && ArenaCover.FindNearbyWall(position, -Player.TravelFacing, 1.05f,
                out Vector3 wallPoint, out Vector3 wallNormal))
                return ("Wall\ncover [F]", null, null, null, true, wallPoint, wallNormal);
            return default;
        }

        private (string prompt, ArenaDistrict.PickableItem item) FindPickup()
        {
            if (Player.IsResting || district == null) return default;
            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestDistance = reachSquared;
            ArenaDistrict.PickableItem focused = null;
            bool nearby = false;
            foreach (var pickable in district.Pickables)
            {
                if (!pickable.IsAvailable) continue;
                Vector3 target = pickable.Target;
                float distance = (target - position).sqrMagnitude;
                if (distance > reachSquared || ArenaCover.Blocks(eye, target)) continue;
                nearby = true;
                if (distance <= bestDistance && IsLookingAtLoot(target))
                {
                    bestDistance = distance;
                    focused = pickable;
                }
            }
            if (focused != null) return (focused.Prompt, focused);
            return nearby ? ("Look to\npick up", null) : default;
        }

        private bool IsLookingAtLoot(Vector3 point)
        {
            Vector3 viewport = ArenaCamera.WorldToViewportPoint(point);
            if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return false;
            if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.Overview)
            {
                Vector3 direction = Vector3.ProjectOnPlane(point - Player.transform.position, Vector3.up);
                return direction.sqrMagnitude < .04f || Vector3.Dot(Player.TravelFacing, direction.normalized) >= .94f;
            }
            return Mathf.Abs(viewport.x - .5f) <= .17f && Mathf.Abs(viewport.y - .5f) <= .16f
                && !ArenaCover.Blocks(ArenaCamera.transform.position, point);
        }

        internal MeshFilter NearbyRevealedItem()
        {
            if (district == null || State != SessionState.Playing) return null;
            Vector3 position = Player.transform.position;
            float bestDistance = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            MeshFilter item = null;
            foreach (var pickable in district.Pickables)
            {
                if (!pickable.IsAvailable) continue;
                Vector3 target = pickable.Target;
                float distance = (target - position).sqrMagnitude;
                if (distance > bestDistance || ArenaCover.Blocks(position + Vector3.up * .35f, target)) continue;
                item = pickable.Visual;
                bestDistance = distance;
            }
            return item;
        }

        private void DrawLootMarker(Vector3 point)
        {
            Vector2 screen = PrototypeGUI.FromScreen(ArenaCamera.WorldToScreenPoint(point + Vector3.up * .19f));
            PrototypeGUI.Fill(new Rect(screen.x - 3f, screen.y - 3f, 6f, 6f), PrototypeGUI.Accent);
        }

        private void Interact()
        {
            if (!IsRunning || lastInteractionFrame == Time.frameCount) return;
            lastInteractionFrame = Time.frameCount;
            if (Player.IsResting)
            {
                Player.TryStandUp();
                return;
            }
            if (Player.IsHiding)
            {
                Player.ExitHide();
                return;
            }
            var interaction = FindInteraction();
            if (interaction.container != null)
            {
                interaction.container.SetOpen(true);
                Player.TriggerReach(interaction.container.Target);
            }
            else if (interaction.rest.HasValue)
            {
                Player.TryUseFurniture(interaction.rest.Value);
            }
            else if (interaction.shrub.HasValue)
            {
                Player.TryHideInShrub(interaction.shrub.Value);
            }
            else if (interaction.wallCover)
            {
                Player.TryEnterWallCover(interaction.wallPoint, interaction.wallNormal);
            }
        }

        private void PickUp()
        {
            if (!IsRunning || Player.IsResting || lastPickupFrame == Time.frameCount) return;
            lastPickupFrame = Time.frameCount;
            var pickup = FindPickup();
            if (pickup.item != null && pickup.item.TryCollect(this))
            {
                Player.TriggerReach(pickup.item.Target);
                pickupNotice = $"Picked up\n{pickup.item.DisplayName}";
                pickupNoticeUntil = Elapsed + 2.5f;
            }
        }

        private void ListenToMovement()
        {
            Vector3 position = Player.transform.position;
            Vector3 movement = position - lastFootstepPosition;
            lastFootstepPosition = position;
            if (!Player.IsGrounded || Player.IsResting || Player.IsHiddenInShrub || movement.sqrMagnitude > 4f) return;
            footstepDistance += Vector3.ProjectOnPlane(movement, Vector3.up).magnitude;
            if (footstepDistance < 1.55f) return;
            footstepDistance = 0;
            float noiseRange = Player.IsInWallCover ? 6f
                : Player.IsCrouching ? 8f
                : Player.IsSprinting || Player.RollCooldownRemaining > .64f ? 30f : 23f;
            EmitNoise(position, noiseRange);
        }

        internal void EmitNoise(Vector3 source, float range)
        {
            for (int i = 0; i < activeEnemies.Count; i++) activeEnemies[i].Hear(source, range);
        }

        internal void RegisterActiveEnemy(EnemyController enemy)
        {
            if (enemy.ActiveIndex >= 0) return;
            enemy.ActiveIndex = activeEnemies.Count;
            activeEnemies.Add(enemy);
            gridDirty = true;
        }

        internal void UnregisterActiveEnemy(EnemyController enemy)
        {
            int index = enemy.ActiveIndex;
            if (index < 0 || index >= activeEnemies.Count) return;
            int last = activeEnemies.Count - 1;
            if (index != last)
            {
                var moved = activeEnemies[last];
                activeEnemies[index] = moved;
                moved.ActiveIndex = index;
            }
            activeEnemies.RemoveAt(last);
            enemy.ActiveIndex = -1;
            gridDirty = true;
        }

        private void RebuildSpatialGrid()
        {
            int count = activeEnemies.Count;
            gridCount = count;
            gridFrame = Time.frameCount;
            gridDirty = false;
            gridEnemyTravel = 0f;
            if (count == 0) return;
            if (gridNext.Length < count)
            {
                int capacity = Mathf.NextPowerOfTwo(count);
                gridNext = new int[capacity];
                gridPositions = new Vector3[capacity];
            }
            System.Array.Fill(gridHead, -1);
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = activeEnemies[i].transform.position;
                gridEnemyTravel = Mathf.Max(gridEnemyTravel, activeEnemies[i].FrameTravelLimit);
                gridPositions[i] = pos;
                int cx = GridX(pos.x);
                int cz = GridZ(pos.z);
                int cell = cz * gridWidth + cx;
                gridNext[i] = gridHead[cell];
                gridHead[cell] = i;
            }
        }

        private int GridX(float x) => Mathf.Clamp((int)((x - gridOrigin.x) * InvGridCellSize), 0, gridWidth - 1);
        private int GridZ(float z) => Mathf.Clamp((int)((z - gridOrigin.z) * InvGridCellSize), 0, gridDepth - 1);

        internal void LimitActorMovement(EnemyController mover, Vector3 position, Vector3 direction, ref float distance,
            ref Vector3 normal)
        {
            float radius = mover != null ? mover.BodyRadius : ArenaCover.BodyRadius;
            if (mover != null)
                ArenaCover.LimitBodySweep(position, direction, Player.transform.position, radius + ArenaCover.BodyRadius,
                    ref distance, ref normal);
            if (gridDirty || gridFrame != Time.frameCount) RebuildSpatialGrid();
            if (gridCount == 0) return;

            // Cell occupants may already have moved this frame. Include their maximum travel, then use their live position.
            float margin = radius + ArenaCover.BruteRadius + gridEnemyTravel;
            Vector3 end = position + direction * distance;
            int minX = GridX(Mathf.Min(position.x, end.x) - margin);
            int maxX = GridX(Mathf.Max(position.x, end.x) + margin);
            int minZ = GridZ(Mathf.Min(position.z, end.z) - margin);
            int maxZ = GridZ(Mathf.Max(position.z, end.z) + margin);
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    for (int i = gridHead[z * gridWidth + x]; i >= 0; i = gridNext[i])
                    {
                        var other = activeEnemies[i];
                        if (other == mover) continue;
                        ArenaCover.LimitBodySweep(position, direction, other.transform.position, radius + other.BodyRadius,
                            ref distance, ref normal);
                    }
                }
            }
        }

        internal float LimitPlayerHeight(Vector3 origin, float height)
        {
            bool rising = height > origin.y;
            foreach (var enemy in activeEnemies)
            {
                Vector3 other = enemy.transform.position;
                float radius = ArenaCover.BodyRadius + enemy.BodyRadius;
                if (new Vector2(origin.x - other.x, origin.z - other.z).sqrMagnitude >= radius * radius) continue;
                float boundary = other.y + (rising ? -ArenaCover.BodyHeight : ArenaCover.BodyHeight);
                if (rising && origin.y <= boundary) height = Mathf.Min(height, boundary);
                if (!rising && origin.y >= boundary) height = Mathf.Max(height, boundary);
            }
            return height;
        }

        internal bool IsPlayerSpaceFree(Vector3 position)
        {
            foreach (var enemy in activeEnemies)
                if (ArenaCover.BodiesOverlap(position, enemy.transform.position, ArenaCover.BodyRadius + enemy.BodyRadius))
                    return false;
            return true;
        }

        internal Vector3 ComputeSeparation(EnemyController self, Vector3 position)
        {
            if (gridDirty || gridFrame != Time.frameCount) RebuildSpatialGrid();
            if (gridCount <= 1) return Vector3.zero;
            int selfIndex = self.ActiveIndex;
            int cx = GridX(position.x);
            int cz = GridZ(position.z);
            int minX = cx > 0 ? cx - 1 : 0;
            int maxX = Mathf.Min(cx + 1, gridWidth - 1);
            int minZ = cz > 0 ? cz - 1 : 0;
            int maxZ = Mathf.Min(cz + 1, gridDepth - 1);
            Vector3 separation = Vector3.zero;
            for (int z = minZ; z <= maxZ; z++)
            {
                int row = z * gridWidth;
                for (int x = minX; x <= maxX; x++)
                {
                    for (int idx = gridHead[row + x]; idx >= 0; idx = gridNext[idx])
                    {
                        if (idx == selfIndex) continue;
                        Vector3 other = gridPositions[idx];
                        float dx = position.x - other.x;
                        float dz = position.z - other.z;
                        float sqrDist = dx * dx + dz * dz;
                        if (sqrDist > .001f && sqrDist < 1f)
                        {
                            float invDist = 1f / Mathf.Sqrt(sqrDist);
                            float weight = (1f - sqrDist) * invDist;
                            separation.x += dx * weight;
                            separation.z += dz * weight;
                        }
                    }
                }
            }
            return separation;
        }

        private void ReadActionButtons()
        {
            bool mapWasOpen = MapOpen;
            bool touchPressed = false;
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                foreach (var touch in touchscreen.touches)
                {
                    if (!touch.press.wasPressedThisFrame) continue;
                    touchPressed = true;
                    PressActionButton(touch.startPosition.ReadValue());
                    if (mapWasOpen != MapOpen) return;
                }
            }

            var mouse = Mouse.current;
            if (!touchPressed && mouse != null && mouse.leftButton.wasPressedThisFrame)
                PressActionButton(mouse.position.ReadValue());
        }

        private void PressActionButton(Vector2 screenPoint)
        {
            Vector2 point = PrototypeGUI.FromScreen(screenPoint);
            if (MapOpen)
            {
                if (PrototypeGUI.MapCloseButton.Contains(point)) CloseMap();
                return;
            }
            if (PrototypeGUI.MiniMap.Contains(point)) OpenMap();
            else if (PrototypeGUI.RollButton.Contains(point)) Player.RequestRoll();
            else if (PrototypeGUI.JumpButton.Contains(point)) Player.RequestJump();
            else if (PrototypeGUI.CrouchButton.Contains(point)) Player.ToggleCrouch();
            else if (PrototypeGUI.SwitchButton.Contains(point) && Weapons != null) Weapons.SwitchWeapon();
            else if (PrototypeGUI.InteractionButton.Contains(point)) Interact();
            else if (PrototypeGUI.PickupButton.Contains(point)) PickUp();
        }

        public void Advance(float deltaTime)
        {
            if (!IsRunning || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            var previousWave = CurrentWave;
            bool requiresRescue = CurrentTheme == ArenaDistrict.Theme.BotanicalGarden;
            Elapsed += deltaTime;
            if (!requiresRescue) Elapsed = Mathf.Min(SurvivalDuration, Elapsed);
            if (PlayerHealth.IsDead) { Finish(SessionState.Lost); return; }
            if (Elapsed >= SurvivalDuration && (!requiresRescue || IsAtRescuePoint(Player.transform.position - RescuePoint)))
            {
                Finish(SessionState.Won);
                return;
            }
            nextSpawn -= deltaTime;
            if (previousWave != CurrentWave) nextSpawn = Mathf.Min(nextSpawn, CurrentWave.spawnInterval);
            if (nextSpawn <= 0)
            {
                if (!TrySpawn() && ActiveCount < CurrentWave.populationLimit) DeferredSpawns++;
                nextSpawn = Mathf.Max(.1f, CurrentWave.spawnInterval);
            }
        }

        // The pad is 8 units east to west and 9 units north to south.
        private static bool IsAtRescuePoint(Vector3 offset) =>
            Mathf.Abs(offset.x) <= 4f && Mathf.Abs(offset.z) <= 4.5f && Mathf.Abs(offset.y) <= 2f;

        public bool TrySpawn()
        {
            if (!IsRunning || Ground == null || district == null || ActiveCount >= CurrentWave.populationLimit) return false;
            var phase = CurrentWave;
            int sequence = spawnCount + 1;
            EnemySettings definition = Settings;
            if (AmbusherSettings != null && phase.ambusherEvery > 0 && sequence % phase.ambusherEvery == 0)
                definition = AmbusherSettings;
            else if (BruteSettings != null && phase.bruteEvery > 0 && sequence % phase.bruteEvery == 0)
                definition = BruteSettings;
            else if (FastSettings != null && phase.fastEvery > 0 && sequence % phase.fastEvery == 0)
                definition = FastSettings;
            var shelters = district.Shelters;
            if (shelters.Count == 0) return false;
            GeometryUtility.CalculateFrustumPlanes(ArenaCamera, spawnPlanes);
            int start = Random.Range(0, shelters.Count);
            Vector3 playerPosition = Player.transform.position;
            float minimumDistance = definition.minimumSpawnDistance * definition.minimumSpawnDistance;
            for (int attempt = 0; attempt < shelters.Count * 2; attempt++)
            {
                var shelter = shelters[(start + attempt) % shelters.Count];
                Vector2 offset = Random.insideUnitCircle * (shelter.Indoors ? 1.7f : 1f);
                Vector3 point = shelter.Center + new Vector3(offset.x, 0, offset.y);
                float distance = (point - playerPosition).sqrMagnitude;
                if (distance < minimumDistance || (attempt < shelters.Count && distance > 43f * 43f)) continue;
                if (point.x < GroundBounds.min.x + 1 || point.x > GroundBounds.max.x - 1
                    || point.z < GroundBounds.min.z + 1 || point.z > GroundBounds.max.z - 1) continue;
                var ray = new Ray(new Vector3(point.x, GroundBounds.max.y + 2, point.z), Vector3.down);
                if (!Ground.Raycast(ray, out var groundHit, GroundBounds.size.y + 3)) continue;
                point = groundHit.point + Vector3.up;
                if (Vision.CanSee(point) || ArenaCover.Occupies(point)) continue;
                var bounds = new Bounds(point, new Vector3(1.5f, 2.5f, 1.5f));
                Vector3 cameraPosition = ArenaCamera.transform.position;
                if (GeometryUtility.TestPlanesAABB(spawnPlanes, bounds)
                    && (!ArenaCover.Blocks(cameraPosition, point) || !ArenaCover.Blocks(cameraPosition, point + Vector3.up * .62f))) continue;
                if (HasNeighborAtSpawn(point, definition.kind == EnemySettings.EnemyKind.Brute ? ArenaCover.BruteRadius : ArenaCover.BodyRadius))
                    continue;
                EnemyController available = null;
                for (int i = 0; i < enemies.Count; i++)
                    if (!enemies[i].gameObject.activeSelf) { available = enemies[i]; break; }
                if (available == null)
                {
                    available = Instantiate(EnemyPrefab, transform);
                    enemies.Add(available);
                }
                available.Spawn(this, definition, point);
                available.HideIn(shelter);
                spawnCount++;
                return true;
            }
            return false;
        }

        private bool HasNeighborAtSpawn(Vector3 point, float radius)
        {
            for (int i = 0; i < activeEnemies.Count; i++)
                if (ArenaCover.BodiesOverlap(point, activeEnemies[i].transform.position, radius + activeEnemies[i].BodyRadius))
                    return true;
            return false;
        }
        public void RegisterKill() { if (IsRunning) Kills++; }

        private void OnGUI()
        {
            if (PlayerHealth == null) return;
            playerHit.Draw();
            using (new PrototypeGUI(true))
            {
                if (IsRunning && Event.current.type == EventType.Repaint) DrawEnemyHealthBars();
                DrawHUD();
            }
        }

        private void DrawEnemyHealthBars()
        {
            const float width = 28f;
            const float height = 6f;
            var previousColor = GUI.color;
            Vector3 cameraPos = ArenaCamera.transform.position;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                var enemy = activeEnemies[i];
                if (enemy.Health.IsDead || !enemy.VisibleToPlayer) continue;
                Vector3 head = enemy.transform.position + Vector3.up * 1.35f;
                Vector3 screen = ArenaCamera.WorldToScreenPoint(head);
                if (screen.z <= 0) continue;
                Vector2 point = PrototypeGUI.FromScreen(screen);
                if (point.x < 0 || point.x > PrototypeGUI.Width || point.y < 0 || point.y > PrototypeGUI.Height)
                    continue;
                if (ArenaCover.Blocks(cameraPos, head)) continue;

                var bar = new Rect(point.x - width / 2f, point.y - height, width, height);
                GUI.color = HealthTrack;
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = HealthFill;
                float fraction = (float)enemy.Health.Current / enemy.Health.Maximum;
                GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (width - 2) * fraction, height - 2), Texture2D.whiteTexture);
            }
            GUI.color = previousColor;
        }

        private void DrawHUD()
        {
            float width = PrototypeGUI.Width;
            float height = PrototypeGUI.Height;
            if (SettingsOpen)
            {
                DrawSettings(width, height);
                return;
            }
            if (MapOpen)
            {
                DrawFullMap(width, height);
                return;
            }
            if (State == SessionState.Ready)
            {
                DrawOpening(width, height);
                return;
            }
            int currentHp = PlayerHealth.Current;
            int maxHp = PlayerHealth.Maximum;
            int elapsedSec = Mathf.FloorToInt(Elapsed);
            int activeCount = ActiveCount;
            if (currentHp != hudHp || maxHp != hudMaxHp || elapsedSec != hudTime || activeCount != hudActive || Kills != hudKills)
            {
                hudHp = currentHp;
                hudMaxHp = maxHp;
                hudTime = elapsedSec;
                hudActive = activeCount;
                hudKills = Kills;
                hudHealthText = $"HP {currentHp} / {maxHp}";
                hudTimeText = $"{elapsedSec / 60:00}:{elapsedSec % 60:00}";
                hudStatsText = $"{Vision.TimeOfDay}  ·  {activeCount} foes  ·  {Kills} kills";
            }
            DrawStatus(currentHp, maxHp);
            if (IsRunning)
            {
                if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden) DrawRescueObjective();
                if (PrototypeGUI.Button(PrototypeGUI.SettingsButton, "Settings")) OpenSettings();
                DrawMiniMap();
                PrototypeGUI.Control(PrototypeGUI.CrouchButton, "Crouch\n[C]", Player.IsCrouching, compact: true);
                PrototypeGUI.Control(PrototypeGUI.JumpButton, "Jump\n[X]", compact: true);
                PrototypeGUI.Control(PrototypeGUI.SprintButton, "Run\n[Ctrl]", Player.IsSprinting, compact: true);
                int rollTenths = Player.RollCooldownRemaining > 0 ? Mathf.CeilToInt(Player.RollCooldownRemaining * 10f) : 0;
                if (rollTenths != hudRollTenths)
                {
                    hudRollTenths = rollTenths;
                    hudRollText = rollTenths > 0 ? $"Roll\n{rollTenths * .1f:F1}s" : "Roll\n[Shift]";
                }
                PrototypeGUI.Control(PrototypeGUI.RollButton, hudRollText, compact: true);
                if (Weapons != null) weaponSwitchDisplay.Draw(PrototypeGUI.SwitchButton, Weapons);
                if (Event.current.type == EventType.Repaint)
                {
                    var interaction = FindInteraction();
                    if (interaction.prompt != null)
                        PrototypeGUI.Control(PrototypeGUI.InteractionButton, interaction.prompt,
                            interaction.container != null || interaction.rest.HasValue || interaction.shrub.HasValue
                            || interaction.wallCover || Player.IsResting || Player.IsHiding, compact: true);
                    var pickup = FindPickup();
                    if (pickup.prompt != null)
                        PrototypeGUI.Control(PrototypeGUI.PickupButton, pickup.prompt, pickup.item != null, compact: true);
                    else if (Elapsed < pickupNoticeUntil)
                        PrototypeGUI.Control(PrototypeGUI.PickupButton, pickupNotice, compact: true);
                    if (pickup.item != null) DrawLootMarker(pickup.item.Target);
                }
                if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson)
                    PrototypeGUI.Fill(new Rect(width * .5f - 2f, height * .5f - 2f, 4f, 4f), PrototypeGUI.Accent);
            }
            if (!IsRunning)
            {
                string result = State == SessionState.Won ? (CanAdvance ? "Route cleared" : "Rescued by the embassy") : "Defeated";
                float left = width * .5f - 140f;
                float top = height * .5f - 102f;
                PrototypeGUI.Panel(new Rect(left, top, 280f, 211f), true);
                GUI.Label(new Rect(left + 18f, top + 9f, 240f, 25f), result, PrototypeGUI.Heading);
                GUI.Label(new Rect(left + 18f, top + 34f, 240f, 21f), $"Time {Elapsed:F1}s   Kills {Kills}", PrototypeGUI.Caption);
                if (CanAdvance && PrototypeGUI.Button(new Rect(left + 18f, top + 61f, 244f, 35f), "Next Map  [Enter]", true)) AdvanceToNextMap();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 104f, 244f, 39f), "Restart  [R]")) Restart();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 151f, 244f, 39f), "Title")) ReturnToTitle();
            }
        }

        private void LateUpdate()
        {
            if (IsRunning)
            {
                explorationMap.Track(Player.transform.position);
                if (Weapons != null) weaponSwitchDisplay.Advance(Weapons, Time.unscaledDeltaTime);
            }
            if (district != null && followCamera != null)
                district.UpdateStartingHouseRoof(Player.transform.position, followCamera.Mode == FollowCamera.CameraMode.Overview);
        }

        private void DrawFullMap(float width, float height)
        {
            float size = PrototypeGUI.FullMapSize;
            var map = new Rect((width - size) * .5f, (height - size) * .5f, size, size);
            PrototypeGUI.Fill(new Rect(0, 0, width, height), PrototypeGUI.Backdrop);
            PrototypeGUI.Panel(new Rect(map.x, map.y - 28, size, 25), true);
            GUI.Label(new Rect(map.x + 8, map.y - 26, size - 48, 21), ArenaDistrict.ThemeName(CurrentTheme), PrototypeGUI.Caption);
            GUI.Label(new Rect(map.xMax - 28, map.y - 26, 24, 21), "N ↑", PrototypeGUI.Caption);
            explorationMap.Draw(map, Player.transform.position, true);
            PrototypeGUI.Control(PrototypeGUI.MapCloseButton, "Close  [M / Esc]", true);
        }

        private void DrawMiniMap()
        {
            Rect mini = PrototypeGUI.MiniMap;
            bool compact = PrototypeGUI.CompactMiniMap;
            float size = compact ? 44 : 124;
            explorationMap.Draw(new Rect(mini.x + 4, mini.y + 4, size, size),
                Player.transform.position, false);
            Rect label = compact ? new Rect(mini.x + 52, mini.y + 4, 78, 44)
                : new Rect(mini.x + 4, mini.y + 130, 124, 22);
            PrototypeGUI.Control(label, "Map  [M]");
        }

        private void DrawStatus(int currentHp, int maxHp)
        {
            PrototypeGUI.Panel(new Rect(16, 16, 184, 58), true);
            GUI.Label(new Rect(24, 20, 90, 22), hudHealthText, PrototypeGUI.SmallHeading);
            GUI.Label(new Rect(145, 20, 48, 22), hudTimeText, PrototypeGUI.SmallHeading);
            PrototypeGUI.Fill(new Rect(24, 44, 168, 4), HealthTrack);
            PrototypeGUI.Fill(new Rect(24, 44, 168f * currentHp / maxHp, 4), HealthFill);
            GUI.Label(new Rect(24, 49, 168, 21), hudStatsText, PrototypeGUI.Caption);
        }

        private void DrawOpening(float width, float height)
        {
            const float panelWidth = 408f;
            float left = (width - panelWidth) * .5f;
            float top = height * .5f - 168f;
            openingText ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 };
            openingText.normal.textColor = PrototypeGUI.Caption.normal.textColor;
            PrototypeGUI.Panel(new Rect(left, top, panelWidth, 336f), true);
            GUI.Label(new Rect(left + 20f, top + 8f, panelWidth - 40f, 25f), "Zombie Survivor", PrototypeGUI.Heading);
            GUI.Label(new Rect(left + 20f, top + 35f, panelWidth - 40f, 155f),
                "You came to the coast on holiday. Then an earthquake cut the roads, and a virus turned everyone around you into zombies.\n\n"
                + "You call the embassy for help.\n"
                + "Embassy: \"Get to the rescue pier east of the botanical garden. We can only pick you up there.\"\n[Call disconnected]", openingText);
            GUI.Label(new Rect(left + 20f, top + 179f, panelWidth - 40f, 57f),
                "F: Open, use, or hide. G: Pick up the item you look at.\nWASD / drag to move. Q/E / drag to look.\nC: Crouch, X: Jump, Shift: Roll, Ctrl: Run, Space: Switch.", openingText);
            if (PrototypeGUI.Button(new Rect(left + 24f, top + 239f, panelWidth - 48f, 42f), "Start escape  [Enter]", true)) Restart();
            if (PrototypeGUI.Button(new Rect(left + 24f, top + 288f, panelWidth - 48f, 35f), "Settings")) OpenSettings();
        }

        private void DrawRescueObjective()
        {
            Vector3 offset = RescuePoint - Player.transform.position;
            Vector3 flatOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
            int distance = Mathf.CeilToInt(flatOffset.magnitude);
            bool ready = Elapsed >= SurvivalDuration;
            Vector3 forward = Vector3.ProjectOnPlane(ArenaCamera.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(forward, flatOffset, Vector3.up);
            string direction = IsAtRescuePoint(offset) ? "Here" : Mathf.Abs(angle) < 35f ? "Ahead"
                : Mathf.Abs(angle) > 145f ? "Behind" : angle > 0f ? "Right" : "Left";
            if (distance != shownRescueDistance || direction != shownRescueDirection || ready != shownRescueReady)
            {
                shownRescueDistance = distance;
                shownRescueDirection = direction;
                shownRescueReady = ready;
                rescueHudText = $"Rescue pier  {direction}  {distance} m\n{(ready ? "Get to the marked area" : "Pick-up opens at 3:00")}";
            }
            PrototypeGUI.Panel(new Rect(16, 80, 184, 43), ready);
            GUI.Label(new Rect(24, 82, 168, 38), rescueHudText, PrototypeGUI.Caption);
        }

        private void DrawSettings(float width, float height)
        {
            float left = width * .5f - 128;
            float top = height * .5f - 155;
            PrototypeGUI.Panel(new Rect(left - 12, top, 280, 310), true);
            GUI.Label(new Rect(left, top + 9, 256, 25), "Camera Settings", PrototypeGUI.Heading);
            var camera = ArenaCamera.GetComponent<FollowCamera>();
            if (camera != null)
            {
                DrawCameraOption(camera, FollowCamera.CameraMode.Orbit, new Rect(left, top + 40, 256, 43), "Close Orbit");
                DrawCameraOption(camera, FollowCamera.CameraMode.FollowFacing, new Rect(left, top + 92, 256, 43), "Close Follow Facing");
                DrawCameraOption(camera, FollowCamera.CameraMode.FirstPerson, new Rect(left, top + 144, 256, 43), "First Person");
                DrawCameraOption(camera, FollowCamera.CameraMode.Overview, new Rect(left, top + 196, 256, 43), "Overview 24°");
            }
            if (PrototypeGUI.Button(new Rect(left + 42, top + 255, 172, 39), State == SessionState.Playing ? "Resume" : "Back"))
                CloseSettings();
        }

        private static void DrawCameraOption(FollowCamera camera, FollowCamera.CameraMode mode, Rect rect, string text)
        {
            bool selected = camera.Mode == mode;
            if (PrototypeGUI.Button(rect, selected ? text + "  (Selected)" : text, selected)) camera.SetMode(mode);
        }
    }
}

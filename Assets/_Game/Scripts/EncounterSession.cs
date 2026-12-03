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
        private static readonly Color HealthTrack = new Color(.06f, .09f, .12f, .92f);
        private static readonly Color HealthFill = new Color(.98f, .36f, .28f);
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
        public SessionState State { get; private set; }
        public bool SettingsOpen { get; private set; }
        public bool IsRunning => State == SessionState.Playing && !SettingsOpen;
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
        private int hudHp = -1;
        private int hudMaxHp = -1;
        private int hudTime = -1;
        private int hudActive = -1;
        private int hudKills = -1;
        private string hudStatsText = string.Empty;
        private int hudRollTenths = -1;
        private string hudRollText = "Roll (Shift)";
        private int hudWeaponSlot = -1;
        private string hudWeaponText = string.Empty;
        private GUIStyle openingText;
        private int shownRescueDistance = -1;
        private string shownRescueDirection;
        private string rescueHudText;
        private bool shownRescueReady;
        private float nextSpawn;
        private int spawnCount;
        private float resumeTimeScale;
        private ArenaDistrict district;

        public void OpenSettings()
        {
            if (SettingsOpen || (State != SessionState.Ready && State != SessionState.Playing)) return;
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

        private void Awake()
        {
            if (!TryGetComponent<BattleRangeOverlay>(out _)) gameObject.AddComponent<BattleRangeOverlay>();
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
            Player.SetGroundBounds(GroundBounds);
            if (Ground != null && Player.BodyVisual != null && Player.BodyVisual.TryGetComponent<Renderer>(out var body))
            {
                district = gameObject.AddComponent<ArenaDistrict>();
                district.Build(Ground, body.sharedMaterial);
                Physics.SyncTransforms();
            }
            PlayerHealth = Player.GetComponent<Health>();
            PlayerHealth.Died += OnPlayerDeath;
            ResetEncounter(false);
        }
        private void OnDestroy() { if (PlayerHealth != null) PlayerHealth.Died -= OnPlayerDeath; }
        private void OnDisable() => CloseSettings();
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
            for (int i = 0; i < enemies.Count; i++)
            {
                enemies[i].ActiveIndex = -1;
                enemies[i].gameObject.SetActive(false);
            }
            activeEnemies.Clear();
            if (district != null) district.SetTheme(CurrentTheme);
            gridCount = 0;
            gridFrame = -1;
            gridDirty = true;
            var center = GroundBounds.center;
            Player.transform.SetPositionAndRotation(new Vector3(center.x, GroundBounds.max.y + 1, center.z), Quaternion.identity);
            Player.ResetMovement();
            Player.FaceTravel(Vector3.forward);
            if (ArenaCamera.TryGetComponent<FollowCamera>(out var followCamera)) followCamera.SnapToTarget();
            PlayerHealth.ResetHealth(100, .75f);
            Player.enabled = play;
            Elapsed = 0;
            Kills = 0;
            nextSpawn = Waves.At(0).spawnInterval;
            spawnCount = 0;
            DeferredSpawns = 0;
            Vision.ResetSight();
            State = play ? SessionState.Playing : SessionState.Ready;
            if (Weapons != null) Weapons.ResetWeapons();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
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
            ReadActionButtons();
            Advance(Time.deltaTime);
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
            bool touchPressed = false;
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                foreach (var touch in touchscreen.touches)
                {
                    if (!touch.press.wasPressedThisFrame) continue;
                    touchPressed = true;
                    PressActionButton(touch.startPosition.ReadValue());
                }
            }

            var mouse = Mouse.current;
            if (!touchPressed && mouse != null && mouse.leftButton.wasPressedThisFrame)
                PressActionButton(mouse.position.ReadValue());
        }

        private void PressActionButton(Vector2 screenPoint)
        {
            Vector2 point = PrototypeGUI.FromScreen(screenPoint);
            if (PrototypeGUI.RollButton.Contains(point)) Player.RequestRoll();
            else if (PrototypeGUI.JumpButton.Contains(point)) Player.RequestJump();
            else if (PrototypeGUI.SwitchButton.Contains(point) && Weapons != null) Weapons.SwitchWeapon();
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
            if (!IsRunning || Ground == null || ActiveCount >= CurrentWave.populationLimit) return false;
            var phase = CurrentWave;
            int sequence = spawnCount + 1;
            EnemySettings definition = Settings;
            if (AmbusherSettings != null && phase.ambusherEvery > 0 && sequence % phase.ambusherEvery == 0)
                definition = AmbusherSettings;
            else if (BruteSettings != null && phase.bruteEvery > 0 && sequence % phase.bruteEvery == 0)
                definition = BruteSettings;
            else if (FastSettings != null && phase.fastEvery > 0 && sequence % phase.fastEvery == 0)
                definition = FastSettings;
            var planes = GeometryUtility.CalculateFrustumPlanes(ArenaCamera);
            for (int attempt = 0; attempt < 128; attempt++)
            {
                Vector3 point;
                if (attempt < 88)
                {
                    Vector2 sample = Random.insideUnitCircle * (attempt < 48 ? 18f : 34f);
                    point = Player.transform.position + new Vector3(sample.x, 0, sample.y);
                }
                else
                {
                    point = new Vector3(Random.Range(GroundBounds.min.x, GroundBounds.max.x), GroundBounds.max.y,
                        Random.Range(GroundBounds.min.z, GroundBounds.max.z));
                }
                point = ArenaDistrict.SnapToStreet(point, GroundBounds);
                if (point.x < GroundBounds.min.x + 1 || point.x > GroundBounds.max.x - 1
                    || point.z < GroundBounds.min.z + 1 || point.z > GroundBounds.max.z - 1) continue;
                var ray = new Ray(new Vector3(point.x, GroundBounds.max.y + 2, point.z), Vector3.down);
                if (!Ground.Raycast(ray, out var groundHit, GroundBounds.size.y + 3)) continue;
                point = groundHit.point + Vector3.up;
                if ((point - Player.transform.position).sqrMagnitude < definition.minimumSpawnDistance * definition.minimumSpawnDistance) continue;
                if (ArenaCover.Occupies(point)) continue;
                var bounds = new Bounds(point, new Vector3(1.5f, 2.5f, 1.5f));
                if (GeometryUtility.TestPlanesAABB(planes, bounds) && (attempt < 24 || Vision.CanSee(point))) continue;
                EnemyController available = null;
                for (int i = 0; i < enemies.Count; i++)
                    if (!enemies[i].gameObject.activeSelf) { available = enemies[i]; break; }
                if (available == null)
                {
                    available = Instantiate(EnemyPrefab, transform);
                    enemies.Add(available);
                }
                available.Spawn(this, definition, point);
                available.FaceEntrance(Player.transform.position);
                spawnCount++;
                return true;
            }
            return false;
        }
        public void RegisterKill() { if (IsRunning) Kills++; }

        private void OnGUI()
        {
            if (PlayerHealth == null) return;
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
                string time = elapsedSec > SurvivalDuration ? $"{elapsedSec}s" : $"{elapsedSec}/180";
                hudStatsText = $"HP {currentHp}/{maxHp}   Time {time}\nEnemies {activeCount}   Kills {Kills}   {Vision.TimeOfDay}";
            }
            GUI.Label(new Rect(16, 50, 448, 50), hudStatsText);
            GUI.Label(new Rect(16, 89, 240, 24), ArenaDistrict.ThemeName(CurrentTheme));
            if (IsRunning)
            {
                if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden) DrawRescueObjective();
                if (GUI.Button(PrototypeGUI.SettingsButton, "Settings")) OpenSettings();
                GUI.Box(PrototypeGUI.JumpButton, "Jump (X)", GUI.skin.button);
                int rollTenths = Player.RollCooldownRemaining > 0 ? Mathf.CeilToInt(Player.RollCooldownRemaining * 10f) : 0;
                if (rollTenths != hudRollTenths)
                {
                    hudRollTenths = rollTenths;
                    hudRollText = rollTenths > 0 ? $"Roll\n{rollTenths * .1f:F1}s" : "Roll (Shift)";
                }
                GUI.Box(PrototypeGUI.RollButton, hudRollText, GUI.skin.button);
                if (Weapons != null)
                {
                    if (Weapons.ActiveSlot != hudWeaponSlot)
                    {
                        hudWeaponSlot = Weapons.ActiveSlot;
                        var weapon = Weapons.ActiveWeapon;
                        hudWeaponText = $"{weapon.displayName}  {Weapons.ActiveSlot + 1}/{Weapons.SlotCount}\nRange {weapon.range:g}\nSwitch (Space)";
                    }
                    GUI.Box(PrototypeGUI.SwitchButton, hudWeaponText, GUI.skin.button);
                }
            }
            if (!IsRunning)
            {
                string result = State == SessionState.Won ? (CanAdvance ? "Route cleared" : "Rescued by the embassy") : "Defeated";
                GUI.Box(new Rect(width / 2f - 140, height / 2f - 100, 280, 210), $"{result}\nTime {Elapsed:F1}s   Kills {Kills}");
                if (CanAdvance && GUI.Button(new Rect(width / 2f - 100, height / 2f - 66, 200, 35), "Next Map (Enter)")) AdvanceToNextMap();
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f - 25, 200, 45), "Restart (R)")) Restart();
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f + 35, 200, 45), "Title")) ReturnToTitle();
            }
        }

        private void DrawOpening(float width, float height)
        {
            const float panelWidth = 408f;
            float left = (width - panelWidth) * .5f;
            float top = height * .5f - 168f;
            openingText ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 14 };
            GUI.Box(new Rect(left, top, panelWidth, 336f), "Zombie Survivor");
            GUI.Label(new Rect(left + 20f, top + 35f, panelWidth - 40f, 155f),
                "You came to the coast on holiday. Then an earthquake cut the roads, and a virus turned everyone around you into zombies.\n\n"
                + "You call the embassy for help.\n"
                + "Embassy: \"Get to the rescue pier east of the botanical garden. We can only pick you up there.\"\n[Call disconnected]", openingText);
            GUI.Label(new Rect(left + 20f, top + 179f, panelWidth - 40f, 57f),
                "Survive each district. Reach the rescue pier.\nWASD / drag to move. Q/E / drag to look.\nX to jump, Shift to roll, Space to switch weapons.", openingText);
            if (GUI.Button(new Rect(left + 24f, top + 239f, panelWidth - 48f, 42f), "Start escape (Enter)")) Restart();
            if (GUI.Button(new Rect(left + 24f, top + 288f, panelWidth - 48f, 35f), "Settings")) OpenSettings();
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
            GUI.Label(new Rect(16, 112, 240, 42), rescueHudText);
        }

        private void DrawSettings(float width, float height)
        {
            float left = width * .5f - 128;
            float top = height * .5f - 134;
            GUI.Box(new Rect(left - 12, top, 280, 268), "Camera Settings");
            var camera = ArenaCamera.GetComponent<FollowCamera>();
            if (camera != null)
            {
                string orbit = camera.Mode == FollowCamera.CameraMode.Orbit ? "Free Orbit  (Selected)" : "Free Orbit";
                string following = camera.Mode == FollowCamera.CameraMode.FollowFacing ? "Follow Facing  (Selected)" : "Follow Facing";
                if (GUI.Button(new Rect(left, top + 36, 256, 48), orbit)) camera.SetMode(FollowCamera.CameraMode.Orbit);
                if (GUI.Button(new Rect(left, top + 90, 256, 48), following)) camera.SetMode(FollowCamera.CameraMode.FollowFacing);
                string overview = camera.Mode == FollowCamera.CameraMode.Overview ? "Overview 24°  (Selected)" : "Overview 24°";
                if (GUI.Button(new Rect(left, top + 144, 256, 48), overview)) camera.SetMode(FollowCamera.CameraMode.Overview);
            }
            if (GUI.Button(new Rect(left + 42, top + 208, 172, 42), State == SessionState.Playing ? "Resume" : "Back"))
                CloseSettings();
        }
    }
}

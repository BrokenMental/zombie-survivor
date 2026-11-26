using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    public sealed class EncounterSession : MonoBehaviour
    {
        public enum SessionState { Ready, Playing, Won, Lost }
        public const float SurvivalDuration = 180;
        public const float ArenaHalfSize = 80f;
        private static readonly Color HealthTrack = new Color(.06f, .09f, .12f, .92f);
        private static readonly Color HealthFill = new Color(.98f, .36f, .28f);
        public PlayerController Player;
        public Camera ArenaCamera;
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
        public WaveSettings.Phase CurrentWave => Waves.At(Elapsed);
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        public int SpawnedCount => spawnCount;
        public int DeferredSpawns { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        public int ActiveCount
        {
            get { int count = 0; foreach (var enemy in enemies) if (enemy.gameObject.activeSelf) count++; return count; }
        }
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private float nextSpawn;
        private int spawnCount;
        private float resumeTimeScale;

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
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            Player.SetGroundBounds(GroundBounds);
            if (Ground != null && Player.BodyVisual != null && Player.BodyVisual.TryGetComponent<Renderer>(out var body))
            {
                gameObject.AddComponent<ArenaDistrict>().Build(GroundBounds, body.sharedMaterial);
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
        public void ReturnToTitle() => ResetEncounter(false);

        private void ResetEncounter(bool play)
        {
            CloseSettings();
            foreach (var enemy in enemies) enemy.gameObject.SetActive(false);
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
                    else if (State != SessionState.Ready && keyboard.rKey.wasPressedThisFrame) Restart();
                }
                return;
            }
            ReadActionButtons();
            Advance(Time.deltaTime);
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
            Elapsed = Mathf.Min(SurvivalDuration, Elapsed + deltaTime);
            if (PlayerHealth.IsDead) { Finish(SessionState.Lost); return; }
            if (Elapsed >= SurvivalDuration) { Finish(SessionState.Won); return; }
            nextSpawn -= deltaTime;
            if (previousWave != CurrentWave) nextSpawn = Mathf.Min(nextSpawn, CurrentWave.spawnInterval);
            if (nextSpawn <= 0)
            {
                if (!TrySpawn() && ActiveCount < CurrentWave.populationLimit) DeferredSpawns++;
                nextSpawn = Mathf.Max(.1f, CurrentWave.spawnInterval);
            }
        }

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
                foreach (var enemy in enemies) if (!enemy.gameObject.activeSelf) { available = enemy; break; }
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
            foreach (var enemy in enemies)
            {
                if (!enemy.gameObject.activeSelf || enemy.Health.IsDead || !enemy.VisibleToPlayer) continue;
                Vector3 head = enemy.transform.position + Vector3.up * 1.35f;
                Vector3 screen = ArenaCamera.WorldToScreenPoint(head);
                if (screen.z <= 0) continue;
                Vector2 point = PrototypeGUI.FromScreen(screen);
                if (point.x < 0 || point.x > PrototypeGUI.Width || point.y < 0 || point.y > PrototypeGUI.Height)
                    continue;
                if (ArenaCover.Blocks(ArenaCamera.transform.position, head)) continue;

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
                GUI.Box(new Rect(width / 2f - 140, height / 2f - 125, 280, 250), "Zombie Survivor\nSurvive for 3 minutes\nMove: WASD / drag left side\nLook: Q/E / drag right side\nJump: X   Roll: Shift   Switch: Space");
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f + 25, 200, 45), "Start (Enter)")) Restart();
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f + 76, 200, 35), "Settings")) OpenSettings();
                return;
            }
            GUI.Label(new Rect(16, 50, 448, 50), $"HP {PlayerHealth.Current}/{PlayerHealth.Maximum}   Time {Elapsed:F0}/180\nEnemies {ActiveCount}   Kills {Kills}");
            if (IsRunning)
            {
                if (GUI.Button(PrototypeGUI.SettingsButton, "Settings")) OpenSettings();
                GUI.Box(PrototypeGUI.JumpButton, "Jump (X)", GUI.skin.button);
                string rollLabel = Player.RollCooldownRemaining > 0
                    ? $"Roll\n{Player.RollCooldownRemaining:F1}s"
                    : "Roll (Shift)";
                GUI.Box(PrototypeGUI.RollButton, rollLabel, GUI.skin.button);
                if (Weapons != null)
                {
                    var weapon = Weapons.ActiveWeapon;
                    GUI.Box(PrototypeGUI.SwitchButton,
                        $"{weapon.displayName}  {Weapons.ActiveSlot + 1}/{Weapons.SlotCount}\nRange {weapon.range:g}\nSwitch (Space)", GUI.skin.button);
                }
            }
            if (!IsRunning)
            {
                string result = State == SessionState.Won ? "Survived!" : "Defeated";
                GUI.Box(new Rect(width / 2f - 140, height / 2f - 100, 280, 210), $"{result}\nTime {Elapsed:F1}s   Kills {Kills}");
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f - 25, 200, 45), "Restart (R)")) Restart();
                if (GUI.Button(new Rect(width / 2f - 100, height / 2f + 35, 200, 45), "Title")) ReturnToTitle();
            }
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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    [DefaultExecutionOrder(-5)]
    public sealed partial class EncounterSession : MonoBehaviour
    {
        public enum SessionState { Ready, Playing, Won, Lost }
        public const float SurvivalDuration = 180;
        public static Vector2 InitialSize => ArenaDistrict.SizeFor(ArenaDistrict.Theme.SeasidePromenade);
        private static readonly Color HealthTrack = new Color(.13f, .18f, .24f, .80f);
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
        public bool IntroPlaying { get; private set; }
        public bool WaitingForQuakeReaction { get; private set; }
        public bool IsBiteVignettePlaying => biteVignetteActive;
        public bool IsCinematicPlaying => IntroPlaying || IsLobbyScenePlaying || biteVignetteActive;
        public bool IsLobbyScenePlaying => lobbyStage is LobbyStage.Looking or LobbyStage.Speaking or LobbyStage.Closing;
        internal float LobbyLookTime { get; private set; }
        internal bool LookingAroundLobby => lobbyStage == LobbyStage.Looking;
        public bool SettingsOpen { get; private set; }
        public bool MapOpen { get; private set; }
        internal bool InventoryOpen { get; private set; }
        public bool IsRunning => State == SessionState.Playing && !SettingsOpen && !MapOpen && !InventoryOpen && !choosing;
        internal bool ShowsInteractionControl => IsRunning && FindInteraction().prompt != null;
        internal bool ShowsPickupControl => IsRunning && FindPickup().prompt != null;
        private int interactionPressFrame = -1;
        private int pickupPressFrame = -1;
        private int lastFlashlightFrame = -1;
        private int lastFlashlightMountFrame = -1;
        private int lastFlashlightStrengthFrame = -1;
        internal bool CoversInteractionControl(Vector2 point) =>
            InventoryOpen || (IsPlayerGrabbed && GrabButtonRect(PrototypeGUI.Width, PrototypeGUI.Height).Contains(point))
            || PrototypeGUI.InventoryButton.Contains(point) || PrototypeGUI.VitalsPanel.Contains(point)
            || (!Driving && Weapons != null && PrototypeGUI.SupplyButton.Contains(point))
            || (actionRect.Contains(point) && (interactionPressFrame == Time.frameCount || ShowsInteractionControl))
            || (lootRect.Contains(point) && (pickupPressFrame == Time.frameCount || ShowsPickupControl));
        public ArenaDistrict.Theme CurrentTheme { get; private set; }
        public bool PowerOn => district != null && district.AnyGeneratorRunning;
        public int DecoyCount => inventory.Count(InventoryItem.Decoy);
        private readonly SurvivorInventory inventory = new();
        private bool showProgressItems;
        private int inventoryPage;
        private int selectedInventorySlot = -1;
        private string inventoryNotice;
        internal Bounds StartingHouseInterior => district.StartingHouseInterior;
        public ArenaDistrict.BuildingLight CurrentBuilding => district != null && Player != null ? district.BuildingAt(Player.transform.position) : null;
        internal ArenaDistrict.BuildingLight BuildingAt(Vector3 point) => district != null ? district.BuildingAt(point) : null;
        internal ArenaDistrict.BuildingDoor SuiteDoor => district != null ? district.SuiteDoor : null;

        internal float DoorwayProximity(Vector3 point)
        {
            if (district == null) return 0f;
            float nearest = 3.6f * 3.6f;
            var doors = district.BuildingDoors;
            for (int i = 0; i < doors.Count; i++)
            {
                var door = doors[i];
                Vector3 delta = door.Target - point;
                if (Mathf.Abs(delta.y) > 1.25f || door.IsJammed) continue;
                nearest = Mathf.Min(nearest, delta.x * delta.x + delta.z * delta.z);
            }
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.6f, 1.65f, Mathf.Sqrt(nearest)));
        }
        internal void UpdateRoomLamps(float night) => district?.UpdateRoomLamps(night, OpeningBrightness, Player.transform.position);
        internal float LampShadowWeight(Vector3 position) => district?.LampShadowWeight(position) ?? 0f;
        public bool CanAdvance => State == SessionState.Won && (Campaign ? !FinalStage : CurrentTheme != ArenaDistrict.Theme.BotanicalGarden);
        public Vector3 RescuePoint => district != null ? district.Destination : GroundBounds.center;
        internal float StreetHeight(Vector3 position) => district != null ? district.StreetHeight(position) : GroundBounds.max.y;

        internal void FollowStreet(Vector3 from, ref Vector3 to)
        {
            float previous = StreetHeight(from);
            if (Mathf.Abs(from.y - previous - 1f) <= .055f)
                to.y += StreetHeight(to) - previous;
        }
        public WaveSettings.Phase CurrentWave => Waves.At(Elapsed);
        public float Elapsed { get; private set; }
        private const int SnackDuration = 30;
        // Preserve fractional start times so the first countdown frame never shows 31.
        private double snackUntil;
        internal float SnackRemaining => Mathf.Max(0f, (float)(snackUntil - Elapsed));

        internal bool TryEatSnack()
        {
            if (BeforeStreet || SnackRemaining > 0f || State != SessionState.Playing) return false;
            snackUntil = (double)Elapsed + SnackDuration;
            if (Campaign) food = Mathf.Min(100, food + 55);
            return true;
        }

        // The session advances before movement. Split a step that straddles expiry.
        internal float SnackSecondsInStep(float dt) =>
            snackUntil > 0d ? Mathf.Clamp((float)(snackUntil - Elapsed + dt), 0f, dt) : 0f;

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
        private int hudStamina = -1;
        private int hudSnackSeconds;
        private string hudSnackText;
        private float damageTrailStart;
        private float damageTrailTime;
        private string hudStaminaText;
        private Texture2D hudSkyIcons;
        private string hudHealthText = string.Empty;
        private bool showHealthTip;
        private float vitalTipUntil;
        private string objectiveTimer;
        private string hudTimeText = string.Empty;
        private int hudRollTenths = -1;
        private string hudRollStatus;
        private readonly WeaponSwitchDisplay weaponSwitchDisplay = new WeaponSwitchDisplay();
        private string pickupNotice;
        private float pickupNoticeUntil;
        private string interactionTooltip;
        private float interactionTooltipUntil;
        private string dialogueSpeaker;
        // Split once per line so a composed character never appears in pieces.
        private sealed class DialogueText
        {
            private string line;
            private int[] starts;
            private int shown;
            private float elapsed;
            private const float SecondsPerLetter = .045f;

            internal string Visible { get; private set; }
            internal bool Typing => starts != null && shown < starts.Length;
            internal float Duration => (starts?.Length ?? 0) * SecondsPerLetter;

            internal void Begin(string text)
            {
                line = text ?? string.Empty;
                starts = System.Globalization.StringInfo.ParseCombiningCharacters(line);
                elapsed = 0f;
                shown = 0;
                Visible = string.Empty;
                Advance(0f);
            }

            internal void Advance(float dt)
            {
                if (!Typing) return;
                elapsed += dt;
                int count = Mathf.Min(starts.Length, 1 + Mathf.FloorToInt(elapsed / SecondsPerLetter));
                if (count == shown) return;
                shown = count;
                Visible = Typing ? line.Substring(0, starts[count]) : line;
            }

            internal bool Complete()
            {
                if (!Typing) return false;
                shown = starts.Length;
                Visible = line;
                return true;
            }
        }

        private readonly DialogueText openingDialogue = new();
        private readonly DialogueText timedDialogue = new();
        private readonly DialogueText biteDialogue = new();
        private int typedBiteStage = -1;
        private bool introLineStarted;
        private float dialogueUntil;
        private bool lowBatteryWarned;
        private int lastInteractionFrame = -1;
        private int lastPickupFrame = -1;
        internal EnemyController GrabbingEnemy { get; private set; }
        public bool IsPlayerGrabbed => GrabbingEnemy != null;
        public float GrabStruggle { get; private set; }
        internal float StrugglePulse => Mathf.Clamp01(1f - (Time.time - lastStruggleTapAt) / .18f);
        internal float GrabBitePhase => GrabbingEnemy != null ? Mathf.Repeat(.5f + (Time.time - nextBiteAt) / .95f, 1f) : 0f;
        internal bool CanGrabPlayer => !Driving && IsRunning && !IsCinematicPlaying && GrabbingEnemy == null
            && Time.time >= nextGrabAllowedAt && Player != null && !Player.IsRolling
            && !Player.IsResting && (!Player.IsHiding || Player.IsProne) && !Player.IsTraversing;
        private float nextBiteAt;
        private float nextGrabAllowedAt;
        private float lastStruggleTapAt = float.NegativeInfinity;
        private Vector3 grabFacing = Vector3.forward;
        private const float FirstMapBiteEventAt = 30f;
        private const float BiteEventSearchUntil = FirstMapBiteEventAt + 7f;
        private const float BiteRunTime = 2.2f;
        private const float BiteContactDistance = .49f;
        private const float BiteSpawnMinDistance = 14f;
        private bool leftStartingHotel, descendingOutside;
        private enum LobbyStage { Pending, Looking, Speaking, Closing, Done }
        private LobbyStage lobbyStage;
        private const float LobbyLookDuration = 2.45f;
        private bool biteVignetteTriggered;
        private bool biteVignetteActive;
        private bool biteVignetteCompleted;
        private float biteVignetteElapsed;
        private float nextBiteRouteSearch;
        private bool biteActorsRevealed;
        private float biteRevealTime;
        private Vector3 biteRevealViewpoint;
        private Vector3 biteTrackingOffset;
        private int biteVignetteStage;
        private Vector3 biteVignetteDir;
        private GameObject vignetteVictim;
        private MeshFilter vignetteVictimMesh;
        private TravelerArms vignetteVictimArms;
        private TravelerRig vignetteVictimRig;
        private Material vignetteVictimFace;
        private Transform vignetteVictimFaceTransform;
        private bool vignetteVictimFalling;
        private Vector3 vignetteFallStart;
        private Quaternion vignetteFallRotation;
        private EnemyController vignetteZombie;
        private float vignetteZombiePhase;
        private int introStep;
        private float introStepElapsed;
        private bool introWakeTriggered, introYawnTriggered, introYawnFinished;
        private float introYawnStart, windowLookStart;
        private const float WakeDelay = .55f;
        private const float SeatTime = WakeDelay + ArenaModels.WakeUpRig.SeatedAt;
        private float roomScan;
        private bool seatedLineRead;
        private static readonly (string speaker, string line)[] IntroLines =
        {
            ("주인공", "엥? 뭐가 이렇게 어질러져있지?"),
            ("TV 뉴스 속보", "긴급 속보입니다. 지진 이후 해안 일대에 좀비가 나타났습니다.\n해안에 계신 분들은 즉시 대피하십시—"),
            ("주인공", "헉 저긴 여기 주변 아닌가?"),
            ("휴대폰 · 대사관", "여보세요? 대사관 구조팀입니다. 구조 부두로 오십—"),
            ("주인공", "여보세요? 어느 부두요?")
        };
        private GUIStyle openingText;
        private const float LightsOnDuration = 2.2f;
        private float quakeElapsed, lightsOnRemaining;
        private float OpeningBrightness
        {
            get
            {
                if (State == SessionState.Ready) return 0f;
                if (lightsOnRemaining <= 0f) return 1f;
                // The blackout overlay and the bedside lamp follow the same two attempts to turn on.
                float t = LightsOnDuration - lightsOnRemaining;
                if (RuntimeOptions.Steady) return Mathf.SmoothStep(0f, 1f, t / LightsOnDuration);
                if (t < .30f) return Mathf.SmoothStep(0f, .32f, t / .30f);
                if (t < .50f) return Mathf.SmoothStep(.32f, .06f, (t - .30f) / .20f);
                if (t < .84f) return Mathf.SmoothStep(.06f, .54f, (t - .50f) / .34f);
                if (t < 1.06f) return Mathf.SmoothStep(.54f, .20f, (t - .84f) / .22f);
                return Mathf.SmoothStep(.20f, 1f, (t - 1.06f) / (LightsOnDuration - 1.06f));
            }
        }
        private int shownRescueDistance = -1;
        private string shownRescueDirection;
        private string rescueHudText;
        private int shownHotelFloor = -1;
        private string hotelLocation;
        private float nextSpawn;
        private float nextShelterChange;
        private const float NearbyShelterRange = 43f;
        private float nextGeneratorNoise;
        private float nextHoldPush;
        private int spawnCount;
        private float resumeTimeScale;
        private ArenaDistrict district;
        internal bool CatchesFoot(Vector3 root, Vector3 direction, float step) =>
            district != null && district.CatchesFoot(root, direction, step);
        private FollowCamera followCamera;
        private BattleRangeOverlay rangeOverlay;
        private readonly Plane[] spawnPlanes = new Plane[6];
        private Vector3 lastFootstepPosition;
        private float footstepDistance;
        private ExplorationMap explorationMap;
        private PlayerHitFeedback playerHit;
        internal BattleAudio Audio { get; private set; }
        private static readonly FollowCamera.CameraMode[] CameraModes =
        {
            FollowCamera.CameraMode.Orbit, FollowCamera.CameraMode.FollowFacing,
            FollowCamera.CameraMode.FirstPerson, FollowCamera.CameraMode.Overview
        };
        private const float CameraMenuHeight = 116f;
        private bool cameraMenuOpen;
        private int volumeTouch = -1;
        private bool volumeMouseDrag;

        public void OpenSettings()
        {
            if (choosing || SettingsOpen || MapOpen || InventoryOpen || (State != SessionState.Ready && State != SessionState.Playing)) return;
            SettingsOpen = true;
            if (State == SessionState.Playing)
            {
                resumeTimeScale = Time.timeScale;
                Time.timeScale = 0;
            }
            SetAudioPaused(true);
        }

        public void CloseSettings()
        {
            if (!SettingsOpen) return;
            Audio?.SavePreferences();
            RuntimeOptions.Save();
            bindingSlot = -1;
            campaignMenuOpen = bindingsOpen = optionsOpen = cameraMenuOpen = volumeMouseDrag = false;
            volumeTouch = -1;
            if (State == SessionState.Playing)
            {
                Time.timeScale = resumeTimeScale;
            }
            SetAudioPaused(false);
            SurvivorInput.ConsumeMenuPress();
            SettingsOpen = false;
        }

        private void OpenMap()
        {
            if (!IsRunning) return;
            explorationMap.Discover(this, district, immediate: true);
            explorationMap.BeginView();
            MapOpen = true;
            resumeTimeScale = Time.timeScale;
            Time.timeScale = 0;
            SetAudioPaused(true);
        }

        private void CloseMap()
        {
            if (!MapOpen) return;
            Time.timeScale = resumeTimeScale;
            SurvivorInput.ConsumeMenuPress();
            MapOpen = false;
            SetAudioPaused(false);
        }

        private void OpenInventory()
        {
            if (!IsRunning || IsCinematicPlaying || IsPlayerGrabbed || Player.IsTraversing) return;
            selectingGear = false;
            showEquipment = showProgressItems = false;
            ListEquipment();
            inventoryPage = 0;
            selectedInventorySlot = -1;
            inventoryNotice = null;
            InventoryOpen = true;
            resumeTimeScale = Time.timeScale;
            Time.timeScale = 0;
            SetAudioPaused(true);
        }

        private void CloseInventory()
        {
            if (!InventoryOpen) return;
            SurvivorInput.ConsumeMenuPress();
            InventoryOpen = false;
            fieldOpen = false;
            trunkCar = null;
            Time.timeScale = resumeTimeScale;
            SetAudioPaused(false);
        }

        private void SetAudioPaused(bool paused)
        {
            Audio?.SetPaused(paused, keepMusic: MapOpen);
            if (Weapons != null) Weapons.SetShotAudioPaused(paused);
        }

        private void Awake()
        {
            if (VisualTrial.Horde) Effects = new SceneReactions(this);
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
            RefreshGround();
        }

        private void RefreshGround()
        {
            Bounds next = Ground != null
                ? Ground.bounds : new Bounds(Vector3.zero, new Vector3(InitialSize.x, 0, InitialSize.y));
            if (gridHead != null && GroundBounds.Equals(next)) return;
            GroundBounds = next;
            gridOrigin = GroundBounds.min - new Vector3(4f, 0f, 4f);
            gridWidth = Mathf.CeilToInt((GroundBounds.size.x + 8f) * InvGridCellSize);
            gridDepth = Mathf.CeilToInt((GroundBounds.size.z + 8f) * InvGridCellSize);
            gridHead = new int[gridWidth * gridDepth];
        }

        private void Start()
        {
            RuntimeOptions.Load();
            ActionBindings.Load();
            InitStorage();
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
            Audio = new BattleAudio(this);
            playerHit = new PlayerHitFeedback();
            PlayerHealth.Damaged += OnPlayerDamaged;
            if (BattleAudio.Comparing)
            {
                Audio.SetMasterVolume(1);
                Audio.SetMuted(false);
                StartNewEscape();
                SkipIntro();
                return;
            }
            ResetEncounter(false);
            if (Application.platform == RuntimePlatform.WindowsPlayer && EnemyPrefab != null)
                StartCoroutine(PrepareCrowd());
        }

        private System.Collections.IEnumerator PrepareCrowd()
        {
            // Pay the first prefab, material and pose costs across loading and menu
            // frames. Never call Spawn, advance the wave RNG or register a live enemy.
            int count = RuntimeOptions.Effective == RuntimeOptions.Quality.Economy ? 16 : 100;
            for (int i = 0; i < count && !IsRunning; i++)
            {
                var spare = Instantiate(EnemyPrefab, transform);
                spare.gameObject.SetActive(false);
                if (Settings != null) spare.PrepareAppearance(this, Settings);
                enemies.Add(spare);
                if ((i & 3) == 3) yield return null;
            }
            if (Waves == null || Waves.phases == null) yield break;
            // Start with the two most common sources of first-use geometry.
            foreach (var kind in new[] { EnemySettings.EnemyKind.Walker, EnemySettings.EnemyKind.Armored })
            {
                float idle = 0;
                ArenaModels.ZombiePose(kind, 0, ref idle);
                // Fill the standard samples first. Limit preparation time per menu frame.
                double slice = Time.realtimeSinceStartupAsDouble;
                for (int pass = 0; pass < 2; pass++)
                for (int frame = 0; frame < ArenaModels.WalkSamples; frame++)
                {
                    if (IsRunning && !IsCinematicPlaying) yield break;
                    float step = (frame + pass * .5f) / ArenaModels.WalkSamples;
                    ArenaModels.ZombiePose(kind, .0001f, ref step, true, pass != 0);
                    if (Time.realtimeSinceStartupAsDouble - slice < .0015) continue;
                    yield return null;
                    slice = Time.realtimeSinceStartupAsDouble;
                }
            }
            int seen = 0;
            foreach (var wave in Waves.phases)
            foreach (var kind in wave.variants ?? System.Array.Empty<EnemySettings>())
            {
                if (kind == null || (seen & (1 << (int)kind.kind)) != 0) continue;
                seen |= 1 << (int)kind.kind;
                if (IsRunning && !IsCinematicPlaying) yield break;
                float phase = 0f;
                ArenaModels.ZombiePose(kind.kind, 0f, ref phase);
                yield return null;
                if (IsRunning && !IsCinematicPlaying) yield break;
                ArenaModels.ZombiePose(kind.kind, .001f, ref phase, true);
                yield return null;
            }

            // Patrol and pursuit have separate mesh caches. A crowd otherwise creates
            // the patrol cycle and close-range attacks during the first few shots.
            if (RuntimeOptions.Effective == RuntimeOptions.Quality.Economy) yield break;
            foreach (var kind in new[] { EnemySettings.EnemyKind.Walker, EnemySettings.EnemyKind.Armored })
            {
                double slice = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < ArenaModels.WalkSamples + ArenaModels.StrikeSamples; i++)
                {
                    if (IsRunning && !IsCinematicPlaying) yield break;
                    if (i < ArenaModels.WalkSamples)
                    {
                        float phase = (float)i / ArenaModels.WalkSamples;
                        ArenaModels.ZombiePose(kind, .0001f, ref phase);
                    }
                    else
                    {
                        float progress = (float)(i - ArenaModels.WalkSamples) / (ArenaModels.StrikeSamples - 1);
                        ArenaModels.ZombieAttackPose(kind, progress, near: true);
                    }
                    if (Time.realtimeSinceStartupAsDouble - slice < .0015) continue;
                    yield return null;
                    slice = Time.realtimeSinceStartupAsDouble;
                }
            }
        }

        // At most six shared damage materials across the crowd, also used by falling bodies.
        private readonly Material[,] damaged = new Material[2, 3];

        internal Material DamagedSurface(Material source, bool armor, int stage)
        {
            ref Material skin = ref damaged[armor ? 1 : 0, stage - 1];
            if (skin) return skin;
            var shader = Resources.Load<Shader>("UndeadWear");
            if (!shader || !shader.isSupported) return source;
            skin = new Material(source) { shader = shader };
            skin.SetFloat("_Wear", stage);
            skin.SetFloat("_Plate", armor ? 1 : 0);
            return skin;
        }

        private void OnDestroy()
        {
            foreach (var surface in damaged) if (surface) Destroy(surface);
            if (PlayerHealth != null)
            {
                PlayerHealth.Died -= OnPlayerDeath;
                PlayerHealth.Damaged -= OnPlayerDamaged;
            }
            Audio?.ReleaseEngine();
            playerHit?.Dispose();
            CleanupBiteVignette(destroyVictim: true);
            explorationMap?.Dispose();
            survivor?.Dispose();
            foreach (var member in team) member?.Dispose();
            workerRig?.Dispose();
            workerArms?.Dispose();
            if (workerExpression != null) Destroy(workerExpression);
            weaponSwitchDisplay.Dispose();
            Effects?.Dispose();
            HudPaint.Release();
            RuntimeOptions.Restore();
        }

        private void OnEnable() => SetAudioPaused(false);

        private void OnDisable()
        {
            EndChoice();
            CloseSettings();
            CloseMap();
            CloseInventory();
            SetAudioPaused(true);
        }
        public bool DamagePlayerAtHeight(int damage, float worldY)
        {
            // Classify sound only, before the hit reaction changes the player's pose.
            float height = worldY - Player.transform.position.y - ArenaModels.CrouchTorsoOffset.y * Player.CrouchPoseBlend;
            var region = height < -.36f ? Health.HitRegion.LowerBody
                : height < -.08f ? Health.HitRegion.Abdomen : Health.HitRegion.UpperBody;
            return PlayerHealth.TakeDamage(damage, region);
        }

        private void OnPlayerDamaged()
        {
            if (Campaign)
            {
                if (fieldDressings > 0)
                {
                    fieldDressings--;
                    ShowInteractionTooltip("예비 붕대 · 부상 누적 1회 방지");
                }
                else wounds = Mathf.Min(3, wounds + 1);
            }
            playerHit.Play();
            Audio.PlayPlayerHit(PlayerHealth.LastHitRegion);
        }

        private void OnPlayerDeath() => Finish(SessionState.Lost);

        private void Finish(SessionState result)
        {
            if (!IsRunning) return;
            if (IsLobbyScenePlaying) FinishLobbyScene();
            State = result;
            if (Campaign && CanAdvance) RecordShelter();
            snackUntil = 0f;
            Player.enabled = false;
            if (Weapons != null) Weapons.StopShotEffects();
            Audio.StopEncounter();
        }

        public void Restart()
        {
            if (Campaign) StartCampaign();
            else
            {
                bool heardArrival = State == SessionState.Lost && lobbyStage == LobbyStage.Done;
                ResetEncounter(true, false);
                if (heardArrival) lobbyStage = LobbyStage.Done;
            }
        }
        public void StartNewEscape()
        {
            if (Campaign)
            {
                stageNumber = 0;
                CurrentTheme = ArenaDistrict.Theme.SeasidePromenade;
            }
            ResetEncounter(true, CurrentTheme == ArenaDistrict.Theme.SeasidePromenade);
        }
        private void ContinueAfterQuake()
        {
            if (openingDialogue.Complete()) return;
            StartNewEscape();
            if (IntroPlaying) lightsOnRemaining = LightsOnDuration;
        }

        private void StartLobbyScene()
        {
            lobbyStage = LobbyStage.Looking;
            LobbyLookTime = 0f;
            openingDialogue.Begin(null);
            // Keep the face above the dialogue and choose the clearer side of the landing.
            Vector3 focus = Player.transform.position + Vector3.up * .24f;
            Vector3 forward = Player.transform.forward;
            Vector3 side = Player.transform.right;
            Vector3 front = focus + forward * 1.95f + Vector3.up * .14f;
            Vector3 left = ArenaCover.CameraPosition(focus, front - side * .72f);
            Vector3 right = ArenaCover.CameraPosition(focus, front + side * .72f);
            Vector3 camera = (left - focus).sqrMagnitude >= (right - focus).sqrMagnitude ? left : right;
            if ((camera - focus).sqrMagnitude < 1f)
                camera = ArenaCover.CameraPosition(focus, focus - forward * 1.8f + Vector3.up * .5f);
            followCamera?.SetCinematicShot(camera, focus, snap: true, fieldOfView: 44f);
        }

        private void AdvanceLobbyLine()
        {
            if (lobbyStage == LobbyStage.Speaking && !openingDialogue.Complete())
                lobbyStage = LobbyStage.Closing;
        }

        private void FinishLobbyScene()
        {
            lobbyStage = LobbyStage.Done;
            followCamera?.ClearCinematicShot();
        }

        public void SkipIntro()
        {
            if (!IntroPlaying) return;
            IntroPlaying = false;
            lightsOnRemaining = 0f;
            if (district != null && district.SuitePhone != null) district.SuitePhone.gameObject.SetActive(false);
            district?.SetTvOn(false);
            district?.ReturnRemote();
            if (Player != null)
            {
                Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                if (Player.IsResting) Player.FinishWakeUp();
                explorationMap.WaitForMovement(Player.transform.position, Vision.Facing);
            }
            if (followCamera != null) followCamera.ClearCinematicShot(returnFromIntro: true);
        }
        public void ReturnToTitle()
        {
            stageNumber = 0;
            CurrentTheme = ArenaDistrict.Theme.SeasidePromenade;
            ResetEncounter(false, false);
        }

        public void AdvanceToNextMap()
        {
            if (!CanAdvance) return;
            inventory.LeaveDistrict();
            if (Campaign)
            {
                stageNumber++;
                LoadStage(true);
                return;
            }
            CurrentTheme++;
            ResetEncounter(true, false, keepInventory: true);
        }

        private void ResetEncounter(bool play, bool playIntro = false, bool keepInventory = false, ArrivalCheckpoint resume = null)
        {
            ResetThrow();
            ClearStage();
            Effects?.Clear();
            LeaveCar();
            actionRect = lootRect = default;
            routeDisplay = 0;
            if (!keepInventory) routeReceived = false;
            CloseSettings();
            CloseMap();
            CloseInventory();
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
                district.ReturnRemote();
                district.StartingBed?.Blanket?.SetBlend(0f);
                RefreshGround();
                district.SelectRoute(play && !playIntro, resume, stageNumber);
            }
            gridCount = 0;
            gridFrame = -1;
            gridDirty = true;
            Vector3 start = district != null ? district.StartPosition
                : new Vector3(GroundBounds.center.x, GroundBounds.max.y + 1, GroundBounds.center.z);
            Player.transform.SetPositionAndRotation(start, Quaternion.identity);
            if (keepInventory && routeReceived) ReceiveRoute();
            lastFootstepPosition = Player.transform.position;
            footstepDistance = 0;
            Player.ResetMovement();
            nextPackUpdate = 0f;
            engineListeners.Clear();
            pursuitGroup.Clear();
            doorAttackers.Clear();
            serviceStage = ServiceStage.Call;
            pulsesLeft = 0;
            warnedAttacker = null;
            warnedDoor = null;
            warnedRamAt = 0f;
            Player.FaceTravel(Vector3.forward);
            if (followCamera != null) followCamera.SnapToTarget();
            PlayerHealth.ResetHealth(100, .75f);
            hudHp = -1;
            hudTime = -1;
            damageTrailStart = 0f;
            playerHit.Reset();
            explorationMap.Reset(GroundBounds, district, start);
            Player.enabled = play;
            Elapsed = 0;
            frontAge = Thermal = exertion = 0f;
            NextFront();
            snackUntil = 0f;
            Kills = 0;
            if (!keepInventory)
            {
                inventory.Reset();
                if (Campaign)
                {
                    inventory.TryCollect(InventoryItem.Outfit);
                    inventory.TryCollect(InventoryItem.Shoes);
                    inventory.TryCollect(InventoryItem.Bag);
                }
            }
            Player.SetOutfit(inventory.HasBag, inventory.Worn);
            if (district != null && district.SuitePhone != null)
                district.SuitePhone.gameObject.SetActive(CurrentTheme == ArenaDistrict.Theme.SeasidePromenade);
            nextGeneratorNoise = 0f;
            nextSpawn = SpawnDelay;
            nextShelterChange = 0;
            spawnCount = 0;
            DeferredSpawns = 0;
            Vision.ResetSight();
            State = play ? SessionState.Playing : SessionState.Ready;
            IntroPlaying = false;
            ReleaseGrab(false);
            CleanupBiteVignette(destroyVictim: true);
            biteVignetteTriggered = false;
            biteVignetteCompleted = false;
            nextBiteRouteSearch = FirstMapBiteEventAt;
            leftStartingHotel = descendingOutside = false;
            lobbyStage = LobbyStage.Pending;
            LobbyLookTime = 0f;
            vitalTipUntil = 0f;
            nextGrabAllowedAt = 0f;
            WaitingForQuakeReaction = false;
            quakeElapsed = lightsOnRemaining = 0f;
            introStep = 0;
            introStepElapsed = 0f;
            bool lieInBed = district != null && district.StartingBed.HasValue
                && ((!play && CurrentTheme == ArenaDistrict.Theme.SeasidePromenade) || (play && playIntro));
            if (lieInBed)
            {
                Player.StartLyingInBed(district.StartingBed.Value);
                if (followCamera != null) followCamera.SnapToTarget();
                district.SetTvOn(false);
                IntroPlaying = play && playIntro;
                if (IntroPlaying) ApplyIntroBeatChoreography();
            }
            else
            {
                followCamera?.ClearCinematicShot();
                district?.SetTvOn(false);
            }
            Audio.Reset(play);
            weaponSwitchDisplay.Reset();
            if (Weapons != null) Weapons.ResetWeapons();
            pickupNoticeUntil = 0f;
            interactionTooltip = null;
            interactionTooltipUntil = 0f;
            dialogueSpeaker = null;
            timedDialogue.Begin(null);
            openingDialogue.Begin(null);
            introLineStarted = false;
            typedBiteStage = -1;
            dialogueUntil = 0f;
            lowBatteryWarned = false;
            if (play) ResetWorker(start);
            else if (worker != null) worker.gameObject.SetActive(false);
            if (play && !Campaign && resume == null) RecordArrival(playIntro);
        }

        private void Update()
        {
            SurvivorInput.UpdateDevice();
            UpdatePerformanceDisplay();
            ReadDisplayMode(Keyboard.current);
            if (BattleAudio.Comparing && IsRunning) Audio.ReadComparison(Keyboard.current);
            var pad = SurvivorInput.Pad;
            var keyboard = Keyboard.current;
            if (InFlight) FlyHome();
            if (ReadCampaignMenu(keyboard)) return;
            if (InventoryOpen)
            {
                if (SurvivorInput.Back || keyboard?.iKey.wasPressedThisFrame == true)
                    CloseInventory();
                else if (fieldOpen) ReadField(keyboard);
                else if (trunkCar != null) ReadTrunkInput();
                else if (SurvivorInput.UsingPad) ReadPadInventory(pad);
                else if (keyboard?.bKey.wasPressedThisFrame == true && ActionBindings.ThrowShortcutAvailable) ThrowSelected();
                else if (keyboard != null)
                    for (int i = 0; i < ClothingSlots.Length; i++)
                        if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ToggleClothing(i);
                return;
            }
            if (MapOpen)
            {
                if (SurvivorInput.Back || SurvivorInput.Map)
                    CloseMap();
                else if (!explorationMap.ReadViewInput())
                    ReadActionButtons();
                return;
            }
            if (SettingsOpen)
            {
                ReadPanelControls();
                return;
            }
            if (SurvivorInput.Pause)
            {
                OpenSettings();
                return;
            }
            bool enter = SurvivorInput.Confirm;
            if (State == SessionState.Ready)
            {
                if (ShowContinue)
                {
                    if (enter) { SurvivorInput.ConsumeMenuPress(); ContinueArrival(); }
                    else if (SurvivorInput.Retry) { SurvivorInput.ConsumeMenuPress(); StartNewEscape(); }
                    return;
                }
                if (WaitingForQuakeReaction)
                {
                    openingDialogue.Advance(Time.deltaTime);
                    if (enter || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame))
                        ContinueAfterQuake();
                    return;
                }
                quakeElapsed += Time.deltaTime;
                if (enter || quakeElapsed >= Audio.QuakeDuration + .2f)
                {
                    Audio.StopEncounter();
                    WaitingForQuakeReaction = true;
                    openingDialogue.Begin("....?!");
                }
                return;
            }
            if (!IsRunning)
            {
                if (CanAdvance && enter) { SurvivorInput.ConsumeMenuPress(); AdvanceToNextMap(); }
                else if (SurvivorInput.Retry) { SurvivorInput.ConsumeMenuPress(); Restart(); }
                else if (pad?.buttonEast.wasPressedThisFrame == true) ReturnToTitle();
                return;
            }
            if (IntroPlaying)
            {
                if (lightsOnRemaining > 0f)
                {
                    lightsOnRemaining = enter ? 0f : Mathf.Max(0f, lightsOnRemaining - Time.deltaTime);
                    return;
                }
                // Freeze the body and camera clocks at the edge of the mattress.
                // Only the head and text progress until the player acknowledges the line.
                if (introStep == 0 && !seatedLineRead)
                {
                    float next = introStepElapsed + Time.deltaTime;
                    introStepElapsed = Mathf.Min(next, SeatTime);
                    roomScan += Mathf.Max(0f, next - SeatTime);
                }
                else introStepElapsed += Time.deltaTime;
                UpdateIntroBeat();
                if (!introLineStarted && IntroLineReady)
                {
                    openingDialogue.Begin(IntroLines[introStep].line);
                    introLineStarted = true;
                }
                else if (introLineStarted) openingDialogue.Advance(Time.deltaTime);
                UpdateIntroCamera();
                bool stretchComplete = introStep == 0 && introYawnTriggered && introStepElapsed - introYawnStart >= 3.35f;
                if (stretchComplete || enter || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame))
                    AdvanceIntroStep();
                return;
            }
            if (IsLobbyScenePlaying)
            {
                if (LookingAroundLobby)
                {
                    LobbyLookTime += Time.deltaTime;
                    if (LobbyLookTime >= LobbyLookDuration)
                    {
                        lobbyStage = LobbyStage.Speaking;
                        openingDialogue.Begin("왜 사람이 아무도 없지?");
                    }
                }
                else if (lobbyStage == LobbyStage.Speaking)
                {
                    openingDialogue.Advance(Time.deltaTime);
                    if (enter || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)) AdvanceLobbyLine();
                }
                return;
            }
            if (Time.time < dialogueUntil) timedDialogue.Advance(Time.deltaTime);
            district?.AdvanceInteractions(Time.deltaTime, this);
            if (biteVignetteActive)
            {
                UpdateBiteVignette(Time.deltaTime);
                if (biteVignetteActive) UpdateBiteDialogue(Time.deltaTime);
                if (SurvivorInput.Back || enter)
                    FinishBiteVignette();
                return;
            }
            if (SurvivorInput.Map)
            {
                OpenMap();
                return;
            }
            bool notebook = Campaign && keyboard?.tabKey.wasPressedThisFrame == true;
            if (notebook || SurvivorInput.Inventory)
            {
                OpenInventory();
                fieldOpen = notebook && InventoryOpen;
                if (InventoryOpen) return;
            }
            if (itemFlying) FlyItem(Time.deltaTime);
            if (pulsesLeft > 0 && Time.time >= nextPulse) PulseDecoy();
            if (Driving)
            {
                Drive(Time.deltaTime);
                Advance(Time.deltaTime);
                if (IsRunning) Audio.Tick();
                return;
            }
            UpdateWorker(Time.deltaTime);
            CoordinatePursuit();
            ReadActionButtons();
            if (!IsRunning) return;
            if (IsPlayerGrabbed)
            {
                if (SurvivorInput.Switch || SurvivorInput.Use || SurvivorInput.Press(Key.E, pad?.buttonSouth))
                    RegisterStruggleTap();
                UpdateGrab(Time.deltaTime);
            }
            else
            {
                if (SurvivorInput.Use) Interact();
                else if (SurvivorInput.Held(Key.F, pad?.buttonWest) && Time.time >= nextHoldPush) TryHoldPushProp();
                if (!IsRunning) return;
                if (SurvivorInput.Collect && !SearchSite()) PickUp();
                if (SurvivorInput.Press(Key.L, pad?.dpad.left)) ToggleFlashlight();
                if (SurvivorInput.Press(Key.K, pad?.leftTrigger)) CycleFlashlightMount();
                if (SurvivorInput.Press(Key.J, pad?.rightTrigger)) CycleFlashlightStrength();
                if (SurvivorInput.Press(Key.T, pad?.dpad.right)) UseDecoy();
                if (keyboard?.bKey.wasPressedThisFrame == true && ActionBindings.ThrowShortcutAvailable) QuickThrow();
            }
            district?.CloseStartingRoomAfterExit(Player.transform.position);
            ListenToMovement();
            Advance(Time.deltaTime);
            if (IsRunning) Audio.Tick();
        }

        private (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
            ArenaDistrict.BuildingLight light, ArenaDistrict.VerticalAccess vertical, ArenaDistrict.BuildingWindow window,
            ArenaDistrict.BuildingDoor door, ArenaDistrict.PowerGenerator generator, ArenaDistrict.MovableProp prop, bool television) FindInteraction()
        {
            nearbyCar = null;
            facingWorker = false;
            facingService = false;
            if (Driving) return default;
            if (Player.IsHanging) return ("올라가기", null, null, null, null, null, null, null, null, false);
            if (Player.IsTraversing) return default;
            if (Player.IsResting) return ("일어나기", null, null, null, null, null, null, null, null, false);
            if (Player.IsHiding || district == null) return default;

            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestScore = float.PositiveInfinity;
            (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
                ArenaDistrict.BuildingLight light, ArenaDistrict.VerticalAccess vertical, ArenaDistrict.BuildingWindow window,
                ArenaDistrict.BuildingDoor door, ArenaDistrict.PowerGenerator generator, ArenaDistrict.MovableProp prop, bool television) nearest = default;
            foreach (var container in district.WeaponContainers)
            {
                if (!container.CanInteract) continue;
                float distance = (container.Target - position).sqrMagnitude;
                if (distance > reachSquared || ArenaCover.Blocks(eye, container.Target) || !IsLookingAtTarget(container.Target)) continue;
                if (!PreferTarget(container.Target, ref bestScore)) continue;
                nearest = (container.Prompt, container, null, null, null, null, null, null, null, false);
            }
            foreach (var rest in district.RestSpots)
            {
                float distance = (rest.Target - position).sqrMagnitude;
                if (distance > reachSquared
                    || !IsLookingAtTarget(rest.Target, precise: true) || ArenaCover.Blocks(eye, rest.Target)) continue;
                if (!PreferTarget(rest.Target, ref bestScore)) continue;
                nearest = (rest.Prompt, null, rest, null, null, null, null, null, null, false);
            }
            var room = district.BuildingAt(position);
            if (room != null && room.SwitchTransform != null)
            {
                float distance = (room.Target - position).sqrMagnitude;
                if (distance <= reachSquared && IsLookingAtButton(eye, room.Target) && PreferTarget(room.Target, ref bestScore))
                {
                    nearest = (room.Prompt, null, null, room, null, null, null, null, null, false);
                }
            }
            foreach (var access in district.VerticalAccesses)
            {
                if (access.Kind == ArenaDistrict.VerticalAccessKind.Stairs) continue;
                bool hasButton = access.Kind == ArenaDistrict.VerticalAccessKind.Elevator;
                Vector3 entry = access.ControlTarget(position);
                if (Mathf.Abs(entry.y - position.y) > 1.8f) continue;
                float distance = (entry - position).sqrMagnitude;
                if (distance > reachSquared || !(hasButton ? IsLookingAtButton(eye, entry) : IsLookingAtTarget(entry))) continue;
                if (!PreferTarget(entry, ref bestScore)) continue;
                nearest = (access.PromptFor(position), null, null, null, access, null, null, null, null, false);
            }
            foreach (var window in district.BuildingWindows)
            {
                if (Mathf.Abs(window.Target.y - position.y) > 1.5f) continue;
                Vector3 target = window.ApproachTarget(position);
                float distance = (target - position).sqrMagnitude;
                if (distance > reachSquared) continue;
                // Aim at the near surface so the pane does not occlude itself in first person.
                Vector3 surface = Vector3.MoveTowards(target, eye, .12f);
                if (!IsLookingAtTarget(surface) || ArenaCover.Blocks(eye, surface)) continue;
                if (!window.Cleared && !Player.WindowApproach(window, target, out _, out _)) continue;
                if (!PreferTarget(target, ref bestScore)) continue;
                bool drop = window.Cleared && ArenaCover.HasDrop(window.VaultDestination(position)
                    + target - window.Target - Vector3.up, Ground);
                nearest = (drop ? "매달리기" : window.Prompt, null, null, null, null, window, null, null, null, false);
            }
            foreach (var door in district.BuildingDoors)
            {
                if (door.IsBroken || Mathf.Abs(door.Target.y - position.y) > 1.5f) continue;
                Vector3 aim = door.Handle(position);
                if ((aim - position).sqrMagnitude > reachSquared || !IsLookingAtTarget(aim, container: door.Grip)
                    || !ArenaCover.Reaches(eye, aim, door.Grip)) continue;
                if (!PreferTarget(aim, ref bestScore)) continue;
                nearest = (EntryPrompt(door, position), null, null, null, null, null, door, null, null, false);
            }
            foreach (var generator in district.PowerGenerators)
            {
                Vector3 target = generator.ButtonTarget;
                if (generator.IsRunning || Mathf.Abs(target.y - position.y) > 1.5f) continue;
                float distance = (target - position).sqrMagnitude;
                if (distance > reachSquared || !IsLookingAtButton(eye, target)) continue;
                if (!PreferTarget(target, ref bestScore)) continue;
                nearest = (generator.Prompt, null, null, null, null, null, null, generator, null, false);
            }
            foreach (var prop in district.MovableProps)
            {
                if (prop.IsBroken || Mathf.Abs(prop.Target.y - position.y) > 1.5f) continue;
                if (prop.Entry != null && !prop.Entry.Inside(position)) continue;
                float distance = (prop.Target - position).sqrMagnitude;
                if (distance > reachSquared || !IsLookingAtTarget(prop.Target)) continue;
                if (!PreferTarget(prop.Target, ref bestScore)) continue;
                nearest = (prop.Prompt, null, null, null, null, null, null, null, prop, false);
            }
            Vector3 tvButton = district.TvButtonTarget;
            if (district.HasTelevision && (tvButton - position).sqrMagnitude <= reachSquared && IsLookingAtButton(eye, tvButton)
                && PreferTarget(tvButton, ref bestScore))
                return (district.TvPrompt, null, null, null, null, null, null, null, null, true);
            // A seat outside stepping distance must not redirect F to the drawer behind it.
            if (nearest.rest.HasValue && !Player.CanUseFurniture(nearest.rest.Value)) return default;
            if (nearest.prompt == null && serviceStage != ServiceStage.Done && Player.IsGrounded && !Player.IsRolling
                && (district.ServiceButton - position).sqrMagnitude <= reachSquared
                && IsLookingAtTarget(district.ServiceButton) && !ArenaCover.Blocks(eye, district.ServiceButton))
            {
                facingService = true;
                nearest.prompt = serviceStage switch
                {
                    ServiceStage.Call => "구조 요청 확인",
                    ServiceStage.Repair => "비상구 수리 · 공구 1",
                    _ => $"{SurvivorInventory.Name(TradeFood)} → 특수 구급함"
                };
            }
            if (nearest.prompt == null && CanTalkToWorker())
            {
                facingWorker = true;
                nearest.prompt = joined ? "건전지 → 특수 구급함" : "구조하고 동행";
            }
            if (nearest.prompt == null && (nearbyCar = FindCar()) != null)
                nearest.prompt = CarPrompt(nearbyCar);
            if (nearest.prompt == null && Player.CanHang(Player.TravelFacing))
                nearest.prompt = "매달리기";
            return nearest;
        }

        internal bool TryEnterStealth()
        {
            if (district == null) return false;
            Vector3 position = Player.transform.position;
            float bestShrub = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            ArenaDistrict.ShrubSpot? nearest = null;
            foreach (var shrub in district.ShrubSpots)
            {
                Vector3 target = shrub.TargetFor(position);
                float distance = (target - position).sqrMagnitude;
                if (distance > bestShrub) continue;
                bestShrub = distance;
                nearest = shrub;
            }

            if (nearest.HasValue && Player.TryHideInShrub(nearest.Value)) return true;
            if (ArenaCover.FindNearbyWall(position, -Player.TravelFacing, 1.05f,
                out Vector3 wallPoint, out Vector3 wallNormal))
                return Player.TryEnterWallCover(wallPoint, wallNormal);
            return false;
        }

        private (string prompt, ArenaDistrict.PickableItem item) FindPickup()
        {
            if (Driving || Player.IsResting || Player.IsUsingObstacle || district == null) return default;
            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestScore = float.PositiveInfinity;
            ArenaDistrict.PickableItem focused = null;
            foreach (var pickable in district.Pickables)
            {
                if (!pickable.IsAvailable) continue;
                Vector3 target = pickable.Target;
                float distance = (target - position).sqrMagnitude;
                if (distance > reachSquared || !ArenaCover.Reaches(eye, target, pickable.Container)) continue;
                if (IsLookingAtTarget(target, container: pickable.Container) && PreferTarget(target, ref bestScore))
                {
                    focused = pickable;
                }
            }
            return focused != null ? (Application.isMobilePlatform ? focused.Prompt : focused.DisplayName, focused) : default;
        }

        // Use the same axis as the aiming check. Distance only breaks near ties.
        private bool PreferTarget(Vector3 point, ref float bestScore)
        {
            Vector3 offset = point - Player.transform.position;
            float distanceSquared = offset.sqrMagnitude;
            float alignment;
            if (followCamera?.Mode == FollowCamera.CameraMode.FirstPerson)
            {
                Transform view = ArenaCamera.transform;
                alignment = Vector3.Dot(view.forward, (point - view.position).normalized);
            }
            else
            {
                offset.y = 0f;
                alignment = Vector3.Dot(Player.TravelFacing, offset.normalized);
            }
            float score = 1f - alignment + .001f * distanceSquared;
            if (score >= bestScore) return false;
            bestScore = score;
            return true;
        }

        // Orbiting the camera does not turn the traveler. Ignore height, including for floor loot.
        private bool BehindPlayer(Vector3 point)
        {
            Vector3 offset = point - Player.transform.position;
            offset.y = 0f;
            return Vector3.Dot(offset, Player.TravelFacing) < 0f;
        }

        private bool IsLookingAtButton(Vector3 eye, Vector3 target)
        {
            if (BehindPlayer(target) || ArenaCover.Blocks(eye, target)) return false;
            if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson && ArenaCamera != null)
            {
                Transform view = ArenaCamera.transform;
                Vector3 offset = target - view.position;
                return Vector3.Dot(offset, view.forward) > 0f
                    && Vector3.Cross(offset, view.forward).sqrMagnitude <= .14f * .14f
                    && !ArenaCover.Blocks(view.position, target);
            }
            Vector3 horizontal = Vector3.ProjectOnPlane(target - eye, Vector3.up);
            return Vector3.Dot(horizontal, Player.TravelFacing) > 0f
                && Vector3.Cross(horizontal, Player.TravelFacing).sqrMagnitude <= .20f * .20f;
        }

        private bool IsLookingAtTarget(Vector3 point, bool precise = false, Transform container = null)
        {
            if (BehindPlayer(point)) return false;
            if (followCamera?.Mode == FollowCamera.CameraMode.FirstPerson)
            {
                Transform view = ArenaCamera.transform;
                return Vector3.Dot(view.forward, (point - view.position).normalized) >= (precise ? .985f : .966f)
                    && ArenaCover.Reaches(view.position, point, container);
            }
            Vector3 flat = point - Player.transform.position;
            flat.y = 0f;
            // About 25 degrees for ordinary targets, 15 for actions that move the player.
            return Vector3.Dot(Player.TravelFacing, flat.normalized) >= (precise ? .966f : .9063f);
        }

        internal MeshFilter NearbyRevealedItem()
        {
            if (district == null || State != SessionState.Playing) return null;
            Vector3 position = Player.transform.position;
            MeshFilter item = FindPickup().item?.Visual;
            if (item == null)
            {
                var room = district.BuildingAt(position);
                if (room != null && room.Visual != null && (room.Target - position).sqrMagnitude <= 4.2f * 4.2f
                    && !ArenaCover.Blocks(position + Vector3.up * .35f, room.Target))
                    item = room.Visual;
            }
            return item;
        }

        private void DrawNearbyIndicators(
            (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
                ArenaDistrict.BuildingLight light, ArenaDistrict.VerticalAccess vertical, ArenaDistrict.BuildingWindow window,
                ArenaDistrict.BuildingDoor door, ArenaDistrict.PowerGenerator generator, ArenaDistrict.MovableProp prop, bool television) interaction,
            (string prompt, ArenaDistrict.PickableItem item) pickup)
        {
            if (IntroPlaying || district == null || Player == null || Player.IsResting || Player.IsTraversing || Player.IsHiding) return;
            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            const float itemMarkerRangeSq = 1.80f * 1.80f;
            const float interactMarkerRangeSq = 1.55f * 1.55f;

            foreach (var pickable in district.Pickables)
            {
                if (!pickable.IsAvailable) continue;
                Vector3 target = pickable.Target;
                if (Mathf.Abs(target.y - position.y) > 1.8f) continue;
                if ((target - position).sqrMagnitude > itemMarkerRangeSq || !ArenaCover.Reaches(eye, target, pickable.Container)) continue;
                DrawWorldIndicator(target + Vector3.up * .20f, pickup.item == pickable);
            }
            foreach (var container in district.WeaponContainers)
            {
                if (!container.CanInteract) continue;
                Vector3 target = container.Target;
                if (Mathf.Abs(target.y - position.y) > 1.8f) continue;
                if ((target - position).sqrMagnitude > interactMarkerRangeSq || ArenaCover.Blocks(eye, target)) continue;
                DrawWorldIndicator(target + Vector3.up * .24f, interaction.container == container);
            }
            foreach (var rest in district.RestSpots)
            {
                Vector3 target = rest.Target;
                if ((target - position).sqrMagnitude > interactMarkerRangeSq || !Player.CanUseFurniture(rest)
                    || ArenaCover.Blocks(eye, target)) continue;
                bool focused = interaction.rest.HasValue && interaction.rest.Value.Furniture == rest.Furniture;
                DrawWorldIndicator(target + Vector3.up * .32f, focused);
            }
            foreach (var door in district.BuildingDoors)
            {
                if (door.IsBroken || Mathf.Abs(door.Target.y - position.y) > 1.5f) continue;
                Vector3 handle = door.Handle(position);
                if ((handle - position).sqrMagnitude > interactMarkerRangeSq) continue;
                DrawWorldIndicator(handle, interaction.door == door);
            }
            foreach (var window in district.BuildingWindows)
            {
                if (Mathf.Abs(window.Target.y - position.y) > 1.5f) continue;
                Vector3 target = window.ApproachTarget(position);
                if ((target - position).sqrMagnitude > interactMarkerRangeSq) continue;
                if (!window.Cleared && !Player.WindowApproach(window, target, out _, out _)) continue;
                DrawWorldIndicator(target, interaction.window == window);
            }
            foreach (var access in district.VerticalAccesses)
            {
                if (access.Kind == ArenaDistrict.VerticalAccessKind.Stairs) continue;
                bool hasButton = access.Kind == ArenaDistrict.VerticalAccessKind.Elevator;
                Vector3 entry = access.ControlTarget(position);
                if (Mathf.Abs(entry.y - position.y) > 1.8f) continue;
                if ((entry - position).sqrMagnitude > interactMarkerRangeSq || (hasButton && ArenaCover.Blocks(eye, entry))) continue;
                DrawWorldIndicator(hasButton ? entry : entry + Vector3.up * .18f, interaction.vertical == access);
            }
            var room = district.BuildingAt(position);
            if (room != null && room.SwitchTransform != null
                && (room.Target - position).sqrMagnitude <= interactMarkerRangeSq
                && !ArenaCover.Blocks(eye, room.Target))
            {
                DrawWorldIndicator(room.Target, interaction.light == room);
            }
            Vector3 tvButton = district.TvButtonTarget;
            if (district.HasTelevision && (tvButton - position).sqrMagnitude <= interactMarkerRangeSq && !ArenaCover.Blocks(eye, tvButton))
                DrawWorldIndicator(tvButton, interaction.television);
            foreach (var generator in district.PowerGenerators)
            {
                Vector3 target = generator.ButtonTarget;
                if (generator.IsRunning || Mathf.Abs(target.y - position.y) > 1.5f) continue;
                if ((target - position).sqrMagnitude > interactMarkerRangeSq || ArenaCover.Blocks(eye, target)) continue;
                DrawWorldIndicator(target, interaction.generator == generator);
            }
            foreach (var prop in district.MovableProps)
            {
                if (prop.IsBroken || Mathf.Abs(prop.Target.y - position.y) > 1.5f) continue;
                if ((prop.Target - position).sqrMagnitude > interactMarkerRangeSq) continue;
                DrawWorldIndicator(prop.Target + Vector3.up * .22f, interaction.prop == prop);
            }
        }

        private void DrawWorldIndicator(Vector3 worldPoint, bool focused)
        {
            if (ArenaCamera == null || BehindPlayer(worldPoint)) return;
            Vector3 projected = ArenaCamera.WorldToScreenPoint(worldPoint);
            if (projected.z <= 0f) return;
            Vector2 screen = PrototypeGUI.FromScreen(projected);
            float size = focused ? 10f : 7f;
            const float border = 1f;
            var rect = new Rect(screen.x - size * .5f, screen.y - size * .5f, size, size);
            if (OverlapsGuidance(rect)) return;
            if (rect.Overlaps(PrototypeGUI.MiniMap)) return;
            Color frame = focused ? PrototypeGUI.Accent : new Color(.95f, .96f, .98f);
            frame.a = focused ? .65f : .44f;
            if (focused)
                PrototypeGUI.Fill(rect, new Color(.08f, .10f, .14f, .38f));

            PrototypeGUI.Fill(new Rect(rect.x, rect.y, rect.width, border), frame);
            PrototypeGUI.Fill(new Rect(rect.x, rect.yMax - border, rect.width, border), frame);
            PrototypeGUI.Fill(new Rect(rect.x, rect.y + border, border, rect.height - 2f * border), frame);
            PrototypeGUI.Fill(new Rect(rect.xMax - border, rect.y + border, border, rect.height - 2f * border), frame);
            PrototypeGUI.Fill(new Rect(screen.x - .5f, screen.y - .5f, 1f, 1f), frame);
        }

        private enum ServiceStage { Call, Repair, Trade, Done }
        private ServiceStage serviceStage;
        private bool facingService;
        private InventoryItem TradeFood => CurrentTheme == ArenaDistrict.Theme.BotanicalGarden
            ? InventoryItem.Snack : InventoryItem.Water;

        private void AnswerServiceCall()
        {
            Player.TriggerReach(district.ServiceButton);
            switch (serviceStage)
            {
                case ServiceStage.Call:
                    serviceStage = ServiceStage.Repair;
                    ShowInteractionTooltip("정비사 “비상구가 걸렸어요! 공구를 주세요.”");
                    break;
                case ServiceStage.Repair:
                    if (!inventory.ExchangeSupply(InventoryItem.RepairKit, InventoryItem.Decoy))
                    {
                        ShowInteractionTooltip("수리 공구가 필요합니다. 보급실 상자를 확인하세요.");
                        return;
                    }
                    serviceStage = ServiceStage.Trade;
                    Audio.PlayDoorThud(district.ServiceButton);
                    EmitNoise(district.ServiceButton, 24f);
                    ShowInteractionTooltip("정비사 “뒤쪽 문이 열렸어요! 유인기를 받으세요.”");
                    break;
                case ServiceStage.Trade:
                    if (!inventory.ExchangeSupply(TradeFood, InventoryItem.TraumaKit))
                    {
                        ShowInteractionTooltip($"정비사 “{SurvivorInventory.Name(TradeFood)} 하나와 바꿔 드릴게요.”");
                        return;
                    }
                    serviceStage = ServiceStage.Done;
                    ShowInteractionTooltip("특수 구급함 획득 · 정비사가 대피했습니다.");
                    break;
            }
        }

        private void Interact()
        {
            if (!IsRunning || lastInteractionFrame == Time.frameCount) return;
            if (Player.IsHanging) Player.PullUp();
            if (Player.IsTraversing) return;
            lastInteractionFrame = Time.frameCount;
            if (Player.IsResting)
            {
                Player.TryStandUp();
                return;
            }
            var interaction = FindInteraction();
            if (facingService)
            {
                AnswerServiceCall();
                return;
            }
            if (facingWorker)
            {
                TalkToWorker();
                return;
            }
            if (nearbyCar != null)
            {
                if (WantsTrunk(nearbyCar)) OpenTrunk(nearbyCar);
                else Board(nearbyCar);
                return;
            }
            if (interaction.container != null)
            {
                interaction.container.SetOpen(!interaction.container.IsOpen);
                if (VisualTrial.Motion) Player.FollowHandle(interaction.container.Target,interaction.container.Grip);
                else Player.TriggerReach(interaction.container.Target);
            }
            else if (interaction.rest.HasValue)
            {
                Player.TryUseFurniture(interaction.rest.Value);
            }
            else if (interaction.light != null)
            {
                var light = interaction.light;
                if (PressPoweredControl(light.Target, light.HasPower)) light.Toggle();
            }
            else if (interaction.television)
            {
                if (PressPoweredControl(district.TvButtonTarget, district.HasTvPower)) district.SetTvOn(!district.TvIsOn);
            }
            else if (interaction.vertical != null)
            {
                if (interaction.vertical.Kind == ArenaDistrict.VerticalAccessKind.Ladder)
                {
                    if (!Player.TryStartLadder(interaction.vertical))
                        ShowInteractionTooltip("사다리 이동 경로가 막혀 있습니다.");
                    return;
                }
                bool isElevator = interaction.vertical.Kind == ArenaDistrict.VerticalAccessKind.Elevator;
                Vector3 start = Player.transform.position;
                if (isElevator)
                {
                    Vector3 button = interaction.vertical.ControlTarget(start);
                    Player.TriggerReach(button);
                    Audio.PlaySwitchClick(button);
                    if (!PowerOn)
                    {
                        ShowInteractionTooltip("전력이 없습니다. 발전기를 먼저 가동하세요.");
                        return;
                    }
                }
                Vector3 destination = interaction.vertical.ExitPoint(start);
                Player.StartTraversal(start, destination, interaction.vertical.Duration, isElevator: isElevator,
                    route: interaction.vertical.StoreyRoute(start));
            }
            else if (interaction.window != null)
            {
                var window = interaction.window;
                if (window.Cleared)
                {
                    if (!Player.TryVaultWindow(window)) ShowVaultBlocked();
                }
                else if (window.IsBroken && !Weapons.CanStrike)
                    ShowInteractionTooltip("무기로 창틀의 유리 파편을 치우세요.");
                else if (!Player.TryStrikeWindow(window)) ShowInteractionTooltip("창 가까이에서 유리를 향해 시도하세요.");
            }
            else if (interaction.door != null)
            {
                if (!TryOpenEntry(interaction.door)) return;
                interaction.door.Toggle();
                district.CloseStartingRoomAfterExit(Player.transform.position);
                if (VisualTrial.Motion) Player.FollowHandle(interaction.door.Handle(Player.transform.position),interaction.door.Grip);
                else Player.TriggerReach(interaction.door.Handle(Player.transform.position));
            }
            else if (interaction.generator != null && interaction.generator.TryStart())
            {
                Player.TriggerReach(interaction.generator.ButtonTarget);
                Audio.PlayGeneratorStart(interaction.generator.Target);
                district.SetBeaconVisible(true);
                ShowDialogue("나레이션", "발전기가 가동되며 주변 전등과 엘리베이터에 전력이 들어왔습니다. 높은 곳에서 목적지 신호를 확인하세요.", 3.8f);
            }
            else if (interaction.prop != null)
            {
                var prop = interaction.prop;
                if (prop.Entry == null) PushProp(prop);
                else
                {
                    bool clearing = prop.CoversDoor;
                    if (!prop.SlideAcrossEntry())
                    {
                        ShowInteractionTooltip("문을 닫고 캐비닛 앞을 비우세요.");
                        return;
                    }
                    Player.TriggerReach(prop.Target);
                    EmitNoise(prop.Target, prop.NoiseRange);
                    Audio.PlayPropScrape(prop.Target, prop.Weight);
                    ShowInteractionTooltip(clearing ? "캐비닛을 치웁니다." : "출입구를 막습니다.");
                }
            }
            else if (interaction.prompt != null) Player.TryHang(Player.TravelFacing);
        }

        private bool NeedsForce(ArenaDistrict.BuildingDoor door, Vector3 position) =>
            door.IsDamaged || door.IsJammed || door.Barricade?.CoversDoor == true ||
            door.LockMessage(position, inventory.HasProgress(InventoryItem.RoomKey)) != null ||
            (door.Locked && !door.Inside(position) && !inventory.HasProgress(door.RequiredKey.Value));

        private string EntryPrompt(ArenaDistrict.BuildingDoor door, Vector3 position)
        {
            bool armed = Weapons.CanStrike;
            if (door.IsMoving) return "문 이동 중";
            if (door.HasOpening && !(armed && SurvivorInput.Sprint)) return "구멍으로 통과";
            if (door.IsDamaged)
                return !armed ? "파손 · 무기 필요" : door.Health <= ArenaDistrict.BuildingDoor.StrikeDamage
                    ? "남은 문 부수기" : "문 더 부수기";
            if (door.IsClosed && armed && (SurvivorInput.Sprint || NeedsForce(door, position))) return "문 부수기 · 소음";
            if (door.LockMessage(position, inventory.HasProgress(InventoryItem.RoomKey)) != null) return "잠긴 객실";
            if (door.Barricade?.CoversDoor == true) return "캐비닛 봉쇄";
            if (!door.Locked) return door.IsClosed && armed ? $"열기 · {SurvivorInput.Hint("Shift")}+{SurvivorInput.Hint("F")} 파괴" : door.Prompt;
            if (door.Inside(position)) return "안에서 열기";
            if (inventory.HasProgress(door.RequiredKey.Value)) return "열쇠로 열기";
            return door.RequiredKey == InventoryItem.ShopKey ? "23번 상점 잠김" : "5번 주택 잠김";
        }

        private bool TryOpenEntry(ArenaDistrict.BuildingDoor door)
        {
            if (door.IsMoving) return false;
            Vector3 from = Player.transform.position;
            if (door.HasOpening && (!Weapons.CanStrike || !SurvivorInput.Sprint))
            {
                if (door.Barricade?.CoversDoor == true || !Player.TryPassDoor(door))
                    ShowInteractionTooltip("구멍 정면과 반대편 공간을 확인하세요.");
                return false;
            }
            if (door.IsClosed && Weapons.CanStrike && (SurvivorInput.Sprint || NeedsForce(door, from)))
            {
                if (!Player.TryStrikeDoor(door)) ShowInteractionTooltip("문 앞에서 무기를 휘두를 공간이 필요합니다.");
                return false;
            }
            string message = door.LockMessage(from, inventory.HasProgress(InventoryItem.RoomKey));
            if (door.IsDamaged) message = "파손으로 열 수 없습니다. 무기로 부수세요.";
            else if (door.IsJammed) message = "문 밖에 잔해가 있습니다.";
            else if (door.Barricade?.CoversDoor == true) message = "안쪽 캐비닛이 문을 막고 있습니다.";
            else if (door.Locked)
            {
                if (door.Inside(from) || inventory.HasProgress(door.RequiredKey.Value)) door.Unlock();
                else message = door.RequiredKey == InventoryItem.ShopKey
                    ? "남동쪽 공원 벤치의 열쇠 또는 무기 필요" : "남동쪽 외곽 공원 벤치의 열쇠 또는 무기 필요";
            }
            if (message == null) return true;
            Player.TryLockedHandle(door, message);
            return false;
        }

        internal void StrikeDoorAtContact(ArenaDistrict.BuildingDoor door)
        {
            if (!IsRunning || !Weapons.CanStrike || !door.IsClosed || door.IsMoving ||
                !ArenaCover.Reaches(Player.transform.position, door.Passage, door.ClosedPanel.transform)) return;
            Weapons.Supply.SpendCondition();
            bool destroyed = door.Damage(ArenaDistrict.BuildingDoor.StrikeDamage, playerStrike: true);
            Audio.PlayDoorThud(door.Target);
            EmitNoise(door.Target, 35f);
            Physics.SyncTransforms();
            ShowInteractionTooltip(destroyed ? door.IsJammed ? "문 밖은 잔해로 막혀 있습니다." : "문을 전부 부쉈습니다."
                : door.HasOpening ? $"{SurvivorInput.Hint("F")}로 구멍 통과 · {SurvivorInput.Hint("Shift")}+{SurvivorInput.Hint("F")}로 마저 부수기"
                : door.Health <= ArenaDistrict.BuildingDoor.StrikeDamage ? "한 번 더 치면 통과할 수 있습니다."
                : "문이 파손됐습니다. 두 번 더 치세요. 소음 35m");
        }

        private bool PressPoweredControl(Vector3 button, bool hasPower)
        {
            Player.TriggerReach(button);
            Audio.PlaySwitchClick(button);
            if (!hasPower) ShowInteractionTooltip("전력이 없습니다. 발전기를 먼저 가동하세요.");
            return hasPower;
        }

        private void TryHoldPushProp()
        {
            var interaction = FindInteraction();
            if (interaction.prop != null && interaction.prop.Entry == null) PushProp(interaction.prop);
        }

        private void PushProp(ArenaDistrict.MovableProp prop)
        {
            Vector3 pushDir = Vector3.ProjectOnPlane(prop.Target - Player.transform.position, Vector3.up);
            if (pushDir.sqrMagnitude < .01f) pushDir = Player.TravelFacing;
            if (!prop.TryPush(pushDir, GroundBounds, out _, district)) return;
            nextHoldPush = Time.time + prop.PushDuration;
            Player.TriggerReach(prop.Target);
            EmitNoise(prop.Target, prop.NoiseRange);
            Audio.PlayPropScrape(prop.Target, prop.Weight);
            ShowDialogue("나레이션", $"{prop.DisplayName}을(를) 밀었습니다. 무게 때문에 반경 {Mathf.RoundToInt(prop.NoiseRange)}m에 소음이 퍼졌습니다.", 2.2f);
        }

        public void ShowDialogue(string speaker, string line, float duration = 2.8f)
        {
            dialogueSpeaker = speaker;
            timedDialogue.Begin(line);
            dialogueUntil = Time.time + Mathf.Max(duration, timedDialogue.Duration + 1.15f);
        }

        internal void StrikeWindowAtContact(ArenaDistrict.BuildingWindow window)
        {
            if (!IsRunning || Weapons == null || !Weapons.CanStrike || window.Cleared) return;
            Weapons.Supply.SpendCondition();
            Vector3 impact = window.ApproachTarget(Player.transform.position);
            if (window.IsBroken)
            {
                window.ClearFragments();
                Audio.PlayImpact(impact, melee: true);
                EmitNoise(impact, 8f);
                ShowInteractionTooltip($"파편 제거 완료 · {SurvivorInput.Hint("F")}로 창틀 넘기");
                return;
            }
            window.TryBreak();
            if(VisualTrial.Atmosphere)
            {
                Effects.Rattle(window.Fragments);
                Effects.Burst(impact,(Player.transform.position-impact).normalized,false);
            }
            EmitNoise(impact, 28f);
            Audio.PlayGlassBreak(impact);
            ShowInteractionTooltip($"유리창이 깨졌습니다. {SurvivorInput.Hint("F")}로 파편 제거");
        }

        internal void ShowVaultBlocked() => ShowInteractionTooltip("넘어갈 공간이 막혀 있습니다.");

        internal bool IsVaultLandingOccupied(Vector3 landing)
        {
            foreach (var enemy in activeEnemies)
                if (ArenaCover.BodiesOverlap(landing, enemy.transform.position, ArenaCover.BodyRadius + enemy.BodyRadius))
                    return true;
            return false;
        }

        internal void ShowInteractionTooltip(string message)
        {
            interactionTooltip = message;
            interactionTooltipUntil = Time.time + 2.6f;
        }

        internal bool CollectInventoryItem(InventoryItem item)
        {
            if (inventory.TryCollect(item))
            {
                if ((serviceStage == ServiceStage.Repair && item == InventoryItem.RepairKit)
                    || (serviceStage == ServiceStage.Trade && item == TradeFood))
                    interactionTooltipUntil = 0f;
                if (item is InventoryItem.Bag or InventoryItem.Outfit or InventoryItem.Cap or InventoryItem.Shoes)
                    Player.SetOutfit(inventory.HasBag, inventory.Worn);
                return true;
            }
            ShowInteractionTooltip("아이템 칸이 가득 찼습니다.");
            return false;
        }

        private void UseDecoy()
        {
            int index = inventory.IndexOf(InventoryItem.Decoy);
            if (!IsRunning || IntroPlaying || index < 0) return;
            DeployDecoy(index);
        }

        private Vector3 decoyPoint;
        private int pulsesLeft;
        private float nextPulse;

        private void DeployDecoy(int index)
        {
            if (pulsesLeft > 0)
            {
                ShowInteractionTooltip("이미 유인기가 작동 중입니다.");
                return;
            }
            inventory.ConsumeAt(index);
            Vector3 origin = Player.transform.position, direction = Player.TravelFacing;
            float hit = ArenaCover.StopDistance(origin, direction, 4.5f);
            decoyPoint = origin + direction * Mathf.Clamp(hit - .15f, 0f, 4.5f);
            pulsesLeft = 3;
            PulseDecoy();
            ShowInteractionTooltip($"유인기 작동 · 소음 3회 · 남음 {DecoyCount}개");
        }

        private void PulseDecoy()
        {
            pulsesLeft--;
            nextPulse = Time.time + 1.25f;
            Audio.PlayImpact(decoyPoint, melee: true);
            for (int i = 0; i < activeEnemies.Count; i++) activeEnemies[i].Hear(decoyPoint, 40f, decoy: true);
        }

        internal ArenaDistrict.BuildingDoor FindBlockingDoor(Vector3 position, Vector3 forward) =>
            district == null ? null : district.FindBlockingDoor(position, forward);

        internal void DamageDoor(ArenaDistrict.BuildingDoor door, int damage)
        {
            Audio.PlayDoorThud(door.Target);
            bool broken = door.Damage(damage);
            if (VisualTrial.Atmosphere)
            {
                var normal=door.Normal*Mathf.Sign(Vector3.Dot(Player.transform.position-door.Target,door.Normal));
                Effects?.Burst(door.Target+normal*.09f,normal,false);
                if(!broken) Effects?.Rattle(door.ClosedPanel);
            }
            if (broken)
                ShowDialogue("주인공", "문이 부서졌어! 빨리 다른 길로 빠져나가야 해!", 2.6f);
        }

        internal ArenaDistrict.PowerGenerator FindAlertingGenerator(Vector3 position)
        {
            if (district == null) return null;
            for (int i = 0; i < district.PowerGenerators.Count; i++)
            {
                var gen = district.PowerGenerators[i];
                if (!gen.AlertActive || Mathf.Abs(gen.Target.y - position.y) > 2.2f) continue;
                Vector3 offset = Vector3.ProjectOnPlane(gen.Target - position, Vector3.up);
                if (offset.sqrMagnitude <= 2.1f * 2.1f) return gen;
            }
            return null;
        }

        internal void DamageGenerator(ArenaDistrict.PowerGenerator generator, int damage)
        {
            Audio.PlayImpact(generator.Target, melee: true);
            if (!generator.Damage(damage)) return;
            if (!PowerOn)
            {
                district.SetBeaconVisible(false);
                if (Player.IsRidingElevator)
                {
                    Player.TriggerElevatorFall();
                    ShowDialogue("주인공", "으악! 전력이 끊겼어— 엘리베이터가 떨어진다!", 3.2f);
                }
                else
                {
                    ShowDialogue("나레이션", "발전기가 파괴되어 구역 전력이 차단되었습니다.", 3.0f);
                }
            }
        }

        internal ArenaDistrict.MovableProp FindBlockingProp(Vector3 position, Vector3 forward) =>
            district == null ? null : district.FindBlockingProp(position, forward);

        internal void DamageProp(ArenaDistrict.MovableProp prop, int damage, bool armed, bool grouped = false)
        {
            Audio.PlayDoorThud(prop.Target);
            if (grouped && prop.Health == prop.MaxHealth && (Player.transform.position - prop.Target).sqrMagnitude < 100f)
                ShowInteractionTooltip("좀비들이 캐비닛을 두드립니다.");
            if (prop.Damage(damage))
                ShowDialogue("주인공", grouped ? "좀비들이 캐비닛을 부쉈어!" :
                    armed ? $"무기를 든 좀비가 {prop.DisplayName}을(를) 부쉈어!" : $"강력한 좀비가 {prop.DisplayName}을(를) 부숴버렸어!", 2.8f);
        }

        internal ArenaDistrict.VerticalAccess StairAt(Vector3 root)
        {
            if (district == null) return null;
            var accesses = district.VerticalAccesses;
            for (int i = 0; i < accesses.Count; i++)
                if (accesses[i].SupportsFeet(root)) return accesses[i];
            return null;
        }

        internal bool TryFindStairClimb(Vector3 zombiePos, float targetY, out Vector3 landing)
        {
            landing = default;
            if (district == null) return false;
            bool wantUp = targetY > zombiePos.y + 2f;
            for (int i = 0; i < district.VerticalAccesses.Count; i++)
            {
                var access = district.VerticalAccesses[i];
                if (access.Kind != ArenaDistrict.VerticalAccessKind.Stairs) continue;
                Vector3 entry = wantUp ? access.BottomPoint : access.TopPoint;
                if (Mathf.Abs(entry.y - zombiePos.y) > 2f) continue;
                if (Vector3.ProjectOnPlane(entry - zombiePos, Vector3.up).sqrMagnitude > 2.4f * 2.4f) continue;
                landing = wantUp ? access.TopPoint : access.BottomPoint;
                return true;
            }
            return false;
        }

        internal bool TryRepairWeapon()
        {
            int slot = inventory.IndexOf(InventoryItem.RepairKit);
            if (slot < 0)
            {
                ShowInteractionTooltip("무기 수리에 수리 공구가 필요합니다.");
                return false;
            }
            inventory.ConsumeAt(slot);
            ShowInteractionTooltip("무기 수리 완료");
            return true;
        }

        private void PickUp()
        {
            if (!IsRunning || Player.IsResting || lastPickupFrame == Time.frameCount) return;
            lastPickupFrame = Time.frameCount;
            var pickup = FindPickup();
            if (pickup.item != null && pickup.item.TryCollect(this))
            {
                Player.TriggerReach(pickup.item.Target);
                pickupNotice = Weapons.IsUnarmed && ActionBindings.ThrowShortcutAvailable && pickup.item.DisplayName == SurvivorInventory.Name(InventoryItem.Stone)
                    ? "돌멩이 획득 · B 던지기" : $"획득 · {pickup.item.DisplayName}";
                pickupNoticeUntil = Time.time + 2.5f;
            }
        }

        private void ToggleFlashlight()
        {
            if (!Vision.CanToggleFlashlight || lastFlashlightFrame == Time.frameCount) return;
            lastFlashlightFrame = Time.frameCount;
            Vision.ToggleFlashlight();
        }

        private void CycleFlashlightMount()
        {
            if (!Vision.HasFlashlight || lastFlashlightMountFrame == Time.frameCount) return;
            lastFlashlightMountFrame = Time.frameCount;
            Vision.CycleFlashlightMount();
        }

        private void CycleFlashlightStrength()
        {
            if (!Vision.HasFlashlight || lastFlashlightStrengthFrame == Time.frameCount) return;
            lastFlashlightStrengthFrame = Time.frameCount;
            Vision.CycleFlashlightStrength();
        }

        private static string FlashlightMountLabel(PlayerVision.FlashlightMount mount) => mount switch
        {
            PlayerVision.FlashlightMount.Head => "머리",
            PlayerVision.FlashlightMount.Shoulder => "어깨",
            _ => "왼손"
        };

        private static string FlashlightStrengthLabel(PlayerVision.FlashlightStrength strength) => strength switch
        {
            PlayerVision.FlashlightStrength.Low => "약함",
            PlayerVision.FlashlightStrength.High => "강함",
            _ => "보통"
        };

        private void ListenToMovement()
        {
            Vector3 position = Player.transform.position;
            Vector3 movement = position - lastFootstepPosition;
            lastFootstepPosition = position;
            if (!Player.IsGrounded || Player.IsResting || Player.IsHiddenInShrub || movement.sqrMagnitude > 4f) return;
            footstepDistance += Vector3.ProjectOnPlane(movement, Vector3.up).magnitude;
            if (footstepDistance < 1.55f) return;
            footstepDistance = 0;
            float noiseRange = Player.IsProne ? 4f : Player.IsInWallCover ? 6f
                : Player.IsCrouching ? 8f
                : Player.IsSprinting || Player.RollCooldownRemaining > .64f ? 30f : 23f;
            EmitNoise(position, Campaign && (party & 1) != 0 ? noiseRange * .7f : noiseRange);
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
            ref Vector3 normal, bool companion = false)
        {
            float radius = mover != null ? mover.BodyRadius : ArenaCover.BodyRadius;
            if (Campaign)
                foreach (var ally in team)
                {
                    if (ally == null || !ally.body.gameObject.activeSelf) continue;
                    Vector3 center = ally.body.position;
                    if (companion && (center - position).sqrMagnitude < .001f) continue;
                    ArenaCover.LimitBodySweep(position, direction, center, radius + ArenaCover.BodyRadius,
                        ref distance, ref normal);
                }
            if (!companion && WorkerOnFoot)
                ArenaCover.LimitBodySweep(position, direction, worker.transform.position, radius + ArenaCover.BodyRadius,
                    ref distance, ref normal);
            if (mover != null || companion)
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
            if (WorkerOnFoot)
            {
                Vector3 other = worker.transform.position;
                float boundary = other.y + (rising ? -ArenaCover.BodyHeight : ArenaCover.BodyHeight);
                if (Vector3.ProjectOnPlane(origin - other, Vector3.up).sqrMagnitude < 4f * ArenaCover.BodyRadius * ArenaCover.BodyRadius)
                {
                    if (rising && origin.y <= boundary) height = Mathf.Min(height, boundary);
                    if (!rising && origin.y >= boundary) height = Mathf.Max(height, boundary);
                }
            }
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
            if (AllyAt(position, ArenaCover.BodyRadius)) return false;
            if (WorkerOnFoot && ArenaCover.BodiesOverlap(position, worker.transform.position, 2f * ArenaCover.BodyRadius))
                return false;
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
                    if (mapWasOpen != MapOpen || SettingsOpen || InventoryOpen) return;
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
            Rect vitals = PrototypeGUI.VitalsPanel;
            if (vitals.Contains(point))
            {
                bool health = point.x < vitals.center.x;
                vitalTipUntil = health == showHealthTip && Time.unscaledTime < vitalTipUntil
                    ? 0f : Time.unscaledTime + 2.4f;
                showHealthTip = health;
                return;
            }
            vitalTipUntil = 0f;
            if (PrototypeGUI.SettingsButton.Contains(point))
            {
                OpenSettings();
                return;
            }
            if (PrototypeGUI.InventoryButton.Contains(point))
            {
                OpenInventory();
                return;
            }
            if (IsPlayerGrabbed && GrabButtonRect(PrototypeGUI.Width, PrototypeGUI.Height).Contains(point))
            {
                RegisterStruggleTap();
                return;
            }
            if (PrototypeGUI.MiniMap.Contains(point)) OpenMap();
            else if (!Driving && Weapons != null && PrototypeGUI.SupplyButton.Contains(point))
            {
                if (Weapons.IsUnarmed) Weapons.SwitchWeapon();
                else Weapons.ServiceFrame = Time.frameCount;
            }
            else if (PrototypeGUI.RollButton.Contains(point)) Player.RequestRoll();
            else if (PrototypeGUI.JumpButton.Contains(point)) Player.RequestJump();
            else if (PrototypeGUI.CrouchButton.Contains(point)) Player.ToggleCrouch();
            else if (PrototypeGUI.FlashlightButton.Contains(point) && Vision.CanToggleFlashlight) ToggleFlashlight();
            else if (PrototypeGUI.FlashlightMountButton.Contains(point) && Vision.HasFlashlight) CycleFlashlightMount();
            else if (PrototypeGUI.FlashlightStrengthButton.Contains(point) && Vision.HasFlashlight) CycleFlashlightStrength();
            else if (DecoyCount > 0 && PrototypeGUI.DecoyArea(Vision.HasFlashlight).Contains(point)) UseDecoy();
            else if (PrototypeGUI.SwitchButton.Contains(point) && Weapons != null) Weapons.SwitchWeapon();
            else if (actionRect.Contains(point) && ShowsInteractionControl)
            {
                interactionPressFrame = Time.frameCount;
                Interact();
            }
            else if (lootRect.Contains(point) && ShowsPickupControl)
            {
                pickupPressFrame = Time.frameCount;
                PickUp();
            }
        }

        private void ReadSettingsInput()
        {
            Rect panel = SettingsPanel(PrototypeGUI.Width, PrototypeGUI.Height);
            var buttons = SettingsAudioButtons(panel);
            int trackedTouch = volumeTouch;
            volumeTouch = -1;
            bool handledTouch = false;
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed && !touch.press.wasReleasedThisFrame) continue;
                    int id = touch.touchId.ReadValue();
                    if (id == trackedTouch || id == volumeTouch)
                    {
                        SetVolumeFromPointer(buttons.slider, PrototypeGUI.FromScreen(touch.position.ReadValue()).x);
                        if (touch.press.isPressed) volumeTouch = id;
                        handledTouch = true;
                    }
                    else if (touch.press.wasPressedThisFrame && !handledTouch && trackedTouch < 0)
                    {
                        Vector2 point = PrototypeGUI.FromScreen(touch.startPosition.ReadValue());
                        if (PressSettings(panel, point)) volumeTouch = id;
                        handledTouch = true;
                    }
                }
            }
            var mouse = Mouse.current;
            if (handledTouch || mouse == null)
            {
                volumeMouseDrag = false;
                return;
            }
            Vector2 mousePoint = PrototypeGUI.FromScreen(mouse.position.ReadValue());
            if (mouse.leftButton.wasPressedThisFrame) volumeMouseDrag = PressSettings(panel, mousePoint);
            if (volumeMouseDrag) SetVolumeFromPointer(buttons.slider, mousePoint.x);
            volumeMouseDrag &= mouse.leftButton.isPressed;
        }

        private bool PressSettings(Rect panel, Vector2 point)
        {
            var buttons = SettingsAudioButtons(panel);
            if (CampaignButton(panel).Contains(point)) { campaignMenuOpen = true; return false; }
            if (buttons.slider.Contains(point))
            {
                SetVolumeFromPointer(buttons.slider, point.x);
                return true;
            }
            if (buttons.mute.Contains(point)) Audio.SetMuted(!Audio.Muted);
            else if (followCamera != null)
            {
                if (CameraMenuButton(panel).Contains(point)) cameraMenuOpen = !cameraMenuOpen;
                else if (cameraMenuOpen)
                {
                    for (int i = 0; i < CameraModes.Length; i++)
                    {
                        if (!CameraMenuOption(panel, i).Contains(point)) continue;
                        followCamera.SetMode(CameraModes[i]);
                        cameraMenuOpen = false;
                        break;
                    }
                }
            }
            return false;
        }

        private void SetVolumeFromPointer(Rect slider, float x) =>
            Audio.SetMasterVolume(Mathf.RoundToInt(Mathf.InverseLerp(slider.xMin + 8f, slider.xMax - 8f, x) * 100f));

        public void Advance(float deltaTime)
        {
            if (!IsRunning || IntroPlaying || IsLobbyScenePlaying || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            if (PlayerHealth.IsDead) { Finish(SessionState.Lost); return; }
            TickWeather(deltaTime);
            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !leftStartingHotel && district != null)
            {
                Vector3 position = Player.transform.position;
                int floor = district.HotelFloorAt(position);
                if (lobbyStage == LobbyStage.Pending)
                {
                    if (floor == 0 && (!Player.IsGrounded || position.y > StreetHeight(position) + 1.65f)) descendingOutside = true;
                    if (floor > 0 && Player.IsGrounded) descendingOutside = false;
                    bool street = floor == 0 && descendingOutside && district.AtHotelStreet(position);
                    if ((floor == 1 && district.PastLobbyThreshold(position)) || street)
                    {
                        if (Player.IsGrounded && !Player.IsTraversing && !Player.IsRolling && !Player.IsHiding && !Player.IsResting)
                            StartLobbyScene();
                        return;
                    }
                    // Remain pending across the balcony edge and on intermediate canopies.
                    if (floor == 0 && descendingOutside && (!Player.IsGrounded || position.y > StreetHeight(position) + 1.65f)) return;
                }
                if (floor > 0) return;
                leftStartingHotel = true;
                district.DisconnectHotelLightingFeed();
            }
            var previousWave = CurrentWave;
            bool requiresRescue = CurrentTheme == ArenaDistrict.Theme.BotanicalGarden;
            Elapsed += deltaTime;
            if (Campaign)
            {
                TickCampaign(deltaTime);
                if (!IsRunning) return;
            }
            else TickRoute(deltaTime);
            if (!Campaign && !requiresRescue) Elapsed = Mathf.Min(SurvivalDuration, Elapsed);
            if (PlayerHealth.IsDead) { Finish(SessionState.Lost); return; }
            if (!Campaign && Elapsed >= SurvivalDuration && (!requiresRescue || IsAtRescuePoint(Player.transform.position - RescuePoint)))
            {
                Finish(SessionState.Won);
                return;
            }
            if (district != null)
            {
                for (int i = 0; i < district.PowerGenerators.Count; i++)
                {
                    var gen = district.PowerGenerators[i];
                    gen.Tick(deltaTime);
                    if (gen.AlertActive && Elapsed >= nextGeneratorNoise)
                    {
                        EmitNoise(gen.Target, 45f);
                        nextGeneratorNoise = Elapsed + 2.0f;
                    }
                }
            }
            if (Vision.HasFlashlight)
            {
                if (Vision.Battery > 25f) lowBatteryWarned = false;
                else if (Vision.FlashlightOn && !lowBatteryWarned && Vision.Battery > 0f && Vision.Battery <= 20f)
                {
                    lowBatteryWarned = true;
                    ShowDialogue("주인공", "손전등 배터리가 얼마 남지 않았어… 건전지를 찾아야 해.", 2.8f);
                }
                else if (Vision.Battery <= 0f && !lowBatteryWarned)
                {
                    lowBatteryWarned = true;
                    ShowDialogue("주인공", "배터리가 다 닳아서 손전등이 꺼졌어!", 2.8f);
                }
            }
            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteTriggered && Elapsed >= FirstMapBiteEventAt)
            {
                if (Driving || Elapsed >= BiteEventSearchUntil)
                {
                    biteVignetteTriggered = biteVignetteCompleted = true;
                    if (!routeReceived) ReceiveRoute();
                    if (Debug.isDebugBuild) Debug.Log(Driving ? "ZS_ARRIVAL driving" : "ZS_ARRIVAL vignette skipped: no concealed route");
                }
                else if (Elapsed >= nextBiteRouteSearch && Player != null && !IsPlayerGrabbed && !Player.IsTraversing
                    && Player.transform.position.y < 3.5f)
                {
                    nextBiteRouteSearch = Elapsed + .8f;
                    if (TryStartBiteVignette()) return;
                }
            }
            // On the first map, do not spawn regular zombies until the survivor-bitten cinematic has finished.
            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteCompleted)
            {
                nextSpawn = Mathf.Max(nextSpawn, .25f);
                return;
            }
            nextSpawn -= deltaTime;
            if (previousWave != CurrentWave) nextSpawn = Mathf.Min(nextSpawn, SpawnDelay);
            if (nextSpawn <= 0)
            {
                if (ActiveCount < SpawnLimit)
                {
                    if (!TrySpawn()) DeferredSpawns++;
                }
                else if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden && Elapsed >= SurvivalDuration
                    && Elapsed >= nextShelterChange)
                {
                    nextShelterChange = Elapsed + 2f;
                    TryChangeShelter();
                }
                nextSpawn = SpawnDelay;
            }
        }

        // Use the pad’s local 8 by 9 footprint on either coast.
        private bool IsAtRescuePoint(Vector3 offset)
        {
            if (district != null) offset = district.ToLandingSpace(offset);
            return Mathf.Abs(offset.x) <= 4f && Mathf.Abs(offset.z) <= 4.5f && Mathf.Abs(offset.y) <= 2f;
        }

        private float OpeningPressure => Mathf.Clamp01((Elapsed - 45f) / 75f
            + (Campaign ? Mathf.Clamp01((stageNumber - 1) / 12f) * .45f : 0f));
        private float SpawnDelay => Mathf.Max(CurrentWave.spawnInterval, Mathf.Lerp(6f, .5f, OpeningPressure));
        private int SpawnLimit => Mathf.Min(CurrentWave.populationLimit, 3 + Mathf.FloorToInt(97 * OpeningPressure * OpeningPressure));

        public bool TrySpawn()
        {
            if (!IsRunning || Ground == null || district == null || ActiveCount >= CurrentWave.populationLimit) return false;
            var phase = CurrentWave;
            int sequence = spawnCount + 1;
            EnemySettings definition = phase.SelectEnemy(sequence, Settings, FastSettings, BruteSettings, AmbusherSettings);
            if (Campaign && sequence % 10 < Mathf.Min(4, stageNumber / 4))
                definition = campaign.veterans[sequence % campaign.veterans.Length];
            return TryPlaceInShelter(definition, null);
        }

        private void TryChangeShelter()
        {
            // A long run to the pier can leave the entire final wave behind the player.
            // Move one unseen, idle resident only when nearby shelters are underpopulated.
            Vector3 origin = Player.transform.position;
            GeometryUtility.CalculateFrustumPlanes(ArenaCamera, spawnPlanes);
            int nearby = 0;
            float farthest = 96f * 96f;
            EnemyController resident = null;
            foreach (var enemy in activeEnemies)
            {
                Vector3 position = enemy.transform.position;
                float distance = (position - origin).sqrMagnitude;
                if (distance < NearbyShelterRange * NearbyShelterRange && ++nearby >= 12) return;
                if (enemy == boss || distance <= farthest || !enemy.CanChangeShelter) continue;
                if (GeometryUtility.TestPlanesAABB(spawnPlanes, new Bounds(position, new Vector3(1.8f, 2.65f, 1.8f)))) continue;
                resident = enemy;
                farthest = distance;
            }
            if (resident != null) TryPlaceInShelter(resident.Definition, resident);
        }

        private bool TryPlaceInShelter(EnemySettings definition, EnemyController resident)
        {
            var shelters = district.Shelters;
            if (shelters.Count == 0) return false;
            if (resident == null) GeometryUtility.CalculateFrustumPlanes(ArenaCamera, spawnPlanes);
            int start = Random.Range(0, shelters.Count);
            Vector3 playerPosition = Player.transform.position;
            float minimumDistance = definition.minimumSpawnDistance * definition.minimumSpawnDistance;
            int attempts = resident == null ? shelters.Count * 2 : shelters.Count;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                var shelter = shelters[(start + attempt) % shelters.Count];
                Vector2 offset = Random.insideUnitCircle * (shelter.Indoors ? 1.7f : 1f);
                Vector3 point = shelter.Center + new Vector3(offset.x, 0, offset.y);
                Vector3 horizontal = Vector3.ProjectOnPlane(point - playerPosition, Vector3.up);
                if (attempt < shelters.Count && horizontal.sqrMagnitude > NearbyShelterRange * NearbyShelterRange) continue;
                if (!TryActorFloor(point, shelter.Indoors, out point)) continue;
                float distance = (point - playerPosition).sqrMagnitude;
                if (distance < minimumDistance || (attempt < shelters.Count && distance > NearbyShelterRange * NearbyShelterRange)) continue;
                if (Vision.CanSeeSpawn(point) || ArenaCover.Occupies(point)) continue;
                // The extra margin holds back spawns at the screen edge during small camera movements.
                var bounds = new Bounds(point, new Vector3(1.8f, 2.65f, 1.8f));
                if (GeometryUtility.TestPlanesAABB(spawnPlanes, bounds)
                    && !ArenaCover.OccludesActor(ArenaCamera.transform.position, point, definition.BodyRadius)) continue;
                if (HasNeighborAtSpawn(point, definition.BodyRadius))
                    continue;
                if (resident != null)
                {
                    resident.transform.position = point;
                    resident.HideIn(shelter);
                    gridDirty = true;
                    TraceEnemyArrival("changed shelter", resident);
                    return true;
                }
                EnemyController available = RentEnemy();
                available.Spawn(this, definition, point);
                available.HideIn(shelter);
                spawnCount++;
                TraceEnemyArrival("wave spawn", available);
                return true;
            }
            return false;
        }

        private EnemyController RentEnemy()
        {
            for (int i = 0; i < enemies.Count; i++)
                if (!enemies[i].gameObject.activeSelf) return enemies[i];
            var enemy = Instantiate(EnemyPrefab, transform);
            enemies.Add(enemy);
            return enemy;
        }

        private bool TryActorFloor(Vector3 point, bool indoor, out Vector3 root)
        {
            root = default;
            if (Ground == null || point.x < GroundBounds.min.x + 1 || point.x > GroundBounds.max.x - 1
                || point.z < GroundBounds.min.z + 1 || point.z > GroundBounds.max.z - 1) return false;
            var ray = new Ray(new Vector3(point.x, GroundBounds.max.y + 2f, point.z), Vector3.down);
            if (!Ground.Raycast(ray, out var hit, GroundBounds.size.y + 4f) || hit.normal.y < .72f) return false;
            root = hit.point;
            if (indoor) root.y = ArenaCover.IndoorFloorNear(hit.point);
            root.y += 1.025f;
            return true;
        }

        internal void TraceEnemyArrival(string activity, EnemyController enemy)
        {
            if (Debug.isDebugBuild)
                Debug.Log($"ZS_ARRIVAL {activity} id={enemy.GetEntityId()} kind={enemy.Definition.kind} at={enemy.transform.position:F2}");
        }

        private bool HasNeighborAtSpawn(Vector3 point, float radius)
        {
            if (AllyAt(point, radius)) return true;
            if (WorkerOnFoot && ArenaCover.BodiesOverlap(point, worker.transform.position, radius + ArenaCover.BodyRadius))
                return true;
            for (int i = 0; i < activeEnemies.Count; i++)
                if (ArenaCover.BodiesOverlap(point, activeEnemies[i].transform.position, radius + activeEnemies[i].BodyRadius))
                    return true;
            return false;
        }
        public void RegisterKill() { if (IsRunning) Kills++; }

    }
}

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
        public bool IsRunning => State == SessionState.Playing && !SettingsOpen && !MapOpen && !InventoryOpen;
        internal bool ShowsInteractionControl => IsRunning && FindInteraction().prompt != null;
        internal bool ShowsPickupControl => IsRunning && FindPickup().prompt != null;
        private int interactionPressFrame = -1;
        private int pickupPressFrame = -1;
        private int lastFlashlightFrame = -1;
        private int lastFlashlightMountFrame = -1;
        private int lastFlashlightStrengthFrame = -1;
        internal bool CoversInteractionControl(Vector2 point) =>
            InventoryOpen || PrototypeGUI.InventoryButton.Contains(point) || PrototypeGUI.VitalsPanel.Contains(point)
            || (PrototypeGUI.InteractionButton.Contains(point) && (interactionPressFrame == Time.frameCount || ShowsInteractionControl))
            || (PrototypeGUI.PickupButton.Contains(point) && (pickupPressFrame == Time.frameCount || ShowsPickupControl));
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
        internal void UpdateRoomLamps(float night) => district?.UpdateRoomLamps(night, OpeningBrightness);
        public bool CanAdvance => State == SessionState.Won && CurrentTheme != ArenaDistrict.Theme.BotanicalGarden;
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
        internal float GrabBitePhase => GrabbingEnemy != null ? Mathf.Repeat((Time.time - grabStartedAt) * 1.35f, 1f) : 0f;
        internal bool CanGrabPlayer => IsRunning && !IsCinematicPlaying && GrabbingEnemy == null
            && Time.time >= nextGrabAllowedAt && Player != null && !Player.IsRolling
            && !Player.IsResting && !Player.IsHiding && !Player.IsTraversing;
        private float grabStartedAt;
        private float nextBiteAt;
        private float nextGrabAllowedAt;
        private float lastStruggleTapAt = float.NegativeInfinity;
        private Vector3 grabFacing = Vector3.forward;
        private const float FirstMapBiteEventAt = 30f;
        private const float BiteEventSearchUntil = FirstMapBiteEventAt + 7f;
        private const float BiteRunTime = 2.2f;
        private const float BiteContactDistance = .86f;
        private const float BiteSpawnMinDistance = 14f;
        private bool leftStartingHotel;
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
            if (SettingsOpen || MapOpen || InventoryOpen || (State != SessionState.Ready && State != SessionState.Playing)) return;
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
            cameraMenuOpen = volumeMouseDrag = false;
            volumeTouch = -1;
            if (State == SessionState.Playing)
            {
                Time.timeScale = resumeTimeScale;
            }
            SetAudioPaused(false);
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
            MapOpen = false;
            SetAudioPaused(false);
        }

        private void OpenInventory()
        {
            if (!IsRunning || IsCinematicPlaying || IsPlayerGrabbed || Player.IsTraversing) return;
            showProgressItems = false;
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
            InventoryOpen = false;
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
            Audio = new BattleAudio(this);
            playerHit = new PlayerHitFeedback();
            PlayerHealth.Damaged += OnPlayerDamaged;
            ResetEncounter(false);
        }

        private void OnDestroy()
        {
            if (PlayerHealth != null)
            {
                PlayerHealth.Died -= OnPlayerDeath;
                PlayerHealth.Damaged -= OnPlayerDamaged;
            }
            playerHit?.Dispose();
            CleanupBiteVignette(destroyVictim: true);
            explorationMap?.Dispose();
            weaponSwitchDisplay.Dispose();
            HudPaint.Release();
        }

        private void OnEnable() => SetAudioPaused(false);

        private void OnApplicationPause(bool paused)
        {
            if (paused) Audio?.SavePreferences();
        }

        private void OnDisable()
        {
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
            playerHit.Play();
            Audio.PlayPlayerHit(PlayerHealth.LastHitRegion);
        }

        private void OnPlayerDeath() => Finish(SessionState.Lost);

        private void Finish(SessionState result)
        {
            if (!IsRunning) return;
            if (IsLobbyScenePlaying) FinishLobbyScene();
            State = result;
            Player.enabled = false;
            if (Weapons != null) Weapons.StopShotEffects();
            Audio.StopEncounter();
        }

        public void Restart() => ResetEncounter(true, false);
        public void StartNewEscape() => ResetEncounter(true, CurrentTheme == ArenaDistrict.Theme.SeasidePromenade);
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
            CurrentTheme = ArenaDistrict.Theme.SeasidePromenade;
            ResetEncounter(false, false);
        }

        public void AdvanceToNextMap()
        {
            if (!CanAdvance) return;
            CurrentTheme++;
            ResetEncounter(true, false, keepInventory: true);
        }

        private void ResetEncounter(bool play, bool playIntro = false, bool keepInventory = false)
        {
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
                district.SelectRoute(play && !playIntro);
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
            hudHp = -1;
            hudTime = -1;
            damageTrailStart = 0f;
            playerHit.Reset();
            explorationMap.Reset(GroundBounds, district, start);
            Player.enabled = play;
            Elapsed = 0;
            Kills = 0;
            if (!keepInventory) inventory.Reset();
            Player.SetOutfit(inventory.HasBag, inventory.Worn);
            if (district != null && district.SuitePhone != null)
                district.SuitePhone.gameObject.SetActive(CurrentTheme == ArenaDistrict.Theme.SeasidePromenade);
            nextGeneratorNoise = 0f;
            nextSpawn = Waves.At(0).spawnInterval;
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
            leftStartingHotel = false;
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
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (InventoryOpen)
            {
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame))
                    CloseInventory();
                else if (keyboard != null)
                    for (int i = 0; i < ClothingSlots.Length; i++)
                        if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) ToggleClothing(i);
                return;
            }
            if (MapOpen)
            {
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.mKey.wasPressedThisFrame))
                    CloseMap();
                else if (!explorationMap.ReadViewInput())
                    ReadActionButtons();
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (SettingsOpen) CloseSettings();
                else OpenSettings();
                return;
            }
            if (SettingsOpen)
            {
                ReadSettingsInput();
                return;
            }
            bool enter = keyboard != null && keyboard.enterKey.wasPressedThisFrame;
            if (State == SessionState.Ready)
            {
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
                if (CanAdvance && enter) AdvanceToNextMap();
                else if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Restart();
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
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                    FinishBiteVignette();
                return;
            }
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                OpenMap();
                return;
            }
            if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
            {
                OpenInventory();
                if (InventoryOpen) return;
            }
            ReadActionButtons();
            if (!IsRunning) return;
            if (IsPlayerGrabbed)
            {
                if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.fKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
                    RegisterStruggleTap();
                UpdateGrab(Time.deltaTime);
            }
            else
            {
                if (keyboard != null && keyboard.fKey.wasPressedThisFrame) Interact();
                else if (keyboard != null && keyboard.fKey.isPressed && Time.time >= nextHoldPush) TryHoldPushProp();
                if (keyboard != null && keyboard.gKey.wasPressedThisFrame) PickUp();
                if (keyboard != null && keyboard.lKey.wasPressedThisFrame) ToggleFlashlight();
                if (keyboard != null && keyboard.kKey.wasPressedThisFrame) CycleFlashlightMount();
                if (keyboard != null && keyboard.jKey.wasPressedThisFrame) CycleFlashlightStrength();
                if (keyboard != null && keyboard.tKey.wasPressedThisFrame) UseDecoy();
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
            if (Player.IsHanging) return ("올라가기", null, null, null, null, null, null, null, null, false);
            if (Player.IsTraversing) return default;
            if (Player.IsResting) return ("일어나기", null, null, null, null, null, null, null, null, false);
            if (Player.IsHiding || district == null) return default;

            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestDistance = reachSquared;
            (string prompt, ArenaDistrict.WeaponContainer container, ArenaDistrict.RestSpot? rest,
                ArenaDistrict.BuildingLight light, ArenaDistrict.VerticalAccess vertical, ArenaDistrict.BuildingWindow window,
                ArenaDistrict.BuildingDoor door, ArenaDistrict.PowerGenerator generator, ArenaDistrict.MovableProp prop, bool television) nearest = default;
            foreach (var container in district.WeaponContainers)
            {
                if (!container.CanInteract) continue;
                float distance = (container.Target - position).sqrMagnitude;
                if (distance > bestDistance || ArenaCover.Blocks(eye, container.Target) || !IsLookingAtTarget(container.Target)) continue;
                bestDistance = distance;
                nearest = (container.Prompt, container, null, null, null, null, null, null, null, false);
            }
            foreach (var rest in district.RestSpots)
            {
                float distance = (rest.Target - position).sqrMagnitude;
                if (distance > bestDistance || ArenaCover.Blocks(eye, rest.Target) || !IsLookingAtTarget(rest.Target)) continue;
                bestDistance = distance;
                nearest = (rest.Prompt, null, rest, null, null, null, null, null, null, false);
            }
            var room = district.BuildingAt(position);
            if (room != null && room.SwitchTransform != null)
            {
                float distance = (room.Target - position).sqrMagnitude;
                if (distance <= bestDistance && IsLookingAtButton(eye, room.Target))
                {
                    bestDistance = distance;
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
                if (distance > bestDistance || !(hasButton ? IsLookingAtButton(eye, entry) : IsLookingAtTarget(entry))) continue;
                bestDistance = distance;
                nearest = (access.PromptFor(position), null, null, null, access, null, null, null, null, false);
            }
            foreach (var window in district.BuildingWindows)
            {
                if (Mathf.Abs(window.Target.y - position.y) > 1.5f) continue;
                Vector3 target = window.ApproachTarget(position);
                float distance = (target - position).sqrMagnitude;
                if (distance > bestDistance) continue;
                // Aim at the near surface so the pane does not occlude itself in first person.
                Vector3 surface = Vector3.MoveTowards(target, eye, .12f);
                if (!IsLookingAtTarget(surface) || ArenaCover.Blocks(eye, surface)) continue;
                bestDistance = distance;
                bool drop = window.IsBroken && ArenaCover.HasDrop(window.VaultDestination(position)
                    + target - window.Target - Vector3.up, Ground);
                nearest = (drop ? "매달리기" : window.Prompt, null, null, null, null, window, null, null, null, false);
            }
            foreach (var door in district.BuildingDoors)
            {
                if (door.IsBroken || Mathf.Abs(door.Target.y - position.y) > 1.5f) continue;
                float distance = (door.Target - position).sqrMagnitude;
                if (distance > bestDistance || !IsLookingAtTarget(door.Target)) continue;
                bestDistance = distance;
                bool locked = door.LockMessage(position, inventory.HasProgress(InventoryItem.RoomKey)) != null;
                nearest = (locked ? "잠긴 객실" : door.Prompt, null, null, null, null, null, door, null, null, false);
            }
            foreach (var generator in district.PowerGenerators)
            {
                Vector3 target = generator.ButtonTarget;
                if (generator.IsRunning || Mathf.Abs(target.y - position.y) > 1.5f) continue;
                float distance = (target - position).sqrMagnitude;
                if (distance > bestDistance || !IsLookingAtButton(eye, target)) continue;
                bestDistance = distance;
                nearest = (generator.Prompt, null, null, null, null, null, null, generator, null, false);
            }
            foreach (var prop in district.MovableProps)
            {
                if (prop.IsBroken || Mathf.Abs(prop.Target.y - position.y) > 1.5f) continue;
                float distance = (prop.Target - position).sqrMagnitude;
                if (distance > bestDistance || !IsLookingAtTarget(prop.Target)) continue;
                bestDistance = distance;
                nearest = (prop.Prompt, null, null, null, null, null, null, null, prop, false);
            }
            Vector3 tvButton = district.TvButtonTarget;
            if (district.HasTelevision && (tvButton - position).sqrMagnitude <= bestDistance && IsLookingAtButton(eye, tvButton))
                return (district.TvPrompt, null, null, null, null, null, null, null, null, true);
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
            if (Player.IsResting || Player.IsUsingObstacle || district == null) return default;
            Vector3 position = Player.transform.position;
            Vector3 eye = position + Vector3.up * .35f;
            float reachSquared = ArenaDistrict.InteractionReach * ArenaDistrict.InteractionReach;
            float bestDistance = reachSquared;
            ArenaDistrict.PickableItem focused = null;
            foreach (var pickable in district.Pickables)
            {
                if (!pickable.IsAvailable) continue;
                Vector3 target = pickable.Target;
                float distance = (target - position).sqrMagnitude;
                if (distance > reachSquared || ArenaCover.Blocks(eye, target)) continue;
                if (distance <= bestDistance && IsLookingAtLoot(target))
                {
                    bestDistance = distance;
                    focused = pickable;
                }
            }
            return focused != null ? (Application.isMobilePlatform ? focused.Prompt : focused.DisplayName, focused) : default;
        }

        private bool IsLookingAtLoot(Vector3 point) => IsLookingAtTarget(point);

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

        private bool IsLookingAtTarget(Vector3 point)
        {
            if (BehindPlayer(point)) return false;
            Vector3 flatDir = Vector3.ProjectOnPlane(point - Player.transform.position, Vector3.up);
            bool standingOnTarget = flatDir.sqrMagnitude < .14f;
            bool facingTarget = standingOnTarget || Vector3.Dot(Player.TravelFacing, flatDir.normalized) >= .62f;
            if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson)
            {
                Vector3 viewport = ArenaCamera.WorldToViewportPoint(point);
                if (viewport.z <= 0f || viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f) return false;
                bool inReticle = Mathf.Abs(viewport.x - .5f) <= .20f && viewport.y >= .20f && viewport.y <= .75f;
                return (inReticle || standingOnTarget) && !ArenaCover.Blocks(ArenaCamera.transform.position, point);
            }
            return facingTarget;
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
                if ((target - position).sqrMagnitude > itemMarkerRangeSq || ArenaCover.Blocks(eye, target)) continue;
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
                if (Mathf.Abs(target.y - position.y) > 1.8f) continue;
                if ((target - position).sqrMagnitude > interactMarkerRangeSq || ArenaCover.Blocks(eye, target)) continue;
                bool focused = interaction.rest.HasValue && interaction.rest.Value.Furniture == rest.Furniture;
                DrawWorldIndicator(target + Vector3.up * .32f, focused);
            }
            foreach (var door in district.BuildingDoors)
            {
                if (door.IsBroken || Mathf.Abs(door.Target.y - position.y) > 1.5f) continue;
                if ((door.Target - position).sqrMagnitude > interactMarkerRangeSq) continue;
                DrawWorldIndicator(door.Target + Vector3.up * .12f, interaction.door == door);
            }
            foreach (var window in district.BuildingWindows)
            {
                if (Mathf.Abs(window.Target.y - position.y) > 1.5f) continue;
                Vector3 target = window.ApproachTarget(position);
                if ((target - position).sqrMagnitude > interactMarkerRangeSq) continue;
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
            if (interaction.container != null)
            {
                interaction.container.SetOpen(!interaction.container.IsOpen);
                Player.TriggerReach(interaction.container.Target);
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
                if (window.IsBroken)
                {
                    if (!Player.TryVaultWindow(window)) ShowVaultBlocked();
                }
                else if (!Player.TryStrikeWindow(window)) ShowInteractionTooltip("창 가까이에서 유리를 향해 시도하세요.");
            }
            else if (interaction.door != null)
            {
                if (interaction.door.IsJammed)
                {
                    ShowInteractionTooltip("잔해에 막혀 있습니다. 다른 입구를 찾으세요.");
                    return;
                }
                string locked = interaction.door.LockMessage(Player.transform.position, inventory.HasProgress(InventoryItem.RoomKey));
                if (locked != null)
                {
                    ShowInteractionTooltip(locked);
                    Audio.PlayDoorThud(interaction.door.Target);
                    return;
                }
                interaction.door.Toggle();
                district.CloseStartingRoomAfterExit(Player.transform.position);
                Player.TriggerReach(interaction.door.Target);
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
                PushProp(interaction.prop);
            }
            else if (interaction.prompt != null) Player.TryHang(Player.TravelFacing);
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
            if (interaction.prop != null) PushProp(interaction.prop);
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
            if (!IsRunning || Weapons == null || Weapons.IsUnarmed || !window.TryBreak()) return;
            Vector3 impact = window.ApproachTarget(Player.transform.position);
            EmitNoise(impact, 28f);
            Audio.PlayGlassBreak(impact);
            ShowInteractionTooltip("유리창이 깨졌습니다.");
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

        private void DeployDecoy(int index)
        {
            inventory.ConsumeAt(index);
            Vector3 dropPoint = Player.transform.position + Player.TravelFacing * 4.5f;
            EmitNoise(dropPoint, 40f);
            Audio.PlayImpact(dropPoint, melee: true);
            ShowDialogue("나레이션", $"소음 유인기가 큰 소리를 내며 좀비들을 유인합니다. (남음 {DecoyCount}개)", 2.5f);
        }

        internal ArenaDistrict.BuildingDoor FindBlockingDoor(Vector3 position, Vector3 forward)
        {
            if (district == null) return null;
            for (int i = 0; i < district.BuildingDoors.Count; i++)
            {
                var door = district.BuildingDoors[i];
                if (!door.IsClosed || door.IsBroken || door.IsJammed || Mathf.Abs(door.Target.y - position.y) > 2.2f) continue;
                Vector3 offset = Vector3.ProjectOnPlane(door.Target - position, Vector3.up);
                if (offset.sqrMagnitude <= 1.55f * 1.55f && Vector3.Dot(forward, offset.normalized) > .2f)
                    return door;
            }
            return null;
        }

        internal void DamageDoor(ArenaDistrict.BuildingDoor door, int damage)
        {
            Audio.PlayDoorThud(door.Target);
            if (door.Damage(damage))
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

        internal ArenaDistrict.MovableProp FindBlockingProp(Vector3 position, Vector3 forward)
        {
            if (district == null) return null;
            for (int i = 0; i < district.MovableProps.Count; i++)
            {
                var prop = district.MovableProps[i];
                if (prop.IsBroken || Mathf.Abs(prop.Target.y - position.y) > 2.2f) continue;
                Vector3 offset = Vector3.ProjectOnPlane(prop.Target - position, Vector3.up);
                if (offset.sqrMagnitude <= 1.85f * 1.85f && Vector3.Dot(forward, offset.normalized) > .25f)
                    return prop;
            }
            return null;
        }

        internal void DamageProp(ArenaDistrict.MovableProp prop, int damage, bool armed)
        {
            Audio.PlayDoorThud(prop.Target);
            if (prop.Damage(damage))
                ShowDialogue("주인공", armed ? $"무기를 든 좀비가 {prop.DisplayName}을(를) 부쉈어!" : $"강력한 좀비가 {prop.DisplayName}을(를) 부숴버렸어!", 2.8f);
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

        private void PickUp()
        {
            if (!IsRunning || Player.IsResting || lastPickupFrame == Time.frameCount) return;
            lastPickupFrame = Time.frameCount;
            var pickup = FindPickup();
            if (pickup.item != null && pickup.item.TryCollect(this))
            {
                Player.TriggerReach(pickup.item.Target);
                pickupNotice = $"획득 · {pickup.item.DisplayName}";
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
            else if (PrototypeGUI.RollButton.Contains(point)) Player.RequestRoll();
            else if (PrototypeGUI.JumpButton.Contains(point)) Player.RequestJump();
            else if (PrototypeGUI.CrouchButton.Contains(point)) Player.ToggleCrouch();
            else if (PrototypeGUI.FlashlightButton.Contains(point) && Vision.CanToggleFlashlight) ToggleFlashlight();
            else if (PrototypeGUI.FlashlightMountButton.Contains(point) && Vision.HasFlashlight) CycleFlashlightMount();
            else if (PrototypeGUI.FlashlightStrengthButton.Contains(point) && Vision.HasFlashlight) CycleFlashlightStrength();
            else if (PrototypeGUI.DecoyButton.Contains(point) && DecoyCount > 0) UseDecoy();
            else if (PrototypeGUI.SwitchButton.Contains(point) && Weapons != null) Weapons.SwitchWeapon();
            else if (PrototypeGUI.InteractionButton.Contains(point) && ShowsInteractionControl)
            {
                interactionPressFrame = Time.frameCount;
                Interact();
            }
            else if (PrototypeGUI.PickupButton.Contains(point) && ShowsPickupControl)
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
            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !leftStartingHotel && district != null)
            {
                Vector3 position = Player.transform.position;
                int floor = district.HotelFloorAt(position);
                if (floor == 1 && lobbyStage == LobbyStage.Pending && Player.IsGrounded && !Player.IsTraversing
                    && !Player.IsRolling && !Player.IsHiding && !Player.IsResting
                    && district.PastLobbyThreshold(position))
                    StartLobbyScene();
                if (floor > 0) return;
                leftStartingHotel = true;
                district.DisconnectHotelLightingFeed();
            }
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
                if (Elapsed >= BiteEventSearchUntil)
                {
                    biteVignetteTriggered = biteVignetteCompleted = true;
                    if (Debug.isDebugBuild) Debug.Log("ZS_ARRIVAL vignette skipped: no concealed route");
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
            if (previousWave != CurrentWave) nextSpawn = Mathf.Min(nextSpawn, CurrentWave.spawnInterval);
            if (nextSpawn <= 0)
            {
                if (ActiveCount < CurrentWave.populationLimit)
                {
                    if (!TrySpawn()) DeferredSpawns++;
                }
                else if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden && Elapsed >= SurvivalDuration
                    && Elapsed >= nextShelterChange)
                {
                    nextShelterChange = Elapsed + 2f;
                    TryChangeShelter();
                }
                nextSpawn = Mathf.Max(.1f, CurrentWave.spawnInterval);
            }
        }

        // Use the pad’s local 8 by 9 footprint on either coast.
        private bool IsAtRescuePoint(Vector3 offset)
        {
            if (district != null) offset = district.ToLandingSpace(offset);
            return Mathf.Abs(offset.x) <= 4f && Mathf.Abs(offset.z) <= 4.5f && Mathf.Abs(offset.y) <= 2f;
        }

        public bool TrySpawn()
        {
            if (!IsRunning || Ground == null || district == null || ActiveCount >= CurrentWave.populationLimit) return false;
            var phase = CurrentWave;
            int sequence = spawnCount + 1;
            EnemySettings definition = phase.SelectEnemy(sequence, Settings, FastSettings, BruteSettings, AmbusherSettings);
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
                if (distance <= farthest || !enemy.CanChangeShelter) continue;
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
            for (int i = 0; i < activeEnemies.Count; i++)
                if (ArenaCover.BodiesOverlap(point, activeEnemies[i].transform.position, radius + activeEnemies[i].BodyRadius))
                    return true;
            return false;
        }
        public void RegisterKill() { if (IsRunning) Kills++; }

        private void OnGUI()
        {
            if (PlayerHealth == null) return;
            if (State == SessionState.Ready || lightsOnRemaining > 0f)
            {
                PrototypeGUI.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 1f - OpeningBrightness));
                if (!SettingsOpen && !WaitingForQuakeReaction) return;
            }
            playerHit.Draw();
            using (new PrototypeGUI(true))
            {
                if (IsRunning && Event.current.type == EventType.Repaint)
                {
                    DrawEnemyHealthBars();
                    DrawStructureHealthBars();
                }
                DrawHUD();
            }
        }

        private void DrawEnemyHealthBars()
        {
            const float width = 28f;
            const float height = 6f;
            Vector3 cameraPos = ArenaCamera.transform.position;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                var enemy = activeEnemies[i];
                if (enemy.Health.IsDead || !enemy.VisibleToPlayer || !Vision.CanShowEnemyMarker(enemy.transform.position)) continue;
                Vector3 head = enemy.transform.position + Vector3.up * 1.35f;
                Vector3 screen = ArenaCamera.WorldToScreenPoint(head);
                if (screen.z <= 0) continue;
                Vector2 point = PrototypeGUI.FromScreen(screen);
                if (point.x < 0 || point.x > PrototypeGUI.Width || point.y < 0 || point.y > PrototypeGUI.Height)
                    continue;
                if (ArenaCover.Blocks(cameraPos, head)) continue;

                var bar = new Rect(point.x - width / 2f, point.y - height, width, height);
                float fraction = (float)enemy.Health.Current / enemy.Health.Maximum;
                HudPaint.Meter(bar, fraction, HudPaint.Coral);
            }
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
            if (WaitingForQuakeReaction)
            {
                DrawDialogueBox(width, height, "주인공", openingDialogue.Visible, showControls: true);
                return;
            }
            if (MapOpen)
            {
                DrawFullMap(width, height);
                return;
            }
            if (InventoryOpen)
            {
                DrawInventory(width, height);
                return;
            }
            if (IsRunning && IsLobbyScenePlaying)
            {
                if (lobbyStage == LobbyStage.Speaking)
                    DrawDialogueBox(width, height, "주인공", openingDialogue.Visible, showControls: true);
                return;
            }
            if (IsRunning && IntroPlaying)
            {
                DrawIntroOverlay(width, height);
                return;
            }
            int currentHp = PlayerHealth.Current;
            int maxHp = PlayerHealth.Maximum;
            int elapsedSec = Mathf.FloorToInt(Elapsed);
            if (currentHp != hudHp || maxHp != hudMaxHp)
            {
                // Keep the solid fill exact. Only the lost portion lingers, on the combat clock.
                damageTrailStart = currentHp < hudHp && maxHp == hudMaxHp ? (float)hudHp / maxHp : 0f;
                damageTrailTime = Time.time;
                hudHp = currentHp;
                hudMaxHp = maxHp;
                hudHealthText = $"{currentHp}/{maxHp}";
            }
            int stamina = Mathf.CeilToInt(100f * Player.Stamina / PlayerController.MaxStamina);
            if (hudStamina != stamina)
            {
                hudStamina = stamina;
                hudStaminaText = $"{stamina}%";
            }
            if (elapsedSec != hudTime)
            {
                hudTime = elapsedSec;
                hudTimeText = $"{elapsedSec / 60:00}:{elapsedSec % 60:00}";
                int remaining = Mathf.Max(0, Mathf.CeilToInt(SurvivalDuration) - elapsedSec);
                objectiveTimer = remaining == 0 ? "구조 가능" : $"남은 시간  {remaining / 60:00}:{remaining % 60:00}";
            }
            DrawStatus(currentHp, maxHp);
            if (IsRunning && biteVignetteActive)
            {
                DrawBiteVignetteOverlay(width, height);
                return;
            }
            if (IsRunning)
            {
                Rect settings = PrototypeGUI.SettingsButton;
                PrototypeGUI.StatusControl(settings, "설정", PrototypeGUI.EscapeKeyLabel);
                if (GUI.Button(settings, GUIContent.none, GUIStyle.none)) OpenSettings();
                PrototypeGUI.StatusControl(PrototypeGUI.InventoryButton, "아이템", "I");
                DrawMiniMap();
                bool low = Player.IsCrouching || Player.IsHiding || Player.IsResting;
                PrototypeGUI.HudControl(PrototypeGUI.CrouchButton, low ? "일어서기" : "앉기", low, shortcut: "C");
                PrototypeGUI.HudControl(PrototypeGUI.JumpButton, Player.IsHanging ? "손 놓기" : "점프", shortcut: PrototypeGUI.ControlKeyLabel);
                float recovery = Player.FallRecoveryRemaining;
                int rollTenths = Mathf.CeilToInt(Mathf.Max(recovery, Player.RollCooldownRemaining) * 10f);
                if (rollTenths != hudRollTenths)
                {
                    hudRollTenths = rollTenths;
                    hudRollStatus = rollTenths > 0 ? $"{rollTenths * .1f:F1}초" : null;
                }
                PrototypeGUI.HudControl(PrototypeGUI.SprintButton, "달리기", shortcut: PrototypeGUI.ShiftKeyLabel,
                    status: recovery > 0f ? hudRollStatus : null);
                PrototypeGUI.HudControl(PrototypeGUI.RollButton, "구르기", shortcut: "X", status: hudRollStatus);
                if (Vision.CanToggleFlashlight || (Vision.HasFlashlight && Vision.IsNight))
                {
                    int pct = Mathf.CeilToInt(Vision.Battery);
                    string lampLabel = !Vision.HasBattery ? "배터리 방전"
                        : Vision.FlashlightOn ? $"손전등 끄기 {pct}%" : $"손전등 켜기 {pct}%";
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightButton, lampLabel,
                        Vision.FlashlightOn, shortcut: "L");
                }
                if (DecoyCount > 0)
                    PrototypeGUI.HudControl(PrototypeGUI.DecoyButton, $"유인기 ({DecoyCount})", true, shortcut: "T");
                if (Vision.HasFlashlight)
                {
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightMountButton, "위치 · " + FlashlightMountLabel(Vision.Mount),
                        Vision.FlashlightOn, shortcut: "K");
                    PrototypeGUI.HudControl(PrototypeGUI.FlashlightStrengthButton, "세기 · " + FlashlightStrengthLabel(Vision.Strength),
                        Vision.FlashlightOn, shortcut: "J");
                }
                if (Weapons != null) weaponSwitchDisplay.Draw(PrototypeGUI.SwitchButton, Weapons);
                if (Event.current.type == EventType.Repaint)
                {
                    if (!IsPlayerGrabbed) DrawBottomGuidance(width, height);
                }
                if (followCamera != null && followCamera.Mode == FollowCamera.CameraMode.FirstPerson)
                    PrototypeGUI.Fill(new Rect(width * .5f - 2f, height * .5f - 2f, 4f, 4f), PrototypeGUI.Accent);
                if (IsPlayerGrabbed) DrawGrabPrompt(width, height);
            }
            if (!IsRunning)
            {
                string result = State == SessionState.Won ? (CanAdvance ? "구역 통과" : "대사관 구조 완료") : "생존 실패";
                float left = width * .5f - 140f;
                float top = height * .5f - 102f;
                PrototypeGUI.Panel(new Rect(left, top, 280f, 211f), true);
                PrototypeGUI.Label(new Rect(left + 18f, top + 9f, 240f, 25f), result, PrototypeGUI.Heading);
                PrototypeGUI.Label(new Rect(left + 18f, top + 34f, 240f, 21f), $"생존 {Elapsed:F1}초   처치 {Kills}마리", PrototypeGUI.Caption);
                if (CanAdvance && PrototypeGUI.Button(new Rect(left + 18f, top + 61f, 244f, 35f), "다음 구역", true, shortcut: PrototypeGUI.EnterKeyLabel)) AdvanceToNextMap();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 104f, 244f, 39f), "다시 시작", shortcut: "R")) Restart();
                if (PrototypeGUI.Button(new Rect(left + 18f, top + 151f, 244f, 39f), "처음부터")) ReturnToTitle();
            }
        }

        public static Rect KeyboardPanel => PrototypeGUI.ShortcutPanel((KeyboardHelp.Length + 1) / 2);

        private bool OverlapsGuidance(Rect rect)
        {
            if (rect.Overlaps(PrototypeGUI.ObjectivePanel)) return true;
            if (Application.isMobilePlatform)
                return rect.yMax > PrototypeGUI.ObjectivePanel.yMin
                    && (rect.yMax > PrototypeGUI.Height - 31f || rect.xMax > PrototypeGUI.CrouchButton.xMin);
            return (ShowsMovementHelp && rect.Overlaps(KeyboardPanel))
                || rect.Overlaps(PrototypeGUI.InteractionButton) || rect.Overlaps(PrototypeGUI.PickupButton)
                || rect.yMax > PrototypeGUI.Height - 31f
                || (rect.yMax > PrototypeGUI.CrouchButton.yMin && rect.xMax > PrototypeGUI.CrouchButton.xMin);
        }

        private void DrawBottomGuidance(float width, float height)
        {
            var interaction = FindInteraction();
            var pickup = FindPickup();
            DrawNearbyIndicators(interaction, pickup);
            if (interaction.prompt != null)
                PrototypeGUI.PromptControl(PrototypeGUI.InteractionButton, "F", interaction.prompt);
            if (pickup.item != null)
                PrototypeGUI.PromptControl(PrototypeGUI.PickupButton, "G", pickup.prompt);
            if (district != null && Player.IsGrounded
                && (!Application.isMobilePlatform || (interaction.prompt == null && pickup.item == null))) DrawObjective();
            if (PowerOn && Player.transform.position.y >= 4.5f)
            {
                Vector3 beacon = ArenaCamera.WorldToScreenPoint(RescuePoint + Vector3.up * 13.5f);
                if (beacon.z > 0f)
                {
                    Vector2 point = PrototypeGUI.FromScreen(beacon);
                    if (Application.isMobilePlatform ? point.y < PrototypeGUI.ObjectivePanel.yMin
                        : !OverlapsGuidance(new Rect(point.x - 3f, point.y - 3f, 6f, 6f)))
                        HudPaint.Dot(point, 6f, HudPaint.Amber);
                }
            }

            // Short notices replace the key guide, keeping clickable actions available.
            float bottom = height - (Application.isMobilePlatform ? 115f : 6f);
            if (Time.unscaledTime < vitalTipUntil) DrawVitalTip(bottom);
            else if (Time.time < interactionTooltipUntil) PrototypeGUI.Tooltip(interactionTooltip, 320f, bottom);
            else if (Player.IsElevatorWaiting) PrototypeGUI.Tooltip("엘리베이터 문 닫히는 중…", 250f, bottom);
            else if (Time.time < dialogueUntil && !string.IsNullOrEmpty(timedDialogue.Visible))
            {
                if (dialogueSpeaker == "나레이션") PrototypeGUI.Tooltip(timedDialogue.Visible, 340f, bottom);
                else DrawDialogueBox(width, height, dialogueSpeaker, timedDialogue.Visible, showControls: false);
            }
            else if (Time.time < pickupNoticeUntil) PrototypeGUI.Tooltip(pickupNotice, 240f, bottom);
            else if (ShowsMovementHelp) DrawMovementHelp(bottom);
        }

        private void LateUpdate()
        {
            // Keep the advance key consumed through WeaponController.Update (Space switches weapons).
            if (lobbyStage == LobbyStage.Closing && IsRunning) FinishLobbyScene();
            if (IsRunning)
            {
                explorationMap.Track(Player.transform.position);
                explorationMap.Discover(this, district);
                if (Weapons != null) weaponSwitchDisplay.Advance(Weapons, Time.unscaledDeltaTime);
                Audio.UpdatePositions();
            }
            if (district != null && followCamera != null)
                district.UpdateStoreyCutaway(Player.transform.position, followCamera.Mode == FollowCamera.CameraMode.Overview);
        }

        private static readonly (Clothing piece, string label, string name)[] ClothingSlots =
        {
            (Clothing.Cap, "모자", "야구 모자"),
            (Clothing.Jacket, "상의", "재킷"),
            (Clothing.Trousers, "하의", "긴바지"),
            (Clothing.Shoes, "신발", "운동화")
        };

        private void ToggleClothing(int slot)
        {
            var (piece, _, name) = ClothingSlots[slot];
            if (!inventory.Toggle(piece))
            {
                inventoryNotice = name + " 미획득";
                return;
            }
            Player.SetOutfit(inventory.HasBag, inventory.Worn);
            inventoryNotice = ((inventory.Worn & piece) == 0 ? "해제 · " : "착용 · ") + name;
        }

        private void DrawClothing(float left, float top, float width)
        {
            PrototypeGUI.Label(new Rect(left, top, width, 30f), "옷차림", PrototypeGUI.SmallHeading);
            for (int i = 0; i < ClothingSlots.Length; i++)
            {
                var (piece, label, name) = ClothingSlots[i];
                bool owned = (inventory.Owned & piece) != 0;
                bool worn = (inventory.Worn & piece) != 0;
                var cell = new Rect(left, top + 38f + i * 46f, width, 41f);
                bool hover = owned && cell.Contains(Event.current.mousePosition);
                PrototypeGUI.HudFrame(cell, worn || hover);
                HudPaint.ClothingIcon(new Rect(left + 6f, cell.y + 8f, 24f, 24f), piece, owned, worn);
                PrototypeGUI.Label(new Rect(left + 35f, cell.y + 4f, width - 38f, 16f), label, PrototypeGUI.ObjectiveTask);
                PrototypeGUI.Label(new Rect(left + 35f, cell.y + 20f, width - 38f, 15f),
                    owned ? name : "미획득", PrototypeGUI.HudDetail);
                if (!owned) continue;
                PrototypeGUI.Label(new Rect(cell.xMax - 44f, cell.y + 12f, 36f, 17f),
                    hover ? (worn ? "해제" : "착용") : (worn ? "착용 중" : "보관"), PrototypeGUI.VitalValue);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) ToggleClothing(i);
            }
            PrototypeGUI.Label(new Rect(left, top + 225f, width, 17f), "클릭 또는 1~4 · 착용/해제", PrototypeGUI.HudDetail);
        }

        private void DrawInventory(float width, float height)
        {
            const float rowHeight = 46f;
            int rowsPerPage = Mathf.Max(1, Mathf.FloorToInt((height - 166f) / rowHeight));
            IReadOnlyList<InventoryItem> contents = showProgressItems ? inventory.Progress : inventory.Items;
            int slots = showProgressItems ? Mathf.Max(contents.Count, SurvivorInventory.Columns) : inventory.Capacity;
            int totalRows = (slots + SurvivorInventory.Columns - 1) / SurvivorInventory.Columns;
            int pageCount = (totalRows + rowsPerPage - 1) / rowsPerPage;
            inventoryPage = Mathf.Clamp(inventoryPage, 0, pageCount - 1);
            int firstSlot = inventoryPage * rowsPerPage * SurvivorInventory.Columns;
            int visibleRows = Mathf.Min(rowsPerPage, totalRows - inventoryPage * rowsPerPage);
            float panelWidth = Mathf.Min(572f, width - 20f);
            float panelHeight = Mathf.Max(266f, 142f + visibleRows * rowHeight);
            var panel = new Rect((width - panelWidth) * .5f, (height - panelHeight) * .5f, panelWidth, panelHeight);
            PrototypeGUI.Fill(new Rect(0f, 0f, width, height), PrototypeGUI.Backdrop);
            PrototypeGUI.Panel(panel, true);
            float top = panel.y + 12f;
            float gearWidth = Mathf.Clamp(panelWidth * .28f, 136f, 156f);
            DrawClothing(panel.x + 12f, top, gearWidth);
            float left = panel.x + gearWidth + 34f;
            float right = panel.xMax - 12f;
            PrototypeGUI.Fill(new Rect(left - 11f, top, 1f, panel.height - 24f), new Color(.67f, .68f, .70f, .35f));
            if (PrototypeGUI.Button(new Rect(left, top, 74f, 30f), "아이템", !showProgressItems, compact: true))
                SelectInventoryTab(false);
            if (PrototypeGUI.Button(new Rect(left + 80f, top, 74f, 30f), "진행", showProgressItems, compact: true))
                SelectInventoryTab(true);
            if (PrototypeGUI.Button(new Rect(right - 66f, top, 66f, 30f), "닫기", compact: true, shortcut: "I"))
            {
                CloseInventory();
                return;
            }
            // Repaint the selected tab with its own grid on the next GUI event.
            if (contents != (showProgressItems ? inventory.Progress : inventory.Items)) return;
            PrototypeGUI.Label(new Rect(left, top + 37f, right - left, 19f), showProgressItems
                ? (contents.Count == 0 ? "진행 아이템 없음" : $"진행 아이템 {contents.Count}개")
                : $"{contents.Count} / {inventory.Capacity}칸", PrototypeGUI.Caption);

            const float gap = 5f;
            float cellWidth = (right - left - gap * (SurvivorInventory.Columns - 1)) / SurvivorInventory.Columns;
            for (int i = 0; i < visibleRows * SurvivorInventory.Columns; i++)
            {
                int slot = firstSlot + i;
                int column = i % SurvivorInventory.Columns;
                int row = i / SurvivorInventory.Columns;
                var cell = new Rect(left + column * (cellWidth + gap), top + 58f + row * rowHeight, cellWidth, rowHeight - gap);
                if (slot >= contents.Count)
                    PrototypeGUI.Panel(cell);
                else if (showProgressItems)
                    PrototypeGUI.Control(cell, SurvivorInventory.Name(contents[slot]), compact: true);
                else if (PrototypeGUI.Button(cell, SurvivorInventory.Name(contents[slot]), slot == selectedInventorySlot, compact: true))
                {
                    selectedInventorySlot = slot;
                    inventoryNotice = null;
                }
            }

            float footer = panel.yMax - 63f;
            if (pageCount > 1)
            {
                if (inventoryPage > 0 && PrototypeGUI.Button(new Rect(left, footer, 43f, 24f), "이전", compact: true))
                    MoveInventoryPage(-1);
                PrototypeGUI.Label(new Rect(left + 48f, footer + 3f, 42f, 20f), $"{inventoryPage + 1}/{pageCount}", PrototypeGUI.Caption);
                if (inventoryPage + 1 < pageCount && PrototypeGUI.Button(new Rect(left + 90f, footer, 43f, 24f), "다음", compact: true))
                    MoveInventoryPage(1);
            }
            if (!showProgressItems && selectedInventorySlot >= 0 && selectedInventorySlot < contents.Count)
            {
                InventoryItem selected = contents[selectedInventorySlot];
                if (selected is InventoryItem.Battery or InventoryItem.Medkit or InventoryItem.Decoy
                    && PrototypeGUI.Button(new Rect(right - 112f, footer, 52f, 24f), "사용", true, compact: true))
                {
                    UseSelectedInventoryItem(selected);
                    if (!InventoryOpen) return;
                }
                if (selectedInventorySlot >= 0
                    && PrototypeGUI.Button(new Rect(right - 54f, footer, 54f, 24f), "버리기", compact: true))
                {
                    inventory.ConsumeAt(selectedInventorySlot);
                    selectedInventorySlot = -1;
                    inventoryNotice = null;
                }
            }
            if (!string.IsNullOrEmpty(inventoryNotice))
                PrototypeGUI.Label(new Rect(left, panel.yMax - 29f, right - left, 21f), inventoryNotice, PrototypeGUI.Caption);
        }

        private void SelectInventoryTab(bool progress)
        {
            showProgressItems = progress;
            inventoryPage = 0;
            selectedInventorySlot = -1;
            inventoryNotice = null;
        }

        private void MoveInventoryPage(int direction)
        {
            inventoryPage += direction;
            selectedInventorySlot = -1;
            inventoryNotice = null;
        }

        private void UseSelectedInventoryItem(InventoryItem item)
        {
            if (item == InventoryItem.Decoy)
            {
                CloseInventory();
                DeployDecoy(selectedInventorySlot);
                return;
            }
            bool used = item == InventoryItem.Battery ? Vision.TryAddBattery(50f) : PlayerHealth.Heal(35);
            inventoryNotice = used ? $"사용 · {SurvivorInventory.Name(item)}"
                : item == InventoryItem.Battery ? "손전등 배터리가 가득 찼습니다." : "체력이 가득 찼습니다.";
            if (!used) return;
            inventory.ConsumeAt(selectedInventorySlot);
            selectedInventorySlot = -1;
        }

        private void DrawFullMap(float width, float height)
        {
            Rect map = explorationMap.FullRect;
            PrototypeGUI.Fill(new Rect(0, 0, width, height), PrototypeGUI.Backdrop);
            var header = new Rect(map.x, map.y - 25f, map.width, 23f);
            PrototypeGUI.Panel(header, true);
            PrototypeGUI.Label(new Rect(header.x + 7f, header.y, 80f, header.height), ArenaDistrict.ThemeName(CurrentTheme), PrototypeGUI.ObjectiveTask);
            PrototypeGUI.Label(header, Application.isMobilePlatform ? "두 손가락 확대 · 드래그 이동" : "휠 확대 · 드래그 이동", PrototypeGUI.Clock);
            PrototypeGUI.Label(new Rect(header.xMax - 32f, header.y, 29f, header.height), "북 ↑", PrototypeGUI.HudDetail);
            explorationMap.Draw(map, Player.transform.position, true, PowerOn || (district != null && district.HasRescuePier));
            Rect close = PrototypeGUI.MapCloseButton;
            PrototypeGUI.HudFrame(close, true);
            PrototypeGUI.ControlLabel(close, "닫기", false, "M / " + PrototypeGUI.EscapeKeyLabel);
        }

        private void DrawMiniMap()
        {
            Rect mini = PrototypeGUI.MiniMap;
            float size = PrototypeGUI.MiniMapSize;
            PrototypeGUI.HudFrame(mini, false);
            explorationMap.Draw(new Rect(mini.x + 4, mini.y + 4, size, size),
                Player.transform.position, false, PowerOn || (district != null && district.HasRescuePier));
            var map = new Rect(mini.xMax - 42, mini.yMax - 19, 38, 15);
            PrototypeGUI.HudFrame(map, mini.Contains(Event.current.mousePosition));
            PrototypeGUI.ControlLabel(map, "지도", true, "M");
        }

        private void DrawStatus(int currentHp, int maxHp)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect panel = PrototypeGUI.VitalsPanel;
            PrototypeGUI.HudFrame(panel, false);
            float health = (float)currentHp / maxHp;
            float progress = Mathf.InverseLerp(.12f, .60f, Time.time - damageTrailTime);
            float trail = Mathf.SmoothStep(damageTrailStart, health, progress);
            var half = new Rect(panel.x, panel.y, panel.width * .5f, panel.height);
            DrawVital(half, true, hudHealthText, health, trail, health <= .25f);
            half.x = panel.center.x;
            DrawVital(half, false, hudStaminaText,
                Player.Stamina / PlayerController.MaxStamina, 0f, Player.StaminaExhausted);

            Rect weather = PrototypeGUI.WeatherPanel;
            PrototypeGUI.HudFrame(weather, false);
            PrototypeGUI.Label(PrototypeGUI.StatusClock, hudTimeText, PrototypeGUI.StatusText);
            DrawSkyIcons();
        }

        private void DrawVitalTip(float bottom)
        {
            string name = showHealthTip ? "체력" : Player.StaminaExhausted ? "스태미나 소진" : "스태미나";
            float size = 22f + name.Length * 9f;
            float left = (PrototypeGUI.Width - size) * .5f;
            var tip = new Rect(left, bottom - 20f, size, 20f);
            PrototypeGUI.HudFrame(tip, false);
            Color tint = showHealthTip ? HudPaint.Coral : Player.StaminaExhausted ? HudPaint.Amber : HudPaint.Silver;
            PrototypeGUI.Fill(new Rect(left + 7f, tip.y + 6f, 2f, 8f), tint);
            PrototypeGUI.Label(new Rect(left + 14f, tip.y, tip.width - 16f, tip.height), name, PrototypeGUI.HudDetail);
        }

        private void DrawVital(Rect panel, bool health, string value, float fraction, float trail, bool warning)
        {
            float y = panel.center.y;
            var bar = new Rect(panel.x + 20f, y - 2f, panel.width - 63f, 4f);
            if (health) bar.position += Audio.HeartbeatShake;
            float pulse = warning && IsRunning ? .5f + .5f * Mathf.Sin(Time.time * 7f) : 0f;
            HudPaint.Vital(bar, new Vector2(panel.x + 10f, y), health, fraction, trail, warning, pulse);
            Color before = GUI.color;
            if (warning) GUI.color = health ? HudPaint.Coral : HudPaint.Amber;
            PrototypeGUI.Label(new Rect(panel.xMax - 39f, y - 5.5f, 32f, 11f), value, PrototypeGUI.VitalValue);
            GUI.color = before;
        }

        private void DrawSkyIcons()
        {
            if (hudSkyIcons == null) hudSkyIcons = Resources.Load<Texture2D>("HudSkyIcons");
            if (hudSkyIcons == null) return;

            float phase = PlayerVision.TimeIconPhase(Elapsed);
            int first = Mathf.FloorToInt(phase);
            float blend = phase - first;
            Rect icon = PrototypeGUI.SkyIconRect(Elapsed);
            Color previous = GUI.color;
            DrawSkyIcon(icon, first, new Color(1f, 1f, 1f, 1f - blend));
            if (blend > 0f) DrawSkyIcon(icon, first + 1, new Color(1f, 1f, 1f, blend));
            if (CurrentTheme != ArenaDistrict.Theme.SeasidePromenade)
            {
                int weatherIcon = CurrentTheme == ArenaDistrict.Theme.HarborMarket ? 4 : 5;
                Rect badge = PrototypeGUI.WeatherBadgeRect(icon);
                DrawSkyIcon(badge, weatherIcon, Color.Lerp(Color.white, new Color(.68f, .81f, 1f), Mathf.Clamp01(phase - 2f)));
            }
            GUI.color = previous;
        }

        private void DrawSkyIcon(Rect rect, int index, Color tint)
        {
            const float tile = 1f / 6f;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, hudSkyIcons, new Rect(index * tile, 0f, tile, 1f), true);
        }

        private static readonly (string input, string action)[] KeyboardHelp =
        {
            ("WASD", "이동"),
            ("Q/E", "시점"),
            ("Shift", "달리기"),
            ("X", "구르기"),
            ("Ctrl", "점프"),
            ("C", "앉기"),
            ("F", "열기 · 사용"),
            ("G", "줍기"),
            ("Space", "무기 교체"),
            ("M", "지도"),
            ("I", "아이템"),
            ("L", "손전등")
        };

        private static readonly (string input, string action)[] TouchHelp =
        {
            ("왼쪽 드래그", "이동"),
            ("오른쪽 드래그", "시점 조절"),
            ("달리기 누르기", "이동 중 달리기"),
            ("가까이서 열기", "물건 찾기"),
            ("바라보고 줍기", "물건 획득")
        };

        private bool ShowsMovementHelp =>
            (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteCompleted)
            || (Player.IsMoving && !IsPlayerGrabbed && Time.time >= dialogueUntil);

        private void DrawMovementHelp(float bottom)
        {
            bool touch = Application.isMobilePlatform;
            var help = touch ? TouchHelp : KeyboardHelp;
            const int columns = 2;
            float row = touch ? 10f : PrototypeGUI.ShortcutRowHeight;
            int rows = (help.Length + 1) / columns;
            float height = 4f + row * rows;
            var panel = touch ? new Rect(PrototypeGUI.Width * .5f - 120f, bottom - height, 240f, height) : KeyboardPanel;
            float cell = (panel.width - (touch ? 0f : 6f)) / columns;
            HudPaint.GuidancePanel(panel);
            for (int i = 0; i < help.Length; i++)
            {
                float x = panel.x + (touch ? 0f : 4f) + cell * (touch ? i % columns : i / rows);
                float y = panel.y + (touch ? 2f : 3f) + row * (touch ? i / columns : i % rows);
                float key = touch ? 48f : 24f;
                PrototypeGUI.Label(new Rect(x, y, key, row), help[i].input, PrototypeGUI.HelpKey);
                string action = Player.IsHanging && help[i].input == "Ctrl" ? "손 놓기" : help[i].action;
                PrototypeGUI.Label(new Rect(x + key + 4f, y, cell - key - 5f, row), action, PrototypeGUI.HelpAction);
            }
        }

        internal bool TryStartGrab(EnemyController enemy)
        {
            if (enemy == null || !CanGrabPlayer) return false;
            GrabbingEnemy = enemy;
            GrabStruggle = .12f;
            grabStartedAt = Time.time;
            nextBiteAt = Time.time + .65f;
            lastStruggleTapAt = float.NegativeInfinity;
            Vector3 toEnemy = Vector3.ProjectOnPlane(enemy.transform.position - Player.transform.position, Vector3.up);
            grabFacing = toEnemy.sqrMagnitude > .001f ? toEnemy.normalized : Player.transform.forward;
            Player.FaceTravel(grabFacing);
            Vector3 holdPos = Player.transform.position + grabFacing * .72f;
            holdPos.y = enemy.transform.position.y;
            enemy.transform.SetPositionAndRotation(holdPos, Quaternion.LookRotation(-grabFacing));
            Audio?.PlayZombieAttack(enemy);
            return true;
        }

        public void RegisterStruggleTap()
        {
            if (!IsPlayerGrabbed) return;
            GrabStruggle = Mathf.Clamp01(GrabStruggle + .20f);
            lastStruggleTapAt = Time.time;
            Audio?.PlayImpact(GrabbingEnemy.transform.position, melee: true);
            if (GrabStruggle >= 1f) ReleaseGrab(shoved: true);
        }

        internal void ReleaseGrab(bool shoved)
        {
            var enemy = GrabbingEnemy;
            GrabbingEnemy = null;
            GrabStruggle = 0f;
            if (shoved && enemy != null)
            {
                enemy.ApplyGrabBreak(grabFacing, knockback: 2.6f, stunDuration: 1.35f);
                nextGrabAllowedAt = Time.time + 3.5f;
            }
        }

        private void UpdateGrab(float dt)
        {
            if (GrabbingEnemy == null) return;
            if (!IsRunning || !GrabbingEnemy.gameObject.activeSelf || GrabbingEnemy.Health.IsDead)
            {
                ReleaseGrab(false);
                return;
            }
            GrabStruggle = Mathf.Max(0f, GrabStruggle - .14f * dt);
            Player.FaceTravel(grabFacing);
            Vector3 holdPos = Player.transform.position + grabFacing * (.72f + StrugglePulse * .12f);
            holdPos.y = GrabbingEnemy.transform.position.y;
            GrabbingEnemy.transform.SetPositionAndRotation(holdPos, Quaternion.LookRotation(-grabFacing));
            if (Time.time >= nextBiteAt)
            {
                nextBiteAt = Time.time + .95f;
                Audio?.PlayZombieAttack(GrabbingEnemy);
                PlayerHealth.TakeDamage(GrabbingEnemy.ContactDamage, Health.HitRegion.UpperBody);
                if (!IsRunning) ReleaseGrab(false);
            }
        }

        private static Rect GrabButtonRect(float width, float height)
        {
            if (!Application.isMobilePlatform)
                return new Rect(width * .5f - 58f, height - 42f, 116f, 30f);
            float bw = Mathf.Min(210f, width - 48f);
            return new Rect((width - bw) * .5f, height - (height >= 520f ? 214f : 112f), bw, 44f);
        }

        private void DrawGrabPrompt(float width, float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect btn = GrabButtonRect(width, height);
            bool mobile = Application.isMobilePlatform;
            Rect panel = mobile ? new Rect(btn.x - 16f, btn.y - 54f, btn.width + 32f, btn.height + 66f)
                : new Rect(btn.x - 8f, btn.y - 34f, btn.width + 16f, btn.height + 42f);
            PrototypeGUI.HudFrame(panel, false);
            PrototypeGUI.Fill(new Rect(panel.x + 8f, panel.y + 1f, panel.width - 16f, 1.5f), HudPaint.Coral);
            PrototypeGUI.Label(new Rect(btn.x, panel.y + 5f, btn.width, 16f),
                "좀비에게 붙잡혔습니다!", mobile ? PrototypeGUI.SmallHeading : PrototypeGUI.ObjectiveTask);
            Rect bar = new Rect(btn.x, panel.y + (mobile ? 30f : 23f), btn.width, mobile ? 12f : 6f);
            HudPaint.Meter(bar, GrabStruggle, Color.Lerp(new Color(.95f, .42f, .24f), PrototypeGUI.Accent, GrabStruggle));
            float pulse = StrugglePulse * 3f;
            Rect animatedBtn = new Rect(btn.x - pulse, btn.y - pulse * .5f, btn.width + pulse * 2f, btn.height + pulse);
            PrototypeGUI.HudControl(animatedBtn, "뿌리치기 (연타)", true, "F / " + PrototypeGUI.SpaceKeyLabel);
        }

        private bool TryFindBiteRoute(out Vector3 victimStart, out Vector3 biterStart, out Vector3 direction)
        {
            // Prefer the player's view. Behind a corner, cut to a clear tracking shot.
            biteTrackingOffset = Vector3.zero;
            return FindStreetRun(false, out victimStart, out biterStart, out direction)
                || FindStreetRun(true, out victimStart, out biterStart, out direction);
        }

        private bool FindStreetRun(bool tracking, out Vector3 victimStart, out Vector3 biterStart, out Vector3 direction)
        {
            victimStart = biterStart = direction = default;
            Vector3 playerPosition = Player.transform.position;
            Vector3 viewer = ArenaCamera.transform.position;
            Vector3 eye = playerPosition + Vector3.up * .5f;
            Vector3 facing = Vector3.ProjectOnPlane(ArenaCamera.transform.forward, Vector3.up).normalized;
            if (facing == Vector3.zero) facing = Player.TravelFacing;
            // Search beyond the next block only when the nearby streets are obstructed.
            for (int ring = 0; ring < (tracking ? 11 : 5); ring++)
            {
                int distance = ring < 5 ? 25 - ring * 3 : 28 + (ring - 5) * 3;
                for (int angle = 0; angle < 12; angle++)
                {
                    int alternating = (angle + 1) / 2 * (angle % 2 == 0 ? -1 : 1);
                    Vector3 radial = Quaternion.AngleAxis(alternating * 30f, Vector3.up) * facing;
                    if (!TryActorFloor(playerPosition + radial * distance, false, out Vector3 end)) continue;
                    if (!tracking)
                    {
                        if (ArenaCover.Blocks(eye, end + Vector3.up * .4f)) continue;
                        Vector3 screen = ArenaCamera.WorldToViewportPoint(end + Vector3.up * .2f);
                        if (screen.z <= 0f || screen.x < .12f || screen.x > .88f || screen.y < .12f || screen.y > .88f) continue;
                    }
                    for (int lane = 0; lane < 8; lane++)
                    {
                        // Prefer a crossing route; also consider diagonals around street corners.
                        Vector3 along = Quaternion.AngleAxis(90f + lane * 45f, Vector3.up) * radial;
                        if (!TryActorFloor(end - along * 11.2f, false, out Vector3 biter)
                            || Vector3.ProjectOnPlane(biter - playerPosition, Vector3.up).sqrMagnitude
                                < BiteSpawnMinDistance * BiteSpawnMinDistance
                            || ArenaCover.Occupies(biter) || !Concealed(biter)
                            || !TryActorFloor(biter + along * 2.4f, false, out Vector3 victim)
                            || !Concealed(victim)
                            || !ArenaCover.CanTraverse(biter, victim) || !ArenaCover.CanTraverse(victim, end)) continue;
                        if (tracking)
                        {
                            Vector3 side = Vector3.Cross(Vector3.up, along) * 4.5f;
                            if (!ClearTrackingLane(biter, end, side))
                            {
                                side = -side;
                                if (!ClearTrackingLane(biter, end, side)) continue;
                            }
                            biteTrackingOffset = side + Vector3.up * .8f;
                        }
                        else
                        {
                            Vector3 reveal = Vector3.Lerp(biter, end, .70f);
                            if (ArenaCover.OccludesActor(viewer, reveal, ArenaCover.BodyRadius)
                                || ArenaCover.OccludesActor(viewer, reveal + along, ArenaCover.BodyRadius)) continue;
                        }
                        victimStart = victim;
                        biterStart = biter;
                        direction = along;
                        return true;
                    }
                }
            }
            return false;

            bool Concealed(Vector3 point) =>
                (tracking && Vector3.Dot(ArenaCamera.transform.forward, point - viewer) < -2f)
                || ArenaCover.OccludesActor(viewer, point, ArenaCover.BodyRadius);
        }

        private static bool ClearTrackingLane(Vector3 start, Vector3 end, Vector3 side)
        {
            return ArenaCover.CanTraverse(start, start + side)
                && ArenaCover.CanTraverse(start + side, end + side)
                && ArenaCover.CanTraverse(end, end + side)
                && ArenaCover.CanTraverse(start, end + side)
                && ArenaCover.CanTraverse(end, start + side);
        }

        private bool TryStartBiteVignette()
        {
            if (EnemyPrefab == null || Player.BodyVisual == null || !Player.BodyVisual.TryGetComponent(out MeshRenderer bodyRenderer)
                || !TryFindBiteRoute(out Vector3 victimStart, out Vector3 biterStart, out biteVignetteDir)) return false;
            Material mat = bodyRenderer.sharedMaterial;

            vignetteVictim = new GameObject("Vignette survivor", typeof(MeshFilter), typeof(MeshRenderer));
            vignetteVictim.transform.SetParent(transform, false);
            vignetteVictim.transform.SetPositionAndRotation(victimStart, Quaternion.LookRotation(biteVignetteDir));
            vignetteVictimMesh = vignetteVictim.GetComponent<MeshFilter>();
            vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
            vignetteVictim.GetComponent<MeshRenderer>().sharedMaterial = mat;
            vignetteVictimArms = new TravelerArms(vignetteVictim.transform, mat, dockWorker: true);
            vignetteVictimRig = new TravelerRig(vignetteVictim.transform, ArenaModels.DockWorker);
            var face = ArenaModels.AddTravelerFace(vignetteVictim.transform, mat, ArenaModels.DockWorker.Face, "Survivor face");
            vignetteVictimFace = face.sharedMaterial;
            vignetteVictimFaceTransform = face.transform;

            vignetteZombie = RentEnemy();
            vignetteZombie.Spawn(this, FastSettings != null ? FastSettings : Settings, biterStart, cinematic: true);
            vignetteZombie.transform.rotation = Quaternion.LookRotation(biteVignetteDir);
            vignetteZombiePhase = 0f;
            Player.SetSurprisedExpression(false);
            Player.SetPhonePose(PlayerController.PhonePoseMode.None);

            biteVignetteTriggered = true;
            biteVignetteActive = true;
            biteActorsRevealed = false;
            biteRevealViewpoint = ArenaCamera.transform.position;
            biteVignetteElapsed = 0f;
            biteVignetteStage = 0;
            timedDialogue.Begin(null);
            typedBiteStage = -1;
            UpdateBiteDialogue(0f);
            TraceEnemyArrival("vignette concealed entry", vignetteZombie);
            return true;
        }

        private void UpdateBiteVignette(float dt)
        {
            if (vignetteVictim == null || vignetteZombie == null)
            {
                FinishBiteVignette();
                return;
            }
            biteVignetteElapsed += dt;
            if (biteVignetteElapsed < BiteRunTime)
            {
                // Beat 1: Fleeing civilian sprints across the street with a fast zombie chasing.
                Vector3 victimTravel = MoveVignetteActor(vignetteVictim.transform, biteVignetteDir * (4f * dt));
                Vector3 victim = vignetteVictim.transform.position;
                var rig = vignetteVictimRig;
                vignetteVictimMesh.sharedMesh = rig.Advance(victim, victimTravel, vignetteVictim.transform.eulerAngles.y, true, false, dt);
                PoseVignetteFace(rig.RunTorso);
                float stride = Mathf.Sin(rig.Phase * Mathf.PI * 2f) * .28f;
                vignetteVictimArms.Pose(new Vector3(.27f, -.12f + stride * .42f, .16f + stride),
                    new Vector3(-.27f, -.12f - stride * .42f, .16f - stride), 0f, true,
                    torsoOffset: rig.RunTorso.position, torsoTurn: rig.RunTorso.rotation);

                Vector3 toVictim = Vector3.ProjectOnPlane(victim - vignetteZombie.transform.position, Vector3.up);
                Vector3 zDir = toVictim.sqrMagnitude > .01f ? toVictim.normalized : biteVignetteDir;
                float step = Mathf.Min(5.2f * dt, Mathf.Max(0f, toVictim.magnitude - BiteContactDistance));
                Vector3 zombieTravel = MoveVignetteActor(vignetteZombie.transform, zDir * step);
                vignetteZombie.transform.rotation = Quaternion.LookRotation(zDir);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombiePose(EnemySettings.EnemyKind.Runner, zombieTravel.magnitude, ref vignetteZombiePhase));

                Vector3 biter = vignetteZombie.transform.position;
                if (biteTrackingOffset != Vector3.zero)
                {
                    Vector3 center = (victim + biter) * .5f;
                    followCamera?.SetCinematicShot(center + biteTrackingOffset, center, snap: !biteActorsRevealed);
                    biteActorsRevealed = true;
                    return;
                }
                bool victimVisible = biteActorsRevealed || !ArenaCover.OccludesActor(biteRevealViewpoint, victim, ArenaCover.BodyRadius);
                if (!biteActorsRevealed && victimVisible && !ArenaCover.OccludesActor(biteRevealViewpoint, biter, ArenaCover.BodyRadius))
                {
                    biteActorsRevealed = true;
                    biteRevealTime = biteVignetteElapsed;
                    TraceEnemyArrival("vignette actors entering view", vignetteZombie);
                }
                if (victimVisible)
                {
                    Vector3 aim = (biteActorsRevealed ? (victim + biter) * .5f : victim) + Vector3.up * .18f;
                    float zoom = biteActorsRevealed
                        ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .72f, biteVignetteElapsed - biteRevealTime))
                        : 0f;
                    followCamera?.SetCinematicShot(biteRevealViewpoint, aim, fieldOfView: Mathf.Lerp(48f, 18f, zoom));
                }
                return;
            }
            if (biteVignetteElapsed < 4.4f)
            {
                // Beat 2: Zombie grabs and bites the civilian, who then collapses.
                bool cutToBite = biteVignetteStage < 1;
                if (cutToBite)
                {
                    biteVignetteStage = 1;
                    Audio?.PlayImpact(vignetteVictim.transform.position, melee: true);
                }
                Vector3 vPos = vignetteVictim.transform.position;
                Vector3 zPos = vPos - biteVignetteDir * BiteContactDistance;
                Vector3 approach = Vector3.ProjectOnPlane(zPos - vignetteZombie.transform.position, Vector3.up);
                MoveVignetteActor(vignetteZombie.transform, Vector3.ClampMagnitude(approach, 2.8f * dt));
                vignetteZombie.transform.rotation = Quaternion.LookRotation(biteVignetteDir);
                float biteCycle = Mathf.Repeat((biteVignetteElapsed - BiteRunTime) * 1.7f, 1f);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombieGrabPose(EnemySettings.EnemyKind.Runner, biteCycle));
                float shake = Mathf.Sin(biteVignetteElapsed * 30f) * 10f;
                if (biteVignetteElapsed < 3.86f)
                {
                    vignetteVictim.transform.rotation = Quaternion.LookRotation(-biteVignetteDir) * Quaternion.Euler(-12f, shake, shake * .5f);
                    vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
                    PoseVignetteFace(Pose.identity);
                    vignetteVictimArms.Pose(new Vector3(.16f, .20f + .06f * biteCycle, .47f),
                        new Vector3(-.18f, .11f, .38f + .06f * biteCycle), 0f, true);
                }
                else CollapseVignetteVictim(Mathf.InverseLerp(3.86f, 4.4f, biteVignetteElapsed));
                Vector3 center = (vPos + vignetteZombie.transform.position) * .5f;
                Vector3 side = Vector3.Cross(Vector3.up, biteVignetteDir);
                if (Vector3.Dot(side, ArenaCamera.transform.position - center) < 0f) side = -side;
                Vector3 aim = center - Vector3.up * .16f;
                Vector3 shot = ArenaCover.CameraPosition(aim, center + side * 3.85f + Vector3.up * .8f);
                if ((shot - aim).sqrMagnitude < 4f)
                    shot = ArenaCover.CameraPosition(aim, center - side * 3.85f + Vector3.up * .8f);
                followCamera?.SetCinematicShot(shot, aim, snap: cutToBite);
                return;
            }
            if (biteVignetteElapsed < 6.4f)
            {
                // Beat 3: Civilian stays collapsed on the street; biting zombie snaps toward player and roars ("캬악!") in close-up.
                bool cutToRoar = biteVignetteStage < 2;
                if (cutToRoar)
                {
                    biteVignetteStage = 2;
                    CollapseVignetteVictim(1f);
                    Audio?.PlayImpact(vignetteZombie.transform.position, melee: false);
                }
                Vector3 zPos = vignetteZombie.transform.position;
                Vector3 towardPlayer = Vector3.ProjectOnPlane(Player.transform.position - zPos, Vector3.up);
                Vector3 zForward = towardPlayer.sqrMagnitude > .01f ? towardPlayer.normalized : Vector3.back;
                vignetteZombie.transform.rotation = Quaternion.LookRotation(zForward);
                float roarPhase = Mathf.Clamp01((biteVignetteElapsed - 4.4f) / 1.4f);
                vignetteZombie.SetCinematicPose(ArenaModels.ZombieAttackPose(EnemySettings.EnemyKind.Runner, .28f + roarPhase * .22f));
                Vector3 zHead = zPos + Vector3.up * .48f;
                followCamera?.SetCinematicShot(zHead + zForward * 1.45f + Vector3.up * .06f, zHead, snap: cutToRoar);
                return;
            }
            if (biteVignetteElapsed < 8.1f)
            {
                // Beat 4: Silent close-up of the protagonist's surprised expression (no self-talk).
                bool cutToPlayer = biteVignetteStage < 3;
                if (cutToPlayer)
                {
                    biteVignetteStage = 3;
                    Vector3 toZombie = Vector3.ProjectOnPlane(vignetteZombie.transform.position - Player.transform.position, Vector3.up);
                    if (toZombie.sqrMagnitude > .01f) Player.FaceTravel(toZombie);
                    Player.SetSurprisedExpression(true);
                }
                Vector3 face = Player.transform.position + Vector3.up * .46f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.forward;
                followCamera?.SetCinematicShot(face + front * .95f + Vector3.up * .02f, face - Vector3.up * .02f, snap: cutToPlayer);
                return;
            }
            if (biteVignetteElapsed < 10.8f)
            {
                // Beat 5: Emergency SMS arrives on the smartphone showing the evacuation location.
                if (biteVignetteStage < 4)
                {
                    biteVignetteStage = 4;
                    Player.SetPhonePose(PlayerController.PhonePoseMode.LookAtScreen);
                    Audio?.PlaySwitchClick(Player.transform.position);
                }
                Vector3 face = Player.transform.position + Vector3.up * .40f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, front).normalized;
                followCamera?.SetCinematicShot(face + front * 1.05f + side * .28f + Vector3.up * .05f, face - Vector3.up * .08f);
                return;
            }
            FinishBiteVignette();
        }

        private static readonly (string speaker, string text)[] BiteLines =
        {
            ("생존자", "살려주세요!! 제발 누가 좀 도와줘요—!"),
            ("생존자", "으아악!! 놔— 물렸어…!"),
            ("좀비", "캬악—!!"),
            default,
            ("긴급 재난문자 · 탈출 위치", "[대피 안내] 생존자 확인. 구조 지점으로 이동하십시오. 가까이서 확인한 장소만 지도에 표시됩니다.")
        };

        private void UpdateBiteDialogue(float dt)
        {
            if (typedBiteStage != biteVignetteStage)
            {
                typedBiteStage = biteVignetteStage;
                biteDialogue.Begin(BiteLines[typedBiteStage].text);
            }
            // Leave time to read the evacuation message before the cinematic ends.
            biteDialogue.Advance(biteVignetteStage == 4 ? dt * 1.7f : dt);
        }

        private void DrawBiteVignetteOverlay(float width, float height)
        {
            if (biteVignetteStage == 4 && Event.current.type == EventType.Repaint)
            {
                const float pillW = 240f;
                HudPaint.DialoguePanel(new Rect((width - pillW) * .5f, 40f, pillW, 28f));
                PrototypeGUI.Label(new Rect((width - pillW) * .5f + 12f, 44f, pillW - 24f, 20f), "긴급 재난문자 수신 · 대사관 구조팀", PrototypeGUI.Caption);
            }
            if (typedBiteStage == biteVignetteStage && biteVignetteStage != 3)
                DrawDialogueBox(width, height, BiteLines[biteVignetteStage].speaker, biteDialogue.Visible, showControls: false);
            if (PrototypeGUI.Button(new Rect(width - 82f, 40f, 66f, 24f), "건너뛰기", compact: true))
                FinishBiteVignette();
        }

        private void FinishBiteVignette()
        {
            if (!biteVignetteActive) return;
            if (vignetteVictim != null && biteVignetteStage < 2)
                CollapseVignetteVictim(1f);
            EnemyController biter = vignetteZombie;
            vignetteZombie = null;
            CleanupBiteVignette(destroyVictim: false);
            biteVignetteCompleted = true;
            followCamera?.ClearCinematicShot();
            if (Player != null)
            {
                Player.SetSurprisedExpression(false);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
            }
            if (biter != null && IsRunning && Player != null)
            {
                spawnCount++;
                biter.ContinueVignetteChase(Player.transform.position, vignetteZombiePhase);
                TraceEnemyArrival("vignette handoff", biter);
            }
            else if (biter != null) biter.gameObject.SetActive(false);
            nextSpawn = 1.2f;
        }

        private Vector3 MoveVignetteActor(Transform actor, Vector3 displacement)
        {
            Vector3 from = actor.position;
            Vector3 to = ArenaCover.Move(from, displacement, GroundBounds, null);
            FollowStreet(from, ref to);
            actor.position = to;
            return Vector3.ProjectOnPlane(to - from, Vector3.up);
        }

        private void CollapseVignetteVictim(float progress)
        {
            if (!vignetteVictimFalling)
            {
                vignetteVictimFalling = true;
                vignetteFallStart = vignetteVictim.transform.position;
                vignetteFallRotation = vignetteVictim.transform.rotation;
            }
            Vector3 groundPose = vignetteFallStart + Vector3.down * .84f;
            Quaternion lying = Quaternion.LookRotation(biteVignetteDir) * Quaternion.Euler(88f, 0f, 12f);
            float t = Mathf.SmoothStep(0f, 1f, progress);
            vignetteVictim.transform.SetPositionAndRotation(Vector3.Lerp(vignetteFallStart, groundPose, t),
                Quaternion.Slerp(vignetteFallRotation, lying, t));
            vignetteVictimMesh.sharedMesh = ArenaModels.DockWorker.Idle;
            PoseVignetteFace(Pose.identity);
            vignetteVictimArms.Pose(Vector3.Lerp(new Vector3(.16f, .20f, .47f), new Vector3(.41f, -.22f, .07f), t),
                Vector3.Lerp(new Vector3(-.18f, .11f, .38f), new Vector3(-.35f, -.08f, .10f), t), 0f, true);
        }

        private void PoseVignetteFace(Pose torso)
        {
            Vector3 hip = TravelerRig.Pivot;
            vignetteVictimFaceTransform.SetLocalPositionAndRotation(hip + torso.position - torso.rotation * hip, torso.rotation);
        }

        private void CleanupBiteVignette(bool destroyVictim)
        {
            biteVignetteActive = false;
            biteVignetteElapsed = 0f;
            biteVignetteStage = 0;
            if (destroyVictim)
            {
                if (vignetteVictim != null) Destroy(vignetteVictim);
                vignetteVictim = null;
                vignetteVictimMesh = null;
                vignetteVictimArms?.Dispose();
                vignetteVictimArms = null;
                vignetteVictimRig?.Dispose();
                vignetteVictimRig = null;
                if (vignetteVictimFace != null) Destroy(vignetteVictimFace);
                vignetteVictimFace = null;
                vignetteVictimFaceTransform = null;
                vignetteVictimFalling = false;
            }
            if (vignetteZombie != null) vignetteZombie.gameObject.SetActive(false);
            vignetteZombie = null;
        }

        private bool IntroLineReady => introStep == 0 ? !seatedLineRead && roomScan >= 1.90f
            : (introStep != 1 || district.TvIsOn)
            && (introStep != 3 || Player.HasAnsweredPhone);

        private void AdvanceIntroStep()
        {
            if (introStep == 0 && !seatedLineRead)
            {
                if (!introLineStarted)
                {
                    introStepElapsed = SeatTime;
                    return;
                }
                if (openingDialogue.Complete()) return;
                seatedLineRead = true;
                introLineStarted = false;
                return;
            }
            if (introStep != 0 && (!introLineStarted || openingDialogue.Complete())) return;
            introLineStarted = false;
            introStep++;
            introStepElapsed = 0f;
            if (introStep >= IntroLines.Length)
            {
                SkipIntro();
                return;
            }
            ApplyIntroBeatChoreography();
        }

        private void ApplyIntroBeatChoreography()
        {
            if (district == null || Player == null) return;
            if (introStep == 0)
            {
                // Start asleep in bed with TV turned OFF.
                roomScan = 0f;
                seatedLineRead = false;
                windowLookStart = -1f;
                introWakeTriggered = introYawnTriggered = introYawnFinished = false;
                district.SetTvOn(false);
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.BeginWakeUp();
                Player.SetFaceExpression(ArenaModels.FaceExpression.Sleeping);
            }
            else if (introStep == 1)
            {
                // Turn the TV ON after stretching and watch the breaking news broadcast.
                if (Player.IsResting) Player.FinishWakeUp();
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                Player.ReachForIntroTv(district.Remote);
            }
            else if (introStep == 2)
            {
                if (district.TvIsOn) Audio.PlaySwitchClick(district.TvButtonTarget);
                district.SetTvOn(false);
                if (Player.IsResting) Player.TryStandUp();
                Player.FaceTravel(Vector3.back);
                district.ReturnRemote();
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Player.SetPhonePose(PlayerController.PhonePoseMode.None);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Surprised);
            }
            else if (introStep == 3)
            {
                if (Player.IsResting) Player.TryStandUp();
                Player.SetCinematicArmMode(PlayerController.CinematicArmMode.None);
                Audio.PlayPhoneRing(district.SuitePhone.position);
                Player.AnswerDeskPhone(district.SuitePhone);
                Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
            }
            else if (introStep == 4)
            {
                // Keep the same grip through the traveler's reply.
                Player.SetFaceExpression(ArenaModels.FaceExpression.Surprised);
                Audio.PlaySwitchClick(Player.transform.position);
            }
            UpdateIntroCamera();
        }

        private void UpdateIntroBeat()
        {
            if (district == null || Player == null) return;
            if (introStep == 1)
                Player.UpdateRemote(district.Remote, district.TvScreenCenter, introStepElapsed);
            if (introStep == 1 && introStepElapsed >= PlayerController.TvPressTime
                && introStepElapsed - Time.deltaTime < PlayerController.TvPressTime)
            {
                district.SetTvOn(true);
                Audio.PlaySwitchClick(district.TvButtonTarget);
            }
            if (introStep == 0)
            {
                if (!introWakeTriggered && introStepElapsed >= WakeDelay)
                {
                    introWakeTriggered = true;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                }
                if (introWakeTriggered && Player.IsWakingUp) Player.UpdateWakeUp(introStepElapsed - WakeDelay, roomScan);
                if (introWakeTriggered && !introYawnTriggered && !Player.IsResting)
                {
                    if (windowLookStart < 0f) windowLookStart = introStepElapsed;
                    Player.FaceTravel(Vector3.forward);
                    if (introStepElapsed - windowLookStart < .68f) return;
                    introYawnTriggered = true;
                    introYawnStart = introStepElapsed;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Yawning);
                    Player.SetCinematicArmMode(PlayerController.CinematicArmMode.YawnAndStretch);
                }
                if (introYawnTriggered && !introYawnFinished && introStepElapsed - introYawnStart >= 1.65f)
                {
                    introYawnFinished = true;
                    Player.SetFaceExpression(ArenaModels.FaceExpression.Normal);
                }
            }
        }

        private void UpdateIntroCamera()
        {
            if (followCamera == null || district == null || Player == null) return;
            if (introStep == 0)
            {
                Vector3 p = Player.transform.position;
                float seated = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.65f, 3.4f, introStepElapsed));
                float stand = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.24f, 5.47f, introStepElapsed));
                // Keep the seated shot inside the room as the player steps towards the camera.
                Vector3 edge = district.StartingBed?.EdgePosition ?? p;
                Vector3 bedside = Vector3.Lerp(p + new Vector3(1.85f, 1.38f, -1.44f),
                    edge + new Vector3(2.50f, .55f, -.62f), seated);
                Vector3 closeWake = Vector3.Lerp(bedside, p + new Vector3(1.55f, .96f, -2.05f), stand);
                Vector3 aim = Vector3.Lerp(Vector3.down * .14f, new Vector3(.25f, -.44f, 0f), seated);
                Vector3 focus = p + Vector3.Lerp(aim, Vector3.up * .26f, stand);
                followCamera.SetCinematicShot(closeWake, focus, snap: introStepElapsed == 0f,
                    fieldOfView: 55f + 4f * stand);
            }
            else if (introStep == 1)
            {
                Vector3 tv = district.TvScreenCenter;
                Vector3 p = Player.transform.position;
                if (introStepElapsed >= PlayerController.TvPressTime)
                {
                    followCamera.SetCinematicShot(tv + new Vector3(0f, .10f, 2.35f), tv, snap: true);
                    return;
                }
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .99f, introStepElapsed));
                Vector3 nearPlayer = p + Vector3.Lerp(new Vector3(1.55f, .96f, -2.05f),
                    new Vector3(-1.21f, .88f, -1.56f), close);
                Vector3 focus = p + Vector3.Lerp(Vector3.up * .26f, new Vector3(-.28f, .012f, -.21f), close);
                followCamera.SetCinematicShot(nearPlayer, focus, fieldOfView: Mathf.Lerp(59f, 48f, close));
            }
            else if (introStep == 2)
            {
                Vector3 face = Player.transform.position + Vector3.up * .49f;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.back;
                float zoom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .55f, introStepElapsed));
                float distance = Mathf.Lerp(1.28f, .92f, zoom);
                followCamera.SetCinematicShot(face + front * distance + Vector3.up * .03f, face - Vector3.up * .03f,
                    snap: introStepElapsed == 0f);
            }
            else if (introStep == 3)
            {
                Vector3 p = Player.transform.position;
                Vector3 desk = district.SuitePhone.position;
                float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.55f, 2.7f, introStepElapsed));
                Vector3 eye = Vector3.Lerp(desk + new Vector3(.20f, .89f, -1.44f), p + new Vector3(1.18f, .42f, -.81f), lift);
                followCamera.SetCinematicShot(eye, Vector3.Lerp(desk + new Vector3(-.22f, .14f, .10f),
                    p + new Vector3(.08f, .32f, -.06f), lift), snap: introStepElapsed == 0f);
            }
            else if (introStep == 4)
            {
                Vector3 p = Player.transform.position;
                Vector3 front = Player.TravelFacing.sqrMagnitude > .01f ? Player.TravelFacing.normalized : Vector3.back;
                Vector3 right = Vector3.Cross(Vector3.up, front);
                followCamera.SetCinematicShot(p + front * 1.05f + right * .58f + Vector3.up * .49f,
                    p + right * .06f + Vector3.up * .35f);
            }
        }

        private void DrawIntroOverlay(float width, float height)
        {
            var beat = IntroLines[introStep];
            if (!introLineStarted)
            {
                if (PrototypeGUI.Button(new Rect(width - 82f, 16f, 66f, 24f), "건너뛰기", compact: true))
                    SkipIntro();
                return;
            }
            DrawDialogueBox(width, height, beat.speaker, openingDialogue.Visible, showControls: true);
        }

        private void DrawStructureHealthBars()
        {
            if (district == null || ArenaCamera == null) return;
            foreach (var door in district.BuildingDoors)
                if (door.IsClosed && !door.IsBroken && door.Health < ArenaDistrict.BuildingDoor.MaxHealth)
                    DrawWorldBar(door.Target + Vector3.up * .95f, door.Health / (float)ArenaDistrict.BuildingDoor.MaxHealth, new Color(.98f, .72f, .28f));
            foreach (var prop in district.MovableProps)
                if (!prop.IsBroken && prop.Health < prop.MaxHealth)
                    DrawWorldBar(prop.Target + Vector3.up * .85f, prop.Health / (float)prop.MaxHealth, new Color(.98f, .72f, .28f));
            foreach (var gen in district.PowerGenerators)
                if (gen.IsRunning)
                    DrawWorldBar(gen.Target + Vector3.up * .85f, gen.Health / (float)ArenaDistrict.PowerGenerator.MaxHealth, PrototypeGUI.Accent);
        }

        private void DrawWorldBar(Vector3 worldPoint, float fraction, Color fill)
        {
            Vector3 screen = ArenaCamera.WorldToScreenPoint(worldPoint);
            if (screen.z <= 0f) return;
            Vector2 point = PrototypeGUI.FromScreen(screen);
            if (point.x < 0f || point.x > PrototypeGUI.Width || point.y < 0f || point.y > PrototypeGUI.Height) return;
            if (ArenaCover.Blocks(ArenaCamera.transform.position, worldPoint)) return;
            const float w = 34f;
            const float h = 5f;
            var bar = new Rect(point.x - w * .5f, point.y - h, w, h);
            HudPaint.Meter(bar, fraction, fill);
        }

        private static bool DialoguePressed(Rect rect)
        {
            var mouse = Mouse.current;
            if (Application.isMobilePlatform || mouse == null)
                return GUI.Button(rect, GUIContent.none, GUIStyle.none);
            // IMGUI can draw several passes per frame. Read the PC press only once.
            return Event.current.type == EventType.Repaint && mouse.leftButton.wasPressedThisFrame
                && rect.Contains(PrototypeGUI.FromScreen(mouse.position.ReadValue()));
        }

        private void DrawDialogueBox(float width, float height, string speaker, string line, bool showControls)
        {
            float boxWidth = Mathf.Min(width - 28f, showControls ? 440f : 380f);
            float boxHeight = showControls ? 112f : 66f;
            float left = (width - boxWidth) * .5f;
            float bottom = showControls || biteVignetteActive ? height - 20f
                : height - (Application.isMobilePlatform ? 198f : 75f);
            float top = bottom - boxHeight;
            Rect boxRect = new Rect(left, top, boxWidth, boxHeight);
            float footerTop = boxRect.yMax - 30f;
            HudPaint.DialoguePanel(boxRect, showControls ? footerTop : null);
            var nameRect = new Rect(left + 14f, top + 7f, boxWidth - 28f, 16f);
            PrototypeGUI.Label(nameRect, string.IsNullOrEmpty(speaker) ? "나레이션" : speaker, PrototypeGUI.DialogueSpeaker);
            openingText ??= new GUIStyle(PrototypeGUI.Caption)
            {
                wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = Color.white }
            };
            float textBottom = (showControls ? footerTop : boxRect.yMax) - 7f;
            PrototypeGUI.Label(Rect.MinMaxRect(nameRect.xMin, nameRect.yMax + 2f, nameRect.xMax, textBottom),
                line, WaitingForQuakeReaction ? PrototypeGUI.Heading : openingText);
            if (!showControls) return;
            var skip = new Rect(boxRect.xMax - 74f, footerTop + 4f, 62f, 22f);
            PrototypeGUI.Label(new Rect(left + 16f, footerTop, boxWidth - 96f, boxRect.yMax - footerTop),
                openingDialogue.Typing ? "클릭 · Enter / Space로 전체 보기" : "대사창 클릭 · Enter / Space로 계속",
                PrototypeGUI.DialogueHint);
            if (!WaitingForQuakeReaction)
            {
                PrototypeGUI.ControlFrame(skip, skip.Contains(Event.current.mousePosition));
                PrototypeGUI.Label(skip, "건너뛰기", PrototypeGUI.DialogueSkip);
                if (DialoguePressed(skip))
                {
                    if (IsLobbyScenePlaying) lobbyStage = LobbyStage.Closing;
                    else SkipIntro();
                    return;
                }
            }
            if (!DialoguePressed(boxRect)) return;
            if (WaitingForQuakeReaction) ContinueAfterQuake();
            else if (IsLobbyScenePlaying) AdvanceLobbyLine();
            else AdvanceIntroStep();
        }

        private void DrawObjective()
        {
            Rect panel = PrototypeGUI.ObjectivePanel;
            HudPaint.GuidancePanel(panel);
            PrototypeGUI.Label(new Rect(panel.x + 8f, panel.y + 4f, 44f, 12f), "현재 목표", PrototypeGUI.ObjectiveTitle);
            var context = new Rect(panel.x + 64f, panel.y + 4f, panel.width - 72f, 12f);
            var task = new Rect(panel.x + 8f, panel.y + 16f, panel.width - 16f, 16f);
            Vector3 position = Player.transform.position;
            int floor = !leftStartingHotel && CurrentTheme == ArenaDistrict.Theme.SeasidePromenade
                ? district.HotelFloorAt(position) : 0;
            if (floor > 0)
            {
                if (shownHotelFloor != floor)
                {
                    shownHotelFloor = floor;
                    hotelLocation = floor == 1 ? "호텔 1층 로비" : $"호텔 {floor}층";
                }
                PrototypeGUI.Label(context, hotelLocation, PrototypeGUI.ObjectiveContext);
                PrototypeGUI.Label(task, floor == 1 ? "출입구로 나가기" : "계단으로 로비 내려가기", PrototypeGUI.ObjectiveTask);
                return;
            }

            if (CurrentTheme == ArenaDistrict.Theme.SeasidePromenade && !biteVignetteCompleted)
            {
                PrototypeGUI.Label(context, "해안 산책로", PrototypeGUI.ObjectiveContext);
                PrototypeGUI.ObjectiveLabel(task, "주변에 사람이 있는지 살펴보기");
                return;
            }
            if (PowerOn && position.y >= 4.5f && CurrentTheme != ArenaDistrict.Theme.BotanicalGarden)
            {
                int distance = Mathf.CeilToInt(Vector3.ProjectOnPlane(RescuePoint - position, Vector3.up).magnitude);
                PrototypeGUI.Label(context, $"신호 {distance}m", PrototypeGUI.ObjectiveContext);
            }
            else PrototypeGUI.Label(context, objectiveTimer, PrototypeGUI.ObjectiveContext);
            if (CurrentTheme == ArenaDistrict.Theme.BotanicalGarden)
                DrawRescueObjective(task);
            else
                PrototypeGUI.ObjectiveLabel(task, CurrentTheme == ArenaDistrict.Theme.HarborMarket
                    ? "항구 시장에서 생존하기" : "해안 산책로에서 생존하기");

            string tower = district.TowerFloorLabel(position);
            if (tower != null)
            {
                var location = Application.isMobilePlatform
                    ? new Rect(panel.center.x - 27f, panel.yMin - 20f, 54f, 18f)
                    : new Rect(panel.xMin - 58f, panel.y, 54f, 18f);
                PrototypeGUI.HudFrame(location, false);
                PrototypeGUI.Label(location, tower, PrototypeGUI.Clock);
            }
        }

        private void DrawRescueObjective(Rect task)
        {
            Vector3 offset = RescuePoint - Player.transform.position;
            Vector3 flatOffset = Vector3.ProjectOnPlane(offset, Vector3.up);
            int distance = Mathf.CeilToInt(flatOffset.magnitude);
            bool atDock = IsAtRescuePoint(offset);
            Vector3 forward = Vector3.ProjectOnPlane(ArenaCamera.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(forward, flatOffset, Vector3.up);
            string direction = atDock ? "현재 위치" : Mathf.Abs(angle) < 35f ? "앞"
                : Mathf.Abs(angle) > 145f ? "뒤" : angle > 0f ? "오른쪽" : "왼쪽";
            if (distance != shownRescueDistance || direction != shownRescueDirection)
            {
                shownRescueDistance = distance;
                shownRescueDirection = direction;
                rescueHudText = atDock ? "구조 부두 도착" : $"구조 부두 · {direction} {distance}m";
            }
            var center = new Vector2(task.x + 6f, task.center.y);
            if (!atDock) task.xMin += 16f;
            PrototypeGUI.ObjectiveLabel(task, rescueHudText);
            if (atDock) return;

            // Map camera-relative forward to screen up, including targets behind the camera.
            float radians = angle * Mathf.Deg2Rad;
            var axis = new Vector2(Mathf.Sin(radians), -Mathf.Cos(radians));
            var wing = new Vector2(-axis.y, axis.x) * 3.5f;
            Vector2 tip = center + axis * 6f;
            Vector2 basePoint = tip - axis * 4.5f;
            PrototypeGUI.Segment(center - axis * 5f, tip, PrototypeGUI.Accent, 1.7f);
            PrototypeGUI.Segment(tip, basePoint + wing, PrototypeGUI.Accent, 1.7f);
            PrototypeGUI.Segment(tip, basePoint - wing, PrototypeGUI.Accent, 1.7f);
        }

        private Rect SettingsPanel(float width, float height)
        {
            float panelHeight = 171f;
            if (State == SessionState.Playing) panelHeight += 20f;
            if (Vision.HasFlashlight) panelHeight += 66f;
            if (cameraMenuOpen) panelHeight += CameraMenuHeight;
            return new Rect((width - 280f) * .5f, (height - panelHeight) * .5f, 280f, panelHeight);
        }

        private static (Rect slider, Rect mute) SettingsAudioButtons(Rect panel)
        {
            float left = panel.x + 12f;
            float y = panel.yMax - 98f;
            return (new Rect(left, y, 211f, 38f), new Rect(left + 218f, y, 38f, 38f));
        }

        private static Rect CameraMenuButton(Rect panel) => new Rect(panel.x + 12f, panel.y + 37f, 256f, 32f);

        private static Rect CameraMenuOption(Rect panel, int option) => new Rect(panel.x + 12f, panel.y + 73f + option * 29f, 256f, 26f);

        private static string CameraLabel(FollowCamera.CameraMode mode) => mode switch
        {
            FollowCamera.CameraMode.FollowFacing => "3인칭 · 방향 추적",
            FollowCamera.CameraMode.FirstPerson => "1인칭",
            FollowCamera.CameraMode.Overview => "위에서 보기 · 24도",
            _ => "3인칭 · 자유 회전"
        };

        private void DrawSettings(float width, float height)
        {
            Rect panel = SettingsPanel(width, height);
            float left = panel.x + 12f;
            float top = panel.y;
            PrototypeGUI.Panel(panel, true);
            PrototypeGUI.Label(new Rect(left, top + 8, 256, 25), "설정", PrototypeGUI.Heading);
            if (followCamera != null)
            {
                Rect cameraButton = CameraMenuButton(panel);
                PrototypeGUI.Choice(cameraButton, "카메라 · " + CameraLabel(followCamera.Mode), true);
                Vector2 arrow = new Vector2(cameraButton.xMax - 15f, cameraButton.center.y);
                float tip = cameraMenuOpen ? -2f : 2f;
                PrototypeGUI.Segment(arrow + new Vector2(-4f, -tip), arrow + Vector2.up * tip, PrototypeGUI.Accent);
                PrototypeGUI.Segment(arrow + Vector2.up * tip, arrow + new Vector2(4f, -tip), PrototypeGUI.Accent);
                if (cameraMenuOpen)
                    for (int i = 0; i < CameraModes.Length; i++)
                        PrototypeGUI.Choice(CameraMenuOption(panel, i), CameraLabel(CameraModes[i]), followCamera.Mode == CameraModes[i]);
            }
            var buttons = SettingsAudioButtons(panel);
            if (State == SessionState.Playing)
                PrototypeGUI.Label(new Rect(left + 4, top + 73 + (cameraMenuOpen ? CameraMenuHeight : 0f), 248, 17),
                    $"활동 중인 좀비 {ActiveCount}마리 · 처치 {Kills}마리", PrototypeGUI.Caption);
            if (Vision.HasFlashlight)
            {
                if (PrototypeGUI.Button(new Rect(left, buttons.slider.y - 66f, 256f, 28f), "손전등 위치 · " + FlashlightMountLabel(Vision.Mount)))
                    Vision.CycleFlashlightMount();
                if (PrototypeGUI.Button(new Rect(left, buttons.slider.y - 33f, 256f, 28f), "손전등 세기 · " + FlashlightStrengthLabel(Vision.Strength)))
                    Vision.CycleFlashlightStrength();
            }
            DrawVolumeControls(buttons.slider, buttons.mute);
            if (PrototypeGUI.Button(new Rect(left + 42, panel.yMax - 44, 172, 34), State == SessionState.Playing ? "계속하기" : "돌아가기", shortcut: PrototypeGUI.EscapeKeyLabel))
                CloseSettings();
        }

        private void DrawVolumeControls(Rect slider, Rect mute)
        {
            PrototypeGUI.ControlFrame(slider, false);
            PrototypeGUI.Label(new Rect(slider.x + 8f, slider.y + 1f, slider.width - 16f, 17f), $"전체 음량 {Audio.MasterVolume}%", PrototypeGUI.Caption);
            var track = new Rect(slider.x + 8f, slider.y + 26f, slider.width - 16f, 3f);
            PrototypeGUI.Fill(track, HealthTrack);
            float filled = track.width * Audio.MasterVolume / 100f;
            Color indicator = Audio.Muted ? Color.gray : PrototypeGUI.Accent;
            PrototypeGUI.Fill(new Rect(track.x, track.y, filled, track.height), indicator);
            PrototypeGUI.Fill(new Rect(track.x + filled - 3f, track.y - 3f, 6f, 9f), indicator);

            PrototypeGUI.ControlFrame(mute, !Audio.Muted);
            if (Event.current.type != EventType.Repaint) return;
            Vector2 center = mute.center;
            PrototypeGUI.Fill(new Rect(center.x - 10f, center.y - 3f, 4f, 6f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-6f, -3f), center + new Vector2(-1f, -7f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-6f, 3f), center + new Vector2(-1f, 7f), indicator);
            PrototypeGUI.Segment(center + new Vector2(-1f, -7f), center + new Vector2(-1f, 7f), indicator);
            if (Audio.Muted)
            {
                PrototypeGUI.Segment(center + new Vector2(3f, -3f), center + new Vector2(9f, 3f), indicator);
                PrototypeGUI.Segment(center + new Vector2(3f, 3f), center + new Vector2(9f, -3f), indicator);
                return;
            }
            PrototypeGUI.Segment(center + new Vector2(3f, -4f), center + new Vector2(6f, 0f), indicator);
            PrototypeGUI.Segment(center + new Vector2(6f, 0f), center + new Vector2(3f, 4f), indicator);
            PrototypeGUI.Segment(center + new Vector2(6f, -7f), center + new Vector2(11f, 0f), indicator);
            PrototypeGUI.Segment(center + new Vector2(11f, 0f), center + new Vector2(6f, 7f), indicator);
        }
    }
}

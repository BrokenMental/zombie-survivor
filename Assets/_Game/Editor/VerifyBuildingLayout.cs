using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ZombieSurvivor.Editor
{
    [InitializeOnLoad]
    public static class VerifyBuildingLayout
    {
        private const string Pending = "ZombieSurvivor.VerifyBuildingLayout";
        private const string PendingCamera = "ZombieSurvivor.VerifyCameraRotation";
        private const string PendingStreet = "ZombieSurvivor.VerifyResortStreet";
        private const string PendingPhone = "ZombieSurvivor.VerifyIntroPhone";
        private const string PendingMotion = "ZombieSurvivor.VerifyMotionAudit";
        private const string PendingDistricts = "ZombieSurvivor.VerifyDistrictsAudit";
        private const string PendingObstacles = "ZombieSurvivor.VerifyObstacleAudit";
        private const string PendingArrival = "ZombieSurvivor.VerifyArrivalAudit";
        private const string PendingFacesAndLighting = "ZombieSurvivor.VerifyFacesAndLighting";

        static VerifyBuildingLayout()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                bool layout = SessionState.GetBool(Pending, false);
                bool camera = SessionState.GetBool(PendingCamera, false);
                bool street = SessionState.GetBool(PendingStreet, false);
                bool phone = SessionState.GetBool(PendingPhone, false);
                bool motion = SessionState.GetBool(PendingMotion, false);
                bool districts = SessionState.GetBool(PendingDistricts, false);
                bool obstacles = SessionState.GetBool(PendingObstacles, false);
                bool arrival = SessionState.GetBool(PendingArrival, false);
                bool facesAndLighting = SessionState.GetBool(PendingFacesAndLighting, false);
                if (!layout && !camera && !street && !phone && !motion && !districts && !obstacles && !arrival && !facesAndLighting) return;
                AudioListener.pause = true;
                SessionState.EraseBool(PendingCamera);
                SessionState.EraseBool(Pending);
                SessionState.EraseBool(PendingStreet);
                SessionState.EraseBool(PendingPhone);
                SessionState.EraseBool(PendingMotion);
                SessionState.EraseBool(PendingDistricts);
                SessionState.EraseBool(PendingObstacles);
                SessionState.EraseBool(PendingArrival);
                SessionState.EraseBool(PendingFacesAndLighting);
                double deadline = EditorApplication.timeSinceStartup + (camera ? 240 : layout ? 150 : 90);
                EditorApplication.update += () =>
                {
                    if (EditorApplication.timeSinceStartup > deadline) EditorApplication.Exit(2);
                };
                if (districts)
                    new GameObject("Districts audit verification").AddComponent<DistrictsAuditProbe>();
                else if (motion)
                    new GameObject("Motion audit verification").AddComponent<MotionAuditProbe>();
                else if (phone)
                    new GameObject("Intro phone verification").AddComponent<IntroPhoneProbe>();
                else if (street)
                    new GameObject("Resort street verification").AddComponent<ResortStreetProbe>();
                else
                {
                    var probe = new GameObject("Building layout verification").AddComponent<BuildingLayoutProbe>();
                    probe.ObstaclesOnly = obstacles;
                    probe.CameraOnly = camera;
                    probe.ArrivalOnly = arrival;
                    probe.FacesAndLightingOnly = facesAndLighting;
                }
            };
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunCameraRotation()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingCamera, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunResortStreet()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingStreet, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunIntroPhone()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingPhone, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunMotionAudit()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingMotion, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunDistrictsAudit()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingDistricts, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunObstacleAudit()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingObstacles, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunArrivalAudit()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingArrival, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFacesAndLighting()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingFacesAndLighting, true);
            EditorApplication.EnterPlaymode();
        }
    }

    [DefaultExecutionOrder(1000)]
    public sealed class BuildingLayoutProbe : MonoBehaviour
    {
        internal bool CameraOnly { get; set; }
        internal bool ObstaclesOnly { get; set; }
        internal bool ArrivalOnly { get; set; }
        internal bool FacesAndLightingOnly { get; set; }
        private bool failed;
        private int cover;
        private Keyboard keyboard;
        private PlayerController player;

        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;

        private void ObserveLog(string message, string stack, LogType type)
        {
            // Batch startup can hit the Unity Editor search index before a database is available.
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")
                && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            var district = FindAnyObjectByType<ArenaDistrict>();
            player = session.Player;
            cover = 1 << LayerMask.NameToLayer("ArenaCover");
            session.StartNewEscape();
            yield return null;
            Check(player.IsResting, "opening starts on the hotel bed");
            session.SkipIntro();
            yield return new WaitForSeconds(1f);
            if (CameraOnly)
            {
                yield return VerifyCameraRotation(session);
                Debug.Log(failed ? "Camera rotation failed" : "Camera rotation passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }
            if (FacesAndLightingOnly)
            {
                yield return VerifyFacesAndLighting(session);
                Debug.Log(failed ? "Faces and lighting verification failed" : "Faces and lighting verification passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }
            if (ArrivalOnly)
            {
                yield return VerifyArrival(session);
                Debug.Log(failed ? "Arrival verification failed" : "Arrival verification passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }
            if (ObstaclesOnly)
            {
                yield return VerifyObstacleActions(session, district);
                Debug.Log(failed ? "Obstacle verification failed" : "Obstacle verification passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }

            if (System.Environment.GetEnvironmentVariable("SURVIVOR_STAIR_ORBIT") == "1")
            {
                var flights = district.VerticalAccesses.Where(a => a.IsExteriorStair)
                    .GroupBy(a => Mathf.Sign(a.TopPoint.z - a.BottomPoint.z))
                    .Select(g => g.OrderByDescending(a => a.BottomPoint.sqrMagnitude).First()).ToArray();
                Check(flights.Length == 2, "both directions of exterior stairs are tested");
                foreach (var flight in flights)
                    yield return VerifyExteriorStairs(flight, true);
                Debug.Log(failed ? "Stair orbit failed" : "Stair orbit passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }

            var lobby = GameObject.Find("Seaview Resort - Floor 1");
            Vector3 hotel = lobby.transform.position;
            Vector3 hotelSize = lobby.GetComponent<BoxCollider>().size;
            var suite = GameObject.Find("Seaview Resort - Floor 5");
            Check(player.transform.position.y > suite.transform.position.y, "opening ends on the fifth floor");
            var hotelStairs = district.VerticalAccesses.Where(access =>
                access.Kind == ArenaDistrict.VerticalAccessKind.Stairs &&
                Mathf.Abs(access.BottomPoint.x - hotel.x) < hotelSize.x * .5f &&
                Mathf.Abs(access.BottomPoint.z - hotel.z) < hotelSize.z * .5f).OrderBy(access => access.BottomPoint.y).ToArray();
            Check(hotelStairs.Length == 4, "four flights connect the hotel floors");
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            player.transform.position = suite.transform.position + new Vector3(-3.5f, 1.025f, 4.2f);
            follow.SnapToTarget();
            yield return null;
            Check(!suite.GetComponent<Renderer>().forceRenderingOff &&
                GameObject.Find("Starting house roof").GetComponent<Renderer>().forceRenderingOff,
                "hotel overview reveals the occupied floor");
            SavePortrait(follow.GetComponent<Camera>(), "hotel-suite");

            // Verify desk chair faces inward toward the desk.
            var deskObj = GameObject.Find("House desk");
            var chairObj = GameObject.Find("House chair");
            Check(deskObj != null && chairObj != null
                && Vector3.Dot(chairObj.transform.forward, (deskObj.transform.position - chairObj.transform.position).normalized) > .9f,
                "desk chair faces inward toward the desk");

            // Verify Room 501 enclosed room door, bathroom door, and openable sliding balcony window.
            Vector3 suiteOrigin = suite.transform.position;
            Vector3 roomDoorFrom = suiteOrigin + new Vector3(-2.855f, 1.03f, 2.68f);
            Check(!Clear(roomDoorFrom, Vector3.back, 1.4f), "Room 501 door starts closed");
            yield return PressFAt(roomDoorFrom, Vector3.forward);
            Check(!Clear(roomDoorFrom, Vector3.back, 1.4f), "facing away from Room 501 door does not open it");
            var suiteDoor = district.BuildingDoors.OrderBy(d => (d.Target - roomDoorFrom).sqrMagnitude).First();
            Vector3 doorApproach = roomDoorFrom + Vector3.back * .82f;
            yield return PressFAt(doorApproach, Vector3.ProjectOnPlane(suiteDoor.Handle(doorApproach) - doorApproach, Vector3.up).normalized);
            Check(suiteDoor.IsMoving && !Clear(roomDoorFrom, Vector3.back, 1.55f), "the swinging door still blocks the initial approach");
            yield return new WaitForSeconds(.9f);
            Check(!suiteDoor.IsMoving && Clear(roomDoorFrom, Vector3.back, 1.55f), "Room 501 door opens with F when facing it");

            yield return WalkThrough(suiteDoor.Target, Vector3.back);
            player.transform.position = suiteDoor.Target + Vector3.back * 1.83f;
            yield return new WaitForSeconds(.9f);
            Check(suiteDoor.IsClosed, "suite relocks once the player clears the swing");
            Vector3 bathDoorFrom = suiteOrigin + new Vector3(-5.40f, 1.03f, 2.50f);
            Check(!Clear(bathDoorFrom, Vector3.left, 1.2f), "Room 501 bathroom door starts closed");
            yield return PressFAt(bathDoorFrom + Vector3.left * .27f, Vector3.left);
            yield return new WaitForSeconds(.85f);
            Check(Clear(bathDoorFrom, Vector3.left, 1.2f), "Room 501 bathroom door opens with F");

            var bathDoor = district.BuildingDoors.OrderBy(d => (d.Target - bathDoorFrom).sqrMagnitude).First();
            yield return WalkThrough(bathDoor.Target, Vector3.left);
            yield return WalkThrough(bathDoor.Target, Vector3.right);

            const float westBalconyX = -3.55f;
            Vector3 suiteBalconyFrom = suiteOrigin + new Vector3(westBalconyX, 1.03f, hotelSize.z * .5f - 1.0f);
            Check(!Clear(suiteBalconyFrom, Vector3.forward, 1.55f), "Room 501 balcony sliding window starts closed");
            var suitePane = district.BuildingDoors.OrderBy(d => (d.Target - suiteBalconyFrom).sqrMagnitude).First();
            yield return PressFAt(suiteBalconyFrom, Vector3.ProjectOnPlane(suitePane.Handle(suiteBalconyFrom) - suiteBalconyFrom, Vector3.up).normalized);
            yield return new WaitForSeconds(1.1f);
            Check(Clear(suiteBalconyFrom, Vector3.forward, 1.55f), "Room 501 balcony sliding window slides open with F");
            yield return PressFAt(suiteBalconyFrom, Vector3.forward);
            Check(!suitePane.IsMoving && !suitePane.IsClosed, "the empty opening cannot close the balcony window");
            Vector3 suiteBalconyDeck = suiteOrigin + new Vector3(westBalconyX, 1.03f, hotelSize.z * .5f + .68f);
            Check(Physics.Raycast(suiteBalconyDeck, Vector3.down, out var suiteDeckHit, 1.25f, cover)
                && Mathf.Abs(suiteDeckHit.point.y - suiteOrigin.y) < .05f, "Room 501 balcony has a walkable deck");
            Check(!Clear(suiteBalconyDeck - Vector3.up * .3f, Vector3.forward, .90f),
                "Room 501 balcony railing blocks movement");

            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(suiteOrigin + new Vector3(-3.8f, 1.025f, 5.2f), Quaternion.Euler(0f, -25f, 0f));
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-bedroom");
            player.transform.SetPositionAndRotation(suiteBalconyDeck, Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-balcony");

            Vector3 suiteLanding = hotelStairs.Last().TopPoint;
            Vector3 suiteFoyer = new Vector3(hotel.x + 4.45f, suiteLanding.y, suiteLanding.z);
            Check(Clear(suiteFoyer, Vector3.right, suiteLanding.x - suiteFoyer.x), "suite stairwell foyer opens onto the stairs");
            Check(!Clear(suiteLanding - Vector3.right * 1.5f, Vector3.forward, .65f),
                "unused suite stair lane is guarded");
            player.transform.SetPositionAndRotation(suiteFoyer, Quaternion.Euler(0f, 90f, 0f));
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-stair-landing");
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            foreach (var stair in hotelStairs.Reverse())
                yield return Traverse(stair.TopPoint, stair.BottomPoint);
            Check(!session.IsLobbyScenePlaying, "the enclosed landing is not the lobby");

            for (int floor = 2; floor <= 4; floor++)
            {
                Vector3 origin = GameObject.Find($"Seaview Resort - Floor {floor}").transform.position;
                Vector3 corridor = origin + Vector3.up * 1.03f;
                Check(Clear(corridor + new Vector3(-5.5f, 0f, 0f), Vector3.right, 9.5f),
                    $"hotel floor {floor} central corridor is clear");
                Check(!Clear(corridor + new Vector3(-2.855f, 0f, .5f), Vector3.forward, 1.4f),
                    $"hotel floor {floor} west room door starts closed");
                yield return PressFAt(corridor + new Vector3(-2.855f, 0f, .5f), Vector3.forward);
                Check(!Clear(corridor + new Vector3(-2.855f, 0f, .5f), Vector3.forward, 1.4f),
                    $"hotel floor {floor} other guest's door stays locked after F");
                Check(!Clear(corridor + new Vector3(2.57f, 0f, .5f), Vector3.forward, 1.4f),
                    $"hotel floor {floor} east room door starts closed");
                Check(!Clear(corridor + new Vector3(-2.5f, 0f, 5.0f), Vector3.right, 1.6f),
                    $"hotel floor {floor} partition separates west and east rooms");

                Vector3 westBalc = origin + new Vector3(westBalconyX, 1.03f, hotelSize.z * .5f - 1.0f);
                Check(!Clear(westBalc, Vector3.forward, 1.55f), $"hotel floor {floor} balcony window starts closed");
                yield return PressFAt(westBalc, Vector3.forward);
                Check(!Clear(westBalc, Vector3.forward, 1.55f), $"hotel floor {floor} other guest's balcony stays locked after F");
                Vector3 deckPos = origin + new Vector3(westBalconyX, 1.03f, hotelSize.z * .5f + .68f);
                Check(Physics.Raycast(deckPos, Vector3.down, out var deck, 1.25f, cover)
                    && Mathf.Abs(deck.point.y - origin.y) < .05f, $"hotel floor {floor} balcony has a deck collider");
                Check(!Clear(deckPos - Vector3.up * .3f, Vector3.forward, .90f),
                    $"hotel floor {floor} balcony railing blocks movement");
            }
            Vector3 roomFloor = GameObject.Find("Seaview Resort - Floor 3").transform.position;
            player.transform.position = roomFloor + new Vector3(-1.5f, 1.025f, 0f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-corridor");

            player.transform.position = hotel + new Vector3(-1.0f, 1.025f, 1.0f);
            follow.SnapToTarget();
            yield return null;
            // Teleporting down from an upper floor can take another update to regain ground.
            // Start timing the dialogue only after the lobby sequence actually begins.
            for (int i = 0; i < 30 && !session.IsLobbyScenePlaying; i++) yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-lobby");
            Check(session.IsLobbyScenePlaying, "entering the lobby starts the dialogue");
            yield return VerifyLobbyDialogue(session, keyboard);

            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(hotel + new Vector3(0f, 1.025f, hotelSize.z * .5f - 3.5f), Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-lobby-exit");
            player.transform.SetPositionAndRotation(hotel + new Vector3(0f, 1.025f, hotelSize.z * .5f - 1.2f), Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            Check(session.Elapsed == 0f, "combat time waits inside the hotel");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(player.transform.position.z > hotel.z + hotelSize.z * .5f && session.Elapsed > 0f,
                "walking through the lobby exit starts survival time");
            var tower = GameObject.Find("Tower 1 - Floor 1");
            Vector3 towerOrigin = tower.transform.position;
            Vector3 towerSize = tower.GetComponent<BoxCollider>().size;
            var towerStairs = district.VerticalAccesses.Where(access =>
                Mathf.Abs(access.BottomPoint.x - towerOrigin.x) < towerSize.x * .5f &&
                Mathf.Abs(access.BottomPoint.z - towerOrigin.z) < towerSize.z * .5f).OrderBy(access => access.BottomPoint.y).ToArray();
            Check(towerStairs.Length == 3, "tower has two interior flights and a third to the roof");
            var roofStair = towerStairs.Last();
            Check(roofStair.PromptFor(roofStair.BottomPoint).Contains("옥상"), "the top flight identifies the roof as its destination");
            foreach (var stair in towerStairs)
                yield return Traverse(stair.BottomPoint, stair.TopPoint);
            foreach (var stair in towerStairs.Reverse())
                yield return Traverse(stair.TopPoint, stair.BottomPoint);

            var ladders = district.VerticalAccesses.Where(access => access.Kind == ArenaDistrict.VerticalAccessKind.Ladder).ToArray();
            Check(ladders.All(access => district.BuildingWindows.All(window =>
                Mathf.Abs(window.Target.x - access.BottomPoint.x) >= 1f
                || Mathf.Abs(window.Target.z - access.BottomPoint.z) >= 1f)), "ladder paths stay clear of building windows");
            var ladder = ladders.FirstOrDefault(access => !access.IsBrokenLadder);
            Check(ladder != null, "the district has an exterior ladder to verify");
            var elapsedProp = typeof(EncounterSession).GetProperty("Elapsed");
            // Reset survival clock before each structural traversal check so the 30-second street encounter cannot interrupt mid-climb.
            elapsedProp?.SetValue(session, 0f);
            if (ladder != null) yield return VerifyLadder(ladder);
            var brokenLadder = ladders.FirstOrDefault(access => access.IsBrokenLadder);
            Check(brokenLadder != null, "the district has a broken ladder to verify");
            elapsedProp?.SetValue(session, 0f);
            if (brokenLadder != null) yield return VerifyBrokenLadder(brokenLadder);
            var exteriorStairs = district.VerticalAccesses.FirstOrDefault(access => access.IsExteriorStair);
            Check(exteriorStairs != null, "the district has walkable exterior stairs");
            elapsedProp?.SetValue(session, 0f);
            if (exteriorStairs != null) yield return VerifyExteriorStairs(exteriorStairs);

            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            var office = GameObject.Find("Tower 1 - Floor 2");
            var lounge = GameObject.Find("Tower 1 - Floor 3");
            player.transform.position = office.transform.position + Vector3.up * 1.025f;
            follow.SnapToTarget();
            yield return null;
            Check(!office.GetComponent<Renderer>().forceRenderingOff && lounge.GetComponent<Renderer>().forceRenderingOff,
                "tower overview keeps the current floor visible and hides the higher floor");
            var roofChest = GameObject.Find("Tower 1 - Roof").transform.Find("Supply chest 1").GetComponent<Renderer>();
            Check(roofChest.forceRenderingOff, "the rooftop chest is hidden with the roof");
            Check(Physics.Raycast(player.transform.position, Vector3.down, out var floorHit, 1.25f, cover)
                && floorHit.collider.gameObject == office, "office floor has a collider at its visible height");
            var glazing = office.transform.Find("Building glazing").GetComponent<BoxCollider>();
            Vector3 pane = glazing.transform.TransformPoint(glazing.center);
            Vector3 inward = pane.z > towerOrigin.z ? Vector3.back : Vector3.forward;
            Check(Physics.Raycast(pane + inward, -inward, out var paneHit, 1.2f, cover)
                && paneHit.collider.transform == glazing.transform, "the visible tower window has aligned glazing collision");
            SavePortrait(follow.GetComponent<Camera>(), "tower-office");
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            yield return null;
            Check(!lounge.GetComponent<Renderer>().forceRenderingOff && !roofChest.forceRenderingOff,
                "third-person restores the upper floor and rooftop props");
            // Start a fresh clock and mark one-time cutscenes complete so they cannot interrupt the doorway camera audit.
            session.Restart();
            {
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                typeof(EncounterSession).GetField("biteVignetteCompleted", any)?.SetValue(session, true);
                var lobbyField = typeof(EncounterSession).GetField("lobbyStage", any);
                if (lobbyField != null) lobbyField.SetValue(session, System.Enum.Parse(lobbyField.FieldType, "Done"));
            }
            var lobbyExit = hotel + new Vector3(0f, 1.025f, hotelSize.z * .5f);
            var blocked = district.BuildingDoors.First(d => d.IsJammed);
            var shopDoor = district.BuildingDoors.Where(d => !d.IsClosed && Mathf.Abs(d.Target.x - blocked.Target.x) < .02f)
                .OrderBy(d => Mathf.Abs(d.Target.z - blocked.Target.z)).First();
            yield return VerifyDoorCamera(follow, suiteDoor.Target, "suite", suiteDoor);
            yield return VerifyDoorCamera(follow, lobbyExit, "lobby");
            yield return VerifyDoorCamera(follow, shopDoor.Target, "shop");

            Debug.Log(failed ? "Building layout verification failed" : "Building layout verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private IEnumerator VerifyCameraRotation(EncounterSession session)
        {
            var follow = session.ArenaCamera.GetComponent<FollowCamera>();
            var suite = GameObject.Find("Seaview Resort - Floor 5").transform.position;
            float depth = GameObject.Find("Seaview Resort - Floor 1").GetComponent<BoxCollider>().size.z * .5f;
            var points = new (string name, float x, float z)[]
            {
                ("window", -3.55f, depth - 1f), ("frame", -4.9f, depth - 1.3f),
                ("door", -2.855f, 2.68f), ("wall", -1.05f, 4.75f),
                ("desk", -3.5f, 5.2f), ("bed", -4f, 6.2f)
            };
            foreach (var mode in new[] { FollowCamera.CameraMode.Orbit, FollowCamera.CameraMode.FollowFacing })
            {
                follow.SetMode(mode, false);
                foreach (var point in points)
                {
                    player.transform.position = suite + new Vector3(point.x, 1.025f, point.z);
                    player.FaceTravel(Vector3.forward);
                    follow.SnapToTarget();
                    yield return null;
                    Vector3 previous = follow.transform.position;
                    Vector3 angles = follow.transform.eulerAngles;
                    float travel = 0f, step = 0f, height = 0f, pitch = 0f;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    // At 60 Hz the E key rotates 2 degrees per frame. Include the tracking tail.
                    for (int i = 0; i < 216; i++)
                    {
                        if (i == 180) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        yield return null;
                        Vector3 position = follow.transform.position;
                        Vector3 next = follow.transform.eulerAngles;
                        travel += Mathf.DeltaAngle(angles.y, next.y);
                        step = Mathf.Max(step, Vector3.Distance(position, previous));
                        height = Mathf.Max(height, Mathf.Abs(position.y - previous.y));
                        pitch = Mathf.Max(pitch, Mathf.Abs(Mathf.DeltaAngle(angles.x, next.x)));
                        previous = position;
                        angles = next;
                    }
                    string report = $"{point.name} {mode} turn={travel:F2} step={step:F3} height={height:F3} pitch={pitch:F2}";
                    Debug.Log(report);
                    Check(Mathf.Abs(travel - 360f) < 2f && step < .35f && height < .2f && pitch < 2.6f, report);
                }
            }
        }

        private IEnumerator VerifyDoorCamera(FollowCamera follow, Vector3 threshold, string label, ArenaDistrict.BuildingDoor door = null)
        {
            // Sample a repeatable crossing, a stop on the sill, and a reversal in each view.
            foreach (var mode in new[] { FollowCamera.CameraMode.Orbit, FollowCamera.CameraMode.FollowFacing })
            {
                if (door != null && door.IsClosed)
                {
                    player.transform.position = threshold + Vector3.forward * 1.8f;
                    door.Toggle();
                    yield return new WaitForSeconds(.85f);
                }
                Vector3 heading = mode == FollowCamera.CameraMode.Orbit ? Vector3.forward : Vector3.back;
                follow.SetMode(mode, false);
                player.transform.SetPositionAndRotation(threshold - heading, Quaternion.LookRotation(heading));
                player.FaceTravel(heading);
                follow.SnapToTarget();
                float pitch = follow.transform.eulerAngles.x;
                float maxPitchError = 0f, maxHeightStep = 0f, minBehind = float.MaxValue;
                float previousHeight = follow.transform.position.y - player.transform.position.y;
                for (int i = 0; i <= 90; i++)
                {
                    float distance = i < 20 ? i * .05f - 1f : i < 30 ? 0f : 1f - Mathf.Abs(i - 50) * .05f;
                    // Do not teleport back through the now-locked suite door.
                    if (i > 50 && door != null && door.IsClosed) distance = 1f;
                    player.transform.position = threshold + heading * distance;
                    yield return null;
                    Vector3 offset = follow.transform.position - player.transform.position;
                    maxPitchError = Mathf.Max(maxPitchError, Mathf.Abs(Mathf.DeltaAngle(pitch, follow.transform.eulerAngles.x)));
                    maxHeightStep = Mathf.Max(maxHeightStep, Mathf.Abs(offset.y - previousHeight));
                    minBehind = Mathf.Min(minBehind, -Vector3.Dot(offset, heading));
                    previousHeight = offset.y;
                    if (i == 25) SavePortrait(Camera.main, $"door-{label}-{mode}");
                    if (i == 50 && door != null && heading == Vector3.back)
                    {
                        // The outward leaf must wait while the player is still in its arc.
                        yield return new WaitForSeconds(.85f);
                        Check(door.IsMoving, "the suite door cannot close through the traveler");
                        player.transform.position = threshold + Vector3.back * 1.83f;
                        yield return new WaitForSeconds(.9f);
                        player.transform.position = threshold + Vector3.back;
                        yield return null;
                        Check(door.IsClosed && !Clear(player.transform.position, Vector3.forward, 1.4f),
                            "the locked suite door still blocks movement while the camera follows the player");
                        SavePortrait(Camera.main, "door-suite-locked");
                    }
                }
                Debug.Log($"Door camera {label} {mode} pitch={maxPitchError} heightStep={maxHeightStep} behind={minBehind}");
                Check(maxPitchError < .1f && maxHeightStep < .08f && minBehind > .6f,
                    $"{label} {mode} steady doorway pitch={maxPitchError} heightStep={maxHeightStep} behind={minBehind}");
            }
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
        }

        private IEnumerator VerifyFacesAndLighting(EncounterSession session)
        {
            var camera = Camera.main;
            var follow = camera.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            var bodyRenderer = player.BodyVisual.GetComponent<Renderer>();
            var proximity = GameObject.Find("Night proximity light").GetComponent<Light>();
            var room = session.CurrentBuilding;
            Check(room != null, "starting room is classified as indoors");
            if (room == null) yield break;
            var ceiling = FindObjectsByType<Light>().FirstOrDefault(light => light.name == "Fixed room light"
                && (light.transform.position - room.CeilingCenter).sqrMagnitude < .001f);
            Check(ceiling != null && ceiling.enabled && !proximity.enabled
                && bodyRenderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off,
                "the powered room has a fixed light and no player-following light or player cast shadow");
            if (ceiling == null) yield break;
            Vector3 lampPosition = ceiling.transform.position;
            Vector3 start = player.transform.position;
            Vector3 moved = start + Vector3.right * 1.35f;
            var paintCamera = new Pose(start + new Vector3(1.75f, .78f, -.55f),
                Quaternion.LookRotation(new Vector3(-1f, -.66f, .14f)));
            var renderers = player.GetComponentsInChildren<Renderer>(true);
            bool[] enabled = renderers.Select(renderer => renderer.enabled).ToArray();
            foreach (Renderer renderer in renderers) renderer.enabled = false;
            Color32[] lit = SampleRoom(camera, paintCamera);
            player.transform.position = moved;
            player.FaceTravel(Vector3.back);
            yield return new WaitForSeconds(.25f);
            Check(ReferenceEquals(session.CurrentBuilding, room) && ceiling.transform.position == lampPosition
                && !proximity.enabled, "the ceiling light stays at the same world position as the player moves and turns");
            Check(PixelDifference(lit, SampleRoom(camera, paintCamera)) < 1.5f, "lit-room shading is stable under player movement");

            var toggle = typeof(ArenaDistrict.BuildingLight).GetMethod("Toggle",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            toggle.Invoke(room, null);
            typeof(EncounterSession).GetProperty(nameof(EncounterSession.Elapsed)).SetValue(session, 151f);
            yield return new WaitForSeconds(.25f);
            Color32[] dark = SampleRoom(camera, paintCamera);
            player.transform.position = start;
            player.FaceTravel(Vector3.right);
            yield return new WaitForSeconds(.25f);
            Check(!ceiling.enabled && !proximity.enabled && PixelDifference(dark, SampleRoom(camera, paintCamera)) < 1.5f,
                "an unlit room at night keeps fixed shading as the player moves and turns");
            Check(PixelDifference(lit, dark) > 5f, "room lights and night still change the room's visibility");
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = enabled[i];
            typeof(EncounterSession).GetProperty(nameof(EncounterSession.Elapsed)).SetValue(session, 0f);
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;
            yield return null;
            Check(session.CurrentBuilding == null && bodyRenderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On,
                "leaving the room restores the player shadow outdoors");

            var settings = AssetDatabase.FindAssets("t:EnemySettings", new[] { "Assets/_Game/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemySettings>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(setting => setting != null).OrderBy(setting => setting.kind).ToArray();
            Check(settings.Select(setting => setting.kind).Distinct().Count() == System.Enum.GetValues(typeof(EnemySettings.EnemyKind)).Length,
                "the face audit covers every zombie type");
            var outfits = Resources.LoadAll<Mesh>("UndeadOutfits").ToDictionary(mesh => mesh.name);
            Check(outfits.Count == 10 && settings.All(setting =>
                outfits.TryGetValue(setting.kind.ToString(), out var mesh) && mesh.isReadable
                && mesh.subMeshCount == 1 && mesh.uv.Length == mesh.vertexCount
                && mesh.bounds.min.y < -.28f && mesh.bounds.max.y > .22f && mesh.bounds.size.x < .85f),
                "each type has a readable outfit in torso space with a single palette");
            const System.Reflection.BindingFlags poseFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var setPose = typeof(EnemyController).GetMethod("SetPose", poseFlags);
            var setGrabPose = typeof(EnemyController).GetMethod("SetGrabPose", poseFlags);
            var windups = new List<(Renderer actor, Mesh pose, Pose view, string label)>();
            foreach (var setting in settings)
            {
                string label = setting.kind.ToString().ToLowerInvariant();
                var enemy = Instantiate(session.EnemyPrefab);
                enemy.Spawn(session, setting, player.transform.position + new Vector3(-2f, 0f, 3f));
                enemy.transform.rotation = Quaternion.identity;
                var renderer = enemy.GetComponent<Renderer>();
                renderer.forceRenderingOff = false;
                var filter = enemy.GetComponent<MeshFilter>();
                Mesh idle = filter.sharedMesh;
                CheckMesh(idle, "idle");
                Debug.Log($"Undead mesh {label} vertices={idle.vertexCount} triangles={idle.GetIndexCount(0) / 3}");
                CaptureFacade(enemy.transform.position, new Vector3(.84f, .15f, 2.18f), label + "-outfit");
                CaptureFacade(enemy.transform.position, new Vector3(-1.05f, .35f, -2.25f), label + "-back");
                Vector3 head = enemy.transform.position + Vector3.up * (setting.blind ? .10f : .48f) + Vector3.forward * (setting.blind ? .39f : .20f);
                Vector3 eye = head + new Vector3(.28f, .03f, .90f);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(head - eye));
                SavePortrait(camera, label + "-face");

                var poses = new HashSet<Mesh>();
                for (int frame = 0; frame < 16; frame++)
                {
                    setPose.Invoke(enemy, new object[] { .09f, -1f });
                    poses.Add(filter.sharedMesh);
                }
                Check(poses.Count >= 6 && !poses.Contains(idle), $"the {label} advances through its gait");
                foreach (var pose in poses) CheckMesh(pose, "walk");
                poses.Clear();
                for (int frame = 0; frame <= 10; frame++)
                {
                    setPose.Invoke(enemy, new object[] { 0f, frame * .05f });
                    poses.Add(filter.sharedMesh);
                }
                Check(poses.Count >= 3, $"the {label} winds up before contact");
                foreach (var pose in poses) CheckMesh(pose, "attack");
                Mesh strike = filter.sharedMesh;
                setPose.Invoke(enemy, new object[] { 0f, .375f });
                Check(strike.bounds.max.z > filter.sharedMesh.bounds.max.z + .10f,
                    $"the {label} strike extends beyond its windup");
                Vector3 view = head + new Vector3(1.45f, .08f, 2.4f);
                var framing = new Pose(view, Quaternion.LookRotation(enemy.transform.position - view));
                camera.transform.SetPositionAndRotation(framing.position, framing.rotation);
                windups.Add((renderer, filter.sharedMesh, framing, label));
                enemy.enabled = false;
                SavePortrait(camera, label + "-windup");
                setPose.Invoke(enemy, new object[] { 0f, .5f });
                SavePortrait(camera, label + "-attack");
                setGrabPose.Invoke(enemy, new object[] { .5f });
                CheckMesh(filter.sharedMesh, "grab");
                // Visibility updates can reset forceRenderingOff while night lighting settles.
                foreach (Renderer actorPart in enemy.GetComponentsInChildren<Renderer>()) actorPart.enabled = false;

                void CheckMesh(Mesh mesh, string pose) => Check(mesh != null && mesh.vertexCount > 500
                    && mesh.normals.Length == mesh.vertexCount && mesh.uv.Length == mesh.vertexCount
                    && mesh.subMeshCount == 1 && mesh.bounds.min.y > -1.08f && mesh.bounds.max.y < 1.3f,
                    $"the {label} {pose} pose has a complete one-material mesh with normals");
            }

            typeof(EncounterSession).GetProperty(nameof(EncounterSession.Elapsed)).SetValue(session, 151f);
            yield return new WaitForSeconds(.25f);
            Check(session.Vision.IsNight, "the outdoor windup comparison uses night lighting");
            foreach (var sample in windups)
            {
                sample.actor.GetComponent<MeshFilter>().sharedMesh = sample.pose;
                sample.actor.enabled = true;
                sample.actor.forceRenderingOff = false;
                camera.transform.SetPositionAndRotation(sample.view.position, sample.view.rotation);
                SavePortrait(camera, sample.label + "-night-windup");
                sample.actor.enabled = false;
            }
            // Keep the night lighting and rotate around a mixed group in the same street.
            Vector3 center = windups[0].actor.transform.position;
            for (int i = 0; i < windups.Count; i++)
            {
                var actor = windups[i].actor;
                actor.transform.position = center + new Vector3((i % 3 - 1) * .96f + (i / 3 % 2) * .44f, 0f, -(i / 3) * 1.1f);
                actor.enabled = true;
                actor.forceRenderingOff = false;
            }
            foreach (int angle in new[] { -50, 0, 50, 145 })
            {
                Vector3 focus = center - Vector3.forward;
                camera.transform.position = focus + Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 1.45f, 5.6f);
                camera.transform.LookAt(focus);
                SavePortrait(camera, $"night-crowd-{angle}");
                foreach (var sample in windups)
                    setPose.Invoke(sample.actor.GetComponent<EnemyController>(), new object[] { .18f, -1f });
                SavePortrait(camera, $"night-walk-{angle}");
                foreach (var sample in windups)
                    sample.actor.GetComponent<MeshFilter>().sharedMesh = sample.pose;
            }
            foreach (var sample in windups) sample.actor.enabled = false;
            MeasureWindups(windups);
            foreach (var sample in windups) sample.actor.gameObject.SetActive(false);
            yield return InspectNightChase(session, settings, follow, camera);
        }

        private IEnumerator InspectNightChase(EncounterSession session, EnemySettings[] settings, FollowCamera follow, Camera camera)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var yaw = typeof(FollowCamera).GetField("yaw", flags);
            var pending = typeof(EnemyController).GetField("attackPending", flags);
            session.Restart();
            Vector3 start = new(17.2f, 1.025f, 0f);
            player.transform.position = start;
            player.FaceTravel(Vector3.forward);
            follow.SnapToTarget();
            typeof(EncounterSession).GetProperty(nameof(EncounterSession.Elapsed)).SetValue(session, 151f);
            var group = new List<EnemyController>();
            Vector3[] offsets = { new(0f, 0f, 2.1f), new(-.95f, 0f, 3.6f), new(.95f, 0f, 3.6f), new(.2f, 0f, 3.6f) };
            foreach (var kind in new[] { EnemySettings.EnemyKind.Charger, EnemySettings.EnemyKind.Tracker,
                EnemySettings.EnemyKind.Ambusher, EnemySettings.EnemyKind.Lunger })
            {
                var enemy = Instantiate(session.EnemyPrefab);
                var offset = offsets[group.Count];
                enemy.Spawn(session, settings.First(s => s.kind == kind), start + offset);
                // Spawn randomizes both the heading and the first sight tick. Keep the
                // approach facing the player even when perception runs almost 160 ms later.
                enemy.transform.forward = -offset;
                typeof(EnemyController).GetField("wanderHeading", flags).SetValue(enemy, enemy.transform.forward);
                Check(enemy.CanSee(start), $"{kind} starts with clear sight of the player");
                if (kind == EnemySettings.EnemyKind.Lunger)
                {
                    typeof(EnemyController).GetField("nextSight", flags).SetValue(enemy, Time.time + .159f);
                }
                group.Add(enemy);
            }
            var chased = new HashSet<EnemyController>();
            int attacks = 0;
            var attackingFromRear = new HashSet<EnemyController>();
            for (int frame = 0; frame < 180; frame++)
            {
                yaw.SetValue(follow, frame * 2f - 90f);
                yield return null;
                foreach (var enemy in group)
                    if (enemy.IsChasing && chased.Add(enemy))
                        Debug.Log($"Night pursuit {enemy.Definition.kind} frame={frame} sight={enemy.CanSee(player.transform.position)} visible={enemy.VisibleToPlayer}");
                bool attacking = group.Any(enemy => (bool)pending.GetValue(enemy));
                for (int i = 1; i < group.Count; i++)
                    if ((bool)pending.GetValue(group[i]) && attackingFromRear.Add(group[i]))
                        SavePortrait(camera, $"night-rear-{i}");
                if (attacking) attacks++;
                if (frame % 15 == 0 || (attacking && attacks == 1))
                    SavePortrait(camera, $"night-pursuit-{frame:D3}");
            }
            Debug.Log($"Night pursuit chasing={chased.Count} windupFrames={attacks} rearAttackers={attackingFromRear.Count}");
            Check(session.Vision.IsNight && chased.Count == group.Count && attacks > 0,
                "all four pursue at night and a contact attack winds up during the orbit");
        }

        // Isolate geometry cost from pathfinding, spawning and map visibility. Read one pixel
        // to wait for rendering. This is an editor comparison, not gameplay frame rate.
        private static void MeasureWindups(List<(Renderer actor, Mesh pose, Pose view, string label)> samples)
        {
            if (samples.Count != 10) return;
            var root = new GameObject("Windup render comparison");
            var camera = root.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 12f;
            camera.farClipPlane = 20f;
            camera.useOcclusionCulling = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.24f, .26f, .32f);
            root.transform.position = Vector3.up * 500f;
            var target = RenderTexture.GetTemporary(480, 854, 24);
            var previous = RenderTexture.active;
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                long triangles = 0;
                for (int i = 0; i < 100; i++)
                {
                    var sample = samples[i % 10];
                    var item = new GameObject(sample.label, typeof(MeshFilter), typeof(MeshRenderer));
                    item.transform.SetParent(root.transform, false);
                    item.transform.localPosition = new Vector3((i % 10 - 4.5f) * 1.29f, (i / 10 - 4.5f) * 2.22f, 10f);
                    item.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
                    item.GetComponent<MeshFilter>().sharedMesh = sample.pose;
                    item.GetComponent<MeshRenderer>().sharedMaterial = sample.actor.sharedMaterial;
                    triangles += sample.pose.GetIndexCount(0) / 3;
                }
                SavePortrait(camera, "windup-grid");
                var timings = new double[60];
                var clock = new System.Diagnostics.Stopwatch();
                for (int i = -10; i < timings.Length; i++)
                {
                    clock.Restart();
                    camera.Render();
                    RenderTexture.active = target;
                    pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
                    if (i >= 0) timings[i] = clock.Elapsed.TotalMilliseconds;
                }
                System.Array.Sort(timings);
                Debug.Log($"Windup grid 100 triangles={triangles} medianMs={timings[29]:F3} p95Ms={timings[56]:F3}");
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixel);
                Destroy(root);
            }
        }

        private static Color32[] SampleRoom(Camera camera, Pose pose)
        {
            var original = new Pose(camera.transform.position, camera.transform.rotation);
            var originalTarget = camera.targetTexture;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(96, 128, 24);
            var image = new Texture2D(96, 128, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 96, 128), 0, 0);
            Color32[] pixels = image.GetPixels32();
            camera.transform.SetPositionAndRotation(original.position, original.rotation);
            camera.targetTexture = originalTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
            return pixels;
        }

        private static float PixelDifference(Color32[] first, Color32[] second)
        {
            float delta = 0f;
            for (int i = 0; i < first.Length; i++)
                delta += Mathf.Abs(first[i].r - second[i].r) + Mathf.Abs(first[i].g - second[i].g) + Mathf.Abs(first[i].b - second[i].b);
            return delta / (first.Length * 3f);
        }

        private IEnumerator VerifyArrival(EncounterSession session)
        {
            const System.Reflection.BindingFlags privateMethods = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var route = typeof(EncounterSession).GetMethod("FindStreetRun", privateMethods);
            var finish = typeof(EncounterSession).GetMethod("FinishBiteVignette", privateMethods);
            var camera = Camera.main;
            var follow = camera.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            bool found = false;
            Vector3 start = default;
            foreach (Vector3 intersection in new[] { new Vector3(17.2f, 1.025f, 0f),
                new Vector3(0f, 1.025f, 17.2f), new Vector3(-17.2f, 1.025f, 0f), new Vector3(0f, 1.025f, -17.2f) })
            {
                for (int angle = 0; angle < 8; angle++)
                {
                    player.transform.position = intersection;
                    player.FaceTravel(Quaternion.AngleAxis(angle * 45f, Vector3.up) * Vector3.forward);
                    Physics.SyncTransforms();
                    follow.SnapToTarget();
                    // This test measures the zoom from the player's original viewpoint.
                    object[] result = { false, Vector3.zero, Vector3.zero, Vector3.zero };
                    if (!(bool)route.Invoke(session, result)) continue;
                    start = (Vector3)result[2];
                    found = true;
                    break;
                }
                if (found) break;
            }
            Check(found, "a solid corner hides a clear arrival route on the seaside map");
            if (!found) yield break;

            session.Advance(29.9f);
            Check(!session.IsBiteVignettePlaying && session.ActiveCount == 0, "the first encounter waits until thirty seconds");
            session.Advance(.2f);
            var biter = session.Enemies.FirstOrDefault(enemy => enemy.gameObject.activeSelf);
            var victim = GameObject.Find("Vignette survivor");
            Check(session.IsBiteVignettePlaying && biter != null && victim != null && session.ActiveCount == 0,
                "the arrival moves a concealed actor before registering it in combat");
            if (biter == null || victim == null) yield break;
            var civilianBody = victim.GetComponent<MeshFilter>();
            int civilianVertices = civilianBody.sharedMesh.vertexCount;
            Check(civilianVertices != player.BodyVisual.GetComponent<MeshFilter>().sharedMesh.vertexCount
                && victim.transform.Find("Survivor face").GetComponent<MeshRenderer>().sharedMaterial.mainTexture.name == "Dock worker face",
                "the fleeing worker has a distinct body and face");
            float approachDistance = Vector3.ProjectOnPlane(start - player.transform.position, Vector3.up).magnitude;
            Check(approachDistance >= 13.99f, $"the zombie starts across the street ({approachDistance:F1} m away)");
            Check(Vector3.Distance(biter.transform.position, start) < .08f && Physics.Linecast(camera.transform.position,
                biter.transform.position + Vector3.up * .65f, cover), "the first biter starts behind cover");
            var arms = victim.transform.Find("Traveler arms").GetComponent<MeshFilter>();
            Vector3[] before = arms.sharedMesh.vertices;
            Vector3 widePosition = camera.transform.position;
            float widest = 0f;
            float narrowest = camera.fieldOfView;
            int visibleFrames = 0;
            bool savedWide = false;
            for (float deadline = Time.time + 2.04f; Time.time < deadline;)
            {
                yield return null;
                if (Physics.Linecast(camera.transform.position, biter.transform.position + Vector3.up * .55f, cover)) continue;
                widest = Mathf.Max(widest, camera.fieldOfView);
                narrowest = Mathf.Min(narrowest, camera.fieldOfView);
                visibleFrames++;
                Vector3 screen = camera.WorldToViewportPoint(biter.transform.position);
                if (!savedWide && screen.z > 0f && Mathf.Abs(screen.x - .5f) < .24f
                    && screen.y > .1f && screen.y < .9f && camera.fieldOfView > 38f)
                {
                    SavePortrait(camera, "arrival-wide");
                    savedWide = true;
                }
            }
            Vector3 framing = camera.WorldToViewportPoint((victim.transform.position + biter.transform.position) * .5f);
            Check(visibleFrames > 0 && savedWide && Vector3.Distance(camera.transform.position, widePosition) < .4f
                && widest - narrowest > 8f && framing.z > 0f && Mathf.Abs(framing.x - .5f) < .15f,
                $"the camera zooms in from the same viewpoint as the actors emerge ({widest:F1} to {narrowest:F1} degrees)");
            Vector3[] running = arms.sharedMesh.vertices;
            int half = running.Length / 2;
            Check(Vector3.Distance(biter.transform.position, start) > 4f
                && !arms.GetComponent<MeshRenderer>().forceRenderingOff
                && !before.Take(half).SequenceEqual(running.Take(half))
                && !before.Skip(half).SequenceEqual(running.Skip(half))
                && running.Take(half).Max(vertex => vertex.x) > .29f
                && running.Skip(half).Min(vertex => vertex.x) < -.29f,
                "the fleeing survivor renders both swinging arms outside the torso");
            Check(victim.transform.Find("Survivor face").localRotation != Quaternion.identity,
                "the survivor's face follows the running torso");
            SavePortrait(camera, "arrival-run");
            yield return new WaitForSeconds(1.16f);
            Check(arms.gameObject.activeInHierarchy, "the same arm mesh remains during the grab");
            foreach (Transform actor in new[] { victim.transform, biter.transform })
            {
                Vector3 torso = camera.WorldToViewportPoint(actor.position + Vector3.up * .25f);
                Check(torso.z > 0 && torso.x > .1f && torso.x < .9f && torso.y > .25f && torso.y < .9f,
                    "both actors stay in frame above the dialogue during the bite");
            }
            SavePortrait(camera, "arrival-grab");
            yield return new WaitForSeconds(1.10f);
            SavePortrait(camera, "arrival-fall");
            yield return new WaitForSeconds(.50f);
            Check(arms.gameObject.activeInHierarchy && Mathf.Abs(Vector3.Dot(victim.transform.up, Vector3.up)) < .2f,
                "the fallen survivor retains both arms");
            SavePortrait(camera, "arrival-roar");
            Check(civilianBody.sharedMesh.name == "Dock worker" && civilianBody.sharedMesh.vertexCount == civilianVertices,
                "the fallen worker keeps the same work clothes and tool bag");

            Vector3 handoff = biter.transform.position;
            Quaternion rotation = biter.transform.rotation;
            Mesh pose = biter.GetComponent<MeshFilter>().sharedMesh;
            finish.Invoke(session, null);
            Check(!session.IsBiteVignettePlaying && session.ActiveCount == 1 && session.SpawnedCount == 1
                && session.Enemies.Count(enemy => enemy.gameObject.activeSelf) == 1 && biter.IsChasing
                && biter.transform.position == handoff && biter.transform.rotation == rotation
                && biter.GetComponent<MeshFilter>().sharedMesh == pose,
                "the original biter enters combat in the same position, facing and pose");

            foreach (FollowCamera.CameraMode mode in System.Enum.GetValues(typeof(FollowCamera.CameraMode)))
            {
                follow.SetMode(mode, false);
                player.FaceTravel(Quaternion.AngleAxis(90f, Vector3.up) * player.TravelFacing);
                follow.SnapToTarget();
                var prior = session.Enemies.Where(enemy => enemy.gameObject.activeSelf).ToArray();
                bool spawned = false;
                for (int attempt = 0; attempt < 4 && !spawned; attempt++) spawned = session.TrySpawn();
                Check(spawned, $"normal waves find supported concealed positions in {mode}");
                if (!spawned) continue;
                var enemy = session.Enemies.First(candidate => candidate.gameObject.activeSelf && !prior.Contains(candidate));
                Vector3 point = enemy.transform.position;
                Check(session.Ground.Raycast(new Ray(point + Vector3.up, Vector3.down), out var floor, 2.35f)
                    && point.y - floor.point.y >= .99f, $"spawned enemies stand on the arena floor in {mode}");
                var volume = new Bounds(point, new Vector3(1.8f, 2.65f, 1.8f));
                if (!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), volume)) continue;
                Check(Physics.Linecast(camera.transform.position, point + Vector3.up * .7f, cover)
                    && Physics.Linecast(camera.transform.position, point - Vector3.up * .8f, cover),
                    $"an on-screen wave spawn is hidden from head to feet in {mode}");
            }

            session.Restart();
            yield return null;
            Check(!biter.gameObject.activeSelf && GameObject.Find("Vignette survivor") == null,
                "restart clears the encounter actors and the pooled biter");
            session.SkipIntro();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(new Vector3(0f, 1.025f, 17.2f), Quaternion.Euler(0, 180, 0));
            Physics.SyncTransforms();
            follow.SnapToTarget();
            session.Advance(30.1f);
            Check(session.IsBiteVignettePlaying, "a blocked view at the west intersection still starts the encounter");
            session.Restart();
            session.SkipIntro();
            player.transform.position = new Vector3(17.2f, 8f, 0f);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            session.Advance(38f);
            Check(!session.IsBiteVignettePlaying && (session.ActiveCount > 0 || session.TrySpawn()),
                "missing the safe ground-level encounter does not hold back the ordinary wave");
        }

        private IEnumerator VerifyFallRecovery(EncounterSession session)
        {
            // An unobstructed street intersection gives every drop the same landing height.
            var street = new Vector3(0f, session.StreetHeight(Vector3.zero) + 1f, 0f);
            player.transform.position = street;
            player.FaceTravel(Vector3.forward);
            Camera.main.GetComponent<FollowCamera>().SnapToTarget();
            player.RequestJump();
            yield return new WaitForSeconds(1f);
            Check(player.IsGrounded && session.PlayerHealth.Current == 100 && player.FallRecoveryRemaining == 0f,
                "a level jump is safe");
            player.transform.position = street + Vector3.up * 2.9f;
            yield return new WaitForSeconds(.8f);
            Check(player.IsGrounded && session.PlayerHealth.Current == 100 && player.FallRecoveryRemaining == 0f,
                "a drop under three metres is safe");
            Check(player.LandingWeight == 0f, "short drops do not trigger hand support");

            player.transform.position = street + Vector3.up * 3f;
            yield return new WaitForSeconds(.2f);
            Check(session.PlayerHealth.TakeDamage(1) && !session.PlayerHealth.TakeDamage(1),
                "ordinary contact immunity applies before landing");
            yield return new WaitForSeconds(.55f);
            Check(player.IsGrounded && session.PlayerHealth.Current == 84 && player.FallRecoveryRemaining > 2f,
                "a three metre fall deals 15 even during contact immunity");
            float deadline = Time.time + .2f;
            while (player.LandingWeight < .99f && Time.time < deadline) yield return null;
            yield return null;
            float palm = player.Arms.Filter.sharedMesh.vertices.Min(v => v.y);
            Check(player.LandingWeight > .97f && Mathf.Abs(palm + 1f) < .015f,
                $"hand reaches the landing plane ({palm + 1f:F3}m)");
            float support = player.LandingWeight;
            session.OpenSettings();
            yield return new WaitForSecondsRealtime(.15f);
            Check(Mathf.Approximately(player.LandingWeight, support), "pause holds the landing pose");
            session.CloseSettings();
            var start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift, Key.X));
            yield return new WaitForSeconds(.5f);
            float moved = Vector3.Distance(start, player.transform.position);
            Check(player.LandingWeight == 0f, "landing yields to locomotion before injury wears off");
            Check(moved > .5f && moved < 1f && !player.IsSprinting,
                $"injured movement remains slow with sprint and roll input ({moved:F3}m)");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(2.6f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.15f);
            Check(player.FallRecoveryRemaining == 0f && player.IsSprinting, "sprinting resumes after recovery");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            player.transform.position = street + Vector3.up * 13f;
            yield return new WaitForSeconds(1.5f);
            Check(session.PlayerHealth.IsDead && session.State == EncounterSession.SessionState.Lost,
                "lethal landing ends the encounter");
        }

        private IEnumerator VerifyObstacleActions(EncounterSession session, ArenaDistrict district)
        {
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            yield return VerifyFacadeDetails(district);
            var window = district.BuildingWindows.First(item => !item.IsThick && !item.StartsBroken
                && Mathf.Approximately(item.Height, 1.1f) && item.OutsidePoint.y < 2f);
            Vector3 inward = Vector3.ProjectOnPlane(window.InsidePoint - window.OutsidePoint, Vector3.up).normalized;
            bool GlassBlocks() => Physics.Linecast(window.Target - inward * .22f, window.Target + inward * .22f,
                cover, QueryTriggerInteraction.Ignore);
            Check(GlassBlocks(), "intact window blocks the opening");
            var frame = FindObjectsByType<MeshCollider>()
                .First(collider => collider.name.StartsWith("Window frame - Building")
                    && Vector3.Distance(collider.transform.position, window.Target) < .02f);
            Bounds frameMesh = frame.sharedMesh.bounds;
            Vector3 sill = frame.transform.TransformPoint(new Vector3(0f, frameMesh.min.y + .055f, 0f));
            Check(frame.sharedMesh == frame.GetComponent<MeshFilter>().sharedMesh
                && frame.Raycast(new Ray(sill - inward * .7f, inward), out _, 1.4f),
                "the projecting sill uses the visible frame for collision");
            Check(window.Prompt == "유리창 깨기" && session.Weapons.IsUnarmed, "intact window offers a weapon strike");
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            Check(player.IsTraversing && !window.IsBroken && GlassBlocks(), "bare fist winds up");
            yield return new WaitForSeconds(.24f);
            SavePortrait(Camera.main, "fist-hit");
            yield return new WaitForSeconds(.55f);
            SavePortrait(Camera.main, "fist-hurt");
            Check(player.IsTraversing && GlassBlocks(), "the other hand supports the sore fist");
            yield return new WaitForSeconds(.9f);
            Check(!player.IsTraversing && !window.IsBroken, "bare hands recover without breaking glass");
            Check(session.Weapons.TryAcquire(session.Weapons.Club), "acquire a club without equipping it");
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            yield return new WaitForSeconds(1.65f);
            Check(!player.IsTraversing && !window.IsBroken && GlassBlocks(), "owning an unequipped weapon is insufficient");
            session.Weapons.SwitchWeapon();
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            yield return new WaitForSeconds(.12f);
            Check(player.IsTraversing && !window.IsBroken && GlassBlocks(), "windup keeps glass and collision intact");
            SavePortrait(Camera.main, "window-windup");
            yield return new WaitForSeconds(.25f);
            Check(window.IsBroken && !GlassBlocks(), "strike contact breaks glass and clears its collision");
            SavePortrait(Camera.main, "window-impact");
            CaptureFacade(window.Target, -inward * 2.3f + Vector3.Cross(Vector3.up, inward) * .58f
                + Vector3.up * .45f, "window-fragments");
            yield return new WaitForSeconds(.30f);
            Check(Vector3.Dot(player.transform.position - window.Target, inward) < 0f, "breaking glass leaves the player on the same side");
            Check(!window.Cleared && !player.TryVaultWindow(window), "remaining glass blocks a vault");
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            yield return new WaitForSeconds(.6f);
            Check(window.Cleared && !player.IsTraversing && Vector3.Dot(player.transform.position - window.Target, inward) < 0f,
                "second use clears fragments without crossing");

            var blocker = LandingBlocker(window.InsidePoint);
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            Check(!player.IsTraversing, "a blocked window landing refuses vaulting");
            Destroy(blocker);
            yield return null;
            yield return PressFAt(window.OutsidePoint + Vector3.up * .025f, inward);
            yield return new WaitForSeconds(.37f);
            Check(player.IsTraversing && !player.IsGrounded && player.transform.position.y > window.OutsidePoint.y + .27f,
                "a third use lifts the player over the sill");
            SavePortrait(Camera.main, "window-vault");
            yield return new WaitForSeconds(.84f);
            Check(Vector3.Distance(player.transform.position, window.InsidePoint) < .16f && player.IsGrounded,
                $"window vault lands inside (actual={player.transform.position})");

            var thick = district.BuildingWindows.First(item => item.IsThick);
            Check(session.Weapons.TryAcquire(session.Weapons.Pistol), "acquire a firearm");
            session.Weapons.SwitchWeapon();
            yield return PressFAt(thick.OutsidePoint + Vector3.up * .025f, Vector3.right);
            Check(player.IsTraversing, "reinforced glass plays a strike");
            yield return new WaitForSeconds(.60f);
            Check(thick.IsBroken && !player.IsTraversing && !Physics.Linecast(thick.Target - Vector3.right * .22f,
                thick.Target + Vector3.right * .22f, cover), "a firearm strike clears reinforced glass");
            var upper = district.BuildingWindows.First(w => !w.IsBroken && w.InsidePoint.y > 7f && w.Width > 1.2f
                && w.InsidePoint.y > session.StreetHeight(w.OutsidePoint) + 3f && w.OutsidePoint.z > w.InsidePoint.z
                && !Physics.CheckSphere(w.InsidePoint, .5f, cover)
                && !Physics.Raycast(w.OutsidePoint, Vector3.down, 1.5f, cover));
            yield return PressFAt(upper.InsidePoint + Vector3.up * .025f, Vector3.forward);
            yield return new WaitForSeconds(.60f);
            Check(upper.IsBroken && upper.Prompt == "유리 파편 제거", "upper storey glazing can break independently");
            yield return PressFAt(upper.InsidePoint + Vector3.up * .025f, Vector3.forward);
            yield return new WaitForSeconds(.6f);
            Check(upper.Cleared, "upper sill cleared before hanging");
            yield return PressFAt(upper.InsidePoint + Vector3.up * .025f, Vector3.forward);
            yield return new WaitForSeconds(1.16f);
            Check(player.IsHanging && !player.IsGrounded && player.transform.position.z > upper.Target.z,
                $"upper window catches the sill, at {player.transform.position}, target {upper.Target}");
            SavePortrait(Camera.main, "ledge-window");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(1.18f);
            Check(player.IsGrounded && !player.IsTraversing && Vector3.Distance(player.transform.position, upper.InsidePoint) < .15f,
                "climbing through the window returns to support");

            // Land on the outer edge, where the deck above limits the step up onto the rail.
            Vector3 facade = GameObject.Find("Seaview Resort - Floor 4").transform.position;
            facade.z += GameObject.Find("Seaview Resort - Floor 1").GetComponent<BoxCollider>().size.z * .5f;
            var decks = new[] { GameObject.Find("Seaview Resort - Floor 3").GetComponent<MeshFilter>(),
                GameObject.Find("Seaview Resort - Floor 4").GetComponent<MeshFilter>() };
            Check(SurfaceAudit.Scan(decks, new Bounds(facade + new Vector3(-3.55f, 0, .34f),
                new Vector3(2.6f, .005f, .12f))) == 0, "no overlapping faces at the balcony floor joint");
            player.ResetMovement();
            player.transform.position = facade + new Vector3(-3.55f, 2.145f, 1.72f);
            player.FaceTravel(Vector3.back);
            follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            follow.SnapToTarget();
            yield return new WaitForSeconds(.35f);
            Check(player.IsGrounded && player.transform.position.y > facade.y + 1.8f,
                "player lands on the lower balcony rail");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.8f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Vector3 landed = player.transform.position - facade;
            Check(player.IsGrounded && Mathf.Abs(landed.y - 1.02f) < .05f
                && Mathf.Abs(landed.x + 3.55f) < .1f && landed.z > .35f && landed.z < .8f,
                $"walking straight inward reaches the same deck before the locked window, at {landed}");
            if (System.Environment.GetEnvironmentVariable("SURVIVOR_SURFACES") == "1")
            {
                foreach (var mode in new[] { FollowCamera.CameraMode.FirstPerson, FollowCamera.CameraMode.FollowFacing,
                    FollowCamera.CameraMode.Overview })
                {
                    follow.SetMode(mode, false);
                    player.FaceTravel(Vector3.forward);
                    follow.SnapToTarget();
                    yield return null;
                    if (mode == FollowCamera.CameraMode.FirstPerson)
                    {
                        Camera.main.transform.position = facade + new Vector3(-3.55f, 1.6f, .55f);
                        Camera.main.transform.rotation = Quaternion.Euler(35, 0, 0);
                    }
                    SurfaceAudit.Sample(Camera.main, mode.ToString());
                }
                follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                var camera = Camera.main;
                camera.transform.position = facade + new Vector3(-6, 3.7f, 8);
                camera.transform.LookAt(facade + new Vector3(-3.55f, .4f, .8f));
                SurfaceAudit.Sample(camera, "outside");
            }
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);

            var room = GameObject.Find("Seaview Resort - Floor 5").transform.position;
            Vector3 deck = room + new Vector3(-3.55f, 1.025f, GameObject.Find("Seaview Resort - Floor 5")
                .GetComponents<BoxCollider>().Max(box => box.bounds.max.z) - room.z - .69f);
            yield return PressFAt(deck, Vector3.forward);
            yield return new WaitForSeconds(1.18f);
            Check(player.IsHanging && Vector3.Dot(player.TravelFacing, Vector3.back) > .99f,
                $"balcony rail catches both hands at {player.transform.position}, from {deck}");
            SavePortrait(Camera.main, "ledge-balcony");
            Vector3 hangingPosition = player.transform.position;
            Quaternion initialView = follow.transform.rotation;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(player.IsHanging && Vector3.Distance(hangingPosition, player.transform.position) < .001f
                && Quaternion.Angle(initialView, follow.transform.rotation) > 25f,
                "the camera turns independently while both hands stay on the rail");
            int beforeDrop = session.PlayerHealth.Current;
            float releaseHeight = player.transform.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightCtrl));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(!player.IsTraversing && !player.IsGrounded, "release from balcony starts falling");
            yield return new WaitForSeconds(.55f);
            Check(player.BodyVisual.GetComponent<MeshFilter>().sharedMesh.name == "Traveler (fall)",
                "free descent uses the braced falling pose");
            yield return new WaitForSeconds(1.05f);
            float drop = releaseHeight - player.transform.position.y;
            int lost = beforeDrop - session.PlayerHealth.Current;
            Debug.Log($"Balcony fall {drop:F3}m, damage {lost}, recovery {player.FallRecoveryRemaining:F2}s");
            Check(player.IsGrounded && drop > 10f && lost == Mathf.RoundToInt(15f + (drop - 3f) * 7f)
                && player.FallRecoveryRemaining > 5f, "balcony fall injures once using the actual release height");
            float remaining = player.FallRecoveryRemaining;
            session.OpenSettings();
            yield return new WaitForSecondsRealtime(.25f);
            Check(Mathf.Approximately(remaining, player.FallRecoveryRemaining), "pause freezes landing recovery");
            session.CloseSettings();
            session.Restart();
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;
            Check(player.LandingWeight == 0f && player.FallRecoveryRemaining == 0f && session.PlayerHealth.Current == 100, "restart clears fall injury and pose");
            yield return VerifyFallRecovery(session);
            yield return VerifyDoorDamage(session, district);
            session.Restart();
            // Restart can select a lobby spawn. Start the outdoor checks outside before
            // the next frame can take control of the keyboard for the lobby dialogue.
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;
            Check(!upper.IsBroken && !window.IsBroken && GlassBlocks() && !thick.IsBroken,
                "restart restores normal, reinforced and upper storey glass");

            var stairs = district.VerticalAccesses.First(access => access.IsExteriorStair);
            Vector3 landing = new(stairs.BottomPoint.x, stairs.TopPoint.y, stairs.TopPoint.z);
            yield return PressFAt(landing, Vector3.right);
            yield return new WaitForSeconds(1.16f);
            Check(player.IsHanging, $"exterior stair handrail at {landing}");
            SavePortrait(Camera.main, "ledge-stair");
            session.Restart();
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;
            Check(!player.IsHanging && !player.IsTraversing, "restart clears a held rail");

            Vector3 slope = Vector3.Lerp(stairs.BottomPoint, landing, .57f);
            slope.y += 1f;
            player.transform.position = slope;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.62f);
            player.FaceTravel(Vector3.right);
            player.RequestJump();
            yield return new WaitForSeconds(1.18f);
            Check(player.IsHanging, $"sloping rail catches a jump at {slope}, actual {player.transform.position}");
            SavePortrait(Camera.main, "ledge-slope");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(1.2f);
            Check(player.IsGrounded && !player.IsTraversing && Mathf.Abs(player.transform.position.x - slope.x) < .1f,
                "climb returns to the supporting stair treads");
            session.Restart();
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;

            var cliff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cliff.name = "Test cliff";
            cliff.layer = LayerMask.NameToLayer("ArenaCover");
            cliff.transform.position = new Vector3(17.2f, 24f, 0f);
            cliff.transform.localScale = Vector3.one * 4f;
            Vector3 top = cliff.transform.position + new Vector3(0f, 3.025f, 1.42f);
            yield return PressFAt(top, Vector3.forward);
            yield return new WaitForSeconds(1.17f);
            Check(player.IsHanging && player.transform.position.y < top.y - 1.4f, "bare cliff edge supports hanging");
            SavePortrait(Camera.main, "ledge-cliff");
            var occupied = new GameObject("Blocked return", typeof(BoxCollider));
            occupied.layer = cliff.layer;
            occupied.transform.position = top;
            Physics.SyncTransforms();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(player.IsHanging, "blocked climb stays on the edge");
            Destroy(occupied);
            Destroy(cliff);
            session.Restart();
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            yield return null;

            var barrier = FindObjectsByType<BoxCollider>()
                .Where(box => box.name.StartsWith("Movable") && box.size.x > 1.9f && box.size.y < 1.2f)
                .OrderBy(box => box.transform.position.z).ThenBy(box => box.transform.position.x).First();
            yield return VerifyLowVault(barrier.bounds, Vector3.forward, "barricade", true);

            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.1f);
            session.Advance(181f);
            yield return null;
            session.AdvanceToNextMap();
            yield return new WaitForSeconds(.4f);
            Check(session.CurrentTheme == ArenaDistrict.Theme.HarborMarket, "reached the market for the counter vault");
            if (session.CurrentTheme != ArenaDistrict.Theme.HarborMarket)
            {
                Debug.LogError($"Market transition stopped at {player.transform.position}, state={session.State}, elapsed={session.Elapsed}, cinematic={session.IsCinematicPlaying}, lobby={session.IsLobbyScenePlaying}, HP={session.PlayerHealth.Current}");
                yield break;
            }
            var stall = FindObjectsByType<BoxCollider>()
                .First(box => box.name == "Harbor market stall" && box.size.x > 4f && box.bounds.size.x > 4f);
            Bounds clearCounter = stall.bounds;
            clearCounter.center += stall.transform.right * 1.05f;
            yield return VerifyLowVault(clearCounter, stall.transform.forward, "market-counter", false);

            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            Physics.SyncTransforms();
            player.FaceTravel(Vector3.forward);
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
            yield return new WaitForSeconds(.22f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(!player.IsTraversing && !player.IsGrounded && player.transform.position.y > 1.55f,
                "jumping with a clear path still uses the ordinary jump");
        }

        private IEnumerator VerifyFacadeDetails(ArenaDistrict district)
        {
            // The south threshold in a tower has a raised floor directly below a low lintel.
            var tower = GameObject.Find("Tower 25 - Floor 1").transform.position;
            var threshold = district.BuildingDoors.Where(d => !d.IsClosed && Mathf.Abs(d.Target.x - tower.x) < .02f
                && d.Target.z < tower.z).OrderByDescending(d => d.Target.z).First().Target;
            yield return Traverse(threshold - Vector3.forward * 1.5f, threshold + Vector3.forward * 1.5f);
            Check(player.transform.position.z > threshold.z + .75f, "walk through the open tower entrance over its low sill");

            var jammed = district.BuildingDoors.First(door => door.IsJammed);
            var alternate = district.BuildingDoors.Where(door => !door.IsJammed
                    && Mathf.Abs(door.Target.x - jammed.Target.x) < .02f)
                .OrderBy(door => Mathf.Abs(door.Target.z - jammed.Target.z)).First();
            Vector3 inward = Vector3.ProjectOnPlane(alternate.Target - jammed.Target, Vector3.up).normalized;
            yield return PressFAt(jammed.Target - inward * 1.35f, inward);
            Check(jammed.IsClosed && jammed.Prompt == "잔해에 막힌 문"
                && !Clear(jammed.Target - inward * 1.35f, inward, 1.8f), "rubble still blocks the jammed entrance");
            CaptureFacade(jammed.Target, -inward * 3.4f + Vector3.right * 1.15f + Vector3.up);

            Vector3 entry = alternate.Target + inward * 1.5f;
            Vector3 exit = alternate.Target - inward * 1.65f;
            Check(!alternate.IsClosed && Clear(entry, -inward, 2.4f), "the opposite doorway has a clear opening");
            yield return Traverse(entry, exit);
            Check(Vector3.Dot(player.transform.position - alternate.Target, -inward) > .75f,
                $"the opposite entrance admits the player (entry={entry}, exit={exit}, actual={player.transform.position})");
            CaptureFacade(alternate.Target, inward * 3.3f + Vector3.right * 1.25f + Vector3.up, "shop-open");

            var ruin = FindObjectsByType<MeshCollider>()
                .First(collider => collider.name.StartsWith("Collapsed building"));
            Bounds bounds = ruin.sharedMesh.bounds;
            Vector3 start = ruin.transform.TransformPoint(new Vector3(0f, .52f, bounds.min.z - .6f));
            Vector3 forward = ruin.transform.forward;
            Check(ruin.sharedMesh == ruin.GetComponent<MeshFilter>().sharedMesh
                && ruin.Raycast(new Ray(start, forward), out _, bounds.size.z)
                && !ruin.Raycast(new Ray(start + Vector3.up * bounds.max.y, forward), out _, bounds.size.z),
                "broken masonry collides through the standing wall and leaves open air above");
            Vector3 focus = ruin.transform.TransformPoint(new Vector3(0f, 1.7f, bounds.min.z + .9f));
            CaptureFacade(focus, new Vector3(2.9f, 2.8f, -6f), "fractured-wall");
        }

        private static void CaptureFacade(Vector3 focus, Vector3 offset, string label = "shop-blocked")
        {
            var camera = Camera.main;
            var start = new Pose(camera.transform.position, camera.transform.rotation);
            camera.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
            SavePortrait(camera, label);
            camera.transform.SetPositionAndRotation(start.position, start.rotation);
        }

        private IEnumerator VerifyDoorDamage(EncounterSession session, ArenaDistrict district)
        {
            session.Restart();
            var door = district.BuildingDoors.First(item => item.RequiredKey == InventoryItem.ShopKey);
            var from = door.Target - Vector3.forward * 1.35f;
            player.transform.position = from;
            player.FaceTravel(Vector3.forward);
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.FirstPerson, false);
            follow.SnapToTarget();
            yield return PressFAt(from, Vector3.forward);
            Check(player.IsTraversing && door.IsClosed, "trying a locked handle starts before feedback");
            yield return new WaitForSeconds(.60f);
            Check(!player.IsTraversing && door.Health == 45 && door.IsClosed, "a locked panel resists bare hands");
            session.Weapons.TryAcquire(session.Weapons.Club);
            if (session.Weapons.IsUnarmed) session.Weapons.SwitchWeapon();
            yield return PressFAt(from, Vector3.forward);
            yield return new WaitForSeconds(.61f);
            door.Toggle();
            Check(door.Health == 30 && door.IsClosed && !door.IsMoving, "first-person strike jams the hinges");
            yield return PressFAt(from, Vector3.forward);
            yield return new WaitForSeconds(.61f);
            Check(door.Health == 15 && !door.IsBroken, "two strikes do not allow walking through");
            // Exercise both outcomes without depending on the session's random sequence.
            var state = UnityEngine.Random.state;
            bool sawSolid = false;
            try
            {
                UnityEngine.Random.InitState(121);
                for (int i = 0; i < 64; i++)
                {
                    door.Reset();
                    door.Damage(30, playerStrike: true);
                    sawSolid |= !door.HasOpening;
                    Physics.SyncTransforms();
                    Check(!ArenaCover.CanTraverse(from, from + Vector3.forward * 2.6f),
                        "a damaged panel still blocks normal movement");
                    if (!door.HasOpening) Check(!player.TryPassDoor(door), "a narrow fracture rejects passage");
                    if (sawSolid && door.HasOpening) break;
                }
            }
            finally { UnityEngine.Random.state = state; }
            Check(sawSolid && door.HasOpening, "both kinds of second strike are possible");
            yield return PressFAt(from, Vector3.forward);
            yield return new WaitForSeconds(1f);
            Check(door.HasOpening && player.transform.position.z > door.Target.z + .6f,
                "F crosses the opening without destroying the frame");
            door.Damage(15, playerStrike: true);
            Check(door.IsBroken && ArenaCover.CanTraverse(from, from + Vector3.forward * 2.6f),
                "final strike clears the passage");
            follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            session.Restart();
            Check(!door.HasOpening && !door.IsDamaged && door.IsClosed && door.Locked, "restart repairs the door");
        }

        private IEnumerator VerifyLowVault(Bounds bounds, Vector3 heading, string label, bool verifyBlocked)
        {
            float halfDepth = bounds.extents.z;
            Vector3 start = bounds.center - heading * (halfDepth + .76f);
            start.y = bounds.min.y + 1.025f;
            Vector3 destination = bounds.center + heading * (halfDepth + .68f);
            destination.y = start.y;
            player.transform.position = start;
            player.FaceTravel(heading);
            Physics.SyncTransforms();
            Camera.main.GetComponent<FollowCamera>().SnapToTarget();
            yield return null;
            if (verifyBlocked)
            {
                var blocker = LandingBlocker(destination);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
                yield return new WaitForSeconds(.15f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(!player.IsTraversing && player.IsGrounded, "blocked barricade landing prevents vaulting");
                Destroy(blocker);
                yield return new WaitForSeconds(.1f);
                Physics.SyncTransforms();
            }

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
            yield return new WaitForSeconds(.36f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(player.IsTraversing && !player.IsGrounded, $"jump input vaults the {label}");
            SavePortrait(Camera.main, label + "-vault");
            yield return new WaitForSeconds(.46f);
            Check(Vector3.Distance(player.transform.position, destination) < .24f && player.IsGrounded,
                $"lands on the far side of the {label} (actual={player.transform.position})");
        }

        private GameObject LandingBlocker(Vector3 position)
        {
            var blocker = new GameObject("Vault landing obstruction", typeof(BoxCollider));
            blocker.layer = LayerMask.NameToLayer("ArenaCover");
            blocker.transform.position = position;
            return blocker;
        }

        private IEnumerator PressFAt(Vector3 point, Vector3 faceDirection)
        {
            player.transform.position = point;
            player.FaceTravel(faceDirection);
            Physics.SyncTransforms();
            // Allow the capsule to settle on the surface before testing a grounded interaction.
            yield return new WaitForSeconds(.1f);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Physics.SyncTransforms();
            yield return null;
        }

        private IEnumerator WalkThrough(Vector3 threshold, Vector3 direction)
        {
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.position = threshold - direction * .75f;
            player.FaceTravel(direction);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            float deadline = Time.time + 1.3f;
            while (Time.time < deadline && Vector3.Dot(player.transform.position - threshold, direction) < .56f)
                yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(Vector3.Dot(player.transform.position - threshold, direction) > .50f,
                $"walking through door {threshold} toward {direction}, ended at {player.transform.position}");
        }

        internal static IEnumerator VerifyLobbyDialogue(EncounterSession session, Keyboard keyboard)
        {
            Vector3 start = session.Player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(3.3f);
            if (!session.IsLobbyScenePlaying || session.Elapsed != 0f || session.Player.transform.position != start)
                Debug.LogError("Lobby dialogue must wait for acknowledgement with movement and survival time stopped");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            if (session.IsLobbyScenePlaying) Debug.LogError("Enter should close the completed lobby line");
        }

        private IEnumerator Traverse(Vector3 entry, Vector3 exit)
        {
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            Vector3 planar = Vector3.ProjectOnPlane(exit - entry, Vector3.up);
            Quaternion facing = planar.sqrMagnitude > .001f ? Quaternion.LookRotation(planar.normalized) : Quaternion.identity;
            player.transform.SetPositionAndRotation(entry, facing);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            float elapsed = 0f;
            while (elapsed < 3.4f && Vector3.Distance(player.transform.position, exit) > .65f)
            {
                yield return new WaitForSeconds(.1f);
                elapsed += .1f;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(Mathf.Abs(player.transform.position.y - exit.y) < .35f && player.IsGrounded,
                $"walking stairs reaches the landing height at {exit} (actual={player.transform.position})");
        }

        private IEnumerator VerifyLadder(ArenaDistrict.VerticalAccess ladder)
        {
            Vector3 towardRoof = Vector3.ProjectOnPlane(ladder.TopPoint - ladder.BottomPoint, Vector3.up).normalized;
            var blocker = new GameObject("Ladder landing obstruction", typeof(BoxCollider));
            blocker.layer = LayerMask.NameToLayer("ArenaCover");
            blocker.transform.position = ladder.TopPoint;
            yield return PressFAt(ladder.BottomPoint, towardRoof);
            Check(!player.IsTraversing, "a blocked roof prevents starting the climb");
            Destroy(blocker);
            yield return null;

            yield return PressFAt(ladder.BottomPoint, towardRoof);
            Check(player.IsTraversing, "using the exterior ladder grips it");
            yield return new WaitForSeconds(.5f);
            Check(Vector3.Distance(player.transform.position, ladder.BottomPoint) < .04f, "a held ladder stays still without input");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Vector3 paused = player.transform.position;
            yield return new WaitForSeconds(.5f);
            Check(paused.y > ladder.BottomPoint.y + 1f && Vector3.Distance(paused, player.transform.position) < .04f,
                "up input climbs and releasing it stops midway");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
            yield return new WaitForSeconds(.5f);
            Check(player.IsTraversing && player.transform.position.y < paused.y - .5f, "down input reverses direction midway");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            bool stayedOutside = true;
            bool crossedRoof = false;
            bool captured = false;
            float deadline = Time.time + 9f;
            while (player.IsTraversing && Time.time < deadline)
            {
                Vector3 position = player.transform.position;
                float inward = Vector3.Dot(position - ladder.BottomPoint, towardRoof);
                if (inward > .12f && position.y < ladder.TopPoint.y - .05f) stayedOutside = false;
                if (inward > .85f && position.y > ladder.TopPoint.y + .55f) crossedRoof = true;
                if (!captured && position.y > Mathf.Lerp(ladder.BottomPoint.y, ladder.TopPoint.y, .5f))
                {
                    SavePortrait(Camera.main, "exterior-ladder");
                    captured = true;
                }
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(stayedOutside && crossedRoof, "ascent stays outside until above the parapet");
            Check(Vector3.Distance(player.transform.position, ladder.TopPoint) < .15f && player.IsGrounded,
                $"ladder ascent lands on the roof (actual={player.transform.position})");

            yield return PressFAt(ladder.TopPoint, -towardRoof);
            Check(player.IsTraversing, "using the exterior ladder from the roof grips it");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
            stayedOutside = true;
            deadline = Time.time + 9f;
            while (player.IsTraversing && Time.time < deadline)
            {
                Vector3 position = player.transform.position;
                if (Vector3.Dot(position - ladder.BottomPoint, towardRoof) > .12f && position.y < ladder.TopPoint.y - .05f)
                    stayedOutside = false;
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(stayedOutside && Vector3.Distance(player.transform.position, ladder.BottomPoint) < .15f && player.IsGrounded,
                $"ladder descent follows the outside wall to the ground (actual={player.transform.position})");
        }

        private IEnumerator VerifyBrokenLadder(ArenaDistrict.VerticalAccess ladder)
        {
            Vector3 inward = Vector3.ProjectOnPlane(ladder.TopPoint - ladder.BottomPoint, Vector3.up).normalized;
            yield return PressFAt(ladder.BottomPoint, inward);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(4.1f);
            Vector3 lowerStop = player.transform.position;
            yield return new WaitForSeconds(.5f);
            Check(player.IsTraversing && lowerStop.y > ladder.BottomPoint.y + .8f
                && lowerStop.y < ladder.TopPoint.y - 1f && Vector3.Distance(lowerStop, player.transform.position) < .04f,
                "holding up stops below a broken ladder section");
            SavePortrait(Camera.main, "broken-exterior-ladder");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
            yield return new WaitForSeconds(.14f);
            Vector3 jumping = player.transform.position;
            Check(!player.IsTraversing && !player.IsGrounded && jumping.y > lowerStop.y + .25f
                && Vector3.Dot(jumping - lowerStop, -inward) > .30f, "jumping detaches upward and away from the ladder");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(1.4f);

            yield return PressFAt(ladder.TopPoint, -inward);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
            yield return new WaitForSeconds(5f);
            Vector3 upperStop = player.transform.position;
            yield return new WaitForSeconds(.5f);
            Check(player.IsTraversing && upperStop.y > lowerStop.y + 1f && upperStop.y < ladder.TopPoint.y - .5f
                && Vector3.Distance(upperStop, player.transform.position) < .04f, "holding down stops above the same gap");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(1.6f);
            // Clear fall-injury slowness from the deliberate ladder drop before testing exterior stairs.
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(PlayerController).GetProperty("FallRecoveryRemaining")?.SetValue(player, 0f);
            typeof(PlayerController).GetField("injurySpeed", any)?.SetValue(player, 1f);
        }

        private IEnumerator VerifyExteriorStairs(ArenaDistrict.VerticalAccess stairs, bool orbit = false)
        {
            Vector3 roofCorner = new Vector3(stairs.BottomPoint.x, stairs.TopPoint.y, stairs.TopPoint.z);
            string direction = roofCorner.z > stairs.BottomPoint.z ? "north" : "south";
            string Label(string leg) => orbit ? $"stairs-{direction}-{leg}" : null;
            player.transform.position = stairs.BottomPoint;
            Physics.SyncTransforms();
            yield return WalkToward(roofCorner, 5f, Label("up"));
            Check(!player.IsTraversing && Mathf.Abs(player.transform.position.y - roofCorner.y) < .25f,
                $"exterior stairs reach their landing with movement only (actual={player.transform.position})");
            SavePortrait(Camera.main, "exterior-stair-landing");
            CaptureFacade(roofCorner - Vector3.up, new Vector3(2.3f, 2f, -2.6f * Mathf.Sign(roofCorner.z - stairs.BottomPoint.z)),
                "exterior-roof-joint");
            CaptureFacade((stairs.BottomPoint + roofCorner) * .5f, new Vector3(10f, 2f, 3f), "exterior-stair-wall");
            yield return WalkToward(stairs.TopPoint, 2f, Label("onto"));
            Check(Vector3.Distance(player.transform.position, stairs.TopPoint) < .45f && player.IsGrounded,
                "the exterior landing connects to the roof");
            yield return WalkToward(roofCorner, 2f, Label("off"));
            yield return WalkToward(stairs.BottomPoint, 5f, Label("down"));
            Check(Vector3.Distance(player.transform.position, stairs.BottomPoint) < .45f && player.IsGrounded,
                $"the exterior stairs can be walked down (actual={player.transform.position})");
        }

        // PlayerController finishes the stair pose in LateUpdate, after coroutine updates.
        private System.Action sampleSoles;
        private void LateUpdate() => sampleSoles?.Invoke();

        private IEnumerator WalkToward(Vector3 target, float seconds, string orbit = null)
        {
            var follow = Camera.main.GetComponent<FollowCamera>();
            player.FaceTravel(Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up));
            if (orbit != null) follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            follow.SnapToTarget();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            var yaw = typeof(FollowCamera).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            float initial = (float)yaw.GetValue(follow);
            float distance = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude;
            bool checkFeet = orbit == null && Mathf.Abs(target.y - player.transform.position.y) > 1f;
            int samples = 0, supported = 0;
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            var vertices = new List<Vector3>();
            int frames = 0;
            float deadline = Time.time + seconds;
            void SampleSoles()
            {
                float fraction = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude / distance;
                if (fraction <= .18f || fraction >= .82f) return;
                samples++;
                body.sharedMesh.GetVertices(vertices);
                Vector3 left = Vector3.up * 100f, right = left;
                foreach (Vector3 vertex in vertices)
                {
                    if (vertex.y > -.45f) continue;
                    Vector3 point = body.transform.TransformPoint(vertex);
                    if (vertex.x < 0f && point.y < left.y) left = point;
                    if (vertex.x >= 0f && point.y < right.y) right = point;
                }
                if (OnTread(left) || OnTread(right)) supported++;
            }
            if (checkFeet) sampleSoles = SampleSoles;
            while (Time.time < deadline && Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).magnitude > .17f)
            {
                if (orbit != null)
                {
                    Vector3 delta = target - player.transform.position;
                    float remaining = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
                    float angle = initial + 360f * Mathf.Clamp01(1f - remaining / distance);
                    yaw.SetValue(follow, angle);
                    float relative = (Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg - angle) * Mathf.Deg2Rad;
                    var keys = new List<Key>(2);
                    if (Mathf.Abs(Mathf.Sin(relative)) > .383f) keys.Add(Mathf.Sin(relative) > 0f ? Key.D : Key.A);
                    if (Mathf.Abs(Mathf.Cos(relative)) > .383f) keys.Add(Mathf.Cos(relative) > 0f ? Key.W : Key.S);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
                    if (frames % 6 == 0) SavePortrait(Camera.main, $"{orbit}-{frames:D3}");
                    frames++;
                }
                yield return null;
            }
            sampleSoles = null;
            if (checkFeet) Debug.Log($"Stair contact after posing: {supported}/{samples}");
            if (orbit != null) Debug.Log($"Orbit {orbit} frames={frames} target={target} actual={player.transform.position}");
            if (checkFeet) Check(samples > 0 && supported * 2 > samples,
                $"a boot stays within 3 cm of the stair surface on most frames ({supported}/{samples})");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            bool OnTread(Vector3 sole) =>
                Physics.Raycast(sole + Vector3.up * .15f, Vector3.down, out var hit, .3f, cover, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(sole.y - hit.point.y) < .03f;
        }

        private bool Clear(Vector3 start, Vector3 direction, float distance) =>
            !Physics.SphereCast(start, .23f, direction, out _, distance, cover, QueryTriggerInteraction.Ignore);

        private void Check(bool condition, string message)
        {
            if (!condition) Debug.LogError("Building layout verification: " + message);
        }

        private static void SavePortrait(Camera camera, string name)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var target = RenderTexture.GetTemporary(480, 854, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(480, 854, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 480, 854), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
        }
    }

    public sealed class ResortStreetProbe : MonoBehaviour
    {
        private bool failed;
        private int cover;
        private Keyboard keyboard;
        private PlayerController player;

        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;

        private void ObserveLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")
                && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            player = session.Player;
            cover = 1 << LayerMask.NameToLayer("ArenaCover");
            session.StartNewEscape();
            yield return null;
            session.SkipIntro();
            yield return new WaitForSeconds(1f);

            var lobby = GameObject.Find("Seaview Resort - Floor 1");
            Vector3 hotel = lobby.transform.position;
            Vector3 hotelSize = lobby.GetComponent<BoxCollider>().size;
            var follow = Camera.main.GetComponent<FollowCamera>();

            // 1. Verify pool terrace does not overlap the south canopy west pier.
            var pool = lobby.transform.Find("Resort pool terrace");
            Check(pool != null, "resort pool terrace exists");
            if (pool != null)
            {
                Bounds poolBounds = pool.GetComponent<BoxCollider>().bounds;
                float canopyWestPierMinX = hotel.x - 2.43f - .19f;
                Check(poolBounds.max.x < canopyWestPierMinX - .05f,
                    $"pool terrace east edge ({poolBounds.max.x:F2}) clears south canopy west pier ({canopyWestPierMinX:F2})");
            }
            Check(GameObject.Find("Resort street paving") != null, "resort street paving exists");
            Check(GameObject.Find("Resort street crosswalk 1") != null && GameObject.Find("Resort street crosswalk 6") != null,
                "resort street crosswalks exist");

            // 2. Walk out the south lobby exit across the entry apron and crosswalk.
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(hotel + new Vector3(0f, 1.025f, -hotelSize.z * .5f + .6f), Quaternion.Euler(0f, 180f, 0f));
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-south-exit");
            Check(session.IsLobbyScenePlaying, "first arrival in the lobby starts a look around");
            yield return BuildingLayoutProbe.VerifyLobbyDialogue(session, keyboard);
            yield return Walk(Key.W, 3.2f);
            Check(player.transform.position.z < 2.0f, $"walking south from lobby crosses apron onto south street (z={player.transform.position.z:F2})");

            // 3. Overview of the SW corner & south pool terrace (pool, canopy pier, generator, lamp, crosswalks).
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            player.transform.position = new Vector3(11.5f, 1.025f, 5.5f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-sw-corner");
            Check(Clear(new Vector3(6.0f, 1.0f, 6.0f), Vector3.forward, 15.0f),
                "west resort sidewalk is unobstructed from SW corner to north crosswalk");
            Check(Clear(new Vector3(6.2f, 1.0f, 4.9f), Vector3.right, 8.2f),
                "south resort sidewalk curb lane is clear from SW corner to south entry apron");

            // 4. Walk out the north lobby exit across the north apron and crosswalk.
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(hotel + new Vector3(0f, 1.025f, hotelSize.z * .5f - .6f), Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-north-exit");
            yield return Walk(Key.W, 3.2f);
            Check(player.transform.position.z > 32.0f, $"walking north from lobby crosses apron onto north street (z={player.transform.position.z:F2})");

            // 5. Walk the west street detour around the road depression and overturned car.
            Check(GameObject.Find("Wrecked car 1") != null, "west street overturned car remains in place");
            Check(GameObject.Find("Street club chest") != null, "street club chest exists along west sidewalk");
            player.transform.SetPositionAndRotation(new Vector3(5.6f, 1.025f, 8.2f), Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-west-detour");
            yield return Walk(Key.W, 4.0f);
            Check(player.transform.position.z > 18.0f, $"walking north along west sidewalk detours cleanly past depression and club chest (z={player.transform.position.z:F2})");
            Check(Clear(new Vector3(-4.1f, 1.0f, 8.5f), Vector3.forward, 11.5f),
                "west lane outside overturned car provides a clear alternate detour");

            // 6. Check east street crosswalk and split-building alley sightline.
            Check(Clear(new Vector3(28.5f, 1.0f, 17.2f), Vector3.right, 11.5f),
                "east resort crosswalk is unobstructed");
            player.transform.SetPositionAndRotation(new Vector3(27.8f, 1.025f, 12.0f), Quaternion.Euler(0f, 20f, 0f));
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-east-sidewalk");

            // Block 13 (-51.6, -17.2) is a split building with a 3.2m central alley.
            Vector3 alleyMouth = new Vector3(-51.6f, 1.025f, -26.5f);
            Check(Clear(alleyMouth, Vector3.forward, 18.0f), "split-building alley has an unobstructed sightline and passage");
            player.transform.SetPositionAndRotation(alleyMouth, Quaternion.identity);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "street-alley-sightline");

            Camera camera = follow.GetComponent<Camera>();
            VerifyWreckCover(camera, session.Ground);
            VerifyShorelineSpacing(camera);
            Debug.Log(failed ? "Resort street verification failed" : "Resort street verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private void VerifyWreckCover(Camera camera, Collider road)
        {
            var wrecks = FindObjectsByType<MeshCollider>()
                .Where(collider => collider.name.StartsWith("Wrecked car ", System.StringComparison.Ordinal)).ToArray();
            foreach (var wreck in wrecks)
            {
                Mesh mesh = wreck.sharedMesh;
                float minimumGap = float.PositiveInfinity;
                int groundedCorners = 0;
                foreach (Vector3 vertex in mesh.vertices)
                {
                    if (vertex.y > mesh.bounds.min.y + .1f) continue;
                    Vector3 point = wreck.transform.TransformPoint(vertex);
                    if (!road.Raycast(new Ray(point + Vector3.up * 2f, Vector3.down), out var ground, 4f)) continue;
                    float gap = point.y - ground.point.y;
                    minimumGap = Mathf.Min(minimumGap, gap);
                    if (Mathf.Abs(gap) < .04f)
                    {
                        int corner = (vertex.x > 0f ? 1 : 0) + (vertex.z > 0f ? 2 : 0);
                        groundedCorners |= 1 << corner;
                    }
                }
                bool touchesRoad = mesh.name == "Overturned car" ? groundedCorners != 0 : groundedCorners == 15;
                Check(touchesRoad && minimumGap >= -.03f,
                    $"{wreck.name} sits on the street surface (gap {minimumGap:F3}, contacts {groundedCorners})");
            }
            var variants = wrecks.GroupBy(collider => collider.sharedMesh.name).ToArray();
            Check(variants.Length == 3, $"street includes all three wreck variants (found {variants.Length})");
            foreach (var variant in variants)
            {
                var wreck = variant.OrderBy(collider => collider.name).First();
                Mesh visible = wreck.GetComponent<MeshFilter>().sharedMesh;
                Check(visible == wreck.sharedMesh && (cover & (1 << wreck.gameObject.layer)) != 0,
                    $"{variant.Key} uses the visible mesh for cover");
                Bounds bounds = visible.bounds;
                Vector3 across = wreck.transform.right;
                Vector3 center = wreck.transform.TransformPoint(new Vector3(bounds.center.x, .55f, bounds.center.z));
                Vector3 start = center + across * (bounds.extents.x + 1f);
                float span = (bounds.extents.x + 1f) * 2f;
                var ray = new Ray(start, -across);
                Check(wreck.Raycast(ray, out _, span) && wreck.Raycast(new Ray(start - across * span, across), out _, span),
                    $"{variant.Key} stops a line of fire across the body from both sides");
                Vector3 foot = start - Vector3.up * .52f;
                Check(Physics.CapsuleCast(foot + Vector3.up * .48f, foot + Vector3.up * 1.41f, .48f,
                        -across, out var hit, span * .5f, cover, QueryTriggerInteraction.Ignore) && hit.collider == wreck,
                    $"{variant.Key} stops the player-sized capsule at the visible body");
                Check(!wreck.Raycast(new Ray(start + Vector3.up * bounds.max.y, -across), out _, span),
                    $"{variant.Key} leaves the shot above the silhouette clear");

                Vector3 focus = wreck.transform.TransformPoint(bounds.center);
                float side = variant.Key == "Overturned car" ? -1f : 1f;
                Vector3 eye = focus + wreck.transform.TransformDirection(new Vector3(side * 4.8f, 2f, 4.4f));
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                SavePortrait(camera, variant.Key.ToLowerInvariant().Replace(' ', '-'));
            }
        }

        private void VerifyShorelineSpacing(Camera camera)
        {
            var renderers = FindObjectsByType<MeshRenderer>();
            var vegetation = renderers.Where(item => item.name is "Sheltering shrubs" or "Park tree").ToArray();
            Transform scenery = GameObject.Find("Mountains, tunnel and sea").transform;
            var coast = scenery.GetComponentsInChildren<MeshRenderer>()
                .Where(item => item.name is "Beach parasol" or "Park bench").ToArray();
            Check(coast.Length == 6, "shoreline includes four parasols and two benches");
            foreach (var fixture in coast.Concat(renderers.Where(item => item.name == "Beach parasol"
                && !item.transform.IsChildOf(scenery))))
            {
                Bounds clearance = fixture.bounds;
                clearance.Expand(new Vector3(.2f, 0f, .2f));
                Check(!vegetation.Any(item => clearance.Intersects(item.bounds)),
                    $"{fixture.name} at {fixture.transform.position} has space around it");
            }
            foreach (var fixture in coast)
                Check(!coast.Any(other => other != fixture && fixture.bounds.Intersects(other.bounds)),
                    $"{fixture.name} at {fixture.transform.position} clears the neighboring furniture");

            var east = coast.FirstOrDefault(item => item.name == "Beach parasol" && item.transform.position.x > 100f
                && item.transform.position.z < 0f);
            if (east == null) return;
            Vector3 focus = east.bounds.center;
            Vector3 eye = focus + new Vector3(-7f, 3f, 4f);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            SavePortrait(camera, "east-shore-parasol");
        }

        private IEnumerator Walk(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private bool Clear(Vector3 start, Vector3 direction, float distance) =>
            !Physics.SphereCast(start, .23f, direction, out _, distance, cover, QueryTriggerInteraction.Ignore);

        private void Check(bool condition, string message)
        {
            if (!condition) Debug.LogError("Resort street verification: " + message);
        }

        private static void SavePortrait(Camera camera, string name)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var target = RenderTexture.GetTemporary(480, 854, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(480, 854, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 480, 854), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
        }
    }

    [DefaultExecutionOrder(30000)]
    public sealed class IntroPhoneProbe : MonoBehaviour
    {
        private bool failed;
        private Keyboard keyboard;
        private string wakeShot;
        private System.Action inspectGrip;

        // Match the rendered pose, including the face overlay and the camera's LateUpdate.
        private void LateUpdate()
        {
            inspectGrip?.Invoke();
            if (wakeShot == null) return;
            SaveFrame(Camera.main, wakeShot, 960, 540);
            wakeShot = null;
        }

        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;

        private void ObserveLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")
                && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            var player = session.Player;
            var cam = Camera.main;
            yield return InspectEarthquake(session);
            session.StartNewEscape();
            yield return InspectWakeUp(session, player);
            foreach (float age in new[] { .75f, 2f })
            {
                session.StartNewEscape();
                yield return ReadRoomLine();
                yield return InspectEarlyAdvance(player, cam, age);
            }
            session.StartNewEscape();
            yield return ReadRoomLine();
            yield return InspectStretch(player, cam);

            var district = FindAnyObjectByType<ArenaDistrict>();
            var tv = typeof(ArenaDistrict).GetProperty("TvIsOn",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Check(!(bool)tv.GetValue(district), "the TV stays dark through the full stretch");
            yield return new WaitForSeconds(3.96f);
            Check((bool)tv.GetValue(district), "the TV turns on after stretching without input");
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object dialogue = typeof(EncounterSession).GetField("openingDialogue", hidden).GetValue(session);
            string Visible() => (string)dialogue.GetType().GetProperty("Visible", hidden).GetValue(dialogue);
            string news = Visible();
            Check(news.StartsWith("긴급") && !news.EndsWith("—"), "the news appears progressively");
            yield return PressEnter();
            Check(Visible().EndsWith("—"), "Enter reveals the rest of the news before advancing");
            yield return PressEnter();
            yield return new WaitForSeconds(.12f);
            string partial = Visible();
            session.OpenSettings();
            for (int i = 0; i < 15; i++) yield return null;
            Check(partial.StartsWith("헉") && partial.Length < 14 && partial == Visible(), "settings pause typing");
            session.CloseSettings();
            yield return PressKey(Key.Space);
            Check(Visible() == "헉 저긴 여기 주변 아닌가?", "Space completes the reaction");
            yield return PressEnter();
            yield return new WaitForSeconds(.25f);
            var answeredProp = typeof(PlayerController).GetProperty("HasAnsweredPhone",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Check(session.IntroPlaying && !(bool)answeredProp.GetValue(player), "intro step 3 begins phone draw before answering");

            var desk = GameObject.Find("501 Smartphone");
            var phone = player.BodyVisual.Find("Intro Smartphone").GetComponent<MeshRenderer>();
            Check(desk != null && !phone.enabled, "ring starts on the desk");
            yield return new WaitForSeconds(.65f);
            SaveFrame(cam, "phone-1-ring", 960, 540);
            yield return new WaitForSeconds(.68f);
            Check(desk.activeSelf && !phone.enabled, "phone stays on desk until contact");
            SaveFrame(cam, "phone-2-grip", 960, 540);
            yield return new WaitForSeconds(.45f);
            Check(!desk.activeSelf && phone.enabled, "only the phone in hand is visible");
            SaveFrame(cam, "phone-3-lift", 960, 540);
            yield return new WaitForSeconds(.8f);
            Check((bool)answeredProp.GetValue(player), "phone reaches ear and marks call answered");
            SaveFrame(cam, "phone-4-ear", 960, 540);
            Vector3 ear = phone.transform.localPosition;
            yield return PressEnter();
            Check(Visible().EndsWith("오십—"), "first input reveals the embassy line at the ear");
            yield return PressEnter();
            yield return new WaitForSeconds(.78f);
            Check(phone.enabled && (phone.transform.localPosition - ear).sqrMagnitude < .0001f,
                "phone stays at ear throughout reply");
            SaveFrame(cam, "phone-5-reply", 960, 540);

            // Complete intro and confirm clean exit.
            yield return PressEnter();
            yield return new WaitForSeconds(.2f);
            Check(!session.IntroPlaying, "advancing past reply ends the intro cleanly");
            var outfit = GameObject.Find("Loot - 외출복");
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            var sleepwear = body.sharedMesh;
            player.transform.position = outfit.transform.position + new Vector3(0f, 1.02f, -.75f);
            player.FaceTravel(Vector3.forward);
            Physics.SyncTransforms();
            yield return null;
            yield return PressKey(Key.G);
            Check(!outfit.activeSelf && body.sharedMesh != sleepwear, "G picks up and equips the outfit");
            var worn = typeof(PlayerController).GetField("worn",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int Worn() => System.Convert.ToInt32(worn.GetValue(player));
            Check(Worn() == 6, "outfit equips jacket and trousers only");
            yield return PressKey(Key.I);
            yield return PressKey(Key.Digit4);
            Check(Worn() == 6, "uncollected shoes cannot be equipped");
            yield return PressKey(Key.Digit2);
            Check(Worn() == 4, "removing jacket keeps trousers");
            yield return PressKey(Key.Digit3);
            Check(Worn() == 0, "both pieces can be removed");
            yield return PressKey(Key.Digit2);
            yield return PressKey(Key.I);
            Check(Worn() == 2 && session.IsRunning, "jacket can be worn independently");

            // Inside the close pickup radius, turning away must still hide and disable G.
            var shoes = GameObject.Find("Loot - 운동화");
            var shoePoint = shoes.GetComponent<MeshRenderer>().bounds.center;
            player.transform.position = new Vector3(shoePoint.x - .22f, player.transform.position.y, shoePoint.z);
            player.FaceTravel(Vector3.left);
            Physics.SyncTransforms();
            yield return null;
            var pickup = typeof(EncounterSession).GetProperty("ShowsPickupControl", hidden);
            Check(!(bool)pickup.GetValue(session), "nearby shoes behind the traveler have no pickup control");
            yield return PressKey(Key.G);
            Check(shoes.activeSelf && Worn() == 2, "G cannot collect shoes behind the traveler");
            player.FaceTravel(Vector3.right);
            yield return null;
            Check((bool)pickup.GetValue(session), "turning toward the shoes restores the pickup control");
            yield return PressKey(Key.G);
            Check(!shoes.activeSelf, "G collects the same shoes in front");
            session.StartNewEscape();
            session.SkipIntro();
            yield return null;
            Check(Worn() == 0 && outfit.activeSelf && !desk.activeSelf && !phone.enabled, "skip restores loose clothing and clears the phone");

            Debug.Log(failed ? "Intro phone verification failed" : "Intro phone verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private IEnumerator InspectEarthquake(EncounterSession session)
        {
            var quake = session.GetComponentsInChildren<AudioSource>().Single(a => a.name == "Opening earthquake").clip;
            Check(quake != null && quake.channels == 2 && Mathf.Abs(quake.length - 3.8f) < .02f,
                "the stereo earthquake is assigned to the opening source");
            Light RoomLamp() => FindObjectsByType<Light>()
                .First(lamp => lamp.name == "Fixed room light"
                    && (lamp.transform.position - session.CurrentBuilding.CeilingCenter).sqrMagnitude < .001f);
            yield return new WaitForSeconds(.25f);
            Check(session.State == EncounterSession.SessionState.Ready && !RoomLamp().enabled,
                "the earthquake starts with the room light off");
            session.OpenSettings();
            yield return new WaitForSeconds(4.2f);
            Check(session.State == EncounterSession.SessionState.Ready && !session.WaitingForQuakeReaction,
                "settings hold the earthquake");
            session.CloseSettings();
            yield return new WaitForSeconds(quake.length - .25f);
            Check(!RoomLamp().enabled && !session.WaitingForQuakeReaction && !session.IntroPlaying,
                "the room and dialogue stay dark until the rumble ends");
            yield return new WaitForSeconds(.4f);
            Check(session.WaitingForQuakeReaction && !RoomLamp().enabled, "the reaction appears in the dark");
            yield return new WaitForSeconds(2.5f);
            Check(session.WaitingForQuakeReaction && !session.Player.enabled && !session.IntroPlaying
                && session.Elapsed == 0f && session.ActiveCount == 0 && !RoomLamp().enabled,
                "the reaction waits for input without waking or advancing combat");
            session.OpenSettings();
            yield return PressEnter();
            Check(session.WaitingForQuakeReaction && !RoomLamp().enabled, "settings do not advance the dialogue");
            session.CloseSettings();
            yield return PressKey(Key.Space);
            Check(session.IntroPlaying && !session.WaitingForQuakeReaction, "Space starts the light transition");
            var lamp = RoomLamp();
            yield return new WaitForSeconds(.25f);
            float first = lamp.intensity;
            yield return new WaitForSeconds(.18f);
            float dip = lamp.intensity;
            yield return new WaitForSeconds(.32f);
            float second = lamp.intensity;
            yield return new WaitForSeconds(.21f);
            float midway = lamp.intensity;
            Debug.Log($"Opening lamp peaks and dips {first:F3}, {dip:F3}, {second:F3}, {midway:F3}");
            Check(lamp.enabled && first > dip + .4f && second > first && second > midway + .5f
                && midway > dip && session.Player.IsResting, "two distinct flickers precede waking");
            session.OpenSettings();
            // PlayerVision applies the last Update's brightness in LateUpdate.
            yield return null;
            float paused = lamp.intensity;
            for (int i = 0; i < 12; i++) yield return null;
            Check(Mathf.Approximately(lamp.intensity, paused), "settings freeze the light transition");
            session.CloseSettings();
            yield return new WaitForSeconds(1.3f);
            Check(lamp.intensity > midway && session.Player.IsResting && session.Elapsed == 0f
                && session.ActiveCount == 0, "the room lights up before waking with combat stopped");
            session.ReturnToTitle();
            yield return null;
            yield return null;
            Check(!RoomLamp().enabled && !session.WaitingForQuakeReaction, "starting over resets the opening");
            yield return PressEnter();
            Check(session.WaitingForQuakeReaction && !RoomLamp().enabled, "Enter skips only the earthquake");
            yield return PressEnter();
            Check(session.WaitingForQuakeReaction && !session.IntroPlaying, "the first Enter completes the typed reaction");
            yield return PressEnter();
            Check(session.IntroPlaying && !session.WaitingForQuakeReaction, "Enter continues the reaction");
            yield return PressEnter();
            yield return null;
            Check(RoomLamp().enabled && RoomLamp().intensity > 2f && session.Player.IsResting,
                "a separate Enter skips only the light transition");
        }

        private IEnumerator ReadRoomLine()
        {
            yield return new WaitForSeconds(6.55f);
            yield return PressEnter();
        }

        private IEnumerator InspectWakeUp(EncounterSession session, PlayerController player)
        {
            var cover = GameObject.Find("Bed blanket").GetComponent<MeshFilter>();
            var blanket = cover.sharedMesh;
            float covered = blanket.bounds.max.z;
            var shots = new Queue<float>(new[] { .4f, 1.25f, 1.75f, 2.12f, 2.6f, 3f, 3.4f, 3.94f,
                4.4f, 4.54f, 4.82f, 5.35f });
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            var bed = GameObject.Find("House bed").transform;
            // Read the rendered trouser rings, not the targets used by the animation.
            var field = typeof(PlayerController).GetField("wakeRig",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var vertices = new List<Vector3>();
            (int leg, int sock, int end)[] parts = null;
            float minThigh = 1f, maxThigh = 0f, minShin = 1f, maxShin = 0f;
            float peakAnkleStep = 0f, minAnkle = 1f, maxSoleGap = 0f;
            float toeClearance = float.MaxValue;
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var clock = typeof(EncounterSession).GetField("introStepElapsed", hidden);
            float WakeTime() => (float)clock.GetValue(session);
            var text = typeof(EncounterSession).GetField("openingDialogue", hidden).GetValue(session);
            string Visible() => (string)text.GetType().GetProperty("Visible", hidden).GetValue(text);
            Quaternion Head() => (Quaternion)field.FieldType.GetProperty("Head", hidden).GetValue(field.GetValue(player));
            var cloth = new List<Vector3>();
            var previous = new Vector3[2];
            int frames = 0;
            const int sides = 18;
            int thighRing = -1, kneeRing = -1, calfRing = -1;
            Vector3 Ring(int first, int ring)
            {
                Vector3 center = Vector3.zero;
                for (int n = 0; n < sides; n++) center += vertices[first + ring * sides + n];
                return center / sides;
            }
            void MeasureLegs()
            {
                if (body.sharedMesh.name != "Traveler (waking up)") return;
                if (parts == null)
                {
                    object rig = field.GetValue(player);
                    parts = ((int, int, int)[])rig.GetType().GetField("parts",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(rig);
                    // Locate the landmarks on the straight template. A folded hem adds
                    // rings above the knee without moving the measured joints.
                    var rest = (Vector3[])rig.GetType().GetField("rest", hidden).GetValue(rig);
                    int FindRing(float distance)
                    {
                        var leg = parts[0];
                        for (int i = leg.leg; i < leg.sock; i += sides)
                            if (Mathf.Abs(rest[i].y + distance) < .0001f) return (i - leg.leg) / sides;
                        throw new System.InvalidOperationException($"Missing wake-up leg ring at {distance}");
                    }
                    thighRing = FindRing(.35f * .28f);
                    kneeRing = FindRing(.35f);
                    calfRing = FindRing(.35f * 1.68f);
                }
                frames++;
                body.sharedMesh.GetVertices(vertices);
                var toBed = bed.worldToLocalMatrix * player.BodyVisual.localToWorldMatrix;
                float planted = float.MaxValue;
                for (int side = 0; side < parts.Length; side++)
                {
                    var part = parts[side];
                    // ModelBuilder.Trousers places rings at 28% of thigh, knee and 68% of calf.
                    Vector3 knee = Ring(part.leg, kneeRing);
                    Vector3 calf = Ring(part.leg, calfRing);
                    float thigh = Vector3.Distance(knee, Ring(part.leg, thighRing)) / .72f;
                    float shin = Vector3.Distance(knee, calf) / .68f;
                    minThigh = Mathf.Min(minThigh, thigh);
                    maxThigh = Mathf.Max(maxThigh, thigh);
                    minShin = Mathf.Min(minShin, shin);
                    maxShin = Mathf.Max(maxShin, shin);
                    Vector3 ankle = toBed.MultiplyPoint3x4(knee + (calf - knee) / .68f);
                    if (frames == 1)
                    {
                        blanket.GetVertices(cloth);
                        float toe = 0f;
                        for (int n = part.sock; n < part.end; n++)
                            toe = Mathf.Max(toe, toBed.MultiplyPoint3x4(vertices[n]).y);
                        foreach (Vector3 point in cloth)
                            if (Mathf.Abs(point.x - ankle.x) < .075f && Mathf.Abs(point.z - ankle.z) < .09f)
                                toeClearance = Mathf.Min(toeClearance, point.y - toe);
                    }
                    if (frames > 1) peakAnkleStep = Mathf.Max(peakAnkleStep, Vector3.Distance(previous[side], ankle));
                    previous[side] = ankle;
                    if (ankle.x < .99f) minAnkle = Mathf.Min(minAnkle, ankle.y);
                    for (int n = part.sock; n < part.end; n++)
                        planted = Mathf.Min(planted, toBed.MultiplyPoint3x4(vertices[n]).y);
                }
                // The socked feet first reach the rug at .55 + 3.57 seconds.
                if (WakeTime() >= 4.16f) maxSoleGap = Mathf.Max(maxSoleGap, Mathf.Abs(planted - .035f));
            }
            var arms = player.BodyVisual.Find("Traveler arms").GetComponent<MeshFilter>();
            int sleeveVertices = (int)typeof(PlayerController).Assembly.GetType("ZombieSurvivor.TravelerArms")
                .GetProperty("SleeveVertexCount", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                .GetValue(null);
            var hands = new List<Vector3>();
            int gripFrames = 0;
            float maxGripGap = 0f;
            float start = Time.time;
            inspectGrip = () =>
            {
                float age = Time.time - start;
                if (age < 1f || age > 1.75f) return;
                gripFrames++;
                arms.sharedMesh.GetVertices(hands);
                blanket.GetVertices(cloth);
                var toCloth = cover.transform.worldToLocalMatrix * arms.transform.localToWorldMatrix;
                for (int side = 0; side < 2; side++)
                {
                    // The final two rows form the binding. Only test vertices beyond the cuff.
                    const int columns = 41;
                    int grip = cloth.Count - 2 * columns + (side == 0 ? 15 : 25);
                    float closest = float.MaxValue;
                    for (int n = side * hands.Count / 2 + sleeveVertices; n < (side + 1) * hands.Count / 2; n++)
                        closest = Mathf.Min(closest, (toCloth.MultiplyPoint3x4(hands[n]) - cloth[grip]).sqrMagnitude);
                    maxGripGap = Mathf.Max(maxGripGap, Mathf.Sqrt(closest));
                }
            };
            bool inspectedSeat = false;
            while (shots.Count > 0 && Time.time - start < 10f)
            {
                yield return null;
                MeasureLegs();
                if (!inspectedSeat && WakeTime() >= 3.56f)
                {
                    inspectedSeat = true;
                    yield return new WaitForSeconds(.69f);
                    Vector3 seated = player.transform.position;
                    Quaternion left = Head();
                    wakeShot = "seat-left";
                    yield return new WaitForSeconds(1f);
                    Check(Quaternion.Angle(left, Head()) > 70f, "the seated traveler looks to both sides");
                    wakeShot = "seat-right";
                    yield return new WaitForSeconds(.37f);
                    string prefix = Visible();
                    Check(prefix.StartsWith("엥") && prefix.Length < 12, "the room reaction types after the scan");
                    yield return PressKey(Key.Space);
                    Check(Visible() == "엥? 뭐가 이렇게 어질러져있지?", "first input reveals the seated line");
                    yield return new WaitForSeconds(.65f);
                    wakeShot = "seat-line";
                    Check(player.IsResting && Vector3.Distance(seated, player.transform.position) < .002f
                        && session.Elapsed == 0f, "the player remains seated until acknowledging the text");
                    yield return PressEnter();
                }
                if (WakeTime() < shots.Peek()) continue;
                float time = shots.Dequeue();
                Check(player.IsResting && session.Elapsed == 0f, "wake-up holds movement and the wave timer");
                if (time >= 2.6f)
                    Check(blanket.bounds.max.z < covered - 1f, "the blanket clears the knees before the turn");
                wakeShot = $"wake-{Mathf.RoundToInt(time * 100):000}";
            }
            while (player.IsResting && Time.time - start < 10f)
            {
                yield return null;
                MeasureLegs();
            }
            inspectGrip = null;
            Debug.Log($"Wake grip frames={gripFrames} largest gap={maxGripGap:F4}");
            Check(gripFrames >= 44 && maxGripGap < .045f, "both hands follow the binding while pulling");
            Debug.Log($"Wake legs frames={frames} thigh={minThigh:F5}..{maxThigh:F5} shin={minShin:F5}..{maxShin:F5}");
            Debug.Log($"Wake contacts peakAnkleStep={peakAnkleStep:F4} minAnkleOverBed={minAnkle:F4} soleGap={maxSoleGap:F4}");
            Debug.Log($"Wake sleeping toe clearance={toeClearance:F4}");
            Check(toeClearance > .005f && toeClearance < .1f, "the sleeping traveler's socks stay under the blanket");
            Check(frames >= 325 && maxThigh - minThigh < .001f && maxShin - minShin < .001f
                && Mathf.Abs(maxThigh - .34792f) < .001f && Mathf.Abs(maxShin - .36776f) < .001f,
                "both leg segments retain their lengths throughout the wake-up");
            Check(peakAnkleStep < .05f && minAnkle > .719f && maxSoleGap < .01f,
                "ankles clear the mattress without jumping and at least one sock remains planted after landing");
            Check(!player.IsResting && session.IntroPlaying && GameObject.Find("Taken-off shoes") == null,
                "the sleeper leaves the bed in socks");
            session.StartNewEscape();
            yield return new WaitForSeconds(4f);
            session.SkipIntro();
            Check(!player.IsResting && !session.IntroPlaying && GameObject.Find("Taken-off shoes") == null,
                "skipping while seated leaves no shoes by the bed");
            session.StartNewEscape();
            Check(Mathf.Approximately(blanket.bounds.max.z, covered) && body.sharedMesh.name == "Traveler (waking up)"
                && GameObject.Find("Taken-off shoes") == null, "restarting restores the covered sleeper without boots");
            yield return new WaitForSeconds(1.4f);
            yield return PressEnter();
            Check(player.IsResting && session.IntroPlaying && Mathf.Abs(WakeTime() - 3.57f) < .02f,
                "advancing the blanket pull still stops at the seated reaction");
        }

        private IEnumerator InspectEarlyAdvance(PlayerController player, Camera camera, float age)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var started = typeof(PlayerController).GetField("cinematicArmStarted", flags);
            float timeout = Time.time + 14f;
            var mode = typeof(PlayerController).GetField("cinematicArmMode", flags);
            while (mode.GetValue(player).ToString() != "YawnAndStretch" && Time.time < timeout) yield return null;
            while (Time.time - (float)started.GetValue(player) < age && Time.time < timeout) yield return null;
            Check(Time.time < timeout, "the early advance starts during the wake-up");
            var arms = typeof(PlayerController).GetProperty("Arms", flags).GetValue(player);
            var right = arms.GetType().GetField("previousRight", flags);
            var left = arms.GetType().GetField("previousLeft", flags);
            Vector3 r = (Vector3)right.GetValue(arms), l = (Vector3)left.GetValue(arms);
            float jump = 0f;
            var district = FindAnyObjectByType<ArenaDistrict>();
            var tv = typeof(ArenaDistrict).GetProperty("TvIsOn", flags);
            var remote = GameObject.Find("501 TV Remote").transform;
            var origin = remote.position;
            var previousPitch = arms.GetType().GetField("previousPitch", flags);
            var previousOffset = arms.GetType().GetField("previousOffset", flags);
            int turnedOn = -1;
            bool lifted = false;
            float contact = float.MaxValue;
            var mesh = player.BodyVisual.Find("Traveler arms").GetComponent<MeshFilter>().sharedMesh;
            var vertices = new List<Vector3>(mesh.vertexCount);
            int clipped = 0;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            for (int frame = 0; frame < 234; frame++)
            {
                yield return null;
                if (frame == 1) InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (turnedOn < 0 && (bool)tv.GetValue(district)) turnedOn = frame;
                mesh.GetVertices(vertices);
                // Mesh and transform must come from the same rendered pose, before the next LateUpdate.
                float pitch = (float)previousPitch.GetValue(arms);
                if (pitch != 0f)
                {
                    var hip = new Vector3(0f, -.18f, 0f);
                    var offset = (Vector3)previousOffset.GetValue(arms);
                    var unbend = Quaternion.Euler(-pitch, 0f, 0f);
                    for (int n = 0; n < vertices.Count; n++)
                        vertices[n] = hip + unbend * (vertices[n] - hip - offset);
                }
                if (InsideJacket(vertices))
                {
                    if (clipped == 0) Debug.Log($"First arm overlap at frame {frame}, pitch {pitch}");
                    clipped++;
                }
                if (frame == 75)
                    contact = Vector3.Distance(player.BodyVisual.TransformPoint((Vector3)right.GetValue(arms)), origin);
                if (remote.position.y > origin.y + .25f && turnedOn < 0) lifted = true;
                Vector3 a = (Vector3)right.GetValue(arms), b = (Vector3)left.GetValue(arms);
                jump = Mathf.Max(jump, Mathf.Max(Vector3.Distance(a, r), Vector3.Distance(b, l)));
                r = a;
                l = b;
                if (frame is 36 or 75 or 98 or 121 or 180) SaveFrame(camera, $"tv-{age * 100:F0}-{frame}", 960, 540);
            }
            Debug.Log($"TV advance age={age} peakWristStep={jump:F3} switchFrame={turnedOn} clipped={clipped} grip={contact:F3}");
            Check(contact < .12f && lifted && Vector3.Distance(origin, remote.position) < .002f,
                "the traveler grips the remote, raises it before power-on and returns it to bed");
            Check(clipped == 0, "TV reach clears the jacket");
            Check(turnedOn is >= 124 and <= 127 && jump < .10f, "early advance reaches the TV without a wrist jump");
        }

        private static bool InsideJacket(List<Vector3> vertices)
        {
            // Exclude the two shoulder rings sewn into the jacket. Test both sleeves
            // and hands against an inner approximation of the chest and abdomen.
            for (int i = 0; i < vertices.Count; i++)
            {
                if (i % (vertices.Count / 2) < 2 * 18) continue;
                Vector3 v = vertices[i];
                if (v.y < -.103f || v.y > .308f) continue;
                float chest = Mathf.InverseLerp(-.007f, .249f, v.y);
                float x = v.x / Mathf.Lerp(.145f, .199f, chest);
                float z = (v.z - .005f) / Mathf.Lerp(.105f, .116f, chest);
                if (x*x + z*z >= 1f) continue;
                return true;
            }
            return false;
        }

        private IEnumerator InspectStretch(PlayerController player, Camera camera)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var started = typeof(PlayerController).GetField("cinematicArmStarted", flags);
            var mode = typeof(PlayerController).GetField("cinematicArmMode", flags);
            float timeout = Time.time + 14f;
            while (mode.GetValue(player).ToString() != "YawnAndStretch" && Time.time < timeout) yield return null;
            Check(Time.time < timeout, "the player starts stretching after leaving bed");
            Check(Vector3.Dot(player.transform.forward, Vector3.forward) > .99f, "stretch faces balcony window");
            var mesh = player.BodyVisual.Find("Traveler arms").GetComponent<MeshFilter>().sharedMesh;
            var vertices = new List<Vector3>(mesh.vertexCount);
            int frames = 0, clipped = 0, cropped = 0;
            float start = (float)started.GetValue(player);
            var shots = new Queue<float>(new[] { .22f, .75f, 1.46f, 1.57f, 2f, 2.81f, 3.15f });
            while (Time.time - start < 3.25f)
            {
                yield return null;
                mesh.GetVertices(vertices);
                frames++;
                // Measure the whole arm in the same portrait aspect used by SaveFrame.
                var toView = camera.transform.worldToLocalMatrix * player.BodyVisual.localToWorldMatrix;
                float width = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * 480f / 854f;
                foreach (Vector3 vertex in vertices)
                {
                    Vector3 view = toView.MultiplyPoint3x4(vertex);
                    if (Mathf.Abs(view.x) <= view.z * width) continue;
                    cropped++;
                    break;
                }
                if (InsideJacket(vertices)) clipped++;
                if (shots.Count == 0 || Time.time - start < shots.Peek()) continue;
                string label = $"stretch-{Mathf.RoundToInt(shots.Dequeue() * 100)}";
                SaveFrame(camera, label);
                var previous = new Pose(camera.transform.position, camera.transform.rotation);
                camera.transform.position = player.BodyVisual.TransformPoint(new Vector3(1.65f, .37f, .7f));
                camera.transform.LookAt(player.BodyVisual.TransformPoint(Vector3.up * .2f));
                SaveFrame(camera, label + "-side");
                camera.transform.SetPositionAndRotation(previous.position, previous.rotation);
            }
            Debug.Log($"Stretch frames={frames} jacket penetration={clipped} cropped={cropped}");
            Check(cropped == 0, "the portrait camera keeps both hands in frame");
            Check(frames >= 185 && clipped == 0, "sleeves and hands clear the torso during the full stretch");
        }

        private IEnumerator PressEnter() => PressKey(Key.Enter);

        private IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private void Check(bool condition, string message)
        {
            if (!condition) Debug.LogError("Intro phone verification: " + message);
        }

        private static void SaveFrame(Camera camera, string name, int width = 480, int height = 854)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var target = RenderTexture.GetTemporary(width, height, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
        }
    }

    public sealed class MotionAuditProbe : MonoBehaviour
    {
        // Fixed-step pose regression only. Throughput must be measured in a real player.
        private static void CheckHighRefreshStride()
        {
            const float dt = 1f / 144f;
            var body = new GameObject("Stride check").transform;
            using var rig = new TravelerRig(body, ArenaModels.Outfit(Clothing.Shoes, false));
            rig.Reset(Vector3.zero, 0f);
            var previous = new Pose[2];
            bool sampled = false;
            float yaw = 0f, maxLift = 0f, maxTurn = 0f;
            foreach (Vector3 direction in new[] { Vector3.forward, Vector3.left, Vector3.right,
                         Vector3.back, Vector3.zero, Vector3.forward, Vector3.zero })
            {
                for (int frame = 0; frame < 87; frame++)
                {
                    Vector3 travel = direction * (6.5f * dt);
                    if (direction != Vector3.zero)
                        yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(direction).eulerAngles.y, 1f - Mathf.Exp(-13f * dt));
                    body.SetPositionAndRotation(body.position + travel, Quaternion.Euler(0f, yaw, 0f));
                    rig.Advance(body.position, travel, yaw, true, direction == Vector3.zero, dt);
                    for (int side = 0; side < 2; side++)
                    {
                        Pose sole = rig.Sole(side).GetTransformedBy(body);
                        if (sampled)
                        {
                            maxLift = Mathf.Max(maxLift, Mathf.Abs(sole.position.y - previous[side].position.y));
                            maxTurn = Mathf.Max(maxTurn, Quaternion.Angle(sole.rotation, previous[side].rotation));
                        }
                        previous[side] = sole;
                    }
                    sampled = true;
                }
            }
            Object.Destroy(body.gameObject);
            Debug.Log($"144 Hz stride peak height change {maxLift:F4} m, rotation {maxTurn:F2} degrees");
            if (maxLift > .04f || maxTurn > 10f) Debug.LogError("Motion audit: boot snapped between frames.");
        }

        private bool failed;
        private Keyboard keyboard;

        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;

        private void ObserveLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")
                && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            var player = session.Player;
            var follow = Camera.main.GetComponent<FollowCamera>();
            var cam = follow.GetComponent<Camera>();
            session.StartNewEscape();
            yield return null;

            CheckHighRefreshStride();

            // 1. Bed lying (at opening start)
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            session.SkipIntro();
            yield return new WaitForSeconds(1.0f);

            yield return CheckBackpack(session, cam, follow);

            // The boot-contact checks below measure the outdoor outfit. Bags no longer equip it.
            foreach (string item in new[] { "외출복", "운동화" })
            {
                var loot = GameObject.Find("Loot - " + item);
                Vector3 stand = loot.transform.position - Vector3.forward * .4f;
                stand.y = loot.transform.parent.position.y + 1.025f;
                player.transform.SetPositionAndRotation(stand, Quaternion.identity);
                player.FaceTravel(Vector3.forward);
                Physics.SyncTransforms();
                follow.SnapToTarget();
                yield return null;
                yield return Press(Key.G);
                if (loot.activeSelf) Debug.LogError($"Motion audit could not equip {item}.");
            }

            // Approach the seat from the side so the backrest does not block interaction.
            var chair = GameObject.Find("House chair");
            if (chair != null)
            {
                Vector3 stand = chair.transform.TransformPoint(new Vector3(.78f, 1.035f, -.26f));
                Vector3 towardChair = Vector3.ProjectOnPlane(chair.transform.position - stand, Vector3.up).normalized;
                player.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(towardChair));
                player.FaceTravel(towardChair);
                Physics.SyncTransforms();
                yield return null;
                yield return Press(Key.F);
                yield return new WaitForSeconds(.7f);
                follow.SnapToTarget();
                yield return null;
                if (!player.IsResting || player.IsRestTransitioning) Debug.LogError("Chair capture requires a seated player");
                SavePortrait(cam, "motion-9-chair");
                yield return Press(Key.W);
                yield return new WaitForSeconds(.6f);
            }

            // Move outside onto open street (south of resort) for locomotion, jump, roll, crouch, shrub, combat
            Vector3 street = new Vector3(17.2f, 1.025f, -3.5f);
            player.transform.SetPositionAndRotation(street, Quaternion.identity);
            Physics.SyncTransforms();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            follow.SnapToTarget();
            yield return null;

            // Move from a known flat spot with enough room for head and heels.
            yield return Press(Key.Z);
            yield return new WaitForSeconds(.4f);
            if (!player.IsProne || player.IsHiddenInShrub || player.VisibilityScale >= .55f)
                Debug.LogError("Motion audit: Z should enter prone without claiming shrub cover.");
            var proneStart = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.32f);
            float crawlDistance = Vector3.Distance(proneStart, player.transform.position);
            if (!player.IsProne || player.IsSprinting || crawlDistance < .2f || crawlDistance > .42f)
                Debug.LogError($"Motion audit: unexpected crawl distance {crawlDistance:F3}");
            SavePortrait(cam, "motion-crawl");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.2f);
            yield return Press(Key.Z);
            yield return new WaitForSeconds(.4f);
            if (player.IsHiding || player.IsCrouching) Debug.LogError("Motion audit: Z should stand up again.");
            player.transform.position = street;
            Physics.SyncTransforms();
            follow.SnapToTarget();

            // Walk forward
            CaptureTraveler(cam, player);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.45f);
            SavePortrait(cam, "motion-1-walk");

            // Sprint forward
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return AuditTraveler(cam, player, "sprint", 34);
            if (!player.IsSprinting || player.RollCooldownRemaining > 0f)
                Debug.LogError("Motion audit: holding Shift while moving should sprint without rolling.");
            SavePortrait(cam, "motion-2-sprint");
            CaptureTraveler(cam, player, "-running");

            // Strafe right
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return AuditTraveler(cam, player, "turn", 25);
            SavePortrait(cam, "motion-3-strafe");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.2f);

            // Jump mid-air
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftCtrl));
            yield return new WaitForSeconds(.18f);
            SavePortrait(cam, "motion-4-jump");
            if (player.IsGrounded) Debug.LogError("Motion audit: expected a jump after the takeoff phase.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.25f);
            SavePortrait(cam, "motion-jump-apex");
            if (player.IsGrounded || player.BodyVisual.GetComponent<MeshFilter>().sharedMesh.name != "Traveler (jump)")
                Debug.LogError("Motion audit: missing tucked pose at jump apex.");
            float landingDeadline = Time.time + 1.2f;
            while (!player.IsGrounded && Time.time < landingDeadline) yield return null;
            if (!player.IsGrounded || player.FallRecoveryRemaining > 0f)
                Debug.LogError("Motion audit: ordinary jump should land without a high-fall penalty.");
            yield return new WaitForSeconds(.1f);
            SavePortrait(cam, "motion-soft-landing");
            yield return new WaitForSeconds(.2f);

            // Shoulder roll mid-tuck
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.X));
            yield return AuditTraveler(cam, player, "roll", 14);
            if (player.IsSprinting || player.RollCooldownRemaining <= 0f)
                Debug.LogError("Motion audit: X should start a roll without starting a sprint.");
            SavePortrait(cam, "motion-5-roll");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return AuditTraveler(cam, player, "rise", 40);

            // Crouch
            yield return Press(Key.C);
            yield return new WaitForSeconds(.35f);
            SavePortrait(cam, "motion-6-crouch");
            yield return Press(Key.C);
            yield return new WaitForSeconds(.35f);

            // Shrub prone hide (near south park shrub at ~17.2-3.8=13.4, -17.2+6.1=-11.1)
            player.transform.SetPositionAndRotation(new Vector3(13.4f, 1.025f, -9.6f), Quaternion.Euler(0f, 180f, 0f));
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            yield return Press(Key.C);
            yield return new WaitForSeconds(.55f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(cam, "motion-10-shrub");
            yield return Press(Key.C);
            yield return new WaitForSeconds(.45f);

            // Combat: spawn a zombie nearby, trigger club/fist attack and player hit reaction
            player.transform.SetPositionAndRotation(new Vector3(17.2f, 1.025f, 1.0f), Quaternion.identity);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            if (session.TrySpawn() && session.Enemies.Count > 0)
            {
                var enemy = session.Enemies[0];
                enemy.transform.position = player.transform.position + Vector3.forward * 1.45f;
                enemy.transform.forward = Vector3.back;
                yield return new WaitForSeconds(.16f);
                SavePortrait(cam, "motion-11-combat");
                player.GetComponent<Health>().TakeDamage(5);
                yield return new WaitForSeconds(.12f);
                SavePortrait(cam, "motion-12-hit");
            }

            var firstMap = session.CurrentTheme;
            typeof(EncounterSession).GetMethod("Finish", PrivateInstance)
                .Invoke(session, new object[] { EncounterSession.SessionState.Won });
            session.AdvanceToNextMap();
            yield return null;
            if (session.CurrentTheme == firstMap) Debug.LogError("Backpack check did not advance the map.");
            CheckLoadout(session, 12, "next map");
            session.Restart();
            yield return null;
            CheckLoadout(session, 4, "restart");
            session.ReturnToTitle();

            yield return VerifyMovingAttacks(session, follow);
            Debug.Log(failed ? "Motion audit verification failed" : "Motion audit verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private const System.Reflection.BindingFlags PrivateInstance =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        private static void CheckLoadout(EncounterSession session, int expectedSlots, string stage)
        {
            var inventory = typeof(EncounterSession).GetField("inventory", PrivateInstance).GetValue(session);
            int slots = (int)inventory.GetType().GetProperty("Capacity", PrivateInstance).GetValue(inventory);
            var mesh = session.Player.BodyVisual.GetComponent<MeshFilter>().sharedMesh;
            // Inspect the idle jacket's back, independently of the inventory flag.
            bool visible = mesh.vertices.Any(p => p.y > .02f && p.y < .24f && p.z < -.20f);
            Debug.Log($"Backpack {stage}: slots={slots} visible={visible} vertices={mesh.vertexCount}");
            if (slots != expectedSlots || visible != (expectedSlots > 4))
                Debug.LogError($"Backpack mismatch at {stage}.");
        }

        private static void CheckThirdPersonFraming(Camera camera, PlayerController player, FollowCamera.CameraMode mode)
        {
            // Project the same back-of-jacket and trouser landmarks in both views.
            // These samples test the lens. Confirm garment edges in the captured image too.
            float ScreenY(float y, float z) => camera.WorldToViewportPoint(
                player.BodyVisual.TransformPoint(new Vector3(-.06f, y, z))).y;
            float collar = ScreenY(.375f, -.08f);
            float hem = ScreenY(-.055f, -.12f);
            float cuff = ScreenY(-.805f, -.055f);
            float sole = ScreenY(-.996f, -.08f);
            float ratio = (hem - cuff) / (collar - hem);
            Debug.Log($"Room 501 framing {mode} trousers/jacket={ratio:F3} footMargin={sole:F3}");
            if (!(ratio >= 1.30f && ratio <= 1.60f && sole >= .12f && collar < .85f))
                Debug.LogError($"Check the traveler's projected proportions and HUD clearance in {mode}.");
            SavePortrait(camera, "room-framing-" + mode);
        }

        private IEnumerator CheckBackpack(EncounterSession session, Camera camera, FollowCamera follow)
        {
            var player = session.Player;
            CheckLoadout(session, 4, "opening");
            CaptureTraveler(camera, player, "-unpacked");
            var bags = FindObjectsByType<MeshFilter>(FindObjectsInactive.Include)
                .Where(filter => filter.name == "Loot - 가방")
                .OrderByDescending(filter => filter.transform.position.y).ToArray();
            if (bags.Length != 2)
            {
                Debug.LogError($"Expected two hotel bags, found {bags.Length}.");
                yield break;
            }
            int equippedVertices = 0;
            for (int i = 0; i < bags.Length; i++)
            {
                Vector3 target = bags[i].transform.position;
                target.y = bags[i].transform.parent.position.y + 1.025f;
                // Stand past the cap next to the room bag. Keep the lobby approach clear of the counter.
                player.transform.SetPositionAndRotation(target - Vector3.forward * (i == 0 ? .4f : 1f), Quaternion.identity);
                player.FaceTravel(Vector3.forward);
                Physics.SyncTransforms();
                follow.SnapToTarget();
                yield return null;
                if (i == 0)
                {
                    // FaceTravel sets the target immediately, but the rendered body turns over several frames.
                    for (int frame = 0; frame < 60 && Vector3.Dot(player.BodyVisual.forward, follow.Heading) < .999f; frame++)
                        yield return null;
                    if (Vector3.Dot(player.BodyVisual.forward, follow.Heading) < .999f)
                        Debug.LogError("Room 501 framing needs a settled rear view.");
                    CheckThirdPersonFraming(camera, player, follow.Mode);
                    follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
                    yield return null;
                    CheckThirdPersonFraming(camera, player, follow.Mode);
                    follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                }
                if (session.IsLobbyScenePlaying)
                    yield return BuildingLayoutProbe.VerifyLobbyDialogue(session, keyboard);
                yield return Press(Key.G);
                yield return new WaitForSeconds(.4f);
                CheckLoadout(session, 8 + 4 * i, $"pickup {i + 1}");
                int vertices = player.BodyVisual.GetComponent<MeshFilter>().sharedMesh.vertexCount;
                if (bags[i].gameObject.activeSelf || (i > 0 && vertices != equippedVertices))
                    Debug.LogError("Bag remained in the hotel or duplicated on the traveler.");
                equippedVertices = vertices;
            }
        }

        private IEnumerator VerifyMovingAttacks(EncounterSession session, FollowCamera follow)
        {
            var weapons = session.Weapons;
            var player = session.Player;
            // Third person uses the traveler's rig. The separate Weapon Hands mesh is first-person only.
            const System.Reflection.BindingFlags members = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var arms = typeof(PlayerController).GetProperty("Arms", members).GetValue(player);
            var rightHand = arms.GetType().GetField("previousRight", members);
            var leftHand = arms.GetType().GetField("previousLeft", members);
            var modelFor = typeof(WeaponController).GetMethod("ModelFor", members);
            var grip = typeof(PlayerController).Assembly.GetType("ZombieSurvivor.ArenaModels")
                .GetMethod("WeaponGrip", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var gun = weapons.GunVisual.GetComponentInChildren<MeshFilter>().transform;
            foreach (var item in new[] { weapons.Pistol, weapons.Shotgun }.Concat(weapons.ExtraWeapons))
            {
                session.Restart();
                player.transform.SetPositionAndRotation(Vector3.up, Quaternion.identity);
                player.FaceTravel(Vector3.forward);
                follow.SnapToTarget();
                if (!weapons.TryAcquire(item) || !session.TrySpawn())
                {
                    Debug.LogError($"Cannot set up the moving attack for {item.name}");
                    continue;
                }
                weapons.SwitchWeapon();
                var enemy = session.Enemies.First(actor => actor.gameObject.activeSelf);
                enemy.enabled = false;
                enemy.transform.position = new Vector3(0f, 1f, 6f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(.09f);
                var model = modelFor.Invoke(weapons, new object[] { item });
                Vector3 Wrist(bool support) => player.BodyVisual.TransformPoint((Vector3)(support ? leftHand : rightHand).GetValue(arms));
                Vector3 Socket(bool support) => gun.TransformPoint((Vector3)grip.Invoke(null, new object[] { model, support }));
                if (weapons.ActiveWeapon != item || weapons.ShotsFired == 0 || player.transform.position.x < .05f
                    || Vector3.Distance(Wrist(true), Socket(true)) > .02f || Vector3.Distance(Wrist(false), Socket(false)) > .02f)
                    Debug.LogError($"Moving attack or supporting hand missing for {item.name}");
                SavePortrait(Camera.main, $"motion-fire-{item.name}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                enemy.enabled = true;
                yield return null;
            }
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator AuditTraveler(Camera camera, PlayerController player, string label, int frames)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var body = player.BodyVisual;
            var bodyMesh = body.GetComponent<MeshFilter>();
            var arms = body.Find("Traveler arms").GetComponent<MeshFilter>().sharedMesh;
            var rig = typeof(PlayerController).GetField("travelerRig", flags).GetValue(player);
            var feet = (System.Array)rig.GetType().GetField("feet", flags).GetValue(rig);
            var swinging = feet.GetValue(0).GetType().GetField("Swinging", flags);
            var poses = rig.GetType().GetField("poses", flags).GetValue(rig);
            var legs = ((int start, int boot, int end)[])poses.GetType().GetField("Legs", flags).GetValue(poses);
            var tuck = typeof(PlayerController).GetProperty("RollTuck", flags);
            var torso = typeof(PlayerController).GetProperty("RunTorso", flags);
            var face = body.Find("Traveler Face");
            var rest = (Vector3[])rig.GetType().GetField("restVertices", flags).GetValue(rig);
            if (label == "sprint")
            {
                // The authored trousers and jacket approximate the landmarks. Exclude hair and 30 mm of sole.
                float Landmark(string name) => (float)rig.GetType().GetField(name,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue();
                float heel = rest.Skip(legs[0].boot).Take(legs[0].end - legs[0].boot).Min(p => p.y) + .030f;
                float height = Landmark("CrownY") - heel;
                float crotch = (rest.Take(legs[0].start).Min(p => p.y) - heel) / height;
                float waist = (Landmark("WaistY") - heel) / height;
                float arm = Landmark("ArmLength") / height;
                Debug.Log($"Traveler proportions height={height:F3} crotch={crotch:F4} waist={waist:F4} arm={arm:F4}");
                if (Mathf.Abs(crotch - .447f) > .01f || Mathf.Abs(waist - .606f) > .01f || Mathf.Abs(arm - .335f) > .01f)
                    Debug.LogError("Traveler proportions differ from Size Korea reference by over one percentage point.");
            }
            float faceDrift = 0f;
            var verts = new List<Vector3>();
            float minArm = 10f, minBoot = 10f, maxSupport = -10f;
            int hits = 0, contacts = 0;
            for (int frame = 0; frame < frames; frame++)
            {
                yield return null;
                float roll = (float)tuck.GetValue(player);
                Pose chest = (Pose)torso.GetValue(player);
                if (roll > 0f) chest = new Pose(Vector3.down * (.075f * roll), Quaternion.Euler(26f * roll, 0f, 0f));
                var inverse = Quaternion.Inverse(chest.rotation);
                Vector3 hip = Vector3.down * .18f;
                float floor = player.transform.position.y - 1f;
                var world = body.localToWorldMatrix;
                arms.GetVertices(verts);
                bool inside = false;
                foreach (var v in verts)
                {
                    minArm = Mathf.Min(minArm, world.MultiplyPoint3x4(v).y - floor);
                    // Conservative inner box of the pack, excluding straps and the bottle.
                    Vector3 p = hip + inverse * (v - hip - chest.position);
                    inside |= Mathf.Abs(p.x) < .135f && p.y > .027f && p.y < .249f && p.z < -.14f && p.z > -.295f;
                }
                if (inside) hits++;
                bodyMesh.sharedMesh.GetVertices(verts);
                Matrix4x4 toFace = face.worldToLocalMatrix * world;
                for (int j = 0; j < legs[0].start; j++)
                    if (rest[j].y >= .4009f)
                        faceDrift = Mathf.Max(faceDrift, (toFace.MultiplyPoint3x4(verts[j]) - rest[j]).magnitude);
                for (int i = 0; i < legs.Length; i++)
                {
                    float sole = float.PositiveInfinity;
                    for (int j = legs[i].boot; j < legs[i].end; j++)
                        sole = Mathf.Min(sole, world.MultiplyPoint3x4(verts[j]).y - floor);
                    minBoot = Mathf.Min(minBoot, sole);
                    if (label == "sprint" && frame > 1 && !(bool)swinging.GetValue(feet.GetValue(i)))
                    {
                        contacts++;
                        maxSupport = Mathf.Max(maxSupport, sole);
                    }
                }
                if (frame % 4 != 2 || (label == "rise" && frame > 14)) continue;
                var previous = new Pose(camera.transform.position, camera.transform.rotation);
                bool turn = label == "turn";
                Vector3 focus = turn ? body.TransformPoint(Vector3.up * .45f)
                    : player.transform.position - Vector3.up * (label == "sprint" ? .22f : .44f);
                Vector3 offset = turn ? new Vector3(.46f, .04f, .78f)
                    : label == "sprint" ? new Vector3(1.85f, .05f, -.8f)
                    : label == "rise" ? new Vector3(-1.85f, .15f, .72f) : new Vector3(1.85f, .15f, .72f);
                camera.transform.position = focus + offset;
                camera.transform.LookAt(focus);
                SavePortrait(camera, $"detail-{label}-{frame}");
                camera.transform.SetPositionAndRotation(previous.position, previous.rotation);
            }
            string support = contacts > 0 ? $" maxSupport={maxSupport:F4}" : "";
            Debug.Log($"Traveler audit {label} minArm={minArm:F4} minBoot={minBoot:F4} pack={hits} faceDrift={faceDrift:F5} contacts={contacts}{support}");
            if (hits != 0 || faceDrift > .002f || minArm < -.005f || minBoot < -.0005f
                || (label == "sprint" && (contacts == 0 || maxSupport > .01f)))
                Debug.LogError($"Motion audit: inspect pack, face and ground contact during {label}.");
        }

        private static void CaptureTraveler(Camera camera, PlayerController player, string suffix = "")
        {
            if (suffix.Length == 0)
            {
                var parts = Resources.LoadAll<Mesh>("TravelerDetails").ToDictionary(part => part.name);
                CheckPart("Daypack", new Vector3(0f, .07f, -.24f), new Vector3(.37f, .45f, .29f));
                CheckPart("Hiker", new Vector3(0f, .025f, 0f), new Vector3(.17f, .18f, .30f));
                CheckPart("Waves", new Vector3(0f, .55f, 0f), new Vector3(.27f, .19f, .29f));

                void CheckPart(string key, Vector3 center, Vector3 size)
                {
                    if (!parts.TryGetValue(key, out var part) || !part.isReadable || part.subMeshCount != 1
                        || part.normals.Length != part.vertexCount || part.uv.Length != part.vertexCount
                        || Vector3.Distance(part.bounds.center, center) > .025f
                        || Vector3.Distance(part.bounds.size, size) > .035f)
                        Debug.LogError($"Traveler import: check {key} scale, axes, normals, UV and read/write settings.");
                }
            }
            var body = player.BodyVisual;
            var mesh = body.GetComponent<MeshFilter>().sharedMesh;
            Debug.Log($"Traveler geometry{suffix} vertices={mesh.vertexCount} triangles={mesh.triangles.Length / 3}");
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES"))) return;
            var previous = new Pose(camera.transform.position, camera.transform.rotation);
            try
            {
                View("portrait", .36f, new Vector3(.38f, .12f, .75f));
                View("pack", .19f, new Vector3(.42f, .25f, -1.10f));
                View("profile", -.17f, new Vector3(1.45f, .28f, .85f));
                View("front", -.17f, new Vector3(0f, 0f, 1.92f));
                View("side", -.17f, new Vector3(1.92f, 0f, 0f));
            }
            finally { camera.transform.SetPositionAndRotation(previous.position, previous.rotation); }

            void View(string label, float height, Vector3 offset)
            {
                Vector3 focus = body.TransformPoint(Vector3.up * height);
                Vector3 eye = focus + body.TransformDirection(offset);
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                SavePortrait(camera, "traveler-" + label + suffix);
            }
        }

        private static void SavePortrait(Camera camera, string name)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var target = RenderTexture.GetTemporary(480, 854, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(480, 854, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 480, 854), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
        }
    }

    public sealed class DistrictsAuditProbe : MonoBehaviour
    {
        private bool failed;
        private int cover;
        private Keyboard keyboard;

        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;

        private void ObserveLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")
                && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            var player = session.Player;
            var follow = Camera.main.GetComponent<FollowCamera>();
            var cam = follow.GetComponent<Camera>();
            cover = 1 << LayerMask.NameToLayer("ArenaCover");
            session.StartNewEscape();
            yield return null;
            session.SkipIntro();
            yield return new WaitForSeconds(1f);

            CheckSupplies();
            CheckTowerSwitches();
            var parkFlashlight = GameObject.Find("Park flashlight").transform;
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.position = parkFlashlight.position + new Vector3(0f, .48f, .91f);
            player.FaceTravel(Vector3.back);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(session.Vision.HasFlashlight && !parkFlashlight.gameObject.activeSelf,
                $"the park flashlight is collectible through normal input (player={player.transform.position}, target={parkFlashlight.position})");
            session.Restart();
            // A randomized ground-floor restart can begin the lobby scene on the very
            // next Update. Move before yielding so this test measures the street clock.
            player.transform.position = new Vector3(17.2f, 1.025f, 0f);
            Physics.SyncTransforms();
            yield return null;
            Check(!session.Vision.HasFlashlight && parkFlashlight.gameObject.activeSelf,
                "restart restores the park flashlight");

            yield return new WaitForSeconds(.1f);
            Check(!session.IsLobbyScenePlaying && session.Elapsed > 0, "street clock starts outside the hotel");
            session.Advance(121f);
            yield return CaptureStreetSight(session, follow, 0f, false, "clear-night-street");

            // 1. Advance to Harbor Market (Map 2).
            session.Advance(181f);
            yield return null;
            if (!session.CanAdvance)
                Debug.LogWarning($"Harbor transition unavailable at {session.Elapsed:F2}s, state={session.State}, " +
                    $"position={player.transform.position}, intro={session.IntroPlaying}, settings={session.SettingsOpen}, " +
                    $"inventory={session.InventoryOpen}, map={session.MapOpen}");
            session.AdvanceToNextMap();
            yield return new WaitForSeconds(.4f);
            Check(session.CurrentTheme == ArenaDistrict.Theme.HarborMarket, "advanced to Harbor Market");
            CheckSupplies();
            yield return CaptureStreetSight(session, follow, .42f, false, "overcast-market-street");
            Check(GameObject.Find("Harbor market arch") != null, "Harbor Market landmark arch exists");
            Check(GameObject.Find("Harbor plaza paving") != null, "Harbor Market plaza paving exists");
            Check(GameObject.Find("Harbor crosswalk 1") != null && GameObject.Find("Harbor crosswalk 4") != null,
                "Harbor Market central intersection crosswalks exist");
            Check(Clear(new Vector3(17.2f, 1.0f, 2.0f), Vector3.forward, 10.0f),
                "walking under the Harbor Market arch into the stall plaza is clear");

            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(new Vector3(17.2f, 1.025f, .5f), Quaternion.identity);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            SavePortrait(cam, "harbor-market-arch");
            yield return Walk(Key.W, 2.8f);
            Check(player.transform.position.z > 7.5f,
                $"walking through the Harbor Market arch enters the market plaza (z={player.transform.position.z:F2})");

            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            player.transform.position = new Vector3(17.2f, 1.025f, 17.2f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(cam, "harbor-market-plaza");

            // 2. Advance to Botanical Garden (Map 3).
            session.Advance(181f);
            yield return null;
            session.AdvanceToNextMap();
            yield return new WaitForSeconds(.4f);
            Check(session.CurrentTheme == ArenaDistrict.Theme.BotanicalGarden, "advanced to Botanical Garden");
            CheckSupplies();
            yield return CaptureStreetSight(session, follow, .72f, true, "rain-garden-street");
            session.Advance(121f);
            yield return CaptureStreetSight(session, follow, .72f, true, "rain-night-street");
            Check(GameObject.Find("Greenhouse garden walkway") != null, "Botanical Garden greenhouse walkway exists");
            Check(GameObject.Find("Rescue pier arch") != null, "Botanical Garden rescue pier arch exists");
            Check(GameObject.Find("Rescue approach paving") != null, "Botanical Garden rescue approach paving exists");
            Vector3 landing = session.RescuePoint + Vector3.up * 1.025f;
            Vector3 heading = landing.x > session.GroundBounds.max.x - 10f ? Vector3.right : Vector3.back;
            Check(Clear(landing - heading * 13, heading, 15), "selected rescue corridor is unobstructed");

            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            player.transform.position = new Vector3(17.2f, 1.025f, 17.2f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(cam, "botanical-greenhouse-lot");

            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(landing - heading * 12f, Quaternion.LookRotation(heading));
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            SavePortrait(cam, "botanical-rescue-arch");
            yield return Walk(Key.W, 3.0f);
            Check(Vector3.Dot(landing - player.transform.position, heading) < 4.5f, "walk under the selected pier arch");

            if (System.Environment.GetEnvironmentVariable("SURVIVOR_NIGHT_ROUTES") == "1")
                yield return NightRoutes(session, follow);

            Debug.Log(failed ? "Districts audit verification failed" : "Districts audit verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        internal static List<Vector3> ShopEntrances(ArenaDistrict district)
        {
            var shops = FindObjectsByType<MeshFilter>().Where(m => m.sharedMesh != null && m.sharedMesh.name == "Walk-in street shop")
                .Select(m => m.transform.position).Where(p => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 103f).ToArray();
            var entrances = new List<Vector3>();
            foreach (var shop in shops)
                foreach (var door in district.BuildingDoors)
                    if (!door.IsJammed && Mathf.Abs(door.Target.x - shop.x) < 1f && Mathf.Abs(Mathf.Abs(door.Target.z - shop.z) - 7.5f) < .5f)
                        entrances.Add(new Vector3(door.Target.x, 1.025f, door.Target.z + Mathf.Sign(door.Target.z - shop.z) * 1.6f));
            return entrances;
        }

        // Test actual keyboard travel, with known destinations and no combat. Each restart
        // selects a real start and its farthest pier. Never move the actor directly on a trip.
        private IEnumerator NightRoutes(EncounterSession session, FollowCamera follow)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var district = FindAnyObjectByType<ArenaDistrict>();
            var yaw = typeof(FollowCamera).GetField("yaw", flags);
            var spawn = typeof(EncounterSession).GetField("nextSpawn", flags);
            var elapsed = typeof(EncounterSession).GetProperty(nameof(EncounterSession.Elapsed));
            var player = session.Player;
            var seen = new HashSet<Vector3>();
            var entrances = ShopEntrances(district);
            bool trials = System.Environment.GetEnvironmentVariable("SURVIVOR_WALK_TRIALS") == "1";
            Time.captureFramerate = 5;
            Random.InitState(1215);
            for (int attempt = 0; attempt < (trials ? 4 : 64) && seen.Count < 4; attempt++)
            {
                NightWalk recorder = null;
                if (trials)
                {
                    session.ReturnToTitle();
                    yield return null;
                    recorder = NightWalk.Begin(attempt + 1);
                    yield return null;
                    entrances = ShopEntrances(district);
                }
                else session.Restart();
                Vector3 pier = session.RescuePoint + Vector3.up;
                if (!seen.Add(pier)) continue;
                if (!trials)
                {
                    elapsed.SetValue(session, 181f);
                    spawn.SetValue(session, float.PositiveInfinity);
                }
                follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                follow.SnapToTarget();
                yield return null;
                Vector3 start = player.transform.position;
                Vector3 shop = entrances.OrderBy(p => (p - start).sqrMagnitude).First();
                Vector3 approach = pier + (pier.x > session.GroundBounds.max.x - 10 ? Vector3.left : Vector3.forward) * 12f;
                float began = session.Elapsed, walked = 0f;
                Debug.Log($"Shop trip {seen.Count} start={start} shop={shop} pier={pier}");
                foreach (Vector3 goal in new[] { shop, approach, pier })
                {
                    var path = FindStreetPath(player.transform.position, goal, session.GroundBounds);
                    if (path == null) { Debug.LogError($"Shop trip no street path to {goal}"); break; }
                    Debug.Log($"Shop trip bends {string.Join(" -> ", path)}");
                    foreach (Vector3 point in path)
                    {
                        float limit = session.Elapsed + Vector3.Distance(player.transform.position, point) / 2f + 3f;
                        while (session.IsRunning && session.Elapsed < limit)
                        {
                            Vector3 from = player.transform.position;
                            Vector3 delta = Vector3.ProjectOnPlane(point - from, Vector3.up);
                            if (delta.magnitude < .32f) break;
                            yaw.SetValue(follow, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
                            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                            yield return null;
                            walked += Vector3.ProjectOnPlane(player.transform.position - from, Vector3.up).magnitude;
                        }
                        if (!session.IsRunning) break;
                        if (session.Elapsed >= limit)
                        {
                            Debug.LogError($"Shop trip blocked at {player.transform.position} toward {point}");
                            break;
                        }
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    string leg = goal == shop ? "shop" : goal == approach ? "approach" : "pier";
                    Debug.Log($"Shop trip {seen.Count} {leg} at={player.transform.position} time={session.Elapsed - began:F2} distance={walked:F1} night={session.Vision.IsNight} active={session.ActiveCount}");
                    SavePortrait(Camera.main, $"trip-{seen.Count}-{leg}");
                    Check(session.Vision.IsNight && !session.Vision.HasFlashlight && session.ActiveCount == 0,
                        "night navigation runs without flashlight or combat");
                    if (goal == shop) Check(Vector3.Distance(shop, player.transform.position) < .6f, "reach the shop door");
                    if (trials && goal == shop) Check(recorder.VisitedShop, "record shop arrival");
                    if (!session.IsRunning) break;
                }
                Check(session.State == EncounterSession.SessionState.Won, $"shop trip {seen.Count} reaches rescue");
            }
            Check(seen.Count == 4, $"walked to all four piers ({seen.Count})");
            Time.captureFramerate = 60;
        }

        // Search a four-metre grid with the same capsule clearance as player movement,
        // then discard intermediate corners when the whole segment is clear.
        private static List<Vector3> FindStreetPath(Vector3 start, Vector3 goal, Bounds bounds)
        {
            var method = typeof(PlayerController).Assembly.GetType("ZombieSurvivor.ArenaCover")
                .GetMethod("CanTraverse", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var clear = (System.Func<Vector3, Vector3, bool>)method.CreateDelegate(typeof(System.Func<Vector3, Vector3, bool>));
            var queue = new Queue<Vector3>();
            var visited = new HashSet<Vector2Int> { Vector2Int.zero };
            var parent = new Dictionary<Vector3, Vector3> { [start] = start };
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector3 p = queue.Dequeue();
                if (clear(p, goal))
                {
                    var route = new List<Vector3> { goal };
                    for (Vector3 q = p; q != start; q = parent[q])
                        if (!clear(parent[q], route[^1])) route.Add(q);
                    route.Reverse();
                    return route;
                }
                for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    var cell = new Vector2Int(Mathf.RoundToInt((p.x - start.x) / 4) + x, Mathf.RoundToInt((p.z - start.z) / 4) + z);
                    Vector3 q = start + new Vector3(cell.x * 4, 0, cell.y * 4);
                    if (q.x < bounds.min.x + 1 || q.x > bounds.max.x - 1 || q.z < bounds.min.z + 1 || q.z > bounds.max.z - 1
                        || visited.Contains(cell) || !clear(p, q)) continue;
                    visited.Add(cell);
                    parent[q] = p;
                    queue.Enqueue(q);
                }
            }
            return null;
        }

        private IEnumerator CaptureStreetSight(EncounterSession session, FollowCamera follow,
            float cloud, bool rain, string name)
        {
            var player = session.Player;
            follow.SetMode(FollowCamera.CameraMode.FirstPerson, false);
            player.transform.SetPositionAndRotation(new Vector3(17.2f, 1.025f, 0f), Quaternion.Euler(0f, 90f, 0f));
            player.FaceTravel(Vector3.right);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            Vector4 weather = Shader.GetGlobalVector("_SurvivorWeatherHaze");
            Check(Mathf.Approximately(weather.x, cloud) && (weather.y > .5f) == rain, $"{name} applies its outdoor weather");
            Check(!session.Vision.HasFlashlight && session.Vision.CanSee(player.transform.position + Vector3.right * 7f)
                && Shader.GetGlobalVector("_SurvivorNearSight").z > 9.5f && session.Sun.intensity > .25f,
                $"{name} keeps the nearby street visible without a flashlight");
            if (session.Vision.IsNight)
                Check(!session.Vision.CanSee(player.transform.position + Vector3.right * 24f),
                    $"{name} retains a meaningful distance limit");
            SavePortrait(follow.GetComponent<Camera>(), name);
        }

        private void CheckStairClearance()
        {
            var district = FindAnyObjectByType<ArenaDistrict>();
            var meshes = FindObjectsByType<MeshFilter>();
            var shops = meshes.Where(m => m.sharedMesh != null && m.sharedMesh.name == "Walk-in street shop").ToArray();
            var outer = shops.Where(m => Mathf.Max(Mathf.Abs(m.transform.position.x), Mathf.Abs(m.transform.position.z)) > 103f).ToArray();
            Check(outer.Length == 6, $"six outer shops (found {outer.Length})");
            foreach (var shop in outer)
            {
                var center = shop.transform.position;
                Check(district.BuildingDoors.Any(d => !d.IsJammed && Mathf.Abs(d.Target.x - center.x) < 1f
                    && Mathf.Abs(Mathf.Abs(d.Target.z - center.z) - 7.5f) < .5f), $"{shop.name} has an unblocked entrance");
            }
            var stairs = meshes.Where(m => m.name.StartsWith("Exterior stairs - Building ")).ToArray();
            Check(stairs.Length > 0, "external stairs present");
            foreach (var flight in stairs)
            {
                var origin = flight.transform.position;
                var shop = shops.OrderBy(m => (m.transform.position - origin).sqrMagnitude).First();
                float roofEdge = shop.GetComponent<Renderer>().bounds.max.x;
                float innerEdge = flight.GetComponent<Renderer>().bounds.min.x;
                Check(Mathf.Abs(innerEdge - roofEdge) < .002f, $"{flight.name} meets its roof without overlap or gap ({innerEdge - roofEdge:F4}m)");
                Check(!district.BuildingWindows.Any(w => Mathf.Abs(w.Target.x - roofEdge) < .5f
                    && Mathf.Abs(w.Target.z - shop.transform.position.z) < 7f), $"{flight.name} has a solid wall");
            }
            var panes = FindObjectsByType<BoxCollider>().Where(c => c.name == "Building glazing").ToArray();
            var interior = meshes.Where(m => m.name.StartsWith("Stairs from floor ")).ToArray();
            Check(interior.Length > 0 && panes.Length > 0, "interior flights and window colliders present");
            foreach (var flight in interior)
            {
                var clearance = flight.GetComponent<Renderer>().bounds;
                clearance.Expand(new Vector3(1.2f, 0f, 0f));
                Check(!panes.Any(c => c.bounds.Intersects(clearance)), $"{flight.transform.parent.name} stairwell avoids glazing");
                Check(!district.BuildingWindows.Any(w => clearance.Contains(w.Target)), "stairwell avoids interactive windows");
            }
            Debug.Log($"Stair audit: shops={shops.Length}, outer={outer.Length}, exterior={stairs.Length}, interior={interior.Length}");
        }

        private void CheckSupplies()
        {
            CheckStairClearance();
            var benches = FindObjectsByType<MeshFilter>().Where(filter => filter.name == "Park bench").ToArray();
            Check(benches.Count(bench => bench.transform.Find("Park flashlight") != null) >= 2,
                "multiple parks offer a spare flashlight");
            Check(benches.Count(bench => bench.transform.GetComponentsInChildren<MeshFilter>()
                    .Any(filter => filter.name.StartsWith("Loot - "))) >= 4,
                "loose supplies are distributed across parks");
        }

        private void CheckTowerSwitches()
        {
            var switches = FindObjectsByType<MeshFilter>().Where(filter => filter.name.StartsWith("Light switch - Building")
                && filter.transform.parent.name.StartsWith("Tower")).ToArray();
            Check(switches.Length > 0 && switches.All(filter =>
            {
                Transform control = filter.transform;
                return Physics.Raycast(control.position + control.forward * .15f, -control.forward,
                        out var hit, .26f, cover, QueryTriggerInteraction.Ignore)
                    && hit.collider.transform == control.parent;
            }), "tower light switches are backed by solid walls rather than window glass");
        }

        private IEnumerator Walk(Key key, float seconds)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return new WaitForSeconds(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private bool Clear(Vector3 start, Vector3 direction, float distance) =>
            !Physics.SphereCast(start, .23f, direction, out _, distance, cover, QueryTriggerInteraction.Ignore);

        private void Check(bool condition, string message)
        {
            if (!condition) Debug.LogError("Districts audit verification: " + message);
        }

        private static void SavePortrait(Camera camera, string name)
        {
            string directory = System.Environment.GetEnvironmentVariable("SURVIVOR_LAYOUT_CAPTURES");
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            var target = RenderTexture.GetTemporary(480, 854, 24);
            var previous = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var image = new Texture2D(480, 854, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 480, 854), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
        }
    }
}

using System.Collections;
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

        static VerifyBuildingLayout()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                double deadline = EditorApplication.timeSinceStartup + 90;
                EditorApplication.update += () =>
                {
                    if (EditorApplication.timeSinceStartup > deadline) EditorApplication.Exit(2);
                };
                new GameObject("Building layout verification").AddComponent<BuildingLayoutProbe>();
            };
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
    }

    public sealed class BuildingLayoutProbe : MonoBehaviour
    {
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

            var lobby = GameObject.Find("Seaview Resort - Floor 1");
            Vector3 hotel = lobby.transform.position;
            Vector3 hotelSize = lobby.GetComponent<BoxCollider>().size;
            var suite = GameObject.Find("Seaview Resort - Floor 5");
            Check(player.transform.position.y > suite.transform.position.y, "opening ends on the fifth floor");
            var hotelStairs = district.VerticalAccesses.Where(access =>
                Mathf.Abs(access.BottomPoint.x - hotel.x) < hotelSize.x * .5f &&
                Mathf.Abs(access.BottomPoint.z - hotel.z) < hotelSize.z * .5f).OrderBy(access => access.BottomPoint.y).ToArray();
            Check(hotelStairs.Length == 4, "four flights connect the hotel floors");
            var follow = Camera.main.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            player.transform.position = suite.transform.position + new Vector3(0f, 1.025f, 0f);
            follow.SnapToTarget();
            yield return null;
            Check(!suite.GetComponent<Renderer>().forceRenderingOff &&
                GameObject.Find("Starting house roof").GetComponent<Renderer>().forceRenderingOff,
                "hotel overview reveals the occupied floor");
            SavePortrait(follow.GetComponent<Camera>(), "hotel-suite");

            Vector3 suiteLanding = hotelStairs.Last().TopPoint;
            Vector3 suiteApproach = new Vector3(hotel.x, suiteLanding.y, suiteLanding.z);
            Check(Clear(suiteApproach, Vector3.right, suiteLanding.x - suiteApproach.x), "suite foyer opens directly onto the stairs");
            Check(!Clear(suiteLanding - Vector3.right * 1.5f, Vector3.forward, .65f),
                "unused suite stair lane is guarded");
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(suiteApproach + Vector3.right * 3.2f, Quaternion.Euler(0f, 90f, 0f));
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-stair-landing");
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            foreach (var stair in hotelStairs.Reverse())
                yield return Traverse(stair.TopPoint, stair.BottomPoint);

            for (int floor = 2; floor <= 4; floor++)
            {
                Vector3 origin = GameObject.Find($"Seaview Resort - Floor {floor}").transform.position;
                Vector3 front = origin + Vector3.up * 1.03f;
                Check(Clear(front - Vector3.right * 2.35f, Vector3.forward, 2f), $"hotel floor {floor} corridor opens into a guest room");
                Check(!Clear(front - Vector3.right * 4.0f, Vector3.forward, 2f), $"hotel floor {floor} room partition blocks movement");
                Vector3 balcony = new Vector3(-hotelSize.x / 5f, 1.03f, hotelSize.z * .5f);
                Check(Clear(origin + balcony - Vector3.forward, Vector3.forward, 1.45f), $"hotel floor {floor} balcony doorway is clear");
                Check(Physics.Raycast(origin + balcony + Vector3.forward * .58f, Vector3.down, out var deck, 1.25f, cover)
                    && Mathf.Abs(deck.point.y - origin.y) < .04f, $"hotel floor {floor} balcony has a deck collider");
                Check(!Clear(origin + balcony + Vector3.forward * .58f - Vector3.up * .3f, Vector3.forward, .80f),
                    $"hotel floor {floor} balcony railing blocks movement");
            }
            Vector3 roomFloor = GameObject.Find("Seaview Resort - Floor 3").transform.position;
            player.transform.position = roomFloor + new Vector3(0f, 1.025f, 0f);
            follow.SnapToTarget();
            yield return null;
            SavePortrait(follow.GetComponent<Camera>(), "hotel-corridor");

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
            Debug.Log(failed ? "Building layout verification failed" : "Building layout verification passed");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private IEnumerator Traverse(Vector3 entry, Vector3 exit)
        {
            player.transform.position = entry;
            Physics.SyncTransforms();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            Check(player.IsTraversing, $"F starts stair traversal at {entry}");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(2.55f);
            Check(Vector3.Distance(player.transform.position, exit) < .18f && player.IsGrounded,
                $"stair traversal ends on the landing at {exit}");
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
}

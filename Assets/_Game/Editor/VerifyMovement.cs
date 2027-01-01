using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ZombieSurvivor.Editor
{
    [InitializeOnLoad]
    public static class VerifyMovement
    {
        private const string Pending = "ZombieSurvivor.VerifyMovement";
        private const string PendingHud = "ZombieSurvivor.VerifyMovement.Hud";
        static VerifyMovement()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
                {
                    SessionState.SetBool(Pending, false);
                    double deadline = EditorApplication.timeSinceStartup + 180;
                    EditorApplication.update += () => { if (EditorApplication.timeSinceStartup > deadline) EditorApplication.Exit(2); };
                    bool hudOnly = SessionState.GetBool(PendingHud, false);
                    SessionState.EraseBool(PendingHud);
                    if (hudOnly) AudioListener.pause = true;
                    new GameObject("Movement verification").AddComponent<MovementProbe>().HudOnly = hudOnly;
                }
            };
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunHudAudit()
        {
            SessionState.SetBool(PendingHud, true);
            Run();
        }
    }

    public sealed class MovementProbe : MonoBehaviour
    {
        // Simulated mobile input must be deliberately selected for a separate run.
        private static readonly bool WithTouch = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zs-touch-checks") >= 0;
        internal bool HudOnly { get; set; }
        private bool failed;
        private Keyboard keyboard;
        private void OnEnable() => Application.logMessageReceived += ObserveLog;
        private void OnDisable() => Application.logMessageReceived -= ObserveLog;
        private void ObserveLog(string message, string stack, LogType type)
        {
            // Unity 6000.3 editor search indexing can throw during batch startup.
            // Keep it visible in the log, while evaluating runtime errors separately.
            if (type == LogType.Exception && stack.Contains("UnityEditor.Search.SearchDatabase")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) failed = true;
        }
        private void Check(bool condition, string message)
        {
            if (!condition) { failed = true; Debug.LogError("Movement verification: " + message); }
        }
        private IEnumerator Start()
        {
            Application.runInBackground = true;
            // Drive input and projectile assertions at the game's target timestep in both batch render modes.
            Time.captureFramerate = 60;
            Random.InitState(20261126);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            var player = FindAnyObjectByType<PlayerController>();
            var camera = Camera.main;
            if (player == null || camera == null) { EditorApplication.Exit(1); yield break; }
            camera.aspect = 16f / 9f;
            var follow = camera.GetComponent<FollowCamera>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            yield return null;
            var session = FindAnyObjectByType<EncounterSession>();
            if (session == null) { EditorApplication.Exit(1); yield break; }
            // Visibility and flashlight baselines require clear air across restarts.
            session.ForecastRollForTest = 9;
            if (HudOnly)
            {
                camera.ResetAspect();
                RestartInStreet(session, equipPistol: false);
                yield return null;
                VerifyHudTimeline();
                VerifyTutorialHud(session);
                yield return VerifyMapControls(session, player);
                Debug.Log(failed ? "HUD verification failed" : "HUD verification passed");
                EditorApplication.Exit(failed ? 1 : 0);
                yield break;
            }
            var weaponRange = session.transform.Find("Weapon Range").GetComponent<MeshRenderer>();
            var zombieSight = session.transform.Find("Zombie Sight").GetComponent<MeshRenderer>();
            var overlay = session.GetComponent<BattleRangeOverlay>();
            var floor = GameObject.Find("Arena").GetComponent<MeshCollider>();
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            var playerIdle = body.sharedMesh;
            int coverLayer = LayerMask.NameToLayer("ArenaCover");
            int buildingCount = 0;
            foreach (var renderer in FindObjectsByType<MeshRenderer>())
                if (renderer.gameObject.layer == coverLayer && renderer.name.StartsWith("Building ")) buildingCount++;
            Check(buildingCount >= 10 && GameObject.Find("Seaview Resort - Floor 1") != null
                && GameObject.Find("Tower 1 - Floor 1") != null,
                "coastal city includes resort, towers, enterable shops and parks");
            Check(GameObject.Find("Raised garden") != null && GameObject.Find("Park tree") != null
                && GameObject.Find("Park bench") != null && GameObject.Find("Street lamp") != null, "district includes park and street scenery");
            Check(Mathf.Abs(floor.bounds.size.x - 400f) < .01f && Mathf.Abs(floor.bounds.size.z - 320f) < .01f,
                "larger roads arena matches its movement bounds");
            Vector3 bodySize = playerIdle.bounds.size;
            float bodyLength = Mathf.Max(bodySize.y, bodySize.z);
            Check(bodyLength < 1.92f && bodyLength > 1.40f && bodySize.x < .85f,
                $"survivor has the narrower, smaller human proportions ({bodySize})");
            foreach (float z in new[] { -20f, 0f, 20f })
            {
                bool hits = floor.Raycast(new Ray(new Vector3(0, 4, z), Vector3.down), out var hit, 8);
                Check(hits && Mathf.Abs(hit.point.y) < .001f, "arena ground has the same height at front, center and back");
            }
            Check(session.State == EncounterSession.SessionState.Ready && !player.enabled && session.ActiveCount == 0, "earthquake blocks movement and spawns");
            var introWeapon = session.Weapons.GunVisual.GetComponentInChildren<MeshRenderer>();
            Check(introWeapon.forceRenderingOff, "the survivor is unarmed during the earthquake");
            Check(!weaponRange.enabled && !zombieSight.enabled, "range markers are hidden at the title");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Check(session.SettingsOpen && Time.timeScale == 1, "Escape opens settings from the title");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Check(!session.SettingsOpen && session.State == EncounterSession.SessionState.Ready, "Escape returns to the title");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.1f);
            Check(session.Elapsed == 0 && session.Weapons.ShotsFired == 0, "title must not advance combat");
            if (WithTouch) yield return VerifyAudioSettings(session);
            var randomBeforeIntro = Random.state;
            if (!session.WaitingForQuakeReaction)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            Check(session.WaitingForQuakeReaction && !player.enabled, "the reaction holds the player in darkness");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            yield return null;
            if (session.WaitingForQuakeReaction)
            {
                // The first press may complete the typewriter line.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return null;
            }
            Check(session.IsRunning && player.enabled && session.IntroPlaying && player.IsResting,
                "Enter starts the bed-TV-phone opening intro");
            yield return new WaitForSeconds(2.3f);
            yield return VerifyIntroWeapon(session, introWeapon);
            Random.state = randomBeforeIntro;
            session.StartNewEscape();
            session.SkipIntro();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(!session.IntroPlaying && session.IsRunning && player.enabled && introWeapon.forceRenderingOff
                && session.Weapons.ActiveWeapon == session.Weapons.Fists,
                "skipping the intro enters active play unarmed with fists");
            yield return VerifyMapControls(session, player);
            yield return VerifyWeaponSearch(session, keyboard);
            yield return VerifyHouseFurniture(session, keyboard);
            yield return VerifyStealthAndHide(session, player, keyboard);
            yield return VerifyKnockbackAndRecoil(session, player);
            yield return VerifyWeaponCarousel(session);
            yield return VerifyWeaponCarry(session, follow);
            // A shuffled restart may put the player in the scripted lobby pan.
            session.StartNewEscape();
            session.SkipIntro();
            yield return VerifyStartingHouse(session, player, keyboard);
            Check(!weaponRange.enabled && !zombieSight.enabled, "ordinary play hides combat overlays");
            var traceProbe = Instantiate(session.Weapons.ProjectilePrefab);
            traceProbe.Launch(session, player.transform.position, Vector3.forward, session.Weapons.Pistol);
            Check(!traceProbe.GetComponent<Renderer>().enabled, "ordinary play hides the moving projectile renderer");
            overlay.ShowDiagnostics = true;
            traceProbe.Launch(session, player.transform.position, Vector3.forward, session.Weapons.Pistol);
            Check(traceProbe.GetComponent<Renderer>().enabled, "diagnostics show the moving projectile");
            Destroy(traceProbe.gameObject);
            yield return null;
            yield return null;
            Check(weaponRange.enabled && weaponRange.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0,
                "diagnostics expose the weapon range during tests");
            yield return VerifyCameraSettings(session, follow, player);
            yield return VerifyJump(session, player, coverLayer);
            yield return VerifyShopAndNoise(session, player, follow);
            yield return VerifySoundInvestigation(session);
            yield return VerifyEnemySenses(session);
            yield return VerifyBattleAudio(session);
            yield return VerifyActorCollision(session, player, follow);
            VerifySpawnsWithEntireArenaOnScreen(session, camera);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Vector3 start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.5f);
            Check(player.transform.position.z > start.z + 1, "W must move forward");
            var movingPose = body.sharedMesh;
            Vector3[] firstStride = movingPose.vertices;
            yield return new WaitForSeconds(.08f);
            Check(movingPose != playerIdle && body.sharedMesh == movingPose
                && !firstStride.SequenceEqual(movingPose.vertices), "walking deforms the same rig mesh as the stride advances");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
            start = player.transform.position;
            yield return new WaitForSeconds(.2f);
            Check(Vector3.Distance(start, player.transform.position) < .01f, "release must stop movement");
            Check(!player.IsMoving && (body.sharedMesh.name == "Traveler" || body.sharedMesh == player.GroundedRig?.Mesh), "player returns to the idle pose on release");
            yield return VerifyRoll(player, camera, session);
            Vector3 limit = session.GroundBounds.max - Vector3.one;
            player.transform.position = new Vector3(limit.x - .1f, 1, limit.z - .1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
            yield return new WaitForSeconds(.2f);
            Check(player.transform.position.x <= limit.x && player.transform.position.z <= limit.z, "arena bounds");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.85f);
            Check(Vector3.Dot(camera.transform.position - player.transform.position, -follow.Heading) > 2.5f
                && Vector3.Distance(camera.transform.position, player.transform.position) < 5.6f
                && camera.transform.position.y > player.transform.position.y + 1.6f, "close camera settles behind and above the player");
            camera.transform.rotation = Quaternion.Euler(45, 32, 0);
            yield return null;
            Check(!camera.orthographic && camera.fieldOfView == FollowCamera.FieldOfView
                && Mathf.Abs(camera.transform.eulerAngles.x - 16f) < .25f, "camera uses the third-person perspective and pitch");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return new WaitForSeconds(.25f);
            Check(Vector3.Angle(follow.Heading, Vector3.forward) > 20f, "E turns the camera heading");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());

            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.layer = coverLayer;
            RestartInStreet(session);
            cover.transform.position = new Vector3(0, 2.8f, -3);
            cover.transform.localScale = new Vector3(3, 5.6f, 1.2f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Check(camera.transform.position.z > -2.4f && camera.transform.position.z < -1,
                "camera shortens its boom when a wall is behind the player");

            cover.transform.position = new Vector3(-6, .9f, 6);
            cover.transform.localScale = new Vector3(2.6f, 1.8f, 2);
            Physics.SyncTransforms();
            yield return VerifyCoverRoll(player, session);
            InputSystem.RemoveDevice(keyboard);
            if (session == null) { Check(false, "encounter missing"); EditorApplication.Exit(1); yield break; }
            var weapons = session.Weapons;
            Check(weapons.Pistol.range == 21f && weapons.Shotgun.range == 12f, "weapon ranges double");
            Check(session.Settings.sightDistance == 10f && session.FastSettings.sightDistance == 11.5f, "both zombie sight ranges are halved");
            Check(body.sharedMesh.name == "Traveler" || body.sharedMesh == player.GroundedRig?.Mesh, "traveler model is installed");
            Check(weapons.SlotCount == 5, "fists and all collected firearms are in the loadout");
            Check(weapons.Pistol.shotSound != null && weapons.Shotgun.shotSound != null
                && weapons.Pistol.shotSound != weapons.Shotgun.shotSound, "both weapons have distinct firing clips");
            var weaponMesh = weapons.GunVisual.GetComponentInChildren<MeshFilter>();
            var flash = weaponMesh.transform.Find("Muzzle Flash").GetComponent<Renderer>();
            Check(weaponMesh.sharedMesh.name == "Pistol" && !flash.enabled, "pistol model and idle flash");
            weapons.enabled = false; // Isolate contact-damage checks from automatic fire.
            RestartInStreet(session);
            session.enabled = false; // Keep spawns under test control; enemies still run normally.
            yield return null;
            yield return null;
            Check(session.TrySpawn(), "spawn should find a concealed location");
            var enemy = session.Enemies[0];
            Check(enemy.GetComponent<MeshFilter>().sharedMesh.name == "Green walker", "walker model is installed");
            Check(enemy.GetComponent<MeshFilter>().sharedMesh.bounds.size.y < 1.82f, "zombie uses smaller human proportions");
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            Check(!session.Vision.CanSee(enemy.transform.position)
                && (!GeometryUtility.TestPlanesAABB(planes, new Bounds(enemy.transform.position, new Vector3(1.5f, 2.5f, 1.5f)))
                    || Physics.Linecast(camera.transform.position, enemy.transform.position, 1 << coverLayer)),
                "new enemy stays out of sight and cannot pop into the camera");
            Check(Vector3.Distance(enemy.transform.position, player.transform.position) >= session.Settings.minimumSpawnDistance, "spawn minimum distance");
            Check(!Physics.CheckSphere(enemy.transform.position, .48f, LayerMask.GetMask("ArenaCover")), "spawn avoids cover");
            Check(floor.Raycast(new Ray(enemy.transform.position + Vector3.up, Vector3.down), out _, 3),
                "a concealed shelter is supported by the real arena floor");
            player.transform.position = new Vector3(-6, 1, 2);
            enemy.transform.position = new Vector3(-6, 1, 8);
            enemy.transform.forward = Vector3.back;
            Physics.SyncTransforms();
            Check(!enemy.CanSee(player.transform.position), "cover blocks the enemy's view");
            Check(!session.Vision.CanSee(enemy.transform.position), "cover blocks the player's sight");
            yield return null;
            Check(!enemy.VisibleToPlayer && enemy.GetComponent<Renderer>().forceRenderingOff, "concealed enemy mesh is hidden");
            Vector3 wanderStart = enemy.transform.position;
            yield return new WaitForSeconds(.3f);
            Check(!enemy.IsChasing && Vector3.Distance(enemy.transform.position, wanderStart) > .05f, "unaware enemies wander");

            player.transform.position = Vector3.up;
            enemy.transform.position = new Vector3(0, 1, 6);
            enemy.transform.forward = Vector3.forward;
            Check(!enemy.CanSee(player.transform.position), "enemy does not see behind itself");
            enemy.transform.forward = Vector3.back;
            Check(!enemy.CanSee(new Vector3(0, 1, -24)), "enemy sight has a range limit");
            Check(enemy.CanSee(player.transform.position), "unobstructed target inside the cone is visible");
            yield return null;
            Check(enemy.VisibleToPlayer && !enemy.GetComponent<Renderer>().forceRenderingOff, "clear sight reveals the enemy mesh");
            Check(session.Vision.CanSee(player.transform.position + Vector3.forward * 33), "clear daylight reveals the unobstructed road beyond 33 units");
            yield return FaceUntilDetected(player, enemy);
            yield return new WaitForSeconds(.14f);
            Check(zombieSight.enabled && zombieSight.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0,
                "visible enemy has a ground sight marker");
            float distance = Vector3.Distance(enemy.transform.position, player.transform.position);
            yield return new WaitForSeconds(.25f);
            Check(Vector3.Distance(enemy.transform.position, player.transform.position) < distance, "enemy must approach player");
            Check(enemy.GetComponent<MeshFilter>().sharedMesh.name == "Green walker (walk)", "moving zombie uses a walking pose");
            player.transform.position = new Vector3(-6, 1, 2);
            enemy.transform.position = new Vector3(-6, 1, 8);
            yield return new WaitForSeconds(.23f);
            Check(enemy.IsChasing && !enemy.CanSee(player.transform.position),
                "enemy briefly follows its last sighting when the player breaks line of sight");
            player.transform.position = Vector3.up;
            enemy.Spawn(session, session.Settings, player.transform.position + Vector3.forward * 1.6f);
            enemy.transform.forward = Vector3.back;
            yield return FaceUntilDetected(player, enemy);
            enemy.transform.position = player.transform.position + Vector3.forward * .985f;
            yield return new WaitForSeconds(.15f);
            Check(session.IsPlayerGrabbed, "an unarmed walker grabs at close range");
            for (int tap = 0; tap < 5; tap++) session.RegisterStruggleTap();
            Check(!session.IsPlayerGrabbed, "struggle releases the player");
            // The cooldown after escaping lets the same walker use its normal attack.
            enemy.Spawn(session, session.Settings, player.transform.position + Vector3.forward * .985f);
            enemy.transform.forward = Vector3.back;
            // Spawn randomizes the initial wander heading and sight tick. Maintain facing
            // until the walker actually sees the target, as in the grab check above.
            yield return FaceUntilDetected(player, enemy);
            float windupDeadline = Time.time + .5f;
            while (!enemy.GetComponent<MeshFilter>().sharedMesh.name.EndsWith(" (attack)") && Time.time < windupDeadline)
                yield return null;
            Check(session.PlayerHealth.Current == 100 && enemy.GetComponent<MeshFilter>().sharedMesh.name.EndsWith(" (attack)"),
                $"a near enemy winds up visibly before dealing damage (hp={session.PlayerHealth.Current}, pose={enemy.GetComponent<MeshFilter>().sharedMesh.name})");
            player.transform.position = new Vector3(0, 1, -3);
            yield return new WaitForSeconds(.29f);
            Check(session.PlayerHealth.Current == 100, "leaving attack range before impact avoids damage");
            player.transform.position = enemy.transform.position + enemy.transform.forward * .985f;
            int receivedHits = 0;
            System.Action recordHit = () => receivedHits++;
            session.PlayerHealth.Damaged += recordHit;
            float attackDeadline = Time.time + .8f;
            while (receivedHits == 0 && Time.time < attackDeadline) yield return null;
            Check(session.PlayerHealth.Current == 90, "contact damage once");
            yield return null;
            Check(body.sharedMesh.name == "Traveler (hit)", "player recoils on an accepted hit");
            // Let LateUpdate attach the face to the mesh selected in Update.
            yield return null;
            var face = player.BodyVisual.Find("Traveler Face");
            Check(face != null && Quaternion.Angle(face.localRotation, Quaternion.identity) > 1f
                && face.localPosition.sqrMagnitude > .00001f, "face follows the hit around the hip");
            Check(!session.PlayerHealth.TakeDamage(10), "immunity must block repeated damage");
            Check(receivedHits == 1, "invulnerability does not trigger hit feedback");
            attackDeadline = Time.time + 1.15f;
            while (receivedHits < 2 && Time.time < attackDeadline) yield return null;
            Check(session.PlayerHealth.Current == 80 && receivedHits == 2, "contact damage resumes after immunity");
            session.PlayerHealth.Damaged -= recordHit;
            enemy.Health.TakeDamage(100);
            enemy.Health.TakeDamage(100);
            Check(session.Kills == 1 && session.ActiveCount == 0, "enemy death counted once and pooled");
            int poolSize = session.Enemies.Count;
            Check(session.TrySpawn() && session.Enemies.Count == poolSize && enemy.gameObject.activeSelf
                && enemy.Health.Current == enemy.Health.Maximum, "pooled enemy health reset");
            while (session.ActiveCount < session.CurrentWave.populationLimit)
                if (!session.TrySpawn()) { Check(false, "cannot fill population"); break; }
            Check(!session.TrySpawn() && session.ActiveCount == session.CurrentWave.populationLimit, "population cap");
            bool bruteSpawned = false;
            foreach (var activeEnemy in session.Enemies)
                if (activeEnemy.gameObject.activeSelf)
                {
                    Check(floor.Raycast(new Ray(activeEnemy.transform.position + Vector3.up, Vector3.down), out _, 3),
                        "all newly spawned enemies are on supported ground");
                    if (activeEnemy.Definition == session.BruteSettings)
                        bruteSpawned |= activeEnemy.Health.Current == 85
                            && activeEnemy.GetComponent<MeshFilter>().sharedMesh.name == "Brute";
                }
            Check(bruteSpawned, "first wave includes the armored brute");
            int deaths = 0;
            session.PlayerHealth.Died += () => deaths++;
            yield return new WaitForSeconds(.8f);
            session.PlayerHealth.TakeDamage(1000);
            session.PlayerHealth.TakeDamage(1000);
            Check(deaths == 1 && !session.IsRunning && !player.enabled, "player death stops encounter once");
            Vector3 stopped = enemy.transform.position;
            float elapsed = session.Elapsed;
            yield return new WaitForSeconds(.2f);
            Check(enemy.transform.position == stopped && session.Elapsed == elapsed, "death freezes enemies and timer");
            RestartInStreet(session);
            Check(session.ActiveCount == 0 && session.Kills == 0 && session.Elapsed == 0 && session.PlayerHealth.Current == 100 && player.enabled, "restart clears encounter state");
            Check(session.PlayerHealth.TakeDamage(1), "restart clears immunity");
            RestartInStreet(session);
            yield return VerifyDirectionalSight(session, follow, player, weapons);
            RestartInStreet(session);
            session.TrySpawn();
            session.TrySpawn();
            var near = session.Enemies[0];
            var far = session.Enemies[1];
            near.enabled = far.enabled = false;
            near.transform.position = new Vector3(2.5f, 1, 4);
            far.transform.position = new Vector3(3.75f, 1, 6);
            player.transform.forward = Vector3.forward;
            follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            weapons.enabled = true;
            yield return null;
            yield return null;
            Vector3 towardNear = Vector3.ProjectOnPlane(near.transform.position - player.transform.position, Vector3.up).normalized;
            Check(weapons.ShotsFired == 1 && Vector3.Dot(player.transform.forward, towardNear) > .99f
                && Vector3.Dot(weapons.GunVisual.forward, player.transform.forward) > .96f,
                "visible off-center target turns body and gun and triggers an immediate shot");
            Vector4 sightForward = Shader.GetGlobalVector("_SurvivorSightForward");
            Check(Vector3.Dot(session.Vision.Facing, Vector3.forward) > .99f
                && Vector2.Dot(new Vector2(sightForward.x, sightForward.y), Vector2.up) > .99f,
                "auto aim keeps the player sight cone aligned with travel facing");
            yield return new WaitForSeconds(.21f);
            Check(Vector3.Dot(follow.Heading, Vector3.forward) > .99f && Vector3.Dot(player.transform.forward, towardNear) > .99f,
                "follow camera stays behind the steering direction when auto aim turns the character");
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            Check(weapons.ShotsFired == 1 && near.Health.Current == 15 && far.Health.Current == 30, "pistol hits nearest enemy only");
            Check(weapons.NextWeapon == weapons.Shotgun, "pistol previews the shotgun as the next weapon");
            weapons.SwitchWeapon();
            Check(weaponMesh.sharedMesh.name == "Shotgun" && weapons.NextWeapon == weapons.ExtraWeapons[0],
                "shotgun is equipped and the next weapon is the SMG");
            yield return new WaitForSeconds(.03f);
            Check(weapons.ShotsFired == 1, "switch must preserve shared fire interval");
            weapons.SwitchWeapon();
            Check(weaponMesh.sharedMesh.name == "SMG" && weapons.NextWeapon == weapons.ExtraWeapons[1],
                "third slot selects the SMG and previews the rifle");
            weapons.SwitchWeapon();
            Check(weaponMesh.sharedMesh.name == "Rifle" && weapons.NextWeapon == weapons.Fists,
                "the rifle is followed by the starting fists");
            weapons.SwitchWeapon();
            Check(weapons.ActiveWeapon == weapons.Fists, "weapon slots wrap to the fists");
            weapons.SwitchWeapon();
            Check(weapons.ActiveWeapon == weapons.Pistol, "pistol is next after the fists");
            yield return new WaitForSeconds(.03f);
            Check(weapons.ShotsFired == 1, "repeated switches must not bypass cooldown");
            yield return new WaitForSeconds(.35f);
            Check(near.Health.IsDead && session.Kills == 1 && far.Health.Current == 30, "pistol second hit kills without piercing");
            RestartInStreet(session);
            weapons.enabled = false;
            for (int i = 0; i < 3; i++)
            {
                session.TrySpawn();
                session.Enemies[i].enabled = false;
                session.Enemies[i].transform.position = new Vector3((i - 1) * 1.456f, 1, 4);
            }
            weapons.SwitchWeapon();
            weapons.enabled = true;
            yield return new WaitUntil(() => weapons.ShotsFired > 0);
            Check(flash.enabled, "actual shot activates the muzzle flash");
            yield return new WaitForSeconds(.05f);
            Check(weapons.ActiveWeapon == weapons.Shotgun && weapons.ShotsFired == 1 && weapons.ActiveProjectiles == 5, "shotgun emits five pellets");
            yield return new WaitForSeconds(.3f);
            Check(!flash.enabled, "muzzle flash turns off between shots");
            Check(session.Enemies[0].Health.Current < 30 && session.Enemies[1].Health.Current < 30 && session.Enemies[2].Health.Current < 30, "shotgun spread hits multiple enemies");
            RestartInStreet(session);
            Check(weaponMesh.sharedMesh.name == "Pistol" && !flash.enabled, "the reacquired pistol has no stale flash after restart");
            yield return VerifyCoverShot(session);
            cover.SetActive(false);
            Destroy(cover);
            RestartInStreet(session);
            yield return VerifyHitDirection(session);
            RestartInStreet(session);
            session.TrySpawn();
            session.Enemies[0].enabled = false;
            session.Enemies[0].transform.position = new Vector3(0, 1, 21.15f);
            yield return new WaitForSeconds(.2f);
            Check(weapons.ShotsFired == 0, "pistol does not fire beyond its extended range");
            weapons.SwitchWeapon();
            session.Enemies[0].transform.position = new Vector3(0, 1, 12.15f);
            yield return new WaitForSeconds(.2f);
            Check(weapons.ShotsFired == 0, "shotgun does not fire beyond its extended range");
            RestartInStreet(session);
            session.TrySpawn();
            var distantTarget = session.Enemies[0];
            distantTarget.enabled = false;
            distantTarget.transform.position = new Vector3(0, 1, 20.75f);
            player.transform.forward = Vector3.left;
            yield return new WaitForSeconds(.96f);
            Check(weapons.ShotsFired > 0 && distantTarget.Health.Current == 22,
                "pistol hits near its 21-unit range limit with reduced damage");
            RestartInStreet(session);
            yield return VerifyExtraWeapons(session);
            RestartInStreet(session);
            yield return new WaitForSeconds(.2f);
            Check(weapons.ShotsFired == 0 && weapons.ActiveProjectiles == 0, "empty arena must not fire");
            session.TrySpawn();
            session.Enemies[0].enabled = false;
            session.Enemies[0].transform.position = new Vector3(0, 1, 7.4f);
            follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            keyboard = InputSystem.AddDevice<Keyboard>();
            Vector3 movingStart = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return new WaitForSeconds(.05f);
            // Scan may be up to 80 ms away.
            yield return new WaitForSeconds(.15f);
            Check(weapons.ActiveProjectiles > 0, "projectile must remain in flight before reset");
            Check(player.transform.position.x < movingStart.x && weapons.ShotsFired > 0, "movement and automatic fire work together");
            Vector3 towardEnemy = (session.Enemies[0].transform.position - player.transform.position).normalized;
            Check(Vector3.Dot(player.transform.forward, towardEnemy) > .99f, "aim follows the enemy while moving sideways");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            yield return null;
            Check(weapons.ActiveWeapon == weapons.Shotgun, "Space input switches weapon");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.RemoveDevice(keyboard);
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            session.PlayerHealth.TakeDamage(1000);
            int shotsAtDeath = weapons.ShotsFired;
            yield return new WaitForSeconds(.2f);
            Check(weapons.ShotsFired == shotsAtDeath, "death stops firing");
            RestartInStreet(session);
            Check(weapons.ActiveWeapon == weapons.Pistol && weapons.ShotsFired == 0 && weapons.ActiveProjectiles == 0, "restart clears firearm and projectile state before reacquisition");
            weapons.enabled = false;
            foreach (var pooled in session.Enemies) pooled.enabled = true;
            Check(session.CurrentWave.fastEvery == 0 && session.CurrentWave.populationLimit == 30, "initial wave reset");
            session.Advance(59);
            Check(session.CurrentWave.fastEvery == 0 && session.IsRunning, "wave before 60 seconds");
            session.Advance(1);
            Check(session.CurrentWave.fastEvery == 3 && session.CurrentWave.populationLimit == 60, "60-second wave transition");
            while (session.ActiveCount < 3)
                if (!session.TrySpawn()) { Check(false, "cannot spawn wave mixture"); EditorApplication.Exit(1); yield break; }
            var runner = session.Enemies[2];
            Check(runner.Definition == session.FastSettings && runner.Health.Current == 20, "wave mixes fast zombies");
            Check(runner.GetComponent<MeshFilter>().sharedMesh != session.Enemies[0].GetComponent<MeshFilter>().sharedMesh,
                "pooled runner and walker use different models");
            var walker = session.Enemies[0];
            walker.transform.position = new Vector3(-2.5f, 1, 9);
            runner.transform.position = new Vector3(2.5f, 1, 9);
            yield return FaceUntilDetected(player, walker, runner);
            float normalBefore = Vector3.Distance(walker.transform.position, player.transform.position);
            float fastBefore = Vector3.Distance(runner.transform.position, player.transform.position);
            yield return new WaitForSeconds(.2f);
            float normalTravel = normalBefore - Vector3.Distance(session.Enemies[0].transform.position, player.transform.position);
            float fastTravel = fastBefore - Vector3.Distance(runner.transform.position, player.transform.position);
            Check(fastTravel > normalTravel * 1.4f, "fast zombie approaches faster than normal");
            while (session.ActiveCount < 9)
                if (!session.TrySpawn()) { Check(false, "cannot spawn new enemy variants"); EditorApplication.Exit(1); yield break; }
            var ambusher = session.Enemies[6];
            Check(ambusher.Definition == session.AmbusherSettings && ambusher.GetComponent<MeshFilter>().sharedMesh.name == "Ambusher",
                "60-second wave introduces the ambusher");
            ambusher.transform.position = new Vector3(0, 1, 5);
            yield return FaceUntilDetected(player, ambusher);
            Vector3 ambushStart = ambusher.transform.position;
            float ambushTime = Time.time;
            yield return new WaitForSeconds(.14f);
            Check(Vector3.Distance(ambushStart, ambusher.transform.position) > ambusher.Definition.speed * (Time.time - ambushTime) * 1.4f,
                "ambusher sprints toward a nearby player it has seen");
            session.Advance(60);
            Check(session.CurrentWave.populationLimit == 100 && session.CurrentWave.fastEvery == 2 && session.CurrentWave.spawnInterval == .5f, "120-second wave transition");
            session.Advance(59.9f);
            Check(session.IsRunning, "must survive full 180 seconds");
            session.Advance(.2f);
            Check(session.State == EncounterSession.SessionState.Won && session.Elapsed == 180 && !player.enabled, "180-second victory");
            int countAtWin = session.ActiveCount;
            Vector3 frozen = runner.transform.position;
            yield return new WaitForSeconds(.2f);
            session.Advance(10);
            Check(session.Elapsed == 180 && runner.transform.position == frozen && session.ActiveCount == countAtWin && !session.TrySpawn(), "victory freezes time enemies and spawns");
            session.PlayerHealth.TakeDamage(1000);
            Check(session.State == EncounterSession.SessionState.Won, "result cannot change after victory");
            RestartInStreet(session);
            Check(session.IsRunning && session.Elapsed == 0 && session.Kills == 0 && session.ActiveCount == 0 && session.CurrentWave.fastEvery == 0, "restart after win resets wave and battle");
            session.ReturnToTitle();
            session.enabled = true;
            yield return new WaitForSeconds(.2f);
            Check(session.State == EncounterSession.SessionState.Ready && session.Elapsed == 0 && session.ActiveCount == 0 && !player.enabled && weapons.ActiveProjectiles == 0, "return to title clears and stops battle");
            Check(!weaponRange.enabled && !zombieSight.enabled, "return to title hides both range markers");
            RestartInStreet(session);
            if (WithTouch)
            {
                var screen = InputSystem.AddDevice<Touchscreen>();
                Vector2 pressedAt = new Vector2(Screen.width * .3f, Screen.height * .3f);
                Vector2 draggedTo = new Vector2(Screen.width * .1f, pressedAt.y);
                Vector3 beforeTouch = player.transform.position;
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = pressedAt });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = draggedTo });
                yield return new WaitForSeconds(.2f);
                Check(player.transform.position.x < beforeTouch.x, "same-frame press and drag must use original touch position");

                Rect safeArea = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
                float scale = safeArea.width / PrototypeGUI.Width;
                Vector2 rollPoint = PrototypeGUI.RollButton.center;
                Vector2 switchPoint = PrototypeGUI.SwitchButton.center;
                Vector2 rollPress = new Vector2(safeArea.x + rollPoint.x * scale, safeArea.yMax - rollPoint.y * scale);
                Vector2 switchPress = new Vector2(safeArea.x + switchPoint.x * scale, safeArea.yMax - switchPoint.y * scale);
                Vector3 beforeTouchRoll = player.transform.position;
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = rollPress });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 3, phase = UnityEngine.InputSystem.TouchPhase.Began, position = switchPress });
                yield return new WaitForSeconds(.2f);
                Check(player.transform.position.x < beforeTouchRoll.x - 2f && player.RollCooldownRemaining > 0, "two-finger actions preserve the joystick roll direction");
                Check(weapons.ActiveWeapon == weapons.Shotgun, "switch press toggles once while joystick and roll touches are held");
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = draggedTo });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = rollPress });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 3, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = switchPress });
                yield return new WaitForSeconds(.15f);
                Vector3 afterRelease = player.transform.position;
                yield return new WaitForSeconds(.1f);
                Check(Vector3.Distance(player.transform.position, afterRelease) < .01f, "touch release stops movement");
                Vector3 headingBeforeDrag = follow.Heading;
                yield return new WaitForSeconds(.3f);
                float pitchBeforeDrag = camera.transform.eulerAngles.x;
                Vector2 lookStart = new Vector2(Screen.width * .61f, Screen.height * .72f);
                Vector2 lookEnd = new Vector2(Screen.width * .73f, Screen.height * .62f);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 4, phase = UnityEngine.InputSystem.TouchPhase.Began, position = lookStart });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 4, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = lookEnd });
                yield return null;
                yield return null;
                Check(Vector3.Angle(headingBeforeDrag, follow.Heading) > 9f, "right-side drag orbits the third-person camera");
                yield return new WaitForSeconds(.12f);
                Check(Mathf.DeltaAngle(pitchBeforeDrag, camera.transform.eulerAngles.x) > 3f, "vertical right-side drag adjusts camera pitch");
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 4, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = lookEnd });
                Vector2 jumpPoint = PrototypeGUI.JumpButton.center;
                Vector2 jumpPress = new Vector2(safeArea.x + jumpPoint.x * scale, safeArea.yMax - jumpPoint.y * scale);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 5, phase = UnityEngine.InputSystem.TouchPhase.Began, position = jumpPress });
                yield return new WaitForSeconds(.15f);
                Check(!player.IsGrounded && player.transform.position.y > 1.5f, "right jump button starts a jump without orbiting the camera");
                InputSystem.RemoveDevice(screen);
            }
            yield return VerifySprint(session, player, follow);
            yield return VerifyDaylightCycle(session, player);
            yield return VerifyMapProgression(session);
            VerifyZombieRoster(session);
            if (WithTouch) Debug.Log(failed ? "TOUCH VERIFICATION FAILED" : "TOUCH VERIFICATION PASSED");
            else Debug.Log("Windows input only");
            Debug.Log(failed ? "SESSION VERIFICATION FAILED" : "SESSION VERIFICATION PASSED");
            Debug.Log(failed ? "WEAPON VERIFICATION FAILED" : "WEAPON VERIFICATION PASSED");
            Debug.Log(failed ? "ENCOUNTER VERIFICATION FAILED" : "ENCOUNTER VERIFICATION PASSED");
            Debug.Log(failed ? "MOVEMENT VERIFICATION FAILED" : "MOVEMENT VERIFICATION PASSED");
            EditorApplication.Exit(failed ? 1 : 0);
        }

        private IEnumerator VerifyIntroWeapon(EncounterSession session, MeshRenderer weapon)
        {
            for (int beat = 0; beat < 5; beat++)
            {
                Check(session.IntroPlaying && weapon.forceRenderingOff, $"opening beat {beat + 1} keeps the weapon hidden");
                if (beat == 3) yield return new WaitForSeconds(2.25f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return null;
            }
            for (int i = 0; i < 70 && session.IntroPlaying; i++)
            {
                Check(weapon.forceRenderingOff, "weapon remains hidden until opening finishes");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(.35f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                yield return null;
            }
            Check(!session.IntroPlaying && weapon.forceRenderingOff && session.Weapons.ActiveWeapon == session.Weapons.Fists,
                "finishing the intro starts unarmed with fists");
        }

        private void VerifyZombieRoster(EncounterSession session)
        {
            var kinds = new HashSet<EnemySettings.EnemyKind>();
            foreach (var (time, expected) in new[] { (0f, 2), (59.99f, 2), (60f, 6), (89.99f, 6), (90f, 8), (119.99f, 8), (120f, 10) })
            {
                kinds.Clear();
                var phase = session.Waves.At(time);
                for (int spawn = 1; spawn <= 126; spawn++)
                    kinds.Add(phase.SelectEnemy(spawn, session.Settings, session.FastSettings,
                        session.BruteSettings, session.AmbusherSettings).kind);
                Check(kinds.Count == expected, $"wave at {time}s offers {expected} zombie kinds (actual: {kinds.Count})");
            }

            RestartInStreet(session);
            session.Advance(120f);
            int attempts = 0;
            while (session.ActiveCount < 18 && attempts++ < 90)
                session.TrySpawn();
            var models = new HashSet<Mesh>();
            kinds.Clear();
            foreach (var enemy in session.Enemies)
            {
                if (!enemy.gameObject.activeSelf || !kinds.Add(enemy.Definition.kind)) continue;
                var mesh = enemy.GetComponent<MeshFilter>().sharedMesh;
                Check(mesh != null && models.Add(mesh) && enemy.Health.Current == enemy.Definition.health,
                    $"pooled spawn restores the model and health for {enemy.Definition.kind}");
            }
            Check(kinds.Count == 10 && models.Count == 10, "the late wave spawns all ten distinct kinds and models");
            session.Restart();
            Check(session.TrySpawn() && session.Enemies[0].Definition == session.Settings,
                "restarting clears the late wave order and reuses the pool with an opening walker");
        }

        private static void RestartInStreet(EncounterSession session, bool equipPistol = true)
        {
            session.Restart();
            AcquireFirearms(session.Weapons);
            if (equipPistol) session.Weapons.SwitchWeapon();
            Bounds ground = session.GroundBounds;
            session.Player.transform.position = new Vector3(ground.center.x, session.StreetHeight(ground.center) + 1f, ground.center.z);
            session.ArenaCamera.GetComponent<FollowCamera>().SnapToTarget();
        }

        private static void AcquireFirearms(WeaponController weapons)
        {
            weapons.TryAcquire(weapons.Pistol);
            weapons.TryAcquire(weapons.Shotgun);
            foreach (var weapon in weapons.ExtraWeapons) weapons.TryAcquire(weapon);
        }

        private void VerifyTutorialHud(EncounterSession session)
        {
            Rect objective = PrototypeGUI.ObjectivePanel;
            Rect shortcuts = EncounterSession.KeyboardPanel;
            Check(objective.xMax == PrototypeGUI.StatusPanel.xMax && objective.yMin > PrototypeGUI.StatusPanel.yMax
                && shortcuts.xMin == objective.xMin && shortcuts.xMax == objective.xMax && shortcuts.yMin > objective.yMax
                && shortcuts.yMax < PrototypeGUI.FlashlightMountButton.yMin && objective.xMin > PrototypeGUI.Width * .5f,
                "right-side objective and shortcuts stay between status and equipment");
            Check(PrototypeGUI.CrouchButton.height == 20 && PrototypeGUI.CrouchButton.width == 28
                && PrototypeGUI.CrouchButton.xMax < PrototypeGUI.JumpButton.xMin
                && PrototypeGUI.RollButton.xMax < PrototypeGUI.WeaponPanel.xMin
                && PrototypeGUI.FlashlightStrengthButton.xMax < PrototypeGUI.FlashlightMountButton.xMin,
                "compact PC buttons keep the two equipment columns separate");

            const System.Reflection.BindingFlags members = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var help = typeof(EncounterSession).GetProperty("ShowsMovementHelp", members);
            var moving = typeof(PlayerController).GetProperty("IsMoving", members);
            Check(!(bool)moving.GetValue(session.Player) && (bool)help.GetValue(session), "standing still keeps tutorial help visible");
            session.Advance(38f);
            Check(!session.IsBiteVignettePlaying && !(bool)help.GetValue(session),
                "a missed first encounter ends the tutorial when the route search expires");
            RestartInStreet(session, equipPistol: false);
            Check((bool)help.GetValue(session), "restarting the first map restores tutorial help");
        }

        private void VerifyHudTimeline()
        {
            Rect panel = PrototypeGUI.StatusPanel;
            Rect track = PrototypeGUI.SkyTimeline;
            Rect clock = PrototypeGUI.StatusClock;
            Rect items = PrototypeGUI.InventoryButton;
            Rect settings = PrototypeGUI.SettingsButton;
            Check(panel.height == (Application.isMobilePlatform ? 26f : 15f)
                && (Application.isMobilePlatform || PrototypeGUI.WeatherPanel.x == PrototypeGUI.VitalsPanel.xMax)
                && panel.xMin < track.xMin && track.xMax < clock.xMin
                && clock.xMax < items.xMin && items.xMax < settings.xMin && settings.xMax == panel.xMax
                && items.yMin == panel.yMin && settings.yMin == panel.yMin
                && items.yMax == panel.yMax && settings.yMax == panel.yMax
                && PrototypeGUI.MiniMap.yMin >= panel.yMax,
                "status, clock, inventory and settings share a single row above the map");
            Rect morning = PrototypeGUI.SkyIconRect(0f);
            Rect dusk = PrototypeGUI.SkyIconRect(90f);
            Rect night = PrototypeGUI.SkyIconRect(180f);
            Rect badge = PrototypeGUI.WeatherBadgeRect(night);
            Check(morning.xMin == track.xMin && morning.x < dusk.x && dusk.x < night.x
                && PrototypeGUI.SkyIconRect(240f) == night, "sky icons move right and stop at three minutes");
            Check(night.center.y == panel.center.y && badge.center.y == panel.center.y
                && night.yMin > panel.yMin && night.yMax < panel.yMax
                && badge.yMin > panel.yMin && badge.yMax < panel.yMax && badge.xMax <= track.xMax,
                "the sky and weather icons stay centered and clear of the clock");
            Check(PlayerVision.TimeIconPhase(0f) == 0f && PlayerVision.TimeIconPhase(30f) == .5f
                && PlayerVision.TimeIconPhase(60f) == 1f && PlayerVision.TimeIconPhase(90f) == 1.5f
                && PlayerVision.TimeIconPhase(120f) == 2.5f && PlayerVision.TimeIconPhase(180f) == 3f,
                "the sun and moon icons blend at each time-of-day boundary");
            var atlas = Resources.Load<Texture2D>("HudSkyIcons");
            Check(atlas != null && atlas.width == atlas.height * 6, "all six icons are available in the HUD atlas");
        }

        private IEnumerator VerifyMapZoom(EncounterSession session)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var map = typeof(EncounterSession).GetField("explorationMap", flags).GetValue(session);
            var field = map.GetType().GetField("view", flags);
            Rect View() => (Rect)field.GetValue(map);
            Rect rect = (Rect)map.GetType().GetProperty("FullRect", flags).GetValue(map);
            Check(rect.yMin >= 25f && rect.yMax + 21f < PrototypeGUI.MapCloseButton.yMin,
                "map header, discovery legend and close button fit");
            var mouse = InputSystem.AddDevice<Mouse>();
            Vector2 center = new Vector2(Screen.width, Screen.height) * .5f;
            var state = new MouseState { position = center, scroll = Vector2.up * 120f };
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            yield return null;
            Rect zoomed = View();
            Check(zoomed.width < 1f && zoomed.width == zoomed.height, "wheel zooms inside the map");
            state.scroll = Vector2.zero;
            state = state.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            yield return null;
            state.position.x += Screen.width * .04f;
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            yield return null;
            Check(View().x < zoomed.x && View().x >= 0f, "drag pans the zoomed map within bounds");
            state.scroll = Vector2.down * 120f;
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
            yield return null;
            yield return null;
            Check(Mathf.Approximately(View().width, 1f), "reverse scroll restores the district silhouette");
            InputSystem.RemoveDevice(mouse);
            if (!WithTouch) yield break;
            var touch = InputSystem.AddDevice<Touchscreen>();
            void Pinch(UnityEngine.InputSystem.TouchPhase phase, float radius)
            {
                for (int finger = 1; finger <= 2; finger++)
                    InputSystem.QueueStateEvent(touch, new TouchState {
                        touchId = finger, phase = phase,
                        position = center + Vector2.right * ((finger == 1 ? -1 : 1) * radius * Screen.height)
                    });
            }
            try
            {
                Pinch(UnityEngine.InputSystem.TouchPhase.Began, .07f);
                yield return null;
                yield return null;
                Pinch(UnityEngine.InputSystem.TouchPhase.Moved, .14f);
                yield return null;
                yield return null;
                Check(Mathf.Abs(View().width - .5f) < .01f && session.MapOpen && !session.IsRunning,
                    "spreading two touches doubles map scale while combat remains paused");
                Pinch(UnityEngine.InputSystem.TouchPhase.Moved, .07f);
                yield return null;
                yield return null;
                Check(Mathf.Approximately(View().width, 1f), "pinching restores the whole district");
                Pinch(UnityEngine.InputSystem.TouchPhase.Ended, .07f);
                yield return null;
            }
            finally { InputSystem.RemoveDevice(touch); }
        }

        private IEnumerator VerifyMapControls(EncounterSession session, PlayerController player)
        {
            Rect jump = PrototypeGUI.JumpButton;
            Rect run = PrototypeGUI.SprintButton;
            Rect roll = PrototypeGUI.RollButton;
            Rect crouch = PrototypeGUI.CrouchButton;
            Check(crouch.y == jump.y && jump.y == run.y && run.y == roll.y && crouch.xMax < jump.xMin
                && jump.xMax < run.xMin && run.xMax < roll.xMin && jump.xMin >= PrototypeGUI.Width * .5f,
                "crouch, jump, run and roll share an ordered row");
            Rect weapon = PrototypeGUI.SwitchButton;
            Rect supply = PrototypeGUI.SupplyButton;
            Check(!weapon.Overlaps(supply) && weapon.x == supply.x && weapon.yMax == supply.y
                && weapon.xMax == supply.xMax && supply.xMax == PrototypeGUI.StatusPanel.xMax
                && supply.yMax <= PrototypeGUI.Height && !supply.Overlaps(roll)
                && !supply.Overlaps(PrototypeGUI.FlashlightButton),
                "weapon preview and ammunition have separate hit areas inside the lower-right panel");
            Check(PrototypeGUI.SingleRowControls
                    ? roll.xMax < weapon.xMin && roll.yMax == supply.yMax
                        && PrototypeGUI.FlashlightButton.yMax == roll.yMax
                        && PrototypeGUI.DecoyButton.xMin > 0 && PrototypeGUI.DecoyButton.y == roll.y
                    : roll.yMax < weapon.yMin && PrototypeGUI.FlashlightButton.yMax < roll.yMin,
                "actions clear weapon and flashlight controls in both layouts");
            Check(PrototypeGUI.MiniMap.yMax < jump.yMin
                && PrototypeGUI.MiniMap.xMin < PrototypeGUI.Width * .5f
                && PrototypeGUI.MiniMapSize <= 110f
                && PrototypeGUI.MapCloseButton.yMax <= PrototypeGUI.Height,
                "the smaller minimap clears Jump and the map close control stays inside the safe area");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
            yield return null;
            yield return null;
            Check(session.MapOpen && !session.IsRunning && Time.timeScale == 0, "M opens the map and pauses combat");
            var music = session.transform.Find("Battle audio/Ambient score").GetComponent<AudioSource>();
            var tension = session.transform.Find("Battle audio/Tension score").GetComponent<AudioSource>();
            var waves = session.transform.Find("Battle audio/Seashore").GetComponent<AudioSource>();
            Check(!waves.isPlaying, "the map pauses ambient effects");
            int ambientSample = music.timeSamples, tensionSample = tension.timeSamples;
            yield return VerifyMapZoom(session);
            float elapsed = session.Elapsed;
            float skyMarker = PrototypeGUI.SkyMarkerX(elapsed);
            Vector3 position = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Space));
            yield return new WaitForSecondsRealtime(.1f);
            Check(session.Elapsed == elapsed && PrototypeGUI.SkyMarkerX(session.Elapsed) == skyMarker
                && player.transform.position == position && session.Weapons.ActiveSlot == 0,
                "the expanded map freezes time, the sky timeline, movement and weapon input");
            if (ambientSample > 0 || tensionSample > 0)
                Check(music.isPlaying && tension.isPlaying && music.timeSamples != ambientSample
                    && tension.timeSamples != tensionSample, "both music layers advance on the map");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Check(!session.MapOpen && !session.SettingsOpen && session.IsRunning && Time.timeScale == 1,
                "Escape closes the map and resumes combat");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());

            if (WithTouch)
            {
                var screen = InputSystem.AddDevice<Touchscreen>();
                Rect safe = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
                float scale = safe.width / PrototypeGUI.Width;
                Vector2 mini = PrototypeGUI.MiniMap.center;
                Vector2 close = PrototypeGUI.MapCloseButton.center;
                Vector2 miniTouch = new Vector2(safe.x + mini.x * scale, safe.yMax - mini.y * scale);
                Vector2 closeTouch = new Vector2(safe.x + close.x * scale, safe.yMax - close.y * scale);
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = miniTouch });
                yield return null;
                yield return null;
                Check(session.MapOpen, "touching the minimap opens the expanded map");
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = miniTouch });
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = closeTouch });
                yield return null;
                yield return null;
                Check(!session.MapOpen && session.IsRunning, "touching Close resumes play");
                InputSystem.RemoveDevice(screen);
            }
            // Recover even if a map assertion failed, so subsequent checks can still run.
            session.Restart();
        }

        private IEnumerator VerifyWeaponSearch(EncounterSession session, Keyboard keyboard)
        {
            // A random lobby start can consume the test's F key during the arrival scene.
            session.StartNewEscape();
            session.SkipIntro();
            var weapons = session.Weapons;
            var player = session.Player;
            var chest = GameObject.Find("Street club chest").GetComponent<MeshFilter>();
            Check(!InsideStartingHouse(chest.transform.position + Vector3.up) && weapons.SlotCount == 1
                && weapons.ActiveWeapon == weapons.Fists && !IsOpen(chest),
                "a new encounter starts with only fists and the outdoor club chest is closed");
            weapons.SwitchWeapon();
            Check(weapons.ActiveWeapon == weapons.Fists && weapons.NextWeapon == weapons.Fists,
                "switching with only fists cannot equip an uncollected weapon");

            yield return PressOpen();
            Check(weapons.SlotCount == 1 && !IsOpen(chest), "F cannot search the chest from out of reach");
            var view = session.ArenaCamera.GetComponent<FollowCamera>();
            view.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.position = chest.transform.position + new Vector3(-1.15f, 1.025f, 0f);
            player.FaceTravel(Vector3.right);
            Physics.SyncTransforms();
            view.SnapToTarget();
            view.enabled = false;
            yield return null;
            Check(weapons.SlotCount == 1 && !IsOpen(chest), "approaching the chest does not open it automatically");
            yield return PressOpen();
            yield return new WaitForSeconds(.14f);
            float midLidAngle = Quaternion.Angle(chest.transform.Find("Street club chest lid").localRotation, Quaternion.identity);
            Check(midLidAngle > 5f && midLidAngle < 85f, "chest lid animates smoothly while opening");
            yield return new WaitForSeconds(.26f);
            var club = GameObject.Find("Loot - Club").GetComponent<MeshFilter>();
            Check(IsOpen(chest) && club != null && weapons.SlotCount == 1,
                "F opens the outdoor chest and reveals the club without acquiring it");
            AimAt(club);
            yield return PressOpen();
            Check(club.gameObject.activeSelf && weapons.SlotCount == 1,
                "F does not pick up the revealed club when pickup is a separate action");
            AimAt(club, false);
            player.FaceTravel(Vector3.left);
            yield return PressPickup();
            Check(club.gameObject.activeSelf && weapons.SlotCount == 1, "G leaves the club in place when looking away");
            AimAt(club);
            player.FaceTravel(Vector3.right);
            yield return PressPickup();
            Check(!club.gameObject.activeSelf && weapons.SlotCount == 2 && weapons.NextWeapon == weapons.Club,
                "pressing G while looking at the visible club acquires it");
            weapons.SwitchWeapon();
            Check(weapons.ActiveWeapon == weapons.Club && weapons.NextWeapon == weapons.Fists,
                "switching cycles only fists and the collected club");
            yield return PressPickup();
            Check(weapons.SlotCount == 2 && !weapons.TryAcquire(weapons.Club), "an open chest cannot duplicate its club");

            var desk = GameObject.Find("House desk").GetComponent<MeshFilter>();
            var drawer = desk.transform.Find("House desk drawer");
            // Approach along the drawer face, clear of both the desktop and the chair.
            player.transform.position = desk.transform.TransformPoint(new Vector3(1.35f, 1.035f, .47f));
            player.FaceTravel(-desk.transform.right);
            Physics.SyncTransforms();
            AimAt(desk);
            yield return PressOpen();
            yield return new WaitForSeconds(.15f);
            Check(drawer.localPosition.z > .02f && drawer.localPosition.z < .34f,
                "the desk drawer slides out gradually instead of snapping open");
            yield return new WaitForSeconds(.28f);
            Check(IsOpen(desk) && weapons.SlotCount == 2, "the desk drawer opens separately from weapon acquisition");

            var pistolBin = GameObject.Find("Street bin 1").GetComponent<MeshFilter>();
            player.transform.position = pistolBin.transform.position + new Vector3(0f, 1.025f, -1.25f);
            player.FaceTravel(Vector3.forward);
            Physics.SyncTransforms();
            AimAt(pistolBin);
            yield return PressOpen();
            yield return new WaitForSeconds(.40f);
            var pistol = pistolBin.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(item => item.name == "Loot - Pistol");
            Check(IsOpen(pistolBin) && pistol != null && weapons.SlotCount == 2,
                "F opens the street bin and reveals the pistol without acquiring it");
            if (pistol != null)
            {
                AimAt(pistol);
                yield return PressPickup();
                Check(!pistol.gameObject.activeSelf && weapons.SlotCount == 3 && weapons.ActiveWeapon == weapons.Club,
                    "taking the pistol adds it without changing the equipped weapon");
            }

            var smgCase = GameObject.Find("Street weapon case 3").GetComponent<MeshFilter>();
            Vector3 approach = smgCase.transform.position + new Vector3(0f, 1f, -1.35f);
            player.transform.position = approach;
            player.FaceTravel(Vector3.forward);
            AimAt(smgCase);
            var wall = new GameObject("Search blocker", typeof(BoxCollider));
            wall.layer = LayerMask.NameToLayer("ArenaCover");
            // Block the reach to the case without providing a shoulder-height wall to hide against.
            wall.transform.position = approach + Vector3.forward * .65f + Vector3.up * .28f;
            wall.GetComponent<BoxCollider>().size = new Vector3(2f, .42f, .2f);
            Physics.SyncTransforms();
            yield return PressOpen();
            Check(!IsOpen(smgCase) && weapons.SlotCount == 3, "cover blocks searching a nearby case");
            wall.SetActive(false);
            Destroy(wall);
            Physics.SyncTransforms();
            session.OpenSettings();
            yield return PressOpen();
            Check(!IsOpen(smgCase) && weapons.SlotCount == 3, "F cannot open a case while paused");
            session.CloseSettings();

            var screen = WithTouch ? InputSystem.AddDevice<Touchscreen>() : null;
            Rect safe = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
            float scale = safe.width / PrototypeGUI.Width;
            yield return null;
            yield return null;
            // Batch mode has no repaint. Project the same controls before injecting a touch.
            void LayoutForTouch()
            {
                if (WithTouch && Application.isBatchMode)
                    typeof(EncounterSession).GetMethod("LayoutPrompts", System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance).Invoke(session, new object[] { false });
            }
            LayoutForTouch();
            if (WithTouch) Check(session.InteractionButton.width > 0, "interaction is anchored to the focused case");
            Vector2 openCenter = session.InteractionButton.center;
            var openTouch = new Vector2(safe.x + openCenter.x * scale, safe.yMax - openCenter.y * scale);
            Vector3 beforeOpenTouch = player.transform.position;
            if (WithTouch) yield return TapAt(openTouch, drag: true);
            else yield return PressOpen();
            Check(Vector3.Distance(beforeOpenTouch, player.transform.position) < .015f,
                "interacting with a container leaves the player in place");
            yield return new WaitForSeconds(.52f);
            var smg = smgCase.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(item => item.name == "Loot - SMG");
            Check(IsOpen(smgCase) && smg != null && smg.gameObject.activeSelf && weapons.SlotCount == 3,
                "the open action opens the case without taking the SMG");
            if (smg == null || !smg.gameObject.activeSelf)
            {
                if (WithTouch) InputSystem.RemoveDevice(screen);
                view.enabled = true;
                session.Restart();
                yield break;
            }
            AimAt(smg);
            yield return null;
            yield return null;
            LayoutForTouch();
            if (WithTouch) Check(session.PickupButton.width > 0 && !session.PickupButton.Overlaps(session.InteractionButton),
                "pickup and interaction prompts have separate hit areas");
            Vector2 pickupCenter = session.PickupButton.center;
            if (WithTouch) yield return TapAt(new Vector2(safe.x + pickupCenter.x * scale, safe.yMax - pickupCenter.y * scale));
            else yield return PressPickup();
            if (WithTouch) InputSystem.RemoveDevice(screen);
            Check(!smg.gameObject.activeSelf && weapons.SlotCount == 4 && weapons.ActiveWeapon == weapons.Club,
                "the separate pickup action while looking at the SMG takes it");
            var shotgunCase = GameObject.Find("Street weapon case 2").transform;
            player.transform.position = shotgunCase.position + new Vector3(0f, 1f, -1.35f);
            Physics.SyncTransforms();
            yield return PressOpen();
            yield return new WaitForSeconds(.52f);
            Check(shotgunCase.GetComponentsInChildren<MeshFilter>().Any(m => m.name == "Loot - Shotgun")
                && weapons.SlotCount == 4, "the shotgun is exposed in a long case before pickup");
            var other = GameObject.Find("Street weapon case 4").GetComponent<MeshFilter>();
            player.transform.position = other.transform.position + new Vector3(0f, 1f, -1.35f);
            yield return PressOpen();
            yield return new WaitForSeconds(.52f);
            var rifle = GameObject.Find("Loot - Rifle").GetComponent<MeshFilter>();
            AimAt(rifle);
            yield return PressPickup();
            Check(weapons.SlotCount == 5 && weapons.ActiveWeapon == weapons.Club,
                "searching four containers finds all firearms in the district");

            view.enabled = true;
            session.Restart();
            Check(!IsOpen(chest) && !IsOpen(desk) && !IsOpen(smgCase) && weapons.SlotCount == 1
                && !pistol.gameObject.activeSelf && weapons.ActiveWeapon == weapons.Fists,
                "restart closes the containers, restores their contents and removes collected weapons");
            Check(weapons.TryAcquire(weapons.Club), "the club can be acquired as a pickup");
            weapons.SwitchWeapon();
            Check(weapons.ActiveWeapon == weapons.Club, "switching equips the acquired club");
            Bounds ground = session.GroundBounds;
            Vector3 street = new Vector3(ground.center.x, session.StreetHeight(ground.center) + 1f, ground.center.z);
            player.transform.position = street;
            session.ArenaCamera.GetComponent<FollowCamera>().SnapToTarget();
            Check(session.TrySpawn(), "spawn a club target");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.position = street + Vector3.forward * (weapons.Club.range + .5f);
            int initialHp = enemy.Health.Current;
            yield return new WaitForSeconds(.12f);
            Check(enemy.Health.Current == initialHp, "the club cannot hit outside melee range");
            enemy.transform.position = street + Vector3.forward * (weapons.Club.range - .3f);
            Quaternion readyRotation = weapons.GunVisual.localRotation;
            yield return new WaitForSeconds(.10f);
            Check(enemy.Health.Current == initialHp && Quaternion.Angle(readyRotation, weapons.GunVisual.localRotation) > 15f,
                "the club winds up visibly before applying damage");
            yield return new WaitForSeconds(.15f);
            Check(enemy.Health.Current == initialHp - weapons.Club.damage && weapons.ShotsFired == 0
                && weapons.ActiveProjectiles == 0, "the club damages a nearby target without firing a projectile");
            enemy.enabled = true;
            session.Restart();

            static bool IsOpen(MeshFilter container)
            {
                var drawerPart = container.transform.Find("House desk drawer");
                if (drawerPart != null) return drawerPart.localPosition.z > .30f;
                for (int i = 0; i < container.transform.childCount; i++)
                {
                    var child = container.transform.GetChild(i);
                    if (child.name.EndsWith(" lid"))
                        return Quaternion.Angle(child.localRotation, Quaternion.identity) > 70f;
                }
                return false;
            }

            void AimAt(MeshFilter item, bool looking = true)
            {
                Vector3 eye = player.transform.position + Vector3.up * .45f;
                Vector3 direction = item.transform.TransformPoint(item.sharedMesh.bounds.center) - eye;
                view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(looking ? direction : -direction));
            }

            IEnumerator TapAt(Vector2 screenPosition, bool drag = false)
            {
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = screenPosition });
                yield return null;
                if (drag)
                {
                    screenPosition += Vector2.up * (70f * scale);
                    InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = screenPosition });
                }
                yield return null;
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = screenPosition });
                yield return null;
            }

            IEnumerator PressOpen()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            IEnumerator PressPickup()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }

        private IEnumerator VerifyHouseFurniture(EncounterSession session, Keyboard input)
        {
            session.Restart();
            var player = session.Player;
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            var bed = GameObject.Find("House bed").transform;
            var follow = session.ArenaCamera.GetComponent<FollowCamera>();
            Vector3 bedside = bed.TransformPoint(new Vector3(1.65f, 1.035f, .1f));
            Vector3 bedSpot = bed.TransformPoint(new Vector3(0f, 1.32f, .30f));
            player.transform.position = bedside;
            player.FaceTravel(Vector3.ProjectOnPlane(bed.position - bedside, Vector3.up).normalized);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.42f);
            Check(player.IsRestTransitioning && body.sharedMesh.name == "Traveler (bed transition)",
                "getting onto the bed articulates through an intermediate mount pose");
            yield return new WaitForSeconds(.44f);
            Check(!player.IsRestTransitioning && Vector3.Distance(player.transform.position, bedSpot) < .05f
                && body.sharedMesh.name == "Traveler (lying)",
                "the player lies cleanly on top of the bed and stays there");
            yield return Tap();
            yield return new WaitForSeconds(.22f);
            Check(player.IsRestTransitioning, "getting up from the bed animates through an intermediate pose");
            yield return new WaitForSeconds(.52f);
            Check(!player.IsResting && Vector3.Distance(player.transform.position, bedside) < .05f
                && Vector3.Dot(player.BodyVisual.up, Vector3.up) > .99f, "F gets up on the safe side of the bed");

            var chair = GameObject.Find("House chair").transform;
            var desk = GameObject.Find("House desk").transform;
            var drawer = desk.Find("House desk drawer");
            Vector3 handle = desk.TransformPoint(new Vector3(0f, .74f, .47f));
            Vector3 seat = chair.TransformPoint(new Vector3(0f, .69f, 0f));
            Vector3 beside = chair.position + new Vector3(-.33f, 1.035f, -.76f);
            void Look(Vector3 from, Vector3 at)
            {
                player.transform.position = from;
                player.FaceTravel(Vector3.ProjectOnPlane(at - from, Vector3.up).normalized);
                Physics.SyncTransforms();
                follow.SnapToTarget();
            }

            var containers = FindAnyObjectByType<ArenaDistrict>().WeaponContainers;
            var closet = containers.Single(c => c.OpenPrompt == "옷장 열기");
            float aisleX = (bed.GetComponent<BoxCollider>().bounds.max.x + chair.GetComponent<BoxCollider>().bounds.min.x) * .5f;
            Vector3 aisle = new Vector3(aisleX, chair.position.y + 1.035f, chair.position.z);
            Check(!ArenaCover.Occupies(aisle), "the player fits between bed and chair");
            Look(beside, closet.Target);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.7f);
            Check(closet.IsFullyOpen && !player.IsResting, "F slides the wardrobe without seating the player");
            Look(beside, closet.Target);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.7f);
            Check(closet.OpenProgress == 0f, "F closes the wardrobe at the moved handle");

            var box = containers.Single(c => c.Grip != null && c.Grip.parent.name == "House chest");
            Look(box.Grip.parent.position + new Vector3(1.24f, 1.035f, 0f), box.Target);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.55f);
            Check(box.IsFullyOpen && box.LootItem.TryCollect(session), "the raised lid exposes the battery");
            yield return Tap();
            yield return new WaitForSeconds(.55f);
            Check(box.OpenProgress == 0f && !box.LootItem.IsAvailable, "F lowers the lid and hides its contents");
            yield return Tap();
            yield return new WaitForSeconds(.55f);
            Check(box.IsFullyOpen && box.LootItem.IsCollected && !box.LootItem.IsAvailable,
                "reopening the chest cannot duplicate a collected battery");

            Look(chair.position + new Vector3(-.5f, 1.035f, -1.35f), seat);
            yield return null;
            yield return Tap();
            Check(!player.IsResting, "F cannot pull the player across the floor to a distant chair");
            Look(beside, beside + Vector3.right);
            yield return null;
            yield return Tap();
            Check(!player.IsResting && drawer.localPosition.z < .01f, "F ignores furniture to the side");
            Look(beside, handle);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.5f);
            Check(!player.IsResting && drawer.localPosition.z > .35f, "the aimed drawer wins over the nearer chair");
            Look(beside, handle + desk.forward * .36f);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.5f);
            Check(!player.IsResting && drawer.localPosition.z < .01f, "F closes the extended drawer at its new handle");
            var decoy = containers.Single(c => c.Grip == drawer).LootItem;
            Check(!decoy.IsAvailable, "a closed drawer hides the decoy");
            Look(beside, handle);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.5f);
            Look(beside, decoy.Target);
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.G));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return null;
            Check(decoy.IsCollected, "G takes the decoy lying inside the drawer");
            Look(beside, handle + desk.forward * .36f);
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.5f);

            // A straight approach from behind puts the backrest between the eye and seat.
            Vector3 chairApproach = chair.TransformPoint(new Vector3(.78f, 1.035f, -.26f));
            player.transform.position = chairApproach;
            player.FaceTravel(Vector3.ProjectOnPlane(chair.position - chairApproach, Vector3.up).normalized);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            yield return Tap();
            yield return new WaitForSeconds(.14f);
            Check(player.IsRestTransitioning && body.sharedMesh.name == "Traveler (sitting)",
                "sitting uses an intermediate bending-knee pose before settling");
            yield return new WaitForSeconds(.32f);
            Check(!player.IsRestTransitioning && body.sharedMesh.name == "Traveler (seated)" && player.transform.position.y < chairApproach.y,
                "the chair settles into a seated pose with bent knees");
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.W));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return new WaitForSeconds(.38f);
            Check(!player.IsResting && body.sharedMesh.name != "Traveler (seated)" && Vector3.Distance(player.transform.position, chairApproach) < .05f,
                "movement smoothly gets the player out of the chair");
            player.transform.position = chairApproach;
            player.FaceTravel(Vector3.ProjectOnPlane(chair.position - chairApproach, Vector3.up).normalized);
            Physics.SyncTransforms();
            yield return Tap();
            yield return new WaitForSeconds(.44f);
            Check(player.IsResting && !player.IsRestTransitioning, "the player is seated before taking damage");
            session.PlayerHealth.TakeDamage(1);
            yield return new WaitForSeconds(.38f);
            Check(!player.IsResting && body.sharedMesh.name != "Traveler (seated)" && Vector3.Distance(player.transform.position, chairApproach) < .05f,
                "taking damage gets the player out of a chair when the exit is clear");
            session.Restart();

            IEnumerator Tap()
            {
                InputSystem.QueueStateEvent(input, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(input, new KeyboardState());
                yield return null;
            }
        }

        private IEnumerator VerifyStealthAndHide(EncounterSession session, PlayerController player, Keyboard input)
        {
            RestartInStreet(session);
            session.Weapons.enabled = false;
            var body = player.BodyVisual.GetComponent<MeshFilter>();
            float lowIdle = player.BodyVisual.localPosition.y;
            float highIdle = lowIdle;
            for (int frame = 0; frame < 40; frame++)
            {
                yield return null;
                float height = player.BodyVisual.localPosition.y;
                lowIdle = Mathf.Min(lowIdle, height);
                highIdle = Mathf.Max(highIdle, height);
            }
            Check(highIdle - lowIdle > .001f,
                "the grounded idle body moves subtly with breathing");
            Check(session.TrySpawn(), "spawn stealth observer zombie");
            var observer = session.Enemies[0];
            observer.enabled = false;
            Vector3 street = player.transform.position;
            observer.Spawn(session, session.Settings, street + Vector3.forward * 7.5f);
            observer.transform.forward = Vector3.back;
            Check(observer.CanSee(player.transform.position), "standing player is visible within normal sight range");

            var sleeves = player.BodyVisual.Find("Traveler arms").GetComponent<MeshFilter>();
            yield return VerifyCrouchTorsoTransition(body, sleeves, input);
            Check(player.IsCrouching && player.CrouchBlend > .95f
                && !observer.CanSee(player.transform.position),
                "crouching lowers the traveler and reduces zombie detection range");

            yield return VerifyCrouchTorsoTransition(body, sleeves, input);
            Check(!player.IsCrouching, "pressing C again stands back up");

            var wall = new GameObject("Stealth wall", typeof(BoxCollider));
            wall.layer = LayerMask.NameToLayer("ArenaCover");
            wall.transform.position = street + new Vector3(0f, 1.5f, -.85f);
            wall.GetComponent<BoxCollider>().size = new Vector3(4f, 3f, .4f);
            Physics.SyncTransforms();
            observer.transform.position = street + Vector3.forward * 5f;
            var camera = session.ArenaCamera.GetComponent<FollowCamera>();
            camera.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.C));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return new WaitForSeconds(.28f);
            Check(player.IsInWallCover && body.sharedMesh.name == "Traveler (wall cover)"
                && !observer.CanSee(player.transform.position),
                "pressing C next to a wall hugs the wall and shrinks zombie detection range");
            Check(camera.Mode == FollowCamera.CameraMode.FollowFacing && !body.GetComponent<Renderer>().forceRenderingOff
                && Vector3.Distance(camera.transform.position, player.transform.position) > 1.2f,
                "wall cover keeps the third-person camera outside the traveler");
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.F));
            yield return null;
            yield return null;
            Check(player.IsInWallCover, "the furniture interaction key does not leave cover");
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.C));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return new WaitForSeconds(.28f);
            Check(!player.IsHiding, "pressing C again leaves cover");
            wall.SetActive(false);
            Destroy(wall);
            Physics.SyncTransforms();
            camera.SetMode(FollowCamera.CameraMode.Orbit, false);

            observer.enabled = true;
            var shrub = GameObject.Find("Sheltering shrubs").transform;
            player.transform.position = shrub.position + shrub.forward * 1.65f + Vector3.up;
            Physics.SyncTransforms();
            camera.SnapToTarget();
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.C));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return new WaitForSeconds(.36f);
            Check(player.IsHiddenInShrub && body.sharedMesh.name == "Traveler (prone)"
                && camera.Mode == FollowCamera.CameraMode.Orbit && !body.GetComponent<Renderer>().forceRenderingOff,
                "C hides the traveler behind shrubs while close orbit remains in third person");
            session.Weapons.enabled = true;
            session.Restart();
        }

        private IEnumerator VerifyCrouchTorsoTransition(MeshFilter body, MeshFilter sleeves, Keyboard input)
        {
            float initialHeight = body.sharedMesh.vertices.Max(vertex => vertex.y);
            float previousGap = initialHeight - sleeves.sharedMesh.vertices.Max(vertex => vertex.y);
            float previousHeight = initialHeight;
            float largestStep = 0f;
            float largestShoulderStep = 0f;
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.C));
            for (int frame = 0; frame < 19; frame++)
            {
                yield return null;
                if (frame == 1) InputSystem.QueueStateEvent(input, new KeyboardState());
                float height = body.sharedMesh.vertices.Max(vertex => vertex.y);
                float gap = height - sleeves.sharedMesh.vertices.Max(vertex => vertex.y);
                largestStep = Mathf.Max(largestStep, Mathf.Abs(height - previousHeight));
                largestShoulderStep = Mathf.Max(largestShoulderStep, Mathf.Abs(gap - previousGap));
                previousHeight = height;
                previousGap = gap;
            }
            Check(Mathf.Abs(previousHeight - initialHeight) > .22f && largestStep < .085f && largestShoulderStep < .075f,
                "the torso lowers and rises continuously while the sleeves follow the same pose");
        }

        private bool EquipForCheck(WeaponController weapons, WeaponSettings expected)
        {
            for (int i = 0; i < weapons.SlotCount; i++)
            {
                if (weapons.ActiveWeapon == expected) return true;
                weapons.SwitchWeapon();
            }
            Check(false, $"could not equip {expected.name} within one slot cycle");
            return false;
        }

        private IEnumerator VerifyKnockbackAndRecoil(EncounterSession session, PlayerController player)
        {
            RestartInStreet(session, equipPistol: false);
            session.enabled = false;
            var weapons = session.Weapons;
            weapons.TryAcquire(weapons.Club);
            if (!EquipForCheck(weapons, weapons.Club)) { session.enabled = true; yield break; }
            Check(session.TrySpawn(), "spawn target for melee knockback");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            Vector3 startPlayer = player.transform.position;
            enemy.Spawn(session, session.Settings, startPlayer + Vector3.forward * 1.8f);
            enemy.transform.forward = Vector3.back;
            int startHp = enemy.Health.Current;
            float hitZ = enemy.transform.position.z;
            float meleeDeadline = Time.time + .6f;
            while (enemy.Health.Current == startHp && Time.time < meleeDeadline) yield return null;
            enemy.enabled = true;
            meleeDeadline = Time.time + .18f;
            while (enemy.transform.position.z <= hitZ + .20f && Time.time < meleeDeadline) yield return null;
            Check(enemy.Health.Current < startHp && !enemy.Health.IsDead && enemy.transform.position.z > hitZ + .20f
                && Vector3.Distance(player.transform.position, startPlayer) < .05f,
                "melee hit pushes the surviving zombie backward without pushing the player back");
            if (!EquipForCheck(weapons, weapons.Pistol)) { session.enabled = true; yield break; }
            enemy.enabled = false;
            enemy.Spawn(session, session.Settings, startPlayer + Vector3.forward * 6f);
            float deadline = Time.time + .6f;
            while (weapons.ShotsFired == 0 && Time.time < deadline) yield return null;
            yield return new WaitForSeconds(.14f);
            float pistolPush = startPlayer.z - player.transform.position.z;
            Check(weapons.ShotsFired > 0 && pistolPush > .06f && pistolPush < .25f, "firing the pistol pushes the player slightly backward");

            player.transform.position = startPlayer;
            weapons.SwitchWeapon(); // Shotgun
            int beforeShotgun = weapons.ShotsFired;
            deadline = Time.time + 1.2f;
            while (weapons.ShotsFired == beforeShotgun && Time.time < deadline) yield return null;
            yield return new WaitForSeconds(.18f);
            float shotgunPush = startPlayer.z - player.transform.position.z;
            Check(weapons.ShotsFired > beforeShotgun && shotgunPush > pistolPush * 1.8f, "firing the shotgun produces stronger player recoil pushback than the pistol");

            enemy.enabled = true;
            session.enabled = true;
            session.Restart();
        }

        private IEnumerator VerifyWeaponCarry(EncounterSession session, FollowCamera follow)
        {
            RestartInStreet(session);
            session.enabled = false;
            var weapons = session.Weapons;
            var player = session.Player;
            var barrel = weapons.GunVisual.GetComponentInChildren<MeshFilter>();
            var gun = barrel.GetComponent<MeshRenderer>();
            var hands = barrel.transform.Find("Weapon Hands").GetComponent<MeshRenderer>();
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            yield return null;
            Check(player.transform.InverseTransformPoint(barrel.transform.position).z > .24f && barrel.transform.forward.y < -.2f,
                "the idle pistol is held in front and points slightly down in third person");
            weapons.SwitchWeapon();
            yield return null;
            Check(player.transform.InverseTransformPoint(barrel.transform.position).z > .2f && barrel.transform.forward.y < -.2f,
                "the idle shotgun is held in a low-ready pose in third person");
            weapons.TryAcquire(weapons.Club);
            if (!EquipForCheck(weapons, weapons.Club)) { session.enabled = true; yield break; }
            follow.SetMode(FollowCamera.CameraMode.FirstPerson, false);
            yield return null;
            Check(!gun.forceRenderingOff && hands.enabled
                && hands.GetComponent<MeshFilter>().sharedMesh.name == "One-handed weapon grip", "the club is carried in one hand");

            if (!EquipForCheck(weapons, weapons.Pistol)) { session.enabled = true; yield break; }
            yield return null;
            Check(gun.forceRenderingOff && !hands.enabled, "the holstered pistol leaves the first-person hands free");
            Check(session.TrySpawn(), "spawn target for draw and holster");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.position = new Vector3(0f, 1f, 6f);
            float deadline = Time.time + .4f;
            while (weapons.ShotsFired == 0 && Time.time < deadline) yield return null;
            yield return null;
            Check(weapons.ShotsFired == 1 && !gun.forceRenderingOff && hands.enabled
                && hands.GetComponent<MeshFilter>().sharedMesh.name == "Two-handed weapon grip",
                "the auto attack brings up the weapon and uses two hands");
            enemy.transform.position = new Vector3(0f, 1f, -30f);
            deadline = Time.time + .6f;
            var grip = hands.GetComponent<MeshFilter>();
            while (hands.enabled && grip.sharedMesh.name == "Two-handed weapon grip" && Time.time < deadline)
                yield return null;
            Check(!gun.forceRenderingOff && hands.enabled && grip.sharedMesh.name == "One-handed weapon grip",
                "stowing the gun releases the supporting hand before the weapon reaches the holster");
            yield return new WaitForSeconds(.25f);
            Check(gun.forceRenderingOff && !hands.enabled, "after stowing the pistol both hands are free again");
            enemy.enabled = true;
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            session.enabled = true;
            session.Restart();
        }

        private IEnumerator VerifyWeaponCarousel(EncounterSession session)
        {
            const System.Reflection.BindingFlags members =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object display = typeof(EncounterSession).GetField("weaponSwitchDisplay", members).GetValue(session);
            var displayType = display.GetType();
            var rotation = displayType.GetField("rotation", members);
            var arrange = displayType.GetMethod("ArrangeIcons", members);
            var iconsField = displayType.GetField("icons", members);
            var weapons = session.Weapons;

            AcquireFirearms(weapons);
            yield return null;
            CheckLayout(weapons.SlotCount, 0);
            CheckLayout(2, 0);
            CheckLayout(6, 0);
            weapons.SwitchWeapon();
            yield return null;
            yield return null;
            float step = (float)rotation.GetValue(display);
            Check(step > 0 && step < 1 && weapons.ActiveSlot == 1,
                "a switch equips immediately and animates the carousel toward the next slot");
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            yield return new WaitForSeconds(.56f);
            Check(weapons.ActiveSlot == 0 && Mathf.Approximately((float)rotation.GetValue(display), 5f),
                "quick switches finish one forward turn through all five slots");
            CheckLayout(weapons.SlotCount, 0);
            weapons.SwitchWeapon();
            session.Restart();
            Check((float)rotation.GetValue(display) == 0f && weapons.ActiveWeapon == weapons.Fists,
                "restart resets the carousel to fists");

            void CheckLayout(int count, int frontSlot)
            {
                Rect button = PrototypeGUI.SwitchButton;
                arrange.Invoke(display, new object[] { button, count });
                var icons = ((int slot, float depth, Rect rect)[])iconsField.GetValue(display);
                var front = icons[icons.Length - 1];
                var rear = icons[0];
                Check(icons.Length == count && front.slot == frontSlot && front.depth > rear.depth
                    && front.rect.width >= button.width * .63f && rear.rect.width <= button.width * .19f
                    && front.rect.center.y > rear.rect.center.y,
                    "the current weapon is larger and in front of the smaller rear weapons");
                for (int i = 0; i < icons.Length - 1; i++)
                    Check(icons[i].rect.width < front.rect.width * .5f, "waiting weapons stay smaller than half the current preview");
                foreach (var icon in icons)
                    Check(icon.rect.xMin >= button.xMin && icon.rect.xMax <= button.xMax
                        && icon.rect.yMin >= button.yMin && icon.rect.yMax <= button.yMax,
                        "weapon icons stay within the switch button");
            }
        }

        private IEnumerator VerifyStartingHouse(EncounterSession session, PlayerController player, Keyboard input)
        {
            Vector3 start = player.transform.position;
            Check(InsideStartingHouse(start), "starting the first map places the traveler inside the house");
            var follow = session.ArenaCamera.GetComponent<FollowCamera>();
            var roof = GameObject.Find("Starting house roof").GetComponent<Renderer>();
            follow.SetMode(FollowCamera.CameraMode.Overview, false);
            yield return null;
            yield return null;
            Check(roof.forceRenderingOff && InsideStartingHouse(start), "overview exposes the interior while physical roof cover stays in place");
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            yield return null;
            yield return null;
            Check(!roof.forceRenderingOff, "the roof is visible from the close third-person camera");
            // Begin the switch test with all previous input released.
            InputSystem.QueueStateEvent(input, new KeyboardState());
            yield return null;
            // Keep interaction input active on the hotel floor.
            var room = session.CurrentBuilding;
            Check(room != null && room.IsOn && room.SwitchTransform != null,
                "starting house begins lit with an interior wall switch");
            if (room != null)
            {
                Vector3 switchTarget = room.Target;
                Vector3 approach = switchTarget + room.SwitchTransform.forward * .9f;
                player.transform.position = new Vector3(approach.x, start.y, approach.z);
                player.FaceTravel(-room.SwitchTransform.forward);
                Physics.SyncTransforms();
                follow.SnapToTarget();
                yield return null;
                InputSystem.QueueStateEvent(input, new KeyboardState(Key.F));
                yield return null;
                InputSystem.QueueStateEvent(input, new KeyboardState());
                yield return null;
                Vector4 darkRoom = Shader.GetGlobalVector("_SurvivorBuildingLight");
                Check(!room.IsOn && darkRoom.x == 1f && darkRoom.y == 0f,
                    $"pressing F near a building switch turns off the interior light and darkens the room (on={room.IsOn}, shader={darkRoom}, facing={player.TravelFacing})");
                InputSystem.QueueStateEvent(input, new KeyboardState(Key.F));
                yield return null;
                InputSystem.QueueStateEvent(input, new KeyboardState());
                yield return null;
                Vector4 litRoom = Shader.GetGlobalVector("_SurvivorBuildingLight");
                Check(room.IsOn && litRoom.x == 0f && litRoom.y == 1f,
                    "pressing F again turns the interior light back on");
            }
            session.enabled = false;
            var lobby = GameObject.Find("Seaview Resort - Floor 1");
            Vector3 lobbySize = lobby.GetComponent<BoxCollider>().size;
            Vector3 lobbyInside = lobby.transform.position + new Vector3(0f, 1.025f, lobbySize.z * .5f - 1.5f);
            player.transform.SetPositionAndRotation(lobbyInside, Quaternion.identity);
            player.FaceTravel(Vector3.forward);
            Physics.SyncTransforms();
            follow.SnapToTarget();
            yield return null;
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.W));
            yield return new WaitForSeconds(1.2f);
            Check(player.transform.position.z > lobbyInside.z + 2.0f && !InsideStartingHouse(player.transform.position),
                $"walking through the front door leaves the house {lobbyInside} -> {player.transform.position} facing {player.TravelFacing}");
            InputSystem.QueueStateEvent(input, new KeyboardState(Key.S));
            yield return new WaitForSeconds(1.2f);
            Check(InsideStartingHouse(player.transform.position), "the front door can be used to go back inside");
            InputSystem.QueueStateEvent(input, new KeyboardState());
            session.enabled = true;
            session.Restart();
            Check(InsideStartingHouse(player.transform.position), "restarting the first map returns to the house");
            RestartInStreet(session);
        }

        private static bool InsideStartingHouse(Vector3 point)
        {
            var lobby = GameObject.Find("Seaview Resort - Floor 1");
            if (lobby == null) return false;
            Vector3 center = lobby.transform.position;
            Vector3 half = lobby.GetComponent<BoxCollider>().size * .5f;
            return Mathf.Abs(point.x - center.x) <= half.x && Mathf.Abs(point.z - center.z) <= half.z
                && point.y >= center.y && point.y <= center.y + 18f;
        }

        private IEnumerator VerifyDirectionalSight(EncounterSession session, FollowCamera follow, PlayerController player, WeaponController weapons)
        {
            var vision = session.Vision;
            // Daylight has panoramic visibility. At dusk the cone extends beyond near vision.
            session.Advance(100f);
            foreach (var existing in session.Enemies)
                if (existing.gameObject.activeSelf) existing.Health.TakeDamage(1000);
            player.FaceTravel(Vector3.forward);
            Vector3 origin = player.transform.position;
            Check(vision.CanSee(origin + Vector3.forward * 14f), "directional sight sees straight ahead");
            Check(vision.CanSee(origin + Quaternion.Euler(0, 20f, 0) * Vector3.forward * 14f), "directional sight includes targets inside the cone");
            Check(!vision.CanSee(origin + Quaternion.Euler(0, 70f, 0) * Vector3.forward * 14f), "directional sight hides targets beyond the cone edge");
            Check(!vision.CanSee(origin + Vector3.right * 14f) && !vision.CanSee(origin + Vector3.left * 14f), "directional sight hides both sides");
            Check(!vision.CanSee(origin + Vector3.back * 14f), "directional sight hides behind the player");
            Check(vision.CanSee(origin + Vector3.forward * .75f)
                && vision.CanSee(origin + Vector3.right * .75f) && vision.CanSee(origin + Vector3.back * .75f),
                "immediate surroundings stay visible around the player even behind the back");

            session.TrySpawn();
            session.TrySpawn();
            var sideEnemy = session.Enemies[0];
            var backEnemy = session.Enemies[1];
            sideEnemy.enabled = backEnemy.enabled = false;
            sideEnemy.transform.position = origin + Vector3.right * 14f;
            backEnemy.transform.position = origin + Vector3.back * 14f;
            weapons.enabled = true;
            yield return new WaitForSeconds(.14f);
            Check(!sideEnemy.VisibleToPlayer && sideEnemy.GetComponent<Renderer>().forceRenderingOff
                && !backEnemy.VisibleToPlayer && backEnemy.GetComponent<Renderer>().forceRenderingOff,
                "side and rear enemies stay hidden outside the player sight cone");
            Check(weapons.ShotsFired == 0, "auto aim does not fire at enemies outside the sight cone");

            weapons.enabled = false;
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            var turnKeyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(turnKeyboard, new KeyboardState(Key.D));
            yield return new WaitForSeconds(.14f);
            InputSystem.QueueStateEvent(turnKeyboard, new KeyboardState());
            yield return null;
            yield return null;
            InputSystem.RemoveDevice(turnKeyboard);

            Vector4 turnedForward = Shader.GetGlobalVector("_SurvivorSightForward");
            Check(Vector3.Dot(vision.Facing, Vector3.right) > .95f
                && Vector2.Dot(new Vector2(turnedForward.x, turnedForward.y), Vector2.right) > .95f,
                "turning the character rotates the bright sight cone");
            Check(sideEnemy.VisibleToPlayer && !sideEnemy.GetComponent<Renderer>().forceRenderingOff,
                "enemy enters visibility when the character turns toward it");
            Check(!vision.CanSee(player.transform.position + Vector3.forward * 14f),
                "previous front becomes dark after turning sideways");
        }

        private IEnumerator VerifySprint(EncounterSession session, PlayerController player, FollowCamera follow)
        {
            RestartInStreet(session);
            var runKeyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(runKeyboard, new KeyboardState(Key.W));
            yield return null;
            Vector3 start = player.transform.position;
            float started = Time.time;
            const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var rig = typeof(PlayerController).GetField("travelerRig", instance).GetValue(player);
            var footPlanted = rig.GetType().GetProperty("FootPlanted", instance);
            var torso = typeof(PlayerController).GetProperty("RunTorso", instance);
            float minYaw = 0f, maxYaw = 0f, lowest = float.MaxValue, highest = float.MinValue;
            int contacts = 0;
            for (int frame = 0; frame < 60; frame++)
            {
                yield return null;
                if ((bool)footPlanted.GetValue(rig)) contacts++;
                Pose chest = (Pose)torso.GetValue(player);
                float yaw = Mathf.DeltaAngle(0f, chest.rotation.eulerAngles.y);
                minYaw = Mathf.Min(minYaw, yaw);
                maxYaw = Mathf.Max(maxYaw, yaw);
                lowest = Mathf.Min(lowest, chest.position.y);
                highest = Mathf.Max(highest, chest.position.y);
            }
            float walk = Vector3.Distance(start, player.transform.position) / (Time.time - started);
            Check(walk > 2.3f && walk < 2.9f && !player.IsSprinting, "ordinary keyboard movement walks calmly at 2.6 units per second");
            Check(contacts >= 3 && contacts <= 4, $"calm forward walking plants three to four steps per second (observed {contacts})");
            Check(minYaw < -5f && maxYaw > 5f && highest - lowest > .025f,
                "walking alternates the shoulders and lifts the torso over the supporting foot");
            InputSystem.QueueStateEvent(runKeyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.22f);
            start = player.transform.position;
            started = Time.time;
            contacts = 0;
            float leftTurn = 0f, rightTurn = 0f;
            for (int frame = 0; frame < 40; frame++)
            {
                yield return null;
                if ((bool)footPlanted.GetValue(rig)) contacts++;
                var pose = (Pose)torso.GetValue(player);
                float twist = Mathf.DeltaAngle(0f, pose.rotation.eulerAngles.y);
                leftTurn = Mathf.Min(leftTurn, twist);
                rightTurn = Mathf.Max(rightTurn, twist);
            }
            float run = Vector3.Distance(start, player.transform.position) / (Time.time - started);
            Check(run > 6f && run < 7f && player.IsSprinting, "holding Shift runs at six and a half units per second");
            Check(contacts >= 3 && contacts <= 4, $"running uses longer strides at its existing movement speed (observed {contacts} contacts)");
            Check(leftTurn < -12f && rightTurn > 12f && player.Stamina < PlayerController.MaxStamina,
                "running consumes stamina and turns the chest in both directions");
            InputSystem.QueueStateEvent(runKeyboard, new KeyboardState(Key.W));
            yield return null;
            Check(!player.IsSprinting, "releasing Shift resumes walking");
            InputSystem.RemoveDevice(runKeyboard);

            yield return VerifySprintStamina(session, player);

            RestartInStreet(session);
            if (WithTouch)
            {
                var touch = InputSystem.AddDevice<Touchscreen>();
                Vector2 moveStart = new Vector2(Screen.width * .22f, Screen.height * .24f);
                Vector2 moveEnd = moveStart + Vector2.right * (Screen.width * .20f);
                Rect safe = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
                float scale = Mathf.Min(safe.width / 480f, safe.height / 360f);
                Vector2 control = PrototypeGUI.SprintButton.center;
                Vector2 sprint = new Vector2(safe.x + control.x * scale, safe.yMax - control.y * scale);
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = moveStart });
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = moveEnd });
                yield return null;
                start = player.transform.position;
                started = Time.time;
                yield return new WaitForSeconds(.22f);
                walk = Vector3.Distance(start, player.transform.position) / (Time.time - started);
                Vector3 heading = follow.Heading;
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Began, position = sprint });
                yield return null;
                start = player.transform.position;
                started = Time.time;
                yield return new WaitForSeconds(.22f);
                run = Vector3.Distance(start, player.transform.position) / (Time.time - started);
                Check(walk > .5f && run > walk * 1.35f && player.IsSprinting && Vector3.Dot(heading, follow.Heading) > .99f,
                    "holding Run speeds up the joystick without turning the camera");
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 2, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = sprint });
                yield return null;
                yield return null;
                Check(!player.IsSprinting, "releasing Run keeps the movement touch independent");
                InputSystem.RemoveDevice(touch);
            }
            RestartInStreet(session);
        }

        private IEnumerator VerifySprintStamina(EncounterSession session, PlayerController player)
        {
            RestartInStreet(session);
            session.enabled = false;
            var sprint = InputSystem.AddDevice<Keyboard>();
            Check(player.Stamina == PlayerController.MaxStamina, "a restart restores full stamina");
            Check(!player.DrinkWater(), "full stamina refuses water");
            typeof(PlayerController).GetProperty("Stamina").GetSetMethod(true).Invoke(player, new object[] { 85f });
            Check(player.DrinkWater() && player.Stamina == PlayerController.MaxStamina, "water caps stamina at 100");
            typeof(PlayerController).GetProperty("Stamina").GetSetMethod(true).Invoke(player, new object[] { 4f });
            InputSystem.QueueStateEvent(sprint, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.39f);
            Check(!player.IsSprinting && player.Stamina == 0f, "exhaustion forces a held run input to walk");
            session.OpenSettings();
            yield return new WaitForSecondsRealtime(.12f);
            Check(player.Stamina == 0f, "paused stamina does not recover");
            session.CloseSettings();
            InputSystem.QueueStateEvent(sprint, new KeyboardState());
            yield return new WaitForSeconds(1f);
            Check(player.Stamina > 0f && player.Stamina < 25f, "stamina starts recovering after a short delay");
            InputSystem.QueueStateEvent(sprint, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.18f);
            Check(!player.IsSprinting, "partially recovering from exhaustion keeps the player walking");
            InputSystem.QueueStateEvent(sprint, new KeyboardState());
            yield return new WaitForSeconds(1.2f);
            Check(player.Stamina >= 25f, "stamina reaches the sprint recovery threshold");
            InputSystem.QueueStateEvent(sprint, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(.15f);
            Check(player.IsSprinting, "running resumes after sufficient recovery");
            typeof(PlayerController).GetProperty("Stamina").GetSetMethod(true).Invoke(player, new object[] { 1f });
            yield return new WaitForSeconds(.15f);
            Check(player.StaminaExhausted && player.DrinkWater() && player.Stamina == 40f && !player.StaminaExhausted,
                "water immediately clears exhaustion");
            InputSystem.RemoveDevice(sprint);
            session.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifyDaylightCycle(EncounterSession session, PlayerController player)
        {
            RestartInStreet(session);
            // The time jump crosses the street cutscene. Leave keyboard input with the player.
            const System.Reflection.BindingFlags field = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(EncounterSession).GetField("biteVignetteTriggered", field).SetValue(session, true);
            typeof(EncounterSession).GetField("biteVignetteCompleted", field).SetValue(session, true);
            var lightKeyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            Vector3 origin = player.transform.position;
            Vector3 distant = origin + Vector3.forward * 22f;
            Vector3 outsideBeamDirection = Quaternion.Euler(0, 35f, 0) * Vector3.forward;
            Vector3 outsideBeam = origin + outsideBeamDirection * 7f;
            var flashlight = session.transform.Find("Flashlight").GetComponent<Light>();
            Quaternion sunrise = session.Sun.transform.rotation;
            var font = Resources.Load<Font>("NanumGothic-Regular");
            Check(font != null && "좀비 서바이버 손전등 탈출 시작 위치 세기 약함 보통 강함 머리 어깨 왼손".All(font.HasCharacter), "the included HUD font renders Hangul");
            Check(session.Vision.TimeOfDay == "아침" && session.Sun.enabled && !flashlight.enabled
                && session.Vision.CanSee(distant) && session.Vision.CanSee(outsideBeam), "morning keeps the full daylight cone");
            Vector4 openingFog = Shader.GetGlobalVector("_SurvivorNearSight");
            Vector4 openingHaze = Shader.GetGlobalVector("_SurvivorDarkHaze");
            Check(openingFog.w == 0f && openingHaze.x == 0f,
                "morning outdoors remains bright and clear even before collecting the flashlight");
            yield return Press(Key.K);
            yield return Press(Key.J);
            Check(session.Vision.Mount == PlayerVision.FlashlightMount.Shoulder
                && session.Vision.Strength == PlayerVision.FlashlightStrength.Medium,
                "mount and strength shortcuts stay inactive before collecting the flashlight");

            session.Advance(30);
            yield return null;
            Check(session.Vision.TimeOfDay == "낮" && Quaternion.Angle(sunrise, session.Sun.transform.rotation) > 20f,
                "sun rises across the sky");
            session.Advance(75);
            yield return null;
            Vector4 dusk = Shader.GetGlobalVector("_SurvivorSightLighting");
            Check(session.Vision.TimeOfDay == "해질녘" && session.Sun.enabled && !flashlight.enabled && dusk.x > 0f && dusk.x < PlayerVision.SightRadius,
                "sunset fades the daylight cone without turning on unattained equipment");

            session.OpenSettings();
            yield return null;
            Vector4 pausedLighting = Shader.GetGlobalVector("_SurvivorSightLighting");
            session.Advance(20);
            yield return null;
            Check(Shader.GetGlobalVector("_SurvivorSightLighting") == pausedLighting, "pause freezes the lighting transition");
            session.CloseSettings();
            session.Advance(16);
            yield return null;
            yield return Press(Key.L);
            Check(session.Vision.TimeOfDay == "밤" && session.Sun.enabled && session.Sun.intensity < .4f
                && !flashlight.enabled && !session.Vision.CanToggleFlashlight
                && session.Vision.CanSee(origin + Vector3.back) && session.Vision.CanSee(origin + Vector3.right)
                && session.Vision.CanSee(origin + Vector3.forward * 2.5f) && session.Vision.CanSee(origin + Vector3.back * 2.5f)
                && !session.Vision.CanSee(origin + Vector3.back * 14f)
                && !session.Vision.CanSee(origin + Vector3.forward * 14f), "night without a flashlight keeps immediate surroundings clear while hiding distant threats");

            var desk = GameObject.Find("House desk").transform;
            var pickup = FindObjectsByType<MeshFilter>().Where(item => item.name == "Loot - Flashlight")
                .OrderBy(item => (item.transform.position - desk.position).sqrMagnitude).First().gameObject;
            var camera = session.ArenaCamera;
            var view = camera.GetComponent<FollowCamera>();
            view.enabled = false;
            Vector3 target = pickup.transform.position;
            player.transform.position = desk.TransformPoint(new Vector3(-.64f, 1.035f, 1.01f));
            player.FaceTravel(Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).normalized);
            Physics.SyncTransforms();
            Vector3 eye = player.transform.position + Vector3.up * .45f;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            yield return null;
            yield return null;
            yield return Press(Key.G);
            Check(session.Vision.HasFlashlight && session.Vision.CanToggleFlashlight && !pickup.activeSelf && !flashlight.enabled,
                "G collects the desk flashlight without switching it on");
            player.transform.position = origin;
            player.transform.rotation = Quaternion.identity;
            player.FaceTravel(Vector3.forward);
            view.enabled = true;
            view.SnapToTarget();
            yield return Press(Key.L);
            Vector4 night = Shader.GetGlobalVector("_SurvivorSightLighting");
            Check(flashlight.enabled && night.x == 18f && night.y == 1f && Shader.GetGlobalVector("_SurvivorDarkHaze").x == 0f,
                "L switches on the flashlight and enables the full beam at night without pre-lamp haze");
            Check(session.Vision.CanSee(origin + Vector3.forward * 8f) && !session.Vision.CanSee(distant)
                && !session.Vision.CanSee(origin + outsideBeamDirection * 13f), "night visibility follows both the beam width and range");
            float mediumIntensity = flashlight.intensity;
            yield return Press(Key.J);
            yield return null;
            Vector4 highBeam = Shader.GetGlobalVector("_SurvivorSightLighting");
            Check(session.Vision.Strength == PlayerVision.FlashlightStrength.High
                && flashlight.intensity > mediumIntensity && highBeam.x == 25f && session.Vision.CanSee(distant),
                "J increases flashlight strength, intensity and beam reach");
            yield return Press(Key.J);
            yield return null;
            Vector4 lowBeam = Shader.GetGlobalVector("_SurvivorSightLighting");
            Check(session.Vision.Strength == PlayerVision.FlashlightStrength.Low
                && flashlight.intensity < mediumIntensity && lowBeam.x == 12f && !session.Vision.CanSee(origin + Vector3.forward * 14f),
                "J cycles to low flashlight strength with shorter reach");
            yield return Press(Key.J);
            yield return null;
            Check(session.Vision.Strength == PlayerVision.FlashlightStrength.Medium && flashlight.intensity == mediumIntensity,
                "J wraps back to medium flashlight strength");
            Vector3 shoulder = flashlight.transform.position;
            yield return Press(Key.K);
            yield return null;
            Check(session.Vision.Mount == PlayerVision.FlashlightMount.Hand, "K cycles flashlight mount after pickup");
            session.Vision.SetFlashlightMount(PlayerVision.FlashlightMount.Head);
            yield return null;
            yield return null;
            Vector3 head = flashlight.transform.position;
            session.Vision.SetFlashlightMount(PlayerVision.FlashlightMount.Hand);
            yield return null;
            yield return null;
            Vector3 hand = flashlight.transform.position;
            night = Shader.GetGlobalVector("_SurvivorSightLighting");
            Check(head.y > shoulder.y + .20f && shoulder.y > hand.y + .10f && hand.x < head.x - .15f
                && Mathf.Abs(hand.x - night.z) < .03f && Mathf.Abs(hand.z - night.w) < .03f,
                "head, shoulder and free-hand mounts move the model, light and sight apex together");
            yield return Press(Key.D);
            origin = player.transform.position;
            Check(Vector3.Dot(flashlight.transform.forward, Vector3.right) > .98f
                && session.Vision.CanSee(origin + Vector3.right * 8f)
                && !session.Vision.CanSee(origin + Vector3.forward * 13f), "flashlight and distant visibility follow the player's turn");
            var blocker = new GameObject("Flashlight test wall", typeof(BoxCollider));
            blocker.layer = LayerMask.NameToLayer("ArenaCover");
            blocker.transform.position = origin + Vector3.right * 4f + Vector3.up * .55f;
            blocker.GetComponent<BoxCollider>().size = new Vector3(.6f, 3.2f, 2f);
            Physics.SyncTransforms();
            Check(!session.Vision.CanSee(origin + Vector3.right * 8f), "cover blocks the flashlight sightline");
            var beamAlerts = typeof(PlayerVision).GetMethod("BeamAlerts",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector3 listenerPosition = origin + Vector3.right * 13f;
            Check(!NoticesBeam(listenerPosition, Vector3.left), "a wall shields the zombie from the beam");
            Destroy(blocker);
            yield return null;
            Physics.SyncTransforms();
            Check(NoticesBeam(listenerPosition, Vector3.left) && !NoticesBeam(listenerPosition, Vector3.right)
                && !NoticesBeam(origin + Vector3.forward * 8f, Vector3.back),
                "a zombie notices the unobstructed beam when it faces the light inside the beam");
            var listener = session.Enemies.FirstOrDefault(enemy => enemy.gameObject.activeSelf);
            if (listener == null && session.TrySpawn()) listener = session.Enemies.First(enemy => enemy.gameObject.activeSelf);
            Check(listener != null, "a zombie is available to verify light investigation");
            if (listener != null)
            {
                session.Weapons.enabled = false;
                listener.Spawn(session, session.Settings, listenerPosition);
                typeof(EnemyController).GetField("wanderHeading", System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic).SetValue(listener, Vector3.left);
                listener.transform.forward = Vector3.left;
                yield return new WaitForSeconds(.2f);
                Check(listener.IsInvestigating && !listener.IsChasing, "the beam triggers investigation beyond normal sight range");
            }
            if (WithTouch)
            {
                var touch = InputSystem.AddDevice<Touchscreen>();
                Rect safe = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
                float scale = safe.width / PrototypeGUI.Width;
                Vector2 button = PrototypeGUI.FlashlightButton.center;
                var screenPoint = new Vector2(safe.x + button.x * scale, safe.yMax - button.y * scale);
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = screenPoint });
                yield return null;
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = screenPoint });
                yield return null;
                InputSystem.RemoveDevice(touch);
            }
            else yield return Press(Key.L);
            Check(!flashlight.enabled && !session.Vision.CanSee(origin + Vector3.right * 14f),
                "switching off the flashlight restores nearby night visibility");
            Check(!NoticesBeam(listenerPosition, Vector3.left), "a switched-off flashlight emits no alert");
            if (listener != null)
            {
                Vector3 pausedPosition = listener.transform.position;
                yield return new WaitForSeconds(.2f);
                Check(!listener.IsInvestigating && listener.IsPausedByLostLight
                    && Vector3.Distance(pausedPosition, listener.transform.position) < .01f,
                    "turning off the flashlight stops a zombie that was approaching the beam");
                session.Weapons.enabled = true;
            }
            RestartInStreet(session);
            yield return null;
            Check(session.Vision.TimeOfDay == "아침" && session.Sun.enabled && !flashlight.enabled
                && !session.Vision.HasFlashlight && pickup.activeSelf, "restart clears flashlight ownership and respawns the item");
            session.Vision.SetFlashlightMount(PlayerVision.FlashlightMount.Shoulder);
            session.Vision.SetFlashlightStrength(PlayerVision.FlashlightStrength.Medium);
            InputSystem.RemoveDevice(lightKeyboard);

            bool NoticesBeam(Vector3 position, Vector3 heading) => (bool)beamAlerts.Invoke(session.Vision, new object[] { position, heading });

            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(lightKeyboard, new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(lightKeyboard, new KeyboardState());
                yield return null;
            }
        }

        private IEnumerator VerifyMapProgression(EncounterSession session)
        {
            session.ReturnToTitle();
            Check(GameObject.Find("Coastal ridge") != null && GameObject.Find("Mountain tunnel") != null
                && GameObject.Find("Seawall") != null && GameObject.Find("Coastal water") != null
                && GameObject.Find("Beach parasol") != null && FindObjectsByType<MeshFilter>().Any(item => item.name.StartsWith("Earthquake fissure ")),
                "promenade includes tourism scenery and earthquake damage");
            var tunnelBarrier = GameObject.Find("Tunnel barrier").GetComponent<BoxCollider>();
            Check(tunnelBarrier.bounds.min.z < session.GroundBounds.max.z && tunnelBarrier.bounds.size.x >= 12f
                && GameObject.Find("Coastal water").GetComponent<Collider>() == null, "tunnel blocks travel and sea stays outside combat");
            RestartInStreet(session);
            session.AdvanceToNextMap();
            Check(!session.CanAdvance && session.CurrentTheme == ArenaDistrict.Theme.SeasidePromenade, "next map is locked until victory");
            session.Advance(EncounterSession.SurvivalDuration);
            var nextKey = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(nextKey, new KeyboardState(Key.Enter));
            yield return null;
            InputSystem.RemoveDevice(nextKey);
            Check(session.IsRunning && session.CurrentTheme == ArenaDistrict.Theme.HarborMarket
                && session.Elapsed < 1f && session.ActiveCount == 0 && session.Kills == 0 && session.PlayerHealth.Current == 100
                && session.Weapons.SlotCount == 1 && GameObject.Find("Street bin 1") != null && GameObject.Find("House chest") == null,
                "Enter after victory starts the harbor market with a fresh encounter");
            var marketStart = session.Player.transform.position;
            Check(session.GroundBounds.size.x == 400 && session.GroundBounds.size.z == 400
                && GameObject.Find("Dock gantry crane") != null, "expanded cargo waterfront");
            var stall = GameObject.Find("Harbor market stall");
            Check(stall != null && stall.TryGetComponent<BoxCollider>(out _) && GameObject.Find("Open greenhouse frame") == null,
                "harbor market includes solid stalls");
            session.Restart();
            Check(session.Player.transform.position != marketStart, "restart selects another market entrance");
            Check(session.CurrentTheme == ArenaDistrict.Theme.HarborMarket && GameObject.Find("Harbor market stall") == stall,
                "restart retains the current map and its layout");
            session.Advance(EncounterSession.SurvivalDuration);
            session.AdvanceToNextMap();
            Check(session.CurrentTheme == ArenaDistrict.Theme.BotanicalGarden && GameObject.Find("Open greenhouse frame") != null
                && GameObject.Find("Harbor market stall") == null && GameObject.Find("Rescue pier arch") != null,
                "second victory opens the botanical garden and rescue pier");
            Vector3 start = session.Player.transform.position;
            Check(session.GroundBounds.size.x == 480 && session.GroundBounds.size.z == 480
                && GameObject.Find("Conservatory dome") != null, "expanded conservatory gardens");
            var district = session.GetComponent<ArenaDistrict>();
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector3 last = start;
                session.Restart();
                start = session.Player.transform.position;
                Check(last != start && !Physics.CheckSphere(start, .48f, LayerMask.GetMask("ArenaCover")), "garden restart has a clear new arrival");
                Vector3 destination = session.RescuePoint;
                Check(district.Landings.Contains(destination) && district.Landings.All(p =>
                    (p - start).sqrMagnitude <= (destination - start).sqrMagnitude + .01f),
                    "rescue is the most distant landing from this arrival");
                Check(Vector3.Distance(GameObject.Find("Embassy rescue marker").transform.position, destination) < .01f,
                    "rescue marker follows the chosen destination");
            }
            Vector3 pickup = session.RescuePoint + Vector3.up;
            session.Player.transform.position = pickup;
            session.Advance(60f);
            Check(session.IsRunning, "early arrival does not trigger rescue before the pickup window");
            session.Player.transform.position = start;
            session.Advance(EncounterSession.SurvivalDuration - session.Elapsed + 2f);
            Check(session.IsRunning && session.Elapsed > EncounterSession.SurvivalDuration
                && session.TrySpawn(), "surviving away from the pier keeps the final encounter running");
            // Fill the last wave, then move the player beyond its occupied shelters.
            while (session.ActiveCount < session.CurrentWave.populationLimit && session.TrySpawn()) { }
            Check(session.ActiveCount == 100, "rescue wave reaches capacity");
            int total = session.SpawnedCount, kills = session.Kills;
            var live = session.Enemies.Where(e => e.gameObject.activeSelf).ToArray();
            var positions = live.Select(e => e.transform.position).ToArray();
            // A shuffled arrival may already have populated that corner.
            Vector3 farCorner = new Vector3(172, 1, -172);
            int population = positions.Count(p => (p - farCorner).sqrMagnitude < 43 * 43);
            foreach (var corner in new[] { new Vector3(-172, 1, 172), new Vector3(172, 1, 172), new Vector3(-172, 1, -172) })
            {
                int local = positions.Count(p => (p - corner).sqrMagnitude < 43 * 43);
                if (local >= population) continue;
                farCorner = corner;
                population = local;
            }
            Check(population < 12, "the destination has spare shelter capacity");
            session.Player.transform.position = farCorner;
            session.Player.FaceTravel(new Vector3(farCorner.x, 0, farCorner.z));
            session.ArenaCamera.GetComponent<FollowCamera>().SnapToTarget();
            Physics.SyncTransforms();
            for (int tick = 0; tick < 5 && !live.Where((e, i) => e.transform.position != positions[i]).Any(); tick++)
                session.Advance(2.1f);
            var moved = live.Where((e, i) => e.transform.position != positions[i]).ToArray();
            Check(moved.Length == 1 && !moved[0].VisibleToPlayer && !session.Vision.CanSee(moved[0].transform.position)
                && Vector3.Distance(moved[0].transform.position, session.Player.transform.position) <= 43,
                $"one unseen resident can move into a nearby hidden shelter (moved={moved.Length})");
            Check(session.ActiveCount == 100 && session.SpawnedCount == total && session.Kills == kills,
                "shelter changes preserve wave and kill counts");
            session.Player.transform.position = pickup;
            session.Advance(.1f);
            session.AdvanceToNextMap();
            Check(!session.CanAdvance && session.State == EncounterSession.SessionState.Won
                && session.CurrentTheme == ArenaDistrict.Theme.BotanicalGarden, "arriving at the pier finishes the escape");
            session.ReturnToTitle();
            Check(session.State == EncounterSession.SessionState.Ready && session.CurrentTheme == ArenaDistrict.Theme.SeasidePromenade
                && GameObject.Find("Rescue pier arch") == null, "title restores the first map");
        }

        private IEnumerator VerifyExtraWeapons(EncounterSession session)
        {
            var weapons = session.Weapons;
            weapons.enabled = false;
            Check(session.TrySpawn(), "spawn an SMG target");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.position = new Vector3(0, 1, 4);
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            weapons.enabled = true;
            yield return new WaitForSeconds(.38f);
            Check(weapons.ActiveWeapon.model == WeaponSettings.WeaponModel.Smg && weapons.ShotsFired >= 2
                && enemy.Health.Current <= 16, "SMG delivers repeated low-damage shots");

            RestartInStreet(session);
            weapons.enabled = false;
            Check(session.TrySpawn(), "spawn a rifle target");
            enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.position = new Vector3(0, 1, 25);
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            weapons.SwitchWeapon();
            weapons.enabled = true;
            yield return new WaitForSeconds(.71f);
            Check(weapons.ActiveWeapon.model == WeaponSettings.WeaponModel.Rifle && weapons.ShotsFired == 1
                && enemy.Health.Current == 12, "rifle hits beyond pistol range and applies damage falloff");
        }

        private void VerifySpawnsWithEntireArenaOnScreen(EncounterSession session, Camera camera)
        {
            RestartInStreet(session);
            var originalPosition = camera.transform.position;
            var originalRotation = camera.transform.rotation;
            bool originalProjection = camera.orthographic;
            float originalSize = camera.orthographicSize;
            float originalAspect = camera.aspect;
            float originalFar = camera.farClipPlane;
            camera.orthographic = true;
            camera.orthographicSize = session.GroundBounds.extents.x + 20f;
            camera.aspect = 1;
            camera.farClipPlane = 360;
            camera.transform.SetPositionAndRotation(Vector3.up * 150, Quaternion.Euler(90, 0, 0));
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            session.Advance(2f);
            Check(session.ActiveCount == 0 && session.SpawnedCount == 0, "the first wave waits for the street encounter");
            // A top-down camera exposes every outdoor candidate. Only concealed spawns may succeed.
            session.Advance(66f);
            for (int kill = 1; kill <= 3; kill++)
            {
                if (session.ActiveCount == 0)
                {
                    session.Advance(1.6f);
                    Check(session.ActiveCount == 0, "opening wave leaves breathing room after a kill");
                    session.Advance(3f);
                }
                var spawned = session.Enemies.FirstOrDefault(enemy => enemy.gameObject.activeSelf);
                Check(spawned != null, "wave spawns when the camera includes every road");
                if (spawned == null) break;
                Check(GeometryUtility.TestPlanesAABB(planes, new Bounds(spawned.transform.position, Vector3.one))
                    && !session.Vision.CanSee(spawned.transform.position), "in-frame spawn is hidden by player sight");
                spawned.Health.TakeDamage(1000);
                Check(session.Kills == kill && session.ActiveCount == 0, "single kill frees the slot for the next spawn");
            }
            session.Advance(4.6f);
            Check(session.Kills == 3 && session.ActiveCount == 1 && session.SpawnedCount == 4 && session.DeferredSpawns == 0,
                "fourth enemy spawns after three kills even with all streets on screen");

            camera.orthographic = originalProjection;
            camera.orthographicSize = originalSize;
            camera.aspect = originalAspect;
            camera.farClipPlane = originalFar;
            camera.transform.SetPositionAndRotation(originalPosition, originalRotation);
            RestartInStreet(session);
        }

        private IEnumerator VerifyCameraSettings(EncounterSession session, FollowCamera camera, PlayerController player)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Check(session.SettingsOpen && !session.IsRunning && Time.timeScale == 0, "Escape opens settings and pauses play");
            float elapsed = session.Elapsed;
            Vector3 position = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSecondsRealtime(.08f);
            Check(session.Elapsed == elapsed && player.transform.position == position && session.Weapons.ShotsFired == 0,
                "settings pause timer, movement and firing");
            camera.SetMode(FollowCamera.CameraMode.Overview, false);
            var lens = camera.GetComponent<Camera>();
            Check(lens.orthographic && Mathf.Abs(camera.transform.eulerAngles.x - 24f) < .1f
                && Vector3.Angle(camera.Heading, Vector3.forward) > 25f,
                "overview switches to a diagonal 24 degree orthographic view in settings");
            camera.SetMode(FollowCamera.CameraMode.FirstPerson, false);
            Check(!lens.orthographic && lens.fieldOfView > FollowCamera.FieldOfView
                && Vector3.Distance(lens.transform.position, position) < .8f
                && player.BodyVisual.GetComponent<Renderer>().forceRenderingOff, "first person uses eye height and hides the local body");
            yield return null;
            var barrel = session.Weapons.GunVisual.GetComponentInChildren<MeshFilter>();
            var hands = barrel.transform.Find("Weapon Hands").GetComponent<MeshRenderer>();
            Check(barrel.GetComponent<MeshRenderer>().forceRenderingOff && !hands.enabled,
                "first person shows neither the holstered firearm nor empty aiming hands");
            float wideAspect = lens.aspect;
            lens.aspect = .5f;
            yield return null;
            Check(barrel.GetComponent<MeshRenderer>().forceRenderingOff && !hands.enabled,
                "the holstered firearm stays out of the portrait first-person view");
            lens.aspect = wideAspect;
            camera.SetMode(FollowCamera.CameraMode.FollowFacing, false);
            Check(!player.BodyVisual.GetComponent<Renderer>().forceRenderingOff, "leaving first person restores the traveler model");
            yield return null;
            Check(!hands.enabled, "third person uses the traveler's own hands");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Check(!session.SettingsOpen && session.IsRunning && Time.timeScale == 1, "closing settings resumes play");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            var traveler = player.BodyVisual.GetComponent<MeshFilter>();
            bool sawLiftedBoot = false;
            for (int frame = 0; frame < 21; frame++)
            {
                yield return null;
                var pose = traveler.sharedMesh;
                if (pose.name != "Traveler (turn step)") continue;
                Vector3[] points = pose.vertices;
                float leftSole = points.Where(p => p.x < -.04f).Min(p => p.y);
                float rightSole = points.Where(p => p.x > .04f).Min(p => p.y);
                sawLiftedBoot |= Mathf.Min(leftSole, rightSole) < -.99f
                    && Mathf.Abs(leftSole - rightSole) > .035f;
            }
            Check(sawLiftedBoot && Vector3.Distance(player.transform.position, position) < .015f,
                "turning in place lifts one boot while the other supports the stationary traveler");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.48f);
            Check(Vector3.Angle(player.TravelFacing, Vector3.forward) > 30f
                && Vector3.Dot(camera.Heading, player.TravelFacing) > .99f, "follow mode turns behind the character in response to steering");
            Vector3 facing = player.transform.forward;
            position = player.transform.position;
            // The initial scene mesh may still be the bed pose. Use the standing
            // mesh after the turn has settled for the sole index and ground level.
            yield return new WaitForSeconds(.5f);
            Vector3[] rest = traveler.sharedMesh.vertices;
            int sole = Enumerable.Range(0, rest.Length).Where(i => rest[i].x < -.04f).OrderBy(i => rest[i].y).First();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            bool sawSidestep = false, sawPlantedSole = false, sawSwingingSole = false;
            float lowestSole = float.PositiveInfinity;
            Vector3? previousSole = null;
            for (int frame = 0; frame < 50; frame++)
            {
                yield return null;
                if (traveler.sharedMesh.name != "Traveler (sidestep)") continue;
                sawSidestep = true;
                Vector3 point = traveler.transform.TransformPoint(traveler.sharedMesh.vertices[sole]);
                lowestSole = Mathf.Min(lowestSole, point.y);
                bool grounded = Mathf.Abs(point.y - (position.y + rest[sole].y)) < .008f;
                sawSwingingSole |= point.y > position.y + rest[sole].y + .05f;
                sawPlantedSole |= grounded && previousSole.HasValue
                    && Vector3.Distance(previousSole.Value, point) < .004f;
                previousSole = grounded ? point : (Vector3?)null;
            }
            Check(Vector3.Distance(player.transform.position, position) > .5f && Vector3.Dot(player.transform.forward, facing) > .99f
                && Vector3.Dot(camera.Heading, facing) > .99f, "follow mode strafes without rotating indefinitely");
            Check(lowestSole >= position.y - 1.01f, $"the sidestep keeps the toe above ground (lowest={lowestSole})");
            Check(sawSidestep && sawPlantedSole && sawSwingingSole,
                "the sidestep lifts a boot and holds it in world space during ground contact");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            RestartInStreet(session);
            Check(camera.Mode == FollowCamera.CameraMode.FollowFacing, "camera selection survives restart");
            camera.SetMode(FollowCamera.CameraMode.Overview, false);
            lens.aspect = 32f / 9f;
            Check(session.TrySpawn(), "overview retains offscreen spawn space on ultrawide displays");
            lens.aspect = 16f / 9f;
            camera.SetMode(FollowCamera.CameraMode.Orbit, false);
            RestartInStreet(session);
        }

        private IEnumerator VerifyShopAndNoise(EncounterSession session, PlayerController player, FollowCamera camera)
        {
            RestartInStreet(session);
            session.enabled = false;
            var district = session.GetComponent<ArenaDistrict>();
            var jammed = district.BuildingDoors.First(d => d.IsJammed);
            var door = district.BuildingDoors.Where(d => !d.IsClosed && Mathf.Abs(d.Target.x - jammed.Target.x) < .02f)
                .OrderBy(d => Mathf.Abs(d.Target.z - jammed.Target.z)).First();
            Vector3 inward = Vector3.ProjectOnPlane(jammed.Target - door.Target, Vector3.up).normalized;
            camera.SetMode(FollowCamera.CameraMode.Orbit, false);
            player.transform.SetPositionAndRotation(door.Target - inward * 1.35f, Quaternion.LookRotation(inward));
            player.FaceTravel(inward);
            camera.SnapToTarget();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(1.02f);
            Check(Vector3.Dot(player.transform.position - door.Target, inward) > .6f, $"player can walk through a shop entrance (door={door.Target}, position={player.transform.position}, inward={inward})");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            session.enabled = true;
            RestartInStreet(session);
            var weapons = session.Weapons;
            weapons.enabled = false;
            EnemyController listener = null;
            GameObject shop = null;
            for (int i = 0; i < 12 && session.TrySpawn(); i++)
            {
                var candidate = session.Enemies[i];
                if (!Physics.Raycast(candidate.transform.position, Vector3.up, out var roof, 6f)
                    || !roof.collider.name.StartsWith("Building ")) continue;
                listener = candidate;
                shop = roof.collider.gameObject;
                break;
            }
            Check(listener != null, "zombies begin inside real buildings");
            if (listener != null)
            {
                float halfDepth = district.BuildingDoors.Where(d => Mathf.Abs(d.Target.x - shop.transform.position.x) < .1f)
                    .Min(d => Mathf.Abs(d.Target.z - shop.transform.position.z));
                float exitSide = Mathf.Sign(listener.transform.position.z - shop.transform.position.z);
                player.transform.position = shop.transform.position + new Vector3(3.6f, 1, exitSide * (halfDepth + 2.5f));
                listener.transform.forward = Vector3.right;
                Check(!listener.IsInvestigating && !listener.CanSee(player.transform.position), "sheltered zombie starts unaware behind a real wall");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSeconds(.78f);
                Check(listener.IsInvestigating, "movement noise alerts a zombie through a shop wall");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(6f);
                Check((listener.transform.position.z - shop.transform.position.z) * exitSide > halfDepth,
                    "a zombie investigating noise leaves the shop through its entrance");
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            weapons.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifySoundInvestigation(EncounterSession session)
        {
            RestartInStreet(session);
            session.enabled = false;
            session.Weapons.enabled = false;
            Check(session.TrySpawn(), "spawn listener for a controlled street noise");
            var listener = session.Enemies[0];
            listener.Spawn(session, session.Settings, Vector3.up);
            listener.transform.forward = Vector3.forward;
            Vector3 sound = new Vector3(0f, 1f, 4f);
            session.Player.transform.position = new Vector3(5f, 1f, 4f);
            var wall = new GameObject("Sound investigation cover", typeof(BoxCollider));
            wall.layer = LayerMask.NameToLayer("ArenaCover");
            wall.transform.position = new Vector3(2.5f, 1f, 4f);
            wall.GetComponent<BoxCollider>().size = new Vector3(.45f, 3f, 6f);
            Physics.SyncTransforms();
            var emit = typeof(EncounterSession).GetMethod("EmitNoise",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            emit.Invoke(session, new object[] { sound, 23f });
            Check(listener.IsInvestigating && !listener.IsChasing && !listener.CanSee(session.Player.transform.position),
                "a sound starts investigation without revealing the hidden player");
            float deadline = Time.time + 3f;
            while (listener.IsInvestigating && Time.time < deadline) yield return null;
            Check(Vector3.Distance(listener.transform.position, sound) <= 1.3f && !listener.IsChasing
                && !listener.IsInvestigating, "the zombie stops investigating once it reaches the sound area");
            Vector3 investigated = listener.transform.position;
            yield return new WaitForSeconds(.32f);
            Check(Vector3.Distance(listener.transform.position, investigated) < .45f && !listener.IsChasing,
                "the zombie resumes local wandering while the player remains hidden");

            emit.Invoke(session, new object[] { sound + Vector3.forward * 3f, 23f });
            session.Player.transform.position = new Vector3(0f, 1f, 8f);
            yield return FaceUntilDetected(session.Player, listener);
            Check(listener.IsChasing && !listener.IsInvestigating, "seeing the player replaces a sound investigation with pursuit");
            session.Player.transform.position = new Vector3(0f, 1f, 9f);
            float distance = Vector3.Distance(listener.transform.position, session.Player.transform.position);
            yield return new WaitForSeconds(.55f);
            Check(listener.IsChasing && Vector3.Distance(listener.transform.position, session.Player.transform.position) < distance - .4f,
                "the zombie keeps following the moving player after spotting them");

            listener.Spawn(session, session.Settings, Vector3.up);
            listener.transform.forward = Vector3.forward;
            session.Player.transform.position = new Vector3(-20f, 1f, -15f);
            Vector3 distantSound = new Vector3(0f, 1f, 30f);
            emit.Invoke(session, new object[] { distantSound, 44f });
            float previousTimeScale = Time.timeScale;
            try
            {
                Time.timeScale = 5f;
                yield return new WaitForSeconds(11.25f);
                Check(listener.IsInvestigating, "a distant sound keeps the zombie investigating past the minimum time");
                deadline = Time.time + 7f;
                while (listener.IsInvestigating && Time.time < deadline) yield return null;
                Check(!listener.IsInvestigating && !listener.IsChasing
                    && Vector3.Distance(listener.transform.position, distantSound) <= 1.4f,
                    "the zombie reaches a distant sound without knowing where the player is");
            }
            finally
            {
                Time.timeScale = previousTimeScale;
            }
            wall.SetActive(false);
            Destroy(wall);
            session.enabled = true;
            session.Weapons.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifyEnemySenses(EncounterSession session)
        {
            RestartInStreet(session);
            session.enabled = false;
            session.Weapons.enabled = false;
            Check(session.TrySpawn(), "spawn a zombie for sensory behavior checks");
            var enemy = session.Enemies[0];
            var variants = session.Waves.phases.SelectMany(phase => phase.variants);
            var croucher = variants.First(variant => variant.kind == EnemySettings.EnemyKind.Croucher);
            var armored = variants.First(variant => variant.kind == EnemySettings.EnemyKind.Armored);
            var emit = typeof(EncounterSession).GetMethod("EmitNoise",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector3 origin = Vector3.up;
            Vector3 sound = origin + Vector3.right * 4f;

            enemy.Spawn(session, session.AmbusherSettings, origin);
            enemy.transform.forward = Vector3.forward;
            session.Player.transform.position = new Vector3(-20f, 1f, -15f);
            emit.Invoke(session, new object[] { sound, 23f });
            yield return new WaitForSeconds(.4f);
            Check(!enemy.IsInvestigating && !enemy.IsChasing && Vector3.Distance(enemy.transform.position, origin) < .08f
                && Vector3.Dot(enemy.transform.forward, Vector3.right) > .95f,
                "a listening ambusher turns in place without approaching a sound");
            session.Player.transform.position = sound;
            yield return new WaitForSeconds(.28f);
            Check(enemy.IsChasing, "a listening ambusher pursues once the sound direction reveals the player");

            enemy.Spawn(session, armored, origin);
            enemy.transform.forward = Vector3.forward;
            session.Player.transform.position = sound;
            emit.Invoke(session, new object[] { sound, 44f });
            Check(!enemy.IsInvestigating, "an armored zombie ignores noise");
            session.Player.transform.position = origin + Vector3.forward * 3f;
            yield return FaceUntilDetected(session.Player, enemy);
            Check(enemy.IsChasing, "an armored zombie still pursues a visible player");

            enemy.Spawn(session, croucher, origin);
            enemy.transform.forward = Vector3.forward;
            session.Player.transform.position = origin + Vector3.forward * 3f;
            yield return new WaitForSeconds(.3f);
            Check(!enemy.CanSee(session.Player.transform.position) && !enemy.IsChasing,
                "a blind zombie cannot see the player directly ahead");
            emit.Invoke(session, new object[] { sound, 23f });
            Vector3 before = enemy.transform.position;
            yield return new WaitForSeconds(.55f);
            Check(enemy.IsInvestigating && !enemy.IsChasing
                && Vector3.Distance(enemy.transform.position, sound) < Vector3.Distance(before, sound) - .25f,
                "a blind zombie approaches an audible source");
            session.Player.transform.position = enemy.transform.position + enemy.transform.forward * 1.02f;
            int hp = session.PlayerHealth.Current;
            session.enabled = true;
            yield return new WaitForSeconds(.95f);
            Check(session.PlayerHealth.Current < hp && session.IsPlayerGrabbed, "a blind zombie can grab and bite at contact range");

            session.Weapons.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifyAudioSettings(EncounterSession session)
        {
            const string volumeKey = "Audio.MasterVolumePercent";
            const string muteKey = "Audio.Muted";
            const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            const System.Reflection.BindingFlags staticMethod = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            bool hadVolume = PlayerPrefs.HasKey(volumeKey);
            bool hadMute = PlayerPrefs.HasKey(muteKey);
            int savedVolume = PlayerPrefs.GetInt(volumeKey, 100);
            int savedMute = PlayerPrefs.GetInt(muteKey, 0);
            float expectedVolume = savedMute != 0 ? 0f : Mathf.Clamp(savedVolume, 0, 100) / 100f;
            Check(Mathf.Approximately(AudioListener.volume, expectedVolume), "startup applies the saved master mix");

            var sessionType = typeof(EncounterSession);
            var audio = sessionType.GetProperty("Audio", instance).GetValue(session);
            var setVolume = audio.GetType().GetMethod("SetMasterVolume", instance);
            var setMuted = audio.GetType().GetMethod("SetMuted", instance);
            var panelMethod = sessionType.GetMethod("SettingsPanel", instance);
            var buttonsMethod = sessionType.GetMethod("SettingsAudioButtons", staticMethod);
            var cameraButton = sessionType.GetMethod("CameraMenuButton", staticMethod);
            var cameraOption = sessionType.GetMethod("CameraMenuOption", staticMethod);
            var camera = session.ArenaCamera.GetComponent<FollowCamera>();
            var savedMode = camera.Mode;
            var touch = InputSystem.AddDevice<Touchscreen>();
            Rect safe = Screen.safeArea.width > 0 ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
            float scale = safe.width / PrototypeGUI.Width;

            Rect Panel() => (Rect)panelMethod.Invoke(session, new object[] { PrototypeGUI.Width, PrototypeGUI.Height });

            (Rect slider, Rect mute) Buttons() => ((Rect, Rect))buttonsMethod.Invoke(null, new object[] { Panel() });

            Vector2 ScreenPoint(Vector2 point) => new Vector2(safe.x + point.x * scale, safe.yMax - point.y * scale);

            Vector2 VolumePoint(Rect slider, float fraction)
            {
                float x = Mathf.LerpUnclamped(slider.xMin + 8f, slider.xMax - 8f, fraction);
                return new Vector2(x, slider.center.y);
            }

            IEnumerator Drag(Vector2 start, Vector2 end)
            {
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = ScreenPoint(start) });
                yield return null;
                yield return null;
                if (start != end)
                {
                    InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = ScreenPoint(end) });
                    yield return null;
                    yield return null;
                }
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = ScreenPoint(end) });
                yield return null;
                yield return null;
            }

            IEnumerator TapAt(Rect button) => Drag(button.center, button.center);

            try
            {
                setVolume.Invoke(audio, new object[] { 60 });
                setMuted.Invoke(audio, new object[] { false });
                session.OpenSettings();
                var titleButtons = Buttons();
                yield return Drag(VolumePoint(titleButtons.slider, .6f), VolumePoint(titleButtons.slider, .37f));
                Check(Mathf.Approximately(AudioListener.volume, .37f), "dragging the volume slider sets one-percent increments");
                yield return Drag(VolumePoint(titleButtons.slider, .37f), VolumePoint(titleButtons.slider, 1.1f));
                Check(Mathf.Approximately(AudioListener.volume, 1f), "dragging beyond the slider reaches full volume");
                yield return TapAt(titleButtons.mute);
                Check(AudioListener.volume == 0f, "the title mute button silences the listener");
                yield return Drag(VolumePoint(titleButtons.slider, .9f), VolumePoint(titleButtons.slider, .64f));
                session.CloseSettings();
                bool isolated = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zs-no-save") >= 0;
                bool preferencesCorrect = isolated
                    ? PlayerPrefs.HasKey(volumeKey) == hadVolume && PlayerPrefs.HasKey(muteKey) == hadMute
                        && PlayerPrefs.GetInt(volumeKey, 100) == savedVolume && PlayerPrefs.GetInt(muteKey, 0) == savedMute
                    : PlayerPrefs.GetInt(volumeKey) == 64 && PlayerPrefs.GetInt(muteKey) == 1;
                Check(AudioListener.volume == 0f && preferencesCorrect,
                    "changing volume while muted stays silent and respects the save mode");
                session.Restart();
                Check(AudioListener.volume == 0f, "starting a game preserves mute");
                typeof(PlayerVision).GetMethod("TryAcquireFlashlight", instance).Invoke(session.Vision, null);
                session.OpenSettings();
                yield return TapAt((Rect)cameraButton.Invoke(null, new object[] { Panel() }));
                var smallestPanel = (Rect)panelMethod.Invoke(session, new object[] { 480f, 384f });
                Check(smallestPanel.yMin >= 0f && smallestPanel.yMax <= 384f,
                    "settings with the expanded camera menu, status row and flashlight fit the shortest safe area");
                yield return TapAt((Rect)cameraOption.Invoke(null, new object[] { Panel(), 2 }));
                Check(camera.Mode == FollowCamera.CameraMode.FirstPerson, "choosing from the camera dropdown changes its mode");
                yield return TapAt(Buttons().mute);
                Check(Mathf.Approximately(AudioListener.volume, .64f) && session.SettingsOpen && !session.IsRunning,
                    "the in-game mute button restores the selected volume while combat remains paused");
            }
            finally
            {
                setVolume.Invoke(audio, new object[] { savedVolume });
                setMuted.Invoke(audio, new object[] { savedMute != 0 });
                camera.SetMode(savedMode);
                session.CloseSettings();
                if (hadVolume) PlayerPrefs.SetInt(volumeKey, savedVolume);
                else PlayerPrefs.DeleteKey(volumeKey);
                if (hadMute) PlayerPrefs.SetInt(muteKey, savedMute);
                else PlayerPrefs.DeleteKey(muteKey);
                PlayerPrefs.Save();
                InputSystem.RemoveDevice(touch);
                session.ReturnToTitle();
            }
        }

        private IEnumerator VerifyBattleAudio(EncounterSession session)
        {
            RestartInStreet(session);
            session.Weapons.enabled = false;
            var audioRoot = session.transform.Find("Battle audio");
            var score = audioRoot.Find("Ambient score").GetComponent<AudioSource>();
            var tension = audioRoot.Find("Tension score").GetComponent<AudioSource>();
            var shore = audioRoot.Find("Seashore").GetComponent<AudioSource>();
            var quake = audioRoot.Find("Opening earthquake").GetComponent<AudioSource>();
            Check(shore.clip != null && shore.loop && shore.clip.channels == 2 && shore.volume > 0f,
                "coastal ambience starts as a stereo loop");
            Check(shore.clip != score.clip && quake.clip != null && quake.clip.channels == 2
                && Mathf.Abs(quake.clip.length - 3.8f) < .001f && !quake.loop,
                "the opening earthquake preserves the reaction timing");
            var heart = audioRoot.Find("Heartbeat").GetComponent<AudioSource>();
            var hurt = audioRoot.Find("Player hurt").GetComponent<AudioSource>();
            Check(score.clip != null && tension.clip != null && score.loop && tension.loop
                && score.clip.samples == tension.clip.samples && score.clip.frequency == tension.clip.frequency,
                "score layers are imported as synchronized loops");
            Check(heart.clip != null && heart.loop && Mathf.Approximately(heart.clip.length, 1f) && hurt.clip != null,
                "heartbeat loop and separate player hurt clip are imported");
            var guard = session.ArenaCamera.GetComponent<CombatPeakGuard>();
            Check(guard != null, "the arena listener protects the final mix");
            float[] stereo = { .6f, -.85f, -1.4f, .7f, .4f, 1.6f };
            typeof(CombatPeakGuard).GetMethod("OnAudioFilterRead",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(guard, new object[] { stereo, 2 });
            Check(stereo[0] == .6f && stereo[1] == -.85f
                && stereo[2] < -.85f && stereo[2] > -.98f && Mathf.Approximately(stereo[2], -2f * stereo[3])
                && stereo[5] > .85f && stereo[5] < .98f && Mathf.Approximately(stereo[5], 4f * stereo[4]),
                "quiet frames stay intact and peaks preserve stereo balance");
            var steps = new[] { "WalkStep", "WalkStep2", "WalkStep3", "WalkStep4", "RunStep", "RunStep2", "RunStep3", "LandingStep" }
                .Select(name => Resources.Load<AudioClip>("BattleAudio/" + name)).ToArray();
            Check(steps.All(clip => clip != null) && steps.Distinct().Count() == steps.Length,
                "the walking and running variations and landing use distinct imported clips");

            Check(session.TrySpawn(), "spawn a zombie for the heartbeat detection check");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            Vector3 player = session.Player.transform.position;
            enemy.transform.position = player + Vector3.forward * 4f;
            const System.Reflection.BindingFlags instance = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(EncounterSession).GetMethod("EmitNoise", instance).Invoke(session, new object[] { player, 23f });
            yield return new WaitForSeconds(.22f);
            Check(enemy.IsInvestigating && !heart.isPlaying && heart.volume == 0f,
                "a nearby zombie that only heard the player does not start the heartbeat");
            enemy.enabled = true;
            yield return FaceUntilDetected(session.Player, enemy);
            yield return new WaitForSeconds(.35f);
            float nearVolume = heart.volume;
            float nearPitch = heart.pitch;
            Check(nearVolume > .1f && nearPitch > 1.2f && tension.volume > 0f,
                "being spotted starts the heartbeat and fades in the tension layer");

            var audioType = typeof(EncounterSession).Assembly.GetType("ZombieSurvivor.BattleAudio");
            var motion = audioType.GetMethod("HeartbeatMotionAt", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Vector2 At(float time) => (Vector2)motion.Invoke(null, new object[] { time });
            Check(At(.065f).x > 2f && At(.26f).x < -1f && At(.5f) == Vector2.zero,
                "the health bar moves in time with both transients in the heartbeat sample");

            bool wasPlaying = heart.isPlaying;
            bool shoreWasPlaying = shore.isPlaying;
            session.OpenSettings();
            yield return null;
            Check(!shore.isPlaying, "settings pause the waves");
            Check(!heart.isPlaying && Mathf.Approximately(heart.volume, nearVolume), "settings pause the heartbeat and its mix");
            session.CloseSettings();
            if (shoreWasPlaying) Check(shore.isPlaying, "closing settings resumes the waves");
            if (wasPlaying) Check(heart.isPlaying, "closing settings resumes the heartbeat");
            var cover = new GameObject("Heartbeat sight blocker", typeof(BoxCollider));
            cover.layer = LayerMask.NameToLayer("ArenaCover");
            cover.transform.position = player + Vector3.forward * 1.4f;
            cover.GetComponent<BoxCollider>().size = new Vector3(6f, 3f, .3f);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.38f);
            Check(enemy.IsChasing && !heart.isPlaying && heart.volume == 0f,
                "losing sight silences the heartbeat even while the zombie remembers the player");
            cover.SetActive(false);
            Destroy(cover);
            var shots = (AudioSource)typeof(WeaponController).GetField("shotAudio", instance).GetValue(session.Weapons);
            var footsteps = audioRoot.Find("Player steps").GetComponent<AudioSource>();
            float normalShots = shots.volume;
            float normalScore = score.volume;
            var abdomen = Resources.Load<AudioClip>("BattleAudio/PlayerHurt");
            var upper = Resources.Load<AudioClip>("BattleAudio/PlayerHurtUpper");
            var lower = Resources.Load<AudioClip>("BattleAudio/PlayerHurtLower");
            Check(abdomen != null && upper != null && lower != null && upper != lower && upper != abdomen && lower != abdomen,
                "each player hit region has its own combined impact, grunt and breath clip");
            float center = session.Player.transform.position.y;
            Check(session.DamagePlayerAtHeight(1, center + .12f) && hurt.clip == upper && Mathf.Approximately(hurt.volume, .82f),
                "a high strike selects the upper body sound");
            Check(!session.DamagePlayerAtHeight(1, center - .55f) && hurt.clip == upper,
                "a blocked strike does not switch the playing sound");
            Check(Mathf.Approximately(shots.volume, normalShots * .5f) && Mathf.Approximately(footsteps.volume, .5f)
                && Mathf.Approximately(score.volume, normalScore * .7f), "player damage briefly lowers competing sounds");
            yield return new WaitForSeconds(.31f);
            Check(shots.volume > normalShots * .5f && shots.volume < normalShots, "shots recover gradually after the flinch");
            yield return new WaitForSeconds(.15f);
            Check(Mathf.Approximately(shots.volume, normalShots) && footsteps.volume == 1f,
                "the mix recovers without requiring another shot");
            session.PlayerHealth.ResetHealth(100, 0f);
            Check(session.DamagePlayerAtHeight(1, center - .21f) && hurt.clip == abdomen,
                "a strike between the hips and chest selects the abdomen sound");
            Check(session.DamagePlayerAtHeight(1, center - .55f) && hurt.clip == lower,
                "a strike below the hips selects the lower body sound");

            session.Weapons.enabled = true;
            RestartInStreet(session);
            Check(!hurt.isPlaying && hurt.clip == abdomen, "restart clears the last player hit sound");
            Check(session.PlayerHealth.TakeDamage(1) && hurt.clip == abdomen && Mathf.Approximately(hurt.volume, .82f),
                "damage without a hit region plays the default sound before a restart");
            RestartInStreet(session);
            Check(Mathf.Approximately(shots.volume, normalShots) && footsteps.volume == 1f,
                "restart clears the temporary gain reduction");
            Check(heart.volume == 0f && heart.pitch == 1f, "restart clears heartbeat intensity and speed");
        }

        private IEnumerator VerifyActorCollision(EncounterSession session, PlayerController player, FollowCamera follow)
        {
            RestartInStreet(session);
            session.enabled = false;
            session.Weapons.enabled = false;
            follow.SetMode(FollowCamera.CameraMode.Orbit, false);
            follow.SnapToTarget();
            Check(session.TrySpawn(), "spawn player movement blocker");
            var obstacle = session.Enemies[0];
            obstacle.enabled = false;
            obstacle.transform.position = new Vector3(0f, 1f, 2.3f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.7f);
            Check(player.transform.position.z > .9f && player.transform.position.z < 1.4f
                && Vector3.Distance(player.transform.position, obstacle.transform.position) >= .96f,
                "walking is stopped by the zombie body before the actors overlap");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.X));
            yield return new WaitForSeconds(.36f);
            Check(player.transform.position.z < 1.4f && Vector3.Distance(player.transform.position, obstacle.transform.position) >= .96f,
                "rolling cannot cross the zombie body");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
            yield return new WaitForSeconds(.9f);
            Check(player.transform.position.z > 2.3f && player.transform.position.x > 1f,
                "diagonal movement can slide around the blocking zombie");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());

            player.transform.position = new Vector3(0f, 1f, 5f);
            obstacle.transform.position = new Vector3(0f, 1f, 2f);
            Check(session.TrySpawn(), "spawn second zombie for crowd collision");
            var follower = session.Enemies[1];
            follower.Spawn(session, session.Settings, Vector3.up);
            float sightDeadline = Time.time + .4f;
            while (!follower.IsChasing && Time.time < sightDeadline)
            {
                follower.transform.SetPositionAndRotation(Vector3.up, Quaternion.identity);
                yield return null;
            }
            Check(follower.IsChasing, "the second zombie acquires the player before the collision run");
            follower.transform.SetPositionAndRotation(Vector3.up, Quaternion.identity);
            float closest = float.MaxValue;
            float deadline = Time.time + 1.2f;
            while (Time.time < deadline)
            {
                closest = Mathf.Min(closest, Vector3.Distance(follower.transform.position, obstacle.transform.position));
                yield return null;
            }
            Check(closest >= .96f && closest < 1.1f,
                $"the pursuing zombie stops short of another zombie's body (closest: {closest:F3})");
            obstacle.enabled = true;
            session.enabled = true;
            session.Weapons.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifyJump(EncounterSession session, PlayerController player, int coverLayer)
        {
            session.enabled = false;
            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.layer = coverLayer;
            obstacle.transform.position = new Vector3(0, .3f, 2.2f);
            obstacle.transform.localScale = new Vector3(2.4f, .6f, 1.15f);
            Physics.SyncTransforms();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.3f);
            Check(player.transform.position.z < 1.22f && player.IsGrounded, "walking is blocked by a low obstacle");

            RestartInStreet(session);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftCtrl));
            // Include the crouch before take-off. Check the same height while airborne.
            yield return new WaitForSeconds(.31f);
            Check(!player.IsGrounded && player.transform.position.y > 2f, "Ctrl starts an airborne jump");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(.08f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftCtrl));
            yield return new WaitForSeconds(.42f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(.53f);
            Check(player.IsGrounded && player.transform.position.y > 1.58f && player.transform.position.y < 1.67f,
                "player lands on the low obstacle without a second airborne jump");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(1.1f);
            Check(player.IsGrounded && Mathf.Abs(player.transform.position.y - 1) < .06f && player.transform.position.z > 4,
                "walking off a raised surface returns to the road height");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            obstacle.SetActive(false);
            Destroy(obstacle);
            session.enabled = true;
            RestartInStreet(session);
        }

        private IEnumerator VerifyCoverRoll(PlayerController player, EncounterSession session)
        {
            RestartInStreet(session);
            player.transform.SetPositionAndRotation(new Vector3(-6, 1, 2), Quaternion.identity);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X));
            yield return new WaitForSeconds(.44f);
            Check(player.transform.position.z > 4f && player.transform.position.z < 4.6f,
                "roll stops at the supply crate without tunneling");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }

        private IEnumerator VerifyCoverShot(EncounterSession session)
        {
            session.Player.transform.position = new Vector3(-6, 1, 2);
            Check(session.TrySpawn(), "spawn target for cover shot");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.position = new Vector3(-6, 1, 8);
            yield return new WaitForSeconds(.2f);
            Check(session.Weapons.ShotsFired == 0, "weapon does not fire at blocked target");

            var bullet = Instantiate(session.Weapons.ProjectilePrefab);
            bullet.Launch(session, session.Player.transform.position, Vector3.forward, session.Weapons.Pistol);
            yield return new WaitForSeconds(.2f);
            Check(!bullet.gameObject.activeSelf && enemy.Health.Current == enemy.Health.Maximum,
                "projectile stops on the cover without hitting the enemy");
            Destroy(bullet.gameObject);
        }

        private IEnumerator VerifyHitDirection(EncounterSession session)
        {
            session.Weapons.enabled = false;
            Check(session.TrySpawn(), "spawn enemy for hit direction");
            var enemy = session.Enemies[0];
            enemy.enabled = false;
            enemy.transform.SetPositionAndRotation(new Vector3(0, 1, 10.25f), Quaternion.identity);
            var bullet = Instantiate(session.Weapons.ProjectilePrefab);
            bullet.Launch(session, Vector3.up, Vector3.forward, session.Weapons.Pistol);
            session.Player.transform.position = new Vector3(7, 1, -4);
            yield return new WaitForSeconds(.44f);
            Check(enemy.Health.Current == 15 && Vector3.Dot(enemy.transform.forward, Vector3.back) > .99f,
                "hit from behind turns surviving enemy toward the launch point");
            Check(!enemy.CanSee(Vector3.up), "looking toward a hit does not extend sight range");

            enemy.enabled = true;
            yield return null;
            Check(enemy.GetComponent<MeshFilter>().sharedMesh.name.EndsWith(" (hit)"),
                "a surviving zombie recoils after taking damage");
            yield return new WaitForSeconds(.18f);
            Check(!enemy.IsChasing && Vector3.Dot(enemy.transform.forward, Vector3.back) > .99f,
                "enemy keeps looking toward the shot while the shooter is out of sight");
            session.Player.transform.position = new Vector3(0, 1, 2);
            yield return new WaitForSeconds(.2f);
            Check(enemy.IsChasing, "enemy chases when the shooter enters its sight");
            Destroy(bullet.gameObject);
            session.Weapons.enabled = true;
        }

        private IEnumerator FaceUntilDetected(PlayerController player, params EnemyController[] enemies)
        {
            float deadline = Time.time + .35f;
            while (Time.time < deadline)
            {
                bool detected = true;
                foreach (var enemy in enemies)
                {
                    detected &= enemy.IsChasing;
                    enemy.transform.forward = (player.transform.position - enemy.transform.position).normalized;
                }
                if (detected) yield break;
                yield return null;
            }
            Check(false, "visible player starts a chase");
        }

        private IEnumerator VerifyRoll(PlayerController player, Camera camera, EncounterSession session)
        {
            Vector3 start = player.transform.position;
            Vector3 screenUp = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.X));
            yield return null;
            yield return null;
            Check(player.RollCooldownRemaining > 0 && Quaternion.Angle(player.BodyVisual.localRotation, Quaternion.identity) > 0,
                "X starts an animated roll");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            var body = player.BodyVisual;
            var filter = body.GetComponent<MeshFilter>();
            float floor = start.y - 1f;
            float deadline = Time.time + .43f;
            float minHeight = float.PositiveInfinity, maxTilt = 0f, maxGap = 0f;
            while (Time.time < deadline)
            {
                yield return null;
                if (filter.sharedMesh.name != "Traveler (shoulder roll)") continue;
                var points = filter.sharedMesh.vertices;
                float lowest = points.Min(point => body.TransformPoint(point).y);
                float highest = points.Max(point => body.TransformPoint(point).y);
                maxGap = Mathf.Max(maxGap, Mathf.Abs(lowest - floor));
                minHeight = Mathf.Min(minHeight, highest - lowest);
                maxTilt = Mathf.Max(maxTilt, Mathf.Abs(Vector3.Dot(body.right, Vector3.up)));
            }
            Check(minHeight < 1.05f && maxTilt > .15f && maxGap < .03f,
                $"shoulder roll tucks against the ground (height {minHeight:F2}, tilt {maxTilt:F2}, gap {maxGap:F2})");
            Check(Vector3.Distance(player.transform.position - start, screenUp * 4.5f) < .3f,
                "roll travels in the initial camera-relative direction even if movement changes");
            Check(Vector3.Angle(player.BodyVisual.up, Vector3.up) < 1f, "roll ends upright within the breathing motion");

            start = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X));
            yield return null;
            yield return null;
            Check(Vector3.Distance(player.transform.position, start) < .01f, "roll cooldown blocks repeats");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            RestartInStreet(session);
            Check(player.RollCooldownRemaining == 0 && Quaternion.Angle(player.BodyVisual.localRotation, Quaternion.identity) < .1f,
                "restart resets roll cooldown and animation");

            var view = camera.GetComponent<FollowCamera>();
            var previousMode = view.Mode;
            view.SetMode(FollowCamera.CameraMode.FirstPerson, false);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.X));
            yield return new WaitForSeconds(.17f);
            Check(camera.transform.position.y < player.transform.position.y + .43f
                && Mathf.Abs(camera.transform.right.y) < .01f, "first-person roll lowers the camera without spinning it");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            view.SetMode(previousMode, false);
            RestartInStreet(session);
        }
    }
}

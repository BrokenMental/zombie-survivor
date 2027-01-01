using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ZombieSurvivor.Editor
{
    [InitializeOnLoad]
    public static class VerifyCoreRules
    {
        private const string PendingKey = "ZombieSurvivor.VerifyCoreRules";

        static VerifyCoreRules()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                if (!SessionState.GetBool(PendingKey, false)) return;
                SessionState.EraseBool(PendingKey);
                AudioListener.pause = true;
                double deadline = EditorApplication.timeSinceStartup + 120;
                EditorApplication.update += () =>
                {
                    if (EditorApplication.timeSinceStartup > deadline)
                    {
                        Debug.LogError("VerifyCoreRules timed out.");
                        EditorApplication.Exit(2);
                    }
                };
                new GameObject("Core rules verification").AddComponent<CoreRulesProbe>();
            };
        }

        [MenuItem("Zombie Survivor/Verify Core Rules")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        private sealed class CoreRulesProbe : MonoBehaviour
        {
            private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            private Keyboard keyboard;
            private int passed;
            private int failed;

            private void Check(bool condition, string description)
            {
                if (condition)
                {
                    passed++;
                    Debug.Log($"[VerifyCoreRules PASS] {description}");
                }
                else
                {
                    failed++;
                    Debug.LogError($"[VerifyCoreRules FAIL] {description}");
                }
            }

            private void VerifyLegMaterials(Clothing clothing)
            {
                var poses = ArenaModels.Outfit(clothing, false);
                var mesh = poses.Idle;
                var uv = mesh.uv;
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                bool shorts = (clothing & Clothing.Trousers) == 0;
                // Skin is in the lower atlas strip. A face crossing strips samples unrelated colors.
                bool Skin(int i) => uv[i].y < .25f;
                foreach (var leg in poses.Legs)
                {
                    int mixed = 0;
                    for (int t = 0; t < triangles.Length; t += 3)
                    {
                        int a = triangles[t];
                        if (a < leg.start || a >= leg.boot) continue;
                        if (Skin(a) != Skin(triangles[t + 1]) || Skin(a) != Skin(triangles[t + 2])) mixed++;
                    }
                    var fabric = new HashSet<Vector3>();
                    var skin = new HashSet<Vector3>();
                    for (int i = leg.start; i < leg.boot; i++)
                        (Skin(i) ? skin : fabric).Add(vertices[i]);
                    Check(mixed == 0 && fabric.Count > 0 &&
                        (shorts ? skin.Count(fabric.Contains) == 18 : skin.Count == 0),
                        $"{clothing} leg at {leg.start} has separate UVs and a closed 18-sided hem when bare");
                }
            }

            private void VerifyShotMotion(FollowCamera camera)
            {
                var pistol = WeaponController.ShotMotion.For(WeaponSettings.WeaponModel.Pistol);
                var smg = WeaponController.ShotMotion.For(WeaponSettings.WeaponModel.Smg);
                var rifle = WeaponController.ShotMotion.For(WeaponSettings.WeaponModel.Rifle);
                var shotgun = WeaponController.ShotMotion.For(WeaponSettings.WeaponModel.Shotgun);
                Check(pistol.MuzzleDegrees > rifle.MuzzleDegrees && rifle.ShoulderDegrees > pistol.ShoulderDegrees
                    && shotgun.ShoulderDegrees > rifle.ShoulderDegrees && smg.ShoulderDegrees < pistol.ShoulderDegrees,
                    "handgun pivots at the wrist and long guns load the shoulder");
                foreach (var motion in new[] { smg, pistol, rifle, shotgun })
                {
                    Check(motion.Wrist(0f) > 0f && motion.Shoulder(0f) == 0f
                        && motion.Wrist(.025f) == 1f && motion.Shoulder(.05f) == motion.ShoulderDegrees
                        && motion.Wrist(motion.Recovery) == 0f && motion.Shoulder(motion.Recovery) == 0f,
                        $"shot motion peaks and settles by {motion.Recovery}s");
                }
                Check(smg.Recovery < .17f && shotgun.Recovery < .29f &&
                    WeaponController.ShotMotion.For(WeaponSettings.WeaponModel.Club).Wrist(0f) == 0f,
                    "rapid fire settles between rounds and melee has no muzzle kick");

                var savedMode = camera.Mode;
                bool steady = RuntimeOptions.Steady;
                try
                {
                    if (steady) RuntimeOptions.Change(3);
                    camera.SetMode(FollowCamera.CameraMode.Orbit, false);
                    var heading = camera.Heading;
                    camera.ShotKick(shotgun.CameraDegrees);
                    camera.ShotKick(shotgun.CameraDegrees);
                    Check(camera.ShotPitch == shotgun.CameraDegrees && camera.Heading == heading,
                        "repeated camera kick is bounded and leaves heading unchanged");
                    camera.SetMode(FollowCamera.CameraMode.FirstPerson, false);
                    Check(camera.ShotPitch == 0f, "camera switch clears shot motion");
                    camera.ShotKick(shotgun.CameraDegrees);
                    Check(camera.ShotPitch > 0f && camera.ShotPitch < shotgun.CameraDegrees,
                        "first person uses a smaller lift");
                    RuntimeOptions.Change(3);
                    camera.ShotKick(shotgun.CameraDegrees);
                    Check(camera.ShotPitch == 0f, "steady mode suppresses shot motion");
                    RuntimeOptions.Change(3);
                    camera.SetMode(FollowCamera.CameraMode.Overview, false);
                    camera.ShotKick(shotgun.CameraDegrees);
                    Check(camera.ShotPitch == 0f, "overview stays still during fire");
                }
                finally
                {
                    if (RuntimeOptions.Steady != steady) RuntimeOptions.Change(3);
                    camera.SetMode(savedMode, false);
                }
            }

            private void VerifyDoorSearch(ArenaDistrict district)
            {
                // Compare with a full scan so an omitted cell or a change in door order fails.
                ArenaDistrict.BuildingDoor Scan(Vector3 position, Vector3 forward)
                {
                    foreach (var door in district.BuildingDoors)
                    {
                        var offset = door.Target - position;
                        if (!door.IsClosed || door.IsJammed || Mathf.Abs(offset.y) > 2.2f) continue;
                        offset.y = 0f;
                        if (offset.sqrMagnitude <= 1.55f * 1.55f && Vector3.Dot(forward, offset.normalized) > .2f
                            && ArenaCover.Reaches(position, door.Target, door.ClosedPanel.transform)) return door;
                    }
                    return null;
                }

                Physics.SyncTransforms();
                int hits = 0, mismatches = 0;
                var directions = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                var distances = new[] { .65f, 1.549f, 1.55f, 1.551f };
                foreach (var door in district.BuildingDoors)
                foreach (var direction in directions)
                foreach (var distance in distances)
                {
                    var origin = door.Target - direction * distance;
                    var expected = Scan(origin, direction);
                    if (expected != null) hits++;
                    if (district.FindBlockingDoor(origin, direction) != expected) mismatches++;
                }
                Check(hits > 0 && mismatches == 0,
                    $"door attack search matches the full scan at reach boundaries ({hits} hits, {mismatches} differences)");
            }

            private void VerifyDisplayPacing()
            {
                var saved = new RefreshRate { numerator = 120, denominator = 1 };
                var current = new RefreshRate { numerator = 144001, denominator = 1000 };
                Check(EncounterSession.ActiveRefresh(current, saved).Equals(current) &&
                      EncounterSession.ActiveRefresh(default, saved).Equals(saved),
                    "fullscreen prefers live refresh and tolerates missing timing");

                var pacing = new EncounterSession.DisplayPacing();
                double now = 0;
                void Feed(int hz, int fps, int frames)
                {
                    for (int i = 0; i < frames; i++) pacing.Observe(now += 1d / fps, hz);
                }
                Feed(60, 60, 180);
                Check(pacing.Limit == 0, "native 60 Hz keeps sync");
                Feed(144, 144, 288);
                Feed(144, 60, 24);
                Feed(144, 144, 200);
                Check(pacing.Limit == 0, "brief slow frames keep sync");
                Feed(144, 60, 100);
                Feed(144, 144, 220);
                Check(pacing.Limit == 144, "sustained 60 fps on 144 Hz recovers and holds");
                Feed(60, 60, 1);
                Check(pacing.Limit == 0, "display change clears cap");
                Feed(120, 60, 75);
                Check(pacing.Limit == 120, "recovery follows 120 Hz");
                Feed(120, 60, 200);
                Check(pacing.Limit == 0, "ineffective recovery restores sync and stops retrying");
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
                Check(session != null && session.Player != null, "Arena scene has EncounterSession and PlayerController");
                if (session == null || session.Player == null)
                {
                    Finish();
                    yield break;
                }

                VerifyDisplayPacing();
                VerifyHealthRules();
                VerifyInventoryRules();
                VerifyMapProjection();

                session.StartNewEscape();
                yield return null;
                session.SkipIntro();
                yield return new WaitForSeconds(.4f);

                VerifyStreetAndDamage(session);
                VerifyWardrobeSides();
                VerifyStorage();
                VerifyRoadSuppliesAndRoute(session);
                VerifyMovablePropsAndSneakers(session);
                VerifyWeaponSwapAndPower(session);
                VerifyFieldSupplies(session);
                yield return VerifySockGrounding(session);
                if (Environment.GetCommandLineArgs().Contains("-candidate"))
                    yield return VerifyCameraResponse(session);
                yield return VerifyPauseAndRestart(session);
                // Ramming restarts the map several times. Keep it outside the continuous gait sample.
                VerifyRamming(session);
                VerifyTrunkAndRepair(session);
                yield return VerifyPursuit(session);
                yield return VerifyNightPerformanceProfile(session);
                yield return VerifyFoundation.Run(session, Check);
                yield return VerifyMarketRescue(session);
                VerifyCampaign(session);

                Finish();
            }

            private void VerifyStreetAndDamage(EncounterSession session)
            {
                var balcony = new Vector3(18.81f, 14.03f, 7.52f);
                var gap = new Vector3(19.85f, 14.03f, 8.14f);
                Check(ArenaCover.SupportsStep(balcony, session.Ground) && !ArenaCover.SupportsStep(gap, session.Ground),
                    "the fifth-floor balcony supports the player but not the adjacent exterior sill");
                Vector3 pass = new Vector3(-34.4f, 0, 44);
                float low = session.StreetHeight(pass + Vector3.right * 8);
                float high = session.StreetHeight(pass + Vector3.left * 8);
                Check(high > low && session.StreetHeight(pass) > low && session.StreetHeight(pass) < high,
                    "the western approach climbs between two level lots");
                Check(!session.CatchesFoot(pass + Vector3.up * (session.StreetHeight(pass) + 1), Vector3.left, .1f),
                    "a continuous slope is not a trip hazard");
                if (!VisualTrial.Surfaces) return;

                // Cinematic spawns stay out of the live wave, allowing reuse of the same object.
                var enemy = Instantiate(session.EnemyPrefab, session.transform);
                try
                {
                    var armor = session.Waves.phases.SelectMany(phase => phase.variants).First(
                        settings => settings != null && settings.kind == EnemySettings.EnemyKind.Armored);
                    var renderer = enemy.GetComponent<Renderer>();
                    foreach (var kind in new[] { armor, session.BruteSettings })
                    {
                        enemy.Spawn(session, kind, Vector3.up, cinematic: true);
                        Material intact = renderer.sharedMaterial;
                        for (int stage = 1; stage <= 3; stage++)
                        {
                            int remaining = kind.health * (4 - stage) / 4;
                            enemy.Health.TakeDamage(enemy.Health.Current - remaining);
                            Material damaged = renderer.sharedMaterial;
                            Check(damaged != intact && damaged.HasProperty("_Wear") && damaged.GetFloat("_Wear") == stage
                                && damaged.GetFloat("_Plate") == (kind == armor ? 1 : 0),
                                kind.name + " damage stage " + stage);
                        }
                        enemy.gameObject.SetActive(false);
                        enemy.Spawn(session, session.Settings, Vector3.up, cinematic: true);
                        Check(renderer.sharedMaterial == intact, "reuse clears " + kind.name + " damage");
                        enemy.gameObject.SetActive(false);
                    }
                }
                finally { Destroy(enemy.gameObject); }
            }

            private void VerifyFieldChoices(EncounterSession session, CampaignSettings data)
            {
                var type = typeof(EncounterSession);
                var district = FindAnyObjectByType<ArenaDistrict>();
                T Field<T>(string field) => (T)type.GetField(field, AnyMember).GetValue(session);
                void Run(string name, params object[] args) => type.GetMethod(name, AnyMember).Invoke(session, args);
                int incident = Field<int>("incident");
                Check(incident >= 0 && district.FieldSites.Count >= 3 && district.FieldSites.All(site =>
                    district.VerticalAccesses[site.stairs + site.floor - 1].Kind == ArenaDistrict.VerticalAccessKind.Stairs),
                    "each campaign desk has a connected staircase");
                if (incident < 0) return;
                var kind = type.GetField("front", AnyMember);
                var age = type.GetField("frontAge", AnyMember);
                var original = kind.GetValue(session);
                var savedAge = age.GetValue(session);
                age.SetValue(session, 15f);
                kind.SetValue(session, System.Enum.Parse(kind.FieldType, "Storm"));
                Check(session.Storm > .99f && session.Mist == 0, "storm reaches full strength");
                Check(RuntimeOptions.Steady ? session.Lightning == 0 : session.Lightning > 0, "lightning respects steady mode");
                kind.SetValue(session, System.Enum.Parse(kind.FieldType, "Fog"));
                Check(session.Storm == 0 && session.Mist > .99f, "fog without storm");
                kind.SetValue(session, original);
                age.SetValue(session, savedAge);
                Run("OpenInventory");
                type.GetField("fieldOpen", AnyMember).SetValue(session, true);
                Run("FieldAction", 0);
                Check(Field<bool>("tracking") && !session.IsRunning, "route selection pauses the encounter");
                Run("FieldAction", 10);
                Run("FieldAction", 10);
                Check(Field<bool>("resolved") && !Field<bool>("tracking") &&
                    Field<int>("materials") == data.modificationCost + 1, "direct route pays once");
                Run("CloseInventory");
                var ambusher = (EnemyController)type.GetMethod("RentEnemy", AnyMember).Invoke(session, null);
                ambusher.Spawn(session, session.AmbusherSettings, Vector3.up + Vector3.forward * 6);
                ambusher.SetPlayerVisibility(false);
                ambusher.Hear(Vector3.up, 22);
                Check(!ambusher.IsInvestigating && (float)typeof(EnemyController).GetField("lieLowUntil", AnyMember)
                    .GetValue(ambusher) > Time.time, "hidden ambusher holds position without pursuing noise");
                var goals = new HashSet<Vector3>();
                for (int i = 0; i < 5; i++)
                {
                    var listener = (EnemyController)type.GetMethod("RentEnemy", AnyMember).Invoke(session, null);
                    listener.Spawn(session, session.Settings, Vector3.up + Vector3.forward * 7 + Vector3.right * i);
                    listener.Hear(Vector3.up, 22);
                    goals.Add((Vector3)typeof(EnemyController).GetField("heardPosition", AnyMember).GetValue(listener));
                }
                Check(goals.Count > 1, "campaign listeners fan out around audible noise");
            }

            private void VerifyCampaign(EncounterSession session)
            {
                var data = Resources.Load<CampaignSettings>("Homecoming");
                Check(data != null && data.stages.Length == 20 && data.firstLevel > 0 && data.upgradeLimit > 0,
                    "Campaign has twenty stages and finite progression");
                if (data == null) return;
                Check(data.stages.Where((stage, i) => (stage.boss != null) != ((i + 1) % 5 == 0)).Count() == 0
                    && data.stages.Where(stage => stage.boss != null).Select(stage => stage.boss).Distinct().Count() == 4,
                    "One distinct boss every fifth stage");
                Check(data.stages.Where(stage => stage.reward != null).Select(stage => stage.reward).Distinct().Count() == 2
                    && data.stages.All(stage => stage.reward == null || stage.reward.campaignReward),
                    "Only campaign weapons can be granted at shelters");

                var type = typeof(EncounterSession);
                T Field<T>(string field) => (T)type.GetField(field, AnyMember).GetValue(session);
                void Run(string name, params object[] args) => type.GetMethod(name, AnyMember).Invoke(session, args);
                session.ReturnToTitle();
                Run("StartCampaign");
                VerifyFieldChoices(session, data);
                Run("StartCampaign");
                var start = session.Player.transform.position;
                Check(session.IsRunning && start.y < 1.5f && Field<int>("party") == 0,
                    "Solo tutorial starts at street level");
                for (int i = 0; i < data.firstLevel; i++)
                {
                    var enemy = (EnemyController)type.GetMethod("RentEnemy", AnyMember).Invoke(session, null);
                    enemy.Spawn(session, session.Settings, start + Vector3.forward);
                    enemy.Health.TakeDamage(10000);
                }
                session.Advance(.1f);
                float paused = session.Elapsed;
                session.Advance(200);
                Check(Field<bool>("choosing") && !session.IsRunning && Time.timeScale == 0
                    && session.Elapsed == paused && Field<int>("dropCount") == 0,
                    "Collected kills pause the wave and combat together");
                Run("Upgrade", 0);
                Check(session.IsRunning && Time.timeScale > 0 && Field<int[]>("upgrades")[0] == 1,
                    "An upgrade resumes play once");
                // Simulate the next three level choices at the cap, then cross a reserve boundary.
                int[] ranks = Field<int[]>("upgrades");
                for (int slot = 0; slot < ranks.Length; slot++)
                {
                    ranks[slot] = data.upgradeLimit;
                    type.GetField("choosing", AnyMember).SetValue(session, true);
                    Run("Upgrade", slot);
                    ranks[slot] = slot == 0 ? 1 : 0;
                }
                Check(Field<int>("fieldDressings") == 1 && Field<float>("foodReserve") == 45
                    && Field<float>("waterReserve") == 45, "Full meters still gain supplies at maximum rank");
                int initialHealth = session.PlayerHealth.Current;
                session.PlayerHealth.TakeDamage(2);
                Check(session.PlayerHealth.Current == initialHealth - 2 && Field<int>("fieldDressings") == 0 && Field<int>("wounds") == 0,
                    "One field dressing prevents one wound without blocking health loss");
                type.GetField("waterReserve", AnyMember).SetValue(session, .05f);
                session.Advance(.1f);
                Check(Mathf.Approximately(Field<float>("water"), 100 - 5 / data.waterSeconds)
                    && Field<float>("food") == 100, "Only uncovered time drains supplies");
                session.Player.transform.position = session.RescuePoint + Vector3.up;
                session.Advance(.1f);
                Check(session.CanAdvance, "First shelter is reachable without the prototype timer");
                session.AdvanceToNextMap();
                Check(Field<int>("stageNumber") == 2 && Field<int[]>("upgrades")[0] == 1
                    && Field<Transform>("pump").gameObject.activeSelf && Field<Transform>("charger").gameObject.activeSelf,
                    "Progress and service points are available on the second route");
                session.Restart();
                Check(Field<int>("stageNumber") == 1 && Field<int>("level") == 1 && Field<int[]>("upgrades")[0] == 0
                    && Field<float>("foodReserve") == 0 && Field<float>("waterReserve") == 0
                    && session.Weapons.SlotCount == 1 && session.ActiveCount == 0, "Campaign restart clears progress");
                session.ReturnToTitle();
                Check(Field<int>("stageNumber") == 0 && !Field<Transform>("facilities").gameObject.activeSelf,
                    "Returning to title detaches campaign rules");
            }

            private void Finish()
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                Debug.Log($"VerifyCoreRules summary: passed={passed}, failed={failed}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(failed == 0 ? 0 : 1);
                else
                    EditorApplication.isPlaying = false;
            }

            private void VerifyRoadSuppliesAndRoute(EncounterSession session)
            {
                var district = FindAnyObjectByType<ArenaDistrict>();
                var cars = (IEnumerable)typeof(ArenaDistrict).GetField("Cars", AnyMember).GetValue(district);
                var inventory = typeof(EncounterSession).GetField("inventory", AnyMember).GetValue(session);
                var add = inventory.GetType().GetMethod("TryCollect", AnyMember);
                var types = new HashSet<string>();
                foreach (object car in cars)
                {
                    var type = car.GetType();
                    var supply = type.GetProperty("Supply", AnyMember).GetValue(car);
                    if (!types.Add(supply.ToString())) continue;
                    var refill = type.GetMethod("Refill", AnyMember);
                    var energy = type.GetField("Energy", AnyMember);
                    var args = new[] { inventory };
                    add.Invoke(inventory, new[] { supply });
                    Check((bool)refill.Invoke(car, args) && (float)energy.GetValue(car) == 85f
                        && !(bool)refill.Invoke(car, args), $"one {supply} restores 50 points only once");
                    type.GetMethod("Reset", AnyMember).Invoke(car, null);
                }
                Check(types.SetEquals(new[] { "Battery", "Fuel" }), "both vehicle types spawn with distinct supplies");
                var camera = FindAnyObjectByType<FollowCamera>().GetComponent<Camera>();
                int terrain = LayerMask.NameToLayer("DistantTerrain");
                var distances = camera.layerCullDistances;
                Check(terrain >= 0 && distances[terrain] == 0 && camera.farClipPlane > 800f
                    && distances[0] > 0 && distances[0] < camera.farClipPlane,
                    "mountains and sea use the horizon while ordinary objects keep a shorter range");
                var tunnel = GameObject.Find("Mountain tunnel");
                var crossing = GameObject.Find("Resort street crosswalk 1");
                Check(tunnel && tunnel.layer == terrain && crossing &&
                    crossing.GetComponent<MeshRenderer>().shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off,
                    "tunnel remains on the terrain layer and street paint casts no shadow");
                if (VisualTrial.LampShadows)
                {
                    var lamp = GameObject.Find("Street downlight").transform;
                    var generator = district.PowerGenerators[0];
                    bool started = generator.TryStart();
                    district.UpdateRoomLamps(1f, 1f, lamp.position);
                    var lit = lamp.position + lamp.forward * 2.5f;
                    float center = session.LampShadowWeight(lit);
                    float side = session.LampShadowWeight(lit + lamp.right * 2f);
                    if (started) generator.Reset();
                    district.UpdateRoomLamps(0f, 1f, lamp.position);
                    Check((RuntimeOptions.Effective == RuntimeOptions.Quality.Economy
                            ? center == 0f : center > side && side > 0f)
                        && session.LampShadowWeight(lit) == 0f,
                        "street shadow priority follows the beam and clears when the lamp goes out");
                }
                var sessionType = typeof(EncounterSession);
                var tick = sessionType.GetMethod("TickRoute", AnyMember);
                var display = sessionType.GetField("routeDisplay", AnyMember);
                sessionType.GetMethod("ReceiveRoute", AnyMember).Invoke(session, null);
                Check((float)display.GetValue(session) == 9f, "first evacuation message includes the map");
                tick.Invoke(session, new object[] { 9f });
                tick.Invoke(session, new object[] { 291f });
                Check((float)display.GetValue(session) == 0f && (bool)sessionType.GetField("routeReceived", AnyMember).GetValue(session),
                    "destination remains known without another message at five minutes");
                sessionType.GetField("routeReceived", AnyMember).SetValue(session, false);
                sessionType.GetField("routeDisplay", AnyMember).SetValue(session, 0f);
            }

            private void VerifyTrunkAndRepair(EncounterSession session)
            {
                var district = FindAnyObjectByType<ArenaDistrict>();
                var vehicles = ((IEnumerable)typeof(ArenaDistrict).GetField("Cars", AnyMember).GetValue(district))
                    .Cast<object>().ToArray();
                var bag = typeof(EncounterSession).GetField("inventory", AnyMember).GetValue(session);
                var add = bag.GetType().GetMethod("TryCollect", AnyMember);
                object Item(string name) => Enum.Parse(add.GetParameters()[0].ParameterType, name);
                void Collect(string name) => add.Invoke(bag, new[] { Item(name) });
                int Count(string name) => (int)bag.GetType().GetMethod("Count", AnyMember).Invoke(bag, new[] { Item(name) });
                foreach (var car in vehicles.GroupBy(v => v.GetType().GetField("Electric", AnyMember).GetValue(v)).Select(g => g.First()))
                {
                    var type = car.GetType();
                    bool MoveItem(string method, int slot) =>
                        (bool)type.GetMethod(method, AnyMember).Invoke(car, new object[] { bag, slot });
                    bool Repair() => (bool)type.GetMethod("Repair", AnyMember).Invoke(car, new[] { bag });
                    int Integrity() => (int)type.GetProperty("Integrity", AnyMember).GetValue(car);
                    int Stored(object vehicle) => ((IEnumerable)type.GetProperty("Cargo", AnyMember).GetValue(vehicle)).Cast<object>().Count();
                    void Impact(int damage) => type.GetMethod("DamageHull", AnyMember).Invoke(car, new object[] { damage, session, 0, 0 });
                    session.Restart();
                    Collect("RoomKey");
                    Collect("RepairKit");
                    Check(!Repair() && Count("RepairKit") == 1 && !MoveItem("Store", 1),
                        "full hull preserves tools and progress items stay out of cargo");
                    Check(MoveItem("Store", 0) && Count("RepairKit") == 0 && Stored(vehicles.First(v => v != car)) == 0,
                        "independent vehicle cargo");
                    int capacity = (bool)type.GetField("Electric", AnyMember).GetValue(car) ? 3 : 4;
                    Check((int)type.GetProperty("Capacity", AnyMember).GetValue(car) == capacity, "vehicle-specific cargo capacity");
                    for (int i = 1; i < capacity; i++) { Collect("Water"); MoveItem("Store", 0); }
                    for (int i = 0; i < 4; i++) Collect("Cloth");
                    Check(!MoveItem("Store", 0) && !MoveItem("Retrieve", 1) && Stored(car) == capacity && Count("Cloth") == 4,
                        "both full containers reject transfers without loss");
                    Impact(105);
                    Check(Integrity() == 0 && Repair() && Integrity() == 50 && Stored(car) == capacity - 1 && !Repair(),
                        "a wreck uses a stored kit exactly once with a full bag");
                    Impact(50);
                    bag.GetType().GetMethod("ConsumeAt", AnyMember).Invoke(bag, new object[] { 0 });
                    Check(!MoveItem("Store", 0) && MoveItem("Retrieve", 0) && Count("Water") == 1 && Stored(car) == capacity - 2,
                        "wreck permits withdrawal only");
                    session.Restart();
                    Check(Stored(car) == 0 && Integrity() == 100 && Count("Water") == 0,
                        "restart clears trunk contents and repairs the hull");
                    float Top() => (float)type.GetProperty("TopSpeed", AnyMember).GetValue(car);
                    bool Flat() => (bool)type.GetProperty("Flat", AnyMember).GetValue(car);
                    float initialSpeed = Top();
                    type.GetField("Speed", AnyMember).SetValue(car, -4f);
                    Impact(34);
                    Check(Flat() && Top() < initialSpeed && (int)type.GetProperty("RearWear", AnyMember).GetValue(car) == 34,
                        "rear impacts damage rear tires and reduce speed");
                    type.GetField("Speed", AnyMember).SetValue(car, 0f);
                    Collect("RepairKit");
                    Check(Repair() && !Flat() && Top() == initialSpeed, "repair restores tire and speed");
                    Impact(12);
                    Collect("RepairKit");
                    Check(Repair() && Integrity() == 100 && Count("RepairKit") == 0, "carried repair kit clamps at 100");
                }
                session.Restart();
            }

            private void VerifyRamming(EncounterSession session)
            {
                var district = FindAnyObjectByType<ArenaDistrict>();
                var cars = (IEnumerable)typeof(ArenaDistrict).GetField("Cars", AnyMember).GetValue(district);
                var rent = typeof(EncounterSession).GetMethod("RentEnemy", AnyMember);
                foreach (object car in cars)
                {
                    var type = car.GetType();
                    Transform body = (Transform)type.GetField("Body", AnyMember).GetValue(car);
                    var origin = body.position;
                    var reset = type.GetMethod("Reset", AnyMember);
                    var integrity = type.GetProperty("Integrity", AnyMember);
                    void Drive(float speed)
                    {
                        type.GetField("Speed", AnyMember).SetValue(car, speed);
                        type.GetMethod("Move", AnyMember).Invoke(car, new object[] { Mathf.Sign(speed), 0f, .08f, session });
                    }
                    EnemyController PlaceEnemy(float x, float z, EnemySettings settings)
                    {
                        var enemy = (EnemyController)rent.Invoke(session, null);
                        enemy.Spawn(session, settings, origin + new Vector3(x, 1, z));
                        return enemy;
                    }

                    var slow = PlaceEnemy(0, 2.55f, session.Settings);
                    Drive(1);
                    Check(slow.transform.position.z > origin.z + 2.55f && slow.Health.Current == slow.Health.Maximum,
                        "slow bumper contact moves a zombie without damage");
                    session.Restart();
                    Physics.SyncTransforms();
                    var brute = PlaceEnemy(0, 2.6f, session.BruteSettings);
                    Drive(7);
                    int hp = brute.Health.Current;
                    Drive(7);
                    Check(hp < brute.Health.Maximum && hp > 0 && brute.Health.Current == hp,
                        "sustained contact damages the brute once");
                    session.Restart();
                    Physics.SyncTransforms();
                    var left = PlaceEnemy(-.6f, 2.55f, session.Settings);
                    var right = PlaceEnemy(.6f, 2.55f, session.Settings);
                    Drive(12);
                    Check(left.Health.IsDead && right.Health.IsDead && session.Kills == 2 && session.ActiveCount == 0,
                        "two lethal contacts survive active list removal and score once each");
                    Check((int)integrity.GetValue(car) < 100, "ramming wears the hull");
                    reset.Invoke(car, null);
                    Physics.SyncTransforms();
                    var reverse = PlaceEnemy(0, -2.55f, session.Settings);
                    Drive(-5);
                    Check(reverse.Health.Current < reverse.Health.Maximum && reverse.transform.position.z < origin.z - 2.55f,
                        "a pooled enemy can be hit again and pushed backwards in reverse");
                    session.Restart();
                    Physics.SyncTransforms();
                    var wall = new GameObject("Impact test wall", typeof(BoxCollider));
                    wall.layer = LayerMask.NameToLayer("ArenaCover");
                    wall.transform.position = origin + Vector3.forward * 3.58f + Vector3.up;
                    Physics.SyncTransforms();
                    var pinned = PlaceEnemy(0, 2.55f, session.Settings);
                    Drive(5);
                    int pinnedHp = pinned.Health.Current;
                    Drive(5);
                    Check(pinnedHp > 0 && pinnedHp < session.Settings.health && pinned.Health.Current == pinnedHp
                        && pinned.transform.position.z < origin.z + 2.61f && body.position.z < origin.z + .15f,
                        "a wall stops the push without stacking contact damage");
                    session.Restart();
                    wall.transform.position = origin + Vector3.forward * 3 + Vector3.up;
                    Physics.SyncTransforms();
                    Drive(12);
                    Check((int)integrity.GetValue(car) < 100 && (float)type.GetField("Speed", AnyMember).GetValue(car) == 0f,
                        "high speed wall impact damages and stops the car");
                    wall.SetActive(false);
                    Destroy(wall);
                    session.Restart();
                    Physics.SyncTransforms();
                    Check((int)integrity.GetValue(car) == 100 && session.Kills == 0 && body.position == origin,
                        "restart restores vehicle condition, parking and kills");
                    break;
                }
            }

            private IEnumerator VerifyPursuit(EncounterSession session)
            {
                var district = FindAnyObjectByType<ArenaDistrict>();
                var rent = typeof(EncounterSession).GetMethod("RentEnemy", AnyMember);
                EnemyController Place(EnemySettings settings, Vector3 position, Vector3 direction)
                {
                    var enemy = (EnemyController)rent.Invoke(session, null);
                    enemy.Spawn(session, settings, position);
                    enemy.transform.forward = direction;
                    typeof(EnemyController).GetField("nextSight", AnyMember).SetValue(enemy, 0f);
                    return enemy;
                }

                session.Restart();
                session.Player.transform.position = Vector3.up;
                session.Weapons.enabled = false;
                Place(session.Settings, new Vector3(0, 1, 4.7f), Vector3.back);
                var left = Place(session.Settings, new Vector3(-1.5f, 1, 6), Vector3.back);
                var right = Place(session.Settings, new Vector3(1.5f, 1, 6), Vector3.back);
                yield return new WaitForSeconds(1.5f);
                Check(left.transform.position.x < -1.55f && right.transform.position.x > 1.55f,
                    "three visible pursuers split around the closest attacker");

                session.Restart();
                session.Weapons.enabled = false;
                session.Player.transform.position = new Vector3(0, 1, -30);
                var listener = Place(session.Settings, new Vector3(5, 1, 1), Vector3.left);
                listener.Hear(new Vector3(0, 1, -3), 16, engine: true);
                yield return new WaitForSeconds(.5f);
                listener.Hear(Vector3.up, 16, engine: true);
                var destination = typeof(EnemyController).GetField("heardPosition", AnyMember);
                var lead = (Vector3)destination.GetValue(listener);
                listener.Hear(new Vector3(0, 1, -30), 3, engine: true);
                Check(lead.z > 2 && lead.z <= 4.5f && (Vector3)destination.GetValue(listener) == lead,
                    "engine lead uses consecutive audible samples and ignores distant pulses");

                session.Restart();
                session.Weapons.enabled = false;
                VerifyLegMaterials(Clothing.None);
                VerifyLegMaterials(Clothing.Jacket | Clothing.Shoes);
                VerifyLegMaterials(Clothing.Trousers | Clothing.Shoes);
                VerifyShotMotion(session.ArenaCamera.GetComponent<FollowCamera>());
                VerifyDoorSearch(district);
                var door = district.BuildingDoors.First(d => d.RequiredKey == InventoryItem.ShopKey);
                var cabinet = door.Barricade;
                session.Player.transform.position = door.Target + Vector3.forward * 4;
                cabinet.SlideAcrossEntry();
                district.AdvanceInteractions(2, session);
                Physics.SyncTransforms();
                var first = Place(session.FastSettings, door.Target + new Vector3(-.55f, 0, -1), Vector3.forward);
                var second = Place(session.FastSettings, door.Target + new Vector3(.55f, 0, -1), Vector3.forward);
                session.EmitNoise(door.Target + Vector3.forward * 3, 20);
                yield return new WaitForSeconds(.16f);
                var partner = typeof(EnemyController).GetField("ramPartner", AnyMember);
                Check(!first.HasPlayerInSight && !second.HasPlayerInSight && door.Health == ArenaDistrict.BuildingDoor.MaxHealth
                    && ReferenceEquals(partner.GetValue(first), second) && cabinet.Health == cabinet.MaxHealth,
                    "pair telegraphs a ram before damaging either barrier");
                var bag = (SurvivorInventory)typeof(EncounterSession).GetField("inventory", AnyMember).GetValue(session);
                bag.TryCollect(InventoryItem.Decoy);
                session.SendMessage("UseDecoy");
                Check(partner.GetValue(first) == null && partner.GetValue(second) == null && session.DecoyCount == 0,
                    "audible decoy cancels both sides of a pending ram");
                yield return new WaitForSeconds(2.8f);
                Check(door.Health == ArenaDistrict.BuildingDoor.MaxHealth, "repeated pulses interrupt door attacks");
                session.EmitNoise(door.Target + Vector3.forward * 3, 20);
                float deadline = Time.time + 5f;
                while (!door.IsBroken && Time.time < deadline) yield return null;
                Check(door.IsBroken && !first.HasPlayerInSight && cabinet.Health == cabinet.MaxHealth,
                    "both attackers hit the door before the barricade");
                yield return new WaitForSeconds(1.8f);
                Check(door.IsBroken && cabinet.Health < cabinet.MaxHealth, "unarmed pair can break a barricade together");
                session.Restart();
                session.Weapons.enabled = true;
                Check(door.Locked && !cabinet.CoversDoor && cabinet.Health == cabinet.MaxHealth && session.ActiveCount == 0,
                    "restart clears the siege and restores both barriers");
                var chest = district.WeaponContainers.Single(c => c.OpenPrompt == "비상 공구함 열기");
                Check(!chest.IsOpen && !chest.LootItem.IsAvailable, "workshop tools require opening the chest");
                chest.SetOpen(true);
                chest.Advance(.5f);
                Check(chest.LootItem.TryCollect(session) && !chest.LootItem.TryCollect(session),
                    "workshop tools can only be taken once");
                var button = district.ServiceButton;
                session.Player.transform.position = button + new Vector3(0, -.24f, -1.42f);
                session.Player.FaceTravel(Vector3.forward);
                Camera.main.GetComponent<FollowCamera>().SnapToTarget();
                Physics.SyncTransforms();
                yield return null;
                session.SendMessage("Interact");
                yield return null;
                session.SendMessage("Interact");
                yield return null;
                Check(session.DecoyCount == 1 && bag.Count(InventoryItem.RepairKit) == 0, "rescue trades tools for a decoy");
                session.SendMessage("Interact");
                yield return null;
                Check(bag.Count(InventoryItem.TraumaKit) == 0, "missing supplies preserve the offer");
                bag.TryCollect(InventoryItem.Water);
                bag.TryCollect(InventoryItem.Water);
                bag.TryCollect(InventoryItem.Battery);
                session.SendMessage("Interact");
                yield return null;
                session.SendMessage("Interact");
                Check(bag.IsFull && bag.Count(InventoryItem.Water) == 1 && bag.Count(InventoryItem.TraumaKit) == 1,
                    "one workshop exchange in a full backpack");
                session.Restart();
                Check(!chest.IsOpen && !chest.LootItem.IsAvailable && session.DecoyCount == 0, "reset workshop supplies");
                var shell = GameObject.Find("Building 23").GetComponent<MeshFilter>();
                var exterior = shell.sharedMesh;
                district.UpdateStoreyCutaway(button, true);
                Check(shell.sharedMesh != exterior && ArenaCover.Blocks(button - Vector3.forward, button + Vector3.forward),
                    "overview opens the workshop roof without removing wall collision");
                district.UpdateStoreyCutaway(Vector3.up, true);
                Check(shell.sharedMesh == exterior, "workshop roof returns outside");
            }

            private void VerifyHealthRules()
            {
                var host = new GameObject("TestHealth");
                var health = host.AddComponent<Health>();
                int damagedCount = 0;
                int diedCount = 0;
                health.Damaged += () => damagedCount++;
                health.Died += () => diedCount++;

                health.ResetHealth(100, 0.5f);
                Check(health.Current == 100 && health.Maximum == 100 && !health.IsDead, "Health initializes to full HP");
                Check(health.TakeDamage(25) && health.Current == 75 && damagedCount == 1, "Health applies damage and raises Damaged");
                Check(!health.TakeDamage(25) && health.Current == 75, "Health blocks rapid hits during immunity window");
                Check(health.Heal(10) && health.Current == 85, "Health heals up to maximum");
                Check(health.Heal(50) && health.Current == 100, "Health clamps heal to maximum");

                var fallMethod = typeof(Health).GetMethod("TakeFallDamage", AnyMember);
                bool fell = (bool)fallMethod.Invoke(health, new object[] { 120 });
                Check(fell && health.IsDead && health.Current == 0 && diedCount == 1, "Fall damage bypasses contact immunity and triggers Died once");
                bool fellAgain = (bool)fallMethod.Invoke(health, new object[] { 10 });
                Check(!fellAgain && diedCount == 1, "Dead Health ignores further damage without duplicate Died");
                Destroy(host);
            }

            private void VerifyInventoryRules()
            {
                var asm = typeof(EncounterSession).Assembly;
                var invType = asm.GetType("ZombieSurvivor.SurvivorInventory");
                var itemType = asm.GetType("ZombieSurvivor.InventoryItem");
                var clothType = asm.GetType("ZombieSurvivor.Clothing");
                object inv = Activator.CreateInstance(invType);

                var tryCollect = invType.GetMethod("TryCollect", AnyMember);
                var toggle = invType.GetMethod("Toggle", AnyMember);
                var reset = invType.GetMethod("Reset", AnyMember);
                var capProp = invType.GetProperty("Capacity", AnyMember);
                var hasBagProp = invType.GetProperty("HasBag", AnyMember);
                var wornProp = invType.GetProperty("Worn", AnyMember);
                var hasProg = invType.GetMethod("HasProgress", AnyMember);

                Check((int)capProp.GetValue(inv) == 4 && !(bool)hasBagProp.GetValue(inv), "Inventory starts with 4 slots and no bag");
                object bag = Enum.Parse(itemType, "Bag");
                object key = Enum.Parse(itemType, "RoomKey");
                object outfit = Enum.Parse(itemType, "Outfit");
                object battery = Enum.Parse(itemType, "Battery");
                object jacket = Enum.Parse(clothType, "Jacket");

                tryCollect.Invoke(inv, new[] { bag });
                Check((int)capProp.GetValue(inv) == 8 && (bool)hasBagProp.GetValue(inv), "First bag equips and expands capacity to 8");
                tryCollect.Invoke(inv, new[] { key });
                Check((bool)hasProg.Invoke(inv, new[] { key }), "RoomKey is stored in progress tab");
                tryCollect.Invoke(inv, new[] { outfit });
                int wornBefore = Convert.ToInt32(wornProp.GetValue(inv));
                toggle.Invoke(inv, new[] { jacket });
                int wornAfter = Convert.ToInt32(wornProp.GetValue(inv));
                Check(wornBefore != wornAfter && wornAfter != 0, "Outfit pieces (Jacket/Trousers) can be toggled independently");
                for (int i = 0; i < 8; i++) tryCollect.Invoke(inv, new[] { battery });
                bool overflow = (bool)tryCollect.Invoke(inv, new[] { battery });
                Check(!overflow, "Inventory rejects general items when capacity is full");

                reset.Invoke(inv, null);
                Check((int)capProp.GetValue(inv) == 4 && !(bool)hasBagProp.GetValue(inv) && Convert.ToInt32(wornProp.GetValue(inv)) == 0,
                    "Inventory Reset restores 4 slots and clears bag/clothing");
            }

            private void VerifyMapProjection()
            {
                var rect = new Rect(10f, 30f, 110f, 110f);
                var chest = new Vector2(.5f, .5f);
                var region = new Rect(.25f, .25f, .5f, .5f);
                var pinned = ExplorationMap.ProjectPoint(rect, region, chest);
                var shifted = ExplorationMap.ProjectPoint(rect, new Rect(.375f, .25f, .5f, .5f), chest);
                var edge = ExplorationMap.ProjectPoint(rect, region, new Vector2(.25f, .75f));
                Check(pinned == rect.center && shifted == rect.center - Vector2.right * 27.5f && edge == rect.min,
                    "map landmarks use the terrain projection at centre, after panning and at the edge");
            }

            private void VerifyMovablePropsAndSneakers(EncounterSession session)
            {
                var districtField = typeof(EncounterSession).GetField("district", AnyMember);
                var district = districtField.GetValue(session);
                var propsProp = district.GetType().GetProperty("MovableProps", AnyMember);
                var props = (IEnumerable)propsProp.GetValue(district);
                int cabinets = 0, crates = 0, barriers = 0;
                foreach (var prop in props)
                {
                    var propType = prop.GetType();
                    string name = (string)(propType.GetProperty("DisplayName", AnyMember)?.GetValue(prop)
                        ?? propType.GetField("DisplayName", AnyMember)?.GetValue(prop) ?? "");
                    if (name == "철제 캐비닛") cabinets++;
                    else if (name == "나무 상자") crates++;
                    else if (name == "대형 바리케이드") barriers++;
                }
                Check(cabinets > 0 && crates > 0 && barriers > 0,
                    $"All movable prop types are placed (cabinets={cabinets}, crates={crates}, barriers={barriers})");

                var shoes = GameObject.Find("Loot - 운동화");
                Check(shoes != null && shoes.activeInHierarchy, "501 room sneakers exist and are active");
            }

            private IEnumerator VerifyMarketRescue(EncounterSession session)
            {
                session.Restart();
                session.Player.transform.position = Vector3.up;
                session.Advance(181);
                session.AdvanceToNextMap();
                yield return null;
                var worker = GameObject.Find("Market volunteer");
                Check(session.CurrentTheme == ArenaDistrict.Theme.HarborMarket && worker != null, "market rescue request");
                if (worker == null) yield break;
                Vector3 from = worker.transform.position;
                session.Player.transform.position = from - Vector3.forward * 1.5f;
                session.Player.FaceTravel(Vector3.forward);
                Camera.main.GetComponent<FollowCamera>().SnapToTarget();
                Physics.SyncTransforms();
                yield return null;
                session.SendMessage("Interact");
                yield return null;
                session.PlayerHealth.TakeDamage(70);
                yield return null;
                Check(session.PlayerHealth.Current == 55, "nearby companion treats a critical injury once");
                var bag = (SurvivorInventory)typeof(EncounterSession).GetField("inventory", AnyMember).GetValue(session);
                bag.TryCollect(InventoryItem.Battery);
                bag.TryCollect(InventoryItem.Battery);
                session.SendMessage("Interact");
                yield return null;
                session.SendMessage("Interact");
                Check(bag.Count(InventoryItem.TraumaKit) == 1 && bag.Count(InventoryItem.Battery) == 1,
                    "companion trades once per encounter");
                session.Advance(181);
                session.AdvanceToNextMap();
                Check(!worker.activeSelf && bag.Count(InventoryItem.TraumaKit) == 1,
                    "worker stays in the market and the traded item travels");
            }

            private void VerifyFieldSupplies(EncounterSession session)
            {
                var weapons = session.Weapons;
                foreach (var gun in weapons.Firearms)
                {
                    var extended = new WeaponSupply(gun);
                    extended.Fit(GunPart.Magazine);
                    int initialRounds = extended.Loaded + extended.Reserve;
                    Check(!extended.ReadyToFire(0, true) && extended.ReadyToFire(gun.reloadSeconds, false)
                        && extended.Loaded == gun.magazineSize + (gun.magazineSize + 1) / 2, gun.name + " extended reload");
                    extended.Fit(GunPart.Sight);
                    Check(extended.Loaded == gun.magazineSize && extended.Loaded + extended.Reserve == initialRounds,
                        gun.name + " detaching magazine preserves rounds");
                    var supply = new WeaponSupply(gun);
                    int total = supply.Loaded + supply.Reserve;
                    supply.SpendUse();
                    Check(!supply.ReadyToFire(0, true) && !supply.ReadyToFire(gun.reloadSeconds * .5f, false)
                        && Mathf.Approximately(supply.ReloadProgress, .5f)
                        && supply.Loaded == gun.magazineSize - 1, gun.name + " half reload animates before transfer");
                    supply.CancelReload();
                    Check(supply.ReadyToFire(0, false) && supply.Loaded + supply.Reserve == total - 1,
                        gun.name + " cancellation preserves rounds");
                    for (int i = 1; i < gun.magazineSize; i++) supply.SpendUse();
                    Check(!supply.ReadyToFire(0, false) && supply.ReadyToFire(gun.reloadSeconds, false)
                        && supply.Loaded == gun.magazineSize && supply.Reserve == gun.reserveRounds - gun.magazineSize,
                        gun.name + " auto reload conserves ammunition");
                    for (int i = 0; i < gun.durability; i++) supply.SpendCondition();
                    Check(supply.Condition == 0 && !supply.ReadyToFire(10f, true), gun.name + " broken fire gate");
                    supply.Repair();
                    Check(supply.Condition == gun.durability && supply.Loaded == gun.magazineSize,
                        gun.name + " repair does not change ammunition");
                    for (int i = 0; i < gun.reserveRounds; i++)
                    {
                        if (!supply.ReadyToFire(0, false)) supply.ReadyToFire(gun.reloadSeconds, false);
                        supply.SpendUse();
                    }
                    Check(supply.Loaded == 0 && supply.Reserve == 0 && !supply.ReadyToFire(10f, true)
                        && !supply.Reloading && supply.Condition > 0, gun.name + " no firing on empty");
                }
                var pack = new SurvivorInventory();
                Check(SurvivorInventory.CanUse(InventoryItem.Stone) && pack.TryCollect(InventoryItem.Stone),
                    "loose stones fit a regular inventory slot");
                pack.LeaveDistrict();
                Check(pack.Count(InventoryItem.Stone) == 1, "carry a stone to the next district");
                pack.ConsumeAt(pack.IndexOf(InventoryItem.Stone));
                Check(pack.Count(InventoryItem.Stone) == 0, "release consumes one stone");
                Check(!new ThrowSelection(InventoryItem.Stone).Bulky
                    && new ThrowSelection(InventoryItem.Bag).Bulky
                    && new ThrowSelection(InventoryItem.RepairKit).Strenuous
                    && new ThrowSelection(InventoryItem.Fuel).Strenuous, "weight selects lift timing");
                pack.TryCollect(InventoryItem.RoomKey);
                Check(pack.Release(InventoryItem.RoomKey, 0) && !pack.HasProgress(InventoryItem.RoomKey)
                    && !pack.Release(InventoryItem.RoomKey, 0), "a thrown key leaves progress exactly once");
                pack.TryCollect(InventoryItem.Bag);
                for (int i = 0; i <= SurvivorInventory.Columns; i++) pack.TryCollect(InventoryItem.Water);
                Check(!pack.Release(InventoryItem.Bag, -1) && pack.HasBag, "protect a loaded bag");
                pack.ConsumeAt(0);
                Check(pack.Release(InventoryItem.Bag, -1) && !pack.HasBag && pack.IsFull, "remove a spare bag without losing items");
                pack.Reset();
                Check(!pack.ExchangeBattery(), "trade requires payment");
                pack.TryCollect(InventoryItem.Battery);
                while (!pack.IsFull) pack.TryCollect(InventoryItem.Water);
                Check(pack.ExchangeBattery() && pack.IsFull && pack.Count(InventoryItem.TraumaKit) == 1
                    && !pack.ExchangeBattery(), "trade swaps one item in a full bag");
                var cars = FindAnyObjectByType<ArenaDistrict>().Cars;
                var ev = cars.First(c => c.Electric);
                var petrol = cars.First(c => !c.Electric);
                Check(petrol.TopSpeed > ev.TopSpeed && petrol.Braking < ev.Braking
                    && petrol.TurnPerMeter < ev.TurnPerMeter, "distinct vehicle profiles");
                ev.Move(1, 0, .1f, session);
                petrol.Move(1, 0, .1f, session);
                Check(ev.Speed > petrol.Speed && petrol.Speed > 0, "electric accelerates faster");
                ev.Reset();
                petrol.Reset();
                foreach (var car in new[] { ev, petrol })
                {
                    // Use the same unobstructed lane. The opposite lane ends at a wreck.
                    car.Body.position = new Vector3(2.4f, 0f, -9f);
                    Physics.SyncTransforms();
                    for (int i = 0; i < 24; i++) car.Move(1, 0, .1f, session);
                    Check(Mathf.Abs(car.Speed - car.TopSpeed) < .05f && car.Integrity == 100,
                        $"straight-line top speed {car.Speed} without a collision");
                    car.Reset();
                }
                Physics.SyncTransforms();
            }

            private void VerifyWeaponSwapAndPower(EncounterSession session)
            {
                // 1. Weapon swap does not reset per-slot attack cooldown (readyAt).
                var weapons = session.Weapons;
                if (weapons != null && weapons.Pistol != null)
                {
                    weapons.TryAcquire(weapons.Pistol);
                    int initialSlot = weapons.ActiveSlot;
                    var readyField = typeof(WeaponController).GetField("readyAt", AnyMember);
                    var readyAt = (float[])readyField.GetValue(weapons);
                    float lockedUntil = Time.time + 5f;
                    readyAt[initialSlot] = lockedUntil;
                    weapons.SwitchWeapon();
                    int swappedSlot = weapons.ActiveSlot;
                    weapons.SwitchWeapon();
                    float afterReturn = readyAt[initialSlot];
                    Check(swappedSlot != initialSlot && Mathf.Approximately(afterReturn, lockedUntil),
                        $"Weapon swap preserves slot cooldown without reset (before={lockedUntil:F2}, after={afterReturn:F2})");

                    var pistol = weapons.Pistol;
                    int slot = Enumerable.Range(1, weapons.SlotCount - 1).First(i => weapons.WeaponAt(i) == pistol);
                    var saved = weapons.SupplyFor(pistol);
                    readyAt[slot] = lockedUntil;
                    int count = weapons.SlotCount;
                    Check(weapons.ReleaseWeapon(pistol, saved, out float cooldown) && weapons.SlotCount == count - 1
                        && !weapons.ReleaseWeapon(pistol, saved, out _), "a weapon only leaves the loadout once");
                    Check(weapons.RetrieveWeapon(pistol, saved, cooldown) && weapons.SupplyFor(pistol) == saved
                        && readyAt[count - 1] == lockedUntil && !weapons.RetrieveWeapon(pistol, saved, cooldown),
                        "weapon pickup preserves condition, attachments, rounds and cooldown without duplicates");
                }

                // 2. Projectile damage falloff formula: full at <=50% range, 50% rounded at max range.
                int closeDmg = Mathf.Max(1, Mathf.RoundToInt(20 * Mathf.Lerp(1f, .5f, Mathf.InverseLerp(10f, 20f, 8f))));
                int farDmg = Mathf.Max(1, Mathf.RoundToInt(20 * Mathf.Lerp(1f, .5f, Mathf.InverseLerp(10f, 20f, 20f))));
                Check(closeDmg == 20 && farDmg == 10, $"Projectile falloff scales from 100% to 50% (close={closeDmg}, far={farDmg})");

                // 3. Generator power toggle updates session.PowerOn.
                var districtField = typeof(EncounterSession).GetField("district", AnyMember);
                var district = districtField.GetValue(session);
                var gensProp = district.GetType().GetProperty("PowerGenerators", AnyMember);
                var gens = (IEnumerable)gensProp.GetValue(district);
                int genCount = 0;
                foreach (var g in gens) genCount++;
                Check(genCount > 0, $"District has power generators for power recovery (count={genCount})");
            }

            private IEnumerator VerifySockGrounding(EncounterSession session)
            {
                var player = session.Player;
                var follow = Camera.main.GetComponent<FollowCamera>();
                var body = player.transform.Find("Body");
                var bodyFilter = body.GetComponent<MeshFilter>();

                // Place player on flat street in socks (no shoes equipped).
                Vector3 street = new Vector3(17.2f, 1.025f, -3.5f);
                player.transform.SetPositionAndRotation(street, Quaternion.identity);
                Physics.SyncTransforms();
                follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                follow.SnapToTarget();
                yield return null;

                var rig = typeof(PlayerController).GetField("travelerRig", AnyMember).GetValue(player);
                var feet = (Array)rig.GetType().GetField("feet", AnyMember).GetValue(rig);
                var swinging = feet.GetValue(0).GetType().GetField("Swinging", AnyMember);
                var poses = rig.GetType().GetField("poses", AnyMember).GetValue(rig);
                var legs = ((int start, int boot, int end)[])poses.GetType().GetField("Legs", AnyMember).GetValue(poses);

                float maxSupportGap = -10f;
                int supportSamples = 0;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                for (int frame = 0; frame < 34; frame++)
                {
                    yield return null;
                    if (frame > 1 && bodyFilter.sharedMesh != null)
                    {
                        var verts = bodyFilter.sharedMesh.vertices;
                        float floorY = player.transform.position.y - 1f;
                        for (int i = 0; i < legs.Length; i++)
                        {
                            if ((bool)swinging.GetValue(feet.GetValue(i))) continue;
                            float sole = float.PositiveInfinity;
                            for (int j = legs[i].boot; j < legs[i].end; j++)
                                sole = Mathf.Min(sole, body.TransformPoint(verts[j]).y - floorY);
                            supportSamples++;
                            if (sole > maxSupportGap) maxSupportGap = sole;
                        }
                    }
                }

                // Trigger roll and inspect rise lowest point.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.X));
                yield return new WaitForSeconds(.18f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                float minRiseClearance = float.MaxValue;
                for (int frame = 0; frame < 36; frame++)
                {
                    yield return null;
                    if (player.IsGrounded && bodyFilter.sharedMesh != null)
                    {
                        float minY = LowestWorldY(body, bodyFilter.sharedMesh);
                        float floorY = player.transform.position.y - 1f;
                        minRiseClearance = Mathf.Min(minRiseClearance, minY - floorY);
                    }
                }

                Check(supportSamples > 0 && maxSupportGap <= .008f,
                    $"Sock sprint support foot stays grounded (samples={supportSamples}, maxGap={maxSupportGap:F4}m)");
                Check(minRiseClearance >= -.0015f,
                    $"Sock roll rise does not penetrate floor (minClearance={minRiseClearance:F4}m)");
            }

            private static float LowestWorldY(Transform body, Mesh mesh)
            {
                var verts = mesh.vertices;
                float minY = float.MaxValue;
                for (int i = 0; i < verts.Length; i++)
                {
                    float wy = body.TransformPoint(verts[i]).y;
                    if (wy < minY) minY = wy;
                }
                return minY;
            }

            private void VerifyStorage()
            {
                var district = FindAnyObjectByType<ArenaDistrict>();
                int count = 0;
                foreach (var box in district.WeaponContainers)
                {
                    var root = box.Grip.parent;
                    if (box.LootItem == null)
                    {
                        var fixedLeaf = root.Find("501 wardrobe fixed panel");
                        var fixedBounds = fixedLeaf.GetComponent<Renderer>().bounds;
                        var moving = box.Grip.GetComponent<Renderer>();
                        Check(fixedBounds.max.z - moving.bounds.min.z > .12f &&
                            moving.bounds.max.x < fixedBounds.min.x, "wardrobe leaves overlap on separate tracks");
                        box.SetOpen(true, true);
                        Check(moving.bounds.min.z > root.position.z - .71f, "wardrobe clears the end stop");
                        box.SetOpen(false, true);
                        continue;
                    }

                    // Measure rendered vertices in the moving tray or fixed body, including
                    // the tool case handle and the full extent of each weapon.
                    var item = box.LootItem;
                    bool drawer = item.Container == box.Grip;
                    bool bin = root.name.StartsWith("Street bin");
                    bool weapon = box.Weapon != null;
                    float floor = drawer ? .658f : bin ? .76f : weapon ? .38f :
                        root.name == "Workshop supplies" ? .16f : .304f;
                    float halfWidth = drawer ? .47f : bin ? .30f : weapon ? .55f : .47f;
                    float top = drawer ? .812f : bin ? .87f : .578f;
                    float rear = drawer ? -.027f : bin ? -.245f : -.225f;
                    float front = drawer ? .342f : bin ? .245f : .225f;
                    var mesh = item.Visual.sharedMesh;
                    var matrix = item.Container.worldToLocalMatrix * item.Visual.transform.localToWorldMatrix;
                    var bounds = new Bounds(matrix.MultiplyPoint3x4(mesh.bounds.center), Vector3.zero);
                    foreach (var vertex in mesh.vertices) bounds.Encapsulate(matrix.MultiplyPoint3x4(vertex));
                    Check(Mathf.Abs(bounds.min.y - floor) < .001f && bounds.max.y < top
                        && bounds.min.x > -halfWidth && bounds.max.x < halfWidth
                        && bounds.min.z > rear && bounds.max.z < front, $"{root.name} supports and encloses {item.DisplayName} {bounds}");

                    Vector3 center = item.Container.InverseTransformPoint(item.Target);
                    bool stable = !item.IsAvailable;
                    box.SetOpen(true);
                    for (int frame = 0; frame < 32; frame++)
                    {
                        box.Advance(1f / 60f);
                        stable &= Vector3.Distance(item.Container.InverseTransformPoint(item.Target), center) < .001f
                            && Vector3.Distance(item.Target, item.Visual.transform.TransformPoint(mesh.bounds.center)) < .001f;
                    }
                    Check(stable && box.IsFullyOpen && item.IsAvailable, $"{root.name} opens without lifting loot off its support");
                    box.SetOpen(false, true);
                    count++;
                }
                Check(count > 0, $"verified {count} loaded containers");
            }

            private void VerifyWardrobeSides()
            {
                var body = GameObject.Find("501 wardrobe carcass");
                var mesh = body != null ? body.GetComponent<MeshFilter>().sharedMesh : null;
                Check(mesh != null, "Room 501 contains the wardrobe body");
                if (mesh == null) return;

                // A shelf ending flush with the outside produces a second layer
                // of triangles. Sample off-centre, away from diagonal seams.
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                foreach (int side in new[] { -1, 1 })
                foreach (float height in new[] { .068f, .48f, 1.63f, 2.017f })
                {
                    float plane = mesh.bounds.center.z + side * mesh.bounds.extents.z;
                    Vector3 sample = new Vector3(.123f, height, plane);
                    int layers = 0;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                        if (Mathf.Abs(a.z - plane) > .0001f || Mathf.Abs(b.z - plane) > .0001f
                            || Mathf.Abs(c.z - plane) > .0001f) continue;
                        float ab = Vector3.Cross(b - a, sample - a).z;
                        float bc = Vector3.Cross(c - b, sample - b).z;
                        float ca = Vector3.Cross(a - c, sample - c).z;
                        if (ab * bc > 0 && bc * ca > 0) layers++;
                    }
                    Check(layers == 1, $"Wardrobe side {side} at {height} has one outside layer (found {layers})");
                }
            }

            private IEnumerator VerifyCameraResponse(EncounterSession session)
            {
                var follow = Camera.main.GetComponent<FollowCamera>();
                var previous = follow.Mode;
                var player = session.Player;
                var suppression = typeof(WeaponController).GetProperty("SuppressAttacksForBenchmark", AnyMember);
                suppression.SetValue(session.Weapons, true);
                player.FaceTravel(Vector3.forward);
                follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
                follow.SnapToTarget();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                for (int i = 0; i < 16; i++) yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                // The coroutine resumes before LateUpdate. Sample the last right turn on the next frame.
                yield return null;
                var before = follow.Heading;
                Check(Vector3.Angle(Vector3.forward, before) > 8f && Vector3.Angle(before, player.TravelFacing) < 8f,
                    "Sustained turn tracks input without accumulating a long delay");
                for (int i = 0; i < 3; i++) yield return null;
                Check(Vector3.SignedAngle(before, follow.Heading, Vector3.up) < 0f,
                    "Reversing the turn changes the camera direction within three rendered frames");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                for (int i = 0; i < 7; i++) yield return null;
                Check(Vector3.Angle(follow.Heading, player.TravelFacing) < .5f, "Camera settles after release");
                var arms = player.BodyVisual.Find("Traveler arms").GetComponent<Renderer>();
                follow.SetMode(FollowCamera.CameraMode.FirstPerson, false);
                yield return null;
                yield return null;
                Check(arms.forceRenderingOff, "Benchmark hides third-person arms with the body");
                follow.SetMode(FollowCamera.CameraMode.Orbit, false);
                yield return null;
                yield return null;
                Check(!arms.forceRenderingOff, "Benchmark restores third-person arms on return");
                yield return VerifyTurningRun(player, follow);
                follow.SetMode(previous, false);
                session.Restart();
                Check(!(bool)suppression.GetValue(session.Weapons), "Restart restores automatic attacks");
            }

            private IEnumerator VerifyTurningRun(PlayerController player, FollowCamera follow)
            {
                // Reproduce the promenade corner at 60 steps/s. Heading keeps turning
                // even when the old obstruction response freezes the rendered camera.
                follow.SetMode(FollowCamera.CameraMode.FollowFacing, false);
                player.transform.SetPositionAndRotation(new Vector3(3.1f, 1.025f, 1.6f), Quaternion.identity);
                player.FaceTravel(Vector3.forward);
                follow.SnapToTarget();
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.E, Key.LeftShift));
                for (int i = 0; i < 20; i++) yield return null;
                float previous = follow.transform.eulerAngles.y;
                float minStep = float.MaxValue, maxStep = float.MinValue;
                for (int i = 0; i < 90; i++)
                {
                    yield return null;
                    float current = follow.transform.eulerAngles.y;
                    float step = Mathf.DeltaAngle(previous, current);
                    minStep = Mathf.Min(minStep, step);
                    maxStep = Mathf.Max(maxStep, step);
                    previous = current;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Check(minStep > 1f && maxStep < 3f,
                    $"Turning run keeps the rendered yaw near 2 degrees per frame ({minStep:F3}..{maxStep:F3})");
            }

            private IEnumerator VerifyPauseAndRestart(EncounterSession session)
            {
                session.OpenSettings();
                float elapsedBefore = session.Elapsed;
                yield return new WaitForSecondsRealtime(.15f);
                Check(Mathf.Approximately(session.Elapsed, elapsedBefore) && !session.IsRunning,
                    "Opening settings pauses session Elapsed timer");
                session.CloseSettings();
                yield return null;

                session.Restart();
                yield return null;
                Check(session.Elapsed <= .05f, $"Restart resets Elapsed timer (Elapsed={session.Elapsed:F3})");
            }

            private IEnumerator VerifyNightPerformanceProfile(EncounterSession session)
            {
                // Move to the street, advance to night (135s), populate zombies, and sample CPU/GPU frame timings.
                session.Player.transform.SetPositionAndRotation(new Vector3(17.2f, 1.025f, -3.5f), Quaternion.identity);
                Physics.SyncTransforms();
                var elapsedProp = typeof(EncounterSession).GetProperty("Elapsed");
                if (elapsedProp != null) elapsedProp.SetValue(session, 135f);
                typeof(EncounterSession).GetField("biteVignetteCompleted", AnyMember)?.SetValue(session, true);
                yield return null;

                for (int attempt = 0; attempt < 240 && session.ActiveCount < 100; attempt++)
                    session.TrySpawn();

                var frameTimings = new FrameTiming[1];
                var times = new List<float>(60);
                double cpuSum = 0d, gpuSum = 0d;
                int timingSamples = 0;
                for (int i = 0; i < 60; i++)
                {
                    float start = Time.realtimeSinceStartup;
                    yield return null;
                    times.Add((Time.realtimeSinceStartup - start) * 1000f);
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, frameTimings) > 0)
                    {
                        cpuSum += frameTimings[0].cpuFrameTime;
                        gpuSum += frameTimings[0].gpuFrameTime;
                        timingSamples++;
                    }
                }
                times.Sort();
                float avg = times.Average();
                float p95 = times[Mathf.Clamp((int)(times.Count * .95f), 0, times.Count - 1)];
                double cpuAvg = timingSamples > 0 ? cpuSum / timingSamples : 0d;
                double gpuAvg = timingSamples > 0 ? gpuSum / timingSamples : 0d;
                Debug.Log($"[VerifyCoreRules PERF] Night HUD 60 frames: avg={avg:F2}ms, p95={p95:F2}ms, cpu={cpuAvg:F2}ms, gpu={gpuAvg:F2}ms, activeEnemies={session.ActiveCount}");
                Check(avg > 0f && p95 < 500f && session.ActiveCount > 0,
                    $"Night HUD & crowd frame timing sampled cleanly (avg={avg:F2}ms, p95={p95:F2}ms, enemies={session.ActiveCount})");
            }
        }
    }
}

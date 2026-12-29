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
    // Batch-only. Render the same subjects and camera positions for the two offline review pages.
    [InitializeOnLoad]
    public static class CharacterReview
    {
        private const string Pending = "ZombieSurvivor.CharacterReview";
        static CharacterReview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                AudioListener.volume = 0;
                Application.logMessageReceived += (message, stack, type) =>
                {
                    if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                        EditorApplication.delayCall += () => EditorApplication.Exit(1);
                };
                double deadline = EditorApplication.timeSinceStartup + 600;
                EditorApplication.update += () => { if (EditorApplication.timeSinceStartup > deadline) EditorApplication.Exit(2); };
                new GameObject("Character review").AddComponent<CharacterReviewProbe>();
            };
        }

        public static void Export()
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Use batch mode with -noaudio.");
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Arena.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
    }

    [DefaultExecutionOrder(10000)]
    public sealed class CharacterReviewProbe : MonoBehaviour
    {
        private static string Folder => VisualTrial.Skeleton ? "Logs/Realism/RigReview"
            : VisualTrial.Refinement>0 ? "Logs/Realism/RefinedReview"
            : VisualTrial.Stage == 0 ? "Logs/CharacterReview" : "Logs/Realism/CharacterReview";
        private const int Size = 512, Layer = 30;
        private static readonly float[] Angles = { 24, 90, 163 };
        private static readonly Vector3 Street = new(17.2f, 1.025f, -3.5f);
        private Camera view;
        private Texture2D pixels;
        private Keyboard keyboard;
        private EncounterSession session;
        private PlayerController player;
        private string pendingFrame;
        private string motion;
        private bool firearm;
        private Vector3 crown;

        private IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText($"{Folder}/frames.txt", "");
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            Random.InitState(20261226);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            session = FindAnyObjectByType<EncounterSession>();
            session.Restart();
            session.enabled = false; // Keep the player and weapon controllers running without spawning waves.
            player = session.Player;
            session.ArenaCamera.GetComponent<FollowCamera>().SetMode(FollowCamera.CameraMode.Orbit, false);
            session.ArenaCamera.enabled = false;

            view = new GameObject("Review camera").AddComponent<Camera>();
            view.enabled = false;
            view.orthographic = true;
            view.cullingMask = 1 << Layer;
            view.allowHDR = view.allowMSAA = false;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            view.targetTexture = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32);
            pixels = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.77f, .80f, .86f);
            session.Sun.transform.rotation = Quaternion.Euler(38, 210, 0);
            session.Sun.intensity = 1.08f;
            session.Sun.color = Color.white;
            session.Sun.shadows = LightShadows.None;
            yield return null;
            yield return Zombies();

            yield return Motion("walk", 24, new[] { Key.W });
            yield return Motion("run", 24, new[] { Key.W, Key.LeftShift });
            yield return Motion("jump", 26, new[] { Key.W, Key.LeftCtrl });
            yield return Motion("roll", 18, new[] { Key.W, Key.X });
            yield return Motion("crouch", 22, new[] { Key.C, Key.W });
            yield return Motion("prone", 18, new[] { Key.Z });
            yield return Motion("crawl", 26, new[] { Key.W }, prone: true);
            yield return Motion("side", 26, new[] { Key.D }, prone: true);
            yield return Motion("hit", 10);
            foreach (var weapon in new[] { session.Weapons.Fists, session.Weapons.Club }.Concat(session.Weapons.Firearms))
                yield return Motion(session.Weapons.ModelFor(weapon).ToString(), 20, weapon: weapon);
            foreach (var item in new[] { InventoryItem.Water, InventoryItem.Snack, InventoryItem.Medkit, InventoryItem.TraumaKit })
                yield return Motion(item.ToString(), item == InventoryItem.Water ? 26 : item == InventoryItem.Snack ? 22 : 30, item: item);

            view.targetTexture.Release();
            File.AppendAllText($"{Folder}/frames.txt", "complete\n");
            Debug.Log("Character review complete");
            EditorApplication.Exit(0);
        }

        private IEnumerator Zombies()
        {
            var settings = AssetDatabase.FindAssets("t:EnemySettings", new[] { "Assets/_Game/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemySettings>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(s => s.kind).ToArray();
            foreach (var data in settings)
            {
                var enemy = Instantiate(session.EnemyPrefab);
                enemy.Spawn(session, data, Street, cinematic: true);
                enemy.transform.rotation = Quaternion.identity;
                Isolate(enemy);
                var club = enemy.transform.Find("Zombie weapon");
                string id = data.kind.ToString();
                if (VisualTrial.Detailed(data.kind)) CheckClosePoses(data.kind);
                File.WriteAllText($"{Folder}/{id}.json", JsonUtility.ToJson(data));
                for (int frame = 0; frame < 26; frame++)
                {
                    // One sample per cached gait and attack pose, independent of AI and movement speed.
                    float phase = (frame - 1f) / 16f;
                    var pose = frame < 17 ? ArenaModels.ZombiePose(data.kind, frame == 0 ? 0 : .002f, ref phase)
                        : ArenaModels.ZombieAttackPose(data.kind, (frame - 17) / 8f);
                    enemy.SetCinematicPose(pose);
                    if (VisualTrial.Forms && (frame == 0 || data.kind == EnemySettings.EnemyKind.Armored))
                    {
                        var uv = pose.uv;
                        int plates = CheckSurface(pose, i => uv[i].y < .25f && uv[i].x >= .375f && uv[i].x < .625f);
                        if ((plates > 0) != (data.kind == EnemySettings.EnemyKind.Armored))
                            Debug.LogError($"{id} {frame}: unexpected armor atlas usage ({plates} triangles)");
                    }
                    if (frame is >= 1 and <= 16 && Mathf.Abs(pose.bounds.min.y + 1f) > .01f)
                        Debug.LogError($"{id} walk {frame}: support foot at {pose.bounds.min.y:F4}");
                    if (club != null)
                        club.localPosition = ArenaModels.ZombieGrip(pose)
                            - club.localRotation * (ArenaModels.WeaponGrip(WeaponSettings.WeaponModel.Club, false) * club.localScale.x);
                    Capture($"{id}-{frame}", Street + Vector3.down * .06f, 1.24f);
                }
                Destroy(enemy.gameObject);
                File.AppendAllText($"{Folder}/frames.txt", $"{id} 26\n");
                Debug.Log($"Character review {id}");
                yield return null;
            }
        }

        private static void CheckClosePoses(EnemySettings.EnemyKind kind)
        {
            // Walk phase is shared between the two detail levels, including at a loop boundary.
            for (int i = 0; i < 32; i++)
            {
                float normal = i / 32f, close = normal;
                var a = ArenaModels.ZombiePose(kind, .002f, ref normal, true);
                var b = ArenaModels.ZombiePose(kind, .002f, ref close, true, true);
                if (normal != close || (i % 2 == 0) != (a == b) || Mathf.Abs(b.bounds.min.y + 1f) > .01f)
                    Debug.LogError($"{kind} close walk {i} phase={close} minY={b.bounds.min.y}");
            }
            for (int i = 0; i <= 16; i++)
            {
                var attack = ArenaModels.ZombieAttackPose(kind, i / 16f, true);
                if ((i % 2 == 0) != (attack == ArenaModels.ZombieAttackPose(kind, i / 16f))
                    || !float.IsFinite(ArenaModels.ZombieGrip(attack).sqrMagnitude))
                    Debug.LogError($"{kind} close strike {i} invalid hand or pose");
            }
            Debug.Log($"Close poses {kind} 32 walk, 17 attack, wrist {ArenaModels.StrikeWristY(kind):F6}");
        }

        private void InputKeys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private IEnumerator Motion(string id, int count, Key[] keys = null, bool prone = false,
            WeaponSettings weapon = null, InventoryItem? item = null)
        {
            var weapons = session.Weapons;
            motion = id;
            firearm = weapon != null && weapons.Firearms.Contains(weapon);
            InputKeys();
            weapons.ResetWeapons();
            player.transform.SetPositionAndRotation(Street, Quaternion.identity);
            player.ResetMovement();
            player.SetOutfit(true, Clothing.Jacket | Clothing.Trousers | Clothing.Shoes);
            player.FaceTravel(Vector3.forward);
            Physics.SyncTransforms();
            var follow = session.ArenaCamera.GetComponent<FollowCamera>();
            follow.SetMode(id == "side" ? FollowCamera.CameraMode.FollowFacing : FollowCamera.CameraMode.Orbit, false);
            follow.SnapToTarget();
            yield return null;
            if (VisualTrial.Forms && id == "walk")
            {
                var body = player.BodyVisual;
                var arms = body.Find("Traveler arms").GetComponent<MeshFilter>().sharedMesh;
                var torso = body.GetComponent<MeshFilter>().sharedMesh;
                var uv = torso.uv;
                int half = arms.vertexCount / 2;
                int shoulders = CheckSurface(arms, i => i % half < 5 * TravelerArms.Sides);
                int hair = CheckSurface(torso, i => uv[i].y < .25f && uv[i].x > .0625f);
                int face = CheckSurface(ArenaModels.TravelerFaceShell, _ => true);
                Debug.Log($"Surface check shoulders={shoulders} hair={hair} face={face}");
                if (shoulders == 0 || hair == 0 || face == 0) Debug.LogError("Missing traveler surface");
            }
            if (id == "prone")
                crown = player.BodyVisual.GetComponent<MeshFilter>().sharedMesh.vertices.OrderByDescending(v => v.y).First();
            if (prone)
            {
                InputKeys(Key.Z);
                yield return null;
                InputKeys();
                yield return new WaitForSeconds(.4f);
            }
            EnemyController target = null;
            if (weapon != null)
            {
                if (weapon != weapons.Fists)
                {
                    weapons.TryAcquire(weapon);
                    weapons.SwitchWeapon();
                }
                target = Instantiate(session.EnemyPrefab);
                target.Spawn(session, session.BruteSettings, Street + Vector3.forward * Mathf.Min(3f, weapon.range * .8f));
                target.enabled = false;
            }
            if (item.HasValue) player.QueueItemGesture(item.Value);
            if (id == "hit") session.PlayerHealth.TakeDamage(1);
            if (keys != null) InputKeys(keys);

            bool observed = false;
            for (int frame = 0; frame < count * 3; frame++)
            {
                yield return null;
                if (frame == 0 && id == "crouch") InputKeys(Key.W);
                if (frame == 0 && id is "roll" or "jump" or "prone") InputKeys();
                observed |= id switch
                {
                    "walk" => player.IsMoving, "run" => player.IsSprinting, "roll" => player.IsRolling,
                    "jump" => !player.IsGrounded, "crouch" => player.IsCrouching && player.IsMoving,
                    "prone" => player.IsProne, "crawl" => player.IsProne && player.CrawlStride != 0,
                    "side" => player.IsProne && player.CrawlSide != 0 && player.CrawlStride != 0,
                    "hit" => player.HitReaction > 0,
                    _ => item.HasValue ? player.BodyVisual.Find("Held supply")?.gameObject.activeSelf == true
                        : weapons.ActiveWeapon == weapon && (weapons.ShotsFired > 0 || target.Health.Current < target.Health.Maximum)
                };
                if (frame % 3 == 0) pendingFrame = $"{id}-{frame / 3}";
            }
            if (!observed) Debug.LogError($"Missing action {id}");
            if (id == "prone")
            {
                InputKeys(Key.Z);
                yield return null;
                InputKeys();
                yield return new WaitForSeconds(.4f);
                if (player.IsProne) Debug.LogError("Did not stand up from prone");
            }
            if (target != null)
            {
                session.UnregisterActiveEnemy(target);
                Destroy(target.gameObject);
            }
            File.AppendAllText($"{Folder}/frames.txt", $"{id} {count}\n");
            Debug.Log($"Character review {id} {count}");
        }

        private static void Isolate(Component subject)
        {
            foreach (var renderer in subject.GetComponentsInChildren<MeshRenderer>())
                renderer.gameObject.layer = Layer;
        }

        private void LateUpdate()
        {
            if (motion is ("prone" or "crawl" or "side") && player.IsProne)
                CheckPronePose();
            if (pendingFrame == null) return;
            Isolate(player);
            var center = player.transform.position;
            center.y = Street.y - .16f;
            if (motion == "jump") center.y += .60f;
            if (motion is "crawl" or "side") center.y -= .54f;
            if (firearm) center.z += .50f;
            Capture(pendingFrame, center, motion == "jump" ? 1.65f : firearm ? 1.32f : 1.12f);
            pendingFrame = null;
        }

        // Exact duplicates and collapsed faces are candidates for flicker. This does not
        // detect arbitrary intersections, so keep the rendered turn and reach checks.
        private static int CheckSurface(Mesh mesh, System.Func<int, bool> selected)
        {
            var p = mesh.vertices;
            var indices = mesh.triangles;
            var seen = new System.Collections.Generic.HashSet<(Vector3, Vector3, Vector3)>();
            for (int t = 0; t < indices.Length; t += 3)
            {
                if (!selected(indices[t])) continue;
                var a = p[indices[t]];
                var b = p[indices[t + 1]];
                var c = p[indices[t + 2]];
                if (After(a, b)) (a, b) = (b, a);
                if (After(b, c)) (b, c) = (c, b);
                if (After(a, b)) (a, b) = (b, a);
                float area = Vector3.Cross(b - a, c - a).sqrMagnitude;
                if (!float.IsFinite(area) || area == 0f || !seen.Add((a, b, c)))
                    Debug.LogError($"{mesh.name} triangle {t / 3}: invalid or duplicate surface");
            }
            return seen.Count;

            static bool After(Vector3 a, Vector3 b) => a.x != b.x ? a.x > b.x : a.y != b.y ? a.y > b.y : a.z > b.z;
        }

        private void CheckPronePose()
        {
            // Compare against the rendered head, independently of the posture thresholds.
            var body = player.BodyVisual;
            var face = body.Find("Traveler Face");
            var expected = body.InverseTransformPoint(face.TransformPoint(crown));
            var torso = body.GetComponent<MeshFilter>().sharedMesh;
            if (!torso.vertices.Any(v => (v - expected).sqrMagnitude < .000025f))
                Debug.LogError($"{motion} {torso.name}: face separated from head");
            var arms = body.Find("Traveler arms").GetComponent<MeshFilter>().sharedMesh.vertices;
            for (int i = 0; i < 2; i++)
            {
                // The first sleeve ring is centered on the inner shoulder socket.
                int side = i == 0 ? 1 : -1;
                var socket = TravelerArms.Socket(side);
                var center = Vector3.zero;
                for (int j = 0; j < TravelerArms.Sides; j++) center += arms[i * (arms.Length / 2) + j];
                if (Vector3.Distance(body.TransformPoint(center / TravelerArms.Sides), face.TransformPoint(socket)) > .005f)
                    Debug.LogError($"{motion} {torso.name}: shoulder {side} detached");
            }
            float floor = Mathf.Min(torso.bounds.min.y, arms.Min(v => v.y));
            if (floor < -1.005f || floor > -.98f)
                Debug.LogError($"{motion} {torso.name}: ground contact at {floor:F4}, arm vertex {System.Array.FindIndex(arms, v => v.y == floor)}");
        }

        private void Capture(string name, Vector3 center, float radius)
        {
            view.orthographicSize = radius;
            var previous = RenderTexture.active;
            for (int i = 0; i < Angles.Length; i++)
            {
                Vector3 eye = center + Quaternion.Euler(-9f, Angles[i], 0) * (Vector3.forward * 5f);
                view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(center - eye));
                view.Render();
                RenderTexture.active = view.targetTexture;
                pixels.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
                // URP can resolve the clear colour as opaque. Reserve the uniform border for the page backdrop.
                var data = pixels.GetRawTextureData<uint>();
                uint clear = data[0];
                for (int p = 0; p < data.Length; p++)
                    if (data[p] == clear) data[p] = 0;
                File.WriteAllBytes($"{Folder}/{name}-{i}.png", pixels.EncodeToPNG());
            }
            RenderTexture.active = previous;
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZombieSurvivor.Editor
{
    public static class CreatePrototype
    {
        [MenuItem("Zombie Survivor/Create Movement Prototype")]
        public static void Create()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Scenes");
            System.IO.Directory.CreateDirectory("Assets/_Game/Data");
            const string pipelinePath = "Assets/_Game/Data/PrototypePipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, "Assets/_Game/Data/PrototypeRenderer.asset");
                var fog = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                fog.name = "Player sight fog";
                fog.passMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/SightFog.mat");
                fog.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
                fog.fetchColorBuffer = false;
                fog.requirements = ScriptableRenderPassInput.Depth;
                AssetDatabase.AddObjectToAsset(fog, renderer);
                renderer.rendererFeatures.Add(fog);
                var travelerFill = ScriptableObject.CreateInstance<TravelerFillRendererFeature>();
                travelerFill.name = "Traveler fill";
                travelerFill.SightMaterial = fog.passMaterial;
                AssetDatabase.AddObjectToAsset(travelerFill, renderer);
                renderer.rendererFeatures.Add(travelerFill);
                EditorUtility.SetDirty(renderer);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.companyName = "ZombieSurvivor";
            PlayerSettings.productName = "Zombie Survivor";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Arena";
            ground.transform.localScale = new Vector3(EncounterSession.ArenaHalfSize / 5, 1, EncounterSession.ArenaHalfSize / 5);
            ground.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ArenaFloor.mat");
            var baseBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBoard.name = "Board Base";
            baseBoard.transform.localPosition = new Vector3(0, -.51f, 0);
            baseBoard.transform.localScale = new Vector3(EncounterSession.ArenaHalfSize * 2, 1, EncounterSession.ArenaHalfSize * 2);
            baseBoard.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ArenaBase.mat");
            Object.DestroyImmediate(baseBoard.GetComponent<Collider>());

            var player = new GameObject("Player", typeof(CapsuleCollider));
            player.transform.position = Vector3.up;
            var actorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ActorPalette.mat");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(player.transform, false);
            body.GetComponent<Renderer>().sharedMaterial = actorMaterial;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            player.AddComponent<PlayerController>().BodyVisual = body.transform;
            player.AddComponent<Health>();
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.GetComponent<Camera>().fieldOfView = FollowCamera.FieldOfView;
            camera.GetComponent<Camera>().farClipPlane = 130f;
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.11f, .14f, .21f);
            camera.AddComponent<UniversalAdditionalCameraData>();
            var followCamera = camera.AddComponent<FollowCamera>();
            followCamera.target = player.transform;
            followCamera.SnapToTarget();
            System.IO.Directory.CreateDirectory("Assets/_Game/Prefabs");
            const string settingsPath = "Assets/_Game/Data/NormalEnemy.asset";
            var enemySettings = AssetDatabase.LoadAssetAtPath<EnemySettings>(settingsPath);
            if (enemySettings == null)
            {
                enemySettings = ScriptableObject.CreateInstance<EnemySettings>();
                AssetDatabase.CreateAsset(enemySettings, settingsPath);
            }
            var enemyObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyObject.name = "NormalZombie";
            var enemy = enemyObject.AddComponent<EnemyController>();
            var enemyVisual = new SerializedObject(enemy);
            enemyVisual.FindProperty("useCharacterModel").boolValue = true;
            enemyVisual.ApplyModifiedPropertiesWithoutUndo();
            enemyObject.GetComponent<Renderer>().sharedMaterial = actorMaterial;
            var prefab = PrefabUtility.SaveAsPrefabAsset(enemyObject, "Assets/_Game/Prefabs/NormalZombie.prefab");
            Object.DestroyImmediate(enemyObject);
            var session = new GameObject("Encounter").AddComponent<EncounterSession>();
            session.gameObject.AddComponent<BattleRangeOverlay>().RangeMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/BattleRanges.mat");
            session.Player = player.GetComponent<PlayerController>();
            session.ArenaCamera = camera.GetComponent<Camera>();
            session.Ground = ground.GetComponent<Collider>();
            session.EnemyPrefab = prefab.GetComponent<EnemyController>();
            session.Settings = enemySettings;
            var fast = AssetDatabase.LoadAssetAtPath<EnemySettings>("Assets/_Game/Data/FastEnemy.asset");
            if (fast == null)
            {
                fast = ScriptableObject.CreateInstance<EnemySettings>();
                fast.kind = EnemySettings.EnemyKind.Runner;
                fast.health = 20;
                fast.speed = 3.5f;
                fast.color = new Color(.85f, .35f, .15f);
                fast.sightDistance = 11.5f;
                fast.fieldOfView = 135;
                AssetDatabase.CreateAsset(fast, "Assets/_Game/Data/FastEnemy.asset");
            }
            var waves = AssetDatabase.LoadAssetAtPath<WaveSettings>("Assets/_Game/Data/PrototypeWaves.asset");
            if (waves == null)
            {
                waves = ScriptableObject.CreateInstance<WaveSettings>();
                AssetDatabase.CreateAsset(waves, "Assets/_Game/Data/PrototypeWaves.asset");
            }
            session.FastSettings = fast;
            session.BruteSettings = AssetDatabase.LoadAssetAtPath<EnemySettings>("Assets/_Game/Data/BruteEnemy.asset");
            session.AmbusherSettings = AssetDatabase.LoadAssetAtPath<EnemySettings>("Assets/_Game/Data/AmbusherEnemy.asset");
            session.Waves = waves;
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Game/Data/Pistol.asset");
            if (pistol == null)
            {
                pistol = ScriptableObject.CreateInstance<WeaponSettings>();
                AssetDatabase.CreateAsset(pistol, "Assets/_Game/Data/Pistol.asset");
            }
            var shotgun = AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Game/Data/Shotgun.asset");
            if (shotgun == null)
            {
                shotgun = ScriptableObject.CreateInstance<WeaponSettings>();
                shotgun.displayName = "Shotgun";
                shotgun.damage = 10;
                shotgun.interval = 1;
                shotgun.range = 12;
                shotgun.projectileSpeed = 20;
                shotgun.pellets = 5;
                shotgun.spread = 40;
                AssetDatabase.CreateAsset(shotgun, "Assets/_Game/Data/Shotgun.asset");
            }
            pistol.shotSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/PistolShot.wav");
            shotgun.shotSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/ShotgunShot.wav");
            EditorUtility.SetDirty(pistol);
            EditorUtility.SetDirty(shotgun);
            var bulletObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulletObject.name = "Bullet";
            bulletObject.transform.localScale = Vector3.one * .2f;
            Object.DestroyImmediate(bulletObject.GetComponent<Collider>());
            bulletObject.AddComponent<Projectile>();
            var bulletPrefab = PrefabUtility.SaveAsPrefabAsset(bulletObject, "Assets/_Game/Prefabs/Bullet.prefab");
            Object.DestroyImmediate(bulletObject);
            var gun = new GameObject("Aim");
            gun.transform.SetParent(player.transform, false);
            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "Barrel";
            Object.DestroyImmediate(barrel.GetComponent<Collider>());
            barrel.transform.SetParent(gun.transform, false);
            barrel.transform.localPosition = new Vector3(0, .22f, .43f);
            barrel.transform.localScale = Vector3.one * .9f;
            barrel.GetComponent<Renderer>().sharedMaterial = actorMaterial;
            var weapons = player.AddComponent<WeaponController>();
            weapons.Session = session;
            weapons.Club = AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Game/Data/Club.asset");
            weapons.Pistol = pistol;
            weapons.Shotgun = shotgun;
            weapons.ExtraWeapons = new[]
            {
                AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Game/Data/SMG.asset"),
                AssetDatabase.LoadAssetAtPath<WeaponSettings>("Assets/_Game/Data/Rifle.asset")
            };
            weapons.ProjectilePrefab = bulletPrefab.GetComponent<Projectile>();
            weapons.GunVisual = gun.transform;
            session.Weapons = weapons;
            var light = new GameObject("Sun", typeof(Light));
            var sun = light.GetComponent<Light>();
            session.Sun = sun;
            sun.type = LightType.Directional;
            sun.color = new Color(1, .94f, .84f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .72f;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
            EditorSceneManager.SaveScene(scene, "Assets/_Game/Scenes/Arena.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Game/Scenes/Arena.unity", true) };
            AssetDatabase.SaveAssets();
        }

    }
}

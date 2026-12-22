using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private enum Paint
        {
            Boots, Denim, Jacket, GreenSkin, DeepGreen, Ivory, Ink, Bandage,
            Rust, OchreSkin, Cyan, Navy, Peach, Steel, Silver, Amber,
            TravelerSkin, TravelerHair, TravelerHairTaper = 21
        }

        private static Vector2 PaletteSwatch(Paint paint)
        {
            int index = (int)paint;
            return new Vector2(((index % 16) + .5f) / 16f, index < 16 ? .5f : .125f);
        }

        private static Vector2 TexturedSwatch(Paint paint, float u, float v) =>
            PaletteSwatch(paint) + new Vector2((u - .5f) * .75f / 16f, (v - .5f) * .31f);

        private const int ZombieKinds = (int)EnemySettings.EnemyKind.Lunger + 1;
        private const int WalkFrames = 16;
        private const float TravelerHeadRoundness = .98f;
        private static readonly (float y, float width, float depth, float forward)[] TravelerHead =
        {
            (.258f, .066f, .061f, -.008f), (.300f, .061f, .062f, -.006f),
            (.323f, .067f, .073f, .006f), (.340f, .073f, .084f, .018f),
            (.357f, .083f, .094f, .023f), (.378f, .094f, .103f, .019f),
            (.402f, .105f, .114f, .011f), (.423f, .112f, .121f, .008f),
            (.447f, .116f, .124f, .006f), (.472f, .113f, .120f, .004f),
            (.495f, .113f, .121f, .003f), (.519f, .114f, .122f, .002f),
            (.541f, .110f, .118f, -.002f), (.561f, .100f, .106f, -.007f),
            (.583f, .081f, .091f, -.011f), (.603f, .052f, .069f, -.012f),
            (.617f, .013f, .027f, -.012f)
        };
        private readonly struct UndeadHeadStyle
        {
            internal readonly (float y, float width, float depth, float forward)[] Profile;
            internal readonly float Width, EyeTilt, MouthTilt;

            internal UndeadHeadStyle(float width, float height, float chin, float eyeTilt, float mouthTilt)
            {
                Width = width;
                EyeTilt = eyeTilt;
                MouthTilt = mouthTilt;
                Profile = UndeadProfile(width, height, chin);
            }
        }

        private static readonly UndeadHeadStyle[] UndeadHeads =
        {
            new(1.11f, 1.03f, .012f, eyeTilt: 6f, mouthTilt: 5f), // Walker
            new(1.02f, 1.08f, .006f, eyeTilt: 11f, mouthTilt: -9f), // Runner
            new(1.30f, 1.05f, .017f, eyeTilt: -7f, mouthTilt: 3f), // Brute
            new(1.00f, 1.06f, .009f, eyeTilt: -3f, mouthTilt: 0f), // Ambusher
            new(.98f, 1.01f, .013f, eyeTilt: 4f, mouthTilt: -5f), // Croucher
            new(1.04f, 1.12f, .013f, eyeTilt: 9f, mouthTilt: -2f), // Tracker
            new(1.19f, 1.06f, .024f, eyeTilt: -10f, mouthTilt: 7f), // Brawler
            new(1.10f, 1.05f, .015f, eyeTilt: 4f, mouthTilt: -6f), // Charger
            new(1.24f, 1.06f, .010f, eyeTilt: -4f, mouthTilt: 2f), // Armored
            new(.96f, 1.16f, .004f, eyeTilt: 14f, mouthTilt: -10f) // Lunger
        };

        private static (float y, float width, float depth, float forward)[] UndeadProfile(float width, float height, float chin)
        {
            var profile = new (float y, float width, float depth, float forward)[TravelerHead.Length + 3];
            profile[0] = (.214f, .067f, .061f, -.064f);
            profile[1] = (.245f, .065f, .059f, -.039f);
            profile[2] = (.276f, .062f, .059f, -.022f);
            for (int i = 0; i < TravelerHead.Length; i++)
            {
                var ring = TravelerHead[i];
                float jaw = Mathf.InverseLerp(.41f, .30f, ring.y);
                profile[i + 3] = (.302f + (ring.y - .258f) * height,
                    ring.width * width * (1f - .08f * jaw), ring.depth, ring.forward + chin * jaw);
            }
            return profile;
        }
        private static readonly (float y, float width, float depth, float forward)[] TravelerJacket =
        {
            (-.290f, .148f, .107f, -.002f), (-.254f, .157f, .113f, 0f),
            (-.235f, .164f, .119f, .002f), (-.210f, .166f, .122f, .003f),
            (-.173f, .156f, .113f, .004f), (-.140f, .153f, .112f, .005f),
            (-.073f, .161f, .114f, .009f), (-.007f, .175f, .120f, .011f),
            (.060f, .190f, .125f, .009f), (.126f, .202f, .127f, .005f),
            (.175f, .212f, .124f, .003f), (.214f, .207f, .118f, .001f),
            (.242f, .189f, .106f, -.003f), (.269f, .147f, .090f, -.005f),
            (.284f, .094f, .073f, -.005f), (.289f, .054f, .054f, -.006f)
        };
        private const float TravelerJacketRoundness = .94f;
        private static readonly Mesh[,] walkMeshes = new Mesh[ZombieKinds, WalkFrames];
        private static readonly Mesh[] zombieIdle = new Mesh[ZombieKinds];
        private static readonly ModelBuilder[] undeadHeadGeometry = new ModelBuilder[ZombieKinds];
        private const int AttackFrames = 9;
        private static readonly (Mesh mesh, float wristY)[,] zombieAttack = new (Mesh, float)[ZombieKinds, AttackFrames];
        private const int GrabFrames = 6;
        private static readonly Mesh[,] zombieGrab = new Mesh[ZombieKinds, GrabFrames];
        private const int HitFrames = 6;
        private const int SitFrames = 16;
        private const int BedFrames = 8;
        private const int CrouchWalkFrames = 6;
        private const int CrouchFrames = 16;
        internal const float CrouchTorsoPitch = 22f;
        internal static readonly Vector3 CrouchTorsoOffset = new(0f, -.24f, .04f);
        internal const float HitDuration = .24f;
        private static readonly Mesh[,] hitPoses = new Mesh[ZombieKinds + OutfitCount, HitFrames];
        private static readonly Mesh[,] weaponHands = new Mesh[(int)WeaponSettings.WeaponModel.Fists + 1, 2];
        internal enum FaceExpression { Normal, Surprised, Sleeping, Yawning, DockWorker }
        private static Mesh pistol, shotgun, smg, rifle, club, fists, flash, smartphone, travelerFaceShell, takenOffShoes;
        private static Texture2D travelerFaceNormal, travelerFaceSurprised, travelerFaceSleeping, travelerFaceYawning;
        // Four independent clothing slots and the backpack. Construct meshes only for worn combinations.
        private const int OutfitCount = 32;
        private static readonly TravelerPoses[] outfits = new TravelerPoses[OutfitCount];
        internal static TravelerPoses Outfit(Clothing pieces, bool pack)
        {
            int index = (int)pieces * 2 + (pack ? 1 : 0);
            return outfits[index] ??= new TravelerPoses(pieces, pack, index);
        }


        internal static Mesh TravelerFaceShell => travelerFaceShell != null ? travelerFaceShell : travelerFaceShell = CreateTravelerFaceShell();
        internal static Mesh TakenOffShoes => takenOffShoes != null ? takenOffShoes : takenOffShoes = CreateTakenOffShoes();
        internal static Texture2D TravelerFaceNormal => travelerFaceNormal != null ? travelerFaceNormal : travelerFaceNormal = CreateTravelerFaceTexture(FaceExpression.Normal);
        internal static Texture2D TravelerFaceSurprised => travelerFaceSurprised != null ? travelerFaceSurprised : travelerFaceSurprised = CreateTravelerFaceTexture(FaceExpression.Surprised);
        internal static Texture2D TravelerFaceSleeping => travelerFaceSleeping != null ? travelerFaceSleeping : travelerFaceSleeping = CreateTravelerFaceTexture(FaceExpression.Sleeping);
        internal static Texture2D TravelerFaceYawning => travelerFaceYawning != null ? travelerFaceYawning : travelerFaceYawning = CreateTravelerFaceTexture(FaceExpression.Yawning);

        internal static MeshRenderer AddTravelerFace(Transform body, Material source, Texture2D expression, string name)
        {
            var face = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            face.transform.SetParent(body, false);
            face.GetComponent<MeshFilter>().sharedMesh = TravelerFaceShell;
            var renderer = face.GetComponent<MeshRenderer>();
            var material = new Material(source) { mainTexture = expression };
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", expression);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
            if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }
        internal static float CrouchPoseWeight(float blend) => Mathf.Round(blend * CrouchFrames) / CrouchFrames;

        // The walking rig needs the leg offsets of the particular body it deforms.
        internal abstract class WalkingBody
        {
            internal readonly (int start, int boot, int end)[] Legs = new (int, int, int)[2];
            internal abstract Mesh Idle { get; }
            internal virtual bool WearingShoes => true;
        }

        internal sealed class TravelerPoses : WalkingBody
        {
            private readonly bool wearPack;
            private readonly Mesh[] sitPoses = new Mesh[SitFrames];
            private readonly Mesh[] bedPoses = new Mesh[BedFrames];
            private readonly Mesh[] crouchWalkPoses = new Mesh[CrouchWalkFrames];
            private readonly Mesh[] crouchTransitions = new Mesh[CrouchFrames];
            private Mesh idle, air, seated, lying, crouch, wallCover, prone;

            private readonly Clothing clothing;
            private readonly int outfitIndex;
            internal override bool WearingShoes => (clothing & Clothing.Shoes) != 0;
            internal TravelerPoses(Clothing clothing, bool wearPack, int index)
            {
                this.wearPack = wearPack;
                this.clothing = clothing;
                outfitIndex = index;
            }

            internal override Mesh Idle => idle != null ? idle : idle = CreateSurvivor(clothing, wearPack, standingLegs: Legs);
            internal Mesh Air => air != null ? air : air = CreateSurvivor(clothing, wearPack, .72f, -.88f);
            private Mesh Seated => seated != null ? seated : seated = CreateSurvivor(clothing, wearPack, sitBlend: 1f);
            private Mesh Lying => lying != null ? lying : lying = CreateSurvivorBed(clothing, false, 1f, 0f);
            internal Mesh Crouch => crouch != null ? crouch : crouch = CreateSurvivor(clothing, wearPack, crouch: 1f);
            internal Mesh WallCover => wallCover != null ? wallCover : wallCover = CreateSurvivorWallCover(clothing, wearPack);
            internal Mesh Prone => prone != null ? prone : prone = CreateSurvivorProne(clothing, wearPack);
            internal Mesh Hit(float age, out Quaternion tilt) =>
                HitPose(ZombieKinds + outfitIndex, Idle, age, out tilt);

            internal Mesh SitPose(float blend)
            {
                blend = Mathf.Clamp01(blend);
                if (blend <= .01f) return Idle;
                if (blend >= .99f) return Seated;
                int frame = Mathf.Clamp(Mathf.RoundToInt(blend * (SitFrames - 1)), 1, SitFrames - 2);
                if (sitPoses[frame] != null) return sitPoses[frame];
                return sitPoses[frame] = CreateSurvivor(clothing, wearPack, sitBlend: frame / (float)(SitFrames - 1));
            }

            internal Mesh BedPose(float progress, out float recline)
            {
                progress = Mathf.Clamp01(progress);
                int frame = Mathf.Clamp(Mathf.RoundToInt(progress * (BedFrames - 1)), 0, BedFrames - 1);
                float p = frame / (float)(BedFrames - 1);
                // First half tucks knees up while torso reclines partway; second half reclines flat and extends legs.
                recline = Mathf.SmoothStep(0f, 1f, p);
                if (frame == BedFrames - 1) return Lying;
                if (bedPoses[frame] != null) return bedPoses[frame];
                float kneeBend = p < .5f ? Mathf.SmoothStep(.65f, 1f, p * 2f) : Mathf.SmoothStep(1f, 0f, (p - .5f) * 2f);
                return bedPoses[frame] = CreateSurvivorBed(clothing, wearPack, recline, kneeBend);
            }

            internal Mesh CrouchPose(float blend, float distance, ref float phase)
            {
                if (blend < 1f)
                {
                    int frameIndex = Mathf.RoundToInt(blend * CrouchFrames);
                    if (frameIndex == 0) return Idle;
                    if (frameIndex == CrouchFrames) return Crouch;
                    return crouchTransitions[frameIndex] != null ? crouchTransitions[frameIndex]
                        : crouchTransitions[frameIndex] = CreateSurvivor(clothing, wearPack, crouch: blend);
                }
                if (distance <= .001f) return Crouch;
                phase = Mathf.Repeat(phase + distance / .95f, 1f);
                int frame = Mathf.Min(CrouchWalkFrames - 1, (int)(phase * CrouchWalkFrames));
                if (crouchWalkPoses[frame] != null) return crouchWalkPoses[frame];
                float angle = frame * (2f * Mathf.PI / CrouchWalkFrames);
                return crouchWalkPoses[frame] = CreateSurvivor(clothing, wearPack, Mathf.Sin(angle), Mathf.Cos(angle), crouch: 1f);
            }
        }

        public static Mesh Weapon(WeaponSettings.WeaponModel model) => model switch
        {
            WeaponSettings.WeaponModel.Fists => fists != null ? fists : fists = CreateFistIcon(),
            WeaponSettings.WeaponModel.Club => club != null ? club : club = CreateClub(),
            WeaponSettings.WeaponModel.Shotgun => shotgun != null ? shotgun : shotgun = CreateWeapon(true),
            WeaponSettings.WeaponModel.Smg => smg != null ? smg : smg = CreateLongGun(true),
            WeaponSettings.WeaponModel.Rifle => rifle != null ? rifle : rifle = CreateLongGun(false),
            _ => pistol != null ? pistol : pistol = CreateWeapon(false)
        };
        public static Mesh Flash => flash != null ? flash : flash = CreateFlash();
        private static Mesh flashlight;
        private static Mesh handheldFlashlight;
        private static Mesh lightSwitch;
        public static Mesh Flashlight => flashlight != null ? flashlight : flashlight = CreateFlashlight(false);
        internal static Mesh HandheldFlashlight => handheldFlashlight != null ? handheldFlashlight : handheldFlashlight = CreateFlashlight(true);
        internal static Mesh LightSwitch => lightSwitch != null ? lightSwitch : lightSwitch = CreateLightSwitch();

        internal static Vector3 WeaponGrip(WeaponSettings.WeaponModel weapon, bool support)
        {
            if (!support) return weapon == WeaponSettings.WeaponModel.Club
                ? new Vector3(.06f, -.09f, .012f) : new Vector3(.076f, -.12f, .01f);
            float length = weapon switch
            {
                WeaponSettings.WeaponModel.Club => .25f,
                WeaponSettings.WeaponModel.Shotgun => .38f,
                WeaponSettings.WeaponModel.Smg => .36f,
                WeaponSettings.WeaponModel.Rifle => .47f,
                _ => .07f
            };
            return new Vector3(weapon == WeaponSettings.WeaponModel.Club ? .02f : -.077f, -.10f, length);
        }

        public static Mesh WeaponHands(WeaponSettings.WeaponModel weapon, bool twoHanded)
        {
            int slot = (int)weapon;
            int grip = twoHanded ? 1 : 0;
            if (weaponHands[slot, grip] != null) return weaponHands[slot, grip];
            var model = new ModelBuilder();
            AddHand(WeaponGrip(weapon, false), new Vector3(.27f, -.43f, -.21f), -15f);
            if (twoHanded)
                AddHand(WeaponGrip(weapon, true), new Vector3(-.32f, -.42f, -.14f), 25f);
            return weaponHands[slot, grip] = model.Build(twoHanded ? "Two-handed weapon grip" : "One-handed weapon grip");

            void AddHand(Vector3 hand, Vector3 elbow, float yaw)
            {
                Vector3 wrist = Vector3.Lerp(hand, elbow, .18f);
                model.Limb(elbow, wrist, .132f, Paint.Jacket);
                model.Limb(Vector3.Lerp(wrist, elbow, .21f), wrist, .139f, Paint.DeepGreen);
                model.RoundedBox(hand.x, hand.y, hand.z, .117f, .127f, .192f, Paint.TravelerSkin, .045f);
                model.Box(hand.x - Mathf.Sign(hand.x) * .038f, hand.y + .046f, hand.z + .035f,
                    .057f, .058f, .109f, Paint.TravelerSkin, .018f, new Vector3(0, yaw, 0));
            }
        }

        public static Mesh ZombiePose(EnemySettings.EnemyKind kind, float distance, ref float phase)
        {
            if (distance > .001f) return WalkPose(kind, distance, ref phase);
            int slot = (int)kind;
            return zombieIdle[slot] != null ? zombieIdle[slot] : zombieIdle[slot] = CreateZombie(kind, out _);
        }

        public static Mesh ZombieAttackPose(EnemySettings.EnemyKind kind, float progress) => AttackPose(kind, progress).mesh;

        // Use the wind-up boundary even if a long frame skips the instant of impact.
        internal static float StrikeWristY(EnemySettings.EnemyKind kind) => AttackPose(kind, .5f).wristY;

        private static (Mesh mesh, float wristY) AttackPose(EnemySettings.EnemyKind kind, float progress)
        {
            int frame = Mathf.Clamp(Mathf.RoundToInt(progress * (AttackFrames - 1)), 0, AttackFrames - 1);
            int slot = (int)kind;
            if (zombieAttack[slot, frame].mesh != null) return zombieAttack[slot, frame];

            float phase = frame / (float)(AttackFrames - 1);
            float raised = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .375f, phase))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.375f, .55f, phase)));
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.375f, .5f, phase))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 1f, phase)));
            var mesh = CreateZombie(kind, out float wristY, raised: raised, reach: reach);
            mesh.name += " (attack)";
            return zombieAttack[slot, frame] = (mesh, wristY);
        }

        internal static Mesh ZombieGrabPose(EnemySettings.EnemyKind kind, float bitePhase)
        {
            int frame = Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(bitePhase, 1f) * (GrabFrames - 1)), 0, GrabFrames - 1);
            int slot = (int)kind;
            if (zombieGrab[slot, frame] != null) return zombieGrab[slot, frame];
            float bite = Mathf.Sin((frame / (float)(GrabFrames - 1)) * Mathf.PI);
            var mesh = CreateZombie(kind, out _, grab: 1f, bite: bite);
            mesh.name += " (grab)";
            return zombieGrab[slot, frame] = mesh;
        }

        internal static Mesh ZombieHitPose(EnemySettings.EnemyKind kind, float age)
        {
            float phase = 0f;
            return HitPose((int)kind, ZombiePose(kind, 0f, ref phase), age, out _);
        }

        private static Mesh HitPose(int index, Mesh idle, float age, out Quaternion tilt)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(age / HitDuration * HitFrames), 0, HitFrames - 1);
            // Attachments need the same discrete pose even when the mesh is cached.
            float t = frame / (HitFrames - 1f);
            float recoil = Mathf.SmoothStep(1f, 0f, t);
            if (index < ZombieKinds)
                recoil = Mathf.SmoothStep(1f, 0f, t / .72f) - .16f * Mathf.Sin(Mathf.PI * t);
            Vector3 hip = index >= ZombieKinds ? TravelerRig.Pivot : Vector3.down * .36f;
            tilt = Quaternion.Euler(-20f * recoil, index >= ZombieKinds ? 0f : 13f * recoil, 9f * recoil);
            if (hitPoses[index, frame] != null) return hitPoses[index, frame];
            Mesh mesh = Object.Instantiate(idle);
            mesh.name = idle.name + " (hit)";
            Vector3[] points = idle.vertices;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 point = points[i];
                float upperBody = index >= ZombieKinds ? Mathf.InverseLerp(TravelerRig.CrotchY, .17f, point.y)
                    : Mathf.InverseLerp(-.42f, .08f, point.y);
                points[i] = Vector3.Lerp(point, hip + tilt * (point - hip), upperBody);
            }
            if (ClubGrips.TryGetValue(idle, out Vector3 grip))
                ClubGrips[mesh] = Vector3.Lerp(grip, hip + tilt * (grip - hip), Mathf.InverseLerp(-.42f, .08f, grip.y));
            mesh.vertices = points;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return hitPoses[index, frame] = mesh;
        }

        private static Mesh WalkPose(EnemySettings.EnemyKind kind, float distance, ref float phase)
        {
            float cycle = kind switch
            {
                EnemySettings.EnemyKind.Runner => 1.22f,
                EnemySettings.EnemyKind.Brute => 1.08f,
                EnemySettings.EnemyKind.Ambusher => .93f,
                EnemySettings.EnemyKind.Croucher => .74f,
                EnemySettings.EnemyKind.Charger => 1.31f,
                EnemySettings.EnemyKind.Armored => .88f,
                EnemySettings.EnemyKind.Lunger => 1.16f,
                _ => 1.02f
            };
            phase = Mathf.Repeat(phase + distance / cycle, 1f);
            int frame = Mathf.Min(WalkFrames - 1, (int)(phase * WalkFrames));
            var mesh = walkMeshes[(int)kind, frame];
            if (mesh != null) return mesh;

            float gaitPhase = frame / (float)WalkFrames;
            mesh = CreateZombie(kind, out _, gaitPhase: gaitPhase, cycle: cycle);
            mesh.name += " (walk)";
            walkMeshes[(int)kind, frame] = mesh;
            return mesh;
        }

        private static void AddTravelerTorso(ModelBuilder model, bool wearPack)
        {
            if (model.BareChest)
                model.Profile(Vector3.zero, Paint.TravelerSkin, 1f, 32,
                    (-.274f, .148f, .106f, 0f), (-.245f, .155f, .113f, 0f),
                    (-.148f, .145f, .105f, .003f), (-.054f, .158f, .109f, .004f),
                    (.055f, .186f, .120f, .009f), (.122f, .198f, .125f, .011f),
                    (.176f, .206f, .119f, .004f), (.211f, .205f, .110f, .001f),
                    (.241f, .182f, .097f, -.004f), (.264f, .130f, .084f, -.005f),
                    (.284f, .077f, .063f, -.005f), (.289f, .052f, .054f, -.006f));
            else
                model.Profile(Vector3.zero, Paint.Jacket, TravelerJacketRoundness, 32, true, TravelerJacket);
            // The neckline tapers into the jacket surface. Leave skin between the lapels and jaw.
            model.Profile(Vector3.zero, Paint.TravelerSkin, 1f, 24,
                (.253f, .076f, .068f, -.007f), (.281f, .058f, .057f, -.006f),
                (.306f, .047f, .047f, -.005f), (.320f, .046f, .046f, -.005f));
            // Smooth waist & hips (wide enough to fully enclose both thigh sockets without seam gaps).
            model.Profile(Vector3.zero, Paint.Denim, .95f, 24, true,
                (-.420f, .066f, .047f, 0f), (-.405f, .138f, .082f, .008f),
                (-.379f, .160f, .093f, .005f), (-.352f, .167f, .105f, .002f), (-.308f, .164f, .113f, .002f),
                (-.258f, .154f, .110f, .002f));
            // Smooth belt band.
            model.Profile(Vector3.zero, Paint.Boots, .94f,
                (-.278f, .158f, .116f, 0f), (-.250f, .162f, .119f, 0f));
            if (!model.BareChest)
            {
                model.JacketDetail(Paint.Bandage, .004f, (0f, .209f, .006f), (0f, .245f, .048f), (0f, .284f, .086f));
                model.JacketDetail(Paint.DeepGreen, .004f, (0f, -.240f, .015f), (0f, -.096f, .013f),
                    (0f, .060f, .013f), (0f, .209f, .010f));
                model.JacketDetail(Paint.Steel, .006f, (0f, -.240f, .004f), (0f, .195f, .004f));
                model.JacketDetail(Paint.Silver, .010f, (0f, .158f, .010f), (0f, .190f, .019f), (0f, .199f, .013f));
                model.JacketDetail(Paint.Rust, .013f, (.006f, .131f, .009f), (0f, .173f, .010f));
                model.Profile(Vector3.zero, Paint.DeepGreen, .94f, 32,
                    (-.254f, .160f, .116f, 0f), (-.240f, .165f, .121f, 0f), (-.229f, .166f, .123f, .002f));
                // The chest pocket follows the same surface as the zipper and shoulder straps.
                model.JacketDetail(Paint.DeepGreen, .004f, (-.058f, .026f, .035f),
                    (-.058f, .039f, .072f), (-.058f, .116f, .072f));
                model.JacketDetail(Paint.Jacket, .006f, (-.058f, .030f, .032f),
                    (-.058f, .042f, .065f), (-.058f, .103f, .065f));
                model.JacketDetail(Paint.Bandage, .009f, (-.058f, .102f, .056f), (-.058f, .108f, .056f));
                model.JacketDetail(Paint.Rust, .011f, (-.078f, .084f, .009f), (-.078f, .110f, .009f));
            }
            if (wearPack)
            {
                model.TravelerPart("Daypack", Vector3.zero);
                model.Profile(new Vector3(.158f, 0, -.252f), Paint.Cyan, 1f, 12,
                    (-.134f, .031f, .031f, 0f), (-.12f, .04f, .04f, 0f),
                    (.028f, .04f, .04f, 0f), (.052f, .023f, .023f, 0f));
                model.RoundedBox(.158f, .067f, -.252f, .053f, .031f, .053f, Paint.Steel, .026f);
                model.RoundedBox(.158f, -.088f, -.252f, .093f, .109f, .093f, Paint.Navy, .045f);
            }
            int headStart = model.VertexCount;
            model.TravelerNeckAndHead();
            model.ShortHair();
            if ((model.Worn & Clothing.Cap) != 0)
                AddCap(model, new Vector3(0f, .516f, -.006f));
            else
                model.TravelerPart("Waves", Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Profile(new Vector3(side * .110f, .458f, .008f), Paint.TravelerSkin, 1f,
                    (-.036f, .006f, .008f, 0f), (-.021f, .015f, .020f, 0f),
                    (.015f, .018f, .023f, 0f), (.036f, .009f, .011f, 0f));
                model.Profile(new Vector3(side * .121f, .457f, .024f), Paint.Peach, 1f, 10,
                    (-.020f, .003f, .003f, 0f), (0f, .007f, .006f, 0f), (.019f, .004f, .003f, 0f));
            }
            model.FitJacket(0, headStart);
            model.FitHead(headStart);
            int detailsStart = model.VertexCount;
            for (int side = -1; side <= 1; side += 2)
            {
                if (!model.BareChest)
                {
                    model.JacketDetail(Paint.DeepGreen, .006f, (side * .009f, .201f, .009f),
                        (side * .043f, .231f, .031f), (side * .078f, .265f, .034f), (side * .059f, .284f, .021f));
                    model.JacketDetail(Paint.Jacket, .009f, (side * .019f, .213f, .007f),
                        (side * .061f, .246f, .021f), (side * .073f, .269f, .021f), (side * .059f, .284f, .013f));
                    // Slanted welt pockets stay inside the shoulder straps at every torso pose.
                    model.JacketDetail(Paint.DeepGreen, .005f, (side * .083f, -.205f, .015f),
                        (side * .068f, -.153f, .018f), (side * .045f, -.100f, .016f));
                    model.JacketDetail(Paint.Steel, .008f, (side * .048f, -.117f, .011f),
                        (side * .045f, -.101f, .012f));
                }
                if (!wearPack) continue;
                model.JacketDetail(Paint.Boots, .007f, (side * .125f, -.235f, .025f),
                    (side * .111f, -.070f, .032f), (side * .120f, .118f, .036f),
                    (side * .132f, .210f, .037f), (side * .123f, .268f, .032f));
                model.Trim(.032f, Paint.Boots, new Vector3(side * .123f, .257f, .062f),
                    new Vector3(side * .122f, .281f, .015f), new Vector3(side * .123f, .273f, -.065f),
                    new Vector3(side * .130f, .224f, -.137f), new Vector3(side * .142f, .073f, -.205f));
                model.JacketDetail(Paint.Steel, .009f, (side * .117f, .078f, .036f), (side * .119f, .099f, .036f));
                model.JacketDetail(Paint.Boots, .011f, (side * .117f, .082f, .024f), (side * .119f, .095f, .024f));
                model.JacketDetail(Paint.Rust, .010f, (side * .117f, .047f, .021f), (side * .117f, .077f, .021f));
            }
            model.FitJacket(detailsStart, model.VertexCount);
        }

        private static Mesh CreateSurvivor(Clothing clothing, bool wearPack, float swing = 0, float lift = 0, float sitBlend = 0f,
            (int start, int boot, int end)[] standingLegs = null, float crouch = 0f)
        {
            var model = new ModelBuilder { Worn = clothing };
            AddTravelerTorso(model, wearPack);
            if (sitBlend > .001f)
                model.ApplyPose(new Pose(TravelerRig.SeatOffset * sitBlend, Quaternion.identity));
            if (crouch > 0f)
            {
                Vector3 hip = TravelerRig.Pivot;
                Quaternion lean = Quaternion.Euler(CrouchTorsoPitch * crouch, 0f, 0f);
                model.ApplyPose(new Pose(hip + CrouchTorsoOffset * crouch - lean * hip, lean));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (sitBlend > .001f)
                {
                    float x = side * Mathf.Lerp(.09f, .115f, sitBlend);
                    var hip = Vector3.Lerp(new Vector3(x, TravelerRig.HipY, 0f), new Vector3(x, -.35f, .01f), sitBlend);
                    var knee = Vector3.Lerp(new Vector3(x, TravelerRig.KneeY, .045f), new Vector3(x, -.43f, .37f), sitBlend);
                    var ankle = Vector3.Lerp(new Vector3(x, -.90f, 0f), new Vector3(x, -.81f, .40f), sitBlend);
                    model.Trousers(hip, knee, ankle);
                    Vector3 boot = Vector3.Lerp(new Vector3(x, -.931f, .065f), new Vector3(x, -.855f, .46f), sitBlend);
                    AddTravelerBoot(model, boot);
                }
                else if (crouch > 0f)
                {
                    float step = side * swing;
                    float raise = Mathf.Max(0f, side * lift) * .08f;
                    float x = side * Mathf.Lerp(.09f, .115f, crouch);
                    Vector3 hip = Vector3.Lerp(new Vector3(x, TravelerRig.HipY, 0f), new Vector3(x, TravelerRig.HipY + CrouchTorsoOffset.y, .04f), crouch);
                    Vector3 knee = Vector3.Lerp(new Vector3(x, TravelerRig.KneeY, .045f), new Vector3(x, -.662f + raise * .4f, .281f + step * .09f), crouch);
                    Vector3 ankle = Vector3.Lerp(new Vector3(x, -.90f, 0f), new Vector3(x, -.91f + raise, .02f + step * .16f), crouch);
                    model.Trousers(hip, knee, ankle);
                    AddTravelerBoot(model, new Vector3(x, -.931f + raise * crouch, ankle.z + .065f));
                }
                else if (standingLegs != null)
                {
                    int start = model.VertexCount;
                    int boot = AddLeg(model, side * .09f, 0f, 0f, .045f, traveler: true);
                    standingLegs[side < 0 ? 0 : 1] = (start, boot, model.VertexCount);
                }
                else AddWalkingLeg(model, side, swing, lift, .09f, traveler: true);
            }
            string name = "Traveler";
            if (sitBlend > .001f) name = sitBlend >= .99f ? "Traveler (seated)" : "Traveler (sitting)";
            else if (crouch > 0f) name = crouch < 1f ? "Traveler (crouch transition)"
                : swing == 0f && lift == 0f ? "Traveler (crouch)" : "Traveler (crouch walk)";
            return model.Build(name);
        }

        private static Mesh TravelerTorso(Clothing clothing, bool wearPack)
        {
            var model = new ModelBuilder { Worn = clothing };
            AddTravelerTorso(model, wearPack);
            return model.Build("Traveler torso");
        }

        private static Mesh CreateSurvivorBed(Clothing clothing, bool wearPack, float recline, float kneeBend)
        {
            Mesh upperSource = TravelerTorso(clothing, wearPack && recline < .35f);
            var model = new ModelBuilder { Worn = clothing };
            Vector3 hipPivot = TravelerRig.Pivot;
            Quaternion torsoRot = Quaternion.Euler(-90f * recline, 0f, 0f);
            // Rounded pelvis bridge keeps the hip joint sealed while reclining.
            model.RoundedBox(0f, -.36f, .01f, .33f, .18f, .22f, Paint.Denim, .08f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .11f;
                var hip = new Vector3(x, -.35f, .02f);
                var knee = Vector3.Lerp(new Vector3(x, -.37f, .38f), new Vector3(x, -.08f, .34f), kneeBend);
                var ankle = Vector3.Lerp(new Vector3(x, -.40f, .74f), new Vector3(x, -.42f, .55f), kneeBend);
                model.Trousers(hip, knee, ankle);
                // Shoes off in bed: soft socks instead of boots.
                Vector3 foot = Vector3.Lerp(new Vector3(x, -.37f, .81f), new Vector3(x, -.43f, .62f), kneeBend);
                model.RoundedBox(foot.x, foot.y, foot.z, .115f, .185f, .095f, Paint.Ivory, .042f);
            }
            return CombinePose(upperSource, model.Build("Bed legs"), hipPivot, TravelerRig.SeatOffset, torsoRot,
                recline >= .99f ? "Traveler (lying)" : "Traveler (bed transition)");
        }

        private static Mesh CreateSurvivorWallCover(Clothing clothing, bool wearPack)
        {
            Mesh source = TravelerTorso(clothing, wearPack);
            Vector3 hipPivot = TravelerRig.Pivot;
            Vector3 tuckOffset = new Vector3(0f, -.16f, -.08f);
            Quaternion pressBack = Quaternion.Euler(-7f, 0f, 0f);
            var model = new ModelBuilder { Worn = clothing };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .13f;
                var hip = new Vector3(x, TravelerRig.HipY + tuckOffset.y, -.08f);
                var knee = new Vector3(x, -.61f, .174f);
                var ankle = new Vector3(x, -.91f, -.03f);
                model.Trousers(hip, knee, ankle);
                AddTravelerBoot(model, new Vector3(x, -.935f, .04f));
            }
            return CombinePose(source, model.Build("Wall cover legs"), hipPivot, tuckOffset, pressBack, "Traveler (wall cover)");
        }

        private static Mesh CreateSurvivorProne(Clothing clothing, bool wearPack)
        {
            Mesh source = TravelerTorso(clothing, wearPack);
            Vector3 hipPivot = TravelerRig.Pivot;
            Vector3 proneOffset = TravelerRig.ProneOffset;
            Quaternion faceDown = Quaternion.Euler(82f, 0f, 0f);
            var model = new ModelBuilder { Worn = clothing };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .125f;
                var hip = new Vector3(x, -.80f, -.04f);
                if (side < 0) model.RoundedBox(0f, -.79f, -.03f, .34f, .18f, .25f, Paint.Denim, .075f);
                var knee = new Vector3(x, -.84f, -.39f);
                var ankle = new Vector3(x, -.86f, -.74f);
                model.Trousers(hip, knee, ankle);
                AddTravelerBoot(model, new Vector3(x, -.85f, -.84f), Quaternion.Euler(0f, 180f, 0f));
            }
            return CombinePose(source, model.Build("Prone legs"), hipPivot, proneOffset, faceDown, "Traveler (prone)");
        }

        private static Mesh CombinePose(Mesh upper, Mesh lower, Vector3 pivot, Vector3 offset, Quaternion rotation, string name)
        {
            Vector3[] upperVertices = upper.vertices;
            Vector3[] upperNormals = upper.normals;
            Vector2[] upperUv = upper.uv;
            int[] upperTriangles = upper.triangles;
            var remap = new int[upperVertices.Length];
            System.Array.Fill(remap, -1);
            int vertexCapacity = upper.vertexCount + lower.vertexCount;
            var vertices = new List<Vector3>(vertexCapacity);
            var normals = new List<Vector3>(vertexCapacity);
            var uv = new List<Vector2>(vertexCapacity);
            var triangles = new List<int>(upperTriangles.Length);

            for (int i = 0; i < upperTriangles.Length; i += 3)
            {
                int a = upperTriangles[i], b = upperTriangles[i + 1], c = upperTriangles[i + 2];
                AddUpperVertex(a);
                AddUpperVertex(b);
                AddUpperVertex(c);
            }

            int lowerStart = vertices.Count;
            vertices.AddRange(lower.vertices);
            normals.AddRange(lower.normals);
            uv.AddRange(lower.uv);
            foreach (int index in lower.triangles) triangles.Add(lowerStart + index);
            Object.DestroyImmediate(upper);
            Object.DestroyImmediate(lower);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            return mesh;

            void AddUpperVertex(int index)
            {
                if (remap[index] < 0)
                {
                    remap[index] = vertices.Count;
                    vertices.Add(pivot + offset + rotation * (upperVertices[index] - pivot));
                    normals.Add(rotation * upperNormals[index]);
                    uv.Add(upperUv[index]);
                }
                triangles.Add(remap[index]);
            }
        }

        internal static Mesh TravelerHand(bool grasp = false)
        {
            var model = new ModelBuilder();
            model.Profile(Vector3.zero, Paint.TravelerSkin, .9f,
                (-.049f, .026f, .023f, 0f), (-.021f, .031f, .024f, 0f),
                (.002f, .038f, .026f, .003f), (.029f, .042f, .022f, .005f), (.046f, .035f, .014f, .007f));
            for (int finger = 0; finger < 4; finger++)
            {
                float spread = finger - 1.5f;
                float length = finger switch { 0 => .067f, 1 => .072f, 2 => .065f, _ => .052f };
                Vector3 joint = new(spread * .020f, .035f - .002f * spread * spread, .005f);
                int first = model.VertexCount;
                TravelerDigit(model, joint + Vector3.up * (length * .38f), length,
                    .010f - finger * .0006f, .010f, grasp ? .034f : .019f + finger * .002f);
                model.RotateFrom(first, joint, Quaternion.Euler(grasp ? 60f + finger * 4f : finger * 3f, 0f, grasp ? 0f : -spread * 3f));
            }
            Vector3 thumb = new(-.027f, -.005f, .015f);
            int thumbStart = model.VertexCount;
            TravelerDigit(model, thumb + Vector3.up * .018f, .062f, .0125f, .0135f, grasp ? .024f : .017f);
            model.RotateFrom(thumbStart, thumb, grasp ? Quaternion.Euler(50f, 0f, -12f) : Quaternion.Euler(18f, 6f, 36f));
            return model.Build(grasp ? "Traveler grasp" : "Traveler hand");
        }

        // Hand and phone grip must use the same ring order for the vertex blend in TravelerArms.
        private static void TravelerDigit(ModelBuilder model, Vector3 center, float length, float radius, float depth,
            float curl = .009f)
        {
            model.Profile(center, Paint.TravelerSkin, 1f, 8,
                (-length * .50f, radius * .84f, depth * .80f, -.003f),
                (-length * .31f, radius, depth, -.003f),
                (-length * .06f, radius * .91f, depth * .90f, -.001f),
                (length * .06f, radius * .96f, depth * .96f, .001f),
                (length * .29f, radius * .82f, depth * .84f, curl * .48f),
                (length * .41f, radius * .74f, depth * .76f, curl * .79f),
                (length * .475f, radius * .54f, depth * .54f, curl * .95f),
                (length * .50f, radius * .17f, depth * .19f, curl));
        }

        internal static Mesh SurvivorHand()
        {
            var model = new ModelBuilder();
            AddCurvedHand(model, Vector3.zero, Quaternion.identity, 1f, 1f, Paint.TravelerSkin, claw: false);
            return model.Build("Survivor hand");
        }

        private static void AddCurvedHand(ModelBuilder model, Vector3 wrist, Quaternion rotation, float side,
            float scale, Paint skin, bool claw)
        {
            int start = model.VertexCount;
            model.Profile(Vector3.zero, skin, 1f, 12,
                (-.026f, .021f, .019f, -.002f), (-.012f, .027f, .020f, 0f),
                (.010f, .035f, .022f, .004f), (.027f, .036f, .019f, .008f),
                (.040f, .029f, .013f, .009f));
            for (int finger = 0; finger < 4; finger++)
            {
                float spread = (finger - 1.5f) * side;
                float length = (finger == 3 ? .038f : finger == 1 ? .058f : .050f) + (claw ? .016f : 0f);
                float curl = claw ? .034f + finger * .004f : .018f + finger * .002f;
                Vector3 joint = new Vector3(spread * .018f, .029f - finger * .002f, .006f);
                int digit = model.VertexCount;
                model.Profile(joint, skin, 1f, 8,
                    (-.008f, .0095f, .009f, 0f), (length * .24f, .009f, .0085f, .001f),
                    (length * .51f, .008f, .008f, curl * .30f),
                    (length * .76f, .007f, .007f, curl * .72f),
                    (length * .93f, .005f, .005f, curl), (length, .001f, .002f, curl * 1.07f));
                model.RotateFrom(digit, joint, Quaternion.Euler(0f, 0f, -spread * (claw ? 10f : 5f)));
            }
            Vector3 thumb = new Vector3(-side * .025f, .002f, .012f);
            int thumbStart = model.VertexCount;
            model.Profile(thumb, skin, 1f, 8,
                (-.009f, .010f, .013f, 0f), (.010f, .012f, .011f, .003f),
                (.023f, .009f, .009f, .010f), (.036f, .006f, .006f, .018f),
                (.041f, .001f, .002f, .020f));
            model.RotateFrom(thumbStart, thumb, Quaternion.Euler(0f, 0f, side * 40f));
            model.PlaceFrom(start, wrist, rotation, scale);
        }

        internal static readonly Vector3 PhoneGripWrist = new(.016f, -.084f, -.025f);

        // Match TravelerHand's topology so the right hand can close around the phone.
        internal static Mesh TravelerPhoneGrip()
        {
            var model = new ModelBuilder();
            Vector3 wrist = PhoneGripWrist;
            model.Profile(new Vector3(.014f, -.054f, -.030f) - wrist, Paint.TravelerSkin, .9f,
                (-.052f, .026f, .021f, .005f), (-.031f, .030f, .022f, .003f),
                (-.010f, .033f, .022f, 0f), (.014f, .035f, .021f, -.001f),
                (.040f, .028f, .015f, 0f));
            for (int finger = 0; finger < 4; finger++)
            {
                Vector3 joint = new Vector3(.031f, -.046f + finger * .019f, -.017f) - wrist;
                int first = model.VertexCount;
                TravelerDigit(model, joint, .047f - Mathf.Abs(finger - 2) * .003f, .0088f, .010f, .014f);
                model.RotateFrom(first, joint, Quaternion.LookRotation(new Vector3(-.8f, 0f, .6f),
                    new Vector3(.6f, .15f, .8f)));
            }
            Vector3 thumb = new Vector3(-.023f, -.036f, -.016f) - wrist;
            int thumbStart = model.VertexCount;
            TravelerDigit(model, thumb, .055f, .010f, .011f);
            model.RotateFrom(thumbStart, thumb, Quaternion.Euler(32f, 0f, 18f));
            return model.Build("Traveler phone grip");
        }

        internal static Vector2 BareArmUv => PaletteSwatch(Paint.TravelerSkin);
        internal static Vector2 TravelerSleeveUv(bool cuff, float u, float v) =>
            TexturedSwatch(cuff ? Paint.DeepGreen : Paint.Jacket, u, v);

        private static Mesh CreateFlashlight(bool firstPerson)
        {
            var model = new ModelBuilder();
            model.Profile(Vector3.zero, Paint.Boots, 1f,
                (-.082f, .023f, .023f, 0f), (-.074f, .027f, .027f, 0f),
                (.035f, .027f, .027f, 0f), (.055f, .041f, .041f, 0f), (.094f, .041f, .041f, 0f));
            model.Profile(Vector3.zero, Paint.Silver, 1f,
                (.092f, .035f, .035f, 0f), (.098f, .033f, .033f, 0f));
            model.RotateFrom(0, Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            if (firstPerson)
            {
                model.Limb(new Vector3(-.075f, -.16f, -.23f), new Vector3(0f, -.041f, -.027f), .085f, Paint.Jacket);
                model.RoundedBox(0f, -.024f, -.025f, .075f, .073f, .093f, Paint.TravelerSkin, .031f);
            }
            return model.Build("Flashlight");
        }

        private static Mesh CreateLightSwitch()
        {
            var model = new ModelBuilder();
            // Wall plate facing +Z, dark rocker toggle and a small indicator dot.
            model.Box(0f, 0f, .012f, .16f, .24f, .024f, Paint.Ivory, .008f);
            model.Box(0f, -.018f, .030f, .062f, .095f, .026f, Paint.Boots, .006f);
            model.Box(0f, .068f, .028f, .042f, .024f, .016f, Paint.Cyan, .004f);
            return model.Build("Light switch");
        }

        internal static Mesh Television()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .26f, 0f, 1.34f, .36f, .42f, Paint.Rust, .04f);
            model.SoftBox(0f, .45f, 0f, 1.38f, .06f, .44f, Paint.OchreSkin, .05f, .018f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Limb(new Vector3(side * .51f, .10f, .13f), new Vector3(side * .56f, .025f, .15f), .066f, Paint.Boots);
                model.SoftBox(side * .32f, .25f, .222f, .58f, .24f, .03f, Paint.OchreSkin, .012f);
                // Recessed pulls and a dark reveal separate the two wood fronts from the frame.
                model.Box(side * .32f, .315f, .238f, .214f, .046f, .012f, Paint.Boots);
                model.RoundedBox(side * .32f, .329f, .248f, .226f, .022f, .031f, Paint.Amber, .012f);
                model.Limb(new Vector3(side * .38f, .49f, .13f), new Vector3(side * .45f, .62f, 0f), .035f, Paint.Steel);
                model.RoundedBox(side * .38f, .488f, .105f, .145f, .016f, .117f, Paint.Ink, .022f);
                model.Limb(new Vector3(side * .38f, .49f, -.13f), new Vector3(side * .45f, .62f, 0f), .035f, Paint.Ink);
            }
            model.Box(0f, .411f, .207f, 1.265f, .022f, .02f, Paint.Boots);
            model.SoftBox(0f, .96f, 0f, 1.24f, .72f, .08f, Paint.Ink, .034f);
            model.Box(0f, .626f, .041f, 1.04f, .012f, .005f, Paint.Steel, .002f);
            model.Box(.55f, .61f, .051f, .104f, .062f, .026f, Paint.Ink, .009f);
            model.Box(.55f, .61f, .066f, .041f, .033f, .023f, Paint.Cyan, .006f);
            return model.Build("House television");
        }

        internal static Mesh DeskPhone()
        {
            var model = new ModelBuilder();
            model.Box(0f, .04f, 0f, .22f, .08f, .24f, Paint.Boots, .015f);
            model.Box(0f, .10f, -.04f, .24f, .05f, .06f, Paint.Rust, .012f);
            model.Box(0f, .085f, .04f, .14f, .015f, .10f, Paint.Silver, .004f);
            return model.Build("Desk phone");
        }

        internal static Mesh TvRemote()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0f, 0f, 0f, .063f, .023f, .187f, Paint.Ink, .010f);
            model.RoundedBox(0f, .011f, 0f, .057f, .006f, .177f, Paint.Boots, .003f);
            model.RoundedBox(-.014f, .016f, .067f, .016f, .006f, .016f, Paint.Rust, .003f);
            model.RoundedBox(0f, .016f, .025f, .035f, .007f, .035f, Paint.Silver, .003f);
            model.RoundedBox(0f, .020f, .025f, .017f, .004f, .017f, Paint.Navy, .002f);
            for (int row = 0; row < 3; row++)
                for (int col = -1; col <= 1; col++)
                    model.RoundedBox(col * .016f, .016f, -.013f - row * .022f, .011f, .006f, .012f, Paint.Ivory, .003f);
            return model.Build("TV remote");
        }

        internal static Mesh Smartphone()
        {
            if (smartphone != null) return smartphone;
            var model = new ModelBuilder();
            // Compact dark smartphone body with lit screen on +Z face.
            model.RoundedBox(0f, 0f, 0f, .074f, .145f, .014f, Paint.Ink, .006f);
            model.Box(0f, .002f, .0075f, .062f, .124f, .002f, Paint.Cyan, .001f);
            model.Box(0f, .058f, .0085f, .022f, .005f, .002f, Paint.Ink, .001f);
            model.Box(.018f, .045f, -.0075f, .020f, .028f, .003f, Paint.Steel, .002f);
            return smartphone = model.Build("Smartphone");
        }

        private static float FaceTilt(float t) => Mathf.Lerp(-.34f, .18f, t) - .40f * Mathf.Exp(-t * 16f);

        private static Mesh CreateTravelerFaceShell()
        {
            const int cols = 56;
            const int rows = 44;
            const float minY = .340f;
            const float maxY = .556f;
            const float maxAngle = 60f * Mathf.Deg2Rad;
            var verts = new Vector3[(cols + 1) * (rows + 1)];
            var faceNormals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[cols * rows * 6];
            int v = 0;
            for (int r = 0; r <= rows; r++)
            {
                float vt = r / (float)rows;
                float y = Mathf.Lerp(minY, maxY, vt);
                int ring = 1;
                while (ring < TravelerHead.Length - 1 && TravelerHead[ring].y < y) ring++;
                var lower = TravelerHead[ring - 1];
                var upper = TravelerHead[ring];
                float blend = Mathf.InverseLerp(lower.y, upper.y, y);
                float width = Mathf.Lerp(lower.width, upper.width, blend);
                float depth = Mathf.Lerp(lower.depth, upper.depth, blend);
                float forward = Mathf.Lerp(lower.forward, upper.forward, blend);
                for (int c = 0; c <= cols; c++)
                {
                    float ut = c / (float)cols;
                    float theta = Mathf.Lerp(-maxAngle, maxAngle, ut);
                    float sx = Mathf.Sin(theta);
                    float cz = Mathf.Cos(theta);
                    float px = Mathf.Sign(sx) * Mathf.Pow(Mathf.Abs(sx), TravelerHeadRoundness) * width;
                    float pz = forward + Mathf.Sign(cz) * Mathf.Pow(Mathf.Abs(cz), TravelerHeadRoundness) * depth;
                    Vector3 radial = new Vector3(sx, 0f, cz).normalized;
                    // Feather edge slightly closer to the scalp at the outer perimeter so the shell sits seamlessly.
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(ut, 1f - ut), Mathf.Min(vt, 1f - vt)) * 6f);
                    float offset = Mathf.Lerp(.0006f, .0024f, edge);
                    // A single continuous surface keeps the bridge, tip and cheeks on the
                    // expression texture even as the head turns in the phone sequence.
                    float relief = Sculpt(px, y);
                    verts[v] = TravelerRig.HeadPoint(new Vector3(px, y, pz + edge * relief) + radial * offset);
                    // The head profile changes slope at each ring. Shade the broad planes
                    // continuously and retain a softer gradient for the sculpted features.
                    const float step = .002f;
                    float nx = (Sculpt(px - step, y) - Sculpt(px + step, y)) / (2f * step);
                    float ny = (Sculpt(px, y - step) - Sculpt(px, y + step)) / (2f * step);
                    float tilt = FaceTilt(vt);
                    faceNormals[v] = (new Vector3(sx * .88f, tilt, cz)
                        + new Vector3(nx, ny, 0f) * (.37f * edge)).normalized;
                    uvs[v] = new Vector2(ut, vt);
                    v++;
                }
            }
            int ti = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * (cols + 1) + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + (cols + 1);
                    int i3 = i2 + 1;
                    // Clockwise from +Z so outward normals point +Z and front-face rendering is visible.
                    tris[ti++] = i0; tris[ti++] = i1; tris[ti++] = i3;
                    tris[ti++] = i0; tris[ti++] = i3; tris[ti++] = i2;
                }
            }
            var mesh = new Mesh { name = "Traveler face shell" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.normals = faceNormals;
            mesh.RecalculateBounds();
            return mesh;

            static float Sculpt(float px, float y)
            {
                float x = Mathf.Abs(px);
                float bridge = .010f * Falloff(x / .014f, (y - .462f) / .034f);
                float tip = .009f * Falloff(x / .013f, (y - .442f) / .013f);
                float wing = .005f * Falloff((x - .012f) / .009f, (y - .437f) / .009f);
                float cheek = .005f * Falloff((x - .055f) / .036f, (y - .440f) / .026f);
                float brow = .004f * Falloff((x - .039f) / .033f, (y - .505f) / .014f);
                float lid = .002f * Falloff((x - .039f) / .019f, (y - .480f) / .011f);
                float lips = .004f * Falloff(x / .026f, (y - .399f) / .014f);
                float chin = .004f * Falloff(x / .033f, (y - .365f) / .018f);
                return bridge + tip + wing + cheek + brow + lid + lips + chin;
            }

            static float Falloff(float x, float y) => Mathf.Exp(-x * x - y * y);
        }

        private static void AddCap(ModelBuilder model, Vector3 origin)
        {
            model.Profile(origin, Paint.Navy, 1f, 28,
                (0f, .137f, .153f, -.003f), (.044f, .139f, .154f, -.003f),
                (.091f, .120f, .132f, -.009f), (.128f, .076f, .091f, -.013f),
                (.141f, .024f, .030f, -.016f));
            model.Profile(origin, Paint.Rust, 1f, 28,
                (.006f, .139f, .155f, -.003f), (.019f, .140f, .157f, -.003f));
            model.RoundedBox(origin.x, origin.y + .008f, origin.z + .161f, .208f, .018f, .133f, Paint.Navy, .008f);
            model.RoundedBox(origin.x, origin.y + .057f, origin.z + .145f, .054f, .034f, .009f, Paint.Amber, .004f);
            model.RoundedBox(origin.x, origin.y + .143f, origin.z - .016f, .034f, .016f, .034f, Paint.Navy, .007f);
        }

        private static Mesh CreateTakenOffShoes()
        {
            var model = new ModelBuilder();
            AddTravelerBoot(model, new Vector3(-.12f, .065f, 0f));
            AddTravelerBoot(model, new Vector3(.12f, .065f, .03f));
            return model.Build("Taken-off shoes");
        }

        private static Texture2D CreateTravelerFaceTexture(FaceExpression expression)
        {
            bool worker = expression == FaceExpression.DockWorker;
            bool surprised = worker || expression == FaceExpression.Surprised;
            bool sleeping = expression == FaceExpression.Sleeping;
            bool yawning = expression == FaceExpression.Yawning;
            const int size = 256;
            var pixels = new Color[size * size];
            Color skin = new Color(232f / 255f, 185f / 255f, 151f / 255f, 1f);
            Color skinShadow = new Color(198f / 255f, 146f / 255f, 114f / 255f, 1f);
            Color skinWarm = new Color(224f / 255f, 154f / 255f, 128f / 255f, 1f);
            Color skinLight = new Color(244f / 255f, 206f / 255f, 178f / 255f, 1f);
            Color brow = new Color(46f / 255f, 36f / 255f, 33f / 255f, 1f);
            Color lash = new Color(34f / 255f, 26f / 255f, 25f / 255f, 1f);
            Color sclera = new Color(246f / 255f, 245f / 255f, 242f / 255f, 1f);
            Color scleraShade = new Color(212f / 255f, 206f / 255f, 204f / 255f, 1f);
            Color irisOuter = new Color(56f / 255f, 38f / 255f, 30f / 255f, 1f);
            Color irisInner = new Color(149f / 255f, 93f / 255f, 54f / 255f, 1f);
            Color pupil = new Color(20f / 255f, 16f / 255f, 16f / 255f, 1f);
            Color upperLip = new Color(184f / 255f, 114f / 255f, 102f / 255f, 1f);
            Color lowerLip = new Color(204f / 255f, 134f / 255f, 120f / 255f, 1f);
            Color mouthDark = new Color(62f / 255f, 28f / 255f, 30f / 255f, 1f);
            Color teeth = new Color(238f / 255f, 234f / 255f, 224f / 255f, 1f);

            for (int y = 0; y < size; y++)
            {
                float v = (y + .5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size;
                    float dx = u - .5f;
                    Color c = skin;
                    // Subtle forehead & cheek lighting and nose/chin shadows, fading cleanly to exact skin at borders.
                    float borderFade = SStep(0f, 1f, Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 7f);
                    float browShade = SoftEllipse(u, v, .5f, .70f, .28f, .08f);
                    c = Color.Lerp(c, skinShadow, browShade * .18f * borderFade);
                    float noseBridgeLight = SoftEllipse(u, v, .5f, .57f, .035f, .12f);
                    c = Color.Lerp(c, skinLight, noseBridgeLight * .28f * borderFade);
                    float underNoseShadow = SoftEllipse(u, v, .5f, .40f, .06f, .028f);
                    c = Color.Lerp(c, skinShadow, underNoseShadow * .35f * borderFade);
                    float chinLight = SoftEllipse(u, v, .5f, .11f, .08f, .05f);
                    c = Color.Lerp(c, skinLight, chinLight * .22f * borderFade);
                    float underLipShadow = SoftEllipse(u, v, .5f, .175f, .08f, .025f);
                    c = Color.Lerp(c, skinShadow, underLipShadow * .30f * borderFade);

                    // Symmetric facial features (eyes, eye sockets, cheekbones, eyebrows).
                    float su = .5f + Mathf.Abs(dx);
                    c = Color.Lerp(c, skinShadow, SoftEllipse(su, v, .549f, .441f, .029f, .020f) * .82f);
                    c = Color.Lerp(c, upperLip, SoftEllipse(su, v, .535f, .435f, .017f, .010f) * .66f);
                    c = Color.Lerp(c, skinLight, SoftEllipse(u, v, .495f, .481f, .034f, .026f) * .58f);
                    float cheekBlush = SoftEllipse(su, v, .716f, .50f, .143f, .087f);
                    c = Color.Lerp(c, skinWarm, cheekBlush * .56f * borderFade);
                    if (worker)
                    {
                        float freckles = SoftEllipse(su, v, .698f, .517f, .009f, .009f)
                            + SoftEllipse(su, v, .735f, .533f, .008f, .008f)
                            + SoftEllipse(su, v, .753f, .501f, .011f, .010f);
                        c = Color.Lerp(c, brow, freckles * .48f);
                    }
                    float socketShade = SoftEllipse(su, v, .66f, .67f, .11f, .065f);
                    c = Color.Lerp(c, skinShadow, socketShade * .46f * borderFade);

                    // Eyebrows: arched and tapered outward.
                    float browArch = surprised ? .805f : yawning ? .749f : .756f;
                    float browT = Mathf.InverseLerp(.565f, .765f, su);
                    if (browT > 0f && browT < 1f)
                    {
                        float archOffset = Mathf.Sin(browT * Mathf.PI) * (surprised ? .022f : .026f) + browT * (surprised ? -.048f : .005f);
                        float by = browArch + archOffset - (worker ? .075f * browT : 0f);
                        float thickness = Mathf.Lerp(.019f, .004f, browT * browT);
                        float d = Mathf.Abs(v - by) / thickness;
                        float taper = SStep(0f, 1f, browT * 6f) * SStep(0f, 1f, (1f - browT) * 5f);
                        float a = (1f - SStep(.45f, 1.15f, d)) * taper;
                        c = Color.Lerp(c, brow, a * .90f);
                    }

                    // Almond human eye (open, sleeping closed, or yawning squinted).
                    float eyeCx = worker ? .679f : .658f;
                    float eyeRx = worker ? .105f : .091f;
                    float eyeRy = surprised ? .045f : yawning ? .010f : .036f;
                    float ex = (su - eyeCx) / eyeRx;
                    float eyeCy = .647f + ex * .007f;
                    float ey = (v - eyeCy) / Mathf.Max(.010f, eyeRy);
                    float almondLimit = Mathf.Pow(Mathf.Max(0f, 1f - ex * ex), .77f);
                    float upperCurve = almondLimit * (1f + .10f * Mathf.Sin((ex + 1f) * Mathf.PI * .5f));
                    float lowerCurve = -almondLimit * .74f;
                    if (Mathf.Abs(ex) < 1.18f)
                    {
                        if (sleeping)
                        {
                            // Peaceful closed eyelid: smooth downward-curved lash arc with soft upper eyelid shade.
                            float lidArcY = eyeCy - .008f - (1f - ex * ex) * .014f;
                            float lidShade = SoftEllipse(su, v, eyeCx, eyeCy + .010f, eyeRx * .95f, .028f);
                            c = Color.Lerp(c, skinShadow, lidShade * .26f);
                            float closedD = Mathf.Abs(v - lidArcY) / .0075f;
                            float closedMask = (1f - SStep(.3f, 1.1f, closedD)) * SStep(1.02f, .82f, Mathf.Abs(ex));
                            c = Color.Lerp(c, lash, closedMask * .92f);
                        }
                        else
                        {
                            // Eyelid crease above upper eye.
                            float creaseY = eyeCy + (upperCurve * eyeRy) + .018f;
                            float creaseD = Mathf.Abs(v - creaseY) / .0055f;
                            float creaseMask = (1f - SStep(.3f, 1.1f, creaseD)) * Mathf.Clamp01(1f - Mathf.Abs(ex) * .92f);
                            c = Color.Lerp(c, skinShadow, creaseMask * .48f);

                            // Inside eye opening.
                            float insideTop = SStep(.08f, -.08f, ey - upperCurve);
                            float insideBot = SStep(-.08f, .08f, ey - lowerCurve);
                            float eyeMask = insideTop * insideBot * SStep(1.04f, .92f, Mathf.Abs(ex));
                            if (eyeMask > .001f)
                            {
                                float topShade = SStep(.2f, .95f, ey / Mathf.Max(.2f, upperCurve));
                                Color eyeCol = Color.Lerp(sclera, scleraShade, topShade * .45f);
                                float irisR = surprised ? .040f : .042f;
                                float idx = su - (eyeCx - .007f);
                                float idy = v - (.647f + (surprised ? .009f : .006f));
                                float idist = Mathf.Sqrt(idx * idx + idy * idy);
                                float irisMask = 1f - SStep(irisR * .82f, irisR, idist);
                                if (irisMask > .001f)
                                {
                                    float ringT = Mathf.Clamp01(idist / irisR);
                                    Color irisCol = Color.Lerp(irisInner, irisOuter, SStep(.61f, .89f, ringT));
                                    irisCol = Color.Lerp(irisCol, pupil, Mathf.Clamp01((idy / irisR) * .6f + .2f) * .45f);
                                    float pupilMask = 1f - SStep(irisR * .43f, irisR * .56f, idist);
                                    irisCol = Color.Lerp(irisCol, pupil, pupilMask);
                                    float specDx = idx * Mathf.Sign(dx) - .013f;
                                    float specDy = idy - .014f;
                                    float spec = 1f - SStep(.005f, .011f, Mathf.Sqrt(specDx * specDx + specDy * specDy));
                                    irisCol = Color.Lerp(irisCol, Color.white, spec * .95f);
                                    eyeCol = Color.Lerp(eyeCol, irisCol, irisMask);
                                }
                                c = Color.Lerp(c, eyeCol, eyeMask);
                            }

                            // Crisp dark upper eyelash line + soft lower lash hint.
                            float lashTopY = eyeCy + upperCurve * eyeRy;
                            float lashD = Mathf.Abs(v - lashTopY) / (surprised ? .009f : .011f);
                            float lashMask = (1f - SStep(.3f, 1.1f, lashD)) * SStep(1.06f, .86f, Mathf.Abs(ex));
                            c = Color.Lerp(c, lash, lashMask * .92f);

                            float lashBotY = eyeCy + lowerCurve * eyeRy;
                            float botD = Mathf.Abs(v - lashBotY) / .0045f;
                            float botMask = (1f - SStep(.2f, 1.1f, botD)) * SStep(.96f, .70f, Mathf.Abs(ex));
                            c = Color.Lerp(c, skinShadow, botMask * .42f);
                        }
                    }

                    // Mouth & lips.
                    if (surprised || yawning)
                    {
                        float mx = dx / (worker ? .123f : yawning ? .087f : .098f);
                        float my = (v - (yawning ? .254f : .275f)) / (worker ? .067f : yawning ? .093f : .040f);
                        if (!yawning) my = (my + .46f * mx * mx) * (1f + .72f * mx * mx);
                        float md = Mathf.Sqrt(mx * mx + my * my);
                        float lipRim = 1f - SStep(.82f, 1.12f, md);
                        c = Color.Lerp(c, my > 0f ? upperLip : lowerLip, lipRim * .80f);
                        float cavity = 1f - SStep(.66f, .84f, md);
                        if (cavity > .001f)
                        {
                            Color mCol = Color.Lerp(mouthDark, upperLip,
                                SoftEllipse(mx, my, 0f, -.60f, .64f, .45f) * .62f);
                            float teethMask = SStep(.25f, .52f, my) * (1f - SStep(.55f, .78f, Mathf.Abs(mx)));
                            mCol = Color.Lerp(mCol, teeth, teethMask * .72f);
                            c = Color.Lerp(c, mCol, cavity);
                        }
                    }
                    else
                    {
                        float mouthW = .113f;
                        float mx = dx / mouthW;
                        if (Mathf.Abs(mx) < 1.15f)
                        {
                            float curve = mx * mx * (sleeping ? .008f : -.005f);
                            float cupid = .0055f * Mathf.Cos(Mathf.Clamp(mx * 3.1f, -Mathf.PI, Mathf.PI)) * (1f - Mathf.Abs(mx));
                            float lipCenterY = .274f + curve;
                            float upperTop = lipCenterY + .018f * (1f - mx * mx) + cupid;
                            float lowerBot = lipCenterY - .022f * (1f - mx * mx * .85f);
                            float inUpper = SStep(.005f, -.004f, v - upperTop) * SStep(-.004f, .004f, v - lipCenterY)
                                * SStep(1.04f, .82f, Mathf.Abs(mx));
                            float inLower = SStep(.004f, -.004f, v - lipCenterY) * SStep(-.005f, .005f, v - lowerBot)
                                * SStep(1.00f, .76f, Mathf.Abs(mx));
                            c = Color.Lerp(c, upperLip, inUpper * .72f);
                            c = Color.Lerp(c, lowerLip, inLower * .68f);
                            float lipShine = SoftEllipse(u, v, .5f, .263f, .040f, .008f);
                            c = Color.Lerp(c, skinLight, lipShine * .32f * inLower);
                            float lineD = Mathf.Abs(v - lipCenterY) / .0038f;
                            float lineMask = (1f - SStep(.2f, 1.1f, lineD)) * SStep(1.02f, .78f, Mathf.Abs(mx));
                            c = Color.Lerp(c, mouthDark, lineMask * .62f);
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = worker ? "Dock worker face" : surprised ? "Traveler face (surprised)" : "Traveler face",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;

            static float SStep(float edge0, float edge1, float x)
            {
                float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
                return t * t * (3f - 2f * t);
            }

            static float SoftEllipse(float x, float y, float cx, float cy, float rx, float ry)
            {
                float ex = (x - cx) / rx;
                float ey = (y - cy) / ry;
                return 1f - SStep(0f, 1f, Mathf.Sqrt(ex * ex + ey * ey));
            }
        }

        internal const float ExteriorStairLandingLength = 2.0f;
        internal const float StairRailX = .80f;
        internal const float StairRailHeight = .86f;
        internal const float ExteriorStairApproach = .85f;
        internal const int StoreySteps = 18;
        internal static int ExteriorSteps(float height) => Mathf.CeilToInt(height / .19f);
        internal const float StairWallOffset = 1f;
        internal const float RoofOverhang = .145f;
        private const float StairWallHalf = HotelStairOpening + .25f;
        internal static float TowerWindowZ(float depth) => -(depth * .5f + StairWallHalf) * .5f;

        internal static Mesh Staircase(float height, float run, float roofSide)
        {
            var model = new ModelBuilder();
            int steps = ExteriorSteps(height);
            float stepH = height / steps;
            float stepD = run / steps;
            for (int i = 0; i < steps; i++)
            {
                model.RoundedBox(0f, (i + .5f) * stepH - .09f, (i + .5f) * stepD,
                    1.64f, stepH + .18f, stepD, Paint.Silver, .024f);
                if (i == 0 || i == steps - 1)
                    model.RoundedBox(0f, (i + 1) * stepH + .004f, i * stepD + .06f,
                        1.45f, .016f, .065f, Paint.Amber, .025f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * StairRailX;
                if (side != roofSide)
                    model.Limb(new Vector3(x, .22f, 0f), new Vector3(x, height + .22f, run), .16f, Paint.Steel);
                model.Pipe(new Vector3(x, StairRailHeight, 0f), new Vector3(x, height + StairRailHeight, run), .035f, Paint.Boots);
                int posts = Mathf.CeilToInt(run / .78f);
                for (int i = 0; i <= posts; i++)
                {
                    float t = i / (float)posts;
                    var foot = new Vector3(x, height * t - .04f, run * t);
                    model.Pipe(foot, foot + Vector3.up * .90f, .034f, Paint.Steel);
                }
            }
            float landingZ = run + ExteriorStairLandingLength * .5f;
            // Meet the roof lip edge to edge. Overlapping horizontal faces shimmer at grazing angles.
            const float inner = StairWallOffset - RoofOverhang, outer = .82f;
            model.Box(roofSide * (inner - outer) * .5f, height - .11f, landingZ,
                inner + outer, .22f, ExteriorStairLandingLength, Paint.Silver, .006f);
            model.RoundedBox(-roofSide * .79f, height + .49f, landingZ, .085f, .98f, ExteriorStairLandingLength, Paint.Steel, .025f);
            model.RoundedBox(roofSide * .05f, height + .49f, run + ExteriorStairLandingLength - .05f,
                1.59f, .98f, .10f, Paint.Steel, .025f);
            var corner = new Vector3(-roofSide * .79f, height + .99f, run + ExteriorStairLandingLength - .05f);
            model.Pipe(new Vector3(corner.x, corner.y, run), corner, .045f, Paint.Boots);
            model.Pipe(corner, new Vector3(roofSide * .84f, corner.y, corner.z), .045f, Paint.Boots);
            return model.Build("Staircase");
        }

        internal static Mesh Escalator(float height)
        {
            var model = new ModelBuilder();
            int steps = Mathf.Max(8, Mathf.RoundToInt(height * 2.5f));
            float run = Mathf.Min(5.4f, height * .72f);
            float stepH = height / steps;
            float stepD = run / steps;
            for (int i = 0; i < steps; i++)
                model.Box(0f, (i + .5f) * stepH, (i + .5f) * stepD, 1.30f, stepH * .85f, stepD + .02f, Paint.Steel, .01f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Limb(new Vector3(side * .72f, .45f, 0f), new Vector3(side * .72f, height + .45f, run), .11f, Paint.Cyan);
                model.Limb(new Vector3(side * .72f, .92f, 0f), new Vector3(side * .72f, height + .92f, run), .055f, Paint.Boots);
            }
            return model.Build("Escalator");
        }

        internal static int LadderIntervals(float height) => Mathf.Max(6, Mathf.RoundToInt(height * 2.6f));

        internal static Vector2 BrokenLadderGap(float height)
        {
            int intervals = LadderIntervals(height);
            float spacing = height / intervals;
            return new Vector2(intervals / 2 - 2, intervals / 2 + 2) * spacing;
        }

        internal static Mesh Ladder(float height, Vector2 gap)
        {
            var model = new ModelBuilder();
            float top = height + .87f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (gap == Vector2.zero) Rail(side, 0f, top);
                else
                {
                    Rail(side, 0f, gap.x + .035f);
                    Rail(side, gap.y - .035f, top);
                }
            }
            int rungs = LadderIntervals(height);
            for (int i = 1; i <= rungs + 1; i++)
            {
                float y = i * (height / rungs);
                if (y > gap.x + .01f && y < gap.y - .01f) continue;
                model.Box(0f, y, 0f, .52f, .045f, .045f, Paint.Amber, .008f);
            }
            return model.Build("Ladder");

            void Rail(int side, float bottom, float end) =>
                model.Box(side * .26f, (bottom + end) * .5f, 0f, .06f, end - bottom, .06f, Paint.Steel, .01f);
        }

        internal static Mesh ElevatorShaft(float height)
        {
            var model = new ModelBuilder();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    model.Box(sx * .78f, height * .5f, sz * .78f, .10f, height, .10f, Paint.Boots, .015f);
            model.Box(0f, 1.15f, 0f, 1.46f, 2.25f, 1.46f, Paint.Silver, .03f);
            model.Box(0f, 1.15f, .74f, 1.05f, 1.95f, .06f, Paint.Cyan, .012f);
            model.Box(0f, height + .12f, 0f, 1.72f, .24f, 1.72f, Paint.Navy, .02f);
            return model.Build("Elevator shaft");
        }

        internal const float BuildingWallThickness = .36f;
        internal const float ShopDoorWidth = 1.65f;
        internal const float BuildingDoorHeight = 2.15f;
        internal const float BuildingStoryHeight = 2.90f;
        internal const float BuildingWindowWidth = 1.25f;
        internal const float BuildingWindowHeight = 1.10f;
        internal const float BuildingWindowSill = .88f;
        internal const float BuildingWindowCenter = BuildingWindowSill + BuildingWindowHeight * .5f;
        internal const float HouseWindowOffset = -1.4f;
        internal const float HotelStoreyHeight = 3.25f;
        internal const float HotelStairHalfRun = 2.88f;
        internal const float HotelStairOpening = 3.05f;
        private const float GroundFloorFinishHeight = .035f;

        internal static Mesh WindowFrame(bool thick)
        {
            var model = new ModelBuilder();
            Paint frame = thick ? Paint.Steel : Paint.Ivory;
            float bar = thick ? .14f : .08f;
            float halfWidth = BuildingWindowWidth * .5f;
            float halfHeight = BuildingWindowHeight * .5f;
            float midWall = -BuildingWallThickness * .5f;
            float frameDepth = BuildingWallThickness + .10f;
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(0f, side * (halfHeight + bar * .5f), midWall, BuildingWindowWidth + 2f * bar,
                    bar, frameDepth, frame, .014f);
                model.Box(side * (halfWidth + bar * .5f), 0f, midWall, bar, BuildingWindowHeight,
                    frameDepth, frame, .014f);
                float sillDepth = side > 0 ? .030f : -BuildingWallThickness - .030f;
                model.Box(0f, side * (halfHeight + .022f), .022f, BuildingWindowWidth + .05f,
                    .036f, .075f, Paint.Boots, .008f);
                model.Box(side * (halfWidth + .022f), 0f, .022f, .036f, BuildingWindowHeight,
                    .075f, Paint.Boots, .008f);
                model.Box(0f, -halfHeight - .065f, sillDepth, BuildingWindowWidth + 2f * bar + .12f,
                    .095f, .116f, Paint.Silver, .023f);
            }
            return model.Build(thick ? "Reinforced window frame" : "Window frame");
        }

        internal static Mesh WindowGlass(bool thick)
        {
            var model = new ModelBuilder();
            if (thick)
            {
                model.Box(-BuildingWindowWidth / 6f, 0f, 0f, .07f, BuildingWindowHeight, .12f, Paint.Steel, .01f);
                model.Box(BuildingWindowWidth / 6f, 0f, 0f, .07f, BuildingWindowHeight, .12f, Paint.Steel, .01f);
            }
            model.Box(0f, 0f, 0f, BuildingWindowWidth - .04f, BuildingWindowHeight - .04f,
                thick ? .10f : .04f, thick ? Paint.Navy : Paint.Cyan, .008f);
            return model.Build(thick ? "Thick window glass" : "Window glass");
        }

        internal static Mesh BrokenWindowGlass()
        {
            var model = new ModelBuilder();
            float halfWidth = BuildingWindowWidth * .5f;
            float halfHeight = BuildingWindowHeight * .5f;
            model.GlassEdge(new Vector2(-halfWidth, -halfHeight), Vector2.right, Vector2.up,
                (0f, .23f), (.12f, .35f), (.22f, .11f), (.30f, .18f), (.40f, .012f),
                (.57f, .044f), (.75f, .013f), (.89f, .11f), (1.06f, .072f), (1.25f, .21f));
            model.GlassEdge(new Vector2(halfWidth, halfHeight), Vector2.left, Vector2.down,
                (0f, .31f), (.14f, .22f), (.24f, .27f), (.29f, .12f), (.43f, .17f), (.53f, .012f));
            model.GlassEdge(new Vector2(-halfWidth, halfHeight), Vector2.down, Vector2.right,
                (0f, .22f), (.11f, .09f), (.22f, .14f), (.36f, .012f));
            return model.Build("Jagged glass in frame");
        }

        internal static Mesh ShopDoorSurround()
        {
            var model = new ModelBuilder();
            const float jambWidth = .17f;
            const float jambDepth = BuildingWallThickness + .14f;
            const float height = BuildingDoorHeight;
            const float width = ShopDoorWidth;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (width + jambWidth) * .5f;
                model.RoundedBox(x, height * .5f, 0f, jambWidth, height, jambDepth, Paint.Steel, .030f);
                model.RoundedBox(x + side * .05f, .13f, 0f, jambWidth + .10f, .26f, jambDepth + .04f, Paint.Boots, .025f);
                model.RoundedBox(x, height * .5f, .25f, .065f, height - .14f, .028f, Paint.Silver, .009f);
                model.RoundedBox(x, height * .5f, -.25f, .065f, height - .14f, .028f, Paint.Silver, .009f);
            }
            model.RoundedBox(0f, height + .09f, 0f, width + 2f * jambWidth, .18f, jambDepth, Paint.Steel, .034f);
            return model.Build("Street shop door surround");
        }

        internal static Mesh BuildingDoor(float width)
        {
            var model = new ModelBuilder();
            // The left jamb is the door's pivot.
            model.Box(width * .5f, BuildingDoorHeight * .5f, 0f, width - .035f, BuildingDoorHeight - .04f, .10f, Paint.Rust, .02f);
            model.Box(width * .5f, 1.54f, 0f, width - .27f, .67f, .116f, Paint.Boots, .012f);
            model.Box(width * .5f, 1.54f, 0f, width - .32f, .62f, .124f, Paint.Navy, .012f);
            model.RoundedBox(width * .5f, .177f, 0f, width - .12f, .23f, .114f, Paint.Steel, .014f);
            model.RoundedBox(width - .15f, .98f, 0f, .086f, .198f, .128f, Paint.Boots, .016f);
            model.RoundedBox(width - .15f, 1.02f, 0f, .048f, .048f, .174f, Paint.Amber, .02f);
            for (int side = -1; side <= 1; side += 2)
                model.RoundedBox(width - .214f, 1.02f, side * .083f, .17f, .036f, .024f, Paint.Amber, .012f);
            return model.Build("Building door");
        }

        internal static Mesh LobbyGlassDoorFrame(float width, float height)
        {
            var model = new ModelBuilder();
            const float bar = .085f;
            model.Box(width * .5f, height - bar * .5f, 0f, width - .02f, bar, .09f, Paint.Denim, .01f);
            model.Box(width * .5f, bar * .5f + .02f, 0f, width - .02f, bar, .09f, Paint.Denim, .01f);
            model.Box(bar * .5f + .01f, height * .5f, 0f, bar, height - .04f, .09f, Paint.Denim, .01f);
            model.Box(width - bar * .5f - .01f, height * .5f, 0f, bar, height - .04f, .09f, Paint.Denim, .01f);
            model.Box(width * .5f, 1.04f, 0f, width - .14f, .07f, .10f, Paint.Steel, .01f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.RoundedBox(width - .16f, 1.04f, side * .076f, .036f, .42f, .036f, Paint.Amber, .018f);
                model.RoundedBox(width * .5f, 1.04f, side * .052f, width - .40f, .024f, .01f, Paint.Ivory, .004f);
                model.RoundedBox(width - .16f, 1.04f + side * .16f, 0f, .039f, .039f, .16f, Paint.Steel, .018f);
            }
            return model.Build("Lobby glass door frame");
        }

        internal static Mesh LobbyGlassDoorPane(float width, float height)
        {
            var model = new ModelBuilder();
            model.Box(width * .5f, height * .5f, 0f, width - .18f, height - .20f, .04f, Paint.Cyan);
            return model.Build("Lobby glass door pane");
        }

        internal static Mesh SlidingBalconyFrame(float width, float height)
        {
            var model = new ModelBuilder();
            const float bar = .085f;
            model.Box(0f, height - bar * .5f, 0f, width, bar, .09f, Paint.Denim, .01f);
            model.Box(0f, bar * .5f, 0f, width, bar, .09f, Paint.Denim, .01f);
            model.Box(-width * .5f + bar * .5f, height * .5f, 0f, bar, height, .09f, Paint.Denim, .01f);
            model.Box(width * .5f - bar * .5f, height * .5f, 0f, bar, height, .09f, Paint.Denim, .01f);
            model.Box(0f, height * .5f, 0f, .06f, height - bar * 2f, .08f, Paint.Denim, .008f);
            model.Box(-width * .5f + .16f, 1.08f, 0f, .05f, .28f, .16f, Paint.Amber, .01f);
            return model.Build("Balcony sliding window frame");
        }

        internal static Mesh SlidingBalconyGlass(float width, float height)
        {
            var model = new ModelBuilder();
            model.Box(0f, height * .5f, 0f, width - .18f, height - .18f, .038f, Paint.Cyan);
            return model.Build("Balcony sliding window glass");
        }

        internal static Mesh Generator()
        {
            var model = new ModelBuilder();
            model.Box(0f, .46f, 0f, 1.56f, .92f, .96f, Paint.Amber, .04f);
            model.Box(0f, .98f, 0f, 1.44f, .12f, .86f, Paint.Boots, .02f);
            model.RoundedBox(-.52f, .52f, .49f, .36f, .42f, .06f, Paint.Boots, .025f);
            for (int slat = -2; slat <= 2; slat++)
                model.Box(-.52f, .52f + slat * .066f, .525f, .302f, .029f, .049f,
                    Paint.Steel, .009f, new Vector3(22f, 0f, 0f));
            model.RoundedBox(0f, .105f, 0f, 1.59f, .15f, .99f, Paint.Steel, .06f);
            model.Box(.46f, .56f, .49f, .38f, .32f, .06f, Paint.Cyan, .01f);
            model.RoundedBox(.62f, 1.18f, -.25f, .12f, .36f, .12f, Paint.Boots, .059f);
            model.RoundedBox(.62f, 1.065f, -.25f, .194f, .062f, .194f, Paint.Steel, .096f);
            model.RoundedBox(.62f, 1.36f, -.25f, .16f, .037f, .16f, Paint.Steel, .079f);
            return model.Build("Power generator");
        }

        internal static Mesh RooftopBridge(float length)
        {
            var model = new ModelBuilder();
            model.Box(0f, -.06f, 0f, 1.85f, .20f, length, Paint.OchreSkin, .02f);
            for (int side = -1; side <= 1; side += 2)
                model.Box(side * .88f, .46f, 0f, .09f, .92f, length, Paint.Steel, .015f);
            return model.Build("Rooftop bridge");
        }

        internal static Mesh RescueBeacon()
        {
            var model = new ModelBuilder();
            model.Box(0f, 7f, 0f, .55f, 14f, .55f, Paint.Cyan, .08f);
            model.Box(0f, 14.4f, 0f, 1.4f, 1.4f, 1.4f, Paint.Amber, .12f);
            return model.Build("Rescue beacon");
        }

        internal static Mesh BatteryPack()
        {
            var model = new ModelBuilder();
            model.Box(0f, .08f, 0f, .18f, .16f, .10f, Paint.Amber, .015f);
            model.Box(-.04f, .17f, 0f, .04f, .03f, .04f, Paint.Silver, .005f);
            model.Box(.04f, .17f, 0f, .04f, .03f, .04f, Paint.Boots, .005f);
            return model.Build("Battery pack");
        }

        internal static Mesh Medkit()
        {
            var model = new ModelBuilder();
            model.Box(0f, .09f, 0f, .34f, .18f, .24f, Paint.Ivory, .02f);
            model.Box(0f, .185f, 0f, .16f, .02f, .05f, Paint.Rust, .004f);
            model.Box(0f, .185f, 0f, .05f, .02f, .16f, Paint.Rust, .004f);
            return model.Build("Medkit");
        }

        internal static Mesh DecoyCan()
        {
            var model = new ModelBuilder();
            model.Box(0f, .10f, 0f, .14f, .20f, .14f, Paint.Cyan, .02f);
            model.Box(0f, .21f, 0f, .10f, .04f, .10f, Paint.Amber, .008f);
            return model.Build("Noise decoy");
        }

        internal static Mesh HotelLoot(InventoryItem item)
        {
            var model = new ModelBuilder();
            switch (item)
            {
                case InventoryItem.Bag:
                    model.Box(0f, .19f, 0f, .42f, .36f, .26f, Paint.Denim, .045f);
                    model.Box(0f, .14f, .135f, .30f, .18f, .08f, Paint.Navy, .024f);
                    model.Box(0f, .38f, 0f, .15f, .047f, .05f, Paint.Boots, .012f);
                    model.Box(0f, .23f, .18f, .24f, .023f, .018f, Paint.Amber);
                    break;
                case InventoryItem.RoomKey:
                    model.Box(-.045f, .030f, 0f, .12f, .055f, .09f, Paint.Amber, .012f);
                    model.Box(.052f, .028f, 0f, .11f, .025f, .034f, Paint.Silver);
                    model.Box(.09f, .028f, .025f, .035f, .025f, .045f, Paint.Silver);
                    break;
                case InventoryItem.Cap:
                    AddCap(model, Vector3.zero);
                    break;
                case InventoryItem.Shoes:
                    return CreateTakenOffShoes();
                case InventoryItem.Outfit:
                    model.RoundedBox(0f, .047f, 0f, .44f, .09f, .33f, Paint.Denim, .033f);
                    model.RoundedBox(0f, .126f, 0f, .40f, .085f, .30f, Paint.Jacket, .031f);
                    model.Box(0f, .170f, 0f, .013f, .006f, .29f, Paint.Silver);
                    for (int side = -1; side <= 1; side += 2)
                        model.Box(.055f * side, .181f, .092f, .088f, .028f, .078f,
                            Paint.DeepGreen, .011f, new Vector3(0, side * 26f, 0));
                    break;
                case InventoryItem.Cloth:
                    model.Box(0f, .035f, 0f, .24f, .06f, .17f, Paint.Bandage, .018f);
                    model.Box(.018f, .07f, -.014f, .20f, .028f, .15f, Paint.Ivory, .012f);
                    break;
                case InventoryItem.Brochure:
                    model.Box(0f, .014f, 0f, .20f, .028f, .28f, Paint.Cyan, .005f);
                    model.Box(0f, .03f, .06f, .14f, .006f, .045f, Paint.Ivory);
                    break;
            }
            return model.Build(SurvivorInventory.Name(item));
        }

        internal static Mesh EquipmentButton(bool onPost)
        {
            var model = new ModelBuilder();
            if (onPost)
            {
                model.Box(0f, -.61f, -.035f, .065f, 1.23f, .065f, Paint.Steel, .008f);
                model.Box(0f, -1.22f, -.035f, .23f, .06f, .21f, Paint.Denim, .012f);
            }
            model.Box(0f, 0f, .018f, .17f, .24f, .04f, Paint.Ink, .012f);
            model.Box(0f, 0f, .051f, .095f, .095f, .042f, Paint.Amber, .016f);
            return model.Build("Equipment button");
        }

        internal static Mesh MovableCrate()
        {
            var model = new ModelBuilder();
            model.Box(0f, .52f, 0f, 1.04f, 1.04f, 1.04f, Paint.OchreSkin, .03f);
            model.Box(0f, .52f, 0f, 1.08f, .16f, 1.08f, Paint.Rust, .015f);
            return model.Build("Wooden crate");
        }

        internal static Mesh MovableCabinet()
        {
            var model = new ModelBuilder();
            model.Box(0f, .86f, 0f, 1.24f, 1.72f, .72f, Paint.Steel, .03f);
            model.Box(0f, 1.25f, .37f, 1.06f, .04f, .03f, Paint.Boots, .008f);
            model.Box(0f, .55f, .37f, 1.06f, .04f, .03f, Paint.Boots, .008f);
            return model.Build("Metal cabinet");
        }

        internal static Mesh MovableBarrier()
        {
            var model = new ModelBuilder();
            model.Box(0f, .54f, 0f, 2.05f, 1.08f, .74f, Paint.Silver, .04f);
            model.Box(0f, .86f, 0f, 2.08f, .18f, .78f, Paint.Amber, .015f);
            return model.Build("Heavy barrier");
        }

        internal static Mesh BrokenProp(int variant)
        {
            var model = new ModelBuilder();
            Paint surface = variant == 0 ? Paint.Rust : variant == 1 ? Paint.Steel : Paint.Amber;
            float width = variant == 2 ? 1.78f : 1.04f;
            model.BrokenSlab(new Vector3(-.17f, .14f, -.03f), new Vector3(width, .49f, .09f),
                new Vector3(77f, 18f, -13f), surface, 194 + variant);
            model.BrokenSlab(new Vector3(.22f, .09f, .25f), new Vector3(width * .63f, .32f, .07f),
                new Vector3(82f, -39f, 9f), surface, 215 + variant);
            model.ScatterRubble(new Vector3(0f, 0f, .12f), new Vector2(width * .43f, .27f), 4, 121 + variant, surface);
            return model.Build("Broken barricade pieces");
        }

        private static readonly Dictionary<Mesh, Vector3> ClubGrips = new();
        internal static Vector3 ZombieGrip(Mesh pose) => ClubGrips[pose];

        // Match the sculpted coat, shoulder sockets and neckline in the same rest space.
        private static readonly Vector3 UndeadHip = new(0f, -.215f, 0f);
        private static Vector3 FitUndeadTorso(Vector3 point) =>
            new(point.x * .89f, UndeadHip.y + (point.y + .34f) * .85f, point.z * .86f);

        private static Mesh CreateZombie(EnemySettings.EnemyKind kind, out float wristY, float raised = 0, float reach = 0,
            float gaitPhase = -1f, float cycle = 0f, float grab = 0f, float bite = 0f)
        {
            var model = new ModelBuilder();
            bool fast = kind == EnemySettings.EnemyKind.Runner || kind == EnemySettings.EnemyKind.Charger;
            bool armored = kind == EnemySettings.EnemyKind.Armored;
            bool brute = kind == EnemySettings.EnemyKind.Brute || armored;
            bool ambusher = kind == EnemySettings.EnemyKind.Ambusher;
            bool croucher = kind == EnemySettings.EnemyKind.Croucher;
            bool lunger = kind == EnemySettings.EnemyKind.Lunger;
            Paint skin = fast ? Paint.OchreSkin : Paint.GreenSkin;
            if (kind == EnemySettings.EnemyKind.Runner) skin = Paint.Silver;
            if (brute) skin = Paint.OchreSkin;
            Paint clothing = kind switch
            {
                EnemySettings.EnemyKind.Brute or EnemySettings.EnemyKind.Runner => Paint.Rust,
                EnemySettings.EnemyKind.Ambusher => Paint.Ink,
                EnemySettings.EnemyKind.Croucher => Paint.OchreSkin,
                EnemySettings.EnemyKind.Tracker => Paint.Navy,
                EnemySettings.EnemyKind.Brawler => Paint.DeepGreen,
                EnemySettings.EnemyKind.Charger => Paint.Amber,
                EnemySettings.EnemyKind.Armored => Paint.Steel,
                EnemySettings.EnemyKind.Lunger => Paint.Rust,
                _ => Paint.Jacket
            };
            if (ambusher || lunger) skin = Paint.Silver;
            bool brawler = kind == EnemySettings.EnemyKind.Brawler;
            bool charger = kind == EnemySettings.EnemyKind.Charger;
            float shoulder = brute ? .33f : brawler || charger ? .27f : ambusher || lunger ? .19f : .225f;
            float sway = gaitPhase < 0f ? 0f : Mathf.Sin(gaitPhase * Mathf.PI * 2f);
            float stanceTime = fast ? .50f : brute || croucher ? .65f : .61f;
            float lift = fast ? .145f : brute ? .078f : .104f;
            for (int side = -1; side <= 1; side += 2)
            {
                float stance = brute ? .141f : .094f;
                if (gaitPhase >= 0f)
                    AddGaitLeg(model, side, gaitPhase, cycle, stance, stanceTime, side > 0 && !fast ? lift * .62f : lift);
                else AddWalkingLeg(model, side, fast ? .47f : .26f, 0f, stance);
            }
            float hips = brute ? .203f : .157f;
            model.Profile(Vector3.zero, Paint.Denim, .90f, 16,
                (-.284f, hips * .67f, .082f, 0f), (-.252f, hips, .109f, 0f),
                (-.189f, hips, .114f, 0f), (-.134f, hips * .86f, .096f, 0f));
            // Keep the sleeves and neck attached to the pitched chest, even in a deep hunch.
            Vector3 hip = UndeadHip;
            float lean = croucher ? 32f : fast || ambusher ? 19f : brute ? 6f : lunger ? 15f : 10f;
            Quaternion chest = Quaternion.Euler(lean + sway * sway * (fast ? 3f : 1.5f), 0f,
                fast ? -4f : lunger ? 9f : ambusher ? -7f : brute ? 2f : 5f);
            Quaternion strike = Quaternion.Euler(reach * (lunger ? 32f : 23f) - raised * 18f + grab * (14f + bite * 12f),
                sway * (fast ? -15f : -10f) - raised * 22f + reach * 15f, sway * (brute ? 4f : 8f));
            model.UndeadOutfit(kind, hip, strike * chest);
            int upperBody = model.VertexCount;
            Vector3 ChestPoint(Vector3 point) => hip + chest * (FitUndeadTorso(point) - hip);
            Vector3 grip = default;
            wristY = 0f;
            const float croucherScale = .73f;
            for (int side = -1; side <= 1; side += 2)
            {
                float armSwing = side * sway * (fast ? .105f : .067f);
                float lead = side > 0 ? 1f : .82f;
                Vector3 elbow;
                Vector3 wrist;
                if (grab > .01f)
                {
                    // Both arms reach forward and wrap inward around the player's shoulders while biting.
                    elbow = new Vector3(side * (shoulder + .06f), .02f + bite * .04f, .24f + bite * .05f);
                    wrist = new Vector3(side * (shoulder - .045f), .08f + bite * .03f, .58f + bite * .04f);
                }
                else
                {
                    // A slack arm trails the raised one. The runner keeps a more bent elbow.
                    float drag = side < 0 ? 1f - Mathf.Max(raised, reach) : 0f;
                    float walkReach = gaitPhase >= 0f ? .055f + Mathf.Abs(sway) * .028f : 0f;
                    elbow = new Vector3(side * (shoulder + .025f + raised * .09f - reach * .04f),
                        -.14f + armSwing * .45f + raised * .37f * lead - reach * .01f,
                        .105f + walkReach + armSwing - drag * .104f - raised * .105f + reach * .29f);
                    wrist = new Vector3(side * (shoulder + .005f + raised * .11f - reach * .14f * lead),
                        -.322f - .066f * drag + (fast ? .095f : 0f) + armSwing + raised * .64f * lead + reach * .35f,
                        .303f - drag * .205f + walkReach * 1.4f + armSwing * 1.6f - raised * .13f + reach * (lunger ? .62f : .46f));
                }
                Vector3 socket = new Vector3(side * shoulder * .91f, brute ? .18f : .123f, .024f);
                Vector3 joint = ChestPoint(socket);
                float scale = brute ? 1.24f : brawler ? 1.11f : fast && !charger ? .80f : .89f;
                if (armored)
                    model.Profile(joint, Paint.Steel, .8f, 12,
                        (-.043f, .151f, .163f, 0f), (-.021f, .157f, .169f, 0f),
                        (.088f, .136f, .152f, 0f), (.134f, .091f, .103f, 0f));
                if (grab <= .01f)
                {
                    elbow += joint - socket;
                    wrist += joint - socket;
                }
                // Limit extension during the strike and let the forearm follow the elbow.
                elbow = joint + Vector3.ClampMagnitude(elbow - joint, brute ? .38f : .32f);
                wrist = elbow + Vector3.ClampMagnitude(wrist - elbow, lunger ? .44f : brute ? .39f : .34f);
                if (side > 0)
                {
                    grip = hip + strike * (wrist + (wrist - elbow).normalized * .027f - hip);
                    wristY = (hip + strike * (wrist - hip)).y;
                    if (croucher) wristY = (wristY + 1f) * croucherScale - 1f;
                }
                AddUndeadArm(model, joint, elbow, wrist, scale, side, clothing, skin, brawler);
            }
            Vector3 collar = ChestPoint(new Vector3(0f, brute ? .266f : .232f, .045f));
            model.Profile(collar, clothing, .94f, 16,
                (-.078f, .133f, .107f, -.035f), (-.025f, .101f, .081f, -.017f),
                (.008f, .068f, .063f, .005f));
            int neck = model.VertexCount;
            float headScale = brute ? .81f : brawler ? .76f : .73f;
            ModelUndeadFace(model, kind, Vector3.down * .286f, skin, reach, grab * bite);
            float list = ambusher || charger ? -9f : brute ? 3f : lunger ? 13f : 6f;
            model.PlaceFrom(neck, collar + Vector3.forward * .023f,
                Quaternion.Euler((fast ? 11f : 6f) - sway * 4f + grab * (12f + bite * 22f),
                    sway * -8f, list + sway * 4f), headScale);
            model.RotateFrom(upperBody, hip, strike);
            if (croucher) model.LowerProfile(croucherScale);
            string name = kind switch
            {
                EnemySettings.EnemyKind.Brute => "Brute",
                EnemySettings.EnemyKind.Ambusher => "Ambusher",
                EnemySettings.EnemyKind.Runner => "Rust runner",
                EnemySettings.EnemyKind.Walker => "Green walker",
                _ => kind.ToString()
            };
            Mesh mesh = model.Build(name);
            ClubGrips[mesh] = grip;
            return mesh;
        }

        private static void AddUndeadArm(ModelBuilder model, Vector3 shoulder, Vector3 elbow, Vector3 wrist,
            float scale, float side, Paint sleeve, Paint skin, bool wrapped)
        {
            Vector3 upper = elbow - shoulder;
            int first = model.VertexCount;
            model.Profile(Vector3.zero, sleeve, 1f, 12,
                (-.082f * scale, .031f * scale, .032f * scale, 0f),
                (-.054f * scale, .075f * scale, .072f * scale, 0f),
                (0f, .096f * scale, .093f * scale, 0f),
                (upper.magnitude * .23f, .079f * scale, .073f * scale, 0f),
                (upper.magnitude * .73f, .060f * scale, .056f * scale, 0f),
                (upper.magnitude + .026f, .045f * scale, .048f * scale, 0f));
            // A continuous folded cuff stays visible as the arm turns in dim light.
            float hem = upper.magnitude * .73f;
            Paint edge = sleeve switch
            {
                Paint.Navy or Paint.Steel => Paint.Silver,
                Paint.Ink => Paint.Steel,
                Paint.Amber => Paint.Ivory,
                _ => wrapped || side > 0 ? Paint.Bandage : Paint.Denim
            };
            model.Profile(Vector3.zero, edge, 1f, 10,
                (hem - .018f * scale, .068f * scale, .064f * scale, 0f),
                (hem + .023f * scale, .064f * scale, .060f * scale, 0f));
            model.PlaceFrom(first, shoulder, Quaternion.FromToRotation(Vector3.up, upper), 1f);

            Vector3 lower = wrist - elbow;
            float length = lower.magnitude;
            Quaternion handRotation = Quaternion.FromToRotation(Vector3.up, lower);
            first = model.VertexCount;
            model.Profile(Vector3.zero, wrapped ? Paint.Bandage : skin, 1f, 12,
                (-.024f, .038f * scale, .040f * scale, 0f),
                (length * .25f, .047f * scale, .042f * scale, 0f),
                (length * .62f, .037f * scale, .034f * scale, 0f),
                (length - .014f, .025f * scale, .023f * scale, 0f));
            model.PlaceFrom(first, elbow, handRotation, 1f);
            AddCurvedHand(model, wrist, handRotation * Quaternion.Euler(0f, side * 24f, side * -9f),
                side, 1.11f * scale, skin, claw: true);
        }

        private static void ModelUndeadFace(ModelBuilder model, EnemySettings.EnemyKind kind, Vector3 origin,
            Paint skin, float reach, float bite)
        {
            int slot = (int)kind;
            var head = undeadHeadGeometry[slot] ??= CreateUndeadHead(kind, skin);
            model.AppendUndeadHead(head, origin);
            if (kind == EnemySettings.EnemyKind.Ambusher) return;

            var style = UndeadHeads[slot];
            var profile = style.Profile;
            Paint socket = UndeadSocket(skin);
            float mouthHeight = .020f + .027f * Mathf.Max(reach, bite);
            float mouthY = .453f - mouthHeight * .36f;
            float slant = style.MouthTilt;
            model.UndeadFacePatch(origin, profile, socket, .006f, mouthY, .057f, mouthHeight + .005f, slant, .003f, .003f, ragged: true);
            model.UndeadFacePatch(origin, profile, Paint.Ink, .006f, mouthY, .051f, mouthHeight, slant, .006f, .004f, ragged: true);
            for (int tooth = -3; tooth <= 3; tooth++)
            {
                float offset = tooth * .012f;
                float edge = mouthY + offset * Mathf.Tan(slant * Mathf.Deg2Rad);
                if (tooth != -2)
                    model.UndeadFacePatch(origin, profile, Paint.Bandage, .006f + offset,
                        edge + mouthHeight * .46f, .0055f, tooth % 2 == 0 ? .009f : .006f,
                        slant + tooth * 3f, .012f, .001f, squared: true);
                if (tooth >= -1 && tooth != 2)
                    model.UndeadFacePatch(origin, profile, Paint.OchreSkin, .006f + offset,
                        edge - mouthHeight * .57f, .0049f, .0055f, slant, .012f, .001f, squared: true);
            }
        }

        private static Paint UndeadSocket(Paint skin) => skin switch
        {
            Paint.Silver => Paint.Navy,
            Paint.GreenSkin => Paint.DeepGreen,
            _ => Paint.Rust
        };

        private static ModelBuilder CreateUndeadHead(EnemySettings.EnemyKind kind, Paint skin)
        {
            var model = new ModelBuilder();
            Vector3 origin = Vector3.zero;
            var style = UndeadHeads[(int)kind];
            var profile = style.Profile;
            bool blind = kind == EnemySettings.EnemyKind.Croucher;
            bool masked = kind == EnemySettings.EnemyKind.Ambusher;
            Paint socket = UndeadSocket(skin);
            const float eyeY = .562f;
            model.UndeadSkull(origin, skin, profile);
            ModelUndeadHeadwear(model, kind, origin, profile);
            float scarSide = (int)kind % 2 == 0 ? -1f : 1f;
            model.UndeadFacePatch(origin, profile, socket, scarSide * .077f, .502f,
                .032f, .009f, scarSide * 39f, .004f, .001f, ragged: true);
            model.UndeadFacePatch(origin, profile, Paint.Rust, scarSide * .081f, .502f,
                .021f, .004f, scarSide * 39f, .006f, .001f, ragged: true);

            bool heavy = kind is EnemySettings.EnemyKind.Brute or EnemySettings.EnemyKind.Brawler;
            float browWidth = heavy ? .046f : .037f;
            if (!masked)
            {
                float width = heavy ? .020f : .015f;
                model.Profile(origin, skin, .95f, 10,
                    (.498f, .009f, .009f, .122f), (.507f, width, .014f, .136f),
                    (.520f, width * .78f, .016f, .137f), (.538f, .010f, .013f, .125f),
                    (.567f, .008f, .009f, .119f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float eye = eyeY + side * .005f;
                float tilt = side * style.EyeTilt;
                float x = side * .049f * style.Width;
                model.UndeadFacePatch(origin, profile, skin, x, eye + .022f, browWidth,
                    heavy ? .016f : .011f, tilt, .006f, heavy ? .014f : .009f);
                if (!masked)
                    model.UndeadFacePatch(origin, profile, socket, side * .009f, .506f, .004f, .0025f,
                        side * 18f, .010f, .001f);
                model.UndeadFacePatch(origin, profile, socket, x, eye - .004f, .034f, .023f, tilt, .005f, .003f);
                if (blind)
                {
                    model.UndeadFacePatch(origin, profile, skin, x, eye, .025f, .010f, tilt, .010f, .003f);
                    model.UndeadFacePatch(origin, profile, Paint.DeepGreen, x, eye - .002f, .021f, .0024f, tilt, .014f, .001f);
                }
                else
                {
                    model.UndeadFacePatch(origin, profile, Paint.Ink, x, eye, .025f, .014f, tilt, .009f, .003f);
                    model.UndeadFacePatch(origin, profile, Paint.Bandage, x + side * .003f, eye - .002f,
                        side < 0 ? .013f : .009f, side < 0 ? .007f : .005f, tilt, .014f, .004f);
                }
                if (!masked)
                {
                    model.UndeadFacePatch(origin, profile, skin, x, eye + .020f, .031f, .008f, tilt, .009f, .008f);
                    if (side < 0)
                        model.UndeadFacePatch(origin, profile, skin == Paint.Silver ? Paint.Steel : socket,
                            -.074f, .483f, .008f, .025f, -29f, .0025f, .001f, ragged: true);
                }
                if (masked || kind == EnemySettings.EnemyKind.Tracker || kind == EnemySettings.EnemyKind.Armored) continue;
                var ear = origin + new Vector3(side * .106f * style.Width, .507f, -.018f);
                model.Profile(ear, skin, .98f, 14, (-.032f, .005f, .008f, 0f), (-.021f, .013f, .017f, 0f),
                    (.013f, .015f, .017f, -.003f), (.031f, .007f, .009f, -.003f));
            }

            if (masked)
            {
                model.UndeadFacePatch(origin, profile, Paint.Boots, 0f, .454f, .093f, .037f, 0f, .017f, .020f);
                model.UndeadFacePatch(origin, profile, Paint.Denim, 0f, .456f, .072f, .027f, 0f, .027f, .019f);
                for (int vent = -1; vent <= 1; vent++)
                    model.UndeadFacePatch(origin, profile, Paint.Boots, vent * .024f, .450f, .008f, .004f, 0f, .046f, .002f);
            }
            return model;
        }

        private static void ModelUndeadHeadwear(ModelBuilder model, EnemySettings.EnemyKind kind, Vector3 origin,
            (float y, float width, float depth, float forward)[] profile)
        {
            var (paint, back, front, thickness) = kind switch
            {
                EnemySettings.EnemyKind.Runner => (Paint.Boots, .473f, .638f, .005f),
                EnemySettings.EnemyKind.Brute => (Paint.TravelerHair, .525f, .631f, .004f),
                EnemySettings.EnemyKind.Ambusher => (Paint.Ink, .33f, .615f, .030f),
                EnemySettings.EnemyKind.Croucher => (Paint.DeepGreen, .465f, .626f, .006f),
                EnemySettings.EnemyKind.Tracker => (Paint.Navy, .34f, .622f, .026f),
                EnemySettings.EnemyKind.Brawler => (Paint.Boots, .489f, .619f, .009f),
                EnemySettings.EnemyKind.Charger => (Paint.Amber, .587f, .615f, .020f),
                EnemySettings.EnemyKind.Armored => (Paint.Navy, .465f, .613f, .026f),
                EnemySettings.EnemyKind.Lunger => (Paint.Boots, .500f, .649f, .008f),
                _ => (Paint.TravelerHair, .473f, .605f, .009f)
            };
            bool hood = kind is EnemySettings.EnemyKind.Ambusher or EnemySettings.EnemyKind.Tracker;
            model.UndeadScalp(origin, profile, paint, back, front, thickness, hood);
            if (kind is EnemySettings.EnemyKind.Walker or EnemySettings.EnemyKind.Lunger)
            {
                bool swept = kind == EnemySettings.EnemyKind.Lunger;
                for (int i = -2; i <= 2; i++)
                {
                    float x = .033f * i;
                    float z = .115f - i * i * .005f;
                    int start = model.VertexCount;
                    var pivot = origin + new Vector3(x, .646f, z - .02f);
                    model.Profile(origin + Vector3.right * x, paint, 1f, 7,
                        (.600f + (i & 1) * .014f, .004f, .004f, z + .014f),
                        (.627f, .021f, .016f, z - .002f),
                        (.653f, .026f, .038f, z - .035f),
                        (swept ? .691f : .666f, .023f, .045f, z - .069f),
                        (swept ? .724f : .672f, .007f, .018f, z - .106f));
                    model.RotateFrom(start, pivot, Quaternion.Euler(0f, 0f, swept ? 23f : -13f));
                }
            }
            if (kind == EnemySettings.EnemyKind.Runner)
                model.Profile(origin, paint, .9f, 12,
                    (.661f, .075f, .114f, -.012f), (.719f, .055f, .114f, -.057f),
                    (.743f, .036f, .082f, -.104f), (.753f, .012f, .029f, -.157f));
            if (kind == EnemySettings.EnemyKind.Brawler)
                model.Profile(origin, Paint.Bandage, 1f, 22,
                    (.607f, .138f, .129f, 0f), (.636f, .129f, .119f, -.003f));
            if (kind == EnemySettings.EnemyKind.Charger)
            {
                model.Profile(origin, Paint.OchreSkin, 1f, 32,
                    (.603f, .144f, .167f, .023f), (.614f, .159f, .180f, .023f), (.624f, .147f, .166f, .023f));
                model.Profile(origin, Paint.Amber, .70f, 12, (.629f, .037f, .131f, 0f),
                    (.687f, .028f, .082f, -.008f), (.702f, .019f, .061f, -.012f));
            }
            if (kind == EnemySettings.EnemyKind.Armored)
                model.Profile(origin, Paint.Steel, .94f, 32,
                    (.603f, .162f, .127f, .009f), (.617f, .168f, .134f, .010f), (.627f, .158f, .126f, .009f));
        }

        private static void AddWalkingLeg(ModelBuilder model, int side, float swing, float lift, float stance, bool traveler = false)
        {
            float step = side * swing;
            float raise = Mathf.Max(0, side * lift) * .125f;
            AddLeg(model, side * stance, step * .21f, raise, .045f + step * .10f, traveler);
        }

        private static void AddGaitLeg(ModelBuilder model, int side, float phase, float cycle, float stance,
            float stanceTime, float clearance)
        {
            float legPhase = Mathf.Repeat(phase + (side > 0 ? .5f : 0f), 1f);
            float swing = Mathf.InverseLerp(stanceTime, 1f, legPhase);
            // During stance the foot travels backward by the same distance as the body travels forward.
            float forward = cycle * (stanceTime * .5f - Mathf.Min(legPhase, stanceTime)
                + stanceTime * Mathf.SmoothStep(0f, 1f, swing));
            float raise = Mathf.Sin(swing * Mathf.PI) * clearance;
            AddLeg(model, side * stance, forward, raise, .047f + forward * .44f + raise * .43f, traveler: false);
        }

        private static int AddLeg(ModelBuilder model, float x, float forward, float raise, float kneeForward, bool traveler)
        {
            var hip = new Vector3(x, traveler ? TravelerRig.HipY : UndeadHip.y, 0);
            var knee = new Vector3(x, (traveler ? TravelerRig.KneeY : -.55f) + raise * .5f, kneeForward);
            var ankle = new Vector3(x, -.90f + raise, forward);
            if (traveler) model.Trousers(hip, knee, ankle);
            else model.Trousers(hip, knee, ankle, 12, Mathf.Abs(x) > .14f ? 1.31f : 1f);
            int boot = model.VertexCount;
            if (traveler) AddTravelerBoot(model, new Vector3(x, -.931f + raise, .065f + forward));
            else
            {
                var foot = new Vector3(x, -.931f + raise, forward);
                model.Profile(foot, Paint.Steel, .68f, 12,
                    (-.065f, .063f, .125f, .062f), (-.048f, .067f, .130f, .062f));
                model.Profile(foot, Paint.Boots, .68f, 12,
                    (-.049f, .067f, .130f, .062f), (-.020f, .064f, .123f, .057f),
                    (.029f, .058f, .086f, .023f), (.069f, .057f, .064f, 0f));
            }
            return boot;
        }

        private static void AddTravelerBoot(ModelBuilder model, Vector3 center, Quaternion? rotation = null)
        {
            if ((model.Worn & Clothing.Shoes) != 0)
            {
                model.TravelerPart("Hiker", center, rotation);
                return;
            }
            var ankle = center + (rotation ?? Quaternion.identity) * new Vector3(0f, .035f, -.065f);
            AddSock(model, ankle, rotation);
        }

        private static void AddSock(ModelBuilder model, Vector3 ankle, Quaternion? rotation = null)
        {
            int first = model.VertexCount;
            model.RoundedBox(ankle.x, ankle.y - .047f, ankle.z + .052f, .105f, .106f, .212f, Paint.Ivory, .046f);
            model.RoundedBox(ankle.x, ankle.y + .006f, ankle.z, .100f, .134f, .104f, Paint.Ivory, .039f);
            if (rotation.HasValue) model.RotateFrom(first, ankle, rotation.Value);
        }

        internal static Mesh Building(Vector3 size, int block, List<Bounds> cover, int damagedSide,
            out Mesh damagedSections, float? exteriorStairLanding = null)
        {
            var model = new ModelBuilder();
            var damage = new ModelBuilder();
            Paint wall = block % 3 == 0 ? Paint.Rust : block % 3 == 1 ? Paint.Steel : Paint.Peach;
            Paint trim = block % 2 == 0 ? Paint.Navy : Paint.Boots;
            Paint canopy = block % 3 == 1 ? Paint.Jacket : Paint.Cyan;
            float w = size.x, h = size.y, d = size.z;
            const float thickness = BuildingWallThickness;
            const float doorHeight = BuildingDoorHeight;
            const float door = ShopDoorWidth;
            float wing = (w - door) * .5f;
            int damagedWing = (block & 4) == 0 ? -1 : 1;
            float notchWidth = w * .23f;
            float notchDepth = Mathf.Min(d * .23f, 2.7f);
            float roofWidth = w + 2 * RoofOverhang;
            float roofDepth = d + 2 * RoofOverhang;
            RoofSection(0f, -damagedSide * notchDepth * .5f, roofWidth, roofDepth - notchDepth);
            RoofSection(-damagedWing * notchWidth * .5f, damagedSide * (roofDepth - notchDepth) * .5f,
                roofWidth - notchWidth, notchDepth);
            float edgeX = damagedWing * (roofWidth * .5f - notchWidth);
            float edgeZ = damagedSide * (roofDepth * .5f - notchDepth);
            for (int fragment = 0; fragment < 2; fragment++)
            {
                float x = edgeX + damagedWing * notchWidth * (.26f + .39f * fragment);
                var lip = new Vector3(x, h - .18f, edgeZ - damagedSide * .10f);
                damage.BrokenSlab(lip, new Vector3(notchWidth * .43f, .78f, .24f),
                    new Vector3(88f, damagedSide * (9f - 18f * fragment), 0f), Paint.Steel, block + fragment * 53);
            }
            for (int rod = 0; rod < 4; rod++)
            {
                var root = new Vector3(edgeX + damagedWing * (.24f + rod * .26f), h - .18f, edgeZ);
                var bend = root + new Vector3((rod - 1) * .08f, -.13f, damagedSide * .35f);
                model.Limb(root, bend, .035f, Paint.Boots);
                model.Limb(bend, bend + new Vector3(damagedWing * .15f, -.24f, damagedSide * .18f), .03f, Paint.Rust);
            }
            model.Box(0, .023f, 0, w, .046f, d, Paint.Silver, .02f);
            model.Box(0, .052f, 0, door + .25f, .018f, d - .18f, Paint.OchreSkin, .008f);
            model.Box(0, h - .36f, 0, .34f, .14f, d * .42f, Paint.Boots, .035f);
            model.Box(0, h - .443f, 0, .24f, .042f, d * .39f, Paint.Ivory, .013f);
            int stories = Mathf.RoundToInt(h / BuildingStoryHeight);
            if (stories > 1)
            {
                // Multi-story floor separator bands and rooftop safety parapet.
                for (int floor = 1; floor < stories; floor++)
                {
                    float bandY = floor * BuildingStoryHeight;
                    model.Box(0f, bandY, 0f, w + .07f, .12f, d + .07f, trim, .015f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float missingWidth = side == damagedSide ? notchWidth : 0f;
                    float missingDepth = side == damagedWing ? notchDepth : 0f;
                    model.Box(-damagedWing * missingWidth * .5f, h + .32f, side * (d * .5f - .08f),
                        w - missingWidth, .64f, .14f, trim, .02f);
                    float sideX = side * (w * .5f - .08f);
                    float start = -d * .5f + Mathf.Max(.15f, damagedSide < 0 ? missingDepth : 0f);
                    float end = d * .5f - Mathf.Max(.15f, damagedSide > 0 ? missingDepth : 0f);
                    if (side == 1 && exteriorStairLanding.HasValue)
                    {
                        float halfLanding = ExteriorStairLandingLength * .5f;
                        SideParapet(start, exteriorStairLanding.Value - halfLanding);
                        SideParapet(exteriorStairLanding.Value + halfLanding, end);
                    }
                    else SideParapet(start, end);

                    void SideParapet(float from, float to)
                    {
                        if (to > from)
                            model.Box(sideX, h + .32f, (from + to) * .5f, .14f, .64f, to - from, trim, .02f);
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                bool damagedFacade = side == damagedSide;
                float facade = side * (d * .5f - thickness * .5f);
                model.Box(side * (door * .5f + .16f), .065f, 0, .085f, .022f, d - .2f, Paint.Peach, .008f);
                float sideX = side * (w - thickness) * .5f;
                const float winZ = 0f;
                const float winHalf = BuildingWindowWidth * .5f;
                const float winBottom = BuildingWindowSill;
                const float winTop = winBottom + BuildingWindowHeight;
                float southLen = (winZ - winHalf) - (-d * .5f);
                float northLen = (d * .5f) - (winZ + winHalf);
                bool stairWall = side > 0 && exteriorStairLanding.HasValue;
                if (stairWall)
                {
                    if (side == damagedWing)
                    {
                        SideWall(-1, d * .5f, -d * .25f);
                        SideWall(1, d * .5f, d * .25f);
                    }
                    else SideWall(0, d, 0f);
                }
                else
                {
                    SideWall(-1, southLen, -d * .5f + southLen * .5f);
                    SideWall(1, northLen, winZ + winHalf + northLen * .5f);
                    Part(new Vector3(sideX, winBottom * .5f, winZ), new Vector3(thickness, winBottom, winHalf * 2f), wall);
                    Part(new Vector3(sideX, (h + winTop) * .5f, winZ), new Vector3(thickness, h - winTop, winHalf * 2f), wall);
                }
                Part(new Vector3(0, (h + doorHeight) * .5f, facade), new Vector3(door, h - doorHeight, thickness), wall);
                model.Box(0, doorHeight + .075f, facade + side * .20f, door + .20f, .15f, .30f, trim, .02f);
                model.RoundedBox(0, doorHeight + .25f, facade + side * .40f, door + .40f, .12f, .82f, canopy, .095f);
                model.Box(0, doorHeight + .44f, facade + side * .22f, 1.20f, .20f, .12f, Paint.Ivory, .03f);
                for (int column = -1; column <= 1; column += 2)
                {
                    float x = column * (door + wing) * .5f;
                    bool fractured = damagedFacade && column == damagedWing;
                    float solidHeight = fractured ? h - 1.85f : h;
                    Part(new Vector3(x, solidHeight * .5f, facade), new Vector3(wing, solidHeight, thickness), wall);
                    if (fractured)
                        damage.BrokenWall(new Vector3(x, solidHeight, facade), wing, h - solidHeight, thickness, 0f, wall, block);
                    float windowWidth = Mathf.Min(1.55f, wing * .67f);
                    float windowZ = facade + side * .21f;
                    int visibleFloors = fractured ? stories - 1 : stories;
                    for (int floor = 0; floor < visibleFloors; floor++)
                    {
                        float windowY = floor * BuildingStoryHeight + BuildingWindowCenter;
                        model.Box(x, windowY, windowZ, windowWidth, BuildingWindowHeight, .10f, trim, .035f);
                        Paint glass = (block + floor + (column > 0 ? 1 : 0)) % 3 == 0 ? Paint.Navy : Paint.Steel;
                        model.Box(x, windowY, windowZ + side * .057f, windowWidth - .14f, BuildingWindowHeight - .14f, .043f, glass, .016f);
                        model.Box(x, windowY + BuildingWindowHeight * .23f, windowZ + side * .08f,
                            windowWidth - .12f, .047f, .023f, Paint.Ivory, .008f);
                        model.Box(x, windowY, windowZ + side * .085f, .05f, BuildingWindowHeight - .14f, .026f, Paint.Ivory, .009f);
                        model.Box(x, windowY - BuildingWindowHeight * .5f, windowZ + side * .092f, windowWidth + .10f, .075f, .22f, Paint.Silver, .025f);
                        if (floor == 0 && !fractured)
                        {
                            float top = windowY + BuildingWindowHeight * .5f + .19f;
                            model.Box(x, top, windowZ + side * .26f, windowWidth + .24f, .084f, .58f,
                                canopy, .027f, new Vector3(side * 12f, 0f, 0f));
                            model.Box(x, top - .108f, windowZ + side * .526f, windowWidth + .24f,
                                .115f, .038f, trim, .012f);
                        }
                    }
                    model.Box(x, .45f, facade - side * .22f, wing, .81f, .075f, trim, .035f);
                    model.Box(x, 2.11f, facade - side * .229f, windowWidth * .76f, .49f, .09f, Paint.Boots, .033f);
                    model.Box(x, 2.11f, facade - side * .274f, windowWidth * .64f, .38f, .028f, canopy, .019f);
                }
                for (int floor = 1; !stairWall && floor < stories; floor++)
                {
                    float x = side * (w * .5f + .032f);
                    float y = floor * BuildingStoryHeight + BuildingWindowCenter;
                    for (int pane = -1; pane <= 1; pane++)
                    {
                        if (side == damagedWing && pane == damagedSide && floor == stories - 1) continue;
                        float z = pane * d * .25f;
                        model.Box(x, y, z, .065f, BuildingWindowHeight, BuildingWindowWidth, trim, .025f);
                        model.Box(x + side * .046f, y, z, .042f, BuildingWindowHeight - .14f, BuildingWindowWidth - .14f, Paint.Steel, .029f);
                        model.Box(x + side * .068f, y, z, .032f, BuildingWindowHeight - .12f, .058f, Paint.Ivory, .009f);
                        model.Box(x + side * .077f, y - BuildingWindowHeight * .5f, z,
                            .19f, .075f, BuildingWindowWidth + .10f, Paint.Silver, .022f);
                    }
                }
                if (damagedFacade)
                {
                    var fallen = new Vector3(damagedWing * w * .34f, .19f, facade + side * .68f);
                    damage.BrokenSlab(fallen, new Vector3(1.85f, 1.20f, .24f), new Vector3(81f, side * 19f, -9f), wall, block);
                    damage.ScatterRubble(fallen - Vector3.up * fallen.y, new Vector2(1.16f, .56f), 8, block, wall);
                }
                float interiorX = side * (w * .5f - 1.15f);
                Part(new Vector3(interiorX, .52f, side * d * .18f), new Vector3(.95f, 1.04f, 3.45f), Paint.Boots);
                model.RoundedBox(interiorX, 1.05f, side * d * .18f, 1.03f, .09f, 3.51f, Paint.Peach, .085f);
                for (int i = -1; i <= 1; i++)
                    model.SoftBox(interiorX, 1.22f, side * d * .18f + i * .8f, .48f, .31f, .54f,
                        i == 0 ? Paint.Amber : Paint.Jacket, .045f);

                void SideWall(int end, float length, float z)
                {
                    if (length <= .1f) return;
                    bool fractured = side == damagedWing && end == damagedSide;
                    float solidHeight = fractured ? h - 1.70f : h;
                    Part(new Vector3(sideX, solidHeight * .5f, z), new Vector3(thickness, solidHeight, length), wall);
                    if (fractured)
                        damage.BrokenWall(new Vector3(sideX, solidHeight, z), length, h - solidHeight, thickness, 90f, wall, block + 43);
                }
            }
            damagedSections = damage.Build("Fractured masonry");
            return model.Build("Walk-in street shop");

            void RoofSection(float x, float z, float width, float depth)
            {
                model.Box(x, h - .15f, z, width, .30f, depth, trim, .045f);
                cover.Add(new Bounds(new Vector3(x, h - .15f, z), new Vector3(width, .30f, depth)));
            }

            void Part(Vector3 center, Vector3 extent, Paint paint)
            {
                cover.Add(new Bounds(center, extent));
                if (center.y + extent.y * .5f >= h - .001f)
                {
                    // Keep the structural collider continuous, but cap visible masonry under the slab.
                    center.y -= .15f;
                    extent.y -= .30f;
                }
                model.Box(center.x, center.y, center.z, extent.x, extent.y, extent.z, paint, .045f);
            }
        }

        internal static Mesh Shrub()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, .72f, 0, 3.6f, 1.44f, 1.65f, Paint.DeepGreen, .62f);
            model.RoundedBox(-.86f, 1.29f, 0, 1.68f, 1.15f, 1.86f, Paint.Jacket, .68f);
            model.RoundedBox(.77f, 1.32f, .08f, 1.76f, 1.30f, 1.7f, Paint.GreenSkin, .61f);
            return model.Build("Sheltering shrubs");
        }
        internal static Mesh Planter()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, .29f, 0, 3.4f, .58f, 2.7f, Paint.Silver, .48f);
            model.RoundedBox(0, .58f, 0, 3.13f, .12f, 2.43f, Paint.Jacket, .43f);
            return model.Build("Raised garden");
        }

        internal static Mesh ParkTree()
        {
            var model = new ModelBuilder();
            model.Limb(Vector3.zero, new Vector3(.12f, 2.26f, -.10f), .31f, Paint.Rust);
            model.Limb(new Vector3(.08f, 1.47f, -.06f), new Vector3(-.71f, 2.57f, .16f), .18f, Paint.Rust);
            model.Limb(new Vector3(.1f, 1.76f, -.08f), new Vector3(.63f, 2.73f, -.28f), .14f, Paint.Rust);
            model.RoundedBox(-.62f, 2.66f, .20f, 1.48f, 1.21f, 1.52f, Paint.DeepGreen, .62f);
            model.RoundedBox(.65f, 2.83f, -.21f, 1.52f, 1.34f, 1.45f, Paint.Jacket, .61f);
            model.RoundedBox(.10f, 3.16f, .07f, 1.21f, 1.00f, 1.26f, Paint.GreenSkin, .47f);
            return model.Build("Park tree");
        }

        internal static Mesh Bench()
        {
            var model = new ModelBuilder();
            for (int slat = 0; slat < 4; slat++)
                model.Box(0, .44f, -.22f + slat * .14f, 1.85f, .09f, .115f, Paint.Rust, .019f);
            for (int slat = 0; slat < 3; slat++)
                model.Box(0, .59f + slat * .11f, -.25f, 1.85f, .083f, .085f, Paint.Peach, .016f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .67f;
                model.RoundedBox(x, .041f, 0, .145f, .082f, .48f, Paint.Boots, .045f);
                model.Limb(new Vector3(x, .058f, -.174f), new Vector3(x, .415f, -.098f), .084f, Paint.Steel);
                model.Limb(new Vector3(x, .058f, .174f), new Vector3(x, .415f, .098f), .084f, Paint.Steel);
                model.RoundedBox(x, .376f, -.01f, .105f, .062f, .53f, Paint.Steel, .025f);
                model.RoundedBox(x, .607f, -.296f, .078f, .47f, .055f, Paint.Steel, .02f);
                model.RoundedBox(x, .542f, .14f, .053f, .18f, .053f, Paint.Steel, .025f);
                model.RoundedBox(x, .642f, -.018f, .087f, .056f, .469f, Paint.Steel, .041f);
            }
            return model.Build("Park bench");
        }

        internal static Mesh StreetLight()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, 1.28f, 0, .19f, 2.56f, .19f, Paint.Steel, .08f);
            model.Profile(Vector3.zero, Paint.Boots, 1f, 12, (0f, .148f, .148f, 0f),
                (.08f, .148f, .148f, 0f), (.13f, .126f, .126f, 0f),
                (.38f, .115f, .115f, 0f), (.425f, .093f, .093f, 0f));
            model.RoundedBox(0, .356f, 0, .243f, .045f, .243f, Paint.Amber, .12f);
            model.Limb(new Vector3(0, 2.21f, 0), new Vector3(0, 2.55f, .34f), .057f, Paint.Boots);
            model.RoundedBox(0, 2.55f, .17f, .38f, .046f, .62f, Paint.Boots, .084f);
            model.RoundedBox(0, 2.64f, .17f, .36f, .20f, .59f, Paint.Ivory, .09f);
            model.RoundedBox(0, 2.755f, .17f, .42f, .09f, .66f, Paint.Steel, .11f);
            return model.Build("Street lamp");
        }

        internal static Mesh MarketStall(int variant, List<Bounds> cover)
        {
            var model = new ModelBuilder();
            Paint fabric = variant == 0 ? Paint.Rust : Paint.Denim;
            var counter = new Vector3(-.9f, .51f, -.58f);
            model.Box(counter.x, counter.y, counter.z, 4.32f, 1.02f, .78f, Paint.Rust, .045f);
            model.Box(counter.x, 1.03f, counter.z, 4.46f, .12f, .93f, Paint.OchreSkin, .04f);
            cover.Add(new Bounds(new Vector3(counter.x, .545f, counter.z), new Vector3(4.46f, 1.09f, .93f)));
            for (int side = -1; side <= 1; side += 2)
            {
                model.Limb(new Vector3(side * 3.35f, 0f, -.99f), new Vector3(side * 3.35f, 2.48f, -.99f), .11f, Paint.Boots);
                cover.Add(new Bounds(new Vector3(side * 3.35f, 1.24f, -.99f), new Vector3(.11f, 2.48f, .11f)));
                model.Limb(new Vector3(side * 3.35f, 0f, .98f), new Vector3(side * (side == variant * 2 - 1 ? 3.1f : 3.35f),
                    side == variant * 2 - 1 ? 1.88f : 2.32f, 1.0f), .11f, Paint.Steel);
            }
            for (int stripe = -4; stripe <= 4; stripe++)
            {
                if (stripe == (variant == 0 ? -4 : 4)) continue;
                model.BrokenSlab(new Vector3(stripe * .76f, 2.38f - Mathf.Abs(stripe) * .035f, .03f),
                    new Vector3(.86f, 2.45f, .045f), new Vector3(79f, 0f, stripe * 1.4f),
                    (stripe & 1) == 0 ? fabric : Paint.Ivory, stripe + 20 + variant * 10);
            }
            for (int crate = 0; crate < 3; crate++)
            {
                float x = -2.44f + crate * .72f;
                model.Box(x, 1.17f, -.58f, .58f, .17f, .50f, Paint.OchreSkin, .028f);
                for (int side = -1; side <= 1; side += 2)
                    model.Box(x, 1.222f, -.58f + side * .248f, .59f, .078f, .028f, Paint.Rust, .009f);
                cover.Add(new Bounds(new Vector3(x, 1.22f, -.58f), new Vector3(.58f, .26f, .50f)));
                for (int fruit = 0; fruit < 4; fruit++)
                    model.Profile(new Vector3(x - .12f + (fruit & 1) * .24f, 1.28f, -.69f + fruit / 2 * .22f),
                        variant == 0 ? Paint.Amber : Paint.GreenSkin, 1f, 10,
                        (-.052f, .064f, .064f, 0f), (.008f, .1f, .1f, 0f),
                        (.055f, .078f, .078f, 0f), (.082f, .029f, .029f, 0f));
            }
            model.Box(2.38f, .19f, .55f, .78f, .36f, .61f, Paint.Rust, .04f, new Vector3(12f, -26f, 7f));
            return model.Build("Harbor market stall");
        }

        internal static Mesh Greenhouse(List<Bounds> cover, out Mesh glazing)
        {
            var model = new ModelBuilder();
            var glass = new ModelBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 1.38f;
                model.Box(0f, .13f, z, 7.6f, .26f, .25f, Paint.Silver, .02f);
                cover.Add(new Bounds(new Vector3(0f, .13f, z), new Vector3(7.6f, .26f, .25f)));
                model.Box(0f, 2.13f, z, 7.55f, .08f, .07f, Paint.DeepGreen, .01f);
                for (int post = -3; post <= 3; post++)
                {
                    float x = post * 1.22f;
                    model.Limb(new Vector3(x, .20f, z), new Vector3(x, 2.16f, z), .09f, Paint.DeepGreen);
                    cover.Add(new Bounds(new Vector3(x, 1.18f, z), new Vector3(.10f, 1.96f, .10f)));
                    model.Limb(new Vector3(x, 2.16f, z), new Vector3(x, 2.96f, 0f), .08f, Paint.DeepGreen);
                    if (post == 3 || (post + side + 6) % 3 == 0) continue;
                    float bay = x + .61f;
                    glass.Box(bay, 1.20f, z, 1.13f, 1.84f, .025f, Paint.Ivory);
                    cover.Add(new Bounds(new Vector3(bay, 1.20f, z), new Vector3(1.13f, 1.84f, .065f)));
                    glass.Box(bay, 2.55f, z * .5f, 1.14f, .035f, 1.54f, Paint.Ivory,
                        .005f, new Vector3(30f * side, 0f, 0f));
                }
                for (int plant = -2; plant <= 2; plant++)
                {
                    float x = plant * .96f;
                    float inside = z * .70f;
                    model.Box(x, .20f, inside, .51f, .40f, .47f, Paint.Rust, .055f);
                    model.RoundedBox(x, .48f, inside, .65f, .40f, .55f, Paint.Jacket, .24f);
                    model.RoundedBox(x + .13f, .66f, inside, .46f, .40f, .46f, Paint.GreenSkin, .20f);
                }
            }
            model.Box(0f, 2.96f, 0f, 7.57f, .10f, .10f, Paint.DeepGreen, .014f);
            glazing = glass.Build("Greenhouse glazing");
            return model.Build("Open greenhouse frame");
        }

        internal static Mesh PromenadeParasol()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, 1.21f, 0, .105f, 2.42f, .105f, Paint.Silver, .051f);
            model.RoundedBox(0, 2.42f, 0, .13f, .09f, .13f, Paint.Rust, .063f);
            model.Box(0, .1f, 0, .49f, .20f, .49f, Paint.Steel, .085f);
            model.ParasolCanopy();
            return model.Build("Beach parasol");
        }

        internal static Mesh EarthquakeCrack()
        {
            var model = new ModelBuilder();
            model.BrokenSlab(new Vector3(-.8f, .015f, .05f), new Vector3(3.70f, .54f, .025f),
                new Vector3(90f, -15f, 0f), Paint.Ink, 728);
            model.BrokenSlab(new Vector3(1.35f, .014f, .18f), new Vector3(2.35f, .42f, .022f),
                new Vector3(90f, 17f, 0f), Paint.Ink, 755);
            model.BrokenSlab(new Vector3(-1.75f, .12f, .37f), new Vector3(1.74f, .88f, .21f),
                new Vector3(72f, 9f, -7f), Paint.Boots, 632);
            model.BrokenSlab(new Vector3(.12f, .19f, -.43f), new Vector3(1.46f, .90f, .24f),
                new Vector3(64f, -14f, 10f), Paint.Boots, 688);
            model.BrokenSlab(new Vector3(1.92f, .11f, .32f), new Vector3(1.21f, .75f, .18f),
                new Vector3(76f, 31f, 4f), Paint.Steel, 711);
            return model.Build("Earthquake fissure");
        }

        internal static Mesh RubblePile(int variant)
        {
            var model = new ModelBuilder();
            Paint main = variant % 2 == 0 ? Paint.Steel : Paint.Silver;
            Paint accent = variant % 3 == 0 ? Paint.Rust : Paint.Boots;
            model.BrokenSlab(new Vector3(-.22f, .29f, .13f), new Vector3(1.95f, 1.50f, .26f),
                new Vector3(64f, variant * 23f, -9f), main, 178 + variant);
            model.BrokenSlab(new Vector3(.38f, .36f, -.23f), new Vector3(1.28f, 1.12f, .25f),
                new Vector3(56f, -26f, 17f), accent, 184 + variant);
            model.ScatterRubble(Vector3.zero, new Vector2(1.06f, .83f), 9, 204 + variant, accent);
            // Protruding bent steel rebar rods.
            model.Limb(new Vector3(-.15f, .55f, .10f), new Vector3(-.55f, 1.32f, .38f), .045f, Paint.Rust);
            model.Limb(new Vector3(.18f, .62f, -.08f), new Vector3(.62f, 1.24f, -.44f), .040f, Paint.Boots);
            model.Limb(new Vector3(.02f, .58f, .12f), new Vector3(.24f, 1.40f, .28f), .038f, Paint.Rust);
            return model.Build("Earthquake rubble");
        }

        internal static Mesh WreckedCar(int variant)
        {
            var model = new ModelBuilder();
            Paint body = variant % 3 == 0 ? Paint.Rust : variant % 3 == 1 ? Paint.Navy : Paint.Amber;
            bool van = variant == 1;
            bool overturned = variant == 2;
            model.WreckBody(body, van);
            model.WreckCabin(body, van, overturned);
            model.RoundedBox(0f, .35f, 0f, .96f, .27f, 3.34f, Paint.Boots, .08f);

            model.RoundedBox(-.12f, .45f, 1.84f, 1.30f, .14f, .24f, Paint.Steel, .06f);
            model.RoundedBox(0f, .42f, -1.93f, 1.57f, .14f, .20f, Paint.Boots, .06f);
            model.RoundedBox(-.16f, .56f, 1.88f, .75f, .17f, .07f, Paint.Ink, .026f);
            for (int row = 0; row < 3; row++)
                model.Box(-.16f, .514f + .047f * row, 1.919f, .65f - row * .045f, .017f, .022f, Paint.Steel, .004f);
            model.RoundedBox(0f, .596f, -1.965f, .474f, .152f, .026f, Paint.Boots, .012f);
            model.RoundedBox(0f, .596f, -1.98f, .407f, .114f, .014f, Paint.Bandage, .006f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Leave a snapped mount on the damaged side.
                float mirrorZ = van ? .89f : .64f;
                model.Limb(new Vector3(side * .766f, .856f, mirrorZ),
                    new Vector3(side * .912f, .913f, mirrorZ), .046f, Paint.Boots);
                if (side < 0 || van)
                {
                    model.RoundedBox(side * .946f, .945f, mirrorZ, .192f, .121f, .104f, body, .047f);
                    model.RoundedBox(side * .946f, .945f, mirrorZ - .052f, .151f, .084f, .017f, Paint.Silver, .008f);
                }
                model.RoundedBox(side * .64f, .60f, -1.93f, .29f, .14f, .09f, Paint.Rust, .045f);
                model.RoundedBox(side * .64f, .63f, -1.975f, .215f, .046f, .02f, Paint.Amber, .009f);
                model.RoundedBox(side * .65f, .71f, side < 0 ? 1.86f : 1.76f, .36f, .13f, .11f,
                    side < 0 ? Paint.Ivory : Paint.Ink, .05f);
                model.RoundedBox(side * .88f, .76f, -.21f, .045f, .052f, .17f, Paint.Steel, .020f);
                model.RoundedBox(side * .88f, .76f, -.95f, .045f, .052f, .17f, Paint.Steel, .020f);
                model.WreckWheel(side, -1.25f, missing: false);
                model.WreckWheel(side, 1.25f, missing: overturned && side > 0);
            }

            if (overturned)
            {
                model.RoundedBox(.22f, .19f, -.40f, .24f, .15f, .68f, Paint.Steel, .06f);
                model.Limb(new Vector3(.22f, .19f, -1.80f), new Vector3(.22f, .19f, .95f), .085f, Paint.Steel);
                model.RotateFrom(0, new Vector3(0f, .65f, 0f), Quaternion.Euler(0f, 0f, 148f));
            }
            model.SettleOnGround();
            return model.Build(van ? "Wrecked van" : overturned ? "Overturned car" : "Wrecked sedan");
        }

        internal static Mesh CollapsedBuilding(Vector3 size, int block)
        {
            var model = new ModelBuilder();
            float w = size.x, d = size.z;
            int style = block % 3;
            float side = (block & 1) == 0 ? 1f : -1f;
            float height = style == 2 ? 2.7f : style == 1 ? 4.5f : 5.4f;
            Paint wall = style == 0 ? Paint.Rust : style == 1 ? Paint.Steel : Paint.Peach;
            const float wallThickness = .46f;

            // The floor outline and corners remain readable after the facade has fallen away.
            model.Box(0f, .035f, 0f, w * .93f, .07f, d * .93f, Paint.Steel, .07f);
            model.BrokenWall(new Vector3(0f, 0f, -d * .43f), w * .85f, height * .76f, wallThickness, 0f, wall, block);
            model.BrokenWall(new Vector3(side * w * .42f, 0f, -d * .12f), d * .65f, height, wallThickness, 90f, wall, block + 41);
            if (style != 2)
                model.BrokenWall(new Vector3(-side * w * .40f, 0f, d * .04f), d * .54f, height * .63f,
                    wallThickness, 90f, wall, block + 59);

            // Slabs have separate fractured faces and rest at different angles around the open shell.
            var deck = new Vector3(side * w * .13f, style == 2 ? .72f : 1.33f, -d * .04f);
            model.BrokenSlab(deck, new Vector3(w * .62f, d * .48f, .28f),
                new Vector3(style == 2 ? 83f : 64f, side * 15f, side * 10f), Paint.Silver, block + 13);
            var fallen = new Vector3(-side * w * .16f, .55f, d * .24f);
            model.BrokenSlab(fallen, new Vector3(w * .50f, d * .32f, .22f),
                new Vector3(77f, -side * 21f, -side * 13f), wall, block + 71);
            model.BrokenSlab(new Vector3(side * w * .25f, .46f, d * .42f), new Vector3(w * .26f, 1.7f, .24f),
                new Vector3(57f, side * 22f, -side * 12f), Paint.Steel, block + 31);
            model.ScatterRubble(new Vector3(0f, 0f, d * .23f), new Vector2(w * .45f, d * .29f), 26, block + 23, wall);
            model.ScatterRubble(new Vector3(-side * w * .18f, 0f, -d * .20f), new Vector2(w * .27f, d * .21f), 13, block + 37, wall);

            for (int rod = 0; rod < 5; rod++)
            {
                var root = fallen + new Vector3((rod - 2) * w * .075f, 0f, d * .105f);
                var bend = root + new Vector3(side * .12f, .05f + rod * .04f, .43f);
                model.Limb(root, bend, .032f, Paint.Boots);
                model.Limb(bend, bend + new Vector3(-side * .16f, -.16f, .20f), .028f, Paint.Rust);
            }
            return model.Build("Collapsed building");
        }

        internal static Mesh CollapsedEntrance(int block)
        {
            var model = new ModelBuilder();
            float mirror = (block & 4) == 0 ? -1f : 1f;
            model.BrokenSlab(new Vector3(-mirror * .18f, .87f, .04f), new Vector3(2.05f, 1.90f, .27f),
                new Vector3(-24f, mirror * 12f, mirror * 19f), Paint.Steel, block + 83);
            model.BrokenSlab(new Vector3(mirror * .42f, .35f, .52f), new Vector3(1.45f, 1.35f, .25f),
                new Vector3(64f, -mirror * 25f, mirror * 7f), Paint.Silver, block + 97);
            model.ScatterRubble(new Vector3(0f, 0f, .50f), new Vector2(1.28f, .68f), 13, block + 101, Paint.Rust);
            return model.Build("Collapsed doorway");
        }

        internal static Mesh DepressionDebris(int variant)
        {
            var model = new ModelBuilder();
            model.BrokenSlab(new Vector3(-.66f, .13f, .05f), new Vector3(1.65f, .88f, .22f),
                new Vector3(74f, -9f, 17f), Paint.Boots, variant + 121);
            model.BrokenSlab(new Vector3(.75f, .17f, -.12f), new Vector3(1.3f, .78f, .24f),
                new Vector3(69f, 15f, -13f), Paint.Steel, variant + 137);
            model.ScatterRubble(Vector3.zero, new Vector2(1.48f, .40f), 7, variant + 147, Paint.Boots);
            return model.Build("Broken asphalt edge");
        }

        internal static Mesh RoadIncidentMarkers()
        {
            var model = new ModelBuilder();
            model.Box(0f, .035f, -.55f, .39f, .07f, .39f, Paint.Boots, .025f);
            model.RoundedBox(0f, .15f, -.55f, .27f, .23f, .27f, Paint.Amber, .12f);
            model.RoundedBox(0f, .29f, -.55f, .19f, .10f, .19f, Paint.Ivory, .086f);
            model.RoundedBox(0f, .40f, -.55f, .11f, .15f, .11f, Paint.Amber, .047f);
            model.BrokenSlab(new Vector3(.21f, .16f, .55f), new Vector3(.27f, .37f, .23f),
                new Vector3(50f, -15f, 22f), Paint.Amber, 344);
            model.Box(.19f, .11f, .77f, .35f, .08f, .35f, Paint.Boots, .023f, new Vector3(53f, 0f, 25f));
            return model.Build("Road closure cones");
        }

        internal static Mesh ResortStreetPaving(Vector2 footprint)
        {
            var model = new ModelBuilder();
            float hx = footprint.x * .5f;
            float hz = footprint.y * .5f;
            const float outer = 12.35f;
            const float apronHalf = 2.75f;
            const float border = .40f;
            const float curb = .24f;
            const float walkY = .014f;
            const float apronY = .018f;
            const float curbY = .021f;

            // Perimeter sidewalk flush with the surrounding street curbs, without overlapping the lobby interior floor.
            model.FloorPatch(-outer + curb, -hx, -outer + curb, outer - curb, walkY, Paint.Steel);
            model.FloorPatch(hx, outer - curb, -outer + curb, outer - curb, walkY, Paint.Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float innerZ = side > 0 ? hz : -outer + curb;
                float outerZ = side > 0 ? outer - curb : -hz;
                model.FloorPatch(-hx, -apronHalf, innerZ, outerZ, walkY, Paint.Steel);
                model.FloorPatch(apronHalf, hx, innerZ, outerZ, walkY, Paint.Steel);

                float apronInner = side > 0 ? hz : -outer;
                float apronOuter = side > 0 ? outer : -hz;
                model.FloorPatch(-apronHalf + border, apronHalf - border, apronInner, apronOuter, apronY, Paint.Bandage);
                model.FloorPatch(-apronHalf, -apronHalf + border, apronInner, apronOuter, apronY, Paint.Denim);
                model.FloorPatch(apronHalf - border, apronHalf, apronInner, apronOuter, apronY, Paint.Denim);

                // Curb strips outside the entry aprons.
                float curbBack = side > 0 ? outer - curb : -outer;
                float curbFront = side > 0 ? outer : -outer + curb;
                model.FloorPatch(-outer, -apronHalf, curbBack, curbFront, curbY, Paint.Denim);
                model.FloorPatch(apronHalf, outer, curbBack, curbFront, curbY, Paint.Denim);
            }
            model.FloorPatch(-outer, -outer + curb, -outer + curb, outer - curb, curbY, Paint.Denim);
            model.FloorPatch(outer - curb, outer, -outer + curb, outer - curb, curbY, Paint.Denim);
            return model.Build("Resort street paving");
        }

        internal static Mesh StreetCrosswalk(float span = 8.4f, float width = 3.2f)
        {
            var model = new ModelBuilder();
            const int stripes = 6;
            const float stripeWidth = .34f;
            float pitch = (width - stripeWidth) / (stripes - 1);
            float start = -width * .5f;
            float halfSpan = span * .5f;
            for (int i = 0; i < stripes; i++)
            {
                float z0 = start + i * pitch;
                model.FloorPatch(-halfSpan, halfSpan, z0, z0 + stripeWidth, .015f, Paint.Silver);
            }
            return model.Build("Street crosswalk");
        }

        internal static Mesh HarborPlazaPaving()
        {
            var model = new ModelBuilder();
            const float half = 8.4f;
            const float border = .36f;
            const float aisle = 1.65f;
            model.FloorPatch(-half + border, half - border, -half + border, -aisle, .014f, Paint.Steel);
            model.FloorPatch(-half + border, half - border, aisle, half - border, .014f, Paint.Steel);
            model.FloorPatch(-half + border, half - border, -aisle, aisle, .017f, Paint.Bandage);
            model.FloorPatch(-half, half, -half, -half + border, .019f, Paint.Denim);
            model.FloorPatch(-half, half, half - border, half, .019f, Paint.Denim);
            model.FloorPatch(-half, -half + border, -half + border, half - border, .019f, Paint.Denim);
            model.FloorPatch(half - border, half, -half + border, half - border, .019f, Paint.Denim);
            return model.Build("Harbor plaza paving");
        }

        internal static Mesh GreenhouseWalkway()
        {
            var model = new ModelBuilder();
            const float half = 7.8f;
            const float path = 1.45f;
            const float border = .28f;
            model.FloorPatch(-half, half, -path, path, .015f, Paint.Bandage);
            model.FloorPatch(-half, half, -path - border, -path, .017f, Paint.Steel);
            model.FloorPatch(-half, half, path, path + border, .017f, Paint.Steel);
            model.FloorPatch(-path * .65f, path * .65f, -half, -path - border, .015f, Paint.Bandage);
            model.FloorPatch(-path * .65f, path * .65f, path + border, half, .015f, Paint.Bandage);
            return model.Build("Greenhouse garden walkway");
        }

        internal static Mesh DistrictLandmarkArch(string title, bool rescue)
        {
            var model = new ModelBuilder();
            Paint accent = rescue ? Paint.DeepGreen : Paint.Navy;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 3.15f;
                model.SoftBox(x, 1.68f, 0f, .32f, 3.36f, .34f, Paint.Steel, .04f);
                model.SoftBox(x, .18f, 0f, .44f, .36f, .44f, accent, .04f);
            }
            model.SoftBox(0f, 3.24f, 0f, 6.72f, .64f, .32f, accent, .045f);
            model.Box(0f, 2.91f, 0f, 6.50f, .04f, .34f, Paint.Amber, .01f);
            float signWidth = rescue ? 3.9f : 4.6f;
            model.HotelSign(title, new Vector3(0f, 3.24f, .175f), 0f, signWidth, .025f, accent);
            model.HotelSign(title, new Vector3(0f, 3.24f, -.175f), 180f, signWidth, .025f, accent);
            return model.Build(rescue ? "Rescue pier arch" : "Harbor market arch");
        }

        internal static Mesh RescueApproachPaving()
        {
            var model = new ModelBuilder();
            const float halfX = 4.6f;
            const float halfZ = 2.8f;
            const float stripe = .38f;
            model.FloorPatch(-halfX, halfX, -halfZ + stripe, halfZ - stripe, .015f, Paint.Bandage);
            model.FloorPatch(-halfX, halfX, -halfZ, -halfZ + stripe, .018f, Paint.DeepGreen);
            model.FloorPatch(-halfX, halfX, halfZ - stripe, halfZ, .018f, Paint.DeepGreen);
            for (int i = -2; i <= 2; i++)
                model.FloorPatch(i * 2.2f - .45f, i * 2.2f + .45f, -.32f, .32f, .019f, Paint.Amber);
            return model.Build("Rescue approach paving");
        }

        internal static Mesh FireFlame()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0f, .36f, 0f, .56f, .78f, .56f, Paint.Rust, .18f);
            model.RoundedBox(.08f, .52f, .05f, .38f, .86f, .38f, Paint.Amber, .14f);
            model.RoundedBox(-.12f, .44f, -.06f, .32f, .68f, .32f, Paint.Amber, .12f);
            return model.Build("Fire flame");
        }

        internal static Mesh SmokePuff()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0f, 0f, 0f, .82f, .64f, .82f, Paint.Ink, .26f);
            model.RoundedBox(.24f, .18f, .14f, .58f, .48f, .58f, Paint.Boots, .20f);
            return model.Build("Smoke puff");
        }

        internal static Mesh RescuePoint()
        {
            var model = new ModelBuilder();
            model.Box(0, .015f, 0, 9f, .03f, 8f, Paint.Navy, .05f);
            model.Box(0, .043f, 0, 4.8f, .037f, .48f, Paint.Ivory, .085f);
            model.Box(0, .043f, 0, .48f, .037f, 4.8f, Paint.Ivory, .085f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 4f;
                model.Box(x, 1.15f, 3.25f, .22f, 2.3f, .26f, Paint.Silver, .06f);
                model.Box(x, 2.32f, 3.25f, .57f, .45f, .58f, Paint.Amber, .09f);
            }
            model.Box(0, 2.63f, 3.25f, 8.6f, .38f, .18f, Paint.Amber, .055f);
            return model.Build("Embassy rescue marker");
        }

        internal static Mesh RescuePier()
        {
            var model = new ModelBuilder();
            model.Box(0, .20f, 0, 21f, .4f, 7f, Paint.Rust, .075f);
            for (int i = -4; i <= 4; i++)
                model.Box(i * 2.25f, .42f, 0, .055f, .05f, 7f, Paint.Boots, .011f);
            model.Box(5.6f, .28f, 6.35f, 10.5f, 1.1f, 3.4f, Paint.Ivory, .27f);
            model.Box(5.6f, .47f, 6.35f, 10.6f, .25f, 3.45f, Paint.Rust, .10f);
            model.Box(6.6f, 1.18f, 6.35f, 3.8f, .87f, 2.35f, Paint.Silver, .19f);
            model.Box(7.6f, 1.32f, 6.35f, 1.7f, .37f, 2.40f, Paint.Navy, .11f);
            return model.Build("Rescue pier and boat");
        }

        internal static Mesh TerrainSlab(float width, float depth, int shoreline = 0)
        {
            var model = new ModelBuilder();
            bool water = shoreline != 0;
            model.Box(0, -.3f, 0, width, .6f, depth, water ? Paint.Denim : Paint.DeepGreen, .05f);
            if (water)
            {
                for (int i = 0; i < 3; i++)
                {
                    float edge = shoreline * (depth * .5f - 1.5f - i * 2.3f);
                    model.Box(0, .01f, edge, width - .2f, .02f, .29f - i * .05f,
                        i == 0 ? Paint.Cyan : Paint.Steel, .045f);
                }
                for (int i = 0; i < 48; i++)
                {
                    float x = ((i * 17 % 53) / 53f - .5f) * (width - 12f);
                    float z = ((i * 31 % 53) / 53f - .5f) * (depth - 4f);
                    model.Box(x, .015f, z, 2f + i % 7, .03f, .13f + (i % 3) * .1f,
                        i % 5 == 0 ? Paint.Cyan : Paint.Steel, .05f);
                }
            }
            return model.Build(water ? "Coastal water" : "Foothills terrain");
        }

        internal static Mesh BorderWall(Vector3 size, bool coast)
        {
            var model = new ModelBuilder();
            model.Box(0, size.y * .5f, 0, size.x, size.y, size.z, coast ? Paint.Steel : Paint.DeepGreen, .09f);
            model.Box(0, size.y, 0, size.x, .23f, size.z + .08f, coast ? Paint.Silver : Paint.Jacket, .08f);
            return model.Build(coast ? "Seawall" : "Rock embankment");
        }

        internal static Mesh Mountain(Vector3 size)
        {
            var model = new ModelBuilder();
            model.Peak(size);
            return model.Build("Faceted mountain");
        }

        internal static Mesh Tunnel()
        {
            var model = new ModelBuilder();
            model.Box(0, .035f, 0, 12f, .07f, 14f, Paint.Steel);
            model.Box(0, 2.7f, 4.2f, 11f, 5.4f, .55f, Paint.Ink);
            model.Box(-6.15f, 2f, 0, 1.45f, 4f, 12f, Paint.Silver, .12f);
            model.Box(6.15f, 2f, 0, 1.45f, 4f, 12f, Paint.Silver, .12f);
            model.Arch();
            for (int i = -2; i <= 2; i++)
                model.Box(i * 2f, 1.1f, 3.85f, 1f, .30f, .20f, Paint.Amber, .04f);
            return model.Build("Mountain tunnel");
        }

        private static Mesh CreateWeapon(bool shotgun)
        {
            var model = new ModelBuilder();
            model.Box(0, -.088f, -.005f, .145f, .245f, .174f, Paint.Boots, .027f, new Vector3(14f, 0, 0));
            if (shotgun)
            {
                model.RoundedBox(0, -.024f, -.174f, .184f, .194f, .366f, Paint.Rust, .062f);
                model.Box(0, -.027f, -.36f, .184f, .21f, .042f, Paint.Boots, .012f);
                model.Box(0, .047f, .146f, .218f, .166f, .322f, Paint.Steel, .024f);
                model.Barrel(0, .103f, .243f, .785f, .065f, Paint.Steel);
                model.Box(0, .167f, .510f, .055f, .012f, .467f, Paint.Silver, .003f);
                model.RoundedBox(0, -.004f, .437f, .246f, .145f, .287f, Paint.Rust, .040f);
                for (int i = 0; i < 4; i++)
                    model.Box(0, -.004f, .352f + i * .053f, .249f, .102f, .013f, Paint.Boots, .005f);
                model.Box(0, .17f, .72f, .037f, .035f, .034f, Paint.Amber, .008f);
                AddReceiverDetail(model, .111f, .06f, .158f);
            }
            else
            {
                model.Box(0, .021f, .132f, .194f, .111f, .432f, Paint.Steel, .020f);
                model.RoundedBox(0, .105f, .142f, .185f, .112f, .520f, Paint.Silver, .027f);
                model.Barrel(0, .105f, .373f, .443f, .054f, Paint.Steel);
                model.Box(0, .171f, .355f, .039f, .034f, .042f, Paint.Amber, .006f);
                model.Box(0, .169f, -.081f, .095f, .034f, .048f, Paint.Boots, .007f);
                for (int i = 0; i < 4; i++)
                    model.Box(0, .102f, -.060f + i * .035f, .191f, .058f, .009f, Paint.Steel, .003f,
                        new Vector3(13f, 0, 0));
                model.Box(0, -.11f, .129f, .132f, .031f, .153f, Paint.Boots, .008f);
                model.Box(0, -.056f, .204f, .130f, .116f, .034f, Paint.Boots, .008f,
                    new Vector3(-13f, 0, 0));
                AddReceiverDetail(model, .093f, .114f, .127f);
            }
            return model.Build(shotgun ? "Shotgun" : "Pistol");
        }

        private static Mesh CreateClub()
        {
            var model = new ModelBuilder();
            model.RoundedBox(.06f, -.09f, .20f, .105f, .11f, .57f, Paint.Rust, .026f);
            model.RoundedBox(.06f, -.09f, .54f, .18f, .18f, .41f, Paint.OchreSkin, .05f);
            model.RoundedBox(.06f, -.09f, -.013f, .118f, .121f, .17f, Paint.Boots, .03f);
            for (int i = 0; i < 4; i++)
                model.RoundedBox(.06f, -.09f, -.069f + i * .041f, .122f, .126f, .011f, Paint.Denim, .005f);
            model.Box(.103f, -.012f, .56f, .013f, .007f, .20f, Paint.Rust, .002f, new Vector3(0f, 8f, 0f));
            model.Box(.047f, .001f, .53f, .009f, .005f, .25f, Paint.Rust, .002f, new Vector3(0f, -4f, 0f));
            return model.Build("Club");
        }

        private static Mesh CreateFistIcon()
        {
            var model = new ModelBuilder();
            // Stylized clenched fist silhouette for the weapon switcher preview.
            model.RoundedBox(0f, 0f, .04f, .15f, .14f, .17f, Paint.TravelerSkin, .042f);
            for (int i = 0; i < 4; i++)
                model.RoundedBox(-.051f + i * .034f, .025f, .115f, .031f, .078f, .048f, Paint.Peach, .012f);
            model.RoundedBox(-.068f, -.018f, .095f, .042f, .052f, .095f, Paint.TravelerSkin, .016f);
            model.RoundedBox(0f, -.02f, -.095f, .115f, .11f, .13f, Paint.Jacket, .026f);
            return model.Build("Fists");
        }

        internal static Mesh SearchableContainerBase(bool chest, bool street = false)
        {
            var model = new ModelBuilder();
            float width = chest ? 1.16f : .82f;
            float height = chest ? .60f : .94f;
            float depth = chest ? .69f : .73f;
            Paint body = street ? Paint.Boots : chest ? Paint.Rust : Paint.DeepGreen;
            model.Box(0, .08f, 0, width, .16f, depth, body, .035f);
            if (chest)
            {
                model.Box(0f, .055f, 0f, width + .028f, .09f, depth + .028f, Paint.Ink, .045f);
                model.Box(0f, .47f, .392f, .124f, .052f, .021f, Paint.Ink);
                model.Box(0f, .47f, .405f, .085f, .022f, .016f, Paint.Silver);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(side * (width - .11f) * .5f, height * .5f, 0, .11f, height, depth, body, .025f);
                model.Box(0, height * .5f, side * (depth - .11f) * .5f, width - .19f, height, .11f, body, .025f);
            }
            model.Box(0, height * .78f, depth * .5f + .021f, chest ? .22f : .35f, .10f, .045f,
                chest ? Paint.Amber : Paint.Silver, .012f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(side * width * .31f, height * .52f, depth * .5f + .015f, .095f, height * .88f, .035f,
                    street ? Paint.Silver : Paint.Steel, .01f);
                if (chest)
                {
                    float strap = side * width * .31f;
                    model.Box(strap, .515f, .38f, .036f, .036f, .012f, Paint.Ink);
                    model.Box(strap, .12f, .38f, .036f, .036f, .012f, Paint.Ink);
                    for (int end = -1; end <= 1; end += 2)
                        model.Box(side * .608f, .425f, end * .125f, .083f, .066f, .05f, Paint.Steel, .012f);
                    model.RoundedBox(side * .65f, .425f, 0f, .042f, .052f, .29f, Paint.Silver, .02f);
                }
                else model.Box(side * width * .51f, height * .73f, 0f, .055f, .12f, .24f, Paint.Silver, .016f);
            }
            if (!chest)
            {
                model.Box(-width * .29f, .10f, depth * .39f, .16f, .19f, .18f, Paint.Boots, .032f);
                model.Box(width * .29f, .10f, depth * .39f, .16f, .19f, .18f, Paint.Boots, .032f);
            }
            return model.Build(chest ? "Chest" : "Bin");
        }

        internal static Mesh SearchableContainerLid(bool chest, bool street = false)
        {
            var model = new ModelBuilder();
            float width = chest ? 1.16f : .82f;
            float depth = chest ? .69f : .73f;
            Paint lid = street ? Paint.Steel : chest ? Paint.OchreSkin : Paint.Jacket;
            if (chest)
            {
                model.RoundedBox(0f, 0f, depth * .5f, width + .05f, .12f, depth + .04f, lid, .056f);
                // Build the bands in hinge space so they rotate with the lid.
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * width * .31f;
                    Paint band = street ? Paint.Silver : Paint.Steel;
                    model.Box(x, .06f, depth * .5f, .095f, .019f, depth + .01f, band, .009f);
                    model.Box(x, 0f, depth + .018f, .095f, .114f, .022f, band);
                    model.Box(x, .05f, depth + .004f, .095f, .034f, .04f, band, .006f, new Vector3(36f, 0f, 0f));
                    model.Box(x, -.061f, depth * .5f, .062f, .012f, depth - .12f, Paint.Boots);
                }
                model.RoundedBox(0f, .061f, depth * .5f, .43f, .018f, .23f, Paint.Boots, .034f);
                for (int side = -1; side <= 1; side += 2)
                    model.Box(side * .135f, .082f, depth * .5f, .052f, .052f, .072f, Paint.Silver, .01f);
                model.RoundedBox(0f, .114f, depth * .5f, .32f, .05f, .073f, Paint.Ink, .022f);
            }
            else model.Box(0f, 0f, depth * .5f, width + .05f, .12f, depth + .04f, lid, .025f);
            model.Box(0f, -.07f, depth - .05f, .22f, .09f, .12f, street ? Paint.Amber : Paint.Silver, .017f);
            return model.Build(chest ? "Chest lid" : "Bin lid");
        }

        internal static Vector3 ContainerLidHinge(bool chest)
        {
            float height = chest ? .60f : .94f;
            float depth = chest ? .69f : .73f;
            return new Vector3(0f, height + .045f, -depth * .5f);
        }

        internal static Mesh WritingDeskBase()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .888f, 0f, 1.53f, .105f, .86f, Paint.OchreSkin, .065f, .028f);
            model.SoftBox(0f, .828f, -.014f, 1.43f, .031f, .79f, Paint.Rust, .028f, .012f);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                model.Profile(new Vector3(x * .64f, 0f, z * .315f), Paint.Boots, .50f,
                    (.02f, .039f, .040f, 0f), (.12f, .044f, .045f, 0f),
                    (.66f, .054f, .052f, 0f), (.84f, .058f, .056f, 0f));
                model.SoftBox(x * .64f, .027f, z * .315f, .087f, .045f, .09f, Paint.Amber, .014f);
            }
            model.SoftBox(0f, .736f, -.077f, 1.35f, .17f, .57f, Paint.Rust, .032f);
            return model.Build("Writing desk");
        }

        internal static Mesh DeskDrawer()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .725f, .381f, 1.11f, .18f, .077f, Paint.Rust, .026f);
            model.SoftBox(0f, .737f, .444f, .19f, .026f, .038f, Paint.Amber, .011f);
            model.SoftBox(0f, .646f, .17f, 1.04f, .07f, .42f, Paint.OchreSkin, .018f);
            model.SoftBox(-.50f, .704f, .17f, .06f, .13f, .42f, Paint.Rust, .018f);
            model.SoftBox(.50f, .704f, .17f, .06f, .13f, .42f, Paint.Rust, .018f);
            return model.Build("Desk drawer");
        }

        internal static Mesh Bed()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .32f, 0f, 2.08f, .40f, 3.25f, Paint.Boots, .095f, .056f);
            model.SoftBox(0f, .49f, 0f, 2.05f, .14f, 3.20f, Paint.Rust, .08f, .03f);
            model.SoftBox(0f, .70f, 1.58f, 2.11f, 1.36f, .23f, Paint.Rust, .10f, .09f);
            for (int panel = -1; panel <= 1; panel++)
                model.SoftBox(panel * .65f, 1.01f, 1.43f, .65f, .65f, .19f, Paint.OchreSkin, .074f, .078f);
            model.SoftBox(0f, .624f, 0f, 1.98f, .19f, 3.10f, Paint.Ivory, .14f, .047f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.SoftBox(side * .48f, .745f, 1.04f, .82f, .045f, .60f, Paint.Bandage, .12f, .016f);
                model.SoftBox(side * .48f, .789f, 1.04f, .78f, .127f, .56f, Paint.Ivory, .18f, .052f);
                model.Limb(new Vector3(side * .80f, .24f, -1.22f), new Vector3(side * .87f, .025f, -1.28f), .105f, Paint.Rust);
            }
            return model.Build("House bed");
        }

        internal sealed class BedBlanket
        {
            private const int Columns = 41;
            private const int Rows = 53;
            private const int Hem = (Rows - 1) * Columns;
            private readonly Vector3[] flat = new Vector3[Columns * Rows];
            private readonly Vector3[] tucked = new Vector3[Columns * Rows];
            private const int Binding = Hem + 4 * Columns;
            private readonly Vector3[] vertices = new Vector3[Binding + 2 * Columns];
            internal Mesh Mesh { get; }
            private float currentBlend;
            private float foldProgress;

            internal BedBlanket()
            {
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>((Columns - 1) * (Rows - 1) * 6);
                for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int index = row * Columns + column;
                    float u = column / (float)(Columns - 1), v = row / (float)(Rows - 1);
                    float edge = Mathf.Abs(u * 2f - 1f);
                    float edgeDrop = .092f * Mathf.Pow(Mathf.InverseLerp(.85f, 1f, edge), 2f);
                    float footDrop = .075f * Mathf.Pow(Mathf.InverseLerp(.09f, 0f, v), 2f);
                    float fold = .007f * Mathf.Sin(34f * u + 7f * v) + .004f * Mathf.Sin(13f * u - 21f * v);
                    float x = Mathf.Lerp(-1.017f, 1.017f, u);
                    flat[index] = new Vector3(x, .774f - Mathf.Max(edgeDrop, footDrop) + fold, Mathf.Lerp(-1.58f, .785f, v));
                    float z = Mathf.Lerp(-1.58f, .55f, v);
                    float body = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.23f, .68f, edge)))
                        * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.0f, -.63f, z));
                    float lift = Mathf.Lerp(.30f, .34f, Mathf.InverseLerp(-.45f, .52f, z)) * body;
                    // Leave slack over both sock tips without raising the entire duvet.
                    float across = (Mathf.Abs(x) - .106f) / .133f;
                    float along = (z + .42f) / .20f;
                    lift += .061f * Mathf.Exp(-across * across - along * along);
                    tucked[index] = new Vector3(x, flat[index].y + lift, z);
                    uv[index] = TexturedSwatch(Paint.Denim, u, v);
                }

                // Use a separate UV strip for the light fabric binding along the turned edge.
                for (int row = 1; row < Rows + 5; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int index = row * Columns + column;
                    if (index >= Binding) uv[index] = PaletteSwatch(Paint.Bandage);
                    else if (row >= Rows) uv[index] = TexturedSwatch(Paint.Denim, column / (float)(Columns - 1), .98f);
                    if (column == 0 || row == Rows + 1 || row == Rows + 3) continue;
                    int a = index - Columns - 1;
                    triangles.Add(a);
                    triangles.Add(a + Columns);
                    triangles.Add(index);
                    triangles.Add(a);
                    triangles.Add(index);
                    triangles.Add(a + 1);
                }
                Mesh = new Mesh { name = "501 blanket" };
                Mesh.MarkDynamic();
                System.Array.Copy(flat, vertices, flat.Length);
                Mesh.vertices = vertices;
                Mesh.uv = uv;
                Mesh.SetTriangles(triangles, 0);
                Upload();
            }

            internal void SetBlend(float blend)
            {
                if (Mesh == null || (foldProgress == 0f && Mathf.Approximately(blend, currentBlend))) return;
                foldProgress = 0f;
                currentBlend = blend;
                for (int i = 0; i < flat.Length; i++) vertices[i] = Vector3.Lerp(flat[i], tucked[i], blend);
                Upload();
            }

            internal Vector3 Grip(int hand) => vertices[Hem + (hand == 0 ? 25 : 15)];

            internal void FoldDown(float pull, float settle)
            {
                if (Mesh == null || (foldProgress == 1f && settle >= 1f)) return;
                currentBlend = 1f;
                foldProgress = (pull + settle) * .5f;
                float toss = Mathf.Sin(pull * Mathf.PI);
                for (int i = 0; i < flat.Length; i++)
                {
                    float v = (i / Columns) / (float)(Rows - 1);
                    Vector3 point = tucked[i];
                    float x = point.x;
                    // A pair of grip points leads the sides. A travelling crease piles up at the foot.
                    float distance = Mathf.Abs(Mathf.Abs(x) - .254f);
                    float grip = Mathf.Exp(-12f * distance * distance);
                    float lag = .22f * (1f - grip) * toss;
                    float travel = Mathf.Max(0f, pull - lag);
                    float wave = v - (1f - .63f * pull);
                    float crest = Mathf.Exp(-42f * wave * wave);
                    float ripple = Mathf.Sin(13f * v + 4f * x + .6f * Mathf.Sin(7f * x));
                    float fold = Mathf.Sin(18f * v + 2.3f * x + .85f * ripple);
                    point.z -= v * (1.20f * travel + settle * (.012f * ripple + .055f * x + .03f * Mathf.Sin(6f * x)));
                    point.x -= x * v * .067f * toss;
                    float edge = Mathf.SmoothStep(1f, .05f, Mathf.InverseLerp(.82f, 1.02f, Mathf.Abs(x)));
                    float ridge = edge * v * (.091f + .045f * fold + .027f * ripple + .009f * Mathf.Sin(27f * x + 12f * v));
                    float lift = toss * (.16f * crest + .105f * grip * v * v + .04f * ripple * v);
                    point.y = Mathf.Lerp(point.y + lift, flat[i].y + ridge, settle);
                    vertices[i] = point;
                }
                Upload();
            }

            private void Upload()
            {
                for (int i = Hem; i < Hem + Columns; i++)
                {
                    vertices[i + Columns] = vertices[i] + new Vector3(0f, .006f, .016f);
                    vertices[i + 2 * Columns] = vertices[i] + new Vector3(0f, -.012f, .024f);
                    vertices[i + 3 * Columns] = vertices[i] + new Vector3(0f, -.033f, .009f);
                    int seam = Binding + i - Hem;
                    vertices[seam] = vertices[i + Columns];
                    vertices[seam + Columns] = vertices[i + 2 * Columns];
                }
                Mesh.vertices = vertices;
                Mesh.RecalculateNormals();
                Mesh.RecalculateBounds();
            }
        }

        internal const float HotelBalconyDepth = 1.35f;
        internal const float StairShaftInset = 3.48f;
        private const float SuiteWallOffset = .10f;
        internal const float HotelCorridorHalf = 1.20f;
        internal const float HotelRoomSplitX = -1.775f;
        internal const float HotelFoyerLeftX = 3.65f;
        internal const float HotelWestBalconyX = -3.55f;
        internal const float HotelEastBalconyX = 0f;

        internal readonly struct HotelOpening
        {
            internal readonly Vector3 LocalPosition;
            internal readonly Vector3 TargetOffset;
            internal readonly float Width;
            internal readonly float Height;
            internal readonly float ClosedYaw;
            internal readonly float OpenSwing;
            internal readonly Vector3 SlideOffset;
            internal readonly bool IsSliding;
            internal readonly bool StartsClosed;
            internal readonly bool IsGlass;
            internal readonly string OpenPrompt;
            internal readonly string ClosePrompt;
            internal readonly ArenaDistrict.RoomLock Lock;

            internal static HotelOpening Hinged(Vector3 hingeLocal, Vector3 targetLocal, float width, float height,
                float closedYaw, float openSwing, bool startsClosed, bool isGlass = false,
                string openPrompt = "문 열기", string closePrompt = "문 닫기", ArenaDistrict.RoomLock roomLock = ArenaDistrict.RoomLock.None) =>
                new HotelOpening(hingeLocal, targetLocal, width, height, closedYaw, openSwing, Vector3.zero,
                    false, startsClosed, isGlass, openPrompt, closePrompt, roomLock);

            internal static HotelOpening Sliding(Vector3 centerLocal, float width, float height, Vector3 slideOffset,
                bool startsClosed = true, string openPrompt = "발코니 창문 열기", string closePrompt = "발코니 창문 닫기",
                ArenaDistrict.RoomLock roomLock = ArenaDistrict.RoomLock.None) =>
                new HotelOpening(centerLocal, centerLocal + Vector3.up * 1.08f, width, height, 0f, 0f, slideOffset,
                    true, startsClosed, true, openPrompt, closePrompt, roomLock);

            private HotelOpening(Vector3 localPosition, Vector3 targetOffset, float width, float height,
                float closedYaw, float openSwing, Vector3 slideOffset, bool isSliding, bool startsClosed, bool isGlass,
                string openPrompt, string closePrompt, ArenaDistrict.RoomLock roomLock)
            {
                LocalPosition = localPosition;
                TargetOffset = targetOffset;
                Width = width;
                Height = height;
                ClosedYaw = closedYaw;
                OpenSwing = openSwing;
                SlideOffset = slideOffset;
                IsSliding = isSliding;
                StartsClosed = startsClosed;
                IsGlass = isGlass;
                OpenPrompt = openPrompt;
                ClosePrompt = closePrompt;
                Lock = roomLock;
            }
        }

        internal static Mesh HotelStorey(Vector2 footprint, int floor, float stairLeft, float stairRight,
            List<Bounds> cover, List<Bounds> panes, List<HotelOpening> openings)
        {
            var model = new ModelBuilder(suiteTexture: true);
            float w = footprint.x, d = footprint.y, hx = w * .5f, hz = d * .5f;
            const float h = HotelStoreyHeight, wall = .31f, inWall = .16f, lobbyDoorWidth = 2.60f;
            float stairWallX = stairLeft - SuiteWallOffset;
            int landingSide = (floor & 1) == 0 ? -1 : 1;
            float stairDoorCenter = landingSide > 0 ? 4.85f : -3.85f;
            Paint stone = floor == 0 ? Paint.Denim : Paint.Ivory;
            AddStoreySlab(model, cover, hx, hz, stairLeft, stairRight, floor, hasUpperFloor: floor < 4);

            // Exterior walls (west/east and south/north)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (hx - wall * .5f);
                float z = side * (hz - wall * .5f);
                if (floor == 0)
                {
                    if (side < 0)
                    {
                        float bayDepth = d / 3f;
                        for (int bay = -1; bay <= 1; bay++)
                            AddWindowBay(model, cover, panes, x, bay * bayDepth, bayDepth, bayDepth - .92f,
                                .62f, 2.48f, h, wall, stone, Paint.Denim, alongX: false);
                    }
                    else
                    {
                        BoxCover(x, h * .5f, 0f, wall, h, d, stone);
                    }
                }
                else if (side > 0)
                    AddStairWall(model, cover, panes, x, d, h, wall, stone, Paint.Denim);
                else
                {
                    float bayDepth = d / 3f;
                    for (int bay = -1; bay <= 1; bay++)
                    {
                        float center = bay * bayDepth;
                        float openingWidth = bayDepth - .86f;
                        AddWindowBay(model, cover, panes, x, center, bayDepth, openingWidth,
                            .85f, 2.47f, h, wall, stone, Paint.Denim, alongX: false);
                    }
                }

                if (floor == 0)
                {
                    float sideWall = (w - lobbyDoorWidth) * .5f;
                    for (int wing = -1; wing <= 1; wing += 2)
                        AddWindowBay(model, cover, panes, z, wing * (lobbyDoorWidth + sideWall) * .5f,
                            sideWall, sideWall - 1.45f, .55f, 2.42f, h, wall, stone, Paint.Denim);
                    BoxCover(0f, (h + 2.38f) * .5f, z, lobbyDoorWidth, h - 2.38f, wall, Paint.Denim);
                    // Double lobby glass doors (start open for smooth exit, closable with F).
                    float leafWidth = lobbyDoorWidth * .5f;
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(-leafWidth, 0f, z),
                        new Vector3(-leafWidth * .5f, 1.05f, z),
                        leafWidth, 2.34f, 0f, side > 0 ? 96f : -96f,
                        startsClosed: false, isGlass: true, openPrompt: "로비 문 열기", closePrompt: "로비 문 닫기"));
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(leafWidth, 0f, z),
                        new Vector3(leafWidth * .5f, 1.05f, z),
                        leafWidth, 2.34f, 180f, side > 0 ? -96f : 96f,
                        startsClosed: false, isGlass: true, openPrompt: "로비 문 열기", closePrompt: "로비 문 닫기"));

                    model.SoftBox(0f, 2.85f, z + side * 1.06f, 5.25f, .26f, 2.45f, Paint.Navy, .045f);
                    model.SoftBox(0f, 2.79f, z + side * 2.22f, 5.21f, .54f, .18f, Paint.Denim, .032f);
                    model.Box(0f, 2.55f, z + side * 2.32f, 5.02f, .027f, .025f, Paint.Amber, .008f);
                    for (int lamp = -1; lamp <= 1; lamp++)
                        model.SoftBox(lamp * 1.47f, 2.708f, z + side * 1.43f, .22f, .04f, .22f,
                            Paint.Ivory, .09f);
                    for (int wing = -1; wing <= 1; wing += 2)
                    {
                        float pierX = wing * 2.43f;
                        float pierZ = z + side * 1.86f;
                        model.SoftBox(pierX, 1.37f, pierZ, .29f, 2.74f, .34f, Paint.Steel, .045f);
                        model.SoftBox(pierX, .15f, pierZ, .38f, .30f, .42f, Paint.Denim, .04f);
                        cover.Add(new Bounds(new Vector3(pierX, 1.37f, pierZ), new Vector3(.29f, 2.74f, .34f)));
                        cover.Add(new Bounds(new Vector3(pierX, .15f, pierZ), new Vector3(.38f, .30f, .42f)));
                    }
                    model.HotelSign("EXIT", new Vector3(0f, 2.54f, z - side * .19f),
                        side > 0 ? 180f : 0f, .64f, .023f, Paint.DeepGreen);
                }
                else
                {
                    // 4 room-aligned exterior bays on north/south facades:
                    // West bedroom window, West balcony sliding door, East balcony sliding door, East/Foyer/Stair windows.
                    AddWindowBay(model, cover, panes, z, -7.10f, 3.55f, 2.35f, .78f, 2.48f, h, wall, stone, Paint.Denim);
                    AddBalconyBay(z, side, HotelWestBalconyX, 3.55f, slideDir: -1f);
                    AddBalconyBay(z, side, HotelEastBalconyX, 3.55f, slideDir: 1f);
                    AddWindowBay(model, cover, panes, z, 2.7125f, 1.875f, 1.12f, .82f, 2.48f, h, wall, stone, Paint.Denim);
                    AddWindowBay(model, cover, panes, z, 4.4725f, 1.645f, .88f, .88f, 2.44f, h, wall, stone, Paint.Denim);
                    AddWindowBay(model, cover, panes, z, (stairWallX + hx) * .5f, hx - stairWallX, 2.15f,
                        .82f, 2.48f, h, wall, stone, Paint.Denim);
                    foreach (float jamb in new[] { -5.325f, -1.775f, 1.775f, HotelFoyerLeftX, stairWallX })
                        model.Box(jamb, 1.43f, z + side * .167f, .12f, 2.86f, .054f, Paint.Silver, .012f);
                }
                if (floor > 0 || side < 0)
                    for (int split = -1; split <= 1; split += 2)
                        model.Box(x + side * .167f, 1.43f, split * d / 6f, .054f, 2.86f, .12f,
                            floor == 0 ? Paint.Steel : Paint.Silver, .012f);
                model.Box(0f, h - .12f, z + side * .28f, w + .33f, .24f, .32f, Paint.Navy, .018f);
                model.Box(x + side * .28f, h - .12f, 0f, .32f, .24f, d - .075f, Paint.Navy, .018f);
                for (int end = -1; end <= 1; end += 2)
                    model.Box(side * (hx - .08f), h * .5f - .09f, end * (hz - .08f),
                        .28f, h - .42f, .28f, Paint.Steel, .02f);
            }

            AddStairLandingTrim(model, stairLeft, stairRight, floor);

            // On the north landings, keep the open leaf beyond both stair approaches.
            {
                const float doorHalf = .78f;
                WallZ(stairWallX, -hz + wall, stairDoorCenter - doorHalf, Paint.Peach);
                WallZ(stairWallX, stairDoorCenter + doorHalf, hz - wall, Paint.Peach);
                BoxCover(stairWallX, (h + 2.18f) * .5f, stairDoorCenter, inWall, h - 2.18f, doorHalf * 2f, Paint.Denim);
                model.FloorPatch(stairWallX - .25f, stairWallX + .25f,
                    stairDoorCenter - doorHalf, stairDoorCenter + doorHalf,
                    floor == 0 ? GroundFloorFinishHeight + .012f : .038f, Paint.Amber);
                model.HotelSign("STAIRS", new Vector3(stairWallX - .115f, 2.42f, stairDoorCenter),
                    -90f, .91f, .023f, Paint.DeepGreen);
                model.HotelSign(floor == 0 ? "LOBBY" : $"FLOOR {floor + 1}",
                    new Vector3(stairWallX + .115f, 2.42f, stairDoorCenter), 90f, 1.20f, .023f, Paint.Denim);
                openings.Add(HotelOpening.Hinged(
                    new Vector3(stairWallX, 0f, stairDoorCenter + landingSide * doorHalf),
                    new Vector3(stairWallX, 1.05f, stairDoorCenter),
                    doorHalf * 2f, 2.15f, landingSide * 90f, -landingSide * 92f,
                    startsClosed: false, isGlass: false, openPrompt: "계단실 문 열기", closePrompt: "계단실 문 닫기"));
            }

            if (floor == 0)
            {
                BuildLobbyInterior();
            }
            else
            {
                BuildGuestFloorInterior();
            }

            return model.Build($"Seaview Resort floor {floor + 1}");

            void BoxCover(float x, float y, float z, float width, float height, float depth, Paint color)
                => AddBuildingBox(model, cover, new Vector3(x, y, z), new Vector3(width, height, depth), color);

            void WallX(float left, float right, float z, Paint paint)
            {
                if (right - left <= .02f) return;
                BoxCover((left + right) * .5f, h * .5f, z, right - left, h, inWall, paint);
            }

            void WallZ(float x, float back, float front, Paint paint)
            {
                if (front - back <= .02f) return;
                BoxCover(x, h * .5f, (back + front) * .5f, inWall, h, front - back, paint);
            }

            void AddBalconyBay(float z, int side, float center, float bayWidth, float slideDir)
            {
                const float openingWidth = 2.00f;
                const float lintel = 2.40f;
                AddWindowBay(model, cover, panes, z, center, bayWidth, openingWidth,
                    .04f, lintel, h, wall, stone, Paint.Denim, glazed: false);
                // Bottom aluminum sliding track
                model.Box(center, .025f, z, openingWidth, .05f, wall + .02f, Paint.Steel);
                openings.Add(HotelOpening.Sliding(
                    new Vector3(center, .04f, z),
                    openingWidth, lintel - .04f,
                    new Vector3(slideDir * 1.65f, 0f, 0f),
                    startsClosed: true, roomLock: floor == 4 && side == 1 && slideDir < 0f
                        ? ArenaDistrict.RoomLock.None : ArenaDistrict.RoomLock.OtherGuest));

                float deckWidth = bayWidth - .26f;
                float deckCenter = side * (hz + HotelBalconyDepth * .5f);
                float railZ = side * (hz + HotelBalconyDepth - .06f);
                BoxCover(center, -.10f, deckCenter, deckWidth, .20f, HotelBalconyDepth, stone);
                BoxCover(center, .20f, railZ, deckWidth, .40f, .12f, Paint.Denim);
                model.RoundedBox(center, .364f, railZ, deckWidth, .055f, .15f, Paint.Silver, .024f);
                model.Box(center, -.105f, railZ + side * .06f, deckWidth, .068f, .04f, Paint.Navy, .012f);
                model.SoftBox(center, 1.05f, railZ, deckWidth, .09f, .15f, Paint.Steel, .037f);
                cover.Add(new Bounds(new Vector3(center, 1.05f, railZ), new Vector3(deckWidth, .09f, .15f)));
                for (int post = -3; post <= 3; post++)
                {
                    model.Limb(new Vector3(center + post * .43f, .40f, railZ),
                        new Vector3(center + post * .43f, 1.03f, railZ), .056f, Paint.Steel);
                    cover.Add(new Bounds(new Vector3(center + post * .43f, .715f, railZ), new Vector3(.056f, .63f, .056f)));
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    BoxCover(center + end * (deckWidth - .12f) * .5f, .52f, deckCenter,
                        .12f, 1.04f, HotelBalconyDepth, Paint.Denim);
                }
                // Small balcony café table & stool in the corner away from the walkway
                float tableX = center - slideDir * (deckWidth * .5f - .56f);
                float tableZ = side * (hz + HotelBalconyDepth * .54f);
                model.Limb(new Vector3(tableX, 0f, tableZ), new Vector3(tableX, .66f, tableZ), .06f, Paint.Steel);
                model.RoundedBox(tableX, .68f, tableZ, .56f, .07f, .56f, Paint.Ivory, .22f);
            }

            void AddElevatorDoors(float x, float z, float facingSign)
            {
                float trimX = x + facingSign * .09f;
                model.Box(trimX, 1.18f, z, .07f, 2.36f, 1.72f, Paint.Denim, .015f);
                model.Box(trimX + facingSign * .02f, 1.12f, z - .38f, .04f, 2.16f, .72f, Paint.Steel, .01f);
                model.Box(trimX + facingSign * .02f, 1.12f, z + .38f, .04f, 2.16f, .72f, Paint.Steel, .01f);
                model.Box(trimX + facingSign * .03f, 2.48f, z, .05f, .20f, .56f, Paint.Ink, .01f);
                model.Box(trimX + facingSign * .04f, 2.48f, z, .04f, .09f, .24f, Paint.Amber);
            }

            void AddBathroomFixtures(float left, float right, float nearZ, float farZ, int side)
            {
                float midX = (left + right) * .5f;
                float midZ = (nearZ + farZ) * .5f;
                float width = right - left;
                float depth = Mathf.Abs(farZ - nearZ);
                // Tiled bathroom floor
                model.Box(midX, .016f, midZ, width - .08f, .024f, depth - .08f, Paint.Silver);
                model.Box(midX, .022f, midZ, width - .26f, .016f, depth - .26f, Paint.Ivory);

                // Toilet against the near wall
                float toiletX = left + .58f;
                float toiletZ = nearZ + side * .44f;
                BoxCover(toiletX, .22f, toiletZ, .44f, .44f, .54f, Paint.Ivory);
                model.RoundedBox(toiletX, .44f, toiletZ + side * .06f, .42f, .08f, .44f, Paint.Ivory, .04f);
                model.Box(toiletX, .62f, toiletZ - side * .20f, .44f, .46f, .20f, Paint.Ivory, .03f);
                model.Box(toiletX + .14f, .86f, toiletZ - side * .20f, .08f, .04f, .06f, Paint.Steel);

                // Bathtub along the west wall
                float tubX = left + .60f;
                float tubZ = farZ - side * .86f;
                BoxCover(tubX, .28f, tubZ, .86f, .56f, 1.44f, Paint.Ivory);
                model.Box(tubX, .50f, tubZ, .66f, .16f, 1.24f, Paint.Silver, .02f);
                model.Box(tubX - .30f, .76f, tubZ - side * .52f, .14f, .10f, .14f, Paint.Steel);

                // Vanity sink + mirror against the far wall
                float sinkX = left + 1.66f;
                float sinkZ = farZ - side * .36f;
                BoxCover(sinkX, .40f, sinkZ, .84f, .80f, .52f, Paint.Rust);
                model.Box(sinkX, .82f, sinkZ, .90f, .08f, .56f, Paint.Ivory, .02f);
                model.Box(sinkX, .86f, sinkZ, .46f, .04f, .34f, Paint.Silver, .02f);
                model.Box(sinkX, .94f, sinkZ + side * .16f, .06f, .16f, .08f, Paint.Steel);
                model.Box(sinkX, 1.54f, farZ - side * .11f, .76f, .78f, .05f, Paint.Silver, .015f);
                model.Box(sinkX, 1.54f, farZ - side * .135f, .64f, .66f, .025f, Paint.Cyan);
            }

            void BuildLobbyInterior()
            {
                const float carpetTop = GroundFloorFinishHeight + .025f;
                AddCarpetRunner(model, 0f, carpetTop, 2.48f, d * .92f, .20f, .08f);
                model.FloorPatch(1.24f, 5.20f, -4.59f, -3.11f, carpetTop, Paint.Denim);

                // Elevator doors on the stairwell wall facing the lobby
                AddElevatorDoors(stairWallX, 0f, -1f);
                model.HotelSign("LIFT", new Vector3(stairWallX - .142f, 2.72f, 0f), -90f,
                    .72f, .021f, Paint.Denim);

                // Reception desk & back office (south-west quadrant)
                float innerWest = -hx + wall;
                float innerSouth = -hz + wall;
                float innerNorth = hz - wall;
                model.SoftBox(-5.65f, .53f, -2.35f, 4.45f, 1.06f, .88f, Paint.Rust, .075f);
                cover.Add(new Bounds(new Vector3(-5.65f, .53f, -2.35f), new Vector3(4.45f, 1.06f, .88f)));
                model.SoftBox(-5.65f, 1.10f, -2.35f, 4.60f, .12f, 1.02f, Paint.OchreSkin, .055f);
                model.HotelSign("RECEPTION", new Vector3(-5.13f, .76f, -1.886f), 0f, 1.81f, .027f, Paint.Navy);
                model.Box(-6.35f, 1.32f, -2.28f, .48f, .34f, .10f, Paint.Ink, .015f);
                model.Box(-4.85f, 1.32f, -2.28f, .48f, .34f, .10f, Paint.Ink, .015f);
                // Side return counter
                BoxCover(-3.55f, .53f, -3.45f, .76f, 1.06f, 1.50f, Paint.Rust);
                model.Box(-3.55f, 1.10f, -3.45f, .86f, .12f, 1.58f, Paint.OchreSkin, .02f);
                // Back-office partition wall behind reception with staff doorway
                WallX(innerWest, -4.15f, -4.65f, Paint.Peach);
                WallX(-2.85f, -2.25f, -4.65f, Paint.Peach);
                WallZ(-2.25f, innerSouth, -4.65f, Paint.Peach);
                BoxCover(-3.50f, (h + 2.16f) * .5f, -4.65f, 1.30f, h - 2.16f, inWall, Paint.Denim);
                // Key rack / hotel board on back wall behind counter
                model.Box(-6.00f, 1.65f, -4.53f, 2.30f, 1.05f, .08f, Paint.Rust, .015f);
                model.Box(-6.00f, 1.65f, -4.48f, 2.08f, .84f, .05f, Paint.Denim, .01f);
                // Back-office desk & filing cabinet
                BoxCover(-6.95f, .40f, -6.55f, 1.65f, .80f, .82f, Paint.Rust);
                BoxCover(-3.20f, .68f, -7.40f, .92f, 1.36f, .64f, Paint.Steel);

                // Waiting lounge (north-west quadrant)
                model.FloorPatch(-7.975f, -3.125f, 2.55f, 6.85f, GroundFloorFinishHeight + .02f, Paint.DeepGreen);
                HotelSeat(-5.55f, 6.20f, 1f);
                HotelSeat(-5.55f, 3.20f, -1f);
                BoxCover(-5.55f, .24f, 4.70f, 1.55f, .48f, .88f, Paint.Rust);
                model.Box(-5.55f, .50f, 4.70f, 1.64f, .08f, .96f, Paint.OchreSkin, .02f);
                // Potted palms in lobby corners
                AddPlanter(-hx + 1.35f, hz - 1.35f);
                AddPlanter(-2.80f, hz - 1.35f);
                // Luggage cart near front entrance
                BoxCover(-2.90f, .18f, 2.15f, 1.10f, .36f, .68f, Paint.Amber);
                model.Limb(new Vector3(-3.36f, .34f, 2.15f), new Vector3(-3.36f, 1.52f, 2.15f), .045f, Paint.Amber);
                model.Limb(new Vector3(-2.44f, .34f, 2.15f), new Vector3(-2.44f, 1.52f, 2.15f), .045f, Paint.Amber);
                model.Limb(new Vector3(-3.36f, 1.52f, 2.15f), new Vector3(-2.44f, 1.52f, 2.15f), .045f, Paint.Amber);

                // Lobby public restroom (north-east quadrant, x: 2.15 .. stairWallX, z: 3.70 .. innerNorth)
                const float restLeft = 2.15f;
                const float restSouth = 3.70f;
                const float restDoorCenter = 3.35f;
                const float restDoorHalf = .50f;
                WallZ(restLeft, restSouth, innerNorth, Paint.Peach);
                WallX(restLeft, restDoorCenter - restDoorHalf, restSouth, Paint.Peach);
                WallX(restDoorCenter + restDoorHalf, stairWallX, restSouth, Paint.Peach);
                BoxCover(restDoorCenter, (h + 2.15f) * .5f, restSouth, restDoorHalf * 2f, h - 2.15f, inWall, Paint.Denim);
                model.HotelSign("WC", new Vector3(restDoorCenter, 2.42f, restSouth - .115f), 180f,
                    .55f, .024f, Paint.Denim);
                openings.Add(HotelOpening.Hinged(
                    new Vector3(restDoorCenter - restDoorHalf, 0f, restSouth),
                    new Vector3(restDoorCenter, 1.05f, restSouth),
                    restDoorHalf * 2f, 2.12f, 0f, -92f,
                    startsClosed: true, isGlass: false, openPrompt: "화장실 문 열기", closePrompt: "화장실 문 닫기"));
                AddBathroomFixtures(restLeft + .08f, stairWallX - .08f, restSouth + .08f, innerNorth, 1);
            }

            void BuildGuestFloorInterior()
            {
                float innerWest = -hx + wall;
                float innerNorth = hz - wall;
                float innerSouth = -hz + wall;

                const float carpetTop = .028f;
                const float corridorCarpetHalfDepth = .79f;
                // Rotate the runner dimensions to follow the corridor along X.
                AddCarpetRunner(model, (-hx + stairWallX) * .5f, carpetTop,
                    hx + stairWallX - .5f, corridorCarpetHalfDepth * 2f, .10f, .08f, alongX: true);
                float foyerCenterX = (HotelFoyerLeftX + stairWallX) * .5f;
                for (int lamp = 0; lamp < 4; lamp++)
                {
                    float lampX = Mathf.Lerp(innerWest + .95f, foyerCenterX - .25f, lamp / 3f);
                    model.Box(lampX, h - .18f, 0f, .44f, .19f, .18f, Paint.Steel, .023f);
                    model.SoftBox(lampX, h - .27f, 0f, .70f, .07f, .30f, Paint.Ivory, .03f);
                }
                float foyerCarpetEnd = Mathf.Abs(stairDoorCenter) + .225f;
                model.FloorPatch(foyerCenterX - .55f, foyerCenterX + .55f,
                    landingSide > 0 ? corridorCarpetHalfDepth : -foyerCarpetEnd,
                    landingSide > 0 ? foyerCarpetEnd : -corridorCarpetHalfDepth, carpetTop, Paint.Denim);

                // Stairwell foyer enclosure walls
                // Close foyer beyond stairwell doorway on the landing side
                WallX(HotelFoyerLeftX, stairWallX, stairDoorCenter + landingSide * .90f, Paint.Peach);
                // Close opposite side of foyer at corridor wall & add elevator doors facing corridor
                WallX(HotelFoyerLeftX, stairWallX, -landingSide * HotelCorridorHalf, Paint.Peach);
                // Elevator doors on the wall closing the non-landing side of the foyer
                float elevZ = -landingSide * (HotelCorridorHalf - .09f);
                model.Box(foyerCenterX, 1.18f, elevZ, 1.06f, 2.36f, .07f, Paint.Denim, .015f);
                model.Box(foyerCenterX - .24f, 1.12f, elevZ + landingSide * .02f, .44f, 2.16f, .04f, Paint.Steel, .01f);
                model.Box(foyerCenterX + .24f, 1.12f, elevZ + landingSide * .02f, .44f, 2.16f, .04f, Paint.Steel, .01f);
                model.Box(foyerCenterX, 2.48f, elevZ + landingSide * .03f, .48f, .18f, .05f, Paint.Ink, .01f);
                model.Box(foyerCenterX, 2.48f, elevZ + landingSide * .04f, .20f, .08f, .04f, Paint.Amber);
                model.HotelSign("LIFT", new Vector3(foyerCenterX, 2.72f, elevZ + landingSide * .10f),
                    landingSide > 0 ? 0f : 180f, .69f, .021f, Paint.Denim);

                // Separate East Rooms from the foyer/utility core along HotelFoyerLeftX
                WallZ(HotelFoyerLeftX, HotelCorridorHalf, innerNorth, Paint.Peach);
                WallZ(HotelFoyerLeftX, innerSouth, -HotelCorridorHalf, Paint.Peach);
                // Separate West Rooms from East Rooms along HotelRoomSplitX
                WallZ(HotelRoomSplitX, HotelCorridorHalf, innerNorth, Paint.Peach);
                WallZ(HotelRoomSplitX, innerSouth, -HotelCorridorHalf, Paint.Peach);

                // Build 4 full enclosed guest rooms per floor (2 north, 2 south)
                for (int side = -1; side <= 1; side += 2)
                {
                    BuildGuestRoom(innerWest, HotelRoomSplitX - .08f, side, isWest: true,
                        isStartingSuite: floor == 4 && side == 1);
                    BuildGuestRoom(HotelRoomSplitX + .08f, HotelFoyerLeftX - .08f, side, isWest: false,
                        isStartingSuite: false);
                }

                void BuildGuestRoom(float left, float right, int side, bool isWest, bool isStartingSuite)
                {
                    float corridorZ = side * HotelCorridorHalf;
                    float outerZ = side > 0 ? innerNorth : innerSouth;
                    float doorHalf = isStartingSuite ? .72f : .58f;
                    float doorCenter = right - 1.00f;

                    // Corridor wall with room entry door
                    WallX(left - .08f, doorCenter - doorHalf, corridorZ, Paint.Peach);
                    WallX(doorCenter + doorHalf, right + .08f, corridorZ, Paint.Peach);
                    AddBaseboard(left - .08f, doorCenter - doorHalf);
                    AddBaseboard(doorCenter + doorHalf, right + .08f);
                    BoxCover(doorCenter, (h + 2.16f) * .5f, corridorZ, doorHalf * 2f, h - 2.16f, inWall, Paint.Denim);
                    int roomNumber = (floor + 1) * 100 + (isWest ? 1 : 3) + (side < 0 ? 1 : 0);
                    model.HotelSign(roomNumber.ToString(), new Vector3(doorCenter, 2.41f, corridorZ - side * .115f),
                        side > 0 ? 180f : 0f, .60f, .023f, Paint.Navy);
                    model.Box(doorCenter, .017f, corridorZ, doorHalf * 2f, .026f, .36f, Paint.Amber);
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(doorCenter - doorHalf, 0f, corridorZ),
                        new Vector3(doorCenter, 1.05f, corridorZ),
                        doorHalf * 2f, 2.14f, 0f, isStartingSuite || side < 0 ? 92f : -92f,
                        startsClosed: true, isGlass: false, openPrompt: "객실 문 열기", closePrompt: "객실 문 닫기",
                        roomLock: isStartingSuite ? ArenaDistrict.RoomLock.StartingRoom : ArenaDistrict.RoomLock.OtherGuest));

                    // En-suite bathroom in the inner-west corner of the room
                    float bathWallX = left + 2.40f;
                    float bathOuterZ = side * 3.72f;
                    const float bathDoorHalf = .70f;
                    float bathDoorCenter = side * 2.50f;
                    WallX(left, bathWallX, bathOuterZ, Paint.Peach);
                    float nearWallZ = side * (HotelCorridorHalf + .08f);
                    float dMin = Mathf.Min(bathDoorCenter - bathDoorHalf, bathDoorCenter + bathDoorHalf);
                    float dMax = Mathf.Max(bathDoorCenter - bathDoorHalf, bathDoorCenter + bathDoorHalf);
                    if (side > 0)
                    {
                        WallZ(bathWallX, nearWallZ, dMin, Paint.Peach);
                        WallZ(bathWallX, dMax, bathOuterZ, Paint.Peach);
                    }
                    else
                    {
                        WallZ(bathWallX, bathOuterZ, dMin, Paint.Peach);
                        WallZ(bathWallX, dMax, nearWallZ, Paint.Peach);
                    }
                    BoxCover(bathWallX, (h + 2.12f) * .5f, bathDoorCenter, inWall, h - 2.12f, bathDoorHalf * 2f, Paint.Denim);
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(bathWallX, 0f, bathDoorCenter - bathDoorHalf),
                        new Vector3(bathWallX, 1.05f, bathDoorCenter),
                        bathDoorHalf * 2f, 2.10f, -90f, -90f,
                        startsClosed: true, isGlass: false, openPrompt: "화장실 문 열기", closePrompt: "화장실 문 닫기"));
                    AddBathroomFixtures(left, bathWallX - .08f, nearWallZ, bathOuterZ - side * .08f, side);

                    if (isStartingSuite) return;

                    // Standard guest room bedroom furniture (clear of the balcony sliding window!)
                    float bedX = isWest ? left + 1.50f : right - 1.08f;
                    float bedZ = side * 6.45f;
                    // Bedroom rug
                    model.Box(bedX, .016f, bedZ - side * .45f, 2.60f, .020f, 3.10f,
                        (floor + (isWest ? 0 : 1)) % 2 == 0 ? Paint.Denim : Paint.DeepGreen, .04f);
                    // Bed frame, headboard, mattress, blanket, pillows
                    BoxCover(bedX, .24f, bedZ, 1.62f, .48f, 2.32f, Paint.Rust);
                    BoxCover(bedX, .62f, bedZ + side * 1.12f, 1.66f, .86f, .16f, Paint.Rust);
                    model.Box(bedX, .52f, bedZ, 1.54f, .16f, 2.20f, Paint.Ivory, .06f);
                    model.Box(bedX, .61f, bedZ - side * .28f, 1.50f, .08f, 1.48f,
                        side > 0 ? Paint.Denim : Paint.DeepGreen, .03f);
                    for (int p = -1; p <= 1; p += 2)
                        model.RoundedBox(bedX + p * .38f, .64f, bedZ + side * .72f, .58f, .11f, .38f, Paint.Ivory, .045f);

                    // Nightstand & lamp beside bed
                    float standX = isWest ? bedX + 1.24f : bedX - 1.24f;
                    float standZ = side * 7.12f;
                    BoxCover(standX, .28f, standZ, .56f, .56f, .54f, Paint.Rust);
                    model.Limb(new Vector3(standX, .56f, standZ), new Vector3(standX, .96f, standZ), .045f, Paint.Boots);
                    model.RoundedBox(standX, .98f, standZ, .32f, .24f, .32f, Paint.Ivory, .12f);

                    // Desk / table & wardrobe
                    if (isWest)
                    {
                        BoxCover(right - .46f, .39f, side * 5.45f, .72f, .78f, 1.38f, Paint.Rust);
                        model.Box(right - .46f, .80f, side * 5.45f, .78f, .07f, 1.46f, Paint.OchreSkin, .015f);
                        BoxCover(right - .44f, 1.02f, side * 3.15f, .68f, 2.04f, 1.24f, Paint.Rust);
                    }
                    else
                    {
                        BoxCover(left + 1.18f, .39f, side * 4.24f, 1.38f, .78f, .72f, Paint.Rust);
                        model.Box(left + 1.18f, .80f, side * 4.24f, 1.46f, .07f, .78f, Paint.OchreSkin, .015f);
                        BoxCover(right - .44f, 1.02f, side * 3.35f, .68f, 2.04f, 1.24f, Paint.Rust);
                    }

                    void AddBaseboard(float from, float to) =>
                        model.Box((from + to) * .5f, .16f, corridorZ - side * .093f, to - from, .17f, .03f,
                            Paint.Rust, .009f);
                }
            }

            void AddPlanter(float x, float z)
            {
                var planter = new Vector3(x, .23f, z);
                BoxCover(planter.x, planter.y, planter.z, .79f, .46f, .79f, Paint.Silver);
                model.Limb(planter + Vector3.up * .22f, planter + new Vector3(.18f, 1.30f, -.08f), .084f, Paint.Rust);
                model.RoundedBox(planter.x + .19f, 1.43f, planter.z - .08f, .95f, .68f, .73f, Paint.Jacket, .31f);
                model.RoundedBox(planter.x - .17f, 1.19f, planter.z + .12f, .74f, .65f, .64f, Paint.GreenSkin, .29f);
            }

            void HotelSeat(float x, float z, float backSign)
            {
                model.SoftBox(x, .27f, z, 2.16f, .54f, .91f, Paint.Rust, .09f);
                cover.Add(new Bounds(new Vector3(x, .27f, z), new Vector3(2.16f, .54f, .91f)));
                model.SoftBox(x, .70f, z + backSign * .35f, 2.16f, .64f, .26f, Paint.DeepGreen, .11f);
                cover.Add(new Bounds(new Vector3(x, .70f, z + backSign * .35f), new Vector3(2.16f, .64f, .26f)));
                for (int seat = -1; seat <= 1; seat++)
                    model.SoftBox(x + seat * .65f, .52f, z - backSign * .05f, .63f, .17f, .71f,
                        Paint.DeepGreen, .095f);
            }
        }

        internal static Mesh TowerStorey(Vector2 footprint, int floor, float stairLeft, float stairRight,
            List<Bounds> cover, List<Bounds> panes)
        {
            var model = new ModelBuilder();
            float hx = footprint.x * .5f, hz = footprint.y * .5f;
            const float h = BuildingStoryHeight;
            const float wall = BuildingWallThickness;
            const float door = ShopDoorWidth;
            bool roof = floor == 3;
            AddStoreySlab(model, cover, hx, hz, stairLeft, stairRight, floor, hasUpperFloor: !roof);
            AddStairLandingTrim(model, stairLeft, stairRight, floor);
            if (roof)
            {
                // Keep the centers of the roof edges open for rooftop bridges.
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    Box(end * (hx + 1.55f) * .5f, .46f, side * (hz - .08f), hx - 1.55f, .92f, .16f, Paint.Navy);
                    Box(side * (hx - .08f), .46f, end * (hz - .16f + 1.55f) * .5f, .16f, .92f, hz - .16f - 1.55f, Paint.Navy);
                }
                return model.Build("Tower roof");
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (hz - wall * .5f);
                float x = side * (hx - wall * .5f);
                if (floor == 0)
                {
                    if (side > 0)
                        AddStairWall(model, cover, panes, x, footprint.y, h, wall, Paint.Silver, Paint.Navy, true);
                    else AddWindowBay(model, cover, panes, x, 0f, footprint.y, BuildingWindowWidth,
                        BuildingWindowSill, BuildingWindowSill + BuildingWindowHeight, h, wall,
                        Paint.Silver, Paint.Navy, alongX: false, glazed: false);
                    float wing = hx - door * .5f;
                    Box(0f, (h + BuildingDoorHeight) * .5f, z, door, h - BuildingDoorHeight, wall, Paint.Silver);
                    Box(0f, BuildingDoorHeight + .12f, z + side * .37f, door + .42f, .18f, .78f, Paint.Navy);
                    for (int end = -1; end <= 1; end += 2)
                        AddWindowBay(model, cover, panes, z, end * (hx + door * .5f) * .5f, wing, wing - .85f,
                            .63f, 2.36f, h, wall, Paint.Silver, Paint.Navy);
                }
                else
                {
                    float frontBay = footprint.x / 4f, sideBay = footprint.y / 3f;
                    for (int bay = 0; bay < 4; bay++)
                        AddWindowBay(model, cover, panes, z, (bay - 1.5f) * frontBay, frontBay, frontBay - .66f,
                            .77f, 2.42f, h, wall, Paint.Silver, Paint.Navy);
                    if (side > 0)
                        AddStairWall(model, cover, panes, x, footprint.y, h, wall, Paint.Silver, Paint.Navy);
                    else
                    {
                        for (int bay = -1; bay <= 1; bay++)
                            AddWindowBay(model, cover, panes, x, bay * sideBay, sideBay, sideBay - .71f,
                                .77f, 2.42f, h, wall, Paint.Silver, Paint.Navy, alongX: false);
                    }
                }
                model.Box(0f, h - .07f, z, footprint.x, .14f, wall + .10f, Paint.Navy);
                model.Box(x, h - .07f, 0f, wall + .10f, .14f, footprint.y - 2f * wall - .10f, Paint.Navy);
            }

            if (floor == 0)
            {
                Box(-hx + 2.35f, .51f, -2.1f, 2.66f, 1.02f, .78f, Paint.Rust);
                model.Box(-hx + 2.35f, 1.03f, -2.1f, 2.76f, .12f, .88f, Paint.Ivory);
                float carpetHalfDepth = footprint.y * .5f - .20f;
                model.FloorPatch(-.74f, .74f, -carpetHalfDepth, carpetHalfDepth,
                    GroundFloorFinishHeight + .025f, Paint.Denim);
            }
            else if (floor == 1)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(-hx + 2.25f, .40f, side * 2.51f, 1.86f, .80f, .88f, Paint.Rust);
                    model.Box(-hx + 2.25f, .86f, side * 2.51f, 1.96f, .12f, 1.01f, Paint.Ivory);
                    model.Box(-hx + 2.54f, 1.13f, side * 2.66f, .49f, .41f, .10f, Paint.Ink, .022f);
                }
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(-hx + 1.60f, .29f, side * 2.52f, 1.00f, .58f, 2.16f, Paint.Denim);
                    Box(-hx + 1.19f, .68f, side * 2.52f, .18f, .74f, 2.16f, Paint.Navy);
                }
                Box(-hx + 3.08f, .25f, 0f, 1.20f, .50f, .88f, Paint.Rust);
            }
            return model.Build("Tower floor");

            void Box(float x, float y, float z, float width, float height, float depth, Paint color) =>
                AddBuildingBox(model, cover, new Vector3(x, y, z), new Vector3(width, height, depth), color);
        }

        private static void AddBuildingBox(ModelBuilder model, List<Bounds> cover, Vector3 center, Vector3 size, Paint paint)
        {
            model.Box(center.x, center.y, center.z, size.x, size.y, size.z, paint);
            cover.Add(new Bounds(center, size));
        }

        private static void AddStoreySlab(ModelBuilder model, List<Bounds> cover, float hx, float hz,
            float stairLeft, float stairRight, int floor, bool hasUpperFloor)
        {
            if (floor == 0)
            {
                // City terrain is continuous beneath the building. Give the floor finish its own height.
                Slab(-hx, hx, -hz, hz, GroundFloorFinishHeight);
                return;
            }
            Slab(-hx, stairLeft, -hz, hz);
            Slab(stairRight, hx, -hz, hz);
            Slab(stairLeft, stairRight, -hz, -HotelStairOpening);
            Slab(stairLeft, stairRight, HotelStairOpening, hz);
            AddBuildingBox(model, cover, new Vector3(stairLeft - .04f, .56f, 0f),
                new Vector3(.10f, 1.12f, HotelStairOpening * 2f), Paint.Denim);
            AddBuildingBox(model, cover, new Vector3(stairRight + .04f, .56f, 0f),
                new Vector3(.10f, 1.12f, HotelStairOpening * 2f), Paint.Denim);
            float landingSide = (floor & 1) == 0 ? -1f : 1f;
            float shaftWidth = stairRight - stairLeft;
            Rail((stairLeft + stairRight) * .5f, -landingSide * HotelStairOpening, shaftWidth);
            if (!hasUpperFloor)
            {
                float unusedLane = landingSide < 0f ? stairLeft + shaftWidth * .25f : stairRight - shaftWidth * .25f;
                Rail(unusedLane, landingSide * HotelStairOpening, shaftWidth * .5f);
            }

            void Slab(float left, float right, float back, float front, float top = 0f)
            {
                // Recess only the outer fascia behind the facade, never the edge of the stairwell.
                const float inset = .025f;
                if (left == -hx) left += inset;
                if (right == hx) right -= inset;
                if (back == -hz) back += inset;
                if (front == hz) front -= inset;
                AddBuildingBox(model, cover, new Vector3((left + right) * .5f, (top - .20f) * .5f, (back + front) * .5f),
                    new Vector3(right - left, top + .20f, front - back), Paint.Silver);
            }

            void Rail(float x, float z, float width) =>
                AddBuildingBox(model, cover, new Vector3(x, .56f, z), new Vector3(width, 1.12f, .10f), Paint.Denim);
        }

        private static void AddStairWall(ModelBuilder model, List<Bounds> cover, List<Bounds> panes,
            float x, float depth, float height, float thickness, Paint wall, Paint frame, bool ground = false)
        {
            // Leave the flight solid. Only the flat landings get windows.
            float half = depth * .5f;
            float clear = StairWallHalf;
            float bay = half - clear;
            float end = ground ? half : clear;
            AddBuildingBox(model, cover, new Vector3(x, height * .5f, (end - clear) * .5f),
                new Vector3(thickness, height, end + clear), wall);
            if (ground)
            {
                AddWindowBay(model, cover, panes, x, TowerWindowZ(depth), bay, BuildingWindowWidth,
                    BuildingWindowSill, BuildingWindowSill + BuildingWindowHeight, height, thickness,
                    wall, frame, alongX: false, glazed: false);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
                AddWindowBay(model, cover, panes, x, side * (half + clear) * .5f, bay, bay - .95f,
                    .85f, 2.42f, height, thickness, wall, frame, alongX: false);
        }

        private static void AddWindowBay(ModelBuilder model, List<Bounds> cover, List<Bounds> panes,
            float wallPosition, float center, float bayWidth, float openingWidth, float sill, float lintel,
            float height, float thickness, Paint wall, Paint frame, bool alongX = true, bool glazed = true)
        {
            float pier = (bayWidth - openingWidth) * .5f;
            Section(center - (openingWidth + pier) * .5f, 0f, height, pier, wall);
            Section(center + (openingWidth + pier) * .5f, 0f, height, pier, wall);
            if (sill > 0f) Section(center, 0f, sill, openingWidth, wall);
            Section(center, lintel, height, openingWidth, wall);
            if (!glazed) return;
            Section(center, sill, sill + .075f, openingWidth, frame);
            Section(center, lintel - .075f, lintel, openingWidth, frame);
            panes.Add(new Bounds(Point(center, (sill + lintel) * .5f),
                Size(openingWidth, lintel - sill - .15f, .065f)));

            Vector3 Point(float u, float y) => alongX ? new Vector3(u, y, wallPosition) : new Vector3(wallPosition, y, u);
            Vector3 Size(float w, float h, float d) => alongX ? new Vector3(w, h, d) : new Vector3(d, h, w);
            void Section(float u, float bottom, float top, float width, Paint paint) =>
                AddBuildingBox(model, cover, Point(u, (bottom + top) * .5f), Size(width, top - bottom, thickness), paint);
        }

        private static void AddStairLandingTrim(ModelBuilder model, float stairLeft, float stairRight, int floor)
        {
            int side = (floor & 1) == 0 ? -1 : 1;
            float z = side * (HotelStairOpening + .63f);
            float top = floor == 0 ? GroundFloorFinishHeight + .015f : .042f;
            model.FloorPatch(stairLeft, stairRight, z - .42f, z + .42f, top, Paint.Denim);
            model.FloorPatch(stairLeft - 1.5f, stairLeft, z - .105f, z + .105f, top, Paint.Amber);
        }

        private static void AddCarpetRunner(ModelBuilder model, float centerX, float y, float width, float depth,
            float margin, float stripe, bool alongX = false)
        {
            float halfRun = (alongX ? width : depth) * .5f;
            float halfWidth = (alongX ? depth : width) * .5f;
            float inset = halfWidth - margin;
            float inner = inset - stripe;
            // The border, stripes and center meet along their edges on one plane.
            Patch(-halfWidth, -inset, Paint.Denim);
            Patch(-inset, -inner, Paint.Amber);
            Patch(-inner, inner, Paint.Denim);
            Patch(inner, inset, Paint.Amber);
            Patch(inset, halfWidth, Paint.Denim);

            void Patch(float min, float max, Paint paint)
            {
                if (alongX) model.FloorPatch(centerX - halfRun, centerX + halfRun, min, max, y, paint);
                else model.FloorPatch(centerX + min, centerX + max, -halfRun, halfRun, y, paint);
            }
        }

        internal static Mesh BuildingGlazing()
        {
            var model = new ModelBuilder();
            model.Box(0f, 0f, 0f, 1f, 1f, 1f, Paint.Cyan);
            return model.Build("Building glazing");
        }

        internal static Mesh HotelRoof(Vector2 footprint, List<Bounds> cover)
        {
            var model = new ModelBuilder(suiteTexture: true);
            float w = footprint.x, d = footprint.y;
            model.SoftBox(0f, .04f, 0f, w + .75f, .29f, d + .75f, Paint.Navy, .075f);
            cover.Add(new Bounds(Vector3.up * .04f, new Vector3(w + .75f, .29f, d + .75f)));
            model.Box(0f, .27f, 0f, w + .28f, .17f, d + .28f, Paint.Ivory, .08f);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBuildingBox(model, cover, new Vector3(0f, .51f, side * (d * .5f - .13f)),
                    new Vector3(w, .32f, .20f), Paint.Denim);
                AddBuildingBox(model, cover, new Vector3(side * (w * .5f - .10f), .51f, 0f),
                    new Vector3(.20f, .32f, d - .46f), Paint.Denim);
            }
            float coreX = -w * .20f, coreZ = -d * .14f;
            model.SoftBox(coreX, .77f, coreZ, w * .32f, .84f, d * .27f, Paint.Steel, .07f);
            model.SoftBox(coreX, 1.21f, coreZ, w * .35f, .14f, d * .30f, Paint.Navy, .05f);
            float ventZ = coreZ + d * .135f + .027f;
            for (int grille = -1; grille <= 1; grille += 2)
            {
                float ventX = coreX + grille * .86f;
                model.Box(ventX, .78f, ventZ, 1.32f, .58f, .06f, Paint.Navy, .023f);
                for (int louver = -2; louver <= 2; louver++)
                    model.Box(ventX, .78f + louver * .085f, ventZ + .037f, 1.18f, .043f, .025f, Paint.Silver, .008f);
            }
            return model.Build("Starting house roof");
        }

        internal static Mesh HotelPoolTerrace()
        {
            var model = new ModelBuilder();
            model.Box(0f, .065f, 1.15f, 6.15f, .13f, 1.26f, Paint.Silver, .08f);
            model.Box(0f, .065f, -1.59f, 6.15f, .13f, .38f, Paint.Silver, .075f);
            model.Box(0f, .105f, -.29f, 4.47f, .045f, 2.04f, Paint.Denim, .12f);
            model.Box(.08f, .13f, -.34f, 4.16f, .017f, 1.80f, Paint.Cyan, .075f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(side * 2.70f, .065f, -.44f, .75f, .13f, 1.92f, Paint.Silver, .005f);
                model.Box(side * 2.33f, .16f, -.29f, .22f, .15f, 2.23f, Paint.Ivory, .042f);
                model.Box(0f, .16f, -.29f + side * 1.10f, 4.66f, .15f, .24f, Paint.Ivory, .04f);
                model.Box(side * 1.83f, .38f, 1.17f, .59f, .19f, .83f, Paint.Ivory, .04f, new Vector3(0f, side * 11f, 0f));
                model.Box(side * 1.83f, .51f, 1.43f, .59f, .18f, .40f, Paint.Ivory, .041f, new Vector3(27f, 0f, 0f));
                for (int stripe = -1; stripe <= 1; stripe++)
                    model.Box(side * 1.83f + stripe * .14f, .49f, 1.11f, .056f, .027f, .44f, Paint.Denim, .008f);
            }
            for (int rail = -1; rail <= 1; rail += 2)
            {
                float x = rail * .21f;
                model.Limb(new Vector3(x, .13f, -1.23f), new Vector3(x, .54f, -1.35f), .047f, Paint.Steel);
                model.Limb(new Vector3(x, .54f, -1.35f), new Vector3(x, .46f, -1.58f), .047f, Paint.Steel);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 root = new Vector3(side * 2.68f, .14f, .96f);
                Vector3 bend = root + new Vector3(side * .12f, 1.46f, -.04f);
                Vector3 top = root + new Vector3(side * .33f, 2.83f, .10f);
                model.RoundedBox(root.x, .30f, root.z, .64f, .36f, .64f, Paint.Rust, .18f);
                model.Limb(root, bend, .19f, Paint.Rust);
                model.Limb(bend, top, .14f, Paint.OchreSkin);
                for (int branch = 0; branch < 6; branch++)
                {
                    float angle = branch * Mathf.PI / 3f;
                    var spread = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 crown = top + spread * .68f + Vector3.up * .16f;
                    model.Limb(top, crown, .26f, Paint.Jacket);
                    model.Limb(crown, crown + spread * .63f - Vector3.up * .28f, .15f, Paint.GreenSkin);
                }
            }
            return model.Build("Resort pool terrace");
        }

        internal static Mesh StoreyStairs(float height)
        {
            var model = new ModelBuilder();
            const int steps = StoreySteps;
            float halfRun = HotelStairOpening;
            float tread = 2f * halfRun / steps;
            float rise = height / steps;
            // Recess the connectors below the landings and end the last tread at the slab edge.
            model.Box(0f, -.12f, -HotelStairOpening - .06f, 1.42f, .20f, .28f, Paint.Silver, .006f);
            model.Box(0f, height - .12f, HotelStairOpening + .07f, 1.42f, .20f, .26f, Paint.Silver, .006f);
            for (int step = 0; step < steps; step++)
            {
                float y = (step + 1) * rise;
                float back = -halfRun + step * tread;
                float front = -halfRun + (step + 1) * tread;
                float z = (back + front) * .5f;
                float thickness = rise + .22f;
                model.RoundedBox(0f, y - thickness * .5f, z, 1.40f, thickness, front - back, Paint.Silver, .022f);
                model.Box(0f, y + .006f, z - tread * .35f, 1.30f, .013f, .053f, Paint.Amber);
            }
            foreach (float side in new[] { -.68f, .68f })
            {
                model.Pipe(new Vector3(side, .91f, -HotelStairOpening),
                    new Vector3(side, height + .91f, HotelStairOpening), .037f, Paint.Denim);
                for (int post = 0; post <= 4; post++)
                {
                    float t = post / 4f;
                    Vector3 foot = new Vector3(side, height * t, Mathf.Lerp(-HotelStairOpening, HotelStairOpening, t));
                    model.Pipe(foot, foot + Vector3.up * .91f, .034f, Paint.Steel);
                }
            }
            return model.Build("Resort stair flight");
        }

        internal static Mesh HotelRoom(Vector2 halfSize, List<Bounds> cover)
        {
            var model = new ModelBuilder(suiteTexture: true);
            const int boardCount = 18;
            float left = -halfSize.x + .31f, right = HotelRoomSplitX - .08f;
            float near = HotelCorridorHalf + .08f, far = halfSize.y - .31f;
            float boardWidth = (right - left) / boardCount;
            model.Box((left + right) * .5f, .002f, (near + far) * .5f, right - left, .004f, far - near, Paint.Rust);
            for (int board = 0; board < boardCount; board++)
            {
                float boardLeft = left + board * boardWidth + .004f;
                float boardRight = boardLeft + boardWidth - .008f;
                float z = near;
                for (float joint = near + 1f + (board % 4) * .37f; z < far; joint += 2.15f)
                {
                    float end = Mathf.Min(joint, far);
                    if (end - z > .008f) model.FloorBoard(boardLeft, boardRight, z, end - .005f, .006f, (board & 1) != 0);
                    z = end;
                }
            }
            // Bedroom rug under the starting suite bed and entryway runner
            model.SoftBox(-5.35f, .018f, 5.75f, 4.50f, .018f, 3.85f, Paint.Denim, .12f, .008f);
            model.SoftBox(-4.20f, .018f, 2.50f, 3.20f, .018f, 1.55f, Paint.DeepGreen, .10f, .008f);
            // Curtains framing the north bedroom window (x = -7.10, z = +8.06)
            const float curtainZ = 8.04f;
            for (int fold = 0; fold < 3; fold++)
            {
                float width = .20f + (fold % 2) * .04f;
                float inset = (fold % 2) * .06f;
                for (int end = -1; end <= 1; end += 2)
                    model.SoftBox(-7.10f + end * (1.22f + fold * .13f), 1.62f, curtainZ - inset,
                        width, 1.85f, .18f, fold % 2 == 0 ? Paint.Bandage : Paint.Ivory, .075f, .043f);
            }
            model.Limb(new Vector3(-8.45f, 2.56f, curtainZ), new Vector3(-5.75f, 2.56f, curtainZ), .055f, Paint.Boots);

            // Nightstand + table lamp on the west side of the bed (bed is at -5.65, 6.20)
            Furniture(new Vector3(-7.32f, .36f, 6.95f), new Vector3(.76f, .72f, .74f), Paint.Rust);
            model.SoftBox(-7.32f, .75f, 6.95f, .84f, .09f, .80f, Paint.OchreSkin, .045f, .024f);
            AddQuakeAftermath(model);

            // Traveler luggage rack & suitcase near west bedroom wall
            Furniture(new Vector3(-7.95f, .24f, 5.75f), new Vector3(.66f, .48f, 1.18f), Paint.Boots);
            model.Box(-7.95f, .64f, 5.75f, .48f, .34f, .86f, Paint.Denim, .065f, new Vector3(0f, 8f, 0f));
            model.Box(-7.70f, .65f, 5.75f, .07f, .08f, .30f, Paint.Silver, .012f);

            // Keep the frame, glass and print together on the remaining hook.
            int picture = model.VertexCount;
            model.Box(-4.85f, 1.98f, 1.33f, .96f, .62f, .05f, Paint.Ivory, .02f);
            model.Box(-4.85f, 1.96f, 1.36f, .82f, .48f, .025f, Paint.Cyan, .015f);
            model.Box(-4.85f, 1.827f, 1.375f, .82f, .214f, .008f, Paint.Navy, .002f);
            model.Pipe(new Vector3(-4.64f, 2.03f, 1.37f), new Vector3(-4.64f, 2.03f, 1.38f), .074f, Paint.Amber);
            model.Box(-5.01f, 1.906f, 1.387f, .26f, .041f, .011f, Paint.Rust);
            model.Box(-5.03f, 2.026f, 1.38f, .012f, .225f, .008f, Paint.Ink, .002f);
            model.Box(-4.64f, 1.874f, 1.384f, .13f, .012f, .008f, Paint.Amber, .002f);
            model.Box(-4.67f, 1.831f, 1.384f, .16f, .012f, .008f, Paint.Amber, .002f);
            model.RotateFrom(picture, new Vector3(-4.85f, 2.28f, 1.33f), Quaternion.Euler(0f, 0f, -13f));
            return model.Build("Seafront hotel guest room");

            void Furniture(Vector3 center, Vector3 size, Paint paint)
            {
                model.SoftBox(center.x, center.y, center.z, size.x, size.y, size.z, paint, .065f);
                cover.Add(new Bounds(center, size));
            }
        }

        private static void AddQuakeAftermath(ModelBuilder model)
        {
            // The quake occurs during blackout. Bake the settled props into the room mesh,
            // leaving the doorway, foot collisions and pickup targets unchanged.
            int lamp = model.VertexCount;
            model.Profile(Vector3.zero, Paint.Boots, 1f, 24,
                (0f, .13f, .13f, 0f), (.012f, .14f, .14f, 0f), (.032f, .136f, .136f, 0f),
                (.052f, .08f, .08f, 0f), (.059f, .036f, .036f, 0f));
            model.Pipe(Vector3.up * .05f, Vector3.up * .40f, .024f, Paint.Steel);
            model.Pipe(Vector3.up * .085f, Vector3.up * .105f, .028f, Paint.Amber);
            model.Profile(Vector3.zero, Paint.Ivory, 1f, 28,
                (.34f, .21f, .21f, 0f), (.354f, .21f, .21f, 0f),
                (.602f, .151f, .151f, 0f), (.615f, .15f, .15f, 0f));
            model.Pipe(Vector3.up * .341f, Vector3.up * .355f, .212f, Paint.OchreSkin);
            model.Pipe(Vector3.up * .605f, Vector3.up * .616f, .152f, Paint.OchreSkin);
            model.Pipe(Vector3.up * .616f, Vector3.up * .617f, .139f, Paint.Boots);
            model.PlaceFrom(lamp, new Vector3(-7.53f, .931f, 6.67f), Quaternion.Euler(0f, -60f, -78f), 1f);

            // A sideways enamel mug, with its handle tilted up from the rug.
            int mug = model.VertexCount;
            model.Profile(Vector3.zero, Paint.Ivory, 1f, 24,
                (0f, .071f, .071f, 0f), (.012f, .084f, .084f, 0f),
                (.172f, .087f, .087f, 0f), (.18f, .086f, .086f, 0f));
            model.Pipe(Vector3.up * .153f, Vector3.up * .172f, .088f, Paint.Navy);
            model.Pipe(Vector3.up * .18f, Vector3.up * .181f, .076f, Paint.Ink);
            Vector3 previous = new(-.079f, .035f, 0f);
            for (int i = 1; i <= 10; i++)
            {
                float angle = i * Mathf.PI / 10f;
                Vector3 next = new(-.079f - .065f * Mathf.Sin(angle), .092f - .057f * Mathf.Cos(angle), 0f);
                Vector3 overlap = (next - previous).normalized * .003f;
                model.Pipe(previous - overlap, next + overlap, .013f, Paint.Ivory);
                previous = next;
            }
            model.PlaceFrom(mug, new Vector3(-3.52f, .115f, 6.76f), Quaternion.Euler(0f, 34f, -90f), 1f);

            // Two trails of holiday postcards. Respect the different wood and rug heights.
            Card(-3.48f, 6.38f, -28f, true);
            Card(-2.89f, 6.43f, 19f, false);
            Card(-3.91f, 7.06f, 37f, true);
            Card(-4.38f, 7.34f, -16f, false);
            Card(-3.74f, 4.62f, 14f, false);
            Card(-4.02f, 4.28f, -33f, true);
            Card(-3.47f, 4.10f, 31f, true);

            void Card(float x, float z, float yaw, bool photo)
            {
                int first = model.VertexCount;
                model.Box(0f, .002f, 0f, .276f, .004f, .183f, Paint.Ivory, .004f);
                if (photo)
                {
                    model.Box(0f, .005f, .008f, .25f, .002f, .143f, Paint.Cyan);
                    model.Box(0f, .007f, -.032f, .25f, .002f, .062f, Paint.Navy);
                    model.Pipe(new Vector3(.062f, .006f, .038f), new Vector3(.062f, .008f, .038f), .024f, Paint.Amber);
                }
                else
                {
                    model.Box(.09f, .005f, .048f, .049f, .002f, .054f, Paint.Rust);
                    for (int line = 0; line < 3; line++)
                        model.Box(-.038f, .005f, .026f - .028f * line, .13f, .002f, .008f, Paint.Steel, .001f);
                }
                float floor = x > -3.10f ? .005f : .028f;
                model.PlaceFrom(first, new Vector3(x, floor, z), Quaternion.Euler(0f, yaw, 0f), 1f);
            }
        }

        internal static Mesh SuiteWardrobe()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(.32f, 1.04f, 0f, .10f, 2.08f, 1.48f, Paint.Rust, .035f);
            for (int side = -1; side <= 1; side += 2)
                model.SoftBox(0f, 1.04f, side * .69f, .74f, 2.08f, .10f, Paint.Rust, .028f);
            foreach (float height in new[] { .06f, .48f, 1.63f, 2.02f })
                model.SoftBox(0f, height, 0f, .74f, .12f, 1.48f, Paint.OchreSkin, .026f);
            model.Limb(new Vector3(.10f, 1.46f, -.62f), new Vector3(.10f, 1.46f, .62f), .03f, Paint.Silver);
            model.SoftBox(.11f, 1.01f, .31f, .17f, .72f, .36f, Paint.Denim, .075f, .05f);
            model.SoftBox(0f, .58f, -.36f, .41f, .08f, .35f, Paint.Bandage, .055f, .029f);
            return model.Build("501 wardrobe carcass");
        }

        internal static Mesh SuiteWardrobeDoor()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, 1.04f, .69f, .07f, 2f, 1.38f, Paint.Rust, .026f);
            model.SoftBox(-.040f, 1.04f, .69f, .025f, 1.85f, 1.12f, Paint.OchreSkin, .035f, .036f);
            model.SoftBox(-.086f, 1.09f, 1.23f, .07f, .23f, .045f, Paint.Amber, .014f, .015f);
            return model.Build("501 wardrobe door");
        }

        internal static Mesh HotelEntryPlaque()
        {
            var model = new ModelBuilder();
            model.HotelSign("SEAVIEW RESORT", Vector3.zero, 0f, 4.02f, .042f, Paint.Navy);
            return model.Build("Seafront hotel entrance plaque");
        }

        internal static Mesh Chair()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .472f, 0f, .57f, .09f, .58f, Paint.Rust, .071f, .024f);
            model.SoftBox(0f, .52f, .012f, .535f, .073f, .549f, Paint.Denim, .090f, .031f);
            model.SoftBox(0f, .879f, -.25f, .55f, .36f, .09f, Paint.Rust, .061f, .055f);
            model.SoftBox(0f, .875f, -.194f, .475f, .284f, .071f, Paint.Denim, .056f, .05f);
            for (int x = -1; x <= 1; x += 2)
            {
                model.Limb(new Vector3(x * .245f, .024f, .242f), new Vector3(x * .205f, .465f, .196f), .073f, Paint.Rust);
                model.Limb(new Vector3(x * .244f, .024f, -.256f), new Vector3(x * .217f, 1.035f, -.254f), .073f, Paint.Rust);
            }
            return model.Build("House chair");
        }

        private static Mesh CreateFlash()
        {
            var model = new ModelBuilder();
            model.Box(0, .10f, .13f, .16f, .16f, .57f, Paint.Ivory, .047f);
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, 41));
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, -41));
            return model.Build("Muzzle burst");
        }

        private static Mesh CreateLongGun(bool compact)
        {
            var model = new ModelBuilder();
            float muzzle = compact ? .66f : 1f;
            model.Box(0, -.076f, .012f, .148f, .227f, .137f, Paint.Boots, .024f, new Vector3(17f, 0, 0));
            model.Box(0, .048f, .216f, compact ? .224f : .183f, .151f, .548f, Paint.Steel, .025f);
            model.Box(0, .099f, .206f, .183f, .074f, .523f, Paint.Silver, .022f);
            model.Barrel(0, .099f, muzzle - .43f, muzzle - .046f, .045f, Paint.Silver);
            model.Barrel(0, .099f, muzzle - .075f, muzzle, .060f, Paint.Steel);
            model.Box(0, -.123f, compact ? .28f : .189f, .127f, compact ? .296f : .222f,
                compact ? .105f : .165f, Paint.Ink, .016f, new Vector3(compact ? -5f : -16f, 0, 0));
            float stock = compact ? -.188f : -.249f;
            model.RoundedBox(0, .046f, stock, .155f, compact ? .104f : .143f, compact ? .286f : .402f,
                compact ? Paint.Navy : Paint.Rust, .042f);
            model.Box(0, .021f, stock * 1.76f, .153f, .149f, .049f, Paint.Boots, .012f);
            model.Box(0, .046f, compact ? .424f : .511f, compact ? .226f : .185f, .133f,
                compact ? .172f : .283f, compact ? Paint.Navy : Paint.Rust, .018f);
            for (int i = 0; i < 3; i++)
                model.Box(0, .064f, (compact ? .37f : .442f) + i * .058f,
                    compact ? .229f : .189f, .031f, .017f, Paint.Ink, .005f);
            if (compact)
            {
                model.RoundedBox(0, .154f, .103f, .10f, .045f, .081f, Paint.Boots, .016f);
                model.Box(0, .158f, .475f, .055f, .062f, .056f, Paint.Steel, .009f);
            }
            else
            {
                model.Box(0, .145f, .23f, .115f, .061f, .182f, Paint.Steel, .012f);
                model.Barrel(0, .207f, .079f, .352f, .049f, Paint.Boots);
                model.Barrel(0, .207f, .303f, .367f, .061f, Paint.Steel, Paint.Cyan);
                model.Box(0, .259f, .221f, .046f, .029f, .036f, Paint.Silver, .008f);
            }
            AddReceiverDetail(model, compact ? .113f : .093f, .064f, .28f);
            for (int i = 0; i < 4; i++)
                model.Box(0, .137f, .308f + i * .031f, .099f, .016f, .012f, Paint.Steel, .003f);
            return model.Build(compact ? "SMG" : "Rifle");
        }

        private static void AddReceiverDetail(ModelBuilder model, float width, float y, float z)
        {
            model.RoundedBox(width - .002f, y, z, .014f, .034f, .105f, Paint.Ink, .006f);
            model.Box(width + .006f, y - .014f, z, .007f, .005f, .093f, Paint.Silver, .002f);
            for (int side = -1; side <= 1; side += 2)
                model.Box(side * width, y - .033f, z - .082f, .012f, .022f, .029f, Paint.Steel, .004f);
        }

        private sealed class ModelBuilder
        {
            internal Clothing Worn = Clothing.Jacket | Clothing.Trousers | Clothing.Shoes;
            internal bool BareChest => (Worn & Clothing.Jacket) == 0;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<(int index, Vector3 normal)> smoothNormals = new();
            private readonly bool suiteTexture;

            public ModelBuilder(bool suiteTexture = false) => this.suiteTexture = suiteTexture;

            public int VertexCount => vertices.Count;

            private sealed class Part
            {
                public readonly Vector3[] Points, Normals;
                public readonly Vector2[] UV;
                public readonly int[] Indices;

                public Part(Mesh mesh)
                {
                    Points = mesh.vertices;
                    Normals = mesh.normals;
                    UV = mesh.uv;
                    Indices = mesh.triangles;
                }
            }

            private static readonly Dictionary<string, Part> travelerParts = new();
            private static readonly Part[] outfits = new Part[ZombieKinds];

            public void UndeadOutfit(EnemySettings.EnemyKind kind, Vector3 hip, Quaternion rotation)
            {
                if (outfits[(int)kind] == null)
                    foreach (var mesh in Resources.LoadAll<Mesh>("UndeadOutfits"))
                        outfits[(int)System.Enum.Parse<EnemySettings.EnemyKind>(mesh.name)] = new Part(mesh);
                var part = outfits[(int)kind];
                int start = VertexCount;
                // Pin the coat tails to the pelvis. Full chest rotation below the belt
                // would swing the back of a long coat through the hips on a lunge.
                foreach (var rest in part.Points)
                {
                    Vector3 point = FitUndeadTorso(rest);
                    float bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.19f, .025f, point.y));
                    vertices.Add(Vector3.Lerp(point, hip + rotation * (point - hip), bend));
                }
                uv.AddRange(part.UV);
                foreach (int index in part.Indices) triangles.Add(start + index);
                // Build recalculates normals after chest lean, attack rotation and croucher scaling.
            }

            public void TravelerPart(string name, Vector3 center, Quaternion? rotation = null)
            {
                if (!travelerParts.TryGetValue(name, out var part))
                {
                    foreach (var mesh in Resources.LoadAll<Mesh>("TravelerDetails"))
                        travelerParts[mesh.name] = new Part(mesh);
                    part = travelerParts[name];
                }
                int start = VertexCount;
                var orientation = rotation ?? Quaternion.identity;
                for (int i = 0; i < part.Points.Length; i++)
                {
                    Vector3 point = part.Points[i], normal = part.Normals[i];
                    if (name == "Hiker")
                    {
                        // Retain the heel and sole contact while shortening the toe box.
                        point.x *= .86f;
                        point.z = (point.z + .065f) * TravelerRig.BootLengthScale - .065f;
                        normal = new Vector3(normal.x / .86f, normal.y, normal.z / TravelerRig.BootLengthScale).normalized;
                    }
                    vertices.Add(center + orientation * point);
                    smoothNormals.Add((start + i, orientation * normal));
                }
                uv.AddRange(part.UV);
                foreach (int index in part.Indices) triangles.Add(start + index);
            }

            // The authored jacket, its trim and the pack share the same vertical landmarks.
            // Fit them once at mesh construction. Never resize the body per animation frame.
            public void FitJacket(int first, int end)
            {
                const float beltY = -.068f;
                for (int i = first; i < end; i++)
                {
                    Vector3 p = vertices[i];
                    // Fit lapels, pockets and straps with the jacket. Keep the neck and pack rigid.
                    float chest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.14f, .126f, p.y))
                        * Mathf.InverseLerp(.310f, .242f, p.y) * Mathf.InverseLerp(-.19f, -.13f, p.z);
                    p.x *= 1f - .13f * chest;
                    p.z *= 1f - .05f * chest;
                    // Ease the front of the jeans into the thighs without changing the seat.
                    if (p.y < -.308f && p.z > .06f)
                    {
                        float blend = Mathf.InverseLerp(-.308f, -.379f, p.y);
                        float center = Mathf.InverseLerp(.115f, 0f, Mathf.Abs(p.x));
                        p.z -= blend * Mathf.SmoothStep(0f, .017f, center);
                    }
                    p.y = p.y switch
                    {
                        <= -.37f => Mathf.Lerp(TravelerRig.CrotchY, TravelerRig.HipY, Mathf.InverseLerp(-.431f, -.37f, p.y)),
                        // Lift the hem, waistband and lower straps together, without moving either joint.
                        <= -.28f => Mathf.Lerp(TravelerRig.HipY, beltY, Mathf.InverseLerp(-.37f, -.28f, p.y)),
                        <= -.14f => Mathf.Lerp(beltY, TravelerRig.WaistY, Mathf.InverseLerp(-.28f, -.14f, p.y)),
                        <= .208f => Mathf.Lerp(TravelerRig.WaistY, TravelerRig.ShoulderY, Mathf.InverseLerp(-.14f, .208f, p.y)),
                        _ => Mathf.Lerp(TravelerRig.ShoulderY, TravelerRig.PhoneHeadPivot.y, Mathf.InverseLerp(.208f, .310f, p.y))
                    };
                    vertices[i] = p;
                }
            }

            public void FitHead(int headStart)
            {
                for (int i = headStart; i < vertices.Count; i++)
                    vertices[i] = TravelerRig.HeadPoint(vertices[i]);
            }

            public void TravelerNeckAndHead()
            {
                // Keep the shared head profile for undead variants. Round the
                // traveler's jaw under the ears and blend into a narrower neck.
                int first = VertexCount;
                const int sides = 40;
                Profile(Vector3.zero, Paint.TravelerSkin, TravelerHeadRoundness, sides, TravelerHead);
                for (int ring = 0; ring < TravelerHead.Length; ring++)
                {
                    var section = TravelerHead[ring];
                    if (section.y > .541f) break;
                    for (int edge = 0; edge < sides; edge++)
                    {
                        int index = first + ring * sides + edge;
                        Vector3 point = vertices[index];
                        float x = point.x / section.width;
                        float z = (point.z - section.forward) / section.depth;
                        if (ring is 1 or 2 or 3)
                        {
                            if (ring < 3) point.x *= .90f;
                            if (z < 0f) point.z += z * .014f;
                            vertices[index] = point;
                        }
                        float chin = Mathf.InverseLerp(.353f, .310f, point.y);
                        float t = Mathf.Clamp01((point.y - .340f) / .216f);
                        float tilt = Mathf.Lerp(FaceTilt(t), .03f, chin);
                        smoothNormals.Add((index, new Vector3(.88f * x, tilt, z).normalized));
                    }
                }
            }

            public void ShortHair()
            {
                const int sides = 56;
                const int levels = 12;
                int first = VertexCount;
                Vector2 color = PaletteSwatch(Paint.TravelerHair);
                Vector2 taperColor = PaletteSwatch(Paint.TravelerHairTaper);
                for (int level = 0; level < levels; level++)
                {
                    float climb = level / (float)(levels - 1);
                    for (int edge = 0; edge < sides; edge++)
                    {
                        float angle = edge * (2f * Mathf.PI / sides);
                        float side = Mathf.Cos(angle);
                        float front = Mathf.Sin(angle);
                        float forehead = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .92f, front));
                        float sideburn = Mathf.Clamp01(1f - Mathf.Abs(front - .30f) / .24f);
                        float back = Mathf.Max(0f, -front);
                        // Smooth continuous asymmetrical side-parted hair with gentle natural volume.
                        float partSoft = Mathf.Exp(-Mathf.Pow((side + .34f) * 3.2f, 2f)) * forehead;
                        float hairline = .481f + .051f * forehead - .041f * sideburn
                            + forehead * (.016f * side + .007f * partSoft + .004f * Mathf.Sin(angle * 7f))
                            + back * (.050f * side * side - .077f + .003f * Mathf.Sin(13f * angle));
                        float crownBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1f, climb));
                        float y = Mathf.Lerp(hairline, .619f, climb) + .002f * crownBlend;
                        float top = Mathf.Sin(climb * Mathf.PI);
                        float volume = top * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.495f, .592f, y));
                        float wave = .5f + .5f * Mathf.Cos(angle * 7f - climb * 6f + side * 1.3f);
                        float length = Mathf.Lerp(.85f, 1.32f, .5f - .5f * side);
                        y += volume * (1f - climb) * (.012f + .016f * forehead * length + .003f * wave);
                        Vector3 scalp = ScalpPoint(Mathf.Min(y, TravelerHead[^1].y), side, front);
                        float thickness = (Mathf.Lerp(.006f, .016f, climb)
                            + volume * (.010f + .014f * forehead * length + .004f * wave)
                            - .004f * partSoft * climb) * (1f - .44f * crownBlend);
                        vertices.Add(new Vector3(scalp.x + side * thickness, y, scalp.z + front * thickness));
                        float taper = (1f - forehead) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .34f, climb)));
                        uv.Add(Vector2.Lerp(color, taperColor, taper));
                        if (level == 0) continue;
                        int lower = first + (level - 1) * sides + edge;
                        int next = lower - edge + (edge + 1) % sides;
                        triangles.Add(lower);
                        triangles.Add(lower + sides);
                        triangles.Add(next + sides);
                        triangles.Add(lower);
                        triangles.Add(next + sides);
                        triangles.Add(next);
                    }
                }

                int crown = VertexCount;
                vertices.Add(new Vector3(.003f, .624f, -.012f));
                uv.Add(color);
                int last = first + (levels - 1) * sides;
                for (int edge = 0; edge < sides; edge++)
                {
                    triangles.Add(crown);
                    triangles.Add(last + (edge + 1) % sides);
                    triangles.Add(last + edge);
                }
            }

            private static Vector3 ScalpPoint(float y, float side, float front)
            {
                int ring = 1;
                while (TravelerHead[ring].y < y) ring++;
                var lower = TravelerHead[ring - 1];
                var upper = TravelerHead[ring];
                float blend = Mathf.InverseLerp(lower.y, upper.y, y);
                float width = Mathf.Lerp(lower.width, upper.width, blend);
                float depth = Mathf.Lerp(lower.depth, upper.depth, blend);
                float center = Mathf.Lerp(lower.forward, upper.forward, blend);
                return new Vector3(Mathf.Sign(side) * Mathf.Pow(Mathf.Abs(side), TravelerHeadRoundness) * width, y,
                    center + Mathf.Sign(front) * Mathf.Pow(Mathf.Abs(front), TravelerHeadRoundness) * depth);
            }

            private static Vector3 FitHairToHead(Vector3 point, int edge)
            {
                if (point.y >= TravelerHead[^1].y) return point;
                int ring = 1;
                while (point.y > TravelerHead[ring].y) ring++;
                var a = TravelerHead[ring - 1];
                var b = TravelerHead[ring];
                float blend = Mathf.InverseLerp(a.y, b.y, point.y);
                float center = Mathf.Lerp(a.forward, b.forward, blend);
                float theta = edge * (2f * Mathf.PI / ProfileSides);
                float x = Mathf.Cos(theta), z = Mathf.Sin(theta);
                float width = Mathf.Lerp(a.width, b.width, blend) + .007f;
                float depth = Mathf.Lerp(a.depth, b.depth, blend) + .007f;
                float xSign = Mathf.Sign(x), zSign = Mathf.Sign(z);
                point.x = xSign * Mathf.Max(xSign * point.x, Mathf.Pow(Mathf.Abs(x), .85f) * width);
                point.z = center + zSign * Mathf.Max(zSign * (point.z - center), Mathf.Pow(Mathf.Abs(z), .85f) * depth);
                return point;
            }

            public void Barrel(float x, float y, float rear, float front, float radius, Paint paint, Paint recess = Paint.Ink)
            {
                const int sides = 12;
                float lip = radius * .84f;
                float opening = radius * .57f;
                float bevel = Mathf.Min(.012f, (front - rear) * .24f);
                var cap = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = new(Mathf.Cos(i * 2f * Mathf.PI / sides), Mathf.Sin(i * 2f * Mathf.PI / sides), 0f);
                    Vector3 b = new(Mathf.Cos((i + 1) * 2f * Mathf.PI / sides), Mathf.Sin((i + 1) * 2f * Mathf.PI / sides), 0f);
                    Vector3 Back(Vector3 radial) => new Vector3(x, y, rear) + radial * radius;
                    Vector3 Shoulder(Vector3 radial) => new Vector3(x, y, front - bevel) + radial * radius;
                    Vector3 Rim(Vector3 radial) => new Vector3(x, y, front) + radial * lip;
                    Vector3 Hole(Vector3 radial) => new Vector3(x, y, front) + radial * opening;
                    Face(paint, Back(a), Back(b), Shoulder(b), Shoulder(a));
                    Face(paint, Shoulder(a), Shoulder(b), Rim(b), Rim(a));
                    Face(Paint.Silver, Rim(a), Rim(b), Hole(b), Hole(a));
                    cap[i] = new Vector3(x, y, front - bevel * .5f) + a * opening;
                }
                Face(recess, cap);
            }

            public void ApplyPose(Pose pose)
            {
                for (int i = 0; i < vertices.Count; i++)
                    vertices[i] = pose.position + pose.rotation * vertices[i];
                for (int i = 0; i < smoothNormals.Count; i++)
                {
                    var (index, normal) = smoothNormals[i];
                    smoothNormals[i] = (index, pose.rotation * normal);
                }
            }

            public void JacketDetail(Paint paint, float offset, params (float x, float y, float width)[] path)
            {
                const int columns = 5;
                int first = vertices.Count;
                int rowCount = 0;
                Vector2 swatch = PaletteSwatch(paint);
                for (int segment = 1; segment < path.Length; segment++)
                {
                    var start = path[segment - 1];
                    var end = path[segment];
                    int segments = Mathf.CeilToInt((end.y - start.y) / .012f);
                    for (int row = segment == 1 ? 0 : 1; row <= segments; row++)
                    {
                        float t = row / (float)segments;
                        float y = Mathf.Lerp(start.y, end.y, t);
                        float center = Mathf.Lerp(start.x, end.x, t);
                        float width = Mathf.Lerp(start.width, end.width, t);
                        int ring = 1;
                        while (ring < TravelerJacket.Length - 1 && TravelerJacket[ring].y < y) ring++;
                        var lower = TravelerJacket[ring - 1];
                        var upper = TravelerJacket[ring];
                        float height = Mathf.InverseLerp(lower.y, upper.y, y);
                        for (int column = 0; column < columns; column++)
                        {
                            float x = center + (column / (float)(columns - 1) - .5f) * width;
                            float z = Mathf.Lerp(Front(lower, x), Front(upper, x), height);
                            vertices.Add(new Vector3(x, y, z + offset));
                            uv.Add(swatch);
                            if (rowCount == 0 || column == 0) continue;
                            int a = first + (rowCount - 1) * columns + column - 1;
                            triangles.Add(a);
                            triangles.Add(a + 1);
                            triangles.Add(a + columns + 1);
                            triangles.Add(a);
                            triangles.Add(a + columns + 1);
                            triangles.Add(a + columns);
                        }
                        rowCount++;
                    }
                }

                static float Front((float y, float width, float depth, float forward) ring, float x)
                {
                    float side = Mathf.Pow(Mathf.Clamp01(Mathf.Abs(x) / ring.width), 1f / TravelerJacketRoundness);
                    return ring.forward + ring.depth * Mathf.Pow(Mathf.Sqrt(1f - side * side), TravelerJacketRoundness);
                }
            }

            public void Trim(float width, Paint paint, params Vector3[] path)
            {
                Vector3 side = Vector3.right * (width * .5f);
                for (int i = 1; i < path.Length; i++)
                    Face(paint, path[i - 1] - side, path[i - 1] + side, path[i] + side, path[i] - side);
            }

            public void FloorBoard(float left, float right, float near, float far, float y, bool reverseGrain)
            {
                int first = vertices.Count;
                vertices.Add(new Vector3(left, y, near));
                vertices.Add(new Vector3(left, y, far));
                vertices.Add(new Vector3(right, y, far));
                vertices.Add(new Vector3(right, y, near));
                float start = reverseGrain ? 1f : 0f;
                uv.Add(TexturedSwatch(Paint.OchreSkin, start, 0f));
                uv.Add(TexturedSwatch(Paint.OchreSkin, 1f - start, 0f));
                uv.Add(TexturedSwatch(Paint.OchreSkin, 1f - start, 1f));
                uv.Add(TexturedSwatch(Paint.OchreSkin, start, 1f));
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }

            private const int ProfileSides = 24;

            public void Profile(Vector3 center, Paint paint, float roundness,
                params (float y, float width, float depth, float forward)[] rings) => Profile(center, paint, roundness, ProfileSides, rings);

            public void Profile(Vector3 center, Paint paint, float roundness, int sides,
                params (float y, float width, float depth, float forward)[] rings) => Profile(center, paint, roundness, sides, false, rings);

            public void Profile(Vector3 center, Paint paint, float roundness, int sides, bool fabric,
                params (float y, float width, float depth, float forward)[] rings)
            {
                int first = vertices.Count;
                var swatch = PaletteSwatch(paint);
                for (int level = 0; level < rings.Length; level++)
                {
                    var ring = rings[level];
                    for (int edge = 0; edge < sides; edge++)
                    {
                        float angle = edge * (2f * Mathf.PI / sides);
                        float x = Mathf.Cos(angle);
                        float z = Mathf.Sin(angle);
                        float u = (x + 1f) * .5f;
                        x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), roundness) * ring.width;
                        z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), roundness) * ring.depth;
                        vertices.Add(center + new Vector3(x, ring.y, ring.forward + z));
                        uv.Add(fabric ? TexturedSwatch(paint, u, Mathf.InverseLerp(rings[0].y, rings[^1].y, ring.y)) : swatch);
                        if (level == 0) continue;
                        int a = first + (level - 1) * sides + edge;
                        int b = a - edge + (edge + 1) % sides;
                        triangles.Add(a);
                        triangles.Add(a + sides);
                        triangles.Add(b + sides);
                        triangles.Add(a);
                        triangles.Add(b + sides);
                        triangles.Add(b);
                    }
                }

                Cap(first, rings[0].y, rings[0].forward, top: false);
                Cap(first + (rings.Length - 1) * sides, rings[^1].y, rings[^1].forward, top: true);

                void Cap(int start, float y, float forward, bool top)
                {
                    int cap = vertices.Count;
                    vertices.Add(center + new Vector3(0f, y, forward));
                    uv.Add(swatch);
                    for (int edge = 0; edge < sides; edge++)
                    {
                        int a = start + edge;
                        int b = start + (edge + 1) % sides;
                        triangles.Add(cap);
                        triangles.Add(top ? b : a);
                        triangles.Add(top ? a : b);
                    }
                }
            }

            public void UndeadFacePatch(Vector3 origin, (float y, float width, float depth, float forward)[] profile,
                Paint paint, float x, float y, float width, float height, float tilt, float offset, float bulge, bool ragged = false, bool squared = false)
            {
                int sides = squared ? 8 : 16;
                int first = vertices.Count;
                Vector2 swatch = PaletteSwatch(paint);
                Vector2 rotation = new(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));
                Add(x, y, offset + bulge);
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    float px = Mathf.Cos(angle) * width;
                    float py = Mathf.Sin(angle) * height;
                    if (squared)
                    {
                        px = Mathf.Clamp(px * 1.26f, -width, width);
                        py = Mathf.Clamp(py * 1.26f, -height, height);
                    }
                    if (ragged) py *= 1f + .24f * Mathf.Sin(angle * 3f + .45f) + .13f * Mathf.Cos(angle * 5f);
                    Add(x + px * rotation.x - py * rotation.y, y + px * rotation.y + py * rotation.x, offset);
                    triangles.Add(first);
                    triangles.Add(first + side + 1);
                    triangles.Add(first + (side + 1) % sides + 1);
                }

                void Add(float px, float py, float lift)
                {
                    var ring = UndeadRing(profile, py);
                    float front = Mathf.Sqrt(1f - Mathf.Clamp01(px * px / (ring.width * ring.width)));
                    vertices.Add(origin + new Vector3(px, py, ring.forward + front * ring.depth + UndeadContour(px, py) * front + lift));
                    uv.Add(swatch);
                }
            }

            public void AppendUndeadHead(ModelBuilder head, Vector3 origin)
            {
                int first = vertices.Count;
                foreach (Vector3 vertex in head.vertices) vertices.Add(origin + vertex);
                uv.AddRange(head.uv);
                foreach (int index in head.triangles) triangles.Add(first + index);
            }

            public void UndeadSkull(Vector3 origin, Paint skin, (float y, float width, float depth, float forward)[] profile)
            {
                const int sides = 32;
                int first = vertices.Count;
                Profile(origin, skin, 1f, sides, profile);
                for (int level = 0; level < profile.Length; level++)
                {
                    for (int side = 0; side < sides; side++)
                    {
                        float front = Mathf.Max(0f, Mathf.Sin(side * (2f * Mathf.PI / sides)));
                        int i = first + level * sides + side;
                        Vector3 point = vertices[i] - origin;
                        vertices[i] += Vector3.forward * (front * UndeadContour(point.x, point.y));
                    }
                }
            }

            private static float UndeadContour(float x, float y)
            {
                float cheek = Mathf.Abs(x);
                return .017f * Shape(cheek, y, .073f, .534f, .028f, .021f)
                    + .013f * Shape(cheek, y, .047f, .589f, .042f, .019f)
                    + .011f * Shape(x, y, .001f, .553f, .017f, .045f)
                    + .021f * Shape(x, y, .003f, .518f, .018f, .015f)
                    - .025f * Shape(cheek, y, .050f, .562f, .030f, .023f)
                    - .022f * Shape(cheek, y, .080f, .489f, .027f, .030f);

                static float Shape(float x, float y, float centerX, float centerY, float width, float height)
                {
                    float dx = (x - centerX) / width, dy = (y - centerY) / height;
                    return Mathf.Exp(-(dx * dx + dy * dy));
                }
            }

            public void UndeadScalp(Vector3 origin, (float y, float width, float depth, float forward)[] profile,
                Paint paint, float back, float front, float bulk, bool hood)
            {
                const int sides = 24;
                const int levels = 7;
                int first = vertices.Count;
                float crown = profile[^1].y;
                var swatch = PaletteSwatch(paint);
                for (int level = 0; level <= levels; level++)
                {
                    float t = level / (float)levels;
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = side * (2f * Mathf.PI / sides);
                        float x = Mathf.Cos(angle);
                        float z = Mathf.Sin(angle);
                        float hairline = Mathf.Lerp(back, front, Mathf.SmoothStep(0f, 1f, .5f + .5f * z));
                        hairline += Mathf.Sin(angle * 5f) * .005f + x * .006f;
                        float y = Mathf.Lerp(Mathf.Min(hairline, crown - .008f), crown, t);
                        var ring = UndeadRing(profile, y);
                        float thickness = Mathf.Lerp(Mathf.Max(.0018f, bulk * .33f), bulk, Mathf.Sin(t * Mathf.PI * .75f));
                        float drape = hood ? Mathf.InverseLerp(.59f, .35f, y) : 0f;
                        vertices.Add(origin + new Vector3(x * (ring.width + thickness + .055f * drape), y + thickness,
                            ring.forward + z * (ring.depth + thickness) - drape * .072f));
                        uv.Add(swatch);
                        if (level == 0) continue;
                        int a = first + (level - 1) * sides + side;
                        int b = first + (level - 1) * sides + (side + 1) % sides;
                        triangles.Add(a); triangles.Add(a + sides); triangles.Add(b + sides);
                        triangles.Add(a); triangles.Add(b + sides); triangles.Add(b);
                    }
                }
                if (hood)
                {
                    // Close the rim against the skull so the hood is solid from below.
                    Vector3 Lining(Vector3 point)
                    {
                        Vector3 p = point - origin;
                        var slice = UndeadRing(profile, p.y);
                        return origin + new Vector3(p.x * .53f, p.y, slice.forward + (p.z - slice.forward) * .36f);
                    }
                    for (int i = 0; i < sides; i++)
                    {
                        Vector3 a = vertices[first + i], b = vertices[first + (i + 1) % sides];
                        Face(Paint.Boots, a, b, Lining(b), Lining(a));
                    }
                }
                int cap = vertices.Count;
                vertices.Add(origin + new Vector3(0f, crown + Mathf.Max(.008f, bulk), profile[^1].forward));
                uv.Add(swatch);
                for (int side = 0; side < sides; side++)
                {
                    triangles.Add(cap);
                    triangles.Add(first + levels * sides + (side + 1) % sides);
                    triangles.Add(first + levels * sides + side);
                }
            }

            private static (float width, float depth, float forward) UndeadRing(
                (float y, float width, float depth, float forward)[] profile, float y)
            {
                int upper = 1;
                while (upper < profile.Length - 1 && profile[upper].y < y) upper++;
                var a = profile[upper - 1];
                var b = profile[upper];
                float blend = Mathf.InverseLerp(a.y, b.y, y);
                return (Mathf.Lerp(a.width, b.width, blend), Mathf.Lerp(a.depth, b.depth, blend),
                    Mathf.Lerp(a.forward, b.forward, blend));
            }

            public void LowerProfile(float heightScale)
            {
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 point = vertices[i];
                    point.y = (point.y + 1f) * heightScale - 1f;
                    vertices[i] = point;
                }
            }

            public void PlaceFrom(int first, Vector3 origin, Quaternion rotation, float scale)
            {
                for (int i = first; i < vertices.Count; i++)
                    vertices[i] = origin + rotation * (vertices[i] * scale);
            }

            public void RotateFrom(int first, Vector3 pivot, Quaternion rotation)
            {
                for (int i = first; i < vertices.Count; i++)
                    vertices[i] = pivot + rotation * (vertices[i] - pivot);
            }

            public void ParasolCanopy()
            {
                const int sides = 12;
                Vector3 peak = Vector3.up * 2.42f;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * 2f * Mathf.PI / sides;
                    float b = (i + 1) * 2f * Mathf.PI / sides;
                    var left = new Vector3(Mathf.Cos(a) * 1.55f, 1.92f, Mathf.Sin(a) * 1.55f);
                    var right = new Vector3(Mathf.Cos(b) * 1.55f, 1.92f, Mathf.Sin(b) * 1.55f);
                    Paint color = i % 2 == 0 ? Paint.Ivory : Paint.Rust;
                    Face(color, left, peak, right);
                    Face(color, right, peak - Vector3.up * .04f, left);
                    Vector3 hem = (left + right) * .5f - Vector3.up * .14f;
                    Vector3 aEnd = left - Vector3.up * .062f, bEnd = right - Vector3.up * .062f;
                    Face(color, left, right, bEnd, hem, aEnd);
                    Face(color, right, left, aEnd, hem, bEnd);
                    if ((i & 1) == 0)
                        Limb(Vector3.up * 1.78f, Vector3.Lerp(peak - Vector3.up * .04f, left, .65f), .032f, Paint.Steel);
                }
            }

            public void Peak(Vector3 size)
            {
                const int sides = 9;
                var foot = new Vector3[sides];
                var shoulder = new Vector3[sides];
                Vector3 top = new Vector3(size.x * .12f, size.y, -size.z * .09f);
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2f * Mathf.PI / sides;
                    float radial = .39f + (i % 3) * .062f;
                    foot[i] = new Vector3(Mathf.Cos(angle) * size.x * radial, 0, Mathf.Sin(angle) * size.z * radial);
                    shoulder[i] = Vector3.Lerp(foot[i], top, .46f + (i % 3) * .13f);
                    shoulder[i].y += size.y * (i % 2 == 0 ? .09f : -.05f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Face(i % 3 == 0 ? Paint.Jacket : Paint.DeepGreen, foot[i], shoulder[i], shoulder[next], foot[next]);
                    Face(i % 3 == 0 ? Paint.Silver : Paint.Steel, shoulder[i], top, shoulder[next]);
                }
            }

            public void Arch()
            {
                const int segments = 12;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI / segments;
                    float b = (i + 1) * Mathf.PI / segments;
                    Vector3 nearOuterA = new Vector3(6.9f * Mathf.Cos(a), 3.8f + 3.8f * Mathf.Sin(a), -6f);
                    Vector3 nearOuterB = new Vector3(6.9f * Mathf.Cos(b), 3.8f + 3.8f * Mathf.Sin(b), -6f);
                    Vector3 nearInnerA = new Vector3(5.4f * Mathf.Cos(a), 3.8f + 2.75f * Mathf.Sin(a), -6f);
                    Vector3 nearInnerB = new Vector3(5.4f * Mathf.Cos(b), 3.8f + 2.75f * Mathf.Sin(b), -6f);
                    Vector3 back = Vector3.forward * 12f;
                    Paint trim = i % 2 == 0 ? Paint.Silver : Paint.Steel;
                    Face(trim, nearInnerA, nearInnerB, nearOuterB, nearOuterA);
                    Face(Paint.Steel, nearOuterA, nearOuterB, nearOuterB + back, nearOuterA + back);
                    Face(Paint.Navy, nearInnerB, nearInnerA, nearInnerA + back, nearInnerB + back);
                }
            }

            public void Pipe(Vector3 from, Vector3 to, float radius, Paint paint)
            {
                int first = vertices.Count;
                Vector3 axis = to - from;
                Profile(from, paint, 1f, 12, (0f, radius, radius, 0f), (axis.magnitude, radius, radius, 0f));
                RotateFrom(first, from, Quaternion.FromToRotation(Vector3.up, axis));
            }

            public void Limb(Vector3 from, Vector3 to, float width, Paint paint)
            {
                Vector3 offset = to - from;
                Vector3 center = (from + to) * .5f;
                Vector3 rotation = Quaternion.FromToRotation(Vector3.up, offset).eulerAngles;
                Box(center.x, center.y, center.z, width, offset.magnitude + width * .30f, width, paint, width * .19f, rotation);
            }

            public void Trousers(Vector3 hip, Vector3 knee, Vector3 ankle, int sides = 18, float scale = 1f,
                Paint fabric = Paint.Denim)
            {
                Vector3 thigh = (knee - hip).normalized;
                Vector3 calf = (ankle - knee).normalized;
                int first = vertices.Count;
                Ring(hip - thigh * .058f, thigh, .070f, .077f);
                Ring(Vector3.Lerp(hip, knee, .08f), thigh, .078f, .087f);
                Ring(Vector3.Lerp(hip, knee, .28f), thigh, sides == 18 ? .081f : .079f, .085f);
                Ring(Vector3.Lerp(hip, knee, .63f), Vector3.Lerp(thigh, calf, .16f).normalized, .072f, .074f);
                if (sides == 18)
                {
                    Ring(Vector3.Lerp(hip, knee, .77f), thigh, .074f, .076f);
                    Ring(Vector3.Lerp(hip, knee, .85f), thigh, .067f, .069f);
                }
                Ring(knee, (thigh + calf).normalized, .064f, .068f);
                if (sides == 18)
                    Ring(Vector3.Lerp(knee, ankle, .14f), Vector3.Lerp(thigh, calf, .74f).normalized, .061f, .064f);
                Ring(Vector3.Lerp(knee, ankle, .30f), Vector3.Lerp(thigh, calf, .84f).normalized, .065f, .067f);
                Ring(Vector3.Lerp(knee, ankle, .68f), calf, .057f, .059f);
                if (sides == 18)
                {
                    Ring(Vector3.Lerp(knee, ankle, .76f), calf, .060f, .062f);
                    Ring(Vector3.Lerp(knee, ankle, .81f), calf, .056f, .057f);
                    Ring(Vector3.Lerp(knee, ankle, .88f), calf, .059f, .060f);
                }
                Ring(ankle + calf * .027f, calf, .052f, .054f);

                void Ring(Vector3 center, Vector3 axis, float width, float depth)
                {
                    int startRing = (vertices.Count - first) / sides;
                    bool bare = (Worn & Clothing.Trousers) == 0 && startRing >= 3;
                    float taper = bare ? Mathf.Lerp(.94f, .79f, Mathf.InverseLerp(8, 13, startRing)) : 1f;
                    width *= scale * taper;
                    depth *= scale * taper;
                    Vector3 across = Vector3.ProjectOnPlane(Vector3.right, axis).normalized;
                    Vector3 forward = Vector3.Cross(axis, across);
                    int start = vertices.Count;
                    for (int i = 0; i < sides; i++)
                    {
                        float angle = i * (2f * Mathf.PI / sides);
                        float crease = !bare && sides == 18 && startRing >= 3 && startRing <= 11
                            ? 1f + .022f * Mathf.Sin(angle * 2f + startRing * .65f) : 1f;
                        vertices.Add(center + across * (Mathf.Cos(angle) * width * crease)
                            + forward * (Mathf.Sin(angle) * depth * crease));
                        uv.Add(bare ? PaletteSwatch(Paint.TravelerSkin) : TexturedSwatch(fabric, (Mathf.Cos(angle) + 1f) * .5f,
                            Mathf.InverseLerp(-.95f, -.28f, center.y)));
                        if (start == first) continue;
                        int a = start - sides + i;
                        int b = start - sides + (i + 1) % sides;
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(a + sides);
                        triangles.Add(b);
                        triangles.Add(b + sides);
                        triangles.Add(a + sides);
                    }
                }
            }

            public void RoundedBox(float x, float y, float z, float width, float height, float depth, Paint paint, float radius)
            {
                const int sides = 16;
                float w = width * .5f, h = height * .5f, d = depth * .5f;
                radius = Mathf.Min(radius, Mathf.Min(w, d) * .98f);
                float bevel = Mathf.Min(radius * .45f, h * .6f);
                int first = vertices.Count;
                var swatch = PaletteSwatch(paint);
                float[] levels = { -h, -h + bevel, h - bevel, h };
                var bottom = new Vector3[sides];
                var top = new Vector3[sides];
                for (int ring = 0; ring < levels.Length; ring++)
                {
                    float r = ring == 0 || ring == 3 ? radius - bevel : radius;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float centerX = corner < 2 ? w - radius : radius - w;
                        float centerZ = corner == 1 || corner == 2 ? d - radius : radius - d;
                        for (int step = 0; step < 4; step++)
                        {
                            float angle = (corner * 90f - 90f + step * 30f) * Mathf.Deg2Rad;
                            var point = new Vector3(x + centerX + Mathf.Cos(angle) * r, y + levels[ring], z + centerZ + Mathf.Sin(angle) * r);
                            vertices.Add(point);
                            uv.Add(swatch);
                            int edge = corner * 4 + step;
                            if (ring == 0) bottom[edge] = point;
                            if (ring == 3) top[sides - 1 - edge] = point;
                            if (ring == 0) continue;
                            int a = first + (ring - 1) * sides + edge;
                            int b = first + (ring - 1) * sides + (edge + 1) % sides;
                            triangles.Add(a);
                            triangles.Add(a + sides);
                            triangles.Add(b + sides);
                            triangles.Add(a);
                            triangles.Add(b + sides);
                            triangles.Add(b);
                        }
                    }
                }
                Face(paint, bottom);
                Face(paint, top);
            }

            public void SoftBox(float x, float y, float z, float width, float height, float depth, Paint paint,
                float edgeRadius, float verticalRadius = 0f)
            {
                int count = suiteTexture ? 6 : 4;
                Vector3 center = new(x, y, z);
                Vector3 half = new(width * .5f, height * .5f, depth * .5f);
                Vector3 radius = new(Mathf.Min(edgeRadius, half.x * .95f),
                    Mathf.Min(verticalRadius > 0f ? verticalRadius : edgeRadius, half.y * .95f),
                    Mathf.Min(edgeRadius, half.z * .95f));
                Vector3 inner = half - radius;
                Vector2 swatch = PaletteSwatch(paint);

                AddSide(Vector3.forward, Vector3.right, Vector3.up);
                AddSide(Vector3.back, Vector3.left, Vector3.up);
                AddSide(Vector3.right, Vector3.back, Vector3.up);
                AddSide(Vector3.left, Vector3.forward, Vector3.up);
                AddSide(Vector3.up, Vector3.right, Vector3.back);
                AddSide(Vector3.down, Vector3.right, Vector3.forward);

                void AddSide(Vector3 side, Vector3 across, Vector3 up)
                {
                    float halfU = Extent(half, across), halfV = Extent(half, up);
                    float radiusU = Extent(radius, across), radiusV = Extent(radius, up);
                    Vector3 origin = side * Extent(half, side);
                    int first = vertices.Count;
                    for (int row = 0; row < count; row++)
                    for (int column = 0; column < count; column++)
                    {
                        float u = EdgeSample(column, halfU, radiusU);
                        float v = EdgeSample(row, halfV, radiusV);
                        Vector3 point = origin + across * u + up * v;
                        Vector3 core = new(Mathf.Clamp(point.x, -inner.x, inner.x), Mathf.Clamp(point.y, -inner.y, inner.y),
                            Mathf.Clamp(point.z, -inner.z, inner.z));
                        Vector3 offset = point - core;
                        Vector3 radial = new Vector3(offset.x / radius.x, offset.y / radius.y, offset.z / radius.z).normalized;
                        Vector3 normal = new Vector3(radial.x / radius.x, radial.y / radius.y, radial.z / radius.z).normalized;
                        smoothNormals.Add((vertices.Count, normal));
                        vertices.Add(center + core + Vector3.Scale(radial, radius));
                        uv.Add(suiteTexture
                            ? swatch + new Vector2(.38f * u / (16f * halfU), .38f * v / halfV) : swatch);
                        if (row == 0 || column == 0) continue;
                        int a = first + (row - 1) * count + column - 1;
                        triangles.Add(a);
                        triangles.Add(a + 1);
                        triangles.Add(a + count + 1);
                        triangles.Add(a);
                        triangles.Add(a + count + 1);
                        triangles.Add(a + count);
                    }
                }

                static float Extent(Vector3 size, Vector3 axis) => Mathf.Abs(Vector3.Dot(size, axis));
                float EdgeSample(int index, float half, float r)
                {
                    int sample = count == 6 ? index : index switch { 1 => 2, 2 => 3, 3 => 5, _ => 0 };
                    return sample switch
                    {
                        0 => -half,
                        1 => -half + r * .5f,
                        2 => -half + r,
                        3 => half - r,
                        4 => half - r * .5f,
                        _ => half
                    };
                }
            }

            public void Box(float x, float y, float z, float width, float height, float depth,
                Paint paint, float bevel = .005f, Vector3 rotation = default)
            {
                float w = width / 2, h = height / 2, d = depth / 2;
                var center = new Vector3(x, y, z);
                var orientation = Quaternion.Euler(rotation);
                Vector2[] corners = {
                    new Vector2(-w + bevel, -d), new Vector2(w - bevel, -d),
                    new Vector2(w, -d + bevel), new Vector2(w, d - bevel),
                    new Vector2(w - bevel, d), new Vector2(-w + bevel, d),
                    new Vector2(-w, d - bevel), new Vector2(-w, -d + bevel)
                };
                var top = new Vector3[8];
                var bottom = new Vector3[8];
                for (int i = 0; i < corners.Length; i++)
                {
                    top[i] = center + orientation * new Vector3(corners[i].x, h, corners[i].y);
                    bottom[i] = center + orientation * new Vector3(corners[i].x, -h, corners[i].y);
                }
                for (int i = 0; i < corners.Length; i++)
                {
                    int next = (i + 1) % corners.Length;
                    Face(paint, bottom[i], top[i], top[next], bottom[next]);
                }
                System.Array.Reverse(top);
                Face(paint, top);
                Face(paint, bottom);
            }

            public void Trail(Vector3 a, Vector3 b, Vector3 width)
            {
                if (Vector3.Cross(width, b-a).y < 0) width = -width;
                Face(Paint.OchreSkin, a-width, a+width, b+width, b-width);
            }

            public void Leaf(Vector3 stem, Vector3 peak, Vector3 tip, Vector3 spread, Paint paint)
            {
                Vector3 a = peak + spread - Vector3.up * .2f;
                Vector3 b = peak - spread - Vector3.up * .2f;
                Face(paint, stem, a, tip, b);
                Face(paint, stem, b, tip, a);
            }

            public void FloorPatch(float left, float right, float back, float front, float y, Paint paint) =>
                Face(paint, new Vector3(left, y, back), new Vector3(left, y, front),
                    new Vector3(right, y, front), new Vector3(right, y, back));

            public void BrokenWall(Vector3 baseCenter, float width, float height, float depth, float yaw, Paint paint, int seed)
            {
                const int spans = 12;
                var random = new System.Random(seed);
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                Vector3 Point(float x, float y, float z) => baseCenter + rotation * new Vector3(x, y, z);
                float halfDepth = depth * .5f;
                float[] edgeHeights = { .90f, .75f, .34f, .26f, .63f, .71f, .38f, .24f, .55f, .72f, .51f, .25f, .66f };
                var left = Section(0);
                Face(Paint.Steel, left);
                for (int span = 1; span <= spans; span++)
                {
                    var right = Section(span);
                    for (int edge = 0; edge < right.Length; edge++)
                    {
                        int next = (edge + 1) % right.Length;
                        Paint surface = edge == 0 || edge >= 5 ? paint
                            : edge == 3 || (span + edge) % 5 == 0 ? Paint.Steel : Paint.Silver;
                        Face(surface, left[edge], right[edge], right[next], left[next]);
                    }
                    if (span == 3 || span == 8)
                    {
                        Vector3 root = Vector3.Lerp(right[2], right[3], .4f) - Vector3.up * .10f;
                        Vector3 bend = root + rotation * new Vector3(.09f, .24f, .11f);
                        Limb(root, bend, .038f, Paint.Rust);
                        Limb(bend, bend + rotation * new Vector3(.15f, -.046f, .13f), .032f, Paint.Boots);
                    }
                    left = right;
                }
                System.Array.Reverse(left);
                Face(Paint.Steel, left);

                Vector3[] Section(int span)
                {
                    float x = width * (span / (float)spans - .5f);
                    if (span > 0 && span < spans) x += width / spans * ((float)random.NextDouble() - .5f) * .48f;
                    float top = height * (edgeHeights[span] + (float)random.NextDouble() * .09f);
                    float chip = Mathf.Min(height * .10f, depth * .45f);
                    return new Vector3[]
                    {
                        Point(x, 0f, halfDepth), Point(x, top - chip * .35f, halfDepth),
                        Point(x, top, halfDepth * .51f), Point(x, top - chip, -halfDepth * .08f),
                        Point(x, top + chip * .28f, -halfDepth * .70f),
                        Point(x, top - chip * .48f, -halfDepth), Point(x, 0f, -halfDepth)
                    };
                }
            }

            public void GlassEdge(Vector2 origin, Vector2 along, Vector2 inward, params (float offset, float reach)[] profile)
            {
                const float halfThickness = .013f;
                bool reverse = along.x * inward.y < along.y * inward.x;
                Vector3 Point(Vector2 point) => new(point.x, point.y, halfThickness);
                Vector3 depth = Vector3.back * (2f * halfThickness);
                for (int i = 1; i < profile.Length; i++)
                {
                    Vector2 a = origin + along * profile[i - 1].offset;
                    Vector2 b = origin + along * profile[i].offset;
                    Vector3 rootA = Point(a), rootB = Point(b);
                    Vector3 edgeA = Point(a + inward * profile[i - 1].reach);
                    Vector3 edgeB = Point(b + inward * profile[i].reach);
                    if (reverse)
                    {
                        (rootA, rootB) = (rootB, rootA);
                        (edgeA, edgeB) = (edgeB, edgeA);
                    }
                    Face(i % 3 == 0 ? Paint.Steel : Paint.Cyan, rootA, rootB, edgeB, edgeA);
                    Face(Paint.Cyan, rootB + depth, rootA + depth, edgeA + depth, edgeB + depth);
                    Face(Paint.Ivory, edgeA, edgeB, edgeB + depth, edgeA + depth);
                }
            }

            public void BrokenSlab(Vector3 center, Vector3 size, Vector3 euler, Paint paint, int seed)
            {
                const int edges = 8;
                var random = new System.Random(seed);
                Quaternion rotation = Quaternion.Euler(euler);
                Vector3 Point(float x, float y, float z) => center + rotation * new Vector3(x, y, z);
                float halfDepth = size.z * .5f;
                var front = new Vector3[edges];
                var back = new Vector3[edges];
                for (int edge = 0; edge < edges; edge++)
                {
                    float angle = (edge + (float)random.NextDouble() * .43f) * 2f * Mathf.PI / edges;
                    float scale = (edge & 1) == 0 ? .51f : .35f + (float)random.NextDouble() * .13f;
                    float x = Mathf.Cos(angle) * size.x * scale;
                    float y = Mathf.Sin(angle) * size.y * scale;
                    front[edge] = Point(x, y, halfDepth);
                    back[edge] = Point(x, y, -halfDepth);
                }
                Vector3 frontCenter = Point(0f, 0f, halfDepth);
                Vector3 backCenter = Point(0f, 0f, -halfDepth);
                for (int edge = 0; edge < edges; edge++)
                {
                    int next = (edge + 1) % edges;
                    Face(paint, frontCenter, front[edge], front[next]);
                    Face(paint, backCenter, back[next], back[edge]);
                    Face(edge % 3 == 0 ? Paint.Boots : Paint.Silver, front[edge], back[edge], back[next], front[next]);
                }
            }

            public void ScatterRubble(Vector3 center, Vector2 area, int count, int seed, Paint wall)
            {
                var random = new System.Random(seed);
                for (int piece = 0; piece < count; piece++)
                {
                    float width = .22f + (float)random.NextDouble() * .75f;
                    float depth = width * .35f;
                    float x = ((float)random.NextDouble() * 2f - 1f) * area.x;
                    float z = ((float)random.NextDouble() * 2f - 1f) * area.y;
                    float yaw = (float)random.NextDouble() * 360f;
                    BrokenSlab(center + new Vector3(x, depth * .46f, z), new Vector3(width, width * .77f, depth),
                        new Vector3(68f + (float)random.NextDouble() * 22f, yaw, 0f),
                        piece % 3 == 0 ? wall : Paint.Steel, seed + piece * 13);
                }
            }

            public void WreckBody(Paint paint, bool van)
            {
                Vector3[] previous = null;
                Section(-1.96f, .72f, .34f, van ? .84f : .71f, 0f);
                Section(-1.83f, .84f, .28f, .82f, 0f);
                Arch(-1.25f);
                Section(-.33f, .88f, .28f, .85f, -.055f);
                Section(.36f, .88f, .28f, .86f, 0f);
                Arch(1.25f);
                Section(1.69f, .84f, .29f, .81f, -.095f, van ? .09f : .14f);
                Section(1.91f, .75f, .35f, .71f, -.11f);
                Face(paint, previous);

                void Arch(float axle)
                {
                    const float radius = .37f;
                    const int steps = 16;
                    for (int step = 0; step <= steps; step++)
                    {
                        float angle = step * Mathf.PI / steps;
                        float z = axle - radius * Mathf.Cos(angle);
                        float sill = .33f + radius * Mathf.Sin(angle);
                        Section(z, .91f, sill, .85f, 0f);
                    }
                }

                void Section(float z, float width, float sill, float belt, float dent, float crown = .025f)
                {
                    var section = new Vector3[]
                    {
                        new(-width + .08f, sill, z), new(width - .08f, sill, z),
                        new(width + dent, sill + .045f, z), new(width + dent, belt - .048f, z),
                        new(width + dent - .082f, belt + dent * .18f, z), new(0f, belt + crown, z),
                        new(-width + .082f, belt, z), new(-width, belt - .048f, z), new(-width, sill + .045f, z)
                    };
                    if (previous == null)
                    {
                        var back = (Vector3[])section.Clone();
                        System.Array.Reverse(back);
                        Face(paint, back);
                    }
                    else
                    {
                        for (int edge = 0; edge < section.Length; edge++)
                        {
                            int next = (edge + 1) % section.Length;
                            Face(edge == 0 ? Paint.Boots : paint, previous[edge], previous[next], section[next], section[edge]);
                        }
                    }
                    previous = section;
                }
            }

            public void WreckCabin(Paint paint, bool van, bool overturned)
            {
                float front = van ? 1.15f : .91f;
                float rear = van ? -1.77f : -1.53f;
                float roofFront = van ? .73f : .37f;
                float roofRear = van ? -1.63f : -1.02f;
                float roofHeight = van ? 1.56f : 1.28f;
                float roofHalfWidth = van ? .70f : .62f;
                Vector3 lowLeftFront = new(-.80f, .837f, front);
                Vector3 lowRightFront = new(.80f, .837f, front);
                Vector3 lowLeftBack = new(-.80f, .82f, rear);
                Vector3 lowRightBack = new(.80f, .82f, rear);
                Vector3 topLeftFront = new(-roofHalfWidth, roofHeight, roofFront);
                Vector3 topRightFront = new(roofHalfWidth, roofHeight - .06f, roofFront - .10f);
                Vector3 topLeftBack = new(-roofHalfWidth, roofHeight, roofRear);
                Vector3 topRightBack = new(roofHalfWidth, roofHeight - .018f, roofRear);

                Face(paint, topLeftFront, topLeftBack, topRightBack, topRightFront);
                Vector3 roofCrown = Vector3.up * .055f;
                Vector3 roofCenter = (topLeftFront + topRightFront + topRightBack + topLeftBack) * .25f;
                Vector3 Crown(Vector3 corner) => Vector3.Lerp(corner, roofCenter, .12f) + roofCrown;
                Face(paint, topLeftFront, topRightFront, Crown(topRightFront), Crown(topLeftFront));
                Face(paint, topRightFront, topRightBack, Crown(topRightBack), Crown(topRightFront));
                Face(paint, topRightBack, topLeftBack, Crown(topLeftBack), Crown(topRightBack));
                Face(paint, topLeftBack, topLeftFront, Crown(topLeftFront), Crown(topLeftBack));
                Face(paint, Crown(topLeftFront), Crown(topRightFront), Crown(topRightBack), Crown(topLeftBack));

                Pane(lowRightFront, lowLeftFront, topLeftFront, topRightFront, broken: true);
                Pane(lowLeftBack, lowRightBack, topRightBack, topLeftBack, broken: overturned);
                Side(lowLeftFront, lowLeftBack, topLeftBack, topLeftFront, broken: overturned);
                Side(lowRightBack, lowRightFront, topRightFront, topRightBack, broken: true);
                RoundedBox(-.35f, .93f, roofFront - .28f, .40f, .25f, .28f, Paint.Boots, .065f);
                RoundedBox(.36f, .93f, roofFront - .28f, .40f, .25f, .28f, Paint.Boots, .065f);

                void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool broken)
                {
                    Vector3 sill = Vector3.Lerp(a, b, .53f);
                    Vector3 roof = Vector3.Lerp(d, c, .53f);
                    Pane(a, sill, roof, d, broken);
                    Pane(sill, b, c, roof, broken: false);
                }

                void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool broken)
                {
                    Vector3 center = (a + b + c + d) * .25f;
                    Vector3 innerA = Vector3.Lerp(a, center, .16f);
                    Vector3 innerB = Vector3.Lerp(b, center, .16f);
                    Vector3 innerC = Vector3.Lerp(c, center, .16f);
                    Vector3 innerD = Vector3.Lerp(d, center, .16f);
                    Panel(paint, a, b, innerB, innerA);
                    Panel(paint, b, c, innerC, innerB);
                    Panel(paint, c, d, innerD, innerC);
                    Panel(paint, d, a, innerA, innerD);
                    if (!broken)
                    {
                        Vector3 left = Vector3.Lerp(innerA, innerD, .79f);
                        Vector3 right = Vector3.Lerp(innerB, innerC, .66f);
                        Panel(Paint.Navy, innerA, innerB, right, left);
                        Panel(Paint.Steel, left, right, innerC, innerD);
                        return;
                    }

                    Vector3 split = Vector3.Lerp(innerA, innerB, .51f);
                    Vector3 tip = Vector3.Lerp(innerA, innerD, .62f);
                    Panel(Paint.Steel, innerA, split, Vector3.Lerp(split, tip, .54f), tip);
                    Panel(Paint.Cyan, innerC, innerD, Vector3.Lerp(innerD, innerA, .32f));
                    Panel(Paint.Navy, innerB, innerC, Vector3.Lerp(innerB, center, .31f));
                }

                void Panel(Paint color, params Vector3[] corners)
                {
                    Face(color, corners);
                    System.Array.Reverse(corners);
                    Face(color, corners);
                }
            }

            public void WreckWheel(int side, float z, bool missing)
            {
                if (!missing)
                    for (int lug = 0; lug < 5; lug++)
                    {
                        float angle = lug * Mathf.PI * .4f;
                        Box(side * .972f, .33f + .09f * Mathf.Sin(angle), z + .09f * Mathf.Cos(angle),
                            .029f, .033f, .033f, Paint.Boots, .008f);
                    }
                const int segments = 24;
                var profile = missing
                    ? new (float x, float radius)[] { (.52f, .13f), (.80f, .13f), (.84f, .10f) }
                    : new (float x, float radius)[] { (.68f, .26f), (.72f, .30f), (.89f, .31f),
                        (.96f, .28f), (.98f, .23f), (.98f, .16f), (.95f, .12f), (.97f, .068f) };
                Vector3 Point(int ring, int segment)
                {
                    float angle = segment * (2f * Mathf.PI / segments);
                    var (x, radius) = profile[ring];
                    return new Vector3(side * x, .33f + Mathf.Sin(angle) * radius, z + Mathf.Cos(angle) * radius);
                }

                for (int edge = 0; edge < segments; edge++)
                {
                    for (int ring = 0; ring < profile.Length - 1; ring++)
                    {
                        Paint color = missing ? Paint.Rust : ring < 4 ? Paint.Ink
                            : ring == 4 || ring == 6 ? Paint.Silver : Paint.Steel;
                        WheelFace(color, Point(ring, edge), Point(ring, edge + 1),
                            Point(ring + 1, edge + 1), Point(ring + 1, edge));
                    }

                    int last = profile.Length - 1;
                    WheelFace(Paint.Steel, Point(last, edge), Point(last, edge + 1), new Vector3(side * profile[last].x, .33f, z));
                    WheelFace(Paint.Boots, Point(0, edge + 1), Point(0, edge), new Vector3(side * profile[0].x, .33f, z));
                }

                void WheelFace(Paint paint, params Vector3[] corners)
                {
                    if (side > 0) System.Array.Reverse(corners);
                    Face(paint, corners);
                }
            }

            public void SettleOnGround()
            {
                float bottom = float.PositiveInfinity;
                foreach (Vector3 vertex in vertices) bottom = Mathf.Min(bottom, vertex.y);
                for (int i = 0; i < vertices.Count; i++) vertices[i] -= Vector3.up * bottom;
            }

            public void HotelSign(string text, Vector3 center, float yaw, float width, float cell, Paint backing)
            {
                int first = VertexCount;
                Box(center.x, center.y, center.z, width, 7f * cell + .11f, .047f, backing, .016f);
                // From the plate's +Z face, the viewer's right points along local -X.
                float left = center.x + (text.Length * 6 - 1) * cell * .5f;
                for (int letter = 0; letter < text.Length; letter++)
                {
                    int[] pattern = text[letter] switch
                    {
                        '0' => new[] { 14, 17, 19, 21, 25, 17, 14 },
                        '1' => new[] { 4, 12, 4, 4, 4, 4, 14 },
                        '2' => new[] { 14, 17, 1, 2, 4, 8, 31 },
                        '3' => new[] { 30, 1, 1, 14, 1, 1, 30 },
                        '4' => new[] { 2, 6, 10, 18, 31, 2, 2 },
                        '5' => new[] { 31, 16, 16, 30, 1, 1, 30 },
                        'A' => new[] { 14, 17, 17, 31, 17, 17, 17 },
                        'B' => new[] { 30, 17, 17, 30, 17, 17, 30 },
                        'C' => new[] { 15, 16, 16, 16, 16, 16, 15 },
                        'E' => new[] { 31, 16, 16, 30, 16, 16, 31 },
                        'F' => new[] { 31, 16, 16, 30, 16, 16, 16 },
                        'H' => new[] { 17, 17, 17, 31, 17, 17, 17 },
                        'I' => new[] { 14, 4, 4, 4, 4, 4, 14 },
                        'K' => new[] { 17, 18, 20, 24, 20, 18, 17 },
                        'L' => new[] { 16, 16, 16, 16, 16, 16, 31 },
                        'M' => new[] { 17, 27, 21, 21, 17, 17, 17 },
                        'N' => new[] { 17, 25, 21, 19, 17, 17, 17 },
                        'O' => new[] { 14, 17, 17, 17, 17, 17, 14 },
                        'P' => new[] { 30, 17, 17, 30, 16, 16, 16 },
                        'R' => new[] { 30, 17, 17, 30, 20, 18, 17 },
                        'S' => new[] { 15, 16, 16, 14, 1, 1, 30 },
                        'T' => new[] { 31, 4, 4, 4, 4, 4, 4 },
                        'U' => new[] { 17, 17, 17, 17, 17, 17, 14 },
                        'V' => new[] { 17, 17, 17, 17, 17, 10, 4 },
                        'W' => new[] { 17, 17, 17, 21, 21, 27, 17 },
                        'X' => new[] { 17, 17, 10, 4, 10, 17, 17 },
                        'Y' => new[] { 17, 17, 10, 4, 4, 4, 4 },
                        _ => System.Array.Empty<int>()
                    };
                    for (int row = 0; row < pattern.Length; row++)
                    for (int column = 0; column < 5; column++)
                    {
                        if ((pattern[row] & (16 >> column)) == 0) continue;
                        PlaqueLetterCell(left - (letter * 6 + column + 1) * cell,
                            center.y + (2.5f - row) * cell, center.z + .029f, cell);
                    }
                }
                if (yaw != 0f) RotateFrom(first, center, Quaternion.Euler(0f, yaw, 0f));
            }

            private void PlaqueLetterCell(float x, float y, float surface, float size)
            {
                Face(Paint.Ivory, new Vector3(x, y, surface), new Vector3(x + size, y, surface),
                    new Vector3(x + size, y + size, surface), new Vector3(x, y + size, surface));
            }

            private void Face(Paint paint, params Vector3[] polygon)
            {
                int first = vertices.Count;
                var swatch = PaletteSwatch(paint);
                foreach (Vector3 vertex in polygon)
                {
                    vertices.Add(vertex);
                    uv.Add(swatch);
                }
                for (int i = 1; i < polygon.Length - 1; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + i);
                    triangles.Add(first + i + 1);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                if (smoothNormals.Count > 0)
                {
                    Vector3[] normals = mesh.normals;
                    foreach (var (index, normal) in smoothNormals) normals[index] = normal;
                    mesh.normals = normals;
                }
                return mesh;
            }
        }
    }
}

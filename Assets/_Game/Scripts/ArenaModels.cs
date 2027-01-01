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
            TravelerSkin, TravelerHair, TravelerHairTaper = 21, ArmorPlate = 22
        }

        private static Vector2 PaletteSwatch(Paint paint)
        {
            if (paint == Paint.ArmorPlate) return new Vector2(.5f, .125f);
            int index = (int)paint;
            return new Vector2(((index % 16) + .5f) / 16f, index < 16 ? .5f : .125f);
        }

        private static Vector2 TexturedSwatch(Paint paint, float u, float v) =>
            paint == Paint.ArmorPlate
                ? new Vector2((6.25f + 3.5f * u) / 16f, .035f + .18f * v)
                : PaletteSwatch(paint) + new Vector2((u - .5f) * .75f / 16f, (v - .5f) * .31f);

        private const int ZombieKinds = (int)EnemySettings.EnemyKind.Lunger + 1;
        internal const int WalkSamples = 24;
        private const int WalkFrames = WalkSamples;
        // Generate the half-steps from the same continuous curves, including the hand socket.
        // Never interpolate unrelated mouth or garment triangles.
        private static readonly Mesh[,] halfSteps = new Mesh[ZombieKinds * 2, WalkFrames];
        private static readonly Mesh[,] halfStrikes = new Mesh[ZombieKinds, AttackFrames - 1];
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
        private static readonly Mesh[,] walkMeshes = new Mesh[ZombieKinds * 2, WalkFrames];
        private static readonly Mesh[] zombieFlinch = new Mesh[ZombieKinds];
        private static readonly Mesh[] zombieIdle = new Mesh[ZombieKinds];
        private static readonly ModelBuilder[,] undeadHeadGeometry = new ModelBuilder[ZombieKinds, 4];
        private const int AttackFrames = 17;
        internal const int StrikeSamples = (AttackFrames - 1) * 2 + 1;
        private static readonly (Mesh mesh, float wristY)[,] zombieAttack = new (Mesh, float)[ZombieKinds, AttackFrames];
        private const int GrabFrames = 11;
        private static readonly Mesh[,] zombieGrab = new Mesh[ZombieKinds, GrabFrames];
        private const int HitFrames = 6;
        private const int SitFrames = 16;
        private const int BedFrames = 8;
        internal const float CrouchTorsoPitch = 22f;
        internal static readonly Vector3 CrouchTorsoOffset = new(0f, -.24f, .04f);
        internal enum CoverPose { Standing, Wall, Crouch, Kneel, Prone }

        // The torso mesh, face and arm sockets must all use the same sampled pose.
        internal static (float pitch, Vector3 offset) CoverTorso(CoverPose pose) => pose switch
        {
            CoverPose.Wall => (-7f, new Vector3(0f, -.16f, -.08f)),
            CoverPose.Crouch => (CrouchTorsoPitch, CrouchTorsoOffset),
            CoverPose.Kneel => (68f, new Vector3(0f, -.43f, .01f)),
            CoverPose.Prone => (82f, TravelerRig.ProneOffset),
            _ => (0f, Vector3.zero)
        };
        internal const float HitDuration = .24f;
        private static readonly Dictionary<Mesh,Vector3> Collars = new();
        private static readonly Dictionary<Mesh, Vector3> HealthAnchors = new();
        internal static bool TryHealthAnchor(Mesh mesh, out Vector3 anchor) => HealthAnchors.TryGetValue(mesh, out anchor);
        internal static Vector3 Collar(Mesh mesh) => Collars.TryGetValue(mesh,out var p) ? p : Vector3.zero;
        private static readonly Mesh[,,] directionalHits = new Mesh[ZombieKinds,HitFrames,4];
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
            if (material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"))
            {
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetTexture("_MetallicGlossMap", null);
                material.SetFloat("_Metallic", 0f);
            }
            if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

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
            private Mesh idle, air, seated, lying, crouch, wallCover, kneel, prone;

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
            internal Mesh Kneel => kneel != null ? kneel : kneel = CreateSurvivorKneel(clothing, wearPack);
            internal bool WearsPack => wearPack;
            internal Mesh Prone => prone != null ? prone : prone = CreateSurvivorProne(clothing, wearPack);
            private readonly Mesh[] crawl = new Mesh[27];

            internal Mesh Crawl(float stride, int lateral)
            {
                int step = Mathf.RoundToInt(stride * 4f);
                if (step == 0) return Prone;
                int index = (lateral + 1) * 9 + step + 4;
                return crawl[index] != null ? crawl[index] :
                    crawl[index] = CreateSurvivorProne(clothing, wearPack, step * .25f, lateral);
            }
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

        internal static float HeldScale(WeaponSettings.WeaponModel weapon) => weapon switch
        {
            WeaponSettings.WeaponModel.Fists => 1f,
            WeaponSettings.WeaponModel.Club => .90f,
            WeaponSettings.WeaponModel.Pistol => .62f,
            WeaponSettings.WeaponModel.Smg => .74f,
            _ => .78f
        };

        internal static Vector3 WeaponGrip(WeaponSettings.WeaponModel weapon, bool support)
        {
            if (!support) return weapon == WeaponSettings.WeaponModel.Club
                ? new Vector3(.052f, -.085f, .012f) : new Vector3(.056f, -.105f, .01f);
            float length = weapon switch
            {
                WeaponSettings.WeaponModel.Club => .277f,
                WeaponSettings.WeaponModel.Shotgun => .36f,
                WeaponSettings.WeaponModel.Smg => .33f,
                WeaponSettings.WeaponModel.Rifle => .43f,
                _ => .07f
            };
            return new Vector3(weapon == WeaponSettings.WeaponModel.Club ? .018f : -.056f, -.090f, length);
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
                // First-person hands retain their size while their grip follows the smaller weapon.
                hand *= HeldScale(weapon);
                Vector3 wrist = Vector3.Lerp(hand, elbow, .18f);
                model.Limb(elbow, wrist, .132f, Paint.Jacket);
                model.Limb(Vector3.Lerp(wrist, elbow, .21f), wrist, .139f, Paint.DeepGreen);
                model.RoundedBox(hand.x, hand.y, hand.z, .117f, .127f, .192f, Paint.TravelerSkin, .045f);
                model.Box(hand.x - Mathf.Sign(hand.x) * .038f, hand.y + .046f, hand.z + .035f,
                    .057f, .058f, .109f, Paint.TravelerSkin, .018f, new Vector3(0, yaw, 0));
            }
        }

        public static Mesh ZombiePose(EnemySettings.EnemyKind kind, float distance, ref float phase, bool pursuing = false, bool near = false)
        {
            if (distance > 0f) return WalkPose(kind, distance, ref phase, pursuing, near);
            int slot = (int)kind;
            return zombieIdle[slot] != null ? zombieIdle[slot] : zombieIdle[slot] = CreateZombie(kind, out _);
        }

        private static readonly Mesh[,] weaponStrikes = new Mesh[ZombieKinds, 2 * AttackFrames - 1];

        public static Mesh ZombieAttackPose(EnemySettings.EnemyKind kind, float progress, bool near = false, bool armed = false)
        {
            if (armed)
            {
                // An armed walker must not share its shoulder and wrist poses with an unarmed walker.
                const int last = StrikeSamples - 1;
                int frame = Mathf.RoundToInt(Mathf.Clamp01(progress) * last);
                return weaponStrikes[(int)kind, frame] ??= BuildStrike(kind, (float)frame / last, true).mesh;
            }
            if (near)
            {
                const int ticks = StrikeSamples - 1;
                int tick = Mathf.RoundToInt(Mathf.Clamp01(progress) * ticks);
                if ((tick & 1) != 0)
                    return halfStrikes[(int)kind, tick / 2] ??= BuildStrike(kind, (float)tick / ticks).mesh;
            }
            return AttackPose(kind, progress).mesh;
        }

        // Use the wind-up boundary even if a long frame skips the instant of impact.
        internal static float StrikeWristY(EnemySettings.EnemyKind kind) => AttackPose(kind, .5f).wristY;

        private static (Mesh mesh, float wristY) AttackPose(EnemySettings.EnemyKind kind, float progress)
        {
            int frame = Mathf.Clamp(Mathf.RoundToInt(progress * (AttackFrames - 1)), 0, AttackFrames - 1);
            int slot = (int)kind;
            if (zombieAttack[slot, frame].mesh != null) return zombieAttack[slot, frame];

            return zombieAttack[slot, frame] = BuildStrike(kind, frame / (float)(AttackFrames - 1));
        }

        private static (Mesh mesh, float wristY) BuildStrike(EnemySettings.EnemyKind kind, float phase, bool armed = false)
        {
            float raised = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .375f, phase))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.375f, .55f, phase)));
            float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.375f, .5f, phase))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 1f, phase)));
            var mesh = CreateZombie(kind, out float wristY, raised: raised, reach: reach, attackPhase: phase, armed: armed);
            mesh.name += " (attack)";
            return (mesh, wristY);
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

        internal static Mesh ZombieHitPose(EnemySettings.EnemyKind kind, float age, int direction = -1)
        {
            var flinch = zombieFlinch[(int)kind] ??= CreateZombie(kind, out _, hurt: true);
            return HitPose((int)kind, flinch, age, out _,direction);
        }

        private static Mesh HitPose(int index, Mesh idle, float age, out Quaternion tilt, int direction = -1)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(age / HitDuration * HitFrames), 0, HitFrames - 1);
            // Attachments need the same discrete pose even when the mesh is cached.
            float t = frame / (HitFrames - 1f);
            float recoil = Mathf.SmoothStep(1f, 0f, t);
            if (index < ZombieKinds)
                recoil = Mathf.SmoothStep(1f, 0f, t / .72f) - .16f * Mathf.Sin(Mathf.PI * t);
            Vector3 hip = index >= ZombieKinds ? TravelerRig.Pivot : Vector3.down * .36f;
            tilt = Quaternion.Euler(-20f * recoil, index >= ZombieKinds ? 0f : 13f * recoil, 9f * recoil);
            if (direction >= 0)
            {
                if (directionalHits[index,frame,direction] != null) return directionalHits[index,frame,direction];
                float side=direction==0 ? -1f : 1f;
                tilt = Quaternion.Euler((direction==2 ? -31f : direction==3 ? 12f : -13f)*recoil,
                    side*18f*recoil,side*(direction<2 ? 21f : 5f)*recoil);
            }
            else if (hitPoses[index, frame] != null) return hitPoses[index, frame];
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
            if (Collars.TryGetValue(idle, out Vector3 collar))
                Collars[mesh] = hip + tilt * (collar - hip);
            if (HealthAnchors.TryGetValue(idle, out Vector3 anchor))
                HealthAnchors[mesh] = hip + tilt * (anchor - hip);
            if (ClubGrips.TryGetValue(idle, out Vector3 grip))
                ClubGrips[mesh] = Vector3.Lerp(grip, hip + tilt * (grip - hip), Mathf.InverseLerp(-.42f, .08f, grip.y));
            mesh.vertices = points;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            if (direction>=0) return directionalHits[index,frame,direction]=mesh;
            return hitPoses[index, frame] = mesh;
        }

        private static Mesh WalkPose(EnemySettings.EnemyKind kind, float distance, ref float phase, bool pursuing, bool near = false)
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
            int samples = near ? WalkFrames * 2 : WalkFrames;
            int sample = Mathf.RoundToInt(phase * samples) % samples;
            int frame = near ? sample / 2 : sample;
            int slot = (int)kind + (pursuing ? ZombieKinds : 0);
            bool half = near && (sample & 1) != 0;
            var cache = half ? halfSteps : walkMeshes;
            var mesh = cache[slot, frame];
            if (mesh != null) return mesh;

            float gaitPhase = (frame + (half ? .5f : 0f)) / WalkFrames;
            mesh = CreateZombie(kind, out _, gaitPhase: gaitPhase, cycle: cycle, pursuing: pursuing);
            mesh.name += " (walk)";
            cache[slot, frame] = mesh;
            return mesh;
        }

        // Evaluate the same broad surface on both sides of the moving skin seam.
        internal static Vector3 ShoulderNormal(Vector3 p)
        {
            float outward = Mathf.InverseLerp(.118f, .233f, Mathf.Abs(p.x));
            float slope = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.19f, .364f, p.y));
            return new Vector3(Mathf.Sign(p.x) * (.13f + .93f * outward),
                slope * (.98f - .49f * outward), (p.z - .002f) * 10f).normalized;
        }

        private static void AddTravelerTorso(ModelBuilder model, bool wearPack)
        {
            if (model.BareChest)
                model.Profile(Vector3.zero, Paint.TravelerSkin, 1f, 48,
                    (-.274f, .148f, .106f, 0f), (-.245f, .155f, .113f, 0f),
                    (-.185f, .150f, .111f, .001f), (-.148f, .146f, .107f, .003f), (-.092f, .151f, .108f, .004f), (-.054f, .158f, .109f, .004f),
                    (.055f, .186f, .120f, .009f), (.122f, .198f, .125f, .011f),
                    (.176f, .206f, .119f, .004f), (.211f, .205f, .110f, .001f),
                    (.241f, .182f, .097f, -.004f), (.264f, .130f, .084f, -.005f),
                    (.284f, .077f, .063f, -.005f), VisualTrial.Forms
                        ? (.289f, .043f, .041f, -.006f) : (.289f, .052f, .054f, -.006f));
            else
                model.Profile(Vector3.zero, Paint.Jacket, TravelerJacketRoundness, 32, true, TravelerJacket);
            int torsoEnd = model.VertexCount;
            // The neckline tapers into the jacket surface. Leave skin between the lapels and jaw.
            model.Profile(Vector3.zero, Paint.TravelerSkin, 1f, 24,
                (.253f, .076f, .068f, -.007f), (.281f, .058f, .057f, -.006f),
                VisualTrial.Forms ? (.306f, .040f, .039f, -.005f) : (.306f, .047f, .047f, -.005f),
                VisualTrial.Forms ? (.320f, .036f, .037f, -.005f) : (.320f, .046f, .046f, -.005f));
            // Smooth waist & hips (wide enough to fully enclose both thigh sockets without seam gaps).
            int seatStart = model.VertexCount;
            model.Profile(Vector3.zero, Paint.Denim, .95f, 24, true,
                (-.420f, .066f, .047f, 0f), (-.405f, .138f, .082f, .008f),
                (-.379f, .160f, .093f, .005f), (-.352f, .167f, .105f, .002f), (-.308f, .164f, .113f, .002f),
                (-.258f, .154f, .110f, .002f));
            int seatEnd = model.VertexCount;
            if ((model.Worn & Clothing.Trousers) == 0)
            {
                // Round both edges of the elastic where the waist narrows.
                model.Profile(Vector3.zero, Paint.Denim, .95f, 24, true,
                    (-.278f, .158f, .115f, 0f), (-.275f, .161f, .118f, 0f),
                    (-.253f, .162f, .119f, 0f), (-.249f, .157f, .115f, 0f));
            }
            else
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
                // Twin keepers and a looped zip tab sit on the outside of the front pocket.
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * .089f;
                    model.RoundedBox(x, .079f, -.362f, .009f, .027f, .009f, Paint.Silver, .003f);
                    model.RoundedBox(x, .079f, -.365f, .031f, .008f, .008f, Paint.Steel, .003f);
                    model.Cord(.0035f, Paint.Bandage, new Vector3(side * .099f, -.034f, -.362f),
                        new Vector3(side * .078f, -.100f, -.362f), new Vector3(side * .043f, -.115f, -.359f));
                }
                model.Cord(.005f, Paint.Steel, new Vector3(.060f, -.017f, -.378f),
                    new Vector3(.046f, -.046f, -.383f), new Vector3(.058f, -.055f, -.384f),
                    new Vector3(.070f, -.022f, -.381f));
                model.RoundedBox(.056f, -.055f, -.385f, .022f, .011f, .008f, Paint.Amber, .004f);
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
                model.Cord(.004f, Paint.Peach, new Vector3(side * .123f, .446f, .011f),
                    new Vector3(side * .127f, .462f, .003f), new Vector3(side * .123f, .475f, .011f),
                    new Vector3(side * .121f, .470f, .020f));
                model.Profile(new Vector3(side * .121f, .457f, .024f), Paint.Peach, 1f, 10,
                    (-.020f, .003f, .003f, 0f), (0f, .007f, .006f, 0f), (.019f, .004f, .003f, 0f));
            }
            model.FitJacket(0, headStart);
            if ((model.Worn & Clothing.Trousers) == 0) model.BlendShorts(seatStart, seatEnd);
            if (VisualTrial.Forms && model.BareChest) model.BlendShoulders(torsoEnd);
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
                model.Cord(.032f, Paint.Boots, new Vector3(side * .123f, .257f, .062f),
                    new Vector3(side * .122f, .281f, .015f), new Vector3(side * .123f, .273f, -.065f),
                    new Vector3(side * .130f, .224f, -.137f), new Vector3(side * .142f, .073f, -.205f));
                model.JacketDetail(Paint.Steel, .009f, (side * .117f, .078f, .036f), (side * .119f, .099f, .036f));
                model.JacketDetail(Paint.Boots, .011f, (side * .117f, .082f, .024f), (side * .119f, .095f, .024f));
                model.JacketDetail(Paint.Steel, .0035f, (side * .131f, .115f, .008f),
                    (side * .137f, .207f, .008f), (side * .129f, .239f, .008f));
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
                    var knee = Vector3.Lerp(new Vector3(x, TravelerRig.KneeY, .045f), new Vector3(x, -.408f, .393f), sitBlend);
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
            var (pitch, tuckOffset) = CoverTorso(CoverPose.Wall);
            Quaternion pressBack = Quaternion.Euler(pitch, 0f, 0f);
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

        private static Mesh CreateSurvivorKneel(Clothing clothing, bool wearPack)
        {
            var (pitch, offset) = CoverTorso(CoverPose.Kneel);
            var model = new ModelBuilder { Worn = clothing };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .125f;
                var hip = TravelerRig.RestHip + offset + Vector3.right * x;
                var knee = new Vector3(x, -.915f, .17f);
                var ankle = new Vector3(x, -.804f, -.206f);
                model.Trousers(hip, knee, ankle);
                var boot = Quaternion.Euler(79f, 0f, 0f);
                AddTravelerBoot(model, ankle + boot * new Vector3(0f, -.031f, .065f), boot);
            }
            return CombinePose(TravelerTorso(clothing, wearPack), model.Build("Kneeling legs"),
                TravelerRig.Pivot, offset, Quaternion.Euler(pitch, 0f, 0f), "Traveler (kneeling)");
        }

        private static Mesh CreateSurvivorProne(Clothing clothing, bool wearPack, float stride = 0f, int lateral = 0)
        {
            Mesh source = TravelerTorso(clothing, wearPack);
            Vector3 hipPivot = TravelerRig.Pivot;
            var (pitch, proneOffset) = CoverTorso(CoverPose.Prone);
            Quaternion faceDown = Quaternion.Euler(pitch, 0f, 0f);
            var model = new ModelBuilder { Worn = clothing };
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .125f;
                var hip = new Vector3(x, -.80f, -.04f);
                if (side < 0) model.RoundedBox(0f, -.79f, -.03f, .34f, .18f, .25f, Paint.Denim, .075f);
                float draw = Mathf.Max(0f, stride * side);
                var knee = new Vector3(x + side * draw * .225f, -.84f, -.39f + draw * .115f);
                var ankle = new Vector3(x + side * draw * .095f, -.86f + .044f * draw, -.74f + draw * .15f);
                // Reach with the leading leg, then draw the trailing boot under the hip.
                if (lateral != 0)
                {
                    bool leading = lateral == side;
                    knee.x = x + lateral * draw * (leading ? .245f : .055f);
                    ankle.x = x + lateral * draw * (leading ? .20f : .075f);
                    ankle.y += draw * .025f;
                    knee.z -= draw * .05f;
                }
                model.Trousers(hip, knee, ankle);
                float turn = lateral == 0 ? side * 16f : lateral * 24f;
                AddTravelerBoot(model, ankle + new Vector3(0f, .01f, -.10f), Quaternion.Euler(0f, 180f - turn * draw, 0f));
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
                Vector3 joint = new(spread * .0207f, .036f - .0027f * spread * spread,
                    .004f + .0014f * spread * spread);
                int first = model.VertexCount;
                TravelerDigit(model, joint + Vector3.up * (length * .38f), length,
                    .0096f - finger * .00047f, .0097f, grasp ? (VisualTrial.Motion ? .030f + finger * .003f : .034f) : .023f + finger * .0025f);
                model.RotateFrom(first, joint, Quaternion.Euler(grasp ? (VisualTrial.Motion ? (finger == 0 ? 35f : 48f + finger * 7.8f) : 60f + finger * 4f) : 14f + finger * 4.5f, 0f, grasp ? -spread * 1.45f : -spread * 2.3f));
            }
            Vector3 thumb = new(-.027f, -.005f, .015f);
            int thumbStart = model.VertexCount;
            TravelerDigit(model, thumb + Vector3.up * .018f, .062f, .0125f, .0135f, grasp ? .024f : .017f);
            model.RotateFrom(thumbStart, thumb, grasp ? (VisualTrial.Motion ? Quaternion.Euler(52f, 17f, -15f) : Quaternion.Euler(50f, 0f, -12f)) : Quaternion.Euler(21f, 9f, 41f));
            return model.Build(grasp ? "Traveler grasp" : "Traveler hand");
        }

        // Hand and phone grip must use the same ring order for the vertex blend in TravelerArms.
        private static void TravelerDigit(ModelBuilder model, Vector3 center, float length, float radius, float depth,
            float curl = .009f)
        {
            model.Profile(center, Paint.TravelerSkin, 1f, 8,
                (-length * .50f, radius * .84f, depth * .80f, -.003f),
                (-length * .31f, radius, depth, -.003f),
                (-length * .125f, radius * .87f, depth * .86f, -.002f),
                (-length * .035f, radius * 1.045f, depth * 1.06f, -.001f),
                (length * .06f, radius, depth * .97f, curl * .095f),
                (length * .29f, radius * .86f, depth * .86f, curl * .43f),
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
                model.RotateFrom(digit, joint, Quaternion.Euler(claw ? 18f + finger * 4f : 8f + finger * 2f, 0f, -spread * (claw ? 5.5f : 3.5f)));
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

        internal static Vector2 SkinUv(float u, float v) => VisualTrial.Surfaces
            ? new Vector2((.125f + .75f * u) / 16f, .035f + .18f * v)
            : PaletteSwatch(Paint.TravelerSkin);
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

        private static readonly Mesh[] SpeakingFaces = new Mesh[2];

        internal static Mesh SpeechFace(int opening)
        {
            if (opening == 0) return TravelerFaceShell;
            int slot = Mathf.Clamp(opening, 1, 2) - 1;
            if (SpeakingFaces[slot]) return SpeakingFaces[slot];
            Mesh face = Object.Instantiate(TravelerFaceShell);
            var p = face.vertices;
            var uv = face.uv;
            for (int i = 0; i < p.Length; i++)
            {
                float x = Mathf.Abs(uv[i].x - .5f);
                float y = uv[i].y;
                float weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.39f, .20f, y))
                    * Mathf.Clamp01(y * 11f) * Mathf.Clamp01(1f - x * 3.4f);
                p[i] += new Vector3(0, -.0028f, .0011f) * ((slot + 1) * weight);
            }
            face.vertices = p;
            face.RecalculateBounds();
            return SpeakingFaces[slot] = face;
        }

        // Use the same jaw taper on both surfaces. The undead profiles share the source rings.
        private static float JawWidth(float y) => VisualTrial.Forms
            ? 1f - .09f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.446f, .342f, y))
            : 1f;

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
                float width = Mathf.Lerp(lower.width * JawWidth(lower.y), upper.width * JawWidth(upper.y), blend);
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
                        + new Vector3(nx, ny, 0f) * ((VisualTrial.Forms ? .55f : .37f) * edge)).normalized;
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
                float plane = VisualTrial.Anatomy ? .0028f * Falloff((x-.041f)/.019f, (y-.455f)/.012f)
                    + .0022f * Falloff(x/.015f, (y-.407f)/.006f) : 0;
                if (VisualTrial.Forms)
                {
                    // Shape the eye socket by raising its rim, keeping the expression above the skull.
                    float rim = .0032f * Falloff((x - .041f) / .029f, (y - .493f) / .009f);
                    float cheekbone = .0042f * Falloff((x - .065f) / .027f, (y - .453f) / .018f);
                    float lipLine = .0023f * Falloff(x / .020f, (y - .395f) / .004f);
                    float lowerLip = .0027f * Falloff(x / .019f, (y - .388f) / .006f);
                    return 1.35f * bridge + 1.51f * tip + 1.38f * wing + .81f * cheek + .88f * cheekbone
                        + brow + rim + .55f * lid + 1.13f * lips - lipLine + lowerLip + 1.96f * chin + plane;
                }
                return bridge + tip + wing + cheek + brow + lid + lips + chin + plane;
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

        private static readonly Dictionary<int, Texture2D> Looks = new();

        internal static Texture2D TravelerLook(FaceExpression expression, int gaze)
        {
            int key = (int)expression * 8 + gaze;
            if (!Looks.TryGetValue(key, out var texture) || texture == null)
                Looks[key] = texture = CreateTravelerFaceTexture(expression, gaze);
            return texture;
        }

        private static Texture2D CreateTravelerFaceTexture(FaceExpression expression, int gaze = 0)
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
                    if (VisualTrial.Anatomy && !worker)
                    {
                        float pores = Mathf.PerlinNoise(u*93f,v*93f);
                        float grit = Mathf.PerlinNoise(u*17f+3f,v*12f)*.22f;
                        float cheek = SoftEllipse(u,v,.24f,.435f,.11f,.075f);
                        c = Color.Lerp(c,skinShadow,(.13f*pores+grit+.38f*cheek)*borderFade);
                        if (VisualTrial.Surfaces)
                        {
                            float side = Mathf.Abs(dx);
                            float warmth = SoftEllipse(side, v, .201f, .462f, .159f, .119f);
                            float philtrum = SoftEllipse(side, v, .017f, .337f, .008f, .033f);
                            c = Color.Lerp(c, skinLight, .41f * philtrum);
                            c = Color.Lerp(c, upperLip, .26f * SoftEllipse(side, v, .072f, .511f, .036f, .093f));
                            float jaw = 1f - SStep(.12f, .28f, v - side * .38f);
                            float beard = .12f + .18f * Mathf.InverseLerp(.58f, .85f, pores);
                            c = Color.Lerp(c, upperLip, borderFade * warmth * (.24f + grit));
                            c = Color.Lerp(c, brow, borderFade * jaw * beard);
                            c = Color.Lerp(c, skinShadow, .43f * SoftEllipse(side, v, .158f, .561f, .102f, .035f));
                            c = Color.Lerp(c, mouthDark, .25f * SoftEllipse(side, v, .039f, .407f, .016f, .01f));
                        }
                        float mark = SoftEllipse(u,v+(u-.21f)*.55f,.21f,.45f,.048f,.005f);
                        c = Color.Lerp(c,upperLip,mark*.71f);
                        c = Color.Lerp(c,skinLight,.78f*SoftEllipse(u,v,.77f,.79f,.009f,.027f));
                    }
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
                    if (VisualTrial.Anatomy && !worker)
                    {
                        float sockets = SoftEllipse(su,v,.66f,.587f,.086f,.021f);
                        c = Color.Lerp(c, skinShadow, sockets * .32f);
                        c = Color.Lerp(c, skinLight, .21f * SoftEllipse(su,v,.714f,.552f,.079f,.026f));
                        browArch += gaze == 5 ? (dx > 0 ? .022f : .008f) : gaze == 3 ? -.012f : 0;
                    }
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
                                float irisR = surprised ? .038f : .046f;
                                float shift = gaze == 1 ? -.024f : gaze == 2 ? .024f : 0f;
                                float idx = su - (eyeCx - .007f + shift * Mathf.Sign(dx));
                                float idy = v - (.647f + (surprised ? .009f : .006f) - (gaze == 3 ? .014f : 0f));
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
                    if (surprised || yawning || gaze == 4 || gaze == 5)
                    {
                        float mx = dx / (worker ? .123f : yawning ? .087f : .098f);
                        float my = (v - (yawning ? .254f : .275f)) / (worker ? .067f : yawning ? .093f : gaze == 4 ? .023f : gaze == 5 ? .053f : worker ? .040f : .056f);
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
                        float mouthW = .126f;
                        float mx = dx / mouthW;
                        if (Mathf.Abs(mx) < 1.15f)
                        {
                            float curve = mx * mx * (sleeping ? .008f : -.005f);
                            float cupid = .0055f * Mathf.Cos(Mathf.Clamp(mx * 3.1f, -Mathf.PI, Mathf.PI)) * (1f - Mathf.Abs(mx));
                            float lipCenterY = .274f + curve + (sleeping ? 0f : .009f * mx * mx + .004f * mx);
                            c = Color.Lerp(c, upperLip, .49f * SoftEllipse(Mathf.Abs(mx), v, .91f, lipCenterY, .13f, .012f));
                            float upperTop = lipCenterY + .018f * (1f - mx * mx) + cupid;
                            float lowerBot = lipCenterY - .022f * (1f - mx * mx * .85f);
                            float inUpper = SStep(.005f, -.004f, v - upperTop) * SStep(-.004f, .004f, v - lipCenterY)
                                * SStep(1.04f, .82f, Mathf.Abs(mx));
                            float inLower = SStep(.004f, -.004f, v - lipCenterY) * SStep(-.005f, .005f, v - lowerBot)
                                * SStep(1.00f, .76f, Mathf.Abs(mx));
                            c = Color.Lerp(c, upperLip, inUpper * .91f);
                            c = Color.Lerp(c, lowerLip, inLower * .82f);
                            float lipShine = SoftEllipse(u, v, .5f, .263f, .040f, .008f);
                            c = Color.Lerp(c, skinLight, lipShine * .32f * inLower);
                            float lineD = Mathf.Abs(v - lipCenterY) / .0068f;
                            float lineMask = (1f - SStep(.2f, 1.1f, lineD)) * SStep(1.02f, .78f, Mathf.Abs(mx));
                            c = Color.Lerp(c, mouthDark, lineMask * .86f);
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }
            bool mipmaps = VisualTrial.Surfaces && !worker;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipmaps)
            {
                name = worker ? "Dock worker face" : surprised ? "Traveler face (surprised)" : "Traveler face",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            tex.SetPixels(pixels);
            tex.Apply(mipmaps, true);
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
        internal const float ShopDoorWidth = 1.52f;
        internal const float BuildingDoorHeight = 2.10f;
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
            if (VisualTrial.Hardware)
            {
                // Cut faces on the sill, clear of the pane and vault opening.
                foreach (int side in new[] { -1, 1 })
                {
                    float front = side > 0 ? .089f : -BuildingWallThickness - .089f;
                    for (int i = 0; i < 3; i++)
                    {
                        float x = side * (halfWidth - .041f - i * .073f);
                        model.Box(x, -halfHeight - .051f - i * .009f, front,
                            .042f + i * .01f, .006f, .004f, i == 1 ? Paint.Rust : Paint.Steel, .001f);
                    }
                }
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

        internal static Mesh BuildingDoor(float width, float height = BuildingDoorHeight)
        {
            var model = new ModelBuilder();
            // The left jamb is the door's pivot.
            model.Box(width * .5f, height * .5f, 0f, width - .035f, height - .04f, .10f, Paint.Rust, .02f);
            model.Box(width * .5f, 1.54f, 0f, width - .27f, .67f, .116f, Paint.Boots, .012f);
            model.Box(width * .5f, 1.54f, 0f, width - .32f, .62f, .124f, Paint.Navy, .012f);
            model.RoundedBox(width * .5f, .177f, 0f, width - .12f, .23f, .114f, Paint.Steel, .014f);
            model.RoundedBox(width - .15f, .98f, 0f, .086f, .198f, .128f, Paint.Boots, .016f);
            model.RoundedBox(width - .15f, 1.02f, 0f, .048f, .048f, .174f, Paint.Amber, .02f);
            for (int side = -1; side <= 1; side += 2)
                model.RoundedBox(width - .214f, 1.02f, side * .083f, .17f, .036f, .024f, Paint.Amber, .012f);
            if (VisualTrial.Hardware || VisualTrial.Stage >= 2)
            {
                for (int hinge = 0; hinge < 3; hinge++)
                    model.RoundedBox(.044f, .32f + hinge * .75f, .054f, .048f, .16f, .026f, Paint.Steel, .011f);
                model.RoundedBox(width - .146f, .98f, .067f, .064f, .167f, .008f, Paint.Silver, .004f);
            }
            if (VisualTrial.Hardware)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    model.RoundedBox(width-.242f, 1.032f, side*.094f, .085f,.008f,.005f,Paint.Silver,.002f);
                    for (int i = 0; i < 4; i++)
                        model.Box(width * (.26f + .128f*i), .16f + .027f*Mathf.Sin(i*3.6f), side*.058f,
                            .07f+i*.014f, .006f, .003f, Paint.Silver,.001f, new Vector3(0,0,7-i*4));
                }
            }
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
            float grip = -width * .5f + .16f;
            for (int side = -1; side <= 1; side += 2)
            {
                model.RoundedBox(grip, 1.08f, side * .095f, .042f, .32f, .04f, Paint.Amber, .016f);
                model.Box(grip, 1.08f + side * .13f, 0f, .04f, .04f, .19f, Paint.Steel);
            }
            return model.Build("Balcony sliding window frame");
        }

        internal static Mesh SlidingBalconyGlass(float width, float height)
        {
            var model = new ModelBuilder();
            model.Box(0f, height * .5f, 0f, width - .15f, height - .15f, .038f, Paint.Cyan);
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

        internal static Mesh SnackBar()
        {
            var model = new ModelBuilder();
            model.SoftBox(0f, .044f, 0f, .224f, .088f, .112f, Paint.Amber, .023f);
            model.SoftBox(0f, .046f, 0f, .105f, .090f, .117f, Paint.Ivory, .017f);
            model.SoftBox(0f, .047f, 0f, .069f, .094f, .120f, Paint.Rust, .017f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                model.SoftBox(sign * .117f, .044f, 0f, .036f, .023f, .106f, Paint.Amber, .008f);
                for (int fold = -2; fold <= 2; fold++)
                    model.SoftBox(sign * .126f, .044f, fold * .02f, .024f, .027f, .011f, Paint.OchreSkin, .004f);
            }
            for (int grain = -1; grain <= 1; grain++)
                model.SoftBox(grain * .009f, .095f, grain * .021f, .024f, .008f, .012f, Paint.Amber, .004f);
            return model.Build("Wrapped cereal bar");
        }

        internal static Mesh WaterBottle()
        {
            var model = new ModelBuilder();
            void Band(Paint paint, float bottom, float top, float radius)
            {
                model.Profile(Vector3.zero, paint, 1f, 24,
                    (bottom, radius, radius, 0f), (top, radius, radius, 0f));
            }
            model.Profile(Vector3.zero, Paint.Cyan, 1f, 24,
                (0f, .043f, .043f, 0f), (.009f, .054f, .054f, 0f),
                (.023f, .055f, .055f, 0f), (.03f, .05f, .05f, 0f),
                (.039f, .054f, .054f, 0f), (.057f, .054f, .054f, 0f),
                (.063f, .05f, .05f, 0f), (.07f, .054f, .054f, 0f),
                (.19f, .054f, .054f, 0f), (.197f, .05f, .05f, 0f),
                (.205f, .054f, .054f, 0f), (.222f, .053f, .053f, 0f),
                (.237f, .047f, .047f, 0f), (.26f, .026f, .026f, 0f),
                (.27f, .021f, .021f, 0f), (.287f, .021f, .021f, 0f));
            Band(Paint.Ivory, .088f, .178f, .055f);
            Band(Paint.Navy, .099f, .113f, .056f);
            Band(Paint.Cyan, .144f, .166f, .056f);
            Band(Paint.Silver, .271f, .28f, .026f);
            Band(Paint.Navy, .284f, .309f, .025f);
            return model.Build("Water bottle");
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
                case InventoryItem.ShopKey:
                case InventoryItem.HouseKey:
                    Paint tag = item == InventoryItem.ShopKey ? Paint.Cyan : Paint.Amber;
                    model.SoftBox(-.054f, .021f, 0f, .122f, .042f, .092f, tag, .016f);
                    model.SoftBox(-.082f, .041f, 0, .024f, .007f, .024f, Paint.Navy, .004f);
                    model.RoundedBox(.061f, .02f, 0f, .135f, .018f, .036f, Paint.Silver, .006f);
                    for (int i = 0; i < 3; i++)
                        model.Box(.064f + i * .027f, .02f, .021f, .014f, .015f, .032f, Paint.Silver, .002f);
                    break;
                case InventoryItem.TraumaKit:
                    model.SoftBox(0f, .095f, 0f, .39f, .19f, .27f, Paint.Rust, .034f);
                    model.RoundedBox(0f, .126f, 0f, .397f, .023f, .277f, Paint.Navy, .01f);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        model.SoftBox(.124f * sign, .13f, .138f, .046f, .053f, .016f, Paint.Silver, .006f);
                        model.SoftBox(.125f * sign, .095f, 0f, .025f, .195f, .275f, Paint.Boots, .01f);
                    }
                    model.Box(0f, .191f, 0f, .142f, .008f, .046f, Paint.Ivory, .003f);
                    model.Box(0f, .192f, 0f, .046f, .009f, .142f, Paint.Ivory, .003f);
                    break;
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
        private static void AddWalkingLeg(ModelBuilder model, int side, float swing, float lift, float stance, bool traveler = false, int legStyle = 0)
        {
            float step = side * swing;
            float raise = Mathf.Max(0, side * lift) * .125f;
            AddLeg(model, side * stance, step * .21f, raise, .045f + step * .10f, traveler, legStyle);
        }

        private static void AddGaitLeg(ModelBuilder model, int side, float phase, float cycle, float stance,
            float stanceTime, float clearance, int legStyle = 0)
        {
            float legPhase = Mathf.Repeat(phase + (side > 0 ? .5f : 0f), 1f);
            float swing = Mathf.InverseLerp(stanceTime, 1f, legPhase);
            // During stance the foot travels backward by the same distance as the body travels forward.
            float forward = cycle * (stanceTime * .5f - Mathf.Min(legPhase, stanceTime)
                + stanceTime * Mathf.SmoothStep(0f, 1f, swing));
            float arc = Mathf.Sin(swing * Mathf.PI);
            float raise = arc * clearance;
            // Trail the toe after lift-off and present the heel before planting flat.
            float pitch = arc * Mathf.SmoothStep(19f, -12f, Mathf.InverseLerp(.28f, .85f, swing))
                * Mathf.Min(1f, clearance / .09f);
            AddLeg(model, side * stance, forward, raise, .047f + forward * .44f + raise * .88f,
                traveler: false, legStyle: legStyle, pitch: pitch);
        }

        private static int AddLeg(ModelBuilder model, float x, float forward, float raise, float kneeForward,
            bool traveler, int legStyle = 0, float pitch = 0f)
        {
            var hip = new Vector3(x, traveler ? TravelerRig.HipY : UndeadHip.y, 0);
            var knee = new Vector3(x, (traveler ? TravelerRig.KneeY : -.55f) + raise * .5f, kneeForward);
            var ankle = new Vector3(x, -.90f + raise, forward);
            if (traveler) model.Trousers(hip, knee, ankle, standing: true);
            else
            {
                float width = legStyle == 2 ? 1.31f : legStyle == 1 ? .88f : 1f;
                model.Trousers(hip, knee, ankle, 12, width);
                if (legStyle == 2)
                {
                    // Knee pad accent for heavy zombie types (Brute / Armored).
                    int pad = model.VertexCount;
                    model.RoundedBox(knee.x, knee.y, knee.z + .065f * width, .105f * width, .115f, .055f, Paint.Steel, .022f);
                    model.RotateFrom(pad, knee, Quaternion.FromToRotation(Vector3.down, ankle - hip));
                }
                else if (legStyle == 1)
                {
                    // Torn cuff ring for lean/fast zombie types.
                    model.Profile(ankle + Vector3.up * .06f, Paint.Ink, .8f, 10,
                        (-.018f, .062f, .062f, 0f), (.018f, .066f, .066f, 0f));
                }
            }
            int boot = model.VertexCount;
            if (traveler) AddTravelerBoot(model, new Vector3(x, -.931f + raise, .065f + forward));
            else
            {
                var foot = new Vector3(x, -.931f + raise, forward);
                model.Profile(foot, Paint.Steel, .68f, 12,
                    (-.065f, .061f, .124f, .060f), (-.046f, .066f, .129f, .060f));
                model.Profile(foot, Paint.Boots, .68f, 12,
                    (-.047f, .065f, .127f, .059f), (-.018f, .062f, .120f, .054f),
                    (.029f, .056f, .084f, .021f), (.069f, .055f, .062f, 0f));
                model.Profile(foot, legStyle == 2 ? Paint.Steel : Paint.Ink, .78f, 12,
                    (.037f, .059f, .079f, .018f), (.058f, .060f, .072f, .012f));
                if (pitch != 0f) model.RotateFrom(boot, ankle, Quaternion.Euler(pitch, 0f, 0f));
            }
            return boot;
        }

        private static void AddTravelerBoot(ModelBuilder model, Vector3 center, Quaternion? rotation = null)
        {
            if ((model.Worn & Clothing.Shoes) != 0)
            {
                model.TravelerPart("Hiker", center, rotation);
                int detail = model.VertexCount;
                model.Profile(center + new Vector3(0, 0, -.061f), Paint.Boots, .92f, 20,
                    (.062f, .053f, .061f, 0), (.081f, .062f, .064f, 0),
                    (.103f, .060f, .062f, 0), (.109f, .055f, .057f, 0));
                Vector3 knot = center + new Vector3(0, .082f, .007f);
                for (int side = -1; side <= 1; side += 2)
                {
                    model.Cord(.0034f, Paint.Ivory, knot, knot + new Vector3(side * .031f, .008f, .006f),
                        knot + new Vector3(side * .034f, -.002f, .016f), knot + Vector3.forward * .004f,
                        knot + new Vector3(side * .020f, -.013f, .039f));
                    model.Cord(.0045f, Paint.Silver, center + new Vector3(side * .059f, .010f, -.092f),
                        center + new Vector3(side * .067f, -.003f, -.042f),
                        center + new Vector3(side * .067f, .004f, -.016f));
                }
                model.Cord(.006f, Paint.Rust, center + new Vector3(0, .058f, -.119f),
                    center + new Vector3(0, .117f, -.127f), center + new Vector3(0, .123f, -.110f),
                    center + new Vector3(0, .080f, -.103f));
                if (rotation.HasValue) model.RotateFrom(detail, center, rotation.Value);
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

        internal const float CaseWidth = 1.32f;
        internal const float DrawerFloor = .658f;
        internal const float SupplyFloor = .304f, ToolFloor = .16f, CaseFloor = .38f, BinFloor = .76f;

        internal static Mesh SearchableContainerBase(bool chest, bool street = false, bool tools = false)
        {
            var model = new ModelBuilder();
            float width = street ? CaseWidth : chest ? 1.16f : .82f;
            float height = chest ? .60f : .94f;
            float depth = chest ? .69f : .73f;
            Paint body = street ? Paint.Boots : chest ? Paint.Rust : Paint.DeepGreen;
            float floor = tools ? ToolFloor : street ? CaseFloor : chest ? SupplyFloor : BinFloor;
            model.Box(0, .09f, 0, width - .18f, .14f, depth - .18f, body, .024f);
            // A continuous hinge bridges the rear rim even when the lid stands upright.
            Vector3 pivot = ContainerLidHinge(chest) - Vector3.up * .026f;
            Vector3 hingeHalf = Vector3.right * (width * .5f - .035f);
            model.Pipe(pivot - hingeHalf, pivot + hingeHalf, .035f, Paint.Steel);
            if (floor > ToolFloor)
                model.Box(0, floor - .023f, 0, width - .212f, .046f, depth - .232f, Paint.Boots, .009f);
            if (chest)
            {
                model.Box(0f, .055f, 0f, width + .028f, .09f, depth + .028f, Paint.Ink, .045f);
                model.Box(0f, .47f, .392f, .124f, .052f, .021f, Paint.Ink);
                model.Box(0f, .47f, .405f, .085f, .022f, .016f, Paint.Silver);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(side * (width - .11f) * .5f, height * .5f, 0, .11f, height, depth, body, .025f);
                model.Box(0, height * .5f, side * (depth - .13f) * .5f, width - .19f, height - .016f, .11f, body, .020f);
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
                        model.Box(side * (width * .5f + .028f), .425f, end * .125f, .083f, .066f, .05f, Paint.Steel, .012f);
                    model.RoundedBox(side * (width * .5f + .07f), .425f, 0f, .042f, .052f, .29f, Paint.Silver, .02f);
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
            float width = street ? CaseWidth : chest ? 1.16f : .82f;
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
            // Keep the drawer bay hollow between the runners.
            model.SoftBox(0f, .721f, -.226f, 1.35f, .172f, .272f, Paint.Rust, .019f);
            for (int side = -1; side <= 1; side += 2)
                model.SoftBox(side * .573f, .71f, .117f, .046f, .168f, .42f, Paint.Rust, .012f);
            return model.Build("Writing desk");
        }

        internal static Mesh DeskDrawer()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .725f, .381f, 1.11f, .18f, .077f, Paint.Rust, .026f);
            model.SoftBox(0f, .737f, .444f, .19f, .026f, .038f, Paint.Amber, .011f);
            model.SoftBox(0f, DrawerFloor - .021f, .16f, .98f, .042f, .383f, Paint.OchreSkin, .012f);
            model.SoftBox(0f, .708f, -.046f, .96f, .162f, .038f, Paint.Rust, .009f);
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
                if (VisualTrial.Stage >= 2) Mesh.RecalculateTangents();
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

        private static Mesh CreateFlash()
        {
            var model = new ModelBuilder();
            model.Box(0, .10f, .13f, .16f, .16f, .57f, Paint.Ivory, .047f);
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, 41));
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, -41));
            return model.Build("Muzzle burst");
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
            internal bool Undead;
            internal Clothing Worn = Clothing.Jacket | Clothing.Trousers | Clothing.Shoes;
            internal bool BareChest => (Worn & Clothing.Jacket) == 0;
            // Measure the final head pose once while the vertices are still available.
            public Vector3 HeadMarker(int start)
            {
                var head = new Bounds(vertices[start], Vector3.zero);
                for (int i = start + 1; i < vertices.Count; i++) head.Encapsulate(vertices[i]);
                // The face mesh includes the neck below the jaw.
                return new Vector3(head.center.x, head.max.y + head.size.y * .74f, head.center.z);
            }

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

            // Map the rest pose once so the grain follows the coat through each attack.
            private static void MapOutfit(Part outfit, bool armored)
            {
                for (int i = 0; i < outfit.UV.Length; i++)
                {
                    var uv0 = outfit.UV[i];
                    if (uv0.y < .25f) continue;
                    var paint = (Paint)Mathf.Clamp((int)(uv0.x * 16f), 0, 15);
                    // The old palette shares ochre and silver with exposed skin.
                    if (paint == Paint.OchreSkin) paint = Paint.Peach;
                    if (armored && paint is Paint.Navy or Paint.Silver) paint = Paint.ArmorPlate;
                    else if (paint == Paint.Silver) paint = Paint.Ivory;
                    var rest = outfit.Points[i];
                    outfit.UV[i] = TexturedSwatch(paint, Mathf.Clamp01(.5f + rest.x / .62f),
                        Mathf.InverseLerp(-.53f, .29f, rest.y));
                }
            }

            public void MarkOutfit(Vector2[] tags, int start, EnemySettings.EnemyKind kind)
            {
                var points = outfits[(int)kind].Points;
                for (int i = 0; i < points.Length; i++)
                    tags[start + i] = new Vector2(6f + points[i].x, points[i].y);
            }

            public void UndeadOutfit(EnemySettings.EnemyKind kind, Vector3 hip, Quaternion rotation)
            {
                if (outfits[(int)kind] == null)
                {
                    foreach (var mesh in Resources.LoadAll<Mesh>("UndeadOutfits"))
                    {
                        var outfit = new Part(mesh);
                        var variant = System.Enum.Parse<EnemySettings.EnemyKind>(mesh.name);
                        if (Undead) MapOutfit(outfit, VisualTrial.Forms && variant == EnemySettings.EnemyKind.Armored);
                        outfits[(int)variant] = outfit;
                    }
                }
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

            // Lift the swept locks at the crown and taper their tips at the ears.
            // Work on the cached copy only. A cap uses the separate fitted scalp.
            private static void ShapeLocks(Part waves)
            {
                for (int i = 0; i < waves.Points.Length; i++)
                {
                    var p = waves.Points[i];
                    float height = Mathf.InverseLerp(.452f, .65f, p.y);
                    float part = Mathf.Exp(-Mathf.Pow((p.x + .037f) / .021f, 2f));
                    float temple = Mathf.InverseLerp(.091f, .124f, Mathf.Abs(p.x))
                        * Mathf.InverseLerp(.55f, .479f, p.y);
                    float sweep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.535f, .64f, p.y));
                    float flow = Mathf.Atan2(p.x, p.z) + .46f * height;
                    p.y += sweep * (.007f - .013f * part + .003f * Mathf.Sin(flow * 6f)) + .008f * temple;
                    p.x += .008f * sweep + Mathf.Sign(p.x) * .003f * temple;
                    p.z += p.z * .04f * height;
                    waves.Points[i] = p;
                    // Break up the parallel curls along the nape without opening the hairline.
                    float nape = Mathf.InverseLerp(.012f, -.105f, p.z) * (1f - sweep);
                    float strand = Mathf.Sin(27f * flow + height * 5f);
                    Vector3 normal = waves.Normals[i];
                    waves.Points[i] += nape * (normal * (.0027f * strand)
                        + new Vector3(.004f * strand, .007f * Mathf.Cos(9f * flow), -.004f));
                    float across = Mathf.Clamp01(.5f + .412f * Mathf.Sin(flow)
                        + .041f * normal.x + .033f * strand);
                    waves.UV[i] = new Vector2((1.25f + 4.5f * across) / 16f, .035f + .18f * height);
                }
            }

            public void TravelerPart(string name, Vector3 center, Quaternion? rotation = null)
            {
                if (!travelerParts.TryGetValue(name, out var part))
                {
                    foreach (var mesh in Resources.LoadAll<Mesh>("TravelerDetails"))
                    {
                        var detail = new Part(mesh);
                        if (VisualTrial.Forms && mesh.name == "Waves") ShapeLocks(detail);
                        travelerParts[mesh.name] = detail;
                    }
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

            // Give the seat and both thigh sockets the same cloth grain and light
            // direction at their overlap. Keep the inside leg and folded edge distinct.
            public void BlendShorts(int first, int end)
            {
                for (int i = first; i < end; i++)
                {
                    Vector3 p = vertices[i];
                    uv[i] = TexturedSwatch(Paint.Denim, Mathf.InverseLerp(-.18f, .18f, p.x),
                        Mathf.InverseLerp(-.39f, -.04f, p.y));
                    if (Mathf.Abs(p.z) < .045f || p.y > -.115f || p.y < -.31f) continue;
                    float slope = Mathf.InverseLerp(-.15f, -.27f, p.y);
                    smoothNormals.Add((i, new Vector3(p.x * 4f, -.48f * slope, p.z * 10f).normalized));
                }
            }

            public void BlendShoulders(int end)
            {
                for (int i = 0; i < end; i++)
                {
                    var p = vertices[i];
                    if (p.y > .12f && Mathf.Abs(p.x) > .075f)
                        smoothNormals.Add((i, ShoulderNormal(p)));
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
                        point.x *= JawWidth(point.y);
                        vertices[index] = point;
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
                const int sides = 88;
                const int levels = 15;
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
                        float sideburn = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(front - .30f) / .28f);
                        float back = .5f * (Mathf.Sqrt(front * front + .0036f) - front);
                        // Smooth continuous asymmetrical side-parted hair with gentle natural volume.
                        float partSoft = Mathf.Exp(-Mathf.Pow((side + .34f) * 3.2f, 2f)) * forehead;
                        float hairline = .478f + .051f * forehead - .041f * sideburn
                            + forehead * (.016f * side + .007f * partSoft + .004f * Mathf.Sin(angle * 7f))
                            + back * (.035f * side * side - .080f + .003f * Mathf.Sin(13f * angle));
                        float crownBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1f, climb));
                        hairline += .0036f * Mathf.Sin(29f * angle) * (1f - forehead)
                            + .005f * sideburn - .009f * back;
                        float y = Mathf.Lerp(hairline, .619f, climb) + .002f * crownBlend;
                        float top = Mathf.Sin(climb * Mathf.PI);
                        float volume = top * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.495f, .592f, y));
                        float wave = .5f + .5f * Mathf.Cos(angle * 7f - climb * 6f + side * 1.3f);
                        if (VisualTrial.Person)
                            y += .0035f * top * Mathf.Cos(angle * 18f - climb * 8f + .55f * wave);
                        float length = Mathf.Lerp(.85f, 1.32f, .5f - .5f * side);
                        y += volume * (1f - climb) * (.012f + .016f * forehead * length + .003f * wave);
                        Vector3 scalp = ScalpPoint(Mathf.Min(y, TravelerHead[^1].y), side, front);
                        float thickness = (Mathf.Lerp(.0027f, .017f, Mathf.Sqrt(climb))
                            + volume * (.010f + .014f * forehead * length + .004f * wave)
                            - .004f * partSoft * climb) * (1f - .44f * crownBlend);
                        if (VisualTrial.Anatomy)
                        {
                            float strand = Mathf.Sin(angle*23f + climb*9f + wave*1.7f);
                            thickness += (.004f+.0045f*strand)*top;
                            y += .003f*strand*top;
                        }
                        vertices.Add(new Vector3(scalp.x + side * thickness, y, scalp.z + front * thickness));
                        float taper = (1f - forehead) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .34f, climb)));
                        if (VisualTrial.Surfaces)
                        {
                            float across = .5f + Mathf.Asin(Mathf.Clamp(side, -1f, 1f)) / Mathf.PI;
                            uv.Add(new Vector2((1.25f + 4.5f * across) / 16f, .035f + .18f * climb));
                        }
                        else uv.Add(Vector2.Lerp(color, taperColor, taper));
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
                uv.Add(VisualTrial.Surfaces ? new Vector2(3.5f / 16f, .215f) : color);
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
                bool skin = VisualTrial.Surfaces && paint == Paint.TravelerSkin;
                bool textured = fabric || Undead;
                for (int level = 0; level < rings.Length; level++)
                {
                    var ring = rings[level];
                    float height = Mathf.InverseLerp(rings[0].y, rings[^1].y, ring.y);
                    for (int edge = 0; edge < sides; edge++)
                    {
                        float angle = edge * (2f * Mathf.PI / sides);
                        float x = Mathf.Cos(angle);
                        float z = Mathf.Sin(angle);
                        float u = (x + 1f) * .5f;
                        x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), roundness) * ring.width;
                        z = Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), roundness) * ring.depth;
                        vertices.Add(center + new Vector3(x, ring.y, ring.forward + z));
                        uv.Add(skin ? SkinUv(u, height) : textured ? TexturedSwatch(paint, u, height) : swatch);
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
                        uv.Add(paint == Paint.ArmorPlate ? TexturedSwatch(paint, .5f + x * .5f, t) : swatch);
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
                const int sides = 48, rings = 18;
                int summit = vertices.Count;
                float seed = size.y * .32f + size.z * .21f;
                Vector2 swatch = PaletteSwatch(size.y > 26f ? Paint.Jacket : Paint.DeepGreen);
                vertices.Add(new Vector3(size.x * .10f * Mathf.Sin(seed), size.y, 0f));
                uv.Add(swatch);
                for (int j = 1; j <= rings; j++)
                {
                    float r = j / (float)rings;
                    int start = vertices.Count;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * 2f * Mathf.PI / sides;
                        float fold = Mathf.Sin(3 * a + seed + r) + .52f * Mathf.Cos(5 * a - seed - r);
                        float radius = r * (.46f + .03f * fold);
                        float ridge = .5f + .5f * Mathf.Cos(Mathf.PI * r);
                        float height = ridge + r * r * (1 - r) * (fold + .72f * Mathf.Cos(2 * a - seed));
                        vertices.Add(new Vector3(size.x * (radius * Mathf.Cos(a) + .10f * ridge * Mathf.Sin(seed)),
                            size.y * height, size.z * radius * Mathf.Sin(a)));
                        uv.Add(swatch);
                        int current = start + i, next = start + (i + 1) % sides;
                        triangles.Add(j == 1 ? summit : current - sides);
                        triangles.Add(next);
                        triangles.Add(current);
                        if (j == 1) continue;
                        triangles.Add(current - sides);
                        triangles.Add(next - sides);
                        triangles.Add(next);
                    }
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

            public void Cord(float radius, Paint paint, params Vector3[] path)
            {
                for (int i = 1; i < path.Length; i++)
                {
                    Vector3 axis = path[i] - path[i - 1];
                    int first = vertices.Count;
                    Profile(path[i - 1], paint, 1f, 6, (-radius * .35f, radius, radius, 0),
                        (axis.magnitude + radius * .35f, radius, radius, 0));
                    RotateFrom(first, path[i - 1], Quaternion.FromToRotation(Vector3.up, axis));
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
                Paint fabric = Paint.Denim, bool standing = false)
            {
                Vector3 thigh = (knee - hip).normalized;
                Vector3 calf = (ankle - knee).normalized;
                int first = vertices.Count;
                int section = 0;
                bool shorts = (Worn & Clothing.Trousers) == 0;
                Ring(hip - thigh * .058f, thigh, .070f, .077f);
                Ring(Vector3.Lerp(hip, knee, .08f), thigh, .078f, .087f);
                Ring(Vector3.Lerp(hip, knee, .28f), thigh, sides == 18 ? .081f : .079f, .085f);
                if (shorts)
                {
                    // Fold the hem inwards. The skin starts on the same circle with its
                    // own UVs and normals, so no triangle samples across atlas regions.
                    Vector3 hem = Vector3.Lerp(hip, knee, .51f);
                    AddRing(Vector3.Lerp(hip, knee, .47f), thigh, .079f, .082f, 2.5f, false);
                    AddRing(hem, thigh, .078f, .080f, 2.7f, false);
                    AddRing(hem, thigh, .072f, .074f, 2.8f, false);
                    if (standing) BlendShorts(first, vertices.Count);
                    AddRing(hem, thigh, .072f, .074f, 2.8f, true, connect: false);
                }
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
                    int startRing = section++;
                    bool bare = shorts && startRing >= 3;
                    float taper = bare ? Mathf.Lerp(.94f, .79f, Mathf.InverseLerp(8, 13, startRing)) : 1f;
                    // Tuck the cuff inside the boot collar before the ankle bends.
                    if (!bare && sides == 18 && (Worn & Clothing.Shoes) != 0)
                        taper *= Mathf.Lerp(1f, .72f, Mathf.InverseLerp(10, 12, startRing));
                    AddRing(center, axis, width * taper, depth * taper, startRing, bare);
                }

                void AddRing(Vector3 center, Vector3 axis, float width, float depth, float startRing, bool bare,
                    bool connect = true)
                {
                    width *= scale;
                    depth *= scale;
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
                        float u = (Mathf.Cos(angle) + 1f) * .5f;
                        float v = VisualTrial.Surfaces ? 1f - Mathf.Clamp01(startRing / 13f)
                            : Mathf.InverseLerp(-.95f, -.28f, center.y);
                        uv.Add(bare ? SkinUv(u, v) : TexturedSwatch(fabric, u, v));
                        if (!connect || start == first) continue;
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

            public void Blade(Vector3 stem, Vector3 bend, Vector3 tip, Vector3 width, Paint paint)
            {
                Vector3 baseWidth = width * .39f;
                Vector3 left = bend - width;
                Vector3 right = bend + width * .82f + .065f * (tip - stem);
                Face(paint, stem - baseWidth, left, right, stem + baseWidth);
                Face(paint, left, tip, right);
                Face(paint, stem + baseWidth, right, left, stem - baseWidth);
                Face(paint, right, tip, left);
            }

            public void Root(Vector3 from, Vector3 bend, Vector3 end, float width)
            {
                int first = vertices.Count;
                Vector3 axis = end - from;
                Quaternion turn = Quaternion.LookRotation(Vector3.Cross(axis, Vector3.up), axis);
                Vector3 elbow = Quaternion.Inverse(turn) * (bend - from);
                Profile(from, Paint.Rust, 1f, 8, (0, width, width, 0),
                    (elbow.y * .54f, width * .81f, width * .79f, elbow.z * .42f),
                    (elbow.y, width * .58f, width * .63f, elbow.z),
                    (Mathf.Lerp(elbow.y, axis.magnitude, .58f), width * .31f, width * .43f, elbow.z * .53f),
                    (axis.magnitude, .009f, .009f, 0));
                RotateFrom(first, from, turn);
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

            public void ChippedStone()
            {
                // Two offset rings give the stone a broad resting face and uneven, tapered edges.
                const int sides = 9;
                var lower = new Vector3[sides];
                var upper = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2f * Mathf.PI / sides;
                    float radius = .067f + .007f * Mathf.Sin(3f * angle + 1f);
                    lower[i] = new Vector3(radius * Mathf.Cos(angle), -.013f + .006f * Mathf.Cos(2f * angle),
                        radius * .82f * Mathf.Sin(angle));
                    upper[i] = new Vector3(radius * .82f * Mathf.Cos(angle + .25f) - .006f,
                        .021f + .008f * Mathf.Cos(angle), radius * .65f * Mathf.Sin(angle + .25f));
                }
                for (int i = 0; i < sides; i++)
                {
                    int next = (i + 1) % sides;
                    Face(Paint.Steel, lower[i], lower[next], new Vector3(.005f, -.038f, 0f));
                    Face(Paint.Steel, lower[i], upper[i], lower[next]);
                    Face(Paint.Steel, upper[i], upper[next], lower[next]);
                    Face(Paint.Steel, upper[next], upper[i], new Vector3(.008f, .042f, -.004f));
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

            public void FloorScratch(Vector3 center, float length, float offset, float width, Paint paint)
            {
                var along = new Vector3(offset, 0, length * .5f);
                var across = Vector3.Cross(Vector3.up, along).normalized * width;
                Face(paint, center - along, center - across, center + along, center + across);
            }

            // A tapered strip on a vertical surface, with winding facing out of the wall.
            public void Streak(Vector3 a, Vector3 b, float start, float end, int side, Paint paint)
            {
                Vector3 across = new Vector3(a.y - b.y, b.x - a.x, 0).normalized * side;
                Face(paint, a - across * start, b - across * end, b + across * end, a + across * start);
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

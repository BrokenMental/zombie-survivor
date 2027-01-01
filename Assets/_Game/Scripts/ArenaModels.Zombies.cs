using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private static readonly Vector3 UndeadHip = new(0f, -.215f, 0f);
        private static Vector3 FitUndeadTorso(Vector3 point) =>
            new(point.x * .89f, UndeadHip.y + (point.y + .34f) * .85f, point.z * .86f);

        internal static Mesh FrayedCloth()
        {
            var model=new ModelBuilder();
            for(int i=0;i<3;i++)
                model.Box((i-1)*.021f,-i*.018f,.013f,.019f,.11f+i*.022f,.012f,
                    i==1 ? Paint.Rust : Paint.Bandage,.004f,new Vector3(0,0,i*7));
            return model.Build("Frayed cuff");
        }

        private static Mesh CreateZombie(EnemySettings.EnemyKind kind, out float wristY, float raised = 0, float reach = 0,
            float gaitPhase = -1f, float cycle = 0f, float grab = 0f, float bite = 0f,
            bool pursuing = false, bool hurt = false, float attackPhase = -1f, bool armed = false)
        {
            var model = new ModelBuilder { Undead = VisualTrial.Surfaces };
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
                EnemySettings.EnemyKind.Croucher => VisualTrial.Surfaces ? Paint.Peach : Paint.OchreSkin,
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
            // The left heel lands at phase zero. The opposite shoulder leads that step.
            float counter = gaitPhase < 0f ? 0f : Mathf.Cos(gaitPhase * Mathf.PI * 2f);
            float twist = counter * (fast ? 15f : brute ? 6f : croucher ? 12f : 10f);
            float stanceTime = fast ? .50f : brute || croucher ? .65f : .61f;
            float lift = fast ? .145f : brute ? .078f : .104f;
            bool detailed = VisualTrial.Detailed(kind);
            bool walker = kind == EnemySettings.EnemyKind.Walker;
            bool tracker = kind == EnemySettings.EnemyKind.Tracker;
            if (detailed)
            {
                if (walker) stanceTime = .66f;
                if (armored) twist *= .44f;
                if (fast && !charger) lift *= 1.12f;
            }
            int legStyle = brute ? 2 : (kind == EnemySettings.EnemyKind.Runner || ambusher || lunger) ? 1 : 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float stance = brute ? .141f : .094f;
                if (gaitPhase >= 0f)
                    AddGaitLeg(model, side, gaitPhase, cycle, stance, stanceTime,
                        side > 0 && !fast ? lift * (detailed && walker ? .30f : .62f) : lift, legStyle);
                else AddWalkingLeg(model, side, fast ? .47f : .26f, 0f, stance, legStyle: legStyle);
            }
            float hips = brute ? .203f : .157f;
            model.Profile(Vector3.zero, Paint.Denim, .90f, 16,
                (-.284f, hips * .67f, .082f, 0f), (-.252f, hips, .109f, 0f),
                (-.189f, hips, .114f, 0f), (-.134f, hips * .86f, .096f, 0f));
            // Keep the sleeves and neck attached to the pitched chest, even in a deep hunch.
            Vector3 hip = UndeadHip;
            float lean = croucher ? 32f : fast || ambusher ? 19f : brute ? 6f : lunger ? 15f : 10f;
            // Change weight transfer during preparation and recovery only. The strike at .5
            // must use the original shoulder, elbow and wrist for damage and weapon alignment.
            float anticipation = attackPhase >= 0f && attackPhase < .5f ? Mathf.Sin(attackPhase * Mathf.PI * 2f) : 0f;
            float recovery = attackPhase > .5f ? Mathf.Sin((attackPhase - .5f) * Mathf.PI * 2f) : 0f;
            float roll = 0f;
            if (detailed)
            {
                if (walker) roll = -4.5f * sway + 1.7f * Mathf.Abs(counter);
                if (brute) roll = -(armored ? 2.5f : 7f) * sway;
                if (ambusher) lean += 8f * anticipation + (pursuing ? 4f : 0f);
                if (charger) lean += 13f * anticipation;
                if (tracker) lean -= 8f * anticipation;
                if (fast && !charger) lean -= 9f * recovery;
                if (brawler) twist += 14f * (anticipation - recovery);
                if (brute && !armored) lean += 9f * recovery;
            }
            if (VisualTrial.Horde && detailed)
            {
                // Use changes that decay to zero at the authored contact frame.
                float drag = Mathf.Max(0f, -counter);
                if (walker) { roll += 3.8f*counter - 2f*sway; lean += 3.5f*drag; }
                if (kind == EnemySettings.EnemyKind.Runner) twist += 5f * counter;
                if (croucher) twist -= 4f*sway;
                if (armored) lean += 3.2f*(sway*sway+recovery);
                if (ambusher) twist += 12f*anticipation;
                if (brute && !armored) roll -= 4f*sway*Mathf.Abs(sway);
                if (charger) lean += 6f*anticipation - 7f*recovery;
                if (tracker) lean -= 10f*anticipation;
                if (brawler) roll += 6f*(anticipation-recovery);
                if (lunger) lean += 8f*recovery;
            }
            // The upper-body rotation also moves the neck and hands. Do not stack
            // a full running hunch on the closing bite.
            if (grab > 0f) lean = 6f;
            Quaternion chest = Quaternion.Euler(lean + sway * sway * (fast ? 3f : 1.5f), 0f,
                fast ? -4f : lunger ? 9f : ambusher ? -7f : brute ? 2f : 5f);
            Quaternion strike = Quaternion.Euler(reach * (lunger ? 32f : 23f) - raised * 18f + grab * (5f + bite * 10f),
                -twist - raised * 22f + reach * 15f, roll + sway * (brute ? 4f : 8f));
            float swingWeight = 0f, sweep = 0f;
            if (armed)
            {
                swingWeight = Mathf.SmoothStep(0, 1, attackPhase / .29f)
                    * (1 - Mathf.SmoothStep(0, 1, (attackPhase - .71f) / .29f));
                sweep = Mathf.SmoothStep(0, 1, (attackPhase - .30f) / .40f);
                // Rotate the shoulder girdle before the weapon catches up at contact.
                float twistWeight = Mathf.SmoothStep(0, 1, (attackPhase - .23f) / .46f);
                strike = Quaternion.Euler(roll * .3f + swingWeight * (13f * sweep - 5f),
                    -twist + swingWeight * Mathf.Lerp(33, -36, twistWeight),
                    roll + swingWeight * Mathf.Lerp(6f, -6f, sweep));
            }
            int trunk = model.VertexCount;
            model.UndeadOutfit(kind, hip, strike * chest);
            int leftPad = 0, leftSleeve = 0, rightPad = 0, rightSleeve = 0;
            int upperBody = model.VertexCount;
            Vector3 ChestPoint(Vector3 point) => hip + chest * (FitUndeadTorso(point) - hip);
            Vector3 grip = default;
            wristY = 0f;
            const float croucherScale = .73f;
            for (int side = -1; side <= 1; side += 2)
            {
                float armSwing = side * counter * (fast ? .13f : brute ? .047f : lunger ? .098f : .075f);
                float lead = side > 0 ? 1f : .82f;
                Vector3 elbow;
                Vector3 wrist;
                if (grab > .01f)
                {
                    // Both arms reach forward and wrap inward around the player's shoulders while biting.
                    elbow = new Vector3(side * (shoulder + .09f), .17f + bite * .04f, .28f);
                    wrist = new Vector3(side * (shoulder + .012f), .29f + bite * .085f, .54f - bite * .115f);
                }
                else
                {
                    // A slack arm trails the raised one. The runner keeps a more bent elbow.
                    float drag = side < 0 ? 1f - Mathf.Max(raised, reach) : 0f;
                    float walkReach = gaitPhase >= 0f ? (pursuing ? .095f : .055f) + Mathf.Abs(sway) * .028f : 0f;
                    elbow = new Vector3(side * (shoulder + .025f + raised * .09f - reach * .04f),
                        -.14f + armSwing * .45f + raised * .37f * lead - reach * .01f,
                        .105f + walkReach + armSwing - drag * .104f - raised * .105f + reach * .29f);
                    wrist = new Vector3(side * (shoulder + .005f + raised * .11f - reach * .14f * lead),
                        -.322f - .066f * drag + (fast ? .095f : 0f) + armSwing + raised * .64f * lead + reach * .35f,
                        .303f - drag * .205f + walkReach * 1.4f + armSwing * 1.6f - raised * .13f + reach * (lunger ? .62f : .46f));
                }
                if (VisualTrial.Horde && detailed && grab <= .01f)
                {
                    // The free hand recovers first. The weapon socket still follows the actual wrist.
                    float late = recovery * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .78f, attackPhase));
                    if (!armed)
                    {
                        elbow.x += side * late * .052f;
                        elbow.z -= .038f * recovery;
                        wrist.z += late * .032f;
                    }
                    if (side < 0) wrist.y += late * (brute ? .046f : .081f);
                    if (brawler) wrist.x += side * .096f * anticipation;
                    if (charger) elbow.x += side * .07f * recovery;
                    if (tracker) elbow.y += .082f * anticipation;
                    if (lunger) wrist.y -= late * .083f;
                    if (ambusher) elbow.z -= .05f * anticipation;
                    if (walker && side > 0) wrist.y -= .038f * Mathf.Abs(sway);
                }
                if (detailed && lunger) wrist += Vector3.forward * (.13f * recovery);
                if (detailed && brawler) elbow.z += side * .065f * (anticipation - recovery);
                Vector3 socket = new Vector3(side * shoulder * .91f, brute ? .18f : .123f, .024f);
                Vector3 joint = ChestPoint(socket);
                float scale = brute ? 1.24f : brawler ? 1.11f : fast && !charger ? .80f : .89f;
                if (side < 0) leftPad = model.VertexCount;
                else rightPad = model.VertexCount;
                if (armored)
                {
                    var pad = joint + (VisualTrial.Horde ? new Vector3(0, -.012f * recovery,
                        side * .026f * (sway - .32f * counter + anticipation - recovery)) : Vector3.zero);
                    if (VisualTrial.Forms)
                        model.Profile(pad, Paint.ArmorPlate, .8f, 16,
                            (-.043f, .151f, .163f, 0f), (-.036f, .158f, .170f, 0f),
                            (-.025f, .158f, .170f, 0f), (-.018f, .151f, .163f, 0f),
                            (.064f, .143f, .157f, 0f), (.095f, .130f, .146f, 0f),
                            (.124f, .093f, .104f, 0f), (.135f, .057f, .062f, 0f), (.139f, .024f, .026f, 0f));
                    else
                        model.Profile(pad, Paint.Steel, .8f, 12,
                            (-.043f, .151f, .163f, 0f), (-.021f, .157f, .169f, 0f),
                            (.088f, .136f, .152f, 0f), (.134f, .091f, .103f, 0f));
                }
                if (grab <= .01f)
                {
                    elbow += joint - socket;
                    wrist += joint - socket;
                }
                if (armed)
                {
                    // A bent arm sweeps across the rib cage. The opposite arm guards the chest.
                    float arc = Mathf.Sin(sweep * Mathf.PI);
                    Vector3 upper = side > 0 ? new Vector3(.17f - .32f * sweep, .035f - .16f * sweep, .17f + .09f * arc)
                        : new Vector3(-.13f, -.22f, .11f);
                    Vector3 lower = side > 0 ? new Vector3(.09f - .37f * sweep, .16f - .23f * sweep, .21f + .08f * arc)
                        : new Vector3(.18f, .14f, .14f);
                    elbow = Vector3.Lerp(elbow, joint + upper.normalized * .30f, swingWeight);
                    wrist = Vector3.Lerp(wrist, elbow + lower.normalized * .31f, swingWeight);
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
                if (side < 0) leftSleeve = model.VertexCount;
                else rightSleeve = model.VertexCount;
                AddUndeadArm(model, joint, elbow, wrist, scale, side, clothing, skin, brawler);
            }
            int endArms = model.VertexCount;
            Vector3 collar = ChestPoint(new Vector3(0f, brute ? .266f : .232f, .045f));
            model.Profile(collar, clothing, .94f, 16,
                (-.078f, .133f, .107f, -.035f), (-.025f, .101f, .081f, -.017f),
                (.008f, .068f, .063f, .005f));
            int neck = model.VertexCount;
            float headScale = brute ? .81f : brawler ? .76f : .73f;
            var expression = hurt ? UndeadMood.Flinch : raised + reach + grab > .05f ? UndeadMood.Snap
                : pursuing ? UndeadMood.Hunt : UndeadMood.Vacant;
            float jaw = hurt ? 0f : pursuing ? .43f + .12f * sway :
                Mathf.Max(.64f * raised, reach, grab * (1f - .8f * bite));
            if (VisualTrial.Horde && tracker) jaw = Mathf.Max(jaw, anticipation);
            ModelUndeadFace(model, kind, Vector3.down * .286f, skin, expression, jaw);
            float list = ambusher || charger ? -9f : brute ? 3f : lunger ? 13f : 6f;
            if (detailed && croucher) list += 9f + sway * 6f;
            if (VisualTrial.Horde && croucher) list += 6f*counter + 9f*anticipation;
            if (detailed && tracker) twist += 7f * sway;
            if (VisualTrial.Horde && detailed)
            {
                list += (armored ? 2f : 4f) * counter;
                if (ambusher) twist += 19f * anticipation;
                if (tracker) list -= 13f * anticipation;
                if (croucher) twist += 9f * counter;
                if (charger) list += 15f * recovery;
            }
            model.PlaceFrom(neck, collar + Vector3.forward * .023f,
                Quaternion.Euler((fast ? 11f : 6f) - sway * 4f + grab * (3f + bite * 10f),
                    twist * (pursuing ? .85f : .48f), (pursuing ? list * .35f : list) + sway * 4f), headScale);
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
            if (VisualTrial.Surfaces && (brute || brawler || tracker))
            {
                // Store the coat coordinates before it bends. Damage stays on the same
                // garment and arm segments through walking, attacks, flinches and grabs.
                var wear = new Vector2[mesh.vertexCount];
                model.MarkOutfit(wear, trunk, kind);
                for (int i = leftPad; i < leftSleeve; i++) wear[i].x = 1;
                for (int i = rightPad; i < rightSleeve; i++) wear[i].x = 2;
                for (int i = leftSleeve; i < rightPad; i++) wear[i].x = 3;
                for (int i = rightSleeve; i < endArms; i++) wear[i].x = 4;
                mesh.uv2 = wear;
            }
            HealthAnchors[mesh] = model.HeadMarker(neck);
            Collars[mesh] = strike * (collar-hip) + hip;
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
                Paint.Navy or Paint.Steel => VisualTrial.Surfaces ? Paint.Ivory : Paint.Silver,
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

        private enum UndeadMood { Vacant, Hunt, Snap, Flinch }

        private static void ModelUndeadFace(ModelBuilder model, EnemySettings.EnemyKind kind, Vector3 origin,
            Paint skin, UndeadMood mood, float jaw)
        {
            int slot = (int)kind;
            var head = undeadHeadGeometry[slot, (int)mood] ??= CreateUndeadHead(kind, skin, mood);
            model.AppendUndeadHead(head, origin);
            if (kind == EnemySettings.EnemyKind.Ambusher) return;

            var style = UndeadHeads[slot];
            var profile = style.Profile;
            Paint socket = UndeadSocket(skin);
            float mouthHeight = mood == UndeadMood.Flinch ? .011f : .018f + .034f * jaw;
            float mouthY = .453f - mouthHeight * .36f;
            float slant = style.MouthTilt + (mood == UndeadMood.Flinch ? -12f : jaw * 5f);
            model.UndeadFacePatch(origin, profile, Paint.Rust, .004f, mouthY - .002f,
                .066f, mouthHeight + .010f, slant, .002f, .001f, ragged: true);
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

        private static ModelBuilder CreateUndeadHead(EnemySettings.EnemyKind kind, Paint skin, UndeadMood mood)
        {
            var model = new ModelBuilder { Undead = VisualTrial.Surfaces };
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
            // Broken cheek and branching veins follow the skull contour.
            model.UndeadFacePatch(origin, profile, socket, -scarSide * .073f, .474f,
                .022f, .030f, scarSide * 25f, .003f, .002f, ragged: true);
            model.UndeadFacePatch(origin, profile, Paint.Rust, -scarSide * .075f, .475f,
                .014f, .021f, scarSide * 28f, .007f, .002f, ragged: true);
            for (int cut = 0; cut < 3; cut++)
                model.UndeadFacePatch(origin, profile, socket, scarSide * (.032f + .012f * cut),
                    .616f + .009f * cut, .003f, .014f, scarSide * (cut == 1 ? 41f : -28f),
                    .003f, .001f, ragged: true);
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
                bool flinch = mood == UndeadMood.Flinch;
                float tilt = side * (style.EyeTilt + (mood == UndeadMood.Hunt ? 18f :
                    mood == UndeadMood.Snap ? 10f : flinch ? -12f : 0f));
                float x = side * .049f * style.Width;
                model.UndeadFacePatch(origin, profile, skin, x, eye + .022f, browWidth,
                    heavy ? .016f : .011f, tilt, .006f, heavy ? .014f : .009f);
                if (!masked)
                    model.UndeadFacePatch(origin, profile, socket, side * .009f, .506f, .004f, .0025f,
                        side * 18f, .010f, .001f);
                model.UndeadFacePatch(origin, profile, socket, x, eye - .007f, .042f, .030f, tilt, .005f, .003f);
                model.UndeadFacePatch(origin, profile, socket, x + side * .008f, eye - .036f,
                    .019f, .003f, side * -26f, .004f, .001f, ragged: true);
                if (blind || flinch)
                {
                    model.UndeadFacePatch(origin, profile, skin, x, eye, .025f, .010f, tilt, .010f, .003f);
                    model.UndeadFacePatch(origin, profile, Paint.DeepGreen, x, eye - .002f, .021f, .0024f, tilt, .014f, .001f);
                }
                else
                {
                    float opening = mood == UndeadMood.Snap ? .015f : mood == UndeadMood.Hunt ? .010f :
                        side == scarSide ? .006f : .011f;
                    model.UndeadFacePatch(origin, profile, Paint.Ink, x, eye, .031f, opening + .006f, tilt, .009f, .003f);
                    model.UndeadFacePatch(origin, profile, side == scarSide ? Paint.Silver : Paint.Ivory,
                        x, eye - .002f, .020f, opening, tilt, .014f, .005f);
                    if (side != scarSide)
                        model.UndeadFacePatch(origin, profile, Paint.DeepGreen, x - side * .004f, eye,
                            .004f, .005f, tilt, .021f, .001f);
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
                EnemySettings.EnemyKind.Armored => (VisualTrial.Forms ? Paint.ArmorPlate : Paint.Navy, .465f, .613f, .026f),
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
                model.Profile(origin, VisualTrial.Forms ? Paint.ArmorPlate : Paint.Steel, .94f, 32,
                    (.603f, .162f, .127f, .009f), (.617f, .168f, .134f, .010f), (.627f, .158f, .126f, .009f));
        }

    }
}

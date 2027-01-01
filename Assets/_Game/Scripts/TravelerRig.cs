using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ZombieSurvivor
{
    internal sealed class TravelerRig : IDisposable
    {
        private const float TurnDuration = .19f;
        private const float StopDuration = .18f;
        internal const float RollTorsoPitch = 26f;
        // Local Y landmarks. Keep the collision root, boot contact and skull crown fixed.
        internal const float HipY = -.190f, KneeY = -.535f, ShoulderY = .290f;
        internal const float CrotchY = -.258f, WaistY = -.007f, CrownY = .617f;
        internal const float BootLengthScale = .84f;
        internal const float HeadScale = .78f, ArmLength = .531f, WristY = -.224f, RestWristX = .216f;
        internal static readonly Vector3 Pivot = Vector3.up * (HipY + .01f);
        internal static readonly Vector3 SeatOffset = Vector3.down * (.37f + HipY);
        internal static readonly Vector3 ProneOffset = SeatOffset + Vector3.down * .44f;
        internal static readonly Vector3 Shoulder = new(.175f, ShoulderY, 0f);
        internal static readonly Vector3 RestHip = new(0f, HipY, 0f);
        internal static readonly Vector3 RestKnee = new(0f, KneeY, .045f);
        internal static Vector3 HeadPoint(Vector3 p) => Vector3.up * CrownY + (p - Vector3.up * CrownY) * HeadScale;
        internal static float HeadWeight(float y) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(
            CrownY + (.314f - CrownY) * HeadScale, CrownY + (.340f - CrownY) * HeadScale, y));
        private static readonly Vector3 RestAnkle = new(0f, -.90f, 0f);
        internal static readonly float Thigh = Vector3.Distance(RestHip, RestKnee);
        internal static readonly float Shin = Vector3.Distance(RestKnee, RestAnkle);
        internal static readonly float MaxReach = Thigh + Shin - .002f;
        private readonly Vector3[] restVertices, restNormals, vertices, normals;
        private readonly Foot[] feet = { new(-.09f), new(.09f) };
        private readonly Transform body;
        private readonly Pose[] solePoses = new Pose[2];
        internal Pose Sole(int side) => solePoses[side];
        private readonly Vector3[] legWeights;
        private readonly float[] pelvisWeights;
        private readonly float[] torsoWeights;
        private float gaitBlend, runBlend, hipDrop, stopTime, turnTime, turnStart, turnEnd;
        private float previousTurnYaw, settledTime, chestLag;
        private Vector3 strideAxis;
        private bool wasWalking;
        private bool needsStandingTorso;
        private bool posingPhone;
        private Quaternion previousPhoneHead;
        private int firstStoppingFoot;
        private int turningFoot = -1;
        private Vector3 packOffset;
        private readonly TravelerSkeleton skeleton;
        private float exertion;
        private float hairSwing;
        private readonly (int index, float weight)[] hair, folds, pack;
        private readonly float[] chestWeights;
        private Vector3 packVelocity;
        private float breathRefresh;

        private sealed class Foot
        {
            internal readonly Vector3 RestOffset;
            internal Vector3 Position, SwingStart, StopStart;
            internal float Yaw, Pitch, SwingStartYaw, StopStartYaw, StopStartPitch;
            internal bool Swinging;

            internal Foot(float x) => RestOffset = new Vector3(x, 0f, 0f);
        }

        internal Mesh Mesh { get; }
        internal float Phase { get; private set; }
        internal bool FootPlanted { get; private set; }
        internal float RunWeight => runBlend;
        internal Pose RunTorso { get; private set; } = Pose.identity;

        private readonly ArenaModels.WalkingBody poses;

        internal TravelerRig(Transform body, ArenaModels.WalkingBody poses)
        {
            this.body = body;
            this.poses = poses;
            Mesh = Object.Instantiate(poses.Idle);
            Mesh.MarkDynamic();
            if (VisualTrial.Skeleton && poses is ArenaModels.TravelerPoses)
                skeleton = new TravelerSkeleton(body, poses);
            restVertices = Mesh.vertices;
            restNormals = Mesh.normals;
            // These masks depend only on the bind pose. Walking updates just the affected vertices.
            var hairMask = new System.Collections.Generic.List<(int, float)>();
            var foldMask = new System.Collections.Generic.List<(int, float)>();
            var packMask = new System.Collections.Generic.List<(int, float)>();
            var uv = VisualTrial.Motion ? Mesh.uv : null;
            chestWeights = new float[poses.Legs[0].start];
            for (int i = 0; i < chestWeights.Length; i++)
            {
                var p = restVertices[i];
                if (p.z < -.156f && p.y < .26f)
                    packMask.Add((i, Mathf.InverseLerp(-.156f, -.27f, p.z)));
                if (uv == null) continue;
                chestWeights[i] = Mathf.Clamp01(1 - Mathf.Abs(p.y - .153f) * 5.8f)
                    * Mathf.InverseLerp(.01f, .11f, p.z);
                if (p.y > .552f && uv[i].y < .25f && uv[i].x > .0625f)
                    hairMask.Add((i, Mathf.InverseLerp(.552f, .617f, p.y)));
                if (p.y > -.108f && p.y < .04f && Mathf.Abs(p.z) > .055f)
                    foldMask.Add((i, .0035f * Mathf.Sin(109f * p.y + 14f * p.x)));
            }
            hair = hairMask.ToArray();
            folds = foldMask.ToArray();
            pack = packMask.ToArray();
            vertices = (Vector3[])restVertices.Clone();
            normals = (Vector3[])restNormals.Clone();
            legWeights = new Vector3[vertices.Length];
            pelvisWeights = new float[vertices.Length];
            torsoWeights = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                pelvisWeights[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WaistY, HipY, restVertices[i].y));
                torsoWeights[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Pivot.y, .215f, restVertices[i].y));
            }
            for (int side = 0; side < feet.Length; side++)
            {
                var leg = poses.Legs[side];
                for (int i = leg.start; i < leg.boot; i++)
                {
                    float y = restVertices[i].y;
                    float upper = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HipY + .02f, HipY - .11f, y));
                    float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(KneeY + .085f, KneeY - .085f, y));
                    float cuff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.80f, -.90f, y));
                    legWeights[i] = new Vector3(upper - lower, lower, cuff);
                }
                Array.Clear(pelvisWeights, leg.start, leg.end - leg.start);
            }
            Mesh.bounds = new Bounds(Mesh.bounds.center, new Vector3(1.5f, 2.1f, 1.5f));
        }

        internal void Reset(Vector3 root, float yaw)
        {
            Phase = .65f;
            packOffset = Vector3.zero;
            packVelocity = Vector3.zero;
            exertion = hairSwing = breath = breathRefresh = 0f;
            FootPlanted = false;
            RunTorso = Pose.identity;
            gaitBlend = runBlend = hipDrop = stopTime = 0f;
            wasWalking = false;
            ResetTurn(yaw);
            strideAxis = Vector3.zero;
            chestLag = 0;
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            foreach (var foot in feet)
            {
                foot.Position = root + heading * (RestAnkle + foot.RestOffset);
                foot.Swinging = false;
            }
        }

        private void ResetTurn(float yaw)
        {
            turningFoot = -1;
            previousTurnYaw = yaw;
            settledTime = 0f;
            foreach (var foot in feet)
            {
                foot.Yaw = yaw;
                foot.Pitch = 0f;
            }
        }

        internal Mesh Advance(Vector3 root, Vector3 travel, float yaw, bool sprinting, bool canTurn, float dt,
            ArenaDistrict.VerticalAccess stairs = null, float shoulderRecoil = 0f)
        {
            posingPhone = false;
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            float distance = travel.magnitude;
            FootPlanted = false;
            if (distance > .06f * dt)
            {
                if (!wasWalking)
                {
                    // The rendered body can already have started turning this frame.
                    if (stopTime <= 0f) Reset(root - travel, previousTurnYaw);
                    stopTime = 0f;
                    turningFoot = -1;
                }
                float angularStep = wasWalking ? Mathf.DeltaAngle(previousTurnYaw, yaw) : 0f;
                chestLag = Mathf.Lerp(chestLag, Mathf.Clamp(-angularStep * .035f / Mathf.Max(.001f, dt), -8f, 8f),
                    1f - Mathf.Exp(-21f * dt));
                previousTurnYaw = yaw;
                wasWalking = true;
                gaitBlend = Mathf.MoveTowards(gaitBlend, 1f, dt * 7.25f);
                runBlend = Mathf.MoveTowards(runBlend, sprinting ? 1f : 0f, dt * 5f);
                Vector3 travelDirection = travel / distance;
                // During a reversal, shorten the next step through neutral instead of
                // snapping a free ankle across the planted leg. Keep root travel unchanged.
                if (strideAxis == Vector3.zero || stairs != null) strideAxis = travelDirection;
                strideAxis = Vector3.MoveTowards(strideAxis, travelDirection, dt * 17f);
                Vector3 planar = Quaternion.Inverse(heading) * travelDirection;
                float lateral = Mathf.Abs(planar.x);
                float forwardCycle = Mathf.Lerp(1.62f, 2.28f, runBlend);
                float sideCycle = Mathf.Lerp(1.06f, 1.82f, runBlend);
                float cycle = Mathf.Lerp(forwardCycle, sideCycle, lateral);
                // At sprint speed a long support phase drags the heel past leg reach.
                float stance = Mathf.Lerp(.54f, .28f, runBlend);
                if (stairs != null)
                {
                    cycle = 4f * stairs.TreadDepth;
                    stance = .46f;
                }
                Phase = Mathf.Repeat(Phase + distance / cycle, 1f);
                float walkBob = Mathf.Cos(Phase * Mathf.PI * 4f);
                float airborne = stance < .5f
                    ? Mathf.Sin(Mathf.InverseLerp(stance * 2f, 1f, Mathf.Repeat(Phase * 2f, 1f)) * Mathf.PI) : 0f;
                float targetDrop = Mathf.Lerp(.056f + .016f * walkBob, .072f - airborne * .075f, runBlend);
                hipDrop = Mathf.MoveTowards(hipDrop, targetDrop, dt * (runBlend > .01f ? 2.8f : 1.2f));
                // Keep horizontal stride inside real thigh+shin reach so the boot never stretches and knees flex naturally.
                float maxStride = Mathf.Lerp(Mathf.Lerp(.29f, .265f, runBlend), Mathf.Lerp(.18f, .19f, runBlend), lateral);
                float swingLift = Mathf.Lerp(Mathf.Lerp(.105f, .245f, runBlend), Mathf.Lerp(.095f, .165f, runBlend), lateral);
                float toeAngle = Mathf.Lerp(22f, 36f, runBlend);
                float heelAngle = Mathf.Lerp(-12f, -16f, runBlend);
                for (int i = 0; i < feet.Length; i++)
                {
                    var foot = feet[i];
                    Vector3 previous = foot.Position;
                    float previousYaw = foot.Yaw;
                    float previousPitch = foot.Pitch;
                    bool wasPlanted = !foot.Swinging && Mathf.Abs(foot.Pitch) < .1f;
                    float phase = Mathf.Repeat(Phase + i * .5f, 1f);
                    Vector3 baseFoot = root + heading * (RestAnkle + foot.RestOffset * (1f + .26f * lateral));
                    Vector3 frontFoot = baseFoot + strideAxis * maxStride;
                    Vector3 backFoot = baseFoot - strideAxis * maxStride;
                    float liftCurve = 0f;
                    if (stairs != null)
                    {
                        PlaceOnStairs(foot, stairs, baseFoot, travelDirection, cycle, phase, stance, yaw);
                    }
                    else if (phase >= stance)
                    {
                        float t = Mathf.InverseLerp(stance, 1f, phase);
                        float weight = Mathf.SmoothStep(0f, 1f, t);
                        // Peak knee lift slightly before mid-swing for a natural pass-through fold.
                        liftCurve = Mathf.Sin(Mathf.Pow(t, .82f) * Mathf.PI);
                        foot.Position = Vector3.Lerp(backFoot, frontFoot, weight);
                        foot.Pitch = Mathf.SmoothStep(toeAngle, heelAngle, t);
                        foot.Yaw = Mathf.LerpAngle(foot.Yaw, yaw, Mathf.Min(1f, dt * 16f));
                        foot.Swinging = true;
                    }
                    else
                    {
                        if (foot.Swinging) FootPlanted = true;
                        float s = phase / stance;
                        // Cancel root travel during flat contact; keep heel strike and
                        // toe-off inside the leg's available reach.
                        float offset = Mathf.Clamp((.5f - s) * cycle * stance, -maxStride, maxStride);
                        foot.Position = baseFoot + strideAxis * offset;
                        float heelSettle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .22f, s));
                        float toePush = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.70f, 1f, s));
                        foot.Pitch = heelSettle * heelAngle + toePush * toeAngle;
                        foot.Yaw = yaw;
                        if (wasPlanted && s >= .22f && s <= .70f && Mathf.Abs(previous.y - baseFoot.y) < .012f)
                        {
                            // Keep the sole fixed through a change in heading until
                            // the hip has moved beyond the planted leg's reach.
                            Vector3 planted = Vector3.ProjectOnPlane(previous - baseFoot, Vector3.up);
                            foot.Position = baseFoot + Vector3.ClampMagnitude(planted, maxStride);
                            foot.Yaw = previousYaw;
                        }
                        foot.Swinging = false;
                    }
                    // A new camera-relative direction can reverse the target in a
                    // single frame. Pivot the boot gradually instead of teleporting.
                    // A change of direction can reverse the goal while the foot is in the air.
                    float limit = (foot.Swinging ? 2.10f : wasPlanted ? .82f : 1.16f) * distance;
                    Vector3 shift = Vector3.ProjectOnPlane(foot.Position - previous, Vector3.up);
                    if (shift.sqrMagnitude > limit * limit)
                        foot.Position += shift.normalized * limit - shift;
                    foot.Yaw = Mathf.MoveTowardsAngle(previousYaw, foot.Yaw, 540f * dt);
                    if (stairs != null) continue;
                    // Ease into the first stride and out of a partial stop. Keep the
                    // clearance calculation tied to the actual, rate-limited boot angle.
                    foot.Pitch = Mathf.MoveTowards(previousPitch, foot.Pitch * gaitBlend, 720f * dt);
                    // Match clearance to the active footwear geometry so both shoes and socks stay grounded.
                    float angle = Mathf.Abs(foot.Pitch) * Mathf.Deg2Rad;
                    float clearance;
                    if (poses.WearingShoes)
                    {
                        float edge = (foot.Pitch > 0f ? .198f : .062f) * BootLengthScale;
                        clearance = Mathf.Max(edge * Mathf.Sin(angle) + .096f * Mathf.Cos(angle),
                            (edge + .014f * BootLengthScale) * Mathf.Sin(angle) + .092f * Mathf.Cos(angle)) - .096f;
                    }
                    else
                    {
                        float innerZ = foot.Pitch > 0f ? .112f : .008f;
                        clearance = innerZ * Mathf.Sin(angle) + .050f * Mathf.Cos(angle) + .046f - .096f;
                    }
                    // Start the swing at the rolled sole height. Taking the maximum
                    // of the two heights would drag the toe until the lift caught up.
                    float lift = Mathf.Lerp(clearance, swingLift, liftCurve * gaitBlend);
                    foot.Position.y = Mathf.Max(baseFoot.y + clearance,
                        Mathf.MoveTowards(previous.y, baseFoot.y + lift, 4f * dt));
                }
                Mesh.name = Mathf.Abs(planar.x) > Mathf.Abs(planar.z) ? "Traveler (sidestep)"
                    : planar.z < 0f ? "Traveler (backstep)" : sprinting ? "Traveler (run)" : "Traveler (walk)";
            }
            else if (wasWalking || stopTime > 0f)
            {
                gaitBlend = Mathf.MoveTowards(gaitBlend, 0f, dt / StopDuration);
                runBlend = Mathf.MoveTowards(runBlend, 0f, dt / StopDuration);
                if (wasWalking)
                {
                    firstStoppingFoot = feet[0].Swinging ? 0 : 1;
                    if (!feet[0].Swinging && !feet[1].Swinging)
                    {
                        Vector3 left = feet[0].Position - (root + heading * (RestAnkle + feet[0].RestOffset));
                        Vector3 right = feet[1].Position - (root + heading * (RestAnkle + feet[1].RestOffset));
                        firstStoppingFoot = left.sqrMagnitude > right.sqrMagnitude ? 0 : 1;
                    }
                    foreach (var foot in feet)
                    {
                        foot.StopStart = foot.Position;
                        foot.StopStartYaw = foot.Yaw;
                        foot.StopStartPitch = foot.Pitch;
                        foot.Swinging = false;
                    }
                    wasWalking = false;
                    stopTime = StopDuration;
                }
                stopTime = Mathf.Max(0f, stopTime - dt);
                float progress = 2f * (1f - stopTime / StopDuration);
                for (int i = 0; i < feet.Length; i++)
                {
                    var foot = feet[i];
                    float t = Mathf.Clamp01(progress - (i == firstStoppingFoot ? 0f : 1f));
                    float weight = Mathf.SmoothStep(0f, 1f, t);
                    Vector3 standing = root + heading * (RestAnkle + foot.RestOffset);
                    float clearance = Mathf.Min(.048f, Vector3.Distance(foot.StopStart, standing) * .35f);
                    foot.Position = Vector3.Lerp(foot.StopStart, standing, weight) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * clearance);
                    foot.Yaw = Mathf.LerpAngle(foot.StopStartYaw, yaw, weight);
                    foot.Pitch = Mathf.Lerp(foot.StopStartPitch, 0f, weight);
                }
                hipDrop = Mathf.MoveTowards(hipDrop, 0f, dt * .5f);
                if (stopTime <= 0f)
                {
                    ResetTurn(yaw);
                    gaitBlend = runBlend = 0f;
                    RunTorso = Pose.identity;
                    return Breathe(dt, shoulderRecoil);
                }
                Mesh.name = "Traveler (settling)";
            }
            else
            {
                if (!canTurn || !Turn(root, yaw, dt)) return Breathe(dt, shoulderRecoil);
                Mesh.name = "Traveler (turn step)";
            }

            AnimateTorso(out Vector3 hips, shoulderRecoil);
            skeleton?.Begin(hips, RunTorso);
            if (VisualTrial.Motion)
            {
                exertion = Mathf.MoveTowards(exertion,runBlend,dt*.75f);
                hairSwing = Mathf.Lerp(hairSwing,.00165f*gaitBlend*Mathf.Sin(Phase*6.283f-.8f),1-Mathf.Exp(-17f*dt));
                foreach (var v in hair) vertices[v.index].x += hairSwing * v.weight;
                float crease = Mathf.Sin(Phase * Mathf.PI * 2f + .45f);
                foreach (var v in folds)
                {
                    float side = Mathf.Clamp(restVertices[v.index].x * 8f, -1f, 1f);
                    vertices[v.index].z += gaitBlend * v.weight * (1f + .58f * crease * side);
                }
                needsStandingTorso=true;
            }
            if (VisualTrial.Person && poses is ArenaModels.TravelerPoses { WearsPack: true })
            {
                // The harness stays against the shoulders. Only the volume behind it can lag.
                Vector3 target = gaitBlend * new Vector3(-.014f * Mathf.Sin(Phase * Mathf.PI * 2f),
                    .013f * Mathf.Cos(Phase * Mathf.PI * 4f), -.012f * runBlend);
                packOffset = VisualTrial.Motion
                    ? Vector3.SmoothDamp(packOffset, target, ref packVelocity, .075f, .42f, dt)
                    : Vector3.Lerp(packOffset, target, 1f - Mathf.Exp(-14f * dt));
                foreach (var v in pack) vertices[v.index] += packOffset * v.weight;
                needsStandingTorso = true;
            }
            Quaternion inverseBody = Quaternion.Inverse(body.rotation);
            for (int i = 0; i < feet.Length; i++)
            {
                var foot = feet[i];
                SkinLeg(i, hips, body.InverseTransformPoint(foot.Position),
                    inverseBody * Quaternion.Euler(foot.Pitch, foot.Yaw, 0f));
            }
            if (skeleton == null || !skeleton.Bake(Mesh)) UploadPose();
            return Mesh;
        }

        private Mesh Breathe(float dt, float shoulderRecoil)
        {
            // Idle uses the bind-pose mesh, so the last animated footprint is no longer valid.
            for (int i = 0; i < feet.Length; i++)
                solePoses[i] = new Pose(RestAnkle + feet[i].RestOffset + new Vector3(0, -.099f, .0485f), Quaternion.identity);
            if (shoulderRecoil > 0f)
            {
                breathRefresh = 0f;
                return PoseUpperBody(Quaternion.Euler(-shoulderRecoil, 0f, 0f), Quaternion.identity);
            }
            RunTorso = Pose.identity;
            if (!VisualTrial.Motion) return poses.Idle;
            exertion = Mathf.MoveTowards(exertion,0f,.23f*dt);
            breath += dt * Mathf.Lerp(1.75f,3.6f,exertion);
            packOffset = Vector3.SmoothDamp(packOffset, Vector3.zero, ref packVelocity, .10f, .42f, dt);
            // Idle breathing is slow. Skip duplicate skin uploads on high-refresh displays.
            if (breathRefresh > 0f && Time.time < breathRefresh && lastBreathFrame == Time.frameCount-1)
            {
                lastBreathFrame = Time.frameCount;
                return Mesh;
            }
            lastBreathFrame = Time.frameCount;
            breathRefresh = Time.time + 1f / 40f;
            float expand = (.5f-.5f*Mathf.Cos(breath)) * (.0035f+.006f*exertion);
            Array.Copy(restVertices,vertices,vertices.Length);
            Array.Copy(restNormals,normals,normals.Length);
            for (int i=0;i<poses.Legs[0].start;i++)
            {
                Vector3 p=restVertices[i];
                float weight = chestWeights[i];
                if (p.z < -.156f && p.y < .26f)
                    vertices[i] += packOffset * Mathf.InverseLerp(-.156f, -.27f, p.z);
                vertices[i].z += expand*weight;
                vertices[i].y += expand*weight*.27f;
            }
            UploadPose();
            needsStandingTorso=true;
            return Mesh;
        }
        private float breath;
        private int lastBreathFrame = -1;

        private void PlaceOnStairs(Foot foot, ArenaDistrict.VerticalAccess stairs, Vector3 origin,
            Vector3 direction, float cycle, float phase, float stance, float yaw)
        {
            // Choose a tread at mid-stance. Subtracting the distance already
            // travelled keeps that target fixed as the body passes over it.
            Vector3 plant = origin + direction * ((stance * .5f - phase) * cycle);
            Vector3 next = plant + direction * cycle;
            float toe = Mathf.Cos(yaw * Mathf.Deg2Rad) * .05f;
            plant.z = stairs.TreadCenter(plant.z) - toe;
            next.z = stairs.TreadCenter(next.z) - toe;
            plant.y = stairs.FloorY(plant.z + toe, false) + 1f + RestAnkle.y;
            next.y = stairs.FloorY(next.z + toe, false) + 1f + RestAnkle.y;
            if (foot.Swinging && phase < stance) FootPlanted = true;
            foot.Swinging = phase >= stance;
            foot.Yaw = yaw;
            foot.Pitch = 0f;
            float t = Mathf.InverseLerp(stance, 1f, phase);
            foot.Position = Vector3.Lerp(plant, next, Mathf.SmoothStep(0f, 1f, t));
            float clearance = Mathf.Sin(Mathf.PI * t);
            foot.Position.y += .21f * clearance;
            if (VisualTrial.Person && foot.Swinging)
            {
                // Raise the toe early on ascent and point it at the next tread on descent.
                float rise = Mathf.Clamp((next.y - plant.y) * 4f, -1f, 1f);
                foot.Pitch = (-9f * rise - 5f * Mathf.Cos(Mathf.PI * t)) * clearance;
            }
        }

        private void AnimateTorso(out Vector3 hips, float shoulderRecoil)
        {
            float stride = 2f * Mathf.PI * Phase;
            float walk = Mathf.Max(0f, gaitBlend - runBlend);
            float swing = Mathf.Cos(stride);
            float shift = Mathf.Sin(stride);
            // The left foot supports the first half-cycle. Shift weight over it at mid-stance.
            hips = body.InverseTransformVector(Vector3.down * hipDrop)
                + Vector3.right * ((.043f * runBlend - .035f * walk) * shift);
            // Forward lean moves the hip behind the root. Lower the pelvis only
            // as far as needed to reach the planted boot without lengthening a leg.
            if (wasWalking || stopTime > 0f)
            {
                float drop = 0f;
                foreach (var foot in feet)
                {
                    Vector3 delta = body.TransformPoint(RestHip + foot.RestOffset + hips) - foot.Position;
                    float vertical = Mathf.Sqrt(Mathf.Max(0f, MaxReach * MaxReach - delta.x * delta.x - delta.z * delta.z));
                    drop = Mathf.Max(drop, delta.y - vertical);
                }
                hips += body.InverseTransformVector(Vector3.down * Mathf.Min(.09f, drop));
            }
            int torsoEnd = poses.Legs[0].start;
            if (gaitBlend <= 0f && shoulderRecoil <= 0f)
            {
                RunTorso = Pose.identity;
                for (int i = 0; i < torsoEnd; i++)
                {
                    if (needsStandingTorso || pelvisWeights[i] > 0f)
                        vertices[i] = restVertices[i] + hips * pelvisWeights[i];
                    if (needsStandingTorso) normals[i] = restNormals[i];
                }
                needsStandingTorso = false;
                return;
            }
            // The chest turns against the advancing hip and moves the shoulders with it.
            needsStandingTorso = true;
            float bob = Mathf.Cos(2f * stride);
            RunTorso = new Pose(new Vector3(-shift * (.022f * walk + .032f * runBlend),
                -(.030f + .020f * bob) * walk - .023f * bob * runBlend, .035f * runBlend),
                Quaternion.Euler((5f + bob) * runBlend + .9f * bob * walk - shoulderRecoil,
                    chestLag * gaitBlend - swing * (8f * walk + 15f * runBlend), shift * (1.7f * walk - 5f * runBlend)));
            BendTorso(hips, torsoEnd);
        }

        internal Mesh PoseUpperBody(Quaternion turn, Quaternion head)
        {
            posingPhone = false;
            needsStandingTorso = true;
            RunTorso = new Pose(Vector3.zero, turn);
            int torsoEnd = poses.Legs[0].start;
            Array.Copy(restVertices, torsoEnd, vertices, torsoEnd, vertices.Length - torsoEnd);
            Array.Copy(restNormals, torsoEnd, normals, torsoEnd, normals.Length - torsoEnd);
            BendTorso(Vector3.zero, torsoEnd);
            return TurnHead(head);
        }

        internal Mesh TurnHead(Quaternion head)
        {
            needsStandingTorso = true;
            if (head != Quaternion.identity)
            {
                int torsoEnd = poses.Legs[0].start;
                Quaternion turn = RunTorso.rotation;
                Vector3 neck = Pivot + RunTorso.position + turn * (PhoneHeadPivot - Pivot);
                Quaternion relative = turn * head * Quaternion.Inverse(turn);
                for (int i = 0; i < torsoEnd; i++)
                {
                    float weight = HeadWeight(restVertices[i].y);
                    if (weight <= 0f) continue;
                    Vector3 point = vertices[i];
                    vertices[i] = Vector3.Lerp(point, neck + relative * (point - neck), weight);
                    normals[i] = Vector3.Lerp(normals[i], relative * normals[i], weight).normalized;
                }
            }
            UploadPose();
            return Mesh;
        }

        private void BendTorso(Vector3 hips, int torsoEnd)
        {
            Vector3 pivot = Pivot;
            for (int i = 0; i < torsoEnd; i++)
            {
                Vector3 rest = restVertices[i];
                Vector3 transformed = pivot + RunTorso.position + RunTorso.rotation * (rest - pivot);
                vertices[i] = rest + hips * pelvisWeights[i] + (transformed - rest) * torsoWeights[i];
                normals[i] = Vector3.Lerp(restNormals[i], RunTorso.rotation * restNormals[i], torsoWeights[i]).normalized;
            }
        }

        internal static readonly Vector3 PhoneHeadPivot = HeadPoint(Vector3.up * .31f);

        internal Mesh LookAtPhone(Quaternion head)
        {
            if (posingPhone && head == previousPhoneHead) return Mesh;
            if (!posingPhone)
            {
                Array.Copy(restVertices, vertices, vertices.Length);
                Array.Copy(restNormals, normals, normals.Length);
            }
            posingPhone = true;
            previousPhoneHead = head;
            needsStandingTorso = true;
            int torsoEnd = poses.Legs[0].start;
            for (int i = 0; i < torsoEnd; i++)
            {
                Vector3 rest = restVertices[i];
                float neckBlend = HeadWeight(rest.y);
                if (neckBlend == 0f) continue;
                vertices[i] = Vector3.Lerp(rest, PhoneHeadPivot + head * (rest - PhoneHeadPivot), neckBlend);
                normals[i] = Vector3.Lerp(restNormals[i], head * restNormals[i], neckBlend).normalized;
            }
            UploadPose();
            return Mesh;
        }

        internal static Pose RollHead(float tuck)
        {
            Vector3 neck = PhoneHeadPivot;
            Quaternion turn = Quaternion.Euler(54f * tuck, -10f * tuck, 0f);
            return new Pose(neck - turn * neck + new Vector3(.046f, -.065f, .045f) * tuck, turn);
        }

        internal Mesh Roll(float tuck, Quaternion rotation, out float groundOffset)
        {
            posingPhone = false;
            Mesh.name = "Traveler (shoulder roll)";
            needsStandingTorso = true;
            Vector3 hips = Vector3.down * (.075f * tuck);
            Vector3 torsoPivot = Pivot;
            Quaternion torso = Quaternion.Euler(RollTorsoPitch * tuck, 0f, 0f);
            Pose head = RollHead(tuck);
            int torsoEnd = poses.Legs[0].start;
            for (int i = 0; i < torsoEnd; i++)
            {
                Vector3 rest = restVertices[i];
                // Keep the face shell, ears and hair rigid together.
                float chin = HeadWeight(rest.y);
                Vector3 folded = head.position + head.rotation * rest;
                float bend = Mathf.SmoothStep(1f, 0f, pelvisWeights[i]);
                Vector3 point = Vector3.Lerp(rest, folded, chin);
                Vector3 normal = Vector3.Lerp(restNormals[i], head.rotation * restNormals[i], chin);
                vertices[i] = hips + Vector3.Lerp(point, torsoPivot + torso * (point - torsoPivot), bend);
                normals[i] = Vector3.Lerp(normal, torso * normal, bend).normalized;
            }
            for (int i = 0; i < feet.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 ankle = RestAnkle + feet[i].RestOffset;
                Vector3 tuckedAnkle = hips + new Vector3(side * .107f, -.545f, .13f + side * .055f);
                SkinLeg(i, hips, Vector3.Lerp(ankle, tuckedAnkle, tuck), Quaternion.Euler(36f * tuck, side * 7f * tuck, 0f));
            }

            float lowest = float.PositiveInfinity;
            foreach (Vector3 point in vertices) lowest = Mathf.Min(lowest, (rotation * point).y);
            // Body roots are one unit above the floor. Keep the tucked mesh on that floor as it rolls.
            // Allow for the loaded pack when its back panel faces the ground.
            float backDown = Mathf.Clamp01((rotation * torso * Vector3.forward).y);
            groundOffset = -1f - lowest + (poses is ArenaModels.TravelerPoses { WearsPack: true }
                ? .025f * backDown * backDown * tuck : 0f);
            UploadPose();
            return Mesh;
        }

        internal Mesh Climb(Vector3 leftAnkle, Vector3 rightAnkle, float contactWeight)
        {
            Vector3 left = Vector3.Lerp(RestAnkle + feet[0].RestOffset, leftAnkle, contactWeight);
            Vector3 right = Vector3.Lerp(RestAnkle + feet[1].RestOffset, rightAnkle, contactWeight);
            return PoseFeet("Traveler (ladder climb)", left, right, -8f * contactWeight);
        }

        internal static Pose LandingTorso(float weight) =>
            new(new Vector3(0f, -.49f, -.065f) * weight, Quaternion.Euler(66f * weight, 0f, 0f));

        private void FoldTorso(Pose torso)
        {
            posingPhone = false;
            needsStandingTorso = true;
            int end = poses.Legs[0].start;
            for (int i = 0; i < end; i++)
            {
                Vector3 rest = restVertices[i];
                float bend = Mathf.SmoothStep(1f, 0f, pelvisWeights[i]);
                vertices[i] = torso.position + Vector3.Lerp(rest, Pivot + torso.rotation * (rest - Pivot), bend);
                normals[i] = Vector3.Lerp(restNormals[i], torso.rotation * restNormals[i], bend).normalized;
            }
        }

        internal Mesh Crouch(float blend, float phase, float stride)
        {
            Vector3 hips = ArenaModels.CrouchTorsoOffset * blend;
            FoldTorso(new Pose(hips, Quaternion.Euler(ArenaModels.CrouchTorsoPitch * blend, 0f, 0f)));
            // Use the same phase as the arms and keep the support sole at floor height.
            float angle = phase * 2f * Mathf.PI;
            float swing = Mathf.Sin(angle) * stride;
            float lift = Mathf.Cos(angle);
            for (int i = 0; i < feet.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 step = new Vector3(side * .025f, Mathf.Max(0f, side * lift) * .08f * stride,
                    .02f + side * swing * .16f);
                SkinLeg(i, hips, RestAnkle + feet[i].RestOffset + step * blend, Quaternion.identity);
            }
            UploadPose();
            return Mesh;
        }

        internal Mesh Land(float weight, bool tripped = false)
        {
            Pose torso = LandingTorso(weight);
            FoldTorso(torso);
            // Stagger the feet around the supporting hand without rotating the soles into the floor.
            // A caught toe trails behind the hips while the other leg and the supporting palm brake the fall.
            Vector3 trailing = tripped ? new Vector3(-.08f, .12f, -.43f) : new Vector3(-.065f, 0, -.25f);
            SkinLeg(0, torso.position, RestAnkle + feet[0].RestOffset + trailing * weight,
                tripped ? Quaternion.Euler(48f * weight, 0, 0) : Quaternion.identity);
            SkinLeg(1, torso.position, RestAnkle + feet[1].RestOffset + new Vector3(.075f, 0, .09f) * weight, Quaternion.identity);
            UploadPose();
            return Mesh;
        }

        internal Mesh Jump(float speed)
        {
            float tuck = JumpFold(speed);
            Vector3 lead = RestAnkle + feet[0].RestOffset + new Vector3(-.045f, .33f, .21f) * tuck;
            Vector3 trail = RestAnkle + feet[1].RestOffset + new Vector3(.05f, .20f, -.20f) * tuck;
            return PoseFeet("Traveler (jump)", lead, trail, 25f * tuck);
        }

        internal static float JumpFold(float speed) =>
            Mathf.SmoothStep(1f, .10f, Mathf.InverseLerp(.20f, 1f, Mathf.Abs(speed)));

        internal Mesh Fall(float blend, float brace)
        {
            // Keep one knee high and extend the other leg to brace for landing.
            Vector3 left = RestAnkle + feet[0].RestOffset + new Vector3(-.10f, .27f - .13f * brace, .16f) * blend;
            Vector3 right = RestAnkle + feet[1].RestOffset + new Vector3(.095f, .08f + .08f * brace, -.16f + .19f * brace) * blend;
            return PoseFeet("Traveler (fall)", left, right, 18f * blend);
        }

        internal Mesh Vault(float tuck, float lead)
        {
            Vector3 left = RestAnkle + feet[0].RestOffset + new Vector3(-.08f, .48f, Mathf.Lerp(.03f, .32f, lead)) * tuck;
            Vector3 right = RestAnkle + feet[1].RestOffset + new Vector3(.05f, .51f, Mathf.Lerp(.39f, .11f, lead)) * tuck;
            return PoseFeet("Traveler (vault)", left, right, 22f * tuck);
        }

        internal Mesh CrossOpening(float t, bool doorway)
        {
            static float Lift(float t, float start, float peak, float lower, float end) =>
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, peak, t)) *
                (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lower, end, t)));
            float leftUp = Lift(t, .18f, .43f, .77f, 1f);
            float rightUp = Lift(t, .04f, .31f, .62f, .92f);
            float tuck = doorway ? .32f : .56f;
            float swing = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.46f, .85f, t));
            Vector3 left = RestAnkle + feet[0].RestOffset + new Vector3(-.055f, tuck, -.11f + .29f * swing) * leftUp;
            Vector3 right = RestAnkle + feet[1].RestOffset + new Vector3(.075f, tuck, .15f + .18f * swing) * rightUp;
            return PoseFeet(doorway ? "Traveler (breach)" : "Traveler (sill)", left, right, 22f * leftUp);
        }

        private Mesh PoseFeet(string pose, Vector3 left, Vector3 right, float anklePitch)
        {
            posingPhone = false;
            Mesh.name = pose;
            needsStandingTorso = true;
            int torsoEnd = poses.Legs[0].start;
            Array.Copy(restVertices, vertices, torsoEnd);
            Array.Copy(restNormals, normals, torsoEnd);
            Quaternion boot = Quaternion.Euler(anklePitch, 0f, 0f);
            SkinLeg(0, Vector3.zero, left, boot);
            SkinLeg(1, Vector3.zero, right, boot);
            UploadPose();
            return Mesh;
        }

        private void UploadPose()
        {
            Mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            Mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private bool Turn(Vector3 root, float yaw, float dt)
        {
            settledTime = Mathf.Abs(Mathf.DeltaAngle(previousTurnYaw, yaw)) < 9f * dt ? settledTime + dt : 0f;
            previousTurnYaw = yaw;
            if (turningFoot < 0)
            {
                float left = Mathf.DeltaAngle(feet[0].Yaw, yaw);
                float right = Mathf.DeltaAngle(feet[1].Yaw, yaw);
                float difference = Mathf.Max(Mathf.Abs(left), Mathf.Abs(right));
                if (difference <= .5f) return false;
                float threshold = settledTime > .12f ? .5f : 10f;
                if (difference >= threshold)
                {
                    turningFoot = Mathf.Abs(left - right) < .5f ? (left >= 0f ? 1 : 0)
                        : Mathf.Abs(left) > Mathf.Abs(right) ? 0 : 1;
                    turnStart = feet[turningFoot].Yaw;
                    turnEnd = Mathf.MoveTowardsAngle(turnStart, yaw, 65f);
                    turnTime = 0f;
                }
            }

            float lift = 0f;
            if (turningFoot >= 0)
            {
                turnTime = Mathf.Min(1f, turnTime + dt / TurnDuration);
                feet[turningFoot].Yaw = Mathf.LerpAngle(turnStart, turnEnd, Mathf.SmoothStep(0f, 1f, turnTime));
                float clearance = Mathf.Lerp(.022f, .085f, Mathf.InverseLerp(2f, 20f, Mathf.Abs(Mathf.DeltaAngle(turnStart, turnEnd))));
                lift = Mathf.Sin(turnTime * Mathf.PI) * clearance;
            }
            for (int i = 0; i < feet.Length; i++)
            {
                var foot = feet[i];
                foot.Position = root + RestAnkle + Quaternion.Euler(0f, foot.Yaw, 0f) * foot.RestOffset;
                if (i == turningFoot) foot.Position.y += lift;
            }
            if (turnTime >= 1f) turningFoot = -1;
            return true;
        }

        // Deform the pants across the hip and knee joints. Boots follow the foot rigidly.
        // Bake into the existing mesh so the custom visibility pass draws the same pose.
        private void SkinLeg(int side, Vector3 hips, Vector3 posedAnkle, Quaternion boot)
        {
            var offset = feet[side].RestOffset;
            Vector3 hip = RestHip + offset;
            Vector3 knee = RestKnee + offset;
            Vector3 ankle = RestAnkle + offset;
            Vector3 posedHip = hip + hips;
            Vector3 reach = posedAnkle - posedHip;
            float length = Mathf.Max(.001f, reach.magnitude);
            Vector3 axis = reach / length;
            if (length > MaxReach)
            {
                posedAnkle = posedHip + axis * MaxReach;
                length = MaxReach;
            }
            float solveLength = Mathf.Clamp(length, Shin - Thigh + .001f, MaxReach);
            float along = (Thigh * Thigh - Shin * Shin + solveLength * solveLength) / (2f * solveLength);
            Vector3 pole = VisualTrial.Motion ? new Vector3((side*2-1)*.07f,0,1) : Vector3.forward;
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis);
            bend = bend.sqrMagnitude > .0001f ? bend.normalized : Vector3.up;
            Vector3 posedKnee = posedHip + axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, Thigh * Thigh - along * along));
            Quaternion upper = Quaternion.FromToRotation(knee - hip, posedKnee - posedHip);
            Quaternion lower = Quaternion.FromToRotation(ankle - knee, posedAnkle - posedKnee);
            // Track the final solved rig, including heel lift and a shortened stride on stairs.
            Vector3 heel = boot * new Vector3(0, -.099f, -.052f);
            Vector3 toe = boot * new Vector3(0, -.099f, .149f);
            float support = Mathf.Clamp(.5f + (heel.y - toe.y) * 5f, .18f, .82f);
            solePoses[side] = new Pose(posedAnkle + Vector3.Lerp(heel, toe, support), boot);
            skeleton?.Leg(side,posedHip,upper,posedKnee,lower,posedAnkle,boot);
            float crease = VisualTrial.Motion ? Mathf.Clamp01(Quaternion.Angle(upper,lower)/70f) : 0f;
            var leg = poses.Legs[side];
            for (int i = leg.start; i < leg.boot; i++)
            {
                var weight = legWeights[i];
                Vector3 point = restVertices[i];
                Vector3 normal = restNormals[i];
                if (crease > 0f && Mathf.Abs(point.y - knee.y) < .094f)
                {
                    float alongKnee = point.y - knee.y;
                    float tension = crease * (1f - Mathf.Abs(alongKnee) / .094f);
                    float fold = alongKnee * 96f + (point.x - knee.x) * (side == 0 ? 17f : -17f);
                    point += normal * (.006f * tension * Mathf.Sin(fold) * (.68f - .32f * normal.z));
                    normal = (normal - Vector3.up * (.24f * tension * Mathf.Cos(fold))).normalized;
                }
                // Blend the cuff onto the boot joint so it stays closed at large side angles.
                vertices[i] = (point + hips) * (1f - weight.x - weight.y)
                    + (posedHip + upper * (point - hip)) * weight.x
                    + Vector3.Lerp(posedKnee + lower * (point - knee), posedAnkle + boot * (point - ankle), weight.z) * weight.y;
                normals[i] = (normal * (1f - weight.x - weight.y) + (upper * normal) * weight.x
                    + Vector3.Lerp(lower * normal, boot * normal, weight.z) * weight.y).normalized;
            }
            for (int i = leg.boot; i < leg.end; i++)
            {
                vertices[i] = posedAnkle + boot * (restVertices[i] - ankle);
                normals[i] = boot * restNormals[i];
            }
        }

        public void Dispose()
        {
            skeleton?.Dispose();
            Object.Destroy(Mesh);
        }
    }
}

using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        // A single deformable mesh keeps both loose boots in room space while the hips turn.
        internal sealed class WakeUpRig
        {
            internal const float Duration = 6.25f;
            internal readonly Mesh Mesh;
            internal float Pitch { get; private set; }
            internal Quaternion Head { get; private set; }
            internal Vector3 RightHand { get; private set; }
            internal Vector3 LeftHand { get; private set; }
            private readonly Vector3[] rest, restNormals, points, normals;
            private readonly (int leg, int sock, int boot, int end)[] parts = new (int, int, int, int)[2];
            private static readonly Vector3 Hip = TravelerRig.Pivot;

            internal WakeUpRig()
            {
                var model = new ModelBuilder { Sleepwear = true };
                AddTravelerTorso(model, wearPack: false);
                for (int i = 0; i < 2; i++)
                {
                    int leg = model.VertexCount;
                    model.Trousers(Vector3.zero, Vector3.down * .35f, Vector3.down * .7f);
                    int sock = model.VertexCount;
                    model.RoundedBox(0f, -.029f, .052f, .105f, .092f, .205f, Paint.Ivory, .04f);
                    model.RoundedBox(0f, .005f, 0f, .100f, .106f, .10f, Paint.Ivory, .04f);
                    int boot = model.VertexCount;
                    AddTravelerBoot(model, Vector3.zero);
                    parts[i] = (leg, sock, boot, model.VertexCount);
                }
                Mesh = model.Build("Traveler (waking up)");
                Mesh.MarkDynamic();
                rest = Mesh.vertices;
                restNormals = Mesh.normals;
                points = new Vector3[rest.Length];
                normals = new Vector3[rest.Length];
            }

            internal static Vector3 ShoeOrigin(ArenaDistrict.RestSpot bed) =>
                bed.EdgePosition + bed.EdgeForward * .585f + Vector3.up * (bed.StandPoint.y - bed.EdgePosition.y);

            private static float Ease(float time, float start, float end) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

            internal void Pose(Transform root, ArenaDistrict.RestSpot bed, float t)
            {
                float pull = Ease(t, .37f, 2.13f);
                float sit = Ease(t, .12f, 1.72f);
                float pivot = Ease(t, 1.73f, 2.85f);
                float scoot = Ease(t, 2.77f, 3.47f);
                float lower = Ease(t, 3.02f, 3.57f);
                float right = Ease(t, 3.62f, 4.30f), left = Ease(t, 4.43f, 5.11f);
                float rightDip = Mathf.Sin(right * Mathf.PI), leftDip = Mathf.Sin(left * Mathf.PI);
                float rise = Ease(t, 5.13f, 5.93f);
                float turn = Ease(t, 5.64f, Duration);
                bed.Blanket?.FoldDown(pull, Ease(t, 1.35f, 2.26f));

                // The bed is higher than the standing hip. Support the descent with both hands
                // and slide clear of the mattress before bringing the socked feet to the floor.
                Quaternion edge = Quaternion.LookRotation(bed.EdgeForward);
                Quaternion facing = Quaternion.LookRotation(bed.Forward);
                Vector3 pos = Vector3.Lerp(bed.Position, bed.EdgePosition, pivot);
                // The furniture anchors use the original seat height. Keep the pelvis on the mattress.
                pos += TravelerRig.SeatOffset;
                pos.y -= .066f * sit;
                pos += bed.EdgeForward * (.267f * scoot + .117f * (right + left) * .5f);
                pos += edge * Vector3.right * (.047f * (leftDip - rightDip));
                pos.y = Mathf.Lerp(pos.y, bed.StandPoint.y - .072f - .029f * (rightDip + leftDip), lower);
                pos = Vector3.Lerp(pos, bed.StandPoint, rise);
                Quaternion heading = Quaternion.Slerp(facing, edge, pivot * (1f - turn));
                Pose leftBoot = Boot(0), rightBoot = Boot(1);
                if (t >= 3.57f)
                {
                    // Settle the pelvis within reach of BOTH feet. Never stretch a leg to fit a planted shoe.
                    pos.y = Mathf.Min(pos.y, HipLimit(0, leftBoot, left));
                    pos.y = Mathf.Min(pos.y, HipLimit(1, rightBoot, right));
                }
                root.SetPositionAndRotation(pos, heading);

                // Stay bent over between shoes instead of standing up twice.
                float lean = Ease(t, 3.45f, 3.93f) * (1f - Ease(t, 5.04f, 5.74f));
                Pitch = -90f * (1f - sit) + 10f * (sit - rise)
                    + 13f * Mathf.Sin(pull * Mathf.PI) + 9f * Mathf.Sin(scoot * Mathf.PI)
                    + 25f * lean + 12f * (rightDip + leftDip);
                Quaternion torso = Quaternion.Euler(Pitch, 0f, 0f);
                // Lead with the chin, glance towards the bed edge, then follow each foot.
                float lookDown = Ease(t, .04f, .59f) * (1f - Ease(t, 5.15f, 5.94f));
                float glance = Ease(t, 1.33f, 1.9f) * (1f - pivot);
                Head = Quaternion.Euler(21f * lookDown - 7f * lean - 4f * (rightDip + leftDip),
                    -26f * glance + 10f * (rightDip - leftDip), 0f);
                PoseTorso(torso);
                LeftHand = PoseSide(0, leftBoot, left, leftDip);
                RightHand = PoseSide(1, rightBoot, right, rightDip);
                Mesh.SetVertices(points);
                Mesh.SetNormals(normals);
                Mesh.RecalculateBounds();

                Pose Boot(int i)
                {
                    float side = i == 0 ? -1f : 1f;
                    float step = i == 1 ? Ease(t, 5.32f, 5.78f) : Ease(t, 5.8f, 6.24f);
                    Vector3 loose = ShoeOrigin(bed) + edge * new Vector3(side * .12f, -.935f, i * .03f);
                    Vector3 worn = bed.StandPoint + facing * new Vector3(side * .09f, -.931f, .065f);
                    Vector3 arc = i == 0 ? bed.EdgeForward * .072f - bed.Forward * .06f : bed.Forward * .048f;
                    return new Pose(Vector3.Lerp(loose, worn, step) + (arc + Vector3.up * .065f) * Mathf.Sin(step * Mathf.PI),
                        Quaternion.Slerp(edge, facing, step));
                }

                Vector3 AnkleTarget(Pose boot, float slip)
                {
                    // Clear the heel first, then point the toes down into the collar.
                    float lift = Ease(slip, 0f, .38f) * (1f - Ease(slip, .52f, 1f));
                    Vector3 offset = new(0f, Mathf.Lerp(.010f, .031f, slip) + .158f * lift,
                        Mathf.Lerp(-.326f, -.065f, Ease(slip, .16f, .82f)));
                    return boot.position + boot.rotation * offset;
                }

                Vector3 HipJoint(int i) => new((i == 0 ? -1f : 1f) * Mathf.Lerp(.106f, .09f, rise), TravelerRig.HipY, 0f);

                float HipLimit(int i, Pose boot, float slip)
                {
                    Vector3 hip = heading * HipJoint(i);
                    Vector3 target = AnkleTarget(boot, slip);
                    Vector3 delta = target - (pos + hip);
                    float reach = TravelerRig.MaxReach;
                    float height = Mathf.Sqrt(Mathf.Max(0f, reach * reach - delta.x * delta.x - delta.z * delta.z));
                    return target.y + height - hip.y;
                }

                Vector3 PoseSide(int i, Pose boot, float slip, float dip)
                {
                    float side = i == 0 ? -1f : 1f;
                    var part = parts[i];
                    Quaternion shoeRotation = Quaternion.Inverse(heading) * boot.rotation;
                    Rigid(part.boot, part.end, root.InverseTransformPoint(boot.position), shoeRotation);

                    Vector3 hip = HipJoint(i);
                    float tuck = Ease(t, 1.54f, 2.17f);
                    float swing = Ease(t, 2.22f + i * .08f, 2.94f + i * .08f);
                    Vector3 onBed = new(hip.x, hip.y - .02f + .115f * tuck, .710f - .13f * tuck);
                    Vector3 dangling = new(hip.x, hip.y - .37f, .35f);
                    Vector3 ankle = Vector3.Lerp(onBed, dangling, swing);
                    ankle = Vector3.Lerp(ankle, root.InverseTransformPoint(AnkleTarget(boot, slip)), Ease(t, 2.95f, 3.57f));
                    Vector3 knee = SolveKnee(hip, ref ankle);
                    Leg(part.leg, part.sock, hip, knee, ankle);
                    Quaternion sockRotation = Quaternion.Slerp(Quaternion.Euler(-90f + 38f * tuck, 0f, 0f),
                        shoeRotation * Quaternion.Euler(19f * dip, 0f, 0f), swing);
                    Rigid(part.sock, part.boot, ankle, sockRotation, 1f - Ease(slip, .78f, .97f));

                    Vector3 wrist = new(side * .28f, -.38f, -.04f);
                    if (t < 2f && bed.Blanket != null)
                    {
                        Vector3 hem = root.InverseTransformPoint(bed.Furniture.transform.TransformPoint(bed.Blanket.Grip(i)));
                        wrist = Vector3.Lerp(wrist, hem + new Vector3(0f, .014f, -.02f), Ease(t, 0f, .34f));
                    }
                    Vector3 brace = new(side * .322f, bed.Furniture.transform.position.y + .77f - pos.y, -.072f - .178f * scoot);
                    wrist = Vector3.Lerp(wrist, brace, Ease(t, 1.26f, 1.96f));
                    Vector3 onKnee = knee + new Vector3(side * .076f, .066f, -.035f);
                    float release = Ease(t, 3.34f, 3.72f);
                    wrist = Vector3.Lerp(wrist, onKnee, release);
                    wrist.x += side * .064f * Mathf.Sin(release * Mathf.PI);
                    wrist = Vector3.Lerp(wrist, ankle + new Vector3(side * .08f, .096f, 0f), dip);
                    wrist = Vector3.Lerp(wrist, new Vector3(side * TravelerRig.RestWristX, TravelerRig.WristY, .055f), rise);
                    Vector3 shoulder = Hip + torso * new Vector3(side * .192f, .568f, 0f);
                    return shoulder + Vector3.ClampMagnitude(wrist - shoulder, .60f);
                }
            }

            private void PoseTorso(Quaternion torso)
            {
                Vector3 neck = TravelerRig.PhoneHeadPivot;
                for (int i = 0; i < parts[0].leg; i++)
                {
                    Vector3 point = rest[i];
                    float chin = TravelerRig.HeadWeight(point.y);
                    point = Vector3.Lerp(point, neck + Head * (point - neck), chin);
                    points[i] = Hip + torso * (point - Hip);
                    normals[i] = torso * Vector3.Lerp(restNormals[i], Head * restNormals[i], chin).normalized;
                }
            }

            private static Vector3 SolveKnee(Vector3 hip, ref Vector3 ankle)
            {
                Vector3 reach = Vector3.ClampMagnitude(ankle - hip, TravelerRig.MaxReach);
                ankle = hip + reach;
                float length = reach.magnitude;
                Vector3 axis = reach / length;
                float a = TravelerRig.Thigh, b = TravelerRig.Shin;
                float along = (a * a - b * b + length * length) / (2f * length);
                // The bend points up in bed and forward when standing, without a pole flip.
                Vector3 bend = Vector3.ProjectOnPlane(Vector3.up + Vector3.forward, axis).normalized;
                return hip + axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            }

            private void Rigid(int start, int end, Vector3 origin, Quaternion rotation, float scale = 1f)
            {
                for (int i = start; i < end; i++)
                {
                    points[i] = origin + rotation * (rest[i] * scale);
                    normals[i] = rotation * restNormals[i];
                }
            }

            private void Leg(int start, int end, Vector3 hip, Vector3 knee, Vector3 ankle)
            {
                // The template has two straight 35 cm sections. Rotate the knee ring halfway.
                Quaternion upper = Quaternion.FromToRotation(Vector3.down, knee - hip);
                Quaternion lower = Quaternion.FromToRotation(Vector3.down, ankle - knee);
                Quaternion joint = Quaternion.Slerp(upper, lower, .5f);
                for (int i = start; i < end; i++)
                {
                    float u = -rest[i].y / .35f;
                    Quaternion rotation = Mathf.Abs(u - 1f) < .001f ? joint : u < 1f ? upper : lower;
                    Vector3 center = u < 1f ? Vector3.LerpUnclamped(hip, knee, u) : Vector3.LerpUnclamped(knee, ankle, u - 1f);
                    points[i] = center + rotation * new Vector3(rest[i].x, 0f, rest[i].z);
                    normals[i] = rotation * restNormals[i];
                }
            }
        }
    }
}

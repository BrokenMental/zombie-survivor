using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        // Plant each socked foot in room space while the hips turn toward the balcony.
        internal sealed class WakeUpRig
        {
            internal const float Duration = 4.92f;
            internal const float SeatedAt = 3.02f;
            internal readonly Mesh Mesh;
            internal float Pitch { get; private set; }
            internal Quaternion Head { get; private set; }
            internal int Gaze { get; private set; }
            internal Vector3 RightHand { get; private set; }
            internal Vector3 LeftHand { get; private set; }
            private readonly Vector3[] rest, restNormals, points, normals;
            private readonly (int leg, int sock, int end)[] parts = new (int, int, int)[2];
            private static readonly Vector3 Hip = TravelerRig.Pivot;

            internal WakeUpRig()
            {
                var model = new ModelBuilder { Worn = Clothing.None };
                AddTravelerTorso(model, wearPack: false);
                for (int i = 0; i < 2; i++)
                {
                    int leg = model.VertexCount;
                    model.Trousers(Vector3.zero, Vector3.down * .35f, Vector3.down * .7f);
                    int sock = model.VertexCount;
                    AddSock(model, Vector3.zero);
                    parts[i] = (leg, sock, model.VertexCount);
                }
                Mesh = model.Build("Traveler (waking up)");
                Mesh.MarkDynamic();
                rest = Mesh.vertices;
                restNormals = Mesh.normals;
                points = new Vector3[rest.Length];
                normals = new Vector3[rest.Length];
            }

            private static float Ease(float time, float start, float end) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

            internal void Pose(Transform root, ArenaDistrict.RestSpot bed, float t, float scan)
            {
                float pull = Ease(t, .37f, 2.13f);
                float sit = Ease(t, .12f, 1.72f);
                float pivot = Ease(t, 1.73f, 2.85f);
                float scoot = Ease(t, 2.77f, 3.47f);
                float lower = Ease(t, 3.02f, 3.57f);
                float rise = Ease(t, 3.56f, 4.73f);
                float turn = Ease(t, 3.91f, Duration);
                bed.Blanket?.FoldDown(pull, Ease(t, 1.35f, 2.26f));

                // The bed is higher than the standing hip. Support the descent with both hands
                // and slide clear of the mattress before bringing the socked feet to the floor.
                Quaternion edge = Quaternion.LookRotation(bed.EdgeForward);
                Quaternion facing = Quaternion.LookRotation(bed.Forward);
                Vector3 pos = Vector3.Lerp(bed.Position, bed.EdgePosition, pivot);
                // The furniture anchors use the original seat height. Keep the pelvis on the mattress.
                pos += TravelerRig.SeatOffset;
                pos.y -= .066f * sit;
                pos += bed.EdgeForward * (.267f * scoot);
                pos.y = Mathf.Lerp(pos.y, bed.StandPoint.y - .072f, lower);
                pos = Vector3.Lerp(pos, bed.StandPoint, rise);
                Quaternion window = Quaternion.LookRotation(-bed.Forward);
                Quaternion heading = Quaternion.Slerp(Quaternion.Slerp(facing, edge, pivot), window, turn);
                Pose left = Foot(0), right = Foot(1);
                if (t >= 3.57f)
                    pos.y = Mathf.Min(pos.y, Mathf.Min(HipLimit(0, left), HipLimit(1, right)));
                root.SetPositionAndRotation(pos, heading);

                Pitch = -90f * (1f - sit) + 10f * (sit - rise)
                    + 13f * Mathf.Sin(pull * Mathf.PI) + 9f * Mathf.Sin(scoot * Mathf.PI);
                Quaternion torso = Quaternion.Euler(Pitch, 0f, 0f);
                float lookDown = Ease(t, .04f, .59f) * (1f - Ease(t, 3.51f, 4.46f));
                float glance = Ease(t, 1.33f, 1.9f) * (1f - pivot);
                // Hold the braced pose while looking from the window to the desk and floor.
                float seated = 1f - Ease(t, SeatedAt, SeatedAt + .48f);
                if (VisualTrial.Stage >= 4)
                {
                    Gaze = seated < .5f || scan <= 0f ? 0 : scan < .43f ? 1 : scan >= .87f && scan < 1.43f ? 2
                        : scan >= 1.88f && scan < 2.26f ? 3 : 0;
                    scan = Mathf.Max(0f, scan - .08f);
                }
                float glanceLeft = Ease(scan, 0f, .62f);
                float glanceRight = Ease(scan, .87f, 1.65f);
                float settle = Ease(scan, 1.88f, 2.48f);
                float scanYaw = -46f * glanceLeft + 90f * glanceRight - 31f * settle;
                float scanPitch = -18f * glanceLeft + 10f * glanceRight + 4f * settle;
                Head = Quaternion.Euler(21f * lookDown + scanPitch * seated,
                    -26f * glance - 18f * Mathf.Sin(turn * Mathf.PI) + scanYaw * seated,
                    -6f * settle * seated);
                PoseTorso(torso);
                LeftHand = PoseSide(0, left);
                RightHand = PoseSide(1, right);
                Mesh.SetVertices(points);
                Mesh.SetNormals(normals);
                Mesh.RecalculateBounds();

                Pose Foot(int i)
                {
                    float side = i == 0 ? -1f : 1f;
                    float step = i == 1 ? Ease(t, 3.65f, 4.27f) : Ease(t, 4.28f, Duration);
                    Vector3 initial = bed.EdgePosition + edge * new Vector3(side * .106f, 0f, .345f);
                    initial.y = bed.StandPoint.y - .90f;
                    Vector3 final = bed.StandPoint + window * new Vector3(side * .09f, -.90f, 0f);
                    return new Pose(Vector3.Lerp(initial, final, step) + Vector3.up * (.066f * Mathf.Sin(step * Mathf.PI)),
                        Quaternion.Slerp(edge, window, step));
                }

                Vector3 HipJoint(int i) => new((i == 0 ? -1f : 1f) * Mathf.Lerp(.106f, .09f, rise), TravelerRig.HipY, 0f);

                float HipLimit(int i, Pose foot)
                {
                    Vector3 hip = heading * HipJoint(i);
                    Vector3 target = foot.position;
                    Vector3 delta = target - (pos + hip);
                    float reach = TravelerRig.MaxReach;
                    float height = Mathf.Sqrt(Mathf.Max(0f, reach * reach - delta.x * delta.x - delta.z * delta.z));
                    return target.y + height - hip.y;
                }

                Vector3 PoseSide(int i, Pose foot)
                {
                    float side = i == 0 ? -1f : 1f;
                    var part = parts[i];
                    Quaternion footRotation = Quaternion.Inverse(heading) * foot.rotation;

                    Vector3 hip = HipJoint(i);
                    float tuck = Ease(t, 1.54f, 2.17f);
                    float swing = Ease(t, 2.22f + i * .08f, 2.94f + i * .08f);
                    Vector3 onBed = new(hip.x, hip.y - .02f + .115f * tuck, .710f - .13f * tuck);
                    Vector3 dangling = new(hip.x, hip.y - .37f, .35f);
                    Vector3 ankle = Vector3.Lerp(onBed, dangling, swing);
                    ankle = Vector3.Lerp(ankle, root.InverseTransformPoint(foot.position), Ease(t, 2.95f, 3.57f));
                    Vector3 knee = SolveKnee(hip, ref ankle);
                    Leg(part.leg, part.sock, hip, knee, ankle);
                    Quaternion sockRotation = Quaternion.Slerp(Quaternion.Euler(-90f + 38f * tuck, 0f, 0f),
                        footRotation, swing);
                    Rigid(part.sock, part.end, ankle, sockRotation);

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

            private void Rigid(int start, int end, Vector3 origin, Quaternion rotation)
            {
                for (int i = start; i < end; i++)
                {
                    points[i] = origin + rotation * rest[i];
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

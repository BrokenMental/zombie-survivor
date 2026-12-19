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
            internal Vector3 RightHand { get; private set; }
            internal Vector3 LeftHand { get; private set; }
            private readonly Vector3[] rest, restNormals, points, normals;
            private readonly (int leg, int sock, int boot, int end)[] parts = new (int, int, int, int)[2];
            private static readonly Vector3 Hip = Vector3.down * .36f;

            internal WakeUpRig()
            {
                var model = new ModelBuilder();
                AddTravelerTorso(model, lying: true);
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
                bed.EdgePosition + bed.EdgeForward * .51f + Vector3.up * (bed.StandPoint.y - bed.EdgePosition.y);

            private static float Ease(float time, float start, float end) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

            internal void Pose(Transform root, ArenaDistrict.RestSpot bed, float t)
            {
                float pull = Ease(t, .28f, 1.48f);
                float sit = Ease(t, .22f, 1.82f);
                float pivot = Ease(t, 1.62f, 2.84f);
                float rise = Ease(t, 4.94f, 5.84f);
                float turn = Ease(t, 5.64f, Duration);
                float right = Ease(t, 3f, 3.77f), left = Ease(t, 3.89f, 4.66f);
                float rightDip = Mathf.Sin(right * Mathf.PI), leftDip = Mathf.Sin(left * Mathf.PI);
                float lean = Ease(t, 4.66f, 5.04f) * (1f - Ease(t, 5.04f, 5.78f));
                bed.Blanket?.FoldDown(pull, Ease(t, 1.34f, 1.84f));

                Vector3 seat = bed.EdgePosition + bed.EdgeForward * .105f - Vector3.up * .065f;
                Vector3 pos = Vector3.Lerp(bed.Position, seat, pivot);
                pos.y -= .064f * (sit - pivot);
                pos = Vector3.Lerp(pos, bed.StandPoint, rise);
                Quaternion edge = Quaternion.LookRotation(bed.EdgeForward);
                Quaternion facing = Quaternion.LookRotation(bed.Forward);
                root.SetPositionAndRotation(pos, Quaternion.Slerp(facing, edge, pivot * (1f - turn)));

                Pitch = -90f * (1f - sit) + 9f * (sit - rise) + 36f * (rightDip + leftDip) + 19f * lean;
                Quaternion torso = Quaternion.Euler(Pitch, 0f, 0f);
                Rigid(0, parts[0].leg, Hip - torso * Hip, torso);
                LeftHand = PoseSide(0, left, leftDip);
                RightHand = PoseSide(1, right, rightDip);
                Mesh.SetVertices(points);
                Mesh.SetNormals(normals);
                Mesh.RecalculateBounds();

                Vector3 PoseSide(int i, float slip, float dip)
                {
                    float side = i == 0 ? -1f : 1f;
                    var part = parts[i];
                    // Plant each boot until the corresponding foot takes a short step towards the TV.
                    float step = i == 1 ? Ease(t, 5.32f, 5.83f) : Ease(t, 5.74f, 6.24f);
                    Vector3 loose = ShoeOrigin(bed) + edge * new Vector3(side * .12f, -.935f, i * .03f);
                    Vector3 worn = bed.StandPoint + facing * new Vector3(side * .09f, -.931f, .065f);
                    // Turn on the right foot, swinging the left toe around the planted heel.
                    Vector3 arc = i == 0 ? bed.EdgeForward * .095f - bed.Forward * .085f : bed.Forward * .048f;
                    Vector3 boot = root.InverseTransformPoint(Vector3.Lerp(loose, worn, step)
                        + (arc + Vector3.up * .065f) * Mathf.Sin(step * Mathf.PI));
                    Quaternion shoeRotation = Quaternion.Inverse(root.rotation) * Quaternion.Slerp(edge, facing, step);
                    Rigid(part.boot, part.end, boot, shoeRotation);

                    float drop = Ease(t, 2.22f + i * .09f, 2.91f + i * .09f);
                    float tuck = Ease(t, 1.38f, 2.15f);
                    float x = side * .11f;
                    Vector3 ankle = new(x, -.40f + .13f * tuck, .74f - .19f * tuck);
                    Vector3 opening = boot + shoeRotation * new Vector3(0f, .031f, -.065f);
                    Vector3 foot = opening + new Vector3(0f, .077f * (1f - slip) + .105f * dip, -.185f * (1f - slip));
                    ankle = Vector3.Lerp(ankle, foot, drop);
                    Quaternion sockRotation = Quaternion.Slerp(Quaternion.Euler(-90f + 42f * tuck, 0f, 0f),
                        shoeRotation * Quaternion.Euler(26f * dip, 0f, 0f), drop);
                    Rigid(part.sock, part.boot, ankle, sockRotation, 1f - Ease(slip, .72f, .96f));
                    Vector3 hip = new(side * Mathf.Lerp(.106f, .09f, rise), -.37f, 0f);
                    Vector3 knee = new(x, -.37f + .235f * tuck, .38f - .05f * tuck);
                    knee = Vector3.Lerp(knee, new Vector3(x, -.55f + .075f * dip, .33f), drop);
                    knee = Vector3.Lerp(knee, new Vector3(hip.x, -.62f, .045f), rise);
                    Leg(part.leg, part.sock, hip, knee, ankle);

                    Vector3 wrist = Vector3.Lerp(new Vector3(side * .28f, -.38f, -.04f),
                        new Vector3(side * .235f, -.19f, -.245f), Ease(t, 0f, .32f));
                    wrist += new Vector3(0f, .17f * Mathf.Sin(pull * Mathf.PI), .84f * pull);
                    wrist = Vector3.Lerp(wrist, new Vector3(side * .32f, -.465f, -.085f), Ease(t, 1.22f, 1.99f));
                    wrist = Vector3.Lerp(wrist, new Vector3(side * .165f, -.45f, .24f), Ease(t, 2.35f, 3f));
                    wrist += new Vector3(0f, -.335f * dip, .07f * dip);
                    wrist = Vector3.Lerp(wrist, new Vector3(side * .28f, -.36f, .055f), rise);
                    Vector3 shoulder = Hip + torso * new Vector3(side * .192f, .568f, 0f);
                    return shoulder + Vector3.ClampMagnitude(wrist - shoulder, .60f);
                }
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

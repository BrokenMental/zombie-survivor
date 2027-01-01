using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    internal sealed class TravelerArms : IDisposable
    {
        internal const int Sides = 18;
        internal static Vector3 Socket(float side) =>
            new(side * (TravelerRig.Shoulder.x - .069f), TravelerRig.ShoulderY - .009f, .004f);
        private const int CuffStart = 15;
        private static readonly float[] SleeveRadii =
        {
            .044f, .056f, .059f, .057f, .054f, .052f, .051f, .053f, .051f, .050f,
            .049f, .046f, .044f, .046f, .041f, .041f, .042f, .036f, .030f
        };
        private static readonly float[] BareArmRadii =
        {
            .059f, .065f, .061f, .056f, .053f, .048f, .043f, .044f, .046f, .047f,
            .044f, .038f, .035f, .033f, .031f, .031f, .030f, .028f, .028f
        };
        private bool bareArms;
        internal static int SleeveVertexCount => SleeveRadii.Length * Sides;
        private static readonly Vector2[] Circle = BuildCircle();
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Vector3[] positions;
        private readonly Vector3[] normals;
        private readonly Vector3[] handVertices;
        private const float PalmDepth = .028f;
        private Vector3 plantAnchor;
        // Leave room for the sleeve when the forearm is nearly parallel to the floor.
        private const float WristRise = .012f;
        internal const float PalmOnGround = -1f + PalmDepth + WristRise;
        private Vector2 previousPlant;
        internal Vector3 SupportWrist(float side, float weight)
        {
            var wrist = new Vector3(side * .295f, PalmOnGround, .435f);
            if (weight < .999f) return wrist;
            // Hold the palm still through the compression plateau, within arm reach.
            Transform root = Filter.transform;
            if ((side > 0f ? previousPlant.x : previousPlant.y) < .999f) plantAnchor = root.TransformPoint(wrist);
            Vector3 correction = root.InverseTransformPoint(plantAnchor) - wrist;
            correction.y = 0f;
            return wrist + Vector3.ClampMagnitude(correction, .12f);
        }
        private readonly Vector3[] handNormals;
        private readonly Vector3[] graspVertices;
        private readonly Vector3[] graspNormals;
        private Vector2 previousGrasp;
        private readonly Vector3[] gripVertices;
        private readonly Vector3[] gripNormals;
        private readonly int armVertexCount;
        private Vector3 previousRight, previousLeft, previousOffset;
        private float previousRecoil = -1f, previousPitch, previousGrip, previousYawn, folded;
        private Quaternion previousTorsoTurn = Quaternion.identity;
        private Quaternion previousGripRotation;

        internal MeshFilter Filter { get; }

        private readonly bool driver;
        private readonly bool roundShoulders;

        internal TravelerArms(Transform body, Material material, bool dockWorker = false, bool driving = false)
        {
            driver = driving;
            roundShoulders = VisualTrial.Forms && !dockWorker && !driving;
            var armObject = new GameObject("Traveler arms", typeof(MeshFilter), typeof(MeshRenderer));
            armObject.transform.SetParent(body, false);
            Filter = armObject.GetComponent<MeshFilter>();
            renderer = armObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mesh = new Mesh { name = "Traveler arms" };
            mesh.MarkDynamic();

            var hand = dockWorker ? ArenaModels.SurvivorHand() : ArenaModels.TravelerHand();
            handVertices = hand.vertices;
            handNormals = hand.normals;
            int[] handIndices = hand.triangles;
            Vector2[] handPalette = hand.uv;
            UnityEngine.Object.Destroy(hand);
            if (!dockWorker)
            {
                var grasp = ArenaModels.TravelerHand(grasp: true);
                graspVertices = grasp.vertices;
                graspNormals = grasp.normals;
                UnityEngine.Object.Destroy(grasp);
                var grip = ArenaModels.TravelerPhoneGrip();
                gripVertices = grip.vertices;
                gripNormals = grip.normals;
                Debug.Assert(gripVertices.Length == handVertices.Length, "Phone grip and relaxed hand topology differ");
                UnityEngine.Object.Destroy(grip);
            }
            var palette = new System.Collections.Generic.List<Vector2>();
            var indices = new System.Collections.Generic.List<int>();
            for (int arm = 0; arm < 2; arm++)
            {
                int first = palette.Count;
                for (int ring = 0; ring < SleeveRadii.Length; ring++)
                {
                    for (int edge = 0; edge < Sides; edge++)
                    {
                        palette.Add(dockWorker ? ArenaModels.DockSleeveUv(ring, ring >= CuffStart) : ArenaModels.TravelerSleeveUv(ring >= CuffStart,
                            (Circle[edge].x + 1f) * .5f, ring / (float)(SleeveRadii.Length - 1)));
                        if (ring == 0 || ring == CuffStart) continue;
                        int a = first + (ring - 1) * Sides + edge;
                        int b = first + (ring - 1) * Sides + (edge + 1) % Sides;
                        indices.Add(a);
                        indices.Add(b);
                        indices.Add(a + Sides);
                        indices.Add(b);
                        indices.Add(b + Sides);
                        indices.Add(a + Sides);
                    }
                }
                for (int index = 0; index < handIndices.Length; index += 3)
                {
                    indices.Add(palette.Count + handIndices[index]);
                    indices.Add(palette.Count + handIndices[index + (arm == 0 ? 1 : 2)]);
                    indices.Add(palette.Count + handIndices[index + (arm == 0 ? 2 : 1)]);
                }
                palette.AddRange(handPalette);
            }
            armVertexCount = palette.Count / 2;
            positions = new Vector3[palette.Count];
            normals = new Vector3[palette.Count];
            mesh.vertices = positions;
            sleevePalette = palette.ToArray();
            mesh.SetUVs(0, palette);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3.2f);
            Filter.sharedMesh = mesh;
            Pose(new Vector3(TravelerRig.RestWristX, TravelerRig.WristY, .055f), new Vector3(-TravelerRig.RestWristX, TravelerRig.WristY, .055f), 0f, true);
        }

        private readonly Vector2[] sleevePalette;

        internal void SetSleepwear(bool enabled)
        {
            bareArms = enabled;
            previousRight = Vector3.positiveInfinity;
            if (!enabled) { mesh.uv = sleevePalette; return; }
            var uv = (Vector2[])sleevePalette.Clone();
            for (int arm = 0; arm < 2; arm++)
                for (int i = 0; i < SleeveVertexCount; i++)
                    uv[arm * armVertexCount + i] = ArenaModels.SkinUv(
                        (Circle[i % Sides].x + 1f) * .5f, 1f - (i / Sides) / (float)(SleeveRadii.Length - 1));
            mesh.uv = uv;
        }

        internal void Pose(Vector3 rightWrist, Vector3 leftWrist, float recoil, bool visible,
            float torsoPitch = 0f, Vector3 torsoOffset = default, Quaternion? torsoTurn = null,
            float phoneGrip = 0f, Quaternion gripRotation = default, float yawn = 0f, Vector2 grasp = default, Vector2 plant = default, float fold = 0f)
        {
            renderer.forceRenderingOff = !visible;
            Quaternion turn = torsoTurn ?? Quaternion.identity;
            if (!visible || (rightWrist == previousRight && leftWrist == previousLeft
                && recoil == previousRecoil && torsoPitch == previousPitch && torsoOffset == previousOffset
                && fold == folded && plant == previousPlant && turn == previousTorsoTurn && grasp == previousGrasp && phoneGrip == previousGrip && yawn == previousYawn
                && (phoneGrip == 0f || gripRotation == previousGripRotation))) return;
            folded = fold;
            previousRight = rightWrist;
            previousLeft = leftWrist;
            previousRecoil = recoil;
            previousPitch = torsoPitch;
            previousOffset = torsoOffset;
            previousTorsoTurn = turn;
            previousGrasp = grasp;
            previousGrip = phoneGrip;
            previousPlant = plant;
            previousYawn = yawn;
            previousGripRotation = gripRotation;
            Quaternion torso = Quaternion.Euler(-29f * recoil + torsoPitch, 0f, 12f * recoil) * turn;
            WriteArm(rightWrist, 1f, torso, torsoOffset, 0, grasp.x, phoneGrip, gripRotation, yawn, plant.x);
            WriteArm(leftWrist, -1f, torso, torsoOffset, armVertexCount, grasp.y, 0f, default, 0f, plant.y);
            if (driver)
            {
                for (int side=0;side<2;side++)
                    for (int i=side*armVertexCount+SleeveVertexCount;i<(side+1)*armVertexCount;i++)
                        positions[i] = CarCabin.FitGrip(positions[i]);
            }
            mesh.SetVertices(positions, 0, positions.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private void WriteArm(Vector3 wrist, float side, Quaternion torso, Vector3 torsoOffset, int start,
            float grasp, float phoneGrip, Quaternion gripRotation, float yawn, float plant)
        {
            var shoulder = Vector3.Scale(TravelerRig.Shoulder, new Vector3(side, 1f, 1f));
            Vector3 hip = TravelerRig.Pivot;
            shoulder = hip + torsoOffset + torso * (shoulder - hip);
            Vector3 socket = hip + torsoOffset + torso * (Socket(side) - hip);
            Vector3 reach = wrist - shoulder;
            Vector3 axis = reach.sqrMagnitude > .0001f ? reach.normalized : torso * Vector3.down;
            Vector3 pole = torso * Vector3.Lerp(new Vector3(side * .30f, -.38f, -.86f),
                new Vector3(.53f, -.75f, Mathf.Lerp(-.65f, .22f, Mathf.InverseLerp(-.18f, .16f, wrist.y))), phoneGrip);
            if (VisualTrial.Person && grasp > 0f && plant == 0f && phoneGrip == 0f)
            {
                // Let the supporting elbow hang under the fore-end. Never move the grip point.
                Vector3 guide = new Vector3(side * .36f, -.88f, side < 0f ? -.15f : -.50f);
                pole = Vector3.Lerp(pole, torso * guide, .62f * grasp);
            }
            // A crossed wrist needs the elbow in front of the ribs.
            if (folded > 0f) pole = Vector3.Lerp(pole, torso * new Vector3(side * .52f, -.91f, .30f), folded);
            if (yawn > 0f)
                pole = Vector3.Lerp(pole, torso * new Vector3(.52f, -.85f, .18f), yawn);
            if (plant > 0f) pole = Vector3.Lerp(pole, new Vector3(side, 0f, -.6f), plant);
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(torso * Vector3.right, axis).normalized;
            float halfReach = reach.magnitude * .5f;
            float bendDepth = Mathf.Sqrt(Mathf.Max(.0016f, TravelerRig.ArmLength * TravelerRig.ArmLength * .25f - halfReach * halfReach));
            Vector3 elbow = (shoulder + wrist) * .5f + bend * bendDepth;
            Vector3 upper = (elbow - shoulder).normalized;
            Vector3 forearm = (wrist - elbow).normalized;
            Vector3 frame = Vector3.Cross(bend, axis).normalized;

            // Round both ends of the upper arm. Transport the same frame along
            // the bend so a raised shoulder or folded elbow cannot twist a ring.
            Vector3 outward = torso * Vector3.right * side;
            Vector3 cap = Vector3.Slerp(outward, upper, .43f);
            int shoulderStart = start;
            // Transport the cross section through the shoulder bend. Projecting the
            // elbow frame directly onto the socket can flip the seam during a reach.
            Vector3 FrameAt(Vector3 direction) => roundShoulders
                ? Quaternion.FromToRotation(upper, direction) * frame : frame;
            var middle = Vector3.Slerp(cap, upper, .49f);
            var lower = Vector3.Slerp(cap, upper, .80f);
            WriteRing(socket, outward, FrameAt(outward), 0, ref start);
            WriteRing(shoulder + upper * .020f - outward * (roundShoulders ? .020f : .008f),
                cap, FrameAt(cap), 1, ref start);
            WriteRing(shoulder + upper * .050f + outward * (roundShoulders ? -.003f : .004f),
                middle, FrameAt(middle), 2, ref start);
            WriteRing(shoulder + upper * .095f + outward * .006f, lower, FrameAt(lower), 3, ref start, .02f);
            WriteRing(Vector3.Lerp(shoulder, elbow, .56f) + outward * .008f, upper, frame, 4, ref start, .10f);
            WriteRing(Vector3.Lerp(shoulder, elbow, .74f), upper, frame, 5, ref start, .12f);
            ShapeShoulder(shoulderStart, shoulder, torso, hip, torsoOffset, side);
            WriteRing(elbow - upper * .044f, Vector3.Slerp(upper, axis, .34f), frame, 6, ref start, -.05f);
            // Keep volume on the outside of a flexed elbow without pinching the inside.
            float flex = Mathf.Clamp01((1f - Vector3.Dot(upper, forearm)) * .5f);
            WriteRing(elbow - bend * Mathf.Lerp(.003f, .012f, flex), axis, frame, 7, ref start, .02f);
            WriteRing(elbow + forearm * .044f, Vector3.Slerp(axis, forearm, .66f), frame, 8, ref start, .09f);
            WriteRing(Vector3.Lerp(elbow, wrist, .30f), forearm, frame, 9, ref start);
            WriteRing(Vector3.Lerp(elbow, wrist, .47f), forearm, frame, 10, ref start, .12f);
            WriteRing(wrist - forearm * .107f, forearm, frame, 11, ref start, .19f);
            WriteRing(wrist - forearm * .083f, forearm, frame, 12, ref start, -.10f);
            WriteRing(wrist - forearm * .064f, forearm, frame, 13, ref start, .13f);
            // Duplicate the edge only for the change of fabric. Keep the cuff
            // aligned with the forearm, even when the hand rotates to grip a phone.
            for (int ring = CuffStart - 1; ring <= CuffStart; ring++)
                WriteRing(wrist - forearm * .047f, forearm, frame, ring, ref start, .32f);
            WriteRing(wrist - forearm * .039f, forearm, frame, 16, ref start);
            WriteRing(wrist - forearm * .006f, forearm, frame, 17, ref start, .18f);
            WriteRing(wrist, forearm, frame, 18, ref start, .85f);

            Vector3 palm = Vector3.ProjectOnPlane(torso * new Vector3(-side, .12f, .16f), forearm);
            if (palm.sqrMagnitude < .01f) palm = frame;
            // Let the open hand relax from the forearm. Keep grip and supporting palm constrained.
            float relax = (1f - grasp) * (1f - plant) * (1f - phoneGrip);
            Quaternion handAngle = Quaternion.LookRotation(palm, forearm)
                * Quaternion.Euler(6f * relax + 4f * grasp, side * 6f * grasp, -side * 4f * relax);
            Vector3 handCenter = wrist + forearm * .021f;
            if (plant > 0f)
            {
                // Local +Z faces the palm. Set the lowest fingertip on the sole plane.
                handAngle = Quaternion.Slerp(handAngle, Quaternion.LookRotation(Vector3.down, Vector3.forward), plant);
                handCenter = Vector3.Lerp(handCenter, wrist + new Vector3(0f, -WristRise, .021f), plant);
            }
            Vector3 handMirror = new(side, 1f, 1f);
            for (int i = 0; i < handVertices.Length; i++, start++)
            {
                Vector3 point = handVertices[i], normal = handNormals[i];
                if (grasp > 0f && graspVertices != null)
                {
                    point = Vector3.Lerp(point, graspVertices[i], grasp);
                    normal = Vector3.Lerp(normal, graspNormals[i], grasp).normalized;
                }
                if (plant > 0f && point.z > PalmDepth)
                    point.z = Mathf.Lerp(point.z, PalmDepth, plant);
                positions[start] = handCenter + handAngle * Vector3.Scale(point, handMirror);
                normals[start] = handAngle * Vector3.Scale(normal, handMirror);
                if (phoneGrip <= 0f || gripVertices == null) continue;
                positions[start] = Vector3.Lerp(positions[start], wrist + gripRotation * gripVertices[i], phoneGrip);
                normals[start] = Vector3.Slerp(normals[start], gripRotation * gripNormals[i], phoneGrip);
            }
        }

        private void ShapeShoulder(int first, Vector3 shoulder, Quaternion torso, Vector3 hip, Vector3 offset, float side)
        {
            Quaternion inverse = Quaternion.Inverse(torso);
            for (int i = first + Sides; i < first + 6 * Sides; i++)
            {
                if (roundShoulders && i < first + 4 * Sides)
                {
                    // Blend the upper deltoid into the chest while leaving the underarm free.
                    Vector3 local = inverse * (positions[i] - shoulder);
                    float top = Mathf.InverseLerp(-.062f, .026f, local.y);
                    float inner = Mathf.InverseLerp(.058f, -.033f, local.x * side);
                    var dome = new Vector3(local.x + .028f * side, local.y + .054f, local.z * .89f);
                    normals[i] = Vector3.Slerp(normals[i], torso * dome.normalized, Mathf.SmoothStep(0f, 1f, top) * (.58f + .39f * inner));
                    if (bareArms)
                    {
                        var rest = local + new Vector3(TravelerRig.Shoulder.x * side, TravelerRig.ShoulderY, 0f);
                        float weight = Mathf.InverseLerp(.239f, .164f, Mathf.Abs(rest.x))
                            * Mathf.InverseLerp(.185f, .249f, rest.y);
                        normals[i] = Vector3.Lerp(normals[i], torso * ArenaModels.ShoulderNormal(rest), weight).normalized;
                    }
                    if (i < first + 2 * Sides) continue;
                }
                if (i < first + 2 * Sides)
                {
                    normals[i] = Vector3.Slerp(normals[i], (positions[i] - shoulder).normalized, .65f);
                    continue;
                }
                // Compress the inner sleeve against the coat in torso space. Leave
                // the outer contour and the elbow free as the arm swings forward.
                Vector3 p = hip + inverse * (positions[i] - hip - offset);
                if (p.y > .33f || p.y < -.11f) continue;
                float height = Mathf.InverseLerp(TravelerRig.WaistY, .26f, p.y);
                float depth = (p.z - .005f) / Mathf.Lerp(.116f, .122f, height);
                if (Mathf.Abs(depth) >= 1f) continue;
                float surface = Mathf.Lerp(.155f, bareArms ? .206f : .181f, height) * Mathf.Sqrt(1f - depth * depth);
                float gap = side * p.x - surface;
                if (gap >= .016f || gap < -.12f) continue;
                float lift = gap < -.016f ? -gap : (.016f - gap) * (.016f - gap) / .064f;
                if (roundShoulders && bareArms)
                {
                    // Keep reach clearance and evaluate the shading field at the displaced surface.
                    p.x += side * lift;
                    float blend = Mathf.InverseLerp(.165f, .25f, p.y) * Mathf.InverseLerp(.23f, .16f, Mathf.Abs(p.x));
                    normals[i] = Vector3.Lerp(normals[i], torso * ArenaModels.ShoulderNormal(p), blend).normalized;
                }
                positions[i] += torso * Vector3.right * (side * lift);
            }
        }

        private void WriteRing(Vector3 center, Vector3 tangent, Vector3 frame, int ring, ref int start, float slope = 0f)
        {
            frame = Vector3.ProjectOnPlane(frame, tangent).normalized;
            if (frame.sqrMagnitude < .01f) frame = Vector3.Cross(tangent, Vector3.up).normalized;
            Vector3 across = Vector3.Cross(tangent, frame).normalized;
            foreach (Vector2 point in Circle)
            {
                Vector3 normal = point.x * frame + point.y * across;
                float fold = !bareArms && (ring is 6 or 8 or 12 or 13) ? .008f * point.x : 0f;
                if (VisualTrial.Motion && !bareArms && ring >= 5 && ring <= 9)
                    fold += (ring%2==0 ? .006f : -.006f)*point.y;
                float radius = (bareArms ? BareArmRadii : SleeveRadii)[ring];
                if (!bareArms && ring >= 5 && ring < CuffStart)
                {
                    float seam = point.x * point.y * (ring < 9 ? 1f : -1f);
                    float tuck = ring is 6 or 9 or 12 ? -.003f : .002f;
                    radius += tuck * (.56f + seam);
                    slope += (ring % 2 == 0 ? .14f : -.11f) * (point.x + seam);
                }
                if (roundShoulders && ring is 1 or 2) radius += ring == 1 ? .006f : .004f;
                positions[start] = center + normal * radius + tangent * fold;
                normals[start++] = (normal + tangent * (bareArms ? slope * .32f : slope)).normalized;
            }
        }

        private static Vector2[] BuildCircle()
        {
            var circle = new Vector2[Sides];
            for (int i = 0; i < circle.Length; i++)
            {
                float angle = i * (2f * Mathf.PI / Sides);
                circle[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            return circle;
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }
}

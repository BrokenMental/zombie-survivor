using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    internal sealed class TravelerArms : IDisposable
    {
        private const int Sides = 18;
        private const int CuffStart = 6;
        private static readonly float[] SleeveRadii = { .079f, .087f, .065f, .061f, .052f, .044f, .044f, .039f };
        private static readonly Vector2[] Circle = BuildCircle();
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Vector3[] positions;
        private readonly Vector3[] normals;
        private readonly Vector3[] handVertices;
        private readonly Vector3[] handNormals;
        private readonly Vector3[] gripVertices;
        private readonly Vector3[] gripNormals;
        private readonly int armVertexCount;
        private Vector3 previousRight, previousLeft, previousOffset;
        private float previousRecoil = -1f, previousPitch, previousGrip, previousYawn;
        private Quaternion previousTorsoTurn = Quaternion.identity;
        private Quaternion previousGripRotation;

        internal MeshFilter Filter { get; }

        internal TravelerArms(Transform body, Material material, bool cinematicHands = false)
        {
            var armObject = new GameObject("Traveler arms", typeof(MeshFilter), typeof(MeshRenderer));
            armObject.transform.SetParent(body, false);
            Filter = armObject.GetComponent<MeshFilter>();
            renderer = armObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mesh = new Mesh { name = "Traveler arms" };
            mesh.MarkDynamic();

            var hand = cinematicHands ? ArenaModels.SurvivorHand() : ArenaModels.TravelerHand();
            handVertices = hand.vertices;
            handNormals = hand.normals;
            int[] handIndices = hand.triangles;
            Vector2[] handPalette = hand.uv;
            UnityEngine.Object.Destroy(hand);
            if (!cinematicHands)
            {
                var grip = ArenaModels.TravelerPhoneGrip();
                gripVertices = grip.vertices;
                gripNormals = grip.normals;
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
                        palette.Add(ArenaModels.TravelerSleeveUv(ring >= CuffStart,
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
            mesh.SetUVs(0, palette);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3.2f);
            Filter.sharedMesh = mesh;
            Pose(new Vector3(.245f, -.37f, .09f), new Vector3(-.245f, -.37f, .09f), 0f, true);
        }

        internal void Pose(Vector3 rightWrist, Vector3 leftWrist, float recoil, bool visible,
            float torsoPitch = 0f, Vector3 torsoOffset = default, Quaternion? torsoTurn = null,
            float phoneGrip = 0f, Quaternion gripRotation = default, float yawn = 0f)
        {
            renderer.forceRenderingOff = !visible;
            Quaternion turn = torsoTurn ?? Quaternion.identity;
            if (!visible || (rightWrist == previousRight && leftWrist == previousLeft
                && recoil == previousRecoil && torsoPitch == previousPitch && torsoOffset == previousOffset
                && turn == previousTorsoTurn && phoneGrip == previousGrip && yawn == previousYawn
                && (phoneGrip == 0f || gripRotation == previousGripRotation))) return;
            previousRight = rightWrist;
            previousLeft = leftWrist;
            previousRecoil = recoil;
            previousPitch = torsoPitch;
            previousOffset = torsoOffset;
            previousTorsoTurn = turn;
            previousGrip = phoneGrip;
            previousYawn = yawn;
            previousGripRotation = gripRotation;
            Quaternion torso = Quaternion.Euler(-29f * recoil + torsoPitch, 0f, 12f * recoil) * turn;
            WriteArm(rightWrist, 1f, torso, torsoOffset, 0, phoneGrip, gripRotation, yawn);
            WriteArm(leftWrist, -1f, torso, torsoOffset, armVertexCount, 0f, default);
            mesh.SetVertices(positions, 0, positions.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private void WriteArm(Vector3 wrist, float side, Quaternion torso, Vector3 torsoOffset, int start,
            float phoneGrip, Quaternion gripRotation, float yawn = 0f)
        {
            var shoulder = new Vector3(side * .192f, .208f, 0f);
            Vector3 hip = Vector3.down * .36f;
            shoulder = hip + torsoOffset + torso * (shoulder - hip);
            Vector3 socket = shoulder + torso * new Vector3(-side * .102f, .014f, .004f);
            Vector3 reach = wrist - shoulder;
            Vector3 axis = reach.sqrMagnitude > .0001f ? reach.normalized : torso * Vector3.down;
            Vector3 pole = torso * Vector3.Lerp(new Vector3(side * .39f, -.38f, -.86f),
                new Vector3(.53f, -.75f, .22f), phoneGrip);
            if (yawn > 0f)
                pole = Vector3.Lerp(pole, torso * new Vector3(.52f, -.85f, .18f), yawn);
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            if (bend.sqrMagnitude < .01f)
                bend = Vector3.ProjectOnPlane(torso * Vector3.right, axis).normalized;
            float halfReach = reach.magnitude * .5f;
            float bendDepth = Mathf.Sqrt(Mathf.Max(.0016f, .302f * .302f - halfReach * halfReach));
            Vector3 elbow = (shoulder + wrist) * .5f + bend * bendDepth;
            Vector3 upper = (elbow - shoulder).normalized;
            Vector3 forearm = (wrist - elbow).normalized;
            Vector3 frame = Vector3.Cross(bend, axis).normalized;

            WriteRing(socket, upper, frame, 0, ref start);
            WriteRing(Vector3.Lerp(shoulder, elbow, .12f), upper, frame, 1, ref start);
            WriteRing(Vector3.Lerp(shoulder, elbow, .68f), upper, frame, 2, ref start);
            WriteRing(elbow, axis, frame, 3, ref start);
            WriteRing(Vector3.Lerp(elbow, wrist, .42f), forearm, frame, 4, ref start);
            WriteRing(wrist - forearm * .045f, forearm, frame, 5, ref start);
            // Separate the UV islands at the shared sleeve and cuff edge.
            WriteRing(wrist - forearm * .045f, forearm, frame, CuffStart, ref start);
            Vector3 cuffAxis = phoneGrip > 0f
                ? Vector3.Slerp(forearm, gripRotation * Vector3.up, phoneGrip * .45f)
                : forearm;
            Vector3 cuffFrame = phoneGrip > 0f ? Vector3.ProjectOnPlane(frame, cuffAxis).normalized : frame;
            WriteRing(wrist + cuffAxis * .012f, cuffAxis, cuffFrame, 7, ref start);

            Quaternion handAngle = Quaternion.FromToRotation(Vector3.up, forearm);
            Vector3 handCenter = wrist + forearm * .016f;
            Vector3 handMirror = new(side, 1f, 1f);
            for (int i = 0; i < handVertices.Length; i++, start++)
            {
                positions[start] = handCenter + handAngle * Vector3.Scale(handVertices[i], handMirror);
                normals[start] = handAngle * Vector3.Scale(handNormals[i], handMirror);
                if (phoneGrip <= 0f || gripVertices == null) continue;
                positions[start] = Vector3.Lerp(positions[start], wrist + gripRotation * gripVertices[i], phoneGrip);
                normals[start] = Vector3.Slerp(normals[start], gripRotation * gripNormals[i], phoneGrip);
            }
        }

        private void WriteRing(Vector3 center, Vector3 tangent, Vector3 frame, int ring, ref int start)
        {
            Vector3 across = Vector3.Cross(tangent, frame).normalized;
            foreach (Vector2 point in Circle)
            {
                Vector3 normal = point.x * frame + point.y * across;
                positions[start] = center + normal * SleeveRadii[ring];
                normals[start++] = normal;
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

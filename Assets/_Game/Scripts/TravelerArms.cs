using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    internal sealed class TravelerArms : IDisposable
    {
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly Vector3[] positions;
        private readonly Vector3[] normals;
        private readonly (Vector3[] vertices, Vector3[] normals)[] parts = new (Vector3[], Vector3[])[3];
        private readonly int armVertexCount;
        private Vector3 previousRight, previousLeft, previousOffset;
        private float previousRecoil = -1f, previousPitch;

        internal MeshFilter Filter { get; }

        internal TravelerArms(Transform body, Material material)
        {
            var armObject = new GameObject("Traveler arms", typeof(MeshFilter), typeof(MeshRenderer));
            armObject.transform.SetParent(body, false);
            Filter = armObject.GetComponent<MeshFilter>();
            renderer = armObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mesh = new Mesh { name = "Traveler arms" };
            mesh.MarkDynamic();

            var palette = new System.Collections.Generic.List<Vector2>();
            var indices = new System.Collections.Generic.List<int>();
            for (int arm = 0; arm < 2; arm++)
            {
                for (int part = 0; part < parts.Length; part++)
                {
                    var source = ArenaModels.TravelerArmPart(part);
                    if (arm == 0) parts[part] = (source.vertices, source.normals);
                    foreach (int index in source.triangles) indices.Add(palette.Count + index);
                    palette.AddRange(source.uv);
                    UnityEngine.Object.Destroy(source);
                }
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
            float torsoPitch = 0f, Vector3 torsoOffset = default)
        {
            renderer.forceRenderingOff = !visible;
            if (!visible || (rightWrist == previousRight && leftWrist == previousLeft
                && recoil == previousRecoil && torsoPitch == previousPitch && torsoOffset == previousOffset)) return;
            previousRight = rightWrist;
            previousLeft = leftWrist;
            previousRecoil = recoil;
            previousPitch = torsoPitch;
            previousOffset = torsoOffset;
            WriteArm(rightWrist, 1f, recoil, torsoPitch, torsoOffset, 0);
            WriteArm(leftWrist, -1f, recoil, torsoPitch, torsoOffset, armVertexCount);
            mesh.SetVertices(positions, 0, positions.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private void WriteArm(Vector3 wrist, float side, float recoil, float torsoPitch, Vector3 torsoOffset, int start)
        {
            var shoulder = new Vector3(side * .188f, .206f, 0f);
            Vector3 hip = Vector3.down * .36f;
            shoulder = hip + torsoOffset + Quaternion.Euler(-29f * recoil + torsoPitch, 0f, 12f * recoil) * (shoulder - hip);
            Vector3 elbow = Vector3.Lerp(shoulder, wrist, .51f) + new Vector3(side * .055f, -.055f, -.07f);
            WritePart(0, shoulder, elbow, true, ref start);
            WritePart(1, elbow, wrist, true, ref start);
            WritePart(2, wrist - (wrist - elbow).normalized * .045f, wrist + (wrist - elbow).normalized * .045f, false, ref start);
        }

        private void WritePart(int index, Vector3 from, Vector3 to, bool scaleLength, ref int start)
        {
            Vector3 offset = to - from;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, offset);
            Vector3 center = (from + to) * .5f;
            float length = scaleLength ? offset.magnitude + .035f : 1f;
            var part = parts[index];
            for (int i = 0; i < part.vertices.Length; i++, start++)
            {
                Vector3 point = part.vertices[i];
                point.y *= length;
                positions[start] = center + rotation * point;
                Vector3 normal = part.normals[i];
                normal.y /= length;
                normals[start] = (rotation * normal).normalized;
            }
        }

        public void Dispose() => UnityEngine.Object.Destroy(mesh);
    }
}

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
        private static readonly Vector3 RestHip = new(0f, -.37f, 0f);
        private static readonly Vector3 RestKnee = new(0f, -.62f, .045f);
        private static readonly Vector3 RestAnkle = new(0f, -.90f, 0f);
        private static readonly float Thigh = Vector3.Distance(RestHip, RestKnee);
        private static readonly float Shin = Vector3.Distance(RestKnee, RestAnkle);
        private readonly Vector3[] restVertices, restNormals, vertices, normals;
        private readonly Foot[] feet = { new(-.09f), new(.09f) };
        private readonly Transform body;
        private readonly Vector3[] legWeights;
        private readonly float[] pelvisWeights;
        private float runBlend, hipDrop, stopTime, turnTime, turnStart, turnEnd;
        private float previousTurnYaw, settledTime;
        private bool wasWalking;
        private int firstStoppingFoot;
        private int turningFoot = -1;

        private sealed class Foot
        {
            internal readonly Vector3 RestOffset;
            internal Vector3 Position, SwingStart, StopStart;
            internal float Yaw, SwingStartYaw, StopStartYaw;
            internal bool Swinging;

            internal Foot(float x) => RestOffset = new Vector3(x, 0f, 0f);
        }

        internal Mesh Mesh { get; }
        internal float Phase { get; private set; }
        internal bool FootPlanted { get; private set; }

        internal TravelerRig(Transform body)
        {
            this.body = body;
            Mesh = Object.Instantiate(ArenaModels.Survivor);
            Mesh.MarkDynamic();
            restVertices = Mesh.vertices;
            restNormals = Mesh.normals;
            vertices = (Vector3[])restVertices.Clone();
            normals = (Vector3[])restNormals.Clone();
            legWeights = new Vector3[vertices.Length];
            pelvisWeights = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                pelvisWeights[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.19f, -.37f, restVertices[i].y));
            for (int side = 0; side < feet.Length; side++)
            {
                var leg = ArenaModels.StandingLeg(side);
                for (int i = leg.start; i < leg.boot; i++)
                {
                    float y = restVertices[i].y;
                    float upper = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.33f, -.44f, y));
                    float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.55f, -.72f, y));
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
            FootPlanted = false;
            runBlend = hipDrop = stopTime = 0f;
            wasWalking = false;
            ResetTurn(yaw);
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
            foreach (var foot in feet) foot.Yaw = yaw;
        }

        internal Mesh Advance(Vector3 root, Vector3 travel, float yaw, bool sprinting, bool canTurn, float dt)
        {
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            float distance = travel.magnitude;
            FootPlanted = false;
            if (distance > .001f)
            {
                if (!wasWalking)
                {
                    if (stopTime <= 0f) Reset(root - travel, yaw);
                    stopTime = 0f;
                    turningFoot = -1;
                }
                wasWalking = true;
                runBlend = Mathf.MoveTowards(runBlend, sprinting ? 1f : 0f, dt * 5f);
                Vector3 travelDirection = travel / distance;
                Vector3 planar = Quaternion.Inverse(heading) * travelDirection;
                float lateral = Mathf.Abs(planar.x);
                float forwardCycle = Mathf.Lerp(1.62f, 1.67f, runBlend);
                float sideCycle = Mathf.Lerp(1.06f, 1.08f, runBlend);
                float cycle = Mathf.Lerp(forwardCycle, sideCycle, lateral);
                float stance = Mathf.Lerp(.55f, .49f, runBlend);
                Phase = Mathf.Repeat(Phase + distance / cycle, 1f);
                hipDrop = Mathf.MoveTowards(hipDrop, Mathf.Lerp(.045f, .064f, runBlend), dt * .4f);
                for (int i = 0; i < feet.Length; i++)
                {
                    var foot = feet[i];
                    float phase = Mathf.Repeat(Phase + i * .5f, 1f);
                    Vector3 landing = root + heading * (RestAnkle + foot.RestOffset * (1f + .32f * lateral))
                        + travelDirection * (cycle * stance * .44f);
                    if (phase >= stance)
                    {
                        if (!foot.Swinging)
                        {
                            foot.SwingStart = foot.Position;
                            foot.SwingStartYaw = foot.Yaw;
                        }
                        float t = Mathf.InverseLerp(stance, 1f, phase);
                        float weight = Mathf.SmoothStep(0f, 1f, t);
                        foot.Position = Vector3.Lerp(foot.SwingStart, landing, weight);
                        foot.Position.y += Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(.078f, .142f, runBlend);
                        foot.Yaw = Mathf.LerpAngle(foot.SwingStartYaw, yaw, weight);
                        foot.Swinging = true;
                    }
                    else
                    {
                        if (foot.Swinging)
                        {
                            foot.Position = landing;
                            foot.Yaw = yaw;
                            FootPlanted = true;
                        }
                        foot.Position.y = landing.y;
                        foot.Swinging = false;
                    }
                }
                Mesh.name = Mathf.Abs(planar.x) > Mathf.Abs(planar.z) ? "Traveler (sidestep)"
                    : planar.z < 0f ? "Traveler (backstep)" : sprinting ? "Traveler (run)" : "Traveler (walk)";
            }
            else if (wasWalking || stopTime > 0f)
            {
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
                }
                hipDrop = Mathf.MoveTowards(hipDrop, 0f, dt * .5f);
                if (stopTime <= 0f)
                {
                    ResetTurn(yaw);
                    return ArenaModels.Survivor;
                }
                Mesh.name = "Traveler (settling)";
            }
            else
            {
                if (!canTurn || !Turn(root, yaw, dt)) return ArenaModels.Survivor;
                Mesh.name = "Traveler (turn step)";
            }

            Vector3 hips = body.InverseTransformVector(Vector3.down * hipDrop);
            for (int i = 0; i < restVertices.Length; i++)
                if (pelvisWeights[i] > 0f) vertices[i] = restVertices[i] + hips * pelvisWeights[i];
            for (int i = 0; i < feet.Length; i++) SkinLeg(i, hips);
            Mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            Mesh.SetNormals(normals, 0, normals.Length, MeshUpdateFlags.DontRecalculateBounds);
            return Mesh;
        }

        private bool Turn(Vector3 root, float yaw, float dt)
        {
            settledTime = Mathf.Abs(Mathf.DeltaAngle(previousTurnYaw, yaw)) < .15f ? settledTime + dt : 0f;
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
        private void SkinLeg(int side, Vector3 hips)
        {
            var foot = feet[side];
            Vector3 hip = RestHip + foot.RestOffset;
            Vector3 knee = RestKnee + foot.RestOffset;
            Vector3 ankle = RestAnkle + foot.RestOffset;
            Vector3 posedHip = hip + hips;
            Vector3 posedAnkle = body.InverseTransformPoint(foot.Position);
            Vector3 reach = posedAnkle - posedHip;
            float length = Mathf.Max(.001f, reach.magnitude);
            Vector3 axis = reach / length;
            float solveLength = Mathf.Clamp(length, Shin - Thigh + .001f, Thigh + Shin - .001f);
            float along = (Thigh * Thigh - Shin * Shin + solveLength * solveLength) / (2f * solveLength);
            Vector3 bend = Vector3.ProjectOnPlane(Vector3.forward, axis).normalized;
            Vector3 posedKnee = posedHip + axis * along + bend * Mathf.Sqrt(Mathf.Max(0f, Thigh * Thigh - along * along));
            Quaternion upper = Quaternion.FromToRotation(knee - hip, posedKnee - posedHip);
            Quaternion lower = Quaternion.FromToRotation(ankle - knee, posedAnkle - posedKnee);
            Quaternion boot = Quaternion.Inverse(body.rotation) * Quaternion.Euler(0f, foot.Yaw, 0f);
            var leg = ArenaModels.StandingLeg(side);
            for (int i = leg.start; i < leg.boot; i++)
            {
                var weight = legWeights[i];
                Vector3 point = restVertices[i];
                Vector3 normal = restNormals[i];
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

        public void Dispose() => Object.Destroy(Mesh);
    }
}

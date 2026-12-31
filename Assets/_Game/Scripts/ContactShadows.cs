using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    public sealed partial class EnemyController
    {
        internal Mesh DisplayPose => model.sharedMesh;
        private int fray;
        internal void DrawFray(Mesh cloth,Camera camera)
        {
            if(fray==0 || !VisibleToPlayer || !modelRenderer.enabled) return;
            Vector3 collar=ArenaModels.Collar(DisplayPose);
            if(collar==Vector3.zero) return;
            Vector3 offset=new Vector3(fray*.128f,-.08f,.064f);
            var pose=Matrix4x4.TRS(transform.TransformPoint(collar+offset),
                transform.rotation*Quaternion.Euler(2,0,fray*16),Vector3.one);
            Graphics.DrawMesh(cloth,pose,modelRenderer.sharedMaterial,0,camera,0,null,ShadowCastingMode.Off,false);
        }
        internal bool NearPose { get; set; }
        internal bool PreparingAttack => attackPending || Time.time < prepareUntil;
        internal void CastShadow(bool cast)
        {
            var mode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (modelRenderer.shadowCastingMode != mode) modelRenderer.shadowCastingMode = mode;
        }
    }

    // One fixed-size selection per view. A queued draw lasts for this frame only.
    internal sealed class ContactShadows
    {
        private readonly EnemyController[] selected = new EnemyController[12];
        private readonly EnemyController[] casters = new EnemyController[3];
        private readonly int[] candidates = new int[3];
        private readonly float[] weights = new float[3];
        private readonly float[] ranks = new float[12];
        private readonly Dictionary<Mesh, (Vector3 left, Vector3 right)> soles = new();
        private readonly List<Vector3> points = new();
        private readonly int mask = LayerMask.GetMask("ArenaCover");
        private readonly Material shade = new(Resources.Load<Shader>("FootShade"));
        private readonly Mesh patch = new()
        {
            name = "Foot contact",
            vertices = new[]{new Vector3(-1,0,-1), new Vector3(-1,0,1), new Vector3(1,0,1), new Vector3(1,0,-1)},
            triangles = new[]{0,1,2, 2,3,0}
        };
        private int count;
        private readonly Mesh frayedCloth=VisualTrial.Horde ? ArenaModels.FrayedCloth() : null;

        internal void Release()
        {
            if(frayedCloth) Object.Destroy(frayedCloth);
            Object.Destroy(shade);
            Object.Destroy(patch);
        }

        internal void Draw(EncounterSession session)
        {
            var camera = session.ArenaCamera;
            var quality = RuntimeOptions.Effective;
            int limit = quality == RuntimeOptions.Quality.Economy ? 4 : quality == RuntimeOptions.Quality.Balanced ? 8 : 12;
            // Preserve the existing pose order independently of changes in lighting.
            var old0 = count > 0 ? selected[0] : null;
            var old1 = count > 1 ? selected[1] : null;
            var old2 = count > 2 ? selected[2] : null;
            count = 0;
            if (VisualTrial.Vehicles && VisualTrial.Contacts)
                session.DrawTyres(patch,shade);
            if (VisualTrial.Contacts && session.Player.GroundedRig is TravelerRig rig)
            {
                for (int side = 0; side < 2; side++)
                {
                    Pose sole = rig.Sole(side);
                    if (sole.position.y < -.68f)
                        Place(session, session.Player.BodyVisual, sole.position, sole.forward);
                }
            }
            var active = session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                // Retain an incumbent at comparable depth to avoid swapping every other frame.
                bool retained = enemy.NearPose;
                enemy.NearPose = false;
                if (!enemy.VisibleToPlayer || enemy.DisplayPose == null) continue;
                Vector3 delta = enemy.transform.position - session.Player.transform.position;
                if (delta.sqrMagnitude > 225f) continue;
                Vector3 view = camera.WorldToViewportPoint(enemy.transform.position);
                if (view.z <= 0f || view.x < -.1f || view.x > 1.1f || view.y < -.1f || view.y > 1.1f) continue;
                float rank = (camera.orthographic ? delta.sqrMagnitude : view.z * view.z) * (enemy.PreparingAttack ? .5f : 1f);
                if (retained) rank *= .90f;
                // Keep the nearest poses stable at similar depths.
                if (enemy == old0 || enemy == old1 || enemy == old2) rank *= .78f;
                int slot = count;
                while (slot > 0 && ranks[slot - 1] > rank) slot--;
                if (slot >= limit) continue;
                for (int j = Mathf.Min(count, limit - 1); j > slot; j--)
                {
                    selected[j] = selected[j - 1];
                    ranks[j] = ranks[j - 1];
                }
                selected[slot] = enemy;
                ranks[slot] = rank;
                count = Mathf.Min(limit, count + 1);
            }
            if (VisualTrial.Contacts) UpdateCasters(session, quality);
            for (int i = 0; i < count; i++)
            {
                var enemy = selected[i];
                int detailLimit = quality == RuntimeOptions.Quality.Detail ? 4 : quality == RuntimeOptions.Quality.Balanced ? 2 : 0;
                enemy.NearPose = i < detailLimit && VisualTrial.Detailed(enemy.Definition.kind);
                if (frayedCloth && enemy.NearPose) enemy.DrawFray(frayedCloth,camera);
                if (!VisualTrial.Contacts) continue;
                Transform body = enemy.transform;
                var pose = enemy.DisplayPose;
                if (!soles.TryGetValue(pose, out var feet))
                {
                    pose.GetVertices(points);
                    soles[pose] = feet = (Sole(-1), Sole(1));
                }
                Place(session, body, feet.left);
                Place(session, body, feet.right);
            }
        }

        private void UpdateCasters(EncounterSession session, RuntimeOptions.Quality quality)
        {
            bool sun = VisualTrial.SunShadows && quality == RuntimeOptions.Quality.Detail;
            int used = 0;
            for (int i = 0; i < count; i++)
            {
                var enemy = selected[i];
                // A nearer unlit actor must not displace one directly under a lamp.
                float weight = sun ? 1f : session.LampShadowWeight(enemy.transform.position);
                if (weight <= 0f) continue;
                if (!sun && (enemy == casters[0] || enemy == casters[1] || enemy == casters[2]))
                    weight *= 1.25f;

                int slot = used;
                while (slot > 0 && weight > weights[slot - 1]) slot--;
                if (slot >= candidates.Length) continue;
                for (int j = Mathf.Min(used, candidates.Length - 1); j > slot; j--)
                {
                    candidates[j] = candidates[j - 1];
                    weights[j] = weights[j - 1];
                }
                candidates[slot] = i;
                weights[slot] = weight;
                used = Mathf.Min(used + 1, candidates.Length);
            }

            foreach (var old in casters)
            {
                if (!old) continue;
                bool retained = false;
                for (int j = 0; j < used; j++)
                    if (old == selected[candidates[j]]) retained = true;
                if (!retained) old.CastShadow(false);
            }
            for (int i = 0; i < casters.Length; i++)
            {
                var enemy = casters[i] = i < used ? selected[candidates[i]] : null;
                if (!enemy) continue;
                Vector3 position = enemy.transform.position;
                enemy.CastShadow(session.Ground.Raycast(new Ray(position, Vector3.down), out var road, 1.16f)
                    && road.distance > .80f
                    && !Physics.Raycast(position, Vector3.up, 12f, mask, QueryTriggerInteraction.Ignore));
            }
        }

        private Vector3 Sole(int side)
        {
            float y = float.MaxValue;
            foreach (var p in points) if (p.x * side > .025f) y = Mathf.Min(y, p.y);
            Vector3 center = Vector3.zero;
            int n = 0;
            foreach (var p in points)
                if (p.x * side > .025f && p.y < y + .04f) { center += p; n++; }
            if (n == 0) return Vector3.zero;
            center /= n;
            center.y = y;
            return center;
        }

        private void Place(EncounterSession session, Transform body, Vector3 foot, Vector3 facing = default)
        {
            Vector3 world = body.TransformPoint(foot);
            var ray = new Ray(world + Vector3.up * .19f, Vector3.down);
            bool cover = Physics.Raycast(ray, out var hit, .46f, mask, QueryTriggerInteraction.Ignore);
            if (session.Ground.Raycast(ray, out var street, .46f) && (!cover || street.distance < hit.distance)) hit = street;
            if (hit.collider == null || hit.normal.y < .8f) return;
            float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .16f, hit.distance - .19f));
            if (weight <= .01f) return;
            Vector3 heading = facing == default ? body.forward : body.TransformDirection(facing);
            var tangent = Vector3.ProjectOnPlane(heading, hit.normal);
            if (tangent.sqrMagnitude < .001f) return;
            var rot = Quaternion.LookRotation(tangent, hit.normal);
            Vector3 offset = Vector3.up * .07f;
            // Keep a smaller footprint at a stair edge, never project it onto the floor below.
            bool supported = false;
            for (int pass = 0; pass < 3; pass++)
            {
                supported = true;
                for (int j = 0; j < 4; j++)
                {
                    Vector3 edge = rot * new Vector3((j & 1) == 0 ? .145f : -.145f, 0, j < 2 ? .225f : -.225f) * weight;
                    if (hit.collider.Raycast(new Ray(hit.point + edge + offset, Vector3.down), out var end, .14f)
                        && Mathf.Abs(end.distance - .07f) <= .005f) continue;
                    supported = false;
                    break;
                }
                if (supported) break;
                weight *= .56f;
            }
            if (!supported) return;
            var matrix = Matrix4x4.TRS(hit.point + hit.normal * .004f, rot, new Vector3(.145f, 1f, .225f) * weight);
            Graphics.DrawMesh(patch, matrix, shade, 0, session.ArenaCamera, 0, null, ShadowCastingMode.Off, false);
        }
    }
}

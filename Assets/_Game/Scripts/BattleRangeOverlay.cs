using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZombieSurvivor
{
    [RequireComponent(typeof(EncounterSession))]
    [DefaultExecutionOrder(20)]
    public sealed class BattleRangeOverlay : MonoBehaviour
    {
        public Material RangeMaterial;
        public bool ShowDiagnostics;

        internal bool DiagnosticsVisible => Debug.isDebugBuild && ShowDiagnostics;

        private const int DashCount = 48;
        private static readonly Vector3[] DashFrom = BuildDashOffsets(0f);
        private static readonly Vector3[] DashTo = BuildDashOffsets(.65f);
        private static readonly Color32 Border = new Color32(8, 22, 34, 201);

        private static Vector3[] BuildDashOffsets(float fraction)
        {
            var offsets = new Vector3[DashCount];
            const float step = 2f * Mathf.PI / DashCount;
            for (int i = 0; i < DashCount; i++)
            {
                float angle = (i + fraction) * step;
                offsets[i] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            }
            return offsets;
        }
        private readonly Color32 rangeOutline = new Color32(64, 212, 255, 255);
        private readonly Color32 aimLine = new Color32(139, 240, 255, 255);
        private readonly Color32 aimArea = new Color32(75, 195, 255, 49);
        private readonly Color32 wanderArea = new Color32(247, 182, 61, 53);
        private readonly Color32 wanderOutline = new Color32(255, 214, 104, 248);
        private readonly Color32 chaseArea = new Color32(235, 94, 59, 65);
        private readonly Color32 chaseOutline = new Color32(255, 125, 95, 251);
        private EncounterSession session;
        private Material fallbackMaterial;
        private GroundMesh weaponRange;
        private GroundMesh zombieSight;
        private float nextSightRedraw;

        private void OnEnable()
        {
            if (weaponRange != null) return;
            session = GetComponent<EncounterSession>();
            var material = RangeMaterial;
            if (material == null)
            {
                var shader = Shader.Find("ZombieSurvivor/BattleRanges");
                if (shader == null) return;
                if (fallbackMaterial == null) fallbackMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
                material = fallbackMaterial;
            }
            zombieSight = new GroundMesh(transform, "Zombie Sight", material, .025f, 0);
            weaponRange = new GroundMesh(transform, "Weapon Range", material, .035f, 1);
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            weaponRange?.Dispose();
            zombieSight?.Dispose();
            if (fallbackMaterial != null) Destroy(fallbackMaterial);
        }

        private void Hide()
        {
            weaponRange?.Hide();
            zombieSight?.Hide();
            nextSightRedraw = 0;
        }

        private void LateUpdate()
        {
            if (weaponRange == null) return;
            if (!session.IsRunning || !DiagnosticsVisible) { Hide(); return; }

            DrawWeapon();
            if (Time.time < nextSightRedraw) return;
            nextSightRedraw = Time.time + .12f;
            DrawSight();
        }

        private void DrawWeapon()
        {
            weaponRange.Begin(session.ArenaCamera.transform.forward);
            if (session.Weapons == null) { weaponRange.Apply(); return; }
            var settings = session.Weapons.ActiveWeapon;
            var player = session.Player.transform;
            Vector3 origin = player.position;
            float range = session.Weapons.EffectiveRange(settings);
            for (int i = 0; i < DashCount; i++)
            {
                Vector3 from = origin + DashFrom[i] * range;
                Vector3 to = origin + DashTo[i] * range;
                if (IsOnBoard(from) && IsOnBoard(to)) weaponRange.Stroke(from, to, .12f, rangeOutline);
            }
            for (int i = 0; i < settings.pellets; i++)
            {
                Vector3 direction = WeaponController.PelletDirection(settings, session.Weapons.AimDirection, i);
                float distance = VisibleDistance(origin, direction, range);
                Vector3 end = origin + direction * distance;
                if (settings.pellets == 1)
                    weaponRange.Line(origin, end, Projectile.HitRadius * 2f, aimArea);
                weaponRange.Stroke(origin, end, .094f, aimLine);
            }
            weaponRange.Apply();
        }

        private void DrawSight()
        {
            var camera = session.ArenaCamera;
            zombieSight.Begin(camera.transform.forward);
            var active = session.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                if (enemy.Health.IsDead || !enemy.VisibleToPlayer) continue;
                Vector3 origin = enemy.transform.position;
                Vector3 viewport = camera.WorldToViewportPoint(origin);
                if (viewport.z <= 0 || viewport.x < -.1f || viewport.x > 1.1f || viewport.y < -.1f || viewport.y > 1.1f)
                    continue;

                DrawSightCone(enemy, origin);
            }
            zombieSight.Apply();
        }

        private void DrawSightCone(EnemyController enemy, Vector3 origin)
        {
            const int segments = 16;
            var settings = enemy.Definition;
            if (settings.blind) return;
            Color32 fill = enemy.IsChasing ? chaseArea : wanderArea;
            Color32 outline = enemy.IsChasing ? chaseOutline : wanderOutline;
            float halfRad = settings.fieldOfView * .5f * Mathf.Deg2Rad;
            float stepRad = settings.fieldOfView * Mathf.Deg2Rad / segments;
            float startSin = Mathf.Sin(-halfRad);
            float startCos = Mathf.Cos(-halfRad);
            float stepSin = Mathf.Sin(stepRad);
            float stepCos = Mathf.Cos(stepRad);
            Vector3 forward = enemy.transform.forward;
            Vector3 heading = new Vector3(forward.x * startCos + forward.z * startSin, 0, -forward.x * startSin + forward.z * startCos);
            Vector3 previous = origin;
            for (int i = 0; i <= segments; i++)
            {
                Vector3 point = origin + heading * VisibleDistance(origin, heading, settings.sightDistance);
                if (i > 0)
                {
                    zombieSight.Triangle(origin, previous, point, fill);
                    zombieSight.Stroke(previous, point, .083f, outline);
                }
                if (i == 0 || i == segments) zombieSight.Stroke(origin, point, .095f, outline);
                previous = point;
                heading = new Vector3(heading.x * stepCos + heading.z * stepSin, 0, -heading.x * stepSin + heading.z * stepCos);
            }
        }

        private bool IsOnBoard(Vector3 point)
        {
            Bounds ground = session.GroundBounds;
            return point.x >= ground.min.x && point.x <= ground.max.x
                && point.z >= ground.min.z && point.z <= ground.max.z;
        }

        private float VisibleDistance(Vector3 origin, Vector3 direction, float limit)
        {
            Bounds ground = session.GroundBounds;
            if (Mathf.Abs(direction.x) > .0001f)
                limit = Mathf.Min(limit, ((direction.x > 0 ? ground.max.x : ground.min.x) - origin.x) / direction.x);
            if (Mathf.Abs(direction.z) > .0001f)
                limit = Mathf.Min(limit, ((direction.z > 0 ? ground.max.z : ground.min.z) - origin.z) / direction.z);
            return Mathf.Min(limit, ArenaCover.StopDistance(origin, direction, limit));
        }

        private sealed class GroundMesh
        {
            private readonly Mesh mesh;
            private readonly MeshRenderer renderer;
            private readonly List<Vector3> vertices = new List<Vector3>(512);
            private readonly List<int> indices = new List<int>(768);
            private readonly List<Color32> colors = new List<Color32>(512);
            private readonly float height;
            private Matrix4x4 worldToLocal;
            private Vector3 viewDirection;

            public GroundMesh(Transform parent, string name, Material material, float height, int order)
            {
                this.height = height;
                var existing = parent.Find(name);
                var layer = existing != null ? existing.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                if (existing == null) layer.transform.SetParent(parent, false);
                var filter = layer.GetComponent<MeshFilter>();
                mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    mesh = new Mesh { name = name };
                    mesh.MarkDynamic();
                    filter.sharedMesh = mesh;
                }
                renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingOrder = order;
                Hide();
            }

            public void Hide() => renderer.enabled = false;

            public void Dispose() => Object.Destroy(mesh);

            public void Begin(Vector3 view)
            {
                viewDirection = view;
                worldToLocal = renderer.transform.worldToLocalMatrix;
                vertices.Clear();
                indices.Clear();
                colors.Clear();
            }

            public void Apply()
            {
                mesh.Clear();
                renderer.enabled = vertices.Count > 0;
                if (!renderer.enabled) return;
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color)
            {
                int start = vertices.Count;
                Vertex(a, color);
                Vertex(b, color);
                Vertex(c, color);
                AddTriangle(start, start + 1, start + 2);
            }

            public void Line(Vector3 a, Vector3 b, float width, Color32 color)
            {
                Vector3 perpendicular = Vector3.Cross(Vector3.up, b - a).normalized * (width * .5f);
                Quad(a, b, perpendicular, color);
            }

            public void Stroke(Vector3 a, Vector3 b, float width, Color32 color)
            {
                Vector3 along = (b - a).normalized;
                if (along == Vector3.zero) return;
                // Compensate for how much the low camera compresses the floor across this edge.
                float projectedLength = Vector3.ProjectOnPlane(along, viewDirection).magnitude;
                float worldWidth = width * projectedLength / Mathf.Max(.12f, Mathf.Abs(viewDirection.y));
                Vector3 perpendicular = Vector3.Cross(Vector3.up, along) * (worldWidth * .5f);
                Quad(a, b, perpendicular * 1.65f, Border);
                Quad(a, b, perpendicular, color);
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 perpendicular, Color32 color)
            {
                int start = vertices.Count;
                Vertex(a - perpendicular, color);
                Vertex(a + perpendicular, color);
                Vertex(b - perpendicular, color);
                Vertex(b + perpendicular, color);
                AddTriangle(start, start + 1, start + 2);
                AddTriangle(start + 2, start + 1, start + 3);
            }

            private void Vertex(Vector3 point, Color32 color)
            {
                point.y = height;
                vertices.Add(worldToLocal.MultiplyPoint3x4(point));
                colors.Add(color);
            }

            private void AddTriangle(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }
        }
    }
}

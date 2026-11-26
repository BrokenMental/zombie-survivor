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

        private const float FloorEdge = 24.98f;
        private readonly Color32 rangeOutline = new Color32(110, 218, 251, 116);
        private readonly Color32 aimLine = new Color32(121, 234, 255, 224);
        private readonly Color32 aimArea = new Color32(75, 195, 255, 49);
        private readonly Color32 wanderArea = new Color32(247, 182, 61, 24);
        private readonly Color32 wanderOutline = new Color32(248, 198, 92, 106);
        private readonly Color32 chaseArea = new Color32(235, 94, 59, 34);
        private readonly Color32 chaseOutline = new Color32(255, 125, 95, 148);
        private EncounterSession session;
        private GroundMesh weaponRange;
        private GroundMesh zombieSight;
        private float nextSightRedraw;

        private void Awake()
        {
            session = GetComponent<EncounterSession>();
            if (RangeMaterial == null) return;
            zombieSight = new GroundMesh(transform, "Zombie Sight", RangeMaterial, .025f, 0);
            weaponRange = new GroundMesh(transform, "Weapon Range", RangeMaterial, .035f, 1);
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            weaponRange?.Dispose();
            zombieSight?.Dispose();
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
            if (!session.IsRunning) { Hide(); return; }

            DrawWeapon();
            if (Time.time < nextSightRedraw) return;
            nextSightRedraw = Time.time + .12f;
            DrawSight();
        }

        private void DrawWeapon()
        {
            weaponRange.Begin();
            if (session.Weapons == null) { weaponRange.Apply(); return; }
            var settings = session.Weapons.ActiveWeapon;
            var player = session.Player.transform;
            Vector3 origin = player.position;
            const int dashCount = 56;
            for (int i = 0; i < dashCount; i++)
            {
                const float step = 360f / dashCount;
                Vector3 from = origin + Quaternion.AngleAxis(i * step, Vector3.up) * Vector3.forward * settings.range;
                Vector3 to = origin + Quaternion.AngleAxis((i + .58f) * step, Vector3.up) * Vector3.forward * settings.range;
                if (IsOnBoard(from) && IsOnBoard(to)) weaponRange.Line(from, to, .105f, rangeOutline);
            }
            for (int i = 0; i < settings.pellets; i++)
            {
                Vector3 direction = WeaponController.PelletDirection(settings, player.forward, i);
                float distance = VisibleDistance(origin, direction, settings.range);
                Vector3 end = origin + direction * distance;
                if (settings.pellets == 1)
                    weaponRange.Line(origin, end, Projectile.HitRadius * 2f, aimArea);
                weaponRange.Line(origin, end, .11f, aimLine);
            }
            weaponRange.Apply();
        }

        private void DrawSight()
        {
            zombieSight.Begin();
            var camera = session.ArenaCamera;
            foreach (var enemy in session.Enemies)
            {
                if (!enemy.gameObject.activeSelf || enemy.Health.IsDead) continue;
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
            Color32 fill = enemy.IsChasing ? chaseArea : wanderArea;
            Color32 outline = enemy.IsChasing ? chaseOutline : wanderOutline;
            Vector3 previous = origin;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (i / (float)segments - .5f) * settings.fieldOfView;
                Vector3 heading = Quaternion.AngleAxis(angle, Vector3.up) * enemy.transform.forward;
                Vector3 point = origin + heading * VisibleDistance(origin, heading, settings.sightDistance);
                if (i > 0)
                {
                    zombieSight.Triangle(origin, previous, point, fill);
                    zombieSight.Line(previous, point, .075f, outline);
                }
                if (i == 0 || i == segments) zombieSight.Line(origin, point, .085f, outline);
                previous = point;
            }
        }

        private static bool IsOnBoard(Vector3 point) =>
            Mathf.Abs(point.x) <= FloorEdge && Mathf.Abs(point.z) <= FloorEdge;

        private static float VisibleDistance(Vector3 origin, Vector3 direction, float limit)
        {
            if (Mathf.Abs(direction.x) > .0001f)
                limit = Mathf.Min(limit, (Mathf.Sign(direction.x) * FloorEdge - origin.x) / direction.x);
            if (Mathf.Abs(direction.z) > .0001f)
                limit = Mathf.Min(limit, (Mathf.Sign(direction.z) * FloorEdge - origin.z) / direction.z);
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

            public GroundMesh(Transform parent, string name, Material material, float height, int order)
            {
                this.height = height;
                var layer = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                layer.transform.SetParent(parent, false);
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                layer.GetComponent<MeshFilter>().sharedMesh = mesh;
                renderer = layer.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingOrder = order;
                Hide();
            }

            public void Hide() => renderer.enabled = false;

            public void Dispose() => Object.Destroy(mesh);

            public void Begin()
            {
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

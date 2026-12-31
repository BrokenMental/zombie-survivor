using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    // Broad phase by depth, then a 2D separating-axis test. Shared edges are not overlaps.
    internal static class SurfaceAudit
    {
        private readonly struct Face
        {
            internal readonly Vector2 a, b, c;
            internal readonly float depth;
            internal readonly string owner;
            internal Face(Vector3 v0, Vector3 v1, Vector3 v2, int axis, string name)
            {
                int x = (axis + 1) % 3, y = (axis + 2) % 3;
                a = new(v0[x], v0[y]);
                b = new(v1[x], v1[y]);
                c = new(v2[x], v2[y]);
                depth = v0[axis];
                owner = name;
            }

            private void Interval(Vector2 n, out float min, out float max)
            {
                float x = Vector2.Dot(a, n), y = Vector2.Dot(b, n), z = Vector2.Dot(c, n);
                min = Mathf.Min(x, Mathf.Min(y, z));
                max = Mathf.Max(x, Mathf.Max(y, z));
            }

            private bool Separated(Face other, Vector2 edge)
            {
                Vector2 n = Vector2.Perpendicular(edge).normalized;
                Interval(n, out float lo, out float hi);
                other.Interval(n, out float from, out float to);
                return Mathf.Min(hi, to) - Mathf.Max(lo, from) < .002f;
            }

            internal bool Separates(Face other) =>
                Separated(other, b - a) || Separated(other, c - b) || Separated(other, a - c);
        }

        [MenuItem("Zombie Survivor/Audit selected surface overlaps")]
        private static void Selected()
        {
            var meshes = Selection.GetFiltered<MeshFilter>(SelectionMode.Deep);
            if (meshes.Length == 0) { Debug.LogWarning("검사할 메시가 있는 물체를 선택하세요."); return; }
            int hits = Scan(meshes, null);
            Debug.Log($"축에 평행한 중복 표면 후보 {hits}쌍 · 내부 면과 가려진 면은 화면에서 재확인하세요.");
        }

        [MenuItem("Zombie Survivor/Audit unique meshes in scene")]
        private static void InspectScene()
        {
            var seen = new HashSet<Mesh>();
            int flagged = 0;
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable || !seen.Add(mesh)) continue;
                int count = Scan(new[] { filter }, null, local: true);
                if (count == 0) continue;
                flagged++;
                Debug.Log($"중복 면 후보 · {mesh.name} · {count}쌍", filter);
            }
            Debug.Log($"읽을 수 있는 고유 메시 {seen.Count}개 중 {flagged}개를 이동 화면에서 확인하세요.");
        }

        internal static int Scan(IEnumerable<MeshFilter> meshes, Bounds? region, bool local = false)
        {
            var planes = new Dictionary<(int axis, int sign, int bin), List<Face>>();
            int hits = 0;
            foreach (var filter in meshes)
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable) continue;
                var vertices = mesh.vertices;
                var matrix = filter.transform.localToWorldMatrix;
                if (!local)
                    for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
                var tris = mesh.triangles;
                for (int k = 0; k < tris.Length; k += 3)
                {
                    Vector3 a = vertices[tris[k]], b = vertices[tris[k+1]], c = vertices[tris[k+2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    if (normal.sqrMagnitude < 1e-8f) continue;
                    if (region.HasValue)
                    {
                        var box = new Bounds(a, Vector3.zero);
                        box.Encapsulate(b);
                        box.Encapsulate(c);
                        if (!region.Value.Intersects(box)) continue;
                    }
                    for (int axis = 0; axis < 3; axis++)
                    {
                        if (Mathf.Abs(a[axis] - b[axis]) > .0001f || Mathf.Abs(a[axis] - c[axis]) > .0001f) continue;
                        int sign = normal[axis] > 0 ? 1 : -1;
                        int bin = Mathf.FloorToInt(a[axis] * 1000);
                        var face = new Face(a, b, c, axis, filter.name);
                        for (int n = bin - 1; n <= bin + 1; n++)
                        {
                            if (!planes.TryGetValue((axis, sign, n), out var list)) continue;
                            foreach (var prev in list)
                            {
                                if (Mathf.Abs(prev.depth - face.depth) > .001f || prev.Separates(face) || face.Separates(prev)) continue;
                                if (++hits <= 8 && !local) Debug.LogWarning($"Surface overlap {prev.owner} / {face.owner}, axis={axis}, depth={face.depth:F4}", filter);
                            }
                        }
                        var key = (axis, sign, bin);
                        if (!planes.TryGetValue(key, out var group)) planes[key] = group = new List<Face>();
                        group.Add(face);
                    }
                }
            }
            return hits;
        }

        [MenuItem("Zombie Survivor/Check selected collider penetration")]
        private static void CheckCollisions()
        {
            Physics.SyncTransforms();
            int tested = 0, overlaps = 0;
            foreach (var box in Selection.GetFiltered<BoxCollider>(SelectionMode.Deep))
            {
                if (!box.enabled || box.isTrigger) continue;
                tested++;
                foreach (var other in Physics.OverlapBox(box.bounds.center, box.bounds.extents,
                    Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (other.transform == box.transform || !Physics.ComputePenetration(box, box.transform.position,
                        box.transform.rotation, other, other.transform.position, other.transform.rotation,
                        out _, out float depth) || depth < .01f) continue;
                    if (++overlaps <= 12) Debug.LogWarning($"Penetration {box.name} / {other.name}: {depth:F3}m", box);
                }
            }
            Debug.Log($"Selected boxes={tested} contacts over 1cm={overlaps}");
        }

        [MenuItem("Zombie Survivor/Sample camera flicker")]
        private static void SampleView()
        {
            if (!Application.isPlaying || !Camera.main) { Debug.LogWarning("Run in Play Mode."); return; }
            Sample(Camera.main, "view");
        }

        internal static void Sample(Camera camera, string name)
        {
            const int w = 640, h = 360;
            var target = RenderTexture.GetTemporary(w, h, 24);
            var previous = RenderTexture.active;
            var prior = camera.targetTexture;
            var pose = camera.transform;
            Vector3 origin = pose.position;
            Quaternion rotation = pose.rotation;
            var frame = new Texture2D(w, h, TextureFormat.RGB24, false);
            var frames = new Color32[4][];
            int peak = 0;
            string folder = System.IO.Path.GetFullPath("Logs/SurfaceAudit");
            try
            {
                System.IO.Directory.CreateDirectory(folder);
                camera.targetTexture = target;
                for (int i = 0; i < 12; i++)
                {
                    pose.SetPositionAndRotation(origin + rotation * Vector3.right * (i * .002f),
                        rotation * Quaternion.Euler(0, i * .018f, 0));
                    camera.Render();
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    frame.Apply();
                    frames[i % 4] = frame.GetPixels32();
                    if (i >= 3) peak = Mathf.Max(peak, Alternating(frames[(i-3)%4], frames[(i-2)%4],
                        frames[(i-1)%4], frames[i%4]));
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"{name}-{i:00}.png"), frame.EncodeToPNG());
                }
                Debug.Log($"Surface audit {name} peak alternating pixels={peak}/{w*h}. Review captures for edge aliasing.");
            }
            finally
            {
                pose.SetPositionAndRotation(origin, rotation);
                camera.targetTexture = prior;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(frame);
            }
        }

        // Count pixels alternating bright/dark over four consecutive camera samples.
        internal static int Alternating(Color32[] a, Color32[] b, Color32[] c, Color32[] d)
        {
            static int Value(Color32 p) => (p.r + 2 * p.g + p.b) / 4;
            int count = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int x = Value(a[i]), y = Value(b[i]), z = Value(c[i]), w = Value(d[i]);
                if (Mathf.Abs(x-y) > 40 && Mathf.Abs(x-z) < 15 && Mathf.Abs(y-w) < 15) count++;
            }
            return count;
        }
    }
}

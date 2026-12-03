using System;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class WeaponSwitchDisplay : IDisposable
    {
        private const int PreviewWidth = 144;
        private const int PreviewHeight = 64;
        private static readonly Quaternion PreviewAngle = Quaternion.Euler(12f, 74f, 0f);
        private static readonly Vector3 PreviewLight = new Vector3(-.33f, .74f, .58f).normalized;
        private static readonly Color CurrentTile = new Color(.16f, .24f, .25f, 1);
        private static readonly Color NextTile = new Color(.09f, .15f, .17f, 1);
        private readonly Texture2D[] previews = new Texture2D[5];
        private GUIStyle caption;
        private GUIStyle name;
        private GUIStyle highlighted;

        internal void Draw(Rect button, WeaponController weapons)
        {
            if (Event.current.type != EventType.Repaint) return;
            caption ??= new GUIStyle(PrototypeGUI.Caption) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            name ??= new GUIStyle(PrototypeGUI.Heading) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            if (highlighted == null)
            {
                highlighted = new GUIStyle(caption);
                highlighted.normal.textColor = PrototypeGUI.Accent;
            }

            PrototypeGUI.Panel(button, true);
            const float tileWidth = 72f;
            var current = new Rect(button.x + 6f, button.y + 4f, tileWidth, 55f);
            var next = new Rect(button.xMax - tileWidth - 6f, current.y, tileWidth, current.height);
            DrawTile(current, "Current", weapons.ActiveWeapon.displayName, GetPreview(weapons.ActiveModel, weapons.ModelPalette), true);
            DrawTile(next, "Next", weapons.NextWeapon.displayName, GetPreview(weapons.NextModel, weapons.ModelPalette), false);
            GUI.Label(new Rect(current.xMax, current.y, next.xMin - current.xMax, current.height), "›", name);
            GUI.Label(new Rect(button.x, button.yMax - 18f, button.width, 15f), "Switch  [Space]", caption);
        }

        private void DrawTile(Rect tile, string label, string weaponName, Texture2D preview, bool current)
        {
            PrototypeGUI.Fill(tile, current ? CurrentTile : NextTile);
            GUI.Label(new Rect(tile.x, tile.y, tile.width, 13f), label, current ? highlighted : caption);
            GUI.DrawTexture(new Rect(tile.x + 2f, tile.y + 12f, tile.width - 4f, 30f), preview, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(tile.x, tile.y + 39f, tile.width, 15f), weaponName, name);
        }

        private Texture2D GetPreview(WeaponSettings.WeaponModel model, Texture2D palette)
        {
            int slot = (int)model;
            if (previews[slot] != null) return previews[slot];

            // Cache an orthographic thumbnail of the same mesh used by the equipped weapon.
            Mesh mesh = ArenaModels.Weapon(model);
            Vector3[] points = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Vector2[] swatches = mesh.uv;
            int[] triangles = mesh.triangles;
            var bounds = new Bounds(PreviewAngle * points[0], Vector3.zero);
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = PreviewAngle * points[i];
                bounds.Encapsulate(points[i]);
            }
            float scale = Mathf.Min((PreviewWidth - 12f) / bounds.size.x, (PreviewHeight - 8f) / bounds.size.y);
            var center = new Vector3(PreviewWidth * .5f, PreviewHeight * .5f, 0f);
            for (int i = 0; i < points.Length; i++) points[i] = center + (points[i] - bounds.center) * scale;

            var pixels = new Color32[PreviewWidth * PreviewHeight];
            var depth = new float[pixels.Length];
            for (int i = 0; i < depth.Length; i++) depth[i] = float.NegativeInfinity;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int vertex = triangles[i];
                Vector2 uv = swatches[vertex];
                Color paint = palette != null && palette.isReadable
                    ? palette.GetPixel((int)(uv.x * palette.width), (int)(uv.y * palette.height))
                    : new Color(.57f, .68f, .75f);
                float light = .72f + .28f * Mathf.Clamp01(Vector3.Dot(PreviewAngle * normals[vertex], PreviewLight));
                Color shade = Color.Lerp(paint, Color.white, .23f) * light;
                shade.a = 1f;
                Rasterize(points[vertex], points[triangles[i + 1]], points[triangles[i + 2]], shade, pixels, depth);
            }

            var preview = new Texture2D(PreviewWidth, PreviewHeight, TextureFormat.RGBA32, false)
            {
                name = mesh.name + " preview",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            preview.SetPixels32(pixels);
            preview.Apply(false, true);
            return previews[slot] = preview;
        }

        private static void Rasterize(Vector3 a, Vector3 b, Vector3 c, Color32 shade, Color32[] pixels, float[] depth)
        {
            float area = Edge(a, b, c.x, c.y);
            if (Mathf.Abs(area) < .001f) return;
            int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int right = Mathf.Min(PreviewWidth - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int bottom = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int top = Mathf.Min(PreviewHeight - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float wa = Edge(b, c, x + .5f, y + .5f) / area;
                    float wb = Edge(c, a, x + .5f, y + .5f) / area;
                    float wc = 1f - wa - wb;
                    if (wa < 0 || wb < 0 || wc < 0) continue;
                    int index = y * PreviewWidth + x;
                    float z = wa * a.z + wb * b.z + wc * c.z;
                    if (z <= depth[index]) continue;
                    depth[index] = z;
                    pixels[index] = shade;
                }
            }
        }

        private static float Edge(Vector3 a, Vector3 b, float x, float y) =>
            (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x);

        public void Dispose()
        {
            foreach (Texture2D preview in previews)
                if (preview != null) UnityEngine.Object.Destroy(preview);
        }
    }
}

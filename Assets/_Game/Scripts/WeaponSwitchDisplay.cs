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
        private static readonly Color RearTint = new Color(.60f, .71f, .78f, .86f);
        private readonly Texture2D[] previews = new Texture2D[(int)WeaponSettings.WeaponModel.Fists + 3];
        private (int slot, float depth, Rect rect)[] icons;
        private GUIStyle name;
        private float rotation;
        private float velocity;
        private int count;
        private int sequenceOffset;

        internal void Reset()
        {
            rotation = 0f;
            velocity = 0f;
            count = 1;
            sequenceOffset = 0;
        }

        internal void Advance(WeaponController weapons, float deltaTime)
        {
            if (count != weapons.SlotCount)
            {
                count = weapons.SlotCount;
                sequenceOffset = weapons.SwitchSequence - weapons.ActiveSlot;
                rotation = weapons.ActiveSlot;
                velocity = 0f;
                return;
            }
            int target = weapons.SwitchSequence - sequenceOffset;
            if (rotation == target || deltaTime <= 0f) return;

            rotation = Mathf.SmoothDamp(rotation, target, ref velocity, .105f, Mathf.Infinity, deltaTime);
            if (target - rotation < .005f)
            {
                rotation = target;
                velocity = 0f;
            }
        }

        internal void Draw(Rect button, WeaponController weapons)
        {
            if (Event.current.type != EventType.Repaint) return;
            PrototypeGUI.HudFrame(button, true);
            int count = weapons.SlotCount;
            Rect preview = button;
            if (count > 1 && !Application.isMobilePlatform)
                preview.xMax -= 10f;
            ArrangeIcons(preview, count);
            Color originalColor = GUI.color;
            foreach (var icon in icons)
            {
                GUI.color = originalColor * Color.Lerp(RearTint, Color.white, icon.depth) * new Color(1f, 1f, 1f, .77f);
                var weapon = weapons.WeaponAt(icon.slot);
                GUI.DrawTexture(icon.rect, GetPreview(weapons.ModelFor(weapon), weapons.ModelPalette, weapon.campaignReward), ScaleMode.ScaleToFit);
            }
            GUI.color = originalColor;

            name ??= new GUIStyle(PrototypeGUI.SmallHeading) { fontSize = Application.isMobilePlatform ? 9 : 7, padding = new RectOffset() };
            float footer = button.yMax - (Application.isMobilePlatform ? 14f : 11f);
            string label = weapons.ActiveWeapon.campaignReward ? weapons.ActiveWeapon.displayName : WeaponController.WeaponName(weapons.ModelFor(weapons.ActiveWeapon));
            name.alignment = count > 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            GUI.Label(new Rect(button.x + 3f, footer, count > 1 ? button.width - 24f : button.width - 6f, 11f), label, name);
            if (count > 1)
            {
                GUI.Label(new Rect(button.xMax - 21f, footer, 19f, 11f), "교체", PrototypeGUI.Clock);
                PrototypeGUI.ShortcutHint(button, PrototypeGUI.SpaceKeyLabel);
            }
        }

        private void ArrangeIcons(Rect button, int count)
        {
            if (icons == null || icons.Length != count) icons = new (int, float, Rect)[count];
            float phase = Mathf.Repeat(rotation, count);
            float scale = button.width / 174f;
            float radius = (count == 2 ? 43f : 50f) * scale;
            for (int slot = 0; slot < count; slot++)
            {
                float offset = Mathf.Repeat(slot - phase + count * .5f, count) - count * .5f;
                float angle = offset * (2f * Mathf.PI / count);
                float z = Mathf.Cos(angle);
                float depth = (z + 1f) * .5f;
                float waitingSize = Mathf.Lerp(29f, 53f, depth);
                float size = Mathf.SmoothStep(waitingSize, 112f, 1f - Mathf.Abs(offset)) * scale;
                float height = size * PreviewHeight / PreviewWidth;
                float x = button.center.x + Mathf.Sin(angle) * radius;
                float y = button.y + (21f + z * 5f) * scale;
                var rect = new Rect(x - size * .5f, y - height * .5f, size, height);
                // Back-to-front ordering lets the larger, nearer models cover the smaller ones.
                int index = slot;
                while (index > 0 && icons[index - 1].depth > depth)
                {
                    icons[index] = icons[index - 1];
                    index--;
                }
                icons[index] = (slot, depth, rect);
            }
        }

        private Texture2D GetPreview(WeaponSettings.WeaponModel model, Texture2D palette, bool reward)
        {
            int slot = reward ? previews.Length - (model == WeaponSettings.WeaponModel.Rifle ? 1 : 2) : (int)model;
            if (previews[slot] != null) return previews[slot];

            // Cache an orthographic thumbnail of the same mesh used by the equipped weapon.
            Mesh mesh = reward ? ArenaModels.RewardWeapon(model) : ArenaModels.Weapon(model);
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

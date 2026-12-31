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
        private GUIStyle rounds;
        private (WeaponSettings weapon, int loaded, int reserve, int condition, int capacity, bool reload, bool pad, bool next) last;
        private string amount, spare, detail;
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

        internal void Draw(WeaponController weapons)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect button = PrototypeGUI.SwitchButton;
            Rect supply = PrototypeGUI.SupplyButton;
            Rect preview = new Rect(button.center.x - 28f, button.center.y - 14f, 56, 17);
            int count = weapons.SlotCount;
            HudPaint.GuidancePanel(PrototypeGUI.WeaponPanel);
            PrototypeGUI.Fill(new Rect(button.x + 6, supply.y, button.width - 12, .5f), new Color32(204, 221, 232, 72));
            if (count > 1 && button.Contains(Event.current.mousePosition)) PrototypeGUI.HudFrame(button, true);
            if (supply.Contains(Event.current.mousePosition) && count > 1) PrototypeGUI.HudFrame(supply, true);
            ArrangeIcons(preview, count);
            Color originalColor = GUI.color;
            bool previewNext = weapons.IsUnarmed && count > 1;
            // Only show the other thumbnails while the selector is actually spinning.
            float spin = Mathf.Clamp01(Mathf.Abs(velocity) * .35f);
            foreach (var icon in icons)
            {
                bool front = icon.slot == weapons.ActiveSlot;
                if (!front && (previewNext || spin <= .01f)) continue;
                GUI.color = originalColor * Color.Lerp(RearTint, Color.white, icon.depth) * new Color(1f, 1f, 1f, Mathf.Lerp(.35f, 1f, icon.depth) * (front ? 1f : spin));
                var weapon = previewNext ? weapons.NextWeapon : weapons.WeaponAt(icon.slot);
                GUI.DrawTexture(icon.rect, GetPreview(weapons.ModelFor(weapon), weapons.ModelPalette, weapon.campaignReward), ScaleMode.ScaleToFit);
            }
            GUI.color = originalColor;

            var caption = new Rect(button.x + 4, preview.y + 16, button.width - 8, 12);
            if (count > 1 && !Application.isMobilePlatform)
            {
                caption.width = 34;
                PrototypeGUI.Label(new Rect(caption.xMax + 4, caption.y, 28, 12),
                    SurvivorInput.Hint(PrototypeGUI.SpaceKeyLabel), PrototypeGUI.KeyCaption);
            }
            PrototypeGUI.Label(caption, NameOf(weapons, previewNext ? weapons.NextWeapon : weapons.ActiveWeapon), PrototypeGUI.StatusText);
            DrawSupply(supply, weapons);
        }

        private static string NameOf(WeaponController weapons, WeaponSettings weapon) =>
            weapon.campaignReward ? weapon.displayName : WeaponController.WeaponName(weapons.ModelFor(weapon));

        private void DrawSupply(Rect rect, WeaponController weapons)
        {
            bool next = weapons.IsUnarmed;
            if (next && weapons.SlotCount == 1)
            {
                PrototypeGUI.Label(rect, "자동 공격", PrototypeGUI.StatusText);
                return;
            }
            var weapon = next ? weapons.NextWeapon : weapons.ActiveWeapon;
            var supply = next ? weapons.NextSupply : weapons.Supply;
            bool gun = weapon.magazineSize > 0;
            bool empty = gun && supply.Loaded + supply.Reserve == 0;
            bool broken = supply.Condition == 0;
            var key = (weapon, supply.Loaded, supply.Reserve, supply.Condition, supply.Capacity,
                supply.Reloading, SurvivorInput.UsingPad, next);
            if (last != key)
            {
                last = key;
                string service = SurvivorInput.UsingPad ? "↓" : "R";
                amount = gun ? supply.Loaded.ToString() : "휩쓸기";
                spare = gun ? $"/ {supply.Reserve}" : null;
                detail = next ? "다음 무기 · 현재 주먹" :
                    broken ? $"파손 · {service} 수리" : supply.Reloading ? "장전 중" :
                    empty ? "탄약 소진" :
                    gun && supply.Loaded < supply.Capacity && supply.Reserve > 0 ?
                        $"내구 {supply.Condition}  {service} 장전" : $"내구 {supply.Condition}";
            }
            float y = rect.center.y - 16;
            var top = new Rect(rect.center.x - 28, y + 1, 56, 16);
            Color before = GUI.color;
            if (gun)
            {
                rounds ??= new GUIStyle(PrototypeGUI.VitalValue) { fontSize = 13 };
                if (supply.Loaded == 0) GUI.color = HudPaint.Coral;
                else if (supply.Loaded <= supply.Capacity / 4) GUI.color = HudPaint.Amber;
                PrototypeGUI.Label(new Rect(top.x, y + 1, 23, 16), amount, rounds);
                GUI.color = before;
                PrototypeGUI.Label(new Rect(top.x + 26, y + 3, top.width - 26, 14), spare, PrototypeGUI.HudDetail);
            }
            else PrototypeGUI.Label(top, amount, PrototypeGUI.Clock);
            if (broken || empty) GUI.color = HudPaint.Coral;
            PrototypeGUI.Label(new Rect(rect.x + 1, y + 15, rect.width - 2, 11), detail, PrototypeGUI.KeyCaption);
            GUI.color = before;
            HudPaint.Meter(new Rect(rect.x + 6, y + 26, rect.width - 12, 3.5f),
                supply.Reloading ? supply.ReloadProgress : (float)supply.Condition / weapon.durability,
                supply.Reloading ? Color.cyan : supply.Condition < 4 ? HudPaint.Coral : HudPaint.Amber);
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

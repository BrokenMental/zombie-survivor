using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZombieSurvivor
{
    internal sealed class ExplorationMap : IDisposable
    {
        private const int Size = 240;
        private static readonly Color32 TrailColor = new Color32(192, 196, 200, 255);
        private const int Resolution = 896;
        private readonly List<Vector2> trail = new(256);
        private readonly bool[] visited = new bool[Size * Size];
        private readonly Texture2D texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true)
        {
            name = "District exploration",
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        private Bounds bounds;
        private ArenaDistrict.Theme? theme;
        private Vector2 previous;
        private Vector3 startPosition, startFacing;
        private bool exploring;
        private Rect view;
        private int pointers;
        private Vector2 lastFocus;
        private float lastSpan, nextScan;
        private bool dragging;
        internal enum Icon { Chest, Power, Destination, Wardrobe, Bag }
        private sealed class Landmark
        {
            internal Vector3 target;
            internal Icon icon;
            internal bool seen;
            internal ArenaDistrict.PowerGenerator generator;
            internal ArenaDistrict.WeaponContainer container;
            internal ArenaDistrict.PickableItem item;
            internal bool Available => (container == null || icon == Icon.Wardrobe || !container.IsOpen)
                && (item == null || item.IsAvailable);
        }
        private readonly List<Landmark> landmarks = new();
        private readonly List<Vector2> placedIcons = new(16);

        internal void Reset(Bounds ground, ArenaDistrict district, Vector3 start)
        {
            // Leave room beyond the walkable rectangle for the ridgeline and the sea.
            ground.Expand(new Vector3(84f, 0f, 84f));
            if (!bounds.Equals(ground) || theme != district?.CurrentMapTheme)
            {
                theme = district?.CurrentMapTheme;
                bounds = ground;
                var terrainPixels = new Color32[Resolution * Resolution];
                district?.PaintMap(terrainPixels, Resolution, ground);
                texture.SetPixels32(terrainPixels);
                texture.Apply(true);
            }
            BuildLandmarks(district);
            trail.Clear();
            Array.Clear(visited, 0, visited.Length);
            previous = MapPosition(start);
            Mark(previous);
            WaitForMovement(start, Vector3.forward);
        }

        internal void WaitForMovement(Vector3 position, Vector3 facing)
        {
            startPosition = position;
            startFacing = facing;
            exploring = false;
        }

        internal void Track(Vector3 position)
        {
            Vector2 next = MapPosition(position);
            float distance = Vector2.Distance(previous, next) * Size;
            if (distance < .001f) return;
            // Skip the intervening area if the player is relocated a large distance.
            int steps = distance > 4f ? 1 : Mathf.CeilToInt(distance * 2f);
            for (int i = 1; i <= steps; i++)
                Mark(Vector2.Lerp(previous, next, i / (float)steps));
            previous = next;
        }

        private Vector2 MapPosition(Vector3 position) => new Vector2(
            Mathf.InverseLerp(bounds.min.x, bounds.max.x, position.x),
            Mathf.InverseLerp(bounds.min.z, bounds.max.z, position.z));

        private void Mark(Vector2 point)
        {
            int x = Mathf.Min(Size - 1, (int)(point.x * Size));
            int y = Mathf.Min(Size - 1, (int)(point.y * Size));
            int index = y * Size + x;
            if (visited[index]) return;
            visited[index] = true;
            trail.Add(point);
        }

        internal Rect FullRect
        {
            get
            {
                float width = PrototypeGUI.FullMapSize;
                float height = width * bounds.size.z / bounds.size.x;
                return new Rect((PrototypeGUI.Width - width) * .5f, (PrototypeGUI.Height - height) * .5f - 9f, width, height);
            }
        }

        internal void BeginView()
        {
            view = new Rect(0f, 0f, 1f, 1f);
            pointers = 0;
        }

        private static Vector2 ToMap(Rect rect, Vector2 point) =>
            new((point.x - rect.x) / rect.width, (rect.yMax - point.y) / rect.height);

        // Anchor the same location under the cursor or the midpoint of the two fingers.
        private void MoveView(Rect rect, Vector2 from, Vector2 to, float factor)
        {
            Vector2 anchor = view.position + ToMap(rect, from) * view.width;
            float size = Mathf.Clamp(view.width / factor, 1f / 24f, 1f);
            Vector2 start = anchor - ToMap(rect, to) * size;
            view = new Rect(Mathf.Clamp(start.x, 0f, 1f - size), Mathf.Clamp(start.y, 0f, 1f - size), size, size);
        }

        internal bool ReadViewInput()
        {
            Rect rect = FullRect;
            if (SurvivorInput.UsingPad)
            {
                var pad = SurvivorInput.Pad;
                float zoom = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                Vector2 pan = Vector2.Scale(SurvivorInput.Stick, new Vector2(-1, 1));
                if (pan.sqrMagnitude > 0 || zoom != 0)
                {
                    float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                    MoveView(rect, rect.center, rect.center + pan * (dt * rect.width), Mathf.Exp(zoom * dt * 2f));
                }
            }
            int count = 0;
            Vector2 first = default, second = default;
            if (Touchscreen.current != null)
            {
                foreach (var finger in Touchscreen.current.touches)
                {
                    if (!finger.press.isPressed) continue;
                    Vector2 pos = PrototypeGUI.FromScreen(finger.position.ReadValue());
                    if (count++ == 0) first = pos;
                    else { second = pos; break; }
                }
            }
            var mouse = Mouse.current;
            if (count == 0 && mouse != null)
            {
                first = PrototypeGUI.FromScreen(mouse.position.ReadValue());
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0 && rect.Contains(first))
                    MoveView(rect, first, first, Mathf.Pow(1.35f, Mathf.Sign(wheel)));
                if (mouse.leftButton.isPressed) count = 1;
            }

            Vector2 focus = count == 2 ? (first + second) * .5f : first;
            float span = count == 2 ? Vector2.Distance(first, second) : 0f;
            if (count != pointers) dragging = count > 0 && rect.Contains(focus);
            else if (dragging)
            {
                float factor = span > 1f && lastSpan > 1f ? span / lastSpan : 1f;
                MoveView(rect, lastFocus, focus, factor);
            }
            pointers = count;
            lastFocus = focus;
            lastSpan = span;
            return count == 2;
        }

        private void BuildLandmarks(ArenaDistrict district)
        {
            landmarks.Clear();
            nextScan = 0f;
            BeginView();
            if (district == null) return;
            foreach (var generator in district.PowerGenerators)
                landmarks.Add(new Landmark { target = generator.ButtonTarget, generator = generator, icon = Icon.Power });
            foreach (var container in district.WeaponContainers)
            {
                if (container.OpenPrompt != "보물상자 열기" && container.OpenPrompt != "옷장 열기") continue;
                landmarks.Add(new Landmark { target = container.Target, container = container,
                    icon = container.OpenPrompt == "보물상자 열기" ? Icon.Chest : Icon.Wardrobe });
            }
            foreach (var item in district.Pickables)
                if (item.DisplayName == "가방")
                    landmarks.Add(new Landmark { target = item.Target, item = item, icon = Icon.Bag });
        }

        internal void Discover(EncounterSession session, ArenaDistrict district, bool immediate = false)
        {
            if (district == null || session.IsCinematicPlaying || (!immediate && Time.time < nextScan)) return;
            nextScan = Time.time + .1f;
            Vector3 position = session.Player.transform.position;
            Vector3 facing = session.Vision.Facing;
            // The direction chosen by the opening sequence is not a player discovery.
            if (!exploring)
            {
                Vector3 step = position - startPosition;
                step.y = 0f;
                if (step.sqrMagnitude < .01f && Vector3.Dot(startFacing, facing) > .999f) return;
                exploring = true;
            }
            foreach (var landmark in landmarks)
                if (!landmark.seen && landmark.Available && Visible(landmark.target))
                    landmark.seen = true;
            bool Visible(Vector3 point)
            {
                Vector3 delta = point - position;
                if (Mathf.Abs(delta.y) > 1.8f || delta.sqrMagnitude > 49f) return false;
                delta.y = 0f;
                return delta.sqrMagnitude > .0001f && Vector3.Dot(delta, facing) >= .75f * delta.magnitude
                    && !ArenaCover.Blocks(position + Vector3.up * .35f, point)
                    && session.Vision.CanSee(point);
            }
        }

        // The attachment is a snapshot. It never changes exploration or pan/zoom state.
        internal void DrawAttachment(Rect rect, Vector3 senderFix, Vector3 destination)
        {
            float height = rect.width * bounds.size.z / bounds.size.x;
            rect.y += (rect.height - height) * .5f;
            rect.height = height;
            Vector2 Project(Vector3 world)
            {
                Vector2 uv = MapPosition(world);
                return new Vector2(rect.x + uv.x * rect.width, rect.yMax - uv.y * rect.height);
            }
            GUI.DrawTexture(rect, texture);
            Vector2 here = Project(senderFix);
            HudPaint.Dot(here, 8f, Color.black);
            HudPaint.Dot(here, 5f, Color.cyan);
            const float flagSize = 13f;
            HudPaint.MapIcon(FlagCenter(Project(destination), rect, flagSize), flagSize, Icon.Destination, false);
        }

        internal void Draw(Rect rect, Vector3 position, bool full, Vector3? destination)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 point = MapPosition(position);
            Rect region = view;
            if (!full)
            {
                float w = Mathf.Min(1f, 64f / bounds.size.x), h = Mathf.Min(1f, 64f / bounds.size.z);
                region = new Rect(Mathf.Clamp(point.x - w * .5f, 0, 1 - w),
                    Mathf.Clamp(point.y - h * .5f, 0, 1 - h), w, h);
            }
            GUI.DrawTextureWithTexCoords(rect, texture, region, false);

            Vector2 ToScreen(Vector2 uv) => new(rect.x + rect.width * (uv.x - region.x) / region.width,
                rect.yMax - rect.height * (uv.y - region.y) / region.height);
            Vector2 player = ToScreen(point);
            float diameter = Mathf.Clamp(rect.width / (region.width * Size), 1.3f, 3f);
            foreach (var step in trail)
            {
                if (!region.Contains(step)) continue;
                Vector2 dot = ToScreen(step);
                if ((dot - player).sqrMagnitude > 25f)
                    HudPaint.Dot(dot, diameter, TrailColor);
            }
            float size = full ? Mathf.Lerp(8f, 21f, Mathf.InverseLerp(1f, 16f, 1f / region.width)) : 8f;
            float minGap = size * .92f;
            int legend = 0;
            placedIcons.Clear();
            if (destination.HasValue)
            {
                Vector2 goal = ToScreen(MapPosition(destination.Value));
                if (full) legend |= 1 << (int)Icon.Destination;
                placedIcons.Add(DrawDestination(rect, player, goal, full));
            }
            for (int pass = 0; pass < 4; pass++)
            {
                Icon targetIcon = pass switch
                {
                    0 => Icon.Power,
                    1 => Icon.Bag,
                    2 => Icon.Chest,
                    _ => Icon.Wardrobe
                };
                foreach (var landmark in landmarks)
                {
                    if (!landmark.seen || !landmark.Available || landmark.icon != targetIcon) continue;
                    MarkObject(landmark.target, landmark.icon, landmark.generator != null && landmark.generator.IsRunning);
                }
            }
            if (rect.Contains(player))
            {
                player.x = Mathf.Clamp(player.x, rect.x + 5f, rect.xMax - 5f);
                player.y = Mathf.Clamp(player.y, rect.y + 5f, rect.yMax - 5f);
                HudPaint.Dot(player, 10f, new Color32(9, 24, 35, 255));
                HudPaint.Dot(player, 6f, HudPaint.Silver);
                HudPaint.Dot(player, 3f, Color.white);
            }
            if (full) DrawLegend(rect, legend);
            else PlaceMapKey(rect, player);

            void MarkObject(Vector3 target, Icon icon, bool active)
            {
                Vector2 p = ToScreen(MapPosition(target));
                if (!rect.Contains(p)) return;
                legend |= 1 << (int)icon;
                float radius = size * .5f;
                float gap = destination.HasValue ? Mathf.Max(minGap, radius + (full ? 10f : 6f)) : minGap;
                p = SeparateIcon(p, player, radius + 5f, gap, rect, radius);
                placedIcons.Add(p);
                HudPaint.MapIcon(p, size, icon, active);
            }
        }

        internal Rect MapKey { get; private set; }

        private void PlaceMapKey(Rect rect, Vector2 player)
        {
            // Keep position markers accurate. If one occupies the corner, slide the key along the edge.
            for (int slot = 0; slot < 6; slot++)
            {
                Rect key = new Rect(rect.xMax - 12 - slot % 3 * 12, rect.yMax - 11 - slot / 3 * 11, 11, 10);
                MapKey = key;
                Rect clearance = Rect.MinMaxRect(key.x - 6, key.y - 6, key.xMax + 6, key.yMax + 6);
                if (clearance.Contains(player)) continue;
                bool occupied = false;
                foreach (Vector2 marker in placedIcons)
                    if (clearance.Contains(marker)) { occupied = true; break; }
                if (!occupied) break;
            }
        }

        // The white pole sits four units left of centre and ends six units below it.
        private static Vector2 FlagCenter(Vector2 goal, Rect map, float size)
        {
            float unit = size / 20f;
            return new Vector2(Mathf.Clamp(goal.x + 4 * unit, map.xMin + 5 * unit, map.xMax - 5 * unit),
                Mathf.Clamp(goal.y - 6 * unit, map.yMin + 6 * unit, map.yMax - 6 * unit));
        }

        private static Vector2 DrawDestination(Rect rect, Vector2 player, Vector2 goal, bool full)
        {
            float radius = full ? 10f : 6f;
            var inset = new Rect(rect.x + radius, rect.y + radius, rect.width - radius * 2, rect.height - radius * 2);
            if (inset.Contains(goal))
            {
                // Keep the tip at the true location even when the player reaches the flag.
                float size = radius * 2f;
                Vector2 pin = FlagCenter(goal, rect, size);
                if ((goal - player).sqrMagnitude < 225f)
                {
                    pin.y = goal.y + (goal.y < rect.center.y ? 16f : -16f);
                    PrototypeGUI.Segment(goal, new Vector2(goal.x, pin.y), Color.white, size * .1f);
                }
                HudPaint.MapIcon(pin, size, Icon.Destination, false);
                return pin;
            }
            else
            {
                Vector2 origin = rect.center;
                Vector2 delta = goal - origin;
                float scale = Mathf.Max(Mathf.Abs(delta.x) / inset.width, Mathf.Abs(delta.y) / inset.height);
                Vector2 p = origin + delta * (.5f / scale);
                Vector2 dir = delta.normalized;
                Vector2 side = new Vector2(-dir.y, dir.x);
                HudPaint.Dot(p, radius * 2, new Color32(9, 24, 35, 245));
                Vector2 tip = p + dir * (radius * .56f);
                Vector2 tail = p - dir * (radius * .44f);
                PrototypeGUI.Segment(tail + side * (radius * .48f), tip, HudPaint.Amber, 2.3f);
                PrototypeGUI.Segment(tail - side * (radius * .48f), tip, HudPaint.Amber, 2.3f);
                return p;
            }
        }

        private Vector2 SeparateIcon(Vector2 p, Vector2 playerPos, float playerGap, float iconGap, Rect rect, float radius)
        {
            for (int iter = 0; iter < 5; iter++)
            {
                Vector2 fromPlayer = p - playerPos;
                if (fromPlayer.sqrMagnitude < playerGap * playerGap)
                {
                    Vector2 dir = fromPlayer.sqrMagnitude > .01f ? fromPlayer.normalized
                        : new Vector2(Mathf.Cos(placedIcons.Count * 2.39996f), Mathf.Sin(placedIcons.Count * 2.39996f));
                    p = playerPos + dir * playerGap;
                }
                for (int i = 0; i < placedIcons.Count; i++)
                {
                    Vector2 delta = p - placedIcons[i];
                    float sqr = delta.sqrMagnitude;
                    if (sqr >= iconGap * iconGap) continue;
                    float angle = (placedIcons.Count * 1.7f + i + 1) * 2.39996f;
                    Vector2 dir = sqr > .001f ? delta / Mathf.Sqrt(sqr) : new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    p = placedIcons[i] + dir * iconGap;
                }
                p.x = Mathf.Clamp(p.x, rect.xMin + radius, rect.xMax - radius);
                p.y = Mathf.Clamp(p.y, rect.yMin + radius, rect.yMax - radius);
            }
            return p;
        }

        private static readonly string[] IconLabels = { "보물상자", "발전기", "목적지", "옷장", "가방" };
        private static void DrawLegend(Rect map, int legend)
        {
            var row = new Rect(map.x, map.yMax + 2f, map.width, 19f);
            PrototypeGUI.HudFrame(row, false);
            if (legend == 0)
            {
                GUI.Label(row, "가까이서 바라본 물체가 지도에 기록됩니다", PrototypeGUI.Clock);
                return;
            }
            float x = row.x + 6f;
            for (int i = 0; i < IconLabels.Length; i++)
            {
                if ((legend & (1 << i)) == 0) continue;
                HudPaint.MapIcon(new Vector2(x + 5f, row.center.y), 11f, (Icon)i, false);
                GUI.Label(new Rect(x + 13f, row.y, 39f, row.height), IconLabels[i], PrototypeGUI.HudDetail);
                x += 14 + IconLabels[i].Length * 10;
            }
        }

        public void Dispose() => UnityEngine.Object.Destroy(texture);
    }
}

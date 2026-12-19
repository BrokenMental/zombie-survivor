using System;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class ExplorationMap : IDisposable
    {
        private const int Size = 240;
        private static readonly Color32 TrailColor = new Color32(130, 222, 207, 255);
        private Color32[] terrainPixels;
        private readonly Color32[] pixels = new Color32[Size * Size];
        private readonly bool[] visited = new bool[Size * Size];
        private readonly Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = "District exploration",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        private Bounds bounds;
        private Vector2 previous;
        private bool dirty;

        internal void Reset(Bounds ground, ArenaDistrict district, Vector3 start)
        {
            if (terrainPixels == null || !bounds.Equals(ground))
            {
                bounds = ground;
                terrainPixels ??= new Color32[Size * Size];
                PaintTerrain(ground, district);
            }
            Array.Copy(terrainPixels, pixels, pixels.Length);
            Array.Clear(visited, 0, visited.Length);
            previous = MapPosition(start);
            Mark(previous);
            dirty = true;
        }

        private void PaintTerrain(Bounds ground, ArenaDistrict district)
        {
            Vector3 min = ground.min;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var world = new Vector3(min.x + (x + .5f) / Size * ground.size.x, ground.max.y,
                        min.z + (y + .5f) / Size * ground.size.z);
                    Color terrain = district != null ? district.MapTerrainAt(world) : Color.gray;
                    terrainPixels[y * Size + x] = Color.Lerp(new Color(.025f, .04f, .055f), terrain, .17f);
                }
            }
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
            pixels[index] = TrailColor;
            dirty = true;
        }

        internal void Draw(Rect rect, Vector3 position, bool full, ArenaDistrict district = null, bool powerOn = false, Vector3 rescuePoint = default)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (dirty)
            {
                texture.SetPixels32(pixels);
                texture.Apply(false);
                dirty = false;
            }

            Vector2 point = MapPosition(position);
            Rect view = new Rect(0, 0, 1, 1);
            if (!full)
            {
                float margin = 32f / bounds.size.x;
                float vertical = 32f / bounds.size.z;
                view = new Rect(Mathf.Clamp(point.x - margin, 0, 1 - 2 * margin),
                    Mathf.Clamp(point.y - vertical, 0, 1 - 2 * vertical), 2 * margin, 2 * vertical);
            }
            Color previousColor = GUI.color;
            Color mapTint = previousColor;
            mapTint.a *= full ? .78f : .63f;
            GUI.color = mapTint;
            GUI.DrawTextureWithTexCoords(rect, texture, view, true);
            GUI.color = previousColor;
            if (district != null)
            {
                foreach (var gen in district.PowerGenerators)
                    DrawMarker(rect, view, gen.Target, gen.IsRunning ? PrototypeGUI.Accent : new Color(1f, .78f, .24f), 5f);
                foreach (var container in district.WeaponContainers)
                    if (!container.IsOpen && container.OpenPrompt == "보물상자 열기")
                        DrawMarker(rect, view, container.Target, new Color(.98f, .86f, .40f), 4f);
                if (powerOn || district.HasRescuePier)
                    DrawMarker(rect, view, rescuePoint, new Color(.35f, 1f, .95f), 7f);
            }
            Vector2 marker = new Vector2(rect.x + rect.width * (point.x - view.x) / view.width,
                rect.yMax - rect.height * (point.y - view.y) / view.height);
            marker.x = Mathf.Clamp(marker.x, rect.x + 9, rect.xMax - 9);
            marker.y = Mathf.Clamp(marker.y, rect.y + 9, rect.yMax - 9);
            HudPaint.Dot(marker, 12f, new Color(.22f, .95f, .82f, .25f));
            HudPaint.Dot(marker, 7f, HudPaint.Mint);
            HudPaint.Dot(marker, 4f, Color.white);
        }

        private void DrawMarker(Rect rect, Rect view, Vector3 worldPosition, Color color, float size)
        {
            Vector2 map = MapPosition(worldPosition);
            if (map.x < view.x || map.x > view.xMax || map.y < view.y || map.y > view.yMax) return;
            float x = rect.x + rect.width * (map.x - view.x) / view.width;
            float y = rect.yMax - rect.height * (map.y - view.y) / view.height;
            HudPaint.Dot(new Vector2(x, y), size, color);
        }

        public void Dispose() => UnityEngine.Object.Destroy(texture);
    }
}

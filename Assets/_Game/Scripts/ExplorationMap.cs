using System;
using UnityEngine;

namespace ZombieSurvivor
{
    internal sealed class ExplorationMap : IDisposable
    {
        private const int Size = 120;
        private const float MiniFraction = .26f;
        private static readonly Color32 TrailColor = new Color32(130, 222, 207, 255);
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
            bounds = ground;
            Array.Clear(visited, 0, visited.Length);
            Vector3 min = ground.min;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var world = new Vector3(min.x + (x + .5f) / Size * ground.size.x, ground.max.y,
                        min.z + (y + .5f) / Size * ground.size.z);
                    Color terrain = district != null ? district.MapTerrainAt(world) : Color.gray;
                    pixels[y * Size + x] = Color.Lerp(new Color(.025f, .04f, .055f), terrain, .17f);
                }
            }
            previous = MapPosition(start);
            Mark(previous);
            dirty = true;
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

        internal void Draw(Rect rect, Vector3 position, Vector3 facing, bool full)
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
                float margin = MiniFraction * .5f;
                view = new Rect(Mathf.Clamp(point.x - margin, 0, 1 - MiniFraction),
                    Mathf.Clamp(point.y - margin, 0, 1 - MiniFraction), MiniFraction, MiniFraction);
            }
            Color previousColor = GUI.color;
            Color mapTint = previousColor;
            mapTint.a *= full ? .83f : .84f;
            GUI.color = mapTint;
            GUI.DrawTextureWithTexCoords(rect, texture, view, true);
            GUI.color = previousColor;
            Vector2 marker = new Vector2(rect.x + rect.width * (point.x - view.x) / view.width,
                rect.yMax - rect.height * (point.y - view.y) / view.height);
            marker.x = Mathf.Clamp(marker.x, rect.x + 9, rect.xMax - 9);
            marker.y = Mathf.Clamp(marker.y, rect.y + 9, rect.yMax - 9);
            Matrix4x4 previousMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg, marker);
            PrototypeGUI.Fill(new Rect(marker.x - 2f, marker.y - 8f, 4f, 8f), PrototypeGUI.Accent);
            PrototypeGUI.Fill(new Rect(marker.x - 4f, marker.y - 4f, 8f, 8f), PrototypeGUI.Accent);
            GUI.matrix = previousMatrix;
        }

        public void Dispose() => UnityEngine.Object.Destroy(texture);
    }
}

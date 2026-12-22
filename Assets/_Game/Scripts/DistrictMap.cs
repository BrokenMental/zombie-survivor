using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private enum MapMaterial { Mountain, Roof, Foliage, Debris, Marking, Pool }
        private readonly List<(Transform pose, Mesh mesh, MapMaterial material)> mapMeshes = new();
        private readonly List<Bounds> mapRoofs = new();

        // Bake once per district. Dynamic objects and discovery icons never enter the terrain layer.
        internal void PaintMap(Color32[] pixels, int size, Bounds area)
        {
            float dx = area.size.x / size, dz = area.size.z / size;
            float left = area.min.x + dx * .5f, bottom = area.min.z + dz * .5f;
            var heights = new float[pixels.Length];
            for (int j = 0; j < size; j++)
            {
                float z = bottom + j * dz - bounds.center.z;
                for (int i = 0; i < size; i++)
                    pixels[j * size + i] = GroundTint(left + i * dx - bounds.center.x, z);
            }

            foreach (var park in mapParks)
            {
                if (activeTheme == Theme.BotanicalGarden && park.size.x > 20f) continue;
                PaintLot(park, true);
            }
            foreach (var roof in mapRoofs) PaintLot(roof, false);

            var vertices = new List<Vector3>();
            var indices = new List<int>();
            foreach (var (pose, mesh, material) in mapMeshes)
            {
                mesh.GetVertices(vertices);
                mesh.GetTriangles(indices, 0);
                var matrix = pose.localToWorldMatrix;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 p = matrix.MultiplyPoint3x4(vertices[i]);
                    vertices[i] = new Vector3((p.x - left) / dx, p.y - bounds.max.y, (p.z - bottom) / dz);
                }
                for (int k = 0; k < indices.Count; k += 3)
                    Project(vertices[indices[k]], vertices[indices[k + 1]], vertices[indices[k + 2]], material);
            }

            void PaintLot(Bounds lot, bool park)
            {
                int x0 = Mathf.RoundToInt((lot.min.x - left) / dx), x1 = Mathf.RoundToInt((lot.max.x - left) / dx);
                int z0 = Mathf.RoundToInt((lot.min.z - bottom) / dz), z1 = Mathf.RoundToInt((lot.max.z - bottom) / dz);
                int shadow = park ? 0 : Mathf.Clamp(Mathf.RoundToInt(lot.size.y * .25f / dx), 1, 7);
                for (int z = Mathf.Max(0, z0 - shadow); z <= Mathf.Min(size - 1, z1); z++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(size - 1, x1 + shadow); x++)
                {
                    int k = z * size + x;
                    if (park)
                    {
                        float fx = (2f * x - x0 - x1) / (x1 - x0);
                        float fz = (2f * z - z0 - z1) / (z1 - z0);
                        if (fx * fx + fz * fz < 1.15f) pixels[k] = new Color32(59, 116, 89, 255);
                    }
                    else if (x > x1 || z < z0) pixels[k] = new Color32(34, 48, 54, 255);
                    else if (x == x0 || z == z1) pixels[k] = new Color32(229, 218, 187, 255);
                    else if (x == x1 || z == z0) pixels[k] = new Color32(104, 98, 87, 255);
                    else pixels[k] = lot.size.y > 8 ? new Color32(205, 180, 136, 255) : new Color32(161, 151, 133, 255);
                }
            }

            // Interpolate the actual triangle heights in plan view, keeping only the top surface.
            void Project(Vector3 a, Vector3 b, Vector3 c, MapMaterial material)
            {
                Vector3 u = b - a, v = c - a;
                float det = u.x * v.z - v.x * u.z;
                if (Mathf.Abs(det) < .001f) return;
                var low = Vector3.Min(a, Vector3.Min(b, c));
                var high = Vector3.Max(a, Vector3.Max(b, c));
                int x0 = Mathf.Max(0, Mathf.CeilToInt(low.x)), x1 = Mathf.Min(size - 1, Mathf.FloorToInt(high.x));
                int z0 = Mathf.Max(0, Mathf.CeilToInt(low.z)), z1 = Mathf.Min(size - 1, Mathf.FloorToInt(high.z));
                float slope = ((u.y * v.z - v.y * u.z) / dx - (u.x * v.y - v.x * u.y) / dz) / det;
                float light = Mathf.Clamp(slope * .22f, -.23f, .23f);
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float s = ((x - a.x) * v.z - (z - a.z) * v.x) / det;
                    float t = ((z - a.z) * u.x - (x - a.x) * u.z) / det;
                    if (s < 0 || t < 0 || s + t > 1) continue;
                    float h = a.y + u.y * s + v.y * t;
                    int k = z * size + x;
                    if (h <= heights[k]) continue;
                    heights[k] = h;
                    Color tint = material switch
                    {
                        MapMaterial.Mountain => Color.Lerp(new Color32(36, 81, 69, 255), new Color32(213, 212, 172, 255), h / 34f),
                        MapMaterial.Foliage => new Color32(69, 142, 91, 255),
                        MapMaterial.Debris => Color.Lerp(new Color32(93, 77, 71, 255), new Color32(208, 138, 97, 255), h / 3),
                        MapMaterial.Marking => new Color32(167, 173, 167, 255),
                        MapMaterial.Pool => new Color32(47, 169, 188, 255),
                        _ => new Color32(184, 162, 128, 255)
                    };
                    float value = 1f + light;
                    if (material == MapMaterial.Mountain && h % 5 < .42f) value *= .77f;
                    pixels[k] = new Color(tint.r * value, tint.g * value, tint.b * value);
                }
            }
        }

        private Color32 GroundTint(float x, float z)
        {
            float east = bounds.extents.x - x, south = bounds.extents.z + z;
            float shore = Mathf.Min(east, south);
            if (shore < 0)
            {
                if (shore > -1.3f) return new Color32(142, 214, 204, 255);
                if (shore > -6) return new Color32(42, 127, 145, 255);
                return new Color32(27, 79, 106, 255);
            }
            if (x < -bounds.extents.x || z > bounds.extents.z) return new Color32(33, 72, 63, 255);
            if (activeTheme == Theme.SeasidePromenade && (east < 34 || south < 24))
            {
                bool walk = south >= 12 && south < 18 || east >= 15 && east < 21 && south >= 18;
                return walk ? new Color32(144, 97, 70, 255) : new Color32(205, 178, 126, 255);
            }
            static float Lane(float p) => Mathf.Abs(Mathf.Repeat(p + StreetSpacing * .5f, StreetSpacing) - StreetSpacing * .5f);
            if (activeTheme == Theme.BotanicalGarden && (Mathf.Abs(x) > 103 || Mathf.Abs(z) > 103))
            {
                static bool Path(float a, float b) => Mathf.Abs(b) > 103 &&
                    Lane(a - 4 * Mathf.Sin((Mathf.Abs(b) - 103) * .09f)) <= 2;
                return Path(x, z) || Path(z, x) ? new Color32(183, 158, 106, 255) : new Color32(42, 89, 70, 255);
            }
            if (StreetOffset(x, z) < -.1f) return new Color32(60, 53, 49, 255);
            float ax = Lane(x), az = Lane(z);
            float lane = Mathf.Min(ax, az);
            if (lane < .32f && Mathf.Max(ax, az) > 6 && Mathf.Repeat(ax < az ? z : x, 6) < 3)
                return new Color32(136, 135, 109, 255);
            // Rounded curb returns at street intersections.
            if (ax < 8 && az < 8) lane = 8 - Mathf.Sqrt((8 - ax) * (8 - ax) + (8 - az) * (8 - az));
            if (lane < 4.8f) return new Color32(45, 58, 70, 255);
            if (lane < 5.6f) return new Color32(134, 147, 144, 255);
            return new Color32(85, 101, 103, 255);
        }
    }
}

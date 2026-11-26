using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class ArenaDistrict : MonoBehaviour
    {
        public const float StreetSpacing = .43f;
        private readonly List<Mesh> buildings = new List<Mesh>();

        private static float CenterOfStreet(float coordinate, float halfSize)
        {
            float spacing = halfSize * StreetSpacing;
            return Mathf.Clamp(Mathf.Round(coordinate / spacing), -2, 2) * spacing;
        }

        internal static Vector3 SnapToStreet(Vector3 point, Bounds ground)
        {
            Vector3 offset = point - ground.center;
            if (Random.value < .5f)
                offset.x = CenterOfStreet(offset.x, ground.extents.x) + Random.Range(-1f, 1f);
            else
                offset.z = CenterOfStreet(offset.z, ground.extents.z) + Random.Range(-1f, 1f);
            return ground.center + offset;
        }

        public static bool IsOnStreet(Vector3 point, Bounds ground)
        {
            Vector3 offset = point - ground.center;
            return Mathf.Abs(offset.x - CenterOfStreet(offset.x, ground.extents.x)) <= ground.extents.x * .0625f
                || Mathf.Abs(offset.z - CenterOfStreet(offset.z, ground.extents.z)) <= ground.extents.z * .0625f;
        }

        internal void Build(Bounds ground, Material material)
        {
            float blockWidth = ground.extents.x * StreetSpacing;
            float blockDepth = ground.extents.z * StreetSpacing;
            int layer = LayerMask.NameToLayer("ArenaCover");
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    int block = row * 4 + column;
                    if (block == 6 || block == 9) continue;
                    var size = new Vector3(blockWidth * (.44f + .047f * (block % 3)),
                        3.6f + .75f * (block % 4), blockDepth * (.44f + .04f * ((block + 1) % 3)));
                    var building = new GameObject("Building " + (block + 1), typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
                    building.layer = layer;
                    building.transform.SetParent(transform);
                    building.transform.position = new Vector3(ground.center.x + (column - 1.5f) * blockWidth,
                        ground.max.y, ground.center.z + (row - 1.5f) * blockDepth);
                    Mesh mesh = ArenaModels.Building(size, block);
                    buildings.Add(mesh);
                    building.GetComponent<MeshFilter>().sharedMesh = mesh;
                    building.GetComponent<MeshRenderer>().sharedMaterial = material;
                    var collider = building.GetComponent<BoxCollider>();
                    collider.center = Vector3.up * (size.y * .5f);
                    collider.size = size;
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var mesh in buildings) Destroy(mesh);
        }
    }
}

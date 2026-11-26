using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed class ArenaDistrict : MonoBehaviour
    {
        public const float StreetSpacing = .43f;
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();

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
            Mesh lamp = Keep(ArenaModels.StreetLight());
            Mesh tree = Keep(ArenaModels.ParkTree());
            Mesh planter = Keep(ArenaModels.Planter());
            Mesh bench = Keep(ArenaModels.Bench());
            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    int block = row * 4 + column;
                    var center = new Vector3(ground.center.x + (column - 1.5f) * blockWidth,
                        ground.max.y, ground.center.z + (row - 1.5f) * blockDepth);
                    Vector3 lampPosition = center - new Vector3(blockWidth * .30f * Mathf.Sign(column - 1.5f), 0,
                        blockDepth * .30f * Mathf.Sign(row - 1.5f));
                    if ((row + column) % 2 == 0)
                        Place(lamp, lampPosition, new Vector3(.24f, 2.6f, .24f), material, layer);
                    if (block == 6 || block == 9)
                    {
                        Place(tree, center + new Vector3(-3.2f, 0, -2.9f), new Vector3(.34f, 2.3f, .34f), material, layer);
                        Place(tree, center + new Vector3(3f, 0, 3.2f), new Vector3(.34f, 2.3f, .34f), material, layer);
                        Place(planter, center + new Vector3(-3.7f, 0, 1.4f), new Vector3(3.4f, .64f, 2.7f), material, layer);
                        Place(planter, center + new Vector3(3.6f, 0, -1.7f), new Vector3(3.4f, .64f, 2.7f), material, layer);
                        var parkBench = Place(bench, center, new Vector3(1.85f, .5f, .62f), material, layer);
                        var back = parkBench.AddComponent<BoxCollider>();
                        back.center = new Vector3(0, .69f, -.25f);
                        back.size = new Vector3(1.85f, .39f, .15f);
                        continue;
                    }
                    var size = new Vector3(blockWidth * (.44f + .047f * (block % 3)),
                        3.6f + .75f * (block % 4), blockDepth * (.44f + .04f * ((block + 1) % 3)));
                    Place(Keep(ArenaModels.Building(size, block)), center, size, material, layer, "Building " + (block + 1));
                }
            }
        }

        private Mesh Keep(Mesh mesh)
        {
            ownedMeshes.Add(mesh);
            return mesh;
        }

        private GameObject Place(Mesh mesh, Vector3 position, Vector3 size, Material material, int layer, string name = null)
        {
            var item = new GameObject(name ?? mesh.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider));
            item.layer = layer;
            item.transform.SetParent(transform);
            item.transform.position = position;
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            var collider = item.GetComponent<BoxCollider>();
            collider.center = Vector3.up * (size.y * .5f);
            collider.size = size;
            return item;
        }

        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes) Destroy(mesh);
        }
    }
}

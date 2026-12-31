using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static Mesh ThrowingStone()
        {
            var model = new ModelBuilder();
            model.ChippedStone();
            return model.Build("Chipped stone");
        }
    }

    public sealed partial class ArenaDistrict
    {
        private void PlaceStones()
        {
            var mesh = SupplyModel(InventoryItem.Stone);
            ThrowVisual = Place(districtRoot, mesh, Vector3.zero, name: "Thrown item").GetComponent<MeshFilter>();
            ThrowVisual.gameObject.SetActive(false);
            // Loose fragments beside the traffic cones, separated from the solid rubble.
            foreach (var point in new[] { new Vector3(3.45f,0,8.1f), new Vector3(4.1f,0,7.65f),
                new Vector3(3.05f,0,16.55f), new Vector3(-9.85f,0,-4.8f) })
            {
                Vector3 groundPoint = At(point.x, 0, point.z);
                PlaceLooseSupply(districtRoot, groundPoint - Vector3.up * mesh.bounds.min.y, InventoryItem.Stone, mesh);
            }
        }
    }
}

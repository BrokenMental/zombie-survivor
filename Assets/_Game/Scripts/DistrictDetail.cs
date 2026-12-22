using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static Mesh DistantShop(Vector3 size, int block)
        {
            var model = new ModelBuilder();
            Paint wall = block % 3 == 0 ? Paint.Rust : block % 3 == 1 ? Paint.Steel : Paint.Peach;
            model.Box(0, size.y * .5f, 0, size.x - .08f, size.y, size.z - .08f, wall, .08f);
            model.Box(0, size.y - .08f, 0, size.x + .1f, .18f, size.z + .1f, Paint.Navy, .05f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(0, size.y * .7f, side * (size.z * .5f - .02f),
                    size.x * .72f, .92f, .05f, Paint.Denim);
                model.Box(0, 1.12f, side * (size.z * .5f - .02f), ShopDoorWidth, 2.24f, .05f, Paint.Boots);
            }
            return model.Build("Distant shop");
        }

        internal static Mesh DistantTree()
        {
            var model = new ModelBuilder();
            model.Profile(Vector3.zero, Paint.Rust, 1, 5, (0,.16f,.16f,0),(2.6f,.11f,.11f,0));
            model.Profile(Vector3.zero, Paint.DeepGreen, .85f, 7, (2,.56f,.53f,0),
                (2.7f,1.4f,1.05f,0), (3.4f,.73f,.72f,0), (3.66f,.14f,.14f,0));
            return model.Build("Distant canopy");
        }
    }

    public sealed partial class ArenaDistrict
    {
        private Mesh distantTree;

        private void AddDetailLevel(GameObject item, Mesh proxy, float transition)
        {
            // Only the renderer changes. Keep physics and all interaction targets on the original.
            var child = new GameObject(proxy.name, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(item.transform, false);
            child.layer = item.layer;
            child.GetComponent<MeshFilter>().sharedMesh = proxy;
            var distant = child.GetComponent<MeshRenderer>();
            distant.sharedMaterial = palette;
            distant.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var group = item.AddComponent<LODGroup>();
            group.SetLODs(new[] {
                new LOD(transition, new Renderer[] { item.GetComponent<MeshRenderer>() }),
                new LOD(0f, new Renderer[] { distant })
            });
            group.RecalculateBounds();
        }
    }
}

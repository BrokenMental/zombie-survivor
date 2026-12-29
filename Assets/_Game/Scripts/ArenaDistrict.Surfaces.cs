using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private Texture2D suiteFinish, suiteGrain, exposure;
        private Material shards, wetFilm;
        private Material dryRoad;

        private void FinishSuite()
        {
            const int w = 1024, h = 128;
            var packed = new Color32[w * h];
            var grain = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Existing atlas: bedding, wood and bare hardware use separate columns.
                int tile = x * 16 / w;
                bool cloth = tile == 1 || tile == 5 || tile == 7;
                bool metal = tile == 13 || tile == 14;
                float fiber = Mathf.Sin(x * 2.42f + Mathf.Sin(.19f * y));
                float cross = Mathf.Sin(y * (cloth ? 1.8f : .43f) + .45f * Mathf.Sin(.25f * x));
                float gloss = (cloth ? .16f : metal ? .68f : .35f) + .065f * cross;
                packed[y*w+x] = new Color(metal ? .86f : 0, 1, 0, gloss);
                grain[y*w+x] = new Color(.5f + (cloth ? .045f : .009f) * fiber, .5f + .046f * cross, 1, 1);
            }
            suiteFinish = MakeDataMap(packed, w, h);
            suiteGrain = MakeDataMap(grain, w, h);
            suiteMaterials.SetTexture("_MetallicGlossMap", suiteFinish);
            suiteMaterials.SetFloat("_Smoothness", 1f);
            suiteMaterials.EnableKeyword("_METALLICSPECGLOSSMAP");
            suiteMaterials.SetTexture("_BumpMap", suiteGrain);
            suiteMaterials.EnableKeyword("_NORMALMAP");
        }

        private static Texture2D MakeDataMap(Color32[] pixels, int w, int h)
        {
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,true,true) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        private void SetShardSurface(GameObject item)
        {
            if (VisualTrial.Stage < 2) return;
            if (shards == null)
            {
                shards = new Material(Resources.Load<Shader>("Glazing"));
                shards.SetFloat("_Shards", 1);
            }
            item.GetComponent<MeshRenderer>().sharedMaterial = shards;
        }

        private void SetStreetWeather()
        {
            if (VisualTrial.Stage < 2 || streetSurface == null) return;
            var renderer = streetSurface.GetComponent<MeshRenderer>();
            if (renderer == null) return;
            if (dryRoad == null) dryRoad = renderer.sharedMaterial;
            if (activeTheme != Theme.BotanicalGarden)
            {
                renderer.sharedMaterials = new[]{ dryRoad };
                return;
            }

            // A shared mask for roofs and the apron protected by each storefront.
            const int resolution = 1024;
            var mask = new Color32[resolution * resolution];
            float sx = resolution / bounds.size.x, sz = resolution / bounds.size.z;
            foreach (var roof in mapStructures)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((roof.min.x - bounds.min.x) * sx));
                int x1 = Mathf.Min(resolution, Mathf.CeilToInt((roof.max.x - bounds.min.x) * sx));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((roof.min.z - bounds.min.z - .85f) * sz));
                int z1 = Mathf.Min(resolution, Mathf.CeilToInt((roof.max.z - bounds.min.z) * sz));
                for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++) mask[z*resolution+x] = new Color32(255,0,0,255);
            }
            if (exposure != null) Destroy(exposure);
            exposure = MakeDataMap(mask, resolution, resolution);
            if (wetFilm == null) wetFilm = new Material(Resources.Load<Shader>("WetFilm"));
            wetFilm.SetTexture("_Roof", exposure);
            wetFilm.SetVector("_Area", new Vector4(bounds.min.x, bounds.min.z, 1 / bounds.size.x, 1 / bounds.size.z));
            renderer.sharedMaterials = new[]{ dryRoad, wetFilm };
        }

        private void ReleaseSurfaces()
        {
            if (carFinishes != null)
                foreach (var finish in carFinishes) Destroy(finish);
            if (wetFilm != null) Destroy(wetFilm);
            if (shards != null) Destroy(shards);
            if (suiteFinish != null) Destroy(suiteFinish);
            if (suiteGrain != null) Destroy(suiteGrain);
            if (exposure != null) Destroy(exposure);
        }
    }
}

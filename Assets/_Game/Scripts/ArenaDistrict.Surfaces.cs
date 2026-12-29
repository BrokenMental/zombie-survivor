using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private Texture2D suiteFinish, suiteGrain, exposure;
        private Material shards, wetFilm;
        private Material dryRoad, blanketCloth;

        // The cover uses the room's colour atlas, but not the metal or high-gloss channels.
        private Material BlanketCloth()
        {
            if (!VisualTrial.Linen) return suiteMaterials;
            if (blanketCloth) return blanketCloth;
            blanketCloth = new Material(suiteMaterials) { name = "Brushed linen" };
            blanketCloth.DisableKeyword("_METALLICSPECGLOSSMAP");
            blanketCloth.DisableKeyword("_NORMALMAP");
            blanketCloth.SetTexture("_MetallicGlossMap", null);
            blanketCloth.SetTexture("_BumpMap", null);
            blanketCloth.SetFloat("_Metallic", 0);
            blanketCloth.SetFloat("_Smoothness", .055f);
            blanketCloth.SetFloat("_SpecularHighlights", 0);
            blanketCloth.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            return blanketCloth;
        }
        private readonly System.Collections.Generic.List<WindSurface> windSurfaces=new();
        private float nextGust;
        private const int WetResolution = 1024;
        private System.Collections.BitArray sheltered;

        // Use the same roof and doorway texels for footprints and road shading.
        internal bool RainExposed(Vector3 point)
        {
            if (activeTheme != Theme.BotanicalGarden || sheltered == null) return false;
            int x = Mathf.FloorToInt((point.x - bounds.min.x) * WetResolution / bounds.size.x);
            int z = Mathf.FloorToInt((point.z - bounds.min.z) * WetResolution / bounds.size.z);
            return (uint)x < WetResolution && (uint)z < WetResolution && !sheltered[z*WetResolution+x];
        }
        private Vector3[] stillTree;
        private Mesh secondTree;

        // Only foliage, loose curtain hems and the shop awning fringe move.
        private sealed class WindSurface
        {
            private readonly Mesh mesh;
            private readonly Vector3[] rest, points;
            private readonly int[] movable;
            private readonly int kind;
            private readonly float phase;
            internal WindSurface(Mesh mesh,int kind,float edge=0,float phase=0)
            {
                this.mesh=mesh;
                this.kind=kind;
                this.phase=phase;
                rest=mesh.vertices;
                points=(Vector3[])rest.Clone();
                var selected=new System.Collections.Generic.List<int>();
                for(int i=0;i<rest.Length;i++)
                {
                    var p=rest[i];
                    if (kind==0 ? p.y>2.2f : kind==1 ? Mathf.Abs(p.x+7.1f)>1.1f &&
                        Mathf.Abs(p.x+7.1f)<1.65f && Mathf.Abs(p.z-8)<.15f && p.y>.65f && p.y<2.5f
                        : Mathf.Abs(p.z)>edge+.34f && p.y>2 && p.y<2.48f)
                        selected.Add(i);
                }
                movable=selected.ToArray();
            }

            internal void Sway(float time)
            {
                if(!mesh) return;
                float gust=Mathf.Sin(time*1.7f+phase)+.36f*Mathf.Sin(time*4.2f+phase*.64f);
                foreach(int i in movable)
                {
                    Vector3 p=rest[i];
                    float wave=.32f*Mathf.Sin(time*3.1f+3*p.x+2*p.y)+gust;
                    if(kind==0)
                    {
                        float flex = p.y-2.2f;
                        p.x+=.062f*flex*wave;
                        p.z+=.017f*flex*Mathf.Sin(time*2.35f+p.x+phase);
                    }
                    else if(kind==1) p.z+=.034f*(2.5f-p.y)*wave;
                    else p.y+=.022f*wave*Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.48f,2.19f,p.y));
                    points[i]=p;
                }
                mesh.SetVertices(points,0,points.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
        }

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
                if (VisualTrial.Materials)
                {
                    float thread = Mathf.PerlinNoise(x*.18f, y*.44f) - .5f;
                    gloss = cloth ? .066f + .026f*thread : gloss + .085f*thread;
                    cross = cloth ? cross*.42f + thread : cross*.8f + thread*1.3f;
                }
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
            const int resolution = WetResolution;
            if (VisualTrial.Atmosphere)
            {
                sheltered ??= new System.Collections.BitArray(resolution*resolution);
                sheltered.SetAll(false);
            }
            var mask = new Color32[resolution * resolution];
            float sx = resolution / bounds.size.x, sz = resolution / bounds.size.z;
            foreach (var roof in mapStructures)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((roof.min.x - bounds.min.x) * sx));
                int x1 = Mathf.Min(resolution, Mathf.CeilToInt((roof.max.x - bounds.min.x) * sx));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((roof.min.z - bounds.min.z - (VisualTrial.Materials ? .65f : .85f)) * sz));
                int z1 = Mathf.Min(resolution, Mathf.CeilToInt((roof.max.z - bounds.min.z + (VisualTrial.Materials ? .65f : 0f)) * sz));
                for (int z = z0; z < z1; z++)
                for (int x = x0; x < x1; x++)
                {
                    if (VisualTrial.Materials)
                    {
                        float outside = Mathf.Abs(bounds.min.z+(z+.5f)/sz-roof.center.z)-roof.extents.z;
                        float along = Mathf.Abs(bounds.min.x+(x+.5f)/sx-roof.center.x);
                        float windowCenter = .5f*roof.extents.x + .25f*ArenaModels.ShopDoorWidth;
                        bool awning = Mathf.Abs(along-windowCenter)<.885f;
                        if (outside > (along < .5f*ArenaModels.ShopDoorWidth+.20f ? .62f : awning ? .54f : .02f)) continue;
                    }
                    mask[z*resolution+x] = new Color32(255,0,0,255);
                    if (sheltered != null) sheltered[z*resolution+x] = true;
                }
            }
            if (exposure != null) Destroy(exposure);
            exposure = MakeDataMap(mask, resolution, resolution);
            if (wetFilm == null) wetFilm = new Material(Resources.Load<Shader>("WetFilm"));
            wetFilm.SetTexture("_Roof", exposure);
            wetFilm.SetFloat("_RoadHeight", bounds.max.y);
            wetFilm.SetVector("_Area", new Vector4(bounds.min.x, bounds.min.z, 1 / bounds.size.x, 1 / bounds.size.z));
            renderer.sharedMaterials = new[]{ dryRoad, wetFilm };
        }

        private void ReleaseSurfaces()
        {
            if (carFinishes != null)
                foreach (var finish in carFinishes) Destroy(finish);
            if (wetFilm != null) Destroy(wetFilm);
            if (shards != null) Destroy(shards);
            if (blanketCloth) Destroy(blanketCloth);
            if (suiteFinish != null) Destroy(suiteFinish);
            if (suiteGrain != null) Destroy(suiteGrain);
            if (exposure != null) Destroy(exposure);
        }
    }
}

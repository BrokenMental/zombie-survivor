using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    // Bake in editor only. The UV layout is shared with ArenaModels.PaletteSwatch.
    public static class BakeActorSurfaces
    {
        private const int Width = 2048, Height = 512;
        private static readonly int[] Colors =
        {
            0x232638, 0x445777, 0x4c7b6f, 0x98c864, 0x43624c, 0xfff5c8, 0x201e2f, 0xe0cc97,
            0xc96843, 0xe2a24f, 0x43c0e1, 0x244d76, 0xecae7f, 0x455c79, 0xa0c3d7, 0xff9b26,
            0xe8b997, 0x2f2725, 0x322a28, 0x362d2a, 0x3b312d, 0x413631
        };

        [MenuItem("Zombie Survivor/Bake character surfaces")]
        public static void Bake()
        {
            Bake("Traveler", false);
            Bake("Undead", true);
            AssetDatabase.SaveAssets();
            Debug.Log("Actor surface bake complete");
        }

        private static Color Rgb(int code) =>
            new Color32((byte)(code >> 16), (byte)(code >> 8), (byte)code, 255);

        private static float Noise(float u, float v) => Mathf.PerlinNoise(11f + u, 3f + v) - .5f;
        private static float Band(float x, float width) => Mathf.Clamp01(1 - Mathf.Abs(x)/width);
        private static float Grain(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x*1836311903 ^ y*297121507);
                n ^= n >> 13;
                n *= 0x85ebca6b;
                return (n & 65535) / 65535f - .5f;
            }
        }

        private static void Bake(string name, bool undead)
        {
            var albedo = new Color32[Width*Height];
            var finish = new Color32[Width*Height];
            for (int y=0;y<Height;y++)
            for (int x=0;x<Width;x++)
            {
                float s=(x+.5f)*16/Width, t=(y+.5f)/Height;
                bool lower=t<.25f;
                int tile=(int)s, index=lower && tile<6 ? tile+16 : tile;
                Color c=Rgb(Colors[index]);
                float gloss=.16f, metal=0;
                float u=Mathf.Clamp01((s-tile-.125f)/.75f);
                float v=Mathf.Clamp01(lower ? (t-.035f)/.18f : (t-.345f)/.31f);
                float grain=Grain(x,y);
                if (undead && lower && tile is >= 6 and <= 9)
                {
                    // Four unused cells below the cloth row. Expose bare alloy on worn edges.
                    float across = Mathf.Clamp01((s - 6.25f) / 3.5f);
                    float brushed = Noise(across * 9f, v * 63f);
                    float scuff = Noise(across * 27f, v * 19f);
                    float scratch = Band(Mathf.Repeat(across * 9f - v * 2.7f, 1f) - .5f, .025f);
                    float rim = Band(v - .065f, .054f) + .32f * Band(v - .915f, .05f);
                    float wear = Mathf.Clamp01(rim * (.85f + scuff) + scratch * Mathf.Max(0, brushed + .1f)
                        + Mathf.Max(0, scuff - .27f) * 2f);
                    c = Color.Lerp(Rgb(0x425570), Rgb(0xb8c8ce), wear);
                    c *= 1f + .17f * brushed + .08f * grain - .23f * Band(v - .14f, .024f);
                    metal = .48f + .4f * wear;
                    gloss = .405f + .145f * wear + .10f * brushed;
                }
                else if (index is >= 17 and <= 21)
                {
                    // Root-to-tip flow, with a break on the part and a soft crown.
                    float across=Mathf.Clamp01((s-1.25f)/4.5f);
                    float flow=across+.105f*v*v+.012f*Mathf.Sin(15*across+5*v);
                    float locks=Noise(flow*28, v*2.5f);
                    float strands=Noise(flow*143,v*4);
                    float glint=Band(v-.56f+.09f*Mathf.Cos(across*13),.29f);
                    float part=Band(flow-.414f,.017f);
                    c=Color.Lerp(Rgb(0x241d1c),Rgb(0x473932),.78f*v);
                    c*=1+.51f*locks+.37f*strands+.06f*grain-.22f*part+.25f*glint;
                    gloss=.21f+.13f*glint+.06f*locks;
                }
                else if (index == 16)
                {
                    float warmth=Noise(7*u,8*v);
                    c=Color.Lerp(c,Rgb(0xc77d66),.14f*(1-v)+.09f*warmth);
                    c*=1+.036f*grain+.055f*warmth-.085f*Band(v-.98f,.16f);
                    gloss=.23f+.08f*warmth;
                }
                else if (undead && index is 3 or 9 or 14)
                {
                    // Three distinct sickly skin tones. Preserve the colour family at a distance.
                    c=Rgb(index==3 ? 0x92ac70 : index==9 ? 0xc89a64 : 0x92abb4);
                    float patch=Noise(4*u+tile,5*v);
                    float mottling=Noise(u*21,v*22+tile);
                    float line=u+.04f*Mathf.Sin(v*17)+.088f*Noise(9*u,v*16);
                    float veins=Band(Mathf.Repeat(line*5+v*.7f,1)-.5f,.058f);
                    float bruise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.36f,patch+.43f*mottling));
                    c=Color.Lerp(c,Rgb(0x674d52),.62f*bruise+.21f*veins);
                    c*=1+.20f*mottling+.095f*grain-.13f*Band(v-.14f,.2f);
                    gloss=.17f+.13f*bruise+.07f*mottling;
                }
                else if (index is 1 or 2 or 4 or 11 || (undead && index is 6 or 7 or 8 or 12 or 13 or 15))
                {
                    // Slot 12 is free on the undead atlas. Keep the croucher's ochre coat
                    // separate from the bruised skin used by the brute and charger.
                    if (undead && index == 12) c=Rgb(0xd3a056);
                    float warp=Noise(7*u,5*v+tile);
                    float wear=Noise(u*17+tile,v*11);
                    float weave=Mathf.Sin((x+y*.83f)*2.21f)*Mathf.Sin(y*2.47f);
                    float fold=v+.055f*Mathf.Sin(u*7+v*4)+warp*.056f;
                    float edges=Band(v-.058f,.065f)+Band(v-.95f,.071f);
                    float seams=Band(u-.095f,.013f)+Band(u-.905f,.013f);
                    float dirt=Mathf.Clamp01(.26f-v+warp*.5f+wear*.31f);
                    c*=1+.19f*warp+.088f*wear+.06f*grain+.045f*weave-.095f*edges
                        -.15f*seams-.105f*Band(fold-.27f,.033f)+.055f*Band(fold-.307f,.028f);
                    c=Color.Lerp(c,Rgb(0x594538),dirt*(undead ? .95f : .32f));
                    if (undead)
                    {
                        float stain=Mathf.Clamp01((Noise(6*u+tile,8*v)+wear*.38f-.112f)*2.15f);
                        c=Color.Lerp(c,Rgb(0x4c3632),stain*.74f);
                        if (index == 7)
                            c*=1-.18f*Band(Mathf.Repeat(fold*5+.28f*u,1)-.5f,.14f);
                    }
                    gloss=.115f+.057f*wear;
                }
                else if (index is 13 or 14)
                {
                    metal=.31f;
                    gloss=.38f;
                }
                c.a=1;
                albedo[y*Width+x]=c;
                finish[y*Width+x]=new Color(metal,0,0,gloss);
            }

            var baseMap=Save(name+"Albedo",albedo,false);
            var mask=Save(name+"Finish",finish,true);
            string path=$"Assets/_Game/Resources/{name}Surface.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ActorPalette.mat");
            if (!mat)
            {
                mat=new Material(source);
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.mainTexture=baseMap;
            mat.SetTexture("_BaseMap",baseMap);
            mat.SetFloat("_Smoothness",1f);
            mat.SetTexture("_MetallicGlossMap",mask);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(mat);
        }

        private static Texture2D Save(string name,Color32[] pixels,bool linear)
        {
            var image=new Texture2D(Width,Height,TextureFormat.RGBA32,false,linear);
            image.SetPixels32(pixels);
            image.Apply(false);
            string path=$"Assets/_Game/Data/{name}.png";
            File.WriteAllBytes(path,image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture=!linear;
            importer.alphaIsTransparency=false;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

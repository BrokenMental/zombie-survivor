using System.IO;
using UnityEditor;
using UnityEngine;

namespace ZombieSurvivor.Editor
{
    // Two street intervals on each axis. Noise wraps on the same boundary as the lane markings.
    public static class BakeStreetSurface
    {
        private const int Size = 2048;
        private const float Block = 34.4f;
        private const string Path = "Assets/_Game/Resources/WornStreet.png";

        [MenuItem("Zombie Survivor/Bake street surface")]
        public static void Bake()
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = Pavement((x + .5f) / Size, (y + .5f) / Size);

            var image = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            image.SetPixels32(pixels);
            image.Apply(false);
            File.WriteAllBytes(Path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 6;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            BakeFixture();
            Debug.Log("Street surface baked");
        }

        // Keep the emission shader variant in the player. Only the ivory lens emits light.
        private static void BakeFixture()
        {
            const string path = "Assets/_Game/Resources/StreetFixture.mat";
            var fixture = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!fixture)
            {
                fixture = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/ActorPalette.mat"));
                AssetDatabase.CreateAsset(fixture, path);
            }
            var mask = fixture.GetTexture("_EmissionMap") as Texture2D;
            if (!mask || AssetDatabase.GetAssetPath(mask) != path)
            {
                mask = new Texture2D(16, 1, TextureFormat.RGBA32, false, true)
                    { name = "Street lens", filterMode = FilterMode.Point };
                AssetDatabase.AddObjectToAsset(mask, fixture);
            }
            var colors = new Color32[16];
            colors[5] = Color.white;
            mask.SetPixels32(colors);
            mask.Apply(false);
            fixture.SetTexture("_EmissionMap", mask);
            fixture.SetColor("_EmissionColor", Color.white);
            fixture.EnableKeyword("_EMISSION");
            fixture.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mask);
            EditorUtility.SetDirty(fixture);
            AssetDatabase.SaveAssets();
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 65535) / 65535f - .5f;
            }
        }

        private static float Noise(float u, float v, int period)
        {
            float x = u * period, y = v * period;
            int i = (int)x, j = (int)y;
            int right = (i + 1) % period, up = (j + 1) % period;
            float a = Mathf.SmoothStep(0, 1, x - i), b = Mathf.SmoothStep(0, 1, y - j);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(right, j), a),
                Mathf.Lerp(Hash(i, up), Hash(right, up), a), b);
        }

        private static float Band(float distance, float width) => Mathf.Clamp01(1f - Mathf.Abs(distance) / width);

        private static Color32 Pavement(float u, float v)
        {
            float x = u * 2 * Block, z = v * 2 * Block;
            float dx = Mathf.Abs(Mathf.Repeat(x + Block * .5f, Block) - Block * .5f);
            float dz = Mathf.Abs(Mathf.Repeat(z + Block * .5f, Block) - Block * .5f);
            float d = Mathf.Min(dx, dz), along = dx < dz ? z : x;
            float cross = Mathf.Max(dx, dz);
            float grain = Hash((int)(u * Size), (int)(v * Size));
            float fines = Noise(u, v, 660);
            float wear = Noise(u, v, 93);
            float patch = Noise(u, v, 19);
            float tint = .25f * grain + .21f * fines + .14f * wear + .18f * patch;

            // Keep a clear curb and walkable verge around the original building footprints.
            if (d > 8f)
                return new Color(.274f, .373f, .316f) * (1 + tint + .22f * Noise(u, v, 7));
            if (d > 5.35f)
            {
                float joint = Mathf.Min(Mathf.Repeat(along, Block / 32f), Mathf.Repeat(d - 5.35f, .883f));
                float shade = d < 5.62f ? 1.21f : 1;
                shade -= .31f * Band(joint, .057f) + .18f * Band(d - 5.63f, .04f);
                return new Color(.482f, .515f, .514f) * (shade + tint * .67f);
            }

            float road = Mathf.InverseLerp(5.1f, 6.4f, cross);
            float tracks = Band(d - 1.67f, .49f) + Band(d - 3.22f, .49f);
            float value = 1 + tint - road * (.10f + .13f * patch) * tracks;
            // Cut repairs and branching tar seams are part of the albedo, never a second road mesh.
            int axis = dx < dz ? 0 : 1;
            float key = Hash((int)(u * 4) + 7 * axis, (int)(v * 4) + 11);
            if (key > .13f)
            {
                float cut = Mathf.Max(Mathf.Abs(d - 1.6f - 3.8f * key) - (.48f + key),
                    Mathf.Abs(cross - 7.3f - 12f * key) - (1.52f - key))
                    + .14f * wear + .052f * grain;
                if (cut < 0) value *= .86f;
                value -= .24f * Band(cut, .058f);
            }
            float split = Noise(u, v, 12) + .23f * wear + .075f * fines;
            float fracture = Band(split, .018f) + .65f * Band(split + .24f * patch, .012f);
            value -= .49f * fracture * Mathf.Clamp01(3.4f * patch + .12f);
            value -= road * (.21f * Band(d - 5.21f, .46f) + .27f * Band(d - 5.31f, .07f));
            Color asphalt = new Color(.323f, .370f, .409f) * value;
            float dash = Mathf.Repeat(along + Block / 16f, Block / 8f);
            bool center = d < .115f && dash < Block / 16f && cross > 6.2f;
            bool edge = d > 4.89f && d < 4.99f && cross > 5.55f;
            if (center || edge)
            {
                float paint = Mathf.Clamp01(.89f + .85f * fines + .56f * wear + .44f * grain - .7f * fracture);
                asphalt = Color.Lerp(asphalt, center ? new Color(.89f, .727f, .374f) : new Color(.68f, .69f, .65f), paint);
            }
            return asphalt;
        }
    }
}

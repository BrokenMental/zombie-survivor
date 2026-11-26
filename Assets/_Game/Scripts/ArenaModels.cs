using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static class ArenaModels
    {
        private enum Paint
        {
            Boots, Denim, Jacket, GreenSkin, DeepGreen, Ivory, Ink, Bandage,
            Rust, OchreSkin, Cyan, Navy, Peach, Steel, Silver, Amber
        }

        private enum Actor { Survivor, Walker, Runner }
        private const int WalkFrames = 8;
        private static readonly Mesh[,] walkMeshes = new Mesh[3, WalkFrames];
        private static Mesh survivor, walker, runner, pistol, shotgun, flash;

        public static Mesh Survivor => survivor != null ? survivor : survivor = CreateSurvivor();
        public static Mesh Walker => walker != null ? walker : walker = CreateZombie(false);
        public static Mesh Runner => runner != null ? runner : runner = CreateZombie(true);
        public static Mesh Weapon(bool longGun) => longGun
            ? (shotgun != null ? shotgun : shotgun = CreateWeapon(true))
            : (pistol != null ? pistol : pistol = CreateWeapon(false));
        public static Mesh Flash => flash != null ? flash : flash = CreateFlash();

        public static Mesh SurvivorPose(float distance, ref float phase) =>
            distance > .001f ? WalkPose(Actor.Survivor, distance, ref phase) : Survivor;

        public static Mesh ZombiePose(bool fast, float distance, ref float phase)
        {
            if (distance <= .001f) return fast ? Runner : Walker;
            return WalkPose(fast ? Actor.Runner : Actor.Walker, distance, ref phase);
        }

        private static Mesh WalkPose(Actor actor, float distance, ref float phase)
        {
            phase = Mathf.Repeat(phase + distance / 1.25f, 1f);
            int frame = Mathf.Min(WalkFrames - 1, (int)(phase * WalkFrames));
            var mesh = walkMeshes[(int)actor, frame];
            if (mesh != null) return mesh;

            float angle = frame * (2f * Mathf.PI / WalkFrames);
            float swing = Mathf.Sin(angle);
            float lift = Mathf.Cos(angle);
            mesh = actor == Actor.Survivor ? CreateSurvivor(swing, lift) : CreateZombie(actor == Actor.Runner, swing, lift);
            mesh.name += " (walk)";
            walkMeshes[(int)actor, frame] = mesh;
            return mesh;
        }

        private static Mesh CreateSurvivor(float swing = 0, float lift = 0)
        {
            var model = new ModelBuilder();
            model.Box(0, -.22f, 0, .72f, .84f, .54f, Paint.Cyan, .09f);
            model.Box(0, -.36f, -.26f, .64f, .62f, .23f, Paint.Navy, .06f);
            model.Box(0, -.28f, .273f, .25f, .19f, .04f, Paint.Silver);
            model.Box(0, .47f, 0, .58f, .47f, .56f, Paint.Peach, .10f);
            model.Box(0, .72f, -.02f, .78f, .37f, .68f, Paint.Navy, .12f);
            model.Box(0, .64f, .24f, .73f, .10f, .44f, Paint.Cyan, .06f);
            model.Box(0, .49f, .285f, .36f, .105f, .045f, Paint.Ink);
            model.Box(-.11f, .5f, .313f, .09f, .035f, .024f, Paint.Silver);
            for (int side = -1; side <= 1; side += 2)
            {
                float step = side * swing;
                float raise = Mathf.Max(0, side * lift) * .13f;
                model.Box(side * .20f, -.72f + raise * .4f, step * .11f, .29f, .38f, .32f,
                    Paint.Denim, .04f, new Vector3(-step * 22f, 0, 0));
                model.Box(side * .20f, -.91f + raise, .09f + step * .20f, .31f, .17f, .49f, Paint.Boots, .05f);
            }
            return model.Build("Survivor armor");
        }

        private static Mesh CreateZombie(bool fast, float swing = 0, float lift = 0)
        {
            var model = new ModelBuilder();
            Paint skin = fast ? Paint.OchreSkin : Paint.GreenSkin;
            Paint clothing = fast ? Paint.Rust : Paint.Jacket;
            float headZ = fast ? .25f : .07f;
            model.Box(0, -.29f, 0, .65f, .74f, .47f, clothing, .07f,
                new Vector3(fast ? 21 : 9, 0, fast ? -8 : 5));
            model.Box(.16f, -.29f, .253f, .11f, .31f, .05f, Paint.Bandage, .01f);
            for (int side = -1; side <= 1; side += 2)
            {
                float step = side * swing * (fast ? 1.35f : 1f);
                float raise = Mathf.Max(0, side * lift) * .12f;
                model.Box(side * .18f, -.72f + raise * .4f, side * .065f + step * .10f, .26f, .42f, .30f,
                    Paint.Denim, .03f, new Vector3(side * 10f - step * 20f, 0, side * 4f));
                model.Box(side * .19f, -.91f + raise, .075f + side * .075f + step * .18f,
                    .30f, .17f, .40f, Paint.Boots, .045f);
            }
            model.Box(0, .48f, headZ, .73f, .62f, .64f, skin, .11f);
            model.Box(.11f, .77f, headZ - .09f, .45f, .14f, .40f, fast ? Paint.Rust : Paint.DeepGreen, .06f);
            model.Box(-.14f, .54f, headZ + .331f, .16f, .14f, .05f, Paint.Ivory, .02f);
            model.Box(.14f, .49f, headZ + .331f, .14f, .12f, .05f, Paint.Ivory, .02f);
            model.Box(-.13f, .53f, headZ + .363f, .060f, .073f, .026f, Paint.Ink);
            model.Box(.13f, .48f, headZ + .363f, .052f, .058f, .026f, Paint.Ink);
            model.Box(.04f, .32f, headZ + .326f, .28f, .12f, .047f, Paint.Ink, .017f);
            model.Box(.10f, .35f, headZ + .353f, .09f, .05f, .027f, Paint.Bandage);
            model.Box(-.38f, -.13f, .28f, .22f, .28f, .48f, skin, .045f, new Vector3(-12 - swing * 12f, -12, 0));
            model.Box(.39f, -.06f, .33f, .23f, .25f, .53f, skin, .045f, new Vector3((fast ? -8 : -25) + swing * 12f, 10, 0));
            return model.Build(fast ? "Rust runner" : "Green walker");
        }

        internal static Mesh Building(Vector3 size, int block)
        {
            var model = new ModelBuilder();
            Paint wall = block % 3 == 0 ? Paint.Rust : block % 3 == 1 ? Paint.Steel : Paint.Peach;
            Paint trim = block % 2 == 0 ? Paint.Navy : Paint.Ink;
            float w = size.x, h = size.y, d = size.z;
            model.Box(0, h / 2f, 0, w, h, d, wall, .09f);
            model.Box(0, .16f, 0, w + .06f, .32f, d + .06f, Paint.Silver, .07f);
            model.Box(0, h - .11f, 0, w + .16f, .27f, d + .16f, trim, .10f);
            model.Box(w * .21f, h + .24f, -d * .19f, w * .24f, .45f, d * .22f, Paint.Silver, .07f);

            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(0, .86f, side * (d / 2f + .025f), 1.07f, 1.68f, .08f, trim, .03f);
                model.Box(0, 1.86f, side * (d / 2f + .27f), 1.55f, .16f, .63f, Paint.Cyan, .04f);
                for (int i = -1; i <= 1; i++)
                {
                    float y = h * .67f;
                    model.Box(i * w * .28f, y, side * (d / 2f + .025f), 1.18f, .80f, .10f, Paint.Ivory, .04f);
                    model.Box(side * (w / 2f + .025f), y, i * d * .28f, .10f, .80f, 1.18f, Paint.Ivory, .04f);
                }
            }
            return model.Build("Street building");
        }

        private static Mesh CreateWeapon(bool longGun)
        {
            var model = new ModelBuilder();
            model.Box(0, -.08f, .03f, .24f, .22f, .32f, Paint.Peach, .04f);
            model.Box(0, .015f, .16f, longGun ? .33f : .25f, .20f, .49f, Paint.Steel, .03f);
            model.Box(0, .10f, longGun ? .37f : .20f, longGun ? .25f : .21f, .13f,
                longGun ? .79f : .42f, Paint.Silver, .027f);
            if (longGun)
            {
                model.Box(0, -.03f, .48f, .35f, .17f, .39f, Paint.Rust, .04f);
                model.Box(0, .02f, .50f, .39f, .23f, .23f, Paint.Peach, .045f);
            }
            model.Box(0, .10f, longGun ? .772f : .418f, longGun ? .19f : .14f, .09f, .03f, Paint.Ink, .01f);
            return model.Build(longGun ? "Shotgun" : "Pistol");
        }

        private static Mesh CreateFlash()
        {
            var model = new ModelBuilder();
            model.Box(0, .10f, .13f, .16f, .16f, .57f, Paint.Ivory, .047f);
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, 41));
            model.Box(0, .10f, .04f, .53f, .085f, .22f, Paint.Amber, .038f, new Vector3(0, 0, -41));
            return model.Build("Muzzle burst");
        }

        private sealed class ModelBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public void Box(float x, float y, float z, float width, float height, float depth,
                Paint paint, float bevel = .005f, Vector3 rotation = default)
            {
                float w = width / 2, h = height / 2, d = depth / 2;
                var center = new Vector3(x, y, z);
                var orientation = Quaternion.Euler(rotation);
                Vector2[] corners = {
                    new Vector2(-w + bevel, -d), new Vector2(w - bevel, -d),
                    new Vector2(w, -d + bevel), new Vector2(w, d - bevel),
                    new Vector2(w - bevel, d), new Vector2(-w + bevel, d),
                    new Vector2(-w, d - bevel), new Vector2(-w, -d + bevel)
                };
                var top = new Vector3[8];
                var bottom = new Vector3[8];
                for (int i = 0; i < corners.Length; i++)
                {
                    top[i] = center + orientation * new Vector3(corners[i].x, h, corners[i].y);
                    bottom[i] = center + orientation * new Vector3(corners[i].x, -h, corners[i].y);
                }
                for (int i = 0; i < corners.Length; i++)
                {
                    int next = (i + 1) % corners.Length;
                    Face(paint, bottom[i], top[i], top[next], bottom[next]);
                }
                System.Array.Reverse(top);
                Face(paint, top);
                Face(paint, bottom);
            }

            private void Face(Paint paint, params Vector3[] polygon)
            {
                int first = vertices.Count;
                var swatch = new Vector2(((int)paint + .5f) / 16, .5f);
                foreach (Vector3 vertex in polygon)
                {
                    vertices.Add(vertex);
                    uv.Add(swatch);
                }
                for (int i = 1; i < polygon.Length - 1; i++)
                {
                    triangles.Add(first);
                    triangles.Add(first + i);
                    triangles.Add(first + i + 1);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}

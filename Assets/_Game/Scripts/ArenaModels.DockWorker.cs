using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static readonly DockWorkerBody DockWorker = new();

        internal sealed class DockWorkerBody : WalkingBody
        {
            private Mesh idle, seated;
            internal Mesh Seated => seated ? seated : seated = BuildDockWorker(null);
            private Texture2D face;
            internal override Mesh Idle => idle != null ? idle : idle = BuildDockWorker(Legs);
            internal Texture2D Face => face != null ? face : face = CreateTravelerFaceTexture(FaceExpression.DockWorker);
        }

        internal static Vector2 DockSleeveUv(int ring, bool cuff) =>
            PaletteSwatch(cuff ? Paint.Navy : ring is 4 or 5 ? Paint.Ivory : Paint.Amber);

        private static Mesh BuildDockWorker((int start, int boot, int end)[] legs)
        {
            var m = new ModelBuilder();
            // A long waterproof shell, high collar and reflective tape over dark bib trousers.
            m.Profile(Vector3.zero, Paint.Navy, .89f, 24,
                (-.25f, .068f, .045f, 0f), (-.216f, .156f, .088f, 0f), (-.18f, .17f, .107f, 0f),
                (-.10f, .163f, .111f, 0f));
            m.Profile(Vector3.zero, Paint.Amber, .92f, 32,
                (-.156f, .18f, .132f, 0f), (-.147f, .187f, .138f, 0f), (-.09f, .184f, .135f, 0f),
                (.02f, .16f, .12f, 0f), (.155f, .173f, .136f, .007f), (.235f, .18f, .13f, .002f),
                (.285f, .173f, .112f, 0f), (.315f, .122f, .096f, 0f), (.33f, .068f, .068f, 0f));
            m.Profile(Vector3.zero, Paint.Ivory, .92f, 32,
                (.151f, .175f, .139f, .007f), (.178f, .178f, .138f, .006f));
            m.Profile(Vector3.zero, Paint.Navy, .94f, 24,
                (.292f, .123f, .103f, -.008f), (.319f, .114f, .105f, -.013f),
                (.361f, .089f, .088f, -.017f), (.37f, .078f, .078f, -.018f));
            m.Profile(Vector3.zero, Paint.TravelerSkin, 1f, 20,
                (.332f, .052f, .052f, 0f), (.409f, .051f, .052f, 0f));
            m.Trim(.011f, Paint.Boots, new(0f, -.155f, .137f), new(0f, -.09f, .138f),
                new(0f, .02f, .123f), new(0f, .154f, .15f), new(0f, .24f, .136f), new(0f, .31f, .106f));

            // Single strap crosses the chest to a small canvas tool bag on the lower back.
            m.Trim(.035f, Paint.Boots, new(.125f, -.084f, -.118f), new(.179f, -.064f, .008f),
                new(.107f, .002f, .104f), new(.025f, .105f, .144f), new(-.055f, .21f, .137f),
                new(-.126f, .3f, .087f), new(-.132f, .322f, -.015f), new(-.12f, .28f, -.098f),
                new(-.065f, .19f, -.134f), new(.052f, .043f, -.139f));
            m.RoundedBox(.036f, .008f, -.157f, .247f, .18f, .106f, Paint.Rust, .042f);
            m.RoundedBox(.036f, .04f, -.201f, .245f, .092f, .038f, Paint.Navy, .018f);
            m.RoundedBox(.036f, .002f, -.222f, .038f, .043f, .013f, Paint.Silver, .006f);

            int head = m.VertexCount;
            m.TravelerNeckAndHead();
            foreach (int side in new[] { -1, 1 })
            {
                m.Profile(new Vector3(side * .111f, .448f, .002f), Paint.TravelerSkin, 1f, 12,
                    (-.036f, .008f, .01f, 0f), (0f, .016f, .023f, 0f), (.037f, .007f, .012f, 0f));
            }
            // Swept-back hair, knotted above the nape and held by a wide rust headband.
            m.Profile(Vector3.zero, Paint.TravelerHair, 1f, 32,
                (.373f, .065f, .044f, -.08f), (.431f, .107f, .084f, -.066f),
                (.498f, .122f, .105f, -.05f), (.55f, .119f, .132f, -.015f),
                (.59f, .102f, .118f, -.019f), (.624f, .069f, .083f, -.028f),
                (.641f, .023f, .028f, -.037f));
            m.Profile(Vector3.zero, Paint.Rust, 1f, 32,
                (.528f, .122f, .14f, -.012f), (.548f, .125f, .14f, -.012f), (.57f, .117f, .135f, -.015f));
            m.Profile(new Vector3(0f, .606f, -.151f), Paint.TravelerHair, .94f, 24,
                (-.086f, .038f, .044f, 0f), (-.058f, .076f, .075f, 0f), (.01f, .089f, .086f, 0f),
                (.065f, .068f, .069f, .004f), (.086f, .029f, .031f, .01f));
            m.FitHead(head);

            bool seated = legs == null;
            if (seated) m.ApplyPose(new Pose(TravelerRig.SeatOffset, Quaternion.identity));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -.09f : .09f;
                int start = m.VertexCount;
                if (seated)
                    m.Trousers(new(x, -.35f, .01f), new(x, -.415f, .34f),
                        new(x, -.78f, .39f), scale: 1.05f, fabric: Paint.Navy);
                else
                    m.Trousers(new(x, TravelerRig.HipY, 0f), new(x, TravelerRig.KneeY, .045f),
                        new(x, -.90f, 0f), scale: 1.05f, fabric: Paint.Navy);
                int boot = m.VertexCount;
                var foot = seated ? new Vector3(x, -.81f, .39f) : new Vector3(x, -.931f, 0f);
                m.Profile(foot, Paint.Boots, .74f, 20,
                    (-.065f, .068f, .13f, .06f), (-.04f, .07f, .134f, .06f),
                    (.003f, .065f, .12f, .054f), (.057f, .061f, .077f, .011f),
                    (.145f, .071f, .081f, .01f));
                m.Profile(foot, Paint.Amber, .84f, 20, (.112f, .071f, .083f, .01f), (.132f, .073f, .084f, .01f));
                if (!seated) legs[i] = (start, boot, m.VertexCount);
            }
            return m.Build("Dock worker");
        }
    }
}

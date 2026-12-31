using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private static Mesh rotor, token, carbine, twin, pipeWeapon, fuelPump, charger, rescue;
        internal static Mesh RewardWeapon(WeaponSettings.WeaponModel model) =>
            model == WeaponSettings.WeaponModel.Rifle ? (carbine ??= CreateLongGun(false, true))
                : (twin ??= CreateWeapon(true, true));

        internal static Mesh Experience
        {
            get
            {
                if (token != null) return token;
                var m = new ModelBuilder();
                m.Profile(Vector3.zero, Paint.Cyan, 1, 6, (-.19f,.02f,.02f,0), (0,.15f,.15f,0), (.2f,.02f,.02f,0));
                m.Profile(Vector3.zero, Paint.Ivory, 1, 6, (-.016f,.154f,.154f,0), (.016f,.154f,.154f,0));
                for (int i = 0; i < 10; i++)
                {
                    Vector3 point = Quaternion.Euler(0, 36 * i, 0) * new Vector3(0, -.205f, .234f);
                    m.Pipe(point, Quaternion.Euler(0, 33, 0) * point, .014f, Paint.Cyan);
                }
                m.Profile(new Vector3(0,.30f,0), Paint.Ivory, 1, 6,
                    (-.046f,.009f,.009f,0), (0,.052f,.052f,0), (.081f,.009f,.009f,0));
                return token = m.Build("Experience");
            }
        }

        internal static Mesh PipeWeapon
        {
            get
            {
                if (pipeWeapon != null) return pipeWeapon;
                var m = new ModelBuilder();
                m.Barrel(.052f, -.085f, -.19f, 1.04f, .046f, Paint.Silver);
                m.Barrel(.052f, -.085f, -.11f, .24f, .052f, Paint.Ink);
                m.Barrel(.052f, -.085f, .87f, .99f, .062f, Paint.Rust);
                m.Barrel(.052f, -.085f, .993f, 1.067f, .067f, Paint.Steel);
                m.Barrel(.052f, -.085f, .755f, .847f, .050f, Paint.Amber);
                for (int i = 0; i < 5; i++)
                    m.Barrel(.052f, -.085f, -.073f + i*.067f, -.045f + i*.067f, .054f, Paint.Rust);
                return pipeWeapon = m.Build("Steel pipe");
            }
        }

        private static readonly Mesh[] packs = new Mesh[5];
        private static readonly Mesh[] badges = new Mesh[5];

        internal static Mesh SupportKit(CampaignSettings.Support role)
        {
            if (packs[(int)role]) return packs[(int)role];
            var m = new ModelBuilder();
            bool medic = role == CampaignSettings.Support.Civilian;
            bool radio = role == CampaignSettings.Support.Scout;
            bool soldier = role == CampaignSettings.Support.Military;
            Paint color = medic ? Paint.Ivory : radio ? Paint.Cyan : soldier ? Paint.DeepGreen : Paint.Boots;
            m.RoundedBox(0,.147f,-.183f,.306f,.351f,.161f,color,.055f);
            foreach (int side in new[] {-1, 1})
            {
                m.Cord(.021f, color, new(side*.106f,.225f,-.193f), new(side*.122f,.322f,-.038f),
                    new(side*.129f,.294f,.078f), new(side*.106f,.190f,.129f), new(side*.113f,-.092f,.112f));
                if (!medic && !radio)
                    m.RoundedBox(side*.076f,-.025f,.139f,.121f,.151f,.077f,color,.017f);
            }
            if (medic)
            {
                m.RoundedBox(0,.087f,.147f,.25f,.212f,.068f,Paint.Ivory,.033f);
                foreach (int side in new[] {-1, 1})
                {
                    float z = side > 0 ? .187f : -.269f;
                    m.RoundedBox(0,.095f,z,.127f,.037f,.012f,Paint.Navy,.005f);
                    m.RoundedBox(0,.095f,z,.037f,.127f,.014f,Paint.Navy,.005f);
                }
            }
            else if (radio)
            {
                m.Pipe(new Vector3(-.127f,.29f,-.199f), new Vector3(-.175f,.716f,-.216f), .009f, Paint.Ink);
                m.RoundedBox(-.126f,.293f,-.185f,.091f,.118f,.102f,Paint.Boots,.019f);
                m.RoundedBox(-.124f,.206f,.136f,.077f,.09f,.035f,Paint.Steel,.009f);
            }
            else if (soldier)
            {
                m.Profile(Vector3.zero, Paint.DeepGreen,.92f,18,
                    (.531f,.148f,.176f,0),(.582f,.153f,.17f,-.01f),(.663f,.124f,.142f,-.01f),(.691f,.063f,.081f,0));
                m.RoundedBox(0,.552f,.158f,.091f,.051f,.048f,Paint.Steel,.017f);
            }
            else
            {
                m.RoundedBox(0,.235f,-.258f,.33f,.131f,.107f,Paint.Navy,.052f);
                for (int i = -1; i <= 1; i++)
                    m.RoundedBox(.082f*i,.104f,-.27f,.071f,.146f,.061f,Paint.Rust,.014f);
            }
            return packs[(int)role] = m.Build(role + " equipment");
        }

        // The origin is the moving collar, stored for each attack and gait pose.
        internal static Mesh BossArmor(int tier)
        {
            if (badges[tier]) return badges[tier];
            var m = new ModelBuilder();
            if (tier == 2)
            {
                m.RoundedBox(0,-.103f,-.195f,.256f,.386f,.152f,Paint.Steel,.036f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = .218f * side;
                    m.Pipe(new Vector3(0,.012f,-.19f),new Vector3(x,.174f,-.107f),.036f,Paint.Boots);
                    m.Barrel(x,.174f,-.13f,.018f,.074f,Paint.Amber);
                    m.Barrel(x,.174f,-.01f,.096f,.103f,Paint.Silver);
                }
            }
            else
            {
                bool commander = tier == 4;
                Paint color = tier == 1 ? Paint.Rust : commander ? Paint.Amber : Paint.Silver;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (tier == 3 ? .228f : .251f);
                    m.Profile(new Vector3(x,-.085f,0),color,.77f,12,(-.04f,.166f,.204f,0),
                        (.03f,.18f,.213f,0),(.096f,.148f,.19f,0),(.122f,.111f,.131f,0));
                    for (int j = -1; j <= 1; j++)
                        m.Barrel(x+j*.083f,-.065f,.151f,.216f,.021f,Paint.Ink);
                    if (commander)
                        m.RoundedBox(x,.091f,-.066f,.142f,.207f,.117f,Paint.Navy,.028f);
                    if (tier == 3)
                        m.Cord(.022f, Paint.Amber, new(x-.108f,.015f,.152f),new(x,.029f,.195f),new(x+.108f,.015f,.152f));
                }
                if (commander)
                {
                    m.RoundedBox(0,-.113f,-.209f,.402f,.463f,.148f,Paint.Navy,.064f);
                    m.Pipe(new Vector3(-.192f,0,-.22f),new Vector3(-.226f,.452f,-.24f),.021f,Paint.Steel);
                    m.RoundedBox(-.354f,.387f,-.24f,.268f,.146f,.043f,Paint.Amber,.021f);
                }
            }
            return badges[tier] = m.Build("Boss armor " + tier);
        }

        internal static Mesh ServicePoint(bool electric)
        {
            if (electric ? charger != null : fuelPump != null) return electric ? charger : fuelPump;
            var m = new ModelBuilder();
            Paint stripe = electric ? Paint.Cyan : Paint.Amber;
            m.RoundedBox(0,.1f,0,.88f,.2f,.68f,Paint.Steel,.06f);
            if (electric)
            {
                m.Profile(Vector3.zero, Paint.Steel, .73f, 16, (.19f,.33f,.24f,0),
                    (.45f,.25f,.22f,0), (.94f,.24f,.21f,0), (1.12f,.35f,.23f,0),
                    (1.55f,.35f,.25f,0), (1.72f,.24f,.21f,0));
                m.RoundedBox(0,1.68f,0,.55f,.16f,.49f,stripe,.079f);
                m.RoundedBox(0,.64f,.22f,.29f,.53f,.046f,Paint.Navy,.021f);
                m.Cord(.027f, stripe, new Vector3(.069f,.84f,.25f), new Vector3(-.068f,.64f,.25f),
                    new Vector3(.064f,.67f,.25f), new Vector3(-.049f,.44f,.25f));
            }
            else
            {
                m.RoundedBox(0,.89f,0,.71f,1.53f,.48f,Paint.Ivory,.09f);
                m.RoundedBox(0,.54f,0,.725f,.67f,.50f,stripe,.035f);
                m.RoundedBox(0,1.68f,0,.81f,.19f,.6f,stripe,.05f);
                m.Profile(new Vector3(0,.572f,.25f), Paint.Boots, 1, 16,
                    (-.155f,.048f,.019f,0),(-.086f,.124f,.028f,0),(-.018f,.121f,.027f,0),(.189f,.008f,.005f,0));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                m.RoundedBox(side*.346f,1.27f,0,.058f,.42f,.28f,Paint.Ink,.024f);
                for (int b = 0; b < 3; b++)
                    m.RoundedBox(side*.376f,1.16f+b*.11f,0,.018f,.054f,.20f,stripe,.007f);
            }
            m.Barrel(-.18f,.958f,.18f,.26f,.043f,Paint.Rust);
            m.RoundedBox(0,1.22f,.23f,.56f,.46f,.065f,Paint.Ink,.028f);
            for (int i = 0; i < 4; i++)
                m.RoundedBox(-.15f + .1f*i,1.23f,.265f,.065f,.14f,.016f,stripe,.006f);
            m.Cord(.031f, Paint.Boots, new Vector3(.30f,1.49f,-.144f),new Vector3(.421f,1.29f,-.11f),
                new Vector3(.426f,.48f,-.11f),new Vector3(.412f,.311f,.01f),new Vector3(.365f,.31f,.23f),
                new Vector3(.303f,.43f,.29f),new Vector3(.28f,.91f,.29f));
            m.RoundedBox(.28f,.94f,.29f,.105f,.23f,.1f,Paint.Steel,.025f);
            var mesh = m.Build(electric ? "Charging station" : "Petrol station");
            if (electric) charger = mesh;
            else fuelPump = mesh;
            return mesh;
        }

        internal static Mesh Rotor
        {
            get
            {
                if (rotor != null) return rotor;
                var m = new ModelBuilder();
                m.Profile(Vector3.zero, Paint.Steel, 1, 12, (-.12f,.23f,.23f,0),(.08f,.21f,.21f,0),(.16f,.08f,.08f,0));
                for (int i = 0; i < 4; i++)
                {
                    int first = m.VertexCount;
                    m.RoundedBox(0,0,2.07f,.21f,.069f,3.87f,Paint.Boots,.028f);
                    m.RoundedBox(0,0,4.09f,.21f,.069f,.19f,Paint.Amber,.024f);
                    m.RotateFrom(first, Vector3.zero, Quaternion.Euler(0,90*i,0));
                }
                return rotor = m.Build("Main rotor");
            }
        }

        internal static Mesh Helicopter
        {
            get
            {
                if (rescue != null) return rescue;
                var m = new ModelBuilder();
                m.Profile(Vector3.zero,Paint.Ivory,1,20,(.44f,.64f,1.38f,0),(.8f,1.03f,2.03f,0),
                    (1.38f,1.06f,2.15f,.12f),(2.18f,.82f,1.52f,0),(2.43f,.48f,.96f,-.22f));
                m.Profile(new Vector3(0,0,1.04f),Paint.Navy,1,16,(1.23f,.94f,1.27f,0),
                    (1.54f,.95f,1.17f,0),(2.13f,.74f,.82f,-.17f));
                m.Pipe(new Vector3(0,1.3f,-1),new Vector3(0,1.94f,-5.65f),.24f,Paint.Amber);
                m.Pipe(new Vector3(0,1.92f,-5.5f),new Vector3(0,3.07f,-5.94f),.18f,Paint.Rust);
                m.Pipe(Vector3.up*2.28f, Vector3.up*3.10f,.12f,Paint.Steel);
                m.Cord(.043f, Paint.Ivory, new Vector3(0,1.18f,2.26f), new Vector3(0,1.53f,2.23f),
                    new Vector3(0,2.12f,1.70f), new Vector3(0,2.23f,1.16f));
                m.RoundedBox(0,2.06f,-4.66f,2.02f,.092f,.37f,Paint.Ivory,.042f);
                m.RoundedBox(0,2.51f,-5.74f,.16f,1.15f,.42f,Paint.Amber,.072f);
                m.Barrel(0,.87f,1.92f,2.12f,.131f,Paint.Ivory);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.RoundedBox(s*1.09f,1.156f,.111f,.051f,.071f,.24f,Paint.Boots,.02f);
                    m.RoundedBox(s*.66f,2.14f,-.73f,.36f,.28f,1.42f,Paint.Steel,.13f);
                    m.Barrel(s*.66f,2.14f,-.38f,.079f,.142f,Paint.Boots);
                    m.Pipe(new Vector3(s*.97f,.07f,1.76f),new Vector3(s*.97f,.234f,2.06f),.073f,Paint.Steel);
                    m.RoundedBox(s*.994f,1.35f,-.24f,.16f,1.28f,1.24f,Paint.Amber,.07f);
                    m.RoundedBox(s*1.08f,1.61f,-.24f,.04f,.54f,.96f,Paint.Navy,.018f);
                    m.Pipe(new Vector3(s*.97f,.07f,-1.8f),new Vector3(s*.97f,.07f,1.8f),.073f,Paint.Steel);
                    for (int z = -1; z <= 1; z += 2)
                        m.Pipe(new Vector3(s*.97f,.07f,z),new Vector3(s*.58f,.74f,z),.065f,Paint.Steel);
                }
                return rescue = m.Build("Rescue helicopter");
            }
        }
    }
}

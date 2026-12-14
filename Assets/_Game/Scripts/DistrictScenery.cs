using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static Mesh CargoBoat()
        {
            var m = new ModelBuilder();
            m.Profile(Vector3.zero, Paint.Navy, .47f, 20, (-1f,12f,2.6f,0), (.7f,14f,3.5f,0), (1.7f,14.5f,3.8f,0));
            m.Box(0,1.8f,0,25,.29f,6.9f,Paint.Rust);
            m.SoftBox(-9,3.4f,0,5,3.3f,6,Paint.Ivory,.32f);
            m.Box(-9,4.23f,0,5.1f,.89f,6.2f,Paint.Navy);
            m.Limb(new Vector3(-9,5,0),new Vector3(-9,10,0),.2f,Paint.Silver);
            m.Limb(new Vector3(-9,8,-2),new Vector3(-9,8,2),.2f,Paint.Silver);
            for (int i=0; i<3; i++)
            for (int j=0; j<=i%2; j++)
            {
                float x = -3 + i*5, y = 3.2f + j*2.5f;
                m.Box(x,y,0,4.8f,2.5f,5.7f,j==1? Paint.Denim : Paint.Rust);
                for (int k=-3; k<=3; k++) m.Box(x+k*.65f,y,0,.08f,2.5f,5.8f,Paint.Steel);
            }
            return m.Build("Harbor freighter");
        }

        internal static Mesh DomeGlass()
        {
            var m = new ModelBuilder();
            m.Profile(Vector3.zero, Paint.Cyan, 1f, 16, (3.5f,8.28f,8.28f,0), (5f,7.46f,7.46f,0),
                (6.36f,6.36f,6.36f,0), (7.48f,5f,5f,0), (8.3f,3.44f,3.44f,0), (9,.1f,.1f,0));
            return m.Build("Conservatory glazing");
        }

        internal static Mesh DistrictGround(ArenaDistrict.Theme theme, float x, float z)
        {
            var m = new ModelBuilder();
            if (theme == ArenaDistrict.Theme.SeasidePromenade)
            {
                m.FloorPatch(-x, x, -z, -z + 24, .008f, Paint.OchreSkin);
                m.FloorPatch(x - 34, x, -z + 24, z, .008f, Paint.OchreSkin);
                for (float t = -x; t < x; t += 1)
                    m.FloorPatch(t, t + .97f, -z + 12, -z + 18, .022f, Paint.Rust);
                for (float t = -z + 18; t < z; t += 1)
                    m.FloorPatch(x - 21, x - 15, t, t + .97f, .022f, Paint.Rust);
            }
            else if (theme == ArenaDistrict.Theme.HarborMarket)
            {
                for (int i = -5; i <= 5; i++)
                {
                    float lane = i * 34.4f;
                    m.FloorPatch(lane - .12f, lane + .12f, -z, -104, .014f, Paint.Amber);
                    m.FloorPatch(104, x, lane - .12f, lane + .12f, .014f, Paint.Amber);
                    for (int k = 0; k < 8; k++)
                    {
                        m.FloorPatch(lane + 1, lane + 6, -z + 3 + k, -z + 3.44f + k, .018f, Paint.Ivory);
                        m.FloorPatch(x - 4 - k, x - 3.56f - k, lane + 1, lane + 6, .018f, Paint.Ivory);
                    }
                }
            }
            else
            {
                // Leave the sunken city streets uncovered. Winding trails meet the central roads.
                m.FloorPatch(-x, x, -z, -103, .006f, Paint.DeepGreen);
                m.FloorPatch(-x, x, 103, z, .006f, Paint.DeepGreen);
                m.FloorPatch(-x, -103, -103, 103, .006f, Paint.DeepGreen);
                m.FloorPatch(103, x, -103, 103, .006f, Paint.DeepGreen);
                for (int lane = -6; lane <= 6; lane++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float Offset(float t) => lane * 34.4f + 4f * Mathf.Sin((t - 103) * .09f);
                    for (float t = 103; t < x; t += 3)
                    {
                        float next = Mathf.Min(t + 3, x);
                        float a = Offset(t), b = Offset(next);
                        m.Trail(new Vector3(t * side, .022f, a), new Vector3(next * side, .022f, b), Vector3.forward * 2);
                        m.Trail(new Vector3(a, .017f, t * side), new Vector3(b, .017f, next * side), Vector3.right * 2);
                    }
                }
            }
            return m.Build("District paths");
        }

        internal static Mesh DistrictFeature(ArenaDistrict.Theme theme, int kind, List<Bounds> cover)
        {
            var m = new ModelBuilder();
            void Solid(float x, float y, float z, float w, float h, float d, Paint paint)
            {
                m.Box(x, y, z, w, h, d, paint, .065f);
                cover.Add(new Bounds(new Vector3(x,y,z), new Vector3(w,h,d)));
            }
            void Palm(float x, float z, float height)
            {
                m.Profile(new Vector3(x,0,z), Paint.Rust, .8f, 8,
                    (0,.62f,.62f,0), (height * .6f,.36f,.36f,.17f), (height,.47f,.47f,0));
                cover.Add(new Bounds(new Vector3(x,height/2,z), new Vector3(.5f,height,.55f)));
                for (int i = 0; i < 14; i++)
                {
                    var p = new Vector3(x,height,z);
                    var dir = Quaternion.Euler(0,i * 25.714f,0) * Vector3.forward;
                    var peak = p + dir * 1.5f + Vector3.up * (i % 3 * .38f + .4f);
                    var end = p + dir * (2.7f + i % 2 * .6f) - Vector3.up * .6f;
                    var spread = Vector3.Cross(dir, Vector3.up) * .61f;
                    m.Leaf(p, peak, end, spread, i % 2 == 0 ? Paint.GreenSkin : Paint.DeepGreen);
                }
            }

            if (theme == ArenaDistrict.Theme.SeasidePromenade)
            {
                Palm(-7, -3, 6);
                Palm(7, 2, 5);
                if (kind == 0)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        Solid(i * 2.5f,.24f,0,1.38f,.48f,3,Paint.Ivory);
                        m.Box(i * 2.5f,.79f,-1,1.32f,.14f,1.24f,Paint.Denim,.06f,new Vector3(30,0,0));
                    }
                    return m.Build("Palm sun deck");
                }
                Solid(0,1.6f,-1,8,3.2f,4,Paint.Bandage);
                m.Box(0,1.75f,1,6.9f,1.35f,.12f,Paint.Navy);
                m.Box(0,1.05f,1.15f,7.3f,.16f,.56f,Paint.Rust,.04f);
                for (int i=-5; i<=5; i++)
                    m.Box(i*.8f,2.78f,1.64f,.8f,.14f,1.8f,i%2==0 ? Paint.Ivory : kind==1 ? Paint.Cyan : Paint.Rust,
                        .02f,new Vector3(16,0,0));
                m.HotelSign(kind == 1 ? "CAFE" : "GIFTS", new Vector3(0,3.43f,.8f),0,5,.12f,Paint.Navy);
                for (int i=-2; i<=2; i++)
                    m.SoftBox(i,1.33f,1.2f,.33f,.4f,.29f,Paint.Amber,.07f);
                return m.Build(kind == 1 ? "Beach cafe" : "Souvenir kiosk");
            }

            if (theme == ArenaDistrict.Theme.HarborMarket)
            {
                if (kind == 2)
                {
                    for (int s=-1; s<=1; s+=2)
                    {
                        Solid(s*5,6,0,1,12,2,Paint.Amber);
                        m.Limb(new Vector3(s*5,5,0),new Vector3(s*2,12,0),.6f,Paint.Amber);
                    }
                    Solid(0,12,0,19,1.2f,2,Paint.Amber);
                    Solid(-3,10.5f,0,2.6f,2,2.5f,Paint.Navy);
                    for (int s=-1; s<=1; s+=2)
                        m.Limb(new Vector3(2,12,s*.6f),new Vector3(2,6,s*.6f),.09f,Paint.Ink);
                    Solid(2,5.6f,0,3,.55f,1.7f,Paint.Steel);
                    for (int i=-4; i<4; i++)
                    {
                        m.Limb(new Vector3(i*2,12.6f,0),new Vector3(i*2+1,14.1f,0),.14f,Paint.Rust);
                        m.Limb(new Vector3(i*2+1,14.1f,0),new Vector3(i*2+2,12.6f,0),.14f,Paint.Rust);
                    }
                    m.Box(0,14.15f,0,16,.24f,.44f,Paint.Amber);
                    for (int y=1; y<12; y++) m.Box(-5,y,1.05f,.76f,.12f,.17f,Paint.Steel);
                    return m.Build("Dock gantry crane");
                }
                if (kind == 1)
                {
                    Solid(0,3,-3,15,6,8,Paint.Steel);
                    m.Box(0,2,1,7,4,.15f,Paint.Navy);
                    for (int i=1; i<=10; i++) m.Box(0,i*.36f,1.1f,7,.06f,.1f,Paint.Steel);
                    for (int s=-1; s<=1; s+=2)
                    {
                        m.Box(s*5.5f,2.7f,1.01f,2.9f,1.5f,.15f,Paint.Denim);
                        m.Box(s*5.5f,2.7f,1.1f,.08f,1.5f,.1f,Paint.Silver);
                        m.Box(s*5.5f,2.7f,1.1f,2.9f,.08f,.1f,Paint.Silver);
                        m.Box(s*3.9f,2.95f,3.94f,5.6f,.12f,2.6f,Paint.Denim,.045f,new Vector3(10,0,0));
                        for (int post=-1; post<=1; post+=2)
                            Solid(s*4+post*2.35f,1.46f,3.46f,.1f,2.92f,.1f,Paint.Steel);
                    }
                    m.Box(0,6.1f,-3,15.7f,.26f,8.8f,Paint.Navy);
                    m.HotelSign("FISH MARKET",new Vector3(0,5,1.2f),0,11,.13f,Paint.Denim);
                    for (int s=-1; s<=1; s+=2)
                    {
                        Solid(s*4,.52f,4,5,1.04f,1.6f,Paint.Rust);
                        m.Box(s*4,1.05f,4,4.8f,.12f,1.48f,Paint.Ivory);
                        for (int i=-3; i<=3; i++)
                        {
                            m.SoftBox(s*4+i*.61f,1.2f,4,.38f,.21f,.92f,Paint.Silver,.1f);
                            m.Box(s*4+i*.61f,1.19f,3.52f,.35f,.06f,.23f,Paint.Denim,.02f);
                        }
                    }
                    return m.Build("Fish warehouse");
                }
                for (int i=0;i<3;i++)
                {
                    float y = i==2 ? 4.5f : 1.5f, z = i==1 ? 4 : -4;
                    Solid(0,y,z,12,3,3,i==0 ? Paint.Rust : Paint.Denim);
                    for(int j=-9;j<=9;j++)
                        m.Box(j*.6f,y,z,.08f,2.85f,3.13f,Paint.Steel);
                    m.HotelSign("PORT",new Vector3(0,y,z+1.6f),0,4,.1f,Paint.Navy);
                }
                for (int s=-1; s<=1; s+=2)
                {
                    Solid(s*7,.52f,3,1.55f,1.04f,1.4f,Paint.OchreSkin);
                    for (int j=0; j<3; j++)
                        m.Box(s*7,.14f+.37f*j,3,1.65f,.11f,1.5f,Paint.Rust,.025f);
                    for (int j=0; j<3; j++)
                        for (int k=0; k<10; k++)
                        {
                            Vector3 center = new Vector3(s*7,1.1f+j*.075f,3);
                            m.Limb(center+Quaternion.Euler(0,36*k,0)*Vector3.forward*.49f,
                                center+Quaternion.Euler(0,36*(k+1),0)*Vector3.forward*.49f,.08f,Paint.Bandage);
                        }
                }
                return m.Build("Container alley");
            }

            if (kind == 2)
            {
                for (int i=0;i<16;i++)
                {
                    Vector3 dir = Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                    Vector3 last = dir*9;
                    for (int j=1;j<=8;j++)
                    {
                        float angle = j*Mathf.PI/16;
                        Vector3 next = dir*(9*Mathf.Cos(angle))+Vector3.up*(9*Mathf.Sin(angle));
                        m.Limb(last,next,.18f,Paint.Silver);
                        if (j==1) cover.Add(new Bounds((next+last)*.5f,new Vector3(.32f,1.8f,.32f)));
                        last = next;
                    }
                }
                for (int level = 2; level < 8; level += 2)
                {
                    float a = level*Mathf.PI/16;
                    Vector3 rim = new Vector3(0,9*Mathf.Sin(a),9*Mathf.Cos(a));
                    for (int i=0; i<16; i++)
                        m.Limb(Quaternion.Euler(0,i*22.5f,0)*rim,Quaternion.Euler(0,(i+1)*22.5f,0)*rim,.12f,Paint.Silver);
                }
                m.HotelSign("BOTANIC LAB",new Vector3(0,3.6f,8.3f),0,8,.1f,Paint.DeepGreen);
                Palm(3,1,5);
                Palm(-3,-1,4);
                return m.Build("Conservatory dome");
            }
            if (kind == 1)
            {
                for (int s=-1; s<=1; s+=2)
                {
                    Solid(s*4.6f,.24f,0,6,.48f,9,Paint.Steel);
                    m.Box(s*4.6f,.49f,0,5.6f,.06f,8.6f,Paint.Denim);
                    for (int i=-2; i<=2; i++)
                        m.Box(s*1.54f,.53f,i*2,.13f,1.06f,.14f,Paint.Rust);
                    cover.Add(new Bounds(new Vector3(s*1.54f,.53f,0),new Vector3(.13f,1.06f,9)));
                    for (int i=0;i<8;i++)
                        m.Profile(new Vector3(s*(4.5f+1.6f*Mathf.Cos(i*2)),.53f,3*Mathf.Sin(i*2)),Paint.GreenSkin,
                            1,8,(0,.39f,.31f,0),(.025f,.36f,.30f,0),(.035f,0,0,0));
                    m.Box(s*1.54f,1.12f,0,.22f,.14f,9,Paint.OchreSkin);
                }
                for (int i=-9;i<=9;i++) m.Box(0,.056f,i*.5f,3,.09f,.47f,Paint.Rust);
                return m.Build("Lily pools and footbridge");
            }
            Palm(-5,4,6);
            Palm(4,-4,5);
            for (int s=-1;s<=1;s+=2)
            {
                Solid(s*4,.28f,s*2,5,.56f,2.8f,Paint.DeepGreen);
                for (int j=0;j<17;j++)
                    m.SoftBox(s*4+Mathf.Sin(j*4)*2,.65f+.14f*Mathf.Sin(j),s*2+Mathf.Cos(j)*1.1f,
                        .55f,.42f,.5f,j%3==0 ? Paint.Amber : Paint.Peach,.16f);
            }
            return m.Build("Tropical flower beds");
        }
    }
}

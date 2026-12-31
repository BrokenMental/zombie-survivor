using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        // Buildings stand on level pads. Only the approaches between pads change grade.
        private const float Ramp = 5.5f;
        private Texture2D districtPaving, streetGrain;
        private byte[] streets;
        private int streetWidth, streetDepth;
        private const int Density = 4;

        private float PadLevel(int col, int row)
        {
            // Two separate inland ridges, with a low pass through the centre.
            int north = Mathf.Min(-col - 1, row);
            int west = Mathf.Min(-col - 2, -row - 1);
            int height = Mathf.Max(0, Mathf.Max(north, west));
            int margin = Mathf.Min(Mathf.RoundToInt(bounds.extents.x / StreetSpacing) + col,
                Mathf.FloorToInt(bounds.extents.z / StreetSpacing + .5f) - 1 - row);
            margin = Mathf.Min(margin, Mathf.FloorToInt(bounds.extents.z / StreetSpacing + .5f) + row);
            return Mathf.Max(0, Mathf.Min(height, margin)) * (activeTheme == Theme.HarborMarket ? 2.1f : 2.75f);
        }

        private float Relief(float x, float z)
        {
            if (x >= -StreetSpacing + Ramp || Mathf.Abs(z) <= StreetSpacing - Ramp) return 0;
            int i = Mathf.RoundToInt(x / StreetSpacing), j = Mathf.RoundToInt(z / StreetSpacing);
            float u = Mathf.Clamp01(.5f + (x - i * StreetSpacing) / (2 * Ramp));
            float v = Mathf.Clamp01(.5f + (z - j * StreetSpacing) / (2 * Ramp));
            return Mathf.Lerp(Mathf.Lerp(PadLevel(i-1,j-1), PadLevel(i,j-1), u),
                Mathf.Lerp(PadLevel(i-1,j), PadLevel(i,j), u), v);
        }

        private bool OnGrade(float x, float z, float radius)
        {
            float y = Relief(x, z);
            return Mathf.Abs(y - Relief(x-radius,z-radius)) > .01f || Mathf.Abs(y - Relief(x+radius,z+radius)) > .01f
                || Mathf.Abs(y - Relief(x-radius,z+radius)) > .01f || Mathf.Abs(y - Relief(x+radius,z-radius)) > .01f;
        }

        private static bool CutThrough(int block) => block is 1 or 11 or 23 or 27 or 33;

        // Rasterise the same routes once for both the player's ground and the map.
        private void BuildStreets()
        {
            streetWidth = Mathf.RoundToInt(bounds.size.x * Density);
            streetDepth = Mathf.RoundToInt(bounds.size.z * Density);
            streets = new byte[streetWidth * streetDepth];
            float ex = bounds.extents.x, ez = bounds.extents.z;
            float right = ex - (activeTheme == Theme.SeasidePromenade ? 40 : 10);
            float bottom = -ez + (activeTheme == Theme.SeasidePromenade ? 30 : 10);
            float variation = activeTheme == Theme.HarborMarket ? -1 : 1;
            float arterial = activeTheme == Theme.BotanicalGarden ? 3.6f : 4.7f;

            // A waterfront crescent, a switchback to the ridge and a fork through the ruins.
            Path(arterial, (-ex+9,0),(-136,-4),(-104,1),(-70,0),(44,0),(71,-2),(100,2),(135,-3),(right,1));
            Path(arterial, (0,bottom),(2,-109),(-3,-73),(0,-36),(0,34),(34.4f,68.8f),(0,103.2f),(-3,129),(0,ez-6));
            Path(3.8f, (-ex+13,bottom+8),(-137,bottom),(-99,bottom+4),(-70,bottom),(-18,bottom+1),
                (22,bottom+4),(93,bottom),(right-19,bottom+3),(right,bottom+22),(right-3,-64),
                (right,1),(right-5,72),(right,ez-10));
            Path(3.4f, (-ex+11,-100),(-139,-104),(-101,-100),(-68.8f,-103.2f),(-34.4f,-68.8f),
                (-1,-71),(63,-68),(103.2f,-68.8f),(68.8f,-34.4f),(68.8f,0),(103.2f,34.4f),(right,32));
            Path(3.3f, (-ex+12,35),(-139,29),(-103,37),(-72,34),(-67,68),(-105,72),(-109,93),
                (-99,105),(-61,101),(-36,105),(-30,ez-10));
            Path(3.1f, (-139,bottom+4),(-135,-102),(-141,-69),(-133,-44),(-139,29),
                (-130,64),(-138,105),(-137,ez-11));
            Path(3.2f, (-105,-100),(-101,-69),(-105,-34),(-103,37));
            Path(3.3f, (-69,-103),(-72,-74),(-68,-31),(-69,0),(-72,34));
            Path(3.2f, (-36,bottom+3),(-32,-110),(-34,-69),(-34,0),(-36,34),(-32,68),(-36,105),(0,103));
            Path(3.4f, (-105,-34),(-67,-38),(-33,-34),(2,-34),(37,-37),(69,-34));
            Path(3.8f, (34,bottom+4),(37,-104),(32,-71),(34,-37),(34.4f,34.4f),(34,69),(73,70),(106,67),(right-5,72));
            Path(3.4f, (-36,34),(34,34),(69,31),(74,70),(68,99),(71,ez-14));
            Path(3.2f, (0,103),(39,99),(68,105),(104,101),(100,67),(103,34));
            Path(2.5f, (34,-105),(74,-102),(103,-69),(137,-65),(right-3,-64));
            Path(2.7f, (68,-68),(68,bottom+4));
            Path(2.4f, (-67,68),(-33,71),(-2,67),(0,35));
            Path(2.3f, (101,2),(137,2),(132,-34),(138,-66));
            Path(2.3f, (-141,-69),(-107,-72),(-69,-66),(-34,-69));
            Path(2.1f, (34,101),(38,131),(86,138),(right,131));
            Path(2.1f, (-135,139),(-99,134),(-30,140),(0,129));
            if (activeTheme == Theme.HarborMarket)
            {
                Path(4, (103,-69),(104,-139),(132,-168),(187,-170));
                Path(4, (-138,-136),(-72,-141),(0,-135),(104,-139));
                Path(3, (133,34),(140,98),(135,163),(189,178));
            }
            // Smaller lanes end inside the district instead of continuing through every lot.
            for (int lane = -4; lane <= 4; lane++)
            {
                float u = lane * StreetSpacing;
                float d = variation * Mathf.Sin(lane * 2.7f) * 4;
                if (lane % 2 != 0)
                    Path(1.6f, (u,34),(u+d,65),(u-d,102),(u,136));
                else Path(1.65f, (u,-67),(u+d,-102),(u-d,bottom));
            }
            if (activeTheme == Theme.BotanicalGarden)
            {
                // Trails follow the ridge, split around groves and rejoin at the waterfront.
                Path(2.2f,(-137,139),(-167,163),(-188,166),(-211,144),(-203,108),(-174,81),(-167,39),(-194,2));
                Path(2.1f,(-139,29),(-168,40),(-187,62),(-202,107),(-229,111));
                Path(1.9f,(-139,105),(-168,98),(-186,113),(-180,140),(-167,163),(-143,193),(-104,206),(-68,198),(-42,170),(-30,140));
                Path(1.8f,(-99,134),(-89,160),(-104,206),(-111,227));
                Path(2.3f,(0,172),(36,199),(70,184),(102,189),(136,166),(179,173),(204,145),(228,139));
                Path(2.1f,(86,138),(70,184),(82,213),(127,222),(146,210),(136,166),(146,123),(129,78),(155,52),(182,64),(220,44));
                Path(2,(104,101),(146,123),(166,100),(182,64),(163,25),(155,-12),(132,-34));
                Path(1.9f,(155,-12),(184,-27),(198,-61),(181,-103),(140,-114),(137,-65));
                Path(2.1f,(-194,2),(-210,-29),(-187,-65),(-141,-69));
                Path(1.8f,(-187,-65),(-171,-100),(-181,-129),(-209,-161),(-202,-199),(-172,-228));
                Path(2.6f,(-137,-137),(-179,-129),(-209,-161),(-158,-172),(-110,-158),(-68,-172),(-36,-167),(0,-179),
                    (34,-163),(68,-166),(99,-141),(140,-114),(159,-152),(202,-173),(227,-166));
                Path(2,(-110,-158),(-80,-204),(-39,-214),(0,-179));
                Path(2,(68,-166),(108,-189),(131,-216),(167,-206),(159,-152));
            }
            Roundabout(-34, -69, 8);
            Roundabout(34, 34, 8.5f);

            var pixels = new Color32[streets.Length];
            uint seed = 3561;
            for (int j = 0; j < streetDepth; j++)
            for (int i = 0; i < streetWidth; i++)
            {
                int k = i + j * streetWidth;
                seed = unchecked(1664525 * seed + 1013904223);
                int grain = (int)(seed >> 28) - 8;
                int x = i / Density - streetWidth / (Density * 2), z = j / Density - streetDepth / (Density * 2);
                bool upper = x < -40 && (z > 36 || z < -52);
                bool trail = activeTheme == Theme.BotanicalGarden && (Mathf.Abs(x)>103 || Mathf.Abs(z)>103);
                int tile = i % 8 == 0 || j % 8 == 0 ? -12 : 0;
                Color32 color = streets[k] switch
                {
                    3 => new Color32(225,185,101,255),
                    2 => trail ? new Color32(170,148,107,255) : new Color32(93,99,102,255),
                    4 => new Color32(81,121,83,255),
                    1 => new Color32(172,174,158,255),
                    _ => trail || upper ? new Color32(76,116,83,255) :
                        new Color32((byte)(144+tile),(byte)(145+tile),(byte)(139+tile),255)
                };
                pixels[k] = new Color32((byte)(color.r+grain),(byte)(color.g+grain),(byte)(color.b+grain),255);
            }
            if (districtPaving) Destroy(districtPaving);
            districtPaving = new Texture2D(streetWidth, streetDepth, TextureFormat.RGBA32, true)
                { name = "District streets", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            districtPaving.SetPixels32(pixels);
            districtPaving.Apply(true, true);
            wornRoad.mainTexture = districtPaving;

            wornRoad.SetVector("_Repeat", new Vector4(bounds.size.x / 8, bounds.size.z / 8, 0, 0));

            void Roundabout(float x, float z, float radius)
            {
                int cx = Mathf.RoundToInt((ex + x) * Density), cy = Mathf.RoundToInt((ez + z) * Density);
                int r = Mathf.RoundToInt(radius * Density);
                for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / Density;
                    if (d > radius) continue;
                    streets[cx + dx + (cy + dy) * streetWidth] = d < 3 ? (byte)4 : d < 3.5f ? (byte)1 : (byte)2;
                }
            }

            void Path(float radius, params (float x,float z)[] points)
            {
                float travelled = 0;
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 a = new Vector2(points[i-1].x+ex, points[i-1].z+ez) * Density;
                    Vector2 b = new Vector2(points[i].x+ex, points[i].z+ez) * Density;
                    Vector2 line = b - a;
                    float length = line.magnitude;
                    if (length < .01f) continue;
                    line /= length;
                    float r = radius * Density, curb = r + 2.5f;
                    int left = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x,b.x)-curb));
                    int rightEdge = Mathf.Min(streetWidth-1, Mathf.CeilToInt(Mathf.Max(a.x,b.x)+curb));
                    int low = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y,b.y)-curb));
                    int high = Mathf.Min(streetDepth-1, Mathf.CeilToInt(Mathf.Max(a.y,b.y)+curb));
                    for (int y = low; y <= high; y++)
                    for (int x = left; x <= rightEdge; x++)
                    {
                        Vector2 offset = new Vector2(x+.5f,y+.5f) - a;
                        float projection = Mathf.Clamp(Vector2.Dot(offset,line),0,length);
                        float d = (offset-line*projection).sqrMagnitude;
                        if (d > curb*curb) continue;
                        int k = x + y * streetWidth;
                        byte road = d > r*r ? (byte)1 : radius >= 3.3f && d < .39f &&
                            Mathf.Repeat(travelled+projection, 24) < 11 ? (byte)3 : (byte)2;
                        if (road >= 2 && streets[k] >= 2) streets[k] = 2;
                        else if (road > streets[k]) streets[k] = road;
                    }
                    travelled += length;
                }
            }
        }
    }
}

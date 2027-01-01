using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal static Mesh Building(Vector3 size, int block, List<Bounds> cover, int damagedSide,
            out Mesh damagedSections, out Mesh cutaway, float? exteriorStairLanding = null)
        {
            var model = new ModelBuilder();
            var plan = block == 22 ? new ModelBuilder() : null;
            var damage = new ModelBuilder();
            Paint wall = block % 3 == 0 ? Paint.Rust : block % 3 == 1 ? Paint.Steel : Paint.Peach;
            Paint trim = block % 2 == 0 ? Paint.Navy : Paint.Boots;
            Paint canopy = block % 3 == 1 ? Paint.Jacket : Paint.Cyan;
            float w = size.x, h = size.y, d = size.z;
            const float thickness = BuildingWallThickness;
            const float doorHeight = BuildingDoorHeight;
            const float door = ShopDoorWidth;
            float wing = (w - door) * .5f;
            int damagedWing = (block & 4) == 0 ? -1 : 1;
            float notchWidth = w * .23f;
            float notchDepth = Mathf.Min(d * .23f, 2.7f);
            float roofWidth = w + 2 * RoofOverhang;
            float roofDepth = d + 2 * RoofOverhang;
            RoofSection(0f, -damagedSide * notchDepth * .5f, roofWidth, roofDepth - notchDepth);
            RoofSection(-damagedWing * notchWidth * .5f, damagedSide * (roofDepth - notchDepth) * .5f,
                roofWidth - notchWidth, notchDepth);
            float edgeX = damagedWing * (roofWidth * .5f - notchWidth);
            float edgeZ = damagedSide * (roofDepth * .5f - notchDepth);
            for (int fragment = 0; fragment < 2; fragment++)
            {
                float x = edgeX + damagedWing * notchWidth * (.26f + .39f * fragment);
                var lip = new Vector3(x, h - .18f, edgeZ - damagedSide * .10f);
                damage.BrokenSlab(lip, new Vector3(notchWidth * .43f, .78f, .24f),
                    new Vector3(88f, damagedSide * (9f - 18f * fragment), 0f), Paint.Steel, block + fragment * 53);
            }
            for (int rod = 0; rod < 4; rod++)
            {
                var root = new Vector3(edgeX + damagedWing * (.24f + rod * .26f), h - .18f, edgeZ);
                var bend = root + new Vector3((rod - 1) * .08f, -.13f, damagedSide * .35f);
                model.Limb(root, bend, .035f, Paint.Boots);
                model.Limb(bend, bend + new Vector3(damagedWing * .15f, -.24f, damagedSide * .18f), .03f, Paint.Rust);
            }
            model.Box(0, .023f, 0, w, .046f, d, Paint.Silver, .02f);
            model.Box(0, .052f, 0, door + .25f, .018f, d - .18f, Paint.OchreSkin, .008f);
            plan?.Box(0, .023f, 0, w, .046f, d, Paint.Silver, .02f);
            plan?.Box(0, .052f, 0, door + .25f, .018f, d - .18f, Paint.OchreSkin, .008f);
            model.Box(0, h - .36f, 0, .34f, .14f, d * .42f, Paint.Boots, .035f);
            model.Box(0, h - .443f, 0, .24f, .042f, d * .39f, Paint.Ivory, .013f);
            int stories = Mathf.RoundToInt(h / BuildingStoryHeight);
            if (stories > 1)
            {
                // Multi-story floor separator bands and rooftop safety parapet.
                for (int floor = 1; floor < stories; floor++)
                {
                    float bandY = floor * BuildingStoryHeight;
                    model.Box(0f, bandY, 0f, w + .07f, .12f, d + .07f, trim, .015f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    float missingWidth = side == damagedSide ? notchWidth : 0f;
                    float missingDepth = side == damagedWing ? notchDepth : 0f;
                    model.Box(-damagedWing * missingWidth * .5f, h + .32f, side * (d * .5f - .08f),
                        w - missingWidth, .64f, .14f, trim, .02f);
                    float sideX = side * (w * .5f - .08f);
                    float start = -d * .5f + Mathf.Max(.15f, damagedSide < 0 ? missingDepth : 0f);
                    float end = d * .5f - Mathf.Max(.15f, damagedSide > 0 ? missingDepth : 0f);
                    if (side == 1 && exteriorStairLanding.HasValue)
                    {
                        float halfLanding = ExteriorStairLandingLength * .5f;
                        SideParapet(start, exteriorStairLanding.Value - halfLanding);
                        SideParapet(exteriorStairLanding.Value + halfLanding, end);
                    }
                    else SideParapet(start, end);

                    void SideParapet(float from, float to)
                    {
                        if (to > from)
                            model.Box(sideX, h + .32f, (from + to) * .5f, .14f, .64f, to - from, trim, .02f);
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                bool damagedFacade = side == damagedSide;
                float facade = side * (d * .5f - thickness * .5f);
                model.Box(side * (door * .5f + .16f), .065f, 0, .085f, .022f, d - .2f, Paint.Peach, .008f);
                float sideX = side * (w - thickness) * .5f;
                const float winZ = 0f;
                const float winHalf = BuildingWindowWidth * .5f;
                const float winBottom = BuildingWindowSill;
                const float winTop = winBottom + BuildingWindowHeight;
                float southLen = (winZ - winHalf) - (-d * .5f);
                float northLen = (d * .5f) - (winZ + winHalf);
                bool stairWall = side > 0 && exteriorStairLanding.HasValue;
                if (stairWall)
                {
                    if (side == damagedWing)
                    {
                        SideWall(-1, d * .5f, -d * .25f);
                        SideWall(1, d * .5f, d * .25f);
                    }
                    else SideWall(0, d, 0f);
                }
                else
                {
                    SideWall(-1, southLen, -d * .5f + southLen * .5f);
                    SideWall(1, northLen, winZ + winHalf + northLen * .5f);
                    Part(new Vector3(sideX, winBottom * .5f, winZ), new Vector3(thickness, winBottom, winHalf * 2f), wall);
                    Part(new Vector3(sideX, (h + winTop) * .5f, winZ), new Vector3(thickness, h - winTop, winHalf * 2f), wall);
                }
                Part(new Vector3(0, (h + doorHeight) * .5f, facade), new Vector3(door, h - doorHeight, thickness), wall);
                model.Box(0, doorHeight + .075f, facade + side * .20f, door + .20f, .15f, .30f, trim, .02f);
                cover.Add(new Bounds(new Vector3(0, doorHeight + .25f, facade + side * .40f),
                    new Vector3(door + .40f, .12f, .82f)));
                model.RoundedBox(0, doorHeight + .25f, facade + side * .40f, door + .40f, .12f, .82f, canopy, .095f);
                model.Box(0, doorHeight + .44f, facade + side * .22f, 1.20f, .20f, .12f, Paint.Ivory, .03f);
                if (block == 4 || (block == 22 && side < 0))
                    AddressPlate(model, side, facade, block == 4);
                for (int column = -1; column <= 1; column += 2)
                {
                    float x = column * (door + wing) * .5f;
                    bool fractured = damagedFacade && column == damagedWing;
                    float solidHeight = fractured ? h - 1.85f : h;
                    Part(new Vector3(x, solidHeight * .5f, facade), new Vector3(wing, solidHeight, thickness), wall);
                    if (fractured)
                        damage.BrokenWall(new Vector3(x, solidHeight, facade), wing, h - solidHeight, thickness, 0f, wall, block);
                    float windowWidth = Mathf.Min(1.55f, wing * .67f);
                    if (VisualTrial.Wear && wing > 4f)
                    {
                        // Branch from the stressed upper window corner, clear of the canopy and pipe.
                        int seed = block * 11 + column * 3 + side;
                        float face = side * (d * .5f + .005f);
                        var corner = new Vector3(x + column * (windowWidth * .5f + .1f), 2.05f, face);
                        int count = fractured ? 10 : 4 + seed % 4;
                        for (int j = 0; j < count; j++)
                        {
                            float shift = .07f + .108f * Mathf.Sin(seed + j * 2.7f);
                            var end = corner + new Vector3(column * shift, .135f + .05f * Mathf.Sin(seed + j), 0);
                            float width = (fractured ? .038f : .021f) * (1f - .8f * j / count);
                            model.Streak(corner, end, width, width * .86f, side, Paint.Boots);
                            if (j % 3 == 1)
                            {
                                var fork = end + new Vector3(column * .21f, -.074f, side * .002f);
                                model.Streak(end, fork, width * .64f, .002f, side, Paint.Boots);
                                model.Streak(end + Vector3.up * .012f, fork + Vector3.up * .027f,
                                    width * 1.2f, .006f, side, Paint.Silver);
                            }
                            corner = end;
                        }
                    }
                    float windowZ = facade + side * .21f;
                    int visibleFloors = fractured ? stories - 1 : stories;
                    for (int floor = 0; floor < visibleFloors; floor++)
                    {
                        float windowY = floor * BuildingStoryHeight + BuildingWindowCenter;
                        model.Box(x, windowY, windowZ, windowWidth, BuildingWindowHeight, .10f, trim, .035f);
                        Paint glass = (block + floor + (column > 0 ? 1 : 0)) % 3 == 0 ? Paint.Navy : Paint.Steel;
                        model.Box(x, windowY, windowZ + side * .057f, windowWidth - .14f, BuildingWindowHeight - .14f, .043f, glass, .016f);
                        model.Box(x, windowY + BuildingWindowHeight * .23f, windowZ + side * .08f,
                            windowWidth - .12f, .047f, .023f, Paint.Ivory, .008f);
                        model.Box(x, windowY, windowZ + side * .085f, .05f, BuildingWindowHeight - .14f, .026f, Paint.Ivory, .009f);
                        model.Box(x, windowY - BuildingWindowHeight * .5f, windowZ + side * .092f, windowWidth + .10f, .075f, .22f, Paint.Silver, .025f);
                        if (VisualTrial.Facades && !fractured)
                        {
                            if (VisualTrial.DistrictDetail)
                            {
                                // Raised stone surround with a dark return and projecting drip edge.
                                float sill = windowY - BuildingWindowHeight * .5f;
                                float lintel = windowY + BuildingWindowHeight * .5f;
                                Paint stone = (block + column) % 3 == 0 ? Paint.Bandage : Paint.Ivory;
                                float span = windowWidth * .5f;
                                for (int end = -1; end <= 1; end += 2)
                                {
                                    float jamb = x + end * (span + .052f);
                                    model.Box(jamb, windowY, windowZ + side * .041f,
                                        .118f, BuildingWindowHeight, .154f, stone, .014f);
                                    model.Box(jamb - end * .05f, windowY, windowZ + side * .12f,
                                        .019f, BuildingWindowHeight - .087f, .021f, trim, .004f);
                                    model.Box(x + end * (span - .156f), sill - .119f, windowZ + side * .065f,
                                        .134f, .155f, .172f, stone, .015f);
                                }
                                model.Box(x, lintel + .052f, windowZ + side * .061f,
                                    windowWidth + .31f, .117f, .19f, stone, .013f);
                                model.Box(x, sill - .055f, windowZ + side * .093f,
                                    windowWidth + .29f, .076f, .26f, stone, .012f);
                                model.Box(x, sill - .082f, windowZ + side * .222f,
                                    windowWidth + .24f, .016f, .019f, trim, .004f);
                            }
                            int style = (block + floor + (column > 0 ? 2 : 0)) % 4;
                            float z = windowZ + side*.102f;
                            Paint linen = (block + floor) % 3 == 0 ? Paint.Peach : Paint.Ivory;
                            if (style == 0)
                            {
                                float span = windowWidth * .5f - .13f;
                                int slats = 4 + (block + floor) % 3;
                                for (int panel = -1; panel <= 1; panel += 2)
                                {
                                    float mid = x + panel * (.033f + span * .5f);
                                    for (int i = 0; i < slats; i++)
                                        model.Box(mid, windowY+.31f-i*.085f, z, span,.052f,.018f,
                                            i == slats-1 ? Paint.Silver : linen, .004f, new Vector3(side*23,0,0));
                                    model.Pipe(new Vector3(mid,windowY+.34f,z+side*.016f),
                                        new Vector3(mid,windowY+.28f-(slats-1)*.085f,z+side*.016f),.006f,Paint.Steel);
                                }
                            }
                            if (style == 1 || style == 2)
                            {
                                // Pleats gather towards the sill. Leave a gap at the centre bar.
                                int folds = style == 1 ? 4 : 6;
                                for (int i = 0; i < folds; i++)
                                {
                                    float hem = .009f * Mathf.Sin(i*2.14f+block);
                                    float px = x+column*(windowWidth*.5f-.133f-i*.064f);
                                    model.RoundedBox(px,windowY+hem,z+side*(i%2)*.017f,
                                        .073f,BuildingWindowHeight-.22f+hem,.044f,linen,.019f);
                                }
                                model.RoundedBox(x+column*(windowWidth*.5f-.10f-folds*.032f),
                                    windowY-.13f,z+side*.047f,folds*.067f,.044f,.014f,canopy,.006f);
                            }
                        }
                        if (floor == 0 && !fractured)
                        {
                            float top = windowY + BuildingWindowHeight * .5f + .19f;
                            // Two steps approximate the sloped awning within 3 cm.
                            for (int strip = 0; strip < 2; strip++)
                                cover.Add(new Bounds(new Vector3(x, top + .03f - strip * .06f,
                                    windowZ + side * (.115f + strip * .29f)), new Vector3(windowWidth + .24f, .084f, .29f)));
                            model.Box(x, top, windowZ + side * .26f, windowWidth + .24f, .084f, .58f,
                                canopy, .027f, new Vector3(side * 12f, 0f, 0f));
                            model.Box(x, top - .108f, windowZ + side * .526f, windowWidth + .24f,
                                .115f, .038f, trim, .012f);
                        }
                    }
                    if (VisualTrial.Facades && !fractured)
                    {
                        float edge = column*(w*.5f-.26f);
                        float outZ = facade + side*(thickness*.5f+.052f);
                        if (side > 0 || column < 0)
                        {
                            model.Pipe(new Vector3(edge,.14f,outZ),new Vector3(edge,h-.13f,outZ),.047f,Paint.Steel);
                            for(int n=0;n<stories*2;n++)
                            {
                                float y=.32f+n*1.37f;
                                model.RoundedBox(edge,y,outZ,.155f,.049f,.126f,Paint.Silver,.014f);
                                model.Box(edge+.058f,y,outZ+side*.064f,.022f,.024f,.012f,Paint.Boots,.004f);
                            }
                            model.Pipe(new Vector3(edge,.14f,outZ),new Vector3(edge,.078f,outZ+side*.13f),.046f,Paint.Steel);
                            if (VisualTrial.Wear && wing > 4f)
                            {
                                // Leaching from the lower pipe clamp. A broad faded lip feeds narrow rivulets.
                                for (int i = 0; i < 3; i++)
                                {
                                    float seed = block + side * 2.7f + column + i * 1.78f;
                                    float length = .32f + .31f * (.5f + .5f * Mathf.Sin(seed));
                                    var from = new Vector3(edge - column * (.054f + i * .018f), 1.67f,
                                        outZ - side * (.048f - i * .0015f));
                                    for (int j = 1; j <= 5; j++)
                                    {
                                        var to = from + new Vector3(.009f * Mathf.Sin(seed + j) - column * .009f,
                                            -length / 5, 0);
                                        float width = i == 0 ? .034f : i == 1 ? .017f : .007f;
                                        model.Streak(from, to, width * (6 - j) / 5, width * (5.3f - j) / 5, side,
                                            i == 1 ? Paint.Rust : Paint.Boots);
                                        from = to;
                                    }
                                }
                            }
                        }
                        if (stories > 1 && column < 0)
                        {
                            float ventY = BuildingStoryHeight+.32f;
                            model.RoundedBox(x,ventY,outZ,.76f,.42f,.26f,Paint.Silver,.031f);
                            for(int i=0;i<7;i++)
                                model.Box(x,ventY-.135f+i*.045f,outZ+side*.131f,.65f,.019f,.012f,Paint.Steel,.003f);
                            model.Box(x,ventY-.235f,outZ,.86f,.044f,.34f,Paint.Steel,.009f);
                            Vector3 cable = new Vector3(x-.34f,ventY,outZ);
                            for (int joint=1;joint<=6;joint++)
                            {
                                float t=joint/6f;
                                var next = new Vector3(Mathf.Lerp(x-.34f,edge+.06f,t),
                                    ventY-.21f*t-.19f*4*t*(1-t),outZ);
                                model.Pipe(cable,next,.016f,Paint.Boots);
                                if (joint==3 || joint==6)
                                    model.RoundedBox(next.x,next.y,outZ-side*.017f,.055f,.071f,.094f,Paint.Silver,.009f);
                                cable=next;
                            }
                        }
                        for (int j=0;j<4;j++)
                        {
                            float y = .59f + j*.083f;
                            float Path(int k) => x-column*(.43f + .055f*k + .057f*Mathf.Sin(2.5f*k+block));
                            var root = new Vector3(Path(j),y,outZ-side*.05f);
                            model.Pipe(root,new Vector3(Path(j+1),y+.083f,root.z),.008f-.0013f*j,Paint.Boots);
                            if (j == 2) model.Pipe(root,root+new Vector3(.126f*column,.057f,0),.0038f,Paint.Boots);
                        }
                        // A short worn section of brick plinth, staggered joints below the sill.
                        if (block%3==0 || block==22)
                        {
                            float left=x-.92f;
                            for(int row=0;row<3;row++)
                            for(int col=0;col<5;col++)
                            {
                                float px=left+col*.41f+(row%2)*.205f;
                                float chip = .5f+.5f*Mathf.Sin(block+row*7.1f+col*2.3f);
                                model.Box(px,.157f+row*.154f,outZ-side*(.048f-.004f*chip),.399f-.008f*chip,.144f,.022f,
                                    chip>.96f ? Paint.OchreSkin : Paint.Rust,.006f);
                            }
                        }
                        else
                        {
                            // Panel seams and bolt caps are confined to the solid wall.
                            for(int band=0;band<2;band++)
                            {
                                float px=x+column*(.82f+band*.09f);
                                model.Box(px,.46f,outZ-side*.048f,.017f,.71f,.014f,Paint.Steel,.004f);
                            }
                        }
                        if (VisualTrial.Materials && block%2==0 && (side>0 || column<0))
                            for(int drip=0;drip<3;drip++)
                            {
                                float length = .13f+.118f*Mathf.Abs(Mathf.Sin(block*7+drip*3.87f));
                                float dripX = edge-column*(.049f+.017f*drip);
                                model.Box(dripX,.32f-length*.5f,outZ-side*.05f,
                                    .018f-drip*.003f,length,.007f,Paint.Rust,.002f);
                            }
                        // Papers under the interior display, outside the doorway.
                        for (int i=0;i<3;i++)
                        {
                            float px=x-.31f+i*.31f, pz=facade-side*(.52f+.08f*i);
                            int start=model.VertexCount;
                            model.Box(px,.050f,pz,.17f,.006f,.22f,i==0 ? Paint.Bandage : Paint.Ivory,.002f);
                            model.Box(px-.023f,.054f,pz+.072f,.08f,.002f,.022f,Paint.Rust,.0005f);
                            for(int line=0;line<3;line++)
                                model.Box(px,.054f,pz+.02f-line*.028f,.125f-.017f*line,.002f,.006f,Paint.Steel,.0005f);
                            model.RotateFrom(start,new Vector3(px,.05f,pz),Quaternion.Euler(0,i*32f+block*9f,0));
                        }
                    }
                    model.Box(x, .45f, facade - side * .22f, wing, .81f, .075f, trim, .035f);
                    model.Box(x, 2.11f, facade - side * .229f, windowWidth * .76f, .49f, .09f, Paint.Boots, .033f);
                    model.Box(x, 2.11f, facade - side * .274f, windowWidth * .64f, .38f, .028f, canopy, .019f);
                }
                for (int floor = 1; !stairWall && floor < stories; floor++)
                {
                    float x = side * (w * .5f + .032f);
                    float y = floor * BuildingStoryHeight + BuildingWindowCenter;
                    for (int pane = -1; pane <= 1; pane++)
                    {
                        if (side == damagedWing && pane == damagedSide && floor == stories - 1) continue;
                        float z = pane * d * .25f;
                        model.Box(x, y, z, .065f, BuildingWindowHeight, BuildingWindowWidth, trim, .025f);
                        model.Box(x + side * .046f, y, z, .042f, BuildingWindowHeight - .14f, BuildingWindowWidth - .14f, Paint.Steel, .029f);
                        model.Box(x + side * .068f, y, z, .032f, BuildingWindowHeight - .12f, .058f, Paint.Ivory, .009f);
                        model.Box(x + side * .077f, y - BuildingWindowHeight * .5f, z,
                            .19f, .075f, BuildingWindowWidth + .10f, Paint.Silver, .022f);
                    }
                }
                if (damagedFacade)
                {
                    var fallen = new Vector3(damagedWing * w * .34f, .19f, facade + side * .68f);
                    damage.BrokenSlab(fallen, new Vector3(1.85f, 1.20f, .24f), new Vector3(81f, side * 19f, -9f), wall, block);
                    damage.ScatterRubble(fallen - Vector3.up * fallen.y, new Vector2(1.16f, .56f), 8, block, wall);
                    if ((VisualTrial.Materials || (VisualTrial.Wear && w >= 13.5f)) && block%3==1)
                    {
                        // Keep the chair beside the slab, away from the entrance.
                        Vector3 p = fallen + new Vector3(damagedWing * (VisualTrial.Wear ? 1.72f : 1.23f),.023f,side*.07f);
                        damage.RoundedBox(p.x,p.y,p.z,.39f,.42f,.055f,Paint.Rust,.018f);
                        damage.RoundedBox(p.x,p.y,p.z-side*.034f,.344f,.38f,.019f,Paint.OchreSkin,.009f);
                        damage.RoundedBox(p.x,p.y-.185f,p.z-side*.235f,.38f,.046f,.42f,Paint.OchreSkin,.019f);
                        for(int leg=-1;leg<=1;leg+=2)
                        for(int edge=-1;edge<=1;edge+=2)
                        {
                            Vector3 joint=p+new Vector3(leg*.165f,edge*.165f,side*.02f);
                            var tip=joint+new Vector3(leg*.025f,edge*.013f,side*.38f);
                            damage.Pipe(joint,tip,.016f,Paint.Steel);
                            damage.Pipe(tip,tip+Vector3.forward*(side*.034f),.019f,Paint.Boots);
                        }
                        if (VisualTrial.Wear)
                        {
                            for (int leg = -1; leg <= 1; leg += 2)
                            {
                                var brace = p + new Vector3(leg * .165f, -.165f, side * .22f);
                                damage.Pipe(brace, brace + Vector3.up * .33f, .011f, Paint.Steel);
                                damage.Pipe(p + new Vector3(leg * .165f, -.18f, -side * .04f),
                                    p + new Vector3(leg * .165f, -.18f, -side * .42f), .017f, Paint.Rust);
                            }
                            damage.Box(p.x - .08f, p.y + .209f, p.z, .092f, .005f, .021f, Paint.Peach, .002f);
                        }
                    }
                }
                float interiorX = side * (w * .5f - 1.15f);
                Part(new Vector3(interiorX, .52f, side * d * .18f), new Vector3(.95f, 1.04f, 3.45f), Paint.Boots);
                Display(model);
                if (plan != null) Display(plan);

                void Display(ModelBuilder builder)
                {
                    builder.RoundedBox(interiorX, 1.05f, side * d * .18f, 1.03f, .09f, 3.51f, Paint.Peach, .085f);
                    if (VisualTrial.Wear)
                    {
                        // Scratches and worn varnish on the aisle edge, including the shop cutaway.
                        int seed = block * 5 + side + 1;
                        for (int i = 0; i < 4 + seed % 6; i++)
                        {
                            float z = side * d * .18f + 1.52f * Mathf.Sin(seed + i * 2.16f);
                            float x = interiorX - side * (.37f + .051f * Mathf.Cos(seed + i));
                            float length = .054f + .125f * Mathf.Abs(Mathf.Sin(i + seed));
                            float width = .006f + .002f * (i % 3);
                            float offset = i % 2 == 0 ? .023f : -.012f;
                            builder.FloorScratch(new Vector3(x, 1.097f, z), length, offset, width,
                                i % 3 == 0 ? Paint.Rust : Paint.Bandage);
                            if (i % 3 == 1)
                                builder.FloorScratch(new Vector3(x - side * .023f, 1.097f, z + .012f),
                                    length * .58f, offset * .61f, width * .44f, Paint.Rust);
                            builder.Box(interiorX - side * .515f, 1.05f, z, .004f, .009f + width, length * .67f,
                                Paint.Rust, .001f, new Vector3(4 * (i % 3 - 1), 0, 0));
                        }
                    }
                    for (int i = -1; i <= 1; i++)
                        builder.SoftBox(interiorX, 1.22f, side * d * .18f + i * .8f, .48f, .31f, .54f,
                            i == 0 ? Paint.Amber : Paint.Jacket, .045f);
                }

                void SideWall(int end, float length, float z)
                {
                    if (length <= .1f) return;
                    bool fractured = side == damagedWing && end == damagedSide;
                    float solidHeight = fractured ? h - 1.70f : h;
                    Part(new Vector3(sideX, solidHeight * .5f, z), new Vector3(thickness, solidHeight, length), wall);
                    if (fractured)
                        damage.BrokenWall(new Vector3(sideX, solidHeight, z), length, h - solidHeight, thickness, 90f, wall, block + 43);
                }
            }
            if (block == 22)
            {
                // Leave the central aisle, window landing and north rubble clear.
                float west = -w * .5f + thickness, north = d * .5f - thickness;
                const float east = -2.22f, south = 2.05f, opening = 2.1f;
                float jamb = east - opening;
                float middle = (jamb + west) * .5f;
                Part(new Vector3(east, 1.55f, (north + south) * .5f), new Vector3(.18f, 3.1f, north - south), Paint.Steel);
                Part(new Vector3(middle, 1.55f, south), new Vector3(jamb - west, 3.1f, .18f), Paint.Steel);
                Part(new Vector3((jamb + east) * .5f - .045f, 2.77f, south),
                    new Vector3(opening - .09f, .66f, .18f), Paint.Navy);
                model.RoundedBox(middle, 1.63f, south - .12f, 1.46f, .62f, .09f, Paint.Navy, .04f);
                model.Box(middle - .34f, 1.63f, south - .17f, .36f, .11f, .02f, Paint.Ivory);
                model.Box(middle - .34f, 1.63f, south - .18f, .11f, .36f, .02f, Paint.Ivory);
                model.Limb(new Vector3(middle + .04f, 1.63f, south - .19f), new Vector3(middle + .5f, 1.63f, south - .19f), .036f, Paint.Amber);
                for (int side = -1; side <= 1; side += 2)
                    model.Limb(new Vector3(middle + .33f, 1.63f + side * .16f, south - .19f),
                        new Vector3(middle + .5f, 1.63f, south - .19f), .036f, Paint.Amber);
                // The service shutter sits in front of the decorative wall trim.
                cover.Add(new Bounds(new Vector3(ServiceX, 1.27f, north - .15f), new Vector3(2.14f, 2.54f, .30f)));
                Shutter(model, north - .22f);
                Shutter(plan, north - .22f);
            }
            cutaway = plan?.Build("Workshop floor");
            damagedSections = damage.Build("Fractured masonry");
            return model.Build("Walk-in street shop");

            static void Shutter(ModelBuilder model, float z)
            {
                const float x = ServiceX;
                model.RoundedBox(x, 1.29f, z, 2.14f, 2.48f, .14f, Paint.Navy, .052f);
                for (int i = 0; i < 14; i++)
                    model.RoundedBox(x, .17f + i * .17f, z - .075f, 1.92f, .163f, .045f, Paint.Silver, .015f);
                model.RoundedBox(x, 1.36f, z - .115f, .67f, .88f, .095f, Paint.Rust, .045f);
                model.RoundedBox(x, 1.5f, z - .166f, .54f, .44f, .035f, Paint.Boots, .016f);
                for (int i = -2; i <= 2; i++)
                    model.RoundedBox(x, 1.5f + .072f * i, z - .19f, .42f, .03f, .02f, Paint.Steel, .009f);
                model.RoundedBox(x, 1.1f, z - .18f, .29f, .14f, .06f, Paint.Amber, .03f);
            }

            void RoofSection(float x, float z, float width, float depth)
            {
                model.Box(x, h - .15f, z, width, .30f, depth, trim, .045f);
                cover.Add(new Bounds(new Vector3(x, h - .15f, z), new Vector3(width, .30f, depth)));
            }

            void Part(Vector3 center, Vector3 extent, Paint paint)
            {
                cover.Add(new Bounds(center, extent));
                if (plan != null && center.y - extent.y * .5f < .01f)
                {
                    float height = Mathf.Min(extent.y, paint == Paint.Boots ? 1.04f : .62f);
                    plan.Box(center.x, height * .5f, center.z, extent.x, height, extent.z, paint, .045f);
                }
                if (center.y + extent.y * .5f >= h - .001f)
                {
                    // Keep the structural collider continuous, but cap visible masonry under the slab.
                    center.y -= .15f;
                    extent.y -= .30f;
                }
                model.Box(center.x, center.y, center.z, extent.x, extent.y, extent.z, paint, .045f);
            }
        }

        internal const float ServiceX = -4.48f;

        internal static Mesh Shrub()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, .72f, 0, 3.6f, 1.44f, 1.65f, Paint.DeepGreen, .62f);
            if (VisualTrial.Park)
            {
                for (int i = 0; i < 5; i++)
                {
                    float height = 1.19f + .14f * Mathf.Sin(i * 2.1f);
                    Bough(model, new Vector3((i - 2) * .59f, height, .08f * Mathf.Cos(i * 4)), .59f, .69f, .83f, i);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float z = side * (.72f + .05f * Mathf.Sin(i * 3.7f));
                        model.Profile(new Vector3((i - 2) * .62f, 0, z), i % 2 == 0 ? Paint.DeepGreen : Paint.Jacket,
                            1, 7, (.31f,.33f,.18f,0), (.74f,.44f,.32f,0), (height,.32f,.23f,-side*.07f),
                            (height + .17f,.14f,.12f,-side*.15f));
                        for (int spray = 0; spray < 13; spray++)
                        {
                            float phase = i * 3.4f + spray * 2.4f;
                            var stem = new Vector3((i - 2) * .62f + .24f * Mathf.Sin(phase),
                                .52f + (height - .39f) * (spray / 13f), z + side * .12f);
                            var tip = stem + new Vector3(.19f * Mathf.Cos(phase), .13f + .21f * Mathf.Sin(phase),
                                side * (.29f + .07f * Mathf.Cos(phase)));
                            var width = new Vector3(.069f, .049f * Mathf.Sin(phase), 0);
                            model.Blade(stem, (stem + tip) * .5f + Vector3.up * .075f, tip, width,
                                spray % 4 == 0 ? Paint.GreenSkin : spray % 3 == 1 ? Paint.DeepGreen : Paint.Jacket);
                        }
                    }
                }
            }
            else
            {
                model.RoundedBox(-.86f, 1.29f, 0, 1.68f, 1.15f, 1.86f, Paint.Jacket, .68f);
                model.RoundedBox(.77f, 1.32f, .08f, 1.76f, 1.30f, 1.7f, Paint.GreenSkin, .61f);
            }
            // Low, non-solid foliage reaches the hiding strip beside the collision core.
            for (int side = -1; side <= 1; side += 2)
                for (int i = -2; i <= 2; i++)
                {
                    if (VisualTrial.Park)
                    {
                        float tuft = Mathf.Sin(4 * i + side);
                        Bough(model, new Vector3(i * .6f, .29f + .036f * tuft, side * (1.05f - .05f * tuft)),
                            .47f + .055f * tuft, .43f + .115f * tuft, .55f, 6 + side * i);
                        continue;
                    }
                    model.RoundedBox(i * .58f, .23f, side * (1.14f + .06f * (i & 1)), .84f,
                        .66f + .12f * (i & 1), 1.02f, (i & 1) == 0 ? Paint.DeepGreen : Paint.Jacket, .29f);
                }
            return model.Build("Sheltering shrubs");
        }

        // Dense core, offset sprays around the rim and lighter new growth above.
        private static void Bough(ModelBuilder model, Vector3 center, float x, float y, float z, int seed)
        {
            model.Profile(center, seed % 3 == 0 ? Paint.DeepGreen : Paint.Jacket, 1, 9,
                (-y * .82f, x * .38f, z * .32f, 0), (-y * .18f, x, z, 0),
                (y * .47f, x * .77f, z * .78f, z * .09f), (y * .88f, x * .22f, z * .24f, 0));
            for (int i = 0; i < 9; i++)
            {
                float a = seed * 1.07f + i * 2.4f;
                float rise = .23f + .43f * Mathf.Sin(a * 3.2f + seed * .53f);
                float scale = .38f + .12f * Mathf.Cos(a * 2 + seed);
                var leaf = center + new Vector3(x * Mathf.Cos(a) * .65f, y * rise, z * Mathf.Sin(a) * .64f);
                float r = x * scale, h = y * scale, d = z * scale;
                model.Profile(leaf, rise < .03f ? Paint.DeepGreen : Paint.Jacket, 1, 6,
                    (-h, r * .21f, d * .26f, 0), (0, r, d, 0), (h * .84f, r * .37f, d * .36f, d * .12f));
                for (int spray = -2; spray <= 2; spray++)
                {
                    float curl = Mathf.Sin(17 * a + spray * 2.31f);
                    float yaw = a + spray * .57f + curl * .21f;
                    var direction = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw));
                    var stem = leaf + direction * (.28f * r);
                    var tip = leaf + direction * (.139f + r * (1.01f + .27f * curl)) + Vector3.up * (h * .65f + .109f * Mathf.Cos(yaw * 3));
                    Vector3 bend = Vector3.Lerp(stem, tip, .45f) + Vector3.up * (.035f - .071f * curl);
                    model.Blade(stem, bend, tip + Vector3.Cross(direction, Vector3.up) * (.045f * curl),
                        Vector3.Cross(direction, Vector3.up) * (.073f + curl * .019f),
                        spray == 0 && rise > .32f ? Paint.GreenSkin : spray > 0 ? Paint.Jacket : Paint.DeepGreen);
                }
            }
        }

        internal static Mesh ParkGrass()
        {
            var model = new ModelBuilder();
            var random = new System.Random(819);
            float Unit() => (float)random.NextDouble();
            // One shared, non-solid mesh. Leave the bench, the hiding strips and both paths open.
            foreach (var center in new[] { new Vector3(-3.2f, 0, -2.9f), new Vector3(3, 0, 3.2f),
                new Vector3(-5.67f, 0, 1.4f), new Vector3(5.63f, 0, -1.7f) })
            {
                for (int tuft = 0; tuft < 32; tuft++)
                {
                    float a = Unit() * 6.283f;
                    float radius = .34f + Unit() * 1.05f;
                    var root = center + new Vector3(Mathf.Cos(a) * radius, .005f, Mathf.Sin(a) * radius);
                    if (Mathf.Abs(center.x) > 5) root.x = center.x + Mathf.Sign(center.x) * Unit() * .55f;
                    float height = .09f + Unit() * .19f;
                    for (int blade = 0; blade < 7; blade++)
                    {
                        float bend = Unit();
                        float angle = a + blade * 2.4f + bend * .75f;
                        var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var stem = root + dir * (Unit() * .12f);
                        var tip = stem + dir * (.04f + Unit() * .14f) + Vector3.up * (height * (.56f + Unit() * .61f));
                        model.Blade(stem, Vector3.Lerp(stem, tip, .53f) + Vector3.up * (.019f + bend * .048f), tip,
                            Vector3.Cross(dir, Vector3.up) * (.009f + .012f * Unit()),
                            blade % 4 == 0 ? Paint.GreenSkin : blade % 2 == 0 ? Paint.DeepGreen : Paint.Jacket);
                    }
                }
            }
            return model.Build("Park grass");
        }
        internal static Mesh Planter()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, .29f, 0, 3.4f, .58f, 2.7f, Paint.Silver, .48f);
            model.RoundedBox(0, .58f, 0, 3.13f, .12f, 2.43f, Paint.Jacket, .43f);
            return model.Build("Raised garden");
        }

        internal static Mesh ParkTree(bool alternate = false)
        {
            var model = new ModelBuilder();
            if (VisualTrial.Park)
            {
                model.Profile(Vector3.zero, Paint.Rust, 1, 10, (-.045f,.24f,.21f,0), (.29f,.15f,.14f,0),
                    (1.36f,.123f,.12f,-.07f), (2.36f,.072f,.065f,.04f), (3.03f,.033f,.03f,0));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 2.4f;
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var knee = dir * (.24f + .047f * Mathf.Cos(a)) + Vector3.up * .061f;
                    var lateral = Vector3.Cross(dir, Vector3.up) * (.12f * Mathf.Sin(a * 3));
                    var heel = Vector3.up * (.245f + .063f * Mathf.Cos(i)) + dir * .083f;
                    var end = dir * (.49f + .079f * Mathf.Sin(i)) + lateral - Vector3.up * .032f;
                    model.Root(heel, knee, end, .104f);
                    if (i % 2 == 1)
                    {
                        var branch = Vector3.Cross(dir, Vector3.up) * .157f;
                        model.Root(knee, Vector3.Lerp(knee, end, .42f) + branch * .55f, end + branch, .037f);
                    }
                    var joint = Vector3.up * (1.61f + .15f * i) - Vector3.forward * .05f;
                    var fork = joint + dir * .43f + Vector3.up * .35f;
                    float tier = Mathf.Sin(a * 1.7f + (alternate ? .9f : .1f));
                    var crown = dir * (.78f - i * .055f + .106f * tier)
                        + Vector3.up * (2.52f + i * .124f + .165f * tier);
                    if (alternate)
                    {
                        crown += dir * (.165f * Mathf.Sin(a)) + Vector3.up * (.23f * Mathf.Cos(a));
                        fork += dir * (.094f * Mathf.Sin(a));
                    }
                    model.Pipe(joint, fork, .067f, Paint.Rust);
                    model.Pipe(fork, crown, .043f, Paint.Rust);
                    var twig = crown + .38f * Vector3.Cross(dir, Vector3.up) - .15f * Vector3.up;
                    model.Pipe(Vector3.Lerp(fork, crown, .32f), twig, .024f, Paint.Rust);
                    Bough(model, crown, .65f + .12f * Mathf.Cos(a), .57f + .12f * Mathf.Sin(a),
                        .61f, alternate ? i + 12 : i);
                }
                Bough(model, alternate ? new Vector3(-.14f, 3.42f, .06f) : new Vector3(.07f, 3.23f, -.04f),
                    alternate ? .47f : .61f, alternate ? .63f : .44f, .53f, alternate ? 11 : 8);
                return model.Build("Park tree");
            }
            model.Limb(Vector3.zero, new Vector3(.12f, 2.26f, -.10f), .31f, Paint.Rust);
            model.Limb(new Vector3(.08f, 1.47f, -.06f), new Vector3(-.71f, 2.57f, .16f), .18f, Paint.Rust);
            model.Limb(new Vector3(.1f, 1.76f, -.08f), new Vector3(.63f, 2.73f, -.28f), .14f, Paint.Rust);
            model.RoundedBox(-.62f, 2.66f, .20f, 1.48f, 1.21f, 1.52f, Paint.DeepGreen, .62f);
            model.RoundedBox(.65f, 2.83f, -.21f, 1.52f, 1.34f, 1.45f, Paint.Jacket, .61f);
            model.RoundedBox(.10f, 3.16f, .07f, 1.21f, 1.00f, 1.26f, Paint.GreenSkin, .47f);
            return model.Build("Park tree");
        }

        private static void AddressPlate(ModelBuilder model, int side, float facade, bool house)
        {
            float x = -side * 1.40f;
            float z = facade + side * (BuildingWallThickness * .5f + .026f);
            model.SoftBox(x, 1.52f, z, .65f, .46f, .056f, Paint.Navy, .025f);
            model.SoftBox(x, 1.52f, z + side * .033f, .59f, .40f, .022f,
                house ? Paint.Amber : Paint.Cyan, .01f);
            if (house) Digit(0, 5);
            else { Digit(-.127f, 2); Digit(.127f, 3); }

            void Digit(float offset, int number)
            {
                float middle = x - side * offset;
                for (int row = -1; row <= 1; row++)
                    model.Box(middle, 1.52f + row * .132f, z + side * .048f,
                        .172f, .038f, .016f, Paint.Ink, .005f);
                for (int row = -1; row <= 1; row += 2)
                {
                    int right = number == 3 ? 1 : number == 2 ? row : -row;
                    model.Box(middle - side * right * .067f, 1.52f + row * .066f, z + side * .048f,
                        .038f, .096f, .016f, Paint.Ink, .005f);
                }
            }
        }

        internal static Mesh Bench()
        {
            var model = new ModelBuilder();
            for (int slat = 0; slat < 4; slat++)
                model.Box(0, .44f, -.22f + slat * .14f, 1.85f, .09f, .115f, Paint.Rust, .019f);
            for (int slat = 0; slat < 3; slat++)
                model.Box(0, .59f + slat * .11f, -.25f, 1.85f, .083f, .085f, Paint.Peach, .016f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .67f;
                model.RoundedBox(x, .041f, 0, .145f, .082f, .48f, Paint.Boots, .045f);
                model.Limb(new Vector3(x, .058f, -.174f), new Vector3(x, .415f, -.098f), .084f, Paint.Steel);
                model.Limb(new Vector3(x, .058f, .174f), new Vector3(x, .415f, .098f), .084f, Paint.Steel);
                model.RoundedBox(x, .376f, -.01f, .105f, .062f, .53f, Paint.Steel, .025f);
                model.RoundedBox(x, .607f, -.296f, .078f, .47f, .055f, Paint.Steel, .02f);
                model.RoundedBox(x, .542f, .14f, .053f, .18f, .053f, Paint.Steel, .025f);
                model.RoundedBox(x, .642f, -.018f, .087f, .056f, .469f, Paint.Steel, .041f);
            }
            return model.Build("Park bench");
        }

        internal static Mesh StreetLight()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, 1.28f, 0, .19f, 2.56f, .19f, Paint.Steel, .08f);
            model.Profile(Vector3.zero, Paint.Boots, 1f, 12, (0f, .148f, .148f, 0f),
                (.08f, .148f, .148f, 0f), (.13f, .126f, .126f, 0f),
                (.38f, .115f, .115f, 0f), (.425f, .093f, .093f, 0f));
            model.RoundedBox(0, .356f, 0, .243f, .045f, .243f, Paint.Amber, .12f);
            model.Limb(new Vector3(0, 2.21f, 0), new Vector3(0, 2.55f, .34f), .057f, Paint.Boots);
            model.RoundedBox(0, 2.55f, .17f, .38f, .046f, .62f, Paint.Boots, .084f);
            model.RoundedBox(0, 2.64f, .17f, .36f, .20f, .59f, Paint.Ivory, .09f);
            model.RoundedBox(0, 2.755f, .17f, .42f, .09f, .66f, Paint.Steel, .11f);
            return model.Build("Street lamp");
        }

        internal static Mesh MarketStall(int variant, List<Bounds> cover)
        {
            var model = new ModelBuilder();
            Paint fabric = variant == 0 ? Paint.Rust : Paint.Denim;
            var counter = new Vector3(-.9f, .51f, -.58f);
            model.Box(counter.x, counter.y, counter.z, 4.32f, 1.02f, .78f, Paint.Rust, .045f);
            model.Box(counter.x, 1.03f, counter.z, 4.46f, .12f, .93f, Paint.OchreSkin, .04f);
            cover.Add(new Bounds(new Vector3(counter.x, .545f, counter.z), new Vector3(4.46f, 1.09f, .93f)));
            for (int side = -1; side <= 1; side += 2)
            {
                model.Limb(new Vector3(side * 3.35f, 0f, -.99f), new Vector3(side * 3.35f, 2.48f, -.99f), .11f, Paint.Boots);
                cover.Add(new Bounds(new Vector3(side * 3.35f, 1.24f, -.99f), new Vector3(.11f, 2.48f, .11f)));
                model.Limb(new Vector3(side * 3.35f, 0f, .98f), new Vector3(side * (side == variant * 2 - 1 ? 3.1f : 3.35f),
                    side == variant * 2 - 1 ? 1.88f : 2.32f, 1.0f), .11f, Paint.Steel);
            }
            for (int stripe = -4; stripe <= 4; stripe++)
            {
                if (stripe == (variant == 0 ? -4 : 4)) continue;
                model.BrokenSlab(new Vector3(stripe * .76f, 2.38f - Mathf.Abs(stripe) * .035f, .03f),
                    new Vector3(.86f, 2.45f, .045f), new Vector3(79f, 0f, stripe * 1.4f),
                    (stripe & 1) == 0 ? fabric : Paint.Ivory, stripe + 20 + variant * 10);
            }
            for (int crate = 0; crate < 3; crate++)
            {
                float x = -2.44f + crate * .72f;
                model.Box(x, 1.17f, -.58f, .58f, .17f, .50f, Paint.OchreSkin, .028f);
                for (int side = -1; side <= 1; side += 2)
                    model.Box(x, 1.222f, -.58f + side * .248f, .59f, .078f, .028f, Paint.Rust, .009f);
                cover.Add(new Bounds(new Vector3(x, 1.22f, -.58f), new Vector3(.58f, .26f, .50f)));
                for (int fruit = 0; fruit < 4; fruit++)
                    model.Profile(new Vector3(x - .12f + (fruit & 1) * .24f, 1.28f, -.69f + fruit / 2 * .22f),
                        variant == 0 ? Paint.Amber : Paint.GreenSkin, 1f, 10,
                        (-.052f, .064f, .064f, 0f), (.008f, .1f, .1f, 0f),
                        (.055f, .078f, .078f, 0f), (.082f, .029f, .029f, 0f));
            }
            model.Box(2.38f, .19f, .55f, .78f, .36f, .61f, Paint.Rust, .04f, new Vector3(12f, -26f, 7f));
            return model.Build("Harbor market stall");
        }

        internal static Mesh Greenhouse(List<Bounds> cover, out Mesh glazing)
        {
            var model = new ModelBuilder();
            var glass = new ModelBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * 1.38f;
                model.Box(0f, .13f, z, 7.6f, .26f, .25f, Paint.Silver, .02f);
                cover.Add(new Bounds(new Vector3(0f, .13f, z), new Vector3(7.6f, .26f, .25f)));
                model.Box(0f, 2.13f, z, 7.55f, .08f, .07f, Paint.DeepGreen, .01f);
                for (int post = -3; post <= 3; post++)
                {
                    float x = post * 1.22f;
                    model.Limb(new Vector3(x, .20f, z), new Vector3(x, 2.16f, z), .09f, Paint.DeepGreen);
                    cover.Add(new Bounds(new Vector3(x, 1.18f, z), new Vector3(.10f, 1.96f, .10f)));
                    model.Limb(new Vector3(x, 2.16f, z), new Vector3(x, 2.96f, 0f), .08f, Paint.DeepGreen);
                    if (post == 3 || (post + side + 6) % 3 == 0) continue;
                    float bay = x + .61f;
                    glass.Box(bay, 1.20f, z, 1.13f, 1.84f, .025f, Paint.Ivory);
                    cover.Add(new Bounds(new Vector3(bay, 1.20f, z), new Vector3(1.13f, 1.84f, .065f)));
                    glass.Box(bay, 2.55f, z * .5f, 1.14f, .035f, 1.54f, Paint.Ivory,
                        .005f, new Vector3(30f * side, 0f, 0f));
                }
                for (int plant = -2; plant <= 2; plant++)
                {
                    float x = plant * .96f;
                    float inside = z * .70f;
                    model.Box(x, .20f, inside, .51f, .40f, .47f, Paint.Rust, .055f);
                    model.RoundedBox(x, .48f, inside, .65f, .40f, .55f, Paint.Jacket, .24f);
                    model.RoundedBox(x + .13f, .66f, inside, .46f, .40f, .46f, Paint.GreenSkin, .20f);
                }
            }
            model.Box(0f, 2.96f, 0f, 7.57f, .10f, .10f, Paint.DeepGreen, .014f);
            glazing = glass.Build("Greenhouse glazing");
            return model.Build("Open greenhouse frame");
        }

        internal static Mesh PromenadeParasol()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0, 1.21f, 0, .105f, 2.42f, .105f, Paint.Silver, .051f);
            model.RoundedBox(0, 2.42f, 0, .13f, .09f, .13f, Paint.Rust, .063f);
            model.Box(0, .1f, 0, .49f, .20f, .49f, Paint.Steel, .085f);
            model.ParasolCanopy();
            return model.Build("Beach parasol");
        }

        internal static Mesh EarthquakeCrack()
        {
            var model = new ModelBuilder();
            model.BrokenSlab(new Vector3(-.8f, .015f, .05f), new Vector3(3.70f, .54f, .025f),
                new Vector3(90f, -15f, 0f), Paint.Ink, 728);
            model.BrokenSlab(new Vector3(1.35f, .014f, .18f), new Vector3(2.35f, .42f, .022f),
                new Vector3(90f, 17f, 0f), Paint.Ink, 755);
            model.BrokenSlab(new Vector3(-1.75f, .12f, .37f), new Vector3(1.74f, .88f, .21f),
                new Vector3(72f, 9f, -7f), Paint.Boots, 632);
            model.BrokenSlab(new Vector3(.12f, .19f, -.43f), new Vector3(1.46f, .90f, .24f),
                new Vector3(64f, -14f, 10f), Paint.Boots, 688);
            model.BrokenSlab(new Vector3(1.92f, .11f, .32f), new Vector3(1.21f, .75f, .18f),
                new Vector3(76f, 31f, 4f), Paint.Steel, 711);
            return model.Build("Earthquake fissure");
        }

        internal static Mesh RubblePile(int variant)
        {
            var model = new ModelBuilder();
            Paint main = variant % 2 == 0 ? Paint.Steel : Paint.Silver;
            Paint accent = variant % 3 == 0 ? Paint.Rust : Paint.Boots;
            model.BrokenSlab(new Vector3(-.22f, .29f, .13f), new Vector3(1.95f, 1.50f, .26f),
                new Vector3(64f, variant * 23f, -9f), main, 178 + variant);
            model.BrokenSlab(new Vector3(.38f, .36f, -.23f), new Vector3(1.28f, 1.12f, .25f),
                new Vector3(56f, -26f, 17f), accent, 184 + variant);
            model.ScatterRubble(Vector3.zero, new Vector2(1.06f, .83f), 9, 204 + variant, accent);
            // Protruding bent steel rebar rods.
            model.Limb(new Vector3(-.15f, .55f, .10f), new Vector3(-.55f, 1.32f, .38f), .045f, Paint.Rust);
            model.Limb(new Vector3(.18f, .62f, -.08f), new Vector3(.62f, 1.24f, -.44f), .040f, Paint.Boots);
            model.Limb(new Vector3(.02f, .58f, .12f), new Vector3(.24f, 1.40f, .28f), .038f, Paint.Rust);
            return model.Build("Earthquake rubble");
        }

        internal static Mesh WreckedCar(int variant)
        {
            var model = new ModelBuilder();
            Paint body = variant % 3 == 0 ? Paint.Rust : variant % 3 == 1 ? Paint.Navy : Paint.Amber;
            bool van = variant == 1;
            bool overturned = variant == 2;
            model.WreckBody(body, van);
            model.WreckCabin(body, van, overturned);
            model.RoundedBox(0f, .35f, 0f, .96f, .27f, 3.34f, Paint.Boots, .08f);

            model.RoundedBox(-.12f, .45f, 1.84f, 1.30f, .14f, .24f, Paint.Steel, .06f);
            model.RoundedBox(0f, .42f, -1.93f, 1.57f, .14f, .20f, Paint.Boots, .06f);
            model.RoundedBox(-.16f, .56f, 1.88f, .75f, .17f, .07f, Paint.Ink, .026f);
            for (int row = 0; row < 3; row++)
                model.Box(-.16f, .514f + .047f * row, 1.919f, .65f - row * .045f, .017f, .022f, Paint.Steel, .004f);
            model.RoundedBox(0f, .596f, -1.965f, .474f, .152f, .026f, Paint.Boots, .012f);
            model.RoundedBox(0f, .596f, -1.98f, .407f, .114f, .014f, Paint.Bandage, .006f);
            for (int side = -1; side <= 1; side += 2)
            {
                // Leave a snapped mount on the damaged side.
                float mirrorZ = van ? .89f : .64f;
                model.Limb(new Vector3(side * .766f, .856f, mirrorZ),
                    new Vector3(side * .912f, .913f, mirrorZ), .046f, Paint.Boots);
                if (side < 0 || van)
                {
                    model.RoundedBox(side * .946f, .945f, mirrorZ, .192f, .121f, .104f, body, .047f);
                    model.RoundedBox(side * .946f, .945f, mirrorZ - .052f, .151f, .084f, .017f, Paint.Silver, .008f);
                }
                model.RoundedBox(side * .64f, .60f, -1.93f, .29f, .14f, .09f, Paint.Rust, .045f);
                model.RoundedBox(side * .64f, .63f, -1.975f, .215f, .046f, .02f, Paint.Amber, .009f);
                model.RoundedBox(side * .65f, .71f, side < 0 ? 1.86f : 1.76f, .36f, .13f, .11f,
                    side < 0 ? Paint.Ivory : Paint.Ink, .05f);
                model.RoundedBox(side * .88f, .76f, -.21f, .045f, .052f, .17f, Paint.Steel, .020f);
                model.RoundedBox(side * .88f, .76f, -.95f, .045f, .052f, .17f, Paint.Steel, .020f);
                model.WreckWheel(side, -1.25f, missing: false);
                model.WreckWheel(side, 1.25f, missing: overturned && side > 0);
            }

            if (overturned)
            {
                model.RoundedBox(.22f, .19f, -.40f, .24f, .15f, .68f, Paint.Steel, .06f);
                model.Limb(new Vector3(.22f, .19f, -1.80f), new Vector3(.22f, .19f, .95f), .085f, Paint.Steel);
                model.RotateFrom(0, new Vector3(0f, .65f, 0f), Quaternion.Euler(0f, 0f, 148f));
            }
            model.SettleOnGround();
            return model.Build(van ? "Wrecked van" : overturned ? "Overturned car" : "Wrecked sedan");
        }

        internal static Mesh CollapsedBuilding(Vector3 size, int block)
        {
            var model = new ModelBuilder();
            float w = size.x, d = size.z;
            int style = block % 3;
            float side = (block & 1) == 0 ? 1f : -1f;
            float height = style == 2 ? 2.7f : style == 1 ? 4.5f : 5.4f;
            Paint wall = style == 0 ? Paint.Rust : style == 1 ? Paint.Steel : Paint.Peach;
            const float wallThickness = .46f;

            // The floor outline and corners remain readable after the facade has fallen away.
            model.Box(0f, .035f, 0f, w * .93f, .07f, d * .93f, Paint.Steel, .07f);
            model.BrokenWall(new Vector3(0f, 0f, -d * .43f), w * .85f, height * .76f, wallThickness, 0f, wall, block);
            model.BrokenWall(new Vector3(side * w * .42f, 0f, -d * .12f), d * .65f, height, wallThickness, 90f, wall, block + 41);
            if (style != 2)
                model.BrokenWall(new Vector3(-side * w * .40f, 0f, d * .04f), d * .54f, height * .63f,
                    wallThickness, 90f, wall, block + 59);

            // Slabs have separate fractured faces and rest at different angles around the open shell.
            var deck = new Vector3(side * w * .13f, style == 2 ? .72f : 1.33f, -d * .04f);
            model.BrokenSlab(deck, new Vector3(w * .62f, d * .48f, .28f),
                new Vector3(style == 2 ? 83f : 64f, side * 15f, side * 10f), Paint.Silver, block + 13);
            var fallen = new Vector3(-side * w * .16f, .55f, d * .24f);
            model.BrokenSlab(fallen, new Vector3(w * .50f, d * .32f, .22f),
                new Vector3(77f, -side * 21f, -side * 13f), wall, block + 71);
            model.BrokenSlab(new Vector3(side * w * .25f, .46f, d * .42f), new Vector3(w * .26f, 1.7f, .24f),
                new Vector3(57f, side * 22f, -side * 12f), Paint.Steel, block + 31);
            model.ScatterRubble(new Vector3(0f, 0f, d * .23f), new Vector2(w * .45f, d * .29f), 26, block + 23, wall);
            model.ScatterRubble(new Vector3(-side * w * .18f, 0f, -d * .20f), new Vector2(w * .27f, d * .21f), 13, block + 37, wall);

            for (int rod = 0; rod < 5; rod++)
            {
                var root = fallen + new Vector3((rod - 2) * w * .075f, 0f, d * .105f);
                var bend = root + new Vector3(side * .12f, .05f + rod * .04f, .43f);
                model.Limb(root, bend, .032f, Paint.Boots);
                model.Limb(bend, bend + new Vector3(-side * .16f, -.16f, .20f), .028f, Paint.Rust);
            }
            return model.Build("Collapsed building");
        }

        internal static Mesh CollapsedEntrance(int block)
        {
            var model = new ModelBuilder();
            float mirror = (block & 4) == 0 ? -1f : 1f;
            model.BrokenSlab(new Vector3(-mirror * .18f, .87f, .04f), new Vector3(2.05f, 1.90f, .27f),
                new Vector3(-24f, mirror * 12f, mirror * 19f), Paint.Steel, block + 83);
            model.BrokenSlab(new Vector3(mirror * .42f, .35f, .52f), new Vector3(1.45f, 1.35f, .25f),
                new Vector3(64f, -mirror * 25f, mirror * 7f), Paint.Silver, block + 97);
            model.ScatterRubble(new Vector3(0f, 0f, .50f), new Vector2(1.28f, .68f), 13, block + 101, Paint.Rust);
            return model.Build("Collapsed doorway");
        }

        internal static Mesh DepressionDebris(int variant)
        {
            var model = new ModelBuilder();
            model.BrokenSlab(new Vector3(-.66f, .13f, .05f), new Vector3(1.65f, .88f, .22f),
                new Vector3(74f, -9f, 17f), Paint.Boots, variant + 121);
            model.BrokenSlab(new Vector3(.75f, .17f, -.12f), new Vector3(1.3f, .78f, .24f),
                new Vector3(69f, 15f, -13f), Paint.Steel, variant + 137);
            model.ScatterRubble(Vector3.zero, new Vector2(1.48f, .40f), 7, variant + 147, Paint.Boots);
            return model.Build("Broken asphalt edge");
        }

        internal static Mesh RoadIncidentMarkers()
        {
            var model = new ModelBuilder();
            model.Box(0f, .035f, -.55f, .39f, .07f, .39f, Paint.Boots, .025f);
            model.RoundedBox(0f, .15f, -.55f, .27f, .23f, .27f, Paint.Amber, .12f);
            model.RoundedBox(0f, .29f, -.55f, .19f, .10f, .19f, Paint.Ivory, .086f);
            model.RoundedBox(0f, .40f, -.55f, .11f, .15f, .11f, Paint.Amber, .047f);
            model.BrokenSlab(new Vector3(.21f, .16f, .55f), new Vector3(.27f, .37f, .23f),
                new Vector3(50f, -15f, 22f), Paint.Amber, 344);
            model.Box(.19f, .11f, .77f, .35f, .08f, .35f, Paint.Boots, .023f, new Vector3(53f, 0f, 25f));
            return model.Build("Road closure cones");
        }

        internal static Mesh ResortStreetPaving(Vector2 footprint)
        {
            var model = new ModelBuilder();
            float hx = footprint.x * .5f;
            float hz = footprint.y * .5f;
            const float outer = 12.35f;
            const float apronHalf = 2.75f;
            const float border = .40f;
            const float curb = .24f;
            const float walkY = .014f;
            const float apronY = .018f;
            const float curbY = .021f;

            // Perimeter sidewalk flush with the surrounding street curbs, without overlapping the lobby interior floor.
            model.FloorPatch(-outer + curb, -hx, -outer + curb, outer - curb, walkY, Paint.Steel);
            model.FloorPatch(hx, outer - curb, -outer + curb, outer - curb, walkY, Paint.Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                float innerZ = side > 0 ? hz : -outer + curb;
                float outerZ = side > 0 ? outer - curb : -hz;
                model.FloorPatch(-hx, -apronHalf, innerZ, outerZ, walkY, Paint.Steel);
                model.FloorPatch(apronHalf, hx, innerZ, outerZ, walkY, Paint.Steel);

                float apronInner = side > 0 ? hz : -outer;
                float apronOuter = side > 0 ? outer : -hz;
                model.FloorPatch(-apronHalf + border, apronHalf - border, apronInner, apronOuter, apronY, Paint.Bandage);
                model.FloorPatch(-apronHalf, -apronHalf + border, apronInner, apronOuter, apronY, Paint.Denim);
                model.FloorPatch(apronHalf - border, apronHalf, apronInner, apronOuter, apronY, Paint.Denim);

                // Curb strips outside the entry aprons.
                float curbBack = side > 0 ? outer - curb : -outer;
                float curbFront = side > 0 ? outer : -outer + curb;
                model.FloorPatch(-outer, -apronHalf, curbBack, curbFront, curbY, Paint.Denim);
                model.FloorPatch(apronHalf, outer, curbBack, curbFront, curbY, Paint.Denim);
            }
            model.FloorPatch(-outer, -outer + curb, -outer + curb, outer - curb, curbY, Paint.Denim);
            model.FloorPatch(outer - curb, outer, -outer + curb, outer - curb, curbY, Paint.Denim);
            return model.Build("Resort street paving");
        }

        internal static Mesh StreetCrosswalk(float span = 8.4f, float width = 3.2f)
        {
            var model = new ModelBuilder();
            const int stripes = 6;
            const float stripeWidth = .34f;
            float pitch = (width - stripeWidth) / (stripes - 1);
            float start = -width * .5f;
            float halfSpan = span * .5f;
            for (int i = 0; i < stripes; i++)
            {
                float z0 = start + i * pitch;
                model.FloorPatch(-halfSpan, halfSpan, z0, z0 + stripeWidth, .015f, Paint.Silver);
            }
            return model.Build("Street crosswalk");
        }

        internal static Mesh HarborPlazaPaving()
        {
            var model = new ModelBuilder();
            const float half = 8.4f;
            const float border = .36f;
            const float aisle = 1.65f;
            model.FloorPatch(-half + border, half - border, -half + border, -aisle, .014f, Paint.Steel);
            model.FloorPatch(-half + border, half - border, aisle, half - border, .014f, Paint.Steel);
            model.FloorPatch(-half + border, half - border, -aisle, aisle, .017f, Paint.Bandage);
            model.FloorPatch(-half, half, -half, -half + border, .019f, Paint.Denim);
            model.FloorPatch(-half, half, half - border, half, .019f, Paint.Denim);
            model.FloorPatch(-half, -half + border, -half + border, half - border, .019f, Paint.Denim);
            model.FloorPatch(half - border, half, -half + border, half - border, .019f, Paint.Denim);
            return model.Build("Harbor plaza paving");
        }

        internal static Mesh GreenhouseWalkway()
        {
            var model = new ModelBuilder();
            const float half = 7.8f;
            const float path = 1.45f;
            const float border = .28f;
            model.FloorPatch(-half, half, -path, path, .015f, Paint.Bandage);
            model.FloorPatch(-half, half, -path - border, -path, .017f, Paint.Steel);
            model.FloorPatch(-half, half, path, path + border, .017f, Paint.Steel);
            model.FloorPatch(-path * .65f, path * .65f, -half, -path - border, .015f, Paint.Bandage);
            model.FloorPatch(-path * .65f, path * .65f, path + border, half, .015f, Paint.Bandage);
            return model.Build("Greenhouse garden walkway");
        }

        internal static Mesh DistrictLandmarkArch(string title, bool rescue)
        {
            var model = new ModelBuilder();
            Paint accent = rescue ? Paint.DeepGreen : Paint.Navy;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 3.15f;
                model.SoftBox(x, 1.68f, 0f, .32f, 3.36f, .34f, Paint.Steel, .04f);
                model.SoftBox(x, .18f, 0f, .44f, .36f, .44f, accent, .04f);
            }
            model.SoftBox(0f, 3.24f, 0f, 6.72f, .64f, .32f, accent, .045f);
            model.Box(0f, 2.91f, 0f, 6.50f, .04f, .34f, Paint.Amber, .01f);
            float signWidth = rescue ? 3.9f : 4.6f;
            model.HotelSign(title, new Vector3(0f, 3.24f, .175f), 0f, signWidth, .025f, accent);
            model.HotelSign(title, new Vector3(0f, 3.24f, -.175f), 180f, signWidth, .025f, accent);
            return model.Build(rescue ? "Rescue pier arch" : "Harbor market arch");
        }

        internal static Mesh RescueApproachPaving()
        {
            var model = new ModelBuilder();
            const float halfX = 4.6f;
            const float halfZ = 2.8f;
            const float stripe = .38f;
            model.FloorPatch(-halfX, halfX, -halfZ + stripe, halfZ - stripe, .015f, Paint.Bandage);
            model.FloorPatch(-halfX, halfX, -halfZ, -halfZ + stripe, .018f, Paint.DeepGreen);
            model.FloorPatch(-halfX, halfX, halfZ - stripe, halfZ, .018f, Paint.DeepGreen);
            for (int i = -2; i <= 2; i++)
                model.FloorPatch(i * 2.2f - .45f, i * 2.2f + .45f, -.32f, .32f, .019f, Paint.Amber);
            return model.Build("Rescue approach paving");
        }

        internal static Mesh FireFlame()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0f, .36f, 0f, .56f, .78f, .56f, Paint.Rust, .18f);
            model.RoundedBox(.08f, .52f, .05f, .38f, .86f, .38f, Paint.Amber, .14f);
            model.RoundedBox(-.12f, .44f, -.06f, .32f, .68f, .32f, Paint.Amber, .12f);
            return model.Build("Fire flame");
        }

        internal static Mesh SmokePuff()
        {
            var model = new ModelBuilder();
            model.RoundedBox(0f, 0f, 0f, .82f, .64f, .82f, Paint.Ink, .26f);
            model.RoundedBox(.24f, .18f, .14f, .58f, .48f, .58f, Paint.Boots, .20f);
            return model.Build("Smoke puff");
        }

        internal static Mesh RescuePoint()
        {
            var model = new ModelBuilder();
            model.Box(0, .015f, 0, 9f, .03f, 8f, Paint.Navy, .05f);
            model.Box(0, .043f, 0, 4.8f, .037f, .48f, Paint.Ivory, .085f);
            model.Box(0, .043f, 0, .48f, .037f, 4.8f, Paint.Ivory, .085f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 4f;
                model.Box(x, 1.15f, 3.25f, .22f, 2.3f, .26f, Paint.Silver, .06f);
                model.Box(x, 2.32f, 3.25f, .57f, .45f, .58f, Paint.Amber, .09f);
            }
            model.Box(0, 2.63f, 3.25f, 8.6f, .38f, .18f, Paint.Amber, .055f);
            return model.Build("Embassy rescue marker");
        }

        internal static Mesh RescuePier()
        {
            var model = new ModelBuilder();
            model.Box(0, .20f, 0, 21f, .4f, 7f, Paint.Rust, .075f);
            for (int i = -4; i <= 4; i++)
                model.Box(i * 2.25f, .42f, 0, .055f, .05f, 7f, Paint.Boots, .011f);
            model.Box(5.6f, .28f, 6.35f, 10.5f, 1.1f, 3.4f, Paint.Ivory, .27f);
            model.Box(5.6f, .47f, 6.35f, 10.6f, .25f, 3.45f, Paint.Rust, .10f);
            model.Box(6.6f, 1.18f, 6.35f, 3.8f, .87f, 2.35f, Paint.Silver, .19f);
            model.Box(7.6f, 1.32f, 6.35f, 1.7f, .37f, 2.40f, Paint.Navy, .11f);
            return model.Build("Rescue pier and boat");
        }

        internal static Mesh TerrainSlab(float width, float depth, int shoreline = 0)
        {
            var model = new ModelBuilder();
            bool water = shoreline != 0;
            model.Box(0, -.3f, 0, width, .6f, depth, water ? Paint.Denim : Paint.DeepGreen, .05f);
            if (water)
            {
                for (int i = 0; i < 3; i++)
                {
                    float edge = shoreline * (depth * .5f - 1.5f - i * 2.3f);
                    model.Box(0, .01f, edge, width - .2f, .02f, .29f - i * .05f,
                        i == 0 ? Paint.Cyan : Paint.Steel, .045f);
                }
                for (int i = 0; i < 48; i++)
                {
                    float x = ((i * 17 % 53) / 53f - .5f) * (width - 12f);
                    float z = ((i * 31 % 53) / 53f - .5f) * (depth - 4f);
                    model.Box(x, .015f, z, 2f + i % 7, .03f, .13f + (i % 3) * .1f,
                        i % 5 == 0 ? Paint.Cyan : Paint.Steel, .05f);
                }
            }
            return model.Build(water ? "Coastal water" : "Foothills terrain");
        }

        internal static Mesh BorderWall(Vector3 size, bool coast)
        {
            var model = new ModelBuilder();
            model.Box(0, size.y * .5f, 0, size.x, size.y, size.z, coast ? Paint.Steel : Paint.DeepGreen, .09f);
            model.Box(0, size.y, 0, size.x, .23f, size.z + .08f, coast ? Paint.Silver : Paint.Jacket, .08f);
            return model.Build(coast ? "Seawall" : "Rock embankment");
        }

        internal static Mesh Mountain(Vector3 size)
        {
            var model = new ModelBuilder();
            model.Peak(size);
            return model.Build("Coastal ridge");
        }

        internal static Mesh Tunnel()
        {
            var model = new ModelBuilder();
            model.Box(0, .035f, 0, 12f, .07f, 14f, Paint.Steel);
            model.Box(0, 2.7f, 4.2f, 11f, 5.4f, .55f, Paint.Ink);
            model.Box(-6.15f, 2f, 0, 1.45f, 4f, 12f, Paint.Silver, .12f);
            model.Box(6.15f, 2f, 0, 1.45f, 4f, 12f, Paint.Silver, .12f);
            model.Arch();
            for (int i = -2; i <= 2; i++)
                model.Box(i * 2f, 1.1f, 3.85f, 1f, .30f, .20f, Paint.Amber, .04f);
            return model.Build("Mountain tunnel");
        }

    }
}

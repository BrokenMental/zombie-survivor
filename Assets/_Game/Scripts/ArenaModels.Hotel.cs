using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        internal readonly struct HotelOpening
        {
            internal readonly Vector3 LocalPosition;
            internal readonly Vector3 TargetOffset;
            internal readonly float Width;
            internal readonly float Height;
            internal readonly float ClosedYaw;
            internal readonly float OpenSwing;
            internal readonly Vector3 SlideOffset;
            internal readonly bool IsSliding;
            internal readonly bool StartsClosed;
            internal readonly bool IsGlass;
            internal readonly string OpenPrompt;
            internal readonly string ClosePrompt;
            internal readonly ArenaDistrict.RoomLock Lock;

            internal static HotelOpening Hinged(Vector3 hingeLocal, Vector3 targetLocal, float width, float height,
                float closedYaw, float openSwing, bool startsClosed, bool isGlass = false,
                string openPrompt = "문 열기", string closePrompt = "문 닫기", ArenaDistrict.RoomLock roomLock = ArenaDistrict.RoomLock.None) =>
                new HotelOpening(hingeLocal, targetLocal, width, height, closedYaw, openSwing, Vector3.zero,
                    false, startsClosed, isGlass, openPrompt, closePrompt, roomLock);

            internal static HotelOpening Sliding(Vector3 centerLocal, float width, float height, Vector3 slideOffset,
                bool startsClosed = true, string openPrompt = "발코니 창문 열기", string closePrompt = "발코니 창문 닫기",
                ArenaDistrict.RoomLock roomLock = ArenaDistrict.RoomLock.None) =>
                new HotelOpening(centerLocal, centerLocal + Vector3.up * 1.08f, width, height, 0f, 0f, slideOffset,
                    true, startsClosed, true, openPrompt, closePrompt, roomLock);

            private HotelOpening(Vector3 localPosition, Vector3 targetOffset, float width, float height,
                float closedYaw, float openSwing, Vector3 slideOffset, bool isSliding, bool startsClosed, bool isGlass,
                string openPrompt, string closePrompt, ArenaDistrict.RoomLock roomLock)
            {
                LocalPosition = localPosition;
                TargetOffset = targetOffset;
                Width = width;
                Height = height;
                ClosedYaw = closedYaw;
                OpenSwing = openSwing;
                SlideOffset = slideOffset;
                IsSliding = isSliding;
                StartsClosed = startsClosed;
                IsGlass = isGlass;
                OpenPrompt = openPrompt;
                ClosePrompt = closePrompt;
                Lock = roomLock;
            }
        }

        internal static Mesh HotelStorey(Vector2 footprint, int floor, float stairLeft, float stairRight,
            List<Bounds> cover, List<Bounds> panes, List<HotelOpening> openings)
        {
            var model = new ModelBuilder(suiteTexture: true);
            float w = footprint.x, d = footprint.y, hx = w * .5f, hz = d * .5f;
            const float h = HotelStoreyHeight, wall = .31f, inWall = .16f, lobbyDoorWidth = 2.40f;
            const float lobbyLeafHeight = 2.26f, lobbyLintel = lobbyLeafHeight + .04f;
            const float stairLintel = BuildingDoorHeight + .03f, guestLintel = BuildingDoorHeight + .02f;
            float stairWallX = stairLeft - SuiteWallOffset;
            int landingSide = (floor & 1) == 0 ? -1 : 1;
            float stairDoorCenter = landingSide > 0 ? 4.85f : -3.85f;
            Paint stone = floor == 0 ? Paint.Denim : Paint.Ivory;
            AddStoreySlab(model, cover, hx, hz, stairLeft, stairRight, floor, hasUpperFloor: floor < 4);

            // Exterior walls (west/east and south/north)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (hx - wall * .5f);
                float z = side * (hz - wall * .5f);
                if (floor == 0)
                {
                    if (side < 0)
                    {
                        float bayDepth = d / 3f;
                        for (int bay = -1; bay <= 1; bay++)
                            AddWindowBay(model, cover, panes, x, bay * bayDepth, bayDepth, bayDepth - .92f,
                                .62f, 2.48f, h, wall, stone, Paint.Denim, alongX: false);
                    }
                    else
                    {
                        BoxCover(x, h * .5f, 0f, wall, h, d, stone);
                    }
                }
                else if (side > 0)
                    AddStairWall(model, cover, panes, x, d, h, wall, stone, Paint.Denim);
                else
                {
                    float bayDepth = d / 3f;
                    for (int bay = -1; bay <= 1; bay++)
                    {
                        float center = bay * bayDepth;
                        float openingWidth = bayDepth - .86f;
                        AddWindowBay(model, cover, panes, x, center, bayDepth, openingWidth,
                            .85f, 2.47f, h, wall, stone, Paint.Denim, alongX: false);
                    }
                }

                if (floor == 0)
                {
                    float sideWall = (w - lobbyDoorWidth) * .5f;
                    for (int wing = -1; wing <= 1; wing += 2)
                        AddWindowBay(model, cover, panes, z, wing * (lobbyDoorWidth + sideWall) * .5f,
                            sideWall, sideWall - 1.45f, .55f, 2.42f, h, wall, stone, Paint.Denim);
                    BoxCover(0f, (h + lobbyLintel) * .5f, z, lobbyDoorWidth, h - lobbyLintel, wall, Paint.Denim);
                    // Double lobby glass doors (start open for smooth exit, closable with F).
                    float leafWidth = lobbyDoorWidth * .5f;
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(-leafWidth, 0f, z),
                        new Vector3(-leafWidth * .5f, 1.05f, z),
                        leafWidth, lobbyLeafHeight, 0f, side > 0 ? 96f : -96f,
                        startsClosed: false, isGlass: true, openPrompt: "로비 문 열기", closePrompt: "로비 문 닫기"));
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(leafWidth, 0f, z),
                        new Vector3(leafWidth * .5f, 1.05f, z),
                        leafWidth, lobbyLeafHeight, 180f, side > 0 ? -96f : 96f,
                        startsClosed: false, isGlass: true, openPrompt: "로비 문 열기", closePrompt: "로비 문 닫기"));

                    cover.Add(new Bounds(new Vector3(0f, 2.85f, z + side * 1.06f), new Vector3(5.25f, .26f, 2.45f)));
                    cover.Add(new Bounds(new Vector3(0f, 2.79f, z + side * 2.22f), new Vector3(5.21f, .54f, .18f)));
                    model.SoftBox(0f, 2.85f, z + side * 1.06f, 5.25f, .26f, 2.45f, Paint.Navy, .045f);
                    model.SoftBox(0f, 2.79f, z + side * 2.22f, 5.21f, .54f, .18f, Paint.Denim, .032f);
                    model.Box(0f, 2.55f, z + side * 2.32f, 5.02f, .027f, .025f, Paint.Amber, .008f);
                    for (int lamp = -1; lamp <= 1; lamp++)
                        model.SoftBox(lamp * 1.47f, 2.708f, z + side * 1.43f, .22f, .04f, .22f,
                            Paint.Ivory, .09f);
                    for (int wing = -1; wing <= 1; wing += 2)
                    {
                        float pierX = wing * 2.43f;
                        float pierZ = z + side * 1.86f;
                        model.SoftBox(pierX, 1.37f, pierZ, .29f, 2.74f, .34f, Paint.Steel, .045f);
                        model.SoftBox(pierX, .15f, pierZ, .38f, .30f, .42f, Paint.Denim, .04f);
                        cover.Add(new Bounds(new Vector3(pierX, 1.37f, pierZ), new Vector3(.29f, 2.74f, .34f)));
                        cover.Add(new Bounds(new Vector3(pierX, .15f, pierZ), new Vector3(.38f, .30f, .42f)));
                    }
                    model.HotelSign("EXIT", new Vector3(0f, 2.54f, z - side * .19f),
                        side > 0 ? 180f : 0f, .64f, .023f, Paint.DeepGreen);
                }
                else
                {
                    // 4 room-aligned exterior bays on north/south facades:
                    // West bedroom window, West balcony sliding door, East balcony sliding door, East/Foyer/Stair windows.
                    AddWindowBay(model, cover, panes, z, -7.10f, 3.55f, 2.35f, .78f, 2.48f, h, wall, stone, Paint.Denim);
                    AddBalconyBay(z, side, HotelWestBalconyX, 3.55f, slideDir: -1f);
                    AddBalconyBay(z, side, HotelEastBalconyX, 3.55f, slideDir: 1f);
                    AddWindowBay(model, cover, panes, z, 2.7125f, 1.875f, 1.12f, .82f, 2.48f, h, wall, stone, Paint.Denim);
                    AddWindowBay(model, cover, panes, z, 4.4725f, 1.645f, .88f, .88f, 2.44f, h, wall, stone, Paint.Denim);
                    AddWindowBay(model, cover, panes, z, (stairWallX + hx) * .5f, hx - stairWallX, 2.15f,
                        .82f, 2.48f, h, wall, stone, Paint.Denim);
                    foreach (float jamb in new[] { -5.325f, -1.775f, 1.775f, HotelFoyerLeftX, stairWallX })
                        model.Box(jamb, 1.43f, z + side * .167f, .12f, 2.86f, .054f, Paint.Silver, .012f);
                }
                if (floor > 0 || side < 0)
                    for (int split = -1; split <= 1; split += 2)
                        model.Box(x + side * .167f, 1.43f, split * d / 6f, .054f, 2.86f, .12f,
                            floor == 0 ? Paint.Steel : Paint.Silver, .012f);
                // The next balcony deck owns the walking surface at y = h.
                model.Box(0f, h - .135f, z + side * .28f, w + .33f, .21f, .32f, Paint.Navy, .018f);
                model.Box(x + side * .28f, h - .12f, 0f, .32f, .24f, d - .075f, Paint.Navy, .018f);
                for (int end = -1; end <= 1; end += 2)
                    model.Box(side * (hx - .08f), h * .5f - .09f, end * (hz - .08f),
                        .28f, h - .42f, .28f, Paint.Steel, .02f);
            }

            AddStairLandingTrim(model, stairLeft, stairRight, floor);

            // On the north landings, keep the open leaf beyond both stair approaches.
            {
                const float doorHalf = .72f;
                WallZ(stairWallX, -hz + wall, stairDoorCenter - doorHalf, Paint.Peach);
                WallZ(stairWallX, stairDoorCenter + doorHalf, hz - wall, Paint.Peach);
                BoxCover(stairWallX, (h + stairLintel) * .5f, stairDoorCenter, inWall, h - stairLintel, doorHalf * 2f, Paint.Denim);
                model.FloorPatch(stairWallX - .25f, stairWallX + .25f,
                    stairDoorCenter - doorHalf, stairDoorCenter + doorHalf,
                    floor == 0 ? GroundFloorFinishHeight + .012f : .038f, Paint.Amber);
                model.HotelSign("STAIRS", new Vector3(stairWallX - .115f, 2.42f, stairDoorCenter),
                    -90f, .91f, .023f, Paint.DeepGreen);
                model.HotelSign(floor == 0 ? "LOBBY" : $"FLOOR {floor + 1}",
                    new Vector3(stairWallX + .115f, 2.42f, stairDoorCenter), 90f, 1.20f, .023f, Paint.Denim);
                openings.Add(HotelOpening.Hinged(
                    new Vector3(stairWallX, 0f, stairDoorCenter + landingSide * doorHalf),
                    new Vector3(stairWallX, 1.05f, stairDoorCenter),
                    doorHalf * 2f, BuildingDoorHeight, landingSide * 90f, -landingSide * 92f,
                    startsClosed: false, isGlass: false, openPrompt: "계단실 문 열기", closePrompt: "계단실 문 닫기"));
            }

            if (floor == 0)
            {
                BuildLobbyInterior();
            }
            else
            {
                BuildGuestFloorInterior();
            }

            return model.Build($"Seaview Resort floor {floor + 1}");

            void BoxCover(float x, float y, float z, float width, float height, float depth, Paint color)
                => AddBuildingBox(model, cover, new Vector3(x, y, z), new Vector3(width, height, depth), color);

            void WallX(float left, float right, float z, Paint paint)
            {
                if (right - left <= .02f) return;
                BoxCover((left + right) * .5f, h * .5f, z, right - left, h, inWall, paint);
            }

            void WallZ(float x, float back, float front, Paint paint)
            {
                if (front - back <= .02f) return;
                BoxCover(x, h * .5f, (back + front) * .5f, inWall, h, front - back, paint);
            }

            void AddBalconyBay(float z, int side, float center, float bayWidth, float slideDir)
            {
                const float openingWidth = 1.84f;
                const float lintel = 2.32f;
                AddWindowBay(model, cover, panes, z, center, bayWidth, openingWidth,
                    .04f, lintel, h, wall, stone, Paint.Denim, glazed: false);
                // Bottom aluminum sliding track
                model.Box(center, .025f, z, openingWidth, .05f, wall + .02f, Paint.Steel);
                openings.Add(HotelOpening.Sliding(
                    new Vector3(center, .04f, z),
                    openingWidth, lintel - .04f,
                    new Vector3(slideDir * (openingWidth - .35f), 0f, 0f),
                    startsClosed: true, roomLock: floor == 4 && side == 1 && slideDir < 0f
                        ? ArenaDistrict.RoomLock.None : ArenaDistrict.RoomLock.OtherGuest));

                float deckWidth = bayWidth - .26f;
                float deckCenter = side * (hz + HotelBalconyDepth * .5f);
                float railZ = side * (hz + HotelBalconyDepth - .06f);
                BoxCover(center, -.10f, deckCenter, deckWidth, .20f, HotelBalconyDepth, stone);
                // Stop the visible front panel at the two returns. Keep continuous cover.
                const float returnWidth = .12f;
                float clearWidth = deckWidth - 2f * returnWidth;
                model.Box(center, .20f, railZ, clearWidth, .40f, .12f, Paint.Denim);
                cover.Add(new Bounds(new Vector3(center, .20f, railZ), new Vector3(deckWidth, .40f, .12f)));
                model.RoundedBox(center, .364f, railZ, clearWidth, .055f, .15f, Paint.Silver, .024f);
                model.Box(center, -.105f, railZ + side * .06f, deckWidth, .068f, .04f, Paint.Navy, .012f);
                model.SoftBox(center, 1.05f, railZ, deckWidth, .09f, .15f, Paint.Steel, .037f);
                cover.Add(new Bounds(new Vector3(center, 1.05f, railZ), new Vector3(deckWidth, .09f, .15f)));
                for (int post = -3; post <= 3; post++)
                {
                    model.Limb(new Vector3(center + post * .43f, .40f, railZ),
                        new Vector3(center + post * .43f, 1.03f, railZ), .056f, Paint.Steel);
                    cover.Add(new Bounds(new Vector3(center + post * .43f, .715f, railZ), new Vector3(.056f, .63f, .056f)));
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    BoxCover(center + end * (deckWidth - returnWidth) * .5f, .52f, deckCenter,
                        returnWidth, 1.04f, HotelBalconyDepth, Paint.Denim);
                }
                // Small balcony café table & stool in the corner away from the walkway
                float tableX = center - slideDir * (deckWidth * .5f - .56f);
                float tableZ = side * (hz + HotelBalconyDepth * .54f);
                model.Limb(new Vector3(tableX, 0f, tableZ), new Vector3(tableX, .66f, tableZ), .06f, Paint.Steel);
                model.RoundedBox(tableX, .68f, tableZ, .56f, .07f, .56f, Paint.Ivory, .22f);
            }

            void AddElevatorDoors(float x, float z, float facingSign)
            {
                float trimX = x + facingSign * .09f;
                model.Box(trimX, 1.18f, z, .07f, 2.36f, 1.72f, Paint.Denim, .015f);
                model.Box(trimX + facingSign * .02f, 1.12f, z - .38f, .04f, 2.16f, .72f, Paint.Steel, .01f);
                model.Box(trimX + facingSign * .02f, 1.12f, z + .38f, .04f, 2.16f, .72f, Paint.Steel, .01f);
                model.Box(trimX + facingSign * .03f, 2.48f, z, .05f, .20f, .56f, Paint.Ink, .01f);
                model.Box(trimX + facingSign * .04f, 2.48f, z, .04f, .09f, .24f, Paint.Amber);
            }

            void AddBathroomFixtures(float left, float right, float nearZ, float farZ, int side)
            {
                float midX = (left + right) * .5f;
                float midZ = (nearZ + farZ) * .5f;
                float width = right - left;
                float depth = Mathf.Abs(farZ - nearZ);
                // Tiled bathroom floor
                model.Box(midX, .016f, midZ, width - .08f, .024f, depth - .08f, Paint.Silver);
                model.Box(midX, .022f, midZ, width - .26f, .016f, depth - .26f, Paint.Ivory);

                // Toilet against the near wall
                float toiletX = left + .58f;
                float toiletZ = nearZ + side * .44f;
                BoxCover(toiletX, .22f, toiletZ, .44f, .44f, .54f, Paint.Ivory);
                model.RoundedBox(toiletX, .44f, toiletZ + side * .06f, .42f, .08f, .44f, Paint.Ivory, .04f);
                model.Box(toiletX, .62f, toiletZ - side * .20f, .44f, .46f, .20f, Paint.Ivory, .03f);
                model.Box(toiletX + .14f, .86f, toiletZ - side * .20f, .08f, .04f, .06f, Paint.Steel);

                // Bathtub along the west wall
                float tubX = left + .60f;
                float tubZ = farZ - side * .86f;
                BoxCover(tubX, .28f, tubZ, .86f, .56f, 1.44f, Paint.Ivory);
                model.Box(tubX, .50f, tubZ, .66f, .16f, 1.24f, Paint.Silver, .02f);
                model.Box(tubX - .30f, .76f, tubZ - side * .52f, .14f, .10f, .14f, Paint.Steel);

                // Vanity sink + mirror against the far wall
                float sinkX = left + 1.66f;
                float sinkZ = farZ - side * .36f;
                BoxCover(sinkX, .40f, sinkZ, .84f, .80f, .52f, Paint.Rust);
                model.Box(sinkX, .82f, sinkZ, .90f, .08f, .56f, Paint.Ivory, .02f);
                model.Box(sinkX, .86f, sinkZ, .46f, .04f, .34f, Paint.Silver, .02f);
                model.Box(sinkX, .94f, sinkZ + side * .16f, .06f, .16f, .08f, Paint.Steel);
                model.Box(sinkX, 1.54f, farZ - side * .11f, .76f, .78f, .05f, Paint.Silver, .015f);
                model.Box(sinkX, 1.54f, farZ - side * .135f, .64f, .66f, .025f, Paint.Cyan);
            }

            void BuildLobbyInterior()
            {
                const float carpetTop = GroundFloorFinishHeight + .025f;
                AddCarpetRunner(model, 0f, carpetTop, 2.48f, d * .92f, .20f, .08f);
                model.FloorPatch(1.24f, 5.20f, -4.59f, -3.11f, carpetTop, Paint.Denim);

                // Elevator doors on the stairwell wall facing the lobby
                AddElevatorDoors(stairWallX, 0f, -1f);
                model.HotelSign("LIFT", new Vector3(stairWallX - .142f, 2.72f, 0f), -90f,
                    .72f, .021f, Paint.Denim);

                // Reception desk & back office (south-west quadrant)
                float innerWest = -hx + wall;
                float innerSouth = -hz + wall;
                float innerNorth = hz - wall;
                model.SoftBox(-5.65f, .53f, -2.35f, 4.45f, 1.06f, .88f, Paint.Rust, .075f);
                cover.Add(new Bounds(new Vector3(-5.65f, .53f, -2.35f), new Vector3(4.45f, 1.06f, .88f)));
                model.SoftBox(-5.65f, 1.10f, -2.35f, 4.60f, .12f, 1.02f, Paint.OchreSkin, .055f);
                model.HotelSign("RECEPTION", new Vector3(-5.13f, .76f, -1.886f), 0f, 1.81f, .027f, Paint.Navy);
                model.Box(-6.35f, 1.32f, -2.28f, .48f, .34f, .10f, Paint.Ink, .015f);
                model.Box(-4.85f, 1.32f, -2.28f, .48f, .34f, .10f, Paint.Ink, .015f);
                // Side return counter
                BoxCover(-3.55f, .53f, -3.45f, .76f, 1.06f, 1.50f, Paint.Rust);
                model.Box(-3.55f, 1.10f, -3.45f, .86f, .12f, 1.58f, Paint.OchreSkin, .02f);
                // Back-office partition wall behind reception with staff doorway
                WallX(innerWest, -4.15f, -4.65f, Paint.Peach);
                WallX(-2.85f, -2.25f, -4.65f, Paint.Peach);
                WallZ(-2.25f, innerSouth, -4.65f, Paint.Peach);
                BoxCover(-3.50f, (h + 2.16f) * .5f, -4.65f, 1.30f, h - 2.16f, inWall, Paint.Denim);
                // Key rack / hotel board on back wall behind counter
                model.Box(-6.00f, 1.65f, -4.53f, 2.30f, 1.05f, .08f, Paint.Rust, .015f);
                model.Box(-6.00f, 1.65f, -4.48f, 2.08f, .84f, .05f, Paint.Denim, .01f);
                // Back-office desk & filing cabinet
                BoxCover(-6.95f, .40f, -6.55f, 1.65f, .80f, .82f, Paint.Rust);
                BoxCover(-3.20f, .68f, -7.40f, .92f, 1.36f, .64f, Paint.Steel);

                // Waiting lounge (north-west quadrant)
                model.FloorPatch(-7.975f, -3.125f, 2.55f, 6.85f, GroundFloorFinishHeight + .02f, Paint.DeepGreen);
                HotelSeat(-5.55f, 6.20f, 1f);
                HotelSeat(-5.55f, 3.20f, -1f);
                BoxCover(-5.55f, .24f, 4.70f, 1.55f, .48f, .88f, Paint.Rust);
                model.Box(-5.55f, .50f, 4.70f, 1.64f, .08f, .96f, Paint.OchreSkin, .02f);
                // Potted palms in lobby corners
                AddPlanter(-hx + 1.35f, hz - 1.35f);
                AddPlanter(-2.80f, hz - 1.35f);
                // Luggage cart near front entrance
                BoxCover(-2.90f, .18f, 2.15f, 1.10f, .36f, .68f, Paint.Amber);
                model.Limb(new Vector3(-3.36f, .34f, 2.15f), new Vector3(-3.36f, 1.52f, 2.15f), .045f, Paint.Amber);
                model.Limb(new Vector3(-2.44f, .34f, 2.15f), new Vector3(-2.44f, 1.52f, 2.15f), .045f, Paint.Amber);
                model.Limb(new Vector3(-3.36f, 1.52f, 2.15f), new Vector3(-2.44f, 1.52f, 2.15f), .045f, Paint.Amber);

                // Lobby public restroom (north-east quadrant, x: 2.15 .. stairWallX, z: 3.70 .. innerNorth)
                const float restLeft = 2.15f;
                const float restSouth = 3.70f;
                const float restDoorCenter = 3.35f;
                const float restDoorHalf = .48f;
                WallZ(restLeft, restSouth, innerNorth, Paint.Peach);
                WallX(restLeft, restDoorCenter - restDoorHalf, restSouth, Paint.Peach);
                WallX(restDoorCenter + restDoorHalf, stairWallX, restSouth, Paint.Peach);
                BoxCover(restDoorCenter, (h + 2.15f) * .5f, restSouth, restDoorHalf * 2f, h - 2.15f, inWall, Paint.Denim);
                model.HotelSign("WC", new Vector3(restDoorCenter, 2.42f, restSouth - .115f), 180f,
                    .55f, .024f, Paint.Denim);
                openings.Add(HotelOpening.Hinged(
                    new Vector3(restDoorCenter - restDoorHalf, 0f, restSouth),
                    new Vector3(restDoorCenter, 1.05f, restSouth),
                    restDoorHalf * 2f, 2.12f, 0f, -92f,
                    startsClosed: true, isGlass: false, openPrompt: "화장실 문 열기", closePrompt: "화장실 문 닫기"));
                AddBathroomFixtures(restLeft + .08f, stairWallX - .08f, restSouth + .08f, innerNorth, 1);
            }

            void BuildGuestFloorInterior()
            {
                float innerWest = -hx + wall;
                float innerNorth = hz - wall;
                float innerSouth = -hz + wall;

                const float carpetTop = .028f;
                const float corridorCarpetHalfDepth = .79f;
                // Rotate the runner dimensions to follow the corridor along X.
                AddCarpetRunner(model, (-hx + stairWallX) * .5f, carpetTop,
                    hx + stairWallX - .5f, corridorCarpetHalfDepth * 2f, .10f, .08f, alongX: true);
                float foyerCenterX = (HotelFoyerLeftX + stairWallX) * .5f;
                for (int lamp = 0; lamp < 4; lamp++)
                {
                    float lampX = Mathf.Lerp(innerWest + .95f, foyerCenterX - .25f, lamp / 3f);
                    model.Box(lampX, h - .18f, 0f, .44f, .19f, .18f, Paint.Steel, .023f);
                    model.SoftBox(lampX, h - .27f, 0f, .70f, .07f, .30f, Paint.Ivory, .03f);
                }
                float foyerCarpetEnd = Mathf.Abs(stairDoorCenter) + .225f;
                model.FloorPatch(foyerCenterX - .55f, foyerCenterX + .55f,
                    landingSide > 0 ? corridorCarpetHalfDepth : -foyerCarpetEnd,
                    landingSide > 0 ? foyerCarpetEnd : -corridorCarpetHalfDepth, carpetTop, Paint.Denim);

                // Stairwell foyer enclosure walls
                // Close foyer beyond stairwell doorway on the landing side
                WallX(HotelFoyerLeftX, stairWallX, stairDoorCenter + landingSide * .90f, Paint.Peach);
                // Close opposite side of foyer at corridor wall & add elevator doors facing corridor
                WallX(HotelFoyerLeftX, stairWallX, -landingSide * HotelCorridorHalf, Paint.Peach);
                // Elevator doors on the wall closing the non-landing side of the foyer
                float elevZ = -landingSide * (HotelCorridorHalf - .09f);
                model.Box(foyerCenterX, 1.18f, elevZ, 1.06f, 2.36f, .07f, Paint.Denim, .015f);
                model.Box(foyerCenterX - .24f, 1.12f, elevZ + landingSide * .02f, .44f, 2.16f, .04f, Paint.Steel, .01f);
                model.Box(foyerCenterX + .24f, 1.12f, elevZ + landingSide * .02f, .44f, 2.16f, .04f, Paint.Steel, .01f);
                model.Box(foyerCenterX, 2.48f, elevZ + landingSide * .03f, .48f, .18f, .05f, Paint.Ink, .01f);
                model.Box(foyerCenterX, 2.48f, elevZ + landingSide * .04f, .20f, .08f, .04f, Paint.Amber);
                model.HotelSign("LIFT", new Vector3(foyerCenterX, 2.72f, elevZ + landingSide * .10f),
                    landingSide > 0 ? 0f : 180f, .69f, .021f, Paint.Denim);

                // Separate East Rooms from the foyer/utility core along HotelFoyerLeftX
                WallZ(HotelFoyerLeftX, HotelCorridorHalf, innerNorth, Paint.Peach);
                WallZ(HotelFoyerLeftX, innerSouth, -HotelCorridorHalf, Paint.Peach);
                // Separate West Rooms from East Rooms along HotelRoomSplitX
                WallZ(HotelRoomSplitX, HotelCorridorHalf, innerNorth, Paint.Peach);
                WallZ(HotelRoomSplitX, innerSouth, -HotelCorridorHalf, Paint.Peach);

                // Build 4 full enclosed guest rooms per floor (2 north, 2 south)
                for (int side = -1; side <= 1; side += 2)
                {
                    BuildGuestRoom(innerWest, HotelRoomSplitX - .08f, side, isWest: true,
                        isStartingSuite: floor == 4 && side == 1);
                    BuildGuestRoom(HotelRoomSplitX + .08f, HotelFoyerLeftX - .08f, side, isWest: false,
                        isStartingSuite: false);
                }

                void BuildGuestRoom(float left, float right, int side, bool isWest, bool isStartingSuite)
                {
                    float corridorZ = side * HotelCorridorHalf;
                    float outerZ = side > 0 ? innerNorth : innerSouth;
                    float doorHalf = isStartingSuite ? .66f : .54f;
                    float doorCenter = right - 1.00f;

                    // Corridor wall with room entry door
                    WallX(left - .08f, doorCenter - doorHalf, corridorZ, Paint.Peach);
                    WallX(doorCenter + doorHalf, right + .08f, corridorZ, Paint.Peach);
                    AddBaseboard(left - .08f, doorCenter - doorHalf);
                    AddBaseboard(doorCenter + doorHalf, right + .08f);
                    BoxCover(doorCenter, (h + guestLintel) * .5f, corridorZ, doorHalf * 2f, h - guestLintel, inWall, Paint.Denim);
                    int roomNumber = (floor + 1) * 100 + (isWest ? 1 : 3) + (side < 0 ? 1 : 0);
                    model.HotelSign(roomNumber.ToString(), new Vector3(doorCenter, 2.41f, corridorZ - side * .115f),
                        side > 0 ? 180f : 0f, .60f, .023f, Paint.Navy);
                    model.Box(doorCenter, .017f, corridorZ, doorHalf * 2f, .026f, .36f, Paint.Amber);
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(doorCenter - doorHalf, 0f, corridorZ),
                        new Vector3(doorCenter, 1.05f, corridorZ),
                        doorHalf * 2f, BuildingDoorHeight, 0f, isStartingSuite || side < 0 ? 92f : -92f,
                        startsClosed: true, isGlass: false, openPrompt: "객실 문 열기", closePrompt: "객실 문 닫기",
                        roomLock: isStartingSuite ? ArenaDistrict.RoomLock.StartingRoom : ArenaDistrict.RoomLock.OtherGuest));

                    // En-suite bathroom in the inner-west corner of the room
                    float bathWallX = left + 2.40f;
                    float bathOuterZ = side * 3.72f;
                    const float bathDoorHalf = .64f;
                    float bathDoorCenter = side * 2.50f;
                    WallX(left, bathWallX, bathOuterZ, Paint.Peach);
                    float nearWallZ = side * (HotelCorridorHalf + .08f);
                    float dMin = Mathf.Min(bathDoorCenter - bathDoorHalf, bathDoorCenter + bathDoorHalf);
                    float dMax = Mathf.Max(bathDoorCenter - bathDoorHalf, bathDoorCenter + bathDoorHalf);
                    if (side > 0)
                    {
                        WallZ(bathWallX, nearWallZ, dMin, Paint.Peach);
                        WallZ(bathWallX, dMax, bathOuterZ, Paint.Peach);
                    }
                    else
                    {
                        WallZ(bathWallX, bathOuterZ, dMin, Paint.Peach);
                        WallZ(bathWallX, dMax, nearWallZ, Paint.Peach);
                    }
                    BoxCover(bathWallX, (h + 2.12f) * .5f, bathDoorCenter, inWall, h - 2.12f, bathDoorHalf * 2f, Paint.Denim);
                    openings.Add(HotelOpening.Hinged(
                        new Vector3(bathWallX, 0f, bathDoorCenter - bathDoorHalf),
                        new Vector3(bathWallX, 1.05f, bathDoorCenter),
                        bathDoorHalf * 2f, 2.10f, -90f, -90f,
                        startsClosed: true, isGlass: false, openPrompt: "화장실 문 열기", closePrompt: "화장실 문 닫기"));
                    AddBathroomFixtures(left, bathWallX - .08f, nearWallZ, bathOuterZ - side * .08f, side);

                    if (isStartingSuite) return;

                    // Standard guest room bedroom furniture (clear of the balcony sliding window!)
                    float bedX = isWest ? left + 1.50f : right - 1.08f;
                    float bedZ = side * 6.45f;
                    // Bedroom rug
                    model.Box(bedX, .016f, bedZ - side * .45f, 2.60f, .020f, 3.10f,
                        (floor + (isWest ? 0 : 1)) % 2 == 0 ? Paint.Denim : Paint.DeepGreen, .04f);
                    // Bed frame, headboard, mattress, blanket, pillows
                    BoxCover(bedX, .24f, bedZ, 1.62f, .48f, 2.32f, Paint.Rust);
                    BoxCover(bedX, .62f, bedZ + side * 1.12f, 1.66f, .86f, .16f, Paint.Rust);
                    model.Box(bedX, .52f, bedZ, 1.54f, .16f, 2.20f, Paint.Ivory, .06f);
                    model.Box(bedX, .61f, bedZ - side * .28f, 1.50f, .08f, 1.48f,
                        side > 0 ? Paint.Denim : Paint.DeepGreen, .03f);
                    for (int p = -1; p <= 1; p += 2)
                        model.RoundedBox(bedX + p * .38f, .64f, bedZ + side * .72f, .58f, .11f, .38f, Paint.Ivory, .045f);

                    // Nightstand & lamp beside bed
                    float standX = isWest ? bedX + 1.24f : bedX - 1.24f;
                    float standZ = side * 7.12f;
                    BoxCover(standX, .28f, standZ, .56f, .56f, .54f, Paint.Rust);
                    model.Limb(new Vector3(standX, .56f, standZ), new Vector3(standX, .96f, standZ), .045f, Paint.Boots);
                    model.RoundedBox(standX, .98f, standZ, .32f, .24f, .32f, Paint.Ivory, .12f);

                    // Desk / table & wardrobe
                    if (isWest)
                    {
                        BoxCover(right - .46f, .39f, side * 5.45f, .72f, .78f, 1.38f, Paint.Rust);
                        model.Box(right - .46f, .80f, side * 5.45f, .78f, .07f, 1.46f, Paint.OchreSkin, .015f);
                        BoxCover(right - .44f, 1.02f, side * 3.15f, .68f, 2.04f, 1.24f, Paint.Rust);
                    }
                    else
                    {
                        BoxCover(left + 1.18f, .39f, side * 4.24f, 1.38f, .78f, .72f, Paint.Rust);
                        model.Box(left + 1.18f, .80f, side * 4.24f, 1.46f, .07f, .78f, Paint.OchreSkin, .015f);
                        BoxCover(right - .44f, 1.02f, side * 3.35f, .68f, 2.04f, 1.24f, Paint.Rust);
                    }

                    void AddBaseboard(float from, float to) =>
                        model.Box((from + to) * .5f, .16f, corridorZ - side * .093f, to - from, .17f, .03f,
                            Paint.Rust, .009f);
                }
            }

            void AddPlanter(float x, float z)
            {
                var planter = new Vector3(x, .23f, z);
                BoxCover(planter.x, planter.y, planter.z, .79f, .46f, .79f, Paint.Silver);
                model.Limb(planter + Vector3.up * .22f, planter + new Vector3(.18f, 1.30f, -.08f), .084f, Paint.Rust);
                model.RoundedBox(planter.x + .19f, 1.43f, planter.z - .08f, .95f, .68f, .73f, Paint.Jacket, .31f);
                model.RoundedBox(planter.x - .17f, 1.19f, planter.z + .12f, .74f, .65f, .64f, Paint.GreenSkin, .29f);
            }

            void HotelSeat(float x, float z, float backSign)
            {
                model.SoftBox(x, .27f, z, 2.16f, .54f, .91f, Paint.Rust, .09f);
                cover.Add(new Bounds(new Vector3(x, .27f, z), new Vector3(2.16f, .54f, .91f)));
                model.SoftBox(x, .70f, z + backSign * .35f, 2.16f, .64f, .26f, Paint.DeepGreen, .11f);
                cover.Add(new Bounds(new Vector3(x, .70f, z + backSign * .35f), new Vector3(2.16f, .64f, .26f)));
                for (int seat = -1; seat <= 1; seat++)
                    model.SoftBox(x + seat * .65f, .52f, z - backSign * .05f, .63f, .17f, .71f,
                        Paint.DeepGreen, .095f);
            }
        }

        internal static Vector3 FieldDesk(Vector2 size, int floor) => floor switch
        {
            1 => new Vector3(1.76f - size.x * .5f, .92f, 2.49f),
            2 => new Vector3(3.08f - size.x * .5f, .50f, 0f),
            _ => new Vector3(1.8f - size.x * .5f, .79f, 1.8f - size.y * .5f)
        };

        internal static Mesh TowerStorey(Vector2 footprint, int floor, float stairLeft, float stairRight,
            List<Bounds> cover, List<Bounds> panes)
        {
            var model = new ModelBuilder();
            float hx = footprint.x * .5f, hz = footprint.y * .5f;
            const float h = BuildingStoryHeight;
            const float wall = BuildingWallThickness;
            const float door = ShopDoorWidth;
            bool roof = floor == 3;
            AddStoreySlab(model, cover, hx, hz, stairLeft, stairRight, floor, hasUpperFloor: !roof);
            AddStairLandingTrim(model, stairLeft, stairRight, floor);
            if (floor > 0)
            {
                Vector3 p = FieldDesk(footprint, floor);
                float x = p.x, y = p.y, z = p.z;
                Paint accent = floor == 1 ? Paint.Amber : floor == 2 ? Paint.Ivory : Paint.Cyan;
                if (roof)
                {
                    Box(x, .395f, z, .84f, .79f, .65f, Paint.Steel);
                    model.Pipe(p + new Vector3(-.31f,0,0), p + new Vector3(-.31f,1.74f,0), .03f, Paint.Navy);
                    for (int k = 0; k < 3; k++)
                        model.Pipe(p + new Vector3(-.31f,1.28f + k*.19f,-.37f), p + new Vector3(-.31f,1.28f+k*.19f,.37f), .024f, Paint.Silver);
                }
                model.RoundedBox(x,y+.13f,z,.49f,.26f,.39f,Paint.Navy,.04f);
                model.RoundedBox(x,y+.242f,z,.51f,.08f,.41f,accent,.027f);
                model.Box(x,y+.108f,z,.108f,.132f,.404f,accent,.01f);
                for (int side = -1; side <= 1; side += 2)
                    model.RoundedBox(x+side*.17f,y+.186f,z,.046f,.08f,.425f,Paint.Silver,.009f);
                if (floor == 2)
                {
                    model.Box(x,y+.286f,z,.23f,.012f,.075f,Paint.Rust);
                    model.Box(x,y+.287f,z,.075f,.014f,.23f,Paint.Rust);
                }
                else for (int k = -1; k <= 1; k++)
                    model.Box(x+k*.108f,y+.29f,z,.045f,.023f,.22f,Paint.Steel,.006f);
            }
            if (roof)
            {
                // Keep the centers of the roof edges open for rooftop bridges.
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    Box(end * (hx + 1.55f) * .5f, .46f, side * (hz - .08f), hx - 1.55f, .92f, .16f, Paint.Navy);
                    Box(side * (hx - .08f), .46f, end * (hz - .16f + 1.55f) * .5f, .16f, .92f, hz - .16f - 1.55f, Paint.Navy);
                }
                return model.Build("Tower roof");
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (hz - wall * .5f);
                float x = side * (hx - wall * .5f);
                if (floor == 0)
                {
                    if (side > 0)
                        AddStairWall(model, cover, panes, x, footprint.y, h, wall, Paint.Silver, Paint.Navy, true);
                    else AddWindowBay(model, cover, panes, x, 0f, footprint.y, BuildingWindowWidth,
                        BuildingWindowSill, BuildingWindowSill + BuildingWindowHeight, h, wall,
                        Paint.Silver, Paint.Navy, alongX: false, glazed: false);
                    float wing = hx - door * .5f;
                    Box(0f, (h + BuildingDoorHeight) * .5f, z, door, h - BuildingDoorHeight, wall, Paint.Silver);
                    Box(0f, BuildingDoorHeight + .12f, z + side * .37f, door + .42f, .18f, .78f, Paint.Navy);
                    for (int end = -1; end <= 1; end += 2)
                        AddWindowBay(model, cover, panes, z, end * (hx + door * .5f) * .5f, wing, wing - .85f,
                            .63f, 2.36f, h, wall, Paint.Silver, Paint.Navy);
                }
                else
                {
                    float frontBay = footprint.x / 4f, sideBay = footprint.y / 3f;
                    for (int bay = 0; bay < 4; bay++)
                        AddWindowBay(model, cover, panes, z, (bay - 1.5f) * frontBay, frontBay, frontBay - .66f,
                            .77f, 2.42f, h, wall, Paint.Silver, Paint.Navy);
                    if (side > 0)
                        AddStairWall(model, cover, panes, x, footprint.y, h, wall, Paint.Silver, Paint.Navy);
                    else
                    {
                        for (int bay = -1; bay <= 1; bay++)
                            AddWindowBay(model, cover, panes, x, bay * sideBay, sideBay, sideBay - .71f,
                                .77f, 2.42f, h, wall, Paint.Silver, Paint.Navy, alongX: false);
                    }
                }
                model.Box(0f, h - .07f, z, footprint.x, .14f, wall + .10f, Paint.Navy);
                model.Box(x, h - .07f, 0f, wall + .10f, .14f, footprint.y - 2f * wall - .10f, Paint.Navy);
            }

            if (floor == 0)
            {
                Box(-hx + 2.35f, .51f, -2.1f, 2.66f, 1.02f, .78f, Paint.Rust);
                model.Box(-hx + 2.35f, 1.03f, -2.1f, 2.76f, .12f, .88f, Paint.Ivory);
                float carpetHalfDepth = footprint.y * .5f - .20f;
                model.FloorPatch(-.74f, .74f, -carpetHalfDepth, carpetHalfDepth,
                    GroundFloorFinishHeight + .025f, Paint.Denim);
            }
            else if (floor == 1)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(-hx + 2.25f, .40f, side * 2.51f, 1.86f, .80f, .88f, Paint.Rust);
                    model.Box(-hx + 2.25f, .86f, side * 2.51f, 1.96f, .12f, 1.01f, Paint.Ivory);
                    model.Box(-hx + 2.54f, 1.13f, side * 2.66f, .49f, .41f, .10f, Paint.Ink, .022f);
                }
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(-hx + 1.60f, .29f, side * 2.52f, 1.00f, .58f, 2.16f, Paint.Denim);
                    Box(-hx + 1.19f, .68f, side * 2.52f, .18f, .74f, 2.16f, Paint.Navy);
                }
                Box(-hx + 3.08f, .25f, 0f, 1.20f, .50f, .88f, Paint.Rust);
            }
            return model.Build("Tower floor");

            void Box(float x, float y, float z, float width, float height, float depth, Paint color) =>
                AddBuildingBox(model, cover, new Vector3(x, y, z), new Vector3(width, height, depth), color);
        }

        private static void AddBuildingBox(ModelBuilder model, List<Bounds> cover, Vector3 center, Vector3 size, Paint paint)
        {
            model.Box(center.x, center.y, center.z, size.x, size.y, size.z, paint);
            cover.Add(new Bounds(center, size));
        }

        private static void AddStoreySlab(ModelBuilder model, List<Bounds> cover, float hx, float hz,
            float stairLeft, float stairRight, int floor, bool hasUpperFloor)
        {
            if (floor == 0)
            {
                // City terrain is continuous beneath the building. Give the floor finish its own height.
                Slab(-hx, hx, -hz, hz, GroundFloorFinishHeight);
                return;
            }
            Slab(-hx, stairLeft, -hz, hz);
            Slab(stairRight, hx, -hz, hz);
            Slab(stairLeft, stairRight, -hz, -HotelStairOpening);
            Slab(stairLeft, stairRight, HotelStairOpening, hz);
            AddBuildingBox(model, cover, new Vector3(stairLeft - .04f, .56f, 0f),
                new Vector3(.10f, 1.12f, HotelStairOpening * 2f), Paint.Denim);
            AddBuildingBox(model, cover, new Vector3(stairRight + .04f, .56f, 0f),
                new Vector3(.10f, 1.12f, HotelStairOpening * 2f), Paint.Denim);
            float landingSide = (floor & 1) == 0 ? -1f : 1f;
            float shaftWidth = stairRight - stairLeft;
            Rail((stairLeft + stairRight) * .5f, -landingSide * HotelStairOpening, shaftWidth);
            if (!hasUpperFloor)
            {
                float unusedLane = landingSide < 0f ? stairLeft + shaftWidth * .25f : stairRight - shaftWidth * .25f;
                Rail(unusedLane, landingSide * HotelStairOpening, shaftWidth * .5f);
            }

            void Slab(float left, float right, float back, float front, float top = 0f)
            {
                // Recess only the outer fascia behind the facade, never the edge of the stairwell.
                const float inset = .025f;
                if (left == -hx) left += inset;
                if (right == hx) right -= inset;
                if (back == -hz) back += inset;
                if (front == hz) front -= inset;
                AddBuildingBox(model, cover, new Vector3((left + right) * .5f, (top - .20f) * .5f, (back + front) * .5f),
                    new Vector3(right - left, top + .20f, front - back), Paint.Silver);
            }

            void Rail(float x, float z, float width) =>
                AddBuildingBox(model, cover, new Vector3(x, .56f, z), new Vector3(width, 1.12f, .10f), Paint.Denim);
        }

        private static void AddStairWall(ModelBuilder model, List<Bounds> cover, List<Bounds> panes,
            float x, float depth, float height, float thickness, Paint wall, Paint frame, bool ground = false)
        {
            // Leave the flight solid. Only the flat landings get windows.
            float half = depth * .5f;
            float clear = StairWallHalf;
            float bay = half - clear;
            float end = ground ? half : clear;
            AddBuildingBox(model, cover, new Vector3(x, height * .5f, (end - clear) * .5f),
                new Vector3(thickness, height, end + clear), wall);
            if (ground)
            {
                AddWindowBay(model, cover, panes, x, TowerWindowZ(depth), bay, BuildingWindowWidth,
                    BuildingWindowSill, BuildingWindowSill + BuildingWindowHeight, height, thickness,
                    wall, frame, alongX: false, glazed: false);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
                AddWindowBay(model, cover, panes, x, side * (half + clear) * .5f, bay, bay - .95f,
                    .85f, 2.42f, height, thickness, wall, frame, alongX: false);
        }

        private static void AddWindowBay(ModelBuilder model, List<Bounds> cover, List<Bounds> panes,
            float wallPosition, float center, float bayWidth, float openingWidth, float sill, float lintel,
            float height, float thickness, Paint wall, Paint frame, bool alongX = true, bool glazed = true)
        {
            float pier = (bayWidth - openingWidth) * .5f;
            Section(center - (openingWidth + pier) * .5f, 0f, height, pier, wall);
            Section(center + (openingWidth + pier) * .5f, 0f, height, pier, wall);
            if (sill > 0f) Section(center, 0f, sill, openingWidth, wall);
            Section(center, lintel, height, openingWidth, wall);
            if (!glazed) return;
            Section(center, sill, sill + .075f, openingWidth, frame);
            Section(center, lintel - .075f, lintel, openingWidth, frame);
            panes.Add(new Bounds(Point(center, (sill + lintel) * .5f),
                Size(openingWidth, lintel - sill - .15f, .065f)));

            Vector3 Point(float u, float y) => alongX ? new Vector3(u, y, wallPosition) : new Vector3(wallPosition, y, u);
            Vector3 Size(float w, float h, float d) => alongX ? new Vector3(w, h, d) : new Vector3(d, h, w);
            void Section(float u, float bottom, float top, float width, Paint paint) =>
                AddBuildingBox(model, cover, Point(u, (bottom + top) * .5f), Size(width, top - bottom, thickness), paint);
        }

        private static void AddStairLandingTrim(ModelBuilder model, float stairLeft, float stairRight, int floor)
        {
            int side = (floor & 1) == 0 ? -1 : 1;
            float z = side * (HotelStairOpening + .63f);
            float top = floor == 0 ? GroundFloorFinishHeight + .015f : .042f;
            model.FloorPatch(stairLeft, stairRight, z - .42f, z + .42f, top, Paint.Denim);
            model.FloorPatch(stairLeft - 1.5f, stairLeft, z - .105f, z + .105f, top, Paint.Amber);
        }

        private static void AddCarpetRunner(ModelBuilder model, float centerX, float y, float width, float depth,
            float margin, float stripe, bool alongX = false)
        {
            float halfRun = (alongX ? width : depth) * .5f;
            float halfWidth = (alongX ? depth : width) * .5f;
            float inset = halfWidth - margin;
            float inner = inset - stripe;
            // The border, stripes and center meet along their edges on one plane.
            Patch(-halfWidth, -inset, Paint.Denim);
            Patch(-inset, -inner, Paint.Amber);
            Patch(-inner, inner, Paint.Denim);
            Patch(inner, inset, Paint.Amber);
            Patch(inset, halfWidth, Paint.Denim);

            void Patch(float min, float max, Paint paint)
            {
                if (alongX) model.FloorPatch(centerX - halfRun, centerX + halfRun, min, max, y, paint);
                else model.FloorPatch(centerX + min, centerX + max, -halfRun, halfRun, y, paint);
            }
        }

        internal static Mesh BuildingGlazing()
        {
            var model = new ModelBuilder();
            model.Box(0f, 0f, 0f, 1f, 1f, 1f, Paint.Cyan);
            return model.Build("Building glazing");
        }

        internal static Mesh HotelRoof(Vector2 footprint, List<Bounds> cover)
        {
            var model = new ModelBuilder(suiteTexture: true);
            float w = footprint.x, d = footprint.y;
            model.SoftBox(0f, .04f, 0f, w + .75f, .29f, d + .75f, Paint.Navy, .075f);
            cover.Add(new Bounds(Vector3.up * .04f, new Vector3(w + .75f, .29f, d + .75f)));
            model.Box(0f, .27f, 0f, w + .28f, .17f, d + .28f, Paint.Ivory, .08f);
            for (int side = -1; side <= 1; side += 2)
            {
                AddBuildingBox(model, cover, new Vector3(0f, .51f, side * (d * .5f - .13f)),
                    new Vector3(w, .32f, .20f), Paint.Denim);
                AddBuildingBox(model, cover, new Vector3(side * (w * .5f - .10f), .51f, 0f),
                    new Vector3(.20f, .32f, d - .46f), Paint.Denim);
            }
            float coreX = -w * .20f, coreZ = -d * .14f;
            model.SoftBox(coreX, .77f, coreZ, w * .32f, .84f, d * .27f, Paint.Steel, .07f);
            model.SoftBox(coreX, 1.21f, coreZ, w * .35f, .14f, d * .30f, Paint.Navy, .05f);
            float ventZ = coreZ + d * .135f + .027f;
            for (int grille = -1; grille <= 1; grille += 2)
            {
                float ventX = coreX + grille * .86f;
                model.Box(ventX, .78f, ventZ, 1.32f, .58f, .06f, Paint.Navy, .023f);
                for (int louver = -2; louver <= 2; louver++)
                    model.Box(ventX, .78f + louver * .085f, ventZ + .037f, 1.18f, .043f, .025f, Paint.Silver, .008f);
            }
            return model.Build("Starting house roof");
        }

        internal static Mesh HotelPoolTerrace()
        {
            var model = new ModelBuilder();
            model.Box(0f, .065f, 1.15f, 6.15f, .13f, 1.26f, Paint.Silver, .08f);
            model.Box(0f, .065f, -1.59f, 6.15f, .13f, .38f, Paint.Silver, .075f);
            model.Box(0f, .105f, -.29f, 4.47f, .045f, 2.04f, Paint.Denim, .12f);
            model.Box(.08f, .13f, -.34f, 4.16f, .017f, 1.80f, Paint.Cyan, .075f);
            for (int side = -1; side <= 1; side += 2)
            {
                model.Box(side * 2.70f, .065f, -.44f, .75f, .13f, 1.92f, Paint.Silver, .005f);
                model.Box(side * 2.33f, .16f, -.29f, .22f, .15f, 2.23f, Paint.Ivory, .042f);
                model.Box(0f, .16f, -.29f + side * 1.10f, 4.66f, .15f, .24f, Paint.Ivory, .04f);
                model.Box(side * 1.83f, .38f, 1.17f, .59f, .19f, .83f, Paint.Ivory, .04f, new Vector3(0f, side * 11f, 0f));
                model.Box(side * 1.83f, .51f, 1.43f, .59f, .18f, .40f, Paint.Ivory, .041f, new Vector3(27f, 0f, 0f));
                for (int stripe = -1; stripe <= 1; stripe++)
                    model.Box(side * 1.83f + stripe * .14f, .49f, 1.11f, .056f, .027f, .44f, Paint.Denim, .008f);
            }
            for (int rail = -1; rail <= 1; rail += 2)
            {
                float x = rail * .21f;
                model.Limb(new Vector3(x, .13f, -1.23f), new Vector3(x, .54f, -1.35f), .047f, Paint.Steel);
                model.Limb(new Vector3(x, .54f, -1.35f), new Vector3(x, .46f, -1.58f), .047f, Paint.Steel);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 root = new Vector3(side * 2.68f, .14f, .96f);
                Vector3 bend = root + new Vector3(side * .12f, 1.46f, -.04f);
                Vector3 top = root + new Vector3(side * .33f, 2.83f, .10f);
                model.RoundedBox(root.x, .30f, root.z, .64f, .36f, .64f, Paint.Rust, .18f);
                model.Limb(root, bend, .19f, Paint.Rust);
                model.Limb(bend, top, .14f, Paint.OchreSkin);
                for (int branch = 0; branch < 6; branch++)
                {
                    float angle = branch * Mathf.PI / 3f;
                    var spread = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    Vector3 crown = top + spread * .68f + Vector3.up * .16f;
                    model.Limb(top, crown, .26f, Paint.Jacket);
                    model.Limb(crown, crown + spread * .63f - Vector3.up * .28f, .15f, Paint.GreenSkin);
                }
            }
            return model.Build("Resort pool terrace");
        }

        internal static Mesh StoreyStairs(float height)
        {
            var model = new ModelBuilder();
            const int steps = StoreySteps;
            float halfRun = HotelStairOpening;
            float tread = 2f * halfRun / steps;
            float rise = height / steps;
            // Recess the connectors below the landings and end the last tread at the slab edge.
            model.Box(0f, -.12f, -HotelStairOpening - .06f, 1.42f, .20f, .28f, Paint.Silver, .006f);
            model.Box(0f, height - .12f, HotelStairOpening + .07f, 1.42f, .20f, .26f, Paint.Silver, .006f);
            for (int step = 0; step < steps; step++)
            {
                float y = (step + 1) * rise;
                float back = -halfRun + step * tread;
                float front = -halfRun + (step + 1) * tread;
                float z = (back + front) * .5f;
                float thickness = rise + .22f;
                model.RoundedBox(0f, y - thickness * .5f, z, 1.40f, thickness, front - back, Paint.Silver, .022f);
                model.Box(0f, y + .006f, z - tread * .35f, 1.30f, .013f, .053f, Paint.Amber);
            }
            foreach (float side in new[] { -.68f, .68f })
            {
                model.Pipe(new Vector3(side, .91f, -HotelStairOpening),
                    new Vector3(side, height + .91f, HotelStairOpening), .037f, Paint.Denim);
                for (int post = 0; post <= 4; post++)
                {
                    float t = post / 4f;
                    Vector3 foot = new Vector3(side, height * t, Mathf.Lerp(-HotelStairOpening, HotelStairOpening, t));
                    model.Pipe(foot, foot + Vector3.up * .91f, .034f, Paint.Steel);
                }
            }
            return model.Build("Resort stair flight");
        }

        internal static Mesh HotelRoom(Vector2 halfSize, List<Bounds> cover)
        {
            var model = new ModelBuilder(suiteTexture: true);
            const int boardCount = 18;
            float left = -halfSize.x + .31f, right = HotelRoomSplitX - .08f;
            float near = HotelCorridorHalf + .08f, far = halfSize.y - .31f;
            float boardWidth = (right - left) / boardCount;
            model.Box((left + right) * .5f, .002f, (near + far) * .5f, right - left, .004f, far - near, Paint.Rust);
            for (int board = 0; board < boardCount; board++)
            {
                float boardLeft = left + board * boardWidth + .004f;
                float boardRight = boardLeft + boardWidth - .008f;
                float z = near;
                for (float joint = near + 1f + (board % 4) * .37f; z < far; joint += 2.15f)
                {
                    float end = Mathf.Min(joint, far);
                    if (end - z > .008f) model.FloorBoard(boardLeft, boardRight, z, end - .005f, .006f, (board & 1) != 0);
                    z = end;
                }
            }
            // Bedroom rug under the starting suite bed and entryway runner
            model.SoftBox(-5.35f, .018f, 5.75f, 4.50f, .018f, 3.85f, Paint.Denim, .12f, .008f);
            model.SoftBox(-4.20f, .018f, 2.50f, 3.20f, .018f, 1.55f, Paint.DeepGreen, .10f, .008f);
            // Curtains framing the north bedroom window (x = -7.10, z = +8.06)
            const float curtainZ = 8.04f;
            for (int fold = 0; fold < 3; fold++)
            {
                float width = .20f + (fold % 2) * .04f;
                float inset = (fold % 2) * .06f;
                for (int end = -1; end <= 1; end += 2)
                    model.SoftBox(-7.10f + end * (1.22f + fold * .13f), 1.62f, curtainZ - inset,
                        width, 1.85f, .18f, fold % 2 == 0 ? Paint.Bandage : Paint.Ivory, .075f, .043f);
            }
            model.Limb(new Vector3(-8.45f, 2.56f, curtainZ), new Vector3(-5.75f, 2.56f, curtainZ), .055f, Paint.Boots);

            // Nightstand + table lamp on the west side of the bed (bed is at -5.65, 6.20)
            Furniture(new Vector3(-7.32f, .36f, 6.95f), new Vector3(.76f, .72f, .74f), Paint.Rust);
            model.SoftBox(-7.32f, .75f, 6.95f, .84f, .09f, .80f, Paint.OchreSkin, .045f, .024f);
            if (VisualTrial.DistrictDetail)
            {
                // Keep the original footprint and top height under the fallen lamp.
                model.SoftBox(-7.32f, .36f, 6.577f, .672f, .592f, .021f, Paint.Boots, .023f);
                if (VisualTrial.Wear)
                {
                    // An incomplete cup ring on the clear front corner of the top.
                    var stain = new Vector3(-7.09f, .797f, 6.69f);
                    for (int i = 0; i < 17; i++)
                    {
                        if (i == 4 || i == 12) continue;
                        float a = i * 18f * Mathf.Deg2Rad;
                        model.FloorScratch(stain + new Vector3(.063f * Mathf.Cos(a), 0, .064f * Mathf.Sin(a)),
                            .021f * Mathf.Cos(a), -.0105f * Mathf.Sin(a), .005f, Paint.Rust);
                    }
                }
                for (int drawer = 0; drawer < 2; drawer++)
                {
                    float y = .222f + drawer * .278f;
                    model.SoftBox(-7.32f, y, 6.553f, .634f, .257f, .048f, Paint.OchreSkin, .022f);
                    model.SoftBox(-7.32f, y, 6.532f, .545f, .167f, .024f, Paint.Rust, .014f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = -7.32f + .096f * side;
                        model.Pipe(new Vector3(x, y, 6.522f), new Vector3(x, y, 6.48f), .015f, Paint.Steel);
                    }
                    model.Pipe(new Vector3(-7.436f, y, 6.48f), new Vector3(-7.204f, y, 6.48f), .013f, Paint.Silver);
                    if (VisualTrial.Wear)
                    {
                        float x = drawer == 0 ? -7.55f : -7.27f;
                        model.Streak(new Vector3(x, y - .026f, 6.518f),
                            new Vector3(x + .103f, y - .044f, 6.518f), .006f, .001f, -1, Paint.OchreSkin);
                    }
                }
            }
            AddQuakeAftermath(model);

            // Traveler luggage rack & suitcase near west bedroom wall
            Furniture(new Vector3(-7.95f, .24f, 5.75f), new Vector3(.66f, .48f, 1.18f), Paint.Boots);
            model.Box(-7.95f, .64f, 5.75f, .48f, .34f, .86f, Paint.Denim, .065f, new Vector3(0f, 8f, 0f));
            model.Box(-7.70f, .65f, 5.75f, .07f, .08f, .30f, Paint.Silver, .012f);

            // Keep the frame, glass and print together on the remaining hook.
            int picture = model.VertexCount;
            model.Box(-4.85f, 1.98f, 1.33f, .96f, .62f, .05f, Paint.Ivory, .02f);
            model.Box(-4.85f, 1.96f, 1.36f, .82f, .48f, .025f, Paint.Cyan, .015f);
            model.Box(-4.85f, 1.827f, 1.375f, .82f, .214f, .008f, Paint.Navy, .002f);
            model.Pipe(new Vector3(-4.64f, 2.03f, 1.37f), new Vector3(-4.64f, 2.03f, 1.38f), .074f, Paint.Amber);
            model.Box(-5.01f, 1.906f, 1.387f, .26f, .041f, .011f, Paint.Rust);
            model.Box(-5.03f, 2.026f, 1.38f, .012f, .225f, .008f, Paint.Ink, .002f);
            model.Box(-4.64f, 1.874f, 1.384f, .13f, .012f, .008f, Paint.Amber, .002f);
            model.Box(-4.67f, 1.831f, 1.384f, .16f, .012f, .008f, Paint.Amber, .002f);
            model.RotateFrom(picture, new Vector3(-4.85f, 2.28f, 1.33f), Quaternion.Euler(0f, 0f, -13f));
            return model.Build("Seafront hotel guest room");

            void Furniture(Vector3 center, Vector3 size, Paint paint)
            {
                model.SoftBox(center.x, center.y, center.z, size.x, size.y, size.z, paint, .065f);
                cover.Add(new Bounds(center, size));
            }
        }

        private static void AddQuakeAftermath(ModelBuilder model)
        {
            // The quake occurs during blackout. Bake the settled props into the room mesh,
            // leaving the doorway, foot collisions and pickup targets unchanged.
            int lamp = model.VertexCount;
            model.Profile(Vector3.zero, Paint.Boots, 1f, 24,
                (0f, .13f, .13f, 0f), (.012f, .14f, .14f, 0f), (.032f, .136f, .136f, 0f),
                (.052f, .08f, .08f, 0f), (.059f, .036f, .036f, 0f));
            model.Pipe(Vector3.up * .05f, Vector3.up * .40f, .024f, Paint.Steel);
            model.Pipe(Vector3.up * .085f, Vector3.up * .105f, .028f, Paint.Amber);
            model.Profile(Vector3.zero, Paint.Ivory, 1f, 28,
                (.34f, .21f, .21f, 0f), (.354f, .21f, .21f, 0f),
                (.602f, .151f, .151f, 0f), (.615f, .15f, .15f, 0f));
            model.Pipe(Vector3.up * .341f, Vector3.up * .355f, .212f, Paint.OchreSkin);
            model.Pipe(Vector3.up * .605f, Vector3.up * .616f, .152f, Paint.OchreSkin);
            model.Pipe(Vector3.up * .616f, Vector3.up * .617f, .139f, Paint.Boots);
            model.PlaceFrom(lamp, new Vector3(-7.53f, .931f, 6.67f), Quaternion.Euler(0f, -60f, -78f), 1f);

            // A sideways enamel mug, with its handle tilted up from the rug.
            int mug = model.VertexCount;
            model.Profile(Vector3.zero, Paint.Ivory, 1f, 24,
                (0f, .071f, .071f, 0f), (.012f, .084f, .084f, 0f),
                (.172f, .087f, .087f, 0f), (.18f, .086f, .086f, 0f));
            model.Pipe(Vector3.up * .153f, Vector3.up * .172f, .088f, Paint.Navy);
            model.Pipe(Vector3.up * .18f, Vector3.up * .181f, .076f, Paint.Ink);
            Vector3 previous = new(-.079f, .035f, 0f);
            for (int i = 1; i <= 10; i++)
            {
                float angle = i * Mathf.PI / 10f;
                Vector3 next = new(-.079f - .065f * Mathf.Sin(angle), .092f - .057f * Mathf.Cos(angle), 0f);
                Vector3 overlap = (next - previous).normalized * .003f;
                model.Pipe(previous - overlap, next + overlap, .013f, Paint.Ivory);
                previous = next;
            }
            model.PlaceFrom(mug, new Vector3(-3.52f, .115f, 6.76f), Quaternion.Euler(0f, 34f, -90f), 1f);

            // Two trails of holiday postcards. Respect the different wood and rug heights.
            Card(-3.48f, 6.38f, -28f, true);
            Card(-2.89f, 6.43f, 19f, false);
            Card(-3.91f, 7.06f, 37f, true);
            Card(-4.38f, 7.34f, -16f, false);
            Card(-3.74f, 4.62f, 14f, false);
            Card(-4.02f, 4.28f, -33f, true);
            Card(-3.47f, 4.10f, 31f, true);

            void Card(float x, float z, float yaw, bool photo)
            {
                int first = model.VertexCount;
                model.Box(0f, .002f, 0f, .276f, .004f, .183f, Paint.Ivory, .004f);
                if (photo)
                {
                    model.Box(0f, .005f, .008f, .25f, .002f, .143f, Paint.Cyan);
                    model.Box(0f, .007f, -.032f, .25f, .002f, .062f, Paint.Navy);
                    model.Pipe(new Vector3(.062f, .006f, .038f), new Vector3(.062f, .008f, .038f), .024f, Paint.Amber);
                }
                else
                {
                    model.Box(.09f, .005f, .048f, .049f, .002f, .054f, Paint.Rust);
                    for (int line = 0; line < 3; line++)
                        model.Box(-.038f, .005f, .026f - .028f * line, .13f, .002f, .008f, Paint.Steel, .001f);
                }
                float floor = x > -3.10f ? .005f : .028f;
                model.PlaceFrom(first, new Vector3(x, floor, z), Quaternion.Euler(0f, yaw, 0f), 1f);
            }
        }

        internal static Mesh SuiteWardrobe()
        {
            var model = new ModelBuilder(suiteTexture: true);
            // Fit the suite closet against the partition and close the gap to the ceiling.
            const float top = 2.08f;
            model.Box(.06f, (HotelStoreyHeight + top) * .5f, 0f, .82f, HotelStoreyHeight - top, 1.48f, Paint.Peach);
            model.SoftBox(-.402f, top + .044f, 0f, .136f, .088f, 1.47f, Paint.Rust, .012f);
            model.Box(.40f, 1.04f, 0f, .116f, 2.08f, 1.30f, Paint.Rust);
            // Recess the two tracks between the jambs. Stop the trim outside the moving leaf.
            foreach (int sign in new[] { -1, 1 })
            {
                model.Box(-.39f, 1.04f, sign * .724f, .18f, 2.08f, .030f, Paint.Rust);
                model.Box(-.48f, 1.04f, sign * .697f, .018f, 2.074f, .05f, Paint.Rust);
                model.Box(-.39f, 1.04f + sign * 1.022f, 0f, .174f, .036f, 1.42f, Paint.Rust);
                model.Box(-.476f, 1.04f + sign * .997f, 0f, .012f, .026f, 1.42f, Paint.Boots);
            }
            // Seat the back and shelves inside the side panels. Shared exterior
            // planes flicker between the two wood finishes as the viewpoint changes.
            model.SoftBox(.313f, 1.04f, 0f, .10f, 2.044f, 1.316f, Paint.Rust, .018f);
            for (int side = -1; side <= 1; side += 2)
                model.SoftBox(.023f, 1.04f, side * .69f, .694f, 2.08f, .10f, Paint.Rust, .028f);
            foreach (float height in new[] { .072f, .48f, 1.63f, 2.008f })
                model.SoftBox(-.018f, height, 0f, .594f, .12f, 1.308f, Paint.OchreSkin, .022f);
            model.Limb(new Vector3(.10f, 1.46f, -.65f), new Vector3(.10f, 1.46f, .65f), .03f, Paint.Silver);
            var hook = new Vector3(.10f, 1.41f, .31f);
            model.Pipe(new Vector3(.10f, 1.46f, .31f), hook, .008f, Paint.Silver);
            for (int side = -1; side <= 1; side += 2)
                model.Pipe(hook, new Vector3(.11f, 1.34f, .31f + side * .14f), .012f, Paint.OchreSkin);
            model.SoftBox(.11f, 1.01f, .31f, .17f, .72f, .36f, Paint.Denim, .075f, .05f);
            model.SoftBox(0f, .58f, -.36f, .41f, .08f, .35f, Paint.Bandage, .055f, .029f);
            return model.Build("501 wardrobe carcass");
        }

        internal static Mesh SuiteWardrobeDoor(bool sliding)
        {
            var model = new ModelBuilder(suiteTexture: true);
            float z = sliding ? 1.035f : .345f;
            // Extend only the fixed leaf at the meeting stile. The front leaf still
            // clears both end stops after its full slide.
            model.SoftBox(0f, 1.04f, z + (sliding ? 0f : .065f), .07f, 2f,
                sliding ? .72f : .85f, Paint.Rust, .013f);
            if (!sliding)
                model.Box(-.054f, 1.04f, .808f, .042f, 1.99f, .031f, Paint.Boots);
            if (VisualTrial.DistrictDetail)
            {
                model.SoftBox(-.04f, 1.04f, z, .018f, 1.822f, .559f, Paint.Boots, .008f);
                model.SoftBox(-.051f, 1.04f, z, .027f, 1.782f, .518f, Paint.OchreSkin, .013f);
                model.SoftBox(-.065f, 1.04f, z, .023f, 1.622f, .392f, Paint.Rust, .011f);
                for (int side = -1; side <= 1; side += 2)
                    model.Pipe(new Vector3(-.064f, .17f, z + side * .229f),
                        new Vector3(-.064f, 1.91f, z + side * .229f), .01f, Paint.OchreSkin);
                if (sliding)
                {
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float y = 1.09f + end * .097f;
                        model.Pipe(new Vector3(-.057f, y, 1.23f), new Vector3(-.109f, y, 1.23f), .022f, Paint.Steel);
                    }
                    model.SoftBox(-.108f, 1.09f, 1.23f, .027f, .239f, .032f, Paint.Amber, .012f);
                }
                if (VisualTrial.Wear)
                {
                    // Short nail marks behind the handle and longer luggage scuffs at ankle height.
                    int marks = model.VertexCount;
                    if (sliding)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float y = 1.03f + .029f * i;
                            model.Streak(new Vector3(1.16f - .011f * i, y, .0785f),
                                new Vector3(1.10f - .017f * i, y - .016f, .0785f), .004f, .001f, 1, Paint.OchreSkin);
                        }
                    }
                    else
                    {
                        model.Streak(new Vector3(.31f, .32f, .0785f), new Vector3(.54f, .278f, .0785f),
                            .012f, .002f, 1, Paint.Boots);
                        model.Streak(new Vector3(.34f, .295f, .0785f), new Vector3(.465f, .268f, .0785f),
                            .006f, .001f, 1, Paint.OchreSkin);
                    }
                    model.RotateFrom(marks, Vector3.zero, Quaternion.Euler(0, -90, 0));
                }
            }
            else
            {
                model.SoftBox(-.040f, 1.04f, z, .025f, 1.85f, .556f, Paint.OchreSkin, .035f, .036f);
                if (sliding) model.SoftBox(-.086f, 1.09f, 1.23f, .07f, .23f, .045f, Paint.Amber, .014f, .015f);
            }
            return model.Build(sliding ? "501 wardrobe door" : "501 wardrobe fixed panel");
        }

        internal static Mesh HotelEntryPlaque()
        {
            var model = new ModelBuilder();
            model.HotelSign("SEAVIEW RESORT", Vector3.zero, 0f, 4.02f, .042f, Paint.Navy);
            return model.Build("Seafront hotel entrance plaque");
        }

        internal static Mesh Chair()
        {
            var model = new ModelBuilder(suiteTexture: true);
            model.SoftBox(0f, .472f, 0f, .57f, .09f, .58f, Paint.Rust, .071f, .024f);
            model.SoftBox(0f, .52f, .012f, .535f, .073f, .549f, Paint.Denim, .090f, .031f);
            model.SoftBox(0f, .879f, -.25f, .55f, .36f, .09f, Paint.Rust, .061f, .055f);
            model.SoftBox(0f, .875f, -.194f, .475f, .284f, .071f, Paint.Denim, .056f, .05f);
            for (int x = -1; x <= 1; x += 2)
            {
                model.Limb(new Vector3(x * .245f, .024f, .242f), new Vector3(x * .205f, .465f, .196f), .073f, Paint.Rust);
                model.Limb(new Vector3(x * .244f, .024f, -.256f), new Vector3(x * .217f, 1.035f, -.254f), .073f, Paint.Rust);
            }
            return model.Build("House chair");
        }

    }
}

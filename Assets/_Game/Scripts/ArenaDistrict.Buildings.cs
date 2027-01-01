using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private void PlaceBuilding(Vector3 position, Vector3 size, int block, string suffix)
        {
            if (activeTheme == Theme.SeasidePromenade && block == StartingHouseBlock)
            {
                PlaceHotel(position, new Vector2(size.x * 1.29f, size.z * 1.16f), block);
                return;
            }
            if (block % 2 == 1 || block == 2 || block == 10)
            {
                Mesh ruinMesh = ArenaModels.CollapsedBuilding(size, block);
                var ruin = PlaceBuildingDebris(ruinMesh, position, $"Collapsed building {block + 1}{suffix}");
                mapStructures.Add(new Bounds(position + ruinMesh.bounds.center, ruinMesh.bounds.size));
                AddFireEffect(ruin.transform, new Vector3(.2f, 1.35f, .35f), 1.45f, block * 1.1f, withLight: block % 3 == 0);
                if (block % 3 == 1)
                    AddFireEffect(ruin.transform, new Vector3(-size.x * .22f, 1.65f, -size.z * .18f), 1.15f, block * 2.3f, withLight: false);
                return;
            }
            size.y = ArenaModels.BuildingStoryHeight * (block % 3 == 0 ? 3 : 2);
            int damagedSide = ((block / BlocksPerSide + block / 2) & 1) == 0 ? 1 : -1;
            int jammedSide = block % 4 == 2 ? damagedSide : 0;
            mapStructures.Add(new Bounds(position, size));
            mapRoofs.Add(new Bounds(position, size));
            bool walkableTower = block % 3 == 0 && suffix.Length == 0;
            bool exteriorStairs = !walkableTower && block % 4 == 0;
            Transform roof = null;
            if (walkableTower)
            {
                roof = PlaceTower(position, new Vector2(size.x, size.z), block);
            }
            else
            {
                buildingCover.Clear();
                float? stairLanding = exteriorStairs ? -damagedSide * (size.z * .5f - 1.7f) : null;
                var mesh = ArenaModels.Building(size, block, buildingCover, damagedSide, out var fracture, out var plan, stairLanding);
                districtMeshes.Add(mesh);
                var building = Place(districtRoot, mesh, position, name: "Building " + (block + 1) + suffix);
                AddBoxCover(building, buildingCover);
                if (VisualTrial.Breeze && block==22)
                    windSurfaces.Add(new WindSurface(mesh,2,size.z*.5f));
                if (block == 22)
                {
                    workshop = building.GetComponent<MeshFilter>();
                    workshopShell = mesh;
                    workshopFloor = KeepDistrict(plan);
                    workshopInterior = new Bounds(position + Vector3.up * 2,
                        new Vector3(size.x - .36f, 4f, size.z - .36f));
                    ServiceButton = position + new Vector3(ArenaModels.ServiceX, 1.24f,
                        size.z * .5f - ArenaModels.BuildingWallThickness - .48f);
                    var box = Place(building.transform, KeepDistrict(ArenaModels.SearchableContainerBase(true, tools: true)),
                        position + new Vector3(-5.84f, .046f, 2.84f),
                        new Vector3(1.06f, .52f, .64f), name: "Workshop supplies");
                    var lid = Place(box.transform, chestLid, box.transform.TransformPoint(ArenaModels.ContainerLidHinge(true)),
                        name: "Workshop lid");
                    AddSupplyContainer(box, lid.transform, false, "비상 공구함 열기", new Vector3(0, .72f, .04f),
                        KeepDistrict(ArenaModels.RepairKit()), InventoryItem.RepairKit);
                    var shelf = new Vector3(1.15f - size.x * .5f, 1.095f, 1.36f - size.z * .18f);
                    PlaceLooseSupply(building.transform, position + shelf,
                        activeTheme == Theme.BotanicalGarden ? InventoryItem.Snack : InventoryItem.Water);
                }
                if (block is 4 or 22)
                {
                    var reward = position + new Vector3(size.x * .5f - 1.15f, 1.095f, size.z * .18f - 1.36f);
                    PlaceLooseSupply(building.transform, reward, InventoryItem.TraumaKit);
                    if (block == 4)
                        Place(building.transform, bed, position + new Vector3(2.7f, 0, -3.15f),
                            new Vector3(2.1f, .8f, 3.25f), "Residence bed", suiteMaterials);
                }
                // Limit the proxy to full-sized shops beyond combat range.
                if (size.x > 12f) AddDetailLevel(building, KeepDistrict(ArenaModels.DistantShop(size, block)), .10f);
                if (fracture != null)
                {
                    var debris = PlaceBuildingDebris(fracture, position, $"Fractured facade - Building {block + 1}{suffix}");
                    if (block == 22) workshopDebris = debris.GetComponent<Renderer>();
                }
                PlaceBuildingSwitch(position, size, block, false);
                if (stairLanding.HasValue) PlaceExteriorStairs(position, size, block, stairLanding.Value);
                else PlaceVerticalAccess(position, size, block, damagedSide);
            }
            PlaceBuildingWindows(position, size, block, walkableTower, exteriorStairs);
            PlaceBuildingDoors(position, size, block, jammedSide);
            PlaceBuildingMovableProps(position, size, block, suffix);
            multiStoryRoofs.Add((position, size, roof));
            for (int side = -1; side <= 1; side += 2)
            {
                if (side == jammedSide) continue;
                Vector3 center = position + new Vector3(0, 1f, side * size.z * .20f);
                Vector3 exit = position + new Vector3(0, 1f, side * (size.z * .5f + 1.65f));
                Vector3 doorApproach = position + new Vector3(0, 1f, side * (size.z * .5f - 2.1f));
                shelters.Add(new Shelter(center, exit, true, doorApproach));
            }
        }

        private void PlaceHotel(Vector3 position, Vector2 footprint, int block)
        {
            const float levelHeight = ArenaModels.HotelStoreyHeight;
            float fullHeight = HotelFloors * levelHeight;
            float stairLeft = footprint.x * .5f - ArenaModels.StairShaftInset;
            float stairRight = footprint.x * .5f - .48f;
            startingHousePosition = position;
            startingHouseInterior = new Bounds(position + Vector3.up * (fullHeight * .5f),
                new Vector3(footprint.x, fullHeight, footprint.y));
            mapStructures.Add(startingHouseInterior);
            mapRoofs.Add(startingHouseInterior);
            suiteStart = StartPosition = position + new Vector3(-4.00f, (HotelFloors - 1) * levelHeight + 1f, 6.20f);
            var steps = ArenaModels.StoreyStairs(levelHeight);
            districtMeshes.Add(steps);
            var panes = new List<Bounds>();
            var openings = new List<ArenaModels.HotelOpening>();
            var doorMeshes = new Dictionary<(int kind, int wCm, int hCm), Mesh>();
            for (int floor = 0; floor < HotelFloors; floor++)
            {
                Vector3 origin = position + Vector3.up * (floor * levelHeight);
                buildingCover.Clear();
                panes.Clear();
                openings.Clear();
                var storey = ArenaModels.HotelStorey(footprint, floor, stairLeft, stairRight, buildingCover, panes, openings);
                districtMeshes.Add(storey);
                var hotelFloor = Place(districtRoot, storey, origin, name: $"Seaview Resort - Floor {floor + 1}",
                    material: suiteMaterials);
                AddBoxCover(hotelFloor, buildingCover);
                PlaceGlazing(hotelFloor.transform, panes);
                PlaceHotelOpenings(hotelFloor.transform, origin, floor + 1, openings, doorMeshes);
                hotelFloors.Add(hotelFloor.transform);
                arrivals.Add(origin + new Vector3(0, 1.04f, 0));
                var lightSwitch = floor == 0
                    ? new Pose(origin + new Vector3(-footprint.x * .5f + .37f, 1.24f, -.85f), Quaternion.LookRotation(Vector3.right))
                    : new Pose(origin + new Vector3(-5.20f, 1.24f, -ArenaModels.HotelCorridorHalf + .09f), Quaternion.identity);
                PlaceBuildingSwitch(origin, new Vector3(footprint.x, levelHeight, footprint.y), block, true, hotelFloor.transform,
                    fixedSwitch: lightSwitch);
                if (floor < HotelFloors - 1)
                    PlaceStoreyStairs(hotelFloor.transform, steps, stairLeft, stairRight, floor, levelHeight);
            }

            float elevFoyerX = (ArenaModels.HotelFoyerLeftX + stairLeft - .10f) * .5f;
            Vector3 HotelElevatorPoint(int f) => f == 0
                ? position + new Vector3(stairLeft - .85f, 1.025f, 0f)
                : position + new Vector3(elevFoyerX, f * levelHeight + 1.025f,
                    (f % 2 == 0 ? 1f : -1f) * (ArenaModels.HotelCorridorHalf - .76f));
            Vector3 HotelElevatorButton(int floor, bool up)
            {
                Transform parent = hotelFloors[floor];
                float side = up ? 1f : -1f;
                if (floor == 0)
                    return PlaceEquipmentButton(parent, parent.position + new Vector3(stairLeft - .20f, 1.25f, .99f),
                        Vector3.left, "Hotel elevator up button");
                float landingSide = floor % 2 == 0 ? -1f : 1f;
                return PlaceEquipmentButton(parent, parent.position + new Vector3(elevFoyerX + side * .62f, 1.25f,
                        -landingSide * (ArenaModels.HotelCorridorHalf - .16f)), Vector3.forward * landingSide,
                    up ? "Hotel elevator up button" : "Hotel elevator down button");
            }
            for (int floor = 0; floor < HotelFloors - 1; floor++)
                verticalAccesses.Add(new VerticalAccess(VerticalAccessKind.Elevator,
                    HotelElevatorPoint(floor), HotelElevatorPoint(floor + 1), floor + 1,
                    bottomControl: HotelElevatorButton(floor, true), topControl: HotelElevatorButton(floor + 1, false)));

            buildingCover.Clear();
            var roof = ArenaModels.HotelRoof(footprint, buildingCover);
            districtMeshes.Add(roof);
            var roofObject = Place(districtRoot, roof, position + Vector3.up * fullHeight, material: suiteMaterials);
            AddBoxCover(roofObject, buildingCover);
            hotelFloors.Add(roofObject.transform);

            var pool = ArenaModels.HotelPoolTerrace();
            districtMeshes.Add(pool);
            var terrace = Place(hotelFloors[0], pool, position + new Vector3(-5.80f, 0f, -footprint.y * .5f - 1.98f),
                new Vector3(6.15f, .48f, 3.56f));

            mapMeshes.Add((terrace.transform, pool, MapMaterial.Pool));
            var paving = ArenaModels.ResortStreetPaving(footprint);
            districtMeshes.Add(paving);
            Place(districtRoot, paving, position, name: "Resort street paving");

            var crosswalk = ArenaModels.StreetCrosswalk();
            districtMeshes.Add(crosswalk);
            (float x, float z, float yaw)[] crossings =
            {
                (position.x - bounds.center.x, 0f, 90f),
                (position.x - bounds.center.x, StreetSpacing, 90f),
                (6.4f, 0f, 90f),
                (0f, 6.4f, 0f),
                (0f, 21.8f, 0f),
                (StreetSpacing, position.z - bounds.center.z, 0f)
            };
            for (int i = 0; i < crossings.Length; i++)
            {
                var mark = PlaceCrosswalk(districtRoot, crosswalk, At(crossings[i].x, 0f, crossings[i].z),
                    name: $"Resort street crosswalk {i + 1}");
                mapMeshes.Add((mark.transform, crosswalk, MapMaterial.Marking));
                mark.transform.rotation = Quaternion.Euler(0f, crossings[i].yaw, 0f);
            }
        }

        private void PlaceHotelOpenings(Transform floorTransform, Vector3 floorOrigin, int floorNumber,
            List<ArenaModels.HotelOpening> openings, Dictionary<(int kind, int wCm, int hCm), Mesh> cache)
        {
            Mesh Cached(int kind, float width, float height, System.Func<Mesh> build)
            {
                var key = (kind, Mathf.RoundToInt(width * 100f), Mathf.RoundToInt(height * 100f));
                if (!cache.TryGetValue(key, out var mesh))
                {
                    mesh = build();
                    districtMeshes.Add(mesh);
                    cache[key] = mesh;
                }
                return mesh;
            }

            for (int i = 0; i < openings.Count; i++)
            {
                var op = openings[i];
                Vector3 worldTarget = floorOrigin + op.TargetOffset;
                if (op.IsSliding)
                {
                    var frameMesh = Cached(2, op.Width, op.Height, () => ArenaModels.SlidingBalconyFrame(op.Width, op.Height));
                    var glassMesh = Cached(3, op.Width, op.Height, () => ArenaModels.SlidingBalconyGlass(op.Width, op.Height));
                    var panel = Place(floorTransform, frameMesh, floorOrigin + op.LocalPosition,
                        name: $"Hotel F{floorNumber} Balcony Window {i + 1}");
                    // Mirror the entire stile so the grip always trails the sliding panel.
                    if (op.SlideOffset.x < 0f) panel.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    panel.layer = coverLayer;
                    var blocker = panel.AddComponent<BoxCollider>();
                    blocker.center = new Vector3(0f, op.Height * .5f, 0f);
                    blocker.size = new Vector3(op.Width, op.Height, .14f);
                    var glass = Place(panel.transform, glassMesh, panel.transform.position, name: "Balcony glass");
                    glass.transform.localRotation = Quaternion.identity;
                    SetGlazingMaterial(glass);
                    buildingDoors.Add(new BuildingDoor(this, worldTarget, panel.transform, blocker,
                        op.LocalPosition, op.LocalPosition + op.SlideOffset, op.StartsClosed,
                        op.OpenPrompt, op.ClosePrompt, op.Lock));
                }
                else
                {
                    Mesh frameMesh = op.IsGlass
                        ? Cached(1, op.Width, op.Height, () => ArenaModels.LobbyGlassDoorFrame(op.Width, op.Height))
                        : Cached(0, op.Width, op.Height, () => ArenaModels.BuildingDoor(op.Width, op.Height));
                    var doorObj = Place(floorTransform, frameMesh, floorOrigin + op.LocalPosition,
                        name: $"Hotel F{floorNumber} Door {i + 1}");
                    doorObj.layer = coverLayer;
                    var blocker = doorObj.AddComponent<BoxCollider>();
                    blocker.center = new Vector3(op.Width * .5f, op.Height * .5f, 0f);
                    blocker.size = new Vector3(op.Width, op.Height, .14f);
                    if (op.IsGlass)
                    {
                        var glassMesh = Cached(4, op.Width, op.Height, () => ArenaModels.LobbyGlassDoorPane(op.Width, op.Height));
                        var pane = Place(doorObj.transform, glassMesh, doorObj.transform.position, name: "Lobby door glass");
                        SetGlazingMaterial(pane);
                    }
                    Quaternion closed = Quaternion.Euler(0f, op.ClosedYaw, 0f);
                    Quaternion open = Quaternion.Euler(0f, op.ClosedYaw + op.OpenSwing, 0f);
                    var door = new BuildingDoor(this, worldTarget, doorObj.transform, blocker, closed, open,
                        isJammed: false, startsClosed: op.StartsClosed, openPrompt: op.OpenPrompt, closePrompt: op.ClosePrompt,
                        roomLock: op.Lock, glassDoor: op.IsGlass);
                    buildingDoors.Add(door);
                    if (op.Lock == RoomLock.StartingRoom) startingRoomDoor = door;
                }
            }
        }

        internal Vector3 ServiceButton { get; private set; }
        internal void CloseStartingRoomAfterExit(Vector3 playerPosition) => startingRoomDoor?.CloseAfterExit(playerPosition);
        internal BuildingDoor SuiteDoor => startingRoomDoor;

        internal readonly List<(Vector3 point, int floor, int stairs)> FieldSites = new();

        private Transform PlaceTower(Vector3 position, Vector2 footprint, int block)
        {
            const int occupiedFloors = 3;
            int stairs = verticalAccesses.Count;
            const float height = ArenaModels.BuildingStoryHeight;
            float stairLeft = footprint.x * .5f - ArenaModels.StairShaftInset, stairRight = footprint.x * .5f - .48f;
            var floors = new List<Transform>(occupiedFloors + 1);
            var panes = new List<Bounds>();
            var steps = ArenaModels.StoreyStairs(height);
            districtMeshes.Add(steps);
            for (int floor = 0; floor <= occupiedFloors; floor++)
            {
                Vector3 origin = position + Vector3.up * (floor * height);
                buildingCover.Clear();
                panes.Clear();
                var mesh = ArenaModels.TowerStorey(footprint, floor, stairLeft, stairRight, buildingCover, panes);
                districtMeshes.Add(mesh);
                string level = floor == occupiedFloors ? "Roof" : $"Floor {floor + 1}";
                var storey = Place(districtRoot, mesh, origin, name: $"Tower {block + 1} - {level}");
                AddBoxCover(storey, buildingCover);
                PlaceGlazing(storey.transform, panes);
                floors.Add(storey.transform);
                if (floor > 0)
                    FieldSites.Add((origin + ArenaModels.FieldDesk(footprint, floor), floor, stairs));
                if (floor == occupiedFloors) break;
                float switchX = floor == 0 ? ArenaModels.ShopDoorWidth * .5f + .19f : 0f;
                var wallSwitch = new Pose(origin + new Vector3(switchX, 1.24f,
                    -footprint.y * .5f + ArenaModels.BuildingWallThickness + .01f), Quaternion.identity);
                PlaceBuildingSwitch(origin, new Vector3(footprint.x, height, footprint.y), block, false,
                    storey.transform, startsLit: true, fixedSwitch: wallSwitch);
                PlaceStoreyStairs(storey.transform, steps, stairLeft, stairRight, floor, height,
                    leadsToRoof: floor == occupiedFloors - 1);
            }
            float interiorHeight = occupiedFloors * height;
            var interior = new Bounds(position + Vector3.up * (interiorHeight * .5f),
                new Vector3(footprint.x, interiorHeight, footprint.y));
            towerCutaways.Add(new StoreyCutaway(interior, floors));
            return floors[occupiedFloors];
        }

        private void PlaceStoreyStairs(Transform storey, Mesh steps, float stairLeft, float stairRight,
            int floor, float height, bool leadsToRoof = false)
        {
            float direction = (floor & 1) == 0 ? 1f : -1f;
            float lane = direction > 0f ? stairLeft + .75f : stairRight - .75f;
            Vector3 origin = storey.position + Vector3.right * lane;
            var flight = Place(storey, steps, origin, name: $"Stairs from floor {floor + 1}");
            flight.transform.rotation = Quaternion.Euler(0f, direction > 0f ? 0f : 180f, 0f);
            flight.layer = coverLayer;
            flight.AddComponent<MeshCollider>().sharedMesh = steps;
            const float entrance = ArenaModels.HotelStairOpening + .56f;
            const float standingClearance = 1.025f;
            var bottom = origin + new Vector3(0f, standingClearance, -direction * entrance);
            var top = origin + new Vector3(0f, height + standingClearance, direction * entrance);
            verticalAccesses.Add(new VerticalAccess(VerticalAccessKind.Stairs, bottom, top, floor + 1, leadsToRoof));
        }

        private void PlaceGlazing(Transform storey, List<Bounds> panes)
        {
            foreach (Bounds pane in panes)
            {
                Vector3 center = storey.position + pane.center;
                bool alongX = pane.size.x > pane.size.z;
                float width = alongX ? pane.size.x : pane.size.z;
                Vector3 normal = alongX ? Vector3.forward * Mathf.Sign(pane.center.z)
                    : Vector3.right * Mathf.Sign(pane.center.x);
                var glazing = Place(storey, storeyGlass, center, Vector3.one);
                glazing.transform.localScale = pane.size;
                glazing.GetComponent<BoxCollider>().center = Vector3.zero;
                SetGlazingMaterial(glazing);
                var fragments = Place(storey, brokenWindowGlass, center, name: "Glass shards in window frame");
                SetShardSurface(fragments);
                fragments.transform.rotation = Quaternion.LookRotation(normal);
                fragments.transform.localScale = new Vector3(width / ArenaModels.BuildingWindowWidth,
                    pane.size.y / ArenaModels.BuildingWindowHeight, 1f);
                Vector3 stand = new Vector3(center.x, storey.position.y + 1f, center.z);
                buildingWindows.Add(new BuildingWindow(center, stand + normal * 1.05f, stand - normal * 1.05f,
                    false, false, glazing, fragments, width, pane.size.y));
            }
        }

        private void SetGlazingMaterial(GameObject item)
        {
            if (greenhouseGlassMaterial == null && (VisualTrial.Stage >= 2 || VisualTrial.StreetLighting))
                greenhouseGlassMaterial = new Material(Resources.Load<Shader>("Glazing"));
            if (greenhouseGlassMaterial == null)
                greenhouseGlassMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "Building glass",
                    color = new Color(.49f, .78f, .76f, .36f)
                };
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = greenhouseGlassMaterial;
            renderer.receiveShadows = false;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private GameObject PlaceBuildingDebris(Mesh mesh, Vector3 position, string name)
        {
            districtMeshes.Add(mesh);
            var debris = Place(districtRoot, mesh, position, name: name);
            mapMeshes.Add((debris.transform, mesh, MapMaterial.Debris));
            debris.layer = coverLayer;
            debris.AddComponent<MeshCollider>().sharedMesh = mesh;
            return debris;
        }

        private void AddBoxCover(GameObject item, List<Bounds> cover)
        {
            item.layer = coverLayer;
            foreach (var part in cover)
            {
                var box = item.AddComponent<BoxCollider>();
                box.center = part.center;
                box.size = part.size;
            }
        }

        private void PlaceVerticalAccess(Vector3 position, Vector3 size, int block, int damagedSide)
        {
            var kind = (VerticalAccessKind)(block % 4);
            float sideSign = (block & 1) == 0 ? 1f : -1f;
            float wallX = size.x * .5f;
            float run = Mathf.Min(5.2f, size.y * .68f);
            float baseZ = -run * .5f;
            Vector2 ladderGap = kind == VerticalAccessKind.Ladder && block % 8 == 6
                ? ArenaModels.BrokenLadderGap(size.y) : Vector2.zero;
            Mesh accessMesh = kind switch
            {
                VerticalAccessKind.Escalator => ArenaModels.Escalator(size.y),
                VerticalAccessKind.Ladder => ArenaModels.Ladder(size.y, ladderGap),
                _ => ArenaModels.ElevatorShaft(size.y)
            };
            districtMeshes.Add(accessMesh);

            Vector3 anchor;
            Vector3 bottomPoint;
            Vector3 topPoint;
            Quaternion rotation = Quaternion.identity;
            if (kind == VerticalAccessKind.Ladder)
            {
                // Use the solid wall beyond the last window, away from the damaged end and bridge.
                float ladderZ = -damagedSide * (size.z * .5f - 1.4f);
                anchor = position + new Vector3(sideSign * (wallX + .18f), 0f, ladderZ);
                rotation = Quaternion.LookRotation(Vector3.right * sideSign);
                bottomPoint = position + new Vector3(sideSign * (wallX + .72f), 1.025f, ladderZ);
                topPoint = position + new Vector3(sideSign * (wallX - 1.1f), size.y + 1.025f, ladderZ);
            }
            else if (kind == VerticalAccessKind.Elevator)
            {
                anchor = position + new Vector3(sideSign * (wallX + .90f), 0f, 0f);
                rotation = Quaternion.LookRotation(Vector3.right * sideSign);
                bottomPoint = position + new Vector3(sideSign * (wallX + 1.85f), 1f, 0f);
                topPoint = position + new Vector3(sideSign * (wallX - 1.1f), size.y + 1f, 0f);
            }
            else
            {
                anchor = position + new Vector3(sideSign * (wallX + .74f), 0f, baseZ);
                bottomPoint = position + new Vector3(sideSign * (wallX + .74f), 1f, baseZ - .95f);
                topPoint = position + new Vector3(sideSign * (wallX - 1.1f), size.y + 1f, baseZ + run);
            }
            var obj = Place(districtRoot, accessMesh, anchor, name: $"{kind} - Building {block + 1}");
            obj.transform.rotation = rotation;
            if (kind != VerticalAccessKind.Elevator)
            {
                verticalAccesses.Add(new VerticalAccess(kind, bottomPoint, topPoint,
                    ladderOutward: Vector3.right * sideSign, ladderGap: ladderGap));
                return;
            }
            Vector3 front = Vector3.right * sideSign;
            Vector3 bottomControl = PlaceEquipmentButton(obj.transform, anchor + front * .79f + new Vector3(0f, 1.25f, .66f),
                front, "Elevator ground button");
            Vector3 topControl = PlaceEquipmentButton(obj.transform, topPoint + new Vector3(0f, .25f, .83f),
                Vector3.back, "Elevator roof button", onPost: true);
            verticalAccesses.Add(new VerticalAccess(kind, bottomPoint, topPoint,
                bottomControl: bottomControl, topControl: topControl));
        }

        private void PlaceExteriorStairs(Vector3 position, Vector3 size, int block, float landingZ)
        {
            float direction = Mathf.Sign(landingZ);
            float run = size.y * 1.42f;
            float baseZ = landingZ - direction * (run + ArenaModels.ExteriorStairLandingLength * .5f);
            float wallX = size.x * .5f;
            Vector3 origin = position + new Vector3(wallX + ArenaModels.StairWallOffset, 0f, baseZ);
            Mesh mesh = ArenaModels.Staircase(size.y, run, -direction);
            districtMeshes.Add(mesh);
            var stairs = Place(districtRoot, mesh, origin, name: $"Exterior stairs - Building {block + 1}");
            stairs.transform.rotation = Quaternion.Euler(0f, direction > 0f ? 0f : 180f, 0f);
            mapMeshes.Add((stairs.transform, mesh, MapMaterial.Roof));
            stairs.layer = coverLayer;
            stairs.AddComponent<MeshCollider>().sharedMesh = mesh;

            var bottom = origin + new Vector3(0f, 1.025f, -direction * ArenaModels.ExteriorStairApproach);
            var top = position + new Vector3(wallX - 1.1f, size.y + 1.025f, landingZ);
            verticalAccesses.Add(new VerticalAccess(VerticalAccessKind.Stairs, bottom, top));
        }

        private void PlaceBuildingWindows(Vector3 position, Vector3 size, int block, bool tower, bool exteriorStairs)
        {
            float wallX = size.x * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (side > 0 && exteriorStairs) continue;
                float zOffset = side > 0 && tower ? ArenaModels.TowerWindowZ(size.z) : 0f;
                int seed = block * 3 + (side > 0 ? 1 : 0);
                bool isThick = seed % 3 == 0;
                bool startsBroken = !isThick && seed % 4 == 1;
                Vector3 center = position + new Vector3(side * wallX, ArenaModels.BuildingWindowCenter, zOffset);
                Quaternion rot = Quaternion.LookRotation(Vector3.right * side);
                var frameObj = Place(districtRoot, isThick ? windowFrameThick : windowFrameNormal, center,
                    name: $"Window frame - Building {block + 1}");
                frameObj.transform.rotation = rot;
                frameObj.layer = coverLayer;
                frameObj.AddComponent<MeshCollider>().sharedMesh = isThick ? windowFrameThick : windowFrameNormal;
                var glassObj = Place(districtRoot, isThick ? windowGlassThick : windowGlassNormal, center,
                    new Vector3(ArenaModels.BuildingWindowWidth, ArenaModels.BuildingWindowHeight, isThick ? .14f : .08f),
                    name: $"Window glass - Building {block + 1}");
                if (VisualTrial.Stage >= 2) SetGlazingMaterial(glassObj);
                glassObj.transform.rotation = rot;
                glassObj.GetComponent<BoxCollider>().center = Vector3.zero;
                var fragments = Place(frameObj.transform, brokenWindowGlass, center, name: "Glass shards in window frame");
                SetShardSurface(fragments);
                fragments.transform.localRotation = Quaternion.identity;
                Vector3 outside = position + new Vector3(side * (wallX + 1.05f), 1f, zOffset);
                Vector3 inside = position + new Vector3(side * (wallX - 1.05f), 1f, zOffset);
                buildingWindows.Add(new BuildingWindow(center, outside, inside, isThick, startsBroken, glassObj, fragments));
            }
        }

        private void PlaceBuildingDoors(Vector3 position, Vector3 size, int block, int jammedSide)
        {
            const float doorWidth = ArenaModels.ShopDoorWidth;
            float facadeOffset = (size.z - ArenaModels.BuildingWallThickness) * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 surroundPosition = position + Vector3.forward * (side * facadeOffset);
                var surround = Place(districtRoot, shopDoorSurround, surroundPosition,
                    name: $"Door surround - Building {block + 1}");
                surround.layer = coverLayer;
                surround.AddComponent<MeshCollider>().sharedMesh = shopDoorSurround;
                Vector3 hingePos = position + new Vector3(-doorWidth * .5f, 0f, side * facadeOffset);
                var doorObj = Place(districtRoot, shopDoorMesh, hingePos, name: $"Door - Building {block + 1}");
                doorObj.layer = coverLayer;
                var blocker = doorObj.AddComponent<BoxCollider>();
                blocker.center = new Vector3(doorWidth * .5f, ArenaModels.BuildingDoorHeight * .5f, 0f);
                blocker.size = new Vector3(doorWidth, ArenaModels.BuildingDoorHeight, .14f);
                Quaternion closed = Quaternion.identity;
                Quaternion open = Quaternion.Euler(0f, side > 0 ? 95f : -95f, 0f);
                Vector3 target = position + new Vector3(0f, 1.02f, side * facadeOffset);
                bool isJammed = side == jammedSide;
                bool secured = !isJammed && block is 4 or 22;
                var door = new BuildingDoor(this, target, doorObj.transform, blocker, closed, open, isJammed, startsClosed: secured);
                door.SetStreetEntrance(position, size, side);
                if (secured)
                {
                    MovableProp cabinet = null;
                    if (side < 0)
                    {
                        var parking = surroundPosition + new Vector3(2f, 0, .94f);
                        cabinet = PlaceMovableProp("봉쇄 캐비닛", 2f, 75, cabinetMesh, parking,
                            new Vector3(1.24f, 1.72f, .72f), 1 << coverLayer);
                    }
                    door.Secure(block == 4 ? InventoryItem.HouseKey : InventoryItem.ShopKey, cabinet);
                }
                buildingDoors.Add(door);
                if (isJammed)
                {
                    Vector3 debrisPosition = position + Vector3.forward * (side * (size.z * .5f + .32f));
                    var debris = PlaceBuildingDebris(ArenaModels.CollapsedEntrance(block), debrisPosition,
                        $"Doorway rubble - Building {block + 1}");
                    debris.transform.rotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f);
                }
            }
        }

        private void BuildRooftopBridgesAndChests()
        {
            int chestIndex = 0;
            for (int i = 0; i < multiStoryRoofs.Count; i++)
            {
                var a = multiStoryRoofs[i];
                if (i % 3 == 0)
                {
                    PlaceSupplyChest(a.position + Vector3.up * a.size.y, chestIndex++, a.roof);
                }
                for (int j = i + 1; j < multiStoryRoofs.Count; j++)
                {
                    var b = multiStoryRoofs[j];
                    if (Mathf.Abs(a.position.y + a.size.y - b.position.y - b.size.y) > .1f) continue;
                    float dx = Mathf.Abs(a.position.x - b.position.x);
                    float dz = Mathf.Abs(a.position.z - b.position.z);
                    bool xAligned = dz < 4f && dx > (a.size.x + b.size.x) * .5f + 1f && dx < (a.size.x + b.size.x) * .5f + 16f;
                    bool zAligned = dx < 4f && dz > (a.size.z + b.size.z) * .5f + 1f && dz < (a.size.z + b.size.z) * .5f + 16f;
                    if (!xAligned && !zAligned) continue;
                    Vector3 from = a.position + Vector3.up * a.size.y;
                    Vector3 to = b.position + Vector3.up * b.size.y;
                    Vector3 dir = (to - from).normalized;
                    float span = Vector3.Distance(from, to) - (xAligned ? (a.size.x + b.size.x) * .45f : (a.size.z + b.size.z) * .45f);
                    if (span < 1.5f) continue;
                    Vector3 mid = (from + to) * .5f;
                    Mesh bridgeMesh = ArenaModels.RooftopBridge(span + 1.2f);
                    districtMeshes.Add(bridgeMesh);
                    var bridge = Place(districtRoot, bridgeMesh, mid, name: $"Rooftop bridge {i}-{j}");
                    bridge.transform.rotation = Quaternion.LookRotation(dir);
                    bridge.layer = coverLayer;
                    var deck = bridge.AddComponent<BoxCollider>();
                    deck.center = new Vector3(0f, -.08f, 0f);
                    deck.size = new Vector3(1.85f, .24f, span + 1.2f);
                    break;
                }
            }
            // Extra ground-level supply chests for easy discovery.
            PlaceSupplyChest(At(-6.2f, 0f, 6.2f), chestIndex++);
            PlaceSupplyChest(At(14f, 0f, -8f), chestIndex++);
        }

        private void PlaceSupplyChest(Vector3 position, int index, Transform roof = null)
        {
            var container = Place(roof != null ? roof : districtRoot, chestBase, position,
                new Vector3(1.06f, .52f, .64f), name: "Supply chest " + (index + 1));
            Vector3 hinge = container.transform.TransformPoint(ArenaModels.ContainerLidHinge(true));
            var lid = Place(container.transform, chestLid, hinge, name: "Supply lid");
            int kind = index % 3;
            Mesh itemMesh = kind == 0 ? batteryMesh : kind == 1 ? medkitMesh : decoyMesh;
            InventoryItem item = kind == 0 ? InventoryItem.Battery : kind == 1 ? InventoryItem.Medkit : InventoryItem.Decoy;
            AddSupplyContainer(container, lid.transform, false, "보물상자 열기", new Vector3(0f, .72f, .04f),
                itemMesh, item);
        }

        private void BuildGeneratorsAndBeacon()
        {
            Vector3[] sites = { At(7.45f, 0f, 11.4f), At(-24f, 0f, -20f) };
            for (int i = 0; i < sites.Length; i++)
            {
                var genObj = Place(districtRoot, generatorMesh, sites[i], new Vector3(1.56f, 1.05f, .96f),
                    name: "Power generator " + (i + 1));
                Vector3 button = PlaceEquipmentButton(genObj.transform, genObj.transform.position + new Vector3(.44f, .76f, .50f),
                    Vector3.forward, "Generator start button");
                powerGenerators.Add(new PowerGenerator(genObj.transform.position + Vector3.up * .7f, button));
            }
            rescueBeacon = Place(districtRoot, beaconMesh, bounds.center, name: "Rescue beacon");
            rescueBeacon.SetActive(false);
        }

        private Vector3 PlaceEquipmentButton(Transform parent, Vector3 position, Vector3 front, string name, bool onPost = false)
        {
            Mesh mesh = onPost
                ? equipmentRoofButtonMesh ??= Keep(ArenaModels.EquipmentButton(true))
                : equipmentButtonMesh ??= Keep(ArenaModels.EquipmentButton(false));
            var button = Place(parent, mesh, position, name: name);
            button.transform.rotation = Quaternion.LookRotation(front);
            return position + front * .078f;
        }

        private void PlaceBuildingMovableProps(Vector3 position, Vector3 size, int block, string suffix = "")
        {
            int coverMask = 1 << coverLayer;
            if ((block / 2) % 2 == 0)
            {
                PlaceMovableProp("철제 캐비닛", 2.0f, 75, cabinetMesh, position + new Vector3(-size.x * .26f, 0f, size.z * .22f),
                    new Vector3(1.24f, 1.72f, .72f), coverMask);
            }
            else
            {
                PlaceMovableProp("나무 상자", 1.0f, 45, crateMesh, position + new Vector3(size.x * .24f, 0f, -size.z * .22f),
                    new Vector3(1.04f, 1.04f, 1.04f), coverMask);
            }
            if (block % 3 == 0)
            {
                // Outdoor heavy barrier near building entrance, kept clear of split-building alley mouths.
                float sideOffset = suffix == " west" ? -2.4f : 2.4f;
                PlaceMovableProp("대형 바리케이드", 3.2f, 120, barrierMesh,
                    position + new Vector3(sideOffset, 0f, size.z * .5f + 2.2f),
                    new Vector3(2.05f, 1.08f, .74f), coverMask);
            }
        }

        private MovableProp PlaceMovableProp(string displayName, float weight, int maxHealth, Mesh mesh,
            Vector3 position, Vector3 colliderSize, int coverMask)
        {
            var obj = Place(districtRoot, mesh, position, colliderSize, name: "Movable - " + displayName);
            var box = obj.GetComponent<BoxCollider>();
            int shape = mesh == crateMesh ? 0 : mesh == cabinetMesh ? 1 : 2;
            var wreck = Place(obj.transform, brokenProps[shape], position);
            var prop = new MovableProp(displayName, weight, maxHealth, obj.transform, colliderSize * .5f, box, coverMask, wreck);
            movableProps.Add(prop);
            return prop;
        }

        private void PlaceBuildingSwitch(Vector3 position, Vector3 size, int block, bool isStartingHouse,
            Transform parent = null, bool startsLit = false, Pose? fixedSwitch = null)
        {
            const float wallInset = .37f;
            const float switchHeight = 1.24f;
            float innerX = size.x * .5f - wallInset;
            float innerZ = size.z * .5f - wallInset;
            float doorOffset = Mathf.Min(innerX - .45f, 1.95f);
            var candidates = new List<Pose>(7)
            {
                new Pose(position + new Vector3(-innerX, switchHeight, -size.z * .24f), Quaternion.LookRotation(Vector3.right)),
                new Pose(position + new Vector3(innerX, switchHeight, -size.z * .24f), Quaternion.LookRotation(Vector3.left)),
                new Pose(position + new Vector3(-doorOffset, switchHeight, -innerZ), Quaternion.LookRotation(Vector3.forward)),
                new Pose(position + new Vector3(doorOffset, switchHeight, -innerZ), Quaternion.LookRotation(Vector3.forward)),
                new Pose(position + new Vector3(-doorOffset, switchHeight, innerZ), Quaternion.LookRotation(Vector3.back))
            };
            if (fixedSwitch.HasValue)
            {
                candidates.Clear();
                candidates.Add(fixedSwitch.Value);
            }
            else if (!isStartingHouse)
            {
                candidates.Add(new Pose(position + new Vector3(-innerX, switchHeight, size.z * .24f), Quaternion.LookRotation(Vector3.right)));
                candidates.Add(new Pose(position + new Vector3(doorOffset, switchHeight, innerZ), Quaternion.LookRotation(Vector3.back)));
            }
            var switchObject = Place(parent != null ? parent : districtRoot, ArenaModels.LightSwitch, candidates[0].position,
                name: "Light switch - Building " + (block + 1));
            var interior = new Bounds(position + Vector3.up * (size.y * .5f),
                new Vector3(Mathf.Max(1f, size.x - .36f), size.y, Mathf.Max(1f, size.z - .36f)));
            Vector3 ceiling = position + Vector3.up * (size.y - .65f);
            buildingLights.Add(new BuildingLight(interior, ceiling, isStartingHouse,
                switchObject.transform, switchObject.GetComponent<MeshFilter>(), candidates.ToArray(), isStartingHouse || startsLit, this,
                stackedStorey: parent != null));
        }

        private MeshFilter workshop;
        private Mesh workshopShell, workshopFloor;
        private Renderer workshopDebris;
        private Bounds workshopInterior;

        internal void UpdateStoreyCutaway(Vector3 playerPosition, bool overview)
        {
            // Only swap the visible shell. The real walls still stop movement, shots and sight.
            if (workshop != null)
            {
                bool inside = overview && workshopInterior.Contains(playerPosition);
                var mesh = inside ? workshopFloor : workshopShell;
                if (workshop.sharedMesh != mesh)
                {
                    workshop.sharedMesh = mesh;
                    if (workshopDebris != null) workshopDebris.forceRenderingOff = inside;
                }
            }
            int floor = overview ? HotelFloorAt(playerPosition) : 0;
            StoreyCutaway building = floor > 0 ? hotelCutaway : null;
            if (overview && building == null)
            {
                building = TowerAt(playerPosition);
                if (building != null) floor = TowerFloorAt(building, playerPosition);
            }

            if (building == activeCutaway && floor == visibleStoreys) return;
            if (activeCutaway != building) activeCutaway?.Show(0);
            building?.Show(floor);
            activeCutaway = building;
            visibleStoreys = floor;
        }

    }
}

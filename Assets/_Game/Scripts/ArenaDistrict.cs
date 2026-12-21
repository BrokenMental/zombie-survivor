using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict : MonoBehaviour
    {
        public enum Theme { SeasidePromenade, HarborMarket, BotanicalGarden }
        internal readonly struct Shelter
        {
            public readonly Vector3 Center;
            public readonly Vector3 DoorApproach;
            public readonly Vector3 Exit;
            public readonly bool Indoors;

            public Shelter(Vector3 center, Vector3 exit, bool indoors, Vector3 doorApproach = default)
            {
                Center = center;
                Exit = exit;
                DoorApproach = doorApproach;
                Indoors = indoors;
            }
        }

        private const int BlocksPerSide = 6;
        private const float StreetSpacing = 34.4f;
        private const int StartingHouseBlock = 21;
        internal const int HotelFloors = 5;
        internal const float InteractionReach = 2.1f;
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private readonly List<Mesh> districtMeshes = new List<Mesh>();
        private readonly List<Shelter> shelters = new List<Shelter>();
        private readonly List<Bounds> buildingCover = new List<Bounds>();
        private readonly List<Bounds> mapStructures = new List<Bounds>();
        private readonly List<Bounds> mapParks = new List<Bounds>();
        private readonly List<Bounds> shorelineFurniture = new();
        private Transform districtRoot;
        private Theme activeTheme;
        private Bounds bounds;
        private MeshCollider streetSurface;
        private static readonly (Vector2 center, Vector2 half, float depth)[] StreetDepressions =
        {
            (new Vector2(2.15f, 12.8f), new Vector2(1.95f, 3.5f), .86f),
            (new Vector2(-15f, -2.35f), new Vector2(3.8f, 2.05f), 1.06f),
            (new Vector2(36.8f, -20.5f), new Vector2(1.85f, 3.2f), .72f)
        };
        private Material palette;
        private Material suiteMaterials;
        private int coverLayer;
        private Mesh lamp, tree, planter, bench, parasol, shrub;
        private Mesh chestBase, chestLid, streetChestBase, streetChestLid, binBase, binLid;
        private Mesh deskBase, deskDrawer, bed, chair, tv, deskPhone;
        private Mesh windowFrameNormal, windowFrameThick, windowGlassNormal, windowGlassThick, brokenWindowGlass, storeyGlass;
        private Mesh shopDoorMesh, shopDoorSurround, generatorMesh, beaconMesh, batteryMesh, medkitMesh, decoyMesh;
        private Mesh crateMesh, cabinetMesh, barrierMesh;
        private readonly Mesh[] brokenProps = new Mesh[3];
        private Material particleMaterial;
        private Material greenhouseGlassMaterial;
        private Texture2D softParticleTex;
        private readonly List<FireSite> fireSites = new();

        private struct FireSite
        {
            public Transform Root;
            public Mesh Mesh;
            public Vector3[] Verts;
            public Color32[] Colors;
            public Light FireLight;
            public float Scale;
            public float Phase;
        }
        private const int FirePuffCount = 5;
        private const int SmokePuffCount = 6;
        private const int TotalPuffs = FirePuffCount + SmokePuffCount;
        private GameObject rescueBeacon;
        private readonly List<(Vector3 position, Vector3 size, Transform roof)> multiStoryRoofs = new();
        private readonly List<WeaponContainer> weaponContainers = new();
        internal IReadOnlyList<WeaponContainer> WeaponContainers => weaponContainers;
        private readonly List<PickableItem> pickables = new();
        private readonly List<PickableItem> looseSupplies = new();
        private BuildingDoor startingRoomDoor;
        private Mesh equipmentButtonMesh;
        private Mesh equipmentRoofButtonMesh;
        private readonly List<PickableItem> flashlightPickups = new();
        private PickableItem clubPickup;
        internal IReadOnlyList<PickableItem> Pickables => pickables;
        private readonly List<RestSpot> restSpots = new(2);
        internal IReadOnlyList<RestSpot> RestSpots => restSpots;
        private readonly List<ShrubSpot> shrubSpots = new();
        internal IReadOnlyList<ShrubSpot> ShrubSpots => shrubSpots;
        private readonly List<BuildingLight> buildingLights = new();
        internal IReadOnlyList<BuildingLight> BuildingLights => buildingLights;
        private BuildingLight startingRoomLight;
        private bool hotelLightingFeed;
        private readonly List<VerticalAccess> verticalAccesses = new();
        public IReadOnlyList<VerticalAccess> VerticalAccesses => verticalAccesses;
        private readonly List<BuildingWindow> buildingWindows = new();
        public IReadOnlyList<BuildingWindow> BuildingWindows => buildingWindows;
        private readonly List<BuildingDoor> buildingDoors = new();
        public IReadOnlyList<BuildingDoor> BuildingDoors => buildingDoors;
        private readonly List<PowerGenerator> powerGenerators = new();
        public IReadOnlyList<PowerGenerator> PowerGenerators => powerGenerators;
        private readonly List<MovableProp> movableProps = new();
        public IReadOnlyList<MovableProp> MovableProps => movableProps;
        private readonly List<Transform> hotelFloors = new(HotelFloors + 1);
        private readonly List<StoreyCutaway> towerCutaways = new();
        private StoreyCutaway hotelCutaway;
        private StoreyCutaway activeCutaway;
        private int visibleStoreys;
        private Renderer tvRenderer;
        private Material tvScreenMaterial;
        private Texture2D tvReporterOpen;
        private Texture2D tvReporterClosed;
        private Texture2D tvScreenOff;
        private bool tvRequestedOn;
        internal Vector3 TvScreenCenter { get; private set; }
        internal Transform Remote { get; private set; }
        private static readonly Vector3 RemoteRest = new(.914f, .733f, -.31f);
        internal void ReturnRemote()
        {
            if (Remote != null) Remote.SetLocalPositionAndRotation(RemoteRest, Quaternion.Euler(0f, 180f, 0f));
        }

        internal Transform SuitePhone { get; private set; }
        internal Vector3 TvButtonTarget { get; private set; }
        internal bool HasTelevision => tvRenderer != null;
        internal bool HasTvPower => HasLightingPower(true);
        internal bool TvIsOn => HasTelevision && tvRequestedOn && HasTvPower;
        internal string TvPrompt => !HasTvPower ? "TV 전원 버튼" : TvIsOn ? "TV 끄기" : "TV 켜기";
        internal Vector3 DeskPhonePosition { get; private set; }
        internal Vector3 DeskPhoneStandPoint { get; private set; }
        private Bounds startingHouseInterior;
        private Vector3 startingHousePosition;

        internal IReadOnlyList<Shelter> Shelters => shelters;
        internal Bounds StartingHouseInterior => startingHouseInterior;
        internal Vector3 StartPosition { get; private set; }
        internal RestSpot? StartingBed => restSpots.Count > 0 && restSpots[0].Lying ? restSpots[0] : (RestSpot?)null;
        // The final stair tread and the enclosed landing are also on floor 1.
        internal bool PastLobbyThreshold(Vector3 point) =>
            point.x < startingHouseInterior.max.x - ArenaModels.StairShaftInset - .75f
            && point.y <= startingHousePosition.y + 1.08f;

        internal int HotelFloorAt(Vector3 point)
        {
            if (activeTheme != Theme.SeasidePromenade) return 0;
            if (startingHouseInterior.Contains(point))
                return Mathf.Clamp(Mathf.FloorToInt((point.y - startingHousePosition.y) / ArenaModels.HotelStoreyHeight) + 1, 1, HotelFloors);

            Vector3 local = point - startingHousePosition;
            float halfDepth = startingHouseInterior.extents.z;
            int floor = Mathf.FloorToInt(local.y / ArenaModels.HotelStoreyHeight) + 1;
            return floor > 1 && floor <= HotelFloors
                && Mathf.Abs(local.z) <= halfDepth + ArenaModels.HotelBalconyDepth + .12f
                && Mathf.Abs(local.x) <= startingHouseInterior.extents.x ? floor : 0;
        }

        internal string TowerFloorLabel(Vector3 point)
        {
            var tower = TowerAt(point);
            if (tower == null) return null;
            return TowerFloorAt(tower, point) switch
            {
                1 => "1층 로비",
                2 => "2층 사무실",
                _ => "3층 휴게실"
            };
        }

        private StoreyCutaway TowerAt(Vector3 point)
        {
            foreach (var tower in towerCutaways)
                if (tower.Interior.Contains(point)) return tower;
            return null;
        }

        private static int TowerFloorAt(StoreyCutaway tower, Vector3 point) =>
            Mathf.FloorToInt((point.y - tower.Interior.min.y) / ArenaModels.BuildingStoryHeight) + 1;

        private sealed class StoreyCutaway
        {
            internal readonly Bounds Interior;
            private readonly List<Transform> storeys;
            private Renderer[][] renderers;

            internal StoreyCutaway(Bounds interior, List<Transform> storeys)
            {
                Interior = interior;
                this.storeys = storeys;
            }

            internal void CacheRenderers()
            {
                renderers = new Renderer[storeys.Count][];
                for (int i = 0; i < storeys.Count; i++)
                    renderers[i] = storeys[i].GetComponentsInChildren<Renderer>(true);
            }

            internal void Show(int floors)
            {
                for (int i = 0; i < renderers.Length; i++)
                    foreach (Renderer renderer in renderers[i])
                        renderer.forceRenderingOff = floors > 0 && i >= floors;
            }
        }

        internal BuildingLight BuildingAt(Vector3 point)
        {
            if (startingRoomLight != null && startingRoomLight.ContainsPlanar(point)) return startingRoomLight;
            for (int i = 0; i < buildingLights.Count; i++)
            {
                var room = buildingLights[i];
                if (room.ContainsPlanar(point)) return room;
            }
            return null;
        }

        public static string ThemeName(Theme theme) => theme switch
        {
            Theme.HarborMarket => "항구 시장",
            Theme.BotanicalGarden => "식물원",
            _ => "해안 산책로"
        };


        internal sealed class PickableItem
        {
            private readonly Transform anchor;
            private readonly Vector3 localTarget;
            private readonly System.Func<EncounterSession, bool> collect;
            internal string DisplayName { get; }
            internal MeshFilter Visual { get; }
            internal Vector3 Target => anchor.TransformPoint(localTarget);
            internal string Prompt => $"{DisplayName} 줍기";
            internal bool IsRevealed { get; private set; }
            internal bool IsPickable { get; private set; }
            internal bool IsCollected { get; private set; }
            internal bool IsAvailable => IsRevealed && IsPickable && !IsCollected && Visual != null && Visual.gameObject.activeSelf;

            internal PickableItem(string displayName, Transform anchor, Vector3 localTarget, MeshFilter visual,
                System.Func<EncounterSession, bool> collect, bool revealed = true)
            {
                DisplayName = displayName;
                this.anchor = anchor;
                this.localTarget = localTarget;
                Visual = visual;
                this.collect = collect;
                Reset(revealed);
            }

            internal void SetState(bool revealed, bool pickable)
            {
                IsRevealed = revealed;
                IsPickable = pickable;
                if (Visual != null) Visual.gameObject.SetActive(revealed && !IsCollected);
            }

            internal void Reset(bool revealed)
            {
                IsCollected = false;
                SetState(revealed, revealed);
            }

            internal bool TryCollect(EncounterSession session)
            {
                if (!IsAvailable || collect == null || !collect(session)) return false;
                IsCollected = true;
                Visual.gameObject.SetActive(false);
                return true;
            }
        }

        internal sealed class WeaponContainer
        {
            private readonly Transform movingPart;
            private readonly bool isDrawer;
            private readonly Vector3 closedLocalPos;
            private readonly float openDuration;
            private readonly Vector3 lootPosition;
            private readonly float doorSwing;
            private bool openTarget;
            internal WeaponSettings Weapon { get; }
            internal PickableItem LootItem { get; }
            internal Vector3 Target { get; }
            internal string OpenPrompt { get; }
            internal string ClosePrompt { get; }
            internal bool CanInteract => !IsOpen || ClosePrompt != null;
            internal string Prompt => IsOpen ? ClosePrompt : OpenPrompt;
            internal bool IsOpen => openTarget;
            internal bool IsFullyOpen => openTarget && OpenProgress >= .999f;
            internal float OpenProgress { get; private set; }

            internal WeaponContainer(WeaponSettings weapon, GameObject item, Transform movingPart, bool isDrawer,
                Vector3 target, string prompt, PickableItem lootItem, float doorSwing = 0f, string closePrompt = null,
                bool lightLid = false)
            {
                Weapon = weapon;
                this.movingPart = movingPart;
                this.isDrawer = isDrawer;
                this.doorSwing = doorSwing;
                closedLocalPos = movingPart != null ? movingPart.localPosition : Vector3.zero;
                openDuration = doorSwing != 0f ? .62f : isDrawer ? .42f : lightLid ? .33f : .48f;
                Target = item.transform.TransformPoint(target);
                OpenPrompt = prompt;
                ClosePrompt = closePrompt;
                LootItem = lootItem;
                if (lootItem?.Visual != null) lootPosition = lootItem.Visual.transform.localPosition;
                ApplyAnimation();
            }

            internal void SetOpen(bool opened, bool instant = false)
            {
                openTarget = opened;
                if (instant)
                {
                    OpenProgress = opened ? 1f : 0f;
                    if (!opened) LootItem?.Reset(false);
                    ApplyAnimation();
                }
            }

            internal bool Advance(float dt)
            {
                float goal = openTarget ? 1f : 0f;
                if (OpenProgress == goal) return false;
                OpenProgress = Mathf.MoveTowards(OpenProgress, goal, dt / openDuration);
                ApplyAnimation();
                return OpenProgress == goal;
            }

            private void ApplyAnimation()
            {
                float eased = Mathf.SmoothStep(0f, 1f, OpenProgress);
                if (movingPart != null)
                {
                    if (isDrawer) movingPart.localPosition = closedLocalPos + Vector3.forward * (.36f * eased);
                    else if (doorSwing != 0f) movingPart.localRotation = Quaternion.Euler(0f, doorSwing * eased, 0f);
                    else movingPart.localRotation = Quaternion.Euler(-88f * eased, 0f, 0f);
                }
                if (LootItem == null) return;
                // Let the lid clear the contents before lifting them into pickup position.
                if (!isDrawer && LootItem.Visual != null)
                {
                    float lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.37f, .85f, OpenProgress));
                    LootItem.Visual.transform.localPosition = lootPosition + Vector3.down * (.3f * (1f - lift));
                }
                LootItem.SetState(openTarget && OpenProgress >= (isDrawer ? .18f : .37f),
                    openTarget && OpenProgress >= (isDrawer ? .75f : .85f));
            }
        }

        internal readonly struct RestSpot
        {
            internal readonly Vector3 Target, Position, Forward, StandPoint, EdgePosition, EdgeForward;
            internal readonly bool Lying;
            internal readonly MeshFilter Furniture;
            internal readonly ArenaModels.BedBlanket Blanket;
            internal string Prompt => Lying ? "눕기" : "앉기";

            internal RestSpot(Transform furniture, Vector3 position, Vector3 target, Vector3 standPoint, bool lying,
                Vector3 edgePosition = default, Vector3 edgeForward = default, ArenaModels.BedBlanket blanket = null)
            {
                Position = furniture.TransformPoint(position);
                Target = furniture.TransformPoint(target);
                StandPoint = furniture.TransformPoint(standPoint);
                Forward = lying ? -furniture.forward : furniture.forward;
                EdgePosition = edgePosition != default ? furniture.TransformPoint(edgePosition) : Position;
                EdgeForward = edgeForward != default ? furniture.TransformDirection(edgeForward).normalized : Forward;
                Lying = lying;
                Furniture = furniture.GetComponent<MeshFilter>();
                Blanket = blanket;
            }
        }

        internal readonly struct ShrubSpot
        {
            internal readonly Vector3 Center, Outward, Tangent;
            internal readonly MeshFilter Foliage;

            internal ShrubSpot(Transform shrub, Vector3 center, Vector3 outward)
            {
                Center = center;
                Outward = outward.normalized;
                Tangent = Vector3.Cross(Vector3.up, Outward).normalized;
                Foliage = shrub.GetComponent<MeshFilter>();
            }

            internal Vector3 TargetFor(Vector3 playerPos)
            {
                float side = Vector3.Dot(playerPos - Center, Outward) >= 0f ? 1f : -1f;
                return Center + Outward * (side * 1.10f) + Vector3.up * .45f;
            }

            internal Vector3 HidePosition(Vector3 playerPos)
            {
                float side = Vector3.Dot(playerPos - Center, Outward) >= 0f ? 1f : -1f;
                return Center + Outward * (side * 1.28f) + Vector3.up;
            }

            internal Vector3 StandPosition(Vector3 playerPos)
            {
                float side = Vector3.Dot(playerPos - Center, Outward) >= 0f ? 1f : -1f;
                return Center + Outward * (side * 1.50f) + Vector3.up;
            }
        }

        public sealed class BuildingLight
        {
            public Bounds Interior { get; }
            public Vector3 CeilingCenter { get; }
            public bool IsStartingHouse { get; }
            public bool HasPower => district.HasLightingPower(IsStartingHouse);
            public bool IsOn => switchOn && HasPower;
            public Transform SwitchTransform { get; }
            internal MeshFilter Visual { get; }
            public Vector3 Target => SwitchTransform.position + SwitchTransform.forward * .046f;
            public string Prompt => !HasPower ? "조명 스위치" : IsOn ? "불 끄기" : "불 켜기";
            private readonly ArenaDistrict district;
            private readonly Pose[] candidates;
            private readonly bool startsLit;
            private readonly bool stackedStorey;
            private readonly Light ceilingLamp;
            private bool switchOn;

            internal BuildingLight(Bounds interior, Vector3 ceilingCenter, bool isStartingHouse,
                Transform switchTransform, MeshFilter visual, Pose[] candidates, bool startsLit, ArenaDistrict district,
                bool stackedStorey = false)
            {
                Interior = interior;
                CeilingCenter = ceilingCenter;
                IsStartingHouse = isStartingHouse;
                SwitchTransform = switchTransform;
                Visual = visual;
                this.candidates = candidates;
                this.startsLit = startsLit;
                this.stackedStorey = stackedStorey;
                this.district = district;
                var lamp = new GameObject("Fixed room light", typeof(Light));
                lamp.transform.SetParent(switchTransform.parent, false);
                lamp.transform.position = ceilingCenter;
                ceilingLamp = lamp.GetComponent<Light>();
                ceilingLamp.type = LightType.Point;
                ceilingLamp.color = new Color(1f, .94f, .82f);
                ceilingLamp.range = Mathf.Clamp(Mathf.Min(interior.size.x, interior.size.z) * .64f, 3.8f, 8.5f);
                ceilingLamp.shadows = LightShadows.None;
                Reset(true);
            }

            internal void UpdateLamp(float night, float brightness = 1f)
            {
                bool on = IsOn && brightness > 0f;
                if (ceilingLamp.enabled != on) ceilingLamp.enabled = on;
                if (on) ceilingLamp.intensity = Mathf.Lerp(2.4f, 3.8f, night) * brightness;
            }

            internal bool ContainsPlanar(Vector3 point)
            {
                if (Mathf.Abs(point.x - Interior.center.x) > Interior.extents.x
                    || Mathf.Abs(point.z - Interior.center.z) > Interior.extents.z) return false;
                // Allow a small overlap at each landing so adjacent storeys always cover the stairs.
                return stackedStorey
                    ? point.y >= Interior.min.y - .02f && point.y <= Interior.max.y
                    : point.y >= Interior.min.y - .25f && point.y <= Interior.max.y - .35f;
            }

            internal void Toggle()
            {
                if (HasPower) switchOn = !switchOn;
            }

            internal void Reset(bool randomize)
            {
                switchOn = startsLit;
                UpdateLamp(0f);
                if (candidates == null || candidates.Length == 0 || SwitchTransform == null) return;
                int index = randomize ? Random.Range(0, candidates.Length) : 0;
                var pose = candidates[index];
                SwitchTransform.SetPositionAndRotation(pose.position, pose.rotation);
            }
        }

        internal void UpdateRoomLamps(float night, float openingBrightness)
        {
            foreach (var room in buildingLights)
                room.UpdateLamp(night, room == startingRoomLight ? openingBrightness : 1f);
        }

        public enum VerticalAccessKind { Stairs, Escalator, Ladder, Elevator }

        public sealed class VerticalAccess
        {
            public VerticalAccessKind Kind { get; }
            public Vector3 BottomPoint { get; }
            public Vector3 TopPoint { get; }
            public float Duration { get; }
            public bool IsBrokenLadder => Kind == VerticalAccessKind.Ladder && LadderGap != Vector2.zero;
            public bool IsExteriorStair => Kind == VerticalAccessKind.Stairs && LowerStorey == 0;
            internal float TreadDepth { get; }
            private readonly float firstEdge, stepHeight, uphill;
            private readonly int stepCount;
            internal int LowerStorey { get; }
            private readonly bool leadsToRoof;
            private readonly Vector3 bottomControl;
            private readonly Vector3 topControl;
            private readonly Vector3 ladderOutward;
            internal Vector2 LadderGap { get; }

            // Use the same tread boundaries as the procedural stair mesh. The
            // capsule starts rising before the center of a boot reaches a step.
            internal bool SupportsFeet(Vector3 root)
            {
                if (Kind != VerticalAccessKind.Stairs || Mathf.Abs(root.x - BottomPoint.x) > .7f) return false;
                float distance = (root.z - firstEdge) * uphill;
                return distance >= -.52f && distance <= TreadDepth * stepCount + .42f
                    && Mathf.Abs(root.y - 1f - FloorY(root.z, true)) < .55f;
            }

            internal float FloorY(float z, bool smooth)
            {
                float step = (z - firstEdge) * uphill / TreadDepth;
                float level = smooth ? step + .5f : Mathf.Floor(step) + 1f;
                return BottomPoint.y - 1.025f + Mathf.Clamp(level, 0f, stepCount) * stepHeight;
            }

            internal bool TryOuterRail(float z, out Vector3 hold, out float slope)
            {
                float run = TreadDepth * stepCount;
                float distance = (z - firstEdge) * uphill;
                hold = default;
                slope = 0f;
                if (!IsExteriorStair || distance < 0f || distance > run) return false;
                // The exterior flights are always on the east wall. The handrail is
                // continuous even though the standing capsule follows discrete steps.
                slope = uphill * (TopPoint.y - BottomPoint.y) / run;
                hold = new Vector3(BottomPoint.x + ArenaModels.StairRailX,
                    BottomPoint.y - 1.025f + (z - firstEdge) * slope + ArenaModels.StairRailHeight + .035f, z);
                return true;
            }

            internal float TreadCenter(float z)
            {
                float step = Mathf.Floor((z - firstEdge) * uphill / TreadDepth);
                return step < 0f || step >= stepCount ? z : firstEdge + uphill * ((step + .5f) * TreadDepth);
            }

            internal VerticalAccess(VerticalAccessKind kind, Vector3 bottomPoint, Vector3 topPoint, int lowerStorey = 0,
                bool leadsToRoof = false, Vector3 bottomControl = default, Vector3 topControl = default,
                Vector3 ladderOutward = default, Vector2 ladderGap = default)
            {
                Kind = kind;
                BottomPoint = bottomPoint;
                TopPoint = topPoint;
                LowerStorey = lowerStorey;
                if (kind == VerticalAccessKind.Stairs)
                {
                    float rise = topPoint.y - bottomPoint.y;
                    uphill = Mathf.Sign(topPoint.z - bottomPoint.z);
                    firstEdge = IsExteriorStair ? bottomPoint.z + uphill * ArenaModels.ExteriorStairApproach
                        : (bottomPoint.z + topPoint.z) * .5f - uphill * ArenaModels.HotelStairOpening;
                    stepCount = IsExteriorStair ? ArenaModels.ExteriorSteps(rise) : ArenaModels.StoreySteps;
                    float run = IsExteriorStair ? Mathf.Abs(topPoint.z - firstEdge) - ArenaModels.ExteriorStairLandingLength * .5f
                        : 2f * ArenaModels.HotelStairOpening;
                    TreadDepth = run / stepCount;
                    stepHeight = rise / stepCount;
                }
                this.leadsToRoof = leadsToRoof;
                this.bottomControl = bottomControl;
                this.topControl = topControl;
                this.ladderOutward = ladderOutward;
                LadderGap = ladderGap;
                Duration = lowerStorey > 0 ? 2.25f : kind switch
                {
                    VerticalAccessKind.Stairs => 1.15f,
                    VerticalAccessKind.Escalator => 1.35f,
                    _ => 1.55f
                };
            }

            public bool IsAtBottom(Vector3 playerPosition) =>
                Mathf.Abs(playerPosition.y - BottomPoint.y) <= Mathf.Abs(playerPosition.y - TopPoint.y);

            public Vector3 EntryPoint(Vector3 playerPosition) => IsAtBottom(playerPosition) ? BottomPoint : TopPoint;
            public Vector3 ExitPoint(Vector3 playerPosition) => IsAtBottom(playerPosition) ? TopPoint : BottomPoint;
            public Vector3 ControlTarget(Vector3 position) => Kind == VerticalAccessKind.Elevator
                ? (IsAtBottom(position) ? bottomControl : topControl) : EntryPoint(position);

            internal Vector3 LadderFacing => -ladderOutward;

            internal Vector3[] LadderRoute()
            {
                // Feet clear the .64 m parapet before crossing the roof edge.
                Vector3 aboveRoof = TopPoint + Vector3.up * .75f;
                Vector3 outsideTop = new Vector3(BottomPoint.x, aboveRoof.y, BottomPoint.z);
                return new[] { BottomPoint, outsideTop, aboveRoof, TopPoint };
            }

            internal Vector3[] StoreyRoute(Vector3 position)
            {
                if (LowerStorey == 0) return null;
                Vector3 entry = EntryPoint(position);
                Vector3 exit = ExitPoint(position);
                return new[]
                {
                    entry,
                    new Vector3(entry.x, entry.y, Mathf.Lerp(entry.z, exit.z, .07f)),
                    new Vector3(exit.x, exit.y, Mathf.Lerp(exit.z, entry.z, .07f)),
                    exit
                };
            }

            public string PromptFor(Vector3 playerPosition)
            {
                bool goingUp = IsAtBottom(playerPosition);
                if (Kind == VerticalAccessKind.Elevator && LowerStorey > 0)
                    return $"엘리베이터 · {(goingUp ? LowerStorey + 1 : LowerStorey)}층";
                if (LowerStorey > 0)
                    return goingUp
                        ? (leadsToRoof ? "옥상 계단 오르기" : $"{LowerStorey + 1}층 계단 오르기")
                        : $"{LowerStorey}층 계단 내려가기";
                return Kind switch
                {
                    VerticalAccessKind.Stairs => goingUp ? "계단 오르기" : "계단 내려가기",
                    VerticalAccessKind.Escalator => goingUp ? "에스컬레이터 오르기" : "에스컬레이터 내려가기",
                    VerticalAccessKind.Ladder => goingUp ? "사다리 오르기" : "사다리 내려가기",
                    _ => goingUp ? "엘리베이터 올라가기" : "엘리베이터 내려가기"
                };
            }
        }

        public sealed class BuildingWindow
        {
            public Vector3 Target { get; }
            public Vector3 OutsidePoint { get; }
            public Vector3 InsidePoint { get; }
            public bool IsThick { get; }
            public bool StartsBroken { get; }
            public bool IsBroken { get; private set; }
            public string Prompt => IsBroken ? "창틀 넘기" : "유리창 깨기";
            public float Height { get; }
            public float Width { get; }
            internal Vector3 ApproachTarget(Vector3 from)
            {
                Vector3 edge = Vector3.Cross(Vector3.up, (OutsidePoint - InsidePoint).normalized);
                float reach = Mathf.Max(0f, Width * .5f - .5f);
                return Target + edge * Mathf.Clamp(Vector3.Dot(from - Target, edge), -reach, reach);
            }
            private readonly GameObject glassObject;
            private readonly GameObject glassFragments;

            internal BuildingWindow(Vector3 target, Vector3 outsidePoint, Vector3 insidePoint,
                bool isThick, bool startsBroken, GameObject glassObject, GameObject glassFragments,
                float width = ArenaModels.BuildingWindowWidth, float height = ArenaModels.BuildingWindowHeight)
            {
                Target = target;
                OutsidePoint = outsidePoint;
                InsidePoint = insidePoint;
                IsThick = isThick;
                Width = width;
                Height = height;
                StartsBroken = startsBroken;
                this.glassObject = glassObject;
                this.glassFragments = glassFragments;
                Reset();
            }

            public Vector3 VaultDestination(Vector3 from) =>
                (from - OutsidePoint).sqrMagnitude <= (from - InsidePoint).sqrMagnitude ? InsidePoint : OutsidePoint;

            internal bool TryBreak()
            {
                if (IsBroken) return false;
                IsBroken = true;
                ApplyGlass();
                return true;
            }

            internal void Reset()
            {
                IsBroken = StartsBroken;
                ApplyGlass();
            }

            private void ApplyGlass()
            {
                if (glassObject != null) glassObject.SetActive(!IsBroken);
                if (glassFragments != null) glassFragments.SetActive(IsBroken);
            }
        }

        internal enum RoomLock { None, OtherGuest, StartingRoom }

        // Compare the next footprint with the current one so a panel can always move away
        // from someone touching it. Only moving objects need to test nearby actors.
        private static bool BlockedByActor(EncounterSession session, BoxCollider box, Vector3 position, Quaternion rotation)
        {
            Vector3 center = position + rotation * box.center;
            Vector3 half = box.size * .5f;
            Quaternion inverse = Quaternion.Inverse(rotation);
            if (Blocks(session.Player.transform.position)) return true;
            foreach (var enemy in session.ActiveEnemies)
                if (Blocks(enemy.transform.position)) return true;
            return false;

            bool Blocks(Vector3 actor)
            {
                const float radius = ArenaCover.BodyRadius;
                Vector3 d = actor - center;
                if (Mathf.Abs(d.y) > half.y + .8f || d.sqrMagnitude > 25f) return false;
                float next = DistanceSquared(inverse * d);
                return next < radius * radius && next < DistanceSquared(box.transform.InverseTransformPoint(actor) - box.center);
            }

            float DistanceSquared(Vector3 local)
            {
                float x = Mathf.Max(0f, Mathf.Abs(local.x) - half.x);
                float z = Mathf.Max(0f, Mathf.Abs(local.z) - half.z);
                return x * x + z * z;
            }
        }

        public sealed class BuildingDoor
        {
            public const int MaxHealth = 45;
            public Vector3 Target { get; }
            public bool IsJammed { get; }
            public bool IsClosed => !IsBroken && progress == 0f;
            public bool IsMoving => !IsBroken && progress != goal;
            internal bool Blocked { get; private set; }
            public bool IsBroken { get; private set; }
            public int Health { get; private set; } = MaxHealth;
            public string Prompt => IsJammed ? "잔해에 막힌 문" : goal == 0f ? openPrompt : closePrompt;
            private readonly Transform hinge;
            private readonly BoxCollider blocker;
            private readonly Quaternion closedRotation;
            private readonly Quaternion openRotation;
            private readonly Vector3 closedLocalPosition;
            private readonly Vector3 openLocalPosition;
            private readonly bool isSliding;
            private readonly bool startsClosed;
            private readonly string openPrompt;
            private readonly string closePrompt;
            private readonly RoomLock roomLock;
            private bool closeOnExit;
            private float progress, goal;
            private readonly float duration;
            internal Collider ClosedPanel => !IsBroken && progress < 1f ? blocker : null;

            internal BuildingDoor(Vector3 target, Transform hinge, BoxCollider blocker, Quaternion closedRotation, Quaternion openRotation,
                bool isJammed, bool startsClosed = false, string openPrompt = "문 열기", string closePrompt = "문 닫기",
                RoomLock roomLock = RoomLock.None)
            {
                Target = target;
                this.hinge = hinge;
                this.blocker = blocker;
                this.closedRotation = closedRotation;
                this.openRotation = openRotation;
                duration = Mathf.Clamp(.46f + blocker.size.x * .22f, .65f, 1.05f);
                IsJammed = isJammed;
                this.startsClosed = isJammed || startsClosed;
                this.openPrompt = openPrompt;
                this.closePrompt = closePrompt;
                this.roomLock = roomLock;
                Reset();
            }

            internal BuildingDoor(Vector3 target, Transform panel, BoxCollider blocker, Vector3 closedLocalPosition,
                Vector3 openLocalPosition, bool startsClosed, string openPrompt, string closePrompt, RoomLock roomLock = RoomLock.None)
            {
                Target = target;
                hinge = panel;
                this.blocker = blocker;
                this.closedLocalPosition = closedLocalPosition;
                this.openLocalPosition = openLocalPosition;
                isSliding = true;
                duration = Mathf.Clamp(Vector3.Distance(closedLocalPosition, openLocalPosition) / 1.65f, .8f, 1.35f);
                this.startsClosed = startsClosed;
                this.openPrompt = openPrompt;
                this.closePrompt = closePrompt;
                this.roomLock = roomLock;
                Reset();
            }

            internal string LockMessage(Vector3 playerPosition, bool hasRoomKey) => roomLock switch
            {
                RoomLock.OtherGuest => "다른 투숙객의 객실이 잠겨 있습니다.",
                RoomLock.StartingRoom when goal == 0f && playerPosition.z <= Target.z && !hasRoomKey
                    => "501호 객실 키가 필요합니다.",
                _ => null
            };

            internal void CloseAfterExit(Vector3 playerPosition)
            {
                if (goal == 0f || IsBroken || Mathf.Abs(playerPosition.y - Target.y) > 1f) return;
                if (playerPosition.z > Target.z && Mathf.Abs(playerPosition.x - Target.x) < .8f)
                    closeOnExit = true;
                if (closeOnExit && playerPosition.z <= Target.z - .55f) Toggle();
            }

            public void Toggle()
            {
                if (IsBroken || IsJammed || roomLock == RoomLock.OtherGuest) return;
                goal = 1f - goal;
                Blocked = false;
                closeOnExit = false;
            }

            internal bool Advance(float dt, EncounterSession session)
            {
                if (!IsMoving) return false;
                float next = Mathf.MoveTowards(progress, goal, dt / duration);
                float t = Mathf.SmoothStep(0f, 1f, next);
                Vector3 position = isSliding ? Vector3.Lerp(closedLocalPosition, openLocalPosition, t) : hinge.localPosition;
                Quaternion rotation = isSliding ? hinge.localRotation : Quaternion.Slerp(closedRotation, openRotation, t);
                var parent = hinge.parent;
                Blocked = BlockedByActor(session, blocker, parent.TransformPoint(position), parent.rotation * rotation);
                if (Blocked) return false;
                progress = next;
                hinge.SetLocalPositionAndRotation(position, rotation);
                return true;
            }

            public bool Damage(int amount)
            {
                if (!IsClosed || IsBroken || IsJammed || roomLock == RoomLock.OtherGuest || amount <= 0) return false;
                Health = Mathf.Max(0, Health - amount);
                if (Health > 0) return false;
                IsBroken = true;
                hinge.gameObject.SetActive(false);
                return true;
            }

            internal void Reset()
            {
                Health = MaxHealth;
                IsBroken = false;
                progress = goal = startsClosed ? 0f : 1f;
                Blocked = false;
                closeOnExit = false;
                hinge.gameObject.SetActive(true);
                if (isSliding) hinge.localPosition = startsClosed ? closedLocalPosition : openLocalPosition;
                else hinge.localRotation = startsClosed ? closedRotation : openRotation;
            }
        }

        public sealed class PowerGenerator
        {
            public const int MaxHealth = 100;
            public const float AlertDelay = 10f;
            public Vector3 Target { get; }
            public Vector3 ButtonTarget { get; }
            public bool IsRunning { get; private set; }
            public int Health { get; private set; } = MaxHealth;
            public float RunElapsed { get; private set; }
            public bool AlertActive => IsRunning && RunElapsed >= AlertDelay;
            public string Prompt => IsRunning ? $"발전기 가동 중 ({Health}%)" : "발전기 가동";

            internal PowerGenerator(Vector3 target, Vector3 buttonTarget)
            {
                Target = target;
                ButtonTarget = buttonTarget;
                Reset();
            }

            public bool TryStart()
            {
                if (IsRunning) return false;
                IsRunning = true;
                Health = MaxHealth;
                RunElapsed = 0f;
                return true;
            }

            internal void Tick(float dt)
            {
                if (IsRunning) RunElapsed += dt;
            }

            public bool Damage(int amount)
            {
                if (!IsRunning || amount <= 0) return false;
                Health = Mathf.Max(0, Health - amount);
                if (Health > 0) return false;
                IsRunning = false;
                RunElapsed = 0f;
                return true;
            }

            internal void Reset()
            {
                IsRunning = false;
                Health = MaxHealth;
                RunElapsed = 0f;
            }
        }

        public sealed class MovableProp
        {
            public string DisplayName { get; }
            public float Weight { get; }
            public float NoiseRange => 10f + Weight * 8f;
            public float PushStep => Mathf.Lerp(.95f, .52f, Mathf.InverseLerp(1f, 3.2f, Weight));
            public int MaxHealth { get; }
            public int Health { get; private set; }
            public bool IsBroken { get; private set; }
            public Transform Transform { get; }
            public Vector3 Target => Transform.position + Vector3.up * .7f;
            public string Prompt => $"{DisplayName} 밀기";
            private readonly Vector3 initialPosition;
            private readonly Vector3 halfExtents;
            private readonly BoxCollider blocker;
            private readonly int coverMask;
            private readonly Renderer intactRenderer;
            private readonly GameObject brokenVisual;
            private Vector3 pushFrom, pushTo;
            private float pushProgress = 1f;
            internal float PushDuration => Mathf.Lerp(.32f, .72f, Mathf.InverseLerp(1f, 3.2f, Weight));

            internal MovableProp(string displayName, float weight, int maxHealth, Transform transform,
                Vector3 halfExtents, BoxCollider blocker, int coverMask, GameObject brokenVisual)
            {
                DisplayName = displayName;
                Weight = weight;
                MaxHealth = maxHealth;
                Transform = transform;
                initialPosition = transform.position;
                this.halfExtents = halfExtents;
                this.blocker = blocker;
                this.coverMask = coverMask;
                intactRenderer = transform.GetComponent<Renderer>();
                this.brokenVisual = brokenVisual;
                Reset();
            }

            public bool TryPush(Vector3 direction, Bounds groundBounds, out float movedDistance, ArenaDistrict district = null)
            {
                movedDistance = 0f;
                if (IsBroken || Transform == null || pushProgress < 1f) return false;
                Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
                if (flat.sqrMagnitude < .01f) return false;
                Vector3 dir = flat.normalized;
                float step = PushStep;
                bool wasEnabled = blocker != null && blocker.enabled;
                if (blocker != null) blocker.enabled = false;
                Vector3 center = Transform.position + Vector3.up * (halfExtents.y + .06f);
                Vector3 castHalf = new Vector3(Mathf.Max(.2f, halfExtents.x - .05f), Mathf.Max(.2f, halfExtents.y - .05f),
                    Mathf.Max(.2f, halfExtents.z - .05f));
                if (Physics.BoxCast(center, castHalf, dir, out var hit, Transform.rotation, step + .04f,
                    coverMask, QueryTriggerInteraction.Ignore))
                    step = Mathf.Max(0f, hit.distance - .05f);
                if (blocker != null) blocker.enabled = wasEnabled;
                if (step < .08f) return false;
                Vector3 next = Transform.position + dir * step;
                next.x = Mathf.Clamp(next.x, groundBounds.min.x + 1.5f, groundBounds.max.x - 1.5f);
                next.z = Mathf.Clamp(next.z, groundBounds.min.z + 1.5f, groundBounds.max.z - 1.5f);
                movedDistance = Vector3.Distance(Transform.position, next);
                if (movedDistance < .05f) return false;
                if (district != null && Mathf.Abs(Transform.position.y - district.StreetHeight(Transform.position)) <= .05f)
                    next.y = district.StreetHeight(next);
                pushFrom = Transform.position;
                pushTo = next;
                pushProgress = 0f;
                return true;
            }

            internal bool Advance(float dt, EncounterSession session)
            {
                if (pushProgress >= 1f || IsBroken) return false;
                pushProgress = Mathf.MoveTowards(pushProgress, 1f, dt / PushDuration);
                Vector3 next = Vector3.Lerp(pushFrom, pushTo, Mathf.SmoothStep(0f, 1f, pushProgress));
                if (BlockedByActor(session, blocker, next, Transform.rotation))
                {
                    pushProgress = 1f;
                    return false;
                }
                Transform.position = next;
                return true;
            }

            public bool Damage(int amount)
            {
                if (IsBroken || amount <= 0) return false;
                Health = Mathf.Max(0, Health - amount);
                if (Health > 0) return false;
                IsBroken = true;
                if (intactRenderer != null) intactRenderer.enabled = false;
                if (brokenVisual != null) brokenVisual.SetActive(true);
                if (blocker != null) blocker.enabled = false;
                return true;
            }

            internal void Reset()
            {
                Health = MaxHealth;
                IsBroken = false;
                pushProgress = 1f;
                if (Transform != null) Transform.position = initialPosition;
                if (intactRenderer != null) intactRenderer.enabled = true;
                if (brokenVisual != null) brokenVisual.SetActive(false);
                if (blocker != null) blocker.enabled = true;
            }
        }

        internal bool AnyGeneratorRunning
        {
            get
            {
                for (int i = 0; i < powerGenerators.Count; i++)
                    if (powerGenerators[i].IsRunning) return true;
                return false;
            }
        }

        internal void SetTvOn(bool on)
        {
            tvRequestedOn = on;
            UpdateTvScreen(Time.time);
        }

        private bool HasLightingPower(bool hotelCircuit) => (hotelCircuit && hotelLightingFeed) || AnyGeneratorRunning;

        internal void DisconnectHotelLightingFeed()
        {
            hotelLightingFeed = false;
            UpdateTvScreen(Time.time);
        }

        private void UpdateTvScreen(float time)
        {
            if (!HasTelevision || tvScreenMaterial == null) return;
            Texture2D texture = !TvIsOn ? tvScreenOff : Mathf.Sin(time * 13f) > .05f ? tvReporterOpen : tvReporterClosed;
            if (tvScreenMaterial.mainTexture != texture) tvScreenMaterial.mainTexture = texture;
        }

        private static Texture2D CreateTvTexture(bool on, bool mouthOpen)
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[w * h];
            if (!on)
            {
                for (int y = 0; y < h; y++)
                {
                    float vy = y / (float)h;
                    for (int x = 0; x < w; x++)
                    {
                        float vx = x / (float)w;
                        float sheen = Mathf.Exp(-((vx - .32f) * (vx - .32f) * 6f + (vy - .68f) * (vy - .68f) * 10f)) * .05f;
                        px[y * w + x] = new Color(.065f + sheen, .072f + sheen, .088f + sheen, 1f);
                    }
                }
                tex.SetPixels(px);
                tex.Apply(false, true);
                return tex;
            }

            Color studioTop = new Color(18f / 255f, 36f / 255f, 68f / 255f, 1f);
            Color studioBot = new Color(36f / 255f, 66f / 255f, 108f / 255f, 1f);
            Color studioGlow = new Color(72f / 255f, 128f / 255f, 188f / 255f, 1f);
            Color suitDark = new Color(28f / 255f, 36f / 255f, 52f / 255f, 1f);
            Color suitLight = new Color(52f / 255f, 64f / 255f, 88f / 255f, 1f);
            Color shirt = new Color(240f / 255f, 244f / 255f, 250f / 255f, 1f);
            Color shirtShade = new Color(206f / 255f, 214f / 255f, 226f / 255f, 1f);
            Color tie = new Color(184f / 255f, 38f / 255f, 44f / 255f, 1f);
            Color tieLight = new Color(220f / 255f, 74f / 255f, 78f / 255f, 1f);
            Color skin = new Color(234f / 255f, 192f / 255f, 160f / 255f, 1f);
            Color skinShade = new Color(192f / 255f, 144f / 255f, 114f / 255f, 1f);
            Color skinWarm = new Color(224f / 255f, 158f / 255f, 134f / 255f, 1f);
            Color skinLight = new Color(246f / 255f, 212f / 255f, 184f / 255f, 1f);
            Color hair = new Color(38f / 255f, 30f / 255f, 28f / 255f, 1f);
            Color hairSheen = new Color(78f / 255f, 64f / 255f, 58f / 255f, 1f);
            Color lip = new Color(182f / 255f, 110f / 255f, 102f / 255f, 1f);
            Color mouthDark = new Color(64f / 255f, 26f / 255f, 28f / 255f, 1f);
            Color bannerRed = new Color(186f / 255f, 30f / 255f, 36f / 255f, 1f);
            Color bannerDark = new Color(128f / 255f, 20f / 255f, 26f / 255f, 1f);

            const float ax = .44f; // Anchor horizontal center (leaves right side for emergency alert monitor)
            for (int y = 0; y < h; y++)
            {
                float v = (y + .5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (x + .5f) / w;
                    // 1. Newsroom studio backdrop with soft radial light & subtle horizontal broadcast lines.
                    Color c = Color.Lerp(studioBot, studioTop, v);
                    float glow = SoftDisk(u, v, .44f, .62f, .42f, .46f);
                    c = Color.Lerp(c, studioGlow, glow * .32f);
                    float scanBand = .5f + .5f * Mathf.Sin(v * 48f);
                    c = Color.Lerp(c, studioGlow, scanBand * .035f);

                    // 2. Right-side emergency alert inset panel (coastal map + warning pulse).
                    if (u >= .69f && u <= .95f && v >= .34f && v <= .84f)
                    {
                        bool border = u < .70f || u > .94f || v < .355f || v > .825f;
                        Color panel = new Color(24f / 255f, 52f / 255f, 84f / 255f, 1f);
                        float land = SoftDisk(u, v, .86f, .52f, .10f, .14f);
                        panel = Color.Lerp(panel, new Color(46f / 255f, 92f / 255f, 96f / 255f, 1f), SStep(.2f, .5f, land));
                        float pulseOuter = SoftRing(u, v, .82f, .58f, .062f, .012f);
                        float pulseInner = SoftDisk(u, v, .82f, .58f, .026f, .042f);
                        panel = Color.Lerp(panel, new Color(235f / 255f, 64f / 255f, 58f / 255f, 1f), Mathf.Clamp01(pulseOuter * .85f + pulseInner));
                        c = border ? new Color(148f / 255f, 198f / 255f, 238f / 255f, 1f) : panel;
                    }

                    // 3. Human news anchor bust portrait.
                    float dx = u - ax;
                    // Draw neck FIRST (behind shirt collar & suit) as a clean tapered column with under-chin shadow.
                    float neckHalfW = Mathf.Lerp(.039f, .033f, Mathf.InverseLerp(.36f, .50f, v));
                    float neckMask = (1f - SStep(neckHalfW - .005f, neckHalfW + .004f, Mathf.Abs(dx)))
                        * SStep(.35f, .38f, v) * SStep(.53f, .49f, v);
                    if (neckMask > .001f)
                    {
                        float chinShadow = SStep(.43f, .495f, v) * (1f - SStep(.012f, .044f, Mathf.Abs(dx)));
                        float sideShade = SStep(.015f, .038f, Mathf.Abs(dx));
                        Color nc = Color.Lerp(skin, skinShade, Mathf.Clamp01(.16f + chinShadow * .62f + sideShade * .32f));
                        c = Color.Lerp(c, nc, neckMask);
                    }

                    // Shoulders, tailored suit jacket, crisp shirt collar & crimson tie drawn cleanly OVER the neck base.
                    float shoulderMask = SmoothEllipse(dx, v - .20f, .228f, .242f);
                    if (shoulderMask > .001f)
                    {
                        float suitGrad = Mathf.Clamp01(.5f - dx * 2.2f + (v - .20f) * 1.4f);
                        Color sc = Color.Lerp(suitDark, suitLight, suitGrad * .65f);
                        // White V-neck dress shirt opening.
                        float vHalfW = Mathf.Lerp(.010f, .062f, Mathf.InverseLerp(.18f, .425f, v));
                        float shirtMask = (1f - SStep(vHalfW - .005f, vHalfW + .004f, Mathf.Abs(dx)))
                            * SStep(.17f, .20f, v) * SStep(.44f, .41f, v);
                        // Angled white shirt collar flaps hugging the base of the neck.
                        float collarLeft = SmoothEllipse((dx + .026f) * .85f + (v - .418f) * .45f, (v - .418f) * .85f - (dx + .026f) * .45f, .026f, .016f);
                        float collarRight = SmoothEllipse((dx - .026f) * .85f - (v - .418f) * .45f, (v - .418f) * .85f + (dx - .026f) * .45f, .026f, .016f);
                        float collarMask = Mathf.Clamp01(collarLeft + collarRight) * SStep(.38f, .40f, v);
                        float combinedShirt = Mathf.Clamp01(shirtMask + collarMask);
                        if (combinedShirt > .001f)
                        {
                            Color sh = Color.Lerp(shirtShade, shirt, SStep(.055f, .005f, Mathf.Abs(dx)));
                            sc = Color.Lerp(sc, sh, combinedShirt);
                            // Crimson tie + neatly tucked knot at the collar V.
                            float tieW = Mathf.Lerp(.021f, .012f, Mathf.InverseLerp(.18f, .385f, v));
                            float tieMask = (1f - SStep(tieW - .004f, tieW + .004f, Mathf.Abs(dx)))
                                * SStep(.17f, .195f, v) * SStep(.40f, .375f, v);
                            float knotMask = SmoothEllipse(dx, v - .392f, .015f, .019f);
                            float tm = Mathf.Clamp01(tieMask + knotMask);
                            Color tc = Color.Lerp(tie, tieLight, Mathf.Clamp01(.4f - dx * 18f));
                            sc = Color.Lerp(sc, tc, tm);
                        }
                        // Subtle suit lapel edges flanking the white shirt.
                        float lapelDist = Mathf.Abs(Mathf.Abs(dx) - (vHalfW + .014f));
                        float lapelMask = (1f - SStep(.008f, .016f, lapelDist)) * SStep(.22f, .25f, v) * SStep(.44f, .40f, v);
                        sc = Color.Lerp(sc, suitLight, lapelMask * .42f);
                        c = Color.Lerp(c, sc, shoulderMask);
                    }

                    // Back hair silhouette behind ears.
                    float backHairMask = SmoothEllipse(dx, v - .685f, .112f, .175f);
                    if (backHairMask > .001f) c = Color.Lerp(c, hair, backHairMask);

                    // Ears.
                    float earMask = SmoothEllipse(Mathf.Abs(dx) - .094f, v - .62f, .018f, .036f);
                    if (earMask > .001f) c = Color.Lerp(c, Color.Lerp(skin, skinShade, .35f), earMask);

                    // Oval human head with slightly tapered jawline.
                    float jawTaper = v < .62f ? Mathf.Lerp(.82f, 1f, Mathf.InverseLerp(.46f, .62f, v)) : 1f;
                    float headMask = SmoothEllipse(dx / jawTaper, v - .645f, .094f, .168f);
                    if (headMask > .001f)
                    {
                        float keyLight = Mathf.Clamp01(.55f - dx * 3.8f + (v - .62f) * 1.6f);
                        Color fc = Color.Lerp(skinShade, skin, SStep(.12f, .72f, keyLight));
                        fc = Color.Lerp(fc, skinLight, SoftDisk(dx, v - .68f, -.025f, .03f, .055f, .08f) * .35f);
                        fc = Color.Lerp(fc, skinWarm, SoftDisk(Mathf.Abs(dx), v, .052f, .595f, .032f, .032f) * .28f);
                        fc = Color.Lerp(fc, skinLight, SoftDisk(dx, v, 0f, .635f, .012f, .048f) * .34f);
                        fc = Color.Lerp(fc, skinShade, SoftDisk(dx, v, .012f, .592f, .018f, .016f) * .42f);

                        // Arched eyebrows.
                        float sdx = Mathf.Abs(dx);
                        float browT = Mathf.InverseLerp(.018f, .070f, sdx);
                        if (browT > 0f && browT < 1f)
                        {
                            float by = .702f + Mathf.Sin(browT * Mathf.PI) * .011f - browT * .005f;
                            float bd = Mathf.Abs(v - by) / Mathf.Lerp(.008f, .004f, browT);
                            float bm = (1f - SStep(.4f, 1.1f, bd)) * SStep(0f, .2f, browT) * SStep(1f, .8f, browT);
                            fc = Color.Lerp(fc, hair, bm * .85f);
                        }

                        // Almond eyes with sclera, dark brown iris, pupil, catchlight, and upper lash.
                        float eyeCx = .040f, eyeCy = .658f, eyeRx = .024f, eyeRy = .017f;
                        float ex = (sdx - eyeCx) / eyeRx;
                        float ey = (v - eyeCy) / eyeRy;
                        if (Mathf.Abs(ex) < 1.15f)
                        {
                            float lim = Mathf.Sqrt(Mathf.Max(0f, 1f - ex * ex));
                            float eyeOpen = SStep(.12f, -.12f, ey - lim) * SStep(-.12f, .12f, ey + lim * .85f)
                                * SStep(1.04f, .90f, Mathf.Abs(ex));
                            if (eyeOpen > .001f)
                            {
                                Color ec = new Color(.95f, .95f, .93f, 1f);
                                float id = Mathf.Sqrt((sdx - eyeCx) * (sdx - eyeCx) + (v - eyeCy) * (v - eyeCy) * .45f);
                                float irisM = 1f - SStep(.0095f, .0125f, id);
                                Color ic = Color.Lerp(new Color(.34f, .23f, .18f, 1f), new Color(.14f, .11f, .10f, 1f), Mathf.Clamp01(id / .012f));
                                float pupilM = 1f - SStep(.004f, .006f, id);
                                ic = Color.Lerp(ic, new Color(.08f, .07f, .07f, 1f), pupilM);
                                float spec = 1f - SStep(.0025f, .0055f, Mathf.Sqrt((sdx - eyeCx - .003f) * (sdx - eyeCx - .003f) + (v - eyeCy - .005f) * (v - eyeCy - .005f)));
                                ic = Color.Lerp(ic, Color.white, spec * .9f);
                                ec = Color.Lerp(ec, ic, irisM);
                                fc = Color.Lerp(fc, ec, eyeOpen);
                            }
                            float lashD = Mathf.Abs(v - (eyeCy + lim * eyeRy)) / .0055f;
                            float lashM = (1f - SStep(.3f, 1.1f, lashD)) * SStep(1.06f, .82f, Mathf.Abs(ex));
                            fc = Color.Lerp(fc, hair, lashM * .9f);
                        }

                        // Speaking / neutral mouth.
                        if (mouthOpen)
                        {
                            float mouthRim = SmoothEllipse(dx, v - .540f, .031f, .022f);
                            float mouthCav = SmoothEllipse(dx, v - .540f, .023f, .015f);
                            fc = Color.Lerp(fc, lip, mouthRim * .75f);
                            if (mouthCav > .001f)
                            {
                                Color mc = mouthDark;
                                float teethM = SStep(.544f, .550f, v) * (1f - SStep(.014f, .020f, Mathf.Abs(dx)));
                                mc = Color.Lerp(mc, shirt, teethM * .75f);
                                fc = Color.Lerp(fc, mc, mouthCav);
                            }
                        }
                        else
                        {
                            float lipM = SmoothEllipse(dx, v - .542f, .032f, .011f);
                            fc = Color.Lerp(fc, lip, lipM * .68f);
                            float partD = Mathf.Abs(v - .542f) / .0032f;
                            float partM = (1f - SStep(.2f, 1.1f, partD)) * (1f - SStep(.024f, .032f, Mathf.Abs(dx)));
                            fc = Color.Lerp(fc, mouthDark, partM * .65f);
                        }

                        c = Color.Lerp(c, fc, headMask);
                    }

                    // Layered parted top hair + swept bangs + soft studio sheen.
                    float bangsCut = .742f + Mathf.Sin((dx + .04f) * 26f) * .014f - (dx > -.02f ? (dx + .02f) * .18f : 0f);
                    float topHair = SmoothEllipse(dx, v - .735f, .106f, .125f) * SStep(bangsCut - .018f, bangsCut + .012f, v);
                    float sideHairL = SmoothEllipse(dx + .094f, v - .695f, .024f, .078f);
                    float sideHairR = SmoothEllipse(dx - .094f, v - .695f, .024f, .078f);
                    float hairM = Mathf.Clamp01(topHair + sideHairL * .85f + sideHairR * .85f);
                    if (hairM > .001f)
                    {
                        float sheen = SoftDisk(dx, v, -.032f, .795f, .048f, .028f);
                        c = Color.Lerp(c, Color.Lerp(hair, hairSheen, sheen * .7f), hairM);
                    }

                    // 4. News desk foreground + breaking-news lower-third ticker + LIVE badge.
                    if (v < .24f)
                    {
                        if (v >= .185f)
                        {
                            float deskEdge = SStep(.24f, .225f, v);
                            Color deskCol = Color.Lerp(new Color(.11f, .14f, .20f, 1f), new Color(.28f, .38f, .52f, 1f),
                                SStep(.21f, .238f, v));
                            c = Color.Lerp(c, deskCol, deskEdge);
                        }
                        else
                        {
                            bool subBar = v < .055f;
                            c = subBar ? bannerDark : Color.Lerp(bannerDark, bannerRed, Mathf.Clamp01(u * .7f + .3f));
                            if (v > .172f) c = new Color(.96f, .96f, .98f, 1f);
                            if (v > .085f && v < .140f && u > .05f && u < .78f)
                            {
                                bool gap = (u > .18f && u < .205f) || (u > .42f && u < .445f) || (u > .62f && u < .645f);
                                if (!gap) c = new Color(.96f, .97f, .99f, 1f);
                            }
                        }
                    }

                    // Top-left red LIVE indicator pill.
                    if (u >= .04f && u <= .21f && v >= .83f && v <= .94f)
                    {
                        c = bannerRed;
                        float dot = SoftDisk(u, v, .075f, .885f, .014f, .025f);
                        c = Color.Lerp(c, Color.white, dot);
                        if (u > .105f && u < .185f && v > .865f && v < .905f) c = Color.white;
                    }

                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;

            static float SStep(float edge0, float edge1, float x)
            {
                float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
                return t * t * (3f - 2f * t);
            }

            static float SmoothEllipse(float dx, float dy, float rx, float ry)
            {
                float d = Mathf.Sqrt((dx / rx) * (dx / rx) + (dy / ry) * (dy / ry));
                return 1f - SStep(.92f, 1.04f, d);
            }

            static float SoftDisk(float x, float y, float cx, float cy, float rx, float ry)
            {
                float d = Mathf.Sqrt(((x - cx) / rx) * ((x - cx) / rx) + ((y - cy) / ry) * ((y - cy) / ry));
                return 1f - SStep(0f, 1f, d);
            }

            static float SoftRing(float x, float y, float cx, float cy, float r, float thickness)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + ((y - cy) * (9f / 16f)) * ((y - cy) * (9f / 16f)));
                return 1f - SStep(thickness * .3f, thickness, Mathf.Abs(d - r));
            }
        }

        internal void SetBeaconVisible(bool visible)
        {
            if (rescueBeacon != null && rescueBeacon.activeSelf != visible)
                rescueBeacon.SetActive(visible);
        }

        internal void AdvanceInteractions(float dt, EncounterSession session)
        {
            if (dt <= 0f) return;
            bool moved = false;
            foreach (var door in buildingDoors)
            {
                if (!door.IsMoving) continue;
                bool wasBlocked = door.Blocked;
                if (!door.Advance(dt, session))
                {
                    if (!wasBlocked && (door.Target - session.Player.transform.position).sqrMagnitude < InteractionReach * InteractionReach)
                        session.ShowInteractionTooltip("문이 걸렸습니다. 문에서 한 걸음 물러나세요.");
                    continue;
                }
                moved = true;
                if (!door.IsMoving) session.Audio.PlayDoorThud(door.Target);
            }
            foreach (var prop in movableProps) moved |= prop.Advance(dt, session);
            foreach (var container in weaponContainers)
                if (container.Advance(dt) && container.ClosePrompt != null) session.Audio.PlayDoorThud(container.Target);
            if (moved) Physics.SyncTransforms();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            UpdateTvScreen(Time.time);
            if (fireSites.Count == 0) return;
            Camera cam = Camera.main;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            float t = Time.time;
            for (int i = 0; i < fireSites.Count; i++)
            {
                var site = fireSites[i];
                if (site.Root == null || site.Mesh == null) continue;
                Vector3 localRight = site.Root.InverseTransformDirection(camRight);
                Vector3 localUp = site.Root.InverseTransformDirection(camUp);
                float sc = site.Scale;
                // Write soft billboard flame puffs (0..FirePuffCount-1) and rising smoke puffs.
                for (int p = 0; p < TotalPuffs; p++)
                {
                    bool isFire = p < FirePuffCount;
                    float speed = isFire ? 1.15f : .34f;
                    float offset = (p / (float)(isFire ? FirePuffCount : SmokePuffCount)) + site.Phase * .17f;
                    float age = Mathf.Repeat(t * speed + offset, 1f);
                    float seed = p * 2.31f + site.Phase;
                    float sway = Mathf.Sin(age * 5.2f + seed) * (isFire ? .16f : .42f) * sc;
                    float swayZ = Mathf.Cos(age * 4.1f + seed) * (isFire ? .16f : .36f) * sc;
                    float height = isFire ? (.15f + age * 1.15f) * sc : (.55f + age * 3.4f) * sc;
                    Vector3 center = new Vector3(sway, height, swayZ);
                    float half = (isFire ? Mathf.Lerp(.34f, .10f, age) : Mathf.Lerp(.38f, 1.05f, age)) * sc;
                    float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, isFire ? .15f : .22f, age));
                    float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(isFire ? .45f : .55f, 1f, age));
                    float alpha = fadeIn * fadeOut * (isFire ? .82f : .38f);
                    Color col = isFire
                        ? Color.Lerp(new Color(1f, .78f, .22f, alpha), new Color(.90f, .20f, .05f, alpha), age)
                        : Color.Lerp(new Color(.15f, .15f, .17f, alpha), new Color(.30f, .30f, .33f, alpha), age);
                    Color32 c32 = col;
                    int vi = p * 4;
                    Vector3 r = localRight * half;
                    Vector3 u = localUp * half;
                    site.Verts[vi] = center - r - u;
                    site.Verts[vi + 1] = center + r - u;
                    site.Verts[vi + 2] = center + r + u;
                    site.Verts[vi + 3] = center - r + u;
                    site.Colors[vi] = site.Colors[vi + 1] = site.Colors[vi + 2] = site.Colors[vi + 3] = c32;
                }
                site.Mesh.vertices = site.Verts;
                site.Mesh.colors32 = site.Colors;
                if (site.FireLight != null)
                {
                    float flicker = .86f + .24f * Mathf.Sin(t * 11f + site.Phase) * Mathf.Cos(t * 7.3f + site.Phase * 1.7f);
                    site.FireLight.intensity = (1.8f + .8f * flicker) * Mathf.Clamp(sc, .75f, 1.8f);
                }
            }
        }

        private void BuildFurniture(WeaponController weapons)
        {
            bool startingHouse = activeTheme == Theme.SeasidePromenade;
            IReadOnlyList<WeaponSettings> firearms = weapons != null ? weapons.Firearms : System.Array.Empty<WeaponSettings>();
            if (startingHouse)
            {
                Transform suite = hotelFloors[HotelFloors - 1];
                Vector3 suiteOrigin = suite.position;
                var chest = Place(suite, chestBase, suiteOrigin + new Vector3(-7.45f, 0f, 4.55f),
                    new Vector3(1.2f, .70f, .74f), "House chest");
                var lid = Place(chest.transform, chestLid, chest.transform.TransformPoint(ArenaModels.ContainerLidHinge(true)),
                    name: "House chest lid").transform;
                AddSupplyContainer(chest, lid, false, "상자 열기", new Vector3(0f, .78f, .04f),
                    batteryMesh, InventoryItem.Battery);

                var desk = Place(suite, deskBase, suiteOrigin + new Vector3(-2.35f, 0f, 5.45f),
                    new Vector3(1.53f, .93f, .86f), "House desk", suiteMaterials);
                desk.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                var drawer = Place(desk.transform, deskDrawer, desk.transform.position, name: "House desk drawer", material: suiteMaterials).transform;
                drawer.localRotation = Quaternion.identity;
                AddSupplyContainer(desk, drawer, true, "서랍 열기", new Vector3(0f, .89f, .29f),
                    decoyMesh, InventoryItem.Decoy);
                SuitePhone = Place(desk.transform, ArenaModels.Smartphone(),
                    desk.transform.TransformPoint(new Vector3(.58f, .956f, .31f)), name: "501 Smartphone").transform;
                SuitePhone.rotation = Quaternion.Euler(90f, 90f, 0f);
                PlaceFlashlight(desk.transform.TransformPoint(new Vector3(-.40f, .96f, .04f)), suite);
                PlaceLooseSupply(suite, desk.transform.TransformPoint(new Vector3(.35f, .96f, -.13f)), InventoryItem.RoomKey);
                PlaceLooseSupply(suite, desk.transform.TransformPoint(new Vector3(.07f, .96f, .05f)), InventoryItem.Brochure);
                // Keep the central aisle, balcony opening and both door sweeps clear.
                PlaceLooseSupply(suite, suiteOrigin + new Vector3(-2.20f, .014f, 7.56f), InventoryItem.Bag);
                PlaceLooseSupply(suite, suiteOrigin + new Vector3(-2.44f, .014f, 6.72f), InventoryItem.Cap);
                PlaceLooseSupply(suite, suiteOrigin + new Vector3(-2.10f, .014f, 1.91f), InventoryItem.Shoes);
                PlaceLooseSupply(suite, suiteOrigin + new Vector3(-2.83f, .014f, 7.56f), InventoryItem.Outfit);
                PlaceLooseSupply(suite, suiteOrigin + new Vector3(-4.26f, 0f, 4.85f), InventoryItem.Cloth);
                Transform lobby = hotelFloors[0];
                PlaceLooseSupply(lobby, lobby.position + new Vector3(-2.90f, .37f, 2.15f), InventoryItem.Bag);
                PlaceFlashlight(lobby.position + new Vector3(-3.96f, 1.15f, -2.24f), lobby, "Lobby flashlight");
                PlaceLooseSupply(lobby, lobby.position + new Vector3(-4.47f, 1.11f, -2.30f), InventoryItem.Medkit);

                var bedObject = Place(suite, bed, suiteOrigin + new Vector3(-5.65f, 0f, 6.20f),
                    new Vector3(2.1f, .8f, 3.25f), material: suiteMaterials);
                Mesh remote = ArenaModels.TvRemote();
                districtMeshes.Add(remote);
                Remote = Place(bedObject.transform, remote, bedObject.transform.position, name: "501 TV Remote").transform;
                ReturnRemote();
                var headboard = bedObject.AddComponent<BoxCollider>();
                headboard.center = new Vector3(0f, .70f, 1.58f);
                headboard.size = new Vector3(2.1f, 1.36f, .22f);
                var blanket = new ArenaModels.BedBlanket();
                districtMeshes.Add(blanket.Mesh);
                Place(bedObject.transform, blanket.Mesh, bedObject.transform.position, name: "Bed blanket", material: suiteMaterials);
                restSpots.Add(new RestSpot(bedObject.transform, new Vector3(0f, 1.32f, .30f),
                    new Vector3(.72f, .97f, 0f), new Vector3(1.65f, 1.035f, .1f), true,
                    new Vector3(.96f, 1.30f, .15f), Vector3.right, blanket));

                var chairObject = Place(suite, chair, suiteOrigin + new Vector3(-3.04f, 0f, 5.45f),
                    new Vector3(.58f, .55f, .59f), material: suiteMaterials);
                chairObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                var backCollider = chairObject.AddComponent<BoxCollider>();
                backCollider.center = new Vector3(0f, .80f, -.245f);
                backCollider.size = new Vector3(.55f, .49f, .09f);
                restSpots.Add(new RestSpot(chairObject.transform, new Vector3(0f, .91f, -.04f),
                    new Vector3(0f, .69f, .16f), new Vector3(0f, 1.035f, -.92f), false));
                var tvObject = Place(suite, tv, suiteOrigin + new Vector3(-4.85f, 0f, 1.78f),
                    new Vector3(1.38f, .48f, .44f), name: "House television", material: suiteMaterials);
                var screenCollider = tvObject.AddComponent<BoxCollider>();
                screenCollider.center = Vector3.up * .96f;
                screenCollider.size = new Vector3(1.24f, .72f, .08f);
                TvScreenCenter = tvObject.transform.position + new Vector3(0f, .96f, .06f);
                TvButtonTarget = tvObject.transform.position + new Vector3(.55f, .61f, .081f);
                var screenQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screenQuad.name = "TV broadcast screen";
                Destroy(screenQuad.GetComponent<Collider>());
                screenQuad.transform.SetParent(tvObject.transform, false);
                screenQuad.transform.SetLocalPositionAndRotation(new Vector3(0f, .96f, .048f), Quaternion.Euler(0f, 180f, 0f));
                screenQuad.transform.localScale = new Vector3(1.12f, .60f, 1f);
                tvRenderer = screenQuad.GetComponent<Renderer>();
                if (tvScreenMaterial == null)
                {
                    tvScreenMaterial = new Material(Resources.Load<Material>("HotelTelevision"));
                    tvReporterOpen = CreateTvTexture(true, true);
                    tvReporterClosed = CreateTvTexture(true, false);
                    tvScreenOff = CreateTvTexture(false, false);
                }
                tvRenderer.sharedMaterial = tvScreenMaterial;
                SetTvOn(false);
                BuildHotelRoom();
            }

            if (!startingHouse)
            {
                startKit = new GameObject("Arrival supplies").transform;
                startKit.SetParent(districtRoot, false);
                PlaceFlashlight(new Vector3(-.55f, .14f, 0f), startKit);
                PlaceLooseSupply(startKit, new Vector3(.55f, .12f, 0f), InventoryItem.Medkit);
            }
            // Place the club out on the ruined street inside a searchable wooden chest, away from the starting house.
            if (weapons != null && weapons.Club != null)
            {
                Vector3 clubSpot = FindOpenStreetSpot(At(7.15f, 0f, 16.2f), .8f);
                var clubBox = Place(districtRoot, streetChestBase, clubSpot, new Vector3(1.2f, .70f, .74f), "Street club chest");
                var clubLid = Place(clubBox.transform, streetChestLid, clubBox.transform.TransformPoint(ArenaModels.ContainerLidHinge(true)),
                    name: "Street club chest lid").transform;
                AddContainer(clubBox, clubLid, false, "상자 열기", new Vector3(0f, .78f, .04f), weapons.Club, weapons, 22f);
            }

            // Place all firearms out in the deeper city streets so early gameplay focuses on fleeing and melee.
            int firstBin = Random.Range(0, Mathf.Max(1, firearms.Count));
            for (int index = 0; index < firearms.Count; index++)
            {
                int site = (firstBin + index) % firearms.Count;
                Vector3 position = site switch
                {
                    0 => At(-StreetSpacing * 1.35f, 0f, StreetSpacing * 1.05f),
                    1 => At(StreetSpacing * 1.35f, 0f, -StreetSpacing * 1.05f),
                    2 => At(-StreetSpacing * 1.45f, 0f, -StreetSpacing * 1.20f),
                    _ => At(StreetSpacing * 1.45f, 0f, StreetSpacing * 1.15f + (site - 3) * 3f)
                };
                var item = Place(districtRoot, binBase, position, new Vector3(.87f, 1.05f, .78f), $"Street bin {index + 1}");
                var lid = Place(item.transform, binLid, item.transform.TransformPoint(ArenaModels.ContainerLidHinge(false)),
                    name: $"Street bin {index + 1} lid").transform;
                AddContainer(item, lid, false, "쓰레기통 열기", new Vector3(0f, 1.13f, .06f), firearms[index], weapons, lightLid: true);
            }
        }

        private void BuildHotelRoom()
        {
            var roomCover = new List<Bounds>();
            Vector3 half = startingHouseInterior.extents;
            var room = ArenaModels.HotelRoom(new Vector2(half.x, half.z), roomCover);
            districtMeshes.Add(room);
            Transform suite = hotelFloors[HotelFloors - 1];
            var interior = Place(suite, room, suite.position, material: suiteMaterials);
            AddBoxCover(interior, roomCover);
            PlaceSuiteWardrobe(suite);
            PlaceSuiteLight(suite, half);
            var plaque = ArenaModels.HotelEntryPlaque();
            districtMeshes.Add(plaque);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = startingHousePosition + new Vector3(0f, 2.79f, side * (half.z + 2.193f));
                var entry = Place(hotelFloors[0], plaque, center, name: "Seaview Hotel sign");
                entry.transform.rotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f);
            }
        }

        private void PlaceSuiteWardrobe(Transform suite)
        {
            Mesh body = ArenaModels.SuiteWardrobe();
            Mesh door = ArenaModels.SuiteWardrobeDoor();
            districtMeshes.Add(body);
            districtMeshes.Add(door);
            var wardrobe = Place(suite, body, suite.position + new Vector3(-2.30f, 0f, 3.25f),
                new Vector3(.74f, 2.08f, 1.48f), material: suiteMaterials);
            var panel = Place(wardrobe.transform, door, wardrobe.transform.position + new Vector3(-.37f, 0f, -.69f), material: suiteMaterials);
            weaponContainers.Add(new WeaponContainer(null, wardrobe, panel.transform, false,
                new Vector3(-.48f, 1.09f, .54f), "옷장 열기", null, doorSwing: -94f, closePrompt: "옷장 닫기"));
        }

        private void PlaceSuiteLight(Transform suite, Vector3 hotelHalfSize)
        {
            const float h = ArenaModels.HotelStoreyHeight;
            Vector3 roomMin = new Vector3(-hotelHalfSize.x + .31f, 0f, ArenaModels.HotelCorridorHalf + .08f);
            Vector3 roomMax = new Vector3(ArenaModels.HotelRoomSplitX - .08f, h, hotelHalfSize.z - .31f);
            var bounds = new Bounds();
            bounds.SetMinMax(suite.position + roomMin, suite.position + roomMax);
            var pose = new Pose(suite.position + new Vector3(-3.76f, 1.24f, ArenaModels.HotelCorridorHalf + .10f), Quaternion.identity);
            var control = Place(suite, ArenaModels.LightSwitch, pose.position, name: "501 room light switch");
            startingRoomLight = new BuildingLight(bounds, new Vector3(bounds.center.x, bounds.max.y - .48f, bounds.center.z),
                true, control.transform, control.GetComponent<MeshFilter>(), new[] { pose }, true, this);
            buildingLights.Add(startingRoomLight);
        }

        private void PlaceLooseSupply(Transform parent, Vector3 position, InventoryItem item)
        {
            Mesh mesh = item switch
            {
                InventoryItem.Battery => batteryMesh,
                InventoryItem.Medkit => medkitMesh,
                InventoryItem.Decoy => decoyMesh,
                _ => null
            };
            if (mesh == null)
            {
                mesh = ArenaModels.HotelLoot(item);
                districtMeshes.Add(mesh);
            }
            string name = SurvivorInventory.Name(item);
            var visual = Place(parent, mesh, position, name: $"Loot - {name}").GetComponent<MeshFilter>();
            var pickable = new PickableItem(name, visual.transform, mesh.bounds.center, visual,
                session => session.CollectInventoryItem(item));
            pickables.Add(pickable);
            looseSupplies.Add(pickable);
        }

        private void AddSupplyContainer(GameObject item, Transform movingPart, bool isDrawer, string prompt, Vector3 point,
            Mesh supplyMesh, InventoryItem supply)
        {
            string itemName = SurvivorInventory.Name(supply);
            Transform lootParent = isDrawer ? movingPart : item.transform;
            var loot = Place(lootParent, supplyMesh, lootParent.TransformPoint(point), name: $"Loot - {itemName}").transform;
            loot.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var filter = loot.GetComponent<MeshFilter>();
            var pickable = new PickableItem(itemName, lootParent, point, filter,
                session => session.CollectInventoryItem(supply), revealed: false);
            pickables.Add(pickable);
            Vector3 interactTarget = isDrawer ? new Vector3(0f, .74f, .47f) : point;
            weaponContainers.Add(new WeaponContainer(null, item, movingPart, isDrawer, interactTarget, prompt, pickable));
        }

        private void AddContainer(GameObject item, Transform movingPart, bool isDrawer, string prompt, Vector3 point,
            WeaponSettings weapon, WeaponController weapons, float lootYaw = 35f, bool lightLid = false)
        {
            Transform lootParent = isDrawer ? movingPart : item.transform;
            PickableItem pickable = null;
            if (weapon != null)
            {
                var mesh = ArenaModels.Weapon(weapons.ModelFor(weapon));
                var loot = Place(lootParent, mesh, lootParent.TransformPoint(point), name: $"Loot - {weapon.displayName}").transform;
                loot.localRotation = Quaternion.Euler(0f, lootYaw, 0f);
                loot.localScale = Vector3.one * .88f;
                loot.localPosition -= loot.localRotation * (mesh.bounds.center * .88f);
                var filter = loot.GetComponent<MeshFilter>();
                var captured = weapon;
                pickable = new PickableItem(WeaponController.WeaponName(weapons.ModelFor(weapon)), lootParent, point, filter,
                    session => session.Weapons != null && session.Weapons.TryAcquire(captured), revealed: false);
                pickables.Add(pickable);
            }
            Vector3 interactTarget = isDrawer ? new Vector3(0f, .74f, .47f) : point;
            weaponContainers.Add(new WeaponContainer(weapon, item, movingPart, isDrawer, interactTarget, prompt, pickable, lightLid: lightLid));
        }

        private void PlaceClub(Vector3 position, WeaponController weapons)
        {
            if (weapons == null || weapons.Club == null) return;
            var mesh = ArenaModels.Weapon(WeaponSettings.WeaponModel.Club);
            var item = Place(districtRoot, mesh, position, name: "Loot - Club");
            item.transform.rotation = Quaternion.Euler(0f, 38f, 82f);
            item.transform.position -= item.transform.rotation * mesh.bounds.center;
            var club = weapons.Club;
            clubPickup = new PickableItem("몽둥이", item.transform, mesh.bounds.center,
                item.GetComponent<MeshFilter>(), session => session.Weapons != null && session.Weapons.TryAcquire(club));
            pickables.Add(clubPickup);
        }

        private void PlaceFlashlight(Vector3 position, Transform parent = null, string name = "Loot - Flashlight")
        {
            var item = Place(parent != null ? parent : districtRoot, ArenaModels.Flashlight, position, name: name);
            item.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
            var pickup = new PickableItem("손전등", item.transform, Vector3.zero,
                item.GetComponent<MeshFilter>(), session =>
                {
                    if (!session.Vision.TryAcquireFlashlight()) return false;
                    foreach (var alternate in flashlightPickups) alternate.SetState(true, false);
                    return true;
                });
            flashlightPickups.Add(pickup);
            pickables.Add(pickup);
        }

        internal void ResetWeaponContainers()
        {
            foreach (var container in weaponContainers) container.SetOpen(false, instant: true);
            foreach (var flashlight in flashlightPickups) flashlight.Reset(true);
            clubPickup?.Reset(true);
            foreach (var item in looseSupplies) item.Reset(true);
            foreach (var light in buildingLights) light.Reset(true);
            foreach (var window in buildingWindows) window.Reset();
            foreach (var door in buildingDoors) door.Reset();
            foreach (var gen in powerGenerators) gen.Reset();
            foreach (var prop in movableProps) prop.Reset();
            hotelLightingFeed = activeTheme == Theme.SeasidePromenade;
            SetTvOn(false);
            SetBeaconVisible(false);
        }

        internal void Build(Collider ground, Material material)
        {
            bounds = ground.bounds;
            palette = material;
            var suiteTexture = Resources.Load<Texture2D>("SuiteSurfaces");
            if (palette != null && suiteTexture != null)
            {
                suiteMaterials = new Material(palette) { name = "Suite wood, cloth and metal", mainTexture = suiteTexture };
                suiteMaterials.SetFloat("_Smoothness", .24f);
            }
            coverLayer = LayerMask.NameToLayer("ArenaCover");
            lamp = Keep(ArenaModels.StreetLight());
            tree = Keep(ArenaModels.ParkTree());
            planter = Keep(ArenaModels.Planter());
            bench = Keep(ArenaModels.Bench());
            parasol = Keep(ArenaModels.PromenadeParasol());
            shrub = Keep(ArenaModels.Shrub());
            chestBase = Keep(ArenaModels.SearchableContainerBase(true));
            chestLid = Keep(ArenaModels.SearchableContainerLid(true));
            streetChestBase = Keep(ArenaModels.SearchableContainerBase(true, street: true));
            streetChestLid = Keep(ArenaModels.SearchableContainerLid(true, street: true));
            binBase = Keep(ArenaModels.SearchableContainerBase(false));
            binLid = Keep(ArenaModels.SearchableContainerLid(false));
            deskBase = Keep(ArenaModels.WritingDeskBase());
            deskDrawer = Keep(ArenaModels.DeskDrawer());
            bed = Keep(ArenaModels.Bed());
            chair = Keep(ArenaModels.Chair());
            tv = Keep(ArenaModels.Television());
            deskPhone = Keep(ArenaModels.DeskPhone());
            windowFrameNormal = Keep(ArenaModels.WindowFrame(false));
            windowFrameThick = Keep(ArenaModels.WindowFrame(true));
            windowGlassNormal = Keep(ArenaModels.WindowGlass(false));
            windowGlassThick = Keep(ArenaModels.WindowGlass(true));
            brokenWindowGlass = Keep(ArenaModels.BrokenWindowGlass());
            storeyGlass = Keep(ArenaModels.BuildingGlazing());
            shopDoorMesh = Keep(ArenaModels.BuildingDoor(ArenaModels.ShopDoorWidth));
            shopDoorSurround = Keep(ArenaModels.ShopDoorSurround());
            generatorMesh = Keep(ArenaModels.Generator());
            beaconMesh = Keep(ArenaModels.RescueBeacon());
            batteryMesh = Keep(ArenaModels.BatteryPack());
            medkitMesh = Keep(ArenaModels.Medkit());
            decoyMesh = Keep(ArenaModels.DecoyCan());
            crateMesh = Keep(ArenaModels.MovableCrate());
            cabinetMesh = Keep(ArenaModels.MovableCabinet());
            barrierMesh = Keep(ArenaModels.MovableBarrier());
            for (int shape = 0; shape < brokenProps.Length; shape++)
                brokenProps[shape] = Keep(ArenaModels.BrokenProp(shape));
            BuildParticleMaterial();
            streetSurface = ground as MeshCollider;
            if (streetSurface != null) planeBounds = streetSurface.sharedMesh.bounds;
        }

        internal void SetTheme(Theme theme, WeaponController weapons)
        {
            if (districtRoot != null)
            {
                if (theme == activeTheme) return;
                districtRoot.gameObject.SetActive(false);
                Destroy(districtRoot.gameObject);
                foreach (var mesh in districtMeshes) Destroy(mesh);
                districtMeshes.Clear();
            }

            activeTheme = theme;
            ConfigureSurface();
            StartPosition = At(0, 1f, 0);
            hotelFloors.Clear();
            towerCutaways.Clear();
            hotelCutaway = null;
            activeCutaway = null;
            visibleStoreys = 0;
            tvRenderer = null;
            startingRoomLight = null;
            shelters.Clear();
            mapStructures.Clear();
            mapParks.Clear();
            weaponContainers.Clear();
            pickables.Clear();
            looseSupplies.Clear();
            flashlightPickups.Clear();
            startingRoomDoor = null;
            restSpots.Clear();
            shrubSpots.Clear();
            buildingLights.Clear();
            verticalAccesses.Clear();
            buildingWindows.Clear();
            buildingDoors.Clear();
            powerGenerators.Clear();
            movableProps.Clear();
            multiStoryRoofs.Clear();
            fireSites.Clear();
            rescueBeacon = null;
            districtRoot = new GameObject(ThemeName(theme)).transform;
            districtRoot.SetParent(transform, false);
            shorelineFurniture.Clear();
            pierRoot = null;
            startKit = null;
            BuildOutskirts();
            var outerShops = BuildOuterDistrict();
            Mesh obstacle = null;
            Mesh alternateObstacle = null;
            Mesh glazing = null;
            Mesh lotPaving = null;
            var lotCover = new List<Bounds>();
            var alternateLotCover = new List<Bounds>();
            if (theme == Theme.HarborMarket)
            {
                obstacle = ArenaModels.MarketStall(0, lotCover);
                alternateObstacle = ArenaModels.MarketStall(1, alternateLotCover);
                lotPaving = ArenaModels.HarborPlazaPaving();
                districtMeshes.Add(obstacle);
                districtMeshes.Add(alternateObstacle);
                districtMeshes.Add(lotPaving);
            }
            else if (theme == Theme.BotanicalGarden)
            {
                obstacle = ArenaModels.Greenhouse(lotCover, out glazing);
                lotPaving = ArenaModels.GreenhouseWalkway();
                districtMeshes.Add(obstacle);
                districtMeshes.Add(glazing);
                districtMeshes.Add(lotPaving);
            }

            float centerIndex = (BlocksPerSide - 1) * .5f;
            for (int row = 0; row < BlocksPerSide; row++)
            {
                for (int column = 0; column < BlocksPerSide; column++)
                {
                    int block = row * BlocksPerSide + column;
                    Vector3 center = At((column - centerIndex) * StreetSpacing, 0, (row - centerIndex) * StreetSpacing);
                    Vector3 lampPosition = center - new Vector3(Mathf.Sign(column - centerIndex), 0, Mathf.Sign(row - centerIndex)) * (StreetSpacing * .30f);
                    if ((row + column) % 2 == 0)
                    {
                        bool resortCorner = theme == Theme.SeasidePromenade && block == StartingHouseBlock;
                        Vector3 placedLamp = resortCorner ? center - new Vector3(11.85f, 0f, 11.85f) : lampPosition;
                        var lampObj = Place(districtRoot, lamp, placedLamp, new Vector3(.24f, 2.6f, .24f));
                        // Earthquake damage: lean or topple street lamps across the city.
                        int tiltMode = (row * 3 + column) % 4;
                        if (resortCorner) lampObj.transform.rotation = Quaternion.Euler(-10f, 225f, 8f);
                        else if (tiltMode == 0) lampObj.transform.rotation = Quaternion.Euler(22f, (row * 47) % 360, -14f);
                        else if (tiltMode == 2) lampObj.transform.rotation = Quaternion.Euler(74f, (column * 67) % 360, 10f);
                        else if (tiltMode == 3) lampObj.transform.rotation = Quaternion.Euler(-11f, (block * 31) % 360, 9f);
                    }
                    if ((row + column == BlocksPerSide - 1 && row > 0 && row < BlocksPerSide - 1)
                        || (theme == Theme.BotanicalGarden && row == column && row % 2 == 0))
                    {
                        BuildPark(center, row);
                        continue;
                    }

                    if (obstacle != null && (row + column) % 3 != 1)
                    {
                        var size = new Vector3(7.6f, theme == Theme.BotanicalGarden ? 2.96f : 2.6f, 3f);
                        float angle = row % 2 == 0 ? 0f : 90f;
                        Quaternion rotation = Quaternion.Euler(0, angle, 0);
                        if (lotPaving != null)
                        {
                            var pad = Place(districtRoot, lotPaving, center);
                            pad.transform.rotation = rotation;
                        }
                        Vector3 offset = rotation * new Vector3(0, 0, 3.5f + column % 2);
                        PlaceLot(obstacle, lotCover, center - offset, rotation);
                        PlaceLot(alternateObstacle != null ? alternateObstacle : obstacle,
                            alternateObstacle != null ? alternateLotCover : lotCover, center + offset,
                            rotation * Quaternion.Euler(0f, 180f, 0f));
                        Vector3 footprintSize = angle == 0 ? size : new Vector3(size.z, size.y, size.x);
                        mapStructures.Add(new Bounds(center - offset, footprintSize));
                        mapStructures.Add(new Bounds(center + offset, footprintSize));
                        continue;
                    }

                    var footprint = new Vector3(StreetSpacing * (.40f + .04f * (block % 3)),
                        3.6f + .75f * (block % 4), StreetSpacing * (.39f + .035f * ((block + 1) % 3)));
                    if (row == column % 2 + 1)
                    {
                        footprint.x = (footprint.x - 3.2f) * .5f;
                        Vector3 offset = Vector3.right * (footprint.x * .5f + 1.6f);
                        PlaceBuilding(center - offset, footprint, block, " west");
                        PlaceBuilding(center + offset, footprint, block, " east");
                    }
                    else PlaceBuilding(center, footprint, block, string.Empty);
                }
            }
            // Append after downtown to preserve the original roof chest and interaction order.
            foreach (var shop in outerShops)
                PlaceBuilding(shop.position, new Vector3(14f, 0f, 15f), shop.block, string.Empty);
            BuildEarthquakeRuins();
            if (theme == Theme.HarborMarket) BuildHarborMarketLandmarks();
            if (theme == Theme.BotanicalGarden) BuildRescuePier();
            BuildFurniture(weapons);
            if (hotelFloors.Count > 0)
                hotelCutaway = new StoreyCutaway(startingHouseInterior, hotelFloors);
            BuildRooftopBridgesAndChests();
            hotelCutaway?.CacheRenderers();
            foreach (var tower in towerCutaways) tower.CacheRenderers();
            BuildGeneratorsAndBeacon();
            BuildOutskirtShelters();
            Physics.SyncTransforms();

            void PlaceLot(Mesh mesh, List<Bounds> cover, Vector3 position, Quaternion rotation)
            {
                var lot = Place(districtRoot, mesh, position);
                lot.transform.rotation = rotation;
                AddBoxCover(lot, cover);
                if (glazing == null) return;
                var panes = Place(lot.transform, glazing, position);
                panes.transform.localRotation = Quaternion.identity;
                SetGlazingMaterial(panes);
            }
        }

        private void BuildParticleMaterial()
        {
            if (particleMaterial != null) return;
            const int s = 32;
            softParticleTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                float dy = (y + .5f) / s * 2f - 1f;
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + .5f) / s * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = d * d * (3f - 2f * d);
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            softParticleTex.SetPixels(px);
            softParticleTex.Apply(false, true);
            Shader sh = Shader.Find("Sprites/Default")
                ?? Shader.Find("Universal Render Pipeline/Unlit");
            particleMaterial = new Material(sh);
            particleMaterial.mainTexture = softParticleTex;
            if (particleMaterial.HasProperty("_BaseMap")) particleMaterial.SetTexture("_BaseMap", softParticleTex);
            particleMaterial.renderQueue = 3000;
        }

        private void BuildEarthquakeRuins()
        {
            var rng = new System.Random(Random.Range(0, int.MaxValue));
            float NextRange(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            bool OverlapsAnyBuilding(Vector3 pos, float pad)
            {
                if (ReservedForRoute(pos, pad)) return true;
                // The market arch and the entrances to stairs extend past the lot footprints.
                Vector3 local = pos - bounds.center;
                if (activeTheme == Theme.HarborMarket && Mathf.Abs(local.x - StreetSpacing * .5f) < 3f + pad
                    && local.z > -pad && local.z < StreetSpacing * .5f + pad) return true;
                foreach (var access in verticalAccesses)
                {
                    if (access.IsExteriorStair && Mathf.Abs(pos.x - access.BottomPoint.x) < 1.2f + pad
                        && Mathf.Abs(pos.z - access.BottomPoint.z) < 2f + pad) return true;
                }
                // Keep the central crossing, tutorial route and fixed supply lanes traversable.
                if (Mathf.Abs(pos.x) < 5 + pad && Mathf.Abs(pos.z) < StreetSpacing + pad) return true;
                if (Mathf.Abs(Mathf.Abs(pos.x) - 48) < 4 + pad && Mathf.Abs(Mathf.Abs(pos.z) - 38) < 5 + pad) return true;
                if (activeTheme == Theme.SeasidePromenade)
                {
                    float dx = pos.x - StartPosition.x;
                    float dz = pos.z - StartPosition.z;
                    float clear = pad + 6.5f;
                    if (dx * dx + dz * dz < clear * clear) return true;
                    // Keep the resort perimeter sidewalks and entry aprons clear of random debris.
                    Vector3 rel = pos - bounds.center;
                    if (rel.x >= 4.8f - pad && rel.x <= 29.6f + pad && rel.z >= 4.8f - pad && rel.z <= 29.6f + pad)
                        return true;
                }
                else
                {
                    Vector3 rel = pos - bounds.center;
                    if (rel.x * rel.x + rel.z * rel.z < (pad + 7.2f) * (pad + 7.2f)) return true;
                }
                foreach (Bounds park in mapParks)
                    if (Mathf.Abs(pos.x - park.center.x) < park.extents.x + pad
                        && Mathf.Abs(pos.z - park.center.z) < park.extents.z + pad) return true;
                for (int b = 0; b < mapStructures.Count; b++)
                {
                    Bounds mb = mapStructures[b];
                    if (Mathf.Abs(pos.x - mb.center.x) <= mb.extents.x + pad
                        && Mathf.Abs(pos.z - mb.center.z) <= mb.extents.z + pad)
                        return true;
                }
                return false;
            }

            // 1. Organic, non-symmetric buckled asphalt heaves along open streets only.
            Mesh crack = ArenaModels.EarthquakeCrack();
            districtMeshes.Add(crack);
            int placedCracks = 0;
            for (int attempt = 0; attempt < 48 && placedCracks < 12; attempt++)
            {
                float x = NextRange(-bounds.extents.x + 8f, bounds.extents.x - 8f);
                float z = NextRange(-bounds.extents.z + 8f, bounds.extents.z - 8f);
                Vector3 pos = At(x, 0f, z);
                if (OverlapsAnyBuilding(pos, 2.6f) || StreetOffset(x, z) < 0f) continue;
                var obj = Place(districtRoot, crack, pos, name: $"Earthquake fissure {++placedCracks}");
                obj.transform.rotation = Quaternion.Euler(0f, NextRange(0f, 360f), 0f);
                obj.transform.localScale = new Vector3(NextRange(.8f, 1.3f), 1f, NextRange(.8f, 1.25f));
            }

            for (int index = 0; index < StreetDepressions.Length; index++)
            {
                var dip = StreetDepressions[index];
                bool longAlongStreet = dip.half.y > dip.half.x;
                Vector3 edge = longAlongStreet ? new Vector3(dip.half.x, 0f, .72f) : new Vector3(.72f, 0f, -dip.half.y);
                var rim = ArenaModels.DepressionDebris(index);
                var fracturedRoad = PlaceBuildingDebris(rim, At(dip.center.x, 0f, dip.center.y) + edge, $"Broken road edge {index + 1}");
                fracturedRoad.transform.rotation = Quaternion.Euler(0f, longAlongStreet ? 90f : 0f, 0f);
            }
            var cones = ArenaModels.RoadIncidentMarkers();
            districtMeshes.Add(cones);
            Place(districtRoot, cones, At(4.35f, 0f, 8.72f));
            Place(districtRoot, cones, At(3.85f, 0f, 16.85f)).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Place(districtRoot, cones, At(-10.65f, 0f, -4.35f)).transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            // 3. Organic shattered concrete rubble piles strictly outside buildings.
            Mesh rubbleA = ArenaModels.RubblePile(0);
            Mesh rubbleB = ArenaModels.RubblePile(1);
            districtMeshes.Add(rubbleA);
            districtMeshes.Add(rubbleB);
            int placedRubble = 0;
            for (int attempt = 0; attempt < 80 && placedRubble < 24; attempt++)
            {
                float x = NextRange(-bounds.extents.x + 7f, bounds.extents.x - 7f);
                float z = NextRange(-bounds.extents.z + 7f, bounds.extents.z - 7f);
                Vector3 pos = At(x, 0f, z);
                bool InWestDetour(Vector3 p)
                {
                    if (activeTheme != Theme.SeasidePromenade) return false;
                    Vector3 rel = p - bounds.center;
                    return rel.x >= -5.5f && rel.x <= 6.5f && rel.z >= 7.0f && rel.z <= 22.5f;
                }
                if (OverlapsAnyBuilding(pos, 2.2f) || InWestDetour(pos) || StreetOffset(x, z) < 0f) continue;
                float s = NextRange(.78f, 1.38f);
                Mesh rubble = placedRubble % 2 == 0 ? rubbleA : rubbleB;
                var obj = Place(districtRoot, rubble, pos, name: $"Earthquake rubble {++placedRubble}");
                obj.layer = coverLayer;
                obj.AddComponent<MeshCollider>().sharedMesh = rubble;
                obj.transform.rotation = Quaternion.Euler(0f, NextRange(0f, 360f), 0f);
                obj.transform.localScale = Vector3.one * s;
            }

            // 4. Crashed & overturned cars strictly on open streets (never inside houses/buildings).
            Mesh car0 = ArenaModels.WreckedCar(0);
            Mesh car1 = ArenaModels.WreckedCar(1);
            Mesh car2 = ArenaModels.WreckedCar(2);
            districtMeshes.Add(car0);
            districtMeshes.Add(car1);
            districtMeshes.Add(car2);
            var tireAndBodyVertices = new[] { car0.vertices, car1.vertices, car2.vertices };
            var carSpots = new (float x, float z, float yaw, int variant)[]
            {
                (-2.15f, 13.6f, 24f, 2), (4.6f, -19.2f, -64f, 1),
                (-StreetSpacing - 3.1f, 2.4f, 131f, 2), (StreetSpacing + 1.8f, -5.2f, -108f, 0),
                (-StreetSpacing * .7f, StreetSpacing + 3.8f, 77f, 1), (StreetSpacing * .9f, -StreetSpacing - 1.6f, -49f, 2),
                (-14.5f, -12.8f, 154f, 0), (16.2f, 13.4f, -22f, 1)
            };
            for (int i = 0; i < carSpots.Length; i++)
            {
                var car = carSpots[i];
                Vector3 pos = At(car.x, 0f, car.z);
                // Pre-authored wrecks have fixed positions along the tutorial street.
                if (i >= 2 && OverlapsAnyBuilding(pos, 2.8f)) continue;
                Mesh m = car.variant == 0 ? car0 : car.variant == 1 ? car1 : car2;
                var rotation = Quaternion.Euler(0f, car.yaw, 0f);
                pos.y = WreckGroundHeight(pos, rotation, tireAndBodyVertices[car.variant]);
                var obj = Place(districtRoot, m, pos, name: $"Wrecked car {i + 1}");
                obj.layer = coverLayer;
                obj.AddComponent<MeshCollider>().sharedMesh = m;
                obj.transform.rotation = rotation;
                if (i % 2 == 0)
                    AddFireEffect(obj.transform, new Vector3(0f, .78f, 1.05f), .85f, i * 1.3f, withLight: true);
            }
        }

        private float WreckGroundHeight(Vector3 position, Quaternion rotation, Vector3[] vertices)
        {
            float baseHeight = float.NegativeInfinity;
            foreach (Vector3 vertex in vertices)
            {
                if (bounds.max.y - vertex.y <= baseHeight) continue;
                Vector3 sample = position + rotation * vertex;
                baseHeight = Mathf.Max(baseHeight, StreetHeight(sample) - vertex.y);
            }
            return baseHeight;
        }

        private Vector3 FindOpenStreetSpot(Vector3 preferred, float pad)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector3 candidate = attempt == 0 ? preferred
                    : preferred + new Vector3(Mathf.Cos(attempt * 1.1f) * (2.5f + attempt), 0f, Mathf.Sin(attempt * 1.1f) * (2.5f + attempt));
                bool blocked = false;
                for (int b = 0; b < mapStructures.Count; b++)
                {
                    Bounds mb = mapStructures[b];
                    if (Mathf.Abs(candidate.x - mb.center.x) <= mb.extents.x + pad
                        && Mathf.Abs(candidate.z - mb.center.z) <= mb.extents.z + pad)
                    {
                        blocked = true;
                        break;
                    }
                }
                if (!blocked) return candidate;
            }
            return preferred;
        }

        private void AddFireEffect(Transform parent, Vector3 localPos, float scale, float phase, bool withLight)
        {
            BuildParticleMaterial();
            var fxObj = new GameObject("Fire and smoke", typeof(MeshFilter), typeof(MeshRenderer));
            fxObj.transform.SetParent(parent, false);
            fxObj.transform.localPosition = localPos;
            var verts = new Vector3[TotalPuffs * 4];
            var uvs = new Vector2[TotalPuffs * 4];
            var colors = new Color32[TotalPuffs * 4];
            var tris = new int[TotalPuffs * 6];
            for (int p = 0; p < TotalPuffs; p++)
            {
                int vi = p * 4;
                int ti = p * 6;
                uvs[vi] = new Vector2(0f, 0f);
                uvs[vi + 1] = new Vector2(1f, 0f);
                uvs[vi + 2] = new Vector2(1f, 1f);
                uvs[vi + 3] = new Vector2(0f, 1f);
                tris[ti] = vi; tris[ti + 1] = vi + 2; tris[ti + 2] = vi + 1;
                tris[ti + 3] = vi; tris[ti + 4] = vi + 3; tris[ti + 5] = vi + 2;
            }
            var mesh = new Mesh { name = "Fire smoke puffs" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.up * (2f * scale), Vector3.one * (6f * scale));
            districtMeshes.Add(mesh);
            fxObj.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rend = fxObj.GetComponent<MeshRenderer>();
            rend.sharedMaterial = particleMaterial;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;

            Light fireLight = null;
            if (withLight)
            {
                var lightObj = new GameObject("Fire light");
                lightObj.transform.SetParent(fxObj.transform, false);
                lightObj.transform.localPosition = Vector3.up * (.75f * scale);
                fireLight = lightObj.AddComponent<Light>();
                fireLight.type = LightType.Point;
                fireLight.color = new Color(1f, .52f, .16f);
                fireLight.range = 7.5f * scale;
                fireLight.intensity = 2.0f;
                fireLight.shadows = LightShadows.None;
            }
            fireSites.Add(new FireSite
            {
                Root = fxObj.transform,
                Mesh = mesh,
                Verts = verts,
                Colors = colors,
                FireLight = fireLight,
                Scale = scale,
                Phase = phase
            });
        }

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
                var mesh = ArenaModels.Building(size, block, buildingCover, damagedSide, out var fracture, stairLanding);
                districtMeshes.Add(mesh);
                var building = Place(districtRoot, mesh, position, name: "Building " + (block + 1) + suffix);
                AddBoxCover(building, buildingCover);
                if (fracture != null)
                    PlaceBuildingDebris(fracture, position, $"Fractured facade - Building {block + 1}{suffix}");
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
            Place(hotelFloors[0], pool, position + new Vector3(-5.80f, 0f, -footprint.y * .5f - 1.98f),
                new Vector3(6.15f, .48f, 3.56f));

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
                var mark = Place(districtRoot, crosswalk, At(crossings[i].x, 0f, crossings[i].z),
                    name: $"Resort street crosswalk {i + 1}");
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
                    panel.layer = coverLayer;
                    var blocker = panel.AddComponent<BoxCollider>();
                    blocker.center = new Vector3(0f, op.Height * .5f, 0f);
                    blocker.size = new Vector3(op.Width, op.Height, .14f);
                    var glass = Place(panel.transform, glassMesh, panel.transform.position, name: "Balcony glass");
                    SetGlazingMaterial(glass);
                    buildingDoors.Add(new BuildingDoor(worldTarget, panel.transform, blocker,
                        op.LocalPosition, op.LocalPosition + op.SlideOffset, op.StartsClosed,
                        op.OpenPrompt, op.ClosePrompt, op.Lock));
                }
                else
                {
                    Mesh frameMesh = op.IsGlass
                        ? Cached(1, op.Width, op.Height, () => ArenaModels.LobbyGlassDoorFrame(op.Width, op.Height))
                        : Cached(0, op.Width, op.Height, () => ArenaModels.BuildingDoor(op.Width));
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
                    var door = new BuildingDoor(worldTarget, doorObj.transform, blocker, closed, open,
                        isJammed: false, startsClosed: op.StartsClosed, openPrompt: op.OpenPrompt, closePrompt: op.ClosePrompt,
                        roomLock: op.Lock);
                    buildingDoors.Add(door);
                    if (op.Lock == RoomLock.StartingRoom) startingRoomDoor = door;
                }
            }
        }

        internal void CloseStartingRoomAfterExit(Vector3 playerPosition) => startingRoomDoor?.CloseAfterExit(playerPosition);
        internal BuildingDoor SuiteDoor => startingRoomDoor;

        private Transform PlaceTower(Vector3 position, Vector2 footprint, int block)
        {
            const int occupiedFloors = 3;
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
            if (greenhouseGlassMaterial == null)
                greenhouseGlassMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "Building glass",
                    color = new Color(.49f, .78f, .76f, .36f)
                };
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = greenhouseGlassMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private GameObject PlaceBuildingDebris(Mesh mesh, Vector3 position, string name)
        {
            districtMeshes.Add(mesh);
            var debris = Place(districtRoot, mesh, position, name: name);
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
                glassObj.transform.rotation = rot;
                glassObj.GetComponent<BoxCollider>().center = Vector3.zero;
                var fragments = Place(frameObj.transform, brokenWindowGlass, center, name: "Glass shards in window frame");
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
                buildingDoors.Add(new BuildingDoor(target, doorObj.transform, blocker, closed, open, isJammed));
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
                    if (Mathf.Abs(a.size.y - b.size.y) > .5f) continue;
                    float dx = Mathf.Abs(a.position.x - b.position.x);
                    float dz = Mathf.Abs(a.position.z - b.position.z);
                    bool xAligned = dz < 4f && dx > (a.size.x + b.size.x) * .5f + 1f && dx < (a.size.x + b.size.x) * .5f + 16f;
                    bool zAligned = dx < 4f && dz > (a.size.z + b.size.z) * .5f + 1f && dz < (a.size.z + b.size.z) * .5f + 16f;
                    if (!xAligned && !zAligned) continue;
                    Vector3 from = new Vector3(a.position.x, a.size.y, a.position.z);
                    Vector3 to = new Vector3(b.position.x, b.size.y, b.position.z);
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
            if (block % 2 == 0)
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

        private void PlaceMovableProp(string displayName, float weight, int maxHealth, Mesh mesh,
            Vector3 position, Vector3 colliderSize, int coverMask)
        {
            var obj = Place(districtRoot, mesh, position, colliderSize, name: "Movable - " + displayName);
            var box = obj.GetComponent<BoxCollider>();
            int shape = mesh == crateMesh ? 0 : mesh == cabinetMesh ? 1 : 2;
            var wreck = Place(obj.transform, brokenProps[shape], position);
            movableProps.Add(new MovableProp(displayName, weight, maxHealth, obj.transform, colliderSize * .5f, box, coverMask, wreck));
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

        internal void UpdateStoreyCutaway(Vector3 playerPosition, bool overview)
        {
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

        private void BuildPark(Vector3 center, int row)
        {
            mapParks.Add(new Bounds(center, new Vector3(16f, 1f, 16f)));
            Place(districtRoot, tree, center + new Vector3(-3.2f, 0, -2.9f), new Vector3(.34f, 2.3f, .34f));
            var leaningTree = Place(districtRoot, tree, center + new Vector3(3f, 0, 3.2f), new Vector3(.34f, 2.3f, .34f));
            leaningTree.transform.rotation = Quaternion.Euler(3f, 118f, -5f);
            Place(districtRoot, planter, center + new Vector3(-3.7f, 0, 1.4f), new Vector3(3.4f, .64f, 2.7f));
            Place(districtRoot, planter, center + new Vector3(3.6f, 0, -1.7f), new Vector3(3.4f, .64f, 2.7f));
            var parkBench = Place(districtRoot, bench, center, new Vector3(1.85f, .5f, .62f));
            var back = parkBench.AddComponent<BoxCollider>();
            back.center = new Vector3(0, .69f, -.25f);
            back.size = new Vector3(1.85f, .39f, .15f);
            InventoryItem parkSupply = (row % 3) switch
            {
                0 => InventoryItem.Decoy,
                1 => InventoryItem.Medkit,
                _ => InventoryItem.Battery
            };
            PlaceLooseSupply(parkBench.transform, center + new Vector3(.40f, .51f, .10f), parkSupply);
            if ((row & 1) == 0)
                PlaceFlashlight(center + new Vector3(-.42f, .55f, .10f), parkBench.transform, "Park flashlight");
            if (activeTheme == Theme.SeasidePromenade)
                Place(districtRoot, parasol, center + new Vector3(.35f, 0, -3.05f), new Vector3(.48f, 2.1f, .48f));
            BuildShrubShelter(center + new Vector3(-3.8f, 0, 6.1f), Vector3.forward);
            BuildShrubShelter(center + new Vector3(3.8f, 0, -6.1f), Vector3.back);
        }

        internal Color MapTerrainAt(Vector3 position)
        {
            foreach (Bounds structure in mapStructures)
                if (structure.Contains(position)) return new Color(.50f, .42f, .32f);
            foreach (Bounds park in mapParks)
                if (park.Contains(position)) return new Color(.25f, .49f, .34f);

            if (activeTheme == Theme.BotanicalGarden && (Mathf.Abs(position.x) > 103 || Mathf.Abs(position.z) > 103))
            {
                float dx = Mathf.Abs(Mathf.Repeat(position.x - 4 * Mathf.Sin((Mathf.Abs(position.z) - 103) * .09f) + StreetSpacing/2, StreetSpacing) - StreetSpacing/2);
                float dz = Mathf.Abs(Mathf.Repeat(position.z - 4 * Mathf.Sin((Mathf.Abs(position.x) - 103) * .09f) + StreetSpacing/2, StreetSpacing) - StreetSpacing/2);
                return (Mathf.Abs(position.z) > 103 && dx <= 2) || (Mathf.Abs(position.x) > 103 && dz <= 2)
                    ? new Color(.78f,.62f,.38f) : new Color(.25f,.49f,.34f);
            }
            float x = Mathf.Abs(Mathf.Repeat(position.x - bounds.center.x + StreetSpacing * .5f, StreetSpacing) - StreetSpacing * .5f);
            float z = Mathf.Abs(Mathf.Repeat(position.z - bounds.center.z + StreetSpacing * .5f, StreetSpacing) - StreetSpacing * .5f);
            return x < 4.8f || z < 4.8f ? new Color(.42f, .54f, .58f) : new Color(.29f, .36f, .34f);
        }

        private void BuildOutskirtShelters()
        {
            float x = bounds.extents.x - 5f;
            float z = bounds.extents.z - 5f;
            int span = Mathf.FloorToInt((Mathf.Min(x, z) - 12f) / 22.5f);
            for (int i = -span; i <= span; i++)
            {
                float offset = i * 22.5f + 8f;
                BuildShrubShelter(At(-x, 0, offset), Vector3.left);
                if (!NearLanding(At(x, 0, offset), 7f)) BuildShorelineShelter(At(x, 0, offset), Vector3.right);
                if (!NearLanding(At(offset, 0, -z), 7f)) BuildShorelineShelter(At(offset, 0, -z), Vector3.back);
                BuildShrubShelter(At(offset, 0, z), Vector3.forward);
            }
        }

        private void BuildShorelineShelter(Vector3 preferred, Vector3 outward)
        {
            Bounds mesh = shrub.bounds;
            bool east = outward == Vector3.right;
            Vector3 footprint = east ? new Vector3(mesh.size.z, mesh.size.y, mesh.size.x) : mesh.size;
            Vector3 alongShore = Vector3.Cross(Vector3.up, outward);
            foreach (float offset in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f })
            {
                Vector3 position = preferred + offset * alongShore;
                var clearance = new Bounds(position + Quaternion.LookRotation(outward) * mesh.center,
                    footprint + new Vector3(.8f, 0f, .8f));
                if (shorelineFurniture.Exists(fixture => fixture.Intersects(clearance))) continue;
                BuildShrubShelter(position, outward);
                return;
            }
        }

        private void BuildShrubShelter(Vector3 position, Vector3 outward)
        {
            var vegetation = Place(districtRoot, shrub, position, new Vector3(3.45f, 1.9f, 1.5f));
            vegetation.transform.rotation = Quaternion.LookRotation(outward);
            shrubSpots.Add(new ShrubSpot(vegetation.transform, position, outward));
            Vector3 home = position + outward * 2.2f + Vector3.up;
            Vector3 exit = home + Vector3.Cross(Vector3.up, outward) * 2.65f;
            shelters.Add(new Shelter(home, exit, false));
        }

        private void BuildHarborMarketLandmarks()
        {
            Mesh crosswalk = ArenaModels.StreetCrosswalk();
            Mesh arch = ArenaModels.DistrictLandmarkArch("HARBOR MARKET", rescue: false);
            districtMeshes.Add(crosswalk);
            districtMeshes.Add(arch);
            (float x, float z, float yaw)[] crossings =
            {
                (6.4f, 0f, 90f), (-6.4f, 0f, 90f),
                (0f, 6.4f, 0f), (0f, -6.4f, 0f)
            };
            for (int i = 0; i < crossings.Length; i++)
            {
                var mark = Place(districtRoot, crosswalk, At(crossings[i].x, 0f, crossings[i].z),
                    name: $"Harbor crosswalk {i + 1}");
                mark.transform.rotation = Quaternion.Euler(0f, crossings[i].yaw, 0f);
            }
            Place(districtRoot, arch, At(StreetSpacing * .5f, 0f, 5.2f), name: "Harbor market arch");
        }

        private void BuildRescuePier()
        {
            Mesh marker = ArenaModels.RescuePoint();
            Mesh pier = ArenaModels.RescuePier();
            Mesh approach = ArenaModels.RescueApproachPaving();
            Mesh arch = ArenaModels.DistrictLandmarkArch("RESCUE PIER", rescue: true);
            Mesh crosswalk = ArenaModels.StreetCrosswalk();
            districtMeshes.Add(marker);
            districtMeshes.Add(pier);
            districtMeshes.Add(approach);
            districtMeshes.Add(arch);
            districtMeshes.Add(crosswalk);
            pierRoot = new GameObject("Rescue landing").transform;
            pierRoot.SetParent(districtRoot, false);
            Place(pierRoot, marker, Vector3.zero).transform.rotation = Quaternion.Euler(0, 90f, 0);
            Place(pierRoot, pier, new Vector3(16.5f, -.42f, 0));
            Place(pierRoot, approach, Vector3.left * 2.2f, name: "Rescue approach paving");
            Place(pierRoot, arch, Vector3.left * 6.2f, name: "Rescue pier arch")
                .transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (float x in new[] { 14f, 32f })
                Place(pierRoot, crosswalk, Vector3.left * x, name: $"Rescue route crosswalk {x:0}");
        }

        private Vector3 At(float x, float y, float z) => new Vector3(bounds.center.x + x, bounds.max.y + y, bounds.center.z + z);

        private void BuildOutskirts()
        {
            var scenery = new GameObject("Mountains, tunnel and sea").transform;
            scenery.SetParent(districtRoot, false);
            float x = bounds.extents.x;
            float z = bounds.extents.z;
            const float reach = 128f;
            Place(scenery, KeepDistrict(ArenaModels.TerrainSlab(bounds.size.x + reach * 2, reach, 1)), At(0, -.65f, -z - reach * .5f));
            Place(scenery, KeepDistrict(ArenaModels.TerrainSlab(bounds.size.z + 8f, reach, -1)), At(x + reach * .5f, -.65f, 4f))
                .transform.rotation = Quaternion.Euler(0, 90f, 0);
            Place(scenery, KeepDistrict(ArenaModels.TerrainSlab(bounds.size.x + reach, reach)), At(-reach * .5f, -.18f, z + reach * .5f));
            Place(scenery, KeepDistrict(ArenaModels.TerrainSlab(reach, bounds.size.z)), At(-x - reach * .5f, -.18f, 0));

            var seaWall = new Vector3(bounds.size.x, .82f, .66f);
            Place(scenery, KeepDistrict(ArenaModels.BorderWall(seaWall, true)), At(0, 0, -z + 1.1f), seaWall);
            var easternWall = new Vector3(bounds.size.z, .82f, .66f);
            Place(scenery, KeepDistrict(ArenaModels.BorderWall(easternWall, true)), At(x - 1.1f, 0, 0), easternWall)
                .transform.rotation = Quaternion.Euler(0, 90f, 0);
            if (activeTheme == Theme.SeasidePromenade)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    PlaceShorelineFurniture(parasol, At(x - 5f, 0, side * 13f), new Vector3(.48f, 2.1f, .48f));
                    PlaceShorelineFurniture(bench, At(x - 5f, 0, side * 16.1f), new Vector3(1.85f, .5f, .62f), 90f);
                    PlaceShorelineFurniture(parasol, At(side * 15f, 0, -z + 5f), new Vector3(.48f, 2.1f, .48f));
                }
            }
            var westernBank = new Vector3(bounds.size.z, 2.3f, 2.4f);
            Place(scenery, KeepDistrict(ArenaModels.BorderWall(westernBank, false)), At(-x + .6f, 0, 0), westernBank)
                .transform.rotation = Quaternion.Euler(0, 90f, 0);

            const float tunnelHalfWidth = 7f;
            var bank = new Vector3(x - tunnelHalfWidth, 2.1f, 2.2f);
            var bankMesh = KeepDistrict(ArenaModels.BorderWall(bank, false));
            float bankCenter = (x + tunnelHalfWidth) * .5f;
            Place(scenery, bankMesh, At(-bankCenter, 0, z - .6f), bank);
            Place(scenery, bankMesh, At(bankCenter, 0, z - .6f), bank);
            Place(scenery, KeepDistrict(ArenaModels.Tunnel()), At(0, 0, z + 1f));
            var barricade = new Vector3(11f, 1.15f, .55f);
            Place(scenery, KeepDistrict(ArenaModels.BorderWall(barricade, true)), At(0, 0, z - 1f));
            var closure = new GameObject("Tunnel barrier", typeof(BoxCollider)) { layer = coverLayer };
            closure.transform.SetParent(scenery, false);
            closure.transform.position = At(0, 3.8f, z - 1f);
            closure.GetComponent<BoxCollider>().size = new Vector3(tunnelHalfWidth * 2f, 7.6f, .7f);

            for (int i = 0; i < 9; i++)
            {
                float across = Mathf.Lerp(-x - 12f, x - 4f, i / 8f);
                float back = Mathf.Lerp(-z + 9f, z + 24f, i / 8f);
                var peak = new Vector3(52f + (i % 3) * 8f, 15f + (i * 7 % 5) * 5f, 60f + (i % 4) * 10f);
                var mesh = KeepDistrict(ArenaModels.Mountain(peak));
                float northOffset = Mathf.Abs(across) < 36f ? 43f : 30f + i % 3 * 7f;
                Place(scenery, mesh, At(across, -.1f, z + northOffset));
                Place(scenery, mesh, At(-x - 29f - i % 3 * 5f, -.1f, back)).transform.rotation = Quaternion.Euler(0, 38f + i * 23f, 0);
            }

            void PlaceShorelineFurniture(Mesh mesh, Vector3 position, Vector3 colliderSize, float yaw = 0f)
            {
                var fixture = Place(scenery, mesh, position, colliderSize);
                fixture.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                shorelineFurniture.Add(fixture.GetComponent<MeshRenderer>().bounds);
            }
        }

        private Mesh CityFloor(Bounds localBounds)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            // Clip partial tiles at the two independent coastline limits.
            const float tileStart = .5f;
            const float tileWidth = 220f / 1024f;
            int columns = Mathf.CeilToInt(bounds.extents.x / StreetSpacing);
            int rows = Mathf.CeilToInt(bounds.extents.z / StreetSpacing);
            for (int row = -rows; row < rows; row++)
            {
                for (int column = -columns; column < columns; column++)
                {
                    float startX = column * StreetSpacing, startZ = row * StreetSpacing;
                    float x0 = Mathf.Max(startX, -bounds.extents.x), x1 = Mathf.Min(startX + StreetSpacing, bounds.extents.x);
                    float z0 = Mathf.Max(startZ, -bounds.extents.z), z1 = Mathf.Min(startZ + StreetSpacing, bounds.extents.z);
                    if (x1 <= x0 || z1 <= z0) continue;
                    var xCuts = new List<float> { x0, x1 };
                    var zCuts = new List<float> { z0, z1 };
                    foreach (var dip in StreetDepressions)
                    {
                        if (dip.center.x + dip.half.x <= x0 || dip.center.x - dip.half.x >= x1
                            || dip.center.y + dip.half.y <= z0 || dip.center.y - dip.half.y >= z1) continue;
                        for (int step = -2; step <= 2; step++)
                        {
                            float x = dip.center.x + step * dip.half.x * .5f;
                            float z = dip.center.y + step * dip.half.y * .5f;
                            if (x > x0 && x < x1) xCuts.Add(x);
                            if (z > z0 && z < z1) zCuts.Add(z);
                        }
                    }
                    xCuts.Sort();
                    zCuts.Sort();
                    for (int x = 1; x < xCuts.Count; x++)
                    for (int z = 1; z < zCuts.Count; z++)
                    {
                        int first = vertices.Count;
                        AddCorner(xCuts[x - 1], zCuts[z - 1]);
                        AddCorner(xCuts[x - 1], zCuts[z]);
                        AddCorner(xCuts[x], zCuts[z]);
                        AddCorner(xCuts[x], zCuts[z - 1]);
                        indices.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }

                    void AddCorner(float x, float z)
                    {
                        Vector3 world = At(x, StreetOffset(x, z), z);
                        vertices.Add(new Vector3(localBounds.center.x + x * localBounds.size.x / bounds.size.x,
                            streetSurface.transform.InverseTransformPoint(world).y, localBounds.center.z +
                            z * localBounds.size.z / bounds.size.z));
                        uvs.Add(new Vector2(tileStart + (x - startX) * tileWidth / StreetSpacing,
                            tileStart + (z - startZ) * tileWidth / StreetSpacing));
                    }
                }
            }
            var mesh = new Mesh { name = "City street grid" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static float StreetOffset(float x, float z)
        {
            foreach (var dip in StreetDepressions)
            {
                float edge = Mathf.Max(Mathf.Abs((x - dip.center.x) / dip.half.x), Mathf.Abs((z - dip.center.y) / dip.half.y));
                if (edge < 1f) return -dip.depth * (1f - edge);
            }
            return 0f;
        }

        internal float StreetHeight(Vector3 position)
        {
            if (streetSurface != null && StreetOffset(position.x - bounds.center.x, position.z - bounds.center.z) < 0f)
            {
                var ray = new Ray(new Vector3(position.x, bounds.max.y + 1f, position.z), Vector3.down);
                if (streetSurface.Raycast(ray, out var hit, 3f)) return hit.point.y;
            }
            return bounds.max.y;
        }

        private Mesh Keep(Mesh mesh)
        {
            ownedMeshes.Add(mesh);
            return mesh;
        }

        private GameObject Place(Transform parent, Mesh mesh, Vector3 position, Vector3 size = default,
            string name = null, Material material = null)
        {
            var item = new GameObject(name ?? mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : palette;
            if (size != default)
            {
                item.layer = coverLayer;
                var collider = item.AddComponent<BoxCollider>();
                collider.center = Vector3.up * (size.y * .5f);
                collider.size = size;
            }
            return item;
        }

        private void OnDestroy()
        {
            if (suiteMaterials != null) Destroy(suiteMaterials);
            if (greenhouseGlassMaterial != null) Destroy(greenhouseGlassMaterial);
            if (tvScreenMaterial != null) Destroy(tvScreenMaterial);
            if (tvReporterOpen != null) Destroy(tvReporterOpen);
            if (tvReporterClosed != null) Destroy(tvReporterClosed);
            if (tvScreenOff != null) Destroy(tvScreenOff);
            foreach (var mesh in ownedMeshes) Destroy(mesh);
            foreach (var mesh in districtMeshes) Destroy(mesh);
        }
    }
}

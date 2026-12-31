using System.Collections.Generic;
using UnityEngine;

namespace ZombieSurvivor
{
    public sealed partial class ArenaDistrict
    {
        private Bounds planeBounds;
        private Transform pierRoot, startKit;
        private Vector3 suiteStart;
        private readonly List<Vector3> arrivals = new();
        private readonly List<Vector3> landings = new();
        internal bool HasRescuePier => pierRoot != null;
        internal Vector3 Destination { get; private set; }
        public IReadOnlyList<Vector3> Landings => landings;

        public static Vector2 SizeFor(Theme theme) => theme switch
        {
            Theme.HarborMarket => new Vector2(400, 400),
            Theme.BotanicalGarden => new Vector2(480, 480),
            _ => new Vector2(400, 320)
        };

        private Mesh KeepDistrict(Mesh mesh)
        {
            districtMeshes.Add(mesh);
            return mesh;
        }

        private void ConfigureSurface()
        {
            var size = SizeFor(activeTheme);
            if (streetSurface != null)
            {
                streetSurface.transform.localScale = new Vector3(size.x / planeBounds.size.x, 1, size.y / planeBounds.size.z);
                var board = GameObject.Find("Board Base");
                if (board != null) board.transform.localScale = new Vector3(size.x, 1, size.y);
                bounds.size = new Vector3(size.x, bounds.size.y, size.y);
                if (wornRoad) BuildStreets();
                var mesh = KeepDistrict(CityFloor(planeBounds));
                streetSurface.GetComponent<MeshFilter>().sharedMesh = mesh;
                streetSurface.sharedMesh = mesh;
                Physics.SyncTransforms();
            }

            arrivals.Clear();
            landings.Clear();
            // Keep approaches clear on both sea-facing edges. North and west are mountains.
            for (int side = -1; side <= 1; side += 2)
            {
                landings.Add(At(bounds.extents.x - 6, 0, side * (bounds.extents.z - 34)));
                landings.Add(At(side * (bounds.extents.x - 34), 0, -bounds.extents.z + 6));
                if (activeTheme == Theme.SeasidePromenade) continue;
                float reach = activeTheme == Theme.HarborMarket ? 4 : 3;
                arrivals.Add(At(side * reach * StreetSpacing, 1, StreetSpacing));
                arrivals.Add(At(-StreetSpacing, 1, side * reach * StreetSpacing));
                arrivals.Add(At(side * StreetSpacing, 1, -StreetSpacing));
            }
        }

        private bool NearLanding(Vector3 point, float padding)
        {
            foreach (var target in landings)
            {
                Vector3 offset = point - target;
                bool east = target.x > bounds.max.x - 10f;
                if (Mathf.Abs(east ? offset.z : offset.x) < 6f + padding
                    && Mathf.Abs(east ? offset.x : offset.z) < 36f + padding) return true;
            }
            return false;
        }

        private bool ReservedForRoute(Vector3 point, float padding)
        {
            if (NearLanding(point, padding)) return true;
            foreach (var start in arrivals)
                if ((point - start).sqrMagnitude < (padding + 6) * (padding + 6)) return true;
            return false;
        }

        private bool ClearArrival(Vector3 point)
        {
            if (ArenaCover.Occupies(point)) return false;
            if (activeTheme == Theme.SeasidePromenade)
                return ArenaCover.CanTraverse(point, point + Vector3.right * 2f);
            return streetSurface != null && streetSurface.Raycast(new Ray(point, Vector3.down), out var hit, 1.1f)
                && hit.normal.y > .9f && ArenaCover.CanTraverse(point, point + Vector3.forward * 4f)
                && ArenaCover.CanTraverse(point, point - Vector3.forward * 4f);
        }

        internal void SelectRoute(bool shuffle, ArrivalCheckpoint resume = null, int campaignStage = 0)
        {
            Physics.SyncTransforms();
            Vector3 previous = StartPosition;
            StartPosition = activeTheme == Theme.SeasidePromenade ? suiteStart : At(0, 1, 0);
            // The campaign starts outdoors. Hotel arrivals can be several floors above the street.
            if (campaignStage > 0 && activeTheme == Theme.SeasidePromenade)
            {
                StartPosition = At(0, 1, 0);
                if (campaignStage > 1)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        var point = At(((campaignStage + i) % 5 - 2) * StreetSpacing, 1, -StreetSpacing);
                        if (!ClearArrival(point) || ArenaCover.HasDrop(point, streetSurface)
                            || !ArenaCover.CanTraverse(point, point + Vector3.forward * 4)) continue;
                        StartPosition = point;
                        break;
                    }
                }
                shuffle = false;
            }
            // Retain only valid authored positions after a layout update.
            if (resume != null && (resume.start == StartPosition ||
                (arrivals.Contains(resume.start) && ClearArrival(resume.start))))
                StartPosition = resume.start;
            else if (shuffle)
            {
                int count = 0;
                foreach (var candidate in arrivals)
                {
                    if (candidate == previous || !ClearArrival(candidate)) continue;
                    // Reservoir sampling gives each valid start the same chance without a temporary list.
                    if (Random.Range(0, ++count) == 0) StartPosition = candidate;
                }
            }
            if (startKit != null)
                startKit.position = StartPosition + Vector3.forward * 1.45f - Vector3.up;
            float farthest = -1;
            foreach (var landing in landings)
            {
                Vector3 approach = Inward(landing);
                Vector3 center = landing + Vector3.up;
                if (streetSurface != null && !streetSurface.Raycast(new Ray(center, Vector3.down), out _, 1.1f)) continue;
                if (ArenaCover.Occupies(center) || !ArenaCover.CanTraverse(center + approach * 12, center)) continue;
                if (resume != null && landing == resume.destination)
                {
                    Destination = landing;
                    farthest = 0;
                    break;
                }
                float distance = Vector3.ProjectOnPlane(landing - StartPosition, Vector3.up).sqrMagnitude;
                if (distance <= farthest) continue;
                farthest = distance;
                Destination = landing;
            }
            if (farthest < 0) throw new System.InvalidOperationException("No open shoreline landing");
            rescueBeacon.transform.position = Destination;
            if (pierRoot != null)
                pierRoot.SetPositionAndRotation(Destination, Quaternion.FromToRotation(Vector3.left, Inward(Destination)));
            Physics.SyncTransforms();
        }

        internal Vector3 ToLandingSpace(Vector3 offset) =>
            pierRoot == null ? offset : pierRoot.InverseTransformDirection(offset);

        private Vector3 Inward(Vector3 point) => point.x > bounds.max.x - 10 ? Vector3.left : Vector3.forward;

        // Extend the six-block city with a walkable waterfront, freight yards or garden trails.
        private List<(Vector3 position, int block)> BuildOuterDistrict()
        {
            var shops = new List<(Vector3 position, int block)>();
            var kit = new List<(Mesh mesh, List<Bounds> cover)>();
            for (int i = 0; i < 3; i++)
            {
                var cover = new List<Bounds>();
                kit.Add((KeepDistrict(ArenaModels.DistrictFeature(activeTheme, i, cover)), cover));
            }
            float halfX = bounds.extents.x, halfZ = bounds.extents.z;
            if (activeTheme == Theme.HarborMarket)
            {
                var freighter = KeepDistrict(ArenaModels.CargoBoat());
                for (int i = -2; i <= 2; i++)
                {
                    PlaceDistant(districtRoot, freighter, At(i*62, -.6f, -halfZ-11), MapMaterial.Roof);
                    PlaceDistant(districtRoot, freighter, At(halfX+11, -.6f, i*62), MapMaterial.Roof).transform.rotation = Quaternion.Euler(0,90,0);
                }
            }
            Mesh glass = activeTheme == Theme.BotanicalGarden ? KeepDistrict(ArenaModels.DomeGlass()) : null;
            if (activeTheme == Theme.SeasidePromenade)
            {
                var paving = KeepDistrict(ArenaModels.DistrictGround(activeTheme, halfX, halfZ));
                Place(districtRoot, paving, At(0, 0, 0));
            }
            int cols = Mathf.FloorToInt(halfX / StreetSpacing);
            int rows = Mathf.FloorToInt(halfZ / StreetSpacing);
            for (int row = -rows; row < rows; row++)
            for (int col = -cols; col < cols; col++)
            {
                float x = (col + .5f) * StreetSpacing, z = (row + .5f) * StreetSpacing;
                if (Mathf.Abs(x) < 103 && Mathf.Abs(z) < 103) continue;
                int index = Mathf.Abs(row * 7 + col * 5);
                bool waterfront = col == cols - 1 || row == -rows;
                int kind = activeTheme switch
                {
                    Theme.SeasidePromenade => waterfront ? index % 3 : index % 2,
                    Theme.HarborMarket => waterfront && index % 4 == 0 ? 2 : index % 2,
                    _ => index % 13 == 0 ? 2 : index % 5 == 0 ? 1 : 0
                };
                Vector3 pos = At(x, 0, z);
                if (NearLanding(pos, 12)) continue;
                // Six inland lots without shrub shelters or supply pickups. Even, non-tower IDs
                // select the two-storey shop variants, including both stair orientations.
                int shop = (col, row) switch
                {
                    (-4, -3) => 40, (-4, -1) => 44, (-4, 1) => 46,
                    (-2, 3) => 50, (0, 3) => 52, (2, 3) => 56,
                    _ => -1
                };
                if (shop >= 0)
                {
                    shops.Add((pos, shop));
                    continue;
                }
                float yaw = 0;
                if (pos.y == bounds.max.y && !OnGrade(x, z, 15))
                {
                    pos += new Vector3(Mathf.Sin(index*2.31f+row)*2.8f, 0, Mathf.Cos(index*1.7f+col)*2.9f);
                    yaw = Mathf.Sin(row*8+col*1.9f)*21f;
                }
                var feature = kit[kind];
                var obj = Place(districtRoot, feature.mesh, pos);
                obj.transform.rotation = Quaternion.Euler(0, yaw + (col == cols - 1 ? -90 : row == -rows ? 0 : (index % 4) * 90), 0);
                AddBoxCover(obj, feature.cover);
                mapMeshes.Add((obj.transform, feature.mesh, activeTheme == Theme.BotanicalGarden
                    && kind == 0 ? MapMaterial.Foliage : MapMaterial.Roof));
                if (activeTheme == Theme.SeasidePromenade && kind != 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 terrace = obj.transform.TransformPoint(4 * side, 0, 5);
                        Place(districtRoot, parasol, terrace, new Vector3(.38f, 2.1f, .38f));
                        Place(districtRoot, bench, terrace + obj.transform.forward * 1.1f, new Vector3(1.85f, .64f, .62f))
                            .transform.rotation = obj.transform.rotation;
                    }
                }
                if (glass != null && kind == 2)
                {
                    var crown = Place(obj.transform, glass, pos);
                    SetGlazingMaterial(crown);
                }
                // Frustum culling remains per lot. Hide only the extra distant meshes, never their collision.
                if (activeTheme == Theme.BotanicalGarden && kind == 0)
                {
                    var lod = obj.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(.07f, new Renderer[] { obj.GetComponent<Renderer>() }) });
                    lod.RecalculateBounds();
                }
                var footprint = new Bounds(pos, new Vector3(22f, 3, 22f));
                if (activeTheme == Theme.BotanicalGarden) mapParks.Add(footprint);
                else mapStructures.Add(footprint);
                if (activeTheme == Theme.BotanicalGarden)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var trunk = Place(districtRoot, tree, obj.transform.TransformPoint(i * 9, 0, 8),
                            new Vector3(.34f, 2.3f, .34f));
                        trunk.transform.localScale = Vector3.one * (1.4f + .27f * ((index+i+3)%3));
                    }
                }
                if (index % 2 == 0)
                {
                    Vector3 bush = pos + Vector3.left * 11;
                    BuildShrubShelter(bush, Vector3.left);
                    PlaceLooseSupply(districtRoot, obj.transform.TransformPoint(4, .12f, 8),
                        Random.value < .5f ? InventoryItem.Battery : InventoryItem.Medkit);
                }
            }
            return shops;
        }
    }
}

using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Generates village terrain: open area with rectangular buildings,
    /// a central village square, and biome-appropriate palette.
    /// Priority: NORMAL (2000) — after borders, before connectivity.
    /// </summary>
    public class VillageBuilder : IZoneBuilder
    {
        public string Name => "VillageBuilder";
        public int Priority => 2000;

        private BiomeType _biome;
        private PointOfInterest _poi;
        private SettlementManager _settlementManager;
        internal readonly struct DoorAperture
        {
            internal readonly int X,Y,InDX,InDY;
            internal readonly Entity FlankA,FlankB;
            internal DoorAperture(int x,int y,int dx,int dy,Entity a,Entity b)
            {X=x;Y=y;InDX=dx;InDY=dy;FlankA=a;FlankB=b;}
        }
        private readonly List<DoorAperture> _doorApertures = new List<DoorAperture>();
        internal IReadOnlyList<DoorAperture> DoorApertures => _doorApertures;
        internal Zone ApertureSourceZone { get; private set; }
        internal int ApertureRevision { get; private set; }


        // Biome palette
        private string _floorBlueprint;
        private string _wallBlueprint;
        private string _pathBlueprint;

        // STARTING TOWN: the starting village builds large — more
        // organic houses for the shop stamps to scatter among.
        private readonly bool _largeTown;
        internal SpreadRegionCell RegionalTerrain { get; set; }
        internal SillCourtComposition Court { get; set; }

        public VillageBuilder(BiomeType biome, PointOfInterest poi, SettlementManager settlementManager = null, bool largeTown = false)
        {
            _biome = biome;
            _poi = poi;
            _settlementManager = settlementManager;
            _largeTown = largeTown;
            SetBiomePalette(biome);
        }

        private void SetBiomePalette(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.Desert:
                    _floorBlueprint = "Sand";
                    _wallBlueprint = "SandstoneWall";
                    _pathBlueprint = "Sand";
                    break;
                case BiomeType.Jungle:
                    _floorBlueprint = "Grass";
                    _wallBlueprint = "VineWall";
                    _pathBlueprint = "Grass";
                    break;
                case BiomeType.Ruins:
                    _floorBlueprint = "StoneFloor";
                    _wallBlueprint = "StoneWall";
                    _pathBlueprint = "StoneFloor";
                    break;
                case BiomeType.Spread:
                    _floorBlueprint = "Grass";
                    _wallBlueprint = "VineWall";
                    _pathBlueprint = "Grass";
                    break;
                case BiomeType.Sodden:
                    _floorBlueprint = "Grass";
                    _wallBlueprint = "VineWall";
                    _pathBlueprint = "Grass";
                    break;
                case BiomeType.Beating:
                    _floorBlueprint = "Sand";
                    _wallBlueprint = "SandstoneWall";
                    _pathBlueprint = "Sand";
                    break;
                case BiomeType.Grovelands:
                    _floorBlueprint = "Grass";
                    _wallBlueprint = "VineWall";
                    _pathBlueprint = "Grass";
                    break;
                case BiomeType.Overwrit:
                    _floorBlueprint = "StoneFloor";
                    _wallBlueprint = "StoneWall";
                    _pathBlueprint = "StoneFloor";
                    break;
                case BiomeType.Stump:
                    _floorBlueprint = "Floor";
                    _wallBlueprint = "Wall";
                    _pathBlueprint = "Floor";
                    break;
                case BiomeType.Cave:
                default:
                    _floorBlueprint = "Floor";
                    _wallBlueprint = "Wall";
                    _pathBlueprint = "Floor";
                    break;
            }
        }

        private struct Room
        {
            public int X, Y, W, H;
            public int CenterX => X + W / 2;
            public int CenterY => Y + H / 2;
        }

        public bool BuildZone(Zone zone, EntityFactory factory, System.Random rng)
        {
            ApertureSourceZone=zone;
            ApertureRevision++;
            _doorApertures.Clear();
            Court?.BeginAttempt(zone);
            // 1. Fill the zone with biome-appropriate floor
            FillWithFloor(zone, factory);

            // 2. Define the village square in the center
            GetVillageSquareBounds(out int sqX, out int sqY, out int sqW, out int sqH);

            // 3. Place 3-5 buildings around the square (6-9 for the
            // starting TOWN — Docs/STARTING-TOWN.md).
            int buildingCount = _largeTown ? rng.Next(6, 10) : rng.Next(3, 6);
            var buildings = new List<Room>();
            int maxAttempts = buildingCount * 30;

            for (int attempt = 0; attempt < maxAttempts && buildings.Count < buildingCount; attempt++)
            {
                int w = rng.Next(5, 10);
                int h = rng.Next(4, 7);
                int rx = rng.Next(2, Zone.Width - w - 2);
                int ry = rng.Next(2, Zone.Height - h - 2);

                var room = new Room { X = rx, Y = ry, W = w, H = h };

                if (Court != null && Court.ExcludesHouse(rx, ry, w, h)) continue;
                if (RegionalTerrain!=null && RegionalTerrain.IntersectsTownRoute(rx,ry,w,h)) continue;

                // Don't overlap square
                if (Overlaps(room, sqX - 1, sqY - 1, sqW + 2, sqH + 2)) continue;
                // Don't overlap other buildings
                if (OverlapsAny(room, buildings)) continue;

                buildings.Add(room);
                BuildRoom(zone, factory, rng, room);
            }

            // 4. Connect buildings to the village square with paths
            foreach (var building in buildings)
            {
                CarvePath(zone, factory, building.CenterX, building.CenterY,
                    sqX + sqW / 2, sqY + sqH / 2);
            }

            return true;
        }

        public static void GetVillageSquareBounds(out int x, out int y, out int width, out int height)
        {
            width = 12;
            height = 6;
            x = Zone.Width / 2 - width / 2;
            y = Zone.Height / 2 - height / 2;
        }

        public static (int x, int y) GetVillageSquareCenter()
        {
            GetVillageSquareBounds(out int x, out int y, out int width, out int height);
            return (x + width / 2, y + height / 2);
        }

        private void FillWithFloor(Zone zone, EntityFactory factory)
        {
            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                {
                    var cell = zone.GetCell(x, y);
                    // Clear any existing wall/terrain
                    for (int i = cell.Objects.Count - 1; i >= 0; i--)
                    {
                        if (cell.Objects[i].HasTag("Wall") || cell.Objects[i].HasTag("Terrain"))
                            zone.RemoveEntity(cell.Objects[i]);
                    }

                    BuilderSpawn.TryPlace(zone, factory, _floorBlueprint, x, y);
                }
            }
        }

        private void BuildRoom(Zone zone, EntityFactory factory, System.Random rng, Room room)
        {
            // Place walls around the perimeter
            for (int x = room.X; x < room.X + room.W; x++)
            {
                for (int y = room.Y; y < room.Y + room.H; y++)
                {
                    if (!zone.InBounds(x, y)) continue;

                    bool isEdge = (x == room.X || x == room.X + room.W - 1 ||
                                   y == room.Y || y == room.Y + room.H - 1);

                    if (isEdge)
                    {
                        BuilderSpawn.TryPlace(zone, factory, _wallBlueprint, x, y);
                    }
                    else
                    {
                        // Interior gets stone floor
                        ClearAndFloor(zone, factory, x, y, "StoneFloor");

                        // Tag the cell as interior for MoveToInterior/
                        // ExteriorGoal and future weather/shelter rules.
                        // Walls (the edge branch) stay IsInterior=false so
                        // doors at edge positions naturally read as exterior,
                        // matching the intuition that the roof is above the
                        // floor, not the doorway.
                        var interiorCell = zone.GetCell(x, y);
                        if (interiorCell != null)
                            interiorCell.IsInterior = true;
                    }
                }
            }

            // Place furniture inside the building (Tier 1/3a).
            // Chair at interior center, bed at NW interior corner.
            // For rooms 5+ wide × 4+ tall, both positions are strictly interior cells.
            // Guarded by ContainsKey so test factories without furniture blueprints don't log errors.
            if (factory.Blueprints.ContainsKey("Chair"))
            {
                int chairX = room.CenterX;
                int chairY = room.CenterY;
                if (zone.InBounds(chairX, chairY))
                {
                    var chairCell = zone.GetCell(chairX, chairY);
                    if (chairCell != null && chairCell.IsPassable())
                    {
                        BuilderSpawn.TryPlace(zone, factory, "Chair", chairX, chairY);
                    }
                }
            }

            if (factory.Blueprints.ContainsKey("Bed"))
            {
                // Place at NW interior corner (room.X + 1, room.Y + 1).
                // Distinct from chair center so they don't overlap.
                int bedX = room.X + 1;
                int bedY = room.Y + 1;
                if (zone.InBounds(bedX, bedY))
                {
                    var bedCell = zone.GetCell(bedX, bedY);
                    if (bedCell != null && bedCell.IsPassable())
                    {
                        BuilderSpawn.TryPlace(zone, factory, "Bed", bedX, bedY);
                    }
                }
            }

            // Place a door gap on one side
            int side = rng.Next(4);
            int doorX, doorY;
            switch (side)
            {
                case 0: // North
                    doorX = room.X + rng.Next(1, room.W - 1);
                    doorY = room.Y;
                    break;
                case 1: // South
                    doorX = room.X + rng.Next(1, room.W - 1);
                    doorY = room.Y + room.H - 1;
                    break;
                case 2: // West
                    doorX = room.X;
                    doorY = room.Y + rng.Next(1, room.H - 1);
                    break;
                default: // East
                    doorX = room.X + room.W - 1;
                    doorY = room.Y + rng.Next(1, room.H - 1);
                    break;
            }

            if (zone.InBounds(doorX, doorY))
            {
                // Remove wall at door position
                var cell = zone.GetCell(doorX, doorY);
                for (int i = cell.Objects.Count - 1; i >= 0; i--)
                {
                    if (cell.Objects[i].HasTag("Wall"))
                        zone.RemoveEntity(cell.Objects[i]);
                }
                int inDX=side==2?1:side==3?-1:0;
                int inDY=side==0?1:side==1?-1:0;
                var a=ApertureWall(zone.GetCell(doorX-inDY,doorY+inDX));
                var b=ApertureWall(zone.GetCell(doorX+inDY,doorY-inDX));
                if(a!=null&&b!=null)_doorApertures.Add(new DoorAperture(doorX,doorY,inDX,inDY,a,b));
            }
        }

        private static Entity ApertureWall(Cell cell)
        {
            if(cell!=null)foreach(var entity in cell.Occupants)if(entity.HasTag("Wall"))return entity;
            return null;
        }

        private void CarvePath(Zone zone, EntityFactory factory, int x1, int y1, int x2, int y2)
        {
            int cx = x1, cy = y1;
            int maxSteps = Zone.Width + Zone.Height;

            for (int step = 0; step < maxSteps; step++)
            {
                if (cx == x2 && cy == y2) break;
                if (!zone.InBounds(cx, cy)) break;

                // Don't carve through building walls -- just place path floor
                var cell = zone.GetCell(cx, cy);
                if (cell != null && !cell.IsWall())
                {
                    // Ensure path floor exists
                    bool hasFloor = false;
                    foreach (var obj in cell.Objects)
                    {
                        if (obj.HasTag("Terrain")) { hasFloor = true; break; }
                    }
                    if (!hasFloor)
                    {
                        BuilderSpawn.TryPlace(zone, factory, _pathBlueprint, cx, cy);
                    }
                }

                // Step toward target
                int dx = x2 - cx;
                int dy = y2 - cy;
                if (Math.Abs(dx) >= Math.Abs(dy))
                    cx += dx > 0 ? 1 : -1;
                else
                    cy += dy > 0 ? 1 : -1;
            }
        }

        private void ClearAndFloor(Zone zone, EntityFactory factory, int x, int y, string floorBP)
        {
            var cell = zone.GetCell(x, y);
            if (cell == null) return;
            for (int i = cell.Objects.Count - 1; i >= 0; i--)
            {
                if (cell.Objects[i].HasTag("Wall") || cell.Objects[i].HasTag("Terrain"))
                    zone.RemoveEntity(cell.Objects[i]);
            }
            BuilderSpawn.TryPlace(zone, factory, floorBP, x, y);
        }

        private bool Overlaps(Room r, int bx, int by, int bw, int bh)
        {
            return r.X < bx + bw && r.X + r.W > bx &&
                   r.Y < by + bh && r.Y + r.H > by;
        }

        private bool OverlapsAny(Room candidate, List<Room> rooms)
        {
            foreach (var r in rooms)
            {
                if (candidate.X - 1 < r.X + r.W && candidate.X + candidate.W + 1 > r.X &&
                    candidate.Y - 1 < r.Y + r.H && candidate.Y + candidate.H + 1 > r.Y)
                    return true;
            }
            return false;
        }
    }
}

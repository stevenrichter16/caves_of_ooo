using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Approved ground for ordinary authored settlements (2026-10-29). A seed-64 census found every
    /// authored Place except Morrowfast (its own 3D scene) and Sill (its own adapter) drawing almost
    /// entirely glyph ground in the flat 16x24 view, because each biome adapter admits wilderness
    /// only. This adapter reuses art that is already approved for the same identities:
    /// Grass → the Sill settlement lawn (Grovelands: the forest floor), StoneFloor → the Sill room
    /// floors, Sand → Beating sand, RoadStone → the opening road (Beating: the Beating road),
    /// and the plain town Floor → the original town-floor packed earth.
    /// Borrows textures and the current-owner selector; owns only cached tiles/sprites. Ground only:
    /// one plain dry owner per cell; wet, mixed, stacked, hidden, remembered or foreign cells keep
    /// their fallback. Also settlement pools (the Sill river water views) and SandstoneWall (the
    /// Beating wall frames, by the Beating's own rule). Never changes geometry, state or collision.
    /// </summary>
    public sealed class FlatPixelSettlementGroundCatalog : IDisposable
    {
        const int Width = 16, Height = 24;
        public const string TownFloorResourcePath = "Sprites/Live16x24/town-floor";
        public const string SumpholdWaterResourcePath = "Sprites/Live16x24/sodden-flood-water";
        public const string SumpholdBoardResourcePath = "Sprites/Live16x24/sumphold-boards";
        public const string ScorchResourcePath = "Sprites/Live16x24/campfire-scorch";
        readonly FlatPixelFallbackCatalog selector;
        readonly Tile[] lawn, floors, masonry, forest, sand, beatingRoad, road, walls, yard, tree, berry, dryBrush, bush, hearth, scorch, warden, sumpholdWater, sumpholdBoards;
        readonly FlatPixelSillRiverCatalog water;
        readonly FlatPixelMorrowfastRiverCatalog morrowRiver;
        readonly FlatPixelSoddenTravelCatalog fixtures;
        bool disposed;

        public FlatPixelSettlementGroundCatalog(FlatPixelFallbackCatalog borrowedSelector)
            : this(Resources.Load<Texture2D>(FlatPixelSillEnvelopeCatalog.EnvironmentResourcePath),
                Resources.Load<Texture2D>(FlatPixelGrovelandsMaterialsCatalog.GroundResourcePath),
                Resources.Load<Texture2D>(FlatPixelBeatingMaterialsCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningGroundCatalog.ResourcePath),
                Resources.Load<Texture2D>(TownFloorResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.VegetationResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.ResourcePath),
                Resources.Load<Texture2D>(FlatPixelOpeningArtCatalog.StatesResourcePath),
                Resources.Load<Texture2D>(ScorchResourcePath), Resources.Load<Texture2D>(FlatPixelMorrowfastRiverCatalog.ResourcePath),
                Resources.Load<Texture2D>(SumpholdWaterResourcePath), Resources.Load<Texture2D>(SumpholdBoardResourcePath), borrowedSelector) { }

        /// <summary>Each borrowed group is independent: a missing or malformed atlas only leaves
        /// its own identities on the fallback. No Resources reload on failure.</summary>
        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4, FlatPixelFallbackCatalog borrowedSelector)
            : this(sillEnvironment9, forestGround4, beating34, openingGround21, townFloor4, null, null, null, null, null, borrowedSelector) { }

        /// <summary>Also the approved plants (north Tree 0 and DryBrush 3 of 4, base Bush 5 of 10) and
        /// the Sodden boardwalk, reed and peat-bank art, each by its own biome's exact rule.</summary>
        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4,
            Texture2D vegetation4, Texture2D base10, Texture2D soddenTravel28, FlatPixelFallbackCatalog borrowedSelector)
            : this(sillEnvironment9, forestGround4, beating34, openingGround21, townFloor4, vegetation4, base10, soddenTravel28, null, null, borrowedSelector) { }

        /// <summary>Also the settlement hearth: the approved burning campfire (opening-states frame 5 of 12)
        /// and the original scorched-earth stain for its markers (campfire-scorch, 2 frames).</summary>
        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4,
            Texture2D vegetation4, Texture2D base10, Texture2D soddenTravel28, Texture2D states12, Texture2D scorch2,
            FlatPixelFallbackCatalog borrowedSelector)
            : this(sillEnvironment9, forestGround4, beating34, openingGround21, townFloor4,
                vegetation4, base10, soddenTravel28, states12, scorch2, null, borrowedSelector) { }

        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4,
            Texture2D vegetation4, Texture2D base10, Texture2D soddenTravel28, Texture2D states12, Texture2D scorch2,
            Texture2D morrowWater17, FlatPixelFallbackCatalog borrowedSelector)
            : this(sillEnvironment9, forestGround4, beating34, openingGround21, townFloor4,
                vegetation4, base10, soddenTravel28, states12, scorch2, morrowWater17, null, borrowedSelector) { }

        /// <summary>Optional quiet Sumphold surface. Existing injected groups keep original water;
        /// a missing or malformed optional atlas never reloads resources or widens pool authority.</summary>
        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4,
            Texture2D vegetation4, Texture2D base10, Texture2D soddenTravel28, Texture2D states12, Texture2D scorch2,
            Texture2D morrowWater17, Texture2D optionalSumpholdWater128, FlatPixelFallbackCatalog borrowedSelector)
            : this(sillEnvironment9, forestGround4, beating34, openingGround21, townFloor4,
                vegetation4, base10, soddenTravel28, states12, scorch2, morrowWater17, optionalSumpholdWater128, null, borrowedSelector) { }

        /// <summary>Optional Sumphold-only board palette; all owner, topology and reader
        /// authority remains with the existing fixture catalog. Missing art keeps its original views.</summary>
        public FlatPixelSettlementGroundCatalog(Texture2D sillEnvironment9, Texture2D forestGround4,
            Texture2D beating34, Texture2D openingGround21, Texture2D townFloor4,
            Texture2D vegetation4, Texture2D base10, Texture2D soddenTravel28, Texture2D states12, Texture2D scorch2,
            Texture2D morrowWater17, Texture2D optionalSumpholdWater128, Texture2D optionalSumpholdBoards16, FlatPixelFallbackCatalog borrowedSelector)
        {
            selector = borrowedSelector;
            if (selector == null) return;
            lawn = Frames(sillEnvironment9, 9, 0, 4, "lawn");
            floors = Frames(sillEnvironment9, 9, 4, 4, "floor");
            masonry = Frames(sillEnvironment9, 9, 8, 1, "masonry");
            forest = Frames(forestGround4, 4, 0, 4, "forest");
            sand = Frames(beating34, FlatPixelBeatingMaterialsCatalog.FrameCount, 0, 4, "sand");
            beatingRoad = Frames(beating34, FlatPixelBeatingMaterialsCatalog.FrameCount, 32, 2, "beating road");
            road = Frames(openingGround21, 21, 16, 2, "road");
            yard = Frames(townFloor4, 4, 0, 4, "town floor");
            walls = Frames(beating34, FlatPixelBeatingMaterialsCatalog.FrameCount, 16, 2, "sandstone wall");
            water = new FlatPixelSillRiverCatalog(openingGround21, selector, IsSupportedZone, WaterSubstrate);
            sumpholdWater = Frames(optionalSumpholdWater128, 128, 0, 128, "quiet Sumphold water");
            sumpholdBoards = Frames(optionalSumpholdBoards16, 16, 0, 16, "Sumphold boards");
            morrowRiver = new FlatPixelMorrowfastRiverCatalog(morrowWater17, soddenTravel28, selector);
            tree = Frames(vegetation4, 4, 0, 1, "tree");
            berry = Frames(vegetation4, 4, 2, 1, "berry bush");
            dryBrush = Frames(vegetation4, 4, 3, 1, "dry brush");
            bush = Frames(base10, 10, 5, 1, "bush");
            warden = Frames(base10, 10, 9, 1, "warden");
            hearth = Frames(states12, 12, 5, 1, "hearth");
            scorch = Frames(scorch2, 2, 0, 2, "scorch");
            fixtures = new FlatPixelSoddenTravelCatalog(soddenTravel28, base10, null, null, null, selector, null, IsSupportedZone);
        }

        /// <summary>The current cached surface graph of an authored Place other than Morrowfast and
        /// Sill, whose map POI is still that Village. Wilderness and special sites are not ours.</summary>
        public static bool IsSupportedZone(Zone zone)
        {
            if (zone?.ZoneID == null) return false;
            var (x, y, z) = WorldMap.FromZoneID(zone.ZoneID);
            if (x < 0 || z != 0) return false;
            var place = WorldMapAuthoring.PlaceAt(x, y);
            // Earfold keeps the Grovelands floor, even underneath its seats.
            if (!place.HasValue || place.Value.Name == "Sill" || GroveVillage.At(x,y)) return false;
            // Morrowfast (2026-10-31, rank 1): its painted scene is a legacy presenter that flat mode hides,
            // so its authored land is ours while that scene is installed; the roles are the runtime's own.
            if (place.Value.Name == "Morrowfast" && !MorrowfastSceneRuntime.IsActive(zone)) return false;
            var manager = WorldLocationContext.For(zone);
            if (manager?.CachedZones == null || !manager.CachedZones.TryGetValue(zone.ZoneID, out var current)
                || !ReferenceEquals(current, zone)) return false;
            var map = manager.WorldMap;
            if (map?.Tiles == null || map.POIs == null
                || map.Tiles.GetLength(0) != WorldMap.Width || map.Tiles.GetLength(1) != WorldMap.Height
                || map.POIs.GetLength(0) != WorldMap.Width || map.POIs.GetLength(1) != WorldMap.Height) return false;
            var poi = map.GetPOI(x, y);
            return poi != null && poi.Type == POIType.Village && poi.Name == place.Value.Name
                && !LairStacks.HasSavedColumn(manager, zone.ZoneID);
        }

        /// <summary>Current disclosed dry ground of one plain owner, in its biome's approved art.</summary>
        public bool TryResolveGround(Zone zone, int x, int y, out Tile tile, out Entity floor)
        {
            tile = null; floor = null;
            if (!ReadyCell(zone, x, y, out var cell)) return false;
            var state = zone.TileState.Get(x, y);
            if (state != null && !state.IsEmpty) return false;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (IsGroundName(owner.BlueprintName))
                { if (floor != null || !OrdinaryGround(owner)) { floor = null; return false; } floor = owner; }
                else if (MorrowfastRole(owner) is string role)
                { if (floor != null || role == MorrowfastSceneRuntime.WallName) { floor = null; return false; } floor = owner; }
                else if (CompetingGround(owner) && !QuietStair(owner)) { floor = null; return false; }
            }
            if (floor == null) return false;
            tile = MaterialFor(zone, floor, x, y);
            if (tile != null) return true;
            floor = null; return false;
        }

        Tile MaterialFor(Zone zone, Entity floor, int x, int y)
        {
            var (wx, wy, _) = WorldMap.FromZoneID(zone.ZoneID);
            var map = WorldLocationContext.For(zone).WorldMap;
            var biome = map.GetBiome(wx, wy);
            // Intake, Cinderhold, Tally, Quillhold, Gantry and Tine roads read as worn stone/earth,
            // distinct from adjacent yards. Reuse approved road art; no geometry change.
            bool intakeRoad = zone.ZoneID == MarrowstyeCompositionPlan.ZoneID
                && AreaCompositionScope.IsMarrowstyeSite(map.GetPOI(wx, wy))
                || zone.ZoneID == CinderholdCompositionPlan.ZoneID
                && AreaCompositionScope.IsCinderholdSite(map.GetPOI(wx, wy))
                || zone.ZoneID == TallyCompositionPlan.ZoneID && biome == BiomeType.Spread
                && AreaCompositionScope.IsTallySite(map.GetPOI(wx, wy))
                || zone.ZoneID == QuillholdCompositionPlan.ZoneID && biome == BiomeType.Spread
                && AreaCompositionScope.IsQuillholdSite(map.GetPOI(wx, wy))
                || zone.ZoneID == GantryCompositionPlan.ZoneID && biome == BiomeType.Spread
                && AreaCompositionScope.IsGantrySite(map.GetPOI(wx, wy))
                || zone.ZoneID == TineCompositionPlan.ZoneID && biome == BiomeType.Spread
                && AreaCompositionScope.IsTineSite(map.GetPOI(wx, wy));
            return MaterialFor(floor, x, y, biome, intakeRoad);
        }

        // Fixed-address shade admission can reuse actual optional views without
        // adding zone-string parsing or resource loads to the wall paint path.
        Tile MaterialFor(Entity floor, int x, int y, BiomeType biome, bool intakeRoad = false)
        {
            switch (floor.BlueprintName)
            {
                case "Grass": return biome == BiomeType.Grovelands ? Pick(forest, VariantAt(x, y)) : Pick(lawn, VariantAt(x, y));
                case "StoneFloor": return Pick(floors, VariantAt(x, y));
                case "Floor": return Pick(yard, VariantAt(x, y));
                case "Sand": return Pick(sand, VariantAt(x, y));
                case "RoadStone": return biome == BiomeType.Beating || intakeRoad ? Pick(beatingRoad, (x + y) & 1) : Pick(road, (x + y) & 1);
                case "TepuiStone":
                    string role = MorrowfastRole(floor);
                    return role == MorrowfastSceneRuntime.GroundName ? Pick(forest, VariantAt(x, y))
                        : role == MorrowfastSceneRuntime.FloorName ? Pick(floors, VariantAt(x, y)) : null;
                default: return null;
            }
        }

        /// <summary>Static memory, as Sill keeps it: only the fallback-selected remembered owner, by its
        /// static identity (plain ground owner or SandstoneWall), in the same frame it shows when seen.
        /// No live tile state, wall condition or neighbour is read; water is live state and is never kept.
        /// The caller applies the single memory dim and grants no reader or collision authority.</summary>
        public bool TryResolveRemembered(Zone zone, int x, int y, Entity owner, out Tile groundTile, out Tile wallTile)
        {
            groundTile = null; wallTile = null;
            if (disposed || selector == null || owner == null || !IsSupportedZone(zone)) return false;
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != zone || cell.X != x || cell.Y != y || !cell.Explored || cell.IsVisible
                || !selector.TryResolve(zone, x, y, out var selected) || !selected.Remembered
                || !ReferenceEquals(selected.Owner, owner)) return false;
            if (IsGroundName(owner.BlueprintName))
            {
                if (!OrdinaryGround(owner)) return false;
                groundTile = MaterialFor(zone, owner, x, y);
            }
            else if (MorrowfastRole(owner) is string role)
            {
                if (role == MorrowfastSceneRuntime.WallName) wallTile = Pick(masonry, 0);
                else groundTile = MaterialFor(zone, owner, x, y);
            }
            else if (owner.BlueprintName == "SandstoneWall")
            {
                // Static ownership only; the live Beating rule reads HP and temperature.
                var r = Owned<RenderPart>(owner);
                if (r == null || r.RenderString != "#" || !owner.HasTag("Wall") || !owner.HasPart<DestructiblePart>()
                    || owner.GetPart<MaterialPart>()?.MaterialID != "Stone") return false;
                wallTile = Pick(walls, (x + y) & 1);
            }
            return groundTile != null || wallTile != null;
        }

        /// <summary>Settlement pools reuse the Sill river's water views and pool rules: one real
        /// permanent-water WaterPuddle on plain Grass, Sand, StoneFloor or Floor. Bank edges follow
        /// disclosed dry neighbours; any second state or other terrain keeps the fallback.</summary>
        public bool TryResolveWaterGround(Zone zone, int x, int y, out Tile tile, out Entity source)
        {
            tile = null; source = null;
            if (disposed) return false;
            if (morrowRiver != null && morrowRiver.TryResolveWater(zone, x, y, out tile, out source)) return true;
            if (water == null || !water.TryResolveWaterGround(zone, x, y, out tile, out source)) return false;
            // Only replace a successfully resolved real pool. Keep its disclosed dry-bank
            // mask and owner; do not borrow the ownerless flood-water resolver's authority.
            if (sumpholdWater != null && (zone.ZoneID == SumpholdCompositionPlan.ZoneID
                || zone.ZoneID == "Overworld.5.9.0" || zone.ZoneID == TineCompositionPlan.ZoneID
                || zone.ZoneID == DrownedLedgerCompositionPlan.ZoneID || zone.ZoneID == "Overworld.16.1.0"))
            {
                var map = WorldLocationContext.For(zone).WorldMap; // Sill resolver proved current settlement authority.
                int mask = (int)tile.sprite.rect.x / Width;
                bool quietSurface = zone.ZoneID == SumpholdCompositionPlan.ZoneID
                    ? map.GetBiome(15, 6) == BiomeType.Spread && AreaCompositionScope.IsSumpholdSite(map.GetPOI(15, 6))
                    : zone.ZoneID == TineCompositionPlan.ZoneID
                        ? map.GetBiome(13, 7) == BiomeType.Spread && AreaCompositionScope.IsTineSite(map.GetPOI(13, 7))
                        : zone.ZoneID == DrownedLedgerCompositionPlan.ZoneID
                            ? map.GetBiome(17, 5) == BiomeType.Sodden && AreaCompositionScope.IsDrownedLedgerSite(map.GetPOI(17, 5))
                            : zone.ZoneID == "Overworld.16.1.0"
                                ? map.GetBiome(16, 1) == BiomeType.Sodden
                                    && map.GetPOI(16, 1).Faction == "CatacombFolk"
                                    && string.IsNullOrEmpty(map.GetPOI(16, 1).Profile)
                                : map.GetBiome(5, 9) == BiomeType.Spread && string.IsNullOrEmpty(map.GetPOI(5, 9).Profile);
                if (mask >= 0 && mask < 16 && quietSurface)
                    tile = sumpholdWater[FlatPixelFloodWaterCatalog.SurfaceVariant(x, y) * 16 + mask];
            }
            return true;
        }

        internal Tile MorrowfastBridge(Zone zone, int x, int y)
            => disposed ? null : morrowRiver?.Bridge(zone, x, y);

        /// <summary>A selected SandstoneWall (Beating wall frames), Bush or Tree (Spread rule), DryBrush
        /// (Beating rule) or Duckboard, Reeds or PeatBank (Sodden rule and art), each judged exactly as
        /// its own biome judges it. Collision and the owners themselves are unchanged.</summary>
        public bool TryResolveForeground(Zone zone, int x, int y, Entity owner, out Tile tile)
        {
            tile = null;
            if (!ReadyCell(zone, x, y, out _) || owner == null
                || !selector.TryResolve(zone, x, y, out var picked) || picked.Remembered || !ReferenceEquals(picked.Owner, owner)) return false;
            switch (owner.BlueprintName)
            {
                case "SandstoneWall":
                    int frame = FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(owner, x, y);
                    tile = frame < 0 ? null : Pick(walls, frame - 16); break;
                case "Bush": tile = FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner) ? Pick(bush, 0) : null; break;
                case "TepuiStone": tile = MorrowfastRole(owner) == MorrowfastSceneRuntime.WallName ? Pick(masonry, 0) : null; break;
                case "Tree": tile = FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner) ? Pick(tree, 0) : null; break;
                case "BerryBush": tile = FlatPixelSpreadEnvironmentCatalog.IsEligibleBerryBush(owner) ? Pick(berry, 0) : null; break;
                case "DryBrush": tile = FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner) ? Pick(dryBrush, 0) : null; break;
                case "Campfire": tile = OrdinaryHearth(owner) ? Pick(hearth, 0) : null; break;
                case "Warden": tile = CanonicalWarden(owner) ? Pick(warden, 0) : null; break;
                case "CampfireGroundMarker": tile = OrdinaryScorch(owner) ? Pick(scorch, (x + y) & 1) : null; break;
                case "Duckboard": case "Reeds": case "PeatBank":
                    if (fixtures == null || !fixtures.TryResolveForeground(zone, x, y, owner, out tile)) return false;
                    if (UsesSumpholdBoards(zone, owner))
                    {
                        int mask = (int)tile.sprite.rect.x / Width;
                        if (mask >= 0 && mask < 16) tile = sumpholdBoards[mask];
                    }
                    return true;
            }
            return tile != null;
        }

        /// <summary>The reader may show the exact current ground owner, even beneath the player.</summary>
        public bool TryGetSubjectSprite(Zone zone, Entity owner, int x, int y, out Sprite sprite)
        {
            sprite = null;
            if (owner == null) return false;
            if (owner.BlueprintName == "Duckboard" || owner.BlueprintName == "Reeds" || owner.BlueprintName == "PeatBank")
            {
                if (fixtures == null || !fixtures.TryGetSubjectSprite(zone, owner, x, y, out sprite)) return false;
                // The fixture reader deliberately uses isolated frame0, including below actors.
                if (UsesSumpholdBoards(zone, owner)) sprite = sumpholdBoards[0].sprite;
                return true;
            }
            if (owner.BlueprintName == "SandstoneWall" || owner.BlueprintName == "Bush" || owner.BlueprintName == "Tree" || owner.BlueprintName == "BerryBush"
                || owner.BlueprintName == "TepuiStone" && MorrowfastRole(owner) == MorrowfastSceneRuntime.WallName
                || owner.BlueprintName == "DryBrush" || owner.BlueprintName == "Campfire" || owner.BlueprintName == "CampfireGroundMarker"
                || owner.BlueprintName == "Warden")
            {
                if (!TryResolveForeground(zone, x, y, owner, out var body)) return false;
                sprite = body.sprite; return sprite != null;
            }
            if (owner.BlueprintName == "WaterPuddle")
            {
                if (TryResolveWaterGround(zone, x, y, out var waterTile, out var waterOwner) && ReferenceEquals(owner, waterOwner))
                { sprite = waterTile.sprite; return sprite != null; }
                return false;
            }
            // The installed Morrowfast scene expresses turf and flagstones as
            // canonical named TepuiStone roles. Use the same exact-owner ground
            // resolution as their world view, including beneath a covering actor.
            string groundRole = MorrowfastRole(owner);
            if (!IsGroundName(owner.BlueprintName) && groundRole != MorrowfastSceneRuntime.GroundName
                && groundRole != MorrowfastSceneRuntime.FloorName) return false;
            if (!TryResolveGround(zone, x, y, out var tile, out var floor) || !ReferenceEquals(floor, owner)) return false;
            sprite = tile.sprite; return sprite != null;
        }

        public static FlatPixelGreyboxGround GroundKind(Entity floor)
            => floor?.BlueprintName == "RoadStone" ? FlatPixelGreyboxGround.Road
                : floor?.BlueprintName == "StoneFloor" || floor?.BlueprintName == "Floor"
                    ? FlatPixelGreyboxGround.StoneFloor : FlatPixelGreyboxGround.Ground; // plain Floor: the greybox's own floor kind

        bool ReadyCell(Zone zone, int x, int y, out Cell cell)
        {
            cell = null;
            if (disposed || selector == null || !IsSupportedZone(zone)) return false;
            cell = zone.GetCell(x, y);
            return cell != null && cell.ParentZone == zone && cell.X == x && cell.Y == y && cell.Explored && cell.IsVisible
                && selector.TryResolve(zone, x, y, out var selected) && !selected.Remembered;
        }
        static Tile Pick(Tile[] tiles, int i) => tiles == null || i < 0 || i >= tiles.Length ? null : tiles[i];
        /// <summary>Morrowfast's authored land, by the role its runtime named it (MorrowfastSceneRuntime.NameTerrain):
        /// grove turf and flagstone floor stand open, the house wall is solid and opaque. Only the runtime's own
        /// TepuiStone (its terrain tag), canonical and plain; anything renamed, retagged or foreign keeps its glyph.</summary>
        internal static string MorrowfastRole(Entity owner)
        {
            if (owner?.BlueprintName != "TepuiStone" || !owner.HasTag(MorrowfastSceneRuntime.TerrainTag) || !Plain(owner)
                || ForeignMeaning(owner) || !owner.HasTag("Terrain")) return null;
            var r = Owned<RenderPart>(owner); var p = Owned<PhysicsPart>(owner);
            if (r.RenderLayer != 0 || r.RenderString != "." || r.ColorString != "&y" || !string.IsNullOrEmpty(r.BackgroundColor)) return null;
            bool wall = p.Solid && owner.HasTag("Solid") && owner.HasTag("Wall");
            bool open = !p.Solid && !owner.HasTag("Solid") && !owner.HasTag("Wall");
            if (r.DisplayName == MorrowfastSceneRuntime.WallName) return wall ? r.DisplayName : null;
            if (r.DisplayName == MorrowfastSceneRuntime.GroundName || r.DisplayName == MorrowfastSceneRuntime.FloorName) return open ? r.DisplayName : null;
            return null;
        }

        /// <summary>Bounded Marrowstye masonry receiver: one disclosed empty dry
        /// ground owner with a real cached native tile. Hidden occupants do not
        /// influence shade; any disclosed object or state withdraws it.</summary>
        internal bool CanReceiveMarrowstyeWallShadow(Zone zone, int x, int y)
            => CanReceiveSettlementWallShadow(zone, x, y, false);

        internal bool CanReceiveCinderholdWallShadow(Zone zone, int x, int y)
            => CanReceiveSettlementWallShadow(zone, x, y, false, true);

        /// <summary>Sumphold's bounded shelter pilot uses only its disclosed
        /// empty yard/stone floors. Boards, water and other materials stay clear.</summary>
        internal bool CanReceiveSumpholdWallShadow(Zone zone, int x, int y)
            => CanReceiveSettlementWallShadow(zone, x, y, false, false, true);

        /// <summary>Last Counter masonry casts only onto one disclosed empty
        /// yard or stone floor, using the already admitted native wall body.</summary>
        internal bool CanReceiveLastCounterWallShadow(Zone zone, int x, int y, Entity source)
        {
            if (zone?.ZoneID != LastCounterCompositionPlan.ZoneID || !IsSupportedZone(zone)
                || source?.BlueprintName != "SandstoneWall" || !Plain(source) || ForeignMeaning(source)) return false;
            var map = WorldLocationContext.For(zone).WorldMap;
            if (map.GetBiome(18, 18) != BiomeType.Beating
                || !AreaCompositionScope.IsLastCounterSite(map.GetPOI(18, 18))
                || !TryResolveForeground(zone, x, y - 1, source, out _)
                || !TryResolveGround(zone, x, y, out _, out var floor)
                || floor.BlueprintName != "Floor" && floor.BlueprintName != "StoneFloor") return false;
            var sourceCell = zone.GetCell(x, y - 1);
            if (!Placed(zone, sourceCell, source)) return false;
            var sourceState = zone.TileState.Get(x, y - 1);
            if (sourceState != null && !sourceState.IsEmpty) return false;
            var cell = zone.GetCell(x, y);
            foreach (var owner in cell.Occupants)
                if (Placed(zone, cell, owner) && VisiblePhysicalOwner(owner) && !ReferenceEquals(owner, floor)) return false;
            return true;
        }

        internal bool CanReceiveGantryWallShadow(Zone zone, int x, int y, Entity source)
        {
            if (zone?.ZoneID != GantryCompositionPlan.ZoneID || !Plain(source) || ForeignMeaning(source)
                || !GantryCompositionBuilder.Valid(source, FlatPixelWildFaunaCatalog.GantryTimberBlueprint)
                || Owned<MaterialPart>(source) == null || Owned<ThermalPart>(source) == null
                || Owned<DestructiblePart>(source) == null) return false;
            var cell = zone.GetCell(x, y - 1);
            var render = Owned<RenderPart>(source);
            if (cell == null || !cell.Explored || !cell.IsVisible || !Placed(zone, cell, source)
                || render.ColorString != "&y" || render.RenderLayer != 1) return false;
            var state = zone.TileState.Get(x, y - 1);
            return (state == null || state.IsEmpty) && CanReceiveSettlementWallShadow(zone, x, y, true);
        }

        bool CanReceiveSettlementWallShadow(Zone zone, int x, int y, bool gantry, bool cinderhold = false, bool sumphold = false)
        {
            if (disposed || zone?.ZoneID != (sumphold ? SumpholdCompositionPlan.ZoneID : gantry ? GantryCompositionPlan.ZoneID : cinderhold ? CinderholdCompositionPlan.ZoneID : MarrowstyeCompositionPlan.ZoneID)) return false;
            var manager = WorldLocationContext.For(zone);
            if (manager?.CachedZones == null || !manager.CachedZones.TryGetValue(zone.ZoneID, out var current)
                || !ReferenceEquals(current, zone)) return false;
            var map = manager.WorldMap;
            if (map?.Tiles == null || map.POIs == null
                || map.Tiles.GetLength(0) != WorldMap.Width || map.Tiles.GetLength(1) != WorldMap.Height
                || map.POIs.GetLength(0) != WorldMap.Width || map.POIs.GetLength(1) != WorldMap.Height) return false;
            int wx = sumphold ? 15 : gantry ? 7 : cinderhold ? 6 : 12, wy = sumphold ? 6 : gantry ? 8 : cinderhold ? 6 : 12;
            var poi = map.GetPOI(wx, wy);
            if (poi?.Name != (sumphold ? "Sumphold" : gantry ? "Gantry" : cinderhold ? "Cinderhold" : "Marrowstye")
                || !(sumphold ? AreaCompositionScope.IsSumpholdSite(poi) : gantry ? AreaCompositionScope.IsGantrySite(poi) : cinderhold ? AreaCompositionScope.IsCinderholdSite(poi) : AreaCompositionScope.IsMarrowstyeSite(poi))
                || sumphold && map.GetBiome(wx, wy) != BiomeType.Spread
                || LairStacks.HasSavedColumn(manager, zone.ZoneID)) return false;
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.ParentZone != zone || cell.X != x || cell.Y != y
                || !cell.Explored || !cell.IsVisible) return false;
            var state = zone.TileState.Get(x, y);
            if (state != null && !state.IsEmpty) return false;
            Entity floor = null;
            foreach (var owner in cell.Occupants)
            {
                if (!Placed(zone, cell, owner) || !VisiblePhysicalOwner(owner)) continue;
                if (sumphold && owner.BlueprintName != "Floor" && owner.BlueprintName != "StoneFloor") return false;
                if (floor != null || (owner.BlueprintName != "Floor" && owner.BlueprintName != "StoneFloor"
                    && owner.BlueprintName != "RoadStone" && owner.BlueprintName != "Grass")
                    || !OrdinaryGround(owner)) return false;
                floor = owner;
            }
            var biome = map.GetBiome(wx, wy);
            return floor != null && MaterialFor(floor, x, y, biome,
                intakeRoad: !sumphold && (!gantry || biome == BiomeType.Spread)) != null;
        }

        static bool IsGroundName(string name) => name == "Grass" || name == "StoneFloor" || name == "Sand" || name == "RoadStone" || name == "Floor";

        internal static bool OrdinaryGround(Entity owner)
        {
            if (!Plain(owner) || ForeignMeaning(owner) || !owner.HasTag("Terrain") || owner.HasTag("Wall") || owner.HasTag("Solid")
                || owner.HasTag("Barren") || Owned<PhysicsPart>(owner).Solid || owner.HasPart<MaterialPart>()
                || owner.HasPart<ThermalPart>() || owner.HasPart<DestructiblePart>()) return false;
            var r = Owned<RenderPart>(owner);
            if (r.RenderLayer != 0) return false;
            switch (owner.BlueprintName)
            {
                case "Grass":
                    return owner.HasTag("Vegetation") && owner.HasTag("Plantable") && r.RenderString == "." && r.ColorString == "&g"
                        && r.BackgroundColor == "^g" && r.GlyphVariants == "...,.'`";
                case "Sand":
                    return !owner.HasTag("Vegetation") && r.RenderString == "." && r.ColorString == "&W"
                        && r.BackgroundColor == "^w" && r.GlyphVariants == "...,.'`";
                case "StoneFloor":
                    return !owner.HasTag("Vegetation") && r.RenderString == "." && r.ColorString == "&y"
                        && string.IsNullOrEmpty(r.BackgroundColor) && r.GlyphVariants == "...,.'`";
                case "RoadStone":
                    return !owner.HasTag("Vegetation") && r.RenderString == "=" && r.ColorString == "&y"
                        && string.IsNullOrEmpty(r.BackgroundColor) && string.IsNullOrEmpty(r.GlyphVariants);
                case "Floor":
                    return !owner.HasTag("Vegetation") && r.RenderString == "." && r.ColorString == "&K"
                        && string.IsNullOrEmpty(r.BackgroundColor) && r.GlyphVariants == "...,.'`";
                default: return false;
            }
        }
        // At the Quiet's Door a stair can sit in the river. As in the
        // Stump, only the plain, visible entrance can share a water tile.
        static bool QuietStair(Entity owner)
            => owner.BlueprintName=="StairsDown" && owner.SpatialZone?.ZoneID==PeatWorksRelief.QuietDoor
                && PeatWorksRelief.Supports(owner.SpatialZone)
                && FlatPixelStumpMaterialsCatalog.OrdinaryWetStair(owner);

        static bool WaterSubstrate(Entity owner)
            => FlatPixelSillRiverCatalog.OrdinaryGrass(owner) || QuietStair(owner)
                || owner.BlueprintName != "Grass" && owner.BlueprintName != "RoadStone" && OrdinaryGround(owner)
                // Old Salt-Vault saves can have a hearth on the river. These two
                // ordinary objects add no liquid. Still require one canonical
                // permanent pool and respect the selected foreground owner.
                || owner.SpatialZone?.ZoneID == StillleafSaltVault.ZoneId && (OrdinaryScorch(owner) || OrdinaryHearth(owner));
        static bool Plain(Entity owner)
        {
            if (owner == null || owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")) return false;
            var render = Owned<RenderPart>(owner); var physics = Owned<PhysicsPart>(owner);
            if (render == null || !render.Visible || physics == null || physics.Takeable || physics.InInventory != null || physics.Equipped != null
                || !string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant)
                || !string.IsNullOrEmpty(render.DetailColor) || !string.IsNullOrEmpty(render.TileColor)) return false;
            if (owner.HasPart<StackerPart>()) { var s = Owned<StackerPart>(owner); if (s == null || s.StackCount <= 0) return false; }
            if (owner.HasPart<StatusEffectsPart>())
            { var e = Owned<StatusEffectsPart>(owner); if (e == null || e.GetRenderColorOverride() != null) return false; }
            if (!owner.HasPart<SpatialFootprintPart>()) return true;
            var footprint = Owned<SpatialFootprintPart>(owner);
            return footprint != null && footprint.Offsets.Length == 1 && footprint.Offsets[0] == Vector2Int.zero;
        }
        static bool Placed(Zone zone, Cell cell, Entity owner)
        {
            if (owner == null || owner.SpatialZone != zone) return false;
            var anchor = zone.GetEntityCell(owner);
            if (anchor == null || !anchor.Objects.Contains(owner)) return false;
            var footprint = owner.GetPart<SpatialFootprintPart>();
            return footprint == null ? anchor == cell : footprint.ParentEntity == owner && zone.IsFootprintCurrent(owner)
                && SpatialQuery.DistanceToCell(zone, owner, cell.X, cell.Y) == 0;
        }
        static bool VisiblePhysicalOwner(Entity owner)
        {
            var r = Owned<RenderPart>(owner); var p = Owned<PhysicsPart>(owner); var stack = owner.GetPart<StackerPart>();
            return r != null && r.Visible && p != null && p.InInventory == null && p.Equipped == null
                && (stack == null || stack.ParentEntity == owner && stack.StackCount > 0);
        }
        /// <summary>Other terrain, liquids, cultivation, markers and step triggers make the floor
        /// ambiguous; walls, props, actors and items stand on it and do not.</summary>
        static bool CompetingGround(Entity owner)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>()
                || owner.HasPart<LiquidPoolPart>() || BloomSporeArt.BlocksGround(owner) || owner.HasPart<TileStateSourcePart>()
                || owner.HasPart<TriggerOnStepPart>() || owner.HasPart<FiniteLiquidFilmPart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker")
                || owner.HasTag("Terrain") && !owner.HasTag("Wall") && !StandsOnGround(owner);
        /// <summary>Low plants and boardwalks drawn natively above the real settlement ground; their
        /// art is see-through, so the ground beneath stays visible instead of a black box.</summary>
        static bool StandsOnGround(Entity owner)
            => owner.BlueprintName == "Bush" && FlatPixelSpreadEnvironmentCatalog.IsEligiblePlant(owner)
                || FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner)
                || (owner.BlueprintName == "Duckboard" || owner.BlueprintName == "Reeds") && FlatPixelSoddenTravelCatalog.IsSettlementFixture(owner, 0, 0)
                || OrdinaryHearth(owner) || OrdinaryScorch(owner);
        /// <summary>An ordinary settlement hearth: its own CampfirePart without finite cooking (a permanent lit
        /// fire whose glyph flickers), canonical '*' terrain with heat and fuel. Finite-cooking fires have real
        /// cold/hot/burning states that this adapter does not read.</summary>
        public static bool IsOrdinaryHearth(Entity owner) => OrdinaryHearth(owner);
        static bool OrdinaryHearth(Entity owner)
        {
            if (owner?.BlueprintName != "Campfire" || !Plain(owner) || !owner.HasTag("Terrain") || owner.HasTag("Wall")) return false;
            var fire = Owned<CampfirePart>(owner); var r = Owned<RenderPart>(owner);
            return fire != null && !fire.FiniteCooking && Owned<ThermalPart>(owner) != null && Owned<FuelPart>(owner) != null
                && r.RenderString == "*" && r.ColorString == "&R" && string.IsNullOrEmpty(r.BackgroundColor) && string.IsNullOrEmpty(r.GlyphVariants)
                && !owner.HasPart<ContainerPart>() && !owner.HasPart<DoorPart>() && !owner.HasPart<LiquidPoolPart>() && !owner.HasPart<TileStateSourcePart>();
        }
        /// <summary>A settlement's living Warden, the same blueprint as the opening's: canonical red '@'
        /// actor layer, its own body, brain, guard duty and conversation, alive and untinted. Drawn only in
        /// settlement zones, so the opening's own Warden path is untouched.</summary>
        static bool CanonicalWarden(Entity owner)
        {
            if (owner?.BlueprintName != "Warden" || !owner.HasTag("Creature") || owner.HasTag("Player") || owner.HasTag("Item")
                || owner.HasTag("Corpse")) return false;
            var r = Owned<RenderPart>(owner); var p = Owned<PhysicsPart>(owner); var hp = owner.GetStat("Hitpoints");
            if (r == null || !r.Visible || r.RenderLayer != 10 || r.RenderString != "@" || r.ColorString != "&r"
                || !string.IsNullOrEmpty(r.BackgroundColor) || !string.IsNullOrEmpty(r.VisualID) || !string.IsNullOrEmpty(r.VisualVariant)
                || !string.IsNullOrEmpty(r.GlyphVariants) || p == null || p.Takeable || p.InInventory != null || p.Equipped != null
                || Owned<Body>(owner) == null || Owned<BrainPart>(owner) == null || Owned<AIGuardPart>(owner) == null
                || Owned<ConversationPart>(owner) == null || hp == null || hp.BaseValue <= 0) return false;
            if (owner.HasPart<StatusEffectsPart>())
            { var e = Owned<StatusEffectsPart>(owner); if (e == null || e.GetRenderColorOverride() != null) return false; }
            return !owner.HasPart<SpatialFootprintPart>() || Owned<SpatialFootprintPart>(owner)?.Offsets.Length == 1;
        }
        /// <summary>The plain scorched-earth marker around a hearth: canonical red '.' terrain, nothing else.</summary>
        internal static bool OrdinaryScorch(Entity owner)
        {
            if (owner?.BlueprintName != "CampfireGroundMarker" || !Plain(owner) || ForeignMeaning(owner) || !owner.HasTag("Terrain")
                || owner.HasTag("Wall") || owner.HasTag("Solid") || owner.HasPart<MaterialPart>() || owner.HasPart<ThermalPart>()
                || owner.HasPart<DestructiblePart>()) return false;
            var r = Owned<RenderPart>(owner);
            return r.RenderString == "." && r.ColorString == "&R" && r.RenderLayer == 0
                && string.IsNullOrEmpty(r.BackgroundColor) && string.IsNullOrEmpty(r.GlyphVariants);
        }
        static bool ForeignMeaning(Entity owner)
            => owner.HasPart<CropPart>() || owner.HasPart<FieldHarvestPart>() || owner.HasPart<CultivatedSoilPart>() || owner.HasPart<HarvestablePart>()
                || owner.HasPart<RepairablePart>() || owner.HasPart<DoorPart>() || owner.HasPart<ContainerPart>() || owner.HasPart<BrainPart>() || owner.HasPart<Body>()
                || owner.HasPart<LiquidPoolPart>() || owner.HasPart<GasPoolPart>() || owner.HasPart<TileStateSourcePart>() || owner.HasPart<TriggerOnStepPart>()
                || owner.HasPart<WellPart>() || owner.HasPart<ForgePart>() || owner.HasPart<AlchemyStillPart>() || owner.HasPart<CampfirePart>() || owner.HasPart<TorchLightPart>()
                || owner.HasTag("WellGroundMarker") || owner.HasTag("OvenGroundMarker") || owner.HasTag("LanternGroundMarker");
        static T Owned<T>(Entity owner) where T : Part
        {
            T found = null;
            for (int i = 0; i < owner.Parts.Count; i++)
                if (owner.Parts[i] is T part) { if (found != null || part.ParentEntity != owner) return null; found = part; }
            return found;
        }
        /// <summary>Same quiet-majority variant rule as the Spread, Beating and Sill adapters.</summary>
        static int VariantAt(int x, int y)
        {
            uint value = unchecked((uint)x * 0x9e3779b1u ^ (uint)y * 0x85ebca77u);
            value ^= value >> 16; value = unchecked(value * 0x7feb352du); value ^= value >> 15;
            return (value & 15u) < 12u ? 0 : 1 + (int)((value >> 4) % 3u);
        }
        // Call only after the fixture resolver has proved current settlement/cell/owner authority.
        bool UsesSumpholdBoards(Zone zone, Entity owner)
        {
            if (sumpholdBoards == null || owner.BlueprintName != "Duckboard" || zone.ZoneID != SumpholdCompositionPlan.ZoneID) return false;
            var map = WorldLocationContext.For(zone).WorldMap;
            return map.GetBiome(15, 6) == BiomeType.Spread && AreaCompositionScope.IsSumpholdSite(map.GetPOI(15, 6));
        }

        internal static Tile[] Frames(Texture2D texture, int atlasCount, int start, int count, string group)
        {
            if (texture == null || texture.width != atlasCount * Width || texture.height != Height) return null;
            var tiles = new Tile[count];
            for (int i = 0; i < count; i++)
            {
                var sprite = Sprite.Create(texture, new Rect((start + i) * Width, 0, Width, Height), new Vector2(.5f, .5f), Width, 0, SpriteMeshType.FullRect);
                sprite.name = "Live16x24 Settlement " + group + " " + i; sprite.hideFlags = HideFlags.HideAndDontSave;
                var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = sprite.name; tile.hideFlags = HideFlags.HideAndDontSave;
                tile.sprite = sprite; tile.flags = TileFlags.None; tile.colliderType = Tile.ColliderType.None; tiles[i] = tile;
            }
            return tiles;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            water?.Dispose(); fixtures?.Dispose(); morrowRiver?.Dispose();
            foreach (var group in new[] { lawn, floors, masonry, forest, sand, beatingRoad, road, walls, yard, tree, berry, dryBrush, bush, hearth, scorch, warden, sumpholdWater, sumpholdBoards })
            {
                if (group == null) continue;
                foreach (var tile in group) { if (tile == null) continue; DestroyOwned(tile.sprite); DestroyOwned(tile); }
            }
        }
        static void DestroyOwned(Object value)
        { if (value == null) return; if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value); }
    }
}

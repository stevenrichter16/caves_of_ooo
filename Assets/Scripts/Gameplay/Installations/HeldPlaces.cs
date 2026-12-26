using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Where a carried fixture may be set down (Docs/HOME-BASE-DESIGN.md sections 7.1 and 7.2, slice PB1). A pure function of saved data: the
    /// world map, the plan tables and the zone's saved entities. Nothing here reads generation-time state such as <c>Zone.GenReservedCells</c>
    /// (it is not serialised), so a placement decided after a save round trip agrees with one decided before it.
    /// </summary>
    public enum HeldPlaceZoneClass
    {
        /// <summary>Not an overworld zone id, or out of the map.</summary>
        Unsupported,
        /// <summary>A zone that holds a point of interest: villages, camps, lairs, Choir nodes, catacomb villages, Root, sinkholes, scenes.</summary>
        PoiZone,
        /// <summary>The opening's pinned zones, authored wilderness scenes, the rare-encounter pair, regional-situation zones and similar.</summary>
        ProtectedGround,
        /// <summary>A surface biome outside the allow-list (Grovelands, Overwrit, caves).</summary>
        DisallowedBiome,
        /// <summary>A Spread exploration family owns the zone; its composer reads the ordinary owners.</summary>
        FamilyOwned,
        /// <summary>Ordinary wild surface ground in an allowed biome.</summary>
        WildSurface,
        /// <summary>Underground. Refused in v1 until the column audit (PB7).</summary>
        Column
    }

    public static class HeldPlaceZones
    {
        /// <summary>Surface biomes that may take a set-down fixture. Grovelands is excluded by Choir law (everything there is somebody); the Overwrit by canon.</summary>
        public static readonly BiomeType[] AllowedBiomes = { BiomeType.Spread, BiomeType.Sodden, BiomeType.Beating, BiomeType.Stump };

        /// <summary>
        /// Zones refused on top of <c>WaysitePlan</c>'s exclusions. 11.11.0 is the opening trapper's-store yard (opening-only extras and a yard-duty guard) and is the one opening worksite
        /// that list misses (independent family audit, Docs/HOME-BASE-IMPLEMENTATION.md). Data, not logic: add an address here to protect a place.
        /// </summary>
        public static readonly string[] ProtectedExtras = { "Overworld.11.11.0" };

        public static HeldPlaceZoneClass Classify(OverworldZoneManager manager, string zoneId)
        {
            if (manager == null || string.IsNullOrEmpty(zoneId) || !zoneId.StartsWith("Overworld.", StringComparison.Ordinal)) return HeldPlaceZoneClass.Unsupported;
            var (x, y, z) = WorldMap.FromZoneID(zoneId);
            if (!WorldMapAuthoring.InBounds(x, y)) return HeldPlaceZoneClass.Unsupported;
            if (z > 0) return HeldPlaceZoneClass.Column;
            if (z < 0) return HeldPlaceZoneClass.Unsupported;
            if (manager.WorldMap?.GetPOI(x, y) != null) return HeldPlaceZoneClass.PoiZone;
            if (!WaysitePlan.IsEligibleIgnoringFamily(manager, zoneId)
                || Array.IndexOf(OverworldZoneManager.AuthoredWildernessZoneIDs, zoneId) >= 0
                || Array.IndexOf(ProtectedExtras, zoneId) >= 0
                || zoneId == MultiCellPilotRuntime.ZoneID) return HeldPlaceZoneClass.ProtectedGround;
            if (manager.WorldMap == null || Array.IndexOf(AllowedBiomes, manager.WorldMap.GetBiome(x, y)) < 0) return HeldPlaceZoneClass.DisallowedBiome;
            if (WaysitePlan.IsFamilyOwned(manager, zoneId)) return HeldPlaceZoneClass.FamilyOwned;
            return HeldPlaceZoneClass.WildSurface;
        }

        internal static bool CampKit(string kind) => kind is CampKinds.Bedroll or CampKinds.Hearth
            or CampKinds.Box or CampKinds.Awning or CampKinds.Bench or CampKinds.Chest;

        // A traveller with camp gear can read the ground they are standing on.
        // No survey of other tiles, zone generation, or promise of a usable cell.
        public static string CampAreaLine(Entity player, Zone zone, Cell cell)
        {
            if (!WorldMap.IsWorldMapZoneID(zone?.ZoneID) || player == null || player.SpatialZone != zone
                || cell == null || !cell.IsVisible || !cell.Explored || cell != zone.GetEntityCell(player)
                || player.GetPart<InventoryPart>() is not InventoryPart pack || pack.ParentEntity != player
                || !pack.Objects.Any(item => PackableFixturePart.IsInertKit(item)
                    && CampKit(item.GetPart<PackableFixturePart>().Kind)
                    && item.GetPart<PhysicsPart>()?.InInventory == player))
                return null;

            var world = WorldLocationContext.For(zone);
            if (world?.WorldMap == null) return null;
            foreach (var tile in cell.Objects)
            {
                var map = tile.GetPart<WorldMapCellPart>();
                if (map == null || map.ParentEntity != tile || !WorldMapAuthoring.InBounds(map.WorldX, map.WorldY)) continue;
                var (x, y) = WorldMap.WorldCellToZoneCell(map.WorldX, map.WorldY);
                if (cell.X != x || cell.Y != y) return null;
                string area = WorldMap.ToZoneID(map.WorldX, map.WorldY, 0);
                return RefusalCode(Classify(world, area)) == null
                    ? "Camp: seek a clear spot." : "Camp: no general camping.";
            }
            return null;
        }

        /// <summary>The refusal code for a class, or null when the class admits placement.</summary>
        public static string RefusalCode(HeldPlaceZoneClass zoneClass)
        {
            switch (zoneClass)
            {
                case HeldPlaceZoneClass.WildSurface: return null;
                case HeldPlaceZoneClass.PoiZone: return PlacementCheck.PoiZone;
                case HeldPlaceZoneClass.ProtectedGround: return PlacementCheck.ProtectedGround;
                case HeldPlaceZoneClass.DisallowedBiome: return PlacementCheck.Biome;
                // Lifted after an independent audit of every family consumer: each is generation-only or bound to references saved at generation, and every selector honours the
                // Owned tag a set-down fixture carries. The class stays so tests and readers can still tell a family zone; only the refusal is gone.
                case HeldPlaceZoneClass.FamilyOwned: return null;
                case HeldPlaceZoneClass.Column: return PlacementCheck.ColumnPending;
                default: return PlacementCheck.UnsupportedZone;
            }
        }
    }

    /// <summary>What a placement needs to know about the fixture being set down. Mirrors the data row in the design (section 5.1) so the check never reads a blueprint list.</summary>
    public struct PlacementSpec
    {
        /// <summary>Whether the standing fixture is solid (a box is; a bench is not).</summary>
        public bool Solid;
        /// <summary>The fixture's open, bare, fishing shore or mire bank placement rule.</summary>
        public string GroundClass;
    }

    public sealed class PlacementResult
    {
        public readonly List<string> Reasons = new List<string>(2);
        internal Entity PumpIntakeSource;
        internal bool RequiresApproach;
        /// <summary>True when the protection-capability check ran. It is dormant until protection tags exist, and a preview must never claim it checked when it did not.</summary>
        public bool ProtectedNearChecked;
        public bool Ok => Reasons.Count == 0;
        public string First => Reasons.Count > 0 ? Reasons[0] : null;
        /// <summary>How many further reasons also fail (the preview prints the first and this count).</summary>
        public int Others => Math.Max(0, Reasons.Count - 1);
    }

    /// <summary>One pure function shared by the preview, the action and diagnostics. It decides on saved data only and mutates nothing.</summary>
    public static class PlacementCheck
    {
        public const string PoiZone = "poi-zone", ProtectedGround = "protected-ground", Biome = "biome", FamilyOwned = "family-owned",
            ColumnPending = "column-pending", UnsupportedZone = "unsupported-zone", Ground = "ground", CellOccupied = "cell-occupied",
            OpenNeighbours = "open-neighbours", EdgeMargin = "edge-margin", StairsDoors = "stairs-doors", CapZone = "cap-zone", CapWorld = "cap-world",
            State = "state", ClassSpecific = "class-specific", IntakeOutOfSight = "intake-out-of-sight";

        public const string OpenGround = "OpenGround", BareGround = "BareGround", ShoreGround = "ShoreGround", IntakeGround = "IntakeGround";
        static readonly (int dx, int dy)[] Cardinal = { (0, -1), (1, 0), (0, 1), (-1, 0) };
        /// <summary>Terrain that is the public route and never takes a fixture.</summary>
        static readonly string[] RouteGround = { "RoadStone" };
        public const int EdgeCells = 3, DoorStairReach = 2;
        /// <summary>Provisional caps (design section 5.4): profile before raising.</summary>
        public const int ZoneCap = 8, WorldCap = 32;
        public const int PanelZoneCap = 48, PanelWorldCap = 192;
        public const string DoorAccess = "door-access", Foundation = "foundation";
        public const string Passage = "keep-passage", PanelLimit = "panel-limit", OutOfSight = "out-of-sight";

        public static PlacementResult Evaluate(OverworldZoneManager manager, Zone zone, int x, int y, PlacementSpec spec,
            Entity fixture = null, bool requireVisibleIntake = false)
            => new PlacementBatch(manager, zone).Evaluate(x, y, spec, fixture, requireVisibleIntake);

        /// <summary>
        /// The per-spot rules for one zone with the zone-wide answers (class, caps) computed once, so a menu that checks eight neighbouring cells scans the world once, not eight times.
        /// </summary>
        public sealed class PlacementBatch
        {
            readonly Zone zone; readonly string zoneCode; readonly int zoneCount; readonly int worldCount;
            readonly OverworldZoneManager world;
            int? localPanels, totalPanels;
            int panelZones;
            bool AtPanelLimit(Entity panel)
            {
                localPanels ??= CountPanels(zone);
                if (!totalPanels.HasValue)
                {
                    totalPanels = 0;
                    if (world != null)
                        foreach (var other in world.CachedZones.Values)
                        {
                            int count = CountPanels(other);
                            totalPanels += count;
                            if (count > 0) panelZones++;
                        }
                }
                int occupied = zone.GetEntityCell(panel) != null && IsHeld(panel) ? 1 : 0;
                return localPanels.Value - occupied >= PanelZoneCap || totalPanels.Value - occupied >= PanelWorldCap
                    || localPanels.Value == 0 && panelZones >= WorldCap;
            }
            public PlacementBatch(OverworldZoneManager manager, Zone zone) : this(manager, zone, null) { }

            // Commit validation counts existing fixtures without counting the one just staged twice.
            internal PlacementBatch(OverworldZoneManager manager, Zone zone, Entity stagedFixture)
            {
                this.zone = zone;
                world = manager;
                if (zone == null) return;
                zoneCode = HeldPlaceZones.RefusalCode(HeldPlaceZones.Classify(manager, zone.ZoneID));
                bool staged = stagedFixture != null && zone.GetEntityCell(stagedFixture) != null && IsHeld(stagedFixture) && !PackableFixturePart.IsStructure(stagedFixture);
                zoneCount = CountInZone(zone) - (staged ? 1 : 0);
                worldCount = manager != null ? CountInWorld(manager) - (staged
                    && manager.CachedZones.TryGetValue(zone.ZoneID, out var cached) && cached == zone ? 1 : 0) : 0;
            }

            public PlacementResult Evaluate(int x, int y, PlacementSpec spec, Entity fixture = null, bool requireVisibleIntake = false)
            {
                var result = new PlacementResult();
                if (zone == null || !zone.InBounds(x, y)) { result.Reasons.Add(Ground); return result; }

                var cell = zone.GetCell(x, y);
                bool intake = spec.GroundClass == IntakeGround;
                bool panel = PackableFixturePart.IsStructure(fixture);
                if (panel && !RouteWorkMenu.Visible(cell)) { result.Reasons.Add(OutOfSight); return result; }
                if (intake)
                {
                    result = CheckPumpIntakeBank(zone, cell, fixture, requireVisibleIntake);
                    if (result.First == IntakeOutOfSight) return result;
                }

                // A settlement can permit a fixture kind on one piece of ground.
                // All physical and capacity checks still run there.
                if (zoneCode != null && (zoneCode != PoiZone || !(MorrowfastContent.PermitsBoxOnBridgeVerge(cell, fixture)
                    || CinderholdLoadingVerge.PermitsBox(cell, fixture)
                    || spec.GroundClass == ShoreGround && !spec.Solid && SillPerchRun.PermitsTrap(cell,fixture))))
                    result.Reasons.Insert(0, zoneCode);

                if (!intake)
                {
                    // 2–4. Open, empty ground with clear neighbours.
                    CheckGround(zone, cell, fixture, result);
                    if (panel)
                    {
                        if (result.Ok && PackableFixturePart.IsDoorway(fixture))
                        {
                            if (!FitsDoor(zone, cell, fixture)) result.Reasons.Add(DoorAccess);
                        }
                        else if (result.Ok && !KeepsAccess(zone, cell, fixture)) result.Reasons.Add(Passage);
                    }
                    else if (!NeighboursOpen(zone, x, y, spec.Solid, fixture, spec.GroundClass == ShoreGround, null, out result.RequiresApproach))
                        result.Reasons.Add(OpenNeighbours);
                }
                // 5. edge margin
                if (x < EdgeCells || y < EdgeCells || x > Zone.Width - 1 - EdgeCells || y > Zone.Height - 1 - EdgeCells) result.Reasons.Add(EdgeMargin);
                // 6. stairs, doors, wells
                if (NearStairsDoorsWell(zone, x, y, panel || Compact(fixture))) result.Reasons.Add(StairsDoors);
                // 7. protected-near is dormant: no protection capability exists at HEAD, so it is neither checked nor claimed (ProtectedNearChecked stays false)
                // 8. caps, counted by scan over saved entities
                if (panel)
                {
                    if (AtPanelLimit(fixture)) result.Reasons.Add(PanelLimit);
                }
                else
                {
                    if (zoneCount >= ZoneCap) result.Reasons.Add(CapZone);
                    if (worldCount >= WorldCap) result.Reasons.Add(CapWorld);
                }
                // 9. fixture state
                if (fixture != null && !StateOk(fixture)) result.Reasons.Add(State);
                // 10. class specific (fail closed on an unknown class)
                if (!intake && !ClassOk(zone, cell, spec.GroundClass)) result.Reasons.Add(ClassSpecific);
                return result;
            }
        }

        internal static PlacementResult CheckPumpIntakeBank(Zone zone, Cell bank, Entity fixture, bool requireVisible)
        {
            var result = new PlacementResult();
            if (zone == null || bank?.ParentZone != zone || zone.GetCell(bank.X, bank.Y) != bank)
            {
                result.Reasons.Add(Ground);
                return result;
            }

            if (requireVisible && !CanSeeIntakeBank(zone, bank))
            {
                result.Reasons.Add(IntakeOutOfSight);
                return result;
            }

            var source = FindPumpIntakeSource(zone, bank);
            result.PumpIntakeSource = source;
            CheckGround(zone, bank, fixture, result);
            if (!NeighboursOpen(zone, bank.X, bank.Y, false, fixture, false, source == null ? null : zone.GetEntityCell(source), out _))
                result.Reasons.Add(OpenNeighbours);
            if (source == null) result.Reasons.Add(ClassSpecific);
            return result;
        }

        internal static bool CanSeeIntakeBank(Zone zone, Cell bank) => RouteWorkMenu.Visible(bank)
            && Cardinal.All(d => RouteWorkMenu.Visible(zone.GetCell(bank.X + d.dx, bank.Y + d.dy)));

        /// <summary>The tile and occupant hazards a fixture must never be set down on or beside (the same style as the predator's safe-cell test).</summary>
        public static bool Hazard(Zone zone, Cell cell, Entity self = null)
            => Hazard(zone, cell, self, groundPreview: false);

        internal static bool ObservedGroundHazard(Zone zone, Cell cell)
            => cell?.IsVisible == true && Hazard(zone, cell, null, groundPreview: true);

        private static bool Hazard(Zone zone, Cell cell, Entity self, bool groundPreview)
        {
            if (zone == null || cell == null) return true;
            var tile = zone.TileState.Get(cell.X, cell.Y);
            if (tile != null && (tile.Heat > 0 || tile.Cold > 0 || tile.Charge > 0 || !string.IsNullOrEmpty(tile.Cloud) || tile.Coatings.Count > 0)) return true;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                var owner = cell.Objects[i];
                if (owner == self) continue;   // a fixture being moved never counts as a hazard (or a blocker) to its own new cell
                if (groundPreview && (!WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                    || owner.HasTag("Creature") || owner.HasTag(WorldInteractionSystem.WorldMetadataTag))) continue;
                if (owner.HasPart<TriggerOnStepPart>() || owner.HasPart<LiquidPoolPart>() || owner.HasPart<GasPoolPart>()
                    || owner.HasEffect<BurningEffect>() || owner.GetPart<ThermalPart>()?.IsAflame == true) return true;
            }
            return false;
        }

        static bool IsTerrain(Entity e) => e != null && e.HasTag("Terrain");

        /// <summary>
        /// The structure-only form of <see cref="Cell.BlocksMovement"/>: a creature standing beside the spot (the person setting it down, a passer-by) is
        /// transient and never plugs an opening, so it is ignored; walls, solid furniture, closed doors and archive barriers still block.
        /// </summary>
        static bool BlocksWithoutCreatures(Cell cell, Entity self = null, bool besideWall = false)
        {
            if (MorrowfastSceneRuntime.BlockingOwner(cell) != null) return true;
            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                var o = cell.Occupants[i];
                if (o == null || o == self || o.HasTag("Creature")) continue;
                if (besideWall && PackableFixturePart.IsStructure(o) && IsHeld(o)) continue;
                if (o.HasTag("Solid")) return true;
                var physics = o.GetPart<PhysicsPart>();
                if (physics != null && physics.Solid) return true;
                if (o.GetPart<DoorPart>()?.IsClosed == true || o.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true) return true;
            }
            return false;
        }

        static void CheckGround(Zone zone, Cell cell, Entity fixture, PlacementResult result)
        {
            // A solid support keeps its terrain for drawing, but Zone.AddEntity
            // cannot put anything there. A span can still have usable ground below.
            if (cell.IsFoundation) result.Reasons.Add(Foundation);
            else if (!GroundIsOpen(zone, cell, fixture)) result.Reasons.Add(Ground);
            if (Occupied(cell, fixture)) result.Reasons.Add(CellOccupied);
        }

        /// <summary>Open ground: a hazard-free cell with at least one terrain object, none of them solid or the public route. Other occupants are the occupancy rule's business.</summary>
        static bool GroundIsOpen(Zone zone, Cell cell, Entity self = null)
        {
            if (cell == null || Hazard(zone, cell, self)) return false;
            bool terrain = false;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                var e = cell.Objects[i];
                if (e == self || !IsTerrain(e)) continue;
                terrain = true;
                if (RouteSurface(e) || e.HasTag("Solid") || e.GetPart<PhysicsPart>()?.Solid == true) return false;
            }
            return terrain;
        }

        // A walkable fire or laid device can also be tagged Terrain. Other
        // ground layers, including nearby sources for a tray, remain usable.
        internal static bool ReservesGround(Entity owner)
            => owner.HasPart<CampfirePart>() || owner.HasPart<LaidDevicePart>() || owner.HasPart<CordSnarePart>();

        internal static bool GroundReserved(Cell cell, Entity fixture)
        {
            // Set down and Make camp recheck this after observers run. A crop
            // that took root during placement still owns its patch of ground.
            foreach (var owner in cell.Occupants)
                if (owner != null && owner != fixture && (ReservesGround(owner) || owner.HasPart<CropPart>())) return true;
            return false;
        }

        static bool Occupied(Cell cell, Entity fixture)
        {
            if (GroundReserved(cell, fixture)) return true;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                var e = cell.Objects[i];
                if (e == fixture || IsTerrain(e)) continue;
                return true;
            }
            return false;
        }

        internal static bool CompactKind(string kind) => kind is CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning or CampKinds.Bedroll;
        static bool Compact(Entity item) => CompactKind(item?.GetPart<PackableFixturePart>()?.Kind);

        internal static bool RouteSurface(Entity owner) => Array.IndexOf(RouteGround, owner.BlueprintName) >= 0;

        internal static bool IsStoneWall(Entity owner)
            => owner.HasTag("Wall") && owner.HasTag("Solid") && !owner.HasTag("Creature")
                && owner.GetPart<MaterialPart>()?.MaterialID == "Stone" && owner.GetPart<DestructiblePart>()?.Gone != true
                && owner.GetPart<PhysicsPart>() is { Solid: true, Takeable: false };

        // A wall is useful as backing only when the builder can see the
        // whole face. A crate or a single boulder does not qualify.
        static bool StoneBacking(Zone zone, Cell cell)
        {
            if (!RouteWorkMenu.Visible(cell) || cell.IsInterior || Hazard(zone, cell)
                || MorrowfastSceneRuntime.BlockingOwner(cell) != null) return false;
            bool found = false;
            foreach (var owner in cell.Occupants)
            {
                if (LocalPorterReservationPart.Blocks(owner) || owner.HasTag("Owned") || owner.HasTag("Quest")
                    || owner.Properties.ContainsKey("Owner") || owner.Properties.ContainsKey("OwnerID")
                    || owner.HasPart<InstallationMarkerPart>() || owner.HasPart<SpatialFootprintPart>()
                    || owner.HasPart<LockPart>() || owner.HasPart<DoorPart>() || owner.HasPart<SealedLibraryBarrierPart>()
                    || owner.HasPart<ContainerPart>() || ReservesGround(owner) || owner.HasPart<CropPart>()
                    || RouteSurface(owner)) return false;
                if (DoorPart.IsBareGround(owner)) continue;
                // Rock can be hot enough to cook on well before its ignition threshold.
                if (owner.GetPart<ThermalPart>() is ThermalPart heat
                    && !(heat.Temperature < CookingService.MinimumFiniteCookingTemperature)) return false;
                if (found || !IsStoneWall(owner)
                    || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)) return false;
                found = true;
            }
            return found;
        }

        static bool AlongStoneFace(Zone zone, int x, int y, int dx, int dy)
        {
            // A solid chest checks all eight neighbours. A diagonal is
            // covered only by a run across one of its two adjoining sides.
            bool Run(int a, int b) => StoneBacking(zone, zone.GetCell(x + a, y + b))
                && StoneBacking(zone, zone.GetCell(x + a - b, y + b + a))
                && StoneBacking(zone, zone.GetCell(x + a + b, y + b - a));
            return dx != 0 && Run(dx, 0) || dy != 0 && Run(0, dy);
        }

        static bool HomeDoor(Entity item) => PackableFixturePart.IsDoorway(item) && IsHeld(item)
            && item.GetPart<DoorPart>() is { } door && string.IsNullOrEmpty(door.OwnerId)
            && !item.HasPart<LockPart>() && !item.HasPart<MorrowfastDoorPart>() && !item.HasPart<SealedLibraryBarrierPart>();

        // Fitting an open frame keeps the threshold traversable. A wall would
        // remove the square entirely, so its detour test is inappropriate here.
        static bool Approach(Zone zone, int x, int y, Entity self, Cell excluded, bool walkableKit = false)
        {
            var cell = zone.GetCell(x, y);
            return cell != excluded && RouteWorkMenu.Visible(cell) && !BlocksWithoutCreatures(cell, self)
                // You can work from an open home threshold onto a walkable
                // landing. Never use it to justify a box or a second door.
                && !cell.Occupants.Any(o => o != self && o.GetPart<DoorPart>() is DoorPart door
                    && !(walkableKit && !door.IsClosed && UsesLanding(o, x - excluded.X, y - excluded.Y)))
                && !Hazard(zone, cell, self, groundPreview: true);
        }

        static bool AxisFree(Zone zone, Cell cell, int axis, Entity self, Cell excluded = null)
        {
            int dx = axis & 1, dy = 1 - dx;
            return Approach(zone, cell.X + dx, cell.Y + dy, self, excluded)
                && Approach(zone, cell.X - dx, cell.Y - dy, self, excluded);
        }

        internal static int DoorAxis(Zone zone, Cell cell, Entity self, Cell from)
        {
            int preferred = from.Y == cell.Y ? 1 : 0;
            return AxisFree(zone, cell, preferred, self) ? preferred : 1 - preferred;
        }

        // A second threshold can close independently. It cannot serve as the
        // required landing on either side of the first. Check both directions.
        static bool UsesLanding(Entity door, int dx, int dy)
            => HomeDoor(door) && (door.GetPart<DoorPart>().QuarterTurns % 2 == 0 ? dx == 0 : dy == 0);

        static bool FitsDoor(Zone zone, Cell cell, Entity self)
        {
            if (cell.Occupants.Any(e => e != self && !DoorPart.IsBareGround(e))) return false;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var neighbour = zone.GetCell(cell.X + dx, cell.Y + dy);
                if (Hazard(zone, neighbour, self) || neighbour.Occupants.Any(o => o != self
                    && (LocalPorterReservationPart.Blocks(o) || UsesLanding(o, dx, dy))))
                    return false;
            }
            return AxisFree(zone, cell, 0, self) || AxisFree(zone, cell, 1, self);
        }

        // A walkable fitting may share an edge with usable storage. Do not make
        // the box itself passable to movement, door checks or detour searches.
        static bool BesideStorage(Zone zone, Cell neighbor, Entity work)
        {
            if (work?.GetPart<PackableFixturePart>() is not { } kit
                || kit.Kind is not (CampKinds.Awning or CampKinds.Bench or CampKinds.Bedroll)
                || PackableFixtureRegistry.Get(kit.Kind)?.Blueprint != work.BlueprintName
                || !RouteWorkMenu.Visible(neighbor)) return false;
            foreach (var e in neighbor.Occupants)
            {
                if (e == work || e?.GetPart<PackableFixturePart>() is not { } part
                    || part.Kind is not (CampKinds.Box or CampKinds.Chest)
                    || PackableFixtureRegistry.Get(part.Kind)?.Blueprint != e.BlueprintName) continue;
                return HeldFixtureActions.IsPlayerHeld(e)
                    && WorldResourceActions.DisclosedGroundOccupant(e, zone, neighbor)
                    && e.GetPart<ContainerPart>() is { IsLocked: false }
                    && !LocalPorterReservationPart.Blocks(e)
                    && !BlocksWithoutCreatures(neighbor, e);
            }
            return false;
        }

        static bool NeighboursOpen(Zone zone, int x, int y, bool solid, Entity self, bool shore, Cell intakeSource, out bool requiresApproach)
        {
            bool compact = Compact(self);
            bool byPanel = false, byStone = false;
            requiresApproach = false;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    // A non-solid fixture only needs its four orthogonal neighbours open.
                    if (!solid && dx != 0 && dy != 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!zone.InBounds(nx, ny)) return false;
                    var n = zone.GetCell(nx, ny);
                    // A shore kit stands beside fresh water on purpose: a drawable pool cell next to it is the point, not a hazard.
                    if (shore && FishPond.PoolAt(zone, nx, ny) != null) continue;
                    if (n == intakeSource) continue;
                    if (Hazard(zone, n, self)) return false;
                    if (BlocksWithoutCreatures(n, self, compact))
                    {
                        if (!solid && BesideStorage(zone, n, self)) requiresApproach = true;
                        else if (compact && AlongStoneFace(zone, x, y, dx, dy)) byStone = true;
                        else return false;
                    }
                    if (compact && solid && n.Occupants.Any(PackableFixturePart.IsStructure)) byPanel = true;
                }
            var target = zone.GetCell(x, y);
            // Recheck both kinds of backing after action observers run.
            requiresApproach |= byStone;
            if (requiresApproach)
            {
                if (target.IsInterior || !RouteWorkMenu.Visible(target) || !Cardinal.Any(d =>
                    Approach(zone, x + d.dx, y + d.dy, self, target, walkableKit: !solid))) return false;
            }
            return !solid || !(byPanel || byStone) || KeepsAccess(zone, target, self);
        }

        // Removing a traversable square must not split the paths that used it.
        // Treat the moved object as absent at its old site. Bound the search to
        // this work area and fail conservatively if the detour would leave it.
        static bool KeepsAccess(Zone zone, Cell target, Entity fixture)
        {
            const int radius = 8;
            // Use only a visible detour. A concealed floor trigger elsewhere
            // must not be discoverable by browsing the set-down directions.
            // The actual footprint and adjacent safety checks stay physical.
            bool Open(Cell cell) => RouteWorkMenu.Visible(cell) && cell != target
                && !BlocksWithoutCreatures(cell, fixture) && !Hazard(zone, cell, fixture, groundPreview: true);
            var neighbours = new HashSet<Cell>();
            // A diagonal pocket can be a reachable exit too. Preserve each
            // approach, but require a walk around rather than a corner squeeze.
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var cell = zone.GetCell(target.X + dx, target.Y + dy);
                if (cell == null || Hazard(zone, cell, fixture)) return false;
                // Leave a visible way to a blind corner without routing through it.
                if (!RouteWorkMenu.Visible(cell)
                    && !Cardinal.Any(d => Open(zone.GetCell(cell.X + d.dx, cell.Y + d.dy)))) return false;
                foreach (var other in cell.Occupants)
                {
                    if (other == fixture) continue;
                    if (LocalPorterReservationPart.Blocks(other)) return false;
                    if (UsesLanding(other, dx, dy)) return false;
                    if (other.HasPart<PackableFixturePart>() && other.GetPart<InstallablePart>()?.IsLoose == false
                        && !PackableFixturePart.IsStructure(other)
                        && !Cardinal.Any(d => Open(zone.GetCell(cell.X + d.dx, cell.Y + d.dy)))) return false;
                }
                if (Open(cell)) neighbours.Add(cell);
            }
            if (neighbours.Count == 0) return false;
            var queue = new Queue<Cell>();
            var visited = new HashSet<Cell>();
            var start = neighbours.First();
            visited.Add(start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                neighbours.Remove(cell);
                if (neighbours.Count == 0) return true;
                foreach (var (dx, dy) in Cardinal)
                {
                    int x = cell.X + dx, y = cell.Y + dy;
                    if (Math.Abs(x - target.X) > radius || Math.Abs(y - target.Y) > radius) continue;
                    var next = zone.GetCell(x, y);
                    if (next != null && visited.Add(next) && Open(next)) queue.Enqueue(next);
                }
            }
            return false;
        }

        internal static Entity FindPumpIntakeSource(Zone zone, Cell bank)
        {
            if (zone == null || bank?.ParentZone != zone) return null;
            Entity source = null;
            foreach (var d in Cardinal)
            {
                var cell = zone.GetCell(bank.X + d.dx, bank.Y + d.dy);
                if (cell == null) continue;
                foreach (var owner in cell.Objects)
                {
                    if (owner?.GetPart<LiquidPoolPart>() is not { Volume: > 0 } || !IsPumpIntakeSource(zone, cell, owner)) continue;
                    if (source != null) return null;
                    source = owner;
                }
            }
            return source;
        }

        internal static bool IsPumpIntakeSource(Zone zone, Cell cell, Entity owner)
        {
            if (zone == null || cell?.ParentZone != zone || zone.GetCell(cell.X, cell.Y) != cell
                || owner?.BlueprintName != "MirePool" || !owner.HasTag("Terrain") || owner.HasTag("Creature")
                || owner.HasPart<SpatialFootprintPart>() || owner.HasPart<FiniteLiquidFilmPart>() || owner.HasPart<WellPart>()
                || owner.HasPart<ContainedLiquidSourcePart>() || SecondExplorationActions.Special(owner)
                || !WorldResourceActions.Ground(owner, zone) || zone.GetEntityCell(owner) != cell
                || owner.GetPart<PhysicsPart>() is not { Takeable: false, Solid: false }
                || owner.GetPart<RenderPart>() is not { Visible: true } render || render.ParentEntity != owner
                || owner.GetPart<LiquidPoolPart>() is not { LiquidId: "bog-mire", Volume: >= 0 } pool || pool.ParentEntity != owner
                || owner.GetPart<TileStateSourcePart>() is not { Coating: "water", CoatingTurns: 4, Heat: 0, Cold: 0, Charge: 0 } projection
                || projection.ParentEntity != owner || projection.EffectiveCoating != pool.LiquidId
                || owner.GetPart<BurnOffGasPart>() is not { GasId: "marsh-gas", DamagePer: 6, DamageTriggerTypes: "Heat;Fire" } burnOff
                || burnOff.ParentEntity != owner || owner.GetPart<DestructiblePart>() is not { Gone: false, HP: > 0 } body || body.ParentEntity != owner
                || !LiquidSourcePhase.CanDrawWater(zone, owner) || BlocksWithoutCreatures(cell)) return false;

            // Native pools own one permanent, unkeyed coating. A live gas cloud,
            // second pool or foreign coating keeps this cell hazardous for siting.
            var tile = zone.TileState.Get(cell.X, cell.Y);
            if (tile is not { Heat: 0, Cold: 0, Charge: 0 } || !string.IsNullOrEmpty(tile.Cloud)
                || tile.Coatings?.Count != 1 || tile.Coatings[0] is not { Id: "bog-mire", Turns: ZoneTileState.Permanent } coating
                || !string.IsNullOrEmpty(coating.ProjectionOwnerId)
                || zone.GetReadOnlyEntities().Count(e => e.ID == owner.ID) != 1) return false;

            return owner.Parts.All(p => p?.ParentEntity == owner) && owner.Parts.Select(p => p.GetType()).Distinct().Count() == owner.Parts.Count
                && cell.Occupants.All(other => !other.HasPart<TriggerOnStepPart>() && !other.HasPart<GasPoolPart>()
                    && !other.HasEffect<BurningEffect>() && other.GetPart<ThermalPart>()?.IsAflame != true
                    && (other == owner || !other.HasPart<LiquidPoolPart>() && !other.HasPart<TileStateSourcePart>()
                        && !other.HasPart<ContainedLiquidSourcePart>() && !other.HasPart<WellPart>()));
        }

        static bool NearStairsDoorsWell(Zone zone, int x, int y, bool allowHomeDoor)
        {
            for (int dx = -DoorStairReach; dx <= DoorStairReach; dx++)
                for (int dy = -DoorStairReach; dy <= DoorStairReach; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!zone.InBounds(nx, ny)) continue;
                    var objects = zone.GetCell(nx, ny).Objects;
                    for (int i = 0; i < objects.Count; i++)
                    {
                        var e = objects[i];
                        if (e.HasPart<StairsUpPart>() || e.HasPart<StairsDownPart>() || e.HasPart<WellPart>()
                            || e.HasPart<DoorPart>() && !(allowHomeDoor && HomeDoor(e))) return true;
                    }
                }
            return false;
        }

        static bool StateOk(Entity fixture)
        {
            if (fixture.GetPart<DestructiblePart>() is DestructiblePart d && (d.Gone || d.HP <= 0)) return false;
            if (fixture.GetPart<PhysicsPart>()?.Equipped != null) return false;
            if (fixture.HasPart<DraggedPart>()) return false;
            if ((fixture.GetPart<StackerPart>()?.StackCount ?? 1) != 1) return false;   // a stack is not one fixture
            return true;
        }

        static bool ClassOk(Zone zone, Cell cell, string groundClass)
        {
            if (groundClass == OpenGround) return true;
            // Shore ground: open ground whose neighbouring water is a pond big enough to fish (FishPond), so a kit that fishes is never set down where it could catch nothing.
            if (groundClass == ShoreGround) return FishPond.TryFind(zone, cell.X, cell.Y, out _);
            if (groundClass == BareGround)
            {
                for (int i = 0; i < cell.Objects.Count; i++) if (IsTerrain(cell.Objects[i]) && cell.Objects[i].HasTag("Vegetation")) return false;
                return true;
            }
            return false; // unknown class: fail closed
        }

        static bool IsHeld(Entity e)
        {
            var marker = e.GetPart<InstallationMarkerPart>();
            return marker != null && (marker.Origin == "Player" || marker.Origin == "Relocated");
        }

        static int CountPanels(Zone zone)
            => zone.GetReadOnlyEntitiesWithPart<InstallationMarkerPart>().Count(e => IsHeld(e) && PackableFixturePart.IsStructure(e));

        /// <summary>Standing fixtures the player holds in one zone (a marker with a Player or Relocated origin), counted by scan.</summary>
        public static int CountInZone(Zone zone)
        {
            if (zone == null) return 0;
            int n = 0; var owners = zone.GetReadOnlyEntitiesWithPart<InstallationMarkerPart>();
            for (int i = 0; i < owners.Count; i++) if (IsHeld(owners[i]) && !PackableFixturePart.IsStructure(owners[i])) n++;
            return n;
        }

        /// <summary>Standing fixtures the player holds across every cached zone.</summary>
        public static int CountInWorld(OverworldZoneManager manager)
        {
            if (manager == null) return 0;
            int n = 0;
            foreach (var pair in manager.CachedZones) n += CountInZone(pair.Value);
            return n;
        }
    }
}

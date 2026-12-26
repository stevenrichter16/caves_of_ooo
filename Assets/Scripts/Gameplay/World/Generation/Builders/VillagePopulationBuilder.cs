using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Populates a village zone with role-based NPCs (Elder, Merchant, Warden, Villagers)
    /// and decorative objects (Campfire, Well, MarketStall).
    /// Deterministic roles -- not random PopulationTable rolls.
    /// Priority: VERY_LATE (4000) — after all terrain and connectivity.
    /// </summary>
    public class VillagePopulationBuilder : IZoneBuilder
    {
        public string Name => "VillagePopulationBuilder";
        /// <summary>Opt-in for semantic camps whose reserved indoor routes must remain free. Ordinary villages retain their existing placement.</summary>
        public bool RespectInteriorReservations { get; set; }

        /// <summary>Optional semantic service position on this freshly generated
        /// graph. Invalid/foreign/occupied cells fall back to ordinary placement.
        /// Positions are claimed before decor and other residents are rolled.</summary>
        public Func<Zone,string,Cell> PreferredServiceCell { get; set; }
        private readonly Dictionary<string,Cell> preferredServices=new Dictionary<string,Cell>();
        private static readonly string[] ServiceRoles={"Merchant","Quartermaster","Scribe","Innkeeper","Elder","Tinker","Warden","WellKeeper","Farmer"};
        public int Priority => 4000;
        // Public since STARTING TOWN: OverworldZoneManager gates the
        // shop-stamp pipeline on this ID.
        public const string StartingVillageZoneId = WorldMap.StartingZoneID;

        private PointOfInterest _poi;
        private SettlementManager _settlementManager;
        private static readonly (int dx, int dy)[] StartingChestOffsets =
        {
            (3, -1),
            (3, 0),
            (3, 1),
            (2, -1),
            (2, 1),
            (4, -1),
            (4, 0),
            (4, 1)
        };

        public VillagePopulationBuilder(PointOfInterest poi, SettlementManager settlementManager = null)
        {
            _poi = poi;
            _settlementManager = settlementManager;
        }

        public bool BuildZone(Zone zone, EntityFactory factory, System.Random rng)
        {
            var openCells = GatherOpenCells(zone);
            if (openCells.Count == 0) return true;
            PrepareServiceCells(zone,openCells);

            string settlementId = zone.ZoneID;
            var settlement = _settlementManager?.GetOrCreateSettlement(settlementId, _poi);
            RepairableSiteState mainWell = settlement?.GetSite(SettlementSiteDefinitions.MainWellSiteId);

            PlaceMainWell(zone, factory, openCells, settlementId, mainWell);

            Entity grimoireChest = null;
            if (zone.ZoneID == StartingVillageZoneId)
            {
                grimoireChest = PlaceGrimoireChest(zone, factory, rng, openCells);
                PlaceCraftingStations(zone, factory, openCells);
            }

            // Place decor after the well and starting chest so the spawn hub stays stable.
            var decorTable = PopulationTable.VillageDecor();
            var decorBlueprints = decorTable.Roll(rng);
            foreach (var bp in decorBlueprints)
            {
                if (bp == "Well")
                    continue;
                Entity decor = PlaceEntity(zone, factory, rng, openCells, bp);
                if (bp == "Campfire" && decor != null)
                    SetupCampfire(zone, factory, decor, openCells);
            }

            RepairableSiteState ovenSite = settlement?.GetSite(SettlementSiteDefinitions.VillageOvenSiteId);
            PlaceOven(zone, factory, rng, openCells, settlementId, ovenSite);

            RepairableSiteState lanternSite = settlement?.GetSite(SettlementSiteDefinitions.VillageLanternSiteId);
            PlaceLantern(zone, factory, rng, openCells, settlementId, lanternSite);

            // Place a chest with grimoires.
            if (grimoireChest == null)
                grimoireChest = PlaceGrimoireChest(zone, factory, rng, openCells);

            // ALPHA strip-debug SM4: the barrel fire-propagation demos and
            // the material sandbox are dev fixtures, not village decor —
            // DevMode only. Compass stones stay (navigation content).
            if (CavesOfOoo.Core.DevMode.Enabled)
                PlaceBarrelLayouts(zone, factory, rng, openCells);

            if (zone.ZoneID == StartingVillageZoneId)
            {
                if (CavesOfOoo.Core.DevMode.Enabled)
                    PlaceDebugMaterialSandbox(zone, factory, rng, openCells);
            }

            // Gather interior cells (building floors) for NPC placement.
            // Done after all decor so occupied cells are already excluded.
            var interiorCells = GatherInteriorCells(zone);

            // Phase 6 M3.3: place ONE Shrine in an interior cell BEFORE any
            // NPCs spawn, so wounded Scribe/Elder (both carrying the
            // AIFleeToShrine part) have a sanctuary to target. If the
            // blueprint is missing or no interior cells are available the
            // call is a fail-soft no-op and the NPCs will fall through to
            // AISelfPreservationPart (home-retreat) as before.
            PlaceShrine(zone, factory, rng, interiorCells, openCells);

            // Deterministic NPC roles — prefer interior (building) cells.
            Entity elder = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Elder", settlementId);
            if (mainWell != null)
                SetConversation(elder, "Elder_Well_1");

            // 1 Merchant (always)
            Entity merchant = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Merchant", settlementId);
            StockMerchant(merchant, factory);

            // 1 Quartermaster (always) — see Docs/WEAPON-RENTAL-SYSTEM.md.
            // Stocks one of each Loaner weapon (rentable for Ink). Sits
            // alongside Merchant rather than gating behind a probability
            // roll: the rental loop is the core mechanic the player needs
            // reliable access to.
            Entity quartermaster = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Quartermaster", settlementId);
            StockQuartermaster(quartermaster, factory);

            // 0-1 Tinker (70% chance)
            if (rng.Next(100) < 70)
                PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Tinker", settlementId);

            // Warden (always if lantern site exists, else 60% chance)
            if (lanternSite != null)
            {
                Entity warden = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Warden", settlementId);
                SetConversation(warden, "Warden_Lantern_1");
            }
            else if (rng.Next(100) < 60)
            {
                PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Warden", settlementId);
            }

            if (mainWell != null)
            {
                PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "WellKeeper", settlementId);
                PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Farmer", settlementId);
            }

            // 1 Scribe (always)
            Entity scribe = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Scribe", settlementId);
            SetConversation(scribe, "Scribe_1");
            StockScribe(scribe, factory);

            // 1 Innkeeper (always, if blueprint available) — assigned ownership of
            // the nearest chair so no other NPC can use it. Tier 3d: per-NPC chair ownership.
            if (factory.Blueprints.ContainsKey("Innkeeper"))
            {
                Entity innkeeper = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Innkeeper", settlementId);
                if (innkeeper != null)
                {
                    AssignNearestChairOwner(zone, innkeeper);
                    // Phase 6 M3.1: spawn 1-2 VillageChild near the Innkeeper's
                    // cell — ambient life. Children wander, have AIPetter so
                    // they periodically walk up to a nearby villager and
                    // emit a petting particle. PlaceVillageChildrenNearAnchor
                    // ring-scans passable interior cells up to radius 5 and
                    // fails soft if none are available.
                    PlaceVillageChildrenNearAnchor(
                        zone, factory, rng, interiorCells, openCells, innkeeper,
                        settlementId, minCount: 1, maxCount: 2, maxRadius: 5);
                }
            }

            // 2-4 Villagers
            int villagerCount = rng.Next(2, 5);
            for (int i = 0; i < villagerCount; i++)
                PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);

            // Starting-village-only: place the world quests so the player meets
            // complete, robust quests in NORMAL PLAY (not a dev scenario). See
            // Docs/QUEST-IN-WORLD.md + Docs/QUEST-DESIGN-CATALOG.md.
            if (zone.ZoneID == StartingVillageZoneId)
            {
                PlaceStartingVillageQuestGiver(zone, factory, rng, interiorCells, openCells, settlementId); // RootBeerGuy: fetch + kill
                PlaceBmoQuest(zone, factory, rng, interiorCells, openCells, settlementId);                  // BMO: reach-a-location
            }
            else
            {
                // These are six global stories, each with one canonical host.
                // Other villages keep their services and bespoke local work.
                PlaceDistributedVillageQuest(zone, factory, rng, interiorCells, openCells, settlementId);
            }

            return true;
        }

        private Entity PlaceNPC(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells, string blueprint, string settlementId)
        {
            Entity npc = PlaceEntity(zone, factory, rng, openCells, blueprint);
            WireNPC(npc, settlementId);
            return npc;
        }

        private Entity PlaceEntity(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells, string blueprint)
        {
            if (openCells.Count == 0) return null;

            int idx = rng.Next(openCells.Count);
            if (blueprint == "Campfire" && zone.ZoneID == StillleafSaltVault.ZoneId)
            {
                idx = DryHearthIndex(zone, openCells, idx);
                if (idx < 0) return null;
            }
            var (x, y) = openCells[idx];

            Entity entity = TryCreateEntity(factory, blueprint);
            if (entity != null)
                zone.AddEntity(entity, x, y);

            openCells.RemoveAt(idx);
            return entity;
        }

        // M3-L3 spawn-hub crafting corner: the alchemy still + tinker's forge
        // west of the village square (the starting chest owns the east block
        // at dx 2..4; the compass stones own the cardinals ±2 around it).
        // Preferred offsets mirror StartingChestOffsets on the west side;
        // PlaceEntityNearVillageSquare spirals outward if the block is
        // occupied, so the stations always land somewhere near the square.
        private static readonly (int dx, int dy)[] StillOffsets =
        {
            (-3, -1),
            (-3, 0),
            (-3, 1),
            (-2, -1),
            (-2, 1),
            (-4, -1),
            (-4, 0),
            (-4, 1)
        };

        private static readonly (int dx, int dy)[] ForgeOffsets =
        {
            (-3, 2),
            (-2, 2),
            (-4, 2),
            (-3, 3),
            (-2, 3),
            (-4, 3),
            (-3, -2),
            (-3, -3)
        };

        private void PlaceCraftingStations(Zone zone, EntityFactory factory,
            List<(int x, int y)> openCells)
        {
            PlaceEntityNearVillageSquare(zone, factory, openCells, "AlchemyStill", StillOffsets);
            PlaceEntityNearVillageSquare(zone, factory, openCells, "TinkersForge", ForgeOffsets);
        }

        private Entity PlaceGrimoireChest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells)
        {
            Entity chest = zone.ZoneID == StartingVillageZoneId
                ? PlaceEntityNearVillageSquare(zone, factory, openCells, "Chest", StartingChestOffsets)
                : PlaceEntity(zone, factory, rng, openCells, "Chest");
            if (chest == null) return null;

            var container = chest.GetPart<ContainerPart>();
            if (container == null) return chest;

            // ALPHA economy-renewables SM4: the chest used to give away
            // ~10 grimoires — the game's priciest items — free in EVERY
            // village (a ~1000-dram faucet). It holds only the three
            // utility rites; the attack grimoires circulate in trade.
            // BIOME-OVERHAUL A1: contents now come from the
            // "VillageGrimoireChest" loot table (same three rites —
            // player contract pinned in BiomeLootTableTests), with the
            // hardcoded adds as a registry-less fallback.
            if (CavesOfOoo.Data.LootTableRegistry.Get("VillageGrimoireChest") != null)
            {
                LootStocker.StockContainer(chest, "VillageGrimoireChest", factory, rng);
            }
            else
            {
                Entity grimoire = TryCreateEntity(factory, "PurifyWaterGrimoire");
                if (grimoire != null)
                    container.AddItem(grimoire);

                Entity mendingGrimoire = TryCreateEntity(factory, "MendingRiteGrimoire");
                if (mendingGrimoire != null)
                    container.AddItem(mendingGrimoire);

                Entity kindleGrimoire = TryCreateEntity(factory, "KindleRiteGrimoire");
                if (kindleGrimoire != null)
                    container.AddItem(kindleGrimoire);
            }
            return chest;
        }

        private Entity PlaceEntityNearVillageSquare(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            string blueprint,
            IReadOnlyList<(int dx, int dy)> preferredOffsets)
        {
            var (centerX, centerY) = VillageBuilder.GetVillageSquareCenter();
            if (preferredOffsets != null)
            {
                for (int i = 0; i < preferredOffsets.Count; i++)
                {
                    int targetX = centerX + preferredOffsets[i].dx;
                    int targetY = centerY + preferredOffsets[i].dy;
                    Entity placed = TryPlaceEntityAt(zone, factory, openCells, blueprint, targetX, targetY);
                    if (placed != null)
                        return placed;
                }
            }

            for (int radius = 0; radius < Math.Max(Zone.Width, Zone.Height); radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                            continue;

                        int targetX = centerX + dx;
                        int targetY = centerY + dy;
                        Entity placed = TryPlaceEntityAt(zone, factory, openCells, blueprint, targetX, targetY);
                        if (placed != null)
                            return placed;
                    }
                }
            }

            return null;
        }

        private Entity TryPlaceEntityAt(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            string blueprint,
            int x,
            int y)
        {
            if (!zone.InBounds(x, y))
                return null;

            int openIndex = openCells.IndexOf((x, y));
            if (openIndex < 0)
                return null;

            Cell cell = zone.GetCell(x, y);
            if (cell == null || !cell.IsPassable())
                return null;

            Entity entity = TryCreateEntity(factory, blueprint);
            if (entity == null)
                return null;

            zone.AddEntity(entity, x, y);
            openCells.RemoveAt(openIndex);
            return entity;
        }


        // Wooden barrel layouts for fire-propagation showcase. Each layout is a list
        // of (dx, dy) offsets from an anchor cell. Layouts are placed with a buffer
        // between them so igniting one cluster cannot chain into another.
        private static readonly (int dx, int dy)[][] BarrelLayouts =
        {
            // 1. Chain — 4 in a row (linear propagation)
            new (int dx, int dy)[] { (0, 0), (1, 0), (2, 0), (3, 0) },
            // 2. Cluster — 2x2 pack (rapid mass ignition)
            new (int dx, int dy)[] { (0, 0), (1, 0), (0, 1), (1, 1) },
            // 3. Cross — 5 barrels in a plus (branching propagation)
            new (int dx, int dy)[] { (1, 0), (0, 1), (1, 1), (2, 1), (1, 2) },
            // 4. Diagonal — 4 stepping down (Chebyshev / 8-direction propagation)
            new (int dx, int dy)[] { (0, 0), (1, 1), (2, 2), (3, 3) },
            // 5. Gap — two pairs separated by 1 empty cell (isolation demo)
            new (int dx, int dy)[] { (0, 0), (1, 0), (3, 0), (4, 0) }
        };

        private const int BarrelLayoutBuffer = 2;
        private const int BarrelLayoutPlacementAttempts = 50;
        private const int MaterialSandboxPlacementAttempts = 50;

        // Phase E material sandbox -- exercises every grimoire and every material
        // reaction in one contiguous plot. See Plan.md Phase E checklist.
        //
        // Layout (5 wide x 3 tall):
        //
        //   col 0        col 1         col 2         col 3      col 4
        //   Torch        WoodenBarrel  WaterPuddle   Dagger     ChainMail
        //   RawMeat      RawMeat       Starapple     LongSword  IronHelmet
        //   LanternOil   LanternOil    LanternOil    -          -
        //
        // Row 0  - ignition/water/metal block (Kindle Flame, Conjure Water, Drying
        //          Breeze, Ice Lance, Ward Gleam, Chill Draft).
        // Row 1  - cooking targets (Hearthwarm, oil-chain cooking) + metal cluster
        //          continuation (Arc Bolt, Thunderclap).
        // Row 2  - oil fuse: lighting LanternOil(0,2) chains along row 2 and
        //          radiates up into row 1 to cook the food (Plan.md:289 showcase).
        private static readonly (string blueprint, int dx, int dy)[] MaterialSandboxLayout =
        {
            ("Torch",        0, 0),
            ("WoodenBarrel", 1, 0),
            ("WaterPuddle",  2, 0),
            ("Dagger",       3, 0),
            ("ChainMail",    4, 0),
            ("RawMeat",      0, 1),
            ("RawMeat",      1, 1),
            ("Starapple",    2, 1),
            ("LongSword",    3, 1),
            ("IronHelmet",   4, 1),
            ("LanternOil",   0, 2),
            ("LanternOil",   1, 2),
            ("LanternOil",   2, 2),
        };

        private void PlaceBarrelLayouts(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells)
        {
            var reservedCells = new HashSet<(int x, int y)>();

            for (int i = 0; i < BarrelLayouts.Length; i++)
                TryPlaceBarrelLayout(zone, factory, rng, openCells, BarrelLayouts[i], reservedCells);
        }

        private bool TryPlaceBarrelLayout(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells, (int dx, int dy)[] layout,
            HashSet<(int x, int y)> reservedCells)
        {
            for (int attempt = 0; attempt < BarrelLayoutPlacementAttempts; attempt++)
            {
                if (openCells.Count == 0)
                    return false;

                int idx = rng.Next(openCells.Count);
                var (anchorX, anchorY) = openCells[idx];

                if (!CanPlaceLayoutAt(zone, anchorX, anchorY, layout, reservedCells))
                    continue;

                // Place barrels and reserve their buffered footprint
                for (int i = 0; i < layout.Length; i++)
                {
                    int x = anchorX + layout[i].dx;
                    int y = anchorY + layout[i].dy;

                    Entity barrel = TryCreateEntity(factory, "WoodenBarrel");
                    if (barrel != null)
                        zone.AddEntity(barrel, x, y);

                    openCells.Remove((x, y));

                    for (int by = -BarrelLayoutBuffer; by <= BarrelLayoutBuffer; by++)
                        for (int bx = -BarrelLayoutBuffer; bx <= BarrelLayoutBuffer; bx++)
                            reservedCells.Add((x + bx, y + by));
                }

                return true;
            }

            return false;
        }

        private bool CanPlaceLayoutAt(Zone zone, int anchorX, int anchorY,
            (int dx, int dy)[] layout, HashSet<(int x, int y)> reservedCells)
        {
            for (int i = 0; i < layout.Length; i++)
            {
                int x = anchorX + layout[i].dx;
                int y = anchorY + layout[i].dy;

                if (!zone.InBounds(x, y))
                    return false;

                Cell cell = zone.GetCell(x, y);
                if (cell == null || !cell.IsPassable())
                    return false;

                if (reservedCells.Contains((x, y)))
                    return false;
            }

            return true;
        }

        private void PlaceDebugMaterialSandbox(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells)
        {
            for (int attempt = 0; attempt < MaterialSandboxPlacementAttempts; attempt++)
            {
                if (openCells.Count == 0)
                    return;

                int idx = rng.Next(openCells.Count);
                var (anchorX, anchorY) = openCells[idx];
                if (!CanPlaceDebugMaterialSandboxAt(zone, anchorX, anchorY))
                    continue;

                for (int i = 0; i < MaterialSandboxLayout.Length; i++)
                {
                    var entry = MaterialSandboxLayout[i];
                    int x = anchorX + entry.dx;
                    int y = anchorY + entry.dy;
                    Entity entity = TryCreateEntity(factory, entry.blueprint);
                    if (entity != null)
                        zone.AddEntity(entity, x, y);

                    openCells.Remove((x, y));
                }

                return;
            }
        }

        private bool CanPlaceDebugMaterialSandboxAt(Zone zone, int anchorX, int anchorY)
        {
            for (int i = 0; i < MaterialSandboxLayout.Length; i++)
            {
                var entry = MaterialSandboxLayout[i];
                int x = anchorX + entry.dx;
                int y = anchorY + entry.dy;
                if (!zone.InBounds(x, y))
                    return false;

                Cell cell = zone.GetCell(x, y);
                if (cell == null || !cell.IsPassable())
                    return false;
            }

            return true;
        }

        private static readonly (int dx, int dy)[] CardinalOffsets =
            { (0, -1), (1, 0), (0, 1), (-1, 0) };

        private void PlaceMainWell(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            string settlementId,
            RepairableSiteState mainWell)
        {
            var (wellX, wellY) = VillageBuilder.GetVillageSquareCenter();
            if (!zone.InBounds(wellX, wellY))
                return;

            Entity entity = TryCreateEntity(factory, "Well");
            if (entity == null)
                return;

            if (!string.IsNullOrEmpty(settlementId))
                entity.Properties["SettlementId"] = settlementId;

            if (mainWell != null)
            {
                entity.Properties["SettlementSiteId"] = mainWell.SiteId;

                var wellPart = new WellSitePart();
                wellPart.SettlementId = settlementId;
                wellPart.SiteId = mainWell.SiteId;
                entity.AddPart(wellPart);

                SettlementSiteVisuals.ApplyToEntity(entity, mainWell);
            }

            zone.AddEntity(entity, wellX, wellY);
            openCells.Remove((wellX, wellY));

            // Place ground markers on cardinal adjacent cells
            if (mainWell != null)
                PlaceWellGroundMarkers(zone, factory, openCells, wellX, wellY, settlementId, mainWell);
        }

        private void PlaceWellGroundMarkers(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            int wellX,
            int wellY,
            string settlementId,
            RepairableSiteState mainWell)
        {
            if (!factory.Blueprints.ContainsKey("WellGroundMarker"))
                return;

            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                int mx = wellX + CardinalOffsets[i].dx;
                int my = wellY + CardinalOffsets[i].dy;
                if (!zone.InBounds(mx, my))
                    continue;

                Cell cell = zone.GetCell(mx, my);
                if (cell == null || !cell.IsPassable())
                    continue;

                Entity marker = TryCreateEntity(factory, "WellGroundMarker");
                if (marker == null)
                    continue;

                if (!string.IsNullOrEmpty(settlementId))
                    marker.Properties["SettlementId"] = settlementId;
                marker.Properties["SettlementSiteId"] = mainWell.SiteId;
                marker.SetTag("WellGroundMarker", "");

                SettlementSiteVisuals.ApplyToEntity(marker, mainWell);
                zone.AddEntity(marker, mx, my);
            }
        }

        private void PlaceOven(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells, string settlementId, RepairableSiteState ovenSite)
        {
            if (openCells.Count == 0)
                return;

            Entity entity = PlaceEntity(zone, factory, rng, openCells, "Oven");
            if (entity == null)
                return;

            if (!string.IsNullOrEmpty(settlementId))
                entity.Properties["SettlementId"] = settlementId;

            if (ovenSite != null)
            {
                entity.Properties["SettlementSiteId"] = ovenSite.SiteId;

                var ovenPart = new OvenSitePart();
                ovenPart.SettlementId = settlementId;
                ovenPart.SiteId = ovenSite.SiteId;
                entity.AddPart(ovenPart);

                SettlementSiteVisuals.ApplyToEntity(entity, ovenSite);

                Cell ovenCell = zone.GetEntityCell(entity);
                if (ovenCell != null)
                    PlaceOvenGroundMarkers(zone, factory, openCells, ovenCell.X, ovenCell.Y, settlementId, ovenSite);
            }
        }

        private void PlaceOvenGroundMarkers(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            int ovenX,
            int ovenY,
            string settlementId,
            RepairableSiteState ovenSite)
        {
            if (!factory.Blueprints.ContainsKey("OvenGroundMarker"))
                return;

            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                int mx = ovenX + CardinalOffsets[i].dx;
                int my = ovenY + CardinalOffsets[i].dy;
                if (!zone.InBounds(mx, my))
                    continue;

                Cell cell = zone.GetCell(mx, my);
                if (cell == null || !cell.IsPassable())
                    continue;

                Entity marker = TryCreateEntity(factory, "OvenGroundMarker");
                if (marker == null)
                    continue;

                if (!string.IsNullOrEmpty(settlementId))
                    marker.Properties["SettlementId"] = settlementId;
                marker.Properties["SettlementSiteId"] = ovenSite.SiteId;
                marker.SetTag("OvenGroundMarker", "");

                SettlementSiteVisuals.ApplyToEntity(marker, ovenSite);
                zone.AddEntity(marker, mx, my);
            }
        }

        private void PlaceLantern(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> openCells, string settlementId, RepairableSiteState lanternSite)
        {
            if (openCells.Count == 0)
                return;

            Entity entity = PlaceEntity(zone, factory, rng, openCells, "WatchLantern");
            if (entity == null)
                return;

            if (!string.IsNullOrEmpty(settlementId))
                entity.Properties["SettlementId"] = settlementId;

            if (lanternSite != null)
            {
                entity.Properties["SettlementSiteId"] = lanternSite.SiteId;

                var lanternPart = new LanternSitePart();
                lanternPart.SettlementId = settlementId;
                lanternPart.SiteId = lanternSite.SiteId;
                entity.AddPart(lanternPart);

                SettlementSiteVisuals.ApplyToEntity(entity, lanternSite);

                Cell lanternCell = zone.GetEntityCell(entity);
                if (lanternCell != null)
                    PlaceLanternGroundMarkers(zone, factory, openCells, lanternCell.X, lanternCell.Y, settlementId, lanternSite);
            }
        }

        private void PlaceLanternGroundMarkers(
            Zone zone,
            EntityFactory factory,
            List<(int x, int y)> openCells,
            int lanternX,
            int lanternY,
            string settlementId,
            RepairableSiteState lanternSite)
        {
            if (!factory.Blueprints.ContainsKey("LanternGroundMarker"))
                return;

            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                int mx = lanternX + CardinalOffsets[i].dx;
                int my = lanternY + CardinalOffsets[i].dy;
                if (!zone.InBounds(mx, my))
                    continue;

                Cell cell = zone.GetCell(mx, my);
                if (cell == null || !cell.IsPassable())
                    continue;

                Entity marker = TryCreateEntity(factory, "LanternGroundMarker");
                if (marker == null)
                    continue;

                if (!string.IsNullOrEmpty(settlementId))
                    marker.Properties["SettlementId"] = settlementId;
                marker.Properties["SettlementSiteId"] = lanternSite.SiteId;
                marker.SetTag("LanternGroundMarker", "");

                SettlementSiteVisuals.ApplyToEntity(marker, lanternSite);
                zone.AddEntity(marker, mx, my);
            }
        }

        // The Salt-Vault river is passable, so a valid walking square can
        // be a poor hearth. Preserve the original roll when dry. Otherwise
        // find the nearest bare bank without another draw from the zone RNG.
        private static bool InWater(Cell cell)
        {
            foreach (var e in cell.Occupants)
                if (e.HasPart<LiquidPoolPart>()) return true;
            return false;
        }

        private static int DryHearthIndex(Zone zone, List<(int x, int y)> cells, int original)
        {
            var (x, y) = cells[original];
            if (!InWater(zone.GetCell(x, y))) return original;
            int best = -1, distance = int.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                var (cx, cy) = cells[i];
                int d = Math.Abs(cx - x) + Math.Abs(cy - y);
                if (d >= distance) continue;
                var cell = zone.GetCell(cx, cy);
                if (cell.Objects.Count != 1 || cell.Objects[0].BlueprintName != "Sand"
                    || !cell.IsPassable() || zone.GenReservedCells.Contains((cx, cy))) continue;
                best = i;
                distance = d;
            }
            return best;
        }

        private void SetupCampfire(Zone zone, EntityFactory factory, Entity campfire,
            List<(int x, int y)> openCells)
        {
            // BIOME-OVERHAUL A4: the Campfire blueprint now carries the
            // Campfire part itself (so stamp/scenario campfires get the
            // rest action too) — guard against double-adding here.
            if (campfire.GetPart<CampfirePart>() == null)
                campfire.AddPart(new CampfirePart());

            Cell cell = zone.GetEntityCell(campfire);
            if (cell == null)
                return;

            if (!factory.Blueprints.ContainsKey("CampfireGroundMarker"))
                return;

            // Place warm-glow ground markers on cardinal cells
            for (int i = 0; i < CardinalOffsets.Length; i++)
            {
                int mx = cell.X + CardinalOffsets[i].dx;
                int my = cell.Y + CardinalOffsets[i].dy;
                if (!zone.InBounds(mx, my))
                    continue;

                Cell markerCell = zone.GetCell(mx, my);
                if (markerCell == null || !markerCell.IsPassable())
                    continue;

                if (zone.ZoneID == StillleafSaltVault.ZoneId && InWater(markerCell))
                    continue;
                Entity marker = TryCreateEntity(factory, "CampfireGroundMarker");
                if (marker == null)
                    continue;

                zone.AddEntity(marker, mx, my);
            }
        }

        private static readonly string[] MerchantRepairStock =
        {
            "SilverSand",
            "FireClay",
            "WardOil",
            "Antidote",
            "BurnSalve",
            "HealingTonic"
        };

        // BIOME-OVERHAUL A6: the Scribe is the diegetic ink source —
        // they copy grimoires for a living. Two vials per village makes
        // the rental currency renewable (previously the starting 50 Ink
        // was a lifetime supply).
        private static readonly string[] ScribeStock =
        {
            "InkVial",
            "InkVial"
        };

        private void StockMerchant(Entity merchant, EntityFactory factory)
        {
            if (merchant == null)
                return;

            var inventory = merchant.GetPart<InventoryPart>();
            if (inventory == null)
                return;

            for (int i = 0; i < MerchantRepairStock.Length; i++)
            {
                Entity item = TryCreateEntity(factory, MerchantRepairStock[i]);
                if (item != null)
                    inventory.AddObject(item);
            }
        }

        // BIOME-OVERHAUL A6 — see ScribeStock. Mirrors StockMerchant's
        // null-tolerant shape (a village without a Scribe blueprint just
        // skips).
        private void StockScribe(Entity scribe, EntityFactory factory)
        {
            if (scribe == null)
                return;

            var inventory = scribe.GetPart<InventoryPart>();
            if (inventory == null)
                return;

            for (int i = 0; i < ScribeStock.Length; i++)
            {
                Entity item = TryCreateEntity(factory, ScribeStock[i]);
                if (item != null)
                    inventory.AddObject(item);
            }
        }

        // WRS.M4: blueprints the Quartermaster keeps on the rack. Each
        // is tagged Rentable + has CommercePart (so RentalSystem.
        // GetRentalCost can scale from buy price). Stacker is overridden
        // to MaxStack=1 in the blueprint so AddObject's auto-merge
        // doesn't orphan a freshly-attached RentalPart on a duplicate
        // — see Docs/WEAPON-RENTAL-SYSTEM.md cold-eye-3.
        private static readonly string[] QuartermasterRentalStock =
        {
            "LoanerDagger",
            "LoanerSpear",
            "LoanerLongsword"
        };

        private void StockQuartermaster(Entity quartermaster, EntityFactory factory)
        {
            if (quartermaster == null)
                return;

            var inventory = quartermaster.GetPart<InventoryPart>();
            if (inventory == null)
                return;

            for (int i = 0; i < QuartermasterRentalStock.Length; i++)
            {
                Entity item = TryCreateEntity(factory, QuartermasterRentalStock[i]);
                if (item != null)
                    inventory.AddObject(item);
            }
        }

        private static Entity TryCreateEntity(EntityFactory factory, string blueprint)
        {
            if (factory == null || string.IsNullOrEmpty(blueprint) || !factory.Blueprints.ContainsKey(blueprint))
                return null;

            return factory.CreateEntity(blueprint);
        }

        private void SetConversation(Entity entity, string conversationId)
        {
            var conversation = entity?.GetPart<ConversationPart>();
            if (conversation != null && !string.IsNullOrEmpty(conversationId))
                conversation.ConversationID = conversationId;
        }

        /// <summary>
        /// Starting-village-only: place a quest-giver (Root Beer Guy) + his lost
        /// notebook so the player encounters a complete fetch quest in NORMAL
        /// PLAY — not a dev scenario. The notebook carries
        /// <c>CompleteObjectiveOnTaken</c> (Q5.2 instant fast-path); the quest
        /// objective ALSO has an <c>IfHaveItem:DetectiveNotebook</c> trigger so
        /// completion is order-independent (robust even if the player grabs the
        /// notebook before accepting the quest — no soft-lock). The quest +
        /// dialogue auto-load from RootBeerGuyCase.json / RootBeerGuy_Quest.json.
        /// See Docs/QUEST-IN-WORLD.md. Fail-soft: no-ops if cells/NPC unavailable.
        /// </summary>
        private void PlaceStartingVillageQuestGiver(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "RootBeerGuy_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "RootBeerGuyCase" });
            var render = giver.GetPart<RenderPart>();
            if (render != null) { render.DisplayName = "Hallun"; render.RenderString = "r"; render.ColorString = "&r"; }

            // The lost notebook — built directly (no blueprint) so it carries the
            // quest Part. BlueprintName "DetectiveNotebook" makes IfHaveItem match.
            if (openCells.Count == 0) return;
            int idx = rng.Next(openCells.Count);
            var (nx, ny) = openCells[idx];
            openCells.RemoveAt(idx);

            var notebook = new Entity { ID = "DetectiveNotebook", BlueprintName = "DetectiveNotebook" };
            notebook.Tags["Item"] = "";
            notebook.AddPart(new RenderPart { DisplayName = "witness-book", RenderString = "=", ColorString = "&W", RenderLayer = 5 });
            notebook.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
            notebook.AddPart(new CavesOfOoo.Storylets.CompleteObjectiveOnTaken { Quest = "RootBeerGuyCase", Objective = "find_notebook" });
            if (zone.AddEntity(notebook, nx, ny))
            {
                // Hallun remembers a part of town. Never track the book after it moves.
                var (sx, sy) = VillageBuilder.GetVillageSquareCenter();
                string side = (Math.Abs(ny - sy) <= 3 ? "" : ny < sy ? "north" : "south")
                    + (Math.Abs(nx - sx) <= 6 ? "" : nx < sx ? "west" : "east");
                giver.Properties["WitnessBookArea"] = side == "" ? "near the village square" : "on the " + side + " side of town";
            }

            // The soot gremlin — slaying it (by ANYONE: player, warden, etc.)
            // sets rbg_gremlin_routed via SetFactWhenSlain. The quest's
            // drive_off_gremlin objective polls that fact (IfFact), so the kill
            // counts whether it happens before OR after the player accepts —
            // order-independent, no soft-lock (Docs/QUEST-IN-WORLD.md, Q5.4).
            if (openCells.Count == 0) return;
            int gidx = rng.Next(openCells.Count);
            var (gx, gy) = openCells[gidx];
            openCells.RemoveAt(gidx);
            Entity gremlin = TryCreateEntity(factory, "SootGremlin");
            if (gremlin != null)
            {
                gremlin.AddPart(new CavesOfOoo.Storylets.SetFactWhenSlain { Fact = "rbg_gremlin_routed", Value = 1 });
                var gr = gremlin.GetPart<RenderPart>();
                if (gr != null) { gr.DisplayName = "soot gremlin"; gr.ColorString = "&K"; }
                zone.AddEntity(gremlin, gx, gy);
            }
        }

        /// <summary>
        /// Starting-village-only: BMO's Lost Cartridge — a REACH-A-LOCATION quest
        /// (Docs/QUEST-DESIGN-CATALOG.md #11). Places BMO (quest-giver) + an "old
        /// stump" marker carrying <c>QuestMarkerTriggerPart</c>: walking onto the
        /// stump (player only) sets <c>bmo_stump_reached</c>, which the
        /// reach_stump objective polls (IfFact) — order-independent. Showcases
        /// the Tier-3 reach-location primitive in normal play. Fail-soft.
        /// </summary>
        private void PlaceBmoQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity bmo = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (bmo == null) return;
            SetConversation(bmo, "BMO_Quest");
            bmo.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "BmoCartridge" });
            var br = bmo.GetPart<RenderPart>();
            if (br != null) { br.DisplayName = "Ellun"; br.RenderString = "b"; br.ColorString = "&c"; }

            // The "old stump" — a reach-location marker. Non-solid so the player
            // can step onto its cell; QuestMarkerTriggerPart (player-gated,
            // persistent) sets the fact on arrival.
            if (openCells.Count == 0) return;
            int idx = rng.Next(openCells.Count);
            var (mx, my) = openCells[idx];
            openCells.RemoveAt(idx);
            var stump = new Entity { ID = "OldStump", BlueprintName = "OldStump" };
            stump.AddPart(new RenderPart { DisplayName = "old stump", RenderString = "o", ColorString = "&y" });
            stump.AddPart(new PhysicsPart { Solid = false });
            stump.AddPart(new CavesOfOoo.Storylets.QuestMarkerTriggerPart { Fact = "bmo_stump_reached", Value = 1 });
            zone.AddEntity(stump, mx, my);
        }

        /// <summary>Six global stories, each hosted once in the authored world.
        /// Quest IDs and objective facts are intentionally not repeatable templates.</summary>
        private static readonly string[] VillageQuestPool = { "CrunchyLocket", "HiddenShrine", "ClearTheWarren", "TheCandyTax", "MessageForHermit", "StrongestInOoo" };

        /// <summary>Return a global story only at its canonical surface host.
        /// Exact matching excludes underground copies, malformed addresses and
        /// unrelated villages. Existing cached graphs are not rewritten.</summary>
        public static string PickVillageQuest(string zoneId)
        {
            switch (zoneId)
            {
                case "Overworld.13.7.0": return "CrunchyLocket";     // Tine
                case "Overworld.14.9.0": return "HiddenShrine";      // Quillhold
                case "Overworld.8.16.0": return "ClearTheWarren";    // Wellmeet
                case "Overworld.7.8.0": return "TheCandyTax";         // Gantry
                case "Overworld.5.9.0": return "MessageForHermit";   // Posy
                case "Overworld.15.6.0": return "StrongestInOoo";    // Sumphold
                default: return null;
            }
        }

        /// <summary>Read-only view of the distributable pool, for tests/tools.
        /// Lets the pool-distribution test assert its invariants
        /// (every pick is in the pool, all entries are reachable, no dupes)
        /// without hard-coding the pool size — so the test survives future
        /// pool growth untouched.</summary>
        public static IReadOnlyList<string> VillageQuestPoolIds => VillageQuestPool;

        private void PlaceDistributedVillageQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            switch (PickVillageQuest(zone.ZoneID))
            {
                case "CrunchyLocket":  PlaceCrunchyLocketQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
                case "ClearTheWarren": PlaceWarrenQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
                case "TheCandyTax":    PlaceCandyTaxQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
                case "MessageForHermit": PlaceMessageForHermitQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
                case "StrongestInOoo": PlaceStrongmanQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
                case "HiddenShrine":   PlacePilgrimShrineQuest(zone, factory, rng, interiorCells, openCells, settlementId); break;
            }
        }

        /// <summary>Pool quest — Crunchy's Lost Locket (fetch). Giver + a locket
        /// (IfHaveItem + CompleteObjectiveOnTaken).</summary>
        private void PlaceCrunchyLocketQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "Crunchy_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "CrunchyLocket" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "Belis"; r.RenderString = "c"; r.ColorString = "&w"; }

            if (openCells.Count == 0) return;
            int idx = rng.Next(openCells.Count);
            var (x, y) = openCells[idx];
            openCells.RemoveAt(idx);
            var locket = new Entity { ID = "CrunchyLocket", BlueprintName = "CrunchyLocket" };
            locket.Tags["Item"] = "";
            locket.AddPart(new RenderPart { DisplayName = "carved name-token", RenderString = "*", ColorString = "&Y" });
            locket.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
            locket.AddPart(new CavesOfOoo.Storylets.CompleteObjectiveOnTaken { Quest = "CrunchyLocket", Objective = "find_locket" });
            zone.AddEntity(locket, x, y);
        }

        /// <summary>Pool quest — The Hidden Shrine (reach-a-location). Giver + a
        /// shrine marker (QuestMarkerTriggerPart → IfFact).</summary>
        private void PlacePilgrimShrineQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "Pilgrim_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "HiddenShrine" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "pilgrim"; r.RenderString = "p"; r.ColorString = "&w"; }

            if (openCells.Count == 0) return;
            int idx = rng.Next(openCells.Count);
            var (x, y) = openCells[idx];
            openCells.RemoveAt(idx);
            var shrine = new Entity { ID = "HiddenShrineMarker", BlueprintName = "HiddenShrineMarker" };
            shrine.AddPart(new RenderPart { DisplayName = "hidden shrine", RenderString = "+", ColorString = "&m" });
            shrine.AddPart(new PhysicsPart { Solid = false });
            shrine.AddPart(new CavesOfOoo.Storylets.QuestMarkerTriggerPart { Fact = "shrine_reached", Value = 1 });
            zone.AddEntity(shrine, x, y);
        }

        /// <summary>Pool quest — Clear the Warren (kill-N counter). Giver + THREE
        /// "dirt gnome" mobs with their own blueprint, each carrying
        /// <c>AddFactWhenSlain</c> on the SHARED <c>warren_gnomes_routed</c> fact.
        /// Slaying all three — in any order, by any killer (player, warden) —
        /// drives the <c>IfFact:warren_gnomes_routed:>=:3</c> objective; the fact
        /// persists and the objective is polled by the tick, so the kills count
        /// whether they happen before OR after accepting (no soft-lock). This is
        /// the first WORLD use of the Q5.5 counter primitive. The fact + threshold
        /// MUST match ClearTheWarren.json (builder↔content seam, pinned by
        /// QuestVillagePoolTests + this builder's placement test). Fail-soft.</summary>
        private void PlaceWarrenQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "Warren_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "ClearTheWarren" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "frazzled farmer"; r.RenderString = "f"; r.ColorString = "&w"; }

            for (int i = 0; i < 3; i++)
            {
                if (openCells.Count == 0) return;
                int gi = rng.Next(openCells.Count);
                var (gx, gy) = openCells[gi];
                openCells.RemoveAt(gi);
                Entity gnome = TryCreateEntity(factory, "DirtGnome");
                if (gnome == null) continue;
                gnome.AddPart(new CavesOfOoo.Storylets.AddFactWhenSlain { Fact = "warren_gnomes_routed", Amount = 1 });
                var gr = gnome.GetPart<RenderPart>();
                if (gr != null) { gr.DisplayName = "dirt gnome"; gr.RenderString = "g"; gr.ColorString = "&y"; }
                // Keep generic quest remains even if this independently
                // authored creature is retuned in a later content pass.
                var gc = gnome.GetPart<CorpsePart>();
                if (gc != null) gc.CorpseBlueprint = "CreatureCorpse";
                zone.AddEntity(gnome, gx, gy);
            }
        }

        /// <summary>Pool quest — The Candy Tax (collect-N via dialogue). Giver
        /// (Peppermint Butler) + THREE "villager" NPCs that SHARE the
        /// <c>CandyCitizen</c> conversation. Each citizen's collect choice is
        /// gated <c>IfNotSpeakerHaveProperty:candy_taxed</c> and sets that
        /// property on collect, so each ENTITY contributes to the
        /// <c>candy_taxes_collected</c> AddFact counter exactly once (re-talking
        /// a paid citizen can't farm it). The objective polls
        /// <c>IfFact:candy_taxes_collected:>=:3</c> — order-independent. First
        /// world use of the dialogue counter. Fail-soft.</summary>
        private void PlaceCandyTaxQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "CandyTax_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "TheCandyTax" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "Clerk Padok"; r.RenderString = "P"; r.ColorString = "&W"; }

            for (int i = 0; i < 4; i++)  // BETA AUDIT #13: 4 citizens, threshold stays 3 — one death no longer wedges the quest
            {
                Entity citizen = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
                if (citizen == null) return;
                SetConversation(citizen, "CandyCitizen");
                var cr = citizen.GetPart<RenderPart>();
                if (cr != null) { cr.DisplayName = "villager"; cr.RenderString = "c"; cr.ColorString = "&m"; }
            }
        }

        /// <summary>Pool quest — A Message for the Hermit (deliver / talk-to).
        /// Giver (worried baker) + RECIPIENT (the hermit), both placed in the
        /// village. The hermit's <c>Hermit_Quest</c> dialogue carries the
        /// completion: its [Deliver] choice is gated <c>IfQuestActive</c> +
        /// <c>IfFact:hermit_message_delivered:&lt;:1</c> and runs
        /// <c>SetFact:hermit_message_delivered:1</c>. The objective polls
        /// <c>IfFact:hermit_message_delivered:>=:1</c> — you can only deliver
        /// after accepting (no soft-lock) and can't re-deliver. First world use
        /// of the deliver/talk-to archetype. Fail-soft.</summary>
        private void PlaceMessageForHermitQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "Baker_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "MessageForHermit" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "worried baker"; r.RenderString = "b"; r.ColorString = "&w"; }

            Entity hermit = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (hermit == null) return;
            SetConversation(hermit, "Hermit_Quest");
            var hr = hermit.GetPart<RenderPart>();
            if (hr != null) { hr.DisplayName = "the hermit"; hr.RenderString = "h"; hr.ColorString = "&K"; }
        }

        /// <summary>Pool quest — Strongest in Ooo (STAT-GATED feat). A single
        /// giver (panicked candy citizen); the "lift the gumdrop boulder" choice
        /// is gated <c>IfStatAtLeast:Strength:18</c> in dialogue, with an
        /// <c>IfNotStatAtLeast</c> come-back-stronger branch (no world object —
        /// the feat IS the stat check). Completion rewards XP + drams + faction
        /// reputation (<c>ChangeFactionFeeling:SaccharineConcord:Player</c>) —
        /// first world use of a stat gate AND a rep reward in a quest. No
        /// soft-lock: too weak → train + return. Fail-soft.</summary>
        private void PlaceStrongmanQuest(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string settlementId)
        {
            Entity giver = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, "Villager", settlementId);
            if (giver == null) return;
            SetConversation(giver, "Strongman_Quest");
            giver.AddPart(new CavesOfOoo.Storylets.QuestBeaconPart { Quest = "StrongestInOoo" });
            var r = giver.GetPart<RenderPart>();
            if (r != null) { r.DisplayName = "panicked villager"; r.RenderString = "p"; r.ColorString = "&R"; }
        }

        private List<(int x, int y)> GatherOpenCells(Zone zone)
        {
            var cells = new List<(int x, int y)>();
            zone.ForEachCell((cell, x, y) =>
            {
                // STARTING TOWN: cells claimed by shop stamps
                // (Zone.GenReservedCells) are off-limits — the oven,
                // compass stones, and NPCs must not land inside a shop.
                // Mirrors PopulationBuilder's A2 fix.
                if (cell.IsPassable() && !zone.GenReservedCells.Contains((x, y)))
                    cells.Add((x, y));
            });
            return cells;
        }

        /// <summary>
        /// Gather passable cells that are on StoneFloor (building interiors).
        /// Used to bias NPC spawning toward buildings instead of random outdoor cells.
        /// Excludes cells that already have furniture (Chair, Bed) to prevent NPCs
        /// from spawning on top of furniture without going through the idle-query flow.
        /// Call this AFTER all terrain and decor placement.
        /// </summary>
        private List<(int x, int y)> GatherInteriorCells(Zone zone)
        {
            var cells = new List<(int x, int y)>();
            zone.ForEachCell((cell, x, y) =>
            {
                if (!cell.IsPassable() || (RespectInteriorReservations && zone.GenReservedCells.Contains((x,y))) || IsPreferredServiceCell(cell)) return;

                bool isInterior = false;
                bool hasFurniture = false;
                for (int i = 0; i < cell.Objects.Count; i++)
                {
                    if (cell.Objects[i].BlueprintName == "StoneFloor")
                        isInterior = true;
                    if (cell.Objects[i].HasTag("Furniture"))
                        hasFurniture = true;
                }

                if (isInterior && !hasFurniture)
                    cells.Add((x, y));
            });
            return cells;
        }

        /// <summary>
        /// Place an NPC, preferring building interior cells first.
        /// Falls back to any open cell if no interior cells remain.
        /// Keeps both cell lists in sync when a cell is consumed.
        /// </summary>
        private Entity PlaceNPCInInterior(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells,
            string blueprint, string settlementId)
        {
            if(preferredServices.TryGetValue(blueprint,out var preferred))
            {
                preferredServices.Remove(blueprint);
                if(ValidServiceCell(zone,preferred))
                {
                    var placed=TryCreateEntity(factory,blueprint);
                    if(placed!=null&&zone.AddEntity(placed,preferred.X,preferred.Y))
                    {
                        interiorCells.Remove((preferred.X,preferred.Y));openCells.Remove((preferred.X,preferred.Y));WireNPC(placed,settlementId);
                        CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServicePlaced",payload:new{zoneId=zone.ZoneID,blueprint,x=preferred.X,y=preferred.Y});return placed;
                    }
                }
                CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServiceRejected",payload:new{zoneId=zone.ZoneID,blueprint,reason="changed-or-invalid-service-owner"});
            }
            // Try interior first
            if (interiorCells.Count > 0)
            {
                int idx = rng.Next(interiorCells.Count);
                var (x, y) = interiorCells[idx];

                Entity npc = TryCreateEntity(factory, blueprint);
                if (npc != null)
                {
                    zone.AddEntity(npc, x, y);
                    interiorCells.RemoveAt(idx);
                    openCells.Remove((x, y)); // keep open list in sync
                    WireNPC(npc, settlementId);
                    return npc;
                }
            }

            // Fallback to any open cell
            return PlaceNPC(zone, factory, rng, openCells, blueprint, settlementId);
        }

        private void PrepareServiceCells(Zone zone,List<(int x,int y)> openCells)
        {
            preferredServices.Clear();if(PreferredServiceCell==null)return;
            foreach(string role in ServiceRoles)
            {
                var cell=PreferredServiceCell(zone,role);if(cell==null)continue;
                if(!ValidServiceCell(zone,cell)||IsPreferredServiceCell(cell))
                {CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServiceRejected",payload:new{zoneId=zone.ZoneID,blueprint=role,reason="invalid-preferred-cell"});continue;}
                preferredServices.Add(role,cell);openCells.Remove((cell.X,cell.Y));
            }
        }
        private bool IsPreferredServiceCell(Cell cell)
        {foreach(var claimed in preferredServices.Values)if(ReferenceEquals(claimed,cell))return true;return false;}
        private static bool ValidServiceCell(Zone zone,Cell cell)
        {
            if(zone==null||cell==null||!ReferenceEquals(zone.GetCell(cell.X,cell.Y),cell)||!cell.IsInterior||!cell.IsPassable()||zone.GenReservedCells.Contains((cell.X,cell.Y)))return false;
            bool floor=false;
            foreach(var owner in cell.Objects)
            {
                if(owner.BlueprintName=="StoneFloor")floor=true;
                if(owner.HasTag("Furniture")||owner.HasTag("Creature")||owner.HasPart<BrainPart>()||owner.HasPart<LiquidPoolPart>()||owner.HasPart<StairsUpPart>()||owner.HasPart<StairsDownPart>())return false;
            }
            return floor;
        }

        /// <summary>
        /// Apply faction and settlement wiring to a newly-placed NPC.
        /// Shared between PlaceNPC and PlaceNPCInInterior.
        /// </summary>
        private void WireNPC(Entity npc, string settlementId)
        {
            if (npc == null) return;
            npc.SetTag("CanOpenDoors");
            if (_poi?.Faction != null)
                npc.SetTag("Faction", _poi.Faction);
            if (!string.IsNullOrEmpty(settlementId))
                npc.Properties["SettlementId"] = settlementId;
        }

        /// <summary>
        /// Tier 3d: Per-NPC chair ownership.
        /// Finds the unowned chair nearest to the NPC's spawn position and sets
        /// ChairPart.Owner to the NPC's entity ID. After this, only this specific
        /// NPC can query/sit in this chair (IdleQueryEvent's Owner check rejects
        /// any querier whose ID doesn't match and doesn't have Owner as a tag).
        ///
        /// If no chair exists in the zone, or all chairs are already owned,
        /// this is a no-op — the NPC falls back to querying any available chair.
        /// </summary>
        private static void AssignNearestChairOwner(Zone zone, Entity owner)
        {
            if (zone == null || owner == null) return;

            var ownerCell = zone.GetEntityCell(owner);
            if (ownerCell == null) return;

            Entity nearestChair = null;
            int nearestDist = int.MaxValue;

            foreach (var entity in zone.GetReadOnlyEntities())
            {
                var chairPart = entity.GetPart<ChairPart>();
                if (chairPart == null) continue;
                if (!string.IsNullOrEmpty(chairPart.Owner)) continue; // already owned

                var chairCell = zone.GetEntityCell(entity);
                if (chairCell == null) continue;

                int dist = AIHelpers.ChebyshevDistance(ownerCell.X, ownerCell.Y, chairCell.X, chairCell.Y);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearestChair = entity;
                }
            }

            if (nearestChair != null)
                nearestChair.GetPart<ChairPart>().Owner = owner.ID;
        }

        /// <summary>
        /// Phase 6 M3.3: place a single Shrine in a random interior cell.
        /// Called from <see cref="BuildZone"/> before NPC placement so the
        /// shrine claims a cell that no NPC will overlap. Fail-soft:
        /// returns a no-op when the Shrine blueprint is missing or no
        /// interior cells are available (the AIFleeToShrine part will
        /// degrade gracefully to AISelfPreservation fallback in that case).
        /// </summary>
        private void PlaceShrine(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells)
        {
            if (zone == null || factory == null) return;
            if (!factory.Blueprints.ContainsKey("Shrine")) return;
            if (interiorCells == null || interiorCells.Count == 0) return;

            int idx = rng.Next(interiorCells.Count);
            var (x, y) = interiorCells[idx];

            Entity shrine = TryCreateEntity(factory, "Shrine");
            if (shrine == null) return;

            zone.AddEntity(shrine, x, y);
            interiorCells.RemoveAt(idx);
            openCells.Remove((x, y));
        }

        /// <summary>
        /// Phase 6 M3.1: place <paramref name="minCount"/>–<paramref name="maxCount"/>
        /// VillageChild entities in passable interior cells near
        /// <paramref name="anchor"/> (typically the Innkeeper). Ring-scans
        /// outward up to <paramref name="maxRadius"/> for cells that are BOTH
        /// still in the interior list AND passable. Children are registered as
        /// NPCs via <see cref="WireNPC"/> so they inherit the settlement's
        /// faction and settlement id like any other villager.
        ///
        /// Fails soft: if no matching cells exist within the radius, fewer
        /// children spawn (possibly zero). Zero children is not an error.
        /// </summary>
        private void PlaceVillageChildrenNearAnchor(
            Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells,
            Entity anchor, string settlementId,
            int minCount, int maxCount, int maxRadius)
        {
            if (zone == null || factory == null || anchor == null) return;
            if (!factory.Blueprints.ContainsKey("VillageChild")) return;

            var anchorCell = zone.GetEntityCell(anchor);
            if (anchorCell == null) return;

            // How many to place this pass. rng.Next(min, max+1) is inclusive
            // on both ends.
            int targetCount = minCount + rng.Next(maxCount - minCount + 1);
            if (targetCount <= 0) return;

            // Build a candidate list of interior cells within the radius of
            // the anchor. Interior cells are already filtered for
            // passability; we just need the ones close to the anchor.
            var candidates = new List<(int x, int y)>();
            for (int i = 0; i < interiorCells.Count; i++)
            {
                var (x, y) = interiorCells[i];
                int dist = AIHelpers.ChebyshevDistance(anchorCell.X, anchorCell.Y, x, y);
                if (dist > 0 && dist <= maxRadius)
                    candidates.Add((x, y));
            }

            // Shuffle candidates to randomize placement order (Fisher-Yates).
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            int placed = 0;
            for (int i = 0; i < candidates.Count && placed < targetCount; i++)
            {
                var (x, y) = candidates[i];

                Entity child = TryCreateEntity(factory, "VillageChild");
                if (child == null) return; // blueprint missing — bail for the rest
                zone.AddEntity(child, x, y);
                interiorCells.Remove((x, y));
                openCells.Remove((x, y));
                WireNPC(child, settlementId);
                placed++;
            }
        }
    }
}

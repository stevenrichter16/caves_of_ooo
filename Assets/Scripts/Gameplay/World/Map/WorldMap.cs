namespace CavesOfOoo.Core
{
    /// <summary>
    /// <para><b>Append only, never reorder.</b> Biome is serialized as a
    /// raw int with a strict save-version check that cannot detect a
    /// remap — inserting a member would silently relabel every tile in
    /// every existing save.</para>
    ///
    /// <para>The first four are the pre-Felling prototype biomes. They
    /// are no longer placed on the surface (the authored map uses the six
    /// canon biomes) but remain live: underground zones, villages, lairs
    /// and every test fixture still route through them, and old saves
    /// still contain them.</para>
    /// </summary>
    public enum BiomeType
    {
        Cave,
        Desert,
        Jungle,
        Ruins,

        // The Felling world (Docs/FELLING-WORLD-DESIGN.md §3).
        /// <summary>Recovered river country; the material frame of
        /// disbelief, where the Tree is a children's story.</summary>
        Spread,
        /// <summary>Where the flood never fully drained — peat, black
        /// water, and the Bog-Taken still surfacing after a thousand
        /// years.</summary>
        Sodden,
        /// <summary>The wasteland the raw sun hit first, where the
        /// canopy was thinnest. Salt pans and exposed pre-Felling
        /// ruins.</summary>
        Beating,
        /// <summary>Choir country, thickening toward the Stump.</summary>
        Grovelands,
        /// <summary>The scraped region. Not empty — faint.</summary>
        Overwrit,
        /// <summary>The petrified stump of the god-tree, and its
        /// slopes.</summary>
        Stump,
    }

    /// <summary>
    /// 20x20 grid of biome types representing the overworld.
    /// Each cell maps to one zone. Zone IDs use format "Overworld.X.Y.Z"
    /// where Z=0 is the surface and Z>0 are underground levels.
    ///
    /// <para>The player can also physically inhabit a special
    /// "world-map zone" (ZoneID = <see cref="WorldMapZoneID"/>) which
    /// embeds the 20×20 logical grid inside a standard 80×25 Zone with
    /// offsets <see cref="WorldMapXOffset"/>, <see cref="WorldMapYOffset"/>.
    /// See <see cref="WorldCellToZoneCell"/> for the translation.
    /// Mirrors Qud's pattern: world map IS a zone, distinguished by
    /// having no dots in its ZoneID.</para>
    /// </summary>
    public class WorldMap
    {
        public const int Width = 20;
        public const int Height = 20;

        /// <summary>
        /// ZoneID for the singleton world-map zone. Distinct from
        /// "Overworld.X.Y.Z" by having no dots — mirrors Qud's
        /// <c>Zone.IsWorldMap() = ZoneID.IndexOf('.') == -1</c>.
        /// </summary>
        public const string WorldMapZoneID = "WorldMap";

        /// <summary>
        /// The zone the player wakes in — Sill, the river village at
        /// the centre of the map.
        ///
        /// <para><b>One symbol, because there used to be five</b>
        /// (Felling W0.3). This string was independently declared in
        /// <c>SettlementSiteDefinitions</c>, <c>VillagePopulationBuilder</c>
        /// and the dead <c>RiverBuilder</c>, and written as a raw
        /// literal twice more — including once in the very file that
        /// declared a constant for it. Each copy gates something
        /// different (the repairable-sites system, the five-shop town
        /// pipeline, the compass stones, the boot-into-zone call), so
        /// any single-site edit desynced the others silently.</para>
        /// </summary>
        public const string StartingZoneID = "Overworld.10.10.0";

        /// <summary>
        /// Horizontal offset where the 20-wide logical world map starts
        /// inside the 80-wide world-map zone. The 20×20 region occupies
        /// cells [30..49] × [3..22], surrounded by impassable walls.
        /// </summary>
        public const int WorldMapXOffset = 30;

        /// <summary>
        /// Vertical offset where the 20-tall logical world map starts
        /// inside the 25-tall world-map zone. Top rows 0-2 are reserved
        /// for a HUD strip; bottom rows 23-24 for a biome legend.
        /// </summary>
        public const int WorldMapYOffset = 3;

        public BiomeType[,] Tiles;
        public PointOfInterest[,] POIs;

        /// <summary>
        /// Per-cell visited flag for fog-of-war on the world-map zone.
        /// Set true the first time the player ascends onto that cell
        /// (see <see cref="WorldMapTraversal.Ascend"/>). Defaults to
        /// all false on a freshly-generated map. Persisted via
        /// <c>SaveSystem.SaveWorldMap</c>.
        /// </summary>
        public bool[,] Visited;
        public int Seed;

        // The seed and this saved generation version describe geography for
        // unexplored cells. A world without the version keeps its original rules.
        internal const int WitnessedTallyEdition = 5;
        internal const int CurrentSpreadGeographyVersion = WitnessedTallyEdition;
        // Published landfall-study saves have edition 3 terrain and their own arrival rule.
        internal const int DryLandfallEdition = 4;
        internal const string SpreadGeographyVersionKey = "SpreadRegionalGeographyVersion";
        internal int SpreadGeographyVersion { get; private set; }
        private SpreadRegionalGeography spreadGeography;
        public SpreadRegionalGeography SpreadGeography => SpreadGeographyVersion == 0
            ? null : spreadGeography ??= new SpreadRegionalGeography(this, SpreadGeographyVersion);

        internal void SetSpreadGeographyVersion(int version)
        {
            if (version < 0 || version > CurrentSpreadGeographyVersion)
                throw new System.IO.InvalidDataException($"Unsupported Spread geography version {version}.");
            if (SpreadGeographyVersion == version) return;
            SpreadGeographyVersion = version;
            spreadGeography = null;
        }

        public WorldMap(int seed)
        {
            Seed = seed;
            Tiles = new BiomeType[Width, Height];
            POIs = new PointOfInterest[Width, Height];
            Visited = new bool[Width, Height];
        }

        /// <summary>
        /// Mark a world-map cell as visited. Out-of-bounds inputs are
        /// silently ignored. Idempotent — re-marking a visited cell is
        /// a no-op.
        /// </summary>
        public void MarkVisited(int x, int y)
        {
            if (!InBounds(x, y)) return;
            Visited[x, y] = true;
        }

        /// <summary>
        /// Check whether the player has visited a world-map cell.
        /// Out-of-bounds inputs return false.
        /// </summary>
        public bool IsVisited(int x, int y)
        {
            if (!InBounds(x, y)) return false;
            return Visited[x, y];
        }

        public BiomeType GetBiome(int x, int y)
        {
            if (!InBounds(x, y)) return BiomeType.Cave;
            return Tiles[x, y];
        }

        public PointOfInterest GetPOI(int x, int y)
        {
            if (!InBounds(x, y)) return null;
            return POIs[x, y];
        }

        /// <summary>W4.7 — re-derive each Village POI's authored
        /// Profile from <see cref="WorldMapAuthoring.Places"/> by name.
        /// Called after a map is loaded: Profile is AUTHORED data, so
        /// the authoring table is its source of truth, not the save
        /// stream (which also heals saves written before profiles
        /// existed).</summary>
        public void RehydrateAuthoredProfiles()
        {
            foreach (var place in WorldMapAuthoring.Places)
            {
                var poi = GetPOI(place.X, place.Y);
                if (poi == null || poi.Type != POIType.Village) continue;
                if (poi.Name != place.Name) continue;
                poi.Profile = place.Profile;
            }
        }

        /// <summary>W5.7 — the sinkhole twin of
        /// <see cref="RehydrateAuthoredProfiles"/>: authored mouths are
        /// table-sourced (SinkholeSites.All), so a loaded world grows
        /// any mouth authored after it was saved. Empty cells only —
        /// a POI already present (whatever it is) is never displaced.</summary>
        public void RehydrateAuthoredSinkholes()
        {
            foreach (var (name, x, y) in SinkholeSites.All)
            {
                if (GetPOI(x, y) == null)
                    SetPOI(x, y, new PointOfInterest(
                        POIType.Sinkhole, name, null,
                        WorldMapAuthoring.TierAt(x, y), profile: SinkholeSites.ProfileFor(name)));
                var poi = GetPOI(x, y);
                if (poi.Type == POIType.Sinkhole && poi.Name == name)
                    poi.Profile = SinkholeSites.ProfileFor(name);
            }
        }

        /// <summary>Repair pre-site saves only where no saved POI exists.
        /// Cached ground is preserved; this does not regenerate visited terrain.</summary>
        public void RehydrateMorrowfast()
        {
            var poi = GetPOI(MorrowfastSceneRuntime.WorldX, MorrowfastSceneRuntime.WorldY);
            if (poi == null)
                SetPOI(MorrowfastSceneRuntime.WorldX, MorrowfastSceneRuntime.WorldY,
                    new PointOfInterest(POIType.Village, "Morrowfast", "Stillcord", profile: "Morrowfast"));
            else if (poi.Type == POIType.Village && poi.Name == "Morrowfast") poi.Profile = "Morrowfast";
        }

        /// <summary>Restore the pilot's authored biome on pre-pilot saves.
        /// Saved landmarks, visitation and all neighboring cells remain intact.</summary>
        public void RehydrateMultiCellPilot()
        {
            Tiles[MultiCellPilotRuntime.WorldX, MultiCellPilotRuntime.WorldY] =
                WorldMapAuthoring.BiomeAt(MultiCellPilotRuntime.WorldX, MultiCellPilotRuntime.WorldY);
        }

        public void RehydrateFellingSite()
        {
            if (GetPOI(FellingSiteBuilder.WorldX, FellingSiteBuilder.WorldY) == null)
                SetPOI(FellingSiteBuilder.WorldX, FellingSiteBuilder.WorldY,
                    new PointOfInterest(POIType.FellingSite, FellingSiteBuilder.SiteName, tier: 5));
        }

        /// <summary>ER.1 — the Root twin of <see cref="RehydrateFellingSite"/>: a loaded
        /// world grows the place where its cell is empty; a saved POI is never displaced.</summary>
        public void RehydrateRoot()
        {
            if (GetPOI(RootSiteBuilder.WorldX, RootSiteBuilder.WorldY) == null)
                SetPOI(RootSiteBuilder.WorldX, RootSiteBuilder.WorldY,
                    new PointOfInterest(POIType.Root, RootSiteBuilder.SiteName, tier: 5));
        }

        public void SetPOI(int x, int y, PointOfInterest poi)
        {
            if (InBounds(x, y))
                POIs[x, y] = poi;
        }

        public bool HasPOI(int x, int y)
        {
            return InBounds(x, y) && POIs[x, y] != null;
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        /// <summary>
        /// Convert world coordinates to a zone ID string.
        /// Format: "Overworld.X.Y.Z" where Z=0 is the surface.
        /// </summary>
        public static string ToZoneID(int x, int y, int z = 0)
        {
            return $"Overworld.{x}.{y}.{z}";
        }

        /// <summary>
        /// Parse a zone ID back to world coordinates.
        /// Returns (-1, -1, -1) if the ID is not a valid overworld zone.
        /// Handles legacy format "Overworld.X.Y" (assumes z=0).
        /// </summary>
        public static (int x, int y, int z) FromZoneID(string zoneID)
        {
            if (string.IsNullOrEmpty(zoneID) || !zoneID.StartsWith("Overworld."))
                return (-1, -1, -1);

            string[] parts = zoneID.Split('.');

            if (parts.Length == 3)
            {
                // Legacy format: "Overworld.X.Y" → z=0
                if (int.TryParse(parts[1], out int lx) && int.TryParse(parts[2], out int ly))
                    return (lx, ly, 0);
                return (-1, -1, -1);
            }

            if (parts.Length == 4)
            {
                if (int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int y)
                    && int.TryParse(parts[3], out int z))
                    return (x, y, z);
            }

            return (-1, -1, -1);
        }

        /// <summary>
        /// Check if a zone ID belongs to the overworld.
        /// </summary>
        public static bool IsOverworldZoneID(string zoneID)
        {
            if (string.IsNullOrEmpty(zoneID)) return false;
            return zoneID.StartsWith("Overworld.");
        }

        /// <summary>
        /// Get the zone ID adjacent to the given zone in direction (dx, dy).
        /// Returns null if the result would be outside world bounds.
        /// Preserves the Z coordinate.
        /// </summary>
        public static string GetAdjacentZoneID(string zoneID, int dx, int dy)
        {
            var (x, y, z) = FromZoneID(zoneID);
            if (x < 0) return null;

            int nx = x + dx;
            int ny = y + dy;

            if (nx < 0 || nx >= Width || ny < 0 || ny >= Height)
                return null;

            return ToZoneID(nx, ny, z);
        }

        /// <summary>
        /// Get the zone ID one level below (deeper underground).
        /// </summary>
        public static string GetZoneBelow(string zoneID)
        {
            var (x, y, z) = FromZoneID(zoneID);
            if (x < 0) return null;
            return ToZoneID(x, y, z + 1);
        }

        /// <summary>
        /// Get the zone ID one level above.
        /// Returns null if already at the surface (z=0).
        /// </summary>
        public static string GetZoneAbove(string zoneID)
        {
            var (x, y, z) = FromZoneID(zoneID);
            if (x < 0 || z <= 0) return null;
            return ToZoneID(x, y, z - 1);
        }

        /// <summary>
        /// Get the depth (Z coordinate) of a zone. 0 = surface.
        /// </summary>
        public static int GetDepth(string zoneID)
        {
            return FromZoneID(zoneID).z;
        }

        // ── World-map zone helpers (Qud-style) ──────────────────────

        /// <summary>
        /// Check if a zone ID refers to the world-map zone (singular).
        /// Mirrors Qud's <c>Zone.IsWorldMap()</c> — a worldmap ZoneID
        /// has no dots, distinguishing it from "Overworld.X.Y.Z".
        /// </summary>
        public static bool IsWorldMapZoneID(string zoneID)
        {
            return zoneID == WorldMapZoneID;
        }

        /// <summary>
        /// Translate a logical world-map coordinate (0..19) into the
        /// zone cell coordinate (0..79 x 0..24) on the embedded 20×20
        /// grid. Returns (-1, -1) if the input is out of bounds.
        /// Inverse: <see cref="ZoneCellToWorldCell"/>.
        /// </summary>
        public static (int zoneX, int zoneY) WorldCellToZoneCell(int worldX, int worldY)
        {
            if (worldX < 0 || worldX >= Width || worldY < 0 || worldY >= Height)
                return (-1, -1);
            return (worldX + WorldMapXOffset, worldY + WorldMapYOffset);
        }

        /// <summary>A player-facing coordinate. Chart cells use the same address as
        /// village signposts. The unplayable margin has no chart address.</summary>
        public static string CellCoordinateLabel(string zoneID, int x, int y)
        {
            if (IsWorldMapZoneID(zoneID))
            {
                (x, y) = ZoneCellToWorldCell(x, y);
                if (x < 0) return null;
            }
            return $"[{x},{y}]";
        }

        /// <summary>
        /// Translate a zone cell coordinate on the world-map zone into
        /// the logical world-map coordinate (0..19). Returns (-1, -1)
        /// if the input falls outside the embedded 20×20 region.
        /// Inverse: <see cref="WorldCellToZoneCell"/>.
        /// </summary>
        public static (int worldX, int worldY) ZoneCellToWorldCell(int zoneX, int zoneY)
        {
            int wx = zoneX - WorldMapXOffset;
            int wy = zoneY - WorldMapYOffset;
            if (wx < 0 || wx >= Width || wy < 0 || wy >= Height)
                return (-1, -1);
            return (wx, wy);
        }
    }
}

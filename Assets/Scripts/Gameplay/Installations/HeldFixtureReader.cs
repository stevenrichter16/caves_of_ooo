using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a set-down fixture says about itself in the quick and full Examine, and the derived list of what a player keeps standing (Docs/HOME-BASE-DESIGN.md sections 5.3 and 12, PB3).
    /// Everything here is read-only and derived from the live entities: nothing is saved, nothing is a ledger, and the list is rebuilt only when it is opened.
    /// </summary>
    public static class HeldFixtureReader
    {
        /// <summary>
        /// One plain sentence for a carried kit, a standing fixture the player holds, a fixture no longer held, or a kind that no longer resolves. The wording states the real
        /// consequences (it stays where it is, its contents stay in it, it can be taken up or handed over) and promises nothing about safety. Placeholder text pending voice review.
        /// </summary>
        public static string Describe(Entity fixture, PackableFixturePart part)
        {
            if (fixture == null || part == null) return null;
            var def = PackableFixtureRegistry.Get(part.Kind);
            var installable = fixture.GetPart<InstallablePart>();
            bool standing = fixture.SpatialZone != null;
            if (def == null) return "You cannot tell how this was meant to be moved. It can be left where it is.";
            if (def.Doorway)
                return fixture.GetPart<DoorPart>() is DoorPart door
                    ? (door.IsClosed ? "Closed. Blocks movement and sight." : "Open. Keep the doorway clear to close it.")
                    : "Loose door. Set it down to fit the frame.";
            if (def.Structure)
                return installable?.State == InstallablePart.Installed
                    ? "Standing wall. Blocks movement and sight. Pack up camp leaves it here."
                    : "Loose wall panel. Set it down to block movement and sight.";
            if (!standing) return "Can be set down on open ground. Once set down it stays where you put it, with whatever is in it, until you take it up again.";
            if (installable?.State == InstallablePart.Installed && fixture.GetPart<InstallationMarkerPart>()?.Origin == HeldFixtureActions.PlayerOrigin)
                return "You set this down. You can take it up or hand it over.";
            return null; // standing but no longer held: an ordinary object of the zone, so no extra line
        }

        enum Edge { Unknown, Floor, OpenDoor, Wall }

        // Describe a visible boundary around the viewer, never the contents
        // on the far side of the examined fitting. This grants no protection.
        internal static string Boundary(DescribeContext context, Entity fitting)
        {
            var zone = context?.Zone;
            if (zone == null || context.Viewer?.HasTag("Player") != true || fitting == null
                || !HeldFixtureActions.IsPlayerHeld(fitting)) return null;
            var here = zone.GetEntityCell(context.Viewer);
            var there = zone.GetEntityCell(fitting);
            if (!RouteWorkMenu.Visible(here) || !RouteWorkMenu.Visible(there)
                || Math.Max(Math.Abs(here.X - there.X), Math.Abs(here.Y - there.Y)) > 1
                || !WorldResourceActions.DisclosedGroundOccupant(fitting, zone, there)) return null;

            string walls = Walls(zone, here);
            bool threshold = false;
            foreach (var e in here.Occupants)
                if (PackableFixturePart.IsDoorway(e) && e.GetPart<DoorPart>() is DoorPart door
                    && !door.IsClosed && WorldResourceActions.DisclosedGroundOccupant(e, zone, here))
                {
                    threshold = true;
                    break;
                }
            string sky = ShadePart.WhereStanding(zone, here, there, walls != null || threshold);
            return walls == null ? sky : walls + " " + sky;
        }

        static string Walls(Zone zone, Cell here)
        {
            var edges = new Dictionary<Cell, Edge>();
            Edge Read(Cell cell)
            {
                if (!RouteWorkMenu.Visible(cell)) return Edge.Unknown;
                if (edges.TryGetValue(cell, out var cached)) return cached;
                var result = Edge.Floor;
                foreach (var e in cell.Occupants)
                {
                    if (e.HasTag("Creature") || e.GetPart<DestructiblePart>()?.Gone == true
                        || !WorldResourceActions.DisclosedGroundOccupant(e, zone, cell)) continue;
                    bool fitted = PackableFixturePart.IsStructure(e)
                        && e.GetPart<InstallablePart>()?.State == InstallablePart.Installed;
                    if (fitted && PackableFixturePart.IsDoorway(e) && e.GetPart<DoorPart>() is DoorPart door)
                    {
                        // DoorPart controls passage independently of PhysicsPart.Solid.
                        if (door.IsClosed) return edges[cell] = Edge.Wall;
                        result = Edge.OpenDoor;
                        continue;
                    }
                    else if (!(e.HasTag("Wall") && (fitted || e.GetPart<MaterialPart>()?.MaterialID == "Stone"))) continue;
                    if (e.GetPart<PhysicsPart>() is { Solid: true, Takeable: false })
                    {
                        result = Edge.Wall;
                        break;
                    }
                }
                return edges[cell] = result;
            }

            // Follow all eight legal step directions. Any unseen edge, zone
            // limit or work limit is unresolved, never a substitute for a wall.
            const int floorLimit = 64;
            var path = new Dictionary<Cell, Cell>();
            var frontier = new Queue<Cell>();
            Cell Leak(Cell close)
            {
                path.Clear();
                frontier.Clear();
                path.Add(here, null);
                frontier.Enqueue(here);
                while (frontier.Count > 0)
                {
                    var cell = frontier.Dequeue();
                    for (int dx = -1; dx <= 1; ++dx)
                    for (int dy = -1; dy <= 1; ++dy)
                    {
                        var next = zone.GetCell(cell.X + dx, cell.Y + dy);
                        if (next == null) return cell;
                        if (next == close || path.ContainsKey(next)) continue;
                        var edge = Read(next);
                        if (edge == Edge.Wall) continue;
                        if (edge == Edge.Unknown || path.Count >= floorLimit) return cell;
                        path.Add(next, cell);
                        frontier.Enqueue(next);
                    }
                }
                return null;
            }

            if (Read(here) != Edge.Floor) return null;
            var leak = Leak(null);
            if (leak == null) return "Walls enclose this space.";

            // A single missing piece must be on this first path out. Only
            // name it if closing it alone proves the whole remaining boundary.
            var openings = new List<Cell>();
            for (var at = leak; at != here; at = path[at])
            {
                int walls = 0;
                if (Read(zone.GetCell(at.X - 1, at.Y)) == Edge.Wall) walls++;
                if (Read(zone.GetCell(at.X + 1, at.Y)) == Edge.Wall) walls++;
                if (Read(zone.GetCell(at.X, at.Y - 1)) == Edge.Wall) walls++;
                if (Read(zone.GetCell(at.X, at.Y + 1)) == Edge.Wall) walls++;
                if (walls >= 2) openings.Add(at);
            }
            bool OutsideVisible(Cell gap)
            {
                for (int x = gap.X - 1; x <= gap.X + 1; ++x)
                for (int y = gap.Y - 1; y <= gap.Y + 1; ++y)
                {
                    var beyond = zone.GetCell(x, y);
                    if (beyond != null && beyond != gap && !path.ContainsKey(beyond) && Read(beyond) == Edge.Floor)
                        return true;
                }
                return false;
            }

            string Direction(Cell cell) => SoundingRodPart.Bearing(cell.X - here.X, cell.Y - here.Y);
            // In a long passage many squares might divide the floor. Prefer
            // the actual door closest to the viewer over a guessed opening.
            for (int i = openings.Count - 1; i >= 0; --i)
            {
                var at = openings[i];
                if (Read(at) == Edge.OpenDoor && Leak(at) == null && OutsideVisible(at))
                    return "Open doorway to the " + Direction(at) + ".";
            }
            Cell gap = null;
            foreach (var at in openings)
            {
                if (Read(at) != Edge.Floor || Leak(at) != null || !OutsideVisible(at)) continue;
                // At a missing corner the same two walls flank the inside
                // square. The real corner has the viewer on the inner diagonal.
                int dx = (Read(zone.GetCell(at.X + 1, at.Y)) == Edge.Wall ? 1 : 0)
                    - (Read(zone.GetCell(at.X - 1, at.Y)) == Edge.Wall ? 1 : 0);
                int dy = (Read(zone.GetCell(at.X, at.Y + 1)) == Edge.Wall ? 1 : 0)
                    - (Read(zone.GetCell(at.X, at.Y - 1)) == Edge.Wall ? 1 : 0);
                if (dx != 0 && dy != 0 && !path.ContainsKey(zone.GetCell(at.X + dx, at.Y + dy))) continue;
                if (gap != null) return null;
                gap = at;
            }
            return gap == null ? null : "Gap in the wall to the " + Direction(gap) + ".";
        }

        /// <summary>One cluster of things the player keeps standing in one zone: a position, a count and the oldest set-down tick.</summary>
        public sealed class HeldPlace
        {
            public string ZoneId;
            public int X, Y, Count, FirstTick;
            public readonly List<Entity> Fixtures = new List<Entity>();
            /// <summary>The name the player gave this camp (empty when none).</summary>
            public string Name => CampNameOf(Fixtures);
        }

        /// <summary>The names "name this camp" cycles through, in order; after the last the name is cleared.</summary>
        public static readonly string[] CampNames = { "Home", "Peat edge", "Dig site", "Lookout", "Cache", "Workshop", "Field camp", "Waystop" };

        /// <summary>The name after <paramref name="current"/> in <see cref="CampNames"/>: the first for no name or an unknown one, and empty (cleared) after the last.</summary>
        public static string NextCampName(string current)
        {
            int at = string.IsNullOrEmpty(current) ? -1 : Array.IndexOf(CampNames, current);
            if (string.IsNullOrEmpty(current) || at < 0) return CampNames[0];
            return at + 1 < CampNames.Length ? CampNames[at + 1] : "";
        }

        /// <summary>A camp's name: the first non-empty name among its fixtures by ID (every fixture of a camp carries the same one, but a piece set down later may not yet).</summary>
        public static string CampNameOf(IEnumerable<Entity> fixtures)
        {
            string best = ""; string bestId = null;
            if (fixtures != null) foreach (var e in fixtures)
            {
                string name = e?.GetPart<PackableFixturePart>()?.CampName; if (string.IsNullOrEmpty(name)) continue;
                if (bestId == null || string.CompareOrdinal(e.ID, bestId) < 0) { best = name; bestId = e.ID; }
            }
            return best;
        }

        /// <summary>Chebyshev radius that joins two fixtures into one place (the same radius as the rest-refusal radius).</summary>
        public const int ClusterRadius = 8;

        /// <summary>
        /// Every place the player keeps something standing, derived by scanning the cached zones for markers whose origin is the player's (or a relocated rig). Clusters are
        /// single-link within <see cref="ClusterRadius"/> and ordered by zone, then position. It never generates or loads a zone and it is never authoritative.
        /// </summary>
        public static List<HeldPlace> Enumerate(OverworldZoneManager manager)
        {
            var places = new List<HeldPlace>();
            if (manager == null) return places;
            var zoneIds = new List<string>(manager.CachedZones.Keys); zoneIds.Sort(StringComparer.Ordinal);
            foreach (string zoneId in zoneIds) places.AddRange(ClustersIn(zoneId, manager.CachedZones[zoneId]));
            return places;
        }

        /// <summary>The camps in one zone: every fixture the player holds, joined single-link within <see cref="ClusterRadius"/>, ordered by position.</summary>
        public static List<HeldPlace> ClustersIn(string zoneId, Zone zone)
        {
            var places = new List<HeldPlace>(); if (zone == null) return places;
            var held = new List<(Entity e, int x, int y)>();
            var owners = zone.GetReadOnlyEntitiesWithPart<InstallationMarkerPart>();
            for (int i = 0; i < owners.Count; i++)
            {
                if (PackableFixturePart.IsStructure(owners[i])) continue;
                var marker = owners[i].GetPart<InstallationMarkerPart>();
                if (marker == null || (marker.Origin != "Player" && marker.Origin != "Relocated")) continue;
                var cell = zone.GetEntityCell(owners[i]); if (cell == null) continue;
                held.Add((owners[i], cell.X, cell.Y));
            }
            if (held.Count == 0) return places;
            held.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y != b.y ? a.y.CompareTo(b.y) : string.CompareOrdinal(a.e.ID, b.e.ID));
            var parent = new int[held.Count]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            for (int i = 0; i < held.Count; i++)
                for (int j = i + 1; j < held.Count; j++)
                    if (Math.Max(Math.Abs(held[i].x - held[j].x), Math.Abs(held[i].y - held[j].y)) <= ClusterRadius) parent[Find(j)] = Find(i);
            var byRoot = new Dictionary<int, HeldPlace>(); var order = new List<int>();
            for (int i = 0; i < held.Count; i++)
            {
                int root = Find(i);
                if (!byRoot.TryGetValue(root, out var place)) { place = new HeldPlace { ZoneId = zoneId, X = held[i].x, Y = held[i].y, FirstTick = int.MaxValue }; byRoot[root] = place; order.Add(root); }
                place.Count++; place.Fixtures.Add(held[i].e);
                int tick = held[i].e.GetPart<PackableFixturePart>()?.SetTick ?? -1;
                if (tick >= 0 && tick < place.FirstTick) place.FirstTick = tick;
            }
            foreach (int root in order) { var place = byRoot[root]; if (place.FirstTick == int.MaxValue) place.FirstTick = -1; places.Add(place); }
            return places;
        }

        /// <summary>The held fixtures that make up the same camp as <paramref name="fixture"/> in this zone (including itself).</summary>
        public static List<Entity> ClusterOf(Zone zone, Entity fixture)
        {
            foreach (var place in ClustersIn(zone?.ZoneID, zone)) if (place.Fixtures.Contains(fixture)) return place.Fixtures;
            return new List<Entity> { fixture };
        }

        /// <summary>
        /// What the fixtures that hold something say about it, as the player left it: a hearth's flame and fuel ("hearth lit, 12 fuel"), a box's contents ("box holds 3"). Empty when
        /// nothing there has anything to report (an empty box, a hearth with no fuel and no flame says "hearth out" only if it ever had a fire, so a bare kit stays quiet). Derived at
        /// the moment of reading; a zone you are not in is not simulated, so this is the state you left it in.
        /// </summary>
        public static string Status(IEnumerable<Entity> fixtures)
        {
            var parts = new List<string>(); if (fixtures == null) return "";
            var list = new List<Entity>(fixtures); list.RemoveAll(e => e == null); list.Sort((a, b) => string.CompareOrdinal(a.ID, b.ID));
            foreach (var e in list)
            {
                string kind = e.GetPart<PackableFixturePart>()?.Kind;
                if (kind == CampKinds.Hearth && e.GetPart<FuelPart>() is FuelPart fuel && e.GetPart<ThermalPart>() is ThermalPart heat)
                {
                    bool lit = heat.Temperature >= CookingService.MinimumFiniteCookingTemperature && fuel.FuelMass > 0;
                    int amount = (int)Math.Floor(fuel.FuelMass);
                    if (lit) parts.Add("hearth lit, " + amount + " fuel");
                    else if (amount > 0) parts.Add("hearth cold, " + amount + " fuel");
                }
                else if (kind is CampKinds.FishTrap or CampKinds.WovenFishTrap && e.GetPart<FishTrapPart>() is FishTrapPart trap)
                {
                    // Nothing reconciles a zone you are not in, so the note projects the trap to now (read-only): what you would find.
                    int fish = trap.HeldNow(e.SpatialZone, WorldClock.CurrentTick); if (fish > 0) parts.Add("fish trap holds " + fish + " by now");
                }
                else if (kind == CampKinds.Tray && e.GetPart<SettlingTrayPart>() is SettlingTrayPart tray)
                {
                    int caught = tray.HeldNow(e.SpatialZone, WorldClock.CurrentTick); if (caught > 0) parts.Add("settling tray holds " + caught + " by now");
                }
                else if (kind is CampKinds.Box or CampKinds.Chest && e.GetPart<ContainerPart>() is ContainerPart box)
                {
                    int things = 0; foreach (var item in box.Contents) things += item.GetPart<StackerPart>()?.StackCount ?? 1;
                    if (things > 0) parts.Add((kind == CampKinds.Chest ? "chest holds " : "box holds ") + things);
                }
            }
            return parts.Count == 0 ? "" : " As you left it: " + string.Join(", ", parts) + ".";
        }

        /// <summary>
        /// What the player keeps standing in this zone, as one plain line for the moment they arrive ("You keep here: camp box, camp hearth (x2)."), or null when nothing is.
        /// Derived from the live zone each time; nothing is stored.
        /// </summary>
        public static string ArrivalNote(Zone zone)
        {
            if (zone == null) return null;
            var unnamed = new SortedDictionary<string, int>(StringComparer.Ordinal); var named = new List<string>(); var all = new List<Entity>();
            foreach (var place in ClustersIn(zone.ZoneID, zone))
            {
                all.AddRange(place.Fixtures); string label = place.Name;
                if (label == "") { foreach (var e in place.Fixtures) { string name = e.GetDisplayName(); unnamed[name] = unnamed.TryGetValue(name, out int n) ? n + 1 : 1; } continue; }
                named.Add(label + " (" + Things(place.Fixtures) + ")");
            }
            if (unnamed.Count == 0 && named.Count == 0) return null;
            var parts = new List<string>(named); foreach (var pair in unnamed) parts.Add(pair.Value == 1 ? pair.Key : pair.Key + " (x" + pair.Value + ")");
            return "You keep here: " + string.Join(", ", parts) + "." + Status(all);
        }

        static string Things(IEnumerable<Entity> fixtures)
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var e in fixtures) { string name = e.GetDisplayName(); counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1; }
            var parts = new List<string>(); foreach (var pair in counts) parts.Add(pair.Value == 1 ? pair.Key : pair.Key + " (x" + pair.Value + ")");
            return string.Join(", ", parts);
        }

        /// <summary>Called once when the player arrives in a zone (travel, not load): says what they keep standing there.</summary>
        public static void OnZoneEntered(Zone zone)
        {
            string note = ArrivalNote(zone);
            if (note != null) MessageLog.Add(note);
        }

        /// <summary>
        /// Where the player keeps things, as steps from the world-map cell they stand on: one line per zone, nearest first, at most <paramref name="maxLines"/> lines and then a
        /// count of the rest. It answers "where did I leave my camp" at the moment the player opens the map, when it is useful. Derived from the cached zones on each call; nothing is
        /// stored and nothing is shown that the player did not set down themselves. Placeholder wording pending voice review.
        /// </summary>
        public static List<string> MapNotes(OverworldZoneManager manager, int fromX, int fromY, int maxLines = 4)
        {
            var lines = new List<string>(); if (manager == null || maxLines < 1) return lines;
            var byZone = new Dictionary<string, (int dx, int dy, int z, SortedDictionary<string, int> names)>(StringComparer.Ordinal);
            var namedBy = new Dictionary<string, List<string>>(StringComparer.Ordinal); var fixturesBy = new Dictionary<string, List<Entity>>(StringComparer.Ordinal);
            foreach (var place in Enumerate(manager))
            {
                var (x, y, z) = WorldMap.FromZoneID(place.ZoneId); if (x < 0 || y < 0 || z < 0) continue;
                if (!byZone.TryGetValue(place.ZoneId, out var entry)) entry = (x - fromX, y - fromY, z, new SortedDictionary<string, int>(StringComparer.Ordinal));
                if (!fixturesBy.TryGetValue(place.ZoneId, out var all)) fixturesBy[place.ZoneId] = all = new List<Entity>();
                all.AddRange(place.Fixtures); string label = place.Name;
                if (label != "")
                {
                    if (!namedBy.TryGetValue(place.ZoneId, out var list)) namedBy[place.ZoneId] = list = new List<string>();
                    list.Add(label + " (" + Things(place.Fixtures) + ")");
                }
                else foreach (var fixture in place.Fixtures) { string name = fixture.GetDisplayName(); entry.names[name] = entry.names.TryGetValue(name, out int n) ? n + 1 : 1; }
                byZone[place.ZoneId] = entry;
            }
            if (byZone.Count == 0) return lines;
            var order = new List<string>(byZone.Keys);
            order.Sort((a, b) =>
            {
                int da = Math.Max(Math.Abs(byZone[a].dx), Math.Abs(byZone[a].dy)), db = Math.Max(Math.Abs(byZone[b].dx), Math.Abs(byZone[b].dy));
                return da != db ? da.CompareTo(db) : string.CompareOrdinal(a, b);
            });
            for (int i = 0; i < order.Count && i < maxLines; i++)
            {
                var entry = byZone[order[i]]; var things = new List<string>();
                if (namedBy.TryGetValue(order[i], out var camps)) things.AddRange(camps);
                foreach (var pair in entry.names) things.Add(pair.Value == 1 ? pair.Key : pair.Key + " (x" + pair.Value + ")");
                lines.Add("You keep " + string.Join(", ", things) + ": " + Offset(entry.dx, entry.dy) + (entry.z != 0 ? ", below ground." : ".")
                    + Status(fixturesBy[order[i]]) + Hunted(order[i]));
            }
            int rest = order.Count - maxLines;
            if (rest > 0) lines.Add("You keep things in " + rest + " more " + (rest == 1 ? "place." : "places."));
            return lines;
        }

        /// <summary>
        /// Whether what you keep standing is standing in sari country, said on the world
        /// map, where you are deciding whether to walk back to it. Found in play on
        /// 2026-12-12: a trap at the cascade basin went on fishing for two days while the
        /// pair that had been placed on my first visit settled onto the water beside it,
        /// and I learned that by arriving. Knowing before you travel is the difference
        /// between a choice and an ambush.
        /// </summary>
        static string Hunted(string zoneId)
            => UrquPressure.IsActiveAt(zoneId) ? " Sari country." : "";

        static string Offset(int dx, int dy)
        {
            if (dx == 0 && dy == 0) return "this place";
            var parts = new List<string>();
            if (dx != 0) parts.Add(Math.Abs(dx) + (dx > 0 ? " east" : " west"));
            if (dy != 0) parts.Add(Math.Abs(dy) + (dy > 0 ? " south" : " north"));
            return string.Join(", ", parts) + " of here";
        }

        /// <summary>Called when the player opens the world map from the surface cell (wx, wy): says where they keep things, as steps from where they now stand.</summary>
        public static void OnMapOpened(OverworldZoneManager manager, int wx, int wy)
        { foreach (var line in MapNotes(manager, wx, wy)) MessageLog.Add(line); }

        /// <summary>A one-line summary of the derived list, for a log line or a journal-style surface. Empty when the player keeps nothing standing.</summary>
        public static string Summarize(IReadOnlyList<HeldPlace> places)
        {
            if (places == null || places.Count == 0) return "";
            int things = 0; foreach (var p in places) things += p.Count;
            return "You keep " + things + (things == 1 ? " thing" : " things") + " standing in " + places.Count + (places.Count == 1 ? " place." : " places.");
        }
    }
}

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
            if (part.Kind == CampKinds.Bedroll)
                return fixture.GetPart<BedPart>() is BedPart bed
                    ? (bed.Occupied ? "In use." : "Your bedroll. Stand on it to sleep.")
                    : (standing ? "Rolled up. Pick it up first." : "Rolled up. Set it down to sleep.");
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
                if (Detail(e, showEmpty: false) is string detail) parts.Add(detail);
            return parts.Count == 0 ? "" : " As you left it: " + string.Join(", ", parts) + ".";
        }

        static string Detail(Entity e, bool showEmpty)
        {
            string kind = e.GetPart<PackableFixturePart>()?.Kind;
            if (kind == CampKinds.Hearth && e.GetPart<FuelPart>() is FuelPart fuel && e.GetPart<ThermalPart>() is ThermalPart heat)
            {
                bool lit = heat.Temperature >= CookingService.MinimumFiniteCookingTemperature && fuel.FuelMass > 0;
                int amount = (int)Math.Floor(fuel.FuelMass);
                if (lit) return "hearth lit, " + amount + " fuel";
                if (amount > 0) return "hearth cold, " + amount + " fuel";
            }
            // Project the existing catch without collecting it or advancing an unloaded zone.
            else if (kind is CampKinds.FishTrap or CampKinds.WovenFishTrap && e.GetPart<FishTrapPart>() is FishTrapPart trap)
            {
                int fish = trap.HeldNow(e.SpatialZone, WorldClock.CurrentTick);
                if (fish > 0) return "fish trap holds " + fish + " by now";
            }
            else if (kind == CampKinds.Tray && e.GetPart<SettlingTrayPart>() is SettlingTrayPart tray)
            {
                int caught = tray.HeldNow(e.SpatialZone, WorldClock.CurrentTick);
                if (caught > 0) return "settling tray holds " + caught + " by now";
            }
            else if (kind is CampKinds.Box or CampKinds.Chest && e.GetPart<ContainerPart>() is ContainerPart box)
            {
                long things = 0;
                foreach (var item in box.Contents) things += item.GetPart<StackerPart>()?.StackCount ?? 1;
                string vessel = kind == CampKinds.Chest ? "chest" : "box";
                if (things > 0) return vessel + " holds " + things;
                if (showEmpty) return "empty " + vessel;
            }
            return null;
        }

        /// <summary>
        /// What the player keeps standing in this zone, as one plain line for the moment they arrive ("You keep here: camp box, camp hearth (x2)."), or null when nothing is.
        /// Derived from the live zone each time; nothing is stored.
        /// </summary>
        public static string ArrivalNote(Zone zone)
        {
            if (zone == null) return null;
            var sites = ClustersIn(zone.ZoneID, zone);
            if (sites.Count == 0) return null;
            var report = Report(sites);
            return "You keep here: " + report.things + "." + report.status;
        }

        // A single camp can use a short list and a single status line. For several camps
        // a separate list of quantities is ambiguous, especially if one box is empty.
        static (string things, string status) Report(List<HeldPlace> sites)
        {
            if (sites.Count == 1)
            {
                var only = sites[0];
                // Labels distinguish otherwise identical boxes or hearths in a single room, too.
                bool inline = only.Fixtures.Count > 1 && only.Fixtures.Exists(e => !string.IsNullOrEmpty(StorageLabels.MarkText(e)));
                var things = Things(only.Fixtures, inline);
                return (only.Name == "" ? things : only.Name + " (" + things + ")", inline ? "" : Status(only.Fixtures));
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            var repeated = new HashSet<string>(StringComparer.Ordinal);
            foreach (var site in sites)
                if (!names.Add(site.Name)) repeated.Add(site.Name);
            if (names.Count == 1 && names.Contains(""))
            {
                var fixtures = new List<Entity>();
                foreach (var site in sites) fixtures.AddRange(site.Fixtures);
                if (Status(fixtures) == "") return (Things(fixtures), "");
            }

            var groups = new List<string>();
            foreach (var site in sites)
            {
                string label = site.Name;
                if (label == "" || repeated.Contains(label))
                    label = $"{(label == "" ? "Camp" : label)} ({site.X},{site.Y})";
                groups.Add(label + " (" + Things(site.Fixtures, inline: true) + ")");
            }
            return (string.Join(", ", groups), "");
        }

        static string Things(IEnumerable<Entity> fixtures, bool inline = false)
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var e in fixtures)
            {
                string name = inline ? Detail(e, showEmpty: true) ?? e.GetDisplayName() : e.GetDisplayName();
                name = StorageLabels.WithMark(e, name);
                counts[name] = counts.TryGetValue(name, out int n) ? n + 1 : 1;
            }
            var parts = new List<string>();
            foreach (var pair in counts)
                parts.Add(pair.Value == 1 ? pair.Key : pair.Key + " (x" + pair.Value + ")");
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
            var byZone = new Dictionary<string, (int dx, int dy, int z, List<HeldPlace> sites)>(StringComparer.Ordinal);
            foreach (var place in Enumerate(manager))
            {
                var (x, y, z) = WorldMap.FromZoneID(place.ZoneId);
                if (x < 0 || y < 0 || z < 0) continue;
                if (!byZone.TryGetValue(place.ZoneId, out var entry))
                    byZone[place.ZoneId] = entry = (x - fromX, y - fromY, z, new List<HeldPlace>());
                entry.sites.Add(place);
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
                var entry = byZone[order[i]];
                var report = Report(entry.sites);
                lines.Add("You keep " + report.things + ": " + Offset(entry.dx, entry.dy) + (entry.z != 0 ? ", below ground." : ".")
                    + report.status + Hunted(order[i]));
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

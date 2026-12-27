using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Concerns
{
    /// <summary>
    /// C3a: what concerns place in the world when the player arrives. A Read approach's
    /// document stands in its place while working, or beforehand for a public copy. It appears on
    /// the player's arrival (never by regenerating a cached zone), once, with a stable id
    /// (<see cref="DocumentEntityId"/>), so re-entry, save and load keep the one copy.
    /// Called from the zone transition beside WorldTravellers.OnZoneEntered.
    /// A Confront approach's site is fixed when the concern is undertaken and its foes are
    /// placed on the player's first real arrival there, away from where they came in.
    /// Diag: concern/DocumentPlaced, DocumentNotPlaced, SiteResolved, SiteNotResolved, FoesPlaced.
    /// </summary>
    public static class ConcernWorld
    {
        public static string DocumentEntityId(string concernId, string approachId) => "concern:" + concernId + ":" + approachId;
        // A physical annotation belongs to one placed original, never every
        // reading copy in the catalog. Looking must not create a settlement.
        public static string Amendment(Entity page)
        {
            if (page?.ID?.StartsWith("concern:", StringComparison.Ordinal) != true
                || page.SpatialZone is not Zone zone || page.GetPart<ReadableDocumentPart>() is not { } readable
                || zone.GetEntityCell(page) == null) return null;
            var parts = page.ID.Split(':');
            if (parts.Length != 3 || ConcernRegistry.Get(parts[1]) is not { } concern) return null;
            var read = concern.Approaches.Find(a => a.Id == parts[2])?.Read;
            if (read == null || read.Document != readable.DocumentId
                || ReadableDocumentCatalog.Get(read.Document)?.Blueprint != page.BlueprintName
                || PlaceSites.ZoneIdOf(read.Place) != zone.ZoneID) return null;
            bool Holds(string condition) => !string.IsNullOrEmpty(condition)
                && SettlementManager.Current?.HasExistingCondition(PlaceSites.ZoneIdOf(concern.Place), condition) == true;
            if (read.Amendments != null)
                foreach (var entry in read.Amendments)
                    if (Holds(entry?.Condition)) return entry.Text;
            return Holds(read.AmendmentCondition) ? read.Amendment : null;
        }

        /// <summary>Set on every foe a Confront approach places: "concern|approach".</summary>
        public const string FoeProperty = "ConcernFoe";
        static string SiteFact(string concernId, string approachId) => ConcernRegistry.QuestPrefix + concernId + "." + approachId + ".site";
        static string PlacedFact(string concernId, string approachId) => ConcernRegistry.QuestPrefix + concernId + "." + approachId + ".placed";

        // An existing band must honor the same settlement as one the player
        // never encountered. Use the persisted payment and native foe tag,
        // never a display name, proximity to Wellmeet, or faction alone.
        const string Guest = "wellmeet.guest";
        const string Kin = "stand";
        static readonly string KinSlain = ConcernRegistry.SlainFact(Guest, Kin);
        static readonly string KinPlaced = PlacedFact(Guest, Kin);
        static bool PricePaid => NarrativeStatePart.Current?.GetFact("concern.wellmeet.guest.price.done") == 1;
        static bool IsKin(Entity person)
            => person?.BlueprintName == "DesertBandit" && person.GetProperty(FoeProperty) == Guest + "|" + Kin
                && person.GetPart<AddFactWhenSlain>()?.Fact == KinSlain
                && NarrativeStatePart.Current?.GetFact(KinPlaced) == 1;

        // Settle the pursuit, not the player's other feuds. A separate personal
        // grievance still counts, as does a fresh attack after the payment.
        internal static bool BloodPriceTruce(Entity a, Entity b)
        {
            var player = StoryletPart.LocalPlayer;
            if (player == null || (a != player && b != player)) return false;
            var other = a == player ? b : a;
            return IsKin(other) && PricePaid && player.SpatialZone != null && player.SpatialZone == other.SpatialZone
                && other.GetPart<BrainPart>()?.IsPersonallyHostileTo(player) != true
                && player.GetPart<BrainPart>()?.IsPersonallyHostileTo(other) != true;
        }

        internal static string KinNotice(Entity viewer, Entity person, Zone zone, Cell cell)
        {
            if (viewer == null || viewer != StoryletPart.LocalPlayer || viewer.SpatialZone != zone || !IsKin(person)
                || !WorldResourceActions.DisclosedGroundOccupant(person, zone, cell)) return null;
            if (PricePaid)
                return BloodPriceTruce(viewer, person) ? "Her debt is paid. The kin have no quarrel with you."
                    : "Her debt is paid. They still have a quarrel with you.";
            var job = ConcernRegistry.Get(Guest);
            if (job == null || ConcernConversation.StateOf(job, null, viewer) != ConcernConversation.State.Working
                || ConcernConversation.CommittedWork(job) != null) return null;
            return "The tent-right host in Wellmeet takes the blood-price.";
        }

        /// <summary>The zone a Confront approach's foes wait in, once the concern has been
        /// undertaken; null before. Stored as a fact (x*100+y+1), so it survives save/load.</summary>
        public static string SiteOf(string concernId, string approachId)
        {
            int v = NarrativeStatePart.Current?.GetFact(SiteFact(concernId, approachId)) ?? 0;
            return v <= 0 ? null : WorldMap.ToZoneID((v - 1) / 100, (v - 1) % 100, 0);
        }

        /// <summary>Called when a concern is undertaken: fix each Confront site. The authored
        /// offset from the place, or if a place or point of interest stands there, the first
        /// open zone in the rings around it. Never re-resolved.</summary>
        public static void ResolveSites(ConcernData c, Zone context)
        {
            var ns = NarrativeStatePart.Current;
            if (c == null || ns == null) return;
            WorldMapAuthoring.Place? home = null;
            foreach (var p in WorldMapAuthoring.Places) if (p.Name == c.Place) home = p;
            if (!home.HasValue) return;
            var map = context != null ? WorldLocationContext.For(context)?.WorldMap : null;
            foreach (var a in c.Approaches)
            {
                if (!a.HasConfront || SiteOf(c.Id, a.Id) != null || !a.Confront.TryOffset(out int dx, out int dy)) continue;
                int tx = home.Value.X + dx, ty = home.Value.Y + dy;
                if (!FindOpenZone(tx, ty, map, out int sx, out int sy)) { Record("SiteNotResolved", c, a, tx + "," + ty); continue; }
                ns.SetFact(SiteFact(c.Id, a.Id), sx * 100 + sy + 1);
                Record("SiteResolved", c, a, WorldMap.ToZoneID(sx, sy, 0));
            }
        }

        static bool FindOpenZone(int tx, int ty, WorldMap map, out int x, out int y)
        {
            for (int r = 0; r <= 3; r++)
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    x = tx + dx; y = ty + dy;
                    if (!WorldMapAuthoring.InBounds(x, y) || IsPlace(x, y) || map?.GetPOI(x, y) != null) continue;
                    return true;
                }
            x = y = -1; return false;
        }

        static bool IsPlace(int x, int y)
        {
            foreach (var p in WorldMapAuthoring.Places) if (p.X == x && p.Y == y) return true;
            return false;
        }

        /// <summary>Returns how many things were placed. <paramref name="arriving"/> is true only
        /// for a real zone transition (the caller registers new creatures with the scheduler
        /// afterwards); foes are placed only then. Documents are placed either way.</summary>
        public static int OnZoneEntered(Entity player, Zone zone, bool arriving = true)
        {
            int foes = arriving ? PlaceFoes(player, zone) + PlaceGuests(player, zone) : 0;
            // C4: what the place's conditions keep there (stock, new residents).
            int kept = PlaceConsequences.OnZoneEntered(player, zone, arriving);
            return foes + kept + PlaceDocuments(player, zone);
        }

        static int PlaceFoes(Entity player, Zone zone)
        {
            if (player == null || zone == null || StoryletPart.Current == null || NarrativeStatePart.Current == null) return 0;
            var factory = ConversationActions.Factory;
            var arrival = zone.GetEntityCell(player);
            if (arrival == null) return 0;
            bool[,] reachable = null;
            int placed = 0;
            foreach (var c in ConcernRegistry.All)
            {
                if (ConcernConversation.StateOf(c, null, player) != ConcernConversation.State.Working) continue;
                foreach (var a in c.Approaches)
                {
                    if (!a.HasConfront || SiteOf(c.Id, a.Id) != zone.ZoneID) continue;
                    if (c.Id == Guest && a.Id == Kin && PricePaid) continue;
                    if (NarrativeStatePart.Current.GetFact(PlacedFact(c.Id, a.Id)) > 0) continue;
                    reachable ??= ConnectivityBuilder.FloodFill(zone, arrival.X, arrival.Y);
                    int here = 0, missed = 0;
                    int groupX = Zone.Width - 1 - arrival.X, groupY = Zone.Height - 1 - arrival.Y;
                    string key = ConcernItems.CargoKey(c.Id, a.Id);
                    foreach (var f in a.Confront.Foes)
                        for (int i = 0; i < f.Count; i++)
                        {
                            var foe = factory?.CreateEntity(f.Blueprint);
                            if (foe == null || !FindFoeCell(zone, arrival, reachable, groupX, groupY, out int x, out int y)) { missed++; continue; }
                            foe.Properties[FoeProperty] = key;
                            if (!string.IsNullOrWhiteSpace(f.Name) && foe.GetPart<RenderPart>() is RenderPart render) render.DisplayName = f.Name;
                            foe.AddPart(new AddFactWhenSlain { Fact = ConcernRegistry.SlainFact(c.Id, a.Id), Amount = 1 });
                            if (!zone.AddEntity(foe, x, y)) { missed++; continue; }
                            if (here == 0) { groupX = x; groupY = y; }
                            here++;
                        }
                    // A foe that could not be placed counts as gone, so the approach can never lock.
                    if (missed > 0) NarrativeStatePart.Current.AddFact(ConcernRegistry.SlainFact(c.Id, a.Id), missed);
                    NarrativeStatePart.Current.SetFact(PlacedFact(c.Id, a.Id), 1);
                    placed += here;
                    Record("FoesPlaced", c, a, here + " placed, " + missed + " missed");
                }
            }
            return placed;
        }

        // Atlas arrivals can land in the middle, where reflecting the arrival cell puts
        // enemies beside the traveler. Allow an approach even when the reflection is close.
        static bool FindFoeCell(Zone zone, Cell arrival, bool[,] reachable, int groupX, int groupY, out int x, out int y)
        {
            const int approachDistance = 9;
            int bestSeparation = int.MinValue, bestOffset = int.MaxValue;
            x = y = -1;
            for (int cy = 2; cy < Zone.Height - 2; cy++)
                for (int cx = 2; cx < Zone.Width - 2; cx++)
                {
                    // A trapped arrival can have no connected open ground. A legal site
                    // beyond the blockage is preferable to awarding credit for a missing foe.
                    int separation = reachable[cx, cy]
                        ? Math.Min(approachDistance, Math.Max(Math.Abs(cx - arrival.X), Math.Abs(cy - arrival.Y)))
                        : -1;
                    int offset = Math.Abs(cx - groupX) + Math.Abs(cy - groupY);
                    if (separation < bestSeparation || (separation == bestSeparation && offset >= bestOffset)) continue;
                    if (!Open(zone, cx, cy)) continue;
                    bestSeparation = separation;
                    bestOffset = offset;
                    x = cx;
                    y = cy;
                }
            return x >= 0;
        }

        /// <summary>The property naming a placed guest's concern and approach ("id|approach").</summary>
        public const string GuestProperty = "ConcernGuest";

        /// <summary>Invite just the guest of the job taken here, without replaying arrival encounters.</summary>
        internal static void InviteGuest(Entity player, Entity giver, ConcernData concern)
        {
            var zone = player?.SpatialZone;
            if (zone == null || concern == null || giver?.SpatialZone != zone) return;
            PlaceGuests(player, zone, concern.Id, zone.GetEntityCell(giver), TurnManager.Active);
        }

        /// <summary>Older saves can hold accepted work with no guest placed yet. Never replace a lost guest.</summary>
        public static int RestoreWaitingGuests(Entity player, Zone zone, TurnManager turns)
        {
            if (zone == null || player?.SpatialZone != zone) return 0;
            return PlaceGuests(player, zone, near: zone.GetEntityCell(player), turns: turns);
        }

        static int PlaceGuests(Entity player, Zone zone, string accepted = null, Cell near = null, TurnManager turns = null)
        {
            if (player == null || zone == null || StoryletPart.Current == null || NarrativeStatePart.Current == null) return 0;
            string place = PlaceAt(zone.ZoneID);
            if (place == null) return 0;
            var factory = ConversationActions.Factory;
            int placed = 0;
            foreach (var c in ConcernRegistry.All)
            {
                if (c.Place != place || (accepted != null && c.Id != accepted)) continue;
                if (!c.Approaches.Exists(a => a.HasHost) || ConcernConversation.StateOf(c, null, player) != ConcernConversation.State.Working) continue;
                foreach (var a in c.Approaches)
                {
                    if (!a.HasHost || NarrativeStatePart.Current.GetFact(PlacedFact(c.Id, a.Id)) > 0) continue;
                    var guest = factory?.CreateEntity(a.Host.Blueprint);
                    int x, y;
                    if (guest == null || ((near == null || !FindCellNear(zone, near.X, near.Y, out x, out y))
                        && !FindCell(zone, out x, out y)))
                    {
                        Record("GuestNotPlaced", c, a, guest == null ? "missing_blueprint_or_factory" : "no_free_cell");
                        continue;
                    }
                    guest.ID = "concernguest:" + c.Id + ":" + a.Id;
                    guest.Properties[GuestProperty] = c.Id + "|" + a.Id;
                    if (guest.GetPart<RenderPart>() is RenderPart render) render.DisplayName = a.Host.Name;
                    guest.RemovePart(guest.GetPart<TraderPart>());
                    if (!zone.AddEntity(guest, x, y)) { Record("GuestNotPlaced", c, a, "add_refused"); continue; }
                    NarrativeStatePart.Current.SetFact(PlacedFact(c.Id, a.Id), 1);
                    // Ordinary travel registers all actors together. A guest joining an
                    // already active zone needs a turn and a working brain right away.
                    if (guest.GetPart<BrainPart>() is BrainPart brain)
                    {
                        brain.CurrentZone = zone;
                        brain.Rng = new System.Random();
                    }
                    if (turns?.IsRegistered(player) == true) turns.AddEntity(guest);
                    placed++;
                    Record("GuestPlaced", c, a, x + "," + y);
                }
            }
            return placed;
        }

        /// <summary>W3: the sworn player named a concern's guest (Hospitality_ExtendCloth).</summary>
        public static bool OnGuestHosted(Entity guest)
        {
            string tag = guest?.GetProperty(GuestProperty);
            int bar = tag?.IndexOf('|') ?? -1;
            if (bar <= 0 || NarrativeStatePart.Current == null) return false;
            var c = ConcernRegistry.Get(tag.Substring(0, bar));
            string approach = tag.Substring(bar + 1);
            if (c == null) return false;
            foreach (var a in c.Approaches)
                if (a.Id == approach && a.HasHost)
                {
                    NarrativeStatePart.Current.SetFact(ConcernRegistry.HostedFact(c.Id, a.Id), 1);
                    Record("GuestHosted", c, a, guest.ID);
                    return true;
                }
            return false;
        }

        internal static bool HasRead(ConcernReadData read) =>
            !string.IsNullOrEmpty(read?.Document)
            && (NarrativeStatePart.Current?.GetFact(ReadableDocumentPart.ReadFact(read.Document)) ?? 0) > 0;

        internal static IReadOnlyList<string> ReadingNotes(Entity player)
        {
            var notes = new List<string>();
            if (player == null || player != StoryletPart.LocalPlayer || StoryletPart.Current == null) return notes;
            foreach (var c in ConcernRegistry.All)
                foreach (var a in c.Approaches)
                    if (!string.IsNullOrWhiteSpace(a.Read?.FieldNote) && HasRead(a.Read))
                        notes.Add(a.Read.FieldNote);
            return notes;
        }

        static int PlaceDocuments(Entity player, Zone zone)
        {
            if (player == null || zone == null || StoryletPart.Current == null) return 0;
            // W3: a Read may name a place or a surface zone (a named site that is not a place).
            string place = PlaceAt(zone.ZoneID);
            var factory = ConversationActions.Factory;
            HashSet<(int x, int y)> roadCells = null;
            int placed = 0;
            foreach (var c in ConcernRegistry.All)
            {
                foreach (var a in c.Approaches)
                {
                    if (!a.HasRead || (a.Read.Place != place && a.Read.Place != zone.ZoneID)) continue;
                    // A chained public ledger belongs to the town. Recreate it on
                    // regenerated maps too, so the reader can revisit an amendment.
                    if (!a.Read.OnDisplay && (ConcernConversation.StateOf(c, null, player) != ConcernConversation.State.Working
                        || HasRead(a.Read))) continue;
                    string id = DocumentEntityId(c.Id, a.Id);
                    if (Contains(zone, id)) continue;
                    var doc = ReadableDocumentCatalog.Get(a.Read.Document);
                    var entity = doc != null ? factory?.CreateEntity(doc.Blueprint) : null;
                    if (entity == null) { Record("DocumentNotPlaced", c, a, "missing_document_or_factory"); continue; }
                    // These posts can appear long after the first shipment. A solid
                    // notice in the aisle could stop every subsequent collection.
                    var avoid = entity.GetPart<PhysicsPart>()?.Solid == true
                        ? (roadCells ??= PublishedWalks(zone)) : null;
                    if (!FindCell(zone, out int x, out int y, avoid)) { Record("DocumentNotPlaced", c, a, "no_free_cell"); continue; }
                    entity.ID = id;
                    if (!zone.AddEntity(entity, x, y)) { Record("DocumentNotPlaced", c, a, "add_refused"); continue; }
                    placed++;
                    Record("DocumentPlaced", c, a, x + "," + y);
                }
            }
            return placed;
        }

        static string PlaceAt(string zoneId)
        {
            foreach (var p in WorldMapAuthoring.Places)
                if (WorldMap.ToZoneID(p.X, p.Y, 0) == zoneId) return p.Name;
            return null;
        }

        static bool Contains(Zone zone, string id)
        {
            foreach (var e in zone.GetReadOnlyEntities()) if (e.ID == id) return true;
            return false;
        }

        static HashSet<(int x, int y)> PublishedWalks(Zone zone)
        {
            var cells = new HashSet<(int, int)>();
            if (TurnManager.World?.GetPart<EstablishedRoadPart>() is not { } roads
                || WorldLocationContext.For(zone) is not { } map
                || !map.CachedZones.TryGetValue(zone.ZoneID, out var current) || current != zone) return cells;
            foreach (var road in roads.Published)
            {
                if (road.WorldSeed != map.WorldSeed || !road.ZoneIDs.Contains(zone.ZoneID)) continue;
                foreach (var p in road.Outward.Concat(road.Home))
                    if (p.ZoneID == zone.ZoneID && p.Level == WalkLevel.Ground) cells.Add((p.X, p.Y));
            }
            return cells;
        }

        // Rings outward from the middle of the zone: the first open, unreserved ground.
        static bool FindCell(Zone zone, out int x, out int y, HashSet<(int, int)> avoid = null)
            => FindCellNear(zone, Zone.Width / 2, Zone.Height / 2, out x, out y, avoid);

        static bool FindCellNear(Zone zone, int cx, int cy, out int x, out int y, HashSet<(int, int)> avoid = null)
        {
            for (int r = 0; r <= Math.Max(Zone.Width, Zone.Height) / 2; r++)
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    x = cx + dx; y = cy + dy;
                    if (Open(zone, x, y) && avoid?.Contains((x, y)) != true) return true;
                }
            x = y = -1; return false;
        }

        static bool Open(Zone zone, int x, int y)
        {
            if (x < 2 || y < 2 || x >= Zone.Width - 2 || y >= Zone.Height - 2 || zone.GenReservedCells.Contains((x, y))) return false;
            var cell = zone.GetCell(x, y);
            if (cell == null || cell.BlocksMovement() || zone.TileState.Has(x, y)) return false;
            foreach (var item in cell.Occupants)
                if (!item.HasTag("Terrain") || item.HasPart<StairsDownPart>() || item.HasPart<StairsUpPart>() || item.HasPart<LiquidPoolPart>()) return false;
            return true;
        }

        static void Record(string kind, ConcernData c, ConcernApproachData a, string detail)
        {
            if (!Diag.IsChannelEnabled("concern")) return;
            Diag.Record(category: "concern", kind: kind, payload: new { concern = c.Id, approach = a.Id, document = a.HasRead ? a.Read.Document : null, detail });
        }
    }
}

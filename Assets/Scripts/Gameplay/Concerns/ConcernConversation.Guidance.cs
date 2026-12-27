using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Concerns
{
    public static partial class ConcernConversation
    {
        // An actual job can be discovered from either end. Do not add
        // directions to a missing issuer, a copy of a site or an old save's
        // borrowed house role. The public notice never identifies a solution.
        internal static string WorkAtSite(PlaceSiteData site, Entity body, Entity reader)
        {
            var zone = body?.SpatialZone;
            if (zone == null || reader?.SpatialZone != zone || reader != StoryletPart.LocalPlayer
                || StoryletPart.Current == null || zone.GetEntityCell(body) is not { IsVisible: true, Explored: true }
                || PlaceConsequences.InstalledSite(zone, site.Place, site.Id) != body) return null;
            foreach (var c in ConcernRegistry.All)
            {
                if (c.Place != site.Place || !c.Approaches.Any(a => a.HasRestore && a.Restore.Site == site.Id)) continue;
                foreach (var person in zone.GetReadOnlyEntities())
                {
                    if (person.BlueprintName != c.Owner || person.GetStatValue("Hitpoints") <= 0
                        || CombatSystem.IsDeathHandled(person) || !OwnedBy(c, person, site.Place)) continue;
                    var state = StateOf(c, person, reader);
                    if (state == State.Offerable)
                    {
                        if (FactionManager.IsHostile(person, reader) && !person.HasTag("SpeaksToHostiles")) continue;
                        string bearing = WorldResourceActions.DisclosedGroundOccupant(person, zone, zone.GetEntityCell(person))
                            ? PlaceDemandPart.Bearing(zone, reader, person) : "";
                        return c.Title + " · Ask the " + JobRole(c) + (bearing == "" ? "" : " (" + bearing + ")") + ".";
                    }
                    if (state == State.Working && site.HasPatch && CommittedWork(c) == null)
                        return c.Title + " · A patch won't settle it.";
                }
            }
            return null;
        }

        // Only explain an existing obligation to the local player. Refusal
        // must not disclose work the player has never accepted.
        internal static string RefusedReport(Entity speaker, Entity listener)
        {
            if (StoryletPart.Current is not { } journal || listener == null || listener != StoryletPart.LocalPlayer
                || speaker?.SpatialZone == null || speaker.SpatialZone != listener.SpatialZone
                || PlaceOf(speaker) is not string place) return "";
            foreach (var c in ConcernRegistry.All)
                if (journal.IsQuestActive(ConcernRegistry.QuestIdFor(c.Id)) && OwnedBy(c, speaker, place))
                    return " " + c.Title + " stays open. They won't take a report while hostile.";
            return "";
        }

        internal static string InSight(ConcernData concern, ClosureEntry entry, Entity reader)
        {
            var zone = reader?.SpatialZone;
            if (zone == null || entry == null || !entry.IsOpen || entry.Where != zone.ZoneID
                || string.IsNullOrEmpty(entry.GiverId) || StoryletPart.Current?.GetClosure(ConcernRegistry.QuestIdFor(concern.Id)) != entry
                || WorldLocationContext.For(zone) is not { } manager
                || !manager.CachedZones.TryGetValue(zone.ZoneID, out var live) || live != zone) return "";
            var person = RegionalSituations.FindOwner(zone, entry.GiverId);
            if (person == null || !OwnedBy(concern, person, PlaceOf(person))) return "";
            string bearing = RegionalGuidance.VisibleBearing(reader, person);
            return bearing.Length == 0 ? "" : $" · in sight, {bearing}";
        }

        static string JobRole(ConcernData c) => c.Owner == "SaltMaster" ? "salt-master" : OwnerName(c);

        internal static string PatchResult(string zoneId, string siteId)
        {
            var journal = StoryletPart.Current;
            if (journal == null) return null;
            foreach (var c in ConcernRegistry.All)
            {
                if (!journal.IsQuestActive(ConcernRegistry.QuestIdFor(c.Id)) || PlaceSites.ZoneIdOf(c.Place) != zoneId
                    || StateOf(c, null, null) != State.Working || CommittedWork(c) != null
                    || !c.Approaches.Any(a => a.HasRestore && a.Restore.Site == siteId)) continue;
                return c.Title + " stays open. A patch buys time but doesn't count as a lasting repair.";
            }
            return null;
        }

        // Match the default restore rule used when compiling the job. A paid
        // contract is separate work. Looking never initializes a site.
        static PlaceSiteData AlreadyRepaired(ConcernData concern)
        {
            if (SettlementManager.Current is not { } manager) return null;
            foreach (var a in concern.Approaches)
            {
                if (!a.HasRestore || a.Triggers?.Count > 0) continue;
                if (manager.TryGetExistingSite(PlaceSites.ZoneIdOf(concern.Place), a.Restore.Site, out var site)
                    && site.Stage >= RepairStage.StableRepair && site.ResolvedByMethod != RepairMethodId.Contracted)
                    return PlaceSiteCatalog.Get(concern.Place, a.Restore.Site);
            }
            return null;
        }

        // A speaker's trade knowledge is local. Never load a destination
        // or peek at a seller's live inventory to answer this question.
        static string PartsAdvice(ConcernData concern, Entity speaker, Entity listener)
        {
            var approach = concern.Approaches.Find(a => a.HasRestore && !string.IsNullOrWhiteSpace(a.Restore.PartsAdvice));
            if (approach == null || listener == null || listener != StoryletPart.LocalPlayer
                || speaker?.SpatialZone == null || speaker.SpatialZone != listener.SpatialZone
                || !OwnedBy(concern, speaker, PlaceOf(speaker))
                || StateOf(concern, speaker, listener) is not (State.Working or State.Offerable)
                || CommittedWork(concern) != null || AlreadyRepaired(concern) != null
                || PlaceSiteCatalog.Get(concern.Place, approach.Restore.Site) is not { } site)
                return null;
            string missing = PlaceSiteRepairs.Missing(site.Lasting, listener);
            return string.IsNullOrEmpty(missing) ? null : missing + "\n\n" + approach.Restore.PartsAdvice;
        }

        static bool AddPartsQuestion(NodeData node, ConcernData concern, Entity speaker, Entity listener)
        {
            if (PartsAdvice(concern, speaker, listener) == null) return false;
            node.Choices.Add(Open("[Where would you look for repair parts?]", "parts|" + concern.Id));
            return true;
        }

        static NodeData PartsAnswer(ConcernData concern, Entity speaker, Entity listener)
        {
            if (PartsAdvice(concern, speaker, listener) is not string advice) return null;
            var node = Node("parts|" + concern.Id, advice);
            bool active = StateOf(concern, speaker, listener) == State.Working;
            node.Choices.Add(Open(active ? "[Back to the job.]" : "[Back to the offer.]",
                (active ? "status|" : "pitch|") + concern.Id));
            node.Choices.Add(Back());
            return node;
        }

        static string RepairTerms(PlaceSiteData site) =>
            " (" + PlaceSiteRepairs.NeedsPlain(site.Lasting) + ")"
            + (site.HasPatch ? ". A patch buys time but leaves the job open." : "");

        // Supply only the bearing between places already identified in a
        // commitment. No search for a document or a resident on a hidden map.
        internal static string JournalObjective(ConcernData c, string objectiveId, string original)
        {
            var a = c.Approaches.Find(x => x.Id == objectiveId);
            if (a == null) return original;
            if (a.HasRestore && PlaceSiteCatalog.Get(c.Place, a.Restore.Site) is { } site)
                return original + RepairTerms(site);
            if (AfterReading(a) is string known) return known;
            if (a.HasRead && ConcernWorld.HasRead(a.Read) && !(a.Triggers?.Count > 0))
                return "Read. Your journal will update after your next turn.";
            var destination = a.HasRead ? a.Read.Place : a.HasCarry ? a.Carry.Place : null;
            if (string.IsNullOrWhiteSpace(destination) || c.Place == destination || string.IsNullOrEmpty(original)
                || original.IndexOf(destination, StringComparison.OrdinalIgnoreCase) < 0
                || PlaceSites.ZoneIdOf(c.Place) is not string origin || PlaceSites.ZoneIdOf(destination) is not string goal)
                return original;
            var from = WorldMap.FromZoneID(origin);
            var to = WorldMap.FromZoneID(goal);
            int afterTown = original.IndexOf(destination, StringComparison.OrdinalIgnoreCase) + destination.Length;
            // Keep a possessive and the office it identifies together (Sill's farmer).
            if (original.IndexOf("'s ", afterTown, StringComparison.Ordinal) == afterTown
                || original.IndexOf("’s ", afterTown, StringComparison.Ordinal) == afterTown)
                afterTown = original.TrimEnd('.').Length;
            return original.Insert(afterTown, " (" + RegionalGuidance.MapSteps(to.x - from.x, to.y - from.y) + " of " + c.Place + ")");
        }
    }
}

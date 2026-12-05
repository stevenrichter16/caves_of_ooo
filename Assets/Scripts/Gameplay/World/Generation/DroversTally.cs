using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Write a camp's tally once, after its own waysites, population and final terrain are in place.</summary>
    internal sealed class DroversTally
    {
        internal const string Blueprint = "WaysiteNoteDrover3";
        internal const string DocumentId = "waysite-drover-3";
        internal const string Invitation = "DroversTally.Invitation.v3";
        internal const string WitnessedInvitation = "DroversTally.Invitation.v5";
        internal const string OnTheRoad = "on-the-road";
        private const int MaximumSteps = 24;
        private static readonly ConditionalWeakTable<Zone, DroversTally> pending = new ConditionalWeakTable<Zone, DroversTally>();
        private Entity tally;
        private Cell camp;
        private readonly List<(Entity owner, Cell at)> hives = new List<(Entity, Cell)>();

        internal static void RecordWaysite(Zone zone, string kind, List<Entity> created)
        {
            foreach (var owner in created)
            {
                var at = zone.GetEntityCell(owner);
                if (kind == "HedgeCamp" && owner.BlueprintName == Blueprint && at != null)
                {
                    var receipt = pending.GetOrCreateValue(zone);
                    receipt.tally = owner;
                    receipt.camp = at;
                }
                else if (kind == "BeeOrchard" && owner.BlueprintName == "Beehive" && at != null)
                    RecordHive(zone, owner, at.X, at.Y);
            }
        }

        internal static void RecordHive(Zone zone, Entity owner, int x, int y)
        {
            if (owner.BlueprintName == "Beehive")
                pending.GetOrCreateValue(zone).hives.Add((owner, zone.GetCell(x, y)));
        }

        internal static void Finish(Zone zone, EntityFactory factory, int edition)
        {
            if (!pending.TryGetValue(zone, out var receipt)) return;
            pending.Remove(zone);
            var note = receipt.tally;
            if (!SpreadActorContext.Ground(note, zone) || zone.GetEntityCell(note) != receipt.camp
                || note.GetPart<ReadableDocumentPart>()?.DocumentId != DocumentId) return;
            note.Properties[edition == WorldMap.WitnessedTallyEdition ? WitnessedInvitation : Invitation] = receipt.FindBearing(zone, factory) ?? OnTheRoad;
        }

        private string FindBearing(Zone zone, EntityFactory factory)
        {
            if (!HarvestablePart.CanCreateYield(factory, "Honeycomb") || !zone.CanPlaceFootprint(tally, camp.X, camp.Y, ignoreCreatures: true)) return null;
            int bestSteps = MaximumSteps + 1;
            Cell best = null;
            foreach (var (hive, at) in hives)
            {
                if (at == null || at == camp || zone.GetEntityCell(hive) != at || !LocalGatheringClaims.Ground(hive, zone, "Beehive")
                    || hive.GetPart<HarvestablePart>() is not { Harvested: false, YieldBlueprint: "Honeycomb", YieldMin: 1, YieldMax: 2, YieldChance: 100 } harvest
                    || harvest.GetType() != typeof(HarvestablePart)) continue;
                if (AIHelpers.ChebyshevDistance(camp.X, camp.Y, at.X, at.Y) > MaximumSteps + 1) continue;
                // Use the paper's one-cell footprint for the ordinary walk to a legal harvest stance.
                var walk = FindPath.Search(zone, camp.X, camp.Y, at.X, at.Y,
                    ignoreCreatures: true, actor: tally, contactTarget: hive);
                if (!walk.Usable || walk.Steps.Count >= bestSteps) continue;
                bestSteps = walk.Steps.Count;
                best = at;
            }
            return best == null ? null : SoundingRodPart.Bearing(best.X - camp.X, best.Y - camp.Y);
        }
    }
}

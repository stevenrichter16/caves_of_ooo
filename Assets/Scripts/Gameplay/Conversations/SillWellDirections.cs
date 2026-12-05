using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    public static class SillWellDirections
    {
        private const string Note = "SillWellDirections";
        private const string Manual = SettlementRepairDefinitions.WellMaintenanceManualBlueprint;

        internal static bool CanAsk(Entity speaker, Entity player, string topic)
        {
            var zone = SettlementRuntime.ActiveZone;
            if (zone?.ZoneID != SillCourtComposition.ZoneID || player == null || !player.HasTag("Player")
                || player != StoryletPart.LocalPlayer || ConversationManager.Speaker != speaker || ConversationManager.Listener != player
                || !WorldResourceActions.Nearby(player, speaker, zone) || !Resident(speaker, player, zone)) return false;
            var world = WorldLocationContext.For(zone);
            if (world?.ActiveZone != zone || !world.CachedZones.TryGetValue(zone.ZoneID, out var active) || active != zone
                || !SillCourtComposition.MatchesSite(world, zone.ZoneID)
                || !world.SettlementManager.TryGetExistingSite(zone.ZoneID, SettlementSiteDefinitions.MainWellSiteId, out var site)
                || site.Stage >= RepairStage.StableRepair) return false;
            string quest = ConcernRegistry.QuestIdFor("sill.well");
            var acts = StoryletPart.Current;
            if (acts?.IsQuestActive(quest) != true || acts.GetQuestState(quest)?.CurrentStageIndex != 0) return false;
            var dialogue = speaker.GetPart<ConversationPart>()?.ConversationID;
            if (dialogue == null || dialogue != ConversationManager.CurrentConversation?.ID) return false;
            string node = ConversationManager.CurrentNode?.ID;
            string giver = acts.GetClosure(quest)?.GiverId;
            return topic switch
            {
                "keeper" => node == "NeedRepair" && dialogue == "WellKeeper_1" && speaker.BlueprintName == "WellKeeper"
                    && (string.IsNullOrEmpty(giver) || giver == speaker.ID),
                "scribe" => node == "Start" && dialogue == "Scribe_1" && CivilianAidPart.FindSillScribe(zone, world) == speaker,
                _ => false
            };
        }

        private static bool Resident(Entity person, Entity player, Zone zone) =>
            person != null && person.GetProperty("SettlementId") == zone.ZoneID && person.HasTag("Creature")
            && person.HasPart<BrainPart>() && !person.HasPart<HouseDramaPart>() && FactionManager.GetFaction(person) == "Villagers"
            && WorldResourceActions.Ground(person, zone) && SecondExplorationActions.Live(person) && !FactionManager.IsHostile(person, player);

        internal static string Ask(Entity speaker, Entity player, string topic)
        {
            if (!CanAsk(speaker, player, topic)) return "directions_unavailable";
            var zone = speaker.SpatialZone;
            string text = ManualReply(speaker, player, zone);
            if (zone.GetReadOnlyEntitiesWithPart<TraderPart>().Any(e => e.BlueprintName == "Merchant" && Resident(e, player, zone)))
                text += " Try the village merchant for silver sand.";
            var world = WorldLocationContext.For(zone);
            if (SillSettlingPocket.Supported(world, zone) && zone.GetReadOnlyEntitiesWithPart<SillSettlingDepositPart>()
                .Any(e => e.BlueprintName == SillSettlingPocket.Deposit && WorldResourceActions.Ground(e, zone)
                    && e.GetPart<SillSettlingDepositPart>().WorldKey == world.Exploration.WorldKey))
                text += " The settling pocket south of the square may still hold sand. Draw off its shallow water to see.";
            string giver = StoryletPart.Current.GetClosure(ConcernRegistry.QuestIdFor("sill.well"))?.GiverId;
            bool canReturn = topic == "keeper" || zone.GetReadOnlyEntitiesWithPart<ConversationPart>().Any(e =>
                e.BlueprintName == "WellKeeper" && (string.IsNullOrEmpty(giver) || e.ID == giver)
                && e.GetPart<ConversationPart>().ConversationID == "WellKeeper_1" && Resident(e, player, zone));
            text += topic == "keeper" ? " Bring both here, or work at the well in the square."
                : " Take both to the well in the square" + (canReturn ? " or to its keeper." : ".");
            player.Properties[Note] = "In Sill, " + speaker.GetDisplayName() + " told me: “" + text + "”";
            MessageLog.Add("You keep the directions in [Q], [Tab] Field Notes.");
            ConversationManager.CurrentNode = new NodeData { ID = "SillWellDirections", Text = text,
                Choices = new List<ChoiceData> { new ChoiceData { Text = "Thank you.", Target = "Start" } } };
            return null;
        }

        private static string ManualReply(Entity speaker, Entity player, Zone zone)
        {
            if (ConversationPredicates.Evaluate("IfHaveItem", speaker, player, Manual))
                return "That's the builders' manual you have there. Keep it. The ring takes one measure of loose silver sand.";
            var elders = zone.GetReadOnlyEntitiesWithPart<ConversationPart>().Where(e => e.BlueprintName == "Elder"
                && e.GetPart<ConversationPart>().ConversationID == "Elder_Well_1" && Resident(e, player, zone)).Take(2).ToArray();
            if (elders.Length != 1) return "I couldn't tell you where to get a copy of the builders' manual now.";
            var elder = elders[0];
            if (elder.Properties.ContainsKey("ElderGaveWellManual"))
                return "The elder's copy of the builders' manual has already gone out. I don't know of another.";

            string person = elder.GetProperty("LocalPersonalName");
            string reply = "Ask " + (string.IsNullOrEmpty(person) ? "the village elder" : person + ", the village elder,")
                + " for the builders' well records.";
            var here = zone.GetEntityCell(speaker);
            var there = zone.GetEntityCell(elder);
            if (HouseDramaPart.CanWitness(speaker, elder, there))
                return reply + (here == there ? " The elder is right here." : " I can see the elder "
                    + SoundingRodPart.Bearing(there.X - here.X, there.Y - here.Y) + " of here.");
            var brain = elder.GetPart<BrainPart>();
            if (brain.Staying && brain.HasStartingCell && brain.CurrentZone == zone && brain.PartyLeader == null
                && !elder.HasEffect<RecruitedEffect>() && zone.GetCell(brain.StartingCellX, brain.StartingCellY)?.IsInterior == true)
                return reply + " I'd try the houses " + HouseWitnessDirections.VillageArea(brain.StartingCellX, brain.StartingCellY) + ".";
            return reply + " I couldn't say where in town to look today.";
        }

        public static string[] Read(Entity player) => player?.GetProperty(Note) is string note && note.Length > 0
            ? new[] { note } : Array.Empty<string>();

        internal static string DescribeCare(Entity speaker, string node, string text)
        {
            if (node != "Stable" && node != "AfterTeach" && node != "Improved") return text;
            var zone = speaker?.SpatialZone;
            if (zone?.ZoneID != SillCourtComposition.ZoneID || speaker.BlueprintName != "WellKeeper"
                || speaker.GetProperty("SettlementId") != zone.ZoneID || speaker.GetPart<ConversationPart>()?.ConversationID != "WellKeeper_1")
                return text;
            var world = WorldLocationContext.For(zone);
            const string well = SettlementSiteDefinitions.MainWellSiteId;
            if (world?.ActiveZone != zone || !SillCourtComposition.MatchesSite(world, zone.ZoneID)
                || !world.SettlementManager.TryGetExistingSite(zone.ZoneID, well, out var site) || site.Stage < RepairStage.StableRepair)
                return text;
            if (world.SettlementManager.HasExistingCondition(zone.ZoneID, SettlementManager.ContractCondition(well))
                || site.ResolvedByMethod == RepairMethodId.Contracted)
                return text + " The Concord still holds the contract. Sill pays for the upkeep.";
            return site.ResolvedByMethod == RepairMethodId.ManualRepair || site.ResolvedByMethod == RepairMethodId.TeachCaretaker
                ? text + " The well stays in Sill's hands." : text;
        }
    }
}

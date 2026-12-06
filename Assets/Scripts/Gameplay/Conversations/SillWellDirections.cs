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
                "farmer" => node == "Start" && dialogue == "Farmer_1"
                    && FarmersWell(speaker, player, zone)?.Stage is RepairStage.Fouled or RepairStage.TemporarilyPurified,
                _ => false
            };
        }

        private static bool Resident(Entity person, Entity player, Zone zone) =>
            person != null && person.GetProperty("SettlementId") == zone.ZoneID && person.HasTag("Creature")
            && person.HasPart<BrainPart>() && !person.HasPart<HouseDramaPart>() && FactionManager.GetFaction(person) == "Villagers"
            && WorldResourceActions.Ground(person, zone) && SecondExplorationActions.Live(person) && !FactionManager.IsHostile(person, player);

        private static RepairableSiteState FarmersWell(Entity speaker, Entity player, Zone zone)
        {
            if (zone?.ZoneID != SillCourtComposition.ZoneID || player?.HasTag("Player") != true
                || !WorldResourceActions.Nearby(player, speaker, zone)) return null;
            bool IsFarmer(Entity person) => person?.BlueprintName == "Farmer"
                && person.GetPart<ConversationPart>()?.ConversationID == "Farmer_1" && Resident(person, player, zone)
                && person.GetPart<BrainPart>().PartyLeader == null && !person.HasEffect<RecruitedEffect>();
            if (!IsFarmer(speaker) || zone.GetReadOnlyEntitiesWithPart<ConversationPart>().Any(e => e != speaker && IsFarmer(e)))
                return null;
            var wells = zone.GetReadOnlyEntitiesWithPart<WellSitePart>()
                .Select(e => e.GetPart<WellSitePart>().LocalWell(zone)).Where(manager => manager != null).Take(2).ToArray();
            return wells.Length == 1 && wells[0].TryGetExistingSite(zone.ZoneID, SettlementSiteDefinitions.MainWellSiteId, out var site)
                && site.SiteType == RepairableSiteType.Well ? site : null;
        }

        internal static string DescribeFields(Entity speaker, Entity player, string node, string fallback)
        {
            if (node != "Fields" && node != "WellClue") return fallback;
            var observation = FarmersWell(speaker, player, speaker?.SpatialZone)?.Stage switch
            {
                RepairStage.Fouled => "The water still draws bitter. Look at the filtration ring on the well in the square. You can see the crack.",
                RepairStage.TemporarilyPurified => "The water draws sweet now. Look at the well in the square and you'll still see the crack in its ring.",
                RepairStage.StableRepair => "The ring at the well in the square has been rebuilt. Draw a bucket there and taste the water now.",
                RepairStage.ImprovedWithCaretaker => "The keeper learned to tend the rebuilt ring. Try a draw at the well in the square.",
                _ => null
            };
            if (observation == null) return fallback;
            const string rumor = "I've heard people blame an old cistern. I've never seen it and I don't know where it stood.";
            return node == "Fields" ? fallback + " " + rumor + " " + observation : rumor + " " + observation;
        }

        internal static string Ask(Entity speaker, Entity player, string topic)
        {
            if (!CanAsk(speaker, player, topic)) return "directions_unavailable";
            var zone = speaker.SpatialZone;
            string text = ManualReply(speaker, player, zone);
            bool farmerSeesSand = topic == "farmer"
                && SettlementManager.FindWellRepairItem(player, SettlementRepairDefinitions.SilverSandBlueprint) != null;
            if (!farmerSeesSand && zone.GetReadOnlyEntitiesWithPart<TraderPart>().Any(e => e.BlueprintName == "Merchant" && Resident(e, player, zone)))
                text += " Try the village merchant for silver sand.";
            var world = WorldLocationContext.For(zone);
            if (!farmerSeesSand && SillSettlingPocket.Supported(world, zone) && zone.GetReadOnlyEntitiesWithPart<SillSettlingDepositPart>()
                .Any(e => e.BlueprintName == SillSettlingPocket.Deposit && WorldResourceActions.Ground(e, zone)
                    && e.GetPart<SillSettlingDepositPart>().WorldKey == world.Exploration.WorldKey))
                text += " The settling pocket south of the square may still hold sand. Draw off its shallow water to see.";
            if (farmerSeesSand) text += " You've already got the silver sand.";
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
            return world.SettlementManager.WellOwnership(site) switch
            {
                RepairMethodId.Contracted => text + " The Concord still holds the contract. Sill pays for the upkeep.",
                RepairMethodId.ManualRepair => text + " The well stays in Sill's hands.",
                _ => text
            };
        }
    }
}

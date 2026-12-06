using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Concerns
{
    internal static class QuillholdCollation
    {
        internal const string ConcernId = "quillhold.lamps";
        internal const string EntryFact = "quillhold.collation.entry";
        internal const string Condition = "Quillhold.ReportCollated";
        internal const int Blade = 1, Recommendation = 2, Unannotated = 3;
        internal const string FileAction = "FileQuillholdCollation";
        private const string ScribeDialogue = "Scribe_1";
        private static readonly string QuestId = ConcernRegistry.QuestIdFor(ConcernId);
        private static readonly ConditionalWeakTable<NodeData, FilingOffer> Offers = new();

        internal class RegisterVisit
        {
            private readonly Entity scribe, reader;
            private readonly Cell scribeCell, readerCell;
            private readonly OverworldZoneManager world;
            internal readonly NarrativeStatePart Narrative = NarrativeStatePart.Current;
            internal readonly StoryletPart Storylets = StoryletPart.Current;
            private readonly QuestState quest;
            internal readonly int FiledEntry;

            internal RegisterVisit(Entity scribe, Entity reader)
            {
                this.scribe = scribe;
                this.reader = reader;
                var city = scribe.SpatialZone;
                world = WorldLocationContext.For(city);
                scribeCell = city.GetEntityCell(scribe);
                readerCell = city.GetEntityCell(reader);
                quest = Storylets.GetQuestState(QuestId);
                FiledEntry = Narrative.GetFact(EntryFact);
            }

            internal bool Current(Entity speaker, Entity listener) => speaker == scribe && listener == reader
                && NarrativeStatePart.Current == Narrative && StoryletPart.Current == Storylets && Storylets.GetQuestState(QuestId) == quest
                && AtRegister(scribe, reader) && WorldLocationContext.For(scribe.SpatialZone) == world
                && scribe.SpatialZone.GetEntityCell(scribe) == scribeCell && scribe.SpatialZone.GetEntityCell(reader) == readerCell;
        }

        private sealed class FilingOffer : RegisterVisit
        {
            internal readonly Dictionary<string, int> Entries = new();
            internal string ReportArgument;
            internal FilingOffer(Entity scribe, Entity reader) : base(scribe, reader) { }
        }

        internal static bool NeedsDeskOil(Entity scribe, Entity reader)
        {
            if (!AtRegister(scribe, reader) || reader.GetPart<InventoryPart>()?.ParentEntity != reader) return false;
            var story = StoryletPart.Current;
            var ledger = NarrativeStatePart.Current;
            var settlement = SettlementManager.Current;
            return story?.IsQuestCompleted(QuestId) == true && !story.IsQuestActive(QuestId)
                && story.GetClosure(QuestId)?.State == ClosureState.Closed && ledger != null
                && ledger.GetFact(ConcernRegistry.ReportedFact(ConcernId)) == 1 && ledger.GetFact(ConcernRegistry.ApproachFact(ConcernId)) == 2
                && ledger.GetFact(ConcernRegistry.DoneFact(ConcernId, "oil")) == 0 && ledger.GetFact(EntryFact) is >= 0 and <= Unannotated
                && settlement.HasExistingCondition(scribe.SpatialZone.ZoneID, Condition)
                && !settlement.HasExistingCondition(scribe.SpatialZone.ZoneID, QuillholdDeskLighting.Condition);
        }

        internal static bool OilSuperseded(ConcernData concern, ConcernApproachData approach) =>
            concern.Id == ConcernId && approach.Id == "oil" && NarrativeStatePart.Current?.GetFact(EntryFact) > 0;

        private static bool AtRegister(Entity scribe, Entity reader)
        {
            var city = scribe?.SpatialZone;
            var world = WorldLocationContext.For(city);
            if (city?.ZoneID != QuillholdCompositionPlan.ZoneID || world?.ActiveZone != city
                || !world.CachedZones.TryGetValue(city.ZoneID, out var cached) || cached != city
                || world.SettlementManager != SettlementManager.Current || world.WorldMap.GetBiome(14, 9) != BiomeType.Spread
                || !AreaCompositionScope.IsQuillholdSite(world.WorldMap.GetPOI(14, 9))
                || reader == null || reader != StoryletPart.LocalPlayer || !reader.HasTag("Player")
                || scribe == reader || scribe.BlueprintName != "Scribe" || !scribe.HasTag("Creature")
                || scribe.GetPart<ConversationPart>() is not { } part || part.ParentEntity != scribe
                || ConversationManager.CurrentConversation?.ID != part.ConversationID || ConversationManager.Speaker != scribe || ConversationManager.Listener != reader
                || !WorldResourceActions.Nearby(reader, scribe, city) || !WorldResourceActions.ActorCurrent(scribe, city)
                || reader.GetStatValue("Hitpoints") <= 0 || scribe.GetStatValue("Hitpoints") <= 0
                || reader.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true || scribe.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || FactionManager.IsHostile(scribe, reader) || FactionManager.IsHostile(reader, scribe)) return false;
            string home = scribe.GetProperty("SettlementId");
            if (!string.IsNullOrEmpty(home) && home != city.ZoneID) return false;
            var closure = StoryletPart.Current?.GetClosure(QuestId);
            bool originalGiver = closure?.GiverId == scribe.ID && closure.Where == city.ZoneID;
            if (scribe.GetPart<HouseDramaPart>() is not { } house)
                return part.ConversationID == ScribeDialogue && (home == city.ZoneID || originalGiver);
            if (house.ParentEntity != scribe || house.IsTravelling || string.IsNullOrEmpty(house.DramaID) || house.NpcRole != "SilencedHelper"
                || part.ConversationID != "Drama_" + house.DramaID + "_" + house.NpcRole
                || HouseDramaLoader.Get(house.DramaID)?.GetNpc(house.NpcId) is not { Alive: true, Role: "SilencedHelper" }) return false;
            // Older household members had no home stamp. The original local giver survives in the closure ledger.
            return house.HomeZone == city.ZoneID || string.IsNullOrEmpty(house.HomeZone) && originalGiver;
        }

        internal static bool CanFile(Entity scribe, Entity reader) => AtRegister(scribe, reader) && WorkOpen(scribe);

        internal static string ReadingDirections(ConcernData concern, Entity scribe)
        {
            var city = scribe?.SpatialZone;
            if (concern.Id != ConcernId || city?.ZoneID != QuillholdCompositionPlan.ZoneID
                || NarrativeStatePart.Current?.GetFact(ReadableDocumentPart.ReadFact("codex-13")) > 0) return null;

            // ConcernWorld places a new loose sheet on open ground, searching out from the town center.
            // A copyist can describe that public starting place even after a reader carries it away.
            var (x, y) = VillageBuilder.GetVillageSquareCenter();
            bool well = city.GetCell(x, y).Objects.Exists(owner => owner.BlueprintName == "Well" && owner.HasPart<WellPart>());
            string place = well ? "at the crossroads by the town well" : "in the middle of town";
            return "For the report, I'd start " + place + ". Look on the ground for a loose sheet. You can read it where you find it. Sometimes a reader carries it away.";
        }

        private static bool WorkOpen(Entity scribe)
        {
            var city = scribe.SpatialZone;
            var world = WorldLocationContext.For(city);
            var story = StoryletPart.Current;
            var ledger = NarrativeStatePart.Current;
            var quest = story?.GetQuestState(QuestId);
            return quest != null && quest.CurrentStageIndex == 0 && quest.FinishedObjectives.Count == 0 && story.IsQuestActive(QuestId)
                && ledger != null && ledger.GetFact(ReadableDocumentPart.ReadFact("codex-13")) > 0 && ledger.GetFact(EntryFact) == 0
                && ledger.GetFact(ConcernRegistry.DoneFact(ConcernId, "oil")) == 0 && ledger.GetFact(ConcernRegistry.ApproachFact(ConcernId)) == 0
                && ledger.GetFact(ConcernRegistry.ReportedFact(ConcernId)) == 0 && !world.SettlementManager.HasExistingCondition(city.ZoneID, Condition)
                && !world.SettlementManager.HasExistingCondition(city.ZoneID, QuillholdDeskLighting.Condition);
        }

        internal static NodeData Offer(Entity scribe, Entity reader)
        {
            if (ConversationManager.CurrentNode?.ID != ConcernConversation.NodePrefix + "status|" + ConcernId || !CanFile(scribe, reader)) return null;
            var offer = new FilingOffer(scribe, reader);
            var node = new NodeData { ID = ConcernConversation.NodePrefix + "collation|" + ConcernId,
                Text = "\"The conservator signed the report in 1079. Here in the register there’s room beside the title. Shall I put anything in the margin?\"" };
            Offers.Add(node, offer);
            AddEntry(Blade, "At the greater scraping the blade cut into clean vellum. Enter that.");
            AddEntry(Recommendation, "Enter the conservator’s recommendation. Leave the recoverable line undisturbed.");
            AddEntry(Unannotated, "File the collation without a marginal note.");
            node.Choices.Add(new ChoiceData { Text = "[Hold off. I haven’t decided.]", Target = "", Actions = new List<ConversationParam> {
                new ConversationParam { Key = ConcernConversation.OpenAction, Value = "status|" + ConcernId } } });
            return node;

            void AddEntry(int entry, string line)
            {
                string token = Guid.NewGuid().ToString("N");
                offer.Entries.Add(token, entry);
                node.Choices.Add(new ChoiceData { Text = "[" + line + "]", Target = "", Actions = new List<ConversationParam> {
                    new ConversationParam { Key = FileAction, Value = token } } });
            }
        }

        internal static string File(Entity scribe, Entity reader, string token)
        {
            var node = ConversationManager.CurrentNode;
            if (node == null || token == null || !Offers.TryGetValue(node, out var offer) || !offer.Entries.TryGetValue(token, out int entry)
                || !offer.Current(scribe, reader) || !WorkOpen(scribe)) return "collation_changed";
            var objective = StoryletRegistry.FindQuest(QuestId)?.Stages[0].Objectives.Find(obj => obj.ID == "collate");
            if (objective == null) return "collation_changed";
            offer.Narrative.SetFact(EntryFact, entry);
            if (!ConversationPredicates.CheckAll(objective.Triggers, scribe, reader) || !offer.Storylets.FinishObjective(QuestId, objective.ID, reader))
            {
                offer.Narrative.SetFact(EntryFact, 0);
                return "collation_changed";
            }
            Offers.Remove(node);
            ConversationManager.CurrentNode = ConcernConversation.BuildNode("report|" + ConcernId, scribe, reader);
            return null;
        }

        internal static string BindReport(NodeData node)
        {
            var scribe = ConversationManager.Speaker;
            var reader = ConversationManager.Listener;
            if (StoryletPart.Current?.GetQuestState(QuestId) == null || !AtRegister(scribe, reader)) return ConcernId;
            var receipt = new FilingOffer(scribe, reader) { ReportArgument = ConcernId + "|" + Guid.NewGuid().ToString("N") };
            Offers.Add(node, receipt);
            return receipt.ReportArgument;
        }

        internal static bool ResolveReport(Entity scribe, Entity reader, ref string id)
        {
            bool quoted = id?.StartsWith(ConcernId + "|", StringComparison.Ordinal) == true;
            if (!quoted && id != ConcernId) return true;
            var node = ConversationManager.CurrentNode;
            if (node != null && node.ID == ConcernConversation.NodePrefix + "report|" + ConcernId && Offers.TryGetValue(node, out var receipt))
            {
                if (quoted && id != receipt.ReportArgument || !receipt.Current(scribe, reader)
                    || receipt.Narrative.GetFact(EntryFact) != receipt.FiledEntry || receipt.Narrative.GetFact(ConcernRegistry.ApproachFact(ConcernId)) != 2
                    || !SettlementManager.Current.HasExistingCondition(scribe.SpatialZone.ZoneID, Condition)) return false;
                id = ConcernId;
                return true;
            }
            // A pre-existing collation has only the old approach and no reader selection.
            return !quoted && !(NarrativeStatePart.Current?.GetFact(EntryFact) is >= Blade and <= Unannotated);
        }

        internal static string Receipt(ConcernData concern)
        {
            if (concern.Id != ConcernId || NarrativeStatePart.Current?.GetFact(ConcernRegistry.ApproachFact(ConcernId)) != 2) return null;
            string note = NarrativeStatePart.Current.GetFact(EntryFact) switch
            {
                Blade => "Entered. At the greater scraping the blade cut into clean vellum.",
                Recommendation => "Entered. The recoverable line is to be left undisturbed.",
                Unannotated => "Entered. I’ve left the margin clear.",
                _ => null
            };
            return note == null ? null : note + " You can read the entry at either copy desk in the hall. Here’s your ink.";
        }
    }
}

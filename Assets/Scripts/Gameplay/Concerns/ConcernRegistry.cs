using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using UnityEngine;

namespace CavesOfOoo.Concerns
{
    /// <summary>
    /// C1: loads concerns and compiles each into a quest registered with
    /// <see cref="StoryletRegistry"/> under <c>concern.&lt;id&gt;</c>:
    /// <list type="bullet">
    /// <item>stage <c>work</c>: one Optional objective per approach, so the first
    /// approach finished advances the stage; its outcome effects run then, and a
    /// <c>concern.&lt;id&gt;.approach</c> fact records which one (1-based);</item>
    /// <item>stage <c>report</c>: waits on the <c>concern.&lt;id&gt;.reported</c> fact;
    /// the owner's turn-in sets it, pays the reward and completes the quest.</item>
    /// </list>
    /// <see cref="Lint"/> rejects content that could not be played.
    /// </summary>
    public static class ConcernRegistry
    {
        public const string ResourcePath = "Content/Data/Concerns";
        public const string QuestPrefix = "concern.";
        static readonly Dictionary<string, ConcernData> concerns = new Dictionary<string, ConcernData>(StringComparer.Ordinal);
        static readonly List<ConcernData> ordered = new List<ConcernData>();

        public static string QuestIdFor(string concernId) => QuestPrefix + concernId;
        public static string ApproachFact(string concernId) => QuestPrefix + concernId + ".approach";
        public static string ReportedFact(string concernId) => QuestPrefix + concernId + ".reported";
        /// <summary>Set when a Supply hand-over or a Carry delivery is made.</summary>
        public static string DoneFact(string concernId, string approachId) => QuestPrefix + concernId + "." + approachId + ".done";
        /// <summary>Confront: how many of the site's foes have died.</summary>
        public static string SlainFact(string concernId, string approachId) => QuestPrefix + concernId + "." + approachId + ".slain";
        /// <summary>W3: set when the sworn player names this approach's guest.</summary>
        public static string HostedFact(string concernId, string approachId) => QuestPrefix + concernId + "." + approachId + ".hosted";
        public static bool IsConcernQuest(string questId) => questId != null && questId.StartsWith(QuestPrefix, StringComparison.Ordinal);

        public static IReadOnlyList<ConcernData> All => ordered;
        public static ConcernData Get(string id) => id != null && concerns.TryGetValue(id, out var c) ? c : null;

        public static void Reset() { concerns.Clear(); ordered.Clear(); }

        /// <summary>C4: concerns that list <paramref name="concernId"/> in their Next; it is
        /// raised only once every one of them is done.</summary>
        public static IEnumerable<ConcernData> Predecessors(string concernId)
        {
            foreach (var c in ordered)
                if (c.Next != null && c.Next.Contains(concernId)) yield return c;
        }

        /// <summary>Load every concern file under Resources and register its quests.
        /// Call after <see cref="StoryletRegistry.LoadAll"/>.</summary>
        public static void LoadAll()
        {
            Reset();
            foreach (var asset in Resources.LoadAll<TextAsset>(ResourcePath))
                LoadFromJson(asset.text, asset.name);
        }

        public static void LoadFromJson(string json, string source = null)
        {
            var file = JsonUtility.FromJson<ConcernFileData>(json);
            if (file?.Concerns == null) return;
            foreach (var c in file.Concerns)
            {
                if (c == null || string.IsNullOrEmpty(c.Id))
                { Debug.LogWarning("[Concerns] a concern without an id in " + source); continue; }
                if (concerns.ContainsKey(c.Id))
                { Debug.LogWarning("[Concerns] duplicate concern " + c.Id + " in " + source); continue; }
                concerns[c.Id] = c;
                ordered.Add(c);
                StoryletRegistry.Register(Compile(c));
            }
        }

        public static StoryletData Compile(ConcernData c)
        {
            var work = new QuestStageData { ID = "work" };
            for (int i = 0; i < c.Approaches.Count; i++)
            {
                var a = c.Approaches[i];
                var onEnter = new List<ConversationParam>(a.Outcome ?? new List<ConversationParam>());
                onEnter.Add(new ConversationParam { Key = "SetFact", Value = ApproachFact(c.Id) + ":" + (i + 1) });
                work.Objectives.Add(new QuestObjectiveData
                {
                    ID = a.Id, Text = a.Objective, Optional = true,
                    Triggers = TriggersFor(c, a),
                    OnEnter = onEnter,
                });
            }
            var report = new QuestStageData { ID = "report" };
            report.Triggers.Add(new ConversationParam { Key = "IfFact", Value = ReportedFact(c.Id) + ":>=:1" });
            return new StoryletData
            {
                ID = QuestIdFor(c.Id), OneShot = false, Tracked = true,
                Quest = new QuestData { Name = c.Title, Accomplishment = c.Thanks, Stages = new List<QuestStageData> { work, report } },
            };
        }

        /// <summary>Authored triggers, or for Supply, Carry and Read with none authored the
        /// condition their own hand-over, delivery or reading sets.</summary>
        static List<ConversationParam> TriggersFor(ConcernData c, ConcernApproachData a)
        {
            var list = new List<ConversationParam>(a.Triggers ?? new List<ConversationParam>());
            if (list.Count > 0) return list;
            if (a.HasRestore)
            {
                list.Add(new ConversationParam { Key = "IfPlaceSiteStage", Value = c.Place + ":" + a.Restore.Site + ":StableRepair" });
                list.Add(new ConversationParam { Key = "IfNotPlaceSiteMethod", Value = c.Place + ":" + a.Restore.Site + ":Contracted" });
            }
            else if (a.HasConfront)
                list.Add(new ConversationParam { Key = "IfFact", Value = SlainFact(c.Id, a.Id) + ":>=:" + a.Confront.Total });
            else if (a.HasSupply || a.HasCarry)
                list.Add(new ConversationParam { Key = "IfFact", Value = DoneFact(c.Id, a.Id) + ":>=:1" });
            else if (a.HasRead)
                list.Add(new ConversationParam { Key = "IfFact", Value = ReadableDocumentPart.ReadFact(a.Read.Document) + ":>=:1" });
            else if (a.HasHost)
                list.Add(new ConversationParam { Key = "IfFact", Value = HostedFact(c.Id, a.Id) + ":>=:1" });
            return list;
        }

        /// <summary>Credit only a committed, lasting repair. On Continue, check saved repairs
        /// against active work objectives to catch saves made before their first world step.</summary>
        public static void AcknowledgeRepairs(Entity player, string settlementId = null, string siteId = null)
        {
            var quests = StoryletPart.Current;
            var settlements = SettlementManager.Current;
            if (player == null || quests == null || settlements == null || NarrativeStatePart.Current == null) return;
            foreach (var concern in ordered)
            {
                string id = QuestIdFor(concern.Id);
                if (quests.GetQuestState(id)?.CurrentStageIndex != 0) continue;
                string zone = PlaceSites.ZoneIdOf(concern.Place);
                if (settlementId != null && zone != settlementId) continue;
                var work = StoryletRegistry.FindQuest(id)?.Stages[0];
                if (work == null) continue;
                foreach (var objective in work.Objectives)
                {
                    bool alreadyRepaired = objective.Triggers.Exists(trigger =>
                    {
                        if (trigger.Key != "IfPlaceSiteStage" && trigger.Key != "IfPlaceSiteMethod") return false;
                        var path = trigger.Value?.Split(':');
                        return path?.Length == 3 && path[0] == concern.Place && (siteId == null || siteId == path[1])
                            && settlements.TryGetExistingSite(zone, path[1], out var site) && site.Stage >= RepairStage.StableRepair;
                    });
                    if (alreadyRepaired && ConversationPredicates.CheckAll(objective.Triggers, null, player))
                    {
                        quests.FinishObjective(id, objective.ID, player);
                        break;
                    }
                }
            }
        }

        /// <summary>Every problem that would make a concern unplayable, one line each.</summary>
        public static List<string> Lint(ConcernData c, EntityFactory factory)
        {
            var problems = new List<string>();
            string who = c?.Id ?? "(null)";
            if (c == null) { problems.Add("null concern"); return problems; }
            if (string.IsNullOrWhiteSpace(c.Title)) problems.Add(who + ": no title");
            if (string.IsNullOrWhiteSpace(c.Pitch)) problems.Add(who + ": no pitch");
            if (string.IsNullOrWhiteSpace(c.Thanks)) problems.Add(who + ": no thanks");
            if (!PlaceExists(c.Place)) problems.Add(who + ": unknown place '" + c.Place + "'");
            if (factory != null && (string.IsNullOrEmpty(c.Owner) || !factory.Blueprints.ContainsKey(c.Owner))) problems.Add(who + ": unknown owner '" + c.Owner + "'");
            if (c.Tier < 1 || c.Tier > ProgressionCurve.MaxTier) problems.Add(who + ": tier " + c.Tier);
            if (c.Approaches == null || c.Approaches.Count < 2) problems.Add(who + ": needs at least two approaches");
            var ids = new HashSet<string>();
            if (c.Approaches != null)
                foreach (var a in c.Approaches)
                {
                    string aw = who + "/" + (a?.Id ?? "(null)");
                    if (a == null || string.IsNullOrEmpty(a.Id) || !ids.Add(a.Id)) { problems.Add(aw + ": missing or duplicate approach id"); continue; }
                    if (Array.IndexOf(ConcernKinds.All, a.Kind) < 0) problems.Add(aw + ": unknown kind '" + a.Kind + "'");
                    if (string.IsNullOrWhiteSpace(a.Label) || string.IsNullOrWhiteSpace(a.Objective)) problems.Add(aw + ": needs a label and an objective");
                    if ((a.Triggers == null || a.Triggers.Count == 0) && !a.HasSupply && !a.HasCarry && !a.HasRead && !a.HasConfront && !a.HasRestore && !a.HasHost)
                        problems.Add(aw + ": no trigger can ever finish it");
                    LintKind(a, aw, factory, problems);
                    LintConfront(c, a, aw, factory, problems);
                    if (a.HasRestore && PlaceSiteCatalog.Get(c.Place, a.Restore.Site) == null)
                        problems.Add(aw + ": unknown site '" + a.Restore.Site + "' at " + c.Place);
                    CheckPredicates(a.Triggers, aw, problems);
                    CheckActions(a.Outcome, aw, problems);
                    CheckActions(a.Offer, aw + "/offer", problems);
                    if ((a.Offer?.Count ?? 0) > 0 && string.IsNullOrWhiteSpace(a.OfferText)) problems.Add(aw + ": an offer needs its text");
                }
            if (c.Refusal == null || string.IsNullOrWhiteSpace(c.Refusal.Text) || string.IsNullOrWhiteSpace(c.Refusal.Reply))
                problems.Add(who + ": every concern needs a spoken refusal and its reply");
            else CheckActions(c.Refusal.Effects, who + "/refusal", problems);
            CheckPredicates(c.Requires, who + "/requires", problems);
            if (!string.IsNullOrWhiteSpace(c.Withheld) && (c.Requires == null || c.Requires.Count == 0))
                problems.Add(who + ": withheld text with no Requires to withhold it");
            if (c.Reward != null) CheckActions(c.Reward.Effects, who + "/reward", problems);
            if (c.Next != null)
                foreach (var next in c.Next)
                    if (Get(next) == null) problems.Add(who + ": next concern '" + next + "' does not exist");
            return problems;
        }

        static void LintKind(ConcernApproachData a, string aw, EntityFactory factory, List<string> problems)
        {
            bool Known(string bp) => factory == null || (!string.IsNullOrEmpty(bp) && factory.Blueprints.ContainsKey(bp));
            if (a.Kind == "Supply" && !a.HasSupply && (a.Triggers == null || a.Triggers.Count == 0)) problems.Add(aw + ": a Supply approach names no supply blueprint");
            if (a.HasSupply)
            {
                if (!Known(a.Supply.Blueprint)) problems.Add(aw + ": unknown supply blueprint '" + a.Supply.Blueprint + "'");
                if (a.Supply.Count < 1) problems.Add(aw + ": supply count " + a.Supply.Count);
            }
            if (!string.IsNullOrEmpty(a.Supply?.MeasuredLiquid)
                && (a.Kind != "Supply" || !a.HasSupply || a.Supply.Count < 1
                    || string.IsNullOrWhiteSpace(a.Supply.MeasuredLiquid)
                    || LiquidRegistry.IsInitialized && LiquidRegistry.Get(a.Supply.MeasuredLiquid) == null))
                problems.Add(aw + ": invalid measured supply liquid '" + a.Supply.MeasuredLiquid + "'");
            if (a.Supply?.MixMeasuredWithItems == true && (a.Kind != "Supply" || !a.HasSupply
                || a.Supply.Count < 2 || string.IsNullOrWhiteSpace(a.Supply.MeasuredLiquid) || !string.IsNullOrEmpty(a.Supply.MaterialGrade)))
                problems.Add(aw + ": mixed measured supply needs a liquid and at least two compatible units");
            if (a.Supply is { MeasuredUnitsPerItem: not 0 } && !ConcernConversation.UsesMeasuredInk(a.Supply))
                problems.Add(aw + ": measured ink needs a sealed-vial bill and its canonical writing-ink volume");
            if (!string.IsNullOrEmpty(a.Supply?.MaterialGrade)
                && (a.Kind != "Supply" || a.Supply.Blueprint != "FireClay" || a.Supply.Count < 1
                    || a.Supply.MaterialGrade != RepairMaterialPart.LiningClay || !string.IsNullOrEmpty(a.Supply.MeasuredLiquid)))
                problems.Add(aw + ": invalid compatible supply grade '" + a.Supply.MaterialGrade + "'");
            if (a.HasCarry)
            {
                if (!Known(a.Carry.Item)) problems.Add(aw + ": unknown carry item '" + a.Carry.Item + "'");
                if (!PlaceExists(a.Carry.Place)) problems.Add(aw + ": unknown carry place '" + a.Carry.Place + "'");
                if (!Known(a.Carry.Recipient)) problems.Add(aw + ": unknown recipient '" + a.Carry.Recipient + "'");
                if (string.IsNullOrWhiteSpace(a.Carry.ItemName) || string.IsNullOrWhiteSpace(a.Carry.Handover) || string.IsNullOrWhiteSpace(a.Carry.Reply))
                    problems.Add(aw + ": a carry needs the item's name, the handover line and the reply");
            }
            if (a.HasRead)
            {
                var doc = ReadableDocumentCatalog.Get(a.Read.Document);
                if (doc == null) problems.Add(aw + ": unknown document '" + a.Read.Document + "'");
                else if (!Known(doc.Blueprint)) problems.Add(aw + ": the document's blueprint '" + doc.Blueprint + "' does not exist");
                if (!PlaceExists(a.Read.Place) && !SurfaceZone(a.Read.Place)) problems.Add(aw + ": unknown read place '" + a.Read.Place + "'");
            }
            if (a.Kind == "Host" && !a.HasHost && (a.Triggers == null || a.Triggers.Count == 0)) problems.Add(aw + ": a Host approach names no guest");
            if (a.HasHost)
            {
                if (!Known(a.Host.Blueprint)) problems.Add(aw + ": unknown guest '" + a.Host.Blueprint + "'");
                else if (factory != null && !UnderTheClothEffect.IsPerson(factory.CreateEntity(a.Host.Blueprint)))
                    problems.Add(aw + ": the guest '" + a.Host.Blueprint + "' is not a person the cloth can cover");
                if (string.IsNullOrWhiteSpace(a.Host.Name)) problems.Add(aw + ": the guest needs a name");
            }
        }

        static void LintConfront(ConcernData c, ConcernApproachData a, string aw, EntityFactory factory, List<string> problems)
        {
            if (!a.HasConfront) { if (a.Kind == "Confront" && (a.Triggers == null || a.Triggers.Count == 0)) problems.Add(aw + ": a Confront approach names no foes"); return; }
            var place = PlaceNamed(c.Place);
            if (!a.Confront.TryOffset(out int dx, out int dy) || (dx == 0 && dy == 0))
                problems.Add(aw + ": confront offset '" + a.Confront.Offset + "' must be \"dx,dy\" away from the place");
            else if (place.HasValue && !WorldMapAuthoring.InBounds(place.Value.X + dx, place.Value.Y + dy))
                problems.Add(aw + ": confront offset leaves the world map");
            if (string.IsNullOrWhiteSpace(a.Confront.Site)) problems.Add(aw + ": the site needs a name the owner can say");
            foreach (var f in a.Confront.Foes)
            {
                if (f == null || f.Count < 1) { problems.Add(aw + ": foe count " + (f?.Count ?? 0)); continue; }
                if (factory == null) continue;
                if (string.IsNullOrEmpty(f.Blueprint) || !factory.Blueprints.ContainsKey(f.Blueprint)) { problems.Add(aw + ": unknown foe '" + f.Blueprint + "'"); continue; }
                var probe = factory.CreateEntity(f.Blueprint);
                int tier = probe != null ? ProgressionCurve.CreatureTier(probe) : 0;
                if (tier < c.Tier - 1 || tier > c.Tier + 1) problems.Add(aw + ": foe '" + f.Blueprint + "' is tier " + tier + ", outside the concern's tier " + c.Tier + " band");
            }
        }

        /// <summary>W3: a document may lie at a named site that is not a place.</summary>
        static bool SurfaceZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId) || !zoneId.StartsWith("Overworld.", StringComparison.Ordinal)) return false;
            var (x, y, z) = WorldMap.FromZoneID(zoneId);
            return z == 0 && WorldMapAuthoring.InBounds(x, y) && WorldMap.ToZoneID(x, y, 0) == zoneId;
        }

        static WorldMapAuthoring.Place? PlaceNamed(string name)
        {
            foreach (var p in WorldMapAuthoring.Places) if (p.Name == name) return p;
            return null;
        }

        static bool PlaceExists(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var p in WorldMapAuthoring.Places) if (p.Name == name) return true;
            return false;
        }
        static void CheckPredicates(List<ConversationParam> list, string where, List<string> problems)
        {
            if (list == null) return;
            foreach (var p in list)
                if (p == null || !ConversationPredicates.IsRegistered(p.Key)) problems.Add(where + ": unknown predicate '" + p?.Key + "'");
        }
        static void CheckActions(List<ConversationParam> list, string where, List<string> problems)
        {
            if (list == null) return;
            foreach (var p in list)
                if (p == null || !ConversationActions.IsRegistered(p.Key)) problems.Add(where + ": unknown action '" + p?.Key + "'");
        }
    }
}

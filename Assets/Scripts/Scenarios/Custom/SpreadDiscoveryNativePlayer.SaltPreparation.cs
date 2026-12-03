using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using CavesOfOoo.Storylets;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string LedgerConcern = "ledger.stakes", LedgerDocument = "ledger-tenthsurvey";
        static readonly string LedgerGround = WorldMap.ToZoneID(17, 5, 0);
        bool _saltPrepared;
        Entity _ledgerSpeaker;

        string LedgerSkillNames() => string.Join("|", Player.GetPart<SkillsPart>().SkillList.Select(s => s.GetType().Name).OrderBy(n => n, StringComparer.Ordinal));
        ConcernConversation.State LedgerState => ConcernConversation.StateOf(ConcernRegistry.Get(LedgerConcern), _ledgerSpeaker, Player);
        object LedgerSnapshot()
        {
            var pack = Player.GetPart<InventoryPart>();
            string quest = ConcernRegistry.QuestIdFor(LedgerConcern);
            return new { player = Player.ID, build = Player.GetProperty(StartingBuildService.PropertyName), seed = Manager.WorldSeed,
                zone = Zone.ZoneID, x = At.X, y = At.Y, tick = Tick, world = WorldClock.CurrentTick, energy = Energy,
                hp = Player.GetStatValue("Hitpoints"), xp = Player.GetStatValue("Experience"), lifetimeXp = SaltTotalExperience(),
                level = Player.GetStatValue("Level"), points = Player.GetStatValue("SP"), ego = Player.GetStatValue("Ego"), drams = TradeSystem.GetDrams(Player),
                skills = LedgerSkillNames(), pack = pack.Objects.OrderBy(e => e.ID).Select(e => new { e.ID, e.BlueprintName, units = Units(e) }).ToArray(),
                worn = pack.EquippedItems.OrderBy(p => p.Key).Select(p => new { slot = p.Key, id = p.Value.ID, item = p.Value.BlueprintName }).ToArray(),
                stats = Stats(Player), state = LedgerState.ToString(), stage = StoryletPart.Current?.GetQuestState(quest)?.CurrentStageIndex,
                approach = SaltFact(ConcernRegistry.ApproachFact(LedgerConcern)), read = SaltFact(ReadableDocumentPart.ReadFact(LedgerDocument)),
                tenth = SettlementManager.Current?.HasCondition(LedgerGround, "Ledger.SetByTenth"),
                heard = SaltFact("sill_sari_heard"), urqu = SaltFact(UrquPressure.StoryFact), firstTentActive = UrquPressure.IsActiveAt(SaltTown),
                palimpsest = PlayerReputation.Get("Palimpsest"), tentRight = PlayerReputation.Get("TentRight") };
        }

        void LedgerObserve(string label)
        {
            _observations.Add(new { phase = "salt-ledger-" + label, state = LedgerSnapshot(), local = _localInputs, atlas = _mapSteps });
            WriteReport();
        }

        IEnumerator LedgerStop(string reason)
        {
            _notes.Add("Drowned Ledger preparation stopped: " + reason);
            LedgerObserve("stopped");
            _observations.Add(new { phase = "salt-ledger-obstruction", reason });
            yield return Capture("salt-ledger-obstruction");
        }

        IEnumerator LedgerOpen(string node)
        {
            var owners = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "CurationSorter" && e.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(e))
                .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ThenBy(e => e.ID, StringComparer.Ordinal).ToArray();
            _observations.Add(new { phase = "salt-ledger-owner-search", node, owners = owners.Select(e => new { e.ID, position = Zone.GetEntityPosition(e).ToString() }).ToArray() });
            _ledgerSpeaker = null;
            foreach (var owner in owners)
            {
                yield return SaltApproach(owner, 150);
                if (!PeatNear(owner) || !WorldInteractionSystem.GatherCellActions(owner, Zone.GetEntityCell(owner), Player).Any(a => a.Command == "Chat" && !a.IsDisabled)) continue;
                yield return WorldAction(owner, "Chat");
                if (ConversationManager.IsActive && ReferenceEquals(ConversationManager.Speaker, owner) && ReferenceEquals(ConversationManager.Listener, Player)
                    && SaltOffered(ConcernConversation.OpenAction, node + "|" + LedgerConcern))
                {
                    _ledgerSpeaker = owner;
                    yield return SaltDialogue(ConcernConversation.OpenAction, node + "|" + LedgerConcern);
                    yield break;
                }
                _observations.Add(new { phase = "salt-ledger-owner-unavailable", owner = owner.ID, state = State,
                    choices = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() });
                yield return CloseNormal();
            }
        }

        Entity LedgerSheet() => Zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == ConcernWorld.DocumentEntityId(LedgerConcern, "tenth")
            && e.BlueprintName == "LedgerSurveySheet" && e.GetPart<ReadableDocumentPart>()?.DocumentId == LedgerDocument);

        IEnumerator SaltEarnUnspentPoints()
        {
            _saltPrepared = false;
            LedgerObserve("fresh-duelist");
            if (Zone.ZoneID != GleanersDistrict.SurfaceID || Manager.WorldSeed != 65 || Player.GetProperty(StartingBuildService.PropertyName) != "duelist"
                || Player.GetStatValue("Level") != 1 || Player.GetStatValue("Ego") != 18 || SaltFact(UrquPressure.StoryFact) != 0 || SaltFact("sill_sari_heard") != 0)
            { yield return LedgerStop("initial Duelist, glade or Urqu facts differ from the fresh ordinary start"); yield break; }
            string startSkills = LedgerSkillNames();
            int ego = Player.GetStatValue("Ego"), points = Player.GetStatValue("SP"), level = Player.GetStatValue("Level");
            yield return TravelSurface(LedgerGround);
            LedgerObserve("arrival");
            yield return LedgerOpen("pitch");
            if (_ledgerSpeaker == null || !SaltOffered(ConcernConversation.AcceptAction, LedgerConcern))
            { yield return LedgerStop("no reached sorter offered Between the Lines"); yield break; }
            yield return Capture("salt-ledger-pitch");
            yield return SaltDialogue(ConcernConversation.AcceptAction, LedgerConcern);
            yield return CloseNormal();
            LedgerObserve("accepted");
            if (LedgerState != ConcernConversation.State.Working) { yield return LedgerStop("acceptance did not start the concern"); yield break; }
            if (LedgerSheet() == null)
            {
                // The read approach stages its original sheet on a real arrival while Working. The west cell is the contested cut.
                yield return TravelSurface(WorldMap.ToZoneID(18, 5, 0));
                LedgerObserve("east-ground");
                yield return TravelSurface(LedgerGround);
            }
            var sheet = LedgerSheet();
            yield return SaltApproach(sheet, 150);
            if (!PeatNear(sheet) || !WorldInteractionSystem.GatherCellActions(sheet, Zone.GetEntityCell(sheet), Player).Any(a => a.Command == "ReadDocument" && !a.IsDisabled))
            { yield return LedgerStop("original survey sheet or its reading row inaccessible: " + _saltWalkStop); yield break; }
            int tick = Tick;
            yield return WorldAction(sheet, "ReadDocument");
            var original = ReadableDocumentCatalog.Get(LedgerDocument);
            if (State != "AnnouncementOpen" || !_input.AnnouncementUI.IsOpen || (string)Field(_input.AnnouncementUI, "_message") != original.Title + "\n\n" + original.Text)
            { yield return LedgerStop("the selected sheet did not open its original text"); yield break; }
            yield return ReadPages("salt-ledger-survey");
            yield return CloseNormal();
            _observations.Add(new { phase = "salt-ledger-sheet", sheet = sheet.ID, sheet.BlueprintName, cell = Zone.GetEntityPosition(sheet).ToString(), tick, after = Tick, text = _readerText });
            for (int i = 0; i < 2 && LedgerState == ConcernConversation.State.Working; i++)
                yield return Paid(Tap(Key.Period), "local", "salt-ledger-wait-for-survey");
            if (LedgerState != ConcernConversation.State.Reportable || SaltFact(ConcernRegistry.ApproachFact(LedgerConcern)) != 3
                || SaltFact(ReadableDocumentPart.ReadFact(LedgerDocument)) != 1 || SettlementManager.Current?.HasCondition(LedgerGround, "Ledger.SetByTenth") != true)
            { yield return LedgerStop("the actual reading did not complete the tenth-recension approach"); yield break; }
            yield return LedgerOpen("report");
            if (_ledgerSpeaker == null || !SaltOffered(ConcernConversation.ReportAction, LedgerConcern))
            { yield return LedgerStop("sorter did not offer receipt of the completed survey"); yield break; }
            string speakerId = _ledgerSpeaker.ID;
            yield return Capture("salt-ledger-report");
            int xp = SaltTotalExperience(), money = TradeSystem.GetDrams(Player);
            LedgerObserve("before-payment");
            yield return SaltDialogue(ConcernConversation.ReportAction, LedgerConcern);
            yield return CloseNormal();
            LedgerObserve("after-payment");
            if (LedgerState != ConcernConversation.State.Done || SaltTotalExperience() - xp != 1500 || TradeSystem.GetDrams(Player) - money != 25
                || Player.GetStatValue("SP") < 2 || Player.GetStatValue("SP") - points != Player.GetStatValue("Level") - level
                || Player.GetStatValue("Ego") != ego || LedgerSkillNames() != startSkills || SaltFact("sill_sari_heard") != 0 || SaltFact(UrquPressure.StoryFact) != 0)
            { yield return LedgerStop("the earned level, currency, no-purchase or Urqu comparison did not hold"); yield break; }
            yield return SaltBank("prepared");
            string beforeLoad = JsonConvert.SerializeObject(LedgerSnapshot()), savedHash = _checkpointHash;
            yield return Reload(Player);
            _ledgerSpeaker = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == speakerId);
            _saltPrepared = _ledgerSpeaker != null && !ReferenceEquals(sheet, LedgerSheet()) && LedgerSheet() != null
                && beforeLoad == JsonConvert.SerializeObject(LedgerSnapshot()) && HashFile(SaveFile()) == savedHash;
            LedgerObserve("reloaded");
            yield return Capture(_saltPrepared ? "salt-ledger-prepared" : "salt-ledger-reload-mismatch");
        }
    }
}

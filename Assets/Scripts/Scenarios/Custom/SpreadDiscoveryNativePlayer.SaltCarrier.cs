using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string SaltConcern = "firsttent.clan", SaltGuestId = "concernguest:firsttent.clan:host";
        const string SaltDocument = "firsttent-cord", SaltTown = FirstTentCompositionPlan.ZoneID;
        const string SaltCarrierIntent = "Accept the host’s concern, meet the original carrier on a return visit, read the first oath and report back. Revisit and reload to see who remains at the First Tent.";
        const string SaltCarrierLimits = "A seed-65 Duelist with banked points. Each report records its starting character and route. Known settlement coordinates, residents and full local pathfinding assist the trip. The cord branch measures public reading and a local reward. It does not escort or recruit the carrier.";
        static readonly string[] SaltCarrierChecks = { "ordinary_start", "salt_source", "salt_accepted", "salt_working_fork", "salt_dawn_replay", "salt_cord_read", "salt_claim_reported", "salt_return_persisted" };
        bool _saltCarrier, _saltPrepareAtLedger;
        bool SaltCarrierEvidence => new[] { "salt-host-pitch", "salt-working-fork", "salt-oath-page-0", "salt-report", "salt-return-restored" }.All(HasYardCapture);
        string _saltHostId;
        Entity SaltHost => Zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == _saltHostId);
        Entity SaltGuest => Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == SaltGuestId && e.GetProperty(ConcernWorld.GuestProperty) == SaltConcern + "|host");
        ConcernConversation.State SaltState => ConcernConversation.StateOf(ConcernRegistry.Get(SaltConcern), SaltHost, Player);
        int SaltFact(string key) => NarrativeStatePart.Current?.GetFact(key) ?? 0;
        bool SaltCondition(string outcome) => SettlementManager.Current?.HasCondition(SaltTown, "FirstTent." + outcome) == true;

        public void InitializeSaltCarrier(ScenarioContext context, bool prepared = false)
        {
            _saltCarrier = true;
            _saltPrepareAtLedger = prepared;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        int SaltTotalExperience()
        {
            int total = Player.GetStatValue("Experience");
            for (int level = 1; level < Player.GetStatValue("Level"); level++) total += LevelingSystem.XPToNextLevel(level);
            return total;
        }

        object SaltSnapshot()
        {
            var brain = Player.GetPart<BrainPart>();
            var guests = Manager.CachedZones.OrderBy(pair => pair.Key).SelectMany(pair => pair.Value.GetReadOnlyEntities()
                .Where(e => e.ID == SaltGuestId || e.GetProperty(ConcernWorld.GuestProperty) == SaltConcern + "|host")
                .Select(e => new { e.ID, e.BlueprintName, name = e.GetDisplayName(), origin = e.GetProperty(ConcernWorld.GuestProperty),
                    zone = pair.Key, position = pair.Value.GetEntityPosition(e).ToString(), hp = e.GetStatValue("Hitpoints"),
                    dead = CombatSystem.IsDeathHandled(e), leader = e.GetPart<BrainPart>()?.PartyLeader?.ID })).ToArray();
            string quest = ConcernRegistry.QuestIdFor(SaltConcern);
            return new { player = Player.ID, tick = Tick, world = WorldClock.CurrentTick, energy = Energy, zone = Zone.ZoneID, x = At.X, y = At.Y,
                hp = Player.GetStatValue("Hitpoints"), level = Player.GetStatValue("Level"), xp = Player.GetStatValue("Experience"), totalXp = SaltTotalExperience(),
                sp = Player.GetStatValue("SP"), drams = TradeSystem.GetDrams(Player), standing = PlayerReputation.Get("TentRight"),
                quest, state = SaltState.ToString(), stage = StoryletPart.Current?.GetQuestState(quest)?.CurrentStageIndex,
                approach = SaltFact(ConcernRegistry.ApproachFact(SaltConcern)), placed = SaltFact("concern.firsttent.clan.host.placed"),
                cordRead = SaltFact(ReadableDocumentPart.ReadFact(SaltDocument)), precedent = SaltCondition("PrecedentRead"),
                paid = SaltCondition("ContractPaid"), hosted = SaltCondition("CarriedOut"), guests,
                party = brain?.PartyMembers.Select(e => e.ID).OrderBy(id => id).ToArray(), recruitLimit = GetCompanionLimitEvent.GetFor(Player, "Recruit") };
        }

        void SaltObserve(string label)
        {
            _observations.Add(new { phase = "salt-carrier-" + label, state = SaltSnapshot(), local = _localInputs, atlas = _mapSteps });
            WriteReport();
        }

        IEnumerator SaltBank(string label)
        {
            yield return CutbankSave();
            string copy = CopyEarnedCheckpoint("salt-" + label), meta = HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()), meta, false);
            _cutbankComparisonSave = copy;
            Require(HashFile(copy) == _checkpointHash && HashFile(meta) == HashFile(HydroMetadataPath(SaveFile())), "both original First Tent F5 files copied intact");
            _observations.Add(new { phase = "salt-checkpoint", label, binary = Path.GetFileName(copy), hash = _checkpointHash, metadata = Path.GetFileName(meta), metadataHash = HashFile(meta) });
            WriteReport();
        }

        bool SaltChoice(ChoiceData choice, string key, string value) => choice.Actions?.Any(a => a.Key == key && a.Value == value) == true;
        IEnumerator SaltDialogue(string key, string value) => Choice(c => SaltChoice(c, key, value));
        bool SaltOffered(string key, string value) => ConversationManager.VisibleChoices.Count(c => SaltChoice(c, key, value)) == 1;

        string _saltWalkStop;

        object[] SaltNearbyThreats() => Threats(Zone).Where(e => SpatialQuery.Distance(Zone, Player, e) <= 5)
            .OrderBy(e => e.ID, StringComparer.Ordinal).Select(e => (object)new {
                e.ID, e.BlueprintName, distance = SpatialQuery.Distance(Zone, Player, e), position = Zone.GetEntityPosition(e).ToString(),
                hp = e.GetStatValue("Hitpoints"), target = e.GetPart<BrainPart>()?.Target?.ID,
                hostileTowardPlayer = FactionManager.IsHostile(e, Player), hostileFromPlayer = FactionManager.IsHostile(Player, e)
            }).ToArray();

        IEnumerator SaltApproach(Entity target, int budget)
        {
            int start = Tick, initialHp = Player.GetStatValue("Hitpoints"), initialLocal = _localInputs, waits = 0;
            var before = SaltNearbyThreats();
            _saltWalkStop = "bounded walking limit";
            for (int i = 0; i < budget; i++)
            {
                if (target == null || Zone.GetEntityCell(target) == null) { _saltWalkStop = "target no longer present"; break; }
                if (PeatNear(target)) { _saltWalkStop = "adjacent"; break; }
                if (Player.GetStatValue("Hitpoints") <= 12) { _saltWalkStop = "retreated at twelve or fewer HP"; break; }
                var path = PathTo(c => SpatialQuery.DistanceToCell(Zone, target, c.X, c.Y) <= 1, clearance: 0);
                if (path == null || path.Count == 0)
                {
                    if (waits == 2) { _saltWalkStop = "no physically open route after two waits"; break; }
                    waits++;
                    yield return Paid(Tap(Key.Period), "local", "salt-wait-for-footing");
                    continue;
                }
                var next = Zone.GetCell(path[0].x, path[0].y);
                var footprint = Zone.GetOccupiedCells(Player, next.X, next.Y).SelectMany(c => c.Occupants).Distinct().ToArray();
                if (footprint.Any(e => e != Player && e.HasTag("Creature"))) { _saltWalkStop = "occupied footprint"; break; }
                var door = footprint.FirstOrDefault(e => e.GetPart<DoorPart>()?.IsClosed == true);
                if (door != null)
                {
                    if (!door.GetPart<DoorPart>().CanOperate(Player, Zone)) { _saltWalkStop = "inoperable door"; break; }
                    yield return Paid(WorldAction(door, DoorPart.OpenCommand), "local", "salt-open-real-door");
                    continue;
                }
                if (!Safe(Zone, next, 0) || !Zone.CanPlaceFootprint(Player, next.X, next.Y)) { _saltWalkStop = "footing changed"; break; }
                var from = At;
                int tick = Tick, hp = Player.GetStatValue("Hitpoints");
                var threats = SaltNearbyThreats();
                yield return Paid(Tap(Direction(next.X - from.X, next.Y - from.Y)), "local", "salt-ordinary-step");
                if (threats.Length > 0 || hp != Player.GetStatValue("Hitpoints"))
                    _observations.Add(new { phase = "salt-approach-step", target = target.ID, tick, end = Tick, from = new[] { from.X, from.Y },
                        desired = new[] { next.X, next.Y }, actual = new[] { At.X, At.Y }, hp, hpAfter = Player.GetStatValue("Hitpoints"),
                        before = threats, after = SaltNearbyThreats() });
                if (At != next) { _saltWalkStop = "ordinary move did not reach the selected open cell"; break; }
            }
            _observations.Add(new { phase = "salt-approach", target = target?.ID, blueprint = target?.BlueprintName, reason = _saltWalkStop,
                start, end = Tick, paidLocal = _localInputs - initialLocal, initialHp, hp = Player.GetStatValue("Hitpoints"), before, after = SaltNearbyThreats() });
        }

        IEnumerator SaltOpenHost(string node)
        {
            var hosts = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "TentRightHost" && e.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(e))
                .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ThenBy(e => e.ID, StringComparer.Ordinal).ToArray();
            _observations.Add(new { phase = "salt-host-candidates", node, candidates = hosts.Select(e => new { e.ID, position = Zone.GetEntityPosition(e).ToString() }).ToArray() });
            _saltHostId = null;
            foreach (var host in hosts)
            {
                yield return SaltApproach(host, 140);
                if (!PeatNear(host)) { _notes.Add("First Tent host " + host.ID + ": " + _saltWalkStop); continue; }
                var rows = WorldInteractionSystem.GatherCellActions(host, Zone.GetEntityCell(host), Player);
                if (!rows.Any(r => r.Command == "Chat" && !r.IsDisabled)) continue;
                yield return WorldAction(host, "Chat");
                if (!ConversationManager.IsActive || !ReferenceEquals(ConversationManager.Speaker, host) || !ReferenceEquals(ConversationManager.Listener, Player))
                {
                    _notes.Add("First Tent chat did not open for " + host.ID + " (" + State + ")");
                    yield return CloseNormal();
                    continue;
                }
                if ((bool)Field(_input.DialogueUI, "_revealing")) yield return Tap(Key.Enter);
                if (SaltOffered(ConcernConversation.OpenAction, node + "|" + SaltConcern))
                {
                    _saltHostId = host.ID;
                    _observations.Add(new { phase = "salt-host-choice", node, host = host.ID, at = Zone.GetEntityPosition(host).ToString(), time = Tick, standing = PlayerReputation.Get("TentRight"), threats = SaltNearbyThreats() });
                    yield return SaltDialogue(ConcernConversation.OpenAction, node + "|" + SaltConcern);
                    yield break;
                }
                _observations.Add(new { phase = "salt-host-unavailable", node, host = host.ID, rows = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() });
                yield return CloseNormal();
            }
        }

        IEnumerator SaltObstruction(string point, string reason)
        {
            _notes.Add("First Tent stopped at " + point + ": " + reason);
            _observations.Add(new { phase = "salt-obstruction", point, reason, state = SaltSnapshot() });
            Check(point, false);
            yield return Capture("salt-obstruction-" + point);
        }

        IEnumerator SaltRevisit()
        {
            // Descending at the same atlas cell would not establish presence on other ground.
            yield return TravelSurface(WorldMap.ToZoneID(6, 17, 0));
            SaltObserve("east-ground");
            yield return TravelSurface(SaltTown);
        }

        IEnumerator SaltCarrierJourney()
        {
            if (_saltPrepareAtLedger)
            {
                yield return SaltEarnUnspentPoints();
                bool earned = _saltPrepared && Manager.WorldSeed == 65 && Player.GetStatValue("SP") >= 2 &&
                    Player.GetStatValue("Ego") >= 16 && SaltFact(UrquPressure.StoryFact) == 0;
                Check("salt_source", earned);
                Require(earned, "ordinarily earned available points before visiting Sill or the First Tent");
            }
            else
            {
                yield return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-waterworks/source", "Quick", HydroGame, HydroSourceHash, HydroMetaHash);
                bool source = HashFile(SaveFile()) == HydroSourceHash && Manager.WorldSeed == 65 && Zone.ZoneID == CinderholdCompositionPlan.ZoneID
                    && Tick == 7300 && Player.GetProperty(StartingBuildService.PropertyName) == "duelist" && Player.GetStatValue("Hitpoints") == 42
                    && Player.GetStatValue("SP") == 2 && TradeSystem.GetDrams(Player) == 5;
                Check("salt_source", source);
                Require(source, "authenticated unspent Cinderhold Duelist");
            }
            SaltObserve("departure");
            yield return TravelSurface(SaltTown);
            yield return SaltOpenHost("pitch");
            if (SaltHost == null || !SaltOffered(ConcernConversation.AcceptAction, SaltConcern))
            { yield return SaltObstruction("salt_accepted", "no reachable host offered this concern"); yield break; }
            yield return Capture("salt-host-pitch");
            yield return SaltDialogue(ConcernConversation.AcceptAction, SaltConcern);
            yield return CloseNormal();
            SaltObserve("accepted");
            if (SaltState != ConcernConversation.State.Working) { yield return SaltObstruction("salt_accepted", "quest did not enter Working"); yield break; }
            Check("salt_accepted", true);
            yield return SaltRevisit();
            SaltObserve("working-return");
            var guest = SaltGuest;
            if (SaltState != ConcernConversation.State.Working || guest == null || guest.GetStatValue("Hitpoints") <= 0 || CountGraphId(SaltGuestId) != 1
                || guest.GetPart<BrainPart>()?.PartyLeader != null || SaltFact(ReadableDocumentPart.ReadFact(SaltDocument)) != 0)
            { yield return SaltObstruction("salt_working_fork", "no independent canonical living carrier and unread cord on this return"); yield break; }
            yield return SaltApproach(guest, 120);
            SaltObserve("guest-approach");
            yield return SaltBank("working");
            string fork = JsonConvert.SerializeObject(SaltSnapshot());
            yield return Reload(Player);
            bool restored = HashFile(SaveFile()) == _checkpointHash && JsonConvert.SerializeObject(SaltSnapshot()) == fork && !ReferenceEquals(guest, SaltGuest);
            Check("salt_working_fork", restored); Require(restored, "common working quest and guest restored from original F5");
            yield return Capture("salt-working-fork");
            yield return SaltWaitThroughDawn(_cutbankComparisonSave);

            var cord = Zone.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "FirstTentOathCord" && e.GetPart<ReadableDocumentPart>()?.DocumentId == SaltDocument);
            yield return SaltApproach(cord, 150);
            if (!PeatNear(cord) || !WorldInteractionSystem.GatherCellActions(cord, Zone.GetEntityCell(cord), Player).Any(a => a.Command == "ReadDocument" && !a.IsDisabled))
            { yield return SaltObstruction("salt_cord_read", "the actual cord could not be read from the reached stance: " + _saltWalkStop); yield break; }
            int readTick = Tick, readEnergy = Energy;
            yield return WorldAction(cord, "ReadDocument");
            var document = ReadableDocumentCatalog.Get(SaltDocument);
            bool shown = State == "AnnouncementOpen" && _input.AnnouncementUI.IsOpen && (string)Field(_input.AnnouncementUI, "_message") == document.Title + "\n\n" + document.Text;
            if (!shown) { yield return SaltObstruction("salt_cord_read", "the original document text did not open"); yield break; }
            yield return ReadPages("salt-oath");
            yield return CloseNormal();
            _observations.Add(new { phase = "salt-read-cost", cord = cord.ID, position = Zone.GetEntityPosition(cord).ToString(), readTick, afterTick = Tick, readEnergy, afterEnergy = Energy, text = _readerText });
            for (int i = 0; i < 2 && SaltState == ConcernConversation.State.Working; i++) yield return Paid(Tap(Key.Period), "local", "salt-wait-for-concern-evaluation");
            bool precedent = SaltFact(ReadableDocumentPart.ReadFact(SaltDocument)) == 1 && SaltFact(ConcernRegistry.ApproachFact(SaltConcern)) == 3
                && SaltState == ConcernConversation.State.Reportable && SaltCondition("PrecedentRead");
            if (!precedent) { yield return SaltObstruction("salt_cord_read", "the recorded reading did not resolve the cord approach"); yield break; }
            Check("salt_cord_read", true);
            SaltObserve("cord");
            yield return SaltOpenHost("report");
            if (SaltHost == null || !SaltOffered(ConcernConversation.ReportAction, SaltConcern))
            { yield return SaltObstruction("salt_claim_reported", "no reachable host offered the report"); yield break; }
            yield return Capture("salt-report");
            int xp = SaltTotalExperience(), rep = PlayerReputation.Get("TentRight"), money = TradeSystem.GetDrams(Player);
            SaltObserve("before-report");
            yield return SaltDialogue(ConcernConversation.ReportAction, SaltConcern);
            yield return CloseNormal();
            SaltObserve("after-report");
            bool claimed = SaltState == ConcernConversation.State.Done && SaltTotalExperience() - xp == 2200 && PlayerReputation.Get("TentRight") - rep == 10 && TradeSystem.GetDrams(Player) == money;
            Check("salt_claim_reported", claimed); Require(claimed, "report delivered ordinary XP and standing once");
            yield return SaltRevisit();
            SaltObserve("reported-return");
            yield return SaltBank("cord-return");
            string result = JsonConvert.SerializeObject(SaltSnapshot());
            var visitor = Player;
            yield return Reload(visitor);
            bool persisted = JsonConvert.SerializeObject(SaltSnapshot()) == result && HashFile(SaveFile()) == _checkpointHash
                && SaltState == ConcernConversation.State.Done && SaltCondition("PrecedentRead") && SaltGuest?.GetStatValue("Hitpoints") > 0
                && SaltGuest.GetPart<BrainPart>()?.PartyLeader == null && CountGraphId(SaltGuestId) == 1;
            Check("salt_return_persisted", persisted);
            SaltObserve("restored-return");
            yield return Capture("salt-return-restored");
        }
    }
}

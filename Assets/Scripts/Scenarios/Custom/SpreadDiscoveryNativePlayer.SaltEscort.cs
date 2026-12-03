using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _saltEscort, _saltEscortNorth, _escortDismissUnverified;
        int _escortTonicsUsed;
        string _saltEscortStop;
        const string SaltEscortIntent = "From the original open First Tent concern, buy Persuasion and Recruit, invite the salt-carrier, and escort her on foot to Wellmeet. Observe ordinary Dismiss and a return visit.";
        const string SaltEscortLimits = "The archived working concern and route are guided. Failed rolls, wildlife, absent arrivals and a lost carrier can end the journey. Dismissal only demonstrates the location, party membership and dialogue actually observed.";
        static readonly string[] SaltEscortChecks = { "ordinary_start", "salt_escort_common_guest", "salt_escort_learned", "salt_escort_observed_outcome", "salt_escort_outcome_saved" };
        bool SaltEscortEvidence => new[] { "salt-escort-working", "salt-escort-purchase-Persuasion_Recruit", "salt-escort-outcome" }.All(HasYardCapture);
        public void InitializeSaltEscort(ScenarioContext context, bool northFirst = false)
        {
            _saltEscort = true;
            _saltEscortNorth = northFirst;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild:"duelist");
        }

        Entity EscortGuest => Owner(SaltGuestId);
        bool EscortMember(Entity guest) => guest != null && guest.GetEffect<RecruitedEffect>()?.Recruiter == Player
            && guest.GetPart<BrainPart>()?.PartyLeader == Player && Player.GetPart<BrainPart>().PartyMembers.Contains(guest);
        bool EscortCanonical(Entity guest) => guest?.ID == SaltGuestId && guest.GetProperty(ConcernWorld.GuestProperty) == "firsttent.clan|host"
            && guest.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(guest);

        void EscortRecord(string action)
        {
            var members = Player.GetPart<BrainPart>().PartyMembers;
            var owners = Manager.CachedZones.Values.SelectMany(zone => zone.GetReadOnlyEntities()
                .Where(entity => entity.ID == SaltGuestId).Select(entity => new {
                    entity.ID, zone = zone.ZoneID, x = zone.GetEntityCell(entity)?.X, y = zone.GetEntityCell(entity)?.Y,
                    hp = entity.GetStatValue("Hitpoints"), leader = entity.GetPart<BrainPart>()?.PartyLeader?.ID,
                    recruitedBy = entity.GetEffect<RecruitedEffect>()?.Recruiter?.ID, staying = CompanionOrders.IsStaying(entity),
                    canonical = EscortCanonical(entity), member = members.Contains(entity)
                })).ToArray();
            _observations.Add(new { phase = "salt-escort", action, northFirst = _saltEscortNorth, tonicsUsed = _escortTonicsUsed, tonics = Packed("HealingTonic"),
                bleeding = Player.GetEffect<BleedingEffect>()?.Duration ?? 0, stop = _saltEscortStop, zone = Zone.ZoneID,
                tick = Tick, x = At?.X, y = At?.Y, hp = Player.GetStatValue("Hitpoints"), sp = Player.GetStatValue("SP"),
                purse = TradeSystem.GetDrams(Player), party = members.Select(e => e.ID).ToArray(),
                recruitCapacity = GetCompanionLimitEvent.GetFor(Player, GetCompanionLimitEvent.MEANS_RECRUIT),
                recruitUsed = members.Count(e => e.GetEffect<RecruitedEffect>()?.Recruiter == Player), owners,
                concern = ConcernConversation.StateOf(ConcernRegistry.Get(SaltConcern), null, Player).ToString(),
                recent = MessageLog.GetRecent(5).ToArray() });
            WriteReport();
        }

        IEnumerator EscortPurchase(string skill, int cost)
        {
            var skills = Player.GetPart<SkillsPart>();
            if (skills.HasSkill(skill)) yield break;
            var offer = SkillPurchaseEligibility.Evaluate(Player, skill);
            Require(offer.Succeeded && offer.Cost == cost, "earned and eligible " + skill);
            int sp = Player.GetStatValue("SP"), tick = Tick;
            yield return Tap(Key.X);
            var ui = _input.SkillsScreenUI;
            Require(ui.IsOpen, "native Field Manual for " + skill);
            int discipline = ui.Model.Disciplines.FindIndex(d => d.Rows.Any(r => r.Class == skill));
            Require(discipline >= 0, "visible discipline for " + skill);
            for (int i = 0; ui.Model.DisciplineIndex != discipline; i++)
            {
                Require(i < 24, "bounded discipline selection");
                yield return Tap(ui.Model.DisciplineIndex < discipline ? Key.E : Key.Q);
            }
            int row = ui.Model.Current.Rows.FindIndex(r => r.Class == skill);
            for (int i = 0; ui.Model.SkillIndex != row; i++)
            {
                Require(i < 42, "bounded field manual selection");
                yield return Tap(ui.Model.SkillIndex < row ? Key.DownArrow : Key.UpArrow);
            }
            yield return Tap(Key.Enter);
            Require(ui.IsReviewingPurchase, "native review for " + skill);
            yield return Capture("salt-escort-purchase-" + skill);
            yield return Tap(Key.RightArrow);
            yield return Tap(Key.Enter);
            yield return Tap(Key.Escape);
            Require(skills.HasSkill(skill) && Player.GetStatValue("SP") == sp - cost && State == "Normal" && Tick == tick,
                "confirmed exact native cost for " + skill);
        }

        bool EscortNeedsTonic()
        {
            int hp = Player.GetStatValue("Hitpoints"), missing = Player.GetStat("Hitpoints").Max - hp;
            return _saltEscortNorth && _escortTonicsUsed < 2 && Packed("HealingTonic") > 0
                && (missing >= 13 || missing >= 8 && Player.HasEffect<BleedingEffect>());
        }

        IEnumerator EscortDrink(string purpose)
        {
            var tonic = Player.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.BlueprintName == "HealingTonic" && Owns(Player, e)
                && InventorySystem.GetActions(Player, e).Any(row => row.Command == "ApplyTonic" && !row.IsDisabled));
            if (tonic == null) { _saltEscortStop = "no usable carried tonic while injured on " + purpose; yield break; }
            int tick = Tick, before = Packed("HealingTonic"), hp = Player.GetStatValue("Hitpoints"), bleed = Player.GetEffect<BleedingEffect>()?.Duration ?? 0;
            string label = "salt-escort-heal-" + (_escortTonicsUsed + 1);
            var threats = SaltNearbyThreats();
            yield return Paid(ItemAction(tonic, "ApplyTonic"), "local", label);
            int after = Packed("HealingTonic");
            Require(after == before - 1 && Tick > tick, "the selected carried tonic paid once and depleted one physical unit");
            _escortTonicsUsed++;
            _observations.Add(new { phase = "salt-escort-healing", label, purpose, id = tonic.ID, before, after, tick, end = Tick, hp,
                hpAfter = Player.GetStatValue("Hitpoints"), bleed, bleedAfter = Player.GetEffect<BleedingEffect>()?.Duration ?? 0,
                threats, guestHp = EscortGuest?.GetStatValue("Hitpoints"), messages = MessageLog.GetRecent(8) });
            WriteReport();
        }

        bool EscortHasClearNeighbor(int clearance, Entity[] threats)
            => Steps.Any(d => Safe(Zone, Zone.GetCell(At.X + d.x, At.Y + d.y), clearance, threats));

        // Normal input only. Avoid known hazards and choose any safe legal boundary cell.
        // Moving through doors may first spend an action opening them, so recalculate every time.
        IEnumerator EscortWalk(Func<Cell,bool> arrived, int budget, string purpose, bool keepMember = false)
        {
            for (int step = 0; step < budget; step++)
            {
                if (keepMember && !EscortMember(EscortGuest)) { _saltEscortStop = "carrier separated during " + purpose; yield break; }
                if (EscortNeedsTonic())
                {
                    yield return EscortDrink(purpose);
                    if (_saltEscortStop != null) yield break;
                    continue;
                }
                if (At == null || Player.GetStatValue("Hitpoints") <= 12) { _saltEscortStop = "traveler injured during " + purpose; yield break; }
                if (arrived(At)) yield break;
                var route = PathTo(arrived, clearance:0);
                if (route == null || route.Count == 0) { _saltEscortStop = "no safe walking route to " + purpose; yield break; }
                var next = route[0];
                if (_saltEscortNorth)
                {
                    var threats = Threats(Zone);
                    if (threats.Any(e => SpatialQuery.DistanceToCell(Zone, e, next.x, next.y) <= 2))
                    {
                        int clearance = 0;
                        for (int margin = 2; margin >= 1; margin--)
                        {
                            if (!EscortHasClearNeighbor(margin, threats)) continue;
                            var detour = PathTo(arrived, clearance:margin);
                            if (detour == null || detour.Count == 0 || detour.Count > route.Count + 24) continue;
                            next = detour[0]; clearance = margin; break;
                        }
                        _observations.Add(new { phase = "salt-escort-avoidance", purpose, tick = Tick, from = new[] { At.X, At.Y },
                            shortest = new[] { route[0].x, route[0].y }, chosen = new[] { next.x, next.y }, clearance, threats = SaltNearbyThreats() });
                    }
                    var footprint = Zone.GetOccupiedCells(Player, next.x, next.y).SelectMany(c => c.Occupants).Distinct().ToArray();
                    var door = footprint.FirstOrDefault(e => e.GetPart<DoorPart>()?.IsClosed == true);
                    if (door != null && door.GetPart<DoorPart>().CanOperate(Player, Zone))
                    { yield return Paid(WorldAction(door, DoorPart.OpenCommand), "local", "salt-escort-open-door"); continue; }
                    if (!Zone.CanPlaceFootprint(Player, next.x, next.y) || footprint.Any(e => e != Player && e.HasTag("Creature")))
                    { _saltEscortStop = "occupied or obstructed step toward " + purpose; yield break; }
                }
                yield return Paid(Tap(Direction(next.x - At.X, next.y - At.Y)), "local", "salt-escort-walk-" + purpose);
            }
            if (!arrived(At)) _saltEscortStop = "ordinary step budget reached at " + purpose;
        }

        IEnumerator EscortApproach(Entity actor, string purpose, bool keepMember = false)
        {
            if (actor == null || Zone.GetEntityCell(actor) == null) { _saltEscortStop = "missing " + purpose; yield break; }
            yield return EscortWalk(c => SpatialQuery.DistanceToCell(Zone, actor, c.X, c.Y) == 1, 95, purpose, keepMember);
        }

        IEnumerator EscortAbility(string command, Entity guest, int attempt)
        {
            Require(EscortCanonical(guest) && SpatialQuery.Distance(Zone, Player, guest) == 1, "canonical living carrier in native targeting range");
            var abilities = Player.GetPart<ActivatedAbilitiesPart>();
            var ability = abilities.AbilityList.Single(a => a.Command == command);
            int slot = abilities.GetSlotForAbility(ability.ID);
            Require(slot >= 0 && slot < 10 && ability.IsUsable, "visible ready " + command + " slot");
            string marker = Mark("salt-escort-ability-" + command);
            int tick = Tick;
            yield return Tap(Shortcut(slot == 9 ? "Digit0" : "Digit" + (slot + 1)));
            Require(State == "AwaitingDirection", "adjacent skill targeting");
            var target = Zone.GetEntityCell(guest);
            yield return Paid(Tap(Direction(target.X - At.X, target.Y - At.Y)), "local", "salt-escort-" + command);
            var rolls = Window(marker).Where(r => r.ActorId == Player.ID && r.TargetId == guest.ID
                && (r.Kind == "Recruited" || r.Kind == "SkillRejected" || r.Kind == "Dismissed"))
                .Select(r => new { r.Kind, r.PayloadJson }).ToArray();
            _observations.Add(new { phase = "salt-escort-native-ability", command, attempt, tickBefore = tick, tickAfter = Tick,
                slot, cooldown = ability.CooldownRemaining, exactGuest = guest.ID, rolls, member = EscortMember(guest),
                messages = MessageLog.GetRecent(8) });
            if (command == "CommandRecruit") Require(rolls.Any(), "native roll for the original salt-carrier");
            EscortRecord(command);
        }

        IEnumerator EscortDismiss(Entity guest)
        {
            if (!EscortCanonical(guest) || !EscortMember(guest) || SpatialQuery.Distance(Zone, Player, guest) != 1)
            { _saltEscortStop = "no adjacent, living recruited carrier for dismissal"; yield break; }
            var abilities = Player.GetPart<ActivatedAbilitiesPart>();
            var ability = abilities.AbilityList.FirstOrDefault(a => a.Command == "CommandDismiss");
            int slot = ability == null ? -1 : abilities.GetSlotForAbility(ability.ID);
            if (slot < 0 || slot > 9 || !ability.IsUsable) { _saltEscortStop = "no usable native Dismiss slot"; yield break; }
            int tick = Tick, energy = Energy, speed = Player.GetStatValue("Speed", 100);
            const string label = "salt-escort-CommandDismiss";
            string marker = Mark(label);
            yield return Tap(Shortcut(slot == 9 ? "Digit0" : "Digit" + (slot + 1)));
            if (State != "AwaitingDirection")
            {
                _saltEscortStop = "Dismiss hotkey did not open its targeting prompt: " + State;
                yield return CloseNormal();
                yield break;
            }
            var target = Zone.GetEntityCell(guest);
            yield return Tap(Direction(target.X - At.X, target.Y - At.Y));
            yield return CloseNormal();
            var rows = Window(marker);
            bool paid = Tick != tick || Energy != energy;
            if (paid)
            {
                Require(DensityCampaignNativeEvidence.TryClock(rows, marker, Player.ID, "local", energy, Energy, Tick - tick, speed, out var receipt),
                    "any paid dismissal must have a genuine action clock");
                _localInputs++; _completedTurns += receipt.CompletedTurns; _pureClock += receipt.PureClock;
                _windows.Add(new { label, kind = "local", marker, beforeEnergy = energy, afterEnergy = Energy, beforeTick = tick, afterTick = Tick, receipt, rows });
            }
            var results = rows.Where(r => r.Category == "skill" && r.ActorId == Player.ID &&
                (r.Kind == "Dismissed" || r.Kind == "SkillRejected" && r.PayloadJson != null && r.PayloadJson.Contains("Persuasion_Dismiss"))).ToArray();
            bool released = EscortGuest == guest && EscortCanonical(guest) && guest.GetEffect<RecruitedEffect>() == null
                && guest.GetPart<BrainPart>()?.PartyLeader == null && !Player.GetPart<BrainPart>().PartyMembers.Contains(guest);
            bool exact = results.Any(r => r.Kind == "Dismissed" && r.TargetId == guest.ID);
            bool refused = results.Any(r => r.Kind == "SkillRejected") && EscortMember(guest) && !exact;
            if (!(paid && exact && released))
            {
                _escortDismissUnverified = !refused;
                _saltEscortStop = refused ? "native Dismiss refused the targeted carrier" : "dismissal was not corroborated by both receipt and physical release";
            }
            _observations.Add(new { phase = "salt-escort-dismissal", exactGuest = guest.ID, tick, end = Tick, paid, exact, released, refused,
                receipts = results.Select(r => new { r.Kind, r.TargetId, r.PayloadJson }).ToArray(), messages = MessageLog.GetRecent(8) });
            EscortRecord("dismissal input");
            yield return Capture(_saltEscortStop == null ? "salt-escort-dismissed" : "salt-escort-dismissal-unresolved");
        }

        IEnumerator EscortBoundary(int dx, int dy)
        {
            var source = Zone;
            string target = WorldMap.GetAdjacentZoneID(source.ZoneID, dx, dy);
            yield return EscortWalk(c => dx != 0 ? c.X == (dx > 0 ? Zone.Width - 1 : 0) : c.Y == (dy > 0 ? Zone.Height - 1 : 0),
                125, "border-" + target, true);
            if (_saltEscortStop != null) yield break;
            var original = EscortGuest;
            yield return Paid(Tap(Direction(dx,dy)), "local", "salt-escort-cross-" + target);
            if (Zone.ZoneID != target) _saltEscortStop = "boundary refused from " + source.ZoneID + " toward " + target;
            else if (EscortGuest != original || !EscortMember(original) || source.GetEntityCell(original) != null)
                _saltEscortStop = "traveler crossed without the same living recruited carrier";
            EscortRecord("border " + source.ZoneID + " to " + target);
        }

        IEnumerator EscortVisitHost(string label, bool keepMember)
        {
            var host = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "TentRightHost" && e.GetStatValue("Hitpoints") > 0)
                .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).FirstOrDefault();
            yield return EscortApproach(host, label, keepMember);
            if (_saltEscortStop != null) yield break;
            var rows = WorldInteractionSystem.GatherCellActions(host, Zone.GetEntityCell(host), Player);
            if (!rows.Any(a => a.Command == "Chat" && !a.IsDisabled)) { _saltEscortStop = "host did not offer Chat"; yield break; }
            yield return WorldAction(host, "Chat");
            if (!ConversationManager.IsActive || ConversationManager.Speaker != host || ConversationManager.Listener != Player)
            {
                _saltEscortStop = "host did not open an actual conversation";
                yield return CloseNormal();
                yield break;
            }
            if ((bool)Field(_input.DialogueUI, "_revealing")) yield return Tap(Key.Enter);
            _observations.Add(new { phase = "salt-escort-wellmeet-host", label, host = host.ID, guest = EscortGuest?.ID,
                tick = Tick, text = ConversationManager.CurrentText, node = ConversationManager.CurrentNode?.ID,
                choices = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() });
            yield return Capture("salt-escort-" + label);
            yield return CloseNormal();
        }

        IEnumerator SaltEscortJourney()
        {
            yield return LoadSaltCarrierFork();
            var guest = EscortGuest;
            int startingPoints = Player.GetStatValue("SP");
            bool common = Manager.WorldSeed == 65 && Zone.ZoneID == FirstTentCompositionPlan.ZoneID && EscortCanonical(guest)
                && !EscortMember(guest) && Player.GetStatValue("Ego") >= 16 && startingPoints >= 2
                && (!_saltEscortNorth || Packed("HealingTonic") == 2) && !Player.GetPart<SkillsPart>().HasSkill("PersuasionSkill")
                && ConcernConversation.StateOf(ConcernRegistry.Get(SaltConcern), null, Player) == ConcernConversation.State.Working;
            Check("salt_escort_common_guest", common);
            Require(common, "archived open concern with its original independent carrier and two earned points");
            EscortRecord("common decision");
            yield return Capture("salt-escort-working");
            yield return EscortPurchase("PersuasionSkill", 1);
            yield return EscortPurchase("Persuasion_Recruit", 1);
            yield return EscortPurchase("Persuasion_Dismiss", 0);
            Check("salt_escort_learned", Player.GetStatValue("SP") == startingPoints - 2 && Player.GetPart<SkillsPart>().HasSkill("Persuasion_Dismiss"));
            var recruit = Player.GetPart<ActivatedAbilitiesPart>().AbilityList.Single(a => a.Command == "CommandRecruit");
            for (int attempt = 1; attempt <= 3 && _saltEscortStop == null && !EscortMember(guest); attempt++)
            {
                for (int wait = 0; recruit.CooldownRemaining > 0 && wait < 26; wait++)
                    yield return Paid(Tap(Key.Period), "local", "salt-escort-cooldown");
                if (!recruit.IsUsable) { _saltEscortStop = "recruit unavailable after ordinary cooldown"; break; }
                yield return EscortApproach(guest, "carrier");
                if (_saltEscortStop == null) yield return EscortAbility("CommandRecruit", guest, attempt);
            }
            if (_saltEscortStop == null && !EscortMember(guest)) _saltEscortStop = "three ordinary invitations declined";
            if (_saltEscortStop == null)
            {
                yield return Capture("salt-escort-recruited");
                var headings = _saltEscortNorth ? new[] { (0,-1), (1,0), (1,0), (1,0) } : new[] { (1,0), (1,0), (1,0), (0,-1) };
                foreach (var heading in headings)
                {
                    yield return EscortBoundary(heading.Item1, heading.Item2);
                    if (_saltEscortStop != null) break;
                }
            }
            if (_saltEscortStop == null)
            {
                Require(Zone.ZoneID == WellmeetCompositionPlan.ZoneID && EscortMember(EscortGuest), "arrived with original carrier");
                yield return EscortVisitHost("host-before-dismissal", true);
                if (_saltEscortNorth && _saltEscortStop != null && EscortMember(EscortGuest) && Player.GetStatValue("Hitpoints") > 12)
                {
                    EscortRecord("host unavailable; approaching original carrier for ordinary Dismiss");
                    _saltEscortStop = null;
                }
                if (_saltEscortStop == null) yield return EscortApproach(guest, "dismissal", true);
                if (_saltEscortStop == null)
                {
                    yield return EscortDismiss(guest);
                }
                if (_saltEscortStop == null)
                {
                    yield return TravelSurface(FirstTentCompositionPlan.ZoneID);
                    EscortRecord("origin after dismissal");
                    Require(EscortGuest == null, "origin visit did not duplicate the original resident");
                    yield return TravelSurface(WellmeetCompositionPlan.ZoneID);
                    EscortRecord("return after ordinary dismissal");
                    if (!EscortCanonical(EscortGuest)) _saltEscortStop = "original carrier absent after returning to Wellmeet";
                    else yield return EscortVisitHost("host-after-return", false);
                }
            }
            EscortRecord(_saltEscortStop ?? "ordinary dismissal and return complete");
            Check("salt_escort_observed_outcome", !_escortDismissUnverified && (_saltEscortStop != null || EscortCanonical(EscortGuest) && !EscortMember(EscortGuest)));
            yield return SaltBank(_saltEscortNorth ? "escort-north-outcome" : "escort-outcome");
            var formerPlayer = Player;
            string before = Zone.ZoneID, localId = EscortGuest?.ID;
            bool member = EscortMember(EscortGuest);
            int endingTick = Tick, endingHp = Player.GetStatValue("Hitpoints"), endingBleed = Player.GetEffect<BleedingEffect>()?.Duration ?? 0;
            int endingTonics = Packed("HealingTonic"), guestHp = EscortGuest?.GetStatValue("Hitpoints") ?? 0;
            yield return Reload(formerPlayer);
            bool stable = Player != formerPlayer && Zone.ZoneID == before && Tick == endingTick && EscortGuest?.ID == localId
                && EscortMember(EscortGuest) == member && Player.GetStatValue("SP") == startingPoints - 2
                && Player.GetStatValue("Hitpoints") == endingHp && (Player.GetEffect<BleedingEffect>()?.Duration ?? 0) == endingBleed
                && Packed("HealingTonic") == endingTonics && (EscortGuest?.GetStatValue("Hitpoints") ?? 0) == guestHp;
            Check("salt_escort_outcome_saved", stable);
            Require(stable, "ordinary F5/F6 preserves observed end of this outing");
            EscortRecord("freshly loaded outcome");
            yield return Capture("salt-escort-outcome");
        }
    }
}

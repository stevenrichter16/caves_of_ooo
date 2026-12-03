using System;
using System.Collections;
using System.Collections.Generic;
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
        bool _saltEscort, _saltEscortNorth, _saltEscortReentry, _escortDismissUnverified;
        int _escortTonicsUsed;
        string _saltEscortStop;
        const string SaltEscortIntent = "From the original open First Tent concern, buy Persuasion and Recruit, invite the salt-carrier, and escort her on foot to Wellmeet. Observe ordinary Dismiss and a return visit.";
        const string SaltEscortLimits = "The archived working concern and route are guided. Failed rolls, wildlife, absent arrivals and a lost carrier can end the journey. Dismissal only demonstrates the location, party membership and dialogue actually observed.";
        static readonly string[] SaltEscortChecks = { "ordinary_start", "salt_escort_common_guest", "salt_escort_learned", "salt_escort_observed_outcome", "salt_escort_outcome_saved" };
        bool SaltEscortEvidence => new[] { "salt-escort-working", "salt-escort-purchase-Persuasion_Recruit", "salt-escort-outcome" }.All(HasYardCapture);
        static readonly string[] SaltResumeChecks = { "ordinary_start", "salt_escort_resumed_corner", "salt_escort_diagonal_fork_restored", "salt_escort_reentry_observed", "salt_escort_observed_outcome", "salt_escort_outcome_saved" };
        bool SaltResumeEvidence => new[] { "salt-escort-resumed-corner", "salt-escort-ordinary-diagonal", "salt-escort-reentry", "salt-escort-outcome" }.All(HasYardCapture);
        public void InitializeSaltEscort(ScenarioContext context, bool northFirst = false, bool reentry = false)
        {
            _saltEscort = true;
            _saltEscortNorth = northFirst || reentry;
            _saltEscortReentry = reentry;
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
            _observations.Add(new { phase = "salt-escort", action, northFirst = _saltEscortNorth, reentry = _saltEscortReentry, tonicsUsed = _escortTonicsUsed, tonics = Packed("HealingTonic"),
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
                var route = PathTo(arrived, clearance:0, requireOpenShoulder:!_saltEscortReentry);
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
                            var detour = PathTo(arrived, clearance:margin, requireOpenShoulder:!_saltEscortReentry);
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

        IEnumerator EscortBoundary(int dx, int dy, int[] entryRows = null)
        {
            var source = Zone;
            string target = WorldMap.GetAdjacentZoneID(source.ZoneID, dx, dy);
            yield return EscortWalk(c => dx != 0 ? c.X == (dx > 0 ? Zone.Width - 1 : 0) && (entryRows == null || entryRows.Contains(c.Y)) : c.Y == (dy > 0 ? Zone.Height - 1 : 0),
                125, "border-" + target, true);
            if (_saltEscortStop != null) yield break;
            var original = EscortGuest;
            int fromX = At.X, fromY = At.Y;
            yield return Paid(Tap(Direction(dx,dy)), "local", "salt-escort-cross-" + target);
            if (Zone.ZoneID != target) _saltEscortStop = "boundary refused from " + source.ZoneID + " toward " + target;
            else if (EscortGuest != original || !EscortMember(original) || source.GetEntityCell(original) != null)
                _saltEscortStop = "traveler crossed without the same living recruited carrier";
            _observations.Add(new { phase = "salt-border-footing", from = source.ZoneID, to = Zone.ZoneID, fromX, fromY,
                x = At.X, y = At.Y, openNeighbors = EscortOpenNeighbors(Zone, At.X, At.Y),
                enteredWithOriginal = EscortGuest == original && EscortMember(original), chosenRows = entryRows });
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

        int EscortOpenNeighbors(Zone zone, int x, int y) => Steps.Count(d => zone.InBounds(x + d.x, y + d.y)
            && zone.CanPlaceFootprint(Player, x + d.x, y + d.y) && Safe(zone, zone.GetCell(x + d.x, y + d.y), 0));

        // Examine only terrain the earlier party has already visited. The next step in the actual world
        // chooses the landing independently, and the border receipt records any displaced arrival.
        int[] EscortMidband(string destination)
        {
            var band = Enumerable.Range(8, 9).ToArray();
            if (!Manager.CachedZones.TryGetValue(destination, out var cached)) return band;
            var openings = band.Select(y => new { y, passable = Safe(cached, cached.GetCell(0, y), 0) && cached.CanPlaceFootprint(Player, 0, y),
                openNeighbors = EscortOpenNeighbors(cached, 0, y), interior = Enumerable.Range(-1, 3).Any(dy =>
                    cached.CanPlaceFootprint(Player, 1, y + dy) && Safe(cached, cached.GetCell(1, y + dy), 0)) }).ToArray();
            _observations.Add(new { phase = "salt-cached-east-entries", from = Zone.ZoneID, destination, openings });
            return openings.Where(o => o.passable && o.interior && o.openNeighbors >= 3).Select(o => o.y).ToArray();
        }

        object EscortCornerActors()
        {
            var actors = Zone.GetReadOnlyEntities().Where(e => e == Player || e.ID == SaltGuestId || e.ID == "19287")
                .OrderBy(e => e.ID, StringComparer.Ordinal).Select(e => new {
                    e.ID, e.BlueprintName, hp = e.GetStatValue("Hitpoints"), xy = Zone.GetEntityPosition(e).ToString(),
                    target = e.GetPart<BrainPart>()?.Target?.ID, leader = e.GetPart<BrainPart>()?.PartyLeader?.ID,
                    recruitedBy = e.GetEffect<RecruitedEffect>()?.Recruiter?.ID, bleeding = e.GetEffect<BleedingEffect>()?.Duration ?? 0 }).ToArray();
            return new { actors, zone = Zone.ZoneID, tick = Tick, clock = WorldClock.CurrentTick, energy = Energy,
                skills = Player.GetStatValue("SP"), tonics = Packed("HealingTonic"), gear = Gear(Player), party = EscortMember(EscortGuest) };
        }

        IEnumerator EscortDiagonalControl()
        {
            var previous = Player;
            var before = EscortCornerActors();
            string binary = HashFile(SaveFile()), meta = HashFile(HydroMetadataPath(SaveFile()));
            string shape = Newtonsoft.Json.JsonConvert.SerializeObject(before);
            var landing = Zone.GetCell(1, 23);
            var footing = landing.Occupants.Select(e => new { e.ID, e.BlueprintName }).ToArray();
            int tick = Tick, energy = Energy, speed = Player.GetStatValue("Speed", 100);
            const string label = "salt-escort-ordinary-up-right-control";
            string marker = Mark(label);
            // A single ordinary directional input. The two orthogonal squares and the follower remain untouched.
            yield return Tap(Direction(1, -1));
            yield return CloseNormal();
            var rows = Window(marker);
            bool paid = tick != Tick || energy != Energy;
            if (paid)
            {
                Require(DensityCampaignNativeEvidence.TryClock(rows, marker, previous.ID, "local", energy, Energy, Tick - tick, speed, out var receipt),
                    "one genuine ordinary movement cost on the diagonal replay");
                _localInputs++; _completedTurns += receipt.CompletedTurns; _pureClock += receipt.PureClock;
                _windows.Add(new { label, kind = "local", marker, beforeEnergy = energy, afterEnergy = Energy,
                    beforeTick = tick, afterTick = Tick, receipt, rows });
            }
            _observations.Add(new { phase = "salt-ordinary-diagonal-control", key = Direction(1,-1).ToString(), desired = new[] {1, 23},
                reached = At.X == 1 && At.Y == 23, paid, before, after = EscortCornerActors(), footing,
                engagement = rows.Where(e => e.Category == "damage" || e.Category == "combat" || e.Kind.IndexOf("bump", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(e => new { e.Kind, e.ActorId, e.TargetId, e.PayloadJson }).ToArray(), recent = MessageLog.GetRecent(8) });
            yield return Capture("salt-escort-ordinary-diagonal");
            yield return LoadNorthernEscortCheckpoint();
            bool restored = Player != previous && HashFile(SaveFile()) == binary && HashFile(HydroMetadataPath(SaveFile())) == meta
                && shape == Newtonsoft.Json.JsonConvert.SerializeObject(EscortCornerActors());
            _observations.Add(new { phase = "salt-ordinary-diagonal-rewind", binary, metadata = meta, restored, actual = EscortCornerActors() });
            Check("salt_escort_diagonal_fork_restored", restored);
            Require(restored, "the same northern binary and metadata restore traveler, carrier, viper and their holdings before Step Aside");
        }

        IEnumerator EscortContinueFromCorner()
        {
            yield return LoadNorthernEscortCheckpoint();
            var guest = EscortGuest;
            int expectedPoints = Player.GetStatValue("SP");
            var skills = Player.GetPart<SkillsPart>();
            bool exact = Manager.WorldSeed == 65 && Tick == 2560 && Zone.ZoneID == WorldMap.ToZoneID(7, 16, 0) && At.X == 0 && At.Y == 24
                && Player.ID == "2705" && Player.GetStatValue("Hitpoints") == 39 && Player.GetStat("Hitpoints").Max == 43
                && expectedPoints == 1 && Packed("HealingTonic") == 2 && EscortCanonical(guest) && EscortMember(guest)
                && Zone.GetEntityPosition(guest) == (0, 23) && guest.GetStatValue("Hitpoints") == 20 && CountGraphId(SaltGuestId) == 1
                && skills.HasSkill("Persuasion_Recruit") && skills.HasSkill("Persuasion_Dismiss") && SaltState == ConcernConversation.State.Working;
            Check("salt_escort_resumed_corner", exact); Require(exact, "same third-border F5, the original injured traveler and her recruited carrier");
            EscortRecord("continued from previous third border");
            yield return Capture("salt-escort-resumed-corner");
            yield return EscortDiagonalControl();
            guest = EscortGuest;
            var corner = Zone;
            var viper = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == "19287" && e.BlueprintName == "Viper");
            int menuTick = Tick, menuEnergy = Energy;
            yield return OpenWorldOwnerMenu(guest);
            var menu = (List<InventoryAction>)Field(_input.WorldActionMenuUI, "_actions");
            var aside = menu.FirstOrDefault(row => row.Command == CompanionManagementActions.StepAsideCommand);
            var coil = viper == null ? null : Zone.GetEntityCell(viper);
            _observations.Add(new { phase = "salt-corner-step-aside", guest = guest.ID, menuOwner = _input.WorldActionMenuUI.SelectedTarget?.ID,
                offered = aside != null, enabled = aside != null && !aside.IsDisabled, reason = aside?.DisabledCode, display = aside?.Display,
                viper = viper?.ID, viperHealth = viper?.GetStatValue("Hitpoints"), viperX = coil?.X, viperY = coil?.Y,
                viperTarget = viper?.GetPart<BrainPart>()?.Target?.ID, distance = viper == null ? -1 : SpatialQuery.Distance(Zone, Player, viper),
                immediateThreats = SaltNearbyThreats(), tick = Tick });
            yield return Capture("salt-escort-corner-orders");
            Require(Tick == menuTick && Energy == menuEnergy, "checking actual follower orders did not advance the corner encounter");
            var middleRows = EscortMidband(WellmeetCompositionPlan.ZoneID);
            bool tappedAside = aside != null && !aside.IsDisabled, throughCorner = false;
            if (tappedAside)
            {
                var before = Zone.GetEntityPosition(guest);
                yield return Paid(MenuAction(CompanionManagementActions.StepAsideCommand), "local", "salt-escort-companion-step-aside");
                var path = PathTo(c => c.X == Zone.Width - 1 && middleRows.Contains(c.Y), clearance:0, requireOpenShoulder:false);
                _observations.Add(new { phase = "salt-corner-after-order", guest = guest.ID, before = before.ToString(),
                    after = Zone.GetEntityPosition(guest).ToString(), hp = Player.GetStatValue("Hitpoints"), carrierHp = guest.GetStatValue("Hitpoints"),
                    viperHp = viper?.GetStatValue("Hitpoints"), threats = SaltNearbyThreats(), resultingPath = path?.Count, tick = Tick });
                if (path != null && path.Count > 0 && EscortMember(guest) && Player.GetStatValue("Hitpoints") > 12)
                {
                    var next = path[0];
                    if (Safe(Zone, Zone.GetCell(next.x, next.y), 0) && Zone.CanPlaceFootprint(Player, next.x, next.y))
                    {
                        yield return Paid(Tap(Direction(next.x - At.X, next.y - At.Y)), "local", "salt-escort-use-opened-corner");
                        throughCorner = At.X == next.x && At.Y == next.y && Zone == corner && EscortMember(guest);
                    }
                }
            }
            else yield return CloseNormal();
            if (!EscortMember(guest) || Player.GetStatValue("Hitpoints") <= 12)
                _saltEscortStop = "carrier separated or traveler too injured at the corner";
            if (!throughCorner && _saltEscortStop == null)
            {
                EscortRecord("corner still obstructed; withdraw west for a middle entrance");
                yield return EscortBoundary(-1, 0);
                if (_saltEscortStop == null)
                {
                    var rows = EscortMidband(corner.ZoneID);
                    if (rows.Length == 0) _saltEscortStop = "no open mid-band entrances on the cached eastern side";
                    else yield return EscortBoundary(1, 0, rows);
                }
            }
            bool alternate = !throughCorner && _saltEscortStop == null && Zone == corner && At.X == 0 && At.Y >= 8 && At.Y <= 16
                && EscortOpenNeighbors(Zone, At.X, At.Y) >= 2 && EscortGuest == guest && EscortMember(guest);
            if (!throughCorner && !alternate && _saltEscortStop == null) _saltEscortStop = "returned across the border but landed outside the open middle band";
            _observations.Add(new { phase = "salt-corner-route-result", tappedAside, walkedOut = throughCorner, westThenMidband = alternate, stop = _saltEscortStop, tick = Tick });
            EscortRecord(throughCorner ? "walked out of same corner after the companion order" : alternate ? "same pair back on an open middle entrance" : _saltEscortStop);
            Check("salt_escort_reentry_observed", throughCorner || alternate || !string.IsNullOrEmpty(_saltEscortStop));
            yield return Capture("salt-escort-reentry");
            if (_saltEscortStop == null && (throughCorner || alternate))
            {
                if (middleRows.Length == 0) _saltEscortStop = "no open middle entrance into Wellmeet";
                else yield return EscortBoundary(1, 0, middleRows);
            }
            yield return EscortFinish(guest, expectedPoints);
        }

        IEnumerator SaltEscortJourney()
        {
            if (_saltEscortReentry) { yield return EscortContinueFromCorner(); yield break; }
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
            yield return EscortFinish(guest, startingPoints - 2);
        }

        IEnumerator EscortSpeakToReturnedCarrier(Entity guest)
        {
            yield return EscortApproach(guest, "returned carrier conversation");
            if (_saltEscortStop != null) { EscortRecord("returning to speak: " + _saltEscortStop); yield break; }
            var rows = WorldInteractionSystem.GatherCellActions(guest, Zone.GetEntityCell(guest), Player);
            bool offered = rows.Any(a => a.Command == "Chat" && !a.IsDisabled);
            if (offered) yield return WorldAction(guest, "Chat");
            bool open = offered && ConversationManager.IsActive && ConversationManager.Speaker == guest && ConversationManager.Listener == Player;
            if (open && (bool)Field(_input.DialogueUI, "_revealing")) yield return Tap(Key.Enter);
            _observations.Add(new { phase = "salt-escort-returned-carrier-conversation", guest = guest.ID, position = Zone.GetEntityPosition(guest).ToString(),
                offered, open, commands = rows.Select(r => new { r.Display, r.Command, r.IsDisabled }).ToArray(),
                node = open ? ConversationManager.CurrentNode?.ID : null, text = open ? ConversationManager.CurrentText : null,
                choices = open ? ConversationManager.VisibleChoices.Select(c => c.Text).ToArray() : Array.Empty<string>() });
            yield return Capture("salt-escort-carrier-on-return");
            yield return CloseNormal();
        }

        IEnumerator EscortFinish(Entity guest, int expectedPoints)
        {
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
                    else
                    {
                        if (_saltEscortReentry) yield return EscortSpeakToReturnedCarrier(EscortGuest);
                        if (_saltEscortStop == null) yield return EscortVisitHost("host-after-return", false);
                    }
                }
            }
            EscortRecord(_saltEscortStop ?? "ordinary dismissal and return complete");
            Check("salt_escort_observed_outcome", !_escortDismissUnverified && (_saltEscortStop != null || EscortCanonical(EscortGuest) && !EscortMember(EscortGuest)));
            yield return SaltBank(_saltRendezvous ? "rendezvous-outcome" : _saltEscortReentry ? "escort-reentry-outcome" : _saltEscortNorth ? "escort-north-outcome" : "escort-outcome");
            var formerPlayer = Player;
            string before = Zone.ZoneID, localId = EscortGuest?.ID;
            bool member = EscortMember(EscortGuest);
            int endingTick = Tick, endingHp = Player.GetStatValue("Hitpoints"), endingBleed = Player.GetEffect<BleedingEffect>()?.Duration ?? 0;
            int endingTonics = Packed("HealingTonic"), guestHp = EscortGuest?.GetStatValue("Hitpoints") ?? 0;
            yield return Reload(formerPlayer);
            bool stable = Player != formerPlayer && Zone.ZoneID == before && Tick == endingTick && EscortGuest?.ID == localId
                && EscortMember(EscortGuest) == member && Player.GetStatValue("SP") == expectedPoints
                && Player.GetStatValue("Hitpoints") == endingHp && (Player.GetEffect<BleedingEffect>()?.Duration ?? 0) == endingBleed
                && Packed("HealingTonic") == endingTonics && (EscortGuest?.GetStatValue("Hitpoints") ?? 0) == guestHp;
            Check("salt_escort_outcome_saved", stable);
            Require(stable, "ordinary F5/F6 preserves observed end of this outing");
            EscortRecord("freshly loaded outcome");
            yield return Capture("salt-escort-outcome");
        }
    }
}

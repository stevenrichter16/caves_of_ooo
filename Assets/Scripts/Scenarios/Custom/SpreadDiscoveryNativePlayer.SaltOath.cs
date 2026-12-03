using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string SaltOathIntent = "Earn Tent-Right standing with real salt, swear the oath and offer three days of guest-right to the original salt-carrier. Report, reload and observe the cloth expire.";
        const string SaltOathLimits = "One guided branch from the common Working save. Earlier seed-65 projections suggest which pans to visit. Each search uses the current zone’s actual harvest rows and route blockers. The traveler can leave an unsafe vein. No attacker, mineral or reputation is supplied.";
        static readonly string[] SaltOathChecks = { "ordinary_start", "oath_working_fork", "oath_held_required_salt", "oath_earned_liked", "oath_sworn", "oath_guest_named", "oath_held_points", "oath_reported", "oath_saved_guest", "oath_expiry" };
        static readonly string[] SaltOathPans = { "Overworld.5.18.0", "Overworld.3.16.0", "Overworld.2.16.0", "Overworld.8.17.0", "Overworld.8.18.0", "Overworld.1.14.0", "Overworld.15.13.0" };
        bool _saltOath;
        bool SaltOathEvidence => new[] { "oath-working", "oath-salt-at-scales", "oath-sworn-dialogue", "oath-carrier-protected", "oath-expiry" }.All(HasYardCapture);

        public void InitializeSaltOath(ScenarioContext context)
        {
            _saltOath = true;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        object OathCosts() => new { tick = Tick, clock = WorldClock.CurrentTick, energy = Energy, zone = Zone.ZoneID,
            x = At.X, y = At.Y, hp = Player.GetStatValue("Hitpoints"), sp = Player.GetStatValue("SP"),
            xp = SaltTotalExperience(), money = TradeSystem.GetDrams(Player), salt = Packed("PaleSalt"),
            standing = PlayerReputation.Get(TentRightOath.Faction), localInputs = _localInputs, atlas = _mapSteps,
            inventory = Gear(Player) };

        void OathPeople(string label)
        {
            var guest = SaltGuest;
            if (guest == null) return;
            var rows = Zone.GetReadOnlyEntities().Where(e => e != guest && e.HasTag("Creature") && e.GetStatValue("Hitpoints") > 0)
                .Select(e => new { e.ID, e.BlueprintName, faction = FactionManager.GetFaction(e),
                    distance = SpatialQuery.Distance(Zone, guest, e), rawFeeling = FactionManager.GetFeelingUnfloored(e, guest),
                    feeling = FactionManager.GetFeeling(e, guest), targetingGuest = e.GetPart<BrainPart>()?.Target == guest,
                    person = UnderTheClothEffect.IsPerson(e) })
                .OrderBy(row => row.distance).ToArray();
            var cloth = guest.GetEffect<UnderTheClothEffect>();
            _observations.Add(new { phase = "oath-guest-people", label, state = OathCosts(), guest = guest.ID,
                guestHp = guest.GetStatValue("Hitpoints"), host = cloth?.HostId, expiry = cloth?.ExpiryTick,
                swornHost = cloth?.HostSworn, ownTarget = guest.GetPart<BrainPart>()?.Target?.ID,
                leader = guest.GetPart<BrainPart>()?.PartyLeader?.ID, rows });
            WriteReport();
        }

        IEnumerator OathGather(int required)
        {
            foreach (string address in SaltOathPans)
            {
                if (Packed("PaleSalt") >= required) yield break;
                yield return TravelSurface(address);
                var candidates = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "PaleSaltVein"
                    && e.GetPart<HarvestablePart>() is { Harvested: false, YieldBlueprint: "PaleSalt" }).ToList();
                _observations.Add(new { phase = "oath-pan", state = OathCosts(), address, stock = candidates.Select(e => new
                    { e.ID, position = Zone.GetEntityPosition(e).ToString(), minimum = e.GetPart<HarvestablePart>().YieldMin,
                      maximum = e.GetPart<HarvestablePart>().YieldMax }).ToArray() });
                while (candidates.Count > 0 && Packed("PaleSalt") < required)
                {
                    var vein = candidates.OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ThenBy(e => e.ID, StringComparer.Ordinal).First();
                    candidates.Remove(vein);
                    var from = OathCosts();
                    yield return PeatApproach(vein, 90);
                    bool near = PeatNear(vein);
                    bool offered = near && WorldInteractionSystem.GatherCellActions(vein, Zone.GetEntityCell(vein), Player)
                        .Any(row => row.Command == "Harvest" && !row.IsDisabled);
                    if (!offered)
                    {
                        _observations.Add(new { phase = "oath-vein-unavailable", vein = vein.ID, from, now = OathCosts(), reason = _peatWalkStop });
                        continue;
                    }
                    int before = Packed("PaleSalt");
                    yield return Paid(WorldAction(vein, "Harvest"), "local", "oath-harvest-vein");
                    int gained = Packed("PaleSalt") - before;
                    _observations.Add(new { phase = "oath-vein-harvest", vein = vein.ID, from, now = OathCosts(), gained,
                        spent = vein.GetPart<HarvestablePart>()?.Harvested == true, inZone = Zone.GetEntityCell(vein) != null });
                    Require(gained >= 1 && gained <= 2 && Zone.GetEntityCell(vein) == null, "ordinary harvest retired the exact vein and transferred its real yield");
                }
            }
        }

        IEnumerator SaltOathJourney()
        {
            yield return LoadSaltCarrierFork();
            int banked = Player.GetStatValue("SP"), initialStanding = PlayerReputation.Get(TentRightOath.Faction);
            int required = (50 - initialStanding + 4) / 5;
            bool common = Zone.ZoneID == SaltTown && SaltState == ConcernConversation.State.Working
                && SaltGuest?.GetStatValue("Hitpoints") > 0 && CountGraphId(SaltGuestId) == 1
                && banked >= 2 && initialStanding < 50 && !TentRightOath.IsSworn();
            _observations.Add(new { phase = "oath-earned-start", seed = Manager.WorldSeed, banked, initialStanding,
                existingSalt = Packed("PaleSalt"), unitsForLiked = required, saveHash = HashFile(SaveFile()),
                metadataHash = HashFile(HydroMetadataPath(SaveFile())), state = OathCosts() });
            Check("oath_working_fork", common); Require(common, "original independent guest, at least two earned points and standing below Liked");
            SaltObserve("oath-working"); OathPeople("before-expedition");
            yield return Capture("oath-working");
            yield return OathGather(required);
            if (Packed("PaleSalt") < required) { yield return SaltObstruction("oath_held_required_salt", "reachable finite veins did not supply the required " + required + " units"); yield break; }
            Check("oath_held_required_salt", true);
            yield return TravelSurface(SaltTown);
            var master = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "SaltMaster" && e.GetStatValue("Hitpoints") > 0
                && e.GetPart<WantsMineralPart>()?.Wants("PaleSalt") == true);
            yield return SaltApproach(master, 120);
            if (!PeatNear(master)) { yield return SaltObstruction("oath_earned_liked", "could not reach the Salt Master: " + _saltWalkStop); yield break; }
            yield return Chat(master);
            yield return Capture("oath-salt-at-scales");
            for (int trade = 0; trade < required; trade++)
            {
                int rep = PlayerReputation.Get(TentRightOath.Faction), salt = Packed("PaleSalt"), purse = TradeSystem.GetDrams(Player);
                if (!SaltOffered("SellMineral", "PaleSalt")) { yield return SaltObstruction("oath_earned_liked", "no salt exchange offered"); yield break; }
                var before = OathCosts();
                yield return SaltDialogue("SellMineral", "PaleSalt");
                _observations.Add(new { phase = "oath-salt-exchange", trade = trade + 1, master = master.ID, before, now = OathCosts() });
                Require(PlayerReputation.Get(TentRightOath.Faction) == rep + 5 && Packed("PaleSalt") == salt - 1
                    && TradeSystem.GetDrams(Player) == purse, "one physical salt bought exactly five standing");
                if (trade + 1 < required) yield return Choice(c => c.Target == "Start");
            }
            int earnedStanding = PlayerReputation.Get(TentRightOath.Faction);
            Check("oath_earned_liked", earnedStanding >= 50 && earnedStanding == initialStanding + 5 * required);
            yield return CloseNormal();
            var hosts = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "TentRightHost" && e.GetStatValue("Hitpoints") > 0)
                .OrderBy(e => SpatialQuery.Distance(Zone, Player, e)).ToArray();
            Entity swornBy = null;
            foreach (var host in hosts)
            {
                yield return SaltApproach(host, 120);
                if (!PeatNear(host)) continue;
                yield return Chat(host);
                if (!ConversationManager.VisibleChoices.Any(c => c.Target == "Oath")) { yield return CloseNormal(); continue; }
                yield return Choice(c => c.Target == "Oath");
                yield return Capture("oath-sworn-dialogue");
                yield return SaltDialogue("SwearTentRightOath", "");
                swornBy = host;
                yield return CloseNormal();
                break;
            }
            if (swornBy == null || !TentRightOath.IsSworn()) { yield return SaltObstruction("oath_sworn", "no reachable host administered the oath"); yield break; }
            var abilities = Player.GetPart<ActivatedAbilitiesPart>();
            var ability = abilities.AbilityList.SingleOrDefault(a => a.Command == "CommandExtendCloth");
            int slot = ability == null ? -1 : Array.IndexOf(abilities.SlotAssignments, ability.ID);
            _observations.Add(new { phase = "oath-administered", master = master.ID, host = swornBy.ID, slot, state = OathCosts() });
            bool sworn = slot >= 0 && swornBy != master && PlayerReputation.Get(TentRightOath.Faction) == earnedStanding + 10;
            Check("oath_sworn", sworn); Require(sworn, "the sworn host grants an assigned Extend the Cloth power");
            var guest = SaltGuest;
            yield return SaltApproach(guest, 150);
            if (!PeatNear(guest)) { yield return SaltObstruction("oath_guest_named", "no reachable original carrier: " + _saltWalkStop); yield break; }
            if (SpatialQuery.Distance(Zone, Player, guest) == 0)
            {
                var path = PathTo(c => SpatialQuery.DistanceToCell(Zone, guest, c.X, c.Y) == 1, clearance: 0);
                if (path != null && path.Count > 0)
                    yield return Paid(Tap(Direction(path[0].x - At.X, path[0].y - At.Y)), "local", "oath-step-beside-carrier");
            }
            OathPeople("before-extension");
            var cell = Zone.GetEntityCell(guest);
            if (SkillCombatHelpers.FindAdjacentSkillTarget(Player, Zone, cell, out _) != guest)
            { yield return SaltObstruction("oath_guest_named", "original carrier has no individually targetable adjacent cell"); yield break; }
            int namedAt = WorldClock.CurrentTick;
            int beforeNaming = PlayerReputation.Get(TentRightOath.Faction);
            yield return Tap(Shortcut(slot == 9 ? "Digit0" : "Digit" + (slot + 1)));
            Require(State == "AwaitingDirection" && Zone.GetEntityCell(guest) == cell, "Extend the Cloth awaits the adjacent original guest");
            yield return Paid(Tap(Direction(cell.X - At.X, cell.Y - At.Y)), "local", "oath-name-carrier");
            var cloth = guest.GetEffect<UnderTheClothEffect>();
            int expiry = cloth?.ExpiryTick ?? 0;
            for (int tries = 0; tries < 2 && SaltState == ConcernConversation.State.Working; tries++)
                yield return Paid(Tap(Key.Period), "local", "oath-wait-concern-evaluation");
            bool protectedGuest = cloth?.HostId == Player.ID && cloth.HostSworn && expiry - namedAt == UnderTheClothEffect.OathTicks
                && SaltState == ConcernConversation.State.Reportable && SaltCondition("CarriedOut") && !SaltCondition("PrecedentRead")
                && !SaltCondition("ContractPaid") && SaltFact(ConcernRegistry.ApproachFact(SaltConcern)) == 1
                && PlayerReputation.Get(TentRightOath.Faction) == beforeNaming + 10 && guest.GetPart<BrainPart>()?.PartyLeader == null;
            Check("oath_guest_named", protectedGuest); Require(protectedGuest, "the same independent salt-carrier received three days and completed the hosting approach");
            OathPeople("after-extension"); yield return Capture("oath-carrier-protected");
            yield return SaltOpenHost("report");
            if (SaltHost == null || !SaltOffered(ConcernConversation.ReportAction, SaltConcern))
            { yield return SaltObstruction("oath_reported", "no reachable donor offered the host report"); yield break; }
            bool heldPoints = Player.GetStatValue("SP") >= banked && Player.GetPart<SkillsPart>().HasSkill(TentRightOath.PowerClass);
            Check("oath_held_points", heldPoints); Require(heldPoints, "the traveler still holds the original earned points before claiming the report reward");
            SaltObserve("oath-before-report");
            int xp = SaltTotalExperience(), standing = PlayerReputation.Get(TentRightOath.Faction), money = TradeSystem.GetDrams(Player);
            yield return SaltDialogue(ConcernConversation.ReportAction, SaltConcern); yield return CloseNormal();
            bool reported = SaltState == ConcernConversation.State.Done && SaltTotalExperience() - xp == 2200
                && PlayerReputation.Get(TentRightOath.Faction) == standing + 10 && TradeSystem.GetDrams(Player) == money;
            Check("oath_reported", reported); Require(reported, "the ordinary host branch pays its actual report once");
            SaltObserve("oath-reported");
            yield return SaltBank("oath-protected");
            int savedTick = Tick, savedXp = SaltTotalExperience(), savedRep = PlayerReputation.Get(TentRightOath.Faction);
            yield return Reload(Player);
            var current = SaltGuest;
            bool persisted = Tick == savedTick && HashFile(SaveFile()) == _checkpointHash && CountGraphId(SaltGuestId) == 1
                && current != guest && current?.GetEffect<UnderTheClothEffect>()?.ExpiryTick == expiry
                && SaltState == ConcernConversation.State.Done && SaltTotalExperience() == savedXp && PlayerReputation.Get(TentRightOath.Faction) == savedRep;
            Check("oath_saved_guest", persisted); Require(persisted, "the physical protected guest, deadline and settled reward survive ordinary F5/F6");
            yield return OathObserveExpiry(expiry);
        }

        IEnumerator OathObserveExpiry(int expiry)
        {
            var guest = SaltGuest;
            int waits = 0, threatTurns = 0, initialHp = Player.GetStatValue("Hitpoints"), lowestGuestHp = guest.GetStatValue("Hitpoints");
            while (waits < 370 && guest.GetEffect<UnderTheClothEffect>() != null && WorldClock.CurrentTick <= expiry + 30
                && Zone.GetEntityCell(guest) != null && guest.GetStatValue("Hitpoints") > 0 && Player.GetStatValue("Hitpoints") >= initialHp)
            {
                if (Zone.GetReadOnlyEntities().Any(e => e.GetPart<BrainPart>()?.Target == guest)) threatTurns++;
                yield return Paid(Tap(Key.Period), "local", "oath-wait-protected-carrier");
                lowestGuestHp = Math.Min(lowestGuestHp, guest.GetStatValue("Hitpoints"));
                waits++;
            }
            bool expired = WorldClock.CurrentTick >= expiry && guest.GetEffect<UnderTheClothEffect>() == null
                && SaltState == ConcernConversation.State.Done && guest.GetStatValue("Hitpoints") > 0 && TentRightOath.IsSworn();
            _observations.Add(new { phase = "oath-observed-expiry", expiry, waits, threatTurns, lowestGuestHp, expired, state = OathCosts() });
            OathPeople("after-waits");
            Check("oath_expiry", expired);
            yield return Capture("oath-expiry");
        }
    }
}

using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        static readonly string[] SaltRendezvousChecks = {
            "ordinary_start", "rendezvous_northern_fork", "rendezvous_solo_atlas", "rendezvous_west_rejoined",
            "rendezvous_party_arrived", "rendezvous_party_restored", "salt_escort_observed_outcome",
            "salt_escort_outcome_saved", "rendezvous_returned_dialogue_observed"
        };

        bool SaltRendezvousEvidence => new[] { "rendezvous-northern-party", "rendezvous-solo-wellmeet",
            "rendezvous-party-arrived", "rendezvous-party-restored", "salt-escort-outcome" }.All(HasYardCapture);

        object RendezvousState(Entity guest)
        {
            var home = guest?.SpatialZone;
            var cell = home?.GetEntityCell(guest);
            return new { tick = Tick, clock = WorldClock.CurrentTick, energy = Energy, zone = Zone.ZoneID, player = Player.ID,
                x = At.X, y = At.Y, hp = Player.GetStatValue("Hitpoints"), sp = Player.GetStatValue("SP"),
                purse = TradeSystem.GetDrams(Player), tonics = Packed("HealingTonic"), travelerGear = Gear(Player),
                poison = Player.GetEffect<PoisonedEffect>()?.Duration ?? 0, bleeding = Player.GetEffect<BleedingEffect>()?.Duration ?? 0,
                guest = guest?.ID, guestZone = home?.ZoneID, guestX = cell?.X, guestY = cell?.Y,
                distance = home == Zone && cell != null ? (int?)SpatialQuery.Distance(Zone, Player, guest) : null,
                guestHp = guest?.GetStatValue("Hitpoints"), guestPurse = guest == null ? 0 : TradeSystem.GetDrams(guest),
                guestGear = guest == null ? null : Gear(guest), party = Player.GetPart<BrainPart>().PartyMembers.Select(e => e.ID).OrderBy(id => id).ToArray(),
                recruit = EscortMember(guest), staying = guest != null && CompanionOrders.IsStaying(guest), count = CountGraphId(SaltGuestId),
                concern = SaltState.ToString() };
        }

        void RendezvousRecord(string action, Entity guest)
        {
            _observations.Add(new { phase = "salt-rendezvous", action, local = _localInputs, atlas = _mapSteps,
                state = RendezvousState(guest), reason = _saltEscortStop, threats = SaltNearbyThreats() });
            WriteReport();
        }

        IEnumerator RendezvousWithdraw(string check, string reason, Entity guest)
        {
            _saltEscortStop = reason;
            RendezvousRecord("withdrawal", guest);
            Check(check, false);
            yield return Capture("rendezvous-withdrawal");
            if (Player.GetStatValue("Hitpoints") > 0 && State == "Normal")
                yield return SaltBank("rendezvous-withdrawal");
        }

        // Both zones are already visited. The crossing itself still selects the actual arrival.
        int[] RendezvousOpenRows(Zone field)
        {
            var town = Zone;
            var townThreats = Threats(town);
            var fieldThreats = Threats(field);
            var rows = Enumerable.Range(0, Zone.Height).Where(y => {
                var west = town.GetCell(0, y);
                var east = field.GetCell(Zone.Width - 1, y);
                return west.IsPassable() && east.IsPassable() && !west.HasObjectWithTag("ExcludeZoneArrival")
                    && !east.HasObjectWithTag("ExcludeZoneArrival") && Safe(town, west, 0, townThreats)
                    && Safe(field, east, 0, fieldThreats) && Steps.Any(d => {
                        var beside = town.GetCell(d.x, y + d.y);
                        return beside != null && beside.IsPassable() && !beside.HasObjectWithTag("ExcludeZoneArrival");
                    });
            }).ToArray();
            var quiet = rows.Where(y => fieldThreats.All(e => SpatialQuery.DistanceToCell(field, e, Zone.Width - 1, y) > 3)
                && townThreats.All(e => SpatialQuery.DistanceToCell(town, e, 0, y) > 3)).ToArray();
            _observations.Add(new { phase = "rendezvous-edge-scout", origin = field.ZoneID, town = town.ZoneID, rows, quiet,
                fieldThreats = fieldThreats.Select(e => new { e.ID, e.BlueprintName, position = field.GetEntityPosition(e).ToString() }).ToArray() });
            return quiet.Length > 0 ? quiet : rows;
        }

        IEnumerator SaltRendezvousJourney()
        {
            yield return LoadNorthernEscortCheckpoint();
            var field = Zone;
            var guest = EscortGuest;
            int points = Player.GetStatValue("SP");
            bool exact = Manager.WorldSeed == 65 && Tick == 2560 && Zone.ZoneID == WorldMap.ToZoneID(7, 16, 0)
                && Player.ID == "2705" && At.X == 0 && At.Y == 24 && Player.GetStatValue("Hitpoints") == 39 && points == 1
                && Packed("HealingTonic") == 2 && EscortCanonical(guest) && EscortMember(guest) && !CompanionOrders.IsStaying(guest)
                && field.GetEntityPosition(guest) == (0, 23) && guest.GetStatValue("Hitpoints") == 20
                && SaltState == ConcernConversation.State.Working && CountGraphId(SaltGuestId) == 1;
            Check("rendezvous_northern_fork", exact); Require(exact, "verified northern F5, original living party and tonics");
            RendezvousRecord("loaded northern corner", guest);
            yield return Capture("rendezvous-northern-party");

            yield return Paid(Tap(Key.LeftShift, Key.Comma), "local", "rendezvous-ascend-from-corner");
            RendezvousRecord("atlas after ascent", guest);
            if (!WorldMap.IsWorldMapZoneID(Zone.ZoneID) || guest.SpatialZone != field || !EscortMember(guest))
            { yield return RendezvousWithdraw("rendezvous_solo_atlas", "ascent did not leave the same following carrier on the northern field", guest); yield break; }
            var (wx, wy, _) = WorldMap.FromZoneID(WellmeetCompositionPlan.ZoneID);
            var (mapX, mapY) = WorldMap.WorldCellToZoneCell(wx, wy);
            Require(mapX == At.X + 1 && mapY == At.Y, "Wellmeet lies one marked atlas step east of the saved party");
            yield return Paid(Tap(Direction(1, 0)), "map", "rendezvous-atlas-east");
            Require(At.X == mapX && At.Y == mapY, "reached Wellmeet on the ordinary atlas");
            yield return Paid(Tap(Key.LeftShift, Key.Period), "local", "rendezvous-descend-wellmeet");
            RendezvousRecord("solo in Wellmeet", guest);
            bool solo = Zone.ZoneID == WellmeetCompositionPlan.ZoneID && EscortGuest == null && field.GetEntityCell(guest) != null && EscortMember(guest);
            if (!solo) { yield return RendezvousWithdraw("rendezvous_solo_atlas", "cross-zone party position differed after descent", guest); yield break; }
            Check("rendezvous_solo_atlas", true);
            yield return Capture("rendezvous-solo-wellmeet");

            var town = Zone;
            var rows = RendezvousOpenRows(field);
            if (rows.Length > 0)
                yield return EscortWalk(c => c.X == 0 && rows.Contains(c.Y), 130, "wellmeet-western-rendezvous");
            if (rows.Length == 0 || _saltEscortStop != null || At.X != 0)
            { yield return RendezvousWithdraw("rendezvous_west_rejoined", _saltEscortStop ?? "no admissible western crossing in both visited zones", guest); yield break; }
            RendezvousRecord("before west crossing", guest);
            yield return Paid(Tap(Direction(-1, 0)), "local", "rendezvous-step-west");
            RendezvousRecord("on the field with the original carrier", guest);
            if (Zone != field || EscortGuest != guest || !EscortMember(guest))
            { yield return RendezvousWithdraw("rendezvous_west_rejoined", "physical western crossing did not reunite the original party", guest); yield break; }
            Check("rendezvous_west_rejoined", true);

            yield return EscortBoundary(1, 0, rows);
            RendezvousRecord("after reciprocal eastern crossing", guest);
            bool together = _saltEscortStop == null && Zone == town && EscortGuest == guest && EscortMember(guest)
                && !CompanionOrders.IsStaying(guest) && field.GetEntityCell(guest) == null && CountGraphId(SaltGuestId) == 1;
            if (!together) { yield return RendezvousWithdraw("rendezvous_party_arrived", _saltEscortStop ?? "carrier did not reach Wellmeet", guest); yield break; }
            Check("rendezvous_party_arrived", true);
            yield return Capture("rendezvous-party-arrived");
            yield return SaltBank("wellmeet-party");
            string before = JsonConvert.SerializeObject(RendezvousState(guest)), save = _checkpointHash, metadata = HashFile(HydroMetadataPath(SaveFile()));
            yield return Reload(Player);
            bool retained = EscortGuest != guest && EscortCanonical(EscortGuest) && EscortMember(EscortGuest)
                && JsonConvert.SerializeObject(RendezvousState(EscortGuest)) == before && HashFile(SaveFile()) == save
                && HashFile(HydroMetadataPath(SaveFile())) == metadata;
            Check("rendezvous_party_restored", retained); Require(retained, "both F5 files restored the exact Wellmeet party, resources and positions");
            RendezvousRecord("reloaded recruited Wellmeet party", EscortGuest);
            yield return Capture("rendezvous-party-restored");

            yield return EscortFinish(EscortGuest, points);
            var note = _observations.LastOrDefault(o => o.GetType().GetProperty("phase")?.GetValue(o) as string == "salt-escort-returned-carrier-conversation");
            var dialog = note == null ? null : JObject.FromObject(note);
            bool independent = EscortCanonical(EscortGuest) && !EscortMember(EscortGuest) && Zone.ZoneID == WellmeetCompositionPlan.ZoneID;
            bool observed = independent && (string)dialog?["guest"] == SaltGuestId && (bool?)dialog?["offered"] is bool offered
                && (!offered || (bool?)dialog?["open"] == true);
            Check("rendezvous_returned_dialogue_observed", observed);
            RendezvousRecord("after dismissal, return and reload", EscortGuest);
        }
    }
}

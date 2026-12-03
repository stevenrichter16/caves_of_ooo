using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        static readonly string[] SaltCargoChecks = { "ordinary_start", "cargo_recruited_pair", "cargo_job_accepted",
            "cargo_loaded_in_field", "cargo_party_returned", "cargo_merchant_blocked", "cargo_paid_traveler", "cargo_outcome_restored" };
        bool SaltCargoEvidence => new[] { "cargo-job-terms", "cargo-give-original", "cargo-carrier-at-merchant",
            "cargo-settlement", "cargo-restored" }.All(HasYardCapture);

        object CargoState()
        {
            var guest = Player.GetPart<BrainPart>().PartyMembers.SingleOrDefault(e => e.ID == SaltGuestId) ?? EscortGuest;
            var seller = DeliveryGiver();
            var source = DeliveryLooseCargo();
            var request = seller?.GetPart<RegionalRequestPart>();
            var guestPack = guest?.GetPart<InventoryPart>();
            return new { player = Player.ID, zone = Zone.ZoneID, at = Zone.GetEntityPosition(Player).ToString(), tick = Tick, energy = Energy,
                hp = Player.GetStatValue("Hitpoints"), sp = Player.GetStatValue("SP"), tonics = Packed("HealingTonic"), purse = TradeSystem.GetDrams(Player),
                clay = Packed("FireClay"), localClay = DeliveryClay(), carrier = guest?.ID, withParty = EscortMember(guest), carrierZone = guest?.SpatialZone?.ZoneID,
                carrierAt = guest?.SpatialZone?.GetEntityPosition(guest).ToString(), carrierHp = guest?.GetStatValue("Hitpoints"),
                carrierMoney = guest == null ? (int?)null : TradeSystem.GetDrams(guest),
                carrierPack = guestPack?.Objects.OrderBy(e => e.ID).Select(e => new { e.ID, e.BlueprintName, n = Units(e) }).ToArray(),
                seller = seller?.ID, sellerMoney = seller == null ? (int?)null : TradeSystem.GetDrams(seller),
                sand = seller == null ? null : TradeSystem.GetTraderStock(seller).Where(e => e.BlueprintName == "SilverSand").OrderBy(e => e.ID)
                    .Select(e => new { e.ID, amount = Units(e) }).ToArray(),
                loose = source?.ID, carried = Player.GetPart<InventoryPart>().Objects.Any(e => e.ID == DeliveryCargo && Owns(Player,e)),
                originals = CountGraphId(DeliveryCargo), accepted = request?.Accepted, completed = request?.Completed,
                receipt = Player.GetProperty(RegionalSituationNotes.NoteKey(DeliveryJob)) };
        }

        void CargoRecord(string stage)
        {
            _observations.Add(new { phase = "salt-cargo", stage, reason = _saltEscortStop ?? _deliveryStop, state = CargoState(),
                local = _localInputs, atlas = _mapSteps, messages = MessageLog.GetRecent(5) });
            WriteReport();
        }

        bool CargoStopped => _deliveryStop != null || _saltEscortStop != null;

        IEnumerator CargoHighlight(InventoryAction row)
        {
            var rows = DeliveryRows();
            int destination = Array.IndexOf(rows, row);
            Require(destination >= 0, "selected row belongs to the current native menu");
            for (int i = 0; i <= rows.Length && _input.WorldActionMenuUI.HighlightedAction != row; i++)
            {
                int cursor = (int)Field(_input.WorldActionMenuUI, "_cursorIndex");
                yield return Tap(cursor < destination ? Key.DownArrow : Key.UpArrow);
            }
            Require(_input.WorldActionMenuUI.HighlightedAction == row, "visible cargo command and its reason");
        }

        IEnumerator CargoAcceptJob()
        {
            var seller = DeliveryGiver();
            _deliverySeller = seller?.ID;
            yield return DeliveryApproach(seller, "cargo-merchant");
            if (CargoStopped) yield break;
            yield return OpenWorldOwnerMenu(seller);
            DeliveryMenu("before the companion outing");
            var read = DeliveryRows().FirstOrDefault(a => a.Command == "RegionalRequest:read" && !a.IsDisabled);
            if (read == null) { _deliveryStop = "merchant offered no readable request"; yield return CloseNormal(); yield break; }
            yield return MenuAction(read.Command);
            _observations.Add(new { phase = "cargo-terms", seller = seller.ID, text = MessageLog.GetRecent(5) });
            yield return CloseNormal();
            yield return OpenWorldOwnerMenu(seller);
            var accept = DeliveryRows().FirstOrDefault(a => a.Command == "RegionalRequest:accept" && !a.IsDisabled);
            if (accept == null) { _deliveryStop = "merchant offered no acceptance"; yield return CloseNormal(); yield break; }
            yield return CargoHighlight(accept);
            yield return Capture("cargo-job-terms");
            yield return MenuAction(accept.Command);
            yield return CloseNormal();
            var request = seller.GetPart<RegionalRequestPart>();
            bool accepted = request.Accepted && !request.Completed && request.InstanceId == DeliveryJob && request.RecipientId == seller.ID;
            Check("cargo_job_accepted", accepted);
            if (!accepted) _deliveryStop = "request remained unaccepted";
            CargoRecord("accepted the merchant's request");
        }

        IEnumerator CargoCross(int dy)
        {
            int y = dy > 0 ? Zone.Height - 1 : 0;
            int band = new[] { 2, 5, 10, Zone.Width }.FirstOrDefault(width =>
                PathTo(c => c.Y == y && Math.Abs(c.X - 3) <= width, clearance:0, requireOpenShoulder:false) != null);
            if (band == 0) { _saltEscortStop = "no reachable dry local border toward the parcel route"; yield break; }
            yield return EscortWalk(c => c.Y == y && Math.Abs(c.X - 3) <= band, 140, "parcel-road", true);
            if (!CargoStopped) yield return EscortBoundary(0, dy);
            CargoRecord(dy > 0 ? "crossed south toward the pan" : "returned north toward Parrit");
        }

        IEnumerator CargoTransfer(Entity parcel, bool giving)
        {
            var guest = EscortGuest;
            if (!EscortCanonical(guest) || !EscortMember(guest)) { _deliveryStop = "original carrier unavailable for pack transfer"; yield break; }
            yield return DeliveryApproach(guest, "carrier-pack");
            if (CargoStopped) yield break;
            string command = (giving ? "CompanionGive|" : "CompanionTake|") + Uri.EscapeDataString(parcel.ID) + "|" + Units(parcel);
            yield return OpenWorldOwnerMenu(guest);
            var row = DeliveryRows().FirstOrDefault(a => a.Command == command && !a.IsDisabled);
            _observations.Add(new { phase = "cargo-companion-menu", giving, id = parcel.ID, guest = guest.ID,
                offered = row != null, defenseTarget = guest.GetPart<BrainPart>()?.Target?.ID,
                choices = DeliveryRows().Select(a => a.Display).ToArray(), threats = SaltNearbyThreats(), tick = Tick });
            if (row == null) { _deliveryStop = "companion pack offered no transfer of the original parcel"; yield return CloseNormal(); yield break; }
            yield return CargoHighlight(row);
            yield return Capture(giving ? "cargo-give-original" : "cargo-retrieve-original");
            yield return Paid(MenuAction(command), "local", giving ? "cargo-give" : "cargo-retrieve");
            if (!Owns(giving ? guest : Player, parcel) || Owns(giving ? Player : guest, parcel) || CountGraphId(DeliveryCargo) != 1)
                _deliveryStop = "original parcel did not change to the selected pack";
            CargoRecord(giving ? "carrier holds parcel in field" : "traveler retrieved original at Wellmeet");
        }

        IEnumerator CargoFetch()
        {
            yield return CargoCross(1);
            if (CargoStopped) yield break;
            var parcel = DeliveryLooseCargo();
            if (Zone.ZoneID != DeliveryField || parcel?.GetPart<RegionalCargoPart>() == null || parcel.GetProperty(RegionalSituations.CargoInstance) != DeliveryJob)
            { _deliveryStop = "original field parcel absent"; yield break; }
            yield return DeliveryApproach(parcel, "field-filter-parcel");
            if (CargoStopped) yield break;
            yield return OpenWorldOwnerMenu(parcel);
            var take = DeliveryRows().FirstOrDefault(a => a.Command == "Take" && !a.IsDisabled);
            if (take == null) { _deliveryStop = "no ordinary Take on original ground parcel"; yield return CloseNormal(); yield break; }
            _observations.Add(new {phase = "cargo-ground-source", id = parcel.ID, weight = parcel.GetPart<PhysicsPart>().Weight,
                position = Zone.GetEntityPosition(parcel).ToString(), name = parcel.GetDisplayName(), tick = Tick });
            yield return Paid(MenuAction(take.Command), "local", "cargo-take");
            if (!Owns(Player, parcel) || DeliveryLooseCargo() != null) { _deliveryStop = "Take did not transfer original field parcel"; yield break; }
            yield return CargoTransfer(parcel, true);
            if (CargoStopped) yield break;
            Check("cargo_loaded_in_field", true);
            yield return CargoCross(-1);
            if (CargoStopped) yield break;
            bool returned = Zone.ZoneID == WellmeetCompositionPlan.ZoneID && EscortMember(EscortGuest)
                && Owns(EscortGuest, parcel) && CountGraphId(DeliveryCargo) == 1;
            Check("cargo_party_returned", returned);
            if (!returned) _deliveryStop = "same carrier and original parcel did not return together";
        }

        IEnumerator CargoApproachMerchant(Entity seller, Entity guest)
        {
            yield return DeliveryApproach(seller, "merchant-with-loaded-carrier");
            if (CargoStopped) yield break;
            // Following normally stops two cells from the traveler. If she is on
            // the far side from the merchant, walk past his other frontage once.
            if (SpatialQuery.Distance(Zone, seller, guest) > 2)
            {
                var arrival = At;
                var frontage = Steps.Select(d => Zone.GetCell(Zone.GetEntityCell(seller).X + d.x, Zone.GetEntityCell(seller).Y + d.y))
                    .Where(c => c != null && c != arrival && Zone.CanPlaceFootprint(Player, c.X, c.Y) && Safe(Zone, c, 0))
                    .OrderByDescending(c => SpatialQuery.DistanceToCell(Zone, guest, c.X, c.Y))
                    .FirstOrDefault(c => PathTo(at => at == c, clearance:0, requireOpenShoulder:false)?.Count <= 5);
                if (frontage != null)
                {
                    yield return EscortWalk(c => c == frontage, 8, "bring-loaded-party-alongside", true);
                    if (CargoStopped) yield break;
                    yield return DeliveryApproach(seller, "merchant-after-party-catch-up");
                    if (CargoStopped) yield break;
                }
            }
        }

        IEnumerator CargoHandOver()
        {
            var seller = DeliveryGiver();
            var guest = EscortGuest;
            var parcel = guest.GetPart<InventoryPart>().Objects.Single(e => e.ID == DeliveryCargo);
            yield return CargoApproachMerchant(seller, guest);
            if (CargoStopped) yield break;
            int distance = SpatialQuery.Distance(Zone, seller, guest);
            if (distance > 3 || Zone.GetEntityCell(guest)?.IsVisible != true)
            { _deliveryStop = "carrier had not drawn into view near the merchant"; yield break; }
            yield return OpenWorldOwnerMenu(seller);
            DeliveryMenu("carrier physically present with original in her pack");
            var refused = DeliveryRows().FirstOrDefault(a => a.Name == "RegionalRequestDeliver");
            bool blocked = refused?.IsDisabled == true && refused.DisabledCode == "regional-delivery-not-ready" && Owns(guest, parcel);
            if (refused != null) yield return CargoHighlight(refused);
            _observations.Add(new {phase = "cargo-merchant-refusal", distance, carrier = guest.ID, owner = parcel.GetPart<PhysicsPart>()?.InInventory?.ID,
                merchant = seller.ID, code = refused?.DisabledCode, reason = refused?.DisabledReason, tick = Tick });
            yield return Capture("cargo-carrier-at-merchant");
            yield return CloseNormal();
            Check("cargo_merchant_blocked", blocked);
            if (!blocked) { _deliveryStop = "merchant responded differently to the companion-held original"; yield break; }
            yield return CargoTransfer(parcel, false);
            if (CargoStopped) yield break;
            yield return DeliveryApproach(seller, "merchant-after-retrieval");
            if (CargoStopped) yield break;
            yield return OpenWorldOwnerMenu(seller);
            DeliveryMenu("traveler physically retrieved original");
            var handover = DeliveryRows().FirstOrDefault(a => a.Command == "RegionalRequest:deliver" && !a.IsDisabled);
            if (handover == null) { _deliveryStop = "merchant refused retrieved original"; yield return CloseNormal(); yield break; }
            yield return CargoHighlight(handover);
            yield return Capture("cargo-settlement");
            int purse = TradeSystem.GetDrams(Player), wages = TradeSystem.GetDrams(guest), sand = DeliverySand(seller), clay = DeliveryClay();
            int guestClay = guest.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "FireClay").Sum(Units);
            CargoRecord("immediately before settlement");
            yield return MenuAction(handover.Command);
            yield return CloseNormal();
            bool paid = seller.GetPart<RegionalRequestPart>().Completed && TradeSystem.GetDrams(Player) == purse + 12
                && TradeSystem.GetDrams(guest) == wages && DeliverySand(seller) == sand + 2 && DeliveryClay() == clay + 1
                && guest.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "FireClay").Sum(Units) == guestClay
                && CountGraphId(DeliveryCargo) == 0 && Player.GetIntProperty(RegionalSituationNotes.CompletionKey(DeliveryJob)) == 1;
            Check("cargo_paid_traveler", paid);
            if (!paid) _deliveryStop = "actual payout, stock or spent original differed";
            CargoRecord("immediately after settlement");
        }

        IEnumerator SaltCargoJourney()
        {
            yield return LoadSaltFieldCheckpoint("rendezvous", "rendezvous_party_restored", "wellmeet-party");
            var guest = EscortGuest;
            var seller = DeliveryGiver();
            bool exact = Manager.WorldSeed == 65 && Zone.ZoneID == WellmeetCompositionPlan.ZoneID && Player.ID == "2705"
                && SaltState == ConcernConversation.State.Working && EscortCanonical(guest) && EscortMember(guest)
                && CountGraphId(SaltGuestId) == 1 && !CompanionOrders.IsStaying(guest) && seller != null
                && !seller.GetPart<RegionalRequestPart>().Accepted && !seller.GetPart<RegionalRequestPart>().Completed;
            Check("cargo_recruited_pair", exact);
            Require(exact, "authenticated Wellmeet party and open original request");
            CargoRecord("authenticated rendezvous");
            yield return CargoAcceptJob();
            if (!CargoStopped) yield return CargoFetch();
            if (!CargoStopped) yield return CargoHandOver();
            if (CargoStopped) { CargoRecord("withdrawal"); yield return Capture("cargo-withdrawal"); }
            if (At == null || Player.GetStatValue("Hitpoints") <= 0) yield break;
            yield return SaltBank("cargo-outcome");
            string before = JsonConvert.SerializeObject(CargoState());
            var former = Player;
            yield return Reload(former);
            bool restored = former != Player && before == JsonConvert.SerializeObject(CargoState()) && HashFile(SaveFile()) == _checkpointHash;
            Check("cargo_outcome_restored", restored);
            CargoRecord("reloaded endpoint");
            yield return Capture("cargo-restored");
        }
    }
}

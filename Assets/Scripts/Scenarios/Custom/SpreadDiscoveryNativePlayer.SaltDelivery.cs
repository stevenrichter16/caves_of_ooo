using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using Newtonsoft.Json;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string DeliveryJob = "regional:65:wellmeet-filters", DeliveryCargo = DeliveryJob + ":source";
        static readonly string DeliveryField = WorldMap.ToZoneID(8, 17, 0);
        static readonly string[] SaltDeliveryChecks = { "ordinary_start", "salt_delivery_working_fork", "salt_delivery_offer", "salt_delivery_original_cargo", "salt_delivery_payment", "salt_delivery_saved_return" };
        bool SaltDeliveryEvidence => new[] { "salt-delivery-terms", "salt-delivery-field-cargo", "salt-delivery-handover", "salt-delivery-restored" }.All(HasYardCapture);
        string _deliverySeller, _deliveryStop;
        int _deliveryDrinks;

        Entity DeliveryGiver() => Manager.CachedZones.TryGetValue(WellmeetCompositionPlan.ZoneID, out var town)
            ? town.GetReadOnlyEntities().FirstOrDefault(e => e.GetPart<RegionalRequestPart>() is RegionalRequestPart r && r.InstanceId == DeliveryJob && r.RecipientId == e.ID
                 && (_deliverySeller == null || e.ID == _deliverySeller)) : null;
        Entity DeliveryIndependentGuest() => Manager.CachedZones[SaltTown].GetReadOnlyEntities().SingleOrDefault(e => e.ID == SaltGuestId);
        Entity DeliveryLooseCargo() => Manager.CachedZones.TryGetValue(DeliveryField, out var field) ? field.GetReadOnlyEntities().SingleOrDefault(e => e.ID == DeliveryCargo) : null;
        int DeliverySand(Entity seller) => TradeSystem.GetTraderStock(seller).Where(e => e.BlueprintName == "SilverSand").Sum(Units);
        int DeliveryClay() => Packed("FireClay") + Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "FireClay").Sum(Units);

        object DeliveryState()
        {
            var seller = DeliveryGiver(); var request = seller?.GetPart<RegionalRequestPart>(); var guest = DeliveryIndependentGuest();
            var loose = DeliveryLooseCargo();
            return new { player = Player.ID, tick = Tick, energy = Energy, zone = Zone.ZoneID, x = At.X, y = At.Y, hp = Player.GetStatValue("Hitpoints"),
                money = TradeSystem.GetDrams(Player), points = Player.GetStatValue("SP"), tonics = Packed("HealingTonic"), bleeding = Player.GetEffect<BleedingEffect>()?.Duration ?? 0,
                note = Player.GetProperty(RegionalSituationNotes.NoteKey(DeliveryJob)), completion = Player.GetIntProperty(RegionalSituationNotes.CompletionKey(DeliveryJob)),
                cargoInPack = Player.GetPart<InventoryPart>().Objects.Where(i => i.ID == DeliveryCargo).Select(i => i.ID).ToArray(),
                cargoFloor = loose == null ? null : Manager.CachedZones[DeliveryField].GetEntityPosition(loose).ToString(), instanceOwners = CountGraphId(DeliveryCargo),
                playerClay = Player.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "FireClay").OrderBy(i => i.ID).Select(i => new { i.ID, quantity = Units(i) }).ToArray(),
                floorClay = Zone.GetReadOnlyEntities().Where(i => i.BlueprintName == "FireClay").OrderBy(i => i.ID).Select(i => new { i.ID, quantity = Units(i), xy = Zone.GetEntityPosition(i).ToString() }).ToArray(),
                seller = seller?.ID, sellerName = seller?.GetDisplayName(), sellerMoney = seller == null ? (int?)null : TradeSystem.GetDrams(seller),
                accepted = request?.Accepted, completed = request?.Completed, recipient = request?.RecipientId,
                stock = TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == "SilverSand").OrderBy(i => i.ID).Select(i => new { i.ID, quantity = Units(i) }).ToArray(),
                guest = guest?.ID, guestZone = guest == null ? null : SaltTown, guestPosition = guest == null ? null : Manager.CachedZones[SaltTown].GetEntityPosition(guest).ToString(),
                guestHp = guest?.GetStatValue("Hitpoints"), guestMoney = guest == null ? (int?)null : TradeSystem.GetDrams(guest),
                guestPack = guest?.GetPart<InventoryPart>().Objects.OrderBy(i => i.ID).Select(i => new { i.ID, i.BlueprintName, quantity = Units(i) }).ToArray(),
                party = Player.GetPart<BrainPart>().PartyMembers.Select(e => e.ID).OrderBy(id => id).ToArray() };
        }

        void DeliveryObserve(string action)
        {
            _observations.Add(new { phase = "salt-delivery", action, stop = _deliveryStop, state = DeliveryState(), local = _localInputs, atlas = _mapSteps });
            WriteReport();
        }

        IEnumerator DeliveryDrinkIfHurt()
        {
            int hp = Player.GetStatValue("Hitpoints"), missing = Player.GetStat("Hitpoints").Max - hp;
            if (_deliveryDrinks >= 2 || missing < 10 && !(missing >= 6 && Player.HasEffect<BleedingEffect>())) yield break;
            var item = Player.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.BlueprintName == "HealingTonic" && Owns(Player, e)
                && InventorySystem.GetActions(Player, e).Any(a => a.Command == "ApplyTonic" && !a.IsDisabled));
            if (item == null) yield break;
            int before = Packed("HealingTonic"), start = Tick;
            yield return Paid(ItemAction(item, "ApplyTonic"), "local", "salt-delivery-heal");
            Require(Packed("HealingTonic") == before - 1 && Tick > start, "one actual carried dose spent");
            ++_deliveryDrinks;
            _observations.Add(new { phase = "salt-delivery-dose", item = item.ID, before, left = Packed("HealingTonic"), hp, resultHp = Player.GetStatValue("Hitpoints"), start, end = Tick });
        }

        IEnumerator DeliveryApproach(Entity target, string purpose)
        {
            for (int i = 0; i < 155; i++)
            {
                yield return DeliveryDrinkIfHurt();
                if (Player.GetStatValue("Hitpoints") <= 12) { _deliveryStop = "injured while approaching " + purpose; yield break; }
                if (target == null || Zone.GetEntityCell(target) == null) { _deliveryStop = "missing " + purpose; yield break; }
                if (PeatNear(target)) yield break;
                Func<Cell, bool> near = c => SpatialQuery.DistanceToCell(Zone, target, c.X, c.Y) <= 1;
                var path = PathTo(near, clearance: 0, requireOpenShoulder: false);
                if (path == null || path.Count == 0) { _deliveryStop = "no clear route to " + purpose; yield break; }
                var next = path[0]; var threats = Threats(Zone);
                if (threats.Any(e => SpatialQuery.DistanceToCell(Zone, e, next.x, next.y) <= 2))
                    for (int margin = 2; margin >= 1; margin--)
                    {
                        if (!EscortHasClearNeighbor(margin, threats)) continue;
                        var detour = PathTo(near, clearance: margin, requireOpenShoulder: false);
                        if (detour == null || detour.Count == 0 || detour.Count > path.Count + 24) continue;
                        next = detour[0]; break;
                    }
                var contents = Zone.GetOccupiedCells(Player, next.x, next.y).SelectMany(c => c.Occupants).Distinct().ToArray();
                if (contents.Any(e => e != Player && e.HasTag("Creature"))) { _deliveryStop = "occupied route to " + purpose; yield break; }
                var door = contents.FirstOrDefault(e => e.GetPart<DoorPart>()?.IsClosed == true);
                if (door != null)
                {
                    if (!door.GetPart<DoorPart>().CanOperate(Player, Zone)) { _deliveryStop = "locked route to " + purpose; yield break; }
                    yield return Paid(WorldAction(door, DoorPart.OpenCommand), "local", "salt-delivery-open-door");
                    continue;
                }
                if (!Zone.CanPlaceFootprint(Player, next.x, next.y)) { _deliveryStop = "impassable route to " + purpose; yield break; }
                yield return Paid(Tap(Direction(next.x - At.X, next.y - At.Y)), "local", "salt-delivery-walk-" + purpose);
            }
            if (!PeatNear(target)) _deliveryStop = "walking budget reached for " + purpose;
        }

        InventoryAction[] DeliveryRows() => ((List<InventoryAction>)Field(_input.WorldActionMenuUI, "_actions")).ToArray();
        void DeliveryMenu(string purpose)
        {
            _observations.Add(new { phase = "salt-delivery-menu", purpose, target = _input.WorldActionMenuUI.SelectedTarget?.ID, tick = Tick,
                rows = DeliveryRows().Where(a => a.Name.StartsWith("RegionalRequest", StringComparison.Ordinal)).Select(a => new { a.Name, a.Display, a.Command, a.IsDisabled, a.DisabledReason, a.Hint }).ToArray() });
        }

        IEnumerator DeliveryAccept()
        {
            var seller = DeliveryGiver(); _deliverySeller = seller?.ID;
            yield return DeliveryApproach(seller, "merchant");
            if (_deliveryStop != null) yield break;
            yield return OpenWorldOwnerMenu(seller); DeliveryMenu("initial terms");
            if (!DeliveryRows().Any(a => a.Command == "RegionalRequest:read" && !a.IsDisabled)) { _deliveryStop = "no readable regional request"; yield return CloseNormal(); yield break; }
            yield return MenuAction("RegionalRequest:read"); yield return CloseNormal();
            _observations.Add(new { phase = "salt-delivery-request-text", seller = seller.ID, text = MessageLog.GetRecent(4) });
            yield return OpenWorldOwnerMenu(seller);
            if (!DeliveryRows().Any(a => a.Command == "RegionalRequest:accept" && !a.IsDisabled)) { _deliveryStop = "merchant did not offer acceptance"; yield return CloseNormal(); yield break; }
            yield return MenuAction("RegionalRequest:accept"); yield return CloseNormal();
            yield return OpenWorldOwnerMenu(seller); DeliveryMenu("accepted without parcel");
            yield return Capture("salt-delivery-terms"); yield return CloseNormal();
            if (seller.GetPart<RegionalRequestPart>().Accepted) Check("salt_delivery_offer", true);
            else _deliveryStop = "request acceptance failed";
            DeliveryObserve("accepted");
        }

        IEnumerator DeliveryRecover()
        {
            yield return TravelSurface(DeliveryField);
            var parcel = DeliveryLooseCargo();
            DeliveryObserve("field arrival");
            if (parcel?.GetPart<RegionalCargoPart>() == null || parcel.GetProperty(RegionalSituations.CargoInstance) != DeliveryJob)
            { _deliveryStop = "original sealed cargo absent"; yield break; }
            yield return DeliveryApproach(parcel, "parcel"); if (_deliveryStop != null) yield break;
            yield return OpenWorldOwnerMenu(parcel);
            if (!DeliveryRows().Any(a => a.Command == "Take" && !a.IsDisabled)) { _deliveryStop = "original parcel has no Take action"; yield return CloseNormal(); yield break; }
            _observations.Add(new { phase = "salt-delivery-field-source", id = parcel.ID, name = parcel.GetDisplayName(), parcel.BlueprintName,
                position = Zone.GetEntityPosition(parcel).ToString(), weight = parcel.GetPart<PhysicsPart>()?.Weight, ex = parcel.GetPart<ExaminablePart>()?.Text,
                hp = parcel.GetPart<DestructiblePart>()?.HP, localHp = Player.GetStatValue("Hitpoints"), threats = SaltNearbyThreats() });
            yield return Capture("salt-delivery-field-cargo");
            yield return Paid(MenuAction("Take"), "local", "salt-delivery-take-original");
            if (!Owns(Player, parcel) || DeliveryLooseCargo() != null || CountGraphId(DeliveryCargo) != 1) { _deliveryStop = "original parcel not transferred into player custody"; yield break; }
            Check("salt_delivery_original_cargo", true); DeliveryObserve("original carried");
        }

        IEnumerator DeliveryHandOver()
        {
            yield return TravelSurface(WellmeetCompositionPlan.ZoneID);
            var seller = DeliveryGiver(); yield return DeliveryApproach(seller, "return-merchant"); if (_deliveryStop != null) yield break;
            var guest = DeliveryIndependentGuest(); var request = seller.GetPart<RegionalRequestPart>();
            yield return OpenWorldOwnerMenu(seller); DeliveryMenu("ready with original");
            if (!DeliveryRows().Any(a => a.Command == "RegionalRequest:deliver" && !a.IsDisabled)) { _deliveryStop = "ready handover was not offered"; yield return CloseNormal(); yield break; }
            yield return Capture("salt-delivery-handover");
            int wallet = TradeSystem.GetDrams(Player), guestMoney = TradeSystem.GetDrams(guest), stock = DeliverySand(seller), clay = DeliveryClay(), tick = Tick;
            DeliveryObserve("immediately before handover");
            yield return MenuAction("RegionalRequest:deliver"); yield return CloseNormal();
            DeliveryObserve("immediately after handover");
            bool settled = request.Completed && !request.Accepted && Player.GetIntProperty(RegionalSituationNotes.CompletionKey(DeliveryJob)) == 1
                && Tick == tick && CountGraphId(DeliveryCargo) == 0 && DeliverySand(seller) == stock + 2 && DeliveryClay() == clay + 1
                && TradeSystem.GetDrams(Player) == wallet + 12 && TradeSystem.GetDrams(guest) == guestMoney;
            Check("salt_delivery_payment", settled);
            if (!settled) _deliveryStop = "material and currency settlement did not match the merchant’s handover";
        }

        IEnumerator SaltDeliveryJourney()
        {
            yield return LoadSaltCarrierFork();
            var guest = DeliveryIndependentGuest();
            bool fork = Tick == 1220 && Zone.ZoneID == SaltTown && Manager.WorldSeed == 65 && Player.GetStatValue("SP") == 3
                && Player.GetStatValue("Hitpoints") == 43 && TradeSystem.GetDrams(Player) == 75 && Packed("HealingTonic") == 2
                && EscortCanonical(guest) && !EscortMember(guest) && guest.GetPart<BrainPart>()?.PartyLeader == null && SaltState == ConcernConversation.State.Working;
            Check("salt_delivery_working_fork", fork); Require(fork, "the unchanged, untrained traveler and independent carrier at the authenticated Working fork");
            DeliveryObserve("original fork");
            yield return TravelSurface(WellmeetCompositionPlan.ZoneID);
            yield return DeliveryAccept();
            if (_deliveryStop == null) yield return DeliveryRecover();
            if (_deliveryStop == null) yield return DeliveryHandOver();
            bool revisit = false;
            if (_deliveryStop == null)
            {
                yield return TravelSurface(SaltTown); DeliveryObserve("return to independent salt-carrier");
                yield return TravelSurface(WellmeetCompositionPlan.ZoneID); var seller = DeliveryGiver();
                yield return DeliveryApproach(seller, "settled-merchant");
                if (_deliveryStop == null)
                {
                    yield return OpenWorldOwnerMenu(seller); DeliveryMenu("revisit after settlement");
                    revisit = seller.GetPart<RegionalRequestPart>().Completed && !DeliveryRows().Any(a => a.Command == "RegionalRequest:deliver" && !a.IsDisabled);
                    yield return CloseNormal();
                }
            }
            DeliveryObserve("final field state");
            if (_deliveryStop != null) { _notes.Add("Wellmeet delivery stopped: " + _deliveryStop); yield return Capture("salt-delivery-stopped"); }
            yield return SaltBank("delivery-outcome");
            string before = JsonConvert.SerializeObject(DeliveryState()); var former = Player;
            yield return Reload(former);
            bool reloaded = former != Player && before == JsonConvert.SerializeObject(DeliveryState()) && HashFile(SaveFile()) == _checkpointHash;
            Check("salt_delivery_saved_return", reloaded && revisit);
            DeliveryObserve("restored endpoint"); yield return Capture("salt-delivery-restored");
        }
    }
}

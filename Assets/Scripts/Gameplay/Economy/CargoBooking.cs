using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    internal sealed partial class FreightCircuit
    {
        internal static FreightCircuit InspectBox(CommercialQuote terms, OverworldZoneManager world, CargoRoute route)
        {
            if (terms?.Carrier == null || route == null || route.Loading != 0 || route.Counter <= 0
                || route.Counter >= route.Steps.Count - 1 || world == null) return null;
            var plan = new FreightCircuit(terms, route.Steps.Take(route.Counter + 1).ToArray(),
                route.Steps.Skip(route.Counter).ToArray(), null, 0, route);
            return plan.Current(world) ? plan : null;
        }

        // Local loading contract. A two-body journey must establish its own
        // feasible itinerary before this can be offered between settlements.
        internal static CommercialQuote InBox(CommercialQuote terms, Entity box, Entity principal)
        {
            if (terms == null || box == null || principal == null || terms.Carrier != null
                || terms.Source?.ID != terms.SourceID || terms.Seller?.ID != terms.SellerID
                || terms.Buyer?.ID != terms.BuyerID || terms.Worker?.ID != terms.WorkerID
                || terms.SourceCount != BarterDeal.Units(terms.Source)
                || terms.Signature != MerchantStockService.Key(terms.Seller, terms.Source)) return null;
            var carrier = new CargoBooking(terms.Worker, box, principal);
            var q = new CommercialQuote(terms.OrderID, terms.Purpose, terms.Seller, terms.Buyer, terms.Worker,
                terms.Source, terms.Units, terms.Retain, terms.Price, terms.Wage, terms.Deadline,
                terms.ForgeUntil, carrier);
            return q.Current(WorldClock.CurrentTick) ? q : null;
        }
    }

    // Immutable equipment selection. No inventory, title or prices live here.
    internal sealed class CargoBooking
    {
        internal readonly Entity Box;
        readonly Entity support, principal;
        readonly string boxID, supportID;
        readonly CargoAssignmentPart assignment;
        readonly Func<bool> sameEquipment;

        internal CargoBooking(Entity worker, Entity box, Entity principal)
        {
            Box = box;
            this.principal = principal;
            boxID = box.ID;
            support = box.GetPart<SledLoadPart>()?.Sled;
            supportID = support?.ID;
            sameEquipment = CargoFittingsPart.Snapshot(box);
            assignment = worker.GetPart<CargoAssignmentPart>();
        }

        internal bool Available(CommercialQuote q, int now)
        {
            if (!sameEquipment() || Box.ID != boxID || string.IsNullOrEmpty(boxID) || support?.ID != supportID
                || Box.GetPart<CargoPermitPart>()?.Principal != principal
                || support != null && support.GetPart<CargoPermitPart>()?.Principal != principal
                || !CargoAssignmentPart.AtBox(q.Worker, Box, support, loading: true)
                || q.Worker.GetPart<CargoAssignmentPart>() != assignment
                || !CommercialExchange.Beside(q.Worker, q.Seller)
                || !PublicCargoStoragePart.LooseGoods(q.Source)
                || !CargoAssignmentPart.Room(Box, q.Worker, (long)HandlingService.GetWeight(q.Source) * q.Units, 1))
                return false;

            if (assignment == null)
                return !Box.HasPart<CargoLeasePart>() && support?.HasPart<CargoLeasePart>() != true
                    && WorkerCalendarPart.Available(q.Worker, q.OrderID, q.BuyerID, now, q.Deadline);
            return assignment.Box == Box && assignment.Support == support && assignment.Bound
                && q.Deadline <= assignment.Until
                && WorkerCalendarPart.MayWork(q.Worker, assignment.DutyID, assignment.EmployerID, true)
                && !Box.Parts.Any(p => p is CargoSpacePart space && space.OrderID == q.OrderID);
        }

        internal bool Reserve(CommercialQuote q, CommercialOrderPart order, InventoryTransaction tx)
        {
            if (!tx.TryClaim(Box, q.Worker, "BookCargo")
                || support != null && !tx.TryClaim(support, q.Worker, "BookCargo")) return false;
            var duty = assignment;
            if (duty == null)
            {
                if (!WorkerCalendarPart.TryReserve(q.Worker, q.OrderID, q.BuyerID, WorldClock.CurrentTick, q.Deadline, tx))
                    return false;
                duty = new CargoAssignmentPart
                {
                    DutyID = q.OrderID, EmployerID = q.BuyerID, Box = Box, Support = support, Until = q.Deadline
                };
                tx.Do(() => q.Worker.AddPart(duty), () => q.Worker.RemovePart(duty));
                CargoLeasePart.Bind(Box, q.Worker, tx);
                if (support != null) CargoLeasePart.Bind(support, q.Worker, tx);
            }
            else if (!WorkerCalendarPart.TryUseClaim(q.Worker, duty.DutyID, duty.EmployerID, tx)) return false;
            order.ExternalBox = Box;
            order.DutyID = duty.DutyID;
            order.EmployerID = duty.EmployerID;
            var space = new CargoSpacePart
            {
                Buyer = q.Buyer, OrderID = q.OrderID, Pounds = checked(HandlingService.GetWeight(q.Source) * q.Units)
            };
            tx.Do(() => Box.AddPart(space), () => Box.RemovePart(space));
            tx.BeforeCommit(() => sameEquipment() && Box.ID == boxID && support?.ID == supportID
                && duty.ParentEntity == q.Worker && duty.Bound && order.ExternalBox == Box
                && CargoSpacePart.Find(order) == space && space.Pounds == InventoryPart.GetItemWeight(order.Cargo));
            return true;
        }
    }
}

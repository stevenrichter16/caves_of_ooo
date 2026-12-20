using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Equipment points back to the actual worker, including an idle interval
    // after delivery. A cargo grant alone never overrides this reservation.
    public sealed class CargoLeasePart : Part
    {
        public Entity Worker;
        internal static void Bind(Entity host, Entity worker, InventoryTransaction tx)
        {
            var lease = new CargoLeasePart { Worker = worker };
            tx.Do(() => host.AddPart(lease), () => host.RemovePart(lease));
        }
    }

    // A sealed commercial lot occupies one entry. The same entry changes
    // from reserved to occupied as soon as its real item moves into the box.
    public sealed class CargoSpacePart : Part
    {
        public Entity Buyer;
        public string OrderID;
        public int Pounds;

        internal static CargoSpacePart Find(CommercialOrderPart order)
        {
            var box = order.ExternalBox;
            CargoSpacePart found = null;
            if (box == null) return null;
            foreach (var p in box.Parts)
                if (p is CargoSpacePart claim && claim.OrderID == order.OrderID && claim.Buyer == order.Buyer)
                {
                    if (found != null || claim.ParentEntity != box) return null;
                    found = claim;
                }
            return found;
        }

        internal static bool Close(CommercialOrderPart order, InventoryTransaction tx)
        {
            var box = order.ExternalBox;
            if (box == null) return true;
            var space = Find(order);
            if (space == null || !tx.TryClaim(box, order.Worker, "FreeCargoSpace")) return false;
            tx.BeforeCommit(() => Find(order) == space);
            tx.ApplyAtCommit(() => box.RemovePart(space), () => box.AddPart(space));
            return true;
        }
    }

    /// <summary>The worker's equipment allocation. The calendar owns time,
    /// the box owns stock and each buyer keeps its own commercial receipt.</summary>
    public sealed class CargoAssignmentPart : Part, IRetainsWorker
    {
        public Entity Box, Support;
        public string DutyID, EmployerID;
        public int Until;
        bool releasing;

        bool IRetainsWorker.RetainsWorker(string workID, string ownerID) =>
            !releasing && DutyID == workID && EmployerID == ownerID;

        internal bool Bound => ParentEntity != null && ParentEntity.GetPart<CargoAssignmentPart>() == this
            && Box?.GetPart<CargoLeasePart>()?.Worker == ParentEntity
            && (Support == null || Support.GetPart<CargoLeasePart>()?.Worker == ParentEntity);

        internal static bool AtBox(Entity worker, Entity box, Entity support, bool loading)
        {
            if (worker == null || box == null || box.GetPart<ContainerPart>() is not { IsLocked: false } container
                || box.GetPart<PhysicsPart>() is not { Takeable: false, Solid: true }
                || box.HasPart<CargoWreckPart>() || box.HasPart<InstallationMarkerPart>() || box.HasPart<GuestLockerPart>()
                || box.HasPart<DeliveryStoragePart>() || box.HasPart<RentalPart>() || box.HasPart<InventoryPart>()
                || box.HasPart<ContainedLiquidSourcePart>() || SecondExplorationActions.Special(box)
                || !box.HasPart<PublicCargoStoragePart>() || !container.AllowsCleanAccess
                || !WorldResourceActions.Ground(box, worker.SpatialZone)
                || !CommercialExchange.Beside(worker, box)
                || DragSystem.IsDragging(worker) || DragSystem.IsBeingDragged(box)
                || !box.HasPart<CargoPermitPart>() || !CargoPermitPart.Granted(box, worker,
                    loading ? CargoUse.Deposit | CargoUse.Haul : CargoUse.Withdraw)) return false;
            // Legal unloading can rescue a stranded, overloaded box.
            if (!loading) return true;
            return CargoSledSupport.Sound(box) && box.GetPart<SledLoadPart>()?.Sled == support
                && (support == null || CargoSledSupport.Paired(box, support) && CargoSledSupport.Sound(support)
                    && support.HasPart<CargoPermitPart>() && CargoPermitPart.Granted(support, worker, CargoUse.Haul))
                && DragRules.CanDrag(worker, box) == DragVerdict.Ok;
        }

        internal static bool Room(Entity box, Entity worker, long extra, int slots)
        {
            var state = CargoCapacityRules.Measure(box, worker);
            if (!state.Fits || !state.CanHaul || extra < 0 || extra > state.Limit || slots < 0) return false;
            var contents = box.GetPart<ContainerPart>().Contents;
            foreach (var p in box.Parts)
            {
                if (p is not CargoSpacePart space) continue;
                var order = FreightStopsPart.Order(space.Buyer, space.OrderID);
                if (order == null || order.ExternalBox != box || order.Worker != worker || space.Pounds <= 0
                    || order.Phase is CommercialPhase.Accepted or CommercialPhase.Canceled) return false;
                if (order.Cargo != null && contents.Contains(order.Cargo))
                {
                    if (order.Cargo.GetPart<PhysicsPart>()?.InInventory != box
                        || InventoryPart.GetItemWeight(order.Cargo) != space.Pounds) return false;
                    continue;
                }
                if (order.Phase == CommercialPhase.InTransit) return false;
                extra += space.Pounds;
                slots++;
            }
            return slots <= state.FreeEntries && state.Used + extra <= state.Limit
                && state.Gross + extra <= DragRules.MaxDragWeight(worker);
        }

        internal static bool Ready(CommercialOrderPart order, bool loading)
        {
            var box = order.ExternalBox;
            var worker = order.Worker;
            var duty = worker?.GetPart<CargoAssignmentPart>();
            if (box == null || duty == null || !duty.Bound || duty.releasing || duty.Box != box
                || duty.DutyID != order.DutyID || duty.EmployerID != order.EmployerID
                || CargoSpacePart.Find(order) is not { } space || space.Pounds != InventoryPart.GetItemWeight(order.Cargo)
                || !AtBox(worker, box, duty.Support, loading)) return false;
            return !loading || Room(box, worker, 0, 0);
        }

        internal static bool Claim(CommercialOrderPart order, InventoryTransaction tx, bool loading)
        {
            if (!Ready(order, loading)) return false;
            var worker = order.Worker;
            var box = order.ExternalBox;
            var support = worker.GetPart<CargoAssignmentPart>().Support;
            if (!tx.TryClaim(worker, worker, "UseCarrier") || !tx.TryClaim(box, worker, "UseCarrier")
                || support != null && !tx.TryClaim(support, worker, "UseCarrier")
                || !tx.TryClaim(loading ? order.Seller : order.Buyer, worker, "UseCounter")) return false;
            var state = CargoFittingsPart.Snapshot(box);
            tx.BeforeCommit(() => state() && order.ExternalBox == box && Ready(order, loading));
            return true;
        }

        internal bool TryRelease(InventoryTransaction tx)
        {
            var worker = ParentEntity;
            bool Parked() => Bound && !Box.HasPart<CargoSpacePart>() && !DragSystem.IsDragging(worker)
                && !DragSystem.IsBeingDragged(Box) && (CommercialExchange.Beside(worker, Box)
                    || Box.SpatialZone == null && Box.GetPart<DestructiblePart>()?.Gone == true
                        && Box.GetPart<ContainerPart>()?.Contents.Count == 0)
                && (Support == null || CommercialExchange.Beside(worker, Support));
            if (tx == null || releasing || !Parked() || !tx.TryClaim(Box, worker, "ReleaseBox")
                || Support != null && !tx.TryClaim(Support, worker, "ReleaseSupport")) return false;
            tx.Do(() => releasing = true, () => releasing = false);
            if (!(worker.HasPart<JourneyPart>()
                ? JourneyPart.TryRelease(worker, DutyID, EmployerID, tx)
                : WorkerCalendarPart.TryRelease(worker, DutyID, EmployerID, tx))) return false;
            tx.BeforeCommit(Parked);
            var boxLease = Box.GetPart<CargoLeasePart>();
            var sledLease = Support?.GetPart<CargoLeasePart>();
            tx.ApplyAtCommit(() =>
            {
                Box.RemovePart(boxLease);
                Support?.RemovePart(sledLease);
                worker.RemovePart(this);
            }, () =>
            {
                worker.AddPart(this);
                Box.AddPart(boxLease);
                Support?.AddPart(sledLease);
            });
            return true;
        }
    }
}

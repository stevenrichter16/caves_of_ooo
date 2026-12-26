using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public enum LocalPorterPhase { Open, Booked, Carrying, Returning, Delivered, Cancelled, Failed }

    /// <summary>The fixed loading marker owns the work record and its actual escrow.</summary>
    public sealed class LocalPorterLedgerPart : Part, IInventoryActionReceiptOwner, IDescribeState, IDescribeUse, IMenuStatus
    {
        public override string Name => "LocalPorterLedger";
        public Entity Worker, Box, Shelf, Payer;
        public Entity FirstMeasure, SecondMeasure;
        public LocalPorterPhase Phase;
        public int Fare, OriginX, OriginY, ShelfX, ShelfY;
        public string OrderID, OrderZone, Manifest, Note;
        public BookedFreightWalk GuidedWalk;
        public RecordedRoute StandardTrace;
        // Saved by the retired faster option. Existing bookings finish as agreed.
        public List<int> FasterWalk;
        public int NextFasterStep;
        public Entity GritSupplyOwner;
        public string GritSupplyOrder;
        public const string HirePrefix = "LocalPorterHire:";
        private const string GuidedHirePrefix = "LocalPorterHireVia:";
        public const string CancelPrefix = "LocalPorterCancel:";
        private const string LeaveGritPrefix = "LocalPorterLeaveGrit:";
        private const string ReclaimGritPrefix = "LocalPorterReclaimGrit:";
        private const int DepartureFee = 1;
        [NonSerialized] private bool _acting;

        internal bool Active => Phase is LocalPorterPhase.Booked or LocalPorterPhase.Carrying or LocalPorterPhase.Returning;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 24;
        public bool OwnsInventoryReceipt(string command) => command != null
            && (command.StartsWith(HirePrefix, StringComparison.Ordinal) || command.StartsWith(GuidedHirePrefix, StringComparison.Ordinal)
                || command.StartsWith(CancelPrefix, StringComparison.Ordinal)
                || command.StartsWith(LeaveGritPrefix, StringComparison.Ordinal) || command.StartsWith(ReclaimGritPrefix, StringComparison.Ordinal));

        internal string PorterLine(Entity viewer, Zone zone)
        {
            if (!Active || !SiteCurrent(zone) || !EscrowCurrent() || Failure(zone)
                || Phase == LocalPorterPhase.Carrying && !StaticShelf(zone)) return null;
            var shipment = Shipment;
            if (shipment == null ? viewer != Payer : !shipment.HasAgreement(this) || !shipment.MatchesCargo(Box)) return null;

            string destination = shipment == null ? "the receiving shelf" : "the wayside kitchen";
            string load = Phase switch
            {
                LocalPorterPhase.Booked => $"Waiting to pick up the clay box for {destination}.",
                LocalPorterPhase.Returning => "Returning the clay box to the loading marker.",
                _ => $"Carrying the clay box to {destination}."
            };
            return viewer == Payer ? $"{load} {TradeSystem.GetDrams(ParentEntity)} drams held at the marker." : load;
        }

        public string DescribeState(DescribeContext context)
        {
            var shipment = Shipment;
            string agreement = shipment?.DescribeState(context);
            if (agreement != null) return agreement;
            if (Active && context.Viewer != Payer)
                return shipment == null ? "The porter has a delivery booked." : "The porter is carrying out a delivery to the wayside kitchen.";
            string supply = DescribeGritSupply(context.Viewer);
            if (!Active) return (Note ?? (shipment != null ? "A box of lining clay waits for the wayside kitchen."
                : $"Pack {DeliveryStoragePart.ParcelMeasureText(Shelf, context.Zone)} measures of clay and set the box at this loading marker. Manual carrying remains free.")) + supply;
            int held = Phase == LocalPorterPhase.Booked ? Fare : Fare - DepartureFee;
            string status = Phase switch
            {
                LocalPorterPhase.Booked => "The packed box is waiting for pickup.",
                LocalPorterPhase.Returning => "The porter is returning the box.",
                _ => "The porter has the packed box."
            };
            string course = Phase == LocalPorterPhase.Returning ? "" : GuidedWalk != null
                ? $" Walk booked via {GuidedWalk.Route.Name}." : FasterWalk != null ? " Earlier walk booked." : "";
            return (status + $" {held} drams held here." + course + " " + Note).TrimEnd() + supply;
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            // Only quote at the selected marker. A carried box or an old agreement
            // is not evidence of a walk the porter can make now.
            if (context.Owner != ParentEntity || context.Viewer?.HasTag("Player") != true
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell)
                || !Offer(context.Viewer, context.Zone, out var quote, out _))
            {
                lines.Add(DescribeState(context));
                return;
            }

            string distance = quote.Steps.Count == 1 ? "1 step" : $"{quote.Steps.Count} steps";
            lines.Add($"Standard route, {distance} for {quote.Fare} drams.");
            lines.Add("Porters walk around you. Try another spot.");
            lines.Add("Carry loose clay yourself for free.");
            if (!string.IsNullOrEmpty(Note)) lines.Add(Note);
            string supply = DescribeGritSupply(context.Viewer);
            if (supply.Length != 0) lines.Add(supply.TrimStart());
        }

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (context.Owner != ParentEntity || Shipment != null || Role == null || Box == null || Shelf == null) return;
            guide.How.Add($"Carry one measure at a time or both loose without a fee. To hire the porter, pack {DeliveryStoragePart.ParcelMeasureText(Shelf, context.Zone)} measures into the box and bring it here.");
            guide.Limits.Add("A shorter clear walk can lower the next fare. The hire quote includes the current route and the weight of the packed box.");
            guide.Limits.Add("The walking estimate uses the porter's pace with the box and counts time in normal-speed turns. Pickup, handover and interruptions take extra time.");
            guide.How.Add("Use the Route Journal to record a walk from near the porter to beside the receiving shelf. Book it at the marker while the way is clear.");
            guide.Limits.Add("The porter can offer a remembered walk after completing the same standard delivery twice.");
            guide.Limits.Add("Hard pack room is the space left in your pack. WT shows your load against the lower of your pack and walking limits.");
            guide.Limits.Add("The porter earns one dram at pickup and the rest on receipt. If the parcel returns, you get the remaining fare back.");
            guide.Limits.Add("The porter pauses while you are away from this area. The order stays booked.");
        }

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (e.ID == "GetInventoryActions" && Shipment == null && AtPost(actor, zone))
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                AddGritSupplyActions(actor, zone, actions);
                if (Active)
                {
                    if (actor == Payer && Phase != LocalPorterPhase.Returning)
                        actions?.AddActionWithHint("Cancel delivery", "cancel delivery", CancelPrefix + OrderID,
                            "Before pickup the whole fare returns. After pickup the porter returns the box and keeps one dram.", 'x', 50, time: ActionTime.Free);
                }
                else if (Offer(actor, zone, out var quote, out var refusal))
                {
                    actions?.AddActionWithHint("Hire porter", QuoteTitle(quote), OfferKey(actor, zone, quote, OrderID),
                        HireHint(actor, quote), 'h', 50, time: ActionTime.OneAction);
                    if (actions != null)
                        foreach (var choice in GuidedChoices(actor, zone, quote, OrderID))
                        {
                            string route = choice.source == "saved" ? $"saved route: {choice.walk.Route.Name}" : "remembered route";
                            actions.AddActionWithHint("Hire porter via walk",
                                $"hire porter ({choice.quote.Fare} drams) — {route}",
                                choice.key, HireHint(actor, choice.quote) + $" About {choice.quote.ClearWalkingTurns} walking turns.",
                                '\0', 49, time: ActionTime.OneAction);
                        }
                }
                else
                    actions?.AddDisabled("Hire porter", "hire porter", "porter-unavailable", refusal, 'h', 50);
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            bool accepted = tx != null && AtPost(actor, zone) && (command switch
            {
                _ when command.StartsWith(CancelPrefix, StringComparison.Ordinal) =>
                    Active && actor == Payer && command == CancelPrefix + OrderID && RequestCancel(zone, tx),
                _ when command.StartsWith(LeaveGritPrefix, StringComparison.Ordinal) =>
                    ChangeGritSupply(actor, zone, command, tx, reclaim: false),
                _ when command.StartsWith(ReclaimGritPrefix, StringComparison.Ordinal) =>
                    ChangeGritSupply(actor, zone, command, tx, reclaim: true),
                _ => Shipment == null && Book(actor, zone, command, tx)
            });
            e.Handled = accepted;
            return !accepted;
        }

        internal bool TryBookShipment(LocalShipmentSponsorPart sender, Zone zone)
        {
            var actor = sender?.ParentEntity;
            var shipment = Shipment;
            if (sender?.Ledger != ParentEntity || actor?.GetPart<LocalShipmentSponsorPart>() != sender
                || actor == null || actor.HasTag("Player") || shipment?.Sponsor != actor
                || !Offer(actor, zone, out var quote, out _, shipment)) return false;
            return Execute(zone, (z, tx) => Book(actor, z, OfferKey(actor, z, quote, OrderID), tx, shipment));
        }

        private bool Book(Entity actor, Zone zone, string command, InventoryTransaction tx, LocalShipmentReceiverPart shipment = null)
        {
            string priorOrderID = OrderID;
            if (!Offer(actor, zone, out var quote, out _, shipment)
                || !MatchOffer(actor, zone, command, priorOrderID, ref quote, out var walk) || !Claim(tx, actor)) return false;
            var initialMark = shipment == null ? null : Box.GetPart<LocalPorterReservationPart>();
            var mark = initialMark ?? new LocalPorterReservationPart { Ledger = ParentEntity };
            string newOrderID = Guid.NewGuid().ToString("N");
            if (shipment != null && !shipment.TryStageAgreement(newOrderID, quote.Steps.Count, tx)) return false;
            var cargo = Box.GetPart<ContainerPart>().Contents;
            var priorPhase = Phase;
            string priorNote = Note;
            int priorFare = Fare;
            var origin = zone.GetEntityCell(Box);
            var destination = zone.GetEntityCell(Shelf);
            tx.Do(() =>
            {
                OriginX = origin.X; OriginY = origin.Y; ShelfX = destination.X; ShelfY = destination.Y;
                OrderZone = zone.ZoneID; OrderID = newOrderID; Fare = quote.Fare; Payer = actor;
                FirstMeasure = cargo[0]; SecondMeasure = cargo.Count == 2 ? cargo[1] : null;
                Manifest = CargoText();
                Phase = LocalPorterPhase.Booked; Note = null;
                GuidedWalk = walk;
                mark.OrderID = newOrderID;
                if (initialMark == null) Box.AddPart(mark);
            }, () =>
            {
                if (initialMark == null && mark.ParentEntity == Box) Box.RemovePart(mark);
                mark.OrderID = null;
                ClearActiveOrder(priorPhase, priorNote);
                OrderID = priorOrderID;
                Fare = priorFare;
            });
            tx.DeferCurrencyTransfer(actor, ParentEntity, quote.Fare);
            tx.BeforeCommit(() => Shipment == shipment && AtPost(actor, zone) && AtSource(zone) && StaticShelf(zone)
                && Reserved(zone) && EmptyShelf() && Role?.TryQuote(actor, Box, Shelf, zone, out var current, out _) == true
                && MatchOffer(actor, zone, command, priorOrderID, ref current, out _) && TradeSystem.GetDrams(ParentEntity) == 0);
            RecordAfterCommit(tx, "PorterBooked", actor, ParentEntity, quote.Fare, quoteSteps: quote.Steps.Count,
                loadedWeight: quote.LoadedWeight, looseWeight: quote.LooseWeight);
            tx.AfterCommit(() =>
            {
                if (shipment == null) MessageLog.Add($"Delivery booked for {quote.Fare} drams. The box stays here until pickup.");
                else if (zone.GetEntityCell(ParentEntity)?.IsVisible == true)
                    MessageLog.Add($"{actor.GetDisplayName()} hires a porter for the kitchen's clay.");
            });
            return true;
        }

        private bool RequestCancel(Zone zone, InventoryTransaction tx)
        {
            if (Phase == LocalPorterPhase.Booked) return Close(zone, tx, LocalPorterPhase.Cancelled, "The booking was cancelled.");
            return RequestReturn(tx, "The porter will return the box to the loading marker.");
        }

        private bool RequestReturn(InventoryTransaction tx, string message)
        {
            if (Phase != LocalPorterPhase.Carrying || !Claim(tx, Payer) || !EscrowCurrent()) return false;
            string prior = Note;
            tx.Do(() => { Phase = LocalPorterPhase.Returning; Note = message; },
                () => { Phase = LocalPorterPhase.Carrying; Note = prior; });
            RecordAfterCommit(tx, "PorterReturning", Worker, null, Fare - DepartureFee);
            return true;
        }

        /// <summary>One normal worker action. A pause yields control to the worker's idle and survival behavior.</summary>
        public bool TryAct(Zone zone)
        {
            if (_acting) return false;
            _acting = true;
            try { return ActOnce(zone); }
            finally { _acting = false; }
        }

        private bool ActOnce(Zone zone)
        {
            if (!Active || !SiteCurrent(zone) || !EscrowCurrent()) return false;
            if (Failure(zone))
                return Execute(zone, (z, tx) => Close(z, tx, LocalPorterPhase.Failed, "Delivery stopped. Any surviving box stays where it is."));
            if (Phase == LocalPorterPhase.Carrying && !StaticShelf(zone))
                return Execute(zone, (_, tx) => RequestReturn(tx, "The shelf is gone. The porter is bringing the box back."));
            if (Role?.Available(Worker, zone) != true) return Pause("The porter has paused for safety.");
            if (PorterMealCache.TryEat(Worker, Payer, zone)) return true;
            if (Phase == LocalPorterPhase.Booked)
                return Execute(zone, Load);

            var target = Phase == LocalPorterPhase.Returning ? ParentEntity : Shelf;
            if (!Role.Fits(Worker, Box, alreadyCarried: true, out _, Shelf)) return Pause("The loaded box is too heavy.");
            if (Phase == LocalPorterPhase.Carrying && !EmptyShelf()) return Pause("The receiving shelf is full or locked.");
            string order = OrderID;
            var here = zone.GetEntityCell(Worker);
            var phase = Phase;
            if (phase == LocalPorterPhase.Carrying && GuidedWalk is { } agreed)
            {
                var result = agreed.Advance(Worker, zone, nextCell => TryPorterStep(zone, nextCell, here, phase, order,
                    () => GuidedWalk == agreed));
                return result switch
                {
                    FreightWalkResult.Stepped => true,
                    FreightWalkResult.LegComplete => SpatialQuery.Distance(zone, Worker, target) <= 1 && Execute(zone, Deliver),
                    _ => TryUseGritSupply(zone, agreed) || Pause("The porter is waiting for the booked walk to clear.")
                };
            }
            var walk = phase == LocalPorterPhase.Carrying ? FasterWalk : null;
            int index = NextFasterStep;
            Cell next;
            if (walk != null)
            {
                if (index < 1 || index > walk.Count || here != WalkCell(zone, walk[index - 1]))
                    return Pause("The porter is away from the booked walk.");
                if (index == walk.Count)
                    return SpatialQuery.Distance(zone, Worker, target) <= 1 && Execute(zone, Deliver);
                next = WalkCell(zone, walk[index]);
                if (next == null || Math.Abs(next.X - here.X) + Math.Abs(next.Y - here.Y) != 1
                    || !LocalPorterPart.ClearStep(Worker, zone, next))
                    return Pause("The porter is waiting for the next step on the booked walk to clear.");
            }
            else
            {
                if (SpatialQuery.Distance(zone, Worker, target) <= 1)
                    return Execute(zone, phase == LocalPorterPhase.Returning ? ReturnBox : Deliver);
                var route = LocalPorterPart.Route(Worker, target, zone);
                if (route == null || route.Count == 0)
                    return TryUseGritSupply(zone) || Pause("The walking route is blocked.");
                next = route[0];
            }
            if (!TryPorterStep(zone, next, here, phase, order,
                () => walk == null || FasterWalk == walk && NextFasterStep == index)) return false;
            if (OrderID != order || Phase != phase || phase != LocalPorterPhase.Carrying) return true;
            if (walk != null && FasterWalk == walk && NextFasterStep == index && zone.GetEntityCell(Worker) == next)
                NextFasterStep++;
            if (walk == null) TraceStandardStep(zone, here, next);
            return true;
        }

        private bool TryPorterStep(Zone zone, Cell next, Cell here, LocalPorterPhase phase, string order, Func<bool> routeCurrent)
        {
            bool moved = MovementSystem.TryMoveChecked(Worker, zone, next.X - here.X, next.Y - here.Y,
                () => Phase == phase && OrderID == order && zone.GetEntityCell(Worker) == here && SiteCurrent(zone)
                    && routeCurrent()
                    && (phase == LocalPorterPhase.Returning || StaticShelf(zone)) && Reserved(zone) && Carrying(zone)
                    && Role?.Available(Worker, zone) == true && Role.Fits(Worker, Box, alreadyCarried: true, out _, Shelf)
                    && LocalPorterPart.ClearStep(Worker, zone, next));
            if (OrderID == order && Phase == phase)
            {
                if (!moved) return Pause("The porter could not take the next step.");
                Note = null;
            }
            return moved;
        }

        private void TraceStandardStep(Zone zone, Cell previous, Cell next)
        {
            if (StandardTrace?.Points is not { Count: > 0 } points) return;
            if (points.Count > LocalPorterPart.MaximumSteps || zone.GetEntityCell(Worker) != next
                || !TraceEndsAt(zone, previous))
                StandardTrace = null;
            else points.Add(TracePoint(zone, next, RouteFootfallKind.Walk));
        }

        private bool TraceEndsAt(Zone zone, Cell cell)
            => cell != null && StandardTrace?.Points?.LastOrDefault() is { } end
                && (end.ZoneId, end.X, end.Y) == (zone.ZoneID, cell.X, cell.Y);

        private static RecordedRoutePoint TracePoint(Zone zone, Cell cell, RouteFootfallKind kind)
            => new RecordedRoutePoint { ZoneId = zone.ZoneID, X = cell.X, Y = cell.Y, Kind = kind };

        private bool HasSupplyPost(Zone zone) => zone?.ZoneID == GleanersDistrict.SurfaceID
            && ParentEntity.BlueprintName == "GleanersLoadingMarker" && Shipment == null;

        // A private compartment on this fixed public post. The marker has no
        // generic container actions and this pack is separate from the parcel.
        private Entity SupplyUnit => ParentEntity?.GetPart<InventoryPart>()?.Objects is { Count: 1 } items ? items[0] : null;

        private string DescribeGritSupply(Entity viewer)
        {
            if (GritSupplyOwner == null || GritSupplyOwner != viewer) return "";
            if (SupplyUnit != null)
                return (Phase is LocalPorterPhase.Booked or LocalPorterPhase.Carrying) && GritSupplyOrder == OrderID
                    ? " One grit is ready at the post." : " One unused grit can be taken back.";
            return GritSupplyOrder == OrderID ? " The porter used the grit left at the post." : "";
        }

        private bool MayLeaveGrit(Entity actor, Zone zone) => actor?.HasTag("Player") == true
            && HasSupplyPost(zone) && AtPost(actor, zone) && actor == Payer && EscrowCurrent()
            && (Phase is LocalPorterPhase.Booked or LocalPorterPhase.Carrying)
            && GritSupplyOrder != OrderID
            && (ParentEntity.GetPart<InventoryPart>() is not { } supply || supply.Objects.Count == 0 && supply.EquippedItems.Count == 0);

        private Entity OfferedGrit(Entity actor, Zone zone)
        {
            if (!MayLeaveGrit(actor, zone)) return null;
            var pack = actor.GetPart<InventoryPart>();
            return pack?.Objects.FirstOrDefault(item => pack.CanConsumeOne(item) && WorldResourceActions.Carried(actor, item, false)
                && !LocalPorterReservationPart.Blocks(item)
                && item.GetPart<GritMaterialPart>()?.IsUsableMaterial() == true);
        }

        private string GritSupplyKey(Entity actor, Entity unit, bool reclaim) =>
            (reclaim ? ReclaimGritPrefix : LeaveGritPrefix) + actor.ID + ":" + (reclaim ? GritSupplyOrder : OrderID)
                + ":" + unit.ID + ":" + (unit.GetPart<StackerPart>()?.StackCount ?? 1);

        private void AddGritSupplyActions(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !HasSupplyPost(zone)) return;
            if (OfferedGrit(actor, zone) is { } grit)
                actions.AddActionWithHint("LeavePorterGrit", "leave one grit for this delivery", GritSupplyKey(actor, grit, false),
                    "The loaded porter can use it at a blocked slippery step beside this post. Take it back if unused.",
                    '\0', 52, time: ActionTime.Free);
            if (actor == GritSupplyOwner && SupplyUnit is { } stock)
                actions.AddActionWithHint("ReclaimPorterGrit", "take back unused grit", GritSupplyKey(actor, stock, true),
                    "Return the grit to your pack and cancel permission to use it.", '\0', 52, time: ActionTime.Free);
        }

        private bool ChangeGritSupply(Entity actor, Zone zone, string command, InventoryTransaction tx, bool reclaim)
        {
            if (!HasSupplyPost(zone)) return false;
            var unit = reclaim ? (actor == GritSupplyOwner ? SupplyUnit : null) : OfferedGrit(actor, zone);
            var pack = actor.GetPart<InventoryPart>();
            if (unit == null || pack == null || GritSupplyKey(actor, unit, reclaim) != command
                || !tx.TryClaim(ParentEntity, actor, command) || !tx.TryClaim(unit, actor, command)) return false;
            var storage = ParentEntity.GetPart<InventoryPart>();
            if (storage == null)
            {
                storage = new InventoryPart();
                tx.Do(() => ParentEntity.AddPart(storage), () =>
                {
                    if (storage.Objects.Count == 0 && storage.EquippedItems.Count == 0) ParentEntity.RemovePart(storage);
                });
            }
            string order = OrderID;
            if (!reclaim && unit.GetPart<StackerPart>()?.StackCount > 1)
            {
                var split = new SeparateOneCommand(unit);
                if (!split.Execute(new InventoryContext(actor, zone), tx).Success || split.SeparatedItem == null) return false;
                unit = split.SeparatedItem;
            }
            var from = reclaim ? storage : pack;
            var to = reclaim ? pack : storage;
            var source = InventoryTransferSnapshot.Capture(from);
            var destination = InventoryTransferSnapshot.Capture(to, unit);
            tx.Do(null, source.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => from.RemoveObject(unit))
                || !destination.Apply(() => reclaim ? to.AddCraftedUnitWithinCapacity(unit, out _) : to.AddRetrievedObject(unit))
                || !destination.ClaimChanges(tx, actor, command)) return false;
            source.WatchChangedOwners(tx);
            destination.WatchChangedOwners(tx);
            var priorOwner = GritSupplyOwner;
            string priorOrder = GritSupplyOrder;
            tx.Do(() => { GritSupplyOwner = reclaim ? null : actor; GritSupplyOrder = reclaim ? null : order; },
                () => { GritSupplyOwner = priorOwner; GritSupplyOrder = priorOrder; });
            tx.BeforeCommit(() => HasSupplyPost(zone) && AtPost(actor, zone) && ParentEntity.GetPart<InventoryPart>() == storage
                && actor.GetPart<InventoryPart>() == pack && (reclaim ? SupplyUnit == null && GritSupplyOwner == null
                    : GritSupplyOwner == actor && GritSupplyOrder == order && OrderID == order && Payer == actor
                        && (Phase is LocalPorterPhase.Booked or LocalPorterPhase.Carrying) && EscrowCurrent() && SupplyUnit == unit));
            tx.AfterCommit(() => MessageLog.Add(reclaim ? "You take back the unused grit." : "You leave one grit for this delivery."));
            return true;
        }

        // A booked walk keeps its own course: the grit must open that course,
        // not merely some other way to the shelf.
        private bool TryUseGritSupply(Zone zone, BookedFreightWalk booked = null)
        {
            var worker = Worker;
            var payer = Payer;
            var here = zone.GetEntityCell(worker);
            var storage = ParentEntity.GetPart<InventoryPart>();
            string order = OrderID;
            var unit = SupplyUnit;
            if (Phase != LocalPorterPhase.Carrying || !HasSupplyPost(zone) || here == null || payer == null
                || order != GritSupplyOrder || GritSupplyOwner != payer || unit?.GetPart<GritMaterialPart>() is not { } grit
                || SpatialQuery.Distance(zone, worker, ParentEntity) > 1) return false;
            var steps = new List<Cell>();
            foreach (var (dx, dy) in LocalPorterPart.ApproachDirections)
            {
                var near = zone.GetCell(here.X + dx, here.Y + dy);
                steps.Insert(booked?.IsNextPoint(near) == true ? 0 : steps.Count, near);
            }
            foreach (var step in steps)
            {
                if (!LocalPorterPart.CanOpenStepWithGrit(worker, zone, step, Shelf)) continue;
                bool Current() => HasSupplyPost(zone) && SiteCurrent(zone) && Worker == worker && Payer == payer
                    && OrderID == order && GritSupplyOrder == order && GritSupplyOwner == payer
                    && ParentEntity.GetPart<InventoryPart>() == storage && zone.GetEntityCell(worker) == here
                    && SpatialQuery.Distance(zone, worker, ParentEntity) <= 1 && Phase == LocalPorterPhase.Carrying
                    && StaticShelf(zone) && EmptyShelf() && EscrowCurrent() && Reserved(zone) && Carrying(zone)
                    && Role?.Available(worker, zone) == true && Role.Fits(worker, Box, alreadyCarried: true, out _, Shelf);
                return Execute(zone, (_, tx) =>
                {
                    if (!Current() || SupplyUnit != unit || !Claim(tx, worker)
                        || !grit.TryApplyFrom(worker, ParentEntity, zone, step, tx, Current,
                            () => SupplyUnit == null && (booked != null
                                ? GuidedWalk == booked && booked.NextStep(worker, zone) == step
                                : LocalPorterPart.Route(worker, Shelf, zone) is { Count: > 0 } path && path[0] == step))) return false;
                    tx.AfterCommit(() =>
                    {
                        Note = null;
                        Diag.Record("ai", "PorterGritStopUsed", worker, ParentEntity,
                            new { order, item = unit.ID, box = Box.ID, step.X, step.Y });
                        if (here.IsVisible) MessageLog.Add($"{worker.GetDisplayName()} takes the grit from the post and scatters it on the slick ground.");
                    });
                    return true;
                });
            }
            return false;
        }

        private bool Load(Zone zone, InventoryTransaction tx)
        {
            if (!LoadCurrent(zone) || !Claim(tx, Worker)) return false;
            if (!PickupEvent(Worker, "BeforePickup") || !LoadCurrent(zone)
                || !PickupEvent(Box, "BeforeBeingPickedUp") || !LoadCurrent(zone)) return false;

            var box = Box;
            var inventory = Worker.GetPart<InventoryPart>();
            var snapshot = InventoryTransferSnapshot.Capture(inventory, box);
            var source = zone.GetEntityCell(box);
            if (!zone.RemoveEntity(box)) return false;
            tx.Do(null, () =>
            {
                if (box.SpatialZone == null && box.GetPart<PhysicsPart>()?.InInventory == null)
                    zone.AddEntity(box, source.X, source.Y);
            });
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => inventory.AddRetrievedObject(box))) return false;
            var originalTrace = StandardTrace;
            var trace = GuidedWalk == null && FasterWalk == null ? new RecordedRoute
            {
                Name = "remembered walk",
                Points = { TracePoint(zone, zone.GetEntityCell(Worker), RouteFootfallKind.Start) }
            } : null;
            tx.Do(() => { Phase = LocalPorterPhase.Carrying; Note = null; StandardTrace = trace; },
                () => { Phase = LocalPorterPhase.Booked; StandardTrace = originalTrace; });
            tx.DeferCurrencyTransfer(ParentEntity, Worker, DepartureFee);
            tx.BeforeCommit(() => SiteCurrent(zone) && Reserved(zone) && Carrying(zone));
            RecordAfterCommit(tx, "PorterPickedUp", Worker, Worker, Fare - DepartureFee, transfer: DepartureFee);
            tx.AfterCommit(() =>
            {
                VisibleNote(zone, $"{Worker.GetDisplayName()} takes the packed clay box.");
                PickupEvent(box, "Taken");
                PickupEvent(Worker, "AfterPickup");
            });
            return true;
        }

        private bool Deliver(Zone zone, InventoryTransaction tx)
        {
            if (Phase != LocalPorterPhase.Carrying || !Reserved(zone) || !Carrying(zone)
                || !StaticShelf(zone) || !EmptyShelf() || !Claim(tx, Worker)) return false;
            var mark = Box.GetPart<LocalPorterReservationPart>();
            var shipment = Shipment;
            if (shipment != null && !shipment.MatchesCargo(Box)) return false;
            tx.Do(() => Box.RemovePart(mark), () => Box.AddPart(mark));
            var context = new InventoryContext(Worker, zone);
            var command = new PutInContainerCommand(Shelf, Box);
            if (!command.Validate(context).IsValid || !command.Execute(context, tx).Success) return false;
            if (shipment != null) tx.Do(() => Box.AddPart(mark), () => Box.RemovePart(mark));
            tx.BeforeCommit(() => Shipment == shipment && StaticShelf(zone) && CargoCurrent(zone) && Shelf.GetPart<ContainerPart>().Contents.Count == 1
                && Shelf.GetPart<ContainerPart>().Contents[0] == Box && Box.GetPart<PhysicsPart>()?.InInventory == Shelf);
            return Close(zone, tx, LocalPorterPhase.Delivered, "The box reached the receiving shelf. The porter has been paid.");
        }

        private bool ReturnBox(Zone zone, InventoryTransaction tx)
        {
            if (Phase != LocalPorterPhase.Returning || !Reserved(zone) || !Carrying(zone) || !Claim(tx, Worker)) return false;
            var snapshot = InventoryTransferSnapshot.Capture(Worker.GetPart<InventoryPart>());
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => Worker.GetPart<InventoryPart>().RemoveObject(Box))) return false;
            if (!zone.AddEntity(Box, OriginX, OriginY)) return false;
            tx.Do(null, () => { if (Box.SpatialZone == zone) zone.RemoveEntity(Box); });
            tx.BeforeCommit(() => SiteCurrent(zone) && AtSource(zone) && CargoCurrent(zone));
            return Close(zone, tx, LocalPorterPhase.Cancelled, "The same box returned to the loading marker. One dram was earned at pickup.");
        }

        private bool Close(Zone zone, InventoryTransaction tx, LocalPorterPhase result, string message)
        {
            if (!Active || !SiteCurrent(zone) || !EscrowCurrent() || !Claim(tx, Payer)) return false;
            int refund = TradeSystem.GetDrams(ParentEntity);
            var mark = Box?.GetPart<LocalPorterReservationPart>();
            var shipment = Shipment;
            if (mark?.Ledger == ParentEntity && mark.OrderID == OrderID && (result != LocalPorterPhase.Delivered || shipment == null))
                tx.Do(() => Box.RemovePart(mark), () => Box.AddPart(mark));
            var oldPhase = Phase;
            var oldNote = Note;
            var closingOrder = OrderID;
            var customer = Payer;
            if (result == LocalPorterPhase.Delivered && shipment == null && ParentEntity.BlueprintName == "GleanersLoadingMarker")
                tx.AfterCommit(() => GuidedLesson.Accomplish(customer, GuidedLesson.Freight));
            var recipient = result == LocalPorterPhase.Delivered ? Worker : Payer;
            bool publicFailureNotice = Payer.HasTag("Player") && result != LocalPorterPhase.Delivered;
            if (result is LocalPorterPhase.Delivered or LocalPorterPhase.Cancelled)
                shipment?.StageCaseClosure(this, result == LocalPorterPhase.Delivered, tx);
            tx.DeferCurrencyTransfer(ParentEntity, recipient, refund);
            tx.Do(() => { Phase = result; Note = message; }, () => { Phase = oldPhase; Note = oldNote; });
            RecordAfterCommit(tx, "PorterSettled", Worker, recipient, 0, transfer: refund);
            tx.AfterCommit(() =>
            {
                if (OrderID == closingOrder && Phase == result)
                {
                    if (result == LocalPorterPhase.Delivered && TraceEndsAt(zone, zone.GetEntityCell(Worker)))
                        Role?.RememberStandardDelivery(ParentEntity, Shelf, zone, StandardTrace);
                    ClearActiveOrder(result, message);
                }
                if (publicFailureNotice || Visible(zone)) MessageLog.Add(message);
            });
            return true;
        }

        private bool Pause(string reason)
        {
            if (Note == reason) return false;
            Note = reason;
            if (Diag.IsChannelEnabled("ai"))
                Diag.Record("ai", "PorterPaused", Worker, Box, Evidence(null, TradeSystem.GetDrams(ParentEntity), reason: reason));
            return false;
        }

        private void RecordAfterCommit(InventoryTransaction tx, string kind, Entity actor, Entity recipient, int escrow,
            int? quoteSteps = null, int? loadedWeight = null, int? looseWeight = null, int? transfer = null)
        {
            if (!Diag.IsChannelEnabled("ai")) return;
            var target = Box;
            object evidence = Evidence(recipient, escrow, quoteSteps, loadedWeight, looseWeight, transfer);
            tx.AfterCommit(() => Diag.Record("ai", kind, actor, target, evidence));
        }

        private object Evidence(Entity recipient, int escrow, int? quoteSteps = null, int? loadedWeight = null,
            int? looseWeight = null, int? transfer = null, string reason = null) => new
        {
            orderId = OrderID, zoneId = OrderZone, markerId = ParentEntity.ID, boxId = Box?.ID, shelfId = Shelf?.ID,
            payerId = Payer?.ID, workerId = Worker?.ID, phase = Phase.ToString(), bookedCargo = Manifest,
            holderId = Box?.GetPart<PhysicsPart>()?.InInventory?.ID, ground = Box?.SpatialZone?.ZoneID,
            fare = Fare, escrow, quoteSteps, loadedWeight, looseWeight, transfer,
            recipientId = recipient?.ID, reason
        };

        public static void Reconcile(Entity player, Zone zone)
        {
            if (player?.HasTag("Player") != true || zone == null) return;
            foreach (var owner in zone.GetReadOnlyEntitiesWithPart<LocalPorterLedgerPart>())
            {
                var ledger = owner.GetPart<LocalPorterLedgerPart>();
                if (ledger is { Active: true } && ledger.SiteCurrent(zone) && ledger.Failure(zone))
                    ledger.Execute(zone, (z, tx) => ledger.Close(z, tx, LocalPorterPhase.Failed,
                        "Delivery stopped. Any surviving box stays where it is."));
                else if (ledger?.Phase is LocalPorterPhase.Delivered or LocalPorterPhase.Failed)
                    ledger.Shipment?.TryStock(zone);
                ledger?.Shipment?.ObserveOverdue(ledger, zone);
            }
        }

        internal bool TryLessonQuote(Entity actor, Zone zone, out LocalPorterQuote quote, out string refusal)
            => Offer(actor, zone, out quote, out refusal);

        private bool Offer(Entity actor, Zone zone, out LocalPorterQuote quote, out string refusal, LocalShipmentReceiverPart shipment = null)
        {
            quote = default;
            refusal = "Set the packed clay box at this loading marker.";
            return !Active && AtPost(actor, zone) && TradeSystem.GetDrams(ParentEntity) == 0 && Shipment == shipment
                && (shipment == null ? !LocalPorterReservationPart.Blocks(Box) : CanOfferShipment(actor, zone, shipment))
                && WorldResourceActions.Ground(Box, zone)
                && zone.GetEntityCell(Box) == zone.GetEntityCell(ParentEntity)
                && Role?.TryQuote(actor, Box, Shelf, zone, out quote, out refusal) == true;
        }

        private bool CanOfferShipment(Entity actor, Zone zone, LocalShipmentReceiverPart shipment) =>
            Phase == LocalPorterPhase.Open && OrderID == null && shipment.Sponsor == actor
            && LocalGatheringClaims.Alive(shipment.Merchant) && Exact(shipment.Merchant, zone)
            && shipment.MatchesCargo(Box) && Box.GetPart<LocalPorterReservationPart>() is { OrderID: null } pending
            && pending.Ledger == ParentEntity && Box.Parts.Count(p => p is LocalPorterReservationPart) == 1;

        private LocalShipmentReceiverPart Shipment => Shelf?.GetPart<LocalShipmentReceiverPart>() is { } shipment
            && shipment.Ledger == ParentEntity ? shipment : null;

        private LocalPorterPart Role => Worker?.GetPart<LocalPorterPart>() is LocalPorterPart role && role.Ledger == ParentEntity ? role : null;
        internal bool SiteCurrent(Zone zone) => Exact(ParentEntity, zone) && ParentEntity.GetPart<LocalPorterLedgerPart>() == this
            && !ParentEntity.GetPart<PhysicsPart>().Takeable && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);
        private bool AtPost(Entity actor, Zone zone) => SiteCurrent(zone) && PreparationActions.CurrentActor(actor, zone)
            && LocalGatheringClaims.Alive(actor) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && Exact(actor, zone) && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1;
        private bool AtSource(Zone zone) => Exact(Box, zone) && zone.GetEntityPosition(Box) == (OriginX, OriginY);
        internal bool StaticShelf(Zone zone) => Exact(Shelf, zone) && zone.GetEntityPosition(Shelf) == (ShelfX, ShelfY)
            && Shelf.GetPart<DeliveryStoragePart>() is { ReceivesParcels: true } storage && storage.Intact(Shelf, Shelf.GetPart<ContainerPart>());
        private bool EmptyShelf() => Shelf?.GetPart<ContainerPart>() is { IsLocked: false } container && container.Contents.Count == 0;
        private bool EscrowCurrent() => Payer != null && !string.IsNullOrEmpty(OrderID) && Fare is >= 3 and <= 8
            && TradeSystem.GetDrams(ParentEntity) == (Phase == LocalPorterPhase.Booked ? Fare : Fare - DepartureFee);
        private bool Reserved(Zone zone)
        {
            if (OrderZone != zone?.ZoneID || Box?.GetPart<LocalPorterReservationPart>() is not { } mark
                || mark.ParentEntity != Box || mark.Ledger != ParentEntity || mark.OrderID != OrderID) return false;
            return CargoCurrent(zone);
        }

        private bool CargoCurrent(Zone zone)
        {
            if (DeliveryStoragePart.ParcelWeightOrZero(Box, zone, Shelf) <= 0) return false;
            var contents = Box.GetPart<ContainerPart>().Contents;
            return contents[0] == FirstMeasure && (contents.Count == 2 ? contents[1] : null) == SecondMeasure && CargoText() == Manifest;
        }
        private bool Carrying(Zone zone) => Exact(Worker, zone) && PreparationActions.Carried(Worker, Box)
            && !zone.GetReadOnlyEntities().Any(e => e.ID == Box.ID);
        private bool LoadCurrent(Zone zone) => Phase == LocalPorterPhase.Booked && SiteCurrent(zone) && EscrowCurrent()
            && AtSource(zone) && StaticShelf(zone) && Reserved(zone) && Role?.Available(Worker, zone) == true
            && SpatialQuery.Distance(zone, Worker, Box) <= 1 && Role.Fits(Worker, Box, alreadyCarried: false, out _, Shelf);
        private bool Failure(Zone zone) => !LocalGatheringClaims.Alive(Worker) || !Exact(Worker, zone) || Role == null || !Reserved(zone)
            || zone.GetEntityPosition(ParentEntity) != (OriginX, OriginY)
            || (Phase == LocalPorterPhase.Booked ? !StaticShelf(zone) || !AtSource(zone) : !Carrying(zone));
        private static bool Exact(Entity owner, Zone zone) => WorldResourceActions.Ground(owner, zone)
            && zone.GetReadOnlyEntities().Count(e => e.ID == owner.ID) == 1;
        private static string QuoteTitle(LocalPorterQuote quote) => quote.ClearWalkingTurns is { } walk && walk != quote.Steps.Count
            ? $"hire porter ({quote.Fare} drams, walk about {walk} turns) — standard route"
            : $"hire porter ({quote.Fare} drams) — standard route";
        private static string HireHint(Entity actor, LocalPorterQuote quote)
        {
            var pack = actor.GetPart<InventoryPart>();
            int carried = pack?.GetCarriedWeight() ?? -1;
            string packRoom = carried < 0 ? "unavailable" : pack.MaxWeight < 0 ? "unlimited"
                : $"{Math.Max(0, pack.MaxWeight - carried)} lb";
            return $"{quote.LoadedWeight} lb boxed, {quote.LooseWeight} lb loose. {quote.Steps.Count} steps, 1 action. "
                + $"Porter room {quote.FreeBefore} lb. Hard pack room {packRoom}. "
                + "One dram at pickup. Rest paid or refunded.";
        }
        // Equal fares can cover different paths and walking times. Bind the
        // walk through payment only. A booked standard delivery can still reroute.
        private string OfferKey(Entity actor, Zone zone, LocalPorterQuote quote, string priorOrderID) =>
            $"{HirePrefix}{priorOrderID}:{actor.ID}:{Worker.ID}:{Shelf.ID}:{Box.ID}:{quote.Fare}:{quote.Steps.Count}:{quote.LoadedWeight}:{quote.LooseWeight}:{CargoText()}:"
            + $"{zone.ZoneID}:{ParentEntity.ID}:{WalkIndex(zone.GetEntityCell(ParentEntity))}:{WalkIndex(zone.GetEntityCell(actor))}:"
            + $"{WalkIndex(zone.GetEntityCell(Worker))}:{WalkIndex(zone.GetEntityCell(Shelf))}:"
            + $"{quote.FreeBefore}:{quote.Pace}:{quote.WalkingEnergy}:" + string.Join(",", quote.Steps.Select(WalkIndex));

        private bool MatchOffer(Entity actor, Zone zone, string command, string priorOrderID, ref LocalPorterQuote quote,
            out BookedFreightWalk walk)
        {
            walk = null;
            if (command == OfferKey(actor, zone, quote, priorOrderID)) return true;
            if (Shipment != null || !command.StartsWith(GuidedHirePrefix, StringComparison.Ordinal)) return false;
            foreach (var choice in GuidedChoices(actor, zone, quote, priorOrderID))
            {
                if (choice.key != command) continue;
                walk = choice.walk;
                quote = choice.quote;
                return true;
            }
            return false;
        }

        private IEnumerable<(BookedFreightWalk walk, LocalPorterQuote quote, string key, string source)> GuidedChoices(
            Entity actor, Zone zone, LocalPorterQuote ordinary, string priorOrderID)
        {
            var saved = RouteRecording.Get(actor)?.Saved;
            if (saved != null)
                foreach (var route in saved.Take(RouteRecording.MaxRoutes))
                    if (TryGuidedChoice(actor, zone, ordinary, priorOrderID, route, "saved") is { } playerChoice)
                        yield return playerChoice;
            var remembered = Role?.MemoryFor(ParentEntity, Shelf, zone);
            if (TryGuidedChoice(actor, zone, ordinary, priorOrderID, remembered, "remembered") is { } memoryChoice)
                yield return memoryChoice;
        }

        private (BookedFreightWalk walk, LocalPorterQuote quote, string key, string source)? TryGuidedChoice(Entity actor, Zone zone,
            LocalPorterQuote ordinary, string priorOrderID, RecordedRoute route, string source)
        {
            if (string.IsNullOrWhiteSpace(route?.Name) || route.Name.Length > RouteRecording.MaxNameLength) return null;
            var walk = BookedFreightWalk.FromLocal(route, Worker, Shelf, zone, out var steps);
            if (walk == null) return null;
            int fare = LocalPorterPart.FareFor(steps.Count, ordinary.LoadedWeight);
            if (TradeSystem.GetDrams(actor) < fare) return null;
            var quote = new LocalPorterQuote(fare, ordinary.LoadedWeight, ordinary.LooseWeight, ordinary.FreeBefore,
                steps.AsReadOnly(), ordinary.Pace);
            string key = $"{GuidedHirePrefix}{source}:{OfferKey(actor, zone, quote, priorOrderID)}:{Uri.EscapeDataString(route.Name)}:"
                + string.Join(",", walk.Route.Points.Select(point => $"{point.Y * Zone.Width + point.X}/{point.Required}"));
            return (walk, quote, key, source);
        }

        private static int WalkIndex(Cell cell) => cell.Y * Zone.Width + cell.X;
        private static Cell WalkCell(Zone zone, int index) => index >= 0 && index < Zone.Width * Zone.Height
            ? zone.GetCell(index % Zone.Width, index / Zone.Width) : null;
        private string CargoText() => string.Join(",", Box.GetPart<ContainerPart>().Contents.Select(item =>
            $"{item.ID}/{item.BlueprintName}/{item.GetPart<StackerPart>().StackCount}/{item.GetPart<ConnectedClayOriginPart>()?.Units}"));
        private bool Claim(InventoryTransaction tx, Entity actor) => tx.TryClaim(ParentEntity, actor, Name) && tx.TryClaim(Box, actor, Name);
        private void ClearActiveOrder(LocalPorterPhase phase, string note)
        {
            Phase = phase; Note = note; Payer = FirstMeasure = SecondMeasure = null;
            // The terminal ID makes the just-used offer obsolete even if the
            // same box and fare are immediately available again.
            OrderZone = Manifest = null;
            GuidedWalk = null;
            StandardTrace = null;
            FasterWalk = null;
            NextFasterStep = 0;
        }
        private bool Execute(Zone zone, Func<Zone, InventoryTransaction, bool> action)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (!action(zone, tx)) return false;
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("ai", "PorterActionInterrupted", Worker, Box,
                    payload: new { phase = Phase.ToString(), error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
        private bool PickupEvent(Entity target, string name)
        {
            var e = GameEvent.New(name);
            e.SetParameter("Actor", (object)Worker);
            e.SetParameter("Item", (object)Box);
            return target.FireEventAndRelease(e);
        }
        private bool Visible(Zone zone) => zone.GetEntityCell(Worker)?.IsVisible == true || zone.GetEntityCell(Shelf)?.IsVisible == true;
        private void VisibleNote(Zone zone, string message) { if (Visible(zone)) MessageLog.Add(message); }
    }

    /// <summary>A saved guard on the box. The ledger owns the transaction and the fare.</summary>
    public sealed class LocalPorterReservationPart : Part
    {
        public override string Name => "LocalPorterReservation";
        public Entity Ledger;
        public string OrderID;
        public static bool Blocks(Entity item) => item?.HasPart<LocalPorterReservationPart>() == true
            || CommercialLotPart.Held(item);
        public override bool HandleEvent(GameEvent e) => e.ID != "CanBeTraded";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Pell's single funded provision order and the counter's exact receipt.</summary>
    public sealed partial class WestBankProduceOrderPart : Part, IPostCommitInventoryActionNotification, IDescribeState, IMenuStatus
    {
        public const string PostID = "morrowfast-west-bank-produce";
        private const string SellPrefix = "WestBankProduceSell:";
        private const string CollectPrefix = "WestBankProduceCollect:";
        private const string SellAction = "WestBankSellHearthbulb";
        private const string SendPrefix = "WestBankProduceSend:";
        private const string ReclaimPrefix = "WestBankProduceReclaim:";
        private const string CrossingPrefix = "WestBankCrossing:";
        private const string Crop = "Hearthbulb";
        private const string Cooked = "RoastedHearthbulb";
        private const int Price = 8;
        private const string WaitForNell = "Wait in the field until Nell crosses into Morrowfast.";
        private const string MeetNell = "Meet Nell at the southeast crossing. Step east one square south of her when she's ready.";
        private const int X = 22;
        private const int Y = 14;
        internal const int ArrivalX = X - 1, ArrivalY = Y;

        public override string Name => "WestBankProduceOrder";
        public int Budget;
        public int PaymentHeld;
        public Entity PaidSeller;
        public Entity ReceivedCrop;
        public Entity Courier;
        public Entity FieldCourier;
        public Entity PendingCarrier;
        public BookedFreightWalk BookedWalk;
        public Entity PendingCrop;
        public Entity PendingSeller;
        public string CourierAttempt;
        public string IndependentCrossingAttempt;
        public long AheadDepartureTickPlusOne;
        public string Note;

        private Entity ReservedCarrier => PendingCarrier ?? Courier;
        private bool GoesAhead => !string.IsNullOrEmpty(CourierAttempt) && IndependentCrossingAttempt == CourierAttempt;
        internal bool HasWorkFor(Entity courier) => (PendingCrop != null && ReservedCarrier == courier) || KitchenRunner == courier;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;
        public bool OwnsInventoryReceipt(string command) => command != null
            && (command.StartsWith(SellPrefix, StringComparison.Ordinal) || command.StartsWith(CollectPrefix, StringComparison.Ordinal));
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        internal static void EnsurePost(Zone zone, EntityFactory factory, MorrowfastSceneStatePart state)
        {
            if (state == null || state.WestBankProducePostPlaced || factory == null
                || zone?.ZoneID != MorrowfastSceneRuntime.ZoneID || MorrowfastSceneRuntime.GetState(zone) != state
                || !factory.Blueprints.ContainsKey("Signpost")) return;
            var cell = zone.GetCell(X, Y);
            bool Clear() => !cell.BlocksMovement()
                && cell.Objects.All(owner => owner.HasTag(MorrowfastSceneRuntime.TerrainTag) && !owner.HasPart<LiquidPoolPart>())
                && !zone.GetReadOnlyEntities().Any(owner => owner.ID == PostID);
            if (!Clear()) return;

            Entity post = null;
            try
            {
                post = factory.CreateEntity("Signpost");
                if (post?.GetPart<PhysicsPart>() is not { Takeable: false } physics
                    || post.GetPart<RenderPart>() is not { } render || post.GetPart<ExaminablePart>() is not { } examine) return;
                post.ID = PostID;
                physics.Solid = false;
                if (post.GetPart<RegionalSignpostPart>() is { } directionSign) post.RemovePart(directionSign);
                render.DisplayName = "west-bank produce counter";
                render.RenderLayer = 7;
                examine.Text = "Pell keeps this counter on the near side of the bridge for provisions from the western plots.";
                post.AddPart(new InventoryPart { MaxWeight = 1 });
                post.AddPart(new WestBankProduceOrderPart { Budget = Price });
                if (Clear() && zone.AddEntity(post, X, Y) && zone.GetEntityCell(post) == cell)
                    state.WestBankProducePostPlaced = true;
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "WestBankProducePostRefused", target: post,
                    payload: new { error = error.GetType().Name });
            }
            finally
            {
                if (!state.WestBankProducePostPlaced && post?.SpatialZone == zone) zone.RemoveEntity(post);
            }
        }

        public string DescribeState(DescribeContext context)
        {
            if (PaymentHeld == Price && context.Viewer == PaidSeller)
                return $"Nell delivered your hearthbulb. Collect {Price} drams here. " + KitchenOrderStatus(context);
            if (ReceivedCrop != null && PaidSeller != null) return KitchenOrderStatus(context);
            if (HasReservedCrop())
            {
                if (context.Viewer == PendingSeller)
                {
                    if (!string.IsNullOrEmpty(Note)
                        && CellStatusReadout.IsDisclosedCell(context.Zone, context.Zone?.GetEntityCell(ReservedCarrier)))
                        return Note;
                    // Repeat the seller's instructions at the counter. Never
                    // report a hidden worker's position, route progress or delay.
                    if (ReservedCarrier == FieldCourier && context.Zone == ParentEntity?.SpatialZone)
                        return "Pell hasn't received your hearthbulb. If you left before Nell crossed, return to the allotment. "
                            + (GoesAhead ? WaitForNell : MeetNell);
                }
                return $"{CourierName(ReservedCarrier)} is bringing a hearthbulb for this order. Pell pays on delivery.";
            }
            if (!Open(context.Zone)) return "Pell’s produce order is unavailable.";
            return $"Pell will pay {Price} drams for one raw hearthbulb.";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines) => lines.Add(DescribeState(context));

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (!AtPost(actor, zone)) return true;
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (HasPaymentFor(actor))
                {
                    string label = $"collect {Price} drams for your hearthbulb";
                    if (Payable(actor, zone))
                        actions?.AddActionWithHint("WestBankCollectPayment", label, CollectKey(actor),
                            "Pell set aside your payment when Nell delivered the bulb.", 'v', 45, time: ActionTime.OneAction);
                    else actions?.AddDisabled("WestBankCollectPayment", label, "west-bank-purse-full",
                        "Make room in your purse. Your payment stays here.", 'v', 45);
                    return true;
                }
                if (!Open(zone)) return true;
                var crop = OfferedCrop(actor, zone);
                if (crop == null)
                    actions?.AddDisabled(SellAction, "sell one hearthbulb", "west-bank-bulb-unavailable",
                        "Carry one raw hearthbulb and have room for the payment.", 'v', 45);
                else
                    actions?.AddActionWithHint(SellAction, $"sell one hearthbulb ({Price} drams)", Key(actor, crop),
                        "Pell buys one raw bulb for The Dry Hem. You keep any others.", 'v', 45, time: ActionTime.OneAction);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            e.Handled = tx != null && (command.StartsWith(CollectPrefix, StringComparison.Ordinal)
                ? Collect(actor, zone, command, tx) : Accept(actor, zone, command, tx));
            return !e.Handled;
        }

        private bool HasPaymentFor(Entity seller) => seller != null && PaidSeller == seller && Budget == 0 && PaymentHeld == Price;
        private string CollectKey(Entity seller) => $"{CollectPrefix}{CourierAttempt}:{seller.ID}";

        private bool Collect(Entity seller, Zone zone, string command, InventoryTransaction tx)
        {
            if (!HasPaymentFor(seller) || !AtPost(seller, zone) || !Payable(seller, zone) || command != CollectKey(seller)
                || !tx.TryClaim(ParentEntity, seller, command)) return false;
            tx.Do(() => PaymentHeld = 0, () => PaymentHeld = Price);
            tx.DeferCurrencyCredit(seller, Price);
            tx.BeforeCommit(() => AtPost(seller, zone) && Payable(seller, zone) && PaidSeller == seller
                && command == CollectKey(seller) && Budget == 0 && PaymentHeld == 0);
            tx.AfterCommit(() => MessageLog.Add($"You collect {Price} drams from the produce counter for your hearthbulb."));
            return true;
        }

        private bool Accept(Entity seller, Zone zone, string command, InventoryTransaction tx)
        {
            var crop = OfferedCrop(seller, zone);
            if (crop == null || command != Key(seller, crop) || !tx.TryClaim(ParentEntity, seller, command)
                || !tx.TryClaim(crop, seller, command)) return false;
            crop = SingleUnit(seller, zone, crop, tx);
            if (!Open(zone) || !AtPost(seller, zone)) return false;
            return StageReceipt(seller, seller, crop, command, tx, () => AtPost(seller, zone));
        }

        private bool StageReceipt(Entity seller, Entity custodian, Entity crop, string command,
            InventoryTransaction tx, Func<bool> stillAuthorized)
        {
            var zone = ParentEntity.SpatialZone;
            bool canHold = custodian == FieldCourier && GoesAhead;
            bool CanSettle() => canHold ? SellerHere(seller, zone) : Payable(seller, zone);
            bool ShouldHold() => canHold && (!Payable(seller, zone) || !WorldResourceActions.Nearby(seller, ParentEntity, zone));
            if (!Funded(zone) || !CanSettle() || !stillAuthorized()
                || !IsRawBulb(crop) || Count(crop) != 1 || !WorldResourceActions.Carried(custodian, crop)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(crop, seller, command)) return false;
            var pack = custodian.GetPart<InventoryPart>();
            var stock = ParentEntity.GetPart<InventoryPart>();
            if (!MoveSingle(pack, stock, crop, tx)) return false;
            ChangeReservation(tx, null, null, null, CourierAttempt);
            bool held = ShouldHold();
            tx.Do(() => { Budget = 0; PaidSeller = seller; ReceivedCrop = crop; PaymentHeld = held ? Price : 0; },
                () => { Budget = Price; PaidSeller = null; ReceivedCrop = null; PaymentHeld = 0; });
            if (!held) tx.DeferCurrencyCredit(seller, Price);
            tx.BeforeCommit(() => stillAuthorized() && CanSettle() && ShouldHold() == held && BuyerPresent(zone)
                && zone.GetReadOnlyEntities().Count(owner => owner.ID == PostID) == 1
                && custodian.GetPart<InventoryPart>() == pack && ParentEntity.GetPart<InventoryPart>() == stock
                && stock.Objects.Count == 1 && stock.EquippedItems.Count == 0 && stock.Objects[0] == crop
                && WorldResourceActions.Carried(ParentEntity, crop) && IsRawBulb(crop) && Count(crop) == 1
                && Budget == 0 && PaidSeller == seller && ReceivedCrop == crop && PendingCrop == null);
            tx.AfterCommit(() =>
            {
                if (!held)
                    MessageLog.Add(custodian == seller ? $"You leave one hearthbulb for The Dry Hem and receive {Price} drams."
                        : $"{CourierName(custodian)} delivers your hearthbulb to Pell. You receive {Price} drams.");
                else if (CellStatusReadout.IsDisclosedCell(zone, zone.GetEntityCell(ParentEntity)))
                    MessageLog.Add($"Nell delivers your hearthbulb. Pell sets aside {Price} drams for you at the counter.");
                Diag.Record("event", "WestBankProduceReceived", seller, ParentEntity,
                    new { item = crop.ID, carrier = custodian.ID, drams = Price, held });
            });
            return true;
        }

        private static Entity SingleUnit(Entity seller, Zone zone, Entity crop, InventoryTransaction tx)
        {
            if (Count(crop) == 1) return crop;
            var split = new SeparateOneCommand(crop);
            return split.Execute(new InventoryContext(seller, zone), tx).Success ? split.SeparatedItem : null;
        }

        private static bool MoveSingle(InventoryPart pack, InventoryPart stock, Entity crop, InventoryTransaction tx)
        {
            var source = InventoryTransferSnapshot.Capture(pack);
            var destination = InventoryTransferSnapshot.Capture(stock, crop);
            tx.Do(null, source.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => pack.RemoveObject(crop))
                || !destination.Apply(() => stock.AddRetrievedObject(crop))) return false;
            source.WatchChangedOwners(tx);
            destination.WatchChangedOwners(tx);
            return true;
        }

        internal static bool IsCourierCommand(string command) => command != null
            && (command.StartsWith(SendPrefix, StringComparison.Ordinal) || command.StartsWith(ReclaimPrefix, StringComparison.Ordinal)
                || command.StartsWith(CrossingPrefix, StringComparison.Ordinal) || IsKitchenCommand(command));

        internal bool HandleCourierEvent(Entity courier, GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var seller = e.GetParameter<Entity>("Actor");
            var zone = courier?.SpatialZone;
            if (!AtCourier(seller, courier, zone)) return true;

            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (HasReservedCrop())
                {
                    if (ReservedCarrier == courier && PendingSeller == seller && FitsOne(seller))
                        actions?.AddActionWithHint("WestBankReclaimHearthbulb", "take back your hearthbulb",
                            ReclaimKey(seller), Note ?? (BookedWalk == null ? null : $"Following {BookedWalk.Route.Name}."), 'v', 45, time: ActionTime.OneAction);
                    if (CanGiveCrossingInstructions(seller, courier, zone))
                        actions?.AddActionWithHint("WestBankCrossingInstructions",
                            GoesAhead ? "ask Nell to wait for me at the crossing" : "tell Nell to go ahead to Morrowfast",
                            CrossingKey(), GoesAhead ? MeetNell
                                : WaitForNell + " Collect your eight drams at Pell's counter.", 'j', 44, time: ActionTime.OneAction);
                    return true;
                }
                if (ReceivedCrop != null)
                {
                    AddKitchenRows(seller, courier, zone, actions);
                    return true;
                }
                if (OfferedCrop(seller, zone) is not { } crop) return true;
                var route = WorkRoute(courier, zone);
                string name = CourierName(courier);
                string label = $"send one hearthbulb with {name}";
                string unavailable = CarrierBlocker(courier, zone);
                if (unavailable != null || route == null)
                    actions?.AddDisabled("WestBankSendHearthbulb", label, "west-bank-courier-unavailable",
                        unavailable ?? RouteBlocker(courier, zone), 'v', 45);
                else
                {
                    string leg = IsField(zone)
                        ? $"{route.Count} steps to the southeast crossing. Cross with Nell or ask her to go first. Examine for F4 routes."
                        : $"{route.Count} steps to the counter.";
                    string routeLabel = IsField(zone) ? label + " — standard route" : label;
                    actions?.AddActionWithHint("WestBankSendHearthbulb", routeLabel, SendKey(seller, courier, crop),
                        $"Pell pays {Price} drams on delivery. {leg}", 'v', 45, time: ActionTime.OneAction);
                }
                if (unavailable == null && courier == FieldCourier && IsField(zone))
                {
                    foreach (var (walk, key) in SavedWalkChoices(seller, courier, SendKey(seller, courier, crop), zone))
                    {
                        int required = walk.Route.Points.Count(p => p.Required);
                        string visits = required == 1 ? "1 required stop" : $"{required} required stops";
                        actions?.AddActionWithHint("WestBankSendHearthbulbByWalk", $"{label} via saved route: {walk.Route.Name}", key,
                            $"Follow {walk.Route.Name} with {visits}. Pell pays {Price} drams on delivery.", 'j', 44,
                            time: ActionTime.OneAction);
                    }
                }
                return true;
            }

            string command = e.GetStringParameter("Command");
            if (!IsCourierCommand(command) || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx) return true;
            e.Handled = IsKitchenCommand(command) ? BookKitchen(seller, courier, zone, command, tx)
                : command.StartsWith(SendPrefix, StringComparison.Ordinal) ? Send(seller, courier, zone, command, tx)
                : command.StartsWith(CrossingPrefix, StringComparison.Ordinal) ? ChangeCrossingInstructions(seller, courier, zone, command, tx)
                : Reclaim(seller, courier, zone, command, tx);
            return !e.Handled;
        }

        private IEnumerable<(BookedFreightWalk walk, string key)> SavedWalkChoices(Entity seller, Entity courier, string baseKey, Zone zone)
        {
            var routes = RouteRecording.Get(seller)?.Saved;
            var at = zone.GetEntityCell(courier);
            if (routes == null || at == null) yield break;
            foreach (var route in routes)
            {
                var walk = BookedFreightWalk.FromRecorded(route);
                if (walk == null) continue;
                if (!walk.CanStart(courier, zone)) continue;
                yield return (walk, $"{baseKey}:walk:{route.Name}:{WalkSignature(route)}");
            }
        }

        private static int WalkSignature(RecordedRoute route)
        {
            var signature = new HashCode();
            foreach (var point in route.Points)
            {
                signature.Add(point.ZoneId);
                signature.Add(point.X);
                signature.Add(point.Y);
                signature.Add(point.Kind);
                signature.Add(point.Required);
            }
            return signature.ToHashCode();
        }

        private bool Send(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            var crop = OfferedCrop(seller, zone);
            if (crop == null || !CanCarryOrder(courier, zone)) return false;
            string baseKey = SendKey(seller, courier, crop);
            bool ordinary = command == baseKey;
            BookedFreightWalk SelectedWalk() => courier == FieldCourier && IsField(zone)
                ? SavedWalkChoices(seller, courier, baseKey, zone).FirstOrDefault(choice => choice.key == command).walk
                : null;
            var walk = ordinary ? null : SelectedWalk();
            bool RouteStillAvailable() => ordinary ? WorkRoute(courier, zone) != null : SelectedWalk() != null;
            if ((ordinary ? !RouteStillAvailable() : walk == null)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)
                || !tx.TryClaim(crop, seller, command)) return false;
            crop = SingleUnit(seller, zone, crop, tx);
            if (!AtCourier(seller, courier, zone) || !Open(zone) || !CanCarryOrder(courier, zone)
                || !IsRawBulb(crop) || !WorldResourceActions.Carried(seller, crop)
                || !tx.TryClaim(crop, seller, command)) return false;
            var source = seller.GetPart<InventoryPart>();
            var custody = courier.GetPart<InventoryPart>();
            if (!RouteStillAvailable() || !MoveSingle(source, custody, crop, tx)) return false;
            ClearReadiness(tx, courier);
            ChangeReservation(tx, seller, courier, crop, Guid.NewGuid().ToString("N"), walk);
            tx.BeforeCommit(() => AtCourier(seller, courier, zone) && Funded(zone) && Payable(seller, zone)
                && PendingSeller == seller && ReservedCarrier == courier && PendingCrop == crop && BookedWalk == walk && HasReservedCrop()
                && seller.GetPart<InventoryPart>() == source && courier.GetPart<InventoryPart>() == custody
                && CourierCanCarry(courier, crop, zone) && RouteStillAvailable());
            tx.AfterCommit(() =>
            {
                string receipt = walk == null
                    ? $"{CourierName(courier)} takes one hearthbulb. Pell will pay when it reaches the counter."
                    : $"Nell takes one hearthbulb and agrees to follow {walk.Route.Name}. Pell pays on delivery.";
                MessageLog.Add(courier == FieldCourier && IsField(zone) ? receipt + " " + MeetNell : receipt);
            });
            return true;
        }

        private bool Reclaim(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            if (!HasReservedCrop() || ReservedCarrier != courier || PendingSeller != seller || command != ReclaimKey(seller) || !FitsOne(seller)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)
                || !tx.TryClaim(PendingCrop, seller, command)) return false;
            var crop = PendingCrop;
            var source = courier.GetPart<InventoryPart>();
            var pack = seller.GetPart<InventoryPart>();
            if (!MoveSingle(source, pack, crop, tx)) return false;
            ClearReadiness(tx, courier);
            ChangeReservation(tx, null, null, null, CourierAttempt);
            tx.BeforeCommit(() => AtCourier(seller, courier, zone) && PendingCrop == null && PendingSeller == null
                && courier.GetPart<InventoryPart>() == source && seller.GetPart<InventoryPart>() == pack
                && WorldResourceActions.Carried(seller, crop) && IsRawBulb(crop) && Count(crop) == 1
                && LocalPorterPart.FitsWeight(seller, crop, 1, alreadyCarried: true, out _));
            tx.AfterCommit(() => MessageLog.Add($"{CourierName(courier)} gives back the same hearthbulb."));
            return true;
        }

        private bool CanGiveCrossingInstructions(Entity seller, Entity courier, Zone zone) => IsField(zone)
            && courier == FieldCourier && courier == ReservedCarrier && seller == PendingSeller && HasReservedCrop()
            && !string.IsNullOrEmpty(CourierAttempt) && AtCourier(seller, courier, zone);

        private string CrossingKey() => $"{CrossingPrefix}{CourierAttempt}:{PendingCrop.ID}:{(GoesAhead ? "escort" : "ahead")}";

        private bool ChangeCrossingInstructions(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            if (!CanGiveCrossingInstructions(seller, courier, zone) || command != CrossingKey()
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)) return false;
            var attempt = CourierAttempt;
            var previous = IndependentCrossingAttempt;
            var previousNote = Note;
            var cargo = PendingCrop;
            bool ahead = !GoesAhead;
            string instructions = ahead ? WaitForNell + " Then follow her to Pell's counter." : MeetNell;
            tx.Do(() => { IndependentCrossingAttempt = ahead ? attempt : null; Note = instructions; },
                () => { IndependentCrossingAttempt = previous; Note = previousNote; });
            tx.BeforeCommit(() => CanGiveCrossingInstructions(seller, courier, zone) && CourierAttempt == attempt
                && PendingCrop == cargo && GoesAhead == ahead);
            tx.AfterCommit(() => MessageLog.Add(instructions));
            return true;
        }

        internal bool TryAdvanceCourier(Entity courier, Zone zone) => AdvanceCourier(courier, zone, null);

        private bool AdvanceCourier(Entity courier, Zone zone, Func<Cell, bool> headStartStep)
        {
            if (!CourierPresent(courier, zone) || !ActiveZone(zone)) return false;
            if (KitchenRunner == courier) return AdvanceKitchen(courier, zone);
            var role = courier.GetPart<WestBankProduceCourierPart>();
            if (!HasReservedCrop()) ClearPendingCargo();
            if (ReservedCarrier != courier || PendingCrop == null)
            {
                role.ReadyToCross = false;
                return role.Field ? ReturnToAllotment(courier, zone) : GoBackToTrail(courier, zone);
            }

            string name = CourierName(courier);
            var crop = PendingCrop;
            var seller = PendingSeller;
            bool CurrentOrder() => Funded(zone) && (courier == FieldCourier && GoesAhead ? SellerHere(seller, zone) : Payable(seller, zone)) && PendingCrop == crop
                && PendingSeller == seller && ReservedCarrier == courier && HasReservedCrop() && CourierCanCarry(courier, crop, zone);
            bool WalkTo(Cell next, Func<bool> stillAgreed) => headStartStep?.Invoke(next) != false
                && Step(courier, zone, next, () => stillAgreed() && headStartStep?.Invoke(next) != false);
            if (!CurrentOrder())
            {
                role.ReadyToCross = false;
                return Pause($"{name} is holding your hearthbulb. You can take it back.");
            }

            bool fieldLeg = IsField(zone);
            bool FinishLeg()
            {
                if (!fieldLeg)
                    return headStartStep != null || Deliver(courier, seller, crop, zone)
                        || Pause($"{name} is holding your hearthbulb. You can take it back.");
                if (role.ReadyToCross)
                {
                    if (GoesAhead) WestBankFieldRun.TryGoAhead(this, seller, zone, CounterZone(zone));
                    return true;
                }
                role.ReadyToCross = true;
                return Pause(GoesAhead ? "Nell is ready to cross into Morrowfast."
                    : "Nell is ready. Cross east into Morrowfast one square south of her.");
            }

            if (BookedWalk is { } walk)
            {
                var result = walk.Advance(courier, zone, cell => WalkTo(cell, () => BookedWalk == walk && CurrentOrder()));
                if (result == FreightWalkResult.LegComplete) return FinishLeg();
                role.ReadyToCross = false;
                if (result == FreightWalkResult.Blocked)
                    return Pause($"Nell is waiting for a safe step along {walk.Route.Name}.");
                Note = null;
                return true;
            }

            var route = WorkRoute(courier, zone);
            if (route == null)
            {
                role.ReadyToCross = false;
                return Pause(fieldLeg ? "Nell is waiting. The path to the east edge is blocked."
                    : $"{name} is waiting. The approach to the counter is blocked.");
            }
            if (route.Count == 0) return FinishLeg();

            role.ReadyToCross = false;
            if (!WalkTo(route[0], CurrentOrder))
                return Pause($"{name} is waiting for a clear path.");
            Note = null;
            return true;
        }

        // The town has just become active. Spend only game time elapsed since
        // this departure and stop at the first obstruction. Handoff, hazards and
        // combat still take ordinary turns once the traveler enters town.
        internal void ResumeIndependentWalk(Entity seller, Zone town, TurnManager turns)
        {
            if (AheadDepartureTickPlusOne <= 0 || turns == null || !CounterCurrent(town) || !ActiveZone(town)
                || PendingSeller != seller || seller?.SpatialZone != town) return;
            long elapsed = (long)turns.TickCount - (AheadDepartureTickPlusOne - 1);
            AheadDepartureTickPlusOne = 0;
            var courier = FieldCourier;
            if (elapsed <= 0 || !GoesAhead || courier == null || ReservedCarrier != courier || !HasReservedCrop()
                || !turns.IsRegistered(courier) || !CourierPresent(courier, town) || KitchenRunner == courier) return;
            var cargo = PendingCrop;
            string attempt = CourierAttempt;
            long energy = elapsed * Math.Clamp(turns.GetSpeed(courier), 0, TurnManager.DefaultSpeed);
            for (int i = 0; i < LocalPorterPart.MaximumSteps && energy >= TurnManager.ActionThreshold; i++)
            {
                var before = town.GetEntityCell(courier);
                if (before == null || !LocalPorterPart.ClearStep(courier, town, before) || !HasReservedCrop()
                    || courier.GetPart<StatusEffectsPart>()?.GetAllEffects().Count > 0
                    || courier.GetPart<ThermalPart>()?.IsAflame == true) break;
                bool CanSpend(Cell next) => PendingCrop == cargo && CourierAttempt == attempt
                    && energy >= TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(next);
                if (!AdvanceCourier(courier, town, CanSpend)) break;
                var after = town.GetEntityCell(courier);
                if (after == null || after == before) break;
                energy -= TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(after);
            }
        }

        internal bool CanCrossWithCargo(Entity courier, Entity seller, Zone source, Zone destination, bool ahead)
            => courier == FieldCourier && seller != null && seller == PendingSeller && ReservedCarrier == courier
                && courier.GetPart<WestBankProduceCourierPart>()?.ReadyToCross == true
                && (BookedWalk == null || BookedWalk.WaitingForCrossing)
                && CourierPresent(courier, source) && ActiveZone(source) && HasReservedCrop()
                && CounterZone(source) == destination && Funded(source)
                && (!ahead || GoesAhead) && (ahead ? SellerHere(seller, source) : Payable(seller, destination)) && CourierCanCarry(courier, PendingCrop, source);

        internal void ReportCrossing(bool crossed)
        {
            if (FieldCourier?.GetPart<WestBankProduceCourierPart>() is not { } role) return;
            if (crossed) role.ReadyToCross = false;
            Note = crossed ? null : "Nell is waiting. Her landing is blocked.";
        }

        internal void OnCourierDied(Entity courier)
        {
            if (!IsCurrentCourier(courier)) return;
            if (ReservedCarrier == courier) ClearPendingCargo();
            if (KitchenRunner == courier)
            {
                KitchenRunner = null;
                KitchenReturning = false;
                KitchenNote = null;
            }
        }

        private void ClearPendingCargo()
        {
            if (ReservedCarrier?.GetPart<WestBankProduceCourierPart>() is { } role)
                role.ReadyToCross = false;
            ResetReservation(null, null, null, CourierAttempt, null, null);
        }

        private static bool CourierCanCarry(Entity courier, Entity crop, Zone zone)
            => LocalPorterPart.CanDoLocalWork(courier, zone)
                && LocalPorterPart.FitsWeight(courier, crop, 1, alreadyCarried: true, out _);

        private bool Deliver(Entity courier, Entity seller, Entity crop, Zone zone)
        {
            bool AtLanding() => CounterCurrent(zone) && CourierPresent(courier, zone)
                && zone.GetEntityPosition(courier) == (X - 1, Y) && LocalPorterPart.CanDoLocalWork(courier, zone);
            var tx = new InventoryTransaction();
            try
            {
                if (!HasReservedCrop() || ReservedCarrier != courier || !StageReceipt(seller, courier, crop, "WestBankCourierDelivery", tx, AtLanding)) return false;
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("ai", "WestBankCourierDeliveryInterrupted", courier, crop, new { error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }

        // Witnesses can pace beyond the local work radius. Follow the same safe
        // footing as a loaded carrier and spend one ordinary idle action per step.
        private bool ReturnToAllotment(Entity courier, Zone zone)
        {
            if (!IsField(zone) || courier != FieldCourier || courier.GetPart<BrainPart>() is not { HasStartingCell: true } brain)
                return false;
            var home = zone.GetCell(brain.StartingCellX, brain.StartingCellY);
            bool Ready() => !HasWorkFor(courier) && !courier.HasEffect<WitnessedEffect>()
                && courier.GetPart<MerchantPickupCarrierPart>()?.HasActiveOrder != true
                && LocalPorterPart.CanDoLocalWork(courier, zone);
            if (home == null || zone.GetEntityCell(courier) == home || !Ready()) return false;
            var path = LocalPorterPart.RouteToExactCell(courier, home, zone, LocalPorterPart.MaximumSteps);
            return path is { Count: > 0 } && Step(courier, zone, path[0],
                () => CourierPresent(courier, zone) && courier.GetPart<BrainPart>() == brain
                    && zone.GetCell(brain.StartingCellX, brain.StartingCellY) == home && Ready());
        }

        internal string FieldDirections(Entity courier, Zone zone)
        {
            if (courier != FieldCourier || !IsField(zone) || !CourierPresent(courier, zone) || !Open(zone)) return null;
            return $"Nell takes one raw hearthbulb. To suggest your own walk, start F4 beside her. "
                + $"Cross east at [{Zone.Width - 1},{WestBankFieldRun.TravelerRow}] and finish at [{ArrivalX},{ArrivalY}] by Pell's counter. "
                + "Leave both crossing squares unmarked.";
        }

        private bool GoBackToTrail(Entity courier, Zone zone)
        {
            var home = zone.GetCell(WestBankProduceCourierPart.CourierHomeX, WestBankProduceCourierPart.CourierHomeY);
            if (zone.GetEntityCell(courier) == home || !LocalPorterPart.CanDoLocalWork(courier, zone)) return false;
            var nearHome = zone.GetCell(home.X - 1, home.Y);
            var route = LocalPorterPart.RouteToCell(courier, nearHome, zone, cell => cell == home)
                ?? courier.GetPart<MerchantPickupCarrierPart>()?.ReturnViaLoadingPoint(zone);
            return route is { Count: > 0 } && Step(courier, zone, route[0],
                () => CourierPresent(courier, zone) && (PendingCrop == null || ReservedCarrier != courier)
                    && LocalPorterPart.CanDoLocalWork(courier, zone));
        }

        private static bool Step(Entity courier, Zone zone, Cell next, Func<bool> authorized)
        {
            var here = zone.GetEntityCell(courier);
            return here != null && MovementSystem.TryMoveChecked(courier, zone, next.X - here.X, next.Y - here.Y,
                () => zone.GetEntityCell(courier) == here && authorized() && LocalPorterPart.ClearStep(courier, zone, next));
        }

        private static List<Cell> WorkRoute(Entity courier, Zone zone)
        {
            bool field = IsField(zone);
            var landing = field ? zone.GetCell(Zone.Width - 1, WestBankFieldRun.CarrierRow) : zone.GetCell(ArrivalX, ArrivalY);
            var neighbor = field ? zone.GetCell(Zone.Width - 1, WestBankFieldRun.CarrierRow + 1) : zone.GetCell(X, Y);
            if (!LocalPorterPart.ClearStep(courier, zone, landing)) return null;
            return LocalPorterPart.RouteToCell(courier, neighbor, zone, cell => cell == landing);
        }

        private bool Pause(string note) { Note = note; return true; }

        private static void ClearReadiness(InventoryTransaction tx, Entity courier)
        {
            var role = courier.GetPart<WestBankProduceCourierPart>();
            if (!role.ReadyToCross) return;
            tx.Do(() => role.ReadyToCross = false, () => role.ReadyToCross = true);
        }

        private void ChangeReservation(InventoryTransaction tx, Entity seller, Entity carrier, Entity crop, string attempt,
            BookedFreightWalk walk = null)
        {
            var oldSeller = PendingSeller;
            var oldCarrier = PendingCarrier;
            var oldCrop = PendingCrop;
            string oldAttempt = CourierAttempt;
            string oldNote = Note;
            var oldWalk = BookedWalk;
            tx.Do(() => ResetReservation(seller, carrier, crop, attempt, null, walk),
                () => ResetReservation(oldSeller, oldCarrier, oldCrop, oldAttempt, oldNote, oldWalk));
        }

        private void ResetReservation(Entity seller, Entity carrier, Entity crop, string attempt, string note,
            BookedFreightWalk walk)
        {
            PendingSeller = seller;
            PendingCarrier = carrier;
            PendingCrop = crop;
            CourierAttempt = attempt;
            BookedWalk = walk;
            Note = note;
        }

        internal static WestBankProduceOrderPart AtCounter(Zone zone)
        {
            if (!MorrowfastSceneRuntime.IsActive(zone) || MorrowfastSceneRuntime.GetState(zone)?.WestBankProducePostPlaced != true)
                return null;
            var posts = zone.GetCell(X, Y).Objects.Where(entity => entity.ID == PostID).ToList();
            return posts.Count == 1 ? posts[0].GetPart<WestBankProduceOrderPart>() : null;
        }

        private bool AtPost(Entity actor, Zone zone) => actor?.HasTag("Player") == true
            && RouteWorkMenu.ActorReady(actor, zone) && CounterCurrent(zone) && ActiveZone(zone)
            && WorldResourceActions.Nearby(actor, ParentEntity, zone);

        private bool CounterCurrent(Zone zone) => ParentEntity?.ID == PostID && WorldResourceActions.Ground(ParentEntity, zone)
            && AtCounter(zone) == this;

        private Zone CounterZone(Zone local)
        {
            if (local?.ZoneID == MorrowfastSceneRuntime.ZoneID) return local;
            return IsField(local) && WorldLocationContext.For(local) is { } world
                && world.CachedZones.TryGetValue(MorrowfastSceneRuntime.ZoneID, out var town) ? town : null;
        }

        private static bool IsField(Zone zone) => zone?.ZoneID == RepairCultivationSite.ZoneID;

        private static bool ActiveZone(Zone zone) => (zone?.ZoneID == MorrowfastSceneRuntime.ZoneID || IsField(zone))
            && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);

        private bool IsCurrentCourier(Entity courier)
        {
            if (courier?.GetPart<WestBankProduceCourierPart>() is not { } role || role.Counter != ParentEntity) return false;
            return role.Field ? courier == FieldCourier && courier.ID == WestBankProduceCourierPart.FieldCourierId
                : courier == Courier && courier.ID == WestBankProduceCourierPart.CourierId;
        }

        private static string CourierName(Entity courier) => courier?.GetPart<WestBankProduceCourierPart>()?.Field == true ? "Nell" : "Mira";

        private bool CourierPresent(Entity courier, Zone zone) => IsCurrentCourier(courier)
            && (zone?.ZoneID == MorrowfastSceneRuntime.ZoneID || (courier == FieldCourier && IsField(zone)))
            && LocalGatheringClaims.Alive(courier) && WorldResourceActions.Ground(courier, zone);

        private bool AtCourier(Entity seller, Entity courier, Zone zone) => ActiveZone(zone) && CourierPresent(courier, zone)
            && courier.GetPart<MerchantPickupCarrierPart>()?.HasActiveOrder != true
            && seller?.HasTag("Player") == true && RouteWorkMenu.ActorReady(seller, zone) && WorldResourceActions.Nearby(seller, courier, zone);

        private bool HasReservedCrop() => PendingSeller != null && IsCurrentCourier(ReservedCarrier) && LocalGatheringClaims.Alive(ReservedCarrier)
            && IsRawBulb(PendingCrop) && Count(PendingCrop) == 1 && WorldResourceActions.Carried(ReservedCarrier, PendingCrop);

        private static bool FitsOne(Entity actor)
        {
            if (actor.GetPart<InventoryPart>() is not { } pack) return false;
            long loaded = (long)pack.GetCarriedWeight() + 1;
            return loaded > 0 && loaded <= pack.GetMaxCarryWeight() && (pack.MaxWeight < 0 || loaded <= pack.MaxWeight);
        }

        private static string CarrierBlocker(Entity courier, Zone zone)
        {
            if (!FitsOne(courier)) return $"{CourierName(courier)} has no room for a hearthbulb.";
            if (!LocalPorterPart.CanDoLocalWork(courier, zone)) return $"{CourierName(courier)} can't take a job right now.";
            return null;
        }

        private static string RouteBlocker(Entity courier, Zone zone)
        {
            if (!IsField(zone)) return $"{CourierName(courier)} needs a clear path to Pell's counter.";
            var here = zone.GetEntityCell(courier);
            int minimum = Zone.Width - 1 - here.X + Math.Abs(WestBankFieldRun.CarrierRow - here.Y);
            return minimum > LocalPorterPart.MaximumSteps
                ? "Nell is too far from the southeast crossing. Meet her by the allotment notice."
                : "Nell needs a clear path to the southeast crossing.";
        }

        private static bool CanCarryOrder(Entity courier, Zone zone) => CarrierBlocker(courier, zone) == null;

        private static bool SellerHere(Entity seller, Zone zone) => LocalGatheringClaims.Alive(seller) && zone?.GetEntityCell(seller) != null;
        private static bool Payable(Entity seller, Zone zone) => SellerHere(seller, zone) && TradeSystem.GetDrams(seller) <= int.MaxValue - Price;

        private static bool BuyerPresent(Zone zone) =>
            LocalGatheringClaims.Alive(MorrowfastSceneRuntime.FindOwner(zone, "western-shopkeeper"));

        private bool Funded(Zone local)
        {
            var town = CounterZone(local);
            return ActiveZone(local) && CounterCurrent(town) && town.GetReadOnlyEntities().Count(owner => owner.ID == PostID) == 1
                && Budget == Price && PaymentHeld == 0 && PaidSeller == null && ReceivedCrop == null && BuyerPresent(town)
                && ParentEntity.GetPart<InventoryPart>() is { } stock && stock.Objects.Count == 0 && stock.EquippedItems.Count == 0;
        }

        private bool Open(Zone zone) => Funded(zone) && !HasReservedCrop();

        private Entity OfferedCrop(Entity actor, Zone zone)
        {
            if (!Open(zone) || TradeSystem.GetDrams(actor) > int.MaxValue - Price) return null;
            var pack = actor.GetPart<InventoryPart>();
            return pack?.Objects.FirstOrDefault(crop => IsRawBulb(crop) && pack.CanConsumeOne(crop)
                && !LocalPorterReservationPart.Blocks(crop) && WorldResourceActions.Carried(actor, crop, false)
                && (Count(crop) == 1 || new SeparateOneCommand(crop).Validate(new InventoryContext(actor, zone)).IsValid));
        }

        private static bool IsRawBulb(Entity item) => item?.BlueprintName == Crop
            && item.GetPart<FoodPart>() != null && item.GetPart<CookablePart>()?.Into == Cooked
            && item.GetPart<PhysicsPart>()?.Weight == 1;

        private static int Count(Entity crop) => crop.GetPart<StackerPart>()?.StackCount ?? 1;
        private static string Key(Entity seller, Entity crop) => $"{SellPrefix}{seller.ID}:{crop.ID}:{Count(crop)}";
        private string SendKey(Entity seller, Entity courier, Entity crop) => $"{SendPrefix}{CourierAttempt}:{seller.ID}:{courier.ID}:{crop.ID}:{Count(crop)}";
        private string ReclaimKey(Entity seller) => $"{ReclaimPrefix}{CourierAttempt}:{seller.ID}:{PendingCrop.ID}";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public enum GleanersClayPurchasePhase { Open, Collecting, Carrying, Delivered, Released, Failed, Stored }

    /// <summary>A single purchase against an existing well's shortage, on a separate saved work account.</summary>
    public sealed class GleanersClayBuyerPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        public const string BookPrefix = "GleanersClayBook:";
        public const string PayoutPrefix = "GleanersClayPayout:";
        public const string ReleasePrefix = "GleanersClayRelease:";
        public const string CancelPrefix = "GleanersClayCancel:";
        public const int Price = 16;

        public override string Name => "GleanersClayBuyer";
        public Entity Buyer, Well, Box, Stock, Seller, Cargo;
        public int Budget, Escrow, Payout, HomeX, HomeY, Revision;
        public int PickupX, PickupY;
        public bool HasPickupStance;
        public GleanersClayPurchasePhase Phase;
        public string Note, OrderID;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 25;

        public bool OwnsInventoryReceipt(string command) => Is(command, BookPrefix)
            || Is(command, PayoutPrefix) || Is(command, CancelPrefix);

        public string DescribeState(DescribeContext context)
        {
            string hint = (context.Owner == ParentEntity || context.Owner == Buyer)
                && WorldResourceActions.DisclosedGroundOccupant(context.Owner, context.Zone, context.Cell)
                ? HandoffHint(context.Viewer, context.Zone) : null;
            string status = hint ?? Phase switch
            {
                GleanersClayPurchasePhase.Collecting when PickupCell(context.Zone) is { } stance
                    && context.Zone.GetEntityCell(ParentEntity) is { } post
                    => $"The well steward will collect the clay {PickupBearing(post, stance)} of the post.",
                GleanersClayPurchasePhase.Collecting => "The well steward is coming to collect the clay.",
                GleanersClayPurchasePhase.Carrying => "The steward is carrying the purchased clay back to the well.",
                GleanersClayPurchasePhase.Delivered => "The steward brought the clay back to the well.",
                GleanersClayPurchasePhase.Released => "The two measures went to the traveler for the repair.",
                GleanersClayPurchasePhase.Stored => "The steward delivered both measures and kept them for the next repair.",
                GleanersClayPurchasePhase.Failed => "The steward's trip ended before the clay reached the well.",
                _ => WellNeedsClay(context.Zone)
                    ? "The steward needs one more measure for the well. Use the well's sale box."
                    : "The steward has no open purchase for the well."
            };
            if (context.Viewer == Seller && Payout > 0) status += $" Your payment of {Payout} drams waits at the post.";
            return string.IsNullOrEmpty(Note) ? status : status + " " + Note;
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
                AddPostActions(actor, zone, e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }

            string command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            e.Handled = tx != null && (Is(command, BookPrefix) ? Book(actor, zone, command, tx)
                : Is(command, PayoutPrefix) ? command == Key(PayoutPrefix, actor) && TakePayment(actor, zone, tx)
                : actor == Seller && Phase == GleanersClayPurchasePhase.Collecting
                    && command == Key(CancelPrefix, actor) && ReleaseReservation(tx));
            return !e.Handled;
        }

        private void AddPostActions(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (Phase == GleanersClayPurchasePhase.Open)
            {
                if (Offer(actor, zone, out var quote, out var stance, out int there, out int back, out string refusal))
                    actions?.AddActionWithHint("Offer one measure of clay", $"sell one measure ({Price} drams)", quote,
                        $"Pickup is {PickupBearing(zone.GetEntityCell(ParentEntity), stance)} of the post. The steward walks {there} steps here and {back} back. Collect payment here after pickup.",
                        'v', 55, time: ActionTime.OneAction);
                else
                    actions?.AddDisabled("Offer one measure of clay", "sell one measure", "steward-unavailable", refusal, 'v', 55);
            }
            if (actor == Seller && Phase == GleanersClayPurchasePhase.Collecting)
                actions?.AddActionWithHint("Cancel clay sale", "cancel clay sale", Key(CancelPrefix, actor),
                    "The clay remains in the sale box.", '\0', 56, time: ActionTime.Free);
            if (actor == Seller && Payout > 0)
                actions?.AddActionWithHint("Collect well payment", $"collect well payment ({Payout} drams)", Key(PayoutPrefix, actor),
                    "Collect the steward's completed payment.", '\0', 57, time: ActionTime.Free);
        }

        internal bool HandleBuyerAction(Entity actor, Zone zone, GameEvent e)
        {
            if (!AtDelivery(actor, zone)) return true;
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (LoadRefusal(actor) is string refusal)
                    actions?.AddDisabled("Take two measures for the well", "take two measures for the well",
                        "well-clay-load", refusal, 'v', 55);
                else
                    actions?.AddActionWithHint("Take two measures for the well", "take two measures for the well",
                        Key(ReleasePrefix, actor), "Carry both measures to the well and use Repair.", 'v', 55, time: ActionTime.OneAction);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (!Is(command, ReleasePrefix)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            e.Handled = tx != null && command == Key(ReleasePrefix, actor) && HandOver(actor, zone, tx);
            return !e.Handled;
        }

        private bool Offer(Entity actor, Zone zone, out string quote, out Cell stance, out int there, out int back, out string refusal)
        {
            quote = null;
            stance = null;
            there = back = 0;
            refusal = "The well steward has no funded need for another measure.";
            if (Phase != GleanersClayPurchasePhase.Open || Budget != Price || Escrow != 0 || Payout != 0
                || !AtPost(actor, zone) || !WellNeedsClay(zone) || FactionManager.IsHostile(Buyer, actor))
                return false;

            refusal = "Set the sale box here with one measure of fire clay or prepared lining clay. Inspect the box to pack one from a pair.";
            var clay = MeasureInSaleBox(zone);
            if (!BoxAtPost(zone) || LocalPorterReservationPart.Blocks(Box) || clay == null
                || !ConnectedClayProvenance.CanMerge(Stock, clay)) return false;

            refusal = "The steward needs a clear walk in both directions and room to carry the box.";
            if (!LocalPorterPart.CanDoLocalWork(Buyer, zone) || !Fits(zone, alreadyCarried: false)) return false;
            var post = zone.GetEntityCell(ParentEntity);
            var firstLeg = LocalPorterPart.Route(Buyer, ParentEntity, zone,
                cell => cell != post && LocalPorterPart.ClearStep(Buyer, zone, cell));
            if (firstLeg == null) return false;
            stance = firstLeg.LastOrDefault() ?? zone.GetEntityCell(Buyer);
            var secondLeg = ToWell(zone, stance);
            if (secondLeg == null) return false;
            there = firstLeg.Count;
            back = secondLeg.Count;
            quote = $"{Key(BookPrefix, actor)}|{Box.ID}|{clay.ID}|{there}|{back}|{stance.X}|{stance.Y}";
            refusal = null;
            return true;
        }

        private bool Book(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (!Offer(actor, zone, out string current, out var stance, out _, out _, out _) || current != command) return false;
            var clay = MeasureInSaleBox(zone);
            if (!Claim(tx, actor) || !tx.TryClaim(clay, actor, BookPrefix)) return false;
            var mark = new LocalPorterReservationPart { Ledger = ParentEntity, OrderID = command };
            int oldRevision = Revision;
            var oldNote = Note;
            var oldId = OrderID;
            var previousStance = (HasPickupStance, PickupX, PickupY);
            tx.Do(() =>
            {
                Revision++; Budget -= Price; Escrow = Price; Seller = actor; Cargo = clay;
                Phase = GleanersClayPurchasePhase.Collecting; Note = null; OrderID = command;
                (HasPickupStance, PickupX, PickupY) = (true, stance.X, stance.Y);
                Box.AddPart(mark);
            }, () =>
            {
                Box.RemovePart(mark);
                Budget = Price; Escrow = 0; Seller = null; Cargo = null;
                Phase = GleanersClayPurchasePhase.Open; Revision = oldRevision; Note = oldNote; OrderID = oldId;
                (HasPickupStance, PickupX, PickupY) = previousStance;
            });
            tx.BeforeCommit(() => AtPost(actor, zone) && ReadyOrder(zone));
            tx.AfterCommit(() => MessageLog.Add($"The steward will come for the clay. {Price} drams are set aside."));
            return true;
        }

        private bool TakePayment(Entity actor, Zone zone, InventoryTransaction tx)
        {
            if (actor != Seller || Payout != Price || !tx.TryClaim(ParentEntity, actor, PayoutPrefix)) return false;
            tx.Do(() => Payout = 0, () => Payout = Price);
            tx.DeferCurrencyCredit(actor, Price);
            tx.BeforeCommit(() => AtPost(actor, zone) && Seller == actor);
            tx.AfterCommit(() =>
            {
                string hint = HandoffHint(actor, zone);
                MessageLog.Add($"You collect {Price} drams at the post." + (hint == null ? "" : " " + hint));
            });
            return true;
        }

        internal bool TakeIdleTurn(Zone zone)
        {
            if (!SiteCurrent(zone) || !LocalPorterPart.CanDoLocalWork(Buyer, zone)) return false;
            var here = zone.GetEntityCell(Buyer);
            if (Phase == GleanersClayPurchasePhase.Collecting)
            {
                if (!ReadyOrder(zone)) return Execute(ReleaseReservation);
                var stance = PickupCell(zone);
                if (stance != null && !LocalPorterPart.ClearStep(Buyer, zone, stance))
                    return Pause("The agreed loading spot is blocked.");
                if (AtPickup(zone))
                {
                    if (ToWell(zone) == null) return Pause("The loaded return is blocked.");
                    return Execute(tx => PickUp(zone, tx));
                }
                return Step(zone, here, ToPost(zone, stance), () => ReadyOrder(zone));
            }
            if (Phase is GleanersClayPurchasePhase.Carrying or GleanersClayPurchasePhase.Delivered)
            {
                if (!Carrying(zone)) return Execute(FailAfterPickup);
                if (AtHome(here))
                {
                    if (Phase == GleanersClayPurchasePhase.Delivered) return false;
                    Phase = GleanersClayPurchasePhase.Delivered;
                    Note = null;
                    if (!WellCurrent(zone)) Execute(KeepForLater);
                    if (here.IsVisible) MessageLog.Add(HandoffHint(Seller, zone) is string hint
                        ? "The steward adds a measure to yours. " + hint
                        : "The steward brings the clay back to the well.");
                    return true;
                }
                if (!Fits(zone, alreadyCarried: true)) return Pause("The purchased box is too heavy.");
                var phase = Phase;
                return Step(zone, here, ToWell(zone), () => Phase == phase && Carrying(zone) && Fits(zone, alreadyCarried: true));
            }
            return Phase == GleanersClayPurchasePhase.Open && !AtHome(here)
                && Step(zone, here, ToWell(zone), () => Phase == GleanersClayPurchasePhase.Open);
        }

        private bool Step(Zone zone, Cell here, List<Cell> route, Func<bool> current)
        {
            if (route is not { Count: > 0 }) return Pause("The steward's walking route is blocked.");
            var next = route[0];
            bool moved = MovementSystem.TryMoveChecked(Buyer, zone, next.X - here.X, next.Y - here.Y,
                () => SiteCurrent(zone) && zone.GetEntityCell(Buyer) == here
                    && LocalPorterPart.CanDoLocalWork(Buyer, zone) && current()
                    && LocalPorterPart.ClearStep(Buyer, zone, next));
            if (moved) Note = null;
            return moved;
        }

        private bool PickUp(Zone zone, InventoryTransaction tx)
        {
            bool Current() => ReadyOrder(zone) && AtPickup(zone)
                && LocalPorterPart.CanDoLocalWork(Buyer, zone) && Fits(zone, alreadyCarried: false) && ToWell(zone) != null;
            if (!Current() || !Claim(tx, Buyer) || !PickupEvent(Buyer, "BeforePickup") || !Current()
                || !PickupEvent(Box, "BeforeBeingPickedUp") || !Current()) return false;

            var pack = Buyer.GetPart<InventoryPart>();
            var snapshot = InventoryTransferSnapshot.Capture(pack, Box);
            var origin = zone.GetEntityCell(Box);
            if (!zone.RemoveEntity(Box)) return false;
            tx.Do(null, () =>
            {
                if (Box.SpatialZone == null && Box.GetPart<PhysicsPart>()?.InInventory == null)
                    zone.AddEntity(Box, origin.X, origin.Y);
            });
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => pack.AddRetrievedObject(Box))) return false;
            string oldNote = Note;
            tx.Do(() => { Phase = GleanersClayPurchasePhase.Carrying; Escrow = 0; Payout = Price; Note = null; },
                () => { Phase = GleanersClayPurchasePhase.Collecting; Escrow = Price; Payout = 0; Note = oldNote; });
            tx.BeforeCommit(() => SiteCurrent(zone) && WellNeedsClay(zone) && Carrying(zone)
                && AtPickup(zone)
                && LocalPorterPart.CanDoLocalWork(Buyer, zone) && Fits(zone, alreadyCarried: true) && ToWell(zone) != null);
            tx.AfterCommit(() =>
            {
                if (origin.IsVisible) MessageLog.Add("The steward takes the sale box and leaves the agreed payment at the post.");
                PickupEvent(Box, "Taken");
                PickupEvent(Buyer, "AfterPickup");
            });
            return true;
        }

        private string LoadRefusal(Entity actor)
        {
            if (!HandlingService.CanLift(actor, Stock, out string reason) || !HandlingService.CanLift(actor, Cargo, out reason))
                return reason;
            int weight = HandlingService.GetWeight(Stock) + HandlingService.GetWeight(Cargo);
            return LocalPorterPart.FitsWeight(actor, Stock, weight, alreadyCarried: false, out _)
                ? null : $"Make room for the steward's clay ({weight} lb).";
        }

        private bool HandOver(Entity actor, Zone zone, InventoryTransaction tx)
        {
            if (!AtDelivery(actor, zone) || !Claim(tx, actor) || !tx.TryClaim(Stock, actor, ReleasePrefix)
                || LoadRefusal(actor) != null) return false;
            var buyerPack = Buyer.GetPart<InventoryPart>();
            var pack = actor.GetPart<InventoryPart>();
            var box = Box.GetPart<ContainerPart>();
            var source = InventoryTransferSnapshot.Capture(buyerPack);
            var packed = InventoryTransferSnapshot.Capture(box);
            var destination = InventoryTransferSnapshot.Capture(pack, Stock, Cargo);
            tx.Do(null, source.Restore);
            tx.Do(null, packed.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => buyerPack.RemoveObject(Stock)) || !packed.Apply(() => box.RemoveItem(Cargo))
                || !destination.Apply(() => pack.AddRetrievedObject(Stock) && pack.AddRetrievedObject(Cargo))) return false;

            RemoveMark(tx);
            tx.Do(() => Phase = GleanersClayPurchasePhase.Released, () => Phase = GleanersClayPurchasePhase.Delivered);
            tx.BeforeCommit(() => WellCurrent(zone) && SiteCurrent(zone) && actor == Seller && AtHome(zone.GetEntityCell(Buyer))
                && WorldResourceActions.Nearby(actor, Buyer, zone) && WorldResourceActions.Carried(actor, Stock)
                && WorldResourceActions.Carried(actor, Cargo) && WorldResourceActions.Carried(Buyer, Box)
                && DeliveryStoragePart.ReadMeasure(Stock, zone) == 1 && DeliveryStoragePart.ReadMeasure(Cargo, zone) == 1
                && box.Contents.Count == 0 && actor.GetPart<InventoryPart>() == pack
                && LocalPorterPart.FitsWeight(actor, Stock, 1, alreadyCarried: true, out _));
            tx.AfterCommit(() => MessageLog.Add("The steward hands you both measures. Choose Repair at the well."));
            return true;
        }

        private bool ReleaseReservation(InventoryTransaction tx)
        {
            if (Phase != GleanersClayPurchasePhase.Collecting || Escrow != Price || Budget != 0 || Payout != 0
                || !tx.TryClaim(ParentEntity, Seller, CancelPrefix)) return false;
            if (Box != null && !tx.TryClaim(Box, Seller, CancelPrefix)) return false;
            var oldSeller = Seller;
            var oldCargo = Cargo;
            var oldNote = Note;
            var previousStance = (HasPickupStance, PickupX, PickupY);
            RemoveMark(tx);
            tx.Do(() =>
            {
                Budget = Price; Escrow = 0; Seller = null; Cargo = null; Phase = GleanersClayPurchasePhase.Open;
                Revision++; Note = "The sale was cancelled and the clay was released.";
                (HasPickupStance, PickupX, PickupY) = (false, 0, 0);
            }, () =>
            {
                Budget = 0; Escrow = Price; Seller = oldSeller; Cargo = oldCargo;
                Phase = GleanersClayPurchasePhase.Collecting; Revision--; Note = oldNote;
                (HasPickupStance, PickupX, PickupY) = previousStance;
            });
            return true;
        }

        private bool FailAfterPickup(InventoryTransaction tx)
        {
            if (Phase is not (GleanersClayPurchasePhase.Carrying or GleanersClayPurchasePhase.Delivered)
                || !tx.TryClaim(ParentEntity, Seller, PayoutPrefix)
                || Box != null && !tx.TryClaim(Box, Seller, PayoutPrefix)) return false;
            var previous = Phase;
            RemoveMark(tx);
            tx.Do(() => Phase = GleanersClayPurchasePhase.Failed, () => Phase = previous);
            return true;
        }

        private bool KeepForLater(InventoryTransaction tx)
        {
            if (Phase != GleanersClayPurchasePhase.Delivered || !Claim(tx, Buyer)) return false;
            var previous = Note;
            RemoveMark(tx);
            tx.Do(() =>
            {
                Phase = GleanersClayPurchasePhase.Stored;
                Note = null;
            }, () => { Phase = GleanersClayPurchasePhase.Delivered; Note = previous; });
            return true;
        }

        private void RemoveMark(InventoryTransaction tx)
        {
            if (Box?.GetPart<LocalPorterReservationPart>() is { } mark && mark.Ledger == ParentEntity)
                tx.Do(() => Box.RemovePart(mark), () => Box.AddPart(mark));
        }

        internal static void Reconcile(Entity actor, Zone zone)
        {
            if (actor?.HasTag("Player") != true || zone?.ZoneID != GleanersDistrict.SurfaceID) return;
            foreach (var post in zone.GetReadOnlyEntitiesWithPart<GleanersClayBuyerPart>())
            {
                var buyer = post.GetPart<GleanersClayBuyerPart>();
                if (!buyer.SiteCurrent(zone)) continue;
                if (buyer.Phase == GleanersClayPurchasePhase.Collecting && !buyer.ReadyOrder(zone))
                    buyer.Execute(buyer.ReleaseReservation);
                else if ((buyer.Phase is GleanersClayPurchasePhase.Carrying or GleanersClayPurchasePhase.Delivered)
                    && (!buyer.LiveBuyer(zone) || !buyer.Carrying(zone)))
                    buyer.Execute(buyer.FailAfterPickup);
                else if (buyer.Phase == GleanersClayPurchasePhase.Delivered && !buyer.WellCurrent(zone)
                    && buyer.AtHome(zone.GetEntityCell(buyer.Buyer)))
                    buyer.Execute(buyer.KeepForLater);
            }
        }

        internal void BuyerDied(Zone zone)
        {
            if (!SiteCurrent(zone)) return;
            if (Phase == GleanersClayPurchasePhase.Collecting) Execute(ReleaseReservation);
            else if (Phase is GleanersClayPurchasePhase.Carrying or GleanersClayPurchasePhase.Delivered)
                Execute(FailAfterPickup);
        }

        private bool ReadyOrder(Zone zone) => Phase == GleanersClayPurchasePhase.Collecting && Escrow == Price
            && Budget == 0 && Payout == 0 && LocalGatheringClaims.Alive(Seller) && SiteCurrent(zone) && WellNeedsClay(zone)
            && BoxAtPost(zone) && ReservedCargo(zone) && ValidPickup(zone);

        private bool ReservedCargo(Zone zone) => Cargo != null && Box?.GetPart<LocalPorterReservationPart>() is { } mark
            && mark.ParentEntity == Box && mark.Ledger == ParentEntity && Is(OrderID, BookPrefix) && mark.OrderID == OrderID
            && MeasureInSaleBox(zone) == Cargo;

        private bool Carrying(Zone zone) => LiveBuyer(zone) && ReservedCargo(zone)
            && WorldResourceActions.Carried(Buyer, Box) && !zone.GetReadOnlyEntities().Any(e => e.ID == Box.ID);

        private bool Fits(Zone zone, bool alreadyCarried) => MeasureInSaleBox(zone) != null
            && LocalPorterPart.FitsWeight(Buyer, Box, HandlingService.GetWeight(Box), alreadyCarried, out _);

        private bool WellNeedsClay(Zone zone) => LiveBuyer(zone) && WellCurrent(zone) && WorldResourceActions.Carried(Buyer, Stock)
            && DeliveryStoragePart.ReadMeasure(Stock, zone) == 1 && Buyer.GetPart<InventoryPart>().Objects
                .Where(item => item != Stock).All(item => DeliveryStoragePart.ReadMeasure(item, zone) == 0);

        private bool WellCurrent(Zone zone) => Exact(Well, zone) && GleanersBuyerSite.DamagedWell(zone, Well);

        private bool LiveBuyer(Zone zone) => Exact(Buyer, zone) && LocalGatheringClaims.Alive(Buyer)
            && Buyer.GetPart<GleanersClayBuyerRolePart>()?.Post == ParentEntity;

        private bool SiteCurrent(Zone zone) => zone?.ZoneID == GleanersDistrict.SurfaceID && Exact(ParentEntity, zone)
            && ParentEntity.BlueprintName == "GleanersLoadingMarker"
            && ParentEntity.GetPart<GleanersClayBuyerPart>() == this
            && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);

        private bool AtPost(Entity actor, Zone zone) => actor?.HasTag("Player") == true && SiteCurrent(zone)
            && WorldResourceActions.Nearby(actor, ParentEntity, zone) && Exact(actor, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        // The buyer holds the clay separately from public storage. Recheck the
        // same physical order for every reminder, even before the next AI turn.
        private bool HoldsBothFor(Entity actor, Zone zone) => actor != null && actor == Seller
            && Phase is GleanersClayPurchasePhase.Carrying or GleanersClayPurchasePhase.Delivered
            && SiteCurrent(zone) && LocalGatheringClaims.PlayerAvailable(actor, zone) && Exact(actor, zone)
            && WellNeedsClay(zone) && Carrying(zone);

        private bool AtDelivery(Entity actor, Zone zone) => Phase == GleanersClayPurchasePhase.Delivered
            && HoldsBothFor(actor, zone) && AtHome(zone.GetEntityCell(Buyer)) && WorldResourceActions.Nearby(actor, Buyer, zone);

        private string HandoffHint(Entity actor, Zone zone, bool compact = false)
        {
            if (!HoldsBothFor(actor, zone)) return null;
            if (Phase == GleanersClayPurchasePhase.Carrying || !AtHome(zone.GetEntityCell(Buyer)))
                return compact ? "The steward still holds both measures."
                    : "The steward has a second measure. Take both from the steward once back at the well.";
            string refusal = LoadRefusal(actor);
            if (compact) return refusal ?? "Take both measures from the well steward.";
            string side = SoundingRodPart.Bearing(HomeX - GleanersBuyerSite.WellX, HomeY - GleanersBuyerSite.WellY);
            return refusal != null ? $"The steward {side} of the well has both measures. " + refusal
                : $"Take both measures from the steward {side} of the well. Then choose Repair.";
        }

        internal static string HandoffAt(Entity target, Entity actor, Zone zone, Cell cell)
        {
            if (zone?.ZoneID != GleanersDistrict.SurfaceID || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                || !WorldResourceActions.Nearby(actor, target, zone)) return null;
            var posts = zone.GetReadOnlyEntitiesWithPart<GleanersClayBuyerPart>();
            if (posts.Count != 1 || posts[0].GetPart<GleanersClayBuyerPart>() is not { } order) return null;
            if (target != order.Well && target != posts[0].GetPart<LocalPorterLedgerPart>()?.Shelf
                && !(target.BlueprintName == GleanersReceivingSite.TrayBlueprint
                    && target.GetPart<DeliveryStoragePart>()?.AcceptsLooseStock == true
                    && SpatialQuery.Distance(zone, target, order.Well) <= 1)) return null;
            return order.HandoffHint(actor, zone, compact: true);
        }

        private bool BoxAtPost(Zone zone) => Exact(Box, zone)
            && zone.GetEntityCell(Box) == zone.GetEntityCell(ParentEntity);

        private Entity MeasureInSaleBox(Zone zone)
            => Box?.BlueprintName == "GleanersSaleBox" && Box.GetPart<ContainerPart>() is { IsLocked: false } container
                && Box.GetPart<DeliveryStoragePart>()?.ReadMeasures(zone) == 1 && container.Contents.Count == 1
                ? container.Contents[0] : null;

        private Cell PickupCell(Zone zone) => HasPickupStance ? zone?.GetCell(PickupX, PickupY) : null;

        private bool ValidPickup(Zone zone) => !HasPickupStance || PickupCell(zone) is { } stance
            && zone.GetEntityCell(ParentEntity) is { } post && stance != post
            && Math.Max(Math.Abs(stance.X - post.X), Math.Abs(stance.Y - post.Y)) == 1;

        private bool AtPickup(Zone zone) => !HasPickupStance
            ? SpatialQuery.Distance(zone, Buyer, ParentEntity) <= 1
            : PickupCell(zone) is { } stance && zone.GetEntityCell(Buyer) == stance
                && LocalPorterPart.ClearStep(Buyer, zone, stance);

        private static string PickupBearing(Cell post, Cell stance)
            => SoundingRodPart.Bearing(stance.X - post.X, stance.Y - post.Y);

        private List<Cell> ToPost(Zone zone, Cell stance = null)
            => LocalPorterPart.Route(Buyer, ParentEntity, zone, stance == null ? null : cell => cell == stance);
        private List<Cell> ToWell(Zone zone, Cell start = null)
            => LocalPorterPart.RouteToCell(Buyer, zone.GetCell(GleanersBuyerSite.WellX, GleanersBuyerSite.WellY), zone, AtHome, start);
        private bool AtHome(Cell cell) => cell?.X == HomeX && cell.Y == HomeY;

        private bool Claim(InventoryTransaction tx, Entity actor) => tx.TryClaim(ParentEntity, actor, BookPrefix)
            && tx.TryClaim(Buyer, actor, BookPrefix) && tx.TryClaim(Box, actor, BookPrefix)
            && (Cargo == null || tx.TryClaim(Cargo, actor, BookPrefix));

        private bool Execute(Func<InventoryTransaction, bool> action)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (!action(tx)) return false;
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("ai", "GleanersClayPurchaseInterrupted", Buyer, Box,
                    payload: new { phase = Phase.ToString(), error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }

        private bool PickupEvent(Entity target, string name)
        {
            var e = GameEvent.New(name);
            e.SetParameter("Actor", (object)Buyer);
            e.SetParameter("Item", (object)Box);
            return target.FireEventAndRelease(e);
        }

        private bool Pause(string reason)
        {
            Note = reason;
            return false;
        }

        private static bool Exact(Entity entity, Zone zone) => WorldResourceActions.Ground(entity, zone)
            && zone.GetReadOnlyEntities().Count(e => e.ID == entity.ID) == 1;

        private string Key(string prefix, Entity actor) => $"{prefix}{ParentEntity.ID}|{actor.ID}|{Revision}";
        internal static bool Is(string command, string prefix) => command?.StartsWith(prefix, StringComparison.Ordinal) == true;
    }

    public sealed class GleanersClayBuyerRolePart : Part, IPostCommitInventoryActionNotification, IDescribeQuickWorldState
    {
        public override string Name => "GleanersClayBuyerRole";
        public Entity Post;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 25;
        public bool OwnsInventoryReceipt(string command) => GleanersClayBuyerPart.Is(command, GleanersClayBuyerPart.ReleasePrefix);
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        private GleanersClayBuyerPart OrderPart
            => Post?.GetPart<GleanersClayBuyerPart>() is { } purchase && purchase.Buyer == ParentEntity ? purchase : null;

        public string DescribeState(DescribeContext context) => OrderPart?.DescribeState(context);

        public override bool HandleEvent(GameEvent e)
        {
            var purchase = OrderPart;
            if (purchase == null) return true;
            if (e.ID == "Died" && e.GetParameter<Entity>("Target") == ParentEntity)
            {
                purchase.BuyerDied(e.GetParameter<Zone>("Zone") ?? Post.SpatialZone);
                return true;
            }
            if (e.ID == AIBoredEvent.ID)
            {
                if (!purchase.TakeIdleTurn(ParentEntity.SpatialZone)) return true;
                e.Handled = true;
                return false;
            }
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            return purchase.HandleBuyerAction(actor, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone, e);
        }
    }
}

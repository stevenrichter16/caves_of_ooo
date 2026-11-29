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
    public sealed class WestBankProduceOrderPart : Part, IPostCommitInventoryActionNotification, IDescribeState, IMenuStatus
    {
        public const string PostID = "morrowfast-west-bank-produce";
        private const string SellPrefix = "WestBankProduceSell:";
        private const string SellAction = "WestBankSellHearthbulb";
        private const string SendPrefix = "WestBankProduceSend:";
        private const string ReclaimPrefix = "WestBankProduceReclaim:";
        private const string Crop = "Hearthbulb";
        private const string Cooked = "RoastedHearthbulb";
        private const int Price = 8;
        private const int X = 22;
        private const int Y = 14;

        public override string Name => "WestBankProduceOrder";
        public int Budget;
        public Entity PaidSeller;
        public Entity ReceivedCrop;
        public Entity Courier;
        public Entity PendingCrop;
        public Entity PendingSeller;
        public string CourierAttempt;
        public string Note;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(SellPrefix, StringComparison.Ordinal) == true;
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
            if (ReceivedCrop != null && PaidSeller != null) return "Pell’s order is filled. The hearthbulb is held here for The Dry Hem.";
            if (HasReservedCrop())
                return context.Viewer == PendingSeller && !string.IsNullOrEmpty(Note)
                    && CellStatusReadout.IsDisclosedCell(context.Zone, context.Zone.GetEntityCell(Courier))
                    ? Note : "Mira is bringing a hearthbulb for this order. Pell pays on delivery.";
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
                if (!Open(zone)) return true;
                var actions = e.GetParameter<InventoryActionList>("Actions");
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
            e.Handled = tx != null && Accept(actor, zone, command, tx);
            return !e.Handled;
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
            if (!Funded(zone) || !Payable(seller, zone) || !stillAuthorized()
                || !IsRawBulb(crop) || Count(crop) != 1 || !WorldResourceActions.Carried(custodian, crop)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(crop, seller, command)) return false;
            var pack = custodian.GetPart<InventoryPart>();
            var stock = ParentEntity.GetPart<InventoryPart>();
            if (!MoveSingle(pack, stock, crop, tx)) return false;
            ChangeReservation(tx, null, null, CourierAttempt);
            tx.Do(() => { Budget = 0; PaidSeller = seller; ReceivedCrop = crop; },
                () => { Budget = Price; PaidSeller = null; ReceivedCrop = null; });
            tx.DeferCurrencyCredit(seller, Price);
            tx.BeforeCommit(() => stillAuthorized() && Payable(seller, zone) && BuyerPresent(zone)
                && zone.GetReadOnlyEntities().Count(owner => owner.ID == PostID) == 1
                && custodian.GetPart<InventoryPart>() == pack && ParentEntity.GetPart<InventoryPart>() == stock
                && stock.Objects.Count == 1 && stock.EquippedItems.Count == 0 && stock.Objects[0] == crop
                && WorldResourceActions.Carried(ParentEntity, crop) && IsRawBulb(crop) && Count(crop) == 1
                && Budget == 0 && PaidSeller == seller && ReceivedCrop == crop && PendingCrop == null);
            tx.AfterCommit(() =>
            {
                MessageLog.Add(custodian == seller ? $"You leave one hearthbulb for The Dry Hem and receive {Price} drams."
                    : $"Mira delivers your hearthbulb to Pell. You receive {Price} drams.");
                Diag.Record("event", "WestBankProduceReceived", seller, ParentEntity,
                    new { item = crop.ID, carrier = custodian.ID, drams = Price });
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
            && (command.StartsWith(SendPrefix, StringComparison.Ordinal) || command.StartsWith(ReclaimPrefix, StringComparison.Ordinal));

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
                    if (PendingSeller == seller && FitsOne(seller))
                        actions?.AddAction("WestBankReclaimHearthbulb", "take back your hearthbulb", ReclaimKey(seller), 'v', 45, time: ActionTime.OneAction);
                    return true;
                }
                if (OfferedCrop(seller, zone) is not { } crop) return true;
                var route = DeliveryRoute(courier, zone);
                if (!FitsOne(courier) || !LocalPorterPart.CanDoLocalWork(courier, zone) || route == null)
                    actions?.AddDisabled("WestBankSendHearthbulb", "send one hearthbulb with Mira", "west-bank-courier-unavailable",
                        "Mira needs room to carry the bulb and a clear way to the counter.", 'v', 45);
                else
                    actions?.AddActionWithHint("WestBankSendHearthbulb", "send one hearthbulb with Mira", SendKey(seller, crop),
                        $"Pell pays {Price} drams when Mira delivers it. {route.Count} steps to the counter.", 'v', 45, time: ActionTime.OneAction);
                return true;
            }

            string command = e.GetStringParameter("Command");
            if (!IsCourierCommand(command) || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx) return true;
            e.Handled = command.StartsWith(SendPrefix, StringComparison.Ordinal)
                ? Send(seller, courier, zone, command, tx) : Reclaim(seller, courier, zone, command, tx);
            return !e.Handled;
        }

        private bool Send(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            var crop = OfferedCrop(seller, zone);
            if (crop == null || command != SendKey(seller, crop) || !CanDispatch(courier, zone)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)
                || !tx.TryClaim(crop, seller, command)) return false;
            crop = SingleUnit(seller, zone, crop, tx);
            if (!AtCourier(seller, courier, zone) || !Open(zone) || !CanDispatch(courier, zone)
                || !IsRawBulb(crop) || !WorldResourceActions.Carried(seller, crop)
                || !tx.TryClaim(crop, seller, command)) return false;
            var source = seller.GetPart<InventoryPart>();
            var custody = courier.GetPart<InventoryPart>();
            if (!MoveSingle(source, custody, crop, tx)) return false;
            ChangeReservation(tx, seller, crop, Guid.NewGuid().ToString("N"));
            tx.BeforeCommit(() => AtCourier(seller, courier, zone) && Funded(zone) && Payable(seller, zone)
                && PendingSeller == seller && PendingCrop == crop && HasReservedCrop()
                && seller.GetPart<InventoryPart>() == source && courier.GetPart<InventoryPart>() == custody
                && LocalPorterPart.FitsWeight(courier, crop, 1, alreadyCarried: true, out _)
                && LocalPorterPart.CanDoLocalWork(courier, zone) && DeliveryRoute(courier, zone) != null);
            tx.AfterCommit(() => MessageLog.Add("Mira takes one hearthbulb. Pell will pay when it reaches the counter."));
            return true;
        }

        private bool Reclaim(Entity seller, Entity courier, Zone zone, string command, InventoryTransaction tx)
        {
            if (!HasReservedCrop() || PendingSeller != seller || command != ReclaimKey(seller) || !FitsOne(seller)
                || !tx.TryClaim(ParentEntity, seller, command) || !tx.TryClaim(courier, seller, command)
                || !tx.TryClaim(PendingCrop, seller, command)) return false;
            var crop = PendingCrop;
            var source = courier.GetPart<InventoryPart>();
            var pack = seller.GetPart<InventoryPart>();
            if (!MoveSingle(source, pack, crop, tx)) return false;
            ChangeReservation(tx, null, null, CourierAttempt);
            tx.BeforeCommit(() => AtCourier(seller, courier, zone) && PendingCrop == null && PendingSeller == null
                && courier.GetPart<InventoryPart>() == source && seller.GetPart<InventoryPart>() == pack
                && WorldResourceActions.Carried(seller, crop) && IsRawBulb(crop) && Count(crop) == 1
                && LocalPorterPart.FitsWeight(seller, crop, 1, alreadyCarried: true, out _));
            tx.AfterCommit(() => MessageLog.Add("Mira gives back the same hearthbulb."));
            return true;
        }

        internal bool TryAdvanceCourier(Entity courier, Zone zone)
        {
            if (!CourierPresent(courier, zone) || !ActiveZone(zone)) return false;
            if (!HasReservedCrop())
            {
                ClearPendingCargo();
                return GoBackToTrail(courier, zone);
            }
            if (!Funded(zone) || !Payable(PendingSeller, zone)) return Pause("Mira is holding your hearthbulb. You can take it back.");
            if (!LocalPorterPart.CanDoLocalWork(courier, zone)
                || !LocalPorterPart.FitsWeight(courier, PendingCrop, 1, alreadyCarried: true, out _))
                return Pause("Mira is waiting until she can carry the hearthbulb safely.");

            var route = DeliveryRoute(courier, zone);
            if (route == null) return Pause("Mira is waiting. The approach to the counter is blocked.");
            var crop = PendingCrop;
            var seller = PendingSeller;
            bool CurrentOrder() => Funded(zone) && Payable(seller, zone) && PendingCrop == crop
                && PendingSeller == seller && HasReservedCrop() && LocalPorterPart.CanDoLocalWork(courier, zone)
                && LocalPorterPart.FitsWeight(courier, crop, 1, alreadyCarried: true, out _);
            if (route.Count == 0)
                return Deliver(courier, seller, crop, zone) || Pause("Mira is holding your hearthbulb. You can take it back.");
            if (!Step(courier, zone, route[0], CurrentOrder)) return Pause("Mira is waiting. The approach to the counter is blocked.");
            Note = null;
            return true;
        }

        internal void OnCourierDied(Entity courier)
        {
            if (IsCurrentCourier(courier)) ClearPendingCargo();
        }

        private void ClearPendingCargo()
        {
            PendingCrop = PendingSeller = null;
            Note = null;
        }

        private bool Deliver(Entity courier, Entity seller, Entity crop, Zone zone)
        {
            bool AtLanding() => CounterCurrent(zone) && CourierPresent(courier, zone)
                && zone.GetEntityPosition(courier) == (X - 1, Y) && LocalPorterPart.CanDoLocalWork(courier, zone);
            var tx = new InventoryTransaction();
            try
            {
                if (!HasReservedCrop() || !StageReceipt(seller, courier, crop, "WestBankCourierDelivery", tx, AtLanding)) return false;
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

        private bool GoBackToTrail(Entity courier, Zone zone)
        {
            var home = zone.GetCell(WestBankProduceCourierPart.CourierHomeX, WestBankProduceCourierPart.CourierHomeY);
            if (zone.GetEntityCell(courier) == home || !LocalPorterPart.CanDoLocalWork(courier, zone)) return false;
            var nearHome = zone.GetCell(home.X - 1, home.Y);
            var route = LocalPorterPart.RouteToCell(courier, nearHome, zone, cell => cell == home);
            return route is { Count: > 0 } && Step(courier, zone, route[0],
                () => CourierPresent(courier, zone) && !HasReservedCrop() && LocalPorterPart.CanDoLocalWork(courier, zone));
        }

        private static bool Step(Entity courier, Zone zone, Cell next, Func<bool> authorized)
        {
            var here = zone.GetEntityCell(courier);
            return here != null && MovementSystem.TryMoveChecked(courier, zone, next.X - here.X, next.Y - here.Y,
                () => zone.GetEntityCell(courier) == here && authorized() && LocalPorterPart.ClearStep(courier, zone, next));
        }

        private static List<Cell> DeliveryRoute(Entity courier, Zone zone)
        {
            var landing = zone.GetCell(X - 1, Y);
            if (!LocalPorterPart.ClearStep(courier, zone, landing)) return null;
            return LocalPorterPart.RouteToCell(courier, zone.GetCell(X, Y), zone, cell => cell == landing);
        }

        private bool Pause(string note) { Note = note; return true; }

        private void ChangeReservation(InventoryTransaction tx, Entity seller, Entity crop, string attempt)
        {
            var oldSeller = PendingSeller;
            var oldCrop = PendingCrop;
            string oldAttempt = CourierAttempt;
            string oldNote = Note;
            tx.Do(() => { PendingSeller = seller; PendingCrop = crop; CourierAttempt = attempt; Note = null; },
                () => { PendingSeller = oldSeller; PendingCrop = oldCrop; CourierAttempt = oldAttempt; Note = oldNote; });
        }

        private bool AtPost(Entity actor, Zone zone) => actor?.HasTag("Player") == true
            && RouteWorkMenu.ActorReady(actor, zone) && CounterCurrent(zone) && WorldResourceActions.Nearby(actor, ParentEntity, zone);

        private bool CounterCurrent(Zone zone) => ParentEntity?.ID == PostID && WorldResourceActions.Ground(ParentEntity, zone)
            && ParentEntity.GetPart<WestBankProduceOrderPart>() == this && MorrowfastSceneRuntime.GetState(zone)?.WestBankProducePostPlaced == true
            && zone.GetEntityPosition(ParentEntity) == (X, Y) && ActiveZone(zone);

        private static bool ActiveZone(Zone zone) => zone?.ZoneID == MorrowfastSceneRuntime.ZoneID
            && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);

        private bool IsCurrentCourier(Entity courier) => courier != null && courier == Courier
            && courier.ID == WestBankProduceCourierPart.CourierId && courier.GetPart<WestBankProduceCourierPart>()?.Counter == ParentEntity;

        private bool CourierPresent(Entity courier, Zone zone) => IsCurrentCourier(courier)
            && LocalGatheringClaims.Alive(courier) && WorldResourceActions.Ground(courier, zone);

        private bool AtCourier(Entity seller, Entity courier, Zone zone) => ActiveZone(zone) && CourierPresent(courier, zone)
            && seller?.HasTag("Player") == true && RouteWorkMenu.ActorReady(seller, zone) && WorldResourceActions.Nearby(seller, courier, zone);

        private bool HasReservedCrop() => PendingSeller != null && IsCurrentCourier(Courier) && LocalGatheringClaims.Alive(Courier)
            && IsRawBulb(PendingCrop) && Count(PendingCrop) == 1 && WorldResourceActions.Carried(Courier, PendingCrop);

        private static bool FitsOne(Entity actor)
        {
            if (actor.GetPart<InventoryPart>() is not { } pack) return false;
            long loaded = (long)pack.GetCarriedWeight() + 1;
            return loaded > 0 && loaded <= pack.GetMaxCarryWeight() && (pack.MaxWeight < 0 || loaded <= pack.MaxWeight);
        }

        private bool CanDispatch(Entity courier, Zone zone) => FitsOne(courier) && LocalPorterPart.CanDoLocalWork(courier, zone)
            && DeliveryRoute(courier, zone) != null;

        private static bool Payable(Entity seller, Zone zone) => LocalGatheringClaims.Alive(seller)
            && zone?.GetEntityCell(seller) != null && TradeSystem.GetDrams(seller) <= int.MaxValue - Price;

        private static bool BuyerPresent(Zone zone) =>
            LocalGatheringClaims.Alive(MorrowfastSceneRuntime.FindOwner(zone, "western-shopkeeper"));

        private bool Funded(Zone zone) => CounterCurrent(zone) && zone.GetReadOnlyEntities().Count(owner => owner.ID == PostID) == 1
            && Budget == Price && PaidSeller == null && ReceivedCrop == null && BuyerPresent(zone)
            && ParentEntity.GetPart<InventoryPart>() is { } stock && stock.Objects.Count == 0 && stock.EquippedItems.Count == 0;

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
        private string SendKey(Entity seller, Entity crop) => $"{SendPrefix}{CourierAttempt}:{seller.ID}:{Courier.ID}:{crop.ID}:{Count(crop)}";
        private string ReclaimKey(Entity seller) => $"{ReclaimPrefix}{CourierAttempt}:{seller.ID}:{PendingCrop.ID}";
    }
}

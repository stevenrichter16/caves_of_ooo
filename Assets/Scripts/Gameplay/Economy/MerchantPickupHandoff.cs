using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    internal interface IPorterDuty
    {
        bool HasActiveDuty { get; }
    }

    public sealed partial class MerchantPickupPart
    {
        private const string Handoff = "MerchantHandoff|";
        public Entity LoadingPost;
        public int LoadingX, LoadingY;
        /// <summary>Where a seller on foot hands the goods over, when there is such a place.</summary>
        internal string HandoffPlace => LoadingPost?.GetDisplayName();

        private bool UsesPublicHandoff => LoadingPost != null || LoadingX != 0 || LoadingY != 0
            || MorrowfastContent.IsSecondBowlMerchant(Buyer);

        private Cell PermittedBoxVerge(Zone zone, bool westBank = false) =>
            LoadingPost?.GetPart<MerchantPickupHandoffPart>() is { } handoff && handoff.Buyer == Buyer
                ? handoff.BoxVerge(zone, westBank) : null;

        private bool UsesWestBankBox(Entity source, Zone zone) =>
            zone.GetEntityCell(source) is { } cell && MorrowfastContent.WestBridgeVergeCell(zone) == cell
            && PermittedBoxVerge(zone, westBank: true) == cell;

        private static bool IsHandoffCommand(string command) => command?.StartsWith(Handoff, StringComparison.Ordinal) == true;

        private bool LoadingPointCurrent(Zone zone) => LoadingPost != null && CurrentZone(zone)
            && WorldResourceActions.Ground(LoadingPost, zone) && zone.GetEntityPosition(LoadingPost) == (LoadingX, LoadingY)
            && LoadingPost.GetPart<MerchantPickupHandoffPart>()?.Buyer == Buyer && LoadingPost.HasPart<InventoryPart>();

        internal List<Cell> ReturnViaLoadingPoint(Zone zone) => LoadingPost != null && CurrentZone(zone)
            ? LocalPorterPart.RouteToCell(Worker, zone.GetCell(LoadingX, LoadingY), zone) : null;

        private bool CarrierAvailableForBooking(Zone zone) => LocalPorterPart.CanDoLocalWork(Worker, zone)
            && !Worker.Parts.Exists(part => part is IPorterDuty { HasActiveDuty: true });

        private bool AcceptsCampBox(Entity box, Zone zone)
        {
            if (!FieldSitePart.StandingBox(box, zone)) return false;
            return !UsesPublicHandoff || PermittedBoxVerge(zone) == zone.GetEntityCell(box) || UsesWestBankBox(box, zone);
        }

        private bool HandoffReady(Entity actor, Zone zone, bool reserved = false) => LoadingPointCurrent(zone)
            && PreparationActions.CurrentActor(actor, zone) && WorldResourceActions.Nearby(actor, LoadingPost, zone)
            && BuyerCurrent(zone) && CarrierCurrent(zone) && !TradeSystem.TraderUnableToTrade(Buyer, out _)
            && !FactionManager.IsHostile(Buyer, actor) && CarrierAvailableForBooking(zone)
            && (reserved || !Active && Payout == 0 && Revision < int.MaxValue && !LocalPorterReservationPart.Blocks(LoadingPost));

        private IEnumerable<Quote> HandoffQuotes(Entity actor, Zone zone, Action<string> refusal = null)
        {
            if (!HandoffReady(actor, zone) || LoadingPost.GetPart<InventoryPart>().Objects.Count != 0
                || actor.GetPart<InventoryPart>() is not { } pack)
            {
                refusal?.Invoke("The courier can't take a load here right now.");
                yield break;
            }
            foreach (var cargo in pack.Objects)
            {
                // A stack larger than one handoff is not refused: the courier takes the
                // eligible part and the rest stays in the seller's pack.
                if (!Accepts(cargo?.BlueprintName) || !UsableForBuyer(cargo)
                    || !WorldResourceActions.Carried(actor, cargo, single: false) || LocalPorterReservationPart.Blocks(cargo)
                    || !TradeSystem.CanBeTraded(cargo, actor, Buyer, "Sell")) continue;
                int units = CarryableUnits(cargo, WorkshopQuenchStock.IntakeRoom(this));
                if (units < 1)
                {
                    refusal?.Invoke("The courier can't fit this load.");
                    continue;
                }
                if (QuoteFor(actor, zone, LoadingPost, cargo, out string wait, units: units) is { } offer) yield return offer;
                else refusal?.Invoke(wait ?? "For this load the buyer needs funds for both the goods and the fare.");
                foreach (var route in SavedWalks(actor))
                    if (QuoteFor(actor, zone, LoadingPost, cargo, out _, units: units, recorded: route) is { } guided)
                        yield return guided;
            }
        }

        private int CarryableUnits(Entity cargo, int allowance)
        {
            int held = Count(cargo);
            if (held <= 0 || allowance <= 0) return 0;
            int unitWeight = HandlingService.GetWeight(cargo);
            if (!LocalPorterPart.FitsWeight(Worker, cargo, unitWeight, false, out int free)) return 0;
            int units = Math.Min(Math.Min(held, MaxUnits), Math.Min(allowance, free / unitWeight));
            return units < held && cargo.GetPart<StackerPart>()?.CanSplit() != true ? 0 : units;
        }

        private void AddHandoffs(Entity actor, Zone zone, InventoryActionList actions)
        {
            bool offered = false;
            string reason = null;
            foreach (var quote in HandoffQuotes(actor, zone, wait => reason ??= wait))
            {
                int kept = Count(quote.Cargo) - quote.Units;
                string keep = kept > 0 ? $", keep {kept}" : "";
                string via = quote.Walk == null ? "" : $" via {quote.Walk.Route.Name}";
                string rest = kept > 0 ? $" One handoff takes up to {MaxUnits}; the other {kept} {(kept == 1 ? "stays" : "stay")} in your pack." : "";
                actions.AddActionWithHint("Hand off merchant delivery", $"send {LotText(quote)} to {PickupBuyerName} ({DramAmount(quote.Price)}){via}{keep}",
                    quote.Command, $"{Worker.GetDisplayName()} collects here. {DeliveryTerms(quote)}{rest}",
                    'v', 55, time: ActionTime.OneAction);
                if (quote.Walk == null)
                    BookedFreightWalk.AddOccupiedStartRows(actions, "Hand off merchant delivery", actor, Worker,
                        zone.GetEntityCell(Buyer), loadedFrom: zone.GetEntityCell(LoadingPost));
                offered = true;
            }
            if (!offered)
                actions.AddDisabled("Hand off merchant delivery", $"send {MaterialName} to {Buyer.GetDisplayName()}", "merchant-handoff-not-ready",
                    reason ?? $"Bring tradeable {MaterialName}. One handoff takes up to {MaxUnits}.", 'v', 55);
        }

        private bool TryHandoff(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            Quote chosen = null;
            foreach (var quote in HandoffQuotes(actor, zone))
                if (quote.Command == command) { chosen = quote; break; }
            if (chosen == null || !Claim(tx, actor, chosen.Cargo) || !tx.TryClaim(LoadingPost, actor, Name)) return false;
            var cargo = chosen.Cargo;
            var from = actor.GetPart<InventoryPart>();
            var to = LoadingPost.GetPart<InventoryPart>();
            var source = InventoryTransferSnapshot.Capture(from);
            var destination = InventoryTransferSnapshot.Capture(to, cargo);
            tx.Do(null, source.Restore);
            if (chosen.Units < Count(cargo))
            {
                // Only the eligible units leave the pack. The split unit is a new entity,
                // so the destination receipt is taken after it exists.
                Entity lot = null;
                if (!source.Apply(() => (lot = cargo.GetPart<StackerPart>()?.SplitStack(chosen.Units)) != null)) return false;
                from.RefreshHandlingCarryPenalty();
                cargo = lot;
                chosen = chosen.For(lot);
                destination = InventoryTransferSnapshot.Capture(to, cargo);
            }
            else if (!source.Apply(() => from.RemoveObject(cargo))) return false;
            tx.Do(null, destination.Restore);
            if (!destination.Apply(() => to.AddRetrievedObject(cargo))) return false;
            return Reserve(actor, LoadingPost, chosen, zone, tx);
        }
    }

    // The public loading point stores only the exact reserved lot in its pack.
    public sealed class MerchantPickupHandoffPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        public override string Name => "MerchantPickupHandoff";
        public Entity Buyer;
        private MerchantPickupPart OrderPart => Buyer?.GetPart<MerchantPickupPart>() is { } order
            && order.LoadingPost == ParentEntity ? order : null;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public void AppendMenuStatus(DescribeContext context, List<string> lines) => OrderPart?.AppendMenuStatus(context, lines);
        public bool OwnsInventoryReceipt(string command) => OrderPart?.OwnsInventoryReceipt(command) == true;
        internal Cell BoxVerge(Zone zone, bool westBank = false) => MorrowfastContent.SecondBowlBoxVerge(zone, ParentEntity, westBank);
        public string DescribeState(DescribeContext context)
        {
            var pickup = OrderPart;
            if (pickup == null) return null;
            string order = pickup.DescribeState(context);
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            bool east = BoxVerge(zone) != null, west = BoxVerge(zone, westBank: true) != null;
            if (!east && !west) return order;
            string place = east && west ? "two steps south of this sign or on the mark southwest of Pell’s counter"
                : east ? "two steps south of this sign" : "on the mark southwest of Pell’s counter";
            string instruction = $"Set a camp box {place}. Put {pickup.MaterialName} inside and book with Sella.";
            return order == null ? instruction : order + "\n" + instruction;
        }
        public override bool HandleEvent(GameEvent e) => OrderPart?.HandleCounter(ParentEntity, e) ?? true;
    }
}

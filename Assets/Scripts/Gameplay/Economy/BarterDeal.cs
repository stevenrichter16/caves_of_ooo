using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// EC6b (Docs/ECONOMY-SYSTEM.md §12.3): a deal between the player and one trader. The player gives lines
    /// from their pack (each valued at its sell price) and takes lines from the trader's shelf (each valued at
    /// its buy price); a line may hold part of a stack, so salt can be small change. Prices come from the whole
    /// existing pipeline (performance, standing, place, regional value).
    ///
    /// <para>Settlement follows the trader's <see cref="Tender"/>: a barter trader accepts when what is given
    /// is worth at least what is taken, moves no drams and keeps any surplus; a dram trader settles the
    /// difference in drams either way. A deal is a mutable model for the trade screen; <see cref="Barter.TryDeal"/>
    /// executes it in one transaction and re-reads every value there.</para>
    /// </summary>
    public sealed class BarterDeal
    {
        public readonly struct Line
        {
            public readonly Entity Item; public readonly int Count;
            internal readonly PieceLot Lot;
            public Line(Entity item, int count) : this(item, count, null) { }
            internal Line(Entity item, int count, PieceLot lot) { Item = item; Count = count; Lot = lot; }
        }

        // Capture both halves of the receipt when it opens. A kit can be
        // settled with another item, so the payment goods matter just as
        // much as the pieces being bought. This never survives the prompt.
        internal sealed class Review
        {
            private readonly TenderKind tender;
            private readonly string load;
            private readonly List<(Entity item, string id, bool buying, int count, int units,
                int price, string name, string state, bool broken, int? hp, bool? locked, int? contents)> entries = new();

            internal Review(BarterDeal deal)
            {
                tender = deal.Tender;
                load = deal.PackPreview(out _);
                void Note(Line line, bool buying)
                {
                    var item = line.Item;
                    var box = item.GetPart<ContainerPart>();
                    entries.Add((item, item.ID, buying, line.Count, Units(item),
                        deal.QuoteLine(item, buying, line.Count), StorageLabels.ChoiceName(item, false),
                        MerchantStockService.Key(buying ? deal.Trader : deal.Player, item),
                        item.HasEffect<BrokenEffect>(), item.GetPart<DestructiblePart>()?.HP, box?.Locked, box?.Contents?.Count));
                }
                foreach (var line in deal.Gives) Note(line, false);
                foreach (var line in deal.Takes) Note(line, true);
            }

            internal bool Matches(BarterDeal deal)
            {
                if (tender != Core.Tender.For(deal.Trader)) return false;
                var current = new Review(deal);
                return load == current.load && entries.SequenceEqual(current.entries);
            }
        }

        internal static string PanelName(Entity item)
        {
            string name = StorageLabels.ChoiceName(item, includeStackCount: false);
            if (item.GetPart<PackableFixturePart>() is { PlacementSerial: > 0 }) name += " · used";
            if (item.GetPart<DestructiblePart>() is {} wood && wood.HP < wood.MaxHP)
                name += $" · {wood.HP}/{wood.MaxHP} HP";
            return name;
        }

        // One counter row can refer to several whole objects. It never grants
        // StackCount, splitting, or permission to replace a selected member.
        internal sealed class PieceLot
        {
            readonly string key;
            readonly List<(Entity item, string id)> members = new List<(Entity, string)>();
            internal readonly bool Buying;
            internal readonly int UnitPrice;
            internal int Count => members.Count;
            internal Entity At(int n) => members[n].item;
            internal int Price(int n) => Clamp((long)UnitPrice * n);
            internal PieceLot(string key, int price, bool buying) { this.key = key; UnitPrice = price; Buying = buying; }
            internal void Add(Entity item) => members.Add((item, item.ID));
            internal bool Contains(Entity item) => members.Exists(m => m.item == item);
            internal bool Matches(Entity owner, Entity item)
            {
                var pack = owner.GetPart<InventoryPart>();
                return members.Exists(m => m.item == item && m.id == item.ID)
                    && pack != null && pack.Objects.Count(i => i?.ID == item.ID) == 1
                    && MerchantStockService.OrderPieceKey(owner, item) == key;
            }
            internal bool OfferedBy(Entity trader, Entity player, Entity item)
            {
                if (!Matches(Buying ? trader : player, item)) return false;
                double performance = TradeSystem.GetTradePerformance(player);
                return Buying ? TradeSystem.GetBuyPrice(item, performance, trader) == UnitPrice
                    : PlaceDemandPart.PremiumUnits(trader, item, 1) == 0
                        && TradeSystem.GetSellPrice(item, performance, trader) == UnitPrice;
            }

            internal (int Budget, int Units, bool ReceiverLimited) CashLimit(Entity player, Entity trader)
            {
                var limit = TradeSystem.GetCashLimit(player, trader, At(0), Buying);
                return (limit.Budget, Math.Min(Count, limit.Budget / UnitPrice), limit.ReceiverLimited);
            }
        }

        internal int Marked(PieceLot lot) => (lot.Buying ? takes : gives).Count(line => lot.Contains(line.Item));

        // A redraw can change which physical pieces a counter row represents.
        // Preserve the other rows, but never rebind a marked prefix by count.
        internal bool DropChangedLots(IEnumerable<PieceLot> shelf, bool buying)
        {
            var lines = buying ? takes : gives;
            var stale = new HashSet<PieceLot>();
            foreach (var group in lines.Where(line => line.Lot != null).GroupBy(line => line.Lot))
            {
                var selected = group.Select(line => line.Item).ToArray();
                var current = shelf.FirstOrDefault(lot => lot.Contains(selected[0]));
                if (current == null || current.Count < selected.Length
                    || selected.Where((item, i) => current.At(i) != item || !group.Key.OfferedBy(Trader, Player, item)).Any())
                    stale.Add(group.Key);
            }
            if (stale.Count == 0) return false;
            lines.RemoveAll(line => stale.Contains(line.Lot));
            MerchantStockService.TrackOffer(this);
            return true;
        }

        // Keep the original IDs even when the counter has been redrawn. The
        // transfer still claims, checks, and moves every physical member.
        internal bool SetPieces(PieceLot lot, int count)
        {
            if (Tender == TenderKind.None || count < 0 || count > lot.Count || Marked(lot) == count) return false;
            var lines = lot.Buying ? takes : gives;
            int index = lines.FindIndex(line => lot.Contains(line.Item));
            for (int i = 0; i < count; i++)
            {
                var item = lot.At(i);
                if (!lot.OfferedBy(Trader, Player, item) || !TradeSystem.CanBeTraded(item, Player, Trader, lot.Buying ? "Buy" : "Sell")) return false;
            }
            lines.RemoveAll(line => lot.Contains(line.Item));
            if (index < 0) index = lines.Count;
            for (int i = 0; i < count; i++) lines.Insert(index + i, new Line(lot.At(i), 1, lot));
            MerchantStockService.TrackOffer(this);
            return true;
        }

        // Display and receipts only. Settlement checks each physical transfer.
        internal IReadOnlyList<Line> Summary(bool buying)
        {
            var lines = buying ? takes : gives;
            if (!lines.Exists(line => line.Lot != null)) return lines;
            var result = new List<Line>();
            foreach (var line in lines)
            {
                if (line.Lot == null) result.Add(line);
                else if (!result.Exists(prior => prior.Lot == line.Lot))
                    result.Add(new Line(line.Item, lines.Count(other => other.Lot == line.Lot), line.Lot));
            }
            return result;
        }

        public Entity Player { get; }
        public Entity Trader { get; }
        /// <summary>What the trader accepts, read when the deal is opened (the offer re-reads it).</summary>
        public TenderKind Tender { get; }
        /// <summary>The player's trade performance, read live so the screen never shows a stale price.</summary>
        public double Performance => TradeSystem.GetTradePerformance(Player);

        readonly List<Line> gives = new List<Line>(), takes = new List<Line>();

        public BarterDeal(Entity player, Entity trader)
        {
            Player = player; Trader = trader;
            Tender = trader == null || player == null ? TenderKind.None : Core.Tender.For(trader);
        }

        /// <summary>Units in an item: its stack count, or 1 for an unstackable item.</summary>
        public static int Units(Entity item) => item?.GetPart<StackerPart>()?.StackCount ?? 1;

        public IReadOnlyList<Line> Gives => gives;
        public IReadOnlyList<Line> Takes => takes;
        public bool IsEmpty => gives.Count == 0 && takes.Count == 0;
        public int Giving(Entity item) => CountIn(gives, item);
        public int Taking(Entity item) => CountIn(takes, item);

        internal enum LoadStatus { Fits, Overburdened, Blocked }

        // Preview only. The transaction still validates the physical transfers.
        // Goods leave the player first. A container has to fit when it enters,
        // whereas ordinary gear can exceed Strength and prevent movement.
        internal string PackPreview(out LoadStatus status)
        {
            status = LoadStatus.Fits;
            var pack = Player?.GetPart<InventoryPart>();
            var shelf = Trader?.GetPart<InventoryPart>();
            if (pack == null || shelf == null || IsEmpty) return "";
            long after = pack.GetCarriedWeight(), seller = shelf.GetCarriedWeight();
            int strength = Player.HasTag("Player") ? pack.GetMaxCarryWeight() : -1;
            Entity blocked = null;
            foreach (var line in gives)
            {
                long weight = (long)Math.Max(0, HandlingService.GetWeight(line.Item)) * line.Count;
                seller += weight;
                after -= weight;
            }
            foreach (var line in takes)
            {
                after += (long)Math.Max(0, HandlingService.GetWeight(line.Item)) * line.Count;
                if (strength >= 0 && after > strength && CarriedStorage.UsesCarriedContents(line.Item))
                    blocked ??= line.Item;
            }
            string label = $"Pack after trade   {after} lb";
            status = LoadStatus.Blocked;
            if (gives.Count > 0 && shelf.MaxWeight >= 0 && seller > shelf.MaxWeight)
                return label + "   ·   Trader can't carry the offer.";
            if (takes.Count > 0 && pack.MaxWeight >= 0 && after > pack.MaxWeight)
                return label + $"   ·   {after - pack.MaxWeight} lb over the pack limit.";
            if (blocked != null)
                return label + $"   ·   {blocked.GetDisplayName(false)} won't fit.";
            if (strength >= 0 && after > strength)
            {
                status = LoadStatus.Overburdened;
                return label + $"   ·   Overburdened by {after - strength} lb.";
            }
            status = LoadStatus.Fits;
            return label;
        }

        /// <summary>Quote this line in the order in which the goods were offered.
        /// Goods still outside the offer would be added after its current lines.</summary>
        public int QuoteLine(Entity item, bool buying, int count)
        {
            if (item == null || count <= 0) return 0;
            if (buying) return TradeSystem.GetBuyPrice(item, Performance, Trader, count, Earlier(takes, item));
            int pledged = 0;
            if (PlaceDemandPart.Of(Trader)?.Wanted(item) == true)
            {
                foreach (var line in gives)
                {
                    if (line.Item == item) break;
                    pledged += PlaceDemandPart.PremiumUnits(Trader, line.Item, line.Count, pledged);
                }
            }
            return TradeSystem.GetSellPrice(item, Performance, Trader, count, pledged, Earlier(gives, item));
        }

        /// <summary>Units of the same good in the lines ahead of this one: a shelf's price moves with every unit.</summary>
        static int Earlier(IEnumerable<Line> lines, Entity item)
        {
            int units = 0;
            foreach (var line in lines)
            {
                if (line.Item == item) break;
                if (line.Item?.BlueprintName == item.BlueprintName) units += line.Count;
            }
            return units;
        }

        internal static long TakesValue(IReadOnlyList<Line> lines, double performance, Entity trader)
        {
            long sum = 0;
            foreach (var l in lines) sum += TradeSystem.GetBuyPrice(l.Item, performance, trader, l.Count, Earlier(lines, l.Item));
            return sum;
        }

        /// <summary>Put <paramref name="count"/> units of an item from the player's pack into the deal (clamped to
        /// the stack; 0 removes the line). False when nothing changed or the item may not join: it is not in the
        /// pack, it may not be traded, or the trader keeps no shop.</summary>
        public bool SetGive(Entity item, int count) => Set(gives, item, count, Player, "Sell");

        /// <summary>As <see cref="SetGive"/>, for an item on the trader's shelf.</summary>
        public bool SetTake(Entity item, int count) => Set(takes, item, count, Trader, "Buy");

        public int GiveValue
        {
            get { return Clamp(GivesValue(gives, Performance, Trader)); }
        }
        /// <summary>
        /// What the trader pays for the lines given, in order. Lines of goods the
        /// trader's settlement is short of share the one need: each line is priced
        /// against what the lines before it left.
        /// </summary>
        internal static long GivesValue(IEnumerable<Line> lines, double performance, Entity trader)
        {
            long sum = 0; int pledged = 0;
            foreach (var l in lines)
            {
                sum += TradeSystem.GetSellPrice(l.Item, performance, trader, l.Count, pledged, Earlier(lines, l.Item));
                pledged += PlaceDemandPart.PremiumUnits(trader, l.Item, l.Count, pledged);
            }
            return sum;
        }
        public int TakeValue
        {
            get { return Clamp(TakesValue(takes, Performance, Trader)); }
        }
        /// <summary>What is given less what is taken; negative when the player is short.</summary>
        public int Balance => GiveValue - TakeValue;
        public int DramsFromPlayer => Tender == TenderKind.Drams ? Math.Max(0, -Balance) : 0;
        public int DramsToPlayer => Tender == TenderKind.Drams ? Math.Max(0, Balance) : 0;
        /// <summary>What a barter trader keeps over what it gives.</summary>
        public int Surplus => Tender == TenderKind.Barter ? Math.Max(0, Balance) : 0;

        internal bool TooManyForErrand => RoadTravelerPart.SinglePurchase(Trader)
            && (gives.Count > 1 || gives.Count == 1 && gives[0].Count > 1);

        /// <summary>The screen's preview: null when the deal is acceptable as it stands, else the reason: <c>no_shop</c>, <c>empty</c>,
        /// <c>short</c> (barter), <c>cannot_afford</c> or <c>trader_cannot_afford</c> (drams).</summary>
        public string Refusal()
        {
            if (Tender == TenderKind.None) return "no_shop";
            if (IsEmpty) return "empty";
            if (TooManyForErrand) return "single_purchase";
            int balance = Balance;
            if (Tender == TenderKind.Barter) return balance < 0 ? "short" : null;
            return MissingDrams(balance) > 0 ? (balance < 0 ? "cannot_afford" : "trader_cannot_afford") : null;
        }

        internal int MissingDrams(int balance)
        {
            var payer = balance < 0 ? Player : Trader;
            return Math.Max(0, Math.Abs(balance) - TradeSystem.GetDrams(payer));
        }

        /// <summary>Close the gap with salt (goods tagged <see cref="RegionalValue.SaltTag"/>). Short: first return
        /// the trader's salt already taken, then add the fewest units of the player's salt that cover the gap.
        /// Over: first take back the player's own salt, then take as many of the trader's salt units as keep the
        /// deal acceptable. Returns the units moved; 0 when there is no salt to move.</summary>
        public int BalanceWithSalt()
        {
            if (Tender == TenderKind.None) return 0;
            int moved = 0;
            if (Balance < 0)
            {
                moved += Step(takes, Trader, -1, () => Balance < 0);
                moved += Step(gives, Player, +1, () => Balance < 0);
            }
            else if (Balance > 0)
            {
                moved += Step(gives, Player, -1, () => Balance > 0, keepAcceptable: true);
                moved += Step(takes, Trader, +1, () => Balance > 0, keepAcceptable: true);
            }
            return moved;
        }

        // One unit at a time: prices round per line, so the exact fewest units are found by trying them.
        int Step(List<Line> side, Entity holder, int delta, Func<bool> more, bool keepAcceptable = false)
        {
            int moved = 0;
            foreach (var salt in SaltOf(holder))
            {
                while (more())
                {
                    int now = CountIn(side, salt), next = now + delta;
                    if (next < 0 || next > Units(salt)) break;
                    // A reserved or otherwise ineligible stack cannot make progress.
                    // Leave it alone and try the next stack instead.
                    if (!Set(side, salt, next, holder, side == gives ? "Sell" : "Buy", keepAcceptable)) break;
                    moved++;
                }
            }
            return moved;
        }

        static List<Entity> SaltOf(Entity holder)
        {
            var salt = new List<Entity>();
            var inv = holder?.GetPart<InventoryPart>();
            if (inv == null) return salt;
            foreach (var item in inv.Objects) if (item != null && item.HasTag(RegionalValue.SaltTag)) salt.Add(item);
            return salt;
        }

        bool Set(List<Line> side, Entity item, int count, Entity holder, string direction, bool keepAcceptable = false)
        {
            if (item == null || Tender == TenderKind.None) return false;
            var inv = holder?.GetPart<InventoryPart>();
            if (inv == null || !inv.Objects.Contains(item) || item.GetPart<CommercePart>() == null) return false;
            if (!TradeSystem.CanBeTraded(item, Player, Trader, direction)) return false;
            count = Math.Max(0, Math.Min(count, Units(item)));
            int index = side.FindIndex(l => ReferenceEquals(l.Item, item));
            Line before = index < 0 ? default : side[index];
            if (before.Count == count) return false;
            if (count == 0) side.RemoveAt(index);
            else if (index < 0) side.Add(new Line(item, count));
            else side[index] = new Line(item, count);
            if (keepAcceptable && Balance < 0)
            {
                // Discard this trial quote before publishing the offer. Restoring the
                // previous line in place must not depend on another trade permission.
                if (index < 0) side.RemoveAt(side.Count - 1);
                else if (count == 0) side.Insert(index, before);
                else side[index] = before;
                return false;
            }
            MerchantStockService.TrackOffer(this);
            return true;
        }

        static int CountIn(List<Line> side, Entity item)
        {
            foreach (var l in side) if (ReferenceEquals(l.Item, item)) return l.Count;
            return 0;
        }
        static int Clamp(long v) => (int)Math.Min(int.MaxValue, v);
    }

    /// <summary>
    /// EC6b: executes a <see cref="BarterDeal"/>. Every line in both directions, any stack splits and the dram
    /// settlement share one <see cref="InventoryTransaction"/>: a refused line, a missing item, a short purse or
    /// a pack too heavy leaves nothing changed. Values are re-read inside the transaction, so a deal composed
    /// earlier cannot carry stale prices. Diag: trade/Bartered or trade/BarterRejected (reason).
    /// </summary>
    public static class Barter
    {
        public static bool TryDeal(BarterDeal deal, out string failureReason)
            => TryReviewedDeal(deal, null, out failureReason);

        internal static bool TryReviewedDeal(BarterDeal deal, BarterDeal.Review review, out string failureReason)
        {
            failureReason = null;
            if (deal?.Player == null || deal.Trader == null) return Refuse(deal, "missing_participant", "The deal is missing a participant.", out failureReason);
            if (deal.Player.GetPart<InventoryPart>() == null || deal.Trader.GetPart<InventoryPart>() == null)
                return Refuse(deal, "missing_inventory", "An inventory is missing for this deal.", out failureReason);
            if (TradeSystem.TraderUnableToTrade(deal.Trader, out string state))
                return Refuse(deal, "trader_unable", $"The trader {state}.", out failureReason);
            // Only structure is checked here. Value and payment are judged once, inside the transaction, at
            // the moment of offer (EC6 mutation sweep: a second judge here hid the transaction's own check).
            if (deal.Tender == TenderKind.None) return Refuse(deal, "no_shop", Explain("no_shop"), out failureReason);
            if (deal.IsEmpty) return Refuse(deal, "empty", Explain("empty"), out failureReason);

            var command = new DealCommand(deal, review);
            var result = InventorySystem.ExecuteCommand(command, deal.Player);
            if (!result.Success) return Refuse(deal, command.Reason ?? "transfer_failed", result.ErrorMessage, out failureReason);
            bool shortage = PlaceDemandPart.Credit(deal.Trader, command.Supply);

            MerchantStockService.ForgetOffer(deal);
            string receipt = Receipt(command) + command.SaleNote?.Invoke();
            GuidedLesson.Accomplish(deal.Player, GuidedLesson.Trade);
            MessageLog.Add(receipt);
            MarketReceipts.Remember(deal.Player, deal.Trader, receipt, command.CashItemName,
                buying: command.DramsPaid > 0, units: command.CashUnits, drams: Math.Max(command.DramsPaid, command.DramsReceived));
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", "Bartered", actor: deal.Player, target: deal.Trader, payload: new
                {
                    tender = command.Tender.ToString(), given = command.GivenNames, taken = command.TakenNames,
                    giveValue = command.GiveValue, takeValue = command.TakeValue, dramsPaid = command.DramsPaid,
                    dramsReceived = command.DramsReceived, surplus = command.Surplus, shortage, premiumUnits = command.PremiumUnits
                });
            return true;
        }

        /// <summary>A screen-ready sentence for a <see cref="BarterDeal.Refusal"/> reason.</summary>
        public static string Explain(string refusal)
        {
            switch (refusal)
            {
                case "single_purchase": return RoadTravelerPart.TooMany;
                case "no_shop": return "Nothing here is for trade.";
                case "empty": return "Put something in the deal first.";
                case "short": return "Not enough in exchange. Add another item or ask for less.";
                case "cannot_afford": return "You can't afford the difference.";
                case "trader_cannot_afford": return "The trader can't pay the difference.";
                default: return "The deal fell through.";
            }
        }

        static string Receipt(DealCommand c)
        {
            static string Drams(int amount) => amount == 1 ? "1 dram" : amount + " drams";
            // A part of a stack sold through the quantity picker is a sale, and reads as one. It said
            // "You trade 4 salvaged timber (x6) for nothing. You receive 12 drams." (seen in play, 2026-12-12).
            if (c.GivenNames.Length > 0 && c.TakenNames.Length == 0 && c.DramsReceived > 0 && c.DramsPaid == 0 && c.Surplus == 0)
                return $"You sell {c.GivenNames} for {Drams(c.DramsReceived)}.";
            if (c.TakenNames.Length > 0 && c.GivenNames.Length == 0 && c.DramsPaid > 0 && c.DramsReceived == 0 && c.Surplus == 0)
                return $"You buy {c.TakenNames} for {Drams(c.DramsPaid)}.";
            string text = "You trade " + (c.GivenNames.Length > 0 ? c.GivenNames : "nothing")
                + " for " + (c.TakenNames.Length > 0 ? c.TakenNames : "nothing") + ".";
            if (c.DramsPaid > 0) text += $" You pay {Drams(c.DramsPaid)}.";
            if (c.DramsReceived > 0) text += $" You receive {Drams(c.DramsReceived)}.";
            if (c.Surplus > 0) text += $" They keep {c.Surplus} worth over.";
            return text;
        }

        static bool Refuse(BarterDeal deal, string reason, string message, out string failureReason)
        {
            failureReason = message; MessageLog.Add(message);
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", "BarterRejected", actor: deal?.Player, target: deal?.Trader, payload: new { reason, message });
            return false;
        }

        sealed class DealCommand : IInventoryCommand
        {
            readonly BarterDeal _deal;
            internal TenderKind Tender { get; private set; }
            internal int GiveValue, TakeValue, DramsPaid, DramsReceived, Surplus;
            internal int PremiumUnits, CashUnits;
            internal Func<string> SaleNote;
            internal string CashItemName;
            internal List<(string Blueprint, int Units)> Supply;
            internal string GivenNames = "", TakenNames = "", Reason;
            public string Name => "Barter";
            private readonly BarterDeal.Review _review;
            internal DealCommand(BarterDeal deal, BarterDeal.Review review) { _deal = deal; _review = review; }
            public InventoryValidationResult Validate(InventoryContext context) => InventoryValidationResult.Valid();

            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
            {
                var player = context.Actor; var trader = _deal.Trader;
                if (!MerchantStockService.EnterTrade(trader, transaction))
                    return Fail("stock_busy", "The trader is arranging a consignment. Try again.");
                var pack = context.Inventory; var shelf = trader.GetPart<InventoryPart>();
                if (ReferenceEquals(player, trader)) return Fail("self", "You cannot trade with yourself.");
                Tender = Core.Tender.For(trader);
                if (Tender == TenderKind.None) return Fail("no_shop", Explain("no_shop"));

                double perf = TradeSystem.GetTradePerformance(player);
                long give = 0, take = 0;
                foreach (var line in _deal.Gives)
                {
                    var check = Check(transaction, player, trader, line, pack, "Sell");
                    if (check != null) return check;
                }
                if (_deal.TooManyForErrand) return Fail("single_purchase", RoadTravelerPart.TooMany);
                give = BarterDeal.GivesValue(_deal.Gives, perf, trader);
                foreach (var line in _deal.Takes)
                {
                    var check = Check(transaction, player, trader, line, shelf, "Buy");
                    if (check != null) return check;
                }
                take = BarterDeal.TakesValue(_deal.Takes, perf, trader);
                if (_review != null && !_review.Matches(_deal))
                    return Fail("offer_changed", "The goods, price or load changed. Review the offer again.");
                // A later CanBeTraded callback can have changed an earlier piece.
                foreach (var line in _deal.Gives.Concat(_deal.Takes))
                    if (line.Lot != null && !line.Lot.OfferedBy(trader, player, line.Item))
                        return Fail("lot_changed", "The selected pieces changed. Review the order again.");
                GiveValue = (int)Math.Min(int.MaxValue, give); TakeValue = (int)Math.Min(int.MaxValue, take);
                long net = take - give; // positive: the player owes the difference
                if (Tender == TenderKind.Barter)
                {
                    if (net > 0) return Fail("short", Explain("short"));
                    Surplus = (int)Math.Min(int.MaxValue, -net);
                }
                else
                {
                    if (net > 0 && TradeSystem.GetDrams(player) < net) return Fail("cannot_afford", Explain("cannot_afford"));
                    if (net < 0 && TradeSystem.GetDrams(trader) < -net) return Fail("trader_cannot_afford", Explain("trader_cannot_afford"));
                    if (net > 0 && (long)TradeSystem.GetDrams(trader) + net > int.MaxValue) return Fail("currency_overflow", "The trader cannot carry that much currency.");
                    if (net < 0 && (long)TradeSystem.GetDrams(player) - net > int.MaxValue) return Fail("currency_overflow", "You cannot carry that much currency.");
                }

                // A single line settled entirely in drams has an observed price,
                // including partial-stack sales from the ordinary trading screen.
                var given = _deal.Summary(false);
                var taken = _deal.Summary(true);
                if (Tender == TenderKind.Drams && given.Count + taken.Count == 1)
                {
                    var line = given.Count == 1 ? given[0] : taken[0];
                    CashItemName = line.Item.GetDisplayName(includeStackCount: false);
                    CashUnits = line.Count;
                    if (given.Count == 1 && net < 0)
                        SaleNote = trader.GetPart<MarketRequestPart>()?.ObserveSale(player, line.Item, line.Count);
                }

                // Gives first, so what leaves the pack frees its weight for what arrives.
                GivenNames = string.Join(", ", given.Select(LineName));
                TakenNames = string.Join(", ", taken.Select(LineName));
                foreach (var line in _deal.Gives)
                {
                    int premium = PlaceDemandPart.PremiumUnits(trader, line.Item, line.Count, PremiumUnits);
                    if (premium > 0)
                    {
                        Supply ??= new List<(string, int)>();
                        Supply.Add((line.Item.BlueprintName, premium));
                        PremiumUnits += premium;
                    }
                    var moved = Move(transaction, player, line, pack, shelf, "The trader cannot carry that much weight.", premium);
                    if (moved != null) return moved;
                }
                foreach (var line in _deal.Takes)
                {
                    var moved = Move(transaction, player, line, shelf, pack, "You cannot carry that much weight.");
                    if (moved != null) return moved;
                }
                if (Tender == TenderKind.Drams && net != 0)
                {
                    if (net > 0) { transaction.DeferCurrencyTransfer(player, trader, (int)net); DramsPaid = (int)net; }
                    else { transaction.DeferCurrencyTransfer(trader, player, (int)-net); DramsReceived = (int)-net; }
                }
                return InventoryCommandResult.Ok();
            }

            InventoryCommandResult Check(InventoryTransaction transaction, Entity player, Entity trader, BarterDeal.Line line, InventoryPart holder, string direction)
            {
                if (line.Item == null || line.Count <= 0) return Fail("invalid_line", "The deal holds an empty line.");
                if (!transaction.TryClaim(line.Item, player, Name)) return Fail("in_transfer", "Item transfer is already in progress.");
                if (!holder.Objects.Contains(line.Item) || BarterDeal.Units(line.Item) < line.Count)
                    return Fail("item_gone", $"The {line.Item.GetDisplayName()} is no longer there.");
                if (!TradeSystem.CanBeTraded(line.Item, player, trader, direction))
                    return Fail("not_tradeable", $"You can't trade {line.Item.GetDisplayName()}.");
                return null;
            }

            static string LineName(BarterDeal.Line line)
                => line.Count == 1 && line.Item.BlueprintName == "TimberWallPanel" ? BarterDeal.PanelName(line.Item)
                    : line.Count > 1 && line.Lot != null ? $"{line.Count} × {line.Item.GetDisplayName(false)}"
                    : line.Count > 1 || line.Item.GetPart<StackerPart>() != null && line.Count != BarterDeal.Units(line.Item)
                        ? line.Count + " " + InventoryPart.GetUnitDisplayName(line.Item) : line.Item.GetDisplayName();

            InventoryCommandResult Move(InventoryTransaction transaction, Entity player, BarterDeal.Line line, InventoryPart from, InventoryPart to,
                string tooHeavy, int setAside = 0)
            {
                Entity moving = line.Item;
                MerchantStockService.ReleaseForTransfer(from.ParentEntity, moving, transaction);
                var source = InventoryTransferSnapshot.Capture(from);
                transaction.Do(apply: null, undo: source.Restore);
                if (line.Count < BarterDeal.Units(line.Item))
                {
                    Entity split = null;
                    if (!source.Apply(() => (split = line.Item.GetPart<StackerPart>()?.SplitStack(line.Count)) != null))
                        return Fail("split_refused", $"The {line.Item.GetDisplayName()} cannot be divided.");
                    moving = split;
                    from.RefreshHandlingCarryPenalty();
                }
                else if (!source.Apply(() => from.RemoveObject(line.Item)))
                    return Fail("release_refused", $"The {line.Item.GetDisplayName()} could not be released.");

                var destination = InventoryTransferSnapshot.Capture(to, moving);
                transaction.Do(apply: null, undo: destination.Restore);
                if (!destination.Apply(() => to.AddObject(moving))) return Fail("overweight", tooHeavy);
                if (!destination.ClaimChanges(transaction, player, Name))
                    return Fail("in_transfer", "A destination stack is already being transferred.");
                if (!PlaceDemandPart.SetAsideDelivery(to.ParentEntity, setAside, destination, transaction))
                    return Fail("set_aside_refused", "The buyer could not set aside the delivered goods.");
                if (line.Lot != null) transaction.BeforeCommit(() => !from.Objects.Contains(moving) && line.Lot.Matches(to.ParentEntity, moving));
                return null;
            }

            InventoryCommandResult Fail(string reason, string message)
            {
                Reason = reason;
                return InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, message);
            }
        }
    }
}

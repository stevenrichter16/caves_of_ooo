using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One funded bid on a local market. An unclaimed bid returns
    /// its principal before the ordinary supplier's due appointment. A
    /// delivery signs that same appointment, so it cannot be supplied twice.</summary>
    public sealed class MarketRequestPart : Part, IInventoryActionReceiptOwner
    {
        public string Goods, UnitName, Site;
        public string RequestID, ProviderID, LastProviderID, LastItemID;
        public int Reviewed = -1, Price, Due, Filled = -1;
        public bool ClosedToNew;
        const string Prefix = "MarketRequest|";

        bool For(MarketSupplyPart m) => m?.Buyer == ParentEntity && m?.Goods == Goods
            && m?.Site == Site && m?.ParentEntity == TurnManager.World
            && ParentEntity?.GetPart<MarketRequestPart>() == this;

        internal int ReviewAt(MarketSupplyPart market)
        {
            int sale = market.NextTick;
            if (!For(market) || ClosedToNew || RequestID != null || Reviewed == sale || market.Price <= 0
                || sale < WorldClock.BandLengthTicks) return sale;
            return sale - WorldClock.BandLengthTicks;
        }

        internal bool Pending(MarketSupplyPart market) => For(market) && !string.IsNullOrEmpty(RequestID);

        // True consumes this review. False leaves the existing market sale
        // in charge, including when somebody declined or a deadline elapsed.
        internal bool Review(MarketSupplyPart market, int tick)
        {
            if (!For(market)) return false;
            if (tick < market.NextTick)
            {
                Reviewed = market.NextTick;
                if (!ClosedToNew && TurnManager.World.GetPart<JourneySchedulePart>()?.StopNewDepartures != true)
                    BusinessAction.Try(t => Post(market, t));
                return true;
            }
            if (Pending(market) && !BusinessAction.Try(Refund)) return true;
            return Filled == market.NextTick;
        }

        bool Post(MarketSupplyPart market, InventoryTransaction tx)
        {
            string key = "supply." + Site + "." + Goods + "." + Reviewed;
            int reward = market.Price;
            bool Current() => For(market) && !ClosedToNew && RequestID == null && ParentEntity.SpatialZone?.ZoneID == Site
                && market.NextTick == Reviewed && WorldClock.CurrentTick < Reviewed && market.Price == reward
                && reward > 0 && Tender.For(ParentEntity) == TenderKind.Drams
                && CommercialStock.Read(ParentEntity, Goods) is { Owner: { } owner, Uncommitted: var count }
                && owner == ParentEntity && count < market.Target;
            if (!Current() || !WorkEscrowPart.TryHold(ParentEntity, key, reward, tx)) return false;
            var old = (Price, Due);
            tx.BeforeCommit(Current);
            tx.ApplyAtCommit(() => { RequestID = key; Price = reward; Due = Reviewed; },
                () => { RequestID = null; (Price, Due) = old; });
            return true;
        }

        bool Refund(InventoryTransaction tx)
        {
            string key = RequestID, provider = ProviderID;
            if (WorkEscrowPart.Find(ParentEntity, key)?.TryClose(Price, null, 0, null, 0, tx) != true) return false;
            tx.ApplyAtCommit(() => { RequestID = ProviderID = null; }, () => { RequestID = key; ProviderID = provider; });
            return true;
        }

        bool Eligible(Entity actor, Entity item) => CommercialExchange.OfferedUnit(actor, ParentEntity, item, Goods);

        bool Deliver(MarketSupplyPart market, Entity actor, Entity item, InventoryTransaction tx, Func<bool> valid)
        {
            var buyer = ParentEntity;
            int before = CommercialStock.Read(buyer, Goods).Ordinary;
            string evidence = RequestID, provider = ProviderID, identity = MerchantStockService.Key(actor, item);
            if (!Eligible(actor, item) || !TradeSystem.FireStartTradeEvent(actor, buyer)
                || !TradeSystem.CanBeTraded(item, actor, buyer, "Sell") || !valid() || !Eligible(actor, item)
                || !CommercialLotPart.TryIsolate(actor, item, identity, evidence, 1, tx, out var piece)
                || !CommercialLotPart.TryRelease(piece, evidence, tx) || !CommercialExchange.MoveExact(actor, buyer, piece, tx)
                || WorkEscrowPart.Find(buyer, evidence)?.TryClose(Price, actor, Price, null, 0, tx) != true) return false;
            var old = (Filled, LastItemID, LastProviderID, market.LastSale, market.Sold);
            int tick = WorldClock.CurrentTick;
            tx.BeforeCommit(() => valid() && ProviderID == provider && actor.ID == provider && WorldClock.CurrentTick == tick
                && piece.GetPart<PhysicsPart>()?.InInventory == buyer && MerchantStockService.Key(buyer, piece) == identity
                && BarterDeal.Units(piece) == 1 && CommercialStock.Read(buyer, Goods).Ordinary == before + 1);
            tx.ApplyAtCommit(() =>
            {
                Filled = Due; LastItemID = piece.ID; LastProviderID = provider;
                RequestID = ProviderID = null;
                market.LastSale = tick; market.Sold++;
            }, () =>
            {
                (Filled, LastItemID, LastProviderID, market.LastSale, market.Sold) = old;
                RequestID = evidence; ProviderID = provider;
            });
            return true;
        }

        MarketSupplyPart LocalMarket()
        {
            MarketSupplyPart found = null;
            foreach (var part in TurnManager.World.Parts)
            {
                if (part is not MarketSupplyPart market || !For(market)) continue;
                if (found != null) return null;
                found = market;
            }
            return found;
        }

        // Use the same live bid as the action menu without replacing retained commands.
        // A signature remains meaningful before the traveller has anything to deliver.
        internal string DriedMeatGreeting(Entity actor, Zone zone)
        {
            if (TurnManager.World == null || Goods != "DriedMeat" || Site != zone.ZoneID
                || string.IsNullOrEmpty(actor.ID) || Due != Reviewed || WorldClock.CurrentTick >= Due
                || LocalMarket()?.NextTick != Due) return null;
            if (RequestID == null)
                return Filled == Due && LastProviderID == actor.ID && !string.IsNullOrEmpty(LastItemID)
                    ? "Your dried meat’s in the book. One serving, paid in full. Need anything for the road?" : null;
            if (ProviderID == null)
                return Choices(actor, zone).Any(choice => choice.Before())
                    ? $"I’ll pay {Price} drams for one serving of dried meat. Accept request takes a turn. Deliver here before tick {Due}." : null;
            return ProviderID == actor.ID && WorkEscrowPart.Find(ParentEntity, RequestID)?.Amount == Price
                ? $"I’ve put your name against one serving of dried meat. Bring it back and choose Deliver before tick {Due}." : null;
        }

        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone)
        {
            var buyer = ParentEntity;
            if (actor?.HasTag("Player") != true || RequestID == null || zone?.ZoneID != Site || TurnManager.World == null
                || actor.SpatialZone != zone || buyer.SpatialZone != zone || string.IsNullOrEmpty(actor.ID)) yield break;
            var market = LocalMarket();
            if (market == null) yield break;
            var cell = zone.GetEntityCell(buyer);
            var origin = zone.GetEntityCell(actor);
            string key = RequestID, person = actor.ID, goods = Goods;
            int reward = Price, deadline = Due;
            bool Here() => For(market) && market.NextTick == deadline && Due == deadline && WorldClock.CurrentTick < deadline
                && buyer == ParentEntity && zone == buyer.SpatialZone && zone.ZoneID == Site && cell == zone.GetEntityCell(buyer)
                && RouteWorkMenu.ActorReady(actor, zone) && CommercialExchange.Beside(actor, buyer)
                && WorldResourceActions.DisclosedGroundOccupant(buyer, zone, cell) && origin == zone.GetEntityCell(actor)
                && CommercialExchange.CanMeet(actor, buyer) && MerchantStockService.CounterAvailable(buyer)
                && Tender.For(buyer) == TenderKind.Drams && actor.ID == person && RequestID == key && Goods == goods
                && Price == reward && WorkEscrowPart.Find(buyer, key)?.Amount == reward;
            string quote = $"One {UnitName} before tick {deadline}. You receive {reward} drams on delivery. No fee.";
            if (ProviderID == null)
            {
                bool Open() => Here() && !ClosedToNew && ProviderID == null
                    && TurnManager.World.GetPart<JourneySchedulePart>()?.StopNewDepartures != true
                    && CommercialStock.Read(buyer, goods).Uncommitted < market.Target;
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = cell, Key = Prefix + key + "|accept",
                    Label = $"Accept request for {UnitName} ({reward} drams net)", Hint = "Accepting takes one turn. " + quote,
                    Before = Open, After = Open,
                    Apply = tx => { tx.ApplyAtCommit(() => ProviderID = person, () => ProviderID = null); return true; }
                };
                yield break;
            }
            if (ProviderID != person || actor.GetPart<InventoryPart>() is not { } pack) yield break;
            foreach (var item in pack.Objects)
            {
                if (!Eligible(actor, item)) continue;
                string signature = MerchantStockService.Key(actor, item);
                int count = BarterDeal.Units(item);
                bool Signed() => Here() && ProviderID == person;
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = cell, Key = Prefix + key + "|deliver|" + item.ID,
                    Label = $"Deliver {UnitName} ({reward} drams net)", Hint = quote, Claims = new[] { item },
                    Before = () => Signed() && Eligible(actor, item) && BarterDeal.Units(item) == count
                        && MerchantStockService.Key(actor, item) == signature,
                    Apply = tx => Deliver(market, actor, item, tx, Signed), After = Signed
                };
            }
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && ParentEntity?.GetPart<MarketRequestPart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    Choices(actor, zone), true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, producer: this))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }
    }
}

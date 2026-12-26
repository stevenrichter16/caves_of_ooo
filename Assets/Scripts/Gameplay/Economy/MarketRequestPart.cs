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
            if (Goods == "DriedMeat")
            {
                int paid = Price;
                tx.AfterCommit(() => MessageLog.Add($"You hand over one serving of dried meat for {paid} drams."));
            }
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

        // The shelf, not a signature, can forestall a trip. Once the curer has
        // visited the pen even an empty return is too late to change that visit.
        bool OneShortBeforeGathering(MarketSupplyPart market, bool preparing)
            => GatheringWouldFollow(market, preparing) is { } shift && shift.NeedsInput()
                && CommercialStock.Read(ParentEntity, Goods).Uncommitted == market.Target - 1;

        // The other side of the same count: the third rabbit is grown, the
        // curer would go for it, and a full shelf is what keeps them home.
        bool ShelfSparesTheRabbit(MarketSupplyPart market, bool preparing)
            => GatheringWouldFollow(market, preparing) is { } shift && !shift.NeedsInput()
                && CommercialStock.Read(ParentEntity, Goods).Uncommitted >= market.Target;

        // Read the shelf after trade vetoes and immediately before moving the goods.
        // Only the successful sale calls the returned reader. No new bid, signature
        // or claim about a future cull is recorded by an ordinary exchange.
        internal Func<string> ObserveSale(Entity actor, Entity item, int units)
        {
            if (Goods != "DriedMeat" || item?.BlueprintName != Goods || Site != TradeFounding.Sill
                || units <= 0 || actor?.HasTag("Player") != true || string.IsNullOrEmpty(actor.ID)
                || actor.SpatialZone is not { } zone || zone.ZoneID != Site || TurnManager.World == null
                || LocalMarket() is not { Price: > 0 } market) return null;
            var buyer = ParentEntity;
            int tick = WorldClock.CurrentTick, target = market.Target;
            bool Here() => WorldClock.CurrentTick == tick && actor.SpatialZone == zone && buyer == ParentEntity
                && For(market) && CommercialExchange.Beside(actor, buyer) && CommercialExchange.CanMeet(actor, buyer)
                && WorldResourceActions.DisclosedGroundOccupant(buyer, zone, zone.GetEntityCell(buyer));
            if (!Here()) return null;

            string request = RequestID;
            bool Signed() => request != null && RequestID == request && ProviderID == actor.ID
                && Due == market.NextTick && tick < Due && WorkEscrowPart.Find(buyer, request)?.Amount == Price;
            if (Signed())
                return () => Here() && Signed() ? " “Your signed request is still open. Use Deliver for that one.”" : null;

            if (CommercialStock.CountForSaleReceipt(buyer, Goods) is not int before
                || before >= target || (long)before + units < target
                || GatheringWouldFollow(market, false) is not { } shift || !shift.NeedsInput(before)) return null;
            return () => Here() && market.Target == target && GatheringWouldFollow(market, false) == shift
                && CommercialStock.CountForSaleReceipt(buyer, Goods) is int after && (long)before + units == after
                && !shift.NeedsInput(after)
                ? " “That fills the shelf. The curer can leave the third rabbit be.”" : null;
        }

        GatheringShiftPart GatheringWouldFollow(MarketSupplyPart market, bool preparing)
        {
            var worker = market.Seller;
            var world = TurnManager.World;
            var zone = ParentEntity.SpatialZone;
            int now = WorldClock.CurrentTick;
            if (Goods != "DriedMeat" || Site != TradeFounding.Sill || zone == null || zone.ZoneID != Site
                || worker?.SpatialZone != zone || !LocalGatheringClaims.Alive(worker)
                || worker.GetPart<BrainPart>() is not { Target: null }
                || worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || world.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false }) return null;
            var shift = RabbitWorkReadout.Shift(worker);
            if (shift == null || shift.Market != ParentEntity || shift.Source.GetPart<DoorPart>()?.Usable(zone) != true
                || shift.Crop is not { } crop
                || crop.RipeAt < 0 || crop.RipeAt > now || crop.Room(shift.Limit) < 1)
                return null;

            if (worker.GetPart<JourneyPart>() is { } trip)
                return !preparing && trip.Enrolled && trip.OwnerID == shift.Source.ID
                    && worker.GetPart<GatheringVisitPart>() is { } visit && visit.Source == shift.Source
                    && visit.WorkID == trip.WorkID && visit.Goods == shift.Goods
                    && trip.RequiredVisits.Count == 1 && (trip.PendingVisit >= 0 || trip.Cursor < trip.RequiredVisits[0]) ? shift : null;
            return shift.NextTick >= now && shift.NextTick < market.NextTick
                && LocalLabor.AtStation(worker, shift.Workplace) && LocalLabor.Ready(worker, shift.Source, now) ? shift : null;
        }

        /// <summary>The town's own curer is dead, so nobody here makes what this shelf sells.
        /// The seller is a person and is never replaced (Docs/SYSTEMIC-DEPTH.md §S18).</summary>
        internal bool CurerLost() => Goods == "DriedMeat" && TurnManager.World != null
            && LocalMarket()?.Seller is { } curer && !LocalGatheringClaims.Alive(curer);

        // The keeper can explain the usual arrangement even outside the
        // narrow window in which a sale could change this evening's work.
        internal bool UsesRabbitPen() => Goods == "DriedMeat" && Site == TradeFounding.Sill
            && TurnManager.World != null && LocalMarket()?.Seller is { } curer
            && RabbitWorkReadout.Shift(curer)?.Market == ParentEntity;

        // Only the ordinary schedule is known before the evening count. No bid
        // is promised and no reader posts one or retains a transaction.
        internal string EveningCount(int count)
        {
            if (RequestID != null || ClosedToNew || WorldClock.GetBand(WorldClock.CurrentTick) != DayBand.Dusk
                || TurnManager.World == null || LocalMarket() is not { } market || ReviewAt(market) <= WorldClock.CurrentTick
                || ReviewAt(market) == market.NextTick) return null;
            if (ShelfSparesTheRabbit(market, true))
                return $"{count} strips of dried meat. That covers tonight, so the curer has no call to go to the rabbit pen.";
            if (!OneShortBeforeGathering(market, true)) return null;
            string left = count == 0 ? "No dried meat" : count == 1 ? "One strip of dried meat" : $"{count} strips of dried meat";
            string band = WorldClock.BandName(WorldClock.GetBand(ReviewAt(market) + 1), 0);
            return $"{left} left. One short. I count again at {band}. Leave the aisle clear in case the curer needs to get to the rabbit pen.";
        }

        // Use the same live bid as the action menu without replacing retained commands.
        internal string DriedMeatGreeting(Entity actor, Zone zone)
        {
            if (TurnManager.World == null || Goods != "DriedMeat" || Site != zone.ZoneID
                || string.IsNullOrEmpty(actor.ID) || Due != Reviewed || WorldClock.CurrentTick >= Due
                || LocalMarket() is not { } market || market.NextTick != Due) return null;
            if (RequestID == null)
                return Filled == Due && LastProviderID == actor.ID && !string.IsNullOrEmpty(LastItemID)
                    ? "Your dried meat’s in the book. One serving, paid in full. " + (ShelfSparesTheRabbit(market, false)
                        ? "The shelf is full now, so the third rabbit stays in the pen." : "Need anything for the road?") : null;
            if (ProviderID == null ? !Choices(actor, zone).Any(choice => choice.Before())
                : ProviderID != actor.ID || WorkEscrowPart.Find(ParentEntity, RequestID)?.Amount != Price) return null;

            string band = WorldClock.BandName(WorldClock.GetBand(Due - 1), 0);
            string offer = ProviderID == null ? (CurerLost() ? "We lost the curer. " : "") + $"I’ll pay {Price} drams for a strip of dried meat before {band} ends."
                : $"Your name’s down. Bring the dried meat before {band} ends for {Price} drams.";
            return OneShortBeforeGathering(market, false)
                ? $"{offer} Get it here before the curer takes the third rabbit and we can leave it be."
                : offer;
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
            if (OneShortBeforeGathering(market, false))
                quote = $"Deliver before the curer takes the third rabbit to spare it tonight. Payment closes at tick {deadline}.";
            if (ProviderID == null)
            {
                bool Open() => Here() && !ClosedToNew && ProviderID == null
                    && TurnManager.World.GetPart<JourneySchedulePart>()?.StopNewDepartures != true
                    && CommercialStock.Read(buyer, goods).Uncommitted < market.Target;
                yield return new RouteWorkMenu.Entry {
                    Actor = actor, Zone = zone, Cell = cell, Key = Prefix + key + "|accept",
                    Label = $"Accept request for {UnitName} ({reward} drams net)", Hint = "Accepting takes one turn. " + quote,
                    Before = Open, After = Open,
                    Apply = tx =>
                    {
                        tx.ApplyAtCommit(() => ProviderID = person, () => ProviderID = null);
                        if (goods == "DriedMeat")
                            tx.AfterCommit(() => MessageLog.Add("You sign for one serving. Use Deliver at this counter to hand it over."));
                        return true;
                    }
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

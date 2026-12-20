using System;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A standing bilateral offer. The shop's stock is real. Neither the
    // player's bargaining rate nor an entry-triggered purse participates.
    public sealed class BarterDemandPart : Part
    {
        public string Wants, Offers;
        public int Retain, Received, Consumed;
        public Entity LastReceived, Export;
        public int ReceivedAt = -1;
        internal bool Open => Received == Consumed && Retain >= 0 && MerchantStockService.CounterAvailable(ParentEntity)
            && Tender.For(ParentEntity) == TenderKind.Barter;
    }

    public sealed class BarterCircuitPart : Part, IWorldAppointment
    {
        public string RoadID, LastOrderID;
        public Entity Home, Away, Worker;
        public int Wage = 2, NextTick, Interval = 2 * WorldClock.DayLengthTicks;
        public int Windows, Departures, LastTick = -1, WaitingSince = -1;
        public ServiceHold Hold;
        public bool Paused;
        string IWorldAppointment.AppointmentID => "freight." + RoadID;
        int IWorldAppointment.Due => NextTick;
        void IWorldAppointment.Review(int now)
        {
            if (ParentEntity == null || ParentEntity != TurnManager.World || NextTick < 0
                || now != WorldClock.CurrentTick || now <= LastTick || now < NextTick) return;
            LastTick = now;
            if (Worker?.GetPart<ExchangeDutyPart>() is { Stage: ExchangeStage.Reserved } prior
                && prior.ID == LastOrderID && prior.Home == Home && prior.Away == Away)
                prior.Cancel();
            Windows++;
            NextTick = Interval > 0 && now <= int.MaxValue - Interval ? now + Interval : -1;
            Hold = Dispatch(now);
            FreightTrace.Window(Worker, Home, RoadID, LastOrderID, 1, Windows, NextTick, Hold);
            if (Hold == ServiceHold.None || Hold == ServiceHold.Paused) WaitingSince = -1;
            else if (WaitingSince < 0) WaitingSince = now;
        }

        ServiceHold Dispatch(int tick)
        {
            if (Paused || NextTick < 0 || ParentEntity.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false } work)
                return ServiceHold.Paused;
            if (Worker == null || Worker.HasPart<JourneyPart>() || !CommercialExchange.Beside(Worker, Home)
                || Worker.Parts.Any(p => p is IJourneyVisit)) return ServiceHold.Occupied;
            if (Home?.GetPart<ForwardStockPart>() is not { } staging || staging.Exchange != RoadID
                || Away?.GetPart<BarterDemandPart>() is not { } market || !market.Open
                || !MerchantStockService.CounterAvailable(Home)) return ServiceHold.Closed;
            if (staging.Waiting is not { } sale || !staging.ReturnRoom() || sale.Units != 1) return ServiceHold.NoDemand;
            var outbound = sale.Cargo;
            var surplus = CommercialStock.Read(Away, market.Offers, market.Retain);
            // Only the agreed opening stock or the pan crew's last sale
            // can fund the next trade. Entry upkeep is for local retail.
            var inbound = surplus.Offers(market.Export, 1) ? market.Export : null;
            if (outbound == null || outbound.ID != sale.LotID || outbound.BlueprintName != market.Wants
                || !CommercialStock.Read(Home, market.Wants).Offers(outbound, 1) || inbound == null)
                return ServiceHold.NoSurplus;
            if (WorkEscrowPart.Spendable(Home) < Wage) return ServiceHold.Funds;
            var map = WorldLocationContext.For(Home.SpatialZone);
            if (map == null || ParentEntity.GetPart<EstablishedRoadPart>() is not { } roads
                || !roads.TryGet(RoadID, out var road) || road.WorldSeed != map.WorldSeed
                || road.PolicyVersion != WalkPlan.PolicyVersion) return ServiceHold.MissingRoad;
            var start = road.Outward[0];
            bool Current() => TradePosts.Stances(Home).Contains(start) && TradePosts.Stances(Away).Contains(road.Home[0])
                && Worker.SpatialZone == Home.SpatialZone && Worker.SpatialZone.GetEntityCell(Worker)
                    == Worker.SpatialZone.GetCell(start.X, start.Y)
                && FreightCircuit.Walkable(road.Outward, map, Worker, HandlingService.GetWeight(outbound))
                && FreightCircuit.Walkable(road.Home, map, Worker, HandlingService.GetWeight(inbound));
            if (!Current()) return ServiceHold.Passage;
            var id = RoadID + "." + tick.ToString(CultureInfo.InvariantCulture);
            var duty = new ExchangeDutyPart { Home = Home, Away = Away, ID = id, SourceID = sale.OrderID,
                Wage = Wage, Counter = road.Outward.Count - 1, Given = outbound,
                GiveKey = MerchantStockService.Key(Home, outbound), TakeKey = MerchantStockService.Key(Away, inbound) };
            if (!BusinessAction.Try(tx =>
            {
                if (!CommercialOrderPart.FitForHire(Worker, outbound, 1)
                    || !CommercialOrderPart.FitForHire(Worker, inbound, 1)
                    || !WorkerCalendarPart.TryReserve(Worker, id, Home.ID, tick, NextTick, tx)
                    || !WorkEscrowPart.TryHold(Home, id, Wage, tx)
                    || !CommercialLotPart.TryIsolate(Home, outbound, duty.GiveKey, id, 1, tx, out var actual)
                    || actual != outbound || !CommercialLotPart.TryIsolate(Away, inbound, duty.TakeKey, id, 1, tx, out duty.Taken))
                    return false;
                var path = road.Outward.Concat(road.Home.Skip(1)).ToArray();
                if (!JourneyPart.TryBind(Worker, id, Home.ID, path, WalkPlan.PolicyVersion,
                    new[] { 0, duty.Counter, path.Length - 1 }, tx)) return false;
                var previous = market.Export;
                tx.Do(() => { Worker.AddPart(duty); market.Export = duty.Taken; },
                      () => { Worker.RemovePart(duty); market.Export = previous; });
                tx.BeforeCommit(() => duty.ParentEntity == Worker && duty.Ready(Home) && Current());
                FreightTrace.Swap(tx, duty, "Book");
                return work.TryEnroll(Worker, tx);
            })) return ServiceHold.Refused;
            LastOrderID = id; Departures++;
            return ServiceHold.None;
        }
    }
}

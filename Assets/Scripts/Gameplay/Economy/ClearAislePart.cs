using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>An idle carrier at the same shop can walk aside for the supplier.
    /// Both walks must book together. No step may ignore the other body.</summary>
    public sealed class ClearAislePart : Part, IJourneyVisit, IJourneyCompletion, ILocalReturn
    {
        public Entity Supplier;
        public string WaitingFor;
        public int Until;
        Entity carrier;
        List<TravelPoint> path;

        internal static ClearAislePart Plan(GatheringShiftPart shift, OverworldZoneManager map,
            TravelPoint start, TravelPoint goal, int tick, out List<TravelPoint> walk)
        {
            walk = null;
            var worker = shift.Worker;
            var zone = worker.SpatialZone;
            foreach (var porter in shift.ParentEntity.Parts.OfType<TradeServicePart>()
                .Where(s => s.Home == shift.Market).Select(s => s.Worker).Distinct())
            {
                if (porter == null || porter.SpatialZone != zone || zone.GetEntityCell(porter) is not { } at
                    || !CommercialExchange.Beside(porter, shift.Market) || !CommercialExchange.Willing(worker, porter)
                    || !LocalLabor.Ready(porter, shift.Market, tick) || porter.HasPart<JourneyPart>()
                    || porter.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)) continue;
                var preview = TravelPlanner.AfterDeparture(map, worker, start, goal, porter);
                var origin = CargoRoutePlanner.Point(at);
                if (!preview.Success || preview.ExposedVisits != 0 || !preview.Steps.Contains(origin)) continue;
                var aisle = preview.Steps.ToHashSet();
                var spots = from x in Enumerable.Range(at.X - 4, 9)
                            from y in Enumerable.Range(at.Y - 4, 9)
                            where Math.Abs(x - at.X) + Math.Abs(y - at.Y) <= 4
                            let point = new TravelPoint(start.ZoneID, x, y)
                            where TravelGround.ValidCell(point) && !aisle.Contains(point)
                            select point;
                var detour = TravelPlanner.Plan(map, porter, new[] { start.ZoneID }, new[] { origin }, spots);
                if (!detour.Success || detour.ExposedVisits != 0 || detour.Steps.Count > 5) continue;
                walk = preview.Steps.ToList();
                return new ClearAislePart { Supplier = worker, carrier = porter, path = detour.Steps.ToList() };
            }
            return null;
        }

        internal bool Start(JourneySchedulePart schedule, string work, int now, int end, InventoryTransaction tx)
        {
            WaitingFor = work;
            Until = end;
            string id = "aisle." + work;
            var actor = carrier;
            var brain = actor.GetPart<BrainPart>();
            var prior = brain.CurrentZone;
            tx.Do(() => brain.CurrentZone = actor.SpatialZone, () => brain.CurrentZone = prior);
            int stop = path.Count - 1;
            for (int i = stop - 1; i >= 0; i--) path.Add(path[i]);
            if (!WorkerCalendarPart.TryReserve(actor, id, Supplier.ID, now, end, tx)
                || !JourneyPart.TryBind(actor, id, Supplier.ID, path, WalkPlan.PolicyVersion, new[] { stop }, tx))
                return false;
            path = null;
            carrier = null;
            tx.Do(() => actor.AddPart(this), () => actor.RemovePart(this));
            return schedule.TryEnroll(actor, tx);
        }

        TravelPoint ILocalReturn.ReturnPoint(JourneyPart trip) => trip.Current;

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx) =>
            Supplier?.GetPart<JourneyPart>()?.WorkID != WaitingFor || WorldClock.CurrentTick >= Until;

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor.GetPart<JourneyPart>();
            return trip?.WorkID == "aisle." + WaitingFor && BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, trip.WorkID, trip.OwnerID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                return true;
            });
        }
    }

    // A carrier can be the only person a customer can reach in a narrow shop.
    // The existing visitor owns the request even in a previously visited town.
    public sealed partial class RoadsideVisitorPart : IPostCommitInventoryActionNotification
    {
        const string TradePlaces = "CounterPlaces";
        public bool OwnsInventoryReceipt(string command) =>
            command?.StartsWith(TradePlaces + "|", StringComparison.Ordinal) == true;
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    CounterChoices(actor, zone), retain: true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command")))
            {
                e.Handled = RouteWorkMenu.Act(ParentEntity, e, producer: this);
                return !e.Handled;
            }
            return true;
        }

        static bool FreeToStep(Entity person, Zone zone, Cell destination, Entity leaving) =>
            RouteWorkMenu.ActorReady(person, zone) && !person.HasPart<SpatialFootprintPart>()
            && !DragSystem.IsDragging(person) && !DragSystem.IsBeingDragged(person)
            && !person.HasEffect<SittingEffect>() && person.GetPart<StatusEffectsPart>()?.CanActWhileHeld() != true
            && RouteWorkMenu.Visible(destination) && destination.Level == WalkLevel.Ground
            && LocalPorterPart.ClearStep(person, zone, destination, leaving)
            && !destination.Occupants.Any(o => o.HasPart<GasPoolPart>() || o.HasPart<LiquidPoolPart>()
                || CordSnarePart.IsArmed(o) && WorldResourceActions.DisclosedGroundOccupant(o, zone, destination));

        // As in Tumble, the occupied destination is checked by the atomic swap.
        // Each participant must also consent to voluntary movement.
        static bool AllowsStep(Entity person, Cell source, Cell destination)
        {
            var permission = GameEvent.New("BeforeMove");
            permission.SetParameter("Actor", (object)person);
            permission.SetParameter("SourceCell", (object)source);
            permission.SetParameter("DX", destination.X - source.X);
            permission.SetParameter("DY", destination.Y - source.Y);
            return person.FireEventAndRelease(permission);
        }

        IEnumerable<RouteWorkMenu.Entry> CounterChoices(Entity actor, Zone zone)
        {
            var worker = ParentEntity;
            var world = TurnManager.World;
            if (actor?.HasTag("Player") != true || zone == null || world == null
                || !CommercialExchange.Beside(actor, worker) || worker.SpatialZone != zone
                || WorldLocationContext.For(zone) is not { } map || map.ActiveZone != zone
                || world.GetPart<JourneySchedulePart>() is not { } schedule
                || worker.GetPart<BrainPart>() is not { } brain) yield break;
            var here = zone.GetEntityCell(actor);
            var there = zone.GetEntityCell(worker);
            var from = CargoRoutePlanner.Point(here);
            var to = CargoRoutePlanner.Point(there);
            var trip = worker.GetPart<JourneyPart>();
            var wait = worker.GetPart<ClearAislePart>();
            string work = "shop." + worker.ID;
            string id = "aisle." + work;
            bool exiting = trip != null;

            bool Positions(Cell customer, Cell carrier) =>
                ParentEntity == worker && worker.GetPart<RoadsideVisitorPart>() == this
                && world == TurnManager.World && world.GetPart<JourneySchedulePart>() == schedule
                && map == WorldLocationContext.For(zone) && map.ActiveZone == zone
                && map.CachedZones.TryGetValue(zone.ZoneID, out var cached) && cached == zone
                && actor.HasTag("Player") && zone.GetEntityCell(actor) == customer && zone.GetEntityCell(worker) == carrier
                && !pending && WakeTick == 0 && worker.GetPart<BrainPart>() == brain
                && brain is { Target: null, PartyLeader: null, InConversation: false }
                && CommercialExchange.CanMeet(actor, worker)
                && WorldResourceActions.DisclosedGroundOccupant(worker, zone, carrier)
                && FreeToStep(worker, zone, customer, actor) && FreeToStep(actor, zone, carrier, worker);

            // Only a real service's counter post and first road step, never a
            // general way of steering residents or displacing another duty.
            bool AtCounter() => !schedule.StopNewDepartures && !WorkerCalendarPart.Booked(worker)
                && !worker.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)
                && world.GetPart<EstablishedRoadPart>() is { } roads
                && world.Parts.OfType<TradeServicePart>().Any(s => s.Worker == worker && s.ParentEntity == world
                    && CommercialExchange.Beside(worker, s.Home) && !CommercialExchange.Beside(actor, s.Home)
                    && roads.TryGet(s.RoadID, out var road) && road.WorldSeed == map.WorldSeed
                    && road.Outward[0].Equals(to) && road.Outward[1].Equals(from));

            // The return remains available if the counter changes or closes.
            bool OurReturn() => wait?.Supplier == actor && wait.WaitingFor == work && wait.ParentEntity == worker
                && worker.GetPart<ClearAislePart>() == wait && schedule.Workers.Contains(worker)
                && trip.Enrolled && trip.OwnerID == actor.ID && trip.WorkerID == worker.ID && trip.WorkID == id
                && trip.Cursor == 0 && trip.Steps.Count == 2 && trip.Current.Equals(to) && trip.Steps[1].Equals(from)
                && WorkerCalendarPart.Holds(worker, id, actor.ID);

            bool Ready() => worker.GetPart<JourneyPart>() == trip && !WorkerCalendarPart.OtherWork(worker)
                && Positions(here, there) && (exiting ? OurReturn() : AtCounter());

            bool Exchange(InventoryTransaction tx)
            {
                if (!AllowsStep(actor, here, there) || !Ready()
                    || !AllowsStep(worker, there, here) || !Ready()) return false;
                if (exiting)
                {
                    if (!JourneyPart.TryRelease(worker, id, actor.ID, tx, cancelUnstarted: true)) return false;
                    schedule.Withdraw(worker, tx);
                    tx.ApplyAtCommit(() => worker.RemovePart(wait), () => worker.AddPart(wait));
                }
                if (!zone.TrySwapEntities(actor, worker)) return false;
                tx.Do(null, () =>
                {
                    if (zone.GetEntityCell(actor) == there && zone.GetEntityCell(worker) == here)
                        zone.TrySwapEntities(actor, worker);
                });

                // The walk back owns a real action even if the customer leaves
                // the zone by another way. Occupied or unsafe footing must wait.
                if (!exiting)
                {
                    var duty = new ClearAislePart { Supplier = actor, WaitingFor = work };
                    var prior = brain.CurrentZone;
                    tx.Do(() => brain.CurrentZone = zone, () => brain.CurrentZone = prior);
                    if (!WorkerCalendarPart.TryReserve(worker, id, actor.ID, WorldClock.CurrentTick, int.MaxValue, tx)
                        || !JourneyPart.TryBind(worker, id, actor.ID, new[] { from, to }, WalkPlan.PolicyVersion, null, tx))
                        return false;
                    tx.Do(() => worker.AddPart(duty), () => worker.RemovePart(duty));
                    if (!schedule.TryEnroll(worker, tx)) return false;
                }
                tx.AfterCommit(() =>
                {
                    MovementSystem.CompleteLanding(actor, zone, here, there, false);
                    MovementSystem.CompleteLanding(worker, zone, there, here, false);
                    MessageLog.Add($"{worker.GetDisplayName()} trades places with you.");
                });
                return true;
            }

            yield return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = there, WorldTarget = worker, Key = TradePlaces,
                Label = exiting ? "ask to trade places again" : "ask to trade places",
                Hint = exiting ? "Step out and let the porter return to the counter."
                    : "Step up to the counter. Ask the porter again to get back out.",
                Before = Ready, Apply = Exchange, After = () => Positions(there, here)
            };
        }
    }
}

using System;
using System.IO;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public enum JourneyOutcome { NotOurTurn, Waiting, Blocked, Moved, Arrived, Visited, Recovered }

    public readonly struct JourneyStepResult
    {
        public readonly JourneyOutcome Outcome;
        public readonly int Tick, Footing;
        public readonly long Sequence;
        public readonly TravelPoint? Actual;
        public bool Consumed => Outcome != JourneyOutcome.NotOurTurn;
        public bool Relocated => Outcome == JourneyOutcome.Moved || Outcome == JourneyOutcome.Arrived;
        public int Cost => Consumed ? TurnManager.ActionThreshold + Footing : 0;

        internal JourneyStepResult(JourneyOutcome outcome, int tick, long sequence, TravelPoint? actual, int footing)
        {
            Outcome = outcome;
            Tick = tick;
            Sequence = sequence;
            Actual = actual;
            Footing = footing;
        }
    }

    // Local work may resume after fleeing. The worker walks back to their
    // saved step without advancing the itinerary or claiming a second visit.
    internal interface ILocalReturn
    {
        TravelPoint ReturnPoint(JourneyPart trip);
    }

    // A local pedestrian may walk diagonally past a waiting coworker.
    // Keep the canonical cardinal trail so a vacated aisle still works.
    internal interface ILocalFootwork
    {
        bool CanPass(OverworldZoneManager map, TravelPoint from, TravelPoint via, TravelPoint to, WalkRules rules);
    }

    public sealed partial class JourneyPart
    {
        public JourneyStepResult LastStep { get; private set; }
        bool acted, resolving;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "BeginTakeAction" && !resolving) acted = false;
            if (e.ID != AIBoredEvent.ID || !bound || closing) return true;
            TryAct(WorldLocationContext.For(ParentEntity.SpatialZone), TurnManager.Active);
            e.Handled = true;
            return false;
        }

        bool OwnTurn(Entity worker, TurnManager turns) => Owns(worker) && !worker.HasTag("Player")
            && turns != null && turns == TurnManager.Active && turns.CurrentActor == worker
            && turns.IsRegistered(worker) && turns.GetEnergy(worker) >= TurnManager.ActionThreshold;

        bool Ready(Entity worker, Zone zone, bool rejoining = false) => !closing && !Suspended && PolicyVersion == WalkPlan.PolicyVersion
            && SpreadActorContext.Actor(worker, zone, out var brain) && brain.CurrentZone == zone
            && !brain.InConversation && brain.PartyLeader == null && brain.Target == null
            && brain.PeekGoal() is BoredGoal && !worker.HasEffect<SittingEffect>()
            && worker.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && !worker.HasEffect<RootedEffect>() && worker.GetEffect<GrappledEffect>() is not { Broken: false }
            && !CombatSystem.IsDeathHandled(worker) && (rejoining || At(worker, Current))
            && WorkerCalendarPart.MayWork(worker, WorkID, OwnerID, inProgress: Cursor != 0 || completed != 0);

        // The normal turn owner charges the opportunity, including a wait.
        // No pathfinding or callbacks get an extra action after a refusal.
        internal JourneyStepResult TryAct(OverworldZoneManager world, TurnManager turns, WalkRules rules = null)
        {
            var worker = ParentEntity;
            var source = worker?.SpatialZone;
            if (acted || resolving || !OwnTurn(worker, turns) || source == null || world == null
                || WorldLocationContext.For(source) != world || !turns.OwnsJourneyAction(world, worker, source)) return default;
            using var action = ActionResolutionGuard.TryEnterAction(worker);
            if (action == null) return default;
            acted = resolving = true;
            int tick = turns.TickCount;
            JourneyStepResult Finish(JourneyOutcome outcome, int cost = 0)
            {
                var at = worker.SpatialZone?.GetEntityCell(worker);
                TravelPoint? actual = at == null ? (TravelPoint?)null :
                    new TravelPoint(at.ParentZone.ZoneID, at.X, at.Y, at.Level);
                LastStep = new JourneyStepResult(outcome, tick, LastStep.Sequence + 1, actual, cost);
                if (Diag.IsRecordEnabled("freight", "Journey"))
                    Diag.Record("freight", "Journey", worker, payload: new
                    {
                        world.WorldSeed, tick, WorkID, Revision, Cursor, PendingVisit, LastStep.Sequence,
                        zone = actual?.ZoneID, x = actual?.X, y = actual?.Y, floor = actual?.Level,
                        outcome = outcome.ToString(), LastStep.Cost
                    });
                if (LastStep.Relocated)
                {
                    TurnManager.World?.GetPart<RoadWearPart>()?.Passage(this, tick);
                    if (TurnManager.World?.HasPart<ShortcutBookPart>() == true && Provider(worker) is ILoadedPassage credit)
                        credit.OnPaidStep(this);
                }
                return LastStep;
            }

            try
            {
                if (!At(worker, Current) && Ready(worker, source, rejoining: true))
                {
                    // Post assignments own their return path. A displaced foot
                    // traveler must rejoin the exact saved occurrence.
                    var at = source.GetEntityCell(worker);
                    var actual = new TravelPoint(source.ZoneID, at.X, at.Y, at.Level);
                    var provider = Provider(worker);
                    Cell rejoin = null;
                    if (provider is ILocalReturn local && Current.ZoneID == source.ZoneID
                        && !worker.HasPart<CargoRoutePart>() && !worker.HasPart<CargoAssignmentPart>())
                    {
                        var returnPoint = local.ReturnPoint(this);
                        var rejoinPath = TravelPlanner.Plan(world, worker, new[] { source.ZoneID },
                            new[] { actual }, new[] { returnPoint }, rules);
                        if (rejoinPath.Success && rejoinPath.ExposedVisits == 0 && rejoinPath.Steps.Count > 1)
                            rejoin = source.GetCell(rejoinPath.Steps[1].X, rejoinPath.Steps[1].Y);
                    }
                    Cell StepBack()
                    {
                        if (provider is ILocalReturn) return rejoin;
                        if (provider is IRejoinVisit visit)
                            return PendingVisit >= 0 ? visit.StepBack(this, source, at) : null;
                        if (worker.HasPart<CargoRoutePart>() || worker.HasPart<CargoAssignmentPart>()
                            || worker.Parts.Exists(p => p is IRejoinVisit) || Current.ZoneID != source.ZoneID) return null;

                        // Stay clear until the dive ends. A bird left behind when
                        // the player travels has no tactical turns to clear its mark.
                        if (world.ActiveZone == source)
                            foreach (var bird in source.GetReadOnlyEntitiesWithPart<StoopPart>())
                                if (bird.GetPart<StoopPart>() is { } dive && dive.Quarry == worker
                                    && turns.IsRegistered(bird) && LocalGatheringClaims.Alive(bird)
                                    && source.LevelOf(bird) == Current.Level && dive.Shadows(source, Current.X, Current.Y))
                                    return null;

                        if (TravelPlanner.AreNeighbors(actual, Current))
                            return source.GetCell(Current.X, Current.Y, Current.Level);
                        // A diagonal dodge needs two legal cardinal steps back.
                        // Take only the first this turn, even if it crosses the route.
                        if (Math.Abs(at.X - Current.X) != 1 || Math.Abs(at.Y - Current.Y) != 1) return null;
                        Cell Via(int x, int y)
                        {
                            var corner = new TravelPoint(source.ZoneID, x, y);
                            return TravelPlanner.CanStep(world, worker, actual, corner, rules)
                                && TravelPlanner.CanStep(world, worker, corner, Current, rules)
                                ? source.GetCell(x, y) : null;
                        }
                        return Via(Current.X, at.Y) ?? Via(at.X, Current.Y);
                    }
                    if (StepBack() is not { } next) return Finish(JourneyOutcome.Waiting);
                    bool Allowed() => OwnTurn(worker, turns) && turns.OwnsJourneyAction(world, worker, source)
                        && turns.TickCount == tick && worker.SpatialZone == source && at == source.GetEntityCell(worker)
                        && Ready(worker, source, rejoining: true) && ReferenceEquals(Provider(worker), provider)
                        && StepBack() == next && next.ParentZone == source && TravelPlanner.CanStep(world, worker, actual,
                            new TravelPoint(source.ZoneID, next.X, next.Y, next.Level), rules);
                    return Allowed() && MovementSystem.TryMoveChecked(worker, source, next.X - at.X, next.Y - at.Y, Allowed)
                        ? Finish(JourneyOutcome.Moved, WalkingFootingPart.EntrySurcharge(next)) : Finish(JourneyOutcome.Blocked);
                }
                if (!Ready(worker, source)) return Finish(JourneyOutcome.Waiting);
                if (CheckCustody(worker, source, turns) is JourneyOutcome interrupted) return Finish(interrupted);
                if (worker.GetPart<CargoRoutePart>() is { } route
                    && Haul(route, world, turns, rules, out int cargoFooting) is JourneyOutcome hauled)
                    return Finish(hauled, cargoFooting);
                if (Arrived) return Finish(JourneyOutcome.Waiting);
                if (TryRetarget(world, rules, tick)) return Finish(JourneyOutcome.Waiting);
                if (PendingVisit >= 0)
                    return Finish(TryVisit(worker, turns) ? JourneyOutcome.Visited : JourneyOutcome.Waiting);
                if (TakingRefuge(world, rules) || TryShortcut(world, rules)) return Finish(JourneyOutcome.Waiting);
                var from = Current;
                var via = steps[Cursor + 1];
                bool CanPass() => Cursor + 2 <= NextStop && Provider(worker) is ILocalFootwork walk
                    && walk.CanPass(world, from, via, steps[Cursor + 2], rules);
                int stride = 1;
                var to = via;
                bool CurrentChoice() => OwnTurn(worker, turns) && source == worker.SpatialZone && Ready(worker, source)
                    && turns.TickCount == tick && turns.OwnsJourneyAction(world, worker, source)
                    && world.CachedZones.TryGetValue(from.ZoneID, out var here) && here == source
                    && TravelPassage.Regroup(worker, from, to, world)
                    && (stride == 1 ? TravelPlanner.CanStep(world, worker, from, to, rules) : CanPass());
                bool ChooseStep()
                {
                    if (CurrentChoice()) return true;
                    if (Cursor + 2 > NextStop || Provider(worker) is not ILocalFootwork) return false;
                    stride = 2;
                    to = steps[Cursor + stride];
                    return CurrentChoice();
                }
                if (!ChooseStep())
                {
                    if (Ready(worker, source) && OwnTurn(worker, turns) && turns.OwnsJourneyAction(world, worker, source))
                        OnBlocked(world, rules, tick);
                    return Finish(JourneyOutcome.Blocked);
                }
                var destination = world.CachedZones[to.ZoneID];
                var landing = destination.GetCell(to.X, to.Y, to.Level);
                int surcharge = 0;
                bool Authorize()
                {
                    if (!CurrentChoice() || !world.CachedZones.TryGetValue(to.ZoneID, out var there)
                        || there != destination || landing != there.GetCell(to.X, to.Y, to.Level)) return false;
                    surcharge = WalkingFootingPart.EntrySurcharge(landing);
                    return true;
                }
                bool moved = source == destination
                    ? MovementSystem.TryMoveChecked(worker, source, to.X - from.X, to.Y - from.Y, Authorize)
                    : source.TryCrossTraveler(worker, landing, turns, Authorize);
                if (!moved) return Finish(JourneyOutcome.Blocked);
                Cursor += stride;
                return Finish(Arrived && At(worker, Current) ? JourneyOutcome.Arrived : JourneyOutcome.Moved, surcharge);
            }
            finally { resolving = false; }
        }

        static IJourneyVisit Provider(Entity worker)
        {
            IJourneyVisit handler = null;
            foreach (var part in worker.Parts)
                if (part is IJourneyVisit candidate)
                {
                    if (handler != null) return null;
                    handler = candidate;
                }
            return handler;
        }

        bool TryVisit(Entity worker, TurnManager turns)
        {
            var handler = Provider(worker);
            if (handler == null) return false;
            int occurrence = PendingVisit;
            var zone = worker.SpatialZone;
            var tx = new InventoryTransaction();
            try
            {
                if (!WorkerCalendarPart.TryUseClaim(worker, WorkID, OwnerID, tx)) return false;
                atCounter = true;
                if (!handler.TryVisit(this, occurrence, tx)) return false;
                tx.BeforeCommit(() => OwnTurn(worker, turns) && Ready(worker, zone) && PendingVisit == occurrence
                    && Provider(worker) == handler);
                if (handler is not IContinuingVisit repeat || !repeat.NeedsAnotherAction(occurrence))
                    tx.ApplyAtCommit(() => completed++, () => completed--);
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("freight", "VisitRefused", worker, payload: new { WorkID, occurrence, error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally
            {
                if (!tx.IsCommitted) tx.Rollback();
                atCounter = false;
            }
        }

        internal void CaptureDeparture(TurnManager turns)
        {
            if (Owns(ParentEntity) && turns != null && turns.IsRegistered(ParentEntity))
            {
                RemainingEnergy = turns.GetEnergy(ParentEntity);
                HasStoredEnergy = true;
            }
        }

        void SaveProgress(SaveWriter writer)
        {
            writer.Write((int)LastStep.Outcome);
            writer.Write(LastStep.Tick);
            writer.Write(LastStep.Sequence);
            writer.Write(LastStep.Footing);
            writer.Write(LastStep.Actual.HasValue);
            if (LastStep.Actual.HasValue) WritePoint(writer, LastStep.Actual.Value);
        }

        void LoadProgress(SaveReader reader)
        {
            var outcome = (JourneyOutcome)reader.ReadInt();
            int tick = reader.ReadInt();
            long sequence = reader.ReadLong();
            int footing = reader.ReadInt();
            TravelPoint? actual = reader.ReadBool() ? ReadPoint(reader) : (TravelPoint?)null;
            if (outcome < JourneyOutcome.NotOurTurn || outcome > JourneyOutcome.Recovered
                || tick < 0 || sequence < 0 || footing < 0 || footing > TurnManager.ActionThreshold)
                throw new InvalidDataException("Invalid journey action.");
            LastStep = new JourneyStepResult(outcome, tick, sequence, actual, footing);
        }
    }
}

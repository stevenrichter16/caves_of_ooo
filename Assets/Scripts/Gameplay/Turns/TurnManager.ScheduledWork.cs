using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class TurnManager
    {
        private Entity scheduledActor;
        private bool advancingWork;
        private readonly List<Entity> workQueue = new List<Entity>();
        private readonly HashSet<OverworldZoneManager> workWorlds = new HashSet<OverworldZoneManager>();

        private bool HasScheduledWork => this == Active && World?.GetPart<JourneySchedulePart>()?.Workers?.Count > 0;
        internal bool OwnsJourneyAction(OverworldZoneManager world, Entity worker, Zone source) =>
            this == Active && world != null && worker != null && source != null
            && CurrentActor == worker && worker.SpatialZone == source && WorldLocationContext.For(source) == world
            && (world.ActiveZone == source || scheduledActor == worker);

        private static bool FirstJourney(Entity left, Entity right)
        {
            var a = left.GetPart<JourneyPart>();
            var b = right.GetPart<JourneyPart>();
            return a?.Enrolled == true && b?.Enrolled == true && string.CompareOrdinal(a.WorkID, b.WorkID) < 0;
        }

        private int WorkEnergy(Entity actor) => FindEntry(actor)?.Energy
            ?? actor.GetPart<JourneyPart>()?.RemainingEnergy ?? int.MinValue;

        private int CompareWork(Entity left, Entity right)
        {
            int byEnergy = WorkEnergy(right).CompareTo(WorkEnergy(left));
            if (byEnergy != 0) return byEnergy;
            int bySpeed = GetSpeed(right).CompareTo(GetSpeed(left));
            return bySpeed != 0 ? bySpeed : string.CompareOrdinal(left.GetPart<JourneyPart>()?.WorkID,
                right.GetPart<JourneyPart>()?.WorkID);
        }

        // Snapshot participants before actions. A boundary, new hire or release
        // during one action cannot grant that actor another speed increment.
        private void AdvanceScheduledWork(bool skipping)
        {
            if (advancingWork || this != Active || World == null) return;
            advancingWork = true;
            try
            {
                ReviewAppointments();
                if (!HasScheduledWork) return;
                var schedule = World.GetPart<JourneySchedulePart>();
                // Claims, reports and wages stay with their original owners.
                // Only the speed grant stops when death has actually settled.
                schedule.Workers.RemoveAll(w => w == null || CombatSystem.IsDeathHandled(w));
                foreach (var worker in schedule.Workers)
                {
                    if (worker == null || worker.HasTag("Player") || worker == CurrentActor
                        || worker.GetPart<JourneyPart>() is not { Enrolled: true } trip
                        || worker.SpatialZone is not { } zone || workQueue.Contains(worker)
                        || WorldLocationContext.For(zone) is not { } world
                        || !world.CachedZones.TryGetValue(zone.ZoneID, out var physical) || physical != zone
                        || CombatSystem.IsDeathHandled(worker)) continue;
                    workWorlds.Add(world);
                    var entry = FindEntry(worker);
                    if (entry != null && !skipping) continue;
                    if (entry != null && trip.HasStoredEnergy || trip.Suspended || !JourneyEnvironment.Supports(worker))
                        continue;
                    if (worker.HasPart<DragPart>()) DragSystem.ValidateLink(worker, zone);
                    int speed = GetSpeed(worker);
                    if (entry != null) entry.Energy = SaturatingAdd(entry.Energy, speed);
                    else
                    {
                        trip.RemainingEnergy = SaturatingAdd(trip.RemainingEnergy, speed);
                        trip.HasStoredEnergy = true;
                    }
                    workQueue.Add(worker);
                }
                foreach (var world in workWorlds) JourneyEnvironment.Advance(world, TickCount, skipping);
                workQueue.Sort(CompareWork);
                foreach (var actor in workQueue)
                    if (WorkEnergy(actor) >= ActionThreshold && schedule.Workers.Contains(actor))
                        RunScheduledAction(actor);
            }
            finally
            {
                workQueue.Clear();
                workWorlds.Clear();
                advancingWork = false;
            }
        }

        private void RunScheduledAction(Entity worker)
        {
            var zone = worker.SpatialZone;
            var world = WorldLocationContext.For(zone);
            if (world == null || worker.GetPart<JourneyPart>() is not { Enrolled: true } trip
                || !JourneyEnvironment.Supports(worker) || CombatSystem.IsDeathHandled(worker)) return;
            if (!IsRegistered(worker))
            {
                if (!trip.HasStoredEnergy) return;
                _entries.Add(new TurnEntry { Entity = worker, Energy = trip.RemainingEnergy });
                trip.RemainingEnergy = 0;
                trip.HasStoredEnergy = false;
            }

            // A map action can invoke AdvanceClock from inside the player's
            // move. The suspended input, walking debt and queued energy belong
            // to that action and must survive this independent turn.
            var saved = (CurrentActor, WaitingForInput, _walkingSurcharge, _waitingBeforeBlockedBegin,
                _turnStartMessageCount, _endingTurn);
            scheduledActor = CurrentActor = worker;
            WaitingForInput = _waitingBeforeBlockedBegin = _endingTurn = false;
            _walkingSurcharge = 0;
            _turnStartMessageCount = MessageLog.Count;
            try
            {
                using var observation = JourneyEnvironment.Observe(worker, world);
                JourneyEnvironment.PrepareStatus(worker, TickCount);
                var begin = GameEvent.New("BeginTakeAction");
                begin.SetParameter("Zone", (object)zone);
                if (worker.FireEventAndRelease(begin) && worker.SpatialZone == zone
                    && IsRegistered(worker) && !CombatSystem.IsDeathHandled(worker))
                {
                    if (worker.GetPart<BrainPart>() is { } brain)
                    {
                        brain.CurrentZone = zone;
                        if (brain.PeekGoal() == null) brain.PushGoal(new BoredGoal());
                    }
                    if (!ReactOnJourney(worker, zone)) trip.TryAct(world, this);
                }
                if (IsRegistered(worker)) EndTurn(worker, worker.SpatialZone ?? zone);
            }
            finally
            {
                if (worker.SpatialZone != world.ActiveZone && IsRegistered(worker)) LeaveActiveZone(worker);
                scheduledActor = null;
                (CurrentActor, WaitingForInput, _walkingSurcharge, _waitingBeforeBlockedBegin,
                    _turnStartMessageCount, _endingTurn) = saved;
            }
        }
    }
}

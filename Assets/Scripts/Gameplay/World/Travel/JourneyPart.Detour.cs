using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum WalkResponse { None, Yield, Wait, Reconnect, Divert, Retreat, Shortcut, Redirect }

    // Optional authority belongs to the visit owner. Cargo and graded
    // appointment roles keep their own timing and crossing requirements.
    internal interface IWalkAuthority
    {
        bool AllowsChange(JourneyPart trip);
        int ReviewAfter { get; set; }
        int Refuge { get; set; } // Saved path occurrence for a retreat or the current yield.
        string CheckedReport { get; set; }
        WalkResponse Decision { get; set; }
        IReadOnlyList<TravelPoint> Alternate(JourneyPart trip, OverworldZoneManager world);
        bool TryShiftVisit(JourneyPart trip, int before, int after, InventoryTransaction tx);
    }

    public sealed partial class JourneyPart
    {
        int NextStop => completed < visits.Length ? visits[completed] : steps.Length-1;

        IWalkAuthority Authority()
        {
            var actor = ParentEntity;
            if (actor == null || actor.HasPart<CargoRoutePart>() || !Enrolled || PendingVisit >= 0
                || Arrived || closing || Suspended || atCounter || !At(actor, Current)
                || Provider(actor) is not IWalkAuthority authority || !authority.AllowsChange(this)) return null;
            return authority;
        }

        // A dated opening can prompt one bounded check while the older road
        // still works. It confers no passage, pickup, or unloading permission.
        bool TryShortcut(OverworldZoneManager world, WalkRules rules)
        {
            if (ParentEntity.GetPart<WayReportsPart>() is not { } book || Authority() is not { } permit
                || book.Latest(WayFinding.Open) is not { } fact || !fact.Fresh || fact.ID == permit.CheckedReport
                || fact.At.ZoneID != Current.ZoneID || Math.Abs(fact.At.X-Current.X) + Math.Abs(fact.At.Y-Current.Y) > 8)
                return false;
            int join = Cursor;
            while (join < NextStop && join < Cursor + 16 && steps[join+1].ZoneID == Current.ZoneID) join++;
            if (join <= Cursor + 2) return false;
            permit.CheckedReport = fact.ID;
            var shorter = PlanSection(world, join, rules, null, -1);
            return shorter != null && shorter.Contains(fact.At) && Adopt(shorter, join, permit, WalkResponse.Shortcut);
        }

        bool TakingRefuge(OverworldZoneManager world, WalkRules rules)
        {
            if (Authority() is not { Decision: WalkResponse.Retreat } permit || Cursor != permit.Refuge)
                return false;
            if (Cursor+2 >= steps.Length
                || !TravelPlanner.CanStep(world, ParentEntity, Current, steps[Cursor+1], rules)
                || !TravelPlanner.CanStep(world, ParentEntity, steps[Cursor+1], steps[Cursor+2], rules))
                return true;
            permit.ReviewAfter = 0;
            permit.Decision = WalkResponse.None;
            return false;
        }

        // Two oncoming walkers can pick the same side of an aisle on
        // every review. If one just picked a way out from this square,
        // let them try it first. The direct step is still tried every turn.
        bool SteppingAside(Entity other, TravelPoint blocked, int tick)
        {
            const int grace = 2 * TurnManager.ActionThreshold / TurnManager.DefaultSpeed;
            if (other == ParentEntity || !other.HasTag("Creature") || blocked.ZoneID != Current.ZoneID
                || other.GetPart<JourneyPart>() is not { } trip || trip.LastStep.Outcome != JourneyOutcome.Blocked
                || trip.LastStep.Tick > tick || (long)tick - trip.LastStep.Tick > grace
                || trip.LastStep.Actual is not { } at || !at.Equals(blocked)
                || FactionManager.IsHostile(other, ParentEntity)) return false;
            return trip.Authority() is { Decision: WalkResponse.Reconnect } plan && plan.Refuge == trip.Cursor
                && trip.Current.Equals(blocked) && trip.Next is { } via && !via.Equals(Current);
        }

        // A failed movement preflight already consumes this opportunity.
        // Commit only a revised future walk, never a second action or a move.
        void OnBlocked(OverworldZoneManager world, WalkRules rules, int tick)
        {
            var permit = Authority();
            if (permit == null || Next is not { } blocked) return;
            bool yieldingHere = permit.Decision == WalkResponse.Yield && permit.Refuge == Cursor;
            if (tick < permit.ReviewAfter && (permit.Decision != WalkResponse.Yield || yieldingHere)) return;
            var actor = ParentEntity;
            int Retry(int delay) => tick <= int.MaxValue-delay ? tick+delay : int.MaxValue;
            world.CachedZones.TryGetValue(blocked.ZoneID, out var zone);
            var people = zone?.GetCell(blocked.X, blocked.Y)?.Occupants;
            bool player = people?.Any(e => e.HasTag("Player")) == true;
            bool pedestrian = player || people?.Any(e =>
                e != actor && e.HasTag("Creature") && !FactionManager.IsHostile(e, actor)) == true;
            if (pedestrian)
            {
                // The direct step is retried every turn. Only a persistent
                // nonplayer obstruction permits a local change to this walk.
                bool persistent = !player && yieldingHere && permit.ReviewAfter > 0;
                if (persistent && people?.Any(e => SteppingAside(e, blocked, tick)) == true) return;
                permit.Decision = WalkResponse.Yield;
                permit.Refuge = Cursor;
                permit.ReviewAfter = player ? 0 : Retry(persistent ? 600 : 120);
                if (!persistent) return;
            }
            else
            {
                permit.Decision = WalkResponse.Wait;
                WayReportsPart.TryObserve(actor, blocked, WayFinding.Blocked, null, out _);
                permit.ReviewAfter = Retry(120);
            }
            int stop = NextStop;
            if (stop <= Cursor || stop - Cursor > 4096 || !TravelGround.Eligible(actor, rules)) return;

            // Reconnect only within this town/chunk, on the same side of the
            // agreed crossing. Never shortcut an occurrence of a required stop.
            int join = Cursor;
            while (join < stop && join < Cursor + 6 && steps[join+1].ZoneID == Current.ZoneID) join++;
            if (join > Cursor + 1)
            {
                // A bystander does not close a road. Consider only a short,
                // reversible lane within the authorized local section.
                var local = pedestrian ? new WalkRules {
                    ExtraWeight = rules?.ExtraWeight ?? 0, DangerAt = rules?.DangerAt,
                    MayTraverse = (a,b) => Math.Abs(b.X-Current.X) + Math.Abs(b.Y-Current.Y) <= 10
                        && rules?.MayTraverse?.Invoke(a,b) != false
                        && (zone.UpperLayout == null ||
                            zone.StepDestination(zone.GetCell(b.X,b.Y), a.X, a.Y)?.Level == WalkLevel.Ground)
                        && TravelPassage.Individual(actor, a, b, zone)
                        && TravelPassage.Individual(actor, b, a, zone)
                        && rules?.MayTraverse?.Invoke(b,a) != false
                } : rules;
                var reconnect = PlanSection(world, join, local, null, 4);
                if (reconnect != null && Adopt(reconnect, join, permit, WalkResponse.Reconnect)) return;
            }
            if (pedestrian)
            {
                LeaveQueue(world, rules, permit);
                return;
            }

            var detour = PlanSection(world, stop, rules, permit.Alternate(this, world), 64);
            if (detour != null && Adopt(detour, stop, permit, WalkResponse.Divert)) return;

            // A hostile approach can warrant a single checked step back to
            // clear ground. Keep the original stop and its unpaid return.
            if (Cursor > 0 && zone != null && new TravelGround(world, blocked.ZoneID, actor, rules)
                    .Read(blocked, false).Risk >= WalkRisk.Immediate)
            {
                var refuge = steps[Cursor-1];
                if (refuge.ZoneID == Current.ZoneID && TravelPlanner.CanStep(world, actor, Current, refuge, rules)
                    && new TravelGround(world, refuge.ZoneID, actor, rules).Read(refuge, false).Risk == WalkRisk.Clear)
                    Adopt(new[] { Current, refuge, Current }, Cursor, permit, WalkResponse.Retreat);
            }
        }

        // A personal shopping trip has no delivery obligation. When the
        // only approach stays occupied even after yielding and checking a
        // detour, the shopper can leave empty-handed. Rejoin the existing
        // walk at this very square. No movement or credit for a visit.
        void LeaveQueue(OverworldZoneManager world, WalkRules rules, IWalkAuthority permit)
        {
            if (permit is not RoadTravelerPart visitor || visitor.Kind != RoadPurpose.Shopping
                || visitor.Result != VisitResult.Outward || visitor.Destination != Current.ZoneID
                || completed != 0 || visits.Length != 1 || NextStop - Cursor > 6) return;
            for (int i = NextStop + 1; i <= NextStop + 6 && i + 1 < steps.Length; i++)
            {
                if (steps[i].ZoneID != Current.ZoneID) return;
                if (!steps[i].Equals(Current)) continue;
                if (steps[i+1].ZoneID != Current.ZoneID || !TravelPlanner.CanStep(world, ParentEntity, Current, steps[i+1], rules))
                    return;
                var prior = (steps, visits, visitor.Result, visitor.Response, visitor.ReviewAt);
                var path = steps.Take(Cursor).Concat(steps.Skip(i)).ToArray();
                BusinessAction.Try(tx =>
                {
                    if (!WorkerCalendarPart.TryUseClaim(ParentEntity, WorkID, OwnerID, tx)) return false;
                    tx.Do(() =>
                    {
                        steps = path;
                        visits = Array.Empty<int>();
                        visitor.Result = VisitResult.TurnedBack;
                        visitor.Response = WalkResponse.Redirect;
                        visitor.ReviewAt = 0;
                    }, () => (steps, visits, visitor.Result, visitor.Response, visitor.ReviewAt) = prior);
                    return Valid() && ReferenceEquals(Authority(), permit);
                });
                return;
            }
        }

        IReadOnlyList<TravelPoint> PlanSection(OverworldZoneManager world, int join, WalkRules rules,
            IReadOnlyList<TravelPoint> alternate, int allowance)
        {
            var allowed = new HashSet<(string from,string to)>();
            var zones = new HashSet<string>();
            void Include(IReadOnlyList<TravelPoint> route, int start, int end)
            {
                for (int i = start; i <= end; i++)
                {
                    var zone = route[i].ZoneID;
                    zones.Add(zone);
                    if (i > start && route[i-1].ZoneID != zone)
                        allowed.Add((route[i-1].ZoneID,zone));
                }
            }
            Include(steps, Cursor, join);
            if (alternate != null && alternate.Count > 1 && alternate.Count <= 4096
                && alternate[alternate.Count-1].Equals(steps[join])) Include(alternate, 0, alternate.Count-1);
            if (zones.Count > 24) return null;
            var check = new WalkRules
            {
                ExtraWeight = rules?.ExtraWeight ?? 0, DangerAt = rules?.DangerAt,
                MayTraverse = (a,b) => (a.ZoneID == b.ZoneID || allowed.Contains((a.ZoneID,b.ZoneID)))
                    && rules?.MayTraverse?.Invoke(a,b) != false
            };
            var plan = TravelPlanner.Plan(world, ParentEntity, zones, new[] { Current }, new[] { steps[join] }, check);
            return plan.Success && plan.ExposedVisits == 0 && plan.Steps.Count-1 <= join-Cursor+allowance
                ? plan.Steps : null;
        }

        // Preserve the executed prefix, original road revision and every stop
        // occurrence. A stop owner must also acknowledge its new step index.
        bool Adopt(IReadOnlyList<TravelPoint> walk, int join, IWalkAuthority permit, WalkResponse decision)
        {
            if (walk == null || walk.Count < 2 || !walk[0].Equals(Current) || join < Cursor || join > NextStop
                || !walk[walk.Count-1].Equals(steps[join]) || !ReferenceEquals(Authority(), permit)) return false;
            int delta = walk.Count - 1 - (join - Cursor);
            if (steps.Length + delta > Limit) return false;
            var oldSteps = steps;
            var oldVisits = visits;
            int stop = NextStop;
            var replacement = steps.Take(Cursor).Concat(walk).Concat(steps.Skip(join+1)).ToArray();
            var shifted = visits.Select((v,i) => i < completed ? v : v + delta).ToArray();
            var tx = new InventoryTransaction();
            try
            {
                if (!WorkerCalendarPart.TryUseClaim(ParentEntity, WorkID, OwnerID, tx)
                    || !permit.TryShiftVisit(this, stop, stop+delta, tx)) return false;
                tx.Do(() => { steps = replacement; visits = shifted; },
                    () => { steps = oldSteps; visits = oldVisits; });
                if (!Valid() || !ReferenceEquals(Authority(), permit)) return false;
                tx.Commit();
                permit.Decision = decision;
                if (decision == WalkResponse.Retreat) permit.Refuge = Cursor + 1;
                else permit.ReviewAfter = 0;
                return true;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}

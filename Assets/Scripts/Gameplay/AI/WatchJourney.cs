using System;
using System.Collections.Generic;
using System.IO;

namespace CavesOfOoo.Core
{
    /// <summary>The agreed travel around a local shift. Include the relief
    /// approach, withdrawal, a separate handover action and time to rest.
    /// Only the bound journey may advance these steps.</summary>
    internal sealed class WatchJourney
    {
        internal readonly string OwnerID;
        internal readonly int Departure, Checkpoint, Rest, ExpectedRelease;
        internal readonly IReadOnlyList<TravelPoint> Path;
        internal int RestingSince = -1;
        internal bool Departed, Returned;

        WatchJourney(string owner, int departure, List<TravelPoint> path, int post, int rest, int release)
        {
            OwnerID = owner;
            Departure = departure;
            Path = path.AsReadOnly();
            Checkpoint = post;
            Rest = rest;
            ExpectedRelease = release;
        }

        // A previous watch can be en route when the next one is quoted.
        // Its signed return is a forecast only. Departure still requires
        // physical presence and release of the earlier worker calendar entry.
        static TravelPoint? ExpectedStart(Entity worker, Zone zone, int departure)
        {
            if (zone?.GetEntityCell(worker) is not { } at) return null;
            if (worker.GetPart<JourneyPart>() is not { } trip)
                return new TravelPoint(zone.ZoneID, at.X, at.Y, at.Level);
            var visit = worker.GetPart<WatchVisitPart>();
            if (!trip.Enrolled || trip.Suspended || visit?.Assignment != trip.WorkID || visit.Ledger?.ID != trip.OwnerID
                || visit.Ledger.GetPart<GuardContractPart>()?.Find(visit.Assignment) is not { } prior
                || prior.WorkerID != worker.ID || prior.Proposed
                || prior.Journey is not { Departed: true, Returned: false } route || route.ExpectedRelease > departure
                || !WorkerCalendarPart.Holds(worker, trip.WorkID, trip.OwnerID)) return null;
            var home = route.Path[route.Path.Count - 1];
            if (home.ZoneID != zone.ZoneID || !home.Equals(trip.Steps[trip.Steps.Count - 1])) return null;
            return home;
        }

        internal static WatchJourney Plan(string owner, Entity worker, Zone zone, PatrolArea area,
            ShiftWindow window, int departure, int checkInBy, int rest)
        {
            var world = WorldLocationContext.For(zone);
            if (string.IsNullOrWhiteSpace(owner) || world == null || !window.Valid || !window.Includes(checkInBy)
                || area == null || !world.CachedZones.TryGetValue(area.ZoneID, out var site)
                || rest < 0 || departure < WorldClock.CurrentTick
                || departure > checkInBy || !GuardCoverageRules.Fit(worker, zone)
                || !worker.HasPart<GuardDutyPart>() || worker.GetPart<BrainPart>().Target != null) return null;
            TravelPoint At(Cell c) => new TravelPoint(c.ParentZone.ZoneID, c.X, c.Y, c.Level);
            if (ExpectedStart(worker, zone, departure) is not { } home) return null;
            var post = At(area.Visit(site, 0));
            var path = new List<TravelPoint> { home };
            var ids = new[] { zone.ZoneID, site.ZoneID };
            // A shortest approach can otherwise walk through the occupied
            // post to reach relief, or double back through the next watch.
            var handover = new WalkRules { MayTraverse = (_, to) => !to.Equals(post) };
            if (!home.Equals(post))
            {
                var relief = At(area.Relief(site));
                var approach = TravelPlanner.Plan(world, worker, ids, new[] { home }, new[] { relief }, handover);
                if (!approach.Success || !TravelPlanner.CanStep(world, worker, relief, post)) return null;
                for (int i = 1; i < approach.Steps.Count; i++) path.Add(approach.Steps[i]);
                path.Add(post);
            }
            int checkpoint = path.Count - 1;
            if (!home.Equals(post))
            {
                var exit = At(area.Exit(site));
                var back = TravelPlanner.Plan(world, worker, ids, new[] { exit }, new[] { home }, handover);
                if (!back.Success || !TravelPlanner.CanStep(world, worker, post, exit)) return null;
                path.AddRange(back.Steps);
            }
            int speed = worker.GetStatValue("Speed", TurnManager.DefaultSpeed);
            if (speed <= 0) return null;
            long returnEnergy = TurnManager.ActionThreshold; // handover
            for (int i = 0; i < area.Count - 1; i++)
                returnEnergy += TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(area.Visit(site, i));
            for (int i = checkpoint + 1; i < path.Count; i++)
                returnEnergy += TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(
                    world.CachedZones[path[i].ZoneID].GetCell(path[i].X, path[i].Y));
            long release = (long)window.End + rest + (returnEnergy + speed - 1) / speed;
            if (release > int.MaxValue) return null;
            var plan = new WatchJourney(owner, departure, path, checkpoint, rest, (int)release);
            return plan.CanReach(worker, departure, checkInBy) ? plan : null;
        }

        internal bool CanBook(Entity worker, int deadline) =>
            ExpectedStart(worker, worker?.SpatialZone, Departure) is { } start && start.Equals(Path[0])
            && CanReach(worker, Departure, deadline);

        internal bool CanDepart(Entity worker, int now, int deadline)
        {
            var zone = worker?.SpatialZone;
            return zone?.ZoneID == Path[0].ZoneID && zone.GetEntityCell(worker) == zone.GetCell(Path[0].X, Path[0].Y)
                && CanReach(worker, now, deadline);
        }

        bool CanReach(Entity worker, int now, int deadline)
        {
            var zone = worker.SpatialZone;
            if (now < Departure || now > deadline || !GuardCoverageRules.Fit(worker, zone)) return false;
            var world = WorldLocationContext.For(zone);
            int speed = worker.GetStatValue("Speed", TurnManager.DefaultSpeed);
            long energy = Math.Max(0L, -(long)(TurnManager.Active?.GetEnergy(worker) ?? 0));
            for (int i = 1; i <= Checkpoint; i++)
            {
                if (!TravelPlanner.CanStep(world, worker, Path[i - 1], Path[i])) return false;
                energy += TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(
                    world.CachedZones[Path[i].ZoneID].GetCell(Path[i].X, Path[i].Y));
            }
            return speed > 0 && energy <= (long)(deadline - now) * speed;
        }

        internal void Save(SaveWriter w)
        {
            w.WriteString(OwnerID);
            w.Write(Departure); w.Write(Checkpoint); w.Write(Rest); w.Write(ExpectedRelease);
            w.Write(RestingSince); w.Write(Departed); w.Write(Returned);
            w.Write(Path.Count);
            foreach (var p in Path) { w.WriteString(p.ZoneID); w.Write(p.X); w.Write(p.Y); }
        }

        internal static WatchJourney Load(SaveReader reader, PatrolArea area, int deadline, int end, int version)
        {
            string owner = reader.ReadString();
            int start = reader.ReadInt(), post = reader.ReadInt(), rest = reader.ReadInt(), release = reader.ReadInt();
            int waiting = reader.ReadInt();
            bool departed = reader.ReadBool(), returned = reader.ReadBool();
            int count = reader.ReadInt();
            if (string.IsNullOrWhiteSpace(owner) || start < 0 || start > deadline || count < 1
                || count > 4 * Zone.Width * Zone.Height + 1 || post < 0 || post >= count
                || rest < 0 || release < (long)end + rest || waiting < -1 || (returned && !departed))
                throw new InvalidDataException("Invalid watch journey.");
            var path = new List<TravelPoint>();
            for (int i = 0; i < count; i++)
            {
                var p = new TravelPoint(version >= 6 ? reader.ReadString() : area.ZoneID, reader.ReadInt(), reader.ReadInt());
                if (!TravelGround.ValidCell(p) || i > 0 && !TravelPlanner.AreNeighbors(path[i - 1], p))
                    throw new InvalidDataException("Disconnected watch journey.");
                path.Add(p);
            }
            if (!path[0].Equals(path[count - 1]) || !area.IsFirst(path[post]))
                throw new InvalidDataException("Mismatched watch locations.");
            return new WatchJourney(owner, start, path, post, rest, release)
            { RestingSince = waiting, Departed = departed, Returned = returned };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        const string Approach = "Sill road approach";
        const string OpeningGrant = "Sill.approach";
        const int Lead = 60;

        /// <summary>Explicit new-world opt-in. The counter, worker, hiring
        /// window and grant are independent of the order and its cargo.</summary>
        public static bool StartWatch(OverworldZoneManager map, TurnManager turns, Entity world)
        {
            if (map?.Factory == null || turns == null || turns.TickCount != 0 || turns != TurnManager.Active
                || world == null || world != TurnManager.World || !world.HasTag("WorldEntity")
                || world.GetIntProperty("TradeFounded", 0) != 1 || world.HasPart<WatchCommissionPart>()
                || world.GetPart<JourneySchedulePart>()?.StopNewDepartures != false
                || world.GetPart<EstablishedRoadPart>() is not { } roads || !roads.TryGet(FirstRoad, out var road)
                || road.WorldSeed != map.WorldSeed || road.PolicyVersion != WalkPlan.PolicyVersion) return false;
            var service = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.RoadID == FirstRoad && s.Home?.SpatialZone?.ZoneID == Sill);
            var counter = service?.Home;
            if (counter == null || counter.HasPart<GuardContractPart>() || counter.HasPart<WatchDeskPart>()
                || counter.HasPart<ShiftSchedulePart>() || WorkGrantPart.Find(counter, OpeningGrant) != null
                || WorldLocationContext.For(counter.SpatialZone) != map || service.Interval <= 0) return false;

            using var silence = MessageLog.WithoutObserver();
            var zone = counter.SpatialZone;
            var traffic = new HashSet<TravelPoint>(roads.Published.SelectMany(r => r.Outward.Concat(r.Home))
                .Where(p => p.ZoneID == zone.ZoneID));
            bool OffRoad(Entity candidate)
            {
                var at = zone.GetEntityCell(candidate);
                return at != null && !traffic.Contains(new TravelPoint(zone.ZoneID, at.X, at.Y, at.Level));
            }
            var willing = zone.GetReadOnlyEntitiesWithPart<GuardDutyPart>().Where(w => GuardCoverageRules.Fit(w, zone)
                && OffRoad(w) && !WorkerCalendarPart.OtherWork(w) && !w.HasPart<JourneyPart>() && w.GetPart<BrainPart>().Target == null
                && w.GetPart<WorkerCalendarPart>()?.Occupied != true).OrderBy(w => w.ID, StringComparer.Ordinal).ToList();
            var worker = willing.FirstOrDefault() ?? NewGuard(map, counter);
            if (worker == null || !TryPickApproach(zone, worker, road, traffic, out var area, out int occurrence)) return false;

            var review = new WatchCommissionPart { ID = OpeningGrant, Desk = counter, Next = 0 };
            if (willing.Count == 0) willing.Add(worker);
            review.Roster.AddRange(willing);
            int maxTerm = 6 * Day;
            if (!BusinessAction.Try(tx =>
            {
                var relief = area.Relief(zone);
                if (worker.SpatialZone == null && !Place(worker, zone, new TravelPoint(zone.ZoneID, relief.X, relief.Y), tx)) return false;
                Attach(counter, new GuardContractPart(), tx);
                Attach(counter, new WatchDeskPart { Worker = worker, Area = area, Slot = "roadside",
                    Wage = 2, Lead = Lead, Grace = 30, Rest = 20, MaxShifts = 3 }, tx);
                Attach(counter, new ShiftSchedulePart { FirstStart = Lead, Duration = WorldClock.BandLengthTicks,
                    StopBefore = int.MaxValue }, tx);
                Attach(counter, new WatchDispatchPart { Calendar = world }, tx);
                Attach(counter, new WorkGrantPart { GrantID = OpeningGrant, Purpose = GuardContractPart.Purpose,
                    Starts = 0, Expires = maxTerm, Limit = 6, PerJob = 2, Keep = 20 }, tx);
                Attach(counter, new WatchSupportPart { Desk = counter, Signer = counter, GrantID = OpeningGrant,
                    KnownUntil = maxTerm, Expected = occurrence * 10, Frequency = service.Interval,
                    Maximum = 2, NextBest = 2, Keep = 20 }, tx);
                Attach(counter, new WatchPartnerPart { Payer = counter, Signer = counter, GrantID = OpeningGrant, Share = 1 }, tx);
                Attach(counter, new WatchSectionPart { RoadID = road.ID, Occurrence = occurrence,
                    Revision = area.Revision, Site = area.SiteID }, tx);
                Attach(world, review, tx);
                return true;
            })) return false;
            review.Review(0);
            OfferRelief(map, counter, area);
            return true;
        }

        static void OfferRelief(OverworldZoneManager map, Entity counter, PatrolArea area)
        {
            const string grant = "Sill.relief";
            var zone = counter.SpatialZone;
            var at = area.Visit(zone, 0);
            if (at == null || !map.Factory.Blueprints.ContainsKey("Signpost")
                || WorkGrantPart.Find(counter, grant) != null) return;
            var sign = map.Factory.CreateEntity("Signpost");
            if (sign?.GetPart<PhysicsPart>() is not { Takeable: false } physics
                || sign.GetPart<RenderPart>() is not { } render || sign.GetPart<ExaminablePart>() is not { } examine) return;
            if (sign.GetPart<RegionalSignpostPart>() is { } road) sign.RemovePart(road);
            physics.Solid = false;
            render.DisplayName = "road watch post";
            examine.Text = "Stand here to take a short relief shift when the watch is vacant. Resting or leaving pauses your pay.";
            sign.AddPart(new WatchReliefPart { Desk = counter, GrantID = grant, Wage = 2, Duration = 300, Enabled = true });
            if (!zone.AddEntity(sign, at.X, at.Y)) return;
            counter.AddPart(new WorkGrantPart { GrantID = grant, Purpose = GuardContractPart.Purpose,
                Starts = 0, Expires = 30 * Day, PerJob = 2, Limit = 4, Keep = 20 });
            const string firm = "Sill.guardhouse";
            if (counter.GetPart<WatchDeskPart>()?.Worker?.GetPart<WatchAgencyPart>() is not { Withdrawn: false } consent
                || consent.Desk != counter || consent.Until <= WorldClock.CurrentTick
                || WorkGrantPart.Find(counter, firm) != null) return;
            sign.AddPart(new GuardhousePart { Desk = counter, GrantID = firm, Enabled = true });
            counter.AddPart(new WorkGrantPart { GrantID = firm, Purpose = GuardContractPart.Purpose,
                Starts = 0, Expires = 30 * Day, PerJob = 2, Limit = 4, Keep = 20 });
            examine.Text += " To open a guardhouse, install one camp box within two steps, off the road and patrol route."
                + " Meet the off-duty guard within reach of both box and post. Leave the post clear for the guard.";
        }

        // An existing public guard, quest character, shopkeeper or carrier is
        // never reassigned by profession alone. A fresh worker has an actual
        // weapon and receives no purse until work pays.
        static Entity NewGuard(OverworldZoneManager map, Entity counter)
        {
            var actor = map.Factory.CreateEntity("GleanersPorter");
            if (actor?.GetPart<BrainPart>() is not { } brain) return null;
            brain.ClearGoals();
            brain.Passive = false;
            actor.GetPart<RenderPart>().DisplayName = "Rowan, road warden";
            actor.GetPart<ExaminablePart>().Description = "Rowan takes paid watches along the road from Sill. The provisioner keeps the roster.";
            actor.AddPart(new GuardDutyPart());
            actor.AddPart(new WatchAgencyPart { Desk = counter, Until = 30 * Day });
            actor.AddPart(new WayReportsPart());
            actor.AddPart(new TravelMemoryPart());
            actor.AddPart(new TravelCarePart());
            actor.AddPart(new RoadsideVisitorPart { AllowedService = "Meal" });
            if (!actor.HasPart<InventoryPart>()) actor.AddPart(new InventoryPart());
            var pack = actor.GetPart<InventoryPart>();
            var blade = map.Factory.CreateEntity("Dagger");
            if (blade == null || !pack.AddObject(blade) || !pack.Equip(blade, "Hand")) return null;
            return actor;
        }

        static bool TryPickApproach(Zone zone, Entity worker, EstablishedRoad road, HashSet<TravelPoint> traffic,
            out PatrolArea area, out int occurrence)
        {
            area = null;
            occurrence = -1;
            var map = WorldLocationContext.For(zone);
            if (map == null) return false;
            var ground = new TravelGround(map, zone.ZoneID, worker, null);
            var offsets = new[] { (x: 0, y: -1), (x: 0, y: 1), (x: 1, y: 0), (x: -1, y: 0) };
            // Empty ground can still be in a hostile's sight. Check the
            // post, approach, withdrawal and corner before founding a desk.
            bool Suitable(Cell c)
            {
                if (c == null || c.X <= 0 || c.Y <= 0 || c.X >= Zone.Width - 1 || c.Y >= Zone.Height - 1
                    || !PatrolArea.Clear(worker, zone, c)) return false;
                var point = new TravelPoint(zone.ZoneID, c.X, c.Y);
                if (traffic.Contains(point)) return false;
                var surface = ground.Read(point, false);
                return surface.Passable && surface.Risk == WalkRisk.Clear;
            }
            int count = Math.Min(100, road.Outward.Count);
            foreach (int i in Enumerable.Range(8, Math.Max(0, count - 8)).Concat(new[] { 7, 6 }))
            {
                if (i >= count) continue;
                var p = road.Outward[i];
                if (p.ZoneID != zone.ZoneID) continue;
                foreach (var d in offsets)
                {
                    var at = zone.GetCell(p.X + d.x, p.Y + d.y);
                    if (!Suitable(at)) continue;
                    var side = offsets.Select(step => zone.GetCell(at.X + step.x, at.Y + step.y)).Where(Suitable).ToArray();
                    // Require a clear two-step withdrawal around the post.
                    // The relief square is also the new guard's off-duty home.
                    for (int a = 0; a < side.Length; a++)
                    for (int b = a + 1; b < side.Length; b++)
                    {
                        var corner = zone.GetCell(side[a].X + side[b].X - at.X, side[a].Y + side[b].Y - at.Y);
                        if (corner == at || !Suitable(corner) || !PatrolArea.Linked(zone, side[a], corner)
                            || !PatrolArea.Linked(zone, side[b], corner) || !PatrolArea.TryBind(Approach, 1,
                                zone, worker, new[] { at }, side[a], side[b], out area)) continue;
                        occurrence = i;
                        return true;
                    }
                }
            }
            return false;
        }
    }

    /// <summary>One observed physical approach. A timetable can refer to
    /// this occurrence without owning its assignment or payment.</summary>
    public sealed partial class WatchSectionPart : Part
    {
        public string RoadID, Site;
        public int Occurrence, Revision;
    }
}

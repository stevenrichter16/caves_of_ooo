using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CargoRouteTests : FiftyWorldFixture
    {
        static TravelPoint P(int x, int y) => new TravelPoint(WorldMap.ToZoneID(x / Zone.Width, y / Zone.Height),
            x % Zone.Width, y % Zone.Height);

        // The study records cardinal geometry. Replay each of its four turns
        // on known empty terrain, with enough approach room to realign.
        [TestCase(314159, 559, 200, 559, 201, 1, 0)]
        [TestCase(6, 799, 300, 799, 301, 1, 0)]
        [TestCase(7, 1120, 250, 1121, 250, 0, -1)]
        [TestCase(20, 1036, 275, 1037, 275, 0, -1)]
        public void LastSquareTurnNeedsAnAlignedApproachAndTwoIndependentLoops(int seed,
            int bx, int by, int x, int y, int dx, int dy)
        {
            var previous = P(bx, by);
            var edge = P(x, y);
            var landing = P(x + dx, y + dy);
            var initial = new CargoPose(edge, previous);
            var facing = new CargoPose(P(x + dx * 2, y + dy * 2), landing);
            var counter = new CargoPose(P(x + dx * 4, y + dy * 4), P(x + dx * 3, y + dy * 3));
            var world = OverworldZoneManager.CreateDetached(Factory, seed);
            var destination = new Zone(landing.ZoneID);
            world.SetActiveZone(destination);
            Zone = new Zone(edge.ZoneID);
            world.SetActiveZone(Zone);
            var worker = Place("GleanersPorter", edge.X, edge.Y);
            var box = Place("FreightBox", previous.X, previous.Y);
            Assert.False(CargoRoutePlanner.Permits(world, worker, box, initial, facing));
            var plan = CargoRoutePlanner.Plan(world, world.CachedZones.Keys, worker, box, edge, counter, 2, 1);
            Assert.NotNull(plan);
            Assert.AreEqual(0, plan.Loading);
            Assert.AreEqual(counter.Worker, plan.Steps[plan.Counter]);
            Assert.AreEqual(counter.Box, plan.Steps[plan.Counter-1]);
            Assert.AreNotEqual(counter.Box, plan.Steps[plan.Counter+1], "Never back into a trailing solid box.");
            Assert.AreEqual(edge, plan.Steps.Last());
            Assert.AreEqual(previous, plan.Steps[plan.Steps.Count-2]);
            Assert.AreEqual(edge, CargoRoutePlanner.Point(Zone.GetEntityCell(worker)));
            Assert.AreEqual(previous, CargoRoutePlanner.Point(Zone.GetEntityCell(box)));
            Assert.False(DragSystem.IsDragging(worker));
            int seams = 0;
            var pose = initial;
            for (int i = 1; i < plan.Steps.Count; i++)
            {
                bool crosses = plan.Steps[i].ZoneID != pose.Worker.ZoneID;
                if (crosses) { seams++; i++; }
                var next = new CargoPose(plan.Steps[i], plan.Steps[i - 1]);
                Assert.True(CargoRoutePlanner.Permits(world, worker, box, pose, next));
                pose = next;
            }
            Assert.AreEqual(2, seams);
        }

        [Test] public void WalkToTheBoxButDoNotLoadIfTheOnlyYardHasNoDeparture()
        {
            var world = OverworldZoneManager.CreateDetached(Factory, 64);
            Zone = new Zone("Overworld.0.0.0");
            world.SetActiveZone(Zone);
            var worker = Place("GleanersPorter", 20, 12);
            var box = Place("FreightBox", 19, 10);
            var start = P(20,10);
            var counter = new CargoPose(P(24,10), P(23,10));
            var plan = CargoRoutePlanner.Plan(world, world.CachedZones.Keys, worker, box, start, counter);
            Assert.NotNull(plan);
            Assert.AreEqual(2, plan.Loading);
            Assert.AreEqual(start, plan.Steps[plan.Loading]);
            Place("Wall", 24, 9); Place("Wall", 24, 11); Place("Wall", 25, 10);
            var limit = new WalkRules { DangerAt = p => p.X < 17 || p.X > 26 || p.Y < 8 || p.Y > 13
                ? WalkRisk.Immediate : WalkRisk.Clear };
            Assert.IsNull(CargoRoutePlanner.Plan(world, world.CachedZones.Keys, worker, box, start, counter, rules: limit));
            Assert.False(worker.HasPart<JourneyPart>());
            Assert.False(worker.HasPart<DragPart>());
        }

        [Test] public void ProjectedPayloadUsesTheActualMireThresholdAndPreservesTheReturn()
        {
            var world = OverworldZoneManager.CreateDetached(Factory, 64);
            Zone = new Zone("Overworld.15.7.0");
            world.SetActiveZone(Zone);
            var worker = Place("GleanersPorter", 53, 2);
            var box = Place("FreightBox", 54, 2);
            var sled = Link(box, 54, 2);
            var fittings = sled.GetPart<CargoFittingsPart>();
            fittings.Frame = 1;
            var mat = Place("MirePool", 53, 3);
            mat.AddPart(new FirmMirePart { X = 53, Y = 3, Raised = true });
            TravelPoint Point(int x, int y) => new TravelPoint(Zone.ZoneID, x, y);
            var start = Point(53, 2);
            var counter = new CargoPose(Point(53,5), Point(53,4));
            CargoRoute Search() => CargoRoutePlanner.Plan(world, world.CachedZones.Keys, worker, box, start, counter, 26, 0);
            var light = Search();
            Assert.NotNull(light);
            Assert.AreEqual(46, DragRules.WeightOf(box) + 26);
            Assert.AreEqual(Point(53, 3), light.Steps[1]);
            fittings.Guard = 2;
            var protectedPlan = Search();
            Assert.NotNull(protectedPlan);
            Assert.AreEqual(50, DragRules.WeightOf(box) + 26);
            Assert.False(protectedPlan.Steps.Take(protectedPlan.Counter).Contains(Point(53,3)));
            Assert.Greater(protectedPlan.Counter, light.Counter);
            Assert.Null(mat.GetPart<FirmMirePart>().Walker);
        }

        Entity Link(Entity box, int x, int y)
        {
            var sled = Place("CargoSled", x, y);
            sled.GetPart<PhysicsPart>().Takeable = false;
            var pair = sled.GetPart<CargoSledPart>();
            pair.Load = box; pair.Connection = 1;
            box.AddPart(new SledLoadPart { Sled = sled, Connection = 1 });
            Assert.True(CargoSledSupport.Paired(box, sled));
            return sled;
        }

        [Test] public void SkipNoContactOnEitherIntermediateEdgeSquare()
        {
            var world = OverworldZoneManager.CreateDetached(Factory, 64);
            var away = new Zone("Overworld.1.0.0");
            world.SetActiveZone(away);
            Zone = new Zone("Overworld.0.0.0");
            world.SetActiveZone(Zone);
            var worker = Place("GleanersPorter", 79, 10);
            var box = Place("FreightBox", 78, 10);
            var before = new CargoPose(P(79,10), P(78,10));
            var after = new CargoPose(P(81,10), P(80,10));
            bool Allowed() => CargoRoutePlanner.Permits(world, worker, box, before, after);
            Assert.True(Allowed());
            var obstacle = new Entity { ID = "footing" };
            obstacle.AddPart(new WalkingFootingPart { ExtraStepEnergy = 10 });
            Assert.True(Zone.AddEntity(obstacle, 79, 10));
            Assert.False(Allowed());
            Assert.True(Zone.RemoveEntity(obstacle));
            Assert.True(away.AddEntity(obstacle, 0, 10));
            Assert.False(Allowed());
            Assert.True(away.MoveEntity(obstacle, 1, 10));
            Assert.True(Allowed());
        }
    }
}

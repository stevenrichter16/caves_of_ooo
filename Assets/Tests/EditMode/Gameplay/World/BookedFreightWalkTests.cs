using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class BookedFreightWalkTests : FiftyWorldFixture
    {
        private const string Field = RepairCultivationSite.ZoneID;
        private const string Town = MorrowfastSceneRuntime.ZoneID;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static RecordedRoutePoint Step(string zone, int x, int y, RouteFootfallKind kind = RouteFootfallKind.Walk)
            => new RecordedRoutePoint { ZoneId = zone, X = x, Y = y, Kind = kind };

        private static RecordedRoute Survey()
        {
            var route = new RecordedRoute { Name = "Allotment to the west bank" };
            route.Points.Add(Step(Field, 75, 22, RouteFootfallKind.Start));
            for (int x = 76; x <= 79; x++) route.Points.Add(Step(Field, x, 22));
            route.Points.Add(Step(Town, 0, 22, RouteFootfallKind.Crossing));
            for (int x = 1; x <= 21; x++) route.Points.Add(Step(Town, x, Math.Max(14, 22 - x)));
            return route;
        }

        private static object Book(RecordedRoute route)
        {
            var type = typeof(RecordedRoute).Assembly.GetType("CavesOfOoo.Core.BookedFreightWalk");
            Assert.That(type, Is.Not.Null, "The booking must take a durable copy of the recorded walk.");
            var fromRecorded = type.GetMethod("FromRecorded", Static);
            Assert.That(fromRecorded, Is.Not.Null);
            return fromRecorded.Invoke(null, new object[] { route });
        }

        private static T Read<T>(object walk, string name)
        {
            var member = walk.GetType().GetField(name, Instance);
            Assert.That(member, Is.Not.Null, name);
            return (T)member.GetValue(walk);
        }

        private static RecordedRoute Trace(object walk)
        {
            Assert.That(walk, Is.Not.Null, "The matched survey from the western field should be bookable.");
            return Read<RecordedRoute>(walk, "Route");
        }

        private static string Advance(object walk, Entity worker, Zone zone)
        {
            var advance = walk.GetType().GetMethod("Advance", Instance);
            Assert.That(advance, Is.Not.Null);
            bool Walk(Cell step)
            {
                var at = zone.GetEntityCell(worker);
                int dx = step.X - at.X, dy = step.Y - at.Y;
                Assert.That(Math.Abs(dx) + Math.Abs(dy), Is.EqualTo(1));
                return MovementSystem.TryMoveDetailed(worker, zone, dx, dy).Moved;
            }
            return advance.Invoke(walk, new object[] { worker, zone, new Func<Cell, bool>(Walk) }).ToString();
        }

        private (Zone field, Entity worker) CarrierAt(int x, int y)
        {
            var field = new Zone(Field);
            var worker = Factory.CreateEntity("GleanersPorter");
            Assert.That(field.AddEntity(worker, x, y), Is.True);
            return (field, worker);
        }

        [Test]
        public void BookingCopiesTheSurveyAndUsesItsOwnCarrierCrossing()
        {
            var route = Survey();
            route.Points[1].Required = true;
            var booking = Book(route);
            var trace = Trace(booking);
            int crossing = trace.Points.FindIndex(point => point.Kind == RouteFootfallKind.Crossing);
            Assert.That(crossing, Is.GreaterThan(0));
            Assert.That((trace.Points[crossing - 1].ZoneId, trace.Points[crossing - 1].X, trace.Points[crossing - 1].Y),
                Is.EqualTo((Field, 79, 21)));
            Assert.That((trace.Points[crossing].ZoneId, trace.Points[crossing].X, trace.Points[crossing].Y),
                Is.EqualTo((Town, 0, 21)));
            Assert.That(route.Points.Single(point => point.Kind == RouteFootfallKind.Crossing).Y, Is.EqualTo(22));

            route.Name = "Another survey";
            route.Points[1].Required = false;
            route.Points[1].X = 10;
            route.Points.Clear();
            Assert.That(trace.Name, Is.EqualTo("Allotment to the west bank"));
            Assert.That(trace.Points.Where(point => point.Required).Select(point => (point.ZoneId, point.X, point.Y)),
                Is.EqualTo(new[] { (Field, 76, 22) }));
            Assert.That(Read<int>(booking, "Next"), Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExactCrossingCannotReplaceAPlayerPointMarkedRequired(bool arrival)
        {
            var route = Survey();
            int crossing = route.Points.FindIndex(point => point.Kind == RouteFootfallKind.Crossing);
            route.Points[arrival ? crossing : crossing - 1].Required = true;

            Assert.That(Book(route), Is.Null);
        }

        [TestCase("gap")]
        [TestCase("wrong-row")]
        [TestCase("fallback")]
        public void UnprovenOrWrongEdgeCrossingsCannotBeBooked(string defect)
        {
            var route = Survey();
            int crossing = route.Points.FindIndex(point => point.Kind == RouteFootfallKind.Crossing);
            if (defect == "gap") route.Points[crossing - 2].Kind = RouteFootfallKind.Gap;
            if (defect == "wrong-row") route.Points[crossing - 1].Y = route.Points[crossing].Y = 21;
            if (defect == "fallback") route.Points[crossing].X = 1;

            Assert.That(Book(route), Is.Null);
        }

        [Test]
        public void DetourCannotSkipTheRequiredCellAndRejoinsItWhenItOpens()
        {
            var route = Survey();
            route.Points[3].Required = true;
            var booking = Book(route);
            Trace(booking);
            var (field, worker) = CarrierAt(75, 22);
            var optionalBlocker = Factory.CreateEntity("Wall");
            var requiredBlocker = Factory.CreateEntity("Wall");
            Assert.That(field.AddEntity(optionalBlocker, 77, 22), Is.True);
            Assert.That(field.AddEntity(requiredBlocker, 78, 22), Is.True);
            Assert.That(Advance(booking, worker, field), Is.EqualTo("Stepped"));
            Assert.That(field.GetEntityPosition(worker), Is.EqualTo((76, 22)));

            Assert.That(Advance(booking, worker, field), Is.EqualTo("Blocked"));
            Assert.That(field.GetEntityPosition(worker), Is.EqualTo((76, 22)));
            Assert.That(Read<int>(booking, "Next"), Is.LessThanOrEqualTo(3));

            Assert.That(field.RemoveEntity(requiredBlocker), Is.True);
            var walked = new List<(int x, int y)>();
            for (int i = 0; i < 8 && field.GetEntityPosition(worker) != (78, 22); i++)
            {
                Assert.That(Advance(booking, worker, field), Is.EqualTo("Stepped"));
                walked.Add(field.GetEntityPosition(worker));
            }
            Assert.That(walked.Count, Is.GreaterThan(1));
            Assert.That(walked.Contains((77, 22)), Is.False);
            Assert.That(walked.Last(), Is.EqualTo((78, 22)));
        }

        [Test]
        public void TwoRequiredVisitsToTheSameCellAreCountedInOrder()
        {
            var route = Survey();
            route.Points[1].Required = true;
            route.Points.Insert(2, Step(Field, 76, 21));
            route.Points.Insert(3, Step(Field, 76, 22));
            route.Points[3].Required = true;
            var booking = Book(route);
            var trace = Trace(booking);
            var (field, worker) = CarrierAt(75, 22);

            Assert.That(trace.Points.Where(point => point.Required).Select(point => (point.X, point.Y)),
                Is.EqualTo(new[] { (76, 22), (76, 22) }));
            var walked = new List<(int x, int y)>();
            for (int i = 0; i < 3; i++)
            {
                Assert.That(Advance(booking, worker, field), Is.EqualTo("Stepped"));
                walked.Add(field.GetEntityPosition(worker));
            }
            Assert.That(walked, Is.EqualTo(new[] { (76, 22), (76, 21), (76, 22) }));
            Assert.That(Read<int>(booking, "Next"), Is.EqualTo(4));
        }

        [Test]
        public void ADisplacedCarrierCanReturnToTheCompletedReceivingStep()
        {
            var booking = Book(Survey());
            var trace = Trace(booking);
            int completed = trace.Points.Count;
            booking.GetType().GetField("Next", Instance).SetValue(booking, completed - 1);
            var town = new Zone(Town);
            var worker = Factory.CreateEntity("GleanersPorter");
            Assert.That(town.AddEntity(worker, 20, 14), Is.True);
            Assert.That(Advance(booking, worker, town), Is.EqualTo("Stepped"));
            Assert.That(Read<int>(booking, "Next"), Is.EqualTo(completed));
            Assert.That(town.GetEntityPosition(worker), Is.EqualTo((21, 14)));

            Assert.That(town.MoveEntity(worker, 21, 13), Is.True);
            Assert.That(Advance(booking, worker, town), Is.EqualTo("Stepped"));
            Assert.That(town.GetEntityPosition(worker), Is.EqualTo((21, 14)));
            Assert.That(Read<int>(booking, "Next"), Is.EqualTo(completed));
            Assert.That(Advance(booking, worker, town), Is.EqualTo("LegComplete"));
        }
    }
}

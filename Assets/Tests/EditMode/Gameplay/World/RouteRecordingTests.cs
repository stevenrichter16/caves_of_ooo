using System.Collections;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class RouteRecordingTests : FiftyWorldFixture
    {
        private static object Record(string method, params object[] args)
        {
            var recorder = typeof(Zone).Assembly.GetType("CavesOfOoo.Core.RouteRecording");
            Assert.That(recorder, Is.Not.Null, "The gameplay route recorder is missing.");
            var entry = recorder.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
            Assert.That(entry, Is.Not.Null, method);
            return entry.Invoke(null, args);
        }

        private static object Read(object owner, string field)
        {
            Assert.That(owner, Is.Not.Null, field);
            var member = owner.GetType().GetField(field, BindingFlags.Public | BindingFlags.Instance);
            Assert.That(member, Is.Not.Null, field);
            return member.GetValue(owner);
        }

        private static object Draft(Entity actor) => Read(Record("Get", actor), "Draft");
        private static IList Points(object route) => (IList)Read(route, "Points");

        private static (string zone, int x, int y, string kind) Footfall(object point)
            => ((string)Read(point, "ZoneId"), (int)Read(point, "X"), (int)Read(point, "Y"), Read(point, "Kind").ToString());

        private void Walk(int dx, int dy)
        {
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, dx, dy).Moved, Is.True);
        }

        [Test]
        public void ARecordedBendAndLoopKeepSeparateRequiredOccurrencesThroughSave()
        {
            Assert.That(Record("Start", Actor, Zone), Is.True);
            Walk(1, 0);
            Assert.That(Record("MarkRequired", Actor, Zone), Is.True);
            Walk(0, 1);
            Assert.That(MovementSystem.TryMove(Actor, Zone, 0, -1), Is.True);
            Walk(1, 0);

            var points = Points(Draft(Actor));
            var expected = new[]
            {
                (Zone.ZoneID, 10, 10, "Start"),
                (Zone.ZoneID, 11, 10, "Walk"),
                (Zone.ZoneID, 11, 11, "Walk"),
                (Zone.ZoneID, 11, 10, "Walk"),
                (Zone.ZoneID, 12, 10, "Walk"),
            };
            Assert.That(points.Cast<object>().Select(Footfall).ToArray(), Is.EqualTo(expected));
            Assert.That(Read(points[1], "Required"), Is.True);
            Assert.That(Read(points[3], "Required"), Is.False, "The return to the same cell is a different occurrence.");
            Assert.That(Record("Save", Actor, Zone, "Bank loop"), Is.True);
            Assert.That(Draft(Actor), Is.Null);

            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor);
            var state = Record("Get", restored);
            Assert.That(Read(state, "Draft"), Is.Null);
            var saved = (IList)Read(state, "Saved");
            Assert.That(saved.Count, Is.EqualTo(1));
            Assert.That(Read(saved[0], "Name"), Is.EqualTo("Bank loop"));
            var restoredPoints = Points(saved[0]);
            Assert.That(restoredPoints.Cast<object>().Select(Footfall).ToArray(), Is.EqualTo(expected));
            Assert.That(Read(restoredPoints[1], "Required"), Is.True);
            Assert.That(Read(restoredPoints[3], "Required"), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EdgeRecordingUsesTheActualNativeArrivalAndMarksAnyFallbackAsAGap(bool blockArrival)
        {
            var source = new Zone("Overworld.2.6.0");
            var target = new Zone("Overworld.3.6.0");
            Assert.That(Zone.TryTransferEntityTo(Actor, source, 79, 21), Is.True);
            Zone = source;
            var manager = new ZoneManager(Factory);
            manager.SetActiveZone(target);
            manager.SetActiveZone(source);
            SettlementRuntime.ActiveZone = source;
            if (blockArrival) Assert.That(target.AddEntity(Factory.CreateEntity("Wall"), 0, 21), Is.True);
            Assert.That(Record("Start", Actor, source), Is.True);
            var departure = source.GetEntityCell(Actor);

            var result = ZoneTransitionSystem.TransitionPlayer(Actor, source, TransitionDirection.East,
                departure.X, departure.Y, manager, null);
            Assert.That(result.Success, Is.True, result.ErrorReason);
            Assert.That(result.NewZone, Is.SameAs(target));
            var arrived = target.GetEntityCell(Actor);
            Assert.That(arrived, Is.Not.Null);
            Assert.That((arrived.X, arrived.Y) == (0, 21), Is.EqualTo(!blockArrival));
            manager.SetActiveZone(target);
            SettlementRuntime.ActiveZone = target;
            Record("RecordCrossing", Actor, source, departure, TransitionDirection.East, result);

            var points = Points(Draft(Actor));
            Assert.That(points.Cast<object>().Select(Footfall).ToArray(), Is.EqualTo(new[]
            {
                (source.ZoneID, 79, 21, "Start"),
                (target.ZoneID, arrived.X, arrived.Y, blockArrival ? "Gap" : "Crossing"),
            }));
        }

        [Test]
        public void RefusedMovementAndWaitingAddNothingButRelocationRecordsOneActualGap()
        {
            Assert.That(Record("Start", Actor, Zone), Is.True);
            Place("Wall", 11, 10);
            var origin = Zone.GetEntityCell(Actor);
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.False);
            Record("RecordWalk", Actor, Zone, origin, 1, 0);
            Clock.AddEntity(Actor);
            Clock.ProcessUntilPlayerTurn();
            Clock.EndTurn(Actor, Zone);
            Clock.ProcessUntilPlayerTurn();
            Record("RecordGapIfMoved", Actor, Zone);
            Assert.That(Points(Draft(Actor)).Count, Is.EqualTo(1));

            Assert.That(Zone.MoveEntity(Actor, 14, 12), Is.True);
            Record("RecordGapIfMoved", Actor, Zone);
            Record("RecordGapIfMoved", Actor, Zone);
            Assert.That(Points(Draft(Actor)).Cast<object>().Select(Footfall).ToArray(), Is.EqualTo(new[]
            {
                (Zone.ZoneID, 10, 10, "Start"),
                (Zone.ZoneID, 14, 12, "Gap"),
            }));
            Assert.That(Record("Cancel", Actor), Is.True);
            Assert.That(Draft(Actor), Is.Null);
        }
    }
}

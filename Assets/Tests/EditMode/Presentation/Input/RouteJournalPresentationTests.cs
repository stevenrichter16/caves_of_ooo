using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class RouteJournalPresentationTests
    {
        private static string Read(RecordedRoute route, string method = "DescribeRoute")
            => (string)typeof(InputHandler).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, new object[] { route });

        private static RecordedRoutePoint Visit(string zone, int x, int y, RouteFootfallKind kind, bool required = false)
            => new RecordedRoutePoint { ZoneId = zone, X = x, Y = y, Kind = kind, Required = required };

        [Test]
        public void MapTripShowsTheInterruptionAndKeepsLocalAndMapCoordinatesDistinct()
        {
            const string sill = "Overworld.10.10.0";
            var route = new RecordedRoute();
            route.Points.Add(Visit(sill, 70, 11, RouteFootfallKind.Start));
            route.Points.Add(Visit(sill, 70, 10, RouteFootfallKind.Walk));
            route.Points.Add(Visit(sill, 70, 9, RouteFootfallKind.Walk, true));
            route.Points.Add(Visit(WorldMap.WorldMapZoneID, 40, 13, RouteFootfallKind.Gap));
            route.Points.Add(Visit("Overworld.11.10.0", 40, 12, RouteFootfallKind.Gap));

            string journal = Read(route);
            Assert.That(Read(route, "RouteJournalTitle"), Does.Contain("2 steps").And.Contain("gap").IgnoreCase);
            Assert.That(journal, Does.Contain("map [10,10]").And.Contain("tile [70,9]").And.Contain("map [11,10]"));
            Assert.That(journal, Does.Contain("Required stop at step 2").And.Contain("world map").And.Contain("Gap"));
            Assert.That(journal, Does.Not.Contain("Overworld.").And.Not.Contain("40,13").And.Not.Contain("40, 13"));
            Assert.AreEqual(5, route.Points.Count);
            Assert.True(route.Points[2].Required);
        }

        [Test]
        public void OrdinaryCrossingCountsAsAWalkWithoutPromisingAValidBooking()
        {
            var route = new RecordedRoute { Name = "East road" };
            route.Points.Add(Visit("Overworld.10.10", Zone.Width - 1, 9, RouteFootfallKind.Start));
            route.Points.Add(Visit("Overworld.11.10.0", 0, 9, RouteFootfallKind.Crossing));
            Assert.That(Read(route), Does.Contain("East road").And.Contain("Crossing").And.Contain("porter").IgnoreCase);
            Assert.That(Read(route, "RouteJournalTitle"), Does.Contain("1 step").And.Not.Contain("1 steps"));
            Assert.That(Read(route), Does.Not.Contain("gap").IgnoreCase);
        }

        [Test]
        public void NonMapRelocationDoesNotBlameTheMapOrHideARequiredStopOrTheLimit()
        {
            var route = new RecordedRoute { Truncated = true };
            route.Points.Add(Visit("Overworld.11.10.0", 14, 10, RouteFootfallKind.Start));
            route.Points.Add(Visit("Overworld.11.10.1", 15, 13, RouteFootfallKind.Gap, true));
            string text = Read(route);
            Assert.That(text, Does.Contain("Gap").And.Contain("depth 1").And.Contain("Required stop").And.Contain("limit"));
            Assert.That(text, Does.Not.Contain("world map").IgnoreCase);
        }
    }
}

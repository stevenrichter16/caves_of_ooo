using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenAreaTests
    {
        internal const string Site = "farm-track";
        internal const int Revision = 3;

        internal static PatrolArea Bind(FirstHourAmbushSaveTests.Fixture f, params int[] xs)
        {
            var z = f.Zone;
            Assert.True(PatrolArea.TryBind(Site, Revision, z, f.Actor, xs.Select(x => z.GetCell(x, 10)).ToArray(),
                z.GetCell(20, 11), z.GetCell(20, 9), out var area));
            return area;
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void InspectPostOrRepeatedWalkWithoutChangingTheYard(int length)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var zone = f.Zone;
            var walk = new[] { 20, 21, 20, 19 }.Take(length).Select(x => zone.GetCell(x, 10)).ToArray();
            var cells = walk.Concat(new[] { zone.GetCell(20, 11), zone.GetCell(20, 9) }).ToArray();
            var occupants = cells.Select(c => c.Occupants.ToArray()).ToArray();
            var explored = cells.Select(c => (c.Explored, c.IsVisible)).ToArray();
            Assert.True(PatrolArea.TryBind(Site, Revision, zone, f.Actor, walk, cells[length], cells[length + 1], out var area));
            walk[0] = zone.GetCell(1, 1);
            Assert.AreEqual(length, area.Count);
            for (int i = 0; i < length; i++)
            {
                Assert.AreSame(cells[i], area.Visit(zone, i));
                Assert.True(area.Contains(cells[i]));
            }
            Assert.AreSame(cells[length], area.Relief(zone));
            Assert.AreSame(cells[length + 1], area.Exit(zone));
            Assert.False(area.Contains(area.Relief(zone)));
            Assert.False(area.Contains(area.Exit(zone)));
            Assert.False(area.Contains(zone.GetCell(22, 10)));
            Assert.False(area.Matches(Site, Revision - 1));
            Assert.False(area.Matches("other", Revision));
            Assert.IsNull(area.Visit(new Zone("other"), 0));
            Assert.IsNull(area.Visit(zone, length));
            for (int i = 0; i < cells.Length; i++)
            {
                CollectionAssert.AreEqual(occupants[i], cells[i].Occupants.ToArray());
                Assert.AreEqual(explored[i], (cells[i].Explored, cells[i].IsVisible));
            }
        }

        [Test]
        public void RejectWrongFloorZoneAndDiscontinuities()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var z = f.Zone;
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(22, 10, UpperSupport.Solid));
            Assert.True(layout.TryAddSurface(21, 10, UpperSupport.Span));
            Assert.True(layout.TryAddStair(22, 11, 22, 10));
            Assert.True(z.TryInstallUpperLevel(layout));
            var upper = z.GetCell(21, 10, WalkLevel.Upper);
            var at = z.GetCell(20, 10);
            var relief = z.GetCell(20, 11);
            var exit = z.GetCell(20, 9);
            bool Accept(Cell[] walk, Cell meet, Cell leave) =>
                PatrolArea.TryBind(Site, Revision, z, f.Actor, walk, meet, leave, out _);
            Assert.NotNull(upper);
            Assert.False(Bind(f, 20, 21).Contains(upper));
            Assert.False(Accept(new[] { at, upper }, relief, exit));
            Assert.False(Accept(new[] { at, new Zone("other").GetCell(21, 10) }, relief, exit));
            Assert.False(Accept(new[] { at, z.GetCell(18, 10) }, relief, exit));
            Assert.False(Accept(new[] { at }, z.GetCell(20, 12), exit));
            Assert.False(Accept(new[] { at }, relief, z.GetCell(20, 7)));
            Assert.False(Accept(new[] { at }, relief, relief));
            Assert.False(Accept(new[] { at, exit }, relief, exit));
        }

        [Test]
        public void BlockedApproachOrDangerousExitRefusesBinding()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var z = f.Zone;
            var trigger = new Entity();
            trigger.AddPart(new SpikeTrapTriggerPart());
            Assert.True(z.AddEntity(trigger, 20, 9));
            bool Accept() => PatrolArea.TryBind(Site, Revision, z, f.Actor, new[] { z.GetCell(20, 10) },
                z.GetCell(20, 11), z.GetCell(20, 9), out _);
            Assert.False(Accept());
            Assert.True(z.RemoveEntity(trigger));
            var wall = new Entity();
            wall.SetTag("Solid");
            Assert.True(z.AddEntity(wall, 20, 11));
            Assert.False(Accept());
            Assert.True(z.RemoveEntity(wall));
            Assert.True(Accept());
        }
    }
}

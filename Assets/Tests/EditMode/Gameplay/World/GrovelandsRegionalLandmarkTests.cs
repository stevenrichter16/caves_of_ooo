using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GrovelandsRegionalLandmarkTests
    {
        static Entity[] Marked(Zone z) => z.GetReadOnlyEntities()
            .Where(e => GrovelandsLandmarks.Read(e) != GroveLandmark.None).ToArray();

        [TestCase(65, "4.7.0", "Hollow")]
#if UNITY_EDITOR
        // The external .NET runner deliberately substitutes its own zone
        // hashes. In the fields that changes the finds on the route.
        [TestCase(65, "4.0.0", "Yoke")]
        [TestCase(777, "1.1.0", "Gleaner")]
#endif
        [TestCase(18, "1.7.0", "Bells")]
        [TestCase(777, "1.5.0", "HighWater")]
        [TestCase(65, "7.3.0", null)]    // Fen bridge already fills the frame.
        [TestCase(65, "0.5.0", null)]    // Cathedral.
        [TestCase(65, "5.7.0", null)]    // Quiet shelf.
        [TestCase(65, "6.4.0", null)]    // Choir stalls.
        [TestCase(18, "2.0.0", null)]    // Same motif as the hollow, full view.
        [TestCase(777, "6.5.0", null)]
        public void WalkInLeavesTheTimberAndClearingsIntact(int seed, string site, string motif)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            // An unvisited spring clearing from a pre-market map can still grow this bell tree.
            if (site == "1.7.0") world.WorldMap.SetPOI(1,7,null);
            var z = world.GetZone("Overworld." + site);
            var found = Marked(z);
            if (motif == null) { Assert.IsEmpty(found); return; }
            Assert.AreEqual(1, found.Length);
            var owner = found.Single();
            var c = z.GetEntityCell(owner);
            var p = GrovelandsCompositionPlan.ForFloor(z, seed);
            Assert.AreEqual(motif, GrovelandsLandmarks.Read(owner).ToString());
            Assert.AreEqual("Tree", owner.BlueprintName);
            Assert.AreEqual(WalkLevel.Ground, c.Level);
            Assert.True(owner.GetPart<HarvestablePart>().IsTimberChop);
            Assert.False(owner.HasPart<FruitingBoughPart>());
            Assert.False(FruitingBoughPart.FruitingSite(seed, p.WorldX, p.WorldY, c.X, c.Y));
            Assert.False(p.IsApproach(c.X, c.Y));
            Assert.True(c.BlocksMovement());
            Assert.AreNotEqual(GroveProminence.Quiet, p.Site.Prominence);
            for (int x = c.X - 1; x <= c.X + 1; x++)
                Assert.AreEqual("Grass", z.GetCell(x, c.Y - 1).Objects.Single().BlueprintName);
        }

        [Test]
        public void ATreeKeepsItsMarkThroughContinueAndDoesNotTransferItWhenFelled()
        {
            const string id = "Overworld.4.7.0";
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
            var zone = world.GetZone(id);
            world.SetActiveZone(zone);
            var tree = Marked(zone).Single();
            var cell = zone.GetEntityCell(tree);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player, 0, GrovelandsCompositionPlan.ForFloor(zone, 65).WestY));
            using var stream = new MemoryStream();
            GameSessionState.Capture("trees", "test", world, null, player).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, scope.Factory)).ZoneManager.GetZone(id);
            var same = Marked(saved).Single();
            Assert.AreEqual(tree.ID, same.ID);
            Assert.AreEqual(GroveLandmark.Hollow, GrovelandsLandmarks.Read(same));
            Assert.AreSame(saved.GetCell(cell.X, cell.Y), saved.GetEntityCell(same));
            Assert.True(saved.RemoveEntity(same));
            Assert.True(saved.AddEntity(scope.Factory.CreateEntity("Tree"), cell.X, cell.Y));
            Assert.IsEmpty(Marked(saved));
        }

        [Test]
        public void AClosedCrownOrANearbyFindVetoesTheOnlyCandidate()
        {
            using var scope = new DensityLootTestScope();
            var plan = GrovelandsCompositionPlan.Create("Overworld.4.7.0", 65);
            var z = new Zone(plan.ZoneID);
            Entity Put(string name, int x, int y)
            {
                var e = scope.Factory.CreateEntity(name);
                Assert.True(z.AddEntity(e, x, y));
                return e;
            }
            var corner = Put("Grass", 0, 0);
            for (int x = 14; x <= 16; x++) Put("Grass", x, 10);
            var tree = Put("Tree", 15, 11);
            GrovelandsLandmarks.Finish(z, plan);
            Assert.IsEmpty(Marked(z), "An older floor has no mark");
            plan.Site.Record(corner);
            foreach (string name in new[] { "VineWall", "WovenBasket" })
            {
                var obstacle = name == "VineWall" ? Put(name, 14, 10) : Put(name, 17, 11);
                GrovelandsLandmarks.Finish(z, plan);
                Assert.IsEmpty(Marked(z), name);
                Assert.True(z.RemoveEntity(obstacle));
            }

            var cells = z.GetReadOnlyEntities().ToDictionary(e => e, z.GetEntityCell);
            var reachable = GroveRoutes.Dry(z, z.GetCell(0, plan.WestY), true);
            GrovelandsLandmarks.Finish(z, plan);
            Assert.AreSame(tree, Marked(z).Single());
            Assert.AreEqual(cells.Count, z.EntityCount);
            foreach (var pair in cells) Assert.AreSame(pair.Value, z.GetEntityCell(pair.Key));
            Assert.True(reachable.SetEquals(GroveRoutes.Dry(z, z.GetCell(0, plan.WestY), true)));
            foreach (var c in z.Cells) Assert.False(c.IsVisible || c.Explored);
        }

        [Test]
        public void BellsReportDangerWithoutGivingAwayAnUnseenBeast()
        {
            using var scope = new DensityLootTestScope();
            var z = new Zone("Overworld.1.7.0");
            var tree = scope.Factory.CreateEntity("Tree");
            tree.SetIntProperty(GrovelandsLandmarks.Key, (int)GroveLandmark.Bells);
            Assert.True(z.AddEntity(tree, 22, 10));
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player, 21, 10));
            var root = z.GetEntityCell(tree);
            root.IsVisible = root.Explored = true;
            var beast = scope.Factory.CreateEntity("Mosshulk");
            Assert.True(z.AddEntity(beast, 33, 10));
            var brain = beast.GetPart<BrainPart>();
            brain.SetPersonallyHostile(player, false);
            bool Warns() => GrovelandsLandmarks.Alarmed(z, root, player);
            string Look() => tree.GetPart<ExaminablePart>().BuildWorldExamineLine(z, root, player);
            LookSnapshot Focus() => LookQueryService.BuildSnapshot(player, z, root.X, root.Y);
            Assert.False(Warns());
            StringAssert.Contains("Bell tree", Focus().Header);
            StringAssert.StartsWith("Pale bells", Focus().DetailLines.First());
            Assert.True(z.MoveEntity(beast, 32, 10));
            Assert.True(Warns());
            StringAssert.Contains("A hostile mosshulk", Look());
            Assert.True(z.MoveEntity(player, 14, 10));
            var alert = Focus();
            StringAssert.StartsWith("Hostile mosshulk nearby.", alert.DetailLines.First());
            Assert.AreSame(tree, alert.PrimaryEntity);
            Assert.False(z.GetEntityCell(beast).Explored || z.GetEntityCell(beast).IsVisible);
            root.IsVisible = false;
            Assert.False(Warns());
            StringAssert.DoesNotContain("A hostile mosshulk", Look());
            StringAssert.DoesNotContain("Bell tree", Focus().Header);
            StringAssert.DoesNotContain("mosshulk", string.Join(" ", Focus().DetailLines));
            root.IsVisible = true;
            beast.GetStat("Hitpoints").BaseValue = 0;
            Assert.False(Warns());
            StringAssert.DoesNotContain("A hostile mosshulk", Look());
            StringAssert.StartsWith("Pale bells", Focus().DetailLines.First());
            beast.GetStat("Hitpoints").BaseValue = 55;
            Assert.True(Warns());
            brain.PersonalEnemies.Clear();
            Assert.True(brain.SetPartyLeader(player));
            Assert.False(Warns());
            Assert.True(z.RemoveEntity(beast));
            Assert.False(Warns());
            Assert.AreEqual((int)GroveLandmark.Bells, tree.GetIntProperty(GrovelandsLandmarks.Key),
                "A save must contain only the tree's identity");
            tree.SetIntProperty(GrovelandsLandmarks.Key, (int)GroveLandmark.Alarm);
            Assert.AreEqual(GroveLandmark.None, GrovelandsLandmarks.Read(tree));
        }

        [Test]
        public void AQuietSiteHasNoMotifEvenWhenTheShapeMatches()
        {
            foreach (GroveLayout shape in System.Enum.GetValues(typeof(GroveLayout)))
            foreach (var kind in new[] { Formation.Grove, Formation.CompostingField, Formation.TendrilFen })
                Assert.AreEqual(GroveLandmark.None,
                    GrovelandsLandmarks.Motif(kind, new GroveSite(shape, GroveProminence.Quiet)));
        }
    }
}

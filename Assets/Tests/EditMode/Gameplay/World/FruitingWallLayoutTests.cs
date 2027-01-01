using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class FruitingWallLayoutTests
    {
        EntityFactory factory;
        const string Home = "Overworld.7.4.0";
        static readonly (int x, int y)[] Steps = { (1,0), (-1,0), (0,1), (0,-1) };

        [OneTimeSetUp]
        public void Load() => factory = GrovelandsCompositionTests.Factory();

        static List<Cell> Find(Zone z, string name) =>
            z.GetAllEntities().Where(e => e.BlueprintName == name).Select(z.GetEntityCell).ToList();

        static int Range(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        static HashSet<(int,int)> Flood(Zone z, int x, int y, Func<int,int,bool> allowed)
        {
            var queue = new List<(int x, int y)>();
            var seen = new HashSet<(int,int)>();
            if (allowed(x,y)) { queue.Add((x,y)); seen.Add((x,y)); }
            for (int i = 0; i < queue.Count; ++i)
            {
                var p = queue[i];
                foreach (var d in Steps)
                {
                    int u = p.x + d.x, v = p.y + d.y;
                    if (z.InBounds(u,v) && allowed(u,v) && seen.Add((u,v))) queue.Add((u,v));
                }
            }
            return seen;
        }

        static void Check(Zone z, GrovelandsCompositionPlan plan)
        {
            string label = z.ZoneID + " seed " + plan.Seed;
            var bodies = Find(z,"FruitingBody");
            var cells = new HashSet<(int,int)>(bodies.Select(c => (c.X,c.Y)));
            Assert.False(bodies.Any(c => plan.IsApproach(c.X,c.Y)), label);
            var bends = new List<int>();
            while (cells.Count > 0)
            {
                var (x,y) = cells.First();
                var clump = Flood(z, x, y, (u,v) => cells.Contains((u,v)));
                if (clump.Count >= 5 && clump.Any(p => p.Item1 != x) && clump.Any(p => p.Item2 != y))
                    bends.Add(clump.Count);
                cells.ExceptWith(clump);
            }
            Assert.GreaterOrEqual(bends.Count, 4, label + " separated corners");
            Assert.GreaterOrEqual(bends.Max(), 10, label + " broad return");
            Assert.Greater(bends.Max(), bends.Min(), label + " different sizes");
            var reach = Flood(z, 0, plan.WestY, (x,y) => !z.GetCell(x,y).BlocksMovement() &&
                !z.GetCell(x,y).Objects.Any(e => e.HasPart<TileStateSourcePart>()));
            Assert.True(reach.Contains((plan.NorthX,0)) && reach.Contains((plan.SouthX,Zone.Height-1)) &&
                reach.Contains((Zone.Width-1,plan.EastY)), label + " unobstructed crossing");
            var upper = z.UpperLayout==null ? null : GroveRoutes.Dry(z,z.GetCell(0,plan.WestY),false);
            foreach (var log in Find(z,"HollowLog"))
            {
                Assert.False(plan.IsApproach(log.X,log.Y), label + " log on path");
                Assert.LessOrEqual(bodies.Min(c => Range(c,log)), 4, label + " log by cover");
                if (log.Level==WalkLevel.Upper)
                    Assert.True(Steps.Any(d => upper.Contains(z.GetCell(log.X+d.x,log.Y+d.y,log.Level))), label + " upper log access");
                else
                    Assert.True(Steps.Any(d => reach.Contains((log.X+d.x,log.Y+d.y))), label + " log access");
            }
            var hulks = Find(z,"Mosshulk");
            foreach (var h in hulks)
            {
                Assert.False(plan.IsApproach(h.X,h.Y), label + " hulk in the path");
                Assert.LessOrEqual(bodies.Min(c => Range(c,h)), 5, label + " hulk by stand");
                Assert.False(hulks.Any(n => n != h && Range(h,n)<10), label + " piled up hulks");
            }
        }

        [TestCase(65)] [TestCase(0)] [TestCase(-123)] [TestCase(64)] [TestCase(9015)]
        public void ShelvesAreBentAndTraversable(int seed)
        {
            var zone = new Zone(Home);
            var builder = new GrovelandsCompositionBuilder(seed);
            var rng = new Random(6);
            Assert.True(builder.BuildZone(zone,factory,rng));
            Assert.True(new GrovelandsFormationBuilder { Composition = builder }.BuildZone(zone,factory,rng));
            Check(zone,builder.Plan);
        }

        [TestCase(65)] [TestCase(64)] [TestCase(17)] [TestCase(-123)]
        public void SceneryPassesRespectTheWall(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(factory,seed,true);
            int count = 0, logs = 0, hulks = 0;
            for (int wx=0; wx<WorldMap.Width; wx++)
            for (int wy=0; wy<WorldMap.Height; wy++)
            {
                string id = WorldMap.ToZoneID(wx,wy);
                if (!GrovelandsCompositionPlan.IsWildernessZone(id) || manager.WorldMap.GetPOI(wx,wy)!=null ||
                    FormationSelector.For(BiomeType.Grovelands,id)!=Formation.FruitingWall) continue;
                var z = manager.GetZone(id);
                Check(z,GrovelandsCompositionPlan.Create(id,manager.WorldSeed));
                logs += Find(z,"HollowLog").Count;
                hulks += Find(z,"Mosshulk").Count;
                count++;
            }
            Assert.Positive(count);
            Assert.Positive(logs);
            // The regional table can roll other inhabitants instead.
            TestContext.WriteLine($"Finished walls {count}, logs {logs}, hulks {hulks}");
        }

        [Test]
        public void NeighbourAlternatesADeepReturnWithAnOpenStair()
        {
            int EndRise(string id)
            {
                var z = new Zone(id);
                var builder = new GrovelandsCompositionBuilder(65);
                var rng = new Random(6);
                Assert.True(builder.BuildZone(z,factory,rng));
                Assert.True(new GrovelandsFormationBuilder { Composition=builder }.BuildZone(z,factory,rng));
                var cells = new HashSet<(int,int)>(Find(z,"FruitingBody").Select(c => (c.X,c.Y)));
                while (cells.Count>0)
                {
                    var (x,y) = cells.First();
                    var clump = Flood(z,x,y,(u,v) => cells.Contains((u,v)));
                    if (clump.Count>10)
                    {
                        var ends = clump.Where(p => Steps.Count(d =>
                            clump.Contains((p.Item1+d.x,p.Item2+d.y))) == 1).ToArray();
                        Assert.AreEqual(2,ends.Length);
                        return Math.Abs(ends[0].Item2-ends[1].Item2);
                    }
                    cells.ExceptWith(clump);
                }
                Assert.Fail("Missing long stand at " + id);
                return -1;
            }
            Assert.LessOrEqual(EndRise(Home), 2);
            // Seed 65. The old 7,5 return is now Earfold in new games.
            // The western pair still alternates an open and a deep stand.
            Assert.LessOrEqual(EndRise("Overworld.0.7.0"), 2);
            Assert.GreaterOrEqual(EndRise("Overworld.0.6.0"), 4);
        }

        [Test]
        public void TwoHulksUseSeparateSheltersWhenBothAreRolled()
        {
            var z = new Zone(Home);
            var builder = new GrovelandsCompositionBuilder(65);
            var rng = new Random(23);
            var population = builder.CreatePopulation(new PopulationTable {
                Name = "WallPair",
                Entries = new List<PopulationEntry> {
                    new PopulationEntry { BlueprintName="Mosshulk", MinCount=2, MaxCount=2 }
                }
            });
            Assert.True(builder.BuildZone(z,factory,rng));
            Assert.True(new GrovelandsFormationBuilder { Composition=builder }.BuildZone(z,factory,rng));
            Assert.True(population.BuildZone(z,factory,rng));
            var hulks = Find(z,"Mosshulk");
            Assert.AreEqual(2,hulks.Count);
            Assert.GreaterOrEqual(Range(hulks[0],hulks[1]),10);
            Check(z,builder.Plan);
        }
    }
}

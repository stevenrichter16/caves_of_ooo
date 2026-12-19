using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class SpringGroveLayoutTests
    {
        EntityFactory factory;
        [OneTimeSetUp] public void Load() => factory = GrovelandsCompositionTests.Factory();

        static IEnumerable<Cell> Find(Zone z, string name) =>
            z.GetAllEntities().Where(e => e.BlueprintName == name).Select(z.GetEntityCell);

        static readonly (int x,int y)[] Steps = { (0,1), (0,-1), (-1,0), (1,0) };

        static void Check(Zone z, GrovelandsCompositionPlan p)
        {
            string key = z.ZoneID + " seed " + p.Seed;
            int x = p.FocalX, y = p.FocalY;
            var seen = new HashSet<(int,int)>();
            var queue = new Queue<(int,int)>();
            queue.Enqueue((0,p.WestY));
            while (queue.Count > 0)
            {
                var (u,v) = queue.Dequeue();
                if (!z.InBounds(u,v) || !seen.Add((u,v))) continue;
                var cell = z.GetCell(u,v);
                if (cell.BlocksMovement() || cell.Objects.Any(e => e.HasPart<TileStateSourcePart>()) ||
                    z.TileState.HasCoating(u,v,"water")) { seen.Remove((u,v)); continue; }
                foreach (var d in Steps) queue.Enqueue((u+d.x,v+d.y));
            }
            Assert.True(seen.Contains((79,p.EastY)) && seen.Contains((p.NorthX,0)) &&
                seen.Contains((p.SouthX,24)), key+" dry exits");
            var seep = Find(z,"GroveSeep").Single();
            Assert.AreEqual((x,y),(seep.X,seep.Y),key);
            Assert.True(z.TileState.HasCoating(x,y,"water"));
            Assert.That(Steps.All(d => seen.Contains((x+d.x,y+d.y))),key+" water from every side");
            var sign = Find(z,"GroveSign").Single();
            Assert.Greater(sign.X,x+5,key);
            Assert.True(Steps.Any(d=>p.IsApproach(sign.X+d.x,sign.Y+d.y) &&
                seen.Contains((sign.X+d.x,sign.Y+d.y))),key+" sign beside the path");
            var reds = Find(z,"GroveRedGrowth").ToList();
            Assert.That(reds.Count, Is.InRange(2,4),key);
            Assert.True(reds.All(c=>c.X<x-5 && !p.IsApproach(c.X,c.Y)),key+" harvest across from entrance");
            Assert.LessOrEqual(reds.Max(c=>c.X)-reds.Min(c=>c.X)+reds.Max(c=>c.Y)-reds.Min(c=>c.Y),6,key);
            var both=GroveRoutes.Dry(z,z.GetCell(0,p.WestY),false);
            foreach(var c in reds.Concat(Find(z,"ChoirTendril")))
                Assert.True(Steps.Any(d=>c.Level==WalkLevel.Ground ? seen.Contains((c.X+d.x,c.Y+d.y))
                    : both.Contains(z.GetCell(c.X+d.x,c.Y+d.y,c.Level))),key+" access at "+c.X+","+c.Y);
            foreach(var c in Find(z,"ChoirTendril"))
                Assert.True(Math.Abs(c.X-x)<=8 && Math.Abs(c.Y-y)<=5 && !p.IsApproach(c.X,c.Y),key+" speaker");
            foreach (var c in Find(z,"Bedroll").Concat(Find(z,"HollowLog")))
                Assert.True(Math.Abs(c.X-x)>p.RadiusX || Math.Abs(c.Y-y)>p.RadiusY,key+" separate resting place");
        }

        [TestCase(65)] [TestCase(17)] [TestCase(-124)] [TestCase(90)]
        public void NaturalGrovesKeepSpringAndGateOpenAfterAllPasses(int seed)
        {
            var m = OverworldZoneManager.CreateDetached(factory,seed,true);
            int count=0, speakers=0, camps=0;
            for (int wx=0; wx<WorldMap.Width; wx++)
            for (int wy=0; wy<WorldMap.Height; wy++)
            {
                string id = WorldMap.ToZoneID(wx,wy);
                if (!GrovelandsCompositionPlan.IsWildernessZone(id) || m.WorldMap.GetPOI(wx,wy)!=null ||
                    FormationSelector.For(BiomeType.Grovelands,id)!=Formation.Grove) continue;
                var z=m.GetZone(id);
                Check(z,GrovelandsCompositionPlan.Create(id,m.WorldSeed));
                speakers+=Find(z,"ChoirTendril").Count();
                camps+=Find(z,"Bedroll").Count();
                count++;
            }
            Assert.Positive(count);
            TestContext.WriteLine($"Finished springs {count}, speakers {speakers}, camps {camps}");
        }

        [TestCase("Overworld.6.5.0",false)]
        [TestCase("Overworld.6.4.0",true)]
        public void ALongAislePlaysDifferentlyFromTwoBrokenArcs(string id,bool aisle)
        {
            var z=new Zone(id);
            var t=new GrovelandsCompositionBuilder(65);
            var rng=new Random(7);
            Assert.True(t.BuildZone(z,factory,rng));
            Assert.True(new GrovelandsFormationBuilder{Composition=t}.BuildZone(z,factory,rng));
            var p=t.Plan;
            var posts=Find(z,"MycelialColumn").Where(c=>Math.Abs(c.X-p.FocalX)<=p.RadiusX+2).ToArray();
            Assert.GreaterOrEqual(posts.Length,14);
            Assert.True(posts.All(c=>!p.IsApproach(c.X,c.Y)));
            Assert.AreEqual(aisle,posts.Where(c=>c.Y<p.FocalY).GroupBy(c=>c.Y).Max(g=>g.Count())>=7);
            Assert.IsEmpty(Find(z,"ChoirTendril"),"A seat alone must never create a resident");
            var table = new PopulationTable { Name="visitors",Entries = new List<PopulationEntry> {
                new PopulationEntry { BlueprintName="ChoirTendril",MinCount=2,MaxCount=2 }
            }};
            Assert.True(t.CreatePopulation(table).BuildZone(z,factory,rng));
            var resident=Find(z,"ChoirTendril").ToList();
            Assert.AreEqual(2,resident.Count);
            Assert.Greater(Math.Max(Math.Abs(resident[0].X-resident[1].X),
                Math.Abs(resident[0].Y-resident[1].Y)),1,"The second resident should have a separate approach");
            Check(z,p);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class TendrilFenLayoutTests
    {
        const string Home="Overworld.7.3.0";
        EntityFactory factory;
        [OneTimeSetUp] public void Load() => factory=GrovelandsCompositionTests.Factory();

        static readonly (int x,int y)[] Steps={(1,0),(-1,0),(0,1),(0,-1)};
        static bool Water(Zone z,int x,int y) => z.TileState.HasCoating(x,y,"water");
        static IEnumerable<Cell> Find(Zone z,string name) =>
            z.GetAllEntities().Where(e=>e.BlueprintName==name).Select(z.GetEntityCell);

        static HashSet<(int,int)> Flood(int x,int y,Func<int,int,bool> accepts)
        {
            var seen=new HashSet<(int,int)>();
            var q=new Queue<(int,int)>();
            if (accepts(x,y)) { q.Enqueue((x,y)); seen.Add((x,y)); }
            while (q.Count>0)
            {
                var (a,b)=q.Dequeue();
                foreach(var d in Steps)
                {
                    int u=a+d.x,v=b+d.y;
                    if ((uint)u<Zone.Width && (uint)v<Zone.Height && !seen.Contains((u,v)) && accepts(u,v))
                    { seen.Add((u,v)); q.Enqueue((u,v)); }
                }
            }
            return seen;
        }

        static void Check(Zone z,GrovelandsCompositionPlan plan)
        {
            string label=z.ZoneID+" seed "+plan.Seed;
            var wet=new HashSet<(int,int)>();
            for(int x=0;x<Zone.Width;x++)for(int y=0;y<Zone.Height;y++)
                if (Water(z,x,y)) wet.Add((x,y));
            // Keep the observed pool cells to check the live habitat, even
            // if a later builder has changed the original plan.
            var water = wet.ToArray();
            int basins=0;
            while(wet.Count>0)
            {
                var (x,y)=wet.First();
                var pool=Flood(x,y,(u,v)=>wet.Contains((u,v)));
                if(pool.Count>=32) basins++;
                wet.ExceptWith(pool);
            }
            Assert.GreaterOrEqual(basins,3,label+" distinct basins");
            bool Dry(int x,int y) => !Water(z,x,y) && !z.GetCell(x,y).BlocksMovement()
                && !z.GetCell(x,y).Objects.Any(e=>e.HasPart<TileStateSourcePart>());
            var land=Flood(0,plan.WestY,Dry);
            foreach(var point in new[]{(plan.NorthX,0),(plan.SouthX,Zone.Height-1),(Zone.Width-1,plan.EastY)})
                Assert.True(land.Contains(point),label+" dry bypass "+point);
            var speakers=Find(z,"ChoirTendril").ToList();
            // The formation seats one to three in water. Tier tables
            // can roll another local, previously anywhere on the map.
            Assert.That(speakers.Count(c=>Water(z,c.X,c.Y)),Is.InRange(1,3),label+" rooted speakers");
            foreach(var speaker in speakers)
            {
                if(speaker.Level==WalkLevel.Upper)
                {
                    Assert.True(z.HasMossreach);
                    Assert.True(water.Any(p=>Math.Abs(p.Item1-speaker.X)+Math.Abs(p.Item2-speaker.Y)==1),label);
                    Assert.True(Steps.Any(d=>z.GetCell(speaker.X+d.x,speaker.Y+d.y,WalkLevel.Upper)
                        is Cell bank && !bank.BlocksMovement()),label+" upper speaking bank");
                    continue;
                }
                if(!Water(z,speaker.X,speaker.Y))
                    Assert.True(water.Any(p=>Math.Abs(p.Item1-speaker.X)+Math.Abs(p.Item2-speaker.Y)<=2),
                        label+" visitor on dry bank at "+speaker.X+","+speaker.Y);
                Assert.True(Steps.Any(d=>land.Contains((speaker.X+d.x,speaker.Y+d.y))),
                    label+" dry speaking bank at "+speaker.X+","+speaker.Y);
            }

            var fungi=new HashSet<(int,int)>(Find(z,"FruitingBody").Select(c=>(c.X,c.Y)));
            int bends=0;
            while(fungi.Count>0)
            {
                var (x,y)=fungi.First();
                var stand=Flood(x,y,(u,v)=>fungi.Contains((u,v)));
                if(stand.Count>=5 && stand.Any(p=>p.Item1!=x) && stand.Any(p=>p.Item2!=y)) bends++;
                fungi.ExceptWith(stand);
            }
            Assert.GreaterOrEqual(bends,3,label+" separate bent shelves");
        }

        [TestCase(65)] [TestCase(17)] [TestCase(0)] [TestCase(-123)] [TestCase(729490642)]
        public void BanksRemainReachableAroundShelves(int seed)
        {
            var z=new Zone(Home);
            var builder=new GrovelandsCompositionBuilder(seed);
            Assert.True(builder.BuildZone(z,factory,new Random(seed)));
            Assert.True(new GrovelandsFormationBuilder{Composition=builder}.BuildZone(z,factory,new Random(seed)));
            Check(z,builder.Plan);
        }

        // ZoneManager uses the current clock for seed zero. Cover zero on
        // the direct builder above and use reproducible worlds here.
        [TestCase(65)] [TestCase(64)] [TestCase(17)] [TestCase(-123)]
        [TestCase(1)] [TestCase(729490642)]
        public void TravelAndLandingSurviveTheEntireSurfacePipeline(int seed)
        {
            var manager=OverworldZoneManager.CreateDetached(factory,seed,true);
            int tested=0;
            for(int wx=0;wx<WorldMap.Width;wx++)
            for(int wy=0;wy<WorldMap.Height;wy++)
            {
                string id=WorldMap.ToZoneID(wx,wy);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || manager.WorldMap.GetPOI(wx,wy)!=null ||
                    FormationSelector.For(BiomeType.Grovelands,id)!=Formation.TendrilFen)continue;
                var z=manager.GetZone(id);
                var plan=GrovelandsCompositionPlan.Create(id,manager.WorldSeed);
                Check(z,plan);
                foreach(var name in new[]{"SteamVent","BrinePool","HollowLog","WovenBasket","GroveRedGrowth","StairsDown"})
                    foreach(var c in Find(z,name))
                        Assert.False(Water(z,c.X,c.Y),id+" "+name+" in basin at "+c.X+","+c.Y);
                tested++;
            }
            TestContext.WriteLine("Finished wilderness fens sampled: "+tested);
            Assert.Positive(tested);
        }

        [Test] public void CrossroadsInTheFinishedFen()
        {
            var manager=OverworldZoneManager.CreateDetached(factory,65,true);
            var z=manager.GetZone(Home);
            Check(z,GrovelandsCompositionPlan.Create(Home,65));
            var harvest=Find(z,"GroveRedGrowth").ToList();
            var baskets=Find(z,"WovenBasket").ToList();
            Assert.True(baskets.Any(c=>harvest.Any(h=>Math.Abs(c.X-h.X)+Math.Abs(c.Y-h.Y)<=4)));
            Assert.True(baskets.All(c=>!Water(z,c.X,c.Y)));
            var vents=Find(z,"SteamVent").ToList();
            Assert.True(vents.Any(v=>v.Y>13 && v.X>20 && v.X<55 &&
                vents.Any(n=>Math.Abs(n.X-v.X)+Math.Abs(n.Y-v.Y)==1)),
                "A vent beside the southern pool should have a neighbour when there is room.");
        }
    }
}

using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class PollenTests : FiftyWorldFixture
    {
        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Upper(Zone z)=>z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        static void Routes(Zone z,SpreadCompositionPlan p)
        {
            var start=z.GetCell(40,12);
            var below=Dry(z,start,true);
            var both=Dry(z,start,false);
            foreach(var edge in new[]{(0,p.WestY),(79,p.EastY),(p.NorthX,0),(p.SouthX,24)})
                Assert.True(below.Contains(z.GetCell(edge.Item1,edge.Item2)),z.ZoneID);
            foreach(var cave in z.GetReadOnlyEntities().Where(o=>o.HasPart<StairsDownPart>()))
                Assert.True(below.Contains(z.GetEntityCell(cave)));
            foreach(var c in Upper(z))
                if(!c.BlocksMovement()) Assert.True(both.Contains(c),$"No return at {c.X},{c.Y} in {z.ZoneID}");
            Assert.GreaterOrEqual(Feet(z).Length,2);
            foreach(var foot in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(foot.X,foot.Y,out var a));
                var approach=Zone.StairApproach((foot.X,foot.Y),a.x,a.y,z.Pollen==Zone.PollenSite.Grain);
                Assert.True(below.Contains(foot) && below.Contains(z.GetCell(approach.x,approach.y)));
                Assert.True(both.Contains(z.GetCell(a.x,a.y,High)));
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void FreshLocationsRespectEarlierRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int considered=0,earlier=0,added=0;
            foreach(var e in w.Exploration.Entries)
            {
                if(!e.PlacementEligible || !Zone.PollenEligible(e))continue;
                considered++;
                var z=w.GetZone(e.ZoneID);
                if(z.Pollen==Zone.PollenSite.None)
                {
                    if(z.UpperLayout!=null)earlier++;
                    continue;
                }
                added++;
                Routes(z,SpreadCompositionPlan.Create(e.ZoneID,seed,FormationSelector.For(BiomeType.Spread,e.ZoneID),e.Topology));
                TestContext.WriteLine($"Route {seed} {z.ZoneID} {z.Pollen} {Upper(z).Length} high {Feet(z).Length} stairs");
            }
            TestContext.WriteLine($"Route {seed} of {considered} candidates {earlier} prior, {added} new");
        }

        [TestCase(8,"Forage","BerryBush","AlchemyShelf")]
        [TestCase(9,"Trapper","StrongBox","Hatchet")]
        [TestCase(10,"Grain","SpreadWaysideCook","RipeCropRow")]
        [TestCase(11,"Apiary","Beehive","WickrushCandle")]
        public void BothWaysWithAnOccupiedFlightAndAfterContinue(int x,string kind,string native,string supply)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            string id=WorldMap.ToZoneID(x,4);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            var p=SpreadCompositionPlan.Create(id,65,FormationSelector.For(BiomeType.Spread,id),w.Exploration.Find(id).Topology);
            Assert.AreEqual(kind,z.Pollen.ToString());
            var top=Upper(z).SelectMany(c=>c.Objects).ToList();
            TestContext.WriteLine($"Route {x} {kind} {Upper(z).Length} cells, feet {string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}"))}");
            Assert.True(z.GetReadOnlyEntities().Any(o=>o.BlueprintName==native && z.GetEntityCell(o).Level==WalkLevel.Ground));
            Assert.True(top.Any(o=>o.BlueprintName==supply));
            using(var art=new ArchwayArt(z))
                foreach(var o in top.Where(o=>o.BlueprintName==supply))
                    Assert.NotNull(art.Item(o),supply);
            Routes(z,p);
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                var head=z.GetCell(a.x,a.y,High);
                int dx=a.x-f.X,dy=a.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(head,z.GetEntityCell(hero));
                Assert.False(z.RemoveEntity(z.GetCell(a.x,a.y).Objects[0]));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,head,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(hero));
                Assert.True(z.RemoveEntity(hero));
                var approach=Zone.StairApproach((f.X,f.Y),a.x,a.y,z.Pollen==Zone.PollenSite.Grain);
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),approach.x,approach.y));
            }
            if(x==8)
            {
                var shelf=top.Single(o=>o.BlueprintName=="AlchemyShelf").GetPart<ContainerPart>();
                Assert.True(shelf.RemoveItem(shelf.Contents.Single(o=>o.BlueprintName=="Antidote")));
            }
            if(x==9)
            {
                Assert.AreEqual(2,top.Count(o=>o.HasPart<DoorPart>()));
                Assert.True(z.AddEntity(hero,67,18,High));
                var door=z.GetCell(67,19,High).Objects.Single(o=>o.HasPart<DoorPart>()).GetPart<DoorPart>();
                Assert.True(door.TrySetOpen(hero,z,false));
                Assert.True(z.RemoveEntity(hero));
                Routes(z,p);
                DestructionSystem.Destroy(z.GetCell(65,15,High).Objects.Single(o=>o.BlueprintName=="StoneWall"),null,z,"test");
            }
            if(x==10)
            {
                Assert.True(z.GetCell(18,18).Objects.Any(o=>o.BlueprintName=="Hedge"));
                Assert.False(z.GetCell(18,18).IsFoundation);
                Assert.NotNull(z.GetCell(18,18,High));
                // The short route from beside the oven to the cook's side
                // can be walked without detouring to the south lane.
                Assert.Null(z.GetCell(17,17,High),"Leave the front of the oven visible");
                Assert.Null(z.GetCell(21,19,High),"Keep crops clear of the east stair");
                Assert.True(z.AddEntity(hero,16,17));
                foreach(var step in new[]{(0,1),(1,0),(1,0),(1,0),(1,0),(1,0)})
                    Assert.True(MovementSystem.TryMove(hero,z,step.Item1,step.Item2));
                Assert.AreSame(z.GetCell(21,18),z.GetEntityCell(hero));
                Assert.True(z.RemoveEntity(hero));
            }
            var foot=Feet(z).First();
            Assert.True(z.UpperLayout.TryStair(foot.X,foot.Y,out var t));
            Assert.True(z.AddEntity(hero,t.x,t.y,High));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("pollen","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.AreEqual(z.Pollen,back.Pollen);
            Assert.AreSame(back.GetCell(t.x,t.y,High),back.GetEntityCell(state.Player));
            Assert.True(back.RemoveEntity(state.Player));
            if(x==8)Assert.AreEqual(0,Upper(back).SelectMany(c=>c.Objects)
                .Single(o=>o.BlueprintName=="AlchemyShelf").GetPart<ContainerPart>().Contents.Count);
            if(x==10)Assert.False(back.AddEntity(scope.Factory.CreateEntity("StoneWall"),16,17));
            if(x==9)
            {
                Assert.True(back.HasTrapperLoft && back.GetCell(67,19,High).BlocksMovement());
                Assert.False(back.GetCell(65,15,High).BlocksMovement());
            }
            Routes(back,p);
            foreach(var f in Feet(back))Assert.False(back.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X,f.Y));
        }
    }
}

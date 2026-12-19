using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Core.WalkLevel;

namespace CavesOfOoo.Tests
{
    public sealed class UpperLevelLayoutTests
    {
        // The center of the player's fourth reference. Ground traffic heads
        // north under a bridge joining two solid courtyards, each with stairs.
        [Test]
        public void WalkAcrossAnArchAndReturnBeneathIt()
        {
            var map=new UpperLevelLayout();
            for (int x=7;x<=13;x++)
                Assert.True(map.TryAddSurface(x,10,x==7 || x==13 ? UpperSupport.Solid : UpperSupport.Span));
            Assert.True(map.TryAddStair(7,11,7,10));
            Assert.True(map.TryAddStair(13,11,13,10));
            var foot=(7,11,Ground);
            Assert.True(map.TryStep(foot,0,-1,out var actor));
            Assert.AreEqual((7,10,Upper),actor);
            for (int i=0;i<6;i++)
            {
                Assert.True(map.TryStep(actor,1,0,out var next));
                actor=next;
                if (actor.x==10) Assert.AreEqual((10,10,Upper),actor);
            }
            Assert.False(map.TryStep(actor,1,0,out _),"No walking off the edge");
            Assert.True(map.TryStep(actor,0,1,out var down));
            Assert.AreEqual((13,11,Ground),down);
            foreach (var step in new[]{(-1,0),(-1,0),(-1,0),(0,-1),(0,-1)})
            {
                Assert.True(map.TryStep(down,step.Item1,step.Item2,out var next));
                Assert.AreEqual(Ground,next.level);
                down=next;
            }
            Assert.AreEqual((10,9,Ground),down);
            Assert.False(map.TryStep((8,10,Ground),-1,0,out _),"Solid court");
            Assert.False(map.TryStep((7,9,Ground),0,1,out _),"No stair on this side");
        }

        [Test]
        public void AStairCannotStealAnUnderpassOrLeaveConflictingEndpoints()
        {
            var map=new UpperLevelLayout();
            Assert.True(map.TryAddSurface(21,6,UpperSupport.Span));
            Assert.True(map.TryAddSurface(20,6,UpperSupport.Solid));
            Assert.False(map.TryAddSurface(20,6,UpperSupport.Span));
            Assert.False(map.TryAddStair(21,5,21,6));
            Assert.False(map.TryAddStair(21,6,20,6));
            Assert.False(map.TryAddStair(19,5,20,6));
            Assert.False(map.TryAddStair(18,6,20,6));
            Assert.True(map.TryAddStair(19,6,20,6));
            Assert.False(map.TryAddStair(20,7,20,6));
            Assert.False(map.TryAddSurface(19,6,UpperSupport.Solid));
            Assert.True(map.TryStep((19,6,Ground),1,0,out var top));
            Assert.True(map.TryStep(top,-1,0,out var bottom));
            Assert.AreEqual((19,6,Ground),bottom);
        }

        [Test]
        public void NoDiagonalShortcutAcrossEmptyAirSolidCornersOrMapEdges()
        {
            var map=new UpperLevelLayout();
            Assert.False(map.TryAddSurface(Zone.Width,0,UpperSupport.Span));
            Assert.False(map.TryAddSurface(0,-1,UpperSupport.Span));
            Assert.False(map.TryStep((0,0,Ground),0,-1,out _));
            Assert.False(map.TryStep((0,0,Ground),0,0,out _));
            Assert.False(map.TryStep((0,0,Ground),0,2,out _));
            Assert.True(map.TryAddSurface(0,0,UpperSupport.Span));
            Assert.True(map.TryAddSurface(1,1,UpperSupport.Span));
            Assert.False(map.TryStep((0,0,Upper),1,1,out _));
            Assert.True(map.TryAddSurface(1,0,UpperSupport.Solid));
            Assert.False(map.TryStep((0,0,Ground),1,1,out _));
            Assert.True(map.TryAddSurface(0,1,UpperSupport.Span));
            Assert.True(map.TryStep((0,0,Upper),1,1,out _));
            Assert.False(map.TryStep((2,1,Upper),-1,0,out _));
        }

        // Use the populated roads' actual east-west paving. Verify a north-
        // south crossing can coexist without replacing or retagging any stone.
        [TestCase("Overworld.8.7.0",430)]
        [TestCase("Overworld.13.5.0",442)]
        public void CrossingLeavesThePopulatedOldRoadInPlace(string id,int count)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=manager.GetZone(id);
            bool Paved(int x,int y)=>zone.GetCell(x,y).Objects.Any(e=>e.BlueprintName=="RoadStone");
            int column=Enumerable.Range(6,68).First(x=>
                Enumerable.Range(x-1,3).All(c=>Paved(c,12) && !zone.GetCell(c,12).BlocksMovement())
                && new[]{6,7,18,19}.All(y=>zone.GetCell(x,y).Objects.Count==1 &&
                    zone.GetCell(x,y).Objects[0].BlueprintName=="Grass"));
            var map=new UpperLevelLayout();
            for (int y=7;y<=18;y++)
                Assert.True(map.TryAddSurface(column,y,y==7 || y==18 ? UpperSupport.Solid : UpperSupport.Span));
            Assert.True(map.TryAddStair(column,6,column,7));
            Assert.True(map.TryAddStair(column,19,column,18));
            var p=(column,6,Ground);
            for (int y=7;y<=19;y++)
            {
                Assert.True(map.TryStep(p,0,1,out var next));
                Assert.AreEqual((column,y,y==19 ? Ground : Upper),next);
                p=next;
            }
            Assert.True(map.TryStep((column-1,12,Ground),1,0,out var road));
            Assert.AreEqual((column,12,Ground),road);
            Assert.True(map.TryStep(road,1,0,out _));
            Assert.AreEqual(count,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="RoadStone"));
            TestContext.WriteLine($"Crossing over ({column},12) in {id}");
        }
    }
}

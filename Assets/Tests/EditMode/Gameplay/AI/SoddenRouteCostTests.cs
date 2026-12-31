using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenRouteCostTests
    {
        [SetUp]
        public void LiveLiquids()
        {
            LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>(
                "Content/Data/LiquidDefinitions").Select(t=>t.text));
        }

        [TearDown]
        public void ClearLiquids() => LiquidRegistry.ResetForTests();

        // Accept-all filters deliberately keep the per-edge evaluation.
        // Match the actual deltas, including equally priced alternatives.
        static FindPath Check(Zone zone,Entity actor,int x,int y,int limit,
            bool safe,WalkLevel level,Entity target=null)
        {
            var start=zone.GetEntityCell(actor);
            var expected=FindPath.Search(zone,start.X,start.Y,x,y,limit,false,actor,target,safe,
                goalLevel:level,canEnterCell:_=>true);
            var actual=FindPath.Search(zone,start.X,start.Y,x,y,limit,false,actor,target,safe,
                goalLevel:level);
            Assert.AreEqual(expected.Usable,actual.Usable);
            CollectionAssert.AreEqual(expected.Steps,actual.Steps);
            return actual;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SoddenRouteCostsFollowBodyWaterAndLimitsOnEverySearch(bool wide)
        {
            using var scope=new DensityLootTestScope();
            var z=new Zone("Overworld.19.2.0");
            var actor=scope.Factory.CreateEntity("Player");
            if(wide) actor.AddPart(new SpatialFootprintPart{CellsRaw="0,0;0,1"});
            Assert.True(z.AddEntity(actor,6,12));
            var target=scope.Factory.CreateEntity("Reedfrog");
            Assert.True(z.AddEntity(target,23,10));
            // Two wet cuts and asymmetric pockets force repeated visits to
            // the same approach. Leave a broad dry detour above and below.
            for(int x=8;x<22;x++)
            for(int y=8;y<=15;y++)
            {
                if(x==11 || x==17 || (x*17+y*11)%7==0)
                    Assert.True(z.AddEntity(scope.Factory.CreateEntity("MirePool"),x,y));
                else if ((x*3+y*7)%17==0)
                    Assert.True(z.AddEntity(scope.Factory.CreateEntity("PeatBank"),x,y));
            }
            Assert.Greater(TerrainNavigationWeight.ForStep(z,11,12,actor),0);
            for(int phase=0;phase<2;phase++)
            {
                foreach(var safe in new[]{false,true})
                foreach(int limit in new[]{11,57,2000})
                {
                    Check(z,actor,24,12,limit,safe,WalkLevel.Ground);
                    var result=Check(z,actor,23,10,limit,safe,WalkLevel.Ground,target);
                    if(limit==2000) Assert.True(result.Usable);
                }
                foreach(var owner in z.GetReadOnlyEntitiesWithPart<LiquidPoolPart>())
                    owner.GetPart<LiquidPoolPart>().Volume=0;
                Assert.AreEqual(0,TerrainNavigationWeight.ForStep(z,11,12,actor));
            }
        }

        [Test]
        public void SoddenRouteCostsSeparateTheStairFromTheWetLaneBeneath()
        {
            using var scope=new DensityLootTestScope();
            var z=new Zone("Overworld.18.2.0");
            var layout=new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(10,10,UpperSupport.Solid));
            for(int x=11;x<=18;x++) Assert.True(layout.TryAddSurface(x,10,UpperSupport.Span));
            Assert.True(layout.TryAddStair(10,11,10,10));
            Assert.True(z.TryInstallUpperLevel(layout));
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,13,14));
            for(int x=11;x<=18;x++) Assert.True(z.AddEntity(scope.Factory.CreateEntity("MirePool"),x,10));
            for(int k=0;k<2;k++)
            {
                Assert.True(Check(z,actor,17,10,2000,true,WalkLevel.Upper).Usable);
                Assert.False(Check(z,actor,17,10,2000,true,WalkLevel.Ground).Usable);
                Assert.True(Check(z,actor,17,10,2000,false,WalkLevel.Ground).Usable);
            }
        }

        [Test]
        public void InstalledCausewayKeepsEveryLegalAndRejectedEdge()
        {
            // Compare the frozen representation with the same mutable
            // dictionary, including an isolated corner, gaps and map edges.
            UpperLevelLayout Plan()
            {
                var layout=new UpperLevelLayout();
                Assert.True(layout.TryAddSurface(0,0,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(0,1,0,0));
                Assert.True(layout.TryAddSurface(47,8,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(46,8,47,8));
                Assert.True(layout.TryAddSurface(65,8,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(66,8,65,8));
                for(int x=48;x<65;x++) Assert.True(layout.TryAddSurface(x,8,UpperSupport.Span));
                Assert.True(layout.TryAddSurface(52,9,UpperSupport.Span));
                Assert.True(layout.TryAddSurface(53,10,UpperSupport.Span));
                Assert.True(layout.TryAddSurface(79,24,UpperSupport.Span));
                return layout;
            }
            var plan=Plan();
            var built=Plan();
            Assert.True(new Zone("Overworld.18.2.0").TryInstallUpperLevel(built));
            int checks=0;
            for(int x=-1;x<=Zone.Width;x++)
            for(int y=-1;y<=Zone.Height;y++)
            foreach(var level in new[]{WalkLevel.Ground,WalkLevel.Upper,(WalkLevel)2})
            {
                if(plan.Exists(x,y,level)!=built.Exists(x,y,level)) Assert.Fail($"Missing floor {x},{y} {level}");
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++)
                {
                    var expected=plan.TryStep((x,y,level),dx,dy,out var a);
                    var actual=built.TryStep((x,y,level),dx,dy,out var b);
                    if (expected!=actual || a!=b) Assert.Fail($"Different step {x},{y} {level} by {dx},{dy}");
                    checks++;
                }
            }
            Assert.AreEqual((Zone.Width+2)*(Zone.Height+2)*3*9,checks);
        }

        [Test]
        public void PursuitRefreshesBothBodiesAndFindsTheActualTarget()
        {
            using var scope=new DensityLootTestScope();
            var z=new Zone("Overworld.18.2.0");
            var layout=new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(10,10,UpperSupport.Solid));
            Assert.True(layout.TryAddStair(10,11,10,10));
            for(int x=11;x<=18;x++) Assert.True(layout.TryAddSurface(x,10,UpperSupport.Span));
            Assert.True(z.TryInstallUpperLevel(layout));
            var actor=scope.Factory.CreateEntity("Reedfrog");
            var target=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,23,12));
            for(int x=11;x<=18;x++) Assert.True(z.AddEntity(scope.Factory.CreateEntity("MirePool"),x,10));
            foreach(var floor in new[]{WalkLevel.Upper,WalkLevel.Ground})
            {
                Assert.True(z.AddEntity(target,17,10,floor));
                // A remembered location off the upper layout still fails
                // the ordinary geometric preflight on both paths.
                if (floor==WalkLevel.Upper)
                    Assert.False(Check(z,actor,20,9,2000,false,floor,target).Usable);
                foreach(int limit in new[]{5,30,100,2000})
                {
                    // Coordinate guesses deliberately disagree with the current target.
                    var path=Check(z,actor,16,10,limit,false,WalkLevel.Ground,target);
                    if(limit==2000) Assert.True(path.Usable);
                }
                z.RemoveEntity(target);
            }
            target.AddPart(new SpatialFootprintPart{CellsRaw="0,0;0,1;1,1"});
            Assert.True(z.AddEntity(target,34,14));
            Assert.True(Check(z,actor,34,14,2000,false,WalkLevel.Ground,target).Usable);
            Assert.True(z.MoveEntity(target,29,21));
            Assert.True(Check(z,actor,34,14,2000,false,WalkLevel.Ground,target).Usable);
        }
    }
}

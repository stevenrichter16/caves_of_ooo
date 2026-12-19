using System.Reflection;
using CavesOfOoo.Rendering;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class FirebreakTests
    {
        static void Routes(Zone z,BeatingCompositionPlan site,bool stocked)
        {
            var id=z.ZoneID;
            var low=SaltShelfTests.Reach(z,z.GetCell(40,12),true);
            foreach(var p in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24),(site.FocalX,site.FocalY)})
                Assert.True(low.Contains(z.GetCell(p.Item1,p.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var all=SaltShelfTests.Reach(z,z.GetCell(40,12),false);
            var unseen=new HashSet<Cell>(z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).Where(c=>c!=null));
            while(unseen.Count>0)
            {
                var top=SaltShelfTests.Reach(z,unseen.First(),true);
                var feet=new List<Cell>();
                Assert.AreEqual(stocked ? 1 : 0,top.Sum(c=>c.Objects.Count(e=>e.BlueprintName=="Bones" &&
                    e.GetPart<HarvestablePart>()?.YieldBlueprint=="Bone")),id);
                foreach(var c in top)
                {
                    Assert.True(unseen.Remove(c) && all.Contains(c),id);
                    Assert.False(c.BlocksMovement() || site.IsApproach(c.X,c.Y),id);
                    var g=z.GetCell(c.X,c.Y);
                    Assert.True(g.IsFoundation && g.BlocksMovement(),id);
                    Assert.AreEqual("Sand",g.Objects.Single().BlueprintName,id);
                    if(!z.UpperLayout.TryStair(c.X,c.Y,out var f)) continue;
                    var foot=z.GetCell(f.x,f.y);
                    Assert.True(low.Contains(foot),id);
                    Assert.True(low.Contains(z.GetCell(2*f.x-c.X,2*f.y-c.Y)),id);
                    Assert.True(top.Contains(z.GetCell(2*c.X-f.x,2*c.Y-f.y,WalkLevel.Upper)),id);
                    Assert.AreSame(foot,z.StepDestination(c,f.x,f.y));
                    Assert.AreSame(c,z.StepDestination(foot,c.X,c.Y));
                    feet.Add(foot);
                }
                Assert.AreEqual(2,feet.Count,id);
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void TraversableAfterPopulationAndHarvest(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,raised=0,pairs=0,caves=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.WindBarrens) continue;
                var z=world.GetZone(id);
                ++total;
                var site=BeatingCompositionPlan.Create(id,seed);
                if(!z.HasFirebreak) { Assert.Null(z.UpperLayout,id);TestContext.WriteLine("Flat "+seed+" "+id);continue; }
                ++raised;
                var ribs=z.GetReadOnlyEntities().Where(e=>z.LevelOf(e)==WalkLevel.Upper && e.BlueprintName=="Bones").ToArray();
                if(ribs.Length==2) ++pairs;
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                if(seed==65) TestContext.WriteLine(id+" feet "+string.Join(" ",z.Cells.Cast<Cell>()
                    .Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).Select(c=>$"{c.X},{c.Y}"))+
                    " bones "+string.Join(" ",ribs.Select(e=>z.GetEntityCell(e)).Select(c=>$"{c.X},{c.Y}")));
                Routes(z,site,true);
                foreach(var e in ribs) Assert.True(z.RemoveEntity(e));
                Assert.AreSame(z,world.GetZone(id));
                Routes(z,site,false);
            }
            TestContext.WriteLine($"Barrens {seed} raised {raised}/{total} pairs {pairs} caves {caves}");
            Assert.Positive(raised);
        }

        const string Twin="Overworld.18.15.0",Hook="Overworld.17.14.0";

        static Cell[] Feet(Zone z) => z.Cells.Cast<Cell>()
            .Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();

        [TestCase(Twin,true)][TestCase(Hook,false)]
        public void StairsAndStoneSurviveContinue(string id,bool harvest)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            var goods=z.GetReadOnlyEntities().Where(e=>z.LevelOf(e)==WalkLevel.Upper && e.BlueprintName=="Bones").ToArray();
            Assert.AreEqual(id==Twin ? 2 : 1,goods.Length);
            var perch=z.GetEntityCell(goods[0]);
            if(harvest) foreach(var item in goods) Assert.True(z.RemoveEntity(item));
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,perch.X,perch.Y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("firebreak","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            var spot=back.GetEntityCell(state.Player);
            Assert.True(back.HasFirebreak);
            Assert.False(back.HasWaystation || back.HasDunePass || back.HasGrainBank);
            Assert.AreEqual((perch.X,perch.Y,WalkLevel.Upper),(spot.X,spot.Y,spot.Level));
            Assert.True(SaltShelfTests.Reach(back,spot,false).Contains(back.GetCell(40,12)));
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                Assert.False(back.RemoveEntity(back.GetCell(t.x,t.y).Objects.Single()));
            }
            Routes(back,BeatingCompositionPlan.Create(id,65),!harvest);
        }

        [TestCase(Twin)][TestCase(Hook)]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.True(z.HasFirebreak);
            foreach(var foot in Feet(z))
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                int dx=t.x-foot.X,dy=t.y-foot.Y;
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,t.x,t.y,WalkLevel.Upper));
                var traveler=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(traveler,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(traveler,z,dx,dy));
                var above=z.GetEntityCell(traveler);
                Assert.AreEqual(WalkLevel.Upper,above.Level);
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.True(SaltShelfTests.Reach(z,above,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(traveler));
                Assert.True(z.RemoveEntity(traveler));
            }
        }

        [Test]
        public void RadiantHeatTravelsAlongTheShelfWithoutLightingTheFootBelow()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Hook);
            var foot=Feet(z).First();
            z.UpperLayout.TryStair(foot.X,foot.Y,out var t);
            int dx=t.x-foot.X,dy=t.y-foot.Y;
            var high=scope.Factory.CreateEntity("DryBrush");
            var low=scope.Factory.CreateEntity("DryBrush");
            var source=scope.Factory.CreateEntity("DryBrush");
            Assert.True(z.AddEntity(low,foot.X,foot.Y));
            Assert.True(z.AddEntity(source,t.x,t.y,WalkLevel.Upper));
            Assert.True(z.AddEntity(high,t.x+dx,t.y+dy,WalkLevel.Upper));
            var cold=low.GetPart<ThermalPart>().Temperature;
            MaterialSimSystem.EmitHeatToAdjacent(source,z,FireDose.Attack*8);
            Assert.True(high.HasEffect<BurningEffect>());
            Assert.AreEqual(cold,low.GetPart<ThermalPart>().Temperature);
            Assert.False(low.HasEffect<BurningEffect>());
        }

        [TestCase(Hook)][TestCase(Twin)]
        public void IgnitingTheLeeLeavesTheLandingAndTheRockOpen(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            var fire=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="DryBrush" &&
                Enumerable.Range(0,8).Any(d=>z.GetCellInDirection(z.GetEntityCell(e).X,z.GetEntityCell(e).Y,d)?.IsFoundation==true));
            var heat=GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules",(object)FireDose.Attack);
            heat.SetParameter("Radiant",(object)false);
            heat.SetParameter("Zone",(object)z);
            fire.FireEventAndRelease(heat);
            Assert.True(fire.HasEffect<BurningEffect>());
            for(int i=0;i<10;i++)
            {
                MaterialSimSystem.TickMaterialEntities(z);
                foreach(var foot in Feet(z)) Assert.False(foot.Objects.Any(e=>e.HasEffect<BurningEffect>()));
            }
            Routes(z,BeatingCompositionPlan.Create(id,65),true);
        }

        [Test]
        public void BurningBrushUsesACachedBodyOnlyWhileVisible()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Twin);
            world.SetActiveZone(z);
            var c=z.GetCell(42,6);
            c.IsVisible=c.Explored=true;
            var fuel=c.Objects.Single(e=>e.BlueprintName=="DryBrush");
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            using var art=new FlatPixelGreyboxCatalog();
            var type=typeof(FlatPixelGreyboxCatalog).Assembly.GetType("CavesOfOoo.Rendering.BeatingRelief",true);
            using var relief=(System.IDisposable)System.Activator.CreateInstance(type,flags,null,new object[]{null},null);
            type.GetMethod("Begin",flags).Invoke(relief,new object[]{z,true});
            Tile Portrait()
            {
                Assert.True(art.TryResolvePresentation(z,c.X,c.Y,out var flat));
                return (Tile)type.GetMethod("Portrait",flags).Invoke(relief,new object[]{z,c.X,c.Y,flat});
            }
            var dry=Portrait();
            Assert.NotNull(dry);
            var heat=GameEvent.New("ApplyHeat");
            heat.SetParameter("Joules",(object)FireDose.Attack);
            heat.SetParameter("Zone",(object)z);
            heat.SetParameter("Radiant",(object)false);
            fuel.FireEventAndRelease(heat);
            Assert.True(fuel.HasEffect<BurningEffect>());
            var flames=Portrait();
            Assert.NotNull(flames);
            Assert.AreNotSame(dry,flames);
            Assert.AreSame(dry.sprite.texture,flames.sprite.texture);
            Assert.AreSame(flames,Portrait());
            DestructionSystem.Damage(fuel,2,null,z);
            var less=Portrait();
            Assert.NotNull(less);
            Assert.AreNotSame(flames,less);
            c.IsVisible=false;
            Assert.AreNotSame(less,Portrait());
            c.IsVisible=true;
            Assert.AreSame(less,Portrait());
            DestructionSystem.Destroy(fuel,null,z,"test");
            Assert.AreNotSame(less,Portrait());
        }
    }
}

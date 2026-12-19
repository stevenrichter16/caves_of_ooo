using static CavesOfOoo.Tests.GroveRoutes;
using CavesOfOoo.Core.Inventory;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class HeartwoodTests : FiftyWorldFixture
    {
        const string West="Overworld.2.2.0", East="Overworld.4.2.0", Fork="Overworld.4.5.0";

        [TestCase(West,Formation.Grainfield)][TestCase(East,Formation.Grainfield)]
        [TestCase(Fork,Formation.ButtressRidge)]
        public void SlopeReliefUsesTheLiveWildernessOnly(string id,Formation kind)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=StumpCompositionPlan.Create(id,65);
            Assert.AreEqual(kind,p.Formation);
            var active=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief")
                .GetMethod("Supports",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.False((bool)active.Invoke(null,new object[]{new Zone(id)}));
            Assert.True((bool)active.Invoke(null,new object[]{z}));
        }

        const WalkLevel High=WalkLevel.Upper;
        const string Vein="TepuiboneVein";

        [TestCase(65)][TestCase(64)][TestCase(1)][TestCase(17)][TestCase(777)]
        [TestCase(1729)][TestCase(729490642)]
        public void RibsPreserveLowRoutesAndSplitRealOreBetweenThreeWorkings(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            foreach(var id in new[]{West,East,Fork})
            {
                var z=world.GetZone(id);
                var p=StumpCompositionPlan.Create(id,seed);
                string context=id+" seed "+seed;
                Assert.NotNull(z.UpperLayout,context);
                var west=z.GetCell(0,p.WestY);
                var low=Dry(z,west,true);
                var all=Dry(z,west,false);
                var toes=Feet(z);
                Assert.AreEqual(4,toes.Length,context);
                foreach(var f in toes) Assert.True(low.Contains(f),context);
                foreach(var (x,y) in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(p.FocalX,p.FocalY)})
                    Assert.True(low.Contains(z.GetCell(x,y)),context);
                var veins=z.GetReadOnlyEntities().Where(e=>e.BlueprintName==Vein).Select(z.GetEntityCell).ToArray();
                Assert.AreEqual(12,veins.Length,context);
                Assert.AreEqual(4,veins.Count(c=>c.Level==WalkLevel.Ground),context);
                foreach(var c in veins)
                    Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),context);
                var cells=new System.Collections.Generic.HashSet<Cell>();
                int caves=0;
                foreach(var c in z.Cells)
                {
                    if(c.Objects.Any(e=>e.HasPart<StairsDownPart>()))
                    {
                        caves++;
                        Assert.True(low.Contains(c),context);
                    }
                    var t=z.GetCell(c.X,c.Y,High);
                    if(t==null)continue;
                    Assert.True(c.IsFoundation && !p.IsApproach(c.X,c.Y),context);
                    if(!veins.Contains(t)) Assert.True(all.Contains(t),context);
                    cells.Add(t);
                }
                TestContext.WriteLine($"Banks {context} tiles {cells.Count} caves {caves}");
                if(seed==65)TestContext.WriteLine("Steps "+id+" "+string.Join(" ",toes.Select(c=>$"{c.X},{c.Y}"))+
                    " ore "+string.Join(" ",veins.Where(c=>c.Level==High).Select(c=>$"{c.X},{c.Y}")));
                int count=0;
                while(cells.Count>0)
                {
                    var queue=new System.Collections.Generic.Queue<Cell>();
                    queue.Enqueue(cells.First()); cells.Remove(queue.Peek());
                    int flights=0,ore=0;
                    while(queue.Count>0)
                    {
                        var c=queue.Dequeue();
                        if(veins.Contains(c))ore++;
                        if(z.UpperLayout.TryStair(c.X,c.Y,out _))flights++;
                        foreach(var d in Steps)
                        {
                            var n=z.GetCell(c.X+d.dx,c.Y+d.dy,High);
                            if(n!=null && cells.Remove(n))queue.Enqueue(n);
                        }
                    }
                    Assert.AreEqual(4,ore,context);
                    Assert.AreEqual(2,flights,context);
                    count++;
                }
                Assert.AreEqual(2,count,context);
            }
        }

        [TestCase(West)][TestCase(Fork)][TestCase(East)]
        public void ObstructedFlightHasAnIndependentReturnAndResistsEdits(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.NotNull(z.UpperLayout);
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("GrainRidge"),f.X,f.Y));
                Assert.False(z.RemoveEntity(z.GetCell(t.x,t.y).Objects[0]));
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(High,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(0,StumpCompositionPlan.Create(id,65).WestY)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
        }

        [TestCase(0,West)][TestCase(30,Fork)]
        public void ContinueInAnOpenSocketKeepsTheLoadAndReturnRoute(int capacity,string site)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(site);
            world.SetActiveZone(z);
            Assert.NotNull(z.UpperLayout);
            var vein=z.GetReadOnlyEntities().First(e=>e.BlueprintName==Vein && z.LevelOf(e)==High);
            var at=z.GetEntityCell(vein);
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,at.Level)).First(c=>c!=null && !c.BlocksMovement());
            var actor=scope.Factory.CreateEntity("Player");
            var pack=actor.GetPart<InventoryPart>();
            pack.MaxWeight=capacity;
            Assert.True(z.AddEntity(actor,near.X,near.Y,near.Level));
            var old=HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory=scope.Factory;
                void Gather(InventoryTransaction tx=null)
                {
                    var action=GameEvent.New("InventoryAction");
                    try
                    {
                        action.SetParameter("Command","Harvest");
                        action.SetParameter("Actor",actor);
                        action.SetParameter("Zone",z);
                        action.SetParameter("Random",new System.Random(65));
                        if(tx!=null) action.SetParameter("InventoryTransaction",tx);
                        vein.FireEvent(action);
                        Assert.True(action.Handled);
                    }
                    finally { action.Release(); }
                }
                var tx=new InventoryTransaction();
                try
                {
                    Gather(tx);
                    Assert.Null(z.GetEntityCell(vein));
                }
                finally { tx.Rollback(); }
                Assert.AreSame(at,z.GetEntityCell(vein));
                Assert.False(pack.Objects.Any(e=>e.BlueprintName=="Tepuibone"));
                Assert.False(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="Tepuibone"));
                Gather();
                Assert.Null(z.GetEntityCell(vein));
                Assert.False(at.BlocksMovement());
                Assert.True(MovementSystem.TryMove(actor,z,at.X-near.X,at.Y-near.Y));
                Assert.AreSame(at,z.GetEntityCell(actor));
                Assert.AreEqual(capacity==0,at.Objects.Any(e=>e.BlueprintName=="Tepuibone"));
                Assert.AreEqual(capacity!=0,pack.Objects.Any(e=>e.BlueprintName=="Tepuibone"));
                Assert.False(z.GetCell(at.X,at.Y).Objects.Any(e=>e.BlueprintName=="Tepuibone"));
                using var stream=new System.IO.MemoryStream();
                GameSessionState.Capture("wood","test",world,null,actor).Save(new SaveWriter(stream));
                stream.Position=0;
                var loaded=GameSessionState.Load(new SaveReader(stream,scope.Factory));
                var back=loaded.ZoneManager.GetZone(site);
                Assert.AreSame(loaded.ZoneManager.ActiveZone,back);
                Assert.False(back.HasGrainBank || back.HasSaltShelf);
                var spot=back.GetEntityCell(loaded.Player);
                Assert.AreEqual((at.X,at.Y,High),(spot.X,spot.Y,spot.Level));
                Assert.AreEqual(capacity==0,spot.Objects.Any(e=>e.BlueprintName=="Tepuibone"));
                Assert.AreEqual(11,back.GetReadOnlyEntities().Count(e=>e.BlueprintName==Vein));
                Assert.True(back.RemoveEntity(loaded.Player));
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("GrainRidge"),spot.X,spot.Y,High));
                Assert.True(Dry(back,spot,false).Contains(back.GetCell(0,StumpCompositionPlan.Create(site,65).WestY)));
            }
            finally { HarvestablePart.Factory=old; }
        }
    }
}

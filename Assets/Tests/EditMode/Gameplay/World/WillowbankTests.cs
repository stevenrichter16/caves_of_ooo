using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using System.Collections.Generic;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class WillowbankTests
    {
        const string Bend="Overworld.8.6.0",Inlets="Overworld.11.6.0";
        const WalkLevel Upper=WalkLevel.Upper;

        [TestCase(Bend,62,5,"StrongBox")][TestCase(Inlets,45,17,"Crate")]
        public void BothBanksHaveTwoRoutesAndKeepTheirGoods(string id,int x,int y,string purpose)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=SpreadCompositionPlan.Create(id,65,Formation.RiverMeadow,world.Exploration.Find(id).Topology);
            Assert.AreEqual(4,Feet(z).Length);
            Check(z,p);
            var chest=z.GetCell(x,y,Upper).Objects.Single(e=>e.BlueprintName==purpose);
            var ids=chest.GetPart<ContainerPart>().Contents.Select(e=>e.ID).ToArray();
            Assert.IsNotEmpty(ids);
            TestContext.WriteLine("Steps "+id+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(WalkLevel.Upper,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }

            world.SetActiveZone(z);
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,x+1,y,Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("willow","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            var saved=loaded.GetCell(x,y,Upper).Objects.Single(e=>e.BlueprintName==purpose);
            Assert.AreEqual(chest.ID,saved.ID);
            CollectionAssert.AreEqual(ids,saved.GetPart<ContainerPart>().Contents.Select(e=>e.ID));
            Assert.AreSame(loaded.GetCell(x+1,y,Upper),loaded.GetEntityCell(state.Player));
            Assert.True(loaded.RemoveEntity(state.Player));
            foreach(var f in Feet(loaded))
            {
                loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects.Single()));
            }
            Check(loaded,p);
            Assert.True(loaded.RemoveEntity(saved));
            Assert.True(Dry(loaded,loaded.GetCell(40,12),false).Contains(loaded.GetCell(x,y,Upper)));
        }

        [Test]
        public void ShrineServesAnInjuredScribeAndAcceptsAnOfferingOnItsFloor()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Inlets);
            world.SetActiveZone(z);
            var top=z.GetCell(60,9,Upper);
            var shrine=top.Objects.Single(e=>e.BlueprintName=="RiverShrine");
            var s=scope.Factory.CreateEntity("Scribe");
            var brain=s.GetPart<BrainPart>();
            brain.CurrentZone=z;
            brain.Rng=new System.Random(42);
            s.GetStat("Hitpoints").BaseValue=1;
            Assert.True(z.AddEntity(s,58,11));
            AIBoredEvent.Check(s);
            var goal=brain.FindGoal<FleeLocationGoal>();
            Assert.NotNull(goal);
            Assert.AreEqual(Upper,goal.SafeLevel);
            for(int i=0;i<10 && !goal.Finished();i++) goal.TakeAction();
            Assert.AreSame(top,z.GetEntityCell(s));
            Assert.True(z.RemoveEntity(s));
            var hero=scope.Factory.CreateEntity("Player");
            TradeSystem.SetDrams(hero,10);
            top.IsVisible=top.Explored=z.GetCell(60,9).IsVisible=z.GetCell(60,9).Explored=true;
            Assert.True(z.AddEntity(hero,60,8));
            Assert.False(InventorySystem.PerformAction(hero,shrine,"DonateAtShrine",z));
            Assert.AreEqual(10,TradeSystem.GetDrams(hero));
            Assert.True(z.RemoveEntity(hero));
            Assert.True(z.AddEntity(hero,59,9,Upper));
            Assert.True(InventorySystem.PerformAction(hero,shrine,"DonateAtShrine",z));
            Assert.AreEqual(5,TradeSystem.GetDrams(hero));
            Assert.True(hero.HasEffect<StoneskinEffect>());
        }

        static void Check(Zone z,SpreadCompositionPlan p)
        {
            Assert.True(z.HasWillowbank);
            var low=Dry(z,z.GetCell(0,p.WestY),true);
            var all=Dry(z,z.GetCell(0,p.WestY),false);
            foreach(var a in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(40,12)})
                Assert.True(low.Contains(z.GetCell(a.Item1,a.Item2)),z.ZoneID);
            foreach(var e in z.GetReadOnlyEntities())
            {
                var at=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(at));
                if(e.BlueprintName is "Tree" or "HollowStump" or "SpreadDrawPoint" || e.GetIntProperty("Spread.ReedPath")!=0)
                {
                    Assert.AreEqual(WalkLevel.Ground,at.Level);
                    Assert.False(at.IsFoundation);
                }
            }
            var todo=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation)
                .Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).ToHashSet();
            int islands=0;
            while(todo.Count>0)
            {
                var seen=new Queue<Cell>();
                var start=todo.First(c=>!c.BlocksMovement());
                todo.Remove(start);
                seen.Enqueue(start);
                int stairs=0;
                bool purpose=false;
                islands++;
                while(seen.Count>0)
                {
                    var c=seen.Dequeue();
                    Assert.AreEqual(WalkLevel.Upper,c.Level);
                    Assert.False(p.IsApproach(c.X,c.Y) || p.IsLawn(c.X,c.Y),z.ZoneID);
                    if(!c.BlocksMovement()) Assert.True(all.Contains(c));
                    else Assert.True(c.Objects.Any(e=>e.BlueprintName is "Crate" or "StrongBox"));
                    purpose|=c.Objects.Any(e=>e.BlueprintName is "Sack" or "BerryBush" or "StrongBox" or "Crate" or "RiverShrine" || e==z.BankPool && z.CanSpill(out _));
                    if(z.UpperLayout.TryStair(c.X,c.Y,out var f))
                    {
                        stairs++;
                        var foot=z.GetCell(f.x,f.y);
                        Assert.True(low.Contains(foot));
                        Assert.True(low.Contains(z.GetCell(f.x*2-c.X,f.y*2-c.Y)));
                        Assert.True(all.Contains(z.GetCell(c.X*2-f.x,c.Y*2-f.y,WalkLevel.Upper)));
                        Assert.AreSame(foot,z.StepDestination(c,f.x,f.y));
                        Assert.AreSame(c,z.StepDestination(foot,c.X,c.Y));
                    }
                    foreach(var d in Steps)
                    {
                        var n=z.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                        if(n!=null && n.Level==WalkLevel.Upper && todo.Remove(n)) seen.Enqueue(n);
                    }
                }
                Assert.AreEqual(2,stairs);
                Assert.True(purpose,z.ZoneID);
            }
            Assert.That(islands,Is.InRange(1,2));
            Assert.AreEqual(islands*2,Feet(z).Length);
        }

        [TestCase(1)][TestCase(17)][TestCase(65)][TestCase(1729)][TestCase(88041)]
        public void EveryRiverBankHasTwoStairsAndKeepsTheOriginalGroundRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,banks=0,pairs=0,caves=0,tiles=0,falls=0;
            foreach(var e in world.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy ||
                    e.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.WateringMargin or SpreadExplorationFamily.HuntThroughCover) ||
                    id==ReferenceGladePlan.ZoneID || id is "Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0" ||
                    FormationSelector.For(BiomeType.Spread,id)!=Formation.RiverMeadow) continue;
                var z=world.GetZone(id);
                if(e.Family==SpreadExplorationFamily.HuntThroughCover)
                {
                    Assert.False(z.HasWillowbank);
                    continue;
                }
                total++;
                if(!z.HasWillowbank) continue;
                banks++;
                if(z.BankPool!=null) { falls++; Assert.True(z.CanSpill(out _)); }
                if(Feet(z).Length==4) pairs++;
                caves+=z.GetReadOnlyEntities().Count(o=>o.HasPart<StairsDownPart>());
                tiles+=z.Cells.Cast<Cell>().Count(c=>c.IsFoundation);
                Check(z,SpreadCompositionPlan.Create(id,seed,Formation.RiverMeadow,e.Topology));
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Banks {seed} raised {banks}/{total} pairs {pairs} caves {caves} cells {tiles} falls {falls}");
            Assert.Positive(banks);
        }
    }

    public sealed class WillowbankFlowTests : FiftyWorldFixture
    {
        const string Bend="Overworld.8.6.0";
        const WalkLevel Upper=WalkLevel.Upper;

        [Test]
        public void FlowIsFiniteAndContinuesAtTheSavedTurnOnlyIntoRealWater()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Bend);
            world.SetActiveZone(z);
            Assert.True(z.CanSpill(out var bed));
            var source=z.BankPool;
            var high=z.GetEntityCell(source);
            var low=z.GetEntityCell(bed);
            Assert.AreEqual(Upper,high.Level);
            Assert.AreSame(z.GetCell(high.X,high.Y+1),low);
            Assert.False(z.TileState.HasCoating(high.X,high.Y,"water"));
            Assert.False(z.AddEntity(scope.Factory.CreateEntity("WaterPuddle"),high.X,high.Y,Upper));
            var pool=source.GetPart<LiquidPoolPart>();
            Assert.AreEqual(6,pool.Volume);
            z.TileState.WriteCoating(low.X,low.Y,"ice",2);
            Assert.False(z.CanSpill(out _));
            z.TileState.RemoveCoating(low.X,low.Y,"ice");
            z.TileState.RemoveCoating(low.X,low.Y,"water");
            z.TileState.WriteCoating(low.X,low.Y,"water",3);
            Assert.False(z.CanSpill(out _));
            z.TileState.WriteCoating(low.X,low.Y,"water",ZoneTileState.Permanent);
            source.GetPart<ThermalPart>().Temperature=-5;
            Assert.False(z.CanSpill(out _));
            source.GetPart<ThermalPart>().Temperature=15;
            for(int i=0;i<23;i++) ZoneTileStateSystem.OnPlayerTurnEnd(z);
            Assert.AreEqual(5,pool.Volume);
            Assert.AreEqual(1,bed.GetPart<LiquidPoolPart>().Volume);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,high.X,high.Y-1,Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("falls","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(Bend);
            Assert.NotNull(loaded.BankPool);
            Assert.AreEqual(source.ID,loaded.BankPool.ID);
            Assert.True(loaded.CanSpill(out var receiver));
            Assert.AreEqual(bed.ID,receiver.ID);
            var remaining=loaded.BankPool.GetPart<LiquidPoolPart>();
            var received=receiver.GetPart<LiquidPoolPart>();
            Assert.AreEqual(5,remaining.Volume);
            ZoneTileStateSystem.OnPlayerTurnEnd(loaded);
            Assert.AreEqual(2,received.Volume);
            for(int i=0;i<60;i++) ZoneTileStateSystem.OnPlayerTurnEnd(loaded);
            Assert.AreEqual(0,remaining.Volume);
            Assert.AreEqual(6,received.Volume);
            Assert.False(loaded.CanSpill(out _));
            Assert.True(loaded.TileState.HasCoating(low.X,low.Y,"water"));
            Assert.False(loaded.TileState.HasCoating(high.X,high.Y,"water"));
            Assert.IsNull(FishPond.PoolAt(loaded,low.X,low.Y));
            Assert.True(loaded.RemoveEntity(state.Player));
            var collector=scope.Factory.CreateEntity("Player");
            Assert.True(loaded.AddEntity(collector,low.X,low.Y));
            var flask=scope.Factory.CreateEntity("LiquidFlask");
            Assert.True(collector.GetPart<InventoryPart>().AddObject(flask));
            var channel=loaded.GetEntityCell(receiver);
            channel.IsVisible=channel.Explored=true;
            var command=InventorySystem.GetActions(collector,flask).Single(a=>a.Name=="FillLiquid").Command;
            Assert.True(InventorySystem.PerformAction(collector,flask,command,loaded));
            Assert.AreEqual(6,flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(0,received.Volume);
            Assert.True(loaded.TileState.HasCoating(low.X,low.Y,"water"));
        }

        [Test]
        public void DrawingAboveCannotBorrowFromBelow()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Bend);
            world.SetActiveZone(z);
            Assert.True(z.CanSpill(out var bed));
            var high=z.GetEntityCell(z.BankPool);
            var low=z.GetEntityCell(bed);
            var player=scope.Factory.CreateEntity("Player");
            var flask=scope.Factory.CreateEntity("LiquidFlask");
            Assert.True(player.GetPart<InventoryPart>().AddObject(flask));
            low.Explored=low.IsVisible=high.Explored=high.IsVisible=true;
            string[] Choices()=>InventorySystem.GetActions(player,flask).Where(a=>a.Name=="FillLiquid").Select(a=>a.Command).ToArray();
            Assert.True(z.AddEntity(player,low.X,low.Y));
            Assert.IsEmpty(Choices());
            var baseCell=z.GetCell(high.X,high.Y);
            baseCell.IsVisible=baseCell.Explored=true;
            Assert.IsNull(ExamineDocumentBuilder.BuildWorld(z.BankPool,z,high,player));
            Assert.True(z.RemoveEntity(player));
            Assert.True(z.AddEntity(player,high.X,high.Y-1,Upper));
            var read=ExamineDocumentBuilder.BuildWorld(z.BankPool,z,high,player);
            Assert.NotNull(read);
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(read));
            StringAssert.Contains("6 drams of water",read.ToPlainText());
            Assert.IsNull(ExamineDocumentBuilder.BuildWorld(z.BankPool,z,baseCell,player));
            high.IsVisible=false;
            Assert.False(ExamineDocumentBuilder.IsCurrentSubject(read));
            Assert.IsNull(ExamineDocumentBuilder.BuildWorld(z.BankPool,z,high,player));
            high.IsVisible=true;
            var command=Choices().Single();
            Assert.True(InventorySystem.PerformAction(player,flask,command,z));
            Assert.AreEqual(6,flask.GetPart<LiquidVesselPart>().Volume);
            Assert.False(z.CanSpill(out _));
            Assert.AreEqual(0,bed.GetPart<LiquidPoolPart>().Volume);
        }
    }
}

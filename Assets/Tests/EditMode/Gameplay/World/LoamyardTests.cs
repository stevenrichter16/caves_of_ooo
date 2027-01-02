using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class LoamyardTests
    {
        const string Cross="Overworld.6.2.0", Square="Overworld.0.4.0";
        static bool Find(Entity e)=>e.BlueprintName=="CompostCache" &&
            e.GetPart<HarvestablePart>() is {YieldBlueprint:"GoldCoin",YieldChance:60,Harvested:false};

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void BothWorkAreasRetainIntactBedsAndAnAccessibleFind(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,high=0,squares=0,caves=0,fronts=0,pairs=0,cells=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                    FormationSelector.For(BiomeType.Grovelands,id)!=Formation.CompostingField) continue;
                var z=world.GetZone(id);
                var p=GrovelandsCompositionPlan.Create(id,seed,Formation.CompostingField);
                var pockets=z.GetReadOnlyEntities().Where(Find).Select(z.GetEntityCell).ToList();
                count++;
                bool square=p.GetBed(1).X-p.FocalX==8;
                if(seed==65) TestContext.WriteLine($"Visit {id} square {square} center {p.FocalX},{p.FocalY} high {z.UpperLayout!=null} "+string.Join(" ",pockets.Select(c=>$"{c.X},{c.Y}:{c.Level}")));
                if(z.UpperLayout==null)
                {
                    TestContext.WriteLine($"Flat {id} {pockets.Count} finds");
                    continue;
                }
                high++;
                if(Feet(z).Length==4) pairs++;
                int area=z.Cells.Cast<Cell>().Count(c=>c.IsFoundation);
                cells+=area;
                TestContext.WriteLine($"Bank {id} area {area} stairs "+string.Join(" ", Feet(z).Select(f=>$"{f.X},{f.Y}"))+
                    " work "+string.Join(" ",z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="WovenBasket" && z.LevelOf(e)==WalkLevel.Upper)
                        .Select(z.GetEntityCell).Select(c=>$"{c.X},{c.Y}")));
                if(square) squares++;
                Assert.That(pockets.Count,Is.InRange(2,4));
                Assert.True(pockets.Any(c=>c.Level==WalkLevel.Upper),id);
                Assert.True(pockets.Any(c=>c.Level==WalkLevel.Ground),id);
                foreach(var c in pockets)
                {
                    Assert.True(c.Objects.Any(e=>e.BlueprintName=="CompostRow"),id);
                    if(c.Level==WalkLevel.Upper)
                        Assert.True(Find(c.Objects.Last()),id+" find hidden by its crop");
                }
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                fronts+=Feet(z).Count(f=>z.UpperLayout.TryStair(f.X,f.Y,out var t) && t.y<f.Y);
                Check(z,p);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Loam {seed} raised {high}/{count} squares {squares} front {fronts} caves {caves} pairs {pairs} cells {cells}");
            Assert.Positive(count);
            Assert.AreEqual(count,high);
            Assert.Null(world.GetZone(OverworldZoneManager.WovenDollZoneID).UpperLayout);
        }

        [TestCase(Cross)][TestCase(Square)]
        [TestCase("Overworld.4.0.0")][TestCase("Overworld.1.1.0")]
        [TestCase(RepairCultivationSite.ZoneID)][TestCase("Overworld.4.8.0")]
        public void WorkSitesHaveTwoIndependentFlights(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            if (id == LooseEndPlan.ZoneID) world.WorldMap.SetPOI(4,8,null); // pre-village field
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout,id);
            Check(z,GrovelandsCompositionPlan.Create(id,65,Formation.CompostingField,new GrovelandsAtlas(world.WorldMap)));
            if(id==Cross || id==Square)
            {
                Assert.AreEqual(4,Feet(z).Length,id+" separate packing platform");
                Assert.AreEqual(id==Square,Feet(z).Any(f=>z.UpperLayout.TryStair(f.X,f.Y,out var top) && f.Y>top.y));
            }
            if(id==RepairCultivationSite.ZoneID)
            {
                var low=Dry(z,z.GetCell(40,12),true);
                var jobs=z.GetReadOnlyEntities().Where(e=>e.GetProperty(RepairCultivationSite.RoleKey)!=null ||
                    e.ID==MorrowfastExpedition.CacheId).ToList();
                Assert.AreEqual(14,jobs.Count);
                foreach(var e in jobs)
                {
                    var c=z.GetEntityCell(e);
                    Assert.AreEqual(WalkLevel.Ground,c.Level);
                    Assert.True(Steps.Any(d=>low.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy))),e.BlueprintName);
                }
            }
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
                Assert.True(Dry(z,above,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(traveler));
                Assert.True(z.RemoveEntity(traveler));
            }
        }

        static void Check(Zone z,GrovelandsCompositionPlan p,bool checkPurpose=true)
        {
            string id=z.ZoneID;
            var start=z.GetCell(0,p.WestY);
            var low=Dry(z,start,true);
            var all=Dry(z,start,false);
            foreach(var xy in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(40,12),(p.FocalX,p.FocalY)})
                Assert.True(low.Contains(z.GetCell(xy.Item1,xy.Item2)),id);
            foreach(var e in z.GetReadOnlyEntities())
            {
                var c=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(c),id);
                if(e.BlueprintName is "CompostCache" or "WovenBasket" or "Sack" or "FallenBeam" or "Bedroll" or "HollowLog")
                {
                    if(e.BlueprintName is not ("CompostCache" or "WovenBasket")) Assert.AreEqual(WalkLevel.Ground,c.Level);
                    Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id+" "+e.BlueprintName);
                }
                if(e.BlueprintName!="CompostRow") continue;
                foreach(int dx in new[]{-1,1})
                {
                    var next=z.GetCell(c.X+dx,c.Y,c.Level==WalkLevel.Upper?WalkLevel.Ground:WalkLevel.Upper);
                    Assert.False(next!=null && next.Objects.Any(o=>o.BlueprintName=="CompostRow"),id+" split bed");
                }
            }
            var feet=Feet(z);
            Assert.That(feet.Length,Is.EqualTo(2).Or.EqualTo(4),id);
            // Prove each component separately, without ever following stairs
            // down and accidentally using the ground to reach another top.
            var remaining=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation)
                .Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).ToHashSet();
            int islands=0,packing=0;
            while(remaining.Count>0)
            {
                var open=new System.Collections.Generic.Queue<Cell>();
                var first=remaining.First();
                remaining.Remove(first);
                open.Enqueue(first);
                islands++;
                int exits=0;
                bool stock=false, pocket=false;
                while(open.Count>0)
                {
                    var c=open.Dequeue();
                    Assert.AreEqual(WalkLevel.Upper,c.Level);
                    Assert.False(c.BlocksMovement());
                    if(z.UpperLayout.TryStair(c.X,c.Y,out _)) exits++;
                    stock|=c.Objects.Any(e=>e.BlueprintName=="WovenBasket" && e.HasPart<ContainerPart>());
                    pocket|=c.Objects.Any(Find);
                    foreach(var d in Steps)
                    {
                        var next=z.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                        if(next!=null && next.Level==WalkLevel.Upper && remaining.Remove(next)) open.Enqueue(next);
                    }
                }
                Assert.AreEqual(2,exits,id);
                if(stock) packing++;
                if(checkPurpose) Assert.True(stock ^ pocket,id);
            }
            Assert.AreEqual(feet.Length/2,islands);
            Assert.AreEqual(islands-1,packing);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var land);
                var top=z.GetCell(land.x,land.y,WalkLevel.Upper);
                Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-land.x,2*foot.Y-land.y)),id);
                Assert.True(all.Contains(top) && all.Contains(z.GetCell(2*land.x-foot.X,2*land.y-foot.Y,WalkLevel.Upper)),id);
                Assert.AreSame(top,z.StepDestination(foot,land.x,land.y));
                Assert.AreSame(foot,z.StepDestination(top,foot.X,foot.Y));
            }
            foreach(var g in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
            {
                Assert.False(p.IsApproach(g.X,g.Y),id);
                var c=z.GetCell(g.X,g.Y,WalkLevel.Upper);
                if(!c.BlocksMovement()) Assert.True(all.Contains(c),id);
            }
        }

        [Test]
        public void PocketsPayOnceAndLeaveTheOriginalRowAfterContinue()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Cross);
            world.SetActiveZone(z);
            var find=z.GetReadOnlyEntities().First(e=>Find(e) && z.LevelOf(e)==WalkLevel.Upper);
            var at=z.GetEntityCell(find);
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,WalkLevel.Upper)).First(c=>c!=null && !c.BlocksMovement());
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,near.X,near.Y,WalkLevel.Upper));
            foreach(var c in new[]{near,z.GetCell(near.X,near.Y)}) c.IsVisible=c.Explored=true;
            StringAssert.Contains("Compost bank",LookQueryService.BuildSnapshot(player,z,near.X,near.Y).Header);
            int before=TradeSystem.GetDrams(player);
            var old=HarvestablePart.Factory;
            var action=GameEvent.New("InventoryAction");
            try
            {
                HarvestablePart.Factory=scope.Factory;
                action.SetParameter("Command","Harvest");
                action.SetParameter("Actor",player);
                action.SetParameter("Zone",z);
                action.SetParameter("Random",new System.Random(1));
                find.FireEvent(action);
                Assert.True(action.Handled);
                Assert.Null(z.GetEntityCell(find));
            }
            finally { action.Release(); HarvestablePart.Factory=old; }

            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("loamyard","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Cross);
            Assert.True(back.HasLoamyard);
            Assert.False(back.HasSpringwell || back.HasMossreach || back.HasGrainBank || back.HasSporewalk);
            Assert.AreSame(back.GetCell(near.X,near.Y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            Assert.False(back.GetReadOnlyEntities().Any(e=>e.ID==find.ID));
            Assert.AreEqual(before+HarvestablePart.DramsPerCoin,TradeSystem.GetDrams(state.Player));
            var row=back.GetCell(at.X,at.Y,WalkLevel.Upper);
            Assert.True(row.Objects.Any(e=>e.BlueprintName=="CompostRow"));
            Assert.False(row.Objects.Any(Find));
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                Assert.False(back.RemoveEntity(back.GetCell(top.x,top.y).Objects.Single()));
            }
            Assert.AreEqual(4,Feet(back).Length);
            Check(back,GrovelandsCompositionPlan.Create(Cross,65,Formation.CompostingField),false);
        }
    }
}

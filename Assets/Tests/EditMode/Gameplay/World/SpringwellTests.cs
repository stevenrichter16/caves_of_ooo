using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class SpringwellTests
    {
        [Test]
        public void BowerLastWithdrawalAndFirstDepositRefreshTheRack()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(CinderholdCompositionPlan.ZoneID);
            world.SetActiveZone(z);
            var rack=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="WeaponRack");
            var c=z.GetEntityCell(rack);
            Assert.AreEqual(WalkLevel.Upper,c.Level);
            var item=rack.GetPart<ContainerPart>().Contents.Single();
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,c.X+1,c.Y,WalkLevel.Upper));
            player.GetPart<InventoryPart>().MaxWeight=150;
            c.Explored=c.IsVisible=true;
            var previous=ZoneRenderHooks.CellDirtyCallback;
            int changes=0;
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,reason)=>{
                    if(x==c.X && y==c.Y && reason.StartsWith("UpperStorage."))changes++;
                };
                Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(rack,item),player,z).Success);
                Assert.AreEqual(1,changes);
                Assert.False(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(rack,item),player,z).Success);
                Assert.AreEqual(1,changes);
                Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(rack,item),player,z).Success);
                Assert.AreEqual(2,changes);
            }
            finally { ZoneRenderHooks.CellDirtyCallback=previous; }
        }

        [TestCase(1)][TestCase(2)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void BowerDepotKeepsBothHaulLanesAndAllFourBuildings(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var id=CinderholdCompositionPlan.ZoneID;
            var z=world.GetZone(id);
            var plan=CinderholdCompositionPlan.Create(id,seed);
            var start=z.GetCell(39,11);
            var low=Dry(z,start,true);
            var stores=z.GetReadOnlyEntities().Where(e=>e.HasPart<ContainerPart>()).ToArray();
            TestContext.WriteLine($"Depot {seed} {z.Cells.Cast<Cell>().Count(c=>c.IsFoundation)} tiles {(z.UpperLayout==null?0:Feet(z).Length)} stairs "+
                string.Join(" ",stores.Select(e=>{
                    var c=z.GetEntityCell(e);
                    return $"{e.BlueprintName}({c.X},{c.Y}){c.Level}:{e.GetPart<ContainerPart>().Contents.Count}";
                })));
            foreach(var room in plan.Rooms)
                Assert.True(low.Contains(z.GetCell(room.DoorX,room.DoorY)),room.Role);
            Assert.True(low.Contains(z.GetCell(34,15)),"porter loading verge");
            foreach(var p in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
            {
                Assert.False(p.IsInterior || plan.IsApproach(p.X,p.Y) || plan.IsReserved(p.X,p.Y));
                Assert.AreEqual("Grass",p.Objects.Single().BlueprintName);
            }
            Assert.True(z.HasSupplyYard);
            Assert.AreEqual(seed is 64 or 65 ? 2 : 4, Feet(z).Length);
            Assert.True(low.Contains(z.GetCell(0,11)) || low.Contains(z.GetCell(0,12)));
            Routes(z,start,true);
            Assert.True(stores.Any(e=>z.LevelOf(e)==WalkLevel.Ground));
            Assert.AreSame(z,world.GetZone(id));
        }

        static void Check(Zone z,GrovelandsCompositionPlan site,bool requireUse=true)
        {
            var start=z.GetCell(0,site.WestY);
            var low=Dry(z,start,true);
            var all=Dry(z,start,false);
            string id=z.ZoneID;
            foreach(var xy in new[]{(79,site.EastY),(site.NorthX,0),(site.SouthX,24)})
                Assert.True(low.Contains(z.GetCell(xy.Item1,xy.Item2)),id);
            foreach(var d in Steps)
                Assert.True(low.Contains(z.GetCell(site.FocalX+d.dx,site.FocalY+d.dy)),id+" seep");
            foreach(var e in z.GetReadOnlyEntities())
            {
                var c=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(c),id);
                if(e.BlueprintName is "GroveSign" or "GroveSeep" or "Bedroll")
                    Assert.AreEqual(WalkLevel.Ground,c.Level,id);
                if(e.BlueprintName is "ChoirTendril" or "GroveRedGrowth" or "GroveSign" or "Bedroll" or "WovenBasket" or "Sack")
                    Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id+" "+e.BlueprintName);
            }
            Routes(z,start,requireUse);
            foreach(var g in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
                Assert.False(site.IsApproach(g.X,g.Y),id);
        }

        static void Routes(Zone z,Cell start,bool requireUse)
        {
            string id=z.ZoneID;
            var low=Dry(z,start,true);
            var all=Dry(z,start,false);
            var feet=Feet(z);
            Assert.True(feet.Length==2 || feet.Length==4,id);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var p);
                var top=z.GetCell(p.x,p.y,WalkLevel.Upper);
                Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-p.x,2*foot.Y-p.y)),id);
                Assert.True(all.Contains(top) && all.Contains(z.GetCell(2*p.x-foot.X,2*p.y-foot.Y,WalkLevel.Upper)),id);
                Assert.AreSame(top,z.StepDestination(foot,p.x,p.y));
                Assert.AreSame(foot,z.StepDestination(top,foot.X,foot.Y));
            }
            var tops=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation)
                .Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).ToList();
            int banks=0;
            while(tops.Count>0)
            {
                var root=tops.First(c=>!c.BlocksMovement());
                var reachable=SaltShelfTests.Reach(z,root,true);
                var shelf=tops.Where(c=>Steps.Any(d=>reachable.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level)))).ToList();
                Assert.AreEqual(2,reachable.Count(c=>z.UpperLayout.TryStair(c.X,c.Y,out _)),id);
                Assert.True(reachable.All(all.Contains),id);
                Assert.True(shelf.All(c=>c.BlocksMovement() || reachable.Contains(c)),id);
                if(requireUse)
                {
                    var uses=shelf.SelectMany(c=>c.Objects);
                    Assert.True(uses.Any(e=>e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed" ||
                        e.HasPart<ConversationPart>() || e.GetPart<ContainerPart>()?.Contents.Count>0),id+" empty bank");
                }
                Assert.Positive(tops.RemoveAll(shelf.Contains),id);
                banks++;
            }
            Assert.AreEqual(banks*2,feet.Length,id);
        }

        static void Report(Zone z,int seed)
        {
            var items=z.GetReadOnlyEntities().Where(e=>z.LevelOf(e)==WalkLevel.Upper);
            TestContext.WriteLine($"Bough {seed} {z.ZoneID} {z.Cells.Cast<Cell>().Count(c=>c.IsFoundation)} cells "+
                $"{Feet(z).Length/2} banks "+string.Join(" ",items.Select(e=>e.BlueprintName)));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void CompletedGrovesRetainTheirWaterAndTwoDryLandings(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,high=0,talk=0,stores=0,caves=0,aisle=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Grovelands,id)!=Formation.Grove) continue;
                var z=world.GetZone(id);
                var site=GrovelandsCompositionPlan.Create(id,seed,Formation.Grove);
                count++;
                var above=z.GetReadOnlyEntities().Where(e=>z.LevelOf(e)==WalkLevel.Upper).ToList();
                if(z.UpperLayout==null) { TestContext.WriteLine($"Flat {seed} {id}"); continue; }
                Report(z,seed);
                high++;
                if(site.Character=="young fringe") aisle++;
                if(above.Any(e=>e.HasPart<ContainerPart>())) stores++;
                if(above.Any(e=>e.HasPart<ConversationPart>())) talk++;
                Assert.True(above.Any(e=>e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed" ||
                    e.BlueprintName=="ChoirTendril" && e.HasPart<ConversationPart>()),id);
                Assert.True(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Ground),id);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                Check(z,site);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Spring {seed} {high}/{count} talk {talk} stores {stores} caves {caves} aisle {aisle}");
            Assert.AreEqual(count,high);
            Assert.Null(world.GetZone(OverworldZoneManager.WovenDollZoneID).UpperLayout);
        }
        [TestCase(1)][TestCase(7)]
        public void EntranceKeepsOneApproachCacheAndDryDescentAfterContinue(int x)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,0);
            Assert.AreEqual(POIType.Lair,world.WorldMap.GetPOI(x,0).Type);
            var z=world.GetZone(id);
            Assert.True(z.HasSpringwell);
            Assert.False(GrovelandsCompositionPlan.ForFloor(z,65).Site.Current);
            Report(z,65);
            var origin=z.GetCell(40,12);
            var low=Dry(z,origin,true);
            Assert.True(low.Any(c=>c.X==0) && low.Any(c=>c.X==79) && low.Any(c=>c.Y==0) && low.Any(c=>c.Y==24));
            Assert.True(low.Contains(z.GetCell(44,12)));
            Assert.True(z.GetCell(44,12).Objects.Any(e=>e.HasPart<StairsDownPart>()));
            Assert.False(z.GenReservedCells.Any(p=>z.GetCell(p.Item1,p.Item2).IsFoundation));
            var cache=z.GetReadOnlyEntities().Single(e=>e.GetProperty("LairApproachCacheSurface")==id);
            Assert.AreEqual(WalkLevel.Upper,z.LevelOf(cache));
            Assert.Positive(cache.GetPart<ContainerPart>().Contents.Count);
            Assert.Null(LairStacks.Inspect(world,id).RewardID);
            Routes(z,origin,true);
            var lower=world.GetZone(WorldMap.ToZoneID(x,0,1));
            Assert.Null(lower.UpperLayout);
            Assert.True(lower.GetCell(36,12).Objects.Any(e=>e.HasPart<StairsUpPart>()));
            var contents=cache.GetPart<ContainerPart>().Contents.Select(e=>e.ID).ToArray();
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            world.SetActiveZone(z);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("grove","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var saved=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=saved.ZoneManager.GetZone(id);
            Assert.True(back.HasSpringwell);
            var restored=back.GetReadOnlyEntities().Single(e=>e.GetProperty("LairApproachCacheSurface")==id);
            Assert.AreEqual(cache.ID,restored.ID);
            Assert.AreEqual(WalkLevel.Upper,back.LevelOf(restored));
            CollectionAssert.AreEqual(contents,restored.GetPart<ContainerPart>().Contents.Select(e=>e.ID));
            Assert.True(back.RemoveEntity(saved.Player));
            Assert.True(back.RemoveEntity(restored));
            Assert.AreSame(back,saved.ZoneManager.GetZone(id));
            Routes(back,back.GetCell(40,12),false);
        }

        static readonly string[] Mouths={"Overworld.5.4.0","Overworld.4.6.0","Overworld.2.7.0"};

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void CairnKeepsTheStoneCourtAndDescent(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int kept=0;
            foreach(var id in Mouths)
            {
                var z=world.GetZone(id);
                var stores=z.GetReadOnlyEntities().Where(e=>e.HasPart<ContainerPart>()).ToList();
                TestContext.WriteLine($"Cairn {seed} {id} area {z.Cells.Cast<Cell>().Count(c=>c.IsFoundation)} banks {(z.UpperLayout==null?0:Feet(z).Length/2)} "+
                    string.Join(" ",stores.Select(e=>{var c=z.GetEntityCell(e);return $"{e.BlueprintName}({c.X},{c.Y}){c.Level}:{e.GetPart<ContainerPart>().Contents.Count}";})));
                var center=z.GetCell(40,12);
                var low=Dry(z,center,true);
                var stair=z.GetReadOnlyEntities().Single(e=>e.HasPart<StairsDownPart>());
                Assert.AreSame(z.GetCell(52,12),z.GetEntityCell(stair));
                Assert.True(low.Contains(z.GetEntityCell(stair)),id);
                foreach(var edge in new[]{(0,12),(79,12),(40,0),(40,24)})
                    Assert.True(low.Contains(z.GetCell(edge.Item1,edge.Item2)),id+" exit "+edge);
                foreach(var c in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
                {
                    Assert.False(c.Y>=11 && c.Y<=13 || c.X>=39 && c.X<=41 || c.X>=51 && c.X<=53,id);
                    Assert.AreEqual("Grass",c.Objects.Single().BlueprintName);
                }
                if(z.UpperLayout==null)
                {
                    foreach(var owner in stores)
                    {
                        var c=z.GetEntityCell(owner);
                        TestContext.WriteLine($"Flat {id} {owner.BlueprintName} {c.X},{c.Y} count {c.Occupants.Count} dry {low.Contains(c)} usable {Steps.Any(d=>low.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy)))}");
                    }
                    continue;
                }
                Assert.True(z.HasSpringwell);
                Routes(z,center,true);
                Assert.True(stores.Any(e=>z.LevelOf(e)==WalkLevel.Ground));
                Assert.AreSame(z,world.GetZone(id));
                kept++;
            }
            Assert.AreEqual(3,kept,"All three cave entrances need a working bank");
        }

        [TestCaseSource(nameof(Mouths))]
        [TestCase(CinderholdCompositionPlan.ZoneID)]
        public void CairnSavedStockAndTheReturnToTheCourt(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            var load=z.GetReadOnlyEntities().First(e=>z.LevelOf(e)==WalkLevel.Upper && e.HasPart<ContainerPart>());
            var contents=load.GetPart<ContainerPart>().Contents.Select(e=>e.ID).ToArray();
            Assert.IsNotEmpty(contents);
            var step=Feet(z).First();
            z.UpperLayout.TryStair(step.X,step.Y,out var t);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,t.x,t.y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("cairn","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var saved=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=saved.ZoneManager.GetZone(id);
            Assert.True(back.HasSpringwell);
            Assert.AreSame(back.GetCell(t.x,t.y,WalkLevel.Upper),back.GetEntityCell(saved.Player));
            var stock=back.GetReadOnlyEntities().Single(e=>e.ID==load.ID);
            Assert.AreEqual(WalkLevel.Upper,back.LevelOf(stock));
            CollectionAssert.AreEqual(contents,stock.GetPart<ContainerPart>().Contents.Select(e=>e.ID));
            Assert.True(MovementSystem.TryMove(saved.Player,back,step.X-t.x,step.Y-t.y));
            Assert.True(back.RemoveEntity(saved.Player));
            Assert.False(back.RemoveEntity(back.GetCell(t.x,t.y).Objects.Single()));
            bool depot=id==CinderholdCompositionPlan.ZoneID;
            Assert.AreEqual(depot,back.HasSupplyYard);
            Routes(back,depot ? back.GetCell(39,11) : back.GetCell(40,12),true);
            Assert.True(Dry(back,back.GetCell(step.X,step.Y),true).Contains(
                depot ? back.GetCell(34,15) : back.GetCell(52,12)));
        }

        [TestCaseSource(nameof(Mouths))]
        [TestCase(CinderholdCompositionPlan.ZoneID)]
        [TestCase(Home)]
        [TestCase("Overworld.1.0.0")][TestCase("Overworld.2.0.0")][TestCase("Overworld.7.0.0")]
        [TestCase("Overworld.0.2.0")][TestCase("Overworld.6.3.0")][TestCase("Overworld.6.4.0")]
        [TestCase("Overworld.0.5.0")][TestCase("Overworld.6.5.0")][TestCase("Overworld.1.7.0")]
        [TestCase("Overworld.4.7.0")][TestCase("Overworld.1.8.0")][TestCase("Overworld.2.8.0")]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout);
            var at=WorldMap.FromZoneID(id);
            var start=id==CinderholdCompositionPlan.ZoneID ? z.GetCell(39,11) :
                Mouths.Contains(id) ? z.GetCell(40,12) : world.WorldMap.GetPOI(at.x,at.y)?.Type==POIType.Lair ? z.GetCell(44,12)
                : z.GetCell(0,GrovelandsCompositionPlan.Create(id,65,Formation.Grove).WestY);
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
                Assert.True(Dry(z,above,false).Contains(start));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(traveler));
                Assert.True(z.RemoveEntity(traveler));
            }
        }



        const string Home="Overworld.0.3.0";

        [Test]
        public void PickedRedStaysGoneWhenReturningToTheBank()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Home);
            world.SetActiveZone(z);
            var red=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Upper);
            var at=z.GetEntityCell(red);
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,WalkLevel.Upper)).First(c=>c!=null && !c.BlocksMovement());
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,near.X,near.Y,WalkLevel.Upper));
            foreach(var c in new[]{near,z.GetCell(near.X,near.Y)}) c.IsVisible=c.Explored=true;
            StringAssert.Contains("Spring bank",LookQueryService.BuildSnapshot(player,z,near.X,near.Y).Header);
            var old=HarvestablePart.Factory;
            var action=GameEvent.New("InventoryAction");
            try
            {
                HarvestablePart.Factory=scope.Factory;
                action.SetParameter("Command","Harvest");
                action.SetParameter("Actor",player);
                action.SetParameter("Zone",z);
                action.SetParameter("Random",new System.Random(65));
                red.FireEvent(action);
                Assert.True(action.Handled);
                Assert.Null(z.GetEntityCell(red));
            }
            finally { action.Release(); HarvestablePart.Factory=old; }

            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("springwell","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Home);
            Assert.True(back.HasSpringwell);
            Assert.False(back.HasMossreach || back.HasGrainBank || back.HasSporewalk);
            Assert.AreSame(back.GetCell(near.X,near.Y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            Assert.False(back.GetReadOnlyEntities().Any(e=>e.ID==red.ID));
            Assert.True(state.Player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="GroveRed"));
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                Assert.False(back.RemoveEntity(back.GetCell(top.x,top.y).Objects.Single()));
            }
            Check(back,GrovelandsCompositionPlan.Create(Home,65,Formation.Grove),false);
        }
    }
}

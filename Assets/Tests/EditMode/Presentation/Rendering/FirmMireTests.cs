using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FirmMireTests : FiftyWorldFixture
    {
        const int X=53, W=RegionalWeather.WindowTicks;
        HaulingContentScope scope;
        OverworldZoneManager world;
        Entity Pool(int y,int x=X)=>Zone.GetCell(x,y).Objects.Single(o=>o.BlueprintName=="MirePool");
        LiquidPoolPart Water(int y)=>Pool(y).GetPart<LiquidPoolPart>();
        [SetUp] public void Reach()
        {
            scope=new HaulingContentScope();
            scope.Seed(2);
            world=OverworldZoneManager.CreateDetached(scope.Factory,2,true);
            world.SetActiveZone(SoddenDistrictPlan.StopZoneID);
            Clock=new TurnManager();
            // Use one ID allocator for the district, the visitor and the freight.
            Factory=scope.Factory;
            Zone=world.ActiveZone;
            Actor=Place("Player",X,7);
            Pack.MaxWeight=200;
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells)c.IsVisible=c.Explored=true;
        }
        [TearDown] public void ClearStop()=>scope?.Dispose();
        void At(int window)
        {
            Clock.AdvanceClock(window*W-Clock.TickCount);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
        }
        const BindingFlags Internal=BindingFlags.Static|BindingFlags.NonPublic;
        bool Safe(Entity walker,int x,int y)=>(bool)typeof(LocalPorterPart).GetMethod("ClearStep",Internal)
            .Invoke(null,new object[]{walker,Zone,Zone.GetCell(x,y)});
        List<Cell> Way(Entity walker)=>(List<Cell>)typeof(LocalPorterPart).GetMethod("RouteToExactCell",Internal)
            .Invoke(null,new object[]{walker,Zone.GetCell(X,2),Zone,30,null});
        bool Step(int dy)=>MovementSystem.TryMove(Actor,Zone,0,dy);
        [Test] public void FiveDryStepsCutAcrossRealMireInBothDirections()
        {
            At(58);
            for(int d=-1;d<=1;d+=2)for(int i=0;i<5;i++)
            {
                Assert.True(Step(d));
                Assert.False(Actor.HasEffect<LiquidCoveredEffect>(),"a light pack should ride the mat");
            }
            for(int i=3;i<=6;i++)Assert.AreEqual(60,Water(i).Volume);
        }
        [Test] public void LightCarrierRoutesOverTheMatAndAvoidsTheWetFlank()
        {
            At(58);
            Assert.True(Safe(Actor,X,6));
            Assert.False(Safe(Actor,X-1,6));
            Assert.AreEqual(5,Way(Actor).Count);
        }
        [Test] public void TheRainLeavesAnOrdinaryWayAround()
        {
            At(59);
            Assert.False(Safe(Actor,X,6));
            Assert.AreEqual(17,Way(Actor).Count);
            Assert.True(Step(-1));
            Assert.True(Actor.HasEffect<LiquidCoveredEffect>());
        }
        [Test] public void RainDuringAWalkAllowsExitButNoSecondDryRoundTrip()
        {
            At(58);
            Assert.True(Step(-1)); Assert.True(Step(-1));
            At(59);
            for(int i=0;i<3;i++)Assert.True(Step(-1));
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.True(Step(1));
            Assert.True(Actor.HasEffect<LiquidCoveredEffect>());
        }

        [Test] public void ALoadedMapWithoutGenerationReservationsStillFindsOnlyTheOriginalPool()
        {
            Zone.GenReservedCells.Clear();
            for(int y=3;y<=6;y++)
            {
                var pool=Pool(y);
                pool.RemovePart(pool.GetPart<FirmMirePart>());
                Zone.GetCell(X,y).Objects.Single(e=>e.BlueprintName=="Grass").IntProperties.Remove("FirmMire.Surveyed");
            }
            void Install()=>typeof(FirmMirePart).GetMethod("Bind",Internal).Invoke(null,new object[]{world,Zone});
            Install(); At(58);
            Assert.True(Safe(Actor,X,6));
            var original=Pool(4);
            Zone.RemoveEntity(original);
            Zone.AddEntity(scope.Factory.CreateEntity("MirePool"),X,4);
            Install(); At(59);
            Assert.False(Pool(4).HasPart<FirmMirePart>());
            Assert.IsNull(FirmMirePart.At(Zone.GetCell(X,6)));
        }

        [Test] public void NeedTwoDryWindowsAndAnUnbrokenSpanWithVisibleSource()
        {
            At(56);
            var first=Zone.GetCell(X,6);
            Assert.IsNull(FirmMirePart.At(first));
            At(57);
            Assert.IsNotNull(FirmMirePart.At(first));
            StringAssert.Contains("roots over mire",CellStatusReadout.GroundLine(Zone,first));
            Assert.IsTrue(LookQueryService.BuildSnapshot(Actor,Zone,X,6).DetailLines.Any(l=>l.Contains("cross dry")));
            first.IsVisible=false;
            Assert.IsFalse(LookQueryService.BuildSnapshot(Actor,Zone,X,6).DetailLines.Any(l=>l.Contains("cross dry")));
            Assert.IsNull(FirmMirePart.At(first));
            first.IsVisible=true;
            Water(4).Volume=0;
            At(58);
            Assert.IsNull(FirmMirePart.At(first));
            Assert.False(Safe(Actor,X,6));
            Assert.AreEqual(0,Water(4).Volume);
        }

        [Test] public void GroundCargoDelaysCollapseWithoutSellingANewDryWalk()
        {
            At(58);
            var cargo=Place("SalvagedTimber",X,4);
            At(59);
            Assert.True(FirmMirePart.At(Zone.GetCell(X,6)).Soft);
            Assert.False(Safe(Actor,X,6));
            Assert.True(Zone.MoveEntity(cargo,X,2));
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.IsNull(FirmMirePart.At(Zone.GetCell(X,6)));
            Assert.AreEqual((X,2),Zone.GetEntityPosition(cargo));
        }

        [Test] public void ActualStacksAndAttachedFreightCountButBaggageCannotStrandAWalker()
        {
            At(58);
            var stack=Carry("SalvagedTimber");
            stack.GetPart<PhysicsPart>().Weight=4;
            stack.GetPart<StackerPart>().StackCount=12;
            Assert.AreEqual(48,Pack.GetCarriedWeight());
            Assert.True(Safe(Actor,X,6));
            var load=Place("SalvagedTimber",X+1,7);
            Actor.AddPart(new DragPart{Dragged=load});
            Assert.False(Safe(Actor,X,6));
            Actor.RemovePart(Actor.GetPart<DragPart>());
            Assert.True(Step(-1));
            stack.GetPart<StackerPart>().StackCount=13;
            for(int i=0;i<4;i++)Assert.True(Step(-1));
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.False(Safe(Actor,X,3));
            Assert.True(Step(1));
            Assert.True(Actor.HasEffect<LiquidCoveredEffect>());
        }

        [Test] public void BeforePaymentTheSamePorterTakesTheBankForOneExtraPound()
        {
            At(58);
            Assert.True(Zone.MoveEntity(Actor,X-1,7));
            var worker=Place("Creature",X,7);
            var porter=new LocalPorterPart();
            worker.AddPart(porter);
            worker.SetTag("Faction","Villagers");
            worker.GetStat("Hitpoints").BaseValue=20;
            worker.GetStat("Strength").BaseValue=16;
            var brain=worker.GetPart<BrainPart>();
            brain.Passive=brain.Staying=true;
            brain.Wanders=brain.WandersRandomly=false;
            var inventory=worker.GetPart<InventoryPart>();
            inventory.MaxWeight=200;
            var baggage=Factory.CreateEntity("SalvagedTimber");
            baggage.GetPart<PhysicsPart>().Weight=43;
            Assert.True(inventory.AddObject(baggage));
            var box=Place("LiningClayParcel",X-1,8);
            var shelf=Place("LiningClayReceivingShelf",X,1);
            var clay=Carry("PreparedLiningClay");
            clay.GetPart<StackerPart>().StackCount=2;
            foreach(var cell in Zone.Cells)cell.IsVisible=cell.Explored=true;
            var result=InventorySystem.ExecuteCommand(new PutInContainerCommand(box,clay),Actor,Zone);
            Assert.True(result.Success,result.ErrorMessage);
            TradeSystem.SetDrams(Actor,50);
            Assert.True(porter.TryQuote(Actor,box,shelf,Zone,out var light,out var why),why);
            Assert.AreEqual(5,light.LoadedWeight);
            Assert.AreEqual(5,light.Steps.Count);
            baggage.GetPart<PhysicsPart>().Weight=44;
            Assert.True(porter.TryQuote(Actor,box,shelf,Zone,out var heavy,out why),why);
            Assert.Greater(heavy.Steps.Count,light.Steps.Count);
            Assert.False(heavy.Steps.Any(c=>FirmMirePart.At(c)!=null));
            Assert.AreEqual(50,TradeSystem.GetDrams(Actor));
            Assert.AreEqual((X-1,8),Zone.GetEntityPosition(box));
        }
    }
}

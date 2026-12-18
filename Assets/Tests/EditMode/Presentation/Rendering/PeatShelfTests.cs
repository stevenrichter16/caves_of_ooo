using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class PeatShelfTests : FiftyWorldFixture
    {
        const int X=33, Y=7, W=RegionalWeather.WindowTicks;
        const string Works=SoddenDistrictPlan.WorksZoneID;
        OverworldZoneManager world;
        HaulingContentScope scope;
        Entity Pool(int y)=>Zone.GetCell(X,y).Objects.Single(o=>o.BlueprintName=="MirePool");
        LiquidPoolPart Water(int y)=>Pool(y).GetPart<LiquidPoolPart>();

        [SetUp] public void Reach()
        {
            scope=new HaulingContentScope();
            scope.Seed(2);
            world=OverworldZoneManager.CreateDetached(scope.Factory,2,true);
            world.SetActiveZone(Works);
            Clock=new TurnManager();
            Assert.True(Zone.TryTransferEntityTo(Actor,world.ActiveZone,X,Y+2));
            Zone=world.ActiveZone;
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells)c.IsVisible=c.Explored=true;
        }
        [TearDown] public void ClearWorks()=>scope?.Dispose();
        void At(int window)
        {
            Clock.AdvanceClock(window*W-Clock.TickCount);
            ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
        }
        InventoryAction Take()=>CellMenu(X,Y).SingleOrDefault(row=>row.Name=="LiftPeat");
        [Test] public void DryWindowsRevealAnApproachThenAnActualOneUseRack()
        {
            Assert.AreEqual(6,Zone.GetReadOnlyEntitiesWithPart<PeatShelfPart>().Count);
            Assert.True(Zone.GenReservedCells.Contains((X,Y)));
            At(24);
            Assert.AreEqual(60,Water(Y+1).Volume);
            At(25);
            Assert.Zero(Water(Y+1).Volume,"low water must change the pool itself");
            Assert.False(Zone.TileState.HasCoating(X,Y+1,"bog-mire"));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.IsNull(Take());
            At(26);
            Assert.Zero(Water(Y).Volume);
            var take=Take();
            Assert.NotNull(take,string.Join(",",CellMenu(X,Y).Select(a=>a.Display)));
            Assert.True(ChooseRow(take,X,Y));
            Assert.AreEqual(1,Count("DriedPeatBrick"));
            Assert.IsNull(Take());
        }
        [Test] public void AnOlderFlaskQuoteCannotDrawWaterOutOfStorage()
        {
            At(24);
            var vial=Flask(0);
            var bank=Pool(Y+1);
            string key="FillLiquidVessel|"+Id(bank)+"|bog-mire";
            Assert.True(Actions(vial).Any(a=>a.Command==key));
            Assert.True(Act(vial,key));
            int left=Water(Y+1).Volume;
            Assert.That(left,Is.GreaterThan(0).And.LessThan(60));
            var next=Flask(0);
            At(25);
            Assert.False(Actions(next).Any(a=>a.Command==key));
            Assert.False(Act(next,key));
            Assert.Zero(Units(next));
            Assert.Zero(TerrainNavigationWeight.ForCell(Zone.GetCell(X,Y+1),Actor));
            At(27);
            Assert.AreEqual(left,Water(Y+1).Volume);
            Assert.True(Zone.TileState.HasCoating(X,Y+1,"bog-mire"));
            Assert.True(Actions(next).Any(a=>a.Command==key));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.True(Actor.HasEffect<LiquidCoveredEffect>());
        }

        [Test] public void ATravelerAndDroppedCargoKeepAnExitUntilBothAreOff()
        {
            At(26);
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            At(27);
            Assert.Zero(Water(Y).Volume);
            Assert.Zero(Water(Y+1).Volume);
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,1));
            var load=Place("SalvagedTimber",X,Y);
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,1));
            At(27);
            Assert.AreSame(Zone.GetCell(X,Y),Zone.GetEntityCell(load));
            Assert.Zero(Water(Y+1).Volume);
            Assert.Zero(Water(Y).Volume);
            Assert.True(Zone.RemoveEntity(load));
            At(27);At(27);
            Assert.AreEqual(60,Water(Y+1).Volume);
            Assert.AreEqual(60,Water(Y).Volume);
        }

        [Test] public void AChangedPoolCannotBeReplacedOrRestarted()
        {
            Water(Y+1).Volume=0;
            At(26);
            Assert.AreEqual(60,Water(Y).Volume);
            At(27);Assert.Zero(Water(Y+1).Volume);
            Water(Y+1).Volume=12;
            At(26+RegionalWeather.CycleWindows);
            Assert.Zero(Water(Y+1).Volume);
            Water(Y+1).Volume=3;
            At(27+RegionalWeather.CycleWindows);
            Assert.AreEqual(3,Water(Y+1).Volume,"never overwrite an intervening fill");
            Water(Y+1).Volume=0;
            At(28+RegionalWeather.CycleWindows);
            Assert.Zero(Water(Y+1).Volume,"draining a refill must not recover the displaced water");
            Assert.True(Zone.RemoveEntity(Pool(Y)));
            At(26+RegionalWeather.CycleWindows*2);
            Assert.AreEqual(PeatShelfPart.Face.None,PeatShelfPart.At(Zone,X,Y));
        }

        [Test] public void OneBrickEvenAfterLeavingAndReturningInAnotherYear()
        {
            At(26);
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            var take=Take(); Assert.NotNull(take);
            Assert.True(ChooseRow(take,X,Y));
            Assert.False(Act(Pool(Y),take.Command));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,1));
            At(27);
            world.UnloadZone(Works);world.SetActiveZone(Works);Assert.AreSame(Zone,world.ActiveZone);
            At(26+RegionalWeather.CycleWindows);
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.AreEqual(PeatShelfPart.Face.Empty,PeatShelfPart.At(Zone,X,Y));
            Assert.IsNull(Take());Assert.AreEqual(1,Count("DriedPeatBrick"));
        }

        [Test] public void FogRightsAndTheEndOfTheDrySpellInvalidateTheOffer()
        {
            At(26);Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            var rack=Pool(Y);var take=Take();
            var where=Zone.GetCell(X,Y);
            where.IsVisible=false;
            Assert.AreEqual(PeatShelfPart.Face.None,PeatShelfPart.At(Zone,X,Y));
            Assert.IsNull(Take());Assert.False(Act(rack,take.Command));
            where.IsVisible=true;
            rack.SetTag("Owned");
            Assert.IsNull(Take());Assert.False(Act(rack,take.Command));
            rack.Tags.Remove("Owned");
            Assert.NotNull(Take());At(27);
            Assert.AreEqual(0,Water(Y).Volume,"the traveler still needs the shelf");
            Assert.IsNull(Take());Assert.False(Act(rack,take.Command));
            Assert.Zero(Count("DriedPeatBrick"));
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,1));At(27);
            Assert.AreEqual(60,Water(Y).Volume);
        }

        [Test] public void RejectedTransferLeavesBrickAndNoDuplicate()
        {
            At(26);Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            var rack=Pool(Y);var take=Take();
            Pack.MaxWeight=0;Assert.True(Take().IsDisabled);
            Assert.False(Act(rack,take.Command));Pack.MaxWeight=200;
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)rack);ev.SetParameter("Command",take.Command);
                ev.SetParameter("InventoryTransaction",(object)tx);rack.FireEvent(ev);
                Assert.True(ev.Handled);Assert.IsNull(Take());
            }
            finally{ev.Release();tx.Rollback();}
            Assert.Zero(Count("DriedPeatBrick"));
            Assert.AreEqual(take.Command,Take().Command);
            Assert.True(ChooseRow(take,X,Y));
            Assert.AreEqual(1,Count("DriedPeatBrick"));
        }

        [Test] public void ReuseConnectedTilesAndLoseTheRackWhenThePoolIsRemoved()
        {
            using var flat=new FlatPixelGreyboxCatalog();
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief");
            using var relief=(System.IDisposable)System.Activator.CreateInstance(type,true);
            var paint=type.GetMethod("Paint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Tile Icon()
            {
                if(!flat.TryResolvePresentation(Zone,X,Y,out var view) || view.Remembered)return null;
                var args=new object[]{ Zone,X,Y,view,view.GroundTile,view.ForegroundTile,view.GroundDecorationTile,null };
                paint.Invoke(relief,args);
                return (Tile)args[5];
            }
            At(24);var wet=Icon();Assert.NotNull(wet);
            At(26);var ready=Icon();Assert.NotNull(ready);
            Assert.AreNotSame(wet,ready);
            Assert.AreSame(ready,Icon());
            Assert.True(MovementSystem.TryMove(Actor,Zone,0,-1));
            Assert.True(ChooseRow(Take(),X,Y));
            var bare=Icon();Assert.NotNull(bare);
            Assert.AreNotSame(ready,bare);
            Assert.AreSame(bare,Icon());
            Zone.GetCell(X,Y).IsVisible=false;Assert.AreNotSame(bare,Icon());
            Zone.GetCell(X,Y).IsVisible=true;
            Assert.True(Zone.RemoveEntity(Pool(Y)));Assert.AreNotSame(bare,Icon());
            At(27);Assert.False(Zone.TileState.HasCoating(X,Y,"bog-mire"));
        }
    }
}

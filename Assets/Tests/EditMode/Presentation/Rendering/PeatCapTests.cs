using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class PeatCapTests : FiftyWorldFixture
    {
        const int X=47,Y=17;
        const string Works=SoddenDistrictPlan.WorksZoneID;
        static int Window=>RegionalWeather.WindowTicks;
        static int Start=>2*RegionalWeather.WindowsPerSeason*Window;
        static int Year=>RegionalWeather.CycleWindows*Window;
        Entity bank;
        OverworldZoneManager world;
        HaulingContentScope scope;

        void Reach()
        {
            scope=new HaulingContentScope();
            scope.Seed(2);
            world=OverworldZoneManager.CreateDetached(scope.Factory,2,true);
            world.SetActiveZone(Works);
            // World generation may instantiate another clock. Use the live one for this walk.
            Clock=new TurnManager();
            Assert.AreSame(Clock,TurnManager.Active);
            Assert.True(Zone.TryTransferEntityTo(Actor,world.ActiveZone,X,Y-1));
            Zone=world.ActiveZone;
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells)c.IsVisible=c.Explored=true;
            bank=Zone.GetCell(X,Y).Objects.Single(o=>o.BlueprintName=="PeatBank");
        }

        [Test] public void BindOnlyIntactPeatAlongTheOldCut()
        {
            Reach();
            var colony=bank.GetPart<PeatCapPart>();
            Assert.NotNull(colony,$"Eligible {SoddenDistrict.Eligible(world,Works)}, banks {Zone.GetReadOnlyEntitiesWithPart<PeatCapPart>().Count}, interior {Zone.GetCell(X,Y).IsInterior}, seed {world.WorldSeed}");
            At(Start+Window);
            var now=RegionalWeather.Current(Zone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion);
            Assert.AreEqual(PeatCapPart.Growth.Single,colony.Stage(Zone,WorldClock.CurrentTick),
                $"tick {WorldClock.CurrentTick} window {now.Window} rain {RegionalWeather.IsRainWindow(2,BiomeType.Sodden,32)} tags {string.Join(",",bank.Tags.Keys)} props {string.Join(",",bank.Properties.Keys)}");
        }

        [TearDown] public void ClearWorks()=>scope?.Dispose();
        InventoryAction Pick()=>CellMenu(X,Y).SingleOrDefault(row=>row.Name=="PickMushroom");
        void At(int tick)=>Clock.AdvanceClock(tick-Clock.TickCount);

        [Test] public void PickJustOneFromARealPeatFaceOnceTheFirstShowerHasPassed()
        {
            Reach();
            var boards=Zone.GetCell(X,Y-1).Objects.Single(o=>o.BlueprintName=="Duckboard");
            var hp=bank.GetPart<DestructiblePart>().HP;
            var pool=Zone.GetCell(X,Y+1).Objects.Single(o=>o.BlueprintName=="MirePool").GetPart<LiquidPoolPart>();
            int water=pool.Volume;
            Assert.IsNull(Pick());
            At(Start+Window-1);Assert.IsNull(Pick());
            At(Start+Window);
            var first=Pick();Assert.NotNull(first);Assert.False(first.IsDisabled);
            Assert.That(first.Display,Does.Contain("mushroom"));
            Assert.True(ChooseRow(first,X,Y));Assert.IsNull(Pick());Assert.False(Act(bank,first.Command));
            var food=Pack.Objects.Single(o=>o.BlueprintName=="Mushroom");
            Assert.NotNull(food.GetPart<FoodPart>());
            Assert.AreEqual("RoastedMushroom",food.GetPart<CookablePart>().Into);
            At(Start+5*Window);
            Assert.NotNull(Pick(),"a second mushroom after more rain");
            Assert.False(Act(bank,first.Command),"the first quote was spent");
            Assert.True(ChooseRow(Pick(),X,Y));Assert.IsNull(Pick());
            Assert.AreEqual(2,Pack.Objects.Where(o=>o.BlueprintName=="Mushroom").Sum(o=>o.GetPart<StackerPart>().StackCount));
            Assert.AreEqual(hp,bank.GetPart<DestructiblePart>().HP);
            Assert.True(Zone.GetCell(X,Y).BlocksMovement());
            Assert.AreSame(boards,Zone.GetCell(X,Y-1).Objects.Single(o=>o.BlueprintName=="Duckboard"));
            Assert.AreEqual(water,pool.Volume);
            Assert.True(CellMenu(X,Y).Any(r=>r.Command=="Break"));
            world.UnloadZone(Works);Assert.AreSame(Zone,world.GetZone(Works));world.SetActiveZone(Zone);
            Assert.IsNull(Pick());
            At(Start+Year+10*Window);
            Assert.False(Act(bank,first.Command));
            Assert.True(ChooseRow(Pick(),X,Y));Assert.IsNull(Pick(),"next year this face has a single cap");
        }

        [Test] public void FullPackHiddenOrDamagedBankAndMissedSeasonNeverSpendThePatch()
        {
            Reach();At(Start+Window);
            var row=Pick();Assert.NotNull(row);
            Pack.MaxWeight=0;Assert.True(Pick().IsDisabled);
            Assert.False(Act(bank,row.Command));Pack.MaxWeight=200;
            Zone.GetCell(X,Y).IsVisible=false;Assert.False(Act(bank,row.Command));
            Zone.GetCell(X,Y).IsVisible=true;
            var heat=bank.GetPart<ThermalPart>();
            heat.Temperature=600;Assert.IsNull(Pick());Assert.False(Act(bank,row.Command));heat.Temperature=22;
            var body=bank.GetPart<DestructiblePart>();body.HP--;Assert.IsNull(Pick());body.HP++;
            Assert.NotNull(Pick());
            At(Start+RegionalWeather.WindowsPerSeason*Window);
            Assert.IsNull(Pick());Assert.False(Act(bank,row.Command));
            At(Start+Year*5+10*Window);
            Assert.IsFalse(Act(bank,row.Command));Assert.NotNull(Pick());
            Assert.True(Zone.RemoveEntity(bank));Assert.IsNull(Pick());
            Assert.IsFalse(Act(bank,row.Command));Assert.IsFalse(Pack.Objects.Any(o=>o.BlueprintName=="Mushroom"));
        }

        [Test] public void InterruptedPickPreservesAnExistingStackAndUnspentFood()
        {
            Reach();At(Start+Window);
            var first=Pick();Assert.NotNull(first);
            var held=Carry("Mushroom");var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)bank);ev.SetParameter("Command",first.Command);
                ev.SetParameter("InventoryTransaction",(object)tx);bank.FireEvent(ev);
                Assert.True(ev.Handled);Assert.IsNull(Pick());
            }
            finally{ev.Release();tx.Rollback();}
            Assert.AreSame(held,Pack.Objects.Single(o=>o.BlueprintName=="Mushroom"));
            Assert.AreEqual(1,held.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(first.Command,Pick().Command);
        }

        [Test] public void ShowOnlyTheVisibleLivingBankAndReuseEachGrowthStage()
        {
            Reach();
            using var flat=new FlatPixelGreyboxCatalog();
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief");
            using var relief=(System.IDisposable)System.Activator.CreateInstance(type,true);
            var paint=type.GetMethod("Paint", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Tile Face(int x=X)
            {
                if(!flat.TryResolvePresentation(Zone,x,Y,out var view) || view.Remembered)return null;
                var ground=view.GroundTile;var front=view.ForegroundTile;var detail=view.GroundDecorationTile;
                var args=new object[]{ Zone,x,Y,view,ground,front,detail,null };
                paint.Invoke(relief,args);
                return (Tile)args[5];
            }
            var early=Face();var plain=Face(X+1);
            At(Start-Window);var dry=Face();Assert.AreNotSame(early,dry);
            At(Start);var pins=Face();Assert.AreNotSame(pins,dry);
            At(Start+Window);var first=Face();Assert.AreNotSame(pins,first);
            Assert.AreSame(first,Face());
            At(Start+5*Window);var pair=Face();Assert.AreNotSame(first,pair);
            Assert.AreSame(plain,Face(X+1));
            Assert.True(ChooseRow(Pick(),X,Y));Assert.AreNotSame(pair,Face());
            Assert.True(ChooseRow(Pick(),X,Y));var picked=Face();Assert.AreNotSame(first,picked);
            Zone.GetCell(X,Y).IsVisible=false;Assert.AreNotSame(picked,Face());
            Zone.GetCell(X,Y).IsVisible=true;Assert.True(Zone.RemoveEntity(bank));
            Assert.AreNotSame(picked,Face());
        }
    }
}

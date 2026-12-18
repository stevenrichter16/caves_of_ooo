using CavesOfOoo.Data;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class RiverClayShelfTests : FiftyWorldFixture
    {
        const int X=46,Y=20;
        const string Hand="Harvest", Whole="LiftRiverSpoil";
        static int Span => RegionalWeather.WindowTicks*RegionalWeather.WindowsPerSeason;
        OverworldZoneManager world;
        Entity river;
        EntityFactory previous;
        [SetUp] public void SetForge()
        {
            previous=ForgePart.Factory;
            ForgePart.Factory=Factory;
            MaterialProcessRegistry.ResetForTests();
        }
        [TearDown] public void ResetForge()
        {
            ForgePart.Factory=previous;
            MaterialProcessRegistry.ResetForTests();
        }
        LiquidPoolPart Pool => river.GetPart<LiquidPoolPart>();
        void Enter()
        {
            world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(WorldMap.StartingZoneID);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            foreach(var c in Zone.Cells) c.IsVisible=c.Explored=true;
            Assert.True(Zone.AddEntity(Actor,X,Y-1));
            river=Zone.GetCell(X,Y).Objects.Single(o=>o.BlueprintName=="WaterPuddle");
            Assert.True(river.HasTag("FlowsEast"));
        }
        InventoryAction[] Choices()=>CellMenu(X,Y).Where(a=>a.Command==Whole||a.Command==Hand).ToArray();
        void HighSun() => Clock.AdvanceClock(Span);
        [Test] public void PickingByHandKeepsTheRealWaterAndDoesNotRefillAnotherSupply()
        {
            Enter();
            int water=Pool.Volume;
            var separate=Zone.GetReadOnlyEntitiesWithPart<SillSettlingDepositPart>().Single().GetPart<HarvestablePart>();
            separate.Harvested=true;
            Assert.IsEmpty(Choices());
            HighSun();
            Assert.AreEqual(2,Choices().Length);
            Assert.True(ChooseRow(Choices().Single(a=>a.Command==Hand),X,Y));
            Assert.AreEqual(1,Count("FireClay"));
            Assert.AreEqual(0,Count("DryClaySpoil"));
            Assert.IsEmpty(Choices()); Assert.IsFalse(Act(river,Whole));
            Assert.AreEqual(water,Pool.Volume);
            Assert.True(separate.Harvested);
            var flask=Flask(0);
            Assert.True(Act(flask,Choice(flask,"FillLiquidVessel|"+Id(river)+"|")));
            Assert.Less(Pool.Volume,water);
            Clock.AdvanceClock(4*Span);
            world.UnloadZone(WorldMap.StartingZoneID);
            Assert.AreSame(Zone,world.GetZone(WorldMap.StartingZoneID));
            Assert.IsEmpty(Choices());
        }

        [Test] public void AHeavierLoadCanBeSievedLaterInAnotherSeason()
        {
            Enter();HighSun();
            Assert.AreEqual(2,Choices().Length);
            Assert.True(ChooseRow(Choices().Single(a=>a.Command==Whole),X,Y));
            Assert.IsFalse(Act(river,Hand));
            var packet=Pack.Objects.Single(o=>o.BlueprintName=="DryClaySpoil");
            Assert.AreEqual(3,HandlingService.GetWeight(packet));
            Assert.False(Actions(packet).Any(a=>a.Name=="screen_size_grades"&&!a.IsDisabled));
            Clock.AdvanceClock(Span);
            var sieve=Carry("HandSieve");
            int weight=Pack.GetCarriedWeight();
            string screen=Choice(packet,"MaterialProcess|screen_size_grades|");
            Assert.True(Act(packet,screen));Assert.IsFalse(Act(packet,screen));
            Assert.AreEqual(0,Count("DryClaySpoil"));Assert.AreEqual(2,Count("FireClay"));
            Assert.AreEqual(1,Count("CoarseGrit"));Assert.AreEqual(weight,Pack.GetCarriedWeight());
            CollectionAssert.Contains(Pack.Objects,sieve);
        }

        [Test] public void RecheckTheWaterVisibilityAndWeatherAtTheMomentOfGathering()
        {
            Enter();HighSun();
            Assert.AreEqual(2,Choices().Length);
            var here=Zone.GetCell(X,Y);var shore=Zone.GetCell(X,Y-1);
            here.IsVisible=false;Assert.False(Act(river,Hand));here.IsVisible=true;
            shore.IsVisible=false;Assert.False(Act(river,Whole));shore.IsVisible=true;
            int volume=Pool.Volume;
            Pool.Volume=0;Assert.IsEmpty(Choices());Assert.False(Act(river,Hand));Pool.Volume=volume;
            Pool.LiquidId="mire";Assert.False(Act(river,Whole));Pool.LiquidId="water";
            int wet=RegionalWeather.NextRainWindow(65,BiomeType.Spread,RegionalWeather.WindowsPerSeason);
            Assert.Less(wet,2*RegionalWeather.WindowsPerSeason);
            Clock.AdvanceClock(wet*RegionalWeather.WindowTicks-Clock.TickCount);
            Assert.IsEmpty(Choices());Assert.False(Act(river,Hand));Assert.False(Act(river,Whole));
            Clock.AdvanceClock(RegionalWeather.WindowTicks);
            Assert.AreEqual(2,Choices().Length);
            Clock.AdvanceClock(Span);Assert.IsEmpty(Choices());
        }

        [Test] public void HeavyPacketStaysAtTheSourceWhenThePackCannotFitIt()
        {
            Enter();HighSun();
            Pack.MaxWeight=Pack.GetCarriedWeight()+1;
            var packet=Choices().Single(row=>row.Command==Whole);
            Assert.That(packet.Hint,Does.Contain("Free 2 lb"));
            Assert.True(ChooseRow(packet,X,Y));
            Assert.False(Pack.Objects.Any(o=>o.BlueprintName=="DryClaySpoil"));
            Assert.AreEqual(1,Count("DryClaySpoil"));
            Assert.AreEqual(1,Zone.GetCell(X,Y).Objects.Count(o=>o.BlueprintName=="DryClaySpoil"));
            Assert.IsEmpty(Choices());
            using var art=new FlatPixelGreyboxCatalog();
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var view));
            Assert.AreEqual("DryClaySpoil",view.Owner.BlueprintName);
            Assert.True(view.NativeForeground);
            Assert.AreEqual(FlatPixelGreyboxGround.Water,view.GroundKind);
        }

        [TestCase(false, "make_tonic_flask","TonicFlask",4)]
        [TestCase(true, "make_clay_flask","ClayFlask",12)]
        public void ResultCanBeFiredBesideTheExistingSillForge(bool heavy,string recipe,string output,int capacity)
        {
            Enter(); HighSun();
            Assert.True(Act(river,heavy ? Whole : Hand));
            if(heavy)
            {
                Carry("HandSieve");
                var packet=Pack.Objects.Single(o=>o.BlueprintName=="DryClaySpoil");
                Assert.True(Act(packet,Choice(packet,"MaterialProcess|screen_size_grades|")));
                using var art=new FlatPixelHarvestProductsCatalog();
                Assert.True(art.TryResolve(Pack.Objects.Single(o=>o.BlueprintName=="CoarseGrit"),out _));
            }
            var clay=Pack.Objects.First(o=>o.BlueprintName=="FireClay");
            Assert.False(Act(clay,"PrepareRecipe|"+recipe));
            Assert.True(Zone.RemoveEntity(Actor));
            var forge=Zone.GetReadOnlyEntitiesWithPart<ForgePart>().Select(o=>Zone.GetEntityCell(o))
                .OrderByDescending(c=>c.Y).First();
            Assert.True(Zone.AddEntity(Actor,forge.X+1,forge.Y));
            Assert.True(ForgePart.IsNearForge(Actor,Zone), $"Forge at {forge.X},{forge.Y} should be open.");
            Assert.True(Act(clay,"PrepareRecipe|"+recipe));
            Assert.AreEqual(capacity,Pack.Objects.Single(o=>o.BlueprintName==output).GetPart<LiquidVesselPart>().Capacity);
            Assert.AreEqual(0,Count("FireClay"));
        }

        [Test] public void ShallowPocketRespondsToItsOwnWaterAndSilverSand()
        {
            Enter(); using var art=new FlatPixelGreyboxCatalog();
            var inlet=Zone.GetCell(42,18);
            Assert.True(Zone.RemoveEntity(Actor));
            Assert.True(Zone.AddEntity(Actor,42,17));
            UnityEngine.Tilemaps.Tile Pocket()
            {
                Assert.True(art.TryResolvePresentation(Zone,42,18,out var view));
                Assert.True(view.NativeForeground);
                Assert.AreEqual("Sill shallows",view.ForegroundTile.sprite.texture.name);
                return view.ForegroundTile;
            }
            var water=Pocket();
            HighSun();Assert.AreSame(water,Pocket());
            var flask=Flask(0);
            var pool=inlet.Occupants.Single(e=>e.HasPart<LiquidPoolPart>());
            Assert.True(Act(flask,Choice(flask,"FillLiquidVessel|"+Id(pool)+"|")));
            var sand=Pocket();Assert.AreNotSame(water,sand);
            Assert.True(ChooseRow(CellMenu(42,18).Single(row=>row.Command==Hand),42,18));
            var dug=Pocket();Assert.AreNotSame(water,dug);Assert.AreNotSame(sand,dug);
            Clock.AdvanceClock(4*Span);Assert.AreSame(dug,Pocket());
            Assert.IsFalse(river.GetPart<HarvestablePart>().Harvested);
        }

        [Test] public void CancellingTheHarvestRestoresTheActualPatch()
        {
            Enter(); HighSun();
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)river);ev.SetParameter("Command",Whole);
                ev.SetParameter("InventoryTransaction",(object)tx);
                river.FireEvent(ev);
                Assert.True(ev.Handled);Assert.AreEqual(1,Count("DryClaySpoil"));Assert.IsEmpty(Choices());
            }
            finally {ev.Release();tx.Rollback();}
            Assert.AreEqual(0,Count("DryClaySpoil"));Assert.AreEqual(2,Choices().Length);
        }

        [Test] public void SameRiverHasDifferentBanksWithNoUnseenExposure()
        {
            Enter();using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw(int x)
            {
                Assert.True(art.TryResolvePresentation(Zone,x,Y,out var view));
                Assert.AreEqual(FlatPixelGreyboxGround.Water,view.GroundKind);
                Assert.IsTrue(view.LocalGround);
                return view.GroundTile;
            }
            var wet=Draw(X);var edge=Draw(X-1);var far=Draw(X-3);
            HighSun();
            var low=Draw(X);Assert.AreNotSame(wet,low);
            Assert.AreNotSame(edge,Draw(X-1));Assert.AreSame(far,Draw(X-3));Assert.AreSame(low,Draw(X));
            Zone.GetCell(X,Y).IsVisible=false;
            Assert.AreSame(far,Draw(X-1));
            if(art.TryResolvePresentation(Zone,X,Y,out var hidden)) Assert.AreNotSame(low,hidden.GroundTile);
            Zone.GetCell(X,Y).IsVisible=true;
            Assert.True(Act(river,Hand));var dug=Draw(X);Assert.AreNotSame(low,dug);
            Assert.AreSame(dug.sprite.texture,low.sprite.texture);
            Assert.True(Zone.RemoveEntity(river));
            if(art.TryResolvePresentation(Zone,X,Y,out var cleared)) Assert.AreNotSame(dug,cleared.GroundTile);
            Assert.AreSame(far.sprite.texture,Draw(X-1).sprite.texture);
            Assert.AreEqual(3*16,Draw(X-1).sprite.rect.x,"Removal exposes a new dry bank to the east.");
        }
    }
}

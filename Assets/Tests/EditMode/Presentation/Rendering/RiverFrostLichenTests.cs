using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class RiverFrostLichenTests : NaturalLiquidFreezeReviewFixture
    {
        const int X=46, Y=20, Season=RegionalWeather.WindowsPerSeason*RegionalWeather.WindowTicks;
        Entity river;
        LiquidPoolPart Water => river.GetPart<LiquidPoolPart>();
        InventoryAction[] Picks() => CellMenu(X,Y).Where(a=>a.Name=="PickFrostLichen").ToArray();
        InventoryAction Pick()
        {
            var rows=Picks();
            Assert.AreEqual(1,rows.Length,"One patch should appear in the river menu.");
            return rows[0];
        }

        [SetUp] public void Enter()
        {
            var world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(WorldMap.StartingZoneID);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            foreach(var cell in Zone.Cells) cell.IsVisible=cell.Explored=true;
            Assert.True(Zone.AddEntity(Actor,X,Y-1));
            river=Zone.GetCell(X,Y).Objects.Single(o=>o.BlueprintName=="WaterPuddle");
        }

        [Test] public void DugClayStillSupportsOneAnnualPickingWithNoCatchUp()
        {
            Assert.IsEmpty(Picks());
            int water=Water.Volume;
            Clock.AdvanceClock(Season);
            Assert.True(Act(river,"Harvest"));
            Assert.IsEmpty(Picks());
            Clock.AdvanceClock(Season);Assert.IsEmpty(Picks());
            Clock.AdvanceClock(Season);
            var row=Pick();
            Assert.True(ChooseRow(row,X,Y));Assert.IsEmpty(Picks());
            Assert.False(Act(river,row.Command));
            Assert.AreEqual(water,Water.Volume);
            Assert.AreEqual(1,Count("FireClay"));Assert.AreEqual(1,Count("FrostLichen"));
            Clock.AdvanceClock(RegionalWeather.WindowTicks*9);Assert.IsEmpty(Picks());
            Clock.AdvanceClock(Season*2);Assert.IsEmpty(Picks());Assert.False(Act(river,"Harvest"));
            Clock.AdvanceClock(Season*10);
            Assert.False(Act(river,row.Command));
            Assert.True(Act(river,Pick().Command));Assert.IsEmpty(Picks());
            Assert.AreEqual(2,Count("FrostLichen"));Assert.AreEqual(water,Water.Volume);
        }

        [Test] public void KeepTheReagentIntoSpringAndFreezeRealWaterOnce()
        {
            Clock.AdvanceClock(Season*3);
            int water=Water.Volume;
            Assert.True(Act(river,Pick().Command));
            Assert.False(river.GetPart<HarvestablePart>().Harvested);
            Assert.False(Zone.TileState.HasCoating(X,Y,"ice"));
            Clock.AdvanceClock(Season);
            var item=Pack.Objects.Single(o=>o.BlueprintName=="FrostLichen");
            Assert.AreEqual("cold:2",item.GetPart<ReagentPart>().PropertiesRaw);
            var key=Choice(item,"MaterialField|Freeze|",a=>a.Command.Split('|')[5]=="46"&&a.Command.Split('|')[6]=="20");
            Assert.True(Act(item,key));Assert.False(Act(item,key));
            Assert.True(Zone.TileState.HasCoating(X,Y,"ice"));
            Assert.AreEqual(0,Count("FrostLichen"));Assert.AreEqual(water,Water.Volume);
        }

        [Test] public void AStaleMenuCannotTakeFromAChangedOrUnseenBank()
        {
            Clock.AdvanceClock(Season*3);
            string key=Pick().Command;
            var shore=Zone.GetCell(X,Y-1);var cell=Zone.GetCell(X,Y);
            shore.IsVisible=false;Assert.False(Act(river,key));shore.IsVisible=true;
            cell.IsVisible=false;Assert.False(Act(river,key));cell.IsVisible=true;
            int volume=Water.Volume;
            Water.Volume=0;Assert.False(Act(river,key));Water.Volume=volume;
            Water.LiquidId="mire";Assert.False(Act(river,key));Water.LiquidId="water";
            Zone.TileState.WriteCoating(X,Y,"ice",4);Assert.False(Act(river,key));
            Clock.AdvanceClock(Season);Assert.False(Act(river,key));Assert.AreEqual(0,Count("FrostLichen"));
        }

        [Test] public void CancelAndRecoverTheSamePlant()
        {
            Clock.AdvanceClock(Season*3);
            var key=Pick().Command;
            var tx=new InventoryTransaction();
            var ev=GameEvent.New("InventoryAction");
            try
            {
                ev.SetParameter("Actor",(object)Actor);ev.SetParameter("Zone",(object)Zone);
                ev.SetParameter("Item",(object)river);ev.SetParameter("Command",key);
                ev.SetParameter("InventoryTransaction",(object)tx);river.FireEvent(ev);
                Assert.True(ev.Handled);Assert.AreEqual(1,Count("FrostLichen"));Assert.IsEmpty(Picks());
            }
            finally {ev.Release();tx.Rollback();}
            Assert.AreEqual(0,Count("FrostLichen"));Assert.AreEqual(key,Pick().Command);
        }

        [TestCase(false)] [TestCase(true)]
        public void ASecondRainOpensBudsOnlyOnAnIntactPlant(bool early)
        {
            Clock.AdvanceClock(7*Season);
            var buds=Pick();
            Assert.That(buds.Hint,Does.Contain("buds"));
            using var art=new FlatPixelGreyboxCatalog();
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var budding));
            if(early)Assert.True(Act(river,buds.Command));
            const int start=7*RegionalWeather.WindowsPerSeason;
            int first=RegionalWeather.NextRainWindow(65,BiomeType.Spread,start);
            int second=RegionalWeather.NextRainWindow(65,BiomeType.Spread,first+1);
            Clock.AdvanceClock(second*RegionalWeather.WindowTicks-Clock.TickCount);
            if(!early) Assert.AreEqual(buds.Command,Pick().Command);
            Clock.AdvanceClock(RegionalWeather.WindowTicks);
            Assert.False(Act(river,buds.Command));
            if(early)
            {
                Assert.IsEmpty(Picks());Assert.AreEqual(1,Count("FrostLichen"));
                return;
            }
            var flower=Pick();
            Assert.That(flower.Display,Does.Contain("2 here"));
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var bloom));
            Assert.AreNotSame(budding.GroundTile,bloom.GroundTile);
            Assert.True(ChooseRow(flower,X,Y));
            Assert.False(Act(river,flower.Command));
            var last=Pick();
            Assert.That(last.Display,Does.Not.Contain("2 here"));
            Assert.True(ChooseRow(last,X,Y));Assert.IsEmpty(Picks());
            Assert.AreEqual(2,Count("FrostLichen"));
        }

        [Test] public void FullPackLeavesOneFrondAndTheBankAlone()
        {
            Clock.AdvanceClock(3*Season);
            string key=Pick().Command;
            Pack.MaxWeight=Pack.GetCarriedWeight();
            Assert.True(Pick().IsDisabled);Assert.False(Act(river,key));
            Assert.AreEqual(0,Count("FrostLichen"));
            Pack.MaxWeight++;
            Assert.True(Act(river,key));Assert.IsEmpty(Picks());
        }

        [TestCase(false)] [TestCase(true)]
        public void TheRealRiverReturnsWithoutGrowingBackThePickedFrond(bool fire)
        {
            Clock.AdvanceClock(Season*3);
            var cell=Zone.GetCell(X,Y);
            int remaining=Water.Volume-7;
            Water.Volume=remaining;
            Assert.True(Act(river,Pick().Command));
            using var art=new FlatPixelGreyboxCatalog();
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var cut));
            ZoneTileStateSystem.ApplyColdToTile(Zone,X,Y,Actor,"WinterTest");
            ZoneTileStateSystem.ResolveAfterAbility(Zone,Actor);
            Assert.True(Zone.TileState.HasCoating(X,Y,"ice"));Assert.IsEmpty(Picks());
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var ice));
            Assert.True(ice.LocalGround);Assert.AreEqual(FlatPixelGreyboxGround.Water,ice.GroundKind);
            Assert.AreNotSame(cut.GroundTile,ice.GroundTile);
            if(fire)
            {
                ZoneTileStateSystem.ApplyFireToTile(Zone,X,Y,Actor,"WinterTest");
                ZoneTileStateSystem.ResolveAfterAbility(Zone,Actor);
            }
            for(int step=0;step<5;step++)ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.False(Zone.TileState.HasCoating(X,Y,"ice"));
            Assert.True(Zone.TileState.HasCoating(X,Y,"water"));
            Assert.AreEqual(ZoneTileState.Permanent,Zone.TileState.Get(X,Y).Coatings.Single().Turns);
            Assert.AreEqual(remaining,Water.Volume);Assert.IsEmpty(Picks());
            Assert.True(art.TryResolvePresentation(Zone,X,Y,out var thaw));
            Assert.AreSame(cut.GroundTile,thaw.GroundTile);
            Assert.That(WorldInteractionSystem.DescribeCell(cell),Does.Contain("river"));
            Clock.AdvanceClock(Season*4);Assert.IsNotEmpty(Picks());
        }

        [TestCase("cleared")] [TestCase("drained")] [TestCase("removed")] [TestCase("temporary")] [TestCase("changed")]
        public void NoWaterAppearsWithoutTheOriginalRiver(string reason)
        {
            if(reason=="temporary")
            {
                Zone.TileState.Clear(X,Y);
                Zone.TileState.WriteCoating(X,Y,"water",8);
            }
            ZoneTileStateSystem.ApplyColdToTile(Zone,X,Y,Actor,"WinterTest");
            ZoneTileStateSystem.ResolveAfterAbility(Zone,Actor);
            Assert.True(Zone.TileState.HasCoating(X,Y,"ice"));
            if(reason=="cleared")Zone.TileState.Clear(X,Y);
            if(reason=="drained")Water.Volume=0;
            if(reason=="removed")Assert.True(Zone.RemoveEntity(river));
            if(reason=="changed")Water.LiquidId="mire";
            for(int step=0;step<5;step++)ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            Assert.False(Zone.TileState.HasCoating(X,Y,"ice"));
            Assert.False(Zone.TileState.HasCoating(X,Y,"water"));
        }

        [Test] public void PickingMarksOnlyTheConnectedReachEvenWithAnOldMenu()
        {
            Clock.AdvanceClock(3*Season);
            var key=Pick().Command;
            var previous=ZoneRenderHooks.CellDirtyCallback;
            var marked=new System.Collections.Generic.List<int>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,source)=>
                {
                    if(source=="River edge"){Assert.AreEqual(Y,y);marked.Add(x);}
                };
                Assert.True(Act(river,key));Assert.False(Act(river,key));
                CollectionAssert.AreEqual(new[]{X-1,X,X+1},marked);
                var owner=river.Parts.OfType<IMarksActionCells>().Single();
                Assert.True(owner.OwnsInventoryReceipt(key));
                Assert.False(owner.OwnsInventoryReceipt("Harvest"));
                Assert.False(owner.OwnsInventoryReceipt("Examine"));
            }
            finally {ZoneRenderHooks.CellDirtyCallback=previous;}
        }

        [Test] public void LiveFrondsAndCutStemsUseOnlyTheVisibleBank()
        {
            using var art=new FlatPixelGreyboxCatalog();
            UnityEngine.Tilemaps.Tile Draw(int x)
            {
                Assert.True(art.TryResolvePresentation(Zone,x,Y,out var view));
                Assert.AreEqual(FlatPixelGreyboxGround.Water,view.GroundKind);
                return view.GroundTile;
            }
            var wet=Draw(X);var side=Draw(X-1);var far=Draw(X-3);
            Clock.AdvanceClock(Season*3);
            var full=Draw(X);
            Assert.AreNotSame(wet,full);Assert.AreNotSame(side,Draw(X-1));Assert.AreSame(far,Draw(X-3));
            Zone.GetCell(X,Y).IsVisible=false;Assert.AreSame(far,Draw(X-1));Zone.GetCell(X,Y).IsVisible=true;
            Assert.True(Act(river,Pick().Command));
            var cut=Draw(X);Assert.AreNotSame(full,cut);Assert.AreNotSame(wet,cut);
            Assert.AreSame(full.sprite.texture,cut.sprite.texture);
            Clock.AdvanceClock(Season);Assert.AreSame(wet,Draw(X));
        }
    }
}

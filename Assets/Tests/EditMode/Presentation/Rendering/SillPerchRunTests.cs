using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SillPerchRunTests : NaturalLiquidFreezeReviewFixture
    {
        const int X=46, Y=20, Season=RegionalWeather.WindowsPerSeason*RegionalWeather.WindowTicks;
        Entity River(int x=X) => Zone.GetCell(x,Y).Objects.Single(o=>o.BlueprintName=="WaterPuddle");
        InventoryAction[] Casts(Entity net) => Actions(net).Where(a=>a.Name=="CastNet").ToArray();
        InventoryAction[] Places(Entity kit) => Actions(kit).Where(a=>a.Name=="SetDownFixture"&&!a.IsDisabled).ToArray();

        [SetUp] public void Sill()
        {
            PackableFixtureRegistry.ResetForTests();
            var world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=world.GetZone(WorldMap.StartingZoneID);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            foreach(var cell in Zone.Cells) cell.IsVisible=cell.Explored=true;
            Assert.True(Zone.AddEntity(Actor,X,Y-1));
            Pack.MaxWeight=400;
        }

        [TearDown] public void Reset() => PackableFixtureRegistry.ResetForTests();

        FishTrapPart Stand(string kind="WovenFishTrap")
        {
            var kit=Carry(kind);
            var row=Places(kit).Single(a=>a.Display.StartsWith("set down east"));
            Assert.True(Act(kit,row.Command));
            return kit.GetPart<FishTrapPart>();
        }

        [Test] public void TwoBanksOneBudgetAndNoRerollAtTheSeasonBoundary()
        {
            var net=Carry("KnotflaxCastNet");
            var cast=Casts(net).Single();
            Assert.AreEqual("cast net for lake perch",cast.Display);
            Assert.That(cast.Hint,Does.Contain("next Flourishing").And.Not.Contain("a day"));
            Assert.AreEqual(cast.Command,CellMenu(X,Y).Single(a=>a.Name=="CastNet").Command);
            Assert.True(Act(net,cast.Command));
            Assert.AreEqual(1,Count("LakePerch"));
            var stock=River().GetPart<FishStockPart>();
            Assert.AreEqual(stock.Capacity-1,stock.Available);
            Assert.True(FishPond.TryFind(Zone,X-5,Y-1,out var holder));
            Assert.AreSame(River(),holder);
            Assert.True(Casts(net).Single().IsDisabled);
            Clock.AdvanceClock(Season);
            Assert.IsEmpty(Casts(net));Assert.False(Act(net,cast.Command));
            Assert.AreSame(stock,River().GetPart<FishStockPart>());
            Clock.AdvanceClock(Season*3);
            Assert.True(FishPond.TryFind(Zone,X+5,Y-1,out holder));
            Assert.AreSame(River(),holder);
            Assert.False(Casts(net).Single().IsDisabled);
        }

        [TestCase("WovenFishTrap")][TestCase("CampFishTrap")]
        public void NetsAndTrapsShareTheWaterAndOnlyTheTrapWorksAfterACast(string kind)
        {
            var trap=Stand(kind);
            var net=Carry("KnotflaxCastNet");
            Assert.True(Act(net,Casts(net).Single().Command));
            var stock=River().GetPart<FishStockPart>();
            Clock.AdvanceClock(FishTrapPart.CatchTicks);
            Assert.AreEqual(1,trap.Reconcile(Zone,WorldClock.CurrentTick));
            Assert.AreEqual(stock.Capacity-2,stock.Available);
            Assert.AreEqual(0,trap.Reconcile(Zone,WorldClock.CurrentTick));
            CollectionAssert.AreEqual(new[]{"LakePerch"},trap.CaughtSpecies);
        }

        [Test] public void AnUnattendedTrapKeepsOneThroughHighSunAndOnlyResumesWhenTheFishReturn()
        {
            var trap=Stand();
            Assert.AreEqual(1,trap.HeldNow(Zone,Season+FishTrapPart.CatchTicks));
            Assert.AreEqual(1,trap.HeldNow(Zone,4*Season));
            Assert.AreEqual(0,trap.Held);
            Assert.AreEqual(1,trap.Reconcile(Zone,Season*3));
            Assert.AreEqual(Season-FishTrapPart.CatchTicks,trap.Progress);
            Assert.AreEqual(1,trap.HeldNow(Zone,Season*4+2*FishTrapPart.CatchTicks-Season-1));
            Assert.AreEqual(2,trap.HeldNow(Zone,Season*4+2*FishTrapPart.CatchTicks-Season));
            Assert.AreEqual(2,trap.HeldNow(Zone,int.MaxValue));
        }

        [Test] public void OnlyTheOpenShoreDuringTheRunAdmitsAFishingKit()
        {
            Assert.IsEmpty(Places(Carry("CampBox")));
            var kit=Carry("WovenFishTrap");
            var before=Places(kit);
            Assert.IsNotEmpty(before);
            Assert.True(before.All(a=>a.Display.StartsWith("set down east")||a.Display.StartsWith("set down west")));
            Clock.AdvanceClock(Season);
            Assert.IsEmpty(Places(kit));Assert.False(Act(kit,before.First().Command));
        }

        [Test] public void TheSpreadDoesNotWarnOfADiveThatOnlyTheStumpAndBeatingCanSpawn()
        {
            var old = NarrativeStatePart.Current;
            try
            {
                NarrativeStatePart.Current=new NarrativeStatePart();
                NarrativeStatePart.Current.SetFact(UrquPressure.StoryFact,1);
                MessageLog.Clear();
                Stand();
                StringAssert.DoesNotContain("sky-sari dives",string.Join(" ",MessageLog.GetRecent(5)));
            }
            finally { NarrativeStatePart.Current=old; }
        }

        [Test] public void EmptyAndReadyBasketsShowDifferentArtWithoutTakingTheFish()
        {
            var trap=Stand();
            var cell=Zone.GetEntityCell(trap.ParentEntity);
            using var art=new CavesOfOoo.Rendering.FlatPixelFallbackCatalog();
            Assert.True(art.TryResolve(Zone,cell.X,cell.Y,out var empty));
            Clock.AdvanceClock(FishTrapPart.CatchTicks);
            Assert.True(art.TryResolve(Zone,cell.X,cell.Y,out var ready));
            Assert.AreNotSame(empty.ForegroundTile,ready.ForegroundTile);
            Assert.AreEqual(0,trap.Held);
            Assert.IsNull(River().GetPart<FishStockPart>());
            Assert.True(Act(trap.ParentEntity,"TakeTrapFish"));
            Assert.True(art.TryResolve(Zone,cell.X,cell.Y,out var taken));
            Assert.AreSame(empty.ForegroundTile,taken.ForegroundTile);
        }

        [Test] public void TideOfFishStopsAtIceEvenIfTheSameOwnerStillHasWater()
        {
            var lichen=Carry("FrostLichen");
            var key=Choice(lichen,"MaterialField|Freeze|",a=>a.Command.Split('|')[5]=="46"&&a.Command.Split('|')[6]=="20");
            Assert.True(Act(lichen,key));
            Assert.IsNull(FishPond.PoolAt(Zone,X,Y));
            Assert.AreSame(River(),FishPond.StructuralAt(Zone,X,Y));
            Assert.True(FishPond.TryFind(Zone,X+4,Y-1,out var owner));
            Assert.AreSame(River(),owner);
            StringAssert.DoesNotContain("perch",CellStatusReadout.GroundLine(Zone,Zone.GetCell(X,Y))??"");
        }

        [Test] public void AReplacementPuddleDoesNotInheritTheRun()
        {
            var original=River();
            Assert.True(Zone.RemoveEntity(original));
            var replacement=Factory.CreateEntity("WaterPuddle");
            Assert.True(Zone.AddEntity(replacement,X,Y));
            Assert.IsNull(FishPond.PoolAt(Zone,X,Y));
            Assert.IsEmpty(Casts(Carry("KnotflaxCastNet")));
            Assert.False(FishPond.TryFind(Zone,X+3,Y-1,out _));
        }

        [Test] public void NoSupplyNoRingsAndAHiddenCellNeverNamesFish()
        {
            var cell=Zone.GetCell(X,Y);
            StringAssert.Contains("perch",CellStatusReadout.GroundLine(Zone,cell));
            cell.IsVisible=false;
            StringAssert.DoesNotContain("perch",CellStatusReadout.GroundLine(Zone,cell)??"");
            cell.IsVisible=true;
            var stock=FishStockPart.For(Zone,River(),WorldClock.CurrentTick);
            stock.Available=0;
            StringAssert.Contains("quiet",CellStatusReadout.GroundLine(Zone,cell));
            Assert.True(Casts(Carry("KnotflaxCastNet")).Single().IsDisabled);
        }

        [Test] public void VisibilityAndWaterConditionLimitMarksAndActionsWithoutSplittingStock()
        {
            const System.Reflection.BindingFlags hidden=System.Reflection.BindingFlags.NonPublic;
            var activity=typeof(FishPond).GetNestedType("Activity",hidden);
            var fill=typeof(FishPond).GetMethod("FillShoreMarks",hidden|System.Reflection.BindingFlags.Static);
            var marks=(System.Collections.IDictionary)System.Activator.CreateInstance(
                typeof(Dictionary<,>).MakeGenericType(typeof(Cell),activity));
            void Refresh()=>fill.Invoke(null,new object[]{Zone,Zone.GetEntityCell(Actor),WorldClock.CurrentTick,marks});
            Refresh();Assert.GreaterOrEqual(marks.Count,3);
            foreach(var at in marks.Keys.Cast<Cell>().ToArray()) at.IsVisible=false;
            Refresh();Assert.True(marks.Keys.Cast<Cell>().All(c=>c.IsVisible));
            for(int x=X-1;x<=X+1;x++) River(x).GetPart<LiquidPoolPart>().Volume=0;
            Assert.IsEmpty(Casts(Carry("KnotflaxCastNet")));
            Assert.True(FishPond.TryFind(Zone,X+4,Y-1,out var anchor));
            Assert.AreSame(River(),anchor);
            Assert.IsNull(FishPond.PoolAt(Zone,X,Y+1));
            Assert.IsNull(FishPond.PoolAt(Zone,X-9,Y));
            Clock.AdvanceClock(Season);Refresh();Assert.IsEmpty(marks);
        }
    }
}

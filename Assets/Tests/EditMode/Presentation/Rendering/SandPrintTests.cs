using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SandPrintTests : FiftyWorldFixture
    {
        const int Window=RegionalWeather.WindowTicks;
        const int Dark=(RegionalWeather.CycleWindows+51)*Window;
        OverworldZoneManager world;
        Entity runner;
        Cell origin;
        [SetUp] public void Visit()
        {
            world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Zone=world.GetZone("Overworld.17.13.0");
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone=Zone;
            for(int x=55;x<=60;x++)for(int y=18;y<=20;y++)
            {
                var cell=Zone.GetCell(x,y);
                cell.IsVisible=cell.Explored=true;
                foreach(var item in cell.Objects.ToArray())Assert.True(Zone.RemoveEntity(item));
                Assert.True(Zone.AddEntity(Factory.CreateEntity("Sand"),x,y));
            }
            origin=Zone.GetCell(56,19);
            runner=Factory.CreateEntity("Scorpion");
            Assert.True(Zone.AddEntity(runner,56,19));
        }
        string Read(Cell cell)=>CellStatusReadout.GroundLine(Zone,cell)??"";
        void Walk()
        {
            Clock.AdvanceClock(Dark);
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
        }

        [Test] public void DeparturesTellDirectionWithoutPointingAtTheAnimal()
        {
            Walk();
            StringAssert.Contains("scorpion",Read(origin));
            StringAssert.Contains("east",Read(origin));
            var second=Zone.GetCell(57,19);
            StringAssert.DoesNotContain("scorpion",Read(second));
            Assert.True(MovementSystem.TryMoveDetailed(runner,Zone,1,-1).Moved);
            StringAssert.Contains("northeast",Read(second));
            Assert.True(Zone.RemoveEntity(runner));
            StringAssert.Contains("east",Read(origin));
            StringAssert.Contains("northeast",Read(second));
        }

        [Test] public void FogAndUnseenSandDoNotDescribeAnyTracks()
        {
            Walk();
            StringAssert.Contains("scorpion",Read(origin));
            origin.IsVisible=false;
            StringAssert.DoesNotContain("scorpion",Read(origin));
            origin.IsVisible=true;origin.Explored=false;
            StringAssert.DoesNotContain("scorpion",Read(origin));
        }

        [Test] public void ARealWalkLeavesAShortLivedTraceOnTheOriginalSand()
        {
            Walk();
            StringAssert.Contains("fresh",Read(origin));
            Clock.AdvanceClock(WorldClock.DayLengthTicks/200);
            StringAssert.Contains("faint",Read(origin));
            Clock.AdvanceClock(WorldClock.DayLengthTicks/200);
            StringAssert.DoesNotContain("scorpion",Read(origin));
        }

        [Test] public void ARelocationOrFailedMoveLeavesNothing()
        {
            Clock.AdvanceClock(Dark);
            Assert.True(Zone.AddEntity(Factory.CreateEntity("StoneWall"),57,19));
            Assert.False(MovementSystem.TryMove(runner,Zone,1,0));
            Assert.True(MovementSystem.TryMoveTo(runner,Zone,55,19));
            StringAssert.DoesNotContain("scorpion",Read(origin));
        }

        [Test] public void AHeightOrOutOfSeasonStepLeavesNoSign()
        {
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.DoesNotContain("scorpion",Read(origin));
            Clock.AdvanceClock((RegionalWeather.CycleWindows+62)*Window);
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.DoesNotContain("scorpion",Read(Zone.GetCell(57,19)));
        }

        [TestCase("water")]
        [TestCase("brine")]
        public void ASpillErasesTracksEvenAfterItIsCleanedUp(string liquid)
        {
            Walk();
            Zone.TileState.WriteCoating(56,19,liquid,2);
            StringAssert.DoesNotContain("scorpion",Read(origin));
            Assert.True(Zone.TileState.RemoveCoating(56,19,liquid));
            StringAssert.DoesNotContain("scorpion",Read(origin));
        }

        [Test] public void AnOldTrackDoesNotFollowItsFloorAndAReplacedFloorStartsClean()
        {
            Walk();
            var floor=origin.Objects.Single(o=>o.BlueprintName=="Sand");
            Assert.True(Zone.MoveEntity(floor,58,19));
            Assert.True(Zone.AddEntity(Factory.CreateEntity("Sand"),56,19));
            StringAssert.DoesNotContain("scorpion",Read(origin));
            StringAssert.DoesNotContain("scorpion",Read(Zone.GetCell(58,19)));
        }

        [Test] public void TracksDoNotPredictAnInvisibleOrForcedMove()
        {
            Clock.AdvanceClock(Dark);
            Assert.True(MovementSystem.ForceMoveTo(runner,Zone,57,19));
            runner.GetPart<RenderPart>().Visible=false;
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.DoesNotContain("scorpion",Read(origin));
            StringAssert.DoesNotContain("scorpion",Read(Zone.GetCell(57,19)));
        }

        [Test] public void GlassScorpionLeavesTheSameImpressionAndNoTraceOnPackedGround()
        {
            Zone.RemoveEntity(runner);
            runner=Factory.CreateEntity("GlassScorpion");
            Assert.True(Zone.AddEntity(runner,56,19));
            Walk();
            StringAssert.Contains("scorpion",Read(origin));
            var packed=Zone.GetCell(57,19);
            packed.Objects.Single(o=>o.BlueprintName=="Sand").IntProperties[BeatingPassageBuilder.Surface]=(int)BeatingSurface.Track;
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.DoesNotContain("scorpion",Read(packed));
        }

        [Test] public void RainWashesOutOldStepsAndWetSandTakesNoNewPrints()
        {
            int rain=RegionalWeather.NextRainWindow(65,BiomeType.Beating,Dark/Window);
            Assert.AreEqual(3,RegionalWeather.At(65,BiomeType.Beating,rain*Window,1).Season);
            Clock.AdvanceClock(rain*Window-1);
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.Contains("fresh",Read(origin));
            Clock.AdvanceClock(1);
            StringAssert.DoesNotContain("scorpion",Read(origin));
            Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            StringAssert.DoesNotContain("scorpion",Read(Zone.GetCell(57,19)));
        }

        [Test] public void RetracingAStepReplacesItAndRepeatedWalkingHasABound()
        {
            Walk();
            Assert.True(MovementSystem.TryMove(runner,Zone,-1,0));
            Assert.True(MovementSystem.TryMove(runner,Zone,0,1));
            StringAssert.Contains("south",Read(origin));
            Assert.AreEqual(2,Zone.GetReadOnlyEntitiesWithPart<SandPrintPart>().Count);
            for(int x=57;x<=Zone.Width-1;x++)
            {
                var next=Zone.GetCell(x,20);
                foreach(var item in next.Objects.ToArray())Assert.True(Zone.RemoveEntity(item));
                Assert.True(Zone.AddEntity(Factory.CreateEntity("Sand"),x,20));
                Assert.True(MovementSystem.TryMove(runner,Zone,1,0));
            }
            Assert.AreEqual(24,Zone.GetReadOnlyEntitiesWithPart<SandPrintPart>().Count);
            StringAssert.DoesNotContain("scorpion",Read(origin));
        }
    }
}

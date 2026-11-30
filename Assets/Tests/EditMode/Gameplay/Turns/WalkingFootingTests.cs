using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class WalkingFootingTests
    {
        private TurnManager previousTurns;
        private Entity previousWorld;
        private Zone zone;
        private TurnManager turns;
        private Entity walker;

        [SetUp]
        public void Prepare()
        {
            previousTurns = TurnManager.Active;
            previousWorld = TurnManager.World;
            TurnManager.World = null;
            turns = new TurnManager();
            zone = new Zone("footing-test");
            walker = new Entity { ID = "walker" };
            walker.SetTag("Player");
            walker.AddPart(new PhysicsPart { Solid = true });
            walker.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 30, Max = 30 };
            walker.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Max = 200 };
            Assert.True(zone.AddEntity(walker, 5, 5));
            turns.RestoreSavedState(100, true, walker, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = walker, Energy = TurnManager.ActionThreshold },
            });
        }

        [TearDown]
        public void Restore()
        {
            TurnManager.World = previousWorld;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousTurns);
        }

        private Entity PutSoftGround(int x, int y, int extra = 500)
        {
            var ground = new Entity { ID = "ground-" + zone.EntityCount };
            ground.SetTag("Terrain");
            ground.AddPart(new PhysicsPart());
            ground.AddPart(new RenderPart());
            var type = typeof(Part).Assembly.GetType("CavesOfOoo.Core.WalkingFootingPart");
            Assert.NotNull(type, "Soft footing needs a persistent ground part.");
            var part = (Part)Activator.CreateInstance(type);
            type.GetField("ExtraStepEnergy").SetValue(part, extra);
            ground.AddPart(part);
            Assert.True(zone.AddEntity(ground, x, y));
            return ground;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VoluntaryEntryCostsFifteenTicksAtNormalSpeed(bool detailed)
        {
            PutSoftGround(6, 5);

            Assert.True(detailed ? MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved
                : MovementSystem.TryMove(walker, zone, 1, 0));
            Assert.AreEqual(1000, turns.GetEnergy(walker), "Keep the current action boundary open until EndTurn.");
            turns.EndTurn(walker, zone);
            Assert.AreEqual(-500, turns.GetEnergy(walker));
            Assert.AreSame(walker, turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(115, turns.TickCount);
            Assert.AreEqual(30, walker.GetStatValue("Hitpoints"));
        }

        [Test]
        public void FirmStepAndForcedEntryKeepOrdinaryEnergy()
        {
            PutSoftGround(7, 5);
            Assert.True(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            Assert.True(MovementSystem.ForceMoveTo(walker, zone, 7, 5));
            turns.EndTurn(walker, zone);
            Assert.AreEqual(0, turns.GetEnergy(walker));
            Assert.AreSame(walker, turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(110, turns.TickCount);

            // Leaving the soft square is an ordinary move onto firm ground.
            Assert.True(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            turns.EndTurn(walker, zone);
            Assert.AreEqual(0, turns.GetEnergy(walker));
        }

        [Test]
        public void BlockedAndZeroStepsDoNotScheduleAnySurcharge()
        {
            PutSoftGround(6, 5).GetPart<PhysicsPart>().Solid = true;
            PutSoftGround(5, 5);
            Assert.False(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            MovementSystem.TryMoveDetailed(walker, zone, 0, 0);
            turns.EndTurn(walker, zone);
            Assert.AreEqual(0, turns.GetEnergy(walker));
        }

        [Test]
        public void LayeredGroundDoesNotDoubleThePriceAndDebtSurvivesSchedulerRestore()
        {
            PutSoftGround(6, 5, 300);
            PutSoftGround(6, 5, 500);
            Assert.True(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            turns.EndTurn(walker, zone);

            var saved = turns.GetSavedEntries();
            turns.RestoreSavedState(100, false, null, saved);
            Assert.AreEqual(-500, turns.GetEnergy(walker));
            Assert.AreSame(walker, turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(115, turns.TickCount);
        }

        [Test]
        public void SaveRefusesTheTransientUnpaidActionBeforeWritingSchedulerBytes()
        {
            PutSoftGround(6, 5);
            Assert.True(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            using var stream = new System.IO.MemoryStream();
            var writer = new SaveWriter(stream);
            Assert.Throws<InvalidOperationException>(() => SaveGraphSerializer.SaveTurnManager(turns, writer));
            Assert.AreEqual(0, stream.Length);

            turns.EndTurn(walker, zone);
            Assert.DoesNotThrow(() => SaveGraphSerializer.SaveTurnManager(turns, writer));
            Assert.Greater(stream.Length, 0);
        }

        [Test]
        public void QuoteUsesOnlyDisclosedGroundAndACarriedOwnerCannotCostEnergy()
        {
            var ground = PutSoftGround(6, 5);
            var tile = zone.GetCell(6, 5);
            tile.Explored = true;
            var constructor = typeof(LocalPorterQuote).GetConstructors(System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic)[0];
            int? Estimate() => ((LocalPorterQuote)constructor.Invoke(new object[]
                { 7, 4, 1, 90, new[] { tile }, 100 })).ClearWalkingTurns;

            Assert.AreEqual(1, Estimate());
            tile.IsVisible = true;
            Assert.AreEqual(2, Estimate());
            ground.GetPart<PhysicsPart>().InInventory = walker;
            Assert.AreEqual(1, Estimate());
            Assert.True(MovementSystem.TryMoveDetailed(walker, zone, 1, 0).Moved);
            turns.EndTurn(walker, zone);
            Assert.AreEqual(0, turns.GetEnergy(walker));
        }
    }
}

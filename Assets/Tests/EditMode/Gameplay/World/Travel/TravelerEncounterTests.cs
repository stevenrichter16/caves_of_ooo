using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class TravelerEncounterTests
    {
        readonly TurnManager oldClock = TurnManager.Active;
        readonly Entity oldWorld = TurnManager.World;
        readonly Zone oldZone = SettlementRuntime.ActiveZone;

        [SetUp] public void Start() { FactionManager.Initialize(); }
        [TearDown] public void After()
        {
            FactionManager.Reset(); TurnManager.World = oldWorld; SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldClock);
        }

        [Test] public void AdjacentAttackUsesOneOpportunityAndTheSameRollWithOrWithoutAnObserver()
        {
            int seen = Encounter(true, false);
            Assert.Less(seen, 100);
            Assert.AreEqual(seen, Encounter(false, false));
            Assert.AreEqual(seen, Encounter(false, true));
        }

        int Encounter(bool nearby, bool reload)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var turns = TurnManager.Active;
            var actor = f.Actor;
            var other = f.Manager.Factory.CreateEntity("Creature");
            other.Statistics["Hitpoints"] = new Stat { Owner = other, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            actor.Statistics["Agility"] = new Stat { Owner = actor, Name = "Agility", BaseValue = 60, Max = 100 };
            actor.Statistics["Strength"] = new Stat { Owner = actor, Name = "Strength", BaseValue = 30, Max = 100 };
            Assert.True(f.Zone.AddEntity(other, 21, 10));
            actor.AddPart(new TravelerSafetyPart());
            JourneyBindingTests.Bind(f, new[] { new TravelPoint(f.Zone.ZoneID, 20, 10), new TravelPoint(f.Zone.ZoneID, 19, 10) });
            var schedule = new JourneySchedulePart();
            TurnManager.World = new Entity { ID = "world", BlueprintName = "World" };
            TurnManager.World.AddPart(schedule);
            Assert.True(BusinessAction.Try(t => schedule.TryEnroll(actor, t)));
            actor.GetPart<BrainPart>().SetPersonallyHostile(other, false);
            string enemyID = other.ID;
            int energy = nearby ? 1001 : 0;
            var entries = new List<TurnManager.SavedTurnEntry> { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } };
            if (nearby) entries.Insert(0, new TurnManager.SavedTurnEntry { Entity = actor, Energy = energy });
            turns.RestoreSavedState(nearby ? 10 : 0, !nearby, nearby ? null : f.Player, entries);
            if (!nearby)
            {
                var away = new Zone("Overworld.0.1.0");
                Assert.True(f.Zone.TryTransferEntityTo(f.Player, away, 2, 2));
                f.Manager.SetActiveZone(away);
            }
            SettlementRuntime.ActiveZone = f.Manager.ActiveZone;
            MessageLog.Clear();
            if (reload)
            {
                turns.AdvanceClock(9);
                var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("attack", "test", f.Manager,
                    turns, f.Player, world: TurnManager.World));
                TurnManager.World = state.World;
                turns = state.TurnManager; SettlementRuntime.ActiveZone = state.ZoneManager.ActiveZone;
                actor = TurnManager.World.GetPart<JourneySchedulePart>().Workers.Single();
                other = actor.SpatialZone.GetReadOnlyEntities().Single(e => e.ID == enemyID);
            }
            if (nearby) Assert.AreSame(f.Player, turns.ProcessUntilPlayerTurn());
            else turns.AdvanceClock(reload ? 1 : 10);
            Assert.AreEqual(1, actor.GetPart<TravelerSafetyPart>().Attempts);
            Assert.AreEqual(0, actor.GetPart<JourneyPart>().Cursor);
            Assert.False(TravelerEncounter.TryStrike(actor, other, f.Manager, turns));
            if (!nearby) Assert.AreEqual(0, MessageLog.Count);
            return other.GetStatValue("Hitpoints");
        }
    }
}

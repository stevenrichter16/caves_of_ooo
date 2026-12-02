using System;
using System.Collections;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // A comparison instrument, not a new global hearing rule. Every variant
    // executes the same production scheduler, movement and inventory commands.
    public sealed class DesignLabHearingPhaseTests : FiftyWorldFixture
    {
        static IEnumerable Cases()
        {
            foreach (string policy in new[] { "baseline", "fixed10", "listenerInterval" })
            foreach (int speed in new[] { 80, 100, 115, 200 })
            for (int energy = 0; energy < 1000; energy += 100)
            foreach (string action in new[] { "step", "hush", "wait", "throw" })
                yield return new TestCaseData(policy, speed, energy, action);
        }

        [TestCaseSource(nameof(Cases))]
        public void ProductionPhaseComparison(string policy, int speed, int energy, string action)
        {
            var hunter = Place("PaleStalker", 15, 13);
            var brain = hunter.GetPart<BrainPart>();
            brain.CurrentZone = Zone; brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies: false); brain.Target = null;
            hunter.Statistics["Speed"].BaseValue = speed;
            var hearing = hunter.GetPart<HuntsBySoundPart>();
            hearing.Window = policy == "baseline" ? 1 : policy == "fixed10" ? 10
                : (TurnManager.ActionThreshold + speed - 1) / speed;
            var observation = new HearingPhaseObservationPart { Subject = Actor, Hearing = hearing, Zone = Zone };
            hunter.AddPart(observation);
            Actor.IntProperties.Remove(Noise.Property);
            Clock.RestoreSavedState(100, true, Actor, new List<TurnManager.SavedTurnEntry> {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 },
                new TurnManager.SavedTurnEntry { Entity = hunter, Energy = energy }
            });
            if (action == "hush") Place("HushStripLaid", 11, 10);
            if (action == "step" || action == "hush")
                Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            else if (action == "throw")
            {
                var item = Carry("Dagger");
                var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(item, 14, 10, new Random(51)), Actor, Zone);
                Assert.True(result.Success, result.ErrorMessage); Assert.True(result.ActionCommitted);
                Assert.AreEqual((14, 10), Zone.GetEntityPosition(item));
                Assert.Greater(hearing.InvestigationRemaining, 0);
            }
            bool stamped = Noise.Recent(Actor, 0);
            Assert.AreEqual(action == "step", stamped, "only the bare step stamps the actor in these four actions");
            // Slow listeners can first act after the next player opportunity.
            // Pay quiet waits, without changing the original action's stamp.
            for (int i = 0; i < 3 && observation.FirstTick < 0; i++)
            { Clock.EndTurn(Actor, Zone); Clock.ProcessUntilPlayerTurn(); }
            Assert.GreaterOrEqual(observation.FirstTick, 100, "the actual listener must receive a turn");
            bool expected = action == "step" && observation.FirstTick - 100 <= hearing.Window;
            Assert.AreEqual(expected, observation.FirstPerceived, "the recorded production perception agrees with its raw-tick contract");
            if (action != "step") Assert.IsNull(brain.Target, "quiet actions do not create living prey");
            if (action == "throw") Assert.AreNotEqual((15, 13), Zone.GetEntityPosition(hunter));
            TestContext.WriteLine("HEARING_PHASE policy={0} speed={1} energy={2} action={3} window={4} firstTick={5} heard={6} target={7} moved={8}",
                policy, speed, energy, action, hearing.Window, observation.FirstTick,
                observation.FirstPerceived, brain.Target == Actor, Zone.GetEntityPosition(hunter) != (15, 13));
        }
    }

    public sealed class HearingPhaseObservationPart : Part
    {
        public Entity Subject;
        public HuntsBySoundPart Hearing;
        public Zone Zone;
        public int FirstTick = -1;
        public bool FirstPerceived;
        public override bool HandleEvent(GameEvent e)
        {
            // Production fires this before AI decision-making; observation only.
            if (e.ID == "BeginTakeAction" && FirstTick < 0)
            { FirstTick = WorldClock.CurrentTick; Hearing.TryPerceive(Subject, Zone, out FirstPerceived); }
            return true;
        }
    }
}

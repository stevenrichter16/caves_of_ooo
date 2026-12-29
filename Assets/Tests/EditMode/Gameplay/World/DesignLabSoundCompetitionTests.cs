using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabSoundCompetitionTests : FiftyWorldFixture
    {
        [SetUp]
        public void SetupCompetition()
        {
            Clock.AdvanceClock(100);
            Actor.IntProperties.Remove(Noise.Property);
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                Zone.GetCell(x, y).IsVisible = true;
                Zone.GetCell(x, y).Explored = true;
            }
        }

        Entity Hunter(int x, int y, string blueprint = "PaleStalker")
        {
            var owner = Place(blueprint, x, y);
            var brain = owner.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies: false);
            brain.Target = null;
            return owner;
        }

        Entity Throw(int x = 14, int y = 10)
        {
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, x, y, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(result.ActionCommitted);
            Assert.AreEqual((x, y), Zone.GetEntityPosition(bone));
            return bone;
        }

        static void Tick(Entity owner)
        {
            var turn = GameEvent.New("TakeTurn");
            try { owner.FireEvent(turn); }
            finally { turn.Release(); }
        }

        [TestCase("PaleStalker")]
        [TestCase("PaleMatriarch")]
        public void OneCommittedThrowReachesEachListenerWithoutSharingItsBudget(string secondBlueprint)
        {
            var first = Hunter(15, 13);
            var second = Hunter(18, 8, secondBlueprint);
            var far = Hunter(35, 13);
            Throw();
            var firstMemory = first.GetPart<HuntsBySoundPart>();
            var secondMemory = second.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(8, firstMemory.InvestigationRemaining);
            Assert.AreEqual(8, secondMemory.InvestigationRemaining);
            Assert.Zero(far.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Tick(first);
            Assert.AreEqual(7, firstMemory.InvestigationRemaining);
            Assert.AreEqual(8, secondMemory.InvestigationRemaining, "Another listener has not acted yet.");
            Tick(second);
            Assert.AreEqual(7, secondMemory.InvestigationRemaining);
            Assert.AreNotEqual((15, 13), Zone.GetEntityPosition(first));
            Assert.AreNotEqual((18, 8), Zone.GetEntityPosition(second));
            Assert.Null(first.GetPart<BrainPart>().Target);
            Assert.Null(second.GetPart<BrainPart>().Target);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AudiblePreyOverridesOnlyTheListenerThatCanActuallyHearIt(bool noisy)
        {
            var first = Hunter(15, 13);
            var second = Hunter(18, 8);
            var prey = Place("CaveSlime", 27, 8);
            second.GetPart<BrainPart>().SetPersonallyHostile(prey, alertAllies: false);
            second.GetPart<BrainPart>().Target = null;
            if (noisy) Noise.Mark(prey);
            Assert.Null(AIHelpers.FindNearestHostile(first, Zone, 10));
            Assert.AreEqual(noisy, AIHelpers.FindNearestHostile(second, Zone, 10) == prey);
            Throw();
            Assert.AreEqual(8, first.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Assert.AreEqual(noisy ? 0 : 8, second.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Tick(first);
            Tick(second);
            Assert.Null(first.GetPart<BrainPart>().Target);
            Assert.AreSame(noisy ? prey : null, second.GetPart<BrainPart>().Target);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyADifferentLandingReplacesAnActiveMemory(bool differentLanding)
        {
            var first = Hunter(15, 13);
            var second = Hunter(18, 8);
            Throw();
            Tick(first);
            Clock.AdvanceClock(1);
            Throw(differentLanding ? 13 : 14, 10);
            var a = first.GetPart<HuntsBySoundPart>();
            var b = second.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(differentLanding ? 8 : 7, a.InvestigationRemaining);
            Assert.AreEqual(8, b.InvestigationRemaining);
            Assert.AreEqual(differentLanding ? 13 : 14, a.SoundX);
            Assert.AreEqual(a.SoundX, b.SoundX);
            Assert.AreEqual(differentLanding ? 101 : 100, a.SoundTick);
            Assert.AreEqual(a.SoundTick, b.SoundTick);
        }

        [Test]
        public void PacificationAcquiredAfterHearingControlsTheNextTurn()
        {
            var first = Hunter(15, 13);
            var second = Hunter(18, 8);
            Throw();
            first.GetPart<BrainPart>().PushGoal(new NoFightGoal(20));
            Tick(first);
            Tick(second);
            Assert.AreEqual((15, 13), Zone.GetEntityPosition(first));
            Assert.AreEqual(8, first.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Assert.True(first.GetPart<BrainPart>().HasGoal<NoFightGoal>());
            Assert.AreNotEqual((18, 8), Zone.GetEntityPosition(second));
            Assert.AreEqual(7, second.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
    }
}

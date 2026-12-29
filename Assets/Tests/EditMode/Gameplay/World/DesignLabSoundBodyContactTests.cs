using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabSoundBodyContactTests : FiftyWorldFixture
    {
        [SetUp]
        public void SetupBodyContact()
        {
            Clock.AdvanceClock(100);
            Actor.IntProperties.Remove(Noise.Property);
        }

        void Body(Entity owner, string cells)
        {
            var at = Zone.GetEntityPosition(owner);
            Assert.True(Zone.RemoveEntity(owner));
            owner.AddPart(new SpatialFootprintPart { CellsRaw = cells });
            Assert.True(Zone.AddEntity(owner, at.x, at.y));
        }

        Entity Hunter(string blueprint = "PaleStalker", int radius = 4)
        {
            var owner = Place(blueprint, 16, 10);
            var brain = owner.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.SightRadius = radius;
            brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies: false);
            brain.Target = null;
            return owner;
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void AcquisitionUsesTheSameAudibleBodyContactAsPursuit(bool largePrey, bool largeListener)
        {
            var hunter = Hunter();
            if (largePrey) Body(Actor, "0,0;1,0;2,0");
            if (largeListener) Body(hunter, "0,0;-1,0;-2,0");
            Noise.Mark(Actor);
            bool expected = largePrey || largeListener;
            Assert.AreEqual(expected, AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 4, out _),
                "The existing pursuit query supplies the independently checked contact.");
            Assert.AreEqual(expected, AIHelpers.FindNearestHostile(hunter, Zone, 4) == Actor);
            Assert.AreEqual(expected, AIHelpers.FindNearestHostileCached(hunter, Zone, 4, hunter.GetPart<BrainPart>()) == Actor);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AudibleBodyContactTakesPriorityOverARealClatter(bool noisy)
        {
            var hunter = Hunter();
            Body(Actor, "0,0;1,0;2,0");
            if (noisy) Noise.Mark(Actor);
            Assert.AreEqual(noisy, AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 4, out _));
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, 16, 13, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(result.ActionCommitted);
            Assert.AreEqual((16, 13), Zone.GetEntityPosition(bone));
            Assert.AreEqual(noisy ? 0 : 8, hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AListenerUsesItsOccupiedBodyForLandingRange(bool largeListener)
        {
            var hunter = Hunter();
            if (largeListener) Body(hunter, "0,0;0,1;0,2;0,3");
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, 16, 16, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.AreEqual((16, 16), Zone.GetEntityPosition(bone));
            Assert.AreEqual(largeListener ? 8 : 0, hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }

        [TestCase("PaleStalker", true)]
        [TestCase("PaleStalker", false)]
        [TestCase("BrittleHound", true)]
        public void CacheRetainsOnlyCurrentlyPerceivableBodyContact(string blueprint, bool perceived)
        {
            var hunter = Hunter(blueprint);
            Body(Actor, "0,0;1,0;2,0");
            if (perceived) Noise.Mark(Actor);
            var brain = hunter.GetPart<BrainPart>();
            brain.RefreshHostileCache(Actor);
            Assert.True(brain.HasFreshHostileCache);
            Assert.AreEqual(perceived, AIHelpers.FindNearestHostileCached(hunter, Zone, 4, brain) == Actor);
            Assert.AreEqual(perceived, brain.HasFreshHostileCache);
            Assert.True(Zone.RemoveEntity(Actor));
            Assert.Null(AIHelpers.FindNearestHostileCached(hunter, Zone, 4, brain));
            Assert.False(brain.HasFreshHostileCache);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void SightAcquisitionUsesAnExposedBodyWithoutSeeingThroughCover(bool largePrey, bool fullScreen)
        {
            var hunter = Hunter("BrittleHound", 10);
            if (largePrey) Body(Actor, "0,0;0,1;1,1;2,1");
            Place("StoneWall", 13, 10);
            if (fullScreen)
                for (int y = 8; y <= 12; y++)
                    if (y != 10) Place("StoneWall", 13, y);
            bool expected = largePrey && !fullScreen;
            Assert.AreEqual(expected, AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 10, out _));
            Assert.AreEqual(expected, AIHelpers.FindNearestHostile(hunter, Zone, 10) == Actor);
        }

        [TestCase("PaleStalker")]
        [TestCase("BrittleHound")]
        public void AnUnoccupiedAnchorInsideRangeDoesNotInventABodyContact(string blueprint)
        {
            var hunter = Hunter(blueprint, 3);
            Body(Actor, "-4,0");
            Assert.True(Zone.MoveEntity(Actor, 14, 10));
            Noise.Mark(Actor);
            Assert.False(AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 3, out _));
            Assert.Null(AIHelpers.FindNearestHostile(hunter, Zone, 3));
            var brain = hunter.GetPart<BrainPart>();
            brain.RefreshHostileCache(Actor);
            Assert.Null(AIHelpers.FindNearestHostileCached(hunter, Zone, 3, brain));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NearestMeansNearestPerceivedContactRatherThanNearestAnchor(bool noisyLargePrey)
        {
            var hunter = Hunter(radius: 8);
            Body(Actor, "0,0;1,0;2,0;3,0");
            var other = Place("CaveSlime", 15, 14);
            hunter.GetPart<BrainPart>().SetPersonallyHostile(other, alertAllies: false);
            if (noisyLargePrey) Noise.Mark(Actor);
            Noise.Mark(other);
            Assert.AreSame(noisyLargePrey ? Actor : other, AIHelpers.FindNearestHostile(hunter, Zone, 8));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CachedLargePreyStillNeedsFreshSound(bool expired)
        {
            var hunter = Hunter();
            Body(Actor, "0,0;1,0;2,0");
            Noise.Mark(Actor);
            var brain = hunter.GetPart<BrainPart>();
            brain.RefreshHostileCache(Actor);
            if (expired) Clock.AdvanceClock(hunter.GetPart<HuntsBySoundPart>().Window + 1);
            Assert.AreEqual(!expired, AIHelpers.FindNearestHostileCached(hunter, Zone, 4, brain) == Actor);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WarmAcquisitionAndCacheValidationDoNotAllocatePerCandidate(bool largeBodies)
        {
            var hunter = Hunter(radius: 8);
            if (largeBodies)
            {
                Body(Actor, "0,0;1,0;2,0");
                Body(hunter, "0,0;-1,0;-2,0");
            }
            Noise.Mark(Actor);
            var brain = hunter.GetPart<BrainPart>();
            for (int i = 0; i < 200; i++)
            {
                AIHelpers.FindNearestHostile(hunter, Zone, 8);
                AIHelpers.FindNearestHostileCached(hunter, Zone, 8, brain);
            }
            int found = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                if (AIHelpers.FindNearestHostile(hunter, Zone, 8) == Actor) found++;
                if (AIHelpers.FindNearestHostileCached(hunter, Zone, 8, brain) == Actor) found++;
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(2000, found, "The warmed queries must actually perceive the target.");
            Assert.Zero(allocated, "No collections may be allocated per candidate/turn.");
        }

        [TestCase(0, false)]
        [TestCase(500, false)]
        [TestCase(900, false)]
        [TestCase(0, true)]
        [TestCase(500, true)]
        [TestCase(900, true)]
        public void RealSchedulerKeepsAudibleLargePreyAheadOfClatterAcrossEnergyPhases(int energy, bool noisy)
        {
            var hunter = Hunter();
            Body(Actor, "0,0;1,0;2,0");
            Clock.RestoreSavedState(100, true, Actor, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 },
                new TurnManager.SavedTurnEntry { Entity = hunter, Energy = energy }
            });
            if (noisy) Noise.Mark(Actor);
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, 16, 13, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Assert.Greater(Clock.TickCount, 100);
            Assert.AreNotEqual((16, 10), Zone.GetEntityPosition(hunter), "The listener actually receives its scheduled turn.");
            Assert.AreSame(noisy ? Actor : null, hunter.GetPart<BrainPart>().Target);
            Assert.AreEqual(noisy, hunter.GetPart<BrainPart>().HasGoal<KillGoal>());
            if (noisy) Assert.Zero(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            else Assert.That(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining, Is.InRange(1, 7));
        }
    }
}

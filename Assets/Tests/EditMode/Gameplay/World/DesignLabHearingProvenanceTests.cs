using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // A recent emission can identify its source cell, never an actor's later
    // silent position. Wider fixture windows do not change production policy.
    public sealed class DesignLabHearingProvenanceTests : FiftyWorldFixture
    {
        [SetUp] public void SetupHearingProvenance()
        {
            Actor.IntProperties.Remove(Noise.Property);
            Clock.AdvanceClock(100);
        }

        Entity Hunter(int window = 10, int x = 15, int y = 10, int radius = 10)
        {
            var hunter = Place("PaleStalker", x, y);
            var brain = hunter.GetPart<BrainPart>();
            brain.CurrentZone = Zone; brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false; brain.SightRadius = radius;
            brain.SetPersonallyHostile(Actor, alertAllies: false); brain.Target = null;
            hunter.GetPart<HuntsBySoundPart>().Window = window;
            Assert.True(FactionManager.IsHostile(hunter, Actor));
            return hunter;
        }

        void BareStep()
        {
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(Actor));
            Assert.True(Noise.Recent(Actor, 0), "The original movement really emitted noise.");
        }

        void SilentStep()
        {
            Place("HushStripLaid", 12, 10);
            Clock.AdvanceClock(1);
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual((12, 10), Zone.GetEntityPosition(Actor));
        }

        bool Perceived(Entity hunter, Entity subject)
        {
            Assert.True(hunter.GetPart<HuntsBySoundPart>().TryPerceive(subject, Zone, out bool perceived));
            return perceived;
        }

        [TestCase(1)] [TestCase(10)]
        public void ARealFreshBareStepRevealsItsCurrentSourceCell(int window)
        {
            var hunter = Hunter(window); BareStep();
            Assert.True(Perceived(hunter, Actor));
            Assert.AreSame(Actor, AIHelpers.FindNearestHostile(hunter, Zone, 10));
            Assert.True(AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 10, out var observed));
            Assert.AreSame(Zone.GetCell(11, 10), observed);
        }

        [TestCase(1)] [TestCase(10)]
        public void AQuietStepWithoutAnEarlierEmissionDoesNotCreatePrey(int window)
        {
            var hunter = Hunter(window); Place("HushStripLaid", 11, 10);
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.False(Perceived(hunter, Actor));
            Assert.IsNull(AIHelpers.FindNearestHostile(hunter, Zone, 10));
        }

        [TestCase(1)] [TestCase(10)]
        public void RecentNoiseCannotRevealANewSilentPositionEvenNearTheOldSource(int window)
        {
            var hunter = Hunter(window); BareStep();
            int emissionTick = Clock.TickCount;
            SilentStep();
            Assert.LessOrEqual(Clock.TickCount - emissionTick, window, "The old sound has not merely expired.");
            Assert.False(Perceived(hunter, Actor), "A quiet relocation is not a new audible body contact.");
            Assert.False(AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 10, out _));
            Assert.IsNull(AIHelpers.FindNearestHostile(hunter, Zone, 10));
        }

        [Test]
        public void BeingNearTheSilentArrivalDoesNotBringAnOutOfRangeOldSoundIntoRange()
        {
            var hunter = Hunter(x: 16, radius: 4); BareStep();
            Assert.IsNull(AIHelpers.FindNearestHostile(hunter, Zone, 4), "The emission at x11 is five cells away.");
            SilentStep();
            Assert.AreEqual(4, SpatialQuery.Distance(Zone, hunter, Actor), "Only the silent arrival is now in range.");
            Assert.IsNull(AIHelpers.FindNearestHostile(hunter, Zone, 4));
        }

        [TestCase(false)] [TestCase(true)]
        public void ArrivalInAnotherZoneNeedsItsOwnFreshEmission(bool freshArrivalStep)
        {
            var hunter = Hunter(); var source = new Zone("hearing-previous-zone");
            Assert.True(Zone.RemoveEntity(Actor)); Assert.True(source.AddEntity(Actor, 10, 10));
            Assert.True(MovementSystem.TryMove(Actor, source, 1, 0));
            Assert.True(Noise.Recent(Actor, 0));
            Assert.True(source.RemoveEntity(Actor)); Assert.True(Zone.AddEntity(Actor, 11, 10));
            if (freshArrivalStep) Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual(freshArrivalStep, Perceived(hunter, Actor), "Matching coordinates in a different zone are not the sound's source.");
            Assert.AreEqual(freshArrivalStep, AIHelpers.FindNearestHostile(hunter, Zone, 10) == Actor);
        }

        [Test]
        public void CachedHostileRevalidationDropsAQuietlyRelocatedBody()
        {
            var hunter = Hunter(); var brain = hunter.GetPart<BrainPart>(); BareStep();
            Assert.AreSame(Actor, AIHelpers.FindNearestHostileCached(hunter, Zone, 10, brain));
            Assert.True(brain.HasFreshHostileCache);
            SilentStep();
            Assert.IsNull(AIHelpers.FindNearestHostileCached(hunter, Zone, 10, brain));
        }

        [Test]
        public void AnAcquiredPursuitSearchesItsActualLastHeardCellInsteadOfFollowingQuietMovement()
        {
            var hunter = Hunter(); BareStep();
            var goal = new KillGoal(Actor); hunter.GetPart<BrainPart>().PushGoal(goal);
            goal.TakeAction();
            Assert.True(goal.HasLastSeen); Assert.AreEqual((11, 10), (goal.LastSeenX, goal.LastSeenY));
            SilentStep(); goal.TakeAction();
            Assert.True(goal.Searching, "Losing fresh body contact must use the existing finite search.");
            Assert.AreEqual((11, 10), (goal.LastSeenX, goal.LastSeenY));
            Assert.Less(goal.SearchRemaining, KillGoal.MaximumSearchActions);
        }

        [Test]
        public void ATrulyAudibleCompetitorWinsOverANearerQuietMoverWithAnOldStamp()
        {
            var hunter = Hunter(); BareStep(); SilentStep();
            var fresh = Place("CaveSlime", 15, 15);
            var brain = hunter.GetPart<BrainPart>();
            brain.SetPersonallyHostile(fresh, alertAllies: false); brain.Target = null;
            Assert.True(MovementSystem.TryMove(fresh, Zone, 0, -1));
            Assert.Greater(SpatialQuery.Distance(Zone, hunter, fresh), SpatialQuery.Distance(Zone, hunter, Actor));
            Assert.AreSame(fresh, AIHelpers.FindNearestHostile(hunter, Zone, 10));
        }

        [TestCase(false)] [TestCase(true)]
        public void OnlyFreshAudiblePreyCanSuppressACommittedClatter(bool freshStepAfterHush)
        {
            var hunter = Hunter(); BareStep(); SilentStep();
            if (freshStepAfterHush) Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            var item = Carry("Dagger");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(item, 14, 12, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage); Assert.True(result.ActionCommitted);
            Assert.AreEqual((14, 12), Zone.GetEntityPosition(item));
            Assert.AreEqual(!freshStepAfterHush, hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining > 0);
        }

        [TestCase(100, 101)] [TestCase(int.MaxValue, -2)]
        public void FutureOrOverflowingAgeCannotCountAsRecentNoise(int now, int emission)
        {
            Clock.AdvanceClock(now - Clock.TickCount);
            Assert.AreEqual(now, WorldClock.CurrentTick);
            Actor.IntProperties[Noise.Property] = emission;
            Assert.False(Noise.Recent(Actor, 10));
        }

        [Test]
        public void AStampOnlyLegacyActorHasNoLocatedSoundToExposeItsBody()
        {
            var hunter = Hunter();
            Actor.IntProperties[Noise.Property] = WorldClock.CurrentTick;
            Assert.True(Noise.Recent(Actor, 10), "The generic temporal fact can survive without spatial provenance.");
            Assert.False(Perceived(hunter, Actor));
        }

        [TestCase(false)] [TestCase(true)]
        public void SavedEmissionKeepsItsOriginInsteadOfAdoptingTheRestoredActorsNewCell(bool moveSilently)
        {
            var hunter = Hunter(); BareStep();
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor);
            Assert.True(Zone.RemoveEntity(Actor)); Assert.True(Zone.AddEntity(restored, 11, 10));
            Actor = restored;
            if (moveSilently) SilentStep();
            Assert.AreEqual(!moveSilently, Perceived(hunter, Actor));
        }

        [TestCase(1)] [TestCase(10)]
        public void AQuietReturnToTheSameEmissionCellWithinItsWindowIsBoundedLocationMemory(int window)
        {
            var hunter = Hunter(window); BareStep();
            int emissionTick = Actor.GetIntProperty(Noise.Property);
            SilentStep();
            Assert.False(Perceived(hunter, Actor), "The remembered location does not follow the departure.");
            Place("HushStripLaid", 11, 10);
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.AreEqual(emissionTick, Actor.GetIntProperty(Noise.Property), "Neither quiet step emitted a replacement sound.");
            Assert.True(Perceived(hunter, Actor), "A return to the remembered cell is allowed; this is not a promise of continuous audibility.");
        }

        [Test]
        public void MarkingAnUnplacedActorClearsEveryPartOfItsPreviousSpatialStamp()
        {
            var hunter = Hunter(); BareStep();
            Assert.True(Perceived(hunter, Actor));
            Assert.True(Zone.RemoveEntity(Actor)); Noise.Mark(Actor);
            Assert.False(Actor.Properties.ContainsKey(Noise.SourceZoneProperty));
            Assert.False(Actor.IntProperties.ContainsKey(Noise.SourceXProperty));
            Assert.False(Actor.IntProperties.ContainsKey(Noise.SourceYProperty));
            Assert.True(Zone.AddEntity(Actor, 11, 10));
            Assert.False(Perceived(hunter, Actor), "Reinsertion cannot lend the unlocated emission an old origin.");
        }

        [Test]
        public void AQueryInADistinctZoneInstanceCannotBorrowAnIdenticalZoneId()
        {
            var hunter = Hunter(); BareStep();
            Assert.True(Perceived(hunter, Actor));
            var otherInstance = new Zone(Zone.ZoneID);
            Assert.AreEqual(Zone.ZoneID, otherInstance.ZoneID); Assert.AreNotSame(Zone, otherInstance);
            Assert.True(hunter.GetPart<HuntsBySoundPart>().TryPerceive(Actor, otherInstance, out bool perceived));
            Assert.False(perceived, "The query must use the actor's actual current spatial zone, not just its name.");
        }

        [Test]
        public void AReplacedCanonicalCellCannotValidateTheActorsStalePlacementEntry()
        {
            var hunter = Hunter(); BareStep();
            var oldCell = Zone.GetEntityCell(Actor);
            Assert.True(Perceived(hunter, Actor));
            Zone.Cells[oldCell.X, oldCell.Y] = new Cell(oldCell.X, oldCell.Y, Zone);
            Assert.AreSame(oldCell, Zone.GetEntityCell(Actor), "The fixture deliberately retains the old placement-cache entry.");
            Assert.AreNotSame(oldCell, Zone.GetCell(oldCell.X, oldCell.Y));
            Assert.True(Noise.Recent(Actor, 10), "Timestamp and coordinates alone still match.");
            Assert.False(Perceived(hunter, Actor), "Only the current canonical cell can authorize the located sound.");
        }

        [TestCase(Noise.SourceZoneProperty)]
        [TestCase(Noise.SourceXProperty)]
        [TestCase(Noise.SourceYProperty)]
        public void EachMissingSourceKeyFailsClosedEvenWhenZeroCoordinatesWouldMatch(string missing)
        {
            var hunter = Hunter(x: 4, y: 0);
            Assert.True(Zone.MoveEntity(Actor, 0, 0)); Noise.Mark(Actor);
            Assert.True(Perceived(hunter, Actor));
            if (missing == Noise.SourceZoneProperty) Actor.Properties.Remove(missing);
            else Actor.IntProperties.Remove(missing);
            Assert.True(Noise.Recent(Actor, 10), "Only spatial evidence was removed.");
            Assert.False(Perceived(hunter, Actor), "An absent coordinate must not become a default zero coordinate.");
        }

        [Test]
        public void ANegativeWindowCannotAdmitEvenAFreshLocatedEmission()
        {
            var hunter = Hunter(window: -1); BareStep();
            Assert.False(Noise.Recent(Actor, -1));
            Assert.False(Perceived(hunter, Actor));
        }

        [TestCase(0, 0, true)]
        [TestCase(1, 1, true)] [TestCase(1, 2, false)]
        [TestCase(10, 10, true)] [TestCase(10, 11, false)]
        public void LocatedEmissionUsesAnInclusiveWindowAndExpiresOneTickLater(int window, int age, bool expected)
        {
            var hunter = Hunter(window); BareStep(); Clock.AdvanceClock(age);
            Assert.AreEqual(expected, Noise.Recent(Actor, window));
            Assert.AreEqual(expected, Perceived(hunter, Actor));
        }

        [TestCase(false)] [TestCase(true)]
        public void AFailedSoundingRestoresTheWholePreviousNoiseStamp(bool hadEarlierEmission)
        {
            if (hadEarlierEmission) BareStep();
            var at = Zone.GetEntityPosition(Actor); Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.5.5.3"); SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, at.x, at.y)); Place("LimestoneFloor", at.x, at.y);
            var rod = Carry("SoundingRod");
            Assert.IsNull(SoundingRodPart.Refusal(Actor, Zone, out var why, out _), why);
            var beforeInts = new Dictionary<string, int>(Actor.IntProperties);
            var beforeStrings = new Dictionary<string, string>(Actor.Properties);
            Clock.AdvanceClock(1); FailAfter();
            Assert.False(Act(rod, SoundingRodPart.Command));
            CollectionAssert.AreEquivalent(beforeInts, Actor.IntProperties, "Rollback must restore or remove every noise coordinate and timestamp.");
            CollectionAssert.AreEquivalent(beforeStrings, Actor.Properties, "Rollback must restore or remove the emission zone too.");
            Assert.AreEqual(-1, rod.GetPart<SoundingRodPart>().LastTick);
        }
    }
}

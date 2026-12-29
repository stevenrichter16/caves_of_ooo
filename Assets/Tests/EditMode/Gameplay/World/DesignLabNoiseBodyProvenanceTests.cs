using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabNoiseBodyProvenanceTests : FiftyWorldFixture
    {
        const string NoiseBodyKey = "NoiseBody";
        const string Wide = "0,0;1,0;2,0";

        [SetUp]
        public void SetupNoiseBody()
        {
            Clock.AdvanceClock(100);
            Assert.True(Zone.RemoveEntity(Actor));
            Actor.AddPart(new SpatialFootprintPart { CellsRaw = "0,0" });
            Assert.True(Zone.AddEntity(Actor, 10, 10));
        }

        Entity Hunter()
        {
            var hunter = Place("PaleStalker", 16, 10);
            var brain = hunter.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.SightRadius = 4;
            brain.SetPersonallyHostile(Actor, alertAllies: false);
            brain.Target = null;
            return hunter;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyANewEmissionCanRevealABodyEdgeThatExpandedSilently(bool newNoise)
        {
            var hunter = Hunter();
            Noise.Mark(Actor);
            Assert.Null(AIHelpers.FindNearestHostile(hunter, Zone, 4));
            Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
            Assert.AreEqual(4, SpatialQuery.Distance(Zone, hunter, Actor));
            if (newNoise) Noise.Mark(Actor);
            Assert.AreEqual(newNoise, Noise.RecentAtCurrentCell(Actor, Zone, 10));
            Assert.AreEqual(newNoise, AIHelpers.TryGetVisibleTargetCell(hunter, Actor, Zone, 4, out _));
            Assert.AreEqual(newNoise, AIHelpers.FindNearestHostile(hunter, Zone, 4) == Actor);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SavedShapeProvenanceDoesNotAdoptAChangedBodyOnLoad(bool changeShape)
        {
            Noise.Mark(Actor);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor);
            Assert.True(Zone.RemoveEntity(Actor));
            Assert.True(Zone.AddEntity(restored, 10, 10));
            Actor = restored;
            if (changeShape) Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            Assert.AreEqual(!changeShape, Noise.RecentAtCurrentCell(Actor, Zone, 10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ALegacyStampCanProveOnlyASingleCellBody(bool wide)
        {
            if (wide) Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            Noise.Mark(Actor);
            Actor.Properties.Remove(NoiseBodyKey);
            var before = new Dictionary<string, string>(Actor.Properties);
            Assert.AreEqual(!wide, Noise.RecentAtCurrentCell(Actor, Zone, 10));
            CollectionAssert.AreEquivalent(before, Actor.Properties, "The reader never upgrades saved state.");
        }

        [Test]
        public void QuietReturnToTheOriginalShapeRetainsOnlyItsBoundedMemory()
        {
            Noise.Mark(Actor);
            Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            Assert.False(Noise.RecentAtCurrentCell(Actor, Zone, 10));
            Assert.True(Zone.TryChangeFootprint(Actor, "0,0"));
            Assert.True(Noise.RecentAtCurrentCell(Actor, Zone, 10));
            Clock.AdvanceClock(11);
            Assert.False(Noise.RecentAtCurrentCell(Actor, Zone, 10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnUnregisteredBodyEditCannotAuthorizeALocatedSound(bool markAgain)
        {
            Noise.Mark(Actor);
            Actor.GetPart<SpatialFootprintPart>().CellsRaw = Wide;
            Assert.False(Zone.IsFootprintCurrent(Actor));
            if (markAgain) Noise.Mark(Actor);
            Assert.False(Noise.RecentAtCurrentCell(Actor, Zone, 10));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TransactionalNoiseRestorePreservesTheExactOldShapeKeyIncludingAbsence(bool hadBodyKey)
        {
            Noise.Mark(Actor);
            if (!hadBodyKey) Actor.Properties.Remove(NoiseBodyKey);
            var beforeStrings = new Dictionary<string, string>(Actor.Properties);
            var beforeInts = new Dictionary<string, int>(Actor.IntProperties);
            var previous = Noise.Capture(Actor);
            Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            Clock.AdvanceClock(1);
            Noise.Mark(Actor);
            previous.Restore(Actor);
            CollectionAssert.AreEquivalent(beforeStrings, Actor.Properties);
            CollectionAssert.AreEquivalent(beforeInts, Actor.IntProperties);
            Assert.False(Noise.RecentAtCurrentCell(Actor, Zone, 10));
        }

        [Test]
        public void UnplacedEmissionClearsTheOldBodyStampAlongWithItsCoordinates()
        {
            Noise.Mark(Actor);
            Assert.True(Actor.Properties.ContainsKey(NoiseBodyKey));
            Assert.True(Zone.RemoveEntity(Actor));
            Noise.Mark(Actor);
            Assert.False(Actor.Properties.ContainsKey(NoiseBodyKey));
            Assert.False(Actor.Properties.ContainsKey(Noise.SourceZoneProperty));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WarmNoiseEmissionAndLocatedQueriesDoNotAllocatePerStep(bool wide)
        {
            if (wide) Assert.True(Zone.TryChangeFootprint(Actor, Wide));
            for (int i = 0; i < 100; i++) { Noise.Mark(Actor); Noise.RecentAtCurrentCell(Actor, Zone, 10); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            int found = 0;
            for (int i = 0; i < 1000; i++)
            {
                Noise.Mark(Actor);
                if (Noise.RecentAtCurrentCell(Actor, Zone, 10)) found++;
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(1000, found);
            Assert.Zero(allocated);
        }
    }
}

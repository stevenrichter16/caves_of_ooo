using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabSoundArrivalTests : FiftyWorldFixture
    {
        [SetUp] public void Prepare()
        {
            Clock.AdvanceClock(100);
            Actor.IntProperties.Remove(Noise.Property);
        }
        [TearDown] public void ClearEffects() { AsciiFxBus.Clear(); }

        Entity Hunter(string body)
        {
            var hunter = Factory.CreateEntity("PaleStalker");
            hunter.AddPart(new SpatialFootprintPart { CellsRaw = body });
            Assert.True(Zone.AddEntity(hunter, 16, 10));
            var brain = hunter.GetPart<BrainPart>();
            brain.CurrentZone = Zone; brain.SightRadius = 4; brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies: false); brain.Target = null;
            return hunter;
        }

        void Throw(int y)
        {
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, 16, y, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(result.ActionCommitted);
            Assert.AreEqual((16, y), Zone.GetEntityPosition(bone));
        }

        static void Tick(Entity hunter)
        {
            var turn = GameEvent.New("TakeTurn");
            try { hunter.FireEvent(turn); }
            finally { turn.Release(); }
        }

        [TestCase("0,0", 4, 14)]
        [TestCase("0,0;0,1;0,2", 2, 12)]
        [TestCase("0,2", 2, 12)]
        public void InvestigationEndsOnFirstOccupiedContact(string body, int steps, int finalAnchorY)
        {
            var hunter = Hunter(body); Throw(14);
            var hearing = hunter.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(8, hearing.InvestigationRemaining);
            for (int i = 0; i < steps; i++) Tick(hunter);
            Assert.AreEqual((16, finalAnchorY), Zone.GetEntityPosition(hunter));
            Assert.Zero(SpatialQuery.DistanceToCell(Zone, hunter, 16, 14));
            Assert.Zero(hearing.InvestigationRemaining, "Physical contact completes the location investigation.");
            Tick(hunter);
            Assert.AreEqual((16, finalAnchorY), Zone.GetEntityPosition(hunter), "No extra anchor-centering step.");
            Assert.Null(hunter.GetPart<BrainPart>().Target);
        }

        [TestCase("0,0;0,1;0,2")]
        [TestCase("0,2")]
        public void AlreadyOccupiedSoundCellClearsWithoutAnotherMove(string body)
        {
            var hunter = Hunter(body); Throw(14);
            // Explicit placement isolates the already-arrived branch.
            Assert.True(Zone.MoveEntity(hunter, 16, 12));
            Assert.Zero(SpatialQuery.DistanceToCell(Zone, hunter, 16, 14));
            Tick(hunter);
            Assert.AreEqual((16, 12), Zone.GetEntityPosition(hunter));
            Assert.Zero(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }

        [Test]
        public void EmptyAnchorDoesNotPretendToTouchTheSound()
        {
            var hunter = Hunter("0,2"); Throw(10);
            var hearing = hunter.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(8, hearing.InvestigationRemaining);
            Assert.AreEqual(2, SpatialQuery.DistanceToCell(Zone, hunter, 16, 10));
            Tick(hunter);
            Assert.AreEqual((16, 9), Zone.GetEntityPosition(hunter));
            Assert.AreEqual(7, hearing.InvestigationRemaining);
            Tick(hunter);
            Assert.AreEqual((16, 8), Zone.GetEntityPosition(hunter));
            Assert.Zero(SpatialQuery.DistanceToCell(Zone, hunter, 16, 10));
            Assert.Zero(hearing.InvestigationRemaining);
        }

        [Test]
        public void BlockedOffsetBodySpendsItsFiniteBudgetWithoutFalseArrival()
        {
            var hunter = Hunter("0,2");
            for (int y = 11; y <= 13; y++)
            for (int x = 15; x <= 17; x++)
                if (x != 16 || y != 12) Place("StoneWall", x, y);
            Throw(10);
            var hearing = hunter.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(8, hearing.InvestigationRemaining);
            for (int i = 0; i < HuntsBySoundPart.InvestigationActions; i++)
            {
                Tick(hunter);
                Assert.AreEqual((16, 10), Zone.GetEntityPosition(hunter));
                Assert.AreEqual(2, SpatialQuery.DistanceToCell(Zone, hunter, 16, 10));
                Assert.AreEqual(HuntsBySoundPart.InvestigationActions - i - 1, hearing.InvestigationRemaining);
            }
        }
    }
}

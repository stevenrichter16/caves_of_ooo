using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SillProvisionerDutyTests : FiftyWorldFixture
    {
        Entity keeper, stall, bed;
        BrainPart brain;
        Cell home;

        sealed class AlwaysOfferFurniture : Random
        {
            public override int Next(int maxValue) => 0;
        }

        [SetUp] public void OpenTheLarder()
        {
            var world = OverworldZoneManager.CreateDetached(Factory, 84, true);
            world.SetActiveZone("Overworld.10.10.0");
            Zone = world.ActiveZone;
            keeper = Zone.GetReadOnlyEntitiesWithPart<TraderPart>().Single(e => e.BlueprintName == "Provisioner");
            home = Zone.GetEntityCell(keeper);
            stall = Zone.GetCell(home.X - 2, home.Y).Objects.Single(e => e.BlueprintName == "MarketStall");
            foreach (var entity in Zone.GetAllEntities().Where(e => e != keeper &&
                (e.HasPart<BrainPart>() || e.HasPart<BedPart>() || e.HasPart<ChairPart>())).ToArray())
                Zone.RemoveEntity(entity);
            brain = keeper.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new AlwaysOfferFurniture();
            brain.Stay(home.X, home.Y);
            bed = Place("Bed", 41, 7);
            Assert.True(Zone.MoveEntity(keeper, 41, 7));
            Assert.True(keeper.ApplyEffect(new SittingEffect(bed)));
            bed.GetPart<BedPart>().FinalizeLoad(null);
            Assert.True(bed.GetPart<BedPart>().Occupied, "The saved sleeper owns the bed reservation.");
        }

        void SetTick(int tick) => Clock.RestoreSavedState(tick, false, null, null);
        void Turn() => keeper.FireEventAndRelease(GameEvent.New("TakeTurn"));

        [TestCase(6000)] [TestCase(6440)]
        public void SavedSeatedKeeperReleasesTheirBedWalksHomeAndKeepsTheirStock(int tick)
        {
            var pack = keeper.GetPart<InventoryPart>();
            var stock = pack.Objects.ToArray();
            int drams = keeper.GetIntProperty(TradeSystem.CURRENCY_PROP);
            SetTick(tick);
            Turn();
            Assert.False(keeper.HasEffect<SittingEffect>());
            Assert.False(bed.GetPart<BedPart>().Occupied);
            int steps = 0;
            for (int turn = 0; turn < 40; turn++)
            {
                var from = Zone.GetEntityCell(keeper);
                Turn();
                var to = Zone.GetEntityCell(keeper);
                Assert.LessOrEqual(Math.Max(Math.Abs(from.X - to.X), Math.Abs(from.Y - to.Y)), 1);
                if (from != to) steps++;
                if (to == home) break;
            }
            Assert.Greater(steps, 1);
            Assert.AreSame(home, Zone.GetEntityCell(keeper));
            for (int i = 0; i < 5; i++) Turn();
            Assert.AreSame(home, Zone.GetEntityCell(keeper));
            Assert.False(bed.GetPart<BedPart>().Occupied, "Even a guaranteed idle offer must not lure the daytime keeper away.");
            CollectionAssert.AreEqual(stock, pack.Objects);
            Assert.AreEqual(drams, keeper.GetIntProperty(TradeSystem.CURRENCY_PROP));
        }

        [TestCase(5520)] [TestCase(5990)]
        public void OffHoursPreserveTheOriginalSeatAndInPersonTrade(int tick)
        {
            SetTick(tick);
            for (int i = 0; i < 6; i++) Turn();
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Assert.True(bed.GetPart<BedPart>().Occupied);
            Assert.False(TradeSystem.TraderUnableToTrade(keeper, out _));
            Assert.True(TradeSystem.FireStartTradeEvent(Actor, keeper));
        }

        [TestCase("gone")] [TestCase("moved")] [TestCase("duplicate stall")]
        [TestCase("duplicate keeper")] [TestCase("other service")] [TestCase("no saved post")]
        public void InvalidWorkplaceCannotRouseTheKeeper(string change)
        {
            SetTick(6440);
            var at = Zone.GetEntityCell(stall);
            switch (change)
            {
                case "gone": Zone.RemoveEntity(stall); break;
                case "moved": Zone.MoveEntity(stall, at.X, at.Y + 1); break;
                case "duplicate stall": Place("MarketStall", at.X, at.Y); break;
                case "duplicate keeper": Place("Provisioner", 39, 7); break;
                case "other service": keeper.GetPart<TraderPart>().StockTable = "FarmerStock"; break;
                case "no saved post": brain.Stay(41, 7); break;
            }
            for (int i = 0; i < 3; i++) Turn();
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Assert.True(bed.GetPart<BedPart>().Occupied);
            Assert.False(SillProvisionerDuty.IsCounter(stall, Zone));
        }

        [TestCase(false)] [TestCase(true)]
        public void ARecruitedKeeperRetainsTheirStayOrderAcrossSeparation(bool separated)
        {
            Assert.True(Actor.SpatialZone.RemoveEntity(Actor));
            Assert.True(Zone.AddEntity(Actor, 41, 8));
            Actor.GetPart<BrainPart>().CurrentZone = Zone;
            var order = new RecruitedEffect(Actor) { StayHere = true };
            Assert.True(keeper.ApplyEffect(order));
            if (separated)
            {
                Assert.True(Zone.RemoveEntity(Actor));
                var away = new Zone("away");
                Assert.True(away.AddEntity(Actor, 10, 10));
                Actor.GetPart<BrainPart>().CurrentZone = away;
            }
            SetTick(6440);
            for (int i = 0; i < 3; i++) Turn();
            Assert.AreSame(Actor, brain.PartyLeader);
            Assert.AreSame(order, keeper.GetEffect<RecruitedEffect>());
            Assert.True(order.StayHere);
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Assert.False(SillProvisionerDuty.IsCounter(stall, Zone));
        }

        sealed class InterruptingDuty : Part
        {
            public int Opportunities;
            public override bool HandleEvent(GameEvent ev)
            {
                if (ev.ID != AIBoredEvent.ID) return true;
                Opportunities++;
                return false;
            }
        }

        [Test] public void TheNextIdleTurnCanYieldMidWalkToAnotherDuty()
        {
            SetTick(6440);
            var start = Zone.GetEntityCell(keeper);
            for (int i = 0; i < 4 && Zone.GetEntityCell(keeper) == start; i++) Turn();
            var midwalk = Zone.GetEntityCell(keeper);
            Assert.AreNotSame(start, midwalk);
            Assert.AreNotSame(home, midwalk);
            var otherDuty = new InterruptingDuty();
            keeper.AddPart(otherDuty);
            Turn();
            Assert.AreEqual(1, otherDuty.Opportunities);
            Assert.AreSame(midwalk, Zone.GetEntityCell(keeper));
        }

        [Test] public void AnOccupiedPostWaitsForARealOpening()
        {
            var obstruction = Place("StoneWall", home.X, home.Y);
            SetTick(6440);
            var at = Zone.GetEntityCell(keeper);
            for (int i = 0; i < 8; i++) Turn();
            Assert.AreSame(at, Zone.GetEntityCell(keeper));
            Assert.True(Zone.RemoveEntity(obstruction));
            for (int i = 0; i < 40 && Zone.GetEntityCell(keeper) != home; i++) Turn();
            Assert.AreSame(home, Zone.GetEntityCell(keeper));
        }
    }
}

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
        Zone partyOrigin;

        sealed class AlwaysOfferFurniture : Random
        {
            public override int Next(int maxValue) => 0;
        }

        [SetUp] public void OpenTheLarder()
        {
            partyOrigin = Zone;
            var world = OverworldZoneManager.CreateDetached(Factory, 84, true);
            world.SetActiveZone("Overworld.10.10.0");
            Zone = world.ActiveZone;
            keeper = Zone.GetReadOnlyEntitiesWithPart<TraderPart>().Single(e => e.BlueprintName == "Provisioner");
            home = Zone.GetEntityCell(keeper);
            stall = Zone.GetCell(home.X - 2, home.Y).Objects.Single(e => e.BlueprintName == "MarketStall");
            Zone.GetEntityCell(stall).Explored = Zone.GetEntityCell(stall).IsVisible = true;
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

        [TestCase("gone")] [TestCase("moved")] [TestCase("outside the shop")] [TestCase("duplicate stall")]
        [TestCase("duplicate keeper")] [TestCase("other service")] [TestCase("no saved post")]
        [TestCase("carried")] [TestCase("dead keeper")] [TestCase("different settlement")]
        public void InvalidWorkplaceCannotRouseTheKeeper(string change)
        {
            SetTick(6440);
            var at = Zone.GetEntityCell(stall);
            switch (change)
            {
                case "gone": Zone.RemoveEntity(stall); break;
                case "moved": Zone.MoveEntity(stall, at.X, at.Y + 1); break;
                case "outside the shop":
                    Assert.True(Zone.MoveEntity(stall, 2 * home.X - at.X, home.Y));
                    Zone.GetEntityCell(stall).Explored = Zone.GetEntityCell(stall).IsVisible = true;
                    break;
                case "duplicate stall": Place("MarketStall", at.X, at.Y); break;
                case "duplicate keeper": Place("Provisioner", 39, 7); break;
                case "other service": keeper.GetPart<TraderPart>().StockTable = "FarmerStock"; break;
                case "no saved post": brain.Stay(41, 7); break;
                case "carried": stall.GetPart<PhysicsPart>().InInventory = Actor; break;
                case "dead keeper": keeper.GetStat("Hitpoints").BaseValue = 0; break;
                case "different settlement": keeper.Properties["SettlementId"] = "Overworld.2.3.0"; break;
            }
            for (int i = 0; i < 3; i++) Turn();
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Assert.True(bed.GetPart<BedPart>().Occupied);
            StringAssert.DoesNotContain("from Dawn through Height", stall.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(stall)));
        }

        [TestCase(false)] [TestCase(true)]
        public void ARecruitedKeeperRetainsTheirStayOrderAcrossSeparation(bool separated)
        {
            Assert.True(partyOrigin.RemoveEntity(Actor));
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
            StringAssert.DoesNotContain("from Dawn through Height", stall.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(stall)));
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

        [Test] public void ASideStepForPassageStillHoldsUntilTheRequesterGetsThrough()
        {
            Assert.True(partyOrigin.RemoveEntity(Actor));
            Assert.True(Zone.AddEntity(Actor, 41, 8));
            var courtesy = keeper.GetPart<CivilianCourtesyPart>();
            if (courtesy == null) keeper.AddPart(courtesy = new CivilianCourtesyPart());
            courtesy.PassageRequester = Actor;
            Actor.Properties["CivilianCourtesy.Resident"] = keeper.ID;
            Actor.IntProperties["CivilianCourtesy.InputActions"] = 2;
            SetTick(6440);
            Turn();
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Clock.RestoreSavedState(6440, true, Actor, new System.Collections.Generic.List<TurnManager.SavedTurnEntry>
            { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            Clock.EndTurn(Actor, Zone);
            Turn();
            Assert.AreSame(bed, keeper.GetEffect<SittingEffect>()?.Furniture);
            Clock.RestoreSavedState(6440, true, Actor, new System.Collections.Generic.List<TurnManager.SavedTurnEntry>
            { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            Clock.EndTurn(Actor, Zone);
            Turn();
            Assert.False(keeper.HasEffect<SittingEffect>());
        }

        [Test] public void AThreatDuringTheWalkOwnsTheNextTurn()
        {
            SetTick(6440);
            Turn();
            Turn();
            var at = Zone.GetEntityCell(keeper);
            Assert.AreNotSame(home, at);
            Assert.False(keeper.HasEffect<SittingEffect>());
            var threat = Place("Villager", at.X, at.Y + 1);
            brain.SetPersonallyHostile(threat, false);
            brain.InvalidateHostileCache();
            Turn();
            Assert.AreSame(threat, brain.Target);
            Assert.That(brain.GetGoalsSnapshot().Any(g => g is KillGoal || g is FleeGoal), Is.True);
        }

        [Test] public void AfterHoursTheKeeperAtTheCounterMayTakeAnOrdinaryBedOfferAgain()
        {
            SetTick(6440);
            for (int i = 0; i < 40 && Zone.GetEntityCell(keeper) != home; i++) Turn();
            Assert.AreSame(home, Zone.GetEntityCell(keeper));
            SetTick(6600);
            Turn();
            Assert.True(bed.GetPart<BedPart>().Occupied);
            Assert.True(brain.GetGoalsSnapshot().Any(goal => goal is DelegateGoal));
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

        [TestCase(false)] [TestCase(true)]
        public void BreakingTheWallBehindTheKeeperLeavesTheirCounterInService(bool counterToEast)
        {
            if (counterToEast)
            {
                // The ordinary town stamp reverses the court's counter and keeper positions.
                var westPost = Zone.GetEntityCell(stall);
                Assert.True(Zone.MoveEntity(stall, home.X, home.Y));
                home = westPost;
                brain.Stay(home.X, home.Y);
            }
            var counterCell = Zone.GetEntityCell(stall);
            counterCell.Explored = counterCell.IsVisible = true;
            string ReadCounter() => stall.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, counterCell);
            StringAssert.Contains("from Dawn through Height", ReadCounter());

            var wallCell = Zone.GetCell(home.X - Math.Sign(counterCell.X - home.X), home.Y);
            var wall = wallCell.Objects.Single(e => e.BlueprintName == "StoneWall");
            Assert.True(partyOrigin.RemoveEntity(Actor));
            Assert.True(Zone.AddEntity(Actor, home.X, home.Y + 1));
            Assert.True(DestructionSystem.IsWithinStrikeReach(Actor, wall, Zone));
            var rng = new Random(84);
            int swings = wall.GetPart<DestructiblePart>().HP;
            while (swings-- > 0 && Zone.GetEntityCell(wall) != null)
                DestructionSystem.StrikeStructure(wall, Actor, Zone, rng);
            Assert.IsNull(Zone.GetEntityCell(wall));
            Assert.AreSame(counterCell, Zone.GetEntityCell(stall));
            StringAssert.Contains("from Dawn through Height", ReadCounter());

            SetTick(6440);
            for (int i = 0; i < 40 && Zone.GetEntityCell(keeper) != home; i++) Turn();
            Assert.AreSame(home, Zone.GetEntityCell(keeper));
            Assert.False(bed.GetPart<BedPart>().Occupied);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class RoadsideTests
    {
        [Test]
        public void BenchMentionsOnlyAnAvailableTimberOfferAndNeverPostsIt()
        {
            Begin();
            var bench = Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            var context = new DescribeContext { Full = true, Owner = bench, Viewer = Player, Zone = Zone, Cell = Zone.GetEntityCell(bench) };
            string Read() => bench.GetPart<PackableFixturePart>().DescribeState(context) ?? "";
            StringAssert.DoesNotContain("passing porters", Read());
            var timber = Supply("SalvagedTimber", 2);
            StringAssert.Contains("passing porters", Read());
            Assert.False(box.HasPart<RoadsideOfferPart>());
            Zone.GetEntityCell(box).IsVisible = false;
            StringAssert.DoesNotContain("passing porters", Read());
            Zone.GetEntityCell(box).IsVisible = true;
            Post(Player, box, "Timber", 2);
            StringAssert.DoesNotContain("passing porters", Read());
            Post(Player, box, "Timber", -1);
            StringAssert.Contains("passing porters", Read());
            timber.GetPart<StackerPart>().StackCount = 1;
            StringAssert.DoesNotContain("passing porters", Read());
        }

        [TestCase("cancel")] [TestCase("move")] [TestCase("station")]
        [TestCase("grade")] [TestCase("lock")] [TestCase("remove")] [TestCase("afford")]
        public void AChangedOfferDoesNotUnwindTheEarlierSale(string change)
        {
            Begin();
            var bench = Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            var timber = Supply("SalvagedTimber", 4);
            Supply("DriedMeat");
            Worker.GetStat("Hitpoints").BaseValue = 20;
            Post(Player, box, "Meal", 1);
            Post(Player, box, "Timber", 2);
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Meal"), tx)));
            var paid = box.GetProperty("RoadsideReceipt");
            var grant = Grant("Timber");
            switch (change)
            {
                case "cancel": Post(Player, box, "Timber", -1); break;
                case "move": Assert.True(Zone.MoveEntity(box,18,9)); break;
                case "station": bench.GetPart<InstallablePart>().State = InstallablePart.Loose; break;
                case "grade":
                    timber.AddPart(new ThermalPart { Temperature = 500, FlameTemperature = 200 });
                    Assert.True(timber.GetPart<ThermalPart>().IsAflame); break;
                case "lock": box.GetPart<ContainerPart>().Locked = true; break;
                case "remove": Assert.True(box.GetPart<ContainerPart>().RemoveItem(timber)); break;
                case "afford": TradeSystem.SetDrams(Worker, 1); break;
            }
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(grant, tx)));
            Assert.AreEqual(paid, box.GetProperty("RoadsideReceipt"));
            Assert.AreEqual(2, TradeSystem.GetDrams(Player));
            Assert.AreEqual(4, BarterDeal.Units(timber));
            Assert.AreEqual(1, Visitor.Purchases);
            var status = new List<string>();
            RoadsideActions.Describe(box, status);
            if (change == "move") Assert.That(status, Has.Some.Contains("box moved"));
            if (change == "station") Assert.That(status, Has.Some.Contains("bench unavailable"));
            if (change == "lock") Assert.That(status, Has.Some.Contains("access closed"));
            if (change == "remove") Assert.That(status, Has.Some.Contains("stock removed"));
            Away();
            TurnManager.Active.AdvanceClock(20);
            if (change == "afford") Assert.AreEqual("cannot afford", grant.Refusal);
            Assert.AreEqual(1, Worker.GetPart<JourneyPart>().Cursor);
        }

        [TestCase("seller")] [TestCase("buyer")] [TestCase("relock")] [TestCase("payment")]
        public void RetractPartialSaleBeforeIndependentHolderLoss(string loss)
        {
            Begin();
            Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            var timber = Supply("SalvagedTimber", 4);
            Post(Player, box, "Timber", 2);
            var pack = Worker.GetPart<InventoryPart>();
            var tx = new InventoryTransaction();
            Assert.True(Visitor.TryStage(Grant("Timber"), tx));
            Assert.AreEqual(2, BarterDeal.Units(timber));
            Assert.AreEqual(2, BarterDeal.Units(pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber")));
            if (loss == "seller") DestructionSystem.Destroy(box, Player, Zone, "strike");
            if (loss == "buyer") CombatSystem.HandleDeath(Worker, Player, Zone);
            if (loss == "relock") box.GetPart<ContainerPart>().Locked = true;
            if (loss == "payment") tx.DeferCurrencyDebit(Worker, 8);
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.AreEqual(4, BarterDeal.Units(timber));
            Assert.False(pack.Objects.Any(e => e.BlueprintName == "SalvagedTimber"));
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
            if (loss == "seller")
            {
                Assert.AreSame(Zone, timber.SpatialZone);
                Assert.AreSame(timber, Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SalvagedTimber"));
                Assert.IsNull(timber.GetPart<PhysicsPart>().InInventory);
                Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            }
            else
            {
                Assert.AreSame(box, timber.GetPart<PhysicsPart>().InInventory);
                Assert.AreSame(timber, box.GetPart<ContainerPart>().Contents.Single());
                Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "SalvagedTimber"));
            }
        }

        [TestCase("ok")] [TestCase("late")] [TestCase("full")] [TestCase("outbound")]
        [TestCase("release")] [TestCase("broken")] [TestCase("replace")] [TestCase("patrol")]
        public void SpareLoadNeedsTheAssignedGuardAndAnOpenReturn(string condition)
        {
            Begin();
            var stops = new FreightStopsPart { DutyID = "work", Deadline = 500, Stage = FreightStopStage.Empty };
            Worker.AddPart(stops);
            var guard = Fixture(f.Manager, Zone, Player, "CampGuard", 20, 9);
            Assert.True(Zone.AddEntity(f.Manager.Factory.CreateEntity("Grass"),19,9));
            void Assign(string key)
            {
                var action = InventorySystem.GetActions(Player, box).Single(r => r.Command?.StartsWith(key + "|") == true);
                Assert.True(InventorySystem.PerformAction(Player, box, action.Command, Zone));
            }
            Assign("AssignFieldGuard");
            var cord = Supply("KnotflaxCord", 3);
            Post(Player, box, "Return", 1);
            var offer = Grant("Return");
            switch (condition)
            {
                case "late": stops.Deadline = WorldClock.CurrentTick; break;
                case "full": Worker.GetPart<InventoryPart>().MaxWeight = 0; break;
                case "outbound": stops.Stage = FreightStopStage.Outbound; break;
                case "release": Assign("ReleaseFieldGuard"); break;
                case "broken": guard.ApplyEffect(new BrokenEffect()); break;
                case "replace": Assign("ReleaseFieldGuard"); Assign("AssignFieldGuard"); break;
                case "patrol":
                    Assign("ReleaseFieldGuard");
                    var passer = f.Manager.Factory.CreateEntity("Creature");
                    var duty = new GuardDutyPart();
                    passer.AddPart(duty);
                    Assert.True(Zone.AddEntity(passer, 18, 9));
                    passer.GetPart<BrainPart>().CurrentZone = Zone;
                    passer.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 50, Max = 50, Owner = passer };
                    Assert.True(PatrolArea.TryBind("post", 1, Zone, passer, new[] { Zone.GetCell(18,9), Zone.GetCell(17,9) },
                        Zone.GetCell(18,8), Zone.GetCell(18,10), out var walk));
                    Assert.True(duty.TryAssign("road", walk, "post", 1, Zone));
                    Assert.True(GuardCoverageRules.Serving(duty, Zone));
                    break;
            }
            bool sold = condition == "ok";
            Assert.AreEqual(sold, BusinessAction.Try(tx => Visitor.TryStage(offer, tx)));
            Assert.AreEqual(sold ? 2 : 3, BarterDeal.Units(cord));
            Assert.AreEqual(sold ? 2 : 1, TradeSystem.GetDrams(Player));
            if (sold)
            {
                var lot = Worker.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "KnotflaxCord");
                Assert.AreEqual(1, BarterDeal.Units(lot));
                Assert.AreSame(Worker, lot.GetPart<PhysicsPart>().InInventory);
                Assert.False(BusinessAction.Try(tx => Visitor.TryStage(offer, tx)));
            }
        }
    }
}

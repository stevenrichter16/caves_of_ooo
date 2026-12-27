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
        FirstHourAmbushSaveTests.Fixture f;
        Entity oldWorld, box;
        TurnManager oldTurns;
        Zone oldZone;
        Entity Worker => f.Actor;
        Entity Player => f.Player;
        RoadsideVisitorPart Visitor => Worker.GetPart<RoadsideVisitorPart>();
        Zone Zone => f.Zone;

        [SetUp] public void Start()
        {
            oldTurns = TurnManager.Active;
            oldWorld = TurnManager.World;
            oldZone = SettlementRuntime.ActiveZone;
            FactionManager.Initialize();
            f = new FirstHourAmbushSaveTests.Fixture("GleanersPorter", false);
            SettlementRuntime.ActiveZone = f.Zone;
            JourneyBindingTests.Prepare(f);
            Worker.AddPart(new RoadsideVisitorPart());
            TradeSystem.SetDrams(Worker, 8);
            TradeSystem.SetDrams(Player, 1);
            Assert.True(Zone.MoveEntity(Player, 19, 10));
            TurnManager.World = new Entity { ID = "road-test", BlueprintName = "World" };
            TurnManager.World.AddPart(new JourneySchedulePart());
            box = Fixture(f.Manager, Zone, Player, "CampBox", 19, 9);
        }

        [TearDown] public void End()
        {
            f?.Dispose();
            TurnManager.World = oldWorld;
            SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldTurns);
            FactionManager.Reset();
        }

        internal static Entity Fixture(OverworldZoneManager map, Zone zone, Entity player, string blueprint, int x, int y)
        {
            var item = map.Factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(item, x, y));
            item.AddPart(new InstallablePart { State = InstallablePart.Installed, Mode = InstallablePart.Portable });
            item.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin, InstallationId = "player:" + item.ID });
            item.GetPart<PackableFixturePart>().SetTick = WorldClock.CurrentTick;
            if (blueprint == "CampBedroll") item.AddPart(new BedPart { Owner = player.ID });
            item.GetPart<PhysicsPart>().Solid = blueprint == "CampBox";
            item.GetPart<PhysicsPart>().Takeable = false;
            zone.GetEntityCell(item).Explored = zone.GetEntityCell(item).IsVisible = true;
            return item;
        }

        internal static void Post(Entity host, Entity target, string key, int fee)
        {
            var zone = target.SpatialZone;
            var cell = zone.GetEntityCell(target);
            var actions = WorldInteractionSystem.GatherCellActions(target, cell, host);
            string prefix = "Roadside|" + target.ID + "|" + key + "|" + (fee < 0 ? "cancel" : "offer|" + fee) + "|";
            var row = actions.SingleOrDefault(a => a.Command?.StartsWith(prefix, StringComparison.Ordinal) == true);
            Assert.NotNull(row, prefix + " among " + string.Join(", ", actions.Select(a => a.Command)));
            Assert.True(InventorySystem.PerformAction(host, row.Via ?? target, row.Command, zone), row.Command);
        }

        Entity Supply(string kind, int count = 1)
        {
            var item = f.Manager.Factory.CreateEntity(kind);
            if (item.GetPart<StackerPart>() is { } stack) stack.StackCount = count;
            if (item.GetPart<WaterskinPart>() is { } skin) skin.Charges = count;
            Assert.True(box.GetPart<ContainerPart>().AddItem(item));
            return item;
        }

        void Begin(int tick = 0, TravelPoint[] path = null)
        {
            TurnManager.Active.RestoreSavedState(tick, true, Player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Player, Energy = 1000 } });
            JourneyBindingTests.Bind(f, path ?? new[] { new TravelPoint(Zone.ZoneID,20,10), new TravelPoint(Zone.ZoneID,21,10) });
            Assert.True(BusinessAction.Try(tx => TurnManager.World.GetPart<JourneySchedulePart>().TryEnroll(Worker, tx)));
        }

        void Away()
        {
            var away = new Zone("Overworld.1.0.0");
            Assert.True(Zone.TryTransferEntityTo(Player, away, 2, 2));
            f.Manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
        }

        void Resume()
        {
            var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("post", "road", f.Manager,
                TurnManager.Active, Player, world: TurnManager.World));
            TurnManager.World = state.World;
            f.Manager = state.ZoneManager;
            SettlementRuntime.ActiveZone = f.Manager.ActiveZone;
            f.Actor = state.World.GetPart<JourneySchedulePart>().Workers.Single();
            f.Player = state.Player;
            f.Zone = Worker.SpatialZone;
            box = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CampBox");
        }

        RoadsideOfferPart Grant(string key) => box.Parts.OfType<RoadsideOfferPart>().Single(x => x.Service == key);

        [TestCase(false)]
        [TestCase(true)]
        public void FirstPostableMealHintsOnceOnDepositButKeepsTheFoodPrivate(bool ledger)
        {
            Begin();
            if (!Player.HasPart<InventoryPart>()) Player.AddPart(new InventoryPart());
            var root = new UnityEngine.GameObject("roadside deposit");
            try
            {
                var ui = root.AddComponent<Rendering.PickupUI>();
                ui.PlayerEntity = Player;
                ui.CurrentZone = Zone;
                ui.UseLedgerView = ledger;
                var bin = box.GetPart<ContainerPart>();
                ui.Open(bin.Contents, box);
                const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance;

                string Deposit(string kind, int count = 1)
                {
                    var item = f.Manager.Factory.CreateEntity(kind);
                    if (item.GetPart<StackerPart>() is { } stack) stack.StackCount = count;
                    Assert.True(Player.GetPart<InventoryPart>().AddObject(item));
                    typeof(Rendering.PickupUI).GetMethod("StoreItem", hidden).Invoke(ui, new object[] { item });
                    var status = (string)typeof(Rendering.PickupUI).GetField("_statusMessage", hidden).GetValue(ui);
                    Assert.That(status, Does.StartWith("Stored "));
                    return status;
                }

                Assert.That(Deposit("Torch"), Does.Not.Contain("offer"));
                var message = Deposit("DriedMeat");
                Assert.That(message, Does.Contain("offer").And.Contain("meal"));
                if (ledger) Assert.That(message, Does.Contain("roadside meal from this box"));
                else Assert.LessOrEqual(message.Length, 44);
                Assert.IsFalse(box.HasPart<RoadsideOfferPart>());
                Assert.That(Deposit("DriedMeat"), Does.Not.Contain("offer"));
                Post(Player, box, "Meal", 0);
                Assert.That(Deposit("DriedMeat"), Does.Not.Contain("offer"));
                Assert.AreEqual(0, Grant("Meal").Fee);

                Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
                var timber = Deposit("SalvagedTimber", 2);
                Assert.That(timber, Does.Contain("offer").And.Contain("porters"));
                if (!ledger) Assert.LessOrEqual(timber.Length, 44);
                Assert.False(box.Parts.OfType<RoadsideOfferPart>().Any(p => p.Service == "Timber"));
                Assert.That(Deposit("SalvagedTimber", 2), Does.Not.Contain("offer"));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        public void RoadsideBedExplainsTheNightStopOnTheRollBeforeAndAfterPosting(int fee)
        {
            Begin();
            Fixture(f.Manager, Zone, Player, "CampBedroll", 20, 10);
            var row = RoadsideActions.Choices(Player, box, Zone).Single(e =>
                e.Key.EndsWith("|Bed|offer|" + fee, StringComparison.Ordinal));
            Assert.That(row.Hint, Does.Contain("on the bedroll").And.Contain("at night").And.Contain("two days"));
            if (fee == 4) StringAssert.Contains("pay", row.Hint);
            MessageLog.Clear();
            Post(Player, box, "Bed", fee);
            var posted = MessageLog.GetMessages().Single(m => m.Contains("Roadside offer posted"));
            Assert.That(posted, Does.Contain("on the bedroll").And.Contain("at night").And.Contain("two days"));
            if (fee == 4) StringAssert.Contains("pay", posted);
            Assert.AreEqual(fee, Grant("Bed").Fee);
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
            Assert.AreEqual(0, Visitor.Purchases);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void WorkerBesideTheBoxNeedsToBeOnTheBedrollAtNight(bool night, bool onRoll)
        {
            Begin(3 * WorldClock.BandLengthTicks - (night ? 0 : 1));
            Fixture(f.Manager, Zone, Player, "CampBedroll", onRoll ? 20 : 18, 10);
            Post(Player, box, "Bed", 0);
            Assert.AreEqual(night && onRoll, new RoadBed().Requested(Worker, Grant("Bed")));
        }

        [Test]
        public void ALoadedOfferCannotBeRedeemedAtTheSameCoordinatesInAnotherArea()
        {
            Begin(WorldClock.BandLengthTicks + 5);
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Supply("DriedMeat", 2);
            Post(Player, box, "Meal", 1);
            Resume();
            var grant = Grant("Meal");
            var meal = grant.Stock;
            var there = new Zone("Overworld.1.0.0");
            Assert.AreNotEqual(Zone.ZoneID, there.ZoneID);
            Assert.True(grant.Current(Worker, Zone));
            // Move both objects together. Their IDs, coordinates, separation,
            // stamps, health, fee and stock all still match.
            Assert.True(Zone.TryTransferEntityTo(box, there, 19, 9));
            Assert.True(Zone.TryTransferEntityTo(Worker, there, 20, 10));
            Assert.False(grant.StillPostedAt(box, there));
            Assert.False(grant.Current(Worker, there));
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(grant, tx)));
            Assert.AreSame(meal, grant.Stock);
            Assert.AreEqual(2, meal.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.Zero(Visitor.Purchases);
            Assert.IsNull(RoadsideActions.LastReceipt(box));

            Assert.True(there.TryTransferEntityTo(box, Zone, 19, 9));
            Assert.True(there.TryTransferEntityTo(Worker, Zone, 20, 10));
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(grant, tx)));
            Assert.AreEqual(2, TradeSystem.GetDrams(Player));
            Assert.AreEqual(1, Visitor.Purchases);
        }

        [TestCase("current")] [TestCase("expired")] [TestCase("moved")]
        public void ALoadedOfferIsGoodOnlyOnceAndAtItsOriginalBox(string change)
        {
            Begin(WorldClock.BandLengthTicks + 5);
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Supply("DriedMeat", 2);
            Post(Player, box, "Meal", 1);
            if (change == "expired") Grant("Meal").Until = WorldClock.CurrentTick;
            if (change == "moved") Assert.True(Zone.MoveEntity(box, 18, 9));
            Resume();
            bool current = change == "current";
            var grant = Grant("Meal");
            Assert.AreEqual(current, BusinessAction.Try(tx => Visitor.TryStage(grant, tx)));
            Assert.AreEqual(current ? 2 : 1, TradeSystem.GetDrams(Player));
            Assert.AreEqual(current ? 1 : 0, Visitor.Purchases);
            if (current) StringAssert.Contains(", Height", RoadsideActions.LastReceipt(box));
            else Assert.IsNull(RoadsideActions.LastReceipt(box));
            Resume();
            Assert.AreEqual(!current, box.HasPart<RoadsideOfferPart>());
            Assert.AreEqual(current ? 1 : 0, Visitor.Purchases);
            Assert.AreEqual(current ? 2 : 1, TradeSystem.GetDrams(Player));
        }

        [Test]
        public void ExpiredListingCanBeClearedAndRepostedWithoutReportingAVisit()
        {
            Begin(25);
            Supply("DriedMeat");
            Post(Player, box, "Meal", 1);
            var grant = Grant("Meal");
            grant.Until = WorldClock.CurrentTick;
            var row = RoadsideActions.Choices(Player, box, Zone).Single(e =>
                e.Key.EndsWith("|Meal|cancel", StringComparison.Ordinal));
            Assert.That(row.Hint, Does.Contain("expired").And.Contain("again"));
            Post(Player, box, "Meal", -1);
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
            Post(Player, box, "Meal", 0);
            Assert.AreEqual(0, Grant("Meal").Fee);
            Assert.AreEqual(WorldClock.CurrentTick + 2 * WorldClock.DayLengthTicks, Grant("Meal").Until);
        }

        [TestCase(0, "free")]
        [TestCase(1, "1 dram")]
        [TestCase(4, "4 drams")]
        public void PostingAndWithdrawingAMealGiveFeedbackWithoutSuggestingAVisit(int fee, string price)
        {
            var serving = Supply("DriedMeat");
            MessageLog.Clear();
            Post(Player, box, "Meal", fee);
            string posted = MessageLog.GetMessages().Single(m => m.Contains("Meal posted"));
            Assert.That(posted, Does.Contain(price).And.Contain("two days"));
            StringAssert.Contains(fee > 1 ? "above" : "beside", posted);
            Assert.AreEqual(fee, Grant("Meal").Fee);
            Assert.AreSame(serving, Grant("Meal").Stock);
            Post(Player, box, "Meal", -1);
            Assert.AreEqual(1, MessageLog.GetMessages().Count(m => m.Contains("Roadside offer withdrawn")));
            Assert.False(box.HasPart<RoadsideOfferPart>());
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents, serving);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RefusedOuterActionCannotAnnounceAPostOrWithdrawal(bool withdraw)
        {
            Supply("DriedMeat");
            if (withdraw) Post(Player, box, "Meal", 1);
            MessageLog.Clear();
            var entry = RoadsideActions.Choices(Player, box, Zone).Single(e =>
                e.Key.EndsWith(withdraw ? "|Meal|cancel" : "|Meal|offer|1", StringComparison.Ordinal));
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(RouteWorkMenu.Stage(box, Player, Zone, entry, tx));
                tx.DeferCurrencyDebit(Player, 2);
                Assert.Throws<InvalidOperationException>(() => tx.Commit());
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
            Assert.AreEqual(withdraw, box.HasPart<RoadsideOfferPart>());
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("Meal posted") || m.Contains("Roadside offer withdrawn")));
        }

        [TestCase(4, 8, "price declined")]
        [TestCase(1, 0, "cannot afford")]
        public void OnlyAWorkerWithANeedCanLeaveAPriceRefusal(int price, int funds, string expected)
        {
            Begin();
            var hp = Worker.GetStat("Hitpoints");
            hp.BaseValue = hp.Max;
            TradeSystem.SetDrams(Worker, funds);
            Supply("DriedMeat", 2);
            Post(Player, box, "Meal", price);
            var offer = Grant("Meal");
            bool Pass() => ((IJourneyReaction)Visitor).TryReact(Worker, f.Manager, TurnManager.Active);
            Assert.False(Pass());
            Assert.IsNull(offer.Refusal, "A healthy passerby had no use for a meal.");
            hp.BaseValue -= 5;
            Assert.False(Pass());
            Assert.AreEqual(expected, offer.Refusal);
            Assert.AreEqual(funds, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(2, BarterDeal.Units(offer.Stock));
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
        }

        [TestCase(0, "free", 1)]
        [TestCase(0, "free", 3)]
        [TestCase(1, "1 dram", 1)]
        [TestCase(1, "1 dram", 3)]
        public void PublicMealKeepsOnePricedSlipAcrossSaveAndAnotherService(int fee, string price, int portions)
        {
            Begin();
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Supply("DriedMeat", portions);
            Supply("Waterskin", 2);
            Post(Player, box, "Meal", fee);
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Meal"), tx)));

            List<string> Receipts()
            {
                var rows = new List<string>();
                if (PorterMealCache.Describe(Player, box, Zone) is string note) rows.Add(note);
                RoadsideActions.Describe(box, rows);
                return rows;
            }

            var rows = Receipts();
            Assert.AreEqual(1, rows.Count, string.Join("\n", rows));
            string slip = rows.Single();
            StringAssert.StartsWith("Day 1, " + WorldClock.BandName(WorldClock.GetBand(0), WorldMap.GetDepth(Zone.ZoneID)) + " · ", slip);
            Assert.That(slip, Does.Contain(Worker.GetDisplayName()).And.Contain("took one dried meat").And.Contain(price));
            Assert.AreEqual(1 + fee, TradeSystem.GetDrams(Player));
            Assert.AreEqual(portions - 1, box.GetPart<ContainerPart>().Contents
                .Where(item => item.BlueprintName == "DriedMeat").Sum(item => BarterDeal.Units(item)));

            Worker.ApplyEffect(new ParchedEffect());
            Post(Player, box, "Water", 0);
            Resume();
            Assert.AreEqual(1, Receipts().Count(row => row == slip));
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Water"), tx)));
            var after = Receipts();
            Assert.AreEqual(2, after.Count);
            CollectionAssert.Contains(after, slip);
            Assert.That(after.Single(s => s != slip), Does.Contain("drink").And.Contain("free"));
        }

        [Test]
        public void RepostingCannotBillTheSameWorkerForTwoServingsOnOneDuty()
        {
            Begin();
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Supply("DriedMeat", 3);
            Post(Player, box, "Meal", 1);
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Meal"), tx)));
            string first = box.GetProperty("RoadsideReceipt");
            Post(Player, box, "Meal", 1);
            Resume();
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(Grant("Meal"), tx)));
            Assert.AreEqual(first, box.GetProperty("RoadsideReceipt"));
            Assert.AreEqual(2, BarterDeal.Units(Grant("Meal").Stock));
            Assert.AreEqual(2, TradeSystem.GetDrams(Player));
            Assert.AreEqual(1, Visitor.Purchases);
        }

        [Test]
        public void NamedGuestKeepsTheServingAndNeverPaysTwice()
        {
            Begin();
            Worker.AddPart(new TravelCarePart());
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Zone.GetEntityCell(Worker).IsVisible = Zone.GetEntityCell(Worker).Explored = true;
            var meat = Supply("DriedMeat", 2);
            Post(Player, box, "Meal", 1);
            var board = Grant("Meal");
            var list = new InventoryActionList();
            PorterMealCache.AddActions(Player, box, Zone, list);
            var row = list.Actions.Single(r => r.Command.StartsWith("RoadMeal|") && r.Command.EndsWith("|1"));
            Assert.True(BusinessAction.Try(tx => PorterMealCache.TryAct(Player, box, Zone, row.Command, tx)));
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(board, tx)));
            Assert.True(BusinessAction.Try(tx => PorterMealCache.StageRoadMeal(Worker, box, Zone, tx)));
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(board, tx)));
            Assert.AreEqual(1, BarterDeal.Units(meat));
            Assert.AreEqual(2, TradeSystem.GetDrams(Player));
            Assert.AreEqual(7, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(1, Worker.GetPart<TravelCarePart>().Meals);
            Assert.AreEqual(0, Visitor.Purchases);
            Assert.AreSame(board, Grant("Meal"));
        }

        [Test]
        public void MealOnlyDutyDeclinesAFreeDrinkEvenAfterStaging()
        {
            Begin();
            Worker.ApplyEffect(new ParchedEffect());
            var bottle = Supply("Waterskin", 2);
            Post(Player, box, "Water", 0);
            var tx = new InventoryTransaction();
            Assert.True(Visitor.TryStage(Grant("Water"), tx));
            Visitor.AllowedService = "Meal";
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.False(BusinessAction.Try(t => Visitor.TryStage(Grant("Water"), t)));
            Away();
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(1, Worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(0, Visitor.Purchases);
            Assert.AreEqual(2, bottle.GetPart<WaterskinPart>().Charges);
        }

        [TestCase(true)] [TestCase(false)]
        public void AWorkingBenchTreatsTheSameConditionsAsApplyingACarriedDressing(bool working)
        {
            Begin();
            void Wound(Entity patient)
            {
                Assert.True(patient.ApplyEffect(new PoisonedEffect(10, "1d1")));
                Assert.True(patient.ApplyEffect(new BleedingEffect()));
            }
            Player.AddPart(new InventoryPart());
            Wound(Player);
            var carried = f.Manager.Factory.CreateEntity("SoddenFieldDressing");
            Assert.True(Player.GetPart<InventoryPart>().AddObject(carried));
            Assert.True(InventorySystem.PerformAction(Player, carried, SoddenDressingPart.ApplyCommand, Zone));
            Assert.False(Player.HasEffect<PoisonedEffect>() || Player.HasEffect<BleedingEffect>());
            Assert.False(Player.GetPart<InventoryPart>().Objects.Contains(carried));
            Wound(Worker);
            var bench = Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            Supply("SoddenFieldDressing");
            Post(Player, box, "Dressing", 2);
            if (!working) bench.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Away();
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(!working, Worker.HasEffect<PoisonedEffect>());
            Assert.AreEqual(!working, Worker.HasEffect<BleedingEffect>());
            Assert.AreEqual(working ? 0 : 1, Worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(working ? 0 : 1, box.GetPart<ContainerPart>().Contents.Count);
            Assert.AreEqual(working ? 3 : 1, TradeSystem.GetDrams(Player));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(1, Worker.GetPart<JourneyPart>().Cursor);
        }

        [TestCase("Meal", "DriedMeat", 1)]
        [TestCase("Water", "Waterskin", 1)]
        [TestCase("Dressing", "SoddenFieldDressing", 2)]
        [TestCase("Bed", null, 1)]
        public void FailedOuterPaymentReversesTheWholeService(string key, string material, int price)
        {
            Begin(WorldClock.DayLengthTicks - 30);
            if (key == "Bed") Fixture(f.Manager, Zone, Player, "CampBedroll", 20, 10);
            if (key == "Dressing") Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            Worker.GetStat("Hitpoints").BaseValue = 30;
            Worker.ApplyEffect(new ParchedEffect());
            Worker.ApplyEffect(new BleedingEffect());
            Entity stock = material == null ? null : Supply(material);
            Post(Player, box, key, price);
            var tx = new InventoryTransaction();
            var offer = Grant(key);
            Assert.True(Visitor.TryStage(offer, tx));
            Assert.False(Visitor.TryStage(offer, tx));
            tx.DeferCurrencyDebit(Worker, 8);
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.AreSame(offer, Grant(key));
            Assert.AreEqual(8, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.AreEqual(30, Worker.GetStatValue("Hitpoints"));
            Assert.True(Worker.HasEffect<ParchedEffect>());
            Assert.True(Worker.HasEffect<BleedingEffect>());
            Assert.False(Worker.HasEffect<SittingEffect>());
            Assert.AreEqual(0, Visitor.WakeTick);
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
            if (stock != null) Assert.AreSame(stock, offer.Stock);
            if (key == "Water") Assert.AreEqual(1, stock.GetPart<WaterskinPart>().Charges);
            Assert.True(BusinessAction.Try(t => Visitor.TryStage(offer, t)));
            Assert.False(BusinessAction.Try(t => Visitor.TryStage(offer, t)));
            Assert.AreEqual(1 + price, TradeSystem.GetDrams(Player));
            Assert.AreEqual(8 - price, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(1, Visitor.Purchases);
            Assert.False(box.HasPart<RoadsideOfferPart>());
            if (key == "Meal") Assert.Greater(Worker.GetStatValue("Hitpoints"), 30);
            if (key == "Water") Assert.False(Worker.HasEffect<ParchedEffect>());
            if (key == "Dressing") Assert.False(Worker.HasEffect<BleedingEffect>());
            if (key == "Bed") Assert.True(Worker.HasEffect<SittingEffect>());
        }

        [TestCase(false)] [TestCase(true)]
        public void OneActionPerServiceAndARealBedUntilDawn(bool denied)
        {
            Begin(WorldClock.DayLengthTicks - 60);
            var roll = Fixture(f.Manager, Zone, Player, "CampBedroll", 20, 10);
            Worker.GetStat("Hitpoints").BaseValue = 30;
            Worker.ApplyEffect(new ParchedEffect());
            Supply("Waterskin", 2); Supply("DriedMeat", 2);
            Post(Player, box, "Water", 1);
            Post(Player, box, "Meal", 0);
            Post(Player, box, "Bed", 1);
            if (denied) roll.GetPart<BedPart>().Owner = "private";
            Away();
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(1, Visitor.Purchases);
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.AreEqual(0, Worker.GetPart<JourneyPart>().Cursor);
            Resume();
            TurnManager.Active.AdvanceClock(20);
            Assert.AreEqual(denied ? 2 : 3, Visitor.Purchases);
            Assert.AreEqual(denied ? 2 : 3, TradeSystem.GetDrams(Player));
            Assert.False(Worker.HasEffect<ParchedEffect>());
            Assert.AreEqual(denied ? 0 : WorldClock.DayLengthTicks, Visitor.WakeTick);
            Assert.AreEqual(WorldClock.DayLengthTicks - 30, WorldClock.CurrentTick);
            Assert.AreEqual(denied ? 1 : 0, Worker.GetPart<JourneyPart>().Cursor);
            Resume();
            TurnManager.Active.AdvanceClock(50);
            Assert.False(Worker.HasEffect<SittingEffect>());
            Assert.False(Zone.GetReadOnlyEntitiesWithPart<BedPart>().Single().GetPart<BedPart>().Occupied);
            Assert.AreEqual(1, Worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(denied ? 2 : 3, TradeSystem.GetDrams(Player));
        }
    }
}

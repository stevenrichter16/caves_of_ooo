using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;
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

        [Test]
        public void GivingUpTheBoxEndsAnOfferWithoutDonatingTheMeal()
        {
            Begin();
            var food = Supply("DriedMeat");
            Post(Player, box, "Meal", 0);
            var offer = Grant("Meal");
            Assert.True(offer.Current(Worker, Zone));
            var cell = Zone.GetEntityCell(box);
            var release = WorldInteractionSystem.GatherCellActions(box, cell, Player)
                .Single(action => action.Name == "HandOverFixture");
            Assert.That(release.Hint, Does.Contain("roadside offers"));
            Assert.True(InventorySystem.PerformAction(Player, box, release.Command, Zone));
            Assert.AreSame(cell, Zone.GetEntityCell(box));
            Assert.False(HeldFixtureActions.IsPlayerHeld(box));
            Assert.False(offer.Current(Worker, Zone));
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents, food);
            Assert.Zero(Visitor.Purchases);
            Assert.False(InventorySystem.PerformAction(Player, box, release.Command, Zone));
        }

        [Test]
        public void AFreeMealMustCommitForTheCurrentPlayerWhileTheFavorIsOpen()
        {
            const string quest = "SillRoadSupper";
            Begin();
            var cards = new StoryletPart();
            var previous = StoryletPart.LocalPlayer;
            var old = StoryletPart.Current;
            var saved = StoryletRegistry.GetAll();
            try
            {
                StoryletRegistry.Reset();
                StoryletRegistry.LoadFromJson(UnityEngine.Resources.Load<UnityEngine.TextAsset>(
                    "Content/Data/Storylets/SillRoadSupper").text);
                StoryletPart.Current = cards;
                StoryletPart.LocalPlayer = Player;
                Supply("DriedMeat", 2);
                Post(Player, box, "Meal", 0);
                Assert.IsNull(cards.GetClosure(quest));
                cards.StartQuest(new QuestState { QuestId = quest });
                cards.OnTickEnd(null);
                Assert.True(cards.IsQuestActive(quest));
                Post(Player, box, "Meal", -1);
                Supply("Waterskin", 2);
                Post(Player, box, "Water", 0);
                Assert.True(cards.IsQuestActive(quest));
                StoryletPart.LocalPlayer = Worker;
                Post(Player, box, "Meal", 0);
                Assert.True(cards.IsQuestActive(quest));
                Post(Player, box, "Meal", -1);
                StoryletPart.LocalPlayer = Player;
                var stale = WorldInteractionSystem.GatherCellActions(box, Zone.GetEntityCell(box), Player)
                    .Single(a => a.Command?.StartsWith($"Roadside|{box.ID}|Meal|offer|0|", StringComparison.Ordinal) == true);
                var container = box.GetPart<ContainerPart>();
                var serving = container.Contents.Single(i => i.BlueprintName == "DriedMeat");
                Assert.True(container.RemoveItem(serving));
                Assert.False(InventorySystem.PerformAction(Player, stale.Via ?? box, stale.Command, Zone));
                Assert.True(cards.IsQuestActive(quest));
                Assert.True(container.AddItem(serving));
                Post(Player, box, "Meal", 0);
                Assert.True(cards.IsQuestCompleted(quest));
                Assert.True(string.IsNullOrEmpty(box.GetProperty("RoadsideReceipt")));
                Assert.AreEqual(2, BarterDeal.Units(serving));
                Worker.GetStat("Hitpoints").BaseValue = 10;
                Away();
                TurnManager.Active.AdvanceClock(10);
                Assert.AreEqual(1, Visitor.Purchases);
                Assert.AreEqual(1, BarterDeal.Units(serving));
                Assert.False(string.IsNullOrEmpty(box.GetProperty("RoadsideReceipt")));
            }
            finally
            {
                StoryletRegistry.Reset();
                foreach (var entry in saved) StoryletRegistry.Register(entry);
                StoryletPart.Current = old;
                StoryletPart.LocalPlayer = previous;
            }
        }

        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(1, 4)]
        public void MealNamesTheReachOfTheOfferAndNeverDivertsAnInjuredWorker(int distance, int fee)
        {
            Begin();
            if (distance == 2) box = Fixture(f.Manager, Zone, Player, "CampBox", 18, 9);
            Assert.AreEqual(distance, SpatialQuery.Distance(Zone, box, Worker));
            Worker.GetStat("Hitpoints").BaseValue = 10;
            var food = Supply("DriedMeat", 2);
            var cell = Zone.GetEntityCell(box);
            var quote = WorldInteractionSystem.GatherCellActions(box, cell, Player)
                .Single(a => a.Command?.StartsWith($"Roadside|{box.ID}|Meal|offer|{fee}|", StringComparison.Ordinal) == true);
            Post(Player, box, "Meal", fee);
            var offer = Grant("Meal");
            Assert.AreEqual(2 * WorldClock.DayLengthTicks, offer.Until - offer.Issued);
            Away();
            TurnManager.Active.AdvanceClock(10);

            bool served = distance == 1 && fee == 0;
            Assert.AreEqual(served ? 1 : 0, Visitor.Purchases);
            Assert.AreEqual(served ? 1 : 2, BarterDeal.Units(food));
            Assert.AreEqual(served ? 0 : 1, Worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(served, !string.IsNullOrEmpty(box.GetProperty("RoadsideReceipt")));
            Assert.AreEqual(fee == 4, offer.Refusal == "price declined");
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.That(quote.Hint, Does.Contain("worker").And.Contain("beside this box")
                .And.Contain("two days").And.Contain("route"));
        }

        List<string> BoxMenu()
        {
            var cell = Zone.GetEntityCell(box);
            cell.Explored = cell.IsVisible = true;
            return CavesOfOoo.Rendering.WorldActionMenuUI.BuildStatusLinesFor(box, cell, Zone, Player, summarizeCell: false);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        public void AVisitIsVisibleAtTheBoxAfterReturningAndReloading(int price)
        {
            Begin();
            Worker.GetStat("Hitpoints").BaseValue = 10;
            var food = Supply("DriedMeat", 2);
            Post(Player, box, "Meal", price);
            Assert.False(BoxMenu().Any(s => s.Contains(Worker.GetDisplayName())));
            Away();
            TurnManager.Active.AdvanceClock(10);
            Assert.True(Player.SpatialZone.TryTransferEntityTo(Player, Zone, 19, 10));
            f.Manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.AreEqual(price == 4 ? 2 : 1, BarterDeal.Units(food));
            void CheckReturn()
            {
                var lines = BoxMenu();
                if (price == 4)
                {
                    Assert.IsNull(box.GetProperty("RoadsideReceipt"));
                    Assert.That(lines, Has.Some.Contains("price declined"));
                    Assert.False(lines.Any(s => s.Contains(Worker.GetDisplayName())));
                    return;
                }
                var record = lines.Single(s => s.StartsWith("Last roadside visit", StringComparison.Ordinal));
                Assert.That(record, Does.Contain(Worker.GetDisplayName()));
                Assert.That(record, Does.Contain("Day 1").And.Contain("meal").And.Contain("dried meat")
                    .And.Contain(price == 0 ? "free" : "1 dram"));
                Assert.False(box.HasPart<RoadsideOfferPart>());
            }
            CheckReturn();
            Resume();
            CheckReturn();
        }

        [Test]
        public void AStandingBoxKeepsTheLastRealVisitInViewWhenTheHostOffersMore()
        {
            Begin();
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Supply("DriedMeat", 3);
            Post(Player, box, "Meal", 0);
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Meal"), tx)));
            var supper = box.GetProperty("RoadsideReceipt");
            Assert.That(BoxMenu(), Has.Some.Contains(supper));
            Supply("Waterskin", 2);
            Post(Player, box, "Water", 1);
            Worker.ApplyEffect(new ParchedEffect());
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Water"), tx)));
            var drink = box.GetProperty("RoadsideReceipt");
            Assert.That(drink, Does.Contain("drink").And.Contain("1 dram"));
            Assert.That(BoxMenu(), Has.None.Contains(supper));
            Fixture(f.Manager, Zone, Player, "CampBedroll", 20, 10);
            Fixture(f.Manager, Zone, Player, "CampBench", 20, 9);
            Fixture(f.Manager, Zone, Player, "CampGuard", 18, 9);
            Assert.True(Zone.AddEntity(f.Manager.Factory.CreateEntity("Grass"), 19, 9));
            var action = InventorySystem.GetActions(Player, box).Single(r => r.Command?.StartsWith("AssignFieldGuard|") == true);
            Assert.True(InventorySystem.PerformAction(Player, box, action.Command, Zone));
            Supply("SalvagedTimber", 4);
            Supply("SoddenFieldDressing");
            Supply("KnotflaxCord", 2);
            foreach (string key in new[] { "Meal", "Water", "Bed", "Dressing", "Timber", "Return" })
                Post(Player, box, key, 0);
            Assert.AreEqual(6, box.Parts.OfType<RoadsideOfferPart>().Count());
            var menu = BoxMenu();
            Assert.That(menu, Has.Some.Contains(drink));
            var full = new List<string>();
            StateReader.Collect(box, true, Zone, Zone.GetEntityCell(box), Player, full);
            var text = string.Join("\n", full);
            Assert.That(text, Does.Contain(drink).And.Contain("guarded return load").And.Contain("field dressing"));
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

        Entity StoredFlask(int amount)
        {
            var vessel = Supply("ClayFlask");
            var water = vessel.GetPart<LiquidVesselPart>();
            water.Volume = amount;
            water.LiquidId = amount == 0 ? "" : "water";
            return vessel;
        }

        [TestCase(1, 0)]
        [TestCase(12, 1)]
        public void OnePassingDrinkLeavesTheClayFlaskAndOnlyCostsOneMeasure(int amount, int fee)
        {
            Begin();
            var vessel = StoredFlask(amount);
            var flaskID = vessel.ID;
            Assert.True(Worker.ApplyEffect(new ParchedEffect()));
            Post(Player, box, "Water", fee);
            Assert.AreSame(vessel, Grant("Water").Stock);
            Resume();
            Assert.AreEqual(flaskID, Grant("Water").Stock.ID);
            Away();
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(1, Visitor.Purchases);
            Assert.False(Worker.HasEffect<ParchedEffect>());
            Assert.AreEqual(1 + fee, TradeSystem.GetDrams(Player));
            Assert.AreEqual(8 - fee, TradeSystem.GetDrams(Worker));
            Assert.Zero(Worker.GetPart<JourneyPart>().Cursor);
            Assert.False(box.HasPart<RoadsideOfferPart>());
            Resume();
            var left = box.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(flaskID, left.ID);
            Assert.AreEqual(amount - 1, left.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(amount == 1 ? "" : "water", left.GetPart<LiquidVesselPart>().LiquidId);
            Assert.That(box.GetProperty("RoadsideReceipt"), Does.Contain("clay flask")
                .And.Contain(fee == 0 ? "free" : "1 dram"));
        }

        [TestCase("empty")]
        [TestCase("oil")]
        [TestCase("brine")]
        [TestCase("frozen")]
        [TestCase("broken")]
        [TestCase("owned")]
        [TestCase("overfull")]
        [TestCase("two reservoirs")]
        public void APassingGuestOnlyGetsDrinkableWater(string scenario)
        {
            Begin();
            var vessel = StoredFlask(12);
            switch (scenario)
            {
                case "empty": WaterTransferActions.SetUnits(vessel, 0); break;
                case "oil":
                case "brine": vessel.GetPart<LiquidVesselPart>().LiquidId = scenario; break;
                case "frozen":
                    // Synthetic freezable vessel. Unmodified clay resisted the effect.
                    vessel.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" });
                    Assert.True(vessel.ApplyEffect(new FrozenEffect()));
                    Assert.True(vessel.HasEffect<FrozenEffect>());
                    break;
                case "broken": Assert.True(vessel.ApplyEffect(new BrokenEffect())); break;
                case "owned": vessel.SetTag("Owned"); break;
                case "overfull": vessel.GetPart<LiquidVesselPart>().Volume++; break;
                case "two reservoirs": vessel.AddPart(new WaterskinPart { Charges = 1 }); break;
            }
            Assert.False(WorldInteractionSystem.GatherCellActions(box, Zone.GetEntityCell(box), Player)
                .Any(a => a.Command?.StartsWith($"Roadside|{box.ID}|Water|") == true));
        }

        [TestCase("healthy")]
        [TestCase("expired")]
        [TestCase("withdrawn")]
        [TestCase("replaced")]
        [TestCase("liquid changed")]
        public void ADrinkMustStillBeWantedAndAuthorized(string scenario)
        {
            Begin();
            var vessel = StoredFlask(1);
            Post(Player, box, "Water", 1);
            var offer = Grant("Water");
            if (scenario != "healthy") Assert.True(Worker.ApplyEffect(new ParchedEffect()));
            switch (scenario)
            {
                case "withdrawn": Post(Player, box, "Water", -1); break;
                case "expired": offer.Until = WorldClock.CurrentTick; break;
                case "replaced":
                    Assert.True(box.GetPart<ContainerPart>().RemoveItem(vessel));
                    vessel = StoredFlask(1);
                    break;
                case "liquid changed":
                    var tx = new InventoryTransaction();
                    Assert.True(Visitor.TryStage(offer, tx));
                    vessel.GetPart<LiquidVesselPart>().LiquidId = "oil";
                    Assert.Throws<InvalidOperationException>(() => tx.Commit());
                    tx.Rollback();
                    break;
            }
            Assert.False(BusinessAction.Try(t => Visitor.TryStage(offer, t)));
            Assert.AreEqual(scenario != "healthy", Worker.HasEffect<ParchedEffect>());
            Assert.AreEqual(1, vessel.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(scenario == "liquid changed" ? "oil" : "water", vessel.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
            Assert.AreEqual(8, TradeSystem.GetDrams(Worker));
            Assert.Zero(Visitor.Purchases);
            Assert.IsNull(box.GetProperty("RoadsideReceipt"));
        }

        [Test]
        public void EveryPriceSelectsTheDisplayedSupply(
            [Values("dried meat", "wrapped field meal", "waterskin", "clay flask")] string name,
            [Values(0, 1, 4)] int price)
        {
            Begin();
            var supplies = new Dictionary<string, Entity>
            {
                ["dried meat"] = Supply("DriedMeat"),
                ["wrapped field meal"] = Supply("FieldMeal"),
                ["waterskin"] = Supply("Waterskin", 2),
                ["clay flask"] = StoredFlask(12)
            };
            var row = WorldMenuLayout.Target(box, Zone.GetEntityCell(box), Player)
                .Single(a => RoadsideActions.IsCommand(a.Command) && a.Display.Contains(name));
            string fee = price == 0 ? "free" : price == 1 ? "1 dram" : "4 drams";
            var option = row.WorldMenuOptions.Single(o => o.Label == fee);
            Assert.True(InventorySystem.PerformAction(Player, box, option.Action.Command, Zone));
            var actual = box.Parts.OfType<RoadsideOfferPart>().Single();
            Assert.AreSame(supplies[name], actual.Stock);
            Assert.AreEqual(price, actual.Fee);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AHostChoosesWhichVesselToShare(bool skinFirst)
        {
            Begin();
            var skin = skinFirst ? Supply("Waterskin", 2) : null;
            var flask = StoredFlask(12);
            skin ??= Supply("Waterskin", 2);
            var cell = Zone.GetEntityCell(box);
            var choices = WorldMenuLayout.Target(box, cell, Player)
                .Where(a => a.Command?.StartsWith($"Roadside|{box.ID}|Water|offer|") == true).ToArray();
            Assert.AreEqual(2, choices.Length);
            var offer = choices.Single(o => o.Display.Contains("clay flask"));
            var other = choices.Single(o => o.Display.Contains("waterskin"));
            Assert.True(InventorySystem.PerformAction(Player, box, offer.WorldMenuOptions[0].Action.Command, Zone));
            Assert.False(InventorySystem.PerformAction(Player, box, other.WorldMenuOptions[1].Action.Command, Zone));
            Assert.AreSame(flask, Grant("Water").Stock);
            Assert.True(Worker.ApplyEffect(new ParchedEffect()));
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(Grant("Water"), tx)));
            Assert.AreEqual(11, flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(2, skin.GetPart<WaterskinPart>().Charges);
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

        [Test]
        public void EachPriceBelongsToItsOwnServingAndAVesselKeepsItsOwnOffer()
        {
            Begin();
            Supply("DriedMeat");
            var parcel = Supply("FieldMeal");
            Supply("Waterskin", 2);
            var cell = Zone.GetEntityCell(box);
            var offers = WorldMenuLayout.Target(box, cell, Player)
                .Where(row => row.WorldMenuOptions != null && RoadsideActions.IsCommand(row.Command)).ToArray();
            Assert.AreEqual(3, offers.Length);
            var meat = offers.Single(o => o.Display.Contains("dried meat"));
            var stew = offers.Single(o => o.Display.Contains("wrapped field meal"));
            var water = offers.Single(o => o.Display.Contains("drink"));
            foreach (var group in offers)
                CollectionAssert.AreEqual(new[] { "free", "1 dram", "4 drams" }, group.WorldMenuOptions.Select(o => o.Label));
            var choices = offers.SelectMany(o => o.WorldMenuOptions).Select(o => o.Action.Command).ToList();
            Assert.AreEqual(9, choices.Distinct().Count());
            CollectionAssert.AreEquivalent(choices, WorldInteractionSystem.GatherCellActions(box, cell, Player)
                .Where(a => RoadsideActions.IsCommand(a.Command)).Select(a => a.Command));
            Assert.True(InventorySystem.PerformAction(Player, box, stew.WorldMenuOptions[2].Action.Command, Zone));
            Assert.AreSame(parcel, Grant("Meal").Stock);
            Assert.AreEqual(4, Grant("Meal").Fee);
            Assert.False(InventorySystem.PerformAction(Player, box, meat.WorldMenuOptions[0].Action.Command, Zone));
            Assert.True(InventorySystem.PerformAction(Player, box, water.WorldMenuOptions[1].Action.Command, Zone));
            Assert.AreEqual(1, Grant("Water").Fee);
        }

        [TestCase("RoastedCutlassPerch", "roasted cutlass perch")]
        [TestCase("FieldMeal", "wrapped field meal [Orven's Last Road Supper]")]
        public void TheThreeMealPricesRemainDistinctOnTheBoxMenu(string kind, string name)
        {
            Begin();
            var meal = Supply(kind);
            if (kind == "FieldMeal")
            {
                const string mark = "Orven's Last Road Supper";
                Assert.AreEqual(StorageLabels.MaxTextLength, mark.Length);
                meal.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = mark });
            }
            // The tile menu reserves two columns outside the frame and seven for its key and borders.
            const int room = CavesOfOoo.Rendering.CenteredPopupLayout.GridWidth - 2 - 7;
            InventoryAction[] Choices(string verb) => WorldMenuLayout.Target(box, Zone.GetEntityCell(box), Player)
                .Where(a => a.Command?.StartsWith($"Roadside|{box.ID}|Meal|{verb}|", StringComparison.Ordinal) == true).ToArray();
            var offer = Choices("offer").Single();
            Assert.That(offer.Display, Does.Contain(name));
            Assert.LessOrEqual(offer.Display.Length, room);
            var options = offer.WorldMenuOptions;
            Assert.NotNull(options);
            CollectionAssert.AreEqual(new[] { "free", "1 dram", "4 drams" }, options.Select(o => o.Label));
            var choices = options.Select(option => option.Action).ToArray();
            Assert.AreEqual(3, choices.Length);
            foreach (var cost in new[] { (0, "free"), (1, "1 dram"), (4, "4 drams") })
            {
                var row = choices.Single(a => a.Command.Contains($"|offer|{cost.Item1}|"));
                Assert.That(row.Display, Does.Contain(name).And.Contain(cost.Item2));
                Assert.LessOrEqual(row.Display.Length, room, row.Display);
                Assert.That(row.Hint, Does.Contain("injured").And.Contain("beside"));
            }
            var gift = choices.Single(a => a.Display.Contains("free"));
            Assert.True(InventorySystem.PerformAction(Player, gift.Via ?? box, gift.Command, Zone));
            Assert.AreSame(meal, Grant("Meal").Stock);
            Assert.Zero(Grant("Meal").Fee);
            Resume();
            var cell = Zone.GetEntityCell(box);
            cell.Explored = cell.IsVisible = true;
            var stop = Choices("cancel").Single();
            Assert.That(stop.Display, Does.Contain(name));
            Assert.LessOrEqual(stop.Display.Length, room);
            Assert.True(InventorySystem.PerformAction(Player, stop.Via ?? box, stop.Command, Zone));
            Assert.AreEqual(3, Choices("offer").Single().WorldMenuOptions.Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AFieldMealAndOrdinaryFoodHaveSeparateOffersButOnlyOneGuest(bool parcelFirst)
        {
            Begin();
            Worker.GetStat("Hitpoints").BaseValue = 10;
            Assert.True(Worker.ApplyEffect(new BleedingEffect()));
            Assert.True(Worker.ApplyEffect(new PoisonedEffect(10, "1d1")));
            var meat = parcelFirst ? null : Supply("DriedMeat", 2);
            var parcel = Supply("FieldMeal");
            parcel.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Seventh Supper" });
            meat ??= Supply("DriedMeat", 2);
            var cell = Zone.GetEntityCell(box);
            var offers = WorldInteractionSystem.GatherCellActions(box, cell, Player)
                .Where(a => a.Command?.StartsWith($"Roadside|{box.ID}|Meal|offer|1|", StringComparison.Ordinal) == true).ToArray();
            Assert.AreEqual(2, offers.Length);
            var regular = offers.Single(a => a.Display.Contains("dried meat"));
            var selected = offers.Single(a => a.Display.Contains("Seventh Supper"));
            Assert.That(selected.Hint, Does.Contain("3d4").And.Contain("bleed"));
            Assert.True(InventorySystem.PerformAction(Player, selected.Via ?? box, selected.Command, Zone));
            Assert.False(InventorySystem.PerformAction(Player, regular.Via ?? box, regular.Command, Zone));
            Assert.AreSame(parcel, Grant("Meal").Stock);
            var kept = meat.ID;
            Resume();
            var offer = Grant("Meal");
            Assert.True(BusinessAction.Try(tx => Visitor.TryStage(offer, tx)));
            Assert.That(Worker.GetStatValue("Hitpoints"), Is.InRange(13, 22));
            Assert.False(Worker.HasEffect<BleedingEffect>());
            Assert.True(Worker.HasEffect<PoisonedEffect>());
            Assert.AreEqual(7, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(2, TradeSystem.GetDrams(Player));
            Assert.False(BusinessAction.Try(tx => Visitor.TryStage(offer, tx)));
            Resume();
            var remaining = box.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(kept, remaining.ID);
            Assert.AreEqual(2, BarterDeal.Units(remaining));
            Assert.That(box.GetProperty("RoadsideReceipt"), Does.Contain("Seventh Supper")
                .And.Contain("wrapped field meal").And.Contain("1 dram"));
            Assert.False(Worker.HasEffect<BleedingEffect>());
            Assert.AreEqual(1, Visitor.Purchases);
        }

        [TestCase("free")]
        [TestCase("stored")]
        [TestCase("withdrawn")]
        [TestCase("healthy")]
        [TestCase("changed")]
        public void APassingWorkerNeedsAnOfferedParcelAndAnInjury(string scenario)
        {
            Begin();
            if (scenario != "healthy") Worker.GetStat("Hitpoints").BaseValue = 10;
            var parcel = Supply("FieldMeal");
            if (scenario != "stored") Post(Player, box, "Meal", 0);
            if (scenario == "withdrawn") Post(Player, box, "Meal", -1);
            if (scenario == "changed")
            {
                Assert.True(box.GetPart<ContainerPart>().RemoveItem(parcel));
                parcel = Supply("FieldMeal");
            }
            Away();
            TurnManager.Active.AdvanceClock(10);
            bool served = scenario == "free";
            Assert.AreEqual(served ? 1 : 0, Visitor.Purchases);
            Assert.AreEqual(!served, box.GetPart<ContainerPart>().Contents.Contains(parcel));
            Assert.AreEqual(served, !string.IsNullOrEmpty(box.GetProperty("RoadsideReceipt")));
            if (served) Assert.That(Worker.GetStatValue("Hitpoints"), Is.InRange(13, 22));
            Assert.AreEqual(1, TradeSystem.GetDrams(Player));
        }

        [TestCase("Meal", "DriedMeat", 1)]
        [TestCase("Meal", "FieldMeal", 1)]
        [TestCase("Water", "Waterskin", 1)]
        [TestCase("Water", "ClayFlask", 1)]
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
            Entity stock = material == null ? null : material == "ClayFlask" ? StoredFlask(1) : Supply(material);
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
            if (material == "Waterskin") Assert.AreEqual(1, stock.GetPart<WaterskinPart>().Charges);
            if (material == "ClayFlask")
            {
                Assert.AreEqual("water", stock.GetPart<LiquidVesselPart>().LiquidId);
                Assert.AreEqual(1, stock.GetPart<LiquidVesselPart>().Volume);
            }
            Assert.True(BusinessAction.Try(t => Visitor.TryStage(offer, t)));
            Assert.False(BusinessAction.Try(t => Visitor.TryStage(offer, t)));
            Assert.AreEqual(1 + price, TradeSystem.GetDrams(Player));
            Assert.AreEqual(8 - price, TradeSystem.GetDrams(Worker));
            Assert.AreEqual(1, Visitor.Purchases);
            Assert.False(box.HasPart<RoadsideOfferPart>());
            if (key == "Meal")
            {
                Assert.Greater(Worker.GetStatValue("Hitpoints"), 30);
                Assert.AreEqual(material != "FieldMeal", Worker.HasEffect<BleedingEffect>());
            }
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

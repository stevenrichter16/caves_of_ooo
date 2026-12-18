using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    [TestFixture] public sealed class ProvisionerConsignmentTests : FiftyWorldFixture
    {
        EntityFactory oldTrader, oldRestock;
        static readonly string[] Choices = { "Mushroom", "RawMeat", "EmberwheatSeed", "WaterTonic", "CampHearth", "PoisonGasGrenade" };
        [SetUp] public void Prepare()
        {
            oldTrader = TraderPart.Factory; oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            Pack.MaxWeight = 1000; TradeSystem.SetDrams(Actor, 10000);
        }
        [TearDown] public void Restore()
        {
            TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock;
            QuillholdFactoryProbe.Callback = null; QuillholdFactoryProbe.CreatedCallback = null;
        }
        Entity Keeper()
        {
            var e = Place("Provisioner"); e.ID = "provisioner-consignment";
            e.GetPart<InventoryPart>().MaxWeight = 1000; TradeSystem.SetDrams(e, 10000); return e;
        }
        MerchantStockPart Start(Entity e, int tick = 10)
        { Assert.True(MerchantStockService.Reconcile(e, Zone, tick)); return e.GetPart<MerchantStockPart>(); }
        static int Units(Entity e, string bp) => e.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == bp).Sum(BarterDeal.Units);
        void Probe(string bp, Action<Entity> callback)
        {
            Factory.RegisterPartType<QuillholdFactoryProbe>();
            Factory.Blueprints[bp].Parts[nameof(QuillholdFactoryProbe)] = new Dictionary<string, string>();
            QuillholdFactoryProbe.CreatedCallback = callback;
        }
        const string Drawing = "TrailHutPlan";

        const string Door = "HingedTimberDoor", Awning = "CampAwning", Box = "CampBox";

        [TestCase("old", 9)] [TestCase("priced", 17)] [TestCase("other", 0)]
        public void OnlyAnUnpricedOriginalDoorGetsItsMissingCatalogueValue(string shape, int price)
        {
            var door = Factory.CreateEntity(Door);
            if (shape == "priced") door.GetPart<CommercePart>().Value = 17;
            else door.RemovePart(door.GetPart<CommercePart>());
            if (shape == "other") door.GetPart<PackableFixturePart>().Kind = "other";
            door.GetPart<DestructiblePart>().HP = 7;
            door.GetPart<PackableFixturePart>().PlacementSerial = 2;
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); writer.WriteEntityReference(door); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, Factory); var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            Assert.AreEqual(door.ID, copy.ID);
            Assert.AreEqual(7, copy.GetPart<DestructiblePart>().HP);
            Assert.AreEqual(2, copy.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreEqual(price, TradeSystem.GetItemValue(copy));
            Assert.AreEqual(price == 0 ? 0 : 1, copy.Parts.Count(p => p is CommercePart));
        }

        [TestCase(false, 18)] [TestCase(true, 30)]
        public void BuyOnlyNeededLoosePiecesAtTheExactWeightLimit(bool includeBox, int weight)
        {
            var e = Keeper(); Start(e);
            var order = new BarterDeal(Actor, e);
            var parts = (includeBox ? new[] { Door, Awning, Box } : new[] { Door, Awning })
                .Select(bp => TradeSystem.GetTraderStock(e).Single(i => i.BlueprintName == bp)).ToArray();
            Assert.AreEqual(9, parts[0].GetPart<CommercePart>().Value);
            int money = TradeSystem.GetDrams(Actor), coins = TradeSystem.GetDrams(e), carried = Pack.GetCarriedWeight();
            foreach (var item in parts)
            {
                Assert.AreEqual(1, Units(e, item.BlueprintName));
                Assert.True(order.SetTake(item, 1));
                Assert.Greater(TradeSystem.GetBuyPrice(item, .42, e), TradeSystem.GetSellPrice(item, .42, e));
                Assert.GreaterOrEqual(TradeSystem.GetBuyPrice(item, .95, e), TradeSystem.GetSellPrice(item, .95, e));
            }
            int cost = order.DramsFromPlayer;
            Assert.Greater(cost, 0);
            Pack.MaxWeight = carried + weight - 1;
            Assert.False(Barter.TryDeal(order, out var reason));
            Assert.IsNotEmpty(reason);
            Assert.AreEqual(money, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(coins, TradeSystem.GetDrams(e));
            foreach (var item in parts) Assert.AreSame(e, item.GetPart<PhysicsPart>().InInventory);
            Pack.MaxWeight++;
            Assert.True(Barter.TryDeal(order, out reason), reason);
            Assert.AreEqual(money - cost, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(coins + cost, TradeSystem.GetDrams(e));
            Assert.AreEqual(carried + weight, Pack.GetCarriedWeight());
            Assert.AreEqual(0, Units(Actor, Drawing));
            Assert.AreEqual(includeBox ? 0 : 1, Units(e, Box));
            Assert.False(MerchantStockService.Reconcile(e, Zone, 310));
            foreach (var item in parts)
            {
                Assert.AreSame(Actor, item.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(0, Units(e, item.BlueprintName));
                Assert.AreEqual(-1, item.GetPart<PackableFixturePart>().SetTick);
            }
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            foreach (var item in parts)
            {
                Assert.Contains(item, Pack.Objects);
                Assert.AreEqual(1, Units(e, item.BlueprintName));
            }
        }

        [TestCase(Door, "worn")] [TestCase(Door, "used")] [TestCase(Awning, "small")]
        [TestCase(Awning, "named")] [TestCase(Box, "locked")] [TestCase(Box, "full")]
        [TestCase(Box, "capacity")] [TestCase(Box, "worn")] [TestCase(Box, "used")]
        public void DamagedOrAlteredShelterFixturesCannotSetTheShelfStandard(string bp, string change)
        {
            var e = Keeper(); bool checkedPart = false;
            Probe(bp, item =>
            {
                checkedPart = true;
                switch (change)
                {
                    case "worn": item.GetPart<DestructiblePart>().HP--; break;
                    case "used": item.GetPart<PackableFixturePart>().PlacementSerial = 1; break;
                    case "small": item.GetPart<ShadePart>().Radius = 0; break;
                    case "named": item.GetPart<PackableFixturePart>().CampName = "Home"; break;
                    case "locked": item.GetPart<ContainerPart>().Locked = true; break;
                    case "full": item.GetPart<ContainerPart>().Contents.Add(Factory.CreateEntity("Dagger")); break;
                    case "capacity": item.GetPart<ContainerPart>().MaxItems = 13; break;
                }
            });
            var before = e.GetPart<InventoryPart>().Objects.ToArray();
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10));
            Assert.True(checkedPart);
            CollectionAssert.AreEqual(before, e.GetPart<InventoryPart>().Objects);
            Assert.IsNull(e.GetPart<MerchantStockPart>());
        }

        [Test] public void FilledBoxCannotBePurchasedByAnOldOfferOrSuppressFreshStock()
        {
            var e = Keeper(); Start(e);
            var box = TradeSystem.GetTraderStock(e).Single(i => i.BlueprintName == Box);
            var order = new BarterDeal(Actor, e);
            Assert.True(order.SetTake(box, 1));
            var child = Factory.CreateEntity("Dagger");
            Assert.True(box.GetPart<ContainerPart>().AddItem(child));
            Assert.False(Barter.TryDeal(order, out _));
            Assert.AreSame(e, box.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(10000, TradeSystem.GetDrams(Actor));
            Assert.False(MerchantStockService.Reconcile(e, Zone, 311), "An open offer holds the shelf.");
            MerchantStockService.ForgetOffer(order);
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreEqual(2, Units(e, Box));
            Assert.AreSame(child, box.GetPart<ContainerPart>().Contents.Single());
            Assert.False(TradeSystem.CanBeTraded(box, Actor, e, "Buy"));
        }

        const string Workroom = "WorkroomPlan", Bench = "CampBench";

        [Test] public void HousingSketchSoldAndBoughtBackDoesNotReplaceFreshStock()
        {
            var merchant = Keeper();
            Start(merchant);
            var drawing = TradeSystem.GetTraderStock(merchant).Single(i => i.BlueprintName == Workroom);
            Assert.True(TradeSystem.BuyFromTrader(Actor, merchant, drawing));
            const string grid = "1:" + "#####" + "#oWo#" + "#BoB#" + "#ooo#" + "##D##";
            drawing.GetPart<ShelterPlanPart>().Sketch = grid;
            Assert.True(TradeSystem.SellToTrader(Actor, merchant, drawing));
            Start(merchant, 10 + WorldClock.DayLengthTicks);
            var blank = TradeSystem.GetTraderStock(merchant).Single(i => i.BlueprintName == Workroom && i != drawing);
            Assert.IsTrue(string.IsNullOrEmpty(blank.GetPart<ShelterPlanPart>().Sketch));
            Assert.True(TradeSystem.BuyFromTrader(Actor, merchant, drawing));
            Assert.AreSame(Actor, drawing.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(grid, drawing.GetPart<ShelterPlanPart>().Sketch);
            Assert.AreSame(merchant, blank.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false)] [TestCase(true)]
        public void WorkroomAndTrailHutHaveIndependentBillsAndBothKeepTheirDrawings(bool equipped)
        {
            var merchant = Keeper();
            Start(merchant);
            Assert.AreEqual(1, Units(merchant, Workroom));
            Assert.AreEqual(1, Units(merchant, Drawing));
            Assert.AreEqual(1, Units(merchant, Bench));
            var drawing = TradeSystem.GetTraderStock(merchant).Single(i => i.BlueprintName == Workroom);
            var bench = TradeSystem.GetTraderStock(merchant).Single(i => i.BlueprintName == Bench);
            Assert.AreEqual(ItemCategory.Documents, ItemCategory.GetCategory(drawing));
            Assert.AreEqual(0, InventoryPart.GetItemWeight(drawing));
            if (equipped)
            {
                Assert.True(TradeSystem.BuyFromTrader(Actor, merchant, bench));
                Assert.AreSame(Actor, bench.GetPart<PhysicsPart>().InInventory);
                Assert.NotNull(bench.GetPart<ForgePart>());
                Assert.AreEqual(22, InventoryPart.GetItemWeight(bench));
            }
            var preview = CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, merchant, drawing, true);
            StringAssert.Contains("5 by 5", preview);
            StringAssert.Contains("51 lb", preview);
            Assert.True(TradeSystem.BuyFromTrader(Actor, merchant, drawing));
            var contents = Pack.Objects.ToArray();
            var text = ReadPlan(drawing);
            StringAssert.Contains("0 of 15", text);
            StringAssert.Contains("Camp bench", text);
            StringAssert.Contains("Missing from pack  " + (equipped ? "29 lb" : "51 lb"), text);
            StringAssert.Contains("Door north", text);
            StringAssert.Contains("Door east", text);
            StringAssert.DoesNotContain("awning", text);
            var hut = CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, merchant,
                TradeSystem.GetTraderStock(merchant).Single(i => i.BlueprintName == Drawing), true);
            StringAssert.Contains("0 of 11", hut);
            StringAssert.Contains("41 lb", hut);
            StringAssert.DoesNotContain("Camp bench", hut);
            CollectionAssert.AreEqual(contents, Pack.Objects);
            Start(merchant, 10 + WorldClock.DayLengthTicks);
            Assert.AreEqual(1, Units(merchant, Workroom));
            Assert.AreEqual(1, Units(merchant, Bench));
            Assert.AreEqual(1, Units(Actor, Workroom));
            Assert.AreEqual(equipped ? 1 : 0, Units(Actor, Bench));
        }

        [Test]
        public void SavedWorkshopStockKeepsTheExactPlanAndBenchOnTheNextDelivery()
        {
            var shop = Keeper(); Start(shop);
            string Id(Entity e, string blueprint) => TradeSystem.GetTraderStock(e).Single(i => i.BlueprintName == blueprint).ID;
            string planId = Id(shop, Workroom), benchId = Id(shop, Bench);
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(shop);
            writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, Factory);
            var copy = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            Assert.True(Zone.RemoveEntity(shop));
            Assert.True(Zone.AddEntity(copy, 11, 10));
            Start(copy, 10 + WorldClock.DayLengthTicks);
            Assert.AreEqual(planId, Id(copy, Workroom));
            Assert.AreEqual(benchId, Id(copy, Bench));
            Assert.AreEqual(1, Units(copy, Bench));
            Assert.AreEqual(1, Units(copy, Workroom));
        }

        [TestCase(11, 0)] [TestCase(32, 0)] [TestCase(33, 1)]
        public void WorkroomBenchYieldsToHutMaterialsAndTheHeaviestRotation(int spare, int expected)
        {
            var reference = Keeper();
            var first = Start(reference);
            var pack = reference.GetPart<InventoryPart>();
            int essentials = pack.Objects.Where(i => i.BlueprintName != Panel && i.BlueprintName != Bench
                && !first.Specials.Contains(i)).Sum(i => InventoryPart.GetItemWeight(i));
            Assert.True(Zone.RemoveEntity(reference));
            var shop = Keeper();
            shop.GetPart<InventoryPart>().MaxWeight = essentials + 16 + spare;
            Start(shop);
            Assert.AreEqual(expected, Units(shop, Bench));
            Assert.AreEqual(1, Units(shop, Workroom));
            Assert.AreEqual(11, Units(shop, Panel));
            for (int n = 1; n <= Choices.Length; n++)
            {
                Start(shop, 10 + n * WorldClock.DayLengthTicks);
                Assert.AreEqual(11, Units(shop, Panel));
                Assert.AreEqual(expected, Units(shop, Bench));
                Assert.AreEqual(1, Units(shop, Door));
                Assert.AreEqual(1, Units(shop, Box));
                Assert.AreEqual(1, Units(shop, Awning));
            }
        }

        [TestCase("forge")] [TestCase("value")] [TestCase("kind")] [TestCase("weight")]
        public void AlteredNewBenchCannotBecomeTheStockStandard(string fault)
        {
            var shop = Keeper();
            var before = shop.GetPart<InventoryPart>().Objects.ToArray();
            Probe(Bench, item =>
            {
                if (fault == "forge") item.RemovePart(item.GetPart<ForgePart>());
                if (fault == "value") item.GetPart<CommercePart>().Value = 1;
                if (fault == "kind") item.GetPart<PackableFixturePart>().Kind = CampKinds.Box;
                if (fault == "weight") item.GetPart<PhysicsPart>().Weight = 1;
            });
            Assert.False(MerchantStockService.Reconcile(shop, Zone, 10));
            CollectionAssert.AreEqual(before, shop.GetPart<InventoryPart>().Objects);
            Assert.IsNull(shop.GetPart<MerchantStockPart>());
        }

        [TestCase("broken")] [TestCase("reserved")] [TestCase("forge")]
        public void WorkroomRequiresAUsableBenchAndKeepsUsedStockSeparate(string issue)
        {
            var shop = Keeper(); Start(shop);
            var drawing = TradeSystem.GetTraderStock(shop).Single(i => i.BlueprintName == Workroom);
            Assert.True(TradeSystem.BuyFromTrader(Actor, shop, drawing));
            var carried = Carry(Bench);
            StringAssert.Contains("Missing from pack  29 lb", ReadPlan(drawing));
            if (issue == "reserved") carried.AddPart(new LocalPorterReservationPart());
            if (issue == "broken") Assert.True(carried.ApplyEffect(new BrokenEffect()));
            if (issue == "forge") carried.RemovePart(carried.GetPart<ForgePart>());
            var bill = ReadPlan(drawing);
            StringAssert.Contains("Camp bench   0 of 1", bill);
            StringAssert.Contains("Missing from pack  51 lb", bill);
            var used = TradeSystem.GetTraderStock(shop).Single(i => i.BlueprintName == Bench);
            used.GetPart<PackableFixturePart>().PlacementSerial = 1;
            Start(shop, 10 + WorldClock.DayLengthTicks);
            Assert.AreEqual(2, Units(shop, Bench));
            Assert.Contains(used, shop.GetPart<InventoryPart>().Objects);
        }

        const string Panel = "TimberWallPanel";

        [Test] public void HousingOrderStocksRealPanelsAndRefillsOnlyTheSevenSold()
        {
            var e = Keeper(); Start(e);
            var all = TradeSystem.GetTraderStock(e).Where(i => i.BlueprintName == Panel).ToArray();
            Assert.AreEqual(11, all.Length);
            Assert.AreEqual(11, all.Select(i => i.ID).Distinct().Count());
            Assert.True(all.All(i => !i.HasPart<StackerPart>() && InventoryPart.GetItemWeight(i) == 1));
            Assert.AreEqual(TradeSystem.GetItemValue(Factory.CreateEntity("SalvagedTimber")), TradeSystem.GetItemValue(all[0]));
            foreach (var piece in all.Take(7)) Assert.True(TradeSystem.BuyFromTrader(Actor, e, piece));
            Assert.AreEqual(4, Units(e, Panel));
            Assert.False(MerchantStockService.Reconcile(e, Zone, 310));
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreEqual(11, Units(e, Panel));
            var replenished = TradeSystem.GetTraderStock(e).Where(i => i.BlueprintName == Panel).ToList();
            CollectionAssert.IsSubsetOf(all.Skip(7), replenished);
            CollectionAssert.IsSubsetOf(all.Take(7), Pack.Objects);
            Assert.AreEqual(18, replenished.Concat(all.Take(7)).Select(i => i.ID).Distinct().Count());
            Assert.True(MerchantStockService.Reconcile(e, Zone, 612));
            Assert.AreEqual(11, Units(e, Panel));
        }

        [TestCase(0)] [TestCase(3)] [TestCase(11)]
        public void HousingOrderBoardsYieldToOrdinaryStaplesAndSpecials(int room)
        {
            var reference = Keeper(); var original = Start(reference);
            int otherWeight = reference.GetPart<InventoryPart>().GetCarriedWeight() - Units(reference, Panel) - 22 * Units(reference, Bench)
                - original.Specials.Sum(item => InventoryPart.GetItemWeight(item));
            var weights = Choices.Select(bp => InventoryPart.GetItemWeight(Factory.CreateEntity(bp))).ToArray();
            otherWeight += Enumerable.Range(0, weights.Length).Max(i => weights[i] + weights[(i + 1) % weights.Length]);
            Assert.True(Zone.RemoveEntity(reference));
            var e = Keeper();
            e.GetPart<InventoryPart>().MaxWeight = otherWeight + room;
            var state = Start(e);
            Assert.AreEqual(room, Units(e, Panel));
            Assert.AreEqual(1, Units(e, Door));
            Assert.AreEqual(1, Units(e, Drawing));
            Assert.AreEqual(1, Units(e, Box));
            Assert.AreEqual(1, Units(e, Awning));
            Assert.AreEqual(1, Units(e, "TonicFlask"));
            for (int day = 1; day <= Choices.Length; day++)
            {
                Assert.True(MerchantStockService.Reconcile(e, Zone, 10 + WorldClock.DayLengthTicks * day));
                Assert.AreEqual(day, state.Generation);
                Assert.AreEqual(room, Units(e, Panel));
                Assert.AreEqual(2, state.Specials.Count);
            }
        }

        [TestCase("altered")] [TestCase("label")] [TestCase("recovered")] [TestCase("reserved")]
        public void HousingOrderNeverCountsAnotherTravelersPanelAsFresh(string state)
        {
            var e = Keeper(); Start(e);
            var original = e.GetPart<InventoryPart>().Objects.First(i => i.BlueprintName == Panel);
            if (state == "altered") original.GetPart<DestructiblePart>().HP--;
            if (state == "label") original.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Spare" });
            if (state == "recovered") original.GetPart<PackableFixturePart>().PlacementSerial++;
            if (state == "reserved") original.AddPart(new LocalPorterReservationPart());
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreEqual(12, Units(e, Panel));
            Assert.Contains(original, e.GetPart<InventoryPart>().Objects);
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingOrderOldAndNewPlainPanelsShareOneOrderAndOneBuildRun(bool shelf)
        {
            var e = shelf ? Keeper() : Actor;
            var pack = e.GetPart<InventoryPart>();
            for (int i = 0; i < 4; i++)
            {
                var old = Factory.CreateEntity(Panel);
                old.RemovePart(old.GetPart<CommercePart>());
                using var stream = new MemoryStream();
                var writer = new SaveWriter(stream); writer.WriteEntityReference(old); writer.WriteQueuedEntityBodies();
                stream.Position = 0;
                var reader = new SaveReader(stream, Factory);
                var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
                Assert.AreEqual(old.ID, copy.ID);
                Assert.True(pack.AddObject(copy));
            }
            if (shelf) Start(e);
            else for (int i = 0; i < 7; i++) Assert.True(pack.AddObject(Factory.CreateEntity(Panel)));
            var panels = pack.Objects.Where(i => i.BlueprintName == Panel).ToArray();
            Assert.AreEqual(11, panels.Length);
            if (!shelf)
            {
                var run = new HeldFixtureActions.PanelRun(Actor, panels[6]);
                Assert.AreSame(panels[6], run.Piece);
                Assert.AreEqual(11, run.Left);
            }
        }

        [Test] public void HousingOrderOldPanelsGainTheWoodValueWithoutBecomingANewStack()
        {
            var item = Factory.CreateEntity(Panel);
            if (item.GetPart<CommercePart>() is {} price) item.RemovePart(price);
            item.GetPart<PackableFixturePart>().PlacementSerial = 4;
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); writer.WriteEntityReference(item); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, Factory); var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            Assert.AreEqual(item.ID, copy.ID);
            Assert.AreEqual(4, copy.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreEqual(3, TradeSystem.GetItemValue(copy)); Assert.False(copy.HasPart<StackerPart>());
        }

        Entity BuyDrawing(Entity e)
        {
            Start(e);
            Assert.AreEqual(1, Units(e, Drawing), "A provisioner needs a plan on the real shelf.");
            var plan = TradeSystem.GetTraderStock(e).Single(i => i.BlueprintName == Drawing);
            int price = TradeSystem.GetBuyPrice(plan, TradeSystem.GetTradePerformance(Actor), e);
            int before = TradeSystem.GetDrams(Actor);
            Assert.Greater(price, 0);
            Assert.True(TradeSystem.BuyFromTrader(Actor, e, plan));
            Assert.AreEqual(before - price, TradeSystem.GetDrams(Actor));
            Assert.AreSame(Actor, plan.GetPart<PhysicsPart>().InInventory);
            return plan;
        }

        string ReadPlan(Entity plan)
            => string.Join("\n", ExamineDocumentBuilder.BuildInventory(plan, Actor).Sections.Select(x => x.Text));


        [TestCase("TrailHutPlan", "#D## #oA# #oB# ####", "#### #ooD #BA# ####")]
        [TestCase("WorkroomPlan", "##D## #ooo# #Boo# #oWo# #####", "##### #oBo# #WooD #ooo# #####")]
        public void BothDoorsAndAllRowsPrecedeTheBuildingAdvice(string plan, string north, string east)
        {
            var text = ReadPlan(Carry(plan));
            var rows = text.Split('\n');
            int begin = Array.FindIndex(rows, line => line.Contains("Door north") && line.Contains("Door east"));
            Assert.That(begin, Is.Positive);
            StringAssert.Contains("# wall", rows[begin - 1]);
            string[] left = north.Split(' '), right = east.Split(' ');
            for (int y = 0; y < left.Length; y++)
                Assert.AreEqual(left[y] + right[y], rows[begin + 1 + y].Replace(" ", "").Trim());
            Assert.That(rows[begin + left.Length + 1].Trim(), Does.EndWith("Press C."));
            Assert.That(rows[begin + left.Length + 2].Trim(), Does.Contain("back row").And.EndWith("doorway clear."));
        }

        [Test] public void HousingPlanOneSheetForSaleAndNoFreeMaterials()
        {
            var e = Keeper();
            int count = Pack.Objects.Count;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var plan = BuyDrawing(e);
            Assert.AreEqual(ItemCategory.Documents, ItemCategory.GetCategory(plan));
            Assert.AreEqual(0, InventoryPart.GetItemWeight(plan));
            var text = ReadPlan(plan);
            StringAssert.Contains("4 by 4", text);
            StringAssert.Contains("north", text);
            StringAssert.Contains("east", text);
            StringAssert.Contains("back row", text);
            StringAssert.Contains("41 lb", text);
            StringAssert.Contains("wall panels", text);
            Assert.AreEqual(text, ReadPlan(plan));
            Assert.AreEqual(count + 1, Pack.Objects.Count);
            Assert.False(TradeSystem.BuyFromTrader(Actor, e, plan));
            Assert.AreEqual(0, Units(e, Drawing));
            MerchantStockService.Reconcile(e, Zone, 310);
            Assert.AreEqual(0, Units(e, Drawing));
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreEqual(1, Units(e, Drawing));
            Assert.AreNotSame(plan, e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == Drawing));
        }

        [TestCase(0, 13)] [TestCase(1, 12)] [TestCase(10, 3)] [TestCase(11, 2)] [TestCase(12, 2)]
        public void HousingPlanCountOnlyRemainingPiecesWhenBringingFurniture(int panels, int pounds)
        {
            var e = Keeper();
            var plan = BuyDrawing(e);
            var box = Carry("CampBox");
            var fish = Factory.CreateEntity("LakePerch");
            Assert.True(box.GetPart<ContainerPart>().AddItem(fish));
            Carry("CampAwning");
            for (int n = 0; n < panels; n++) Carry("TimberWallPanel");
            var before = Pack.Objects.ToArray();
            Pack.MaxWeight = Pack.GetCarriedWeight() + pounds - 1;
            int tick = Clock.TickCount;
            string text = ReadPlan(plan);
            StringAssert.Contains($"Missing from pack  {pounds} lb", text);
            StringAssert.Contains("1 lb short", text);
            Assert.AreSame(fish, box.GetPart<ContainerPart>().Contents.Single());
            CollectionAssert.AreEqual(before, Pack.Objects);
            Assert.AreEqual(tick, Clock.TickCount);
            Pack.MaxWeight++;
            StringAssert.DoesNotContain("short", ReadPlan(plan));
        }

        [Test] public void HousingPlanShopPreviewCountsTheBuyerAndOnlyLooseParts()
        {
            var e = Keeper(); Start(e);
            var plan = e.GetPart<InventoryPart>().Objects.SingleOrDefault(i => i.BlueprintName == Drawing);
            Assert.NotNull(plan);
            Assert.True(e.GetPart<InventoryPart>().AddObject(Factory.CreateEntity("CampBox")));
            Carry("CampAwning");
            var door = Carry("HingedTimberDoor");
            door.AddPart(new LocalPorterReservationPart());
            string text = CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, e, plan, true);
            StringAssert.Contains("Missing from pack  25 lb", text);
            StringAssert.Contains("Plan only", text);
            Assert.AreSame(e, plan.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void HousingPlanAlreadyCarryingAllPieces()
        {
            var plan = BuyDrawing(Keeper());
            for (int i = 0; i < 11; i++) Carry("TimberWallPanel");
            Carry("HingedTimberDoor"); Carry("CampBox"); Carry("CampAwning");
            StringAssert.Contains("All parts in your pack", ReadPlan(plan));
        }

        [Test] public void HousingPlanPackListDoesNotClaimSiteProgress()
        {
            var plan = BuyDrawing(Keeper());
            var panel = Carry("TimberWallPanel");
            Assert.True(Pack.RemoveObject(panel));
            Assert.True(Zone.AddEntity(panel, 21, 12));
            string text = ReadPlan(plan);
            StringAssert.Contains("Missing from pack", text);
            StringAssert.Contains("already placed", text);
            StringAssert.Contains("41 lb", text);
        }

        [Test] public void HousingPlanDistinguishesThinShadeFromAnIntactCanopy()
        {
            var plan = BuyDrawing(Keeper());
            var shade = Carry("CampAwning");
            Assert.True(shade.ApplyEffect(new BrokenEffect()));
            StringAssert.Contains("shade only", ReadPlan(plan));
            Carry("CampAwning");
            StringAssert.DoesNotContain("shade only", ReadPlan(plan));
        }

        [Test] public void HousingPlanPreviewIncludesStrengthEvenWithoutAHardLimit()
        {
            var plan = BuyDrawing(Keeper());
            Pack.MaxWeight = -1;
            Actor.GetStat("Strength").BaseValue = 2;
            Assert.Less(Pack.GetMaxCarryWeight(), 41);
            StringAssert.Contains("lb short", ReadPlan(plan));
        }

        [TestCase("value")] [TestCase("weight")] [TestCase("payload")]
        public void HousingPlanRejectDamagedConsignment(string fault)
        {
            Assert.True(Factory.Blueprints.ContainsKey(Drawing));
            var e = Keeper(); var pack = e.GetPart<InventoryPart>(); var previous = pack.Objects.ToArray();
            Probe(Drawing, item =>
            {
                if (fault == "value") item.GetPart<CommercePart>().Value = 1;
                if (fault == "weight") item.GetPart<PhysicsPart>().Weight = 1;
                if (fault == "payload") item.RemovePart(item.Parts.Single(p => p.Name == "ShelterPlan"));
            });
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10));
            CollectionAssert.AreEqual(previous, pack.Objects);
        }

        [TestCase("LiquidFlask", 1)] [TestCase("Waterskin", 1)] [TestCase("DriedMeat", 2)]
        [TestCase("Starapple", 1)] [TestCase("Torch", 1)] [TestCase("CandyCarrotSeed", 1)] [TestCase("LampOil", 3)] [TestCase("FieldSatchel", 1)]
        public void EveryPreviouslyGuaranteedLineAndUsefulOilSupplyRemainsAvailable(string bp, int floor)
        { var e = Keeper(); Start(e); Assert.AreEqual(floor, Units(e, bp)); }
        [Test]
        public void CleanSatchelIsOneRealEmptyShellAndRetainsItsIdentityAcrossRestockAndSave()
        {
            var e = Keeper(); Start(e);
            var satchel = e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "FieldSatchel");
            string id = satchel.ID;
            Assert.AreSame(e, satchel.GetPart<PhysicsPart>().InInventory);
            Assert.IsTrue(CarriedStorage.IsCarried(e, satchel));
            Assert.IsEmpty(satchel.GetPart<ContainerPart>().Contents);
            Assert.AreEqual(6, satchel.GetPart<ContainerPart>().MaxItems);
            Assert.AreEqual("in", satchel.GetPart<ContainerPart>().Preposition);
            Assert.AreEqual(1, satchel.GetPart<PhysicsPart>().Weight);
            Assert.AreEqual(8, satchel.GetPart<CommercePart>().Value);
            Assert.IsNull(satchel.GetPart<StackerPart>());
            Assert.IsNull(typeof(InventoryItemGroups).GetMethod("CaptureIdentity", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(Entity), typeof(InventoryScreenData.ItemDisplay) }, null).Invoke(null,
                new object[] { e, new InventoryScreenData.ItemDisplay { Item = satchel, Name = satchel.GetDisplayName(), StackCount = 1 } }),
                "Merchant identity must not grant ordinary grouping permission.");
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            Assert.AreSame(satchel, e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "FieldSatchel"));
            Entity copy;
            using (var stream = new MemoryStream())
            {
                var writer = new SaveWriter(stream); writer.WriteEntityReference(e); writer.WriteQueuedEntityBodies();
                stream.Position = 0; var reader = new SaveReader(stream, Factory); copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            }
            Assert.True(Zone.RemoveEntity(e)); Assert.True(Zone.AddEntity(copy, 11, 10));
            Assert.True(MerchantStockService.Reconcile(copy, Zone, 612));
            var saved = copy.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "FieldSatchel");
            Assert.AreEqual(id, saved.ID); Assert.IsTrue(CarriedStorage.IsCarried(copy, saved));
            Assert.IsEmpty(saved.GetPart<ContainerPart>().Contents); Assert.AreEqual(3, Units(copy, "LampOil"));
        }

        [TestCase("capacity")] [TestCase("preposition")] [TestCase("locked")] [TestCase("filled")]
        [TestCase("null-contents")] [TestCase("null-entry")] [TestCase("nested")]
        [TestCase("foreign-container")] [TestCase("duplicate-container")] [TestCase("container-subclass")]
        [TestCase("missing-load")] [TestCase("foreign-load")] [TestCase("weight")] [TestCase("value")] [TestCase("label")]
        public void MalformedFreshSatchelRefusesTheWholeLotWithoutSpendingExistingShelfGoods(string fault)
        {
            var e = Keeper(); var pack = e.GetPart<InventoryPart>(); var old = Factory.CreateEntity("LampOil");
            Assert.True(pack.AddObject(old)); var before = pack.Objects.ToArray(); int purse = TradeSystem.GetDrams(e);
            Entity made = null, child = null;
            Probe("FieldSatchel", item =>
            {
                made = item; var container = item.GetPart<ContainerPart>();
                switch (fault)
                {
                    case "capacity": container.MaxItems = 7; break;
                    case "preposition": container.Preposition = "on"; break;
                    case "locked": container.Locked = true; break;
                    case "filled": case "nested":
                        child = Factory.CreateEntity(fault == "nested" ? "Sack" : "Starapple"); Assert.True(container.AddItem(child)); break;
                    case "null-contents": container.Contents = null; break;
                    case "null-entry": container.Contents.Add(null); break;
                    case "foreign-container": container.ParentEntity = Actor; break;
                    case "duplicate-container": item.Parts.Add(new ContainerPart { ParentEntity = item }); break;
                    case "container-subclass": item.RemovePart(container); item.AddPart(new UnknownMerchantContainer { MaxItems = 6 }); break;
                    case "missing-load": item.RemovePart(item.GetPart<ContainerLoadPart>()); break;
                    case "foreign-load": item.GetPart<ContainerLoadPart>().ParentEntity = Actor; break;
                    case "weight": item.GetPart<PhysicsPart>().Weight = 2; break;
                    case "value": item.GetPart<CommercePart>().Value = 99; break;
                    case "label": item.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "reserved" }); break;
                }
            });
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10)); Assert.NotNull(made);
            Assert.IsNull(e.GetPart<MerchantStockPart>()); CollectionAssert.AreEqual(before, pack.Objects);
            Assert.AreSame(e, old.GetPart<PhysicsPart>().InInventory); Assert.AreEqual(1, BarterDeal.Units(old));
            Assert.AreEqual(purse, TradeSystem.GetDrams(e)); Assert.False(pack.Objects.Contains(made));
            if (child != null) Assert.AreSame(made, child.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("filled")] [TestCase("capacity")] [TestCase("locked")] [TestCase("label")]
        public void ChangedResidentSatchelSurvivesAndDoesNotHideTheCleanShellDeficit(string change)
        {
            var e = Keeper(); Start(e); var pack = e.GetPart<InventoryPart>();
            var old = pack.Objects.Single(i => i.BlueprintName == "FieldSatchel"); var before = pack.Objects.ToArray();
            Entity child = null;
            if (change == "filled") { child = Factory.CreateEntity("Starapple"); Assert.True(old.GetPart<ContainerPart>().AddItem(child)); }
            if (change == "capacity") old.GetPart<ContainerPart>().MaxItems = 9;
            if (change == "locked") old.GetPart<ContainerPart>().Locked = true;
            if (change == "label") old.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "my roots" });
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311));
            CollectionAssert.IsSubsetOf(before, pack.Objects); Assert.AreEqual(before.Length + 1, pack.Objects.Count);
            Assert.AreSame(e, old.GetPart<PhysicsPart>().InInventory);
            var fresh = pack.Objects.Single(i => !before.Contains(i)); Assert.AreEqual("FieldSatchel", fresh.BlueprintName);
            Assert.IsEmpty(fresh.GetPart<ContainerPart>().Contents); Assert.AreEqual(6, fresh.GetPart<ContainerPart>().MaxItems);
            Assert.False(fresh.GetPart<ContainerPart>().IsLocked); Assert.IsNull(fresh.GetPart<StorageLabelPart>());
            if (child != null) { Assert.AreSame(child, old.GetPart<ContainerPart>().Contents.Single()); Assert.AreSame(old, child.GetPart<PhysicsPart>().InInventory); }
            if (change == "capacity") Assert.AreEqual(9, old.GetPart<ContainerPart>().MaxItems);
            if (change == "locked") Assert.True(old.GetPart<ContainerPart>().Locked);
            if (change == "label") Assert.AreEqual("my roots", old.GetPart<StorageLabelPart>().Text);
        }

        [Test]
        public void SatchelFilledAfterItsFactoryCheckCannotPublishTheStagedLot()
        {
            var e = Keeper(); var pack = e.GetPart<InventoryPart>(); var old = Factory.CreateEntity("Dagger");
            Assert.True(pack.AddObject(old)); Entity satchel = null, child = null;
            Factory.RegisterPartType<QuillholdFactoryProbe>();
            foreach (string bp in Choices.Append("FieldSatchel")) Factory.Blueprints[bp].Parts[nameof(QuillholdFactoryProbe)] = new Dictionary<string, string>();
            QuillholdFactoryProbe.CreatedCallback = item =>
            {
                if (item.BlueprintName == "FieldSatchel") { satchel = item; return; }
                if (satchel == null || child != null) return;
                child = Factory.CreateEntity("Starapple"); Assert.True(satchel.GetPart<ContainerPart>().AddItem(child));
                old.GetPart<MeleeWeaponPart>().HitBonus = 7;
            };
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10)); Assert.NotNull(child);
            CollectionAssert.AreEqual(new[] { old }, pack.Objects); Assert.IsNull(e.GetPart<MerchantStockPart>());
            Assert.AreEqual(7, old.GetPart<MeleeWeaponPart>().HitBonus);
            Assert.AreSame(child, satchel.GetPart<ContainerPart>().Contents.Single()); Assert.AreSame(satchel, child.GetPart<PhysicsPart>().InInventory);
        }
        [Test] public void EveryOriginalOptionalGoodAppearsInTheSixDayCycle()
        {
            var e = Keeper(); var s = Start(e); var seen = new HashSet<string>();
            for (int n = 0; n < 6; n++)
            {
                if (n > 0) Assert.True(MerchantStockService.Reconcile(e, Zone, 10 + n * WorldClock.DayLengthTicks));
                Assert.AreEqual(2, s.Specials.Count); Assert.False(s.BonusApplied);
                foreach (var i in s.Specials) { seen.Add(i.BlueprintName); Assert.True(MerchantStockService.IsSpecial(e, i)); }
            }
            CollectionAssert.AreEquivalent(Choices, seen);
        }
        [Test] public void OilPurchasePaysForThreeRealUnitsAndOnlyDeficitsReturnAfterTheBoundary()
        {
            var e = Keeper(); var s = Start(e); var oil = e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "LampOil");
            int purse = TradeSystem.GetDrams(Actor); Assert.True(TradeSystem.BuyFromTrader(Actor, e, oil));
            Assert.AreEqual(3, BarterDeal.Units(oil)); Assert.Less(TradeSystem.GetDrams(Actor), purse); Assert.Contains(oil, Pack.Objects);
            MerchantStockService.Reconcile(e, Zone, 310); Assert.AreEqual(0, Units(e, "LampOil"));
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311)); Assert.AreEqual(3, Units(e, "LampOil"));
            Assert.AreEqual(0, s.Generation);
        }
        [Test] public void ExistingOilIsCountedAndMergedWithoutAnAdditiveGrant()
        {
            var e = Keeper(); var oil = Factory.CreateEntity("LampOil"); Assert.True(e.GetPart<InventoryPart>().AddObject(oil));
            Start(e); Assert.AreEqual(3, Units(e, "LampOil"));
            Assert.AreEqual(1, e.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == "LampOil"));
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311)); Assert.AreEqual(3, Units(e, "LampOil"));
        }
        [TestCase("oil")] [TestCase("torch")] [TestCase("skin")]
        public void AlteredResidentGoodsSurviveAndDoNotHideAUsableSupplyDeficit(string kind)
        {
            var e = Keeper(); Start(e); string bp = kind == "oil" ? "LampOil" : kind == "torch" ? "Torch" : "Waterskin";
            var old = e.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == bp);
            if (kind == "oil") old.GetPart<ReagentPart>().PropertiesRaw = "different:7";
            if (kind == "torch") old.GetPart<FuelPart>().FuelMass = 1;
            if (kind == "skin") old.GetPart<WaterskinPart>().Charges = 1;
            Assert.True(MerchantStockService.Reconcile(e, Zone, 311)); Assert.Contains(old, e.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(kind == "oil" ? 6 : 2, Units(e, bp));
        }
        [TestCase("reagent")] [TestCase("flicker")]
        public void UnknownPayloadSubclassesRefuseFreshPublication(string kind)
        {
            var e = Keeper(); Probe(kind == "reagent" ? "LampOil" : "Torch", item =>
            {
                if (kind == "reagent") { item.RemovePart(item.GetPart<ReagentPart>()); item.AddPart(new UnknownMerchantReagent()); }
                else { item.RemovePart(item.GetPart<LightSourceFlickerPart>()); item.AddPart(new UnknownMerchantFlicker()); }
            });
            Assert.False(MerchantStockService.Reconcile(e, Zone, 10)); Assert.IsNull(e.GetPart<MerchantStockPart>());
        }
        [TestCase("oil")] [TestCase("flicker")] [TestCase("hearth-fuel")] [TestCase("hearth-install")]
        [TestCase("hearth-no-glow")] [TestCase("hearth-no-debit")]
        public void MalformedFreshGoodsCannotEstablishTheSupplyBaseline(string kind)
        {
            var e = Keeper(); string bp = kind == "oil" ? "LampOil" : kind == "flicker" ? "Torch" : "CampHearth";
            bool fired = false;
            Probe(bp, item =>
            {
                fired = true;
                if (kind == "oil") item.GetPart<ReagentPart>().PropertiesRaw = "combustible:999";
                if (kind == "flicker") item.GetPart<LightSourceFlickerPart>().Speed = float.NaN;
                if (kind == "hearth-fuel") item.GetPart<FuelPart>().FuelMass = 10;
                if (kind == "hearth-install") item.GetPart<PackableFixturePart>().SetTick = 10;
                if (kind == "hearth-no-glow") item.RemovePart(item.GetPart<HearthGlowPart>());
                if (kind == "hearth-no-debit") item.GetPart<FuelPart>().BurnRate = 0;
            });
            for (int n = 0; n < 6 && !fired; n++)
            {
                var before = e.GetPart<InventoryPart>().Objects.ToArray();
                bool result = MerchantStockService.Reconcile(e, Zone, 10 + n * WorldClock.DayLengthTicks);
                if (fired) { Assert.False(result); CollectionAssert.AreEqual(before, e.GetPart<InventoryPart>().Objects); }
                else Assert.True(result);
            }
            Assert.True(fired);
        }
        [TestCase("name")] [TestCase("set-tick")] [TestCase("fuel")] [TestCase("heat")]
        public void ChangedHearthConsignmentsArePreservedDuringRotation(string change)
        {
            var e = Keeper(); var s = Start(e); Entity hearth = null; int tick = 10;
            for (int n = 0; n < 6; n++)
            {
                hearth = s.Specials.FirstOrDefault(i => i.BlueprintName == "CampHearth"); if (hearth != null) break;
                tick += WorldClock.DayLengthTicks; Assert.True(MerchantStockService.Reconcile(e, Zone, tick));
            }
            Assert.NotNull(hearth);
            if (change == "name") hearth.GetPart<PackableFixturePart>().CampName = "returned kit";
            if (change == "set-tick") hearth.GetPart<PackableFixturePart>().SetTick = 4;
            if (change == "fuel") hearth.GetPart<FuelPart>().FuelMass = 2;
            if (change == "heat") hearth.GetPart<ThermalPart>().Temperature = 99;
            Assert.True(MerchantStockService.Reconcile(e, Zone, tick + WorldClock.DayLengthTicks)); Assert.Contains(hearth, e.GetPart<InventoryPart>().Objects);
            Assert.False(MerchantStockService.IsSpecial(e, hearth));
        }
        [TestCase("cloud")] [TestCase("turns")]
        public void GrenadeSightPayloadChangesPreventRetirement(string change)
        {
            var e = Keeper(); var s = Start(e); Entity grenade = null; int tick = 10;
            for (int n = 0; n < 6; n++)
            {
                grenade = s.Specials.FirstOrDefault(i => i.BlueprintName == "PoisonGasGrenade"); if (grenade != null) break;
                tick += WorldClock.DayLengthTicks; Assert.True(MerchantStockService.Reconcile(e, Zone, tick));
            }
            Assert.NotNull(grenade); var gas = grenade.GetPart<GasGrenadePart>();
            if (change == "cloud") gas.SightCloud = "veil-mist"; else gas.SightCloudTurns = 17;
            Assert.True(MerchantStockService.Reconcile(e, Zone, tick + WorldClock.DayLengthTicks)); Assert.Contains(grenade, e.GetPart<InventoryPart>().Objects);
        }
        [Test] public void BuyingAndResellingAHearthPermanentlyReleasesWithdrawalMembership()
        {
            var e = Keeper(); var s = Start(e); Entity hearth = null; int tick = 10;
            for (int n = 0; n < 6; n++)
            {
                hearth = s.Specials.FirstOrDefault(i => i.BlueprintName == "CampHearth"); if (hearth != null) break;
                tick += WorldClock.DayLengthTicks; Assert.True(MerchantStockService.Reconcile(e, Zone, tick));
            }
            Assert.NotNull(hearth); Assert.True(TradeSystem.BuyFromTrader(Actor, e, hearth));
            Assert.True(TradeSystem.SellToTrader(Actor, e, hearth)); Assert.False(MerchantStockService.IsSpecial(e, hearth));
            Assert.True(MerchantStockService.Reconcile(e, Zone, tick + WorldClock.DayLengthTicks)); Assert.Contains(hearth, e.GetPart<InventoryPart>().Objects);
        }
        [Test] public void OrdinaryGroupingIsNotExpandedByNewMerchantPayloads()
        {
            var e = Keeper(); Start(e); var method = typeof(InventoryItemGroups).GetMethod("CaptureIdentity", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(Entity), typeof(InventoryScreenData.ItemDisplay) }, null);
            foreach (var bp in new[] { "LampOil", "Torch", "Starapple", "CampHearth", "PoisonGasGrenade" })
            {
                var item = Factory.CreateEntity(bp); Assert.True(Pack.AddObject(item)); Assert.Contains(item, Pack.Objects);
                Assert.IsNull(method.Invoke(null, new object[] { Actor, new InventoryScreenData.ItemDisplay { Item = item,
                    Name = item.GetDisplayName(), Category = "", State = "", StackCount = 1 } }));
            }
        }
    }
    public sealed class UnknownMerchantReagent : ReagentPart { }
    public sealed class UnknownMerchantFlicker : LightSourceFlickerPart { }
    public sealed class UnknownMerchantContainer : ContainerPart { }
}

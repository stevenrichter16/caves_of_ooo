using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// EC6c (Docs/ECONOMY-SYSTEM.md §12.3): the barter screen. A barter trader opens straight into deal mode;
    /// a dram trader opens the shop and [D] switches. Keys mark units on either side, [S] balances with salt,
    /// [O] offers, and the balance and any refusal are painted on the screen itself. Also the salt purse a
    /// barter trader is restocked with instead of drams.
    /// </summary>
    public sealed class BarterScreenTests
    {
        static EntityFactory factory;
        EntityFactory oldTrader, oldLoadout, oldRestock;
        readonly List<GameObject> objects = new List<GameObject>();
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            FactionManager.Initialize(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
            oldTrader = TraderPart.Factory; oldLoadout = LoadoutPart.Factory; oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; LoadoutPart.Factory = null; TraderRestockSystem.Factory = null;
        }
        [TearDown] public void TearDown()
        {
            foreach (var o in objects) Object.DestroyImmediate(o);
            objects.Clear();
            TraderPart.Factory = oldTrader; LoadoutPart.Factory = oldLoadout; TraderRestockSystem.Factory = oldRestock;
            FactionManager.Reset(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
        }

        static (int, int) Cell(System.Func<int, int, bool> where)
        {
            for (int y = 0; y < WorldMap.Height; y++) for (int x = 0; x < WorldMap.Width; x++) if (where(x, y)) return (x, y);
            Assert.Fail("no such cell"); return (-1, -1);
        }
        static (int, int) Deep => Cell((x, y) => Tender.IsDeepWasteland(WorldMap.ToZoneID(x, y, 0)));
        static (int, int) Spread => Cell((x, y) => WorldMapAuthoring.BiomeAt(x, y) == BiomeType.Spread);

        (Zone zone, Entity player, Entity trader, TradeUI ui) Screen((int x, int y) cell)
        {
            var zone = new Zone(WorldMap.ToZoneID(cell.x, cell.y, 0));
            var trader = factory.CreateEntity("Merchant"); zone.AddEntity(trader, 10, 10);
            trader.GetPart<InventoryPart>().Objects.Clear();
            var player = factory.CreateEntity("Player"); zone.AddEntity(player, 11, 10);
            var ego = player.GetStat("Ego"); ego.Max = System.Math.Max(ego.Max, 40); ego.BaseValue = 34;
            TradeSystem.SetDrams(player, 100); TradeSystem.SetDrams(trader, 100);
            var host = new GameObject("TradeUI"); objects.Add(host);
            var ui = host.AddComponent<TradeUI>();
            ui.PlayerEntity = player; ui.CurrentZone = zone;
            return (zone, player, trader, ui);
        }
        static Entity Give(Entity holder, string blueprint, int count = 1)
        {
            var item = factory.CreateEntity(blueprint);
            var stacker = item.GetPart<StackerPart>(); if (stacker != null) stacker.StackCount = count;
            Assert.True(holder.GetPart<InventoryPart>().AddObject(item));
            return item;
        }
        static string ScreenText(TradeUI ui) => TradeLedgerTestReader.VisibleText(ui);
        static void Select(TradeUI ui, int panel, int index)
        {
            typeof(TradeUI).GetField("_panel", Private).SetValue(ui, panel);
            typeof(TradeUI).GetField(panel == 0 ? "_leftCursor" : "_rightCursor", Private).SetValue(ui, index);
        }

        [TestCase("MendingRiteGrimoire", false)]
        [TestCase("MendingRiteGrimoire", true)]
        [TestCase("GrimoireCopy", false)]
        [TestCase("WateringGrimoire", false)]
        [TestCase("WateringGrimoire", true)]
        public void ARepeatLessonIsVisibleBeforeBuyingAndLeavesTheBookAvailable(string blueprint, bool deal)
        {
            var (_, player, trader, ui) = Screen(Spread);
            TradeSystem.SetDrams(player, 400);
            var book = Give(trader, blueprint);
            var lesson = book.GetPart<GrimoirePart>();
            if (blueprint == "GrimoireCopy") lesson.KnowledgeProperty = "KnowsMendingRite";
            string title = book.GetDisplayName();
            int price = TradeSystem.GetItemValue(book);
            ui.Open(trader);
            StringAssert.DoesNotContain("Already learned", ScreenText(ui));
            StringAssert.DoesNotContain("Already learned", ui.SelectedDecisionDetails());
            ui.Close();

            if (string.IsNullOrEmpty(lesson.SkillClassName)) player.Properties[lesson.KnowledgeProperty] = "true";
            else
            {
                var skills = player.GetPart<CavesOfOoo.Skills.SkillsPart>();
                if (skills == null) { skills = new CavesOfOoo.Skills.SkillsPart(); player.AddPart(skills); }
                Assert.True(skills.AddSkill(new CavesOfOoo.Skills.Hydromancy_ConjureRain()));
            }
            ui.Open(trader);
            if (deal) ui.DealKey(KeyCode.D);
            StringAssert.Contains("Already learned", ScreenText(ui));
            StringAssert.Contains("Already learned", ui.SelectedDecisionDetails());
            if (!deal)
            {
                Command(ui, "ShowConfirmation");
                StringAssert.Contains("Already learned", ScreenText(ui));
                StringAssert.Contains("Already learned", ui.SelectedDecisionDetails());
            }
            Assert.AreEqual(title, book.GetDisplayName());
            Assert.AreEqual(price, TradeSystem.GetItemValue(book));
            Assert.AreEqual(400, TradeSystem.GetDrams(player));
            Assert.True(TradeSystem.CanBeTraded(book, player, trader, "Buy"));
            Assert.True(trader.GetPart<InventoryPart>().Objects.Contains(book));
        }

        [Test]
        public void OnlyTheBuyersLessonCountsAndBlankPaperHasNone()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var book = Give(trader, "MendingRiteGrimoire");
            trader.Properties["KnowsMendingRite"] = "true";
            ui.Open(trader);
            StringAssert.DoesNotContain("Already learned", ScreenText(ui));
            StringAssert.DoesNotContain("Already learned", ui.SelectedDecisionDetails());
            ui.Close();
            trader.GetPart<InventoryPart>().Objects.Clear();
            player.Properties["KnowsMendingRite"] = "true";
            Give(trader, "GrimoireCopy");
            ui.Open(trader);
            StringAssert.DoesNotContain("Already learned", ScreenText(ui));
            StringAssert.DoesNotContain("Already learned", ui.SelectedDecisionDetails());
        }

        [Test]
        public void ShopAndExamineDistinguishBlankTeachingPaperFromAnInscribedCopy()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var blank = Give(trader, "GrimoireCopy");
            ui.Open(trader);
            Assert.That(ScreenText(ui), Does.Contain("blank grimoire copy"));
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain("baker").And.Contain("lantern warden"));
            Command(ui, "ShowConfirmation");
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain("blank grimoire copy"));
            Assert.That(PartRoundTripHelper.RoundTripEntity(blank).GetDisplayName(), Is.EqualTo("blank grimoire copy"));
            Assert.AreEqual(20, TradeSystem.GetItemValue(blank));
            Assert.True(TradeSystem.CanBeTraded(blank, player, trader, "Buy"));
        }

        [TestCase("KnowsPurifyWater", "")]
        [TestCase("", "Hydromancy_ConjureRain")]
        public void InscribedCopiesKeepTheirTitlesAndNeverClaimToBeBlank(string knowledge, string skill)
        {
            var (_, player, trader, ui) = Screen(Spread);
            var book = Give(trader, "GrimoireCopy");
            book.GetPart<GrimoirePart>().KnowledgeProperty = knowledge;
            book.GetPart<GrimoirePart>().SkillClassName = skill;
            Assert.AreEqual("grimoire copy", book.GetDisplayName());
            book.GetPart<RenderPart>().DisplayName = "Silt's field notes";
            ui.Open(trader);
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain("Silt's field notes").And.Not.Contain("blank"));
            Assert.True(TradeSystem.CanBeTraded(book, player, trader, "Buy"));
        }

        static Entity BorrowNet(Entity player)
        {
            var net = Give(player, "KnotflaxCastNet");
            net.GetPart<StackerPart>().MaxStack = 1;
            net.SetTag("Rentable");
            net.SetTag("FieldToolLoan");
            net.AddPart(new RentalPart { InkPaid = 3, LessorBlueprintName = "Quartermaster" });
            return net;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoanShowsTheReturnInsteadOfAQuote(bool compose)
        {
            var (_, player, trader, ui) = Screen(Spread);
            BorrowNet(player);
            ui.Open(trader);
            Select(ui, 1, 0);
            if (compose) ui.DealKey(KeyCode.D);
            else Command(ui, "Render");
            Assert.True(TradeLedgerTestReader.VisibleLabels(ui).Any(label => label.text == "On loan"));
            Assert.That(ScreenText(ui), Does.Contain("1 Ink back").And.Not.Contain("[Enter] Sell").And.Not.Contain("Add one"));
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain("knotflax cast net").And.Contain("quartermaster")
                .And.Contain("1 Ink back").And.Not.Contain("Price:").And.Not.Contain("For one:"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoanRefusedBeforeCheckoutButTheSameNetCanBeSoldOnceOwned(bool barter)
        {
            var (_, player, trader, ui) = Screen(barter ? Deep : Spread);
            var net = BorrowNet(player);
            ui.Open(trader);
            Select(ui, 1, 0);
            if (barter)
            {
                ui.DealKey(KeyCode.Return);
                ui.DealKey(KeyCode.RightArrow);
                ui.DealKey(KeyCode.A);
                Assert.True(ui.Deal.IsEmpty);
            }
            else
            {
                Command(ui, "ShowConfirmation");
                Assert.AreEqual(false, typeof(TradeUI).GetField("_confirmActive", Private).GetValue(ui));
            }
            Assert.That(ui.StatusMessage, Does.Contain("loan"));
            Assert.True(player.GetPart<InventoryPart>().Contains(net));
            // Buying out a loan removes the part. Its rack tags are not a trade veto.
            net.RemovePart(net.GetPart<RentalPart>());
            ui.Open(trader);
            Select(ui, 1, 0);
            if (barter)
            {
                ui.DealKey(KeyCode.Return);
                Assert.AreEqual(1, ui.Deal.Giving(net));
            }
            else
            {
                Command(ui, "ShowConfirmation");
                Command(ui, "ConfirmTrade");
                Assert.True(trader.GetPart<InventoryPart>().Contains(net));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADramDealShowsWhoIsShortBeforeTheOffer(bool playerPays)
        {
            var (_, player, trader, ui) = Screen(Spread);
            var owner = playerPays ? trader : player;
            var payer = playerPays ? player : trader;
            var item = Give(owner, "ShatteredRimeGrimoire");
            ui.Open(trader);
            ui.DealKey(KeyCode.D);
            Select(ui, playerPays ? 0 : 1, 0);
            ui.DealKey(KeyCode.RightArrow);
            int due = System.Math.Abs(ui.Deal.Balance);
            Assert.Greater(due, 2);
            TradeSystem.SetDrams(payer, due - 2);

            ui.DealKey(KeyCode.LeftArrow);
            ui.DealKey(KeyCode.RightArrow);
            string quote = ui.DealSummary(out var color);
            Assert.That(ScreenText(ui), Does.Contain(quote));
            Assert.That(quote, Does.Contain(playerPays ? "You need 2 more drams" : "Trader needs 2 more drams"));
            Assert.That(color, Is.EqualTo(QudColorParser.BrightRed));
            Assert.AreSame(item, owner.GetPart<InventoryPart>().Objects.Single(i => i == item));
            Assert.That(TradeSystem.GetDrams(payer), Is.EqualTo(due - 2));

            TradeSystem.SetDrams(payer, due - 1);
            Assert.That(ui.DealSummary(out _), Does.Contain("1 more dram.").And.Not.Contain("1 more drams"));
            TradeSystem.SetDrams(payer, due);
            Assert.That(ui.DealSummary(out color), Does.Contain(playerPays ? $"You pay {due}" : $"You receive {due}").And.Not.Contain("need"));
            Assert.That(color, Is.EqualTo(QudColorParser.BrightYellow));
        }

        [Test] public void ABarterTraderOpensTheBarterScreen()
        {
            var (_, _, trader, ui) = Screen(Deep);
            Give(trader, "HealingTonic");
            ui.Open(trader);
            Assert.True(ui.IsDealMode);
            string text = ScreenText(ui);
            Assert.That(text, Does.Contain("Barter").IgnoreCase.And.Contain("salt").IgnoreCase);
            Assert.That(text, Does.Contain("Value").IgnoreCase.And.Contain("healing tonic").IgnoreCase);
            Assert.That(text, Does.Not.Match(@"(?i)\b100\s+drams\b|\$\s*100"), "a barter trader shows no dram purse");
            StringAssert.Contains("Mark goods on either side", ui.DealSummary(out _));
            Assert.False(ui.DealKey(KeyCode.D), "a barter trader has no shop to return to");
            Assert.True(ui.IsDealMode);
        }

        [Test] public void ADramTraderOpensTheShopAndDSwitchesToADeal()
        {
            var (_, _, trader, ui) = Screen(Spread);
            Give(trader, "HealingTonic");
            ui.Open(trader);
            Assert.False(ui.IsDealMode, "counter-check: a dram trader opens the shop");
            Assert.That(ScreenText(ui), Does.Contain("buy").IgnoreCase.And.Contain("deal").IgnoreCase);
            Assert.That(ScreenText(ui), Does.Contain("Drams").IgnoreCase, "a dram shop prices in drams");
            Assert.True(ui.DealKey(KeyCode.D)); Assert.True(ui.IsDealMode);
            Assert.That(ScreenText(ui), Does.Contain("deal").IgnoreCase.And.Contain("drams").IgnoreCase);
            Assert.True(ui.DealKey(KeyCode.D)); Assert.False(ui.IsDealMode);
        }

        static void Command(TradeUI ui, string method, params object[] args)
            => typeof(TradeUI).GetMethod(method, Private).Invoke(ui, args);

        (Entity player, Entity seller, TradeUI ui, Entity[] parts) BoardShelf(int count = 11)
        {
            var (_, player, trader, ui) = Screen(Spread);
            TradeSystem.SetDrams(player, 1000);
            player.GetStat("Ego").BaseValue = 12;
            var parts = Enumerable.Range(0, count).Select(_ => Give(trader, "TimberWallPanel")).ToArray();
            Give(trader, "HingedTimberDoor"); Give(trader, "CampAwning"); Give(trader, "CampBox");
            ui.Open(trader);
            return (player, trader, ui, parts);
        }

        static Entity FirstGood(Entity holder, string bp)
            => holder.GetPart<InventoryPart>().Objects.First(i => i.BlueprintName == bp);

        (Entity buyer, Entity shop, Entity drawing, TradeUI ui) HutCounter(bool own = false, int carried = 4, int stocked = 11)
        {
            var (buyer, shop, ui, _) = BoardShelf(stocked);
            var drawing = Give(own ? buyer : shop, "TrailHutPlan");
            for (int i = 0; i < carried; i++) Give(buyer, "TimberWallPanel");
            ui.Open(shop);
            Select(ui, own ? 1 : 0, own ? 0 : 4);
            Command(ui, "Render");
            return (buyer, shop, drawing, ui);
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(true, true)] [TestCase(false, true)]
        public void WorkroomOrderUsesTheSelectedDrawingAndOnlyMissingPhysicalParts(bool own, bool bringBench)
        {
            var (buyer, shop, ui, panels) = BoardShelf();
            var drawing = Give(own ? buyer : shop, "WorkroomPlan");
            Give(shop, "TrailHutPlan");
            var bench = Give(shop, "CampBench");
            for (int n = 0; n < 4; n++) Give(buyer, "TimberWallPanel");
            if (bringBench) Give(buyer, "CampBench");
            ui.Open(shop);
            Select(ui, own ? 1 : 0, own ? 0 : 4);
            Command(ui, "Render");
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("Camp bench").And.Not.Contain("Shade awning"));
            Assert.That(ScreenText(ui), Does.Contain(bringBench ? "+25 lb" : "+47 lb").And.Not.Contain("Partial order"));
            ui.DealKey(KeyCode.RightArrow);
            Assert.That(ScreenText(ui), Does.Contain("Partial order").And.Contain("4 more").And.Contain("+47 lb"));
            ui.DealKey(KeyCode.LeftArrow);
            ui.DealKey(KeyCode.Return);
            Assert.True(ui.IsDealMode);
            Assert.AreEqual(0, ui.Deal.Taking(drawing));
            Assert.AreEqual(0, ui.Deal.Taking(FirstGood(shop, "CampAwning")));
            Assert.AreEqual(bringBench ? 0 : 1, ui.Deal.Taking(bench));
            Assert.True(panels.All(p => ui.Deal.Taking(p) == 1));
            int cost = ui.Deal.DramsFromPlayer;
            ui.DealKey(KeyCode.O);
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1000 - cost, TradeSystem.GetDrams(buyer));
            Assert.AreSame(own ? buyer : shop, drawing.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(bringBench ? shop : buyer, bench.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, buyer.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == "CampBench"));
            Assert.AreEqual(15, buyer.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == "TimberWallPanel"));
        }

        [TestCase("used")] [TestCase("marked")] [TestCase("reserved")] [TestCase("forge")] [TestCase("moved")]
        [TestCase("broken")] [TestCase("drawing")]
        public void WorkroomOfferNeverSubstitutesADifferentBench(string change)
        {
            var (buyer, shop, ui, panels) = BoardShelf();
            var sheet = Give(shop, "WorkroomPlan");
            var first = Give(shop, "CampBench");
            var other = Give(shop, "CampBench");
            ui.Open(shop); Select(ui, 0, 4); Command(ui, "Render");
            KitPreview(ui);
            if (change == "drawing")
            {
                sheet.RemovePart(sheet.GetPart<ShelterPlanPart>());
                sheet.AddPart(new ShelterPlanPart());
            }
            if (change == "broken") Assert.True(first.ApplyEffect(new BrokenEffect()));
            if (change == "used") first.GetPart<PackableFixturePart>().PlacementSerial++;
            if (change == "marked") first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "home" });
            if (change == "reserved") first.AddPart(new LocalPorterReservationPart());
            if (change == "forge") first.RemovePart(first.GetPart<ForgePart>());
            if (change == "moved") shop.GetPart<InventoryPart>().RemoveObject(first);
            ui.DealKey(KeyCode.Return);
            Assert.True(ui.Deal == null || ui.Deal.IsEmpty);
            Assert.True(panels.All(p => p.GetPart<PhysicsPart>().InInventory == shop));
            Assert.AreSame(shop, other.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
        }

        const string SketchGrid = "1:" + "#####" + "#oWo#" + "#BoB#" + "#ooo#" + "##D##";
        static void WriteSketch(Entity sheet, string grid)
        {
            var field = typeof(ShelterPlanPart).GetField("Sketch");
            Assert.NotNull(field, "Sketch field");
            field.SetValue(sheet.GetPart<ShelterPlanPart>(), grid);
        }

        [TestCase("CampBox", "1 loaded")] [TestCase("CampAwning", "1 shade only")]
        public void HousingSketchShowsMixedConditionInMultiplePieces(string bp, string warning)
        {
            var (buyer, shop, ui, _) = BoardShelf();
            var drawing = Give(buyer, "WorkroomPlan");
            WriteSketch(drawing, bp == "CampBox" ? SketchGrid : SketchGrid.Replace('B', 'A'));
            var used = Give(buyer, bp);
            if (bp == "CampBox")
                Assert.True(used.GetPart<ContainerPart>().AddItem(factory.CreateEntity("Dagger")));
            else Assert.True(used.ApplyEffect(new BrokenEffect()));
            Give(buyer, bp);
            ui.Open(shop); Select(ui, 1, 0); Command(ui, "Render"); KitPreview(ui);
            StringAssert.Contains(warning, ScreenText(ui));
        }

        [TestCase("both")] [TestCase("one in pack")] [TestCase("partial")] [TestCase("print")]
        [TestCase("layout changed")] [TestCase("lost second")]
        public void HousingSketchBindsEverySeparateBoxAndChecksTheChosenLayout(string choice)
        {
            var (buyer, shop, ui, _) = BoardShelf(15);
            TradeSystem.SetDrams(buyer, 2000);
            var first = FirstGood(shop, "CampBox");
            var second = choice == "partial" ? null : Give(shop, "CampBox");
            var drawing = Give(buyer, "WorkroomPlan");
            Give(shop, "CampBench");
            if (choice == "one in pack") Give(buyer, "CampBox");
            WriteSketch(drawing, SketchGrid);
            ui.Open(shop);
            Select(ui, 1, 0);
            Command(ui, "Render");
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("My sketch"));
            if (choice == "print")
            {
                ui.DealKey(KeyCode.Tab);
                Assert.That(ScreenText(ui), Does.Contain("Printed"));
            }
            if (choice == "layout changed") WriteSketch(drawing, SketchGrid.Replace("#oWo#", "#Woo#"));
            if (choice == "lost second") shop.GetPart<InventoryPart>().RemoveObject(second);
            if (choice == "partial") Assert.That(ScreenText(ui), Does.Contain("Partial order"));
            ui.DealKey(KeyCode.Return);
            if (choice is "layout changed" or "lost second")
            {
                Assert.True(ui.Deal == null || ui.Deal.IsEmpty);
                Assert.AreEqual(2000, TradeSystem.GetDrams(buyer));
                return;
            }
            int count = choice == "both" ? 2 : 1;
            Assert.AreEqual(count, ui.Deal.Taking(first) + (second == null ? 0 : ui.Deal.Taking(second)));
            int cost = ui.Deal.DramsFromPlayer;
            ui.DealKey(KeyCode.O);
            ui.ConfirmPendingDeal();
            Assert.AreEqual(2000 - cost, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(count + (choice == "one in pack" ? 1 : 0), buyer.GetPart<InventoryPart>().Objects.Count(e => e.BlueprintName == "CampBox"));
            Assert.AreSame(buyer, drawing.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("")] [TestCase("2:unknown")] [TestCase("1:######oWo##BoB##ooo#######")]
        [TestCase("1:######oWo##BoB##o@o###D##")] [TestCase("1:##D###oWo##BoB##ooo###D##")]
        public void HousingSketchUnknownPayloadNeverChangesThePrintedOrder(string grid)
        {
            var (buyer, shop, ui, _) = BoardShelf();
            var drawing = Give(buyer, "WorkroomPlan");
            WriteSketch(drawing, grid);
            ui.Open(shop); Select(ui, 1, 0); Command(ui, "Render"); KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Not.Contain("My sketch").And.Contain("Camp bench"));
        }

        static void KitPreview(TradeUI ui)
        {
            Assert.That(ScreenText(ui), Does.Contain("Order parts"));
            Assert.True(ui.DealKey(KeyCode.P));
            Assert.That(ScreenText(ui), Does.Contain("Missing from pack").And.Contain("Drawing sold separately"));
        }

        [TestCase(true, false)] [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, true)]
        public void HousingKitPreviewEitherPlanThenEditAndPayForPhysicalGoodsOnly(bool own, bool all)
        {
            var (buyer, shop, drawing, ui) = HutCounter(own);
            var pack = buyer.GetPart<InventoryPart>(); var shelf = shop.GetPart<InventoryPart>();
            var start = pack.Objects.ToArray(); var stock = shelf.Objects.ToArray();
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("37 lb").And.Contain("41 lb after"));
            Assert.IsNull(ui.Deal);
            Assert.IsNull(ui.SelectedDecisionDetails());
            if (all) { ui.DealKey(KeyCode.RightArrow); Assert.That(ScreenText(ui), Does.Contain("45 lb after")); }
            ui.DealKey(KeyCode.Return);
            CollectionAssert.AreEqual(start, pack.Objects); CollectionAssert.AreEqual(stock, shelf.Objects);
            Assert.IsTrue(ui.IsDealMode);
            int qty = all ? 11 : 7;
            Assert.AreEqual(qty + 3, ui.Deal.Takes.Count);
            Assert.AreEqual(0, ui.Deal.Gives.Count);
            Assert.AreEqual(0, ui.Deal.Taking(drawing));
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain($"{qty} of 11"));
            var order = ui.Deal.Takes.Select(k => k.Item).ToArray();
            CollectionAssert.AreEquivalent(stock.Where(i => i.BlueprintName == "TimberWallPanel").Take(qty)
                .Concat(stock.Where(i => i.BlueprintName != "TimberWallPanel" && i != drawing)), order);
            int cost = order.Sum(i => TradeSystem.GetBuyPrice(i, TradeSystem.GetTradePerformance(buyer), shop));
            Assert.AreEqual(cost, ui.Deal.DramsFromPlayer);
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("Yes, confirm"));
            ui.ConfirmPendingDeal();
            CollectionAssert.AreEquivalent(start.Concat(order), pack.Objects);
            CollectionAssert.AreEquivalent(stock.Except(order), shelf.Objects);
            Assert.AreEqual(1000 - cost, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100 + cost, TradeSystem.GetDrams(shop));
            Assert.AreSame(own ? buyer : shop, drawing.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void HousingKitPreviewIsOptionalAndDoesNotReplaceAnExistingOffer()
        {
            var (buyer, shop, drawing, ui) = HutCounter();
            KitPreview(ui); ui.DealKey(KeyCode.Escape);
            Assert.True(ui.IsOpen); Assert.IsNull(ui.Deal);
            Command(ui, "ShowConfirmation");
            Assert.That(ScreenText(ui), Does.Contain("Buy item").And.Contain("trail hut plan"));
            Command(ui, "CancelConfirmation");
            ui.DealKey(KeyCode.D); ui.DealKey(KeyCode.Return);
            var original = ui.Deal;
            ui.DealKey(KeyCode.P);
            Assert.That(ui.StatusMessage, Does.Contain("offer"));
            Assert.AreSame(original, ui.Deal); Assert.AreSame(drawing, ui.Deal.Takes.Single().Item);
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
        }

        [Test] public void HousingKitCanLeaveTheBoxAndClothAndBuyExactlyNinePounds()
        {
            var (buyer, shop, drawing, ui) = HutCounter();
            var pack = buyer.GetPart<InventoryPart>(); pack.MaxWeight = 13;
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("28 lb over"));
            ui.DealKey(KeyCode.Return); ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("Edit offer"));
            ui.ConfirmPendingDeal();
            foreach (int part in new[] { 3, 2 }) { Select(ui, 0, part); ui.DealKey(KeyCode.LeftArrow); }
            Assert.AreEqual(8, ui.Deal.Takes.Count);
            ui.DealKey(KeyCode.O); ui.ConfirmPendingDeal();
            Assert.AreEqual(13, pack.GetCarriedWeight());
            Assert.AreEqual(11, pack.Objects.Count(x => x.BlueprintName == "TimberWallPanel"));
            Assert.AreSame(shop, drawing.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void HousingKitCountsRealLoosePartsAndDisclosesExceptions()
        {
            var (buyer, shop, drawing, ui) = HutCounter();
            Give(buyer, "HingedTimberDoor").AddPart(new LocalPorterReservationPart());
            var shade = Give(buyer, "CampAwning");
            Assert.True(shade.ApplyEffect(new BrokenEffect()));
            var box = Give(buyer, "CampBox");
            Assert.True(box.GetPart<ContainerPart>().AddItem(factory.CreateEntity("Dagger")));
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("shade only").And.Contain("loaded").And.Not.Contain("dagger"));
            ui.DealKey(KeyCode.Return);
            Assert.AreEqual(8, ui.Deal.Takes.Count);
            Assert.AreEqual(1, ui.Deal.Taking(FirstGood(shop, "HingedTimberDoor")));
            Assert.AreEqual(0, ui.Deal.Taking(FirstGood(shop, "CampBox")));
        }

        [Test] public void HousingKitAllCarriedStartsEmptyAndFullSetRemainsOptional()
        {
            var (buyer, shop, drawing, ui) = HutCounter(carried: 11);
            foreach (var bp in new[] { "HingedTimberDoor", "CampBox", "CampAwning" }) Give(buyer, bp);
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("All parts in your pack"));
            ui.DealKey(KeyCode.Return); Assert.IsNull(ui.Deal);
            ui.DealKey(KeyCode.RightArrow); ui.DealKey(KeyCode.Return);
            Assert.AreEqual(14, ui.Deal.Takes.Count);
        }

        [Test] public void HousingKitShowsShortStockBeforeSelectingOnlyWhatIsAvailable()
        {
            var (buyer, shop, drawing, ui) = HutCounter(stocked: 5);
            TradeSystem.SetDrams(buyer, 2);
            var wall = FirstGood(shop, "TimberWallPanel");
            wall.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Old" });
            FirstGood(shop, "CampBox").GetPart<ContainerPart>().Locked = true;
            FirstGood(shop, "HingedTimberDoor").GetPart<DestructiblePart>().HP--;
            FirstGood(shop, "CampAwning").ApplyEffect(new BrokenEffect());
            ui.Open(shop); Select(ui, 0, 5); Command(ui, "Render");
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain("Partial order").And.Contain("short").And.Contain("4 lb"));
            ui.DealKey(KeyCode.Return);
            Assert.AreEqual(4, ui.Deal.Takes.Count);
            Assert.False(ui.Deal.Takes.Any(k => k.Item == wall));
            ui.DealKey(KeyCode.O); ui.ConfirmPendingDeal();
            Assert.AreEqual(2, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(4, ui.Deal.Takes.Count);
        }

        [TestCase("CampBox", "Camp box")]
        [TestCase("HingedTimberDoor", "Hinged timber door")]
        [TestCase("CampAwning", "Shade awning")]
        public void HousingKitCountsEveryEligibleSingletonAndMarksOnlyTheOneShown(string bp, string label)
        {
            var (buyer, shop, _, ui) = HutCounter();
            var chosen = FirstGood(shop, bp);
            var spare = Give(shop, bp);
            var reserved = Give(shop, bp);
            reserved.AddPart(new LocalPorterReservationPart());
            ui.Open(shop); Select(ui, 0, 4); Command(ui, "Render");
            KitPreview(ui);
            Assert.That(ScreenText(ui), Does.Contain(label + "\n1\n0\n2\n1\n"));
            ui.DealKey(KeyCode.Return);
            Assert.AreEqual(1, ui.Deal.Taking(chosen));
            Assert.AreEqual(0, ui.Deal.Taking(spare));
            Assert.AreEqual(0, ui.Deal.Taking(reserved));
            ui.DealKey(KeyCode.O);
            shop.GetPart<InventoryPart>().RemoveObject(chosen);
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
            Assert.AreSame(shop, spare.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("plan")] [TestCase("pack")] [TestCase("door")] [TestCase("price")] [TestCase("reserve")]
        public void HousingKitAChangedPreviewNeverSilentlyCreatesADifferentOrder(string change)
        {
            var (buyer, shop, drawing, ui) = HutCounter();
            KitPreview(ui);
            if (change == "plan") shop.GetPart<InventoryPart>().RemoveObject(drawing);
            if (change == "pack") Give(buyer, "CampBox");
            if (change == "door") FirstGood(shop, "HingedTimberDoor").ID += "new";
            if (change == "price") FirstGood(shop, "CampBox").GetPart<CommercePart>().Value++;
            if (change == "reserve") FirstGood(shop, "CampAwning").AddPart(new LocalPorterReservationPart());
            ui.DealKey(KeyCode.Return);
            Assert.IsNull(ui.Deal); Assert.That(ui.StatusMessage, Is.Not.Empty);
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
        }

        [TestCase("price")] [TestCase("id")] [TestCase("access")] [TestCase("withdrawn")]
        [TestCase("quantity")] [TestCase("damaged")] [TestCase("substitution")]
        public void HousingKitConfirmingCannotAlterTheOtherSideOfTheDeal(string change)
        {
            var (buyer, shop, _, ui) = HutCounter();
            var payment = Give(buyer, "CampBench");
            var second = Give(buyer, "CampBench");
            var salt = Give(buyer, "PaleSalt", 3);
            KitPreview(ui); ui.DealKey(KeyCode.Return);
            Assert.True(ui.Deal.SetGive(payment, 1));
            Assert.True(ui.Deal.SetGive(salt, 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("Yes, confirm"));
            if (change == "price") payment.GetPart<CommercePart>().Value = 1;
            if (change == "id") payment.ID += "-changed";
            if (change == "access") payment.SetTag("NoTrade");
            if (change == "withdrawn") ui.Deal.SetGive(payment, 0);
            if (change == "quantity") ui.Deal.SetGive(salt, 2);
            if (change == "damaged") payment.ApplyEffect(new BrokenEffect());
            if (change == "substitution") { ui.Deal.SetGive(payment, 0); ui.Deal.SetGive(second, 1); }
            var before = shop.GetPart<InventoryPart>().Objects.ToArray();
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100, TradeSystem.GetDrams(shop));
            CollectionAssert.AreEqual(before, shop.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(3, BarterDeal.Units(salt));
            Assert.That(ui.StatusMessage, Is.Not.Empty);
        }

        [Test] public void HousingKitReviewListsExtraGoodsOnBothSides()
        {
            var (buyer, shop, _, ui) = HutCounter();
            KitPreview(ui); ui.DealKey(KeyCode.Return);
            Assert.True(ui.Deal.SetTake(Give(shop, "HealingTonic"), 1));
            foreach (string item in new[] { "CampBench", "PaleSalt", "Dagger", "Torch", "ShatteredRimeGrimoire" })
                Assert.True(ui.Deal.SetGive(Give(buyer, item), 1));
            ui.DealKey(KeyCode.O);
            string text = ScreenText(ui);
            Assert.That(text, Does.Contain("Yes, confirm").And.Not.Contain("more lines"));
            foreach (var name in new[] { "healing tonic", "dagger", "torch", "camp bench", "camp box" })
                Assert.That(text, Does.Contain("1 × " + name).IgnoreCase);
        }

        [Test] public void HousingKitReviewCanPageThroughBothLongListsBeforeConfirmation()
        {
            var (buyer, shop, _, ui) = HutCounter();
            KitPreview(ui); ui.DealKey(KeyCode.Return);
            TradeSystem.SetDrams(buyer, 10000);
            for (int i = 0; i < 7; i++) Assert.True(ui.Deal.SetTake(Give(shop, "HingedTimberDoor"), 1));
            Assert.True(ui.Deal.SetTake(Give(shop, "HealingTonic"), 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("1 / 2").And.Not.Contain("1 × healing tonic"));
            Assert.True(ui.DealKey(KeyCode.PageDown));
            Assert.That(ScreenText(ui), Does.Contain("2 / 2").And.Contain("1 × healing tonic"));
            Assert.True(ui.DealKey(KeyCode.PageUp));
            Assert.That(ScreenText(ui), Does.Contain("1 / 2").And.Contain("1 × camp box"));
            Assert.AreEqual(10000, TradeSystem.GetDrams(buyer));
        }

        [TestCase("box filled")] [TestCase("lock")] [TestCase("reserve")] [TestCase("access")]
        [TestCase("tear")] [TestCase("door")] [TestCase("price")] [TestCase("id")] [TestCase("replace")]
        public void HousingKitAChangedFixtureInvalidatesPayment(string change)
        {
            var (buyer, shop, drawing, ui) = HutCounter();
            KitPreview(ui); ui.DealKey(KeyCode.Return); ui.DealKey(KeyCode.O);
            var box = FirstGood(shop, "CampBox");
            var shade = FirstGood(shop, "CampAwning");
            var door = FirstGood(shop, "HingedTimberDoor");
            if (change == "box filled") box.GetPart<ContainerPart>().Contents.Add(factory.CreateEntity("Dagger"));
            if (change == "lock") box.GetPart<ContainerPart>().Locked = true;
            if (change == "reserve") door.AddPart(new LocalPorterReservationPart());
            if (change == "access") door.SetTag("NoTrade");
            if (change == "tear") shade.ApplyEffect(new BrokenEffect());
            if (change == "door") door.GetPart<DestructiblePart>().HP--;
            if (change == "price") box.GetPart<CommercePart>().Value++;
            if (change == "id") door.ID += "-changed";
            if (change == "replace") { shop.GetPart<InventoryPart>().RemoveObject(door); Give(shop, "HingedTimberDoor"); }
            var before = shop.GetPart<InventoryPart>().Objects.ToArray();
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1000, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100, TradeSystem.GetDrams(shop));
            CollectionAssert.AreEqual(before, shop.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(4, buyer.GetPart<InventoryPart>().Objects.Count);
            Assert.That(ui.StatusMessage, Is.Not.Empty);
        }

        [TestCase(1)] [TestCase(7)] [TestCase(11)]
        public void HousingOrderCashBuysCountedPiecesAndRoundsEachPrice(int count)
        {
            var (player, seller, ui, parts) = BoardShelf();
            string text = ScreenText(ui);
            Assert.That(text, Does.Contain("×11"));
            int each = TradeSystem.GetBuyPrice(parts[0], TradeSystem.GetTradePerformance(player), seller);
            Assert.Greater(each, 0);
            TradeSystem.SetDrams(player, each * count);
            Command(ui, "ShowConfirmation");
            Assert.That(ScreenText(ui), Does.Contain("Buy 1 / 11"));
            if (count < 11) Command(ui, "SelectAffordableAmount");
            else { Command(ui, "SetTradeAmount", count); Command(ui, "Render"); }
            Assert.That(ScreenText(ui), Does.Contain($"Buy {count} / 11").And.Contain($"{each * count} drams"));
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain($"{count} of 11").And.Contain($"{each * count} drams"));
            Command(ui, "ConfirmTrade");
            Assert.AreEqual(0, TradeSystem.GetDrams(player));
            CollectionAssert.AreEquivalent(parts.Take(count), player.GetPart<InventoryPart>().Objects);
            foreach (var piece in parts.Skip(count)) Assert.AreSame(seller, piece.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(7, 9)] [TestCase(11, 41)]
        public void HousingOrderSameDealBuysTheGapOrAllFourTypes(int count, int pounds)
        {
            var (player, seller, ui, parts) = BoardShelf();
            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = pounds;
            ui.DealKey(KeyCode.D);
            if (count == 11) ui.DealKey(KeyCode.A);
            else for (int i = 0; i < count; i++) ui.DealKey(KeyCode.Return);
            Assert.That(ScreenText(ui), Does.Contain($"{count} / 11 in offer").And.Contain($"{count} lb marked"));
            Assert.That(ui.SelectedDecisionDetails(), Does.Contain($"{count} of 11"));
            for (int i = 1; i <= (count == 7 ? 1 : 3); i++) { Select(ui, 0, i); ui.DealKey(KeyCode.Return); }
            Assert.AreEqual(count + (count == 7 ? 1 : 3), ui.Deal.Takes.Count);
            int cost = ui.Deal.DramsFromPlayer;
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain($"{count} × timber wall panel").And.Contain("hinged timber door")
                .And.Contain($"Pack after trade   {pounds} lb"));
            if (count == 11) Assert.That(ScreenText(ui), Does.Contain("shade awning").And.Contain("camp box"));
            ui.ConfirmPendingDeal();
            Assert.AreEqual(pounds, pack.GetCarriedWeight());
            Assert.AreEqual(1000 - cost, TradeSystem.GetDrams(player));
            CollectionAssert.IsSubsetOf(parts.Take(count), pack.Objects);
            Assert.True(parts.Skip(count).All(i => i.GetPart<PhysicsPart>().InInventory == seller));
        }

        [TestCase(false, "substitute")] [TestCase(true, "substitute")] [TestCase(true, "repriced")]
        [TestCase(true, "damage")] [TestCase(true, "mark")] [TestCase(false, "reserved")] [TestCase(true, "id")]
        public void HousingOrderCannotSubstituteOrSilentlyChangeAnOfferedPiece(bool compose, string change)
        {
            var (player, seller, ui, parts) = BoardShelf();
            var shelf = seller.GetPart<InventoryPart>();
            if (compose) { ui.DealKey(KeyCode.D); ui.DealKey(KeyCode.A); ui.DealKey(KeyCode.O); }
            else { Command(ui, "ShowConfirmation"); Command(ui, "SetTradeAmount", 7); }
            var seventh = parts[6];
            if (change == "mark") seventh.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Mine" });
            if (change == "damage") seventh.GetPart<DestructiblePart>().HP--;
            if (change == "reserved") seventh.AddPart(new LocalPorterReservationPart());
            if (change == "repriced" && seventh.GetPart<CommercePart>() is {} price) price.Value++;
            if (change == "id") seventh.ID = "different";
            if (change == "substitute") { Assert.True(shelf.RemoveObject(seventh)); Give(seller, "TimberWallPanel"); }
            var before = shelf.Objects.ToArray();
            Command(ui, "ConfirmTrade");
            Assert.AreEqual(1000, TradeSystem.GetDrams(player));
            CollectionAssert.AreEqual(before, shelf.Objects);
            Assert.IsEmpty(player.GetPart<InventoryPart>().Objects);
            Assert.That(ui.StatusMessage, Is.Not.Empty);
        }

        [TestCase("missing")] [TestCase("reordered")] [TestCase("changed")] [TestCase("replaced")]
        public void HousingOrderRedrawRemovesOnlyChangedPiecesAndRequiresReview(string change)
        {
            var (player, seller, ui, parts) = BoardShelf();
            ui.DealKey(KeyCode.D);
            Select(ui, 0, 1); ui.DealKey(KeyCode.Return);
            var door = ui.Deal.Takes.Single().Item;
            Select(ui, 0, 0);
            for (int i = 0; i < 7; i++) ui.DealKey(KeyCode.Return);
            ui.DealKey(KeyCode.O);
            var pack = seller.GetPart<InventoryPart>();
            if (change == "changed") parts[6].ID += "-different";
            else if (change == "reordered") pack.Objects.Reverse();
            else
            {
                Assert.True(pack.RemoveObject(parts[6]));
                if (change == "replaced") Give(seller, "TimberWallPanel");
            }
            ui.RestoreAfterDecisionReader();
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1000, TradeSystem.GetDrams(player));
            Assert.AreSame(door, ui.Deal.Takes.Single().Item);
            Assert.That(ui.StatusMessage, Does.Contain("panels"));
            ui.DealKey(KeyCode.O); ui.ConfirmPendingDeal();
            CollectionAssert.AreEqual(new[] { door }, player.GetPart<InventoryPart>().Objects);
        }

        [Test] public void HousingOrderReadingPreservesExactSelectionWhenAnUnselectedPieceLeaves()
        {
            var (player, seller, ui, parts) = BoardShelf();
            ui.DealKey(KeyCode.D);
            for (int i = 0; i < 7; i++) ui.DealKey(KeyCode.Return);
            Assert.True(seller.GetPart<InventoryPart>().RemoveObject(parts[9]));
            ui.RestoreAfterDecisionReader();
            ui.DealKey(KeyCode.LeftArrow);
            ui.DealKey(KeyCode.O); ui.ConfirmPendingDeal();
            CollectionAssert.AreEquivalent(parts.Take(6), player.GetPart<InventoryPart>().Objects);
        }

        [TestCase("cash")] [TestCase("offer")] [TestCase("reserved")] [TestCase("changed")]
        public void HousingOrderReturnOnlyTwoPlainSparesAndProtectTheRest(string method)
        {
            var (player, seller, ui, parts) = BoardShelf();
            var spares = Enumerable.Range(0, 4).Select(_ => Give(player, "TimberWallPanel")).ToArray();
            spares[1].AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Loft" });
            int each = TradeSystem.GetSellPrice(spares[0], TradeSystem.GetTradePerformance(player), seller);
            TradeSystem.SetDrams(seller, 2 * each);
            ui.Open(seller);
            Select(ui, 1, 0);
            if (method == "cash" || method == "reserved")
            {
                Command(ui, "ShowConfirmation"); Command(ui, "SelectAffordableAmount");
                Assert.That(ui.SelectedDecisionDetails(), Does.Contain("Sell 2 of 3 from your pack"));
                if (method == "reserved") spares[2].AddPart(new LocalPorterReservationPart());
                Command(ui, "ConfirmTrade");
            }
            else
            {
                ui.DealKey(KeyCode.D); ui.DealKey(KeyCode.A); ui.DealKey(KeyCode.LeftArrow);
                ui.DealKey(KeyCode.O);
                Assert.That(ScreenText(ui), Does.Contain("2 × timber wall panel"));
                if (method == "changed") spares[2].GetPart<DestructiblePart>().HP--;
                ui.ConfirmPendingDeal();
            }
            bool sold = method == "cash" || method == "offer";
            Assert.AreEqual(sold ? 1000 + 2 * each : 1000, TradeSystem.GetDrams(player));
            Assert.AreEqual(sold ? 0 : 2 * each, TradeSystem.GetDrams(seller));
            for (int i = 0; i < spares.Length; i++)
                Assert.AreSame(sold && i % 2 == 0 ? seller : player, spares[i].GetPart<PhysicsPart>().InInventory);
            Assert.True(parts.All(p => p.GetPart<PhysicsPart>().InInventory == seller));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingOrderSwapTwoPlainLotsOnlyWhenTheSellerCanTakeTheOfferFirst(bool full)
        {
            var (player, seller, ui, parts) = BoardShelf();
            var outgoing = Enumerable.Range(0, 3).Select(_ => Give(player, "TimberWallPanel")).ToArray();
            var shelf = seller.GetPart<InventoryPart>();
            shelf.MaxWeight = shelf.GetCarriedWeight() + (full ? 1 : 2);
            ui.Open(seller);
            ui.DealKey(KeyCode.D);
            for (int panel = 0; panel <= 1; panel++)
            {
                Select(ui, panel, 0);
                ui.DealKey(KeyCode.Return); ui.DealKey(KeyCode.Return);
            }
            int net = ui.Deal.DramsFromPlayer;
            Assert.Greater(net, 0);
            ui.DealKey(KeyCode.O);
            if (full) Assert.That(ScreenText(ui), Does.Contain("Trader can't carry the offer."));
            ui.ConfirmPendingDeal();
            Assert.AreEqual(full ? 1000 : 1000 - net, TradeSystem.GetDrams(player));
            var expected = full ? outgoing : parts.Take(2).Append(outgoing[2]).ToArray();
            CollectionAssert.AreEquivalent(expected, player.GetPart<InventoryPart>().Objects);
            foreach (var item in parts.Concat(outgoing))
                Assert.AreEqual(!expected.Contains(item), shelf.Contains(item));
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingOrderCashShowsTheActualLoadThatCannotFitAndAllowsOneLess(bool buying)
        {
            var (player, seller, ui, parts) = BoardShelf();
            for (int i = 0; i < 3; i++) Give(player, "TimberWallPanel");
            var receiver = (buying ? player : seller).GetPart<InventoryPart>();
            int initial = receiver.GetCarriedWeight();
            receiver.MaxWeight = initial + 2;
            ui.Open(seller); Select(ui, buying ? 0 : 1, 0);
            Command(ui, "ShowConfirmation"); Command(ui, "SetTradeAmount", 3); Command(ui, "Render");
            Assert.That(ScreenText(ui), Does.Contain("1 lb over").And.Not.Contain("Yes, confirm"));
            Command(ui, "ConfirmTrade");
            Assert.AreEqual(1000, TradeSystem.GetDrams(player));
            Command(ui, "SetTradeAmount", 2); Command(ui, "Render"); Command(ui, "ConfirmTrade");
            Assert.AreEqual(initial + 2, receiver.GetCarriedWeight());
        }

        [Test] public void HousingOrderFreshPiecesStaySeparateFromDamagedAndReinstalledOnes()
        {
            var (player, seller, ui, parts) = BoardShelf(5);
            parts[1].GetPart<DestructiblePart>().HP--;
            parts[2].GetPart<PackableFixturePart>().PlacementSerial++;
            parts[3].AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Spare" });
            ui.Open(seller);
            Assert.That(ScreenText(ui), Does.Contain("×2").And.Contain("Spare")
                .And.Contain("11/12 HP").And.Contain("used"));
            ui.DealKey(KeyCode.D); ui.DealKey(KeyCode.A);
            CollectionAssert.AreEquivalent(new[] { parts[0], parts[4] }, ui.Deal.Takes.Select(l => l.Item));
            ui.DealKey(KeyCode.LeftArrow);
            Assert.AreSame(parts[0], ui.Deal.Takes.Single().Item);
            ui.DealKey(KeyCode.LeftArrow);
            Assert.True(ui.Deal.IsEmpty);
        }

        [Test] public void TheOfferShowsTheActualShelterOrderAndPoundsToRemoveBeforePayment()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var door = Give(trader, "HingedTimberDoor"); var shade = Give(trader, "CampAwning"); var box = Give(trader, "CampBox");
            TradeSystem.SetDrams(player, 1000);
            var pack = player.GetPart<InventoryPart>();
            int start = pack.GetCarriedWeight(); pack.MaxWeight = start + 18;
            ui.Open(trader); ui.DealKey(KeyCode.D);
            foreach (var part in new[] { door, shade, box }) Assert.True(ui.Deal.SetTake(part, 1));
            ui.DealKey(KeyCode.O);
            string page = ScreenText(ui);
            Assert.That(page, Does.Contain("1 × hinged timber door").And.Contain("1 × shade awning").And.Contain("1 × camp box"));
            Assert.That(page, Does.Contain("12 lb over the pack limit").And.Contain("Edit offer").And.Not.Contain("Yes, confirm"));
            ui.ConfirmPendingDeal();
            Assert.AreEqual(1, ui.Deal.Taking(box));
            Assert.AreEqual(1, ui.Deal.Taking(shade));
            Assert.AreEqual(1, ui.Deal.Taking(door));
            Assert.AreEqual(start, pack.GetCarriedWeight()); Assert.AreEqual(1000, TradeSystem.GetDrams(player));
        }

        [Test] public void DisclosedMarksAndExtraLinesStayVisibleOnTheOffer()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var box = Give(player, "CampBox");
            box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Pantry" });
            var items = new[] { box, Give(player, "HingedTimberDoor"), Give(player, "Dagger"), Give(player, "Torch") };
            TradeSystem.SetDrams(trader, 1000);
            ui.Open(trader); ui.DealKey(KeyCode.D);
            foreach (var part in items) Assert.True(ui.Deal.SetGive(part, 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("1 × camp box [Pantry]").And.Contain("1 × hinged timber door")
                .And.Contain("1 × dagger").And.Contain("1 × torch"));
        }

        [Test] public void TheMerchantNeedsSpaceBeforeTheTravelersPurchaseLeavesTheShelf()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var door = Give(player, "HingedTimberDoor"); var shade = Give(trader, "CampAwning");
            trader.GetPart<InventoryPart>().MaxWeight = 16;
            ui.Open(trader); ui.DealKey(KeyCode.D);
            Assert.True(ui.Deal.SetGive(door, 1)); Assert.True(ui.Deal.SetTake(shade, 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("Trader can't carry").And.Contain("Edit offer"));
            ui.ConfirmPendingDeal();
            Assert.AreSame(player, door.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(trader, shade.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void APackProjectionCountsMarkedUnitsAndSubtractsOnlyTheOfferedGoods()
        {
            var (_, player, trader, ui) = Screen(Spread);
            var salt = Give(player, "PaleSalt", 6);
            var door = Give(trader, "HingedTimberDoor");
            var pack = player.GetPart<InventoryPart>();
            int before = pack.GetCarriedWeight();
            ui.Open(trader); ui.DealKey(KeyCode.D);
            Assert.True(ui.Deal.SetGive(salt, 2)); Assert.True(ui.Deal.SetTake(door, 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain("2 × pale-salt").And.Contain($"Pack after trade   {before} lb"));
            Assert.AreEqual(6, BarterDeal.Units(salt));
            Assert.AreSame(trader, door.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(true)] [TestCase(false)]
        public void TheLoadWarningDistinguishesStorageRefusalFromOrdinaryOverburden(bool boxFirst)
        {
            var (_, player, trader, ui) = Screen(Spread);
            var box = Give(trader, "CampBox"); var shade = Give(trader, "CampAwning");
            var pack = player.GetPart<InventoryPart>();
            Assert.AreEqual(0, pack.GetCarriedWeight());
            player.GetStat("Strength").BaseValue = 1;
            Assert.AreEqual(15, pack.GetMaxCarryWeight());
            TradeSystem.SetDrams(player, 1000);
            ui.Open(trader); ui.DealKey(KeyCode.D);
            Assert.True(ui.Deal.SetTake(boxFirst ? box : shade, 1)); Assert.True(ui.Deal.SetTake(boxFirst ? shade : box, 1));
            ui.DealKey(KeyCode.O);
            Assert.That(ScreenText(ui), Does.Contain(boxFirst ? "Overburdened" : "camp box won't fit"));
            Assert.AreEqual(boxFirst, Barter.TryDeal(ui.Deal, out _));
            Assert.AreEqual(boxFirst, pack.IsOverburdened());
        }

        [Test] public void MarkingAndOfferingThroughTheScreenTradesTheGoods()
        {
            var (_, player, trader, ui) = Screen(Deep);
            var tonic = Give(trader, "HealingTonic"); var sword = Give(player, "LongSword");
            ui.Open(trader);
            Select(ui, 0, 0); Assert.True(ui.DealKey(KeyCode.Return)); Assert.AreEqual(1, ui.Deal.Taking(tonic));
            Assert.That(ScreenText(ui), Does.Contain("Short").IgnoreCase);
            Select(ui, 1, 0); Assert.True(ui.DealKey(KeyCode.Return)); Assert.AreEqual(1, ui.Deal.Giving(sword));
            Assert.That(ScreenText(ui), Does.Contain("They keep").IgnoreCase);
            Assert.That(ScreenText(ui), Does.Contain("in offer").IgnoreCase, "the selected item shows its marked quantity");
            Assert.True(ui.DealKey(KeyCode.O));
            Assert.That(ScreenText(ui), Does.Contain("Yes").IgnoreCase.And.Contain("No").IgnoreCase);
            ui.ConfirmPendingDeal();
            Assert.True(player.GetPart<InventoryPart>().Contains(tonic)); Assert.True(trader.GetPart<InventoryPart>().Contains(sword));
            Assert.True(ui.Deal.IsEmpty, "a fresh deal after success");
            Assert.AreEqual(100, TradeSystem.GetDrams(player));
        }

        [Test] public void AShortOfferIsExplainedOnTheScreen()
        {
            var (_, player, trader, ui) = Screen(Deep);
            var sword = Give(trader, "LongSword");
            ui.Open(trader);
            Select(ui, 0, 0); ui.DealKey(KeyCode.Return);
            Assert.True(ui.DealKey(KeyCode.O));
            Assert.AreEqual(Barter.Explain("short"), ui.StatusMessage);
            Assert.That(ScreenText(ui), Does.Contain("Not enough").IgnoreCase);
            Assert.True(trader.GetPart<InventoryPart>().Contains(sword), "nothing moved");
        }

        [Test] public void LeftRemovesAndAllTogglesTheWholeStack()
        {
            var (_, player, trader, ui) = Screen(Deep);
            var salt = Give(player, "PaleSalt", 9);
            ui.Open(trader);
            Select(ui, 1, 0);
            ui.DealKey(KeyCode.RightArrow); ui.DealKey(KeyCode.RightArrow); Assert.AreEqual(2, ui.Deal.Giving(salt));
            Assert.That(ScreenText(ui), Does.Match(@"(?i)\b2\s*(?:/|of)\s*9\s+in offer\b"));
            ui.DealKey(KeyCode.LeftArrow); Assert.AreEqual(1, ui.Deal.Giving(salt));
            ui.DealKey(KeyCode.A); Assert.AreEqual(9, ui.Deal.Giving(salt));
            ui.DealKey(KeyCode.A); Assert.AreEqual(0, ui.Deal.Giving(salt));
            Assert.That(ScreenText(ui), Does.Match(@"(?i)\b0\s*(?:/|of)\s*9\s+in offer\b"));
        }

        [Test] public void TheSaltKeyBalancesAShortDeal()
        {
            var (_, player, trader, ui) = Screen(Deep);
            Give(player, "PaleSalt", 40); Give(trader, "LongSword");
            ui.Open(trader);
            Select(ui, 0, 0); ui.DealKey(KeyCode.Return);
            Assert.Less(ui.Deal.Balance, 0, "precondition");
            ui.DealKey(KeyCode.S);
            Assert.GreaterOrEqual(ui.Deal.Balance, 0);
            Assert.That(ScreenText(ui), Does.Not.Match(@"(?i)\bShort\s+\d"));
        }

        [Test] public void TheSaltKeySaysSoWhenThereIsNoSalt()
        {
            var (_, _, trader, ui) = Screen(Deep);
            Give(trader, "LongSword");
            ui.Open(trader);
            Select(ui, 0, 0); ui.DealKey(KeyCode.Return); ui.DealKey(KeyCode.S);
            StringAssert.Contains("no salt", ui.StatusMessage);
        }

        // ════════════════ the salt purse ════════════════

        [Test] public void ABarterTraderIsRestockedWithSaltNotDrams()
        {
            TraderRestockSystem.Factory = factory;
            var (zone, _, trader, _) = Screen(Deep);
            TradeSystem.SetDrams(trader, 0);
            Assert.GreaterOrEqual(TraderRestockSystem.RestockZone(zone, 1000), 1, "the salt purse (and the emptied shelf) restock");
            Assert.AreEqual(0, TradeSystem.GetDrams(trader), "no drams where drams are dead weight");
            int floor = TraderRestockSystem.SaltFloorUnits(trader, factory.CreateEntity("PaleSalt"));
            Assert.Greater(floor, 0);
            int Salt() => trader.GetPart<InventoryPart>().Objects.Where(o => o.HasTag(RegionalValue.SaltTag)).Sum(o => BarterDeal.Units(o));
            Assert.AreEqual(floor, Salt(), "salt worth the dram floor");
            Assert.AreEqual(0, TraderRestockSystem.RestockZone(zone, 1100), "not again within the interval");
            trader.GetPart<InventoryPart>().Objects.RemoveAll(o => o.HasTag(RegionalValue.SaltTag));
            TraderRestockSystem.RestockZone(zone, 1000 + TraderRestockSystem.RestockIntervalTurns + 1);
            Assert.AreEqual(floor, Salt(), "spent salt is topped up after the interval");
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "SaltRestocked", Limit = 1 }).Records.Count);
        }

        [Test] public void ADramTraderIsRestockedWithDramsNotSalt()
        {
            TraderRestockSystem.Factory = factory;
            var (zone, _, trader, _) = Screen(Spread);
            TradeSystem.SetDrams(trader, 0);
            TraderRestockSystem.RestockZone(zone, 1000);
            Assert.AreEqual(TraderRestockSystem.DramsFloor, TradeSystem.GetDrams(trader));
            Assert.False(trader.GetPart<InventoryPart>().Objects.Any(o => o.HasTag(RegionalValue.SaltTag)));
        }

        /// <summary>The purse is worth the same everywhere: fewer units where salt is precious.</summary>
        [Test] public void TheSaltPurseIsWorthTheDramFloorAtTheLocalPrice()
        {
            var salt = factory.CreateEntity("PaleSalt");
            var zone = new Zone(WorldMap.ToZoneID(Deep.Item1, Deep.Item2, 0));
            var trader = factory.CreateEntity("Merchant"); zone.AddEntity(trader, 10, 10);
            int units = TraderRestockSystem.SaltFloorUnits(trader, salt);
            double unit = 12 * RegionalValue.Modifier(salt, trader);
            Assert.GreaterOrEqual(units * unit, TraderRestockSystem.DramsFloor);
            Assert.Less((units - 1) * unit, TraderRestockSystem.DramsFloor);
        }
    }
}

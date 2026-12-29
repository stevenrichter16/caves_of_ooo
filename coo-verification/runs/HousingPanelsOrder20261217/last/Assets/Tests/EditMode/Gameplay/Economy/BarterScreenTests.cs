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
            Assert.That(ScreenText(ui), Does.Contain("1 × camp box [Pantry]").And.Contain("+2 more lines"));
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

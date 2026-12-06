using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class FiftyClarityReaderInputTests
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        HotbarSaveFixture scope;
        InputHandler input;
        EntityFactory factory;
        Entity actor;
        Zone zone;
        TurnManager turns;
        readonly List<GameObject> objects = new List<GameObject>();
        [SetUp] public void Setup()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = new EntityFactory(); factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
            actor = factory.CreateEntity("Player"); zone = new Zone("Overworld.2.6.0"); zone.AddEntity(actor, 10, 10);
            zone.GetCell(10, 10).Explored = zone.GetCell(10, 10).IsVisible = true;
            turns = new TurnManager(); turns.AddEntity(actor); turns.ProcessUntilPlayerTurn();
            input = Make<InputHandler>(); input.PlayerEntity = actor; input.CurrentZone = zone; input.TurnManager = turns;
            input.AnnouncementUI = Make<AnnouncementUI>(); input.InventoryUI = Make<InventoryUI>();
            input.InventoryUI.PlayerEntity = actor; input.InventoryUI.CurrentZone = zone;
            input.PickupUI = Make<PickupUI>(); input.PickupUI.PlayerEntity = actor; input.PickupUI.CurrentZone = zone;
            input.TradeUI = Make<TradeUI>(); input.TradeUI.PlayerEntity = actor; input.TradeUI.CurrentZone = zone;
            MessageLog.Clear();
        }
        [TearDown] public void Teardown() { foreach (var obj in objects) UnityEngine.Object.DestroyImmediate(obj); objects.Clear(); scope?.Dispose(); }
        T Make<T>() where T : Component { var obj = new GameObject(typeof(T).Name); obj.SetActive(false); objects.Add(obj); return obj.AddComponent<T>(); }
        object Call(string method, params object[] args)
        { var info = typeof(InputHandler).GetMethod(method, Private); Assert.NotNull(info, "Missing actual UI reader route " + method); return info.Invoke(input, args); }
        string State => typeof(InputHandler).GetField("_inputState", Private).GetValue(input).ToString();
        void StateAs(string state) { var field = typeof(InputHandler).GetField("_inputState", Private); field.SetValue(input, Enum.Parse(field.FieldType, state)); }
        void Close() { input.AnnouncementUI.Close(); Call("CloseAnnouncement"); }
        string Read()
        { var lines = new List<string>(); for (int p = 0; p < input.AnnouncementUI.PageCount; p++) { input.AnnouncementUI.GoToPage(p); lines.AddRange(input.AnnouncementUI.VisibleLines); } return string.Join(" ", lines); }

        [Test]
        public void OrritsTrapShowsItsWildFishingGroundInTradeAndCarriedF1()
        {
            var world = OverworldZoneManager.CreateDetached(factory, 64);
            var town = world.GetZone(MorrowfastSceneRuntime.ZoneID);
            world.SetActiveZone(town);
            var merchant = MorrowfastSceneRuntime.FindOwner(town, "southwest-craftsperson");
            var stall = town.GetEntityCell(merchant);
            Assert.True(zone.RemoveEntity(actor));
            Assert.True(town.AddEntity(actor, stall.X + 1, stall.Y));
            input.CurrentZone = input.TradeUI.CurrentZone = input.InventoryUI.CurrentZone = town;
            input.InventoryUI.EntityFactory = factory;

            input.TradeUI.Open(merchant);
            StateAs("TradeOpen");
            var stock = TradeSystem.GetTraderStock(merchant);
            int row = stock.FindIndex(item => item.BlueprintName == "CampFishTrap");
            Assert.That(row, Is.GreaterThanOrEqualTo(0));
            var trap = stock[row];
            typeof(TradeUI).GetField("_leftCursor", Private).SetValue(input.TradeUI, row);
            int funds = TradeSystem.GetDrams(actor), tick = turns.TickCount, cached = world.CachedZones.Count;
            Call("OpenTradeDetailsReader");
            AssertFishingGuidance();
            Close();
            Assert.AreEqual(funds, TradeSystem.GetDrams(actor));
            Assert.True(merchant.GetPart<InventoryPart>().Contains(trap));

            input.TradeUI.Close();
            StateAs("Normal");
            Assert.True(TradeSystem.BuyFromTrader(actor, merchant, trap));
            Call("OpenInventory");
            Assert.True(input.InventoryUI.ReopenItemActionPopupFor(trap));
            Call("OpenInventoryDetailsReader");
            AssertFishingGuidance();
            Assert.True(actor.GetPart<InventoryPart>().Contains(trap));
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(cached, world.CachedZones.Count);

            void AssertFishingGuidance()
            {
                Assert.AreEqual("AnnouncementOpen", State);
                string text = Read().ToLowerInvariant();
                Assert.That(text, Does.Contain("mended fish trap").And.Contain("stump").And.Contain("cascade basin"));
                Assert.That(text, Does.Contain("shore"));
                Assert.That(text.Contains("outside settlements") || text.Contains("outside town"), Is.True);
            }
        }

        [TestCase("controls", false)] [TestCase("controls", true)]
        [TestCase("status", false)] [TestCase("status", true)]
        [TestCase("loot", false)] [TestCase("loot", true)]
        [TestCase("trade", false)] [TestCase("trade", true)]
        public void ReaderUsesActualSelectedContextPreservesWorldNoticeAndReturnsWithoutAction(string kind, bool pending)
        {
            string originalState = "Normal", expected = "Controls", method = "OpenControlsReader";
            Entity item = null;
            if (kind == "status")
            {
                actor.ApplyEffect(new HeartFlameEffect(2, 9)); Call("OpenInventory");
                originalState = "InventoryOpen"; expected = "Heart Flame"; method = "OpenPlayerStatusReader";
            }
            else if (kind == "loot")
            {
                item = factory.CreateEntity("Dagger"); item.GetPart<RenderPart>().DisplayName = "CLARITY_LOOT_SENTINEL";
                zone.AddEntity(item, 10, 10); input.PickupUI.Open(new List<Entity> { item }); StateAs("PickupOpen");
                originalState = "PickupOpen"; expected = "CLARITY_LOOT_SENTINEL"; method = "OpenPickupDetailsReader";
            }
            else if (kind == "trade")
            {
                var trader = factory.CreateEntity("Player"); item = factory.CreateEntity("Dagger");
                item.GetPart<RenderPart>().DisplayName = "CLARITY_STOCK_SENTINEL";
                trader.GetPart<InventoryPart>().AddObject(item); input.TradeUI.Open(trader); StateAs("TradeOpen");
                originalState = "TradeOpen"; expected = "CLARITY_STOCK_SENTINEL"; method = "OpenTradeDetailsReader";
            }
            MessageLog.Add("Existing combat observation.");
            if (pending) MessageLog.AddAnnouncement("Existing world notice.");
            var log = MessageLog.GetAllEntries(); var queue = MessageLog.GetPendingAnnouncementsSnapshot();
            int tick = turns.TickCount, energy = turns.GetEnergy(actor), quantity = item?.GetPart<StackerPart>()?.StackCount ?? 0;
            Call(method);
            Assert.AreEqual("AnnouncementOpen", State); StringAssert.Contains(expected, Read());
            CollectionAssert.AreEqual(log, MessageLog.GetAllEntries()); CollectionAssert.AreEqual(queue, MessageLog.GetPendingAnnouncementsSnapshot());
            Close();
            if (pending) { Assert.AreEqual("AnnouncementOpen", State); StringAssert.Contains("Existing world notice.", Read()); Close(); }
            Assert.AreEqual(originalState, State);
            Assert.AreEqual(tick, turns.TickCount); Assert.AreEqual(energy, turns.GetEnergy(actor));
            if (item != null) { Assert.False(actor.GetPart<InventoryPart>().Contains(item)); Assert.AreEqual(quantity, item.GetPart<StackerPart>().StackCount); }
            if (kind == "loot") Assert.True(input.PickupUI.IsOpen);
            if (kind == "trade") Assert.True(input.TradeUI.IsOpen);
        }

        [TestCase("actor")] [TestCase("zone")]
        public void ReplacingTheLiveContextCancelsReaderReturnInsteadOfReopeningStaleInventory(string change)
        {
            input.ZoneRenderer = Make<ZoneRenderer>();
            Call("OpenInventory"); Assert.True(input.ZoneRenderer.Paused);
            Call("OpenPlayerStatusReader"); Assert.AreEqual("AnnouncementOpen", State);
            if (change == "actor") input.PlayerEntity = factory.CreateEntity("Player");
            else input.CurrentZone = new Zone("other-reader-zone");
            Close(); Assert.AreEqual("Normal", State); Assert.False(input.InventoryUI.IsOpen);
            Assert.False(input.ZoneRenderer.Paused, "Returning to Normal must let the current world render again.");
        }
        [Test] public void MissingOrForeignSelectedLootCannotOpenAReader()
        {
            var item = factory.CreateEntity("Dagger"); zone.AddEntity(item, 10, 10);
            input.PickupUI.Open(new List<Entity> { item }); StateAs("PickupOpen");
            zone.RemoveEntity(item); actor.GetPart<InventoryPart>().AddObject(item);
            Call("OpenPickupDetailsReader"); Assert.AreEqual("PickupOpen", State); Assert.False(input.AnnouncementUI.IsOpen);
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [TestCase(10, 10)]
        [TestCase(11, 11)]
        public void PickupInfoShowsTheSelectedLooseReagentsUseWithoutTakingOrUsingIt(int x, int y)
        {
            var cell = zone.GetCell(x, y);
            cell.Explored = cell.IsVisible = true;
            var brine = factory.CreateEntity("GlimmerBrine");
            var moss = factory.CreateEntity("FireMoss");
            Assert.True(zone.AddEntity(moss, x, y));
            Assert.True(zone.AddEntity(brine, x, y));
            input.PickupUI.Open(InventorySystem.GetTakeableItemsInCell(cell, actor));
            typeof(PickupUI).GetMethod("MoveSelection", Private).Invoke(input.PickupUI, new object[] { 1 });
            StateAs("PickupOpen");
            int tick = turns.TickCount, energy = turns.GetEnergy(actor);
            string ground = zone.TileState.ToSaveString();
            var pack = actor.GetPart<InventoryPart>();
            pack.MaxWeight = 0;

            string info = input.PickupUI.SelectedDecisionDetails();
            StringAssert.Contains(ItemTacticalUseDescription.Describe(brine), info);
            StringAssert.DoesNotContain(ItemTacticalUseDescription.Describe(moss), info);
            StringAssert.Contains("Above this inventory's hard capacity", info);
            StringAssert.DoesNotContain("You can carry this item.", info);
            Call("OpenPickupDetailsReader");
            Assert.AreEqual("AnnouncementOpen", State);
            StringAssert.Contains("eight-turn conductive ground film", Read());
            Close();

            Assert.AreEqual("PickupOpen", State);
            Assert.AreEqual(info, input.PickupUI.SelectedDecisionDetails());
            Assert.AreSame(cell, zone.GetEntityCell(brine));
            Assert.AreEqual(1, brine.GetPart<StackerPart>().StackCount);
            Assert.False(pack.Contains(brine));
            Assert.AreEqual(ground, zone.TileState.ToSaveString());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(actor));
        }

        [TestCase("hidden item")]
        [TestCase("unseen cell")]
        [TestCase("out of reach")]
        [TestCase("moved within reach")]
        [TestCase("claimed")]
        [TestCase("no longer takeable")]
        public void PickupInfoRequiresTheSameVisibleTakeableItemInTheOpenedPile(string change)
        {
            var cell = zone.GetCell(11, 11);
            cell.Explored = cell.IsVisible = true;
            var brine = factory.CreateEntity("GlimmerBrine");
            Assert.True(zone.AddEntity(brine, 11, 11));
            input.PickupUI.Open(new List<Entity> { brine });
            StateAs("PickupOpen");
            Assert.IsNotEmpty(input.PickupUI.SelectedDecisionDetails());
            switch (change)
            {
                case "hidden item": brine.GetPart<RenderPart>().Visible = false; break;
                case "unseen cell": cell.IsVisible = false; break;
                case "out of reach": Assert.True(zone.MoveEntity(actor, 8, 8)); break;
                case "moved within reach":
                    zone.GetCell(11, 10).Explored = zone.GetCell(11, 10).IsVisible = true;
                    Assert.True(zone.MoveEntity(brine, 11, 10));
                    break;
                case "claimed": brine.GetPart<PhysicsPart>().InInventory = actor; break;
                case "no longer takeable": brine.GetPart<PhysicsPart>().Takeable = false; break;
            }
            Call("OpenPickupDetailsReader");
            Assert.AreEqual("PickupOpen", State);
            Assert.False(input.AnnouncementUI.IsOpen);
        }

        [Test]
        public void RelockedContainerHidesItsSelectedLootDetails()
        {
            var chest = factory.CreateEntity("Chest");
            var box = chest.GetPart<ContainerPart>();
            var brine = factory.CreateEntity("GlimmerBrine");
            Assert.True(zone.AddEntity(chest, 10, 10));
            Assert.True(box.AddItem(brine));
            input.PickupUI.Open(box.Contents, chest);
            StateAs("PickupOpen");
            StringAssert.Contains(ItemTacticalUseDescription.Describe(brine), input.PickupUI.SelectedDecisionDetails());

            box.Locked = true;
            Call("OpenPickupDetailsReader");
            Assert.AreEqual("PickupOpen", State);
            Assert.False(input.AnnouncementUI.IsOpen);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PickupInfoDescribesCoinCollectionWithoutCreditingOrWeighingTheStack(bool fromChest)
        {
            var coins = factory.CreateEntity("GoldCoin");
            coins.GetPart<StackerPart>().StackCount = 3;
            var chest = fromChest ? factory.CreateEntity("Chest") : null;
            var cell = zone.GetCell(11, 11);
            cell.Explored = cell.IsVisible = true;
            Assert.True(zone.AddEntity(chest ?? coins, cell.X, cell.Y));
            if (fromChest) Assert.True(chest.GetPart<ContainerPart>().AddItem(coins));
            input.PickupUI.Open(new List<Entity> { coins }, chest);
            StateAs("PickupOpen");
            actor.GetPart<InventoryPart>().MaxWeight = 0;
            int drams = TradeSystem.GetDrams(actor);

            Call("OpenPickupDetailsReader");
            string text = Read();
            StringAssert.Contains("3 units", text);
            StringAssert.Contains("purse as drams", text);
            StringAssert.Contains("no pack weight", text);
            StringAssert.DoesNotContain("hard capacity", text);
            Close();
            Assert.AreEqual("PickupOpen", State);
            Assert.AreEqual(drams, TradeSystem.GetDrams(actor));
            Assert.AreEqual(3, coins.GetPart<StackerPart>().StackCount);
            Assert.AreSame(cell, zone.GetEntityCell(chest ?? coins));
            if (fromChest) CollectionAssert.Contains(chest.GetPart<ContainerPart>().Contents, coins);
            Assert.False(actor.GetPart<InventoryPart>().Contains(coins));
        }

        [Test]
        public void PickupInfoReportsTheLiveReservationOnALoadedPorterBox()
        {
            var box = factory.CreateEntity("CampBox");
            var coins = factory.CreateEntity("GoldCoin");
            coins.GetPart<StackerPart>().StackCount = 3;
            var contents = box.GetPart<ContainerPart>();
            Assert.True(contents.AddItem(coins));
            Assert.True(zone.AddEntity(box, 10, 10));
            input.PickupUI.Open(new List<Entity> { box });
            StateAs("PickupOpen");
            int drams = TradeSystem.GetDrams(actor);
            int weight = InventoryPart.GetItemWeight(box);
            Assert.AreEqual(15, weight, "The coins count as physical cargo while inside the box.");
            StringAssert.Contains("Total weight: " + weight, input.PickupUI.SelectedDecisionDetails());

            box.AddPart(new LocalPorterReservationPart { Ledger = actor, OrderID = "delivery" });
            Call("OpenPickupDetailsReader");
            string text = Read();
            StringAssert.Contains("reserved for a delivery", text);
            StringAssert.DoesNotContain("fits your carry limit", text);
            Close();
            Assert.AreEqual("PickupOpen", State);
            Assert.AreSame(zone.GetCell(10, 10), zone.GetEntityCell(box));
            Assert.True(LocalPorterReservationPart.Blocks(box));
            CollectionAssert.Contains(contents.Contents, coins);
            Assert.AreEqual(3, coins.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(drams, TradeSystem.GetDrams(actor));
            Assert.False(actor.GetPart<InventoryPart>().Contains(box));
        }

        [Test] public void SearchOwnsDestructiveAndReaderKeysUntilEscape()
        {
            var keyboardScope = new UnityEngine.InputSystem.InputTestFixture(); keyboardScope.Setup();
            try
            {
                var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); keyboard.MakeCurrent();
                var item = factory.CreateEntity("Dagger"); actor.GetPart<InventoryPart>().AddObject(item); Call("OpenInventory");
                typeof(InventoryUI).GetMethod("BeginInventorySearch", Private).Invoke(input.InventoryUI, null);
                foreach (var key in new[] { UnityEngine.InputSystem.Key.D, UnityEngine.InputSystem.Key.F1, UnityEngine.InputSystem.Key.F2 })
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update();
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(key)); UnityEngine.InputSystem.InputSystem.Update();
                    Call("HandleInventoryInput");
                }
                Assert.AreEqual("d", input.InventoryUI.SearchQuery); Assert.True(input.InventoryUI.IsSearching);
                Assert.AreEqual("InventoryOpen", State); Assert.True(actor.GetPart<InventoryPart>().Contains(item)); Assert.False(input.AnnouncementUI.IsOpen);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape)); UnityEngine.InputSystem.InputSystem.Update();
                Call("HandleInventoryInput"); Assert.AreEqual("", input.InventoryUI.SearchQuery); Assert.False(input.InventoryUI.IsSearching); Assert.True(input.InventoryUI.IsOpen);
            }
            finally { keyboardScope.TearDown(); }
        }

        [TestCase(false)] [TestCase(true)]
        public void ActualWaterTransferMenuPaysOnceOnlyWhenTheSelectedDestinationStillExists(bool stale)
        {
            var keyboardScope = new UnityEngine.InputSystem.InputTestFixture(); keyboardScope.Setup();
            try
            {
                var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); keyboard.MakeCurrent();
                var source = factory.CreateEntity("LiquidFlask"); var water = source.GetPart<LiquidVesselPart>(); water.Volume = 3; water.LiquidId = "water";
                var destination = factory.CreateEntity("Waterskin"); destination.GetPart<WaterskinPart>().Charges = 0;
                Assert.True(actor.GetPart<InventoryPart>().AddObject(source)); Assert.True(actor.GetPart<InventoryPart>().AddObject(destination));
                Call("OpenInventory"); Assert.True(input.InventoryUI.ReopenItemActionPopupFor(source));
                var popup = typeof(InventoryUI).GetField("_itemActionPopup", Private).GetValue(input.InventoryUI);
                var actions = (System.Collections.IList)popup.GetType().GetField("Actions").GetValue(popup); int index = -1;
                for (int j = 0; j < actions.Count; j++)
                    if (((string)actions[j].GetType().GetField("Command").GetValue(actions[j])).StartsWith("TransferWater|", StringComparison.Ordinal)) index = j;
                Assert.GreaterOrEqual(index, 0, "Actual carried vessels must expose transfer choice.");
                popup.GetType().GetField("CursorIndex").SetValue(popup, index);
                if (stale) actor.GetPart<InventoryPart>().RemoveObject(destination);
                int tick = turns.TickCount, energy = turns.GetEnergy(actor);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Enter)); UnityEngine.InputSystem.InputSystem.Update();
                Call("HandleInventoryInput");
                Assert.AreEqual(stale ? 3 : 0, water.Volume); Assert.AreEqual(stale ? 0 : 3, destination.GetPart<WaterskinPart>().Charges);
                Assert.AreEqual(stale ? "InventoryOpen" : "Normal", State);
                Assert.AreEqual(stale ? tick : tick + 10, turns.TickCount); Assert.False(input.InventoryUI.ConsumePendingEverydayTurn());
                if (stale) Assert.AreEqual(energy, turns.GetEnergy(actor));
                int paidTick = turns.TickCount;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update();
                Call("HandleInventoryInput"); Assert.AreEqual(paidTick, turns.TickCount);
            }
            finally { keyboardScope.TearDown(); }
        }

        [Test] public void PauseControlsReaderSurvivesTheSharedPopupCanvasClearAndReturnsToPauseSelection()
        {
            var keyboardScope = new UnityEngine.InputSystem.InputTestFixture(); keyboardScope.Setup();
            try
            {
                var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); keyboard.MakeCurrent();
                input.PauseMenuUI = Make<PauseMenuUI>();
                var fg = Make<UnityEngine.Tilemaps.Tilemap>(); var bg = Make<UnityEngine.Tilemaps.Tilemap>();
                input.AnnouncementUI.Tilemap = input.PauseMenuUI.Tilemap = fg;
                input.AnnouncementUI.BgTilemap = input.PauseMenuUI.BgTilemap = bg;
                var controller = input.PauseMenuUI.Controller; controller.Open(); controller.HoverSelect(PauseMenuController.ControlsIndex);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update();
                Call("Update"); Assert.True(input.PauseMenuUI.IsOpen);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Enter)); UnityEngine.InputSystem.InputSystem.Update();
                Call("Update"); Assert.AreEqual("AnnouncementOpen", State);
                int Count(UnityEngine.Tilemaps.Tilemap map) { int n = 0; foreach (var pos in map.cellBounds.allPositionsWithin) if (map.HasTile(pos)) n++; return n; }
                int originalFg = Count(fg), originalBg = Count(bg);
                Assert.Greater(originalFg, 0); Assert.Greater(originalBg, 0);
                input.AnnouncementUI.GoToPage(0); // A complete redraw is the expected pixel footprint.
                Assert.AreEqual(Count(fg), originalFg, "Pause must not erase any newly drawn reader glyphs.");
                Assert.AreEqual(Count(bg), originalBg, "Pause must not erase the reader backdrop.");
                Close(); Assert.AreEqual("Normal", State); Assert.True(input.PauseMenuUI.IsOpen);
                Assert.AreEqual(PauseMenuController.ControlsIndex, controller.SelectedIndex);
            }
            finally { keyboardScope.TearDown(); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TradeExamineButtonOpensItemWithoutChangingShopOrPendingPurchase(bool confirming)
        {
            var trade = input.TradeUI;
            trade.gameObject.SetActive(true);
            var trader = factory.CreateEntity("Player");
            var item = factory.CreateEntity("Dagger");
            item.GetPart<RenderPart>().DisplayName = "merchant examination target";
            Assert.True(trader.GetPart<InventoryPart>().AddObject(item));
            trade.Open(trader);
            StateAs("TradeOpen");
            if (confirming) typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            Assert.True(Array.Exists(trade.GetComponentsInChildren<UnityEngine.UI.Text>(false), label => label.text.StartsWith("Examine")));
            string boundsName = confirming ? "TradeConfirmExamineButton" : "TradeExamineButton";
            const BindingFlags privateStatic = BindingFlags.Static | BindingFlags.NonPublic;
            var bounds = (Rect)typeof(TradeUI).GetField(boundsName, privateStatic).GetValue(null);
            Assert.True((bool)typeof(TradeUI).GetMethod("RequestExamineAt", Private).Invoke(trade, new object[] { bounds.center }));

            int before = TradeSystem.GetDrams(actor);
            Call("HandleTradeInput");
            Assert.AreEqual("AnnouncementOpen", State);
            StringAssert.Contains("merchant examination target", Read());
            Close();
            Assert.AreEqual("TradeOpen", State);
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain("merchant examination target"));
            Assert.AreEqual(confirming, typeof(TradeUI).GetField("_confirmActive", Private).GetValue(trade));
            Assert.AreEqual(before, TradeSystem.GetDrams(actor));
            Assert.True(trader.GetPart<InventoryPart>().Contains(item));
        }

        [Test] public void TradeConfirmationKeepsWholeStackPricePaintedForShortAndLongNames()
        {
            input.TradeUI.gameObject.SetActive(true);
            input.TradeUI.Tilemap = Make<UnityEngine.Tilemaps.Tilemap>();
            var trader = factory.CreateEntity("Player"); var item = factory.CreateEntity("Dagger");
            item.GetPart<StackerPart>().StackCount = 3; item.GetPart<CommercePart>().Value = 17;
            Assert.True(trader.GetPart<InventoryPart>().AddObject(item));
            int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(actor), trader);
            foreach (var name in new[] { "dagger", new string('W', 100) })
            {
                item.GetPart<RenderPart>().DisplayName = name; input.TradeUI.Open(trader);
                typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(input.TradeUI, null);
                var labels = input.TradeUI.GetComponentsInChildren<UnityEngine.UI.Text>(false);
                Assert.That(System.Array.Exists(labels, label => label.text == "Buy item"), Is.True);
                Assert.That(System.Array.Exists(labels, label => label.text.Contains(price + " drams")), Is.True,
                    "A long item name must leave the whole-stack quote visible.");
                Assert.True(trader.GetPart<InventoryPart>().Contains(item)); Assert.AreEqual(3, item.GetPart<StackerPart>().StackCount);
            }
        }

        [Test]
        public void TradeUsesTheSharedItemIconsForBothInventories()
        {
            input.TradeUI.gameObject.SetActive(true);
            bool previous = InventoryIconSettings.Enabled;
            var trade = input.TradeUI;
            var trader = factory.CreateEntity("Player");
            var offered = factory.CreateEntity("Dagger");
            var carried = factory.CreateEntity("HealingTonic");
            var merchantPack = trader.GetPart<InventoryPart>();
            var playerPack = actor.GetPart<InventoryPart>();
            Assert.True(merchantPack.AddObject(offered));
            Assert.True(playerPack.AddObject(carried));
            trade.Tilemap = Make<UnityEngine.Tilemaps.Tilemap>();
            int tick = turns.TickCount;

            try
            {
                InventoryIconSettings.Enabled = true;
                var offeredIcon = InventoryItemIcons.For(offered);
                var carriedIcon = InventoryItemIcons.For(carried);
                Assert.NotNull(offeredIcon);
                Assert.NotNull(carriedIcon);
                trade.Open(trader);
                var images = trade.GetComponentsInChildren<UnityEngine.UI.Image>(false);
                Assert.That(System.Array.Exists(images, image => image.sprite == offeredIcon), Is.True);
                Assert.That(System.Array.Exists(images, image => image.sprite == carriedIcon), Is.True);

                InventoryIconSettings.Enabled = false;
                trade.RestoreAfterDecisionReader();
                images = trade.GetComponentsInChildren<UnityEngine.UI.Image>(false);
                Assert.That(System.Array.Exists(images, image => image.sprite == offeredIcon || image.sprite == carriedIcon), Is.False);
                Assert.That(System.Array.Exists(trade.GetComponentsInChildren<UnityEngine.UI.Text>(false),
                    label => label.text == "Drams"), Is.True);
                Assert.True(merchantPack.Contains(offered));
                Assert.True(playerPack.Contains(carried));
                Assert.AreEqual(tick, turns.TickCount);
            }
            finally
            {
                trade.Close();
                InventoryIconSettings.Enabled = previous;
            }
        }

    }
}

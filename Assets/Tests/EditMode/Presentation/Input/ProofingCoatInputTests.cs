using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class PourCursorInputTests : FiftyWorldFixture
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static object Get(object owner, string field) => owner.GetType().GetField(field, Flags).GetValue(owner);
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method, Flags).Invoke(owner, args);

        void WithMenu(Action<InputHandler, InventoryUI> test)
        {
            using var ui = new HotbarSaveFixture(true, false);
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Actor.GetStat("Speed").BaseValue = 100;
            Clock.RestoreSavedState(17, true, Actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            ui.BindOld(GameSessionState.Capture("pour-input", "inventory", manager, Clock, Actor));
            ui.Input.WorldMap = manager.WorldMap;
            var grid = new GameObject("Pour grid"); grid.transform.SetParent(ui.Root.transform, false); grid.AddComponent<Grid>();
            var tiles = new GameObject("Pour tiles"); tiles.transform.SetParent(grid.transform, false);
            var menu = ui.Root.AddComponent<InventoryUI>(); menu.Tilemap = tiles.AddComponent<Tilemap>();
            menu.PlayerEntity = Actor; menu.CurrentZone = Zone; menu.EntityFactory = Factory;
            ui.Input.InventoryUI = menu;
            for (int y=9; y<=11; ++y) for (int x=9; x<=11; ++x)
                Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
            test(ui.Input, menu);
        }

        static object[] Rows(InputHandler input, InventoryUI menu, Entity vessel)
        {
            if (!menu.IsOpen) Call(input, "OpenInventory");
            Assert.True(menu.ReopenItemActionPopupFor(vessel));
            return ((IList)Get(Get(menu, "_itemActionPopup"), "Actions")).Cast<object>().ToArray();
        }

        [TestCase("confirm")]
        [TestCase("cancel")]
        [TestCase("other vessel")]
        [TestCase("other visitor")]
        public void ThePackDrenchAndTheWorldMenuRequireTheSameConsent(string choice)
        {
            WithMenu((input, menu) =>
            {
                var visitor = Place("Villager");
                var water = Skin(3);
                var spare = Carry("DrawgourdShell");
                spare.GetPart<WaterskinPart>().Charges = 3;
                var rows = Rows(input, menu, water);
                int index = Array.FindIndex(rows, row => ((string)Get(row, "Command")).EndsWith("|provoke", StringComparison.Ordinal));
                Assert.GreaterOrEqual(index, 0);
                Call(menu, "ExecuteItemAction", index);
                Assert.False(menu.ConsumePendingEverydayTurn());
                var request = Call(menu, "ConsumePendingDrench");
                Assert.NotNull(request);
                Assert.Null(Call(menu, "ConsumePendingDrench"));
                Call(input, "CloseInventory");
                Call(input, "BeginDrenchConfirmation", request);
                Assert.AreSame(visitor, Get(input, "_pendingAttackTarget"));
                Assert.AreEqual(17, Clock.TickCount);
                Assert.AreEqual(3, Units(water));
                if (choice == "other vessel") Assert.True(Pack.RemoveObject(water));
                if (choice == "other visitor")
                {
                    Assert.True(Zone.RemoveEntity(visitor));
                    var replacement = Place("Villager");
                    replacement.ID = visitor.ID;
                    visitor = replacement;
                }
                Call(input, "ResolveAttackConfirmation", choice != "cancel");
                bool used = choice == "confirm";
                Assert.AreEqual(used ? 2 : 3, Units(water));
                Assert.AreEqual(3, Units(spare));
                Assert.AreEqual(used, visitor.GetEffect<WetEffect>() != null);
                Assert.AreEqual(used, FactionManager.IsHostile(Actor, visitor));
                Assert.AreEqual(used, Clock.TickCount > 17);
                Assert.Null(Get(input, "_drenchAttack"));
            });
        }

        static WorldCursorState Start(InputHandler input, InventoryUI menu, Entity vessel)
        {
            var rows = Rows(input, menu, vessel);
            var pours = rows.Where(r => ((string)Get(r, "Label")).StartsWith("pour", StringComparison.OrdinalIgnoreCase)).ToList();
            CollectionAssert.AreEqual(new[]{"Pour >>"}, pours.Select(r => (string)Get(r, "Label")));
            Call(menu, "ExecuteItemAction", Array.IndexOf(rows, pours.Single()));
            Assert.False(menu.ConsumePendingEverydayTurn());
            var request = Call(menu, "ConsumePendingPour");
            Assert.IsNotNull(request); Assert.IsNull(Call(menu, "ConsumePendingPour"));
            Call(input, "CloseInventory");
            Call(input, "BeginPourTargeting", request);
            var cursor = (WorldCursorState)Get(input, "_worldCursorState");
            Assert.True(cursor.Active);
            return cursor;
        }

        [Test] public void EveryShippedVesselAndLiquidKeepsTheSameGroundQuotes()
        {
            WithMenu((input,menu) => {
                var ids = ((Dictionary<string,LiquidDefinition>)typeof(LiquidRegistry)
                    .GetField("_byId", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Keys.ToArray();
                var kinds = Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("LiquidVessel")).Select(b => b.Name).ToArray();
                Assert.That(kinds, Does.Contain("ClayFlask")); Assert.That(ids, Does.Contain("iron-gall-ink"));
                foreach (string kind in kinds)
                {
                    var item = Carry(kind); var part = item.GetPart<LiquidVesselPart>();
                    foreach (string id in ids)
                    {
                        part.Volume = 1; part.LiquidId = id;
                        var cursor = Start(input,menu,item);
                        var request = Get(input, "_pour");
                        var actions = new InventoryActionList();
                        LiquidVesselService.AddActions(Actor, item, Zone, actions);
                        var offered = actions.Actions.Where(a=>a.Name=="PourLiquid" || a.Name=="PourOneLiquid").ToList();
                        Assert.AreEqual(18, offered.Count, kind + " " + id);
                        foreach (var row in offered)
                        {
                            var cell = row.TargetCells.Single();
                            var stored = (InventoryAction)Call(request,"QuoteAt",cell.x,cell.y,row.Name=="PourLiquid");
                            Assert.AreEqual(row.Command, stored.Command); Assert.AreEqual(row.Hint, stored.Hint);
                        }
                        Call(input,"TogglePourAmount");
                        Assert.False((bool)Get(input,"_pourAll"));
                        Assert.False(cursor.PlaceFocus.DetailLines.Any(line=>line.Contains("use all")));
                        Call(input,"ExitPourTargeting");
                    }
                }
                TestContext.WriteLine($"Checked {kinds.Length} vessel types x {ids.Length} liquid types");
            });
        }

        [TestCase(false)] [TestCase(true)]
        public void GroundUnderfootAndDrenchYourselfStaySeparate(bool skin)
        {
            WithMenu((input,menu) => {
                var flask = skin ? Skin(3) : Flask(3);
                var rows = Rows(input,menu,flask);
                Assert.AreEqual(1, rows.Count(r => ((string)Get(r,"Command")).StartsWith("DrenchCreature|")
                    && ((string)Get(r,"Label")).Contains("yourself")));
                var cursor = Start(input, menu, flask);
                string Focus() => string.Join(" ", SidebarTextFormatter.FormatFocus(cursor.PlaceFocus, 36, 9));
                StringAssert.Contains("underfoot", Focus());
                Call(input,"MoveThrowCursor",1,-1); Call(input,"RefreshPourPreview");
                StringAssert.Contains("northeast", Focus()); StringAssert.Contains("1 of 3", Focus());
                Call(input,"TogglePourAmount"); StringAssert.Contains("All 3", Focus());
                Call(input,"CancelPourTargeting"); Assert.IsNull(cursor.PlaceFocus);
                Assert.AreEqual(3, Units(flask)); Assert.AreEqual(17, Clock.TickCount);
            });
        }

        [TestCase(0,-1)] [TestCase(1,-1)] [TestCase(1,0)] [TestCase(1,1)]
        [TestCase(0,1)] [TestCase(-1,1)] [TestCase(-1,0)] [TestCase(-1,-1)] [TestCase(0,0)]
        public void OneTileOneAction(int dx, int dy)
        {
            WithMenu((input, menu) => {
                var item = Flask(4); var pool = Pool(3, "water", 10+dx, 10+dy);
                var cursor = Start(input, menu, item);
                Call(input, "MoveThrowCursor", dx, dy);
                Call(input, "MoveThrowCursor", 3, 0);
                Assert.AreEqual((10+dx,10+dy),(cursor.X,cursor.Y));
                Assert.AreEqual(17, Clock.TickCount);
                Call(input, "ConfirmPourTarget");
                Assert.False(cursor.Active); Assert.AreEqual(3, Units(item));
                Assert.AreEqual(4, pool.GetPart<LiquidPoolPart>().Volume);
                int paid = Clock.TickCount; Assert.Greater(paid,17);
                Call(input, "ConfirmPourTarget");
                Assert.AreEqual(paid, Clock.TickCount); Assert.AreEqual(3, Units(item));
            });
        }

        [TestCase("LiquidFlask","water")] [TestCase("WritingInkVial","iron-gall-ink")]
        [TestCase("TonicFlask","bog-mire")] [TestCase("ClayFlask","oil")] [TestCase("GreybladderCup","water")]
        [TestCase("Waterskin", "water")] [TestCase("DrawgourdShell", "water")]
        public void SameSelectorAcrossVessels(string kind, string liquid)
        {
            WithMenu((input, menu) => {
                var item = Carry(kind);
                if (item.GetPart<WaterskinPart>() is { } skin) skin.Charges = skin.Capacity;
                else
                {
                    var part = item.GetPart<LiquidVesselPart>();
                    part.LiquidId = liquid;
                    part.Volume = Math.Min(3, part.Capacity);
                }
                int before = Units(item);
                var pool = Pool(1, liquid, 9, 11);
                var cursor = Start(input, menu, item);
                Call(input, "MoveThrowCursor", -1, 1);
                Call(input, "TogglePourAmount"); Call(input, "ConfirmPourTarget");
                Assert.False(cursor.Active); Assert.AreEqual(0, Units(item));
                Assert.AreEqual(before+1, pool.GetPart<LiquidPoolPart>().Volume);
                Assert.False(Rows(input,menu,item).Any(row => (string)Get(row,"Command") == "pour_target"));
            });
        }

        [TestCase("cancel")] [TestCase("changed")] [TestCase("unseen")] [TestCase("mixed")]
        public void NoSpendOnAbandonedOrInvalidTile(string condition)
        {
            WithMenu((input, menu) => {
                var item = Flask(4); var pool = Pool(2, condition=="mixed" ? "oil" : "water");
                var cursor = Start(input, menu, item);
                Call(input, "MoveThrowCursor", 1, 0);
                if (condition == "changed") item.GetPart<LiquidVesselPart>().Volume = 3;
                if (condition == "unseen") Zone.GetCell(11,10).IsVisible = false;
                if (condition != "cancel") Call(input, "ConfirmPourTarget");
                if (condition == "unseen" || condition == "mixed")
                { Assert.True(cursor.Active); Assert.False(cursor.PlaceValid); }
                if (condition == "unseen")
                {
                    Assert.IsNull(cursor.PlaceFocus.Cell);
                    Assert.IsNull(cursor.PlaceFocus.PrimaryEntity);
                    StringAssert.Contains("Choose a visible tile.", string.Join(" ", cursor.PlaceFocus.DetailLines));
                }
                if (cursor.Active) Call(input, "CancelPourTargeting");
                Assert.False(cursor.Active);
                if (condition == "cancel") Assert.AreSame(item, Get(Get(menu, "_itemActionPopup"),"Item"));
                Assert.AreEqual(17, Clock.TickCount); Assert.AreEqual(condition=="changed" ? 3 : 4, Units(item));
                Assert.AreEqual(2, pool.GetPart<LiquidPoolPart>().Volume);
            });
        }
    }

    public sealed class ProofingCoatInputTests : FiftyWorldFixture
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static object Get(object owner, string field) => owner.GetType().GetField(field, Flags).GetValue(owner);
        static object Call(object owner, string method, params object[] args) => owner.GetType().GetMethod(method, Flags).Invoke(owner, args);

        [TestCase("valid")] [TestCase("stale-garment")]
        [TestCase("empty-flask")] [TestCase("disabled")]
        public void CrowdedCoatPopupPaintsAndDispatchesTheExactLateGarment(string condition)
        {
            EnhancementFactory.ForceReinitialize(); ProofingRegistry.ResetForTests(); Pack.MaxWeight = 10000;
            var input = new InputTestFixture(); input.Setup();
            try
            {
                var keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                using (var ui = new HotbarSaveFixture(true, false))
                {
                    var manager = OverworldZoneManager.CreateDetached(Factory, 64, true); manager.SetActiveZone(Zone);
                    Actor.GetStat("Speed").BaseValue = 100;
                    Clock.RestoreSavedState(17, true, Actor, new List<TurnManager.SavedTurnEntry>
                        { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
                    ui.BindOld(GameSessionState.Capture("coat-input", "inventory", manager, Clock, Actor));
                    ui.Input.WorldMap = manager.WorldMap;
                    var grid = new GameObject("Coat menu grid"); grid.transform.SetParent(ui.Root.transform, false); grid.AddComponent<Grid>();
                    var tiles = new GameObject("Coat menu tiles"); tiles.transform.SetParent(grid.transform, false);
                    var inventory = ui.Root.AddComponent<InventoryUI>(); inventory.Tilemap = tiles.AddComponent<Tilemap>();
                    inventory.PlayerEntity = Actor; inventory.CurrentZone = Zone; inventory.EntityFactory = Factory;
                    ui.Input.InventoryUI = inventory;
                    var flask = Flask(3, "cold-proofing"); var garments = new List<Entity>();
                    for (int n = 0; n < 30; n++)
                    {
                        var g = Factory.CreateEntity("LeatherArmor"); g.RemovePart(g.GetPart<StackerPart>());
                        g.GetPart<RenderPart>().DisplayName = "garment " + n.ToString("D2");
                        Assert.True(Pack.AddObject(g)); garments.Add(g);
                    }
                    var late = garments.Last();
                    if (condition == "disabled")
                    { Assert.True(ItemEnhancing.Apply(late, "EnhancementLacquered")); Assert.True(ItemEnhancing.Apply(late, "EnhancementProofed")); }
                    Call(ui.Input, "OpenInventory"); Assert.True(inventory.ReopenItemActionPopupFor(flask));
                    var popup = Get(inventory, "_itemActionPopup"); var actions = (IList)Get(popup, "Actions");
                    var commands = actions.Cast<object>().Select(row => (string)Get(row, "Command")).ToArray();
                    Assert.AreEqual("examine_material", commands[0]);
                    Assert.AreEqual(1, commands.Count(command => command == "examine_material" || command == "Examine"));
                    Assert.Greater(Array.IndexOf(commands, "pour_target"), 30);
                    Assert.AreEqual(1, commands.Count(command => command == "pour_target"));
                    Assert.False(commands.Any(command => command.StartsWith("PourLiquidVessel|") || command.StartsWith("PourOneLiquidVessel|")));
                    for (int n = 1; n <= 30; n++) StringAssert.StartsWith("coat garment", (string)Get(actions[n], "Label"));
                    int index = -1;
                    for (int n = 0; n < actions.Count; n++)
                        if (((string)Get(actions[n], "Label")).StartsWith("coat garment 29", StringComparison.Ordinal)) index = n;
                    Assert.Greater(index, 25, "The real late coat must exist beyond alphabet shortcuts.");
                    Action<Key> press = key =>
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); InputSystem.Update();
                        Call(ui.Input, "HandleInventoryInput");
                    };
                    for (int n = 0; n < index; n++) press(Key.DownArrow);
                    Assert.AreEqual(index, Get(popup, "CursorIndex"));
                    Assert.True(inventory.GetComponentsInChildren<SkillScreenText>(true)
                        .Any(t => t.enabled && t.gameObject.activeSelf && t.Content.Contains("coat garment 29")), "The inactive test root must generate the selected command label for rendering.");
                    var hits = ((IEnumerable)Get(inventory, "_ledgerHits")).Cast<object>()
                        .Where(h => Get(h, "Kind").ToString() == "PopupRow").ToArray();
                    Assert.True(hits.Any(h => (int)Get(h, "Index") == index));
                    foreach (var hit in new[] { hits.First(), hits.Last() })
                    {
                        var point = ((Rect)Get(hit, "Bounds")).center;
                        int hitIndex = (int)Call(inventory, "LedgerHitAt", point);
                        var actual = ((IList)Get(inventory, "_ledgerHits"))[hitIndex];
                        Assert.AreEqual(Get(hit, "Index"), Get(actual, "Index"), "Painted row and pointer use the same absolute choice.");
                    }
                    Assert.AreEqual(17, Clock.TickCount, "Browsing is free.");
                    if (condition == "stale-garment") Assert.True(Pack.RemoveObject(late));
                    if (condition == "empty-flask") flask.GetPart<LiquidVesselPart>().Volume = 0;
                    press(Key.Enter);
                    bool success = condition == "valid";
                    Assert.AreEqual(success ? 27 : 17, Clock.TickCount);
                    Assert.AreEqual(condition == "empty-flask" ? 0 : success ? 2 : 3, flask.GetPart<LiquidVesselPart>().Volume);
                    Assert.AreEqual(success, late.Parts.OfType<EnhancementSteeped>().Any());
                    Assert.True(garments.Take(29).All(g => !g.Parts.OfType<EnhancementSteeped>().Any()));
                    if (!success) { Assert.True(inventory.IsOpen); Assert.AreSame(popup, Get(inventory, "_itemActionPopup")); }
                    inventory.Close();
                }
            }
            finally { input.TearDown(); }
        }
    }
}

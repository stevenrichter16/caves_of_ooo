using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The tool rows of the interact (C) menu through the real input handler (Docs/WORLD-TOOL-ROWS.md): the menu opened on a cell offers the carried tool's row, choosing it runs the tool and pays exactly one action only when it
    /// commits, and the details reader (F1) rebuilds the menu with the same rows, so reading about a row never drops the tool rows from the menu it returns to.
    /// </summary>
    public sealed class WorldToolRowsInputTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        sealed class Scene : IDisposable
        {
            readonly EntityFactory oldHarvest = HarvestablePart.Factory;   // a static the fixture does not snapshot: put it back so later tests do not inherit this scene's factory
            static readonly FieldInfo LiquidMap = typeof(LiquidRegistry).GetField("_byId", BindingFlags.Static | BindingFlags.NonPublic);
            static readonly FieldInfo LiquidInitialized = typeof(LiquidRegistry).GetField("_initialized", BindingFlags.Static | BindingFlags.NonPublic);
            readonly Dictionary<string, LiquidDefinition> oldLiquids;
            readonly bool oldLiquidInitialized;
            readonly List<TileReactionSystem.TileReaction> oldReactions;
            readonly bool oldReactionsInitialized;
            public HotbarSaveFixture Ui; public HaulingContentScope Content; public OverworldZoneManager Manager; public Zone Zone; public Entity Player, Strip, Grass; public Cell Cell; public TurnManager Turns; public WorldActionMenuUI Menu;
            public Scene(bool loadLiquids = false, bool? loadIceRules = null)
            {
                Ui = new HotbarSaveFixture(true, false); Content = new HaulingContentScope(); Content.Seed(64);
                Manager = OverworldZoneManager.CreateDetached(Content.Factory, 64, true); Zone = new Zone("Overworld.11.10.0"); Manager.SetActiveZone(Zone);
                Player = Content.Factory.CreateEntity("Player"); Assert.True(Zone.AddEntity(Player, 4, 4));
                Grass = Content.Factory.CreateEntity("Grass"); Assert.True(Zone.AddEntity(Grass, 5, 4)); Cell = Zone.GetCell(5, 4); Cell.IsVisible = Cell.Explored = true;
                Strip = Content.Factory.CreateEntity("HushStrip"); Assert.True(Player.GetPart<InventoryPart>().AddObject(Strip)); HarvestablePart.Factory = Content.Factory;
                Turns = new TurnManager();
                Turns.RestoreSavedState(17, true, Player, new List<TurnManager.SavedTurnEntry> { new TurnManager.SavedTurnEntry { Entity = Player, Energy = TurnManager.ActionThreshold } });
                Ui.BindOld(GameSessionState.Capture("tool-rows-input", "actual-menu", Manager, Turns, Player)); SettlementRuntime.ActiveZone = Zone;
                Menu = Ui.Root.AddComponent<WorldActionMenuUI>(); Ui.Input.WorldActionMenuUI = Menu;
                var returnState = typeof(InputHandler).GetField("_worldActionMenuReturnState", Private); returnState.SetValue(Ui.Input, Enum.Parse(returnState.FieldType, "Normal"));
                if (loadLiquids)
                {
                    oldLiquids = new Dictionary<string, LiquidDefinition>((Dictionary<string, LiquidDefinition>)LiquidMap.GetValue(null));
                    oldLiquidInitialized = LiquidRegistry.IsInitialized;
                    LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
                    MaterialReactionResolver.Factory = Content.Factory;
                }
                if (loadIceRules.HasValue)
                {
                    oldReactions = new List<TileReactionSystem.TileReaction>(Reactions);
                    oldReactionsInitialized = TileReactionSystem.IsInitialized;
                    TileReactionSystem.ResetForTests();
                    if (loadIceRules.Value) TileReactionSystem.Initialize(Resources.Load<TextAsset>("Content/Data/TileReactions/Reactions").text);
                }
            }
            static List<TileReactionSystem.TileReaction> Reactions => (List<TileReactionSystem.TileReaction>)typeof(TileReactionSystem)
                .GetField("_reactions", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            public void Open(Entity target = null) => typeof(InputHandler).GetMethod("OpenWorldActionMenuFor", Private).Invoke(Ui.Input, new object[] { target ?? Grass, Cell, false });
            public List<InventoryAction> Actions => (List<InventoryAction>)typeof(WorldActionMenuUI).GetField("_actions", Private).GetValue(Menu);
            public void Choose(InventoryAction action) => typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", Private).Invoke(Ui.Input, new object[] { action, Menu.SelectedTarget, Menu.SelectedCell, Menu.SelectedCellIsPile });
            public void Dispose()
            {
                Content?.Dispose(); Ui?.Dispose(); HarvestablePart.Factory = oldHarvest;
                if (oldReactions != null)
                {
                    TileReactionSystem.ResetForTests();
                    Reactions.AddRange(oldReactions);
                    typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                        .SetValue(null, oldReactionsInitialized);
                }
                if (oldLiquids == null) return;
                var liquids = (Dictionary<string, LiquidDefinition>)LiquidMap.GetValue(null);
                liquids.Clear();
                foreach (var pair in oldLiquids) liquids.Add(pair.Key, pair.Value);
                LiquidInitialized.SetValue(null, oldLiquidInitialized);
            }
        }

        static Entity PutOverRow(Scene s, string name)
        {
            var owner = s.Content.Factory.CreateEntity(name);
            Assert.True(s.Zone.AddEntity(owner, 5, 4));
            return owner;
        }

        static void OpenRow(Scene s) => typeof(InputHandler).GetMethod("OpenWorldActionMenu", Private)
            .Invoke(s.Ui.Input, new object[] { 5, 4 });

        [TestCase("MendleafPlant")] [TestCase("CompostCache")] [TestCase("HollowStump")]
        [TestCase("Beehive")] [TestCase("BerryBush")] [TestCase("MushroomRing")] [TestCase("Saltbriar")]
        [TestCase("GroveRedGrowth")] [TestCase("FrostLichenPatch")] [TestCase("StoneburrPatch")]
        [TestCase("CinderholdFireMossPatch")]
        public void OneVisibleFindOverCompostOpensDirectlyAndKeepsTheRow(string name)
        {
            using var s = new Scene();
            var source = PutOverRow(s, name);
            var row = PutOverRow(s, "CompostRow");
            var start = s.Turns.TickCount;
            Assert.True(WorldInteractionSystem.IsPileCell(s.Cell, s.Player));
            OpenRow(s);
            Assert.False(s.Menu.SelectedCellIsPile);
            Assert.AreSame(source, s.Menu.SelectedTarget);
            Assert.AreEqual(1, s.Actions.Count(a => a.Command == "Harvest"));
            s.Choose(s.Actions.Single(a => a.Command == WorldInteractionSystem.PickCellCommand));
            Assert.That(s.Actions.Select(a => a.Display), Does.Contain("compost row").And.Contain("grass"));
            Assert.AreSame(s.Cell, s.Zone.GetEntityCell(row));
            Assert.False(source.GetPart<HarvestablePart>().Harvested);
            Assert.AreEqual(start, s.Turns.TickCount);
        }

        [TestCase("item")] [TestCase("creature")] [TestCase("two sources")] [TestCase("storage")]
        [TestCase("solid")] [TestCase("portable")] [TestCase("spent")] [TestCase("another prop")]
        public void ARealChoiceOverCompostStillOpensThePile(string other)
        {
            using var s = new Scene();
            var row = PutOverRow(s, other == "another prop" ? "SurveyStake" : "CompostRow");
            var source = PutOverRow(s, "MendleafPlant");
            switch (other)
            {
                case "item": PutOverRow(s, "IronSpikeComponent"); break;
                case "creature": PutOverRow(s, "SariSnake"); break;
                case "two sources": PutOverRow(s, "CompostCache"); break;
                case "storage": row.AddPart(new ContainerPart()); break;
                case "solid": row.GetPart<PhysicsPart>().Solid = true; break;
                case "portable": row.GetPart<PhysicsPart>().Takeable = true; break;
                case "spent": source.GetPart<HarvestablePart>().Harvested = true; break;
            }
            OpenRow(s);
            Assert.True(s.Menu.SelectedCellIsPile);
            Assert.False(s.Actions.Any(a => a.Command == "Harvest"));
        }

        [TestCase(false)] [TestCase(true)]
        public void AnUndisclosedFindCannotReplaceOrAdvertiseItselfOverTheRow(bool otherPlant)
        {
            using var s = new Scene();
            var row = PutOverRow(s, "CompostRow");
            var expected = otherPlant ? PutOverRow(s, "MendleafPlant") : row;
            PutOverRow(s, "CompostCache").GetPart<RenderPart>().Visible = false;
            OpenRow(s);
            Assert.AreSame(expected, s.Menu.SelectedTarget);
            Assert.False(s.Menu.SelectedCellIsPile);
            Assert.AreEqual(otherPlant, s.Actions.Any(a => a.Command == "Harvest"));
            s.Choose(s.Actions.Single(a => a.Command == WorldInteractionSystem.PickCellCommand));
            Assert.False(s.Actions.Any(a => a.Display.Contains("compost find")));
        }

        [Test]
        public void AnUnrevealedGlowmawCannotBeNamedOrSelectedThroughThePicker()
        {
            using var s = new Scene();
            var flower = PutOverRow(s, "MendleafPlant");
            var lurking = PutOverRow(s, "Glowmaw");
            var render = lurking.GetPart<RenderPart>();
            Assert.False(render.Visible);
            Assert.AreSame(flower, WorldInteractionSystem.ResolveTarget(s.Cell, s.Player));
            Assert.False(WorldInteractionSystem.IsPileCell(s.Cell, s.Player));
            Assert.Null(WorldInteractionSystem.FindInCell(s.Cell, lurking.ID));
            Assert.That(WorldInteractionSystem.DescribeCell(s.Cell, s.Zone), Does.Not.Contain(lurking.GetDisplayName()));
            Assert.False(WorldInteractionSystem.BuildTargetPickerActions(s.Cell, s.Player)
                .Any(a => a.Command == WorldInteractionSystem.PickTargetCommandPrefix + lurking.ID));
            render.Visible = true;
            Assert.True(WorldInteractionSystem.IsPileCell(s.Cell, s.Player));
            Assert.AreSame(lurking, WorldInteractionSystem.FindInCell(s.Cell, lurking.ID));
            Assert.That(WorldInteractionSystem.DescribeCell(s.Cell, s.Zone), Does.Contain(lurking.GetDisplayName()));
        }

        [TestCase(0)] [TestCase(100)]
        public void SearchingOnceLeavesTheRowAndCannotRepeatAfterContinue(int chance)
        {
            using var s = new Scene();
            var row = PutOverRow(s, "CompostRow");
            var site = PutOverRow(s, "CompostCache");
            site.GetPart<HarvestablePart>().YieldChance = chance;
            int before = TradeSystem.GetDrams(s.Player);
            OpenRow(s);
            var search = s.Actions.Single(a => a.Command == "Harvest");
            Assert.That(search.Display, Is.EqualTo("search the pockets"));
            Assert.That(search.Hint, Does.Not.Contain("gold").And.Not.Contain("%"));
            if (chance == 0) Assert.That(search.Hint, Does.Contain("may find nothing"));
            s.Choose(search);
            int after = TradeSystem.GetDrams(s.Player);
            Assert.AreEqual(chance == 0, before == after);
            Assert.IsNull(s.Zone.GetEntityCell(site));
            Assert.AreSame(s.Cell, s.Zone.GetEntityCell(row));
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("compost", "searched", s.Manager, s.Turns, s.Player));
            Assert.AreEqual(after, TradeSystem.GetDrams(loaded.Player));
            var cell = loaded.ZoneManager.ActiveZone.GetCell(5, 4);
            Assert.IsNull(WorldInteractionSystem.FindInCell(cell, site.ID));
            Assert.AreEqual(row.ID, WorldInteractionSystem.ResolveTarget(cell, loaded.Player).ID);
        }

        static Entity PutStair(Scene s, string blueprint, bool underfoot)
        {
            var stair = s.Content.Factory.CreateEntity(blueprint);
            Assert.True(s.Zone.AddEntity(stair, s.Cell.X, s.Cell.Y));
            if (underfoot)
            {
                s.Zone.RemoveEntity(s.Player);
                Assert.True(s.Zone.AddEntity(s.Player, s.Cell.X, s.Cell.Y));
            }
            return stair;
        }

        [TestCase("StairsUp", "ascend stairs")]
        [TestCase("StairsDown", "descend stairs")]
        public void LocalStairNeedsFootingAndSurvivesThePileMenu(string blueprint, string label)
        {
            using var s = new Scene();
            var stair = PutStair(s, blueprint, false);
            int tick = s.Turns.TickCount;
            s.Open(stair);
            var guidance = s.Actions.Single(a => a.Display.StartsWith("Step onto"));
            Assert.True(guidance.IsDisabled);
            StringAssert.Contains(label.Split(' ')[0], guidance.Display);
            StringAssert.Contains("underfoot", guidance.DisabledReason);
            s.Choose(guidance);
            Assert.AreSame(s.Zone.GetCell(4, 4), s.Zone.GetEntityCell(s.Player));
            s.Zone.RemoveEntity(s.Player);
            Assert.True(s.Zone.AddEntity(s.Player, 5, 4));
            s.Open(stair);
            var ready = s.Actions.Single(a => a.Display == label);
            Assert.False(ready.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, ready.Time);
            Assert.AreSame(ready, s.Actions[0]);
            foreach (string item in new[] { "Torch", "FrogOil" })
                Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity(item), 5, 4));
            var pile = WorldInteractionSystem.BuildPileSummaryActions(s.Cell, s.Player);
            Assert.AreEqual(1, pile.Count(a => a.Display == label && !a.IsDisabled));
            Assert.True(pile.Any(a => a.Command == WorldInteractionSystem.ViewPileCommand));
            Assert.AreEqual(tick, s.Turns.TickCount);
        }

        [TestCase("hidden")] [TestCase("fog")] [TestCase("replacement")]
        [TestCase("move")] [TestCase("direction")] [TestCase("passage")]
        public void LocalStairCannotRetargetWalkOrOpenTheMap(string change)
        {
            using var s = new Scene();
            var stair = PutStair(s, "StairsDown", true);
            int tick = s.Turns.TickCount;
            s.Open(stair);
            var row = s.Actions.Single(a => a.Display == "descend stairs");
            switch (change)
            {
                case "hidden": stair.GetPart<RenderPart>().Visible = false; break;
                case "fog": s.Cell.IsVisible = false; break;
                case "replacement":
                    s.Zone.RemoveEntity(stair);
                    PutStair(s, "StairsDown", false);
                    break;
                case "move":
                    s.Zone.RemoveEntity(s.Player);
                    Assert.True(s.Zone.AddEntity(s.Player, 4, 4));
                    break;
                case "direction":
                    stair.RemovePart(stair.GetPart<StairsDownPart>());
                    Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity("StairsDown"), 8, 4));
                    break;
                case "passage": stair.AddPart(new WaterPassagePart()); break;
            }
            var before = s.Zone.GetEntityCell(s.Player);
            s.Choose(row);
            Assert.AreSame(before, s.Zone.GetEntityCell(s.Player));
            Assert.AreSame(s.Zone, s.Ui.Input.CurrentZone);
            Assert.IsNull(typeof(InputHandler).GetField("_stairPath", Private).GetValue(s.Ui.Input));
            Assert.AreEqual(tick, s.Turns.TickCount);
            Assert.False(WorldInteractionSystem.GatherCellActions(stair, s.Cell, s.Player)
                .Any(a => a.Display == "descend stairs" && !a.IsDisabled));
        }

        [Test]
        public void ATravelKeyDuringAStunResumesOneBlockedTurnInPlace()
        {
            using var s = new Scene();
            var stun = new StunnedEffect(4);
            Assert.True(s.Player.ApplyEffect(stun, null, s.Zone));
            s.Turns.EndTurn(s.Player, s.Zone);
            s.Turns.ProcessUntilPlayerTurn();
            int remaining = stun.Duration, tick = s.Turns.TickCount;
            Assert.Greater(remaining, 1);
            Assert.True(s.Turns.WaitingForInput);

            string oldRoot = SaveGameService.SaveRootOverride;
            string temp = System.IO.Path.Combine(Application.temporaryCachePath, "stunned-travel-" + Guid.NewGuid().ToString("N"));
            try
            {
                SaveGameService.SaveRootOverride = temp;
                typeof(InputHandler).GetMethod("TryUseStairs", Private).Invoke(s.Ui.Input, new object[] { false });
                Assert.AreSame(s.Zone, s.Ui.Input.CurrentZone);
                Assert.AreEqual(remaining - 1, stun.Duration);
                Assert.AreEqual(tick + 10, s.Turns.TickCount);
                Assert.True(s.Turns.WaitingForInput);
            }
            finally
            {
                SaveGameService.SaveRootOverride = oldRoot;
                if (System.IO.Directory.Exists(temp)) System.IO.Directory.Delete(temp, true);
            }
        }

        [TestCase("map", false)]
        [TestCase("map", true)]
        [TestCase("stairs", false)]
        [TestCase("menu", true)]
        [TestCase("edge", false)]
        [TestCase("edge", true)]
        public void LeavingAnAreaCannotBypassALiveHold(string route, bool roots)
        {
            using var s = new Scene();
            var input = s.Ui.Input;
            input.WorldMap = s.Manager.WorldMap;
            bool down = route == "menu" || route == "stairs";
            Entity stair = down ? PutStair(s, "StairsDown", true) : null;
            if (down)
            {
                var below = new Zone(WorldMap.GetZoneBelow(s.Zone.ZoneID));
                Assert.True(below.AddEntity(s.Content.Factory.CreateEntity("StairsUp"), 12, 12));
                s.Manager.ReplaceLoadedState(new Dictionary<string, Zone> { [s.Zone.ZoneID] = s.Zone, [below.ZoneID] = below },
                    s.Zone.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            }
            if (route == "edge") Assert.IsTrue(s.Zone.MoveEntity(s.Player, 0, 4));
            var origin = s.Zone.GetEntityCell(s.Player);
            var grip = default(GrappledEffect);
            if (roots) Assert.True(s.Player.ApplyEffect(new RootedEffect(), null, s.Zone));
            else
            {
                var holder = s.Content.Factory.CreateEntity("Creature");
                Assert.True(s.Zone.AddEntity(holder, origin.X, origin.Y + 1));
                grip = new GrappledEffect(holder, 0);
                Assert.True(s.Player.ApplyEffect(grip, holder, s.Zone));
            }
            var holds = s.Player.GetPart<StatusEffectsPart>();
            Assert.True(holds.CanActWhileHeld());

            string oldRoot = SaveGameService.SaveRootOverride;
            string temp = System.IO.Path.Combine(Application.temporaryCachePath, "held-travel-" + Guid.NewGuid().ToString("N"));
            try
            {
                SaveGameService.SaveRootOverride = temp;
                int tick = s.Turns.TickCount;
                if (route == "menu")
                {
                    s.Open(stair);
                    s.Choose(s.Actions.Single(a => a.Display == "descend stairs"));
                }
                else if (route == "edge")
                    typeof(InputHandler).GetMethod("ExecuteMovementStep", Private).Invoke(input, new object[] { -1, 0 });
                else
                    typeof(InputHandler).GetMethod("TryUseStairs", Private).Invoke(input, new object[] { down });

                Assert.AreSame(s.Zone, input.CurrentZone);
                Assert.AreSame(origin, s.Zone.GetEntityCell(s.Player));
                Assert.AreEqual(tick, s.Turns.TickCount);
                Assert.True(holds.CanActWhileHeld());
                if (grip != null) Assert.AreEqual(-1, grip.LastAttemptTick);
                StringAssert.Contains(roots ? "Rooted" : "grip", MessageLog.GetLast());

                // A physically separated holder no longer counts, even before
                // the next turn has swept the broken contact out of the list.
                if (route == "map" && grip != null)
                {
                    Assert.True(s.Zone.MoveEntity(grip.FindGrappler(s.Player), 9, 9));
                    Assert.False(holds.CanActWhileHeld());
                    typeof(InputHandler).GetMethod("TryUseStairs", Private).Invoke(input, new object[] { false });
                    Assert.AreEqual(WorldMap.WorldMapZoneID, input.CurrentZone.ZoneID);
                    Assert.Greater(s.Turns.TickCount, tick);
                }
            }
            finally
            {
                SaveGameService.SaveRootOverride = oldRoot;
                if (System.IO.Directory.Exists(temp)) System.IO.Directory.Delete(temp, true);
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void LocalStairHonorsTheReturnMarkerAndTravelCost(bool paired)
        {
            using var s = new Scene();
            var stair = PutStair(s, "StairsDown", true);
            var below = new Zone(WorldMap.GetZoneBelow(s.Zone.ZoneID));
            if (paired) Assert.True(below.AddEntity(s.Content.Factory.CreateEntity("StairsUp"), 12, 12));
            s.Manager.ReplaceLoadedState(new Dictionary<string, Zone> { [s.Zone.ZoneID] = s.Zone, [below.ZoneID] = below },
                s.Zone.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            int tick = s.Turns.TickCount;
            s.Open(stair);
            string oldRoot = SaveGameService.SaveRootOverride;
            string temp = System.IO.Path.Combine(Application.temporaryCachePath, "stair-" + Guid.NewGuid().ToString("N"));
            try
            {
                SaveGameService.SaveRootOverride = temp;
                s.Choose(s.Actions.Single(a => a.Display == "descend stairs"));
                Assert.AreSame(paired ? below : s.Zone, s.Ui.Input.CurrentZone);
                Assert.AreSame(paired ? below.GetCell(12, 12) : s.Cell, s.Ui.Input.CurrentZone.GetEntityCell(s.Player));
                Assert.AreEqual(tick + (paired ? 10 : 0), s.Turns.TickCount);
            }
            finally
            {
                SaveGameService.SaveRootOverride = oldRoot;
                if (System.IO.Directory.Exists(temp)) System.IO.Directory.Delete(temp, true);
            }
        }

        [Test] public void ChoosingAToolRowOnTheRealMenuRunsTheToolAndPaysExactlyOneAction()
        {
            using (var s = new Scene())
            {
                s.Open(); Assert.True(s.Menu.IsOpen); var row = s.Actions.SingleOrDefault(a => a.Name == "LayDevice"); Assert.NotNull(row, string.Join(" / ", s.Actions.Select(a => a.Display)));
                Assert.AreSame(s.Strip, row.Via); Assert.AreEqual(ActionTime.OneAction, row.Time); int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
                Assert.AreNotEqual("LayDevice", s.Actions[0].Name, "the first row of the menu is never a tool, so C, direction, Enter still examines");
                s.Choose(row);
                Assert.NotNull(s.Zone.GetCell(5, 4).Objects.FirstOrDefault(e => e.BlueprintName == "HushStripLaid"), "the strip lies on the cell the menu was opened for");
                Assert.Greater(s.Turns.TickCount, tick); Assert.AreEqual(energy - TurnManager.ActionThreshold + (s.Turns.TickCount - tick) * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player), "one action was paid");
            }
        }

        [Test] public void ARefusedToolRowPaysNothingAndKeepsTheItem_Counter()
        {
            using (var s = new Scene())
            {
                s.Open(); var row = s.Actions.Single(a => a.Name == "LayDevice"); var blocker = s.Content.Factory.CreateEntity("MarlbackScrabbler"); Assert.True(s.Zone.AddEntity(blocker, 5, 4));   // the cell fills after the menu was drawn
                int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
                s.Choose(row);
                Assert.IsNull(s.Zone.GetCell(5, 4).Objects.FirstOrDefault(e => e.BlueprintName == "HushStripLaid"), "refused: nothing was laid"); Assert.True(s.Player.GetPart<InventoryPart>().Objects.Contains(s.Strip), "the strip is kept");
                Assert.AreEqual(tick, s.Turns.TickCount); Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player), "a refused action costs nothing");
            }
        }

        [Test] public void TheDetailsReaderRebuildsTheMenuWithTheToolRows_SoReadingNeverDropsThem()
        {
            using (var s = new Scene())
            {
                s.Open(); var chosen = s.Actions.Single(a => a.Name == "LayDevice"); s.Menu.RestoreHighlight(chosen); Assert.AreSame(s.Strip, s.Menu.HighlightedAction.Via, "fixture: the tool row is the highlighted one");
                // The very code that opens the details reader builds the context from the open menu's highlighted row.
                var context = typeof(InputHandler).GetMethod("BuildReaderContext", Private).Invoke(s.Ui.Input, new object[] { s.Menu, s.Menu.HighlightedAction }); var contextType = context.GetType();
                Assert.AreSame(s.Strip, ((InventoryAction)contextType.GetField("Identity").GetValue(context)).Via, "the remembered row identity includes the tool that runs it");
                var rows = (List<InventoryAction>)typeof(InputHandler).GetMethod("GatherActionReaderRows", Private).Invoke(s.Ui.Input, new object[] { context });
                Assert.AreEqual(1, rows.Count(a => a.Name == "LayDevice" && a.Command == chosen.Command && ReferenceEquals(a.Via, s.Strip)), "the reader's rows are the menu's rows: " + string.Join(" / ", rows.Select(a => a.Display)));
                typeof(InputHandler).GetMethod("RestoreWorldActionReader", Private).Invoke(s.Ui.Input, new object[] { context });
                Assert.True(s.Menu.IsOpen, "the menu is back"); Assert.True(s.Actions.Any(a => a.Name == "LayDevice"), "with its tool rows"); Assert.AreEqual(chosen.Command, s.Menu.HighlightedAction.Command, "and the row you were reading is still the highlighted one");
                Assert.AreSame(s.Strip, s.Menu.HighlightedAction.Via);
            }
        }

        [Test] public void TheHighlightReturnsToTheRowOfTheToolYouWereReadingAbout_WhenTwoToolsShareACommand()
        {
            using (var s = new Scene())
            {
                var first = s.Content.Factory.CreateEntity("LiquidFlask"); var second = s.Content.Factory.CreateEntity("LiquidFlask");
                var rows = new List<InventoryAction> { new InventoryAction("FillLiquid", "fill with water [liquid flask] (empty)", "FillLiquidVessel|x|water") { Via = first }, new InventoryAction("FillLiquid", "fill with water [liquid flask] (5/12 water)", "FillLiquidVessel|x|water") { Via = second } };
                s.Menu.Open(s.Player, s.Grass, s.Cell, rows, s.Zone);
                s.Menu.RestoreHighlight(new InventoryAction("FillLiquid", "x", "FillLiquidVessel|x|water") { Via = second }); Assert.AreSame(second, s.Menu.HighlightedAction.Via, "the second flask's row, not the first that shares its command");
                s.Menu.RestoreHighlight(new InventoryAction("FillLiquid", "x", "FillLiquidVessel|x|water") { Via = first }); Assert.AreSame(first, s.Menu.HighlightedAction.Via);
            }
        }

        [Test] public void TheReaderFindsTheRowOfTheToolYouWereReadingAbout_AndRefusesARowWhoseToolIsGone_Counter()
        {
            var first = new Entity { ID = "tool-a" }; var second = new Entity { ID = "tool-b" }; var stranger = new Entity { ID = "tool-c" };
            var rows = new List<InventoryAction> { new InventoryAction("FillLiquid", "a", "FillLiquidVessel|x|water") { Via = first }, new InventoryAction("FillLiquid", "b", "FillLiquidVessel|x|water") { Via = second } };
            var find = typeof(InputHandler).GetMethod("FindReaderRow", BindingFlags.Static | BindingFlags.NonPublic); Assert.NotNull(find);
            var args = new object[] { rows, new InventoryAction("FillLiquid", "x", "FillLiquidVessel|x|water") { Via = second }, 0 };
            Assert.AreSame(rows[1], find.Invoke(null, args), "the second flask's row, not the first that shares its command"); Assert.AreEqual(1, (int)args[2]);
            args = new object[] { rows, new InventoryAction("FillLiquid", "x", "FillLiquidVessel|x|water") { Via = stranger }, 0 }; Assert.IsNull(find.Invoke(null, args)); Assert.AreEqual(0, (int)args[2], "a tool that is no longer offering it matches nothing");
            args = new object[] { rows, new InventoryAction("FillLiquid", "x", "FillLiquidVessel|x|water"), 0 }; find.Invoke(null, args); Assert.AreEqual(0, (int)args[2], "a row with no tool is not the row of a tool");
        }

        // ── grouped rows: a crowd of the same kind of work is one row that opens the list ──

        const string Heading = "do a thing here";

        [Test]
        public void PlantPickerShowsOnlySeedNamesAndUsesTheChosenSeed()
        {
            using var s = new Scene();
            s.Grass.AddPart(new CultivatedSoilPart());
            var pack = s.Player.GetPart<InventoryPart>();
            var knotflax = s.Content.Factory.CreateEntity("KnotflaxSeed");
            var pitchpod = s.Content.Factory.CreateEntity("PitchpodSeed");
            Assert.True(pack.AddObject(knotflax));
            Assert.True(pack.AddObject(pitchpod));
            var previousFactory = SeedPart.Factory;
            SeedPart.Factory = s.Content.Factory;
            try
            {
                s.Open();
                s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Plant));
                Assert.AreEqual("Plant a seed here", Title(s));
                CollectionAssert.AreEquivalent(new[] { "knotflax seed", "pitchpod seed", "<< back" }, s.Actions.Select(row => row.Display));
                Assert.True(s.Actions.Where(row => row.Via != null).All(row => row.Hint == "Plant one seed in this prepared bed."));
                s.Choose(s.Actions.Single(row => row.Display == "pitchpod seed"));
                Assert.True(pack.Contains(knotflax));
                Assert.False(pack.Contains(pitchpod));
                Assert.True(s.Cell.Objects.Any(owner => owner.BlueprintName == "PitchpodCrop"));
            }
            finally { SeedPart.Factory = previousFactory; }
        }

        [Test] public void IgnitePickerAndBackAreFreeAndSelectingFlintLightsTheHearth()
        {
            using (var s = new Scene())
            {
                var hearth = s.Content.Factory.CreateEntity("CampHearth");
                hearth.GetPart<PhysicsPart>().Takeable = false;
                hearth.GetPart<ThermalPart>().Temperature = 25;
                hearth.GetPart<FuelPart>().FuelMass = 20;
                Assert.True(s.Zone.AddEntity(hearth, s.Cell.X, s.Cell.Y));
                var torch = s.Content.Factory.CreateEntity("Torch");
                var striker = s.Content.Factory.CreateEntity("FlintStriker");
                var pack = s.Player.GetPart<InventoryPart>();
                Assert.True(pack.AddObject(torch));
                Assert.True(pack.AddObject(striker));
                int strikes = striker.GetPart<FlintStrikerPart>().Strikes;
                int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
                s.Open(hearth);
                var ignite = s.Actions.Single(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Ignite);
                int examine = s.Actions.FindIndex(action => action.Command == "Examine");
                Assert.Greater(examine, s.Actions.IndexOf(ignite), "Ignite replaces the lighting row before Examine.");
                s.Choose(ignite);
                Assert.AreEqual(ToolGroups.Ignite, s.Menu.ToolGroupHeading);
                s.Choose(s.Actions.Last());
                Assert.AreSame(hearth, s.Menu.SelectedTarget);
                s.Choose(s.Actions.Single(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Ignite));
                Assert.AreEqual(tick, s.Turns.TickCount);
                Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));
                Assert.AreEqual(strikes, striker.GetPart<FlintStrikerPart>().Strikes);
                s.Choose(s.Actions.Single(action => action.Display.Contains("flint")));
                Assert.True(hearth.GetPart<ThermalPart>().IsAflame);
                Assert.AreEqual(strikes - 1, striker.GetPart<FlintStrikerPart>().Strikes);
                Assert.True(s.Turns.TickCount > tick || s.Turns.GetEnergy(s.Player) < energy);
            }
        }

        [TestCase("Ground coating · 1 fuel", false)]
        [TestCase("bush · 1 fuel", true)]
        public void IgnitePickerDistinguishesTheBushFromOilUnderIt(string aside, bool lightsBush)
        {
            const BindingFlags statics = BindingFlags.Static | BindingFlags.NonPublic;
            var reactionField = typeof(TileReactionSystem).GetField("_reactions", statics);
            var initializedField = typeof(TileReactionSystem).GetField("<IsInitialized>k__BackingField", statics);
            var reactions = (List<TileReactionSystem.TileReaction>)reactionField.GetValue(null);
            var oldReactions = reactions.ToArray();
            bool oldInitialized = TileReactionSystem.IsInitialized;
            try
            {
                TileReactionSystem.Initialize(Resources.Load<TextAsset>("Content/Data/TileReactions/Reactions").text);
                using var s = new Scene(loadLiquids: true);
                var bush = s.Content.Factory.CreateEntity("Bush");
                var torch = s.Content.Factory.CreateEntity("Torch");
                var striker = s.Content.Factory.CreateEntity("FlintStriker");
                var pack = s.Player.GetPart<InventoryPart>();
                Assert.True(s.Zone.AddEntity(bush, s.Cell.X, s.Cell.Y));
                Assert.True(pack.AddObject(torch));
                Assert.True(pack.AddObject(striker));
                s.Zone.TileState.WriteCoating(s.Cell.X, s.Cell.Y, "oil", 5);
                float fuel = torch.GetPart<FuelPart>().FuelMass;
                int strikes = striker.GetPart<FlintStrikerPart>().Strikes;

                s.Open(bush);
                s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Ignite));
                var choices = s.Actions.Where(row => row.Via == torch).ToArray();
                Assert.AreEqual(2, choices.Length);
                Assert.True(choices.All(row => row.Display == "torch"));
                CollectionAssert.AreEquivalent(new[] { "Ground coating · 1 fuel", "bush · 1 fuel" }, choices.Select(row => row.WorldMenuAside));
                Assert.That(s.Actions.Single(row => row.Via == striker).Display, Is.EqualTo("flint striker"));

                s.Choose(choices.Single(row => row.WorldMenuAside == aside));
                Assert.AreEqual(fuel - 1, torch.GetPart<FuelPart>().FuelMass, "Both destinations use one fuel from the selected torch.");
                Assert.AreEqual(strikes, striker.GetPart<FlintStrikerPart>().Strikes);
                if (lightsBush) Assert.NotNull(bush.GetEffect<BurningEffect>());
                else Assert.False(s.Zone.TileState.HasCoating(s.Cell.X, s.Cell.Y, "oil"));
            }
            finally
            {
                TileReactionSystem.ResetForTests();
                reactions.AddRange(oldReactions);
                initializedField.SetValue(null, oldInitialized);
            }
        }

        [TestCase(1)]
        [TestCase(4)]
        public void PourKeepsItsMnemonicEvenWithOnlyOneVessel(int volume)
        {
            using var s = new Scene(loadLiquids: true);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var vessel = flask.GetPart<LiquidVesselPart>();
            vessel.LiquidId = "water";
            vessel.Volume = volume;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(flask));
            s.Open();
            var pour = s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Pour
                || row.Group == ToolGroups.Pour);
            var shortcuts = (char[])typeof(WorldActionMenuUI).GetField("_shortcuts", Private).GetValue(s.Menu);
            Assert.AreEqual('p', shortcuts[s.Actions.IndexOf(pour)]);
        }

        [TestCase("talk")]
        [TestCase("moved")]
        [TestCase("replaced")]
        [TestCase("hidden")]
        [TestCase("hostile")]
        [TestCase("extra speaker")]
        [TestCase("out of reach")]
        [TestCase("dead")]
        public void AUniqueSpeakerAmongLooseItemsCanBeAddressedWithoutLosingPickup(string scene)
        {
            using var s = new Scene();
            var item = PutOverRow(s, "Dagger");
            var guest = PutOverRow(s, "Merchant");
            // A speaker with no authored node still has the ordinary greeting.
            guest.GetPart<ConversationPart>().ConversationID = "";
            int tick = s.Turns.TickCount;
            OpenRow(s);
            Assert.True(s.Menu.SelectedCellIsPile);
            Assert.AreEqual(WorldInteractionSystem.ViewPileCommand, s.Actions[0].Command);
            Assert.True(s.Actions.Any(a => a.Command == WorldInteractionSystem.PickCellCommand));
            var chat = s.Actions.SingleOrDefault(a => a.Command == "Chat");
            Assert.NotNull(chat);
            Assert.AreSame(guest, chat.VisibleWorldTarget);
            Assert.AreEqual('c', chat.Key);
            StringAssert.Contains(guest.GetDisplayName(), chat.Display);

            switch (scene)
            {
                case "moved": s.Zone.MoveEntity(guest, 5, 5); break;
                case "replaced":
                    s.Zone.RemoveEntity(guest);
                    PutOverRow(s, "Merchant").ID = guest.ID;
                    break;
                case "hidden": guest.GetPart<RenderPart>().Visible = false; break;
                case "extra speaker": PutOverRow(s, "Villager"); break;
                case "out of reach": s.Zone.MoveEntity(s.Player, 3, 4); break;
                case "dead": guest.SetTag("_DeathHandled"); break;
                case "hostile": guest.GetPart<BrainPart>().SetPersonallyHostile(s.Player); break;
            }
            if (scene != "talk" && scene != "replaced")
                Assert.False(WorldInteractionSystem.BuildPileSummaryActions(s.Cell, s.Player).Any(a => a.Command == "Chat"));
            MessageLog.Clear();
            s.Choose(chat);
            Assert.AreEqual(scene == "talk", MessageLog.GetMessages().Any(m => m.Contains("says,") && m.Contains("Hi.")));
            Assert.AreEqual(tick, s.Turns.TickCount);
            Assert.AreSame(s.Cell, s.Zone.GetEntityCell(item));
        }

        [Test]
        public void ChatCannotFallThroughToACarriedToolWhenTheSpeakerWalksAway()
        {
            using var s = new Scene();
            var rows = new List<InventoryAction>
            {
                new InventoryAction("Ground", "build", "Build", 'a', 10),
                new InventoryAction("Other", "crack", "Light", 'b', 10),
                new InventoryAction("Grit", "scatter grit", "Scatter", '\0', 10) { Via = s.Strip }
            };
            char[] Keys() => (char[])typeof(WorldActionMenuUI).GetField("_shortcuts", Private).GetValue(s.Menu);
            s.Menu.Open(s.Player, s.Grass, s.Cell, rows, s.Zone);
            Assert.AreNotEqual('c', Keys()[2]);
            rows.Add(new InventoryAction("Chat", "chat", "Chat", 'c', 10));
            s.Menu.Open(s.Player, s.Grass, s.Cell, rows, s.Zone);
            Assert.AreEqual('c', Keys()[3]);
        }

        [TestCase("confirm")]
        [TestCase("cancel")]
        [TestCase("moved")]
        [TestCase("hidden")]
        [TestCase("fire")]
        [TestCase("water changed")]
        [TestCase("already hostile")]
        [TestCase("rescue")]
        public void DrenchACreatureConfirmsOnlyWhenItWouldStartAFight(string choice)
        {
            using var s = new Scene(loadLiquids: true);
            var visitor = s.Content.Factory.CreateEntity("VillageChild");
            Assert.True(s.Zone.AddEntity(visitor, 5, 4));
            var shell = s.Content.Factory.CreateEntity("DrawgourdShell");
            var skin = shell.GetPart<WaterskinPart>();
            skin.Charges = 3;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(shell));
            bool hostile = choice == "already hostile", rescue = choice == "rescue";
            if (hostile) visitor.GetPart<BrainPart>().SetPersonallyHostile(s.Player);
            if (rescue) Assert.True(visitor.ApplyEffect(new BurningEffect(1f), s.Player, s.Zone));
            Assert.AreEqual(hostile, FactionManager.IsHostile(s.Player, visitor));
            int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
            var input = s.Ui.Input;
            var confirm = typeof(InputHandler).GetMethod("ResolveAttackConfirmation", Private);
            object Pending() => typeof(InputHandler).GetField("_pendingAttackTarget", Private).GetValue(input);
            s.Open(visitor);
            var action = s.Actions.Single(row => row.Name == (rescue ? "DrenchCreature" : "SoakCreature"));
            Assert.AreSame(shell, action.Via);
            s.Choose(action);
            if (!hostile && !rescue)
            {
                Assert.AreSame(visitor, Pending());
                Assert.That((string)typeof(InputHandler).GetMethod("AttackQuestion", Private)
                    .Invoke(input, new object[] { visitor }), Does.Contain("Drench").And.Contain("child").And.Contain("provoke"));
                Assert.AreEqual(tick, s.Turns.TickCount);
                Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));
                Assert.AreEqual(3, skin.Charges);
                Assert.False(FactionManager.IsHostile(s.Player, visitor));
                if (choice == "moved") Assert.True(s.Zone.MoveEntity(visitor, 4, 5));
                if (choice == "hidden") s.Cell.IsVisible = false;
                if (choice == "fire") Assert.True(visitor.ApplyEffect(new BurningEffect(1f), s.Player, s.Zone));
                if (choice == "water changed") skin.Charges = 1;
                confirm.Invoke(input, new object[] { choice != "cancel" });
            }
            Assert.Null(Pending());
            bool used = hostile || rescue || choice == "confirm";
            Assert.AreEqual(choice == "water changed" ? 1 : used ? 2 : 3, skin.Charges);
            Assert.AreEqual(used, visitor.GetEffect<WetEffect>() != null);
            Assert.AreEqual(choice == "fire", visitor.GetEffect<BurningEffect>() != null);
            Assert.AreEqual(hostile || choice == "confirm", FactionManager.IsHostile(s.Player, visitor));
            if (used) Assert.Greater(s.Turns.TickCount, tick);
            else
            {
                Assert.AreEqual(tick, s.Turns.TickCount);
                Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));
            }
        }

        [Test]
        public void PourKeepsTheSameVesselKeysWhenTheAmountChanges()
        {
            using var s = new Scene(loadLiquids: true);
            s.Cell.IsVisible = s.Cell.Explored = true;
            var pack = s.Player.GetPart<InventoryPart>();
            var skin = s.Content.Factory.CreateEntity("Waterskin");
            var gourd = s.Content.Factory.CreateEntity("DrawgourdShell");
            gourd.GetPart<WaterskinPart>().Charges = 3;
            Assert.True(pack.AddObject(skin));
            Assert.True(pack.AddObject(gourd));
            foreach (int n in new[] { 3, 2, 1, 3 })
            {
                skin.GetPart<WaterskinPart>().Charges = n;
                s.Open();
                s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Pour));
                var choices = s.Actions.Where(row => row.Group == ToolGroups.Pour).ToList();
                CollectionAssert.AreEqual(new[] { gourd, skin }, choices.Select(row => row.Via));
                var keys = (char[])typeof(WorldActionMenuUI).GetField("_shortcuts", Private).GetValue(s.Menu);
                Assert.AreEqual('a', keys[s.Actions.IndexOf(choices[0])]);
                Assert.AreEqual('b', keys[s.Actions.IndexOf(choices[1])]);
                Assert.That(choices[1].WorldMenuAside, Does.Contain($"{n}/3"));
                s.Choose(s.Actions.Last());
            }
        }

        [TestCase(1, false)]
        [TestCase(3, false)]
        [TestCase(1, true)]
        [TestCase(3, true)]
        public void WaterCarrierSharesOnePourChoiceWithAnyOtherVessels(int amount, bool secondVessel)
        {
            using var s = new Scene(loadLiquids: true);
            s.Cell.IsVisible = s.Cell.Explored = true;
            var pack = s.Player.GetPart<InventoryPart>();
            var skin = s.Content.Factory.CreateEntity("Waterskin");
            var water = skin.GetPart<WaterskinPart>();
            water.Charges = 3;
            Assert.True(pack.AddObject(skin));
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var other = flask.GetPart<LiquidVesselPart>();
            other.LiquidId = "water";
            other.Volume = 2;
            if (secondVessel) Assert.True(pack.AddObject(flask));
            int tick = s.Turns.TickCount;
            int energy = s.Turns.GetEnergy(s.Player);
            s.Open();
            var pour = s.Actions.Single(row => row.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Pour);
            Assert.False(s.Actions.Any(row => row.Group == ToolGroups.Pour));
            s.Choose(pour);
            Assert.AreEqual(tick, s.Turns.TickCount);
            Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));
            var rows = s.Actions.Where(row => row.Group == ToolGroups.Pour).ToArray();
            Assert.AreEqual(secondVessel ? 2 : 1, rows.Length);
            var choice = rows.Single(row => row.Via == skin);
            Assert.That(choice.WorldMenuAside, Does.Contain("3/3"));
            string name = amount == 1 ? "PourOneLiquid" : "PourLiquid";
            var selected = choice.WorldMenuOptions.Single(o => o.Action.Name == name).Action;
            s.Menu.RestoreHighlight(selected);
            Assert.AreSame(selected, s.Menu.HighlightedAction);
            s.Choose(s.Menu.HighlightedAction);
            Assert.AreEqual(3 - amount, water.Charges);
            Assert.AreEqual(2, other.Volume);
            var pool = s.Cell.Occupants.Select(e => e.GetPart<LiquidPoolPart>()).Single(p => p != null);
            Assert.AreEqual("water", pool.LiquidId);
            Assert.AreEqual(amount, pool.Volume);
            Assert.AreEqual(energy - TurnManager.ActionThreshold +
                (s.Turns.TickCount - tick) * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed),
                s.Turns.GetEnergy(s.Player));
        }

        [TestCase(1)]
        [TestCase(5)]
        public void PourPickerOffersTheLiquidAndAmountAndChargesOnlyForThePour(int amount)
        {
            using (var s = new Scene(loadLiquids: true))
            {
                var pack = s.Player.GetPart<InventoryPart>();
                var water = s.Content.Factory.CreateEntity("LiquidFlask");
                var brine = s.Content.Factory.CreateEntity("LiquidFlask");
                var waterContents = water.GetPart<LiquidVesselPart>();
                waterContents.LiquidId = "water";
                waterContents.Volume = 3;
                var brineContents = brine.GetPart<LiquidVesselPart>();
                brineContents.LiquidId = "brine";
                brineContents.Volume = 5;
                Assert.True(pack.AddObject(water));
                Assert.True(pack.AddObject(brine));
                int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);

                s.Open();
                var pour = s.Actions.SingleOrDefault(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Pour);
                Assert.NotNull(pour, string.Join(" / ", s.Actions.Select(action => action.Display)));
                Assert.AreEqual("pour >>", pour.Display);
                var shortcuts = (char[])typeof(WorldActionMenuUI).GetField("_shortcuts", Private).GetValue(s.Menu);
                Assert.AreEqual('p', shortcuts[s.Actions.IndexOf(pour)], "Pour needs its own mnemonic when a resident steps away.");
                Assert.IsFalse(s.Actions.Any(action => action.Group == ToolGroups.Pour));
                s.Choose(pour);
                Assert.AreEqual("Pour onto this tile", Title(s));
                var choices = s.Actions.Where(action => action.Group == ToolGroups.Pour).ToArray();
                CollectionAssert.AreEquivalent(new[] { water, brine }, choices.Select(action => action.Via));
                Assert.True(choices.All(action => action.Display == "liquid flask"));
                StringAssert.Contains("brine", choices.Single(action => action.Via == brine).WorldMenuAside.ToLowerInvariant());
                StringAssert.Contains("5/12", choices.Single(action => action.Via == brine).WorldMenuAside);
                s.Choose(s.Actions.Last());
                Assert.AreSame(s.Grass, s.Menu.SelectedTarget);
                Assert.IsNull(s.Menu.ToolGroupHeading);
                s.Choose(s.Actions.Single(action => action.Command == pour.Command));
                Assert.AreEqual(tick, s.Turns.TickCount);
                Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));

                string actionName = amount == 1 ? "PourOneLiquid" : "PourLiquid";
                var brineRow = s.Actions.Single(action => action.Via == brine);
                var selected = brineRow.WorldMenuOptions.Single(option => option.Action.Name == actionName).Action;
                s.Menu.RestoreHighlight(selected);
                Assert.AreSame(selected, s.Menu.HighlightedAction);
                var context = typeof(InputHandler).GetMethod("BuildReaderContext", Private)
                    .Invoke(s.Ui.Input, new object[] { s.Menu, selected });
                typeof(InputHandler).GetMethod("RestoreWorldActionReader", Private).Invoke(s.Ui.Input, new[] { context });
                Assert.AreEqual(selected.Command, s.Menu.HighlightedAction.Command,
                    "Rebuilding the reader's menu preserves the exact vessel and amount.");
                var select = typeof(WorldActionMenuUI).GetMethod("SelectAction", Private);
                select.Invoke(s.Menu, new object[] { s.Actions.FindIndex(row => row.Via == brine) });
                Assert.AreEqual(selected.Command, s.Menu.SelectedAction.Command);
                s.Choose(s.Menu.SelectedAction);
                Assert.AreEqual(3, waterContents.Volume);
                Assert.AreEqual(5 - amount, brineContents.Volume);
                var pool = s.Cell.Occupants.Select(entity => entity.GetPart<LiquidPoolPart>()).Single(part => part != null);
                Assert.AreEqual("brine", pool.LiquidId);
                Assert.AreEqual(amount, pool.Volume);
                Assert.AreEqual(energy - TurnManager.ActionThreshold + (s.Turns.TickCount - tick) * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player));
            }
        }

        [TestCase("on the tile", "water", true)]
        [TestCase("beside a vent", "water", true)]
        [TestCase("beside a sheet", "water", false)]
        [TestCase("beside an unseen vent", "water", false)]
        [TestCase("diagonal to a vent", "water", false)]
        [TestCase("on warm ground", "water", false)]
        [TestCase("on a prepared bed", "water", false)]
        [TestCase("without an ice rule", "water", false)]
        [TestCase("on bare ground", "water", false)]
        [TestCase("on the tile", "oil", false)]
        public void PourPickerExplainsIceOnlyForVisibleColdGround(string place, string liquid, bool warns)
        {
            using var s = new Scene(loadLiquids: true, loadIceRules: place != "without an ice rule");
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var contents = flask.GetPart<LiquidVesselPart>();
            contents.LiquidId = liquid;
            contents.Volume = 3;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(flask));

            if (place == "on the tile" || place == "on warm ground" || place == "on a prepared bed" || place == "without an ice rule")
                s.Grass.AddPart(new TileStateSourcePart { Cold = 1, Heat = place == "on warm ground" ? 1 : 0 });
            else if (place != "on bare ground")
            {
                var source = s.Content.Factory.CreateEntity("Grass");
                source.AddPart(new TileStateSourcePart { Cold = 1, RadiatesEnergy = place != "beside a sheet" });
                int x = s.Cell.X + 1, y = s.Cell.Y + (place == "diagonal to a vent" ? 1 : 0);
                Assert.True(s.Zone.AddEntity(source, x, y));
                var cell = s.Zone.GetCell(x, y);
                cell.Explored = true;
                cell.IsVisible = place != "beside an unseen vent";
            }
            if (place == "on a prepared bed")
            {
                s.Grass.SetTag("Plantable");
                s.Grass.AddPart(new CultivatedSoilPart());
                Assert.True(CultivatedSoilPart.IsCultivated(s.Zone, s.Cell));
            }
            int tick = s.Turns.TickCount;
            s.Open();
            s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Pour));
            var choices = s.Actions.Single(row => row.Via == flask).WorldMenuOptions;
            Assert.AreEqual(2, choices.Count);
            foreach (var option in choices)
                Assert.That(option.Action.Hint?.Contains("slippery ice") == true, Is.EqualTo(warns), option.Action.Hint);
            Assert.That(s.Turns.TickCount, Is.EqualTo(tick));
            Assert.That(contents.Volume, Is.EqualTo(3));
            Assert.False(s.Zone.TileState.HasCoating(s.Cell.X, s.Cell.Y, "ice"));
        }

        [TestCase(95, "95 measures of oil to draw")]
        [TestCase(1, "1 measure of oil to draw")]
        [TestCase(0, "No oil left to draw. Oil still coats the ground.")]
        public void TarSeepNamesTheDrawableStockAndItsOwnOilFilm(int units, string expected)
        {
            using var s = new Scene(loadLiquids: true);
            var seep = s.Content.Factory.CreateEntity("TarSeep");
            var pool = seep.GetPart<LiquidPoolPart>();
            pool.Volume = units;
            Assert.True(s.Zone.AddEntity(seep, s.Cell.X, s.Cell.Y));
            ZoneTileStateSystem.SeedTerrainSources(s.Zone);
            int tick = s.Turns.TickCount;

            var menu = new List<string>();
            var examine = new List<string>();
            StateReader.CollectMenuStatus(seep, s.Zone, s.Cell, s.Player, menu);
            StateReader.Collect(seep, true, s.Zone, s.Cell, s.Player, examine);
            StringAssert.Contains(expected, string.Join("\n", menu));
            StringAssert.Contains(expected, string.Join("\n", examine));
            if (units > 0)
            {
                StringAssert.Contains("refuel an unlit torch or feed a hearth", string.Join("\n", examine));
                CollectionAssert.Contains(menu, "Bring a flask or cup to collect oil.");
            }
            Assert.AreEqual(units, pool.Volume);
            Assert.AreEqual(tick, s.Turns.TickCount);

            s.Cell.IsVisible = false;
            menu.Clear(); examine.Clear();
            StateReader.CollectMenuStatus(seep, s.Zone, s.Cell, s.Player, menu);
            StateReader.Collect(seep, true, s.Zone, s.Cell, s.Player, examine);
            Assert.IsEmpty(menu);
            Assert.IsEmpty(examine);
        }

        [Test]
        public void OneWayToPutOutTheCartFireStaysDirectWithCooking()
        {
            using var s = new Scene(loadLiquids: true);
            var cart = BurningCart(s);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var water = flask.GetPart<LiquidVesselPart>();
            water.LiquidId = "water";
            water.Volume = 3;
            var raw = s.Content.Factory.CreateEntity("RawMeat");
            var pack = s.Player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(raw));
            Assert.True(pack.AddObject(flask));

            s.Open(cart);
            Assert.True(s.Actions.Any(row => row.Name == "Cook" && row.Via == raw));
            Assert.AreSame(flask, s.Actions.Single(row => row.Name == "DouseWorld").Via);
            Assert.False(s.Actions.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == "put out fire"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FireChoicesSpendOnlyTheSelectedSupplyAndKeepCookingAccessible(bool smother)
        {
            using var s = new Scene(loadLiquids: true);
            var cart = BurningCart(s);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var water = flask.GetPart<LiquidVesselPart>();
            water.LiquidId = "water";
            water.Volume = 3;
            var clay = s.Content.Factory.CreateEntity("FireClay");
            var raw = s.Content.Factory.CreateEntity("RawMeat");
            var pack = s.Player.GetPart<InventoryPart>();
            foreach (var item in new[] { flask, clay, raw }) Assert.True(pack.AddObject(item));

            s.Open(cart);
            Assert.True(s.Actions.Any(row => row.Name == "Cook" && row.Via == raw));
            Assert.False(s.Actions.Any(row => row.Name is "DouseWorld" or "SmotherFire"));
            var extinguish = s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == "put out fire");
            int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
            s.Choose(extinguish);
            CollectionAssert.AreEquivalent(new[] { flask, clay }, s.Actions.Where(row => row.Via != null).Select(row => row.Via));
            LeaveGroup(s);
            Assert.AreEqual(extinguish.Command, s.Menu.HighlightedAction.Command);
            Assert.AreEqual(tick, s.Turns.TickCount);
            s.Choose(s.Menu.HighlightedAction);
            s.Choose(s.Actions.Single(row => row.Via == (smother ? clay : flask)));

            Assert.False(cart.HasEffect<BurningEffect>());
            Assert.AreEqual(!smother, cart.HasEffect<WetEffect>());
            Assert.AreEqual(smother ? 3 : 2, water.Volume);
            Assert.AreEqual(!smother, pack.Objects.Contains(clay));
            Assert.Contains(raw, pack.Objects);
            int elapsed = s.Turns.TickCount - tick;
            Assert.Greater(elapsed, 0);
            Assert.AreEqual(energy - TurnManager.ActionThreshold + elapsed * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player));
            s.Open(cart);
            Assert.False(s.Actions.Any(row => row.Name is "Cook" or "DouseWorld" or "SmotherFire"
                || WorldInteractionSystem.ToolGroupHeading(row.Command) == "put out fire"));
        }

        [Test]
        public void PutOutFireChoicesHideAnUnseenCartAndRefuseAMovedOne()
        {
            using var s = new Scene(loadLiquids: true);
            var cart = BurningCart(s);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var water = flask.GetPart<LiquidVesselPart>();
            water.LiquidId = "water";
            water.Volume = 3;
            var clay = s.Content.Factory.CreateEntity("FireClay");
            var pack = s.Player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(flask));
            Assert.True(pack.AddObject(clay));
            var render = cart.GetPart<RenderPart>();
            render.Visible = false;
            s.Open();
            Assert.False(s.Actions.Any(row => row.Name is "DouseWorld" or "SmotherFire"
                || WorldInteractionSystem.ToolGroupHeading(row.Command) == "put out fire"));

            render.Visible = true;
            s.Open(cart);
            s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == "put out fire"));
            var selected = s.Actions.Single(row => row.Via == flask);
            var destination = s.Zone.GetCell(4, 5);
            destination.IsVisible = destination.Explored = true;
            Assert.True(s.Zone.MoveEntity(cart, 4, 5));
            int tick = s.Turns.TickCount;
            s.Choose(selected);
            Assert.AreEqual(tick, s.Turns.TickCount);
            Assert.True(cart.HasEffect<BurningEffect>());
            Assert.AreEqual(3, water.Volume);
            Assert.Contains(clay, pack.Objects);
        }

        [Test]
        public void ExtinguishingDetailsDescribeTheActualCartEvenFromTheGrassMenu()
        {
            using var s = new Scene(loadLiquids: true);
            var cart = BurningCart(s);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            flask.GetPart<LiquidVesselPart>().LiquidId = "water";
            flask.GetPart<LiquidVesselPart>().Volume = 3;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(flask));
            var announcement = s.Ui.Root.AddComponent<AnnouncementUI>();
            s.Ui.Input.AnnouncementUI = announcement;
            s.Open();
            Assert.AreSame(s.Grass, s.Menu.SelectedTarget);
            s.Menu.RestoreHighlight(s.Actions.Single(row => row.Name == "DouseWorld"));

            int tick = s.Turns.TickCount;
            typeof(InputHandler).GetMethod("OpenWorldActionDetailsReader", Private).Invoke(s.Ui.Input, null);
            Assert.True(announcement.IsOpen);
            StringAssert.Contains("You see an overturned cart.", string.Join(" ", announcement.VisibleLines));
            Assert.True(cart.HasEffect<BurningEffect>());
            Assert.AreEqual(tick, s.Turns.TickCount);
        }

        [Test]
        public void AidPreview_DetailsExplainWhyTheSelectedDoseCannotBeUsedForFree()
        {
            using var s = new Scene();
            var patient = s.Content.Factory.CreateEntity("Scribe");
            patient.AddPart(new CivilianAidPart());
            patient.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(s.Zone.AddEntity(patient, s.Cell.X, s.Cell.Y));
            var tonic = s.Content.Factory.CreateEntity("HealingTonic");
            tonic.GetPart<TonicPart>().EmptyVesselBlueprint = "Dagger";
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(tonic));
            var announcement = s.Ui.Root.AddComponent<AnnouncementUI>();
            s.Ui.Input.AnnouncementUI = announcement;
            s.Open(patient);
            var choice = s.Actions.Single(row => row.DisabledCode == "care-container");
            s.Menu.RestoreHighlight(choice);

            int tick = s.Turns.TickCount;
            typeof(InputHandler).GetMethod("OpenWorldActionDetailsReader", Private).Invoke(s.Ui.Input, null);

            Assert.True(announcement.IsOpen);
            StringAssert.Contains("another remedy", string.Join(" ", announcement.VisibleLines));
            Assert.That(s.Turns.TickCount, Is.EqualTo(tick));
            Assert.That(patient.GetStatValue("Hitpoints"), Is.EqualTo(1));
            Assert.That(s.Player.GetPart<InventoryPart>().Objects, Does.Contain(tonic));
        }

        [Test]
        public void PumpDetailsShowTheSelectedOutletQuoteAndReturnToThatChoiceForFree()
        {
            using var s = new Scene(loadLiquids: true);
            var pump = s.Content.Factory.CreateEntity("HandPump");
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(pump));
            var source = PutPool(s.Cell.X, s.Cell.Y, 40);
            var west = PutPool(3, 4, 20);
            var north = s.Zone.GetCell(4, 3);
            north.IsVisible = north.Explored = true;
            Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity("Grass"), north.X, north.Y));

            var announcement = s.Ui.Root.AddComponent<AnnouncementUI>();
            s.Ui.Input.AnnouncementUI = announcement;
            s.Open(source);
            var selected = s.Actions.Single(row => row.Command.StartsWith($"PumpLiquid|{source.ID}|3|4|", StringComparison.Ordinal));
            Assert.That(s.Actions.Any(row => row.Command.StartsWith($"PumpLiquid|{source.ID}|4|3|", StringComparison.Ordinal)), Is.True);
            Assert.That(selected.Via, Is.SameAs(pump));
            s.Menu.RestoreHighlight(selected);

            int tick = s.Turns.TickCount;
            int energy = s.Turns.GetEnergy(s.Player);
            typeof(InputHandler).GetMethod("OpenWorldActionDetailsReader", Private).Invoke(s.Ui.Input, null);
            Assert.True(announcement.IsOpen);
            string firstPage = string.Join(" ", announcement.VisibleLines);
            announcement.Close();
            typeof(InputHandler).GetMethod("HandleAnnouncementInput", Private).Invoke(s.Ui.Input, null);

            Assert.True(s.Menu.IsOpen);
            Assert.That(s.Menu.SelectedTarget, Is.SameAs(source));
            Assert.That(s.Menu.HighlightedAction.Command, Is.EqualTo(selected.Command));
            Assert.That(s.Menu.HighlightedAction.Via, Is.SameAs(pump));
            Assert.That(s.Turns.TickCount, Is.EqualTo(tick));
            Assert.That(s.Turns.GetEnergy(s.Player), Is.EqualTo(energy));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(40));
            Assert.That(west.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(20));
            StringAssert.Contains(selected.Hint, firstPage);
            StringAssert.Contains("Outlet (3, 4). Adds 20 acid to the pool (20 to 40).", firstPage);
            StringAssert.DoesNotContain("Outlet (4, 3).", firstPage);

            Entity PutPool(int x, int y, int volume)
            {
                var cell = s.Zone.GetCell(x, y);
                cell.IsVisible = cell.Explored = true;
                if (!cell.Objects.Any(owner => owner.HasTag("Terrain")))
                    Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity("Grass"), x, y));
                var pool = s.Content.Factory.CreateEntity("AcidPool");
                pool.GetPart<LiquidPoolPart>().Volume = volume;
                Assert.True(s.Zone.AddEntity(pool, x, y));
                return pool;
            }
        }

        private static Entity BurningCart(Scene scene)
        {
            var cart = scene.Content.Factory.CreateEntity("OverturnedCart");
            Assert.True(scene.Zone.AddEntity(cart, 5, 4));
            var here = scene.Zone.GetEntityCell(scene.Player);
            here.IsVisible = here.Explored = true;
            Assert.True(cart.ApplyEffect(new BurningEffect(1f, scene.Player), scene.Player, scene.Zone));
            return cart;
        }

        [Test]
        public void AFillPreviewCannotTakeWaterFromASourceThatDisappearedUnderVisibleGround()
        {
            using var s = new Scene(loadLiquids: true);
            var pool = s.Content.Factory.CreateEntity("PouredLiquidPool");
            var water = pool.GetPart<LiquidPoolPart>();
            water.LiquidId = "water";
            water.Volume = 1;
            Assert.True(s.Zone.AddEntity(pool, 5, 4));
            var shell = s.Content.Factory.CreateEntity("SunbladderShell");
            var skin = shell.GetPart<WaterskinPart>();
            skin.Charges = 0;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(shell));
            s.Open(s.Grass);
            var action = s.Actions.Single(row => row.Name == "FillWater");
            int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
            pool.GetPart<RenderPart>().Visible = false;
            s.Choose(action);
            Assert.AreEqual(1, water.Volume);
            Assert.Zero(skin.Charges);
            Assert.AreEqual(tick, s.Turns.TickCount);
            Assert.AreEqual(energy, s.Turns.GetEnergy(s.Player));
        }

        [Test]
        public void AWaterSourceGroupsTheFlaskAndWaterskinAndFillsOnlyTheSelectedVessel()
        {
            using var s = new Scene(loadLiquids: true);
            var pool = s.Content.Factory.CreateEntity("PouredLiquidPool");
            var water = pool.GetPart<LiquidPoolPart>();
            water.LiquidId = "water";
            water.Volume = 15;
            Assert.True(s.Zone.AddEntity(pool, 5, 4));
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            var skin = s.Content.Factory.CreateEntity("Waterskin");
            skin.GetPart<WaterskinPart>().Charges = 0;
            var pack = s.Player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(flask));
            Assert.True(pack.AddObject(skin));

            s.Open(pool);
            var fill = s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Fill);
            Assert.False(s.Actions.Any(row => row.Name is "FillLiquid" or "FillWater"));
            int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
            s.Choose(fill);
            CollectionAssert.AreEquivalent(new[] { flask, skin }, s.Actions.Where(row => row.Via != null).Select(row => row.Via));
            LeaveGroup(s);
            Assert.AreEqual(fill.Command, s.Menu.HighlightedAction.Command);
            Assert.AreEqual(tick, s.Turns.TickCount);
            s.Choose(s.Menu.HighlightedAction);
            s.Choose(s.Actions.Single(row => row.Via == flask));
            Assert.AreEqual(12, flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(0, skin.GetPart<WaterskinPart>().Charges);
            Assert.AreEqual(3, water.Volume);
            int elapsed = s.Turns.TickCount - tick;
            Assert.Greater(elapsed, 0);
            Assert.AreEqual(energy - TurnManager.ActionThreshold + elapsed * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player));
            s.Open(pool);
            Assert.AreSame(skin, s.Actions.Single(row => row.Name == "FillWater").Via);
            Assert.False(s.Actions.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Fill));
        }

        [Test]
        public void CampBoxKeepsOpenExamineAndCampWidePackingDistinctFromItsOwnManagement()
        {
            using var s = new Scene(loadLiquids: true);
            var box = s.Content.Factory.CreateEntity("CampBox");
            var other = s.Content.Factory.CreateEntity("CampBox");
            InstallFixture(s, box, 5, 4);
            InstallFixture(s, other, 4, 5);

            s.Open(box);
            Assert.AreEqual("OpenContainer", s.Actions[0].Command);
            Assert.True(s.Actions.Any(row => row.Command == "Examine"));
            Assert.True(s.Actions.Any(row => row.Name == "PackUpCamp"));
            Assert.False(s.Actions.Any(row => row.Name is "MoveFixture" or "TakeUpFixture" or "HandOverFixture"));
            var manage = s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == WorldMenuLayout.ManageBox);
            s.Choose(manage);
            Assert.True(s.Actions.Any(row => row.Name == "TakeUpFixture"));
            Assert.False(s.Actions.Any(row => row.Name == "PackUpCamp"));
            LeaveGroup(s);
            Assert.IsNull(s.Menu.ToolGroupHeading);
            Assert.AreSame(box, s.Menu.SelectedTarget);
        }

        [Test]
        public void HearthGroupsFuelChoicesAndOnlySpendsTheSelectedFuel()
        {
            using var s = new Scene(loadLiquids: true);
            var hearth = s.Content.Factory.CreateEntity("CampHearth");
            InstallFixture(s, hearth, 5, 4);
            var fuel = hearth.GetPart<FuelPart>();
            fuel.FuelMass = 5;
            hearth.GetPart<ThermalPart>().Temperature = 25;
            var pack = s.Player.GetPart<InventoryPart>();
            var timber = s.Content.Factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 3;
            Assert.True(pack.AddObject(timber));
            int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);

            s.Open(hearth);
            var menu = s.Actions.Single(row => row.Display == "fuel fire >>");
            Assert.False(s.Actions.Any(row => row.Name == "FeedCookingFire"));
            Assert.True(s.Actions.Any(row => row.Name == "HearthRest"));
            Assert.True(s.Actions.Any(row => row.Name == "RelightCookingFire"));
            s.Choose(menu);
            var feed = s.Actions.Single(row => row.Name == "FeedCookingFire");
            Assert.False(s.Actions.Any(row => row.Name == "FeedCookingFireFull"));
            CollectionAssert.AreEqual(new[] { "1 timber", "Up to capacity" }, feed.WorldMenuOptions.Select(option => option.Label));
            StringAssert.Contains("1 salvaged timber", feed.WorldMenuOptions[0].Action.Display);
            StringAssert.Contains("3 timber", feed.WorldMenuOptions[1].Action.Hint);
            s.Menu.RestoreHighlight(feed.WorldMenuOptions[1].Action);
            Assert.AreEqual("FeedCookingFireFull", s.Menu.HighlightedAction.Command);
            Assert.AreEqual(5, fuel.FuelMass);
            Assert.AreEqual(tick, s.Turns.TickCount);
            LeaveGroup(s);
            Assert.AreEqual(menu.Command, s.Menu.HighlightedAction.Command);
            s.Choose(s.Menu.HighlightedAction);
            s.Choose(s.Actions.Single(row => row.Command == feed.Command).WorldMenuOptions[0].Action);
            Assert.AreEqual(15, fuel.FuelMass);
            Assert.AreEqual(2, timber.GetPart<StackerPart>().StackCount);
            Assert.Less(hearth.GetPart<ThermalPart>().Temperature, CookingService.MinimumFiniteCookingTemperature);
            Assert.AreEqual(energy - TurnManager.ActionThreshold + (s.Turns.TickCount - tick) * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player));
        }

        [Test]
        public void StillOffersWaterAndOilOnOneRowPerFlaskAndOneRowForTheBatch()
        {
            using var s = new Scene(loadLiquids: true);
            var still = s.Content.Factory.CreateEntity("CampStill");
            InstallFixture(s, still, 5, 4);
            var hearth = s.Content.Factory.CreateEntity("CampHearth");
            InstallFixture(s, hearth, 4, 5);
            hearth.GetPart<FuelPart>().FuelMass = 30;
            hearth.GetPart<ThermalPart>().Temperature = 250;
            var pack = s.Player.GetPart<InventoryPart>();

            Entity Mire(int volume)
            {
                var flask = s.Content.Factory.CreateEntity("LiquidFlask");
                var contents = flask.GetPart<LiquidVesselPart>();
                contents.LiquidId = LiquidSettlingPart.Feed;
                contents.Volume = volume;
                Assert.True(pack.AddObject(flask));
                return flask;
            }

            var first = Mire(12);
            var second = Mire(8);
            var tooSmall = Mire(1);
            int tick = s.Turns.TickCount;

            s.Open(still);
            s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == "process mire and brine"));
            var single = s.Actions.Where(row => row.Name == "SettleLiquid" && !row.IsDisabled).ToArray();
            CollectionAssert.AreEquivalent(new[] { first.ID, second.ID }, single.Select(row => row.Command.Split('|')[2]));
            var batch = s.Actions.Single(row => row.Name == "SettleAll");
            CollectionAssert.AreEqual(new[] { "Water", "Oil" }, batch.WorldMenuOptions.Select(option => option.Label));
            StringAssert.Contains("5 oil", batch.WorldMenuOptions[1].Action.Hint);
            Assert.IsTrue(s.Actions.Any(row => row.Name == "SettleLiquid" && row.IsDisabled && row.WorldMenuOptions == null));

            var selectedFlask = single.Single(row => row.Command.Split('|')[2] == second.ID);
            StringAssert.Contains("to 2 water", selectedFlask.WorldMenuOptions[0].Action.Display);
            var oil = selectedFlask.WorldMenuOptions[1].Action;
            StringAssert.Contains("2 oil", oil.Hint);
            s.Menu.RestoreHighlight(oil);
            var context = typeof(InputHandler).GetMethod("BuildReaderContext", Private).Invoke(s.Ui.Input, new object[] { s.Menu, oil });
            typeof(InputHandler).GetMethod("RestoreWorldActionReader", Private).Invoke(s.Ui.Input, new[] { context });
            Assert.AreEqual(oil.Command, s.Menu.HighlightedAction.Command);
            Assert.AreEqual(tick, s.Turns.TickCount);

            s.Choose(s.Menu.HighlightedAction);
            Assert.AreEqual("oil", second.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(2, second.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(12, first.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual(1, tooSmall.GetPart<LiquidVesselPart>().Volume);
        }

        [Test]
        public void HearthGroupsTwoFoodChoicesAndDriesOnlyTheSelectedItem()
        {
            using var s = new Scene(loadLiquids: true);
            var hearth = s.Content.Factory.CreateEntity("CampHearth");
            InstallFixture(s, hearth, 5, 4);
            hearth.GetPart<FuelPart>().FuelMass = 20;
            hearth.GetPart<ThermalPart>().Temperature = 450;
            var pack = s.Player.GetPart<InventoryPart>();
            var cloak = s.Content.Factory.CreateEntity("Cloak");
            var torch = s.Content.Factory.CreateEntity("Torch");
            var grain = s.Content.Factory.CreateEntity("Emberwheat");
            var meat = s.Content.Factory.CreateEntity("RawMeat");
            foreach (var item in new[] { cloak, torch, grain, meat }) Assert.True(pack.AddObject(item));
            Assert.True(cloak.ApplyEffect(new WetEffect(0.75f)));
            Assert.True(torch.ApplyEffect(new WetEffect(0.75f)));
            float cloakMoisture = cloak.GetEffect<WetEffect>().Moisture;
            float torchMoisture = torch.GetEffect<WetEffect>().Moisture;

            s.Open(hearth);
            s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Cook));
            CollectionAssert.AreEquivalent(new[] { grain, meat }, s.Actions.Where(row => row.Name == "Cook").Select(row => row.Via));
            LeaveGroup(s);
            s.Choose(s.Actions.Single(row => row.Display == "dry gear >>"));
            s.Choose(s.Actions.Single(row => row.Display.Contains("torch")));
            Assert.That(torch.GetEffect<WetEffect>().Moisture, Is.LessThanOrEqualTo(torchMoisture - 0.25f));
            Assert.That(cloak.GetEffect<WetEffect>().Moisture, Is.EqualTo(cloakMoisture).Within(0.02f));

            pack.RemoveObject(meat);
            s.Open(hearth);
            Assert.AreSame(grain, s.Actions.Single(row => row.Name == "Cook").Via);
        }

        [Test]
        public void OtherInstalledFittingsUseTheSameManagementMenu()
        {
            using var s = new Scene();
            var awning = s.Content.Factory.CreateEntity("CampAwning");
            InstallFixture(s, awning, 5, 4);
            int tick = s.Turns.TickCount;
            s.Open(awning);
            Assert.True(s.Actions.Any(row => row.Command == "Examine"));
            Assert.False(s.Actions.Any(row => row.Name == "TakeUpFixture"));
            s.Choose(s.Actions.Single(row => row.Display == "manage fitting >>"));
            Assert.True(s.Actions.Any(row => row.Name == "HandOverFixture"));
            Assert.True(s.Actions.Any(row => row.Name == "MoveFixture"));
            Assert.AreEqual(tick, s.Turns.TickCount);
            s.Choose(s.Actions.Single(row => row.Name == "TakeUpFixture"));
            Assert.True(s.Player.GetPart<InventoryPart>().Objects.Contains(awning));
            Assert.IsNull(s.Zone.GetEntityCell(awning));
        }

        [Test]
        public void LeavingNestedPourReturnsToTheCarriedItemsAndThenToTheSameStill()
        {
            using var s = new Scene(loadLiquids: true);
            var still = s.Content.Factory.CreateEntity("CampStill");
            InstallFixture(s, still, 5, 4);
            var flask = s.Content.Factory.CreateEntity("LiquidFlask");
            flask.GetPart<LiquidVesselPart>().LiquidId = "water";
            flask.GetPart<LiquidVesselPart>().Volume = 3;
            Assert.True(s.Player.GetPart<InventoryPart>().AddObject(flask));
            GroupedTools(s);
            s.Open(still);
            var carried = s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == WorldMenuLayout.Carried);
            int tick = s.Turns.TickCount;
            s.Choose(carried);
            s.Choose(s.Actions.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Pour));
            Assert.AreEqual(1, s.Actions.Count(row => row.Via == flask));
            LeaveGroup(s);
            Assert.AreEqual(WorldMenuLayout.Carried, s.Menu.ToolGroupHeading);
            Assert.AreEqual(ToolGroups.Pour, WorldInteractionSystem.ToolGroupHeading(s.Menu.HighlightedAction.Command));
            LeaveGroup(s);
            Assert.IsNull(s.Menu.ToolGroupHeading);
            Assert.AreSame(still, s.Menu.SelectedTarget);
            Assert.AreEqual(tick, s.Turns.TickCount);
        }

        private static void InstallFixture(Scene scene, Entity fixture, int x, int y)
        {
            var installable = fixture.GetPart<InstallablePart>();
            if (installable == null)
            {
                installable = new InstallablePart();
                fixture.AddPart(installable);
            }
            installable.State = InstallablePart.Installed;
            fixture.GetPart<PhysicsPart>().Takeable = false;
            var marker = fixture.GetPart<InstallationMarkerPart>();
            if (marker == null)
            {
                marker = new InstallationMarkerPart();
                fixture.AddPart(marker);
            }
            marker.Origin = HeldFixtureActions.PlayerOrigin;
            Assert.True(scene.Zone.AddEntity(fixture, x, y));
        }

        private static void LeaveGroup(Scene scene)
            => typeof(InputHandler).GetMethod("LeaveWorldMenuGroup", Private).Invoke(scene.Ui.Input, null);

        static WorldToolProbePart[] GroupedTools(Scene s)
        {
            var probes = new List<WorldToolProbePart>();
            foreach (var blueprint in new[] { "Waterskin", "IronSpikeComponent", "Scraper" })
            {
                var item = s.Content.Factory.CreateEntity(blueprint); Assert.True(s.Player.GetPart<InventoryPart>().AddObject(item)); var probe = new WorldToolProbePart(); item.AddPart(probe);
                probe.PackRows.Add(new WorldToolProbePart.Row { X = 5, Y = 4, Display = "do it with " + blueprint, Command = "ProbeIt|" + blueprint, Group = Heading }); probes.Add(probe);
            }
            return probes.ToArray();
        }
        static string Title(Scene s) => (string)typeof(WorldActionMenuUI).GetField("_titleOverride", Private).GetValue(s.Menu);
        static string InputState(Scene s) => typeof(InputHandler).GetField("_inputState", Private).GetValue(s.Ui.Input).ToString();

        [Test] public void AGroupedRowOpensItsListOnTheRealMenu_AMemberRunsAndPaysOneAction_AndTheBackRowReturns()
        {
            using (var s = new Scene())
            {
                var probes = GroupedTools(s); s.Open(); var group = s.Actions.Where(a => a.Name == "ToolGroup").ToArray();
                Assert.AreEqual(1, group.Length, string.Join(" / ", s.Actions.Select(a => a.Display))); Assert.IsFalse(s.Actions.Any(a => a.Command.StartsWith("ProbeIt")), "the three are not also inline"); Assert.AreNotEqual("ToolGroup", s.Actions[0].Name, "never the first row");
                s.Choose(group[0]);
                Assert.True(s.Menu.IsOpen); Assert.AreEqual(Heading, s.Menu.ToolGroupHeading); Assert.AreEqual("Do a thing here", Title(s), "the list is titled by its heading"); Assert.AreEqual("WorldActionMenuOpen", InputState(s)); Assert.AreEqual(4, s.Actions.Count, string.Join(" / ", s.Actions.Select(a => a.Display))); Assert.AreEqual("ToolGroupBack", s.Actions.Last().Name);
                // back: the menu it came from, with its grouped row again
                s.Choose(s.Actions.Last()); Assert.IsNull(s.Menu.ToolGroupHeading); Assert.AreEqual(1, s.Actions.Count(a => a.Name == "ToolGroup"), "back at the ordinary menu"); Assert.AreEqual("WorldActionMenuOpen", InputState(s));
                // and choose a member for real
                s.Choose(s.Actions.Single(a => a.Name == "ToolGroup")); var member = s.Actions.Single(a => a.Command == "ProbeIt|IronSpikeComponent"); int tick = s.Turns.TickCount, energy = s.Turns.GetEnergy(s.Player);
                s.Choose(member);
                Assert.AreEqual(1, probes.Sum(p => p.Runs), "exactly one tool ran"); Assert.AreEqual(1, probes[1].Runs, "the one that was chosen"); Assert.Greater(s.Turns.TickCount, tick);
                Assert.AreEqual(energy - TurnManager.ActionThreshold + (s.Turns.TickCount - tick) * s.Player.GetStatValue("Speed", TurnManager.DefaultSpeed), s.Turns.GetEnergy(s.Player), "one action was paid"); Assert.AreEqual("Normal", InputState(s));
            }
        }

        [Test] public void AGroupWhoseRowsAreAllGoneSaysSoAndLeavesTheMenu_NotAnEmptyList_Counter()
        {
            using (var s = new Scene())
            {
                var probes = GroupedTools(s); s.Open(); var group = s.Actions.Single(a => a.Name == "ToolGroup");
                foreach (var p in probes) p.PackRows.Clear();   // the tools stopped offering them between drawing the menu and choosing
                MessageLog.Clear(); s.Choose(group);
                Assert.AreEqual("Normal", InputState(s)); Assert.IsNull(s.Menu.ToolGroupHeading, "no empty list was opened"); StringAssert.Contains("nothing left", string.Join("|", MessageLog.GetRecent(3)));
            }
        }

        [Test] public void TheDetailsReaderInsideAListRebuildsTheListAndPutsTheHighlightBack()
        {
            using (var s = new Scene())
            {
                GroupedTools(s); s.Open(); s.Choose(s.Actions.Single(a => a.Name == "ToolGroup")); var member = s.Actions.Single(a => a.Command == "ProbeIt|Scraper"); s.Menu.RestoreHighlight(member);
                var context = typeof(InputHandler).GetMethod("BuildReaderContext", Private).Invoke(s.Ui.Input, new object[] { s.Menu, s.Menu.HighlightedAction }); var contextType = context.GetType();
                Assert.AreEqual(Heading, (string)contextType.GetField("ToolGroup").GetValue(context), "the reader remembers it was reading about a row in a list");
                var rows = (List<InventoryAction>)typeof(InputHandler).GetMethod("GatherActionReaderRows", Private).Invoke(s.Ui.Input, new object[] { context });
                Assert.AreEqual(1, rows.Count(a => a.Command == "ProbeIt|Scraper" && a.Via == member.Via), "the list is rebuilt, not the ordinary menu"); Assert.AreEqual("ToolGroupBack", rows.Last().Name);
                typeof(InputHandler).GetMethod("RestoreWorldActionReader", Private).Invoke(s.Ui.Input, new object[] { context });
                Assert.AreEqual(Heading, s.Menu.ToolGroupHeading, "back in the list"); Assert.AreEqual("Do a thing here", Title(s), "still titled"); Assert.AreEqual("ProbeIt|Scraper", s.Menu.HighlightedAction.Command, "on the row that was being read");
            }
        }

        [Test] public void AListOpenedFromAPileSummaryReturnsToThePileSummary()
        {
            using (var s = new Scene())
            {
                GroupedTools(s); for (int i = 0; i < 2; i++) Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity("IronSpikeComponent"), 5, 4)); Assert.True(WorldInteractionSystem.IsPileCell(s.Cell, s.Player), "fixture: a pile");
                typeof(InputHandler).GetMethod("OpenWorldActionMenu", Private).Invoke(s.Ui.Input, new object[] { 5, 4 }); Assert.True(s.Menu.SelectedCellIsPile, "fixture: the pile summary opened"); var group = s.Actions.SingleOrDefault(a => a.Name == "ToolGroup"); Assert.NotNull(group, string.Join(" / ", s.Actions.Select(a => a.Display)));
                s.Choose(group); Assert.AreEqual(Heading, s.Menu.ToolGroupHeading); s.Choose(s.Actions.Last());
                Assert.IsNull(s.Menu.ToolGroupHeading); Assert.True(s.Menu.SelectedCellIsPile, "back to the pile summary, not to one owner's menu");
            }
        }

        [Test] public void TheMenuOpenedForAnotherCellOffersNoToolRowForThisOne_Counter()
        {
            using (var s = new Scene())
            {
                var far = s.Content.Factory.CreateEntity("Grass"); Assert.True(s.Zone.AddEntity(far, 9, 4)); var farCell = s.Zone.GetCell(9, 4); farCell.IsVisible = farCell.Explored = true;
                typeof(InputHandler).GetMethod("OpenWorldActionMenuFor", Private).Invoke(s.Ui.Input, new object[] { far, farCell, false });
                Assert.IsFalse(s.Actions.Any(a => a.Name == "LayDevice"), "five cells away: out of reach, so no row");
            }
        }

        [TestCase("PricklebrowNest")]
        [TestCase("WineLeafSundew")]
        [TestCase("Greatdew")]
        [TestCase("SpikeTrap")]
        [TestCase("FireTrap")]
        [TestCase("PressurePlate")]
        [TestCase("BearTrap")]
        [TestCase("RuneOfFlame")]
        [TestCase("RuneOfFrost")]
        [TestCase("RuneOfPoison")]
        [TestCase("TripWire")]
        [TestCase("SpringTrapLaid")]
        public void StairsAvoidOnlyADisclosedActiveStepHazard(string blueprint)
        {
            using var s = new Scene();
            var owner = blueprint == "TripWire" ? s.Content.Factory.CreateEntity("Grass") : s.Content.Factory.CreateEntity(blueprint);
            Assert.NotNull(owner, blueprint);
            if (blueprint == "TripWire") owner.AddPart(new TripWireTriggerPart());
            var trigger = owner.GetPart<TriggerOnStepPart>();
            Assert.NotNull(trigger, blueprint);
            trigger.TriggerFaction = null;
            if (trigger is SpringTrapPart spring) spring.Kind = "cold";
            Assert.True(s.Zone.AddEntity(owner, 5, 4));
            var render = owner.GetPart<RenderPart>();
            render.Visible = true;

            void Expect(bool avoids)
            {
                var steps = StairTravel.PathTo(s.Zone, s.Player, 7, 4);
                Assert.NotNull(steps);
                Assert.AreEqual(avoids, steps[0] != (1, 0), blueprint);
                Assert.AreSame(s.Cell, s.Zone.GetEntityCell(owner));
                Assert.AreEqual(17, s.Turns.TickCount);
            }

            Expect(true);
            s.Cell.IsVisible = false;
            Expect(false);
            s.Cell.IsVisible = true;
            render.Visible = false;
            Expect(false);
            render.Visible = true;
            trigger.TriggerFaction = "Villagers";
            Expect(true);
            trigger.TriggerFaction = "Player";
            Expect(false);
            trigger.TriggerFaction = null;
            Expect(true);
            if (trigger is PricklebrowNestPart nest) { Assert.False(nest.Triggered); nest.Triggered = true; Expect(false); }
            if (trigger is GreatdewSnarePart snare) { snare.GrabChance = 0; Expect(false); }
            if (trigger is SpringTrapPart armed) { armed.Armed = false; Expect(false); }
            if (owner.GetPart<TrapJammingPart>() is { } jam) { jam.Jammed = true; Expect(false); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ANewlyDisclosedNestForcesAReplanOrAFreeStop(bool onlyRoute)
        {
            using var s = new Scene();
            int x = onlyRoute ? 5 : 7;
            Assert.True(s.Zone.AddEntity(s.Content.Factory.CreateEntity("StairsDown"), x, 4));
            var path = StairTravel.PathTo(s.Zone, s.Player, x, 4);
            Assert.AreEqual((1, 0), path[0]);
            var input = s.Ui.Input;
            typeof(InputHandler).GetField("_stairPath", Private).SetValue(input, path);
            typeof(InputHandler).GetField("_stairGoingDown", Private).SetValue(input, true);
            var owner = s.Content.Factory.CreateEntity("PricklebrowNest");
            Assert.True(s.Zone.AddEntity(owner, 5, 4));
            int time = s.Turns.TickCount;
            typeof(InputHandler).GetMethod("StepStairTravel", Private).Invoke(input, null);
            Assert.AreNotSame(s.Cell, s.Zone.GetEntityCell(s.Player));
            Assert.False(owner.GetPart<PricklebrowNestPart>().Triggered);
            if (onlyRoute)
            {
                Assert.AreEqual(time, s.Turns.TickCount);
                Assert.IsNull(typeof(InputHandler).GetField("_stairPath", Private).GetValue(input));
                typeof(InputHandler).GetMethod("TryUseStairs", Private).Invoke(input, new object[] { true });
                Assert.AreEqual(time, s.Turns.TickCount);
                Assert.AreSame(s.Zone, input.CurrentZone);
                Assert.AreSame(s.Zone.GetCell(4, 4), s.Zone.GetEntityCell(s.Player));
            }
            else Assert.Greater(s.Turns.TickCount, time);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Two gaps reported from play, both in the interact-key ('c') path:
    ///
    /// <para>1. Pointing 'c' at a PILE of dropped items (e.g. a dead NPC's
    /// loot) resolved straight to whichever single item happened to render
    /// on top and opened THAT item's menu — Examine, maybe Throw — with no
    /// way to reach the rest of the pile. The look-mode cursor already had
    /// a "what's here" picker for exactly this case
    /// (<c>WorldInteractionSystem.IsPileCell</c> /
    /// <c>BuildTargetPickerActions</c>); 'c' just never routed through it.</para>
    ///
    /// <para>2. Even once an item's own menu was reachable, there was no
    /// way to pick it up from it — "Take" was never contributed to
    /// <c>GetInventoryActions</c> by anything. The only pickup path in the
    /// whole game was the standalone key (G / ,), which only ever reaches
    /// what the player is STANDING ON — not an adjacent tile, which is
    /// exactly what 'c' can reach that the standalone key cannot.</para>
    /// </summary>
    public class InteractKeyPileAndTakeTests
    {
        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();
            foreach (var input in UnityEngine.Object.FindObjectsOfType<InputHandler>())
                UnityEngine.Object.DestroyImmediate(input.gameObject);
            foreach (var menu in UnityEngine.Object.FindObjectsOfType<WorldActionMenuUI>())
                UnityEngine.Object.DestroyImmediate(menu.gameObject);
        }

        private static Entity CreatePlayer(int strength = 16)
        {
            var player = new Entity { BlueprintName = "Player" };
            player.SetTag("Player");
            player.SetTag("Creature");
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Min = 0, Max = 20 };
            player.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            player.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = strength, Min = 0, Max = 40 };
            player.AddPart(new InventoryPart());
            return player;
        }

        /// <summary>A light, loose item — Examinable (universal) + Takeable.</summary>
        private static Entity CreateLooseItem(string id, int weight = 2)
        {
            var item = new Entity { ID = id, BlueprintName = "Bone" };
            item.AddPart(new ExaminablePart());
            item.AddPart(new PhysicsPart { Takeable = true, Weight = weight });
            return item;
        }

        private static InputHandler BuildInputHandler(Entity player, Zone zone)
        {
            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;

            var menuGo = new GameObject("WorldActionMenuUI");
            input.WorldActionMenuUI = menuGo.AddComponent<WorldActionMenuUI>();
            return input;
        }

        private static void SetReturnState(InputHandler input, string value)
        {
            Type enumType = typeof(InputHandler).GetNestedType("InputState", BindingFlags.NonPublic);
            object enumValue = Enum.Parse(enumType, value);
            typeof(InputHandler)
                .GetField("_worldActionMenuReturnState", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(input, enumValue);
        }

        private static string GetInputState(InputHandler input)
            => typeof(InputHandler)
                .GetField("_inputState", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(input).ToString();

        private static List<InventoryAction> GetMenuActions(WorldActionMenuUI menu)
            => (List<InventoryAction>)typeof(WorldActionMenuUI)
                .GetField("_actions", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(menu);

        private static List<Entity> GetPickupItems(PickupUI pickup)
            => (List<Entity>)typeof(PickupUI)
                .GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pickup);

        private static object InvokeNonPublic(object instance, string methodName, params object[] args)
        {
            MethodInfo method = instance.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            return method.Invoke(instance, args);
        }

        private static void ExecuteVisibleCommand(InputHandler input, string command)
        {
            var menu = input.WorldActionMenuUI;
            var action = GetMenuActions(menu).Find(a => a.Command == command);
            Assert.IsNotNull(action, "The current menu must offer " + command);
            // Use the context exposed by the real menu, as HandleWorldActionMenuInput does.
            InvokeNonPublic(input, "ExecuteWorldActionSelection", action,
                menu.SelectedTarget, menu.SelectedCell, menu.SelectedCellIsPile);
        }

        // These four reader assertions concern visible world owners. The old
        // bare entities lacked physical/render parts and the cell was unexplored/unseen;
        // production correctly refuses that context instead of leaking prose.
        private static InputHandler BuildVisibleExamineInput(Entity player, Zone zone)
        {
            var cell = zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            foreach (var owner in cell.Occupants)
            {
                if (owner.GetPart<RenderPart>() == null) owner.AddPart(new RenderPart { Visible = true });
                if (owner.GetPart<PhysicsPart>() == null) owner.AddPart(new PhysicsPart());
            }
            var input = BuildInputHandler(player, zone);
            // Owned by the existing input teardown, never a leaked modal root.
            input.AnnouncementUI = input.gameObject.AddComponent<AnnouncementUI>();
            // A free-reader fixture needs local energy/time, not a published Active manager.
            var turns = (TurnManager)Activator.CreateInstance(typeof(TurnManager),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { false }, null);
            turns.AddEntity(player); turns.ProcessUntilPlayerTurn(); input.TurnManager = turns;
            return input;
        }

        private static string ExamineInReader(InputHandler input)
        {
            var menu = input.WorldActionMenuUI;
            var actions = GetMenuActions(menu);
            int index = actions.FindIndex(a => a.Command == "Examine");
            Assert.GreaterOrEqual(index, 0, "The actual current menu must offer Examine.");
            var action = actions[index]; var target = menu.SelectedTarget;
            var cell = menu.SelectedCell; bool pile = menu.SelectedCellIsPile;
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(input.PlayerEntity);
            int hp = input.PlayerEntity.GetStatValue("Hitpoints"), version = input.CurrentZone.EntityVersion;
            var owners = new List<Entity>(input.CurrentZone.GetReadOnlyEntities());
            InvokeNonPublic(menu, "SelectAction", index);
            InvokeNonPublic(input, "ExecuteWorldActionSelection", action, target, cell, pile);
            var reader = input.AnnouncementUI;
            Assert.IsTrue(reader.IsOpen, "World Examine uses the actual complete reader.");
            Assert.AreEqual("AnnouncementOpen", GetInputState(input));
            var lines = new List<string>();
            for (int page = 0; page < reader.PageCount; page++)
            { Assert.IsTrue(reader.GoToPage(page)); lines.AddRange(reader.VisibleLines); }
            string text = string.Join(" ", lines).Trim();
            reader.Close(); InvokeNonPublic(input, "CloseAnnouncement");
            Assert.AreEqual("Normal", GetInputState(input));
            Assert.IsFalse(reader.IsOpen); Assert.IsFalse(MessageLog.HasPendingAnnouncement);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(input.PlayerEntity));
            Assert.AreEqual(hp, input.PlayerEntity.GetStatValue("Hitpoints"));
            Assert.AreEqual(version, input.CurrentZone.EntityVersion);
            CollectionAssert.AreEqual(owners, input.CurrentZone.GetReadOnlyEntities());
            return text;
        }

        [Test]
        public void PileSummary_ExamineDescribesTheWholeCell()
        {
            var zone = new Zone("PileExamineZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);
            zone.AddEntity(CreateLooseItem("shield"), 11, 10);
            var input = BuildVisibleExamineInput(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);

            Assert.IsTrue(input.WorldActionMenuUI.SelectedCellIsPile);
            string text = ExamineInReader(input);

            Assert.AreEqual(WorldInteractionSystem.DescribeCell(zone.GetCell(11, 10), zone), text);
            StringAssert.Contains("pile", text);
        }

        [Test]
        public void PickedCreatureSharingCellWithScenery_ExamineDescribesTheSelectedOwner()
        {
            var zone = new Zone("CreatureAndSceneryZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var frog = new Entity { ID = "frog-owner", BlueprintName = "GlasspaneFrog" };
            frog.SetTag("Creature");
            frog.AddPart(new ExaminablePart { Text = "A translucent frog rests on the damp bank." });
            var mushroom = new Entity { ID = "mushroom-owner", BlueprintName = "MushroomRing" };
            mushroom.AddPart(new ExaminablePart { Text = "A ring of old mushrooms." });
            zone.AddEntity(frog, 11, 10);
            zone.AddEntity(mushroom, 11, 10);
            var input = BuildVisibleExamineInput(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickCellCommand);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickTargetCommandPrefix + frog.ID);

            Assert.AreSame(frog, input.WorldActionMenuUI.SelectedTarget);
            string text = ExamineInReader(input);

            StringAssert.Contains(frog.GetPart<ExaminablePart>().Text, text,
                "Picking the frog must dispatch its own Examine, even while the cell remains a pile.");
            StringAssert.DoesNotContain(mushroom.GetPart<ExaminablePart>().Text, text);
            Assert.IsFalse(input.WorldActionMenuUI.SelectedCellIsPile,
                "A selected owner's menu is not the pile summary.");
        }

        [Test]
        public void PickedOwner_BackToPickerThenAnotherOwner_KeepsIndividualExamineContext()
        {
            var zone = new Zone("BackToPickerZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var first = CreateLooseItem("first-bone");
            var second = CreateLooseItem("second-bone");
            first.GetPart<ExaminablePart>().Text = "The first bone has a deep crack.";
            second.GetPart<ExaminablePart>().Text = "The second bone is polished smooth.";
            zone.AddEntity(first, 11, 10);
            zone.AddEntity(second, 11, 10);
            var input = BuildVisibleExamineInput(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickCellCommand);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickTargetCommandPrefix + first.ID);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickCellCommand);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickTargetCommandPrefix + second.ID);

            Assert.AreSame(second, input.WorldActionMenuUI.SelectedTarget);
            string text = ExamineInReader(input);

            StringAssert.Contains(second.GetPart<ExaminablePart>().Text, text);
            StringAssert.DoesNotContain(first.GetPart<ExaminablePart>().Text, text);
            Assert.IsFalse(input.WorldActionMenuUI.SelectedCellIsPile);
        }

        [Test]
        public void SingleOwner_ExaminePreservesAuthoredDescriptionWithoutPicker()
        {
            var zone = new Zone("SingleExamineZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var bone = CreateLooseItem("only-bone");
            bone.GetPart<ExaminablePart>().Text = "One weathered bone.";
            zone.AddEntity(bone, 11, 10);
            var input = BuildVisibleExamineInput(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);

            Assert.AreSame(bone, input.WorldActionMenuUI.SelectedTarget);
            Assert.IsFalse(input.WorldActionMenuUI.SelectedCellIsPile);
            string text = ExamineInReader(input);
            StringAssert.Contains(bone.GetPart<ExaminablePart>().Text, text);
        }

        // ════════════════════════════════════════════════════════
        // The pile bug
        // ════════════════════════════════════════════════════════

        [Test]
        public void PileCell_ThroughTheInteractPath_OffersTakeItemsAndExamine()
        {
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);
            zone.AddEntity(CreateLooseItem("shield"), 11, 10);

            var input = BuildInputHandler(player, zone);

            // InteractInDirection is what 'c' actually calls once a
            // direction is resolved — driving it (rather than the
            // downstream OpenWorldActionMenu helper directly) is what makes
            // this test capable of catching a regression in the delegation
            // itself, not just in the helper it delegates to.
            InvokeNonPublic(input, "InteractInDirection", 1, 0);

            Assert.AreEqual("WorldActionMenuOpen", GetInputState(input));
            var commands = GetMenuActions(input.WorldActionMenuUI).ConvertAll(a => a.Command);

            CollectionAssert.Contains(commands, WorldInteractionSystem.ViewPileCommand,
                "a loot pile's whole point is taking from it");
            CollectionAssert.Contains(commands, "Examine");
            CollectionAssert.Contains(commands, WorldInteractionSystem.PickCellCommand,
                "the per-object picker must still be reachable for non-loot");

            foreach (var c in commands)
                StringAssert.DoesNotStartWith(WorldInteractionSystem.PickTargetCommandPrefix, c,
                    "the pile now opens a SUMMARY, not the raw one-row-per-object picker");
        }

        private static (InputHandler input, Entity worker, Entity fixture) SharedWorkplace(bool pantry)
        {
            var factory = new CavesOfOoo.Data.EntityFactory();
            factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
            var zone = new Zone("Overworld.10.10.0");
            var player = CreatePlayer();
            player.AddPart(new PhysicsPart());
            Assert.True(zone.AddEntity(player, 10, 10));
            var worker = factory.CreateEntity(pantry ? "Provisioner" : "Creature");
            worker.SetTag("Faction", "Villagers");
            worker.GetStat("Hitpoints").BaseValue = 20;
            worker.GetPart<ExaminablePart>().Text = "The worker tends this shop.";
            var fixture = factory.CreateEntity("PhysicalObject");
            fixture.GetPart<ExaminablePart>().Text = "This is the work surface.";
            if (pantry)
            {
                fixture.AddPart(new InventoryPart { MaxWeight = 6 });
                fixture.AddPart(new LocalYieldPart { Keeper = worker, KeeperID = worker.ID,
                    Site = zone.ZoneID, X = 11, Y = 10, Goods = "Starapple", StoreOnSite = true });
                worker.AddPart(new ArrivalMealPart { Pantry = fixture, Goods = "Starapple" });
                Assert.True(fixture.GetPart<InventoryPart>().AddObject(factory.CreateEntity("Starapple")));
            }
            else
            {
                fixture.SetTag("Furniture");
                fixture.AddPart(new ProductionBenchPart { MerchantID = "shop", Goods = "LampOil" });
                worker.AddPart(new LocalProducerPart { MerchantID = "shop", Goods = "LampOil" });
            }
            Assert.True(zone.AddEntity(factory.CreateEntity("Grass"), 11, 10));
            Assert.True(zone.AddEntity(fixture, 11, 10));
            Assert.True(zone.AddEntity(worker, 11, 10));
            return (BuildVisibleExamineInput(player, zone), worker, fixture);
        }

        [TestCase(false)] [TestCase(true)]
        public void SharedWorkplaceOpensTheWorkerAndKeepsTheEquipmentReachable(bool pantry)
        {
            var (input, worker, fixture) = SharedWorkplace(pantry);
            var meal = fixture.GetPart<InventoryPart>()?.Objects[0];
            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            var menu = input.WorldActionMenuUI;
            Assert.False(menu.SelectedCellIsPile);
            Assert.AreSame(worker, menu.SelectedTarget);
            Assert.AreEqual(pantry, GetMenuActions(menu).Exists(a => a.Command == "Chat"));
            StringAssert.Contains(worker.GetPart<ExaminablePart>().Text, ExamineInReader(input));

            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickCellCommand);
            ExecuteVisibleCommand(input, WorldInteractionSystem.PickTargetCommandPrefix + fixture.ID);
            Assert.AreSame(fixture, menu.SelectedTarget);
            StringAssert.Contains(fixture.GetPart<ExaminablePart>().Text, ExamineInReader(input));
            if (pantry) Assert.AreSame(fixture, meal.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("loot")] [TestCase("second worker")] [TestCase("dead")]
        [TestCase("unassigned")] [TestCase("other keeper")] [TestCase("container")]
        [TestCase("other product")] [TestCase("other pantry")] [TestCase("reserved")]
        public void SharedWorkplaceKeepsRealChoicesAndUnrelatedOwnersInThePile(string change)
        {
            var (input, worker, fixture) = SharedWorkplace(change is "other keeper" or "other pantry");
            switch (change)
            {
                case "loot": Assert.True(input.CurrentZone.AddEntity(CreateLooseItem("loose"), 11, 10)); break;
                case "second worker": Assert.True(input.CurrentZone.AddEntity(CreatePlayer(), 11, 10)); break;
                case "dead": worker.GetStat("Hitpoints").BaseValue = 0; break;
                case "unassigned": worker.GetPart<LocalProducerPart>().MerchantID = "another shop"; break;
                case "other product": worker.GetPart<LocalProducerPart>().Goods = "LampWick"; break;
                case "other keeper": fixture.GetPart<LocalYieldPart>().Keeper = input.PlayerEntity; break;
                case "other pantry": worker.GetPart<ArrivalMealPart>().Pantry = input.PlayerEntity; break;
                case "reserved": fixture.AddPart(new LocalPorterReservationPart()); break;
                case "container": fixture.AddPart(new ContainerPart()); break;
            }
            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            Assert.True(input.WorldActionMenuUI.SelectedCellIsPile);
            if (change == "loot") Assert.AreEqual(WorldInteractionSystem.ViewPileCommand, GetMenuActions(input.WorldActionMenuUI)[0].Command);
        }

        [TestCase("chair")]
        [TestCase("bed")]
        [TestCase("loose item")]
        [TestCase("hidden speaker")]
        public void InteractWithSeatedResidentKeepsTheFurnitureAccessible(string setup)
        {
            var zone = new Zone("Workshop");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var furniture = new Entity { ID = "seat" };
            if (setup == "bed") furniture.AddPart(new BedPart());
            else furniture.AddPart(new ChairPart());
            furniture.AddPart(new PhysicsPart { Takeable = false });
            zone.AddEntity(furniture, 11, 10);
            var speaker = new Entity { ID = "speaker" };
            speaker.SetTag("Creature");
            speaker.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 10, Max = 10 };
            speaker.AddPart(new PhysicsPart { Takeable = false });
            speaker.AddPart(new RenderPart { Visible = setup != "hidden speaker" });
            speaker.AddPart(new ConversationPart());
            zone.AddEntity(speaker, 11, 10);
            Assert.IsTrue(speaker.ApplyEffect(new SittingEffect(furniture)));
            var cell = zone.GetCell(11, 10);
            cell.Explored = cell.IsVisible = true;
            if (setup == "loose item") zone.AddEntity(CreateLooseItem("dropped load"), 11, 10);
            var input = BuildInputHandler(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);
            var actions = GetMenuActions(input.WorldActionMenuUI).ConvertAll(row => row.Command);
            Assert.That(actions.Contains("Chat"), Is.EqualTo(setup == "chair" || setup == "bed"));
            Assert.That(actions.Contains(WorldInteractionSystem.ViewPileCommand), Is.EqualTo(setup == "loose item"));
            if (setup == "hidden speaker")
            {
                // Only the chair is disclosed. A picker just for a hidden resident
                // would give away the extra occupant and expose their name.
                Assert.AreSame(furniture, input.WorldActionMenuUI.SelectedTarget);
                Assert.False(input.WorldActionMenuUI.SelectedCellIsPile);
                CollectionAssert.Contains(actions, "Disabled:occupied");
                CollectionAssert.DoesNotContain(actions, WorldInteractionSystem.PickCellCommand);
                var visible = WorldInteractionSystem.BuildTargetPickerActions(cell, player);
                Assert.AreEqual(1, visible.Count);
                Assert.AreEqual(WorldInteractionSystem.PickTargetCommandPrefix + furniture.ID, visible[0].Command);
            }
            else CollectionAssert.Contains(actions, WorldInteractionSystem.PickCellCommand);
        }

        [Test]
        public void PileSummary_LeadsWithTakeItems_AndCountsThem()
        {
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);
            zone.AddEntity(CreateLooseItem("shield"), 11, 10);
            zone.AddEntity(CreateLooseItem("helm"), 11, 10);

            var rows = WorldInteractionSystem.BuildPileSummaryActions(zone.GetCell(11, 10), player);

            Assert.AreEqual(WorldInteractionSystem.ViewPileCommand, rows[0].Command,
                "taking is the first thing offered");
            StringAssert.Contains("3", rows[0].Display, "the row states how many items are there");
            Assert.AreEqual(WorldInteractionSystem.PickCellCommand, rows[rows.Count - 1].Command,
                "'everything here' sorts last");
        }

        [Test]
        public void APileOfScenery_OffersNoTakeRow()
        {
            // Counter-check on the take row's gate: two non-takeable things
            // sharing a cell is still a "pile" by IsPileCell's count, but
            // offering an empty pickup list would be a dead end.
            var zone = new Zone("SceneryZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            foreach (var id in new[] { "rockA", "rockB" })
            {
                var rock = new Entity { ID = id, BlueprintName = "Rock" };
                rock.AddPart(new ExaminablePart());
                rock.AddPart(new PhysicsPart { Takeable = false, Solid = true });
                zone.AddEntity(rock, 11, 10);
            }

            var rows = WorldInteractionSystem.BuildPileSummaryActions(zone.GetCell(11, 10), player);
            CollectionAssert.DoesNotContain(rows.ConvertAll(a => a.Command),
                WorldInteractionSystem.ViewPileCommand);
            CollectionAssert.Contains(rows.ConvertAll(a => a.Command), "Examine");
        }

        // ════════════════════════════════════════════════════════
        // "take items" → the persistent list
        // ════════════════════════════════════════════════════════

        [Test]
        public void ChoosingTakeItems_OpensThePickupList()
        {
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);
            zone.AddEntity(CreateLooseItem("shield"), 11, 10);
            var cell = zone.GetCell(11, 10);

            var input = BuildInputHandler(player, zone);
            var pickupGo = new GameObject("PickupUI");
            input.PickupUI = pickupGo.AddComponent<PickupUI>();

            var viewPile = new InventoryAction("ViewPile", "take items (2)",
                WorldInteractionSystem.ViewPileCommand, 'g', 40);
            InvokeNonPublic(input, "ExecuteWorldActionSelection",
                viewPile, WorldInteractionSystem.ResolveTarget(cell), cell, true);

            Assert.AreEqual("PickupOpen", GetInputState(input));
            Assert.IsTrue(input.PickupUI.IsOpen, "the pickup list must be showing");
        }

        [Test]
        public void TakingOneItemFromTheList_LeavesTheListOpenWithTheRest()
        {
            // The actual reported complaint: the list must NOT close after
            // each pickup. PickupUI already implements this loop; this pins
            // it so the pile flow's reliance on it cannot silently break.
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var sword = CreateLooseItem("sword");
            var shield = CreateLooseItem("shield");
            zone.AddEntity(sword, 11, 10);
            zone.AddEntity(shield, 11, 10);

            var pickupGo = new GameObject("PickupUI");
            var pickup = pickupGo.AddComponent<PickupUI>();
            pickup.PlayerEntity = player;
            pickup.CurrentZone = zone;
            pickup.Open(new List<Entity> { sword, shield });

            InvokeNonPublic(pickup, "PickupItem", 0);

            Assert.IsTrue(pickup.IsOpen, "the list stays open after taking one item");
            Assert.AreEqual(1, GetPickupItems(pickup).Count, "the taken item leaves the list");
            Assert.IsTrue(pickup.PickedUpAny);

            UnityEngine.Object.DestroyImmediate(pickupGo);
        }

        [Test]
        public void TakingTheLastItem_ClosesTheList()
        {
            // Counter-check to the above — "stays open" must not mean
            // "never closes", or the player is stuck on an empty list.
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var sword = CreateLooseItem("sword");
            zone.AddEntity(sword, 11, 10);

            var pickupGo = new GameObject("PickupUI");
            var pickup = pickupGo.AddComponent<PickupUI>();
            pickup.PlayerEntity = player;
            pickup.CurrentZone = zone;
            pickup.Open(new List<Entity> { sword });

            InvokeNonPublic(pickup, "PickupItem", 0);

            Assert.IsFalse(pickup.IsOpen, "an emptied list closes itself");

            UnityEngine.Object.DestroyImmediate(pickupGo);
        }

        [Test]
        public void EverythingHere_FromTheSummary_OpensThePerObjectPicker()
        {
            // The "<< everything here" row must reach the per-object picker.
            // It previously routed back through OpenWorldActionMenu, which
            // on a pile cell now opens the SUMMARY — i.e. the very menu the
            // row was selected from, making it a no-op.
            var zone = new Zone("PileZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);
            zone.AddEntity(CreateLooseItem("shield"), 11, 10);
            var cell = zone.GetCell(11, 10);

            var input = BuildInputHandler(player, zone);
            var back = new InventoryAction("PickCell", "<< everything here",
                WorldInteractionSystem.PickCellCommand, '\0', -1);
            InvokeNonPublic(input, "ExecuteWorldActionSelection",
                back, WorldInteractionSystem.ResolveTarget(cell), cell, true);

            Assert.AreEqual("WorldActionMenuOpen", GetInputState(input));
            var commands = GetMenuActions(input.WorldActionMenuUI).ConvertAll(a => a.Command);
            Assert.AreEqual(2, commands.Count, "one row per object in the cell");
            foreach (var c in commands)
                StringAssert.StartsWith(WorldInteractionSystem.PickTargetCommandPrefix, c,
                    "'everything here' must open the per-object picker");
        }

        [Test]
        public void SingleItemCell_ThroughTheInteractPath_OpensThatItemsOwnMenuDirectly()
        {
            // Counter-check: the pile picker must NOT engage for an
            // ordinary single-item cell — that would be a menu full of
            // useless "which of the one thing?" indirection.
            var zone = new Zone("SingleZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(CreateLooseItem("sword"), 11, 10);

            var input = BuildInputHandler(player, zone);
            InvokeNonPublic(input, "InteractInDirection", 1, 0);

            Assert.AreEqual("WorldActionMenuOpen", GetInputState(input));
            var actions = GetMenuActions(input.WorldActionMenuUI);
            foreach (var a in actions)
                StringAssert.DoesNotStartWith(WorldInteractionSystem.PickTargetCommandPrefix, a.Command,
                    "a single item must not show picker indirection");
            CollectionAssert.Contains(actions.ConvertAll(a => a.Command), "Examine");
        }

        // ════════════════════════════════════════════════════════
        // The missing "Take" row
        // ════════════════════════════════════════════════════════

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void SingleStackCanBeTakenDeliberatelyFromTheWorld(bool interact, bool roomForAll)
        {
            var zone = new Zone("Cinderhold ground pickup");
            var player = CreatePlayer();
            player.AddPart(new PhysicsPart());
            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = roomForAll ? 4 : 3;
            Assert.True(zone.AddEntity(player, 10, 10));
            var food = CreateLooseItem("two rations");
            food.BlueprintName = "DriedMeat";
            food.AddPart(new StackerPart { StackCount = 2 });
            int x = interact ? 11 : 10;
            Assert.True(zone.AddEntity(food, x, 10));
            var cell = zone.GetCell(x, 10);
            cell.IsVisible = cell.Explored = true;
            if (!interact) food.AddPart(new RenderPart { Visible = true });
            var input = BuildVisibleExamineInput(player, zone);
            input.PickupUI = input.gameObject.AddComponent<PickupUI>();
            int before = input.TurnManager.TickCount;
            if (interact)
            {
                InvokeNonPublic(input, "InteractInDirection", 1, 0);
                var actions = GetMenuActions(input.WorldActionMenuUI);
                Assert.True(actions.Exists(a => a.Command == "Take"));
                var one = actions.Find(a => a.Display.StartsWith("take one", StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(one, "Taking one ration is an explicit choice at the loose stack.");
                ExecuteVisibleCommand(input, one.Command);
                Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
                Assert.AreSame(cell, zone.GetEntityCell(food));
                Assert.AreEqual(2, pack.GetCarriedWeight());
                Assert.Greater(input.TurnManager.TickCount, before);
            }
            else
            {
                InvokeNonPublic(input, "TryPickupItem");
                if (roomForAll)
                {
                    CollectionAssert.Contains(pack.Objects, food);
                    Assert.AreEqual(4, pack.GetCarriedWeight());
                    Assert.False(input.PickupUI.IsOpen);
                    Assert.Greater(input.TurnManager.TickCount, before);
                }
                else
                {
                    Assert.True(input.PickupUI.IsOpen, "Offer the quantity choice when the stack is alone underfoot.");
                    CollectionAssert.Contains(GetPickupItems(input.PickupUI), food);
                    Assert.AreEqual(0, pack.GetCarriedWeight());
                    Assert.AreEqual(before, input.TurnManager.TickCount);
                }
            }
        }

        [TestCase(false, "take")]
        [TestCase(true, "take")]
        [TestCase(true, "cancel")]
        [TestCase(false, "changed load")]
        public void PickupKeyboardTakesOneAndPaysOnlyWhenTheVisitSucceeds(bool inContainer, string outcome)
        {
            var devices = new InputTestFixture();
            devices.Setup();
            try
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                var zone = new Zone("Take one input");
                var player = CreatePlayer();
                player.AddPart(new PhysicsPart());
                Assert.True(zone.AddEntity(player, 10, 10));
                var pack = player.GetPart<InventoryPart>();
                pack.MaxWeight = 3;
                var food = CreateLooseItem("input-two-rations");
                food.BlueprintName = "DriedMeat";
                food.AddPart(new StackerPart { StackCount = 2 });
                food.AddPart(new RenderPart { DisplayName = "dried meat", Visible = true });
                var other = CreateLooseItem("input-other-loot", 1);
                other.AddPart(new RenderPart { DisplayName = "other loot", Visible = true });
                Entity container = null;
                if (inContainer)
                {
                    container = new Entity { ID = "input-crate", BlueprintName = "TestCrate" };
                    container.AddPart(new PhysicsPart { Takeable = false });
                    container.AddPart(new ContainerPart());
                    Assert.True(zone.AddEntity(container, 11, 10));
                    Assert.True(container.GetPart<ContainerPart>().AddItem(food));
                    Assert.True(container.GetPart<ContainerPart>().AddItem(other));
                }
                else
                {
                    Assert.True(zone.AddEntity(food, 10, 10));
                    Assert.True(zone.AddEntity(other, 10, 10));
                    zone.GetCell(10, 10).IsVisible = zone.GetCell(10, 10).Explored = true;
                }

                var input = BuildVisibleExamineInput(player, zone);
                input.PickupUI = input.gameObject.AddComponent<PickupUI>();
                var clock = input.TurnManager;
                int tick = clock.TickCount, energy = clock.GetEnergy(player);
                if (inContainer)
                {
                    Assert.True(container.GetPart<RenderPart>()?.Visible == true);
                    Assert.True(zone.GetCell(11, 10).IsVisible);
                    InvokeNonPublic(input, "InteractInDirection", 1, 0);
                    ExecuteVisibleCommand(input, "OpenContainer");
                }
                else InvokeNonPublic(input, "TryPickupItem");

                Assert.AreEqual("PickupOpen", GetInputState(input));
                Assert.True(input.PickupUI.IsOpen);
                CollectionAssert.Contains(GetPickupItems(input.PickupUI), food);
                // Storage groups by category; its first row is not necessarily
                // the first entity inserted into the contents list.
                for (int row = 0; row < GetPickupItems(input.PickupUI).Count
                    && input.PickupUI.SelectedDecisionDetails()?.Contains("dried meat") != true; row++)
                    Press(Key.DownArrow);
                StringAssert.Contains("dried meat", input.PickupUI.SelectedDecisionDetails());
                Assert.AreEqual(tick, clock.TickCount, "Opening the picker is free.");

                if (outcome == "changed load") pack.MaxWeight = 1;
                Press(outcome == "cancel" ? Key.Escape : Key.Digit1);
                if (outcome == "take")
                {
                    Assert.False(input.PickupUI.IsOpen, "A partial take ends the visit before another take can share its action.");
                    Assert.AreEqual("Normal", GetInputState(input));
                    Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
                    Assert.AreEqual(1, pack.Objects.Count);
                    var taken = pack.Objects[0];
                    Assert.AreNotSame(food, taken);
                    Assert.AreEqual("DriedMeat", taken.BlueprintName);
                    Assert.AreEqual(1, taken.GetPart<StackerPart>().StackCount);
                    Assert.AreSame(player, taken.GetPart<PhysicsPart>().InInventory);
                    Assert.AreEqual(2, pack.GetCarriedWeight());
                    Assert.Greater(clock.TickCount, tick);
                    Assert.AreEqual(TurnManager.ActionThreshold,
                        energy - clock.GetEnergy(player) + (clock.TickCount - tick) * player.GetStatValue("Speed"),
                        "The input/close path pays exactly one normal action.");
                }
                else
                {
                    Assert.AreEqual(2, food.GetPart<StackerPart>().StackCount);
                    Assert.IsEmpty(pack.Objects);
                    Assert.AreEqual(tick, clock.TickCount);
                    Assert.AreEqual(energy, clock.GetEnergy(player));
                    if (outcome == "changed load")
                    {
                        Assert.True(input.PickupUI.IsOpen, "A refusal leaves the picker available.");
                        StringAssert.Contains("can't take one", input.PickupUI.SelectedDecisionDetails());
                        Press(Key.Escape);
                    }
                    Assert.False(input.PickupUI.IsOpen);
                    Assert.AreEqual("Normal", GetInputState(input));
                    Assert.AreEqual(tick, clock.TickCount, "Closing an unpaid visit is free.");
                    Assert.AreEqual(energy, clock.GetEnergy(player));
                }

                if (inContainer)
                {
                    CollectionAssert.Contains(container.GetPart<ContainerPart>().Contents, food);
                    CollectionAssert.Contains(container.GetPart<ContainerPart>().Contents, other);
                    Assert.AreSame(container, food.GetPart<PhysicsPart>().InInventory);
                }
                else
                {
                    Assert.AreSame(zone.GetCell(10, 10), zone.GetEntityCell(food));
                    Assert.AreSame(zone.GetCell(10, 10), zone.GetEntityCell(other));
                }

                void Press(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    InputSystem.Update();
                    InvokeNonPublic(input, "HandlePickupInput");
                }
            }
            finally { devices.TearDown(); }
        }

        [TestCase(false, 3, 2, false)]
        [TestCase(true, 3, 2, false)]
        [TestCase(false, 4, 2, false)]
        [TestCase(true, 1, 2, false)]
        [TestCase(false, 1, 1, false)]
        [TestCase(true, 3, 2, true)]
        public void PickupInfoAgreesWithTheWholeLoadAndOffersOnlyAnAvailableSingleUnit(
            bool inContainer, int freeWeight, int quantity, bool protectedStock)
        {
            var zone = new Zone("Pickup reader limit test");
            var player = CreatePlayer();
            player.AddPart(new PhysicsPart());
            Assert.True(zone.AddEntity(player, 10, 10));
            var pack = player.GetPart<InventoryPart>();
            var ballast = CreateLooseItem("reader-test-ballast", 19);
            Assert.True(pack.AddObject(ballast));
            Assert.AreEqual(19, pack.GetCarriedWeight());
            pack.MaxWeight = 19 + freeWeight;
            var food = CreateLooseItem("reader-two-rations");
            food.BlueprintName = "DriedMeat";
            food.AddPart(new RenderPart { DisplayName = "dried meat", Visible = true });
            food.AddPart(new StackerPart { StackCount = quantity });
            if (protectedStock) food.SetTag("QuestItem");

            Entity crate = null;
            if (inContainer)
            {
                crate = new Entity { ID = "reader-test-crate", BlueprintName = "TestCrate" };
                crate.AddPart(new ExaminablePart());
                crate.AddPart(new PhysicsPart { Takeable = false });
                crate.AddPart(new ContainerPart());
                Assert.True(zone.AddEntity(crate, 11, 10));
                Assert.True(crate.GetPart<ContainerPart>().AddItem(food));
            }
            else
            {
                Assert.True(zone.AddEntity(food, 10, 10));
                zone.GetCell(10, 10).IsVisible = zone.GetCell(10, 10).Explored = true;
            }

            var input = BuildVisibleExamineInput(player, zone);
            input.PickupUI = input.gameObject.AddComponent<PickupUI>();
            if (inContainer)
            {
                InvokeNonPublic(input, "InteractInDirection", 1, 0);
                ExecuteVisibleCommand(input, "OpenContainer");
            }
            else InvokeNonPublic(input, "OpenPickup", new List<Entity> { food });
            Assert.AreEqual("PickupOpen", GetInputState(input));
            bool overLimit = 2 * quantity > freeWeight;
            bool canTakeOne = (bool)InvokeNonPublic(input.PickupUI, "CanTakeOneSelected");
            Assert.AreEqual(quantity > 1 && freeWeight >= 2 && !protectedStock, canTakeOne);

            var clock = input.TurnManager;
            int tick = clock.TickCount, energy = clock.GetEnergy(player);
            InvokeNonPublic(input, "OpenPickupDetailsReader");
            var reader = input.AnnouncementUI;
            Assert.True(reader.IsOpen);
            var lines = new List<string>();
            for (int page = 0; page < reader.PageCount; page++)
            {
                Assert.True(reader.GoToPage(page));
                lines.AddRange(reader.VisibleLines);
            }
            string text = string.Join(" ", lines);
            Assert.That(text, Does.Contain("dried meat").IgnoreCase);
            Assert.That(text, Does.Contain("Total weight: " + 2 * quantity).IgnoreCase);
            Assert.AreEqual(overLimit, text.IndexOf("hard capacity", StringComparison.OrdinalIgnoreCase) >= 0, text);
            if (overLimit) Assert.That(text, Does.Not.Contain("You can carry this item").IgnoreCase);
            Assert.AreEqual(overLimit && canTakeOne, text.IndexOf("Take one", StringComparison.OrdinalIgnoreCase) >= 0, text);

            reader.Close();
            InvokeNonPublic(input, "CloseAnnouncement");
            Assert.AreEqual("PickupOpen", GetInputState(input));
            Assert.True(input.PickupUI.IsOpen);
            Assert.AreEqual(tick, clock.TickCount);
            Assert.AreEqual(energy, clock.GetEnergy(player));
            Assert.AreEqual(19, pack.GetCarriedWeight());
            Assert.AreEqual(quantity, food.GetPart<StackerPart>().StackCount);
            Assert.AreSame(crate, food.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void ALooseTakeableItem_OffersTake()
        {
            var item = CreateLooseItem("bone");
            var actions = WorldInteractionSystem.GatherActions(item, CreatePlayer());
            CollectionAssert.Contains(actions.ConvertAll(a => a.Command), "Take");
        }

        [Test]
        public void AnAlreadyCarriedItem_DoesNotOfferTakeAgain()
        {
            var item = CreateLooseItem("bone");
            item.GetPart<PhysicsPart>().InInventory = CreatePlayer();
            var actions = WorldInteractionSystem.GatherActions(item, CreatePlayer());
            CollectionAssert.DoesNotContain(actions.ConvertAll(a => a.Command), "Take");
        }

        [Test]
        public void ANonTakeableObject_NeverOffersTake()
        {
            // Counter-check on the gate itself: Takeable=false (a wall, a
            // hedge, a haulable millstone) must never show Take, regardless
            // of what else is going on.
            var wall = new Entity { ID = "wall", BlueprintName = "Wall" };
            wall.AddPart(new PhysicsPart { Takeable = false, Solid = true });
            var actions = WorldInteractionSystem.GatherActions(wall, CreatePlayer());
            CollectionAssert.DoesNotContain(actions.ConvertAll(a => a.Command), "Take");
        }

        [Test]
        public void SelectingTake_ActuallyPicksTheItemUp_AndReturnsToTheOriginatingState()
        {
            var zone = new Zone("TakeZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            var item = CreateLooseItem("bone");
            zone.AddEntity(item, 11, 10);
            var cell = zone.GetCell(11, 10);

            var input = BuildInputHandler(player, zone);
            SetReturnState(input, "Normal");

            // ExecuteWorldActionSelection's Take branch ends the turn
            // (EndTurnAndProcess -> TurnManager.EndTurn), so this fixture
            // needs a real TurnManager — the same requirement
            // InputHandlerLookModeTests documents for any path that spends
            // a turn.
            var turnManager = new TurnManager();
            turnManager.AddEntity(player);
            turnManager.ProcessUntilPlayerTurn();
            input.TurnManager = turnManager;

            var actions = WorldInteractionSystem.GatherActions(item, player);
            var take = actions.Find(a => a.Command == "Take");
            Assert.IsNotNull(take, "precondition: the fixture must offer Take");

            InvokeNonPublic(input, "ExecuteWorldActionSelection", take, item, cell, false);

            var inventory = player.GetPart<InventoryPart>();
            CollectionAssert.Contains(inventory.Objects, item, "the item must actually be in the player's inventory");
            Assert.AreEqual("Normal", GetInputState(input),
                "Take must return to the state the interact key came from");
        }
    }
}

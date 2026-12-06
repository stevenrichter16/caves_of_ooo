using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    /// <summary>F1's actual inventory reader must carry the selected owner without losing
    /// its decision prose or pretending a recipe/container preview is one examined item.</summary>
    public sealed class InventoryDetailsPresentationTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        HotbarSaveFixture scope;
        readonly List<GameObject> hosts = new List<GameObject>();
        EntityFactory factory;
        Entity player;
        Zone zone;
        InputHandler input;
        TurnManager turns;
        InventoryUI UI => input.InventoryUI;
        InventoryPart Pack => player.GetPart<InventoryPart>();

        sealed class DescriptionCallback : IItemEnhancement
        {
            public override string Name => "InventoryDetailsPresentationCallback";
            public Action Callback;
            public int Calls;
            public override string GetEffectDescription()
            {
                if (Calls++ == 0) Callback?.Invoke();
                return "A selected-item enhancement note.";
            }
        }

        [SetUp] public void Setup()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = new EntityFactory();
            factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
            player = factory.CreateEntity("Player");
            zone = new Zone("Overworld.2.6.0"); zone.AddEntity(player, 10, 10);
            zone.GetCell(10, 10).Explored = zone.GetCell(10, 10).IsVisible = true;
            turns = new TurnManager(); turns.AddEntity(player); turns.ProcessUntilPlayerTurn();
            input = Make<InputHandler>(); input.PlayerEntity = player; input.CurrentZone = zone; input.TurnManager = turns;
            input.InventoryUI = Make<InventoryUI>(); UI.PlayerEntity = player; UI.CurrentZone = zone; UI.EntityFactory = factory;
            input.AnnouncementUI = Make<AnnouncementUI>();
            MessageLog.Clear();
        }

        [TearDown] public void Cleanup()
        {
            for (int i = hosts.Count - 1; i >= 0; i--) if (hosts[i] != null) Object.DestroyImmediate(hosts[i]);
            hosts.Clear(); scope?.Dispose();
        }

        [TestCase("HealingTonic", false)] [TestCase("HealingTonic", true)]
        [TestCase("Dagger", false)] [TestCase("Dagger", true)]
        [TestCase("FireClay", false)] [TestCase("FireClay", true)]
        [TestCase("DriedMeat", false)] [TestCase("DriedMeat", true)]
        public void SelectedItemReaderPreservesDecisionProseAndSuppliesExactSubject(string blueprint, bool popup)
        {
            var item = Select(blueprint, popup);
            string before = UI.SelectedDecisionDetails(); Assert.IsNotEmpty(before);
            int energy = turns.GetEnergy(player), tick = turns.TickCount, quantity = item.GetPart<StackerPart>().StackCount;
            Call(input, "OpenInventoryDetailsReader");
            AssertDocument(item, before);
            Assert.True(Pack.Contains(item)); Assert.AreEqual(quantity, item.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(energy, turns.GetEnergy(player)); Assert.AreEqual(tick, turns.TickCount);
            input.AnnouncementUI.Close(); Call(input, "CloseAnnouncement");
            Assert.AreEqual("InventoryOpen", State); Assert.True(UI.IsOpen);
            Assert.AreEqual(before, UI.SelectedDecisionDetails(), "Closing the reader preserves the same inventory selection.");
        }

        [TestCase("FireClay", "Smother flames", "Morrowfast's bell")]
        [TestCase("SilverSand", "oil or ice", "Enemies can use that footing")]
        [TestCase("SalvagedTimber", "Jam mechanism", "fallen frame salvage")]
        [TestCase("KnotflaxCord", "snare", "companions can be caught")]
        [TestCase("WardOil", "watch lantern", "Ask the settlement elder")]
        public void CommonMaterialsShareACompactFirstReadAndKeepTheFullInstructions(string blueprint, string use, string detail)
        {
            var item = Select(blueprint, false);
            int tick = turns.TickCount;
            var source = ExamineDocumentBuilder.BuildInventory(item, player);
            var pack = UI.SelectedDecisionPresentation(out _);
            var overview = source.Sections.Single(section => section.Heading == "Field uses");
            Assert.That(overview.Text, Does.Contain(use).IgnoreCase);
            Assert.That(overview.Text, Does.Not.Contain(detail));
            Assert.That(overview.Text.Split('\n').Length, Is.LessThanOrEqualTo(3));
            Assert.That(pack.Sections.Single(section => section.Heading == "Field uses").Text, Is.EqualTo(overview.Text));
            var notes = pack.Sections.Single(section => section.Heading == "Field use notes");
            Assert.That(notes.DetailsOnly, Is.True);
            Assert.That(notes.Text, Does.Contain(detail));
            Assert.That(source.Sections.Single(section => section.Heading == "Description").DetailsOnly, Is.True);
            Assert.That(pack.Sections.Single(section => section.Heading == "Handling").DetailsOnly, Is.True);
            Assert.That(pack.Sections.Any(section => section.Heading == "Decision details"), Is.False);
            Assert.That(turns.TickCount, Is.EqualTo(tick));
            Assert.That(Pack.Contains(item), Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FireClayInfoOffersTheOneMeasureFlaskOnlyWhenTheSelectedClaySupportsIt(bool canFireTonicFlask)
        {
            var clay = Select("FireClay", false);
            if (!canFireTonicFlask)
            {
                clay.GetPart<PreparationRecipePart>().RecipeIds = "make_clay_flask";
                clay.GetPart<StackerPart>().MaxStack = 1;
                var otherClay = factory.CreateEntity("FireClay");
                Assert.True(Pack.AddObject(otherClay));
                Assert.True(Pack.Contains(otherClay));
            }

            Call(input, "OpenInventoryDetailsReader");
            AssertDocument(clay, null);
            var document = input.AnnouncementUI.Document;
            var overview = document.Sections.Single(section => section.Heading == "Field uses");
            Assert.False(overview.DetailsOnly);
            if (canFireTonicFlask)
                StringAssert.StartsWith("At a working forge, one fire clay makes an empty tonic flask.", overview.Text);
            else
                StringAssert.DoesNotContain("tonic flask", overview.Text);
            StringAssert.Contains("without adding wetness", overview.Text);
            StringAssert.Contains("well linings or batch pans", overview.Text);
            StringAssert.Contains("settlement oven", overview.Text);
            var notes = document.Sections.Single(section => section.Heading == "Field use notes");
            StringAssert.Contains("Exposed fire-clay seams provide finite supplies.", notes.Text);
        }

        [TestCase("OvenBuildersGuide", "oven builder's guide")]
        [TestCase("WellMaintenanceManual", "well maintenance manual")]
        public void MaterialOverviewReadsGuideAvailabilityAtTheTimeOfInspection(string guideBlueprint, string guideName)
        {
            var material = Select(guideBlueprint == "OvenBuildersGuide" ? "FireClay" : "SilverSand", false);
            string Read() => ExamineDocumentBuilder.BuildInventory(material, player).Sections
                .Single(section => section.Heading == "Field uses").Text;
            Assert.That(Read(), Does.Contain("Missing " + guideName).IgnoreCase);
            var guide = factory.CreateEntity(guideBlueprint);
            Assert.That(Pack.AddObject(guide), Is.True);
            Assert.That(Read(), Does.Contain("You have the " + guideName).IgnoreCase);
            Assert.That(Read(), Does.Not.Contain("missing").IgnoreCase);
        }

        [Test]
        public void LooseMaterialKeepsItsAuthoredFunctionalClueBeforePickup()
        {
            var clay = factory.CreateEntity("FireClay");
            Assert.That(zone.AddEntity(clay, 11, 10), Is.True);
            var at = zone.GetCell(11, 10);
            at.IsVisible = at.Explored = true;
            var document = ExamineDocumentBuilder.BuildWorld(clay, zone, at, player);
            var clue = document.Sections.Single(section => section.Heading == "Description");
            Assert.That(clue.DetailsOnly, Is.False);
            Assert.That(clue.Text, Does.Contain("cracked batch pans"));
            Assert.That(document.Sections.Any(section => section.Heading == "Field uses"), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RawPerchDetailsKeepEatingFactsAndShowOneSeparateCookingGuide(bool popup)
        {
            const string noFire = "No usable fire within reach";
            var fish = Select("LakePerch", popup);
            int tick = turns.TickCount;
            int energy = turns.GetEnergy(player);
            int quantity = fish.GetPart<StackerPart>().StackCount;

            var document = UI.SelectedDecisionPresentation(out string preview);
            Assert.NotNull(document);
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(document));
            StringAssert.Contains("Eat one unit.", preview);
            var decision = document.Sections.Single(section => section.Heading == "Decision details");
            StringAssert.Contains("Eat one unit.", decision.Text);
            StringAssert.Contains("Heals 2d4 HP.", decision.Text);
            StringAssert.DoesNotContain(noFire, decision.Text);
            var guides = document.Sections.Where(section => section.Heading == UseGuides.Heading).ToArray();
            Assert.That(guides, Has.Length.EqualTo(1));
            StringAssert.Contains(noFire, guides[0].Text);
            StringAssert.Contains(noFire, guides[0].OverviewText);
            Assert.That(guides[0].Text.Split('\n').Last(), Is.EqualTo(noFire + "."));
            StringAssert.DoesNotContain("burning object", guides[0].Text);
            Assert.That(document.Sections.Single(section => section.Heading == "Use notes").DetailsOnly, Is.True);
            var description = document.Sections.Single(section => section.Heading == "Description");
            Assert.That(description.DetailsOnly, Is.True);
            Assert.That(description.Text, Does.Contain("Green-barred"));
            Assert.That(document.Sections.Single(section => section.Heading == "Handling").DetailsOnly, Is.True);
            Assert.AreEqual(1, document.ToPlainText().Split(new[] { noFire }, StringSplitOptions.None).Length - 1);

            Call(input, "OpenInventoryDetailsReader");
            AssertDocument(fish, null);
            StringAssert.Contains(noFire, input.AnnouncementUI.Document.Sections.Single(section => section.Heading == UseGuides.Heading).Text);
            Assert.That(string.Join(" ", input.AnnouncementUI.VisibleLines), Does.Contain(noFire));
            Assert.That(input.AnnouncementUI.Document.Sections.Single(section => section.Heading == "Description").Text, Is.EqualTo(description.Text));
            Assert.True(Pack.Contains(fish));
            Assert.AreEqual(quantity, fish.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(player));
        }

        [Test]
        public void CookedFoodShowsHealingAndPreservesItsDescriptionWithoutARecipe()
        {
            var roast = Select("RoastedLakePerch", false);
            var document = UI.SelectedDecisionPresentation(out _);
            Assert.That(document.Sections.First().OverviewText, Does.Contain("Heals 2d4+2 HP."));
            Assert.That(document.Sections.Any(section => section.Heading == UseGuides.Heading), Is.False);
            var description = document.Sections.Single(section => section.Heading == "Description");
            Assert.That(description.DetailsOnly, Is.True);
            Assert.That(description.Text, Is.EqualTo(roast.GetPart<ExaminablePart>().Text));
        }

        [TestCase(true, "refreshes")] [TestCase(false, "replaces")]
        public void APreparedMealKeepsTheImmediateMealChangeInTheOverview(bool sameMeal, string change)
        {
            var item = Select("ToastedEmberwheat", false);
            var food = item.GetPart<FoodPart>();
            var current = new PreparedMealEffect(sameMeal ? food.MealStat : "DV", sameMeal ? food.MealBonus : 1, 23);
            Assert.True(player.ApplyEffect(current));
            var document = UI.SelectedDecisionPresentation(out _);
            Assert.That(document.Sections.First().OverviewText, Does.Contain(change + " your current meal"));
            Assert.That(document.Sections.First().OverviewText, Does.Not.Contain("HP missing"));
            Assert.That(document.Sections.Single(section => section.Heading == "Health and meals").DetailsOnly, Is.True);
            Assert.That(player.GetEffect<PreparedMealEffect>(), Is.SameAs(current));
        }

        [TestCase("CampPumpIntake", "working hand pump", "doors, stairs and wells")]
        [TestCase("Scraper", "choose Scrape", "settling tray")]
        public void PackToolsCaptureBriefInstructionsAndKeepLongerRulesInDetails(string blueprint,
            string instruction, string optionalRule)
        {
            var item = Select(blueprint, false);
            var document = UI.SelectedDecisionPresentation(out string text);
            Assert.That(ExamineDocumentBuilder.IsCurrentSubject(document), Is.True);
            Assert.That(document.BlueprintName, Is.EqualTo(item.BlueprintName));
            Assert.That(text, Does.Contain(optionalRule));
            Assert.That(document.Sections.Single(section => section.Heading == UseGuides.Heading).OverviewText,
                Does.Contain(instruction).And.Not.Contain(optionalRule));
            Assert.That(document.Sections.Single(section => section.Heading == "Use notes").DetailsOnly, Is.True);
            Assert.That(document.Sections.Single(section => section.Heading == "Description").DetailsOnly, Is.True);

            Call(input, "OpenInventoryDetailsReader");
            var full = input.AnnouncementUI.Document;
            Assert.That(full.HasDetails, Is.False, "F1 opens the complete reader in one action");
            Assert.That(full.Sections.Single(section => section.Heading == "Use notes").Text, Does.Contain(optionalRule));
            Assert.That(full.Sections.Any(section => section.Heading == "Handling"), Is.True);
        }

        [Test] public void KeyboardF1DispatchesTheRealInventoryRouteWithItemIdentity()
        {
            var item = Select("HealingTonic", false); var devices = new InputTestFixture(); devices.Setup();
            try
            {
                var keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1)); InputSystem.Update();
                Call(input, "UpdateInput");
                AssertDocument(item, null);
            }
            finally { devices.TearDown(); }
        }

        [Test] public void EquippedSelectionKeepsItsActualOwnershipAndDecisionComparison()
        {
            var item = Select("Dagger", false);
            Assert.True(Pack.EquipToBodyPart(item, player.GetPart<Body>().GetParts().Find(part => part.Type == "Hand")));
            UI.Open();
            var slots = (List<InventoryScreenData.EquipmentSlot>)Field(UI, "_equipSlots");
            int index = slots.FindIndex(slot => slot.EquippedItem == item); Assert.GreaterOrEqual(index, 0);
            Set(UI, "_equipCursorIndex", index);
            string before = UI.SelectedDecisionDetails();
            Call(input, "OpenInventoryDetailsReader"); AssertDocument(item, before);
            Assert.AreSame(player, item.GetPart<PhysicsPart>().Equipped);
        }

        [TestCase(false)] [TestCase(true)]
        public void TorchKeyboardF1IncludesLiveFuelForStowedAndHeldSelection(bool held)
        {
            var item = Select("Torch", false);
            item.GetPart<FuelPart>().FuelMass = 12.5f;
            if (held)
            {
                Assert.True(Pack.EquipToBodyPart(item, player.GetPart<Body>().GetParts().Find(part => part.Type == "Hand")));
                UI.Open();
                var slots = (List<InventoryScreenData.EquipmentSlot>)Field(UI, "_equipSlots");
                int index = slots.FindIndex(slot => slot.EquippedItem == item); Assert.GreaterOrEqual(index, 0);
                Set(UI, "_equipCursorIndex", index);
            }
            else item.GetPart<StackerPart>().StackCount = 3;
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            var devices = new InputTestFixture(); devices.Setup();
            try
            {
                var keyboard = InputSystem.AddDevice<Keyboard>(); keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1)); InputSystem.Update();
                Call(input, "UpdateInput"); AssertDocument(item, null);
                string text = (string)Field(input.AnnouncementUI, "_message");
                StringAssert.Contains("Fuel: 12.5/50 per torch", text);
                Assert.AreEqual(1, text.Split(new[] { "Fuel:" }, StringSplitOptions.None).Length - 1);
                StringAssert.Contains("Controlled flame: Lit", text);
                StringAssert.Contains("unequip into your pack", text);
                Assert.AreEqual(12.5f, item.GetPart<FuelPart>().FuelMass);
                Assert.AreEqual(tick, turns.TickCount); Assert.AreEqual(energy, turns.GetEnergy(player));
            }
            finally { devices.TearDown(); }
        }

        [TestCase("removed")] [TestCase("hidden")] [TestCase("empty-stack")]
        [TestCase("foreign-render")] [TestCase("foreign-examinable")]
        public void InvalidSelectedSubjectDoesNotFallBackToPlainStaleDetails(string invalidation)
        {
            var item = Select("HealingTonic", false);
            if (invalidation == "removed") Pack.RemoveObject(item);
            else if (invalidation == "hidden") item.GetPart<RenderPart>().Visible = false;
            else if (invalidation == "empty-stack") item.GetPart<StackerPart>().StackCount = 0;
            else if (invalidation == "foreign-render") item.GetPart<RenderPart>().ParentEntity = new Entity();
            else item.GetPart<ExaminablePart>().ParentEntity = new Entity();
            Call(input, "OpenInventoryDetailsReader");
            Assert.AreEqual("InventoryOpen", State); Assert.False(input.AnnouncementUI.IsOpen);
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [TestCase("remove")] [TestCase("viewer")] [TestCase("zone")]
        public void DescriptionCallbackCannotPublishAfterItsReadContextChanges(string change)
        {
            var item = Select("HealingTonic", false);
            var callback = new DescriptionCallback { Callback = () =>
            {
                if (change == "remove") Pack.RemoveObject(item);
                else if (change == "viewer") input.PlayerEntity = factory.CreateEntity("Player");
                else input.CurrentZone = new Zone("replacement-details-zone");
            }};
            item.AddPart(callback);
            Call(input, "OpenInventoryDetailsReader");
            Assert.Greater(callback.Calls, 0);
            Assert.AreEqual("InventoryOpen", State); Assert.False(input.AnnouncementUI.IsOpen);
        }

        [TestCase("Dagger")] [TestCase("Buckler")] [TestCase("VenomDagger")] [TestCase("IronshodBoots")]
        public void EquipmentReaderSeparatesLiveStatsComparisonHandlingAndFlavor(string blueprint)
        {
            var item = Select(blueprint, false);
            item.GetPart<ExaminablePart>().Text = "An individually repaired piece from the road.";
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            string before = UI.SelectedDecisionDetails();
            Call(input, "OpenInventoryDetailsReader");
            AssertDocument(item, before);
            var sections = input.AnnouncementUI.Document.Sections;
            Assert.False(sections.Any(section => section.Heading == "Decision details"));
            if (item.HasPart<MeleeWeaponPart>())
            {
                var combat = sections.Single(section => section.Heading == "Combat");
                StringAssert.Contains(item.GetPart<MeleeWeaponPart>().BaseDamage, combat.Text);
                StringAssert.Contains("per penetration", combat.Text);
                var combatRows = combat.Text.Split('\n');
                Assert.True(combatRows.Any(row => row.StartsWith("Hit bonus:") && !row.Contains("Penetration bonus:")));
                Assert.True(combatRows.Any(row => row.StartsWith("Penetration bonus:") && !row.Contains("Hit bonus:")));
            }
            if (item.HasPart<ArmorPart>())
            {
                var protection = sections.Single(section => section.Heading == "Protection");
                StringAssert.Contains("not the whole body", protection.Text);
            }
            Assert.True(sections.Any(section => section.Heading == "Equipment comparison"));
            Assert.True(sections.Any(section => section.Heading == "Handling" && section.Text.Contains("Weight per unit")));
            Assert.AreEqual(item.GetPart<ExaminablePart>().Text, sections.Single(section => section.Heading == "About this item").Text);
            if (blueprint == "VenomDagger")
            {
                var effects = sections.Single(section => section.Heading == "On-hit effects");
                StringAssert.Contains("independent attempts", effects.Text);
                StringAssert.Contains("targets may resist", effects.Text);
                StringAssert.Contains("50%", effects.Text);
            }
            Assert.AreEqual(tick, turns.TickCount); Assert.AreEqual(energy, turns.GetEnergy(player));
            Assert.True(Pack.Contains(item));
        }

        [Test]
        public void HybridEquipmentRetainsBothStatFamiliesWithoutInvokingEnhancementsTwice()
        {
            var item = Select("Dagger", false);
            item.AddPart(new ArmorPart { AV = 3, DV = -2, SpeedPenalty = 5 });
            var note = new DescriptionCallback(); item.AddPart(note);
            var document = UI.SelectedDecisionPresentation(out string text);
            Assert.NotNull(document); Assert.AreEqual(1, note.Calls, "One explicit capture must consult an enhancement once.");
            Assert.True(document.Sections.Any(section => section.Heading == "Combat"));
            var protection = document.Sections.Single(section => section.Heading == "Protection");
            StringAssert.Contains("Armor value (AV): +3.\nDodge value (DV): -2.", protection.Text);
            StringAssert.Contains("Speed: -5", protection.Text);
            Assert.AreEqual(1, document.Sections.Count(section => section.Text.Contains("A selected-item enhancement note.")));
            StringAssert.Contains("Conditional enhancement", text);
            Assert.AreSame(item, typeof(AnnouncementDocument).GetProperty("Subject", Members).GetValue(document));
        }

        [Test]
        public void EquipmentCallbackChangingARealSlotCannotPublishTheEarlierComparison()
        {
            var item = Select("Dagger", false);
            var replacement = factory.CreateEntity("LongSword"); Assert.True(Pack.AddObject(replacement));
            var note = new DescriptionCallback { Callback = () => Assert.True(InventorySystem.Equip(player, replacement)) };
            item.AddPart(note);
            Assert.IsNull(UI.SelectedDecisionPresentation(out string text)); Assert.IsNull(text);
            Assert.AreEqual(1, note.Calls); Assert.AreSame(player, replacement.GetPart<PhysicsPart>().Equipped);
        }

        [TestCase(false)] [TestCase(true)]
        public void DetachedEquipmentDescriptionProviderCannotPublishForCandidateOrCurrentGear(bool onCurrent)
        {
            var candidate = Select("Dagger", false);
            var owner = candidate;
            if (onCurrent)
            {
                owner = factory.CreateEntity("LongSword"); Assert.True(Pack.AddObject(owner));
                Assert.True(InventorySystem.Equip(player, owner));
            }
            var note = new DescriptionCallback(); note.Callback = () => owner.RemovePart(note); owner.AddPart(note);
            Assert.IsNull(UI.SelectedDecisionPresentation(out string text)); Assert.IsNull(text);
            Assert.AreEqual(1, note.Calls);
        }

        [TestCase(16)] [TestCase(17)] [TestCase(18)] [TestCase(19)]
        public void ReaderSectionHeadingStaysWithItsFirstBodyLine(int precedingLines)
        {
            var reader = input.AnnouncementUI;
            var document = new AnnouncementDocument("Equipment inspection", sections: new[] {
                new AnnouncementSection("", string.Join("\n", Enumerable.Repeat("Earlier line", precedingLines))),
                new AnnouncementSection("Combat", "Damage: 1d4 per penetration.") });
            reader.OpenDocument(document);
            bool found = false;
            for (int page = 0; page < reader.PageCount; page++)
            {
                reader.GoToPage(page);
                var lines = reader.VisibleLines.ToArray();
                int header = Array.IndexOf(lines, "COMBAT");
                if (header < 0) continue;
                found = true;
                Assert.True(lines.Skip(header + 1).Any(line => line.Contains("Damage: 1d4")),
                    "A heading alone at the bottom of a page makes the next page unclear.");
                Assert.LessOrEqual(lines.Length, AnnouncementUI.PageLineCapacity);
            }
            Assert.True(found);
        }

        [Test] public void CraftingPreviewRemainsNeutralAndKeepsItsDecisionText()
        {
            Select("HealingTonic", false); Set(UI, "_panel", 4);
            string before = UI.SelectedDecisionDetails(); Assert.IsNotEmpty(before);
            Call(input, "OpenInventoryDetailsReader");
            Assert.AreEqual("AnnouncementOpen", State); Assert.IsNull(input.AnnouncementUI.Document);
            Assert.AreEqual(before, Field(input.AnnouncementUI, "_message"));
        }

        [Test] public void ContainerTransferPreviewDoesNotMisidentifyEitherOwnerAsTheSubject()
        {
            var chest = factory.CreateEntity("Chest"); zone.AddEntity(chest, 10, 10);
            zone.GetCell(11, 10).Explored = zone.GetCell(11, 10).IsVisible = true;
            Select("HealingTonic", true);
            var popup = Field(UI, "_itemActionPopup"); var actions = (IList)Field(popup, "Actions");
            int index = -1;
            for (int i = 0; i < actions.Count; i++) if ((string)Field(actions[i], "Command") == "put_container") index = i;
            Assert.GreaterOrEqual(index, 0, "The actual chest at the player's feet supplies a real composite transfer preview.");
            Set(popup, "CursorIndex", index);
            string before = UI.SelectedDecisionDetails(); Assert.IsNotEmpty(before);
            Call(input, "OpenInventoryDetailsReader");
            Assert.AreEqual("AnnouncementOpen", State); Assert.IsNull(input.AnnouncementUI.Document);
            Assert.AreEqual(before, Field(input.AnnouncementUI, "_message"));
        }

        [Test] public void SearchDoesNotOpenSelectedItemDetails()
        {
            Select("HealingTonic", false); Call(UI, "BeginInventorySearch");
            Call(input, "OpenInventoryDetailsReader");
            Assert.True(UI.IsSearching); Assert.AreEqual("InventoryOpen", State); Assert.False(input.AnnouncementUI.IsOpen);
        }

        [Test] public void ReaderLeavesPendingWorldNoticesQueuedAndReturnsAfterTheyAreRead()
        {
            var item = Select("HealingTonic", false);
            MessageLog.AddAnnouncement("Existing world notice.");
            var queue = MessageLog.GetPendingAnnouncementsSnapshot();
            Call(input, "OpenInventoryDetailsReader"); AssertDocument(item, null);
            CollectionAssert.AreEqual(queue, MessageLog.GetPendingAnnouncementsSnapshot());
            input.AnnouncementUI.Close(); Call(input, "CloseAnnouncement");
            Assert.AreEqual("AnnouncementOpen", State); Assert.IsNull(input.AnnouncementUI.Document);
            Assert.AreEqual("Existing world notice.", Field(input.AnnouncementUI, "_message"));
            input.AnnouncementUI.Close(); Call(input, "CloseAnnouncement");
            Assert.AreEqual("InventoryOpen", State); Assert.True(UI.IsOpen);
        }

        Entity Select(string blueprint, bool popup)
        {
            var item = factory.CreateEntity(blueprint); Assert.NotNull(item); Assert.True(Pack.AddObject(item));
            Call(input, "OpenInventory"); Assert.True(UI.ReopenItemActionPopupFor(item));
            if (!popup) Set(UI, "_itemActionPopup", null);
            return item;
        }
        void AssertDocument(Entity item, string decision)
        {
            Assert.AreEqual("AnnouncementOpen", State);
            var document = input.AnnouncementUI.Document;
            Assert.NotNull(document, "Inventory F1 must use the current selected-item document rather than NOTICE / Field notes.");
            Assert.AreEqual("EXAMINE", document.Kind); Assert.AreEqual(item.GetDisplayName(), document.Title);
            Assert.AreEqual(item.BlueprintName, document.BlueprintName);
            Assert.AreSame(item, typeof(AnnouncementDocument).GetProperty("Subject", Members).GetValue(document));
            Assert.True(ExamineDocumentBuilder.IsCurrentSubject(document));
            if (decision != null)
            {
                Assert.AreEqual(decision, Field(input.AnnouncementUI, "_message"));
                string structured = string.Join("\n\n", document.Sections.Select(section => section.Heading + "\n" + section.Text));
                Assert.True(document.Sections.Any(section => section.Text == decision) || structured == decision,
                    "Every decision fact must remain in displayed sections, not merely in a hidden fallback.");
            }
        }
        string State => Field(input, "_inputState").ToString();
        T Make<T>() where T : Component { var host = new GameObject(typeof(T).Name); host.SetActive(false); hosts.Add(host); return host.AddComponent<T>(); }
        static object Field(object owner, string name) => owner.GetType().GetField(name, Members).GetValue(owner);
        static void Set(object owner, string name, object value) => owner.GetType().GetField(name, Members).SetValue(owner, value);
        static object Call(object owner, string name, params object[] args)
        {
            var method = owner.GetType().GetMethod(name, Members); Assert.NotNull(method, name);
            return method.Invoke(owner, args);
        }
    }
}

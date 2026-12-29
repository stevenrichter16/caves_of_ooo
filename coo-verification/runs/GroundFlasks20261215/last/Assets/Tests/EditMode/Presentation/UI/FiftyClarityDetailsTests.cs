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
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    // Reflection permits all teams' test-first additions to compile together.
    // Every presence guard is followed by a player-visible behavioral assertion.
    public abstract class FiftyClarityFixture
    {
        protected const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        HotbarSaveFixture scope;
        protected EntityFactory factory;
        protected Entity actor;
        protected Zone zone;
        Dictionary<string, LiquidDefinition> liquidRows;
        bool liquidInitialized;
        protected InventoryPart Pack => actor.GetPart<InventoryPart>();

        [SetUp] public void Setup()
        {
            var liquidMap = (Dictionary<string, LiquidDefinition>)typeof(LiquidRegistry).GetField("_byId", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            liquidRows = new Dictionary<string, LiquidDefinition>(liquidMap); liquidInitialized = LiquidRegistry.IsInitialized;
            scope = new HotbarSaveFixture(false, false);
            factory = new EntityFactory();
            factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
            actor = factory.CreateEntity("Player");
            actor.GetStat("Strength").BaseValue = 16;
            zone = new Zone("Overworld.2.6.0");
            Assert.True(zone.AddEntity(actor, 10, 10));
            Visible(10, 10); Visible(11, 10);
            MessageLog.Clear();
        }
        [TearDown] public void TearDown()
        {
            var liquidMap = (Dictionary<string, LiquidDefinition>)typeof(LiquidRegistry).GetField("_byId", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            liquidMap.Clear(); if (liquidRows != null) foreach (var row in liquidRows) liquidMap.Add(row.Key, row.Value);
            typeof(LiquidRegistry).GetField("_initialized", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, liquidInitialized);
            scope?.Dispose();
        }
        protected void Visible(int x, int y) { zone.GetCell(x, y).Explored = true; zone.GetCell(x, y).IsVisible = true; }
        protected Entity Carry(string bp)
        {
            var item = factory.CreateEntity(bp); Assert.NotNull(item, bp);
            Assert.True(Pack.AddObject(item)); return item;
        }
        protected Entity Loose(string name, int weight = 2, int count = 1)
        {
            var item = new Entity { ID = Guid.NewGuid().ToString(), BlueprintName = name };
            item.Tags.Add("Item", "");
            item.AddPart(new RenderPart { DisplayName = name, Visible = true });
            item.AddPart(new PhysicsPart { Takeable = true, Weight = weight });
            item.AddPart(new HandlingPart { Weight = weight, Carryable = true, Throwable = true });
            item.AddPart(new StackerPart { StackCount = count, MaxStack = 100 });
            return item;
        }
        protected static object Query(string typeName, string method, params object[] args)
        {
            var type = typeof(InputHandler).Assembly.GetType("CavesOfOoo.Rendering." + typeName);
            Assert.NotNull(type, "Missing clarity query " + typeName);
            var fn = type.GetMethod(method, BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(fn, "Missing clarity query " + method);
            var parameters = fn.GetParameters();
            var actual = args.ToList();
            foreach (var optional in parameters.Skip(args.Length))
            {
                Assert.True(optional.IsOptional, "Missing required argument " + optional.Name);
                actual.Add(optional.DefaultValue);
            }
            return fn.Invoke(null, actual.ToArray());
        }
        protected static string Detail(string method, params object[] args) => (string)Query("InventoryDecisionDetails", method, args);

    }

    public sealed class GroundFlaskChoiceTests : FiftyClarityFixture
    {
        [SetUp]
        public void StockLiquids() => LiquidRegistry.InitializeFromJsonSources(
            Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));

        Entity Glass(string contents, string mark = null, string blueprint = "LiquidFlask")
        {
            var item = factory.CreateEntity(blueprint);
            var vessel = item.GetPart<LiquidVesselPart>();
            vessel.LiquidId = contents;
            vessel.Volume = contents == "" ? 0 : 1;
            if (mark != null)
                item.AddPart(new StorageLabelPart { Mode = (int)(mark.Length == 0 ? StorageLabelMode.ColorMark : StorageLabelMode.Text),
                    Text = mark, ColorIndex = 4 });
            return item;
        }

        string Pick(Entity item) => WorldInteractionSystem.BuildTargetPickerActions(zone.GetEntityCell(item), actor)
            .Single(row => row.Command == WorldInteractionSystem.PickTargetCommandPrefix + item.ID).Display;

        string Pickup(Entity owner, params Entity[] items)
        {
            var host = new GameObject("Check loose vessel names");
            try
            {
                var ui = host.AddComponent<PickupUI>();
                ui.PlayerEntity = actor;
                ui.CurrentZone = zone;
                typeof(PickupUI).GetField("UseLedgerView", Private).SetValue(ui, true);
                ui.Open(items.ToList(), owner);
                return string.Join("\n", ui.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Where(label => label.isActiveAndEnabled).Select(label => label.text));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PickUpNamesTheActualContentsAndBothMarks(bool stored)
        {
            var water = Glass("water", "Garden water");
            var coat = Glass("heat-proofing", "");
            var box = stored ? factory.CreateEntity("Crate") : null;
            if (stored) Assert.True(zone.AddEntity(box, 11, 10));
            foreach (var item in new[] { water, coat })
                Assert.True(stored ? box.GetPart<ContainerPart>().AddItem(item) : zone.AddEntity(item, 10, 10));
            string rows = Pickup(box, water, coat);
            Assert.That(rows, Does.Contain("1/12 water").And.Contain("[Garden water]"));
            Assert.That(rows, Does.Contain("1/12 heat-proofing").And.Contain("[Cyan mark]"));
            if (stored)
            {
                box.GetPart<ContainerPart>().Locked = true;
                Assert.That(Pickup(box, water, coat), Does.Not.Contain("Garden water").And.Not.Contain("1/12"));
            }
            else
            {
                zone.GetCell(10, 10).IsVisible = false;
                Assert.That(Pickup(null, water, coat), Does.Not.Contain("Garden water").And.Not.Contain("1/12"));
            }
        }

        [Test]
        public void AllLiquidCarriersHaveTheSameDisclosedChoiceUnderfootAndAdjacent()
        {
            var vessels = factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("LiquidVessel")
                || pair.Value.Parts.ContainsKey("Waterskin")).Select(pair => pair.Key).ToArray();
            Assert.GreaterOrEqual(vessels.Length, 6);
            foreach (string blueprint in vessels)
            {
                var item = factory.CreateEntity(blueprint);
                string state;
                if (item.GetPart<WaterskinPart>() is { } skin)
                {
                    skin.Charges = 1;
                    state = "1/" + skin.Capacity;
                }
                else
                {
                    var flask = item.GetPart<LiquidVesselPart>();
                    flask.Volume = 1;
                    flask.LiquidId = "water";
                    state = "1/" + flask.Capacity + " water";
                }
                Assert.True(zone.AddEntity(item, 10, 10));
                string name = item.GetDisplayName();
                Assert.That(Pick(item), Does.Contain(name).And.Contain(state), blueprint);
                Assert.That(Pickup(null, item), Does.Contain(state), blueprint);
                Assert.AreEqual(name, item.GetDisplayName(), "The world choice must not rename the object.");
                zone.RemoveEntity(item);
                Assert.True(zone.AddEntity(item, 11, 10));
                Assert.That(Pick(item), Does.Contain(state), blueprint);
                Assert.That(WorldActionMenuUI.BuildTitleFor(zone.GetCell(11, 10), item), Does.Contain(state), blueprint);
                Assert.That(Pickup(null, item), Does.Not.Contain(state), "The pickup list is now stale.");
            }
        }

        [Test]
        public void EmptyUnknownAndHiddenVesselsDoNotLeakNamesOrInventAContentsReading()
        {
            var flask = Glass("", "Spare");
            var plain = Loose("flat stone");
            Assert.True(zone.AddEntity(plain, 10, 10));
            Assert.True(zone.AddEntity(flask, 10, 10));
            Assert.AreEqual(plain.GetDisplayName(), Pick(plain));
            Assert.That(Pick(flask), Does.Contain("empty").And.Contain("[Spare]"));
            var vessel = flask.GetPart<LiquidVesselPart>();
            vessel.LiquidId = "unknown-secret";
            vessel.Volume = 1;
            Assert.That(Pick(flask), Does.Contain("contents unavailable").And.Not.Contain("unknown-secret"));
            vessel.LiquidId = "water";
            vessel.Volume = vessel.Capacity + 1;
            Assert.That(Pick(flask), Does.Contain("contents unavailable"));
            zone.GetCell(10, 10).Explored = false;
            Assert.AreEqual(flask.GetDisplayName(), Pick(flask));
            zone.GetCell(10, 10).Explored = true;
            flask.GetPart<RenderPart>().Visible = false;
            Assert.False(WorldInteractionSystem.BuildTargetPickerActions(zone.GetCell(10, 10), actor)
                .Any(row => row.Command == WorldInteractionSystem.PickTargetCommandPrefix + flask.ID));
            Assert.That(Pickup(null, flask), Does.Not.Contain("Spare").And.Not.Contain("contents unavailable"));
        }
    }

    public sealed class FiftyClarityDetailsTests : FiftyClarityFixture
    {
        [Test] public void EquipmentComparisonShowsContributionTradeoffsForTheActualSwap()
        {
            var current = Carry("LeatherArmor");
            current.GetPart<ArmorPart>().AV = 1; current.GetPart<ArmorPart>().DV = 2;
            current.GetPart<ArmorPart>().SpeedPenalty = 0;
            current.GetPart<EquippablePart>().EquipBonuses = "";
            Assert.True(InventorySystem.Equip(actor, current));
            var next = factory.CreateEntity("LeatherArmor");
            next.GetPart<ArmorPart>().AV = 4; next.GetPart<ArmorPart>().DV = -1;
            next.GetPart<ArmorPart>().SpeedPenalty = 2;
            next.GetPart<EquippablePart>().EquipBonuses = "";
            Assert.True(Pack.AddObject(next));
            Assert.True(EquipmentComparisonService.TryDescribe(actor, next, out var text, out var reason), reason);
            StringAssert.Contains("body: AV 1 -> 4 (change: +3)", text);
            StringAssert.Contains("DV change: -3", text);
            StringAssert.Contains("Speed change: -2", text);
            Assert.True(InventorySystem.IsEquipped(actor, current));
            StringAssert.DoesNotContain("DPS", text);
        }

        [Test] public void ComparisonDeduplicatesOneDisplacedTwoSlotItem()
        {
            var current = Carry("DissolutionMaul"); current.AddPart(new ArmorPart { AV = 3 });
            Assert.True(InventorySystem.Equip(actor, current));
            var next = Carry("Dagger"); next.AddPart(new ArmorPart { AV = 5 });
            Assert.True(EquipmentComparisonService.TryDescribe(actor, next, out var text, out var reason), reason);
            StringAssert.Contains(": AV 3 -> 5 (change: +2)", text);
            StringAssert.Contains(": AV 3 -> 0 (change: -3)", text);
            StringAssert.DoesNotContain("AV change:", text);
        }

        [Test] public void InventorySearchMatchesDisplayedNamesAndPreservesInputOrdering()
        {
            var hiddenId = Loose("not-a-match"); hiddenId.BlueprintName = "mendleaf";
            var a = Loose("Mendleaf sprig"); var b = Loose("Dried mendleaf");
            var source = new List<Entity> { hiddenId, b, a };
            var found = ((IEnumerable)Query("InventoryBrowseQuery", "Filter", source, "MENDLEAF")).Cast<Entity>().ToArray();
            CollectionAssert.AreEqual(new[] { b, a }, found);
            CollectionAssert.AreEqual(new[] { hiddenId, b, a }, source);
        }


        [Test] public void GroundLootReaderShowsExistingItemFactsAndWholeStackWeightWithoutTaking()
        {
            var item = factory.CreateEntity("Dagger"); item.GetPart<StackerPart>().StackCount = 3;
            Assert.True(zone.AddEntity(item, 10, 10));
            string text = Detail("Loot", actor, zone, item, null);
            StringAssert.Contains("Damage:", text); StringAssert.Contains("3 units", text);
            StringAssert.Contains("Total weight: " + InventoryPart.GetItemWeight(item), text);
            Assert.AreSame(zone.GetCell(10, 10), zone.GetEntityCell(item)); Assert.False(Pack.Contains(item));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PartialPickupExposesALegalSmallerTakeWhenTheWholeStackIsTooHeavy(bool fromContainer)
        {
            var food = factory.CreateEntity("DriedMeat");
            food.GetPart<StackerPart>().StackCount = 2;
            Assert.AreEqual(4, InventoryPart.GetItemWeight(food));
            Pack.MaxWeight = Pack.GetCarriedWeight() + 3;
            var crate = fromContainer ? factory.CreateEntity("Crate") : null;
            if (fromContainer)
            {
                Assert.True(zone.AddEntity(crate, 11, 10));
                Assert.True(crate.GetPart<ContainerPart>().AddItem(food));
            }
            else Assert.True(zone.AddEntity(food, 10, 10));

            var host = new GameObject("Partial pickup test");
            try
            {
                var picker = host.AddComponent<PickupUI>();
                picker.PlayerEntity = actor;
                picker.CurrentZone = zone;
                typeof(PickupUI).GetField("UseLedgerView", Private).SetValue(picker, true);
                picker.Open(new List<Entity> { food }, crate);
                string words = string.Join("\n", picker.GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Where(label => label.isActiveAndEnabled).Select(label => label.text));
                StringAssert.Contains("1 lb over", words);
                Assert.That(words, Does.Match(@"(?i)take (one|1|some)|choose (amount|quantity)"),
                    "The traveler needs an explicit partial pickup action for this source.");
                Assert.AreEqual(2, food.GetPart<StackerPart>().StackCount);
                Assert.False(Pack.Contains(food));
            }
            finally { Object.DestroyImmediate(host); }
        }


        [Test] public void PartialTakeAllKeepsFailedRowsAndActualReasonInExistingPopup()
        {
            var easy = Loose("light loot", 1); var heavy = Loose("heavy loot", 500);
            zone.AddEntity(easy, 10, 10); zone.AddEntity(heavy, 10, 10);
            var host = new GameObject("Partial pickup test"); host.SetActive(false);
            try
            {
                var ui = host.AddComponent<PickupUI>(); ui.PlayerEntity = actor; ui.CurrentZone = zone;
                ui.Open(new List<Entity> { easy, heavy });
                typeof(PickupUI).GetMethod("TakeAll", Private).Invoke(ui, null);
                Assert.True(Pack.Contains(easy)); Assert.False(Pack.Contains(heavy));
                Assert.True(ui.IsOpen, "Remaining refused loot must remain reviewable in the existing popup.");
                var rows = (List<Entity>)typeof(PickupUI).GetField("_items", Private).GetValue(ui);
                CollectionAssert.AreEqual(new[] { heavy }, rows);
                string status = (string)typeof(PickupUI).GetField("_statusMessage", Private).GetValue(ui);
                StringAssert.Contains("1", status); StringAssert.Contains("Strength", status);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(false)] [TestCase(true)]
        public void ContainerFitDistinguishesFullMergeFromRequiredNewEntry(bool merge)
        {
            var box = Loose("box"); box.GetPart<PhysicsPart>().Takeable = false;
            box.AddPart(new ContainerPart { MaxItems = 1 }); zone.AddEntity(box, 11, 10);
            var stored = Loose("timber", 2, 3); box.GetPart<ContainerPart>().AddItem(stored);
            var input = Loose(merge ? "timber" : "rock", 2, 2); Pack.AddObject(input);
            string text = Detail("Container", actor, zone, box, input);
            StringAssert.Contains("1/1", text);
            StringAssert.Contains(merge ? "merge" : "full", text.ToLowerInvariant());
            Assert.AreEqual(3, stored.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, input.GetPart<StackerPart>().StackCount);
        }

        [TestCase(true)] [TestCase(false)]
        public void TradeQuoteNamesWholeStackAndActualPurseAfter(bool buying)
        {
            var trader = factory.CreateEntity("Player");
            var item = Loose("quoted goods", 2, 3); item.AddPart(new CommercePart { Value = 7 });
            if (buying) trader.GetPart<InventoryPart>().AddObject(item); else Pack.AddObject(item);
            TradeSystem.SetDrams(actor, 1000);
            TradeSystem.SetDrams(trader, 1000);
            int price = buying ? TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(actor), trader)
                : TradeSystem.GetSellPrice(item, TradeSystem.GetTradePerformance(actor), trader);
            string text = Detail("Trade", actor, trader, item, buying, null, null, null);
            StringAssert.Contains("3 units", text); StringAssert.Contains("Total weight: 6", text);
            StringAssert.Contains("Drams after: " + (1000 + (buying ? -price : price)), text);
            Assert.AreEqual(1000, TradeSystem.GetDrams(actor)); Assert.AreEqual(3, item.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void UnaffordableGearShowsWhatTheBuyerStillNeeds()
        {
            var trader = factory.CreateEntity("Player");
            var item = Loose("workshop sword", 2, 1);
            item.AddPart(new CommercePart { Value = 30 });
            trader.GetPart<InventoryPart>().AddObject(item);
            TradeSystem.SetDrams(actor, 10);
            int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(actor), trader);
            string text = Detail("Trade", actor, trader, item, true, null, null, null);
            Assert.That(text, Does.Contain("Need " + (price - 10) + " more drams"));
            Assert.That(text, Does.Not.Contain("Drams after: -"));
            Assert.That(TradeSystem.GetDrams(actor), Is.EqualTo(10));
        }

        [Test] public void HandlingShowsActorGatesAndRangeWithoutConfusingStackWeightWithLift()
        {
            var item = Loose("small stones", 2, 20); Pack.AddObject(item);
            string text = Detail("Handling", actor, item);
            StringAssert.Contains("Total weight: 40", text);
            StringAssert.Contains("Lift Strength: " + HandlingService.GetLiftStrengthRequirement(item), text);
            StringAssert.Contains("Throw range: " + HandlingService.GetThrowRange(actor, item), text);
            item.GetPart<HandlingPart>().Throwable = false;
            StringAssert.DoesNotContain("Throw range:", Detail("Handling", actor, item));
        }
        [Test] public void HeavyNoncarryableBeamExplainsHaulingWithoutInventingPickup()
        {
            var beam = Loose("beam", 60); beam.GetPart<HandlingPart>().Carryable = false;
            beam.GetPart<HandlingPart>().Throwable = false; zone.AddEntity(beam, 11, 10);
            Assert.AreEqual(DragVerdict.Ok, DragRules.CanDrag(actor, beam));
            string text = Detail("Handling", actor, beam);
            StringAssert.Contains("haul", text.ToLowerInvariant()); StringAssert.Contains("cannot be carried", text.ToLowerInvariant());
        }



        [Test] public void StatusReaderUsesLiveEffectAmountsAndOwnerTurnCounts()
        {
            var effects = actor.GetPart<StatusEffectsPart>() ?? new StatusEffectsPart();
            if (effects.ParentEntity == null) actor.AddPart(effects);
            var heart = new HeartFlameEffect { Duration = 9, ChargesRemaining = 2 }; actor.ApplyEffect(heart);
            string text = Detail("Status", actor);
            StringAssert.Contains(EffectDescriber.Describe(heart), text); StringAssert.DoesNotContain("Afflicted:", text);
            heart.ChargesRemaining = 1; heart.Duration = 8;
            StringAssert.Contains(EffectDescriber.Describe(heart), Detail("Status", actor));
            Assert.AreEqual(1, heart.ChargesRemaining); Assert.AreEqual(8, heart.Duration);
        }



        [TestCase(true)] [TestCase(false)]
        public void SurfaceDetailsExplainVisibleLiquidPropertiesWithoutResolvingThem(bool visible)
        {
            LiquidRegistry.Initialize("{\"Liquids\":[{\"Id\":\"clarity_ice\",\"DisplayName\":\"test ice\",\"Slippery\":true,\"SlipChance\":73}]}");
            var cell = zone.GetCell(11, 10); cell.Explored = true; cell.IsVisible = visible;
            zone.TileState.WriteCoating(11, 10, "clarity_ice", 4);
            string text = Detail("Surface", zone, cell, actor) ?? "";
            if (visible) { StringAssert.Contains("73%", text); StringAssert.Contains("slip", text.ToLowerInvariant()); }
            else StringAssert.DoesNotContain("test ice", text);
            Assert.AreEqual(4, zone.TileState.Get(11, 10).Coatings[0].Turns);
        }

        [Test] public void ForgeDetailsPreserveWholeEffectDescriptionsInsteadOfRawClippedText()
        {
            var preview = new ForgePreview { IsComplete = true, DisplayName = "test blade", BaseDamage = "2d3+1", PenBonus = 2,
                HitBonus = -1, MaxStrengthBonus = 3, FamilyDisplayName = "Short blades", Attributes = "Piercing" };
            string text = Detail("Forge", preview);
            StringAssert.Contains("2d3+1", text); StringAssert.Contains("Penetration: +2", text); StringAssert.Contains("Hit: -1", text);
            preview.IsComplete = false; preview.Missing = "a haft";
            StringAssert.Contains("a haft", Detail("Forge", preview));
        }
        [Test] public void BrewDetailsExplainEffectMeaningAndPreserveInvalidReason()
        {
            var invalid = new BrewPreview { IsValid = false, Reason = "This exact mixture refuses to bind." };
            StringAssert.Contains(invalid.Reason, Detail("Brew", invalid));
            var valid = BrewingService.PreviewBrew(new[] { factory.CreateEntity("MendleafSprig") });
            Assert.True(valid.IsValid, valid.Reason);
            string text = Detail("Brew", valid);
            StringAssert.Contains("1d4", text); StringAssert.Contains("heal", text.ToLowerInvariant());
        }

        [Test] public void SharpPreviewReportsActualBeforeAfterAndNeverAppliesTheMod()
        {
            var item = Carry("Dagger"); item.GetPart<MeleeWeaponPart>().PenBonus = 4;
            var recipe = new TinkerRecipe { ID = "clarity_sharp", Blueprint = "mod_sharp", Type = "Mod", Cost = "R", Description = "Sharpen a blade." };
            string text = Detail("Modification", item, recipe);
            StringAssert.Contains("4 -> 5", text); StringAssert.Contains("R", text);
            Assert.AreEqual(4, item.GetPart<MeleeWeaponPart>().PenBonus); Assert.False(item.HasTag("ModSharp"));
        }


        [TestCase(true)] [TestCase(false)]
        public void DisassemblyShowsExactOneUnitYieldWithoutGrantingTinkering(bool authorized)
        {
            var item = Loose("salvage", 2, 3); item.AddPart(new TinkerItemPart { BuildCost = "RRRR", NumberMade = 2 }); Pack.AddObject(item);
            var locker = actor.GetPart<BitLockerPart>(); if (locker != null) actor.RemovePart(locker);
            if (authorized) { locker = new BitLockerPart(); actor.AddPart(locker); }
            string text = Detail("Disassembly", actor, item);
            if (authorized) { StringAssert.Contains("one unit", text.ToLowerInvariant()); StringAssert.Contains("R", text); StringAssert.DoesNotContain("RRRR", text); }
            else StringAssert.Contains("unavailable", text.ToLowerInvariant());
            Assert.AreEqual(3, item.GetPart<StackerPart>().StackCount);
            if (authorized) Assert.Zero(locker.GetBitCount('R')); else Assert.IsNull(actor.GetPart<BitLockerPart>());
        }

        [Test] public void FoodDetailsExposeActualHealingWithoutInventingCookedBenefit()
        {
            var item = Loose("raw snack"); item.AddPart(new FoodPart { Healing = "1d3+2" }); Pack.AddObject(item);
            string text = Detail("Food", actor, item);
            StringAssert.Contains("1d3+2", text); StringAssert.Contains("one unit", text.ToLowerInvariant());
            StringAssert.DoesNotContain("100", text); StringAssert.DoesNotContain("replaces", text.ToLowerInvariant());
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
        }
        [Test] public void PreparedFoodDetailsUseRootsSharedMealDescription()
        {
            var item = Loose("prepared snack"); var food = new FoodPart { Healing = "1d2" }; item.AddPart(food); Pack.AddObject(item);
            var stat = typeof(FoodPart).GetField("MealStat"); Assert.NotNull(stat, "Root meal fields not implemented yet."); stat.SetValue(food, "HeatResistance");
            typeof(FoodPart).GetField("MealBonus").SetValue(food, 20); typeof(FoodPart).GetField("MealDuration").SetValue(food, 100);
            string text = Detail("Food", actor, item);
            StringAssert.Contains("20", text); StringAssert.Contains("100", text); StringAssert.Contains(FoodPart.DescribeMeal(food), text);
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
        }




        [TestCase(true)] [TestCase(false)]
        public void MealDetailsExplainRefreshVersusReplacementWithoutChangingCurrentMeal(bool same)
        {
            var item = Carry("ToastedEmberwheat"); var food = item.GetPart<FoodPart>();
            var current = new PreparedMealEffect(same ? food.MealStat : "DV", same ? food.MealBonus : 1, 23);
            Assert.True(actor.ApplyEffect(current));
            string text = Detail("Food", actor, item);
            StringAssert.Contains(same ? "refreshes" : "replaces", text);
            Assert.AreSame(current, actor.GetEffect<PreparedMealEffect>()); Assert.AreEqual(23, current.Duration);
        }
        [Test] public void SidebarHaulCueDisappearsWhenLinkIsReleased()
        {
            var load = Loose("beam", 60); zone.AddEntity(load, 11, 10);
            actor.AddPart(new DragPart { Dragged = load, AppliedPenalty = 7 }); load.AddPart(new DraggedPart { Dragger = actor });
            StringAssert.Contains("HAUL -7", string.Join(" ", SidebarStateBuilder.Build(actor, zone, null).VitalLines));
            actor.GetPart<DragPart>().Dragged = null;
            StringAssert.DoesNotContain("HAUL", string.Join(" ", SidebarStateBuilder.Build(actor, zone, null).VitalLines));
        }

        [Test] public void ControlsReaderRetainsAllExistingBindingsWithoutLogging()
        {
            int tick = WorldClock.CurrentTick;
            var method = typeof(ControlsReference).GetMethod("BuildReaderText", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(method, "Controls need a free paginated reader text source.");
            string text = (string)method.Invoke(null, null);
            foreach (var row in ControlsReference.Bindings) { StringAssert.Contains(row.Key, text); StringAssert.Contains(row.What, text); }
            Assert.AreEqual(tick, WorldClock.CurrentTick); Assert.False(MessageLog.HasPendingAnnouncement);
        }
    }
}

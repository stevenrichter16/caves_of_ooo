using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class InventoryLedgerInteractionTests
    {
        [TestCase("DriedMeat", "BaseChest", 2)]
        [TestCase("RawMeat", "CampBox", 1)]
        [TestCase("CookedMeat", "FieldSatchel", 2)]
        [TestCase("RoastedHearthbulb", "FieldSatchel", 1)]
        [TestCase("SaltCuredPerch", "CampBox", 2)]
        [TestCase("FieldMeal", "BaseChest", 1)]
        [TestCase("EmberFruit", "BaseChest", 2)]
        public void AnExpandedCarriedStorageRowEatsOneExactFoodAndQueuesOneAction(string blueprint, string holderBlueprint, int servings)
        {
            using var r = new Rig();
            var holder = CarryFoodTestObject(r, holderBlueprint);
            Entity food;
            if (blueprint == "EmberFruit")
            {
                var fruit = CarryFoodTestObject(r, blueprint);
                Assert.True(BrewingService.TryBrew(r.Player, r.Factory, new[] { fruit }, out food, out var recipe, out string error), error);
                Assert.AreEqual("Food", recipe.Form);
            }
            else food = CarryFoodTestObject(r, blueprint);
            string singleServingName = food.GetDisplayName();
            string dice = FoodTestHealingDice(food);
            var stack = food.GetPart<StackerPart>();
            Assert.NotNull(stack);
            stack.StackCount = servings;
            if (blueprint == "FieldMeal")
            {
                food.Properties["KitchenBatch.Station"] = "prior-kitchen";
                food.Properties["KitchenBatch.Customer"] = r.Player.ID;
                food.IntProperties["KitchenBatch.Ordinal"] = 1;
            }
            StowTestFood(r, holder, food);
            var looseControl = CarryFoodTestObject(r, "DriedMeat");
            Assert.AreEqual(1, looseControl.GetPart<StackerPart>().StackCount);
            Assert.True(InventorySystem.GetActions(r.Player, looseControl).Any(action => action.Name == "Eat"));
            int weight = r.Pack.GetCarriedWeight();
            int portionWeight = InventoryPart.GetItemWeight(food) / servings;
            r.Pack.MaxWeight = weight;
            var hp = r.Player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            int before = hp.Value;
            var poison = new PoisonedEffect();
            Assert.True(r.Player.ApplyEffect(poison));
            if (blueprint == "FieldMeal") Assert.True(r.Player.ApplyEffect(new BleedingEffect()));
            if (blueprint == "EmberFruit") Assert.True(r.Player.ApplyEffect(new ParchedEffect { Stacks = 2 }));
            string originalId = food.ID;

            OpenStoredFoodTestPopup(r, holder, food);
            int eat = StoredFoodIndices(r).Single();
            Assert.That(FoodLedgerLabel(r, eat), Is.EqualTo("Eat one " + singleServingName + " (one action)"));
            Assert.True(r.Labels().Any(text => text.Content.Contains("Eat one")), "the real popup displays a direct serving");
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.AreSame(holder, food.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(before, hp.Value);
            r.ActivatePainted(r.FindHit("PopupRow", eat));

            Assert.True(r.UI.ConsumePendingEverydayTurn());
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            AssertFoodHealing(r.Player, dice, before, blueprint);
            Assert.AreSame(poison, r.Player.GetEffect<PoisonedEffect>());
            if (blueprint == "FieldMeal") Assert.IsNull(r.Player.GetEffect<BleedingEffect>());
            if (blueprint == "EmberFruit") Assert.AreEqual(2, r.Player.GetEffect<ParchedEffect>().Stacks);
            AssertPreparedFoodEffect(r.Player, food);
            Assert.AreEqual(originalId, food.ID);
            Assert.False(r.Pack.Contains(food));
            Assert.True(r.Pack.Contains(looseControl));
            Assert.AreEqual(weight - portionWeight, r.Pack.GetCarriedWeight());
            Assert.False(r.Pack.Objects.Any(item => item.BlueprintName == "TonicFlask"));
            var contents = holder.GetPart<ContainerPart>().Contents;
            if (servings > 1)
            {
                Assert.AreEqual(servings - 1, stack.StackCount);
                Assert.AreSame(food, contents.Single());
                Assert.AreSame(holder, food.GetPart<PhysicsPart>().InInventory);
            }
            else
            {
                Assert.IsEmpty(contents);
                Assert.IsNull(food.GetPart<PhysicsPart>().InInventory);
            }

            if (!string.IsNullOrWhiteSpace(dice))
            {
                Assert.True(r.UI.IsOpen);
                var selection = Call(r.UI, "ConsumePendingHealingSelection");
                Assert.AreSame(food, selection);
                Call(r.UI, "RefreshAfterHealing", selection);
                if (servings > 1) Assert.AreSame(food, DenseSelected(r));
                else CollectionAssert.DoesNotContain(DenseOwners(r), food);
            }
        }

        [TestCase("FieldSatchel")]
        [TestCase("CampBox")]
        [TestCase("BaseChest")]
        public void EveryNamedAdmittedFoodPartCanBeEatenInAllThreeCarriedStorageForms(string holderBlueprint)
        {
            using var r = new Rig();
            var holder = CarryFoodTestObject(r, holderBlueprint);
            var container = holder.GetPart<ContainerPart>();
            var admitted = new List<string>();
            int raw = 0, prepared = 0;
            foreach (var definition in r.Factory.Blueprints.Values.Where(definition => definition.Parts.ContainsKey("Food"))
                .OrderBy(definition => definition.Name, StringComparer.Ordinal))
            {
                var item = r.Factory.CreateEntity(definition.Name);
                if (item?.GetPart<FoodPart>() is not FoodPart food || item.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false }
                    || item.GetPart<RenderPart>() is not { } render || string.IsNullOrWhiteSpace(render.DisplayName)
                    || !r.Pack.AddObject(item)) continue;
                if (!CarriedStorage.CanDeposit(r.Player, holder, item, r.UI.CurrentZone, out _))
                {
                    Assert.True(r.Pack.RemoveObject(item));
                    continue;
                }
                StowTestFood(r, holder, item);
                r.Player.RemoveEffect<PreparedMealEffect>();
                r.Player.GetStat("Hitpoints").BaseValue = 10;
                int before = r.Player.GetStatValue("Hitpoints");
                OpenStoredFoodTestPopup(r, holder, item);
                int eat = StoredFoodIndices(r).Single();
                r.ActivatePainted(r.FindHit("PopupRow", eat));
                Assert.True(r.UI.ConsumePendingEverydayTurn(), definition.Name);
                Assert.False(r.UI.ConsumePendingEverydayTurn(), definition.Name);
                Assert.IsEmpty(container.Contents, definition.Name);
                Assert.IsNull(item.GetPart<PhysicsPart>().InInventory, definition.Name);
                AssertFoodHealing(r.Player, food.Healing, before, definition.Name);
                AssertPreparedFoodEffect(r.Player, item);
                admitted.Add(definition.Name);
                if (food.Cooking == "Raw") raw++;
                if (PreparedMealEffect.Valid(food.MealStat, food.MealBonus, food.MealDuration)) prepared++;
                Call(r.UI, "ConsumePendingHealingSelection");
                r.UI.Close();
            }
            TestContext.WriteLine($"{holderBlueprint}: {admitted.Count} named ordinary foods, including {raw} raw and {prepared} buffed servings. {string.Join(", ", admitted)}");
            Assert.That(admitted.Count, Is.GreaterThanOrEqualTo(20));
            Assert.That(raw, Is.Positive);
            Assert.That(prepared, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void AnOlderSolidBrewAppliesItsStatusAsFoodWhileLeavingThirstAndBottlesAlone()
        {
            using var r = new Rig();
            var holder = CarryFoodTestObject(r, "CampBox");
            var snack = CarryFoodTestObject(r, "BrewedTonic");
            Assert.False(snack.GetPart<TonicPart>().PreparedFood);
            snack.AddPart(new BrewItemPart { Form = "Food", EffectsRaw = "Poison:2" });
            snack.GetPart<StackerPart>().StackCount = 2;
            StowTestFood(r, holder, snack);
            var thirst = new ParchedEffect { Stacks = 2 };
            Assert.True(r.Player.ApplyEffect(thirst));
            int hp = r.Player.GetStatValue("Hitpoints");
            OpenStoredFoodTestPopup(r, holder, snack);
            int eat = StoredFoodIndices(r).Single();
            Assert.False(r.Rows("_ledgerCommands").Cast<object>().Any(row =>
                ((string)Get(row, "Label")).StartsWith("Drink ", StringComparison.Ordinal)));
            r.ActivatePainted(r.FindHit("PopupRow", eat));

            Assert.True(r.UI.ConsumePendingEverydayTurn());
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.False(r.UI.IsOpen, "the ordinary non-healing meal hands the action back to exploration");
            Assert.IsNull(Call(r.UI, "ConsumePendingHealingSelection"));
            Assert.AreEqual(hp, r.Player.GetStatValue("Hitpoints"));
            Assert.NotNull(r.Player.GetEffect<PoisonedEffect>());
            Assert.AreSame(thirst, r.Player.GetEffect<ParchedEffect>());
            Assert.AreEqual(2, thirst.Stacks);
            Assert.False(r.Pack.Objects.Any(item => item.BlueprintName == "TonicFlask"));
            Assert.AreSame(snack, holder.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(1, snack.GetPart<StackerPart>().StackCount);
        }

        [TestCase("cancel")]
        [TestCase("locked before confirm")]
        [TestCase("late quantity")]
        [TestCase("late payload")]
        [TestCase("late holder move")]
        [TestCase("late reserve")]
        [TestCase("late veto")]
        public void AnInterruptedStoredServingRetainsFoodAndIndependentChangesWithoutHealingOrTime(string fault)
        {
            using var r = new Rig();
            var holder = CarryFoodTestObject(r, "BaseChest");
            var item = CarryFoodTestObject(r, "RoastedHearthbulb");
            var food = item.GetPart<FoodPart>();
            var stack = item.GetPart<StackerPart>();
            stack.StackCount = fault == "late quantity" ? 2 : 1;
            int initialCount = stack.StackCount;
            StowTestFood(r, holder, item);
            var container = holder.GetPart<ContainerPart>();
            var hp = r.Player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            int before = hp.Value;
            bool changed = false;
            if (fault.StartsWith("late ", StringComparison.Ordinal))
                r.Player.AddPart(new FiftyWorldEventProbe { Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    changed = true;
                    hp.BaseValue -= 2;
                    switch (fault)
                    {
                        case "late quantity": stack.StackCount++; break;
                        case "late payload": food.Healing = "2d2"; break;
                        case "late holder move":
                            Assert.True(r.Pack.RemoveObject(holder));
                            Assert.True(r.UI.CurrentZone.AddEntity(holder, 11, 10));
                            break;
                        case "late reserve": item.AddPart(new LocalPorterReservationPart()); break;
                        case "late veto": throw new InvalidOperationException("independent injury and veto");
                    }
                } });

            OpenStoredFoodTestPopup(r, holder, item);
            int row = StoredFoodIndices(r).Single();
            if (fault == "locked before confirm") container.Locked = true;
            if (fault == "cancel") Call(r.UI, "CancelLedgerPopup");
            else r.ActivatePainted(r.FindHit("PopupRow", row));

            Assert.AreEqual(fault.StartsWith("late ", StringComparison.Ordinal), changed);
            Assert.AreEqual(before - (changed ? 2 : 0), hp.Value);
            Assert.IsNull(r.Player.GetEffect<PreparedMealEffect>());
            Assert.AreEqual(initialCount + (fault == "late quantity" ? 1 : 0), stack.StackCount);
            Assert.AreSame(item, container.Contents.Single());
            Assert.AreSame(holder, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(fault != "late holder move", r.Pack.Contains(holder));
            if (fault == "late reserve") Assert.True(item.HasPart<LocalPorterReservationPart>());
            if (fault == "late payload") Assert.AreEqual("2d2", food.Healing);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.IsNull(Call(r.UI, "ConsumePendingHealingSelection"));
        }

        [TestCase("DriedMeat", true, "")]
        [TestCase("HealingTonic", false, "Drink one ")]
        [TestCase("ClaspbeanPulp", false, "Apply one ")]
        public void ReservedFoodAndUnrelatedRemediesDoNotGainAnEatRow(string blueprint, bool reserved, string otherAction)
        {
            using var r = new Rig();
            var holder = CarryFoodTestObject(r, "CampBox");
            var item = CarryFoodTestObject(r, blueprint);
            StowTestFood(r, holder, item);
            if (reserved) item.AddPart(new LocalPorterReservationPart());
            OpenStoredFoodTestPopup(r, holder, item);

            Assert.IsEmpty(StoredFoodIndices(r));
            if (!string.IsNullOrEmpty(otherAction))
                Assert.True(r.Rows("_ledgerCommands").Cast<object>().Any(row => ((string)Get(row, "Label")).StartsWith(otherAction, StringComparison.Ordinal)));
            Assert.AreSame(item, holder.GetPart<ContainerPart>().Contents.Single());
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        private static Entity CarryFoodTestObject(Rig r, string blueprint)
        {
            var item = r.Factory.CreateEntity(blueprint);
            Assert.NotNull(item, blueprint);
            Assert.True(r.Pack.AddObject(item), blueprint);
            return item;
        }

        private static void StowTestFood(Rig r, Entity holder, Entity food)
        {
            Assert.True(CarriedStorage.TryDeposit(r.Player, holder, food, r.UI.CurrentZone, out string failure), failure);
            Assert.False(r.Pack.Contains(food));
            Assert.AreSame(holder, food.GetPart<PhysicsPart>().InInventory);
        }

        private static void OpenStoredFoodTestPopup(Rig r, Entity holder, Entity food)
        {
            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(holder)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(food)));
            Assert.AreSame(food, DenseSelected(r));
        }

        private static int[] StoredFoodIndices(Rig r) => r.Rows("_ledgerCommands").Cast<object>()
            .Select((row, index) => (row, index)).Where(entry => ((string)Get(entry.row, "Label"))
                .StartsWith("Eat one ", StringComparison.Ordinal)).Select(entry => entry.index).ToArray();

        private static string FoodLedgerLabel(Rig r, int index) => (string)Get(r.Rows("_ledgerCommands")[index], "Label");

        private static string FoodTestHealingDice(Entity item) => item.HasPart<FieldMealPart>() ? "3d4"
            : item.GetPart<FoodPart>()?.Healing ?? item.GetPart<TonicPart>()?.Healing;

        private static void AssertFoodHealing(Entity eater, string diceText, int before, string description)
        {
            var hp = eater.GetStat("Hitpoints");
            if (string.IsNullOrEmpty(diceText)) Assert.AreEqual(before, hp.Value, description);
            else
            {
                var (dice, sides, bonus) = DiceRoller.Parse(diceText);
                Assert.That(hp.Value, Is.InRange(Math.Min(hp.Max, before + dice + bonus),
                    Math.Min(hp.Max, before + dice * sides + bonus)), description);
            }
        }

        private static void AssertPreparedFoodEffect(Entity eater, Entity item)
        {
            var food = item.GetPart<FoodPart>();
            var meal = eater.GetEffect<PreparedMealEffect>();
            if (food != null && PreparedMealEffect.Valid(food.MealStat, food.MealBonus, food.MealDuration))
            {
                Assert.NotNull(meal, item.BlueprintName);
                Assert.AreEqual((food.MealStat, food.MealBonus), (meal.StatName, meal.AppliedBonus), item.BlueprintName);
            }
            else Assert.IsNull(meal, item.BlueprintName);
        }
    }
}

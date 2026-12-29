using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabPreparedFoodStackTests : StackIdentityFixture
    {
        // Deliberate saved/authored-state collision, not an ordinary recipe claim.
        Entity Dose(bool food)
        {
            var dose = Item("BrewedTonic");
            var tonic = dose.GetPart<TonicPart>();
            tonic.Healing = "1d1";
            tonic.Drink = true;
            tonic.PreparedFood = food;
            Assert.Null(dose.GetPart<BrewItemPart>(), "No fallback form may hide the flag difference.");
            return dose;
        }

        static void UseBoth(Entity actor, Entity food, Entity drink)
        {
            var inventory = actor.GetPart<InventoryPart>();
            actor.GetStat("Hitpoints").Max = 100;
            actor.GetStat("Hitpoints").BaseValue = 10;
            Assert.True(actor.ApplyEffect(new ParchedEffect { Stacks = 3 }));
            Assert.False(food.GetPart<TonicPart>().HasThrowablePayload());
            Assert.True(drink.GetPart<TonicPart>().HasThrowablePayload());
            Assert.AreEqual("Eat", InventorySystem.GetActions(actor, food).Single(a => a.Command == "ApplyTonic").Name);
            Assert.AreEqual("Drink", InventorySystem.GetActions(actor, drink).Single(a => a.Command == "ApplyTonic").Name);

            Assert.True(InventorySystem.PerformAction(actor, food, "ApplyTonic"));
            Assert.AreEqual(11, actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(3, actor.GetEffect<ParchedEffect>().Stacks, "Food does not become a drink on transfer.");
            Assert.False(inventory.Contains(food));
            Assert.True(inventory.Contains(drink));

            Assert.True(InventorySystem.PerformAction(actor, drink, "ApplyTonic"));
            Assert.AreEqual(12, actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(2, actor.GetEffect<ParchedEffect>().Stacks, "The actual drink retains its relief.");
            Assert.False(inventory.Contains(drink));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CarriedSameNameDosesKeepTheirOwnEatingAndDrinkingBehavior(bool foodFirst)
        {
            var actor = Actor(); var inventory = actor.GetPart<InventoryPart>();
            var food = Dose(true); var drink = Dose(false);
            Assert.AreEqual(Name(food), Name(drink));
            Assert.True(inventory.AddObject(foodFirst ? food : drink));
            Assert.True(inventory.AddObject(foodFirst ? drink : food));
            Assert.AreEqual(2, inventory.Objects.Count);
            UseBoth(actor, food, drink);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContainerTransferPreservesDifferentDeliveryModes(bool foodFirst)
        {
            var food = Dose(true); var drink = Dose(false);
            var contents = Item("Sack").GetPart<ContainerPart>();
            Assert.True(contents.AddItem(foodFirst ? food : drink));
            Assert.True(contents.AddItem(foodFirst ? drink : food));
            Assert.AreEqual(2, contents.Contents.Count);
            Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, drink.GetPart<StackerPart>().StackCount);
            Assert.False(food.GetPart<TonicPart>().HasThrowablePayload());
            Assert.True(drink.GetPart<TonicPart>().HasThrowablePayload());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SavedInventoryRetainsBothDeliveryModesAndConsumption(bool foodFirst)
        {
            var actor = Actor(); var inventory = actor.GetPart<InventoryPart>();
            Assert.True(inventory.AddObject(Dose(foodFirst)));
            Assert.True(inventory.AddObject(Dose(!foodFirst)));
            actor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(actor);
            inventory = actor.GetPart<InventoryPart>();
            Assert.AreEqual(2, inventory.Objects.Count);
            var food = inventory.Objects.Single(e => e.GetPart<TonicPart>().PreparedFood);
            var drink = inventory.Objects.Single(e => !e.GetPart<TonicPart>().PreparedFood);
            Assert.AreSame(actor, food.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(actor, drink.GetPart<PhysicsPart>().InInventory);
            UseBoth(actor, food, drink);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MatchingModesStillMergeSplitReloadAndRemerge(bool food)
        {
            var actor = Actor(); var inventory = actor.GetPart<InventoryPart>();
            var first = Dose(food); var second = Dose(food);
            Assert.True(inventory.AddObject(first));
            Assert.True(inventory.AddObject(second));
            Assert.AreEqual(1, inventory.Objects.Count);
            Assert.AreEqual(2, first.GetPart<StackerPart>().StackCount);
            var split = first.GetPart<StackerPart>().SplitStack(1);
            Assert.NotNull(split);
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(split);
            Assert.AreEqual(food, loaded.GetPart<TonicPart>().PreparedFood);
            Assert.True(inventory.AddObject(loaded));
            Assert.AreEqual(1, inventory.Objects.Count);
            Assert.AreEqual(2, first.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void TwoActuallyBrewedFoodsStillMergeWithoutBuyingAFlask()
        {
            var actor = Actor(); Entity first = null;
            for (int i = 0; i < 2; i++)
            {
                var reagent = Give(actor, "EmberFruit");
                Assert.True(BrewingService.TryBrew(actor, Factory, new[] { reagent }, out var made, out var result, out var reason), reason);
                Assert.AreEqual("Food", result.Form);
                Assert.False(actor.GetPart<InventoryPart>().Contains(reagent));
                Assert.True(made.GetPart<TonicPart>().PreparedFood);
                Assert.False(made.GetPart<TonicPart>().HasThrowablePayload());
                if (first == null) first = made;
                else Assert.AreSame(first, made);
            }
            Assert.AreEqual(2, first.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, actor.GetPart<InventoryPart>().Objects.Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReloadedDosesKeepTheirDistinctPhysicalAndLiquidThrowOutcomes(bool foodFirst)
        {
            var actor = Actor(); var inventory = actor.GetPart<InventoryPart>();
            Assert.True(inventory.AddObject(Dose(foodFirst)));
            Assert.True(inventory.AddObject(Dose(!foodFirst)));
            actor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(actor);
            inventory = actor.GetPart<InventoryPart>();
            Assert.AreEqual(2, inventory.Objects.Count);
            var food = inventory.Objects.Single(e => e.GetPart<TonicPart>().PreparedFood);
            var drink = inventory.Objects.Single(e => !e.GetPart<TonicPart>().PreparedFood);
            var zone = new Zone("prepared-food-throw");
            Assert.True(zone.AddEntity(actor, 10, 10));
            actor.GetStat("Strength").BaseValue = 16;
            var target = Actor();
            target.GetStat("Hitpoints").Max = 100;
            target.GetStat("Hitpoints").BaseValue = 10;
            Assert.True(zone.AddEntity(target, 14, 10));

            var foodThrow = InventorySystem.ExecuteCommand(new ThrowItemCommand(food, 14, 9), actor, zone);
            Assert.True(foodThrow.Success, foodThrow.ErrorMessage);
            Assert.True(foodThrow.ActionCommitted);
            Assert.AreEqual((14, 9), zone.GetEntityPosition(food));
            Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(10, target.GetStatValue("Hitpoints"), "Thrown food does not splash its healing payload.");
            Assert.False(inventory.Contains(food));
            Assert.True(inventory.Contains(drink));

            var drinkThrow = InventorySystem.ExecuteCommand(new ThrowItemCommand(drink, 14, 10), actor, zone);
            Assert.True(drinkThrow.Success, drinkThrow.ErrorMessage);
            Assert.True(drinkThrow.ActionCommitted);
            Assert.AreEqual(11, target.GetStatValue("Hitpoints"));
            Assert.Zero(drink.GetPart<StackerPart>().StackCount);
            Assert.Null(zone.GetEntityCell(drink));
            Assert.False(inventory.Contains(drink));
            Assert.True(zone.MoveEntity(actor, 14, 9));
            Assert.True(InventorySystem.Pickup(actor, food, zone));
            Assert.True(inventory.Contains(food), "The same uneaten food remains recoverable.");
            Assert.Null(zone.GetEntityCell(food));
            Assert.True(food.GetPart<TonicPart>().PreparedFood);
        }
    }
}

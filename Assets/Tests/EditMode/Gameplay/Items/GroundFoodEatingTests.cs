using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class GroundFoodEatingTests : FiftyWorldFixture
    {
        private const string GroundEat = "EatGroundFood";

        [TestCase(10)]
        [TestCase(11)]
        public void EveryNamedOrdinaryAuthoredFoodCanBeEatenFromItsLoosePhysicalSource(int x)
        {
            var admitted = new List<string>();
            int prepared = 0, raw = 0;
            var foods = Factory.Blueprints.Values.Where(blueprint => blueprint.Parts.ContainsKey("Food")
                && blueprint.Parts.TryGetValue("Render", out var render)
                && render.TryGetValue("DisplayName", out string title) && !string.IsNullOrWhiteSpace(title))
                .OrderBy(blueprint => blueprint.Name, StringComparer.Ordinal);
            Pack.MaxWeight = Pack.GetCarriedWeight();

            foreach (var blueprint in foods)
            {
                var item = FoodOnFloor(blueprint.Name, x);
                var physics = item.GetPart<PhysicsPart>();
                if (physics == null || !physics.Takeable || physics.Solid || !item.HasTag("Item") || item.HasTag("QuestItem")
                    || item.HasTag("Owned") || item.HasPart<ContainerPart>())
                {
                    Assert.True(Zone.RemoveEntity(item));
                    continue;
                }

                admitted.Add(blueprint.Name);
                var food = item.GetPart<FoodPart>();
                bool offersMeal = PreparedMealEffect.Valid(food.MealStat, food.MealBonus, food.MealDuration);
                if (offersMeal) prepared++;
                if (food.Cooking == "Raw") raw++;
                Actor.RemoveEffect<PreparedMealEffect>();
                Actor.GetStat("Hitpoints").BaseValue = 10;
                int hp = Actor.GetStatValue("Hitpoints");
                var row = EatRow(x, blueprint.Name);
                Assert.AreEqual(ActionTime.OneAction, row.Time, blueprint.Name);
                Assert.That(row.Display, Does.Contain("eat one here").IgnoreCase, blueprint.Name);
                Assert.False(Act(item, "Eat"), "the old carried command cannot pay from the floor");
                Assert.True(ChooseRow(row, x, 10), blueprint.Name);
                Assert.IsNull(Zone.GetEntityCell(item), blueprint.Name);
                Assert.False(Pack.Contains(item), blueprint.Name);
                AssertHeal(food, hp, blueprint.Name);
                var meal = Actor.GetEffect<PreparedMealEffect>();
                if (offersMeal)
                {
                    Assert.NotNull(meal, blueprint.Name);
                    Assert.AreEqual((food.MealStat, food.MealBonus), (meal.StatName, meal.AppliedBonus), blueprint.Name);
                }
                else Assert.IsNull(meal, blueprint.Name);
                Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight(), blueprint.Name);
            }

            TestContext.WriteLine($"{admitted.Count} named physical foods at x={x}: {prepared} with prepared buffs, {raw} explicitly raw. {string.Join(", ", admitted)}");
            Assert.That(admitted.Count, Is.GreaterThanOrEqualTo(20));
            Assert.That(prepared, Is.GreaterThanOrEqualTo(5));
            Assert.That(raw, Is.Positive);
            CollectionAssert.IsSubsetOf(new[] { "DriedMeat", "RawMeat", "CookedMeat", "RoastedHearthbulb", "SaltCuredPerch" }, admitted);
        }

        [Test]
        public void TheWorldActionConsumesOneDriedMeatAndPaysOnceWithNoRoomInThePack()
        {
            var ballast = Carry("SalvagedTimber");
            ballast.GetPart<StackerPart>().StackCount = 7;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var item = FoodOnFloor("DriedMeat", 11, 2);
            var food = item.GetPart<FoodPart>();
            var sourceCell = Zone.GetEntityCell(item);
            string sourceId = item.ID;
            Actor.GetStat("Hitpoints").BaseValue = 12;
            int hp = Actor.GetStatValue("Hitpoints");
            var row = EatRow(11);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            var probe = new FoodActionProbe();
            Actor.AddPart(probe);
            Clock.AddEntity(Actor);
            Clock.ProcessUntilPlayerTurn();
            MessageLog.Clear();

            var host = new GameObject("Eat from the ground input test");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.TurnManager = Clock;
                var dispatch = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(dispatch);
                dispatch.Invoke(input, new object[] { row, item, sourceCell, false });

                AssertHeal(food, hp, "dried meat");
                Assert.AreEqual(1, DriedMeatFlavorMessages());
                Assert.AreEqual(1, probe.Turns);
                Assert.Zero(probe.Pickups);
                Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(sourceId, item.ID);
                Assert.AreSame(sourceCell, Zone.GetEntityCell(item));
                CollectionAssert.AreEqual(new[] { ballast }, Pack.Objects);
                Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight());
                int after = Actor.GetStatValue("Hitpoints");
                dispatch.Invoke(input, new object[] { row, item, sourceCell, false });
                Assert.AreEqual(after, Actor.GetStatValue("Hitpoints"));
                Assert.AreEqual(1, probe.Turns);
                Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(1, DriedMeatFlavorMessages());
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void LoosePreparedFoodSharesTheNormalMealReplacementAndPlainFoodPreservesIt()
        {
            int originalHeatResistance = Actor.GetStatValue("HeatResistance");
            Assert.True(Act(Carry("ToastedEmberwheat"), "Eat"));
            var previous = Actor.GetEffect<PreparedMealEffect>();
            Assert.NotNull(previous);
            Assert.AreEqual("HeatResistance", previous.StatName);

            FoodOnFloor("RoastedHearthbulb", 10);
            Assert.True(ChooseRow(EatRow(10), 10, 10));
            var current = Actor.GetEffect<PreparedMealEffect>();
            Assert.NotNull(current);
            Assert.AreEqual(("ColdResistance", 20), (current.StatName, current.AppliedBonus));
            Assert.AreEqual(originalHeatResistance, Actor.GetStatValue("HeatResistance"));

            FoodOnFloor("DriedMeat", 11);
            Assert.True(ChooseRow(EatRow(11), 11, 10));
            Assert.AreSame(current, Actor.GetEffect<PreparedMealEffect>());
            var carried = Carry("RawMeat");
            Assert.False(Actions(carried).Any(row => row.Name == GroundEat));
            Assert.True(Act(carried, "Eat"));
            Assert.False(Pack.Contains(carried));
            Assert.AreSame(current, Actor.GetEffect<PreparedMealEffect>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AReleasedFieldMealHealsAndStopsOrdinaryBleedingOnce(bool keepKitchenHistory)
        {
            var wrappedBlueprints = Factory.Blueprints.Values.Where(blueprint => blueprint.Parts.ContainsKey("FieldMeal"))
                .Select(blueprint => blueprint.Name);
            CollectionAssert.AreEquivalent(new[] { "FieldMeal" }, wrappedBlueprints);
            var meal = Carry("FieldMeal");
            if (keepKitchenHistory)
            {
                meal.Properties["KitchenBatch.Station"] = "prior-kitchen-station";
                meal.Properties["KitchenBatch.Customer"] = Actor.ID;
                meal.IntProperties["KitchenBatch.Ordinal"] = 1;
            }
            Assert.True(Actions(meal).Any(row => row.Name == "Eat" && row.Command == "Eat"));
            DropFood(meal, 11);
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Actor.GetStat("Hitpoints").BaseValue = 8;
            int hp = Actor.GetStatValue("Hitpoints");
            var poison = new PoisonedEffect();
            Assert.True(Actor.ApplyEffect(new BleedingEffect(), null, Zone));
            Assert.True(Actor.ApplyEffect(poison, null, Zone));
            var row = EatRow(11, "wrapped field meal");
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.False(Act(meal, "Eat"));
            Assert.True(ChooseRow(row, 11, 10));
            AssertHeal("3d4", hp, "wrapped field meal");
            Assert.IsNull(Actor.GetEffect<BleedingEffect>());
            Assert.AreSame(poison, Actor.GetEffect<PoisonedEffect>());
            Assert.IsNull(Zone.GetEntityCell(meal));
            Assert.False(Pack.Contains(meal));
            int after = Actor.GetStatValue("Hitpoints");
            Assert.False(Act(meal, row.Command));
            Assert.AreEqual(after, Actor.GetStatValue("Hitpoints"));
        }

        [Test]
        public void MovingWrappedMealDuringCommitPreservesInjuryAndBleedingAndAllowsNormalPackUse()
        {
            var meal = FoodOnFloor("FieldMeal", 11);
            var row = EatRow(11, "wrapped field meal");
            var bleed = new BleedingEffect();
            Assert.True(Actor.ApplyEffect(bleed, null, Zone));
            Actor.GetStat("Hitpoints").BaseValue = 10;
            int hp = Actor.GetStatValue("Hitpoints");
            bool interrupted = false;
            Actor.AddPart(new FoodActionProbe { Command = row.Command, BetweenPaymentAndCommit = () =>
            {
                Actor.GetStat("Hitpoints").BaseValue -= 3;
                Assert.True(Zone.MoveEntity(meal, 10, 10));
                interrupted = true;
            } });

            Assert.False(ChooseRow(row, 11, 10));
            Assert.True(interrupted);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(meal));
            Assert.AreEqual(hp - 3, Actor.GetStatValue("Hitpoints"));
            Assert.AreSame(bleed, Actor.GetEffect<BleedingEffect>());
            Assert.AreEqual(1, meal.GetPart<StackerPart>().StackCount);

            Assert.True(Zone.RemoveEntity(meal));
            Assert.True(Pack.AddObject(meal));
            Assert.True(Act(meal, "Eat"));
            AssertHeal("3d4", hp - 3, "carried field meal");
            Assert.IsNull(Actor.GetEffect<BleedingEffect>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NativeSweetSnackUsesItsEatingPayloadWithoutReturningAVesselOrQuenchingThirst(bool loose)
        {
            var fruit = Carry("EmberFruit");
            Assert.True(BrewingService.TryBrew(Actor, Factory, new[] { fruit }, out var snack, out var recipe, out var reason), reason);
            Assert.AreEqual("Food", recipe.Form);
            Assert.False(Pack.Contains(fruit));
            var tonic = snack.GetPart<TonicPart>();
            Assert.True(tonic.PreparedFood);
            Assert.That(Actions(snack).Any(row => row.Name == "Eat" && row.Command == "ApplyTonic"));
            var thirst = new ParchedEffect { Stacks = 2 };
            Assert.True(Actor.ApplyEffect(thirst, null, Zone));
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue = 10;
            int before = hp.Value;
            if (loose)
            {
                DropFood(snack, 10);
                Pack.MaxWeight = Pack.GetCarriedWeight();
                var row = EatRow(10, "ember-fruit snack");
                Assert.AreEqual(ActionTime.OneAction, row.Time);
                Assert.False(Act(snack, "ApplyTonic"));
                Assert.True(ChooseRow(row, 10, 10));
                Assert.False(Act(snack, row.Command));
            }
            else
            {
                Assert.True(Act(snack, "ApplyTonic"));
                Assert.False(Act(snack, "ApplyTonic"));
            }

            AssertHeal(tonic.Healing, before, "ember-fruit snack");
            Assert.AreSame(thirst, Actor.GetEffect<ParchedEffect>());
            Assert.AreEqual(2, thirst.Stacks);
            Assert.IsEmpty(Pack.Objects);
            Assert.IsNull(Zone.GetEntityCell(snack));
            Assert.Zero(Count("TonicFlask"));
        }

        [Test]
        public void OlderSolidBrewAppliesItsActualStatusOnceWithoutDrinkingOrBreakingAVessel()
        {
            var snack = FoodOnFloor("BrewedTonic", 11, 2);
            var tonic = snack.GetPart<TonicPart>();
            Assert.False(tonic.PreparedFood, "older solid state is carried by the brew form");
            snack.AddPart(new BrewItemPart { Form = "Food", EffectsRaw = "Poison:2" });
            var thirst = new ParchedEffect { Stacks = 2 };
            Assert.True(Actor.ApplyEffect(thirst, null, Zone));
            var row = EatRow(11, "older solid brew");

            Assert.True(ChooseRow(row, 11, 10));
            var poison = Actor.GetEffect<PoisonedEffect>();
            Assert.NotNull(poison);
            Assert.That(poison.Duration, Is.Positive);
            Assert.False(Act(snack, row.Command));
            Assert.AreSame(poison, Actor.GetEffect<PoisonedEffect>());
            Assert.AreEqual(2, thirst.Stacks);
            Assert.AreEqual(1, snack.GetPart<StackerPart>().StackCount);
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(snack));
            Assert.Zero(Count("TonicFlask"));
        }

        [Test]
        public void AFieldMealInAnActualKitchenPickupHolderIsNotLooseFood()
        {
            var meal = FoodOnFloor("FieldMeal", 11);
            var row = EatRow(11, "wrapped field meal");
            var board = Place("ConnectedKitchenPickup", 11, 10);
            var pickup = board.GetPart<ContainerPart>();
            meal.Properties["KitchenBatch.Station"] = "active-kitchen-station";
            meal.Properties["KitchenBatch.Customer"] = Actor.ID;
            meal.IntProperties["KitchenBatch.Ordinal"] = 1;
            Assert.True(Zone.RemoveEntity(meal));
            Assert.True(pickup.AddItem(meal));

            Assert.False(CellMenu(11, 10).Any(action => action.Name == GroundEat));
            Assert.False(Act(meal, row.Command));
            Assert.AreSame(board, meal.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, meal.GetPart<StackerPart>().StackCount);
        }

        [TestCase("HealingTonic", "Drink")]
        [TestCase("ClaspbeanPulp", "Apply")]
        public void OrdinaryTonicsAndTopicalRemediesStillNeedTheirCarriedUse(string blueprint, string packedAction)
        {
            var item = FoodOnFloor(blueprint, 11);
            int hp = Actor.GetStatValue("Hitpoints");
            Assert.False(CellMenu(11, 10).Any(row => row.Name == GroundEat));
            Assert.False(Act(item, "ApplyTonic"));
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
            Assert.True(Zone.RemoveEntity(item));
            Assert.True(Pack.AddObject(item));
            Assert.True(Actions(item).Any(row => row.Name == packedAction && row.Command == "ApplyTonic"));
        }

        [TestCase("moved before dispatch")]
        [TestCase("independent portion loss")]
        [TestCase("outer veto")]
        public void InterruptedGroundEatingPreservesIndependentChangesAndDoesNotHeal(string change)
        {
            var item = FoodOnFloor("DriedMeat", 11, 3);
            var row = EatRow(11);
            Actor.GetStat("Hitpoints").BaseValue = 15;
            int hp = Actor.GetStatValue("Hitpoints"), tick = Clock.TickCount;
            MessageLog.Clear();
            bool tookPortion = false;
            if (change == "moved before dispatch") Assert.True(Zone.MoveEntity(item, 10, 10));
            else if (change == "outer veto") FailAfter();
            else Actor.AddPart(new FoodActionProbe { Command = row.Command, BetweenPaymentAndCommit = () =>
            {
                item.GetPart<StackerPart>().StackCount--;
                Actor.GetStat("Hitpoints").BaseValue -= 3;
                tookPortion = true;
            } });

            Assert.False(Act(item, row.Command));
            Assert.AreEqual(change == "independent portion loss", tookPortion);
            Assert.AreEqual(tookPortion ? 2 : 3, item.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(change == "moved before dispatch" ? (10, 10) : (11, 10), Zone.GetEntityPosition(item));
            Assert.AreEqual(hp - (tookPortion ? 3 : 0), Actor.GetStatValue("Hitpoints"));
            Assert.Zero(DriedMeatFlavorMessages());
            Assert.IsNull(Actor.GetEffect<PreparedMealEffect>());
            Assert.AreEqual(tick, Clock.TickCount);
        }

        [TestCase("owned")]
        [TestCase("reserved crop")]
        [TestCase("reserved freight")]
        [TestCase("merchant stock")]
        [TestCase("locked crate")]
        [TestCase("hidden owner")]
        [TestCase("not loose")]
        public void GroundEatingCannotBypassCustodyOrDisclosure(string change)
        {
            var item = FoodOnFloor("DriedMeat", 11);
            var row = EatRow(11);
            Entity holder = null;
            switch (change)
            {
                case "owned": item.SetTag("Owned"); break;
                case "reserved crop": item.AddPart(new ReserveYieldPart()); break;
                case "reserved freight": item.AddPart(new LocalPorterReservationPart()); break;
                case "merchant stock":
                    Assert.True(Zone.RemoveEntity(item));
                    holder = Place("Merchant");
                    Assert.True(holder.GetPart<InventoryPart>().AddObject(item));
                    break;
                case "locked crate":
                    Assert.True(Zone.RemoveEntity(item));
                    holder = Place("Crate");
                    holder.GetPart<ContainerPart>().Locked = true;
                    Assert.True(holder.GetPart<ContainerPart>().AddItem(item));
                    break;
                case "hidden owner": item.GetPart<RenderPart>().Visible = false; break;
                case "not loose": item.GetPart<PhysicsPart>().Takeable = false; break;
            }

            Assert.False(CellMenu(11, 10).Any(action => action.Name == GroundEat && !action.IsDisabled));
            Assert.False(WorldInteractionSystem.GatherActions(item, Actor).Any(action => action.Name == GroundEat && !action.IsDisabled));
            int hp = Actor.GetStatValue("Hitpoints");
            Assert.False(Act(item, row.Command));
            Assert.False(Act(item, "Eat"));
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
            Assert.AreSame(holder, item.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AStaleFloorActionCannotEatFoodAlsoListedInAnActorInventory(bool listedByMerchant)
        {
            var item = FoodOnFloor("DriedMeat", 11, 2);
            var sourceCell = Zone.GetEntityCell(item);
            var row = EatRow(11);
            var disputedInventory = listedByMerchant ? Place("Merchant", 10, 11).GetPart<InventoryPart>() : Pack;
            Assert.NotNull(disputedInventory);
            // A legacy duplicate listing can disagree with the item's surviving floor physics.
            disputedInventory.Objects.Add(item);
            Assert.IsNull(item.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(sourceCell, Zone.GetEntityCell(item));

            var probe = new FoodActionProbe();
            Actor.AddPart(probe);
            Clock.AddEntity(Actor);
            Clock.ProcessUntilPlayerTurn();
            int tick = Clock.TickCount;
            Actor.GetStat("Hitpoints").BaseValue = 10;
            int hp = Actor.GetStatValue("Hitpoints");
            Assert.False(CellMenu(11, 10).Any(action => action.Name == GroundEat));
            Assert.False(Act(item, row.Command));

            var host = new GameObject("Stale floor food input test");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.TurnManager = Clock;
                var dispatch = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(dispatch);
                dispatch.Invoke(input, new object[] { row, item, sourceCell, false });

                Assert.AreEqual(tick, Clock.TickCount);
                Assert.Zero(probe.Turns);
                Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
                Assert.AreEqual(2, item.GetPart<StackerPart>().StackCount);
                Assert.AreSame(sourceCell, Zone.GetEntityCell(item));
                Assert.True(disputedInventory.Objects.Contains(item));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        private Entity FoodOnFloor(string blueprint, int x, int count = 1)
        {
            var item = Place(blueprint, x, 10);
            item.GetPart<StackerPart>().StackCount = count;
            RevealEatingCells();
            return item;
        }

        private void DropFood(Entity item, int x)
        {
            Assert.True(Pack.RemoveObject(item));
            Assert.True(Zone.AddEntity(item, x, 10));
            RevealEatingCells();
        }

        private void RevealEatingCells()
        {
            foreach (var cell in new[] { Zone.GetCell(10, 10), Zone.GetCell(11, 10) })
                cell.Explored = cell.IsVisible = true;
        }

        private InventoryAction EatRow(int x, string blueprint = "dried meat")
        {
            var row = CellMenu(x, 10).SingleOrDefault(action => action.Name == GroundEat && !action.IsDisabled);
            Assert.NotNull(row, blueprint + " needs an ordinary C action at its exact loose source");
            return row;
        }

        private void AssertHeal(FoodPart food, int before, string message) => AssertHeal(food.Healing, before, message);

        private void AssertHeal(string healing, int before, string message)
        {
            var (dice, sides, bonus) = DiceRoller.Parse(healing);
            var hp = Actor.GetStat("Hitpoints");
            Assert.That(hp.Value, Is.InRange(Math.Min(hp.Max, before + dice + bonus),
                Math.Min(hp.Max, before + dice * sides + bonus)), message);
        }

        private static int DriedMeatFlavorMessages() => MessageLog.GetMessages().Count(message =>
            message.IndexOf("eats dried meat", StringComparison.OrdinalIgnoreCase) >= 0
            || message.IndexOf("eat dried meat", StringComparison.OrdinalIgnoreCase) >= 0);

        private sealed class FoodActionProbe : Part
        {
            public string Command;
            public Action BetweenPaymentAndCommit;
            public int Turns, Pickups;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EndTurn") Turns++;
                if (e.ID == "BeforePickup") Pickups++;
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == Command)
                    BetweenPaymentAndCommit?.Invoke();
                return true;
            }
        }
    }
}

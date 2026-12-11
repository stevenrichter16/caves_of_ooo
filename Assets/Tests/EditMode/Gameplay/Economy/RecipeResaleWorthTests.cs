using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// §13: what the shipped preparation recipes do to the worth of the material they
    /// consume, measured from the real blueprints, and the one sentence that now tells
    /// the player before they spend it.
    /// </summary>
    [TestFixture] public sealed class RecipeResaleWorthTests : FiftyWorldFixture
    {
        private int Worth(string blueprint) =>
            Factory.Blueprints.ContainsKey(blueprint)
                ? Factory.CreateEntity(blueprint)?.GetPart<CommercePart>()?.Value ?? 0 : -1;

        /// <summary>The whole table, so a designer can see which way each recipe runs.</summary>
        [Test]
        public void Receipts_WhatEveryRecipeDoesToTheMaterialsWorth()
        {
            TestContext.WriteLine($"{"recipe",-22} {"material",-16} {"n",2} {"in",4} {"product",-24} {"out",4} {"delta",6}");
            int losses = 0, gains = 0, flat = 0, unsellable = 0;
            foreach (var recipe in PreparationRecipePart.AuthoredRecipes())
            {
                int inUnit = Worth(recipe.Material), outWorth = Worth(recipe.Product);
                Assert.GreaterOrEqual(inUnit, 0, $"{recipe.Id}: the material blueprint {recipe.Material} must exist");
                Assert.GreaterOrEqual(outWorth, 0, $"{recipe.Id}: the product blueprint {recipe.Product} must exist");
                int material = inUnit * recipe.Units, delta = outWorth - material;
                if (outWorth == 0) unsellable++; else if (delta < 0) losses++; else if (delta > 0) gains++; else flat++;
                TestContext.WriteLine($"{recipe.Id,-22} {recipe.Material,-16} {recipe.Units,2} {material,4}"
                    + $" {recipe.Product,-24} {outWorth,4} {delta,6}");
            }
            TestContext.WriteLine($"\n{gains} gain, {losses} lose, {flat} break even, {unsellable} make something no counter buys");
            Assert.Greater(losses + unsellable, 0, "if nothing cost the player worth, this reading proves nothing");
            Assert.Less(gains, PreparationRecipePart.AuthoredRecipes().Count() / 2,
                "most recipes must not be resale plays; they are for using the product");
        }

        /// <summary>The note says what the arithmetic says, for every shipped recipe.</summary>
        [Test]
        public void TheNoteAgreesWithTheRealBlueprintWorths()
        {
            foreach (var recipe in PreparationRecipePart.AuthoredRecipes())
            {
                var stack = Factory.CreateEntity(recipe.Material);
                var stacker = stack.GetPart<StackerPart>();
                if (stacker != null) stacker.StackCount = recipe.Units;
                string note = PreparationRecipePart.ResaleNoteFor(recipe.Id, Factory, stack);
                int material = Worth(recipe.Material) * recipe.Units, product = Worth(recipe.Product);
                TestContext.WriteLine($"{recipe.Id,-22} {material,3} -> {product,3}  \"{note.Trim()}\"");
                string stock = material == 1 ? "1 dram of material becomes" : material + " drams of material become";
                if (product == 0 && material > 0) Assert.That(note, Does.Contain("No counter buys this one"));
                else if (product < material) Assert.That(note, Does.Contain($"Worth less prepared: {stock} {product}."));
                else if (product > material) Assert.That(note, Does.Contain($"Worth more prepared: {stock} {product}."));
                else Assert.IsEmpty(note, $"{recipe.Id} breaks even, so it should say nothing");
            }
        }

        /// <summary>Counter-checks: no note where nothing changes, and none for a stack the
        /// recipe does not belong to.</summary>
        [Test]
        public void TheNoteStaysQuietWhereItHasNothingToSay()
        {
            var timber = Factory.CreateEntity("SalvagedTimber");
            Assert.IsEmpty(PreparationRecipePart.ResaleNoteFor("shape_haft", Factory, timber),
                "one timber becomes a haft of the same worth, so there is nothing to warn about");
            var cord = Factory.CreateEntity("KnotflaxCord");
            Assert.IsEmpty(PreparationRecipePart.ResaleNoteFor("shape_haft", Factory, cord),
                "a recipe reads the worth of its own material, not whatever is in hand");
            Assert.IsEmpty(PreparationRecipePart.ResaleNoteFor("shape_haft", Factory, null));
            Assert.IsEmpty(PreparationRecipePart.ResaleNoteFor("no_such_recipe", Factory, timber));
        }

        /// <summary>And it reaches the player: the offered row for a real stack in a real
        /// pack carries the sentence in its instructions.</summary>
        [Test]
        public void Receipts_TheRowTheWeaverActuallySees()
        {
            var cord = Factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(Pack.AddObject(cord));
            var rows = Actions(cord)
                .Where(row => row.Name == "weave_fish_trap"
                    || row.Name == "bandage" || row.Name == "make_field_satchel").ToArray();
            Assert.IsNotEmpty(rows, "the cord must offer its recipes");
            foreach (var row in rows)
                TestContext.WriteLine($"[{row.Display}] {row.RecipeInstructions}");
            var bandage = rows.Single(row => row.Name == "bandage");
            Assert.That(bandage.RecipeInstructions, Does.Contain("Worth less prepared: 3 drams of material become 2."),
                "a bandage costs a coil worth more than it, and the row says so before you spend it");
            var trap = rows.Single(row => row.Name == "weave_fish_trap");
            Assert.That(trap.RecipeInstructions, Does.Contain("Worth more prepared: 9 drams of material become 10."));
        }
    }
}

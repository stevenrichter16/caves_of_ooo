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
                int material = inUnit * recipe.Units + (recipe.Partner == null ? 0 : Worth(recipe.Partner)), delta = outWorth - material;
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
                int material = Worth(recipe.Material) * recipe.Units + (recipe.Partner == null ? 0 : Worth(recipe.Partner)), product = Worth(recipe.Product);
                TestContext.WriteLine($"{recipe.Id,-22} {material,3} -> {product,3}  \"{note.Trim()}\"");
                string stock = material == 1 ? "1 dram of material becomes" : material + " drams of material become";
                if (product == 0 && material > 0) Assert.That(note, Does.Contain("No counter buys this one"));
                else if (product < material) Assert.That(note, Does.Contain($"Worth less prepared (base worth, not a shop price): {stock} {product}."));
                else if (product > material) Assert.That(note, Does.Contain($"Worth more prepared (base worth, not a shop price): {stock} {product}."));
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
            Assert.That(bandage.RecipeInstructions, Does.Contain("Worth less prepared (base worth, not a shop price): 3 drams of material become 2."),
                "a bandage costs a coil worth more than it, and the row says so before you spend it");
            var trap = rows.Single(row => row.Name == "weave_fish_trap");
            Assert.That(trap.RecipeInstructions, Does.Contain("Worth more prepared (base worth, not a shop price): 9 drams of material become 10."));
        }

        // ════════════════════════════════════════════════════════════════════
        // browsing is read-only
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The recipe list used to build each finished product to read one number from it.
        /// The worth is now read from the baked blueprint, and it must be the same number
        /// the built item carries, for every shipped recipe, inherited values included.
        /// </summary>
        [Test]
        public void TheBlueprintWorthIsTheBuiltItemsWorthForEveryRecipe()
        {
            int inherited = 0;
            foreach (var recipe in PreparationRecipePart.AuthoredRecipes())
            {
                int read = PreparationRecipePart.ProductWorthFor(recipe.Id, Factory), built = Worth(recipe.Product);
                string parent = Factory.Blueprints[recipe.Product].Inherits;
                if (!string.IsNullOrEmpty(parent)) inherited++;
                TestContext.WriteLine($"{recipe.Id,-22} {recipe.Product,-26} blueprint {read,3} built {built,3} inherits {parent}");
                Assert.AreEqual(built, read, $"{recipe.Id}: the blueprint reading must equal the built {recipe.Product}");
            }
            TestContext.WriteLine($"{inherited} products inherit from a parent blueprint");
            Assert.Greater(inherited, 0, "the fixture must include products whose blueprint has a parent");
            Assert.AreEqual(-1, PreparationRecipePart.ProductWorthFor("no_such_recipe", Factory));
        }

        /// <summary>An inherited value is read through the parent: a child that declares no Commerce of its own.</summary>
        [Test]
        public void AnInheritedWorthIsReadThroughTheParent()
        {
            const string json = @"{""Objects"":[
                {""Name"":""WorthParent"",""Parts"":[{""Name"":""Commerce"",""Params"":[{""Key"":""Value"",""Value"":""37""}]}]},
                {""Name"":""WorthChild"",""Inherits"":""WorthParent"",""Parts"":[]},
                {""Name"":""WorthOverride"",""Inherits"":""WorthParent"",""Parts"":[{""Name"":""Commerce"",""Params"":[{""Key"":""Value"",""Value"":""4""}]}]},
                {""Name"":""WorthNone"",""Parts"":[]}]}";
            var factory = new CavesOfOoo.Data.EntityFactory();
            factory.LoadBlueprints(json);
            foreach (var (name, worth) in new[] { ("WorthParent", 37), ("WorthChild", 37), ("WorthOverride", 4), ("WorthNone", 0) })
            {
                Assert.AreEqual(worth, factory.CreateEntity(name).GetPart<CommercePart>()?.Value ?? 0, name + " built");
                Assert.IsTrue(factory.Blueprints[name].Parts.TryGetValue("Commerce", out var fields) == (worth > 0), name);
                if (worth > 0) Assert.AreEqual(worth.ToString(), fields["Value"], name + " baked");
            }
        }

        /// <summary>
        /// Opening the recipe list, closing it and opening it again, twenty times, leaves
        /// the world exactly as it was: the next entity made has the ID it would have had,
        /// the pack and the zone hold the same things, and nothing was logged.
        /// </summary>
        /// <summary>
        /// Making something says what was made. Seen in play on 2026-12-12: four timber
        /// became a camp box and the log said only "You prepare 4 salvaged timber."
        /// </summary>
        [Test]
        public void MakingSomethingNamesIt()
        {
            var timber = Factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 4;
            Assert.IsTrue(Pack.AddObject(timber));
            var row = Actions(timber).FirstOrDefault(action => action.Command == "PrepareRecipe|make_camp_box" && !action.IsDisabled);
            Assert.IsNotNull(row, string.Join(" / ", Actions(timber).Select(action => action.Command + (action.IsDisabled ? " [" + action.DisabledReason + "]" : ""))));
            MessageLog.Clear();
            Assert.IsTrue(Act(timber, row.Command), string.Join(" | ", MessageLog.GetRecent(2)));
            Assert.That(string.Join(" | ", MessageLog.GetRecent(3)), Does.Contain("You prepare 4 salvaged timber: camp box."));
            Assert.IsTrue(Pack.Objects.Any(item => item.BlueprintName == "CampBox"));
        }

        [Test]
        public void BrowsingRecipesTwentyTimesChangesNothing()
        {
            var cord = Factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(Pack.AddObject(cord));
            var timber = Factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 6;
            Assert.IsTrue(Pack.AddObject(timber));

            string Snapshot() => string.Join(",", Pack.Objects.Select(item => $"{item.ID}:{item.BlueprintName}x{item.GetPart<StackerPart>()?.StackCount ?? 1}"))
                + "|" + Zone.GetAllEntities().Count() + "|" + TradeSystem.GetDrams(Actor) + "|" + MessageLog.GetRecent(1).FirstOrDefault();
            string before = Snapshot();
            int probe = int.Parse(Factory.CreateEntity("KnotflaxCord").ID);
            int rowsSeen = 0;
            for (int pass = 0; pass < 20; pass++)
                foreach (var stack in new[] { cord, timber })
                {
                    var rows = Actions(stack).Where(row => row.RecipeInstructions != null).ToArray();
                    rowsSeen += rows.Length;
                    foreach (var row in rows) _ = row.RecipeInstructions + row.RecipeEffects + row.RecipePurpose;
                }
            Assert.Greater(rowsSeen, 100, "the fixture must actually draw recipe rows");
            int after = int.Parse(Factory.CreateEntity("KnotflaxCord").ID);
            TestContext.WriteLine($"{rowsSeen} recipe rows drawn; probe IDs {probe} then {after}");
            Assert.AreEqual(probe + 1, after, "drawing recipe rows must not spend entity IDs");
            Assert.AreEqual(before, Snapshot(), "and must not change the pack, the zone, the purse or the log");
        }
    }
}
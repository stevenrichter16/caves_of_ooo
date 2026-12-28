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

namespace CavesOfOoo.Tests
{
    public abstract class RecipePreviewFixture : CraftingFlowFixture
    {
        EntityFactory oldSeed;
        [SetUp] public void BeginPreview() { oldSeed = SeedPart.Factory; SeedPart.Factory = Factory; }
        [TearDown] public void EndPreview() { SeedPart.Factory = oldSeed; }

        protected IList Rows => (IList)Get("_craftRows");
        protected object Selected => Rows[(int)Get("_craftCursorIndex")];

        protected void OpenRecipes()
        {
            var mode = typeof(InventoryUI).GetNestedType("CraftingMode", BindingFlags.NonPublic);
            ((HashSet<PackRecipeCategory>)Get("_openRecipeSections")).UnionWith(
                (PackRecipeCategory[])Enum.GetValues(typeof(PackRecipeCategory)));
            Call("SwitchCraftingMode", Enum.Parse(mode, "Recipes"));
        }

        protected int Index(string id, Entity item = null) => Enumerable.Range(0, Rows.Count).Single(i =>
            Field(Rows[i], "RecipeAction") is InventoryAction action && action.RecipeId == id
                && (item == null || Field(Rows[i], "Item") == item));

        protected void Select(string id, Entity item = null)
        {
            Set("_craftCursorIndex", Index(id, item));
            Call("Render");
        }

        protected string Screen()
        {
            Canvas.ForceUpdateCanvases();
            return string.Join("\n", UI.GetComponentsInChildren<SkillScreenText>(false).Select(label => label.Content)).Replace('\n', ' ');
        }

        protected void Enter() => Call("ExecutePackRecipe", KeyCode.Return);
    }

    public sealed class CraftWithCopyTests : RecipePreviewFixture
    {
        [TestCase("VenomDagger", false)]
        [TestCase("BurnSalve", false)]
        [TestCase("BurnSalve", true)]
        public void UseTheChosenIngredientEvenWhenTheFirstCopyOwnsTheRow(string product, bool remove)
        {
            var recipe = TinkerRecipeRegistry.GetAllRecipes().Single(r => r.Blueprint == product);
            string chosen = product == "VenomDagger" ? "Dagger" : "TonicFlask";
            var spare = Give(Player, chosen);
            spare.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Travel" });
            var ingredient = Give(Player, chosen);
            foreach (var need in recipe.Needs)
                if (need.Blueprint != chosen)
                    for (int n = 0; n < need.Count; n++) Give(Player, need.Blueprint);
            Call("BeginCraftWith", ingredient, null);
            // The forge fixture also carries leather for an alternate binding.
            // Pick the ordinary recipe, keeping both physical copies in the pack.
            int index = Enumerable.Range(0, Rows.Count).Single(i =>
                Field(Rows[i], "RecipeAction") is InventoryAction action && action.Name == "MakeGear:" + recipe.ID);
            Set("_craftCursorIndex", index);
            Call("Render");
            if (chosen == "Dagger") Assert.AreSame(spare, Field(Selected, "Item"));
            if (remove) Assert.True(Inventory.RemoveObject(ingredient));
            Enter();
            Assert.AreEqual(!remove, UI.ConsumePendingPackRecipeTurn());
            Assert.True(Inventory.Contains(spare));
            Assert.False(Inventory.Contains(ingredient));
            Assert.AreEqual(!remove, Inventory.Objects.Any(i => i.BlueprintName == product));
        }
    }

    public sealed class ReclamationPreviewTests : RecipePreviewFixture
    {
        const string Dismantle = GearDismantling.Command;
        Entity Skin(int drinks)
        {
            var skin = Give(Player, "Waterskin");
            skin.GetPart<WaterskinPart>().Charges = drinks;
            return skin;
        }

        string Label(int index, int width)
        {
            var labels = typeof(InventoryUI).GetMethod("PackRecipeListLabels", BindingFlags.Static | BindingFlags.NonPublic);
            return ((ValueTuple<string, string>)labels.Invoke(null, new[] { Rows[index], width, 1, 1 })).Item1;
        }

        [Test]
        public void OffcutsNameThePieceAndPreferAnEmptySpareWithoutSubstitutingAfterward()
        {
            Give(Player, "Dagger");
            var full = Skin(3);
            var spare = Skin(0);
            var armor = Give(Player, "LeatherArmor");
            OpenRecipes();
            int empty = Index(Dismantle, spare), filled = Index(Dismantle, full);
            Assert.Less(empty, filled);
            foreach (int width in new[] { 32, 47 })
            {
                var labels = new[] { empty, filled, Index("reclaim_leather_armor", armor) }.Select(i => Label(i, width)).ToArray();
                Assert.That(labels.Distinct().Count(), Is.EqualTo(3));
                Assert.That(labels.All(s => s.Length <= width));
                StringAssert.Contains("waterskin (empty)", labels[0]);
                StringAssert.Contains("waterskin (3/3 water)", labels[1]);
            }
            Select(Dismantle, spare);
            Assert.That(Screen(), Does.Contain("LOSE   waterskin (empty)").And.Contain("RECOVER   1 ")
                .And.Contain("offcut").And.Contain("Usable cutting tool"));
            Enter();
            Assert.True(UI.ConsumePendingPackRecipeTurn());
            Assert.False(Inventory.Contains(spare));
            Assert.True(Inventory.Contains(armor));
            Assert.True(Inventory.Contains(full));
            Assert.AreEqual(3, full.GetPart<WaterskinPart>().Charges);
            Assert.AreEqual(1, Inventory.Objects.Single(x => x.BlueprintName == "CuredLeatherOffcut").GetPart<StackerPart>().StackCount);
            UI.RefreshAfterPackRecipe();
            Assert.Null(Field(Selected, "RecipeAction"), "Another Enter must not spend another piece.");
        }

        [Test]
        public void FullWaterskinNamesTheLossInBothViewsAndDefaultsToKeep()
        {
            Give(Player, "Dagger");
            var full = Skin(3);
            OpenRecipes();
            Select(Dismantle, full);
            string offcut = MaterialProcessActions.Label(Factory, "CuredLeatherOffcut");
            Assert.That(Screen(), Does.Contain("LOSE   waterskin (3/3 water)").And.Contain("RECOVER   1 " + offcut).And.Contain("REVIEW LOSS"));
            Assert.That(UI.SelectedDecisionDetails(), Does.Contain("Lose waterskin (3/3 water)").And.Contain("Recover 1 " + offcut));
            Enter();
            Assert.True((bool)Get("_ledgerCommandsOpen"));
            Assert.That(Screen(), Does.Contain("Keep waterskin (3/3 water)").And.Contain("Destroy waterskin (3/3 water)"));
            Assert.AreEqual(0, Get("_ledgerCommandIndex"));
            Call("ExecuteLedgerCommand", 0);
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(full));
            Assert.AreEqual(3, full.GetPart<WaterskinPart>().Charges);
            Enter();
            Call("ExecuteLedgerCommand", 1);
            Assert.True(UI.ConsumePendingPackRecipeTurn());
            Assert.False(UI.ConsumePendingPackRecipeTurn());
            Assert.False(Inventory.Contains(full));
            Assert.AreEqual(1, Inventory.Objects.Count(x => x.BlueprintName == "CuredLeatherOffcut"));
        }

        [TestCase(false)] [TestCase(true)]
        public void ChangedContentsNeverSpendTheOriginalOrAReplacement(bool swap)
        {
            Give(Player, "Dagger");
            var full = Skin(3);
            OpenRecipes();
            Select(Dismantle, full);
            Enter();
            Assert.True((bool)Get("_ledgerCommandsOpen"));
            if (swap)
            {
                Assert.True(Inventory.RemoveObject(full));
                Skin(3);
            }
            else full.GetPart<WaterskinPart>().Charges--;
            var before = Inventory.Objects.ToArray();
            Call("ExecuteLedgerCommand", 1);
            CollectionAssert.AreEqual(before, Inventory.Objects);
            Assert.False(UI.ConsumePendingEverydayTurn());
            StringAssert.Contains("changed", (string)Get("_actionStatus"));
        }

        [Test]
        public void IdenticalEmptiesAreNumberedAndFillingTheSelectedOneInvalidatesThePreview()
        {
            Give(Player, "Dagger");
            var first = Skin(0);
            var second = Skin(0);
            OpenRecipes();
            Assert.AreNotEqual(Label(Index(Dismantle, first), 32), Label(Index(Dismantle, second), 32));
            Select(Dismantle, first);
            first.GetPart<WaterskinPart>().Charges = 1;
            StringAssert.Contains("changed", UI.SelectedDecisionDetails());
            Enter();
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(first));
            Assert.True(Inventory.Contains(second));
            StringAssert.Contains("changed", (string)Get("_actionStatus"));
        }

        [Test]
        public void TheItemActionCannotBypassReviewOrSpendAChangedInput()
        {
            Give(Player, "Dagger");
            var skin = Skin(2);
            Assert.True(UI.ReopenItemActionPopupFor(skin));
            var rows = (IList)Field(Get("_itemActionPopup"), "Actions");
            int index = Enumerable.Range(0, rows.Count).Single(i => (string)Field(rows[i], "Command") == Dismantle);
            Call("ExecuteItemAction", index);
            Assert.True((bool)Get("_ledgerCommandsOpen"));
            Assert.False(UI.ConsumePendingEverydayTurn());
            skin.GetPart<WaterskinPart>().Charges = 0;
            Call("ExecuteLedgerCommand", 1);
            Assert.True(Inventory.Contains(skin));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [TestCase("PlateArmor")] [TestCase("SpringTrap")] [TestCase("Dagger")]
        public void CostlyLoadedOrEnhancedGearRequiresDeliberateConfirmation(string blueprint)
        {
            var item = blueprint == "Dagger" ? Infused(1) : Item(blueprint);
            if (item.GetPart<SpringTrapKitPart>() is { } trap) { trap.Loaded = "FireMoss"; trap.Kind = "heat"; }
            Assert.True(Inventory.AddObject(item));
            OpenRecipes();
            Select(Dismantle, item);
            Enter();
            Assert.True((bool)Get("_ledgerCommandsOpen"));
            Assert.True(Inventory.Contains(item));
            Assert.False(UI.ConsumePendingEverydayTurn());
            if (blueprint == "SpringTrap") StringAssert.Contains("spring trap (fire-moss)", Screen());
        }

        [Test]
        public void APlainCudgelStillTakesOneStep()
        {
            Give(Player, "Dagger");
            var item = Give(Player, "Cudgel");
            OpenRecipes();
            Select(Dismantle, item);
            Enter();
            Assert.False((bool)Get("_ledgerCommandsOpen"));
            Assert.True(UI.ConsumePendingPackRecipeTurn());
            Assert.False(Inventory.Contains(item));
        }
    }

    public sealed class SlingRecipePreviewTests : RecipePreviewFixture
    {
        const string Recipe = "sling_fork_ShortBlades";

        [TestCase("ShortBlades")] [TestCase("LongBlades")] [TestCase("Axes")] [TestCase("Cudgels")]
        [TestCase("Glaives")] [TestCase("Cutting")] [TestCase("Improvised")]
        public void EveryLauncherExplainsTheFitBeforeSpendingAndCanBeMadeForTrade(string family)
        {
            var cord = Carry("KnotflaxCord", 1);
            var haft = Give(Player, "FieldHaftComponent");
            OpenRecipes();
            Select("sling_fork_" + family, cord);
            foreach (var view in new[] { Screen(), UI.SelectedDecisionDetails() })
                Assert.That(view, Does.Contain("Slingshot attachment").And.Contain("first socket")
                    .And.Contain("frame brace").And.Contain("Strength 18").And.Contain("No usable slingshot"));
            Assert.True(Inventory.Contains(haft));
            Enter();
            Assert.True(UI.ConsumePendingPackRecipeTurn());
            Assert.False(Inventory.Contains(cord));
            Assert.False(Inventory.Contains(haft));
            Assert.AreEqual(1, Inventory.Objects.Count(item => item.BlueprintName == "SlingFork" + family));
        }

        [Test]
        public void AReferenceExplainsTheFrameWithoutRevealingOtherRecipesOrSpendingAnything()
        {
            var book = new RecipeKnowledgePart { KnownIds = new[] { Recipe, "sling_brace" } };
            Player.AddPart(book);
            var before = Inventory.Objects.ToArray();
            OpenRecipes();
            Select(Recipe);
            Assert.That(Screen(), Does.Contain("Slingshot attachment").And.Contain("Strength 18"));
            Select("sling_brace");
            Assert.That(UI.SelectedDecisionDetails(), Does.Contain("second launcher socket").And.Contain("Strength 18"));
            Assert.AreEqual(2, Rows.Cast<object>().Count(row => Field(row, "RecipeAction") != null));
            CollectionAssert.AreEqual(new[] { Recipe, "sling_brace" }, book.KnownIds);
            CollectionAssert.AreEqual(before, Inventory.Objects);
        }

        [Test]
        public void PreviewReusesTheFittingRulesAndFindsAnOpenFrameAmongBlockedOnes()
        {
            var cord = Carry("KnotflaxCord", 1);
            Give(Player, "FieldHaftComponent");
            var frame = Give(Player, "Slingshot");
            var gear = frame.GetPart<SlingGearPart>();
            Give(Player, "SlingForkShortBlades");
            OpenRecipes();
            Select(Recipe, cord);
            string Fit() => UI.SelectedDecisionDetails();
            InventoryAction Option() => InventorySystem.GetActions(Player, frame).SingleOrDefault(a => a.Name == "FitSling");
            StringAssert.Contains("Fits the first socket", Fit());
            Assert.False(Option().IsDisabled);
            gear.First = "Axes";
            StringAssert.Contains(Option().DisabledReason, Fit());
            gear.Braced = true;
            Player.GetStat("Strength").BaseValue = SlingGearPart.SecondStrength - 1;
            StringAssert.Contains(Option().DisabledReason, Fit());
            Player.GetStat("Strength").BaseValue++;
            StringAssert.Contains("Fits the second socket", Fit());
            Assert.False(Option().IsDisabled);
            gear.Second = "Cudgels";
            StringAssert.Contains(Option().DisabledReason, Fit());
            gear.Second = "ShortBlades";
            Assert.Null(Option());
            StringAssert.Contains("already fitted", Fit());
            Give(Player, "Slingshot");
            StringAssert.Contains("Fits the first socket", Fit());
            Assert.False(UI.ConsumePendingEverydayTurn());
        }
    }
}

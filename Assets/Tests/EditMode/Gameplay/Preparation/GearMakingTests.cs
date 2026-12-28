using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Tinkering recipes paid for with carried goods, and the raw iron and hides that start them.</summary>
    public sealed class GearMakingTests : FiftySecondPreparationFixture
    {
        [SetUp] public void Recipes() { TinkerRecipeRegistry.ResetForTests(); TinkerRecipeRegistry.EnsureInitialized(); Pack.MaxWeight = 2000; }
        [TearDown] public void Forget() => TinkerRecipeRegistry.ResetForTests();

        static TinkerRecipe[] All => TinkerRecipeRegistry.GetAllRecipes().Where(r => r.Needs.Count > 0).ToArray();
        static TinkerRecipe[] Builds => All.Where(GearMaking.IsBuild).ToArray();
        static TinkerRecipe[] Upgrades => All.Where(r => !GearMaking.IsBuild(r)).ToArray();
        static TinkerRecipe Making(string blueprint) => Builds.First(r => r.Blueprint == blueprint);
        static int Value(Entity item) => item.GetPart<CommercePart>()?.Value ?? 0;
        void Supply(TinkerRecipe recipe)
        {
            foreach (var need in recipe.Needs)
            {
                int left = need.Count;
                while (left > 0)
                {
                    var item = Factory.CreateEntity(need.Blueprint);
                    int put = item.GetPart<StackerPart>() is StackerPart stack ? stack.StackCount = Math.Min(left, stack.MaxStack) : 1;
                    Assert.True(Pack.AddObject(item), need.Blueprint);
                    left -= put;
                }
            }
        }
        [TestCase("OakHaftComponent", true)]
        [TestCase("Cudgel", true)]
        [TestCase("Buckler", false)]
        [TestCase("WillowHaftComponent", false)]
        public void AHatchetCanShapeOnlyAllTimberRecipes(string product, bool woodOnly)
        {
            foreach (var tool in Pack.Objects.Where(e => e.HasPart<CuttingToolPart>()).ToArray()) Pack.RemoveObject(tool);
            var recipe = Making(product);
            Supply(recipe);
            var timber = Main(recipe);
            var axe = Carry("Hatchet");
            var row = Row(timber, recipe);
            Assert.AreEqual(!woodOnly, row.IsDisabled);
            var reference = PackRecipeCatalog.Build(Factory).Actions.Single(a => a.RecipeId == "tinker:" + recipe.ID);
            Assert.AreEqual(woodOnly, reference.RecipeInstructions.Contains("hatchet"));
            int stock = PackCount("SalvagedTimber"), made = PackCount(product);
            if (!woodOnly)
            {
                Assert.False(Act(timber, "MakeGear|" + recipe.ID));
                Assert.AreEqual(stock, PackCount("SalvagedTimber"));
                return;
            }

            string command = row.Command;
            Pack.RemoveObject(axe);
            Assert.False(Act(timber, command));
            Assert.AreEqual(stock, PackCount("SalvagedTimber"));
            Assert.True(Pack.AddObject(axe));
            Assert.True(Act(timber, command));
            Assert.AreEqual(stock - recipe.Needs[0].Count, PackCount("SalvagedTimber"));
            Assert.AreEqual(made + 1, PackCount(product));
            CollectionAssert.Contains(Pack.Objects, axe);
        }

        void Workplace() { Forge(); Place("Campfire", 9, 11); Tool(); }
        Entity knife;
        void Tool() { knife = Carry("ShortSword"); knife.Tags["NoTrade"] = ""; }
        InventoryAction Row(Entity item, TinkerRecipe recipe) => Actions(item).SingleOrDefault(a => a.RecipeId == "tinker:" + recipe.ID);
        Entity Main(TinkerRecipe recipe) => Pack.Objects.First(e => e.BlueprintName == recipe.Needs[0].Blueprint && e != knife);
        string Holdings() => string.Join(",", Pack.Objects.Select(e => e.BlueprintName + "x" + (e.GetPart<StackerPart>()?.StackCount ?? 1)).OrderBy(s => s));

        [Test] public void EveryRecipeCanBeWorkedFromItsMaterialsAndSpendsExactlyThem()
        {
            Assert.Greater(Builds.Length, 55);
            Workplace();
            foreach (var recipe in Builds)
            {
                string before = Holdings(); int made = PackCount(recipe.Blueprint);
                Supply(recipe);
                var row = Row(Main(recipe), recipe);
                Assert.NotNull(row, recipe.ID); Assert.False(row.IsDisabled, recipe.ID + " " + row.DisabledReason);
                Assert.True(Act(Main(recipe), row.Command), recipe.ID);
                Assert.AreEqual(made + recipe.NumberMade, PackCount(recipe.Blueprint), recipe.ID);
                foreach (var made1 in Pack.Objects.Where(e => e.BlueprintName == recipe.Blueprint && e != knife).ToArray()) Pack.RemoveObject(made1);
                Assert.AreEqual(before, Holdings(), recipe.ID + " leaves nothing over");
            }
        }

        [TestCase("BurnSalve")] [TestCase("Antidote")]
        public void MedicalRecipesSpendOnlyEmptyFlasksEvenWhenAnotherIsListedFirst(string product)
        {
            var full = Carry("TonicFlask");
            var contents = full.GetPart<LiquidVesselPart>();
            contents.Volume = contents.Capacity;
            contents.LiquidId = "water";
            var recipe = Making(product);
            Supply(recipe);
            var empty = Pack.Objects.Single(item => item.BlueprintName == "TonicFlask" && item != full);
            var source = Main(recipe);
            var row = Row(source, recipe);
            Assert.NotNull(row);
            var needs = PackRecipeRequirements.Read(Factory, Actor, row, source);
            CollectionAssert.Contains(needs.Ingredients, ("empty tonic flask", 1, 1));
            Assert.False(GearMaking.Spends(row.Command, full));
            Assert.True(GearMaking.Spends(row.Command, empty));

            var spare = empty.GetPart<LiquidVesselPart>();
            spare.Volume = 1;
            spare.LiquidId = "water";
            Assert.False(Act(source, row.Command), "A newly filled flask is no longer a valid payment.");
            Assert.AreEqual(0, GearMaking.Count(Actor, "TonicFlask"));
            spare.Volume = 0;
            spare.LiquidId = "";
            Assert.True(Act(source, row.Command));
            Assert.True(Pack.Contains(full));
            Assert.False(Pack.Contains(empty));
            Assert.AreEqual(contents.Capacity, contents.Volume);
            Assert.AreEqual("water", contents.LiquidId);
            Assert.AreEqual(1, PackCount(product));
        }

        [Test] public void NothingMadeIsWorthMoreThanWhatWentIn()
        {
            foreach (var recipe in Builds)
                Assert.GreaterOrEqual(recipe.Needs.Sum(n => n.Count * Value(Factory.CreateEntity(n.Blueprint))),
                    recipe.NumberMade * Value(Factory.CreateEntity(recipe.Blueprint)), recipe.ID);
        }

        [Test] public void MakingAndTakingApartNeverReturnsMoreMaterialThanItUsed()
        {
            foreach (var recipe in Builds)
            {
                if (!GearDismantling.TryYield(Factory.CreateEntity(recipe.Blueprint), Factory, out var yield)) continue;
                var used = new Dictionary<string, int>(); Expand(recipe, 1, used);
                Assert.True(used.TryGetValue(yield.Output, out int most) && yield.Count * recipe.NumberMade <= most
                    || yield.Count * recipe.NumberMade * Value(Factory.CreateEntity(yield.Output)) <= Value(Factory.CreateEntity(recipe.Blueprint)) * recipe.NumberMade,
                    recipe.ID + " gives " + yield.Count + " " + yield.Output);
            }
            void Expand(TinkerRecipe recipe, int times, Dictionary<string, int> used)
            {
                foreach (var need in recipe.Needs)
                {
                    used[need.Blueprint] = (used.TryGetValue(need.Blueprint, out int n) ? n : 0) + need.Count * times;
                    var inner = Builds.FirstOrDefault(r => r.Blueprint == need.Blueprint);
                    if (inner != null) Expand(inner, need.Count * times, used);
                }
            }
        }

        [TestCase("Dagger", "forge")] [TestCase("LeatherBoots", "knife")] [TestCase("CuredLeatherOffcut", "fire")]
        public void WithoutThePlaceOrToolNothingIsSpent(string blueprint, string needed)
        {
            foreach (var tool in Pack.Objects.Where(e => e.HasPart<CuttingToolPart>()).ToArray()) Pack.RemoveObject(tool);
            var recipe = Making(blueprint); Supply(recipe); string before = Holdings();
            var row = Row(Main(recipe), recipe);
            Assert.True(row.IsDisabled); StringAssert.Contains(needed, row.DisabledReason);
            Assert.False(Act(Main(recipe), "MakeGear|" + recipe.ID)); Assert.AreEqual(before, Holdings());
        }

        [Test] public void OneUnitShortMeansNoRowAndNoLoss()
        {
            Workplace(); Stock("RecoveredIronBlank", 2); Stock("KnotflaxCord"); string before = Holdings();
            Assert.Null(Row(Packed("RecoveredIronBlank"), Making("LongSword"))); Assert.NotNull(Row(Packed("RecoveredIronBlank"), Making("ShortSword")));
            Assert.False(Act(Packed("RecoveredIronBlank"), "MakeGear|" + Making("LongSword").ID)); Assert.AreEqual(before, Holdings());
        }

        [Test] public void AFailureAfterwardsPutsEverythingBack()
        {
            Workplace(); var recipe = Making("Dagger"); Supply(recipe); string before = Holdings(); FailAfter();
            try { Act(Main(recipe), "MakeGear|" + recipe.ID); } catch (Exception) { }
            Assert.AreEqual(before, Holdings());
        }

        [Test] public void AFailureAfterwardsUndoesAnImprovement()
        {
            foreach (var recipe in Upgrades)
            {
                var piece = Factory.CreateEntity(recipe.TargetPart == "MeleeWeapon" ? "LongSword" : "ChainMail"); Assert.True(Pack.AddObject(piece));
                Supply(recipe);
            }
            Workplace(); string before = Holdings(); FailAfter();
            foreach (var recipe in Upgrades)
            {
                var piece = Packed(recipe.TargetPart == "MeleeWeapon" ? "LongSword" : "ChainMail");
                string sheet = Sheet(piece);
                try { Act(piece, "ImproveGear|" + recipe.ID); } catch (Exception) { }
                Assert.AreEqual(sheet, Sheet(piece), recipe.ID); Assert.AreEqual(before, Holdings(), recipe.ID);
            }
        }
        static string Sheet(Entity e) => string.Join("|", e.GetDisplayName(), e.GetPart<ArmorPart>()?.AV, e.GetPart<ArmorPart>()?.DV,
            e.GetPart<ArmorPart>()?.SpeedPenalty, e.GetPart<MeleeWeaponPart>()?.PenBonus, e.GetPart<EquippablePart>()?.EquipBonuses,
            string.Join(",", e.Tags.Keys.OrderBy(k => k)), string.Join(",", e.IntProperties.Keys.OrderBy(k => k)));

        // Iron takes two different improvements (MaterialTraitTests); none is ever done twice.
        [Test] public void EveryImprovementChangesItsPieceOnceAndOnlyOnce()
        {
            Assert.AreEqual(6, Upgrades.Length); Workplace();
            foreach (var recipe in Upgrades)
            {
                var piece = Factory.CreateEntity(recipe.TargetPart == "MeleeWeapon" ? "LongSword" : "ChainMail"); Assert.True(Pack.AddObject(piece));
                Supply(recipe); Supply(recipe); string sheet = Sheet(piece);
                Assert.True(Act(piece, Row(piece, recipe).Command), recipe.ID); Assert.AreNotEqual(sheet, Sheet(piece));
                string after = Holdings();
                Assert.Null(Row(piece, recipe), recipe.ID); Assert.False(Act(piece, "ImproveGear|" + recipe.ID));
                Assert.AreEqual(after, Holdings()); Pack.RemoveObject(piece);
            }
        }

        [Test] public void OnlyAnEdgeCanBeSharpened()
        {
            Workplace(); var sharp = Upgrades.Single(r => r.ID == "mod_sharp_melee"); Supply(sharp);
            Assert.Null(Row(Carry("Mace"), sharp)); Assert.False(Act(Packed("Mace"), "ImproveGear|" + sharp.ID));
            Assert.NotNull(Row(Carry("LongSword"), sharp));
        }

        [Test] public void GearYouImprovedOrBorrowedIsNeverUsedUpAsMaterial()
        {
            Workplace(); var recipe = Making("FlamingSword"); Supply(recipe);
            var sword = Packed("LongSword"); Assert.NotNull(Row(sword, recipe));
            sword.SetIntProperty("ModificationCount", 1); Assert.Null(Row(sword, recipe)); Assert.False(Act(sword, "MakeGear|" + recipe.ID));
            sword.IntProperties.Remove("ModificationCount"); sword.AddPart(new RentalPart { InkPaid = 1, LessorBlueprintName = "Quartermaster" });
            Assert.Null(Row(sword, recipe)); Assert.False(Act(sword, "MakeGear|" + recipe.ID)); Assert.AreEqual(1, PackCount("LongSword"));
        }

        [Test] public void AnImprovedPieceStaysApartFromPlainOnes()
        {
            Workplace(); var sharp = Upgrades.Single(r => r.ID == "mod_sharp_melee"); Supply(sharp);
            var dagger = Carry("Dagger"); Assert.True(Act(dagger, Row(dagger, sharp).Command));
            var plain = Factory.CreateEntity("Dagger"); Assert.True(Pack.AddObject(plain));
            Assert.AreEqual(2, Pack.Objects.Count(e => e.BlueprintName == "Dagger"));
        }

        [Test] public void TheRecipeListNamesGoodsAndPlacesNeverBits()
        {
            var rows = PackRecipeCatalog.Build(Factory).Actions.Where(a => a.RecipeId?.StartsWith("tinker:") == true).ToArray();
            CollectionAssert.AreEquivalent(All.Select(r => "tinker:" + r.ID), rows.Select(r => r.RecipeId));
            foreach (var row in rows)
            {
                string text = row.Display + " " + row.RecipeInstructions + " " + row.DisabledReason;
                StringAssert.DoesNotContain("bits", text.ToLowerInvariant(), row.RecipeId); StringAssert.DoesNotContain("Tinkering tab", text);
                StringAssert.Contains(" × ", text, row.RecipeId);
            }
        }

        [Test] public void TheRecipeListCountsWhatYouCarry()
        {
            Stock("RecoveredIronBlank", 2);
            var recipe = Making("LongSword");
            var row = PackRecipeCatalog.Build(Factory).Actions.Single(a => a.RecipeId == "tinker:" + recipe.ID);
            var needs = PackRecipeRequirements.Read(Factory, Actor, row, null);
            Assert.True(needs.Ingredients.Any(i => i.ToString().Contains("2")), string.Join(";", needs.Ingredients));
            Assert.True(needs.Tools.Any(t => t.Contains("forge")));
        }

        [Test] public void TheOldBitServiceCannotMakeTheseForNothing()
        {
            foreach (var recipe in All.Where(r => string.IsNullOrEmpty(r.Cost)))
            {
                var tinker = Factory.CreateEntity("Player"); var bits = new BitLockerPart(); tinker.AddPart(bits); bits.LearnRecipe(recipe.ID);
                Assert.False(TinkeringService.TryCraft(tinker, Factory, recipe.ID, out _, out string why)); StringAssert.Contains("materials", why);
            }
        }

        // ── taking made goods apart ─────────────────────────────────────

        [TestCase("SoundingRod", "RecoveredIronBlank", 1)] [TestCase("CampBox", "SalvagedTimber", 3)] [TestCase("Waterskin", "CuredLeatherOffcut", 1)]
        public void OtherMadeGoodsComeApartToo(string goods, string output, int count)
        {
            Workplace(); var item = Carry(goods); int before = PackCount(output);
            Assert.True(Act(item, "DismantleGear"), goods); Assert.Zero(PackCount(goods)); Assert.AreEqual(before + count, PackCount(output));
        }

        [Test] public void ABoxWithSomethingInItIsLeftAlone()
        {
            Workplace(); var box = Carry("CampBox"); Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("Bone")));
            Assert.False(Act(box, "DismantleGear")); Assert.AreEqual(1, PackCount("CampBox"));
        }

        [TestCase("RecoveredIronBlank")] [TestCase("CuredLeatherOffcut")] [TestCase("Torch")] [TestCase("LanternOil")] [TestCase("Antidote")]
        public void MaterialsAndMixturesDoNot(string goods)
        {
            Workplace(); var item = Carry(goods);
            Assert.False(Act(item, "DismantleGear")); Assert.AreEqual(1, PackCount(goods));
        }

        // ── schematics ──────────────────────────────────────────────────

        [Test] public void StudyingASchematicListsItsPattern()
        {
            var known = Actor.GetPart<RecipeKnowledgePart>(); if (known != null) Actor.RemovePart(known);
            var recipe = Making("LongSword"); var paper = Carry("Dagger"); paper.AddPart(new SchematicPart { RecipeID = recipe.ID });
            MessageLog.Clear();
            Assert.True(Act(paper, "StudySchematic"));
            StringAssert.Contains(recipe.DisplayName, MessageLog.ConsumeAnnouncement());
            Assert.True(Actor.GetPart<RecipeKnowledgePart>().Knows("tinker:" + recipe.ID));
            Assert.False(Actor.GetPart<RecipeKnowledgePart>().Knows("tinker:" + Making("Greatsword").ID));
        }

        // ── raw iron and hides ──────────────────────────────────────────

        [Test] public void ADugSeamBecomesAWeapon()
        {
            Workplace(); Assert.True(Act(Place("IronSeep"), "Harvest")); Assert.GreaterOrEqual(PackCount("IronLump"), 3);
            Assert.True(Act(Packed("IronLump"), "MakeGear|smelt_iron_lumps")); Assert.AreEqual(1, PackCount("RecoveredIronBlank"));
            Stock("KnotflaxCord"); Assert.True(Act(Packed("RecoveredIronBlank"), "MakeGear|" + Making("Dagger").ID)); Assert.AreEqual(1, PackCount("Dagger"));
        }

        [Test] public void LargeBeastsLeaveHides()
        {
            foreach (string name in new[] { "DesertProwler", "BrittleHound", "JungleStalker", "PaleStalker", "CanopyStrangler", "Riverwarden" })
            {
                var corpse = Factory.CreateEntity(name).GetPart<CorpsePart>();
                Assert.AreEqual("RawHide", corpse.HarvestBlueprint, name); Assert.AreEqual("CreatureCorpse", corpse.CorpseBlueprint, name); Assert.AreEqual(100, corpse.CorpseChance, name);
            }
            Assert.AreEqual("RawMeat", Factory.CreateEntity("CaveBear").GetPart<CorpsePart>().HarvestBlueprint);
        }
    }
}

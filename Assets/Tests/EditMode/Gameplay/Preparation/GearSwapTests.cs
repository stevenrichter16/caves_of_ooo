using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>One recipe, several materials: what goes in changes what comes out.</summary>
    public sealed class GearSwapTests : FiftySecondPreparationFixture
    {
        const string Iron = "RecoveredIronBlank", Choir = "ChoirIron", Stone = "Tepuibone", Bones = "Bone", Cord = "KnotflaxCord", Leather = "CuredLeatherOffcut", Shell = "ShellPlate";
        Entity knife;
        [SetUp] public void Recipes()
        {
            TinkerRecipeRegistry.ResetForTests(); TinkerRecipeRegistry.EnsureInitialized(); Pack.MaxWeight = 4000;
            knife = Carry("ShortSword"); knife.Tags["NoTrade"] = "";
        }
        [TearDown] public void Forget() => TinkerRecipeRegistry.ResetForTests();

        static TinkerRecipe Making(string blueprint) => TinkerRecipeRegistry.GetAllRecipes()
            .First(r => r.Needs.Count > 0 && GearMaking.IsBuild(r) && r.Blueprint == blueprint);
        static TinkerRecipe[] Builds => TinkerRecipeRegistry.GetAllRecipes().Where(r => r.Needs.Count > 0 && GearMaking.IsBuild(r)).ToArray();
        InventoryAction[] Rows(Entity item, string blueprint) => Actions(item).Where(a => a.RecipeId == "tinker:" + Making(blueprint).ID).ToArray();
        InventoryAction Row(Entity item, string blueprint) => Rows(item, blueprint).Single();
        void Give(string blueprint, int count)
        {
            while (count > 0)
            {
                var item = Factory.CreateEntity(blueprint);
                int put = item.GetPart<StackerPart>() is StackerPart stack ? stack.StackCount = Math.Min(count, stack.MaxStack) : 1;
                Assert.True(Pack.AddObject(item), blueprint); count -= put;
            }
        }
        // The other materials of a recipe, without its main one.
        void Rest(string blueprint) { foreach (var need in Making(blueprint).Needs.Skip(1)) Give(need.Blueprint, need.Count); }
        Entity Made(string blueprint) => Pack.Objects.Single(e => e.BlueprintName == blueprint && e != knife);
        Entity Make(string blueprint, string with, int count)
        {
            Give(with, count); Rest(blueprint);
            var row = Rows(Packed(with), blueprint).First();
            Assert.False(row.IsDisabled, row.DisabledReason);
            Assert.True(Act(Packed(with), row.Command), row.Command);
            return Made(blueprint);
        }
        static MeleeWeaponPart Weapon(Entity item) => item.GetPart<MeleeWeaponPart>();
        static int Weight(Entity item) => item.GetPart<PhysicsPart>().Weight;
        static int Value(Entity item) => item.GetPart<CommercePart>()?.Value ?? 0;
        string Holdings() => string.Join(",", Pack.Objects.Select(e => e.BlueprintName + "x" + (e.GetPart<StackerPart>()?.StackCount ?? 1)).OrderBy(s => s));

        // ── what each material changes ──────────────────────────────────

        [Test] public void IronIsStillExactlyTheOrdinaryThing()
        {
            Forge(); var made = Make("Dagger", Iron, 1); var plain = Factory.CreateEntity("Dagger");
            Assert.AreEqual(plain.GetDisplayName(), made.GetDisplayName()); Assert.AreEqual(Weight(plain), Weight(made)); Assert.AreEqual(Value(plain), Value(made));
            Assert.AreEqual(Weapon(plain).BaseDamage, Weapon(made).BaseDamage); Assert.AreEqual(Weapon(plain).PenBonus, Weapon(made).PenBonus);
            Assert.True(made.GetPart<StackerPart>().CanStackWith(plain));
        }

        [Test] public void ChoirIronIsHeavierLandsHarderAndTroublesFungus()
        {
            Forge(); var made = Make("LongSword", Choir, 3); var plain = Factory.CreateEntity("LongSword");
            Assert.AreEqual("choir-iron long sword", made.GetDisplayName());
            Assert.Greater(Weight(made), Weight(plain)); Assert.AreEqual("1d8+1", Weapon(made).BaseDamage); Assert.AreEqual(Weapon(plain).PenBonus, Weapon(made).PenBonus);
            Assert.AreEqual("Fungal", made.GetPart<EnhancementChoirIron>().TargetMaterialTag); Assert.Null(plain.GetPart<EnhancementChoirIron>());
            Assert.True(ObjectStatusMatrix.IsConductiveMaterial(made.GetPart<MaterialPart>()));
        }

        [Test] public void TepuiboneIsBluntButHardAndCarriesNoCharge()
        {
            Forge(); var sword = Make("LongSword", Stone, 3); var plain = Factory.CreateEntity("LongSword");
            Assert.AreEqual("tepuibone long sword", sword.GetDisplayName());
            Assert.AreEqual(Weapon(plain).PenBonus - 1, Weapon(sword).PenBonus); Assert.AreEqual("1d8+1", Weapon(sword).BaseDamage);
            Assert.False(ObjectStatusMatrix.IsConductiveMaterial(sword.GetPart<MaterialPart>())); Assert.False(sword.HasTag("Metal"));
            Assert.True(ObjectStatusMatrix.IsConductiveMaterial(plain.GetPart<MaterialPart>())); Assert.True(plain.HasTag("Metal"));
            // A blow that never needed an edge loses nothing.
            var mace = Make("Mace", Stone, 2); var ironMace = Factory.CreateEntity("Mace");
            Assert.AreEqual(Weapon(ironMace).PenBonus, Weapon(mace).PenBonus); Assert.AreEqual("1d8+1", Weapon(ironMace).BaseDamage); Assert.AreEqual("1d8+3", Weapon(mace).BaseDamage);
        }

        [Test] public void HarderMaterialsMakeHarderArmour()
        {
            Forge(); var plain = Factory.CreateEntity("IronHelmet").GetPart<ArmorPart>();
            var choir = Make("IronHelmet", Choir, 3); Assert.AreEqual("choir-iron helmet", choir.GetDisplayName());
            Assert.AreEqual(plain.AV + 1, choir.GetPart<ArmorPart>().AV); Assert.AreEqual(plain.DV, choir.GetPart<ArmorPart>().DV); Assert.False(choir.HasPart<EnhancementChoirIron>());
            Pack.RemoveObject(choir);
            var stone = Make("IronHelmet", Stone, 3); Assert.AreEqual(plain.AV + 2, stone.GetPart<ArmorPart>().AV); Assert.AreEqual(plain.DV - 1, stone.GetPart<ArmorPart>().DV);
        }

        [TestCase("Dagger", 2)] [TestCase("Spear", 2)] [TestCase("Hatchet", 2)] [TestCase("ShortSword", 4)] [TestCase("Mace", 4)]
        public void BoneNeedsNoForge(string blueprint, int bones)
        {
            var made = Make(blueprint, Bones, bones); var plain = Factory.CreateEntity(blueprint);
            StringAssert.StartsWith("bone ", made.GetDisplayName()); Assert.Less(Weight(made), Weight(plain)); Assert.Less(Value(made), Value(plain));
            Assert.AreEqual(Weapon(plain).BaseDamage, Weapon(made).BaseDamage); Assert.AreEqual(Weapon(plain).PenBonus - 1, Weapon(made).PenBonus);
            Assert.False(made.HasTag("Metal")); Assert.AreEqual(plain.HasPart<CuttingToolPart>(), made.HasPart<CuttingToolPart>());
            Give(Iron, 6); Rest(blueprint); StringAssert.Contains("forge", Row(Packed(Iron), blueprint).DisabledReason);
        }

        [Test] public void ABoneKnifeCutsOnceItIsMade()
        {
            Make("Dagger", Bones, 2); Pack.RemoveObject(knife); knife = null;
            Give(Bones, 2); Rest("Spear"); Assert.False(Row(Packed(Bones), "Spear").IsDisabled);
            Pack.RemoveObject(Made("Dagger")); StringAssert.Contains("knife", Row(Packed(Bones), "Spear").DisabledReason);
        }

        [TestCase("LongSword", Bones)] [TestCase("Greatsword", Bones)] [TestCase("IronHelmet", Bones)] [TestCase("PlateArmor", Bones)]
        [TestCase("Greatsword", Stone)] [TestCase("ChainMail", Stone)] [TestCase("PlateArmor", Stone)]
        public void SomeThingsCannotBeMadeOfIt(string blueprint, string with)
        {
            Forge(); Give(with, 24); Rest(blueprint); string before = Holdings();
            Assert.IsEmpty(Rows(Packed(with), blueprint)); Assert.False(Act(Packed(with), "MakeGear|" + Making(blueprint).ID + "|" + with + "|"));
            Assert.AreEqual(before, Holdings());
            Give(Choir, 11); Assert.AreEqual(1, Rows(Packed(Choir), blueprint).Length);
        }

        // ── bindings ────────────────────────────────────────────────────

        [Test] public void AFinishedBindingBringsItsOwnBonus()
        {
            Forge(); Give(Iron, 3); Give(Cord, 1); Give("LeatherBindingComponent", 1); Give("SerratedEdgeComponent", 1); Give("PlainCordBindingComponent", 1);
            var rows = Rows(Packed(Iron), "LongSword"); Assert.AreEqual(3, rows.Length, string.Join("; ", rows.Select(r => r.Display)));
            var plain = Factory.CreateEntity("LongSword");
            Assert.True(Act(Packed(Iron), rows.Single(r => r.Display.Contains("serrated")).Command));
            var made = Made("LongSword"); Assert.AreEqual("serrated long sword", made.GetDisplayName());
            Assert.AreEqual(Weapon(plain).PenBonus + 1, Weapon(made).PenBonus); StringAssert.Contains("Bleeding", Weapon(made).OnHitEffectsRaw); Assert.IsEmpty(Weapon(plain).OnHitEffectsRaw ?? "");
            Assert.AreEqual(1, PackCount(Cord)); Assert.AreEqual(0, PackCount("SerratedEdgeComponent")); Assert.AreEqual(1, PackCount("LeatherBindingComponent"));
        }

        [Test] public void MaterialAndBindingAreChosenTogether()
        {
            Give(Bones, 2); Give("SalvagedTimber", 2); Give("LeatherBindingComponent", 1);
            Assert.True(Act(Packed(Bones), Row(Packed(Bones), "Spear").Command));
            var made = Made("Spear"); Assert.AreEqual("leather-bound bone spear", made.GetDisplayName()); Assert.AreEqual(1, Weapon(made).HitBonus);
        }

        // ── shell ───────────────────────────────────────────────────────

        [TestCase("LeatherArmor", 6, "shell armor")] [TestCase("LeatherBoots", 2, "shell boots")] [TestCase("LeatherGloves", 1, "shell gloves")] [TestCase("LeatherCap", 1, "shell cap")]
        public void ShellMakesLighterNimblerArmourThatAcidEats(string blueprint, int plates, string name)
        {
            var plain = Factory.CreateEntity(blueprint); var made = Make(blueprint, Shell, plates);
            Assert.AreEqual(name, made.GetDisplayName()); Assert.LessOrEqual(Weight(made), Weight(plain)); Assert.Less(Value(made), Value(plain));
            Assert.AreEqual(plain.GetPart<ArmorPart>().AV, made.GetPart<ArmorPart>().AV); Assert.AreEqual(plain.GetPart<ArmorPart>().DV + 1, made.GetPart<ArmorPart>().DV);
            StringAssert.DoesNotContain("leather", made.GetPart<ExaminablePart>().Description); Assert.True(made.HasTag("Chitinous")); Assert.False(made.HasTag("Cloth"));
            int before = Actor.GetStatValue("AcidResistance"), dodge = CombatSystem.GetDV(Actor);
            Assert.True(InventorySystem.Equip(Actor, made)); Assert.AreEqual(before - 15, Actor.GetStatValue("AcidResistance")); Assert.AreEqual(dodge + made.GetPart<ArmorPart>().DV, CombatSystem.GetDV(Actor));
            Assert.True(InventorySystem.UnequipItem(Actor, made)); Assert.AreEqual(before, Actor.GetStatValue("AcidResistance"));
            // Gloves and a cap hold too little shell to reuse, as with leather ones.
            Assert.True(GearDismantling.TryYield(made, Factory, out var yield)); Assert.AreEqual(Weight(made) > 1 ? Shell : Cord, yield.Output); Assert.False(yield.Metal);
        }

        [TestCase("AcidworkerApron")] [TestCase("KilnfeltApron")] [TestCase("Waterskin")] [TestCase("FieldSatchel")] [TestCase("LeatherBindingComponent")]
        public void AThingThatHasToBeLeatherStaysLeather(string blueprint)
        {
            var recipe = TinkerRecipeRegistry.GetAllRecipes().FirstOrDefault(r => r.Needs.Count > 0 && r.Blueprint == blueprint); if (recipe == null) return;
            Assert.Null(GearPlan.Create(Factory, recipe, Shell)); Assert.False(GearPlan.Uses(Factory, recipe, Shell)); StringAssert.DoesNotContain("shell", GearPlan.Alternatives(Factory, recipe));
        }

        [Test] public void ShellArmourIsNeverReclaimedAsLeather()
        {
            InventoryAction Reclaim(Entity armour) => Actions(armour).FirstOrDefault(a => a.Command.Contains("reclaim_leather_armor"));
            var plain = Carry("LeatherArmor"); var usual = Reclaim(plain); Assert.NotNull(usual, string.Join(";", Actions(plain).Select(a => a.Command)));
            Pack.RemoveObject(plain); int had = PackCount(Leather);
            var shell = Make("LeatherArmor", Shell, 6); Assert.Null(Reclaim(shell)); Assert.False(Act(shell, usual.Command)); Assert.AreEqual(had, PackCount(Leather)); Assert.True(Pack.Objects.Contains(shell));
        }

        [Test] public void TheRowWarnsAboutAcid()
        {
            Give(Shell, 1); Rest("LeatherCap"); var row = Row(Packed(Shell), "LeatherCap");
            Assert.AreEqual("shell", row.RecipeVariant); StringAssert.Contains("Acid resistance: -15", row.RecipeEffects); StringAssert.Contains("Dodge value: +1", row.RecipeEffects);
            var apron = PackRecipeCatalog.Build(Factory).Actions.Single(a => a.RecipeId == "tinker:" + Making("AcidworkerApron").ID); StringAssert.Contains("Acid resistance: +50", apron.RecipeEffects);
        }

        [TestCase("Scorpion", 1)] [TestCase("GiantSpider", 2)]
        public void ShellComesOffWhateverTheVenomDoes(string species, int plates)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var remains = Remains(species); var hint = Actions(remains).Single(a => a.Command == "Harvest").Hint;
                StringAssert.Contains("shell plate ×" + plates, hint); StringAssert.Contains("75%", hint); StringAssert.Contains("either way", hint);
                int had = PackCount(Shell); Assert.True(Act(remains, "Harvest")); Assert.AreEqual(had + plates, PackCount(Shell));
            }
            Assert.Zero(PackCount(Bones)); Assert.LessOrEqual(PackCount("VenomGland"), 12);
        }

        [Test] public void OnlyWeaponsTakeAWeaponBinding()
        {
            Give("CuredLeatherOffcut", 6); Give("LeatherBindingComponent", 2);
            Assert.IsEmpty(Rows(Packed("CuredLeatherOffcut"), "LeatherArmor")); Give(Cord, 2); Assert.AreEqual(1, Rows(Packed("CuredLeatherOffcut"), "LeatherArmor").Length);
        }

        // ── cost, custody and identity ──────────────────────────────────

        [Test] public void NoChoiceOfMaterialMakesMoneyOrMatter()
        {
            int swaps = 0;
            foreach (var recipe in Builds)
            foreach (string with in new[] { recipe.Needs[0].Blueprint, Choir, Stone, Bones, Shell })
            foreach (string binding in new[] { "", "LeatherBindingComponent", "SerratedEdgeComponent", "GuardLashingComponent" })
            {
                var plan = GearPlan.Create(Factory, recipe, with == recipe.Needs[0].Blueprint ? "" : with, binding);
                if (plan == null || plan.Plain) continue; swaps++;
                var made = Factory.CreateEntity(recipe.Blueprint); plan.Apply(made);
                Assert.GreaterOrEqual(plan.Needs.Sum(n => n.Count * Value(Factory.CreateEntity(n.Blueprint))), Value(made) * recipe.NumberMade, recipe.ID + with + binding);
                Assert.Greater(Value(made), 0); Assert.Greater(Weight(made), 0);
                // No more weight comes out than goes in, beyond what the ordinary recipe already allows.
                int over = Math.Max(0, Weight(Factory.CreateEntity(recipe.Blueprint)) - recipe.Needs.Sum(n => n.Count * Weight(Factory.CreateEntity(n.Blueprint))));
                Assert.LessOrEqual(Weight(made), plan.Needs.Sum(n => n.Count * Weight(Factory.CreateEntity(n.Blueprint))) + over, recipe.ID + with + binding);
                if (!GearDismantling.TryYield(made, Factory, out var back)) { Assert.Fail(recipe.ID + with + " gives nothing back"); }
                Assert.LessOrEqual(back.Count * Value(Factory.CreateEntity(back.Output)), Value(made), recipe.ID + with + binding + " gives " + back.Count + " " + back.Output);
                int used = plan.Needs.Where(n => n.Blueprint == back.Output).Sum(n => n.Count);
                if (used > 0) Assert.LessOrEqual(back.Count, used, recipe.ID + with);
            }
            Assert.Greater(swaps, 40);
        }

        [TestCase("Dagger", Choir, 1, Choir, true)] [TestCase("Dagger", Stone, 1, "CoarseGrit", false)] [TestCase("Dagger", Bones, 2, Bones, false)]
        public void TakenApartItGivesItsOwnMaterialBack(string blueprint, string with, int count, string back, bool forge)
        {
            Forge(); var made = Make(blueprint, with, count);
            Assert.True(GearDismantling.TryYield(made, Factory, out var yield)); Assert.AreEqual(back, yield.Output); Assert.AreEqual(forge, yield.Metal);
            Assert.True(Act(made, "DismantleGear")); Assert.Zero(PackCount(Iron)); Assert.GreaterOrEqual(PackCount(back), 1);
        }

        [Test] public void TheyKeepToTheirOwnStacks()
        {
            Forge(); var bone = Make("Dagger", Bones, 2); var iron = Factory.CreateEntity("Dagger"); Assert.True(Pack.AddObject(iron));
            Assert.AreEqual(2, Pack.Objects.Count(e => e.BlueprintName == "Dagger")); Assert.False(bone.GetPart<StackerPart>().CanStackWith(iron));
            Give(Bones, 2); Rest("Dagger"); Assert.True(Act(Packed(Bones), Row(Packed(Bones), "Dagger").Command));
            Assert.AreEqual(2, bone.GetPart<StackerPart>().StackCount);
        }

        [Test] public void ABoneDaggerIsNeverPassedOffAsSteel()
        {
            Forge(); var bone = Make("Dagger", Bones, 2); Rest("VenomDagger");
            Assert.IsEmpty(Rows(bone, "VenomDagger")); Assert.False(Act(bone, "MakeGear|" + Making("VenomDagger").ID)); Assert.AreEqual(1, PackCount("Dagger"));
            Pack.RemoveObject(bone); Give("Dagger", 1); Assert.AreEqual(1, Rows(Made("Dagger"), "VenomDagger").Length);
        }

        [Test] public void AFinerWeaponIsNotSpentAsAPlainOneButCanStillBeImproved()
        {
            Forge(); Give(Iron, 1); Give("SerratedEdgeComponent", 1); Assert.True(Act(Packed(Iron), Row(Packed(Iron), "Dagger").Command));
            var made = Made("Dagger"); Assert.True(made.GetDisplayName().StartsWith("serrated")); Rest("VenomDagger"); Assert.IsEmpty(Rows(made, "VenomDagger"));
            Assert.True(GearDismantling.TryYield(made, Factory, out var yield)); Assert.AreEqual(Iron, yield.Output);
            Give("SilverSand", 4); Give("CoarseGrit", 4); Give("CinderpeaOil", 1); var better = Actions(made).FirstOrDefault(a => a.Command.StartsWith("ImproveGear|"));
            Assert.NotNull(better, string.Join(";", Actions(made).Select(a => a.Display))); Assert.True(Act(made, better.Command)); StringAssert.Contains("serrated", made.GetDisplayName());
        }

        [Test] public void AShortageOffersNothingAndAFailurePutsEverythingBack()
        {
            Give(Bones, 1); Rest("Dagger"); Assert.IsEmpty(Rows(Packed(Bones), "Dagger")); string before = Holdings();
            string command = "MakeGear|" + Making("Dagger").ID + "|" + Bones + "|";
            Assert.False(Act(Packed(Bones), command)); Assert.AreEqual(before, Holdings());
            Give(Bones, 1); before = Holdings(); FailAfter(); try { Act(Packed(Bones), command); } catch (Exception) { }
            Assert.AreEqual(before, Holdings());
        }

        [TestCase("MakeGear|{0}|Water|")] [TestCase("MakeGear|{0}|Bone|Water")] [TestCase("MakeGear|{0}|Bone|LeatherBindingComponent|x")] [TestCase("MakeGear|{0}||")] [TestCase("MakeGear|{0}|Bone")]
        public void AMadeUpChoiceIsRefused(string command)
        {
            Give(Bones, 4); Give(Cord, 2); string before = Holdings();
            Assert.False(Act(Packed(Bones), string.Format(command, Making("Dagger").ID))); Assert.AreEqual(before, Holdings());
        }

        [Test] public void TheMaterialSurvivesASave()
        {
            var made = Make("Dagger", Bones, 2); string id = made.ID;
            var saved = RoundTrip().Player.GetPart<InventoryPart>().Objects.Single(e => e.ID == id);
            Assert.AreEqual("bone dagger", saved.GetDisplayName()); Assert.AreEqual(Weapon(made).PenBonus, Weapon(saved).PenBonus); Assert.AreEqual(Weight(made), Weight(saved));
            Assert.True(GearDismantling.TryYield(saved, Factory, out var yield)); Assert.AreEqual(Bones, yield.Output); Assert.False(saved.HasTag("Metal"));
        }

        // ── what the player is told ─────────────────────────────────────

        [Test] public void TheRowNamesTheMaterialAndShowsWhatItChanges()
        {
            Forge(); Give(Iron, 1); Give(Bones, 2); Rest("Dagger");
            var iron = Row(Packed(Iron), "Dagger"); var bone = Row(Packed(Bones), "Dagger");
            Assert.AreEqual("bone", bone.RecipeVariant); StringAssert.Contains("bone dagger", bone.Display); StringAssert.Contains("2 × bone", bone.RecipeInstructions);
            StringAssert.Contains("1d4", iron.RecipeEffects); StringAssert.Contains("Penetration", iron.RecipeEffects); Assert.AreNotEqual(iron.RecipeEffects, bone.RecipeEffects);
            var needs = PackRecipeRequirements.Read(Factory, Actor, bone, Packed(Bones));
            Assert.True(needs.Ingredients.Any(i => i.ToString().Contains("bone")), string.Join(";", needs.Ingredients)); Assert.False(needs.Tools.Any(t => t.Contains("forge")));
            Assert.AreEqual(2, PackRecipeRequirements.OutputWeight(Factory, bone, null)); Assert.AreEqual(4, PackRecipeRequirements.OutputWeight(Factory, iron, null));
        }

        [Test] public void TheRecipeListSaysWhatElseWouldDo()
        {
            var row = PackRecipeCatalog.Build(Factory).Actions.Single(a => a.RecipeId == "tinker:" + Making("Dagger").ID);
            StringAssert.Contains("2 × bone (cut with a knife, no forge)", row.RecipeInstructions); StringAssert.Contains("1 × choir-iron ore or", row.RecipeInstructions); StringAssert.Contains("binding", row.RecipeInstructions);
            var plate = PackRecipeCatalog.Build(Factory).Actions.Single(a => a.RecipeId == "tinker:" + Making("PlateArmor").ID);
            StringAssert.DoesNotContain("bone", plate.RecipeInstructions); StringAssert.DoesNotContain("binding", plate.RecipeInstructions);
            var bone = Stock(Bones); var ids = PackRecipeRequirements.ForIngredient(Factory, Actor, bone).Select(a => a.RecipeId).ToArray();
            CollectionAssert.Contains(ids, "tinker:" + Making("Dagger").ID); CollectionAssert.DoesNotContain(ids, "tinker:" + Making("PlateArmor").ID);
        }

        [Test] public void TheExaminedThingSaysWhatItIsMadeOf()
        {
            Forge(); var helmet = Make("IronHelmet", Choir, 3); string text = helmet.GetPart<ExaminablePart>().Description;
            StringAssert.Contains("choir-iron shell", text); StringAssert.DoesNotContain(" iron shell", text);
        }

        // ── where the bone comes from ───────────────────────────────────

        Entity Remains(string species, int x = 11)
        {
            var body = Place(species, x, 10); var part = body.GetPart<CorpsePart>(); var old = CorpsePart.Factory; CorpsePart.Factory = Factory;
            var died = GameEvent.New("Died"); died.SetParameter("Zone", Zone);
            try { part.HandleEvent(died); } finally { died.Release(); CorpsePart.Factory = old; }
            Zone.RemoveEntity(body); Assert.NotNull(part.CreatedCorpse, species); return part.CreatedCorpse;
        }

        [TestCase("CaveBear", "RawMeat")] [TestCase("JungleApe", "RawMeat")] [TestCase("DesertProwler", "RawHide")] [TestCase("JungleStalker", "RawHide")]
        [TestCase("PaleStalker", "RawHide")] [TestCase("PaleMatriarch", "RawHide")] [TestCase("Riverwarden", "RawHide")]
        public void ALargeBeastGivesBoneAsWellAsWhatItGave(string species, string usual)
        {
            var remains = Remains(species); var harvest = Actions(remains).Single(a => a.Command == "Harvest");
            StringAssert.Contains("bone ×", harvest.Hint); StringAssert.Contains("Uses up the remains", harvest.Hint);
            Assert.True(Act(remains, "Harvest")); Assert.GreaterOrEqual(PackCount(usual), 1); Assert.GreaterOrEqual(PackCount(Bones), 1);
            Assert.False(Act(remains, "Harvest"));
        }

        [TestCase("Viper")] [TestCase("SunStriker")] [TestCase("Reedfrog")] [TestCase("SandWurm")] [TestCase("SpreadLatchcoil")]
        public void SmallOrBonelessThingsDoNot(string species)
        {
            var remains = Remains(species); StringAssert.DoesNotContain("bone", Actions(remains).Single(a => a.Command == "Harvest").Hint);
            Assert.True(Act(remains, "Harvest")); Assert.Zero(PackCount(Bones)); Assert.Zero(PackCount(Shell));
        }

        [Test] public void AFullPackLeavesTheBoneOnTheGround()
        {
            var remains = Remains("CaveBear"); Pack.MaxWeight = Pack.GetCarriedWeight(); Assert.True(Act(remains, "Harvest"));
            Assert.Zero(PackCount(Bones)); Assert.Greater(Zone.GetReadOnlyEntities().Count(e => e.BlueprintName == Bones), 0); Assert.Greater(Zone.GetReadOnlyEntities().Count(e => e.BlueprintName == "RawMeat"), 0);
        }

        [Test] public void RemainsInASaveKeepTheirTerms()
        {
            var remains = Remains("CaveBear"); string id = remains.ID; var loaded = RoundTrip().ZoneManager.ActiveZone;
            Assert.AreEqual(remains.Properties["AlsoYields"], loaded.GetReadOnlyEntities().Single(e => e.ID == id).Properties["AlsoYields"]);
        }

        [Test] public void OlderRemainsWithoutThemHarvestAsBefore()
        {
            var remains = Remains("CaveBear"); remains.Properties.Remove("AlsoYields");
            Assert.True(Act(remains, "Harvest")); Assert.Zero(PackCount(Bones)); Assert.GreaterOrEqual(PackCount("RawMeat"), 2);
        }

        [TestCase("Bone*0")] [TestCase("Bone*999")] [TestCase("Bone")] [TestCase("Nothing*1")] [TestCase("CaveBear*1")] [TestCase("")]
        public void ASpoiledTermIsIgnored(string terms)
        {
            var remains = Remains("CaveBear"); remains.Properties["AlsoYields"] = terms; int all = Zone.GetReadOnlyEntities().Count();
            Assert.True(Act(remains, "Harvest")); Assert.Zero(PackCount(Bones)); Assert.GreaterOrEqual(PackCount("RawMeat"), 2); Assert.AreEqual(all - 1, Zone.GetReadOnlyEntities().Count());
        }
    }
}

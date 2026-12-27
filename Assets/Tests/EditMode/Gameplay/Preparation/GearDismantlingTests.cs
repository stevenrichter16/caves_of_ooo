using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GearDismantlingTests : FiftySecondPreparationFixture
    {
        const string Command = "DismantleGear";
        InventoryAction Row(Entity item) => Actions(item).SingleOrDefault(action => action.Name == Command);
        static int Value(Entity item) => item.GetPart<CommercePart>()?.Value ?? 0;
        void OnlyCutter() { if (PackCount("Dagger") == 0) Carry("Dagger"); }

        [Test] public void EveryCarriedWeaponAndArmorHasSomeMaterialToGiveBack()
        {
            // A fish and a plant spine are used as they are; natural weapons are never carried.
            var asIs = new[] { "FrozenCutlassPerch", "SpurgrassSpine", "ForgedWeapon" };
            int seen = 0;
            foreach (string name in Factory.Blueprints.Keys.ToArray())
            {
                var item = Factory.CreateEntity(name);
                if (item == null || item.HasTag("Creature") || item.HasTag("NaturalWeapon") || asIs.Contains(name)
                    || !(item.HasPart<MeleeWeaponPart>() || item.HasPart<ArmorPart>())
                    || item.GetPart<PhysicsPart>()?.Takeable != true || item.GetPart<CommercePart>() == null) continue;
                seen++;
                Assert.True(GearDismantling.TryYield(item, Factory, out var yield), name);
                Assert.That(yield.Count, Is.InRange(1, 3), name);
                var output = Factory.CreateEntity(yield.Output);
                Assert.LessOrEqual(yield.Count * output.GetPart<PhysicsPart>().Weight, item.GetPart<PhysicsPart>().Weight, name + " weight");
                // The old pipe is junk worth less than its iron. Nobody sells one.
                if (name != "OldWorldPipe") Assert.LessOrEqual(yield.Count * Value(output), Value(item), name + " value");
            }
            Assert.Greater(seen, 40);
        }

        [TestCase("Dagger", "RecoveredIronBlank", 1)] [TestCase("LongSword", "RecoveredIronBlank", 1)]
        [TestCase("Claymore", "RecoveredIronBlank", 2)] [TestCase("PlateArmor", "RecoveredIronBlank", 3)]
        [TestCase("IronshodBoots", "RecoveredIronBlank", 1)]
        public void MetalComesApartBesideAForgeOnly(string gear, string output, int count)
        {
            var item = Carry(gear);
            Assert.True(Row(item).IsDisabled); StringAssert.Contains("forge", Row(item).DisabledReason);
            Assert.False(Act(item, Command)); Assert.AreEqual(1, PackCount(gear)); Assert.Zero(PackCount(output));
            Forge();
            Assert.False(Row(item).IsDisabled); StringAssert.Contains("iron blank", Row(item).Display);
            Assert.True(Act(item, Command)); Assert.Zero(PackCount(gear)); Assert.AreEqual(count, PackCount(output));
        }

        [TestCase("Cudgel", "SalvagedTimber", 2)] [TestCase("Buckler", "SalvagedTimber", 2)]
        [TestCase("LeatherBoots", "KnotflaxCord", 1)] [TestCase("Cloak", "KnotflaxCord", 1)]
        [TestCase("ChoirSpine", "Bone", 1)] [TestCase("GlassblownStiletto", "CoarseGrit", 1)]
        public void EverythingElseComesApartUnderACutter(string gear, string output, int count)
        {
            foreach (var tool in Pack.Objects.Where(e => e.HasPart<CuttingToolPart>()).ToArray()) Pack.RemoveObject(tool);
            var item = Carry(gear); int before = PackCount(output);
            Assert.True(Row(item).IsDisabled); StringAssert.Contains("knife", Row(item).DisabledReason);
            Assert.False(Act(item, Command)); Assert.AreEqual(1, PackCount(gear));
            OnlyCutter();
            Assert.False(Row(item).IsDisabled);
            Assert.True(Act(item, Command)); Assert.Zero(PackCount(gear)); Assert.AreEqual(before + count, PackCount(output));
            Assert.AreEqual(1, PackCount("Dagger"), "The cutter is kept.");
        }

        [TestCase("Cudgel")]
        [TestCase("Buckler")]
        public void APlayerCanRecoverWoodWithTheSameToolThatCutsTimber(string gear)
        {
            foreach (var tool in Pack.Objects.Where(e => e.HasPart<CuttingToolPart>()).ToArray()) Pack.RemoveObject(tool);
            var item = Carry(gear);
            int before = PackCount("SalvagedTimber");
            Carry("GlassblownStiletto");
            StringAssert.Contains("hatchet", Row(item).DisabledReason);
            var axe = Carry("Hatchet");
            Assert.False(Row(item).IsDisabled);
            StringAssert.Contains("hatchet", GearDismantling.Summary(item));
            Assert.True(Act(item, Command));
            Assert.AreEqual(before + 2, PackCount("SalvagedTimber"));
            Assert.Zero(PackCount(gear));
            CollectionAssert.Contains(Pack.Objects, axe);
        }

        [TestCase("LeatherBoots")]
        [TestCase("Cloak")]
        [TestCase("Dagger")]
        [TestCase("GlassblownStiletto")]
        public void AWoodcuttingToolDoesNotReplaceAllWorkplaces(string gear)
        {
            foreach (var tool in Pack.Objects.Where(e => e.HasPart<CuttingToolPart>()).ToArray()) Pack.RemoveObject(tool);
            Carry("Hatchet");
            var item = Carry(gear);
            Assert.True(Row(item).IsDisabled);
            Assert.False(Act(item, Command));
            CollectionAssert.Contains(Pack.Objects, item);
        }

        [Test] public void GearThatIsNotYoursToSpendIsLeftWhole()
        {
            Forge();
            var rented = Carry("LongSword"); rented.AddPart(new RentalPart { InkPaid = 3, LessorBlueprintName = "Quartermaster" });
            Assert.Null(Row(rented)); Assert.False(Act(rented, Command)); Assert.AreEqual(1, PackCount("LongSword"));
            var pledged = Carry("Mace"); pledged.Tags["NoTrade"] = "";
            Assert.Null(Row(pledged)); Assert.False(Act(pledged, Command)); Assert.AreEqual(1, PackCount("Mace"));
            Assert.Null(Row(Carry("HandPump")), "Only weapons and armor are asked.");
        }

        [Test] public void AnAuthoredRecoveryIsNotOfferedTwice()
        {
            Forge(); OnlyCutter();
            Assert.Null(Row(Weapon()), "A forged weapon already gives back its head and haft here.");
            var armor = Carry("LeatherArmor");
            Assert.AreEqual(1, Actions(armor).Count(action => action.RecipeCategory == PackRecipeCategory.Reclamation));
        }

        [Test] public void ScrapFromASwordBecomesAWeaponHead()
        {
            Forge(); Assert.True(Act(Carry("LongSword"), Command));
            var blank = Packed("RecoveredIronBlank");
            Assert.True(Actions(blank).Any(action => action.RecipeId == "point" && !action.IsDisabled));
        }
    }
}

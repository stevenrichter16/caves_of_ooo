using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// S28-S29 (Docs/SYSTEMIC-DEPTH.md): a quench is something you do to a foe, a refusal gives the
    /// real reason, and a forged weapon is worth what went into it.
    /// </summary>
    public sealed class ForgeHonestyTests : FiftyWorldFixture
    {
        [SetUp] public void Rules() => BrewRuleRegistry.InitializeFromJson(File.ReadAllText(
            Path.Combine(Application.dataPath, "Resources/Content/Data/Alchemy/BrewRules.json")));
        [TearDown] public void Clear() => BrewRuleRegistry.ResetForTests();

        Entity Brew(params string[] reagents)
        {
            Flask(0);
            Assert.True(BrewingService.TryBrew(Actor, Factory, reagents.Select(Carry).ToList(), out var made, out _, out string why), why);
            if (!Pack.Objects.Contains(made)) Pack.AddObject(made);
            return made;
        }
        Entity Forge(string head, string haft, string binding)
        {
            Assert.True(WeaponForgingService.TryForge(Actor, Factory, Carry(head), Carry(haft), Carry(binding), out var weapon, out string why), why);
            return weapon;
        }
        static int Worth(Entity item) => item.GetPart<CommercePart>().Value;

        [Test] public void ABladeIsNotQuenchedInWhatWouldArmourItsVictim()
        {
            var sword = Carry("LongSword"); var brew = Brew("StoneburrSeed");
            Assert.False(WeaponTemperingService.TryTemper(Actor, sword, brew, out string reason));
            StringAssert.Contains("would only help whoever the blade strikes", reason);
            Assert.True(Pack.Objects.Contains(brew)); Assert.IsEmpty(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw ?? "");
        }

        [Test] public void AHealingBrewIsRefusedForTheRealReason()
        {
            Assert.False(WeaponTemperingService.TryTemper(Actor, Carry("LongSword"), Brew("MendleafSprig"), out string reason));
            StringAssert.DoesNotContain("not a brewed mixture", reason);
            StringAssert.Contains("would only help whoever the blade strikes", reason);
        }

        [Test] public void AThingThatIsNoBrewKeepsItsReason_Counter()
        {
            Assert.False(WeaponTemperingService.TryTemper(Actor, Carry("LongSword"), Carry("PaleSalt"), out string reason));
            StringAssert.Contains("not a brewed mixture", reason);
        }

        [TestCase("GlacierSalt", "frost-quenched")] [TestCase("VenomGland", "venom-quenched")] [TestCase("PitchpodResin", "flame-quenched")]
        public void AHarmfulBrewStillQuenchesAndNamesItself_Counter(string reagent, string name)
        {
            var sword = Carry("LongSword");
            Assert.True(WeaponTemperingService.TryTemper(Actor, sword, Brew(reagent), out string why), why);
            StringAssert.StartsWith(name, sword.GetDisplayName());
        }

        [TestCase("SteelBladeComponent", "OakHaftComponent", "LeatherBindingComponent")]
        [TestCase("CinderhookAxeHeadComponent", "BracedHaftComponent", "GuardLashingComponent")]
        [TestCase("TepuiboneHeadComponent", "FieldHaftComponent", "PlainCordBindingComponent")]
        public void AForgedWeaponIsWorthItsParts(string head, string haft, string binding)
            => Assert.AreEqual(new[] { head, haft, binding }.Sum(part => Worth(Factory.CreateEntity(part))), Worth(Forge(head, haft, binding)));

        [Test] public void ARefitMovesTheWorthWithThePart()
        {
            var weapon = Forge("SteelBladeComponent", "OakHaftComponent", "LeatherBindingComponent"); int before = Worth(weapon);
            Assert.True(WeaponForgingService.TryReforge(Actor, Factory, weapon, Carry("BracedHaftComponent"), out var displaced, out string why), why);
            Assert.AreEqual(before + Worth(Factory.CreateEntity("BracedHaftComponent")) - Worth(displaced), Worth(weapon));
        }

        [Test] public void AnUndoneRefitGivesTheOldWorthBack()
        {
            var weapon = Forge("SteelBladeComponent", "OakHaftComponent", "LeatherBindingComponent"); int before = Worth(weapon);
            var undo = WeaponPayloadUndo.Capture(weapon); weapon.GetPart<CommercePart>().Value = 999; undo();
            Assert.AreEqual(before, Worth(weapon));
        }
    }
}

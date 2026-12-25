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
    /// S23-S26 (Docs/SYSTEMIC-DEPTH.md): what a brew does follows from what went into it.
    /// Oil stays oil, a stronger-looking brew is really stronger, a cold reagent is cold on the
    /// ground too, and a sling ball takes any brew a blade would.
    /// </summary>
    public sealed class OilAndColdBrewTests : FiftyWorldFixture
    {
        [SetUp] public void Rules()
        {
            string data = Path.Combine(Application.dataPath, "Resources/Content/Data");
            BrewRuleRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(data, "Alchemy/BrewRules.json")));
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(data, "TileReactions/Reactions.json")));
        }
        [TearDown] public void Clear() { BrewRuleRegistry.ResetForTests(); TileReactionSystem.ResetForTests(); }

        Entity Brew(params string[] reagents)
        {
            Flask(0);
            Assert.True(BrewingService.TryBrew(Actor, Factory, reagents.Select(Carry).ToList(), out var made, out _, out string reason), reason);
            return made;
        }
        Entity Target(int x = 12)
        {
            var target = Place("Villager", x); target.RemovePart(target.GetPart<BrainPart>());
            target.Statistics["Hitpoints"].Max = target.Statistics["Hitpoints"].BaseValue = 500;
            return target;
        }
        void Throw(Entity brew, Entity at)
        {
            var cell = Zone.GetEntityCell(at);
            ThrowPayloadResolver.Resolve(Actor, brew, Zone, cell, at, cell, false, new System.Random(1), "t");
        }

        // ── S23: oil ──

        [Test] public void LampOilBrewsToOilNotWater()
        {
            var target = Target(); Throw(Brew("LampOil"), target);
            Assert.AreEqual("oil", target.GetEffect<LiquidCoveredEffect>()?.LiquidId);
            Assert.False(target.HasEffect<WetEffect>(), "oil must not soak anyone against fire");
            Assert.True(Zone.TileState.HasCoating(12, 10, "oil")); Assert.False(Zone.TileState.HasCoating(12, 10, "water"));
        }

        [Test] public void OilThenFlameHurtsMoreThanFlameAlone()
        {
            int Burn(bool oiled)
            {
                var target = Target(oiled ? 13 : 16);
                if (oiled) Brew("LampOil").GetPart<TonicPart>().ApplyTo(target, Actor, Zone, new System.Random(1), false, false);
                var fire = new Damage(20); fire.AddAttribute("Fire"); CombatSystem.ApplyDamage(target, fire, Actor, Zone);
                return 500 - target.GetStatValue("Hitpoints");
            }
            int plain = Burn(false); Assert.AreEqual(20, plain); Assert.Greater(Burn(true), plain);
        }

        [Test] public void AFireBombBurnsTheGroundItLandsOnInsteadOfWettingIt()
        {
            var target = Target(); Throw(Brew("FireMoss", "LampOil"), target);
            Assert.True(target.HasEffect<BurningEffect>()); Assert.False(target.HasEffect<WetEffect>());
            Assert.True(Zone.TileState.HasResidue(12, 10, "embers"), "the oil film caught"); Assert.False(Zone.TileState.HasCoating(12, 10, "oil"));
        }

        [TestCase("SlipsedgeGel")] [TestCase("BogSap")]
        public void AWaterySlickWithNoOilInItStillWets_Counter(string reagent)
        {
            var target = Target(); Throw(Brew(reagent), target);
            Assert.True(target.HasEffect<WetEffect>()); Assert.False(target.HasEffect<LiquidCoveredEffect>());
        }

        [Test] public void AnOilQuenchedBladeOilsWhatItHits()
        {
            var effect = OnHitEffectFactory.Create(new OnHitEffectSpec { EffectName = "Oiled", ChancePercent = 100, Magnitude = 3 }, Actor, new System.Random(1));
            Assert.AreEqual("oil", (effect as LiquidCoveredEffect)?.LiquidId);
        }

        [Test] public void OilSaysWhatItDoes()
        {
            string oil = EffectDescriber.Describe(TonicEffectFactory.Create("Oiled", 0, "", 3, null));
            StringAssert.Contains("Fire bites deeper", oil);
            StringAssert.DoesNotContain("Fire bites", EffectDescriber.Describe(new LiquidCoveredEffect("water", 5)));
        }

        // ── S24: the mix preview does not promise strength it cannot deliver ──

        [TestCase("FrostLichen", "Effects: Frozen (coating)")]
        [TestCase("AcidCrust", "Effects: Acidic (tonic)")]
        [TestCase("SparkRoot", "Effects: Electrified 3 (tonic)")]
        [TestCase("VenomGland", "Effects: Poison 2 (tonic)")]
        public void ANumberIsShownOnlyWhereANumberMatters(string reagent, string line)
        {
            var picks = new List<Entity> { Carry(reagent) };
            CollectionAssert.Contains(BrewMenuReadout.Format(picks, BrewingService.PreviewBrew(picks), 1), line);
        }

        // ── S25: cold is cold ──

        [TestCase("FrostLichen")] [TestCase("ChillcressTip")] [TestCase("RimeFlake")]
        public void AnyPlainColdReagentFreezesWetGround(string reagent)
        {
            Zone.TileState.WriteCoating(11, 10, "water", 8);
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            var item = Carry(reagent);
            var row = Actions(item).FirstOrDefault(a => a.Command.Contains("Freeze") && !a.IsDisabled);
            Assert.NotNull(row, reagent + " offers no freeze"); Assert.True(Act(item, row.Command));
            Assert.True(Zone.TileState.HasCoating(11, 10, "ice"));
        }

        [TestCase("BrineCrust")] [TestCase("GlacierSalt")]
        public void OtherReagentsStillDoNotFreezeGround_Counter(string reagent)
        {
            Zone.TileState.WriteCoating(11, 10, "water", 8);
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            Assert.False(Actions(Carry(reagent)).Any(a => a.Command.Contains("Freeze")));
        }

        // ── S26: a sling ball takes any brew with something in it ──

        [TestCase("VenomGland", "Poison:2")] [TestCase("AcidCrust", "Acidic:1")] [TestCase("SparkRoot", "Electrified:3")]
        public void APlainPoisonAcidOrShockBrewCoatsASlingBall(string reagent, string expected)
        {
            var brew = Brew(reagent); if (!Pack.Objects.Contains(brew)) Pack.AddObject(brew);
            var ball = Carry("SlingBall");
            var row = Actions(ball).FirstOrDefault(a => a.Name.StartsWith("coat with") || a.Display.Contains("coat with"));
            Assert.NotNull(row); Assert.True(Act(ball, row.Command));
            Assert.AreEqual(expected, ball.GetPart<SlingGearPart>().Brew);
        }

        [TestCase("MendleafSprig")] [TestCase("StoneburrSeed")]
        public void AHelpfulBrewIsNotOfferedAsACoating_Counter(string reagent)
        {
            var brew = Brew(reagent); if (!Pack.Objects.Contains(brew)) Pack.AddObject(brew);
            Assert.False(Actions(Carry("SlingBall")).Any(a => (a.Display ?? "").Contains("coat with")));
        }
    }
}

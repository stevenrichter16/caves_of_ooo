using System;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP8.3 — Acrobatics_EvasiveRoll tests. Pins the "remove one
    /// negative effect, priority-ordered" mechanic.
    /// </summary>
    public class AcrobaticsEvasiveRollTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); SkillRegistry.ResetForTests(); Diag.ResetAll(); }

        private static Entity MakeBodied()
        {
            var e = new Entity { ID = "actor", BlueprintName = "actor" };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = 50, Min = 0, Max = 50 };
            e.Statistics["DV"] = new Stat { Owner = e, Name = "DV", BaseValue = 0, Min = -50, Max = 50 };
            e.Statistics["Agility"] = new Stat { Owner = e, Name = "Agility", BaseValue = 16, Min = 1, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "actor" });
            e.AddPart(new StatusEffectsPart());
            e.AddPart(new ActivatedAbilitiesPart());
            e.AddPart(new SkillsPart());
            return e;
        }

        [Test]
        public void RollChoice_ExactPriorityThenFirstRemainingNegativeIncludingGas()
        {
            var actor = MakeBodied();
            actor.Tags["Player"] = "";
            var effects = actor.GetPart<StatusEffectsPart>();
            var order = new Effect[] { new StunnedEffect(), new FrozenEffect(), new ParalyzedEffect(),
                new BleedingEffect(), new PoisonedEffect(), new BurningEffect(), new ConfusedEffect(),
                new HobbledEffect(), new RootedEffect() };
            var gas = new PoisonedByGasEffect();
            var acid = new AcidicEffect();
            var list = new System.Collections.Generic.List<Effect> { new WetEffect(), gas, acid };
            for (int i = order.Length - 1; i >= 0; --i) list.Add(order[i]);
            effects.RestoreEffectsForLoad(list);
            var roll = new Acrobatics_EvasiveRoll();
            var ctx = new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) };
            foreach (var effect in order)
            {
                int count = effects.GetAllEffects().Count;
                Assert.True(roll.OnCommand(ctx));
                Assert.AreEqual(count - 1, effects.GetAllEffects().Count);
                CollectionAssert.DoesNotContain(effects.GetAllEffects(), effect);
            }
            Assert.True(roll.OnCommand(ctx));
            StringAssert.Contains("Evasive Roll cleared gas poisoning.", MessageLog.GetLast());
            Assert.AreSame(acid, effects.GetAllEffects()[1]);
            Assert.True(roll.OnCommand(ctx));
            Assert.False(roll.OnCommand(ctx));
            Assert.AreEqual("You have nothing to roll free of.", MessageLog.GetLast());
            Assert.True(effects.HasEffect<WetEffect>());
        }

        [Test]
        public void RollChoice_AllNegativeTypesReportWhatWasRemoved()
        {
            var actor = MakeBodied();
            actor.Tags["Player"] = "";
            var effects = actor.GetPart<StatusEffectsPart>();
            var roll = new Acrobatics_EvasiveRoll();
            var ctx = new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) };
            foreach (var effect in new Effect[] { new AcidicEffect(), new AsleepByGasEffect(),
                new BleedingEffect(), new BrokenEffect(), new BurningEffect(), new CharredEffect(),
                new CoatedInPlasmaEffect(), new ConfusedEffect(), new ElectrifiedEffect(),
                new FrozenEffect(), new FungalInfectionEffect(), new HobbledEffect(), new HookedEffect(),
                new ParalyzedEffect(), new ParchedEffect(), new PoisonedByGasEffect(), new PoisonedEffect(),
                new RootedEffect(), new ShatterArmorEffect(), new StunnedEffect(), new WitnessedEffect() })
            {
                Assert.True(effect.IsOfType(Effect.TYPE_NEGATIVE), effect.DisplayName);
                effects.RestoreEffectsForLoad(new System.Collections.Generic.List<Effect> { effect });
                MessageLog.Clear();
                Assert.True(roll.OnCommand(ctx), effect.DisplayName);
                Assert.Zero(effects.GetAllEffects().Count);
                Assert.AreEqual(1, MessageLog.Count, effect.DisplayName);
                StringAssert.StartsWith("Evasive Roll cleared ", MessageLog.GetLast(), effect.DisplayName);
                StringAssert.DoesNotContain("negative effect", MessageLog.GetLast());
            }
        }

        [Test]
        public void RollChoice_NoStatusPartExplainsTheRefusalAndHiddenActorsStayPrivate()
        {
            var actor = new Entity { ID = "you" };
            actor.Tags["Player"] = "";
            var roll = new Acrobatics_EvasiveRoll();
            var ctx = new SkillEventContext { Attacker = actor };
            Assert.False(roll.OnCommand(ctx));
            Assert.AreEqual("You have nothing to roll free of.", MessageLog.GetLast());
            MessageLog.Clear();
            var other = MakeBodied();
            other.GetPart<StatusEffectsPart>().RestoreEffectsForLoad(
                new System.Collections.Generic.List<Effect> { new BleedingEffect() });
            Assert.True(roll.OnCommand(new SkillEventContext { Attacker = other }));
            Assert.IsNull(MessageLog.GetLast());
        }

        [Test]
        public void EvasiveRoll_Spec_ReturnsExpectedShape()
        {
            var spec = new Acrobatics_EvasiveRoll().DeclareActivatedAbility(null);
            Assert.AreEqual("CommandEvasiveRoll", spec.Command);
            Assert.AreEqual(AbilityTargetingMode.SelfCentered, spec.TargetingMode);
        }

        [Test]
        public void EvasiveRoll_RemovesStunnedFirst()
        {
            var actor = MakeBodied();
            var skill = new Acrobatics_EvasiveRoll();
            actor.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            actor.ApplyEffect(new StunnedEffect(2), actor, null);
            actor.ApplyEffect(new BleedingEffect(15, "1d2"), actor, null);

            skill.OnCommand(new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) });

            Assert.IsFalse(actor.GetPart<StatusEffectsPart>().HasEffect<StunnedEffect>(),
                "Priority order: Stunned removed first.");
            Assert.IsTrue(actor.GetPart<StatusEffectsPart>().HasEffect<BleedingEffect>(),
                "Bleeding stays — only one effect removed per cast.");
        }

        [Test]
        public void EvasiveRoll_NoNegativeEffects_EmitsDiag()
        {
            var actor = MakeBodied();
            var skill = new Acrobatics_EvasiveRoll();
            actor.GetPart<SkillsPart>().AddSkill(skill, source: "test");

            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_negative_effect", recs[0].PayloadJson);
        }

        [Test]
        public void EvasiveRoll_RemovesBleedingWhenStunnedAbsent()
        {
            var actor = MakeBodied();
            var skill = new Acrobatics_EvasiveRoll();
            actor.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            actor.ApplyEffect(new BleedingEffect(15, "1d2"), actor, null);
            // No Stunned/Frozen/Paralyzed present.

            skill.OnCommand(new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) });
            Assert.IsFalse(actor.GetPart<StatusEffectsPart>().HasEffect<BleedingEffect>(),
                "When Stunned is absent, EvasiveRoll falls through to Bleeding.");
        }

        [Test]
        public void EvasiveRoll_NoStatusEffectsPart_EmitsDiag()
        {
            var actor = new Entity { ID = "actor", BlueprintName = "actor" };
            actor.AddPart(new RenderPart { DisplayName = "actor" });
            // No StatusEffectsPart added.
            var skill = new Acrobatics_EvasiveRoll();
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = actor, Defender = actor, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_status_part", recs[0].PayloadJson);
        }
    }
}

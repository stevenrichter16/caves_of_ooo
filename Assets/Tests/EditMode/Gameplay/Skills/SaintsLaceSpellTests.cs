using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SaintsLaceSpellTests
    {
        const string Skill = nameof(Spellcraft_SaintsLace);
        SpellCastFixture f;

        [SetUp]
        public void SetUp()
        {
            SpellCastFixture.Reset();
            SpellFxBus.Clear();
            f = new SpellCastFixture();
        }

        [TearDown]
        public void TearDown()
        {
            SpellFxBus.Clear();
            ResonanceSystem.ResetForTests();
            SpellCastFixture.RestoreRuntime();
        }

        [Test]
        public void TheChoirTeachesLaceWithoutRequiringTheOtherLessonOrSpellcraft()
        {
            ConversationLoader.Reset();
            try
            {
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Conversations/RotChoir.json")));
                var choices = ConversationLoader.Get("ChoirTendril_1").Nodes.Single(n => n.ID == "AboutChoir").Choices;
                var lace = choices.Single(c => c.Target == "SaintsLace");
                var wound = choices.Single(c => c.Target == "SharedWound");
                var teacher = f.Creature("tendril", 6, 5);
                Assert.True(ConversationPredicates.CheckAll(lace.Predicates, teacher, f.Actor));
                Assert.True(ConversationActions.TryExecuteAll(lace.Actions, teacher, f.Actor));
                Assert.False(ConversationPredicates.CheckAll(lace.Predicates, teacher, f.Actor));
                Assert.True(ConversationPredicates.CheckAll(wound.Predicates, teacher, f.Actor));
                var skills = f.Actor.GetPart<SkillsPart>();
                Assert.True(skills.HasSkill(Skill));
                Assert.False(skills.HasSkill(nameof(SpellcraftSkill)));
                Assert.True(skills.TryRouteSkillCommand(Spellcraft_SaintsLace.Command, f.Zone, new System.Random(11)));
                Assert.True(f.Actor.HasEffect<SaintsLaceEffect>());
            }
            finally { ConversationLoader.Reset(); }
        }

        [Test]
        public void SpellcraftSellsTheSameSelfCastForOnePoint()
        {
            f.Actor.Statistics["SP"] = new Stat { Owner = f.Actor, Name = "SP", BaseValue = 1, Max = 100 };
            Assert.False(BuySkillAction.Execute(f.Actor, Skill).Succeeded);
            f.Learn<SpellcraftSkill>();
            Assert.True(BuySkillAction.Execute(f.Actor, Skill).Succeeded);
            Assert.AreEqual(0, f.Actor.GetStatValue("SP"));
            var spec = f.Actor.GetPart<SkillsPart>().GetSkill(Skill).DeclareActivatedAbility(f.Actor);
            Assert.AreEqual(AbilityTargetingMode.SelfCentered, spec.TargetingMode);
            Assert.AreEqual(0, spec.Range);
            Assert.AreEqual(24, spec.Cooldown);
        }

        [Test]
        public void CastProtectsOnlyTheCasterAndResetCannotRefreshAnActiveWard()
        {
            var bystander = f.Creature("bystander", 6, 5);
            var lace = f.Learn<Spellcraft_SaintsLace>();
            var ability = f.Actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Single();
            Assert.True(f.Cast(lace, 0, 0));
            Assert.AreEqual(24, ability.CooldownRemaining);
            var ward = f.Actor.GetEffect<SaintsLaceEffect>();
            Assert.AreEqual(4, ward.Remaining);
            Assert.False(bystander.HasEffect<SaintsLaceEffect>());
            var sequence = SpellFxBus.Drain().Single();
            Assert.AreEqual(Skill, sequence.SpellId);
            Assert.AreEqual(sequence.Source, sequence.AffectedCells.Single());
            Assert.AreEqual(f.Actor.ID, sequence.Targets.Single().TargetId);
            CollectionAssert.AreEqual(new[] { nameof(SaintsLaceEffect) }, sequence.Targets.Single().AppliedEffects);
            f.Advance();
            Assert.AreEqual(8, ward.Duration);
            CombatSystem.ApplyDamage(f.Actor, 5, bystander, f.Zone);
            Assert.AreEqual(3, ward.Remaining);
            ability.CooldownRemaining = 0;
            Assert.False(f.Cast(lace, 0, 0));
            Assert.AreSame(ward, f.Actor.GetEffect<SaintsLaceEffect>());
            Assert.AreEqual(3, ward.Remaining);
            Assert.Zero(ability.CooldownRemaining);
            Assert.Zero(SpellFxBus.PendingCount);
        }

        [Test]
        public void StaleSourceAndDeadCasterLeaveNoWardOrPlayback()
        {
            var lace = f.Learn<Spellcraft_SaintsLace>();
            var skills = f.Actor.GetPart<SkillsPart>();
            Assert.False(skills.TryRouteSkillCommand(Spellcraft_SaintsLace.Command, f.Zone, new System.Random(11),
                0, 0, f.Zone.GetCell(4, 5), null, 0, out var blocks));
            Assert.False(blocks);
            f.Actor.GetStat("Hitpoints").BaseValue = 0;
            Assert.False(f.Cast(lace, 0, 0));
            Assert.False(f.Actor.HasEffect<SaintsLaceEffect>());
            Assert.Zero(f.Actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Single().CooldownRemaining);
            Assert.Zero(SpellFxBus.PendingCount);
        }
    }
}

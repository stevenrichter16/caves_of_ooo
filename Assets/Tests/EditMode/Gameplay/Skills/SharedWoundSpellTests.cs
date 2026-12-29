using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SharedWoundSpellTests
    {
        SpellCastFixture f;
        const string Skill = nameof(Spellcraft_SharedWound);

        [SetUp]
        public void SetUp()
        {
            SpellCastFixture.Reset();
            SpellFxBus.Clear();
            f = new SpellCastFixture();
            f.Actor.AddPart(new PhysicsPart());
            foreach (var cell in f.Zone.Cells) cell.IsVisible = cell.Explored = true;
        }

        [TearDown]
        public void TearDown()
        {
            SpellFxBus.Clear();
            ResonanceSystem.ResetForTests();
            SpellCastFixture.RestoreRuntime();
        }

        Entity Place(string name,int x,int y)
        {
            var e = f.Creature(name,x,y);
            e.AddPart(new PhysicsPart());
            return e;
        }

        [Test]
        public void TheTendrilTeachesTheRegisteredPowerOnlyOnce()
        {
            ConversationLoader.Reset();
            try
            {
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Conversations/RotChoir.json")));
                var lesson = ConversationLoader.Get("ChoirTendril_1").Nodes.Single(n=>n.ID=="AboutChoir")
                    .Choices.Single(c=>c.Target=="SharedWound");
                var teacher = Place("tendril",6,5);
                Assert.True(ConversationPredicates.CheckAll(lesson.Predicates,teacher,f.Actor));
                Assert.True(ConversationActions.TryExecuteAll(lesson.Actions,teacher,f.Actor));
                Assert.False(ConversationPredicates.CheckAll(lesson.Predicates,teacher,f.Actor));
                var learned = f.Actor.GetPart<SkillsPart>().GetSkill(Skill);
                Assert.NotNull(learned);
                var spec = learned.DeclareActivatedAbility(f.Actor);
                Assert.AreEqual(AbilityTargetingMode.CursorCell,spec.TargetingMode);
                Assert.AreEqual(6,spec.Range);
                Assert.AreEqual(30,spec.Cooldown);
            }
            finally { ConversationLoader.Reset(); }
        }

        [Test]
        public void CastAtSixBindsOffAxisAndRecordsEachRecipientOnce()
        {
            var skill = f.Learn<Spellcraft_SharedWound>();
            var primary = Place("one",11,7);
            var branch = Place("two",12,8);
            Assert.True(f.Cast(skill,6,2));
            Assert.AreSame(primary,primary.GetEffect<SharedWoundEffect>().Primary);
            Assert.AreSame(primary,branch.GetEffect<SharedWoundEffect>().Primary);
            Assert.False(f.Actor.HasEffect<SharedWoundEffect>());
            var receipt = SpellFxBus.Drain().Single();
            Assert.AreEqual(Skill,receipt.SpellId);
            Assert.AreEqual(2,receipt.Targets.Count);
            Assert.AreEqual(2,receipt.AffectedCells.Count);
            Assert.False(f.Cast(skill,6,2));
        }

        [Test]
        public void EmptyHiddenDistantAndLoneTargetsRefuseWithoutCooldown()
        {
            var skill = f.Learn<Spellcraft_SharedWound>();
            var one = Place("one",11,7);
            Assert.False(f.Cast(skill,3,1));
            Assert.False(f.Cast(skill,6,2));
            var two = Place("two",12,7);
            Assert.False(f.Cast(skill,7,2));
            f.Zone.GetEntityCell(one).IsVisible = false;
            Assert.False(f.Cast(skill,6,2));
            f.Zone.GetEntityCell(one).IsVisible = true;
            two.GetPart<RenderPart>().Visible = false;
            Assert.False(f.Cast(skill,6,2));
            Assert.AreEqual(0,SpellFxBus.PendingCount);
            two.GetPart<RenderPart>().Visible = true;
            Assert.True(f.Cast(skill,6,2));
        }
    }
}

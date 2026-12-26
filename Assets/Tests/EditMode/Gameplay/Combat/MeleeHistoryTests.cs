using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MeleeHistoryTests
    {
        [SetUp, TearDown] public void Clear() => MessageLog.Clear();

        static List<CombatLogView.Row> Rows(CombatInteraction e)
        {
            var rows = new List<CombatLogView.Row>();
            CombatLogView.BuildRows(e, rows);
            return rows;
        }

        [TestCase("ShortBlades_Flurry", "Piercing")]
        [TestCase("ShortBlades_Shank", "Piercing")]
        [TestCase("ShortBlades_Backstab", "Piercing")]
        [TestCase("LongBlades_Lunge", "Cutting LongBlades")]
        [TestCase("LongBlades_FollowThrough", "Cutting LongBlades")]
        [TestCase("Cudgel_ChargingStrike", "Bludgeoning Cudgel")]
        [TestCase("Cudgel_Conk", "Bludgeoning Cudgel")]
        [TestCase("Cudgel_Disarm", "Bludgeoning Cudgel")]
        [TestCase("Cudgel_Slam", "Bludgeoning Cudgel")]
        [TestCase("Cudgel_GroundPound", "Bludgeoning Cudgel")]
        [TestCase("Axe_Whirlwind", "Cutting Axe")]
        [TestCase("Axe_HookAndDrag", "Cutting Axe")]
        [TestCase("Axe_RendArmor", "Cutting Axe")]
        [TestCase("Acrobatics_Vault", "Cutting LongBlades")]
        public void RoutedMeleeUsesTheAbilityNameInBothViews(string type, string weapon)
        {
            using var f = new FiftySecondCombatFixture();
            var skill = FiftySecondCombatFixture.Skill(type);
            var player = f.Actor(skill, weapon);
            player.SetTag("Player");
            var enemy = skill is Cudgel_Disarm ? f.Actor(x: 11) : f.Target();
            enemy.GetPart<RenderPart>().DisplayName = "hound";
            for (int x = 9; x <= 17; x++)
                f.Zone.GetCell(x, 10).IsVisible = f.Zone.GetCell(x, 10).Explored = true;
            string name = skill.DeclareActivatedAbility(player).DisplayName;
            MessageLog.Clear();
            Assert.True(f.Cast(player, skill, f.Zone.GetEntityCell(enemy)));
            var entry = CombatHistory.At(0);
            Assert.NotNull(entry);
            Assert.AreEqual("You -> hound", CombatLogView.Heading(entry));
            var rows = Rows(entry);
            Assert.True(rows.Any(r => r.IsSkill && r.Fact.Subject == name), entry.Title);
            var lines = CombatLogView.Summary(entry, 3, 26);
            Assert.AreEqual(1, lines.Count(l => l.Text == name && l.Ink == CombatLogView.SkillInk));
            if (skill is ShortBlades_Flurry)
                Assert.AreEqual(3, rows.Count(r => r.IsSkill));
        }

        [Test]
        public void SweepKeepsBothTargetsAndDoesNotAdoptASecondaryVictim()
        {
            using var f = new FiftySecondCombatFixture();
            var sweep = new Axe_Whirlwind();
            var actor = f.Actor(sweep, "Cutting Axe");
            actor.GetPart<RenderPart>().DisplayName = "raider";
            var a = f.Target();
            var b = f.Target(10, 11);
            a.GetPart<RenderPart>().DisplayName = "guard";
            b.GetPart<RenderPart>().DisplayName = "porter";
            foreach (var e in new[] { actor, a, b }) f.Zone.GetEntityCell(e).IsVisible = true;
            MessageLog.Clear();
            Assert.True(f.Cast(actor, sweep));
            var entry = CombatHistory.At(0);
            Assert.AreEqual("Raider -> multiple targets", CombatLogView.Heading(entry));
            var hits = Rows(entry).Where(r => r.IsSkill).ToList();
            Assert.AreEqual(2, hits.Count);
            foreach (string victim in new[] { "guard", "porter" })
                Assert.True(hits.Any(r => r.Fact.Subject == "Whirlwind" && r.Fact.Text.Contains(victim)));
        }

        [Test]
        public void APlainWeaponNamedLikeAnAbilityIsStillAWeaponOnAMiss()
        {
            using (CombatHistory.Begin("You attack viper"))
                CombatHistory.Add(CombatChange.Miss, "You miss viper", "Flurry");
            var entry = CombatHistory.At(0);
            Assert.AreEqual("You -> viper", CombatLogView.Heading(entry));
            Assert.False(Rows(entry).Single().IsSkill);
            var line = CombatLogView.Summary(entry, 3, 26).First();
            Assert.AreEqual("Flurry", line.Text);
            Assert.AreNotEqual(CombatLogView.SkillInk, line.Ink);
        }

        [Test]
        public void LegacySkillMissAndReplyUseDistinctMovesAndPreserveTheOriginalDirection()
        {
            using (var action = CombatHistory.Begin("Your Lunge"))
            {
                action.Power = "LongBlades_Lunge";
                CombatHistory.Add(CombatChange.Miss, "You miss guard", "Lunge");
                CombatHistory.Add(CombatChange.Accuracy, "1 to hit", "Accuracy");
                CombatHistory.Add(CombatChange.Counter, "Riposte", "guard");
                CombatHistory.Add(CombatChange.Strike, "Hit in the left hand    guard -> you", "sabre");
            }
            var entry = CombatHistory.At(0);
            Assert.AreEqual("You -> guard", CombatLogView.Heading(entry));
            var rows = Rows(entry);
            CollectionAssert.AreEqual(new[] { "Lunge", "Riposte" },
                rows.Where(r => r.IsSkill).Select(r => r.Fact.Subject).ToArray());
            Assert.AreEqual("Guard hits your left hand", CombatLogView.Detail(rows.Last().Fact));
            Assert.AreEqual("Guard -> you", CombatLogView.Detail(rows.Single(r => r.Fact.Kind == CombatChange.Counter).Fact));
            Assert.AreEqual("sabre", entry.Facts.Last().Subject);
        }

        [Test]
        public void ExtraStrikeHasItsOwnSkillEvenOnAnOrdinaryAttack()
        {
            using var f = new FiftySecondCombatFixture();
            var actor = f.Actor();
            var target = f.Target();
            actor.SetTag("Player");
            f.Zone.GetEntityCell(target).IsVisible = f.Zone.GetEntityCell(target).Explored = true;
            Assert.True(CombatHistory.Seen(target));
            MessageLog.Clear();
            using (CombatHistory.Attack(actor, target))
            {
                CombatHistory.Strike(actor, target, null, MeleeStrikeOrigin.Ordinary, CombatChange.Miss, "", "[club]");
                CombatHistory.Strike(actor, target, null, MeleeStrikeOrigin.ExtraAttack, CombatChange.Strike, "Hit", "(Backswing)");
            }
            var rows = Rows(CombatHistory.At(0));
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("club", rows[0].Fact.Subject);
            Assert.False(rows[0].IsSkill);
            Assert.AreEqual("Backswing", rows[1].Fact.Subject);
            Assert.True(rows[1].IsSkill);
        }

        [Test]
        public void ASecondarySwingCannotHideTheFatalDamageOrClaimBothHits()
        {
            using (var action = CombatHistory.Begin("Your Conk"))
            {
                action.Power = "Cudgel_Conk";
                CombatHistory.Add(CombatChange.Contact, "You -> marlback scrabbler", "Conk");
                CombatHistory.Add(CombatChange.Strike, "Hit    You -> marlback scrabbler", "Conk");
                CombatHistory.Add(CombatChange.Damage, "", "marlback scrabbler", 7, 4);
                CombatHistory.Add(CombatChange.Contact, "You -> marlback scrabbler", "Backswing");
                CombatHistory.Add(CombatChange.Strike, "Hit    You -> marlback scrabbler", "Backswing");
                CombatHistory.Add(CombatChange.Damage, "", "marlback scrabbler", 4, 0);
                CombatHistory.Add(CombatChange.Death, "You", "marlback scrabbler");
            }
            var entry = CombatHistory.At(0);
            var lines = CombatLogView.Summary(entry, 3, 26);
            Assert.AreEqual("Conk", lines[0].Text);
            Assert.That(lines[1].Text, Does.EndWith("-7 HP"));
            Assert.That(lines[2].Text, Does.EndWith("died"));
            Assert.True(Rows(entry).Any(r => r.IsSkill && r.Fact.Subject == "Backswing"));
        }

        [Test]
        public void AnOlderIncomingSkillOnAParryKeepsBothParticipants()
        {
            using (var action = CombatHistory.Begin("Guard's Hook and Drag"))
            {
                action.Power = "Axe_HookAndDrag";
                CombatHistory.Add(CombatChange.Parry, "You parry the attack", "Hook");
            }
            var entry = CombatHistory.At(0);
            Assert.AreEqual("Guard -> you", CombatLogView.Heading(entry));
            Assert.AreEqual("Hook and Drag", Rows(entry).Single().Fact.Subject);
            var source = new CombatFact(CombatChange.Detail, "You", "From #1    Guard attacks you", 0, 0, 1);
            Assert.AreEqual("Source    Guard -> you", CombatLogView.Detail(source));
        }

        [Test]
        public void MovementAloneAndUnseenOpponentsDoNotGetInventedTargets()
        {
            using var f = new FiftySecondCombatFixture();
            var vault = new Acrobatics_Vault();
            var actor = f.Actor(vault);
            actor.SetTag("Player");
            MessageLog.Clear();
            Assert.True(f.Cast(actor, vault));
            Assert.AreEqual("Your Vault", CombatLogView.Heading(CombatHistory.At(0)));
            Assert.False(Rows(CombatHistory.At(0)).Any(r => r.IsSkill));
            var unknown = f.Target(13, 10);
            f.Zone.GetEntityCell(unknown).IsVisible = false;
            using (CombatHistory.Skill(actor, vault))
                CombatHistory.Strike(actor, unknown, null, MeleeStrikeOrigin.ActiveAbility, CombatChange.Strike, "Hit", "(Vault)");
            Assert.AreEqual("You -> unseen target", CombatLogView.Heading(CombatHistory.At(1)));
            Assert.That(Rows(CombatHistory.At(1)).Single().Fact.Text, Does.Not.Contain("probe"));
        }
    }
}

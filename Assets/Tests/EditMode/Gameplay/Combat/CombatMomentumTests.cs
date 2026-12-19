using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using NUnit.Framework;
using D = CavesOfOoo.Core.CombatMomentum.Discipline;
using F = CavesOfOoo.Core.CombatMomentum.Family;

namespace CavesOfOoo.Tests
{
    public sealed class CombatMomentumTests : FiftyWorldFixture
    {
        Entity Target(int x = 11)
        {
            var t = new Entity { BlueprintName = "PracticeTarget" };
            t.SetTag("Creature");
            t.AddPart(new PhysicsPart());
            t.AddPart(new StatusEffectsPart());
            t.AddPart(new RenderPart { DisplayName = "fighter" });
            t.Statistics["Hitpoints"] = new Stat { Owner=t, Name="Hitpoints", BaseValue=500, Max=500 };
            t.Statistics["AV"] = new Stat { Owner=t, Name="AV", BaseValue=0 };
            t.Statistics["DV"] = new Stat { Owner=t, Name="DV", BaseValue=0 };
            Assert.True(Zone.AddEntity(t, x, 10));
            Zone.GetCell(x, 10).Explored = Zone.GetCell(x, 10).IsVisible = true;
            return t;
        }

        int Read(D type, F? family = null) => CombatMomentum.Points(Actor, type, family);
        MeleeWeaponPart Blade() => Factory.CreateEntity("Dagger").GetPart<MeleeWeaponPart>();
        void Practice(Entity target, MeleeWeaponPart weapon, int count, bool thrown = false)
        {
            for (int i = 0; i < count; i++)
                CombatMomentum.Attack(Actor, target, weapon, thrown, false);
        }

        [Test] public void ReadingAnOldPlayerIsPure()
        {
            var before = Actor.IntProperties.ToArray();
            Assert.AreEqual(0, Read(D.Magic));
            StringAssert.Contains("Combat Momentum", CombatMomentum.Overview(Actor).ToPlainText());
            CollectionAssert.AreEquivalent(before, Actor.IntProperties);
        }

        [Test] public void GraceAndDecayAreLazyAndNeverCrossAPermanentFloor()
        {
            var target = Target();
            Practice(target, Blade(), 13);
            var saved = Actor.IntProperties.ToArray();
            Clock.AdvanceClock(349);
            Assert.AreEqual(130, Read(D.Melee));
            Clock.AdvanceClock(1);
            Assert.AreEqual(129, Read(D.Melee));
            Clock.AdvanceClock(12000);
            Assert.AreEqual(100, Read(D.Melee));
            Assert.AreEqual(100, Read(D.Melee, F.ShortBlades));
            CollectionAssert.AreEquivalent(saved, Actor.IntProperties);
            Practice(target, Blade(), 1);
            Assert.AreEqual(110, Read(D.Melee));
        }

        [Test] public void SameDaggerTwoDisciplinesAndSwitchingClassesKeepsSeparateClocks()
        {
            var target = Target();
            var dagger = Blade();
            Practice(target, dagger, 6);
            Clock.AdvanceClock(300);
            Practice(target, new MeleeWeaponPart { Attributes = "Cutting Axe" }, 4);
            Practice(target, dagger, 2, true);
            Clock.AdvanceClock(250);
            Assert.AreEqual(100, Read(D.Melee));
            Assert.AreEqual(55, Read(D.Melee, F.ShortBlades));
            Assert.AreEqual(40, Read(D.Melee, F.Axes));
            Assert.AreEqual(20, Read(D.Ranged, F.ShortBlades));
            Assert.AreEqual(0, Read(D.Ranged, F.Axes));
            Clock.AdvanceClock(12000);
            Assert.AreEqual(0, Read(D.Melee, F.ShortBlades));
            Assert.AreEqual(100, Read(D.Melee));
            Assert.AreEqual(0, Read(D.Ranged));
        }

        [Test] public void CapsDoNotPreventAnotherFamilyFromGrowing()
        {
            var target = Target();
            Practice(target, Blade(), 50);
            var hit = CombatMomentum.Attack(Actor, target, Blade(), false, false);
            Assert.AreEqual(400, hit.Power);
            Assert.AreEqual(400, hit.ClassPoints);
            Assert.AreEqual(4, hit.Penetration(null));
            Practice(target, new MeleeWeaponPart { Attributes="Bludgeoning Cudgel" }, 1);
            Assert.AreEqual(10, Read(D.Melee, F.Cudgels));
            StringAssert.Contains("MAX", CombatMomentum.Overview(Actor).ToPlainText());
        }

        [TestCase("Bludgeoning Unarmed", F.Unarmed)]
        [TestCase("Piercing Ice LongBlades", F.LongBlades)]
        [TestCase("Piercing Poison", F.ShortBlades)]
        [TestCase("Bludgeoning Lightning Cudgel", F.Cudgels)]
        [TestCase("Cutting Glaive", F.Glaives)]
        [TestCase("Cutting Axe", F.Axes)]
        [TestCase("Cutting Sonic", F.Cutting)]
        public void ClassificationPrefersWeaponTags(string tags, F expected)
        {
            Assert.AreEqual(expected, CombatMomentum.WeaponFamily(new MeleeWeaponPart { Attributes=tags }, false));
        }

        [Test] public void DefaultFistBuildsUnarmedRatherThanTheCudgelTrack()
        {
            var fist = CavesOfOoo.Core.Anatomy.NaturalWeaponFactory.Create("DefaultFist");
            CombatSystem.PerformSingleAttack(Actor, Target(), fist.GetPart<MeleeWeaponPart>(), false, Zone, new Random(22));
            Assert.AreEqual(10, Read(D.Melee, F.Unarmed));
            Assert.Zero(Read(D.Melee, F.Cudgels));
        }

        [Test] public void ConcealmentCorpsesObjectsAndBonusDamageCannotEarnPractice()
        {
            var target = Target();
            var weapon = Blade();
            CombatMomentum.Attack(Actor, target, weapon, false, true);
            CombatMomentum.Attack(Actor, target, weapon, false, false, bonusDamage:true);
            CombatMomentum.Attack(Actor, Actor, weapon, false, false);
            CombatMomentum.Attack(Actor, Factory.CreateEntity("Grass"), weapon, false, false);
            CombatMomentum.Attack(target, Actor, weapon, false, false);
            Assert.False(target.IntProperties.Keys.Any(key => key.StartsWith("Momentum.")));
            target.GetStat("Hitpoints").BaseValue = 0;
            Practice(target, weapon, 1);
            Assert.Zero(Read(D.Melee));
        }

        [Test] public void ActualMissCountsButCancelledAttackDoesNot()
        {
            var t = Target();
            var blade = Blade();
            blade.HitBonus = -100;
            CombatSystem.PerformSingleAttack(Actor, t, blade, true, Zone, null);
            Assert.Zero(Read(D.Melee));
            var result = CombatSystem.PerformSingleAttack(Actor, t, blade, true, Zone, new Random(1234));
            Assert.AreEqual(MeleeStrikeOutcome.NaturalMiss, result.Outcome);
            Assert.AreEqual(10, Read(D.Melee, F.ShortBlades));
        }

        [TestCase(true, 10)]
        [TestCase(false, 0)]
        public void ActualThrowMustReachACreature(bool creature, int expected)
        {
            if (creature) Target(16);
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(Carry("Dagger"), 16, 10, new Random(123)), Actor, Zone);
            Assert.True(result.Success);
            Assert.AreEqual(expected, Read(D.Ranged, F.ShortBlades));
            Assert.Zero(Read(D.Melee));
        }

        [Test] public void HiddenContactsDoNotRevealAHitThroughPoints()
        {
            var t = Target();
            Zone.GetCell(11,10).IsVisible = false;
            CombatSystem.PerformSingleAttack(Actor, t, Blade(), true, Zone, new Random(11));
            Assert.Zero(Read(D.Melee));
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(Carry("Dagger"), 11, 10, new Random(2)), Actor, Zone);
            Assert.True(result.Success);
            Assert.Zero(Read(D.Ranged));
        }

        [TestCase(0, false)]
        [TestCase(10, true)]
        public void PiercingImprovesConfusionWithoutAddingOtherEffects(int count, bool expected)
        {
            var t = Target();
            var w = Blade();
            Practice(t, w, count);
            SkillCombatHelpers.DealGuaranteedHitDamage(Actor, t, w, 5, Zone, new FixedRoll(11));
            Assert.AreEqual(expected, t.GetPart<StatusEffectsPart>().HasEffect<ConfusedEffect>());
            Assert.False(t.GetPart<StatusEffectsPart>().HasEffect<BleedingEffect>());
            Assert.False(t.GetPart<StatusEffectsPart>().HasEffect<PoisonedEffect>());
        }

        sealed class FixedRoll : Random
        {
            readonly int value;
            public FixedRoll(int value) { this.value = value; }
            public override int Next(int maxValue) => Math.Min(value, maxValue - 1);
        }

        [Test] public void OnlyPreviousPracticeBoostsRollsAtExactBoundaries()
        {
            var t = Target();
            var blade = Blade();
            var first = CombatMomentum.Attack(Actor, t, blade, false, false);
            Assert.Zero(first.Penetration(null));
            Practice(t, blade, 14);
            var hit = CombatMomentum.Attack(Actor, t, blade, false, false);
            Assert.AreEqual(2, hit.Penetration(new FixedRoll(49)));
            Assert.AreEqual(1, hit.Penetration(new FixedRoll(50)));
            Practice(t, blade, 10, true);
            var shot = CombatMomentum.Attack(Actor, t, blade, true, false);
            Assert.IsTrue(shot.RecoverMiss(new FixedRoll(1499)));
            Assert.IsFalse(shot.RecoverMiss(new FixedRoll(1500)));
        }

        [TestCase(0, false)]
        [TestCase(10, true)]
        public void GuaranteedStrikeBoostsActualNativeBleedAndPoisonRollsOnly(int count, bool expected)
        {
            var t = Target();
            var w = new MeleeWeaponPart { Attributes="Cutting Axe", OnHitEffectsRaw="Poisoned,25,1d4,6,0" };
            Practice(t, w, count);
            SkillCombatHelpers.DealGuaranteedHitDamage(Actor, t, w, 5, Zone, new FixedRoll(26));
            Assert.AreEqual(expected, t.GetPart<StatusEffectsPart>().HasEffect<BleedingEffect>());
            Assert.AreEqual(expected, t.GetPart<StatusEffectsPart>().HasEffect<PoisonedEffect>());
            Assert.False(t.GetPart<StatusEffectsPart>().HasEffect<ConfusedEffect>());
            Assert.AreEqual(0, CombatMomentum.AfflictionChance(0, 400));
            Assert.AreEqual(100, CombatMomentum.AfflictionChance(99, 400));
            Assert.AreEqual(100, CombatMomentum.AfflictionChance(100, 400));
        }

        [Test] public void FractionalSpellSavingsAccumulateWithoutChangingZeroOrOneTurnSpells()
        {
            for (int i=0; i<40; i++) CombatMomentum.Cast(Actor, "Pyromancy_Kindle", 0);
            Assert.AreEqual(0, CombatMomentum.Cast(Actor, "Pyromancy_Kindle", 0));
            Assert.AreEqual(1, CombatMomentum.Cast(Actor, "Pyromancy_Kindle", 1));
            int total = 0;
            for (int i=0; i<5; i++) total += CombatMomentum.Cast(Actor, "Cryomancy_IceLance", 7);
            Assert.AreEqual(28, total);
            Assert.AreEqual(50, Read(D.Magic, F.Cryomancy));
            Assert.AreEqual(400, Read(D.Magic, F.Pyromancy));
        }

        [Test] public void ReaderGroupsClassesByUseAndExplainsLockedLevels()
        {
            var target = Target();
            Practice(target, Blade(), 11);
            Practice(target, Blade(), 4, true);
            CombatMomentum.Cast(Actor, "Cryomancy_IceLance", 7);
            var overview = CombatMomentum.Overview(Actor);
            Assert.True(overview.HasDetails);
            StringAssert.Contains("Lv 1", overview.Sections[0].Heading);
            StringAssert.Contains("+1.1", overview.Sections[0].Text);
            StringAssert.Contains("+4 points", overview.Sections[0].Text);
            StringAssert.Contains("6%", overview.Sections[1].Text);
            StringAssert.Contains("+1 point", overview.Sections[1].Text);
            StringAssert.Contains("No chance rolls", overview.Sections[2].Text);
        }

        [Test] public void RoutedSpellPaysOnceAndKeepsTheBaseCooldown()
        {
            Target(12);
            if (Actor.GetPart<ActivatedAbilitiesPart>() == null) Actor.AddPart(new ActivatedAbilitiesPart());
            if (Actor.GetPart<SkillsPart>() == null) Actor.AddPart(new SkillsPart());
            var skills = Actor.GetPart<SkillsPart>();
            var spell = new Galvanism_GroundSurge();
            Assert.True(skills.AddSkill(spell));
            bool Cast(int dx) => skills.TryRouteSkillCommand("CommandGroundSurge", Zone, new Random(5), dx, 0);
            Assert.False(Cast(0));
            Assert.Zero(Read(D.Magic));
            for (int i=0; i<20; i++) CombatMomentum.Cast(Actor, "Pyromancy_Kindle", 0);
            Assert.True(Cast(1));
            var ability = Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(spell.ActivatedAbilityID);
            Assert.AreEqual(30, ability.MaxCooldown);
            Assert.AreEqual(27, ability.CooldownRemaining);
            Assert.False(Cast(1));
            Assert.AreEqual(210, Read(D.Magic));
            Assert.AreEqual(10, Read(D.Magic, F.Galvanism));
        }
    }
}

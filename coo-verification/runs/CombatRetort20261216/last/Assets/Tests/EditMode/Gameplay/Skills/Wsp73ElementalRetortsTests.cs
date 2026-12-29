using System;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP7.3 — Tests for the 4 elemental retort powers
    /// (Pyromancy_ScorchRetort, Cryomancy_FrostRetort,
    /// Galvanism_ShockRetort, Corrosion_AcidRetort).
    ///
    /// <para>Pattern: each is a defender-side passive that fires
    /// from <c>OnDefenderAfterAttackMissed</c> when an attack on
    /// the defender misses. Deals a small flat elemental damage
    /// to the original attacker.</para>
    /// </summary>
    public class Wsp73ElementalRetortsTests
    {
        [SetUp]
        public void Setup()
        {
            MessageLog.Clear();
            SkillRegistry.ResetForTests();
        }

        // ── Fixture helpers ─────────────────────────────────────────────

        private static Entity MakeFighter(string name, int hp = 100)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat
                { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new SkillsPart());
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static SkillEventContext MakeMissContext(Entity attacker, Entity defender)
        {
            return new SkillEventContext
            {
                Attacker = attacker, Defender = defender,
                Damage = null, ActualDamage = 0,
                Zone = null, Rng = new Random(0),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // ScorchRetort — 3 Heat damage to attacker on miss
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void ScorchRetort_OnMiss_DealsHeatDamageToAttacker()
        {
            var defender = MakeFighter("defender");
            var skill = new Pyromancy_ScorchRetort();
            defender.GetPart<SkillsPart>().AddSkill(skill, source: "test");

            var attacker = MakeFighter("attacker");
            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));

            Assert.AreEqual(Pyromancy_ScorchRetort.RETORT_DAMAGE,
                hpBefore - attacker.GetStatValue("Hitpoints"),
                "ScorchRetort must deal RETORT_DAMAGE Heat damage to attacker on miss.");
        }

        [Test]
        public void ScorchRetort_NullAttacker_NoCrash()
        {
            var skill = new Pyromancy_ScorchRetort();
            var ctx = new SkillEventContext
            {
                Attacker = null, Defender = MakeFighter("defender"),
                Rng = new Random(0),
            };
            Assert.DoesNotThrow(() => skill.OnDefenderAfterAttackMissed(ctx));
        }

        [Test]
        public void ScorchRetort_HeatResistantAttacker_TakesReducedDamage()
        {
            // Pin the elemental tagging — a Heat-resistant attacker
            // takes reduced retort damage (proves the damage is
            // properly Heat-tagged for the resistance pipeline).
            var defender = MakeFighter("defender");
            defender.GetPart<SkillsPart>().AddSkill(new Pyromancy_ScorchRetort(),
                source: "test");
            var skill = defender.GetPart<SkillsPart>().GetSkill("Pyromancy_ScorchRetort");

            var attacker = MakeFighter("attacker");
            attacker.Statistics["HeatResistance"] = new Stat
                { Owner = attacker, Name = "HeatResistance", BaseValue = 100,
                  Min = -100, Max = 100 };

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            int hpAfter = attacker.GetStatValue("Hitpoints");

            Assert.AreEqual(0, hpBefore - hpAfter,
                "100% HeatResistance must absorb all ScorchRetort damage. " +
                "If attacker takes damage, the retort isn't being tagged Heat correctly.");
        }

        // ════════════════════════════════════════════════════════════════
        // FrostRetort — 3 Cold damage to attacker on miss
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void FrostRetort_OnMiss_DealsColdDamageToAttacker()
        {
            var defender = MakeFighter("defender");
            var skill = new Cryomancy_FrostRetort();
            defender.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            var attacker = MakeFighter("attacker");

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(Cryomancy_FrostRetort.RETORT_DAMAGE,
                hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        [Test]
        public void FrostRetort_ColdResistantAttacker_TakesReducedDamage()
        {
            var defender = MakeFighter("defender");
            defender.GetPart<SkillsPart>().AddSkill(new Cryomancy_FrostRetort(),
                source: "test");
            var skill = defender.GetPart<SkillsPart>().GetSkill("Cryomancy_FrostRetort");

            var attacker = MakeFighter("attacker");
            attacker.Statistics["ColdResistance"] = new Stat
                { Owner = attacker, Name = "ColdResistance", BaseValue = 100,
                  Min = -100, Max = 100 };

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(0, hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        // ════════════════════════════════════════════════════════════════
        // ShockRetort — 3 Electric damage to attacker on miss
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void ShockRetort_OnMiss_DealsElectricDamageToAttacker()
        {
            var defender = MakeFighter("defender");
            var skill = new Galvanism_ShockRetort();
            defender.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            var attacker = MakeFighter("attacker");

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(Galvanism_ShockRetort.RETORT_DAMAGE,
                hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        [Test]
        public void ShockRetort_ElectricResistantAttacker_TakesReducedDamage()
        {
            var defender = MakeFighter("defender");
            defender.GetPart<SkillsPart>().AddSkill(new Galvanism_ShockRetort(),
                source: "test");
            var skill = defender.GetPart<SkillsPart>().GetSkill("Galvanism_ShockRetort");

            var attacker = MakeFighter("attacker");
            attacker.Statistics["ElectricResistance"] = new Stat
                { Owner = attacker, Name = "ElectricResistance", BaseValue = 100,
                  Min = -100, Max = 100 };

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(0, hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        // ════════════════════════════════════════════════════════════════
        // AcidRetort — 3 Acid damage to attacker on miss
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void AcidRetort_OnMiss_DealsAcidDamageToAttacker()
        {
            var defender = MakeFighter("defender");
            var skill = new Corrosion_AcidRetort();
            defender.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            var attacker = MakeFighter("attacker");

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(Corrosion_AcidRetort.RETORT_DAMAGE,
                hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        [Test]
        public void AcidRetort_AcidResistantAttacker_TakesReducedDamage()
        {
            var defender = MakeFighter("defender");
            defender.GetPart<SkillsPart>().AddSkill(new Corrosion_AcidRetort(),
                source: "test");
            var skill = defender.GetPart<SkillsPart>().GetSkill("Corrosion_AcidRetort");

            var attacker = MakeFighter("attacker");
            attacker.Statistics["AcidResistance"] = new Stat
                { Owner = attacker, Name = "AcidResistance", BaseValue = 100,
                  Min = -100, Max = 100 };

            int hpBefore = attacker.GetStatValue("Hitpoints");
            skill.OnDefenderAfterAttackMissed(MakeMissContext(attacker, defender));
            Assert.AreEqual(0, hpBefore - attacker.GetStatValue("Hitpoints"));
        }

        // ════════════════════════════════════════════════════════════════
        // ALL 4 RETORTS STACK — defender with all 4 elemental retorts
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void AllFourRetorts_OnMiss_DealAggregateElementalDamage()
        {
            // Defender owns all 4. Attack misses → each retort fires
            // independently. Total = 4 × RETORT_DAMAGE = 12 HP if no
            // resistances apply.
            var defender = MakeFighter("defender");
            defender.GetPart<SkillsPart>().AddSkill(new Pyromancy_ScorchRetort(),
                source: "test");
            defender.GetPart<SkillsPart>().AddSkill(new Cryomancy_FrostRetort(),
                source: "test");
            defender.GetPart<SkillsPart>().AddSkill(new Galvanism_ShockRetort(),
                source: "test");
            defender.GetPart<SkillsPart>().AddSkill(new Corrosion_AcidRetort(),
                source: "test");

            var attacker = MakeFighter("attacker");
            int hpBefore = attacker.GetStatValue("Hitpoints");
            // Use the dispatcher (real path) — all 4 retorts fire.
            SkillEventDispatcher.DefenderAfterAttackMissed(defender,
                MakeMissContext(attacker, defender));

            int totalDamage = hpBefore - attacker.GetStatValue("Hitpoints");
            Assert.AreEqual(4 * Pyromancy_ScorchRetort.RETORT_DAMAGE, totalDamage,
                "All 4 retorts must fire independently via the dispatcher path. " +
                $"Expected 4×3=12 HP damage; got {totalDamage}.");
        }

        // Shared contact feedback and reaction order.

        private static BaseSkillPart Retort(string element)
        {
            switch (element)
            {
                case "Heat": return new Pyromancy_ScorchRetort();
                case "Cold": return new Cryomancy_FrostRetort();
                case "Electric": return new Galvanism_ShockRetort();
                case "Acid": return new Corrosion_AcidRetort();
                default: throw new ArgumentException(element);
            }
        }

        private static string[] Elements => new[] { "Heat", "Cold", "Electric", "Acid" };

        [Test, Combinatorial]
        public void RetortContact_ShowsTheActualLossOnceBeforeDeath([ValueSource(nameof(Elements))] string element,
            [Values("ordinary", "resisted", "partial", "lethal", "stale")] string outcome)
        {
            SkillRegistry.EnsureInitialized();
            var defender = MakeFighter("you");
            defender.SetTag("Player");
            var skill = Retort(element);
            var target = MakeFighter("snake", outcome == "lethal" ? 1 : 14);
            if (outcome == "stale") target.GetStat("Hitpoints").BaseValue = 0;
            string stat = element + "Resistance";
            target.Statistics[stat] = new Stat { Name = stat, Owner = target, Min = 0, Max = 100,
                BaseValue = outcome == "resisted" ? 100 : outcome == "partial" ? 50 : 0 };
            int before = target.GetStatValue("Hitpoints");
            MessageLog.Clear();
            skill.OnDefenderAfterAttackMissed(MakeMissContext(target, defender));
            int lost = before - target.GetStatValue("Hitpoints");
            var lines = MessageLog.GetRecent(25);
            if (outcome == "stale")
            {
                Assert.IsEmpty(lines);
                return;
            }
            if (outcome == "partial") Assert.That(lost, Is.InRange(1, 2));
            else Assert.AreEqual(outcome == "resisted" ? 0 : outcome == "lethal" ? 1 : 3, lost);
            string label = skill.DisplayName;
            Assert.AreEqual(1, lines.FindAll(l => l.Contains(label)).Count, string.Join("\n", lines));
            string hit = lines.Find(l => l.Contains(label));
            StringAssert.Contains("snake", hit);
            StringAssert.Contains(lost == 0 ? "no damage" : $"for {lost} damage", hit);
            if (outcome == "lethal")
            {
                Assert.AreEqual(1, lines.FindAll(l => l.Contains("is killed")).Count);
                Assert.Less(lines.IndexOf(hit), lines.FindIndex(l => l.Contains("is killed")));
            }
        }

        [TestCase(false, 1)]
        [TestCase(true, 1)]
        [TestCase(false, 4)]
        [TestCase(true, 7)]
        public void RetortContact_StopsOnlyAfterTheLethalReply(bool reverse, int hp)
        {
            SkillRegistry.EnsureInitialized();
            var defender = MakeFighter("keeper");
            var target = MakeFighter("snake", hp);
            var first = Retort(reverse ? "Cold" : "Heat");
            var second = Retort(reverse ? "Heat" : "Cold");
            var skills = defender.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(first, source: "test"));
            Assert.True(skills.AddSkill(second, source: "test"));
            MessageLog.Clear();
            SkillEventDispatcher.DefenderAfterAttackMissed(defender, MakeMissContext(target, defender));
            Assert.AreEqual(Math.Max(0, hp - 6), target.GetStatValue("Hitpoints"));
            var lines = MessageLog.GetRecent(25);
            var replies = lines.FindAll(l => l.Contains("Retort"));
            Assert.AreEqual(hp <= 3 ? 1 : 2, replies.Count, string.Join("\n", lines));
            StringAssert.Contains(first.DisplayName, replies[0]);
            if (hp > 3) StringAssert.Contains(second.DisplayName, replies[1]);
            Assert.AreEqual(hp <= 6 ? 1 : 0, lines.FindAll(l => l.Contains("is killed")).Count);
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void RetortContact_RespectsEachParticipantsVisibility(bool seenOwner, bool seenTarget)
        {
            SkillRegistry.EnsureInitialized();
            var traveler = MakeFighter("you"); traveler.SetTag("Player");
            var owner = MakeFighter("Copperstripe");
            var target = MakeFighter("scrabbler");
            var zone = new Zone();
            Assert.True(zone.AddEntity(traveler, 3, 5));
            Assert.True(zone.AddEntity(owner, 5, 5));
            Assert.True(zone.AddEntity(target, 6, 5));
            zone.GetCell(5, 5).Explored = zone.GetCell(6, 5).Explored = true;
            zone.GetCell(5, 5).IsVisible = seenOwner;
            zone.GetCell(6, 5).IsVisible = true;
            target.GetPart<RenderPart>().Visible = seenTarget;
            var ctx = MakeMissContext(target, owner);
            ctx.Zone = zone;
            MessageLog.Clear();
            Retort("Electric").OnDefenderAfterAttackMissed(ctx);
            Assert.AreEqual(97, target.GetStatValue("Hitpoints"));
            string log = string.Join("\n", MessageLog.GetRecent(20));
            Assert.AreEqual(seenTarget, log.Contains("scrabbler"), log);
            Assert.AreEqual(seenTarget && seenOwner, log.Contains("Copperstripe"), log);
            Assert.AreEqual(seenTarget && seenOwner, log.Contains("Shock Retort"), log);
            Assert.AreEqual(seenTarget, log.Contains("3 damage"), log);
        }

        private sealed class ResponseProbe : Part
        {
            public bool Reflect;
            public Entity Source;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeTakeDamage") return true;
                Source = e.GetParameter<Entity>("Source");
                if (!Reflect) return false;
                CombatSystem.ApplyDamage(Source, 1, ParentEntity, null);
                return true;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RetortContact_VetoOrReflectionDoesNotBorrowASecondReply(bool reflect)
        {
            SkillRegistry.EnsureInitialized();
            var owner = MakeFighter("keeper", 1);
            var target = MakeFighter("snake", 12);
            var probe = new ResponseProbe { Reflect = reflect };
            target.AddPart(probe);
            var ctx = MakeMissContext(target, owner);
            MessageLog.Clear();
            Retort("Cold").OnDefenderAfterAttackMissed(ctx);
            Assert.AreSame(owner, probe.Source);
            Assert.AreEqual(reflect ? 0 : 1, owner.GetStatValue("Hitpoints"));
            Assert.AreEqual(reflect ? 9 : 12, target.GetStatValue("Hitpoints"));
            if (reflect) Retort("Heat").OnDefenderAfterAttackMissed(ctx);
            var lines = MessageLog.GetRecent(20).FindAll(l => l.Contains("Retort"));
            Assert.AreEqual(1, lines.Count);
            StringAssert.Contains("Frost Retort", lines[0]);
            StringAssert.Contains(reflect ? "for 3 damage" : "no damage", lines[0]);
        }

        [Test]
        public void RetortContact_UsesTheSameVisibleDirectionAsTheMiss()
        {
            SkillRegistry.EnsureInitialized();
            var zone = new Zone();
            var defender = MakeFighter("you"); defender.SetTag("Player");
            var target = MakeFighter("snake"); target.ID = "first";
            var other = MakeFighter("snake"); other.ID = "second";
            Assert.True(zone.AddEntity(defender, 5, 5));
            Assert.True(zone.AddEntity(target, 5, 6));
            Assert.True(zone.AddEntity(other, 6, 6));
            zone.GetCell(5, 6).Explored = zone.GetCell(6, 6).Explored = true;
            zone.GetCell(5, 6).IsVisible = zone.GetCell(6, 6).IsVisible = true;
            var ctx = MakeMissContext(target, defender); ctx.Zone = zone;
            MessageLog.Clear();
            Retort("Acid").OnDefenderAfterAttackMissed(ctx);
            StringAssert.Contains("snake (south)", MessageLog.GetLast());
            Assert.AreEqual(100, other.GetStatValue("Hitpoints"));
        }

        [Test]
        public void Wsp73Retorts_AllRegisteredInSkillRegistryFromJson()
        {
            SkillRegistry.EnsureInitialized();
            string[] retorts = new[]
            {
                "Pyromancy_ScorchRetort",
                "Cryomancy_FrostRetort",
                "Galvanism_ShockRetort",
                "Corrosion_AcidRetort",
            };
            foreach (var className in retorts)
            {
                Assert.IsTrue(SkillRegistry.TryGetPowerByClass(className, out var power),
                    $"WSP7.3 retort '{className}' must register from JSON.");
                Assert.AreEqual(1, power.Cost);
                Assert.IsFalse(string.IsNullOrEmpty(power.Description));
            }
        }
    }
}

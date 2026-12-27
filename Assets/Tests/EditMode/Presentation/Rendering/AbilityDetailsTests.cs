using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    internal static class AbilityClarityTestSupport
    {
        internal static object Query(string typeName, string methodName, params object[] args)
        {
            var type = typeof(InputHandler).Assembly.GetType("CavesOfOoo.Rendering." + typeName);
            Assert.NotNull(type, "Missing player clarity query: " + typeName);
            var method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(method, "Missing query method: " + methodName);
            return method.Invoke(null, args);
        }
        internal static Entity Actor(string name = "reader")
        {
            var actor = new Entity { ID = name, BlueprintName = name };
            actor.Tags.Add("Creature", ""); actor.Tags.Add("Player", "");
            actor.AddPart(new RenderPart { DisplayName = name, Visible = true });
            actor.AddPart(new PhysicsPart()); actor.AddPart(new InventoryPart());
            actor.AddPart(new ActivatedAbilitiesPart()); actor.AddPart(new SkillsPart());
            actor.AddPart(new StatusEffectsPart());
            foreach (var stat in new[] { "Hitpoints", "SP", "Speed", "Ego", "Strength", "Agility", "Intelligence", "Willpower", "Toughness" })
                actor.Statistics[stat] = new Stat { Name = stat, BaseValue = 100, Max = 100, Owner = actor };
            return actor;
        }
        internal static string Skill(Entity actor, string name) => (string)Query("AbilityDetailsBuilder", "BuildForSkill", actor, name);
        internal static string Ability(Entity actor, Guid id) => (string)Query("AbilityDetailsBuilder", "BuildForAbility", actor, id);
        internal static void Reset() { SkillRegistry.ResetForTests(); SkillRegistry.EnsureInitialized(); ResonanceSystem.ResetForTests(); ResonanceSystem.EnsureInitialized(); MessageLog.Clear(); }
    }

    public class AbilityDetailsTests
    {
        [SetUp] public void SetUp() => AbilityClarityTestSupport.Reset();
        [TearDown] public void TearDown() { SkillRegistry.ResetForTests(); ResonanceSystem.ResetForTests(); MessageLog.Clear(); }

        [Test]
        public void RollChoice_SkillDetailsAndBothReadyReadersTrackTheCurrentWound()
        {
            var actor = AbilityClarityTestSupport.Actor("you");
            var power = new Acrobatics_EvasiveRoll();
            var effects = actor.GetPart<StatusEffectsPart>();
            actor.ApplyEffect(new AcidicEffect());
            actor.ApplyEffect(new PoisonedEffect());
            actor.ApplyEffect(new BleedingEffect());
            StringAssert.Contains("Would clear bleeding.", AbilityClarityTestSupport.Skill(actor, power.Name));
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(power));
            var abilities = actor.GetPart<ActivatedAbilitiesPart>();
            abilities.AssignAbilityToSlot(power.ActivatedAbilityID, 2);
            var ability = abilities.GetAbility(power.ActivatedAbilityID);
            string Manager() => AbilityManagerStateBuilder.BuildRowDescription(AbilityManagerStateBuilder.Build(actor).Rows.Single());
            HotbarSnapshot Bar() => HotbarStateBuilder.Build(actor, 2, null);

            var before = Bar();
            StringAssert.Contains("Would clear bleeding.", before.SummaryText);
            StringAssert.Contains("Would clear bleeding.", Manager());
            Assert.AreSame(before, Bar());
            string detail = AbilityClarityTestSupport.Ability(actor, ability.ID);
            StringAssert.Contains("Would clear bleeding.", detail);
            StringAssert.Contains("without moving", detail);
            StringAssert.Contains("60 turns", detail);
            StringAssert.DoesNotContain("0 cells", detail);
            Assert.AreEqual(3, effects.GetAllEffects().Count);
            Assert.Zero(ability.CooldownRemaining);
            effects.RemoveEffect(typeof(BleedingEffect));
            StringAssert.Contains("Would clear poison.", Bar().SummaryText);
            StringAssert.Contains("Would clear poison.", Manager());
            StringAssert.Contains("Would clear bleeding.", before.SummaryText);
            ability.CooldownRemaining = 59;
            StringAssert.DoesNotContain("Would clear", Manager());
            StringAssert.DoesNotContain("Would clear", Bar().SummaryText);
            StringAssert.Contains("59 remaining", AbilityClarityTestSupport.Ability(actor, ability.ID));
        }

        [Test]
        public void RollChoice_ClearsCorrosionButLeavesLiquidAcidToRinse()
        {
            var actor = AbilityClarityTestSupport.Actor("you");
            var roll = new Acrobatics_EvasiveRoll();
            var coat = new LiquidCoveredEffect("acid", 21);
            Assert.True(actor.ApplyEffect(coat));
            Assert.True(actor.ApplyEffect(new AcidicEffect()));
            StringAssert.Contains("Would clear corrosion.", AbilityClarityTestSupport.Skill(actor, roll.Name));
            MessageLog.Clear();
            Assert.True(roll.OnCommand(new SkillEventContext { Attacker = actor }));
            Assert.AreEqual("Evasive Roll cleared corrosion.", MessageLog.GetLast());
            Assert.AreSame(coat, actor.GetEffect<LiquidCoveredEffect>());
            Assert.AreEqual(21, coat.Amount);
            StringAssert.Contains("Nothing to clear", AbilityClarityTestSupport.Skill(actor, roll.Name));
        }

        [Test]
        public void RollChoice_OrdinaryGripAndWetnessDoNotPromiseAnEscape()
        {
            var actor = AbilityClarityTestSupport.Actor();
            var power = new Acrobatics_EvasiveRoll();
            actor.GetPart<StatusEffectsPart>().RestoreEffectsForLoad(
                new System.Collections.Generic.List<Effect> { new WetEffect(), new GrappledEffect() });
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(power));
            actor.GetPart<ActivatedAbilitiesPart>().AssignAbilityToSlot(power.ActivatedAbilityID, 2);
            StringAssert.Contains("Nothing to clear. No turn or cooldown spent.", AbilityClarityTestSupport.Ability(actor, power.ActivatedAbilityID));
            StringAssert.Contains("Nothing to clear", HotbarStateBuilder.Build(actor, 2, null).SummaryText);
            actor.Tags.Remove("Player");
            actor.ApplyEffect(new BleedingEffect());
            StringAssert.DoesNotContain("Would clear", AbilityClarityTestSupport.Skill(actor, power.Name));
        }

        [Test] public void ChargingStrikeDescribesTheVisibleContactAndConfirmationBeforeAndAfterLearning()
        {
            var actor = AbilityClarityTestSupport.Actor();
            var skill = new Cudgel_ChargingStrike();
            string before = AbilityClarityTestSupport.Skill(actor,skill.Name);
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            foreach (string text in new[] { before, AbilityClarityTestSupport.Ability(actor,skill.ActivatedAbilityID) })
            {
                StringAssert.Contains("up to " + Cudgel_ChargingStrike.CHARGE_DISTANCE + " cells",text);
                StringAssert.Contains("first creature",text);
                StringAssert.Contains("see",text);
                StringAssert.Contains("confirm",text.ToLowerInvariant());
                StringAssert.Contains(Cudgel_ChargingStrike.CHARGE_DAMAGE_BONUS_PERCENT + "%",text);
            }
        }

        [TestCase(true)] [TestCase(false)]
        public void AdjacentStrikeDescriptionsMatchAttemptsAndConditionsBeforeAndAfterLearning(bool shank)
        {
            var actor = AbilityClarityTestSupport.Actor();
            BaseSkillPart power = shank ? (BaseSkillPart)new ShortBlades_Shank() : new ShortBlades_Flurry();
            string unlearned = AbilityClarityTestSupport.Skill(actor, power.Name);
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(power));
            var skill = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(power.ActivatedAbilityID);
            string learned = AbilityClarityTestSupport.Ability(actor,skill.ID);
            foreach (string text in new[] { unlearned, learned })
            {
                StringAssert.Contains("Piercing",text);
                StringAssert.Contains("Range: 1 cell.",text);
                StringAssert.Contains(skill.MaxCooldown + " turns",text);
                if (shank)
                {
                    StringAssert.Contains("+" + ShortBlades_Shank.PEN_PER_NEG_EFFECT + " penetration",text);
                    StringAssert.Contains("Bleeding counts",text);
                    StringAssert.Contains("Missing HP and Soaked do not",text);
                }
                else
                {
                    StringAssert.Contains("up to " + ShortBlades_Flurry.FLURRY_STRIKE_COUNT,text);
                    StringAssert.Contains("Each strike can miss",text);
                    StringAssert.DoesNotContain("stack 3 times",text);
                }
            }
            Assert.Zero(skill.CooldownRemaining);
        }

        [Test]
        public void InjuryWetnessAndRenewedBleedingGiveTheAdvertisedCount()
        {
            var target = AbilityClarityTestSupport.Actor();
            target.GetStat("Hitpoints").BaseValue = 10;
            Assert.Zero(ShortBlades_Shank.CountNegativeEffects(target));
            target.ApplyEffect(new WetEffect());
            Assert.NotNull(target.GetEffect<WetEffect>());
            Assert.Zero(ShortBlades_Shank.CountNegativeEffects(target));
            target.ApplyEffect(new BleedingEffect());
            Assert.AreEqual(1,ShortBlades_Shank.CountNegativeEffects(target));
            target.ApplyEffect(new BleedingEffect(18));
            Assert.AreEqual(1,ShortBlades_Shank.CountNegativeEffects(target));
        }

        [Test] public void UnownedPowerShowsWholeDescriptionActualRangeAndCooldownWithoutLearning()
        {
            var actor = AbilityClarityTestSupport.Actor();
            Assert.True(SkillRegistry.TryGetPowerByClass("Rites_HangingBolt", out var power));
            string prose = power.Description;
            int parts = actor.Parts.Count;
            string text = AbilityClarityTestSupport.Skill(actor, power.Class);
            StringAssert.Contains(prose, text);
            StringAssert.Contains("Range: 6 cells.", text); StringAssert.Contains("Cooldown: 30", text);
            StringAssert.Contains("1 ink", text); StringAssert.Contains("2 marks", text);
            StringAssert.Contains("companion", text.ToLowerInvariant());
            StringAssert.Contains("Rites", text);
            Assert.AreEqual(parts, actor.Parts.Count); Assert.False(actor.GetPart<SkillsPart>().HasSkill(power.Class));
            Assert.Zero(actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Count);
            Assert.AreEqual(100, actor.GetStatValue("SP"));
        }
        [Test] public void PassiveHasFullProseWithoutInventedActiveRangeOrCooldown()
        {
            var actor = AbilityClarityTestSupport.Actor();
            string text = AbilityClarityTestSupport.Skill(actor, "Axe_Decapitate");
            Assert.True(SkillRegistry.TryGetPowerByClass("Axe_Decapitate", out var power));
            StringAssert.Contains(power.Description, text); StringAssert.Contains("Passive", text);
            StringAssert.DoesNotContain("Cooldown:", text); StringAssert.DoesNotContain("Range:", text);
        }
        [Test]
        public void RiteReadinessTracksTheFirstChargedBookAndIgnoresRentalInk()
        {
            var actor = AbilityClarityTestSupport.Actor();
            RentalSystem.SetInk(actor, 50);
            var rite = new Rites_ShatteredRime();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(rite));
            var buttons = actor.GetPart<ActivatedAbilitiesPart>();
            buttons.AssignAbilityToSlot(rite.ActivatedAbilityID, 6);
            var ability = buttons.GetAbility(rite.ActivatedAbilityID);
            var pack = actor.GetPart<InventoryPart>();
            string Manager() => AbilityManagerStateBuilder.BuildRowDescription(AbilityManagerStateBuilder.Build(actor).Rows.Single());
            HotbarSnapshot Bar() => HotbarStateBuilder.Build(actor, 6, null);
            GrimoireChargePart AddBook(string name, int amount)
            {
                var book = new Entity { ID = name };
                var ink = new GrimoireChargePart { Charges = amount };
                book.AddPart(ink);
                pack.Objects.Add(book);
                return ink;
            }

            var empty = Bar();
            StringAssert.DoesNotContain("READY", empty.SummaryText);
            StringAssert.Contains("grimoire", empty.SummaryText);
            StringAssert.Contains("grimoire", Manager());
            StringAssert.DoesNotContain("Ready:", AbilityClarityTestSupport.Ability(actor, ability.ID));
            var dry = AddBook("dry", 0);
            var depleted = Bar();
            Assert.AreNotSame(empty, depleted);
            StringAssert.Contains("Re-ink", depleted.SummaryText);
            StringAssert.Contains("Re-ink", Manager());
            Assert.AreSame(depleted, Bar());
            var last = AddBook("another", 1);
            var charged = Bar();
            StringAssert.Contains("READY", charged.SummaryText);
            StringAssert.Contains("cone 3", charged.SummaryText);
            StringAssert.Contains("ready", Manager());
            StringAssert.Contains("1 ink remaining", AbilityClarityTestSupport.Ability(actor, ability.ID));
            Assert.AreSame(charged, Bar());
            Assert.True(last.TrySpend());
            StringAssert.Contains("Re-ink", Bar().SummaryText);
            var other = HotbarStateBuilder.Build(actor, 1, null).Slots[6];
            Assert.True(other.Occupied);
            StringAssert.DoesNotContain("READY", HudHotbarPresentation.StateLabel(other));
            ability.CooldownRemaining = 7;
            StringAssert.Contains("CD7", Bar().SummaryText);
            StringAssert.Contains("7T", Manager());
            ability.CooldownRemaining = 0;
            dry.Charges = 3;
            StringAssert.Contains("READY", Bar().SummaryText);
            Assert.AreEqual(3, dry.Charges);
            pack.Objects.Clear();
            StringAssert.Contains("grimoire", Bar().SummaryText);
            StringAssert.Contains("Re-ink", depleted.SummaryText);
            Assert.AreEqual(50, RentalSystem.GetInk(actor));
        }

        [Test] public void OwnedAbilityDetailsReflectCurrentCooldownAndRetainFullDescription()
        {
            var actor = AbilityClarityTestSupport.Actor(); var rite = new Rites_HangingBolt();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(rite));
            var ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(rite.ActivatedAbilityID);
            ability.CooldownRemaining = 7;
            string text = AbilityClarityTestSupport.Ability(actor, ability.ID);
            StringAssert.Contains("7 remaining", text); StringAssert.Contains("Cooldown: 30", text);
            StringAssert.Contains("No ink", text);
            ability.CooldownRemaining = 0;
            StringAssert.DoesNotContain("7 remaining", AbilityClarityTestSupport.Ability(actor, ability.ID));
        }
        [TestCase(null)] [TestCase("")] [TestCase("NotARegisteredPower")]
        public void UnknownSkillCannotExposeAnInventedDetail(string name)
        { Assert.IsTrue(string.IsNullOrEmpty(AbilityClarityTestSupport.Skill(AbilityClarityTestSupport.Actor(), name))); }
        [Test] public void ForeignAbilityIdDoesNotFallBackToAnotherOwnedAbility()
        {
            var actor = AbilityClarityTestSupport.Actor(); actor.GetPart<SkillsPart>().AddSkill(new Rites_HangingBolt());
            Assert.IsTrue(string.IsNullOrEmpty(AbilityClarityTestSupport.Ability(actor, Guid.NewGuid())));
        }
        [TestCase(true)] [TestCase(false)]
        public void HiddenAndObfuscatedUnownedRowsDoNotLeakProse(bool hidden)
        {
            var actor = AbilityClarityTestSupport.Actor(); SkillRegistry.TryGetPowerByClass("Rites_HangingBolt", out var row);
            row.Description = "SECRET_DETAIL_MARKER";
            if (hidden) row.Hidden = true; else { row.Obfuscated = true; row.Attribute = "Ego"; row.Minimum = "1000"; }
            string text = AbilityClarityTestSupport.Skill(actor, row.Class) ?? "";
            StringAssert.DoesNotContain("SECRET_DETAIL_MARKER", text);
            actor.GetPart<SkillsPart>().AddSkill(new Rites_HangingBolt());
            StringAssert.Contains("SECRET_DETAIL_MARKER", AbilityClarityTestSupport.Skill(actor, row.Class));
        }
        [Test] public void LongDescriptionIsPreservedPastTheOldFooterLimit()
        {
            var actor = AbilityClarityTestSupport.Actor(); SkillRegistry.TryGetPowerByClass("Rites_HangingBolt", out var row);
            row.Description = string.Join(" ", Enumerable.Repeat("Entire paragraph remains readable.", 150)) + " FINAL_SENTINEL";
            StringAssert.Contains(row.Description, AbilityClarityTestSupport.Skill(actor, row.Class));
        }
    }
}

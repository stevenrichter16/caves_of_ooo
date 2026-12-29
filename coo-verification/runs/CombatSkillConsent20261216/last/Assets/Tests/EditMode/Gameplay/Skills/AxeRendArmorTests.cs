using System;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP8.3 — Axe_RendArmor tests. Pins the "applies 3 stacks of
    /// ShatterArmorEffect directly, no damage, no chance roll" mechanic.
    /// </summary>
    public class AxeRendArmorTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); SkillRegistry.ResetForTests(); Diag.ResetAll(); }

        private static Entity MakeBodied(string name = "c", int hp = 50)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            e.Statistics["Strength"] = new Stat { Owner = e, Name = "Strength", BaseValue = 16, Min = 1, Max = 50 };
            e.Statistics["Agility"] = new Stat { Owner = e, Name = "Agility", BaseValue = 16, Min = 1, Max = 50 };
            e.Statistics["Toughness"] = new Stat { Owner = e, Name = "Toughness", BaseValue = 16, Min = 1, Max = 50 };
            e.Statistics["Speed"] = new Stat { Owner = e, Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            e.Statistics["DV"] = new Stat { Owner = e, Name = "DV", BaseValue = 0, Min = -50, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new PhysicsPart { Solid = true });
            e.AddPart(new ArmorPart());
            e.AddPart(new InventoryPart { MaxWeight = 150 });
            e.AddPart(new StatusEffectsPart());
            e.AddPart(new ActivatedAbilitiesPart());
            e.AddPart(new SkillsPart());
            var body = new Body(); e.AddPart(body);
            body.SetBody(AnatomyFactory.CreateHumanoid());
            return e;
        }

        private static Entity MakeWeapon(string name, string attrs)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Item"] = "";
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new PhysicsPart { Takeable = true, Weight = 5 });
            e.AddPart(new MeleeWeaponPart { BaseDamage = "1d8", Attributes = attrs });
            e.AddPart(new EquippablePart { Slot = "Hand" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static void Equip(Entity actor, Entity w)
        {
            var hand = actor.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            actor.GetPart<InventoryPart>().EquipToBodyPart(w, hand);
        }

        private static (Entity atk, Entity def, Zone zone, Axe_RendArmor skill) Fixture(string attrs = "Cutting Axe")
        {
            var atk = MakeBodied("atk");
            Equip(atk, MakeWeapon("axe", attrs));
            var skill = new Axe_RendArmor();
            atk.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            var def = MakeBodied("def");
            return (atk, def, new Zone(), skill);
        }

        private sealed class Refusal : Part
        {
            public override string Name => "RendTrialRefusal";
            public bool Enabled = true;
            public int Attempts;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeApplyEffect") return true;
                Attempts++;
                return !Enabled;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeclinedRendKeepsTheTurnAndExistingStacksUntilAccepted(bool prior)
        {
            var f = new DirectedMeleeFixture(nameof(Axe_RendArmor));
            var cell = f.Zone.GetEntityCell(f.East);
            cell.IsVisible = true;
            if (prior) Assert.True(f.East.ApplyEffect(new ShatterArmorEffect(2), f.Actor, f.Zone));
            var veto = new Refusal();
            f.East.AddPart(veto);
            MessageLog.Clear();
            Assert.False(f.Cast(cell));
            Assert.AreEqual(1, veto.Attempts);
            Assert.Zero(f.Ability.CooldownRemaining);
            Assert.AreEqual(prior ? 1 : 0, f.East.GetEffect<ShatterArmorEffect>()?.StackCount ?? 0);
            Assert.AreEqual(prior ? 2 : 0, f.East.GetEffect<ShatterArmorEffect>()?.Duration ?? 0);
            StringAssert.Contains("You can still act", MessageLog.GetLast());
            veto.Enabled = false;
            Assert.True(f.Cast(cell));
            f.AssertAffected(f.East);
            Assert.AreEqual(prior ? 4 : 3, f.East.GetEffect<ShatterArmorEffect>().StackCount);
            Assert.AreEqual(prior ? 8 : 6, f.East.GetEffect<ShatterArmorEffect>().Duration);
            Assert.False(f.North.HasEffect<ShatterArmorEffect>());
        }

        [Test]
        public void RefusedSecondaryStatusStillCostsTheCompletedAttack()
        {
            var f = new DirectedMeleeFixture(nameof(Cudgel_Conk));
            var veto = new Refusal();
            f.East.AddPart(veto);
            Assert.True(f.Cast(f.Zone.GetEntityCell(f.East)));
            Assert.Positive(veto.Attempts);
            Assert.False(f.East.HasEffect<StunnedEffect>());
            Assert.AreEqual(f.Ability.MaxCooldown, f.Ability.CooldownRemaining);
        }

        [TestCase(0, "already at 0 AV")]
        [TestCase(2, "loses 2 AV")]
        [TestCase(9, "loses 6 AV")]
        public void ReportActualLossButKeepFullPotentialWhenArmorChanges(int armor, string report)
        {
            var (atk, def, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5);
            zone.AddEntity(def, 6, 5);
            zone.GetCell(6, 5).IsVisible = true;
            def.GetPart<ArmorPart>().AV = armor;
            Assert.True(skill.OnCommand(new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) }));
            StringAssert.Contains(report, MessageLog.GetLast());
            Assert.AreEqual(Math.Max(0, armor - 6), CombatSystem.GetAV(def));
            var effect = def.GetEffect<ShatterArmorEffect>();
            Assert.AreEqual("armor penalty", effect.DisplayName, "The floating label describes an applied condition even at zero protection.");
            StringAssert.Contains("up to 6 AV for 6 turns", EffectDescriber.Describe(effect));
            StringAssert.Contains("Now " + Math.Max(0, armor - 6) + " AV", EffectDescriber.Describe(effect));
            zone.GetCell(6, 5).IsVisible = false;
            StringAssert.DoesNotContain("Now ", EffectDescriber.Describe(effect));
            zone.GetCell(6, 5).IsVisible = true;
            def.GetPart<ArmorPart>().AV = 9;
            StringAssert.Contains("Now 3 AV", EffectDescriber.Describe(effect));
            Assert.AreEqual(3, CombatSystem.GetAV(def));
            Assert.True(def.ApplyEffect(new ShatterArmorEffect(1), atk, zone));
            StringAssert.Contains("loses 2 more AV", MessageLog.GetLast());
            StringAssert.Contains("up to 8 AV for 7 turns", EffectDescriber.Describe(effect));
            Assert.AreEqual(1, CombatSystem.GetAV(def));
            Assert.True(def.GetPart<StatusEffectsPart>().RemoveEffect(effect));
            Assert.AreEqual(9, CombatSystem.GetAV(def));
            StringAssert.DoesNotContain("Now ", EffectDescriber.Describe(effect));
            StringAssert.Contains("penalty ends", MessageLog.GetLast());
        }

        [Test]
        public void ProtectionIsLocalEvenWhenTwoPiecesAddUpToMore()
        {
            var def = MakeBodied("scout");
            def.SetTag("Player");
            foreach (var slot in new[] { "Head", "Body" })
            {
                var part = def.GetPart<Body>().GetParts().Find(p => p.Type == slot);
                Assert.NotNull(part);
                var piece = new Entity { ID = slot, BlueprintName = slot };
                piece.AddPart(new ArmorPart { AV = 2 });
                piece.AddPart(new EquippablePart { Slot = slot });
                piece.AddPart(new PhysicsPart { Takeable = true });
                def.GetPart<InventoryPart>().EquipToBodyPart(piece, part);
            }
            Assert.AreEqual(4, CombatSystem.GetAV(def));
            def.GetPart<ArmorPart>().AV = 5;
            Assert.True(def.ApplyEffect(new ShatterArmorEffect(1) { StackCount = 3 }, null, null));
            StringAssert.Contains("up to 6 AV", MessageLog.GetLast());
            StringAssert.Contains("Now 0-1 AV", EffectDescriber.Describe(def.GetEffect<ShatterArmorEffect>()));
            def.GetPart<ArmorPart>().AV = 0;
            Assert.True(def.ApplyEffect(new ShatterArmorEffect(2), null, null));
            StringAssert.Contains("already at 0 AV", MessageLog.GetLast());
            StringAssert.Contains("3 turns", MessageLog.GetLast());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ArmorChangesRespectVisibilityOnEveryMessage(bool visible)
        {
            var (_, def, zone, _) = Fixture();
            zone.AddEntity(def, 4, 5);
            zone.GetCell(4, 5).IsVisible = visible;
            Assert.True(def.ApplyEffect(new ShatterArmorEffect(1), null, zone));
            Assert.True(def.ApplyEffect(new ShatterArmorEffect(2), null, zone));
            Assert.True(def.GetPart<StatusEffectsPart>().RemoveEffect<ShatterArmorEffect>());
            Assert.AreEqual(visible ? 3 : 0, MessageLog.Count);
        }

        [Test]
        public void RendTermsDistinguishTheCapFromGuaranteedDamage()
        {
            Assert.True(SkillRegistry.TryGetPowerByClass(nameof(Axe_RendArmor), out var skill));
            StringAssert.Contains("up to 6 AV for 6 turns", skill.Description);
            StringAssert.Contains("no damage", skill.Description);
            StringAssert.Contains("30", skill.Description);
        }

        [Test]
        public void RendArmor_Spec_ReturnsExpectedShape()
        {
            var spec = new Axe_RendArmor().DeclareActivatedAbility(null);
            Assert.AreEqual("CommandRendArmor", spec.Command);
            Assert.AreEqual(Axe_RendArmor.COOLDOWN, spec.Cooldown);
            Assert.AreEqual(AbilityTargetingMode.AdjacentCell, spec.TargetingMode);
        }

        [Test]
        public void RendArmor_AppliesShatterArmorEffect()
        {
            var (atk, def, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            Assert.IsTrue(def.GetPart<StatusEffectsPart>().HasEffect<ShatterArmorEffect>());
        }

        [Test]
        public void RendArmor_AppliesExpectedStackCount()
        {
            var (atk, def, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            var sa = def.GetPart<StatusEffectsPart>().GetEffect<ShatterArmorEffect>();
            Assert.IsNotNull(sa);
            Assert.AreEqual(Axe_RendArmor.REND_STACKS, sa.StackCount,
                "RendArmor must apply REND_STACKS (3) at once for a 3 × AV_REDUCTION drop.");
        }

        [Test]
        public void RendArmor_DealsNoDamage()
        {
            var (atk, def, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            int hpBefore = def.GetStatValue("Hitpoints");
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            Assert.AreEqual(hpBefore, def.GetStatValue("Hitpoints"),
                "RendArmor is armor-shred, not damage. HP must not change.");
        }

        [Test]
        public void RendArmor_NoAxeWeapon_RefusesAndEmitsDiag()
        {
            var (atk, def, zone, skill) = Fixture(attrs: "Bludgeoning Cudgel");
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            Assert.IsFalse(def.GetPart<StatusEffectsPart>().HasEffect<ShatterArmorEffect>());
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_weapon", recs[0].PayloadJson);
        }

        [Test]
        public void RendArmor_NoTarget_RefusesAndEmitsDiag()
        {
            var (atk, _, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); // no defender
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_target", recs[0].PayloadJson);
        }

        [Test]
        public void RendArmor_NullRng_NoCrash()
        {
            var (atk, def, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            Assert.DoesNotThrow(() =>
                skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = null }));
        }
    }
}

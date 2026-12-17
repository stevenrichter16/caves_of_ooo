using System;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP4.0 — Per-active-ability behavior tests + recursion-guard pins.
    /// Complements <see cref="SkillActivatedAbilityTests"/> (which pins
    /// the dispatcher contract via stub skills) with end-to-end
    /// behavior tests on the actual shipped active-ability skills:
    /// <see cref="Cudgel_Conk"/> and <see cref="Axe_Berserk"/>.
    ///
    /// <para>Also pins the recursion-guard invariants on
    /// <see cref="Cudgel_Backswing"/> and <see cref="ShortBlades_Rejoinder"/>
    /// — the WSP3.4 commit body claims a Backswing-triggered swing that
    /// itself misses won't re-trigger Backswing; this test fixture proves
    /// it.</para>
    /// </summary>
    public class SkillActiveAbilityBehaviorTests
    {
        [SetUp]
        public void Setup()
        {
            MessageLog.Clear();
            SkillRegistry.ResetForTests();
        }

        // ── Fixture helpers (mirror SkillSystemTier2Tests') ──────────────

        private static Entity MakeBodiedCreature(string name = "creature",
            int strength = 16, int agility = 16, int hp = 50)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat
                { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            e.Statistics["Strength"] = new Stat
                { Owner = e, Name = "Strength", BaseValue = strength, Min = 1, Max = 50 };
            e.Statistics["Agility"] = new Stat
                { Owner = e, Name = "Agility", BaseValue = agility, Min = 1, Max = 50 };
            e.Statistics["Toughness"] = new Stat
                { Owner = e, Name = "Toughness", BaseValue = 16, Min = 1, Max = 50 };
            e.Statistics["Speed"] = new Stat
                { Owner = e, Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            e.Statistics["DV"] = new Stat
                { Owner = e, Name = "DV", BaseValue = 0, Min = -50, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new PhysicsPart { Solid = true });
            e.AddPart(new ArmorPart());
            e.AddPart(new InventoryPart { MaxWeight = 150 });
            e.AddPart(new StatusEffectsPart());
            e.AddPart(new ActivatedAbilitiesPart());
            e.AddPart(new SkillsPart());
            var body = new Body();
            e.AddPart(body);
            body.SetBody(AnatomyFactory.CreateHumanoid());
            return e;
        }

        private static Entity MakeWeaponEntity(string name, string dice,
            string attributes, int penBonus = 0)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Item"] = "";
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new PhysicsPart { Takeable = true, Weight = 5 });
            e.AddPart(new MeleeWeaponPart
            {
                BaseDamage = dice, PenBonus = penBonus,
                Attributes = attributes,
            });
            e.AddPart(new EquippablePart { Slot = "Hand" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static void EquipInPrimary(Entity actor, Entity weaponEntity)
        {
            var hand = actor.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            actor.GetPart<InventoryPart>().EquipToBodyPart(weaponEntity, hand);
        }

        // ════════════════════════════════════════════════════════════════
        // Cudgel_Conk
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void Conk_WithCudgelEquippedAndAdjacentTarget_AppliesStunned()
        {
            // Acceptance: actor with Cudgel_Conk owned + Mace equipped +
            // adjacent Creature → OnCommand should apply Stunned to that
            // target (forced, regardless of swing outcome — that's the
            // targeted-strike effect).
            var actor = MakeBodiedCreature("attacker");
            EquipInPrimary(actor, MakeWeaponEntity("mace", "1d8+1", "Bludgeoning Cudgel", penBonus: 3));
            var conk = new Cudgel_Conk();
            actor.GetPart<SkillsPart>().AddSkill(conk, source: "test");

            var defender = MakeBodiedCreature("defender", agility: 16);
            var zone = new Zone();
            zone.AddEntity(actor, 5, 5);
            zone.AddEntity(defender, 6, 5);

            var ctx = new SkillEventContext
            {
                Attacker = actor, Defender = actor,
                Zone = zone, Rng = new Random(0),
            };
            conk.OnCommand(ctx);

            Assert.IsTrue(defender.GetPart<StatusEffectsPart>().HasEffect<StunnedEffect>(),
                "Conk should apply StunnedEffect to the first adjacent Creature.");
        }

        [Test]
        public void Conk_WithoutCudgelWeapon_FailsWithMessage()
        {
            // Guard: actor without a Cudgel weapon equipped → Conk
            // should fail with a "needs cudgel" message and NOT apply
            // Stunned to anyone.
            var actor = MakeBodiedCreature("attacker");
            // Equip a LongSword (Cutting LongBlades — NOT Cudgel).
            EquipInPrimary(actor, MakeWeaponEntity("sword", "1d8", "Cutting LongBlades"));
            var conk = new Cudgel_Conk();
            actor.GetPart<SkillsPart>().AddSkill(conk, source: "test");

            var defender = MakeBodiedCreature("defender");
            var zone = new Zone();
            zone.AddEntity(actor, 5, 5);
            zone.AddEntity(defender, 6, 5);

            conk.OnCommand(new SkillEventContext
            {
                Attacker = actor, Defender = actor,
                Zone = zone, Rng = new Random(0),
            });

            Assert.IsFalse(defender.GetPart<StatusEffectsPart>().HasEffect<StunnedEffect>(),
                "Without a Cudgel weapon, Conk must not apply Stunned.");
            // Sanity: a fail-message went to the log.
            bool foundFailMessage = false;
            foreach (var msg in MessageLog.GetRecent(5))
                if (msg.Contains("cudgel")) foundFailMessage = true;
            Assert.IsTrue(foundFailMessage,
                "Expected a 'needs cudgel-class weapon' message in the log.");
        }

        [Test]
        public void Conk_WithNoAdjacentTarget_NoOps_NoStun()
        {
            // Guard: actor has Cudgel + Conk but no adjacent target →
            // OnCommand should log "swings at nothing" and not crash.
            var actor = MakeBodiedCreature("attacker");
            EquipInPrimary(actor, MakeWeaponEntity("mace", "1d8+1", "Bludgeoning Cudgel"));
            var conk = new Cudgel_Conk();
            actor.GetPart<SkillsPart>().AddSkill(conk, source: "test");

            var zone = new Zone();
            zone.AddEntity(actor, 5, 5);
            // No defender placed.

            Assert.DoesNotThrow(() =>
                conk.OnCommand(new SkillEventContext
                {
                    Attacker = actor, Defender = actor,
                    Zone = zone, Rng = new Random(0),
                }));
        }

        // ════════════════════════════════════════════════════════════════
        // Axe_Berserk
        // ════════════════════════════════════════════════════════════════

        private sealed class RefuseStatus : Part
        {
            public override string Name => "RefuseTrialStatus";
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
        public void HearthwarmUpdatesItsAnchorAndOnlyAnnouncesAVisibleCaster(bool seen)
        {
            var actor = MakeBodiedCreature("scout");
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 2, 3));
            zone.GetCell(2, 3).IsVisible = seen;
            Assert.True(actor.ApplyEffect(new HearthAuraEffect(1, 3), actor, zone));
            Assert.True(actor.ApplyEffect(new HearthAuraEffect(3, 3), actor, zone));
            Assert.AreEqual(3, actor.GetEffect<HearthAuraEffect>().TargetX);
            Assert.AreEqual(seen ? 1 : 0, MessageLog.GetRecent(10).Count);
        }

        [TestCase("Berserk", "CommandAxeBerserk")]
        [TestCase("Hibernate", "CommandHibernate")]
        [TestCase("Hearthwarm", "CommandHearthwarm")]
        public void ADeclinedPrimaryEffectKeepsTheActionAndAllowsAnImmediateRetry(string name, string command)
        {
            var actor = MakeBodiedCreature("you");
            actor.SetTag("Player");
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 7, 7));
            var receiver = MakeBodiedCreature("neighbor");
            receiver.AddPart(new ThermalPart());
            Assert.True(zone.AddEntity(receiver, 8, 7));
            EquipInPrimary(actor, MakeWeaponEntity("hatchet", "1d6", "Cutting Axe"));
            BaseSkillPart skill = name switch
            {
                "Berserk" => new Axe_Berserk(),
                "Hibernate" => new Cryomancy_Hibernate(),
                _ => new Pyromancy_Hearthwarm()
            };
            var skills = actor.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(skill, source: "test"));
            var ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            var veto = new RefuseStatus();
            actor.AddPart(veto);
            bool Cast(out bool blocks) => skills.TryRouteSkillCommand(command, zone, new Random(32),
                1, 0, zone.GetCell(7, 7), zone.GetCell(8, 7), 1, out blocks);
            MessageLog.Clear();
            Assert.False(Cast(out var blocked));
            Assert.False(blocked);
            Assert.AreEqual(1, veto.Attempts);
            Assert.AreEqual(0, ability.CooldownRemaining);
            Assert.IsEmpty(actor.GetPart<StatusEffectsPart>().GetAllEffects());
            Assert.AreEqual(16, actor.GetStatValue("Strength"));
            Assert.AreEqual(0, actor.GetStatValue("DV"));
            Assert.AreEqual(1, MessageLog.GetRecent(10).Count);
            StringAssert.Contains(name, MessageLog.GetLast());
            veto.Enabled = false;
            Assert.True(Cast(out _));
            Assert.AreEqual(2, veto.Attempts);
            Assert.AreEqual(ability.MaxCooldown, ability.CooldownRemaining);
            Assert.Greater(ability.CooldownRemaining, 0);
            Assert.AreEqual(1, actor.GetPart<StatusEffectsPart>().GetAllEffects().Count);
            Assert.False(Cast(out _));
            Assert.AreEqual(2, veto.Attempts);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MissingRequirementOnlyAddressesAnObserver(bool player)
        {
            var actor = MakeBodiedCreature(player ? "you" : "scout");
            if (player) actor.SetTag("Player");
            var skills = actor.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(new Axe_Berserk(), source: "test"));
            MessageLog.Clear();
            Assert.False(skills.TryRouteSkillCommand("CommandAxeBerserk"));
            if (player) Assert.AreEqual("Equip an axe to use Berserk.", MessageLog.GetLast());
            else Assert.IsEmpty(MessageLog.GetRecent(10));
        }

        [Test]
        public void Berserk_WithAxeEquipped_AppliesBerserkEffectToSelf()
        {
            var actor = MakeBodiedCreature("attacker");
            EquipInPrimary(actor, MakeWeaponEntity("battleaxe", "2d6", "Cutting Axe", penBonus: 3));
            var berserk = new Axe_Berserk();
            actor.GetPart<SkillsPart>().AddSkill(berserk, source: "test");

            int strBefore = actor.GetStatValue("Strength");
            berserk.OnCommand(new SkillEventContext
            {
                Attacker = actor, Defender = actor,
                Zone = null, Rng = new Random(0),
            });

            Assert.IsTrue(actor.GetPart<StatusEffectsPart>().HasEffect<BerserkEffect>(),
                "Berserk should apply BerserkEffect to self.");
            Assert.AreEqual(strBefore + BerserkEffect.STR_BONUS, actor.GetStatValue("Strength"),
                "Berserk's Strength bonus should be observable via the stat path.");
        }

        [Test]
        public void Berserk_WithoutAxe_FailsWithMessage_NoEffect()
        {
            var actor = MakeBodiedCreature("attacker");
            actor.SetTag("Player");
            // No Axe equipped — equip a Mace instead (Cudgel attribute).
            EquipInPrimary(actor, MakeWeaponEntity("mace", "1d8+1", "Bludgeoning Cudgel"));
            var berserk = new Axe_Berserk();
            actor.GetPart<SkillsPart>().AddSkill(berserk, source: "test");

            berserk.OnCommand(new SkillEventContext
            {
                Attacker = actor, Defender = actor,
                Zone = null, Rng = new Random(0),
            });

            Assert.IsFalse(actor.GetPart<StatusEffectsPart>().HasEffect<BerserkEffect>(),
                "Without an Axe equipped, Berserk must not apply BerserkEffect.");
            bool foundFailMessage = false;
            foreach (var msg in MessageLog.GetRecent(5))
                if (msg.Contains("axe")) foundFailMessage = true;
            Assert.IsTrue(foundFailMessage,
                "Expected the equipment requirement in the log.");
        }

        // ════════════════════════════════════════════════════════════════
        // Backswing recursion guard
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void Backswing_OfABackswing_DoesNotInfiniteRecurse()
        {
            // Acceptance gate (WSP3.4 commit body claim):
            // a Backswing-triggered re-attack that itself misses must
            // NOT trigger another Backswing — the instance-level
            // _recurring guard short-circuits the second call.
            //
            // Test shape: very high DV defender so every swing misses.
            // If the guard breaks, we get 2+ "(Backswing)" markers per
            // PerformSingleAttack call (or worse, infinite recursion).
            // Asserting "≤ 1 Backswing per outer call" is the invariant.
            var attacker = MakeBodiedCreature("attacker", strength: 16, agility: 5);
            EquipInPrimary(attacker, MakeWeaponEntity("mace", "1d8+1", "Bludgeoning Cudgel"));
            attacker.GetPart<SkillsPart>().AddSkill(new Cudgel_Backswing(), source: "test");

            var defender = MakeBodiedCreature("defender", agility: 16);
            defender.GetPart<ArmorPart>().DV = 30;  // crank DV for guaranteed misses

            var zone = new Zone();
            zone.AddEntity(attacker, 5, 5);
            zone.AddEntity(defender, 6, 5);

            int maxBackswingsInOneCall = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                MessageLog.Clear();
                CombatSystem.PerformSingleAttack(
                    attacker, defender,
                    attacker.GetPart<Body>().GetParts().Find(p => p.Type == "Hand")
                        .Equipped.GetPart<MeleeWeaponPart>(),
                    isPrimary: true,
                    zone, new Random(seed),
                    attackSourceDesc: null);
                int count = 0;
                foreach (var msg in MessageLog.GetRecent(20))
                    if (msg.Contains("(Backswing)")) count++;
                if (count > maxBackswingsInOneCall) maxBackswingsInOneCall = count;
            }
            Assert.LessOrEqual(maxBackswingsInOneCall, 1,
                "Backswing recursion guard broken: a Backswing-of-a-Backswing fired. " +
                $"Max '(Backswing)' markers in one PerformSingleAttack call: {maxBackswingsInOneCall}. " +
                $"Expected ≤ 1.");
        }

        // ════════════════════════════════════════════════════════════════
        // Rejoinder recursion guard
        // ════════════════════════════════════════════════════════════════

        [TestCase(true, true, 2)]
        [TestCase(true, false, 1)]
        [TestCase(false, true, 0)]
        [TestCase(false, false, 0)]
        public void Rejoinder_OfARejoinder_IsBoundedPerActor_AndResetsForNextAttack(
            bool playerHasRejoinder, bool npcHasRejoinder, int expectedCounters)
        {
            // The guard belongs to each skill instance: the opposing actor
            // may counter the first counter, but neither actor may counter
            // again inside that chain. Forced misses and successful proc rolls
            // exercise the maximum chain rather than hoping seeds reach it.
            var player = MakeBodiedCreature("player", agility: 16);
            EquipInPrimary(player, MakeWeaponEntity("dagger", "1d4", "Piercing"));
            var playerSkill = new ShortBlades_Rejoinder();
            Assert.IsTrue(player.GetPart<SkillsPart>().AddSkill(playerSkill, source: "test"));
            if (!playerHasRejoinder) Assert.IsTrue(player.GetPart<SkillsPart>().RemoveSkill(playerSkill));
            player.GetPart<ArmorPart>().DV = 30;

            var npc = MakeBodiedCreature("npc", agility: 16);
            EquipInPrimary(npc, MakeWeaponEntity("npc_dagger", "1d4", "Piercing"));
            var npcSkill = new ShortBlades_Rejoinder();
            Assert.IsTrue(npc.GetPart<SkillsPart>().AddSkill(npcSkill, source: "test"));
            if (!npcHasRejoinder) Assert.IsTrue(npc.GetPart<SkillsPart>().RemoveSkill(npcSkill));
            npc.GetPart<ArmorPart>().DV = 30;

            var zone = new Zone();
            zone.AddEntity(player, 5, 5);
            zone.AddEntity(npc, 6, 5);

            for (int attack = 0; attack < 2; attack++)
            {
                MessageLog.Clear();
                CombatSystem.PerformSingleAttack(
                    attacker: npc, defender: player,
                    weapon: npc.GetPart<Body>().GetParts().Find(p => p.Type == "Hand")
                        .Equipped.GetPart<MeleeWeaponPart>(),
                    isPrimary: true, zone: zone, rng: new RejoinderMissAndProcRng());
                int playerCounters = 0, npcCounters = 0;
                foreach (var message in MessageLog.GetRecent(20))
                {
                    if (message.StartsWith("player (Rejoinder)")) playerCounters++;
                    if (message.StartsWith("npc (Rejoinder)")) npcCounters++;
                }
                Assert.AreEqual(playerHasRejoinder ? 1 : 0, playerCounters,
                    "the initial defender gets at most one counter in this chain");
                Assert.AreEqual(playerHasRejoinder && npcHasRejoinder ? 1 : 0, npcCounters,
                    "the original attacker can counter that counter once through its own skill");
                Assert.AreEqual(expectedCounters, playerCounters + npcCounters,
                    "the per-instance guards must release for the next independent attack");
            }
        }

        private sealed class RejoinderMissAndProcRng : Random
        {
            public override int Next(int minValue, int maxValue) => minValue; // d20 = 1: miss
            public override int Next(int maxValue) => 0; // Rejoinder chance succeeds
        }

    }
}

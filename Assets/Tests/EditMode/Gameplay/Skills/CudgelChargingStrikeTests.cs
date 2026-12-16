using System;
using System.Linq;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP8.3 — Cudgel_ChargingStrike tests. Pins the "move N cells
    /// then strike with bonus damage" mechanic.
    /// </summary>
    public class CudgelChargingStrikeTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); SkillRegistry.ResetForTests(); Diag.ResetAll(); }

        private static Entity MakeBodied(string name = "c", int hp = 50)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            e.Statistics["Strength"] = new Stat { Owner = e, Name = "Strength", BaseValue = 18, Min = 1, Max = 50 };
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

        private static Entity MakeWeapon(string attrs = "Bludgeoning Cudgel")
        {
            var e = new Entity { ID = "mace", BlueprintName = "mace" };
            e.Tags["Item"] = "";
            e.AddPart(new RenderPart { DisplayName = "mace" });
            e.AddPart(new PhysicsPart { Takeable = true, Weight = 5 });
            e.AddPart(new MeleeWeaponPart { BaseDamage = "1d8+1", Attributes = attrs });
            e.AddPart(new EquippablePart { Slot = "Hand" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static (Entity atk, Zone zone, Cudgel_ChargingStrike skill) Fixture(string attrs = "Bludgeoning Cudgel")
        {
            var atk = MakeBodied("atk");
            var hand = atk.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            atk.GetPart<InventoryPart>().EquipToBodyPart(MakeWeapon(attrs), hand);
            var skill = new Cudgel_ChargingStrike();
            atk.GetPart<SkillsPart>().AddSkill(skill, source: "test");
            return (atk, new Zone(), skill);
        }

        private static Entity MakeWall()
        {
            var w = new Entity { ID = "wall", BlueprintName = "wall" };
            w.Tags["Solid"] = ""; w.Tags["Wall"] = "";
            w.AddPart(new RenderPart { DisplayName = "wall" });
            return w;
        }

        sealed class Entry : Part
        {
            public Action React;
            public override string Name=>"ChargeEntry";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID=="AfterMove") React();
                return true;
            }
        }

        // Count actual rolls, so a missed strike cannot masquerade as an interruption.
        sealed class RollProbe : Random
        {
            public int Rolls;
            public RollProbe() : base(42) { }
            public override int Next(int minValue,int maxValue) { Rolls++;return base.Next(minValue,maxValue); }
            public override int Next(int maxValue) { Rolls++;return base.Next(maxValue); }
        }

        [TestCase("cold")] [TestCase("stun")] [TestCase("sleep")] [TestCase("paralysis")]
        [TestCase("hibernate")] [TestCase("lacquer")] [TestCase("slip")] [TestCase("root")]
        [TestCase("already")] [TestCase("clear")] [TestCase("rooted adjacent")] [TestCase("last step")]
        public void ChargeLanding_OnlyFinishIfTheActorCanStillAct(string kind)
        {
            using var liquids=kind=="lacquer"?new ShippedLiquidScope():null;
            var (actor,zone,skill)=Fixture();
            actor.Tags["Player"]="";
            var victim=MakeBodied("goal",100);
            bool adjacent=kind=="already" || kind=="rooted adjacent";
            zone.AddEntity(actor,5,5);
            zone.AddEntity(victim,adjacent?6:kind=="last step"?8:7,5);
            var contact=zone.GetEntityCell(victim);
            contact.Explored=contact.IsVisible=true;
            if (kind=="already") actor.ApplyEffect(new FrozenEffect(),actor,zone);
            if (kind=="rooted adjacent") actor.ApplyEffect(new RootedEffect(),actor,zone);
            actor.AddPart(new Entry { React=()=>{
                if (kind=="last step" && zone.GetEntityPosition(actor).x==6) return;
                Effect effect=null;
                switch(kind)
                {
                    case "cold": case "last step": effect=new FrozenEffect();break;
                    case "stun": effect=new StunnedEffect();break;
                    case "sleep": effect=new AsleepByGasEffect();break;
                    case "paralysis": effect=new ParalyzedEffect();break;
                    case "hibernate": effect=new HibernatingEffect();break;
                    case "lacquer": effect=new LiquidCoveredEffect("held-breath-lacquer",30);break;
                    case "root": effect=new RootedEffect();break;
                    case "slip": zone.MoveEntity(actor,6,6);break;
                }
                if (effect!=null) actor.ApplyEffect(effect,actor,zone);
            }});
            bool hits=kind=="root" || kind=="rooted adjacent" || kind=="clear";
            var rng=new RollProbe();
            var previous=EntityVisualHooks.AttackCallback;
            int cues=0;
            try
            {
                EntityVisualHooks.AttackCallback=(a,b,z)=>{if (a==actor && b==victim) cues++;};
                bool paid=actor.GetPart<SkillsPart>().TryRouteSkillCommand("CommandChargingStrike",zone,rng,1,0);
                Assert.AreEqual(kind!="already",paid);
                Assert.AreEqual(paid?30:0,actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Find(x=>x.Command=="CommandChargingStrike").CooldownRemaining);
                Assert.AreEqual(adjacent?(5,5):kind=="last step"?(7,5):kind=="slip"?(6,6):(6,5),zone.GetEntityPosition(actor));
                if(!hits && kind!="slip") Assert.True(actor.GetPart<StatusEffectsPart>().IsActionBlocked());
                Assert.AreEqual(hits,rng.Rolls>0,"Check even a missed attack.");
                Assert.AreEqual(hits,victim.GetStatValue("Hitpoints")<100);
                Assert.AreEqual(hits?1:0,cues);
                if (!hits && paid) StringAssert.Contains("charge stops",MessageLog.GetLast());
            }
            finally { EntityVisualHooks.AttackCallback=previous; }
        }

        [Test]
        public void ChargeLanding_AllShippedCudgelCarriersStopAfterFreezing()
        {
            using var scope=new HaulingContentScope();
            int count=0;
            foreach (var bp in scope.Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Parts.ContainsKey("MeleeWeapon")) continue;
                var item=scope.Factory.CreateEntity(bp.Name);
                var part=item?.GetPart<MeleeWeaponPart>();
                if (part?.Attributes?.Contains("Cudgel") != true) continue;
                count++;
                var actor=MakeBodied("runner");
                var target=MakeBodied("target",100);
                var zone=new Zone();
                zone.AddEntity(actor,5,5);zone.AddEntity(target,7,5);
                actor.GetPart<InventoryPart>().EquipToBodyPart(item,actor.GetPart<Body>().GetParts().Find(p=>p.Type=="Hand"));
                actor.AddPart(new Entry { React=()=>actor.ApplyEffect(new FrozenEffect(),actor,zone) });
                var rng=new RollProbe();
                Assert.True(new Cudgel_ChargingStrike().OnCommand(new SkillEventContext {
                    Attacker=actor,Zone=zone,DirectionX=1,Rng=rng
                }),bp.Name);
                Assert.True(actor.HasEffect<FrozenEffect>(),bp.Name);
                Assert.AreEqual((6,5),zone.GetEntityPosition(actor),bp.Name);
                Assert.AreEqual(100,target.GetStatValue("Hitpoints"),bp.Name);
                Assert.Zero(rng.Rolls,bp.Name);
            }
            Assert.GreaterOrEqual(count,8);
            TestContext.WriteLine("Eligible equipment checked: "+count);
        }

        [Test]
        public void ChargeLanding_RootKeepsItsRemedyAndCostsNothingAtRange()
        {
            var (actor,zone,skill)=Fixture();
            actor.Tags["Player"]="";
            zone.AddEntity(actor,5,5);
            zone.AddEntity(MakeBodied("far target"),7,5);
            actor.ApplyEffect(new RootedEffect(),actor,zone);
            MessageLog.Clear();
            Assert.False(actor.GetPart<SkillsPart>().TryRouteSkillCommand("CommandChargingStrike",zone,new Random(42),1,0));
            Assert.AreEqual((5,5),zone.GetEntityPosition(actor));
            Assert.Zero(actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Find(x=>x.Command=="CommandChargingStrike").CooldownRemaining);
            StringAssert.Contains("Rooted",MessageLog.GetLast());
            StringAssert.Contains("free",MessageLog.GetLast());
        }

        sealed class StopMomentum : Part
        {
            public int Attempts;
            public override string Name=>"StopMomentum";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID=="BeforeTakeDamage" && ++Attempts==2) return false;
                return true;
            }
        }

        [Test]
        public void ChargeLanding_DoNotClaimVetoedMomentumDamage()
        {
            var (actor,zone,skill)=Fixture();
            actor.Tags["Player"]="";
            var victim=MakeBodied("target",100);
            var block=new StopMomentum();victim.AddPart(block);
            zone.AddEntity(actor,5,5);zone.AddEntity(victim,6,5);
            Assert.True(actor.GetPart<SkillsPart>().TryRouteSkillCommand("CommandChargingStrike",zone,new Random(42),1,0));
            Assert.AreEqual(2,block.Attempts);
            Assert.Less(victim.GetStatValue("Hitpoints"),100);
            StringAssert.DoesNotContain("charge adds",string.Join(" ",MessageLog.GetMessages()));
        }

        [Test]
        public void ChargingStrike_Spec_ReturnsExpectedShape()
        {
            var spec = new Cudgel_ChargingStrike().DeclareActivatedAbility(null);
            Assert.AreEqual("CommandChargingStrike", spec.Command);
            Assert.AreEqual(AbilityTargetingMode.DirectionLine, spec.TargetingMode);
            Assert.AreEqual(Cudgel_ChargingStrike.CHARGE_DISTANCE, spec.Range);
        }

        [Test]
        public void ChargingStrike_TargetAtMaxRange_MovesAndStrikes()
        {
            var (atk, zone, skill) = Fixture();
            var def = MakeBodied("def", hp: 100);
            zone.AddEntity(atk, 5, 5);
            zone.AddEntity(def, 8, 5); // 3 cells East = max charge distance
            int hpBefore = def.GetStatValue("Hitpoints");

            skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 1, DirectionY = 0,
            });

            // Actor moved up to one cell short of target.
            var atkPos = zone.GetEntityPosition(atk);
            Assert.AreEqual(7, atkPos.x, "Actor must stop one cell short of target.");
            Assert.Less(def.GetStatValue("Hitpoints"), hpBefore, "Defender must take damage from the strike.");
        }

        [Test]
        public void ChargingStrike_NoTargetInLine_ActorMovesNoStrike()
        {
            var (atk, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5);
            // No defender in path.

            Assert.IsTrue(skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 1, DirectionY = 0,
            }), "Committed empty-lane movement is a successful paid ability.");

            var atkPos = zone.GetEntityPosition(atk);
            Assert.AreEqual(8, atkPos.x, "With no target, actor walks the full charge distance.");
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            Assert.AreEqual(0, recs.Count, "A successful movement must not claim a free rejection.");
        }

        [Test]
        public void ChargingStrike_WallBlocksPath_ActorStopsBeforeWall()
        {
            var (atk, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5);
            zone.AddEntity(MakeWall(), 7, 5); // wall at distance 2

            skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 1, DirectionY = 0,
            });

            var atkPos = zone.GetEntityPosition(atk);
            Assert.AreEqual(6, atkPos.x, "Actor must stop one cell before the wall.");
        }

        [Test]
        public void ChargingStrike_NoCudgel_RefusesAndEmitsDiag()
        {
            var (atk, zone, skill) = Fixture(attrs: "Cutting LongBlades");
            var def = MakeBodied("def");
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 8, 5);
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 1, DirectionY = 0,
            });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_weapon", recs[0].PayloadJson);
        }

        [Test]
        public void ChargingStrike_NoDirection_EmitsDiag()
        {
            var (atk, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5);
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 0, DirectionY = 0,
            });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_direction", recs[0].PayloadJson);
        }

        [Test]
        public void ChargingStrike_NullRng_NoCrash()
        {
            var (atk, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5);
            Assert.DoesNotThrow(() =>
                skill.OnCommand(new SkillEventContext
                {
                    Attacker = atk, Defender = atk, Zone = zone, Rng = null,
                    DirectionX = 1, DirectionY = 0,
                }));
        }

        // ════════════════════════════════════════════════════════════════
        // Docs/COMBAT-SYSTEM-AUDIT-2026-07.md -- ChargingStrike's bonus
        // (+50% momentum) damage must route through the on-hit dispatch
        // chain (SkillCombatHelpers.DealGuaranteedHitDamage), not the raw
        // ApplyDamage(int) overload that skips it entirely. Mirrors the
        // SM8/B2 fix already applied to Cudgel_Slam / Cudgel_GroundPound.
        // ════════════════════════════════════════════════════════════════

        [Test]
        public void ChargingStrike_BonusDamage_DispatchesItemEnhancementTwice()
        {
            // The BASE swing already dispatches IItemEnhancement.OnAttackerHit
            // once via CombatSystem.PerformSingleAttack -- a boolean "did it
            // fire" probe can't distinguish "base swing only" from "base
            // swing + bonus damage also dispatched." This test counts
            // dispatches instead: 1 = bug (bonus momentum damage bypassed
            // the on-hit chain via the raw ApplyDamage(int) overload), 2 =
            // fixed (bonus damage got its own proc roll, same as the base
            // swing gets).
            var atk = MakeBodied("atk");
            var hand = atk.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            var weaponEntity = new Entity { ID = "mace", BlueprintName = "mace" };
            weaponEntity.Tags["Item"] = "";
            weaponEntity.AddPart(new RenderPart { DisplayName = "mace" });
            weaponEntity.AddPart(new PhysicsPart { Takeable = true, Weight = 5 });
            weaponEntity.AddPart(new MeleeWeaponPart
            {
                // Large guaranteed-hit, guaranteed-heavy-damage weapon so
                // both the base swing AND the +50% bonus clear the bonus
                // >= 1 gate deterministically (mirrors the "killing blow"
                // fixture in CombatSystemSpecTests.cs).
                BaseDamage = "100d6", PenBonus = 50, HitBonus = 50,
                Attributes = "Bludgeoning Cudgel",
            });
            weaponEntity.AddPart(new EquippablePart { Slot = "Hand" });
            weaponEntity.AddPart(new StatusEffectsPart());
            var probe = new CountingEnhancementProbe();
            weaponEntity.AddPart(probe);
            atk.GetPart<InventoryPart>().EquipToBodyPart(weaponEntity, hand);
            var skill = new Cudgel_ChargingStrike();
            atk.GetPart<SkillsPart>().AddSkill(skill, source: "test");

            var def = MakeBodied("def", hp: 10000); // survives base + bonus comfortably
            var zone = new Zone();
            zone.AddEntity(atk, 5, 5);
            zone.AddEntity(def, 8, 5); // 3 cells East = max charge distance

            skill.OnCommand(new SkillEventContext
            {
                Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(42),
                DirectionX = 1, DirectionY = 0,
            });

            Assert.AreEqual(2, probe.FireCount,
                "ChargingStrike must dispatch IItemEnhancement.OnAttackerHit TWICE -- once "
                + "for the base swing (PerformSingleAttack) and once for the +50% momentum "
                + "bonus damage. The bonus is a second hit-sized chunk of damage and deserves "
                + "its own on-hit proc roll (e.g. a Serrated weapon's bleed chance, a "
                + "Lifesteal mace's heal) -- not just a silent, un-procced HP subtraction.");
        }
    }

    /// <summary>
    /// Counting variant of CombatSystemSpecTests' AlwaysFiresEnhancementProbe
    /// -- a boolean "Fired" flag can't distinguish one dispatch from two,
    /// which is exactly the distinction the ChargingStrike bonus-damage
    /// dispatch bug needs a test to make.
    /// </summary>
    public class CountingEnhancementProbe : IItemEnhancement
    {
        public int FireCount;

        public override void OnAttackerHit(
            Entity defender, Entity attacker, Damage damage,
            int actualDamage, Zone zone, System.Random rng)
        {
            FireCount++;
        }
    }
}

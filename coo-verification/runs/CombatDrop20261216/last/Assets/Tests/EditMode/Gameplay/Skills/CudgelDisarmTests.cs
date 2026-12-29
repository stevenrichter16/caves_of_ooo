using System.Linq;
using CavesOfOoo.Data;
using System;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WSP8.3 — Cudgel_Disarm tests. Pins the "unequip target's
    /// melee weapon, drop it on their cell" mechanic.
    /// </summary>
    public class CudgelDisarmTests
    {
        [SetUp] public void Setup() { MessageLog.Clear(); SkillRegistry.ResetForTests(); Diag.ResetAll(); }

        private static Entity MakeBodied(string name = "c", int hp = 50)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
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

        private static (Entity atk, Entity def, Entity defWeapon, Zone zone, Cudgel_Disarm skill) Fixture(string atkAttrs = "Bludgeoning Cudgel", string defAttrs = "Cutting LongBlades")
        {
            var atk = MakeBodied("atk");
            var atkHand = atk.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            atk.GetPart<InventoryPart>().EquipToBodyPart(MakeWeapon("mace", atkAttrs), atkHand);

            var skill = new Cudgel_Disarm();
            atk.GetPart<SkillsPart>().AddSkill(skill, source: "test");

            var def = MakeBodied("def");
            var defWeapon = MakeWeapon("longsword", defAttrs);
            var defHand = def.GetPart<Body>().GetParts().Find(p => p.Type == "Hand");
            def.GetPart<InventoryPart>().AddObject(defWeapon);
            def.GetPart<InventoryPart>().EquipToBodyPart(defWeapon, defHand);

            return (atk, def, defWeapon, new Zone(), skill);
        }

        private sealed class DropReaction : Part
        {
            public override string Name => "DropReaction";
            public string At = "AfterUnequip";
            public Action Act;
            public int Announced, Voluntary;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "WeaponDisarmed") Announced++;
                if (e.ID == "BeforeDrop" || e.ID == "AfterDrop") Voluntary++;
                if (e.ID == At) { var one = Act; Act = null; one?.Invoke(); }
                return true;
            }
        }

        [TestCase("move")]
        [TestCase("leave")]
        [TestCase("actor moves")]
        [TestCase("redirect")]
        [TestCase("change owner")]
        [TestCase("blocked ground")]
        [TestCase("replace")]
        [TestCase("change hands")]
        public void InterruptedContactPreservesIndependentChanges(string cause)
        {
            var (atk, def, item, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            var inv = def.GetPart<InventoryPart>();
            var hands = def.GetPart<Body>().GetPartsByType("Hand");
            var replacement = MakeWeapon("replacement", "Cutting");
            var reaction = new DropReaction { At = cause == "replace" ? "BeforeUnequip" : "AfterUnequip" };
            def.AddPart(reaction);
            reaction.Act = () =>
            {
                switch (cause)
                {
                    case "move": zone.MoveEntity(def, 7, 5); break;
                    case "leave": zone.RemoveEntity(def); break;
                    case "actor moves": zone.MoveEntity(atk, 4, 5); break;
                    case "redirect": inv.RemoveObject(item); zone.AddEntity(item, 5, 5); break;
                    case "change owner": inv.RemoveObject(item); atk.GetPart<InventoryPart>().AddObject(item); break;
                    case "blocked ground": item.SetTag("Vegetation"); def.SetTag("Barren"); break;
                    case "replace":
                        inv.UnequipFromBodyPart(hands[0]);
                        inv.EquipToBodyPart(replacement, hands[0]);
                        break;
                    case "change hands": inv.EquipToBodyPart(item, hands[1]); break;
                }
            };
            var ctx = new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) };
            Assert.False(skill.OnCommand(ctx), cause);
            Assert.IsNull(reaction.Act);
            Assert.Zero(reaction.Announced);
            Assert.Zero(reaction.Voluntary);
            StringAssert.Contains("interrupted", MessageLog.GetLast().ToLowerInvariant());
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("unequips ") || s.Contains("to the ground")));
            Assert.AreSame(zone.GetCell(cause == "actor moves" ? 4 : 5, 5), zone.GetEntityCell(atk));
            Assert.AreSame(cause == "leave" ? null : zone.GetCell(cause == "move" ? 7 : 6, 5), zone.GetEntityCell(def));
            Assert.AreSame(cause == "redirect" ? zone.GetCell(5, 5) : null, zone.GetEntityCell(item));
            bool detached = cause == "redirect" || cause == "change owner";
            Assert.AreSame(cause == "replace" ? replacement : detached || cause == "change hands" ? null : item, hands[0].Equipped);
            Assert.AreSame(cause == "change hands" ? item : null, hands[1].Equipped);
            Assert.AreEqual(cause == "replace", inv.Objects.Contains(item));
            Assert.AreEqual(cause == "change owner", atk.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.AreSame(cause == "change owner" ? atk : cause == "replace" ? def : null, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(detached || cause == "replace" ? null : def, item.GetPart<PhysicsPart>().Equipped);
        }

        [TestCase("BeforeUnequip")]
        [TestCase("AfterUnequip")]
        [TestCase("BeforeDrop")]
        public void OrdinaryEquippedDropDoesNotFollowAnInterruptedOwner(string at)
        {
            var (_, def, item, zone, _) = Fixture();
            zone.AddEntity(def, 6, 5);
            var reaction = new DropReaction { At = at, Act = () => zone.MoveEntity(def, 7, 5) };
            def.AddPart(reaction);
            Assert.False(InventorySystem.Drop(def, item, zone));
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(def));
            Assert.IsNull(zone.GetEntityCell(item));
            Assert.True(InventorySystem.IsEquipped(def, item));
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("unequips ") || s.Contains("drops ")));
        }

        [Test]
        public void AllHeldMeleeTypesKeepTheirExactSlotsOrDropOnce()
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            int eligible = 0;
            foreach (var pair in factory.Blueprints.Where(p => p.Value.Parts.ContainsKey("Equippable")))
            {
                var item = factory.CreateEntity(pair.Key);
                if (item?.GetPart<MeleeWeaponPart>() == null || item.HasPart<SpatialFootprintPart>()
                    || item.GetPart<EquippablePart>()?.GetSlotArray().Any(s => s.Trim() == "Hand") != true) continue;
                eligible++;
                var (atk, _, _, zone, skill) = Fixture();
                var def = factory.CreateEntity("Player");
                var inv = def.GetPart<InventoryPart>();
                Assert.True(inv.AddObject(item), pair.Key);
                Assert.True(InventorySystem.Equip(def, item), pair.Key);
                var parts = def.GetPart<Body>().GetParts();
                var exact = parts.Where(p => p.Equipped == item).ToList();
                Assert.IsNotEmpty(exact);
                zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
                var reaction = new DropReaction { Act = () => zone.MoveEntity(def, 7, 5) };
                def.AddPart(reaction);
                var context = new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) };
                Assert.False(skill.OnCommand(context), pair.Key);
                CollectionAssert.AreEqual(exact, parts.Where(p => p.Equipped == item).ToList(), pair.Key);
                Assert.False(inv.Objects.Contains(item), pair.Key);
                Assert.IsNull(zone.GetEntityCell(item));
                Assert.Zero(reaction.Announced);
                Assert.True(zone.MoveEntity(def, 6, 5));
                Assert.True(skill.OnCommand(context), pair.Key);
                Assert.AreSame(zone.GetCell(6, 5), zone.GetEntityCell(item));
                Assert.False(inv.Contains(item), pair.Key);
                Assert.False(parts.Any(p => p.Equipped == item), pair.Key);
                Assert.AreEqual(1, reaction.Announced);
                Assert.Zero(reaction.Voluntary);
            }
            TestContext.WriteLine($"Checked {eligible} held melee definitions, interrupted and stationary.");
            Assert.Positive(eligible);
        }

        [Test]
        public void RedirectIntoMatchingStackDoesNotRestoreASpentIdentity()
        {
            var (atk, def, item, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            var twin = MakeWeapon("longsword", "Cutting LongBlades");
            item.AddPart(new StackerPart());
            twin.AddPart(new StackerPart());
            var dest = atk.GetPart<InventoryPart>();
            var source = def.GetPart<InventoryPart>();
            Assert.True(dest.AddObject(twin));
            def.AddPart(new DropReaction { Act = () =>
            {
                source.RemoveObject(item);
                dest.AddObject(item);
            }});
            Assert.False(skill.OnCommand(new SkillEventContext { Attacker = atk, Zone = zone }));
            Assert.AreEqual(2, twin.GetPart<StackerPart>().StackCount);
            Assert.Zero(item.GetPart<StackerPart>().StackCount);
            Assert.False(source.Contains(item));
            Assert.False(dest.Contains(item));
            Assert.IsNull(zone.GetEntityCell(item));
            Assert.IsNull(item.GetPart<PhysicsPart>().Equipped);
        }

        [Test]
        public void InterruptedDispatchRestoresBonusesThenOrdinaryDropFiresOnce()
        {
            var (atk, def, item, zone, _) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            Assert.True(InventorySystem.UnequipItem(def, item));
            def.Statistics["Strength"] = new Stat { Owner = def, Name = "Strength", BaseValue = 10, Min = 0, Max = 30 };
            item.GetPart<EquippablePart>().EquipBonuses = "Strength:2";
            Assert.True(InventorySystem.Equip(def, item));
            Assert.AreEqual(12, def.GetStatValue("Strength"));
            var reaction = new DropReaction { Act = () => zone.MoveEntity(def, 7, 5) };
            def.AddPart(reaction);
            MessageLog.Clear();
            var cmd = GameEvent.New("CommandDisarm");
            cmd.SetParameter("Zone", (object)zone);
            cmd.SetParameter("SourceCell", (object)zone.GetCell(5, 5));
            cmd.SetParameter("TargetCell", (object)zone.GetCell(6, 5));
            cmd.SetParameter("DirectionX", 1);
            cmd.SetParameter("DirectionY", 0);
            atk.FireEventAndRelease(cmd);
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(def));
            Assert.AreEqual(12, def.GetStatValue("Strength"));
            Assert.True(InventorySystem.IsEquipped(def, item));
            Assert.Zero(reaction.Voluntary);
            Assert.Zero(reaction.Announced);
            Assert.True(InventorySystem.Drop(def, item, zone));
            Assert.AreEqual(10, def.GetStatValue("Strength"));
            Assert.AreSame(zone.GetCell(7, 5), zone.GetEntityCell(item));
            Assert.AreEqual(2, reaction.Voluntary);
            Assert.Zero(reaction.Announced);
            Assert.AreEqual(1, MessageLog.GetMessages().Count(x => x.Contains(" drops ")));
            Assert.False(MessageLog.GetMessages().Any(x => x.Contains(" unequips ")));
        }

        [TestCase("MarlbackRake", "digging rake", "digging claw")]
        [TestCase("MarlbackGuardRake", "hooked digging rake", "hooked digging claw")]
        public void AClawReadsAsAnatomyOnNewAndSavedBodies(string recipe, string oldName, string label)
        {
            var body = MakeBodied().GetPart<Body>();
            var hand = body.GetPartsByType("Hand")[0];
            var claw = NaturalWeaponFactory.Create(recipe);
            hand.DefaultBehaviorBlueprint = recipe;
            hand._DefaultBehavior = claw;
            hand.FirstSlotForDefaultBehavior = true;
            var original = claw.GetDisplayName();
            var render = claw.GetPart<RenderPart>();
            render.DisplayName = oldName;
            body.OnAfterLoad(null);
            Assert.AreSame(claw, hand._DefaultBehavior);
            Assert.AreEqual("NaturalWeapon_" + oldName, claw.BlueprintName);
            Assert.AreEqual(label, claw.GetDisplayName());
            Assert.AreEqual(label, original);
            render.DisplayName = "a custom name";
            body.OnAfterLoad(null);
            Assert.AreEqual("a custom name", claw.GetDisplayName());
            hand._DefaultBehavior = MakeWeapon(oldName, "Cutting");
            body.OnAfterLoad(null);
            Assert.AreEqual(oldName, hand._DefaultBehavior.GetDisplayName());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DisarmDescribesOneActualDropAndDoesNotPromiseSafety(bool second)
        {
            var (atk, def, item, zone, skill) = Fixture();
            atk.Tags["Player"] = "";
            atk.GetPart<RenderPart>().DisplayName = "you";
            var hands = def.GetPart<Body>().GetPartsByType("Hand");
            var claw = NaturalWeaponFactory.Create("MarlbackRake");
            hands[0]._DefaultBehavior = claw;
            hands[0].FirstSlotForDefaultBehavior = true;
            var other = MakeWeapon("other", "Cutting Axe");
            if (second)
            {
                Assert.True(def.GetPart<InventoryPart>().AddObject(other));
                Assert.True(def.GetPart<InventoryPart>().EquipToBodyPart(other, hands[1]));
            }
            zone.AddEntity(atk, 5, 5);
            zone.AddEntity(def, 6, 5);
            var ctx = new SkillEventContext { Attacker = atk, Zone = zone, Rng = new Random(0) };
            Assert.True(skill.OnCommand(ctx));
            Assert.AreSame(zone.GetCell(6, 5), zone.GetEntityCell(item));
            Assert.AreSame(claw, hands[0]._DefaultBehavior);
            Assert.Null(zone.GetEntityCell(claw));
            if (second) Assert.AreSame(other, hands[1].Equipped);
            Assert.AreEqual("You knock the longsword to the ground.", MessageLog.GetLast());
            if (!second)
            {
                Assert.False(skill.OnCommand(ctx));
                StringAssert.Contains("natural attacks", MessageLog.GetLast().ToLowerInvariant());
            }
        }

        [Test]
        public void Disarm_Spec_ReturnsExpectedShape()
        {
            var spec = new Cudgel_Disarm().DeclareActivatedAbility(null);
            Assert.AreEqual("CommandDisarm", spec.Command);
            Assert.AreEqual(AbilityTargetingMode.AdjacentCell, spec.TargetingMode);
        }

        [Test]
        public void Disarm_DropsTargetWeaponOnTargetCell()
        {
            var (atk, def, defWeapon, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);

            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });

            // Weapon should be in the zone at target's cell.
            var weaponCell = zone.GetEntityCell(defWeapon);
            Assert.IsNotNull(weaponCell, "Disarmed weapon must be placed in the zone.");
            Assert.AreEqual((6, 5), (weaponCell.X, weaponCell.Y),
                "Weapon must drop on target's cell.");
        }

        [Test]
        public void Disarm_TargetUnarmed_RejectsAndEmitsDiag()
        {
            var (atk, def, defWeapon, zone, skill) = Fixture();
            // Unequip the def's weapon BEFORE the disarm attempt.
            InventorySystem.UnequipItem(def, defWeapon);
            def.GetPart<InventoryPart>().RemoveObject(defWeapon);
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);

            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("target_unarmed", recs[0].PayloadJson);
        }

        [Test]
        public void Disarm_NoCudgelWeapon_RejectsAndEmitsDiag()
        {
            var (atk, def, _, zone, skill) = Fixture(atkAttrs: "Cutting LongBlades");
            zone.AddEntity(atk, 5, 5); zone.AddEntity(def, 6, 5);
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_weapon", recs[0].PayloadJson);
        }

        [Test]
        public void Disarm_NoTarget_EmitsDiag()
        {
            var (atk, _, _, zone, skill) = Fixture();
            zone.AddEntity(atk, 5, 5); // no def
            Diag.ResetAll();
            skill.OnCommand(new SkillEventContext { Attacker = atk, Defender = atk, Zone = zone, Rng = new Random(0) });
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = "skill", Kind = "SkillRejected", Limit = 5 }).Records;
            StringAssert.Contains("no_target", recs[0].PayloadJson);
        }
    }
}

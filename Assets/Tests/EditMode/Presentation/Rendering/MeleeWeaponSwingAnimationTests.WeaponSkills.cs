using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase("EnGarde", "LongSword", 0)]
        [TestCase("Berserk", "Hatchet", 0)]
        [TestCase("Disengage", "Dagger", 3)]
        [TestCase("FollowThrough", "LongSword", 0)]
        [TestCase("FollowThrough", "LongSword", 1)]
        [TestCase("HookAndDrag", "Hatchet", 0)]
        [TestCase("RendArmor", "Battleaxe", 0)]
        [TestCase("Whirlwind", "Battleaxe", 0)]
        [TestCase("Conk", "Mace", 0)]
        [TestCase("Disarm", "Cudgel", 0)]
        [TestCase("ChargingStrike", "Warhammer", 0)]
        [TestCase("ChargingStrike", "Mace", 2)]
        public void ActiveWeaponSkillsRespectResolvedActions(string name, string blueprint, int steps)
        {
            using var f = new MeleeFixture();
            var actor = f.Player;
            var from = f.Zone.GetEntityCell(actor);
            var skills = actor.GetPart<SkillsPart>();
            var item = f.EquipWeapon(blueprint);
            var weapon = item.GetPart<MeleeWeaponPart>();
            weapon.HitBonus = 40;
            weapon.PenBonus = 8;
            var ability = (MeleeAbility)Enum.Parse(typeof(MeleeAbility), name);
            BaseSkillPart skill = ability switch
            {
                MeleeAbility.EnGarde => new LongBlades_EnGarde(),
                MeleeAbility.FollowThrough => new LongBlades_FollowThrough(),
                MeleeAbility.Disengage => new ShortBlades_Disengage(),
                MeleeAbility.Berserk => new Axe_Berserk(),
                MeleeAbility.Whirlwind => new Axe_Whirlwind(),
                MeleeAbility.RendArmor => new Axe_RendArmor(),
                MeleeAbility.HookAndDrag => new Axe_HookAndDrag(),
                MeleeAbility.Conk => new Cudgel_Conk(),
                MeleeAbility.Disarm => new Cudgel_Disarm(),
                MeleeAbility.ChargingStrike => new Cudgel_ChargingStrike(),
                _ => throw new ArgumentException()
            };
            var spec = skill.DeclareActivatedAbility(actor);
            Assert.True(skills.AddSkill(skill, "test"));
            var foe = f.SpawnFoe(9 + (ability == MeleeAbility.ChargingStrike ? steps : 0), 9);
            foe.AddPart(new StatusEffectsPart());
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = ability == MeleeAbility.FollowThrough && steps > 0 ? 1 : 500;
            var to = f.Zone.GetEntityCell(foe);
            int dx = ability == MeleeAbility.Disengage ? -1 : 1;
            bool Use() => skills.TryRouteSkillCommand(spec.Command, f.Zone, new System.Random(6),
                dx, 0, from, spec.TargetingMode == AbilityTargetingMode.AdjacentCell ? to : null, spec.Range, out _);

            if (ability == MeleeAbility.Whirlwind)
            {
                f.SpawnFoe(8, 8);
                f.SpawnFoe(7, 9);
            }
            if (ability == MeleeAbility.Disarm)
            {
                Assert.False(Use());
                Assert.False(f.Actors.IsMeleeSwingActive);
                var inv = new InventoryPart { MaxWeight = 200 };
                foe.AddPart(inv);
                var body = new Body();
                foe.AddPart(body);
                body.SetBody(AnatomyFactory.CreateHumanoid());
                var prize = new Entity { ID = "prize", BlueprintName = "ShortSword" };
                prize.Tags["Item"] = "";
                prize.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
                prize.AddPart(new RenderPart());
                prize.AddPart(new MeleeWeaponPart { Attributes = "Cutting LongBlades" });
                prize.AddPart(new EquippablePart { Slot = "Hand" });
                Assert.True(inv.AddObject(prize));
                inv.EquipToBodyPart(prize, body.GetParts().Find(p => p.Type == "Hand"));
            }

            Assert.True(Use());
            Assert.True(f.Actors.IsMeleeSwingActive);
            var sequence = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.AreEqual(ability, sequence.Ability);
            Assert.AreSame(item, sequence.Weapon);
            Assert.AreSame(from, sequence.Origin);
            Assert.AreSame(skill, skills.FindCommandSkill(spec.Command, out var slot));
            Assert.AreEqual(spec.Cooldown, slot.CooldownRemaining);
            Assert.False(Use());
            var final = f.Zone.GetEntityCell(actor);
            Assert.AreSame(f.Zone.GetCell(8 + dx * steps, 9), final);
            if (ability == MeleeAbility.Disarm) Assert.AreSame(to, f.Zone.GetEntityCell(sequence.Dropped));
            if (ability is MeleeAbility.Disarm or MeleeAbility.RendArmor or MeleeAbility.Berserk or
                MeleeAbility.EnGarde or MeleeAbility.Disengage) Assert.AreEqual(500, hp.Value);
            if (ability == MeleeAbility.Berserk) Assert.True(actor.HasEffect<BerserkEffect>());
            if (ability == MeleeAbility.EnGarde) Assert.True(actor.HasEffect<EnGardeEffect>());
            if (ability == MeleeAbility.RendArmor) Assert.True(foe.HasEffect<ShatterArmorEffect>());
            if (ability == MeleeAbility.HookAndDrag) Assert.AreEqual(foe.HasEffect<HookedEffect>(), sequence.Rider);
            if (ability == MeleeAbility.Conk) Assert.AreEqual(foe.HasEffect<StunnedEffect>(), sequence.Rider);
            int committed = foe.GetStatValue("Hitpoints");
            if (steps > 0)
            {
                var offset = f.Actors.CameraOffset(f.Zone, actor);
                Assert.Greater(offset.magnitude, .5f);
                Assert.AreEqual(offset, f.Body.transform.localPosition, "No one-frame teleport on command");
            }
            if (ability is MeleeAbility.EnGarde or MeleeAbility.Berserk)
            {
                Assert.True(f.Actors.WaitingForMeleeContact(actor, from));
                Assert.True(f.Actors.SkillReadoutBelow(actor, from));
            }
            f.Tick(.11f);
            if (ability == MeleeAbility.Whirlwind)
            {
                Assert.AreEqual(3, sequence.Sweep.Count);
                var north = sequence.Sweep.Find(c => c.Cell.Y == 8);
                var east = sequence.Sweep.Find(c => c.Cell.X == 9);
                var west = sequence.Sweep.Find(c => c.Cell.X == 7);
                Assert.False(f.Actors.SkillReadoutBelow(north.Target, north.Cell));
                Assert.True(f.Actors.SkillReadoutBelow(east.Target, east.Cell));
                Assert.True(f.Actors.SkillReadoutBelow(west.Target, west.Cell));
                Assert.True(f.Actors.WaitingForSkillStrike(north.Result.Provenance.StrikeId));
                f.Tick(.19f);
                Assert.False(f.Actors.WaitingForSkillStrike(north.Result.Provenance.StrikeId));
                Assert.True(f.Actors.WaitingForSkillStrike(east.Result.Provenance.StrikeId));
                f.Tick(.16f);
                Assert.False(f.Actors.WaitingForSkillStrike(east.Result.Provenance.StrikeId));
                Assert.True(f.Actors.WaitingForSkillStrike(west.Result.Provenance.StrikeId));
            }
            else if (sequence.RequiresRoll || sequence.EffectOnly)
            {
                Assert.True(f.Actors.WaitingForMeleeContact(foe, to));
                f.Tick(.36f);
                Assert.False(f.Actors.WaitingForMeleeContact(foe, to));
            }
            f.Tick(1.15f);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreSame(final, f.Zone.GetEntityCell(actor));
            Assert.AreEqual(committed, foe.GetStatValue("Hitpoints"));
            Assert.AreEqual(Vector3.zero, f.Actors.CameraOffset(f.Zone, actor));
            Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
        }

        [TestCase("EnGarde", "LongSword")]
        [TestCase("Berserk", "Hatchet")]
        [TestCase("Whirlwind", "Battleaxe")]
        [TestCase("Disengage", "Dagger")]
        [TestCase("ChargingStrike", "Cudgel")]
        public void WeaponSkillInterruptionClearsTravelAndPlanes(string name, string blueprint)
        {
            using var f = new MeleeFixture();
            var ability = (MeleeAbility)Enum.Parse(typeof(MeleeAbility), name);
            var item = f.EquipWeapon(blueprint);
            var foe = f.SpawnFoe(9, 9);
            var here = f.Zone.GetEntityCell(f.Player);
            bool moving = ability is MeleeAbility.Disengage or MeleeAbility.ChargingStrike;
            var start = moving ? f.Zone.GetCell(6, 9) : here;
            bool charge = ability == MeleeAbility.ChargingStrike;
            var target = charge ? foe : f.Player;
            var sequence = EntityVisualHooks.BeginMeleeSequence(f.Player, target, item,
                f.Zone.GetEntityCell(target), ability, start);
            if (charge) sequence.Record(new MeleeStrikeResult(MeleeStrikeOutcome.NaturalMiss));
            f.Tick(.18f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(moving, f.Actors.CameraOffset(f.Zone, f.Player) != Vector3.zero);
            AssertArticulatedArms(ReadField<object>(f.Actors, "_work"));
            EntityVisualHooks.EmitDamage(f.Player, foe, f.Zone, 1, false);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreSame(here, f.Zone.GetEntityCell(f.Player));
            Assert.AreEqual(Vector3.zero, f.Actors.CameraOffset(f.Zone, f.Player));
            Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
            Assert.False(ReadField<SpriteRenderer>(f.Actors, "_workFront").enabled);
            Assert.False(ReadField<SpriteRenderer>(f.Actors, "_workBack").enabled);
        }

        [TestCase("FollowThrough","LongSword")]
        [TestCase("FollowThrough","Claymore")]
        [TestCase("Conk","Mace")]
        [TestCase("Conk","Warhammer")]
        [TestCase("Disarm","Cudgel")]
        [TestCase("HookAndDrag","Battleaxe")]
        [TestCase("HookAndDrag","Hatchet")]
        [TestCase("RendArmor","Hatchet")]
        [TestCase("RendArmor","Battleaxe")]
        [TestCase("ChargingStrike","Warhammer")]
        [TestCase("ChargingStrike","Mace")]
        public void SkillEdgeAndArmsReachAllEightDirections(string name, string blueprint)
        {
            using var f = new MeleeFixture();
            var item = f.EquipWeapon(blueprint);
            var ability = (MeleeAbility)Enum.Parse(typeof(MeleeAbility), name);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var target = f.SpawnFoe(8 + dx, 9 + dy);
                var cell = f.Zone.GetEntityCell(target);
                var sequence = EntityVisualHooks.BeginMeleeSequence(f.Player, target, item, cell, ability);
                if (sequence.RequiresRoll)
                {
                    EntityVisualHooks.EmitDamage(target, f.Player, f.Zone, 3, false);
                    sequence.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 3));
                }
                var art = ReadField<object>(f.Actors, "_work");
                var poses = new HashSet<Sprite>();
                bool contact = false;
                for (int frame = 1; frame < 72; ++frame)
                {
                    f.Tick(1f / 60);
                    if (!f.Actors.IsMeleeSwingActive) break;
                    AssertArticulatedArms(art);
                    poses.Add(f.Body.sprite);
                    var beat = ReadField<MeleeBeat>(f.Actors, "_meleeBeat");
                    if (contact || frame / 60f < beat.Contact) continue;
                    var edge = ReadField<Vector2>(art, "meleeEdge");
                    var mark = new Vector2(ReadField<int>(f.Actors,"_meleeX"), ReadField<int>(f.Actors,"_meleeY"));
                    Assert.Less(Vector2.Distance(mark, edge), 2.3f, $"{name} {dx},{dy}");
                    contact = true;
                }
                Assert.True(contact);
                Assert.GreaterOrEqual(poses.Count, 9);
                Assert.False(f.Actors.IsMeleeSwingActive);
                Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
            }
        }
    }
}

using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void BackstabTurnsOnlyOnCommittedFlankDamage(bool flank, bool lethal)
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Dagger").GetPart<MeleeWeaponPart>();
            weapon.HitBonus = 40;
            weapon.PenBonus = 8;
            var foe = f.SpawnFoe(9, 9);
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = lethal ? 1 : 500;
            if (flank) f.SpawnFoe(10, 9);
            var skills = f.Player.GetPart<SkillsPart>();
            var skill = new ShortBlades_Backstab();
            Assert.True(skills.AddSkill(skill, "test"));
            var from = f.Zone.GetEntityCell(f.Player);
            var cell = f.Zone.GetEntityCell(foe);
            bool Fire(Cell selected) => skills.TryRouteSkillCommand("CommandBackstab", f.Zone, new System.Random(6),
                1, 0, from, selected, 1, out _);
            Assert.False(Fire(f.Zone.GetCell(8, 8)));
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.True(Fire(cell));
            var swing = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.AreEqual(MeleeAbility.Backstab, swing.Ability);
            Assert.AreEqual(1, swing.Count);
            Assert.AreSame(weapon.ParentEntity, swing.Weapon);
            Assert.Greater(swing[0].ActualDamage, 0);
            Assert.AreEqual(flank && !lethal, swing.FlankStrikeId != null);
            Assert.AreSame(skill, skills.FindCommandSkill("CommandBackstab", out var ability));
            Assert.AreEqual(20, ability.CooldownRemaining);
            var hpAfter = foe.GetStatValue("Hitpoints");
            f.Tick(.31f);
            Assert.True(f.Actors.WaitingForMeleeContact(foe, cell));
            f.Tick(.12f);
            Assert.False(f.Actors.WaitingForMeleeContact(foe, cell));
            Assert.AreEqual(flank && !lethal, f.Actors.WaitingForSkillStrike(swing.FlankStrikeId));
            var art = ReadField<object>(f.Actors, "_work");
            float first = ThrustDepth(art);
            f.Tick(.14f);
            Assert.False(f.Actors.WaitingForSkillStrike(swing.FlankStrikeId));
            if (flank && !lethal) Assert.Greater(ThrustDepth(art), first + .5f);
            f.Tick(.38f);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(hpAfter, foe.GetStatValue("Hitpoints"));
            Assert.AreSame(from, f.Zone.GetEntityCell(f.Player));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LungeUsesFirstReachContactAndDoesNotCrossWalls(bool nearer)
        {
            using var f = new MeleeFixture();
            var sword = f.EquipWeapon("LongSword");
            var weapon = sword.GetPart<MeleeWeaponPart>();
            weapon.HitBonus = 40;
            weapon.PenBonus = 8;
            var skills = f.Player.GetPart<SkillsPart>();
            var skill = new LongBlades_Lunge();
            Assert.True(skills.AddSkill(skill, "test"));
            var from = f.Zone.GetEntityCell(f.Player);
            bool Fire() => skills.TryRouteSkillCommand("CommandLunge", f.Zone, new System.Random(6), 1, 0);
            Assert.False(Fire());
            var wall = new Entity { ID = "wall", BlueprintName = "Wall" };
            wall.Tags["Solid"] = wall.Tags["Wall"] = "";
            wall.AddPart(new RenderPart { DisplayName = "wall" });
            Assert.True(f.Zone.AddEntity(wall, 9, 9));
            var distant = f.SpawnFoe(10, 9);
            Assert.False(Fire());
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.True(f.Zone.RemoveEntity(wall));
            var foe = nearer ? f.SpawnFoe(9, 9) : distant;
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 500;
            var cell = f.Zone.GetEntityCell(foe);
            Assert.True(Fire());
            var swing = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.AreEqual(MeleeAbility.Lunge, swing.Ability);
            Assert.AreSame(sword, swing.Weapon);
            Assert.AreSame(cell, swing.Contact);
            Assert.AreSame(foe, swing.Target);
            Assert.AreEqual(1, swing.Count);
            Assert.Greater(swing[0].ActualDamage, 0);
            Assert.AreSame(skill, skills.FindCommandSkill("CommandLunge", out var ability));
            Assert.AreEqual(10, ability.CooldownRemaining);
            Assert.False(Fire());
            f.Tick(.30f);
            Assert.True(f.Actors.WaitingForMeleeContact(foe, cell));
            f.Tick(.14f);
            Assert.False(f.Actors.WaitingForMeleeContact(foe, cell));
            Assert.AreSame(from, f.Zone.GetEntityCell(f.Player));
            if (nearer) Assert.AreEqual(20, distant.GetStatValue("Hitpoints"));
            f.Tick(.45f);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreSame(from, f.Zone.GetEntityCell(f.Player));
        }

        [TestCase(false, 1)]
        [TestCase(true, 2)]
        [TestCase(true, -2)]
        public void BladeReadoutClearsTheExtendedPose(bool lunge, int rows)
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon(lunge ? "LongSword" : "Dagger");
            var foe = f.SpawnFoe(8, 9 + rows);
            var fx = ReadField<AsciiFxRenderer>(f.Renderer, "_asciiFxRenderer");
            fx.CompactReadouts = true;
            var swing = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, weapon, f.Zone.GetEntityCell(foe),
                lunge ? MeleeAbility.Lunge : MeleeAbility.Backstab);
            var strike = MeleeStrikeProvenance.Action(MeleeStrikeOrigin.ActiveAbility).Child(MeleeStrikeOrigin.ActiveAbility);
            using (new MeleeStrikeScope(strike))
            {
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 8, false);
                AsciiFxBus.EmitFloatingNumber(f.Zone, foe, 8, "&R");
            }
            swing.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 8, provenance: strike));
            foreach (var request in AsciiFxBus.Drain())
            {
                fx.AcceptRequest(request);
                AsciiFxBus.Release(request);
            }
            var labels = ReadField<System.Collections.IList>(fx, "_eventTexts");
            f.Tick(.43f);
            fx.Update(.01f);
            Assert.AreEqual(1, labels.Count);
            Assert.True(ReadField<bool>(labels[0], "Placed"));
            Assert.AreEqual(rows > 0, ReadField<bool>(labels[0], "Below"));
            f.Tick(.60f);
            fx.Update(.01f);
            Assert.AreEqual(rows > 0, ReadField<bool>(labels[0], "Below"), "The number must not jump when the pose clears");
        }

        [TestCase("Dagger", 1, false)]
        [TestCase("GlassblownStiletto", 1, false)]
        [TestCase("Spear", 1, false)]
        [TestCase("ShortSword", 1, true)]
        [TestCase("LongSword", 2, true)]
        [TestCase("Claymore", 2, true)]
        [TestCase("Greatsword", 1, true)]
        [TestCase("FlamingSword", 2, true)]
        public void BackstabAndLungeMaintainGripAndContact(string weapon, int range, bool lunge)
        {
            using var f = new MeleeFixture();
            var blade = f.EquipWeapon(weapon);
            var ability = lunge ? MeleeAbility.Lunge : MeleeAbility.Backstab;
            var from = f.Zone.GetEntityCell(f.Player);
            var root = f.View.position;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var foe = f.SpawnFoe(8 + range * dx, 9 + range * dy);
                var cell = f.Zone.GetEntityCell(foe);
                var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, blade, cell, ability);
                Assert.AreEqual(weapon, f.Actors.ActiveMeleeWeaponKey);
                Assert.AreEqual(dx == 0 && dy < 0, ReadField<bool>(f.Actors, "_meleeNorth"));
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
                attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 3));
                var art = ReadField<object>(f.Actors, "_work");
                bool seated = false;
                for (int frame = 1; frame <= 60; frame++)
                {
                    f.Tick(1f / 60);
                    if (!f.Actors.IsMeleeSwingActive) break;
                    AssertArticulatedArms(art);
                    Assert.AreSame(from, f.Zone.GetEntityCell(f.Player));
                    Assert.AreEqual(root, f.View.position);
                    var beat = ReadField<MeleeBeat>(f.Actors, "_meleeBeat");
                    float time = frame / 60f;
                    if (time < beat.Contact || time >= beat.Clear) Assert.Zero(ThrustDepth(art));
                    if (time >= beat.Stop && time <= beat.Pull)
                    {
                        Assert.Greater(ThrustDepth(art), 2.75f, $"{weapon} ({dx},{dy}) frame {frame}");
                        seated = true;
                    }
                    if (weapon is "Claymore" or "Greatsword" or "Spear")
                    {
                        var span = ReadField<Vector2>(art, "meleeHand") - ReadField<Vector2>(art, "farHand");
                        Assert.That(span.magnitude, Is.EqualTo(weapon == "Spear" ? 5 : 3.25f).Within(.02f));
                    }
                }
                Assert.True(seated);
                Assert.False(f.Actors.IsMeleeSwingActive);
                Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
            }
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public void BackstabAndLungeRespectMissParryAndInterruption(bool lunge, bool parried)
        {
            using var f = new MeleeFixture();
            var blade = f.EquipWeapon(lunge ? "LongSword" : "Dagger");
            var foe = f.SpawnFoe(lunge ? 10 : 9, 9);
            var cell = f.Zone.GetEntityCell(foe);
            var kind = lunge ? MeleeAbility.Lunge : MeleeAbility.Backstab;
            var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, blade, cell, kind);
            attack.Record(new MeleeStrikeResult(parried ? MeleeStrikeOutcome.FullParry : MeleeStrikeOutcome.NaturalMiss));
            f.Tick(.30f);
            Assert.AreEqual(!parried, f.Actors.WaitingForMeleeMiss(cell.X, cell.Y));
            f.Tick(.15f);
            Assert.False(f.Actors.WaitingForMeleeMiss(cell.X, cell.Y));
            var art = ReadField<object>(f.Actors, "_work");
            Assert.Zero(ThrustDepth(art));
            Assert.Zero(ReadField<int>(art, "thrustStain"));
            Assert.AreEqual(Vector2.zero, ReadField<MeleeImpact>(f.Actors, "_impactPose").Shift);
            EntityVisualHooks.EmitDamage(f.Player, foe, f.Zone, 1, false);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
        }
    }
}

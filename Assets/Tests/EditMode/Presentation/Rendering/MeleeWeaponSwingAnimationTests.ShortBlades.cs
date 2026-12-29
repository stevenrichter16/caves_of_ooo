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
        [TestCase(false, 1, 10)]
        [TestCase(true, 3, 35)]
        [TestCase(true, 1, 35)]
        public void ActiveBladeUsesActualRollsAndStopsOnLethal(bool flurry, int strikes, int cooldown)
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Dagger").GetPart<MeleeWeaponPart>();
            weapon.HitBonus = 40;
            weapon.PenBonus = 8;
            var foe = f.SpawnFoe(9, 9);
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = flurry && strikes == 1 ? 1 : 500;
            var command = flurry ? "CommandFlurry" : "CommandShank";
            var skills = f.Player.GetPart<SkillsPart>();
            BaseSkillPart skill = flurry ? new ShortBlades_Flurry() : new ShortBlades_Shank();
            Assert.True(skills.AddSkill(skill, "test"));
            var origin = f.Zone.GetEntityCell(f.Player);
            var cell = f.Zone.GetEntityCell(foe);
            bool Fire(Cell selected) => skills.TryRouteSkillCommand(command, f.Zone, new System.Random(6),
                1, 0, origin, selected, 1, out _);
            Assert.False(Fire(f.Zone.GetCell(8, 8)));
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.True(Fire(cell));
            var sequence = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.NotNull(sequence);
            Assert.AreSame(weapon.ParentEntity, sequence.Weapon);
            Assert.AreSame(cell, sequence.Contact);
            Assert.AreEqual(flurry ? MeleeAbility.Flurry : MeleeAbility.Shank, sequence.Ability);
            Assert.AreEqual(strikes, sequence.Count);
            Assert.Greater(sequence[0].ActualDamage, 0);
            Assert.AreEqual(flurry && strikes == 1, sequence[strikes - 1].Killed);
            Assert.AreSame(skill, skills.FindCommandSkill(command, out var ability));
            Assert.AreEqual(cooldown, ability.CooldownRemaining);
            Assert.False(Fire(cell));
            Assert.AreSame(sequence, ReadField<MeleeSequence>(f.Actors, "_meleeSequence"));
            int after = foe.GetStatValue("Hitpoints");
            f.Tick(.01f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            f.Tick((flurry ? strikes == 1 ? .418f : .984f : .840f) - .011f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            f.Tick(.002f);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(after, foe.GetStatValue("Hitpoints"));
            Assert.AreEqual(cooldown, ability.CooldownRemaining);
        }

        [TestCase("Dagger", false)]
        [TestCase("Dagger", true)]
        [TestCase("ChoirSpine", false)]
        [TestCase("GlassblownStiletto", true)]
        [TestCase("Spear", false)]
        [TestCase("Spear", true)]
        public void BladePointsSeatAndHandsStayAttachedInEightDirections(string blueprint, bool flurry)
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon(blueprint);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var foe = f.SpawnFoe(8 + dx, 9 + dy);
                var cell = f.Zone.GetEntityCell(foe);
                var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, weapon, cell, flurry ? MeleeAbility.Flurry : MeleeAbility.Shank);
                Assert.AreEqual(blueprint, f.Actors.ActiveMeleeWeaponKey);
                int count = flurry ? 3 : 1;
                for (int i = 0; i < count; i++)
                {
                    EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 2, false);
                    attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 2));
                }
                int contacts = 0;
                var art = ReadField<object>(f.Actors, "_work");
                var plane = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
                for (int frame = 1; frame < 65 && f.Actors.IsMeleeSwingActive; frame++)
                {
                    f.Tick(1f / 60);
                    if (!f.Actors.IsMeleeSwingActive) break;
                    var beat = ReadField<MeleeBeat>(f.Actors, "_meleeBeat");
                    AssertArticulatedArms(art);
                    Assert.True(plane.enabled);
                    if (frame / 60f >= beat.Stop && frame / 60f <= beat.Pull)
                    {
                        Assert.Greater(ThrustDepth(art), 1.5f, $"{blueprint} ({dx},{dy}) strike {beat.Index} at {frame}");
                        contacts |= 1 << beat.Index;
                    }
                }
                Assert.AreEqual((1 << count) - 1, contacts);
                Assert.False(plane.enabled);
                Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
                Assert.IsNull(ReadField<MeleeSequence>(f.Actors, "_meleeSequence"));
            }
        }

        [Test]
        public void EqualFlurryNumbersWaitForTheirOwnImpacts()
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Dagger");
            var foe = f.SpawnFoe(9, 9);
            var fx = ReadField<AsciiFxRenderer>(f.Renderer, "_asciiFxRenderer");
            var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, weapon, f.Zone.GetEntityCell(foe), MeleeAbility.Flurry);
            var action = MeleeStrikeProvenance.Action(MeleeStrikeOrigin.ActiveAbility);
            for (int i = 0; i < 3; i++)
            {
                var roll = action.Child(MeleeStrikeOrigin.ActiveAbility);
                using var scope = new MeleeStrikeScope(roll);
                EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 4, false);
                AsciiFxBus.EmitFloatingNumber(f.Zone, foe, 4, "&R");
                attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 4, provenance: roll));
            }
            foreach (var request in AsciiFxBus.Drain())
            {
                fx.AcceptRequest(request);
                AsciiFxBus.Release(request);
                Assert.IsNull(request.StrikeId);
            }
            var labels = ReadField<System.Collections.IList>(fx, "_eventTexts");
            Assert.AreEqual(3, labels.Count);
            void Check(float dt, int visible)
            {
                f.Tick(dt);
                fx.Update(.001f);
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(i >= visible, ReadField<bool>(labels[i], "Held"), $"strike {i}");
            }
            Check(.130f, 0);
            Check(.020f, 1);
            Check(.215f, 2);
            Check(.265f, 3);
        }

        [Test]
        public void ShortenedFlurryReleasesTheLimbOnTheSecondThrust()
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Dagger");
            var foe = f.SpawnFoe(9, 9);
            var body = new Body();
            body.SetBody(AnatomyFactory.CreateHumanoid());
            foe.AddPart(body);
            var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, weapon, f.Zone.GetEntityCell(foe), MeleeAbility.Flurry);
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 2, false);
            attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 2));
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
            Assert.True(body.Dismember(body.GetPartByType("Arm"), f.Zone, f.Player));
            attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 3));
            var piece = f.Actors.transform.Find("Severed part").GetComponent<SpriteRenderer>();
            f.Tick(.34f);
            Assert.False(piece.enabled);
            Assert.AreEqual(0, (int)ReadField<MeleeImpact>(f.Actors, "_impactPose").Loss);
            f.Tick(.05f);
            Assert.True(piece.enabled);
            Assert.AreNotEqual(0, (int)ReadField<MeleeImpact>(f.Actors, "_impactPose").Loss);
            f.Tick(.24f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            f.Tick(.01f);
            Assert.False(f.Actors.IsMeleeSwingActive);
        }

        [Test]
        public void MixedFlurryDrivesOnlyLandedStrikeAndResetsOnInterruption()
        {
            using var f = new MeleeFixture();
            var weapon = f.EquipWeapon("Dagger");
            var foe = f.SpawnFoe(9, 9);
            var cell = f.Zone.GetEntityCell(foe);
            var attack = EntityVisualHooks.BeginMeleeSequence(f.Player, foe, weapon, cell, MeleeAbility.Flurry);
            attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.NaturalMiss));
            EntityVisualHooks.EmitDamage(foe, f.Player, f.Zone, 3, false);
            attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.Hit, 3));
            attack.Record(new MeleeStrikeResult(MeleeStrikeOutcome.FullParry));
            var art = ReadField<object>(f.Actors, "_work");
            f.Tick(.130f);
            Assert.True(f.Actors.WaitingForMeleeMiss(9, 9));
            f.Tick(.050f);
            Assert.False(f.Actors.WaitingForMeleeMiss(9, 9));
            Assert.True(f.Actors.WaitingForMeleeContact(foe, cell));
            Assert.AreEqual(0, ThrustDepth(art));
            f.Tick(.210f);
            Assert.False(f.Actors.WaitingForMeleeContact(foe, cell));
            Assert.Greater(ThrustDepth(art), 1);
            f.Tick(.310f);
            Assert.AreEqual(0, ThrustDepth(art));
            Assert.AreEqual(0, ReadField<int>(art, "thrustStain"));
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            f.Tick(.05f);
            Assert.IsNull(ReadField<MeleeSequence>(f.Actors, "_meleeSequence"));
            Assert.True(f.Actors.IsMeleeSwingActive);
            f.Tick(.46f);
            Assert.False(f.Actors.IsMeleeSwingActive);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static Mesh CriticalMesh(MeleeFixture f)
        {
            var plane = f.Actors.transform.Find("Melee critical");
            return plane && plane.GetComponent<MeshRenderer>().enabled
                ? plane.GetComponent<MeshFilter>().sharedMesh : null;
        }

        // In the ordinary combat path the first d20 is the to-hit roll.
        static System.Random NaturalTwenty()
        {
            Assert.AreEqual(20, new System.Random(10).Next(1, 21));
            return new System.Random(10);
        }

        [TestCase("LongSword", 1, 0)]
        [TestCase("Spear", -1, 0)]
        [TestCase("Mace", 0, -1)]
        [TestCase("Hatchet", 1, 1)]
        [TestCase("Dagger", -1, -1)]
        [TestCase("Sporeblade", 0, 1)]
        public void CriticalWaitsForRealContactAndDoesNotSpendTurns(string id, int dx, int dy)
        {
            using var f = new MeleeFixture();
            var item = f.EquipWeapon(id);
            var v = ToolFieldGuide.ResolveMeleeWeapon(item);
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 500;
            foe.SetIntProperty("CriticalAnimationTake", 1);
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, foe, f.Zone, NaturalTwenty()));
            int after = hp.BaseValue, tick = WorldClock.CurrentTick;
            Assert.Less(after, 500);
            f.Tick(SecondsAt(v, v.Contact) - .003f);
            Assert.Null(CriticalMesh(f));
            f.Tick(.007f);
            Assert.AreEqual(CriticalTake.ThroughCut, ReadField<MeleeImpact>(f.Actors, "_impactPose").Critical);
            var mesh = CriticalMesh(f);
            Assert.NotNull(mesh);
            Assert.Greater(mesh.vertexCount, 0);
            if (id == "Sporeblade") Assert.Greater(Weave(f, "spores").vertexCount, 0);
            var first = mesh.vertices;
            f.Tick(.13f);
            CollectionAssert.AreNotEqual(first, CriticalMesh(f).vertices);
            f.Tick(1.8f);
            Assert.Null(CriticalMesh(f));
            Assert.AreEqual(CriticalTake.None, ReadField<CriticalTake>(f.Actors, "_meleeCritical"));
            Assert.AreEqual(after, hp.BaseValue);
            Assert.AreEqual(tick, WorldClock.CurrentTick);
        }

        [Test]
        public void TenCriticalMotionsDifferOnTheSameBodyAndDoNotImmediatelyRepeat()
        {
            using var f = new MeleeFixture();
            var sword = f.EquipWeapon("LongSword");
            var v = ToolFieldGuide.ResolveMeleeWeapon(sword);
            var foe = f.SpawnResident();
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 5000;
            var order = new HashSet<CriticalTake>();
            var shapes = new HashSet<string>();
            var previous = CriticalTake.None;
            for (int i = 0; i < 11; ++i)
            {
                Assert.True(CombatSystem.PerformCommittedMeleeAttack(f.Player, foe, f.Zone, NaturalTwenty()));
                f.Tick(SecondsAt(v, v.Contact) + .002f);
                var take = ReadField<MeleeImpact>(f.Actors, "_impactPose").Critical;
                Assert.AreNotEqual(CriticalTake.None, take);
                Assert.AreNotEqual(previous, take);
                previous = take;
                if (i < 10)
                {
                    Assert.True(order.Add(take));
                    f.Tick(.156f);
                    var mesh = CriticalMesh(f);
                    Assert.NotNull(mesh, take.ToString());
                    // Compare occupied pixels independently of color and draw order.
                    var area = mesh.vertices.Select(p => new Vector2Int(Mathf.RoundToInt(p.x * 16),
                        Mathf.RoundToInt(p.y * 16))).Distinct().OrderBy(p => p.x).ThenBy(p => p.y);
                    Assert.True(shapes.Add(string.Join(",", area)), take.ToString());
                }
                f.Tick(2);
            }
            Assert.AreEqual(10, shapes.Count);
        }

        [Test]
        public void OrdinaryHitsUnarmedHitsAndAbsorbedDamageHaveNoCriticalArt()
        {
            using var f = new MeleeFixture();
            var foe = f.SpawnFoe(9, 9);
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 500;
            CombatSystem.PerformMeleeAttack(f.Player, foe, f.Zone, NaturalTwenty());
            f.Tick(.42f);
            Assert.Null(CriticalMesh(f));
            f.Tick(1);
            var sword = f.EquipWeapon("LongSword");
            var weapon = sword.GetPart<MeleeWeaponPart>();
            weapon.HitBonus = 40;
            weapon.PenBonus = 8;
            int before = hp.BaseValue;
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, foe, f.Zone, new System.Random(6)));
            Assert.Less(hp.BaseValue, before);
            f.Tick(.45f);
            Assert.Null(CriticalMesh(f));
            f.Tick(1);
            var damage = new Damage(1);
            damage.AddAttribute("Critical");
            CombatSystem.ApplyDamageAndGetAmount(foe, damage, f.Player, f.Zone, strikingWeapon: sword);
            f.Tick(.01f);
            Assert.Null(CriticalMesh(f), "non-melee");
            Assert.True(foe.ApplyEffect(new SaintsLaceEffect(), foe, f.Zone));
            damage.AddAttribute("Melee");
            Assert.AreEqual(0, CombatSystem.ApplyDamageAndGetAmount(foe, damage, f.Player, f.Zone, strikingWeapon: sword));
            f.Tick(.01f);
            Assert.Null(CriticalMesh(f));
        }

        [Test]
        public void LethalCriticalAndAcidDeathStartOnTheSameContact()
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.GetStat("Hitpoints").BaseValue = 1;
            target.SetIntProperty("DeathAnimationTake", 4);
            var v = ToolFieldGuide.ResolveMeleeWeapon(f.EquipWeapon("AcidicDagger"));
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, target, f.Zone, NaturalTwenty()));
            Assert.Null(f.Zone.GetEntityCell(target));
            f.Tick(SecondsAt(v, v.Contact) - .003f);
            Assert.Null(CriticalMesh(f));
            Assert.Null(FallingBody(f));
            f.Tick(.007f);
            Assert.NotNull(CriticalMesh(f));
            Assert.AreEqual("Falling body Dissolve 3", FallingBody(f).sprite.texture.name);
            f.Tick(.65f);
            Assert.Null(CriticalMesh(f));
            Assert.NotNull(FallingBody(f));
        }

        [Test]
        public void CriticalRespectsFogAndLiveEffectsSettings()
        {
            using var f = new MeleeFixture();
            var previous = SpellFxSettings.Mode;
            try
            {
                var sword = f.EquipWeapon("LongSword");
                var foe = f.SpawnFoe(9, 9);
                foe.SetIntProperty("CriticalAnimationTake", 3);
                var damage = new Damage(1);
                damage.AddAttribute("Critical");
                damage.AddAttribute("Melee");
                void Hit() => CombatSystem.ApplyDamageAndGetAmount(foe, damage, f.Player, f.Zone, strikingWeapon: sword);
                SpellFxSettings.Mode = SpellFxMode.Full;
                Hit();
                f.Tick(.01f);
                f.Tick(.12f);
                int full = CriticalMesh(f).vertexCount;
                SpellFxSettings.Mode = SpellFxMode.Reduced;
                f.Tick(0);
                Assert.That(CriticalMesh(f).vertexCount, Is.InRange(1, full - 1));
                SpellFxSettings.Mode = SpellFxMode.Off;
                f.Tick(.01f);
                Assert.Null(CriticalMesh(f));
                SpellFxSettings.Mode = SpellFxMode.Full;
                Hit();
                f.Tick(.01f);
                Assert.NotNull(CriticalMesh(f));
                f.Zone.GetCell(9, 9).IsVisible = false;
                f.Tick(.01f);
                Assert.Null(CriticalMesh(f));
                Hit();
                f.Zone.GetCell(9, 9).IsVisible = true;
                f.Tick(.01f);
                Assert.Null(CriticalMesh(f));
            }
            finally { SpellFxSettings.Mode = previous; }
        }

        [Test]
        public void ArmedResidentCanCritThePlayer()
        {
            using var f = new MeleeFixture();
            var previous = LoadoutPart.Factory;
            Entity attacker;
            try
            {
                LoadoutPart.Factory = f.Factory;
                attacker = f.SpawnResident();
            }
            finally { LoadoutPart.Factory = previous; }
            var blade = attacker.GetPart<InventoryPart>().GetAllEquipped().Single(x => x.BlueprintName == "LongSword");
            blade.GetPart<MeleeWeaponPart>().PenBonus = 6;
            var hp = f.Player.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 500;
            Assert.True(CombatSystem.PerformCommittedMeleeAttack(attacker, f.Player, f.Zone, NaturalTwenty()));
            Assert.Less(hp.BaseValue, 500);
            f.Tick(.01f);
            Assert.NotNull(CriticalMesh(f));
            f.Actors.SetZone(null);
            Assert.Null(CriticalMesh(f));
        }

        [TestCase("Metal", 0xe67e29)]
        [TestCase("Skeleton", 0xc49a6c)]
        [TestCase("Bloodless", 0x88969c)]
        [TestCase("Creature", 0x278293)]
        public void CriticalUsesVictimMaterialAndClipsToKnownCells(string tag, int color)
        {
            using var f = new MeleeFixture();
            var item = f.EquipWeapon("LongSword");
            var foe = f.SpawnFoe(9, 9);
            foe.SetTag(tag);
            foe.SetTag("BloodColor", "&C");
            foe.SetIntProperty("CriticalAnimationTake", (int)CriticalTake.Shatter);
            var damage = new Damage(1);
            damage.AddAttribute("Melee");
            damage.AddAttribute("Critical");
            f.Zone.GetCell(10, 9).Explored = false;
            CombatSystem.ApplyDamageAndGetAmount(foe, damage, f.Player, f.Zone, strikingWeapon: item);
            f.Tick(.01f);
            f.Tick(.20f); // Tumbling fragments now expose the material under the glint.
            var mesh = CriticalMesh(f);
            Assert.NotNull(mesh);
            Assert.True(mesh.vertices.All(p => p.x <= 10));
            var ink = WeatherPixels.Ink(color, 1);
            bool Has(Color32 rgb) => mesh.colors32.Any(c => c.r == rgb.r && c.g == rgb.g && c.b == rgb.b);
            Assert.True(Has(ink));
            Assert.False(Has(WeatherPixels.Ink(0xaa1825, 1)));
        }

        sealed class CriticalOnSecondD20 : System.Random
        {
            int rolls;
            public CriticalOnSecondD20() : base(6) { }
            public override int Next(int min, int max) => min == 1 && max == 21
                ? ++rolls == 2 ? 20 : 12 : base.Next(min, max);
        }

        [Test]
        public void FlurryCriticalBelongsToItsOwnThrust()
        {
            using var f = new MeleeFixture();
            var blade = f.EquipWeapon("Dagger").GetPart<MeleeWeaponPart>();
            blade.HitBonus = 40;
            blade.PenBonus = 8;
            var foe = f.SpawnFoe(9, 9);
            foe.SetIntProperty("CriticalAnimationTake", 6);
            var hp = foe.GetStat("Hitpoints");
            hp.Max = hp.BaseValue = 500;
            var skills = f.Player.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(new ShortBlades_Flurry(), "test"));
            Assert.True(skills.TryRouteSkillCommand("CommandFlurry", f.Zone, new CriticalOnSecondD20(),
                1, 0, f.Zone.GetEntityCell(f.Player), f.Zone.GetEntityCell(foe), 1, out _));
            f.Tick(.151f);
            Assert.AreEqual(CriticalTake.None, ReadField<MeleeImpact>(f.Actors, "_impactPose").Critical);
            f.Tick(.203f);
            Assert.Null(CriticalMesh(f));
            f.Tick(.01f);
            Assert.NotNull(CriticalMesh(f));
            Assert.AreEqual(CriticalTake.Heartwood, ReadField<MeleeImpact>(f.Actors, "_impactPose").Critical);
            f.Tick(.27f);
            Assert.AreEqual(CriticalTake.None, ReadField<MeleeImpact>(f.Actors, "_impactPose").Critical);
        }
    }
}

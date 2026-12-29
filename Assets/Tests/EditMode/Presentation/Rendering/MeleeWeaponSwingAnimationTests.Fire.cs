using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase("FireTrap")]
        [TestCase("RuneOfFlame")]
        public void LethalStepIntoFireIgnitesOnTheTriggerFrame(string blueprint)
        {
            using var f = new MeleeFixture();
            var victim = f.SpawnResident();
            victim.SetTag("NoXP");
            victim.SetIntProperty("DeathAnimationTake", (int)PyreTake.AshSweep);
            victim.GetStat("Hitpoints").BaseValue = 1;
            var cell = f.Zone.GetEntityCell(victim);
            var device = f.Factory.CreateEntity(blueprint);
            Assert.True(f.Zone.AddEntity(device, cell.X, cell.Y));
            var step = GameEvent.New("EntityEnteredCell");
            step.SetParameter("Actor", (object)victim);
            step.SetParameter("Cell", (object)cell);
            try { device.FireEvent(step); }
            finally { step.Release(); }
            Assert.Null(f.Zone.GetEntityCell(victim));
            f.Tick(0);
            Assert.True(HasIgnition(FallingBody(f)));
        }

        [Test]
        public void HumanoidFireRequiresALethalFireHitAndEnabledEffects()
        {
            using var f = new MeleeFixture();
            var resident = f.SpawnResident();
            var heat = new Damage(10);
            heat.AddAttribute("Heat");
            var mode = SpellFxSettings.Mode;
            try
            {
                SpellFxSettings.Mode = SpellFxMode.Reduced;
                Assert.True(DeathArt.CanActOutFire(resident, DeathStyle.Burn, heat));
                Assert.False(DeathArt.CanActOutFire(resident, DeathStyle.Burn, new Damage(10)));
                Assert.False(DeathArt.CanActOutFire(resident, DeathStyle.Dissolve, heat));
                Assert.False(DeathArt.CanActOutFire(f.Factory.CreateEntity("CaveBear"), DeathStyle.Burn, heat));
                SpellFxSettings.Mode = SpellFxMode.Off;
                Assert.False(DeathArt.CanActOutFire(resident, DeathStyle.Burn, heat));
            }
            finally { SpellFxSettings.Mode = mode; }
        }

        [TestCase("Kindle","HeartCoal")]
        [TestCase("EmberSpit","LastBreath")]
        [TestCase("FlamingHands","Handprints")]
        [TestCase("FlameJet","Furnace")]
        [TestCase("EmberVein","FaultLine")]
        [TestCase("Backdraft","Backwash")]
        [TestCase("Conflagration","Flashover")]
        [TestCase("Pyroclasm","Boiler")]
        public void FatalFireReadsOnlyTheResolvingSpell(string skill, string expected)
        {
            using var f = new MeleeFixture();
            var damage = new Damage(5);
            damage.AddAttributes("Spell Heat");
            string Current() => SpellFxCapture.ResolvingSpell(f.Zone,f.Player);
            using (new SpellFxCapture("Pyromancy_"+skill,f.Zone,f.Player))
            {
                Assert.AreEqual(expected,DeathArt.Ignition(DeathStyle.Burn,damage,null,Current()).ToString());
                Assert.AreEqual(FireFinish.None,DeathArt.Ignition(DeathStyle.Dissolve,damage,null,Current()));
                using (new SpellFxCapture("Other",f.Zone,null)) Assert.IsNull(Current());
                Assert.AreEqual("Pyromancy_"+skill,Current());
                var trap = new Damage(1);
                trap.AddAttribute("Fire");
                Assert.AreEqual(FireFinish.None,DeathArt.Ignition(DeathStyle.Burn,trap,null,Current()));
                trap.BurningTick = true;
                Assert.AreEqual(FireFinish.SlowWick,DeathArt.Ignition(DeathStyle.Burn,trap,null,Current()));
            }
            Assert.IsNull(Current());
            Assert.AreEqual(FireFinish.None,DeathArt.Ignition(DeathStyle.Burn,damage,null,Current()));
        }

        [TestCase("FlamingSword","BrandSplit")]
        [TestCase("EmberSpear","SpitRoast")]
        public void FireWeaponChecksActualHitAndRespectsSettings(string blueprint,string expected)
        {
            using var f = new MeleeFixture();
            var mode = SpellFxSettings.Mode;
            var weapon = f.EquipWeapon(blueprint);
            var attributes = weapon.GetPart<MeleeWeaponPart>().Attributes;
            try
            {
                foreach (string tag in new[] {"Thrown","Melee"})
                {
                    var damage = new Damage(1);
                    damage.AddAttributes(tag+" "+attributes);
                    var hand = tag=="Melee" ? weapon : null;
                    SpellFxSettings.Mode = SpellFxMode.Reduced;
                    Assert.AreEqual(expected,DeathArt.Ignition(DeathStyle.Burn,damage,hand,null).ToString());
                    SpellFxSettings.Mode = SpellFxMode.Off;
                    Assert.AreEqual(FireFinish.None,DeathArt.Ignition(DeathStyle.Burn,damage,hand,null));
                }
            }
            finally { SpellFxSettings.Mode = mode; }
        }

        [Test]
        public void ElevenFireDeathsHaveDifferentMotionAndStableRemainsForReplacementSprites()
        {
            var animal = DeathTestAnimal(1);
            var replacement = DeathTestAnimal(2);
            var plane = new GameObject("Burn",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art = new DeathArt(plane);
                var motions = new List<HashSet<int>>();
                var remains = new HashSet<string>();
                var choices = new DeathVariants(77);
                var baseline = new DeathVariants(77);
                foreach (FireFinish finish in System.Enum.GetValues(typeof(FireFinish)))
                {
                    if (finish==FireFinish.None) continue;
                    Assert.True(art.Prepare(animal,true,DeathStyle.Burn,-1,0,choices:choices,fire:finish));
                    string pose = art.RestingPixels();
                    Assert.NotNull(DeathArt.RestingFrame(pose),finish.ToString());
                    Assert.True(remains.Add(pose),finish.ToString());
                    var shape = DeathSilhouettes(art,plane);
                    foreach (var other in motions) Assert.False(other.SetEquals(shape),finish.ToString());
                    motions.Add(shape);
                    Assert.True(art.Prepare(replacement,true,DeathStyle.Burn,-1,0,fire:finish));
                    Assert.True(shape.SetEquals(DeathSilhouettes(art,plane)),finish.ToString());
                    Assert.AreEqual(pose,art.RestingPixels(),finish.ToString());
                    Assert.True(art.Prepare(animal,false,DeathStyle.Burn,1,0,choices:choices));
                    Assert.AreEqual(baseline.Next(DeathStyle.Burn),art.Variant);
                    Assert.AreEqual(1.64f,art.Duration);
                }
                Assert.AreEqual(11,motions.Count);
            }
            finally
            {
                Object.DestroyImmediate(plane.gameObject);
                Object.DestroyImmediate(animal.texture);
                Object.DestroyImmediate(animal);
                Object.DestroyImmediate(replacement.texture);
                Object.DestroyImmediate(replacement);
            }
        }
    }
}

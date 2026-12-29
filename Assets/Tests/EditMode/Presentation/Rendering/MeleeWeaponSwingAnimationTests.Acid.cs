using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [Test]
        public void CorrosionAndDirectAcidShareTenDeathsAndLeaveDistinctCorpses()
        {
            using var f = new MeleeFixture();
            var previous = CorpsePart.Factory;
            var names = new HashSet<string>();
            var remains = new HashSet<string>();
            var motions = new List<HashSet<int>>();
            try
            {
                CorpsePart.Factory = f.Factory;
                for (int i = 0; i < 10; ++i)
                {
                    var target = f.SpawnResident();
                    target.SetTag("NoXP");
                    target.GetStat("Hitpoints").BaseValue = 1;
                    var spawner = target.GetPart<CorpsePart>();
                    spawner.CorpseChance = 100;
                    if (i % 2 == 0)
                    {
                        Assert.True(target.ApplyEffect(new AcidicEffect()));
                        Assert.Null(FallingBody(f));
                        var turn = GameEvent.New("BeginTakeAction");
                        turn.SetParameter("Zone", (object)f.Zone);
                        target.FireEventAndRelease(turn);
                    }
                    else CombatSystem.ApplyDamage(target, 10, "Acid", null, f.Zone);

                    Assert.Null(f.Zone.GetEntityCell(target));
                    var corpse = spawner.CreatedCorpse;
                    Assert.NotNull(corpse);
                    string pose = corpse.GetProperty(DeathArt.RestKey);
                    Assert.NotNull(DeathArt.RestingFrame(pose));
                    Assert.True(remains.Add(pose), "Repeated acid remains");
                    int tick = WorldClock.CurrentTick;
                    f.Tick(0);
                    var plane = FallingBody(f);
                    Assert.NotNull(plane);
                    Assert.True(names.Add(plane.sprite.texture.name), "Repeated " + plane.sprite.texture.name);
                    Assert.Zero(GroundCount(f, "Fallen body"));
                    // Compare the actual resident's occupied pixels over time.
                    // A different tint or a different puddle alone cannot pass.
                    var motion = new HashSet<int>();
                    for (int step = 0; step < 5; ++step)
                    {
                        f.Tick(.2f);
                        var frame = plane.sprite.texture.GetPixels32();
                        int before = motion.Count;
                        for (int p = 0; p < frame.Length; ++p)
                            if (frame[p].a >= 128) motion.Add(step * frame.Length + p);
                        Assert.Greater(motion.Count, before, "Empty acid frame");
                    }
                    foreach (var other in motions)
                        Assert.False(other.SetEquals(motion), "Repeated acid motion");
                    motions.Add(motion);
                    f.Tick(3f);
                    Assert.Null(FallingBody(f));
                    Assert.AreEqual(1, GroundCount(f, "Fallen body"));
                    Assert.AreEqual(tick, WorldClock.CurrentTick);
                    Assert.AreEqual(pose, corpse.GetProperty(DeathArt.RestKey));
                    Assert.True(f.Zone.RemoveEntity(corpse));
                }
                for (int i = 0; i < 10; ++i) CollectionAssert.Contains(names, $"Falling body Dissolve {i}");
            }
            finally { CorpsePart.Factory = previous; }
        }

        [Test]
        public void AcidSprayWaitsForTheProjectileAndStartsBeforeTheBurst()
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.GetStat("Hitpoints").BaseValue = 1;
            target.SetIntProperty("DeathAnimationTake", 10);
            var cell = f.Zone.GetEntityCell(target);
            var fx = f.Renderer.WorldFx;
            Assert.True(new Corrosion_AcidSpray().OnCommand(new SkillEventContext
            {
                Attacker = f.Player, Zone = f.Zone, DirectionX = 1, Rng = new System.Random(42)
            }));
            Assert.Null(f.Zone.GetEntityCell(target));
            fx.Update(0);
            // Adjacent target. The projectile enters the first cell at release.
            var spell = SpellFxCatalog.GetOrFallback(nameof(Corrosion_AcidSpray));
            float release = spell.CastDuration + spell.ChargeDuration;
            float speed = SpellFxSettings.AnimationSpeed;
            fx.Update((release - .001f) / speed);
            f.Actors.ResolveSpellImpacts();
            Assert.True(f.Actors.WaitingForVisibleContact(target, cell));
            fx.Update(.002f / speed);
            f.Actors.ResolveSpellImpacts();
            Assert.True(fx.LastPlayback.BeforeContact);
            Assert.False(f.Actors.WaitingForVisibleContact(target, cell));
            var plane = FallingBody(f);
            Assert.NotNull(plane);
            Assert.AreEqual("Falling body Dissolve 9", plane.sprite.texture.name);
            Assert.Greater(plane.sortingOrder, SpriteSpellFxRenderer.EffectSortingOrder);
        }

        [Test]
        public void AcidicDaggerKillsWithAcidOnTheInitialStrike()
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.GetStat("Hitpoints").BaseValue = 1;
            target.SetIntProperty("DeathAnimationTake", 4);
            var dagger = f.EquipWeapon("AcidicDagger").GetPart<MeleeWeaponPart>();
            dagger.HitBonus = 40;
            dagger.PenBonus = 8;
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, target, f.Zone, new System.Random(6)));
            Assert.Null(f.Zone.GetEntityCell(target));
            for (int i = 0; i < 60 && !FallingBody(f); ++i) f.Tick(1f / 60);
            Assert.NotNull(FallingBody(f));
            Assert.AreEqual("Falling body Dissolve 3", FallingBody(f).sprite.texture.name);
        }

        [TestCase(-1, 0)]
        [TestCase(1, 0)]
        [TestCase(-1, 0x990014)]
        [TestCase(1, 0x990014)]
        public void DirectedAcidTakesSaveUnclippedAnimalRemainsWithoutAdvancingTheShuffle(int direction, int blood)
        {
            var plane = new GameObject("Acid", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var animal = DeathTestAnimal(2);
            var choices = new DeathVariants(351);
            var control = new DeathVariants(351);
            try
            {
                using var art = new DeathArt(plane);
                for (int take = 1; take <= 10; ++take)
                {
                    Assert.True(art.Prepare(animal, direction < 0, DeathStyle.Dissolve, direction, blood,
                        choices: choices, loreTake: take));
                    Assert.AreEqual(take - 1, art.Variant);
                    Assert.True(art.StartsOnContact);
                    string pose = art.RestingPixels();
                    var stored = DeathArt.RestingFrame(pose);
                    Assert.NotNull(stored);
                    art.Paint(art.Duration);
                    var final = plane.sprite.texture.GetPixels32();
                    Assert.AreEqual(System.Array.FindAll(final, p => p.a >= 128).Length,
                        System.Array.FindAll(stored, p => p.a >= 128).Length, "Clipped acid remains " + take);
                    Assert.AreEqual(control.Next(DeathStyle.Dissolve), choices.Next(DeathStyle.Dissolve));
                }
            }
            finally
            {
                Object.DestroyImmediate(plane.gameObject);
                Object.DestroyImmediate(animal.texture);
                Object.DestroyImmediate(animal);
            }
        }
    }
}

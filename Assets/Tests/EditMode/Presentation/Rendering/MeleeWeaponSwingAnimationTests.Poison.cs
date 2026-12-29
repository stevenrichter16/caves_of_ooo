using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [Test]
        public void PoisonAndLingeringGasShareTenDeathsAndSettleWithoutFurtherTurns()
        {
            using var f = new MeleeFixture();
            var previous = CorpsePart.Factory;
            var names = new HashSet<string>();
            var remains = new HashSet<string>();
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
                    // Alternate a weapon dose with a cloud that has already dispersed.
                    Effect dose = i % 2 == 0
                        ? new PoisonedEffect(3, "1d1", new System.Random(19)) { DamageSource = f.Player }
                        : new PoisonedByGasEffect { Duration = 3, DamagePerTurn = 1 };
                    Assert.True(target.ApplyEffect(dose, i % 2 == 0 ? f.Player : null, f.Zone));
                    Assert.Null(FallingBody(f));
                    var turn = GameEvent.New("BeginTakeAction");
                    turn.SetParameter("Zone", (object)f.Zone);
                    try { target.FireEvent(turn); }
                    finally { turn.Release(); }

                    Assert.Null(f.Zone.GetEntityCell(target), dose.DisplayName);
                    var corpse = spawner.CreatedCorpse;
                    Assert.NotNull(corpse);
                    string pose = corpse.GetProperty(DeathArt.RestKey);
                    Assert.NotNull(DeathArt.RestingFrame(pose));
                    Assert.True(remains.Add(pose), "Reused poison remains");
                    int tick = WorldClock.CurrentTick;
                    f.Tick(.01f);
                    var plane = FallingBody(f);
                    Assert.NotNull(plane, dose.DisplayName);
                    Assert.True(names.Add(plane.sprite.texture.name), "Repeated " + plane.sprite.texture.name);
                    Assert.Zero(GroundCount(f, "Fallen body"));
                    f.Tick(2.51f);
                    Assert.Null(FallingBody(f));
                    Assert.AreEqual(1, GroundCount(f, "Fallen body"));
                    Assert.AreEqual(pose, corpse.GetProperty(DeathArt.RestKey));
                    Assert.AreEqual(tick, WorldClock.CurrentTick);
                    Assert.True(f.Zone.RemoveEntity(corpse));
                }
                for (int i = 0; i < 10; ++i) CollectionAssert.Contains(names, $"Falling body Poison {i}");
            }
            finally { CorpsePart.Factory = previous; }
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void DirectedPoisonReplaysOnReplacementSpritesWithoutAdvancingTheShuffle(int direction)
        {
            var plane = new GameObject("Poison", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var regular = DeathTestAnimal(1);
            var twice = DeathTestAnimal(2);
            var choices = new DeathVariants(172);
            var control = new DeathVariants(172);
            try
            {
                using var art = new DeathArt(plane);
                for (int take = 1; take <= 10; ++take)
                {
                    bool Prepare(Sprite source) => art.Prepare(source, direction < 0, DeathStyle.Poison,
                        direction, 0, choices: choices, loreTake: take);
                    Assert.True(Prepare(regular));
                    Assert.AreEqual(take - 1, art.Variant);
                    string pose = art.RestingPixels();
                    art.Paint(art.Duration * .42f);
                    var middle = plane.sprite.texture.GetPixels32();
                    art.Paint(art.Duration);
                    var final = plane.sprite.texture.GetPixels32();
                    var stored = DeathArt.RestingFrame(pose);
                    Assert.NotNull(stored);
                    Assert.AreEqual(System.Array.FindAll(final, p => p.a >= 128).Length,
                        System.Array.FindAll(stored, p => p.a >= 128).Length, "Clipped poison remains " + take);

                    // The same renderer can host an unrelated death between two uses.
                    Assert.True(art.Prepare(regular, false, DeathStyle.Burn, 1, 0, loreTake: 5,
                        fire: FireFinish.SlowWick, humanFire: true));
                    Assert.True(art.IsAshSweep);
                    art.Paint(.21f);
                    Assert.True(Prepare(twice));
                    Assert.False(art.IsAshSweep);
                    art.Paint(art.Duration * .42f);
                    CollectionAssert.AreEqual(middle, plane.sprite.texture.GetPixels32(), "Pose changed " + take);
                    Assert.AreEqual(pose, art.RestingPixels());
                    Assert.AreEqual(control.Next(DeathStyle.Poison), choices.Next(DeathStyle.Poison));
                }
            }
            finally
            {
                Object.DestroyImmediate(plane.gameObject);
                Object.DestroyImmediate(regular.texture);
                Object.DestroyImmediate(regular);
                Object.DestroyImmediate(twice.texture);
                Object.DestroyImmediate(twice);
            }
        }
    }
}

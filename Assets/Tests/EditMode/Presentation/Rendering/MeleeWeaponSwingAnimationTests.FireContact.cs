using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [Test]
        public void AshSweepStartsOnTheBeamBeforeTheImpactBurst()
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.SetIntProperty("DeathAnimationTake", (int)PyreTake.AshSweep);
            target.GetStat("Hitpoints").BaseValue = 1;
            var cell = f.Zone.GetEntityCell(target);
            var fx = f.Renderer.WorldFx;
            Assert.True(new Pyromancy_EmberVein().OnCommand(new SkillEventContext
            {
                Attacker = f.Player, Zone = f.Zone, SourceCell = f.Zone.GetEntityCell(f.Player),
                DirectionX = 1, Rng = new System.Random(42)
            }));
            fx.Update(0);
            var spell = SpellFxCatalog.GetOrFallback(nameof(Pyromancy_EmberVein));
            float release = spell.CastDuration + spell.ChargeDuration;
            float speed = SpellFxSettings.AnimationSpeed;
            fx.Update((release - .001f) / speed);
            f.Actors.ResolveSpellImpacts();
            Assert.True(f.Actors.WaitingForVisibleContact(target, cell));
            Assert.False(HasIgnition(FallingBody(f)));
            fx.Update(.002f / speed);
            f.Actors.ResolveSpellImpacts();
            Assert.True(fx.LastPlayback.BeforeContact, "The later burst should still be pending");
            Assert.False(f.Actors.WaitingForVisibleContact(target, cell));
            Assert.True(HasIgnition(FallingBody(f)));
        }

        [TestCase("impact")]
        [TestCase("ash")]
        [TestCase("cancelled")]
        [TestCase("dropped")]
        public void FatalEmberTracksProjectileContactOrReleasesWhenLost(string end)
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            var take = end == "ash" ? PyreTake.AshSweep : PyreTake.Source;
            target.SetIntProperty("DeathAnimationTake", (int)take);
            target.GetStat("Hitpoints").BaseValue = 1;
            var cell = f.Zone.GetEntityCell(target);
            var fx = f.Renderer.WorldFx;
            float speed = SpellFxSettings.AnimationSpeed;
            try
            {
                SpellFxSettings.AnimationSpeed = .25f;
                Assert.True(new Pyromancy_EmberSpit().OnCommand(new SkillEventContext
                {
                    Attacker = f.Player, Zone = f.Zone, DirectionX = 1, Rng = new System.Random(42)
                }));
                Assert.IsNull(f.Zone.GetEntityCell(target));
                if (end == "dropped") SpellFxBus.Clear();
                else
                {
                    // Actors update before the coordinator admits queued casts.
                    f.Tick(.1f);
                    Assert.True(f.Actors.WaitingForVisibleContact(target, cell));
                    fx.Update(0);
                    float contact = fx.LastPlayback.ContactSeconds;
                    Assert.Greater(contact, 0);
                    fx.Update(contact * 2);
                    f.Tick(contact * 2);
                    f.Actors.ResolveSpellImpacts();
                    Assert.True(f.Actors.WaitingForVisibleContact(target, cell));
                    if (end == "ash") Assert.False(HasIgnition(FallingBody(f)));
                    if (end == "cancelled") fx.CancelAll();
                    else fx.Update(contact * 2.1f);
                }
                if (end == "ash")
                {
                    // On the impact frame the actor update has already run.
                    f.Frame();
                    var plane = FallingBody(f);
                    Assert.True(HasIgnition(plane));
                    Assert.Greater(plane.sortingOrder, SpriteSpellFxRenderer.EffectSortingOrder);
                    Assert.AreEqual("Falling body AshSweep", plane.sprite.texture.name);
                }
                else
                {
                    f.Tick(.02f);
                    Assert.AreEqual("Falling body LastBreath", FallingBody(f).sprite.texture.name);
                }
                Assert.False(f.Actors.WaitingForVisibleContact(target, cell));
                f.Tick(2.2f);
                Assert.Null(FallingBody(f));
            }
            finally
            {
                SpellFxSettings.AnimationSpeed = speed;
                SpellFxBus.Clear();
            }
        }
    }
}

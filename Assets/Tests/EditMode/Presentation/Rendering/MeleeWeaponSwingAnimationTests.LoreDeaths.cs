using System.Collections.Generic;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase("BloomedWarden", DeathStyle.BloomWarden)]
        [TestCase("BloomedHound", DeathStyle.BloomHound)]
        public void BloomReadsLiveInfectionAndCureBeforeTheBodyIsRemoved(string id, object expected)
        {
            using var f = new MeleeFixture();
            var target = f.Factory.CreateEntity(id);
            Assert.True(target.HasEffect<BloomedEffect>());
            var sword = f.Factory.CreateEntity("LongSword");
            Assert.AreEqual(expected, DeathArt.Choose(target, null, sword, null));
            Assert.AreEqual(expected, DeathArt.Choose(target, null, null, null));
            Assert.True(target.RemoveEffect<BloomedEffect>());
            Assert.AreEqual(DeathStyle.Slash, DeathArt.Choose(target, null, sword, null));
            Assert.AreEqual(id == "BloomedWarden", AnimatedEntityRenderer.CanUnravel(target, DeathStyle.Slash));
        }

        [TestCase("Heat", DeathStyle.Burn)]
        [TestCase("Acid", DeathStyle.Dissolve)]
        [TestCase("Cold", DeathStyle.Freeze)]
        [TestCase("Electric", DeathStyle.Shock)]
        public void InfectedHostsRetainElementalDeaths(string attribute, object expected)
        {
            using var f = new MeleeFixture();
            var hit = new Damage(200);
            hit.AddAttribute(attribute);
            foreach (var id in new[] { "BloomedHound", "BloomedWarden" })
            {
                var target = f.Factory.CreateEntity(id);
                var style = DeathArt.Choose(target, hit, null, null);
                Assert.AreEqual(expected, style);
                Assert.False(AnimatedEntityRenderer.CanUnravel(target, style));
            }
        }

        [Test]
        public void NewBodiesChooseByAnatomyAndDoNotNeedSpeciesArtwork()
        {
            using var f = new MeleeFixture();
            var actor = f.SpawnResident();
            Assert.True(AnimatedEntityRenderer.CanUnravel(actor, DeathStyle.Stab));
            actor.SetTag("Bloodless");
            Assert.False(AnimatedEntityRenderer.CanUnravel(actor, DeathStyle.Stab));
            actor.Tags.Remove("Bloodless");
            Assert.True(actor.ApplyEffect(new BloomedEffect()));
            Assert.AreEqual(DeathStyle.BloomWarden, DeathArt.Choose(actor, null, null, null));
            actor.Properties["Anatomy"] = "Quadruped";
            Assert.AreEqual(DeathStyle.BloomHound, DeathArt.Choose(actor, null, null, null));
            Assert.False(AnimatedEntityRenderer.CanUnravel(actor, DeathStyle.Stab));
        }

        [Test]
        public void RareKnotsLeaveTheNextPhysicalVariationIntact()
        {
            var source = DeathTestAnimal(1);
            var view = new GameObject("Lore", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art = new DeathArt(view);
                var choices = new DeathVariants(42);
                var ordinary = new DeathVariants(42);
                var knots = new HashSet<int>();
                int last = 0, count = 0;
                for (int kill = 1; kill <= 60; ++kill)
                {
                    Assert.False(art.Prepare(null, false, DeathStyle.Slash, 1, 0,
                        choices: choices, canUnravel: true));
                    Assert.True(art.Prepare(source, false, DeathStyle.Slash, 1, 0,
                        choices: choices, canUnravel: true));
                    if (art.Style == DeathStyle.LastKnot)
                    {
                        Assert.That(kill - last, Is.InRange(last == 0 ? 1 : 4, 6));
                        last = kill;
                        ++count;
                        Assert.True(knots.Add(art.Variant));
                        if (knots.Count == 3) knots.Clear();
                    }
                    else
                    {
                        Assert.AreEqual(DeathStyle.Slash, art.Style);
                        Assert.AreEqual(ordinary.Next(DeathStyle.Slash), art.Variant);
                    }
                }
                Assert.That(count, Is.InRange(10, 15));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(source.texture);
                Object.DestroyImmediate(source);
            }
        }

        [TestCase("SoddenPassageGuard", "LastKnot")]
        [TestCase("BloomedWarden", "BloomWarden")]
        [TestCase("BloomedHound", "BloomHound")]
        public void LoreDeathsPlayAllThreeAndTheirCorpsesSurviveSaveLoad(string id, string style)
        {
            using var f = new MeleeFixture();
            using var gases = new MortalGasScope();
            var previousZone = SettlementRuntime.ActiveZone;
            var previous = CorpsePart.Factory;
            var names = new HashSet<string>();
            var remains = new HashSet<string>();
            try
            {
                SettlementRuntime.ActiveZone = f.Zone;
                CorpsePart.Factory = f.Factory;
                for (int i = 0; i < 3; ++i)
                {
                    var foe = f.Factory.CreateEntity(id);
                    foe.SetTag("NoXP");
                    var part = foe.GetPart<CorpsePart>();
                    part.CorpseBlueprint = "CreatureCorpse";
                    part.CorpseChance = 100;
                    Assert.True(f.Zone.AddEntity(foe, 9, 9));
                    f.Renderer.MarkCellDirty(9, 9, "lore");
                    f.Frame();
                    CombatSystem.HandleDeath(foe, null, f.Zone);
                    f.Tick(.02f);
                    var view = FallingBody(f);
                    Assert.NotNull(view);
                    Assert.True(names.Add(view.sprite.texture.name));
                    var corpse = part.CreatedCorpse;
                    Assert.NotNull(corpse);
                    string pose = corpse.GetProperty(DeathArt.RestKey);
                    Assert.True(remains.Add(pose));

                    using var stream = new MemoryStream();
                    var writer = new SaveWriter(stream);
                    writer.WriteEntityReference(corpse);
                    writer.WriteQueuedEntityBodies();
                    stream.Position = 0;
                    var reader = new SaveReader(stream, f.Factory);
                    var copy = reader.ReadEntityReference();
                    reader.ReadEntityBodies();
                    Assert.AreEqual(pose, copy.GetProperty(DeathArt.RestKey));
                    Assert.NotNull(DeathArt.RestingFrame(pose));
                    f.Tick(.85f);
                    Assert.NotNull(FallingBody(f));
                    f.Tick(.86f);
                    Assert.Null(FallingBody(f));
                    Assert.AreEqual(1, GroundCount(f, "Fallen body"));
                    var clouds = f.Zone.GetReadOnlyEntitiesWithPart<GasPoolPart>();
                    Assert.AreEqual(style == "LastKnot" ? 0 : 1, clouds.Count);
                    if (clouds.Count > 0)
                    {
                        Assert.AreEqual("bloom-spores", clouds[0].GetPart<GasPoolPart>().GasId);
                        Assert.True(f.Zone.RemoveEntity(clouds[0]));
                    }
                    Assert.True(f.Zone.RemoveEntity(corpse));
                }
                for (int i = 0; i < 3; i++)
                    CollectionAssert.Contains(names, $"Falling body {style} {i}");
            }
            finally
            {
                CorpsePart.Factory = previous;
                SettlementRuntime.ActiveZone = previousZone;
            }
        }
    }
}

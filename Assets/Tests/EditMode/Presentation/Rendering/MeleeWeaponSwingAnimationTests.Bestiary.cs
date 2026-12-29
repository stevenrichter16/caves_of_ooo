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
        static IEnumerable<TestCaseData> BestiaryFamilies()
        {
            yield return new TestCaseData("MarlbackScrabbler", DeathStyle.Shale);
            yield return new TestCaseData("PrickleBrowGecko", DeathStyle.Spines);
            yield return new TestCaseData("SimaSteward", DeathStyle.SeedFlight);
            yield return new TestCaseData("GroveLanternMoth", DeathStyle.LanternDust);
            yield return new TestCaseData("GlasspaneFrog", DeathStyle.GlassHeart);
            yield return new TestCaseData("MawToad", DeathStyle.GreatMaw);
            yield return new TestCaseData("CanopyStrangler", DeathStyle.Constrict);
            yield return new TestCaseData("StoneGolem", DeathStyle.Masonry);
            yield return new TestCaseData("DuneLurker", DeathStyle.Burrow);
            yield return new TestCaseData("VaultSentinel", DeathStyle.WardIron);
        }

        [TestCaseSource(nameof(BestiaryFamilies))]
        public void BestiaryDefaultsFollowLiveStatusAndCanBeReassigned(string id, object family)
        {
            using var f = new MeleeFixture();
            var creature = f.Factory.CreateEntity(id);
            var blade = f.Factory.CreateEntity("LongSword");
            Assert.AreEqual(family, DeathArt.Choose(creature, null, blade, null));
            Assert.AreEqual(family, DeathArt.Choose(creature, null, null, null));
            Assert.False(AnimatedEntityRenderer.CanUnravel(creature, (DeathStyle)family));
            creature.Properties["DeathAnimation"] = "Default";
            Assert.AreEqual(DeathStyle.Slash, DeathArt.Choose(creature, null, blade, null));

            var wearer = f.SpawnResident();
            wearer.Properties["DeathAnimation"] = family.ToString();
            Assert.AreEqual(family, DeathArt.Choose(wearer, null, blade, null));
            Assert.True(wearer.ApplyEffect(new BloomedEffect()));
            Assert.AreEqual(DeathStyle.BloomWarden, DeathArt.Choose(wearer, null, blade, null));
            Assert.True(wearer.RemoveEffect<BloomedEffect>());
            Assert.AreEqual(family, DeathArt.Choose(wearer, null, blade, null));
            foreach (var (element, style) in new[] { ("Heat", DeathStyle.Burn), ("Cold", DeathStyle.Freeze),
                         ("Acid", DeathStyle.Dissolve), ("Electric", DeathStyle.Shock) })
            {
                var hit = new Damage(60);
                hit.AddAttribute(element);
                Assert.AreEqual(style, DeathArt.Choose(wearer, hit, blade, null));
            }
        }

        [TestCaseSource(nameof(BestiaryFamilies))]
        public void EveryBestiaryTakeCanPlayOnAnUnrelatedActorAndLeaveItsOwnCorpse(string id, object family)
        {
            using var f = new MeleeFixture();
            var previous = CorpsePart.Factory;
            var remains = new HashSet<string>();
            try
            {
                CorpsePart.Factory = f.Factory;
                foreach (int take in new[] { 2, 3, 1 })
                {
                    var actor = f.SpawnResident();
                    Assert.AreNotEqual(id, actor.BlueprintName);
                    actor.Properties["DeathAnimation"] = family.ToString();
                    actor.SetIntProperty("DeathAnimationTake", take);
                    var part = actor.GetPart<CorpsePart>();
                    part.CorpseChance = 100;
                    part.CorpseBlueprint = "CreatureCorpse";
                    CombatSystem.HandleDeath(actor, null, f.Zone);
                    f.Tick(.02f);
                    var view = FallingBody(f);
                    Assert.NotNull(view);
                    Assert.AreEqual($"Falling body {family} {take - 1}", view.sprite.texture.name);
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

                    f.Tick(.8f);
                    Assert.NotNull(FallingBody(f));
                    f.Tick(.9f);
                    Assert.Null(FallingBody(f));
                    Assert.AreEqual(1, GroundCount(f, "Fallen body"));
                    Assert.True(f.Zone.RemoveEntity(corpse));
                    f.Tick(.01f);
                }
            }
            finally { CorpsePart.Factory = previous; }
        }

        // Odd widths have a real center pixel. Verify both directions at
        // handoff so a replacement body never jumps sideways or loses a row.
        [TestCase(9, 21)]
        [TestCase(22, 7)]
        [TestCase(5, 4)]
        public void BorrowedDeathsStartWithTheWearersOwnPixels(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var source = new Color32[width * height];
            for (int i = 0; i < source.Length; i++)
                source[i] = new Color32((byte)i, (byte)(i * 9), 173, 255);
            texture.SetPixels32(source);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.33f, 0), 16);
            var view = new GameObject("Replacement", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art = new DeathArt(view);
                foreach (var example in BestiaryFamilies())
                foreach (int facing in new[] { -1, 1 })
                {
                    var style = (DeathStyle)example.Arguments[1];
                    Assert.True(art.Prepare(sprite, facing < 0, style, facing, 0));
                    art.Paint(0);
                    var frame = view.sprite.texture.GetPixels32();
                    int y0 = Mathf.RoundToInt(view.sprite.pivot.y);
                    int x0 = Mathf.RoundToInt(view.sprite.pivot.x) - width / 2;
                    for (int y = 0; y < height; ++y)
                    for (int x = 0; x < width; ++x)
                    {
                        int index = (y + y0) * view.sprite.texture.width + x0 + x;
                        Assert.AreEqual(source[y * width + (facing > 0 ? x : width - x - 1)], frame[index]);
                    }
                    if (style == DeathStyle.GlassHeart)
                    {
                        art.Paint(.385f);
                        var swollen = view.sprite.texture.GetPixels32();
                        int label = (y0 + 27) * view.sprite.texture.width;
                        for (int i = label; i < swollen.Length; i++)
                            Assert.Zero(swollen[i].a, "Expansion reached the damage number");
                    }
                    for (int variant = 0; variant < 3; variant++)
                    {
                        Assert.True(art.Prepare(sprite, facing < 0, style, facing, 0, variant));
                        Assert.NotNull(DeathArt.RestingFrame(art.RestingPixels()), $"{style} {variant}");
                    }
                }
                CollectionAssert.AreEqual(source, texture.GetPixels32());
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void PinningAnIndividualTakeDoesNotSpendTheNextShuffledChoice()
        {
            var sprite = DeathTestAnimal(1);
            var output = new GameObject("Borrowed pose", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art = new DeathArt(output);
                var choices = new DeathVariants(11);
                var control = new DeathVariants(11);
                for (int i = 0; i < 9; ++i)
                {
                    const DeathStyle style = DeathStyle.WardIron;
                    Assert.True(art.Prepare(sprite, true, style, -1, 0, choices: choices, loreTake: 2));
                    Assert.AreEqual(1, art.Variant);
                    Assert.True(art.Prepare(sprite, false, style, 1, 0, choices: choices, loreTake: 99));
                    Assert.AreEqual(control.Next(style), art.Variant);
                    Assert.True(art.Prepare(sprite, true, DeathStyle.Burn, -1, 0, choices: choices, loreTake: 2));
                    Assert.AreEqual(control.Next(DeathStyle.Burn), art.Variant);
                }
            }
            finally
            {
                Object.DestroyImmediate(output.gameObject);
                Object.DestroyImmediate(sprite.texture);
                Object.DestroyImmediate(sprite);
            }
        }
    }
}

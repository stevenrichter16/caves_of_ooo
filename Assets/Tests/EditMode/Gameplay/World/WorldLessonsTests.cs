using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using CavesOfOoo.Storylets;
using CavesOfOoo.Tests.TestSupport;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S5-S6: what the world showed the player
    /// is written down once, kept across saves, and never announced early.</summary>
    public class WorldLessonsTests
    {
        Entity oldPlayer;
        [SetUp] public void SetUp()
        {
            SpellCastFixture.Reset(); Diag.ResetAll(); oldPlayer = StoryletPart.LocalPlayer;
            LiquidRegistry.ResetForTests();
            LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,
                "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText).ToList());
            TileReactionSystem.ResetForTests(); TileReactionSystem.Initialize(Reactions);
            BrewRuleRegistry.ResetForTests();
            BrewRuleRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Alchemy/BrewRules.json")));
        }
        [TearDown] public void TearDown()
        {
            StoryletPart.LocalPlayer = oldPlayer; TileReactionSystem.ResetForTests(); LiquidRegistry.ResetForTests();
            BrewRuleRegistry.ResetForTests(); ResonanceSystem.ResetForTests(); SpellCastFixture.RestoreRuntime();
        }
        static string Reactions => File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json"));
        static int Noticed => MessageLog.GetMessages().Count(m => m.StartsWith("You notice: "));

        SpellCastFixture Puddle(bool visible = true, string liquid = "water")
        {
            var f = new SpellCastFixture(); StoryletPart.LocalPlayer = f.Actor;
            f.Zone.TileState.WriteCoating(7, 5, liquid, 20); f.Zone.GetCell(7, 5).IsVisible = visible;
            return f;
        }
        static void Charge(SpellCastFixture f)
        { ZoneTileStateSystem.AddCharge(f.Zone, 7, 5, 1, f.Actor); ZoneTileStateSystem.ResolveAfterAbility(f.Zone, f.Actor); }

        [Test] public void AReactionThePlayerSees_IsNoticedOnce_AndKept()
        {
            var f = Puddle(); Assert.IsEmpty(WorldLessons.Read(f.Actor));
            Charge(f); Assert.AreEqual(1, Noticed); Assert.AreEqual(1, WorldLessons.Read(f.Actor).Count);
            Charge(f); Assert.AreEqual(1, Noticed); Assert.AreEqual(1, WorldLessons.Read(f.Actor).Count);
        }
        [Test] public void AReactionOutOfSight_TeachesNothing()
        { var f = Puddle(false); Charge(f); Assert.AreEqual(0, Noticed); Assert.IsEmpty(WorldLessons.Read(f.Actor)); }

        [TestCase("elsewhere")] [TestCase("dead")] [TestCase("nobody")] [TestCase("not-player")]
        public void NobodyLearnsWithoutBeingThere(string why)
        {
            var f = Puddle();
            if (why == "elsewhere") { StoryletPart.LocalPlayer = new SpellCastFixture().Actor; }
            if (why == "dead") f.Actor.GetStat("Hitpoints").BaseValue = 0;
            if (why == "nobody") StoryletPart.LocalPlayer = null;
            if (why == "not-player") StoryletPart.LocalPlayer = f.Creature("bystander", 3, 3);
            Assert.DoesNotThrow(() => Charge(f));
            Assert.AreEqual(0, Noticed); Assert.IsEmpty(WorldLessons.Read(f.Actor));
        }
        [Test] public void OilLitByHeatOrByEmbers_IsOneLesson()
        {
            var f = Puddle(liquid: "oil"); ZoneTileStateSystem.ApplyFireToTile(f.Zone, 7, 5, f.Actor); ZoneTileStateSystem.ResolveAfterAbility(f.Zone, f.Actor);
            f.Zone.TileState.WriteCoating(7, 5, "oil", 20); f.Zone.TileState.WriteResidue(7, 5, "embers", 3);
            ZoneTileStateSystem.ResolveAfterAbility(f.Zone, f.Actor);
            Assert.AreEqual(1, Noticed); Assert.AreEqual(1, WorldLessons.Read(f.Actor).Count);
        }
        [Test] public void EveryShippedReactionHasALesson_AndNoneNamesASpellOrButton()
        {
            Assert.GreaterOrEqual(TileReactionSystem.All.Count, 7);
            foreach (var r in TileReactionSystem.All)
            {
                Assert.IsNotEmpty(r.Lesson, r.ID); Assert.IsNotEmpty(r.LessonText, r.ID); Assert.LessOrEqual(r.LessonText.Length, 110, r.ID);
                Assert.False(System.Text.RegularExpressions.Regex.IsMatch(r.LessonText, "cast|spell|press|bolt", System.Text.RegularExpressions.RegexOptions.IgnoreCase), r.ID);
            }
            foreach (var same in TileReactionSystem.All.GroupBy(r => r.Lesson))
                Assert.AreEqual(1, same.Select(r => r.LessonText).Distinct().Count(), same.Key);
        }
        [Test] public void LessonsAndBrewsSurviveASave()
        {
            var f = Puddle(); Charge(f);
            var brews = new BrewKnowledgePart(); f.Actor.AddPart(brews); brews.Discover("brew_frost"); brews.Discover("brew_burning");
            var before = WorldLessons.Read(f.Actor); Assert.AreEqual(3, before.Count);
            var loaded = PartRoundTripHelper.RoundTripEntity(f.Actor);
            Assert.True(loaded.GetPart<BrewKnowledgePart>().Knows("BREW_FROST"));
            Assert.False(loaded.GetPart<BrewKnowledgePart>().Knows("brew_acid"));
            Assert.False(loaded.GetPart<BrewKnowledgePart>().Discover("brew_burning"), "A known rule must not be announced again after loading.");
            CollectionAssert.AreEqual(before, WorldLessons.Read(loaded));
        }
        [Test] public void AnEmptyOrStrangeRecordReadsAsNothing()
        {
            Assert.IsEmpty(WorldLessons.Read(null)); var e = new Entity(); e.Properties[WorldLessons.Prefix + "no-such-lesson"] = "1";
            var brews = new BrewKnowledgePart { DiscoveredRulesRaw = " , ,removed_rule" }; e.AddPart(brews);
            Assert.IsEmpty(WorldLessons.Read(e)); Assert.True(brews.Knows("removed_rule"));
        }
    }
}

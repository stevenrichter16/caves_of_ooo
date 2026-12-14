using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Which fish a basin holds, and the trap that brings it up. The cutlass perch had to be
    /// catchable without making the lake perch uncatchable: the weir at Tine wants lake perch
    /// by name, and every fishable water in the world today is a cascade basin of the Stump.
    /// </summary>
    public sealed class FishSpeciesTests
    {
        EntityFactory factory, oldHarvest;
        TurnManager previousClock;
        Zone zone;
        Entity player;

        [SetUp]
        public void SetUp()
        {
            oldHarvest = HarvestablePart.Factory;
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            HarvestablePart.Factory = factory;
            MessageLog.Clear();
            zone = new Zone("Overworld.3.4.0");
            player = factory.CreateEntity("Player");
            player.ID = "fish-species-player";
            player.GetPart<InventoryPart>().MaxWeight = 400;
            Assert.IsTrue(zone.AddEntity(player, 5, 5));
        }

        [TearDown]
        public void TearDown()
        {
            HarvestablePart.Factory = oldHarvest;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
        }

        /// <summary>A basin of sixteen cells with its north-west corner at (x, y). Returns its anchor.</summary>
        Entity Basin(int x, int y)
        {
            Entity anchor = null;
            for (int dy = 0; dy < 4; dy++)
                for (int dx = 0; dx < 4; dx++)
                {
                    var pool = factory.CreateEntity("SprayPool");
                    Assert.IsTrue(zone.AddEntity(pool, x + dx, y + dy));
                    if (dy == 0 && dx == 0) anchor = pool;
                }
            Assert.IsTrue(FishPond.TryFind(zone, x, y, out var found));
            Assert.AreSame(anchor, found, "the fixture's own anchor is not the pond's");
            return found;
        }

        // ══════════════════ the water decides ══════════════════

        [Test]
        public void TineLessonFindsTheQuartermasterBeforeTheFirstConversationOpensTheRack()
        {
            zone.ZoneID = TineCompositionPlan.ZoneID;
            var counter = factory.CreateEntity("Quartermaster");
            counter.GetPart<ConversationPart>().ConversationID = "Quartermaster_1";
            Assert.True(zone.AddEntity(counter, 6, 5));
            var tile = zone.GetCell(6, 5);
            tile.IsVisible = tile.Explored = true;
            Assert.False(counter.HasPart<RentalDeskPart>());
            var lesson = GuidedLesson.All.Single(entry => entry.Id == GuidedLesson.Fish);
            Assert.That(lesson.Next(player).Direction, Does.Contain("Can I borrow a fishing net?"));
            Assert.AreSame(tile, lesson.Next(player).Target);
            Assert.False(counter.HasPart<RentalDeskPart>(), "Showing directions must not open or stock the rack.");
        }

        [Test]
        public void FishingLessonMarksWaterThatAcceptsTheCastAndExplainsAFullPack()
        {
            Basin(6, 6);
            var water = zone.GetCell(6, 6);
            water.IsVisible = water.Explored = true;
            var pack = player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(factory.CreateEntity("KnotflaxCastNet")));
            var lesson = GuidedLesson.All.Single(entry => entry.Id == GuidedLesson.Fish);
            var ready = lesson.Next(player);
            Assert.That(ready.Direction, Does.Contain("Cast from here"));
            Assert.AreSame(water, ready.Target);
            pack.MaxWeight = pack.GetCarriedWeight();
            Assert.That(lesson.Next(player).Direction, Does.Contain("Make room"));
        }

        [Test]
        public void ABasinAlwaysHoldsTheSameFishHoweverOftenYouAsk()
        {
            var anchor = Basin(10, 10);
            string first = FishSpecies.ForPond(zone, anchor);
            for (int i = 0; i < 20; i++) Assert.AreEqual(first, FishSpecies.ForPond(zone, anchor));
            Assert.That(first, Is.EqualTo(FishSpecies.Cutlass).Or.EqualTo(FishSpecies.Ordinary));
        }

        [Test]
        public void SomeBasinsHoldCutlassPerchAndMostHoldTheOrdinaryFish()
        {
            int cutlass = 0, total = 0;
            for (int y = 2; y < 20; y++)
                for (int x = 2; x < 70; x++)
                {
                    var pool = factory.CreateEntity("SprayPool");
                    Assert.IsTrue(zone.AddEntity(pool, x, y));
                    total++;
                    if (FishSpecies.ForPond(zone, pool) == FishSpecies.Cutlass) cutlass++;
                    Assert.IsTrue(zone.RemoveEntity(pool));
                }
            Assert.Greater(cutlass, 0, "no water anywhere holds a cutlass perch");
            Assert.Less(cutlass, total, "every water holds a cutlass perch; the lake perch is gone");
            Assert.That(cutlass / (double)total, Is.EqualTo(1.0 / FishSpecies.CutlassInEvery).Within(0.12),
                "the deep basins are far off one in " + FishSpecies.CutlassInEvery);
        }

        [Test]
        public void WaterThatIsNoPondHoldsTheOrdinaryFish()
        {
            Assert.AreEqual(FishSpecies.Ordinary, FishSpecies.ForPond(zone, null));
            Assert.AreEqual(FishSpecies.Ordinary, FishSpecies.ForPond(null, null));
        }
    }
}

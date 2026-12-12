using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The ways one catch could stop being one fish. Each test names the bug class it probes
    /// (CLAUDE.md §Adversarial test sweep): state atomicity, a stale selection, the hand, a
    /// malformed command, and what is and is not cold enough. A refusal must leave the pack
    /// exactly as it was -- a half-done freeze would either eat a fish for nothing or hand
    /// out a second one.
    /// </summary>
    public sealed class FishBladeAdversarialTests
    {
        const string Fish = "CutlassPerch", Blade = "FrozenCutlassPerch", Lichen = "FrostLichen";
        EntityFactory factory, oldHarvest;
        TurnManager previousClock;
        Zone zone;
        Entity player, fire;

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
            zone = new Zone("Overworld.11.9.0");
            player = factory.CreateEntity("Player");
            player.ID = "fish-blade-adversary";
            player.GetPart<InventoryPart>().MaxWeight = 400;
            Assert.IsTrue(zone.AddEntity(player, 10, 10));
            fire = factory.CreateEntity("Campfire");
            Assert.IsTrue(zone.AddEntity(fire, 11, 10));
            zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;
            Light(true);
        }

        [TearDown]
        public void TearDown()
        {
            HarvestablePart.Factory = oldHarvest;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
        }

        void Light(bool hot)
        {
            if (fire.GetPart<FuelPart>() is { } fuel) fuel.FuelMass = hot ? Math.Max(10, fuel.MaxFuel / 2) : 0;
            fire.GetPart<ThermalPart>().Temperature = hot ? 450 : 20;
        }
        Entity Carry(string blueprint, int units = 1)
        {
            var item = factory.CreateEntity(blueprint);
            if (units > 1 && item.GetPart<StackerPart>() is { } stack) stack.StackCount = units;
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(item));
            return item;
        }
        int Units(string blueprint) => player.GetPart<InventoryPart>().Objects
            .Where(x => x?.BlueprintName == blueprint).Sum(BarterDeal.Units);
        InventoryAction[] Rows(Entity item, string name) =>
            InventorySystem.GetActions(player, item).Where(row => row.Name == name).ToArray();
        string FreezeCommand(Entity fish) => Rows(fish, "FreezeFishBlade").Single().Command;
        InventoryAction[] FireRows(string name) =>
            WorldInteractionSystem.GatherCellActions(fire, zone.GetEntityCell(fire), player)
                .Where(row => row.Name == name).ToArray();
        bool Act(Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), player, zone).Success;
        Entity Froze(Entity fish) { Assert.IsTrue(Act(fish, FreezeCommand(fish))); return player.GetPart<InventoryPart>().Objects.Single(x => x?.BlueprintName == Blade); }

        // ══════════════════ malformed and misdirected commands ══════════════════

        [TestCase("FreezeFishBlade|")]
        [TestCase("FreezeFishBlade|a")]
        [TestCase("FreezeFishBlade|a|b|c")]
        [TestCase("FreezeFishBlade||")]
        [TestCase("FreezeFishBlade|%zz|%zz")]
        public void AMalformedFreezeSpendsNothing(string command)
        {
            var fish = Carry(Fish); Carry(Lichen);
            Assert.IsFalse(Act(fish, command));
            Assert.AreEqual(1, Units(Fish)); Assert.AreEqual(1, Units(Lichen)); Assert.Zero(Units(Blade));
        }

        [Test]
        public void AFreezeThatNamesTheLichenAsTheFishSpendsNothing()
        {
            var fish = Carry(Fish); var lichen = Carry(Lichen);
            string swapped = "FreezeFishBlade|" + Uri.EscapeDataString(lichen.ID) + "|" + Uri.EscapeDataString(fish.ID);
            Assert.IsFalse(Act(fish, swapped));
            Assert.IsFalse(Act(lichen, swapped));
            Assert.AreEqual(1, Units(Fish)); Assert.AreEqual(1, Units(Lichen)); Assert.Zero(Units(Blade));
        }

        [Test]
        public void AFreezeThatNamesOneFishForBothHalvesSpendsNothing()
        {
            var fish = Carry(Fish); Carry(Lichen);
            string itself = "FreezeFishBlade|" + Uri.EscapeDataString(fish.ID) + "|" + Uri.EscapeDataString(fish.ID);
            Assert.IsFalse(Act(fish, itself));
            Assert.AreEqual(1, Units(Fish)); Assert.Zero(Units(Blade));
        }

        [TestCase("ThawFishBlade|")]
        [TestCase("ThawFishBlade|nope")]
        [TestCase("ThawFishBlade|a|b")]
        public void AMalformedThawKeepsTheBlade(string command)
        {
            Carry(Lichen); Froze(Carry(Fish));
            Assert.IsFalse(Act(fire, command));
            Assert.AreEqual(1, Units(Blade)); Assert.Zero(Units(Fish));
        }

        // ══════════════════ a stale selection ══════════════════

        [Test]
        public void AFreezeChosenBeforeTheLichenWasSpentElsewhereRefuses()
        {
            var fish = Carry(Fish); var lichen = Carry(Lichen);
            string chosen = FreezeCommand(fish);
            Assert.IsTrue(player.GetPart<InventoryPart>().TryConsumeOne(lichen), "the fixture could not spend the lichen");
            Assert.IsFalse(Act(fish, chosen), "a freeze went through on a lichen that was already gone");
            Assert.AreEqual(1, Units(Fish)); Assert.Zero(Units(Blade));
        }

        [Test]
        public void AFreezeChosenBeforeTheFishWasEatenRefuses()
        {
            var fish = Carry(Fish); Carry(Lichen);
            string chosen = FreezeCommand(fish);
            Assert.IsTrue(player.GetPart<InventoryPart>().TryConsumeOne(fish));
            Assert.IsFalse(Act(fish, chosen));
            Assert.AreEqual(1, Units(Lichen), "the lichen was spent on a fish that was gone");
            Assert.Zero(Units(Blade));
        }

        [Test]
        public void AThawChosenBeforeTheFireWentOutRefuses()
        {
            Carry(Lichen); Froze(Carry(Fish));
            string chosen = FireRows("ThawFishBlade").Single().Command;
            Light(false);
            Assert.IsFalse(Act(fire, chosen), "a cold fire thawed a fish");
            Assert.AreEqual(1, Units(Blade)); Assert.Zero(Units(Fish));
        }

        [Test]
        public void AThawCannotBeRunTwiceOnOneBlade()
        {
            Carry(Lichen); var blade = Froze(Carry(Fish));
            string chosen = FireRows("ThawFishBlade").Single().Command;
            Assert.IsTrue(Act(fire, chosen));
            Assert.AreEqual(1, Units(Fish));
            Assert.IsFalse(Act(fire, chosen), "the same thaw ran twice and made a second fish");
            Assert.AreEqual(1, Units(Fish)); Assert.Zero(Units(Blade));
        }

        // ══════════════════ what is not cold enough ══════════════════

        [Test]
        public void AContaminatedLichenThatCarriesHeatFreezesNothing()
        {
            var fish = Carry(Fish); var spoiled = Carry(Lichen);
            spoiled.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            Assert.IsFalse(FishBladeActions.Freezes(spoiled));
            Assert.IsEmpty(Rows(fish, "FreezeFishBlade").Where(r => r.DisabledCode == null));
            Assert.AreEqual(1, Units(Fish)); Assert.AreEqual(1, Units(Lichen));
        }

        [Test]
        public void ALichenInACampBoxIsNotCarriedAndFreezesNothing()
        {
            var fish = Carry(Fish);
            var box = factory.CreateEntity("CampBox");
            Assert.IsTrue(zone.AddEntity(box, 9, 10));
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(factory.CreateEntity(Lichen)));
            Assert.IsNull(FishBladeActions.Freezer(player));
            Assert.IsEmpty(Rows(fish, "FreezeFishBlade").Where(r => r.DisabledCode == null));
        }

        [Test]
        public void AFishOnTheGroundIsNotOfferedTheFreeze()
        {
            Carry(Lichen);
            var dropped = factory.CreateEntity(Fish);
            Assert.IsTrue(zone.AddEntity(dropped, 9, 10));
            Assert.IsEmpty(InventorySystem.GetActions(player, dropped)
                .Where(row => row.Name == "FreezeFishBlade" || row.DisabledCode == "no_cold"));
        }

        [Test]
        public void TwoBladesAreTwoThingsAndNeverOneStackOfTwo()
        {
            Carry(Lichen, 2);
            var first = Froze(Carry(Fish));
            var second = player.GetPart<InventoryPart>().Objects
                .Where(x => x?.BlueprintName == Blade).ToArray();
            Assert.AreEqual(1, second.Length);
            var fish = Carry(Fish);
            Assert.IsTrue(Act(fish, FreezeCommand(fish)));
            var blades = player.GetPart<InventoryPart>().Objects.Where(x => x?.BlueprintName == Blade).ToArray();
            Assert.AreEqual(2, blades.Length, "two frozen fish merged into one thing");
            Assert.That(blades.Select(b => b.ID).Distinct().Count(), Is.EqualTo(2));
            Assert.AreEqual(2, Units(Blade));
            // And each thaws into its own one fish.
            foreach (var blade in blades)
                Assert.IsTrue(Act(fire, FireRows("ThawFishBlade")
                    .Single(r => r.Command.EndsWith(Uri.EscapeDataString(blade.ID), StringComparison.Ordinal)).Command));
            Assert.AreEqual(2, Units(Fish)); Assert.Zero(Units(Blade));
        }

        // ══════════════════ the hand ══════════════════

        [Test]
        public void AWieldedBladeIsStillOnlyOneThing()
        {
            Carry(Lichen);
            var blade = Froze(Carry(Fish));
            Assert.IsTrue(InventorySystem.Equip(player, blade));
            Assert.AreEqual(1, FireRows("ThawFishBlade").Length, "the hand and the pack both claimed it");
        }

        [Test]
        public void AnotherActorsBladeCannotBeThawedAtYourFire()
        {
            var other = factory.CreateEntity("Player");
            other.ID = "someone-else";
            other.GetPart<InventoryPart>().MaxWeight = 400;
            Assert.IsTrue(zone.AddEntity(other, 12, 10));
            var theirs = factory.CreateEntity(Blade);
            Assert.IsTrue(other.GetPart<InventoryPart>().AddObject(theirs));
            Assert.IsEmpty(FireRows("ThawFishBlade"));
            Assert.IsFalse(Act(fire, "ThawFishBlade|" + Uri.EscapeDataString(theirs.ID)));
            Assert.AreEqual(1, other.GetPart<InventoryPart>().Objects.Count(x => x?.BlueprintName == Blade));
            Assert.Zero(Units(Fish));
        }

        // ══════════════════ carried home ══════════════════

        [Test]
        public void TheBladeDoesNotMeltOnItsOwnHoweverLongYouCarryIt()
        {
            // The deliberate thaw is the only thaw: a fish frozen through is not a glaze of
            // frost, and a compulsory timer would make it undependable to carry home.
            Carry(Lichen);
            var blade = Froze(Carry(Fish));
            for (int day = 0; day < 5; day++) TurnManager.Active.AdvanceClock(WorldClock.DayLengthTicks);
            Assert.AreEqual(1, Units(Blade), "the blade melted on a timer");
            Assert.Zero(Units(Fish));
            Assert.NotNull(blade.GetPart<MeleeWeaponPart>());
            Assert.IsNull(blade.GetEffect<FrozenEffect>(), "the blade carries an effect that ebbs every turn");
        }
    }
}

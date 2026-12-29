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
    /// One catch, through freezing, wielding, thawing and eating. The fish is the only
    /// weapon in the game you can have for supper afterwards, so the thing these tests
    /// watch hardest is that it is never two things at once and never none.
    /// </summary>
    public sealed class FishBladeTests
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
            player.ID = "fish-blade-player";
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
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(item), "the fixture could not carry " + blueprint);
            return item;
        }
        int Units(string blueprint) => player.GetPart<InventoryPart>().Objects
            .Where(x => x?.BlueprintName == blueprint).Sum(BarterDeal.Units);
        InventoryAction[] Rows(Entity item, string name) =>
            InventorySystem.GetActions(player, item).Where(row => row.Name == name).ToArray();
        InventoryAction[] FireRows(string name) =>
            WorldInteractionSystem.GatherCellActions(fire, zone.GetEntityCell(fire), player)
                .Where(row => row.Name == name).ToArray();
        string lastRefusal = "";
        bool Act(Entity target, string command)
        {
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), player, zone);
            lastRefusal = result.Success ? "" : $"{result.ErrorCode}/{result.FailurePhase}: {result.ErrorMessage}";
            return result.Success;
        }
        void Do(Entity target, string command) => Assert.IsTrue(Act(target, command), lastRefusal);
        Entity Freeze(Entity fish) { Do(fish, Rows(fish, "FreezeFishBlade").Single().Command); return Held(Blade); }
        Entity Thaw(Entity blade) { Do(fire, FireRows("ThawFishBlade").Single(r => r.Command.EndsWith(Uri.EscapeDataString(blade.ID), StringComparison.Ordinal)).Command); return Held(Fish); }
        Entity Held(string blueprint) => player.GetPart<InventoryPart>().Objects.FirstOrDefault(x => x?.BlueprintName == blueprint);

        // ══════════════════ freezing a fish into a blade ══════════════════

        [Test]
        public void FrostLichenFreezesACutlassPerchIntoAWeaponWithRealNumbers()
        {
            var fish = Carry(Fish); Carry(Lichen);
            var row = Rows(fish, "FreezeFishBlade").Single();
            Assert.That(row.Display, Does.Contain("frost lichen"));
            Do(fish, row.Command);
            Assert.Zero(Units(Fish), "the fish was not spent");
            Assert.Zero(Units(Lichen), "the lichen was not spent");
            var blade = Held(Blade);
            Assert.NotNull(blade, "no blade came out of it");
            var weapon = blade.GetPart<MeleeWeaponPart>();
            Assert.NotNull(weapon, "the blade is not a weapon the equipment view could read");
            Assert.AreEqual("1d4", weapon.BaseDamage);
            Assert.AreEqual(1, weapon.PenBonus);
            Assert.That(weapon.Attributes, Does.Contain("Cutting").And.Contain("Cold"));
            Assert.NotNull(blade.GetPart<EquippablePart>());
        }

        [Test]
        public void TheFishItselfSaysWhatItNeedsWhenNothingCarriedIsColdEnough()
        {
            var fish = Carry(Fish);
            var blocked = InventorySystem.GetActions(player, fish).SingleOrDefault(row => row.DisabledCode == "no_cold");
            Assert.NotNull(blocked, "the fish offered nothing and explained nothing");
            Assert.That(blocked.DisabledReason, Does.Contain("Frost lichen"));
            Assert.IsEmpty(Rows(fish, "FreezeFishBlade").Where(r => r.DisabledCode == null));
        }

        [Test]
        public void GlacierSaltIsTooMuchElseToBeAPureColdAndFreezesNothing()
        {
            // cold:3 with binding:1 is a mortar as well as a chill: it resolves to two
            // things at once, and a fish frozen in setting mortar is not a blade.
            var fish = Carry(Fish); var salt = Carry("GlacierSalt");
            Assert.IsFalse(FishBladeActions.Freezes(salt));
            Assert.IsNull(FishBladeActions.Freezer(player));
            Assert.IsEmpty(Rows(fish, "FreezeFishBlade").Where(r => r.DisabledCode == null));
        }

        [Test]
        public void AnOrdinaryLakePerchIsNotOfferedTheFreeze()
        {
            var perch = Carry("LakePerch"); Carry(Lichen);
            Assert.IsEmpty(InventorySystem.GetActions(player, perch)
                .Where(row => row.Name == "FreezeFishBlade" || row.DisabledCode == "no_cold"));
        }

        [Test]
        public void AStackOfFishFreezesOneAndLeavesTheRest()
        {
            var fish = Carry(Fish, 3); Carry(Lichen, 2);
            Freeze(fish);
            Assert.AreEqual(2, Units(Fish));
            Assert.AreEqual(1, Units(Lichen));
            Assert.AreEqual(1, Units(Blade));
        }

        // ══════════════════ holding it ══════════════════

        [Test]
        public void TheBladeEquipsToAHandAndTheHandHoldsAWeapon()
        {
            Carry(Lichen);
            var blade = Freeze(Carry(Fish));
            Assert.IsTrue(InventorySystem.Equip(player, blade), "the blade would not go in a hand");
            Assert.NotNull(blade.GetPart<PhysicsPart>().Equipped);
            Assert.IsTrue(InventorySystem.IsEquipped(player, blade));
        }

        [Test]
        public void TheBladeSurvivesContinueStillAWeapon()
        {
            Carry(Lichen);
            var blade = Freeze(Carry(Fish));
            string id = blade.ID;
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            writer.WriteEntityReference(player); writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, factory);
            var copy = reader.ReadEntityReference(); reader.ReadEntityBodies();
            var restored = copy.GetPart<InventoryPart>().Objects.Single(x => x?.BlueprintName == Blade);
            Assert.AreEqual(id, restored.ID);
            Assert.AreEqual("1d4", restored.GetPart<MeleeWeaponPart>().BaseDamage);
            Assert.AreEqual(1, copy.GetPart<InventoryPart>().Objects.Count(x => x?.BlueprintName == Blade));
            Assert.Zero(copy.GetPart<InventoryPart>().Objects.Count(x => x?.BlueprintName == Fish));
        }

        // ══════════════════ thawing it back into supper ══════════════════

        [Test]
        public void ThawingAtAHotFireGivesBackExactlyOneFish()
        {
            Carry(Lichen);
            var blade = Freeze(Carry(Fish));
            var row = FireRows("ThawFishBlade").Single();
            Assert.That(row.Display, Does.Contain("one fish"));
            Do(fire, row.Command);
            Assert.Zero(Units(Blade), "the blade is still there");
            Assert.AreEqual(1, Units(Fish), "one catch did not come back as exactly one fish");
            var fish = Held(Fish);
            Assert.AreEqual("2d4", fish.GetPart<FoodPart>().Healing, "the thawed fish is not ordinary food");
            Assert.AreEqual("RoastedCutlassPerch", fish.GetPart<CookablePart>().Into, "the thawed fish cannot be cooked");
        }

        [Test]
        public void ThawingABladeInYourHandFreesTheHand()
        {
            Carry(Lichen);
            var blade = Freeze(Carry(Fish));
            Assert.IsTrue(InventorySystem.Equip(player, blade));
            Assert.IsTrue(InventorySystem.IsEquipped(player, blade));
            Thaw(blade);
            Assert.IsFalse(InventorySystem.IsEquipped(player, blade), "the hand is still holding a fish that no longer exists");
            Assert.AreEqual(1, Units(Fish));
            Assert.IsNull(Held(Fish).GetPart<PhysicsPart>().Equipped);
        }

        [Test]
        public void LichenAndNetGiveIndependentLeadsBeforeTheFirstCatch()
        {
            string hint = ItemTacticalUseDescription.Describe(Carry(Lichen));
            Assert.That(hint, Does.Contain("cutlass perch").And.Contain("forge").And.Contain("brine").And.Contain("bog mire"));
            Assert.That(hint, Does.Contain("Frost brew").And.Contain("empty flask"));
            var net = Carry("KnotflaxCastNet").GetPart<CastNetPart>();
            var guide = new UseGuide();
            net.DescribeUse(null, guide);
            string advice = string.Join(" ", guide.How);
            Assert.That(advice, Does.Contain("Stump").And.Contain("basin").And.Contain("cutlass perch").And.Contain("Flourishing"));
            Assert.AreEqual(1, Units(Lichen));
            Assert.AreEqual(0, Units(Fish));
        }

        [Test]
        public void ColdHearthExplainsTheMissingThawWhileTheFishIsInHand()
        {
            Light(false);
            Assert.IsEmpty(FireRows("ThawFishBlade"));
            Carry(Lichen);
            var blade = Freeze(Carry(Fish));
            Assert.True(InventorySystem.Equip(player, blade));
            var row = FireRows("ThawFishBlade").Single();
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("heat").And.Contain("oven"));
            Assert.False(Act(fire, "ThawFishBlade|" + Uri.EscapeDataString(blade.ID)));
            Assert.True(InventorySystem.IsEquipped(player, blade));
            Assert.AreEqual(0, Units(Fish));
            Light(true);
            Thaw(blade);
            Assert.AreEqual(1, Units(Fish));
        }

        [Test]
        public void AColdFireThawsNothing()
        {
            Carry(Lichen);
            Freeze(Carry(Fish));
            Light(false);
            Assert.IsEmpty(FireRows("ThawFishBlade").Where(r => !r.IsDisabled));
            Assert.False(Act(fire, FireRows("ThawFishBlade").Single().Command));
            Assert.AreEqual(1, Units(Blade));
        }

        [Test]
        public void OneCatchRemainsOneFishAllTheWayRoundAndBack()
        {
            Carry(Lichen, 2);
            var blade = Freeze(Carry(Fish));
            Assert.AreEqual(1, Units(Blade)); Assert.Zero(Units(Fish));
            var back = Thaw(blade);
            Assert.AreEqual(1, Units(Fish)); Assert.Zero(Units(Blade));
            Assert.AreEqual(1, Units(Lichen), "both lichen went on one fish");
            // And round again with the second lichen: still one fish, never two.
            Freeze(back);
            Assert.AreEqual(1, Units(Blade)); Assert.Zero(Units(Fish)); Assert.Zero(Units(Lichen));
            Thaw(Held(Blade));
            Assert.AreEqual(1, Units(Fish)); Assert.Zero(Units(Blade));
        }

        [Test]
        public void TheThawedFishFeedsYouLikeAnyFish()
        {
            Carry(Lichen);
            var fish = Thaw(Freeze(Carry(Fish)));
            player.GetStat("Hitpoints").BaseValue = 20;
            Assert.IsNotEmpty(InventorySystem.GetActions(player, fish).Where(row => row.Command == "Eat"), "the thawed fish offered no way to eat it");
            Do(fish, "Eat");
            Assert.Greater(player.GetStatValue("Hitpoints"), 20, "eating it healed nothing");
            Assert.Zero(Units(Fish), "eating it left the fish in the pack");
        }
    }
}

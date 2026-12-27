using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S58: behaviour that was written and never met is put where a player walks.</summary>
    public class WithinReachTests : BeastFixture
    {
        [Test]
        public void AMagpieCarriesActualGoldUntilSomeoneCanRecoverIt()
        {
            var bird = Beast("Magpie", 14);
            Act(bird);
            var coin = Place("GoldCoin", 17, 12);
            int playerBefore = TradeSystem.GetDrams(Actor), birdBefore = TradeSystem.GetDrams(bird);
            for (int i = 0; i < 200 && coin.SpatialZone != null; i++) Act(bird);
            Assert.IsNull(coin.SpatialZone);
            StringAssert.DoesNotContain("You pocket", Said);
            StringAssert.Contains("magpie picks up gold coin", Said);
            Assert.AreEqual(playerBefore, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(birdBefore, TradeSystem.GetDrams(bird));
            Assert.True(bird.GetPart<InventoryPart>().Contains(coin));
            CombatSystem.HandleDeath(bird, Actor, Zone);
            var landing = Zone.GetEntityCell(coin);
            Assert.NotNull(landing);
            Assert.True(Zone.MoveEntity(Actor, landing.X, landing.Y));
            Assert.True(InventorySystem.Pickup(Actor, coin, Zone));
            Assert.AreEqual(playerBefore + 5, TradeSystem.GetDrams(Actor));
            Assert.False(InventorySystem.Pickup(Actor, coin, Zone));
            Assert.AreEqual(playerBefore + 5, TradeSystem.GetDrams(Actor));
        }

        [TestCase("GlowQuartz")] [TestCase("GlassEmberTrinket")] [TestCase("GlacierSalt")]
        public void AMagpie_CarriesOffWhatGlints_AndGivesItBackWhenItFalls(string blueprint)
        {
            var bird = Beast("Magpie", 14); Act(bird); var bright = Place(blueprint, 17, 12);
            for (int i = 0; i < 200 && bright.SpatialZone != null; i++) Act(bird);
            Assert.IsNull(bright.SpatialZone); Assert.IsTrue(bird.GetPart<InventoryPart>().Contains(bright)); StringAssert.Contains("magpie picks up", Said);
            CombatSystem.HandleDeath(bird, Actor, Zone); Assert.AreSame(Zone, bright.SpatialZone);
        }
        [TestCase("Bone")] [TestCase("IronKey")] public void WhatDoesNotGlint_IsLeftAlone(string blueprint)
        { var bird = Beast("Magpie", 14); Act(bird); var dull = Place(blueprint, 17, 12); for (int i = 0; i < 200; i++) Act(bird); Assert.AreSame(Zone, dull.SpatialZone); }

        static readonly string Tally = TallyCompositionPlan.ZoneID;
        static Entity Keeper(Zone zone) => zone.GetAllEntities().Single(e => e.BlueprintName == "Undertaker");
        static Entity Grave(Zone zone) => zone.GetAllEntities().Single(e => e.HasTag("Graveyard"));
        [TestCase(64)] [TestCase(65)] [TestCase(1729)] public void TheBurialGroundAtTally_HasItsKeeper(int seed)
        {
            using var scope = new DensityLootTestScope(); var zone = new OverworldZoneManager(scope.Factory, seed).GetZone(Tally); var keeper = Keeper(zone);
            Assert.LessOrEqual(SpatialQuery.Distance(zone, keeper, Grave(zone)), 8); Assert.IsFalse(zone.GetEntityCell(keeper).Objects.Any(e => e != keeper && e.GetPart<PhysicsPart>()?.Solid == true));
            Assert.AreEqual("SaccharineConcord", keeper.GetTag("Faction")); Assert.IsTrue(zone.GetAllEntities().Single(e => e.BlueprintName == "Quartermaster").HasPart<RentalDeskPart>());
        }
        [Test] public void TheKeeper_BringsAFallenBodyToTheBurialGround()
        {
            using var scope = new DensityLootTestScope(); var zone = new OverworldZoneManager(scope.Factory, 64).GetZone(Tally); var keeper = Keeper(zone); var held = Grave(zone).GetPart<ContainerPart>().Contents; var at = zone.GetEntityPosition(keeper);
            var body = scope.Factory.CreateEntity("CreatureCorpse"); var spot = zone.Cells.Cast<Cell>().First(c => !c.BlocksMovement() && !c.IsInterior && Math.Abs(c.X - at.x) > 3 && Math.Abs(c.X - at.x) < 9 && Math.Abs(c.Y - at.y) < 6);
            Assert.IsTrue(zone.AddEntity(body, spot.X, spot.Y)); foreach (var cell in zone.Cells) cell.IsVisible = cell.Explored = true;
            var brain = keeper.GetPart<BrainPart>(); brain.CurrentZone = zone; brain.Rng = new Random(5); bool going = false, carrying = false;
            for (int i = 0; i < 400 && !held.Contains(body); i++) { Act(keeper); string doing = ActivityReadout.Line(keeper, zone); going |= doing?.StartsWith("Going to collect ") == true; carrying |= doing?.StartsWith("Carrying ") == true && doing.Contains("graveyard"); }
            Assert.IsTrue(held.Contains(body)); Assert.IsTrue(going, "going"); Assert.IsTrue(carrying, "carrying");
        }
        [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.10.0")] public void ATownWithoutABurialGround_HasNoKeeper(string id)
        { using var scope = new DensityLootTestScope(); Assert.IsFalse(new OverworldZoneManager(scope.Factory, 64).GetZone(id).GetAllEntities().Any(e => e.BlueprintName == "Undertaker")); }
    }
}

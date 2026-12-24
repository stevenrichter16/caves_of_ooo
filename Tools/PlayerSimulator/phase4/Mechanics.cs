// Investigator-only core checks, compiled by check_rules.py in a private .NET runner.
// No player payload or production game file depends on this code.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void Phase4SameVisitDeliveredHeldOrPromised()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            Assert.True(player.GetPart<InventoryPart>().AddObject(scope.Factory.CreateEntity("DriedMeat")));
            using var checkpoint = new MemoryStream();
            GameSessionState.Capture("visit", "fixture", map, clock, player, world: world)
                .Save(new SaveWriter(checkpoint));
            int start = clock.TickCount, rackTime = Curer.NextTick;
            string animal = Rabbits.HarvestStock().Single().ID;
            string worker = Curer.Worker.ID;
            var route = Curer.Worker.GetPart<JourneyPart>().Steps.ToArray();
            foreach (var arm in new[] { "held", "delivered", "promised" })
            {
                checkpoint.Position = 0;
                scope.Seed(64);
                TraderPart.Rng = null;
                var state = GameSessionState.Load(new SaveReader(checkpoint, scope.Factory));
                player = state.Player;
                map = state.ZoneManager;
                clock = state.TurnManager;
                TurnManager.World = world = state.World;
                SettlementRuntime.ActiveZone = map.ActiveZone;
                Assert.AreEqual(start, clock.TickCount);
                Assert.AreEqual(worker, Curer.Worker.ID);
                Assert.AreEqual(animal, Rabbits.HarvestStock().Single().ID);
                Assert.True(Rabbits.CanReach(Curer.Worker));
                Assert.True(RabbitShift.NeedsInput());
                CollectionAssert.AreEqual(route, Curer.Worker.GetPart<JourneyPart>().Steps);
                Assert.GreaterOrEqual(Curer.Worker.GetPart<JourneyPart>().PendingVisit, 0);
                Assert.AreEqual(3, Rabbits.Stock().Count());
                var away = player.SpatialZone;
                Meet(Supply.Buyer);
                Assert.NotNull(SupplyAction("accept"));
                if (arm != "held") Assert.True(Respond(SupplyAction("accept")));
                bool delivered = arm == "delivered";
                if (delivered) Assert.True(Respond(SupplyAction("deliver")));
                Assert.True(Supply.Buyer.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
                Assert.AreEqual(start, clock.TickCount);
                Assert.AreEqual(delivered ? 1 : 0, Supply.Sold);
                Assert.AreEqual(!delivered, RabbitShift.NeedsInput());
                clock.AdvanceClock(10);
                Assert.AreEqual(delivered ? 3 : 2, Rabbits.Stock().Count(), arm);
                Assert.AreEqual(delivered ? 0 : 1, Herd.Culled, arm);
                Assert.AreEqual(delivered ? 0 : 1, RabbitShift.Crop.Gathered, arm);
                clock.AdvanceClock(rackTime - clock.TickCount);
                Assert.AreEqual(!delivered, Rack.Loaded, arm);
                Assert.AreEqual(delivered ? 0 : 1, RackStock.Objects.Count, arm);
                Assert.AreEqual(rackTime, clock.TickCount);
            }
        }

        [TestCase("blocked")]
        [TestCase("no job")]
        [TestCase("no demand")]
        public void Phase4IntactPenHasOtherExplanations(string cause)
        {
            Open(64, true, 50, true, renewable: true);
            var shift = RabbitShift;
            var pen = Rabbits;
            var herd = Herd;
            var zone = shift.Source.SpatialZone;
            var approach = pen.Approach(zone.GetEntityCell(shift.Source));
            var wall = scope.Factory.CreateEntity("Wall");
            clock.AdvanceClock(shift.NextTick - 1 - clock.TickCount);
            Assert.True(shift.NeedsInput(), "No demand on the eve of the visit");
            if (cause == "blocked") Assert.True(zone.AddEntity(wall, approach.X, approach.Y));
            if (cause == "no job") world.RemovePart(shift);
            if (cause == "no demand") Supply.Target = 0;
            clock.AdvanceClock(RenewalDay - 1 - clock.TickCount);
            Assert.NotNull(shift.Worker.SpatialZone);
            Assert.Zero(herd.Culled);
            Assert.AreEqual(3, pen.Stock().Count());
            Assert.IsEmpty(RackStock.Objects);
            if (cause != "blocked") return;
            Assert.True(zone.RemoveEntity(wall));
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(1, herd.Culled);
            Assert.AreEqual(1, shift.Crop.Gathered);
        }

        [Test]
        public void Phase4LateDeliveryDoesNotUndoHarvest()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            clock.AdvanceClock(10);
            Assert.AreEqual(1, Herd.Culled);
            Meet(Supply.Buyer);
            Assert.True(player.GetPart<InventoryPart>().AddObject(scope.Factory.CreateEntity("DriedMeat")));
            Assert.True(Respond(SupplyAction("accept")));
            Assert.True(Respond(SupplyAction("deliver")));
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(1, Herd.Culled);
            Assert.AreEqual(2, Rabbits.Stock().Count());
        }
    }

    public sealed class Phase4Field : FiftyWorldFixture
    {
        [Test]
        public void Phase4RealGrainOnGrassAndDuplicateBed()
        {
            Zone.ZoneID = "Overworld.2.6.0";
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { [Zone.ZoneID] = Zone }, Zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
            Zone.ForEachCell((cell, _, _) => { cell.IsVisible = true; cell.Explored = true; });
            TurnManager.World = new Entity { ID = "phase4-weather", BlueprintName = "World" };
            TurnManager.World.AddPart(new CropSystemPart());
            Clock.AddEntity(Actor);
            var shower = Enumerable.Range(0, RegionalWeather.CycleWindows).First(window =>
            {
                var weather = RegionalWeather.Current(Zone, window * RegionalWeather.WindowTicks,
                    RegionalWeather.PolicyVersion);
                return weather.Valid && weather.Raining;
            });
            Clock.AdvanceClock(shower * RegionalWeather.WindowTicks + 5);
            Place("Grass", 10, 10);
            Place("Grass", 11, 10);
            var seed = Carry("EmberwheatSeed");
            Assert.False(Actions(seed).Any(a => a.Command?.StartsWith("PlantSeedAt|") == true));
            Assert.True(Act(seed, Choice(seed, "PlantSeed", a => a.Command == "PlantSeed")));
            var grain = Zone.GetCell(10, 10).Objects.Single(e => e.BlueprintName == "EmberwheatCrop");
            var ordinary = Crop(x: 12);
            var occupied = Crop(x: 13);
            // Force a second crop solely to check the defensive occupancy condition.
            var other = Place("EmberwheatCrop", 13, 10);
            Assert.True(CropTime.Reconcile(other.GetPart<CropPart>(), Zone, Clock.TickCount));
            Clock.EndTurn(Actor, Zone);
            Assert.AreEqual(10, ordinary.GetPart<CropPart>().MoistureTicks);
            foreach (var dry in new[] { grain, occupied, other })
                Assert.Zero(dry.GetPart<CropPart>().MoistureTicks, dry.BlueprintName);
        }

        [TestCase("Villager", 1)]
        [TestCase("Villager", 2)]
        [TestCase("MarlbackScrabbler", 1)]
        public void Phase4UnmodifiedFrostTonic(string other, int distance)
        {
            var tonic = Carry("FrostTonic");
            var primary = Place("MarlbackScrabbler", 12, 10);
            var second = Place(other, 12, 10 + distance);
            Assert.True(HandlingService.CanThrow(Actor, tonic, out var reason), reason);
            var command = new ThrowItemCommand(tonic, 12, 10, new System.Random(64));
            var result = InventorySystem.ExecuteCommand(command, Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.False(Pack.Contains(tonic));
            Assert.True(primary.GetPart<StatusEffectsPart>().HasEffect<FrozenEffect>());
            Assert.AreEqual(distance == 1, second.GetPart<StatusEffectsPart>()?.HasEffect<FrozenEffect>() == true);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Phase4RainOnEmptyOrCrowdedGround(bool planted)
        {
            if (!Actor.HasPart<ActivatedAbilitiesPart>()) Actor.AddPart(new ActivatedAbilitiesPart());
            if (!Actor.HasPart<SkillsPart>()) Actor.AddPart(new SkillsPart());
            var rain = new Hydromancy_ConjureRain();
            Actor.GetPart<SkillsPart>().AddSkill(rain);
            var first = planted ? Crop() : null;
            var other = planted ? Place("EmberwheatCrop") : null;
            Zone.GetCell(11, 10).IsInterior = true;
            Assert.True(rain.Cast(Zone, Zone.GetEntityCell(Actor)));
            var ability = Actor.GetPart<ActivatedAbilitiesPart>().AbilityList
                .Single(a => a.Command == "CommandConjureRain");
            Assert.AreEqual(5, ability.CooldownRemaining);
            if (!planted) return;
            Assert.AreEqual(40, first.GetPart<CropPart>().MoistureTicks);
            Assert.Zero(other.GetPart<CropPart>().MoistureTicks);
        }
    }
}

using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class FurnitureUseAvailabilityTests : FiftyWorldFixture
    {
        [Test]
        public void AuthoredSeatAndBedPartsMatchTheTestedFurnitureVariants()
        {
            var authored = Factory.Blueprints.Values.Where(definition => definition.Parts.ContainsKey("Chair")
                || definition.Parts.ContainsKey("Bed")).Select(definition => definition.Name).Append("Bedroll").Distinct();
            CollectionAssert.AreEquivalent(new[] { "Chair", "Bed", "Bedroll" }, authored);
        }

        [TestCase("Chair")]
        [TestCase("Bed")]
        [TestCase("Bedroll")]
        public void AdjacentStandingRoomHasADistinctRefusalFromUsingTheSameFurnitureUnderfoot(string blueprint)
        {
            var furniture = PlaceFurniture(blueprint, 11);
            string[] names = FurnitureRows(blueprint);
            int tick = Clock.TickCount;
            foreach (string name in names)
            {
                var row = Row(furniture, name);
                AssertDisabledBecause(row, "step onto");
                Dispatch(furniture, row);
            }
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.False(Actor.HasEffect<SittingEffect>());

            Assert.True(Zone.MoveEntity(Actor, 11, 10));
            foreach (string name in names) Assert.False(Row(furniture, name).IsDisabled);
            Assert.AreEqual(tick, Clock.TickCount, "opening or inspecting the menu remains free");
        }

        [TestCase("Chair")]
        [TestCase("Bed")]
        [TestCase("Bedroll")]
        public void PrivateUseRefusalTakesPrecedenceOverApproachAndDoesNotExposeTheOwnerId(string blueprint)
        {
            const string savedOwner = "private-furniture-holder-key";
            var furniture = PlaceFurniture(blueprint, 11);
            if (furniture.GetPart<ChairPart>() is { } chair) chair.Owner = savedOwner;
            else furniture.GetPart<BedPart>().Owner = savedOwner;
            foreach (string name in FurnitureRows(blueprint))
            {
                var row = Row(furniture, name);
                AssertDisabledBecause(row, "reserved");
                Assert.That(row.DisabledReason, Does.Not.Contain(savedOwner));
            }

            Assert.True(Zone.MoveEntity(Actor, 11, 10));
            foreach (string name in FurnitureRows(blueprint)) AssertDisabledBecause(Row(furniture, name), "reserved");
            Actor.SetTag(savedOwner);
            foreach (string name in FurnitureRows(blueprint)) Assert.False(Row(furniture, name).IsDisabled);
        }

        [TestCase("Chair")]
        [TestCase("Bed")]
        public void AnEnRouteNativeIdleReservationReadsAsInUseAndCleanupRestoresTheChoice(string blueprint)
        {
            var furniture = PlaceFurniture(blueprint, 11);
            var resident = Resident(12, "en-route-furniture-resident");
            var offer = IdleQueryEvent.QueryOffer(furniture, resident);
            Assert.NotNull(offer);
            Assert.False(resident.HasEffect<SittingEffect>());
            foreach (string name in FurnitureRows(blueprint)) AssertDisabledBecause(Row(furniture, name), "in use");

            Assert.True(Zone.MoveEntity(Actor, 11, 10));
            foreach (string name in FurnitureRows(blueprint)) AssertDisabledBecause(Row(furniture, name), "in use");
            offer.Cleanup(null);
            foreach (string name in FurnitureRows(blueprint)) Assert.False(Row(furniture, name).IsDisabled);
        }

        [TestCase("Chair")]
        [TestCase("Bed")]
        public void APhysicalCreatureOccupiesFurnitureBeforeAnyReservationAndDefeatsAnOldAffordance(string blueprint)
        {
            var furniture = PlaceFurniture(blueprint, 11);
            var resident = Resident(11, "physical-furniture-resident");
            Assert.False(resident.HasEffect<SittingEffect>());
            var names = FurnitureRows(blueprint);
            foreach (string name in names) AssertDisabledBecause(Row(furniture, name), "in use");
            Assert.True(Zone.RemoveEntity(resident));
            Assert.True(Zone.MoveEntity(Actor, 11, 10));
            var oldRows = names.Select(name => Row(furniture, name)).ToArray();
            Assert.True(oldRows.All(row => !row.IsDisabled));

            Assert.True(Zone.AddEntity(resident, 11, 10));
            StartNativeTurns();
            int before = Clock.TickCount;
            Actor.GetStat("Hitpoints").BaseValue = 10;
            int hp = Actor.GetStatValue("Hitpoints");
            foreach (var old in oldRows) Dispatch(furniture, old);
            Assert.AreEqual(before, Clock.TickCount);
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.False(Actor.HasEffect<SittingEffect>());
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(resident));
            Assert.False(furniture.GetPart<BedPart>()?.Occupied ?? furniture.GetPart<ChairPart>().Occupied);
        }

        [Test]
        public void AnExactChairAllowsItsOwnSitterToStandAndBothSuccessfulActionsCostOneTurn()
        {
            var chair = PlaceFurniture("Chair", 10);
            StartNativeTurns();
            var probe = new FurnitureTurnProbe();
            Actor.AddPart(probe);
            var sit = Row(chair, "Sit");
            Assert.False(sit.IsDisabled);
            Assert.AreEqual(PlayerSeatService.SitCommand, sit.Command);
            Dispatch(chair, sit);
            Assert.AreEqual(1, probe.Turns);
            Assert.AreSame(chair, Actor.GetEffect<SittingEffect>()?.Furniture);
            Assert.AreSame(Actor, chair.GetPart<ChairPart>().Occupant);

            var other = PlaceFurniture("Chair", 11);
            var otherSit = Row(other, "Sit");
            Assert.True(otherSit.IsDisabled);
            Assert.False(Rows(other).Any(action => action.Name == "Stand"));
            var stand = Row(chair, "Stand");
            Assert.False(stand.IsDisabled);
            Assert.AreEqual(PlayerSeatService.StandCommand, stand.Command);
            Dispatch(other, stand);
            Assert.AreEqual(1, probe.Turns);
            Assert.AreSame(chair, Actor.GetEffect<SittingEffect>()?.Furniture);
            Dispatch(chair, stand);
            Assert.AreEqual(2, probe.Turns);
            Assert.IsNull(Actor.GetEffect<SittingEffect>());
            Assert.IsNull(chair.GetPart<ChairPart>().Occupant);
            Assert.False(chair.GetPart<ChairPart>().Occupied);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
        }

        [TestCase("Bed", false)]
        [TestCase("Bed", true)]
        [TestCase("Bedroll", false)]
        [TestCase("Bedroll", true)]
        public void ShortAndNextBandSleepKeepTheirOwnClockCostsThroughTheWorldMenu(string blueprint, bool nextBand)
        {
            var bed = PlaceFurniture(blueprint, 10);
            Clock.AdvanceClock(105);
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue = 10;
            Assert.True(Actor.ApplyEffect(new BleedingEffect()));
            var probe = new FurnitureTurnProbe();
            Actor.AddPart(probe);
            int before = Clock.TickCount, drams = TradeSystem.GetDrams(Actor);
            var shortRest = Row(bed, "Sleep");
            var longerRest = Row(bed, "SleepNextBand");
            Assert.False(shortRest.IsDisabled);
            Assert.False(longerRest.IsDisabled);
            Assert.AreEqual(PlayerBedService.RestCommand, shortRest.Command);
            Assert.AreEqual(PlayerBedService.NextBandCommand, longerRest.Command);
            Assert.That(shortRest.Display, Does.Contain("less than an hour"));
            Assert.That(longerRest.Display, Does.Contain("until Height").And.Contain("about 6 hours"));
            Assert.AreEqual(before, Clock.TickCount);
            Dispatch(bed, nextBand ? longerRest : shortRest);

            int advance = nextBand ? WorldClock.BandLengthTicks - before % WorldClock.BandLengthTicks : RestSystem.RestClockTurns;
            Assert.AreEqual(before + advance, Clock.TickCount);
            Assert.Zero(probe.Turns, "sleep charges its clock duration and no separate ordinary turn");
            Assert.AreEqual(hp.Max, hp.Value);
            Assert.AreEqual(drams, TradeSystem.GetDrams(Actor));
            Assert.False(Actor.HasEffect<BleedingEffect>());
            Assert.False(bed.GetPart<BedPart>().Occupied);
        }

        private static string[] FurnitureRows(string blueprint) => blueprint == "Chair" ? new[] { "Sit" } : new[] { "Sleep", "SleepNextBand" };

        private Entity PlaceFurniture(string blueprint, int x)
        {
            var fixture = Place(blueprint, x, 10);
            var cell = Zone.GetEntityCell(fixture);
            cell.Explored = cell.IsVisible = true;
            return fixture;
        }

        private Entity Resident(int x, string id)
        {
            var resident = new Entity { ID = id, BlueprintName = "Villager" };
            resident.SetTag("Creature");
            resident.SetTag("AllowIdleBehavior");
            resident.AddPart(new PhysicsPart());
            resident.AddPart(new StatusEffectsPart());
            resident.AddPart(new BrainPart { CurrentZone = Zone, Passive = true });
            resident.Statistics["Hitpoints"] = new Stat { Owner = resident, Name = "Hitpoints", BaseValue = 10, Min = 0, Max = 10 };
            Assert.True(Zone.AddEntity(resident, x, 10));
            return resident;
        }

        private InventoryAction[] Rows(Entity furniture)
            => WorldInteractionSystem.GatherCellActions(furniture, Zone.GetEntityCell(furniture), Actor).ToArray();

        private InventoryAction Row(Entity furniture, string name) => Rows(furniture).Single(row => row.Name == name);

        private static void AssertDisabledBecause(InventoryAction row, string reason)
        {
            Assert.True(row.IsDisabled, row.Name + " should visibly explain " + reason);
            Assert.That(row.DisabledReason, Does.Contain(reason).IgnoreCase);
        }

        private void StartNativeTurns()
        {
            Clock.AddEntity(Actor);
            Clock.ProcessUntilPlayerTurn();
        }

        private void Dispatch(Entity furniture, InventoryAction action)
        {
            var host = new GameObject("Furniture world menu input test");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.TurnManager = Clock;
                var dispatch = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(dispatch);
                dispatch.Invoke(input, new object[] { action, furniture, Zone.GetEntityCell(furniture), false });
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        private sealed class FurnitureTurnProbe : Part
        {
            public int Turns;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EndTurn") Turns++;
                return true;
            }
        }
    }
}

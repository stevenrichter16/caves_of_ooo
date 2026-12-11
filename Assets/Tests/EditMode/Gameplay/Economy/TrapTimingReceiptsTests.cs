using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// §12 / ECO-04: what a trap actually yields over half a day, a day and longer; what
    /// two traps of different capacity take from one pond; and whether being away from
    /// the zone, or saving and loading part-way through a catch, changes the arithmetic.
    /// The point of the last two is to tell a genuine ecological limit from a
    /// time-accounting error.
    /// </summary>
    public sealed class TrapTimingReceiptsTests : FiftyWorldFixture
    {
        OverworldZoneManager manager; string wildId; Zone wild;
        const int AX = 22, AY = 11, PondX0 = 24, PondY0 = 9, PondX1 = 29, PondY1 = 14;
        const int FarX0 = 44, FarY0 = 9, FarX1 = 49, FarY1 = 14;   // a second, independent pond

        [SetUp] public void SetupPond()
        {
            PackableFixtureRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear(); Clock = new TurnManager();
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            wildId = Enumerable.Range(0, WorldMap.Width * WorldMap.Height)
                .Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            wild = new Zone(wildId);
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++)
                Assert.True(wild.AddEntity(Factory.CreateEntity("Grass"), x, y));
            Zone.RemoveEntity(Actor); Zone = wild; Assert.True(Zone.AddEntity(Actor, AX, AY));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild; Pack.MaxWeight = 400;
            for (int x = PondX0; x <= PondX1; x++) for (int y = PondY0; y <= PondY1; y++)
                Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
            for (int x = FarX0; x <= FarX1; x++) for (int y = FarY0; y <= FarY1; y++)
                Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
        }

        [TearDown] public void TearDownPond() { PackableFixtureRegistry.ResetForTests(); }

        private Entity Set(string blueprint, int ax, int ay, string direction)
        {
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, ax, ay));
            var kit = Carry(blueprint);
            var row = Actions(kit).FirstOrDefault(a => a.Name == "SetDownFixture" && !a.IsDisabled
                && a.Display.StartsWith("set down " + direction, StringComparison.Ordinal));
            Assert.NotNull(row, $"a set-down row {direction} at ({ax},{ay}) for {blueprint}: "
                + string.Join(" / ", Actions(kit).Select(a => a.Display + (a.IsDisabled ? " [" + a.DisabledCode + "]" : ""))));
            Assert.IsTrue(Act(kit, row.Command), string.Join("|", MessageLog.GetRecent(3)));
            return kit;
        }

        private FishTrapPart Trap(Entity trap) => trap.GetPart<FishTrapPart>();
        private int Now => Clock.TickCount;
        private int Held(Entity trap) => Trap(trap).HeldNow(wild, Now);
        private FishStockPart Stock(int x = PondX0, int y = PondY0)
        {
            Assert.IsTrue(FishPond.TryFind(wild, x, y, out var anchor));
            return FishStockPart.For(wild, anchor, Now);
        }

        /// <summary>
        /// The whole yield curve, for the trap you buy and the trap you weave, on one
        /// untouched pond. Half a day is one fish; after that each trap stops at its own
        /// capacity, not at the pond's.
        /// </summary>
        [Test]
        public void Receipts_WhatEachTrapHoldsOverFourDays()
        {
            var wicker = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            var woven = Set("WovenFishTrap", PondX0 - 2, PondY0 + 3, "east");
            Assert.AreEqual(FishTrapPart.MaxHeld, Trap(wicker).Capacity);
            Assert.AreEqual(2, Trap(woven).Capacity);

            TestContext.WriteLine($"one catch period is {FishTrapPart.CatchTicks} turns,"
                + $" a day is {WorldClock.DayLengthTicks}; the pond starts at {Stock().Capacity}");
            TestContext.WriteLine($"{"elapsed",-12} {"wicker (4)",11} {"woven (2)",10}");
            int start = Now;
            foreach (double days in new[] { 0.25, 0.5, 1.0, 2.0, 4.0 })
            {
                Clock.AdvanceClock(start + (int)(days * WorldClock.DayLengthTicks) - Now);
                TestContext.WriteLine($"{days + " day(s)",-12} {Held(wicker),11} {Held(woven),10}");
            }
            Assert.AreEqual(4, Held(wicker), "the wicker weir fills to four and stops");
            Assert.AreEqual(2, Held(woven), "the woven trap fills to two and stops");
            TestContext.WriteLine($"reading changed nothing: the pond still projects {Stock().AvailableAt(Now)} of {Stock().Capacity}");
        }

        /// <summary>
        /// Being away is not a loss and not a bonus. One trap is read every few hundred
        /// turns as though you stood on the bank; the other is left alone, with the zone
        /// not even active, and read once at the end. They must agree, or the trap would
        /// be paying for attention rather than for time.
        /// </summary>
        [Test]
        public void Receipts_WatchingTheBankPaysNoMoreThanWalkingAway()
        {
            var watched = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            var left = Set("CampFishTrap", FarX0 - 2, FarY0, "east");   // its own pond, so the
            // comparison measures time and not which trap claimed a shared supply first
            int start = Now, reads = 0;

            // Away: the zone is not the active one, and nothing reconciles the far trap.
            manager.ReplaceLoadedState(new Dictionary<string, Zone>(), null, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = null;
            for (int step = 0; step < 6; step++) Clock.AdvanceClock(FishTrapPart.CatchTicks / 3);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild;

            // Standing there: read the near trap as the player would, every third of a period.
            while (Now < start + 2 * WorldClock.DayLengthTicks)
            {
                Clock.AdvanceClock(FishTrapPart.CatchTicks / 3);
                Trap(watched).Reconcile(wild, Now); reads++;
            }
            int away = Trap(left).Reconcile(wild, Now);
            TestContext.WriteLine($"after {Now - start} turns: the watched trap was brought up to date {reads} times"
                + $" and holds {Trap(watched).Held}; the one left alone across an unloaded zone holds"
                + $" {Trap(left).Held} (committed {away} on the one reading)");
            Assert.AreEqual(Trap(watched).Held, Trap(left).Held,
                "time, not attention, fills a trap; a difference here is a time-accounting error");
            Assert.AreEqual(4, Trap(left).Held, "and two days on a full pond fills either of them");
            TestContext.WriteLine($"each pond still holds {Stock().AvailableAt(Now)} and"
                + $" {Stock(FarX0, FarY0).AvailableAt(Now)} after giving four");
        }

        /// <summary>
        /// A full trap banks no time: once it is full the clock on the next fish starts
        /// again when you empty it. That is a deliberate ecological rule, not an
        /// accounting slip, so it is pinned with the figure it costs the player.
        /// </summary>
        [Test]
        public void AFullTrapBanksNoTimeSoTheNextFishCostsAWholePeriod()
        {
            var trap = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            Clock.AdvanceClock(4 * WorldClock.DayLengthTicks);
            Assert.AreEqual(4, Trap(trap).Reconcile(wild, Now), "it filled while you were away");
            Trap(trap).Held = 0; Trap(trap).Reconcile(wild, Now);   // as emptying it does

            Clock.AdvanceClock(FishTrapPart.CatchTicks - 1);
            int justBefore = Trap(trap).HeldNow(wild, Now);
            Clock.AdvanceClock(1);
            int justAfter = Trap(trap).HeldNow(wild, Now);
            TestContext.WriteLine($"emptied after three idle days: {justBefore} fish one turn short of a period,"
                + $" {justAfter} a turn later — the idle days bank nothing");
            Assert.AreEqual(0, justBefore);
            Assert.AreEqual(1, justAfter);
        }

        /// <summary>
        /// Save and load at four stages of one catch: part-way through, part full, full,
        /// and after the pond is spent. The restored trap must hold what it held and owe
        /// what it owed — no fish minted by a reload, none lost.
        /// </summary>
        [Test]
        public void Receipts_ASaveAndLoadAtFourStagesChangesNothing()
        {
            var trap = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            TestContext.WriteLine($"{"stage",-22} {"held",5} {"progress",9} {"restored held",14} {"restored progress",18}");
            void Stage(string name)
            {
                var part = Trap(trap);
                part.Reconcile(wild, Now);
                var restored = PartRoundTripHelper.RoundTripEntity(trap).GetPart<FishTrapPart>();
                TestContext.WriteLine($"{name,-22} {part.Held,5} {part.Progress,9} {restored.Held,14} {restored.Progress,18}");
                Assert.AreEqual(part.Held, restored.Held, $"{name}: the catch rides the save");
                Assert.AreEqual(part.Progress, restored.Progress, $"{name}: and so does the part period");
                Assert.AreEqual(part.LastTick, restored.LastTick, $"{name}: and the tick it was settled at");
                Assert.AreEqual(part.Capacity, restored.Capacity, $"{name}: and what it can hold");
            }
            Clock.AdvanceClock(FishTrapPart.CatchTicks / 2); Stage("half a period in");
            Clock.AdvanceClock(FishTrapPart.CatchTicks); Stage("one fish, half a period");
            Clock.AdvanceClock(4 * WorldClock.DayLengthTicks); Stage("full");
            var stock = Stock(); stock.Reconcile(Now); stock.Available = 0;
            Trap(trap).Held = 0; Stage("emptied, pond spent");
            Clock.AdvanceClock(FishStockPart.RegenTicks - 1);
            Assert.AreEqual(0, Trap(trap).HeldNow(wild, Now),
                "a spent pond gives a standing trap nothing until something has regrown");
            Clock.AdvanceClock(1);
            TestContext.WriteLine($"after one regrowth period the pond offers {Stock().AvailableAt(Now)}"
                + $" and the trap holds {Trap(trap).HeldNow(wild, Now)}");
            Assert.Greater(Trap(trap).HeldNow(wild, Now), 0, "and the pond coming back feeds it again");
        }

        /// <summary>
        /// The confusion the yield curve turned up: two traps on one pond came up four and
        /// three from seven fish, and nothing told the player they were sharing. The reader
        /// now says so. Measured on one pond and on two, so the clause cannot be a constant.
        /// </summary>
        [Test]
        public void Receipts_TheReaderSaysWhenTwoTrapsShareOneWater()
        {
            var first = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            var alone = Trap(first).DescribeState(Reader(first));
            TestContext.WriteLine($"one trap on the pond:  {alone}");
            Assert.That(alone, Does.Not.Contain("same water"), "a lone trap shares nothing");

            var far = Set("WovenFishTrap", FarX0 - 2, FarY0, "east");
            string stillAlone = Trap(first).DescribeState(Reader(first));
            TestContext.WriteLine($"and one on the far pond: {stillAlone}");
            Assert.That(stillAlone, Does.Not.Contain("same water"), "a trap on another pond is not sharing");

            var second = Set("WovenFishTrap", PondX0 - 2, PondY0 + 3, "east");
            string shared = Trap(first).DescribeState(Reader(first));
            string otherSide = Trap(second).DescribeState(Reader(second));
            TestContext.WriteLine($"two on the pond:        {shared}");
            TestContext.WriteLine($"as the second reads it: {otherSide}");
            Assert.That(shared, Does.Contain("Another trap works this same water."),
                "the pond's thinness has to be attributable at the point of decision");
            Assert.That(otherSide, Does.Contain("Another trap works this same water."), "and from either trap");

            var third = Set("WovenFishTrap", PondX0 - 2, PondY0 + 4, "east");
            string crowded = Trap(first).DescribeState(Reader(first));
            TestContext.WriteLine($"three on the pond:      {crowded}");
            Assert.That(crowded, Does.Contain("2 other traps work this same water."), "and it counts them");
            Assert.IsNotNull(third);
        }

        private DescribeContext Reader(Entity trap)
            => new DescribeContext { Viewer = Actor, Zone = wild, Cell = wild.GetEntityCell(trap) };

        /// <summary>
        /// §12's full and obstructed storage, which the rows promise in words ("Moves as
        /// many fish as you can carry"; "The fish stay in the trap if the box is full") and
        /// nothing had measured. Custody is the thing at risk: a fish that cannot fit must
        /// stay in the trap, never disappear between the two.
        /// </summary>
        [Test]
        public void Receipts_AFullPackLeavesTheRestOfTheCatchInTheTrap()
        {
            var trap = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            Clock.AdvanceClock(4 * FishTrapPart.CatchTicks);
            Assert.AreEqual(4, Held(trap), "four periods, four fish");

            var one = Factory.CreateEntity(FishTrapPart.FishBlueprint);
            int fish = one.GetPart<PhysicsPart>()?.Weight ?? 0;
            Assert.Greater(fish, 0, "a perch has to weigh something for this to be a real test");

            Pack.MaxWeight = Pack.GetCarriedWeight() + fish * 2 + fish / 2;   // room for two
            int before = Pack.Objects.Sum(i2 => BarterDeal.Units(i2));
            Assert.IsTrue(Act(trap, FishTrapPart.Command), "taking the fish must still work with a tight pack");
            int carried = Pack.Objects.Where(i2 => i2.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(i2 => BarterDeal.Units(i2));
            int left = Held(trap);
            TestContext.WriteLine($"a pack with room for two: carried {carried}, trap kept {left}, pond still has {Stock().AvailableAt(Now)}");
            Assert.AreEqual(4, carried + left, "no fish may vanish between the trap and the pack");
            Assert.Greater(carried, 0, "and what fits is carried");
            Assert.Greater(left, 0, "while the rest waits in the trap");
            int stock = Stock().AvailableAt(Now);
            Assert.AreEqual(before + carried, Pack.Objects.Sum(i2 => BarterDeal.Units(i2)), "and the pack holds exactly what it took");

            Pack.MaxWeight = 400;
            Assert.IsTrue(Act(trap, FishTrapPart.Command), "and the rest comes out once there is room");
            Assert.AreEqual(stock, Stock().AvailableAt(Now), "the pond is not charged again for a transfer");
            Assert.AreEqual(0, Held(trap));
            Assert.AreEqual(4, Pack.Objects.Where(i2 => i2.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(i2 => BarterDeal.Units(i2)), "all four, in the end");
        }

        /// <summary>
        /// The obstructed case, measured rather than assumed — and it is not what the row's
        /// words imply. A pack with no room at all still takes **one** fish and leaves the
        /// rest in the trap; nothing is dropped and nothing is lost. So the action never
        /// dead-ends on a full pack, which looks deliberate, but it does overfill the pack
        /// by one and no text says so. Recorded for the owner rather than changed.
        /// </summary>
        [Test]
        public void AnOverloadedPackStillTakesOneFishAndLosesNone()
        {
            var trap = Set("CampFishTrap", PondX0 - 2, PondY0, "east");
            Clock.AdvanceClock(2 * FishTrapPart.CatchTicks);
            Assert.AreEqual(2, Held(trap));
            Pack.MaxWeight = 1;
            int fishInPack = Pack.Objects.Count(i2 => i2.BlueprintName == FishTrapPart.FishBlueprint);
            bool acted = Act(trap, FishTrapPart.Command);
            int onGround = wild.GetReadOnlyEntities().Count(e => e.BlueprintName == FishTrapPart.FishBlueprint);
            int inTrap = Held(trap);
            int nowInPack = Pack.Objects.Count(i2 => i2.BlueprintName == FishTrapPart.FishBlueprint);
            TestContext.WriteLine($"overloaded pack: acted={acted} trap={inTrap} pack={nowInPack} ground={onGround}"
                );
            Assert.AreEqual(2, inTrap + onGround + (nowInPack - fishInPack),
                "every fish must be somewhere: the trap, the ground or the pack");
            Pack.MaxWeight = 400;
        }
    }
}

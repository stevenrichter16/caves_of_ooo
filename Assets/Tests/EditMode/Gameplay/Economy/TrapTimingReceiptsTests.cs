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

        // ════════════════════════════════════════════════════════════════════
        // a full pack, measured in units (corrected 2026-12-12)
        // ════════════════════════════════════════════════════════════════════
        //
        // The 2026-12-11 report said "a full pack still takes one fish" and "overfills the
        // pack by one". That test set MaxWeight to 1 on an EMPTY pack: a perch weighs 1,
        // so the pack had room for exactly one fish and took exactly one. It also counted
        // stacks, not units. The implementation was right; the test and the report were not.

        private int PerchUnits() => Pack.Objects.Where(item => item.BlueprintName == FishTrapPart.FishBlueprint).Sum(item => BarterDeal.Units(item));
        private int PerchOnGround() => wild.GetReadOnlyEntities().Where(e => e.BlueprintName == FishTrapPart.FishBlueprint
            && e.GetPart<PhysicsPart>()?.InInventory == null).Sum(e => BarterDeal.Units(e));
        private int PerchWeight() { var one = Factory.CreateEntity(FishTrapPart.FishBlueprint); return Math.Max(1, HandlingService.GetWeight(one)); }

        /// <summary>
        /// Carried weight equal to the limit: the collection is refused, says why, and
        /// leaves the catch, the pond, the pack and the ground exactly as they were.
        /// </summary>
        [TestCase("CampFishTrap", 4)] [TestCase("WovenFishTrap", 2)]
        public void Receipts_APackAtItsLimitTakesNothingAndChangesNothing(string blueprint, int held)
        {
            var trap = Set(blueprint, PondX0 - 2, PondY0, "east");
            Clock.AdvanceClock(4 * FishTrapPart.CatchTicks);
            Assert.AreEqual(held, Held(trap));
            Carry("SalvagedTimber");   // something real in the pack, so "full" is not "empty with a limit of zero"
            Assert.Greater(Pack.GetCarriedWeight(), 0);
            Pack.MaxWeight = Pack.GetCarriedWeight();
            int stock = Stock().AvailableAt(Now), units = Pack.Objects.Sum(item => BarterDeal.Units(item));
            Diag.ResetAll(); MessageLog.Clear();

            bool acted = Act(trap, FishTrapPart.Command);
            TestContext.WriteLine($"{blueprint}: carried {Pack.GetCarriedWeight()} of {Pack.MaxWeight}; acted={acted}; trap {Held(trap)}; pack perch {PerchUnits()};"
                + $" ground {PerchOnGround()}; pond {Stock().AvailableAt(Now)}; said \"{string.Join(" | ", MessageLog.GetRecent(2))}\"");
            Assert.IsFalse(acted, "a pack at its limit takes nothing");
            Assert.AreEqual(held, Held(trap), "the catch stays in the trap");
            Assert.AreEqual(0, PerchUnits()); Assert.AreEqual(0, PerchOnGround());
            Assert.AreEqual(units, Pack.Objects.Sum(item => BarterDeal.Units(item)), "the pack is not overfilled");
            Assert.AreEqual(stock, Stock().AvailableAt(Now), "the pond is not charged for a refusal");
            Assert.That(string.Join(" ", MessageLog.GetRecent(2)), Does.Contain("You cannot carry any more fish."));
            var refused = DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "FishTrapRefused", Limit = 4 });
            Assert.AreEqual(1, refused.Records.Count);
            Assert.That(refused.Records[0].PayloadJson, Does.Contain("no-room"));
        }

        /// <summary>Room for exactly one fish: one unit is carried, the rest wait, and the message says so.</summary>
        [TestCase("CampFishTrap", 4)] [TestCase("WovenFishTrap", 2)]
        public void Receipts_RoomForExactlyOneFishTakesExactlyOne(string blueprint, int held)
        {
            var trap = Set(blueprint, PondX0 - 2, PondY0, "east");
            Clock.AdvanceClock(4 * FishTrapPart.CatchTicks);
            Carry("SalvagedTimber");
            Pack.MaxWeight = Pack.GetCarriedWeight() + PerchWeight();
            int stock = Stock().AvailableAt(Now);
            MessageLog.Clear();
            Assert.IsTrue(Act(trap, FishTrapPart.Command));
            TestContext.WriteLine($"{blueprint}: took {PerchUnits()}, trap keeps {Held(trap)}; said \"{string.Join(" | ", MessageLog.GetRecent(2))}\"");
            Assert.AreEqual(1, PerchUnits(), "one unit, counted in the stack");
            Assert.AreEqual(held - 1, Held(trap));
            Assert.AreEqual(0, PerchOnGround());
            Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight(), "the pack is exactly full, not over");
            Assert.That(string.Join(" ", MessageLog.GetRecent(2)), Does.Contain($"take 1 lake perch. {held - 1} {(held - 1 == 1 ? "stays" : "stay")} in the trap: your pack is full."));
            Assert.IsFalse(Act(trap, FishTrapPart.Command), "and now it is at its limit");
            Assert.AreEqual(held - 1, Held(trap)); Assert.AreEqual(1, PerchUnits());
            _ = stock;
        }

        /// <summary>
        /// A pack at its limit with a camp box beside the trap: the box row moves the whole
        /// catch, the pack is untouched, and a box that cannot hold it leaves the catch in the trap.
        /// </summary>
        [TestCase("CampFishTrap", 4)] [TestCase("WovenFishTrap", 2)]
        public void Receipts_AFullPackCanStillStoreTheCatchInANearbyBox(string blueprint, int held)
        {
            var trap = Set(blueprint, PondX0 - 2, PondY0, "east");
            var box = Set("CampBox", PondX0 - 2, PondY0, "north");   // beside the trap and beside you: the row needs both
            foreach (var seen in new[] { wild.GetEntityCell(box), wild.GetEntityCell(trap) }) seen.IsVisible = seen.Explored = true;   // and both in plain sight
            Clock.AdvanceClock(4 * FishTrapPart.CatchTicks);
            Carry("SalvagedTimber");
            Pack.MaxWeight = Pack.GetCarriedWeight();
            int weight = Pack.GetCarriedWeight();
            var rows = WorldInteractionSystem.GatherActions(trap, Actor);
            TestContext.WriteLine($"{blueprint} rows: " + string.Join(" / ", rows.Select(row => row.Display + (row.IsDisabled ? " [" + row.DisabledCode + "]" : ""))));
            var store = rows.FirstOrDefault(row => row.Name == "StoreTrapFish" && !row.IsDisabled);
            Assert.IsNotNull(store, "the trap must offer the box beside it");
            Assert.That(store.Display, Does.Contain($"store {held} fish in"));
            Assert.IsFalse(Act(trap, FishTrapPart.Command), "the pack itself still takes nothing");
            Assert.IsTrue(Act(trap, store.Command), string.Join(" | ", MessageLog.GetRecent(2)));
            int boxed = box.GetPart<ContainerPart>().Contents.Where(item => item.BlueprintName == FishTrapPart.FishBlueprint).Sum(item => BarterDeal.Units(item));
            TestContext.WriteLine($"{blueprint}: boxed {boxed}, trap {Held(trap)}, pack perch {PerchUnits()}, pack weight {Pack.GetCarriedWeight()} of {Pack.MaxWeight}; said \"{string.Join(" | ", MessageLog.GetRecent(1))}\"");
            Assert.AreEqual(held, boxed, "the whole catch is in the box, counted in units");
            Assert.AreEqual(0, Held(trap)); Assert.AreEqual(0, PerchUnits()); Assert.AreEqual(0, PerchOnGround());
            Assert.AreEqual(weight, Pack.GetCarriedWeight(), "and the pack carries what it carried");
        }

        // ════════════════════════════════════════════════════════════════════
        // woven and bought traps are the same kind of thing
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Both traps have the fishing capability, so both must report a catch when you
        /// arrive. The arrival reader tested for the bought trap's kind alone, so a woven
        /// trap with a fish in it said only "You keep here: woven fish trap." Seen in play
        /// on 2026-12-12 before it was measured here.
        /// </summary>
        [TestCase("CampFishTrap")] [TestCase("WovenFishTrap")]
        public void Receipts_EitherTrapReportsItsCatchOnArrival(string blueprint)
        {
            var trap = Set(blueprint, PondX0 - 2, PondY0, "east");
            string empty = HeldFixtureReader.ArrivalNote(wild);
            Clock.AdvanceClock(FishTrapPart.CatchTicks);
            string one = HeldFixtureReader.ArrivalNote(wild);
            TestContext.WriteLine($"{blueprint}: empty \"{empty}\"; after one period \"{one}\"");
            Assert.That(empty, Does.StartWith("You keep here: ").And.Not.Contain("holds"), "counter-check: an empty trap reports no catch");
            Assert.That(one, Does.Contain("fish trap holds 1 by now"));
            Assert.IsTrue(Act(trap, FishTrapPart.Command));
            Assert.That(HeldFixtureReader.ArrivalNote(wild), Does.Not.Contain("holds"), "and says nothing once it is emptied");
        }

        /// <summary>
        /// The same verbs, the same reader lines and the same saved state for both, through
        /// placement, a catch, collection, a save and load, and being taken up again.
        /// The only authored difference is capacity.
        /// </summary>
        [Test]
        public void Receipts_TheTwoTrapsBehaveAlikeFromPlacementToPacking()
        {
            string Shape(string blueprint, int y, out int capacity)
            {
                var log = new List<string>();
                var kit = Carry(blueprint);
                var fixture = kit.GetPart<PackableFixturePart>();
                var unplaced = new DescribeContext { Viewer = Actor, Zone = wild, Cell = wild.GetEntityCell(Actor) };
                log.Add("in pack state: " + (fixture.DescribeState(unplaced) ?? "(none)"));
                log.Add("in pack verbs: " + string.Join(",", Actions(kit).Select(row => row.Name).Distinct().OrderBy(name => name)));
                Pack.RemoveObject(kit);
                var trap = Set(blueprint, PondX0 - 2, y, "east");
                capacity = Trap(trap).Capacity;
                log.Add("placed verbs: " + string.Join(",", Actions(trap).Select(row => row.Name + (row.IsDisabled ? "[" + row.DisabledCode + "]" : "")).Distinct().OrderBy(name => name)));
                Clock.AdvanceClock(FishTrapPart.CatchTicks);
                log.Add("holding verbs: " + string.Join(",", Actions(trap).Select(row => row.Name + (row.IsDisabled ? "[" + row.DisabledCode + "]" : "")).Distinct().OrderBy(name => name)));
                log.Add("arrival mentions catch: " + HeldFixtureReader.ArrivalNote(wild).Contains("fish trap holds 1 by now"));
                var copy = PartRoundTripHelper.RoundTripEntity(trap).GetPart<FishTrapPart>();
                log.Add($"save keeps held/progress: {(copy.Held, copy.Progress) == (Trap(trap).Held, Trap(trap).Progress)} capacity kept: {copy.Capacity == capacity}");
                int before = PerchUnits();
                MessageLog.Clear();
                log.Add("take: " + Act(trap, FishTrapPart.Command) + " +" + (PerchUnits() - before) + " \"" + string.Join(" | ", MessageLog.GetRecent(1)) + "\"");
                var up = Actions(trap).FirstOrDefault(row => row.Name == "TakeUpFixture" && !row.IsDisabled)
                    ?? Actions(trap).FirstOrDefault(row => row.Display.StartsWith("take up", StringComparison.Ordinal) && !row.IsDisabled);
                log.Add("take up offered: " + (up != null));
                if (up != null) log.Add("taken up: " + Act(trap, up.Command) + ", back in pack: " + Pack.Objects.Contains(trap));
                foreach (var perch in Pack.Objects.Where(item => item.BlueprintName == FishTrapPart.FishBlueprint).ToArray()) Pack.RemoveObject(perch);
                if (Pack.Objects.Contains(trap)) Pack.RemoveObject(trap);
                return string.Join("\n", log);
            }
            string bought = Shape("CampFishTrap", PondY0, out int boughtCapacity);
            string woven = Shape("WovenFishTrap", PondY0 + 3, out int wovenCapacity);
            TestContext.WriteLine("-- bought\n" + bought + "\n-- woven\n" + woven);
            Assert.AreEqual(bought, woven, "the two traps must read and behave alike");
            Assert.That(bought, Does.Contain("arrival mentions catch: True").And.Contain("take: True +1").And.Contain("taken up: True, back in pack: True"));
            Assert.AreEqual((4, 2), (boughtCapacity, wovenCapacity), "capacity is the one authored difference");
        }
    }
}

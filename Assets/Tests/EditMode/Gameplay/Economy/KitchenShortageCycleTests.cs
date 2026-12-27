using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The second half of the December 6 kitchen experiment: not "does one delivery pay
    /// more", but "does the shortage close and reopen on its own". One catch is earned at
    /// a real Stump pond, carried to the real seed-64 Morrowfast, booked, delivered,
    /// cooked by Sella's ordinary kitchen behaviour, bought back over the counter, and
    /// the shortage is checked again after a save round trip.
    ///
    /// A deterministic self-auditing bench (CLAUDE.md §Deterministic Self-Auditing
    /// Scenarios): the printed tables are the measurements, the assertions are the gates.
    /// Everything here runs through authored content, real pathing, the real cooking
    /// service and real transactions. What it cannot do is play: see the per-test notes
    /// on which steps needed a controlled purse.
    /// </summary>
    public sealed class KitchenShortageCycleTests
    {
        private const string Cook = "southern-food-vendor", Stove = "inn-outdoor-stove";
        private const int StartX = 21, StartY = 15;   // the authored west-bank camp verge
        private const int PostX = 26, PostY = 15;     // the west bridge loading point
        private const int MorrowfastWX = 3, MorrowfastWY = 6;
        private EntityFactory factory, previousTraderFactory, previousRestockFactory, previousReaction, previousHarvest;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTraderFactory = TraderPart.Factory;
            previousRestockFactory = TraderRestockSystem.Factory;
            previousReaction = MaterialReactionResolver.Factory;
            previousHarvest = HarvestablePart.Factory;
            previousRng = TraderPart.Rng;
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            TraderPart.Factory = factory;
            TraderRestockSystem.Factory = factory;
            MaterialReactionResolver.Factory = factory;
            HarvestablePart.Factory = factory;
            TraderPart.Rng = new System.Random(64);
            FactionManager.Initialize();
            PlayerReputation.Reset();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTraderFactory;
            TraderRestockSystem.Factory = previousRestockFactory;
            MaterialReactionResolver.Factory = previousReaction;
            HarvestablePart.Factory = previousHarvest;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests();
            PlayerReputation.Reset();
            FactionManager.Reset();
            SettlementRuntime.ActiveZone = null;
        }

        // ════════════════════════════════════════════════════════════════════
        // Fixture
        // ════════════════════════════════════════════════════════════════════

        private sealed class Run
        {
            public OverworldZoneManager Manager;
            public Zone Zone;
            public Entity Player, Sella, Stove, Post, Courier;
            public MerchantPickupPart Order;
            public MerchantKitchenPart Kitchen;
            public InventoryPart Shelf;
        }

        /// <summary>Morrowfast as generated, with the player on the west-bank verge.</summary>
        private Run Arrive(OverworldZoneManager manager = null, Entity arriving = null)
        {
            manager ??= new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var player = arriving ?? factory.CreateEntity("Player");
            Assert.IsTrue(zone.AddEntity(player, StartX, StartY), "the authored west-bank verge must be standable");
            if (arriving == null) TradeSystem.SetDrams(player, 0);
            var sella = MorrowfastSceneRuntime.FindOwner(zone, Cook);
            var run = new Run
            {
                Manager = manager, Zone = zone, Player = player, Sella = sella,
                Stove = MorrowfastSceneRuntime.FindOwner(zone, Stove),
                Post = zone.GetCell(PostX, PostY).Objects.Single(item => item.ID == "morrowfast-west-bridge-loading-point"),
                Courier = zone.GetReadOnlyEntities().Single(item => item.ID == WestBankProduceCourierPart.CourierId),
                Order = sella.GetPart<MerchantPickupPart>(),
                Kitchen = sella.GetPart<MerchantKitchenPart>(),
                Shelf = sella.GetPart<InventoryPart>()
            };
            Assert.IsNotNull(run.Order, "the west-bridge pickup must exist");
            Assert.IsNotNull(run.Kitchen, "the Second Bowl kitchen must exist");
            Assert.IsNotNull(run.Stove, "the inn's outdoor stove must exist");
            return run;
        }

        private Entity Catch(Run run, int size)
        {
            var perch = factory.CreateEntity(FishTrapPart.FishBlueprint);
            perch.GetPart<StackerPart>().StackCount = size;
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().AddObject(perch));
            return perch;
        }

        private InventoryAction[] Rows(Run run, Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, run.Zone.GetEntityCell(target), run.Player)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();

        private bool Act(Run run, Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), run.Player, run.Zone).Success;

        /// <summary>Book the lot at the public loading point, walk the courier, collect the payout.</summary>
        private (int quoted, int paid, int turns, string display) Deliver(Run run)
        {
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1), "the player must reach the post");
            var terms = Rows(run, run.Post, "MerchantHandoff|");
            Assert.AreEqual(1, terms.Length, "the post must offer exactly one booking; it offered: "
                + string.Join(" / ", WorldInteractionSystem.GatherCellActions(run.Post,
                    run.Zone.GetEntityCell(run.Post), run.Player).Select(row => $"[{row.Display}] {row.Hint}")));
            var term = terms[0];
            Assert.IsTrue(Act(run, run.Post, term.Command), $"booking: {term.Display}");
            int quoted = run.Order.Price, turns = 0;
            for (; turns < 160 && run.Order.Phase != MerchantPickupPhase.Delivered; turns++) AIBoredEvent.Check(run.Courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, run.Order.Phase, "the courier must complete the route");
            var (sx, sy) = run.Zone.GetEntityPosition(run.Sella);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, sx, sy + 1) || run.Zone.MoveEntity(run.Player, sx + 1, sy),
                "the player must be able to reach Sella to collect");
            int before = TradeSystem.GetDrams(run.Player);
            Assert.IsTrue(Act(run, run.Sella, Rows(run, run.Sella, "MerchantPickupPay|").Single().Command), "collecting");
            return (quoted, TradeSystem.GetDrams(run.Player) - before, turns, term.Display);
        }

        private int RawOnShelf(Run run) => run.Shelf.Objects
            .Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        private int ServingsOnShelf(Run run) => run.Shelf.Objects
            .Where(item => item?.BlueprintName == "RoastedLakePerch")
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        /// <summary>Let Sella run her ordinary kitchen behaviour until she has cooked, or give up.</summary>
        private bool LetHerCook(Run run, int turns = 80)
        {
            int before = ServingsOnShelf(run);
            for (int turn = 0; turn < turns; turn++)
            {
                AIBoredEvent.Check(run.Sella);
                if (ServingsOnShelf(run) > before) return true;
            }
            return false;
        }

        /// <summary>Buy one serving over the counter at the ordinary rate.</summary>
        private (bool bought, int price) BuyAServing(Run run)
        {
            var serving = run.Shelf.Objects.FirstOrDefault(item => item?.BlueprintName == "RoastedLakePerch");
            if (serving == null) return (false, 0);
            int price = TradeSystem.GetBuyPrice(serving, TradeSystem.GetTradePerformance(run.Player), run.Sella, 1);
            int before = TradeSystem.GetDrams(run.Player);
            bool bought = TradeSystem.BuyFromTrader(run.Player, run.Sella, serving);
            return (bought, bought ? before - TradeSystem.GetDrams(run.Player) : price);
        }

        // ════════════════════════════════════════════════════════════════════
        // The catch: the only fishable water in the world is Stump spray
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Where a catch can actually come from. SprayPool is the one FishWater blueprint
        /// and StumpCompositionPlan / StumpFormationBuilder are the only placers, so the
        /// supply end of this trade is Stump country and the demand end is Morrowfast.
        /// Travel is measured on the world map, which is what the player pays.
        /// </summary>
        [Test]
        public void Receipts_WhereTheCatchComesFrom()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var map = manager.WorldMap;
            var stump = new List<(int x, int y, int away)>();
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    if (map.GetBiome(x, y) == BiomeType.Stump)
                        stump.Add((x, y, Math.Max(Math.Abs(x - MorrowfastWX), Math.Abs(y - MorrowfastWY))));
            stump.Sort((a, b) => a.away.CompareTo(b.away));

            TestContext.WriteLine($"seed 64: {stump.Count} Stump cells on the 20x20 map."
                + $" Morrowfast is {MorrowfastWX},{MorrowfastWY}.");
            TestContext.WriteLine($"nearest Stump cells: {string.Join(", ", stump.Take(6).Select(c => $"{c.x},{c.y} ({c.away} away)"))}");
            TestContext.WriteLine("");
            TestContext.WriteLine("zone            structural  drawable  pond found  shore    pond stock");

            int found = 0;
            foreach (var (x, y, away) in stump.Take(8))
            {
                string id = $"Overworld.{x}.{y}.0";
                Zone zone;
                try { zone = manager.GetZone(id); }
                catch (Exception error) { TestContext.WriteLine($"{id,-15} generation failed: {error.GetType().Name}"); continue; }
                if (zone == null) continue;
                manager.SetActiveZone(zone);
                int structural = 0, drawable = 0;
                (int x, int y) shore = (-1, -1);
                for (int cx = 0; cx < Zone.Width; cx++)
                    for (int cy = 0; cy < Zone.Height; cy++)
                    {
                        if (FishPond.StructuralAt(zone, cx, cy) == null) continue;
                        structural++;
                        if (FishPond.PoolAt(zone, cx, cy) == null) continue;
                        drawable++;
                        if (shore.x >= 0) continue;
                        for (int dx = -1; dx <= 1 && shore.x < 0; dx++)
                            for (int dy = -1; dy <= 1 && shore.x < 0; dy++)
                                if (zone.InBounds(cx + dx, cy + dy) && FishPond.StructuralAt(zone, cx + dx, cy + dy) == null
                                    && zone.GetCell(cx + dx, cy + dy) is { IsInterior: false } dry
                                    && !dry.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true })
                                    && FishPond.TryFind(zone, cx + dx, cy + dy, out _))
                                    shore = (cx + dx, cy + dy);
                    }
                bool pond = shore.x >= 0;
                string left = "-";
                if (pond)
                {
                    FishPond.TryFind(zone, shore.x, shore.y, out var anchor);
                    left = FishStockPart.For(zone, anchor, 0) is { } stock ? $"{stock.Available}/{stock.Capacity} fish" : "unset";
                    found++;
                }
                TestContext.WriteLine($"{id,-15} {structural,10} {drawable,9} {(pond ? "yes" : "no"),11}"
                    + $"  {(pond ? $"{shore.x},{shore.y}" : "-"),-7} {left}");
            }
            TestContext.WriteLine("");
            TestContext.WriteLine("SprayPool is the only FishWater blueprint in Objects.json and only the Stump");
            TestContext.WriteLine("builders place it, so every lake perch in the world is carried out of Stump country,");
            TestContext.WriteLine("one world-map step from Morrowfast on this seed. A pond's stock is finite and shared");
            TestContext.WriteLine($"by every trap on it: {FishStockPart.MinCapacity}-{FishStockPart.MaxCapacity} fish,"
                + $" one back every {FishStockPart.RegenTicks} ticks.");
            Assert.Greater(found, 0, "at least one nearby Stump zone must hold a fishable pond, or the catch has no source");
        }

        // ════════════════════════════════════════════════════════════════════
        // The whole trade, from the pond to the payout
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The audit asked for the run from an earned catch. This earns it: a bought trap
        /// set down on a real Stump shore through the ordinary set-down verb, a day of the
        /// real clock, the ordinary take verb, then one world-map step to Morrowfast and
        /// the shortage booking. Nothing is handed to the player except the trap.
        /// </summary>
        [Test]
        public void Receipts_FromAStumpCatchToTheSecondBowl()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var map = manager.WorldMap;
            var candidates = new List<(int x, int y, int away)>();
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    if (map.GetBiome(x, y) == BiomeType.Stump)
                        candidates.Add((x, y, Math.Max(Math.Abs(x - MorrowfastWX), Math.Abs(y - MorrowfastWY))));
            candidates.Sort((a, b) => a.away.CompareTo(b.away));

            Zone pond = null;
            Entity player = factory.CreateEntity("Player");
            (int x, int y) stand = (-1, -1);
            int away = -1;
            foreach (var (x, y, distance) in candidates.Take(8))
            {
                var zone = manager.GetZone($"Overworld.{x}.{y}.0");
                if (zone == null) continue;
                manager.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                for (int cx = 1; cx < Zone.Width - 1 && stand.x < 0; cx++)
                    for (int cy = 1; cy < Zone.Height - 1 && stand.x < 0; cy++)
                        if (FishPond.StructuralAt(zone, cx, cy) == null && FishPond.TryFind(zone, cx, cy, out _)
                            && zone.GetCell(cx, cy) is { IsInterior: false } dry
                            && !dry.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true })
                            && zone.AddEntity(player, cx, cy))
                        { stand = (cx, cy); pond = zone; away = distance; }
                if (pond != null) break;
            }
            Assert.IsNotNull(pond, "a Stump zone with a fishable shore must exist within 8 of the nearest");

            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = 400;
            var trap = factory.CreateEntity("CampFishTrap");
            Assert.IsTrue(pack.AddObject(trap), "the player carries the trap in");
            // The trap's blueprint worth, which is NOT a price anyone pays: Morrowfast's
            // own mended trap is staged at 12 and retails at 35 through a real purchase.
            // See FishingLivelihoodReceiptsTests.Receipts_WhatTheEntryIntoFishingCosts.
            int blueprintWorth = TradeSystem.GetItemValue(trap);
            const int MendedRetail = 35;
            var setDown = InventorySystem.GetActions(player, trap)
                .Where(row => row.Name == "SetDownFixture" && !row.IsDisabled).ToArray();
            TestContext.WriteLine($"{pond.ZoneID} ({away} world step{(away == 1 ? "" : "s")} from Morrowfast),"
                + $" standing {stand.x},{stand.y} on the shore.");
            TestContext.WriteLine($"this generic camp trap's blueprint worth is {blueprintWorth} drams, which no"
                + $" counter charges; Orrit's mended trap retails at {MendedRetail}. Set-down rows offered here:"
                + $" {(setDown.Length == 0 ? "none" : string.Join(", ", setDown.Select(row => row.Display)))}");
            Assert.IsNotEmpty(setDown, "the ordinary set-down verb has to offer the shore");
            Assert.IsTrue(InventorySystem.PerformAction(player, trap, setDown[0].Command, pond), "setting the trap down");
            var rig = trap.GetPart<FishTrapPart>();
            var (tx, ty) = pond.GetEntityPosition(trap);
            TestContext.WriteLine($"the trap stands at {tx},{ty}; one fish every"
                + $" {FishTrapPart.CatchTicks} ticks, up to {FishTrapPart.MaxHeld}");

            TurnManager.Active.AdvanceClock(WorldClock.DayLengthTicks);
            if (Math.Max(Math.Abs(tx - stand.x), Math.Abs(ty - stand.y)) > 1)
            {
                pond.RemoveEntity(player);
                Assert.IsTrue(pond.AddEntity(player, stand.x, stand.y));
            }
            var take = WorldInteractionSystem.GatherActions(trap, player).SingleOrDefault(row => row.Name == FishTrapPart.Command);
            TestContext.WriteLine($"after one day the trap holds {rig.HeldNow(pond, WorldClock.CurrentTick)};"
                + $" take row: {(take == null ? "none" : take.Display)}");
            Assert.IsNotNull(take, "the ordinary take verb has to be there after a day");
            Assert.IsTrue(InventorySystem.PerformAction(player, trap, take.Command, pond), "taking the catch");
            int caught = pack.Objects.Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            TestContext.WriteLine($"the player now carries {caught} lake perch, earned, with"
                + $" {TradeSystem.GetDrams(player)} drams");
            Assert.Greater(caught, 0, "a day on a stocked pond must produce a catch");

            // ── one world-map step east, then the booking ──────────────────
            Assert.IsTrue(pond.RemoveEntity(player), "the player leaves the pond behind");
            var run = Arrive(manager, player);
            TestContext.WriteLine("");
            TestContext.WriteLine($"carried {away} world step{(away == 1 ? "" : "s")} to Morrowfast and left on the"
                + $" west bank {StartX},{StartY}. Sella holds {RawOnShelf(run)} raw perch.");
            Assert.IsTrue(run.Kitchen.IsOutOfStock(), "the kitchen is short, as generated");
            var receipt = Deliver(run);
            TestContext.WriteLine($"booking row: \"{receipt.display}\"");
            TestContext.WriteLine($"quoted {receipt.quoted}, paid {receipt.paid}, after {receipt.turns} courier turns;"
                + $" the player leaves with {TradeSystem.GetDrams(run.Player)} drams");
            TestContext.WriteLine($"{caught} earned perch paid {receipt.paid}; against the {MendedRetail}-dram"
                + $" measured price of Morrowfast's mended trap that is"
                + $" {(receipt.paid > 0 ? Math.Ceiling(MendedRetail / (double)receipt.paid).ToString("0") : "-")}"
                + " whole deliveries to recover the purchase.");
            Assert.AreEqual(receipt.quoted, receipt.paid, "the quote and the payment have to agree");
            Assert.AreEqual(caught, RawOnShelf(run), "the exact catch reached her shelf");
        }

        // ════════════════════════════════════════════════════════════════════
        // The cycle
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// One shortage, closed and reopened. Every figure below is read off the live
        /// objects: the quote from the booking row, the payout from the player's purse,
        /// the stock from Sella's shelf, and the second quote from the same route.
        /// </summary>
        [Test]
        public void Receipts_OneShortageClosedAndReopened()
        {
            var run = Arrive();
            Catch(run, 3);
            var reader = new DescribeContext { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) };
            TestContext.WriteLine("Morrowfast seed 64, Second Bowl. Sella starts with"
                + $" {RawOnShelf(run)} raw perch and {ServingsOnShelf(run)} servings"
                + $" on a {TradeSystem.GetDrams(run.Sella)}-dram purse.");
            TestContext.WriteLine($"reader before booking: {run.Kitchen.DescribeState(reader)}");
            TestContext.WriteLine("");
            TestContext.WriteLine("step                                   quote  paid  raw  servings  her purse  player");

            void Line(string label, string quote, int paid) => TestContext.WriteLine(
                $"{label,-38} {quote,5} {paid,5} {RawOnShelf(run),4} {ServingsOnShelf(run),9}"
                + $" {TradeSystem.GetDrams(run.Sella),10} {TradeSystem.GetDrams(run.Player),7}");

            // ── 1. The shortage delivery ───────────────────────────────────
            Assert.IsTrue(run.Kitchen.IsOutOfStock(), "the authored kitchen starts with nothing to cook");
            var first = Deliver(run);
            Line("1. deliver 3 perch (shortage)", first.quoted.ToString(), first.paid);
            TestContext.WriteLine($"     booking row read: \"{first.display}\" ({first.turns} courier turns,"
                + $" {run.Order.Fare}-dram fare paid by Sella)");
            Assert.AreEqual(15, first.quoted, "three perch against an empty kitchen are worth their full 15");
            Assert.AreEqual(first.quoted, first.paid, "and the player is paid exactly what the row showed");
            Assert.AreEqual(3, RawOnShelf(run), "the exact three fish reached her shelf");
            Assert.IsFalse(run.Kitchen.IsOutOfStock(), "which closes the shortage");

            // ── 2. A second lot while she has raw fish ─────────────────────
            var second = Catch(run, 3);
            int rawRate = TradeSystem.GetSellPrice(second, TradeSystem.GetTradePerformance(run.Player), run.Sella);
            int rawOffered = MerchantKitchenPart.ShortageOffer(run.Sella, second, rawRate, 1000);
            Line("2. offer 3 more while raw fish sit", rawOffered.ToString(), 0);
            Assert.AreEqual(rawRate, rawOffered, "a stocked kitchen pays nothing over the counter rate");
            Assert.AreEqual(5, rawRate, "which is the ordinary 5");
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().RemoveObject(second), "keep the second lot out of the way");

            // ── 3. She cooks, on her own schedule ──────────────────────────
            Assert.IsTrue(LetHerCook(run), "Sella's ordinary kitchen behaviour must produce a serving");
            Line("3. she walks to the stove and cooks", "-", 0);
            TestContext.WriteLine($"     reader now: {run.Kitchen.DescribeState(reader)}");
            Assert.AreEqual(1, ServingsOnShelf(run), "one serving at a time");
            Assert.AreEqual(2, RawOnShelf(run), "and one raw fish spent");

            // ── 4. A third lot while a serving sits ────────────────────────
            var third = Catch(run, 3);
            int servingRate = TradeSystem.GetSellPrice(third, TradeSystem.GetTradePerformance(run.Player), run.Sella);
            Line("4. offer 3 more while a serving sits",
                MerchantKitchenPart.ShortageOffer(run.Sella, third, servingRate, 1000).ToString(), 0);
            Assert.AreEqual(servingRate, MerchantKitchenPart.ShortageOffer(run.Sella, third, servingRate, 1000),
                "a cooked serving is stock too, so the counter rate still stands");
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().RemoveObject(third));

            // ── 5. The town eats through it ────────────────────────────────
            // Controlled setup: the only buyer of a merchant's stock in the game is the
            // player, and one serving costs the whole 15-dram payout at ordinary standing.
            // Clearing her shelf therefore needs a purse the delivery did not provide.
            TradeSystem.SetDrams(run.Player, TradeSystem.GetDrams(run.Player) + 60);
            TestContext.WriteLine("     [controlled] +60 drams so the shelf can be cleared over the counter");
            int servings = 0, spent = 0;
            for (int round = 0; round < 6 && !run.Kitchen.IsOutOfStock(); round++)
            {
                var (bought, price) = BuyAServing(run);
                if (bought) { servings++; spent += price; Line($"5.{servings} buy a serving back", price.ToString(), -price); }
                else if (!LetHerCook(run)) break;
            }
            TestContext.WriteLine($"     the player bought {servings} servings for {spent} drams"
                + $" ({(servings > 0 ? (spent / (double)servings).ToString("0.0") : "-")} each)");
            Assert.AreEqual(3, servings, "all three fish come back over the counter as servings");
            Assert.AreEqual(0, RawOnShelf(run), "nothing raw left");
            Assert.AreEqual(0, ServingsOnShelf(run), "and nothing cooked left");
            Assert.IsTrue(run.Kitchen.IsOutOfStock(), "so the shortage reopens");

            // ── 6. Continue, then the next delivery ────────────────────────
            var saved = PartRoundTripHelper.RoundTripEntityWithBodies(run.Sella).GetPart<MerchantKitchenPart>();
            Assert.IsNotNull(saved, "the kitchen must survive Continue");
            Assert.IsTrue(saved.IsOutOfStock(), "and come back still empty");
            var fourth = Catch(run, 3);
            int reopened = MerchantKitchenPart.ShortageOffer(run.Sella, fourth,
                TradeSystem.GetSellPrice(fourth, TradeSystem.GetTradePerformance(run.Player), run.Sella), 1000);
            Line("6. offer 3 after Continue", reopened.ToString(), 0);
            Assert.AreEqual(15, reopened, "the premium is back, because the kitchen is empty again");
            TestContext.WriteLine("");
            TestContext.WriteLine($"end state: raw {RawOnShelf(run)}, servings {ServingsOnShelf(run)},"
                + $" her purse {TradeSystem.GetDrams(run.Sella)}, player {TradeSystem.GetDrams(run.Player)}");
            TestContext.WriteLine($"reader at the end: {run.Kitchen.DescribeState(reader)}");
        }

        // ════════════════════════════════════════════════════════════════════
        // Gates
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// A cooked serving holds the shortage closed just as raw fish do. Without this a
        /// player could sell three fish at the premium, wait for her to cook, and sell
        /// three more at the premium while the first batch was still on the shelf.
        /// </summary>
        [Test]
        public void ACookedServingHoldsTheOrdinaryRateJustAsRawFishDo()
        {
            var run = Arrive();
            Assert.IsTrue(run.Shelf.AddObject(factory.CreateEntity("RoastedLakePerch")), "put one serving on the shelf");
            Assert.IsFalse(run.Kitchen.IsOutOfStock(), "a serving is stock");
            var lot = Catch(run, 3);
            int ordinary = TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(run.Player), run.Sella);
            Assert.AreEqual(ordinary, MerchantKitchenPart.ShortageOffer(run.Sella, lot, ordinary, 1000));
            Assert.IsEmpty(Rows(run, run.Post, "MerchantHandoff|").Where(row => row.Display.Contains("15 drams")),
                "and no row offers the premium");
        }

        /// <summary>
        /// The whole premium is one delivery wide: booking is refused while an order is in
        /// flight and while a payout is uncollected, so the route cannot be run twice over
        /// the same shortage.
        /// </summary>
        [Test]
        public void TheRouteCannotBeBookedTwiceOverOneShortage()
        {
            var run = Arrive();
            Catch(run, 3);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            Assert.IsTrue(Act(run, run.Post, Rows(run, run.Post, "MerchantHandoff|").Single().Command));
            Catch(run, 3);
            Assert.IsEmpty(Rows(run, run.Post, "MerchantHandoff|"), "no second booking while one is in flight");

            for (int turn = 0; turn < 160 && run.Order.Phase != MerchantPickupPhase.Delivered; turn++)
                AIBoredEvent.Check(run.Courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, run.Order.Phase);
            Assert.Greater(run.Order.Payout, 0, "the payout is waiting");
            Assert.IsEmpty(Rows(run, run.Post, "MerchantHandoff|"), "and none while the payout is uncollected");
        }

        /// <summary>
        /// What an unguided player can actually read on the way in. Recorded as text, at
        /// real distances, because the audit asked whether the offer is discoverable
        /// without being told where to go.
        /// </summary>
        [Test]
        public void Receipts_WhatNamesTheOfferOnTheWayIn()
        {
            var run = Arrive();
            string Reader(Entity target)
            {
                var lines = new List<string>();
                StateReader.Collect(target, true, run.Zone, run.Zone.GetEntityCell(target), run.Player, lines);
                return string.Join(" ", lines.Select(line => line?.Trim()).Where(line => !string.IsNullOrEmpty(line)));
            }
            int Away(Entity target)
            {
                var (x, y) = run.Zone.GetEntityPosition(target);
                return Math.Max(Math.Abs(x - StartX), Math.Abs(y - StartY));
            }

            TestContext.WriteLine($"Arriving at the west bank {StartX},{StartY} with a catch and no instructions.");
            TestContext.WriteLine("");
            foreach (var (label, target) in new[] { ("the loading post", run.Post), ("Sella", run.Sella) })
                TestContext.WriteLine($"{label} ({Away(target)} cells out): {Reader(target)}\n");
            var naming = run.Zone.GetReadOnlyEntities()
                .Where(item => item != null && Reader(item).IndexOf("lake perch", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(Away).ToArray();
            TestContext.WriteLine($"everything whose reader text says \"lake perch\": {naming.Length}");
            foreach (var item in naming)
                TestContext.WriteLine($"  {Away(item),3} cells  {item.GetDisplayName()}");
            Assert.That(Reader(run.Post), Does.Contain("Sella"), "the sign has to name the buyer, or nothing does");
        }
        // ════════════════════════════════════════════════════════════════════
        // Downstream consumption: the settlement eats what the player delivers
        // ════════════════════════════════════════════════════════════════════

        [Test]
        public void TheSecondBowlStoveThawsTheTravelersFishAndDriesTheirCoat()
        {
            var run = Arrive();
            Assert.True(run.Zone.RemoveEntity(run.Player));
            Assert.True(run.Zone.AddEntity(run.Player, 48, 20));
            var pack = run.Player.GetPart<InventoryPart>();
            var blade = factory.CreateEntity("FrozenCutlassPerch");
            var cloak = factory.CreateEntity("Cloak");
            Assert.True(pack.AddObject(blade));
            Assert.True(pack.AddObject(cloak));
            Assert.True(cloak.ApplyEffect(new WetEffect(1)));
            var rows = WorldInteractionSystem.GatherActions(run.Stove, run.Player);
            Assert.That(rows.Select(row => row.Name), Does.Contain("ThawFishBlade"));
            Assert.That(rows.Select(row => row.Name), Does.Contain("DryGear"));
            Assert.False(rows.Any(row => row.Name == "FeedCookingFire"));
            string thaw = rows.Single(row => row.Name == "ThawFishBlade").Command;
            string dry = rows.Single(row => row.Name == "DryGear").Command;
            Assert.True(InventorySystem.PerformAction(run.Player, run.Stove, dry, run.Zone));
            Assert.That(cloak.GetEffect<WetEffect>()?.Moisture ?? 0, Is.LessThan(1f));
            Assert.True(InventorySystem.PerformAction(run.Player, run.Stove, thaw, run.Zone));
            Assert.False(pack.Objects.Contains(blade));
            var fish = pack.Objects.Single(item => item.BlueprintName == "CutlassPerch");
            Assert.True(CookingService.TryCook(run.Player, fish, run.Zone, factory));
            Assert.AreEqual(1, pack.Objects.Count(item => item.BlueprintName == "RoastedCutlassPerch"));
        }

        [Test]
        public void CutlassCatchTravelsFromBridgeToStoveToANeighboursMeal()
        {
            var run = Arrive();
            var cutlass = factory.CreateEntity("CutlassPerch");
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().AddObject(cutlass));
            var reader = new DescribeContext { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) };
            Assert.That(run.Kitchen.DescribeState(reader), Does.Contain("cutlass perch"));
            var delivery = Deliver(run);
            Assert.AreEqual(5, delivery.paid);
            Assert.That(delivery.display, Does.Contain("cutlass perch"));
            Assert.That(run.Shelf.Objects, Does.Contain(cutlass));
            for (int turn = 0; turn < 80 && run.Shelf.Objects.Contains(cutlass); turn++)
                AIBoredEvent.Check(run.Sella);
            var dish = run.Shelf.Objects.Single(item => item.BlueprintName == "RoastedCutlassPerch");
            Assert.That(run.Kitchen.DescribeState(reader), Does.Contain("roasted cutlass perch"));
            Assert.That(run.Shelf.Objects.Any(item => item.BlueprintName == "RoastedLakePerch"), Is.False);
            Assert.IsFalse(run.Kitchen.IsOutOfStock());
            int previous = run.Kitchen.Served;
            TownTurns(run, 400, untilEmpty: true);
            Assert.AreEqual(previous + 1, run.Kitchen.Served);
            Assert.IsFalse(run.Shelf.Objects.Contains(dish));
            Assert.IsTrue(run.Kitchen.IsOutOfStock());
        }

        [Test]
        public void AReservedRoastAndASpoiledCatchDoNotCloseTheKitchenShortage()
        {
            var run = Arrive();
            var fish = factory.CreateEntity("CutlassPerch");
            fish.GetPart<CookablePart>().Into = "RoastedLakePerch";
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().AddObject(fish));
            Assert.AreEqual(2, MerchantKitchenPart.ShortageOffer(run.Sella, fish, 2, 1000));
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            Assert.IsEmpty(Rows(run, run.Post, "MerchantHandoff|"), "the kitchen cannot cook this catch as offered");
            var reserved = factory.CreateEntity("RoastedLakePerch");
            reserved.SetTag("NoTrade");
            Assert.IsTrue(run.Shelf.AddObject(reserved));
            Assert.IsTrue(run.Kitchen.IsOutOfStock());
            TownTurns(run, 30);
            Assert.AreEqual(0, run.Kitchen.Served);
            Assert.That(run.Shelf.Objects, Does.Contain(reserved));
        }

        private SettlementMealPatronPart[] Patrons(Run run) => MorrowfastContent.SecondBowlPatrons
            .Select(id => MorrowfastSceneRuntime.FindOwner(run.Zone, id)?.GetPart<SettlementMealPatronPart>())
            .Where(part => part != null).ToArray();

        /// <summary>
        /// Ordinary settlement turns: the real TakeTurn event on the cook and on every
        /// patron, which is what the turn manager fires in play, so their whole goal stack
        /// runs — the kitchen work, the walk to the counter, and the walk back to work.
        /// Stops early once the kitchen has run out, and returns the turns it took.
        /// </summary>
        private int TownTurns(Run run, int turns, bool untilEmpty = false)
        {
            var patrons = Patrons(run);
            for (int turn = 1; turn <= turns; turn++)
            {
                run.Sella.FireEventAndRelease(GameEvent.New("TakeTurn"));
                run.Courier.FireEventAndRelease(GameEvent.New("TakeTurn"));
                foreach (var patron in patrons) patron.ParentEntity.FireEventAndRelease(GameEvent.New("TakeTurn"));
                TurnManager.Active.AdvanceClock(1);
                if (untilEmpty && run.Kitchen.IsOutOfStock() && turn > 24) return turn;
            }
            return turns;
        }

        /// <summary>
        /// The whole point of the shortage premium: that it comes back. Two cycles, and in
        /// neither of them does the player buy a thing. Sella cooks, her neighbours come
        /// and eat, the shelf empties, and the next lot of fish is wanted again.
        ///
        /// <para>Controlled: the fish are handed to the player rather than caught, because
        /// this bench is about the demand end — the earned catch is measured in
        /// Receipts_FromAStumpCatchToTheSecondBowl. Everything after the handover is
        /// ordinary: the public booking row, the real courier, Sella's own kitchen
        /// behaviour, the residents' own idle turns and real transactions.</para>
        /// </summary>
        [Test]
        public void Receipts_TwoCyclesClearedByTheNeighbours()
        {
            var run = Arrive();
            var patrons = Patrons(run);
            Assert.AreEqual(MorrowfastContent.SecondBowlPatrons.Length, patrons.Length,
                "every authored patron must have been wired to the Second Bowl");
            TestContext.WriteLine("Morrowfast seed 64. Who eats at the Second Bowl:");
            foreach (var patron in patrons)
                TestContext.WriteLine($"  {patron.ParentEntity.GetDisplayName(),-20} purse"
                    + $" {TradeSystem.GetDrams(patron.ParentEntity),4}  ->"
                    + $" {(TradeSystem.GetDrams(patron.ParentEntity) >= 5 ? "pays the dish's worth" : "fed by the common table")}");

            int playerStart = TradeSystem.GetDrams(run.Player), sellaStart = TradeSystem.GetDrams(run.Sella);
            TestContext.WriteLine("");
            TestContext.WriteLine("cycle  step                               raw  cooked  eaten  her purse  player");
            int eatenTotal = 0, delivered = 0;

            for (int cycle = 1; cycle <= 2; cycle++)
            {
                Assert.IsTrue(run.Kitchen.IsOutOfStock(), $"cycle {cycle} must open on a short kitchen");
                var reader = run.Kitchen.DescribeState(new DescribeContext
                { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });
                TestContext.WriteLine($"{cycle,5}  reader: {reader}");

                Catch(run, 3);
                var receipt = Deliver(run);
                delivered += 3;
                TestContext.WriteLine($"{cycle,5}  {"delivered 3 perch for " + receipt.quoted,-33}"
                    + $"  {RawOnShelf(run),3}  {ServingsOnShelf(run),6}  {run.Kitchen.Served,5}"
                    + $"  {TradeSystem.GetDrams(run.Sella),9}  {TradeSystem.GetDrams(run.Player),6}");
                Assert.AreEqual(receipt.quoted, receipt.paid, "the quote is the payment");
                Assert.AreEqual(15, receipt.quoted, "a short kitchen pays three perch their full worth");

                // Ordinary settlement turns: she cooks, they come and eat, the shelf empties.
                int servedBefore = run.Kitchen.Served;
                int took = TownTurns(run, WorldClock.DayLengthTicks, untilEmpty: true);
                TestContext.WriteLine($"{cycle,5}  {"after " + took + " ordinary town turns",-33}"
                    + $"  {RawOnShelf(run),3}  {ServingsOnShelf(run),6}  {run.Kitchen.Served,5}"
                    + $"  {TradeSystem.GetDrams(run.Sella),9}  {TradeSystem.GetDrams(run.Player),6}");
                eatenTotal = run.Kitchen.Served;
                Assert.Greater(run.Kitchen.Served, servedBefore, $"cycle {cycle}: the neighbours must have eaten");
                Assert.IsTrue(run.Kitchen.IsOutOfStock(),
                    $"cycle {cycle}: eating through the stock must reopen the shortage");
            }

            TestContext.WriteLine("");
            TestContext.WriteLine($"{delivered} perch delivered over two cycles; {eatenTotal} meals eaten by residents;"
                + $" the player bought back {0} of them.");
            TestContext.WriteLine($"the player is up {TradeSystem.GetDrams(run.Player) - playerStart} drams;"
                + $" Sella went from {sellaStart} to {TradeSystem.GetDrams(run.Sella)}.");
            foreach (var patron in patrons)
                TestContext.WriteLine($"  {patron.ParentEntity.GetDisplayName(),-20} ate {patron.Meals}, purse now"
                    + $" {TradeSystem.GetDrams(patron.ParentEntity)}");

            Assert.AreEqual(30, TradeSystem.GetDrams(run.Player) - playerStart,
                "two full-worth deliveries, nothing bought back");
            Assert.AreEqual(eatenTotal, patrons.Sum(patron => patron.Meals),
                "every meal the counter served went to a resident");
            Assert.Less(TradeSystem.GetDrams(run.Sella), sellaStart,
                "and the cook really paid for them, out of her own purse");
        }

        /// <summary>
        /// A resident eats one meal a day and no more, however long the kitchen is stocked:
        /// the cadence is what keeps demand finite instead of a drain.
        /// </summary>
        [Test]
        public void AResidentEatsOnceADayAndNoMore()
        {
            var run = Arrive();
            Catch(run, 3);
            Deliver(run);
            TownTurns(run, WorldClock.DayLengthTicks / 3);
            var patrons = Patrons(run);
            int firstDay = patrons.Sum(patron => patron.Meals);
            Assert.Greater(firstDay, 0, "someone must eat on the first day");
            Assert.LessOrEqual(firstDay, patrons.Length, "nobody eats twice in one day");
            foreach (var patron in patrons)
                Assert.LessOrEqual(patron.Meals, 1, $"{patron.ParentEntity.GetDisplayName()} ate more than once in a day");
            TestContext.WriteLine($"{firstDay} meals among {patrons.Length} residents in the first third of a day;"
                + $" next sittings at {string.Join(", ", patrons.Select(p => p.NextMealTick))}"
                + $" (now {WorldClock.CurrentTick}, a day is {WorldClock.DayLengthTicks}).");
        }

        /// <summary>
        /// The counter's reader is where the player sees that supplying it mattered.
        /// </summary>
        [Test]
        public void TheCounterSaysHowManyMealsTheDeliveriesHaveFed()
        {
            var run = Arrive();
            string Reader() => run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });
            Assert.That(Reader(), Does.Not.Contain("Neighbours"), "nothing to report before any delivery");
            Catch(run, 3);
            Deliver(run);
            TownTurns(run, WorldClock.DayLengthTicks / 4);
            TestContext.WriteLine(Reader());
            Assert.That(Reader(), Does.Contain($"Neighbours have taken {run.Kitchen.Served} meal"),
                "the reader must report what the deliveries fed");
        }

        /// <summary>
        /// The meal is a real transaction, not a stock deletion: one dish leaves the shelf,
        /// the drams of a resident who has them reach the cook, and a hungry resident is
        /// actually fed.
        /// </summary>
        [Test]
        public void APaidMealMovesOneDishAndItsWorthAndNothingElse()
        {
            var run = Arrive();
            Catch(run, 1);
            Deliver(run);
            Assert.IsTrue(LetHerCook(run), "she must cook the delivered fish");
            Assert.AreEqual(1, ServingsOnShelf(run));

            var paying = Patrons(run).Where(patron => TradeSystem.GetDrams(patron.ParentEntity) > 0).ToArray();
            Assert.IsNotEmpty(paying, "at least one resident must carry a purse, or nothing is ever paid");
            int shelfBefore = run.Shelf.Objects.Count, cookBefore = TradeSystem.GetDrams(run.Sella);
            var pursesBefore = Patrons(run).ToDictionary(patron => patron,
                patron => TradeSystem.GetDrams(patron.ParentEntity));

            TownTurns(run, 120);
            Assert.AreEqual(0, ServingsOnShelf(run), "the dish left the shelf");
            Assert.AreEqual(shelfBefore - 1, run.Shelf.Objects.Count, "exactly one item left it");
            Assert.AreEqual(1, run.Kitchen.Served);
            var ate = Patrons(run).Single(patron => patron.Meals == 1);
            int paid = pursesBefore[ate] - TradeSystem.GetDrams(ate.ParentEntity);
            TestContext.WriteLine($"{ate.ParentEntity.GetDisplayName()} ate and paid {paid};"
                + $" Sella {cookBefore} -> {TradeSystem.GetDrams(run.Sella)}");
            Assert.AreEqual(cookBefore + paid, TradeSystem.GetDrams(run.Sella), "what one paid is what she received");
            Assert.AreEqual(pursesBefore[ate] >= 5 ? 5 : 0, paid, "a resident pays the dish's own worth, or nothing");
            foreach (var patron in Patrons(run))
                if (patron != ate)
                    Assert.AreEqual(pursesBefore[patron], TradeSystem.GetDrams(patron.ParentEntity),
                        "nobody else paid for it");
        }

        /// <summary>
        /// A resident will not take a lot the player has already booked a porter for, and
        /// will not touch the raw fish: only a cooked dish off the counter's own shelf.
        /// </summary>
        [Test]
        public void ResidentsLeaveRawStockAndBookedCargoAlone()
        {
            var run = Arrive();
            Catch(run, 2);
            Deliver(run);
            Assert.AreEqual(2, RawOnShelf(run), "she is holding raw fish");
            var patrons = Patrons(run);
            for (int turn = 0; turn < 60; turn++)
                foreach (var patron in patrons) AIBoredEvent.Check(patron.ParentEntity);
            Assert.AreEqual(2, RawOnShelf(run), "raw fish is not a meal");
            Assert.AreEqual(0, run.Kitchen.Served, "and nothing was served");
            Assert.IsTrue(patrons.All(patron => patron.Meals == 0));
        }

        /// <summary>
        /// The paid branch, pinned on the one resident who carries a purse. Orrit the rope
        /// mender has 300 drams of his own, and a meal costs him what the dish is worth —
        /// no haggling between neighbours. Nothing is minted: his drams are the cook's
        /// takings, and the four purses are all the demand there is until the restock
        /// floor tops anyone up.
        /// </summary>
        [Test]
        public void TheResidentWithAPurseActuallyPaysForTheirMeal()
        {
            var run = Arrive();
            var orrit = Patrons(run).Single(patron => TradeSystem.GetDrams(patron.ParentEntity) > 0);
            int his = TradeSystem.GetDrams(orrit.ParentEntity), hers = TradeSystem.GetDrams(run.Sella);
            // Two lots in the same day: the three nearest neighbours clear the first,
            // and the rope mender at the far corner of the settlement gets the second.
            int spent = 0, took = 0;
            for (int lot = 1; lot <= 2 && orrit.Meals == 0; lot++)
            {
                Catch(run, run.Order.MaxUnits);
                int purse = TradeSystem.GetDrams(run.Sella);
                Deliver(run);
                spent += purse - TradeSystem.GetDrams(run.Sella);
                took += TownTurns(run, WorldClock.DayLengthTicks, untilEmpty: true);
            }
            int hersAfterBuying = hers - spent;

            int dish = TradeSystem.GetItemValue(factory.CreateEntity("RoastedLakePerch"), 1);
            TestContext.WriteLine($"{orrit.ParentEntity.GetDisplayName()} after {took} turns: ate {orrit.Meals},"
                + $" purse {his} -> {TradeSystem.GetDrams(orrit.ParentEntity)} (a dish is worth {dish})");
            TestContext.WriteLine($"Sella {hers} -> {hersAfterBuying} after buying {run.Kitchen.Served} fish"
                + $" -> {TradeSystem.GetDrams(run.Sella)} after serving {run.Kitchen.Served} meals");
            Assert.AreEqual(1, orrit.Meals, "he eats once");
            Assert.AreEqual(his - dish, TradeSystem.GetDrams(orrit.ParentEntity), "and pays the dish's worth");
            Assert.AreEqual(hersAfterBuying + dish, TradeSystem.GetDrams(run.Sella),
                "which is exactly what the cook took in: no other coin appeared");
            Assert.Greater(run.Kitchen.Served, 1, "the others ate too, on the common table");
        }

        /// <summary>
        /// A resident who has eaten comes back the next day — the cadence resumes rather
        /// than ending, which is what makes supplying the kitchen a living and not a
        /// one-off sale.
        /// </summary>
        [Test]
        public void AResidentComesBackTheNextDay()
        {
            var run = Arrive();
            Catch(run, 2);
            Deliver(run);
            TownTurns(run, WorldClock.DayLengthTicks, untilEmpty: true);
            int firstDay = run.Kitchen.Served;
            Assert.Greater(firstDay, 0, "someone ate on the first day");
            var fed = Patrons(run).Where(patron => patron.Meals > 0).ToArray();
            TestContext.WriteLine($"day 1: {firstDay} meals; next sittings"
                + $" {string.Join(", ", fed.Select(patron => patron.NextMealTick))} (now {WorldClock.CurrentTick})");

            TurnManager.Active.AdvanceClock(WorldClock.DayLengthTicks);
            Catch(run, 2);
            TestContext.WriteLine($"day 2 state: phase={run.Order.Phase} payout={run.Order.Payout}"
                + $" revision={run.Order.Revision} postItems={run.Post.GetPart<InventoryPart>().Objects.Count}"
                + $" sellaDrams={TradeSystem.GetDrams(run.Sella)}"
                + $" unable={TradeSystem.TraderUnableToTrade(run.Sella, out string why)}:{why}"
                + $" courierAt={run.Zone.GetEntityPosition(run.Courier)} courierCell={run.Zone.GetEntityCell(run.Courier) != null}"
                + $" postBlocked={LocalPorterReservationPart.Blocks(run.Post)}"
                + $" clock={WorldClock.CurrentTick} band={WorldClock.GetBand(WorldClock.CurrentTick)}");
            Deliver(run);
            int took = TownTurns(run, WorldClock.DayLengthTicks, untilEmpty: true);
            TestContext.WriteLine($"day 2: {run.Kitchen.Served - firstDay} more meals in {took} turns");
            Assert.Greater(run.Kitchen.Served, firstDay, "and they come back for supper the next day");
            Assert.IsTrue(fed.All(patron => patron.Meals >= 1));
        }

        /// <summary>
        /// Bounded processing: residents eat only in the zone the player is actually in.
        /// Leave Morrowfast with the counter stocked and nothing is eaten behind your
        /// back; come back and the table clears while you watch. One meal is ever pending
        /// however long you were away, so a week's absence is not a week's meals.
        /// </summary>
        [Test]
        public void NobodyEatsWhileTheZoneIsUnloaded()
        {
            var run = Arrive();
            Catch(run, 2);
            Deliver(run);
            Assert.IsTrue(LetHerCook(run), "she cooks the delivered fish");
            var patron = Patrons(run).First();
            Assert.IsNull(patron.Blocked(run.Zone), "while you are here, they would set out");

            var away = run.Manager.GetZone("Overworld.3.5.0");
            run.Manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            TestContext.WriteLine($"blocked while the player is one zone over: {patron.Blocked(run.Zone)}");
            Assert.AreEqual("cannot-walk", patron.Blocked(run.Zone));
            int before = run.Kitchen.Served;
            TownTurns(run, WorldClock.DayLengthTicks);
            Assert.AreEqual(before, run.Kitchen.Served, "an unloaded settlement eats nothing");

            run.Manager.SetActiveZone(run.Zone);
            SettlementRuntime.ActiveZone = run.Zone;
            TownTurns(run, 200, untilEmpty: true);
            TestContext.WriteLine($"on return, {run.Kitchen.Served - before} meals were taken while you watched");
            Assert.Greater(run.Kitchen.Served, before, "and clears it once you are back");
        }

        /// <summary>
        /// The daily loop: once the courier has walked back to the verge, the next lot can
        /// be booked, straight away or a day later. The quote needs the porter's own clear
        /// walk to the loading point, so a courier still standing at the buyer's elbow
        /// offers nothing until it has gone home — which ordinary turns see to.
        /// </summary>
        [TestCase(0)] [TestCase(1)] [TestCase(300)] [TestCase(1200)]
        public void ASecondLotCanBeBookedOnceTheCourierIsHome(int advance)
        {
            var run = Arrive();
            Catch(run, 2);
            Deliver(run);
            TownTurns(run, WorldClock.DayLengthTicks, untilEmpty: true);
            if (advance > 0) TurnManager.Active.AdvanceClock(advance);
            Catch(run, 2);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1), "the player must reach the post");
            var rows = Rows(run, run.Post, "MerchantHandoff|");
            TestContext.WriteLine($"{advance} ticks after the first round trip: {rows.Length} booking"
                + $" ({(rows.Length > 0 ? rows[0].Display : "none")}) at tick {WorldClock.CurrentTick}");
            Assert.AreEqual(1, rows.Length, "the next lot must be bookable");
        }

        // ════════════════════════════════════════════════════════════════════
        // §11 — the two figures, where the decision is made
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// A player standing at a short counter with fish in the pack could not see the
        /// gap between the counter rate and a delivery without walking to the loading
        /// point. Sella's own reader now names both for the lot actually carried.
        /// </summary>
        [Test]
        public void TheShortCounterNamesTheCounterRateAndTheDeliveryCeilingForWhatYouCarry()
        {
            var run = Arrive();
            string Reader() => run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });

            Assert.That(Reader(), Does.Not.Contain("You carry"),
                "with nothing in the pack there is nothing to compare");

            var lot = Catch(run, 4);
            double performance = TradeSystem.GetTradePerformance(run.Player);
            int counter = TradeSystem.GetSellPrice(lot, performance, run.Sella, 4);
            int worth = (int)(TradeSystem.GetItemValue(lot) * RegionalValue.Modifier(lot, run.Sella));
            string text = Reader();
            TestContext.WriteLine(text);
            // Four is more than one delivery takes. The reader used to say "up to 20
            // delivered" for the whole stack, a sale the loading point would not make.
            int most = run.Order.MaxUnits;
            int part = (int)(TradeSystem.GetItemValue(lot, most) * RegionalValue.Modifier(lot, run.Sella));
            Assert.That(text, Does.Contain("You carry 4 lake perch")
                .And.Contain($"{counter} drams over the counter for all 4")
                .And.Contain($"One delivery takes {most}: up to {part} drams, and you keep {4 - most}")
                .And.Contain("Deliveries start at west bridge loading point")
                .And.Not.Contain($"up to {worth}"));
            Assert.Greater(part, counter, "the gap is the whole reason to say it");
        }

        [Test]
        public void WhenDinersBlockTheNearestReturnMiraCanCollectFromAnotherSide()
        {
            var run = Arrive();
            var z = run.Zone;
            Catch(run, 2);
            // People leaving the Second Bowl can briefly lengthen a loaded walk.
            Assert.True(z.MoveEntity(run.Player, 27, 16));
            Assert.True(z.MoveEntity(MorrowfastSceneRuntime.FindOwner(z, "farra-sprig"), 41, 17));
            Assert.True(z.MoveEntity(MorrowfastSceneRuntime.FindOwner(z, "edden-brack"), 47, 22));
            Assert.True(z.MoveEntity(MorrowfastSceneRuntime.FindOwner(z, "east-robed-resident"), 48, 18));
            var approach = LocalPorterPart.Route(run.Courier, run.Post, z);
            var nearest = approach.Last();
            Assert.IsNull(LocalPorterPart.RouteToCell(run.Courier, z.GetEntityCell(run.Sella), z, plannedStart: nearest));

            var term = Rows(run, run.Post, "MerchantHandoff|").Single();
            Assert.True(z.MoveEntity(run.Player, 27, 14));
            Assert.False(Act(run, run.Post, term.Command), "the quoted landing is occupied");
            Assert.Zero(run.Order.Escrow);
            Assert.True(z.MoveEntity(run.Player, 27, 16));
            Assert.True(Act(run, run.Post, Rows(run, run.Post, "MerchantHandoff|").Single().Command));
            Assert.AreNotEqual((nearest.X, nearest.Y), (run.Order.LandingX, run.Order.LandingY));
            for (int turn = 0; turn < 100 && run.Order.Phase != MerchantPickupPhase.Delivered; turn++)
                AIBoredEvent.Check(run.Courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, run.Order.Phase);
            Assert.AreEqual(2, RawOnShelf(run));
            Assert.AreEqual(10, run.Order.Payout);
            var buyer = z.GetEntityCell(run.Sella);
            Assert.True(z.MoveEntity(run.Player, buyer.X + 1, buyer.Y - 1));
            Assert.That(run.Kitchen.CounterTerms(run.Player), Does.Contain("10 drams to collect"));
            Assert.True(Act(run, run.Sella, Rows(run, run.Sella, "MerchantPickupPay|").Single().Command));
            Assert.That(run.Kitchen.CounterTerms(run.Player), Does.Not.Contain("to collect"));
        }

        [Test]
        public void WestBridgeExplainsWhichWalkIsBlockedAndTakesNothing()
        {
            var run = Arrive();
            var fish = Catch(run, 2);
            Assert.True(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            string Reason() => WorldInteractionSystem.GatherCellActions(run.Post, run.Zone.GetEntityCell(run.Post), run.Player)
                .Single(row => row.DisabledCode == "merchant-handoff-not-ready").DisabledReason;
            var quote = Rows(run, run.Post, "MerchantHandoff|").Single();
            Entity Wall(int x, int y)
            {
                var wall = factory.CreateEntity("TepuiStone");
                wall.GetPart<PhysicsPart>().Solid = true;
                Assert.True(run.Zone.AddEntity(wall, x, y));
                return wall;
            }
            var north = Wall(24, 13);
            var south = Wall(24, 14);
            Assert.That(Reason(), Does.Contain("reach this loading point").And.Not.Contain("funds"));
            Assert.False(Act(run, run.Post, quote.Command));
            run.Zone.RemoveEntity(north);
            run.Zone.RemoveEntity(south);

            // Even a clear approach is insufficient if there is nowhere to deliver.
            var at = run.Zone.GetEntityCell(run.Sella);
            var barriers = new List<Entity>();
            for (int x = at.X - 1; x <= at.X + 1; x++)
                for (int y = at.Y - 1; y <= at.Y + 1; y++)
                    if ((x != at.X || y != at.Y) && !run.Zone.GetCell(x, y).Occupants.Any(e => e.GetPart<PhysicsPart>()?.Solid == true))
                        barriers.Add(Wall(x, y));
            Assert.That(Reason(), Does.Contain("counter").And.Contain(LocalPorterPart.MaximumSteps.ToString())
                .And.Not.Contain("funds").And.Not.Contain("Bring"));
            Assert.False(Act(run, run.Post, quote.Command));
            Assert.Zero(run.Order.Escrow);
            Assert.AreSame(run.Player, fish.GetPart<PhysicsPart>().InInventory);
            foreach (var barrier in barriers) run.Zone.RemoveEntity(barrier);
            Assert.True(Act(run, run.Post, Rows(run, run.Post, "MerchantHandoff|").Single().Command));
        }

        [TestCase("RoastedLakePerch", "roasted lake perch")]
        [TestCase("RoastedCutlassPerch", "roasted cutlass perch")]
        public void CookedCatchHasACounterPriceAndFeedsNeighboursWithoutBookingAPorter(string blueprint, string name)
        {
            var run = Arrive();
            var at = run.Zone.GetEntityCell(run.Sella);
            Assert.True(run.Zone.MoveEntity(run.Player, at.X + 1, at.Y - 1));
            var fish = factory.CreateEntity(blueprint);
            fish.GetPart<StackerPart>().StackCount = 3;
            Assert.True(run.Player.GetPart<InventoryPart>().AddObject(fish));
            int price = TradeSystem.GetSellPrice(fish, TradeSystem.GetTradePerformance(run.Player), run.Sella, 3);
            var terms = run.Kitchen.CounterTerms(run.Player);
            Assert.That(terms, Does.Contain("3 " + name).And.Contain(price + " drams")
                .And.Contain("raw").And.Contain("west bridge").And.Not.Contain("up to"));
            Assert.That(run.Kitchen.CounterTerms(run.Player), Is.EqualTo(terms));
            Assert.Zero(TradeSystem.GetDrams(run.Player));
            Assert.AreEqual(3, fish.GetPart<StackerPart>().StackCount);
            Assert.False(run.Order.Accepts(blueprint));

            Assert.True(TradeSystem.SellToTrader(run.Player, run.Sella, fish));
            Assert.AreEqual(price, TradeSystem.GetDrams(run.Player));
            Assert.False(run.Kitchen.IsOutOfStock());
            Assert.True(run.Zone.MoveEntity(run.Player, StartX, StartY));
            TownTurns(run, 180, untilEmpty: true);
            Assert.AreEqual(3, run.Kitchen.Served);
            Assert.True(run.Kitchen.IsOutOfStock());
        }

        [Test]
        public void DistinguishAnEmptyPackCookedStockAndTheRawDelivery()
        {
            var run = Arrive();
            var at = run.Zone.GetEntityCell(run.Sella);
            Assert.True(run.Zone.MoveEntity(run.Player, at.X + 1, at.Y - 1));
            string Terms() => run.Kitchen.CounterTerms(run.Player);
            Assert.That(Terms(), Does.Contain("roasted").And.Contain("raw").And.Not.Contain("drams"));
            var meal = factory.CreateEntity("RoastedLakePerch");
            Assert.True(run.Player.GetPart<InventoryPart>().AddObject(meal));
            meal.Tags["NoTrade"] = "";
            Assert.That(Terms(), Does.Not.Contain("drams"));
            meal.Tags.Remove("NoTrade");
            Catch(run, 2);
            Assert.That(Terms(), Does.Contain("roasted lake perch").And.Contain("2 lake perch")
                .And.Contain("2 raw").And.Contain("up to").And.Not.Contain("3 raw"));
            TradeSystem.SetDrams(run.Sella, 1);
            Assert.That(Terms(), Does.Contain("only have 1 dram").And.Not.Contain("up to"));
        }

        [Test]
        public void PaidDeliveryIsNotAnOutstandingPaymentWhenNeighboursEmptyTheShelf()
        {
            var run = Arrive();
            Catch(run, 2);
            var receipt = Deliver(run);
            Assert.AreEqual(receipt.quoted, receipt.paid);
            Assert.Zero(run.Order.Payout);
            TownTurns(run, 180, untilEmpty: true);
            Assert.True(run.Kitchen.IsOutOfStock());
            var at = run.Zone.GetEntityCell(run.Sella);
            Assert.True(run.Zone.MoveEntity(run.Player, at.X + 1, at.Y - 1));
            var terms = run.Kitchen.CounterTerms(run.Player);
            Assert.That(terms, Does.Not.Contain("payment to collect").And.Contain("west bridge"));
        }

        [Test]
        public void AskAtTheKitchenBeforeSellingOrSendingYourFish()
        {
            var run = Arrive();
            var fish = Catch(run, 2);
            var at = run.Zone.GetEntityCell(run.Sella);
            Assert.True(run.Zone.MoveEntity(run.Player, at.X + 1, at.Y - 1));
            var dialogue = Resources.Load<TextAsset>("Content/Conversations/Morrowfast");
            ConversationLoader.Reset();
            ConversationLoader.LoadFromJson(dialogue.text, dialogue.name);
            try
            {
                Assert.True(ConversationManager.StartConversation(run.Sella, run.Player));
                int ask = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == "KitchenPrices");
                Assert.GreaterOrEqual(ask, 0, "The ordinary greeting offers a price before opening trade.");
                Assert.True(ConversationManager.SelectChoice(ask));
                int price = TradeSystem.GetSellPrice(fish, TradeSystem.GetTradePerformance(run.Player), run.Sella, 2);
                Assert.That(ConversationManager.CurrentText, Does.Contain("2 lake perch").And.Contain(price + " drams")
                    .And.Contain("west bridge").IgnoreCase);
                Assert.AreEqual(2, fish.GetPart<StackerPart>().StackCount);
                TradeSystem.SetDrams(run.Sella, price);
                Assert.That(ConversationManager.CurrentText, Does.Contain("cover a porter").And.Not.Contain("up to"));
                TradeSystem.SetDrams(run.Sella, 0);
                Assert.That(ConversationManager.CurrentText, Does.Contain("no drams").And.Not.Contain("up to"));
                TradeSystem.SetDrams(run.Sella, 100);
                Assert.True(run.Shelf.AddObject(factory.CreateEntity("RoastedLakePerch")));
                Assert.That(ConversationManager.CurrentText, Does.Contain("2 lake perch").And.Not.Contain("up to"));
            }
            finally { ConversationManager.EndConversation(); ConversationLoader.Reset(); }
        }

        /// <summary>A lot the courier can take whole keeps the short form, with proper grammar for one dram.</summary>
        [TestCase(1)] [TestCase(3)]
        public void ALotOneDeliveryTakesIsQuotedWhole(int size)
        {
            var run = Arrive();
            var lot = Catch(run, size);
            int counter = TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(run.Player), run.Sella, size);
            int worth = (int)(TradeSystem.GetItemValue(lot) * RegionalValue.Modifier(lot, run.Sella));
            string text = run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });
            TestContext.WriteLine(text);
            Assert.That(text, Does.Contain($"You carry {size} lake perch: {(counter == 1 ? "1 dram" : counter + " drams")} over the counter, up to {worth} delivered.")
                .And.Contain("Deliveries start at west bridge loading point").And.Not.Contain("1 drams").And.Not.Contain("you keep"));
        }

        // ════════════════════════════════════════════════════════════════════
        // §11b — a patron goes back to work
        // ════════════════════════════════════════════════════════════════════

        private string Where(Run run, Entity who) { var (x, y) = run.Zone.GetEntityPosition(who); return $"{x},{y}"; }

        private string PatronLine(Run run, SettlementMealPatronPart patron) =>
            $"{patron.ParentEntity.GetDisplayName()} at {Where(run, patron.ParentEntity)}: meals {patron.Meals}, gave up {patron.GaveUp},"
            + $" waited {patron.Waited}, walked {patron.Walked}, retry {patron.RetryTick}, now {patron.Blocked(run.Zone) ?? "on the way"}";

        /// <summary>
        /// A usable stove: the visit finishes. The resident eats, the meal is announced,
        /// and from then on their idle turns are their own again for the rest of the day.
        /// </summary>
        [Test]
        public void Receipts_AUsableStove_TheVisitEndsInAMealAndTheResidentGoesBackToTheirDay()
        {
            var run = Arrive();
            Catch(run, 2);
            Deliver(run);
            MessageLog.Clear();
            int took = TownTurns(run, 300, untilEmpty: true);
            var patrons = Patrons(run);
            foreach (var patron in patrons) TestContext.WriteLine(PatronLine(run, patron));
            var fed = patrons.Where(patron => patron.Meals > 0).ToArray();
            Assert.IsNotEmpty(fed, "someone must have eaten");
            Assert.That(string.Join(" | ", MessageLog.GetRecent(40)), Does.Contain("for lake perch stew").Or.Contain("from Sella Kettle's counter"),
                "the successful meal stays visible in the log");
            foreach (var patron in fed)
            {
                Assert.AreEqual("not-hungry", patron.Blocked(run.Zone), "a fed resident's idle turns are their own");
                Assert.AreEqual((0, 0, -1), (patron.Waited, patron.Walked, patron.RetryTick), "and the visit's counters are cleared");
                Assert.AreEqual(1, patron.Meals, "once a day");
            }
            Assert.AreEqual(0, patrons.Sum(patron => patron.GaveUp), "counter-check: with a working kitchen nobody gives up");
            TestContext.WriteLine($"{fed.Length} fed in {took} turns; nobody gave up");
        }

        /// <summary>
        /// The cook has fish and cannot cook it. Before this, every hungry neighbour who
        /// reached her counter stood there for good, because each idle turn was claimed by
        /// the wait. They now give up after <see cref="SettlementMealPatronPart.Patience"/>
        /// turns, go back to their own day, and come back later; when the kitchen works
        /// again they are fed, once.
        /// </summary>
        [TestCase("blocked work cell")] [TestCase("stove that cannot cook")]
        public void Receipts_AKitchenThatCannotCook_PatronsGiveUpResumeAndTryAgain(string fault)
        {
            var run = Arrive();
            // Controlled: the fault is set by hand before the fish arrive.
            Entity obstacle = null; CampfirePart fire = null;
            if (fault == "blocked work cell")
            {
                var stance = run.Zone.GetCell(run.Kitchen.WorkX, run.Kitchen.WorkY);
                if (run.Zone.GetEntityCell(run.Sella) == stance)
                    Assert.IsTrue(new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d => run.Zone.MoveEntity(run.Sella, stance.X + d.Item1, stance.Y + d.Item2)),
                        "the cook must be able to step off her work cell");
                obstacle = factory.CreateEntity("Rock");
                Assert.IsTrue(obstacle.GetPart<PhysicsPart>().Solid, "the obstacle must be solid");
                Assert.IsTrue(run.Zone.AddEntity(obstacle, stance.X, stance.Y), "something is left standing in her work cell");
            }
            else
            {
                fire = run.Stove.GetPart<CampfirePart>();
                Assert.IsNotNull(fire);
                run.Stove.RemovePart(fire);
            }
            Catch(run, 2);
            Deliver(run);
            Assert.AreEqual(0, ServingsOnShelf(run), "precondition: nothing is cooked");
            Assert.Greater(RawOnShelf(run), 0, "precondition: she has the fish");
            var patrons = Patrons(run);
            Assert.IsTrue(patrons.Any(patron => patron.Blocked(run.Zone) == null), "precondition: someone sets out");
            var home = patrons.ToDictionary(patron => patron, patron => Where(run, patron.ParentEntity));

            MessageLog.Clear(); Diag.ResetAll();   // the diag buffer outlives a test
            TownTurns(run, SettlementMealPatronPart.RetryTicks - 10);
            TestContext.WriteLine($"-- {fault}: after {SettlementMealPatronPart.RetryTicks - 10} turns");
            foreach (var patron in patrons) TestContext.WriteLine(PatronLine(run, patron));
            Assert.AreEqual(0, run.Kitchen.Served, "nothing could be cooked, so nothing was served");
            Assert.AreEqual(0, ServingsOnShelf(run));
            var quit = patrons.Where(patron => patron.GaveUp > 0).ToArray();
            Assert.IsNotEmpty(quit, "someone waited, and gave up");
            foreach (var patron in quit)
            {
                Assert.AreEqual(1, patron.GaveUp, "one visit, one giving up: not a loop inside the retry window");
                Assert.AreEqual("gave-up", patron.Blocked(run.Zone), "their idle turns are their own until the retry");
                Assert.AreEqual((0, 0), (patron.Waited, patron.Walked));
                Assert.AreEqual(0, patron.Meals);
            }
            foreach (var patron in patrons)
                Assert.That(patron.Waited, Is.LessThanOrEqualTo(SettlementMealPatronPart.Patience), "nobody stands at the counter past their patience");
            Assert.That(string.Join(" | ", MessageLog.GetRecent(60)), Does.Contain("gives up waiting at Sella Kettle's counter"));
            var gaveUp = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "SettlementMealGaveUp", Limit = 16 });
            Assert.AreEqual(quit.Length, gaveUp.Records.Count, "each giving up is recorded once");
            var reader = quit[0].DescribeState(new DescribeContext { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(quit[0].ParentEntity) });
            TestContext.WriteLine("reader: " + reader);
            Assert.That(reader, Does.Contain("Gave up waiting at").And.Contain("will try again later"));

            // The kitchen is put right. They try again when their retry comes round, and eat once.
            if (obstacle != null) Assert.IsTrue(run.Zone.RemoveEntity(obstacle)); else run.Stove.AddPart(fire);
            TownTurns(run, 400);
            TestContext.WriteLine("-- after the kitchen is put right");
            foreach (var patron in patrons) TestContext.WriteLine(PatronLine(run, patron));
            Assert.Greater(run.Kitchen.Served, 0, "the kitchen cooks and serves again");
            var fedAfter = quit.Where(patron => patron.Meals > 0).ToArray();
            Assert.IsNotEmpty(fedAfter, "a resident who gave up came back and was fed");
            foreach (var patron in patrons) Assert.LessOrEqual(patron.Meals, 1, "still once a day");
            foreach (var patron in fedAfter) Assert.AreEqual(-1, patron.RetryTick);
        }

        /// <summary>The retry is a real wait: one tick before it nobody sets out, at it they do.</summary>
        [Test]
        public void AResidentWhoGaveUpStaysAwayUntilTheRetryTick()
        {
            var run = Arrive();
            var fire = run.Stove.GetPart<CampfirePart>();
            run.Stove.RemovePart(fire);
            Catch(run, 2);
            Deliver(run);
            var patron = Patrons(run).First(candidate => candidate.Blocked(run.Zone) == null);
            for (int turn = 0; turn < 200 && patron.GaveUp == 0; turn++)
            {
                patron.ParentEntity.FireEventAndRelease(GameEvent.New("TakeTurn"));
                TurnManager.Active.AdvanceClock(1);
            }
            Assert.AreEqual(1, patron.GaveUp, "precondition: they gave up");
            int retry = patron.RetryTick;
            Assert.AreEqual(SettlementMealPatronPart.RetryTicks, retry - (WorldClock.CurrentTick - 1), "a quarter day after giving up");
            TurnManager.Active.AdvanceClock(retry - WorldClock.CurrentTick - 1);
            Assert.AreEqual("gave-up", patron.Blocked(run.Zone), "one tick early");
            TurnManager.Active.AdvanceClock(1);
            Assert.AreNotEqual("gave-up", patron.Blocked(run.Zone), "at the retry tick they may set out again");
        }

        // ════════════════════════════════════════════════════════════════════
        // §12 — a catch larger than one handoff
        // ════════════════════════════════════════════════════════════════════

        private int PerchIn(InventoryPart pack) => pack.Objects.Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        /// <summary>
        /// A four-fish trap fills the pack with a stack the three-fish handoff refused
        /// outright, so the seller had to drop a fish to be served. The post now takes
        /// what the courier carries, says what stays, and pays for exactly that part.
        /// </summary>
        [TestCase(1)] [TestCase(3)] [TestCase(4)] [TestCase(7)]
        public void ThePostTakesWhatOneHandoffHoldsAndTheRestStaysInThePack(int caught)
        {
            var run = Arrive();
            var lot = Catch(run, caught);
            int sent = Math.Min(caught, run.Order.MaxUnits), kept = caught - sent;
            var pack = run.Player.GetPart<InventoryPart>();
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1), "the player must reach the post");
            var row = Rows(run, run.Post, "MerchantHandoff|").Single();
            TestContext.WriteLine($"{caught} caught: [{row.Display}] {row.Hint}");
            Assert.That(row.Display, Does.Contain($"send {sent} lake perch to Sella Kettle"));
            if (kept > 0) Assert.That(row.Display + row.Hint, Does.Contain($"keep {kept}").And.Contain($"the other {kept} {(kept == 1 ? "stays" : "stay")} in your pack"));
            else Assert.That(row.Display + row.Hint, Does.Not.Contain("keep").And.Not.Contain("stay in your pack"));

            int purse = TradeSystem.GetDrams(run.Player), hers = TradeSystem.GetDrams(run.Sella);
            Assert.IsTrue(Act(run, run.Post, row.Command), "the handoff");
            Assert.AreEqual(sent, PerchIn(run.Post.GetPart<InventoryPart>()), "the post holds exactly the lot sent");
            Assert.AreEqual(kept, PerchIn(pack), "the rest never left the pack");
            Assert.AreEqual(sent, run.Order.Units, "the booking is for the part sent");
            Assert.That(row.Display, Does.Contain($"({run.Order.Price} dram"), "the row named the price the booking keeps");
            Assert.AreEqual(purse, TradeSystem.GetDrams(run.Player), "nothing is paid before delivery");

            for (int turns = 0; turns < 160 && run.Order.Phase != MerchantPickupPhase.Delivered; turns++) AIBoredEvent.Check(run.Courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, run.Order.Phase, "the courier must complete the route");
            int quoted = run.Order.Payout;
            var (sx, sy) = run.Zone.GetEntityPosition(run.Sella);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, sx, sy + 1) || run.Zone.MoveEntity(run.Player, sx + 1, sy));
            Assert.IsTrue(Act(run, run.Sella, Rows(run, run.Sella, "MerchantPickupPay|").Single().Command), "collecting");
            Assert.AreEqual(purse + quoted, TradeSystem.GetDrams(run.Player), "paid once, for the lot sent");
            Assert.AreEqual(kept, PerchIn(pack), "the kept fish are still the seller's after payment");
            Assert.Less(TradeSystem.GetDrams(run.Sella), hers, "the buyer's purse paid for it");
            TestContext.WriteLine($"{caught} caught, {sent} sent for {quoted}, {kept} kept");
        }

        /// <summary>The price of a part-lot is the price of that many fish, not of the stack it came from.</summary>
        [Test]
        public void ThreeOutOfFourPayWhatThreeAlonePay()
        {
            var alone = Arrive();
            Catch(alone, 3);
            Assert.IsTrue(alone.Zone.MoveEntity(alone.Player, PostX, PostY + 1));
            Assert.IsTrue(Act(alone, alone.Post, Rows(alone, alone.Post, "MerchantHandoff|").Single().Command));
            int three = alone.Order.Price;

            TearDown(); SetUp();
            var four = Arrive();
            Catch(four, 4);
            Assert.IsTrue(four.Zone.MoveEntity(four.Player, PostX, PostY + 1));
            Assert.IsTrue(Act(four, four.Post, Rows(four, four.Post, "MerchantHandoff|").Single().Command));
            Assert.AreEqual(three, four.Order.Price, "three of four are worth what three are worth");
        }

        /// <summary>A buyer who cannot pay the fare and the fish offers nothing, and nothing moves.</summary>
        [TestCase(1)] [TestCase(3)] [TestCase(4)]
        public void ABuyerWithoutFundsOffersNoHandoffAndNothingMoves(int caught)
        {
            var run = Arrive();
            var lot = Catch(run, caught);
            TradeSystem.SetDrams(run.Sella, 1);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            Assert.IsEmpty(Rows(run, run.Post, "MerchantHandoff|"), "no funds, no offer");
            var all = WorldInteractionSystem.GatherCellActions(run.Post, run.Zone.GetEntityCell(run.Post), run.Player);
            Assert.That(string.Join(" ", all.Select(row => row.DisabledReason)), Does.Contain("the buyer needs funds"));
            Assert.AreEqual(caught, lot.GetPart<StackerPart>().StackCount, "the stack is whole");
            Assert.AreEqual(1, run.Player.GetPart<InventoryPart>().Objects.Count(item => item.BlueprintName == FishTrapPart.FishBlueprint));
            Assert.AreEqual(MerchantPickupPhase.Ready, run.Order.Phase);
        }

        /// <summary>
        /// A row read before the terms changed must not be honoured at the old price,
        /// and a refused handoff must not have split the stack on the way to refusing.
        /// </summary>
        [TestCase(3)] [TestCase(4)]
        public void AStaleRowIsRefusedAndTheStackIsNotSplit(int caught)
        {
            var run = Arrive();
            var lot = Catch(run, caught);
            var pack = run.Player.GetPart<InventoryPart>();
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            var before = Rows(run, run.Post, "MerchantHandoff|").Single();
            // Her purse falls far enough that the shortage premium is no longer affordable.
            TradeSystem.SetDrams(run.Sella, 12);
            var after = Rows(run, run.Post, "MerchantHandoff|");
            TestContext.WriteLine($"before [{before.Display}] after [{(after.Length > 0 ? after[0].Display : "none")}]");
            Assert.IsTrue(after.Length == 0 || after[0].Command != before.Command, "the fixture must actually change the quote");
            Assert.IsFalse(Act(run, run.Post, before.Command), "the old row must be refused");
            Assert.AreEqual(caught, lot.GetPart<StackerPart>().StackCount, "a refused handoff leaves the stack whole");
            Assert.AreEqual(caught, PerchIn(pack));
            Assert.AreEqual(0, PerchIn(run.Post.GetPart<InventoryPart>()));
            Assert.AreEqual(MerchantPickupPhase.Ready, run.Order.Phase);
            if (after.Length > 0)
            {
                Assert.IsTrue(Act(run, run.Post, after[0].Command), "the current row still works");
                Assert.AreEqual(caught - Math.Min(caught, run.Order.MaxUnits), PerchIn(pack));
            }
        }

        /// <summary>
        /// Cancelling before the courier arrives gives back exactly the lot sent, releases
        /// the buyer's held payment, and leaves the kept fish where they were.
        /// </summary>
        [TestCase(3)] [TestCase(4)]
        public void CancellingReturnsTheLotSentAndReleasesThePayment(int caught)
        {
            var run = Arrive();
            Catch(run, caught);
            var pack = run.Player.GetPart<InventoryPart>();
            int sent = Math.Min(caught, run.Order.MaxUnits);
            int purse = TradeSystem.GetDrams(run.Player), hers = TradeSystem.GetDrams(run.Sella);
            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1));
            Assert.IsTrue(Act(run, run.Post, Rows(run, run.Post, "MerchantHandoff|").Single().Command));
            Assert.AreEqual(caught - sent, PerchIn(pack));

            Assert.IsTrue(Act(run, run.Post, Rows(run, run.Post, "MerchantPickupCancel|").Single().Command), "cancelling");
            Assert.That(run.Order.Phase, Is.Not.EqualTo(MerchantPickupPhase.Collecting).And.Not.EqualTo(MerchantPickupPhase.Carrying), "the booking is over");
            Assert.AreEqual(0, run.Order.Escrow, "nothing is still held");
            int onGround = run.Zone.GetCell(PostX, PostY).Objects.Concat(run.Zone.GetCell(PostX, PostY + 1).Objects)
                .Where(item => item.BlueprintName == FishTrapPart.FishBlueprint).Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            TestContext.WriteLine($"{caught} caught, {sent} sent, cancelled: {PerchIn(pack)} in pack, {onGround} on the ground,"
                + $" {PerchIn(run.Post.GetPart<InventoryPart>())} in the post");
            Assert.AreEqual(caught, PerchIn(pack) + onGround, "every fish is accounted for, once");
            Assert.AreEqual(0, PerchIn(run.Post.GetPart<InventoryPart>()), "the post is empty again");
            Assert.AreEqual(purse, TradeSystem.GetDrams(run.Player), "the seller was paid nothing");
            Assert.AreEqual(hers, TradeSystem.GetDrams(run.Sella), "the buyer's held payment and fare came back");
            Assert.AreEqual(1, Rows(run, run.Post, "MerchantHandoff|").Length + (PerchIn(pack) == 0 ? 1 : 0),
                "whatever is still carried can be offered again");
        }

        /// <summary>
        /// The ceiling is honest: what the booking actually quotes for the same lot is
        /// never more than the reader's "up to", so the counter never over-promises.
        /// </summary>
        [Test]
        public void TheDeliveryCeilingIsNeverLessThanTheBookingActuallyQuotes()
        {
            var run = Arrive();
            var lot = Catch(run, run.Order.MaxUnits);
            string text = run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });
            int ceiling = int.Parse(text.Split("up to ")[1].Split(' ')[0]);

            Assert.IsTrue(run.Zone.MoveEntity(run.Player, PostX, PostY + 1), "the player must reach the post");
            Assert.IsTrue(Act(run, run.Post, Rows(run, run.Post, "MerchantHandoff|").Single().Command));
            TestContext.WriteLine($"reader ceiling {ceiling}, booking quote {run.Order.Price}");
            Assert.LessOrEqual(run.Order.Price, ceiling, "the counter must not promise more than the booking keeps");
        }

        /// <summary>
        /// Once the kitchen has stock the comparison goes away: the delivery premium is
        /// for a shortage, and saying otherwise would advertise a price nobody pays.
        /// </summary>
        [Test]
        public void AStockedCounterSaysNothingAboutDeliveries()
        {
            var run = Arrive();
            Catch(run, 3);
            Deliver(run);
            string text = run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) });
            TestContext.WriteLine(text);
            Assert.That(text, Does.Not.Contain("You carry").And.Not.Contain("delivered"));
        }

        /// <summary>
        /// Goods the kitchen does not cook are not quoted, and neither is the merchant's
        /// own stock read back to them: the line is about the viewer's pack only.
        /// </summary>
        [Test]
        public void OnlyTheViewersOwnTradeableIngredientIsQuoted()
        {
            var run = Arrive();
            var timber = factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 4;
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().AddObject(timber));
            var reader = new DescribeContext { Viewer = run.Player, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) };
            Assert.That(run.Kitchen.DescribeState(reader), Does.Not.Contain("You carry"),
                "timber is not what the Second Bowl cooks");

            var hers = Catch(run, 2);
            Assert.IsTrue(run.Player.GetPart<InventoryPart>().RemoveObject(hers));
            Assert.IsTrue(run.Sella.GetPart<InventoryPart>().AddObject(hers));
            Assert.That(run.Kitchen.DescribeState(new DescribeContext
            { Viewer = run.Sella, Zone = run.Zone, Cell = run.Zone.GetEntityCell(run.Sella) }),
                Does.Not.Contain("You carry"), "a merchant reading her own counter is not a customer");
        }

    }
}

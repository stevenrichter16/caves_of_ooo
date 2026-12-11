using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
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
            var term = Rows(run, run.Post, "MerchantHandoff|").Single();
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
            int trapCost = TradeSystem.GetItemValue(trap);
            var setDown = InventorySystem.GetActions(player, trap)
                .Where(row => row.Name == "SetDownFixture" && !row.IsDisabled).ToArray();
            TestContext.WriteLine($"{pond.ZoneID} ({away} world step{(away == 1 ? "" : "s")} from Morrowfast),"
                + $" standing {stand.x},{stand.y} on the shore.");
            TestContext.WriteLine($"a fish trap is worth {trapCost} drams; set-down rows offered here:"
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
            TestContext.WriteLine($"{caught} earned perch against a {trapCost}-dram trap:"
                + $" {(receipt.paid > 0 ? (trapCost / (double)receipt.paid).ToString("0.0") : "-")} deliveries to pay the trap off");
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
    }
}

using System;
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
    /// A deterministic self-auditing bench (CLAUDE.md §Deterministic Self-Auditing
    /// Scenarios) for the December 6 audit's central question: given one catch of three
    /// lake perch at Morrowfast, what does each of the three choices actually pay, cost
    /// and leave the player able to do? It builds the real seed-64 zone through
    /// OverworldZoneManager, so the figures come from authored content, real pathing and
    /// real transactions rather than from arithmetic.
    ///
    /// The printed tables are measurements. The assertions below them are the gates.
    /// </summary>
    public sealed class PerchChoiceComparisonTests
    {
        private const string Cook = "southern-food-vendor", Mender = "southwest-craftsperson";
        private const int StartX = 21, StartY = 15;   // the authored west-bank camp verge
        private const int PostX = 26, PostY = 15;     // the west bridge loading point
        private EntityFactory factory, previousTraderFactory, previousRestockFactory, previousReaction;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTraderFactory = TraderPart.Factory;
            previousRestockFactory = TraderRestockSystem.Factory;
            previousReaction = MaterialReactionResolver.Factory;
            previousRng = TraderPart.Rng;
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(p => p).Select(File.ReadAllText));
            TraderPart.Factory = factory;
            TraderRestockSystem.Factory = factory;
            MaterialReactionResolver.Factory = factory;
            TraderPart.Rng = new System.Random(64);
            PlayerReputation.Reset();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTraderFactory;
            TraderRestockSystem.Factory = previousRestockFactory;
            MaterialReactionResolver.Factory = previousReaction;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests();
            PlayerReputation.Reset();
        }

        /// <summary>One matched starting state: the catch in hand, an empty purse, at the
        /// west-bank verge where the trap stands.</summary>
        private (Zone zone, Entity player, Entity perch, Entity cook) Start(int catchSize = 3)
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(zone.AddEntity(player, StartX, StartY), "the authored west-bank verge must be standable");
            var perch = factory.CreateEntity(FishTrapPart.FishBlueprint);
            perch.GetPart<StackerPart>().StackCount = catchSize;
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(perch));
            TradeSystem.SetDrams(player, 0);
            return (zone, player, perch, MorrowfastSceneRuntime.FindOwner(zone, Cook));
        }

        private static int Steps(Zone zone, Entity actor, int fromX, int fromY, Entity target)
        {
            var (tx, ty) = zone.GetEntityPosition(target);
            var path = FindPath.Search(zone, fromX, fromY, tx, ty, ignoreCreatures: true, actor: actor,
                contactTarget: target);
            return path is { Usable: true } ? path.Steps.Count : -1;
        }

        private InventoryAction[] Rows(Zone zone, Entity viewer, Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, zone.GetEntityCell(target), viewer)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();

        private static bool Act(Zone zone, Entity viewer, Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), viewer, zone).Success;

        // ════════════════════════════════════════════════════════════════════
        // The comparison
        // ════════════════════════════════════════════════════════════════════

        [Test]
        public void Receipts_ThreeChoicesForOneCatchOfThree()
        {
            var (zone, _, _, sella) = Start();
            var (cx, cy) = zone.GetEntityPosition(sella);
            TestContext.WriteLine($"Morrowfast seed 64. Catch of 3 lake perch (trap holds {FishTrapPart.MaxHeld},");
            TestContext.WriteLine($"one fish every {FishTrapPart.CatchTicks} ticks, so three fish is about"
                + $" {3.0 * FishTrapPart.CatchTicks / WorldClock.DayLengthTicks:0.0} days of the trap standing).");
            TestContext.WriteLine($"Start {StartX},{StartY} (west-bank camp verge). Sella {cx},{cy}. Loading post {PostX},{PostY}.");
            TestContext.WriteLine($"Sella's authored purse {TradeSystem.GetDrams(sella)} drams; perch on her shelf:"
                + $" {sella.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == FishTrapPart.FishBlueprint)}.");
            TestContext.WriteLine("");
            TestContext.WriteLine("choice                 payoff          steps  actions  purse after");

            // ── A. Keep it for food ────────────────────────────────────────
            {
                var (zoneA, player, perch, _) = Start();
                var hp = player.GetStat("Hitpoints");
                hp.BaseValue = Math.Max(1, hp.Max - 20);
                int before = hp.Value, actions = 0;
                for (int bite = 0; bite < 3; bite++)
                    if (Act(zoneA, player, perch, "Eat")) actions++;
                TestContext.WriteLine($"keep for food          {hp.Value - before,2} HP (3x2d4)      0{actions,9}"
                    + $"  {TradeSystem.GetDrams(player)} drams");
                TestContext.WriteLine($"                       dice span 6-24 HP; a roasted perch would be 2d4+2 each");
            }

            // ── B. Sell it at the counter ──────────────────────────────────
            int counterPurse;
            {
                var (zoneB, player, perch, cook) = Start();
                int steps = Steps(zoneB, player, StartX, StartY, cook);
                int quote = TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(player), cook);
                Assert.IsTrue(TradeSystem.SellToTrader(player, cook, perch), "the ordinary counter sale must go through");
                counterPurse = TradeSystem.GetDrams(player);
                TestContext.WriteLine($"sell at the counter    {quote,2} drams       {steps,4}{2,9}  {counterPurse} drams");
            }

            // ── C. Deliver against the kitchen order ───────────────────────
            int orderPurse;
            {
                var (zoneC, player, perch, cook) = Start();
                var post = zoneC.GetCell(PostX, PostY).Objects
                    .Single(item => item.ID == "morrowfast-west-bridge-loading-point");
                int walkToPost = Steps(zoneC, player, StartX, StartY, post);
                Assert.IsTrue(zoneC.MoveEntity(player, PostX, PostY + 1), "the player must be able to stand by the post");
                var term = Rows(zoneC, player, post, "MerchantHandoff|").Single();
                int quoted = TradeSystem.GetDrams(cook);
                Assert.IsTrue(Act(zoneC, player, post, term.Command), "booking the delivery");
                var order = cook.GetPart<MerchantPickupPart>();
                var courier = zoneC.GetReadOnlyEntities().Single(i => i.ID == WestBankProduceCourierPart.CourierId);
                int turns = 0;
                for (; turns < 120 && order.Phase != MerchantPickupPhase.Delivered; turns++) AIBoredEvent.Check(courier);
                Assert.AreEqual(MerchantPickupPhase.Delivered, order.Phase, "the courier must complete the route");
                int walkToCook = Steps(zoneC, player, PostX, PostY + 1, cook);
                Assert.IsTrue(zoneC.MoveEntity(player, cx, cy + 1) || zoneC.MoveEntity(player, cx + 1, cy),
                    "the player must be able to reach Sella to collect");
                Assert.IsTrue(Act(zoneC, player, cook, Rows(zoneC, player, cook, "MerchantPickupPay|").Single().Command));
                orderPurse = TradeSystem.GetDrams(player);
                TestContext.WriteLine($"deliver to the kitchen {order.Price,2} drams       "
                    + $"{walkToPost + walkToCook,4}{3,9}  {orderPurse} drams");
                TestContext.WriteLine($"                       shown before committing: \"{term.Display}\"");
                TestContext.WriteLine($"                       {walkToPost} steps to the post, {walkToCook} from there to Sella;"
                    + $" courier took {turns} turns; Sella paid the {order.Fare}-dram fare herself");
                TestContext.WriteLine($"                       her purse {quoted} -> {TradeSystem.GetDrams(cook)}");
            }

            // ── What each purse can then do, at the real counters ──────────
            {
                var (zoneD, player, _, cook) = Start();
                var orrit = MorrowfastSceneRuntime.FindOwner(zoneD, Mender);
                double perf = TradeSystem.GetTradePerformance(player);
                TestContext.WriteLine("");
                TestContext.WriteLine($"afterward: everything actually on the two local shelves, at their real quotes");
                TestContext.WriteLine("item                     price  5 drams  15 drams");
                foreach (var trader in new[] { cook, orrit })
                foreach (var good in trader.GetPart<InventoryPart>().Objects
                    .GroupBy(item => item.BlueprintName).Select(group => group.First())
                    .OrderBy(item => TradeSystem.GetBuyPrice(item, perf, trader)))
                {
                    int one = TradeSystem.GetBuyPrice(good, perf, trader, 1);
                    TestContext.WriteLine($"{good.GetDisplayName(),-24} {one,5}  {(counterPurse >= one ? "yes" : "-"),-7}"
                        + $"  {(orderPurse >= one ? "yes" : "-")}");
                }

                // What the kept catch is worth against the cheapest healing money can buy
                // here, so "keep it" and "sell it" are compared in the same unit.
                TestContext.WriteLine("");
                TestContext.WriteLine("healing per dram, at these counters   dice   avg HP  price  HP/dram");
                foreach (var (name, blueprint, trader) in new[]
                {
                    ("three raw lake perch", FishTrapPart.FishBlueprint, cook), ("a mushroom", "Mushroom", cook),
                    ("dried meat", "DriedMeat", cook), ("a healing tonic", "HealingTonic", cook)
                })
                {
                    var good = factory.CreateEntity(blueprint);
                    bool lot = blueprint == FishTrapPart.FishBlueprint;
                    string dice = good.GetPart<FoodPart>()?.Healing;
                    if (string.IsNullOrEmpty(dice)) dice = good.GetPart<TonicPart>()?.Healing;
                    double avg = Enumerable.Range(0, 400)
                        .Average(seed => DiceRoller.Roll(dice, new System.Random(seed))) * (lot ? 3 : 1);
                    int price = lot ? orderPurse : TradeSystem.GetBuyPrice(good, perf, trader, 1);
                    TestContext.WriteLine($"{name,-37} {(lot ? "3x" : "") + dice,-6} {avg,6:0.0} {price,6}"
                        + $"  {(price > 0 ? (avg / price).ToString("0.00") : "free"),7}"
                        + (lot ? "   (priced at what the order paid for them)" : ""));
                }
            }

            Assert.Greater(orderPurse, counterPurse, "the order has to beat the counter or it is not a choice");
        }

        /// <summary>
        /// The audit asked for one unguided attempt. This is its mechanical form: from the
        /// matched start, with nothing already known, what text actually names the offer —
        /// and from how far away?
        /// </summary>
        [Test]
        public void Receipts_UnguidedDiscoveryOfTheKitchenOrder()
        {
            var (zone, player, _, sella) = Start();
            var post = zone.GetCell(PostX, PostY).Objects
                .Single(item => item.ID == "morrowfast-west-bridge-loading-point");
            var (sx, sy) = zone.GetEntityPosition(sella);

            string Reader(Entity target)
            {
                var lines = new System.Collections.Generic.List<string>();
                StateReader.Collect(target, true, zone, zone.GetEntityCell(target), player, lines);
                return string.Join(" ", lines.Select(line => line?.Trim()).Where(line => !string.IsNullOrEmpty(line)));
            }

            TestContext.WriteLine($"Standing at the start {StartX},{StartY}, before anything is known.");
            TestContext.WriteLine($"  the loading post is {Math.Max(Math.Abs(PostX - StartX), Math.Abs(PostY - StartY))}"
                + $" cells away at {PostX},{PostY}; Sella is"
                + $" {Math.Max(Math.Abs(sx - StartX), Math.Abs(sy - StartY))} cells away at {sx},{sy}");
            TestContext.WriteLine("");
            TestContext.WriteLine($"post, read from its own cell:  {Reader(post)}");
            TestContext.WriteLine("");
            TestContext.WriteLine($"Sella, read from her own cell: {Reader(sella)}");
            TestContext.WriteLine("");
            var visible = zone.GetReadOnlyEntities()
                .Where(item => item != null && !string.IsNullOrEmpty(Reader(item))
                    && Reader(item).IndexOf("lake perch", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(item => (item, zone.GetEntityPosition(item)))
                .OrderBy(pair => Math.Max(Math.Abs(pair.Item2.x - StartX), Math.Abs(pair.Item2.y - StartY)))
                .ToArray();
            TestContext.WriteLine($"everything in the zone whose reader text says \"lake perch\": {visible.Length}");
            foreach (var (item, at) in visible)
                TestContext.WriteLine($"  {at.x},{at.y}  ({Math.Max(Math.Abs(at.x - StartX), Math.Abs(at.y - StartY))}"
                    + $" cells out)  {item.GetDisplayName()}");
        }

        // ════════════════════════════════════════════════════════════════════
        // Gates
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// What the audit asked to see after Continue: the delivered stock on the kitchen's
        /// shelf and the money owed both survive a save round trip, so a player who books a
        /// delivery and quits is not robbed of either.
        /// </summary>
        [Test]
        public void TheKitchenStockAndPaymentSurviveContinue()
        {
            var (zone, player, perch, cook) = Start();
            var post = zone.GetCell(PostX, PostY).Objects
                .Single(item => item.ID == "morrowfast-west-bridge-loading-point");
            Assert.IsTrue(zone.MoveEntity(player, PostX, PostY + 1));
            Assert.IsTrue(Act(zone, player, post, Rows(zone, player, post, "MerchantHandoff|").Single().Command));
            var order = cook.GetPart<MerchantPickupPart>();
            var courier = zone.GetReadOnlyEntities().Single(i => i.ID == WestBankProduceCourierPart.CourierId);
            for (int turn = 0; turn < 120 && order.Phase != MerchantPickupPhase.Delivered; turn++)
                AIBoredEvent.Check(courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, order.Phase);
            Assert.AreEqual(15, order.Price, "three perch against an empty kitchen are worth 15");
            Assert.AreEqual(order.Price, order.Payout, "the whole price is owed, not part of it");

            var reloaded = PartRoundTripHelper.RoundTripEntityWithBodies(cook);
            var saved = reloaded.GetPart<MerchantPickupPart>();
            Assert.IsNotNull(saved, "the order has to come back at all");
            Assert.AreEqual(order.Price, saved.Price, "the agreed price survives Continue");
            Assert.AreEqual(order.Payout, saved.Payout, "the money still owed survives Continue");
            Assert.AreEqual(order.Phase, saved.Phase);
            Assert.AreEqual(TradeSystem.GetDrams(cook), TradeSystem.GetDrams(reloaded), "her purse survives Continue");
            Assert.AreEqual(3, reloaded.GetPart<InventoryPart>().Objects
                .Where(i => i?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(i => i.GetPart<StackerPart>()?.StackCount ?? 1), "all three delivered fish are on the saved shelf");
        }

        /// <summary>
        /// The premium is the shortage, not the route: once the kitchen has fish, the same
        /// delivery is worth no more than the counter pays, so it cannot be farmed.
        /// </summary>
        [Test]
        public void TheSecondDeliveryIsWorthNoMoreThanTheCounter()
        {
            var (zone, player, perch, cook) = Start();
            var post = zone.GetCell(PostX, PostY).Objects
                .Single(item => item.ID == "morrowfast-west-bridge-loading-point");
            Assert.IsTrue(zone.MoveEntity(player, PostX, PostY + 1));
            Assert.IsTrue(Act(zone, player, post, Rows(zone, player, post, "MerchantHandoff|").Single().Command));
            var order = cook.GetPart<MerchantPickupPart>();
            var courier = zone.GetReadOnlyEntities().Single(i => i.ID == WestBankProduceCourierPart.CourierId);
            for (int turn = 0; turn < 120 && order.Phase != MerchantPickupPhase.Delivered; turn++)
                AIBoredEvent.Check(courier);
            var (cx, cy) = zone.GetEntityPosition(cook);
            Assert.IsTrue(zone.MoveEntity(player, cx, cy + 1) || zone.MoveEntity(player, cx + 1, cy));
            Assert.IsTrue(Act(zone, player, cook, Rows(zone, player, cook, "MerchantPickupPay|").Single().Command));
            Assert.AreEqual(15, TradeSystem.GetDrams(player));

            var second = factory.CreateEntity(FishTrapPart.FishBlueprint);
            second.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(second));
            Assert.IsFalse(cook.GetPart<MerchantKitchenPart>().IsOutOfStock(), "she is holding the first delivery");
            Assert.AreEqual(5, TradeSystem.GetSellPrice(second, TradeSystem.GetTradePerformance(player), cook),
                "a second lot is back to the ordinary counter rate");
            Assert.AreEqual(5, MerchantKitchenPart.ShortageOffer(cook, second,
                TradeSystem.GetSellPrice(second, TradeSystem.GetTradePerformance(player), cook), 1000),
                "and the route offers nothing on top of it");
        }
    }
}

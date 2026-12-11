using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// What fishing actually costs to start and what it actually pays, measured instead of
    /// inferred. The December 6 audit priced the entry at 35 drams and the earlier bench
    /// printed 55, the generic camp trap's blueprint worth; neither was a purchase. This
    /// buys Morrowfast's own mended trap from Orrit through the ordinary trade path and
    /// reports every term that moves the figure.
    ///
    /// A deterministic self-auditing bench (CLAUDE.md §Deterministic Self-Auditing
    /// Scenarios): the printed tables are the measurement, the assertions are the gates.
    /// </summary>
    public sealed class FishingLivelihoodReceiptsTests
    {
        private const string Mender = "southwest-craftsperson", Cook = "southern-food-vendor";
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

        private (Zone zone, Entity player, Entity orrit, Entity sella) Morrowfast(int seed = 64)
        {
            var manager = new OverworldZoneManager(factory, seed);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(zone.AddEntity(player, 21, 15), "the authored west-bank verge must be standable");
            return (zone, player, MorrowfastSceneRuntime.FindOwner(zone, Mender),
                MorrowfastSceneRuntime.FindOwner(zone, Cook));
        }

        private static Entity MendedTrap(Entity mender) => mender.GetPart<InventoryPart>().Objects
            .FirstOrDefault(item => item?.BlueprintName == "CampFishTrap");

        // ════════════════════════════════════════════════════════════════════
        // 5A — what the entry really costs
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The whole acquisition receipt, bought rather than assumed. Every line here is
        /// read off live objects: the blueprint worth, the staged worth, the performance
        /// the player's own Ego buys, the standing and place modifiers, the quoted price
        /// and the drams that actually moved.
        /// </summary>
        [Test]
        public void Receipts_WhatTheEntryIntoFishingCosts()
        {
            var (zone, player, orrit, sella) = Morrowfast();
            var trap = MendedTrap(orrit);
            Assert.IsNotNull(trap, "Orrit stages one mended fish trap");

            int blueprintWorth = TradeSystem.GetItemValue(factory.CreateEntity("CampFishTrap"));
            int stagedWorth = TradeSystem.GetItemValue(trap);
            double performance = TradeSystem.GetTradePerformance(player);
            double standing = TradeSystem.GetFactionModifier(orrit);
            double place = PlaceConsequences.PriceModifier(orrit);
            int quoted = TradeSystem.GetBuyPrice(trap, performance, orrit);
            int purseBefore = TradeSystem.GetDrams(player), menderBefore = TradeSystem.GetDrams(orrit);

            TestContext.WriteLine($"Morrowfast seed 64. {player.GetDisplayName()} with Ego"
                + $" {player.GetStat("Ego").Value} and {purseBefore} starting drams; {orrit.GetDisplayName()}"
                + $" ({Tender.For(orrit)} tender) holds {menderBefore}.");
            TestContext.WriteLine("");
            TestContext.WriteLine("term                                     value");
            TestContext.WriteLine($"generic camp trap, blueprint worth       {blueprintWorth}");
            TestContext.WriteLine($"Orrit's mended trap, staged worth        {stagedWorth}");
            TestContext.WriteLine($"trade performance                        {performance:0.##}");
            TestContext.WriteLine($"standing modifier (Stillcord, neutral)   {standing:0.##}");
            TestContext.WriteLine($"place modifier                           {place:0.##}");
            TestContext.WriteLine($"quoted retail                            {quoted}");

            Assert.AreEqual(55, blueprintWorth, "the generic kit's blueprint worth, which is not a price");
            Assert.AreEqual(12, stagedWorth, "Orrit prices the one mended trap he patched");
            Assert.IsTrue(TradeSystem.BuyFromTrader(player, orrit, trap, out string refusal), refusal);

            int paid = purseBefore - TradeSystem.GetDrams(player);
            TestContext.WriteLine($"drams that actually moved                 {paid}");
            TestContext.WriteLine($"purse after                              {TradeSystem.GetDrams(player)}"
                + $" ({paid * 100 / Math.Max(1, purseBefore)}% of the start spent)");
            Assert.AreEqual(quoted, paid, "the quote is what the purchase charges");
            Assert.AreEqual(menderBefore + paid, TradeSystem.GetDrams(orrit), "and it reaches the mender");
            Assert.AreSame(player, trap.GetPart<PhysicsPart>().InInventory, "the trap is the player's");
            Assert.IsNull(MendedTrap(orrit), "and off his shelf");

            // ── what one lot of fish brings back ──────────────────────────
            TestContext.WriteLine("");
            TestContext.WriteLine("lot   counter rate   short-kitchen worth   deliveries to clear the trap");
            foreach (int size in new[] { 1, 2, 3, 4 })
            {
                var lot = factory.CreateEntity(FishTrapPart.FishBlueprint);
                lot.GetPart<StackerPart>().StackCount = size;
                int counter = TradeSystem.GetSellPrice(lot, performance, sella);
                int worth = (int)(TradeSystem.GetItemValue(lot) * RegionalValue.Modifier(lot, sella));
                TestContext.WriteLine($"{size,3}   {counter,12}   {worth,19}   "
                    + $"{(worth > 0 ? Math.Ceiling(paid / (double)worth).ToString() : "-"),28}");
                Assert.Greater(worth, counter, "a short kitchen must beat the counter at every lot size");
            }
            TestContext.WriteLine("");
            TestContext.WriteLine("The pond gives one fish a day, so the deliveries column is also a day count"
                + " once the first lot is in hand.");
        }

        /// <summary>
        /// Standing and Ego are the two terms that move the entry cost most, so the
        /// sensitivity table the audit modelled is measured here against the real item.
        /// </summary>
        [Test]
        public void Receipts_WhatChangesTheEntryCost()
        {
            var (zone, player, orrit, _) = Morrowfast();
            var trap = MendedTrap(orrit);
            TestContext.WriteLine("Ego   performance   trap price   % of a 50-dram start");
            foreach (int ego in new[] { 10, 12, 14, 16, 18, 20, 24 })
            {
                player.GetStat("Ego").BaseValue = ego;
                double performance = TradeSystem.GetTradePerformance(player);
                int price = TradeSystem.GetBuyPrice(trap, performance, orrit);
                TestContext.WriteLine($"{ego,3}   {performance,11:0.##}   {price,10}   {price * 100 / 50,20}");
            }
            player.GetStat("Ego").BaseValue = 16;

            TestContext.WriteLine("");
            TestContext.WriteLine("standing          modifier   trap price");
            foreach (var attitude in new[] { PlayerReputation.Attitude.Hated, PlayerReputation.Attitude.Disliked,
                PlayerReputation.Attitude.Neutral, PlayerReputation.Attitude.Liked, PlayerReputation.Attitude.Loved })
            {
                SetStanding(orrit, attitude);
                double modifier = TradeSystem.GetFactionModifier(orrit);
                TestContext.WriteLine($"{attitude,-16}  {modifier,8:0.##}   "
                    + $"{TradeSystem.GetBuyPrice(trap, TradeSystem.GetTradePerformance(player), orrit),10}");
            }
            PlayerReputation.Reset();
        }

        private static void SetStanding(Entity trader, PlayerReputation.Attitude attitude)
        {
            string faction = FactionManager.GetFaction(trader);
            PlayerReputation.Set(faction, attitude switch
            {
                PlayerReputation.Attitude.Loved => PlayerReputation.LOVED_THRESHOLD,
                PlayerReputation.Attitude.Liked => PlayerReputation.LIKED_THRESHOLD,
                PlayerReputation.Attitude.Disliked => PlayerReputation.DISLIKED_THRESHOLD,
                PlayerReputation.Attitude.Hated => PlayerReputation.HATED_THRESHOLD, _ => 0
            });
            Assert.AreEqual(attitude, PlayerReputation.GetAttitude(faction), "the standing fixture must land");
        }
        // ════════════════════════════════════════════════════════════════════
        // §7 — the three ways into fishing, priced against each other
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// What it costs to start fishing, by route, measured in the real settlement. The
        /// woven trap exists so that a player who has nothing but time can fish: three
        /// coils of knotflax, gathered, weigh nothing against 35 drams. Buying the coils
        /// instead is cheaper than buying the trap but not free, and the bought trap is
        /// still the better tool — four fish to two.
        /// </summary>
        [Test]
        public void Receipts_TheThreeWaysIntoFishing()
        {
            var (zone, player, orrit, _) = Morrowfast();
            var trap = MendedTrap(orrit);
            Assert.IsNotNull(trap, "Orrit must be holding his mended trap");
            double performance = TradeSystem.GetTradePerformance(player);
            int bought = TradeSystem.GetBuyPrice(trap, performance, orrit, 1);

            var cord = orrit.GetPart<InventoryPart>().Objects
                .FirstOrDefault(item => item?.BlueprintName == "KnotflaxCord");
            Assert.IsNotNull(cord, "Orrit must stock knotflax cord, or the woven trap has no shop route");
            int coils = cord.GetPart<StackerPart>()?.StackCount ?? 1;
            int threeCoils = TradeSystem.GetBuyPrice(cord, performance, orrit, 3);

            var woven = factory.CreateEntity("WovenFishTrap");
            int wovenWorth = TradeSystem.GetItemValue(woven, 1);

            TestContext.WriteLine($"Morrowfast seed 64, Ego {player.GetStat("Ego").Value},"
                + $" performance {performance:0.##}, {TradeSystem.GetDrams(player)} drams to hand."
                + $" Orrit holds {coils} coils of cord.");
            TestContext.WriteLine("");
            TestContext.WriteLine("route                                   drams   holds   where the cost falls");
            TestContext.WriteLine($"buy Orrit's mended wicker trap          {bought,5}   {FishTrapPart.MaxHeld,5}   drams, all at once");
            TestContext.WriteLine($"buy three coils and weave it            {threeCoils,5}   {woven.GetPart<FishTrapPart>().Capacity,5}   drams, rather fewer");
            TestContext.WriteLine($"gather three coils and weave it             0   {woven.GetPart<FishTrapPart>().Capacity,5}   a detour and an evening");
            TestContext.WriteLine("");
            TestContext.WriteLine($"the woven trap is worth {wovenWorth} against the wicker weir's"
                + $" {TradeSystem.GetItemValue(trap, 1)}: cheaper to make, worth less, and it holds half as much.");

            Assert.Less(threeCoils, bought, "buying the materials must undercut buying the finished trap");
            Assert.Greater(threeCoils, 0, "but it is not free unless you gather");
            Assert.AreEqual(2, woven.GetPart<FishTrapPart>().Capacity);
            Assert.Less(wovenWorth, TradeSystem.GetItemValue(trap, 1),
                "and the bought trap keeps its value as the better tool");
        }

        /// <summary>
        /// Weaving is not an arbitrage: three coils and the trap they become fetch the
        /// same across the counter, so nobody weaves traps to sell them.
        /// </summary>
        [Test]
        public void WeavingCordIntoATrapIsNotAWayToMakeMoney()
        {
            var (zone, player, orrit, _) = Morrowfast();
            double performance = TradeSystem.GetTradePerformance(player);
            var cord = factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            var woven = factory.CreateEntity("WovenFishTrap");
            int coils = TradeSystem.GetSellPrice(cord, performance, orrit, 3);
            int trap = TradeSystem.GetSellPrice(woven, performance, orrit, 1);
            TestContext.WriteLine($"three coils sell for {coils}; the trap they weave into sells for {trap}.");
            Assert.LessOrEqual(trap, coils + 1, "weaving must not conjure drams out of cord");
        }

    }
}

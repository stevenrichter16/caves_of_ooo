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
    /// §3's third lifestyle, measured the same way as the fisher and the artisan: a
    /// gatherer who owns no tools, buys nothing, kills nothing, and lives off what the
    /// Morrowfast region offers to bare hands. The test does not assume what that is —
    /// it surveys four real zones, asks each source what a toolless player may do with
    /// it, and gathers only the rows the game actually offers.
    ///
    /// A controlled bench, clearly identified as such: the zones, the plants, the routes,
    /// the verbs, the clock and the trade are real, and every step goes through the
    /// command a key press would reach. What it is not is a session played at a keyboard:
    /// the player is placed at a zone's ordinary arrival edge instead of travelling the
    /// overworld, and the turns are taken by the harness.
    /// </summary>
    public sealed class GathererExpeditionTests
    {
        private const int Seed = 64;
        private EntityFactory factory, previousTrader, previousRestock, previousReaction, previousHarvest, previousSeed, previousCrop;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTrader = TraderPart.Factory; previousRestock = TraderRestockSystem.Factory;
            previousReaction = MaterialReactionResolver.Factory; previousHarvest = HarvestablePart.Factory;
            previousSeed = SeedPart.Factory; previousCrop = CropSystem.Factory;
            previousRng = TraderPart.Rng; previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            TraderPart.Factory = factory; TraderRestockSystem.Factory = factory;
            MaterialReactionResolver.Factory = factory; HarvestablePart.Factory = factory;
            SeedPart.Factory = factory; CropSystem.Factory = factory;
            TraderPart.Rng = new System.Random(Seed);
            FactionManager.Initialize(); PlayerReputation.Reset(); MessageLog.Clear();
            PackableFixtureRegistry.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTrader; TraderRestockSystem.Factory = previousRestock;
            MaterialReactionResolver.Factory = previousReaction; HarvestablePart.Factory = previousHarvest;
            SeedPart.Factory = previousSeed; CropSystem.Factory = previousCrop;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests(); PackableFixtureRegistry.ResetForTests();
            SettlementRuntime.ActiveZone = null; PlayerReputation.Reset(); FactionManager.Reset();
        }

        private static int Walk(Zone zone, Entity walker, Entity target, int limit = 400)
        {
            for (int turns = 0; turns < limit; turns++)
            {
                var here = zone.GetEntityCell(walker); var there = zone.GetEntityCell(target);
                if (here == null || there == null) return -1;
                if (Math.Max(Math.Abs(here.X - there.X), Math.Abs(here.Y - there.Y)) <= 1) return turns;
                var route = FindPath.ToContact(zone, walker, target, avoidHazards: true);
                if (!route.Usable || route.Steps.Count == 0) return -1;
                var (dx, dy) = route.Steps[0];
                if (!MovementSystem.TryMove(walker, zone, dx, dy)) return -1;
                TurnManager.Active.AdvanceClock(1);
            }
            return -1;
        }

        private static bool Arrive(Zone zone, Entity player, bool fromEast)
        {
            foreach (int x in fromEast ? Enumerable.Range(0, Zone.Width).Reverse() : Enumerable.Range(0, Zone.Width))
                for (int y = 2; y < Zone.Height - 2; y++)
                    if (zone.GetCell(x, y) is { IsInterior: false } cell && !cell.IsWall()
                        && !cell.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true })
                        && zone.AddEntity(player, x, y))
                        return true;
            return false;
        }

        private static readonly string[] Region =
        {
            MorrowfastSceneRuntime.ZoneID, RepairCultivationSite.ZoneID, "Overworld.2.5.0", "Overworld.3.5.0"
        };

        private static int Units(Entity item) => item?.GetPart<StackerPart>()?.StackCount ?? (item == null ? 0 : 1);

        /// <summary>A row that actually puts the source's yield within reach. Examine reads
        /// it and Break destroys it; neither is gathering, and counting them was how a first
        /// draft of this receipt claimed 77 gatherable sources in a zone that has six.</summary>
        private static bool Yields(string row) => row == "Harvest" || row == "Open" || row == "Collect"
            || row == "Take" || row == "Gather" || row == "Pick";

        /// <summary>
        /// What is actually there to gather, and what a counter pays for it. Surveys four
        /// real zones around Morrowfast, asks every harvestable source what a player with
        /// nothing in hand may do with it, and prices the yield. No assumption about which
        /// plants exist or which rows are open: the game answers both.
        /// </summary>
        [Test]
        public void Receipts_WhatTheRegionOffersBareHands()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var pricer = factory.CreateEntity("Player");
            double performance = TradeSystem.GetTradePerformance(pricer);
            TestContext.WriteLine($"seed {Seed}, a player carrying no tools, performance {performance:0.00}.");
            TestContext.WriteLine("");
            int openTotal = 0, shutTotal = 0;
            foreach (string id in Region)
            {
                var zone = manager.GetZone(id);
                manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                var hands = factory.CreateEntity("Player");
                hands.GetPart<InventoryPart>().MaxWeight = 400;
                Assert.IsTrue(Arrive(zone, hands, fromEast: true), id);
                var sources = zone.GetAllEntities().Where(e => e?.GetPart<HarvestablePart>() != null).ToArray();
                var groups = sources.GroupBy(e => e.BlueprintName).OrderByDescending(g => g.Count()).ToArray();
                TestContext.WriteLine($"{id}: {sources.Length} harvestable sources, {groups.Length} kinds");
                foreach (var group in groups)
                {
                    var one = group.First();
                    var part = one.GetPart<HarvestablePart>();
                    var yield = string.IsNullOrEmpty(part.YieldBlueprint) ? null : factory.CreateEntity(part.YieldBlueprint);
                    int worth = yield == null ? 0 : TradeSystem.GetItemValue(yield, 1);
                    var rows = WorldInteractionSystem.GatherActions(one, hands).ToArray();
                    // Examine and Break are not gathering: a count that includes them says
                    // "77 sources are open to bare hands" about a zone holding six. Only a row
                    // that puts the yield within reach counts.
                    var open = rows.Where(r => !r.IsDisabled && Yields(r.Name)).Select(r => r.Name).Distinct().ToArray();
                    var shut = rows.Where(r => r.IsDisabled).Select(r => r.Name + "[" + r.DisabledCode + "]").Distinct().ToArray();
                    if (open.Length > 0) openTotal += group.Count(); else shutTotal += group.Count();
                    TestContext.WriteLine($"  {group.Key,-22} x{group.Count(),-4}"
                        + $" yields {part.YieldBlueprint ?? "(nothing)",-22} worth {worth,3}"
                        + $"  bare hands: {(open.Length > 0 ? string.Join(",", open) : "—")}"
                        + (shut.Length > 0 ? "   shut: " + string.Join(",", shut) : ""));
                }
            }
            TestContext.WriteLine("");
            TestContext.WriteLine($"{openTotal} sources yield to bare hands across these four zones;"
                + $" {shutTotal} hold something but will not give it up without a tool."
                + " Every other row on them is Examine, which gathers nothing.");
            Assert.Greater(openTotal, 0, "a gatherer with no tools must have something to gather in the opening region");
        }

        /// <summary>
        /// The gatherer's expedition: arrive, gather what bare hands may gather, carry it
        /// to Morrowfast and sell it over a real counter. Every quote is read from the
        /// counter that would pay it, and the receipt prints drams per turn so this
        /// lifestyle can be compared with the fisher's and the artisan's.
        /// </summary>
        [Test]
        public void Receipts_TheGathererExpedition()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var player = factory.CreateEntity("Player");
            player.GetPart<InventoryPart>().MaxWeight = 400;
            int opening = TradeSystem.GetDrams(player), turns = 0;

            // Gather in whichever of the region's zones offers bare hands the most.
            string best = null; int bestOpen = -1;
            foreach (string id in Region)
            {
                var zone = manager.GetZone(id);
                manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                var hands = factory.CreateEntity("Player");
                Assert.IsTrue(Arrive(zone, hands, fromEast: true), id);
                int open = zone.GetAllEntities().Count(e => e?.GetPart<HarvestablePart>() != null
                    && WorldInteractionSystem.GatherActions(e, hands).Any(r => !r.IsDisabled && Yields(r.Name)));
                if (open > bestOpen) { bestOpen = open; best = id; }
                zone.RemoveEntity(hands);
            }
            Assert.IsNotNull(best);
            var field = manager.GetZone(best);
            manager.SetActiveZone(field); SettlementRuntime.ActiveZone = field;
            Assert.IsTrue(Arrive(field, player, fromEast: true));
            TestContext.WriteLine($"seed {Seed}. {opening} drams, no tools, nothing bought, nothing killed.");
            TestContext.WriteLine($"Gathering in {best}, where {bestOpen} sources yield to bare hands.");
            TestContext.WriteLine("");
            TestContext.WriteLine("step                                               turns  items  drams");
            int Carried() => player.GetPart<InventoryPart>().Objects.Where(i => i != null).Sum(Units);
            void Line(string label) => TestContext.WriteLine($"{label,-48} {turns,6} {Carried(),6} {TradeSystem.GetDrams(player),6}");
            Line("arrived");

            var gathered = new System.Collections.Generic.List<string>();
            int walking = 0;
            foreach (var source in field.GetAllEntities()
                .Where(e => e?.GetPart<HarvestablePart>() != null)
                .OrderBy(e => field.GetEntityPosition(e).Item1).ToArray())
            {
                if (gathered.Count >= 8) break;
                var rows = WorldInteractionSystem.GatherActions(source, player).ToArray();
                if (!rows.Any(r => !r.IsDisabled && Yields(r.Name))) continue;
                int walk = Walk(field, player, source);
                if (walk < 0) continue;
                turns += walk; walking += walk;
                var row = WorldInteractionSystem.GatherActions(source, player)
                    .FirstOrDefault(r => !r.IsDisabled && Yields(r.Name));
                if (row == null) continue;
                int before = Carried();
                if (!InventorySystem.PerformAction(player, source, row.Command, field)) continue;
                turns++;
                if (Carried() == before)
                {
                    var ground = field.GetEntityCell(player)?.Objects
                        .FirstOrDefault(item => item != null && item.GetPart<PhysicsPart>()?.Takeable == true);
                    if (ground != null && InventorySystem.PerformAction(player, ground, "Pickup", field)) turns++;
                }
                if (Carried() > before) gathered.Add(row.Name);
                Line($"{row.Display} ({source.GetDisplayName()})");
            }
            Assert.IsNotEmpty(gathered, "bare hands must actually fill a pack somewhere in the opening region");

            // Carry it to Morrowfast. Arrival at the zone edge is the harness's step.
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(town); SettlementRuntime.ActiveZone = town;
            field.RemoveEntity(player);
            Assert.IsTrue(Arrive(town, player, fromEast: false));
            turns += 24;   // the overworld step, charged at the artisan expedition's rate
            Line("carried to Morrowfast");

            var counters = new[] { "southwest-craftsperson", "east-provisioner" }
                .Select(id => MorrowfastSceneRuntime.FindOwner(town, id)).Where(c => c != null).ToArray();
            Assert.IsNotEmpty(counters);
            double perf = TradeSystem.GetTradePerformance(player);
            foreach (var good in player.GetPart<InventoryPart>().Objects.Where(i => i != null).ToArray())
            {
                var quotes = counters.Select(c => (c, price: TradeSystem.GetSellPrice(good, perf, c))).ToArray();
                TestContext.WriteLine($"  {good.GetDisplayName(),-26} x{Units(good),-3} worth {TradeSystem.GetItemValue(good),3}"
                    + "  " + string.Join("  ", quotes.Select(q => $"{q.c.GetDisplayName()}: {q.price}")));
                var paying = quotes.OrderByDescending(q => q.price).First();
                if (paying.price <= 0) continue;
                int walk = Walk(town, player, paying.c);
                if (walk < 0) continue;
                turns += walk; walking += walk;
                if (!TradeSystem.SellToTrader(player, paying.c, good, out string refused))
                {
                    TestContext.WriteLine($"    refused: {refused}");
                    continue;
                }
                turns++;
                Line($"sold to {paying.c.GetDisplayName()}");
            }

            int earned = TradeSystem.GetDrams(player) - opening;
            TestContext.WriteLine("");
            TestContext.WriteLine($"{gathered.Count} gathering actions, {turns} turns,"
                + $" {earned} drams net ({(turns > 0 ? earned / (double)turns : 0):0.00} per turn,"
                + $" {turns / (double)WorldClock.DayLengthTicks:0.00} game days).");
            TestContext.WriteLine($"Of those turns {walking} were walking and {turns - walking - 24} were acting;"
                + " 24 are the overworld step. The walk is this harness's doing as much as the game's:"
                + " it drops the player at the zone's east edge and the sources lie west, so read the"
                + " per-turn figure as a floor, not as the game's own geography.");
            Assert.Greater(earned, 0, "a day of gathering has to be worth more than nothing");
        }

    }
}

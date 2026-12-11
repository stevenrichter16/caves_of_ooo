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
    /// §14's contrasting route: the same player, the same seed, the same world, and no
    /// fishing at all. A gatherer-artisan chops trees at the allotment one step west of
    /// Morrowfast, makes a camp box out of the timber, and sells it — against the
    /// alternative of selling the raw timber over the same counter.
    ///
    /// A controlled bench, clearly identified as such: the zones, the trees, the routes,
    /// the verbs, the recipe, the clock and the trade are real, and every step goes
    /// through the command a key press would reach. What it is not is a session played at
    /// a keyboard: the player is placed at the zone's ordinary arrival edge instead of
    /// travelling the overworld, and the turns are taken by the harness.
    /// </summary>
    public sealed class TimberArtisanExpeditionTests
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

        private static int Timber(Entity player) => player.GetPart<InventoryPart>().Objects
            .Where(item => item?.BlueprintName == "SalvagedTimber")
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        /// <summary>
        /// Every timber source in the region refuses an ordinary chop without a cutting
        /// tool ("Salvaging timber requires a sound hatchet in your pack or hand"). The
        /// mender sells the timber, the cord and the fire clay, and the only tool on his
        /// shelf that cuts wood was a *pair* of daggers — and a lot is bought whole, so it
        /// cost 58 drams against a starting purse of 50. Measured, not assumed: the
        /// purchase is actually attempted below. His shelf now also carries one hatchet,
        /// at 35, the same price as the mended fish trap beside it.
        /// </summary>
        [Test]
        public void TheMenderWhoSellsTimberAlsoSellsTheToolItTakes()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(town); SettlementRuntime.ActiveZone = town;
            var orrit = MorrowfastSceneRuntime.FindOwner(town, "southwest-craftsperson");
            Assert.IsNotNull(orrit);
            var shelf = orrit.GetPart<InventoryPart>().Objects.Where(item => item != null).ToArray();
            var player = factory.CreateEntity("Player");
            double performance = TradeSystem.GetTradePerformance(player);
            TestContext.WriteLine($"{orrit.GetDisplayName()}, purse {TradeSystem.GetDrams(orrit)},"
                + $" and a player with {TradeSystem.GetDrams(player)} drams at performance {performance:0.00}:");
            foreach (var item in shelf)
                TestContext.WriteLine($"  {item.GetDisplayName(),-24}"
                    + $" x{item.GetPart<StackerPart>()?.StackCount ?? 1,-3}"
                    + $" worth {TradeSystem.GetItemValue(item),3}"
                    + $" costs {TradeSystem.GetBuyPrice(item, performance, orrit, 1),3}"
                    + (item.GetPart<CuttingToolPart>() != null ? "   <- cuts wood" : ""));
            TestContext.WriteLine("");
            var tools = shelf.Where(item => item.GetPart<CuttingToolPart>() != null).ToArray();
            Assert.IsNotEmpty(tools, "the mender must sell something that can cut timber");
            var affordable = tools.Where(tool =>
            {
                var buyer = factory.CreateEntity("Player");
                buyer.GetPart<InventoryPart>().MaxWeight = 400;
                int had = TradeSystem.GetDrams(buyer);
                int quotedOne = TradeSystem.GetBuyPrice(tool, performance, orrit, 1);
                int quotedAll = TradeSystem.GetBuyPrice(tool, performance, orrit);
                bool bought = TradeSystem.BuyFromTrader(buyer, orrit, tool, out string why);
                TestContext.WriteLine($"{tool.GetDisplayName(),-20} quote(1)={quotedOne,3} quote(lot)={quotedAll,3}"
                    + $" starting purse {had} -> {TradeSystem.GetDrams(buyer)}:"
                    + $" {(bought ? "bought" : "refused — " + why)}");
                return bought;
            }).ToArray();
            Assert.IsNotEmpty(affordable,
                "a starting purse has to be able to buy one of them, or every timber source stays shut");
            Assert.IsTrue(affordable.Any(tool => tool.BlueprintName == "Hatchet"),
                "the single hatchet is the one it can afford; the daggers come as a pair");
        }

        /// <summary>
        /// The whole artisan route, end to end, with no fishing and no gifted money:
        /// walk, chop, build, carry, sell. Prints what the same timber would have fetched
        /// unworked, so the craft step can be judged rather than assumed.
        /// </summary>
        [Test]
        public void Receipts_TheTimberArtisanExpedition()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var player = factory.CreateEntity("Player");
            int purse = TradeSystem.GetDrams(player), turns = 0;

            var allotment = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(allotment); SettlementRuntime.ActiveZone = allotment;
            Assert.IsTrue(Arrive(allotment, player, fromEast: true));
            player.GetPart<InventoryPart>().MaxWeight = 400;
            TestContext.WriteLine($"seed {Seed}. The player starts with {purse} drams, spends none,"
                + " and never touches a pond.");
            TestContext.WriteLine("");
            TestContext.WriteLine("step                                               turns timber  drams");
            void Line(string label) => TestContext.WriteLine($"{label,-48} {turns,6} {Timber(player),6} {TradeSystem.GetDrams(player),6}");
            Line("arrived at the allotment");

            // The chop row refuses without a cutting tool, so the first errand is the
            // mender's counter — paid for out of the starting purse, nothing given.
            var town0 = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            var orrit0 = MorrowfastSceneRuntime.FindOwner(town0, "southwest-craftsperson");
            // What a player would do: take the cheapest lot that cuts wood and that the
            // purse can actually pay for. The daggers come as a pair at 58.
            var hatchet = orrit0.GetPart<InventoryPart>().Objects
                .Where(item => item?.GetPart<CuttingToolPart>() != null)
                .OrderBy(item => TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(player), orrit0))
                .FirstOrDefault(item => TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(player), orrit0)
                    <= TradeSystem.GetDrams(player));
            Assert.IsNotNull(hatchet, "the mender has to sell a cutting tool");
            int hatchetPrice = TradeSystem.GetBuyPrice(hatchet, TradeSystem.GetTradePerformance(player), orrit0, 1);
            int hatchetLot = TradeSystem.GetBuyPrice(hatchet, TradeSystem.GetTradePerformance(player), orrit0);
            TestContext.WriteLine($"  (the mender's {hatchet.GetDisplayName()}: {hatchetPrice} for one,"
                + $" {hatchetLot} for the lot, against {TradeSystem.GetDrams(player)} drams)");
            Assert.IsTrue(TradeSystem.BuyFromTrader(player, orrit0, hatchet, out string refused),
                "buying the hatchet: " + (refused ?? "no reason given"));
            turns++;
            Line($"bought {hatchet.GetDisplayName()} for {hatchetPrice}");

            var woods = allotment.GetAllEntities()
                .Where(item => item?.GetPart<HarvestablePart>() is { YieldBlueprint: "SalvagedTimber" })
                .OrderBy(item => allotment.GetEntityPosition(item).Item1).ToArray();
            Assert.IsNotEmpty(woods, "the allotment must hold trees");
            TestContext.WriteLine($"  ({woods.Length} timber sources stand in this zone)");

            int chopped = 0;
            foreach (var wood in woods)
            {
                if (Timber(player) >= 4) break;
                int walk = Walk(allotment, player, wood);
                if (walk < 0) continue;
                turns += walk;
                var offered = WorldInteractionSystem.GatherActions(wood, player).ToArray();
                var row = offered.FirstOrDefault(r => !r.IsDisabled && r.Name == "Harvest");
                if (row == null)
                {
                    TestContext.WriteLine($"  {wood.GetDisplayName()} offered nothing takeable: "
                        + string.Join(" / ", offered.Select(r => r.Display + (r.IsDisabled ? $" [{r.DisabledCode}]" : ""))));
                    continue;
                }
                int before = Timber(player);
                if (!InventorySystem.PerformAction(player, wood, row.Command, allotment))
                {
                    TestContext.WriteLine($"  \"{row.Display}\" refused: " + string.Join(" | ", MessageLog.GetRecent(2)));
                    continue;
                }
                turns++; chopped++;
                if (Timber(player) == before)
                {
                    // Where a yield lands on the ground, picking it up is its own ordinary action.
                    var ground = allotment.GetEntityCell(player).Objects
                        .Concat(allotment.GetEntityCell(wood)?.Objects ?? Enumerable.Empty<Entity>())
                        .FirstOrDefault(item => item?.BlueprintName == "SalvagedTimber");
                    if (ground != null && InventorySystem.PerformAction(player, ground, "Pickup", allotment)) turns++;
                }
                Line($"{row.Display} ({wood.GetDisplayName()})");
            }
            Assert.GreaterOrEqual(Timber(player), 4, $"four timber must be gatherable on foot; chopped {chopped}");

            var stack = player.GetPart<InventoryPart>().Objects.First(item => item?.BlueprintName == "SalvagedTimber");
            int rawUnits = Timber(player);
            double performance = TradeSystem.GetTradePerformance(player);

            var box = InventorySystem.GetActions(player, stack)
                .FirstOrDefault(row => row.Command == "PrepareRecipe|make_camp_box");
            Assert.IsNotNull(box, "the camp-box row has to be on carried timber: "
                + string.Join(" / ", InventorySystem.GetActions(player, stack).Select(r => r.Display)));
            TestContext.WriteLine("");
            TestContext.WriteLine($"the row the artisan sees: [{box.Display}] {box.RecipeInstructions}");
            Assert.IsFalse(box.IsDisabled, box.DisabledCode + " " + box.DisabledReason);
            Assert.IsTrue(InventorySystem.PerformAction(player, stack, box.Command, allotment), "building the box");
            turns++;
            var built = player.GetPart<InventoryPart>().Objects.FirstOrDefault(item => item?.BlueprintName == "CampBox");
            Assert.IsNotNull(built, "a camp box");
            Line("built the camp box");

            // ── the town, and the sale ────────────────────────────────────
            Assert.IsTrue(allotment.RemoveEntity(player));
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(town); SettlementRuntime.ActiveZone = town;
            Assert.IsTrue(town.AddEntity(player, 21, 15), "the west bank verge");
            var orrit = MorrowfastSceneRuntime.FindOwner(town, "southwest-craftsperson");
            Assert.IsNotNull(orrit, "the mender must be at his counter");
            int walkToHim = Walk(town, player, orrit);
            Assert.GreaterOrEqual(walkToHim, 0, "the mender must be walkable");
            turns += walkToHim;
            Line($"carried it to {orrit.GetDisplayName()}");

            int boxQuote = TradeSystem.GetSellPrice(built, performance, orrit, 1);
            var rawSample = factory.CreateEntity("SalvagedTimber");
            rawSample.GetPart<StackerPart>().StackCount = rawUnits;
            int rawQuote = TradeSystem.GetSellPrice(rawSample, performance, orrit, rawUnits);
            int before2 = TradeSystem.GetDrams(player);
            Assert.IsTrue(TradeSystem.SellToTrader(player, orrit, built, out string refusal),
                "the mender has to buy the box: " + (refusal ?? "no reason given"));
            turns++;
            int paid = TradeSystem.GetDrams(player) - before2;
            Line("sold the box");

            TestContext.WriteLine("");
            TestContext.WriteLine($"RECEIPT: {turns} turns ({turns / (double)WorldClock.DayLengthTicks:0.00} game days),"
                + $" {chopped} tree(s) chopped, {hatchetPrice} drams spent on the hatchet, {paid} earned,"
                + $" purse {purse} -> {TradeSystem.GetDrams(player)}.");
            TestContext.WriteLine($"the hatchet pays for itself in"
                + $" {Math.Ceiling(hatchetPrice / (double)paid):0} boxes and then keeps cutting;"
                + $" {woods.Length} timber sources stand in this one zone.");
            TestContext.WriteLine($"the same {rawUnits} timber sold unworked over the same counter would have"
                + $" fetched {rawQuote}; the box quoted {boxQuote} and paid {paid}."
                + $" {Timber(player)} timber is left in the pack.");
            Assert.AreEqual(boxQuote, paid, "the quote is the payment");
            Assert.Greater(paid, rawQuote, "if the craft step paid no better, the artisan route would be a fiction");
            Assert.Greater(paid, 0, "the sale has to pay something");
        }

        /// <summary>
        /// The honest comparison the morning report needs: what each livelihood pays per
        /// turn at the same seed and the same trade performance, with nothing given.
        /// </summary>
        [Test]
        public void Receipts_TheTwoLivelihoodsSideBySide()
        {
            var player = factory.CreateEntity("Player");
            double performance = TradeSystem.GetTradePerformance(player);
            var merchantless = factory.CreateEntity("Provisioner");
            TradeSystem.SetDrams(merchantless, 500);

            int Quote(string blueprint, int units)
            {
                var item = factory.CreateEntity(blueprint);
                if (item.GetPart<StackerPart>() is { } stack) stack.StackCount = units;
                return TradeSystem.GetSellPrice(item, performance, merchantless, units);
            }
            TestContext.WriteLine($"trade performance {performance:0.00} (Ego {player.GetStat("Ego")?.Value}),"
                + " ordinary neutral counter, no regional premium");
            TestContext.WriteLine("");
            TestContext.WriteLine($"{"what you carry in",-28} {"worth",6} {"counter pays",13}");
            foreach (var (label, blueprint, units) in new[]
            {
                ("2 lake perch (woven trap)", "LakePerch", 2),
                ("4 lake perch (wicker weir)", "LakePerch", 4),
                ("4 salvaged timber, unworked", "SalvagedTimber", 4),
                ("1 camp box (4 timber)", "CampBox", 1),
                ("3 knotflax cord, unworked", "KnotflaxCord", 3),
                ("1 woven fish trap (3 cord)", "WovenFishTrap", 1),
            })
            {
                var sample = factory.CreateEntity(blueprint);
                int worth = TradeSystem.GetItemValue(sample) * units;
                TestContext.WriteLine($"{label,-28} {worth,6} {Quote(blueprint, units),13}");
            }
            Assert.Greater(Quote("CampBox", 1), Quote("LakePerch", 4),
                "one camp box out-earns a full wicker weir at an ordinary counter; the morning report says so");
        }
    }
}

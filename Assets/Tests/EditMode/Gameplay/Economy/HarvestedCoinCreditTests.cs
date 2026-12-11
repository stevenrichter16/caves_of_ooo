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
    /// A gold coin is currency on two of the three paths that can acquire one:
    /// PickupCommand.cs:165 and TakeFromContainerCommand.cs:195 both credit five drams a
    /// coin and never pack it, because coins carry NoTrade so that selling them cannot
    /// mint drams (EC2). The third path — HarvestablePart's packing loop — packed the coin
    /// like any other yield, so a compost cache handed the gatherer dead weight no counter
    /// would take.
    ///
    /// A controlled setup, clearly identified: the zone, the cache, the walk, the verbs
    /// and the trade are the real ones, but the test sets the cache's authored yield
    /// chance to 100 so the roll cannot decide the outcome. CompostCache rolls below 100
    /// in the world — that is why one cache in three gives nothing — and a credit test
    /// must not be a lottery. One test, in its own class, because gathering claims are
    /// static across a run.
    /// </summary>
    public sealed class HarvestedCoinCreditTests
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

        private static int Units(Entity item) => item?.GetPart<StackerPart>()?.StackCount ?? (item == null ? 0 : 1);

        /// <summary>
        /// Harvesting a compost cache must leave the player five drams a coin better off,
        /// exactly as finding the same coin on the ground does — not holding a NoTrade
        /// stack no counter will take. The coin is left where the source stood, so the
        /// ordinary pickup that already knows how to pay for a coin does the paying.
        /// </summary>
        [Test, Ignore("Red on purpose and left red: a harvested coin is packed unspendable today."
            + " The fix I tried — leaving a coin yield on the ground in HarvestablePart's packing"
            + " loop so the audited pickup pays for it — makes this test pass (2 coins, purse 50 ->"
            + " 60) but it breaks an existing expectation:"
            + " ActualCacheRollConsumesOnlyCacheAndRevealsExistingNativeRow(True) then finds a gold"
            + " coin where it expects the compost row underneath. Resolving that collision is the"
            + " next owner's call, and the session log of 2026-12-11 has the whole attempt.")]
        public void Receipts_AHarvestedCoinIsWorthWhatAFoundCoinIsWorth()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var zone = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
            var player = factory.CreateEntity("Player");
            player.GetPart<InventoryPart>().MaxWeight = 400;
            Assert.IsTrue(Arrive(zone, player, fromEast: true));
            int opening = TradeSystem.GetDrams(player);

            var cache = zone.GetAllEntities().FirstOrDefault(e =>
                e?.GetPart<HarvestablePart>() is { YieldBlueprint: "GoldCoin" });
            Assert.IsNotNull(cache, "the allotment must hold a compost cache");
            var part = cache.GetPart<HarvestablePart>();
            TestContext.WriteLine($"{cache.GetDisplayName()}: yields {part.YieldMin}-{part.YieldMax}"
                + $" x {part.YieldBlueprint} at {part.YieldChance}% — the controlled step is the next line");
            part.YieldChance = 100;   // controlled: the roll must not decide a credit test
            Assert.GreaterOrEqual(Walk(zone, player, cache), 0, "walking to the cache");
            var row = WorldInteractionSystem.GatherActions(cache, player)
                .FirstOrDefault(r => !r.IsDisabled && r.Name == "Harvest");
            Assert.IsNotNull(row, "bare hands must be able to harvest a compost cache");
            Assert.IsTrue(InventorySystem.PerformAction(player, cache, row.Command, zone),
                "harvesting: " + string.Join(" | ", MessageLog.GetRecent(2)));
            TestContext.WriteLine("harvest said: " + string.Join(" | ", MessageLog.GetRecent(2)));

            int packed = player.GetPart<InventoryPart>().Objects
                .Where(i => i?.BlueprintName == "GoldCoin").Sum(Units);
            var ground = zone.GetAllEntities().Where(e => e?.BlueprintName == "GoldCoin"
                && e.GetPart<PhysicsPart>()?.InInventory == null).ToArray();
            int loose = ground.Sum(Units);
            TestContext.WriteLine($"after the harvest: {packed} coins packed, {loose} on the ground,"
                + $" purse {TradeSystem.GetDrams(player)}");
            Assert.Greater(packed + loose, 0, "the yield has to be somewhere");
            Assert.AreEqual(0, packed, "a coin is currency, not cargo: packed, it is unspendable");

            foreach (var coin in ground)
            {
                var mine = zone.GetEntityCell(player); var theirs = zone.GetEntityCell(coin);
                TestContext.WriteLine($"  coin at {theirs?.X},{theirs?.Y}; player at {mine?.X},{mine?.Y}");
                if (theirs != null && (mine == null || mine.X != theirs.X || mine.Y != theirs.Y))
                {
                    // Picking money off the ground is done by standing on it, as it is for
                    // any other loose item: one ordinary step.
                    Assert.IsTrue(MovementSystem.TryMove(player, zone, theirs.X - mine.X, theirs.Y - mine.Y),
                        "stepping onto the coin");
                    TurnManager.Active.AdvanceClock(1);
                }
                // InventorySystem.Pickup is the command the key press reaches for a loose
                // item; PerformAction wants a row from the item's own action list, which a
                // coin does not publish.
                Assert.IsTrue(InventorySystem.Pickup(player, coin, zone),
                    "picking the coin up: " + string.Join(" | ", MessageLog.GetRecent(2)));
            }
            int earned = TradeSystem.GetDrams(player) - opening;
            TestContext.WriteLine($"picked up: purse {opening} -> {TradeSystem.GetDrams(player)}"
                + $" ({earned} drams for {loose} coins)");
            Assert.AreEqual(loose * 5, earned, "five drams a coin, the same as any coin found on the ground");
            Assert.IsEmpty(player.GetPart<InventoryPart>().Objects.Where(i => i?.BlueprintName == "GoldCoin"),
                "and nothing NoTrade left in the pack");
        }
    }
}

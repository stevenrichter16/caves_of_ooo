using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// A gold coin is currency on every path that can acquire one. PickupCommand and
    /// TakeFromContainerCommand credit five drams a coin and never pack it, because coins
    /// carry NoTrade so that selling them cannot mint drams (EC2). HarvestablePart used to
    /// pack a harvested coin like any other yield, so a compost cache handed the gatherer
    /// dead weight no counter would take. It now credits the purse through the harvest's
    /// own transaction (2026-12-12): no coin entity is placed anywhere, so the compost row
    /// under the cache is revealed as before.
    ///
    /// A controlled setup, clearly identified: the zone, the cache, the walk and the verbs
    /// are the real ones, but each test sets the cache's authored yield chance so the roll
    /// cannot decide the outcome. CompostCache rolls below 100 in the world.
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

        private sealed class Site { public OverworldZoneManager Manager; public Zone Zone; public Entity Player, Cache; public HarvestablePart Part; public int X, Y; }

        /// <summary>The real allotment, a real cache, the walk to it. Controlled: the yield chance.</summary>
        private Site AtTheCache(int chance = 100)
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var zone = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(Arrive(zone, player, fromEast: true));
            var cache = zone.GetAllEntities().FirstOrDefault(e => e?.GetPart<HarvestablePart>() is { YieldBlueprint: "GoldCoin" });
            Assert.IsNotNull(cache, "the allotment must hold a compost cache");
            var part = cache.GetPart<HarvestablePart>();
            TestContext.WriteLine($"{cache.GetDisplayName()}: yields {part.YieldMin}-{part.YieldMax} x {part.YieldBlueprint}"
                + $" at {part.YieldChance}% in the world; this test sets {chance}%");
            part.YieldChance = chance;   // controlled: the roll must not decide a credit test
            Assert.GreaterOrEqual(Walk(zone, player, cache), 0, "walking to the cache");
            var (x, y) = zone.GetEntityPosition(cache);
            return new Site { Manager = manager, Zone = zone, Player = player, Cache = cache, Part = part, X = x, Y = y };
        }

        private static InventoryAction HarvestRow(Site site) => WorldInteractionSystem.GatherActions(site.Cache, site.Player)
            .FirstOrDefault(r => !r.IsDisabled && r.Name == "Harvest");

        /// <summary>The event the Harvest row sends, with a caller's transaction when one is given.</summary>
        private static bool Fire(Site site, InventoryTransaction outer)
        {
            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Command", (object)"Harvest");
            e.SetParameter("Actor", (object)site.Player);
            e.SetParameter("Zone", (object)site.Zone);
            if (outer != null) e.SetParameter("InventoryTransaction", (object)outer);
            site.Cache.FireEvent(e);
            bool handled = e.Handled;
            e.Release();
            return handled;
        }

        private static int Coins(Site site) => site.Player.GetPart<InventoryPart>().Objects.Where(i => i?.BlueprintName == "GoldCoin").Sum(Units)
            + site.Zone.GetAllEntities().Where(e => e?.BlueprintName == "GoldCoin" && e.GetPart<PhysicsPart>()?.InInventory == null).Sum(Units);

        private static int Credited() => MessageLog.GetRecent(4).Select(line =>
            System.Text.RegularExpressions.Regex.Match(line, @": (\d+) gold \((\d+) drams\)")).Where(m => m.Success)
            .Select(m => int.Parse(m.Groups[1].Value)).LastOrDefault();

        /// <summary>
        /// Harvesting a compost cache leaves the player five drams a coin better off,
        /// exactly as finding the same coin on the ground does, once, with no NoTrade
        /// stack in the pack and nothing left lying on the compost row underneath.
        /// </summary>
        [Test]
        public void Receipts_AHarvestedCoinIsWorthWhatAFoundCoinIsWorth()
        {
            var site = AtTheCache();
            int opening = TradeSystem.GetDrams(site.Player);
            bool rowBeneath = site.Zone.GetCell(site.X, site.Y).Objects.Any(o => o.BlueprintName == "CompostRow");
            var row = HarvestRow(site);
            Assert.IsNotNull(row, "bare hands must be able to harvest a compost cache");
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, row.Command, site.Zone),
                "harvesting: " + string.Join(" | ", MessageLog.GetRecent(2)));
            int coins = Credited(), earned = TradeSystem.GetDrams(site.Player) - opening;
            TestContext.WriteLine("harvest said: " + string.Join(" | ", MessageLog.GetRecent(2)));
            TestContext.WriteLine($"purse {opening} -> {TradeSystem.GetDrams(site.Player)} for {coins} coins; coin entities left anywhere: {Coins(site)}");
            Assert.That(coins, Is.InRange(site.Part.YieldMin, site.Part.YieldMax), "the message names the coins rolled");
            Assert.AreEqual(coins * HarvestablePart.DramsPerCoin, earned, "five drams a coin, the same as a coin found on the ground");
            Assert.AreEqual(5, HarvestablePart.DramsPerCoin, "the rate ordinary pickup uses");
            Assert.AreEqual(0, Coins(site), "a coin is currency: none packed, none dropped");
            Assert.IsNull(site.Zone.GetEntityCell(site.Cache), "the cache is spent");
            Assert.AreEqual(rowBeneath, site.Zone.GetCell(site.X, site.Y).Objects.Any(o => o.BlueprintName == "CompostRow"),
                "whatever lay under the cache is still there, and nothing was put on top of it");
            Assert.IsFalse(site.Zone.GetCell(site.X, site.Y).Objects.Any(o => o.BlueprintName == "GoldCoin"));
        }

        /// <summary>Counter-check: the same harvest with a failed roll spends the cache and credits nothing.</summary>
        [Test]
        public void AFailedRollCreditsNothing()
        {
            var site = AtTheCache(chance: 0);
            int opening = TradeSystem.GetDrams(site.Player);
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, HarvestRow(site).Command, site.Zone));
            TestContext.WriteLine("harvest said: " + string.Join(" | ", MessageLog.GetRecent(1)));
            Assert.AreEqual(opening, TradeSystem.GetDrams(site.Player));
            Assert.AreEqual(0, Coins(site));
            Assert.IsTrue(site.Part.Harvested);
        }

        /// <summary>The same input twice pays once: the second press has no cache to harvest.</summary>
        [Test]
        public void ARepeatedHarvestPaysOnce()
        {
            var site = AtTheCache();
            string command = HarvestRow(site).Command;
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, command, site.Zone));
            int after = TradeSystem.GetDrams(site.Player);
            Assert.IsFalse(InventorySystem.PerformAction(site.Player, site.Cache, command, site.Zone), "the spent cache refuses");
            Assert.IsFalse(Fire(site, null), "and so does the part itself");
            Assert.AreEqual(after, TradeSystem.GetDrams(site.Player), "no second credit");
            Assert.AreEqual(0, Coins(site));
        }

        /// <summary>A pack at its limit cannot lose the value: currency needs no room, so nothing is dropped or refused.</summary>
        [Test]
        public void AFullPackStillReceivesTheValue()
        {
            var site = AtTheCache();
            var pack = site.Player.GetPart<InventoryPart>();
            pack.MaxWeight = 0;
            int opening = TradeSystem.GetDrams(site.Player), carried = pack.Objects.Count;
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, HarvestRow(site).Command, site.Zone),
                "harvesting: " + string.Join(" | ", MessageLog.GetRecent(2)));
            Assert.AreEqual(Credited() * 5, TradeSystem.GetDrams(site.Player) - opening);
            Assert.Greater(TradeSystem.GetDrams(site.Player), opening);
            Assert.AreEqual(carried, pack.Objects.Count, "nothing was packed");
            Assert.AreEqual(0, Coins(site), "nothing was dropped");
        }

        /// <summary>A purse that cannot hold the coins refuses the harvest whole: the cache stays, the purse stays.</summary>
        [Test]
        public void APurseThatCannotHoldItRefusesAndTheCacheStays()
        {
            var site = AtTheCache();
            TradeSystem.SetDrams(site.Player, int.MaxValue - 2);
            var row = HarvestRow(site);
            Assert.IsFalse(InventorySystem.PerformAction(site.Player, site.Cache, row.Command, site.Zone));
            Assert.AreEqual(int.MaxValue - 2, TradeSystem.GetDrams(site.Player));
            Assert.IsFalse(site.Part.Harvested, "a refused harvest leaves the cache to be harvested");
            Assert.AreSame(site.Zone.GetCell(site.X, site.Y), site.Zone.GetEntityCell(site.Cache));
            Assert.AreEqual(0, Coins(site));
            TradeSystem.SetDrams(site.Player, 0);
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, HarvestRow(site).Command, site.Zone), "and it still works afterwards");
            Assert.AreEqual(Credited() * 5, TradeSystem.GetDrams(site.Player));
        }

        /// <summary>An outer transaction that rolls back takes the credit and the harvest back with it.</summary>
        [Test]
        public void ARolledBackHarvestCreditsNothingAndRestoresTheCache()
        {
            var site = AtTheCache();
            int opening = TradeSystem.GetDrams(site.Player);
            var outer = new InventoryTransaction();
            Assert.IsTrue(Fire(site, outer));
            Assert.AreEqual(opening, TradeSystem.GetDrams(site.Player), "the credit is not spendable before commit");
            outer.Rollback();
            Assert.AreEqual(opening, TradeSystem.GetDrams(site.Player));
            Assert.IsFalse(site.Part.Harvested);
            Assert.AreSame(site.Zone.GetCell(site.X, site.Y), site.Zone.GetEntityCell(site.Cache));
            Assert.AreEqual(0, Coins(site));
        }

        /// <summary>Save and Continue after the harvest: the purse is what it was, and the cache does not come back.</summary>
        [Test]
        public void AReloadNeitherRepeatsTheCreditNorRestoresTheCache()
        {
            var site = AtTheCache();
            string cacheId = site.Cache.ID;
            Assert.IsTrue(InventorySystem.PerformAction(site.Player, site.Cache, HarvestRow(site).Command, site.Zone));
            int after = TradeSystem.GetDrams(site.Player);
            var state = GameSessionState.Capture("coin", "test", site.Manager, TurnManager.Active, site.Player);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            var zone = loaded.ZoneManager.GetZone(loaded.ActiveZoneID);
            Assert.AreEqual(after, TradeSystem.GetDrams(loaded.Player), "the purse survives as saved");
            Assert.IsFalse(zone.GetAllEntities().Any(e => e.ID == cacheId), "the spent cache is not restored");
            Assert.IsFalse(zone.GetAllEntities().Any(e => e.BlueprintName == "GoldCoin" && zone.GetEntityCell(e) != null
                && zone.GetEntityCell(e).X == site.X && zone.GetEntityCell(e).Y == site.Y), "and no coin appears where it stood");
            Assert.IsFalse(loaded.Player.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == "GoldCoin"));
        }
    }
}

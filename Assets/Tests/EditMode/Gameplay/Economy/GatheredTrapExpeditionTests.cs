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
    /// The free route into fishing, walked rather than asserted: a player who starts with
    /// 50 drams and spends none of them gathers knotflax at the repair allotment, weaves a
    /// trap, carries it to a Stump pond, waits out ordinary turns and sells the catch.
    ///
    /// A controlled bench, clearly identified as such (CLAUDE.md §Deterministic
    /// Self-Auditing Scenarios): the world, the zones, the sources, the routes, the verbs,
    /// the clock and the trade are all real, and every step goes through the command a key
    /// press would reach. What it is not is a session played at a keyboard: the player is
    /// placed at each zone's ordinary arrival edge instead of travelling the overworld, and
    /// the turns are taken by the harness. Printed tables are the measurement; the
    /// assertions are the gates.
    /// </summary>
    public sealed class GatheredTrapExpeditionTests
    {
        private const int Seed = 64;
        private EntityFactory factory, previousTrader, previousRestock, previousReaction, previousHarvest, previousSeed, previousCrop;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTrader = TraderPart.Factory;
            previousRestock = TraderRestockSystem.Factory;
            previousReaction = MaterialReactionResolver.Factory;
            previousHarvest = HarvestablePart.Factory;
            previousSeed = SeedPart.Factory;
            previousCrop = CropSystem.Factory;
            previousRng = TraderPart.Rng;
            previousClock = TurnManager.Active;
            // Start every expedition at the same hour of the same day. Without this the
            // whole fixture inherits whatever clock the test before it left behind: the
            // rain-seam presentation tests advance it about sixteen days to photograph
            // dormant knotflax, and a dormant allotment has no cord in it, so the
            // expedition receipts failed in a wide run and passed alone. Found 2026-12-12.
            var turns = new TurnManager();
            typeof(TurnManager).GetProperty("TickCount").SetValue(turns, 600);
            typeof(TurnManager).GetProperty("Active").SetValue(null, turns);
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            TraderPart.Factory = factory;
            TraderRestockSystem.Factory = factory;
            MaterialReactionResolver.Factory = factory;
            HarvestablePart.Factory = factory;
            SeedPart.Factory = factory;
            CropSystem.Factory = factory;
            TraderPart.Rng = new System.Random(Seed);
            FactionManager.Initialize();
            PlayerReputation.Reset();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTrader;
            TraderRestockSystem.Factory = previousRestock;
            MaterialReactionResolver.Factory = previousReaction;
            HarvestablePart.Factory = previousHarvest;
            SeedPart.Factory = previousSeed;
            CropSystem.Factory = previousCrop;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests();
            SettlementRuntime.ActiveZone = null;
            PlayerReputation.Reset();
            FactionManager.Reset();
        }

        // ── the walk ────────────────────────────────────────────────────────

        /// <summary>Real steps toward a target, one ordinary move per turn. Returns the
        /// turns spent, or -1 if the target could not be reached on foot.</summary>
        private static int Walk(Zone zone, Entity walker, Entity target, int limit = 400)
        {
            for (int turns = 0; turns < limit; turns++)
            {
                var here = zone.GetEntityCell(walker);
                var there = zone.GetEntityCell(target);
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

        /// <summary>Ordinary turns passing while the player waits by the water.</summary>
        private static void Wait(Entity player, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                player.FireEventAndRelease(GameEvent.New("TakeTurn"));
                TurnManager.Active.AdvanceClock(1);
            }
        }

        private static InventoryAction Row(Entity actor, Entity target, string name) =>
            WorldInteractionSystem.GatherActions(target, actor)
                .FirstOrDefault(row => row.Name == name && !row.IsDisabled);

        private static int Coils(Entity player) => player.GetPart<InventoryPart>().Objects
            .Where(item => item?.BlueprintName == "KnotflaxCord")
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        private static Entity[] CordSources(Zone zone) => zone.GetAllEntities()
            .Where(item => item?.GetPart<HarvestablePart>() is { YieldBlueprint: "KnotflaxCord" }
                || item?.GetPart<CropPart>() is { YieldBlueprint: "KnotflaxCord" })
            .ToArray();

        /// <summary>
        /// The accessibility question §7 turns on: a recipe whose material cannot be
        /// reached has failed its purpose. The allotment one world step west of
        /// Morrowfast must hold at least the three coils a trap needs, on ground the
        /// player can walk to from the zone's eastern arrival edge.
        /// </summary>
        [Test]
        public void TheAllotmentHoldsEnoughCordForATrapOnFootFromTheArrivalEdge()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var zone = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(Arrive(zone, player, fromEast: true), "the eastern arrival edge must be standable");
            var (ax, ay) = zone.GetEntityPosition(player);

            var sources = CordSources(zone);
            TestContext.WriteLine($"{zone.ZoneID}, seed {Seed}: arriving at {ax},{ay} from Morrowfast's side.");
            TestContext.WriteLine("");
            TestContext.WriteLine("cord source                   at      coils  turns walked  what it offers on arrival");
            int reachable = 0, walked = 0;
            foreach (var source in sources.OrderBy(item => item.GetDisplayName()))
            {
                var (sx, sy) = zone.GetEntityPosition(source);
                int yield = source.GetPart<HarvestablePart>()?.YieldMin
                    ?? source.GetPart<CropPart>()?.YieldCount ?? 0;
                int turns = Walk(zone, player, source);
                var rows = turns < 0 ? Array.Empty<InventoryAction>()
                    : WorldInteractionSystem.GatherActions(source, player)
                        .Where(row => !row.IsDisabled && row.Name is "Harvest" or "GatherCrop").ToArray();
                if (turns >= 0 && rows.Length > 0) { reachable += yield; walked += turns; }
                TestContext.WriteLine($"{source.GetDisplayName(),-28} {sx,2},{sy,-3} {yield,6}"
                    + $"  {(turns >= 0 ? turns.ToString() : "unreachable"),12}"
                    + $"  {(rows.Length > 0 ? string.Join(", ", rows.Select(row => row.Display)) : "nothing to take yet")}");
            }
            TestContext.WriteLine("");
            TestContext.WriteLine($"{reachable} coils within reach for {walked} turns of walking;"
                + " a woven trap needs 3.");
            Assert.GreaterOrEqual(reachable, 3, "the free route into fishing has to be walkable, or it is a fiction");
        }

        /// <summary>Puts the player on a standable cell at the zone's arrival edge.</summary>
        /// <summary>
        /// Played on 2026-12-12: the only fishable shore a new character can reach near
        /// the opening is the cascade basin one world step north-west of Morrowfast, and
        /// it is permanently inside the Urqu gradient around the Felling-Site. Three
        /// visits, three stoops by a level-12 Sky-Sari: 40, 40 and 22 damage against a
        /// level-1 character's 40 HP. Two of them killed me.
        ///
        /// This test states what is true today, so a change to either side is visible:
        /// the pond is in the gradient, and no fishable water near the opening is out of
        /// it. It is evidence for the owner's decision, not a judgement that the gradient
        /// is wrong: the pressure around the Felling-Site is authored.
        /// </summary>
        /// <summary>
        /// Played on 2026-12-12, four times: a level-12 sky-sari met a level-1 character
        /// at the cascade basin, three times fatally and once for 22 damage on the first
        /// step while I stood on my own trap. The arrival itself is fair (rings 4 and 7,
        /// with a warning); what is waiting by the water on every later visit is what you
        /// left there. Quieter fishable water exists four world steps north. Setting the
        /// trap down on hunted water must say so, and on quiet water must not.
        /// </summary>
        [Test]
        public void SettingTheTrapOnHuntedWaterSaysSo()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            string Place(string zoneId)
            {
                var zone = manager.GetZone(zoneId);
                var shore = FirstShore(zone);
                Assert.IsNotNull(shore, "shore in " + zoneId);
                var player = factory.CreateEntity("Player");
                manager.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                Assert.IsTrue(zone.AddEntity(player, shore.Value.x, shore.Value.y));
                var trap = factory.CreateEntity("WovenFishTrap");
                player.GetPart<InventoryPart>().AddObject(trap);
                var setDown = InventorySystem.GetActions(player, trap)
                    .FirstOrDefault(row => row.Name == "SetDownFixture" && !row.IsDisabled);
                Assert.IsNotNull(setDown, "the set-down verb in " + zoneId);
                MessageLog.Clear();
                Assert.IsTrue(InventorySystem.PerformAction(player, trap, setDown.Command, zone), "setting down");
                string said = string.Join(" | ", MessageLog.GetRecentEntries(8).Select(entry => entry.Text));
                TestContext.WriteLine(zoneId + (UrquPressure.IsActiveAt(zoneId) ? " (hunted): " : " (quiet):  ") + said);
                zone.RemoveEntity(player);
                return said;
            }
            Assert.That(Place("Overworld.2.5.0"), Does.Contain("sari").And.Contains("north"),
                "the hunted basin has to say what hunts it and where quieter water is");
            Assert.That(Place("Overworld.1.2.0"), Does.Not.Contain("sari"),
                "quiet water says nothing: the warning is about this shore, not about fishing");
            var previousStory = NarrativeStatePart.Current;
            try
            {
                NarrativeStatePart.Current = new NarrativeStatePart();
                NarrativeStatePart.Current.SetFact(UrquPressure.StoryFact, 1);
                string warning = Place("Overworld.5.2.0");
                Assert.That(warning, Does.Contain("sari").And.Not.Contain("outside their range"),
                    "A story-wide manifestation can reach the northern basins too.");
            }
            finally { NarrativeStatePart.Current = previousStory; }
        }

        private static (int x, int y)? FirstShore(Zone zone)
        {
            for (int x = 1; x < Zone.Width - 1; x++)
                for (int y = 1; y < Zone.Height - 1; y++)
                    if (FishPond.StructuralAt(zone, x, y) == null && FishPond.TryFind(zone, x, y, out _)
                        && zone.GetCell(x, y) is { IsInterior: false, IsFoundation: false } dry
                        && !dry.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true }))
                        return (x, y);
            return null;
        }

        [Test]
        public void Receipts_HowFarToWaterThatNothingIsHuntingOver()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            TestContext.WriteLine("zone              fishable  urqu  steps from Morrowfast (3,6)");
            for (int x = 0; x <= 8; x++)
                for (int y = 1; y <= 10; y++)
                {
                    string id = WorldMap.ToZoneID(x, y, 0);
                    var zone = manager.GetZone(id);
                    if (zone == null) continue;
                    int cells = 0;
                    for (int cx = 0; cx < Zone.Width; cx++)
                        for (int cy = 0; cy < Zone.Height; cy++)
                            if (FishPond.StructuralAt(zone, cx, cy) != null) cells++;
                    if (cells < FishPond.MinCells) continue;
                    int steps = Math.Max(Math.Abs(x - 3), Math.Abs(y - 6));
                    TestContext.WriteLine($"{id,-18}{cells,8}  {(UrquPressure.IsActiveAt(id) ? "yes" : "NO "),4}  {steps}");
                }
        }

        [Test]
        public void Receipts_TheNearestFishableShoreIsInsideTheUrquGradient()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            TestContext.WriteLine("zone              fishable cells  Urqu gradient");
            bool anyOut = false, pondIn = false;
            // Morrowfast and the cells a new character can walk to in one or two world steps.
            for (int x = 1; x <= 4; x++)
                for (int y = 4; y <= 7; y++)
                {
                    string id = WorldMap.ToZoneID(x, y, 0);
                    var zone = manager.GetZone(id);
                    if (zone == null) continue;
                    int cells = 0;
                    for (int cx = 0; cx < Zone.Width; cx++)
                        for (int cy = 0; cy < Zone.Height; cy++)
                            if (FishPond.StructuralAt(zone, cx, cy) != null) cells++;
                    if (cells < FishPond.MinCells) continue;
                    bool urqu = UrquPressure.IsActiveAt(id);
                    TestContext.WriteLine($"{id,-18}{cells,10}  {(urqu ? "yes" : "no"),13}");
                    if (urqu) { if (x == 2 && y == 5) pondIn = true; } else anyOut = true;
                }
            Assert.IsTrue(pondIn, "the cascade basin at (2,5) is inside the gradient");
            Assert.IsFalse(anyOut, "no fishable water near the opening is outside it; if this fails, one has been added and the finding is answered");
        }

        private static bool Arrive(Zone zone, Entity player, bool fromEast)
        {
            foreach (int x in fromEast
                ? Enumerable.Range(0, Zone.Width).Reverse()
                : Enumerable.Range(0, Zone.Width))
                for (int y = 2; y < Zone.Height - 2; y++)
                    if (zone.GetCell(x, y) is { IsInterior: false } cell
                        && !cell.IsWall() && !cell.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true })
                        && zone.AddEntity(player, x, y))
                        return true;
            return false;
        }

        /// <summary>
        /// The whole free expedition, end to end: walk, gather, weave, carry, set, wait,
        /// take, sell. Nothing is given to the player and nothing is bought.
        /// </summary>
        [Test]
        public void Receipts_TheGatheredTrapExpedition()
        {
            var manager = new OverworldZoneManager(factory, Seed);
            var player = factory.CreateEntity("Player");
            int purse = TradeSystem.GetDrams(player);
            int turns = 0;

            // ── 1. the allotment, one step west of the town ────────────────
            var allotment = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(allotment);
            SettlementRuntime.ActiveZone = allotment;
            Assert.IsTrue(Arrive(allotment, player, fromEast: true));
            player.GetPart<InventoryPart>().MaxWeight = 400;
            TestContext.WriteLine($"seed {Seed}. The player starts with {purse} drams and spends none of them.");
            TestContext.WriteLine("");
            TestContext.WriteLine("step                                               turns  coils  fish  drams");
            int Fish() => player.GetPart<InventoryPart>().Objects
                .Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            void Line(string label) => TestContext.WriteLine($"{label,-48} {turns,6} {Coils(player),6}"
                + $" {Fish(),5} {TradeSystem.GetDrams(player),6}");
            Line("arrived at the allotment");

            foreach (var source in CordSources(allotment).OrderBy(item => item.GetDisplayName()))
            {
                if (Coils(player) >= 3) break;
                int walk = Walk(allotment, player, source);
                if (walk < 0) continue;
                turns += walk;
                var offered = WorldInteractionSystem.GatherActions(source, player).ToArray();
                // "gather into pack" where a crop offers it; a cut crop's yield otherwise
                // lands on the ground and wants a second, separate pickup.
                var harvest = offered.FirstOrDefault(row => !row.IsDisabled && row.Name == "GatherCrop")
                    ?? offered.FirstOrDefault(row => !row.IsDisabled && row.Name == "Harvest");
                if (harvest == null || !InventorySystem.PerformAction(player, source, harvest.Command, allotment))
                {
                    TestContext.WriteLine($"  {source.GetDisplayName()} at"
                        + $" {allotment.GetEntityPosition(source)} gave nothing: offered "
                        + string.Join(" / ", offered.Select(row => row.Display
                            + (row.IsDisabled ? $" [{row.DisabledCode}]" : "")))
                        + " | log: " + string.Join(" | ", MessageLog.GetRecent(3)));
                    continue;
                }
                turns++;
                Line($"{harvest.Display} ({source.GetDisplayName()})");
            }
            Assert.GreaterOrEqual(Coils(player), 3, "three coils have to be gatherable here");

            // ── 2. weaving, in the field, with no station and no tool ──────
            var cord = player.GetPart<InventoryPart>().Objects.First(item => item?.BlueprintName == "KnotflaxCord");
            var weave = InventorySystem.GetActions(player, cord)
                .FirstOrDefault(row => row.Command == "PrepareRecipe|weave_fish_trap");
            Assert.IsNotNull(weave, "the weave row has to be on a carried coil: "
                + string.Join(" / ", InventorySystem.GetActions(player, cord).Select(row => row.Display)));
            Assert.IsFalse(weave.IsDisabled, weave.DisabledCode + " " + weave.DisabledReason);
            Assert.IsTrue(InventorySystem.PerformAction(player, cord, weave.Command, allotment), "weaving");
            turns++;
            var trap = player.GetPart<InventoryPart>().Objects.FirstOrDefault(item => item?.BlueprintName == "WovenFishTrap");
            Assert.IsNotNull(trap, "a woven trap");
            Line($"wove the trap ({weave.Display})");

            // ── 3. the pond, one step north ────────────────────────────────
            Assert.IsTrue(allotment.RemoveEntity(player));
            var (pond, shore) = NearestPond(manager);
            Assert.IsNotNull(pond, "a fishable Stump pond must be within reach of the allotment");
            manager.SetActiveZone(pond);
            SettlementRuntime.ActiveZone = pond;
            Assert.IsTrue(pond.AddEntity(player, shore.x, shore.y), "the shore must be standable");
            Line($"carried it to {pond.ZoneID}, standing {shore.x},{shore.y}");

            var setDown = InventorySystem.GetActions(player, trap)
                .FirstOrDefault(row => row.Name == "SetDownFixture" && !row.IsDisabled);
            Assert.IsNotNull(setDown, "the shore must offer the ordinary set-down verb");
            Assert.IsTrue(InventorySystem.PerformAction(player, trap, setDown.Command, pond), "setting down");
            turns++;
            var rig = trap.GetPart<FishTrapPart>();
            Line($"set the trap down ({setDown.Display}), holds {rig.Capacity}");

            // ── 4. ordinary turns by the water ─────────────────────────────
            int waited = FishTrapPart.CatchTicks * 2;
            Wait(player, waited);
            turns += waited;
            var take = Row(player, trap, FishTrapPart.Command);
            Assert.IsNotNull(take, $"the take verb after {waited} turns, trap holds "
                + rig.HeldNow(pond, WorldClock.CurrentTick));
            Assert.IsTrue(InventorySystem.PerformAction(player, trap, take.Command, pond), "taking the catch");
            turns++;
            Line($"waited {waited} turns and took the catch");

            int caught = player.GetPart<InventoryPart>().Objects
                .Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.Greater(caught, 0, "a full wait on a stocked pond has to pay");

            // ── 5. the town, and the sale ──────────────────────────────────
            Assert.IsTrue(pond.RemoveEntity(player));
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            Assert.IsTrue(town.AddEntity(player, 21, 15), "the west bank verge");
            var sella = MorrowfastSceneRuntime.FindOwner(town, "southern-food-vendor");
            var kitchen = sella.GetPart<MerchantKitchenPart>();
            Line("carried the catch to Morrowfast");
            TestContext.WriteLine("");
            string counterReader = kitchen.DescribeState(new DescribeContext
            { Viewer = player, Zone = town, Cell = town.GetEntityCell(sella) });
            TestContext.WriteLine($"at her counter: {counterReader}");

            int walkToHer = Walk(town, player, sella);
            Assert.GreaterOrEqual(walkToHer, 0, "the player must be able to walk to the cook");
            turns += walkToHer;
            var fish = player.GetPart<InventoryPart>().Objects.First(item => item?.BlueprintName == FishTrapPart.FishBlueprint);
            double performance = TradeSystem.GetTradePerformance(player);
            int counterQuote = TradeSystem.GetSellPrice(fish, performance, sella, caught);
            Line($"walked to {sella.GetDisplayName()}");

            // The reader has just told the player the counter rate and the delivery
            // ceiling. Take the route it points at: the public loading post.
            var post = town.GetCell(26, 15).Objects.Single(item => item.ID == "morrowfast-west-bridge-loading-point");
            var courier = town.GetReadOnlyEntities().Single(item => item.ID == WestBankProduceCourierPart.CourierId);
            int walkToPost = Walk(town, player, post);
            Assert.GreaterOrEqual(walkToPost, 0, "the loading post must be walkable");
            turns += walkToPost;
            var booking = WorldInteractionSystem.GatherCellActions(post, town.GetEntityCell(post), player)
                .FirstOrDefault(row => row.Command?.StartsWith("MerchantHandoff|", StringComparison.Ordinal) == true);
            Assert.IsNotNull(booking, "the post must offer the booking: "
                + string.Join(" / ", WorldInteractionSystem.GatherCellActions(post, town.GetEntityCell(post), player)
                    .Select(row => $"[{row.Display}] {row.Hint}")));
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(post, booking.Command),
                player, town).Success, $"booking: {booking.Display}");
            turns++;
            var order = sella.GetPart<MerchantPickupPart>();
            int quoted = order.Price;
            Line($"booked it: \"{booking.Display}\"");

            int courierTurns = 0;
            for (; courierTurns < 200 && order.Phase != MerchantPickupPhase.Delivered; courierTurns++)
                AIBoredEvent.Check(courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, order.Phase, "the porter must finish the walk");
            turns += courierTurns;
            Line($"the porter carried it in ({courierTurns} of his own turns)");

            int walkBack = Walk(town, player, sella);
            Assert.GreaterOrEqual(walkBack, 0, "and the player can walk back to collect");
            turns += walkBack;
            int before = TradeSystem.GetDrams(player);
            var collect = WorldInteractionSystem.GatherCellActions(sella, town.GetEntityCell(sella), player)
                .Single(row => row.Command?.StartsWith("MerchantPickupPay|", StringComparison.Ordinal) == true);
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(sella, collect.Command),
                player, town).Success, "collecting the payment");
            turns++;
            int paid = TradeSystem.GetDrams(player) - before;
            Line("collected the payment");

            TestContext.WriteLine("");
            TestContext.WriteLine($"RECEIPT: {turns} turns ({turns / (double)WorldClock.DayLengthTicks:0.0} game days)"
                + $" of which {waited} were spent waiting on the trap. 0 drams spent, {paid} earned,"
                + $" purse {purse} -> {TradeSystem.GetDrams(player)}.");
            TestContext.WriteLine($"the same {caught} perch over her counter would have paid {counterQuote};"
                + $" the booking quoted {quoted} and paid {paid}. The trap is still standing at the pond,"
                + " the pond's stock is lighter by what was taken, and the coil left over is still in the pack.");
            Assert.AreEqual(quoted, paid, "the quote is the payment");
            Assert.Greater(paid, counterQuote, "the delivery the reader points at has to be the better sale");
            Assert.Greater(TradeSystem.GetDrams(player), purse, "the free route has to end richer than it started");
        }

        private (Zone zone, (int x, int y) shore) NearestPond(OverworldZoneManager manager)
        {
            var map = manager.WorldMap;
            var candidates = new List<(int x, int y, int away)>();
            for (int x = 0; x < WorldMap.Width; x++)
                for (int y = 0; y < WorldMap.Height; y++)
                    if (map.GetBiome(x, y) == BiomeType.Stump)
                        candidates.Add((x, y, Math.Abs(x - 2) + Math.Abs(y - 6)));
            candidates.Sort((a, b) => a.away.CompareTo(b.away));
            foreach (var (x, y, _) in candidates.Take(8))
            {
                var zone = manager.GetZone($"Overworld.{x}.{y}.0");
                if (zone == null) continue;
                for (int cx = 1; cx < Zone.Width - 1; cx++)
                    for (int cy = 1; cy < Zone.Height - 1; cy++)
                        if (FishPond.StructuralAt(zone, cx, cy) == null && FishPond.TryFind(zone, cx, cy, out _)
                            && zone.GetCell(cx, cy) is { IsInterior: false } dry
                            && !dry.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true }))
                            return (zone, (cx, cy));
            }
            return (null, (-1, -1));
        }
    }
}

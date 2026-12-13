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
    /// 5B: the shortage trade through a real save and load, against the restored world
    /// rather than a round-tripped merchant with a synthetic allowance. The whole session
    /// — zone manager, zone, player, turn manager — goes through
    /// <see cref="GameSessionState"/>, and every figure afterwards comes from the entities
    /// that came back, including the drams.
    ///
    /// A controlled bench (CLAUDE.md §Deterministic Self-Auditing Scenarios): the save
    /// format, the entities, the booking, the porter and the payment are all real; the
    /// catch is placed in the pack rather than fished, which is what makes this a
    /// regression bench and not a playthrough.
    /// </summary>
    public sealed class RestoredWorldDeliveryTests
    {
        private const int StartX = 21, StartY = 15, PostX = 26, PostY = 15;
        private const string Cook = "southern-food-vendor";
        private EntityFactory factory, previousTrader, previousRestock, previousReaction;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTrader = TraderPart.Factory;
            previousRestock = TraderRestockSystem.Factory;
            previousReaction = MaterialReactionResolver.Factory;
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
            TraderPart.Rng = new System.Random(64);
            FactionManager.Initialize();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTrader;
            TraderRestockSystem.Factory = previousRestock;
            MaterialReactionResolver.Factory = previousReaction;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests();
            SettlementRuntime.ActiveZone = null;
            FactionManager.Reset();
        }

        private sealed class World
        {
            public OverworldZoneManager Manager;
            public Zone Zone;
            public Entity Player, Sella, Post, Courier;
            public MerchantPickupPart Order;
            public MerchantKitchenPart Kitchen;
            public int Raw => Sella.GetPart<InventoryPart>().Objects
                .Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
        }

        private World Open(OverworldZoneManager manager = null, Entity arriving = null)
        {
            manager ??= new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var player = arriving ?? factory.CreateEntity("Player");
            if (zone.GetEntityCell(player) == null) Assert.IsTrue(zone.AddEntity(player, StartX, StartY));
            var sella = MorrowfastSceneRuntime.FindOwner(zone, Cook);
            Assert.IsNotNull(sella, "the cook must be in the restored zone");
            return new World
            {
                Manager = manager, Zone = zone, Player = player, Sella = sella,
                Post = zone.GetCell(PostX, PostY).Objects.SingleOrDefault(item => item.ID == "morrowfast-west-bridge-loading-point"),
                Courier = zone.GetReadOnlyEntities().SingleOrDefault(item => item.ID == WestBankProduceCourierPart.CourierId),
                Order = sella.GetPart<MerchantPickupPart>(),
                Kitchen = sella.GetPart<MerchantKitchenPart>()
            };
        }

        private World RoundTrip(World before)
        {
            var state = GameSessionState.Capture("5b-bench", "test", before.Manager, TurnManager.Active, before.Player);
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            state.Save(writer);
            stream.Position = 0;
            var reader = new SaveReader(stream, factory);
            var loaded = GameSessionState.Load(reader);
            Assert.IsNotNull(loaded.ZoneManager, "the save must bring the world back");
            Assert.AreEqual(before.Zone.ZoneID, loaded.ActiveZoneID);
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, loaded.TurnManager);
            var zone = loaded.ZoneManager.GetZone(loaded.ActiveZoneID);
            loaded.ZoneManager.SetActiveZone(zone);
            return Open(loaded.ZoneManager, loaded.Player);
        }

        private Entity Catch(World world, int units)
        {
            var perch = factory.CreateEntity(FishTrapPart.FishBlueprint);
            perch.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(world.Player.GetPart<InventoryPart>().AddObject(perch));
            return perch;
        }

        private InventoryAction[] Rows(World world, Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, world.Zone.GetEntityCell(target), world.Player)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();

        private bool Act(World world, Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command),
                world.Player, world.Zone).Success;

        [Test]
        public void TheBridgePorterResumesTheSelectedWalkWithTheSameParcelAfterContinue()
        {
            var world = Open();
            Catch(world, 5);
            Assert.True(world.Zone.MoveEntity(world.Player, PostX, PostY + 1));
            // Observe a real ordinary delivery in a separate copy, then offer that surveyed road on the original save.
            var ordinary = RoundTrip(world);
            Assert.True(Act(ordinary, ordinary.Post, Rows(ordinary, ordinary.Post, "MerchantHandoff|").Single().Command));
            for (int i = 0; i < 64 && ordinary.Order.Phase == MerchantPickupPhase.Collecting; i++) AIBoredEvent.Check(ordinary.Courier);
            Assert.That(ordinary.Order.Phase, Is.EqualTo(MerchantPickupPhase.Carrying));
            var route = new RecordedRoute { Name = "Kitchen lane" };
            var last = (-1, -1);
            for (int i = 0; i < 64 && ordinary.Order.Phase == MerchantPickupPhase.Carrying; i++)
            {
                var at = ordinary.Zone.GetEntityPosition(ordinary.Courier);
                if (at != last) route.Points.Add(new RecordedRoutePoint { ZoneId = ordinary.Zone.ZoneID, X = at.x, Y = at.y,
                    Kind = route.Points.Count == 0 ? RouteFootfallKind.Start : RouteFootfallKind.Walk, Required = route.Points.Count == 5 });
                last = at;
                AIBoredEvent.Check(ordinary.Courier);
            }
            Assert.That(ordinary.Order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(route.Points.Count, Is.GreaterThan(5));
            world = RoundTrip(world);
            if (!world.Player.HasPart<RecordedRoutesPart>()) world.Player.AddPart(new RecordedRoutesPart());
            var journal = world.Player.GetPart<RecordedRoutesPart>();
            journal.Saved.Add(route);
            var quotes = Rows(world, world.Post, "MerchantHandoff|");
            Assert.That(quotes.Length, Is.EqualTo(2), "Both the ordinary and the surveyed walk are available.");
            var savedOffer = quotes.Single(row => row.Display.Contains(route.Name));
            Assert.That(savedOffer.Hint, Does.Contain("loaded (saved route)"));
            Assert.That(quotes.Single(row => row != savedOffer).Hint, Does.Not.Contain("(saved route)"));
            var first = route.Points[0];
            Assert.True(world.Zone.MoveEntity(world.Player, first.X, first.Y));
            var heldRows = WorldInteractionSystem.GatherCellActions(world.Post, world.Zone.GetEntityCell(world.Post), world.Player);
            var held = heldRows.Single(row => row.IsDisabled && row.Display.Contains(route.Name));
            Assert.That(held.DisabledReason, Does.Contain("first square").And.Contain("Step aside"));
            Assert.That(heldRows.Count(row => row.Command.StartsWith("MerchantHandoff|")), Is.EqualTo(1));
            Assert.False(Act(world, world.Post, held.Command));
            Assert.False(Act(world, world.Post, savedOffer.Command));
            Assert.That(world.Order.Escrow, Is.Zero);
            Assert.That(world.Post.GetPart<InventoryPart>().Objects, Is.Empty);

            route.Truncated = true;
            Assert.False(WorldInteractionSystem.GatherCellActions(world.Post, world.Zone.GetEntityCell(world.Post), world.Player)
                .Any(row => row.Display.Contains(route.Name)));
            route.Truncated = false;
            var finish = route.Points.Last();
            finish.X += 8;
            Assert.False(WorldInteractionSystem.GatherCellActions(world.Post, world.Zone.GetEntityCell(world.Post), world.Player)
                .Any(row => row.Display.Contains(route.Name)));
            finish.X -= 8;
            Assert.True(world.Zone.MoveEntity(world.Player, PostX, PostY + 1));
            Assert.True(Act(world, world.Post, savedOffer.Command));
            string parcel = world.Order.Cargo.ID;
            int units = world.Order.Units, price = world.Order.Price, fare = world.Order.Fare;
            Assert.That(units, Is.LessThan(5));
            journal.Saved.Clear();
            for (int i = 0; i < 60 && (world.Order.Phase != MerchantPickupPhase.Carrying || world.Order.LoadedWalk.Next < 3); i++)
                AIBoredEvent.Check(world.Courier);
            Assert.That(world.Order.Phase, Is.EqualTo(MerchantPickupPhase.Carrying));
            int next = world.Order.LoadedWalk.Next;
            Assert.That(next, Is.GreaterThanOrEqualTo(3));
            world = RoundTrip(world);
            Assert.That(world.Order.LoadedWalk.Next, Is.EqualTo(next));
            Assert.That(world.Order.LoadedWalk.Route.Name, Is.EqualTo(route.Name));
            Assert.That(world.Order.Cargo.ID, Is.EqualTo(parcel));
            Assert.That(world.Order.Cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(world.Courier));
            int courierPurse = TradeSystem.GetDrams(world.Courier);
            for (int i = 0; i < 64 && world.Order.Phase != MerchantPickupPhase.Delivered; i++) AIBoredEvent.Check(world.Courier);
            Assert.That(world.Order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(world.Raw, Is.EqualTo(units));
            Assert.That(world.Order.Payout, Is.EqualTo(price));
            Assert.That(TradeSystem.GetDrams(world.Courier), Is.EqualTo(courierPurse + fare));
            var remainder = world.Player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == FishTrapPart.FishBlueprint);
            Assert.That(remainder.GetPart<StackerPart>().StackCount, Is.EqualTo(5 - units));
        }

        /// <summary>The whole public route in the restored world: book at the post, let the
        /// porter walk, collect from the cook. Every figure is the restored world's own.</summary>
        private (int quoted, int paid, int turns, string display) Deliver(World world)
        {
            Assert.IsTrue(world.Zone.MoveEntity(world.Player, PostX, PostY + 1), "reaching the restored post");
            var terms = Rows(world, world.Post, "MerchantHandoff|");
            Assert.AreEqual(1, terms.Length, "the restored post must offer exactly one booking; it offered: "
                + string.Join(" / ", WorldInteractionSystem.GatherCellActions(world.Post,
                    world.Zone.GetEntityCell(world.Post), world.Player).Select(row => $"[{row.Display}] {row.Hint}")));
            Assert.IsTrue(Act(world, world.Post, terms[0].Command), $"booking: {terms[0].Display}");
            int quoted = world.Order.Price, turns = 0;
            for (; turns < 200 && world.Order.Phase != MerchantPickupPhase.Delivered; turns++) AIBoredEvent.Check(world.Courier);
            Assert.AreEqual(MerchantPickupPhase.Delivered, world.Order.Phase, "the restored porter must finish the walk");
            var (sx, sy) = world.Zone.GetEntityPosition(world.Sella);
            Assert.IsTrue(world.Zone.MoveEntity(world.Player, sx, sy + 1) || world.Zone.MoveEntity(world.Player, sx + 1, sy));
            int before = TradeSystem.GetDrams(world.Player);
            Assert.IsTrue(Act(world, world.Sella, Rows(world, world.Sella, "MerchantPickupPay|").Single().Command), "collecting");
            return (quoted, TradeSystem.GetDrams(world.Player) - before, turns, terms[0].Display);
        }

        /// <summary>
        /// Everything the booking depends on, read off the restored world: the cook, her
        /// purse and shelf, the kitchen, the loading point, the porter and the order.
        /// </summary>
        [Test]
        public void ExistingBridgeBookingsKeepTheirGoodsAndPriceWhenTheMenuExpands()
        {
            var before = Open();
            Catch(before, 2);
            Assert.IsTrue(before.Zone.MoveEntity(before.Player, PostX, PostY + 1));
            var booking = Rows(before, before.Post, "MerchantHandoff|").Single();
            Assert.IsTrue(Act(before, before.Post, booking.Command));
            int quoted = before.Order.Price, revision = before.Order.Revision;
            string cargoId = before.Order.Cargo.ID;
            before.Kitchen.OtherRecipes = null;
            before.Kitchen.MenuIngredients = null;
            before.Order.MaterialBlueprintsRaw = null;
            before.Order.MaterialName = "lake perch";

            var after = RoundTrip(before);
            Assert.AreEqual(quoted, after.Order.Price);
            Assert.AreEqual(cargoId, after.Order.Cargo.ID);
            Assert.AreEqual(revision, after.Order.Revision);
            Assert.That(after.Order.MaterialBlueprintsRaw, Does.Contain("CutlassPerch"));
            Assert.That(after.Kitchen.OtherRecipes.Single().Product, Is.EqualTo("RoastedCutlassPerch"));
            Assert.AreSame(after.Post, after.Order.LoadingPost);
            Assert.AreSame(after.Courier, after.Order.Worker);
        }

        [Test]
        public void Receipts_TheRestoredWorldStillHasEveryPartOfTheTrade()
        {
            var before = Open();
            Catch(before, 3);
            int purseBefore = TradeSystem.GetDrams(before.Sella);
            int playerBefore = TradeSystem.GetDrams(before.Player);
            string readerBefore = before.Kitchen.DescribeState(new DescribeContext
            { Viewer = before.Player, Zone = before.Zone, Cell = before.Zone.GetEntityCell(before.Sella) });
            int patronsBefore = before.Zone.GetAllEntities().Count(item => item?.GetPart<SettlementMealPatronPart>() != null);

            var after = RoundTrip(before);
            string readerAfter = after.Kitchen.DescribeState(new DescribeContext
            { Viewer = after.Player, Zone = after.Zone, Cell = after.Zone.GetEntityCell(after.Sella) });
            int patronsAfter = after.Zone.GetAllEntities().Count(item => item?.GetPart<SettlementMealPatronPart>() != null);

            TestContext.WriteLine("Morrowfast seed 64, saved and loaded through GameSessionState.");
            TestContext.WriteLine("");
            TestContext.WriteLine($"{"",-26} {"before",10} {"restored",10}");
            void Line(string label, object a, object b) => TestContext.WriteLine($"{label,-26} {a,10} {b,10}");
            Line("cook's purse", purseBefore, TradeSystem.GetDrams(after.Sella));
            Line("player's purse", playerBefore, TradeSystem.GetDrams(after.Player));
            Line("raw perch on her shelf", before.Raw, after.Raw);
            Line("kitchen out of stock", before.Kitchen.IsOutOfStock(), after.Kitchen.IsOutOfStock());
            Line("meals served", before.Kitchen.Served, after.Kitchen.Served);
            Line("order phase", before.Order.Phase, after.Order.Phase);
            Line("order revision", before.Order.Revision, after.Order.Revision);
            Line("loading point", before.Post != null, after.Post != null);
            Line("porter", before.Courier != null, after.Courier != null);
            Line("patrons at the counter", patronsBefore, patronsAfter);
            TestContext.WriteLine("");
            TestContext.WriteLine($"reader before:   {readerBefore}");
            TestContext.WriteLine($"reader restored: {readerAfter}");

            Assert.AreEqual(purseBefore, TradeSystem.GetDrams(after.Sella));
            Assert.AreEqual(playerBefore, TradeSystem.GetDrams(after.Player));
            Assert.AreEqual(before.Raw, after.Raw);
            Assert.AreEqual(before.Kitchen.IsOutOfStock(), after.Kitchen.IsOutOfStock());
            Assert.AreEqual(before.Order.Phase, after.Order.Phase);
            Assert.IsNotNull(after.Post, "the public loading point has to come back");
            Assert.IsNotNull(after.Courier, "and so does the porter");
            Assert.AreEqual(patronsBefore, patronsAfter, "and the neighbours who eat there");
            Assert.AreEqual(readerBefore, readerAfter, "and the counter says the same thing");
        }

        /// <summary>
        /// The booking itself, made and paid in the restored world with the restored
        /// player's own drams. No allowance is granted anywhere.
        /// </summary>
        [Test]
        public void Receipts_ABookingMadeAndPaidEntirelyInTheRestoredWorld()
        {
            var before = Open();
            Catch(before, 3);
            var world = RoundTrip(before);

            Assert.IsTrue(world.Kitchen.IsOutOfStock(), "the restored kitchen is still short");
            int carried = world.Player.GetPart<InventoryPart>().Objects
                .Where(item => item?.BlueprintName == FishTrapPart.FishBlueprint)
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.AreEqual(3, carried, "the catch came back in the restored pack");

            var receipt = Deliver(world);
            int quoted = receipt.quoted, paid = receipt.paid, turns = receipt.turns;
            TestContext.WriteLine($"restored booking row: \"{receipt.display}\"");
            TestContext.WriteLine($"quoted {quoted}, paid {paid} after {turns} porter turns;"
                + $" the cook's purse is {TradeSystem.GetDrams(world.Sella)} (200 before the booking)"
                + $" and her shelf holds {world.Raw} raw perch");
            Assert.AreEqual(quoted, paid, "the restored quote is the restored payment");
            Assert.AreEqual(15, quoted, "three perch at a short kitchen are still worth 15");
            Assert.AreEqual(3, world.Raw, "the exact catch reached the restored shelf");
            Assert.Less(TradeSystem.GetDrams(world.Sella), 200,
                "the price and the fare came out of her own restored purse, at booking time");
        }

        /// <summary>
        /// And the neighbours still eat it: a delivery booked in the restored world, then
        /// ordinary restored turns, and the shortage reopens on the other side.
        /// </summary>
        [Test]
        public void TheRestoredNeighboursStillEatWhatWasDelivered()
        {
            var before = Open();
            Catch(before, 2);
            var world = RoundTrip(before);
            var receipt = Deliver(world);
            TestContext.WriteLine($"restored booking \"{receipt.display}\": quoted {receipt.quoted}, paid {receipt.paid}");
            Assert.AreEqual(2, world.Raw, "the delivery reached the restored shelf");

            var patrons = world.Zone.GetAllEntities()
                .Select(item => item?.GetPart<SettlementMealPatronPart>()).Where(part => part != null).ToArray();
            Assert.IsNotEmpty(patrons, "the patrons came back");
            var stove = world.Kitchen.Stove;
            TestContext.WriteLine($"restored stove {stove?.GetDisplayName()} at {world.Zone.GetEntityCell(stove)},"
                + $" cook at {world.Zone.GetEntityCell(world.Sella)}, work cell {world.Kitchen.WorkX},{world.Kitchen.WorkY}");
            foreach (var patron in patrons)
                TestContext.WriteLine($"  patron {patron.ParentEntity.GetDisplayName(),-22}"
                    + $" counter={(ReferenceEquals(patron.Counter, world.Sella) ? "the restored cook" : "wrong")}"
                    + $" blocked={patron.Blocked(world.Zone) ?? "nothing"}");

            int served = world.Kitchen.Served, turns = 0;
            for (; turns < 1200 && !world.Kitchen.IsOutOfStock(); turns++)
            {
                world.Sella.FireEventAndRelease(GameEvent.New("TakeTurn"));
                world.Courier.FireEventAndRelease(GameEvent.New("TakeTurn"));
                foreach (var patron in patrons) patron.ParentEntity.FireEventAndRelease(GameEvent.New("TakeTurn"));
                TurnManager.Active.AdvanceClock(1);
            }
            TestContext.WriteLine($"after {turns} ordinary restored town turns: {world.Kitchen.Served - served} meals eaten,"
                + $" {world.Raw} raw left, out of stock = {world.Kitchen.IsOutOfStock()}");
            Assert.Greater(world.Kitchen.Served, served, "the restored neighbours have to eat");
            Assert.IsTrue(world.Kitchen.IsOutOfStock(), "and eating through it reopens the shortage");
            Assert.AreEqual(world.Kitchen.Served - served, patrons.Sum(patron => patron.Meals),
                "every meal the restored counter served went to a restored resident");
        }
    }
}

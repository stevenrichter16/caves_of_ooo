using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

internal static class MarketReplay
{
    static int Units(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
    static string Cargo(Entity player) => string.Join(", ", player.GetPart<InventoryPart>().Objects
        .Where(e => e.GetPart<LiquidVesselPart>() != null || e.BlueprintName == "CinderhookAxeHeadComponent")
        .Select(e => e.GetPart<LiquidVesselPart>() is LiquidVesselPart v
            ? $"{e.ID} {v.LiquidId} x{v.Volume}" : $"{e.ID} {e.BlueprintName}"));

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, a) => a.Name.StartsWith("CavesOfOoo,") ? typeof(Entity).Assembly : null;
        string content = Path.Combine(Environment.GetEnvironmentVariable("COO_REPO"), "Assets/Resources/Content");
        var factory = new EntityFactory();
        factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
        LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(content, "Data/Loot/LootTables.json")));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory = factory;
        ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(content, "Data/MaterialProcesses.json")));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(content, "Data/LiquidDefinitions"), "*.json")
            .OrderBy(name => name).Select(File.ReadAllText));

        using var save = File.OpenRead(args[0]);
        using var gzip = new GZipStream(save, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        gzip.CopyTo(buffer);
        buffer.Position = 0;
        var session = GameSessionState.Load(new SaveReader(buffer, factory));
        TurnManager.World = session.World;
        NarrativeStatePart.Current = session.World.GetPart<NarrativeStatePart>();
        var manager = session.ZoneManager;
        var zone = manager.CachedZones[session.ActiveZoneID];
        var player = session.Player;
        manager.SetActiveZone(zone);
        SettlementRuntime.ActiveZone = zone;
        Console.WriteLine($"Game {session.GameID}, tick {session.TurnManager.TickCount}, {zone.ZoneID} {zone.GetEntityPosition(player)}, " +
            $"HP {player.GetStatValue("Hitpoints")}, cash {TradeSystem.GetDrams(player)}, cargo {Cargo(player)}");

        string destination = args[1];
        if (zone.ZoneID != destination)
        {
            Console.WriteLine($"Controlled town arrival at (40,12); destination cached={manager.CachedZones.ContainsKey(destination)}.");
            var town = manager.GetZone(destination);
            if (!zone.TryTransferEntityTo(player, town, 40, 12)) throw new InvalidOperationException("Town arrival blocked.");
            zone = town;
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
        }

        int Walk(int x, int y, int reach) => WalkTo(player, zone, session.TurnManager, x, y, reach);
        int steps = 0;
        bool provisions = args.Length > 2;
        if (provisions)
        {
            var chest = zone.GetCell(29,4).Objects.Single(e => e.BlueprintName == "Chest" && e.GetPart<ContainerPart>() is {IsLocked:false});
            var dose = chest.GetPart<ContainerPart>().Contents.First(e => e.BlueprintName == "HealingTonic");
            steps += Walk(29, 4, 1);
            if (!InventorySystem.TakeFromContainer(player, chest, dose)) throw new InvalidOperationException("Provision take failed.");
            Console.WriteLine($"Original tonic {dose.ID} taken from {chest.ID}.");
            if (args[2] == "direct")
            {
                steps += Walk(58, 6, 0);
                Console.WriteLine($"Chest to workshop itinerary: {steps} floor steps.");
                return;
            }
        }

        var merchants = zone.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()).ToArray();
        var offers = merchants.Where(e => e.HasPart<ConversationPart>()).SelectMany(seller =>
            TradeSystem.GetTraderStock(seller).Where(item => item.BlueprintName == "FireClay").Select(item =>
            {
                var quote = new BarterDeal(player, seller);
                bool marked = quote.SetTake(item, 1);
                return new {seller, item, price = quote.TakeValue, available = marked && quote.Refusal() == null};
            })).ToArray();
        var ground = zone.GetReadOnlyEntities();
        int spareVessels = merchants.SelectMany(TradeSystem.GetTraderStock)
            .Concat(ground.SelectMany(e => e.GetPart<ContainerPart>()?.Contents.AsEnumerable() ?? Enumerable.Empty<Entity>()))
            .Concat(ground).Where(e => e.GetPart<LiquidVesselPart>() is {Volume:0}).Distinct().Count();
        Console.WriteLine($"{destination}: {merchants.Length} traders; empty liquid vessels on shelves, ground and in containers: {spareVessels}.");
        var chosen = offers.Where(o => o.available && o.price <= 17).OrderBy(o => o.price)
            .ThenBy(o => SpatialQuery.Distance(zone, player, o.seller)).First();
        var counter = zone.GetEntityCell(chosen.seller);
        steps += Walk(counter.X, counter.Y, 1);
        var stance = zone.GetEntityCell(player);
        FieldOfView.Compute(zone, stance.X, stance.Y, 16);
        var deal = new BarterDeal(player, chosen.seller);
        if (!deal.SetTake(chosen.item, 1) || deal.Refusal() != null || deal.DramsFromPlayer != chosen.price ||
            deal.Gives.Count != 0 || SpatialQuery.Distance(zone, player, chosen.seller) > 1)
            throw new InvalidOperationException("The one-unit cash offer is no longer valid.");
        int Count(IEnumerable<Entity> items) => items.Where(e => e.BlueprintName == "FireClay").Sum(Units);
        int shelf = Count(TradeSystem.GetTraderStock(chosen.seller)), pack = Count(player.GetPart<InventoryPart>().Objects);
        int cash = TradeSystem.GetDrams(player), till = TradeSystem.GetDrams(chosen.seller), tick = session.TurnManager.TickCount;
        string cargo = Cargo(player);
        if (!Barter.TryDeal(deal, out var reason)) throw new InvalidOperationException(reason);
        int newShelf = Count(TradeSystem.GetTraderStock(chosen.seller)), newPack = Count(player.GetPart<InventoryPart>().Objects);
        int newCash = TradeSystem.GetDrams(player), newTill = TradeSystem.GetDrams(chosen.seller);
        Console.WriteLine($"Seller #{chosen.seller.ID} ({counter.X},{counter.Y}), clay #{chosen.item.ID}, price {chosen.price}; " +
            $"cash {cash}->{newCash}, till {till}->{newTill}, shelf {shelf}->{newShelf}, pack {pack}->{newPack}; " +
            $"trade tick {tick}->{session.TurnManager.TickCount}; cargo {Cargo(player)}.");
        if (cash - newCash != chosen.price || newTill - till != chosen.price || shelf - newShelf != 1 || newPack - pack != 1 ||
            cargo != Cargo(player)) throw new InvalidOperationException("Stock, purse, or original cargo did not match.");
        if (provisions)
        {
            steps += Walk(58, 6, 0);
            Console.WriteLine($"Chest and market to workshop itinerary: {steps} floor steps.");
        }
    }

    static int WalkTo(Entity player, Zone zone, TurnManager turns, int x, int y, int reach)
    {
        var start = zone.GetEntityCell(player);
        var queue = new Queue<Cell>();
        var previous = new Dictionary<Cell,Cell> { [start] = null };
        queue.Enqueue(start);
        Cell end = null;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            if (Math.Max(Math.Abs(cell.X-x), Math.Abs(cell.Y-y)) <= reach) { end = cell; break; }
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var next = zone.GetCell(cell.X+dx, cell.Y+dy);
                if (next == null || previous.ContainsKey(next) || next.IsWall() || next.BlocksMovement(player) ||
                    next.Objects.Any(e => e.HasPart<LiquidPoolPart>() || (e != player && e.HasTag("Creature")))) continue;
                previous[next] = cell;
                queue.Enqueue(next);
            }
        }
        if (end == null) throw new InvalidOperationException("No legal approach.");
        var route = new Stack<Cell>();
        for (var n = end; n != start; n = previous[n]) route.Push(n);
        foreach (var tile in route)
        {
            var current = zone.GetEntityCell(player);
            if (!MovementSystem.TryMoveDetailed(player, zone, tile.X-current.X, tile.Y-current.Y).Moved)
                throw new InvalidOperationException("Paid walk was blocked.");
            turns.EndTurn(player, zone);
        }
        Console.WriteLine($"Walk ({start.X},{start.Y}) to ({end.X},{end.Y}): {route.Count} floor steps.");
        return route.Count;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;

internal static class PeatReplay
{
    private static Entity player;
    private static Zone zone;
    private static OverworldZoneManager manager;
    private static TurnManager turns;
    private static int localSteps, mapSteps;
    private static InventoryPart Pack => player.GetPart<InventoryPart>();
    private static Entity StillCase, Locker;
    private static bool noticedCase;

    public static void Main(string[] args)
    {
        string content = Path.Combine(Environment.GetEnvironmentVariable("COO_REPO"), "Assets/Resources/Content");
        string Read(string relative) => File.ReadAllText(Path.Combine(content, relative));
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
            e.Name.StartsWith("CavesOfOoo,", StringComparison.Ordinal) ? typeof(Entity).Assembly : null;
        var factory = new EntityFactory();
        factory.LoadBlueprints(Read("Blueprints/Objects.json"));
        LootTableRegistry.Initialize(Read("Data/Loot/LootTables.json"));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory =
            ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = AlchemyStillPart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(Read("Data/MaterialProcesses.json"));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(content, "Data/LiquidDefinitions"), "*.json")
            .OrderBy(path => path).Select(File.ReadAllText));
        PackableFixtureRegistry.InitializeFromJson(Read("Data/PackableFixtures.json"));
        InstallationRegistry.InitializeFromJson(Read("Data/Installations.json"));
        using var compressed = File.OpenRead(args[0]);
        using var decoded = new GZipStream(compressed, CompressionMode.Decompress);
        using var memory = new MemoryStream();
        decoded.CopyTo(memory);
        memory.Position = 0;
        var state = GameSessionState.Load(new SaveReader(memory, factory));
        TurnManager.World = state.World;
        NarrativeStatePart.Current = state.World.GetPart<NarrativeStatePart>();
        manager = state.ZoneManager;
        Activate(manager.CachedZones[state.ActiveZoneID]);
        player = state.Player;
        turns = state.TurnManager;
        Require(turns.TickCount == 2570 && player.GetStatValue("Hitpoints") == 33, "earned start");
        Console.WriteLine("game=" + state.GameID + " tick=" + turns.TickCount + " variant=" + args[1]);
        Route(args[1]);
    }

    private static void Activate(Zone next)
    {
        zone = next;
        manager.SetActiveZone(zone);
        SettlementRuntime.ActiveZone = zone;
    }

    private static void Require(bool result, string label)
    {
        if (!result) throw new InvalidOperationException(label);
        Console.WriteLine(label);
    }

    private static Entity Original(string blueprint) =>
        zone.GetReadOnlyEntities().Single(e => e.BlueprintName == blueprint);

    private static Entity Carried(string blueprint) =>
        Pack.Objects.First(e => e.BlueprintName == blueprint);

    private static int Units(string blueprint) => Pack.Objects.Where(e => e.BlueprintName == blueprint)
        .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

    private static void Record(string stage)
    {
        var liquids = Pack.Objects.Where(e => e.BlueprintName == "LiquidFlask").Select(e =>
        {
            var v = e.GetPart<LiquidVesselPart>();
            return e.ID + "=" + v.LiquidId + ":" + v.Volume;
        });
        Console.WriteLine($"{stage} {zone.ZoneID} {zone.GetEntityPosition(player)}; local={localSteps}, atlas={mapSteps}, " +
            $"weight={Pack.GetCarriedWeight()}/{Pack.MaxWeight}, drams={TradeSystem.GetDrams(player)}, " +
            $"boards={Units("SalvagedTimber")}, rough={Units("FieldHaftComponent")}, " +
            $"oak={Units("OakHaftComponent")}, still={Units("CampStill")}; " + string.Join(", ", liquids));
    }

    private static void See()
    {
        var cell = zone.GetEntityCell(player);
        FieldOfView.Compute(zone, cell.X, cell.Y, 999);
        if (!noticedCase && StillCase != null && zone.GetEntityCell(StillCase)?.IsVisible == true)
        {
            noticedCase = true;
            Console.WriteLine($"first case in sight at ({cell.X},{cell.Y}) after {localSteps} local steps");
        }
    }

    private static Stack<Cell> PathTo(int x, int y, int reach)
    {
        var origin = zone.GetEntityCell(player);
        var frontier = new Queue<Cell>();
        var previous = new Dictionary<Cell, Cell> { [origin] = null };
        frontier.Enqueue(origin);
        while (frontier.Count > 0)
        {
            var at = frontier.Dequeue();
            if (Math.Max(Math.Abs(at.X - x), Math.Abs(at.Y - y)) <= reach)
            {
                var path = new Stack<Cell>();
                for (; at != origin; at = previous[at]) path.Push(at);
                return path;
            }
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var next = zone.GetCell(at.X + dx, at.Y + dy);
                if (next == null || previous.ContainsKey(next) || next.IsWall() || next.BlocksMovement(player)
                    || next.Objects.Any(e => e.HasPart<LiquidPoolPart>() || e != player && e.HasTag("Creature"))) continue;
                previous.Add(next, at);
                frontier.Enqueue(next);
            }
        }
        return null;
    }

    private static int StepsTo(Entity entity)
    {
        var c = zone.GetEntityCell(entity);
        return PathTo(c.X, c.Y, 1)?.Count ?? int.MaxValue;
    }

    private static void Walk(int x, int y, int reach)
    {
        var path = PathTo(x, y, reach) ?? throw new InvalidOperationException($"No dry approach to ({x},{y})");
        int count = path.Count;
        foreach (var next in path)
        {
            var at = zone.GetEntityCell(player);
            var movement = MovementSystem.TryMoveDetailed(player, zone, next.X - at.X, next.Y - at.Y);
            if (!movement.Moved) throw new InvalidOperationException("Walk interrupted");
            localSteps++;
            turns.EndTurn(player, zone);
            See();
        }
        Console.WriteLine($"walk {zone.ZoneID} to {zone.GetEntityPosition(player)} in {count} moves");
    }

    private static void Near(Entity target)
    {
        var cell = zone.GetEntityCell(target);
        Walk(cell.X, cell.Y, 1);
        See();
    }

    private static void Travel(int wx, int wy)
    {
        void Vertical(bool descending)
        {
            var result = WorldMapTraversal.TryWorldMapVertical(player, zone, descending, manager);
            if (!result.Success) throw new InvalidOperationException("Vertical transition refused");
            Activate(result.NewZone);
            See();
        }
        Vertical(false);
        var destination = WorldMap.WorldCellToZoneCell(wx, wy);
        while (zone.GetEntityPosition(player) != destination)
        {
            var pos = zone.GetEntityPosition(player);
            var r = MovementSystem.TryMoveDetailed(player, zone, Math.Sign(destination.Item1 - pos.x),
                Math.Sign(destination.Item2 - pos.y));
            if (!r.Moved) throw new InvalidOperationException("Atlas movement interrupted");
            turns.EndTurn(player, zone);
            mapSteps++;
        }
        Vertical(true);
    }

    private static List<InventoryAction> Menu(Entity owner)
    {
        var cell = zone.GetEntityCell(owner);
        return cell == null ? InventorySystem.GetActions(player, owner) :
            WorldInteractionSystem.GatherCellActions(owner, cell, player).ToList();
    }

    private static void Act(Entity owner, Func<InventoryAction, bool> test)
    {
        var action = Menu(owner).First(row => !row.IsDisabled && test(row));
        Require(InventorySystem.PerformAction(player, action.Via ?? owner, action.Command, zone),
            $"{owner.BlueprintName}#{owner.ID} {action.Display} [{action.Command}]");
    }

    private static Entity Take(Entity box, string blueprint)
    {
        var original = box.GetPart<ContainerPart>().Contents.Single(e => e.BlueprintName == blueprint);
        Require(InventorySystem.TakeFromContainer(player, box, original), $"take {blueprint}#{original.ID} from #{box.ID}");
        return original;
    }

    private static void Route(string branch)
    {
        bool direct = branch == "direct", publicStill = branch == "public", useOak = branch == "oak";
        if (!(direct || publicStill || useOak || branch == "follow")) throw new ArgumentException("Unknown branch");
        Record("Start");
        Travel(13, 7);
        var weir = zone.GetReadOnlyEntities().Single(e => e.GetPart<PlaceSiteObjectPart>()?.SiteId == "Weir");
        Near(weir);
        Console.WriteLine(Menu(weir).Single(a => a.Display.Contains("mend the fishing weir for good")).DisabledReason);
        Travel(10, 10);
        var publicBarrel = zone.GetReadOnlyEntities().Single(e => e.ID == "10173");
        Near(publicBarrel);
        Require(Take(publicBarrel, "Hatchet").ID == "10179", "original sound hatchet");
        Travel(17, 7);
        var frame = Original("SoddenWorksSalvage");
        Locker = Original("SoddenWorksLocker");
        StillCase = Original("PeatWorksStillCase");
        Record("Works landing");
        Near(frame);
        Act(frame, a => a.Command == "Harvest");
        var caseCell = zone.GetEntityCell(StillCase);
        Require(!caseCell.IsVisible && !caseCell.Explored && !zone.GetEntityCell(Locker).IsVisible, "case unseen at frame");
        Require(Units("SalvagedTimber") == 4, "four lengths in pack");
        Record("Frame");
        if (!publicStill && !direct)
        {
            Near(Locker);
            if (useOak) Take(Locker, "OakHaftComponent");
            Take(Locker, "KnotflaxCord");
            Near(StillCase);
            Act(StillCase, a => a.Command == "RepairObject");
            Take(StillCase, "CampStill");
            Record("After case");
        }
        if (!direct)
        {
            var pool = zone.GetReadOnlyEntities().Where(e => e.GetPart<LiquidPoolPart>()?.LiquidId == "bog-mire"
                    && e.GetPart<LiquidPoolPart>().Volume >= 12).OrderBy(StepsTo).First();
            Near(pool);
            var flask = Pack.Objects.Single(e => e.ID == "9873");
            Act(flask, a => a.Command.StartsWith("FillLiquidVessel|" + pool.ID + "|bog-mire"));
            Record("After draw");
        }
        Travel(13, 7);
        Near(weir);
        for (int i = 0; i < (useOak ? 1 : 2); i++)
            Act(Carried("SalvagedTimber"), a => a.Command == "PrepareRecipe|shape_haft");
        Act(weir, a => a.Command == "PlaceSiteRepair|Lasting");
        Require(Units("SalvagedTimber") == (useOak ? 1 : 0), "repair consumed its bill");
        Record("After lasting Tine repair");
        if (!direct) MakeOil(publicStill);
    }

    private static void MakeOil(bool publicStill)
    {
        Entity still;
        Entity campfire = null;
        var torch = Carried("Torch");
        if (publicStill)
        {
            Travel(10, 10);
            still = zone.GetReadOnlyEntities().Where(e => e.HasPart<LiquidSettlingPart>()).OrderBy(StepsTo).First();
            Near(still);
            if (!Menu(still).Any(a => !a.IsDisabled && a.Command.StartsWith("SettleLiquid|oil|")))
                Require(InventorySystem.Drop(player, torch, zone), "put lit torch beside public still");
        }
        else
        {
            Travel(16, 8);
            still = Carried("CampStill");
            campfire = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Campfire")
                .OrderBy(e => SpatialQuery.Distance(zone, player, e)).First();
            Console.WriteLine($"wilderness hearth #{campfire.ID} at {zone.GetEntityPosition(campfire)}, fuel {campfire.GetPart<FuelPart>().FuelMass}");
            var fireCell = zone.GetEntityCell(campfire);
            var kit = PackableFixtureRegistry.Get(still.GetPart<PackableFixturePart>().Kind).Spec;
            var placement = new PlacementCheck.PlacementBatch(manager, zone);
            var actor = zone.GetEntityCell(player);
            var where = (from dx in Enumerable.Range(-2, 5) from dy in Enumerable.Range(-2, 5)
                         let x = fireCell.X + dx let y = fireCell.Y + dy
                         where zone.InBounds(x, y) && placement.Evaluate(x, y, kit, still).Ok
                         orderby Math.Max(Math.Abs(x - actor.X), Math.Abs(y - actor.Y)) select (x, y)).First();
            Walk(where.x, where.y, 1);
            Act(still, a => a.Name == "SetDownFixture" && a.ActsOnCell(where.x, where.y));
        }
        Act(still, a => a.Command.StartsWith("SettleLiquid|oil|"));
        if (zone.GetEntityCell(torch) == null) Require(InventorySystem.Drop(player, torch, zone), "drop lit torch");
        Act(torch, a => a.Command == "ExtinguishTorch");
        Require(InventorySystem.Pickup(player, torch, zone), "pick up extinguished torch");
        var oil = Pack.Objects.Single(e => e.ID == "9873");
        Act(oil, a => a.Command.StartsWith("RefuelVesselTorch|"));
        Require(oil.GetPart<LiquidVesselPart>().Volume == 2 && torch.GetPart<FuelPart>().FuelMass == 50, "two oil and full torch");
        if (!publicStill)
        {
            Console.WriteLine("remaining hearth fuel " + campfire.GetPart<FuelPart>().FuelMass);
            Act(still, a => a.Name == "TakeUpFixture");
        }
        Record("Oil outcome");
    }
}

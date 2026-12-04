using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Concerns;
using CavesOfOoo.Storylets;

partial class Survey
{
    static EntityFactory factory;
    static string root = (Environment.GetEnvironmentVariable("COO_REPO") ?? throw new InvalidOperationException("Set COO_REPO to the checkout")) + "/";
    static int U(Entity e) => e.GetPart<StackerPart>()?.StackCount ?? 1;
    static string Goods(IEnumerable<Entity> es) => string.Join(",", es.Select(e => e.BlueprintName + "#" + e.ID + "x" + U(e)));
    static GameSessionState Load(string file)
    {
        using var f = File.OpenRead(file);
        using var z = new GZipStream(f, CompressionMode.Decompress);
        using var buf = new MemoryStream();
        z.CopyTo(buf);
        buf.Position = 0;
        var s = GameSessionState.Load(new SaveReader(buf, factory));
        TurnManager.World = s.World;
        NarrativeStatePart.Current = s.World?.GetPart<NarrativeStatePart>();
        s.ZoneManager.SetActiveZone(s.ZoneManager.CachedZones[s.ActiveZoneID]);
        SettlementRuntime.ActiveZone = s.ZoneManager.ActiveZone;
        return s;
    }

    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, a) => a.Name.StartsWith("CavesOfOoo,") ? typeof(Entity).Assembly : null;
        factory = new EntityFactory();
        factory.LoadBlueprints(File.ReadAllText(root + "Assets/Resources/Content/Blueprints/Objects.json"));
        LootTableRegistry.Initialize(File.ReadAllText(root + "Assets/Resources/Content/Data/Loot/LootTables.json"));
        SeedPart.Factory = CropSystem.Factory = HarvestablePart.Factory = LoadoutPart.Factory = ContainerPlacementService.Factory = LootDropSystem.Factory = TraderPart.Factory = factory;
        MaterialReactionResolver.Factory = ForgePart.Factory = factory;
        MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/MaterialProcesses.json"));
        LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(root + "Assets/Resources/Content/Data/LiquidDefinitions", "*.json").OrderBy(x => x).Select(File.ReadAllText));
        PackableFixtureRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/PackableFixtures.json"));
        InstallationRegistry.InitializeFromJson(File.ReadAllText(root + "Assets/Resources/Content/Data/Installations.json"));
        AlchemyStillPart.Factory = factory;
        var s = Load(args[0]);
        tm = s.TurnManager;
        p = s.Player;
        m = s.ZoneManager;
        z = m.ActiveZone;
        var inv = p.GetPart<InventoryPart>();
        Console.WriteLine($"start {s.GameID} t{s.TurnManager.TickCount} {z.ZoneID} {loc(p)} hp={p.GetStatValue("Hitpoints")} zoneActors={z.GetReadOnlyEntities().Count} cash={TradeSystem.GetDrams(p)}");
        StoryletPart.Current = s.World.GetPart<StoryletPart>();
        StoryletPart.LocalPlayer = p;
        NarrativeStatePart.Current.RegisterReactor(StoryletPart.Current);
        Run(args[1]);
    }

    static TurnManager tm;
    static Entity p;
    static Zone z;
    static OverworldZoneManager m;
    static int moves;
    static string loc(Entity e) => z.GetEntityPosition(e).ToString();
    static int Walk(int x, int y, int reach, bool estimateOnly = false)
    {
        var from = z.GetEntityCell(p);
        var visits = new Queue<Cell>();
        var parent = new Dictionary<Cell, Cell>();
        visits.Enqueue(from);
        parent[from] = null;
        Cell goal = null;
        while (visits.Count > 0)
        {
            var a = visits.Dequeue();
            if (Math.Max(Math.Abs(x - a.X), Math.Abs(y - a.Y)) <= reach)
            {
                goal = a;
                break;
            }

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var b = z.GetCell(a.X + dx, a.Y + dy);
                    if (b == null || parent.ContainsKey(b) || b.IsWall() || b.BlocksMovement(p) || b.Objects.Any(e => e.HasTag("Creature") && e != p))
                        continue;
                    parent[b] = a;
                    visits.Enqueue(b);
                }
        }

        if (goal == null)
        {
            if (estimateOnly)
                return int.MaxValue;
            throw new Exception("no route to " + x + "," + y);
        }

        var path = new Stack<Cell>();
        for (var b = goal; b != from; b = parent[b])
            path.Push(b);
        int n = path.Count;
        if (estimateOnly)
            return n;
        foreach (var b in path)
        {
            var a = z.GetEntityCell(p);
            var r = MovementSystem.TryMoveDetailed(p, z, b.X - a.X, b.Y - a.Y);
            if (!r.Moved)
                throw new Exception("blocked " + a.X + "," + a.Y + " -> " + b.X + "," + b.Y);
            moves++;
            tm.EndTurn(p, z);
            V();
        }

        Console.WriteLine("walk " + z.ZoneID + " " + from.X + "," + from.Y + " -> " + loc(p) + " steps=" + n);
        return n;
    }
}

partial class Survey
{
    static int atlas, actions;
    static void Check(bool success, string name)
    {
        Console.WriteLine((success ? "OK " : "FAIL ") + name);
        if (!success)
            throw new Exception(name);
    }

    static void V()
    {
        var at = z.GetEntityCell(p);
        FieldOfView.Compute(z, at.X, at.Y, 999);
    }

    static void Near(Entity e)
    {
        var c = z.GetEntityCell(e);
        Walk(c.X, c.Y, 1);
        V();
    }

    static void Travel(int wx, int wy)
    {
        void Vertical(bool down)
        {
            var result = WorldMapTraversal.TryWorldMapVertical(p, z, down, m);
            Check(result.Success, (down ? "descend " : "ascend ") + z.ZoneID);
            z = result.NewZone;
            m.SetActiveZone(z);
            SettlementRuntime.ActiveZone = z;
            V();
        }

        Vertical(false);
        var target = WorldMap.WorldCellToZoneCell(wx, wy);
        while (z.GetEntityPosition(p) != target)
        {
            var at = z.GetEntityPosition(p);
            var movement = MovementSystem.TryMoveDetailed(p, z, Math.Sign(target.Item1 - at.x), Math.Sign(target.Item2 - at.y));
            Check(movement.Moved, "atlas " + at + " -> " + z.GetEntityPosition(p));
            tm.EndTurn(p, z);
            atlas++;
        }

        Vertical(true);
        Console.WriteLine("arrived " + z.ZoneID + " " + loc(p));
    }

    static List<InventoryAction> Rows(Entity e)
    {
        return z.GetEntityCell(e) != null ? WorldInteractionSystem.GatherCellActions(e, z.GetEntityCell(e), p).ToList() : InventorySystem.GetActions(p, e).ToList();
    }

    static void Do(Entity owner, Func<InventoryAction, bool> match, string reason)
    {
        var rows = Rows(owner);
        var a = rows.FirstOrDefault(r => !r.IsDisabled && match(r));
        if (a == null)
            throw new Exception(reason + " no offered row: " + string.Join(";", rows.Select(x => x.Name + "=" + x.Command + "/" + x.DisabledReason)));
        Check(InventorySystem.PerformAction(p, a.Via ?? owner, a.Command, z), reason + " " + a.Display + " " + a.Command);
        actions++;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using CavesOfOoo.Core;
using NUnit.Framework;
using Pos = (int x, int y);

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    record Stop(string Place, string Role, string Goods);
    record Line(Stop A, Stop B, Pos[] Via);
    static readonly Line[] Lines =
    {
        new(new("Cinderhold","Weaponsmith","IronSpikeComponent"),new("Gantry","Merchant","FireClay"),new Pos[]{(6,7),(7,7)}),
        new(new("Sill","Provisioner","LampOil"),new("Quillhold","Scribe","InkVial"),new Pos[]{(11,10),(12,10),(13,10),(14,10)}),
        new(new("Sill","Provisioner","DriedMeat"),new("Tally","Merchant","WardOil"),new Pos[]{(10,11),(10,12),(10,13)}),
        new(new("Tally","Merchant","SilverSand"),new("Wellmeet","Merchant","PaleSalt"),new Pos[]{(9,14),(8,14),(8,15)}),
        new(new("Sill","Farmer","EmberwheatSeed"),new("Gantry","Merchant","WardOil"),new Pos[]{(9,10),(8,10),(7,10),(7,9)}),
        new(new("Tally","Merchant","PaleSalt"),new("Marrowstye","Scribe","InkVial"),new Pos[]{(10,13),(10,12),(11,12)}),
        new(new("Gantry","Merchant","FireClay"),new("Posy","Innkeeper","Honeycomb"),new Pos[]{(7,9),(6,9)}),
        new(new("Sumphold","Merchant","SalvagedTimber"),new("Tine","Innkeeper","RoastedLakePerch"),new Pos[]{(14,6),(14,7)}),
        new(new("Tine","Innkeeper","RoastedLakePerch"),new("Quillhold","Scribe","InkVial"),new Pos[]{(13,8),(13,9)}),
        new(new("Morrowfast","MorrowfastOrrit","KnotflaxCord"),new("Cinderhold","Weaponsmith","IronSpikeComponent"),new Pos[]{(3,7),(4,7),(5,7),(6,7)}),
    };

    const int W = Zone.Width, H = Zone.Height;
    static readonly Pos[] Dirs = { (0, -1), (1, 0), (0, 1), (-1, 0) };
    static Pos Point(string name)
    {
        var p = WorldMapAuthoring.Places.Single(t => t.Name == name);
        return (p.X, p.Y);
    }
    static Pos World(Cell c)
    {
        var (x, y, _) = WorldMap.FromZoneID(c.ParentZone.ZoneID);
        return (x, y);
    }

    class Map
    {
        public readonly OverworldZoneManager Game;
        public readonly Entity Worker;
        readonly Dictionary<Pos, Zone> cache = new();
        readonly Dictionary<Cell, bool> open = new();
        public int Weight;

        readonly Dictionary<Zone, Cell[]> threats = new();
        public bool Danger(Cell c)
        {
            if (!threats.TryGetValue(c.ParentZone, out var enemies))
            {
                enemies = c.ParentZone.GetEntitiesWithTag("Creature").Where(e => LocalGatheringClaims.Alive(e)
                    && FactionManager.IsHostile(e, Worker)).Select(e => c.ParentZone.GetEntityCell(e)).ToArray();
                threats[c.ParentZone] = enemies;
            }
            foreach (var e in enemies)
                if (Math.Max(Math.Abs(e.X - c.X), Math.Abs(e.Y - c.Y)) <= Math.Min(8, Worker.GetPart<BrainPart>().SightRadius)
                    && AIHelpers.HasLineOfSight(c.ParentZone, c.X, c.Y, e.X, e.Y)) return true;
            return false;
        }
        // Optional miniature for the terrain comparison. Include only the chunks
        // actually crossed. Static clearance shown here is for an unloaded worker.
        public void WriteFooting(int seed, IEnumerable<Zone> zones)
        {
            using var masks = new StreamWriter($"terrain-{seed}.txt");
            foreach (var z in zones.OrderBy(z => z.ZoneID, StringComparer.Ordinal))
            {
                masks.WriteLine(z.ZoneID);
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        var c = z.GetCell(x, y);
                        masks.Write(!LocalPorterPart.ClearStep(Worker, z, c)
                            ? c.Occupants.Any(e => e.HasPart<LiquidPoolPart>()) ? '~' : '#'
                            : Danger(c) ? '!' : '.');
                    }
                    masks.WriteLine();
                }
            }
        }
        public Map(DensityLootTestScope scope, int seed)
        {
            scope.Seed(seed); TraderPart.Rng = null;
            var clock = new TurnManager();
            SettlementRuntime.ActiveZone = null;
            Game = new OverworldZoneManager(scope.Factory, seed);
            Game.SetTurnProvider(() => clock.TickCount);
            Worker = scope.Factory.CreateEntity("GleanersPorter");
        }
        public Zone Get(Pos p)
        {
            if (!cache.TryGetValue(p, out var z))
            {
                z = Game.GetZone(WorldMap.ToZoneID(p.x, p.y));
                if (z != null && Game.WorldMap.GetPOI(p.x, p.y)?.Type == POIType.Village)
                    TraderRestockSystem.RestockZone(z, 0);
                cache.Add(p, z);
            }
            return z;
        }
        public Entity Shop(Stop s) => Get(Point(s.Place))?.GetEntitiesWithTag("Creature")
            .SingleOrDefault(e => e.BlueprintName == s.Role && e.HasPart<TraderPart>());
        public bool Clear(Cell c)
        {
            if (c == null) return false;
            if (!open.TryGetValue(c, out bool clear))
                open.Add(c, clear = LocalPorterPart.ClearStep(Worker, c.ParentZone, c));
            return clear && (FirmMirePart.At(c, false) == null || FirmMirePart.Safe(c, Worker, Weight));
        }
        public IEnumerable<Cell> Stances(Entity e)
        {
            var at = e.SpatialZone.GetEntityCell(e);
            foreach (var d in Dirs)
            {
                var c = at.ParentZone.GetCell(at.X + d.x, at.Y + d.y);
                if (Clear(c)) yield return c;
            }
        }
        // Exact opposite-edge crossings. We compare the same set of eligible chunks
        // with and without a penalty for exposure. Stable queue order breaks ties.
        public List<Cell> Walk(Entity a, Entity b, Pos[] spine, bool midpoint, bool detour = false, bool preferSafety = false)
        {
            var allowed = new HashSet<Pos>(spine);
            if (detour)
                foreach (var p in spine) foreach (var d in Dirs) allowed.Add((p.x + d.x, p.y + d.y));
            var prev = new Dictionary<Cell, Cell>();
            var best = new Dictionary<Cell, int>();
            var q = new PriorityQueue<Cell, (int cost, int order)>();
            int serial = 0;
            var end = Stances(b).ToHashSet();
            if (end.Count == 0) return null;
            foreach (var c in Stances(a))
            {
                int first = preferSafety && Danger(c) ? 40 : 0;
                q.Enqueue(c, (first, serial++)); prev[c] = null; best[c] = first;
            }
            while (q.TryDequeue(out var c, out var key))
            {
                if (best[c] != key.cost) continue;
                if (end.Contains(c))
                {
                    var list = new List<Cell>();
                    for (var v = c; v != null; v = prev[v]) list.Add(v);
                    list.Reverse(); return list;
                }
                foreach (var d in Dirs)
                {
                    var n = c.ParentZone.GetCell(c.X + d.x, c.Y + d.y);
                    if (n == null)
                    {
                        if (midpoint && (d.x == 0 ? c.X != W / 2 : c.Y != H / 2)) continue;
                        var p = World(c); Pos next = (p.x + d.x, p.y + d.y);
                        if (!allowed.Contains(next) || (next != spine[0] && next != spine[^1] &&
                                Game.WorldMap.GetPOI(next.x, next.y) != null)) continue;
                        if (!detour && Array.IndexOf(spine, next) - Array.IndexOf(spine, p) != 1) continue;
                        n = Get(next)?.GetCell((c.X + d.x + W) % W, (c.Y + d.y + H) % H);
                        if (n == null || n.HasObjectWithTag("ExcludeZoneArrival") || c.HasObjectWithTag("ExcludeZoneArrival")) continue;
                    }
                    int cost = key.cost + 1;
                    if (best.TryGetValue(n, out int prior) && prior <= cost || !Clear(n)) continue;
                    if (preferSafety)
                    {
                        if (Danger(n)) cost += 40;
                        if (c.ParentZone != n.ParentZone) cost += 6;
                        if (n.X == 0 || n.X == W - 1 || n.Y == 0 || n.Y == H - 1) cost++;
                    }
                    if (best.TryGetValue(n, out prior) && prior <= cost) continue;
                    best[n] = cost; prev[n] = c; q.Enqueue(n, (cost, serial++));
                }
            }
            return null;
        }

        // Count cells that would call for a safety decision if the NPCs were active.
        public int Exposure(List<Cell> path)
        {
            return path.Count(Danger);
        }

    }
    static int Units(Entity who, string bp) => who.GetPart<InventoryPart>().Objects
        .Where(e => e.BlueprintName == bp && !MerchantStockService.IsSpecial(who, e)).Sum(BarterDeal.Units);
    static int[] Seeds => (Environment.GetEnvironmentVariable("STUDY_SEEDS") ?? "1,64,1729,2026,729490642,42,718,314159,8675309,704860946,224401440,123456789,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21").Split(',').Select(int.Parse).ToArray();

    static void Initialize(DensityLootTestScope scope)
    {
        var data = Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data");
        IEnumerable<string> Read(string name) => Directory.GetFiles(Path.Combine(data, name), "*.json")
            .OrderBy(x => x, StringComparer.Ordinal).Select(File.ReadAllText);
        FactionManager.Initialize(File.ReadAllText(Path.Combine(data, "Factions.json")));
        LiquidRegistry.InitializeFromJsonSources(Read("LiquidDefinitions"));
        GasRegistry.InitializeFromJsonSources(Read("GasDefinitions"));
        MaterialReactionResolver.InitializeFromJsonSources(Read("MaterialReactions"));
        TraderRestockSystem.Factory = scope.Factory;
    }
    [Test]
    public void Survey()
    {
        using var output = new StreamWriter("survey.csv") { AutoFlush = true };
        output.WriteLine("seed,from,to,roleA,roleB,itemA,itemB,unitsA,unitsB,center,flexible,detour,path,priceA,offerB,priceB,offerA,exposed,clearA,clearB");
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        foreach (int seed in Seeds)
        {
            var m = new Map(scope, seed);
            foreach (var r in Lines)
            {
                var a = m.Shop(r.A); var b = m.Shop(r.B);
                string id = $"{seed},{r.A.Place},{r.B.Place},{r.A.Role},{r.B.Role},{r.A.Goods},{r.B.Goods}";
                if (a == null || b == null) { output.WriteLine(id + ",,,0,0,0,no_shop,,,,,-1,0,0"); continue; }
                var spine = new[] { Point(r.A.Place) }.Concat(r.Via).Append(Point(r.B.Place)).ToArray();
                m.Weight = Math.Max(HandlingService.GetWeight(scope.Factory.CreateEntity(r.A.Goods)), HandlingService.GetWeight(scope.Factory.CreateEntity(r.B.Goods)));
                var center = m.Walk(a, b, spine, true);
                var flex = m.Walk(a, b, spine, false);
                var via = flex ?? m.Walk(a, b, spine, false, true);
                string path = via == null ? "blocked" : string.Join(" ", via.Where((c, i) => i == 0 || c.ParentZone != via[i - 1].ParentZone).Select(c => $"{World(c).x}.{World(c).y}/{c.X}.{c.Y}"));
                var aUnit = scope.Factory.CreateEntity(r.A.Goods);
                var bUnit = scope.Factory.CreateEntity(r.B.Goods);
                var perf = TradeSystem.GetTradePerformance(m.Worker);
                string quotes = $"{TradeSystem.GetBuyPrice(aUnit, perf, a, 1)},{TradeSystem.GetSellPrice(aUnit, perf, b, 1)},{TradeSystem.GetBuyPrice(bUnit, perf, b, 1)},{TradeSystem.GetSellPrice(bUnit, perf, a, 1)}";
                output.WriteLine($"{id},{Units(a, r.A.Goods)},{Units(b, r.B.Goods)},{center?.Count - 1 ?? 0},{flex?.Count - 1 ?? 0},{via?.Count - 1 ?? 0},{path},{quotes},{(via == null ? -1 : m.Exposure(via))},{m.Stances(a).Count()},{m.Stances(b).Count()}");
            }
        }
    }
}

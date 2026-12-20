using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    // One-day departure slots. A contract moves one unit, and only the receiver
    // pays. The two Tally relays can use only cargo imported in this experiment.
    record Service(int Index, string Goods, string Return = null, string Source = null);
    static readonly Service[] Network = {
        new(0,"IronSpikeComponent"),
        new(1,"LampOil","InkVial"),
        new(4,"LampOil",Source:"Provisioner"),
        new(2,"DriedMeat"),
        new(3,"DriedMeat","PaleSalt"),
        new(5,"PaleSalt")
    };
    static Entity Loose(Entity holder, string name) => holder.GetPart<InventoryPart>().Objects.FirstOrDefault(e =>
        e.BlueprintName == name && !MerchantStockService.IsSpecial(holder, e) && LooseStock.IsFree(e));
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    // Use the game's transfer primitives, including splitting, merge and weight checks.
    static Entity MoveUnit(InventoryTransaction tx, Entity from, Entity to, string name)
    {
        var item = Loose(from, name);
        Check(item != null && tx.TryClaim(item, from, "Trial"), "missing " + name);
        var source = from.GetPart<InventoryPart>();
        var dest = to.GetPart<InventoryPart>();
        int a = Units(from, name), b = Units(to, name);
        var before = InventoryTransferSnapshot.Capture(source);
        tx.Do(null, before.Restore);
        Entity unit = item;
        Check(before.Apply(() => BarterDeal.Units(item) == 1 ? source.RemoveObject(item)
            : (unit = item.GetPart<StackerPart>().SplitStack(1)) != null), "split " + name);
        var after = InventoryTransferSnapshot.Capture(dest, unit);
        tx.Do(null, after.Restore);
        Check(after.Apply(() => dest.AddObject(unit)) && after.ClaimChanges(tx, from, "Trial"), "intake " + name);
        Check(Units(from, name) == a - 1 && Units(to, name) == b + 1, "lost or duplicate " + name);
        return unit;
    }
    static void Commit(Action<InventoryTransaction> operate)
    {
        var tx = new InventoryTransaction();
        try { operate(tx); tx.Commit(); } finally { tx.Rollback(); }
    }
    static void Adjacent(Entity worker, Entity shop)
    {
        var z = worker.SpatialZone;
        Check(z == shop.SpatialZone && SpatialQuery.Distance(z, worker, shop) == 1
            && LocalGatheringClaims.Alive(shop) && LocalGatheringClaims.Alive(worker)
            && !TradeSystem.TraderUnableToTrade(shop, out _) && !FactionManager.IsHostile(shop, worker), "unavailable shop");
    }
    static void Load(Entity worker, Entity shop, string name)
    {
        Adjacent(worker, shop);
        var item = Loose(shop, name);
        Check(TradeSystem.CanBeTraded(item, worker, shop, "Buy") &&
            LocalPorterPart.FitsWeight(worker, item, HandlingService.GetWeight(item), false, out _), "load " + name);
        Commit(tx => MoveUnit(tx, shop, worker, name));
    }
    const int Wage = 2;
    static void Sell(Entity worker, Entity seller, Entity receiver, string name)
    {
        Adjacent(worker, receiver);
        var item = Loose(worker, name);
        int price = TradeSystem.GetItemValue(item, 1);
        Check(Tender.For(receiver) == TenderKind.Drams && TradeSystem.CanBeTraded(item, worker, receiver, "Sell")
            && price > 0 && TradeSystem.GetDrams(receiver) >= price + Wage, "trade " + name);
        Commit(tx =>
        {
            MoveUnit(tx, worker, receiver, name);
            tx.DeferCurrencyTransfer(receiver, seller, price);
            tx.DeferCurrencyTransfer(receiver, worker, Wage);
        });
    }
    static void Swap(Entity worker, Entity shop)
    {
        Adjacent(worker, shop);
        Check(Tender.For(shop) == TenderKind.Barter
            && TradeSystem.CanBeTraded(Loose(worker, "DriedMeat"), worker, shop, "Sell")
            && TradeSystem.CanBeTraded(Loose(shop, "PaleSalt"), worker, shop, "Buy"), "barter");
        Commit(tx =>
        {
            MoveUnit(tx, worker, shop, "DriedMeat");
            MoveUnit(tx, shop, worker, "PaleSalt");
        });
    }

    static int WalkLeg(Entity worker, List<Cell> path, string cargo)
    {
        int ticks = 0;
        var item = cargo == null ? null : Loose(worker, cargo);
        if (cargo != null) Check(item != null && LocalPorterPart.FitsWeight(worker, item, HandlingService.GetWeight(item), true, out _), "weight");
        for (int i = 1; i < path.Count; i++)
        {
            var a = path[i - 1]; var b = path[i];
            var z = a.ParentZone; var next = b.ParentZone;
            Check(z.GetEntityCell(worker) == a && LocalPorterPart.ClearStep(worker, next, b), "blocked step");
            if (z == next)
            {
                Check(MovementSystem.TryMoveChecked(worker, z, b.X - a.X, b.Y - a.Y, () => LocalPorterPart.ClearStep(worker, z, b)), "veto");
            }
            else
            {
                var p = World(a); var q = World(b);
                int dx = q.x - p.x, dy = q.y - p.y;
                var dir = ZoneTransitionSystem.GetTransitionDirection(a.X, a.Y, dx, dy);
                Check(dir.HasValue && ZoneTransitionSystem.GetArrivalPosition(dir.Value, a.X, a.Y) == (b.X, b.Y)
                    && !b.HasObjectWithTag("ExcludeZoneArrival"), "bad seam");
                var before = GameEvent.New("BeforeMove");
                before.SetParameter("Actor", (object)worker); before.SetParameter("SourceCell", (object)a);
                before.SetParameter("TargetCell", (object)b); before.SetParameter("DX", dx); before.SetParameter("DY", dy);
                bool ok = worker.FireEvent(before); before.Release();
                Check(ok && LocalPorterPart.ClearStep(worker, next, b) && z.TryTransferEntityTo(worker, next, b.X, b.Y), "crossing veto");
                worker.GetPart<BrainPart>().CurrentZone = next;
                Check(z.GetEntityCell(worker) == null && next.GetEntityCell(worker) == b && (item == null || Loose(worker, cargo) == item), "custody");
            }
            int speed = TurnManager.Active.GetSpeed(worker);
            ticks += (TurnManager.ActionThreshold + WalkingFootingPart.EntrySurcharge(b) + speed - 1) / speed;
        }
        Check(worker.SpatialZone.GetEntityCell(worker) == path[^1] && (item == null || Loose(worker, cargo) == item), "arrival");
        return ticks;
    }
    static void Trace(TextWriter output, Map m, int seed, int index, string mode, List<Cell> path)
    {
        var points = path.Select(c => (x: World(c).x * W + c.X, y: World(c).y * H + c.Y)).ToList();
        var turns = points.Where((p, i) => i == 0 || i == points.Count - 1 ||
            2 * p.x != points[i - 1].x + points[i + 1].x || 2 * p.y != points[i - 1].y + points[i + 1].y);
        string Join(IEnumerable<(int x, int y)> seq) => string.Join(" ", seq.Select(p => $"{p.x}.{p.y}"));
        output.WriteLine($"{seed},{index},{mode},{Join(turns)},{Join(points.Where((p, i) => m.Danger(path[i])))}");
    }
    const int Rounds = 6;
    [Test]
    public void Dispatch() => Simulate("dispatch", Rounds);

    // These are sensitivity checks. Each starts with a fresh world and the
    // same route weights. Don't count them toward the main trip totals.
    [Test]
    public void Controls()
    {
        Simulate("unused", 6, localUse: false);
        Simulate("finite", 30);
        Simulate("upkeep", 30, upkeep: true);
    }

    void Simulate(string trial, int cycles, bool localUse = true, bool upkeep = false)
    {
        using var output = new StreamWriter(trial + ".csv") { AutoFlush = true };
        using var trace = new StreamWriter(trial == "dispatch" ? "paths.csv" : trial + "-paths.csv") { AutoFlush = true };
        output.WriteLine("seed,service,from,to,cargo,return,shortSteps,shortExposure,plannedSteps,rounds,ticks,wages,status,plannedExposure,receiver,counterExposure");
        trace.WriteLine("seed,service,mode,waypoints,exposure");
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        foreach (int seed in Seeds)
        {
            var m = new Map(scope, seed);
            var tally = m.Shop(Lines[3].A);
            int food = Units(tally, "DriedMeat"), salt = Units(tally, "PaleSalt");
            // Run the six services in dependency order. Each has a dedicated worker.
            var paths = new Dictionary<int, List<Cell>>();
            var workers = new Dictionary<int, Entity>();
            var elapsed = new Dictionary<int, int>();
            var trips = new Dictionary<int, int>();
            var status = new Dictionary<int, string>();
            var limits = new Dictionary<int, (int here, int there)>();
            var danger = new Dictionary<int, (int steps, int risk)>();
            var plannedRisk = new Dictionary<int, int>();
            var receiver = new Dictionary<int, Entity>();
            var fixedRisk = new Dictionary<int, int>();
            var allPaths = new HashSet<Zone>();
            var used = new List<(Entity shop, string name)>();
            var parties = new HashSet<Entity>();
            foreach (var s in Network)
            {
                var r = Lines[s.Index];
                var a = m.Shop(r.A with { Role = s.Source ?? r.A.Role }); var b = m.Shop(r.B);
                trips[s.Index] = elapsed[s.Index] = 0;
                var spine = new[] { Point(r.A.Place) }.Concat(r.Via).Append(Point(r.B.Place)).ToArray();
                if (a == null || b == null) { status[s.Index] = "no shop"; continue; }
                m.Weight = Math.Max(HandlingService.GetWeight(scope.Factory.CreateEntity(s.Goods)),
                    s.Return == null ? 0 : HandlingService.GetWeight(scope.Factory.CreateEntity(s.Return)));
                var direct = m.Walk(a, b, spine, false, true);
                if (direct == null) { status[s.Index] = "no path"; continue; }
                danger[s.Index] = (direct.Count - 1, m.Exposure(direct));
                var path = m.Walk(a, b, spine, false, true, true);
                fixedRisk[s.Index] = m.Exposure(path);
                // Local choice of a staffed counter is part of the route charter.
                // Wellmeet has two actual barter desks with their own salt purses.
                if (s.Index == 3 && fixedRisk[s.Index] > 0)
                {
                    var alt = m.Shop(r.B with { Role = "Quartermaster" });
                    if (alt != null && Tender.For(alt) == TenderKind.Barter && Units(alt, "PaleSalt") >= Rounds)
                    {
                        var detour = m.Walk(a, alt, spine, false, true, true);
                        if (detour != null && m.Exposure(detour) < fixedRisk[s.Index])
                        {
                            path = detour;
                            b = alt;
                        }
                    }
                }
                receiver[s.Index] = b;
                plannedRisk[s.Index] = m.Exposure(path);
                foreach (var c in path.Concat(direct)) allPaths.Add(c.ParentZone);
                Trace(trace, m, seed, s.Index, "short", direct);
                Trace(trace, m, seed, s.Index, "main", path);
                paths[s.Index] = path;
                var w = workers[s.Index] = scope.Factory.CreateEntity("GleanersPorter");
                parties.Add(w); parties.Add(a); parties.Add(b);
                limits[s.Index] = (s.Return == null ? 0 : Units(a, s.Return), Units(b, s.Goods));
            }
            Check(WorldClock.CurrentTick == 0 && m.Game.ActiveZone == null, "late planning");
            if (Environment.GetEnvironmentVariable("STUDY_MASKS") == "1")
                m.WriteFooting(seed, allPaths);
            int total = parties.Sum(TradeSystem.GetDrams);
            int opening = total;
            for (int cycle = 0; cycle < cycles; cycle++)
            {
                if (upkeep)
                {
                    // Measure the effect of granting ordinary zone-entry upkeep to
                    // the whole network. Track its money creation separately.
                    foreach (var zone in parties.Where(e => e.SpatialZone != null).Select(e => e.SpatialZone)
                        .Distinct().OrderBy(z => z.ZoneID, StringComparer.Ordinal))
                        TraderRestockSystem.RestockZone(zone, WorldClock.CurrentTick);
                    total = parties.Sum(TradeSystem.GetDrams);
                }
                // A deliberately modelled use of each end-market import. Relay stock stays.
                if (localUse)
                    foreach (var (owner, name) in used)
                        Check(owner.GetPart<InventoryPart>().TryConsumeOne(Loose(owner, name)), "use " + name);
                used.Clear();
                foreach (var s in Network)
                {
                    int i = s.Index;
                    if (!paths.TryGetValue(i, out var path) || status.ContainsKey(i)) continue;
                    var r = Lines[i];
                    var a = m.Shop(r.A with { Role = s.Source ?? r.A.Role }); var b = receiver[i];
                    var w = workers[i];
                    var clock = TurnManager.Active;
                    int start = clock.TickCount;
                    MerchantStockService.Reconcile(a, a.SpatialZone, start);
                    if (i == 1) MerchantStockService.Reconcile(b, b.SpatialZone, start);
                    var (here, there) = limits[i];
                    try
                    {
                        if (Units(a, s.Goods) <= (i == 3 ? food : i == 5 ? salt : 0)) { status[i] = "no supply"; continue; }
                        if (Units(b, s.Goods) > there || s.Return != null && Units(a, s.Return) > here) { status[i] = "full"; continue; }
                        if (s.Return != null && Units(b, s.Return) == 0) { status[i] = "no return"; continue; }
                        if (i != 3 && TradeSystem.GetDrams(b) < TradeSystem.GetItemValue(Loose(a, s.Goods), 1) + Wage
                            || i == 3 && TradeSystem.GetDrams(a) < Wage
                            || i == 1 && TradeSystem.GetDrams(a) < TradeSystem.GetItemValue(Loose(b, s.Return), 1) + Wage)
                        { status[i] = "unfunded"; continue; }
                        Check(a.SpatialZone.AddEntity(w, path[0].X, path[0].Y), "start");
                        w.GetPart<BrainPart>().CurrentZone = a.SpatialZone;
                        Load(w, a, s.Goods);
                        clock.AdvanceClock(10 + WalkLeg(w, path, s.Goods));
                        if (i == 3) Swap(w, b);
                        else
                        {
                            Sell(w, a, b, s.Goods);
                            if (s.Return != null) Load(w, b, s.Return);
                        }
                        path.Reverse();
                        clock.AdvanceClock(10 + WalkLeg(w, path, s.Return));
                        path.Reverse();
                        if (i == 3)
                        {
                            Adjacent(w, a);
                            Commit(tx => { MoveUnit(tx, w, a, s.Return); tx.DeferCurrencyTransfer(a, w, Wage); });
                        }
                        else if (s.Return != null) Sell(w, b, a, s.Return);
                        if (i != 2) used.Add((b, s.Goods));
                        if (i == 1) used.Add((a, s.Return));
                        Check(parties.Sum(TradeSystem.GetDrams) == total && w.GetPart<InventoryPart>().Objects.Count == 0, "balance");
                        trips[i]++;
                        elapsed[i] = clock.TickCount - start;
                        Check(elapsed[i] <= WorldClock.DayLengthTicks, "overrun");
                        a.SpatialZone.RemoveEntity(w);
                    }
                    catch (InvalidOperationException e) { throw new InvalidOperationException($"Seed {seed}, line {i}, cycle {cycle}", e); }
                    finally { clock.AdvanceClock(WorldClock.DayLengthTicks - (clock.TickCount - start)); }
                }
            }
            Check(total == parties.Sum(TradeSystem.GetDrams), "currency created or lost");
            if (upkeep) File.AppendAllText("upkeep-drams.txt", $"{seed} {total - opening}" + Environment.NewLine);
            foreach (var s in Network)
            {
                int i = s.Index; var r = Lines[i]; var (steps, risk) = danger.GetValueOrDefault(i);
                output.WriteLine($"{seed},{i},{r.A.Place},{r.B.Place},{s.Goods},{s.Return},{steps},{risk},{paths.GetValueOrDefault(i)?.Count - 1 ?? 0},{trips[i]},{elapsed[i]},{TradeSystem.GetDrams(workers.GetValueOrDefault(i))},{status.GetValueOrDefault(i, "ok")},{plannedRisk.GetValueOrDefault(i, -1)},{receiver.GetValueOrDefault(i)?.BlueprintName},{fixedRisk.GetValueOrDefault(i, -1)}");
            }
        }
    }
}

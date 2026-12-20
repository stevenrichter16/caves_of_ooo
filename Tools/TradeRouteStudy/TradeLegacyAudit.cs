// Compile against the finite runner. The second process resolves the
// same public game APIs from the new assembly in a private directory.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Tests;

static class TradeLegacyAudit
{
    static void Main(string[] args)
    {
        bool write = args[0] == "write";
        var type = typeof(TradeFoundingTests);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var fixture = new TradeFoundingTests();
        T Read<T>(string key) => (T)type.GetField(key, flags).GetValue(fixture);
        void Set(string key, object value) => type.GetField(key, flags).SetValue(fixture, value);
        object Call(string key, params object[] values) => type.GetMethod(key, flags).Invoke(fixture, values);
        string Report()
        {
            var world = Read<Entity>("world");
            var active = world.Parts.OfType<TradeServicePart>().SelectMany(s => s.Away.Parts.OfType<CommercialOrderPart>())
                .Where(o => o.Phase == CommercialPhase.InTransit || o.Phase == CommercialPhase.Reserved)
                .Select(o => $"{o.OrderID}/{o.LotID}/{o.WorkerID}/{o.Phase}").Distinct().OrderBy(s => s);
            return $"{Read<TurnManager>("clock").TickCount} {Call("Money")} {Call("Report")} {string.Join(",", active)}".TrimEnd();
        }
        bool hasRenewal = type.Assembly.GetType("CavesOfOoo.Core.LocalYieldPart") != null;
        if (hasRenewal == write) throw new InvalidOperationException("Expected the original and updated builds, in order.");
        Console.WriteLine($"{args[0]} build {type.Module.ModuleVersionId}, renewal code {hasRenewal}");
        foreach (int tick in new[] { 10, 12 * WorldClock.DayLengthTicks - 1 })
        {
            fixture.Before();
            try
            {
                string file = tick + ".session";
                if (write)
                {
                    Call("Open", 64, true, 3, true, null);
                    var clock = Read<TurnManager>("clock");
                    clock.AdvanceClock(tick);
                    using var stream = File.Create(file);
                    var state = GameSessionState.Capture("old", "finite", Read<OverworldZoneManager>("map"), clock,
                        Read<Entity>("player"), world: Read<Entity>("world"));
                    state.Save(new SaveWriter(stream));
                    Console.WriteLine($"Saved format {state.SaveVersion} at {state.TurnManager.TickCount}");
                }
                else
                {
                    using var stream = File.OpenRead(file);
                    var state = GameSessionState.Load(new SaveReader(stream, TraderRestockSystem.Factory));
                    Console.WriteLine($"Loaded format {state.SaveVersion} at {state.TurnManager.TickCount}");
                    Set("clock", state.TurnManager);
                    Set("player", state.Player);
                    Set("world", state.World);
                    Set("map", state.ZoneManager);
                    TurnManager.World = state.World;
                    SettlementRuntime.ActiveZone = state.ZoneManager.ActiveZone;
                    if (state.World.GetIntProperty("TradeRenewal") != 0 || state.TurnManager.TickCount != tick)
                        throw new InvalidDataException("Unexpected renewal or time change");
                }
                string before = Report();
                Read<TurnManager>("clock").AdvanceClock(30 * WorldClock.DayLengthTicks - 1 - tick);
                string after = Report();
                Console.WriteLine(before);
                Console.WriteLine(after);
                if (write) File.WriteAllLines(file + ".txt", new[] { before, after });
                else
                {
                    var control = File.ReadAllLines(file + ".txt");
                    if (before != control[0] || after != control[1])
                        throw new InvalidDataException("Changed legacy outcome");
                }
            }
            finally { fixture.After(); }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabCutbankReturnTests : FiftyWorldFixture
    {
        const int Seed = 64;
        const string Role = "SoddenDistrict.Role";
        OverworldZoneManager manager;
        string frameID;
        Cell East => Zone.GetCell(60, 12);
        Cell West => Zone.GetCell(20, 12);
        Cell Junction => Zone.GetCell(40, 17);
        bool Raining => RegionalWeather.Current(Zone, Clock.TickCount, RegionalWeather.PolicyVersion).Raining;
        static bool Low(Cell c) => c.Objects.Any(e => e.GetProperty(Role) == "low-track");

        [Test]
        public void LoadedReturnFromTheSameForkChangesWithRegionalRain()
        {
            byte[] loadedFork = GenerateHaul();
            Assert.True(Junction.Objects.Any(e => e.HasPart<WalkingFootingPart>()),
                "The generated low peat at the central junction must take an actual rain walking price.");

            foreach (bool wet in new[] { false, true })
            {
                Load(loadedFork);
                SetDeparture(Window(wet, nextWet: wet ? true : (bool?)null) * RegionalWeather.WindowTicks);
                byte[] departure = Save();

                var lower = Path(East, West, false, c => c.Y >= 12);
                Assert.That(lower, Does.Contain(Junction));
                int alongLow = Walk(lower);
                VerifyHaul();
                Assert.AreEqual(wet, Raining, "This comparison must finish in its starting weather window.");

                Load(departure);
                var bank = Path(East, West, false, c => c.Y >= 12 && !Low(c));
                Assert.That(bank.Any(c => c.Y >= 20), "The high route must use the actual dry southern bank.");
                int alongBank = Walk(bank);
                VerifyHaul();

                // Independently search all eight moves on the entire safe generated map.
                // The boardwalk, map edges and hybrid routes are all eligible.
                Load(departure);
                var fastest = Path(East, West, wet, c => true);
                int best = Walk(fastest);
                VerifyHaul();
                TestContext.WriteLine($"return weather={(wet ? "rain" : "fair")} "
                    + $"low={lower.Count}steps/{alongLow}ticks bank={bank.Count}steps/{alongBank}ticks "
                    + $"unrestricted={fastest.Count}steps/{best}ticks timber={Timber()}");
                Assert.AreEqual(Math.Min(alongLow, alongBank), best,
                    "A safe edge or mixed shortcut beats the published return choice.");
                if (wet) Assert.Less(alongBank, alongLow);
                else Assert.Less(alongLow, alongBank);
            }
        }

        [Test]
        public void ShowerArrivingAtTheLowPeatJunctionMakesTheSouthExitWorthTaking()
        {
            Load(GenerateHaul());
            var lower = Path(East, West, false, c => c.Y >= 12);
            int junctionEntry = lower.IndexOf(Junction);
            Assert.That(junctionEntry, Is.GreaterThan(0));
            int rainStarts = (Window(false, nextWet: true) + 1) * RegionalWeather.WindowTicks;
            SetDeparture(rainStarts - junctionEntry * 10);
            Assert.False(Raining);
            int initialTicks = Walk(lower.Take(junctionEntry + 1));
            Assert.True(Raining);
            Assert.Greater(initialTicks, (junctionEntry + 1) * 10,
                "At least one voluntary entry must pay for the actual new shower.");
            byte[] changeOfPlan = Save();

            int persist = Walk(Path(Junction, West, false, c => c.Y >= 12));
            VerifyHaul();
            Load(changeOfPlan);
            var exit = Path(Junction, West, true, c => true);
            Assert.True(exit.Any(c => c.Y >= 20));
            int divert = Walk(exit);
            VerifyHaul();
            Load(Save());
            VerifyHaul();
            Assert.AreSame(West, Zone.GetEntityCell(Actor));
            TestContext.WriteLine($"change-at-junction rainBegins={rainStarts} paidApproach={initialTicks} "
                + $"keepLow={persist}ticks southExit={divert}ticks saved={persist - divert}ticks timber={Timber()}");
            Assert.Less(divert, persist, "Changing plans at the real junction must still save time.");

            Walk(Path(West, Zone.GetCell(0, 12), false, c => true));
            var edge = ZoneTransitionSystem.TransitionPlayer(Actor, Zone, TransitionDirection.West,
                0, 12, manager, manager.WorldMap);
            Assert.True(edge.Success, edge.ErrorReason);
            Zone = edge.NewZone;
            Assert.AreEqual(SoddenDistrictPlan.StopZoneID, Zone.ZoneID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Pay();
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(34, 7), false, c => true));
            FieldOfView.Compute(Zone, 34, 7, 8);
            var bench = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench");
            Assert.False(bench.GetPart<RepairablePart>().Repaired);
            Assert.True(Act(bench, RepairablePart.RepairCommand));
            Pay();
            Load(Save());
            var restoredBench = Zone.GetReadOnlyEntities().Single(e => e.ID == bench.ID);
            Assert.True(restoredBench.GetPart<RepairablePart>().Repaired);
            Assert.AreEqual(2, Timber());
            TestContext.WriteLine($"shelter={Zone.ZoneID} reopened bench={restoredBench.ID} spareTimber={Timber()}");
        }

        [Test]
        public void ClearingShowerChangesWhichRouteGetsTheTimberHomeFirst()
        {
            byte[] fork = GenerateHaul();
            int clearing = (Window(true, nextWet: false) + 1) * RegionalWeather.WindowTicks;
            Load(fork);
            var lower = Path(East, West, false, c => c.Y >= 12);
            var bank = Path(East, West, false, c => c.Y >= 12 && !Low(c));
            int breakEven = (bank.Count - lower.Count) * 10 / 5;
            Assert.That(breakEven, Is.GreaterThan(1).And.LessThan(lower.Count - 1));

            foreach (int difference in new[] { -1, 0, 1 })
            {
                Load(fork);
                int expectedWetSteps = breakEven + difference;
                SetDeparture(clearing - expectedWetSteps * 15);
                byte[] matched = Save();
                int wetSteps = 0;
                int lowTicks = Walk(Path(East, West, false, c => c.Y >= 12), next =>
                {
                    if (Raining && Low(next)) wetSteps++;
                });
                VerifyHaul();
                Assert.False(Raining);
                Assert.AreEqual(expectedWetSteps, wetSteps);

                Load(matched);
                int bankTicks = Walk(Path(East, West, false, c => c.Y >= 12 && !Low(c)));
                VerifyHaul();
                Assert.AreEqual(difference, Math.Sign(lowTicks - bankTicks));
                TestContext.WriteLine($"clearing rainEntries={wetSteps} low={lowTicks}ticks bank={bankTicks}ticks");
            }
        }

        [Test]
        public void OlderCrossingAndFiniteWorksSalvageStayLiteralAcrossReload()
        {
            Load(GenerateHaul(32));
            Assert.AreEqual(32, manager.Exploration.Version);
            Assert.False(Zone.Cells.Cast<Cell>().Any(Low));
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "SumpsieveCrop"));
            Assert.True(Junction.Objects.Any(e => e.BlueprintName == "MirePool"));
            int stableBankTicks = 0;
            foreach (bool wet in new[] { false, true })
            {
                var saved = Save();
                SetDeparture(Window(wet, nextWet: wet ? true : (bool?)null) * RegionalWeather.WindowTicks);
                var bank = Path(East, West, false, c => c.Y >= 12);
                int paid = Walk(bank);
                VerifyHaul();
                if (wet) Assert.AreEqual(stableBankTicks, paid);
                else stableBankTicks = paid;
                Load(saved);
            }
            TestContext.WriteLine($"v32 retained crossing; firm bank={stableBankTicks}ticks, timber={Timber()}");
        }

        [Test]
        public void StraightMireStillCoatsTheHaulerAndLeavesItsBandfrogOnTheIsland()
        {
            Load(GenerateHaul());
            var frog = Zone.GetCell(40, 13).Objects.Single(e => e.BlueprintName == "Bandfrog");
            int hp = Actor.GetStatValue("Hitpoints");
            int start = Clock.TickCount;
            for (int x = 59; x >= 57; x--)
            {
                var next = Zone.GetCell(x, 12);
                Assert.True(next.Objects.Any(e => e.GetPart<LiquidPoolPart>()?.LiquidId == "bog-mire"));
                Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, -1, 0).Moved);
                Pay();
            }
            Assert.AreEqual("bog-mire", Actor.GetEffect<LiquidCoveredEffect>()?.LiquidId);
            Assert.Less(Actor.GetStatValue("Hitpoints"), hp);
            Assert.That(Zone.GetEntityCell(frog), Is.SameAs(Zone.GetCell(40, 13)));
            Assert.AreEqual(4, Timber());
            TestContext.WriteLine($"direct three mire entries, {Clock.TickCount-start}ticks, "
                + $"hp={hp}->{Actor.GetStatValue("Hitpoints")}, timber={Timber()}");
        }

        byte[] GenerateHaul(int version = 0)
        {
            manager = OverworldZoneManager.CreateDetached(Factory, Seed, true);
            if (version != 0)
            {
                var world = SpreadExplorationPlan.BindForSave(manager, null);
                string manifest = world.GetProperty(SpreadExplorationPlan.PropertyKey);
                world.Properties[SpreadExplorationPlan.PropertyKey] = version + manifest.Substring(manifest.IndexOf('|'));
                var restore = typeof(SpreadExplorationPlan).GetMethod("Restore", BindingFlags.Static | BindingFlags.NonPublic);
                typeof(OverworldZoneManager).GetProperty("Exploration").SetValue(manager,
                    restore.Invoke(null, new object[] { manager, world }));
            }
            SetSite(SoddenDistrictPlan.WorksZoneID, 27, 15);
            var frame = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenWorksSalvage");
            frameID = frame.ID;
            Carry("Hatchet"); // Setup supplies the required tool and places the traveler beside the generated frame.
            SetDeparture(10);
            Assert.True(Act(frame, "Harvest"));
            Pay();
            Assert.AreEqual(4, Timber());
            Assert.False(Zone.GetReadOnlyEntities().Contains(frame));
            // Isolate return travel. The works approach, transfer to the fork, clock alignment and
            // single-actor schedule are controlled setup; every compared footstep is genuine.
            SetSite(SoddenDistrictPlan.CrossingZoneID, 60, 12);
            Assert.That(Zone.GetReadOnlyEntities().Count(e => e.BlueprintName == "Bandfrog"), Is.EqualTo(1));
            return Save();
        }

        void SetSite(string id, int x, int y)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(id);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, x, y));
            FieldOfView.Compute(Zone, x, y, 8);
        }

        static int Window(bool wet, bool? nextWet = null) =>
            Enumerable.Range(1, RegionalWeather.CycleWindows - 1).First(i =>
                RegionalWeather.IsRainWindow(Seed, BiomeType.Sodden, i) == wet
                && (!nextWet.HasValue || RegionalWeather.IsRainWindow(Seed, BiomeType.Sodden, i + 1) == nextWet.Value));

        void SetDeparture(int tick)
        {
            Clock.RestoreSavedState(tick, true, Actor, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold }
            });
            Assert.AreEqual(100, Clock.GetSpeed(Actor));
        }

        int Timber() => Pack.Objects.Where(e => e.BlueprintName == "SalvagedTimber")
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        void VerifyHaul()
        {
            Assert.AreEqual(4, Timber());
            Assert.False(manager.GetZone(SoddenDistrictPlan.WorksZoneID).GetReadOnlyEntities()
                .Any(e => e.ID == frameID || e.BlueprintName == "SoddenWorksSalvage"));
            Assert.AreSame(West, Zone.GetEntityCell(Actor));
        }

        int Walk(IEnumerable<Cell> route, Action<Cell> beforeMove = null)
        {
            int start = Clock.TickCount;
            foreach (var next in route)
            {
                var at = Zone.GetEntityCell(Actor);
                Assert.True(Safe(next));
                beforeMove?.Invoke(next);
                Assert.That(Math.Max(Math.Abs(at.X - next.X), Math.Abs(at.Y - next.Y)), Is.EqualTo(1));
                Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, next.X - at.X, next.Y - at.Y).Moved,
                    $"Blocked on {at} to {next}");
                Pay();
            }
            return Clock.TickCount - start;
        }

        void Pay()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            CropTime.ReconcileZone(Zone, Clock.TickCount);
        }

        bool Safe(Cell c) => !c.BlocksMovement(Actor) && !c.IsWall()
            && !c.Objects.Any(e => e.HasPart<LiquidPoolPart>() || e.HasPart<GasPoolPart>())
            && !Zone.TileState.Has(c.X, c.Y);

        List<Cell> Path(Cell start, Cell finish, bool compareWetPrices, Func<Cell, bool> allowed)
        {
            var distance = new Dictionary<Cell, int> { [start] = 0 };
            var previous = new Dictionary<Cell, Cell>();
            var open = new SortedSet<(int ticks, int y, int x)> { (0, start.Y, start.X) };
            while (open.Count > 0)
            {
                var head = open.Min;
                open.Remove(head);
                var at = Zone.GetCell(head.x, head.y);
                if (at == finish) break;
                if (distance[at] < head.ticks) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0 && dy == 0) || !Zone.InBounds(at.X + dx, at.Y + dy)) continue;
                    var next = Zone.GetCell(at.X + dx, at.Y + dy);
                    if (!allowed(next) || !Safe(next)) continue;
                    int ticks = head.ticks + (compareWetPrices && Low(next) ? 15 : 10);
                    if (distance.TryGetValue(next, out int seen) && seen <= ticks) continue;
                    distance[next] = ticks;
                    previous[next] = at;
                    open.Add((ticks, next.Y, next.X));
                }
            }
            Assert.True(previous.ContainsKey(finish), $"No safe route from {start} to {finish}");
            var result = new List<Cell>();
            for (var c = finish; c != start; c = previous[c]) result.Add(c);
            result.Reverse();
            return result;
        }

        byte[] Save()
        {
            using var stream = new MemoryStream();
            GameSessionState.Capture("cutbank-return", "test", manager, Clock, Actor, world: TurnManager.World)
                .Save(new SaveWriter(stream));
            return stream.ToArray();
        }

        void Load(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            var state = GameSessionState.Load(new SaveReader(stream, Factory));
            manager = state.ZoneManager;
            Zone = manager.ActiveZone;
            Actor = state.Player;
            Clock = state.TurnManager;
            TurnManager.World = state.World;
            SettlementRuntime.ActiveZone = Zone;
        }
    }
}

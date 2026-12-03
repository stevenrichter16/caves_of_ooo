using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabDispatchIndicatorTests : FiftyWorldFixture
    {
        const string Yard = "Overworld.11.11.0";
        const string Role = "SpreadWorksite.Role";
        HaulingContentScope content;
        OverworldZoneManager manager;
        string temp, wallId, trapId, beamId, cacheId, wildlifeId;
        int cx, cy, ax, ay, side;

        [SetUp] public void StartYard()
        {
            wildlifeId = null;
            content = new HaulingContentScope();
            Factory = content.Factory;
            temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "dispatch-" + Guid.NewGuid().ToString("N"))).FullName;
            Clock = new TurnManager();
            TurnManager.World = null;
            MessageLog.TickProvider = () => Clock.TickCount;
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            content.Seed(unchecked(64 ^ FormationSelector.StableIndex(Yard, int.MaxValue)));
            Assert.True(Zone.RemoveEntity(Actor));
            Actor = Factory.CreateEntity("Player");
            Zone = manager.GetZone(Yard);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var trap = FindRole("trap");
            var beam = FindRole("haul-bypass");
            var t = Zone.GetEntityPosition(trap);
            var b = Zone.GetEntityPosition(beam);
            ax = (t.x - b.x) / 6; ay = (t.y - b.y) / 6;
            cx = (t.x + b.x) / 2; cy = (t.y + b.y) / 2;
            trapId = trap.ID; beamId = beam.ID;
            cacheId = At(0, 0).Objects.Single(e => e.HasPart<ContainerPart>()).ID;
            Assert.That(Owner(cacheId).GetPart<ContainerPart>().Contents, Is.Not.Empty);
            var board = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.GetDisplayName().IndexOf("wicket telltale", StringComparison.OrdinalIgnoreCase) >= 0);
            side = board == null ? 1 : Zone.GetEntityCell(board) == At(1, 2) ? 1 : -1;
            var wall = At(1, 2 * side).Objects.Single(e => e.GetProperty(Role) == "broken-wall");
            wallId = wall.ID;
            var fork = At(1, 3 * side);
            Assert.True(Zone.AddEntity(Actor, fork.X, fork.Y));
            Clock.RestoreSavedState(10, true, Actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold } });
            Survey();
        }

        [TearDown] public void FinishYard()
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            content?.Dispose();
        }

        Entity FindRole(string role) => Zone.GetReadOnlyEntities().Single(e => e.GetProperty(Role) == role);
        Entity Owner(string id) => Zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == id);
        Cell At(int x, int y) => Zone.GetCell(cx + ax * x - ay * y, cy + ay * x + ax * y);
        void Survey()
        {
            var p = Zone.GetEntityCell(Actor);
            FieldOfView.Compute(Zone, p.X, p.Y, 8);
        }
        string Read()
        {
            var wall = Owner(wallId);
            var doc = ExamineDocumentBuilder.BuildWorld(wall, Zone, Zone.GetEntityCell(wall), Actor);
            return doc == null ? "" : string.Join(" ", doc.Sections.Select(s => s.Text));
        }

        [Test] public void FreshDecisionWallExplainsArmedWicketBeforeOriginalGateIsEvenExplored()
        {
            Assert.True(At(1, 2 * side).IsVisible);
            Assert.False(At(3, 0).IsVisible);
            Assert.False(At(3, 0).Explored);
            int tick = Clock.TickCount, energy = Clock.GetEnergy(Actor);
            string words = Read();
            TestContext.WriteLine("seed=64 zone=" + Yard + " fork=" + Zone.GetEntityPosition(Actor)
                + " wall=" + Zone.GetEntityPosition(Owner(wallId)) + " original=" + Zone.GetEntityPosition(Owner(trapId))
                + " originalVisible=False explored=False reader=" + words);
            StringAssert.Contains("taut", words.ToLowerInvariant(), "The earlier yard has a real wall here but no readable physical wicket state.");
            Assert.AreEqual(tick, Clock.TickCount); Assert.AreEqual(energy, Clock.GetEnergy(Actor));
        }

        string Save(string name)
        {
            string file = Path.Combine(temp, name + ".sav.gz");
            using var output = File.Create(file);
            using var gzip = new GZipStream(output, CompressionMode.Compress);
            GameSessionState.Capture("dispatch", name, manager, Clock, Actor, world: TurnManager.World).Save(new SaveWriter(gzip));
            return file;
        }

        void Load(string file)
        {
            var state = SaveGameService.LoadState(file, Factory);
            manager = state.ZoneManager; Actor = state.Player; Clock = state.TurnManager;
            TurnManager.World = state.World; Zone = manager.ActiveZone; SettlementRuntime.ActiveZone = Zone;
            Survey();
        }

        void Pay() { Clock.EndTurn(Actor, Zone); Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn()); }

        void Step(Cell next)
        {
            var at = Zone.GetEntityCell(Actor);
            int dx = next.X - at.X, dy = next.Y - at.Y;
            Assert.AreEqual(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
            Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, dx, dy).Moved, "paid move from " + at.X + "," + at.Y + " to " + next.X + "," + next.Y);
            Pay(); Survey();
        }

        int Walk(Cell target, Cell excluded = null)
        {
            var start = Zone.GetEntityCell(Actor);
            var from = new Dictionary<Cell, Cell> { [start] = null };
            var open = new Queue<Cell>(); open.Enqueue(start);
            while (open.Count > 0 && !from.ContainsKey(target))
            {
                var at = open.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var next = Zone.GetCell(at.X + dx, at.Y + dy);
                        if (next == null || next == excluded || from.ContainsKey(next)
                            || !Zone.CanPlaceFootprint(Actor, next.X, next.Y)) continue;
                        from[next] = at; open.Enqueue(next);
                    }
            }
            Assert.True(from.ContainsKey(target), "reachable " + target.X + "," + target.Y);
            var steps = new Stack<Cell>();
            for (var at = target; at != start; at = from[at]) steps.Push(at);
            int count = steps.Count;
            foreach (var next in steps) Step(next);
            return count;
        }

        void Haul(Entity beam, string command)
        {
            var action = WorldInteractionSystem.GatherActions(beam, Actor).Single(a => a.Command == command);
            int tick = Clock.TickCount, energy = Clock.GetEnergy(Actor);
            if (action.Time == ActionTime.Unspecified)
            {
                // InputHandler dispatches legacy world rows directly, including the initial grab.
                var ev = GameEvent.New("InventoryAction");
                try
                {
                    ev.SetParameter("Actor", Actor); ev.SetParameter("Zone", (object)Zone);
                    ev.SetParameter("Command", action.Command); beam.FireEvent(ev);
                }
                finally { ev.Release(); }
            }
            else Assert.True(Act(beam, action.Command));
            Assert.AreEqual(tick, Clock.TickCount); Assert.AreEqual(energy, Clock.GetEnergy(Actor));
        }

        static int CountUnits(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        int Carried(string bp) => Pack.Objects.Where(e => e.BlueprintName == bp).Sum(CountUnits);
        static string Stock(Entity cache) => string.Join(", ", cache.GetPart<ContainerPart>().Contents
            .Select(e => e.BlueprintName + " x" + CountUnits(e)).OrderBy(s => s, StringComparer.Ordinal));

        void StageWildlife()
        {
            var creatures = Zone.GetReadOnlyEntities().Where(e => e != Actor && e.HasTag("Creature")
                && e.HasPart<BrainPart>() && e.GetStatValue("Hitpoints") > 0).OrderBy(e => e.ID, StringComparer.Ordinal).ToArray();
            var creature = creatures.FirstOrDefault(e => e.BlueprintName == "MarlbackSoursprayer")
                ?? creatures.FirstOrDefault(e => e.GetStatValue("Hitpoints") <= Owner(trapId).GetPart<SpikeTrapTriggerPart>().Damage)
                ?? creatures.FirstOrDefault();
            Assert.NotNull(creature, "The site must supply a real creature for the controlled crossing.");
            var outside = At(4, 0);
            if (Zone.GetEntityCell(creature) != outside) Assert.True(Zone.MoveEntity(creature, outside.X, outside.Y));
            wildlifeId = creature.ID;
            TestContext.WriteLine("controlled wildlife staging: " + creature.BlueprintName + "; original generated creatures=" + string.Join(",", creatures.Select(e => e.BlueprintName)));
        }

        void WildlifeStepsOnOriginal()
        {
            if (wildlifeId == null) StageWildlife();
            var creature = Owner(wildlifeId); var trap = Owner(trapId);
            int hp = creature.GetStatValue("Hitpoints"), damage = trap.GetPart<SpikeTrapTriggerPart>().Damage;
            var outside = At(4, 0); var gate = At(3, 0);
            Assert.AreSame(outside, Zone.GetEntityCell(creature));
            Assert.True(MovementSystem.TryMoveDetailed(creature, Zone, gate.X - outside.X, gate.Y - outside.Y).Moved);
            Assert.Less(creature.GetStatValue("Hitpoints"), hp);
            Assert.Null(Zone.GetEntityCell(trap));
            if (Zone.GetEntityCell(creature) == gate)
                Assert.True(MovementSystem.TryMoveDetailed(creature, Zone, outside.X - gate.X, outside.Y - gate.Y).Moved);
            TestContext.WriteLine("controlled wildlife move: " + creature.BlueprintName + " " + hp + " -> "
                + creature.GetStatValue("Hitpoints") + " HP, original spike damage=" + damage);
        }

        sealed class Run
        {
            public int Steps, Ticks, Damage, HaulTicks;
            public string Goods, TriggerAfter, Words;
        }

        Run Travel(string file, bool followCue)
        {
            Load(file);
            string words = Read();
            bool raised = words.Contains("taut");
            Assert.AreNotEqual(raised, words.Contains("has dropped"), "only a determinate live cue selects the route");
            bool service = followCue ? raised : !raised;
            var result = new Run { Words = words };
            int start = Clock.TickCount;
            var directGate = At(3, 0);
            var beam = Owner(beamId);
            int hp = Actor.GetStatValue("Hitpoints");
            var cache = Owner(cacheId);
            var original = cache.GetPart<ContainerPart>().Contents.ToArray();
            var quantities = original.GroupBy(e => e.BlueprintName).ToDictionary(g => g.Key, g => g.Sum(CountUnits));
            var carried = quantities.Keys.ToDictionary(k => k, Carried);
            int drams = TradeSystem.GetDrams(Actor);
            result.Goods = Stock(cache);
            if (service)
            {
                result.Steps += Walk(At(-4, 0), directGate);
                Haul(beam, HandlingPart.HaulCommand);
                Assert.AreSame(beam, DragSystem.GetDragged(Actor));
                int grip = Clock.TickCount;
                Step(At(-5, 0)); Step(At(-5, -1)); result.Steps += 2;
                result.HaulTicks = Clock.TickCount - grip;
                Haul(beam, HandlingPart.ReleaseCommand);
                Assert.False(DragSystem.IsDragging(Actor));
                Assert.AreSame(At(-5, 0), Zone.GetEntityCell(beam));
                result.Steps += Walk(At(-3, 0), directGate);
                result.Steps += Walk(At(-1, 0), directGate);
                Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            }
            else
            {
                result.Steps += Walk(directGate, At(-3, 0));
                result.Damage = hp - Actor.GetStatValue("Hitpoints");
                Assert.AreSame(At(-3, 0), Zone.GetEntityCell(beam));
                result.Steps += Walk(At(1, 0), At(-3, 0));
            }
            Assert.LessOrEqual(SpatialQuery.Distance(Zone, Actor, cache), 1);
            Assert.True(WorldInteractionSystem.GatherActions(cache, Actor).Any(a => a.Command == "OpenContainer"));
            foreach (var item in original)
            {
                Assert.AreSame(cache, item.GetPart<PhysicsPart>().InInventory);
                Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cache, item), Actor, Zone).Success);
            }
            Pay(); // Native Tab takes every row, then commits one turn for the successful pickup.
            result.Ticks = Clock.TickCount - start;
            Assert.True(cache.GetPart<ContainerPart>().Contents.Count == 0);
            foreach (var q in quantities)
                if (q.Key == "GoldCoin") Assert.AreEqual(drams + 5*q.Value, TradeSystem.GetDrams(Actor));
                else Assert.AreEqual(carried[q.Key] + q.Value, Carried(q.Key));
            Assert.False(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cache, original[0]), Actor, Zone).Success);
            int returnStart = Clock.TickCount;
            Walk(At(1, 3 * side), service ? directGate : At(-3, 0));
            Assert.Greater(Actor.GetStatValue("Hitpoints"), 0);
            result.TriggerAfter = Read();
            StringAssert.Contains(service && raised ? "taut" : "has dropped", result.TriggerAfter);
            string aftermath = Save("aftermath");
            Load(aftermath);
            Assert.AreEqual(result.TriggerAfter, Read());
            Assert.That(Owner(cacheId).GetPart<ContainerPart>().Contents, Is.Empty);
            foreach (var q in quantities)
                if (q.Key != "GoldCoin") Assert.AreEqual(carried[q.Key] + q.Value, Carried(q.Key));
            TestContext.WriteLine("condition=" + (raised ? "armed" : "spent") + " choice=" + (service ? "service" : "front")
                + " paidMoves=" + result.Steps + " haulTicks=" + result.HaulTicks + " throughPickupTicks=" + result.Ticks
                + " originalHit=" + result.Damage + " hpAtReturn=" + Actor.GetStatValue("Hitpoints") + " returnTicks="
                + (Clock.TickCount-returnStart) + " goods={" + result.Goods + "} after=" + result.TriggerAfter);
            if (result.Damage > 0)
            {
                int wounded = Actor.GetStatValue("Hitpoints"), bottles = Carried("HealingTonic"), before = Clock.TickCount;
                var medicine = Pack.Objects.First(e => e.BlueprintName == "HealingTonic");
                Assert.True(Actions(medicine).Any(row => row.Command == "ApplyTonic"));
                Assert.True(Act(medicine, "ApplyTonic")); Pay();
                Assert.Greater(Actor.GetStatValue("Hitpoints"), wounded);
                Assert.AreEqual(bottles - 1, Carried("HealingTonic"));
                TestContext.WriteLine("wrong front recovery: spent one cache HealingTonic, " + wounded + " -> "
                    + Actor.GetStatValue("Hitpoints") + " HP over " + (Clock.TickCount - before) + " additional ticks");
            }
            return result;
        }

        [Test] public void SameSavedForkInBothConditionsTradesTheRealSpikeHitForPaidServiceHaulingAndSameFiniteStock()
        {
            StageWildlife();
            string armed = Save("armed");
            Load(armed);
            WildlifeStepsOnOriginal();
            Assert.False(At(3, 0).Explored);
            string spent = Save("spent");
            var safe = Travel(armed, true);
            var hurt = Travel(armed, false);
            var fast = Travel(spent, true);
            var slow = Travel(spent, false);
            Assert.AreEqual(0, safe.Damage); Assert.Greater(hurt.Damage, 0);
            Assert.AreEqual(0, fast.Damage); Assert.AreEqual(0, slow.Damage);
            Assert.Less(hurt.Ticks, safe.Ticks); Assert.Less(fast.Ticks, slow.Ticks);
            Assert.Greater(slow.HaulTicks, 0); Assert.AreEqual(safe.HaulTicks, slow.HaulTicks);
            foreach (var other in new[] { hurt, fast, slow }) Assert.AreEqual(safe.Goods, other.Goods);
        }

        [Test] public void RememberedWallCannotReportAWildlifeStrikeUntilThePlayerSeesItAgain()
        {
            var fork = Zone.GetEntityCell(Actor);
            var board = Owner(wallId);
            var boardCell = Zone.GetEntityCell(board);
            StringAssert.Contains("taut", Read());
            var away = Enumerable.Range(0, Zone.Width)
                .SelectMany(x => Enumerable.Range(0, Zone.Height).Select(y => Zone.GetCell(x, y)))
                .Where(c => Math.Max(Math.Abs(c.X - boardCell.X), Math.Abs(c.Y - boardCell.Y)) == 10
                    && Zone.CanPlaceFootprint(Actor, c.X, c.Y))
                .OrderBy(c => Math.Abs(c.Y - fork.Y) + Math.Abs(c.X - fork.X)).First();
            Walk(away, At(3, 0));
            Assert.True(boardCell.Explored); Assert.False(boardCell.IsVisible);
            WildlifeStepsOnOriginal();
            Assert.Null(ExamineDocumentBuilder.BuildWorld(board, Zone, boardCell, Actor));
            Load(Save("unseen-strike"));
            board = Owner(wallId); boardCell = Zone.GetEntityCell(board);
            Assert.True(boardCell.Explored); Assert.False(boardCell.IsVisible); Assert.AreEqual("", Read());
            Walk(At(1, 3 * side), At(3, 0));
            StringAssert.Contains("has dropped", Read());
        }

        [Test] public void ActualTimberWedgeKeepsItsOwnReadingAndCostsOnePhysicalUnitAcrossReload()
        {
            Carry("SalvagedTimber"); // Controlled entry material for this negative control only.
            int carried = Carried("SalvagedTimber");
            Walk(At(4, 0), At(3, 0));
            var trap = Owner(trapId);
            Assert.True(WorldInteractionSystem.GatherActions(trap, Actor).Any(a => a.Command == "JamTrap"));
            Assert.True(Act(trap, "JamTrap"), MessageLog.GetLast()); Pay();
            Assert.True(TrapJammingPart.IsJammed(trap));
            Assert.AreEqual(carried - 1, Carried("SalvagedTimber"));
            Walk(At(1, 3 * side), At(3, 0));
            StringAssert.Contains("wedged", Read());
            Load(Save("wedged"));
            StringAssert.Contains("wedged", Read());
            int hp = Actor.GetStatValue("Hitpoints");
            Walk(At(3, 0));
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.True(TrapJammingPart.IsJammed(Owner(trapId)));
        }

        [TestCase("lifted spike")]
        [TestCase("moved spike")]
        [TestCase("new spike")]
        [TestCase("moved wall")]
        [TestCase("replaced wall")]
        public void MissingOrDisplacedOriginalDoesNotReadAsAFiredWicket(string change)
        {
            var board = Owner(wallId);
            var trap = Owner(trapId);
            var gate = At(3, 0);
            StringAssert.Contains("taut", Read());
            if (change == "moved wall")
            {
                var away = At(0, 3 * side);
                Assert.True(Zone.MoveEntity(board, away.X, away.Y));
            }
            else if (change == "replaced wall")
            {
                var wallCell = Zone.GetEntityCell(board);
                Assert.True(Zone.RemoveEntity(board));
                var copy = Factory.CreateEntity("StoneWall");
                Assert.True(Zone.AddEntity(copy, wallCell.X, wallCell.Y));
                Survey();
                Assert.Null(ExamineDocumentBuilder.BuildWorld(board, Zone, wallCell, Actor));
                var doc = ExamineDocumentBuilder.BuildWorld(copy, Zone, wallCell, Actor);
                string plain = doc == null ? "" : string.Join(" ", doc.Sections.Select(x => x.Text));
                Assert.False(plain.Contains("taut") || plain.Contains("has dropped"));
                return;
            }
            else if (change == "moved spike")
            {
                var elsewhere = At(4, 0); Assert.True(Zone.MoveEntity(trap, elsewhere.X, elsewhere.Y));
            }
            else
            {
                Assert.True(Zone.RemoveEntity(trap));
                if (change == "new spike")
                {
                    var replacement = Factory.CreateEntity("SpikeTrap");
                    Assert.AreNotEqual(trapId, replacement.ID);
                    Assert.True(Zone.AddEntity(replacement, gate.X, gate.Y));
                }
            }
            Survey();
            StringAssert.Contains("disconnected", Read());
            Load(Save("lost-owner"));
            StringAssert.Contains("disconnected", Read());
        }

        [Test] public void ASeparateHazardStillHitsAfterTheLinkedWicketHasDropped()
        {
            var gate = At(3, 0);
            var independent = Factory.CreateEntity("PressurePlate");
            Assert.True(Zone.AddEntity(independent, gate.X, gate.Y));
            StringAssert.Contains("taut", Read(), "a separate plate does not move the arm of the original spike");
            Assert.True(Zone.RemoveEntity(independent));
            WildlifeStepsOnOriginal();
            string spent = Read();
            StringAssert.Contains("has dropped", spent);
            var other = Factory.CreateEntity("SpikeTrap");
            var approach = At(4, side);
            Assert.True(Zone.AddEntity(other, approach.X, approach.Y));
            Assert.AreEqual(spent, Read());
            int hp = Actor.GetStatValue("Hitpoints");
            Walk(approach, At(3, 0));
            Assert.AreEqual(other.GetPart<SpikeTrapTriggerPart>().Damage, hp - Actor.GetStatValue("Hitpoints"));
            Assert.Null(Zone.GetEntityCell(other));
            Walk(At(1, 3 * side), At(3, 0));
            Assert.AreEqual(spent, Read());
            var newSpike = Factory.CreateEntity("SpikeTrap");
            Assert.True(Zone.AddEntity(newSpike, gate.X, gate.Y));
            Assert.AreEqual(spent, Read(), "a genuine earlier firing remains witnessed even with new unrelated teeth on the same tile");
            hp = Actor.GetStatValue("Hitpoints"); Walk(gate);
            Assert.AreEqual(newSpike.GetPart<SpikeTrapTriggerPart>().Damage, hp - Actor.GetStatValue("Hitpoints"));
        }

        [Test] public void ALeadingBodyCellTripsTheRealSpikeWhileItsAnchorRemainsOutside()
        {
            var body = new Entity { ID = "wicket-multicell-control", BlueprintName = "BodyProbe" };
            body.SetTag("Creature"); body.AddPart(new PhysicsPart { Takeable = false });
            body.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;" + (-ax) + "," + (-ay) });
            body.Statistics["Hitpoints"] = new Stat { Owner = body, Name = "Hitpoints", BaseValue = 40, Max = 40 };
            var gate = At(3, 0); var start = At(5, 0);
            Assert.True(Zone.AddEntity(body, start.X, start.Y));
            Assert.True(MovementSystem.TryMoveDetailed(body, Zone, -ax, -ay).Moved);
            Assert.AreNotSame(gate, Zone.GetEntityCell(body)); Assert.True(gate.Occupants.Contains(body));
            Assert.Null(Owner(trapId)); Assert.Less(body.GetStatValue("Hitpoints"), 40);
            StringAssert.Contains("has dropped", Read());
        }

        [Test] public void ColdAndRetainedV34YardsKeepBothPhysicalGatesAndTheirUnmarkedWall()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var world = SpreadExplorationPlan.BindForSave(manager, null);
            string wire = world.GetProperty(SpreadExplorationPlan.PropertyKey);
            world.Properties[SpreadExplorationPlan.PropertyKey] = "34" + wire.Substring(wire.IndexOf('|'));
            var restore = typeof(SpreadExplorationPlan).GetMethod("Restore", BindingFlags.NonPublic | BindingFlags.Static);
            typeof(OverworldZoneManager).GetProperty("Exploration").SetValue(manager, restore.Invoke(null, new object[] { manager, world }));
            Zone = manager.GetZone("Overworld.11.10.0");
            Assert.True(Zone.AddEntity(Actor, 10, 10)); manager.SetActiveZone(Zone); SettlementRuntime.ActiveZone = Zone;
            TurnManager.World = world;
            Load(Save("v34-cold"));
            Assert.AreEqual(34, manager.Exploration.Version); Assert.False(manager.CachedZones.ContainsKey(Yard));
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(Yard); manager.SetActiveZone(Zone); SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            string original = FindRole("trap").ID;
            foreach (bool retained in new[] { false, true })
            {
                if (retained) Load(Save("v34-retained"));
                Assert.AreEqual(original, FindRole("trap").ID);
                Assert.NotNull(FindRole("haul-bypass").GetPart<HandlingPart>());
                Assert.True(Zone.GetReadOnlyEntities().Any(e => e.GetProperty(Role) == "broken-wall"));
                Assert.False(Zone.GetReadOnlyEntities().Any(e => e.GetDisplayName().IndexOf("wicket telltale", StringComparison.OrdinalIgnoreCase) >= 0));
            }
        }
    }
}

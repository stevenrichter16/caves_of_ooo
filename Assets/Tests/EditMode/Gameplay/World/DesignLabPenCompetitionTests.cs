using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabPenCompetitionTests : FiftyWorldFixture
    {
        private const string PenZone = "Overworld.12.10.0";
        private const string Seed = "EmberwheatSeed";
        private OverworldZoneManager manager;

        [Test]
        public void SameFrontierMorning_GateOrGleaningOrImmediateGrainChangesTheLaterAvailableStock()
        {
            byte[] morning = GeneratedPenMorning();
            foreach (string choice in new[] { "leave", "open", "harvest" })
            {
                Load(morning);
                string grazerId = Role("pen-grazer").ID;
                string gleanerId = Role("pen-seed-gleaner").ID;
                string rowId = Role("pen-forage").ID;
                var gate = Role("pen-gate");
                var row = Role("pen-forage");

                if (choice == "open") Select(gate, "OpenDoor");
                else if (choice == "harvest") Select(row, "Harvest");
                Round();
                StepAway();
                int due = Gleaner().EarliestTick;
                Assert.Less(Clock.TickCount, due, "All decisions were made before the gleaner was due.");

                // Mid-journey reload while the stock/custody outcome is still
                // unsettled in the leave arm. Both actors resume on the scheduler.
                Load(Save());
                Assert.AreEqual(grazerId, Role("pen-grazer").ID);
                Assert.AreEqual(gleanerId, Role("pen-seed-gleaner").ID);
                Assert.AreEqual(rowId, Role("pen-forage").ID);
                Assert.AreEqual(choice != "open", Role("pen-gate").GetPart<DoorPart>().IsClosed);
                int rounds = 0;
                while (Clock.TickCount < due + 160 && rounds++ < 120) Round();
                Assert.GreaterOrEqual(Clock.TickCount, due + 160, "Bounded real actor turns reach the work window.");

                var grazing = Role("pen-grazer").GetPart<SpreadGrazerPart>();
                var gleaning = Gleaner();
                row = Role("pen-forage");
                Assert.True(row.GetPart<FieldHarvestPart>().Harvested, choice);
                Assert.AreEqual(choice == "open", grazing.Fed, choice);
                Assert.AreEqual(choice == "leave", gleaning.Seeded, choice);
                Assert.False(Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested, choice);
                var target = Zone.GetEntityCell(row);
                Assert.AreEqual(choice == "leave" ? 1 : 0, UnitsAt(target, Seed), choice);
                Assert.AreEqual(choice == "harvest" ? 1 : 0, PackedGrain(), choice);
                TestContext.WriteLine($"arm={choice}, due={due}, outcomeAtTick={Clock.TickCount}, " +
                    $"fed={grazing.Fed}, seedSaved={gleaning.Seeded}, publicSeeds={UnitsAt(target, Seed)}, " +
                    $"grain={PackedGrain()}, reservedSpent={Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested}");

                // Fresh game graph after resolution. Several further, real
                // work turns must never create a second seed or spend the reserve.
                Load(Save());
                for (int repeat = 0; repeat < 6; repeat++) Round();
                row = Role("pen-forage");
                target = Zone.GetEntityCell(row);
                Assert.AreEqual(choice == "leave" ? 1 : 0, UnitsAt(target, Seed));
                Assert.AreEqual(choice == "harvest" ? 1 : 0, PackedGrain());
                Assert.False(Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
                string trace = choice == "leave" ? "threshed" : choice == "open" ? "hoofprints" : "grain has already been gathered";
                string examine = row.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, target, Actor);
                Assert.That(examine, Does.Contain(trace).IgnoreCase, choice);
                if (choice == "leave") PlantPublicSeed(row);
                else if (choice == "harvest")
                {
                    var grain = Pack.Objects.Single(e => e.BlueprintName == "Emberwheat");
                    Select(grain, "Eat");
                    Assert.AreEqual(0, PackedGrain());
                }
            }
        }

        [Test]
        public void DueTimeAloneMakesNoSeed_InterruptedWorkerResumesAndNeverUsesPrivateStock()
        {
            byte[] morning = GeneratedPenMorning();
            foreach (bool owned in new[] { false, true })
            {
                Load(morning);
                var gleaner = Role("pen-seed-gleaner");
                var field = Role("pen-forage");
                var source = Zone.GetEntityCell(field);
                var worker = Gleaner();
                var before = Zone.GetEntityPosition(gleaner);
                if (owned) field.SetTag("Owned");
                // Controlled interruption. The player is already beside the
                // closed gate. Fast passage of time itself receives no AI turns.
                gleaner.GetPart<BrainPart>().InConversation = true;
                Clock.AdvanceClock(worker.EarliestTick - Clock.TickCount + 25);
                Assert.False(field.GetPart<FieldHarvestPart>().Harvested);
                for (int pause = 0; pause < 3; pause++) Round();
                Assert.AreEqual(0, worker.Attempts);
                Assert.AreEqual(before, Zone.GetEntityPosition(gleaner));
                Assert.False(worker.Seeded);
                Assert.Zero(UnitsAt(source, Seed));
                gleaner.GetPart<BrainPart>().InConversation = false;
                for (int first = 0; first < 4 && worker.Attempts == 0 && !worker.Finished; first++) Round();
                if (!owned)
                {
                    Assert.Greater(worker.Attempts, 0);
                    Assert.AreNotEqual(before, Zone.GetEntityPosition(gleaner));
                    Assert.False(field.GetPart<FieldHarvestPart>().Harvested, "A step toward the row cannot publish its seed.");
                }
                var positionAtSave = Zone.GetEntityPosition(gleaner);
                int attemptsAtSave = worker.Attempts;
                Load(Save());
                Assert.AreEqual(positionAtSave, Zone.GetEntityPosition(Role("pen-seed-gleaner")));
                Assert.AreEqual(attemptsAtSave, Gleaner().Attempts);
                for (int follow = 0; follow < 8; follow++) Round();
                var savedField = Role("pen-forage");
                Assert.AreEqual(!owned, Gleaner().Seeded);
                Assert.AreEqual(!owned, savedField.GetPart<FieldHarvestPart>().Harvested);
                Assert.AreEqual(owned ? 0 : 1, UnitsAt(Zone.GetEntityCell(savedField), Seed));
                Assert.False(Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
                TestContext.WriteLine($"private={owned}, pausedAttempts=0, attemptsAtMidSave={attemptsAtSave}, " +
                    $"finalSeeded={Gleaner().Seeded}, reserveAvailable=true");
            }
        }

        private int PackedGrain() => Pack.Objects.Where(e => e.BlueprintName == "Emberwheat")
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        private byte[] GeneratedPenMorning()
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(PenZone);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var gate = Role("pen-gate");
            var gateCell = Zone.GetEntityCell(gate);
            Assert.True(Zone.AddEntity(Actor, gateCell.X + 1, gateCell.Y));
            var grazer = Role("pen-grazer");
            var gleaner = Role("pen-seed-gleaner");
            Assert.True(gate.GetPart<DoorPart>().IsClosed);
            Assert.AreSame(Role("pen-forage"), grazer.GetPart<SpreadGrazerPart>().Food);
            Assert.AreSame(Role("pen-forage"), Gleaner().Row);
            Assert.AreSame(grazer, Gleaner().Grazer);
            Assert.AreSame(Role("pen-reserved-row"), grazer.GetPart<SpreadGrazerPart>().ReservedRow);
            Assert.AreEqual(0, UnitsAt(Zone.GetEntityCell(Role("pen-forage")), Seed));
            // Deliberately compare only the competitors and player. The ground,
            // other residents and goods are generated and unmodified. This is
            // controlled initiative, not an unconstrained live-zone ecology.
            foreach (var owner in new[] { Actor, grazer, gleaner })
            {
                Clock.AddEntity(owner);
                var brain = owner.GetPart<BrainPart>();
                if (brain == null) continue;
                brain.CurrentZone = Zone;
                brain.Rng = new Random(64);
                var at = Zone.GetEntityPosition(owner);
                brain.StartingCellX = at.x;
                brain.StartingCellY = at.y;
            }
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Observe();
            return Save();
        }

        private Entity Role(string value) => Zone.GetReadOnlyEntities()
            .Single(e => e.GetProperty("SecondExploration.Role") == value);

        private PenSeedGleanerPart Gleaner() => Role("pen-seed-gleaner").GetPart<PenSeedGleanerPart>();

        private static int UnitsAt(Cell cell, string blueprint) => cell.Objects
            .Where(e => e.BlueprintName == blueprint).Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        private void PlantPublicSeed(Entity row)
        {
            var cell = Zone.GetEntityCell(row);
            WalkTo(cell);
            var seed = cell.Objects.Single(e => e.BlueprintName == Seed);
            string seedId = seed.ID;
            Assert.True(InventorySystem.Pickup(Actor, seed, Zone));
            Assert.That(Pack.Objects, Does.Contain(seed));
            Select(row, "PrepareFieldBed");
            Select(seed, "PlantSeed");
            Assert.False(Pack.Objects.Any(e => e.ID == seedId));
            var planted = cell.Objects.Single(e => e.BlueprintName == "EmberwheatCrop");
            Assert.AreEqual(0, planted.GetPart<CropPart>().GrowthStage);
            Load(Save());
            Assert.AreEqual(1, Zone.GetCell(cell.X, cell.Y).Objects.Count(e => e.ID == planted.ID));
            Assert.False(Pack.Objects.Any(e => e.ID == seedId));
        }

        private void StepAway()
        {
            var forage = Zone.GetEntityCell(Role("pen-forage"));
            var animal = Zone.GetEntityCell(Role("pen-grazer"));
            var origin = Zone.GetEntityCell(Actor);
            // Stand away from both projected feeding cells. This is an ordinary
            // retreat: remaining next to the animal is itself a threat.
            var retreat = (from y in Enumerable.Range(0, CavesOfOoo.Core.Zone.Height)
                           from x in Enumerable.Range(0, CavesOfOoo.Core.Zone.Width)
                           let cell = Zone.GetCell(x, y)
                           where !cell.BlocksMovement() && Distance(cell, forage) >= 5 && Distance(cell, animal) >= 6
                           orderby Distance(cell, origin), -x, y
                           select cell).First(c => FindPath.Search(Zone, origin.X, origin.Y, c.X, c.Y).Usable);
            WalkTo(retreat);
        }

        private static int Distance(Cell a, Cell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        private void WalkTo(Cell cell)
        {
            var origin = Zone.GetEntityCell(Actor);
            if (origin == cell) return;
            var path = FindPath.Search(Zone, origin.X, origin.Y, cell.X, cell.Y);
            Assert.True(path.Usable, $"Walk from ({origin.X},{origin.Y}) to ({cell.X},{cell.Y}).");
            foreach (var step in path.Steps)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, step.dx, step.dy),
                    $"Player step from {Zone.GetEntityPosition(Actor)} by {step}.");
                Round();
            }
            Assert.AreSame(cell, Zone.GetEntityCell(Actor));
        }

        private void Select(Entity target, string command)
        {
            Observe();
            var row = Actions(target).SingleOrDefault(a => a.Command == command);
            Assert.NotNull(row, target.BlueprintName + " should offer " + command);
            Assert.True(Act(row.Via ?? target, row.Command), command);
        }

        private void Round()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Observe();
        }

        private void Observe()
        {
            var at = Zone.GetEntityPosition(Actor);
            FieldOfView.Compute(Zone, at.x, at.y, 8);
        }

        private byte[] Save()
        {
            using var bytes = new MemoryStream();
            GameSessionState.Capture("pen-competition", "matched-initiative", manager, Clock, Actor, world: TurnManager.World)
                .Save(new SaveWriter(bytes));
            return bytes.ToArray();
        }

        private void Load(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            var restored = GameSessionState.Load(new SaveReader(stream, Factory));
            manager = restored.ZoneManager;
            Zone = manager.ActiveZone;
            SettlementRuntime.ActiveZone = Zone;
            Actor = restored.Player;
            Clock = restored.TurnManager;
            TurnManager.World = restored.World;
            foreach (var owner in Clock.Entities)
            {
                var brain = owner.GetPart<BrainPart>();
                if (brain == null) continue;
                brain.CurrentZone = Zone;
                brain.Rng = new Random(64);
            }
            Observe();
        }
    }
}

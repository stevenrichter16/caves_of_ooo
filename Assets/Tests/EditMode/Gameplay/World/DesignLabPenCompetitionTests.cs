using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
        private string traceArm;
        private int traceRounds;

        private readonly List<(FieldInfo field, object original)> factionState = new List<(FieldInfo, object)>();

        [SetUp]
        public void LoadOrdinaryFactions()
        {
            try
            {
                foreach (string field in new[] { "_factionFeelings", "_registeredFactions", "_factionData" })
                    BorrowRegistry(typeof(FactionManager), field);
                BorrowRegistry(typeof(PlayerReputation), "_reputation");
                string path = Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Factions.json");
                FactionManager.Initialize(File.ReadAllText(path));
                Assert.Less(FactionManager.GetFactionFeeling("Beasts", "Villagers"), 0);
            }
            catch { RestoreRegistries(); throw; }
        }

        private void BorrowRegistry(Type owner, string name)
        {
            var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(field, name);
            factionState.Add((field, field.GetValue(null)));
            field.SetValue(null, Activator.CreateInstance(field.FieldType));
        }

        [TearDown]
        public void RestoreRegistries()
        {
            for (int i = factionState.Count - 1; i >= 0; i--)
                factionState[i].field.SetValue(null, factionState[i].original);
            factionState.Clear();
            traceArm = null;
        }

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

                BeginTrace(choice == "open" ? "open" : null);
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

                TraceGrazer("outcome");
                traceArm = null;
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

        [TestCase(false)]
        [TestCase(true)]
        public void OpeningGateAfterTakingTravellerGrain_UsesTheWorkingPenReservePolicy(bool legacy)
        {
            byte[] morning = GeneratedPenMorning(legacy);
            foreach (bool takeReserve in new[] { false, true })
            {
                Load(morning);
                var reserve = Role("pen-reserved-row");
                var gate = Role("pen-gate");
                var approach = Zone.GetEntityCell(Actor);
                WalkTo(Zone.GetEntityCell(reserve));
                if (takeReserve) Select(reserve, "Harvest");
                Round();
                if (takeReserve)
                {
                    Assert.AreEqual(1, PackedGrain());
                    Select(Pack.Objects.Single(e => e.BlueprintName == "Emberwheat"), "Eat");
                }
                Round();
                Assert.AreEqual(0, PackedGrain());
                WalkTo(approach);
                BeginTrace($"v{(legacy ? 31 : 32)}-took-{takeReserve}");
                Select(gate, "OpenDoor");
                Round();
                Load(Save());
                Assert.True(Role("pen-gate").GetPart<DoorPart>().IsOpen);
                Assert.AreEqual(takeReserve, Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
                StepAway();
                while (Clock.TickCount < 760) Round();
                TraceGrazer("outcome");
                traceArm = null;
                var grazing = Role("pen-grazer").GetPart<SpreadGrazerPart>();
                var food = Role("pen-forage");
                TestContext.WriteLine($"manifest={(legacy ? 31 : 32)}, travellerGrainEaten={takeReserve}, "
                    + $"fed={grazing.Fed}, sharedHeadsSpent={food.GetPart<FieldHarvestPart>().Harvested}, "
                    + $"gleaned={(!legacy && Gleaner().Seeded)}, tick={Clock.TickCount}");
                Assert.AreEqual(!legacy || !takeReserve, grazing.Fed,
                    "The new working pen promises each person the southern row independently of the grazer's meal.");
                Assert.AreEqual(grazing.Fed, food.GetPart<FieldHarvestPart>().Harvested);
                Assert.AreEqual(0, UnitsAt(Zone.GetEntityCell(food), Seed));
                Assert.AreEqual(takeReserve, Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
                if (!legacy) Assert.False(Gleaner().Seeded);
            }
        }

        [Test]
        public void ReplacingTheTravellerRowKeepsTheGrazerFromAClaimAgainstAnotherPhysicalOwner()
        {
            Load(GeneratedPenMorning());
            var old = Role("pen-reserved-row");
            var landing = Zone.GetEntityCell(old);
            Assert.True(Zone.RemoveEntity(old));
            var foreign = Factory.CreateEntity("RipeCropRow");
            Assert.True(Zone.AddEntity(foreign, landing.X, landing.Y));
            Select(Role("pen-gate"), "OpenDoor");
            Round();
            StepAway();
            Load(Save());
            while (Clock.TickCount < 760) Round();
            var grazing = Role("pen-grazer").GetPart<SpreadGrazerPart>();
            Assert.AreEqual(old.ID, grazing.ReservedRow.ID);
            Assert.AreNotEqual(foreign.ID, grazing.ReservedRow.ID);
            Assert.IsNull(Zone.GetEntityCell(grazing.ReservedRow));
            Assert.False(grazing.Fed);
            var replacement = Zone.GetCell(landing.X, landing.Y).Objects.Single(e => e.ID == foreign.ID);
            Assert.False(replacement.GetPart<FieldHarvestPart>().Harvested);
        }

        [Test]
        public void OpeningOnlyAfterTheGleanerReachesTheStandingHeadsLetsTheGleanerFinishFirst()
        {
            Load(GeneratedPenMorning());
            var gleaner = Role("pen-seed-gleaner");
            var forage = Role("pen-forage");
            int due = Gleaner().EarliestTick;
            while (Distance(Zone.GetEntityCell(gleaner), Zone.GetEntityCell(forage)) > 1 && Clock.TickCount < due + 140)
                Round();
            Assert.LessOrEqual(Distance(Zone.GetEntityCell(gleaner), Zone.GetEntityCell(forage)), 1);
            Assert.False(forage.GetPart<FieldHarvestPart>().Harvested);
            Load(Save());
            Select(Role("pen-gate"), "OpenDoor");
            int opened = Clock.TickCount;
            Round();
            StepAway();
            for (int pass = 0; pass < 10; pass++) Round();
            var grazer = Role("pen-grazer").GetPart<SpreadGrazerPart>();
            var bed = Zone.GetEntityCell(Role("pen-forage"));
            TestContext.WriteLine($"arm=late-open, gateOpenedAt={opened}, due={due}, fed={grazer.Fed}, " +
                $"gleaned={Gleaner().Seeded}, seeds={UnitsAt(bed, Seed)}");
            Assert.False(grazer.Fed);
            Assert.True(Gleaner().Seeded);
            Assert.AreEqual(1, UnitsAt(bed, Seed));
            Assert.False(Role("pen-reserved-row").GetPart<FieldHarvestPart>().Harvested);
            // The intended feeding window has passed. Read what the worker did,
            // then use the seed instead of waiting for the animal to feed.
            var row = Role("pen-forage");
            WalkTo(bed);
            Assert.That(row.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, bed, Actor),
                Does.Contain("threshed").IgnoreCase);
            PlantPublicSeed(row);
        }

        private int PackedGrain() => Pack.Objects.Where(e => e.BlueprintName == "Emberwheat")
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        private byte[] GeneratedPenMorning(bool legacy = false)
        {
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            if (legacy)
            {
                var savedWorld = SpreadExplorationPlan.BindForSave(manager, null);
                string manifest = savedWorld.Properties[SpreadExplorationPlan.PropertyKey];
                savedWorld.Properties[SpreadExplorationPlan.PropertyKey] = "31" + manifest.Substring(manifest.IndexOf('|'));
                var restore = typeof(SpreadExplorationPlan).GetMethod("Restore",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                typeof(OverworldZoneManager).GetProperty("Exploration").SetValue(manager,
                    restore.Invoke(null, new object[] { manager, savedWorld }));
                Assert.AreEqual(31, manager.Exploration.Version);
            }
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(PenZone);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var gate = Role("pen-gate");
            var gateCell = Zone.GetEntityCell(gate);
            Assert.True(Zone.AddEntity(Actor, gateCell.X + 1, gateCell.Y));
            var grazer = Role("pen-grazer");
            var gleaner = Zone.GetReadOnlyEntities().SingleOrDefault(e => e.GetProperty("SecondExploration.Role") == "pen-seed-gleaner");
            Assert.AreEqual(legacy, gleaner == null);
            Assert.True(gate.GetPart<DoorPart>().IsClosed);
            Assert.AreSame(Role("pen-forage"), grazer.GetPart<SpreadGrazerPart>().Food);
            if (!legacy)
            {
                Assert.AreSame(Role("pen-forage"), Gleaner().Row);
                Assert.AreSame(grazer, Gleaner().Grazer);
                Assert.False(BrainPart.ArePartyAligned(grazer, gleaner));
                Assert.True(FactionManager.IsHostile(grazer, gleaner),
                    "The authored grazer fears nearby villagers, including this actual worker.");
            }
            Assert.AreSame(Role("pen-reserved-row"), grazer.GetPart<SpreadGrazerPart>().ReservedRow);
            Assert.AreEqual(0, UnitsAt(Zone.GetEntityCell(Role("pen-forage")), Seed));
            // Deliberately compare only the competitors and player. The ground,
            // other residents and goods are generated and unmodified. This is
            // controlled initiative, not an unconstrained live-zone ecology.
            foreach (var owner in new[] { Actor, grazer, gleaner }.Where(owner => owner != null))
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
            for (int stepCount = 0; stepCount < 40 && Zone.GetEntityCell(Actor) != cell; stepCount++)
            {
                // Other actors can enter the planned walk between paid turns.
                var origin = Zone.GetEntityCell(Actor);
                var path = FindPath.Search(Zone, origin.X, origin.Y, cell.X, cell.Y, actor: Actor);
                Assert.True(path.Usable && path.Steps.Count > 0, $"Walk from ({origin.X},{origin.Y}) to ({cell.X},{cell.Y}).");
                var step = path.Steps[0];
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
            if (traceArm != null && (++traceRounds <= 12 || (Clock.TickCount >= 580 && Clock.TickCount < 635)))
                TraceGrazer("round");
        }

        private void BeginTrace(string arm)
        {
            traceArm = arm;
            traceRounds = 0;
            if (arm != null) TraceGrazer("before-open");
        }

        // Snapshot only. The fallback path in TryApproachWithPathfinding ignores
        // occupants when planning, then validates the actual step. Record both
        // plans and the real occupants so an impassable first step is visible.
        private void TraceGrazer(string phase)
        {
            if (traceArm == null) return;
            var animal = Role("pen-grazer");
            var graze = animal.GetPart<SpreadGrazerPart>();
            var here = Zone.GetEntityCell(animal);
            var food = Zone.GetEntityCell(graze.Food);
            var reserve = Zone.GetEntityCell(graze.ReservedRow);
            var gate = Role("pen-gate");
            var gleaner = Zone.GetReadOnlyEntities().FirstOrDefault(e => e.HasPart<PenSeedGleanerPart>());
            var brain = animal.GetPart<BrainPart>();
            string Route(bool ignoreCreatures)
            {
                var path = FindPath.Search(Zone, here.X, here.Y, food.X, food.Y, ignoreCreatures: ignoreCreatures, actor: animal);
                if (!path.Usable) return "none";
                int x = here.X, y = here.Y;
                return string.Join("/", path.Steps.Take(8).Select(step => {
                    x += step.dx; y += step.dy;
                    return x + "," + y;
                }));
            }
            var creatures = Zone.GetEntitiesWithTag("Creature").Where(e => e != animal && Zone.GetEntityCell(e) != null
                && Distance(here, Zone.GetEntityCell(e)) <= 5).Select(e =>
            {
                var c = Zone.GetEntityCell(e);
                bool hostile = FactionManager.IsHostile(animal, e);
                bool threat = e.GetStatValue("Hitpoints", 0) > 0 && !BrainPart.ArePartyAligned(animal, e)
                    && (e.HasTag("Player") || hostile) && Distance(here, c) <= 3
                    && AIHelpers.HasLineOfSight(Zone, here.X, here.Y, c.X, c.Y);
                return e.BlueprintName + "@" + (c.X,c.Y) + ":hostile=" + hostile + ":threat=" + threat;
            });
            var blockers = (from y in Enumerable.Range(Math.Max(0, here.Y - 1), 3)
                            from x in Enumerable.Range(Math.Max(0, here.X - 1), 3)
                            let cell = Zone.GetCell(x, y)
                            where cell != null && cell.BlocksMovement()
                            select (x,y) + "=" + string.Join("+", cell.Occupants.Where(e =>
                                e.HasTag("Creature") || e.HasTag("Solid") || e.GetPart<PhysicsPart>()?.Solid == true)
                                .Select(e => e.BlueprintName)));
            string keeper = gleaner == null ? "none" : Zone.GetEntityPosition(gleaner).ToString();
            bool keeperHostile = gleaner != null && FactionManager.IsHostile(animal, gleaner);
            TestContext.WriteLine($"PEN_PATH {traceArm} {phase} tick={Clock.TickCount} animal={Zone.GetEntityPosition(animal)} " +
                $"player={Zone.GetEntityPosition(Actor)} gate={Zone.GetEntityPosition(gate)}/{gate.GetPart<DoorPart>().IsOpen} " +
                $"food={(food.X,food.Y)}/{graze.Food.GetPart<FieldHarvestPart>().Harvested} " +
                $"reserve={(reserve.X,reserve.Y)}/{graze.ReservedRow.GetPart<FieldHarvestPart>().Harvested} keeper={keeper} keeperHostile={keeperHostile} " +
                $"attempts={graze.ApproachAttempts} fed={graze.Fed} goal={brain.PeekGoal()?.GetType().Name} state={brain.CurrentState} " +
                $"target={brain.Target?.BlueprintName} party={brain.PartyLeader?.BlueprintName} energy={Clock.GetEnergy(animal)} " +
                $"fallbackPath={Route(true)} respectingOccupants={Route(false)} nearby=[{string.Join(";", creatures)}] " +
                $"blocked=[{string.Join(";", blockers)}]");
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

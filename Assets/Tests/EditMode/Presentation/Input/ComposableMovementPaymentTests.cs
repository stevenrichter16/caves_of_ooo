using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>One movement input cannot pay again after its scheduled NPC response.</summary>
    public sealed class ComposableMovementPaymentTests : ShortcutFixture
    {
        sealed class AttackProbe : Part
        {
            public int Attempts;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMeleeAttack") Attempts++;
                return true;
            }
        }

        sealed class ScheduledStun : Part
        {
            public Entity Victim;
            public Zone Zone;
            public bool Enabled, Applied, AppliedOnNpcTurn;
            public int Turns;
            public StunnedEffect Stun;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "TakeTurn") return true;
                Turns++;
                if (!Enabled || Turns != 1) return true;
                AppliedOnNpcTurn = TurnManager.Active.CurrentActor == ParentEntity;
                Stun = new StunnedEffect(3, saveTarget: 0, rng: new Random(64));
                Applied = Victim.ApplyEffect(Stun, ParentEntity, Zone);
                return true;
            }
        }

        InputHandler Prepare(bool stun, out ScheduledStun response)
        {
            Player.GetStat("Speed").BaseValue = 100;
            var witness = new Entity { ID = "scheduled-stun-witness", BlueprintName = "ScheduledStunWitness" };
            response = new ScheduledStun { Victim = Player, Zone = Zone, Enabled = stun };
            witness.AddPart(response);
            Assert.True(Zone.AddEntity(witness, 14, 10));
            var turns = new TurnManager();
            turns.RestoreSavedState(17, true, Player, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Player, Energy = TurnManager.ActionThreshold },
                new TurnManager.SavedTurnEntry { Entity = witness, Energy = TurnManager.ActionThreshold }
            });
            var input = Component<InputHandler>();
            input.PlayerEntity = Player; input.CurrentZone = Zone; input.TurnManager = turns;
            Set(input, "_combatRng", new ComposableBladeTests.Rolls());
            Diag.SetChannel("turn", true);
            return input;
        }

        [TestCase("melee", false)] [TestCase("melee", true)]
        [TestCase("structure", false)] [TestCase("structure", true)]
        [TestCase("move", false)] [TestCase("move", true)]
        public void PaidMovementBranchCannotSpendAgainWhenScheduledNpcStunsPlayer(string branch, bool stun)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            Entity target = null;
            if (branch == "melee")
            {
                target = Item("Creature"); target.GetPart<PhysicsPart>().Solid = true;
                target.GetStat("Hitpoints").BaseValue = target.GetStat("Hitpoints").Max = 1000;
                target.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
                Assert.True(FactionManager.IsHostile(Player, target));
                Assert.True(Zone.AddEntity(target, 11, 10));
            }
            else if (branch == "structure")
            {
                target = new Entity { ID = "breakable-obstruction", BlueprintName = "BreakableObstruction" };
                target.AddPart(new PhysicsPart { Solid = true });
                target.AddPart(new DestructiblePart { HP = 1000, MaxHP = 1000, Hardness = 0 });
                Assert.True(Zone.AddEntity(target, 11, 10));
            }
            var input = Prepare(stun, out var response);
            Assert.False(Player.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true, "The chosen action starts legally.");
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);

            Call(input, "ExecuteMovementStep", 1, 0);

            Assert.AreEqual(branch == "move" ? (11, 10) : (10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(branch == "melee" ? 1 : 0, probe.Attempts, "Actual hostile bump entered melee exactly once.");
            if (branch == "structure") Assert.Less(target.GetPart<DestructiblePart>().HP, 1000, "Actual bump damaged the structure.");
            Assert.AreEqual(stun, response.Applied);
            if (stun)
            {
                Assert.True(response.AppliedOnNpcTurn, "Stun arrived inside the real NPC scheduling window.");
                Assert.AreSame(response.Stun, Player.GetEffect<StunnedEffect>());
                Assert.AreEqual(2, response.Stun.Duration, "Only the scheduler's one blocked Begin/End may thaw the new stun.");
            }
            int completions = stun ? 2 : 1;
            Assert.AreEqual(completions, response.Turns, "No additional NPC round from a second input payment.");
            Assert.AreEqual(completions * 10, input.TurnManager.TickCount - tick);
            Assert.AreEqual(energy - completions * TurnManager.ActionThreshold
                + (input.TurnManager.TickCount - tick) * 100, input.TurnManager.GetEnergy(Player));
            var boundaries = Diag.Snapshot(Diag.BufferCapacity)
                .Where(e => e.Category == "turn" && e.ActorId == Player.ID && (e.Kind == "Begin" || e.Kind == "End"))
                .Select(e => e.Kind).ToArray();
            CollectionAssert.AreEqual(stun ? new[] { "End", "Begin", "End" } : new[] { "End", "Begin" }, boundaries,
                "After the original action and a genuine blocked turn, no unbegun End is allowed.");
            Assert.True(input.TurnManager.WaitingForInput);
            Assert.AreSame(Player, input.TurnManager.CurrentActor);
        }

        Entity PlaceOpponent(int dx, int dy, bool hostile = true)
        {
            var target = Item("Creature");
            target.GetPart<PhysicsPart>().Solid = true;
            target.GetStat("Hitpoints").BaseValue = target.GetStat("Hitpoints").Max = 1000;
            if (hostile) target.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            var cell = Zone.GetCell(10 + dx, 10 + dy);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Zone.AddEntity(target, cell.X, cell.Y));
            Assert.AreEqual(hostile, FactionManager.IsHostile(Player, target));
            return target;
        }

        [TestCase(1,0)] [TestCase(-1,0)] [TestCase(0,1)] [TestCase(0,-1)]
        [TestCase(1,1)] [TestCase(-1,1)] [TestCase(1,-1)] [TestCase(-1,-1)]
        public void RootDeniesRetreatButAllowsOneAdjacentResponse(int dx, int dy)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = PlaceOpponent(dx, dy);
            var input = Prepare(false, out var response);
            var hold = new RootedEffect(3);
            Assert.True(Player.ApplyEffect(hold, null, Zone));
            hold.JustApplied = false;
            int tick = input.TurnManager.TickCount;
            Call(input, "ExecuteMovementStep", -dx, -dy);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(3, hold.Duration);
            Assert.AreEqual(0, response.Turns);
            Call(input, "ExecuteMovementStep", dx, dy);
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual(1, response.Turns);
            Assert.AreEqual(tick + 10, input.TurnManager.TickCount);
            Assert.AreEqual(TurnManager.ActionThreshold, input.TurnManager.GetEnergy(Player));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(2, hold.Duration);
            Assert.True(Zone.GetCell(10 + dx, 10 + dy).Objects.Contains(opponent));
        }

        [TestCase(true)] [TestCase(false)]
        public void HeldContactDependsOnTheVisibleEdgeOfALargeOpponent(bool edgeVisible)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = Item("Creature");
            opponent.GetPart<PhysicsPart>().Solid = true;
            opponent.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            opponent.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            opponent.GetStat("Hitpoints").BaseValue = opponent.GetStat("Hitpoints").Max = 1000;
            Assert.True(Zone.AddEntity(opponent, 8, 10));
            Assert.True(Zone.GetCell(9, 10).Occupants.Contains(opponent));
            var input = Prepare(false, out var response);
            Zone.GetCell(8, 10).Explored = Zone.GetCell(9, 10).Explored = true;
            Zone.GetCell(8, 10).IsVisible = !edgeVisible;
            Zone.GetCell(9, 10).IsVisible = edgeVisible;
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Call(input, "ExecuteMovementStep", -1, 0);
            Assert.AreEqual(edgeVisible ? 1 : 0, probe.Attempts);
            Assert.AreEqual(edgeVisible ? 1 : 0, response.Turns);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual((8, 10), Zone.GetEntityPosition(opponent));
        }

        [TestCase(false)] [TestCase(true)]
        public void AttackingInPlaceDoesNotAttemptToEscapeAGrip(bool rootedToo)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var opponent = PlaceOpponent(1, 0);
            var input = Prepare(false, out var response);
            var grip = new GrappledEffect(opponent, 0);
            Assert.True(Player.ApplyEffect(grip, opponent, Zone));
            if (rootedToo) Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual(-1, grip.LastAttemptTick, "Stationary combat must not use a movement roll.");
            Assert.False(grip.Broken);
            Assert.AreEqual(1, probe.Attempts);
            Assert.AreEqual(1, response.Turns);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
        }

        [TestCase("wall")] [TestCase("unseen")] [TestCase("hidden")]
        [TestCase("dead")] [TestCase("unexplored")] [TestCase("neutral")]
        [TestCase("departed")] [TestCase("nonblocking")] [TestCase("remote")]
        public void RootedInputCannotFindAFreeTargetOrActThroughAnObstruction(string kind)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            var wall = new Entity { ID = "front" };
            if (kind == "wall")
            {
                wall.AddPart(new PhysicsPart { Solid = true });
                wall.AddPart(new DestructiblePart { HP = 100, MaxHP = 100 });
                Assert.True(Zone.AddEntity(wall, 11, 10));
            }
            int dx = kind == "remote" ? 2 : 1;
            var other = PlaceOpponent(dx, 0, kind != "neutral");
            var input = Prepare(false, out var response);
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            if (kind == "unseen") Zone.GetCell(11, 10).IsVisible = false;
            if (kind == "hidden") other.GetPart<RenderPart>().Visible = false;
            if (kind == "unexplored") Zone.GetCell(11, 10).Explored = false;
            if (kind == "dead") other.GetStat("Hitpoints").BaseValue = 0;
            if (kind == "departed") Zone.RemoveEntity(other);
            if (kind == "nonblocking") other.GetPart<PhysicsPart>().Solid = false;
            int tick = input.TurnManager.TickCount;
            Call(input, "ExecuteMovementStep", dx, 0);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual(0, response.Turns);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            if (kind == "wall") Assert.AreEqual(100, wall.GetPart<DestructiblePart>().HP);
        }

        [TestCase("stun")] [TestCase("frozen")] [TestCase("paralysis")]
        [TestCase("hibernating")] [TestCase("sleep")]
        public void AFullActionBlockStillWinsWhileRooted(string kind)
        {
            var probe = new AttackProbe(); Player.AddPart(probe);
            PlaceOpponent(1, 0);
            var input = Prepare(false, out var response);
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Effect block = kind switch
            {
                "stun" => new StunnedEffect(1),
                "frozen" => new FrozenEffect(0.08f),
                "paralysis" => new ParalyzedEffect(1),
                "hibernating" => new HibernatingEffect(1),
                _ => new AsleepByGasEffect(1)
            };
            Assert.True(Player.ApplyEffect(block, null, Zone));
            block.JustApplied = false;
            Assert.True(Player.GetPart<StatusEffectsPart>().IsActionBlocked());
            MessageLog.Clear();
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual(0, probe.Attempts);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(1, response.Turns, "The existing blocked turn still advances.");
            Assert.False(MessageLog.GetRecent(12).Any(s => s.Contains("adjacent foe")));
        }

        [Test]
        public void UnbreakableObstructionWithoutStatusRemainsFree()
        {
            var wall = new Entity { ID = "unbreakable-obstruction" };
            wall.AddPart(new PhysicsPart { Solid = true }); Assert.True(Zone.AddEntity(wall, 11, 10));
            var input = Prepare(true, out var response);
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(tick, input.TurnManager.TickCount); Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
            Assert.AreEqual(0, response.Turns); Assert.False(response.Applied);
        }

        static Effect LockFor(string kind)
        {
            switch (kind)
            {
                case "frozen": return new FrozenEffect(1);
                case "stun": return new StunnedEffect(5);
                case "paralysis": return new ParalyzedEffect(5);
                case "hibernation": return new HibernatingEffect(5);
                case "gas": return new AsleepByGasEffect(5);
                case "lacquer": return new LiquidCoveredEffect("held-breath-lacquer", 30);
                default: throw new ArgumentException(kind);
            }
        }

        string[] PlayerEvents() => Diag.Snapshot(Diag.BufferCapacity)
            .Where(e => e.Category == "turn" && e.ActorId == Player.ID)
            .Select(e => e.Kind).ToArray();

        [TestCase("frozen")] [TestCase("paralysis")] [TestCase("stun")]
        [TestCase("gas")] [TestCase("hibernation")] [TestCase("lacquer")]
        public void LockStep_WaitAndStepEachResolveOneFreshBlockedOpportunity(string kind)
        {
            try
            {
                if (kind == "lacquer")
                    LiquidRegistry.Initialize(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                        "Resources/Content/Data/LiquidDefinitions/held-breath-lacquer.json")));
                var input = Prepare(false, out var witness);
                var turns = input.TurnManager;
                Assert.True(Player.ApplyEffect(LockFor(kind), Player, Zone));
                // An already committed action acquired the lock. Its own End is still owed.
                Call(input, "EndTurnAndProcess");
                Assert.AreEqual(37, turns.TickCount);
                Assert.AreEqual(2, witness.Turns);
                for (int i = 0; i < 3; i++)
                {
                    Assert.True(Player.GetPart<StatusEffectsPart>().IsActionBlocked());
                    int previous = PlayerEvents().Length;
                    if (i == 0) Call(input, "ExecuteMovementStep", 1, 0);
                    else
                    {
                        Set(input, "_lastWaitTime", -999f);
                        var key = i == 1 ? UnityEngine.InputSystem.Key.Period : UnityEngine.InputSystem.Key.Numpad5;
                        Press(key, () => Call(input, "Update"));
                    }
                    Assert.AreEqual(47 + 10 * i, turns.TickCount);
                    Assert.AreEqual(3 + i, witness.Turns);
                    Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
                    Assert.AreEqual(TurnManager.ActionThreshold, turns.GetEnergy(Player));
                    CollectionAssert.AreEqual(new[] { "Begin", "ActionBlocked", "End" }, PlayerEvents().Skip(previous));
                }
            }
            finally { if (kind == "lacquer") LiquidRegistry.ResetForTests(); }
        }

        [TestCase("map")]
        [TestCase("stairs")]
        [TestCase("local")]
        [TestCase("auto")]
        public void LockStep_BlockedClimbCannotLeaveTheEncounter(string entry)
        {
            using var save = new HotbarSaveFixture(false, false);
            Zone.ZoneID = "Overworld.10.10.0";
            var input = Prepare(false, out var witness);
            var turns = input.TurnManager;
            var manager = input.ZoneManager = new ZoneManager(Factory, 12345);
            manager.SetActiveZone(Zone);
            var map = new Zone(WorldMap.WorldMapZoneID);
            manager.CachedZones[map.ZoneID] = map;
            var lower = new Zone(WorldMap.GetZoneBelow(Zone.ZoneID));
            manager.CachedZones[lower.ZoneID] = lower;
            if (entry != "map")
            {
                var stair = new Entity { ID = "occupied stairs" };
                stair.AddPart(new StairsDownPart());
                stair.SetTag("StairsDown");
                Assert.True(Zone.AddEntity(stair, 10, 10));
                var landing = new Entity { ID = "return stairs" };
                landing.AddPart(new StairsUpPart());
                landing.SetTag("StairsUp");
                Assert.True(lower.AddEntity(landing, 10, 10));
            }
            Assert.True(Player.ApplyEffect(new FrozenEffect(1), Player, Zone));
            Call(input, "EndTurnAndProcess");
            Assert.AreEqual(37, turns.TickCount);
            int before = PlayerEvents().Length;
            if (entry == "auto")
            {
                // The previous step has just reached the stairs. The walk must
                // stop without spending another turn or issuing the climb.
                Set(input, "_stairPath", new List<(int, int)> { (1, 0) });
                Set(input, "_stairStep", 1);
                Set(input, "_stairGoingDown", true);
                Assert.False((bool)Call(input, "StepStairTravel"));
            }
            else if (entry == "local")
                Call(input, "TravelFromStairs", true, Zone.GetEntityCell(Player));
            else
                Call(input, "TryUseStairs", entry == "stairs");

            Assert.AreSame(Zone, input.CurrentZone);
            Assert.AreSame(Zone, manager.ActiveZone);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.IsNull(map.GetEntityCell(Player));
            Assert.IsNull(Get(input, "_stairPath"));
            Assert.AreEqual(entry == "auto" ? 37 : 47, turns.TickCount);
            Assert.AreEqual(entry == "auto" ? 2 : 3, witness.Turns);
            CollectionAssert.AreEqual(entry == "auto" ? Array.Empty<string>() :
                new[] { "Begin", "ActionBlocked", "End" }, PlayerEvents().Skip(before));
            Assert.True(Player.HasEffect<FrozenEffect>());

            // An ordinary fresh request must still work after natural recovery.
            for (int i = 0; i < 12 && Player.HasEffect<FrozenEffect>(); i++)
                Call(input, "WaitOneTurn");
            Assert.False(Player.HasEffect<FrozenEffect>());
            Assert.AreSame(Zone, input.CurrentZone);
            Call(input, "TryUseStairs", entry != "map");
            Assert.AreSame(entry == "map" ? map : lower, input.CurrentZone);
        }

        [Test]
        public void LockStep_WakingOnPoisonDoesNotAgeTheGroundOrReplayTheStep()
        {
            var input = Prepare(false, out var witness);
            Assert.True(Player.ApplyEffect(new AsleepByGasEffect(5), Player, Zone));
            Call(input, "EndTurnAndProcess");
            Assert.True(Player.GetPart<StatusEffectsPart>().IsActionBlocked());
            Assert.True(Player.ApplyEffect(new PoisonedEffect(3, "1d1"), null, Zone));
            int hp = Player.GetStatValue("Hitpoints");
            int before = PlayerEvents().Length;
            Zone.TileState.WriteCoating(8, 9, "oil", 7);
            Call(input, "ExecuteMovementStep", 0, 1);
            CollectionAssert.AreEqual(new[] { "Begin" }, PlayerEvents().Skip(before));
            Assert.AreEqual(hp - 1, Player.GetStatValue("Hitpoints"));
            Assert.False(Player.HasEffect<AsleepByGasEffect>());
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(2, witness.Turns);
            Assert.AreEqual(37, input.TurnManager.TickCount);
            Assert.AreEqual(7, Zone.TileState.CoatingTurns(8, 9, "oil"));
            Call(input, "ExecuteMovementStep", 0, 1);
            Assert.AreEqual((10, 11), Zone.GetEntityPosition(Player));
            Assert.AreEqual(6, Zone.TileState.CoatingTurns(8, 9, "oil"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LockStep_ContinueDistinguishesAnOpenActionFromASettledBlock(bool settled)
        {
            var zone = new Zone("Overworld.10.10.0");
            var hero = Item("Player");
            hero.SetTag("Player");
            hero.GetStat("Speed").BaseValue = 100;
            Assert.True(zone.AddEntity(hero, 10, 10));
            var manager = new OverworldZoneManager(null, 12345);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { zone.ZoneID, zone } },
                zone.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            var turns = new TurnManager();
            turns.RestoreSavedState(0, true, hero, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = hero, Energy = TurnManager.ActionThreshold }
            });
            Assert.True(hero.ApplyEffect(new StunnedEffect(5), hero, zone));
            if (settled)
            {
                turns.EndTurn(hero, zone);
                turns.ProcessUntilPlayerTurn();
            }

            using var stream = new System.IO.MemoryStream();
            GameSessionState.Capture("lock", "test", manager, turns, hero).Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, null));
            var input = Component<InputHandler>();
            input.PlayerEntity = loaded.Player;
            input.CurrentZone = loaded.ZoneManager.ActiveZone;
            input.TurnManager = loaded.TurnManager;
            int tick = loaded.TurnManager.TickCount;
            Call(input, "WaitOneTurn");
            Assert.AreEqual(settled ? 10 : 20, loaded.TurnManager.TickCount - tick);
            Assert.AreEqual(settled ? 3 : 4, loaded.Player.GetEffect<StunnedEffect>().Duration);
            Assert.True(loaded.TurnManager.WaitingForInput);
        }

        [Test]
        public void LockStep_ThawStartsTheFirstLegalTurnBeforeANewMove()
        {
            var input = Prepare(true, out var witness);
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual(2, witness.Stun.Duration);
            Call(input, "ExecuteMovementStep", 0, 1);
            Assert.AreEqual(1, witness.Stun.Duration);
            int previous = PlayerEvents().Length;
            Call(input, "ExecuteMovementStep", 0, 1);
            CollectionAssert.AreEqual(new[] { "Begin", "ActionBlocked", "End", "Begin" }, PlayerEvents().Skip(previous));
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(Player), "Never replay the blocked step on recovery.");
            Assert.False(Player.HasEffect<StunnedEffect>());
            Call(input, "ExecuteMovementStep", 0, 1);
            Assert.AreEqual((11, 11), Zone.GetEntityPosition(Player));
            Assert.AreEqual(5, witness.Turns);
        }

        [TestCase(50, 20)] [TestCase(100, 10)] [TestCase(200, 5)]
        public void LockStep_RespectsSpeedAndPreservesThePaidSelfHelpBoundary(int speed, int elapsed)
        {
            var input = Prepare(true, out var witness);
            Call(input, "ExecuteMovementStep", 1, 0);
            Player.GetStat("Speed").BaseValue = speed;
            var turns = input.TurnManager;
            int before = turns.TickCount;
            Call(input, "ExecuteMovementStep", -1, 0);
            Assert.AreEqual(elapsed, turns.TickCount - before);
            Assert.AreEqual(1, witness.Stun.Duration);
            Assert.True(Player.GetPart<StatusEffectsPart>().RemoveEffect(witness.Stun));
            before = turns.TickCount;
            Call(input, "EndTurnAndProcess");
            Assert.AreEqual(elapsed, turns.TickCount - before, "A successful treatment still costs a turn.");
            Assert.True(turns.WaitingForInput);
        }

        [Test]
        public void AlreadyBlockedMovementStillPaysItsThawTurn()
        {
            var input = Prepare(false, out var response);
            var stun = new StunnedEffect(1, saveTarget: 0, rng: new Random(64));
            Assert.True(Player.ApplyEffect(stun, Player, Zone));
            stun.JustApplied = false; // Represents the existing effect at the yielded input boundary.
            int tick = input.TurnManager.TickCount;
            Call(input, "ExecuteMovementStep", 1, 0);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.False(Player.HasEffect<StunnedEffect>(), "Refused movement must retain the existing paid thaw behavior.");
            Assert.AreEqual(1, response.Turns); Assert.AreEqual(10, input.TurnManager.TickCount - tick);
            Assert.AreEqual(TurnManager.ActionThreshold, input.TurnManager.GetEnergy(Player));
        }
    }
}

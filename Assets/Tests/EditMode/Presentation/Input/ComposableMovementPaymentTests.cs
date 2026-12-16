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

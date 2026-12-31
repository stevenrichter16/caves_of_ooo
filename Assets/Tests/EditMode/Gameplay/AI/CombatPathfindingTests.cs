using System;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Tier 2c tests: verifies navigation to known waypoints using A* fallback
    /// around walls, plus KillGoal's approach to an openly visible target.
    /// </summary>
    [TestFixture]
    public class CombatPathfindingTests
    {
        [SetUp]
        public void Setup()
        {
            FactionManager.Initialize();
            MessageLog.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PursuitMatchesFilteredSearchAcrossWetGroundAndAfterDoorChanges(bool vegetation)
        {
            using var liquids=new ShippedLiquidScope();
            var zone=new Zone("Pursuit");
            var actor=CreateCreature(null);
            var target=CreateCreature(null);
            if (vegetation) actor.SetTag("Vegetation");
            Assert.True(zone.AddEntity(actor,3,12));
            Assert.True(zone.AddEntity(target,37,12));
            var door=new DoorPart();
            var gate=new Entity();
            gate.AddPart(door);
            Assert.True(zone.AddEntity(gate,21,12));
            for (int y=0;y<Zone.Height;y++)
                if (y!=4 && y!=12 && y!=19) PlaceWall(zone,21,y);

            var rng=new Random(2903);
            for (int y=2;y<23;y++)
            for (int x=5;x<36;x++)
            {
                if (x==21) continue;
                var tile=new Entity();
                switch (rng.Next(12))
                {
                    case 0: tile.AddPart(new PhysicsPart { Solid=true }); break;
                    case 1: tile.SetTag("Barren"); break;
                    case 2: tile=CreateCreature(null); break;
                    case 3: tile.AddPart(new LiquidPoolPart { LiquidId="bog-mire",Volume=90 }); break;
                    case 4: tile.AddPart(new LiquidPoolPart { LiquidId="brine",Volume=90 }); break;
                    default: continue;
                }
                Assert.True(zone.AddEntity(tile,x,y));
            }
            int successes=0;
            foreach (bool open in new[]{false,true,false})
            foreach (bool ignore in new[]{true,false})
            foreach (bool safe in new[]{false,true})
            foreach (int limit in new[]{30,2000})
            {
                door.IsOpen=open;
                var actual=FindPath.Search(zone,3,12,37,12,limit,ignore,actor,target,safe);
                // A caller's predicate keeps the full footprint and
                // terrain checks live on every candidate.
                var reference=FindPath.Search(zone,3,12,37,12,limit,ignore,actor,target,safe,
                    canEnter:(_,_)=>true);
                Assert.AreEqual(reference.Usable,actual.Usable);
                CollectionAssert.AreEqual(reference.Steps,actual.Steps);
                if (actual.Usable) successes++;
            }
            Assert.Greater(successes,0);
        }

        // --- Helpers ---

        private Entity CreateCreature(string faction, int hp = 15)
        {
            var entity = new Entity { BlueprintName = "TestCreature" };
            entity.Tags["Creature"] = "";
            if (!string.IsNullOrEmpty(faction))
                entity.Tags["Faction"] = faction;
            entity.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            entity.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = 16, Min = 1, Max = 50 };
            entity.Statistics["Agility"] = new Stat { Name = "Agility", BaseValue = 16, Min = 1, Max = 50 };
            entity.Statistics["Toughness"] = new Stat { Name = "Toughness", BaseValue = 16, Min = 1, Max = 50 };
            entity.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            entity.AddPart(new RenderPart { DisplayName = faction ?? "creature" });
            entity.AddPart(new PhysicsPart { Solid = true });
            entity.AddPart(new MeleeWeaponPart { BaseDamage = "1d4" });
            entity.AddPart(new ArmorPart());
            return entity;
        }

        private Entity CreatePlayer(int hp = 20)
        {
            var entity = CreateCreature(null, hp);
            entity.Tags["Player"] = "";
            return entity;
        }

        private void PlaceWall(Zone zone, int x, int y)
        {
            var wall = new Entity();
            wall.Tags["Solid"] = "";
            wall.AddPart(new RenderPart());
            wall.AddPart(new PhysicsPart { Solid = true });
            zone.AddEntity(wall, x, y);
        }

        private (Entity creature, BrainPart brain) CreateAttacker(Zone zone, int x, int y, int sightRadius = 20)
        {
            var entity = CreateCreature("OutlandRaiders", hp: 50);
            var brain = new BrainPart
            {
                SightRadius = sightRadius,
                CurrentZone = zone,
                Rng = new Random(42)
            };
            entity.AddPart(brain);
            zone.AddEntity(entity, x, y);
            return (entity, brain);
        }

        private void ApproachKnownWaypoint(Entity creature, Zone zone, int x, int y, int steps)
        {
            // Navigation receives a known destination. It must not manufacture
            // KillGoal knowledge of an unseen enemy behind an opaque wall.
            // Learned versus unknown pursuit memory is covered separately by
            // CombatInventoryPursuitTests and its adversarial fixture.
            for (int i = 0; i < steps; i++)
            {
                var pos = zone.GetEntityPosition(creature);
                if (AIHelpers.IsAdjacent(pos.x, pos.y, x, y)) break;
                Assert.True(AIHelpers.TryApproachWithPathfinding(creature, zone, pos.x, pos.y, x, y),
                    $"Known waypoint ({x},{y}) should remain reachable from ({pos.x},{pos.y}) on step {i}.");
            }
        }

        // ========================
        // AIHelpers.TryApproachWithPathfinding
        // ========================

        [Test]
        public void TryApproach_OpenTerrain_UsesGreedyStep()
        {
            var zone = new Zone("TestZone");
            var creature = CreateCreature("OutlandRaiders");
            zone.AddEntity(creature, 5, 5);

            bool moved = AIHelpers.TryApproachWithPathfinding(creature, zone, 5, 5, 10, 5);

            Assert.IsTrue(moved);
            var pos = zone.GetEntityPosition(creature);
            Assert.AreEqual(6, pos.x, "Greedy step-toward should have moved east");
            Assert.AreEqual(5, pos.y);
        }

        [Test]
        public void TryApproach_ThinWall_NavigatesAround()
        {
            // Single-cell wall at (6,5). Creature at (5,5), target at (10,5).
            // Ideal step (6,5) is blocked → falls through to A* which routes around.
            var zone = new Zone("TestZone");
            PlaceWall(zone, 6, 5);

            var creature = CreateCreature("OutlandRaiders");
            zone.AddEntity(creature, 5, 5);

            bool moved = AIHelpers.TryApproachWithPathfinding(creature, zone, 5, 5, 10, 5);

            Assert.IsTrue(moved, "Should move around single-cell wall via A* fallback");
            var pos = zone.GetEntityPosition(creature);
            Assert.IsTrue(pos.x != 5 || pos.y != 5, "Should have moved from start");
        }

        [Test]
        public void TryApproach_LargeWall_FallsBackToAStar()
        {
            // Large vertical wall blocks greedy movement entirely.
            // Greedy cardinal/diagonal fallbacks all hit walls.
            // A* must find the path around the wall.
            var zone = new Zone("TestZone");
            // Vertical wall at x=7, y=3 to y=10 (8 cells tall — bigger than any diagonal fallback can handle)
            for (int wy = 3; wy <= 10; wy++)
                PlaceWall(zone, 7, wy);

            var creature = CreateCreature("OutlandRaiders");
            zone.AddEntity(creature, 5, 6);

            bool moved = AIHelpers.TryApproachWithPathfinding(creature, zone, 5, 6, 10, 6);

            Assert.IsTrue(moved, "A* should find a path around the large wall");
            var pos = zone.GetEntityPosition(creature);
            Assert.IsTrue(pos.x != 5 || pos.y != 6, "Creature should have moved");
        }

        [Test]
        public void TryApproach_Surrounded_ReturnsFalse()
        {
            // Creature boxed in — no path exists anywhere
            var zone = new Zone("TestZone");
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        PlaceWall(zone, 5 + dx, 5 + dy);

            var creature = CreateCreature("OutlandRaiders");
            zone.AddEntity(creature, 5, 5);

            bool moved = AIHelpers.TryApproachWithPathfinding(creature, zone, 5, 5, 20, 20);

            Assert.IsFalse(moved, "No path exists — should return false");
            var pos = zone.GetEntityPosition(creature);
            Assert.AreEqual(5, pos.x);
            Assert.AreEqual(5, pos.y);
        }

        // ========================
        // Known-waypoint navigation and visible-target combat scenarios
        // ========================

        [Test]
        public void KillGoal_OpenTerrain_ApproachesTargetOverTurns()
        {
            // Baseline: no walls, creature should still approach normally
            var zone = new Zone("TestZone");
            var (attacker, brain) = CreateAttacker(zone, 3, 5);
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 5);

            // 6 turns should close the distance
            for (int i = 0; i < 6; i++)
                attacker.FireEvent(GameEvent.New("TakeTurn"));

            var pos = zone.GetEntityPosition(attacker);
            Assert.IsTrue(AIHelpers.IsAdjacent(pos.x, pos.y, 10, 5),
                $"Attacker at ({pos.x},{pos.y}) should be adjacent to player after 6 turns");
        }

        [Test]
        public void TryApproach_KnownWaypoint_NavigatesAroundLargeWall()
        {
            // The critical test: BEFORE Tier 2c this scenario was impossible.
            // Large wall between attacker and target. Greedy gets stuck.
            // A* fallback should navigate around.
            //
            // Supply the known waypoint directly: the wall blocks perception,
            // while this test isolates the navigation primitive.
            var zone = new Zone("TestZone");

            // Build a vertical wall from (7,2) to (7,10) — 9 cells
            for (int wy = 2; wy <= 10; wy++)
                PlaceWall(zone, 7, wy);

            var (attacker, _) = CreateAttacker(zone, 3, 6);
            var player = CreatePlayer(hp: 100);
            zone.AddEntity(player, 11, 6);

            ApproachKnownWaypoint(attacker, zone, 11, 6, 30);

            var pos = zone.GetEntityPosition(attacker);

            // Attacker should have crossed the wall line (x >= 8) or reached the player
            bool crossedWall = pos.x >= 8;
            bool reachedPlayer = AIHelpers.IsAdjacent(pos.x, pos.y, 11, 6);
            Assert.IsTrue(crossedWall || reachedPlayer,
                $"Attacker at ({pos.x},{pos.y}) should have crossed the wall (x>=8) or reached the player. " +
                "This is the key Tier 2c behavior: A* fallback navigates around obstacles.");
            Assert.True(reachedPlayer, "Navigation should finish beside its supplied waypoint, not merely wander across the wall line.");
        }

        [Test]
        public void TryApproach_KnownWaypoint_NavigatesAroundLShapedWall()
        {
            // L-shaped wall forcing a longer detour.
            // Supply the known waypoint to isolate navigation from perception.
            var zone = new Zone("TestZone");

            // Vertical wall at x=7, y=3..7
            for (int wy = 3; wy <= 7; wy++)
                PlaceWall(zone, 7, wy);
            // Horizontal wall at y=7, x=8..11
            for (int wx = 8; wx <= 11; wx++)
                PlaceWall(zone, wx, 7);

            var (attacker, _) = CreateAttacker(zone, 3, 5);
            var player = CreatePlayer(hp: 100);
            zone.AddEntity(player, 12, 5);

            ApproachKnownWaypoint(attacker, zone, 12, 5, 40);

            var pos = zone.GetEntityPosition(attacker);
            Assert.IsTrue(pos.x >= 8 || AIHelpers.IsAdjacent(pos.x, pos.y, 12, 5),
                $"Attacker at ({pos.x},{pos.y}) should have pathed around the L-wall");
            Assert.True(AIHelpers.IsAdjacent(pos.x, pos.y, 12, 5),
                "Navigation should finish beside its supplied waypoint, not pass through incidental wandering.");
        }

        [Test]
        public void KillGoal_UnreachableTarget_DoesNotCrash()
        {
            // Target fully enclosed — no path exists
            var zone = new Zone("TestZone");
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        PlaceWall(zone, 15 + dx, 5 + dy);

            var (attacker, brain) = CreateAttacker(zone, 3, 5);
            var player = CreatePlayer();
            zone.AddEntity(player, 15, 5);

            // Attacker should fail gracefully — not crash, not infinite-loop
            for (int i = 0; i < 10; i++)
                attacker.FireEvent(GameEvent.New("TakeTurn"));

            Assert.Pass("No crash — graceful failure when target is unreachable");
        }

        [Test]
        public void TryApproach_UpdatedKnownWaypoint_ReplansEachCall()
        {
            // A newly supplied destination replaces the previous known waypoint.
            // A* runs fresh on each call even where the wall blocks perception.
            var zone = new Zone("TestZone");

            // Wall forces A* pathfinding
            for (int wy = 3; wy <= 10; wy++)
                PlaceWall(zone, 7, wy);

            var (attacker, _) = CreateAttacker(zone, 3, 6);
            var player = CreatePlayer(hp: 100);
            zone.AddEntity(player, 11, 6);

            ApproachKnownWaypoint(attacker, zone, 11, 6, 5);

            var posBeforeMove = zone.GetEntityPosition(attacker);

            // Move the player south and explicitly supply the newly known waypoint.
            zone.MoveEntity(player, 11, 15);

            ApproachKnownWaypoint(attacker, zone, 11, 15, 20);

            var posAfterPlayerMoved = zone.GetEntityPosition(attacker);
            Assert.IsTrue(posAfterPlayerMoved.y >= posBeforeMove.y,
                $"Attacker at ({posAfterPlayerMoved.x},{posAfterPlayerMoved.y}) was at ({posBeforeMove.x},{posBeforeMove.y}) before player moved. " +
                "Attacker should be moving south to follow the displaced player.");
            Assert.True(AIHelpers.IsAdjacent(posAfterPlayerMoved.x, posAfterPlayerMoved.y, 11, 15),
                "Navigation must reach the updated waypoint instead of continuing toward the former destination.");
        }
    }
}

using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class VisibleCreatureStepTests : LookKeyFixture
    {
        [TestCase("attack")] [TestCase("lost sight")] [TestCase("wore off")] [TestCase("normal enemy")]
        public void WalkingIntoACalmedEnemyIsFreeAndASwingMustBeDeliberate(string outcome)
        {
            var input = Input();
            var menu = input.WorldActionMenuUI = Component<CavesOfOoo.Rendering.WorldActionMenuUI>();
            input.EntityFactory = Factory;
            var beast = Item("Shambler");
            var cell = Zone.GetCell(11, 10);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Zone.AddEntity(beast, 11, 10));
            var brain = beast.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.SetPersonallyHostile(Player, false);
            var calm = new NoFightGoal(9, wander: false) { BreakOnDamage = true };
            if (outcome != "normal enemy") brain.PushGoal(calm);
            Assert.True(FactionManager.IsHostile(Player, beast));
            int start = input.TurnManager.TickCount;
            int hp = beast.GetStatValue("Hitpoints");
            Press(Key.D, () => Tick(input));
            if (outcome == "normal enemy")
            {
                Assert.Greater(input.TurnManager.TickCount, start);
                return;
            }
            Press(Key.D, () => Tick(input));
            Assert.AreEqual(start, input.TurnManager.TickCount);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(hp, beast.GetStatValue("Hitpoints"));
            Assert.True(CompanionCombat.UnderCalm(beast));
            StringAssert.Contains("Calm", MessageLog.GetLast());
            Press(Key.C, () => Tick(input));
            Press(Key.D, () => Tick(input));
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            Assert.False(menu.HighlightedAction.Display.Contains("Calm"), "Never the default.");
            for (int i = 0; i < 12 && !menu.HighlightedAction.Display.Contains("Calm"); i++)
                Press(Key.DownArrow, () => Tick(input));
            StringAssert.Contains("Calm", menu.HighlightedAction.Display);
            if (outcome == "lost sight") cell.IsVisible = false;
            if (outcome == "wore off") brain.RemoveGoal(calm);
            Press(Key.Enter, () => Tick(input));
            if (outcome == "attack")
            {
                Assert.Greater(input.TurnManager.TickCount, start);
                return;
            }
            Assert.AreEqual(start, input.TurnManager.TickCount);
            Assert.AreEqual(hp, beast.GetStatValue("Hitpoints"));
        }

        const string Blocked = "You can't get past Lio.";
        const string Ask = " Use Interact to ask them to step aside.";

        Entity Blocker(int x = 11, int y = 10, bool wide = false)
        {
            var owner = Item("Creature");
            owner.SetTag("Faction", "Villagers");
            owner.GetPart<PhysicsPart>().Solid = true;
            owner.GetPart<RenderPart>().DisplayName = "Lio";
            owner.GetPart<BrainPart>().CurrentZone = Zone;
            if (wide) owner.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            var cell = Zone.GetCell(x, y);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Zone.AddEntity(owner, x, y));
            Assert.False(FactionManager.IsHostile(Player, owner));
            return owner;
        }

        [TestCase(Key.D, 10)] [TestCase(Key.RightArrow, 10)] [TestCase(Key.Numpad3, 11)]
        public void VisibleBystanderNamesTheActualBlockerOnceAndLeavesTheTurnFree(Key key, int y)
        {
            var input = Input();
            var owner = Blocker(11, y);
            var top = Item("Grass");
            top.GetPart<RenderPart>().RenderLayer = 100;
            Assert.True(Zone.AddEntity(top, 11, y));
            var probe = new MenuProbe();
            owner.AddPart(probe);
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            int hp = owner.GetStatValue("Hitpoints");
            MessageLog.Clear();
            Press(key, () => Tick(input));
            Press(key, () => Tick(input));
            CollectionAssert.AreEqual(new[] { Blocked }, MessageLog.GetMessages());
            Assert.Zero(probe.Queries, "A blocked step must not open or enumerate an NPC's actions.");
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual((11, y), Zone.GetEntityPosition(owner));
            Assert.AreEqual(hp, owner.GetStatValue("Hitpoints"));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
            Press(Key.W, () => Tick(input));
            Assert.AreEqual((10, 9), Zone.GetEntityPosition(Player));
        }

        sealed class MenuProbe : Part
        {
            public override string Name => "StepMenuProbe";
            public int Queries;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "GetInventoryActions") Queries++;
                return true;
            }
        }

        [TestCase("fog")] [TestCase("unexplored")] [TestCase("invisible")]
        [TestCase("dead")] [TestCase("metadata")] [TestCase("unnamed")]
        public void AFreeRefusalDoesNotIdentifyAnUndisclosedOrInvalidActor(string why)
        {
            var input = Input();
            var owner = Blocker();
            var cell = Zone.GetEntityCell(owner);
            if (why == "fog") cell.IsVisible = false;
            if (why == "unexplored") cell.Explored = false;
            if (why == "invisible") owner.GetPart<RenderPart>().Visible = false;
            if (why == "dead") owner.GetStat("Hitpoints").BaseValue = 0;
            if (why == "metadata") owner.SetTag(WorldInteractionSystem.WorldMetadataTag);
            if (why == "unnamed") owner.GetPart<RenderPart>().DisplayName = " ";
            MessageLog.Clear();
            Press(Key.D, () => Tick(input));
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("Lio") || m.Contains("get past") || m.Contains("step aside")));
        }

        [TestCase(true)] [TestCase(false)]
        public void AVisibleFootprintCannotRevealAHiddenContactCell(bool visible)
        {
            var input = Input();
            var owner = Blocker(8, 10, wide: true);
            var edge = Zone.GetCell(9, 10);
            edge.Explored = true;
            edge.IsVisible = visible;
            Assert.Contains(owner, edge.Occupants.ToList());
            MessageLog.Clear();
            Press(Key.A, () => Tick(input));
            Assert.AreEqual(visible, MessageLog.GetMessages().Contains(Blocked));
        }

        [TestCase(false)] [TestCase(true)]
        public void HintTracksAnActualRequestAcrossChangesOfSpaceAndEligibility(bool recruited)
        {
            var input = Input();
            var owner = Blocker();
            if (recruited)
            {
                if (!Player.HasPart<BrainPart>()) Player.AddPart(new BrainPart { CurrentZone = Zone });
                if (!owner.HasPart<InventoryPart>()) owner.AddPart(new InventoryPart());
                if (!owner.HasPart<StatusEffectsPart>()) owner.AddPart(new StatusEffectsPart());
                Assert.True(owner.ApplyEffect(new RecruitedEffect(Player), Player, Zone));
            }
            else owner.AddPart(new CivilianCourtesyPart());
            string command = recruited ? CompanionManagementActions.StepAsideCommand : "StepAside";
            int tick = input.TurnManager.TickCount;
            for (int x = 10; x <= 12; x++)
                for (int y = 9; y <= 11; y++)
                    if ((x, y) != (10, 10) && (x, y) != (11, 10)) Zone.GetCell(x, y).IsVisible = false;
            var exit = Zone.GetCell(12, 10);
            void Check(bool available)
            {
                Assert.AreEqual(available, WorldInteractionSystem.GatherActions(owner, Player)
                    .Any(a => a.Command == command && string.IsNullOrEmpty(a.DisabledReason)));
                MessageLog.Clear();
                Press(Key.D, () => Tick(input));
                Assert.AreEqual(Blocked + (available ? Ask : ""), MessageLog.GetLast());
                Assert.AreEqual((11, 10), Zone.GetEntityPosition(owner));
                Assert.AreEqual(tick, input.TurnManager.TickCount);
            }
            Check(false);
            exit.Explored = exit.IsVisible = true;
            Check(true);
            var water = new Entity();
            water.AddPart(new LiquidPoolPart { LiquidId = "water", Volume = 100 });
            Assert.True(Zone.AddEntity(water, 12, 10));
            Check(false);
            Assert.True(Zone.RemoveEntity(water));
            Check(true);
            owner.GetPart<BrainPart>().Target = Item("Creature");
            Check(false);
        }

        [Test]
        public void EveryVisibleSolidNonhostileWithALivingBodyCanExplainARefusedStep()
        {
            var input = Input();
            var cell = Zone.GetCell(11, 10);
            cell.Explored = cell.IsVisible = true;
            int tested = 0;
            foreach (var bp in Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Tags.ContainsKey("Creature") || !bp.Parts.ContainsKey("Physics") || !bp.Parts.ContainsKey("Render")) continue;
                var actor = Item(bp.Name);
                var art = actor.GetPart<RenderPart>();
                if (art?.Visible != true || string.IsNullOrWhiteSpace(art.DisplayName)
                    || actor.HasTag("Player") || actor.HasTag(WorldInteractionSystem.WorldMetadataTag)
                    || actor.GetStatValue("Hitpoints", 0) <= 0 || actor.HasPart<DoorPart>() || actor.HasPart<LockPart>()
                    || actor.HasPart<SealedLibraryBarrierPart>() || DestructionSystem.IsBreakable(actor)
                    || (!actor.HasTag("Solid") && actor.GetPart<PhysicsPart>()?.Solid != true)
                    || FactionManager.IsHostile(Player, actor)) continue;
                Assert.True(Zone.AddEntity(actor, 11, 10), bp.Name);
                MessageLog.Clear();
                Press(Key.D, () => Tick(input));
                StringAssert.Contains(actor.GetDisplayName(), MessageLog.GetLast() ?? "", bp.Name);
                Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player), bp.Name);
                Assert.True(Zone.RemoveEntity(actor));
                tested++;
            }
            Assert.Greater(tested, 0);
            TestContext.WriteLine("Visible nonhostile body variants checked: " + tested);
        }
    }

    public sealed class VisibleObstacleStepTests : LookKeyFixture
    {
        Entity East(string blueprint)
        {
            var owner = Item(blueprint);
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            Assert.True(Zone.AddEntity(owner, cell.X, cell.Y), blueprint);
            return owner;
        }

        [TestCase("SinkholeLip", "sinkhole lip")]
        [TestCase("Stalagmite", "stalagmite")]
        public void ARefusedStepNamesTheActualBlockerOnceAndKeepsTheTurn(string blueprint, string name)
        {
            var input = Input();
            East("Grass").GetPart<RenderPart>().RenderLayer = 100;
            East(blueprint);
            MessageLog.Clear();
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            Press(Key.D, () => Tick(input));
            string reason = "You can't walk through the " + name + ".";
            Assert.AreEqual(reason, MessageLog.GetLast());
            AssertHeld(Key.D);
            Tick(input);
            Press(Key.D, () => Tick(input));
            Assert.AreEqual(1, MessageLog.GetMessages().Count(message => message == reason));
            Assert.AreEqual((10,10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
            Press(Key.S, () => Tick(input));
            Assert.AreEqual((10,11), Zone.GetEntityPosition(Player));
        }

        [TestCase("dark")] [TestCase("unexplored")] [TestCase("invisible")]
        [TestCase("metadata")] [TestCase("creature")] [TestCase("lock")]
        public void ARefusedStepNeverNamesAnUndisclosedOrSpecialBlocker(string why)
        {
            var input = Input();
            var owner = East("Stalagmite");
            var cell = Zone.GetEntityCell(owner);
            if (why == "dark") cell.IsVisible = false;
            if (why == "unexplored") cell.Explored = false;
            if (why == "invisible") owner.GetPart<RenderPart>().Visible = false;
            if (why == "metadata") owner.SetTag(WorldInteractionSystem.WorldMetadataTag);
            if (why == "creature") owner.SetTag("Creature");
            if (why == "lock") owner.AddPart(new LockPart { IsLocked = true });
            MessageLog.Clear();
            Press(Key.D, () => Tick(input));
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains("can't walk through")));
        }

        [Test] public void OrdinaryFixedObstaclesUseTheirVisibleNameAcrossBlueprints()
        {
            var input = Input();
            int tested = 0;
            foreach (var bp in Factory.Blueprints.Values)
            {
                if (bp.Tags.ContainsKey("Creature") || !bp.Parts.TryGetValue("Physics", out var physics)
                    || !(bp.Tags.ContainsKey("Solid") || physics.TryGetValue("Solid", out string solid) && solid == "true")
                    || bp.Parts.ContainsKey("Lock") || bp.Parts.ContainsKey("Door") || bp.Parts.ContainsKey("SealedLibraryBarrier")
                    || bp.Tags.ContainsKey(WorldInteractionSystem.WorldMetadataTag)) continue;
                var owner = Item(bp.Name);
                if (DestructionSystem.IsBreakable(owner) || owner.GetPart<RenderPart>() is not { Visible: true }) continue;
                var cell = Zone.GetCell(11, 10);
                cell.Explored = cell.IsVisible = true;
                Assert.True(Zone.AddEntity(owner, 11, 10), bp.Name);
                MessageLog.Clear();
                Press(Key.D, () => Tick(input));
                StringAssert.Contains(owner.GetDisplayName(), MessageLog.GetLast(), bp.Name);
                Assert.AreEqual((10,10), Zone.GetEntityPosition(Player), bp.Name);
                Zone.RemoveEntity(owner);
                tested++;
            }
            Assert.Greater(tested, 0);
            TestContext.WriteLine("Visible fixed obstacles checked: " + tested);
        }
    }

    public sealed class WallStepInputTests : LookKeyFixture
    {
        Entity Place(string kind, int dx, int dy)
        {
            var wall = Item(kind);
            var cell = Zone.GetCell(10 + dx, 10 + dy);
            cell.Explored = cell.IsVisible = true;
            Assert.True(Zone.AddEntity(wall, cell.X, cell.Y));
            return wall;
        }

        [TestCase("Wall", Key.D, 1, 0)]
        [TestCase("Wall", Key.LeftArrow, -1, 0)]
        [TestCase("SandstoneWall", Key.UpArrow, 0, -1)]
        [TestCase("SandstoneWall", Key.S, 0, 1)]
        [TestCase("Wall", Key.Y, -1, -1)]
        [TestCase("SandstoneWall", Key.U, 1, -1)]
        [TestCase("Wall", Key.B, -1, 1)]
        [TestCase("SandstoneWall", Key.N, 1, 1)]
        public void StepStrikesOnceAndOnlyTheNextStepEntersTheGap(string kind, Key key, int dx, int dy)
        {
            var input = Input();
            var wall = Place(kind, dx, dy);
            var hp = wall.GetPart<DestructiblePart>();
            hp.Hardness = 100;
            hp.HP = 2;
            int start = input.TurnManager.TickCount;
            var saved = DestructionSystem.EntityFactoryRef;
            try
            {
                DestructionSystem.EntityFactoryRef = Factory;
                Press(key, () => Tick(input));
                Assert.AreEqual(1, hp.HP);
                Assert.AreEqual("Normal", Mode(input));
                Assert.AreEqual((10,10), Zone.GetEntityPosition(Player));
                int cost = input.TurnManager.TickCount - start;
                Assert.Greater(cost, 0);
                var first = string.Join("|", MessageLog.GetRecent(3));
                Press(key, () => Tick(input));
                Assert.True(hp.Gone);
                Assert.AreEqual((10,10), Zone.GetEntityPosition(Player));
                Assert.AreEqual(start + 2 * cost, input.TurnManager.TickCount);
                Assert.AreEqual(1, Zone.GetCell(10 + dx, 10 + dy).Objects.Count(o => o.BlueprintName == "Rubble"));
                Press(key, () => Tick(input));
                Assert.AreEqual((10 + dx, 10 + dy), Zone.GetEntityPosition(Player));
                Assert.AreEqual("Normal", Mode(input));
                StringAssert.Contains($"1/{hp.MaxHP} HP", first);
            }
            finally { DestructionSystem.EntityFactoryRef = saved; }
        }

        [Test]
        public void EveryOrdinarySolidWallUsesTheSameStepAndReportsVisibleProgress()
        {
            var input = Input();
            var checkedWalls = new System.Collections.Generic.List<string>();
            foreach (var bp in Factory.Blueprints.Values)
            {
                if (!bp.Tags.ContainsKey("Wall") || !bp.Parts.ContainsKey("Destructible")
                    || bp.Parts.ContainsKey("Door") || bp.Parts.ContainsKey("SealedLibraryBarrier")) continue;
                var wall = Item(bp.Name);
                if (!DestructionSystem.IsBreakable(wall) || wall.GetPart<PhysicsPart>()?.Solid != true
                    || wall.GetPart<RenderPart>()?.Visible != true || HeldFixtureActions.IsPlayerHeld(wall)) continue;
                var cell = Zone.GetCell(11,10);
                cell.Explored = cell.IsVisible = true;
                Assert.True(Zone.AddEntity(wall, 11, 10), bp.Name);
                var hp = wall.GetPart<DestructiblePart>();
                int before = hp.HP;
                MessageLog.Clear();
                Press(Key.D, () => Tick(input));
                Assert.Less(hp.HP, before, bp.Name);
                Assert.AreEqual("Normal", Mode(input), bp.Name);
                Assert.AreEqual((10,10), Zone.GetEntityPosition(Player), bp.Name);
                if (!hp.Gone)
                {
                    StringAssert.Contains($"{hp.HP}/{hp.MaxHP} HP", string.Join("|", MessageLog.GetMessages()), bp.Name);
                    Assert.True(Zone.RemoveEntity(wall));
                }
                checkedWalls.Add(bp.Name);
            }
            CollectionAssert.IsSubsetOf(new[] { "SandstoneWall", "Wall", "VineWall", "IceWall", "GantryTimberWall" }, checkedWalls);
            TestContext.WriteLine(string.Join(", ", checkedWalls));
        }

        [TestCase("Overworld.7.8.0", Key.U, 1, -1, "TentWall", "tent wall")]
        [TestCase("Overworld.8.16.0", Key.RightArrow, 1, 0, "TentWall", "tent wall")]
        [TestCase("Overworld.8.16.0", Key.D, 1, 0, "WellmeetGuestLocker", "guest locker")]
        public void WalkingPastTownPropertyPreservesItButBreakStillWorks(string where, Key key, int dx, int dy, string kind, string name)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            Zone.ZoneID = where;
            manager.SetActiveZone(Zone);
            var input = Input();
            var wall = Place(kind, dx, dy);
            var hp = wall.GetPart<DestructiblePart>();
            int start = input.TurnManager.TickCount, health = hp.HP;
            MessageLog.Clear();
            for (int i = 0; i < 3; i++) Press(key, () => Tick(input));
            Assert.AreEqual(health, hp.HP);
            Assert.AreEqual(start, input.TurnManager.TickCount);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(1, MessageLog.GetMessages().Count(s => s.Contains(name) && s.Contains("Break")));

            var menu = input.WorldActionMenuUI = Component<CavesOfOoo.Rendering.WorldActionMenuUI>();
            input.EntityFactory = Factory;
            Press(Key.C, () => Tick(input));
            Press(key, () => Tick(input));
            Assert.AreEqual("WorldActionMenuOpen", Mode(input));
            for (int i = 0; i < 10 && menu.HighlightedAction.Command != DestructiblePart.BreakCommand; i++)
                Press(Key.DownArrow, () => Tick(input));
            Assert.AreEqual(DestructiblePart.BreakCommand, menu.HighlightedAction.Command);
            StringAssert.DoesNotContain("Walk into", menu.HighlightedAction.Hint);
            StringAssert.Contains("turn", menu.HighlightedAction.Hint);
            Press(Key.Enter, () => Tick(input));
            Assert.Less(hp.HP, health);
            Assert.Greater(input.TurnManager.TickCount, start);
        }

        [TestCase("TentWall", "tent wall")]
        [TestCase("WellmeetGuestLocker", "guest locker")]
        public void UndisclosedTownPropertyDoesNotLeakItsNameOrTakeAnAutomaticHit(string kind, string name)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            Zone.ZoneID = "Overworld.7.8.0";
            manager.SetActiveZone(Zone);
            var input = Input();
            var hp = Place(kind, 1, 0).GetPart<DestructiblePart>();
            Zone.GetCell(11, 10).IsVisible = false;
            MessageLog.Clear();
            Press(Key.RightArrow, () => Tick(input));
            Assert.AreEqual(hp.MaxHP, hp.HP);
            Assert.False(MessageLog.GetMessages().Any(s => s.Contains(name) || s.Contains("Break")));
        }

        [TestCase("Overworld.7.8.1", "TentWall")]
        [TestCase("Overworld.12.9.0", "TentWall")]
        [TestCase("Overworld.7.8.0", "WoodenBarrel")]
        [TestCase("Overworld.7.8.0", "StoneWall")]
        public void WalkingStillStrikesOutsideTownCanvas(string where, string kind)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            Zone.ZoneID = where;
            manager.SetActiveZone(Zone);
            var input = Input();
            var hp = Place(kind, 1, 0).GetPart<DestructiblePart>();
            int health = hp.HP;
            Press(Key.D, () => Tick(input));
            Assert.Less(hp.HP, health);
        }

        [Test]
        public void BreakExplainsMovementOnlyForBlockingWalls()
        {
            var wall = Place("Wall", 1, 0);
            string Hint()
            {
                var rows = new InventoryActionList();
                var ev = GameEvent.New("GetInventoryActions");
                ev.SetParameter("Actor", Player);
                ev.SetParameter("Zone", Zone);
                ev.SetParameter("Actions", rows);
                wall.FireEventAndRelease(ev);
                return rows.Actions.Single(a => a.Command == DestructiblePart.BreakCommand).Hint;
            }
            StringAssert.Contains("Walk into the wall", Hint());
            wall.GetPart<PhysicsPart>().Solid = false;
            StringAssert.DoesNotContain("Walk into the wall", Hint());
        }

        [Test]
        public void WalkingCannotBreakProtectedWallsOrLetTravelMineForYou()
        {
            var input = Input();
            var hp = Place("Wall", 1, 0).GetPart<DestructiblePart>();
            int before = hp.HP, tick = input.TurnManager.TickCount;
            Assert.False(MovementSystem.TryMove(Player, Zone, 1, 0));
            Assert.AreEqual(before, hp.HP);
            hp.Indestructible = true;
            Press(Key.D, () => Tick(input));
            Assert.AreEqual(before, hp.HP);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreEqual((10,10), Zone.GetEntityPosition(Player));
        }

        [Test]
        public void UnseenWallHealthStaysOutOfTheLog()
        {
            var wall = Place("Wall", 1, 0);
            Zone.GetCell(11,10).IsVisible = false;
            DestructionSystem.Damage(wall, 1, Player, Zone);
            StringAssert.DoesNotContain(" HP", string.Join("|", MessageLog.GetRecent(3)));
        }
    }

    public sealed class CampFixtureBumpInputTests : LookKeyFixture
    {
        Entity Box(int x=11,int y=10,bool playerHeld=true)
        {
            Diag.ResetAll();Diag.SetChannel("movement",true);
            var box=Item("CampBox");
            box.GetPart<PhysicsPart>().Solid=true;
            box.GetPart<PhysicsPart>().Takeable=false;
            if(playerHeld) {
                box.AddPart(new InstallablePart { Mode=InstallablePart.Portable, State=InstallablePart.Installed });
                box.AddPart(new InstallationMarkerPart { Origin=HeldFixtureActions.PlayerOrigin, InstallationId="player:"+box.ID, RetainZone=true });
                box.SetTag("Owned","true");
            }
            Assert.True(Zone.AddEntity(box,x,y));return box;
        }
        [TestCase(1,0,Key.D)] [TestCase(-1,0,Key.A)]
        [TestCase(0,1,Key.S)] [TestCase(0,-1,Key.W)]
        public void RealMovementBumpKeepsOwnedInstalledBoxAndCostsNoTurn(int dx,int dy,Key key)
        {
            var box=Box(10+dx,10+dy);var child=Item("Dagger");
            Assert.True(box.GetPart<ContainerPart>().AddItem(child));
            var input=Input();int hp=box.GetPart<DestructiblePart>().HP;
            int tick=input.TurnManager.TickCount,energy=input.TurnManager.GetEnergy(Player);
            Press(key,()=>Tick(input));
            Assert.AreEqual(hp,box.GetPart<DestructiblePart>().HP,"Movement must not spend the player's own camp box.");
            CollectionAssert.Contains(Zone.GetCell(10+dx,10+dy).Objects,box);Assert.AreEqual((10,10),Zone.GetEntityPosition(Player));
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents,child);
            Assert.AreEqual(tick,input.TurnManager.TickCount);Assert.AreEqual(energy,input.TurnManager.GetEnergy(Player));
            StringAssert.Contains("deliberately break",string.Join("|",MessageLog.GetRecent(3)));
            Assert.True(Diag.Snapshot(50).Any(r=>r.Kind=="CampFixtureBumpBlocked"));
        }
        [TestCase("generated")] [TestCase("handed-over")] [TestCase("loose")] [TestCase("owned-tag-only")]
        public void OrdinaryBlockingCratesAndUnheldFixturesRetainBumpBreaking(string state)
        {
            var box=Box(playerHeld:state!="owned-tag-only");
            if(state=="owned-tag-only")box.SetTag("Owned","true");
            else if(state=="generated")box.GetPart<InstallationMarkerPart>().Origin="Generated";
            else if(state=="handed-over"){box.RemovePart(box.GetPart<InstallationMarkerPart>());box.Tags.Remove("Owned");}
            else box.GetPart<InstallablePart>().State=InstallablePart.Loose;
            var input=Input();int hp=box.GetPart<DestructiblePart>().HP;
            Press(Key.D,()=>Tick(input));
            Assert.Less(box.GetPart<DestructiblePart>().HP,hp);
        }
        [Test]
        public void ExplicitBreakRowStillExistsAndDirectStructuralDamageStillWorks()
        {
            var box=Box();var rows=new InventoryActionList();
            var ev=GameEvent.New("GetInventoryActions");ev.SetParameter("Actor",Player);ev.SetParameter("Zone",Zone);ev.SetParameter("Actions",rows);
            box.FireEventAndRelease(ev);
            Assert.True(rows.Actions.Any(r=>r.Command==DestructiblePart.BreakCommand));
            int hp=box.GetPart<DestructiblePart>().HP;
            DestructionSystem.Damage(box,1,Player,Zone);Assert.AreEqual(hp-1,box.GetPart<DestructiblePart>().HP);
        }
        [Test]
        public void InstalledPlayerFixtureWithoutOwnedTagRemainsProtectedLikeLegacyMarkers()
        {
            var box=Box();box.Tags.Remove("Owned");var input=Input();int hp=box.GetPart<DestructiblePart>().HP;
            Press(Key.D,()=>Tick(input));Assert.AreEqual(hp,box.GetPart<DestructiblePart>().HP);
        }
    }
}


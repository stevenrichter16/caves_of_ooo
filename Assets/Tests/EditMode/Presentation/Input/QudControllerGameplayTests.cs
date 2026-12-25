using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class QudControllerGameplayTests
    {
        readonly InputTestFixture scope = new InputTestFixture();
        Gamepad pad; GameObject go; InputHandler input; Entity player; Zone zone; TurnManager turns;
        [SetUp] public void Setup()
        {
            scope.Setup(); FactionManager.Initialize(); MessageLog.Clear();
            pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
            go = new GameObject("Owned Qud controller test"); go.SetActive(false);
            input = go.AddComponent<InputHandler>();
            input.WorldActionMenuUI = go.AddComponent<WorldActionMenuUI>();
            player = new Entity { BlueprintName = "Player" };
            player.SetTag("Player"); player.SetTag("Creature");
            player.AddPart(new PhysicsPart { Solid = true });
            player.AddPart(new RenderPart { DisplayName = "you" });
            player.AddPart(new InventoryPart());
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Min = 0, Max = 20 };
            player.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            zone = new Zone("ControllerTest"); zone.AddEntity(player, 10, 10);
            for (int y=0;y<Zone.Height;y++) for(int x=0;x<Zone.Width;x++)
            { zone.GetCell(x,y).IsVisible=true; zone.GetCell(x,y).Explored=true; }
            turns = new TurnManager(); turns.AddEntity(player); turns.ProcessUntilPlayerTurn();
            input.PlayerEntity=player; input.CurrentZone=zone; input.TurnManager=turns;
            State(new GamepadState());
        }
        [TearDown] public void Cleanup()
        { UnityEngine.Object.DestroyImmediate(go); FactionManager.Reset(); scope.TearDown(); }
        void State(GamepadState value)
        {
            InputSystem.QueueStateEvent(pad,value); InputSystem.Update();
            Set("_lastMoveTime", -999f); Set("_lastWaitTime", -999f);
            Invoke("Update");
        }
        object Invoke(string name, params object[] args)
        { var m=typeof(InputHandler).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic); Assert.NotNull(m,name); return m.Invoke(input,args); }
        void Set(string name,object value) => typeof(InputHandler).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(input,value);
        string Mode => typeof(InputHandler).GetField("_inputState",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(input).ToString();

        [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)] [TestCase(-1,0)]
        [TestCase(1,0)] [TestCase(-1,1)] [TestCase(0,1)] [TestCase(1,1)]
        public void StickOnlySelectsThenRightTriggerCommitsOneStep(int dx,int dy)
        {
            long tick=turns.TickCount;
            State(new GamepadState {leftStick=new Vector2(dx,-dy)});
            Assert.AreEqual((10,10),zone.GetEntityPosition(player)); Assert.AreEqual(tick,turns.TickCount);
            State(new GamepadState {leftStick=new Vector2(dx,-dy),rightTrigger=1});
            Assert.AreEqual((10+dx,10+dy),zone.GetEntityPosition(player)); Assert.Greater(turns.TickCount,tick);
        }
        [TestCase(true)] [TestCase(false)]
        public void AttackConfirmationAcceptsAAndBCancels(bool accept)
        {
            var target = new Entity { BlueprintName = "Neutral" };
            target.SetTag("Creature"); target.AddPart(new PhysicsPart {Solid=true});
            target.AddPart(new RenderPart {DisplayName="neutral"});
            var brain=new BrainPart {Passive=true}; target.AddPart(brain);
            target.Statistics["Hitpoints"]=new Stat {Name="Hitpoints",BaseValue=100,Max=100};
            zone.AddEntity(target,11,10);
            Invoke("OpenAttackConfirmation", target); State(new GamepadState());
            long tick=turns.TickCount;
            State(new GamepadState().WithButton(accept ? GamepadButton.South : GamepadButton.East));
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(accept, brain.IsPersonallyHostileTo(player));
            Assert.AreEqual(accept, turns.TickCount > tick);
        }
        [Test] public void ControllerCanBindAnAbilityWithoutKeyboardNumbers()
        {
            var abilities=new ActivatedAbilitiesPart(); player.AddPart(abilities);
            var id=abilities.AddAbility("Test ability","TestCommand","test");
            input.AbilityManagerUI=go.AddComponent<AbilityManagerUI>();
            Invoke("OpenAbilityManager"); State(new GamepadState());
            State(new GamepadState().WithButton(GamepadButton.North));
            Assert.AreEqual("ControllerMenu",Mode);
            State(new GamepadState()); State(new GamepadState().WithButton(GamepadButton.DpadDown));
            State(new GamepadState()); State(new GamepadState().WithButton(GamepadButton.South));
            Assert.AreEqual(id,abilities.SlotAssignments[1]); Assert.AreEqual(Guid.Empty,abilities.SlotAssignments[0]);
            Assert.AreEqual("AbilityManagerOpen",Mode);
        }

        sealed class TargetProbe : Part
        {
            public Entity First;
            public int Calls;
            public override string Name => "ControllerTargetProbe";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeMeleeAttack") return true;
                First ??= e.GetParameter<Entity>("Defender");
                Calls++;
                return false;
            }
        }

        Entity Opponent(int x, int y)
        {
            var enemy = Creature("sari-snake", true);
            enemy.ID = Guid.NewGuid().ToString("N");
            enemy.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            Assert.True(zone.AddEntity(enemy, x, y));
            return enemy;
        }

        void PressAttack(int dx, int dy, bool force = false)
        {
            State(new GamepadState {leftStick = new Vector2(dx, -dy).normalized, leftTrigger = force ? 1 : 0}
                .WithButton(GamepadButton.LeftShoulder));
        }

        [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)] [TestCase(-1,0)]
        [TestCase(1,0)] [TestCase(-1,1)] [TestCase(0,1)] [TestCase(1,1)]
        public void HighlightedDirectionWinsOverAnotherAdjacentEnemy(int dx, int dy)
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10 - dx, 10 - dy);
            var chosen = Opponent(10 + dx, 10 + dy);
            int before = turns.TickCount;
            State(new GamepadState {leftStick = new Vector2(dx, -dy).normalized});
            Assert.AreEqual(before, turns.TickCount);
            State(new GamepadState { leftStick = new Vector2(dx, -dy).normalized });
            var cue = (WorldCursorState)typeof(InputHandler).GetField("_controllerDirectionCue",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            Assert.AreSame(chosen, SidebarStateBuilder.BuildAdjacentFocus(player, zone, cue).PrimaryEntity);
            PressAttack(dx, dy);
            Assert.AreSame(chosen, probe.First);
            Assert.AreEqual(1, probe.Calls);
            Assert.Greater(turns.TickCount, before, "A committed swing still costs its action, even if vetoed.");
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            PressAttack(dx, dy);
            Assert.AreEqual(1, probe.Calls, "Holding LB must not swing twice.");
        }

        [TestCase("empty")] [TestCase("neutral")] [TestCase("concealed")] [TestCase("unseen")]
        [TestCase("dead")] [TestCase("handled")] [TestCase("moved")] [TestCase("removed")]
        [TestCase("not-creature")] [TestCase("wall")] [TestCase("locked")] [TestCase("out-of-bounds")]
        public void InvalidSelectionCannotRedirectOrSpendATurn(string kind)
        {
            if (kind == "out-of-bounds") Assert.True(zone.MoveEntity(player, Zone.Width-1, 10));
            var at = zone.GetEntityPosition(player);
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(at.x, 11);
            if (kind == "wall")
            {
                var wall = new Entity { ID = "wall" };
                wall.AddPart(new PhysicsPart { Solid = true });
                Assert.True(zone.AddEntity(wall, 11, 10));
            }
            var other = kind == "out-of-bounds" || kind == "empty" ? null : Opponent(11, 10);
            State(new GamepadState {leftStick=Vector2.right});
            if (kind == "neutral") other.GetPart<BrainPart>().PersonalEnemies.Clear();
            if (kind == "concealed") other.GetPart<RenderPart>().Visible = false;
            if (kind == "unseen") zone.GetCell(11,10).IsVisible = false;
            if (kind == "dead") other.GetStat("Hitpoints").BaseValue = 0;
            if (kind == "handled") other.SetTag("_DeathHandled");
            if (kind == "moved") Assert.True(zone.MoveEntity(other, 12, 10));
            if (kind == "removed") Assert.True(zone.RemoveEntity(other));
            if (kind == "not-creature") other.Tags.Remove("Creature");
            if (kind == "locked") other.AddPart(new LockPart { IsLocked = true });
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            PressAttack(1, 0);
            Assert.AreEqual(0, probe.Calls);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(player));
            Assert.AreEqual(at, zone.GetEntityPosition(player));
            Assert.AreEqual("No visible enemy there.", MessageLog.GetLast());
            if (kind == "neutral") Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(player));
        }

        [Test] public void AVisibleFootprintCellCanBeChosenWithoutRevealingItsHiddenAnchor()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10,11);
            var big = Creature("wide", true); big.ID = "wide";
            big.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            big.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            Assert.True(zone.AddEntity(big,12,10));
            zone.GetCell(12,10).IsVisible = false;
            var cue = new WorldCursorState();
            cue.Activate(WorldCursorMode.InspectTarget, zone, 11, 10, 10, 10);
            var focus = SidebarStateBuilder.BuildAdjacentFocus(player, zone, cue);
            Assert.AreSame(big, focus.PrimaryEntity);
            Assert.AreSame(zone.GetCell(11,10), focus.Cell);
            Assert.False(focus.Header.Contains("12,10"));
            PressAttack(1,0);
            Assert.AreSame(big, probe.First);
            Assert.AreEqual(1, probe.Calls);
            Assert.False(zone.GetCell(12,10).IsVisible);
        }

        [Test] public void ReleasingDirectionRestoresTheOrdinaryAdjacentShortcut()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            var south = Opponent(10,11);
            int tick = turns.TickCount;
            State(new GamepadState {leftStick=Vector2.right});
            State(new GamepadState());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(0, probe.Calls);
            PressAttack(0,0);
            Assert.AreSame(south, probe.First);
            Assert.AreEqual(1, probe.Calls);
        }

        [Test] public void ADeliberateForceChordStillSelectsANeutral()
        {
            var probe = new TargetProbe(); player.AddPart(probe);
            Opponent(10,11);
            var neighbor = Creature("neighbor", true); neighbor.ID = "neighbor";
            Assert.True(zone.AddEntity(neighbor,11,10));
            PressAttack(1,0,true);
            Assert.AreSame(neighbor, probe.First);
            Assert.True(neighbor.GetPart<BrainPart>().IsPersonallyHostileTo(player));
        }

        [Test] public void ForceAttackCommitsHostilityEvenWhenAttackIsVetoed()
        {
            player.AddPart(new CancelAttackPart());
            var target = Creature("neutral", true); var brain = target.GetPart<BrainPart>();
            zone.AddEntity(target,11,10); long tick=turns.TickCount;
            Invoke("ControllerForceAttack",1,0);
            Assert.IsTrue(brain.IsPersonallyHostileTo(player));
            Assert.AreEqual(100,target.GetStatValue("Hitpoints")); Assert.Greater(turns.TickCount,tick);
        }
        [TestCase(true)] [TestCase(false)]
        public void NearestAttackRequiresVisibleOwner(bool visible)
        {
            player.AddPart(new CancelAttackPart());
            var target = Creature("enemy", visible);
            target.ID = "adjacent-hostile";
            target.GetPart<BrainPart>().SetPersonallyHostile(player);
            zone.AddEntity(target,11,10); long tick=turns.TickCount;
            Invoke("ControllerAttackNearest"); Assert.AreEqual(visible,turns.TickCount>tick);
        }
        [Test]
        public void NearestAttackCannotChooseAnUnidentifiedOccupant()
        {
            player.AddPart(new CancelAttackPart());
            var target = Creature("enemy", true);
            target.GetPart<BrainPart>().SetPersonallyHostile(player);
            zone.AddEntity(target, 11, 10);
            Assert.IsTrue(string.IsNullOrEmpty(target.ID));
            long tick = turns.TickCount;
            Invoke("ControllerAttackNearest");
            Assert.AreEqual(tick, turns.TickCount);
        }
        [Test] public void HeldTriggerCannotSpendTurnAfterPlayerRebind()
        {
            State(new GamepadState{leftStick=Vector2.right,rightTrigger=1});
            var loaded=Creature("Player",true); loaded.SetTag("Player");
            zone.RemoveEntity(player); zone.AddEntity(loaded,20,10); player=loaded;
            turns=new TurnManager(); turns.AddEntity(player); turns.ProcessUntilPlayerTurn();
            input.PlayerEntity=player; input.TurnManager=turns; long tick=turns.TickCount;
            State(new GamepadState{leftStick=Vector2.right,rightTrigger=1});
            Assert.AreEqual((20,10),zone.GetEntityPosition(player)); Assert.AreEqual(tick,turns.TickCount);
            State(new GamepadState()); State(new GamepadState{leftStick=Vector2.right,rightTrigger=1});
            Assert.AreEqual((21,10),zone.GetEntityPosition(player)); Assert.Greater(turns.TickCount,tick);
        }
        Entity Creature(string name,bool visible)
        {
            var target=new Entity{BlueprintName=name}; target.SetTag("Creature");
            target.AddPart(new PhysicsPart{Solid=true}); target.AddPart(new RenderPart{DisplayName=name,Visible=visible});
            target.AddPart(new BrainPart{Passive=true});
            target.Statistics["Hitpoints"]=new Stat{Name="Hitpoints",BaseValue=100,Max=100};
            target.Statistics["Speed"]=new Stat{Name="Speed",BaseValue=100,Min=25,Max=200};
            return target;
        }

        [TestCase(false,false,true)] [TestCase(true,false,false)] [TestCase(true,true,true)]
        public void InterestExcludesOrdinaryTerrainButKeepsHarvestableTerrain(bool terrain,bool harvest,bool expected)
        {
            var owner=new Entity{BlueprintName="interest"};
            owner.AddPart(new RenderPart{Visible=true}); owner.AddPart(new PhysicsPart{Takeable=true});
            owner.AddPart(new ExaminablePart());
            if(terrain) owner.SetTag("Terrain");
            if(harvest) owner.AddPart(new HarvestablePart());
            Assert.AreEqual(expected,(bool)Invoke("ControllerInteresting",owner));
        }

        [Test] public void NeutralTriggerWaitsWithoutMovement()
        {
            long tick=turns.TickCount; State(new GamepadState {rightTrigger=1});
            Assert.AreEqual((10,10),zone.GetEntityPosition(player)); Assert.Greater(turns.TickCount,tick);
        }
        [Test] public void HighlightChordNeverWaitsOrMoves()
        {
            long tick=turns.TickCount;
            State(new GamepadState {leftTrigger=1,rightTrigger=1,leftStick=Vector2.right});
            Assert.AreEqual((10,10),zone.GetEntityPosition(player)); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void DpadSelectsAbilityWithoutWalking()
        {
            long tick=turns.TickCount;
            State(new GamepadState().WithButton(GamepadButton.DpadRight));
            Assert.AreEqual((10,10),zone.GetEntityPosition(player)); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void StartOpensCharacterMenuAndCancelDoesNotWait()
        {
            long tick=turns.TickCount;
            State(new GamepadState().WithButton(GamepadButton.Start)); Assert.AreEqual("ControllerMenu",Mode);
            State(new GamepadState()); State(new GamepadState().WithButton(GamepadButton.East));
            Assert.AreEqual("Normal",Mode); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void RestAtFullHealthDoesNotSpendTurns()
        {
            long tick=turns.TickCount;
            State(new GamepadState().WithButton(GamepadButton.East));
            Assert.AreEqual(tick,turns.TickCount); Assert.AreEqual("Normal",Mode);
        }
        Entity WaitThreat()
        {
            var enemy = Creature("unpublished identity", true);
            enemy.GetPart<BrainPart>().SetPersonallyHostile(player);
            Assert.True(zone.AddEntity(enemy, 12, 10));
            return enemy;
        }

        void SelectWait(int row)
        {
            State(new GamepadState { leftTrigger = 1 }.WithButton(GamepadButton.East));
            Assert.AreEqual("ControllerMenu", Mode);
            State(new GamepadState());
            for (int i = 0; i < row; i++)
            {
                State(new GamepadState().WithButton(GamepadButton.DpadDown));
                State(new GamepadState());
            }
        }

        [TestCase(1)] [TestCase(2)]
        public void BothLongWaitsWarnBeforeConfirmationAndRefuseForFree(int row)
        {
            WaitThreat();
            int tick = turns.TickCount, energy = turns.GetEnergy(player);
            SelectWait(row);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            State(new GamepadState().WithButton(GamepadButton.South));
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(energy, turns.GetEnergy(player));
            StringAssert.Contains("Blocked", preview);
            StringAssert.Contains("enemy in sight", preview);
            StringAssert.DoesNotContain("unpublished", preview);
            Assert.AreEqual("Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase("step")] [TestCase("stationary")] [TestCase("menu")] [TestCase("cancel")]
        public void LockStep_ControllerConsumesOnlyOneBlockedOpportunity(string action)
        {
            player.AddPart(new StatusEffectsPart());
            var paralysis = new ParalyzedEffect(5);
            Assert.True(player.ApplyEffect(paralysis, player, zone));
            Invoke("EndTurnAndProcess");
            int tick = turns.TickCount;
            Assert.AreEqual(4, paralysis.Duration);
            if (action == "step" || action == "stationary")
                State(new GamepadState { rightTrigger = 1, leftStick = action == "step" ? Vector2.right : Vector2.zero });
            else
            {
                SelectWait(0);
                Assert.AreEqual(tick, turns.TickCount);
                State(new GamepadState().WithButton(action == "menu" ? GamepadButton.South : GamepadButton.East));
            }
            Assert.AreEqual(tick + (action == "cancel" ? 0 : 10), turns.TickCount);
            Assert.AreEqual(action == "cancel" ? 4 : 3, paralysis.Duration);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
        }

        [TestCase(true)] [TestCase(false)]
        public void SingleWaitUnderThreatIsStillDeliberate(bool confirm)
        {
            WaitThreat();
            int tick = turns.TickCount;
            SelectWait(0);
            Assert.AreEqual("Wait one turn", input.WorldActionMenuUI.HighlightedAction.Display);
            State(new GamepadState().WithButton(confirm ? GamepadButton.South : GamepadButton.East));
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(confirm, turns.TickCount > tick);
        }

        [TestCase(true)] [TestCase(false)]
        public void ThreatChangedWhileChoosingIsRechecked(bool appeared)
        {
            var enemy = WaitThreat();
            enemy.GetPart<RenderPart>().Visible = !appeared;
            int tick = turns.TickCount;
            SelectWait(1);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            enemy.GetPart<RenderPart>().Visible = appeared;
            State(new GamepadState().WithButton(GamepadButton.South));
            Invoke("StepControllerTravel");
            Assert.AreEqual(!appeared, turns.TickCount > tick);
            StringAssert.Contains(appeared ? "stops for danger" : "enemy in sight", preview);
            if (appeared) Assert.AreEqual("Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void InvisibleDeadAndPassiveContactsDoNotBlockWait(int kind)
        {
            var enemy = WaitThreat();
            if (kind == 0) zone.GetCell(12, 10).IsVisible = false;
            if (kind == 1) enemy.GetPart<RenderPart>().Visible = false;
            if (kind == 2) enemy.GetStat("Hitpoints").BaseValue = 0;
            if (kind == 3) { var brain = enemy.GetPart<BrainPart>(); brain.PersonalEnemies.Clear(); brain.Passive = true; }
            SelectWait(2);
            StringAssert.Contains("stops for danger", input.WorldActionMenuUI.HighlightedAction.Display);
        }

        [Test] public void UnsafeFootingDoesNotIdentifyAnythingUnseen()
        {
            var risk = new Entity { BlueprintName = "private source" };
            risk.AddPart(new SpikeTrapTriggerPart());
            Assert.True(zone.AddEntity(risk, 10, 10));
            int tick = turns.TickCount;
            SelectWait(1);
            string preview = input.WorldActionMenuUI.HighlightedAction.Display;
            State(new GamepadState().WithButton(GamepadButton.South));
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual("Wait 10 turns (Blocked - unsafe here)", preview);
            Assert.AreEqual("Unsafe here. Wait one turn at a time.", MessageLog.GetLast());
        }

        [TestCase("OpenControllerPoints")] [TestCase("Explore")] [TestCase("Edge")] [TestCase("Point")]
        public void AutomaticDestinationsExplainAnEnemyInsteadOfClaimingNoRoute(string command)
        {
            WaitThreat();
            int tick = turns.TickCount;
            if (command == "OpenControllerPoints") Invoke(command);
            else
            {
                var mode = typeof(InputHandler).GetNestedType("ControllerTravelMode", BindingFlags.NonPublic);
                Invoke("BeginControllerTravel", Enum.Parse(mode, command), 1, 0);
            }
            Assert.AreEqual("Enemy in sight. Move one step at a time.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
        }

        [TestCase(true)] [TestCase(false)]
        public void InterruptedWaitStopsBeforeOneMoreTurn(bool injury)
        {
            var hp = player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            Invoke("StepControllerTravel");
            hp.BaseValue = 16;
            Invoke("StepControllerTravel");
            int tick = turns.TickCount;
            if (injury) hp.BaseValue = 14;
            else WaitThreat();
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(injury ? "You stop after losing health." : "Enemy in sight. Wait one turn at a time.", MessageLog.GetLast());
            if (injury) hp.BaseValue = 16;
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
        }

        [Test] public void FinishingTenTurnsDiffersFromCancelling()
        {
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            for (int i = 0; i < 10; i++)
            {
                int before = turns.TickCount;
                Invoke("StepControllerTravel");
                Assert.Greater(turns.TickCount, before);
            }
            int tick = turns.TickCount;
            Invoke("StepControllerTravel");
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual("You finish waiting.", MessageLog.GetLast());
        }

        [TestCase(GamepadButton.East)] [TestCase(GamepadButton.Start)]
        [TestCase(GamepadButton.South)] [TestCase(GamepadButton.LeftShoulder)]
        public void StoppingDoesNotDispatchTheInterruptingButton(GamepadButton button)
        {
            SelectWait(2);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            var press = new GamepadState().WithButton(button);
            State(press); State(press);
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            State(new GamepadState());
            State(new GamepadState().WithButton(GamepadButton.East));
            Assert.AreEqual("You are already fully healed.", MessageLog.GetLast());
        }

        [Test] public void AStopWithTheMovementTriggerNeedsASecondPressToMove()
        {
            SelectWait(2);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            var held = new GamepadState {leftStick = Vector2.right, rightTrigger = 1};
            State(held); State(held);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            Assert.AreEqual(tick, turns.TickCount);
            State(new GamepadState()); State(held);
            Assert.AreEqual((11,10), zone.GetEntityPosition(player));
            Assert.Greater(turns.TickCount, tick);
        }

        [TestCase(Key.Period)] [TestCase(Key.Numpad5)] [TestCase(Key.D)] [TestCase(Key.RightArrow)]
        public void KeyboardStopMustBeReleasedBeforeItCanRepeat(Key key)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            void Send(KeyboardState keys)
            {
                InputSystem.QueueStateEvent(keyboard, keys);
                State(new GamepadState());
            }
            var held = new KeyboardState(key);
            Send(held); Send(held);
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
            Send(new KeyboardState()); Send(held);
            Assert.Greater(turns.TickCount, tick);
        }

        [TestCase(Key.LeftShift)] [TestCase(Key.RightArrow)]
        public void ReleasingOnlyPartOfTheStopChordDoesNotWait(Key other)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(other, Key.Period));
            State(new GamepadState());
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Period));
            State(new GamepadState());
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual((10,10), zone.GetEntityPosition(player));
        }

        [Test] public void DisconnectDuringLongWaitStopsWithoutAnotherTurn()
        {
            SelectWait(1);
            State(new GamepadState().WithButton(GamepadButton.South));
            State(new GamepadState());
            int tick = turns.TickCount;
            InputSystem.RemoveDevice(pad);
            InputSystem.Update();
            Invoke("Update");
            Assert.AreEqual("You stop.", MessageLog.GetLast());
            Assert.AreEqual(tick, turns.TickCount);
        }

        [Test] public void WaitMenuOpensWithoutSpendingTurn()
        {
            long tick=turns.TickCount;
            State(new GamepadState{leftTrigger=1}.WithButton(GamepadButton.East));
            Assert.AreEqual("ControllerMenu",Mode); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void AInteractsWithIndicatedCellWithoutWalking()
        {
            var chest=new Entity { BlueprintName="Chest" }; chest.AddPart(new PhysicsPart());
            chest.AddPart(new RenderPart { DisplayName="chest" }); chest.AddPart(new ContainerPart());
            zone.AddEntity(chest,11,10);
            State(new GamepadState{leftStick=Vector2.right});
            long tick=turns.TickCount;
            State(new GamepadState{leftStick=Vector2.right}.WithButton(GamepadButton.South));
            Assert.AreEqual("WorldActionMenuOpen",Mode);
            Assert.AreEqual((10,10),zone.GetEntityPosition(player)); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void RightStickEntersLookWithoutSpendingTurn()
        {
            long tick=turns.TickCount; State(new GamepadState{rightStick=Vector2.right});
            Assert.AreEqual("LookMode",Mode); Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void MenuConfirmHeldAcrossCloseDoesNotMoveOrCast()
        {
            State(new GamepadState().WithButton(GamepadButton.Start)); State(new GamepadState());
            State(new GamepadState().WithButton(GamepadButton.East));
            long tick=turns.TickCount;
            State(new GamepadState().WithButton(GamepadButton.East));
            Assert.AreEqual("Normal",Mode); Assert.AreEqual(tick,turns.TickCount);
        }
    }
}

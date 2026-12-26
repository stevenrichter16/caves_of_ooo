using System.Linq;
using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class ThrowCursorInputTests : FiftyWorldFixture
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        GameObject go;InputHandler input;Zone zone;Entity actor,item,target;TurnManager turns;
        [SetUp] public void SetupCursor()
        {
            zone=new Zone("throw-input");actor=Factory.CreateEntity("Player");item=Factory.CreateEntity("Dagger");
            actor.GetPart<InventoryPart>().AddObject(item);zone.AddEntity(actor,10,10);
            target=Factory.CreateEntity("MarlbackScrabbler");target.GetPart<BrainPart>().Passive=true;zone.AddEntity(target,13,10);
            for(int x=9;x<=15;x++)for(int y=9;y<=11;y++){zone.GetCell(x,y).IsVisible=true;zone.GetCell(x,y).Explored=true;}
            turns=new TurnManager();turns.AddEntity(actor);turns.ProcessUntilPlayerTurn();
            go=new GameObject("throw input fixture");input=go.AddComponent<InputHandler>();input.PlayerEntity=actor;input.CurrentZone=zone;input.TurnManager=turns;
        }
        [TearDown] public void CleanupCursor(){ActionResolutionGuard.SettlePendingAction(actor);AsciiFxBus.Clear();UnityEngine.Object.DestroyImmediate(go);}
        object Call(string name,params object[] args)=>typeof(InputHandler).GetMethod(name,Flags).Invoke(input,args);
        WorldCursorState Cursor=>(WorldCursorState)typeof(InputHandler).GetField("_worldCursorState",Flags).GetValue(input);
        void Begin()
        {
            var kind=typeof(InputHandler).GetNestedType("ThrowOriginKind",BindingFlags.NonPublic);
            Assert.True((bool)Call("BeginThrowTargeting",item,Enum.Parse(kind,"Inventory"),10,10,true,null));
        }
        InventoryPart QuickPack()
        {
            input.WorldActionMenuUI = go.AddComponent<WorldActionMenuUI>();
            var pack = actor.GetPart<InventoryPart>();
            foreach (var held in pack.Objects.ToArray()) pack.RemoveObject(held);
            return pack;
        }

        Entity CarryFlask(InventoryPart pack, int amount)
        {
            var flask = Factory.CreateEntity("LiquidFlask");
            var liquid = flask.GetPart<LiquidVesselPart>();
            liquid.LiquidId = "water";
            liquid.Volume = amount;
            pack.AddObject(flask);
            Assert.True(HandlingService.CanThrow(actor, flask, out string reason), reason);
            return flask;
        }

        string InputMode => typeof(InputHandler).GetField("_inputState", Flags).GetValue(input).ToString();
        Action QuickChoice(int index) =>
            ((System.Collections.Generic.List<Action>)typeof(InputHandler).GetField("_controllerMenuActions", Flags).GetValue(input))[index];

        [Test] public void QuickThrowBackRestoresTheSelectedFlaskThenPlayWithoutSpending()
        {
            var scope = new InputTestFixture();
            scope.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                var pack = QuickPack();
                var first = CarryFlask(pack, 2);
                var second = CarryFlask(pack, 11);
                int tick = turns.TickCount;
                void State(GamepadState value)
                {
                    InputSystem.QueueStateEvent(pad, value);
                    InputSystem.Update();
                    typeof(InputHandler).GetField("_lastMoveTime", Flags).SetValue(input, -999f);
                    Call("Update");
                }
                void Press(GamepadButton button)
                {
                    State(new GamepadState().WithButton(button));
                    State(default);
                }
                State(default);
                State(new GamepadState { leftTrigger = 1 });
                State(new GamepadState { leftTrigger = 1 }.WithButton(GamepadButton.RightShoulder));
                State(default);
                Assert.AreEqual("ControllerMenu", InputMode);
                Press(GamepadButton.DpadDown);
                Press(GamepadButton.South);
                Assert.AreEqual("ThrowTargeting", InputMode);
                Press(GamepadButton.East);
                Assert.AreEqual("ControllerMenu", InputMode);
                Assert.AreEqual("Throw " + second.GetDisplayName() + " (" + second.GetPart<LiquidVesselPart>().ToolMenuState() + ")", input.WorldActionMenuUI.HighlightedAction.Display);
                Press(GamepadButton.East);
                Assert.AreEqual("Normal", InputMode);
                Assert.AreEqual(tick, turns.TickCount);
                CollectionAssert.AreEqual(new[] {first,second}, pack.Objects);
                Assert.AreEqual(11, second.GetPart<LiquidVesselPart>().Volume);
            }
            finally { scope.TearDown(); }
        }

        [Test] public void QuickThrowRebuildFindsTheSameObjectAfterReorderAndContentChange()
        {
            var pack = QuickPack();
            var first = CarryFlask(pack, 2);
            var second = CarryFlask(pack, 11);
            Call("OpenControllerThrow");
            var select = QuickChoice(1);
            Call("CloseControllerMenu");
            select();
            pack.RemoveObject(first);
            pack.AddObject(first);
            second.GetPart<LiquidVesselPart>().Volume = 8;
            Call("CancelThrowTargeting");
            Assert.AreEqual("ControllerMenu", InputMode);
            Assert.AreEqual("Throw " + second.GetDisplayName() + " (" + second.GetPart<LiquidVesselPart>().ToolMenuState() + ")", input.WorldActionMenuUI.HighlightedAction.Display);
            StringAssert.Contains("8/12", input.WorldActionMenuUI.HighlightedAction.Display);
        }

        [Test] public void ThrowFocusRefreshesTheCarriedContentsWithoutATurnOrCursorMove()
        {
            var flask = CarryFlask(QuickPack(), 11);
            var kind = typeof(InputHandler).GetNestedType("ThrowOriginKind", BindingFlags.NonPublic);
            Assert.True((bool)Call("BeginThrowTargeting", flask, Enum.Parse(kind,"Inventory"), 10,10,true,null));
            StringAssert.Contains("11/12 water", string.Join(" ", Cursor.ThrowFocus.DetailLines));
            flask.GetPart<LiquidVesselPart>().Volume = 9;
            Call("RefreshThrowPreview", false);
            StringAssert.Contains("9/12 water", string.Join(" ", Cursor.ThrowFocus.DetailLines));
        }

        [TestCase(false)] [TestCase(true)]
        public void MovingQuickSourceToFloorNeverSubstitutesTheGroundItemOrTheOtherRow(bool afterSelection)
        {
            var pack = QuickPack();
            var flask = CarryFlask(pack, 11);
            var other = CarryFlask(pack, 2);
            int tick = turns.TickCount;
            Call("OpenControllerThrow");
            var select = QuickChoice(0);
            Call("CloseControllerMenu");
            if (afterSelection) select();
            pack.RemoveObject(flask);
            zone.AddEntity(flask, 10,10);
            if (afterSelection)
            {
                Cursor.SetPosition(13,10);
                Call("RefreshThrowPreview", true);
                Call("ConfirmThrowTarget");
            }
            else select();
            Assert.AreEqual("Normal", InputMode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.IsFalse(Cursor.Active);
            Assert.AreEqual((10,10), zone.GetEntityPosition(flask));
            Assert.AreSame(other, pack.Objects.Single());
        }

        [Test] public void QuickThrowDistinguishesLabelsAndStopsWhenTheChosenItemBecomesReserved()
        {
            var pack = QuickPack();
            var flask = CarryFlask(pack, 3);
            flask.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "For the journey" });
            int tick = turns.TickCount;
            Call("OpenControllerThrow");
            StringAssert.Contains("3/12 water) [For the journey]", input.WorldActionMenuUI.HighlightedAction.Display);
            var select = QuickChoice(0);
            Call("CloseControllerMenu");
            flask.AddPart(new LocalPorterReservationPart());
            select();
            Assert.AreEqual("Normal", InputMode);
            Call("OpenControllerThrow");
            Assert.AreEqual("Normal", InputMode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreSame(flask, pack.Objects.Single());
        }

        [TestCase(false)] [TestCase(true)]
        public void QuickThrowNamesAllEligibleCarriedBlueprintsWithTheSameLabelsAsOtherPickers(bool strong)
        {
            if (strong) actor.GetStat("Strength").BaseValue = 200;
            var pack = QuickPack();
            int checkedItems = 0;
            foreach (var bp in Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Handling") && b.Parts.ContainsKey("Physics")).ToArray())
            {
                var held = Factory.CreateEntity(bp.Name);
                if (!HandlingService.CanThrow(actor, held, out _)) continue;
                pack.AddObject(held);
                if (held.GetPart<PhysicsPart>().InInventory == actor && held.GetPart<PhysicsPart>().Takeable)
                {
                    Call("OpenControllerThrow");
                    Assert.AreEqual("ControllerMenu", InputMode, bp.Name);
                    var contents = held.GetPart<LiquidVesselPart>()?.ToolMenuState() ?? held.GetPart<WaterskinPart>()?.ToolMenuState();
                    var expected = "Throw " + held.GetDisplayName() + (contents == null ? "" : " (" + contents + ")");
                    Assert.AreEqual(expected, input.WorldActionMenuUI.HighlightedAction.Display, bp.Name);
                    Call("CloseControllerMenu");
                    checkedItems++;
                }
                pack.RemoveObject(held);
            }
            TestContext.WriteLine($"Checked {checkedItems} throwable blueprints at Strength {actor.GetStatValue("Strength", 0)}.");
            Assert.Greater(checkedItems, 1);
        }

        [Test] public void PreviewUsesKnownTraceAndExplainsBodyVersusGroundWithoutMutating()
        {
            var floor=Factory.CreateEntity("Dagger");zone.AddEntity(floor,12,10);int tick=turns.TickCount;
            var preview=ThrowPreview.Build(zone,actor,item,ThrowIntent.AtEntity(target,13,10),20,false,false);
            Assert.AreSame(target,preview.Trace.HitEntity);Assert.False(preview.Trace.Uncertain);
            Assert.That(preview.Description,Does.Contain("1 item"));Assert.That(preview.Description,Does.Contain("Body"));
            Assert.AreEqual(tick,turns.TickCount);Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
            var ground=ThrowPreview.Build(zone,actor,item,ThrowIntent.Ground(12,10),20,false,false);
            Assert.That(ground.Description,Does.Contain("Ground"));Assert.AreSame(floor,ground.Trace.HitEntity);
        }
        [Test] public void UnknownPreviewNamesNeitherHiddenOwnerNorHiddenObstruction()
        {
            target.GetPart<RenderPart>().Visible=false;zone.GetCell(12,10).IsVisible=false;
            var preview=ThrowPreview.Build(zone,actor,item,ThrowIntent.Ground(13,10),20,false,false);
            Assert.True(preview.Trace.Uncertain);Assert.That(preview.Description,Does.Not.Contain(target.GetDisplayName()));
            Assert.IsEmpty(preview.Splash);
        }
        [TestCase(GamepadButton.North,KeyCode.Tab)] [TestCase(GamepadButton.LeftShoulder,KeyCode.F)]
        public void TargetModeBindingsAreNativeAndDoNotSpendAnAction(GamepadButton button,KeyCode expected)
        {
            var scope=new InputTestFixture();scope.Setup();
            try
            {
                var pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();
                InputSystem.QueueStateEvent(pad,new GamepadState());InputSystem.Update();
                NativeGamepadInput.SetContext(GamepadInputContext.Targeting);
                InputSystem.QueueStateEvent(pad,new GamepadState());InputSystem.Update();int tick=turns.TickCount;
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));InputSystem.Update();
                Assert.True(InputHelper.GetKeyDown(expected));Assert.False(InputHelper.GetKeyDown(KeyCode.Return));Assert.AreEqual(tick,turns.TickCount);
            }
            finally{NativeGamepadInput.SetContext(GamepadInputContext.Menu);scope.TearDown();}
        }
        [Test] public void CancelAndReopenReturnsFreshBroadIntentWithoutTurnCost()
        {
            Begin();int tick=turns.TickCount;Call("ToggleThrowAim");Assert.True(Cursor.ThrowGroundAim);
            Call("CancelThrowTargeting");Assert.AreEqual(tick,turns.TickCount);Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
            Begin();Assert.False(Cursor.ThrowFocused);Assert.False(Cursor.ThrowGroundAim);
        }
        [Test] public void CursorCannotLeakInvisibleHostilityOrLootColors()
        {
            target.GetPart<BrainPart>().PersonalEnemies.Add(actor);
            var cell=zone.GetCell(13,10);cell.IsVisible=false;
            Assert.AreEqual(QudColorParser.Gray,WorldCursorRenderer.GetCursorColor(cell,actor));
            cell.IsVisible=true;target.GetPart<RenderPart>().Visible=false;
            Assert.AreEqual(QudColorParser.Gray,WorldCursorRenderer.GetCursorColor(cell,actor));
            target.GetPart<RenderPart>().Visible=true;
            Assert.AreEqual(QudColorParser.BrightRed,WorldCursorRenderer.GetCursorColor(cell,actor));
        }
        [TestCase(false)] [TestCase(true)]
        public void MeasuredSkillOpensFreeSourcePickerThenPreparesWithoutThrowing(bool manager)
        {
            var skills=actor.GetPart<SkillsPart>();skills.AddSkill(new Throwing_MeasuredThrow());
            var skill=skills.GetSkill("Throwing_MeasuredThrow");var ability=actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            int tick=turns.TickCount;
            if(manager)Call("ActivateAbilityByID",ability.ID);else Call("TryActivateAbility",actor.GetPart<ActivatedAbilitiesPart>().GetSlotForAbility(ability.ID));
            Assert.AreEqual("ThrowPopupOpen",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
            Assert.AreEqual(tick,turns.TickCount);Assert.Zero(ability.CooldownRemaining);
            Call("ExecuteThrowPopupSelection");Assert.True(Cursor.Active);Cursor.SetPosition(13,10);Call("RefreshThrowPreview",true);
            Call("ConfirmThrowTarget");Assert.True(Cursor.Active,"The paid preparation keeps its aim ready for the explicit throw.");Assert.Greater(turns.TickCount,tick);
            Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));Assert.True(actor.GetPart<ThrowingStatePart>().Prepared);
            Assert.AreEqual("ThrowTargeting",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
            Assert.AreEqual(13,Cursor.X);Assert.AreEqual(10,Cursor.Y);
            Assert.AreEqual(5,ability.CooldownRemaining);Assert.False(ActionResolutionGuard.IsUnstable);
        }
        [TestCase("keyboard")] [TestCase("deck-a")] [TestCase("deck-rt")]
        public void MeasuredPreparationKeepsExactAimAndNeedsAReleasedThenFreshConfirm(string device)
        {
            WithThrowInputs(device,(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");
                AssertPreparedAim(counter);
                Call("HandleThrowTargetingInput");
                Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item),"The same input update cannot prepare and launch.");
                press();Call("HandleThrowTargetingInput");
                Assert.AreEqual(1,counter.Turns,"A held confirm cannot pay a second action.");
                Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
                release();Call("HandleThrowTargetingInput");
                AssertPreparedAim(counter);
                press();Call("HandleThrowTargetingInput");
                Assert.False(actor.GetPart<InventoryPart>().Objects.Contains(item),"The fresh confirmation launches the selected unit.");
                Assert.NotNull(zone.GetEntityCell(item));Assert.AreEqual(1,actor.GetPart<ThrowingStatePart>().ThrowSerial);
                Assert.False(actor.GetPart<ThrowingStatePart>().Prepared);
                Assert.AreEqual("WaitingForFxResolution",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
                Call("HandleWaitingForFxResolution");
                Assert.AreEqual(2,counter.Turns,"Preparation and launch each cost exactly one action.");
                Assert.AreEqual(4,ThrowingRules.CooldownRemaining(actor,ThrowingRules.Measured));
                Assert.False(ActionResolutionGuard.IsUnstable);
            });
        }
        [TestCase("keyboard")] [TestCase("deck-a")]
        public void CancellingPreparedAimDoesNotLaunchOrSpendAnotherAction(string device)
        {
            WithThrowInputs(device,(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");Call("CancelThrowTargeting");
                Assert.AreEqual("Normal",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
                Assert.False(Cursor.Active);Assert.AreEqual(1,counter.Turns);
                Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));Assert.IsNull(zone.GetEntityCell(item));
                Assert.Zero(actor.GetPart<ThrowingStatePart>().ThrowSerial);
                Assert.True(actor.GetPart<ThrowingStatePart>().Prepared,"Leaving the free aiming UI preserves the existing paid preparation rules.");
                Assert.AreEqual(5,ThrowingRules.CooldownRemaining(actor,ThrowingRules.Measured));
                Assert.False(ActionResolutionGuard.IsUnstable);
            });
        }
        [TestCase("source")] [TestCase("target")] [TestCase("target-hidden")]
        public void LostPreparedSourceOrTargetCannotLaunchAtAReplacement(string invalid)
        {
            WithThrowInputs("keyboard",(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");
                var replacement=Factory.CreateEntity(invalid=="source"?"Dagger":"MarlbackScrabbler");
                if(invalid=="source")
                {actor.GetPart<InventoryPart>().RemoveObject(item);actor.GetPart<InventoryPart>().AddObject(replacement);}
                else if(invalid=="target")
                {zone.RemoveEntity(target);zone.AddEntity(replacement,13,10);}
                else target.GetPart<RenderPart>().Visible=false;
                int hp=replacement.GetStatValue("Hitpoints",0);
                press();Call("HandleThrowTargetingInput");
                Assert.AreEqual(1,counter.Turns,"An invalid retained selection must not launch an ordinary replacement shot.");
                Assert.Zero(actor.GetPart<ThrowingStatePart>().ThrowSerial);
                Assert.IsNull(zone.GetEntityCell(item));Assert.AreEqual(hp,replacement.GetStatValue("Hitpoints",0));
                if(invalid=="source")Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(replacement));
                else Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
                Assert.False(ActionResolutionGuard.IsUnstable);
            });
        }
        [TestCase("keyboard")] [TestCase("deck-a")]
        public void RetainedAimFollowsTheSameVisibleTargetAfterItMoves(string device)
        {
            WithThrowInputs(device,(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");
                Assert.True(zone.MoveEntity(target,14,11));
                var replacement=Factory.CreateEntity("MarlbackScrabbler");zone.AddEntity(replacement,13,10);
                Call("HandleThrowTargetingInput");
                Assert.True(Cursor.Active);Assert.AreEqual(14,Cursor.X);Assert.AreEqual(11,Cursor.Y);
                Assert.AreSame(target,actor.GetPart<ThrowingStatePart>().PreparedTarget);
                Assert.AreSame(item,actor.GetPart<ThrowingStatePart>().PreparedSource);
                Assert.AreEqual(1,counter.Turns);Assert.Zero(actor.GetPart<ThrowingStatePart>().ThrowSerial);
                Assert.That((string)Call("ThrowPhaseText"),Does.Contain("READY TO THROW"));
            });
        }
        [TestCase("out-of-range")] [TestCase("actor-moved")] [TestCase("target-cell-hidden")] [TestCase("target-dead")]
        public void InterruptedPreparationExitsReadyAimWithoutLaunching(string interruption)
        {
            WithThrowInputs("keyboard",(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");
                if(interruption=="out-of-range")
                {
                    int x=11+HandlingService.GetThrowRange(actor,item);Assert.True(zone.InBounds(x,10));
                    Assert.True(zone.MoveEntity(target,x,10));zone.GetCell(x,10).IsVisible=true;zone.GetCell(x,10).Explored=true;
                }
                else if(interruption=="actor-moved")Assert.True(zone.MoveEntity(actor,11,10));
                else if(interruption=="target-cell-hidden")zone.GetCell(13,10).IsVisible=false;
                else target.GetStat("Hitpoints").BaseValue=0;
                press();Call("HandleThrowTargetingInput");
                Assert.False(Cursor.Active);Assert.AreEqual("Normal",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
                Assert.AreEqual(1,counter.Turns);Assert.Zero(actor.GetPart<ThrowingStatePart>().ThrowSerial);
                Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));Assert.IsNull(zone.GetEntityCell(item));
                Assert.False(ActionResolutionGuard.IsUnstable);
            });
        }
        [TestCase("keyboard")] [TestCase("deck-a")]
        public void ReadyAimCannotRetargetOrSwitchToGround(string device)
        {
            WithThrowInputs(device,(press,release)=>
            {
                OpenMeasuredAim();Call("MoveThrowCursor",1,0);Assert.AreEqual(14,Cursor.X,"Unprepared aim remains freely selectable.");
                Call("MoveThrowCursor",-1,0);Call("ToggleThrowAim");Assert.True(Cursor.ThrowGroundAim);
                Call("ToggleThrowAim");Assert.False(Cursor.ThrowGroundAim);
                var counter=new ThrowInputTurnProbe();actor.AddPart(counter);press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");
                Call("MoveThrowCursor",1,0);Call("ToggleThrowAim");
                AssertPreparedAim(counter);Assert.False(Cursor.ThrowGroundAim,"Ready confirmation is still the exact prepared owner, never ground aim.");
            });
        }
        [TestCase(false)] [TestCase(true)]
        public void MeasuredPromptSeparatesPrepareFromReadyThrowWithDeviceSpecificConfirmation(bool pad)
        {
            OpenMeasuredAim();
            string phase=(string)Call("ThrowPhaseText"),hint=(string)Call("ThrowActionHint",pad);
            Assert.That(phase,Does.Contain("1/2").And.Contain("PREPARE").And.Contain("1 turn"));
            Assert.That(hint,Does.Contain(pad?"A / RT":"Enter").And.Contain("confirm"));
            Call("ConfirmThrowTarget");
            phase=(string)Call("ThrowPhaseText");hint=(string)Call("ThrowActionHint",pad);
            Assert.That(phase,Does.Contain("2/2").And.Contain("READY TO THROW").And.Contain("no wait"));
            Assert.That(hint,Does.Contain(pad?"A / RT":"Enter").And.Contain("throw (1 turn)").And.Contain("cancel"));
            Assert.That(hint,Does.Not.Contain("aim"));
            Call("CancelThrowTargeting");Begin();Assert.IsEmpty((string)Call("ThrowPhaseText"),"Ordinary throws must not advertise a prepared bonus or second phase.");
        }
        [Test] public void PeriodWhilePreparedAimDoesNotWaitOrAutomaticallyThrow()
        {
            WithThrowInputs("keyboard",(press,release)=>
            {
                OpenMeasuredAim();var counter=new ThrowInputTurnProbe();actor.AddPart(counter);
                press();Call("HandleThrowTargetingInput");AssertPreparedAim(counter);
                release();Call("HandleThrowTargetingInput");
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Period));InputSystem.Update();Call("HandleThrowTargetingInput");
                AssertPreparedAim(counter);Assert.Zero(actor.GetPart<ThrowingStatePart>().ThrowSerial);
                release();Call("HandleThrowTargetingInput");press();Call("HandleThrowTargetingInput");
                Assert.False(actor.GetPart<InventoryPart>().Objects.Contains(item),"The explicit fresh confirmation, not waiting, launches the retained throw.");
                Call("HandleWaitingForFxResolution");Assert.AreEqual(2,counter.Turns);
            });
        }
        [Test]
        public void RecoveryRefusalExplainsTheStepWithoutNamingPackItemsOrSpendingTime()
        {
            var skill = new Throwing_RecoveringStep();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            var ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            var probe = new ThrowInputTurnProbe();
            actor.AddPart(probe);
            Call("ActivateAbilityByID", ability.ID);
            Assert.That(MessageLog.GetLast(), Does.Contain("clear").And.Contain("adjacent")
                .And.Contain("you threw").And.Contain("pickup").And.Not.Contain("dagger"));
            Assert.Zero(probe.Turns);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreSame(actor, item.GetPart<PhysicsPart>().InInventory);
        }

        void OpenMeasuredAim()
        {
            actor.GetPart<SkillsPart>().AddSkill(new Throwing_MeasuredThrow());
            var skill=actor.GetPart<SkillsPart>().GetSkill(ThrowingRules.Measured);
            var ability=actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Call("ActivateAbilityByID",ability.ID);Call("ExecuteThrowPopupSelection");
            Cursor.SetPosition(13,10);Call("RefreshThrowPreview",true);
        }
        void AssertPreparedAim(ThrowInputTurnProbe counter)
        {
            Assert.True(Cursor.Active,"Do not discard the aim after the paid preparation.");
            Assert.AreEqual("ThrowTargeting",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
            Assert.AreEqual(13,Cursor.X);Assert.AreEqual(10,Cursor.Y);
            var state=actor.GetPart<ThrowingStatePart>();Assert.True(state.Prepared);
            Assert.AreSame(item,state.PreparedSource);Assert.AreSame(target,state.PreparedTarget);
            Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));Assert.AreEqual(1,counter.Turns);
            Assert.False(ActionResolutionGuard.IsUnstable);
        }
        void WithThrowInputs(string device,Action<Action,Action> scenario)
        {
            var scope=new InputTestFixture();scope.Setup();
            try
            {
                if(device=="keyboard")
                {
                    var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
                    Action release=()=>{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();};
                    Action press=()=>{InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));InputSystem.Update();};
                    release();scenario(press,release);
                }
                else
                {
                    var pad=InputSystem.AddDevice<Gamepad>();pad.MakeCurrent();
                    Action release=()=>{InputSystem.QueueStateEvent(pad,new GamepadState());InputSystem.Update();InputHelper.GetKey(KeyCode.None);};
                    Action press=()=>{InputSystem.QueueStateEvent(pad,device=="deck-a"?new GamepadState().WithButton(GamepadButton.South):new GamepadState{rightTrigger=1});InputSystem.Update();InputHelper.GetKey(KeyCode.None);};
                    release();NativeGamepadInput.SetContext(GamepadInputContext.Targeting);release();scenario(press,release);
                }
            }
            finally{NativeGamepadInput.SetContext(GamepadInputContext.Menu);scope.TearDown();}
        }
        Entity SplashNeighbor()
        {
            var neighbor = AbilityClarityTestSupport.Actor("visitor");
            neighbor.Tags.Remove("Player");
            Assert.True(zone.AddEntity(neighbor, 13, 11));
            target.GetPart<BrainPart>().SetPersonallyHostile(actor, false);
            Assert.True(FactionManager.IsHostile(actor, target));
            Assert.False(FactionManager.IsHostile(actor, neighbor));
            return neighbor;
        }

        [Test]
        public void AnEnemyUnderCalmChangesThePreviewEvenWithoutMoving()
        {
            var brain = target.GetPart<BrainPart>();
            brain.SetPersonallyHostile(actor, false);
            AimTonic("FrostTonic");
            var aim = ThrowIntent.AtEntity(target, 13, 10);
            var before = ThrowPreview.Build(zone, actor, item, aim, 20, false, false);
            Assert.True(before.IsCurrent(zone, actor, 13, 10));
            Assert.Zero(before.Bystanders.Count);
            brain.PushGoal(new NoFightGoal(9, wander: false) { BreakOnDamage = true });
            Assert.False(before.IsCurrent(zone, actor, 13, 10));
            var now = ThrowPreview.Build(zone, actor, item, aim, 20, false, false);
            Assert.AreEqual(1, now.Bystanders.Count);
            Assert.AreSame(target, now.Bystanders[0].owner);
        }

        void AimTonic(string blueprint, string brew = null)
        {
            item = Factory.CreateEntity(blueprint);
            if (brew != null) item.AddPart(new BrewItemPart { Form = "Throwable", EffectsRaw = brew });
            Assert.True(actor.GetPart<InventoryPart>().AddObject(item));
            Begin();
            Cursor.SetPosition(13, 10);
            Call("RefreshThrowPreview", true);
            Assert.AreSame(target, Cursor.ThrowPreview.Trace.HitEntity);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FrostAsksOnceForVisibleDirectOrSplashRiskBeforeSpending(bool direct)
        {
            var recipient = direct ? target : SplashNeighbor();
            if (direct) Assert.True(target.GetPart<BrainPart>().SetPartyLeader(actor));
            var counter = new ThrowInputTurnProbe();
            actor.AddPart(counter);
            AimTonic("FrostTonic");
            Call("ConfirmThrowTarget");
            Assert.AreEqual("AwaitingAttackConfirm", InputMode);
            StringAssert.Contains(recipient.GetDisplayName(), (string)Call("AttackQuestion", recipient));
            Assert.Zero(counter.Turns);
            Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
            Call("ResolveAttackConfirmation", false);
            Assert.AreEqual("ThrowTargeting", InputMode);
            Assert.Zero(counter.Turns);
            Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.False(recipient.HasEffect<FrozenEffect>());
            Call("ConfirmThrowTarget");
            Assert.AreEqual("AwaitingAttackConfirm", InputMode);
            Call("ResolveAttackConfirmation", true);
            Assert.AreEqual("WaitingForFxResolution", InputMode);
            Assert.False(actor.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.True(recipient.HasEffect<FrozenEffect>());
            Call("HandleWaitingForFxResolution");
            Assert.AreEqual(1, counter.Turns);
        }

        [TestCase("moved")]
        [TestCase("replaced")]
        [TestCase("hidden")]
        [TestCase("dropped")]
        [TestCase("dose changed")]
        public void AnOldYesCannotLaunchIntoChangedSplash(string change)
        {
            var neighbor = SplashNeighbor();
            AimTonic("WaterTonic", "Stoneskin:1;Poisoned:1");
            var tick = turns.TickCount;
            Call("ConfirmThrowTarget");
            Assert.AreEqual("AwaitingAttackConfirm", InputMode);
            if (change == "moved") zone.MoveEntity(neighbor, 12, 11);
            if (change == "hidden") neighbor.GetPart<RenderPart>().Visible = false;
            if (change == "dose changed") item.GetPart<BrewItemPart>().EffectsRaw = "Bleeding:2";
            if (change == "dropped")
            {
                Assert.True(actor.GetPart<InventoryPart>().RemoveObject(item));
                Assert.True(zone.AddEntity(item, 10, 10));
            }
            if (change == "replaced")
            {
                zone.RemoveEntity(neighbor);
                SplashNeighbor();
            }
            Call("ResolveAttackConfirmation", true);
            Assert.AreEqual("Normal", InputMode);
            Assert.AreEqual(tick, turns.TickCount);
            if (change == "dropped") Assert.AreSame(zone.GetEntityCell(actor), zone.GetEntityCell(item));
            else Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(item));
            Assert.False(target.HasEffect<PoisonedEffect>());
        }

        [TestCase("HealingTonic", "aid")]
        [TestCase("WaterTonic", "water")]
        [TestCase("WaterTonic", "protection")]
        [TestCase("FrostTonic", "fog")]
        [TestCase("FrostTonic", "hidden")]
        [TestCase("FrostTonic", "focus")]
        public void NoExtraQuestionForAidOrAnUndisclosedOrExcludedBystander(string tonic, string situation)
        {
            var neighbor = SplashNeighbor();
            if (situation == "fog") zone.GetEntityCell(neighbor).IsVisible = false;
            if (situation == "hidden") neighbor.GetPart<RenderPart>().Visible = false;
            AimTonic(tonic, situation == "protection" ? "Stoneskin:1" : null);
            if (situation == "focus")
            {
                Assert.True(actor.GetPart<SkillsPart>().AddSkill(new Throwing_FocusedSplash()));
                Call("ToggleThrowFocus");
                Assert.True(Cursor.ThrowFocused);
            }
            Call("ConfirmThrowTarget");
            Assert.AreEqual("WaitingForFxResolution", InputMode);
            if (situation == "focus") Assert.False(neighbor.HasEffect<FrozenEffect>());
        }

        [Test] public void VisibleImpactDoesNotPromiseUnobservedSplashCoverage()
        {
            var tonic=Factory.CreateEntity("WaterTonic");zone.GetCell(13,11).IsVisible=false;
            var preview=ThrowPreview.Build(zone,actor,tonic,ThrowIntent.Ground(13,10),20,false,false);
            Assert.False(preview.Trace.Uncertain);Assert.That(preview.Description,Does.Contain("Unseen splash cells are uncertain"));
            var hidden=Factory.CreateEntity("StoneWall");zone.AddEntity(hidden,13,11);
            Assert.AreEqual(preview.Description,ThrowPreview.Build(zone,actor,tonic,ThrowIntent.Ground(13,10),20,false,false).Description);
        }
        [Test] public void PreviewDoesNotNameAStaleOrUnrenderedOwnerInAKnownCell()
        {
            var secret=new Entity{ID="secret-owner",BlueprintName="secret machinery"};
            secret.AddPart(new PhysicsPart{ThrowHeight=2.4f,Solid=true});zone.AddEntity(secret,12,10);
            var preview=ThrowPreview.Build(zone,actor,item,ThrowIntent.AtEntity(target,13,10),20,false,false);
            Assert.AreSame(target,preview.Trace.HitEntity,"Unrendered owners cannot steer a known preview.");
            Assert.That(preview.Description,Does.Not.Contain("secret machinery"));
            secret.AddPart(new RenderPart{Visible=true});
            Assert.AreSame(secret,ThrowPreview.Build(zone,actor,item,ThrowIntent.AtEntity(target,13,10),20,false,false).Trace.HitEntity);
            zone.RemoveEntity(target);
            var stale=ThrowPreview.Build(zone,actor,item,ThrowIntent.AtEntity(target,13,10),20,false,false);
            Assert.That(stale.Description,Does.Not.Contain(target.GetDisplayName()));
        }
        [Test] public void NewlyVisibleFrontierRefreshesCachedPreviewWithoutAnEntityOrTurnChange()
        {
            zone.GetCell(12,10).IsVisible=false;Begin();Cursor.SetPosition(13,10);Call("RefreshThrowPreview",true);
            Assert.True(Cursor.ThrowPreview.Trace.Uncertain);
            int version=zone.EntityVersion,tick=turns.TickCount;
            zone.GetCell(12,10).IsVisible=true;Call("RefreshThrowPreview",false);
            Assert.False(Cursor.ThrowPreview.Trace.Uncertain);Assert.AreSame(target,Cursor.ThrowPreview.Trace.HitEntity);
            Assert.AreEqual(version,zone.EntityVersion);Assert.AreEqual(tick,turns.TickCount);
        }
        [Test] public void PendingActionChargesItsOriginalActorIfAdapterReferenceChanges()
        {
            var spy=new ThrowInputTurnProbe();actor.AddPart(spy);Call("HoldThrowAction");
            var replacement=Factory.CreateEntity("Player");zone.AddEntity(replacement,12,11);input.PlayerEntity=replacement;
            Call("EndTurnAndProcess");Assert.AreEqual(1,spy.Turns,"The actor who committed the throw owes the action.");
            Assert.False(ActionResolutionGuard.IsUnstable);
        }
        [TestCase("missing-render", false)]
        [TestCase("unexplored", false)]
        [TestCase("hidden", false)]
        [TestCase("visible", true)]
        [TestCase("moved", false)]
        public void OrdinaryWorldThrowPickerOffersOnlyCurrentlyKnownSources(string state, bool expected)
        {
            var floor=Factory.CreateEntity("Dagger");
            Assert.True(zone.AddEntity(floor,11,10));
            var source=zone.GetCell(11,10);
            if(state=="missing-render") floor.RemovePart(floor.GetPart<RenderPart>());
            if(state=="unexplored") source.Explored=false;
            if(state=="hidden") floor.GetPart<RenderPart>().Visible=false;
            if(state=="moved") Assert.True(zone.MoveEntity(floor,12,11));
            int tick=turns.TickCount,energy=turns.GetEnergy(actor);
            var offered=(System.Collections.IList)Call("GetVisibleThrowableWorldItems",11,10);
            Assert.AreEqual(expected,offered.Contains(floor),"Ordinary source selection must obey the same visible-owner contract as the skill picker and preview.");
            if(state=="moved")
                Assert.True(((System.Collections.IList)Call("GetVisibleThrowableWorldItems",12,11)).Contains(floor),"A moved visible source remains available at its actual current cell.");
            Assert.AreEqual(tick,turns.TickCount);Assert.AreEqual(energy,turns.GetEnergy(actor));
            Assert.IsNull(floor.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(state=="moved"?zone.GetCell(12,11):source,zone.GetEntityCell(floor));
        }
        sealed class ThrowInputTurnProbe:Part
        {public int Turns;public override bool HandleEvent(GameEvent e){if(e.ID=="EndTurn")Turns++;return true;}}
    }
}

using CavesOfOoo.Core.Anatomy;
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
    public sealed class VaultCursorInputTests
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        GameObject go;InputHandler input;Entity actor;Zone zone;ActivatedAbility ability;TurnManager turns;
        [SetUp] public void Setup()
        {
            AbilityClarityTestSupport.Reset();actor=AbilityClarityTestSupport.Actor();zone=new Zone();zone.AddEntity(actor,10,10);
            for(int y=8;y<=12;y++)for(int x=8;x<=12;x++)zone.GetCell(x,y).IsVisible=true;
            actor.GetPart<SkillsPart>().AddSkill(new Acrobatics_Vault());ability=actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Find(a=>a.Command=="CommandVault");
            turns=new TurnManager();turns.AddEntity(actor);turns.ProcessUntilPlayerTurn();
            go=new GameObject("vault input fixture");input=go.AddComponent<InputHandler>();input.PlayerEntity=actor;input.CurrentZone=zone;input.TurnManager=turns;
        }
        [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(go);SkillRegistry.ResetForTests();MessageLog.Clear();}
        object Call(string name,params object[] args){var m=typeof(InputHandler).GetMethod(name,Flags);Assert.NotNull(m,name);return m.Invoke(input,args);}
        WorldCursorState Cursor=>(WorldCursorState)typeof(InputHandler).GetField("_worldCursorState",Flags).GetValue(input);
        [TestCase(false)] [TestCase(true)]
        public void HotbarActivationUsesCursorEvenForOldSavedDirectionMetadata(bool legacy)
        {
            if(legacy)ability.TargetingMode=AbilityTargetingMode.DirectionLine;
            Call("TryActivateAbility",0);Assert.True(Cursor.Active);Assert.AreEqual(WorldCursorMode.AbilityTarget,Cursor.Mode);Assert.AreEqual(2,Cursor.MaxRange);
            int tick=turns.TickCount;Call("ExitVaultTargeting");Assert.False(Cursor.Active);Assert.AreEqual(tick,turns.TickCount);Assert.Zero(ability.CooldownRemaining);
        }
        [Test] public void InvalidCursorConfirmationKeepsSelectionAndCostsNothing()
        {
            Call("TryActivateAbility",0);int tick=turns.TickCount;Cursor.SetPosition(13,10);Call("ConfirmVaultTarget");
            Assert.True(Cursor.Active);Assert.AreEqual((10,10),zone.GetEntityPosition(actor));Assert.AreEqual(tick,turns.TickCount);Assert.Zero(ability.CooldownRemaining);
        }
        [TestCase(false)] [TestCase(true)]
        public void FriendlyConfirmationPrecedesAnyMovementAndDeclineIsFree(bool confirm)
        {
            var npc=AbilityClarityTestSupport.Actor();npc.ID="neutral-vault-target";npc.Tags.Remove("Player");zone.AddEntity(npc,12,10);
            Call("TryActivateAbility",0);Cursor.SetPosition(12,10);int tick=turns.TickCount;
            Call("ConfirmVaultTarget");
            Assert.AreEqual("AwaitingAttackConfirm",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));Assert.AreEqual(tick,turns.TickCount);
            Call("ResolveAttackConfirmation",confirm);
            Assert.False(Cursor.Active);Assert.AreEqual(confirm?(11,10):(10,10),zone.GetEntityPosition(actor));
            if(!confirm){Assert.AreEqual(tick,turns.TickCount);Assert.Zero(ability.CooldownRemaining);}
            else Assert.Greater(ability.CooldownRemaining,0);
        }
        [Test] public void UnboundManagerActivationUsesSameCursor()
        {Call("ActivateAbilityByID",ability.ID);Assert.True(Cursor.Active);Assert.AreEqual(WorldCursorMode.AbilityTarget,Cursor.Mode);}
        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void GamepadMovesVaultCursorThenAConfirmsOrBCancels(bool dpad, bool cancel)
        {
            var devices = new InputTestFixture(); devices.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
                void State(GamepadState state) { InputSystem.QueueStateEvent(pad,state); InputSystem.Update(); }
                State(new GamepadState()); NativeGamepadInput.SetContext(GamepadInputContext.Targeting); State(new GamepadState());
                Call("TryActivateAbility",0); int tick=turns.TickCount;
                for(int i=0;i<2;i++)
                {
                    State(dpad ? new GamepadState().WithButton(GamepadButton.DpadRight) : new GamepadState {leftStick=Vector2.right});
                    Call("HandleVaultTargeting");
                    State(new GamepadState()); Call("HandleVaultTargeting");
                }
                Assert.AreEqual(12,Cursor.X,"Stick or D-pad moves the selector without pressing A.");
                Assert.AreEqual((10,10),zone.GetEntityPosition(actor)); Assert.AreEqual(tick,turns.TickCount);
                State(new GamepadState().WithButton(cancel ? GamepadButton.East : GamepadButton.South));
                Call("HandleVaultTargeting");
                Assert.False(Cursor.Active); Assert.AreEqual(cancel?(10,10):(12,10),zone.GetEntityPosition(actor));
                if(cancel) { Assert.Zero(ability.CooldownRemaining); Assert.AreEqual(tick,turns.TickCount); }
                else { Assert.Greater(ability.CooldownRemaining,0); Assert.AreEqual(tick+10,turns.TickCount); }
            }
            finally { NativeGamepadInput.SetContext(GamepadInputContext.Menu); devices.TearDown(); }
        }

        [Test]
        public void ControllerDirectionCueCannotReplaceTheVaultCursor()
        {
            var devices = new InputTestFixture(); devices.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>(); pad.MakeCurrent();
                InputSystem.QueueStateEvent(pad, new GamepadState()); InputSystem.Update();
                NativeGamepadInput.SetContext(GamepadInputContext.Targeting);
                InputSystem.QueueStateEvent(pad, new GamepadState()); InputSystem.Update();
                Call("TryActivateAbility", 0); Cursor.SetPosition(12, 10);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right }); InputSystem.Update();
                Assert.True(NativeGamepadInput.TrySelectedDirection(out _, out _), "actual pad direction is active");
                Call("RefreshControllerDirectionCue");
                var cue = (WorldCursorState)typeof(InputHandler).GetField("_controllerDirectionCue", Flags).GetValue(input);
                Assert.False(cue.Active, "The ordinary one-cell cue must not overwrite Vault's two-cell target.");
                Assert.True(Cursor.Active); Assert.AreEqual(12, Cursor.X);
                Call("ExitVaultTargeting");
                Call("RefreshControllerDirectionCue");
                Assert.True(cue.Active, "Counter: outside Vault the normal direction cue still works.");
            }
            finally { NativeGamepadInput.SetContext(GamepadInputContext.Menu); devices.TearDown(); }
        }

        [Test] public void UnseenTargetCannotRevealOrAttack()
        {Call("TryActivateAbility",0);Cursor.SetPosition(12,10);zone.GetCell(12,10).IsVisible=false;Call("ConfirmVaultTarget");Assert.True(Cursor.Active);Assert.AreEqual((10,10),zone.GetEntityPosition(actor));Assert.Zero(ability.CooldownRemaining);}
    }

    // Exercise the same command boundary as keyboard, controller and the ability manager.
    public sealed class AdjacentAttackConfirmationTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        InputHandler input;
        Entity actor, other;
        Zone zone;
        TurnManager turns;
        ActivatedAbility ability;
        int tick;
        Cell East => zone.GetCell(11,10);
        string Mode => typeof(InputHandler).GetField("_inputState", Flags).GetValue(input).ToString();
        void Call(string name, params object[] args) => typeof(InputHandler).GetMethod(name, Flags).Invoke(input, args);

        [SetUp] public void Setup()
        {
            AbilityClarityTestSupport.Reset();
            actor = AbilityClarityTestSupport.Actor();
            other = AbilityClarityTestSupport.Actor("local farmer");
            other.Tags.Remove("Player");
            other.AddPart(new BrainPart());
            zone = new Zone();
            zone.AddEntity(actor,10,10);
            zone.AddEntity(other,11,10);
            East.IsVisible = East.Explored = true;
            turns = new TurnManager();
            turns.AddEntity(actor);
            turns.ProcessUntilPlayerTurn();
            tick = turns.TickCount;
            input = new GameObject("adjacent attack").AddComponent<InputHandler>();
            input.PlayerEntity = actor;
            input.CurrentZone = zone;
            input.TurnManager = turns;
        }

        [TearDown] public void Cleanup()
        {
            UnityEngine.Object.DestroyImmediate(input.gameObject);
            SkillRegistry.ResetForTests();
            MessageLog.Clear();
        }

        static Entity Equip(Entity owner, string attributes)
        {
            var body = new Body();
            owner.AddPart(body);
            body.SetBody(AnatomyFactory.CreateHumanoid());
            var item = new Entity { ID = owner.ID + "-item" };
            item.AddPart(new RenderPart { DisplayName = "test item" });
            item.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
            item.AddPart(new MeleeWeaponPart { BaseDamage = "1d2", Attributes = attributes });
            item.AddPart(new EquippablePart { Slot = "Hand" });
            owner.GetPart<InventoryPart>().EquipToBodyPart(item,body.GetParts().Find(p => p.Type == "Hand"));
            return item;
        }

        void Choose(BaseSkillPart skill, string equipment = "Piercing")
        {
            if (equipment != null) Equip(actor,equipment);
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Call("ActivateAbilityByID",ability.ID);
            Assert.AreEqual("AwaitingDirection",Mode);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),1,0,East);
        }

        void Unspent(string expected = "Normal")
        {
            Assert.AreEqual(expected,Mode);
            Assert.AreEqual(tick,turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
        }

        [TestCase(typeof(ShortBlades_Shank),"Piercing")]
        [TestCase(typeof(ShortBlades_Flurry),"Piercing")]
        [TestCase(typeof(ShortBlades_Backstab),"Piercing")]
        [TestCase(typeof(LongBlades_FollowThrough),"LongBlades")]
        [TestCase(typeof(Axe_HookAndDrag),"Axe")]
        [TestCase(typeof(Axe_RendArmor),"Axe")]
        [TestCase(typeof(Cudgel_Conk),"Cudgel")]
        [TestCase(typeof(Cudgel_Slam),"Cudgel")]
        [TestCase(typeof(Cudgel_Disarm),"Cudgel")]
        [TestCase(typeof(Cryomancy_Frostbind),null)]
        public void AskBeforeAnAttackAndCancelForFree(Type type, string equipment)
        {
            var held = Equip(other,"Axe");
            Choose((BaseSkillPart)Activator.CreateInstance(type),equipment);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",false);
            Unspent();
            Assert.AreSame(held,SkillCombatHelpers.FindEquippedWeaponOfClass(other,"Axe").ParentEntity);
            Assert.AreSame(East,zone.GetEntityCell(other));
        }

        [TestCase("companion")] [TestCase("foe")] [TestCase("neutral")]
        public void OnlyEnemiesSkipTheQuestionAndConfirmationUsesTheSkill(string relationship)
        {
            var brain = other.GetPart<BrainPart>();
            if (relationship == "companion") Assert.True(brain.SetPartyLeader(actor));
            if (relationship == "foe") brain.SetPersonallyHostile(actor,false);
            Choose(new ShortBlades_Flurry());
            if (relationship != "foe")
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual("Normal",Mode);
            Assert.Greater(ability.CooldownRemaining,0);
            Assert.AreEqual(tick+10,turns.TickCount);
        }

        [TestCase("replace")] [TestCase("shift")] [TestCase("lose sight")] [TestCase("forget")]
        [TestCase("new zone")] [TestCase("new actor")] [TestCase("cooldown")] [TestCase("change command")]
        public void NeverTransferConsent(string change)
        {
            Choose(new ShortBlades_Flurry());
            Unspent("AwaitingAttackConfirm");
            var replacement = AbilityClarityTestSupport.Actor("someone else");
            switch (change)
            {
                case "replace": zone.RemoveEntity(other); zone.AddEntity(replacement,11,10); break;
                case "shift": zone.MoveEntity(actor,10,11); break;
                case "lose sight": East.IsVisible = false; break;
                case "forget": actor.GetPart<ActivatedAbilitiesPart>().RemoveAbility(ability.ID); break;
                case "new zone": input.CurrentZone = new Zone(); break;
                case "new actor": input.PlayerEntity = replacement; break;
                case "cooldown": ability.CooldownRemaining = 7; break;
                case "change command": ability.Command = "CommandShank"; break;
            }
            Call("ResolveAttackConfirmation",true);
            if (change == "cooldown") { Assert.AreEqual(7,ability.CooldownRemaining); ability.CooldownRemaining = 0; }
            Unspent();
            Assert.AreEqual(100,replacement.GetStatValue("Hitpoints"));
        }

        sealed class BeforeSkill : Part
        {
            public override string Name => "BeforeSkill";
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "CommandFlurry") Change();
                return true;
            }
        }

        [TestCase("replacement")] [TestCase("hide")] [TestCase("new equipment")] [TestCase("foe leaves")]
        public void EarlierEventHandlersCannotRedirectAnAttack(string change)
        {
            var replacement = AbilityClarityTestSupport.Actor("visitor");
            replacement.Tags.Remove("Player");
            if (change == "foe leaves") other.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            int observed = 0;
            var before = new BeforeSkill { Change = () => {
                observed++;
                if (change == "hide") other.GetPart<RenderPart>().Visible = false;
                else if (change == "new equipment") Equip(actor,"Piercing");
                else { zone.RemoveEntity(other); zone.AddEntity(replacement,11,10); }
            }};
            actor.AddPart(before);
            actor.Parts.Remove(before);
            actor.Parts.Insert(0,before);
            Choose(new ShortBlades_Flurry(),change == "new equipment" ? null : "Piercing");
            if (change == "hide" || change == "replacement")
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual(1,observed);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(tick,turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(100,replacement.GetStatValue("Hitpoints"));
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            StringAssert.Contains("changed",MessageLog.GetLast());
        }

        [TestCase("dark")] [TestCase("hidden")] [TestCase("unexplored")] [TestCase("empty")]
        public void ConcealedAndEmptyContactsHaveTheSameFreeRefusal(string kind)
        {
            if (kind == "dark") East.IsVisible = false;
            if (kind == "unexplored") East.Explored = false;
            if (kind == "hidden") other.GetPart<RenderPart>().Visible = false;
            if (kind == "empty") zone.RemoveEntity(other);
            Choose(new ShortBlades_Flurry());
            Unspent();
            Assert.AreEqual("No visible target there.",MessageLog.GetLast());
        }

        [Test] public void VisibleContactCanBelongToAWiderBody()
        {
            zone.RemoveEntity(other);
            other.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(other,12,10));
            zone.GetCell(12,10).IsVisible = false;
            Choose(new ShortBlades_Flurry());
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",false);
            Unspent();
        }

        [Test] public void NoMatchingEquipmentKeepsTheSpecificRefusal()
        {
            Choose(new ShortBlades_Shank(),null);
            Unspent();
            StringAssert.Contains("piercing",MessageLog.GetLast());
        }

        [Test] public void UnarmedContactDoesNotAskForPermissionToDisarm()
        {
            Choose(new Cudgel_Disarm(),"Cudgel");
            Unspent();
            StringAssert.Contains("no weapon",MessageLog.GetLast());
        }

        [TestCase(typeof(Acrobatics_Tumble))] [TestCase(typeof(Hospitality_ExtendCloth))]
        [TestCase(typeof(Persuasion_Dismiss))] [TestCase(typeof(Persuasion_Recruit))]
        [TestCase(typeof(Pyromancy_Hearthwarm))] [TestCase(typeof(Pyromancy_KindleFlame))]
        public void OtherActionsAreNotSingleTargetAttacks(Type type)
        {
            Choose((BaseSkillPart)Activator.CreateInstance(type),null);
            Assert.AreNotEqual("AwaitingAttackConfirm",Mode);
        }
    }
}

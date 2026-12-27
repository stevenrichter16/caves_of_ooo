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
            for(int y=8;y<=12;y++)for(int x=8;x<=12;x++)zone.GetCell(x,y).Explored=zone.GetCell(x,y).IsVisible=true;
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

        sealed class ChangeOnDispatch : Part
        {
            public override string Name=>"VaultChangeOnDispatch";
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if(e.ID=="CommandVault") Change();
                return true;
            }
        }

        [Test]
        public void LandingOnAPeacefulEnemyAsksBeforeAttacking()
        {
            var enemy = AbilityClarityTestSupport.Actor("shambler");
            enemy.Tags.Remove("Player");
            var brain = new BrainPart();
            enemy.AddPart(brain);
            Assert.True(zone.AddEntity(enemy, 12, 10));
            brain.CurrentZone = zone;
            brain.SetPersonallyHostile(actor, false);
            brain.PushGoal(new NoFightGoal(9, wander: false) { BreakOnDamage = true });
            Assert.True(FactionManager.IsHostile(actor, enemy));
            int start = turns.TickCount;
            Call("TryActivateAbility", 0);
            Cursor.SetPosition(12, 10);
            Call("ConfirmVaultTarget");
            Assert.AreEqual("AwaitingAttackConfirm", typeof(InputHandler).GetField("_inputState", Flags).GetValue(input).ToString());
            Call("ResolveAttackConfirmation", false);
            Assert.AreEqual(start, turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual((10, 10), zone.GetEntityPosition(actor));
        }

        [TestCase("hidden")] [TestCase("lost sight")] [TestCase("changed on dispatch")]
        [TestCase("new bystander")] [TestCase("empty on dispatch")] [TestCase("new origin")]
        public void VaultObservation_NeverTransferAnAttackOrRevealAConcealedOccupant(string kind)
        {
            var npc=AbilityClarityTestSupport.Actor("unseen witness");
            npc.Tags.Remove("Player");
            if(kind!="new bystander")zone.AddEntity(npc,12,10);
            if(kind=="hidden")npc.GetPart<RenderPart>().Visible=false;
            var before=new ChangeOnDispatch { Change=()=>{
                if(kind=="changed on dispatch") npc.GetPart<RenderPart>().Visible=false;
                if(kind=="new bystander") zone.AddEntity(npc,12,10);
                if(kind=="empty on dispatch") zone.RemoveEntity(npc);
            }};
            actor.AddPart(before);actor.Parts.Remove(before);actor.Parts.Insert(0,before);
            int tick=turns.TickCount;
            Call("TryActivateAbility",0);Cursor.SetPosition(12,10);Call("ConfirmVaultTarget");
            if(kind=="hidden")
            {
                Assert.AreEqual("AwaitingDirection",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
                StringAssert.DoesNotContain("unseen witness",MessageLog.GetLast());
                Assert.True(Cursor.Active);
            }
            else if(kind!="new bystander")
            {
                Assert.AreEqual("AwaitingAttackConfirm",typeof(InputHandler).GetField("_inputState",Flags).GetValue(input).ToString());
                if(kind=="lost sight")npc.GetPart<RenderPart>().Visible=false;
                if(kind=="new origin")zone.MoveEntity(actor,10,11);
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual(tick,turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(kind=="new origin"?(10,11):(10,10),zone.GetEntityPosition(actor));
        }

        [Test]
        public void VaultGuideExplainsTheViewBeforeConfirmationAndUpdatesWithoutATurn()
        {
            input.WorldActionMenuUI = go.AddComponent<WorldActionMenuUI>();
            Call("TryActivateAbility", 0);
            int tick = turns.TickCount;
            string Guide() => input.QueryWorldGuide(zone, actor).Summary ?? "";
            Assert.That(Guide(), Does.Contain("2 cells"));
            Cursor.SetPosition(12, 10);
            var chosen = zone.GetCell(12, 10);
            chosen.IsVisible = false;
            Assert.That(Guide(), Does.Contain("out of sight"));
            Call("ConfirmVaultTarget");
            Assert.That(MessageLog.GetRecent(1)[0], Does.Contain("out of sight"));
            Assert.True(Cursor.Active);
            chosen.IsVisible = true;
            Assert.That(Guide(), Does.Contain("Land here"));
            var wall = new Entity();
            wall.SetTag("Solid");
            wall.AddPart(new RenderPart { Visible = false });
            Assert.True(zone.AddEntity(wall, 12, 10));
            Assert.That(Guide(), Does.Contain("Land here"));
            Call("ConfirmVaultTarget");
            Assert.That(MessageLog.GetRecent(1)[0], Does.Not.Contain("wall"));
            Assert.True(Cursor.Active);
            wall.GetPart<RenderPart>().Visible = true;
            Assert.That(Guide(), Does.Contain("blocked"));
            Call("ConfirmVaultTarget");
            Assert.That(MessageLog.GetRecent(1)[0], Does.Contain("blocked"));
            Assert.AreEqual((10, 10), zone.GetEntityPosition(actor));
            Assert.AreEqual(tick, turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
        }

        [Test]
        public void VaultGuideDistinguishesAStrikeFromAnEmptyLanding()
        {
            input.WorldActionMenuUI = go.AddComponent<WorldActionMenuUI>();
            var npc = AbilityClarityTestSupport.Actor();
            npc.ID = "vault-guide-target";
            npc.Tags.Remove("Player");
            Assert.True(zone.AddEntity(npc, 12, 10));
            Call("TryActivateAbility", 0);
            Cursor.SetPosition(12, 10);
            Assert.That(input.QueryWorldGuide(zone, actor).Summary, Does.Contain("strike"));
            var wall = new Entity();
            wall.SetTag("Solid");
            wall.AddPart(new RenderPart { Visible = true });
            Assert.True(zone.AddEntity(wall, 11, 10));
            Assert.That(input.QueryWorldGuide(zone, actor).Summary, Does.Contain("blocked"));
            Assert.True(zone.RemoveEntity(npc));
            Assert.That(input.QueryWorldGuide(zone, actor).Summary, Does.Contain("Land here"));
            Assert.Zero(ability.CooldownRemaining);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void VaultOnABridgeUsesTheSameDeckForPreviewConfirmationAndLanding(bool actorBelow)
        {
            var bridge = new UpperLevelLayout();
            for (int x = 10; x <= 12; x++)
                Assert.True(bridge.TryAddSurface(x, 10, UpperSupport.Span));
            Assert.True(zone.RemoveEntity(actor));
            Assert.True(zone.TryInstallUpperLevel(bridge));
            Assert.True(zone.AddEntity(actor, 10, 10, WalkLevel.Upper));
            var upper = zone.GetCell(12, 10, WalkLevel.Upper);
            upper.IsVisible = upper.Explored = true;
            var lower = zone.GetCell(12, 10);
            lower.IsVisible = actorBelow;
            if (actorBelow)
            {
                var npc = AbilityClarityTestSupport.Actor();
                npc.ID = "below-span";
                npc.Tags.Remove("Player");
                Assert.True(zone.AddEntity(npc, 12, 10, WalkLevel.Ground));
            }
            Call("TryActivateAbility", 0);
            Cursor.SetPosition(12, 10);
            Assert.True(VaultTargeting.TryPreview(actor, zone, 12, 10, out var landing, out var victim));
            Assert.AreSame(upper, Cursor.FocusCell(actor));
            Assert.AreSame(upper, landing);
            Assert.IsNull(victim);
            Call("ConfirmVaultTarget");
            Assert.AreSame(upper, zone.GetEntityCell(actor));
            Assert.True(actor.HasEffect<VaultPoiseEffect>());
            Assert.Greater(ability.CooldownRemaining, 0);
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
            // These timing checks use unmodified skill cooldowns. The shared
            // reader fixture otherwise gives every attribute a value of 100.
            actor.GetStat("Willpower").BaseValue = Willpower.Ordinary;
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
            EntityVisualHooks.AttackCallback += RecordApproachSwing;
        }

        [TearDown] public void Cleanup()
        {
            EntityVisualHooks.AttackCallback -= RecordApproachSwing;
            approachSwings.Clear();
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

        void Unspent(string expected = "Normal", bool alreadyHostile = false)
        {
            Assert.AreEqual(expected,Mode);
            Assert.AreEqual(tick,turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.AreEqual(alreadyHostile, other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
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

        [TestCase(false)]
        [TestCase(true)]
        public void FlurryAsksBeforeBreakingCalmAndRechecksTheTruce(bool expires)
        {
            var brain = other.GetPart<BrainPart>();
            brain.SetPersonallyHostile(actor, false);
            var calm = new NoFightGoal(10, wander: false) { BreakOnDamage = true };
            brain.PushGoal(calm);
            Assert.True(FactionManager.IsHostile(actor, other));
            Choose(new ShortBlades_Flurry());
            Unspent("AwaitingAttackConfirm", alreadyHostile: true);
            if (expires) brain.RemoveGoal(calm);
            Call("ResolveAttackConfirmation", expires);
            Unspent(alreadyHostile: true);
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

        void AsGuest(Action play)
        {
            var reputation = PlayerReputation.GetAll();
            var narrative = NarrativeStatePart.Current;
            try
            {
                NarrativeStatePart.Current = new NarrativeStatePart();
                PlayerReputation.Set(TentRightOath.Faction, 20);
                other.SetTag("Faction", "OutlandRaiders");
                Assert.True(actor.ApplyEffect(new UnderTheClothEffect(), actor, zone));
                other.GetPart<BrainPart>().SetPersonallyHostile(actor, false);
                Assert.True(FactionManager.IsHostile(actor, other));
                play();
            }
            finally
            {
                NarrativeStatePart.Current = narrative;
                PlayerReputation.Restore(reputation);
            }
        }

        [TestCase(typeof(ShortBlades_Flurry), "Piercing")]
        [TestCase(typeof(ShortBlades_Shank), "Piercing")]
        [TestCase(typeof(Cudgel_Slam), "Cudgel")]
        [TestCase(typeof(Cudgel_Disarm), "Cudgel")]
        [TestCase(typeof(Axe_RendArmor), "Axe")]
        [TestCase(typeof(Axe_Whirlwind), "Axe")]
        [TestCase(typeof(Galvanism_ArcBolt), null)]
        public void HostilePeopleAreUnderGuestRightToo(Type type, string weapon)
        {
            AsGuest(() =>
            {
                if (type == typeof(Cudgel_Disarm)) Equip(other, "Axe");
                if (weapon != null) Equip(actor, weapon);
                var skill = (BaseSkillPart)Activator.CreateInstance(type);
                Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
                ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
                StartCast();
                Unspent("AwaitingAttackConfirm", alreadyHostile: true);
                Assert.That(Question(), Does.Contain("guest-right").And.Contain("local farmer").And.Contain("-100"));
                Call("ResolveAttackConfirmation", false);
                Unspent(alreadyHostile: true);
                Assert.True(actor.HasEffect<UnderTheClothEffect>());
                StartCast();
                Call("ResolveAttackConfirmation", true);
                if (Mode == "WaitingForFxResolution") SettleCast();
                Assert.Greater(ability.CooldownRemaining, 0);
                Assert.True(TentRightOath.IsOathbreaker());
                Assert.AreEqual(20 + UnderTheClothEffect.OathbreakRepLoss, PlayerReputation.Get(TentRightOath.Faction));
            });
        }

        [TestCase(true)] [TestCase(false)]
        public void ConfirmationCannotBeUsedWithAnotherCloth(bool spell)
        {
            AsGuest(() =>
            {
                if (spell) { PrepareSpell(new Galvanism_ArcBolt()); StartCast(); }
                else Choose(new ShortBlades_Flurry());
                Unspent("AwaitingAttackConfirm", alreadyHostile: true);
                actor.GetPart<StatusEffectsPart>().RemoveEffect<UnderTheClothEffect>();
                Assert.True(actor.ApplyEffect(new UnderTheClothEffect(), actor, zone));
                other.GetPart<BrainPart>().SetPersonallyHostile(actor, false);
                Call("ResolveAttackConfirmation", true);
                Unspent(alreadyHostile: true);
                Assert.True(actor.HasEffect<UnderTheClothEffect>());
            });
        }

        [Test]
        public void ADefensiveCounterCannotSpendGuestRight()
        {
            AsGuest(() =>
            {
                var weapon = Equip(actor, "Piercing").GetPart<MeleeWeaponPart>();
                CombatSystem.PerformSingleAttack(actor, other, weapon, true, zone, new System.Random(51),
                    provenance: MeleeStrikeProvenance.Action(MeleeStrikeOrigin.ReactiveCounter));
                Assert.True(actor.HasEffect<UnderTheClothEffect>());
                Assert.False(TentRightOath.IsOathbreaker());
            });
        }

        [Test]
        public void ACurseWithNoDirectDamageDoesNotPretendToBreakGuestRight()
        {
            AsGuest(() =>
            {
                PrepareSpell(new Cryomancy_ColdSnap());
                StartCast();
                Assert.AreNotEqual("AwaitingAttackConfirm", Mode);
                Assert.True(actor.HasEffect<UnderTheClothEffect>());
            });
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

        readonly System.Collections.Generic.List<Entity> approachSwings = new System.Collections.Generic.List<Entity>();

        void RecordApproachSwing(Entity owner, Entity victim, Zone where)
        {
            if (owner == actor && where == zone) approachSwings.Add(victim);
        }

        void Approach(int distance, bool disclosed = true, bool foe = false, bool equipped = true, int dx = 1, int dy = 0, string mask = null)
        {
            for (int step = 1; step <= 4; ++step)
            {
                var cell = zone.GetCell(10+step*dx,10+step*dy);
                cell.Explored = true;
                cell.IsVisible = disclosed || step < distance;
            }
            if (mask == "dark gap") East.IsVisible = false;
            if (mask == "unexplored") zone.GetCell(12,10).Explored = false;
            if (mask == "far anchor") zone.GetCell(13,10).IsVisible = false;
            var destination = (10+distance*dx,10+distance*dy);
            if (zone.GetEntityPosition(other) != destination)
                Assert.True(zone.MoveEntity(other,destination.Item1,destination.Item2));
            if (foe) other.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            if (equipped) Equip(actor,"Bludgeoning Cudgel");
            var skill = new Cudgel_ChargingStrike();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Call("ActivateAbilityByID",ability.ID);
            Assert.AreEqual("AwaitingDirection",Mode);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),dx,dy,null);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ApproachAsksBeforeFirstStepAndCancelsWithoutCost(int distance)
        {
            Approach(distance);
            Unspent("AwaitingAttackConfirm");
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
            Assert.AreSame(other,typeof(InputHandler).GetField("_pendingAttackTarget",Flags).GetValue(input));
            Call("ResolveAttackConfirmation",false);
            Unspent();
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
        }

        [TestCase(1,false)] [TestCase(2,false)] [TestCase(3,false)]
        [TestCase(1,true)] [TestCase(2,true)] [TestCase(3,true)]
        public void UndisclosedBodyCannotBeStruckOrNamed(int distance,bool foe)
        {
            Approach(distance,disclosed:false,foe:foe);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual((9+distance,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.AreEqual(foe,other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
            Assert.AreEqual(tick+(distance == 1 ? 0 : 10),turns.TickCount);
            Assert.AreEqual(distance == 1 ? 0 : Cudgel_ChargingStrike.COOLDOWN-1,ability.CooldownRemaining);
            StringAssert.DoesNotContain("local farmer",string.Join(" ",MessageLog.GetMessages()));
        }

        [TestCase("replaced")] [TestCase("nearer")] [TestCase("concealed")] [TestCase("wall")]
        public void ApprovalIsSpecificToTheApproach(string change)
        {
            Approach(3);
            Unspent("AwaitingAttackConfirm");
            var newcomer = AbilityClarityTestSupport.Actor("another farmer");
            newcomer.Tags.Remove("Player");
            newcomer.AddPart(new BrainPart());
            if (change == "replaced") { zone.RemoveEntity(other); zone.AddEntity(newcomer,13,10); }
            if (change == "nearer") zone.AddEntity(newcomer,12,10);
            if (change == "concealed") zone.GetCell(13,10).IsVisible = false;
            if (change == "wall") Obstacle(true);
            Call("ResolveAttackConfirmation",true);
            Unspent();
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
            Assert.AreEqual(100,newcomer.GetStatValue("Hitpoints"));
        }

        [Test] public void ClearThreeStepsDoNotThreatenTheFourthCell()
        {
            Approach(4);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual((13,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual(Cudgel_ChargingStrike.COOLDOWN-1,ability.CooldownRemaining);
        }

        [TestCase(1,true)] [TestCase(2,true)] [TestCase(3,true)]
        [TestCase(1,false)] [TestCase(2,false)] [TestCase(3,false)]
        public void ApproachStopsOneShortAndCommitsOnce(int distance, bool hostile)
        {
            Approach(distance, foe: hostile);
            if (!hostile)
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual((9+distance,10),zone.GetEntityPosition(actor));
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual(Cudgel_ChargingStrike.COOLDOWN-1,ability.CooldownRemaining);
            CollectionAssert.AreEqual(new[] { other }, approachSwings);
        }

        [TestCase(-1,0)] [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)]
        [TestCase(1,0)] [TestCase(1,1)] [TestCase(0,1)] [TestCase(-1,1)]
        public void ApproachAsksForTheFirstPersonInEveryDirection(int dx,int dy)
        {
            Assert.True(other.GetPart<BrainPart>().SetPartyLeader(actor));
            Approach(2,dx:dx,dy:dy);
            Unspent("AwaitingAttackConfirm");
            Assert.AreSame(other,typeof(InputHandler).GetField("_pendingAttackTarget",Flags).GetValue(input));
            Call("ResolveAttackConfirmation",false);
            Unspent();
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
        }

        [TestCase("hidden")] [TestCase("dark gap")] [TestCase("unexplored")]
        public void ApproachCannotIdentifyAnUndisclosedContact(string kind)
        {
            if (kind=="hidden") other.GetPart<RenderPart>().Visible = false;
            Approach(2,mask:kind);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual((11,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.False(other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual(Cudgel_ChargingStrike.COOLDOWN-1,ability.CooldownRemaining);
            StringAssert.DoesNotContain("local farmer",string.Join(" ",MessageLog.GetMessages()));
        }

        [Test] public void ApproachUsesTheVisibleSideOfAWideBody()
        {
            zone.RemoveEntity(other);
            other.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(other,13,10));
            Approach(3,mask:"far anchor");
            Unspent("AwaitingAttackConfirm");
            Assert.AreSame(other,typeof(InputHandler).GetField("_pendingAttackTarget",Flags).GetValue(input));
            Call("ResolveAttackConfirmation",true);
            Assert.AreEqual((11,10),zone.GetEntityPosition(actor));
            Assert.AreEqual(tick+10,turns.TickCount);
            CollectionAssert.AreEqual(new[] { other }, approachSwings);
        }

        [Test] public void ApproachNeedsEquipmentBeforeAsking()
        {
            Approach(2,equipped:false);
            Unspent();
            StringAssert.Contains("cudgel",MessageLog.GetLast().ToLowerInvariant());
        }

        [Test] public void EveryEligibleCarrierAsksAndCancelsBeforeMoving()
        {
            using var scope = new HaulingContentScope();
            var body = new Body();
            actor.AddPart(body);
            body.SetBody(AnatomyFactory.CreateHumanoid());
            var hand = body.GetParts().Find(p => p.Type == "Hand");
            var inventory = actor.GetPart<InventoryPart>();
            var skill = new Cudgel_ChargingStrike();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            var carriers = new System.Collections.Generic.List<string>();
            Assert.True(zone.MoveEntity(other,12,10));
            zone.GetCell(12,10).IsVisible = zone.GetCell(12,10).Explored = true;
            foreach (var bp in System.Linq.Enumerable.ToArray(scope.Factory.Blueprints.Values))
            {
                if (!bp.Parts.ContainsKey("MeleeWeapon")) continue;
                var item = scope.Factory.CreateEntity(bp.Name);
                if (item?.GetPart<MeleeWeaponPart>()?.Attributes?.Contains("Cudgel") != true) continue;
                inventory.EquipToBodyPart(item,hand);
                Assert.AreSame(item,skill.ApproachWeapon(actor)?.ParentEntity,bp.Name);
                Call("ActivateAbilityByID",ability.ID);
                Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),1,0,null);
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",false);
                Unspent();
                Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
                Assert.True(inventory.UnequipFromBodyPart(hand),bp.Name);
                carriers.Add(bp.Name);
            }
            Assert.GreaterOrEqual(carriers.Count,8);
            TestContext.WriteLine("Approach carriers checked: " + string.Join(", ",carriers));
        }

        [TestCase(1)] [TestCase(2)]
        public void HeldApproachCanOnlyThreatenAdjacentOccupants(int distance)
        {
            actor.ApplyEffect(new RootedEffect(4));
            Approach(distance);
            if (distance == 1)
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",false);
            }
            Unspent();
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
        }

        sealed class ApproachChange : Part
        {
            public override string Name => "ApproachChange";
            public Action Change;
            public string On = "AfterMove";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == On && Change != null)
                {
                    var fire = Change;
                    Change = null;
                    fire();
                }
                return true;
            }
        }

        void SwapCarrier()
        {
            var inventory = actor.GetPart<InventoryPart>();
            var hand = actor.GetPart<Body>().GetParts().Find(p => p.Type == "Hand" && p._Equipped != null);
            Assert.True(inventory.UnequipFromBodyPart(hand));
            var next = new Entity { ID = "another carrier" };
            next.AddPart(new PhysicsPart { Takeable = true, Weight = 1 });
            next.AddPart(new RenderPart { DisplayName = "another carrier" });
            next.AddPart(new MeleeWeaponPart { BaseDamage = "1d2", Attributes = "Bludgeoning Cudgel" });
            next.AddPart(new EquippablePart { Slot = "Hand" });
            inventory.EquipToBodyPart(next,hand);
            Assert.AreSame(next,hand._Equipped);
        }

        [TestCase("swap")] [TestCase("redirect")] [TestCase("different target")]
        public void ReactionBeforeDispatchCannotConsumeAnApprovedApproach(string change)
        {
            var reaction = new ApproachChange { On = "CommandChargingStrike", Change = () =>
            {
                if (change == "swap") SwapCarrier();
                if (change == "redirect") zone.MoveEntity(other,12,11);
                if (change == "different target")
                {
                    zone.RemoveEntity(other);
                    var replacement = AbilityClarityTestSupport.Actor("new visitor");
                    replacement.Tags.Remove("Player");
                    zone.AddEntity(replacement,12,10);
                }
            }};
            actor.AddPart(reaction);
            actor.Parts.Remove(reaction);
            actor.Parts.Insert(0,reaction);
            Approach(2);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",true);
            Assert.IsNull(reaction.Change);
            Unspent();
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
        }

        [TestCase(false,0)] [TestCase(true,0)] [TestCase(false,42)] [TestCase(true,42)]
        public void CommittedStepKeepsItsCooldownEvenIfTheGrantEnds(bool immediate, int independent)
        {
            var skills = actor.GetPart<SkillsPart>();
            actor.AddPart(new ApproachChange { Change = () =>
            {
                Assert.True(skills.RemoveSkill(actor.GetPart<Cudgel_ChargingStrike>()));
                skills.DetachedSkills.Find(s => s.AbilityID == ability.ID).Cooldown = independent;
                if (immediate) Assert.True(skills.AddSkill(new Cudgel_ChargingStrike()));
            }});
            Approach(2);
            Unspent("AwaitingAttackConfirm");
            var id = ability.ID;
            Call("ResolveAttackConfirmation",true);
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual((11,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            if (!immediate) Assert.True(skills.AddSkill(new Cudgel_ChargingStrike()));
            var restored = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(id);
            Assert.NotNull(restored);
            Assert.AreEqual(Math.Max(independent,Cudgel_ChargingStrike.COOLDOWN)-1,restored.CooldownRemaining);
        }

        [Test] public void LosingTheSkillBeforeMovementLeavesItReady()
        {
            var skills = actor.GetPart<SkillsPart>();
            Approach(2);
            Unspent("AwaitingAttackConfirm");
            Assert.True(skills.RemoveSkill(actor.GetPart<Cudgel_ChargingStrike>()));
            Assert.True(skills.AddSkill(new Cudgel_ChargingStrike()));
            Call("ResolveAttackConfirmation",true);
            Unspent();
            Assert.Zero(actor.GetPart<ActivatedAbilitiesPart>().GetAbility(ability.ID).CooldownRemaining);
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
            CollectionAssert.IsEmpty(approachSwings);
        }

        [Test] public void WideTravelerCannotStrikeABystanderOffTheAnchorLineWithoutAsking()
        {
            zone.RemoveEntity(actor);
            actor.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1" });
            Assert.True(zone.AddEntity(actor,10,10));
            Assert.True(zone.MoveEntity(other,12,11));
            for (int x=10; x<=13; x++)
                for (int y=10; y<=11; y++)
                    zone.GetCell(x,y).IsVisible = zone.GetCell(x,y).Explored = true;
            Equip(actor,"Bludgeoning Cudgel");
            var skill = new Cudgel_ChargingStrike();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Call("TryActivateAbility",0);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),1,0,null);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",true);
            Assert.AreEqual((11,10),zone.GetEntityPosition(actor));
            Assert.AreEqual(tick+10,turns.TickCount);
            CollectionAssert.AreEqual(new[] { other },approachSwings);
        }

        [TestCase("closer person")] [TestCase("other person")] [TestCase("disappears")]
        [TestCase("new relationship")] [TestCase("hidden")] [TestCase("formerly clear")] [TestCase("swap")]
        public void ApproachDoesNotRedirectAfterTheFirstStep(string change)
        {
            var replacement = AbilityClarityTestSupport.Actor("new visitor");
            replacement.Tags.Remove("Player");
            replacement.AddPart(new BrainPart());
            actor.AddPart(new ApproachChange { Change = () =>
            {
                switch (change)
                {
                    case "swap": SwapCarrier(); break;
                    case "closer person": case "formerly clear": zone.AddEntity(replacement,12,10); break;
                    case "other person": zone.RemoveEntity(other); zone.AddEntity(replacement,13,10); break;
                    case "disappears": zone.RemoveEntity(other); break;
                    case "new relationship": other.GetPart<BrainPart>().SetPersonallyHostile(actor,false); break;
                    case "hidden": other.GetPart<RenderPart>().Visible = false; break;
                }
            }});
            Approach(change=="formerly clear" ? 4 : 3);
            if (change!="formerly clear")
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation",true);
            }
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual(Cudgel_ChargingStrike.COOLDOWN-1,ability.CooldownRemaining);
            CollectionAssert.IsEmpty(approachSwings);
            Assert.AreEqual(100,other.GetStatValue("Hitpoints"));
            Assert.AreEqual(100,replacement.GetStatValue("Hitpoints"));
            Assert.False(replacement.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
            Assert.AreEqual(change=="new relationship",other.GetPart<BrainPart>().IsPersonallyHostileTo(actor));
            Assert.AreEqual((11,10),zone.GetEntityPosition(actor),"Stop on the first changed approach.");
        }

        ActivatedAbility PendingReach => (ActivatedAbility)typeof(InputHandler).GetField("_pendingAbility", Flags).GetValue(input);

        void BeginReachPreview(bool equipped = true)
        {
            var here = zone.GetEntityCell(actor);
            here.IsVisible = here.Explored = true;
            if (equipped) Equip(actor, "Cutting LongBlades");
            var skill = new LongBlades_Lunge();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Call("TryActivateAbility", 0);
            Assert.AreSame(ability, PendingReach);
            Unspent("AwaitingDirection");
        }

        string ReadReachPreview()
        {
            var focus = SidebarStateBuilder.BuildSpellFocus(actor, zone, PendingReach);
            Assert.NotNull(focus);
            var rows = SidebarTextFormatter.FormatFocus(focus, 28, 11);
            foreach (var row in rows) Assert.LessOrEqual(row.Length, 28);
            return string.Join("\n", rows);
        }

        [Test]
        public void ReachPreviewTracksVisibleDistanceAndMarksOnlyTheOutOfReachContact()
        {
            other.GetPart<RenderPart>().DisplayName = "walker";
            BeginReachPreview();
            for (int distance = 1; distance <= ability.Range + 1; distance++)
            {
                var cell = zone.GetCell(10 + distance, 10);
                cell.IsVisible = cell.Explored = true;
                if (cell != East) Assert.True(zone.MoveEntity(other, cell.X, cell.Y));
                string text = ReadReachPreview();
                StringAssert.Contains("E " + distance, text);
                StringAssert.Contains("walker", text);
                Assert.AreEqual(distance > ability.Range, text.ToLowerInvariant().Contains("too far"));
            }
            other.GetPart<RenderPart>().Visible = false;
            string hidden = ReadReachPreview();
            StringAssert.DoesNotContain("walker", hidden);
            StringAssert.DoesNotContain("too far", hidden.ToLowerInvariant());
            Unspent("AwaitingDirection");
        }

        [TestCase("creature")] [TestCase("furniture")] [TestCase("wall")] [TestCase("loose")]
        public void ReachPreviewChangesOnlyForDisclosedInterceptors(string kind)
        {
            BeginReachPreview();
            zone.GetCell(12, 10).IsVisible = zone.GetCell(12, 10).Explored = true;
            Assert.True(zone.MoveEntity(other, 12, 10));
            string clear = ReadReachPreview();
            StringAssert.Contains("local farmer", clear);
            var front = AbilityClarityTestSupport.Actor("interposer");
            front.Tags.Remove("Player");
            if (kind != "creature") front.Tags.Remove("Creature");
            if (kind == "wall") front.Tags["Solid"] = "";
            front.GetPart<PhysicsPart>().Solid = kind == "furniture";
            var render = front.GetPart<RenderPart>();
            render.Visible = false;
            Assert.True(zone.AddEntity(front, 11, 10));
            Assert.AreEqual(clear, ReadReachPreview(), "A concealed occupant must not change even the distance or obstruction hint.");
            render.Visible = true;
            string observed = ReadReachPreview();
            if (kind == "loose") Assert.AreEqual(clear, observed);
            else
            {
                StringAssert.DoesNotContain("local farmer", observed);
                if (kind == "creature") StringAssert.Contains("interposer", observed);
            }
            render.Visible = false;
            Assert.AreEqual(clear, ReadReachPreview());
            East.IsVisible = false;
            StringAssert.DoesNotContain("local farmer", ReadReachPreview());
            East.IsVisible = true;
            East.Explored = false;
            StringAssert.DoesNotContain("local farmer", ReadReachPreview());
            Unspent("AwaitingDirection");
        }

        [Test]
        public void ReachPreviewFitsAllEightVisibleLinesInTheSidebar()
        {
            BeginReachPreview();
            int count = 0;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var cell = zone.GetCell(10 + dx, 10 + dy);
                cell.IsVisible = cell.Explored = true;
                if (cell == East) continue;
                var body = AbilityClarityTestSupport.Actor("scout" + ++count);
                body.Tags.Remove("Player");
                Assert.True(zone.AddEntity(body, cell.X, cell.Y));
            }
            string text = ReadReachPreview();
            StringAssert.Contains("local farmer", text);
            for (int n = 1; n <= count; n++) StringAssert.Contains("scout" + n, text);
            Unspent("AwaitingDirection");
        }

        [Test]
        public void ReachPreviewExplainsMissingWeaponAndRechecksEquipmentWithoutSpending()
        {
            BeginReachPreview(equipped: false);
            string missing = ReadReachPreview().ToLowerInvariant().Replace("-", " ");
            StringAssert.Contains("long blade", missing);
            StringAssert.DoesNotContain("local farmer", missing);
            Equip(actor, "Cutting LongBlades");
            StringAssert.Contains("local farmer", ReadReachPreview());
            Unspent("AwaitingDirection");
            ability.CooldownRemaining = 1;
            Assert.IsNull(SidebarStateBuilder.BuildSpellFocus(actor, zone, PendingReach));
        }

        [Test]
        public void ReachPreviewGamepadCancelClearsThePendingLineForFree()
        {
            var devices = new InputTestFixture();
            devices.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                void State(GamepadState state) { InputSystem.QueueStateEvent(pad, state); InputSystem.Update(); }
                State(new GamepadState());
                NativeGamepadInput.SetContext(GamepadInputContext.Targeting);
                State(new GamepadState());
                BeginReachPreview();
                State(new GamepadState { leftStick = Vector2.right });
                Call("HandleAwaitingDirection");
                StringAssert.Contains("local farmer", ReadReachPreview());
                State(new GamepadState().WithButton(GamepadButton.East));
                Call("HandleAwaitingDirection");
                Assert.IsNull(PendingReach);
                Assert.IsNull(SidebarStateBuilder.BuildSpellFocus(actor, zone, PendingReach));
                Unspent();
            }
            finally { NativeGamepadInput.SetContext(GamepadInputContext.Menu); devices.TearDown(); }
        }

        void Reach(int dx, int dy, int distance, bool enemy = false, bool equipped = true)
        {
            if (equipped) Equip(actor,"Cutting LongBlades");
            var skill = new LongBlades_Lunge();
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(skill));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            if (enemy) other.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            if (distance > 0)
            {
                var cell = zone.GetCell(10 + dx*distance,10 + dy*distance);
                cell.IsVisible = cell.Explored = true;
                if (cell != East) Assert.True(zone.MoveEntity(other,cell.X,cell.Y));
            }
            else zone.RemoveEntity(other);
            Call("TryActivateAbility",0);
            Assert.AreEqual("AwaitingDirection",Mode);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),dx,dy,null);
        }

        [TestCase(1,0,1)] [TestCase(1,0,2)] [TestCase(1,1,2)] [TestCase(-1,1,2)]
        [TestCase(0,1,2)] [TestCase(0,-1,2)] [TestCase(-1,0,2)] [TestCase(-1,-1,2)] [TestCase(1,-1,2)]
        public void ReachUsesTheFirstPersonAndKeepsTheUnitDirection(int dx, int dy, int distance)
        {
            var first = zone.GetCell(10+dx,10+dy);
            first.IsVisible = first.Explored = true;
            var competing = AbilityClarityTestSupport.Actor("opponent");
            competing.Tags.Remove("Player");
            competing.AddPart(new BrainPart());
            competing.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            if (distance == 1) zone.AddEntity(competing,12,10);
            Reach(dx,dy,distance);
            Unspent("AwaitingAttackConfirm");
            Assert.AreSame(other,typeof(InputHandler).GetField("_pendingAttackTarget", Flags).GetValue(input));
            Call("ResolveAttackConfirmation",true);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(tick+10,turns.TickCount);
            Assert.AreEqual(9,ability.CooldownRemaining);
            Assert.AreEqual(100,competing.GetStatValue("Hitpoints"));
            Assert.AreEqual((10,10),zone.GetEntityPosition(actor));
        }

        [TestCase("cancel")] [TestCase("interpose")] [TestCase("wall")] [TestCase("hide")]
        [TestCase("closer")] [TestCase("redirect")] [TestCase("during dispatch")]
        public void ReachCannotTransferConsentAlongTheLine(string change)
        {
            var newcomer = AbilityClarityTestSupport.Actor("another traveler");
            newcomer.Tags.Remove("Player");
            Reach(1,0,2);
            Unspent("AwaitingAttackConfirm");
            if (change == "interpose") zone.AddEntity(newcomer,11,10);
            if (change == "closer") zone.MoveEntity(other,11,10);
            if (change == "wall") Obstacle(true);
            if (change == "hide") zone.GetCell(12,10).IsVisible = false;
            if (change == "redirect" || change == "during dispatch")
            {
                var probe = new ReachProbe { Shift = e => {
                    if (change == "redirect") e.SetParameter("DirectionX",-1);
                    else zone.AddEntity(newcomer,11,10);
                }};
                actor.AddPart(probe); actor.Parts.Remove(probe); actor.Parts.Insert(0,probe);
            }
            Call("ResolveAttackConfirmation",change != "cancel");
            Unspent();
            Assert.AreEqual(100,newcomer.GetStatValue("Hitpoints"));
            if (change != "cancel") StringAssert.Contains("changed",MessageLog.GetLast());
        }

        sealed class ReachProbe : Part
        {
            public override string Name => "ReachProbe";
            public Action<GameEvent> Shift;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "CommandLunge") Shift(e);
                return true;
            }
        }

        void Obstacle(bool solid)
        {
            var item = new Entity { ID = "between" };
            item.AddPart(new PhysicsPart { Solid = solid });
            item.AddPart(new RenderPart { Visible = true, DisplayName = "crate" });
            zone.AddEntity(item,11,10);
        }

        [TestCase(false)] [TestCase(true)]
        public void ReachStillCrossesLooseGearAndStopsAtFurniture(bool solid)
        {
            Obstacle(solid);
            Reach(1,0,2,enemy:true);
            Assert.AreEqual("Normal",Mode);
            Assert.AreEqual(tick+(solid ? 0 : 10),turns.TickCount);
            Assert.AreEqual(solid ? 0 : 9,ability.CooldownRemaining);
            if (solid) StringAssert.Contains("blocked",MessageLog.GetLast());
        }

        [TestCase("empty")] [TestCase("hidden")] [TestCase("out of reach")]
        public void ReachDoesNotRevealWhoIsBeyondSightOrReach(string kind)
        {
            if (kind=="hidden") other.GetPart<RenderPart>().Visible = false;
            Reach(1,0,kind=="empty" ? 0 : kind=="hidden" ? 2 : 3);
            Unspent();
            Assert.AreEqual("No visible target within 2 cells.",MessageLog.GetLast());
        }

        [TestCase("dark")] [TestCase("concealed")] [TestCase("concealed blocker")]
        public void ReachCannotLookPastAnUndisclosedFirstCell(string kind)
        {
            if (kind == "dark") East.IsVisible = false;
            else
            {
                var hidden = AbilityClarityTestSupport.Actor("unknown");
                hidden.Tags.Remove("Player");
                if (kind == "concealed blocker")
                {
                    hidden.Tags.Remove("Creature");
                    hidden.GetPart<PhysicsPart>().Solid = true;
                }
                hidden.GetPart<RenderPart>().Visible = false;
                zone.AddEntity(hidden,11,10);
            }
            Reach(1,0,2);
            Unspent();
            Assert.AreEqual("No visible target within 2 cells.",MessageLog.GetLast());
        }

        [Test] public void ReachCanSelectADisclosedEdgeWithHiddenAnchor()
        {
            zone.RemoveEntity(other);
            other.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(other,13,10));
            zone.GetCell(13,10).IsVisible = false;
            zone.GetCell(12,10).IsVisible = zone.GetCell(12,10).Explored = true;
            Equip(actor,"LongBlades");
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(new LongBlades_Lunge()));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbilityBySlot(0);
            Call("TryActivateAbility",0);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),1,0,null);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",false);
            Unspent();
        }

        [Test] public void ReachKeepsMissingEquipmentRefusal()
        {
            Reach(1,0,2,equipped:false);
            Unspent();
            StringAssert.Contains("needs a long-blade",MessageLog.GetLast());
        }

        void PrepareSpell(SpellSkillPart spell)
        {
            for (int x = 9; x <= 13; x++)
                for (int y = 9; y <= 11; y++)
                    zone.GetCell(x,y).IsVisible = zone.GetCell(x,y).Explored = true;
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(spell));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbility(spell.ActivatedAbilityID);
        }

        GrimoireChargePart PrepareRite(ConsumingRiteSkillBase rite, int charges = 3)
        {
            PrepareSpell(rite);
            var book = new Entity { ID = "inked" };
            book.AddPart(new PhysicsPart());
            var ink = new GrimoireChargePart { Charges = charges };
            book.AddPart(ink);
            Assert.True(actor.GetPart<InventoryPart>().AddObject(book));
            return ink;
        }

        void StartCast(bool hotbar = false)
        {
            if (hotbar) Call("TryActivateAbility", 0);
            else Call("ActivateAbilityByID", ability.ID);
            if (ability.TargetingMode != AbilityTargetingMode.SelfCentered)
            {
                Assert.AreEqual("AwaitingDirection", Mode);
                Call("ResolveAbilityCommand", ability, zone.GetEntityCell(actor), 1, 0,
                    ability.TargetingMode == AbilityTargetingMode.AdjacentCell ? East : null);
            }
        }

        void SettleCast()
        {
            Assert.AreEqual("WaitingForFxResolution", Mode);
            Assert.AreEqual(tick, turns.TickCount);
            Call("HandleWaitingForFxResolution");
            Assert.AreEqual(tick + 10, turns.TickCount);
            Assert.AreEqual("Normal", Mode);
        }

        string Question() => (string)typeof(InputHandler).GetMethod("AttackQuestion", Flags)
            .Invoke(input, new object[] { other });

        [TestCase(typeof(Cryomancy_RimeNova))]
        [TestCase(typeof(Galvanism_BacklashCoil))]
        [TestCase(typeof(Galvanism_Thunderclap))]
        [TestCase(typeof(Pyromancy_Conflagration))]
        [TestCase(typeof(Hydromancy_JetBlast))]
        [TestCase(typeof(Pyromancy_FlameJet))]
        [TestCase(typeof(Pyromancy_Backdraft))]
        [TestCase(typeof(Galvanism_RailSpike))]
        [TestCase(typeof(Pyromancy_EmberVein))]
        [TestCase(typeof(Cryomancy_RimeGrip))]
        [TestCase(typeof(Galvanism_ArcBolt))]
        [TestCase(typeof(Pyromancy_FlamingHands))]
        public void OrdinarySpellAsksBeforePaymentAndStillUsesTheOriginalShape(Type type)
        {
            PrepareSpell((SpellSkillPart)Activator.CreateInstance(type));
            StartCast();
            Unspent("AwaitingAttackConfirm");
            StringAssert.Contains("local farmer", Question());
            Call("ResolveAttackConfirmation", false);
            Unspent();
            StartCast(true);
            Call("ResolveAttackConfirmation", true);
            SettleCast();
            Assert.Less(other.GetStatValue("Hitpoints"), 100);
            Assert.Greater(ability.CooldownRemaining, 0);
        }

        [Test]
        public void ChillDraftAsksBeforeFreezingANearbyFarmer()
        {
            PrepareSpell(new Cryomancy_ChillDraft());
            var factory = new CavesOfOoo.Data.EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            Assert.True(zone.RemoveEntity(other));
            other = factory.CreateEntity("Farmer");
            Assert.True(zone.AddEntity(other, 11, 10));
            var heat = other.GetPart<ThermalPart>();
            float before = heat.Temperature;
            StartCast();
            Assert.AreEqual("AwaitingAttackConfirm", Mode);
            Call("ResolveAttackConfirmation", false);
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.Zero(ability.CooldownRemaining);
            Assert.AreEqual(before, heat.Temperature);
            StartCast(true);
            Call("ResolveAttackConfirmation", true);
            Assert.True(other.HasEffect<FrozenEffect>());
            SettleCast();
        }

        [TestCase(typeof(Galvanism_ArcBolt), false)]
        [TestCase(typeof(Galvanism_RailSpike), true)]
        [TestCase(typeof(Pyromancy_EmberVein), true)]
        public void OnlyPiercingCastsAskAboutTheBystanderBehindAnEnemy(Type type, bool asks)
        {
            PrepareSpell((SpellSkillPart)Activator.CreateInstance(type));
            zone.MoveEntity(other, 12, 10);
            var enemy = AbilityClarityTestSupport.Actor("attacker");
            enemy.Tags.Remove("Player");
            enemy.AddPart(new BrainPart());
            enemy.GetPart<BrainPart>().SetPersonallyHostile(actor, false);
            zone.AddEntity(enemy, 11, 10);
            StartCast();
            if (asks)
            {
                Unspent("AwaitingAttackConfirm");
                Call("ResolveAttackConfirmation", false);
                Unspent();
            }
            else
            {
                SettleCast();
                Assert.AreEqual(100, other.GetStatValue("Hitpoints"));
            }
        }

        [Test]
        public void CalmUsesNoAttackPromptButBreakingThePeaceDoes()
        {
            PrepareSpell(new Spellcraft_Calm());
            StartCast();
            SettleCast();
            Assert.True(other.GetPart<BrainPart>().HasGoal<NoFightGoal>());
            other.GetPart<BrainPart>().SetPersonallyHostile(actor, false);
            PrepareSpell(new Galvanism_ArcBolt());
            StartCast();
            Assert.AreEqual("AwaitingAttackConfirm", Mode);
            Call("ResolveAttackConfirmation", false);
            Assert.AreEqual(100, other.GetStatValue("Hitpoints"));
        }

        [TestCase(typeof(Galvanism_Overload))]
        [TestCase(typeof(Pyromancy_Pyroclasm))]
        public void NoQuestionUntilTheVisiblePrimerCanCarryTheAttack(Type type)
        {
            PrepareSpell((SpellSkillPart)Activator.CreateInstance(type));
            StartCast();
            Unspent();
            if (type == typeof(Galvanism_Overload)) other.ApplyEffect(new WetEffect(), actor, zone);
            else other.ApplyEffect(new BurningEffect(), actor, zone);
            StartCast();
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation", false);
            Unspent();
        }

        void MoveUpstairs()
        {
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(10, 10, UpperSupport.Solid));
            Assert.True(layout.TryAddSurface(11, 10, UpperSupport.Span));
            Assert.True(layout.TryAddStair(10, 11, 10, 10));
            zone.RemoveEntity(actor);
            Assert.True(zone.TryInstallUpperLevel(layout));
            Assert.True(zone.AddEntity(actor, 10, 10, WalkLevel.Upper));
            foreach (int x in new [] { 10, 11 })
                zone.GetCell(x, 10, WalkLevel.Upper).IsVisible = zone.GetCell(x, 10, WalkLevel.Upper).Explored = true;
        }

        [TestCase(typeof(Rites_ShatteredRime))]
        [TestCase(typeof(Cryomancy_RimeNova))]
        [TestCase(typeof(Cryomancy_ChillDraft))]
        [TestCase(typeof(Pyromancy_EmberVein))]
        public void GroundOnlySpellsCannotReachDownThroughAnUpperWalkway(Type type)
        {
            var spell = (SpellSkillPart)Activator.CreateInstance(type);
            var ink = spell is ConsumingRiteSkillBase rite ? PrepareRite(rite) : null;
            if (ink == null) PrepareSpell(spell);
            MoveUpstairs();
            if (ink != null) StringAssert.Contains("ground level", RitePreviewBuilder.Build(actor, zone, ability.ID, 1, 0));
            Call("ActivateAbilityByID", ability.ID);
            Unspent();
            StringAssert.Contains("ground level", MessageLog.GetLast());
            Assert.False(spell.OnCommand(new SkillEventContext { Attacker = actor, Zone = zone,
                SourceCell = zone.GetEntityCell(actor), DirectionX = 1, Rng = new System.Random(42) }));
            Unspent();
            if (ink != null) Assert.AreEqual(3, ink.Charges);
        }

        [Test]
        public void BacklashCoilOnlyWarnsAndHitsOnTheCastersWalkway()
        {
            PrepareSpell(new Galvanism_BacklashCoil());
            MoveUpstairs();
            StartCast(); // The farmer is visible on the ground under the span.
            Unspent();
            zone.RemoveEntity(other);
            Assert.True(zone.AddEntity(other, 11, 10, WalkLevel.Upper));
            StartCast();
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation", true);
            SettleCast();
            Assert.Less(other.GetStatValue("Hitpoints"), 100);
        }

        [Test]
        public void SameLevelProjectilesStillAskOnAnUpperWalkway()
        {
            PrepareSpell(new Galvanism_ArcBolt());
            MoveUpstairs();
            zone.RemoveEntity(other);
            Assert.True(zone.AddEntity(other, 11, 10, WalkLevel.Upper));
            StartCast();
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation", true);
            SettleCast();
            Assert.Less(other.GetStatValue("Hitpoints"), 100);
        }

        [TestCase(typeof(Rites_ShatteredRime), false)]
        [TestCase(typeof(Rites_ShatteredRime), true)]
        [TestCase(typeof(Rites_HangingBolt), true)]
        [TestCase(typeof(Rites_VerdigrisBloom), false)]
        [TestCase(typeof(Rites_VerdigrisBloom), true)]
        public void VisibleCompanionGetsAChoiceBeforeADamagingRite(Type type, bool hotbar)
        {
            Assert.True(other.GetPart<BrainPart>().SetPartyLeader(actor));
            var ink = PrepareRite((ConsumingRiteSkillBase)Activator.CreateInstance(type));
            StartCast(hotbar);
            Unspent("AwaitingAttackConfirm");
            StringAssert.Contains("local farmer", Question());
            Assert.AreEqual(3, ink.Charges);
            Call("ResolveAttackConfirmation", false);
            Unspent();
            Assert.AreEqual(3, ink.Charges);

            StartCast(hotbar);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation", true);
            SettleCast();
            Assert.Less(other.GetStatValue("Hitpoints"), 100);
            Assert.AreEqual(2, ink.Charges, "The original rite, once.");
            Assert.Greater(ability.CooldownRemaining, 0);
        }

        [TestCase("enemy")] [TestCase("unseen")] [TestCase("invisible")] [TestCase("dry")] [TestCase("away")]
        public void NoExtraQuestionOrClueForAnUnseenOrUnaffectedNeighbor(string situation)
        {
            var ink = PrepareRite(new Rites_ShatteredRime(), situation == "dry" ? 0 : 3);
            if (situation == "enemy") other.GetPart<BrainPart>().SetPersonallyHostile(actor,false);
            if (situation == "unseen") East.IsVisible = false;
            if (situation == "invisible") other.GetPart<RenderPart>().Visible = false;
            if (situation == "away") zone.MoveEntity(other,9,10);
            StartCast();
            if (situation == "dry" || situation == "away") Unspent();
            else SettleCast();
            Assert.AreEqual(situation == "dry" ? 0 : situation == "away" ? 3 : 2, ink.Charges);
            if (situation == "enemy") Assert.Less(other.GetStatValue("Hitpoints"), 100);
        }

        [TestCase("shift")] [TestCase("hide")] [TestCase("new bystander")]
        [TestCase("new caster")] [TestCase("cooldown")] [TestCase("later replacement")]
        public void ConfirmationStaysWithThePeopleAndTheRiteOriginallyChosen(string change)
        {
            var ink = PrepareRite(new Rites_ShatteredRime());
            var stranger = AbilityClarityTestSupport.Actor("new arrival");
            stranger.Tags.Remove("Player");
            if (change == "later replacement")
            {
                var probe = new BeforeSkill { Command = ability.Command, Change = () => {
                    zone.RemoveEntity(other);
                    zone.AddEntity(stranger,11,10);
                }};
                actor.AddPart(probe);
                actor.Parts.Remove(probe);
                actor.Parts.Insert(0, probe);
            }
            StartCast();
            Unspent("AwaitingAttackConfirm");
            switch (change)
            {
                case "shift": zone.MoveEntity(other,12,10); break;
                case "hide": East.IsVisible = false; break;
                case "new bystander": zone.AddEntity(stranger,12,10); break;
                case "new caster": input.PlayerEntity = stranger; break;
                case "cooldown": ability.CooldownRemaining = 5; break;
            }
            Call("ResolveAttackConfirmation", true);
            Assert.AreEqual("Normal", Mode);
            Assert.AreEqual(tick, turns.TickCount);
            Assert.AreEqual(100, other.GetStatValue("Hitpoints"));
            Assert.AreEqual(100, stranger.GetStatValue("Hitpoints"));
            Assert.AreEqual(3, ink.Charges);
        }

        [Test]
        public void MultipleVisibleBystandersShareOneQuestionAndOneCast()
        {
            var ink = PrepareRite(new Rites_ShatteredRime());
            var next = AbilityClarityTestSupport.Actor("neighbor");
            next.Tags.Remove("Player");
            zone.AddEntity(next,12,10);
            StartCast();
            Unspent("AwaitingAttackConfirm");
            StringAssert.Contains("2", Question());
            Call("ResolveAttackConfirmation", true);
            SettleCast();
            Assert.AreEqual(2, ink.Charges);
            Assert.Less(other.GetStatValue("Hitpoints"), 100);
            Assert.Less(next.GetStatValue("Hitpoints"), 100);
        }

        sealed class BeforeSkill : Part
        {
            public override string Name => "BeforeSkill";
            public string Command = "CommandFlurry";
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == Command) Change();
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

using System;
using System.Linq;
using UnityEngine.InputSystem.LowLevel;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class TerritorySelfDefenseInputTests : LookKeyFixture
    {
        Entity guard, post;
        SpreadTerritoryPart role;
        BrainPart brain;
        TerritoryStrikeProbe guardProbe, playerProbe;

        void SetupGuard(bool west = false)
        {
            guard = Item("SoddenPassageGuard"); post = Item("SoddenPassagePost");
            Assert.True(Zone.AddEntity(guard, west ? 9 : 11, 10)); Assert.True(Zone.AddEntity(post, 12, 9));
            role = guard.GetPart<SpreadTerritoryPart>(); brain = guard.GetPart<BrainPart>();
            brain.CurrentZone = Zone; brain.Rng = new Random(64);
            Assert.True(role.Configure(Zone, post, 8, 8, 14, 13, 2));
            guardProbe = new TerritoryStrikeProbe(); guard.AddPart(guardProbe);
            playerProbe = new TerritoryStrikeProbe(); Player.AddPart(playerProbe);
            Assert.False(FactionManager.IsHostile(guard, Player)); Assert.False(FactionManager.IsHostile(Player, guard));
        }
        void GuardTurn() => guard.FireEventAndRelease(GameEvent.New("TakeTurn"));
        void Enforce()
        {
            for (int i = 0; i < 4; i++) GuardTurn();
            Assert.AreEqual(1, guardProbe.Strikes, "Real neutral permit enforcer reached native melee after warning and two grace actions.");
            Assert.AreSame(Player, role.WarningTarget); Assert.AreEqual(0, role.GraceRemaining); Assert.AreSame(Player, brain.Target);
            Assert.False(brain.IsPersonallyHostileTo(Player)); Assert.False(FactionManager.IsHostile(Player, guard));
        }
        void RefusesBump(Key key)
        {
            var input = Input(); var at = Zone.GetEntityPosition(Player);
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            Press(key, () => Tick(input));
            Assert.AreEqual(0, playerProbe.Strikes); Assert.AreEqual(at, Zone.GetEntityPosition(Player));
            Assert.AreEqual(tick, input.TurnManager.TickCount); Assert.AreEqual(energy, input.TurnManager.GetEnergy(Player));
        }

        [TestCase(false)] [TestCase(true)]
        public void ActualBumpCanDefendAgainstCurrentNeutralEnforcementAndCostsExactlyOneAction(bool west)
        {
            SetupGuard(west); Enforce(); var input = Input();
            int tick = input.TurnManager.TickCount, energy = input.TurnManager.GetEnergy(Player);
            Press(west ? Key.A : Key.D, () => Tick(input));
            Assert.AreEqual(1, playerProbe.Strikes, "The current bug silently refuses this native input because factions are neutral.");
            Assert.AreEqual(1, playerProbe.Ends); Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.Greater(input.TurnManager.TickCount, tick);
            Assert.AreEqual(energy - TurnManager.ActionThreshold + (input.TurnManager.TickCount - tick) * Player.GetStatValue("Speed", 100), input.TurnManager.GetEnergy(Player));
            Assert.False(brain.IsPersonallyHostileTo(Player), "Admission is temporary; the vetoed strike itself must not create permanent hostility.");
            Assert.False(FactionManager.IsHostile(Player, guard));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void AWarningAndEveryAdvertisedGraceOpportunityRemainNoncombatBumps(int turns)
        {
            SetupGuard(); for (int i = 0; i < turns; i++) GuardTurn();
            Assert.AreEqual(0, guardProbe.Strikes); Assert.IsNull(brain.Target); RefusesBump(Key.D);
        }

        [TestCase("withdrawn")] [TestCase("post-removed")] [TestCase("post-moved")]
        [TestCase("role-removed")] [TestCase("wrong-warning")]
        [TestCase("conversation")] [TestCase("calm")] [TestCase("party")]
        [TestCase("cloth-player")] [TestCase("cloth-guard")] [TestCase("dead")]
        public void AStaleBrainTargetCannotAuthorizeSelfDefenseAfterTheActualClaimChanges(string change)
        {
            SetupGuard(); Enforce(); Key key = Key.D;
            if (change == "withdrawn")
            { Assert.True(Zone.MoveEntity(Player, 15, 10)); Assert.True(Zone.MoveEntity(guard, 14, 10)); key = Key.A; }
            if (change == "post-removed") Assert.True(Zone.RemoveEntity(post));
            if (change == "post-moved") Assert.True(Zone.MoveEntity(post, 12, 8));
            if (change == "role-removed") Assert.True(guard.RemovePart(role));
            if (change == "wrong-warning") role.WarningTarget = post;
            if (change == "conversation") brain.InConversation = true;
            if (change == "calm") brain.PushGoal(new NoFightGoal(10, false));
            if (change == "party") { Assert.True(brain.SetPartyLeader(Player)); brain.Target = Player; }
            if (change == "cloth-player") Assert.True(Player.ApplyEffect(new UnderTheClothEffect()));
            if (change == "cloth-guard") Assert.True(guard.ApplyEffect(new UnderTheClothEffect()));
            if (change == "dead") guard.GetStat("Hitpoints").BaseValue = 0;
            // H1: taking the cloth stands a hunter down at once (UnderTheClothEffect.StandDown),
            // so the cloth cases have no stale pointer left; the bump must still be refused.
            if (change.StartsWith("cloth")) Assert.IsNull(brain.Target, "The cloth itself cleared the pursuit.");
            else Assert.AreSame(Player, brain.Target, "No further guard action has cleared this stale pointer.");
            RefusesBump(key); Assert.False(brain.IsPersonallyHostileTo(Player));
        }

        [Test] public void NativePermitPurchaseCancelsBumpAdmissionBeforeTheGuardGetsAnotherTurn()
        {
            SetupGuard(); Enforce();
            Assert.True(Zone.MoveEntity(Player, 7, 10)); Assert.True(Zone.MoveEntity(guard, 8, 10));
            TradeSystem.SetDrams(Player, 20); int before = TradeSystem.GetDrams(Player);
            Assert.True(InventorySystem.PerformAction(Player, guard, "PermitPassage", Zone));
            Assert.AreEqual(before - 4, TradeSystem.GetDrams(Player));
            var token = Player.GetPart<LocalPassageTokenPart>(); Assert.NotNull(token);
            Assert.True(Zone.MoveEntity(Player, 9, 10)); Assert.True(guard.GetPart<LocalPassagePermitPart>().Allows(Player, Zone));
            Assert.AreSame(Player, brain.Target, "The bought permit must win over an unscheduled stale pursuit.");
            RefusesBump(Key.A); Assert.False(token.Spent); Assert.AreSame(token, Player.GetPart<LocalPassageTokenPart>());
        }

        [Test] public void ClothProtectionAlsoStopsNativePermitEnforcementRatherThanOnlyHidingItsBumpResponse()
        {
            SetupGuard(); Assert.True(Player.ApplyEffect(new UnderTheClothEffect()));
            Assert.True(UnderTheClothEffect.Protects(guard, Player));
            for (int i = 0; i < 4; i++) GuardTurn();
            Assert.AreEqual(0, guardProbe.Strikes); Assert.IsNull(brain.Target); Assert.IsNull(role.WarningTarget);
        }

        [Test] public void CurrentEnforcementQueryIsReadOnlyAndDoesNotLaunderAStaleTargetIntoAggression()
        {
            SetupGuard(); Enforce();
            var method = typeof(SpreadTerritoryPart).GetMethod("IsEnforcingAgainst", BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(method, "Explicit current enforcement authority is absent.");
            for (int i = 0; i < 3; i++) Assert.True((bool)method.Invoke(role, new object[] { Player, Zone }));
            Assert.AreSame(Player, role.WarningTarget); Assert.AreSame(Player, brain.Target); Assert.AreEqual(0, role.GraceRemaining);
            Assert.AreEqual(1, guardProbe.Strikes); Assert.False(brain.IsPersonallyHostileTo(Player));
            Assert.True(Zone.MoveEntity(Player, 15, 10));
            Assert.False((bool)method.Invoke(role, new object[] { Player, Zone }));
            Assert.AreSame(Player, brain.Target, "A query must not mutate AI state to manufacture its answer.");
        }

        [TestCase(true)] [TestCase(false)]
        public void WhileRootedOnlyActiveEnforcementPermitsDefense(bool active)
        {
            SetupGuard();
            if (active) Enforce();
            var input = Input();
            Zone.GetCell(11, 10).Explored = Zone.GetCell(11, 10).IsVisible = true;
            Assert.True(Player.ApplyEffect(new RootedEffect(), null, Zone));
            Press(Key.D, () => Tick(input));
            Assert.AreEqual(active ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Ends);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Player));
            Assert.False(brain.IsPersonallyHostileTo(Player));
        }

        [Test] public void OrdinaryFactionHostilityRetainsItsExistingBumpAttack()
        {
            SetupGuard(); guard.RemovePart(role); brain.SetPersonallyHostile(Player, false);
            Assert.True(FactionManager.IsHostile(Player, guard)); var input = Input();
            Press(Key.D, () => Tick(input)); Assert.AreEqual(1, playerProbe.Strikes); Assert.AreEqual(1, playerProbe.Ends);
        }

        InputHandler Truce(out NoFightGoal calm)
        {
            SetupGuard();
            guard.RemovePart(role);
            brain.SetPersonallyHostile(Player, false);
            Zone.GetCell(11,10).IsVisible = Zone.GetCell(11,10).Explored = true;
            calm = new NoFightGoal(50) { BreakOnDamage = true };
            brain.PushGoal(calm);
            Assert.True(FactionManager.IsHostile(Player, guard));
            return Input();
        }

        [TestCase(true)] [TestCase(false)]
        public void WalkingIntoACalmedEnemyAsksBeforeStriking(bool confirm)
        {
            var input = Truce(out var calm);
            int tick = input.TurnManager.TickCount;
            Press(Key.D, () => Tick(input));
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            StringAssert.Contains("Calm", (string)Call(input, "AttackQuestion", guard));
            AssertHeld(Key.D);
            Tick(input);
            Press(Key.D, () => Tick(input));
            Press(Key.Y, () => Tick(input)); // northwest is also a movement key
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            Assert.AreEqual(0, playerProbe.Strikes);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
            Assert.AreSame(calm, brain.FindGoal<NoFightGoal>());
            Press(confirm ? Key.Enter : Key.Escape, () => Tick(input));
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreEqual((10,10), Zone.GetEntityPosition(Player));
            Assert.AreEqual(confirm ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(confirm ? 1 : 0, playerProbe.Ends);
            if (confirm) Assert.AreSame(guard, playerProbe.Defender);
            else Assert.AreEqual(tick, input.TurnManager.TickCount);
        }

        [TestCase("hide")] [TestCase("move")] [TestCase("finish")] [TestCase("wall")]
        public void ConfirmingATruceBreakRequiresTheSameVisibleContact(string change)
        {
            var input = Truce(out var calm);
            int tick = input.TurnManager.TickCount;
            Press(Key.D, () => Tick(input));
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            if (change == "hide") guard.GetPart<RenderPart>().Visible = false;
            if (change == "move") Zone.MoveEntity(guard, 10, 9);
            if (change == "finish") calm.Age = calm.Duration;
            if (change == "wall")
            {
                Zone.RemoveEntity(guard);
                Zone.AddEntity(Item("StoneWall"), 11, 10);
                Zone.AddEntity(guard, 11, 10);
            }
            Press(Key.Enter, () => Tick(input));
            Assert.AreEqual("Normal", Mode(input));
            Assert.Zero(playerProbe.Strikes);
            Assert.AreEqual(tick, input.TurnManager.TickCount);
        }

        [TestCase("ordinary")] [TestCase("expire")] [TestCase("hidden")] [TestCase("unseen")]
        public void TheExtraQuestionNeedsADisclosedLiveSpell(string condition)
        {
            var input = Truce(out var calm);
            if (condition == "ordinary") calm.BreakOnDamage = false;
            if (condition == "expire") calm.Age = calm.Duration;
            if (condition == "hidden") guard.GetPart<RenderPart>().Visible = false;
            if (condition == "unseen") Zone.GetCell(11, 10).IsVisible = false;
            Press(Key.D, () => Tick(input));
            Assert.AreEqual("Normal", Mode(input));
            if (condition == "ordinary" || condition == "expire") Assert.AreEqual(1, playerProbe.Strikes);
        }

        void PointEast(InputHandler input, Gamepad pad, bool attack)
        {
            var state = new GamepadState { leftStick = UnityEngine.Vector2.right };
            if (attack) state = state.WithButton(GamepadButton.LeftShoulder);
            InputSystem.QueueStateEvent(pad, state);
            InputSystem.Update();
            Tick(input);
        }

        [TestCase(false)] [TestCase(true)]
        public void PointingAtATruceAllowsDeliberateControllerChoice(bool accept)
        {
            var input = Truce(out _);
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            PointEast(input, pad, false);
            PointEast(input, pad, true);
            Assert.AreEqual("AwaitingAttackConfirm", Mode(input));
            Assert.Zero(playerProbe.Strikes);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update(); Tick(input);
            var button = accept ? GamepadButton.South : GamepadButton.East;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            InputSystem.Update(); Tick(input);
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreEqual(accept ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(accept ? 1 : 0, playerProbe.Ends);
        }

        [Test]
        public void UnpointedAttackAnswersAnImmediateThreatBeforeACalmedNeighbor()
        {
            var input = Truce(out _);
            var attacker = Item("SariSnake");
            Assert.True(Zone.AddEntity(attacker, 10, 11));
            attacker.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            Zone.GetCell(10,11).IsVisible = Zone.GetCell(10,11).Explored = true;
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.LeftShoulder));
            InputSystem.Update(); Tick(input);
            Assert.AreEqual("Normal", Mode(input));
            Assert.AreSame(attacker, playerProbe.Defender);
            Assert.AreEqual(1, playerProbe.Strikes);
        }

        [TestCase(true)] [TestCase(false)]
        public void AnEnforcingGuardCanBeSelectedWithoutCreatingPermanentHostility(bool active)
        {
            SetupGuard();
            if (active) Enforce();
            var input = Input();
            Zone.GetCell(11,10).IsVisible = Zone.GetCell(11,10).Explored = true;
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            PointEast(input, pad, false);
            PointEast(input, pad, true);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Strikes);
            Assert.AreEqual(active ? 1 : 0, playerProbe.Ends);
            Assert.False(brain.IsPersonallyHostileTo(Player));
        }

        [Test]
        public void EveryDisclosedLivingCreatureWithAHostileContactCanBeSelected()
        {
            var input = Input();
            var pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.Update(); Tick(input);
            var probe = new TerritoryStrikeProbe(); Player.AddPart(probe);
            var first = Item("SariSnake");
            first.GetPart<BrainPart>().SetPersonallyHostile(Player, false);
            Assert.True(Zone.AddEntity(first,10,11));
            foreach (int y in new[] {10,11}) for (int x = 10; x <= 11; x++)
                Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
            int count = 0;
            foreach (var bp in Factory.Blueprints.Values.ToArray())
            {
                if (!bp.Tags.ContainsKey("Creature") || !bp.Parts.ContainsKey("Physics")
                    || !bp.Parts.ContainsKey("Render")) continue;
                var actor = Item(bp.Name);
                if (actor.HasTag("Player") || actor.GetStatValue("Hitpoints", 0) <= 0
                    || actor.GetPart<RenderPart>()?.Visible != true || actor.GetPart<LockPart>()?.IsLocked == true) continue;
                var hostility = actor.GetPart<BrainPart>();
                if (hostility == null) continue;
                hostility.SetPersonallyHostile(Player, false);
                Assert.True(Zone.AddEntity(actor, 11, 10), bp.Name);
                PointEast(input, pad, false);
                PointEast(input, pad, true);
                Assert.AreSame(actor, probe.Defender, bp.Name);
                Assert.AreEqual(++count, probe.Strikes, bp.Name);
                Assert.AreEqual(count, probe.Ends, bp.Name);
                Assert.True(Zone.RemoveEntity(actor));
            }
            Assert.Greater(count, 0);
            TestContext.WriteLine("Disclosed hostile creature variants checked: " + count);
        }

        public sealed class TerritoryStrikeProbe : Part
        {
            public Entity Defender;
            public int Strikes, Ends;
            public override string Name => "TerritoryStrikeProbe";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMeleeAttack") { Defender = e.GetParameter<Entity>("Defender"); Strikes++; return false; }
                if (e.ID == "EndTurn") Ends++;
                return true;
            }
        }
    }
}

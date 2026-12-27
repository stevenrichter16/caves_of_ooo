using System.Linq;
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
    public sealed class DrenchLobInputTests
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject go;
        InputHandler input;
        Entity actor;
        Zone zone;
        ActivatedAbility ability;
        TurnManager turns;

        [SetUp]
        public void Setup()
        {
            AbilityClarityTestSupport.Reset();
            actor = AbilityClarityTestSupport.Actor();
            zone = new Zone();
            zone.AddEntity(actor, 10, 10);
            for (int y = 7; y <= 14; y++)
            for (int x = 8; x <= 18; x++)
                zone.GetCell(x, y).Explored = zone.GetCell(x, y).IsVisible = true;
            actor.GetPart<SkillsPart>().AddSkill(new Hydromancy_DrenchLob());
            ability = actor.GetPart<ActivatedAbilitiesPart>().AbilityList.Find(a => a.Command == "CommandDrenchLob");
            turns = new TurnManager();
            turns.AddEntity(actor);
            turns.ProcessUntilPlayerTurn();
            go = new GameObject("Drench Lob input");
            input = go.AddComponent<InputHandler>();
            input.PlayerEntity = actor;
            input.CurrentZone = zone;
            input.TurnManager = turns;
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(go);
            SkillRegistry.ResetForTests();
            ResonanceSystem.ResetForTests();
            MessageLog.Clear();
            SpellFxBus.Clear();
        }

        void Call(string name, params object[] args) => typeof(InputHandler).GetMethod(name, Flags).Invoke(input, args);
        WorldCursorState Cursor => (WorldCursorState)typeof(InputHandler).GetField("_worldCursorState", Flags).GetValue(input);
        string State => typeof(InputHandler).GetField("_inputState", Flags).GetValue(input).ToString();

        [TestCase(false)]
        [TestCase(true)]
        public void ControllerCanChooseShortImpactOrCastToRangeWithoutASecondPrompt(bool aim)
        {
            var devices = new InputTestFixture();
            devices.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                void Send(GamepadState value) { InputSystem.QueueStateEvent(pad, value); InputSystem.Update(); }
                Send(default);
                NativeGamepadInput.SetContext(GamepadInputContext.Targeting);
                Send(default);
                Call("TryActivateAbility", 0);
                int tick = turns.TickCount;
                Assert.False(Cursor.Active);
                if (aim)
                {
                    Send(new GamepadState().WithButton(GamepadButton.North));
                    Call("HandleAwaitingDirection");
                    Assert.AreEqual(WorldCursorMode.LobTarget, Cursor.Mode);
                    Send(default);
                    Send(new GamepadState().WithButton(GamepadButton.DpadRight));
                    Call("HandleAwaitingDirection");
                    Assert.AreEqual(11, Cursor.X);
                    Assert.Zero(ability.CooldownRemaining);
                    Assert.AreEqual(tick, turns.TickCount);
                    Send(default);
                }
                Send(aim ? new GamepadState().WithButton(GamepadButton.South)
                    : new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
                Call("HandleAwaitingDirection");
                Assert.False(Cursor.Active);
                Assert.AreEqual("WaitingForFxResolution", State);
                Assert.Greater(ability.CooldownRemaining, 0);
                Assert.True(zone.TileState.HasCoating(aim ? 11 : 16, 10, "water"));
                Assert.False(zone.TileState.HasCoating(aim ? 16 : 11, 10, "water"));
                // A first cast can also award practice after the spell message.
                string distance = aim ? "1 cell away" : "6 cells away";
                StringAssert.Contains("bursts " + distance, string.Join(" / ", MessageLog.GetRecent(5)));
                var cast = CombatHistory.At(CombatHistory.Count - 1);
                Assert.That(CombatLogView.Summary(cast, 3, 26).Select(l => l.Text), Has.Member("Water " + distance));
                Call("HandleWaitingForFxResolution");
                Assert.Greater(turns.TickCount, tick);
            }
            finally
            {
                NativeGamepadInput.SetContext(GamepadInputContext.Menu);
                devices.TearDown();
            }
        }

        [TestCase("accept")]
        [TestCase("decline")]
        [TestCase("moved")]
        [TestCase("blocked")]
        public void BystanderAtSprayEdgeRequiresACurrentConfirmation(string choice)
        {
            var npc = AbilityClarityTestSupport.Actor("friend");
            npc.Tags.Remove("Player");
            zone.AddEntity(npc, 12, 12);
            var selected = zone.GetCell(13, 10);
            Call("ResolveAbilityCommand", ability, zone.GetEntityCell(actor), 1, 0, selected);
            Assert.AreEqual("AwaitingAttackConfirm", State);
            Assert.False(npc.HasEffect<WetEffect>());
            Assert.Zero(ability.CooldownRemaining);
            if (choice == "moved") zone.MoveEntity(npc, 13, 12);
            if (choice == "blocked") Wall(12);
            Call("ResolveAttackConfirmation", choice != "decline");
            bool spent = choice == "accept";
            Assert.AreEqual(spent, ability.CooldownRemaining > 0);
            Assert.AreEqual(spent, npc.HasEffect<WetEffect>());
            Assert.AreEqual(spent, zone.TileState.HasCoating(13, 10, "water"));
            Assert.False(zone.TileState.HasCoating(11, 10, "water"));
        }

        Entity Wall(int x)
        {
            var wall = new Entity { ID = "wall" };
            wall.SetTag("Solid");
            wall.AddPart(new RenderPart { Visible = true, DisplayName = "wall" });
            zone.AddEntity(wall, x, 10);
            return wall;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LandingReactsToVisibleObstructionsAndStopsAtTheFirstUnseenCell(bool wall)
        {
            var renderer = new WorldCursorRenderer(go.transform, null, 0);
            renderer.SetZone(zone);
            Call("TryActivateAbility", 0);
            Call("BeginLobTargeting");
            Cursor.SetPosition(16, 10);
            var stop = wall ? Wall(13) : AbilityClarityTestSupport.Actor("hidden");
            if (!wall) { stop.Tags.Remove("Player"); zone.AddEntity(stop, 13, 10); }
            stop.GetPart<RenderPart>().Visible = false;
            renderer.SetCursor(Cursor, actor);
            Assert.AreEqual(new Vector2Int(16, 10), renderer.LandingCell);
            stop.GetPart<RenderPart>().Visible = true;
            renderer.SetCursor(Cursor, actor);
            Assert.AreEqual(new Vector2Int(wall ? 12 : 13, 10), renderer.LandingCell);
            zone.GetCell(11, 10).IsVisible = false;
            renderer.SetCursor(Cursor, actor);
            Assert.AreEqual(new Vector2Int(-1, -1), renderer.LandingCell);
            Call("ResolveAbilityCommand", ability, zone.GetEntityCell(actor), 1, 0, zone.GetCell(16, 10));
            Assert.Zero(ability.CooldownRemaining);
            Assert.Zero(zone.TileState.WrittenCount);
        }
    }
}

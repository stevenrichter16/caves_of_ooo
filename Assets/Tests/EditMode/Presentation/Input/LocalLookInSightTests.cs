using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class LocalLookInSightTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly InputTestFixture devices = new InputTestFixture();
        private WorldAffordanceUiTests.Fixture fixture;
        private Keyboard keyboard;
        private Camera camera;
        private InputHandler Input => fixture.Input;
        private Zone Zone => fixture.Core.Zone;
        private WorldCursorState Cursor => (WorldCursorState)typeof(InputHandler).GetField("_worldCursorState", Private).GetValue(Input);

        [SetUp]
        public void SetUp()
        {
            devices.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            fixture = new WorldAffordanceUiTests.Fixture();
            var manager = OverworldZoneManager.CreateDetached(null, 137, true);
            Zone.ZoneID = WorldMap.ToZoneID(7, 8);
            manager.SetActiveZone(Zone);
            Input.ZoneManager = manager;
            Input.MoveRepeatDelay = 0;
            fixture.Root.AddComponent<Grid>();
            var map = new GameObject("Local test map", typeof(Tilemap), typeof(TilemapRenderer));
            map.transform.SetParent(fixture.Root.transform, false);
            var render = map.AddComponent<ZoneRenderer>();
            typeof(ZoneRenderer).GetField("_tilemap", Private).SetValue(render, map.GetComponent<Tilemap>());
            render.SetZone(Zone);
            Input.ZoneRenderer = render;
            var view = new GameObject("Local test camera", typeof(Camera));
            view.transform.SetParent(fixture.Root.transform, false);
            view.tag = "MainCamera";
            camera = view.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4;
            camera.aspect = 1;
            camera.transform.position = new Vector3(10.5f, CavesOfOoo.Core.Zone.Height - 10.5f, -10f);
            Frame();
        }

        [TearDown]
        public void TearDown()
        {
            fixture?.Dispose();
            NativeGamepadInput.SetContext(GamepadInputContext.Menu);
            devices.TearDown();
        }

        private void Frame(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            InputSystem.Update();
            typeof(InputHandler).GetMethod("Update", Private).Invoke(Input, null);
        }

        private Entity Actor(string name, int x, int y)
        {
            var owner = fixture.Core.Owner(name, x, y);
            owner.SetTag("Creature");
            owner.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 5 };
            return owner;
        }

        [Test]
        public void VisibleStackAndFootprintAreListedOnceEachAndChoosingOnlyMovesLook()
        {
            fixture.Core.Player.SetTag("Creature");
            var large = Actor("Maw toad", 13, 10);
            large.AddPart(new SpatialFootprintPart());
            Assert.True(Zone.TryChangeFootprint(large, "0,0;1,0"));
            Zone.GetCell(14, 10).IsVisible = Zone.GetCell(14, 10).Explored = true;
            Actor("Smith", 11, 10);
            Actor("Porter", 11, 10);
            fixture.Core.Owner("well", 11, 10).AddPart(new WellPart());
            fixture.Core.Owner("still", 9, 10);
            Actor("chest", 10, 9).BlueprintName = "MimicChest";
            Actor("Hidden", 12, 9).GetPart<RenderPart>().Visible = false;
            Zone.GetEntityCell(Actor("Beyond the wall", 12, 8)).IsVisible = false;
            Zone.GetEntityCell(Actor("Unexplored", 12, 7)).Explored = false;
            Actor("Out of frame", 40, 10);
            Actor("Carried", 12, 11).GetPart<PhysicsPart>().InInventory = fixture.Core.Player;
            Actor("Dead", 12, 12).GetStat("Hitpoints").BaseValue = 0;

            int tick = WorldClock.CurrentTick, energy = Input.TurnManager.GetEnergy(fixture.Core.Player);
            Frame(Key.L);
            var memory = fixture.Core.Player.IntProperties.ToArray();
            Frame(Key.Tab);
            var menu = Input.WorldActionMenuUI;
            Assert.True(menu.IsOpen);
            Assert.AreEqual("Porter  (1 E)", menu.HighlightedAction.Display);
            Frame(Key.DownArrow);
            Assert.AreEqual("Smith  (1 E)", menu.HighlightedAction.Display);
            Frame();
            Frame(Key.DownArrow);
            Assert.AreEqual("Maw toad  (3 E)", menu.HighlightedAction.Display);
            Frame();
            Frame(Key.DownArrow);
            Assert.AreEqual("Maw toad  (3 E)", menu.HighlightedAction.Display);
            Frame(Key.UpArrow);
            Frame(Key.Enter);
            Assert.False(menu.IsOpen);
            Assert.True(Cursor.Active);
            Assert.AreEqual((11, 10), (Cursor.X, Cursor.Y));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(fixture.Core.Player));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreEqual(energy, Input.TurnManager.GetEnergy(fixture.Core.Player));
            CollectionAssert.AreEquivalent(memory, fixture.Core.Player.IntProperties.ToArray());
        }

        [TestCase("cancel")]
        [TestCase("move")]
        [TestCase("fog")]
        [TestCase("reframe")]
        public void ClosingListOrLosingSelectedActorKeepsPriorLookCell(string reason)
        {
            var walker = Actor("Walker", 12, 10);
            Frame(Key.L);
            Frame(Key.UpArrow);
            Frame(Key.Tab);
            Assert.True(Input.WorldActionMenuUI.IsOpen);
            if (reason == "move") Assert.True(Zone.MoveEntity(walker, 13, 10));
            if (reason == "fog") Zone.GetEntityCell(walker).IsVisible = false;
            if (reason == "reframe") camera.orthographicSize = 1;
            Frame(reason == "cancel" ? Key.Escape : Key.Enter);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            Assert.True(Cursor.Active);
            Assert.AreEqual((10, 9), (Cursor.X, Cursor.Y));
            if (reason != "cancel") StringAssert.Contains("no longer see", MessageLog.GetLast());
        }

        [Test]
        public void EmptyListStaysInLookAndTabStillPausesAfterLeaving()
        {
            Input.PauseMenuUI = fixture.Root.AddComponent<PauseMenuUI>();
            Frame(Key.L);
            Frame(Key.Tab);
            Assert.True(Cursor.Active);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            StringAssert.Contains("no other people or creatures", MessageLog.GetLast());
            Frame(Key.Escape);
            Frame(Key.Tab);
            Assert.True(Input.PauseMenuUI.IsOpen);
        }

        [Test]
        public void ChartLookDoesNotOfferTheLocalList()
        {
            Zone.ZoneID = WorldMap.WorldMapZoneID;
            Actor("Local actor", 11, 10);
            Frame(Key.L);
            Frame(Key.Tab);
            Assert.True(Cursor.Active);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
        }
    }
}

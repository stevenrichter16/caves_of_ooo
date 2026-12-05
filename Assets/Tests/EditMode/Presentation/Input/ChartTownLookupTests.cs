using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Tests
{
    public sealed class ChartTownLookupTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly InputTestFixture devices = new InputTestFixture();
        private WorldAffordanceUiTests.Fixture fixture;
        private Keyboard keyboard;
        private Gamepad pad;
        private OverworldZoneManager manager;
        private Entity cinderhold;
        private InputHandler Input => fixture.Input;
        private Zone Chart => fixture.Core.Zone;
        private WorldCursorState Cursor => (WorldCursorState)typeof(InputHandler).GetField("_worldCursorState", Private).GetValue(Input);

        [SetUp]
        public void SetUp()
        {
            devices.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            fixture = new WorldAffordanceUiTests.Fixture();
            Input.MoveRepeatDelay = 0; // EditMode key frames can have identical Unity timestamps.
            manager = OverworldZoneManager.CreateDetached(null, 84, true);
            Chart.ZoneID = WorldMap.WorldMapZoneID;
            manager.SetActiveZone(Chart);
            Input.ZoneManager = manager;
            Input.CameraFollow = fixture.Root.AddComponent<CameraFollow>();
            Input.CameraFollow.CurrentZone = Chart;
            Input.CameraFollow.Player = fixture.Core.Player;
            var (x, y) = WorldMap.WorldCellToZoneCell(7, 8);
            Assert.True(Chart.MoveEntity(fixture.Core.Player, x, y));
            AddMark(7, 8, "Gantry");
            cinderhold = AddMark(6, 6, "Cinderhold");
            Frame();
        }

        [TearDown]
        public void TearDown()
        {
            fixture?.Dispose();
            NativeGamepadInput.SetContext(GamepadInputContext.Menu);
            devices.TearDown();
        }

        private Entity AddMark(int wx, int wy, string name, POIType type = POIType.Village)
        {
            manager.WorldMap.SetPOI(wx, wy, new PointOfInterest(type, name));
            var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
            var floor = fixture.Core.Owner(name, x, y);
            floor.AddPart(new WorldMapCellPart { WorldX = wx, WorldY = wy });
            floor.GetPart<RenderPart>().RenderString = "!";
            return floor;
        }

        private void Frame(GamepadButton? button = null, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            InputSystem.QueueStateEvent(pad, button.HasValue ? new GamepadState().WithButton(button.Value) : new GamepadState());
            InputSystem.Update();
            typeof(InputHandler).GetMethod("Update", Private).Invoke(Input, null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PublicTownsOnlyAndCrossRegionSelectionInspectsWithoutTravel(bool controller)
        {
            AddMark(0, 0, "Hidden").GetPart<RenderPart>().Visible = false;
            AddMark(1, 0, "Wrong cell").GetPart<WorldMapCellPart>().WorldX = 0;
            AddMark(2, 0, "Secret sinkhole", POIType.Sinkhole);
            Chart.GetEntityCell(AddMark(3, 0, "Unexplored")).Explored = false;
            Chart.GetEntityCell(AddMark(4, 0, "Unseen")).IsVisible = false;
            AddMark(5, 0, "Plain floor").GetPart<RenderPart>().RenderString = ".";
            var position = Chart.GetEntityPosition(fixture.Core.Player);
            var visited = (bool[,])manager.WorldMap.Visited.Clone();
            var zones = manager.CachedZones.Keys.ToArray();
            int time = WorldClock.CurrentTick, energy = Input.TurnManager.GetEnergy(fixture.Core.Player);
            if (controller) Frame(GamepadButton.LeftStick);
            else Frame(null, Key.LeftShift, Key.T);
            Assert.True(Input.WorldActionMenuUI.IsOpen);
            Assert.AreEqual("Cinderhold", Input.WorldActionMenuUI.HighlightedAction.Display);
            Assert.AreEqual(WorldChartView.Region, Input.CameraFollow.ChartView);
            // Scroll to the end of this deliberately sparse chart. Only two printed names qualify.
            Frame(null, Key.DownArrow);
            Frame();
            Frame(null, Key.DownArrow);
            Assert.AreEqual("Gantry", Input.WorldActionMenuUI.HighlightedAction.Display);
            Frame(null, Key.UpArrow);
            if (controller) Frame(GamepadButton.South);
            else Frame(null, Key.Enter);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            Assert.True(Cursor.Active);
            Assert.AreEqual(WorldChartView.DetailedOverworld, Input.CameraFollow.ChartView);
            Assert.AreEqual(WorldMap.WorldCellToZoneCell(6, 6), (Cursor.X, Cursor.Y));
            Assert.AreEqual(position, Chart.GetEntityPosition(fixture.Core.Player));
            CollectionAssert.AreEqual(visited.Cast<bool>(), manager.WorldMap.Visited.Cast<bool>());
            CollectionAssert.AreEquivalent(zones, manager.CachedZones.Keys);
            Assert.AreEqual(time, WorldClock.CurrentTick);
            Assert.AreEqual(energy, Input.TurnManager.GetEnergy(fixture.Core.Player));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CancelFromLookKeepsItsCellAndPresentationAndHeldPressDoesNotReopen(bool controller)
        {
            Frame(null, Key.L);
            Frame(null, Key.V);
            Frame(null, Key.LeftArrow);
            var inspected = (Cursor.X, Cursor.Y);
            Assert.AreNotEqual(Chart.GetEntityPosition(fixture.Core.Player), inspected);
            Assert.AreEqual(WorldChartView.CompactOverworld, Input.CameraFollow.ChartView);
            if (controller) Frame(GamepadButton.LeftStick);
            else Frame(null, Key.RightShift, Key.T);
            Assert.True(Input.WorldActionMenuUI.IsOpen);
            if (controller) Frame(GamepadButton.LeftStick, Key.Escape);
            else Frame(null, Key.Escape);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            if (controller) Frame(GamepadButton.LeftStick);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            Assert.True(Cursor.Active);
            Assert.AreEqual(inspected, (Cursor.X, Cursor.Y));
            Assert.AreEqual(WorldChartView.CompactOverworld, Input.CameraFollow.ChartView);
            Frame(); // Release the key that cancelled the list before pressing Escape again.
            Frame(null, Key.Escape);
            Assert.False(Cursor.Active);
        }

        [Test]
        public void SelectingAWithdrawnMarkerKeepsExistingLook()
        {
            Frame(null, Key.L);
            Frame(null, Key.LeftShift, Key.T);
            var inspected = (Cursor.X, Cursor.Y);
            cinderhold.GetPart<RenderPart>().Visible = false;
            Frame(null, Key.Enter);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            Assert.True(Cursor.Active);
            Assert.AreEqual(inspected, (Cursor.X, Cursor.Y));
            Assert.AreEqual(WorldChartView.Region, Input.CameraFollow.ChartView);
        }

        [Test]
        public void ReplacingTheSessionWhileFindingATownDropsTheOldLook()
        {
            Frame(null, Key.L);
            Frame(null, Key.LeftShift, Key.T);
            Assert.True(Input.WorldActionMenuUI.IsOpen);
            Input.CurrentZone = new Zone("Elsewhere");
            Frame(null, Key.Enter);
            Assert.False(Input.WorldActionMenuUI.IsOpen);
            Assert.False(Cursor.Active);
            Assert.AreEqual(WorldChartView.Region, Input.CameraFollow.ChartView);
        }
    }
}

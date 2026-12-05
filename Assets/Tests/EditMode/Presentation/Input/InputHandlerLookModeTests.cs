using System;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public class InputHandlerLookModeTests
    {
        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();

            foreach (var input in UnityEngine.Object.FindObjectsOfType<InputHandler>())
                UnityEngine.Object.DestroyImmediate(input.gameObject);
            foreach (var camera in UnityEngine.Object.FindObjectsOfType<Camera>())
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            foreach (var tilemap in UnityEngine.Object.FindObjectsOfType<Tilemap>())
                if (tilemap != null) UnityEngine.Object.DestroyImmediate(tilemap.gameObject);
            foreach (var grid in UnityEngine.Object.FindObjectsOfType<Grid>())
                UnityEngine.Object.DestroyImmediate(grid.gameObject);
        }

        [Test]
        public void EnterMoveRecenterExitLookMode_DoesNotSpendTurn_AndDoesNotMovePlayer()
        {
            var zone = new Zone("LookZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);

            var turnManager = new TurnManager();
            turnManager.AddEntity(player);
            turnManager.ProcessUntilPlayerTurn();

            CreateZoneTilemap(out ZoneRenderer zoneRenderer);
            zoneRenderer.SetZone(zone);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.AddComponent<Camera>();
            var cameraFollow = cameraGo.AddComponent<CameraFollow>();
            cameraFollow.Player = player;
            cameraFollow.CurrentZone = zone;
            cameraFollow.SnapToPlayer();

            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.TurnManager = turnManager;
            input.ZoneRenderer = zoneRenderer;
            input.CameraFollow = cameraFollow;

            bool entered = (bool)InvokeNonPublic(input, "EnterLookMode");
            Assert.IsTrue(entered);
            Assert.AreEqual("LookMode", GetPrivateInputState(input));
            Assert.IsTrue(turnManager.WaitingForInput);
            Assert.AreEqual((10, 10), zone.GetEntityPosition(player));
            Assert.IsFalse(cameraFollow.HasOverrideTarget);

            InvokeNonPublic(input, "MoveLookCursor", 1, 0);
            Assert.AreEqual((10, 10), zone.GetEntityPosition(player));
            Assert.IsFalse(cameraFollow.HasOverrideTarget);
            Assert.AreEqual("LookMode", GetPrivateInputState(input));

            InvokeNonPublic(input, "RecenterLookCursor");
            Assert.IsFalse(cameraFollow.HasOverrideTarget);

            var snapshot = (LookSnapshot)typeof(ZoneRenderer)
                .GetField("_currentLookSnapshot", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(zoneRenderer);
            Assert.AreEqual(10, snapshot.X);
            Assert.AreEqual(10, snapshot.Y);

            InvokeNonPublic(input, "ExitLookMode");
            Assert.AreEqual("Normal", GetPrivateInputState(input));
            Assert.IsFalse(cameraFollow.HasOverrideTarget);
            Assert.IsTrue(turnManager.WaitingForInput);
        }

        [TestCase(1920, 1080, true)]
        [TestCase(3840, 2160, true)]
        [TestCase(1024, 768, true)]
        [TestCase(720, 960, true)]
        [TestCase(1920, 1080, false)]
        public void RegionalChartTracksInspectionAndCompactChartFitsTheWorld(int width, int height, bool generated)
        {
            var manager = OverworldZoneManager.CreateDetached(null, 311, generated);
            var zone = new Zone(WorldMap.WorldMapZoneID);
            manager.SetActiveZone(zone);
            var player = CreatePlayer();
            var (x, y) = WorldMap.WorldCellToZoneCell(10, 10);
            var marker = new Entity { ID = "sill-sign", BlueprintName = "WorldMapCell" };
            marker.AddPart(new WorldMapCellPart { WorldX = 10, WorldY = 10 });
            var townName = new RenderPart { RenderString = "!", Visible = true, DisplayName = "Sill village" };
            marker.AddPart(townName);
            zone.AddEntity(marker, x, y);
            zone.AddEntity(player, x, y);
            CreateZoneTilemap(out var renderer);
            renderer.SetZone(zone);
            renderer.PlayerEntity = player;
            var cameraObject = new GameObject("Map Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0, 0, -10);
            var follow = cameraObject.AddComponent<CameraFollow>();
            follow.Player = player;
            follow.CurrentZone = zone;
            var target = new RenderTexture(width, height, 16);
            camera.targetTexture = target;
            follow.SnapToPlayer();
            renderer.BindFlatPixelCamera(follow);
            renderer.RenderZone();
            follow.SnapToPlayer();
            var main = renderer.GetComponent<Tilemap>();
            var grid = main.layoutGrid;
            var detailedPitch = grid.cellSize;

            void EntireWorldFits()
            {
                var (left, top) = WorldMap.WorldCellToZoneCell(0, 0);
                var (right, bottom) = WorldMap.WorldCellToZoneCell(19, 19);
                var low = main.CellToWorld(new Vector3Int(left, Zone.Height - 1 - bottom, 0));
                var high = main.CellToWorld(new Vector3Int(right + 1, Zone.Height - top, 0));
                AssertMapPointerPicking(renderer, camera, main, low, high);
                var min = camera.WorldToViewportPoint(low);
                var max = camera.WorldToViewportPoint(high);
                Assert.That(min.x, Is.InRange(-.001f, .5f)); Assert.That(max.x, Is.InRange(.5f, 1.001f));
                Assert.That(min.y, Is.InRange(-.001f, .5f)); Assert.That(max.y, Is.InRange(.5f, 1.001f));
            }

            var centerTile = new Vector3Int(x, Zone.Height - 1 - y, 0);
            var lowCorner = camera.WorldToViewportPoint(main.CellToWorld(centerTile - new Vector3Int(4, 4, 0)));
            var highCorner = camera.WorldToViewportPoint(main.CellToWorld(centerTile + new Vector3Int(5, 5, 0)));
            Assert.That(lowCorner.x, Is.InRange(-.001f, .5f)); Assert.That(highCorner.x, Is.InRange(.5f, 1.001f));
            Assert.That(lowCorner.y, Is.InRange(-.001f, .5f)); Assert.That(highCorner.y, Is.InRange(.5f, 1.001f));
            Assert.That(Mathf.Max(highCorner.x - lowCorner.x, highCorner.y - lowCorner.y), Is.EqualTo(1f).Within(.003f),
                "Nine complete cells should fill at least one axis.");
            AssertChartCellPick(renderer, camera, main, 6, 6);
            AssertChartCellPick(renderer, camera, main, 14, 14);
            var indicators = renderer.transform.parent.Find("Regional map symbols").GetComponent<Tilemap>();
            var pos = new Vector3Int(x, Zone.Height - 1 - y, 0);
            var signTile = indicators.GetTile<Tile>(pos);
            if (generated)
            {
                Assert.NotNull(signTile, "Sill has a terrain cluster");
                Assert.AreEqual(new Vector2(96,48), signTile.sprite.rect.size);
            }
            else Assert.IsNull(signTile, "A legacy world has no survey for these factors.");
            var paper = renderer.transform.parent.Find("World map paper").GetComponent<Tilemap>();
            Assert.True(paper.gameObject.activeSelf);
            Assert.NotNull(paper.GetTile(pos));
            Assert.That(paper.GetTransformMatrix(pos).lossyScale.x, Is.EqualTo(detailedPitch.x).Within(.001f));
            Assert.NotNull(indicators.transform.Find("Traveler"));
            var village = indicators.transform.Find("Occupied village").GetComponent<SpriteRenderer>();
            Assert.True(village.enabled);
            Assert.Greater(village.transform.position.x, indicators.GetCellCenterWorld(new Vector3Int(x, Zone.Height - 1 - y, 0)).x);
            var disclosedTownArt = paper.GetTile(pos);
            townName.Visible = false;
            renderer.RenderZone();
            Assert.False(village.enabled, "an undisclosed village marker cannot be repeated");
            Assert.AreNotSame(disclosedTownArt, paper.GetTile(pos), "The settlement gable requires the disclosed marker.");
            townName.Visible = true;
            renderer.RenderZone();

            follow.ToggleMapOverview();
            renderer.RenderZone();
            EntireWorldFits();
            if (width > height) Assert.Less(grid.cellSize.x, detailedPitch.x);
            Assert.False(paper.gameObject.activeSelf);
            follow.ToggleMapOverview();
            renderer.RenderZone();
            follow.SnapToPlayer();
            var chartCenter = camera.transform.position;
            var input = new GameObject("Map input").AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.ZoneRenderer = renderer;
            input.CameraFollow = follow;
            Assert.True((bool)InvokeNonPublic(input, "EnterLookMode"));
            follow.SetOverrideTargetCell(x + 2, y + 1, pointerSelection: true);
            Assert.AreEqual(chartCenter, camera.transform.position, "Mouse inspection must leave the paper under the pointer.");
            for (int i = 0; i < 13; i++) InvokeNonPublic(input, "MoveLookCursor", -1, -1);
            Assert.AreEqual(new Vector2Int(WorldMap.WorldMapXOffset, WorldMap.WorldMapYOffset), follow.OverrideZoneCell);
            Assert.AreEqual((x, y), zone.GetEntityPosition(player));
            Assert.AreNotEqual(chartCenter, camera.transform.position);
            AssertChartCellPick(renderer, camera, main, 0, 0);
            var edge = new Vector3Int(WorldMap.WorldMapXOffset, Zone.Height - 1 - WorldMap.WorldMapYOffset, 0);
            Vector3 northwest = camera.WorldToViewportPoint(main.CellToWorld(edge + Vector3Int.up));
            Assert.That(northwest.x, Is.EqualTo(0f).Within(.002f), "The chart stops at the western world edge.");
            if (width >= height)
                Assert.That(northwest.y, Is.EqualTo(1f).Within(.002f), "The northern edge aligns with the pane.");

            var resized = new RenderTexture(1366, 768, 16);
            camera.targetTexture = resized;
            follow.SnapToPlayer();
            renderer.RenderZone();
            follow.SnapToPlayer();
            AssertChartCellPick(renderer, camera, main, 0, 0);
            Assert.AreEqual(new Vector2Int(edge.x, WorldMap.WorldMapYOffset), follow.OverrideZoneCell);
            InvokeNonPublic(input, "ExitLookMode");
            Assert.False(follow.HasOverrideTarget);
            var back = camera.WorldToViewportPoint(main.GetCellCenterWorld(centerTile));
            Assert.That(back.x, Is.EqualTo(.5f).Within(.002f));
            Assert.That(back.y, Is.EqualTo(.5f).Within(.002f));
            Assert.AreEqual(1, manager.CachedZoneCount, "Reading a map must not create ground chunks.");
            Assert.False(manager.WorldMap.IsVisited(0,0), "Looking at a region does not discover a specific place.");
            renderer.SetZone(new Zone("Ground"));
            Assert.AreEqual(Vector3.one.x, grid.cellSize.x);
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(resized);
            UnityEngine.Object.DestroyImmediate(target);
        }

        private static void AssertMapPointerPicking(ZoneRenderer renderer, Camera camera, Tilemap main,
            Vector3 chartLow, Vector3 chartHigh)
        {
            foreach (var (wx, wy) in new[] { (0,0), (19,19), (10,10), (11,10) })
                AssertChartCellPick(renderer, camera, main, wx, wy);

            Rect pane = camera.pixelRect;
            Vector2 lo = camera.WorldToScreenPoint(chartLow), hi = camera.WorldToScreenPoint(chartHigh);
            Vector2 middle = (lo + hi) * .5f;
            var gutter = new[] {
                new Vector2((pane.xMin + lo.x) * .5f, middle.y), new Vector2((pane.xMax + hi.x) * .5f, middle.y),
                new Vector2(middle.x, (pane.yMin + lo.y) * .5f), new Vector2(middle.x, (pane.yMax + hi.y) * .5f)
            };
            foreach (var point in gutter)
            {
                Assert.True(pane.Contains(point), "The gutter is inside the gameplay camera.");
                Assert.False(renderer.ScreenToLookCell(point, camera, out _, out _), "A gutter has no world destination.");
            }
            Assert.False(renderer.ScreenToZoneCell(new Vector2(pane.xMax + 2, middle.y), camera, out _, out _), "Sidebar");
            Assert.False(renderer.ScreenToZoneCell(new Vector2(middle.x, pane.yMin - 2), camera, out _, out _), "Hotbar");
        }

        private static void AssertChartCellPick(ZoneRenderer renderer, Camera camera, Tilemap main, int wx, int wy)
        {
            var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
            var tile = new Vector3Int(x, Zone.Height - 1 - y, 0);
            Vector3 min = main.CellToWorld(tile);
            Vector3 max = main.CellToWorld(tile + new Vector3Int(1, 1, 0));
            foreach (float offset in new[] { .04f, .5f, .96f })
            {
                Vector2 screen = camera.WorldToScreenPoint(Vector3.Lerp(min, max, offset));
                Assert.True(renderer.ScreenToLookCell(screen, camera, out int hitX, out int hitY));
                Assert.AreEqual((x, y), (hitX, hitY));
            }
        }

        [Test]
        public void EnterLookMode_FromNonNormalState_IsRejected()
        {
            var zone = new Zone("LookZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);

            var turnManager = new TurnManager();
            turnManager.AddEntity(player);
            turnManager.ProcessUntilPlayerTurn();

            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.TurnManager = turnManager;

            SetPrivateInputState(input, "InventoryOpen");

            bool entered = (bool)InvokeNonPublic(input, "EnterLookMode");

            Assert.IsFalse(entered);
            Assert.AreEqual("InventoryOpen", GetPrivateInputState(input));
        }

        [Test]
        public void MoveLookCursor_ClampsToCurrentVisibleFrame()
        {
            var zone = new Zone("LookZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);

            CreateZoneTilemap(out ZoneRenderer zoneRenderer);
            zoneRenderer.SetZone(zone);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3f;
            camera.transform.position = new Vector3(10.5f, Zone.Height - 10 - 0.5f, -10f);

            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.ZoneRenderer = zoneRenderer;

            bool entered = (bool)InvokeNonPublic(input, "EnterLookMode");
            Assert.IsTrue(entered);

            InvokeNonPublic(input, "MoveLookCursor", 20, 0);

            var cursorState = (WorldCursorState)typeof(InputHandler)
                .GetField("_worldCursorState", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(input);

            Assert.IsTrue(zoneRenderer.TryGetVisibleZoneBounds(camera, out int minX, out int maxX, out int minY, out int maxY));
            Assert.AreEqual(maxX, cursorState.X);
            Assert.GreaterOrEqual(cursorState.Y, minY);
            Assert.LessOrEqual(cursorState.Y, maxY);
        }

        [Test]
        public void SidebarLogScrollCommand_WorksInNormalAndLookMode_WithoutSpendingTurn()
        {
            var zone = new Zone("LookZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);

            var turnManager = new TurnManager();
            turnManager.AddEntity(player);
            turnManager.ProcessUntilPlayerTurn();

            CreateZoneTilemap(out ZoneRenderer zoneRenderer);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetZone(zone);

            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f), 17f);
            Camera sidebarCamera = CreateSidebarCamera();
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);
            zoneRenderer.SetSidebarCamera(sidebarCamera);

            for (int i = 0; i < SidebarStateBuilder.SidebarLogMessageLimit; i++)
                MessageLog.Add("msg-" + i.ToString("00"));

            InvokeNonPublic(zoneRenderer, "LateUpdate");

            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.TurnManager = turnManager;
            input.ZoneRenderer = zoneRenderer;

            bool scrolledOlder = (bool)InvokeNonPublic(input, "TryHandleSidebarLogScrollCommand", true);

            Assert.IsTrue(scrolledOlder);
            Assert.Greater(zoneRenderer.SidebarLogScrollOffsetRows, 0);
            Assert.IsTrue(turnManager.WaitingForInput);
            Assert.AreEqual((10, 10), zone.GetEntityPosition(player));

            SetPrivateInputState(input, "LookMode");
            int offsetBefore = zoneRenderer.SidebarLogScrollOffsetRows;

            bool scrolledNewer = (bool)InvokeNonPublic(input, "TryHandleSidebarLogScrollCommand", false);

            Assert.IsTrue(scrolledNewer);
            Assert.Less(zoneRenderer.SidebarLogScrollOffsetRows, offsetBefore);
            Assert.IsTrue(turnManager.WaitingForInput);
            Assert.AreEqual((10, 10), zone.GetEntityPosition(player));
        }

        [Test]
        public void SidebarLogScrollCommand_IsIgnoredOutsideNormalAndLookMode()
        {
            var zone = new Zone("LookZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);

            CreateZoneTilemap(out ZoneRenderer zoneRenderer);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetZone(zone);

            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f), 17f);
            Camera sidebarCamera = CreateSidebarCamera();
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);
            zoneRenderer.SetSidebarCamera(sidebarCamera);

            for (int i = 0; i < SidebarStateBuilder.SidebarLogMessageLimit; i++)
                MessageLog.Add("msg-" + i.ToString("00"));

            InvokeNonPublic(zoneRenderer, "LateUpdate");

            var inputGo = new GameObject("InputHandler");
            var input = inputGo.AddComponent<InputHandler>();
            input.PlayerEntity = player;
            input.CurrentZone = zone;
            input.ZoneRenderer = zoneRenderer;

            SetPrivateInputState(input, "InventoryOpen");

            bool handled = (bool)InvokeNonPublic(input, "TryHandleSidebarLogScrollCommand", true);

            Assert.IsFalse(handled);
            Assert.AreEqual(0, zoneRenderer.SidebarLogScrollOffsetRows);
        }

        private static Entity CreatePlayer()
        {
            var player = new Entity { BlueprintName = "Player" };
            player.SetTag("Player");
            player.SetTag("Creature");
            player.AddPart(new RenderPart { DisplayName = "you", RenderString = "@", ColorString = "&Y", RenderLayer = 10 });
            player.AddPart(new PhysicsPart { Solid = true });
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Min = 0, Max = 20 };
            player.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            return player;
        }

        private static void CreateZoneTilemap(out ZoneRenderer zoneRenderer)
        {
            var gridGo = new GameObject("Grid");
            gridGo.AddComponent<Grid>();

            var tilemapGo = new GameObject("ZoneTilemap");
            tilemapGo.transform.SetParent(gridGo.transform, false);
            tilemapGo.AddComponent<Tilemap>();
            tilemapGo.AddComponent<TilemapRenderer>();
            zoneRenderer = tilemapGo.AddComponent<ZoneRenderer>();
            FieldInfo field = typeof(ZoneRenderer).GetField("_worldCursorRenderer", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field.GetValue(zoneRenderer) == null)
                InvokeNonPublic(zoneRenderer, "Awake");
        }

        private static Camera CreateMainCamera(Vector3 position, float orthographicSize)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.aspect = 16f / 9f;
            camera.transform.position = position;
            return camera;
        }

        private static Camera CreateSidebarCamera()
        {
            var cameraGo = new GameObject("Sidebar Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            return camera;
        }

        private static void ConfigureSplitLayout(Camera camera, Camera sidebarCamera, Zone zone, Entity player)
        {
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            follow.Player = player;
            follow.CurrentZone = zone;
            follow.SidebarCamera = sidebarCamera;
            follow.ReservedSidebarWidthChars = 34;
            follow.SidebarReferenceZoom = 20f;
            follow.SnapToPlayer();
        }

        private static object InvokeNonPublic(object instance, string methodName, params object[] args)
        {
            MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            return method.Invoke(instance, args);
        }

        private static void SetPrivateInputState(InputHandler inputHandler, string value)
        {
            Type enumType = typeof(InputHandler).GetNestedType("InputState", BindingFlags.NonPublic);
            object enumValue = Enum.Parse(enumType, value);
            FieldInfo field = typeof(InputHandler).GetField("_inputState", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(inputHandler, enumValue);
        }

        private static string GetPrivateInputState(InputHandler inputHandler)
        {
            FieldInfo field = typeof(InputHandler).GetField("_inputState", BindingFlags.Instance | BindingFlags.NonPublic);
            return field.GetValue(inputHandler).ToString();
        }
    }
}

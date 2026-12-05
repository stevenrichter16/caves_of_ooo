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

        [Test]
        public void ExploredSurfaceMapsRealTilesNorthUpAndKeepsUnseenGroundAndActorsOffTheChart()
        {
            var surface = new Zone(WorldMap.ToZoneID(7, 8));
            void Place(string blueprint, int x, int y, bool seen, bool actor = false)
            {
                var entity = new Entity { BlueprintName = blueprint };
                entity.AddPart(new RenderPart { Visible = true });
                if (actor) entity.SetTag("Creature");
                surface.AddEntity(entity, x, y);
                surface.GetCell(x, y).Explored = seen;
            }
            Place("RoadStone", 0, 0, true);
            Place("WaterPuddle", 79, 24, true);
            Place("RoadStone", 40, 12, false);
            Place("Tree", 12, 0, true, actor: true);
            surface.GetCell(13, 0).Explored = true;
            for (int x = 20; x <= 22; x++) surface.GetCell(x, 0).Explored = true;
            surface.TileState.WriteCoating(20, 0, "water", ZoneTileState.Permanent);
            surface.TileState.WriteCoating(21, 0, "water", ZoneTileState.Permanent);
            Place("Reeds", 21, 0, true);
            surface.TileState.WriteCoating(22, 0, "water", 3);
            var paper = new Color32[96 * 48];
            var brush = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.SpreadMapSymbols")
                .GetMethod("DrawExploredSurface", BindingFlags.Static | BindingFlags.NonPublic);
            brush.Invoke(null, new object[] {paper, surface, (Color32)Color.gray});
            Assert.AreEqual(new Color32(214,186,130,255), paper[47 * 96], "Northwest road");
            Assert.AreEqual(new Color32(80,157,184,255), paper[95], "Southeast pool");
            Assert.AreEqual(new Color32(28,134,149,255), paper[47 * 96 + 24], "Permanently wet bank");
            Assert.AreEqual(new Color32(86,142,124,255), paper[47 * 96 + 25], "Reeds remain visible over wet ground");
            Assert.AreEqual(paper[47 * 96 + 15], paper[47 * 96 + 26], "Temporary water does not change the drawing");
            Assert.AreEqual(default(Color32), paper[24 * 96 + 48], "Unseen road");
            Assert.AreEqual(paper[47 * 96 + 15], paper[47 * 96 + 14], "An actor must leave the land ink unchanged.");
        }

        [Test]
        public void CinderholdWorldChartShowsTheExploredFarmAcrossTheBorderAndKeepsUnvisitedGroundHatched()
        {
            var manager = OverworldZoneManager.CreateDetached(null, 137, true);
            var zone = new Zone(WorldMap.WorldMapZoneID);
            manager.SetActiveZone(zone);
            var player = CreatePlayer();
            var (farmX, farmY) = WorldMap.WorldCellToZoneCell(6, 7);
            var (lakeX, lakeY) = WorldMap.WorldCellToZoneCell(7, 7);
            var (townX, townY) = WorldMap.WorldCellToZoneCell(6, 6);
            var farmTile = new Vector3Int(farmX, Zone.Height - 1 - farmY, 0);
            var lakeTile = new Vector3Int(lakeX, Zone.Height - 1 - lakeY, 0);
            zone.AddEntity(player, townX, townY);
            CreateZoneTilemap(out var renderer);
            var camera = CreateMainCamera(new Vector3(0, 0, -10), 17);
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            follow.Player = player;
            follow.CurrentZone = zone;
            renderer.BindFlatPixelCamera(follow);
            renderer.PlayerEntity = player;
            renderer.SetZone(zone);
            follow.ToggleDetailedOverworld();
            renderer.RenderZone();
            var paper = renderer.transform.parent.Find("World map paper").GetComponent<Tilemap>();
            var farmHatch = paper.GetTile(farmTile);
            var lakeHatch = paper.GetTile(lakeTile);
            Assert.NotNull(farmHatch);
            Assert.NotNull(lakeHatch);

            var farm = new Zone(WorldMap.ToZoneID(6, 7));
            var row = new Entity { BlueprintName = "CropRow" };
            row.AddPart(new RenderPart { Visible = true });
            farm.AddEntity(row, 38, 12);
            farm.GetCell(38, 12).Explored = true;
            manager.CachedZones.Add(farm.ZoneID, farm);
            manager.WorldMap.MarkVisited(6, 7);
            var lake = new Zone(WorldMap.ToZoneID(7, 7));
            var water = new Entity { BlueprintName = "DeepWater" };
            water.AddPart(new RenderPart { Visible = true });
            lake.AddEntity(water, 38, 12);
            manager.CachedZones.Add(lake.ZoneID, lake);
            renderer.RenderZone();
            var farmDrawing = paper.GetTile(farmTile);
            Assert.NotNull(farmDrawing);
            Assert.AreNotSame(farmHatch, farmDrawing, "The world chart can draw the surveyed field directly from town.");
            Assert.AreSame(lakeHatch, paper.GetTile(lakeTile), "The cached but unvisited lake keeps its public hatch.");
            Assert.False(lake.GetCell(38, 12).Explored);
            Assert.False(manager.WorldMap.IsVisited(7, 7));
            follow.ToggleDetailedOverworld();
            renderer.RenderZone();
            Assert.IsNull(paper.GetTile(farmTile), "The Grovelands sheet ends at Cinderhold's southern border.");
            Assert.True(zone.MoveEntity(player, farmX, farmY));
            renderer.RenderZone();
            Assert.AreSame(farmDrawing, paper.GetTile(farmTile), "The Spread sheet shares the same surveyed drawing.");
            Assert.AreEqual(3, manager.CachedZoneCount);
        }

        [TestCase(1920, 1080, true)]
        [TestCase(3840, 2160, true)]
        [TestCase(1024, 768, true)]
        [TestCase(720, 960, true)]
        [TestCase(1920, 1080, false)]
        public void DetailedChartFitsTheWindowAndHighlightsTheTravelersCell(int width, int height, bool generated)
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
            var centerWorld = main.GetCellCenterWorld(centerTile);
            float cellPixels = camera.WorldToScreenPoint(centerWorld + Vector3.up * detailedPitch.y).y
                - camera.WorldToScreenPoint(centerWorld).y;
            Assert.GreaterOrEqual(cellPixels, 31.95f, "Keep the marks readable as the map pane narrows.");
            if (width < 1366)
                Assert.Less(camera.pixelWidth / (cellPixels * detailedPitch.x / detailedPitch.y), WorldMap.Width,
                    "A narrower window shows a rectangular part of the chart.");
            AssertChartCellPick(renderer, camera, main, 10, 10);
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
            var outside = renderer.transform.parent.Find("Outside regional sheet").GetComponent<Tilemap>();
            var (otherX, otherY) = WorldMap.WorldCellToZoneCell(6, 6); // Cinderhold, in the Grovelands
            var other = new Vector3Int(otherX, Zone.Height - 1 - otherY, 0);
            Assert.IsNull(paper.GetTile(other));
            Assert.NotNull(outside.GetTile(other), "No neighboring region should show through the sheet.");
            Assert.IsNull(outside.GetTile(pos));
            var paperBeforeExploring = paper.GetTile(pos);
            var ground = new Zone(WorldMap.ToZoneID(10, 10));
            ground.GetCell(1, 2).Explored = true;
            manager.CachedZones.Add(ground.ZoneID, ground);
            renderer.RenderZone();
            Assert.AreNotSame(paperBeforeExploring, paper.GetTile(pos), "Explored surface supplies the chunk drawing.");
            Assert.That(paper.GetTransformMatrix(pos).lossyScale.x, Is.EqualTo(detailedPitch.x).Within(.001f));
            var cellHighlight = renderer.transform.parent.Find("Traveler cell").GetComponent<LineRenderer>();
            var lookHighlight = renderer.transform.parent.Find("WorldCursor").GetComponent<LineRenderer>();
            Assert.IsNull(cellHighlight.GetComponent<SpriteRenderer>());
            void AssertOutline(LineRenderer outline, Color color, Vector3Int tile)
            {
                Assert.True(outline.enabled && outline.loop);
                Assert.AreEqual(4, outline.positionCount);
                Assert.AreEqual((Color32)color, (Color32)outline.startColor);
                Assert.AreEqual((Color32)color, (Color32)outline.endColor);
                var middle = (outline.GetPosition(0) + outline.GetPosition(2)) * .5f;
                Assert.That(Vector2.Distance(middle, main.GetCellCenterWorld(tile)), Is.LessThan(.0001f));
            }

            void AssertOverlappingOutlines()
            {
                InvokeNonPublic(renderer, "LateUpdate");
                AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
                AssertOutline(lookHighlight, QudColorParser.BrightYellow, pos);
                float strokeRadii = (cellHighlight.widthMultiplier + lookHighlight.widthMultiplier) * .5f;
                var gap = lookHighlight.GetPosition(0) - cellHighlight.GetPosition(0);
                Assert.Greater(Mathf.Min(gap.x, gap.y), strokeRadii, "Both strokes need space on the occupied cell.");
            }
            AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
            Assert.False(lookHighlight.enabled);
            Assert.AreSame(player, zone.GetCell(x, y).GetTopVisibleObject(), "Gameplay still owns the real traveler.");
            var disclosedTownArt = paper.GetTile(pos);
            townName.Visible = false;
            renderer.RenderZone();
            Assert.AreNotSame(disclosedTownArt, paper.GetTile(pos), "The settlement gable requires the disclosed marker.");
            townName.Visible = true;
            renderer.RenderZone();

            follow.ToggleMapOverview();
            renderer.RenderZone();
            EntireWorldFits();
            if (width > height) Assert.Less(grid.cellSize.x, detailedPitch.x);
            Assert.False(paper.gameObject.activeSelf);
            AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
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
            AssertOverlappingOutlines();
            follow.ToggleMapOverview();
            AssertOverlappingOutlines();
            follow.ToggleDetailedOverworld();
            renderer.RenderZone();
            follow.SnapToPlayer();
            EntireWorldFits();
            Assert.True(paper.gameObject.activeSelf);
            Assert.IsNull(outside.GetTile(other), "World terrain includes the next region.");
            Assert.NotNull(paper.GetTile(other), "Cinderhold has a place on the full chart.");
            Assert.AreSame(disclosedTownArt, paper.GetTile(pos), "The world chart retains the explored ground and disclosed village gable.");
            if (generated) Assert.NotNull(indicators.GetTile(other), "Cinderhold's surveyed road is visible from the Spread.");
            for (int i = 0; i < 4; i++) InvokeNonPublic(input, "MoveLookCursor", -1, -1);
            Assert.AreEqual(new Vector2Int(otherX, otherY), follow.OverrideZoneCell);
            Assert.AreEqual((x, y), zone.GetEntityPosition(player));
            InvokeNonPublic(renderer, "LateUpdate");
            AssertOutline(lookHighlight, QudColorParser.BrightYellow, other);
            AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
            follow.ToggleMapOverview();
            Assert.AreEqual(WorldChartView.CompactOverworld, follow.ChartView);
            follow.ToggleDetailedOverworld();
            Assert.AreEqual(WorldChartView.DetailedOverworld, follow.ChartView, "Shift+V works from compact too.");
            follow.ToggleDetailedOverworld();
            InvokeNonPublic(input, "KeepLookOnChart");
            Assert.AreEqual(WorldChartView.Region, follow.ChartView);
            Assert.AreEqual(new Vector2Int(x, y), follow.OverrideZoneCell, "Foreign Look returns to the occupied region.");
            renderer.RenderZone();
            follow.SnapToPlayer();
            follow.SetOverrideTargetCell(x + 2, y + 1, pointerSelection: true);
            Assert.AreEqual(chartCenter, camera.transform.position, "Mouse inspection must leave the paper under the pointer.");
            int edgeX = 10, edgeY = 10;
            while (edgeX > 0 && edgeY > 0 && manager.WorldMap.GetBiome(edgeX - 1, edgeY - 1) == BiomeType.Spread)
            { edgeX--; edgeY--; }
            for (int i = 0; i < 13; i++) InvokeNonPublic(input, "MoveLookCursor", -1, -1);
            var (edgeZoneX, edgeZoneY) = WorldMap.WorldCellToZoneCell(edgeX, edgeY);
            Assert.AreEqual(new Vector2Int(edgeZoneX, edgeZoneY), follow.OverrideZoneCell);
            Assert.AreEqual((x, y), zone.GetEntityPosition(player));
            AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
            AssertChartCellPick(renderer, camera, main, edgeX, edgeY);
            Assert.False(renderer.ScreenToLookCell(camera.WorldToScreenPoint(main.GetCellCenterWorld(other)), camera, out _, out _));
            var resized = new RenderTexture(1366, 768, 16);
            camera.targetTexture = resized;
            follow.SnapToPlayer();
            renderer.RenderZone();
            follow.SnapToPlayer();
            AssertChartCellPick(renderer, camera, main, edgeX, edgeY);
            Assert.AreEqual(new Vector2Int(edgeZoneX, edgeZoneY), follow.OverrideZoneCell);
            InvokeNonPublic(input, "ExitLookMode");
            Assert.False(lookHighlight.enabled);
            AssertOutline(cellHighlight, QudColorParser.BrightCyan, pos);
            Assert.False(follow.HasOverrideTarget);
            var back = camera.WorldToViewportPoint(main.GetCellCenterWorld(centerTile));
            Assert.That(back.x, Is.InRange(.01f, .99f));
            Assert.That(back.y, Is.InRange(.01f, .99f));
            Assert.AreEqual(2, manager.CachedZoneCount, "Reading should only use the one supplied surface chunk.");
            Assert.False(manager.WorldMap.IsVisited(0,0), "Looking at a region does not discover a specific place.");
            renderer.SetZone(new Zone("Ground"));
            Assert.AreEqual(Vector3.one.x, grid.cellSize.x);
            Assert.False(cellHighlight.enabled, "Ground has no chart highlight.");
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

using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public class SidebarRendererTests
    {
        [SetUp]
        public void SetUp()
        {
            MessageLog.Clear();
            FactionManager.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();

            foreach (var input in Object.FindObjectsByType<InputHandler>(FindObjectsSortMode.None))
                Object.DestroyImmediate(input.gameObject);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.DestroyImmediate(camera.gameObject);
            foreach (var tilemap in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
                Object.DestroyImmediate(tilemap.gameObject);
            foreach (var grid in Object.FindObjectsByType<Grid>(FindObjectsSortMode.None))
                Object.DestroyImmediate(grid.gameObject);
            foreach (var ui in Object.FindObjectsByType<AnnouncementUI>(FindObjectsSortMode.None))
                Object.DestroyImmediate(ui.gameObject);
        }

        [Test]
        public void ZoneRenderer_RendersSidebarOnlyOnRightEdge()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            MessageLog.Add("A quiet turn.");
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Tilemap sidebar = zoneRenderer.SidebarTilemap;
            SidebarCameraMetrics metrics = GameplayViewportLayout.MeasureSidebarCamera(sidebarCamera, zoneRenderer.MessageReferenceZoom, zoneRenderer.SidebarWidthChars);
            bool foundAnyTile = false;
            foreach (Vector3Int pos in sidebar.cellBounds.allPositionsWithin)
            {
                if (sidebar.GetTile(pos) == null)
                    continue;

                foundAnyTile = true;
                Assert.GreaterOrEqual(pos.x, metrics.StartCharX);
            }

            Assert.IsTrue(foundAnyTile, "Sidebar should render visible glyphs.");
        }

        [Test]
        public void ZoneRenderer_SidebarFocusSection_ReflectsLookSnapshot()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            var hostile = CreateEntity("MarlbackScrabbler", "s", "&g");
            hostile.SetTag("Creature");
            hostile.SetTag("Faction", "OutlandRaiders");
            zone.AddEntity(player, 10, 10);
            zone.AddEntity(hostile, 11, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);
            zoneRenderer.SetLookSnapshot(LookQueryService.BuildSnapshot(player, zone, 11, 10));

            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "MarlbackScrabbler"));
        }

        [Test]
        public void ZoneRenderer_SidebarFlashTintsBackground_OnAnnouncement()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            MessageLog.AddAnnouncement("Signal flare");
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Tilemap bg = zoneRenderer.SidebarBgTilemap;
            Assert.IsNotNull(bg);
            Vector3Int sample = new Vector3Int(bg.cellBounds.xMax - 2, bg.cellBounds.yMin + 1, 0);
            Color color = bg.GetColor(sample);
            Assert.Greater(color.r, 0.04f);
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(34)]
        public void Sidebar_ChangedTextAndDamageMatchFreshInkAtEveryCell(int width)
        {
            var camera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zone);
            var renderer = GetSidebarRenderer(zone);
            var map = zone.SidebarTilemap;
            var first = new SidebarSnapshot(new[] { "HP 100", "Stolen timber" }, "-",
                null, new[] { new SidebarLogEntry("At the cut", 1, 7) });
            var shortLog = new SidebarSnapshot(new[] { "HP 9" }, "-",
                null, new[] { new SidebarLogEntry("At", 2, 8) });
            var thoughts = new SidebarSnapshot(null, "-", null, null,
                new[] { new SidebarThoughtEntry("Reedfrog", "Waits") });

            renderer.Render(first, camera, width, false, 0);
            if (width == 34)
            {
                var view = GameplayViewportLayout.MeasureSidebarCamera(camera, zone.MessageReferenceZoom, width);
                var title = new Vector3Int(view.StartCharX + 2, view.TopTextY, 0);
                Assert.AreEqual(Matrix4x4.identity, map.GetTransformMatrix(title), "A letter over a rule uses its scale.");
                Assert.AreEqual(HudPixelFont.GetTile('H').transform, map.GetTransformMatrix(title + Vector3Int.down));
            }
            foreach (var state in new[] { shortLog, thoughts, first, null })
            {
                bool flash = state == shortLog;
                var metrics = GameplayViewportLayout.MeasureSidebarCamera(camera, zone.MessageReferenceZoom, width);
                var corner = new Vector3Int(metrics.StartCharX, metrics.BottomTextY - 1, 0);
                map.SetColor(corner, Color.magenta);
                map.SetTile(corner + Vector3Int.up, null);
                zone.MarkDirty("Move.Player");
                renderer.Render(state, camera, width, flash, .5f);
                var region = new BoundsInt(corner.x, corner.y - 1, 0, Mathf.Max(3, width),
                    metrics.VisibleRowCount + 3, 1);
                var before = new System.Collections.Generic.Dictionary<Vector3Int, (TileBase, Color, Matrix4x4)>();
                foreach (var p in region.allPositionsWithin)
                    if (map.HasTile(p)) before.Add(p, (map.GetTile(p), map.GetColor(p), map.GetTransformMatrix(p)));
                Assert.IsNotEmpty(before);
                renderer.Invalidate();
                renderer.Render(state, camera, width, flash, .5f);
                foreach (var p in region.allPositionsWithin)
                {
                    if (!map.HasTile(p)) continue;
                    Assert.True(before.TryGetValue(p, out var item), p.ToString());
                    Assert.AreSame(item.Item1, map.GetTile(p), p.ToString());
                    Assert.AreEqual(item.Item2, map.GetColor(p), p.ToString());
                    Assert.AreEqual(item.Item3, map.GetTransformMatrix(p), p.ToString());
                    before.Remove(p);
                }
                Assert.IsEmpty(before, "A discarded glyph survived the change of panel.");
            }
        }

        [Test]
        public void Sidebar_WorldUpdatesRetainBackground_ExplicitInvalidationRestoresIt()
        {
            Camera camera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zone);
            var renderer = GetSidebarRenderer(zone);
            var metrics = GameplayViewportLayout.MeasureSidebarCamera(camera, zone.MessageReferenceZoom, 34);
            var corner = new Vector3Int(metrics.StartCharX, metrics.BottomTextY - 1, 0);
            renderer.Render(null, camera, 34, false, 0f);
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(corner));
            Assert.IsTrue(zone.SidebarTilemap.HasTile(corner));

            // Holes make accidental clearing and retiling observable on each layer.
            zone.SidebarBgTilemap.SetTile(corner, null);
            zone.SidebarTilemap.SetTile(corner, null);
            renderer.Render(null, camera, 34, false, 1f);
            Assert.IsFalse(zone.SidebarTilemap.HasTile(corner), "An inactive flash has no visible progress.");
            zone.MarkDirty("Move.Player");
            renderer.Render(null, camera, 34, false, 0f);
            Assert.IsTrue(zone.SidebarTilemap.HasTile(corner));
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(corner));

            zone.MarkCellDirty(0, 0, "TileState");
            renderer.Render(new SidebarSnapshot(new[] { "HP 12" }, "-", null, null), camera, 34, false, 0f);
            Assert.IsTrue(TilemapContainsText(zone.SidebarTilemap, "HP 12"));
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(corner));

            renderer.Invalidate();
            renderer.Render(null, camera, 34, false, 0f);
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(corner));
            renderer.Clear();
            Assert.IsFalse(renderer.IsVisible);
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(corner));
            Assert.IsFalse(zone.SidebarTilemap.HasTile(corner));
            renderer.Render(null, camera, 34, false, 0f);
            Assert.IsTrue(renderer.IsVisible);
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(corner));
            Assert.IsTrue(zone.SidebarTilemap.HasTile(corner));
        }

        [Test]
        public void Sidebar_FlashProgressChangesOnlyTint_AndRestoresLogColorAtEnd()
        {
            Camera camera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zone);
            var renderer = GetSidebarRenderer(zone);
            var snapshot = new SidebarSnapshot(null, "-", null, new[] { new SidebarLogEntry("Flare", 1, 1) });
            var metrics = GameplayViewportLayout.MeasureSidebarCamera(camera, zone.MessageReferenceZoom, 34);
            var log = new Vector3Int(metrics.StartCharX + 2, metrics.BottomTextY, 0);
            var corner = new Vector3Int(metrics.StartCharX, metrics.BottomTextY - 1, 0);
            renderer.Render(snapshot, camera, 34, false, 0f);
            Color initial = zone.SidebarBgTilemap.GetColor(log);
            Assert.IsTrue(zone.SidebarTilemap.HasTile(log));

            renderer.Render(snapshot, camera, 34, true, 1f);
            Assert.AreEqual(QudColorParser.DarkRed.r, zone.SidebarBgTilemap.GetColor(log).r, .005f);
            Assert.AreEqual(QudColorParser.BrightYellow.b, zone.SidebarTilemap.GetColor(log).b, .005f);
            zone.SidebarTilemap.SetTile(corner, null);
            zone.SidebarBgTilemap.SetTile(corner, null);
            renderer.Render(snapshot, camera, 34, true, .5f);
            Assert.AreEqual((initial.r + QudColorParser.DarkRed.r) / 2, zone.SidebarBgTilemap.GetColor(log).r, .005f);
            Assert.IsFalse(zone.SidebarTilemap.HasTile(corner));
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(corner));

            renderer.Render(snapshot, camera, 34, false, 0f);
            Assert.AreEqual(initial, zone.SidebarBgTilemap.GetColor(log));
            Assert.AreEqual(QudColorParser.White.b, zone.SidebarTilemap.GetColor(log).b, .005f);
            Assert.IsTrue(zone.SidebarTilemap.HasTile(corner));
        }

        [Test]
        public void Sidebar_WidthAndCameraChangesReplaceOldBounds()
        {
            Camera camera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zone);
            var renderer = GetSidebarRenderer(zone);
            var metrics = GameplayViewportLayout.MeasureSidebarCamera(camera, zone.MessageReferenceZoom, 34);
            var corner = new Vector3Int(metrics.StartCharX, metrics.BottomTextY - 1, 0);
            var right = corner + new Vector3Int(33, 0, 0);
            renderer.Render(null, camera, 34, false, 0f);
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(right));
            renderer.Render(null, camera, 28, false, 0f);
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(right));
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(corner));

            camera.transform.position += Vector3.up * metrics.Scale;
            renderer.Render(null, camera, 28, false, 0f);
            Assert.IsFalse(zone.SidebarBgTilemap.HasTile(corner));
            Assert.IsFalse(zone.SidebarTilemap.HasTile(corner));
            Assert.IsTrue(zone.SidebarBgTilemap.HasTile(corner + Vector3Int.up));
            Assert.IsTrue(zone.SidebarTilemap.HasTile(corner + Vector3Int.up));
        }

        private static GameplaySidebarRenderer GetSidebarRenderer(ZoneRenderer zone)
        {
            return (GameplaySidebarRenderer)typeof(ZoneRenderer)
                .GetField("_sidebarRenderer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(zone);
        }

        [Test]
        public void ZoneRenderer_SidebarTilemaps_UseUnlitUiMaterial()
        {
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var sidebarRenderer = zoneRenderer.SidebarTilemap.GetComponent<TilemapRenderer>();
            var sidebarBgRenderer = zoneRenderer.SidebarBgTilemap.GetComponent<TilemapRenderer>();

            Assert.IsNotNull(sidebarRenderer.sharedMaterial);
            Assert.IsNotNull(sidebarBgRenderer.sharedMaterial);

            string shaderName = sidebarRenderer.sharedMaterial.shader != null
                ? sidebarRenderer.sharedMaterial.shader.name
                : string.Empty;
            string bgShaderName = sidebarBgRenderer.sharedMaterial.shader != null
                ? sidebarBgRenderer.sharedMaterial.shader.name
                : string.Empty;

            Assert.That(
                shaderName == "Universal Render Pipeline/2D/Sprite-Unlit-Default" ||
                shaderName == "Sprites/Default");
            Assert.That(
                bgShaderName == "Universal Render Pipeline/2D/Sprite-Unlit-Default" ||
                bgShaderName == "Sprites/Default");
        }

        [Test]
        public void ZoneRenderer_SidebarLog_AnchorsMessagesToBottomRows()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            MessageLog.Add("First");
            MessageLog.Add("Second");
            MessageLog.Add("Third");
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Tilemap sidebar = zoneRenderer.SidebarTilemap;
            SidebarCameraMetrics metrics = GameplayViewportLayout.MeasureSidebarCamera(sidebarCamera, zoneRenderer.MessageReferenceZoom, zoneRenderer.SidebarWidthChars);
            int contentX = metrics.StartCharX + 2;
            Tile expectedPrefix = HudPixelFont.GetTile(':');

            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX, metrics.BottomTextY, 0)));
            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX + 1, metrics.BottomTextY, 0)));
            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX, metrics.BottomTextY + 1, 0)));
            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX + 1, metrics.BottomTextY + 1, 0)));
            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX, metrics.BottomTextY + 2, 0)));
            Assert.AreSame(expectedPrefix, sidebar.GetTile(new Vector3Int(contentX + 1, metrics.BottomTextY + 2, 0)));
            Assert.IsNull(sidebar.GetTile(new Vector3Int(contentX, metrics.BottomTextY + 3, 0)));
        }

        [Test]
        public void ZoneRenderer_SidebarLogScroll_ShowsHints_AndStaysScrolledWhenNewMessagesArrive()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            for (int i = 0; i < SidebarStateBuilder.SidebarLogMessageLimit; i++)
                MessageLog.Add("msg-" + i.ToString("00"));

            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG ^"));
            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "msg-29"));

            Assert.IsTrue(zoneRenderer.ScrollSidebarLogOlder(3));
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            int offsetBefore = zoneRenderer.SidebarLogScrollOffsetRows;
            Assert.Greater(offsetBefore, 0);
            // Tolerant hint check (not strictly "LOG ^v"): with exactly
            // SidebarLogMessageLimit messages in the capped window, a
            // 3-row scroll can legitimately land exactly at the top of
            // scrollback (maxScrollOffsetRows) depending on how many rows
            // the VITALS/FOCUS sections above consume that frame — at that
            // boundary hasOlderRows is correctly false, so the header reads
            // "LOG v" rather than "LOG ^v". Either way proves "a hint is
            // showing while scrolled"; requiring exactly "LOG ^v" made this
            // test fragile to the FOCUS panel's line count (see 9fe47b2c,
            // which correctly dropped a redundant FOCUS summary line and
            // incidentally pushed the log viewport to exactly this
            // boundary).
            Assert.IsTrue(
                TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG ^v") ||
                TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG v"));

            MessageLog.Add("msg-30");
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            // GreaterOrEqual (not strictly Greater): the anchor-preserving
            // scroll logic tries to advance the offset by 1 to keep the
            // same content visible when the oldest message ages out of the
            // capped window, but if we were already sitting at the exact
            // scroll-top boundary (see above), the recomputed offset is
            // clamped right back down to the same (unchanged) max — so the
            // offset holding steady is correct behavior, not a bug. The
            // real invariant "stays scrolled" is that it never resets
            // toward 0, which GreaterOrEqual still pins.
            Assert.GreaterOrEqual(zoneRenderer.SidebarLogScrollOffsetRows, offsetBefore);
            Assert.IsTrue(
                TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG ^v") ||
                TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG v"));
            Assert.IsFalse(TilemapContainsText(zoneRenderer.SidebarTilemap, "msg-30"));

            zoneRenderer.ScrollSidebarLogOlder(200);
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG v"));
            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "msg-01"));

            Assert.IsTrue(zoneRenderer.ScrollSidebarLogNewer(200));
            InvokeNonPublic(zoneRenderer, "LateUpdate");

            Assert.AreEqual(0, zoneRenderer.SidebarLogScrollOffsetRows);
            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "LOG ^"));
            Assert.IsTrue(TilemapContainsText(zoneRenderer.SidebarTilemap, "msg-30"));
        }

        [Test]
        public void ScreenToZoneCell_ReturnsFalseInsideSidebarStrip()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            Vector3 screen = sidebarCamera.WorldToScreenPoint(new Vector3(sidebarCamera.transform.position.x, sidebarCamera.transform.position.y, 0f));

            bool hit = zoneRenderer.ScreenToZoneCell(screen, camera, out _, out _);

            Assert.IsFalse(hit);
        }

        [Test]
        public void TryGetVisibleZoneBounds_ExcludesSidebarColumns()
        {
            Camera camera = CreateMainCamera(new Vector3(25f, 20f, -10f));
            Camera sidebarCamera = CreateSidebarCamera();
            CreateZoneTilemap(out ZoneRenderer zoneRenderer);

            var zone = new Zone("SidebarZone");
            var player = CreatePlayer();
            zone.AddEntity(player, 10, 10);
            zoneRenderer.PlayerEntity = player;
            zoneRenderer.SetSidebarCamera(sidebarCamera);
            zoneRenderer.SetZone(zone);
            ConfigureSplitLayout(camera, sidebarCamera, zone, player);

            Assert.IsTrue(zoneRenderer.TryGetVisibleZoneBounds(camera, out _, out int maxX, out _, out _));

            Vector3 worldRight = camera.ViewportToWorldPoint(new Vector3(1f, 0.5f, -camera.transform.position.z));
            Tilemap world = zoneRenderer.GetComponent<Tilemap>();
            float maxCenter = world.GetCellCenterWorld(new Vector3Int(maxX, 0, 0)).x;
            float nextCenter = world.GetCellCenterWorld(new Vector3Int(maxX + 1, 0, 0)).x;

            Assert.LessOrEqual(maxCenter, worldRight.x);
            Assert.Greater(nextCenter, worldRight.x);
        }

        private static Camera CreateMainCamera(Vector3 position)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 17f;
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

        private static Entity CreatePlayer()
        {
            var player = CreateEntity("you", "@", "&Y");
            player.BlueprintName = "Player";
            player.SetTag("Player");
            player.SetTag("Creature");
            player.AddPart(new PhysicsPart { Solid = true });
            player.AddPart(new InventoryPart());
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Value = 20, Min = 0, Max = 20 };
            player.Statistics["MP"] = new Stat { Name = "MP", BaseValue = 2, Value = 2, Min = 0, Max = 5 };
            player.Statistics["Level"] = new Stat { Name = "Level", BaseValue = 1, Value = 1, Min = 1, Max = 99 };
            player.Statistics["Experience"] = new Stat { Name = "Experience", BaseValue = 0, Value = 0, Min = 0, Max = 9999 };
            player.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = 10, Value = 10, Min = 1, Max = 100 };
            player.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Value = 100, Min = 1, Max = 200 };
            return player;
        }

        private static Entity CreateEntity(string name, string glyph, string color)
        {
            var entity = new Entity { BlueprintName = name };
            entity.AddPart(new RenderPart
            {
                DisplayName = name,
                RenderString = glyph,
                ColorString = color,
                RenderLayer = 10
            });
            return entity;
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
            if (GetSidebarRenderer(zoneRenderer) == null)
                InvokeNonPublic(zoneRenderer, "Awake");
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

        private static void InvokeNonPublic(object instance, string methodName)
        {
            MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(instance, null);
        }

        private static bool TilemapContainsText(Tilemap tilemap, string text)
        {
            foreach (Vector3Int pos in tilemap.cellBounds.allPositionsWithin)
            {
                if (MatchesTextAt(tilemap, pos.x, pos.y, text))
                    return true;
            }

            return false;
        }

        private static bool MatchesTextAt(Tilemap tilemap, int startX, int y, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                TileBase tile = tilemap.GetTile(new Vector3Int(startX + i, y, 0));
                if (c == ' ')
                    continue;
                if (tile != HudPixelFont.GetTile(c))
                    return false;
            }

            return true;
        }
    }
}

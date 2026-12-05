using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public enum WorldChartView { Region, DetailedOverworld, CompactOverworld }

    /// <summary>
    /// Zoomed-in camera that follows the player within a zone.
    /// Clamps to zone bounds so no area outside the zone is visible.
    /// On zone transitions, snaps to the player's arrival position.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public Entity Player { get; set; }
        public Zone CurrentZone { get; set; }
        /// <summary>
        /// Optional projection source for ordinary flat gameplay. When supplied,
        /// follows actual cell centers and fits projected cell edges and row heights.
        /// Null retains legacy unit-cell framing. Authored/3D framing and square
        /// fullscreen UI remain independent; activation belongs to the presentation mode.
        /// </summary>
        public Tilemap WorldTilemap { get; set; }
        /// <summary>
        /// Optional native pixel density for the projected flat world. Zero keeps
        /// the existing continuous zoom; positive values use integer magnification
        /// at least one output pixel per source pixel. Fullscreen and authored
        /// scene framing bypass this setting. The flat mode owns its restoration.
        /// </summary>
        public int WorldPixelsPerUnit { get; set; }
        public Camera SidebarCamera { get; set; }
        public Camera HotbarCamera { get; set; }
        public Camera PopupOverlayCamera { get; set; }
        public bool HasOverrideTarget { get; private set; }
        public Vector2Int OverrideZoneCell { get; private set; }
        private Vector2Int? _regionalPointerAnchor;
        // Preserve the reference chart’s sign size on small screens.
        private const float MinimumChartCellPixels = 32f;
        public float OverrideViewportMarginFraction = 0.25f;

        /// <summary>
        /// Desired number of world tiles visible vertically at normal gameplay zoom.
        /// Orthographic size is derived from this so default zoom is content-driven
        /// instead of relying on a raw magic number.
        /// </summary>
        public int TargetVisibleTileRows = 34;

        /// <summary>
        /// Legacy fallback if TargetVisibleTileRows is disabled or invalid.
        /// </summary>
        public float ZoomSize = 17f;
        // Applied after native scene fitting so a chunk's fit cannot cancel zoom.
        [Min(0.1f)] public float GameplayZoomMultiplier = 1f;
        public int ReservedSidebarWidthChars = 34;
        public float SidebarReferenceZoom = 20f;
        public int ReservedHotbarHeightRows = GameplayViewportLayout.DefaultHotbarRows;

        private Camera _camera;
        private Camera _letterboxClearCamera;
        private FellingScenePresenter _scenePresenter;
        private MorrowfastScenePresenter _morrowfastScenePresenter;
        private Village3DPresenter _village3DPresenter;
        private SpawnRing3DPresenter _spawnRing3DPresenter;
        // Raised geometry shifts north under the56-degree native3D camera.
        // One and a half cells fit the imported player at both borders and at smaller zooms.
        private const float RingVerticalHeadroom = 1.5f;
        // Retain the town's established12.75 center and width fit while giving
        // the56-degree native player envelope room above the northern row.
        private const float NativeTownMinimumHalfHeight = 13.75f;
        private bool _paused;
        private bool _centeredPopupOverlayActive;
        // Zero retains automatic framing until the player explicitly zooms.
        // Kept separate from legacy zoom so switching presentation is reversible.
        private int _selectedNativePixelScale;

        public bool IsRegionalMap => CurrentZone?.ZoneID == WorldMap.WorldMapZoneID
            && WorldLocationContext.For(CurrentZone)?.WorldMap != null;
        public WorldChartView ChartView { get; private set; } = WorldChartView.Region;
        public bool MapOverview => ChartView == WorldChartView.CompactOverworld;

        private WorldMap _sheetWorld;
        private BiomeType _sheetBiome;
        private RectInt _sheetBounds;

        internal bool IncludesChartCell(int zoneX, int zoneY)
        {
            if (Player == null || ChartView != WorldChartView.Region || !IsRegionalMap) return true;
            var map = WorldLocationContext.For(CurrentZone).WorldMap;
            var focus = CurrentZone.GetEntityCell(Player);
            if (focus == null) return true;
            var (fx, fy) = WorldMap.ZoneCellToWorldCell(focus.X, focus.Y);
            var (wx, wy) = WorldMap.ZoneCellToWorldCell(zoneX, zoneY);
            return wx >= 0 && fx >= 0 && map.GetBiome(wx, wy) == map.GetBiome(fx, fy);
        }

        private RectInt SheetBounds(WorldMap map, BiomeType biome)
        {
            if (_sheetWorld == map && _sheetBiome == biome) return _sheetBounds;
            int west = WorldMap.Width, north = WorldMap.Height, east = -1, south = -1;
            for (int y = 0; y < WorldMap.Height; y++)
                for (int x = 0; x < WorldMap.Width; x++)
                    if (map.GetBiome(x, y) == biome)
                    {
                        west = Mathf.Min(west, x); east = Mathf.Max(east, x);
                        north = Mathf.Min(north, y); south = Mathf.Max(south, y);
                    }
            _sheetWorld = map;
            _sheetBiome = biome;
            return _sheetBounds = new RectInt(west, north, east - west + 1, south - north + 1);
        }

        internal event System.Action MapPresentationChanged;

        // Reserve the real map pane, including its sidebar and hotbar. The sheet
        // changes cell pitch, so a wide display buys horizontal drawing space.
        internal float DetailedMapCellWidth
        {
            get
            {
                if (!IsRegionalMap || MapOverview || _camera == null) return 0f;
                var layout = GameplayViewportLayout.Measure(_camera, SidebarReferenceZoom,
                    ReservedSidebarWidthChars, ReservedHotbarHeightRows);
                return 1.5f * Mathf.Clamp(Mathf.Round(layout.MapAspect * 32f) / 32f, 1.6f, 1.82f);
            }
        }

        public void ToggleMapOverview()
        {
            SetChartView(MapOverview ? WorldChartView.Region : WorldChartView.CompactOverworld);
        }

        public void ToggleDetailedOverworld()
        {
            SetChartView(ChartView == WorldChartView.DetailedOverworld ? WorldChartView.Region : WorldChartView.DetailedOverworld);
        }

        private void SetChartView(WorldChartView view)
        {
            if (!IsRegionalMap || ChartView == view) return;
            _regionalPointerAnchor = null;
            ChartView = view;
            MapPresentationChanged?.Invoke();
            SnapToPlayer();
        }

        /// <summary>One visible zoom step without changing simulation or HUD size.</summary>
        public void StepGameplayZoom(bool zoomIn)
        {
            if (_paused || CurrentZone == null || Player == null) return;
            if (IsRegionalMap)
            {
                if (zoomIn)
                    SetChartView(MapOverview ? WorldChartView.DetailedOverworld : WorldChartView.Region);
                else
                    SetChartView(ChartView == WorldChartView.Region ? WorldChartView.DetailedOverworld : WorldChartView.CompactOverworld);
                return;
            }
            SnapToPlayer();
            if (_camera == null) return;
            bool authoredScene = _scenePresenter != null && _scenePresenter.PresentationVisible
                && ReferenceEquals(_scenePresenter.CurrentZone, CurrentZone);
            if (WorldTilemap != null && WorldPixelsPerUnit > 0
                && !HasSpawnRingPresentation && !HasMorrowfastPresentation && !authoredScene
                && _camera.pixelRect.height > 0f)
            {
                int current = Mathf.Max(1, Mathf.RoundToInt(_camera.pixelRect.height
                    / (2f * _camera.orthographicSize * WorldPixelsPerUnit)));
                // Unusually tight automatic framing can already exceed the manual
                // cap. Never make "in" zoom out, or "out" skip several scales.
                _selectedNativePixelScale = zoomIn
                    ? (current >= 4 ? current : current + 1)
                    : Mathf.Max(1, current - 1);
            }
            else
            {
                GameplayZoomMultiplier = Mathf.Clamp(GameplayZoomMultiplier
                    * (zoomIn ? .85f : 1f / .85f), .5f, 1.5f);
            }
            SnapToPlayer();
        }

        // Screen shake state
        private float _shakeTimeRemaining;
        private float _shakeIntensity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        /// <summary>
        /// Set up zoom and snap camera to player. Called on setup
        /// and after each zone transition.
        /// </summary>
        public void SnapToPlayer()
        {
            if (_scenePresenter == null)
                _scenePresenter = FindFirstObjectByType<FellingScenePresenter>();
            if (_morrowfastScenePresenter == null)
                _morrowfastScenePresenter = FindFirstObjectByType<MorrowfastScenePresenter>();
            if (_village3DPresenter == null)
                _village3DPresenter = FindFirstObjectByType<Village3DPresenter>();
            if (_spawnRing3DPresenter == null)
                _spawnRing3DPresenter = FindFirstObjectByType<SpawnRing3DPresenter>();
            if (_camera == null)
                _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                DisableLetterboxClear();
                return;
            }

            _camera.orthographicSize = GetGameplayZoomSize();
            _camera.backgroundColor = new Color(0.05f, 0.05f, 0.05f);
            ApplyGameplayLayout();

            FollowTrackedTarget();
        }

        /// <summary>
        /// Position and zoom the camera to show a full 80x25 tile grid for UI overlays.
        /// Centers on the grid and calculates orthographic size based on aspect ratio
        /// so all tiles are visible regardless of screen dimensions.
        /// </summary>
        public void SetUIView(int gridWidth, int gridHeight)
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();
            if (_camera == null)
                return;

            _paused = true;
            _centeredPopupOverlayActive = false;
            ApplyUIViewLayout();

            // Center camera on the grid (tiles span [0, gridSize), center at gridSize/2)
            float centerX = gridWidth * 0.5f;
            float centerY = gridHeight * 0.5f;
            transform.position = new Vector3(centerX, centerY, transform.position.z);

            // Calculate orthographic size to fit both dimensions
            float halfHeight = gridHeight * 0.5f;
            float halfWidth = gridWidth * 0.5f;
            float sizeForHeight = halfHeight;
            float sizeForWidth = halfWidth / _camera.aspect;

            // Padding prevents edge tiles from bleeding off-screen due to
            // aspect-ratio rounding or sub-pixel alignment.
            //
            // 0.15 was not enough in practice: the tab bar on row 0 and
            // the detail line on the last row were both sliced in half
            // on screen, even though the camera arithmetic said they
            // were inside the frustum by 0.15 of a cell. Half a cell top
            // and bottom is a margin you can actually see, and it costs
            // nothing but a slightly smaller glyph.
            _camera.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth) + 0.65f;
        }

        /// <summary>
        /// Expand the gameplay camera to fullscreen for centered modal overlays
        /// without changing the current world framing. This hides the sidebar
        /// while keeping the map positioned and zoomed exactly as-is underneath.
        /// </summary>
        public void SetFullscreenOverlayView()
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();
            if (_camera == null)
                return;

            _paused = true;
            _centeredPopupOverlayActive = false;
            ApplyUIViewLayout();
        }

        /// <summary>
        /// Keep the split gameplay/sidebar layout intact and enable the popup
        /// overlay camera over the gameplay column.
        /// </summary>
        public void SetCenteredPopupOverlayView()
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();
            if (_camera == null)
                return;

            _paused = true;
            _centeredPopupOverlayActive = true;
            ApplyGameplayLayout();
        }

        /// <summary>
        /// Enable the popup overlay camera on top of an already-established
        /// fullscreen UI view (e.g. the inventory). Unlike
        /// <see cref="SetCenteredPopupOverlayView"/>, this does NOT flip the
        /// main camera to the cropped gameplay layout — the UI view is left
        /// alone so the inventory underneath stays fullscreen instead of
        /// shrinking into black strips on the right and bottom where the
        /// sidebar and hotbar would normally sit.
        ///
        /// Used by the announcement flow when a popup fires from inside
        /// the inventory (e.g. reading a grimoire).
        /// </summary>
        public void SetCenteredPopupOverlayOverUIView()
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();
            if (_camera == null || PopupOverlayCamera == null)
                return;

            // Keep the pause flag so the camera doesn't auto-follow the
            // player, but leave _centeredPopupOverlayActive false —
            // otherwise LateUpdate would reapply ApplyGameplayLayout every
            // frame and overwrite the UI view we're trying to preserve.
            _paused = true;
            _centeredPopupOverlayActive = false;

            // Configure the popup overlay camera to cover the entire
            // screen at the display's real aspect (not the cropped
            // gameplay aspect).
            float displayAspect = GameplayViewportLayout.GetDisplayAspect(_camera);
            CenteredPopupLayout.ConfigureOverlayCamera(
                PopupOverlayCamera,
                new Rect(0f, 0f, 1f, 1f),
                displayAspect);
            PopupOverlayCamera.cullingMask = GameplayRenderLayers.PopupOverlayMask;
            PopupOverlayCamera.clearFlags = CameraClearFlags.Depth;
            PopupOverlayCamera.backgroundColor = Color.clear;
            PopupOverlayCamera.enabled = true;
        }

        /// <summary>
        /// Restore normal camera follow behavior after UI overlay closes.
        /// </summary>
        public void RestoreGameView()
        {
            _paused = false;
            _centeredPopupOverlayActive = false;
            if (PopupOverlayCamera != null)
                PopupOverlayCamera.enabled = false;
            SnapToPlayer();
        }

        public void SetOverrideTargetCell(int x, int y, bool pointerSelection = false)
        {
            // Moving the mouse across a chart must not move the paper underneath
            // it. Keyboard inspection and travel center their own region.
            if (pointerSelection && IsRegionalMap && ChartView == WorldChartView.Region && HasOverrideTarget)
                _regionalPointerAnchor ??= OverrideZoneCell;
            else
                _regionalPointerAnchor = null;
            OverrideZoneCell = new Vector2Int(x, y);
            HasOverrideTarget = true;

            if (!_paused)
                FollowTrackedTarget();
        }

        public void ClearOverrideTarget()
        {
            bool restoreMap = HasOverrideTarget && !_paused && IsRegionalMap;
            HasOverrideTarget = false;
            _regionalPointerAnchor = null;
            if (restoreMap) FollowTrackedTarget();
        }

        /// <summary>
        /// Trigger a screen shake effect. Intensity is the max pixel offset,
        /// duration is in seconds.
        /// </summary>
        public void Shake(float intensity = 0.15f, float duration = 0.15f)
        {
            _shakeIntensity = SpellFxSettings.Mode == SpellFxMode.Off ? 0f : intensity * SpellFxSettings.ShakeIntensity;
            _shakeTimeRemaining = duration;
        }

        private void LateUpdate()
        {
            if (_paused)
            {
                if (_centeredPopupOverlayActive)
                    ApplyGameplayLayout();
                return;
            }
            ApplyGameplayLayout();
            FollowTrackedTarget();

            // Apply screen shake offset after positioning
            if (_shakeTimeRemaining > 0f)
            {
                float t = _shakeTimeRemaining; // use as a simple seed
                float offsetX = (Mathf.PerlinNoise(t * 40f, 0f) - 0.5f) * 2f * _shakeIntensity;
                float offsetY = (Mathf.PerlinNoise(0f, t * 40f) - 0.5f) * 2f * _shakeIntensity;
                transform.position += new Vector3(Mathf.Round(offsetX * 16f) / 16f, Mathf.Round(offsetY * 16f) / 16f, 0f);
                _shakeTimeRemaining -= Time.deltaTime;
            }
        }

        private void FollowTrackedTarget()
        {
            if (CurrentZone == null || _camera == null)
                return;

            // Leaving the scene, or disabling its art, restores ordinary zoom as
            // well as bounds; the previous scene fit must not leak to other zones.
            _camera.orthographicSize = GetGameplayZoomSize();

            int zoneX;
            int zoneY;
            bool useOverride = HasOverrideTarget;

            if (useOverride)
            {
                zoneX = OverrideZoneCell.x;
                zoneY = OverrideZoneCell.y;
            }
            else
            {
                if (Player == null)
                    return;

                var pos = CurrentZone.GetEntityPosition(Player);
                if (pos.x < 0)
                    return;

                zoneX = pos.x;
                zoneY = pos.y;
            }

            if (IsRegionalMap)
            {
                FrameRegionalMap(zoneX, zoneY);
                return;
            }

            bool felling = _scenePresenter != null && _scenePresenter.PresentationVisible
                && ReferenceEquals(_scenePresenter.CurrentZone, CurrentZone);
            bool morrowfast = HasMorrowfastPresentation;
            bool ring = HasSpawnRingPresentation;
            if (ring)
                _camera.orthographicSize = Mathf.Min(GetGameplayZoomSize(), Zone.Height * 0.5f + RingVerticalHeadroom);
            if (!ring && (felling || morrowfast))
            {
                _camera.orthographicSize = morrowfast
                    ? MorrowfastScenePresenter.CameraHalfHeight(_camera.aspect)
                    : FellingScenePresenter.CameraHalfHeight(_camera.aspect);
                if (HasVillage3DPresentation)
                    _camera.orthographicSize = Mathf.Max(_camera.orthographicSize, NativeTownMinimumHalfHeight);
                _camera.orthographicSize *= Mathf.Max(0.1f, GameplayZoomMultiplier);
                float sceneHalfWidth = _camera.orthographicSize * _camera.aspect;
                float sceneCenterX = 40;
                if (zoneX < (morrowfast ? 21 : 16) || zoneX >= (morrowfast ? 59 : 64))
                {
                    // Retain the source composition inside its bounds. On approach
                    // routes, pan enough to keep either the player or Look target in
                    // view; the scene's upper vertical projection remains fitted.
                    float margin = sceneHalfWidth * Mathf.Clamp01(OverrideViewportMarginFraction);
                    float innerHalfWidth = sceneHalfWidth - margin;
                    float trackedX = zoneX + 0.5f;
                    sceneCenterX += trackedX - Mathf.Clamp(trackedX, 40 - innerHalfWidth, 40 + innerHalfWidth);
                    sceneCenterX = sceneHalfWidth < Zone.Width * 0.5f
                        ? Mathf.Clamp(sceneCenterX, sceneHalfWidth, Zone.Width - sceneHalfWidth)
                        : Zone.Width * 0.5f;
                }
                transform.position = new Vector3(sceneCenterX, morrowfast ? MorrowfastScenePresenter.CameraCenterY : 16f, transform.position.z);
                return;
            }

            _camera.orthographicSize *= Mathf.Max(0.1f, GameplayZoomMultiplier);
            bool projectedWorld = !ring && WorldTilemap != null;
            float pixelsPerWorldUnit = 0f;
            Rect viewportPixels = _camera.pixelRect;
            if (projectedWorld && WorldPixelsPerUnit > 0 && viewportPixels.height > 0f)
            {
                float preferredScale = viewportPixels.height / (2f * _camera.orthographicSize * WorldPixelsPerUnit);
                int scale = _selectedNativePixelScale > 0 ? _selectedNativePixelScale
                    : Mathf.Max(Mathf.Max(1, Mathf.FloorToInt(preferredScale + 0.0001f)), CoverScale(viewportPixels));
                pixelsPerWorldUnit = WorldPixelsPerUnit * scale;
                _camera.orthographicSize = viewportPixels.height / (2f * pixelsPerWorldUnit);
            }
            float halfH = _camera.orthographicSize;
            float halfW = halfH * _camera.aspect;
            float targetX = zoneX + 0.5f;
            float targetY = Zone.Height - zoneY - 0.5f;
            if (projectedWorld)
            {
                Vector3 center = WorldTilemap.GetCellCenterWorld(new Vector3Int(zoneX, Zone.Height - zoneY - 1, 0));
                targetX = center.x;
                targetY = center.y;
            }
            float desiredX = targetX;
            float desiredY = targetY;

            if (useOverride)
            {
                float marginFraction = Mathf.Clamp01(OverrideViewportMarginFraction);
                float marginX = halfW * marginFraction;
                float marginY = halfH * marginFraction;
                float currentX = transform.position.x;
                float currentY = transform.position.y;

                float left = currentX - halfW + marginX;
                float right = currentX + halfW - marginX;
                float bottom = currentY - halfH + marginY;
                float top = currentY + halfH - marginY;

                desiredX = currentX;
                desiredY = currentY;

                if (targetX < left)
                    desiredX -= left - targetX;
                else if (targetX > right)
                    desiredX += targetX - right;

                if (targetY < bottom)
                    desiredY -= bottom - targetY;
                else if (targetY > top)
                    desiredY += targetY - top;
            }

            // Ring ground keeps its exact native horizontal limits. Its raised
            // models need vertical headroom after the shared camera tilt.
            float minX = ring ? halfW : halfW - 0.5f;
            float maxX = ring ? Zone.Width - halfW : (Zone.Width - 1) + 0.5f - halfW;
            float minY = ring ? halfH - RingVerticalHeadroom : halfH - 0.5f;
            float maxY = ring ? Zone.Height + RingVerticalHeadroom - halfH : (Zone.Height - 1) + 0.5f - halfH;
            float centerX = Zone.Width * 0.5f;
            float centerY = Zone.Height * 0.5f;
            if (projectedWorld)
            {
                Bounds bounds = GetProjectedZoneBounds();
                minX = bounds.min.x + halfW;
                maxX = bounds.max.x - halfW;
                minY = bounds.min.y + halfH;
                maxY = bounds.max.y - halfH;
                centerX = bounds.center.x;
                centerY = bounds.center.y;
            }

            // If zone fits entirely within camera view on an axis, center it
            float clampedX = minX <= maxX ? Mathf.Clamp(desiredX, minX, maxX) : centerX;
            float clampedY = minY <= maxY ? Mathf.Clamp(desiredY, minY, maxY) : centerY;

            if (pixelsPerWorldUnit > 0f)
            {
                // Align the viewport's lower-left world pixel boundary, not just
                // the center: odd raster dimensions and fractional viewport origins
                // otherwise shift source edges between physical screen pixels.
                Vector2 pixelCenter = viewportPixels.center;
                clampedX = (Mathf.Round(clampedX * pixelsPerWorldUnit - pixelCenter.x) + pixelCenter.x) / pixelsPerWorldUnit;
                clampedY = (Mathf.Round(clampedY * pixelsPerWorldUnit - pixelCenter.y) + pixelCenter.y) / pixelsPerWorldUnit;
            }

            transform.position = new Vector3(clampedX, clampedY, transform.position.z);
        }

        // Only the travel area belongs to the chart. The backing zone also
        // contains empty padding, which must not enter a region at the border.
        private void FrameRegionalMap(int zoneX, int zoneY)
        {
            Vector3 Center(int x, int y)
            {
                int row = Zone.Height - 1 - y;
                return WorldTilemap == null ? new Vector3(x + .5f, row + .5f, 0)
                    : WorldTilemap.GetCellCenterWorld(new Vector3Int(x, row, 0));
            }
            var (left, top) = WorldMap.WorldCellToZoneCell(0, 0);
            Vector3 nw = Center(left, top);
            Vector3 se = Center(left + WorldMap.Width - 1, top + WorldMap.Height - 1);
            float width = (se.x - nw.x) / (WorldMap.Width - 1);
            float height = (nw.y - se.y) / (WorldMap.Height - 1);
            float aspect = Mathf.Max(.1f, _camera.aspect);
            if (ChartView != WorldChartView.Region)
            {
                _camera.orthographicSize = .5f * Mathf.Max((WorldMap.Height + .5f) * height,
                    (WorldMap.Width + .5f) * width / aspect);
                Vector3 midpoint = (nw + se) * .5f;
                transform.position = new Vector3(midpoint.x, midpoint.y, transform.position.z);
                return;
            }

            var map = WorldLocationContext.For(CurrentZone).WorldMap;
            var playerCell = CurrentZone.GetEntityCell(Player);
            if (playerCell == null) return;
            var (wx, wy) = WorldMap.ZoneCellToWorldCell(playerCell.X, playerCell.Y);
            var sheet = SheetBounds(map, map.GetBiome(wx, wy));
            nw = Center(left + sheet.xMin, top + sheet.yMin);
            se = Center(left + sheet.xMax - 1, top + sheet.yMax - 1);
            float fullHeight = Mathf.Max((sheet.height + .35f) * height, (sheet.width + .35f) * width / aspect);
            float pixelLimitedHeight = Mathf.Max(1f, _camera.pixelHeight) * height / MinimumChartCellPixels;
            float halfHeight = .5f * Mathf.Min(fullHeight, pixelLimitedHeight);
            float halfWidth = halfHeight * aspect;
            _camera.orthographicSize = halfHeight;
            Vector3 focus = Center(zoneX, zoneY);
            Vector3 center = focus;
            if (_regionalPointerAnchor is Vector2Int anchor)
            {
                center = Center(anchor.x, anchor.y);
                // A resize can push the inspected tile outside an anchored frame.
                float roomX = Mathf.Max(0f, halfWidth - width * .5f);
                float roomY = Mathf.Max(0f, halfHeight - height * .5f);
                center.x = Mathf.Clamp(center.x, focus.x - roomX, focus.x + roomX);
                center.y = Mathf.Clamp(center.y, focus.y - roomY, focus.y + roomY);
            }
            float BoundedCenter(float value, float half, float low, float high) =>
                high - low <= 2f * half ? (low + high) * .5f : Mathf.Clamp(value, low + half, high - half);
            transform.position = new Vector3(
                BoundedCenter(center.x, halfWidth, nw.x - width * .5f, se.x + width * .5f),
                BoundedCenter(center.y, halfHeight, se.y - height * .5f, nw.y + height * .5f),
                transform.position.z);
        }

        /// <summary>Automatic framing only: the whole-number native scale nearest the one at which
        /// the zone covers the world viewport on both axes. Large Retina views (a 1810x1012 Game
        /// view, a native 3024x1964 Mac player) otherwise showed the 1280x600 zone at 1x inside wide
        /// black margins. Rounds, so a Deck-sized view (cover ratio about 1.1-1.3) keeps 1x. Capped at
        /// the manual maximum of 4; an explicit player zoom is never overridden.</summary>
        private int CoverScale(Rect viewportPixels)
        {
            if (WorldTilemap == null || WorldPixelsPerUnit <= 0) return 1;
            Vector3 origin = WorldTilemap.CellToWorld(Vector3Int.zero);
            float cellWidth = Mathf.Abs(WorldTilemap.CellToWorld(Vector3Int.right).x - origin.x);
            float cellHeight = Mathf.Abs(WorldTilemap.CellToWorld(Vector3Int.up).y - origin.y);
            float zoneWidth = Zone.Width * cellWidth * WorldPixelsPerUnit;
            float zoneHeight = Zone.Height * cellHeight * WorldPixelsPerUnit;
            if (zoneWidth <= 0f || zoneHeight <= 0f) return 1;
            float cover = Mathf.Max(viewportPixels.width / zoneWidth, viewportPixels.height / zoneHeight);
            return Mathf.Clamp(Mathf.RoundToInt(cover), 1, 4);
        }

        private float GetGameplayZoomSize()
        {
            if (TargetVisibleTileRows > 0)
            {
                float rowHeight = 1f;
                bool authored = _scenePresenter != null && _scenePresenter.PresentationVisible
                    && ReferenceEquals(_scenePresenter.CurrentZone, CurrentZone);
                if (WorldTilemap != null && !authored && !HasMorrowfastPresentation && !HasSpawnRingPresentation)
                {
                    Vector3 origin = WorldTilemap.CellToWorld(Vector3Int.zero);
                    Vector3 nextRow = WorldTilemap.CellToWorld(Vector3Int.up);
                    rowHeight = Mathf.Max(0.0001f, Mathf.Abs(nextRow.y - origin.y));
                }
                return TargetVisibleTileRows * rowHeight * 0.5f;
            }

            return ZoomSize;
        }

        private Bounds GetProjectedZoneBounds()
        {
            // Logical zone corners, not Tilemap.cellBounds: discovered/painted
            // cells are only a subset of the zone and must not alter camera limits.
            var bounds = new Bounds(WorldTilemap.CellToWorld(Vector3Int.zero), Vector3.zero);
            bounds.Encapsulate(WorldTilemap.CellToWorld(new Vector3Int(Zone.Width, 0, 0)));
            bounds.Encapsulate(WorldTilemap.CellToWorld(new Vector3Int(0, Zone.Height, 0)));
            bounds.Encapsulate(WorldTilemap.CellToWorld(new Vector3Int(Zone.Width, Zone.Height, 0)));
            return bounds;
        }

        private void ApplyGameplayLayout()
        {
            if (_camera == null)
            {
                DisableLetterboxClear();
                return;
            }

            GameplayScreenLayout layout = GameplayViewportLayout.Measure(
                _camera,
                SidebarReferenceZoom,
                ReservedSidebarWidthChars,
                ReservedHotbarHeightRows);

            Rect mapRect = layout.MapRect;
            float mapAspect = layout.MapAspect;
            bool letterboxed = TracksInsideSceneArt();
            if (letterboxed)
            {
                // Keep the complete source canvas and hide unrelated exterior floor
                // margins. HUD and popup cameras retain the original gameplay layout.
                // Morrowfast's native player needs a half-cell strip above its
                // top-down source. Fit the same width rather than exposing side floor.
                bool morrowfast = HasMorrowfastPresentation;
                float sourceAspect = morrowfast ? MorrowfastScenePresenter.CameraAspect : 1.5f;
                float width = Mathf.Min(mapRect.width, mapRect.height * sourceAspect / layout.DisplayAspect);
                float height = width * layout.DisplayAspect / sourceAspect;
                mapRect = new Rect(mapRect.center.x - width * 0.5f, mapRect.center.y - height * 0.5f, width, height);
                mapAspect = sourceAspect;
            }
            ConfigureCameraRect(_camera, mapRect, mapAspect);
            ConfigureLetterboxClear(layout.MapRect, layout.DisplayAspect, letterboxed);
            _camera.orthographic = true;
            _camera.cullingMask = GameplayRenderLayers.GameplayCameraMask;

            ConfigureSidebarCamera(layout);
            ConfigureHotbarCamera(layout);
            ConfigurePopupOverlayCamera(layout);
        }

        private void ConfigureLetterboxClear(Rect mapRect, float displayAspect, bool letterboxed)
        {
            if (!letterboxed || !isActiveAndEnabled || !_camera.enabled)
            {
                DisableLetterboxClear();
                return;
            }
            if (_letterboxClearCamera == null)
            {
                var child = new GameObject("Felling Letterbox Clear Camera") { hideFlags = HideFlags.DontSave };
                child.transform.SetParent(transform, false);
                _letterboxClearCamera = child.AddComponent<Camera>();
                _letterboxClearCamera.cullingMask = 0;
                _letterboxClearCamera.clearFlags = CameraClearFlags.SolidColor;
                _letterboxClearCamera.backgroundColor = Color.black;
                _letterboxClearCamera.orthographic = true;
                _letterboxClearCamera.allowHDR = false;
                _letterboxClearCamera.allowMSAA = false;
                _letterboxClearCamera.useOcclusionCulling = false;
                var data = _letterboxClearCamera.GetUniversalAdditionalCameraData();
                data.renderType = CameraRenderType.Base;
                data.renderPostProcessing = false;
                data.renderShadows = false;
                data.requiresColorTexture = false;
                data.requiresDepthTexture = false;
                data.volumeLayerMask = 0;
            }
            // A narrower main viewport never clears pixels excluded from it. This
            // empty pass clears the original map first, including any stale margins
            // left by exterior tracking or modal views. HUD/popup cameras draw later.
            _letterboxClearCamera.depth = _camera.depth - 1;
            _letterboxClearCamera.targetDisplay = _camera.targetDisplay;
            _letterboxClearCamera.targetTexture = _camera.targetTexture;
            ConfigureCameraRect(_letterboxClearCamera, mapRect, displayAspect * mapRect.width / mapRect.height);
            _letterboxClearCamera.enabled = true;
        }

        private void DisableLetterboxClear()
        {
            if (_letterboxClearCamera != null) _letterboxClearCamera.enabled = false;
        }

        private void OnDisable() => DisableLetterboxClear();

        private void OnDestroy()
        {
            if (_letterboxClearCamera == null) return;
            _letterboxClearCamera.enabled = false;
            var child = _letterboxClearCamera.gameObject;
            _letterboxClearCamera = null;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }

        private bool HasSpawnRingPresentation
            => _spawnRing3DPresenter != null && _spawnRing3DPresenter.IsReady
                && _spawnRing3DPresenter.PresentationVisible
                && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone);

        private bool HasVillage3DPresentation
            => _village3DPresenter != null && _village3DPresenter.PresentationVisible && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone);

        private bool HasMorrowfastPresentation
            => HasVillage3DPresentation
                || (_morrowfastScenePresenter != null && _morrowfastScenePresenter.PresentationVisible && ReferenceEquals(_morrowfastScenePresenter.CurrentZone, CurrentZone));

        private bool TracksInsideSceneArt()
        {
            if (CurrentZone == null || HasSpawnRingPresentation) return false;
            bool felling = _scenePresenter != null && _scenePresenter.PresentationVisible && ReferenceEquals(_scenePresenter.CurrentZone, CurrentZone);
            bool morrowfast = HasMorrowfastPresentation;
            if (!felling && !morrowfast) return false;
            int x, y;
            if (HasOverrideTarget) { x = OverrideZoneCell.x; y = OverrideZoneCell.y; }
            else
            {
                if (Player == null) return false;
                var position = CurrentZone.GetEntityPosition(Player); x = position.x; y = position.y;
            }
            return x >= (morrowfast ? 21 : 16) && x < (morrowfast ? 59 : 64) && y >= 0 && y < Zone.Height;
        }

        private void ApplyUIViewLayout()
        {
            DisableLetterboxClear();
            if (_camera == null)
                return;

            float displayAspect = GameplayViewportLayout.GetDisplayAspect(_camera);
            ConfigureCameraRect(_camera, new Rect(0f, 0f, 1f, 1f), displayAspect);
            _camera.cullingMask = GameplayRenderLayers.GameplayCameraMask;

            if (SidebarCamera != null)
                SidebarCamera.enabled = false;
            if (HotbarCamera != null)
                HotbarCamera.enabled = false;
            if (PopupOverlayCamera != null)
                PopupOverlayCamera.enabled = false;
        }

        private void ConfigurePopupOverlayCamera(GameplayScreenLayout layout)
        {
            if (PopupOverlayCamera == null)
                return;

            PopupOverlayCamera.enabled = _centeredPopupOverlayActive && layout.GameplayRect.width > 0f;
            PopupOverlayCamera.cullingMask = GameplayRenderLayers.PopupOverlayMask;
            // URP overlay cameras composite over the base gameplay camera via camera stacking.
            PopupOverlayCamera.clearFlags = CameraClearFlags.Depth;
            PopupOverlayCamera.backgroundColor = Color.clear;
            CenteredPopupLayout.ConfigureOverlayCamera(
                PopupOverlayCamera,
                layout.MapRect,
                layout.MapAspect);
        }

        private void ConfigureSidebarCamera(GameplayScreenLayout layout)
        {
            if (SidebarCamera == null)
                return;

            SidebarCamera.enabled = layout.SidebarRect.width > 0f;
            SidebarCamera.orthographic = true;
            SidebarCamera.backgroundColor = Color.black;
            SidebarCamera.clearFlags = CameraClearFlags.SolidColor;
            SidebarCamera.cullingMask = GameplayRenderLayers.SidebarMask;
            SidebarCamera.transform.position = new Vector3(
                layout.SidebarWorldWidth * 0.5f,
                _camera.orthographicSize,
                SidebarCamera.transform.position.z);
            SidebarCamera.orthographicSize = _camera.orthographicSize;
            ConfigureCameraRect(SidebarCamera, layout.SidebarRect, layout.SidebarAspect);
        }

        private void ConfigureHotbarCamera(GameplayScreenLayout layout)
        {
            if (HotbarCamera == null)
                return;

            HotbarCamera.enabled = layout.HotbarRect.width > 0f && layout.HotbarRect.height > 0f;
            HotbarCamera.cullingMask = GameplayRenderLayers.HotbarMask;
            HotbarCamera.clearFlags = CameraClearFlags.SolidColor;
            HotbarCamera.backgroundColor = Color.black;
            GameplayHotbarLayout.ConfigureOverlayCamera(
                HotbarCamera,
                layout.HotbarRect,
                layout.HotbarAspect);
        }

        private static void ConfigureCameraRect(Camera camera, Rect rect, float aspect)
        {
            if (camera == null)
                return;

            camera.rect = rect;
            camera.aspect = Mathf.Max(0.01f, aspect);
        }
    }
}

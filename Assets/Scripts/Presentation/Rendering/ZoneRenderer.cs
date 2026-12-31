using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Tilemaps;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// MonoBehaviour that renders a Zone onto a Unity Tilemap.
    /// World rendering is ASCII-only: the top visible entity contributes a single
    /// CP437 glyph from RenderString and a foreground tint from ColorString.
    /// 
    /// This is the only component that bridges the pure C# simulation
    /// to Unity's rendering. Attach to a GameObject with a Tilemap + Grid.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public partial class ZoneRenderer : MonoBehaviour
    {
        /// <summary>
        /// The zone currently being rendered.
        /// </summary>
        public Zone CurrentZone { get; private set; }

        /// <summary>
        /// Background tone for visually blank cells.
        /// </summary>
        public Color BackgroundColor = new Color(0.05f, 0.05f, 0.05f);
        public Color UnexploredColor = new Color(0.15f, 0.15f, 0.18f, 0.75f);

        /// <summary>
        /// When true, zone rendering is suppressed (e.g. inventory screen is open).
        /// </summary>
        // Fullscreen canvas ownership is implemented in ZoneRenderer.FlatPixel.cs.

        /// <summary>
        /// The player entity. Used for field-of-view calculations.
        /// </summary>
        public Entity PlayerEntity;

        /// <summary>
        /// FOV radius in tiles from the player.
        /// </summary>
        public int FovRadius = 999;

        [Tooltip("Temporarily reveal the complete 3D zone without changing gameplay sight or exploration.")]
        public bool RevealEntire3DZone;

        /// <summary>
        /// Persistent sidebar width in narrow text columns.
        /// </summary>
        public int SidebarWidthChars = 34;

        /// <summary>
        /// Reference orthographic size at which message text appears at 1:1 scale.
        /// At other zoom levels, message text scales proportionally.
        /// </summary>
        public float MessageReferenceZoom = 20f;

        private Tilemap _tilemap;
        private Tilemap _bgTilemap;
        private Tilemap _fxTilemap;
        private FlatQuestCueLayer _questCueLayer;
        private FlatThreatCueLayer _threatCueLayer;
        private AnimatedEnvironmentRenderer _animatedEnvRenderer; // Pass 5
        private AnimatedEntityRenderer _entityVisualRenderer;
        internal AnimatedEntityRenderer CombatActors => _entityVisualRenderer;
        // Pass 6 (GlyphGhostRenderer — motion-ghost trails) REMOVED.
        // It painted a fading CP437 copy of a mover at its previous cell.
        // Two defects made it unshippable and one made it unwanted:
        //   - It captured from the main tilemap BEFORE the sprite pass
        //     claimed the cell, so a sprite-rendered actor smeared an
        //     ASCII glyph behind itself.
        //   - PostRender was its only clock and ran only on the full-redraw
        //     path, which fires once per PLAYER MOVE — so "6 frames" of
        //     decay was really 6 player turns, and a ghost sat at full
        //     alpha until the next step.
        //   - Asked about it, the user's answer was that the ghost should
        //     not appear at all. Removed rather than left disabled.
        private EnvironmentSpriteRenderer _envSpriteRenderer;     // Pass 7
        private FellingScenePresenter _fellingScenePresenter;
        public FellingScenePresenter FellingPresenter => _fellingScenePresenter;
        private FellingDressingPresenter _fellingDressingPresenter;
        public FellingDressingPresenter FellingDressingPresenter => _fellingDressingPresenter;
        private MorrowfastScenePresenter _morrowfastScenePresenter;
        private Village3DPresenter _village3DPresenter;
        public Village3DPresenter Village3D => _village3DPresenter;
        private SpawnRing3DPresenter _spawnRing3DPresenter;
        public SpawnRing3DPresenter SpawnRing3D => _spawnRing3DPresenter;
        public MorrowfastScenePresenter MorrowfastPresenter => _morrowfastScenePresenter;
        private CavesOfOoo.Presentation.Effects.LightSourceSpriteHook _lightSourceHook; // Pass 8

        /// <summary>
        /// Horizontal sub-cell tilemap overlaid on the main tilemap for
        /// HTML-faithful water rendering. cellSize = (1/N, 1, 0) so each
        /// zone cell maps to N fine tiles across. Painted only on
        /// FlowsEast water cells — village N→S water stays at coarse
        /// resolution on the main tilemap.
        /// </summary>
        private Tilemap _fineWaterTilemap;
        private Transform _fineWaterGridTransform;

        /// <summary>
        /// Sub-tiles per zone cell on EACH axis. 2 gives a 2×2 grid = 4
        /// sub-tiles per cell, yielding 4× wave resolution over the coarse
        /// main tilemap. FineWaterTilemap's Grid cellSize must match
        /// (1/N, 1/N, 0). Water glyphs (= - ~ . *) are horizontally
        /// symmetric and read correctly when shrunk to square sub-tiles.
        /// </summary>
        private const int FineWaterSubdivisions = 2;

        /// <summary>Fine tile size in world units on each axis = 1 / FineWaterSubdivisions.</summary>
        private const float FineWaterCellSize = 1f / FineWaterSubdivisions;

        private Tilemap _sidebarBgTilemap;
        private Tilemap _sidebarTilemap;
        private Transform _sidebarGridTransform;
        private Material _sidebarUiMaterial;
        private Grid _hotbarGrid;
        private Tilemap _hotbarBgTilemap;
        private Tilemap _hotbarTilemap;
        private Transform _hotbarGridTransform;
        private Material _hotbarUiMaterial;
        private Grid _popupOverlayGrid;
        private Tilemap _popupOverlayBgTilemap;
        private Tilemap _popupOverlayTilemap;
        private Transform _popupOverlayGridTransform;
        private Material _popupOverlayUiMaterial;
        private AsciiFxRenderer _asciiFxRenderer;
        private WorldFxCoordinator _worldFxCoordinator;
        public WorldFxCoordinator WorldFx => _worldFxCoordinator;
        private CampfireEmberRenderer _campfireEmberRenderer;
        private RegionalRain _rain;
        private RegionalAtmosphere _atmosphere;
        private AmbientMotesRenderer _ambientMotesRenderer;     // Round 5
        private WorldCursorRenderer _worldCursorRenderer;
        private NearbyInteractionCues _nearbyCues;
        private CombatIntentRenderer _combatIntentRenderer;
        private InputHandler _affordanceInput;
        private WorldAffordance? _worldAffordance;
        private WorldGuide _worldGuide;

        private GameplaySidebarRenderer _sidebarRenderer;
        private GameplayHotbarRenderer _hotbarRenderer;

        /// <summary>
        /// Phase 10 companion — when true, the sidebar's LOG section is
        /// replaced by a THOUGHTS section listing every Creature's current
        /// <see cref="BrainPart.LastThought"/>. Toggled by InputHandler on
        /// 't' keypress. Non-blocking: the player keeps full game input
        /// while visible (no InputState change, no early-return). Reuses the
        /// sidebar's existing tilemap + layout instead of drawing a separate
        /// overlay on the play area — the logger container doubles as the
        /// thought container so both surfaces share the same space.
        /// </summary>
        public bool ShowThoughtLog { get; set; }

        /// <summary>
        /// When true, the next frame triggers a full <see cref="RenderZone"/>
        /// (clears tilemaps + recomputes FOV/lightmap + iterates all 80×25
        /// cells). Used for FOV-changing events (player moved, zone loaded,
        /// pause→unpaused) where per-cell tracking can't catch downstream
        /// visibility changes.
        /// </summary>
        private bool _fullDirty = true;
        private int _renderedWallLayoutVersion;
        private bool _nativeGeometryFullDirty = true;
        private bool _groundResetRequired = true;

        /// <summary>
        /// Per-cell dirty set for incremental rendering. Encoded as
        /// <c>y * Zone.Width + x</c> for cheap HashSet membership without
        /// allocating per-cell tuples or Vec2Int boxing. Pre-allocated once
        /// and reused — <see cref="HashSet{T}.Clear"/> after each flush is
        /// O(N) on the bucket count (which stays small in steady state).
        ///
        /// <para>Drained at <see cref="LateUpdate"/> in two paths:
        /// (a) if <see cref="_fullDirty"/> wins, the set is just cleared
        /// without iterating; (b) otherwise the cells are individually
        /// rendered via <see cref="RenderDirtyCells"/>.</para>
        /// </summary>
        private readonly HashSet<int> _dirtyCells = new HashSet<int>();
        private int _lastFlashStamp;
        private float _flashUntil;
        private const float FlashDuration = 0.3f;
        private bool _wasPaused;
        private float _ambientTimer;
        private float _dustMoteSpawnTimer;
        private const float DustMoteSpawnInterval = 3.5f;
        private Camera _mainCamera;
        private Camera _sidebarCamera;
        private Camera _hotbarCamera;
        private Camera _popupOverlayCamera;
        private LightMap _lightMap;
        private readonly List<Vector2Int> _waterTilePositions = new List<Vector2Int>();

        /// <summary>
        /// Wx opt review §2 — last-painted stationary-shimmer color band
        /// per cached water cell (indexed with _waterTilePositions;
        /// WaterShimmer.Unpainted = owes a repaint). Reset by
        /// RefreshWaterCache, so every full-zone redraw forces one honest
        /// repaint. W3's bogs put 250-450 stationary water cells in a
        /// zone; without the skip they cost ~500-900 native tilemap calls
        /// per frame, ~97% rewriting an unchanged color.
        /// </summary>
        private byte[] _stationaryShimmerLast;

        /// <summary>
        /// Positions of Bank entities in a RiverChunk zone. Cached so
        /// UpdateAmbientAnimations' bank loop doesn't re-scan the whole
        /// zone. Empty for non-RiverChunk zones.
        /// </summary>
        private readonly List<Vector2Int> _bankTilePositions = new List<Vector2Int>();

        /// <summary>
        /// A cell immediately west or east of a river channel column, cached
        /// for per-frame reflection tinting in UpdateAmbientAnimations.
        /// </summary>
        private struct ReflectionAdjacentTile
        {
            public int X, Y, SourceX, SourceY;
            public Entity Source;
            public bool Painted;
            /// <summary>True = use WaterBankColors (east flank of a bank cell), false = WaterCoreColors (west flank of a core cell).</summary>
            public bool UseBankPalette;
        }
        private readonly List<ReflectionAdjacentTile> _waterAdjacentPositions = new List<ReflectionAdjacentTile>();

        /// <summary>
        /// A leaf / twig that drifts south with the current at a cell-sub-
        /// precision position. Rendered by overriding the water glyph at
        /// the matching cell — no entity, no physics, just a visual loop.
        /// Port of river.ascii's debris pool.
        /// </summary>
        private struct DebrisDrifter
        {
            /// <summary>Cross-flow offset from centerline in half-widths (-0.6..0.6).</summary>
            public float XRel;
            /// <summary>Zone-heights per second — HTML range 0.12..0.30.</summary>
            public float Speed;
            /// <summary>Starting offset in [0, 1) so drifters don't bunch at zone load.</summary>
            public float Phase;
            /// <summary>'o' (60%) or '.' (40%) per HTML preset.</summary>
            public char Glyph;
        }

        /// <summary>Pool of debris drifters, re-randomized on each zone load.</summary>
        private DebrisDrifter[] _debris = System.Array.Empty<DebrisDrifter>();

        /// <summary>
        /// Per-row cached meander center column. Populated in
        /// RefreshWaterCache so DebrisGlyphAt doesn't recompute the sine
        /// for every cell every frame.
        /// </summary>
        private int[] _centerXPerRow = System.Array.Empty<int>();

        private readonly HashSet<string> _loggedRenderIssues = new HashSet<string>();
        private WorldCursorState _worldCursorState;
        private Entity _cursorPlayer;
        private LookSnapshot _currentLookSnapshot;
        private int _selectedHotbarSlot = -1;
        private ActivatedAbility _pendingHotbarAbility;
        private Vector3 _lastCameraPosition;
        private float _lastCameraSize = -1f;
        private float _lastCameraAspect = -1f;

        public bool HasBlockingFx => _worldFxCoordinator?.HasBlockingFx ?? (_asciiFxRenderer?.HasBlockingFx ?? false);

        /// <summary>
        /// Exposed background tilemap (sortingOrder -1). UI overlays like DialogueUI
        /// can draw opaque bg fills here — they'll show through cleared cells on the
        /// main tilemap and sit behind foreground glyphs.
        /// </summary>
        public Tilemap BgTilemap => _bgTilemap;
        private Tilemap _popupBgTilemap;
        private Tilemap _popupFgTilemap;
        public Tilemap SidebarBgTilemap => _sidebarBgTilemap;
        public Tilemap SidebarTilemap => _sidebarTilemap;
        public Camera SidebarCamera => _sidebarCamera;
        public Tilemap HotbarBgTilemap => _hotbarBgTilemap;
        public Tilemap HotbarTilemap => _hotbarTilemap;
        public Camera HotbarCamera => _hotbarCamera;
        public Tilemap CenteredPopupBgTilemap => _popupOverlayBgTilemap;
        public Tilemap CenteredPopupFgTilemap => _popupOverlayTilemap;
        public Camera PopupOverlayCamera => _popupOverlayCamera;
        /// <summary>Popup background tilemap (sortingOrder 6). For DialogueUI/TradeUI bg fills.</summary>
        public Tilemap PopupBgTilemap => _popupBgTilemap;
        /// <summary>Popup foreground tilemap (sortingOrder 7). For DialogueUI/TradeUI glyphs.</summary>
        public Tilemap PopupFgTilemap => _popupFgTilemap;
        public int SidebarLogScrollOffsetRows => _sidebarRenderer?.LogScrollOffsetRows ?? 0;

        private void Awake()
        {
            if (Application.isPlaying && GetComponent<Village3DControls>() == null)
                gameObject.AddComponent<Village3DControls>();
            _lastFlashStamp = MessageLog.FlashStamp;
            _mainCamera = Camera.main;
            _tilemap = GetComponent<Tilemap>();
            GameplayRenderLayers.SetLayerRecursive(gameObject, GameplayRenderLayers.WorldLayer);

            Grid grid = GetComponentInParent<Grid>();
            Transform gridParent = grid != null ? grid.transform : (transform.parent != null ? transform.parent : transform);

            // Background tilemap: solid color blocks behind foreground glyphs.
            // Same grid, same cell size — just a lower sorting order.
            var bgTilemapObj = new GameObject("BgTilemap");
            bgTilemapObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(bgTilemapObj, GameplayRenderLayers.WorldLayer);
            _bgTilemap = bgTilemapObj.AddComponent<Tilemap>();
            var bgRenderer = bgTilemapObj.AddComponent<TilemapRenderer>();
            bgRenderer.sortingOrder = -1; // below world tilemap

            // FineWaterTilemap: horizontal sub-cell overlay for river water.
            // Dedicated Grid with cellSize (1/N, 1) so each zone cell maps to
            // N fine tiles that tile exactly over it. Shares the default
            // (lit) material with the main tilemap so URP 2D lights apply
            // consistently. Painted only for FlowsEast water — the water
            // loop clears fg on the main tilemap for those cells so the
            // coarse glyph doesn't bleed through fine glyphs' transparency.
            var fineWaterGridObj = new GameObject("FineWaterGrid");
            _fineWaterGridTransform = fineWaterGridObj.transform;
            GameplayRenderLayers.SetLayerRecursive(fineWaterGridObj, GameplayRenderLayers.WorldLayer);
            var fineWaterGrid = fineWaterGridObj.AddComponent<Grid>();
            fineWaterGrid.cellSize = new Vector3(FineWaterCellSize, FineWaterCellSize, 0f);

            var fineWaterTmObj = new GameObject("FineWaterTilemap");
            fineWaterTmObj.transform.SetParent(fineWaterGridObj.transform, false);
            GameplayRenderLayers.SetLayerRecursive(fineWaterTmObj, GameplayRenderLayers.WorldLayer);
            _fineWaterTilemap = fineWaterTmObj.AddComponent<Tilemap>();
            var fineWaterRenderer = fineWaterTmObj.AddComponent<TilemapRenderer>();
            fineWaterRenderer.sortingOrder = 1; // above main (0), below animated environment (2)
            // No sharedMaterial → inherits Sprite-Lit-Default like the main tilemap.

            var fxTilemapObj = new GameObject("FxTilemap");
            fxTilemapObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(fxTilemapObj, GameplayRenderLayers.WorldLayer);
            _fxTilemap = fxTilemapObj.AddComponent<Tilemap>();
            var fxRenderer = fxTilemapObj.AddComponent<TilemapRenderer>();
            fxRenderer.sortingOrder = 2; // bumped from 1 to make room for fine water at 1
            _asciiFxRenderer = new AsciiFxRenderer(_fxTilemap);
            _worldFxCoordinator = new WorldFxCoordinator(_asciiFxRenderer, gridParent, worldTilemap: _tilemap);
            _worldFxCoordinator.CameraAccent = (strength, duration) =>
            {
                // Unity keeps a managed wrapper after native camera destruction.
                // Teardown must still cancel playback and clear both effect queues.
                if (_mainCamera == null) return;
                var follow = _mainCamera.GetComponent<CameraFollow>();
                if (follow != null) follow.Shake(strength, duration);
            };
            if (GetComponent<SpellFxSettingsPanel>() == null) gameObject.AddComponent<SpellFxSettingsPanel>();

            // PALIMPSEST P2b — tile-state marks (puddles, oil, embers,
            // charge) get their OWN tilemap.
            //
            // The two obvious approaches were both verified to fail:
            //   - RenderPart.BackgroundColor paints _bgTilemap at
            //     sortingOrder -1, which EnvironmentSpriteRenderer.ClaimCell
            //     covers with an opaque ground sprite at order 3.
            //   - A glyph override on _tilemap is erased, because
            //     ResolveCell resolves ground from the BLUEPRINT NAME
            //     before it ever reads a glyph.
            // A dedicated tilemap is immune: the sprite pass only ever
            // writes _mainTilemap, _bgTilemap and _overlayTilemap.
            //
            // Stable order: -1 bg, 0 main, 1 fine water, 2 animated env,
            // 3 environment sprites, 4 tile state, 5/6 actor shadow/body,
            // 7 cursor, 8 FX, 20/21 fullscreen popups.
            var tileStateObj = new GameObject("TileStateTilemap");
            tileStateObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(tileStateObj, GameplayRenderLayers.WorldLayer);
            _tileStateTilemap = tileStateObj.AddComponent<Tilemap>();
            var tileStateRenderer = tileStateObj.AddComponent<TilemapRenderer>();
            tileStateRenderer.sortingOrder = 4;

            // GLYPHS-ONLY GATE: Pass 5-11 visual layers are gated
            // behind GraphicsPolish.IsEnabled. When the master flag is
            // false (the shipping default), none of these renderers
            // are instantiated — the game renders pure CP437. Flip the
            // constant in GraphicsPolish.cs to bring them all back.
            if (CavesOfOoo.Presentation.Effects.GraphicsPolish.IsEnabled)
            {
                // Pass 5 §5A.3: animated-environment overlay layers
                // (water UV scroll, grass vertex sway, fire flicker).
                // Sits between fineWater (1) and environment sprites (3);
                // Init moves FX to the stable top-of-world slot at 8.
                // See Docs/GRAPHICS-PASS5.md.
                var animEnvObj = new GameObject("AnimatedEnvironmentRenderer");
                animEnvObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(animEnvObj, GameplayRenderLayers.WorldLayer);
                _animatedEnvRenderer = animEnvObj.AddComponent<AnimatedEnvironmentRenderer>();
                _animatedEnvRenderer.Init(gridParent, _tilemap, fxRenderer);

                // Pass 7 §7B.1: hybrid sprite environment. Replaces
                // wall/floor/water/door CP437 glyphs with 16×16 pixel-art
                // sprites on a new overlay tilemap. Toggleable via the
                // SpriteEnvToggleController (backslash hotkey, default ON).
                // See Docs/GRAPHICS-PASS7.md.
                var envSpriteObj = new GameObject("EnvironmentSpriteRenderer");
                envSpriteObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(envSpriteObj, GameplayRenderLayers.WorldLayer);
                _envSpriteRenderer = envSpriteObj.AddComponent<EnvironmentSpriteRenderer>();
                // Pass 15: the bg tilemap lets the sprite pass replace
                // ASCII cells' dark contrast boxes with the ground
                // sprite — letters stand ON terrain, not on black tiles.
                _envSpriteRenderer.Init(gridParent, _tilemap, _bgTilemap);

                var fellingObject = new GameObject("FellingScenePresenter");
                fellingObject.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(fellingObject, GameplayRenderLayers.WorldLayer);
                _fellingScenePresenter = fellingObject.AddComponent<FellingScenePresenter>();
                var dressingObject = new GameObject("FellingDressingPresenter");
                dressingObject.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(dressingObject, GameplayRenderLayers.WorldLayer);
                _fellingDressingPresenter = dressingObject.AddComponent<FellingDressingPresenter>();
                var morrowfastObject = new GameObject("MorrowfastScenePresenter");
                morrowfastObject.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(morrowfastObject, GameplayRenderLayers.WorldLayer);
                _morrowfastScenePresenter = morrowfastObject.AddComponent<MorrowfastScenePresenter>();
                _envSpriteRenderer.SetAuthoredScenePredicates(ClaimsAuthoredSceneCell, IsAuthoredSceneEntity);

                // Data-driven, pooled 16x24 actor sprites. Simulation stays
                // turn-discrete; this layer only presents movement and combat.
                var entityVisualObj = new GameObject("AnimatedEntityRenderer");
                entityVisualObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(entityVisualObj, GameplayRenderLayers.WorldLayer);
                _entityVisualRenderer = entityVisualObj.AddComponent<AnimatedEntityRenderer>();
                _entityVisualRenderer.Init(ResolveEntityVisualTint, _tilemap);
                _worldFxCoordinator.SpellScheduled = _entityVisualRenderer.ScheduleSpellFalls;
                _entityVisualRenderer.TileActorMoved = _envSpriteRenderer.MoveTileActor;
                if (_flatCamera) _flatCamera.Actors = _entityVisualRenderer;
                _asciiFxRenderer.MovingBodyOverlapsCell = _entityVisualRenderer.HasDisclosedMovingBodyAt;
                _asciiFxRenderer.StairReadoutOffset = _entityVisualRenderer.StairReadoutOffset;
                _asciiFxRenderer.WaterReadoutOffset = _entityVisualRenderer.WaterReadoutOffset;
                _asciiFxRenderer.AlertStride = _envSpriteRenderer.AlertStride;
                _asciiFxRenderer.WaitingForContact = (actor,cell) =>
                    _entityVisualRenderer.WaitingForVisibleContact(actor,cell) ||
                    _envSpriteRenderer && _envSpriteRenderer.WaitingForDesertImpact(actor,cell);
                _asciiFxRenderer.WaitingForWaterStep = (actor,cell) => _envSpriteRenderer &&
                    _envSpriteRenderer.WaitingForWaterStep(actor,cell,_entityVisualRenderer);
                _asciiFxRenderer.DrawsDeathParticles = _entityVisualRenderer.DrawsDeathParticles;
                _asciiFxRenderer.WaitingForMiss = (x,y) => _entityVisualRenderer.WaitingForMeleeMiss(x,y) ||
                    _envSpriteRenderer && _envSpriteRenderer.WaitingForDesertMiss(x,y);
                _asciiFxRenderer.PairedMiss = id => _envSpriteRenderer
                    ? _envSpriteRenderer.PairedMiss(id) : AsciiFxRenderer.BiteMiss.Unpaired;
                _asciiFxRenderer.WaitingForStrike = id => _entityVisualRenderer.WaitingForSkillStrike(id) ||
                    _envSpriteRenderer && _envSpriteRenderer.WaitingForSecondBite(id);
                _asciiFxRenderer.SkillReadoutBelow = _entityVisualRenderer.SkillReadoutBelow;
                _entityVisualRenderer.SetSourceEntityPredicate(IsSourceSceneBody);
                _envSpriteRenderer.SetEntityVisualPredicate(_entityVisualRenderer.CanRender);
                _envSpriteRenderer.SetFlatActorObserver(_entityVisualRenderer.ObserveFlatCell);
                _envSpriteRenderer.WaitingForPushRemains = _entityVisualRenderer.WaitingForRemains;
                _entityVisualRenderer.WorkTerrain = _envSpriteRenderer;
                // Quest cues over whoever has something to ask, in the flat world only.
                var questCueObj = new GameObject("FlatQuestCueLayer");
                questCueObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(questCueObj, GameplayRenderLayers.WorldLayer);
                _questCueLayer = questCueObj.AddComponent<FlatQuestCueLayer>();
                _questCueLayer.Init(_tilemap, () => CurrentZone, () => !Paused && FlatPixelModeActive
                    && (_envSpriteRenderer == null || _envSpriteRenderer.RenderingEnabled),
                    _entityVisualRenderer, _asciiFxRenderer);
                // P5: the Sky-Sari's shadow on the ground, under actor bodies.
                var threatCueObj = new GameObject("FlatThreatCueLayer");
                threatCueObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(threatCueObj, GameplayRenderLayers.WorldLayer);
                _threatCueLayer = threatCueObj.AddComponent<FlatThreatCueLayer>();
                _threatCueLayer.Init(_tilemap, () => CurrentZone, () => !Paused && FlatPixelModeActive
                    && (_envSpriteRenderer == null || _envSpriteRenderer.RenderingEnabled));
                var village3DObject = new GameObject("Village3DPresenter");
                village3DObject.transform.SetParent(gridParent, false);
                _village3DPresenter = village3DObject.AddComponent<Village3DPresenter>();
                var ringObject = new GameObject("SpawnRing3DPresenter");
                ringObject.transform.SetParent(gridParent, false);
                _spawnRing3DPresenter = ringObject.AddComponent<SpawnRing3DPresenter>();

                // Pass 8 §8E.1: Light2D point lights on campfire `*` and
                // shrine `_` cells; biome-based ambient dim for dungeons;
                // per-light flicker. See Docs/GRAPHICS-PASS8.md.
                var lightHookObj = new GameObject("LightSourceSpriteHook");
                lightHookObj.transform.SetParent(gridParent, false);
                GameplayRenderLayers.SetLayerRecursive(lightHookObj, GameplayRenderLayers.WorldLayer);
                _lightSourceHook = lightHookObj.AddComponent<CavesOfOoo.Presentation.Effects.LightSourceSpriteHook>();
                // Find existing Global Light 2D in scene (Init for it is null-safe).
                UnityEngine.Rendering.Universal.Light2D globalLight = null;
                foreach (var l in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
                    {
                        globalLight = l;
                        break;
                    }
                }
                // Pass overlay tilemap reference; need to fetch from env sprite renderer.
                var overlayField = typeof(EnvironmentSpriteRenderer).GetField(
                    "_overlayTilemap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var overlayTm = overlayField?.GetValue(_envSpriteRenderer) as Tilemap;
                _lightSourceHook.Init(gridParent, overlayTm, globalLight);
            }

            var emberObj = new GameObject("CampfireEmbers");
            emberObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(emberObj, GameplayRenderLayers.WorldLayer);
            _campfireEmberRenderer = emberObj.AddComponent<CampfireEmberRenderer>();

            // Round 5 — ambient world motion beyond fires: drips,
            // spores, leaves, bees (one renderer, kind per anchor).
            var motesObj = new GameObject("AmbientMotes");
            motesObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(motesObj, GameplayRenderLayers.WorldLayer);
            _ambientMotesRenderer = motesObj.AddComponent<AmbientMotesRenderer>();

            // Dedicated narrow-text grid for the persistent sidebar.
            var sidebarGridObj = new GameObject("SidebarGrid");
            _sidebarGridTransform = sidebarGridObj.transform;
            GameplayRenderLayers.SetLayerRecursive(sidebarGridObj, GameplayRenderLayers.SidebarLayer);
            var sidebarGrid = sidebarGridObj.AddComponent<Grid>();
            sidebarGrid.cellSize = new Vector3(0.5f, 1f, 0f);

            var sidebarBgObj = new GameObject("SidebarBgTilemap");
            sidebarBgObj.transform.SetParent(sidebarGridObj.transform);
            GameplayRenderLayers.SetLayerRecursive(sidebarBgObj, GameplayRenderLayers.SidebarLayer);
            _sidebarBgTilemap = sidebarBgObj.AddComponent<Tilemap>();
            var sidebarBgRenderer = sidebarBgObj.AddComponent<TilemapRenderer>();
            ConfigureSidebarTilemapRenderer(sidebarBgRenderer, 2);

            var sidebarTmObj = new GameObject("SidebarTilemap");
            sidebarTmObj.transform.SetParent(sidebarGridObj.transform);
            GameplayRenderLayers.SetLayerRecursive(sidebarTmObj, GameplayRenderLayers.SidebarLayer);
            _sidebarTilemap = sidebarTmObj.AddComponent<Tilemap>();
            var sidebarRenderer = sidebarTmObj.AddComponent<TilemapRenderer>();
            ConfigureSidebarTilemapRenderer(sidebarRenderer, 3);

            var hotbarGridObj = new GameObject("HotbarGrid");
            _hotbarGridTransform = hotbarGridObj.transform;
            GameplayRenderLayers.SetLayerRecursive(hotbarGridObj, GameplayRenderLayers.HotbarLayer);
            _hotbarGrid = hotbarGridObj.AddComponent<Grid>();
            _hotbarGrid.cellSize = new Vector3(0.5f, 1f, 0f);

            var hotbarBgObj = new GameObject("HotbarBgTilemap");
            hotbarBgObj.transform.SetParent(hotbarGridObj.transform, false);
            GameplayRenderLayers.SetLayerRecursive(hotbarBgObj, GameplayRenderLayers.HotbarLayer);
            _hotbarBgTilemap = hotbarBgObj.AddComponent<Tilemap>();
            var hotbarBgRenderer = hotbarBgObj.AddComponent<TilemapRenderer>();
            ConfigureHotbarTilemapRenderer(hotbarBgRenderer, 0);

            var hotbarTmObj = new GameObject("HotbarTilemap");
            hotbarTmObj.transform.SetParent(hotbarGridObj.transform, false);
            GameplayRenderLayers.SetLayerRecursive(hotbarTmObj, GameplayRenderLayers.HotbarLayer);
            _hotbarTilemap = hotbarTmObj.AddComponent<Tilemap>();
            var hotbarRenderer = hotbarTmObj.AddComponent<TilemapRenderer>();
            ConfigureHotbarTilemapRenderer(hotbarRenderer, 1);

            _worldCursorRenderer = new WorldCursorRenderer(gridParent, _tilemap, GameplayRenderLayers.WorldLayer);
            _nearbyCues = new NearbyInteractionCues(gridParent, _tilemap, GameplayRenderLayers.WorldLayer,
                _envSpriteRenderer, _entityVisualRenderer);
            _combatIntentRenderer = new CombatIntentRenderer(gridParent, _tilemap, GameplayRenderLayers.WorldLayer);
            _sidebarRenderer = new GameplaySidebarRenderer(_sidebarTilemap, _sidebarBgTilemap, _sidebarGridTransform, MessageReferenceZoom);
            _hotbarRenderer = new GameplayHotbarRenderer(_hotbarTilemap, _hotbarBgTilemap, Application.isPlaying ? transform : null);

            var popupOverlayGridObj = new GameObject("PopupOverlayGrid");
            _popupOverlayGridTransform = popupOverlayGridObj.transform;
            GameplayRenderLayers.SetLayerRecursive(popupOverlayGridObj, GameplayRenderLayers.PopupOverlayLayer);
            _popupOverlayGrid = popupOverlayGridObj.AddComponent<Grid>();
            _popupOverlayGrid.cellSize = new Vector3(1f, 1f, 0f);

            var popupOverlayBgObj = new GameObject("CenteredPopupBgTilemap");
            popupOverlayBgObj.transform.SetParent(popupOverlayGridObj.transform, false);
            GameplayRenderLayers.SetLayerRecursive(popupOverlayBgObj, GameplayRenderLayers.PopupOverlayLayer);
            _popupOverlayBgTilemap = popupOverlayBgObj.AddComponent<Tilemap>();
            var popupOverlayBgRenderer = popupOverlayBgObj.AddComponent<TilemapRenderer>();
            ConfigurePopupOverlayTilemapRenderer(popupOverlayBgRenderer, 0);

            var popupOverlayFgObj = new GameObject("CenteredPopupFgTilemap");
            popupOverlayFgObj.transform.SetParent(popupOverlayGridObj.transform, false);
            GameplayRenderLayers.SetLayerRecursive(popupOverlayFgObj, GameplayRenderLayers.PopupOverlayLayer);
            _popupOverlayTilemap = popupOverlayFgObj.AddComponent<Tilemap>();
            var popupOverlayFgRenderer = popupOverlayFgObj.AddComponent<TilemapRenderer>();
            ConfigurePopupOverlayTilemapRenderer(popupOverlayFgRenderer, 1);

            // Dedicated tilemaps for dialogue/popup UI — must sort ABOVE the
            // persistent sidebar (order 3) so popups aren't hidden behind the UI.
            var popupBgObj = new GameObject("PopupBgTilemap");
            popupBgObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(popupBgObj, GameplayRenderLayers.WorldLayer);
            _popupBgTilemap = popupBgObj.AddComponent<Tilemap>();
            var popupBgRenderer = popupBgObj.AddComponent<TilemapRenderer>();
            popupBgRenderer.sortingOrder = 20;

            var popupFgObj = new GameObject("PopupFgTilemap");
            popupFgObj.transform.SetParent(gridParent, false);
            GameplayRenderLayers.SetLayerRecursive(popupFgObj, GameplayRenderLayers.WorldLayer);
            _popupFgTilemap = popupFgObj.AddComponent<Tilemap>();
            var popupFgRenderer = popupFgObj.AddComponent<TilemapRenderer>();
            popupFgRenderer.sortingOrder = 21;

            // Wire up gameplay-side dirty hooks. Gameplay code (MovementSystem,
            // CombatSystem) calls into ZoneRenderHooks without directly
            // referencing this renderer, mirroring the existing
            // SettlementRuntime.ZoneDirtyCallback pattern.
            ZoneRenderHooks.CellDirtyCallback = MarkCellDirty;
            ZoneRenderHooks.FullDirtyCallback = MarkDirty;
        }

        private void OnEnable() => SyncFlatPixelMode();

        private void OnDisable()
        {
            _rain?.Hide();
            _atmosphere?.Hide();
            _hotbarRenderer?.HideLedgerView();
            _envSpriteRenderer?.ClearFlatPaintReceipts();
            _flatProjection?.Dispose();
            _flatProjection = null;
            ClearWorldAffordance();
            _worldFxCoordinator?.CancelAll();
            _fellingScenePresenter?.SetPresentationVisible(false);
            _fellingDressingPresenter?.SetPresentationVisible(false);
            _morrowfastScenePresenter?.SetPresentationVisible(false);
            _village3DPresenter?.SetPresentationVisible(false);
            _spawnRing3DPresenter?.SetPresentationVisible(false);
        }

        public void CancelWorldFx() { _worldFxCoordinator?.CancelAll(); }

        private void OnDestroy()
        {
            _sillFishing?.Dispose(); _sillFishing = null;
            ReleaseLoadingStencil();
            _hotbarRenderer?.DisposeLedgerView();
            _rain?.Dispose(); _rain = null;
            _atmosphere?.Dispose(); _atmosphere = null;
            _nearbyCues?.Dispose(); _nearbyCues = null;
            _affordanceInput = null;
            _combatIntentRenderer?.Dispose(); _combatIntentRenderer = null;
            _fellingScenePresenter?.Unbind();
            _fellingDressingPresenter?.Unbind();
            _morrowfastScenePresenter?.Unbind();
            _village3DPresenter?.Bind(null, _mainCamera);
            _spawnRing3DPresenter?.Bind(null, _mainCamera);
            _flatProjection?.Dispose();
            _flatProjection = null;
            ReleaseFilms();
            if (_hotGround) _hotGround.Release();
            if (_liveCoals) _liveCoals.Release();
            _eastSteamArt?.Dispose(); _eastSteamArt = null;
            _frostVentMarks?.Dispose(); _frostVentMarks = null;
            _worldFxCoordinator?.Dispose();
            if (_asciiFxRenderer!=null) _asciiFxRenderer.CompactReadouts=false;
            DestroyOwnedMaterial(ref _sidebarUiMaterial);
            DestroyOwnedMaterial(ref _hotbarUiMaterial);
            DestroyOwnedMaterial(ref _popupOverlayUiMaterial);

            // Clear hook delegates pointing at this destroyed instance so a
            // late callback (e.g. from a teardown order quirk) doesn't fire
            // on a disposed component.
            if (ZoneRenderHooks.CellDirtyCallback == (Action<int, int, string>)MarkCellDirty)
                ZoneRenderHooks.CellDirtyCallback = null;
            if (ZoneRenderHooks.FullDirtyCallback == (Action<string>)MarkDirty)
                ZoneRenderHooks.FullDirtyCallback = null;
        }

        /// <summary>
        /// Set the zone to render. Triggers a full redraw.
        /// </summary>
        public void SetZone(Zone zone)
        {
            // PALIMPSEST P2b — point this zone's tile-state writes at the
            // renderer. Bound on becoming the shown zone rather than in
            // the Zone constructor, so a cached-but-inactive zone never
            // dirties cells in the one actually on screen.
            ZoneTileStateSystem.BindRenderHook(zone);
            ClearWorldAffordance();
            _rain?.Hide();
            _atmosphere?.Hide();
            CurrentZone = zone;
            _fieldOpportunityPaintTick = int.MinValue;
            _broodMarks.Clear();
            _settlingTrayPaintTick = int.MinValue;
            _fieldOpportunityPaintSeason = -1;
            _catchClothPaintWindow = -1;
            _creelMarks.Clear();
            _nextCreelMarks.Clear();
            _walkOrigin = null;
            _walkLayout = null;
            if (_walkPaint != null) Array.Clear(_walkPaint, 0, _walkPaint.Length);
            _fishMarks.Clear();
            _nextFishMarks.Clear();
            _fishPaintTick = int.MinValue;
            _envSpriteRenderer?.ClearFlatPaintReceipts();
            SyncFlatPixelMode();
            _fellingScenePresenter?.Bind(FlatPixelModeActive ? null : zone);
            _fellingDressingPresenter?.Bind(FlatPixelModeActive ? null : zone);
            SyncVillagePresentation(!Paused);
            _entityVisualRenderer?.SetZone(zone);
            if (_worldFxCoordinator != null) _worldFxCoordinator.SetZone(zone);
            else _asciiFxRenderer?.SetZone(zone);
            _worldCursorRenderer?.SetZone(zone);
            _sidebarRenderer?.ResetLogScroll();
            _sidebarRenderer?.Clear();
            _sidebarRenderer?.Invalidate();
            _hotbarRenderer?.Clear();
            _currentLookSnapshot = null;
            _worldCursorState = null;
            _cursorPlayer = null;
            _fullDirty = true;
            _nativeGeometryFullDirty = true;
            _groundResetRequired = true;
            _dirtyCells.Clear();
            _footsteps.Clear();
            RefreshWaterCache();

            // Clear the fine-water tilemap so stale sub-tiles from the
            // previous zone don't leak into the new one. Cheap — the new
            // zone's water loop repaints every frame anyway.
            _fineWaterTilemap?.ClearAllTiles();

            // Register campfire positions for free-floating ember rendering
            if (_campfireEmberRenderer != null)
            {
                _campfireEmberRenderer.SetZone(zone);
                if (zone != null)
                {
                    foreach (var entity in zone.GetAllEntities())
                    {
                        var campfire = entity.GetPart<CampfirePart>();
                        if (campfire != null && !campfire.FiniteCooking)
                        {
                            var cell = zone.GetEntityCell(entity);
                            if (cell != null)
                                _campfireEmberRenderer.RegisterCampfire(entity, cell.X, cell.Y);
                        }
                    }
                }
            }

            // Round 5 — ambient mote anchors by blueprint (STATIC
            // fixtures only; movers would leave stale anchors). Trees
            // are sampled sparsely — a jungle has hundreds.
            if (_ambientMotesRenderer != null)
            {
                _ambientMotesRenderer.SetZone(zone);
                if (zone != null)
                {
                    int treeSkip = 0;
                    foreach (var entity in zone.GetAllEntities())
                    {
                        var cell = zone.GetEntityCell(entity);
                        if (cell == null) continue;
                        switch (entity.BlueprintName)
                        {
                            case "IceStalactite":
                            case "Stalagmite":
                                _ambientMotesRenderer.RegisterAnchor(
                                    AmbientMotesRenderer.MoteKind.Drip, cell.X, cell.Y);
                                break;
                            // W6 cold-eye 🟡 — canon pairs the tepui's
                            // spray zones with "the water animation +
                            // Drip motes" (FELLING-WORLD-DESIGN §3.6).
                            // The water animation came free with the
                            // ground material; the motes did not, so a
                            // cascade gorge fell silent. Capped like
                            // the trees: a gorge places ~10 pools and
                            // the mote budget is shared zone-wide.
                            case "SprayPool":
                                if (_ambientMotesRenderer.AnchorCount < 24)
                                    _ambientMotesRenderer.RegisterAnchor(
                                        AmbientMotesRenderer.MoteKind.Drip, cell.X, cell.Y);
                                break;
                            case "MushroomRing":
                                _ambientMotesRenderer.RegisterAnchor(
                                    AmbientMotesRenderer.MoteKind.Spore, cell.X, cell.Y);
                                break;
                            case "Beehive":
                                _ambientMotesRenderer.RegisterAnchor(
                                    AmbientMotesRenderer.MoteKind.Bee, cell.X, cell.Y);
                                break;
                            case "Tree":
                                if ((treeSkip++ % 6) == 0 && _ambientMotesRenderer.AnchorCount < 24)
                                    _ambientMotesRenderer.RegisterAnchor(
                                        AmbientMotesRenderer.MoteKind.Leaf, cell.X, cell.Y);
                                break;
                        }
                    }
                    RefreshGearGlints(zone);
                }
            }
        }

        /// <summary>
        /// LOOT OVERHAUL SM4 — "gear glint" (user call). Collect cells
        /// holding takeable items so the mote renderer can twinkle over
        /// dropped loot. Refreshed on every full redraw (which a player
        /// move always triggers), so gear dropped this turn glints on
        /// the next frame. Capped inside SetGlintCells.
        /// </summary>
        private void RefreshGearGlints(Zone zone)
        {
            if (_ambientMotesRenderer == null || zone == null) return;
            _glintScratch.Clear();
            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null || !cell.IsVisible) continue;
                    for (int i = 0; i < cell.Objects.Count; i++)
                    {
                        var phys = cell.Objects[i].GetPart<PhysicsPart>();
                        if (phys != null && phys.Takeable)
                        {
                            _glintScratch.Add(new Vector2Int(x, y));
                            break;   // one glint per cell
                        }
                    }
                }
            }
            _ambientMotesRenderer.SetGlintCells(_glintScratch);
        }

        // Scratch reused per refresh (PERF-FOUNDATION §Pattern 1).
        private readonly System.Collections.Generic.List<Vector2Int> _glintScratch =
            new System.Collections.Generic.List<Vector2Int>(32);

        /// <summary>
        /// Mark the display as needing a refresh.
        /// Call this after entities move, are added/removed, etc.
        /// </summary>
        public void MarkDirty()
        {
            MarkDirty("Unknown");
        }

        public void MarkDirty(string source)
        {
            using (PerformanceMarkers.Zone.MarkDirty.Auto())
            {
                PerformanceDiagnostics.RecordMarkDirty(source);
                // Scheduled visitors also open doors in other zones. The hook
                // is global, but a local door always advances our zone's version.
                bool trackedDoor = TrackedDoorChange(source);
                if (!trackedDoor || CurrentZone.DoorOcclusionVersion != _paintedDoorVersion ||
                    _walkLayout != CurrentZone.UpperLayout || !CanTrackFlatSteps() ||
                    CurrentZone.GetEntityCell(PlayerEntity) != _walkOrigin)
                    _fullDirty = true;
                // Tracked moves publish both endpoints. Ordinary doors have a
                // separate occlusion version and a bounded list of apertures.
                // Never downgrade a pending structural or bulk invalidation.
                // On the open flats a change in sun angle is a color
                // update. A failed or untracked step still gets a full pass.
                bool flatSky = _walkOrigin != null && _walkOrigin.ParentZone == CurrentZone &&
                    (source == "Beating.Light" && OpenDesertStep() ||
                     source == "PeatWorks.Light" && _envSpriteRenderer && _envSpriteRenderer.CanShiftFenLight(CurrentZone));
                if (source != "Move.Player" && !trackedDoor && !flatSky)
                {
                    _nativeGeometryFullDirty = true;
                    // A paid world action can change visibility and geometry.
                    // Its full pass still checks every floor and final tint.
                    // Keep any stronger pending request for a clean canvas.
                    if (source != "World.DeclaredAction" && source != "Inventory.Pickup"
                        && source != "World.Harvest")
                        _groundResetRequired = true;
                }
                _sidebarRenderer?.InvalidateContent();
            }
        }

        /// <summary>
        /// Mark a single cell as needing re-render on the next
        /// <see cref="LateUpdate"/>. Retained even during a full visibility
        /// redraw so native owners can reconcile their actual geometry changes.
        /// Bounds-checks <c>(x, y)</c> against the current zone — out-of-bounds
        /// coords are silently dropped rather than encoded into a hash bucket
        /// that no cell would ever match.
        ///
        /// <para>Used by gameplay-side hooks
        /// (<see cref="ZoneRenderHooks.MarkCellDirty(int,int,string)"/>) to
        /// flag cells that changed during a turn without forcing a full
        /// 2000-cell redraw.</para>
        /// </summary>
        public void MarkCellDirty(int x, int y, string source)
        {
            using (PerformanceMarkers.Zone.MarkDirty.Auto())
            {
                PerformanceDiagnostics.RecordMarkDirty(source);
                _sidebarRenderer?.InvalidateContent();
                if (CurrentZone == null) return;
                if (x < 0 || y < 0 || x >= Zone.Width || y >= Zone.Height) return;
                // A targeted reader can still depend on a coating's exact
                // duration. Never cancel pending work or another dirty cause.
                // A pending tracked step will compare visibility, tint and
                // ownership separately. Its full fallback repaints every
                // cell anyway. Keep the original path for all other zones.
                if (source=="TileState" && FlatPixelModeActive && _envSpriteRenderer!=null
                    && (!_fullDirty || _walkOrigin?.ParentZone==CurrentZone && !_nativeGeometryFullDirty
                        && (_envSpriteRenderer.PaintingFen || BeatingCompositionPlan.IsWildernessZone(CurrentZone.ZoneID)))
                    && !(_worldCursorState is { Active:true } cursor && cursor.X==x && cursor.Y==y)
                    && _envSpriteRenderer.RetainsPool(CurrentZone,x,y)) return;
                int key = EncodeCellKey(x, y);
                // A move can share a square with a harvest, a light
                // change or a new coating. Keep all independent causes.
                bool step = (source is "Move.Old" or "Move.New") && _envSpriteRenderer?.PaintingFen == true;
                if (_dirtyCells.Add(key))
                {
                    if (step) _footsteps.Add(key);
                }
                else if (!step) _footsteps.Remove(key);
                _tintOnly.Remove(key);
            }
        }

        /// <summary>
        /// Convenience overload for callers that already have a Cell.
        /// Null-safe.
        /// </summary>
        public void MarkCellDirty(Cell cell, string source)
        {
            if (cell == null) return;
            MarkCellDirty(cell.X, cell.Y, source);
        }

        /// <summary>
        /// Encode (x, y) into a single int for HashSet keys. Width-bounded
        /// (Zone.Width = 80) so this safely fits in 32 bits.
        /// </summary>
        private static int EncodeCellKey(int x, int y) => y * Zone.Width + x;

        internal bool OwnsEnvironmentRenderer(EnvironmentSpriteRenderer renderer) => _envSpriteRenderer == renderer;

        private int _fieldOpportunityPaintTick = int.MinValue;
        private readonly Dictionary<Cell,ReedNurseryPart.Brood> _broodMarks = new Dictionary<Cell,ReedNurseryPart.Brood>(2);
        private int _settlingTrayPaintTick = int.MinValue;
        private int _fieldOpportunityPaintSeason = -1;
        private int _catchClothPaintWindow = -1;
        private int _fishPaintTick = int.MinValue;
        private Cell _loadingVergeCell;
        private bool _loadingVergeMarked;
        private int _loadingVergePaintTick = int.MinValue;
        private Dictionary<Cell, FishPond.Activity> _fishMarks = new Dictionary<Cell, FishPond.Activity>();
        private Dictionary<Cell, FishPond.Activity> _nextFishMarks = new Dictionary<Cell, FishPond.Activity>();

        private HashSet<Cell> _creelMarks = new HashSet<Cell>();
        private HashSet<Cell> _nextCreelMarks = new HashSet<Cell>();

        private void RefreshFishMarks(bool fullRedraw)
        {
            if (_tileStateTilemap == null || CurrentZone == null) return;
            int tick = WorldClock.CurrentTick;
            if (!fullRedraw && tick == _fishPaintTick && _dirtyCells.Count == 0) return;
            _fishPaintTick = tick;
            var observer = PlayerEntity == null ? null : CurrentZone.GetEntityCell(PlayerEntity);
            FishPond.FillShoreMarks(CurrentZone, observer, tick, _nextFishMarks);
            _nextCreelMarks.Clear();
            if (FlatPixelModeActive)
            {
                var traps=CurrentZone.GetReadOnlyEntitiesWithPart<FishTrapPart>();
                for(int i=0;i<traps.Count;i++)
                {
                    var cell=CurrentZone.GetEntityCell(traps[i]);
                    if (cell is {Explored:true, IsVisible:true} && cell.GetTopVisibleObject()==traps[i]
                        && traps[i].GetPart<FishTrapPart>().ShowsCatch(CurrentZone,tick)) _nextCreelMarks.Add(cell);
                }
            }
            if (!fullRedraw)
            {
                foreach (var cell in _nextCreelMarks)
                    if (!_creelMarks.Contains(cell)) MarkCellDirty(cell, "Fish in trap");
                foreach (var cell in _creelMarks)
                    if (!_nextCreelMarks.Contains(cell)) MarkCellDirty(cell, "Trap cleared");
            }
            (_creelMarks,_nextCreelMarks)=(_nextCreelMarks,_creelMarks);
            if (!fullRedraw)
            {
                foreach (var entry in _fishMarks)
                    if (!_nextFishMarks.ContainsKey(entry.Key))
                        MarkCellDirty(entry.Key, "Fish activity");
                foreach (var entry in _nextFishMarks)
                    if (!_fishMarks.TryGetValue(entry.Key, out var previous) || previous != entry.Value)
                        MarkCellDirty(entry.Key, "Fish activity");
            }
            (_fishMarks, _nextFishMarks) = (_nextFishMarks, _fishMarks);
        }

        private void RefreshLoadingVergeMark()
        {
            var cell = CinderholdLoadingVerge.CellIn(CurrentZone) ?? MorrowfastContent.WestBridgeVergeCell(CurrentZone);
            int tick = WorldClock.CurrentTick;
            if (cell == _loadingVergeCell && tick == _loadingVergePaintTick && _dirtyCells.Count == 0) return;
            bool marked = CinderholdLoadingVerge.IsMarked(cell) || MorrowfastContent.IsWestBridgeVerge(cell);
            if (cell == _loadingVergeCell && marked != _loadingVergeMarked)
                MarkCellDirty(cell, "Loading verge");
            _loadingVergeCell = cell;
            _loadingVergeMarked = marked;
            _loadingVergePaintTick = tick;
        }

        // A wait can change local bloom or rain without moving the player.
        // Repaint only the visible sources affected by that clock change.
        private void InvalidateFieldOpportunityPaint()
        {
            var zone = CurrentZone;
            bool allotment = zone?.ZoneID == RepairCultivationSite.ZoneID;
            bool posy = zone?.ZoneID == BiomeCropPlacement.PosyOutskirts;
            bool gleaners = zone?.ZoneID == GleanersDistrict.SurfaceID;
            bool brineRim = zone?.ZoneID == BrineRimStockPart.Site;
            bool flats = BeatingCompositionPlan.IsWildernessZone(zone?.ZoneID);
            bool grove = GrovelandsCompositionPlan.IsWildernessZone(zone?.ZoneID);
            bool sill = zone?.ZoneID == WorldMap.StartingZoneID;
            bool works = zone?.ZoneID == SoddenDistrictPlan.WorksZoneID;
            if (!works && !sill && !grove && !allotment && !posy && !gleaners && !flats && !brineRim && zone?.ZoneID != SpreadExplorationWorksites.NorthWorksZoneID) return;
            int tick = WorldClock.CurrentTick;
            int previousTick = _fieldOpportunityPaintTick;
            if (tick == previousTick) return;
            _fieldOpportunityPaintTick = tick;
            if (works)
            {
                // A drained or frozen margin can change within one rain
                // window. Check the two actual stands, never the whole shore.
                var beds=zone.GetReadOnlyEntitiesWithPart<ReedNurseryPart>();
                for(int i=0;i<beds.Count;i++)
                {
                    var cell=zone.GetEntityCell(beds[i]);
                    if(cell is not {Explored:true, IsVisible:true})continue;
                    var stage=beds[i].GetPart<ReedNurseryPart>().Stage(zone,tick);
                    if(_broodMarks.TryGetValue(cell,out var old) && old!=stage)
                        MarkCellDirty(cell,"Reed nursery");
                    _broodMarks[cell]=stage;
                }
                if (previousTick < 0 || previousTick / RegionalWeather.WindowTicks != tick / RegionalWeather.WindowTicks)
                    foreach (var bank in zone.GetReadOnlyEntitiesWithPart<PeatCapPart>())
                        if (zone.GetEntityCell(bank) is { Explored:true, IsVisible:true } at
                            && bank.GetPart<PeatCapPart>() is { } colony
                            && colony.Stage(zone,previousTick)!=colony.Stage(zone,tick))
                            MarkCellDirty(at,"Peat mushrooms");
                return;
            }
            if (sill)
            {
                if (previousTick<0 || previousTick/RegionalWeather.WindowTicks==tick/RegionalWeather.WindowTicks) return;
                bool changed=RiverClayShelfPart.LowWater(zone,previousTick)!=RiverClayShelfPart.LowWater(zone,tick);
                foreach (var owner in zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>())
                    if (zone.GetEntityCell(owner) is { IsVisible:true, Explored:true } bank
                        && (changed || owner.GetPart<RiverFrostLichenPart>() is { } colony
                            && colony.Stage(zone,previousTick,out _)!=colony.Stage(zone,tick,out _)))
                        RiverClayShelfPart.DirtyReach(bank);
                return;
            }
            if (grove)
            {
                // Compare whole seasons, including a jump into the next year's Gathering.
                int span = RegionalWeather.WindowTicks * RegionalWeather.WindowsPerSeason;
                if (previousTick < 0 || previousTick / span != tick / span)
                {
                    foreach (var tree in zone.GetReadOnlyEntitiesWithPart<FruitingBoughPart>())
                        if (zone.GetEntityCell(tree) is { Explored: true, IsVisible: true } branch)
                            MarkCellDirty(branch, "Fruit season");
                    const int cycle=RegionalWeather.CycleWindows*RegionalWeather.WindowTicks;
                    if (previousTick >= 0 && previousTick % cycle / span == 2)
                        foreach (var fruit in zone.GetReadOnlyEntitiesWithPart<WindfallJuicePart>())
                            if (zone.GetEntityCell(fruit) is { Explored: true, IsVisible: true } landing
                                && fruit.GetPart<WindfallJuicePart>() is { Sipped:false, Taken:false } juice
                                && juice.Year == previousTick / cycle + 1)
                                MarkCellDirty(landing, "Windfall juice dried");
                }
                return;
            }
            if (flats)
            {
                foreach(var patch in zone.GetReadOnlyEntitiesWithPart<SandPrintPart>())
                    if(zone.GetEntityCell(patch) is {Explored:true, IsVisible:true} sand
                        && patch.GetPart<SandPrintPart>() is { } sign
                        && sign.At(zone,previousTick)!=sign.At(zone,tick))
                        MarkCellDirty(sand,"Scorpion tracks");
                if (previousTick<0 || previousTick/RegionalWeather.WindowTicks==tick/RegionalWeather.WindowTicks)return;
                foreach(var plant in zone.GetReadOnlyEntitiesWithPart<RainShootPart>())
                    if(zone.GetEntityCell(plant) is {Explored:true,IsVisible:true} root
                        && plant.GetPart<RainShootPart>() is { } shoot
                        && shoot.Stage(zone,previousTick)!=shoot.Stage(zone,tick))
                        MarkCellDirty(root,"Saltbriar after rain");
                foreach(var jar in zone.GetReadOnlyEntitiesWithPart<ScouredCampPart>())
                    if(zone.GetEntityCell(jar) is {Explored:true,IsVisible:true} bed
                        && jar.GetPart<ScouredCampPart>() is { } drift
                        && drift.Stage(zone,previousTick)!=drift.Stage(zone,tick))
                        MarkCellDirty(bed,"Sand at old camp");
                if(!brineRim)return;
            }
            if (brineRim)
            {
                if (previousTick >= 0 && previousTick / RegionalWeather.WindowTicks == tick / RegionalWeather.WindowTicks) return;
                foreach (var owner in zone.GetReadOnlyEntitiesWithPart<BrineRimStockPart>())
                    if (zone.GetEntityCell(owner) is { Explored: true, IsVisible: true } cell
                        && owner.GetPart<BrineRimStockPart>() is { } rim
                        && rim.ClockChangesAppearance(zone,previousTick,tick))
                        MarkCellDirty(cell, "Brine rim weather or season");
                return;
            }
            if (gleaners)
            {
                if (previousTick < 0 || previousTick / RegionalWeather.WindowTicks != tick / RegionalWeather.WindowTicks)
                    foreach (var owner in zone.GetReadOnlyEntitiesWithPart<DryBranchStockPart>())
                        if (zone.GetEntityCell(owner) is { Explored: true, IsVisible: true } cell)
                            MarkCellDirty(cell, "Fallen branch appearance");
                return;
            }
            if (allotment)
            {
                foreach (var owner in zone.GetReadOnlyEntitiesWithPart<RainSeamHarvestPart>())
                    if (zone.GetEntityCell(owner) is { Explored: true, IsVisible: true } cell)
                        MarkCellDirty(cell, "Rain seam appearance");
                int window = tick / RegionalWeather.WindowTicks;
                if (window != _catchClothPaintWindow)
                {
                    _catchClothPaintWindow = window;
                    RainCollectorPart.InvalidatePublicCloths(zone);
                }
            }

            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            int season = weather.Valid ? weather.Season : -1;
            if (season == _fieldOpportunityPaintSeason) return;
            _fieldOpportunityPaintSeason = season;
            foreach (var owner in zone.GetReadOnlyEntitiesWithPart<SeasonalHarvestPart>())
                if ((zone.ZoneID switch
                    {
                        RepairCultivationSite.ZoneID => owner.BlueprintName == SeasonalSeedSite.Stand,
                        BiomeCropPlacement.PosyOutskirts => owner.BlueprintName == BiomeCropPlacement.EarlyPitchpod,
                        _ => owner.GetProperty(SpreadExplorationWorksites.RoleKey) == SpreadExplorationWorksites.SeasonalColdForage
                    })
                    && zone.GetEntityCell(owner) is { Explored: true, IsVisible: true } cell)
                    MarkCellDirty(cell, "Seasonal growth appearance");
        }

        private void InvalidateSettlingTrayPaint()
        {
            int tick = WorldClock.CurrentTick;
            if (tick == _settlingTrayPaintTick) return;
            _settlingTrayPaintTick = tick;
            SettlingTrayPart.InvalidateVisibleTrays(CurrentZone);
        }

        private void LateUpdate()
        {
            long frameStart = Stopwatch.GetTimestamp();
            using (PerformanceMarkers.Zone.LateUpdate.Auto())
            {
                PerformanceDiagnostics.BeginFrame(
                    MessageLog.TickProvider != null ? MessageLog.TickProvider() : 0,
                    Paused,
                    _fullDirty || _dirtyCells.Count > 0);

                if (_mainCamera == null)
                    _mainCamera = Camera.main;

                SyncFlatPixelMode();
                UpdatePopupOverlayGridLayout();
                UpdateHotbarGridLayout();

                if (MessageLog.FlashStamp != _lastFlashStamp)
                {
                    _lastFlashStamp = MessageLog.FlashStamp;
                    _flashUntil = Time.time + FlashDuration;
                }

                Camera cam = _mainCamera;

                if (Paused)
                {
                    _rain?.Hide();
                    _atmosphere?.Suspend();
                    ClearWorldAffordance();
                    _fellingScenePresenter?.SetPresentationVisible(false);
                    _fellingDressingPresenter?.SetPresentationVisible(false);
                    _morrowfastScenePresenter?.SetPresentationVisible(false);
                    _village3DPresenter?.SetPresentationVisible(false);
                    _spawnRing3DPresenter?.SetPresentationVisible(false);
                    _worldFxCoordinator?.SetNativeSurface(null);
                    _worldFxCoordinator?.Update(Time.unscaledDeltaTime,
                        _envSpriteRenderer == null || _envSpriteRenderer.RenderingEnabled, false);
                    _entityVisualRenderer?.SetPresentationVisible(false);
                    // Only clear auxiliary layers on the transition into paused state
                    if (!_wasPaused)
                    {
                        // The fullscreen UI has already cleared and painted main.
                        // Discard displaced world snapshots instead of restoring them
                        // into its empty rows (FullscreenUiCanvasOwnershipTests).
                        // The background is cleared below; normal gameplay claim
                        // restoration remains unchanged.
                        _envSpriteRenderer?.NotifyMainTilemapCleared();

                        // The animated water/grass/fire overlays sort at
                        // order 2, above the order-0 main tilemap the
                        // fullscreen UIs paint on. Missing this clear
                        // left world terrain glyphs scattered across the
                        // inventory screen.
                        _animatedEnvRenderer?.ClearAll();

                        // Fine water sorts at order 1 and tile-state
                        // marks at order 5 — both above the order-0 main
                        // tilemap the fullscreen UIs paint on. Neither
                        // had a clear here, so the last frame's river
                        // (its foam glyphs are White '*' at half scale —
                        // the "scattered white dots") and any puddle or
                        // ember marks stayed frozen on top of the UI.
                        // Both repaint on unpause: fine water from
                        // UpdateAmbientAnimations unconditionally, tile
                        // state via the _fullDirty full redraw below.
                        _fineWaterTilemap?.ClearAllTiles();
                        _tileStateTilemap?.ClearAllTiles();

                        if (_bgTilemap != null)
                        {
                            _bgTilemap.ClearAllTiles();
                            PerformanceDiagnostics.RecordTilemapClear();
                        }

                        if (_fxTilemap != null)
                        {
                            _fxTilemap.ClearAllTiles();
                            PerformanceDiagnostics.RecordTilemapClear();
                        }

                        if (_campfireEmberRenderer != null)
                            _campfireEmberRenderer.gameObject.SetActive(false);
                        if (_ambientMotesRenderer != null)
                            _ambientMotesRenderer.gameObject.SetActive(false);
                        _worldCursorRenderer?.Clear();
                        _sidebarRenderer?.Clear();
                        _hotbarRenderer?.Clear();
                    }

                    CacheCameraView(cam);
                    _wasPaused = true;
                    PerformanceDiagnostics.EndFrame(
                        PerformanceDiagnostics.ElapsedMilliseconds(frameStart, Stopwatch.GetTimestamp()));
                    return;
                }

                // FX ticks only while the world is actually on screen.
                InvalidateFieldOpportunityPaint();
                InvalidateSettlingTrayPaint();
                SyncVillagePresentation(_envSpriteRenderer != null && _envSpriteRenderer.RenderingEnabled);
                _fellingDressingPresenter?.SetPresentationVisible(_fellingScenePresenter != null && _fellingScenePresenter.PresentationVisible);
                _entityVisualRenderer?.SetPresentationVisible(
                    (_envSpriteRenderer == null || _envSpriteRenderer.RenderingEnabled));
                if (FlatPixelModeActive) _entityVisualRenderer?.ReconcileFlatViews();
                _envSpriteRenderer?.ReconcileFlatOwnerStates(CurrentZone, this);
                // AsciiFxRenderer.Render clears and repaints _fxTilemap
                // (sortingOrder 2) whenever anything is alive, which is
                // ABOVE the order-0 main tilemap a fullscreen UI paints
                // on — ticking it above the Paused check let live
                // effects keep drawing over the inventory for as long as
                // they lasted.
                if (_worldFxCoordinator != null)
                    _worldFxCoordinator.Update(Time.unscaledDeltaTime,
                        _envSpriteRenderer == null || _envSpriteRenderer.RenderingEnabled);
                else _asciiFxRenderer?.Update(Time.unscaledDeltaTime);
                if (FlatPixelModeActive && _entityVisualRenderer)
                    _entityVisualRenderer.ResolveSpellImpacts();
                if (_asciiFxRenderer != null)
                {
                    PerformanceDiagnostics.RecordAsciiFxCounts(
                        _asciiFxRenderer.ActiveProjectileCount,
                        _asciiFxRenderer.ActiveBurstCount,
                        _asciiFxRenderer.ActiveParticleCount,
                        _asciiFxRenderer.ActiveAuraCount,
                        _asciiFxRenderer.ActiveBeamCount,
                        _asciiFxRenderer.ActiveChargeOrbitCount,
                        _asciiFxRenderer.ActiveRingWaveCount,
                        _asciiFxRenderer.ActiveChainArcCount,
                        _asciiFxRenderer.ActiveColumnRiseCount,
                        _asciiFxRenderer.ActiveDustMoteCount);
                }

                // Re-enable embers on transition from paused to unpaused
                if (_wasPaused)
                {
                    if (_campfireEmberRenderer != null)
                        _campfireEmberRenderer.gameObject.SetActive(!FlatPixelModeActive);
                    if (_ambientMotesRenderer != null)
                        _ambientMotesRenderer.gameObject.SetActive(!FlatPixelModeActive);
                    _wasPaused = false;
                    _fullDirty = true; // Force full redraw to restore bg/fx layers
                    _nativeGeometryFullDirty = true;
                    _groundResetRequired = true;
                }

                // A new wall or an opened gap changes sight well beyond
                // the dirty cells. Coalesce the whole turn into one pass,
                // before deciding whether the cursor needs a fresh Look.
                if (CurrentZone != null && PlayerEntity != null
                    && CurrentZone.WallLayoutVersion != _renderedWallLayoutVersion
                    && CurrentZone.GetEntityCell(PlayerEntity) != null)
                    MarkDirty("Wall.Layout");

                bool walking = _fullDirty && TryPrepareFlatStep();
                if (walking) _fullDirty = false;
                if (!_fullDirty) RefreshFishMarks(fullRedraw: false);
                RefreshLoadingVergeMark();

                bool worldPainted = _fullDirty || _dirtyCells.Count != 0;
                // Retain this trigger before the world pass consumes its dirty set.
                // The actual query follows FOV recomputation and visible-world painting.
                bool refreshLookAfterWorldPaint = _worldCursorState != null
                    && (walking || _fullDirty || _dirtyCells.Contains(EncodeCellKey(
                        _worldCursorState.X, _worldCursorState.Y)));

                if (CurrentZone != null)
                {
                    if (_fullDirty)
                    {
                        RenderZoneCore(useTrackedGeometry: true);
                        _fullDirty = false;
                        _dirtyCells.Clear();
                        _footsteps.Clear();
                    }
                    else if (_dirtyCells.Count > 0)
                    {
                        _fellingScenePresenter?.Refresh();
                        _fellingDressingPresenter?.Refresh();
                        RefreshVillagePresentation();
                        bool ringClaimsChanged = RefreshSpawnRingPresentation(_dirtyCells);
                        if (ringClaimsChanged)
                        {
                            // A model failure releases the entire 3D surface. Every
                            // native body it suppressed must return in this frame,
                            // including cells outside the original dirty set.
                            RenderZone();
                        }
                        else
                        {
                            // A widespread change can redraw hundreds of wet cells.
                            // Avoid a second catalog search for the same submissions.
                            // For small changes leave the full scratch page untouched.
                            using var worksPass = (walking || _dirtyCells.Count >= 12) && _envSpriteRenderer != null && FlatPixelModeActive
                                ? _envSpriteRenderer.ShareWorksPaint(CurrentZone, tintOnly: walking ? _tintOnly : null) : default;
                            RenderDirtyCells();
                            // Pass 13 + ROUND 4: the sprite pass runs on the
                            // incremental path too, but now receives the
                            // DIRTY SET and re-resolves only those cells
                            // (plus neighbors) — the audit measured the old
                            // full release/rescan at ~13-15k tilemap writes
                            // per NPC step. Clear AFTER the sprite pass.
                            if (_envSpriteRenderer != null)
                                _envSpriteRenderer.PostRender(CurrentZone, Zone.Width, Zone.Height, _dirtyCells);
                            if (walking) RefreshWorldLights();
                            if (FlatPixelModeActive) _entityVisualRenderer?.CompleteFlatCellPass();
                            else _entityVisualRenderer?.SyncZone(CurrentZone);
                        }
                        _dirtyCells.Clear();
                        _footsteps.Clear();
                    }
                }

                if (_flatGraphCurrent)
                {
                    _rain ??= new RegionalRain(_tilemap.transform);
                    _atmosphere ??= new RegionalAtmosphere(_tilemap.transform, _envSpriteRenderer)
                        { GroveActors = _entityVisualRenderer };
                    double seconds = Time.unscaledTimeAsDouble;
                    _rain.Vegetation = _envSpriteRenderer;
                    _rain.Present(CurrentZone, WorldClock.CurrentTick, seconds, worldPainted);
                    _atmosphere.Present(CurrentZone, WorldClock.CurrentTick, seconds, worldPainted);
                    _envSpriteRenderer?.FocusGrove(CurrentZone, PlayerEntity, _entityVisualRenderer);
                }

                using (PerformanceMarkers.Zone.UpdateAmbientAnimations.Auto())
                    UpdateAmbientAnimations(Time.deltaTime);

                RefreshWorldAffordance();
                RefreshCombatIntent();
                RefreshLookSnapshotAfterWorldPaint(refreshLookAfterWorldPaint);
                RenderSidebar(cam);
                RenderHotbar();

                if (_worldCursorState != null && _worldCursorState.Active)
                    _worldCursorRenderer?.SetCursor(_worldCursorState, _cursorPlayer);
                else
                    _worldCursorRenderer?.Clear();

                CacheCameraView(cam);
                PerformanceDiagnostics.EndFrame(
                    PerformanceDiagnostics.ElapsedMilliseconds(frameStart, Stopwatch.GetTimestamp()));
            }
        }

        /// <summary>
        /// Full redraw of the zone onto the tilemap.
        /// </summary>
        public void RenderZone()
            => RenderZoneCore(useTrackedGeometry: false);

        private void RenderZoneCore(bool useTrackedGeometry)
        {
            using (PerformanceMarkers.Zone.RenderZone.Auto())
            {
                if (CurrentZone == null || _tilemap == null) return;
                SyncFlatPixelMode();

                _tilemap.ClearAllTiles();
                // Pass 15 R3: the sprite overlay's claims remember
                // displaced glyphs for restore-on-release — after a
                // full clear those memories are STALE and must be
                // dropped, not restored over the fresh repaint.
                bool retainedGround = _envSpriteRenderer != null &&
                    _envSpriteRenderer.PrepareWorldRepaint(FlatPixelModeActive && !Paused ? CurrentZone : null,
                        useTrackedGeometry && !_groundResetRequired ? _bgTilemap : null);
                _groundResetRequired = false;
                PerformanceDiagnostics.RecordTilemapClear();
                if (_bgTilemap != null && !retainedGround)
                {
                    _bgTilemap.ClearAllTiles();
                    PerformanceDiagnostics.RecordTilemapClear();
                }

                RefreshSightAndLight();
                RefreshFishMarks(fullRedraw: true);
                _walkOrigin = CanTrackFlatSteps() ? CurrentZone.GetEntityCell(PlayerEntity) : null;
                _walkLayout = _walkOrigin != null ? CurrentZone.UpperLayout : null;
                _paintedDoorVersion = CurrentZone.DoorOcclusionVersion;
                if (_walkOrigin != null) _walkPaint ??= new WalkPaint[Zone.Width * Zone.Height];

                SyncVillagePresentation(!Paused && _envSpriteRenderer != null && _envSpriteRenderer.RenderingEnabled);
                _village3DPresenter?.Refresh(_lightMap);
                RefreshSpawnRingPresentation(useTrackedGeometry && !_nativeGeometryFullDirty ? _dirtyCells : null);
                _nativeGeometryFullDirty = false;

                using var worksPass = _envSpriteRenderer != null && FlatPixelModeActive
                    ? _envSpriteRenderer.ShareWorksPaint(CurrentZone, _tilemap) : default;
                int cellsRendered = Zone.Width * Zone.Height;
                PerformanceDiagnostics.RecordZoneRedraw(cellsRendered);
                using (PerformanceMarkers.Zone.RenderCells.Auto())
                {
                    for (int x = 0; x < Zone.Width; x++)
                    {
                        for (int y = 0; y < Zone.Height; y++)
                            RenderCell(x, y);
                    }
                }

                RefreshWaterCache();

                // Pass 5 §5A: animated environment post-render.
                // Re-routes water/grass/fire glyphs from the main
                // tilemap to overlay tilemaps with shader-based
                // animation. See Docs/GRAPHICS-PASS5.md.
                if (_animatedEnvRenderer != null && !FlatPixelModeActive)
                    _animatedEnvRenderer.PostRender(CurrentZone, Zone.Width, Zone.Height);

                // Pass 6 (motion-ghost trails) removed — see the field
                // declarations at the top of this class for why.

                // Pass 7 §7B.1: hybrid sprite environment. Runs
                // LAST so it can claim wall/floor/water glyphs
                // from the main tilemap and re-paint as sprites.
                // Skips no-op-ly if RenderingEnabled is false
                // (toggled via SpriteEnvToggleController).
                _fellingScenePresenter?.Refresh();
                _fellingDressingPresenter?.SetPresentationVisible(_fellingScenePresenter != null && _fellingScenePresenter.PresentationVisible);
                _fellingDressingPresenter?.Refresh();
                if (_village3DPresenter == null || !_village3DPresenter.PresentationVisible)
                    _morrowfastScenePresenter?.Refresh();
                if (_envSpriteRenderer != null)
                    _envSpriteRenderer.PostRender(CurrentZone, Zone.Width, Zone.Height);

                if (FlatPixelModeActive) _entityVisualRenderer?.CompleteFlatCellPass();
                else _entityVisualRenderer?.SyncZone(CurrentZone);

                RefreshWorldLights();
            }
        }

        private void RefreshSightAndLight()
        {
            // Compute field of view from the player's position
            if (PlayerEntity != null)
            {
                var playerCell = CurrentZone.GetEntityCell(PlayerEntity);
                if (playerCell != null)
                {
                    using (PerformanceMarkers.Zone.ComputeFov.Auto())
                        FieldOfView.Compute(CurrentZone, playerCell.X, playerCell.Y, FovRadius);
                    _renderedWallLayoutVersion = CurrentZone.WallLayoutVersion;
                }
            }

            // Compute lighting from all light sources
            if (_lightMap == null)
                _lightMap = new LightMap();
            using (PerformanceMarkers.Zone.ComputeLightMap.Auto())
                _lightMap.Compute(CurrentZone);
        }

        private void RefreshWorldLights()
        {
            if (_lightSourceHook == null) return;
            _lightSourceHook.SetPlayerContext(PlayerEntity, CurrentZone);
            _lightSourceHook.PostRender(Zone.Width, Zone.Height, ZoneIsDungeon(CurrentZone));
        }

        /// <summary>
        /// Incremental render: only the cells in <see cref="_dirtyCells"/>.
        /// Skips <c>ClearAllTiles</c> entirely and does not re-paint the
        /// other ~2000 cells — <see cref="RenderCellCore"/> already handles
        /// "this cell is now empty" by writing the empty-glyph tile, so
        /// stale tiles don't accumulate.
        ///
        /// <para>Ordinary cell edits reuse the current FOV and light map.
        /// A tracked player step has already refreshed both and added
        /// any changed cells to the dirty set.</para>
        ///
        /// <para><b>Caller invariant:</b> <see cref="_dirtyCells"/> is
        /// cleared by the LateUpdate caller after this returns.</para>
        /// </summary>
        /// <summary>
        /// Pass 8 §8E.2 — heuristic: a zone is "dungeon-dim" when it's
        /// underground (z &gt; 0) OR its surface biome is Cave/Ruins.
        /// Used by <see cref="LightSourceSpriteHook"/> to drop the
        /// global ambient so point lights create contrast.
        /// </summary>
        private static bool ZoneIsDungeon(Zone zone)
        {
            if (zone == null || string.IsNullOrEmpty(zone.ZoneID)) return false;
            var (_, _, z) = WorldMap.FromZoneID(zone.ZoneID);
            if (z > 0) return true;
            // Else check biome — but that requires WorldMap access here,
            // which ZoneRenderer doesn't have. Use a name-pattern fallback:
            // anything containing "Cave" or "Dungeon" or "Ruin" → dungeon.
            string id = zone.ZoneID;
            if (id.Contains("Cave", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (id.Contains("Dungeon", System.StringComparison.OrdinalIgnoreCase)) return true;
            if (id.Contains("Ruin", System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void RenderDirtyCells()
        {
            using (PerformanceMarkers.Zone.RenderZone.Auto())
            {
                if (CurrentZone == null || _tilemap == null) return;

                // Lazy-init the lightmap so the first dirty render after a
                // zone change still has a usable instance even if RenderZone
                // hasn't run yet.
                if (_lightMap == null)
                    _lightMap = new LightMap();

                PerformanceDiagnostics.RecordZoneRedraw(_dirtyCells.Count);
                // The shared flat pass always writes, releases or validates
                // each ground tile, including empty and rejected cells.
                bool retainGround=FlatPixelModeActive && _envSpriteRenderer.CanRetainGround(CurrentZone);
                foreach (int key in _dirtyCells)
                {
                    int x = key % Zone.Width;
                    int y = key / Zone.Width;
                    // Bg hygiene for the incremental path: RenderZone
                    // starts from ClearAllTiles, but this path repaints in
                    // place — and RenderCellCore only WRITES bg tiles,
                    // never erases them. A cell whose BackgroundColor was
                    // toggled off between repaints (dried soil, matured
                    // crop, dissipated gas) would keep its stale block
                    // forever for a stationary player. Erase first;
                    // RenderCell re-writes when the top entity still has a
                    // bg. Ambient water tints self-heal next frame (their
                    // per-frame passes re-create missing tiles). SM7b,
                    // farming audit 2026-07-25.
                    if (_bgTilemap != null && (!retainGround || CurrentZone.GetCell(x,y)==null))
                        _bgTilemap.SetTile(new Vector3Int(x, Zone.Height - 1 - y, 0), null);
                    RenderCell(x, y);
                }
            }
        }

        private static readonly Color RememberedColor = new Color(0.2f, 0.2f, 0.2f);

        /// <summary>W5.2 / R1 — the remembered-cell grey, derived from
        /// the zone's own ambient so memory is ALWAYS dimmer than sight.
        ///
        /// <para>The flat 0.2 this replaces was fine while every zone
        /// sat at ambient 0.40, and became a bug the moment the authored
        /// ladder went below it: ground you were LOOKING AT would have
        /// drawn darker than ground you merely remembered, which reads
        /// as the fog-of-war running backwards. Half of ambient, capped
        /// at the historical 0.2 so nothing above ground shifts.</para></summary>
        public static float RememberedBrightnessFor(float ambient)
        {
            float v = ambient * 0.5f;
            return v < 0.2f ? v : 0.2f;
        }

        // Memo: recomputing a Color per remembered cell per redraw would
        // be per-cell work in the render path for a value that changes
        // once per zone (the Wx review's standard).
        private float _rememberedForAmbient = float.NaN;
        private Color _rememberedCached = RememberedColor;

        private Color CurrentRememberedColor()
        {
            float ambient = CurrentZone?.AmbientLevel ?? Zone.DefaultAmbientLevel;
            if (ambient != _rememberedForAmbient)
            {
                float b = RememberedBrightnessFor(ambient);
                _rememberedForAmbient = ambient;
                _rememberedCached = new Color(b, b, b);
            }
            return _rememberedCached;
        }

        private void RenderCell(int x, int y)
        {
            if (PerformanceDiagnostics.DetailedCellProfilingEnabled)
            {
                using (PerformanceMarkers.Zone.RenderCell.Auto())
                    RenderCellCore(x, y);
                return;
            }

            RenderCellCore(x, y);
        }

        /// <summary>Tile-state marks live here (sortingOrder 4), above
        /// the environment sprite pass so they are never covered.</summary>
        private Tilemap _tileStateTilemap;
        private FlatPixelEastSteamCatalog _eastSteamArt;
        private FlatPixelFrostVentCatalog _frostVentMarks;
        private bool _tileStateNativeVisible;
        private static readonly Matrix4x4 NativeGroundMarkTransform = Matrix4x4.TRS(
            new Vector3(.28f, .28f, 0f), Quaternion.identity, new Vector3(.35f, .35f, 1f));

        /// <summary>
        /// PALIMPSEST P2b — paints one glyph for whatever is written on
        /// this tile, so the player can actually SEE that they left
        /// something behind.
        ///
        /// <para>One mark per cell by priority, not a stack: legibility
        /// beats completeness on an 80×25 ASCII grid, and a tile with
        /// four layers rendered four ways is noise. Fire beats water
        /// beats charge because the dangerous thing should read first.
        /// Inspect Mode (P8) is where the full layer list belongs.</para>
        /// </summary>
        private void PaintTileStateMark(int x, int y, Vector3Int tilePos, Cell cell)
        {
            FlatPixelGreyboxCell flat = default;
            string pool = null;
            bool resolved = FlatPixelModeActive && _envSpriteRenderer.TryResolveFlatPresentation(this, CurrentZone, x, y, out flat, out pool);
            PaintTileStateMarkWithAcid(x, y, tilePos, cell,
                resolved && flat.LocalGround && flat.GroundKind == FlatPixelGreyboxGround.Water,
                resolved && flat.RepresentedBrine, resolved && flat.RepresentedMire, resolved && flat.RepresentedMucilage, resolved && flat.RepresentedAcid, pool);
        }

        private void PaintTileStateMarkCore(int x, int y, Vector3Int tilePos, Cell cell, bool flatWaterRepresented)
            => PaintTileStateMarkWithBrine(x, y, tilePos, cell, flatWaterRepresented, false);

        // Retain the existing six-argument entry for legacy/reflection callers.
        private void PaintTileStateMarkWithBrine(int x, int y, Vector3Int tilePos, Cell cell,
            bool flatWaterRepresented, bool flatBrineRepresented)
            => PaintTileStateMarkWithLiquids(x, y, tilePos, cell, flatWaterRepresented, flatBrineRepresented, false);

        private void PaintTileStateMarkWithLiquids(int x, int y, Vector3Int tilePos, Cell cell,
            bool flatWaterRepresented, bool flatBrineRepresented, bool flatMireRepresented)
            => PaintTileStateMarkWithMucilage(x, y, tilePos, cell, flatWaterRepresented, flatBrineRepresented, flatMireRepresented, false);

        private void PaintTileStateMarkWithMucilage(int x, int y, Vector3Int tilePos, Cell cell,
            bool flatWaterRepresented, bool flatBrineRepresented, bool flatMireRepresented, bool flatMucilageRepresented)
            => PaintTileStateMarkWithAcid(x, y, tilePos, cell, flatWaterRepresented, flatBrineRepresented,
                flatMireRepresented, flatMucilageRepresented, false);

        private void PaintTileStateMarkWithAcid(int x, int y, Vector3Int tilePos, Cell cell,
            bool flatWaterRepresented, bool flatBrineRepresented, bool flatMireRepresented,
            bool flatMucilageRepresented, bool flatAcidRepresented, string pool = null)
        {
            if (_tileStateTilemap == null) return;

            // Never reveal state through fog — it would leak information
            // about rooms the player has not seen.
            if (CurrentZone == null || !cell.Explored || !cell.IsVisible)
            {
                _tileStateTilemap.SetTile(tilePos, null);
                return;
            }

            // The committed spark consumes the oil before the hand reaches
            // the slick. Retain its footprint on the real hazard layer until
            // contact, even when the pack has cleared the previous tiles.
            if (FlatPixelModeActive && _entityVisualRenderer && _entityVisualRenderer.WaitingForOilSpark(cell))
            {
                PaintLiquidFilm(tilePos, "oil");
                return;
            }
            var state = CurrentZone.TileState.Get(x, y);
            if (state == null)
            {
                if (!TryPaintFishMark(tilePos, cell) && !TryPaintLoadingVerge(tilePos, cell)) _tileStateTilemap.SetTile(tilePos, null);
                return;
            }

            // Relinquish only after the actual current native view submits this
            // same prioritized element; other coatings/residues retain fallback.
            if(_spawnRing3DPresenter!=null&&ReferenceEquals(_spawnRing3DPresenter.CurrentZone,CurrentZone)
                &&_spawnRing3DPresenter.TryGetElementVolume(x,y,out _,out _))
            {_tileStateTilemap.SetTile(tilePos,null);return;}
            if (string.IsNullOrEmpty(state.Cloud) && state.Residues.Count == 0
                && state.Charge <= 0 && state.Heat <= 0 && state.Cold <= 0
                && (state.Coatings.Count == 0 || state.Coatings.Count == 1 && state.Coatings[0].Id == "water")
                && TryPaintFishMark(tilePos, cell)) return;
            if (FlatPixelModeActive && SpellFxSettings.Mode != SpellFxMode.Off &&
                FireGroundTile.DryFire(state) && TryFireGround(tilePos,cell,state.Residues.Count != 0)) return;
            char glyph;
            Color color;
            if (state.Cloud == "veil-mist" && state.CloudTurns > 0)
            {
                glyph = '\''; color = new Color(0.65f, 0.90f, 1.0f);
            }
            else if (state.Residues.Count > 0)
            {
                if (FlatPixelModeActive && cell.IsVisible && cell.Explored &&
                    CurrentZone.ZoneID==PeatWorksRelief.LampwellMouth &&
                    FlatPixelSpreadEnvironmentCatalog.SolePetals(state) &&
                    _envSpriteRenderer && _envSpriteRenderer.LampwellPetals(CurrentZone) is Tile petals)
                {
                    _tileStateTilemap.SetTile(tilePos,petals);
                    _tileStateTilemap.SetTileFlags(tilePos,TileFlags.None);
                    _tileStateTilemap.SetColor(tilePos,Color.white);
                    _tileStateTilemap.SetTransformMatrix(tilePos,Matrix4x4.identity);
                    return;
                }
                // Generalized (status study §7 fix 6): the old check
                // matched the literal id "embers", so any NEW residue id
                // shipped invisible even on the map. Known residues keep
                // their authored marks; unknown ones get a readable
                // default instead of nothing.
                glyph = '"';
                color = state.Residues[0].Id == "embers"
                    ? new Color(1.0f, 0.45f, 0.10f)                      // embers
                    : state.Residues[0].Id == "grit"
                    ? new Color(0.82f, 0.85f, 0.73f)                      // grit
                    : new Color(0.60f, 0.60f, 0.60f);                    // unnamed residue
            }
            else if (pool==null && state.Coatings.Count==1 && state.Coatings[0].Turns>0
                && TryFilm(cell,tilePos,state.Coatings[0].Id)) return;
            else if (HasLayer(state.Coatings, "oil") && pool != "oil")
            {
                glyph = '~'; color = new Color(0.35f, 0.25f, 0.45f);     // oil
            }
            else if (state.Coatings.Count > 0 && !IsAuthoredRiverWater(x, y, cell, state)
                && !(pool != null && state.Coatings.Count == 1 && state.Coatings[0].Id == pool && state.Coatings[0].Turns > 0)
                && !IsFlatPixelWaterRepresented(state, flatWaterRepresented)
                && !(flatWaterRepresented && FlatPixelSillRiverCatalog.SoleRiverIce(state,cell))
                && !(flatBrineRepresented && FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(state))
                && !(flatMireRepresented && FlatPixelSoddenTravelCatalog.IsSoleLiveMire(state))
                && !(flatMucilageRepresented && FlatPixelGrovelandsMaterialsCatalog.IsSoleMucilage(state))
                && !(flatAcidRepresented && FlatPixelSoddenTravelCatalog.IsSoleAcid(state)))
            {
                // Per-liquid tint: ice used to paint the same blue as
                // water — indistinguishable even on the map (study §1).
                glyph = '~';
                color = HasLayer(state.Coatings, "ice")
                    ? new Color(0.85f, 0.95f, 1.0f)                      // ice — pale
                    : new Color(0.30f, 0.55f, 0.95f);                    // water & co
            }
            else if (state.Charge > 0)
            {
                glyph = '*'; color = new Color(1.0f, 0.95f, 0.35f);      // charge
            }
            else if (state.Heat > 0)
            {
                glyph = '^'; color = new Color(1.0f, 0.35f, 0.15f);
            }
            else if (state.Cold > 0)
            {
                if (FlatPixelModeActive && FlatPixelFrostVentCatalog.SupportsCold(CurrentZone))
                {
                    if (_frostVentMarks == null) _frostVentMarks = new FlatPixelFrostVentCatalog(null);
                    if (_frostVentMarks.TryCold(CurrentZone, x, y, out var rime))
                    {
                        _tileStateTilemap.SetTile(tilePos, rime); _tileStateTilemap.SetTileFlags(tilePos, TileFlags.None);
                        _tileStateTilemap.SetColor(tilePos, Color.white); _tileStateTilemap.SetTransformMatrix(tilePos, Matrix4x4.identity);
                        return;
                    }
                }
                glyph = '^'; color = new Color(0.65f, 0.90f, 1.0f);
            }
            else if (!string.IsNullOrEmpty(state.Cloud))
            {
                // Only this final cloud slot changes. Higher-priority hazards,
                // other regions and legacy modes retain their existing marks.
                if (FlatPixelModeActive && FlatPixelEastSteamCatalog.HasVisibleSteam(CurrentZone, cell))
                {
                    if (_eastSteamArt == null) _eastSteamArt = new FlatPixelEastSteamCatalog();
                    if (_eastSteamArt.TryResolve(CurrentZone, cell, out var steam))
                    {
                        _tileStateTilemap.SetTile(tilePos, steam);
                        _tileStateTilemap.SetTileFlags(tilePos, TileFlags.None);
                        _tileStateTilemap.SetColor(tilePos, Color.white);
                        _tileStateTilemap.SetTransformMatrix(tilePos, Matrix4x4.identity);
                        return;
                    }
                }
                glyph = '\''; color = new Color(0.80f, 0.80f, 0.85f);
            }
            else
            {
                if (!TryPaintLoadingVerge(tilePos, cell)) _tileStateTilemap.SetTile(tilePos, null);
                return;
            }

            Tile tile = CP437TilesetGenerator.GetTile(glyph);
            _tileStateTilemap.SetTile(tilePos, tile);
            _tileStateTilemap.SetTileFlags(tilePos, TileFlags.None);
            _tileStateTilemap.SetColor(tilePos, color);
            // Persistent hazards remain readable beside the native spell/actor,
            // rather than covering it. Always reset fallback cells: tilemap
            // transforms survive repaint, and shared CP437 tiles are borrowed.
            bool nativeCell = (_village3DPresenter != null
                    && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone) && _village3DPresenter.ClaimsCell(x, y))
                || (_spawnRing3DPresenter != null
                    && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone) && _spawnRing3DPresenter.ClaimsCell(x, y));
            _tileStateTilemap.SetTransformMatrix(tilePos, nativeCell ? NativeGroundMarkTransform : Matrix4x4.identity);
        }

        private FireGroundTile _hotGround, _liveCoals;

        private bool TryFireGround(Vector3Int pos, Cell cell, bool coals)
        {
            // A depleted seep can lose its projected coating and still own
            // a basin. Its regular hazard mark must survive that transition.
            bool body = false;
            foreach (var owner in cell.Occupants)
            {
                if (owner.HasPart<LiquidPoolPart>()) return false;
                if (coals && AnimatedEntityRenderer.HasGroundPose(owner)) body = true;
            }
            if (coals && !body) return false;
            if (_entityVisualRenderer && _entityVisualRenderer.WaitingForFire(cell))
            {
                _tileStateTilemap.SetTile(pos,null);
                return true;
            }
            var tile = coals ? (_liveCoals ??= FireGroundTile.Create(true)) : (_hotGround ??= FireGroundTile.Create(false));
            _tileStateTilemap.SetTile(pos,tile);
            _tileStateTilemap.SetTileFlags(pos,TileFlags.None);
            _tileStateTilemap.SetColor(pos,Color.white);
            _tileStateTilemap.SetTransformMatrix(pos,Matrix4x4.identity);
            return true;
        }

        private SillFishingArt _sillFishing;
        private static readonly Matrix4x4 FishRingTransform = Matrix4x4.Scale(new Vector3(0.65f, 0.65f, 1f));

        // A painted freight pallet with a downward arrow, on clear grass only.
        // Shared between both towns. The hazard layer still wins when occupied.
        private Tile _loadingStencil;

        private Tile LoadingStencil()
        {
            if (_loadingStencil) return _loadingStencil;
            var pixels = new Color32[16 * 24];
            void Brush(int x, int y, int width, Color32 ink)
            {
                for (int i = 0; i < width; i++) pixels[(23 - y) * 16 + x + i] = ink;
            }
            var edge = new Color32(56, 42, 29, 240);
            var paint = new Color32(255, 213, 105, 255);
            for (int y = 5; y <= 10; y++) Brush(7, y, 2, paint);
            for (int i = 0; i < 4; i++)
            {
                Brush(4 + i, 10 + i, 8 - 2 * i, edge);
                Brush(4 + i, 9 + i, 8 - 2 * i, paint);
            }
            Brush(2, 16, 12, edge);
            Brush(2, 15, 12, paint);
            for (int x = 3; x <= 11; x += 4) Brush(x, 16, 2, paint);
            var sheet = new Texture2D(16, 24, TextureFormat.RGBA32, false)
            {
                name = "Loading stencil", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false, true);
            _loadingStencil = ScriptableObject.CreateInstance<Tile>();
            _loadingStencil.sprite = Sprite.Create(sheet, new Rect(0, 0, 16, 24),
                new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
            _loadingStencil.flags = TileFlags.None;
            _loadingStencil.colliderType = Tile.ColliderType.None;
            _loadingStencil.hideFlags = _loadingStencil.sprite.hideFlags = HideFlags.HideAndDontSave;
            return _loadingStencil;
        }

        private void ReleaseLoadingStencil()
        {
            if (!_loadingStencil) return;
            static void Release(UnityEngine.Object item)
            {
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
            }
            Release(_loadingStencil.sprite.texture);
            Release(_loadingStencil.sprite);
            Release(_loadingStencil);
            _loadingStencil = null;
        }

        private bool TryPaintLoadingVerge(Vector3Int position, Cell cell)
        {
            if (!CinderholdLoadingVerge.IsMarked(cell) && !MorrowfastContent.IsWestBridgeVerge(cell)) return false;
            foreach (var owner in cell.Occupants)
                if (!WorldInteractionSystem.IsTerrain(owner)) return false;
            bool art = FlatPixelModeActive;
            _tileStateTilemap.SetTile(position, art ? LoadingStencil() : CP437TilesetGenerator.GetTile('+'));
            _tileStateTilemap.SetTileFlags(position, TileFlags.None);
            _tileStateTilemap.SetColor(position, art
                ? _lightMap?.ApplyToColor(Color.white, cell.X, cell.Y) ?? Color.white
                : new Color(0.91f, 0.77f, 0.48f));
            _tileStateTilemap.SetTransformMatrix(position, Matrix4x4.identity);
            return true;
        }

        private bool TryPaintFishMark(Vector3Int position, Cell cell)
        {
            if (!_fishMarks.TryGetValue(cell, out var activity)) return false;
            bool thin = activity == FishPond.Activity.Thin;
            if (FlatPixelModeActive && CurrentZone.ZoneID == WorldMap.StartingZoneID
                && cell.Y == RiverClayShelfPart.BankY)
            {
                _sillFishing ??= new SillFishingArt();
                _tileStateTilemap.SetTile(position, _sillFishing.School(cell.X,thin));
                _tileStateTilemap.SetTileFlags(position, TileFlags.None);
                _tileStateTilemap.SetColor(position, _lightMap?.ApplyToColor(Color.white,cell.X,cell.Y) ?? Color.white);
                _tileStateTilemap.SetTransformMatrix(position, Matrix4x4.identity);
                return true;
            }
            _tileStateTilemap.SetTile(position, CP437TilesetGenerator.GetTile(thin ? '.' : 'o'));
            _tileStateTilemap.SetTileFlags(position, TileFlags.None);
            _tileStateTilemap.SetColor(position, thin ? QudColorParser.DarkCyan : QudColorParser.BrightCyan);
            _tileStateTilemap.SetTransformMatrix(position, FishRingTransform);
            return true;
        }

        private static bool IsFlatPixelWaterRepresented(ZoneTileState.TileState state, bool represented)
        {
            // FlatPixelGreyboxCatalog already colors live water ground. Relinquish
            // only that coating, then continue to charge/heat/cold/cloud marks.
            // Mixed liquids and other coatings still need their fallback cue.
            return represented && state.Coatings.Count == 1
                && state.Coatings[0].Id == "water" && state.Coatings[0].Turns > 0;
        }

        private bool IsAuthoredRiverWater(int x, int y, Cell cell, ZoneTileState.TileState state)
        {
            if (!ClaimsAuthoredSceneCell(x, y) || cell == null || state == null
                || state.Coatings.Count != 1 || state.Coatings[0].Id != "water"
                || state.Coatings[0].Turns != ZoneTileState.Permanent) return false;
            if (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone)
                && _spawnRing3DPresenter.HasRepresentedWater(x, y)) return true;
            foreach (Entity entity in cell.Objects)
            {
                if (!entity.HasTag(FellingSceneRuntime.TerrainTag) && !entity.HasTag("MorrowfastAuthoredTerrain")) continue;
                var pool = entity.GetPart<LiquidPoolPart>();
                if (pool != null && pool.LiquidId == "water" && pool.Volume > 0) return true;
            }
            return false;
        }

        private static bool HasLayer(System.Collections.Generic.List<ZoneTileState.Layer> layers, string id)
        {
            for (int i = 0; i < layers.Count; i++)
                if (layers[i].Id == id) return true;
            return false;
        }

        private void RenderCellCore(int x, int y)
        {
            Cell cell = CurrentZone.GetCell(x, y);
            if (cell == null) return;

            // Unity tilemap Y is inverted relative to our grid (0=bottom in Unity, 0=top in roguelike)
            Vector3Int tilePos = new Vector3Int(x, Zone.Height - 1 - y, 0);

            if (FlatPixelModeActive)
            {
                if (_walkOrigin != null)
                    _walkPaint[EncodeCellKey(x,y)] = new WalkPaint(cell, _lightMap);
                RenderFlatCellCore(x, y, tilePos, cell);
                return;
            }

            // Painted before the fog/entity branches below, all of which
            // early-return. The mark layer has its own fog check.
            PaintTileStateMark(x, y, tilePos, cell);

            // Fog of war: unexplored cells use a solid bg block tinted with UnexploredColor
            // (alpha supported — the bg SolidBlock is fully opaque pixels so the tint shows)
            if (!cell.Explored)
            {
                if (_bgTilemap != null)
                {
                    Tile bgTile = CP437TilesetGenerator.GetTile(CP437TilesetGenerator.SolidBlock);
                    _bgTilemap.SetTile(tilePos, bgTile);
                    _bgTilemap.SetTileFlags(tilePos, TileFlags.None);
                    _bgTilemap.SetColor(tilePos, UnexploredColor);
                    _bgTilemap.SetTransformMatrix(tilePos, FlatPixelModeActive
                        ? Matrix4x4.Scale(new Vector3(1f, 1.5f, 1f)) : Matrix4x4.identity);
                }
                _tilemap.SetTile(tilePos, null);
                return;
            }

            Entity topEntity = cell.GetTopVisibleObject();
            if (topEntity == null)
            {
                Tile emptyTile = CP437TilesetGenerator.GetTile(AsciiWorldRenderPolicy.EmptyGlyph);
                _tilemap.SetTile(tilePos, emptyTile);
                _tilemap.SetTileFlags(tilePos, TileFlags.None);
                _tilemap.SetColor(tilePos, BackgroundColor);
                return;
            }

            // Remembered but not visible: show terrain/walls in dark gray, hide creatures/items
            if (!cell.IsVisible)
            {
                RenderRememberedCell(cell, x, y, tilePos);
                return;
            }

            RenderPart render = topEntity.GetPart<RenderPart>();
            if (render == null) return;

            char glyph;
            if (FieldOpportunityAppearance.TryGet(CurrentZone, topEntity, out char opportunityGlyph, out _))
            {
                glyph = opportunityGlyph;
            }
            else if (!string.IsNullOrEmpty(render.GlyphVariants))
            {
                glyph = render.ResolveGlyph(x, y);
            }
            else
            {
                glyph = AsciiWorldRenderPolicy.GetGlyphOrFallback(render, out string glyphIssue);
                LogRenderIssueOnce(topEntity, glyphIssue);
            }

            Tile tile = CP437TilesetGenerator.GetTile(glyph);
            if (tile == null) return;

            _tilemap.SetTile(tilePos, tile);
            _tilemap.SetTileFlags(tilePos, TileFlags.None);

            Color color = ResolveRenderColor(topEntity, render, x, y);

            _tilemap.SetColor(tilePos, color);

            // Render background color if specified.
            // Uses the same tilePos (same Y-inversion) on the background tilemap.
            if (_bgTilemap != null && !string.IsNullOrEmpty(render.BackgroundColor))
            {
                Color bgColor = QudColorParser.ParseBackground(render.BackgroundColor);
                if (bgColor.a > 0f)
                {
                    Color darkBg = QudColorParser.DarkenForBackground(bgColor);

                    // Apply lighting to background too
                    if (_lightMap != null)
                        darkBg = _lightMap.ApplyToColor(darkBg, x, y);

                    Tile bgTile = CP437TilesetGenerator.GetTile(CP437TilesetGenerator.SolidBlock);
                    _bgTilemap.SetTile(tilePos, bgTile);
                    _bgTilemap.SetTileFlags(tilePos, TileFlags.None);
                    _bgTilemap.SetColor(tilePos, darkBg);
                }
            }
        }

        private void RenderRememberedCell(Cell cell, int x, int y, Vector3Int tilePos)
        {
            // Only show terrain (layer 0-1) in remembered cells
            Entity terrainEntity = null;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                var rp = cell.Objects[i].GetPart<RenderPart>();
                if (rp != null && rp.Visible && rp.RenderLayer <= 1)
                {
                    terrainEntity = cell.Objects[i];
                    break;
                }
            }

            if (terrainEntity != null)
            {
                var rp = terrainEntity.GetPart<RenderPart>();
                char g;
                if (!string.IsNullOrEmpty(rp.GlyphVariants))
                    g = rp.ResolveGlyph(x, y);
                else
                    g = AsciiWorldRenderPolicy.GetGlyphOrFallback(rp, out _);

                Tile t = CP437TilesetGenerator.GetTile(g);
                if (t != null)
                {
                    _tilemap.SetTile(tilePos, t);
                    _tilemap.SetTileFlags(tilePos, TileFlags.None);
                    _tilemap.SetColor(tilePos, CurrentRememberedColor());

                    // Dim background too
                    if (_bgTilemap != null && !string.IsNullOrEmpty(rp.BackgroundColor))
                    {
                        Color bgColor = QudColorParser.ParseBackground(rp.BackgroundColor);
                        if (bgColor.a > 0f)
                        {
                            Color dimBg = QudColorParser.DarkenForBackground(bgColor, 0.08f);
                            Tile bgTile = CP437TilesetGenerator.GetTile(CP437TilesetGenerator.SolidBlock);
                            _bgTilemap.SetTile(tilePos, bgTile);
                            _bgTilemap.SetTileFlags(tilePos, TileFlags.None);
                            _bgTilemap.SetColor(tilePos, dimBg);
                        }
                    }
                }
            }
            else
            {
                Tile emptyTile = CP437TilesetGenerator.GetTile(AsciiWorldRenderPolicy.EmptyGlyph);
                _tilemap.SetTile(tilePos, emptyTile);
                _tilemap.SetTileFlags(tilePos, TileFlags.None);
                _tilemap.SetColor(tilePos, BackgroundColor);
            }
        }

        private Color ResolveEntityVisualTint(Entity entity, int x, int y)
        {
            // The authored scene carries its shading in the source RGB. Avoid a
            // second CPU attenuation on visible actors standing in that artwork;
            // the actor renderer still owns actual FOV and its normal material.
            if ((_village3DPresenter == null || !_village3DPresenter.PresentationVisible)
                && (_spawnRing3DPresenter == null || !_spawnRing3DPresenter.PresentationVisible)
                && ClaimsAuthoredSceneCell(x, y) && CurrentZone.GetCell(x, y)?.IsVisible == true)
                return Color.white;
            Color tint = Color.white;
            if (_lightMap != null)
                tint = _lightMap.ApplyToColor(tint, x, y);
            return tint;
        }

        private void LogRenderIssueOnce(Entity entity, string issue)
        {
            if (entity == null || string.IsNullOrWhiteSpace(issue))
                return;

            string key = $"{entity.ID}:{issue}";
            if (_loggedRenderIssues.Add(key))
                Debug.LogWarning($"[ASCII] {entity.BlueprintName ?? entity.ID}: {issue}");
        }

        private void RenderSidebar(Camera camera)
        {
            using (PerformanceMarkers.Zone.RenderSidebar.Auto())
            {
                Camera sidebarCamera = _sidebarCamera != null ? _sidebarCamera : camera;
                if (sidebarCamera == null || !sidebarCamera.enabled)
                {
                    _sidebarRenderer?.Clear();
                    return;
                }

                bool flashActive = Time.time < _flashUntil;
                float flashT = flashActive
                    ? Mathf.Clamp01((_flashUntil - Time.time) / FlashDuration)
                    : 0f;

                // Phase 10 — the 't' toggle swaps the sidebar's bottom
                // section (LOG) for THOUGHTS by passing showThoughts into
                // Build. Data-driven dispatch inside the sidebar renderer
                // selects DrawLogPanel vs DrawThoughtsPanel based on
                // snapshot.ThoughtEntries being null/non-null. No separate
                // tilemap or camera — same panel, different content.
                SidebarSnapshot snapshot = SidebarStateBuilder.Build(
                    PlayerEntity, CurrentZone, _currentLookSnapshot ??
                        (_pendingHotbarAbility != null
                            ? SidebarStateBuilder.BuildSpellFocus(PlayerEntity, CurrentZone, _pendingHotbarAbility)
                            : ReferenceEquals(_cursorPlayer, PlayerEntity)
                                ? SidebarStateBuilder.BuildAdjacentFocus(PlayerEntity, CurrentZone, _worldCursorState)
                                : null),
                    showThoughts: ShowThoughtLog);
                _sidebarRenderer?.Render(snapshot, sidebarCamera, SidebarWidthChars, flashActive, flashT, CurrentActionHint());
            }
        }

        private void RenderHotbar()
        {
            using (PerformanceMarkers.Zone.RenderHotbar.Auto())
            {
                Camera hotbarCamera = _hotbarCamera;
                if (hotbarCamera == null || !hotbarCamera.enabled)
                {
                    _hotbarRenderer?.Render(null, hotbarCamera);
                    return;
                }

                HotbarSnapshot snapshot = HotbarStateBuilder.Build(PlayerEntity, _selectedHotbarSlot, _pendingHotbarAbility);
                _hotbarRenderer?.RenderWithGuide(snapshot, hotbarCamera, _worldGuide);
            }
        }

        private void ConfigureSidebarTilemapRenderer(TilemapRenderer renderer, int sortingOrder)
        {
            if (renderer == null)
                return;

            renderer.sortingOrder = sortingOrder;

            Material uiMaterial = GetUnlitSpriteMaterial(ref _sidebarUiMaterial, "SidebarUI-Unlit");
            if (uiMaterial != null)
                renderer.sharedMaterial = uiMaterial;
        }

        private void ConfigurePopupOverlayTilemapRenderer(TilemapRenderer renderer, int sortingOrder)
        {
            if (renderer == null)
                return;

            renderer.sortingOrder = sortingOrder;

            Material uiMaterial = GetUnlitSpriteMaterial(ref _popupOverlayUiMaterial, "CenteredPopupUI-Unlit");
            if (uiMaterial != null)
                renderer.sharedMaterial = uiMaterial;
        }

        private void ConfigureHotbarTilemapRenderer(TilemapRenderer renderer, int sortingOrder)
        {
            if (renderer == null)
                return;

            renderer.sortingOrder = sortingOrder;

            Material uiMaterial = GetUnlitSpriteMaterial(ref _hotbarUiMaterial, "HotbarUI-Unlit");
            if (uiMaterial != null)
                renderer.sharedMaterial = uiMaterial;
        }

        private static Material GetUnlitSpriteMaterial(ref Material material, string materialName)
        {
            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                Debug.LogWarning("[Rendering] Failed to find an unlit sprite shader for UI tilemaps.");
                return null;
            }

            material = new Material(shader)
            {
                name = materialName
            };
            material.hideFlags = HideFlags.HideAndDontSave;
            return material;
        }

        private static void DestroyOwnedMaterial(ref Material material)
        {
            if (material == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(material);
            else
                UnityEngine.Object.DestroyImmediate(material);

            material = null;
        }

        private void UpdatePopupOverlayGridLayout()
        {
            if (_popupOverlayGrid == null || _popupOverlayCamera == null)
                return;

            float cellWidth = CenteredPopupLayout.ComputeCellWidth(_popupOverlayCamera.aspect);
            Vector3 cellSize = _popupOverlayGrid.cellSize;
            if (Mathf.Abs(cellSize.x - cellWidth) > 0.0001f || Mathf.Abs(cellSize.y - 1f) > 0.0001f)
                _popupOverlayGrid.cellSize = new Vector3(cellWidth, 1f, 0f);

            // Solid backing sprites are one unit wide. Cell spacing alone leaves
            // transparent seams in wide windows; fit only the backing quads to
            // the grid, including cached fills during resize. Glyphs stay native.
            if (_popupOverlayBgTilemap != null)
            {
                Matrix4x4 backing = Matrix4x4.Scale(new Vector3(cellWidth, 1f, 1f));
                if (_popupOverlayBgTilemap.orientation != Tilemap.Orientation.Custom)
                    _popupOverlayBgTilemap.orientation = Tilemap.Orientation.Custom;
                if (_popupOverlayBgTilemap.orientationMatrix != backing)
                    _popupOverlayBgTilemap.orientationMatrix = backing;
            }
        }

        private void UpdateHotbarGridLayout()
        {
            if (_hotbarGrid == null || _hotbarCamera == null)
                return;

            float cellWidth = GameplayHotbarLayout.ComputeCellWidth(_hotbarCamera.aspect);
            Vector3 cellSize = _hotbarGrid.cellSize;
            if (Mathf.Abs(cellSize.x - cellWidth) > 0.0001f || Mathf.Abs(cellSize.y - 1f) > 0.0001f)
                _hotbarGrid.cellSize = new Vector3(cellWidth, 1f, 0f);
        }

        /// <summary>
        /// Refresh a single cell (more efficient than full redraw for movement).
        /// </summary>
        public void RefreshCell(int x, int y)
        {
            RenderCell(x, y);
        }

        /// <summary>
        /// Refresh two cells (for movement: old position + new position).
        /// </summary>
        public void RefreshMovement(int oldX, int oldY, int newX, int newY)
        {
            RenderCell(oldX, oldY);
            RenderCell(newX, newY);
        }

        public void SetAffordanceInput(InputHandler input) { _affordanceInput = input; }
        public void ClearAffordanceInput(InputHandler input)
        { if (_affordanceInput == input) { _affordanceInput = null; ClearWorldAffordance(); } }
        private void ClearWorldAffordance()
        { _worldGuide = default; _worldAffordance = null; _nearbyCues?.Clear(); _combatIntentRenderer?.Clear(); }
        private string _lastHintName, _lastHintText;
        private int _lastHintDirection, _lastHintVerb;
        private string _lastHarvestLabel;
        private bool _lastHintController;

        private string CurrentActionHint()
        {
            if (!_worldAffordance.HasValue) return null;
            var cue = _worldAffordance.Value;
            // Look already names its subject. In play Focus otherwise describes
            // the player's tile, so explicitly identify the nearby opportunity.
            string name = cue.Direction == 9 ? null : cue.Target.GetDisplayName(false);
            bool pad = NativeGamepadInput.ShowHints;
            if (_lastHintText != null && name == _lastHintName && cue.Direction == _lastHintDirection
                && cue.VerbIndex == _lastHintVerb && cue.HarvestLabel == _lastHarvestLabel && pad == _lastHintController)
                return _lastHintText;
            _lastHintName = name;
            _lastHintDirection = cue.Direction;
            _lastHintVerb = cue.VerbIndex;
            _lastHarvestLabel = cue.HarvestLabel;
            _lastHintController = pad;
            string hint = SidebarTextFormatter.FormatActionHint(cue, pad);
            return _lastHintText = name == null ? hint
                : HudHotbarPresentation.Fit(name, 3 * (SidebarWidthChars - 3)) + "\n" + hint;
        }

        private void RefreshWorldAffordance()
        {
            // Sidebar hints never reserve a tile or suppress its silhouette.
            bool bound = _affordanceInput != null && _affordanceInput.ZoneRenderer == this;
            _worldAffordance = bound ? _affordanceInput.QueryWorldAffordance(CurrentZone, PlayerEntity) : null;
            _worldGuide = bound ? _affordanceInput.QueryWorldGuide(CurrentZone, PlayerEntity) : default;
            if (FlatPixelModeActive && _affordanceInput != null && _affordanceInput.ZoneRenderer == this
                && _affordanceInput.WorldActionMenuUI != null && _affordanceInput.CanShowCombatIntent(CurrentZone,PlayerEntity))
                _nearbyCues?.Refresh(PlayerEntity,CurrentZone);
            else _nearbyCues?.Clear();
        }

        private void RefreshCombatIntent()
        {
            bool allowed = !Paused && _affordanceInput != null && _affordanceInput.ZoneRenderer == this
                && _affordanceInput.CanShowCombatIntent(CurrentZone, PlayerEntity);
            _combatIntentRenderer?.Refresh(PlayerEntity, CurrentZone, allowed);
        }

        public void SetWorldCursorState(WorldCursorState state, Entity player)
        {
            _worldCursorState = state;
            _cursorPlayer = player;
        }

        public void ClearWorldCursor()
        {
            _worldCursorState = null;
            _cursorPlayer = null;
            _worldCursorRenderer?.Clear();
        }

        private void RefreshLookSnapshotAfterWorldPaint(bool relevantWorldChange)
        {
            // Explicit standalone snapshots remain supported by their existing callers.
            // An attached world cursor, however, must still own this exact Look context.
            if (_worldCursorState == null)
                return;

            if (!_worldCursorState.Active || CurrentZone == null || !ReferenceEquals(_worldCursorState.Zone, CurrentZone)
                || PlayerEntity == null || !ReferenceEquals(_cursorPlayer, PlayerEntity))
            {
                if (_currentLookSnapshot != null) ClearLookSnapshot();
                return;
            }

            int x = _worldCursorState.X, y = _worldCursorState.Y;
            Cell cell = _worldCursorState.FocusCell(PlayerEntity);
            // Throwing owns a different, already filtered view. Never inspect the
            // top object here or retain an ordinary Look snapshot across modes.
            if (_worldCursorState.Mode != WorldCursorMode.Look)
            {
                if (_worldCursorState.Mode == WorldCursorMode.PlaceTarget)
                {
                    var place = _worldCursorState.PlaceFocus;
                    // A blind picker can show controls without a cell or target.
                    // Drop a previously visible quote immediately on sight loss.
                    if (place != null && cell != null && place.X == x && place.Y == y
                        && (cell.IsVisible && cell.Explored ? ReferenceEquals(place.Cell, cell)
                            : place.Cell == null && place.PrimaryEntity == null))
                    {
                        if (!ReferenceEquals(_currentLookSnapshot, place)) SetLookSnapshot(place);
                    }
                    else if (_currentLookSnapshot != null) ClearLookSnapshot();
                    return;
                }
                var focus = _worldCursorState.ThrowFocus;
                if (_worldCursorState.Mode == WorldCursorMode.ThrowTarget && focus != null
                    && cell != null && ReferenceEquals(focus.Cell, cell) && focus.X == x && focus.Y == y
                    && _worldCursorState.ThrowPreview?.IsCurrent(CurrentZone, PlayerEntity, x, y) == true)
                {
                    if (!ReferenceEquals(_currentLookSnapshot, focus)) SetLookSnapshot(focus);
                }
                else if (_currentLookSnapshot != null) ClearLookSnapshot();
                return;
            }

            // LookQueryService reads live contents; never call it through stale FOV
            // or a replaced cell/zone merely because the previous snapshot was visible.
            if (cell == null || !ReferenceEquals(cell.ParentZone, CurrentZone)
                || !cell.Explored || !cell.IsVisible)
            {
                if (_currentLookSnapshot != null) ClearLookSnapshot();
                return;
            }

            if (relevantWorldChange || _currentLookSnapshot == null
                || !ReferenceEquals(_currentLookSnapshot.Cell, cell)
                || _currentLookSnapshot.X != x || _currentLookSnapshot.Y != y)
                SetLookSnapshot(LookQueryService.Inspect(PlayerEntity,_worldCursorState));
        }

        public void SetLookSnapshot(LookSnapshot snapshot)
        {
            _currentLookSnapshot = snapshot;
            _sidebarRenderer?.InvalidateContent();
        }

        public void ClearLookSnapshot()
        {
            _currentLookSnapshot = null;
            _sidebarRenderer?.InvalidateContent();
        }

        public void SetSidebarCamera(Camera sidebarCamera)
        {
            _sidebarCamera = sidebarCamera;
            _sidebarRenderer?.Invalidate();
        }

        public void SetHotbarCamera(Camera hotbarCamera)
        {
            if (_hotbarCamera != hotbarCamera) _hotbarRenderer?.HideLedgerView();
            _hotbarCamera = hotbarCamera;
            UpdateHotbarGridLayout();
        }

        public void SetPopupOverlayCamera(Camera popupOverlayCamera)
        {
            _popupOverlayCamera = popupOverlayCamera;
            UpdatePopupOverlayGridLayout();
        }

        public void SetHotbarState(int selectedSlot, ActivatedAbility pendingAbility)
        {
            _selectedHotbarSlot = selectedSlot;
            _pendingHotbarAbility = pendingAbility;
        }

        public bool ScrollSidebarLogOlder(int rows = 1)
        {
            return _sidebarRenderer != null && _sidebarRenderer.ScrollOlder(rows);
        }

        public bool ScrollSidebarLogNewer(int rows = 1)
        {
            return _sidebarRenderer != null && _sidebarRenderer.ScrollNewer(rows);
        }

        public bool ScreenToZoneCell(Vector2 screenPosition, Camera camera, out int x, out int y)
        {
            x = -1;
            y = -1;

            if (CurrentZone == null || _tilemap == null || camera == null)
                return false;

            if (!camera.pixelRect.Contains(screenPosition))
                return false;

            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -camera.transform.position.z));
            Vector3Int tileCell = _tilemap.WorldToCell(world);

            int zoneX = tileCell.x;
            int zoneY = Zone.Height - 1 - tileCell.y;
            if (!CurrentZone.InBounds(zoneX, zoneY))
                return false;

            x = zoneX;
            y = zoneY;
            return true;
        }

        // Inverse of the deck cursor projection. Ignore sprite owners on the road.
        internal bool ScreenToDeckCell(Vector2 screenPosition,Camera camera,out int x,out int y)
        {
            if (!ScreenToZoneCell(screenPosition,camera,out x,out y)) return false;
            var world=camera.ScreenToWorldPoint(new Vector3(screenPosition.x,screenPosition.y,-camera.transform.position.z));
            var hit=_tilemap.WorldToCell(world-Vector3.up*(ArchwayArt.Lift/16f));
            y=Zone.Height-1-hit.y;
            return CurrentZone.InBounds(x,y);
        }

        /// <summary>Look uses visible sprite alpha to select its simulation owner.</summary>
        public bool ScreenToLookCell(Vector2 screenPosition, Camera camera, out int x, out int y)
        {
            return PickLookSurface(screenPosition,camera,out x,out y,out _);
        }

        internal bool PickLookSurface(Vector2 screenPosition,Camera camera,out int x,out int y,out WalkLevel? level)
        {
            level=null;
            if (TryScreenToSceneOwner(screenPosition,camera,out _,out x,out y)) return true;
            if (!ScreenToZoneCell(screenPosition,camera,out x,out y)) return false;
            if (CurrentZone.UpperLayout==null) return true;
            var world=camera.ScreenToWorldPoint(new Vector3(screenPosition.x,screenPosition.y,-camera.transform.position.z));
            var hit=_tilemap.WorldToCell(world-Vector3.up*(ArchwayArt.Lift/16f));
            int row=Zone.Height-1-hit.y;
            var baseCell=CurrentZone.GetCell(x,y);
            // A moving actor beneath the arch remains selectable at its feet.
            if (LookQueryService.TwoVisibleSurfaces(CurrentZone,x,y) &&
                baseCell.GetTopVisibleObject()?.HasTag("Creature")==true)
                level=WalkLevel.Ground;
            else if (CurrentZone.GetCell(hit.x,row,WalkLevel.Upper) is { IsVisible:true, Explored:true } &&
                CurrentZone.GetCell(hit.x,row) is { IsVisible:true, Explored:true })
            {
                x=hit.x;
                y=row;
                level=WalkLevel.Upper;
            }
            else level=WalkLevel.Ground;
            return true;
        }

        public bool TryScreenToSceneOwner(Vector2 screenPosition, Camera camera, out Entity owner, out int x, out int y)
        {
            owner = null; x = y = -1;
            if (Paused || CurrentZone == null || !HasVisibleAuthoredScene
                || camera == null || !camera.pixelRect.Contains(screenPosition)) return false;
            // A live actor/item in the geometric cell remains selectable; scenery
            // picking must not steal its ordinary interaction menu.
            if (ScreenToZoneCell(screenPosition, camera, out int cellX, out int cellY))
            {
                Cell cell = CurrentZone.GetCell(cellX, cellY);
                Entity top = cell?.GetTopVisibleObject();
                if (cell != null && cell.IsVisible && top != null && !IsAuthoredSceneEntity(top)) return false;
            }
            Vector3 world = camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -camera.transform.position.z));
            if (_village3DPresenter != null && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone)
                && _village3DPresenter.TryPickWorld(world, out owner, out x, out y)) return true;
            if (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone)
                && _spawnRing3DPresenter.TryPickWorld(world, out owner, out x, out y)) return true;
            int sourceOrder = 0; float sourceDepth = 0;
            bool sourceHit = _fellingScenePresenter != null && _fellingScenePresenter.TryPickImage(
                FellingScenePresenter.WorldToImage(world), out x, out y, out owner, out sourceOrder, out sourceDepth);
            if (_morrowfastScenePresenter != null && _morrowfastScenePresenter.TryPickWorld(world,
                out Entity morrowfast, out int morrowfastX, out int morrowfastY, out int morrowfastOrder, out float morrowfastDepth)
                && (!sourceHit || morrowfastOrder > sourceOrder || (morrowfastOrder == sourceOrder && morrowfastDepth <= sourceDepth)))
            {
                owner = morrowfast; x = morrowfastX; y = morrowfastY;
                sourceOrder = morrowfastOrder; sourceDepth = morrowfastDepth; sourceHit = true;
            }
            if (_fellingDressingPresenter != null && _fellingDressingPresenter.TryPickWorld(world,
                out Entity dressing, out int dressingX, out int dressingY, out float dressingDepth)
                && (!sourceHit || sourceOrder < AnimatedEntityRenderer.BodySortingOrder
                    || (sourceOrder == AnimatedEntityRenderer.BodySortingOrder && dressingDepth <= sourceDepth)))
            {
                owner = dressing; x = dressingX; y = dressingY;
                return true;
            }
            return sourceHit;
        }

        private void SyncVillagePresentation(bool worldVisible)
        {
            SyncFlatPixelMode();
            if (FlatPixelModeActive) { HideLegacyForFlatMode(); return; }
            if (_fellingScenePresenter != null && !ReferenceEquals(_fellingScenePresenter.CurrentZone, CurrentZone))
                _fellingScenePresenter.Bind(CurrentZone);
            if (_fellingDressingPresenter != null && !ReferenceEquals(_fellingDressingPresenter.CurrentZone, CurrentZone))
                _fellingDressingPresenter.Bind(CurrentZone);
            if (_village3DPresenter != null) _village3DPresenter.FullReveal = RevealEntire3DZone;
            if (_spawnRing3DPresenter != null) _spawnRing3DPresenter.FullReveal = RevealEntire3DZone;
            _village3DPresenter?.Bind(CurrentZone, _mainCamera);
            _village3DPresenter?.SetPresentationVisible(worldVisible && Village3DSettings.Enabled);
            bool threeD = _village3DPresenter != null && _village3DPresenter.PresentationVisible;
            if (!threeD) _morrowfastScenePresenter?.Bind(CurrentZone);
            _morrowfastScenePresenter?.SetPresentationVisible(worldVisible && !threeD);
            _spawnRing3DPresenter?.Bind(CurrentZone, _mainCamera);
            _spawnRing3DPresenter?.SetPresentationVisible(worldVisible && Village3DSettings.Enabled);
            bool ring = _spawnRing3DPresenter != null && _spawnRing3DPresenter.PresentationVisible;
            bool nativeMarks = (threeD && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone))
                || (ring && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone));
            if (_tileStateNativeVisible != nativeMarks)
            {
                // A borrowed camera/surface can disappear without a simulation
                // write. Repaint existing marks once on loss and recovery.
                _tileStateNativeVisible = nativeMarks;
                _fullDirty = true;
                _groundResetRequired = true;
            }
            _worldFxCoordinator?.SetNativeSurface(_village3DPresenter?.ActiveSurface ?? _spawnRing3DPresenter?.ActiveSurface);
            _fellingScenePresenter?.SetPresentationVisible(worldVisible && !ring);
            _fellingDressingPresenter?.SetPresentationVisible(worldVisible && !ring
                && _fellingScenePresenter != null && _fellingScenePresenter.PresentationVisible);
        }
        private void RefreshVillagePresentation()
        {
            if (_village3DPresenter != null && _village3DPresenter.PresentationVisible)
            { _lightMap.Compute(CurrentZone); _village3DPresenter.Refresh(_lightMap); }
            else _morrowfastScenePresenter?.Refresh();
        }

        private bool RefreshSpawnRingPresentation(HashSet<int> dirtyCells = null)
        {
            bool wasVisible = _spawnRing3DPresenter != null && _spawnRing3DPresenter.PresentationVisible;
            // NPC movement/equipment can change light without a full redraw.
            // Compute's native version cache makes an unchanged pass a no-op.
            if (wasVisible) _lightMap.Compute(CurrentZone);
            _spawnRing3DPresenter?.Refresh(_lightMap, dirtyCells);
            bool isVisible = _spawnRing3DPresenter != null && _spawnRing3DPresenter.PresentationVisible;
            if (wasVisible == isVisible) return false;
            SyncVillagePresentation(!Paused && _envSpriteRenderer != null && _envSpriteRenderer.RenderingEnabled);
            return true;
        }

        private bool HasVisibleAuthoredScene
            => (_spawnRing3DPresenter != null && _spawnRing3DPresenter.PresentationVisible && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone))
                || (_village3DPresenter != null && _village3DPresenter.PresentationVisible && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone))
                || (_fellingScenePresenter != null && _fellingScenePresenter.PresentationVisible && ReferenceEquals(_fellingScenePresenter.CurrentZone, CurrentZone))
                || (_morrowfastScenePresenter != null && _morrowfastScenePresenter.PresentationVisible && ReferenceEquals(_morrowfastScenePresenter.CurrentZone, CurrentZone));

        private bool ClaimsAuthoredSceneCell(int x, int y)
            => (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone) && _spawnRing3DPresenter.ClaimsCell(x, y))
                || (_village3DPresenter != null && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone) && _village3DPresenter.ClaimsCell(x, y))
                || (_fellingScenePresenter != null && ReferenceEquals(_fellingScenePresenter.CurrentZone, CurrentZone) && _fellingScenePresenter.ClaimsCell(x, y))
                || (_morrowfastScenePresenter != null && ReferenceEquals(_morrowfastScenePresenter.CurrentZone, CurrentZone) && _morrowfastScenePresenter.ClaimsCell(x, y));

        private bool ClaimsNativeSceneCell(int x, int y)
            => (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone)
                    && _spawnRing3DPresenter.ClaimsCell(x, y))
                || (_village3DPresenter != null && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone)
                    && _village3DPresenter.ClaimsCell(x, y));

        private bool IsAuthoredSceneEntity(Entity entity)
            => (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone) && _spawnRing3DPresenter.IsAuthoredEntity(entity))
                || (_village3DPresenter != null && _village3DPresenter.IsAuthoredEntity(entity))
                || (_fellingScenePresenter != null && _fellingScenePresenter.IsAuthoredEntity(entity))
                || (_morrowfastScenePresenter != null && _morrowfastScenePresenter.IsAuthoredEntity(entity))
                || (_fellingDressingPresenter != null && _fellingDressingPresenter.IsRenderedEntity(entity));

        private bool IsSourceSceneBody(Entity entity)
            => (_spawnRing3DPresenter != null && ReferenceEquals(_spawnRing3DPresenter.CurrentZone, CurrentZone) && _spawnRing3DPresenter.IsRenderedEntity(entity))
                || (_village3DPresenter != null && ReferenceEquals(_village3DPresenter.CurrentZone, CurrentZone) && _village3DPresenter.IsRenderedEntity(entity))
                || (_morrowfastScenePresenter != null && ReferenceEquals(_morrowfastScenePresenter.CurrentZone, CurrentZone)
                    && _morrowfastScenePresenter.IsRenderedEntity(entity))
                || (_fellingDressingPresenter != null && ReferenceEquals(_fellingDressingPresenter.CurrentZone, CurrentZone)
                    && _fellingDressingPresenter.IsRenderedEntity(entity));

        public bool TryGetHotbarSlotAtScreenPosition(Vector2 screenPosition, out int slot)
        {
            slot = -1;
            if (Paused || _hotbarCamera == null || !_hotbarCamera.isActiveAndEnabled) return false;
            return GameplayHotbarLayout.TryGetSlotAtScreenPosition(
                _hotbarCamera,
                _hotbarTilemap,
                screenPosition,
                out slot);
        }

        public bool TryGetVisibleZoneBounds(Camera camera, out int minX, out int maxX, out int minY, out int maxY)
        {
            minX = 0;
            maxX = Zone.Width - 1;
            minY = 0;
            maxY = Zone.Height - 1;

            if (CurrentZone == null || _tilemap == null || camera == null)
                return false;

            Vector3 worldBottomLeft = camera.ViewportToWorldPoint(new Vector3(0f, 0f, -camera.transform.position.z));
            Vector3 worldTopRight = camera.ViewportToWorldPoint(new Vector3(1f, 1f, -camera.transform.position.z));
            float left = worldBottomLeft.x;
            float right = worldTopRight.x;
            float bottom = worldBottomLeft.y;
            float top = worldTopRight.y;

            bool foundX = false;
            int visibleMinX = Zone.Width - 1;
            int visibleMaxX = 0;
            for (int tileX = 0; tileX < Zone.Width; tileX++)
            {
                float centerX = _tilemap.GetCellCenterWorld(new Vector3Int(tileX, 0, 0)).x;
                if (centerX < left || centerX > right)
                    continue;

                foundX = true;
                if (tileX < visibleMinX)
                    visibleMinX = tileX;
                if (tileX > visibleMaxX)
                    visibleMaxX = tileX;
            }

            bool foundY = false;
            int visibleMinY = Zone.Height - 1;
            int visibleMaxY = 0;
            for (int tileY = 0; tileY < Zone.Height; tileY++)
            {
                float centerY = _tilemap.GetCellCenterWorld(new Vector3Int(0, tileY, 0)).y;
                if (centerY < bottom || centerY > top)
                    continue;

                int zoneY = Zone.Height - 1 - tileY;
                foundY = true;
                if (zoneY < visibleMinY)
                    visibleMinY = zoneY;
                if (zoneY > visibleMaxY)
                    visibleMaxY = zoneY;
            }

            if (!foundX || !foundY)
                return false;

            minX = visibleMinX;
            maxX = visibleMaxX;
            minY = visibleMinY;
            maxY = visibleMaxY;
            return true;
        }

        // Water color cycle: 3 shades of blue/cyan. Used for village-decor
        // puddles (stationary shimmer). River cells use the depth-shaded
        // WaterCoreColors / WaterBankColors palettes below.
        private static readonly Color[] WaterColors =
        {
            QudColorParser.DarkBlue,
            QudColorParser.DarkCyan,
            QudColorParser.BrightBlue
        };

        /// <summary>
        /// Palette for the deeper (center) column of the river — weighted
        /// toward dark blues so the channel reads as having depth. Shares
        /// DarkCyan with the bank palette to blend smoothly at the boundary.
        /// Must be the same length as WaterBankColors and FlowGlyphs so
        /// glyph + color animations stay in lockstep.
        /// </summary>
        private static readonly Color[] WaterCoreColors =
        {
            QudColorParser.DarkBlue,
            QudColorParser.DarkBlue,
            QudColorParser.DarkCyan
        };

        /// <summary>
        /// Palette for the shallower (outer) column of the river — brighter
        /// cyans and blues so the bank edge reads as sunlight-catching
        /// ripples. Shares DarkCyan with the core palette.
        /// </summary>
        private static readonly Color[] WaterBankColors =
        {
            QudColorParser.DarkCyan,
            QudColorParser.BrightBlue,
            QudColorParser.BrightCyan
        };

        // -------- River scalar-field sampler (density-ramp port) --------
        //
        // Adapted from the river.ascii demo: instead of phase-cycling through
        // a fixed glyph array, each water cell samples a scalar field
        //   val = mix(ripples, noise)
        // and picks a glyph + color by thresholds. Ripples travel along the
        // flow direction (+y), noise drifts slowly to keep the field organic.

        /// <summary>Along-flow (per-row) frequency of the primary ripple wave.</summary>
        private const float RippleFreq1 = 0.28f;

        /// <summary>Along-flow frequency of the faster detail ripple.</summary>
        private const float RippleFreq2 = 0.55f;

        /// <summary>Along-flow frequency of the slow undulation.</summary>
        private const float RippleFreq3 = 0.11f;

        /// <summary>Temporal speed of primary ripple (at flow=1 → ~4 phase units/sec).</summary>
        private const float RippleSpeed1 = 4.0f;

        /// <summary>Temporal speed of detail ripple.</summary>
        private const float RippleSpeed2 = 6.5f;

        /// <summary>Temporal speed of slow undulation.</summary>
        private const float RippleSpeed3 = 2.0f;

        /// <summary>Cross-flow phase coupling for primary ripple (bank lags core).</summary>
        private const float RippleCross1 = 2.0f;

        /// <summary>Cross-flow phase coupling for detail ripple (opposite sign creates beat).</summary>
        private const float RippleCross2 = -3.0f;

        /// <summary>Amplitude weight for the secondary (detail) ripple.</summary>
        private const float RippleAmp2 = 0.55f;

        /// <summary>Amplitude weight for the tertiary (slow) ripple.</summary>
        private const float RippleAmp3 = 0.80f;

        /// <summary>Final rescaling of the combined ripple sum → roughly [-1, 1].</summary>
        private const float RippleMixWeight = 0.4f;

        /// <summary>Global flow-speed multiplier. HTML presets: calm=0.55 / steady=1.0 / rapids=1.9.</summary>
        private const float FlowSpeedMult = 0.8f;

        /// <summary>Amplitude of the organic noise term layered onto ripples.</summary>
        private const float TurbulenceAmount = 0.5f;

        /// <summary>Along-flow sample frequency for turbulence noise.</summary>
        private const float TurbFreqAlong = 0.12f;

        /// <summary>Cross-flow sample frequency for turbulence noise.</summary>
        private const float TurbFreqCross = 0.18f;

        /// <summary>How fast the noise field drifts through time (adds slow organic shift).</summary>
        private const float TurbTimeScale = 0.4f;

        /// <summary>val threshold above which a cell renders as '*' foam (biggest breakers).</summary>
        private const float FoamCutoffLarge = 1.15f;

        /// <summary>val threshold above which a cell renders as '≈' foam (small crest).</summary>
        private const float FoamCutoffSmall = 0.85f;

        /// <summary>val threshold for '=' glyph (heavy water).</summary>
        private const float DensityThreshHeavy = 0.55f;

        /// <summary>val threshold for '-' glyph (medium flow).</summary>
        private const float DensityThreshMedium = 0.15f;

        /// <summary>val threshold for '~' glyph (standard ripple).</summary>
        private const float DensityThreshTilde = -0.25f;

        /// <summary>val threshold for '.' glyph (calm). Below this, the cell renders as space.</summary>
        private const float DensityThreshDot = -0.65f;

        /// <summary>
        /// BG tint strength on the river cells themselves. Stronger than
        /// ReflectionTintStrength (0.22) because the water IS the light
        /// source — its own cells should glow visibly even when the fg
        /// glyph is space (empty patch of calm water).
        /// </summary>
        private const float WaterBgTintStrength = 0.5f;

        /// <summary>
        /// How strongly the reflection tint blends the water's current color
        /// into flanking cells' background. 0 = no reflection, 1 = fully
        /// replace bg with the (darkened) water color. 0.22 keeps ground
        /// cells readable while still visibly linking them to the river.
        /// </summary>
        private const float ReflectionTintStrength = 0.22f;

        // ---- Debris drifters (river.ascii leaf pool) ----

        /// <summary>How many leaves/twigs drift in the river at any time. HTML uses 3..6 across presets; 4 sits in the middle and feels right for a 25-row zone.</summary>
        private const int DebrisCount = 4;

        /// <summary>Color string for debris. DarkYellow is the nearest Qud palette match to HTML's amber #c99755.</summary>
        private const string DebrisColor = "&w";

        /// <summary>Cell-distance threshold (|y-debrisY| and |x-targetX|) for "debris is at this cell." HTML uses 0.75 in normalized coords; here in raw cells.</summary>
        private const float DebrisCellMatchDistance = 0.75f;

        // ---- Sampling helpers (port of the river.ascii scalar field) ----

        /// <summary>Cheap deterministic hash → [0, 1]. Port of the HTML demo's hash().</summary>
        private static float Hash01(int x, int y)
        {
            float n = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }

        /// <summary>2D smoothed value noise → [0, 1]. Bilinear interp with smoothstep.</summary>
        private static float ValueNoise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;

            float a = Hash01(xi,     yi);
            float b = Hash01(xi + 1, yi);
            float c = Hash01(xi,     yi + 1);
            float d = Hash01(xi + 1, yi + 1);

            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);

            return a * (1f - u) * (1f - v) + b * u * (1f - v)
                 + c * (1f - u) * v       + d * u * v;
        }

        /// <summary>
        /// Sample the river's scalar field at (along, cross) and time t.
        /// Returns val ∈ roughly [-1.8, 1.8]; thresholds pick the glyph
        /// and color. High = crest / foam; low = calm / empty.
        ///
        /// Port of river.ascii's sample(). "along" is the flow direction
        /// (HTML: x; vertical-flow village river: y; horizontal-flow river
        /// chunk: x). "cross" is perpendicular (used only for noise).
        /// "rel" is the cell's cross-flow position [0..1], 0 at centerline
        /// and 1 at channel edge — drives the parabolic speed profile.
        ///
        /// <para>Both <c>along</c> and <c>cross</c> are floats so the
        /// fine-water renderer can sample at sub-cell positions on either
        /// axis (2×2 sub-sampling). Callers with ints pass them unchanged
        /// — implicit int→float conversion applies.</para>
        /// </summary>
        private static float SampleRiverVal(float along, float cross, float t, float rel)
        {
            // Parabolic speed profile: current is strongest at the center
            // line and drops off toward the banks (friction).
            float flow = (1f - rel * rel * 0.65f) * FlowSpeedMult;

            // Three traveling sines at different frequencies and speeds.
            // Minus sign on t means bands move in +along direction over time.
            float r1 = Mathf.Sin(along * RippleFreq1 - t * RippleSpeed1 * flow + rel * RippleCross1);
            float r2 = Mathf.Sin(along * RippleFreq2 - t * RippleSpeed2 * flow + rel * RippleCross2) * RippleAmp2;
            float r3 = Mathf.Sin(along * RippleFreq3 - t * RippleSpeed3 * flow)                       * RippleAmp3;

            // Organic turbulence: noise sampled with time advancing one
            // axis, so the field visibly drifts without ever repeating.
            float turb = (ValueNoise(along * TurbFreqAlong + t * TurbTimeScale,
                                     cross * TurbFreqCross) - 0.5f) * TurbulenceAmount;

            return (r1 + r2 + r3) * RippleMixWeight + turb;
        }

        /// <summary>
        /// Parse a tag value saved as an InvariantCulture F3 float ("0.750").
        /// Returns a clamped [0,1] value; silently falls back to 0.5 on
        /// malformed input so a bad tag never NaNs the renderer.
        /// </summary>
        private static float ParseRel(string tagValue)
        {
            if (string.IsNullOrEmpty(tagValue)) return 0.5f;
            if (!float.TryParse(tagValue, System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture,
                                out float rel))
                return 0.5f;
            if (rel < 0f) return 0f;
            if (rel > 1f) return 1f;
            return rel;
        }

        /// <summary>
        /// Port of river.ascii's bank glyph pick. Density <c>d</c> is a
        /// blend of noise plus bank depth (how far from water). Glyphs
        /// come in gravity-aware pairs: <c>'</c> vs <c>,</c>, <c>`</c> vs <c>.</c>,
        /// chosen by whether the cell is above (north side) or below
        /// (south side) the centerline. <c>v</c> / <c>^</c> / <c>w</c> are
        /// vegetation tufts at the densest bank edges.
        /// </summary>
        private static char SampleBankGlyph(int x, int y, float bankDepth, bool above)
        {
            float n1 = ValueNoise(x * 0.28f, y * 0.28f);
            float n2 = ValueNoise(x * 0.65f, y * 0.55f);
            float d  = n1 * 0.55f + n2 * 0.25f + bankDepth * 0.35f;

            if (d < 0.28f) return ' ';
            if (d < 0.42f) return '.';
            if (d < 0.55f) return above ? '\'' : ',';
            if (d < 0.68f) return above ? '`'  : '.';
            if (d < 0.80f) return '"';
            if (d < 0.92f) return n2 < 0.5f ? 'v' : '^';
            return 'w';
        }

        /// <summary>
        /// Density-ramp glyph: mid-line heavy → thin → calm → dot → space.
        /// The trailing ' ' (space) is intentional — empty cells let the
        /// bg tint show as "deep still water" and add visual variety to
        /// the channel silhouette.
        /// </summary>
        private static char DensityGlyph(float val)
        {
            if (val > DensityThreshHeavy)  return '=';
            if (val > DensityThreshMedium) return '-';
            if (val > DensityThreshTilde)  return '~';
            if (val > DensityThreshDot)    return '.';
            return ' ';
        }

        /// <summary>
        /// Foam glyph at ripple peaks, or '\0' if below foam cutoffs. '*'
        /// for the biggest breakers; '=' (same glyph as heavy density, but
        /// tinted White by WaterColorForVal) for gentler crests. Using
        /// HTML's '≈' (U+2248) would fall outside our 256-slot CP437 cache
        /// and render as '?' — stick with CP437-safe ASCII.
        /// </summary>
        private static char FoamGlyph(float val)
        {
            if (val > FoamCutoffLarge) return '*';
            if (val > FoamCutoffSmall) return '=';
            return '\0';
        }

        /// <summary>
        /// Pick the fg color for a water cell. Foam overrides to white;
        /// otherwise val picks an index within the core/bank palette so
        /// crests glow brighter, troughs sink toward DarkBlue.
        /// </summary>
        private static Color WaterColorForVal(float val, bool isBank)
        {
            if (val > FoamCutoffSmall) return QudColorParser.White;
            Color[] palette = isBank ? WaterBankColors : WaterCoreColors;
            if (val > DensityThreshMedium) return palette[2];
            if (val > DensityThreshTilde)  return palette[1];
            return palette[0];
        }

        /// <summary>
        /// Return the glyph of any debris drifter currently occupying this
        /// cell, or '\0' if none. Drifters wrap south → off-bottom-edge →
        /// re-enter from top, with a small margin so they don't pop in/out
        /// visibly at the boundaries.
        /// </summary>
        private char DebrisGlyphAt(int x, int y, float t)
        {
            if (_debris == null || _debris.Length == 0) return '\0';
            if (_centerXPerRow == null || y < 0 || y >= _centerXPerRow.Length) return '\0';
            int centerX = _centerXPerRow[y];
            if (centerX < 0) return '\0'; // no river on this row

            for (int i = 0; i < _debris.Length; i++)
            {
                var d = _debris[i];
                // pos ∈ [-0.05, 1.05) — HTML's margin lets drifters enter
                // and exit off-screen without a visible snap.
                float pos = ((d.Speed * t + d.Phase) % 1.1f) - 0.05f;
                float debrisY = pos * Zone.Height;
                float targetX = centerX + d.XRel;
                if (Mathf.Abs(y - debrisY) < DebrisCellMatchDistance &&
                    Mathf.Abs(x - targetX) < DebrisCellMatchDistance)
                {
                    return d.Glyph;
                }
            }
            return '\0';
        }

        /// <summary>
        /// Rebuild the cached list of water tile positions from the current zone.
        /// Called on zone load and after full redraws.
        /// </summary>
        private void RefreshWaterCache()
        {
            // A full repaint can change the liquid without replacing the zone.
            // Retire fine tiles before dropping their old cache rows; otherwise
            // they no longer have an ambient-loop entry that can clear them.
            for (int i = 0; i < _waterTilePositions.Count; i++)
            {
                var old = _waterTilePositions[i];
                var cell = CurrentZone?.GetCell(old.x, old.y);
                if (cell == null || !cell.IsVisible || ClaimsNativeSceneCell(old.x, old.y)
                    || !IsAmbientWater(cell.GetTopVisibleObject()))
                    ClearFineWaterAt(old.x, old.y);
            }
            _waterTilePositions.Clear();
            _waterAdjacentPositions.Clear();
            _bankTilePositions.Clear();
            if (FlatPixelModeActive)
            {
                _fineWaterTilemap?.ClearAllTiles();
                return;
            }
            if (CurrentZone == null) return;

            // Per-row centerline cache for debris targeting. First core
            // cell we see at each row wins; rows with no river stay at -1
            // and debris skips them.
            _centerXPerRow = new int[Zone.Height];
            for (int i = 0; i < _centerXPerRow.Length; i++) _centerXPerRow[i] = -1;

            for (int x = 0; x < Zone.Width; x++)
            {
                for (int y = 0; y < Zone.Height; y++)
                {
                    Cell cell = CurrentZone.GetCell(x, y);
                    if (cell == null) continue;

                    // The native surface already renders this environment. Keep
                    // legacy flow/shimmer/debris only for real fallback cells.
                    if (ClaimsNativeSceneCell(x, y)) continue;

                    Entity top = cell.GetTopVisibleObject();
                    if (top == null) continue;

                    var render = top.GetPart<RenderPart>();
                    if (render == null) continue;

                    // Shared tilde glyphs also mean acid, oil and vapor.
                    // Only an actual nonempty water pool owns water animation.
                    if (IsAmbientWater(top))
                    {
                        _waterTilePositions.Add(new Vector2Int(x, y));

                        // Village-river FlowsSouth: cache west/east flank for
                        // reflection tint, and cache centerX per row for debris.
                        if (top.HasTag("FlowsSouth"))
                        {
                            bool isBank = top.Tags["FlowsSouth"] == "bank";
                            if (!isBank && _centerXPerRow[y] < 0)
                                _centerXPerRow[y] = x;
                            int adjX = isBank ? x + 1 : x - 1;
                            if (CurrentZone.InBounds(adjX, y))
                            {
                                _waterAdjacentPositions.Add(new ReflectionAdjacentTile
                                {
                                    X = adjX,
                                    Y = y,
                                    SourceX = x,
                                    SourceY = y,
                                    Source = top,
                                    UseBankPalette = isBank
                                });
                            }
                        }
                        // River-chunk FlowsEast cells don't need a flank
                        // cache — banks are first-class entities, not
                        // cross-channel reflections.
                        continue;
                    }

                    // Bank cells (RiverChunk): entities whose top-visible
                    // RenderPart comes from the Bank blueprint. We detect
                    // via BlueprintName so Grass or other "." entities
                    // don't accidentally get animated.
                    if (top.BlueprintName == "Bank")
                        _bankTilePositions.Add(new Vector2Int(x, y));
                }
            }

            // Wx §2 — size/reset the shimmer skip cache. Reusing the
            // array when it still fits avoids a per-full-redraw alloc.
            if (_stationaryShimmerLast == null
                || _stationaryShimmerLast.Length < _waterTilePositions.Count)
                _stationaryShimmerLast = new byte[_waterTilePositions.Count];
            for (int i = 0; i < _stationaryShimmerLast.Length; i++)
                _stationaryShimmerLast[i] = WaterShimmer.Unpainted;

            InitDebrisPool();
        }

        /// <summary>Semantic admission shared by cache construction and replay.
        /// A changed/empty liquid or an unrelated tilde keeps its base painter.</summary>
        private static bool IsAmbientWater(Entity owner)
        {
            if (owner == null) return false;
            var render = owner.GetPart<RenderPart>();
            var pool = owner.GetPart<LiquidPoolPart>();
            return render != null && render.ParentEntity == owner && render.Visible
                && render.RenderString == "~" && pool != null && pool.ParentEntity == owner
                && pool.LiquidId == "water" && pool.Volume > 0;
        }

        /// <summary>
        /// Randomize the debris drifters on each zone load. Unseeded —
        /// each playthrough sees slightly different leaf timing, and the
        /// pool isn't gameplay-observable so non-determinism is fine.
        /// </summary>
        private void InitDebrisPool()
        {
            _debris = new DebrisDrifter[DebrisCount];
            var rng = new System.Random();
            for (int i = 0; i < DebrisCount; i++)
            {
                _debris[i] = new DebrisDrifter
                {
                    XRel  = (float)(rng.NextDouble() - 0.5) * 1.2f,  // -0.6..0.6
                    Speed = 0.12f + (float)rng.NextDouble() * 0.18f, // 0.12..0.30
                    Phase = (float)rng.NextDouble(),                 // 0..1
                    Glyph = rng.NextDouble() < 0.6 ? 'o' : '.'
                };
            }
        }

        /// <summary>
        /// Animate tiles that should shimmer or flicker (water, torches).
        /// Runs every frame, but only updates colors on the existing tilemap —
        /// doesn't re-set tiles.
        /// </summary>
        private void UpdateAmbientAnimations(float deltaTime)
        {
            if (FlatPixelModeActive || CurrentZone == null || _tilemap == null) return;

            _ambientTimer += deltaTime;

            for (int i = 0; i < _waterTilePositions.Count; i++)
            {
                var pos = _waterTilePositions[i];
                int x = pos.x;
                int y = pos.y;

                Cell cell = CurrentZone.GetCell(x, y);
                if (cell == null || !cell.IsVisible)
                {
                    // Clear any leftover fine-water tiles so they don't stay
                    // visible in fog of war / out of vision.
                    ClearFineWaterAt(x, y);
                    // Wx §2: another painter owns the tile now — the
                    // shimmer repaints as soon as the water is back.
                    WaterShimmer.Invalidate(_stationaryShimmerLast, i);
                    continue;
                }

                // Verify water is still the top visible entity (creature may be standing on it)
                Entity top = cell.GetTopVisibleObject();
                if (top == null)
                {
                    ClearFineWaterAt(x, y);
                    WaterShimmer.Invalidate(_stationaryShimmerLast, i);
                    continue;
                }
                if (!IsAmbientWater(top))
                {
                    // A different liquid or covering entity owns this cell now.
                    // Never repaint its glyph/color with the cached water state.
                    ClearFineWaterAt(x, y);
                    WaterShimmer.Invalidate(_stationaryShimmerLast, i);
                    continue;
                }

                // River cells carry a FlowsSouth tag (vertical-flow village
                // river — tag value = "core" / "bank") OR a FlowsEast tag
                // (horizontal-flow river chunk — tag value = rel as float
                // in [0,1]). Village decor (no tag) keeps its stationary
                // shimmer.
                bool flowsSouth = top.HasTag("FlowsSouth");
                bool flowsEast  = top.HasTag("FlowsEast");
                bool isFlowing  = flowsSouth || flowsEast;
                Vector3Int tilePos = new Vector3Int(x, Zone.Height - 1 - y, 0);

                if (isFlowing)
                {
                    // Compute along-flow / cross-flow axes and rel per direction.
                    int along, cross;
                    float rel;
                    bool useBankPalette;
                    if (flowsSouth)
                    {
                        along = y;
                        cross = x;
                        // FlowsSouth carries two formats:
                        //   legacy (old narrow RiverBuilder): "core" | "bank" | ""
                        //   new HTML (RiverChunkBuilder South): rel as F3 float
                        // Detect by checking the legacy sentinel strings first.
                        string tagVal = top.Tags["FlowsSouth"];
                        if (tagVal == "bank")
                        {
                            rel = 0.75f;
                            useBankPalette = true;
                        }
                        else if (tagVal == "core" || string.IsNullOrEmpty(tagVal))
                        {
                            rel = 0.25f;
                            useBankPalette = false;
                        }
                        else
                        {
                            // HTML float format.
                            rel = ParseRel(tagVal);
                            useBankPalette = rel > 0.5f;
                        }
                    }
                    else
                    {
                        along = x;
                        cross = y;
                        rel = ParseRel(top.Tags["FlowsEast"]);
                        // River-chunk cells are single-cyan (palette[2] for bright);
                        // we still pass bank-palette=true into WaterColorForVal so
                        // cells at the channel edge pick the brighter end. Core
                        // cells (rel ≈ 0) then fall back to core palette.
                        useBankPalette = rel > 0.5f;
                    }

                    // Sample val at zone-cell resolution for the bg tint.
                    // (Fine tiles do their own sub-cell sampling inside
                    // PaintFineWater — we don't need per-cell glyph/color
                    // at the coarse level anymore.)
                    float val = SampleRiverVal(along, cross, _ambientTimer, rel);

                    // Paint the bg tile (dim blue pulse with the wave)
                    // BEFORE the fg — space glyphs on fine tiles reveal
                    // this underneath instead of the bright floor.
                    PaintWaterBgTint(tilePos, useBankPalette, val);

                    // Debris override (village FlowsSouth river only):
                    // paint the leaf at coarse (1-cell) resolution on the
                    // main tilemap. A 'o' drawn at 0.5×0.5 sub-tile size
                    // would look weirdly tiny; keep debris full-scale.
                    char debris = flowsSouth
                        ? DebrisGlyphAt(x, y, _ambientTimer)
                        : '\0';
                    if (debris != '\0')
                    {
                        ClearFineWaterAt(x, y);
                        Tile debrisTile = CP437TilesetGenerator.GetTile(debris);
                        if (debrisTile != null)
                            _tilemap.SetTile(tilePos, debrisTile);
                        _tilemap.SetTileFlags(tilePos, TileFlags.None);
                        _tilemap.SetColor(tilePos, QudColorParser.Parse(DebrisColor));
                    }
                    else
                    {
                        // Normal water — N×N fine sub-tiles. Clear the
                        // main tilemap's fg so its previous glyph doesn't
                        // bleed through fine tiles' transparency.
                        _tilemap.SetTile(tilePos, null);
                        PaintFineWater(x, y, along, cross, rel, useBankPalette, flowsEast);
                    }
                }
                else
                {
                    // Stationary spatial-shimmer (village decor puddles,
                    // and — since W3 — whole Sodden bogs). Wx §2: the
                    // band advances 2×/sec/cell, so skip the two native
                    // writes on the ~97% of frames where it is unchanged.
                    int colorIndex = WaterShimmer.ColorIndex(
                        _ambientTimer, x, y, WaterColors.Length);
                    if (WaterShimmer.ClaimPaint(_stationaryShimmerLast, i, colorIndex))
                    {
                        _tilemap.SetTileFlags(tilePos, TileFlags.None);
                        _tilemap.SetColor(tilePos, WaterColors[colorIndex]);
                    }
                }
            }

            // Reflection tint: for every cached adjacent (flank) cell,
            // blend the water's current color onto the background tilemap.
            // Uses the same phase formula as the water it reflects so tint
            // and wave stay in lockstep. Runs every frame — worst case 1
            // frame flicker after a RenderZone stomp, imperceptible at
            // 60fps.
            UpdateReflectionTint();

            // Bank glyphs (RiverChunk zones only): per-frame sampling of
            // the noise-driven HTML bank field. Glyphs are static-per-cell
            // for the current zone — the noise doesn't move — but we
            // recompute each frame because RenderZone stomps cell state
            // on player movement, and re-painting avoids fog-of-war bugs.
            UpdateBankGlyphs();

            // Dust motes: spawn occasional faint particles in lit areas
            _dustMoteSpawnTimer += deltaTime;
            if (_dustMoteSpawnTimer >= DustMoteSpawnInterval && _asciiFxRenderer != null)
            {
                _dustMoteSpawnTimer = 0f;
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    int rx = UnityEngine.Random.Range(0, Zone.Width);
                    int ry = UnityEngine.Random.Range(0, Zone.Height);
                    Cell dustCell = CurrentZone.GetCell(rx, ry);
                    if (dustCell != null && dustCell.IsVisible && !dustCell.IsWall() &&
                        _lightMap != null && _lightMap.GetBrightness(rx, ry) > _lightMap.AmbientLevel)
                    {
                        _asciiFxRenderer.SpawnDustMote(rx, ry);
                        break;
                    }
                }
            }

            // (Random whitecap sparkles were removed when ripple-driven foam
            // replaced them in the density-ramp sampler — foam now appears
            // where the wave actually peaks, driven by SampleRiverVal.)
        }

        /// <summary>
        /// Paint a dim blue tint onto the background of a river cell itself.
        /// Stronger than the flank reflection tint because the water is the
        /// light source — its own cells should visibly glow even when the
        /// foreground glyph is space (DensityGlyph returns ' ' for very
        /// calm patches).
        /// </summary>
        private void PaintWaterBgTint(Vector3Int tilePos, bool isBank, float val)
        {
            if (_bgTilemap == null) return;

            // Pick palette index by val so the bg tint pulses with the wave.
            Color[] palette = isBank ? WaterBankColors : WaterCoreColors;
            int idx = val > DensityThreshMedium ? 2 : val > DensityThreshTilde ? 1 : 0;
            Color water = palette[idx];
            Color darkened = QudColorParser.DarkenForBackground(water);
            Color tinted = Color.Lerp(BackgroundColor, darkened, WaterBgTintStrength);

            if (_bgTilemap.GetTile(tilePos) == null)
            {
                Tile solid = CP437TilesetGenerator.GetTile(CP437TilesetGenerator.SolidBlock);
                if (solid != null) _bgTilemap.SetTile(tilePos, solid);
            }
            _bgTilemap.SetTileFlags(tilePos, TileFlags.None);
            _bgTilemap.SetColor(tilePos, tinted);
        }

        /// <summary>
        /// Paint the FineWaterTilemap for a single water zone cell. Samples
        /// the scalar field at N×N sub-positions (along-flow and cross-flow)
        /// and picks glyph + color per sub-tile, giving 4× wave resolution
        /// over the coarse main tilemap. Each sub-tile is light-map-
        /// attenuated so unlit areas darken consistently with the main
        /// tilemap's RenderCellForLighting pass.
        ///
        /// <para><c>isHorizontal</c> controls how (subAlong, subCross) map
        /// to tilemap (x, y):</para>
        /// <list type="bullet">
        /// <item>true (FlowsEast): subAlong → tilemap X, subCross → tilemap Y (Y-flipped).</item>
        /// <item>false (FlowsSouth): subAlong → tilemap Y (Y-flipped), subCross → tilemap X.</item>
        /// </list>
        /// </summary>
        private void PaintFineWater(int x, int y, float along, int cross, float rel, bool useBankPalette, bool isHorizontal)
        {
            if (_fineWaterTilemap == null) return;

            int mainTileY = Zone.Height - 1 - y;

            for (int subAlong = 0; subAlong < FineWaterSubdivisions; subAlong++)
            {
                for (int subCross = 0; subCross < FineWaterSubdivisions; subCross++)
                {
                    float alongF = along + subAlong * FineWaterCellSize;
                    float crossF = cross + subCross * FineWaterCellSize;
                    float subVal = SampleRiverVal(alongF, crossF, _ambientTimer, rel);

                    char subFoam  = FoamGlyph(subVal);
                    char subGlyph = subFoam != '\0' ? subFoam : DensityGlyph(subVal);
                    Color subColor = WaterColorForVal(subVal, useBankPalette);

                    if (_lightMap != null)
                        subColor = _lightMap.ApplyToColor(subColor, x, y);

                    // Y-flip: zoneY grows south, tilemap Y grows north.
                    // For horizontal flow, subCross indexes cross-flow (zoneY)
                    //   → subCross=0 is NORTH half → higher tilemap Y.
                    // For vertical flow, subAlong indexes along-flow (zoneY)
                    //   → subAlong=0 is NORTH half → higher tilemap Y.
                    int fineTileX, fineTileY;
                    if (isHorizontal)
                    {
                        fineTileX = FineWaterSubdivisions * x + subAlong;
                        fineTileY = 2 * mainTileY + (1 - subCross);
                    }
                    else
                    {
                        fineTileX = FineWaterSubdivisions * x + subCross;
                        fineTileY = 2 * mainTileY + (1 - subAlong);
                    }

                    Vector3Int fineTilePos = new Vector3Int(fineTileX, fineTileY, 0);
                    Tile subTile = CP437TilesetGenerator.GetTile(subGlyph);
                    if (subTile != null)
                        _fineWaterTilemap.SetTile(fineTilePos, subTile);
                    _fineWaterTilemap.SetTileFlags(fineTilePos, TileFlags.None);
                    _fineWaterTilemap.SetColor(fineTilePos, subColor);
                }
            }
        }

        /// <summary>
        /// Clear the N×N fine-water sub-tiles covering zone cell (x, y).
        /// Called when a cell goes non-visible, has a non-water top entity,
        /// or is on a vertical-flow river (coarse rendering only). SetTile
        /// to null on an already-null tile is a no-op, so it's safe to call
        /// unconditionally.
        /// </summary>
        private void ClearFineWaterAt(int x, int y)
        {
            if (_fineWaterTilemap == null) return;

            int mainTileY = Zone.Height - 1 - y;
            for (int dx = 0; dx < FineWaterSubdivisions; dx++)
            {
                for (int dy = 0; dy < FineWaterSubdivisions; dy++)
                {
                    int fineTileX = FineWaterSubdivisions * x + dx;
                    int fineTileY = FineWaterSubdivisions * mainTileY + dy;
                    _fineWaterTilemap.SetTile(new Vector3Int(fineTileX, fineTileY, 0), null);
                }
            }
        }

        /// <summary>
        /// Paint a phase-aware bluish tint onto the background tilemap for
        /// every cached flank cell. Runs every frame; O(count) where count
        /// is roughly the river's length. An empty-floor flank cell needs
        /// a SolidBlock tile painted once before SetColor does anything —
        /// subsequent frames just update color.
        /// </summary>
        private void UpdateReflectionTint()
        {
            if (_bgTilemap == null || CurrentZone == null) return;

            Tile solid = CP437TilesetGenerator.GetTile(CP437TilesetGenerator.SolidBlock);
            if (solid == null) return;

            for (int i = 0; i < _waterAdjacentPositions.Count; i++)
            {
                var adj = _waterAdjacentPositions[i];
                Cell sourceCell = CurrentZone.GetCell(adj.SourceX, adj.SourceY);
                Entity source = sourceCell?.GetTopVisibleObject();
                // Reflection belongs to the exact still-visible flowing source,
                // not merely to the flank coordinate retained by an old cache.
                Cell cell = CurrentZone.GetCell(adj.X, adj.Y);
                if (sourceCell == null || !sourceCell.IsVisible || source != adj.Source
                    || !IsAmbientWater(source) || !source.HasTag("FlowsSouth")
                    || cell == null || !cell.IsVisible)
                {
                    if (adj.Painted)
                    {
                        // The source's dirty cell does not include this flank.
                        // Restore its current baseline on the next normal dirty
                        // pass, once; do not erase another painter's background.
                        MarkCellDirty(adj.X, adj.Y, "WaterReflectionRetired");
                        adj.Painted = false;
                        _waterAdjacentPositions[i] = adj;
                    }
                    continue;
                }

                // Sample the same scalar field the adjacent water cell
                // uses, so tint and wave stay in lockstep. We pass the
                // flank's own (x, y) — the noise term's cross-flow shift
                // between adjacent columns is imperceptible, not worth
                // recomputing the water cell's exact coords.
                Color[] palette = adj.UseBankPalette ? WaterBankColors : WaterCoreColors;
                // Village river: along=y, cross=x; bank cells at rel=0.75, core at 0.25.
                float rel = adj.UseBankPalette ? 0.75f : 0.25f;
                float val = SampleRiverVal(adj.Y, adj.X, _ambientTimer, rel);
                int colorIndex = val > DensityThreshMedium ? 2
                               : val > DensityThreshTilde  ? 1
                               : 0;
                Color waterColor = palette[colorIndex];
                Color darkened = QudColorParser.DarkenForBackground(waterColor);
                Color tinted = Color.Lerp(BackgroundColor, darkened, ReflectionTintStrength);

                Vector3Int tilePos = new Vector3Int(adj.X, Zone.Height - 1 - adj.Y, 0);

                // SolidBlock provides the tintable surface on otherwise
                // empty floor cells. Only paint once per cell — after
                // the first frame the tile is already set (SetTile is
                // idempotent but wasteful if called every frame on every
                // flank).
                if (_bgTilemap.GetTile(tilePos) == null)
                    _bgTilemap.SetTile(tilePos, solid);

                _bgTilemap.SetTileFlags(tilePos, TileFlags.None);
                _bgTilemap.SetColor(tilePos, tinted);
                if (!adj.Painted)
                {
                    adj.Painted = true;
                    _waterAdjacentPositions[i] = adj;
                }
            }
        }

        /// <summary>
        /// Paint the noise-driven bank glyph on every cached Bank entity
        /// cell. Runs every frame for the RiverChunk zones; for non-river
        /// zones the cache is empty and this is a no-op.
        ///
        /// Bank glyphs are position-deterministic (noise is static), so
        /// glyph choice doesn't change frame-to-frame. We still repaint
        /// every frame because RenderZone can stomp cell state on state
        /// changes, and it's cheaper to always repaint than track dirty.
        /// </summary>
        private void UpdateBankGlyphs()
        {
            if (_tilemap == null || CurrentZone == null) return;
            if (_bankTilePositions.Count == 0) return;

            Color bankColor = QudColorParser.DarkYellow;
            for (int i = 0; i < _bankTilePositions.Count; i++)
            {
                var pos = _bankTilePositions[i];
                Cell cell = CurrentZone.GetCell(pos.x, pos.y);
                if (cell == null || !cell.IsVisible) continue;

                Entity top = cell.GetTopVisibleObject();
                if (top == null || top.BlueprintName != "Bank") continue;

                float bankDepth = ParseRel(top.Tags["BankDepth"]);
                bool above = top.Tags["BankAbove"] == "1";

                char glyph = SampleBankGlyph(pos.x, pos.y, bankDepth, above);

                Vector3Int tilePos = new Vector3Int(pos.x, Zone.Height - 1 - pos.y, 0);
                Tile glyphTile = CP437TilesetGenerator.GetTile(glyph);
                if (glyphTile != null)
                    _tilemap.SetTile(tilePos, glyphTile);

                _tilemap.SetTileFlags(tilePos, TileFlags.None);
                _tilemap.SetColor(tilePos, bankColor);
            }
        }

        private bool HasCameraViewChanged(Camera camera)
        {
            if (camera == null)
                return false;

            if (_lastCameraSize < 0f)
                return true;

            return camera.transform.position != _lastCameraPosition ||
                   !Mathf.Approximately(camera.orthographicSize, _lastCameraSize) ||
                   !Mathf.Approximately(camera.aspect, _lastCameraAspect);
        }

        private void CacheCameraView(Camera camera)
        {
            if (camera == null)
                return;

            _lastCameraPosition = camera.transform.position;
            _lastCameraSize = camera.orthographicSize;
            _lastCameraAspect = camera.aspect;
        }
    }
}

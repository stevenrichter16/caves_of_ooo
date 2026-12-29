using System;
using System.Text;
using CavesOfOoo.Skills;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo
{
    /// <summary>
    /// Bootstraps the game: loads blueprints, generates a cave zone via ZoneManager,
    /// wires up the renderer, turn manager, and input handler.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("References")]
        public ZoneRenderer ZoneRenderer;

        [Tooltip("Fresh games: leave empty for a safe generated Spread start, or set an explicit scenario destination. Continue uses the saved location.")]
        public string FreshGameZoneID = "";
        [Tooltip("Establish and fund autonomous roads on new games. Saved games keep their existing appointments.")]
        public bool EstablishTradeRoads = true;
        [Tooltip("Allow a funded watch on a safe approach. Player contracts remain separate.")]
        public bool HireRoadWardens = true;
        /// <summary>The fresh-start destination actually used: the scene's setting, a pending scenario's wild start, or empty for the ordinary Spread policy. Set when the starting zone is generated.</summary>
        private string _freshStartZoneId;
        [Min(0.1f)] public float GameplayZoomMultiplier = 1f;

        /// <summary>
        /// Fired exactly once per successful <see cref="Start"/>, after the zone,
        /// player, factory, and turn manager are fully wired and the game is ready
        /// to take input. Subscribers receive live references for post-init hooks
        /// (e.g., the scenario runner applies a pending scenario here).
        ///
        /// Not fired if bootstrap fails mid-init. Arguments: zone, factory, player,
        /// turnManager.
        /// </summary>
        public static event System.Action<Zone, EntityFactory, Entity, TurnManager> OnAfterBootstrap;

        /// <summary>
        /// True for an ordinary interactive new game: the default kit and spells are
        /// withheld at step 6 and the build picker supplies them instead.
        /// </summary>
        private bool _awaitingBuildChoice;
        private bool _worldPresentationInitialized;

        private EntityFactory _factory;
        private OverworldZoneManager _zoneManager;
        private Zone _zone;
        private TurnManager _turnManager;
        private Entity _player;
        private Entity _world;
        private string _gameID = Guid.NewGuid().ToString("N");
        private static readonly char[] StartingBitTypes = { 'R', 'G', 'B', 'C', 'r', 'g', 'b', 'c', 'K', 'W', 'Y', 'M' };
        private static readonly string[] StartingTonicBlueprints =
        {
            "HealingTonic",
            "PoisonTonic",
            "FireTonic",
            "Antidote",
            "BurnSalve",
            "Panacea",
            "SpeedTonic",
            "StrengthTonic"
        };

        private void Awake()
        {
            Debug.Log("[Bootstrap] Awake called");
        }

        private void Start()
        {
            Debug.Log("[Bootstrap] Start called");
            try
            {
                DoStart();
#if ENABLE_MONO && !ENABLE_IL2CPP && (UNITY_EDITOR || UNITY_STANDALONE)
                if (Application.isPlaying && isActiveAndEnabled)
                    StartCoroutine(MeleeCodePreparation.AfterLaunch());
#endif
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Bootstrap] FATAL exception during Start:\n{ex}");
            }
        }

        private void InitializeWorldPresentation()
        {
            if (_worldPresentationInitialized) return;
            Village3DSettings.Load();
            WorldPresentationSettings.LoadForLaunch();
            InventoryIconSettings.Load();
            _worldPresentationInitialized = true;
        }

        private void BindWorldPresentation(Zone zone, Entity player)
        {
            if (ZoneRenderer != null)
            {
                // Establish the requested view before SetZone can bind any painter.
                ZoneRenderer.ApplyWorldPresentation(WorldPresentationSettings.Mode,
                    WorldPresentationSettings.LegacySpritesEnabled);
                ZoneRenderer.SetZone(zone);
                ZoneRenderer.PlayerEntity = player;
                SettlementRuntime.ZoneDirtyCallback = () => ZoneRenderer.MarkDirty("SettlementRuntime");
                SettlementRuntime.ActiveZone = zone;
            }
            GetComponent<CavesOfOoo.Presentation.Effects.SpriteEnvToggleController>()?.Bind(ZoneRenderer);
        }

        private void DoStart()
        {
            InitializeWorldPresentation();
            PerformanceDiagnostics.ResetAll();
            long startupStart = Stopwatch.GetTimestamp();

            using (PerformanceMarkers.Bootstrap.DoStart.Auto())
            {
                AsciiFxBus.Clear();
                SpellFxBus.Clear();
                // ALPHA save-lifeline SM2: a restarted run must not open
                // with the previous life's "You are dead" spam.
                MessageLog.Clear();
                // FELLING W0.1 — clear the hour-band diff. Domain reload
                // is off, so without this a restarted session would
                // compare its first turn against the previous session's
                // last band and could announce a spurious transition.
                WorldClock.Reset();
                // W2 mid-review: the glare streak is a static too.
                BeatingGlareSystem.Reset();

                Debug.Log("[Bootstrap] Step 1/9: Initializing factions...");
                PerformanceDiagnostics.MeasureStartupPhase("LoadFactions", PerformanceMarkers.Bootstrap.LoadFactions, () =>
                {
                    TextAsset factionAsset = Resources.Load<TextAsset>("Content/Data/Factions");
                    if (factionAsset != null)
                    {
                        FactionManager.Initialize(factionAsset.text);
                    }
                    else
                    {
                        Debug.LogWarning("[Bootstrap] Factions.json not found, using hardcoded defaults.");
                        FactionManager.Initialize();
                    }
                });

                Debug.Log("[Bootstrap] Step 1b/9: Initializing material reactions...");
                PerformanceDiagnostics.MeasureStartupPhase("LoadMaterialReactions", PerformanceMarkers.Bootstrap.LoadMaterialReactions, () =>
                {
                    TextAsset[] reactionAssets = Resources.LoadAll<TextAsset>("Content/Data/MaterialReactions");
                    if (reactionAssets != null && reactionAssets.Length > 0)
                    {
                        var jsonSources = new System.Collections.Generic.List<string>(reactionAssets.Length);
                        for (int i = 0; i < reactionAssets.Length; i++)
                            jsonSources.Add(reactionAssets[i].text);

                        MaterialReactionResolver.InitializeFromJsonSources(jsonSources);
                        Debug.Log($"[Bootstrap] Loaded {reactionAssets.Length} reaction file(s), {MaterialReactionResolver.ReactionCount} reaction(s) total.");
                    }
                    else
                    {
                        Debug.LogWarning("[Bootstrap] No material reaction files found, reactions will be empty.");
                        MaterialReactionResolver.Initialize(null);
                    }
                });

                Debug.Log("[Bootstrap] Step 1b'/9: Initializing liquid definitions...");
                PerformanceDiagnostics.MeasureStartupPhase("LoadLiquidDefinitions", PerformanceMarkers.Bootstrap.LoadMaterialReactions, () =>
                {
                    TextAsset[] liquidAssets = Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions");
                    if (liquidAssets != null && liquidAssets.Length > 0)
                    {
                        var jsonSources = new System.Collections.Generic.List<string>(liquidAssets.Length);
                        for (int i = 0; i < liquidAssets.Length; i++)
                            jsonSources.Add(liquidAssets[i].text);

                        LiquidRegistry.InitializeFromJsonSources(jsonSources);
                        Debug.Log($"[Bootstrap] Loaded {liquidAssets.Length} liquid file(s), {LiquidRegistry.Count} liquid(s) total.");
                    }
                    else
                    {
                        Debug.LogWarning("[Bootstrap] No liquid definition files found, liquid coatings will be inert.");
                        LiquidRegistry.InitializeFromJsonSources(null);
                    }
                });

                Debug.Log("[Bootstrap] Step 1b''/9: Initializing gas definitions...");
                PerformanceDiagnostics.MeasureStartupPhase("LoadGasDefinitions", PerformanceMarkers.Bootstrap.LoadMaterialReactions, () =>
                {
                    TextAsset[] gasAssets = Resources.LoadAll<TextAsset>("Content/Data/GasDefinitions");
                    if (gasAssets != null && gasAssets.Length > 0)
                    {
                        var jsonSources = new System.Collections.Generic.List<string>(gasAssets.Length);
                        for (int i = 0; i < gasAssets.Length; i++)
                            jsonSources.Add(gasAssets[i].text);

                        GasRegistry.InitializeFromJsonSources(jsonSources);
                        Debug.Log($"[Bootstrap] Loaded {gasAssets.Length} gas file(s), {GasRegistry.Count} gas(es) total.");
                    }
                    else
                    {
                        Debug.LogWarning("[Bootstrap] No gas definition files found, gas clouds will be inert.");
                        GasRegistry.InitializeFromJsonSources(null);
                    }
                });

                Debug.Log("[Bootstrap] Step 1c/9: Loading House Dramas...");
                Data.HouseDramaLoader.LoadAll();
                Core.HouseDramaRuntime.BeginSession();

                Debug.Log("[Bootstrap] Step 1d/9: Loading Storylets...");
                Storylets.StoryletRegistry.LoadAll();
                // C1: place concerns compile into quests, so they load after the storylets.
                Concerns.ConcernRegistry.LoadAll();

                // Force a fresh conversation load too (parity with the loaders
                // above). ConversationLoader is lazy-loaded on first Get, but its
                // static cache + _loaded flag PERSIST across Play sessions
                // (domain-reload-off). EditMode tests that Register/LoadFromJson a
                // single conversation leave _loaded=true with a partial cache, so
                // a subsequent in-editor playtest would lazily skip LoadAll and
                // most conversations would be "not found". LoadAll() clears +
                // reloads every file, guaranteeing the full set at game start.
                Data.ConversationLoader.LoadAll();

                MessageLog.OnMessage = msg =>
                {
                    if (Diag.DetailedCaptureEnabled) Debug.Log($"[Combat] {msg}");
                };

                Debug.Log("[Bootstrap] Step 3/9: Creating EntityFactory...");
                _factory = new EntityFactory();

                Debug.Log("[Bootstrap] Step 4/9: Loading blueprints...");
                bool blueprintsLoaded = PerformanceDiagnostics.MeasureStartupPhase("LoadBlueprints", PerformanceMarkers.Bootstrap.LoadBlueprints, () =>
                {
                    TextAsset blueprintAsset = Resources.Load<TextAsset>("Content/Blueprints/Objects");
                    if (blueprintAsset == null)
                    {
                        Debug.LogError("[Bootstrap] FAILED: Could not load Content/Blueprints/Objects.json from Resources");
                        return false;
                    }

                    _factory.LoadBlueprints(blueprintAsset.text);
                    Debug.Log($"[Bootstrap] Loaded {_factory.Blueprints.Count} blueprints");
                    LogAsciiBlueprintValidation();
                    LogHandlingBlueprintValidation();
                    return true;
                });
                if (!blueprintsLoaded)
                    return;

                ConversationActions.Factory = _factory;
                MaterialReactionResolver.Factory = _factory;
                CorpsePart.Factory = _factory;
                // LOOT OVERHAUL SM1: creatures resolve their starting
                // gear at spawn — which is what makes them drop gear at
                // death, through the (unchanged) existing drop path.
                LoadoutPart.Factory = _factory;
                LootDropSystem.Factory = _factory;
                ContainerPlacementService.Factory = _factory;
                TraderPart.Factory = _factory;
                // Wreckage: a smashed wall leaves rubble behind.
                DestructionSystem.EntityFactoryRef = _factory;
                // SPELLCRAFT SM6: Glacial Wall spawns IceWall entities.
                Skills.Cryomancy_GlacialWall.Factory = _factory;
                LayRuneGoal.Factory = _factory;
                PricklebrowNestPart.Factory = _factory;
                AlchemyStillPart.Factory = _factory;
                ForgePart.Factory = _factory;
                SeedPart.Factory = _factory;
                CropSystem.Factory = _factory;
                HarvestablePart.Factory = _factory;
                TraderRestockSystem.Factory = _factory;

                // SPELLCRAFT SM7: the resonance table decides what a
                // rite gets for spending a status. Loaded here so it is
                // ready before any zone (and any caster) exists.
                Core.ResonanceSystem.EnsureInitialized();
                // PALIMPSEST P3 — tile reactions are data too.
                Core.TileReactionSystem.EnsureInitialized();
                if (!Core.TileReactionSystem.IsInitialized)
                    Debug.LogWarning("[Bootstrap] Tile reaction table missing — tiles will not react.");
                if (!Core.ResonanceSystem.IsInitialized)
                    Debug.LogWarning("[Bootstrap] Resonance table missing — rites will resonate with nothing.");

                // BIOME-OVERHAUL A1: loot tables load after blueprints so
                // validation can check every referenced blueprint, and
                // before zone gen so village/lair builders can roll them.
                Debug.Log("[Bootstrap] Step 4b/9: Loading loot tables...");
                {
                    TextAsset[] lootAssets = Resources.LoadAll<TextAsset>("Content/Data/Loot");
                    if (lootAssets != null && lootAssets.Length > 0)
                    {
                        var lootSources = new System.Collections.Generic.List<string>(lootAssets.Length);
                        for (int i = 0; i < lootAssets.Length; i++)
                            lootSources.Add(lootAssets[i].text);
                        Data.LootTableRegistry.InitializeFromJsonSources(lootSources);

                        var lootProblems = Data.LootTableRegistry.Validate(
                            bp => _factory.Blueprints.ContainsKey(bp));
                        foreach (var problem in lootProblems)
                            Debug.LogError($"[Bootstrap] Loot table problem: {problem}");
                        Debug.Log($"[Bootstrap] Loaded {Data.LootTableRegistry.Count} loot table(s), {lootProblems.Count} problem(s).");
                    }
                    else
                    {
                        Debug.LogWarning("[Bootstrap] No loot table files found; builders use hardcoded fallbacks.");
                        Data.LootTableRegistry.InitializeFromJsonSources(null);
                    }
                }

                // New-game builds (Docs/STARTING-BUILDS-IMPL.md): load after blueprints
                // so every referenced blueprint and skill class can be checked, and
                // decide NOW whether this boot asks the player to choose. A scenario's
                // pending type is cleared inside OnAfterBootstrap, so it must be read
                // before step 6.
                Debug.Log("[Bootstrap] Step 4c/9: Loading starting builds...");
                {
                    StartingBuildRegistry.LoadFromResources();
                    foreach (var problem in StartingBuildRegistry.Validate(_factory))
                        Debug.LogError($"[Bootstrap] Starting build problem: {problem}");
                    _awaitingBuildChoice = StartingBuildSelection.ShouldPrompt(
                        DevMode.Enabled,
                        CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null,
                        NativeAuditBootstrapSettings.SuppressBuildChoiceForAudit(),
                        Application.isBatchMode);
                    Debug.Log($"[Bootstrap] Loaded {StartingBuildRegistry.All.Count} starting build(s); "
                        + $"new-game picker {(_awaitingBuildChoice ? "ON" : "off")}.");
                }

                Debug.Log("[Bootstrap] Step 5/9: Generating starting zone...");
                bool zoneGenerated = PerformanceDiagnostics.MeasureStartupPhase("GenerateZone", PerformanceMarkers.Bootstrap.GenerateZone, GenerateStartingZone);
                if (!zoneGenerated)
                    return;

                _world = new Entity { BlueprintName = "World" };
                _world.SetTag("WorldEntity");
                Core.HouseDramaRuntime.BindForSave(_world, _zoneManager);
                var narrativeState = new NarrativeStatePart();
                _world.AddPart(narrativeState);
                NarrativeStatePart.Current = narrativeState;
                TurnManager.World = _world;

                var storyletPart = new Storylets.StoryletPart();
                _world.AddPart(storyletPart);
                Storylets.StoryletPart.Current = storyletPart;
                narrativeState.RegisterReactor(storyletPart);

                // G.3 — attach the gas-dispersal driver to World so it
                // receives TickEnd. The static GasSystem.OnTickEnd does
                // the actual work; this Part is just the event router.
                _world.AddPart(new GasSystemPart());

                // Crops — same shape as gas: TickEnd router forwarding to
                // CropSystem.OnTickEnd. See Docs/CROPS-WATERING-GRIMOIRE.md.
                _world.AddPart(new CropSystemPart());

                Debug.Log("[Bootstrap] Step 6/9: Creating player...");
                bool playerCreated = PerformanceDiagnostics.MeasureStartupPhase("SetupPlayer", PerformanceMarkers.Bootstrap.SetupPlayer, () =>
                {
                    _player = _factory.CreateEntity("Player");
                    if (_player == null)
                    {
                        Debug.LogError("[Bootstrap] FAILED: Player entity creation returned null");
                        return false;
                    }

                    var playerBody = _player.GetPart<Body>();
                    Debug.Log($"[Bootstrap] Player created. Has Body part: {playerBody != null}, Body initialized: {playerBody?.GetBody() != null}");
                    // ALPHA strip-debug SM2/SM3: the dev sandbox (free
                    // spells, full tinkering, 19-stack crafting kit,
                    // one-of-each tonics, debug spawns) exists only in
                    // DevMode; normal play gets the small designed
                    // NewGameLoadout. The farming kit stays in both —
                    // it is a designed feature loop, not a debug grant.
                    if (DevMode.Enabled)
                    {
                        InitializePlayerStartingTinkering();
                        GivePlayerStartingTonics();
                        GivePlayerCraftingStarterKit();
                    }
                    else if (!_awaitingBuildChoice)
                    {
                        int granted = NewGameLoadout.Grant(_player, _factory);
                        Debug.Log($"[Bootstrap] New-game loadout granted ({granted} entries).");
                    }
                    // else: the build picker supplies the kit and spells after the
                    // player chooses (StartingBuildService; Classic reproduces this
                    // exact kit). If it cannot open, the post-boot flow applies Classic.
                    if (!RecipeBookPart.GrantStarter(_player, _factory))
                        Debug.LogError("[Bootstrap] Could not grant the starting recipe book.");
                    GivePlayerFarmingStarterKit();
                    if (!_awaitingBuildChoice)
                        GivePlayerStartingSpells();
                    if (!PlacePlayerInOpenCell())
                    {
                        Debug.LogError("[Bootstrap] FAILED: No safe connected fresh-game start is available");
                        return false;
                    }
                    if (FreshGameStart.WantsFarmPlotAt(_zone)) EnsureFarmPlotAtSpawn();
                    if (DevMode.Enabled)
                    {
                        SpawnDebugWeaponNearPlayer();
                        SpawnDebugNPCNearPlayer();
                    }
                    return true;
                });
                if (!playerCreated)
                    return;

                // QS.7 fix: thread the local player into StoryletPart so
                // tick-driven dispatch can evaluate player-state predicates
                // (IfHaveItem etc). Pre-fix, OnTickEnd passed null listener
                // to predicate eval — quests with "player picks up X"
                // triggers silently never advanced.
                Storylets.StoryletPart.LocalPlayer = _player;

                Debug.Log("[Bootstrap] Step 7/9: Setting up turns...");
                // The Continue menu owns the choice. Never build a second,
                // disposable trade network while a saved world is waiting.
                bool establishRoads = EstablishTradeRoads && CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario == null;
                bool waitForChoice = establishRoads && _awaitingBuildChoice;
                if (waitForChoice)
                {
                    SaveGameService.ResolveActiveGameIDOnBoot();
                    waitForChoice = SaveGameService.HasQuickSave();
                }
                void PrepareFreshTurns()
                {
                    if (establishRoads)
                        TradeFounding.Enroll(_zoneManager, _turnManager, _world, watches: HireRoadWardens, rounds: 50, renewable: true);
                    RegisterCreaturesForTurns();
                }
                PerformanceDiagnostics.MeasureStartupPhase("SetupTurns", PerformanceMarkers.Bootstrap.SetupTurns, () =>
                {
                    _turnManager = new TurnManager();
                    _zoneManager.SetTurnProvider(() => _turnManager != null ? _turnManager.TickCount : 0);
                    MessageLog.TickProvider = () => _turnManager != null ? _turnManager.TickCount : 0;
                    if (!waitForChoice) PrepareFreshTurns();
                });

                Debug.Log("[Bootstrap] Step 8/9: Wiring renderer...");
                PerformanceDiagnostics.MeasureStartupPhase("WirePresentation", PerformanceMarkers.Bootstrap.WirePresentation, () =>
                {
                    if (ZoneRenderer != null)
                    {
                        BindWorldPresentation(_zone, _player);
                        Debug.Log("[Bootstrap] ZoneRenderer wired successfully");
                    }
                    else
                    {
                        Debug.LogError("[Bootstrap] FAILED: ZoneRenderer not assigned in Inspector!");
                    }

                    Camera cam = Camera.main;
                    if (cam == null)
                    {
                        Debug.LogError("[Bootstrap] FAILED: Camera.main is null (no camera tagged MainCamera)");
                        return;
                    }

                    var cameraFollow = cam.GetComponent<CameraFollow>();
                    if (cameraFollow == null)
                        cameraFollow = cam.gameObject.AddComponent<CameraFollow>();

                    Camera sidebarCamera = EnsureSidebarCamera(cam);
                    cameraFollow.GameplayZoomMultiplier = GameplayZoomMultiplier;
                    Camera hotbarCamera = EnsureHotbarCamera(cam);
                    Camera popupOverlayCamera = EnsurePopupOverlayCamera(cam);
                    ConfigureCameraLayers(cam, sidebarCamera, hotbarCamera, popupOverlayCamera);

                    cameraFollow.Player = _player;
                    cameraFollow.CurrentZone = _zone;
                    cameraFollow.SidebarCamera = sidebarCamera;
                    cameraFollow.HotbarCamera = hotbarCamera;
                    cameraFollow.PopupOverlayCamera = popupOverlayCamera;

                    if (ZoneRenderer != null)
                    {
                        ZoneRenderer.SetSidebarCamera(sidebarCamera);
                        ZoneRenderer.SetHotbarCamera(hotbarCamera);
                        ZoneRenderer.SetPopupOverlayCamera(popupOverlayCamera);
                        cameraFollow.ReservedSidebarWidthChars = ZoneRenderer.SidebarWidthChars;
                        cameraFollow.SidebarReferenceZoom = ZoneRenderer.MessageReferenceZoom;
                        cameraFollow.ReservedHotbarHeightRows = GameplayHotbarLayout.GridHeight;
                    }

                    ZoneRenderer?.BindFlatPixelCamera(cameraFollow);
                    cameraFollow.SnapToPlayer();

                    var shakeCamera = cameraFollow;
                    DamageFlashPart.OnPlayerDamaged = amount =>
                    {
                        float intensity = amount >= 5 ? 0.25f : 0.12f;
                        shakeCamera.Shake(intensity, 0.15f);
                    };

                    DamageFlashPart.OnPlayerDealtDamage = amount =>
                    {
                        float intensity = amount >= 5 ? 0.12f : 0.06f;
                        shakeCamera.Shake(intensity, 0.1f);
                    };

                    // GLYPHS-ONLY GATE: Pass 4 / 6 / 7 effect controllers
                    // are gated behind GraphicsPolish.IsEnabled. When the
                    // master flag is false, none of these are added. The
                    // current feature gate is enabled; WorldPresentationSettings
                    // selects the presentation without repurposing that gate.
                    // Also disables the URP Volume post-processing stack
                    // (Pass 1-3 bloom / vignette / color grading / etc.)
                    // by toggling all Volume components in the scene off.
                    if (CavesOfOoo.Presentation.Effects.GraphicsPolish.IsEnabled)
                    {
                        // Pass 4 §4A: HitStopController. CombatSystem reads
                        // HitStopController.Instance to fire hit-stop on
                        // crits/kills. AddComponent fires Awake → sets the
                        // singleton. Idempotent if a previous component
                        // already exists.
                        if (GetComponent<CavesOfOoo.Presentation.Effects.HitStopController>() == null)
                            gameObject.AddComponent<CavesOfOoo.Presentation.Effects.HitStopController>();

                        // Pass 4 §4B: CrtToggleController. F12 toggles the
                        // CRT phosphor Volume overlay on/off.
                        if (GetComponent<CavesOfOoo.Presentation.Effects.CrtToggleController>() == null)
                            gameObject.AddComponent<CavesOfOoo.Presentation.Effects.CrtToggleController>();

                        // Pass 6 §6B: BiomeColorPatcher. Reads active
                        // zone's biome via WorldMap + applies the
                        // BiomePalette to the global Volume's
                        // ColorAdjustments + Vignette overrides.
                        var biomePatcher = GetComponent<CavesOfOoo.Presentation.Rendering.BiomeColorPatcher>();
                        if (biomePatcher == null)
                            biomePatcher = gameObject.AddComponent<CavesOfOoo.Presentation.Rendering.BiomeColorPatcher>();
                        biomePatcher.ZoneManager = _zoneManager;
                        biomePatcher.SetCurrentZone(_zone);

                        // Pass 7 §7B.2: SpriteEnvToggleController.
                        // Backslash key toggles the hybrid sprite
                        // environment (walls/floors/water/doors as
                        // pixel-art sprites instead of CP437 glyphs).
                        var spriteControl = GetComponent<CavesOfOoo.Presentation.Effects.SpriteEnvToggleController>();
                        if (spriteControl == null)
                            spriteControl = gameObject.AddComponent<CavesOfOoo.Presentation.Effects.SpriteEnvToggleController>();
                        spriteControl.Bind(ZoneRenderer);

                        // Round 6 (user call, 2026-08-09): NO VIGNETTE.
                        // The Pass 1-3 volume profile ships a Vignette
                        // override and the biome patcher used to drive
                        // its intensity — the darkened screen corners
                        // read as a smudge over the sprite world.
                        // Deactivate the override on every volume;
                        // writes to an inactive override are no-ops, so
                        // the patcher needs no further guard.
                        foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(
                            FindObjectsInactive.Include, FindObjectsSortMode.None))
                        {
                            if (v.profile != null
                                && v.profile.TryGet<UnityEngine.Rendering.Universal.Vignette>(out var vig))
                                vig.active = false;
                        }
                    }
                    else
                    {
                        // Disable any URP Volumes already in the scene
                        // (Pass 1-3 added bloom + vignette + color grading
                        // overrides on a global Volume). Disabling the
                        // component means the renderer ignores its profile
                        // overrides — pure SDR / no post.
                        foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(
                            FindObjectsInactive.Include, FindObjectsSortMode.None))
                        {
                            v.enabled = false;
                        }
                    }

                    Debug.Log("[Bootstrap] Step 9/9: Wiring input...");
                    var inputHandler = GetComponent<InputHandler>();
                    if (inputHandler == null)
                        inputHandler = gameObject.AddComponent<InputHandler>();
                    inputHandler.PlayerEntity = _player;
                    inputHandler.CurrentZone = _zone;
                    inputHandler.TurnManager = _turnManager;
                    inputHandler.ZoneRenderer = ZoneRenderer;
                    inputHandler.ZoneManager = _zoneManager;
                    inputHandler.WorldMap = _zoneManager.WorldMap;
                    inputHandler.CameraFollow = cameraFollow;
                    inputHandler.EntityFactory = _factory;

                    var worldAudio = GetComponent<WorldAudioRuntime>();
                    if (worldAudio == null) worldAudio = gameObject.AddComponent<WorldAudioRuntime>();
                    worldAudio.Initialize(inputHandler);

                    var screenFade = GetComponent<ScreenFade>();
                    if (screenFade == null)
                        screenFade = gameObject.AddComponent<ScreenFade>();
                    inputHandler.ScreenFade = screenFade;

                    var inventoryUI = GetComponent<InventoryUI>();
                    if (inventoryUI == null)
                        inventoryUI = gameObject.AddComponent<InventoryUI>();
                    if (ZoneRenderer != null)
                        inventoryUI.Tilemap = ZoneRenderer.GetComponent<Tilemap>();
                    inventoryUI.EntityFactory = _factory;
                    inputHandler.InventoryUI = inventoryUI;

                    // Q1 — quest log overlay (KeyCode.Q). Pulls StoryletPart.Current
                    // for state, so it only needs the shared tilemap.
                    var questLogUI = GetComponent<QuestLogUI>();
                    if (questLogUI == null)
                        questLogUI = gameObject.AddComponent<QuestLogUI>();
                    questLogUI.UseLedgerView = true;
                    questLogUI.GameplayCamera = cam;
                    if (ZoneRenderer != null)
                        questLogUI.Tilemap = ZoneRenderer.GetComponent<Tilemap>();
                    inputHandler.QuestLogUI = questLogUI;

                    var pickupUI = GetComponent<PickupUI>();
                    if (pickupUI == null)
                        pickupUI = gameObject.AddComponent<PickupUI>();
                    if (ZoneRenderer != null)
                    {
                        pickupUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        pickupUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    pickupUI.PopupCamera = popupOverlayCamera;
                    pickupUI.UseLedgerView = true;
                    inputHandler.PickupUI = pickupUI;

                    var containerPickerUI = GetComponent<ContainerPickerUI>();
                    if (containerPickerUI == null)
                        containerPickerUI = gameObject.AddComponent<ContainerPickerUI>();
                    if (ZoneRenderer != null)
                    {
                        containerPickerUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        containerPickerUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    containerPickerUI.PopupCamera = popupOverlayCamera;
                    containerPickerUI.UseLedgerView = true;
                    inputHandler.ContainerPickerUI = containerPickerUI;

                    var worldActionMenuUI = GetComponent<WorldActionMenuUI>();
                    if (worldActionMenuUI == null)
                        worldActionMenuUI = gameObject.AddComponent<WorldActionMenuUI>();
                    if (ZoneRenderer != null)
                    {
                        worldActionMenuUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        worldActionMenuUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    worldActionMenuUI.PopupCamera = popupOverlayCamera;
                    worldActionMenuUI.UseLedgerView = true;
                    inputHandler.WorldActionMenuUI = worldActionMenuUI;
                    // DIAG [Phase4d] — confirm wiring took. Remove once verified.
                    UnityEngine.Debug.Log($"[ActionMenu:wire] component={worldActionMenuUI != null} " +
                        $"Tilemap={(worldActionMenuUI.Tilemap != null ? "SET" : "NULL")} " +
                        $"BgTilemap={(worldActionMenuUI.BgTilemap != null ? "SET" : "NULL")} " +
                        $"PopupCamera={(worldActionMenuUI.PopupCamera != null ? "SET" : "NULL")}");

                    var dialogueUI = GetComponent<DialogueUI>();
                    if (dialogueUI == null)
                        dialogueUI = gameObject.AddComponent<DialogueUI>();
                    dialogueUI.UseLedgerView = true;
                    if (ZoneRenderer != null)
                    {
                        dialogueUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        dialogueUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    dialogueUI.PopupCamera = popupOverlayCamera;
                    dialogueUI.GameplayCamera = cam;
                    dialogueUI.WorldPresentation = ZoneRenderer;
                    inputHandler.DialogueUI = dialogueUI;

                    var tradeUI = GetComponent<TradeUI>();
                    if (tradeUI == null)
                        tradeUI = gameObject.AddComponent<TradeUI>();
                    if (ZoneRenderer != null)
                        tradeUI.Tilemap = ZoneRenderer.GetComponent<Tilemap>();
                    inputHandler.TradeUI = tradeUI;

                    var factionUI = GetComponent<FactionUI>();
                    if (factionUI == null)
                        factionUI = gameObject.AddComponent<FactionUI>();
                    factionUI.UseLedgerView = true;
                    factionUI.GameplayCamera = cam;
                    if (ZoneRenderer != null)
                        factionUI.Tilemap = ZoneRenderer.GetComponent<Tilemap>();
                    inputHandler.FactionUI = factionUI;

                    var announcementUI = GetComponent<AnnouncementUI>();
                    if (announcementUI == null)
                        announcementUI = gameObject.AddComponent<AnnouncementUI>();
                    if (ZoneRenderer != null)
                    {
                        announcementUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        announcementUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    announcementUI.PopupCamera = popupOverlayCamera;
                    announcementUI.UseLedgerView = true;
                    announcementUI.WorldPresentation = ZoneRenderer;
                    inputHandler.AnnouncementUI = announcementUI;

                    // Phase 4d — Pause menu (Esc → centered modal with Save/Load).
                    var pauseMenuUI = GetComponent<PauseMenuUI>();
                    if (pauseMenuUI == null)
                        pauseMenuUI = gameObject.AddComponent<PauseMenuUI>();
                    if (ZoneRenderer != null)
                    {
                        pauseMenuUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        pauseMenuUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    pauseMenuUI.PopupCamera = popupOverlayCamera;
                    pauseMenuUI.UseLedgerView = true;
                    inputHandler.PauseMenuUI = pauseMenuUI;

                    // ST.7b — Skills screen (KeyCode.X → centered skill-tree popup).
                    // Same wiring shape as PauseMenuUI: centered FG + BG tilemaps,
                    // popup overlay camera. State-builder is pure-data (ST.7a).
                    var skillsScreenUI = GetComponent<SkillsScreenUI>();
                    if (skillsScreenUI == null)
                        skillsScreenUI = gameObject.AddComponent<SkillsScreenUI>();
                    if (ZoneRenderer != null)
                    {
                        skillsScreenUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        skillsScreenUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    skillsScreenUI.PopupCamera = popupOverlayCamera;
                    inputHandler.SkillsScreenUI = skillsScreenUI;

                    // WSP8.0 — Ability manager (KeyCode.M → centered ability-list
                    // popup). Same wiring shape as the skills screen — both share
                    // the centered popup tilemaps + overlay camera. The state-
                    // builder is pure-data + unit-tested in EditMode.
                    var abilityManagerUI = GetComponent<AbilityManagerUI>();
                    if (abilityManagerUI == null)
                        abilityManagerUI = gameObject.AddComponent<AbilityManagerUI>();
                    if (ZoneRenderer != null)
                    {
                        abilityManagerUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        abilityManagerUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    abilityManagerUI.PopupCamera = popupOverlayCamera;
                    abilityManagerUI.UseLedgerView = true;
                    inputHandler.AbilityManagerUI = abilityManagerUI;

                    // New-game build picker. Same centered-popup wiring as the pause
                    // menu; the controller is owned by InputHandler.
                    var startingBuildMenuUI = GetComponent<StartingBuildMenuUI>();
                    if (startingBuildMenuUI == null)
                        startingBuildMenuUI = gameObject.AddComponent<StartingBuildMenuUI>();
                    if (ZoneRenderer != null)
                    {
                        startingBuildMenuUI.Tilemap = ZoneRenderer.CenteredPopupFgTilemap;
                        startingBuildMenuUI.BgTilemap = ZoneRenderer.CenteredPopupBgTilemap;
                    }
                    startingBuildMenuUI.PopupCamera = popupOverlayCamera;
                    startingBuildMenuUI.UseLedgerView = true;
                    startingBuildMenuUI.Factory = _factory;
                    inputHandler.StartingBuildMenuUI = startingBuildMenuUI;
                });

                void FirstTurn()
                {
                    _turnManager.ProcessUntilPlayerTurn();
                    CropTime.ReconcileZone(_zone, _turnManager.TickCount);
                    KitchenBatchPart.ReconcileZone(_zone);
                    _zoneManager.SettlementManager?.RefreshActiveZonePresentation(_zone);
                }
                if (!waitForChoice) FirstTurn();

                // Fire the after-bootstrap event so scenario runners (and any future
                // post-init hooks) can apply pending state. Wrapped in try/catch so a
                // buggy scenario can't abort startup logging.
                try
                {
                    OnAfterBootstrap?.Invoke(_zone, _factory, _player, _turnManager);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Bootstrap] OnAfterBootstrap handler threw: {ex}");
                }

                SaveGameService.RegisterRuntime(CaptureGameSessionState, ApplyLoadedGame, _gameID);

                // Phase 4c: if a save exists, offer the boot menu so the player
                // can choose between continuing from the save or starting fresh
                // with the world we just generated. No-op when no save exists.
                // ALPHA save-lifeline SM3: point the active game ID at the
                // newest existing save BEFORE asking whether one exists —
                // every boot previously minted a fresh GUID game ID, so
                // every prior save was invisible (SetActiveGameID had zero
                // production callers) and Continue/QuickLoad dead-ended.
                SaveGameService.ResolveActiveGameIDOnBoot();

                var inputHandlerForBoot = GetComponent<InputHandler>();
                bool hasQuickSave = SaveGameService.HasQuickSave();
                string pendingID = _gameID;
                void StartPendingWorld()
                {
                    if (!waitForChoice || _gameID != pendingID) return;
                    waitForChoice = false;
                    PrepareFreshTurns();
                    FirstTurn();
                }
                if (!hasQuickSave || inputHandlerForBoot == null) StartPendingWorld();
                bool buildPickerOpen = false;
                if (inputHandlerForBoot != null)
                {
                    if (_awaitingBuildChoice)
                    {
                        // With a save, the boot menu runs first and its "New game"
                        // opens the picker; without one, ask immediately. Either way
                        // the character is checkpointed only AFTER a build is chosen.
                        inputHandlerForBoot.EnableStartingBuildChoice(waitForChoice ? (Action)StartPendingWorld : null);
                        if (!hasQuickSave)
                            buildPickerOpen = inputHandlerForBoot.BeginStartingBuildSelection();
                    }
                    inputHandlerForBoot.TryActivateBootMenu(hasQuickSave);
                }
                else if (_awaitingBuildChoice)
                {
                    // No input handler means nobody can answer a prompt.
                    StartingBuildService.ApplyClassicFallback(_player, _factory);
                }

                // BETA AUDIT #10 — no autosave existed until the first
                // zone transition: a first-session death in the starting
                // town lost EVERYTHING. Seed one immediately for fresh
                // games (when a save exists, the boot menu handles it —
                // and Continue loads over this harmlessly). When the build
                // picker is open the checkpoint is taken when it closes.
                if (!hasQuickSave && !buildPickerOpen)
                {
                    if (!SaveGameService.BeginNewGame())
                        MessageLog.Add("New game started, but the initial save failed. Press [F5] to retry.");
                }

                // ALPHA onboarding SM1: the game used to open in total
                // silence — the only controls hint was a Debug.Log no
                // player ever sees. Three glanceable lines + the
                // call-to-adventure, in the visible message log.
                CavesOfOoo.Rendering.ControlsReference.PrintBootSummary(MessageLog.Add);
                string expeditionHint = MorrowfastExpedition.ArrivalHint(_zone);
                if (expeditionHint != null) MessageLog.Add(expeditionHint);

                Debug.Log($"[Bootstrap] DONE. Zone has {_zone.EntityCount} entities. WASD/arrows to move.");
            }

            PerformanceDiagnostics.RecordStartupTotal(
                PerformanceDiagnostics.ElapsedMilliseconds(startupStart, Stopwatch.GetTimestamp()));
        }

        private static Camera EnsureSidebarCamera(Camera gameplayCamera)
        {
            if (gameplayCamera == null)
                return null;

            Transform existing = gameplayCamera.transform.parent != null
                ? gameplayCamera.transform.parent.Find("Sidebar Camera")
                : null;
            Camera sidebarCamera = existing != null ? existing.GetComponent<Camera>() : null;
            if (sidebarCamera != null)
                return sidebarCamera;

            var cameraObject = new GameObject("Sidebar Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, gameplayCamera.transform.position.z);
            sidebarCamera = cameraObject.AddComponent<Camera>();
            sidebarCamera.orthographic = true;
            sidebarCamera.depth = gameplayCamera.depth;
            sidebarCamera.nearClipPlane = gameplayCamera.nearClipPlane;
            sidebarCamera.farClipPlane = gameplayCamera.farClipPlane;
            sidebarCamera.backgroundColor = Color.black;
            sidebarCamera.clearFlags = CameraClearFlags.SolidColor;
            return sidebarCamera;
        }

        private static Camera EnsurePopupOverlayCamera(Camera gameplayCamera)
        {
            if (gameplayCamera == null)
                return null;

            Transform existing = gameplayCamera.transform.parent != null
                ? gameplayCamera.transform.parent.Find("Popup Overlay Camera")
                : null;
            Camera popupOverlayCamera = existing != null ? existing.GetComponent<Camera>() : null;
            if (popupOverlayCamera != null)
                return popupOverlayCamera;

            var cameraObject = new GameObject("Popup Overlay Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, gameplayCamera.transform.position.z);
            popupOverlayCamera = cameraObject.AddComponent<Camera>();
            popupOverlayCamera.orthographic = true;
            popupOverlayCamera.depth = gameplayCamera.depth + 1f;
            popupOverlayCamera.nearClipPlane = gameplayCamera.nearClipPlane;
            popupOverlayCamera.farClipPlane = gameplayCamera.farClipPlane;
            popupOverlayCamera.backgroundColor = Color.clear;
            popupOverlayCamera.clearFlags = CameraClearFlags.Depth;
            popupOverlayCamera.enabled = false;
            ConfigurePopupOverlayCameraStack(gameplayCamera, popupOverlayCamera);
            return popupOverlayCamera;
        }

        private static Camera EnsureHotbarCamera(Camera gameplayCamera)
        {
            if (gameplayCamera == null)
                return null;

            Transform existing = gameplayCamera.transform.parent != null
                ? gameplayCamera.transform.parent.Find("Hotbar Camera")
                : null;
            Camera hotbarCamera = existing != null ? existing.GetComponent<Camera>() : null;
            if (hotbarCamera != null)
                return hotbarCamera;

            var cameraObject = new GameObject("Hotbar Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, gameplayCamera.transform.position.z);
            hotbarCamera = cameraObject.AddComponent<Camera>();
            hotbarCamera.orthographic = true;
            hotbarCamera.depth = gameplayCamera.depth;
            hotbarCamera.nearClipPlane = gameplayCamera.nearClipPlane;
            hotbarCamera.farClipPlane = gameplayCamera.farClipPlane;
            hotbarCamera.backgroundColor = Color.black;
            hotbarCamera.clearFlags = CameraClearFlags.SolidColor;
            return hotbarCamera;
        }

        private static void ConfigureCameraLayers(Camera gameplayCamera, Camera sidebarCamera, Camera hotbarCamera, Camera popupOverlayCamera)
        {
            if (gameplayCamera != null)
                gameplayCamera.cullingMask = GameplayRenderLayers.GameplayCameraMask;

            if (sidebarCamera != null)
                sidebarCamera.cullingMask = GameplayRenderLayers.SidebarMask;

            if (hotbarCamera != null)
                hotbarCamera.cullingMask = GameplayRenderLayers.HotbarMask;

            if (popupOverlayCamera != null)
            {
                popupOverlayCamera.cullingMask = GameplayRenderLayers.PopupOverlayMask;
                ConfigurePopupOverlayCameraStack(gameplayCamera, popupOverlayCamera);
            }
        }

        private static void ConfigurePopupOverlayCameraStack(Camera gameplayCamera, Camera popupOverlayCamera)
        {
            if (gameplayCamera == null || popupOverlayCamera == null)
                return;

            var gameplayCameraData = gameplayCamera.GetUniversalAdditionalCameraData();
            var popupCameraData = popupOverlayCamera.GetUniversalAdditionalCameraData();
            if (gameplayCameraData != null)
                gameplayCameraData.renderType = CameraRenderType.Base;

            if (popupCameraData != null)
            {
                popupCameraData.renderType = CameraRenderType.Overlay;
            }

            if (gameplayCameraData == null)
                return;

            var stack = gameplayCameraData.cameraStack;
            if (stack == null)
                return;

            if (!stack.Contains(popupOverlayCamera))
                stack.Add(popupOverlayCamera);
        }

        private GameSessionState CaptureGameSessionState()
        {
            return GameSessionState.Capture(
                _gameID,
                Application.version,
                _zoneManager,
                _turnManager,
                _player,
                selectedHotbarSlot: GetComponent<InputHandler>()?.CaptureHotbarSelection() ?? -1,
                world: _world);
        }

        public void ApplyLoadedGame(GameSessionState state)
        {
            if (state == null)
                return;

            _gameID = string.IsNullOrEmpty(state.GameID) ? _gameID : state.GameID;
            _zoneManager = state.ZoneManager;
            _turnManager = state.TurnManager;
            _player = state.Player;
            _world = state.World;
            NarrativeStatePart.Current = _world?.GetPart<NarrativeStatePart>();
            TurnManager.World = _world;
            // W2 mid-review: a pre-death exposure streak must not carry
            // into the loaded game.
            BeatingGlareSystem.Reset();
            // W2 close-out (Q1 symmetry with the restart seam above,
            // which has had this since W0.1): the hour-band diff must
            // re-prime against the LOADED clock, or the first turn
            // announces a band transition the player never lived
            // through. Contract pinned by WorldClockTests
            // (ResetForTests_ClearsPriming / FirstObservation_Primes).
            WorldClock.Reset();

            // Re-attach StoryletPart on the loaded world entity. If the save
            // graph contained one (v3+), re-bind Current to it; otherwise
            // attach a fresh one (defensive — required if a v3 save somehow
            // omits the part). Re-register on the loaded NarrativeStatePart's
            // reactor list because reactor registration is runtime-only and
            // does not survive serialization.
            Storylets.StoryletPart.Current = _world?.GetPart<Storylets.StoryletPart>();
            if (_world != null && Storylets.StoryletPart.Current == null)
            {
                Storylets.StoryletPart.Current = new Storylets.StoryletPart();
                _world.AddPart(Storylets.StoryletPart.Current);
            }
            // QS.7 fix: re-bind LocalPlayer on load (matches fresh-boot
            // path above; needed for tick-dispatch player-state predicates).
            Storylets.StoryletPart.LocalPlayer = _player;
            if (NarrativeStatePart.Current != null && Storylets.StoryletPart.Current != null)
                NarrativeStatePart.Current.RegisterReactor(Storylets.StoryletPart.Current);
            _zone = _zoneManager?.ActiveZone;

            ConversationActions.Factory = _factory;
            MaterialReactionResolver.Factory = _factory;
            CorpsePart.Factory = _factory;
            LoadoutPart.Factory = _factory;
            LootDropSystem.Factory = _factory;
            ContainerPlacementService.Factory = _factory;
            TraderPart.Factory = _factory;
            DestructionSystem.EntityFactoryRef = _factory;
            Skills.Cryomancy_GlacialWall.Factory = _factory;
            LayRuneGoal.Factory = _factory;
            PricklebrowNestPart.Factory = _factory;
            AlchemyStillPart.Factory = _factory;
            ForgePart.Factory = _factory;
            SeedPart.Factory = _factory;
            CropSystem.Factory = _factory;

            // Defensive re-attach for saves that predate the crop system
            // (StoryletPart's exact pattern above): a pre-feature save's
            // world entity has no CropSystemPart, so crops planted after
            // loading such a save would never tick.
            if (_world != null && _world.GetPart<CropSystemPart>() == null)
                _world.AddPart(new CropSystemPart());

            // SM7c (farming audit F4): pre-farming saves have NO source of
            // seeds or the grimoire anywhere in the game — without this,
            // farming stays permanently inaccessible on persistent
            // characters. One-shot: FarmingAccessGrant's property pin +
            // already-owns checks keep post-feature saves from ever
            // double-granting.
            if (FarmingAccessGrant.ShouldGrantOnLoad(_player))
            {
                GivePlayerFarmingStarterKit();
                EnsureFarmPlotAtSpawn();
            }
            FarmingAccessGrant.MarkGranted(_player);
            RecipeBookPart.GrantStarter(_player, _factory);

            ConversationManager.EndConversation();

            if (_zoneManager != null)
                _zoneManager.SetTurnProvider(() => _turnManager != null ? _turnManager.TickCount : 0);
            MessageLog.TickProvider = () => _turnManager != null ? _turnManager.TickCount : 0;

            // All saved graphs and the clock are now hydrated. Legacy plants start
            // here; inactive stamped crops wait for actual arrival, never a query.
            if (_zoneManager != null && _turnManager != null)
                foreach (var savedZone in _zoneManager.CachedZones.Values)
                    CropTime.InitializeLegacyZone(savedZone, _turnManager.TickCount);
            RewireLoadedBrains();
            CavesOfOoo.Concerns.ConcernWorld.RestoreWaitingGuests(_player, _zone, _turnManager);
            PlaceConsequences.RefreshArrivalIdentities(_zone);
            WorldTravellers.RestoreMiddayShade(_player, _zone);
            SlipEastLighting.Install(_zoneManager, _zone);
            WirePresentationForLoadedGame();
            GetComponent<InputHandler>()?.RestoreHotbarSelection(state.SelectedHotbarSlot);

            SettlementRuntime.ReconcileActiveStructurePatches(_zone, _turnManager);
            if (_turnManager != null && !_turnManager.WaitingForInput)
                _turnManager.ProcessUntilPlayerTurn();

            if (_turnManager != null) CropTime.ReconcileZone(_zone, _turnManager.TickCount);
            if (_turnManager != null) PeatShelfPart.Reconcile(_zone, _turnManager.TickCount);
            if (_turnManager != null) FirmMirePart.Reconcile(_zone, _turnManager.TickCount);
            KitchenBatchPart.ReconcileZone(_zone);
            if (_zoneManager?.SettlementManager != null)
                _zoneManager.SettlementManager.RefreshActiveZonePresentation(_zone);

            SaveGameService.RegisterRuntime(CaptureGameSessionState, ApplyLoadedGame);
        }

        private void RewireLoadedBrains()
        {
            if (_zoneManager == null)
                return;

            foreach (var kvp in _zoneManager.CachedZones)
            {
                Zone zone = kvp.Value;
                foreach (Entity entity in zone.GetAllEntities())
                {
                    var brain = entity.GetPart<BrainPart>();
                    if (brain != null)
                        brain.CurrentZone = zone;
                }
            }
        }

        private void WirePresentationForLoadedGame()
        {
            // Cold-eye 🔴 — stair travel is plain MonoBehaviour state
            // (_stairPath / _stairStep), and nothing cleared it on a
            // load. A save taken mid-walk came back still walking: the
            // remembered path replayed step-for-step through whatever
            // zone the load restored, marching the player through a
            // room that had never been on the route.
            var travelHandler = GetComponent<InputHandler>();
            if (travelHandler != null)
                travelHandler.CancelStairTravel(null);

            // Continue preserves the current session view; do not reload preferences.
            BindWorldPresentation(_zone, _player);

            Camera cam = Camera.main;
            CameraFollow cameraFollow = null;
            if (cam != null)
            {
                cameraFollow = cam.GetComponent<CameraFollow>();
                if (cameraFollow == null)
                    cameraFollow = cam.gameObject.AddComponent<CameraFollow>();

                cameraFollow.Player = _player;
                cameraFollow.CurrentZone = _zone;
                cameraFollow.GameplayZoomMultiplier = GameplayZoomMultiplier;
                ZoneRenderer?.BindFlatPixelCamera(cameraFollow);
                cameraFollow.SnapToPlayer();
            }

            var inputHandler = GetComponent<InputHandler>();
            if (inputHandler != null)
            {
                inputHandler.PlayerEntity = _player;
                inputHandler.CurrentZone = _zone;
                inputHandler.TurnManager = _turnManager;
                inputHandler.ZoneRenderer = ZoneRenderer;
                inputHandler.ZoneManager = _zoneManager;
                inputHandler.WorldMap = _zoneManager?.WorldMap;
                inputHandler.CameraFollow = cameraFollow;
                inputHandler.EntityFactory = _factory;
            }
        }

        /// <summary>
        /// Start the player with full V1 tinkering access:
        /// all known recipes plus 5 units of every bit type.
        /// </summary>
        private void InitializePlayerStartingTinkering()
        {
            if (_player == null)
                return;

            var bitLocker = _player.GetPart<BitLockerPart>();
            if (bitLocker == null)
            {
                _player.AddPart(new BitLockerPart());
                bitLocker = _player.GetPart<BitLockerPart>();
            }

            if (bitLocker == null)
            {
                Debug.LogWarning("[Bootstrap/Tinkering] Failed to initialize BitLockerPart on player.");
                return;
            }

            TinkerRecipeRegistry.EnsureInitialized();

            int learnedNow = 0;
            foreach (var recipe in TinkerRecipeRegistry.GetAllRecipes())
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.ID))
                    continue;

                if (bitLocker.KnowsRecipe(recipe.ID))
                    continue;

                bitLocker.LearnRecipe(recipe.ID);
                learnedNow++;
            }

            const int startingAmountPerBit = 5;
            bitLocker.AddBits(BuildUniformBitGrant(startingAmountPerBit));

            Debug.Log(
                "[Bootstrap/Tinkering] " +
                $"Learned {learnedNow} recipe(s), total known: {bitLocker.GetKnownRecipes().Count}. " +
                $"Granted {startingAmountPerBit} of each bit type.");
        }

        /// <summary>
        /// M3-L3: grant the crafting starter kit — every reagent + weapon
        /// component (stacked ×2) — so the spawn-area still and forge are
        /// usable from turn one. Catalog + grant logic live in
        /// CraftingStarterKit (unit-tested); this is just the bootstrap call.
        /// </summary>
        private void GivePlayerCraftingStarterKit()
        {
            int granted = CraftingStarterKit.GrantAll(_player, _factory);
            Debug.Log($"[Bootstrap/Crafting] Granted {granted} starter ingredient stack(s) to the player.");
        }

        /// <summary>
        /// Guarantee plantable ground near the spawn point — the seeds
        /// in the farming kit are useless in biomes that don't generate
        /// Grass (Ruins/stone starts). Runs AFTER PlacePlayerInOpenCell
        /// so the plot hugs the player's final position. Conservative:
        /// no-ops in grassy biomes; never paves interiors, walls, water,
        /// or special terrain (see FarmPlotSeeder's contract).
        /// </summary>
        private void EnsureFarmPlotAtSpawn()
        {
            if (_player == null || _zone == null || _factory == null)
                return;
            var pos = _zone.GetEntityPosition(_player);
            if (pos.x < 0)
                return;
            int plantable = FarmPlotSeeder.EnsurePlantablePlot(_zone, pos.x, pos.y, _factory);
            if (plantable < FarmPlotSeeder.MIN_PLANTABLE_CELLS)
                Debug.LogWarning($"[Bootstrap/Farming] Plot guarantee NOT met: {plantable}/{FarmPlotSeeder.MIN_PLANTABLE_CELLS} plantable cells near spawn (see crop/FarmPlotSeedingFailed diag).");
            else
                Debug.Log($"[Bootstrap/Farming] Plantable cells near spawn: {plantable}.");
        }

        /// <summary>
        /// Farming starter kit: the Watering Grimoire plus a handful of
        /// seeds, so the crop loop (plant → conjure rain → grow →
        /// harvest) is player-exercisable from turn one. Mirrors the
        /// tonic-grant shape. See Docs/CROPS-WATERING-GRIMOIRE.md.
        /// </summary>
        /// <summary>
        /// One elemental primer per school at character start — see
        /// <see cref="StartingSpellKit"/> for why these four.
        ///
        /// <para>Granted on BOTH the dev and new-game paths, unlike the
        /// crafting kit: the status system's central idea is that two
        /// statuses beat one, and a player who starts with one element
        /// cannot find that out.</para>
        /// </summary>
        private void GivePlayerStartingSpells()
        {
            if (_player == null) return;

            if (_player.GetPart<SkillsPart>() == null)
            {
                Debug.LogWarning("[Bootstrap/Spells] Player has no SkillsPart; starting spells skipped.");
                return;
            }

            int granted = StartingSpellKit.GrantAll(_player);
            Debug.Log($"[Bootstrap] Starting spells granted ({granted} of "
                + $"{StartingSpellKit.SpellClasses.Length}).");
        }

        private void GivePlayerFarmingStarterKit()
        {
            if (_player == null || _factory == null)
                return;

            var inventory = _player.GetPart<InventoryPart>();
            if (inventory == null)
            {
                Debug.LogWarning("[Bootstrap/Farming] Player has no InventoryPart; farming kit skipped.");
                return;
            }

            int granted = 0;
            string[] kit = { "WateringGrimoire", "CandyCarrotSeed", "EmberwheatSeed" };
            int[] counts = { 1, 4, 2 };
            for (int i = 0; i < kit.Length; i++)
            {
                var item = _factory.CreateEntity(kit[i]);
                if (item == null)
                {
                    Debug.LogWarning($"[Bootstrap/Farming] Failed to create '{kit[i]}'.");
                    continue;
                }
                var stacker = item.GetPart<StackerPart>();
                if (stacker != null && counts[i] > 1)
                    stacker.StackCount = counts[i];
                if (inventory.AddObject(item))
                    granted++;
            }
            // Pin the grant so the SM7c load path never re-grants this
            // character (the pin rides the save via entity Properties).
            FarmingAccessGrant.MarkGranted(_player);
            Debug.Log($"[Bootstrap/Farming] Granted {granted} farming kit item stack(s) to the player.");
        }

        private void GivePlayerStartingTonics()
        {
            if (_player == null || _factory == null)
                return;

            var inventory = _player.GetPart<InventoryPart>();
            if (inventory == null)
            {
                Debug.LogWarning("[Bootstrap/Tonics] Player has no InventoryPart; starting tonic grant skipped.");
                return;
            }

            int granted = 0;
            for (int i = 0; i < StartingTonicBlueprints.Length; i++)
            {
                string blueprint = StartingTonicBlueprints[i];
                var tonic = _factory.CreateEntity(blueprint);
                if (tonic == null)
                {
                    Debug.LogWarning($"[Bootstrap/Tonics] Failed to create starting tonic '{blueprint}'.");
                    continue;
                }

                if (!inventory.AddObject(tonic))
                {
                    Debug.LogWarning($"[Bootstrap/Tonics] Failed to add starting tonic '{blueprint}' to player inventory.");
                    continue;
                }

                granted++;
            }

            Debug.Log($"[Bootstrap/Tonics] Granted {granted} starting tonic(s) to the player.");
        }

        private static string BuildUniformBitGrant(int amountPerBit)
        {
            if (amountPerBit <= 0 || StartingBitTypes.Length == 0)
                return string.Empty;

            var builder = new StringBuilder(StartingBitTypes.Length * amountPerBit);
            for (int i = 0; i < amountPerBit; i++)
            {
                for (int j = 0; j < StartingBitTypes.Length; j++)
                    builder.Append(StartingBitTypes[j]);
            }

            return builder.ToString();
        }

        private void LogAsciiBlueprintValidation()
        {
            if (_factory == null)
                return;

            var issues = _factory.ValidateAsciiWorldBlueprints();
            if (issues.Count == 0)
            {
                Debug.Log("[Bootstrap/ASCII] Blueprint render validation passed.");
                return;
            }

            Debug.LogWarning($"[Bootstrap/ASCII] Found {issues.Count} world render metadata issue(s).");
            for (int i = 0; i < issues.Count; i++)
                Debug.LogWarning($"[Bootstrap/ASCII] {issues[i]}");
        }

        private void LogHandlingBlueprintValidation()
        {
            if (_factory == null)
                return;

            var issues = _factory.ValidateHandlingBlueprints();
            if (issues.Count == 0)
            {
                Debug.Log("[Bootstrap/Handling] Blueprint handling validation passed.");
                return;
            }

            Debug.LogWarning($"[Bootstrap/Handling] Found {issues.Count} handling metadata issue(s).");
            for (int i = 0; i < issues.Count; i++)
                Debug.LogWarning($"[Bootstrap/Handling] {issues[i]}");
        }

        /// <summary>
        /// Debug: spawn a weapon next to the player so equipment-drop-on-dismember can be tested.
        /// </summary>
        private void SpawnDebugWeaponNearPlayer()
        {
            var pos = _zone.GetEntityPosition(_player);
            if (pos.x < 0) return;

            // Try adjacent cells for open spots
            int[] dx = { 1, -1, 0, 0, 1, -1, 1, -1 };
            int[] dy = { 0, 0, 1, -1, 1, -1, -1, 1 };

            // Spawn dagger on the first open cell
            int spotsUsed = 0;
            for (int i = 0; i < dx.Length && spotsUsed < 2; i++)
            {
                int nx = pos.x + dx[i];
                int ny = pos.y + dy[i];
                if (!_zone.InBounds(nx, ny)) continue;
                var cell = _zone.GetCell(nx, ny);
                if (cell == null || !cell.IsPassable()) continue;

                if (spotsUsed == 0)
                {
                    var dagger = _factory.CreateEntity("Dagger");
                    if (dagger != null)
                    {
                        _zone.AddEntity(dagger, nx, ny);
                        Debug.Log($"[Bootstrap] Debug: Spawned {dagger.GetDisplayName()} at ({nx},{ny}) near player");
                    }
                }
                else
                {
                    string[] twoHanders = { "Battleaxe", "Greatsword", "Warhammer" };
                    string pick = twoHanders[UnityEngine.Random.Range(0, twoHanders.Length)];
                    var weapon = _factory.CreateEntity(pick);
                    if (weapon != null)
                    {
                        _zone.AddEntity(weapon, nx, ny);
                        Debug.Log($"[Bootstrap] Debug: Spawned {weapon.GetDisplayName()} at ({nx},{ny}) near player");
                    }
                }
                spotsUsed++;
            }
        }

        /// <summary>
        /// Debug: spawn a friendly NPC near the player for dialogue testing.
        /// </summary>
        private void SpawnDebugNPCNearPlayer()
        {
            var pos = _zone.GetEntityPosition(_player);
            if (pos.x < 0) return;

            // Find an open adjacent cell (try 2 cells away so it's not blocked by weapons)
            int[] offsets = { 2, -2, 3, -3 };
            for (int i = 0; i < offsets.Length; i++)
            {
                int nx = pos.x + offsets[i];
                int ny = pos.y;
                if (!_zone.InBounds(nx, ny)) continue;
                var cell = _zone.GetCell(nx, ny);
                if (cell == null || !cell.IsPassable()) continue;

                var elder = _factory.CreateEntity("Elder");
                if (elder != null)
                {
                    _zone.AddEntity(elder, nx, ny);

                    // Give elder trade inventory and currency
                    TradeSystem.SetDrams(elder, 200);
                    var elderInv = elder.GetPart<InventoryPart>();
                    if (elderInv != null)
                    {
                        var tonic = _factory.CreateEntity("HealingTonic");
                        if (tonic != null) elderInv.AddObject(tonic);
                        var dagger = _factory.CreateEntity("Dagger");
                        if (dagger != null) elderInv.AddObject(dagger);
                        var armor = _factory.CreateEntity("LeatherArmor");
                        if (armor != null) elderInv.AddObject(armor);
                    }

                    Debug.Log($"[Bootstrap] Debug: Spawned {elder.GetDisplayName()} at ({nx},{ny}) near player");
                }
                return;
            }
        }

        /// <summary>
        /// Create the ordinary Spread candidate or the scene's explicit fresh
        /// destination. Actual safe placement can fall through candidates later.
        /// Loading a saved graph uses ApplyLoadedGame, outside this selection.
        /// </summary>
        private bool GenerateStartingZone()
        {
            _zoneManager = new OverworldZoneManager(_factory, NativeAuditBootstrapSettings.ResolveSeed());
            _zone = null;
            // The scene's own destination wins. Otherwise a pending scenario may ask for ordinary wild ground (nothing asks in a normal game, so the default policy is untouched).
            _freshStartZoneId = FreshGameStart.ResolveStartZone(FreshGameZoneID, CavesOfOoo.Scenarios.ScenarioRunner.PendingScenario != null, CavesOfOoo.Scenarios.ScenarioRunner.PendingWildStart, _zoneManager, CavesOfOoo.Scenarios.ScenarioRunner.PendingWildBiome, CavesOfOoo.Scenarios.ScenarioRunner.PendingWildDepth,CavesOfOoo.Scenarios.ScenarioRunner.PendingStartZoneID);
            foreach (string id in FreshGameStart.CandidateZoneIds(_zoneManager, _freshStartZoneId))
            {
                var candidate = _zoneManager.GetZone(id);
                if (candidate == null || !string.Equals(candidate.ZoneID, id, StringComparison.Ordinal))
                    continue;
                _zone = candidate;
                break;
            }
            if (_zone == null)
            {
                Debug.LogError("[Bootstrap] FAILED: No configured fresh-game zone generated successfully");
                return false;
            }

            _zoneManager.SetActiveZone(_zone);
            if (MorrowfastSceneRuntime.IsActive(_zone)
                && MorrowfastStartingGarden.Ensure(_zone) != FarmPlotSeeder.MIN_PLANTABLE_CELLS)
            {
                Debug.LogError("[Bootstrap] FAILED: Morrowfast's starter garden could not be prepared");
                return false;
            }

            Debug.Log($"[Bootstrap] Zone generated: {_zone.EntityCount} entities");
            return true;
        }

        /// <summary>
        /// Only an unplaced living character may select a new start. Preserve
        /// explicit scenario destinations; the empty setting can fall through
        /// unsafe/generated failures to another actual Spread chunk. Refusal
        /// aborts startup before turn, render and save registration.
        /// </summary>
        private bool PlacePlayerInOpenCell()
        {
            if (!FreshGameStart.TryPlace(_zoneManager, _player, _freshStartZoneId ?? FreshGameZoneID, out var placedZone))
            {
                // A scenario's wild start that cannot place the player falls back to the ordinary start instead of failing the whole launch.
                if (string.IsNullOrWhiteSpace(FreshGameZoneID) && !string.IsNullOrWhiteSpace(_freshStartZoneId)
                    && FreshGameStart.TryPlace(_zoneManager, _player, "", out placedZone))
                    Debug.LogWarning("[Bootstrap] The scenario's wild start zone could not place the player; started at the ordinary Spread start instead.");
                else
                    return false;
            }
            _zone = placedZone;
            _zoneManager.SetActiveZone(_zone);
            return true;
        }

        /// <summary>
        /// Register all creatures in the zone with the turn manager.
        /// </summary>
        private void RegisterCreaturesForTurns()
        {
            var creatures = _zone.GetEntitiesWithTag("Creature");
            foreach (var creature in creatures)
            {
                _turnManager.AddEntity(creature);

                // Wire BrainPart with zone and RNG so AI can function
                var brain = creature.GetPart<BrainPart>();
                if (brain != null)
                {
                    brain.CurrentZone = _zone;
                    if (!creature.HasPart<JourneyPart>()) brain.Rng = new System.Random();

                    // Set starting cell eagerly so it's available before first turn
                    var pos = _zone.GetEntityPosition(creature);
                    if (pos.x >= 0 && !creature.HasPart<JourneyPart>())
                    {
                        brain.StartingCellX = pos.x;
                        brain.StartingCellY = pos.y;
                    }
                }
            }
            Debug.Log($"GameBootstrap: Registered {creatures.Count} creatures for turns");
        }
    }
}

using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using CavesOfOoo.Presentation.Effects;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// MonoBehaviour that converts player key presses into game commands.
    /// Supports WASD, arrow keys, numpad (8-directional), H/J/K/Y/U/B/N movement,
    /// L for Look (with full vi cursor directions inside Look),
    /// item pickup (G/comma), ability activation (1-9 + direction/immediate cast),
    /// F12 (toggle player invincibility), plus DevMode debug keys:
    /// F7 (dump body parts), F8 (dismember limb), F9 (craft), P (cycle well state).
    /// This is the input boundary — the only place Unity input touches the simulation.
    /// </summary>
    public partial class InputHandler : MonoBehaviour
    {
        /// <summary>
        /// The player entity to move.
        /// </summary>
        public Entity PlayerEntity { get; set; }

        /// <summary>
        /// The zone the player is in.
        /// </summary>
        public Zone CurrentZone { get; set; }

        /// <summary>
        /// The turn manager to report actions to.
        /// </summary>
        public TurnManager TurnManager { get; set; }

        /// <summary>
        /// The renderer to refresh after movement.
        /// </summary>
        public ZoneRenderer ZoneRenderer
        {
            get => _zoneRenderer;
            set
            {
                _zoneRenderer = value;
                BindWorldPresentationMenu();
            }
        }
        private ZoneRenderer _zoneRenderer;

        private void BindWorldPresentationMenu()
        {
            _pauseMenuController.WorldPresentationChanged = _zoneRenderer != null
                ? ApplyMenuWorldPresentation : (Action)null;
        }

        private void ApplyMenuWorldPresentation()
        {
            // A destroyed owner must not leave behind a callback that saves a
            // preference even though nothing could apply it.
            if (_zoneRenderer == null)
                throw new InvalidOperationException("The world presentation owner is no longer available.");
            _zoneRenderer.ApplyWorldPresentation(WorldPresentationSettings.Mode,
                WorldPresentationSettings.LegacySpritesEnabled);
        }

        /// <summary>
        /// The zone manager for zone transitions.
        /// </summary>
        public ZoneManager ZoneManager { get; set; }

        /// <summary>
        /// The world map for zone adjacency lookups.
        /// </summary>
        public WorldMap WorldMap { get; set; }

        /// <summary>
        /// Camera follow component to update on zone transitions.
        /// </summary>
        public CameraFollow CameraFollow { get; set; }

        /// <summary>
        /// Minimum time between moves (seconds) to prevent too-fast input.
        /// </summary>
        public float MoveRepeatDelay = 0.12f;

        /// <summary>
        /// Minimum time between auto-repeating wait-turn ticks while the
        /// period/numpad-5 key is HELD. Default 0.1s → 10 turns per second.
        /// Independent of (and therefore can be faster than) the upstream
        /// <see cref="MoveRepeatDelay"/>; the wait-hold branch lives ABOVE
        /// the rate-limit gate in Update() so setting this below 0.12f
        /// actually delivers the promised rate.
        /// </summary>
        public float WaitHoldDelay = 0.1f;

        private float _lastMoveTime;
        private readonly List<KeyCode> _heldInteractionKeys = new List<KeyCode>();
        // A menu shortcut such as S (sleep) must be released before the
        // same held key can become ordinary movement after the menu closes.
        private KeyCode _worldActionKeyToRelease = KeyCode.None;
        private float _fxWaitStartedAt;
        // Initialized to large-negative so the first tap of `.` fires
        // instantly (Time.time - (-999) always exceeds WaitHoldDelay).
        private float _lastWaitTime = -999f;
        private System.Random _combatRng = new System.Random();
        private const int FullscreenUiGridWidth = 80;
        private const int FullscreenUiGridHeight = 45;

        // Phase 4: save/load hotkeys (F5 = QuickSave, F6 = QuickLoad).
        // Pure-logic controller is unit-tested in SaveLoadInputControllerTests;
        // this field + its two adapters are the thin Unity glue.
        private readonly SaveLoadInputController _saveLoadInputController = new SaveLoadInputController();
        private static readonly UnityInputProbeAdapter _saveLoadInputProbe = new UnityInputProbeAdapter();
        private static readonly IInputProbe _bootGamepadProbe = new GamepadChoiceInputProbe(_saveLoadInputProbe, KeyCode.C, KeyCode.N);
        private static readonly IInputProbe _deathGamepadProbe = new GamepadChoiceInputProbe(_saveLoadInputProbe, KeyCode.L, KeyCode.R);
        private static readonly SaveGameServiceAdapter _saveLoadService = new SaveGameServiceAdapter();

        // Phase 4b: death-screen modal. Polled HP-based activation rather
        // than event-subscription so we don't need a Part on the player
        // (which would also get serialized into saves — wrong concern).
        private readonly DeathScreenController _deathScreenController = new DeathScreenController();
        private static readonly SceneRestarterAdapter _deathScreenRestarter = new SceneRestarterAdapter();

        // Phase 4c: boot-menu modal. Activated at end of GameBootstrap.DoStart()
        // via TryActivateBootMenu() iff a save exists; player chooses Continue
        // (load save) or New Game (dismiss menu, keep current bootstrap state).
        private readonly BootMenuController _bootMenuController = new BootMenuController();

        /// <summary>
        /// Input state machine for ability targeting.
        /// Normal: standard movement/action input.
        /// AwaitingDirection: waiting for a directional key to target an ability.
        /// </summary>
        private enum InputState
        {
            Normal,
            LookMode,
            ThrowTargeting,
            ThrowPopupOpen,
            AwaitingDirection,
            AwaitingRitePreviewDirection,
            WaitingForFxResolution,
            InventoryOpen,
            PickupOpen,
            ContainerPickerOpen,
            AwaitingTalkDirection,
            DialogueOpen,
            TradeOpen,
            AwaitingAttackConfirm,
            FactionOpen,
            AnnouncementOpen,
            WorldActionMenuOpen,  // Phase 4d — look-mode click/Enter on a cell opens this
            SkillsScreenOpen,     // ST.7b — KeyCode.X opens the skills/powers tree popup
            AbilityManagerOpen,   // WSP8.0 — KeyCode.M opens the ability manager modal
            ControllerMenu,
            ControllerDirection,
            RouteNameOpen,
            QuestLogOpen,         // Q1 — KeyCode.Q opens the quest log overlay
            LogHistoryOpen
        }
        private InputState _inputState = InputState.Normal;

        /// <summary>
        /// Where the world-action-menu chain (menu itself, "what's here"
        /// picker, crafting-station reopen loops) should land once it fully
        /// closes. Set ONLY at the chain's two true entry points —
        /// <see cref="OpenWorldActionMenuOrThrow"/> (look-mode Enter/click →
        /// LookMode) and <see cref="HandleAwaitingTalkDirection"/> (the 'c'
        /// interact key → Normal) — and read everywhere inside the chain
        /// instead of hardcoding LookMode.
        ///
        /// <para>Before this field existed every closing branch in
        /// <c>HandleWorldActionMenuInput</c>/<c>ExecuteWorldActionSelection</c>
        /// hardcoded <c>InputState.LookMode</c>, which is correct for the
        /// cursor entry but not for 'c': that key never calls
        /// <c>EnterLookMode</c> (no world cursor is activated), so landing in
        /// LookMode put the player one Escape away from Normal rather than
        /// zero — the "need two Escapes to move again" bug.</para>
        /// </summary>
        private InputState _worldActionMenuReturnState = InputState.LookMode;

        // State we should return to when the announcement queue drains.
        // Captured at the moment the FIRST announcement in a burst opens so
        // that chained Opens (popup N → popup N+1) don't overwrite it. If an
        // announcement fires while the player has the inventory open, we
        // restore InventoryOpen — not Normal — and put the UI camera back
        // where it was instead of snapping to the world.
        private InputState _stateBeforeAnnouncement = InputState.Normal;
        private ActivatedAbility _pendingAbility;
        private System.Guid _previewRiteId;
        private Entity _abilityReaderActor;
        private Zone _ritePreviewZone;
        private Entity _pendingAttackTarget;
        private EmergencyDousingActions.DrenchIntent _drenchAttack;
        private int _selectedHotbarSlot = -1;
        private readonly WorldCursorState _worldCursorState = new WorldCursorState();
        private Vector3 _lastLookMousePosition;
        private ThrowTargetState _pendingThrowTarget;
        private ThrowPopupState _throwPopup;

        private enum ThrowOriginKind
        {
            Inventory,
            LookWorld,
            Skill,
            ControllerQuick
        }

        private enum ThrowPopupKind
        {
            SourcePicker,
            ActionPicker,
            SkillPicker
        }

        private sealed class ThrowTargetState
        {
            public Entity Launcher;
            public Entity Item;
            public ThrowOriginKind Origin;
            public string PreviewItemName;
            public int SourceTileX;
            public int SourceTileY;
            public ThrowMode Mode;
            public ThrowIntent Intent;
            public bool GroundAim,Focused;
            // UI continuation only; gameplay preparation remains authoritative.
            public Entity PreparedTarget;
            public int PreparationSerial;
        }

        private sealed class ThrowPopupState
        {
            public ThrowPopupKind Kind;
            public string Title;
            public List<ThrowPopupOption> Options = new List<ThrowPopupOption>();
            public int CursorIndex;
            public int ScrollOffset;
            public int SourceTileX;
            public int SourceTileY;
            public Entity SelectedItem;
            public ThrowSelectionRequest SkillSelection;
            public Entity Launcher;
        }

        private sealed class ThrowPopupOption
        {
            public string Label;
            public Entity Item;
        }

        /// <summary>
        /// The dialogue UI component. Set by GameBootstrap.
        /// </summary>
        public DialogueUI DialogueUI { get; set; }

        /// <summary>
        /// The trade UI component. Set by GameBootstrap.
        /// </summary>
        public TradeUI TradeUI { get; set; }

        /// <summary>
        /// The inventory UI component. Set by GameBootstrap.
        /// </summary>
        public InventoryUI InventoryUI { get; set; }

        /// <summary>Q1 — the quest log overlay (opened by 'q').</summary>
        public QuestLogUI QuestLogUI { get; set; }

        /// <summary>
        /// The pickup UI component. Set by GameBootstrap.
        /// </summary>
        public PickupUI PickupUI { get; set; }

        /// <summary>
        /// The container picker UI component. Set by GameBootstrap.
        /// </summary>
        public ContainerPickerUI ContainerPickerUI { get; set; }

        /// <summary>
        /// The faction standings UI component. Set by GameBootstrap.
        /// </summary>
        public FactionUI FactionUI { get; set; }

        public AnnouncementUI AnnouncementUI { get; set; }

        /// <summary>
        /// World-action menu popup (Phase 4d). Opens when the player clicks
        /// or presses Enter on a cell in look mode. Lists actions (Examine,
        /// Open, Chat, etc.) gathered from the target entity's parts.
        /// Set by GameBootstrap.
        /// </summary>
        public WorldActionMenuUI WorldActionMenuUI { get; set; }

        /// <summary>
        /// Entity factory used by debug crafting flows.
        /// </summary>
        public EntityFactory EntityFactory { get; set; }
        public ScreenFade ScreenFade { get; set; }

        /// <summary>
        /// Phase 4d — pause menu UI (Esc → centered modal). Wired by
        /// <c>GameBootstrap</c>. The controller is owned here; the UI
        /// borrows it via <see cref="PauseMenuUI.Controller"/>.
        /// </summary>
        public PauseMenuUI PauseMenuUI
        {
            get => _pauseMenuUI;
            set
            {
                _pauseMenuUI = value;
                BindWorldPresentationMenu();
                if (_pauseMenuUI != null)
                {
                    _pauseMenuUI.Controller = _pauseMenuController;
                    _pauseMenuUI.SaveLoadService = _saveLoadService;
                    _pauseMenuUI.Log = MessageLog.Add;
                    // ALPHA onboarding: the menu's new entries.
                    _pauseMenuController.ShowControls =
                        () => { _decisionReaderReturnToPause = true; _pauseControlsPending = true; };
                    _pauseMenuController.RequestQuit = Application.Quit;
                }
            }
        }
        private PauseMenuUI _pauseMenuUI;
        private readonly PauseMenuController _pauseMenuController = new PauseMenuController();

        /// <summary>
        /// New-game build picker (Docs/STARTING-BUILDS-IMPL.md). Wired by
        /// <c>GameBootstrap</c>; the controller is owned here and the popup borrows it.
        /// </summary>
        public StartingBuildMenuUI StartingBuildMenuUI
        {
            get => _startingBuildMenuUI;
            set
            {
                _startingBuildMenuUI = value;
                if (_startingBuildMenuUI != null) _startingBuildMenuUI.Controller = _buildMenuController;
            }
        }
        private StartingBuildMenuUI _startingBuildMenuUI;
        private readonly StartingBuildMenuController _buildMenuController = new StartingBuildMenuController();

        /// <summary>
        /// Route the boot menu's "New game" to the build picker. Called by
        /// <c>GameBootstrap</c> when the fresh character has no kit yet.
        /// </summary>
        public void EnableStartingBuildChoice(System.Action prepareNewGame = null)
        {
            _bootMenuController.NewGameGate = () =>
            {
                prepareNewGame?.Invoke();
                return OpenStartingBuildPicker();
            };
        }

        /// <summary>Open the picker now (fresh game, no save to continue). Returns true if it opened.</summary>
        public bool BeginStartingBuildSelection() => OpenStartingBuildPicker();

        private bool OpenStartingBuildPicker()
        {
            if (_startingBuildMenuUI == null || PlayerEntity == null || EntityFactory == null
                || StartingBuildRegistry.All.Count == 0)
            {
                // Cannot ask. A bare character must not be checkpointed, so give the
                // Classic start and let the caller carry on to the checkpoint.
                if (PlayerEntity != null && EntityFactory != null)
                    StartingBuildService.ApplyClassicFallback(PlayerEntity, EntityFactory);
                return false;
            }

            _startingBuildMenuUI.Factory = EntityFactory;
            if (!_buildMenuController.Open(StartingBuildRegistry.All, OnStartingBuildChosen))
            {
                StartingBuildService.ApplyClassicFallback(PlayerEntity, EntityFactory);
                return false;
            }
            EnterCenteredPopupOverlayView();
            MessageLog.Add("Choose how you begin.");
            return true;
        }

        private void OnStartingBuildChosen(StartingBuildDef build)
        {
            var result = StartingBuildService.Apply(PlayerEntity, EntityFactory, build);
            if (!result.Success)
            {
                foreach (var error in result.Errors)
                    Debug.LogError("[StartingBuild] " + build?.Id + ": " + error);
                MessageLog.Add("That start could not be fully applied; see the console.");
                // Validation rejects before touching anything, so the player is still
                // bare: fall back rather than checkpoint an empty character.
                if (string.IsNullOrEmpty(PlayerEntity.GetProperty(StartingBuildService.PropertyName)))
                    StartingBuildService.ApplyClassicFallback(PlayerEntity, EntityFactory);
            }

            ExitCenteredPopupOverlayViewToGameplay();
            MessageLog.Add("You begin as " + (build?.Name ?? "a wanderer") + ".");
            bool saved = _saveLoadService.BeginNewGame();
            MessageLog.Add(saved ? "Initial checkpoint saved."
                : "New game started, but the initial save failed. Press [F5] to retry.");
            string alarm = FirstHourGuidance.GladeAlarm(PlayerEntity, CurrentZone);
            if (alarm != null) MessageLog.Add(alarm);
        }

        /// <summary>
        /// ST.7b — skills screen UI (KeyCode.X → centered skill-tree popup).
        /// Wired by <c>GameBootstrap</c>. The state-builder + snapshot are
        /// pure-data and unit-tested in EditMode; this MonoBehaviour does
        /// only rendering + per-frame keyboard dispatch.
        /// </summary>
        public SkillsScreenUI SkillsScreenUI { get; set; }

        /// <summary>
        /// WSP8.0 — Ability manager UI (KeyCode.M opens a centered
        /// modal that lists every owned ability with hotkey-binding +
        /// activation controls). Mirrors Qud's
        /// <c>AbilityManagerScreen</c>. Wired by <c>GameBootstrap</c>;
        /// the state-builder + snapshot are pure-data and unit-tested
        /// in EditMode.
        /// </summary>
        public AbilityManagerUI AbilityManagerUI { get; set; }

        /// <summary>
        /// Public activation hook for the boot-menu modal — called from
        /// <c>GameBootstrap</c> at end-of-init. No-op if no save exists.
        /// </summary>
        public bool TryActivateBootMenu(bool hasSave)
            => _bootMenuController.TryActivate(hasSave, MessageLog.Add);

        /// <summary>Current menu opportunity only. No action gathering, input or simulation mutation.</summary>
        public WorldAffordance? QueryWorldAffordance(Zone zone, Entity actor)
        {
            if (!CanGuideWorldInput(zone, actor) || WorldActionMenuUI == null) return null;
            if (_inputState == InputState.Normal) return WorldAffordanceQuery.Find(actor, zone, false, 0, 0);
            if (_inputState == InputState.LookMode && _worldCursorState.Active && _worldCursorState.Zone == zone
                && _worldCursorState.FocusCell(actor)?.Level == zone.LevelOf(actor))
                return WorldAffordanceQuery.Find(actor, zone, true, _worldCursorState.X, _worldCursorState.Y);
            return null;
        }

        /// <summary>Pure presentation gate independent of nearby interaction
        /// affordances. Menus and inactive player turns cannot retain ray cues.</summary>
        public bool CanShowCombatIntent(Zone zone, Entity actor)
        {
            if (!isActiveAndEnabled || actor == null || actor != PlayerEntity || zone == null || zone != CurrentZone
                || TurnManager == null || !TurnManager.WaitingForInput || TurnManager.CurrentActor != actor
                || _bootMenuController.IsActive || _buildMenuController.IsOpen || _deathScreenController.IsActive
                || SpellFxSettingsPanel.IsOpen || (ZoneRenderer != null && ZoneRenderer.Paused)) return false;
            return _inputState == InputState.Normal || _inputState == InputState.LookMode;
        }

        private void OnDisable()
        {
            if (ZoneRenderer != null) ZoneRenderer.ClearAffordanceInput(this);
        }

        private void OnDestroy()
        {
            // A committed flight still owes its turn if presentation is torn down.
            if(_throwDebtActor!=null)EndTurnAndProcess();
            SaveGameService.FlushPendingSaves();
        }
        private void OnApplicationQuit()
        {
            if(_throwDebtActor!=null)EndTurnAndProcess();
            SaveGameService.FlushPendingSaves();
        }

        private void Update()
        {
            RefreshControllerSession();
            NativeGamepadInput.SetContext(ControllerContext());
            NativeGamepadInput.ObserveHintDevice();
            for (int i = _heldInteractionKeys.Count - 1; i >= 0; i--)
            {
                var key = _heldInteractionKeys[i];
                if (!InputHelper.GetKeyboardKey(key) || InputHelper.GetKeyboardKeyDown(key))
                    _heldInteractionKeys.RemoveAt(i);
            }
            var previous = _inputState;
            try { UpdateInput(); }
            finally
            {
                NativeGamepadInput.SetContext(ControllerContext());
                if (_inputState != InputState.AwaitingTalkDirection)
                {
                    _interactionSuggestion = null;
                    _lessonSuggestion = null;
                }
                // A direction or Period still down on return belongs to the menu or cursor.
                // Keep accepting fresh commands while waiting for that hold to end.
                if (previous != _inputState && TravelRepeatKeyHeldOnExit(previous))
                    InputHelper.CaptureHeldKeys(_heldInteractionKeys);
                RefreshControllerDirectionCue();
            }
        }

        private static bool TravelRepeatKeyHeldOnExit(InputState previous)
            => (previous is InputState.AwaitingTalkDirection or InputState.WorldActionMenuOpen
                or InputState.QuestLogOpen or InputState.LookMode or InputState.AwaitingAttackConfirm) && TravelRepeatKeyHeld();

        // Only keyboard edges in these flows may pass the movement clock. The handlers
        // still own priority, release guards and all costs. Do not advance auto-travel early.
        private bool FreshInteractionInput()
        {
            if (_inputState == InputState.Normal)
                return _stairPath == null && _controllerTravel == ControllerTravelMode.None
                    && (InputHelper.GetKeyboardKeyDown(KeyCode.C) || InputHelper.GetKeyboardKeyDown(KeyCode.Q)
                        || InputHelper.GetKeyboardKeyDown(KeyCode.L)
                        // Count the completed impact pause for a fresh press.
                        // Held keys, menus and automatic routes keep their cadence.
                        || (HitStopController.ImpactCoversDelay(_lastMoveTime, MoveRepeatDelay)
                            && InputHelper.KeyboardPressedThisFrame()));

            return (_inputState is InputState.AwaitingTalkDirection or InputState.WorldActionMenuOpen or InputState.QuestLogOpen)
                && InputHelper.KeyboardPressedThisFrame();
        }

        private void UpdateInput()
        {
            // Completion owns Unity/preferences/log work. Pump even behind a
            // modal or before the player graph exists; the worker never does it.
            SaveGameService.PumpPendingSaves();
            if (ZoneRenderer != null) ZoneRenderer.SetAffordanceInput(this);
            if (SpellFxSettingsPanel.IsOpen) return;
            using (PerformanceMarkers.Input.Update.Auto())
            {
                if (PlayerEntity == null || CurrentZone == null || TurnManager == null)
                    return;

                // New-game build picker — before every other modal and the player-turn
                // gates: it runs before the character can act, and nothing else may
                // take a key while it is up (it has no cancel).
                if (_buildMenuController.IsOpen)
                {
                    _startingBuildMenuUI?.HandleInput(_saveLoadInputProbe);
                    return;
                }

                // Boot-menu modal (Phase 4c) — checked BEFORE the player-turn
                // gates so it can run before the player can act. Only active
                // if GameBootstrap.DoStart() called TryActivateBootMenu() with
                // hasSave=true.
                if (_bootMenuController.IsActive)
                {
                    _bootMenuController.Tick(_bootGamepadProbe, _saveLoadService, MessageLog.Add);
                    return;
                }

                // Death-screen modal (Phase 4b) — checked BEFORE the player-turn
                // gates because a dead player can't take a turn (so WaitingForInput
                // would be false and we'd never get past the gates). Activation is
                // HP/committed-death polling rather than Died-event subscription
                // so preserved stat modifiers cannot hide a mortal injury.
                int playerHp = PlayerEntity.GetStatValue("Hitpoints", 1);
                bool playerDead = playerHp <= 0 || CombatSystem.IsDeathHandled(PlayerEntity);
                if (playerDead && _throwDebtActor != null)
                {
                    // A self-splash can kill its owner before the deferred FX
                    // branch runs. Close that committed action before the death
                    // modal takes input, so its save/load gate cannot stay locked.
                    ZoneRenderer?.CancelWorldFx();
                    _inputState = InputState.Normal;
                    _pendingAbility = null;
                    EndTurnAndProcess();
                }
                if (playerDead && !_deathScreenController.IsActive)
                {
                    _deathScreenController.Activate(MessageLog.Add);
                }
                if (_deathScreenController.IsActive)
                {
                    DeathHistory();
                    return;  // suppress all other input while the modal is up
                }

                // Only accept input when it's the player's turn
                if (!TurnManager.WaitingForInput)
                    return;

                if (TurnManager.CurrentActor != PlayerEntity)
                    return;

                if (_inputState == InputState.Normal && _worldActionKeyToRelease != KeyCode.None)
                {
                    if (InputHelper.GetKey(_worldActionKeyToRelease)) return;
                    _worldActionKeyToRelease = KeyCode.None;
                }

            if (_travelStopHeld)
            {
                if (TravelRepeatKeyHeld()) return;
                _travelStopHeld = false;
            }
            if (_controllerTravel != ControllerTravelMode.None &&
                (NativeGamepadInput.AnyPressed || UnityEngine.Input.anyKeyDown
                 || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true
                 || !NativeGamepadInput.IsConnected))
            {
                // "Any input stops" consumes this press, including its held repeats.
                CancelControllerTravel("You stop.");
                NativeGamepadInput.QuarantineHeldControls();
                _travelStopHeld = TravelRepeatKeyHeld();
                return;
            }

            if (_inputState == InputState.LogHistoryOpen) { HandleLogHistoryInput(); return; }
            if (_inputState == InputState.ControllerMenu) { HandleControllerMenu(); return; }
            if (_inputState == InputState.ControllerDirection) { HandleControllerDirection(); return; }
            if (_inputState == InputState.RouteNameOpen) { HandleRouteNameInput(); return; }

            EnsureHotbarSelectionValid();
            SyncHotbarState();

            if (_inputState == InputState.WaitingForFxResolution)
            {
                HandleWaitingForFxResolution();
                return;
            }

            // F2 retains its existing effects-reader meaning inside inventory.
            // This route is scoped to gameplay/Look; sidebar =/- stay unchanged.
            if ((_inputState == InputState.Normal || _inputState == InputState.LookMode)
                && _pauseMenuUI?.IsOpen != true && InputHelper.GetKeyboardKeyDown(KeyCode.F2))
            { OpenLogHistory(); return; }
            if ((_inputState == InputState.Normal || _inputState == InputState.LookMode)
                && _pauseMenuUI?.IsOpen != true && AnnouncementUI?.IsOpen != true)
            {
                if (HistoryPointer(false)) return;
                if (CombatLogView.Combat && InputHelper.GetKeyboardKeyDown(KeyCode.End))
                { CombatLogView.Select(CombatHistory.Count - 1); return; }
            }

            if (_inputState == InputState.Normal && _pauseMenuUI?.IsOpen != true
                && InputHelper.GetKeyboardKeyDown(KeyCode.F3))
            {
                var progress = CombatMomentum.Overview(PlayerEntity);
                OpenDecisionReaderWithPresentation(progress.ToPlainText(), progress);
                return;
            }

            if (_inputState == InputState.LookMode)
            {
                HandleLookModeInput();
                return;
            }

            if (_inputState == InputState.ThrowTargeting)
            {
                HandleThrowTargetingInput();
                return;
            }

            if (_inputState == InputState.ThrowPopupOpen)
            {
                HandleThrowPopupInput();
                return;
            }

            // Latch a stop request for an in-progress stair walk on
            // the frame it happens. Close-out 🟡 — this latch used to
            // sit BELOW the save/pause/skills/abilities handlers and
            // the wait/skip block, all of which early-return: pressing
            // '.', X, M or Tab mid-walk consumed the key up there and
            // the walk silently resumed after. The latch must run
            // before every consuming handler; anyKeyDown is a single-
            // frame flag and this is the only line guaranteed to see
            // it. (Below the modal handlers above, deliberately: a key
            // pressed INSIDE an open inventory belongs to the modal,
            // and no walk is stepping while a modal is up anyway —
            // ShouldInterrupt re-checks safety before every step.)
            if (_stairPath != null && (UnityEngine.Input.anyKeyDown || NativeGamepadInput.AnyPressed
                || UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame == true))
                _stairInterruptRequested = true;

            // Save/Load + Pause menu (Phases 4 + 4d) — fire only in normal
            // gameplay, never while a modal UI is open. Routed through
            // unit-tested controllers so dispatch logic stays testable.
            // Run BEFORE the wait-skip block so a save doesn't get swallowed
            // by a held '.' key. Tick returns true when input was consumed
            // — early-return so subsequent debug F-key bindings (F6=mutate-
            // debug etc.) don't ALSO fire on the same press.
            //
            // Pause menu is gated on InputState.Normal so Tab inside an
            // open InventoryUI / PickupUI / TradeUI (all of which use Tab
            // for in-modal navigation) goes to those handlers, not here.
            if (_inputState == InputState.Normal)
            {
                if (_saveLoadInputController.Tick(_saveLoadInputProbe, _saveLoadService, MessageLog.Add))
                {
                    _lastMoveTime = Time.time;
                    return;
                }

                // Pause menu — Tab opens, arrows/Enter navigate, Tab closes.
                // When open, fully blocks other input via the IsOpen guard.
                // The popup-overlay camera lifecycle MUST be toggled around
                // state transitions, matching the WorldActionMenuUI /
                // ContainerPickerUI pattern (line ~1954). Without this, the
                // PauseMenuUI tilemap renders correctly but no camera is
                // displaying it — the player sees nothing.
                if (_pauseMenuUI != null)
                {
                    bool wasOpenBeforeTick = _pauseMenuUI.IsOpen;
                    bool consumed = _pauseMenuUI.HandleInput(_saveLoadInputProbe);
                    // Pause and the reader share a canvas. Draw only after Pause has cleared itself.
                    if (_pauseControlsPending) { _pauseControlsPending = false; OpenControlsReader(); }
                    bool isOpenAfterTick = _pauseMenuUI.IsOpen;

                    if (!wasOpenBeforeTick && isOpenAfterTick)
                        EnterCenteredPopupOverlayView();
                    else if (wasOpenBeforeTick && !isOpenAfterTick && _inputState != InputState.AnnouncementOpen)
                        ExitCenteredPopupOverlayViewToGameplay();

                    if (consumed)
                    {
                        _lastMoveTime = Time.time;
                        return;
                    }
                    if (_pauseMenuUI.IsOpen)
                        return;  // suppress other input while modal up
                }

                if (InputHelper.GetKeyboardKeyDown(KeyCode.F4)) { OpenRouteJournal(); return; }

                // Explicit player debug shortcut, independent of the full
                // DevMode sandbox. Before held-wait/rate limits; no turn cost.
                if (InputHelper.GetKeyDown(KeyCode.F12))
                {
                    if (DebugInvincibility.TryToggle(PlayerEntity, out bool invincible))
                        MessageLog.Add(invincible ? "Debug: player invincibility ON. [F12] to turn off."
                            : "Debug: player invincibility OFF.");
                    return;
                }

                // ST.7b — KeyCode.X opens the skills screen. Gated on
                // InputState.Normal so 'X' inside any other modal is owned
                // by that modal (e.g. inventory item-action keys). The
                // popup-overlay camera lifecycle follows the same enter-
                // on-open / exit-on-close pattern as ContainerPickerUI.
                if (SkillsScreenUI != null
                    && InputHelper.GetKeyDown(KeyCode.X)
                    && PlayerEntity != null)
                {
                    OpenSkillsScreen();
                    _lastMoveTime = Time.time;
                    return;
                }

                // WSP8.0 — KeyCode.M opens the ability manager modal.
                // Same gating pattern as the skills screen: only on
                // InputState.Normal, only when the UI is wired + a
                // player entity exists.
                if (AbilityManagerUI != null
                    && InputHelper.GetKeyDown(KeyCode.M)
                    && PlayerEntity != null)
                {
                    OpenAbilityManager();
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            if (_inputState == InputState.Normal && HandleControllerWorldInput()) return;

            // Wait/skip turn (tap or hold) — placed BEFORE the general rate
            // limit so the hold cadence is independent of MoveRepeatDelay.
            // With WaitHoldDelay=0.1 → 10 turns/sec while '.' is held; the
            // upstream 120ms rate limit would otherwise cap us to ~8/sec.
            // Gated on InputState.Normal so holding '.' while the inventory
            // or any popup is open doesn't accidentally advance turns (the
            // popup's own HandleXxxInput early-returns below this point).
            if (_inputState == InputState.Normal)
            {
                bool waitShiftHeld = InputHelper.GetKey(KeyCode.LeftShift)
                    || InputHelper.GetKey(KeyCode.RightShift);
                if (!waitShiftHeld
                    && ((InputHelper.GetKey(KeyCode.Period) && !_heldInteractionKeys.Contains(KeyCode.Period))
                        || (InputHelper.GetKey(KeyCode.Keypad5) && !_heldInteractionKeys.Contains(KeyCode.Keypad5)))
                    && (Time.time - _lastWaitTime >= WaitHoldDelay
                        || (HitStopController.ImpactCoversDelay(_lastWaitTime, WaitHoldDelay)
                            && (InputHelper.GetKeyboardKeyDown(KeyCode.Period) || InputHelper.GetKeyboardKeyDown(KeyCode.Keypad5)))))
                {
                    WaitOneTurn();
                    _lastWaitTime = Time.time;
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            // Rate limit
            bool repeatPending = Time.time - _lastMoveTime < MoveRepeatDelay;
            if (repeatPending && !FreshInteractionInput()) return;

            if (_controllerTravel != ControllerTravelMode.None && _inputState == InputState.Normal)
            {
                StepControllerTravel();
                _lastMoveTime = Time.time;
                return;
            }

            // An in-progress walk to the stairs takes the turn, unless
            // the player asks for something else — any keypress stops
            // it, the way it does in Qud.
            if (_stairPath != null && _inputState == InputState.Normal)
            {
                if (_stairInterruptRequested)
                {
                    CancelStairTravel("You stop.");
                }
                else
                {
                    StepStairTravel();
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            if (_inputState == InputState.AwaitingRitePreviewDirection)
            {
                HandleRitePreviewDirection();
                return;
            }

            if (_inputState == InputState.AwaitingDirection)
            {
                HandleAwaitingDirection();
                return;
            }

            if (_inputState == InputState.InventoryOpen)
            {
                // If something the player just did from the inventory (e.g.
                // reading a grimoire) queued an announcement, pop it now
                // over the inventory instead of waiting for the inventory
                // to close. TryOpenAnnouncement will flip state to
                // AnnouncementOpen and CloseAnnouncement will return to
                // InventoryOpen when the queue drains.
                if (TryOpenAnnouncement())
                    return;

                if (InventoryUI?.IsSearching != true && InputHelper.GetKeyDown(KeyCode.F1)) { OpenInventoryDetailsReader(); return; }
                if (InventoryUI?.IsSearching != true && InputHelper.GetKeyDown(KeyCode.F2)) { OpenPlayerStatusReader(); return; }
                HandleInventoryInput();
                return;
            }

            if (_inputState == InputState.QuestLogOpen)
            {
                HandleQuestLogInput();
                return;
            }

            if (_inputState == InputState.PickupOpen)
            {
                if (TryOpenAnnouncement()) return;
                if (InputHelper.GetKeyDown(KeyCode.F1)) { OpenPickupDetailsReader(); return; }
                HandlePickupInput();
                return;
            }

            if (_inputState == InputState.ContainerPickerOpen)
            {
                HandleContainerPickerInput();
                return;
            }

            if (_inputState == InputState.SkillsScreenOpen)
            {
                HandleSkillsScreenInput();
                return;
            }

            if (_inputState == InputState.AbilityManagerOpen)
            {
                HandleAbilityManagerInput();
                return;
            }

            if (_inputState == InputState.WorldActionMenuOpen)
            {
                HandleWorldActionMenuInput();
                return;
            }

            if (_inputState == InputState.AwaitingTalkDirection)
            {
                HandleAwaitingTalkDirection();
                return;
            }

            if (_inputState == InputState.DialogueOpen)
            {
                HandleDialogueInput();
                return;
            }

            if (_inputState == InputState.AwaitingAttackConfirm)
            {
                HandleAttackConfirmInput();
                return;
            }

            if (_inputState == InputState.TradeOpen)
            {
                if (InputHelper.GetKeyDown(KeyCode.F1)) { OpenTradeDetailsReader(); return; }
                HandleTradeInput();
                return;
            }

            if (_inputState == InputState.FactionOpen)
            {
                HandleFactionInput();
                return;
            }

            if (_inputState == InputState.AnnouncementOpen)
            {
                HandleAnnouncementInput();
                return;
            }

            // Check for pending announcements before normal input
            if (TryOpenAnnouncement())
                return;

            // World-only: readers and other modal owners have already handled
            // their page keys. Zoom is free and cannot also move/use an ability.
            if (InputHelper.GetKeyDown(KeyCode.PageUp) || InputHelper.GetKeyDown(KeyCode.PageDown))
            {
                CameraFollow?.StepGameplayZoom(InputHelper.GetKeyDown(KeyCode.PageUp));
                return;
            }

            if (TryHandleSidebarLogScrollInput())
                return;

            if (TryHandleHotbarInput())
                return;

            if (InputHelper.GetKeyDown(KeyCode.L))
            {
                EnterLookMode();
                _lastMoveTime = Time.time;
                return;
            }

            // Phase 10 — toggle the thought-log overlay. Non-blocking: unlike
            // every other UI key above this point, 't' does NOT change
            // _inputState, does NOT return early, and does NOT set
            // _lastMoveTime. The player can flip the overlay and move on
            // the same frame. The overlay just requests a redraw so the
            // current thoughts show immediately; it refreshes on every
            // RenderZone thereafter (i.e. whenever the player acts).
            if (InputHelper.GetKeyDown(KeyCode.T))
            {
                if (ZoneRenderer != null)
                {
                    ZoneRenderer.ShowThoughtLog = !ZoneRenderer.ShowThoughtLog;
                    RequestZoneRedraw("Overlay.ThoughtLog");
                }
                // Deliberately no `return` — fall through so the frame can
                // also process movement/action keys pressed simultaneously.
            }

            if(InputHelper.GetKeyDown(KeyCode.V))
            {
                OpenSlingshot();
                return;
            }

            // Open inventory (I key)
            if (InputHelper.GetKeyDown(KeyCode.I))
            {
                OpenInventory();
                _lastMoveTime = Time.time;
                return;
            }

            // Open quest log (Q key) — Q1
            if (InputHelper.GetKeyDown(KeyCode.Q))
            {
                OpenQuestLog();
                _lastMoveTime = Time.time;
                return;
            }

            // Open faction standings (F key)
            if (InputHelper.GetKeyDown(KeyCode.F))
            {
                OpenFaction();
                _lastMoveTime = Time.time;
                return;
            }

            // ALPHA onboarding SM2: the controls list, on the two keys
            // players actually try. '?' is Shift+Slash on most layouts,
            // so bare Slash counts too (unbound elsewhere in this state).
            if (InputHelper.GetKeyDown(KeyCode.F1) || InputHelper.GetKeyDown(KeyCode.Slash))
            {
                OpenControlsReader();
                return;
            }

            // ALPHA strip-debug SM1: dev keys exist only in DevMode.
            // (The old F6 grant-random-mutation branch was DEAD CODE —
            // SaveLoadInputController consumes F6 first — and has been
            // deleted outright.) The in-method guards below are
            // defense-in-depth for any other caller.
            if (DevMode.Enabled)
            {
                // Debug: dump body part tree to console.
                if (InputHelper.GetKeyDown(KeyCode.F7))
                {
                    TryDebugDumpBodyParts();
                    _lastMoveTime = Time.time;
                    return;
                }

                // Debug: dismember a random non-mortal appendage.
                if (InputHelper.GetKeyDown(KeyCode.F8))
                {
                    TryDebugDismember();
                    _lastMoveTime = Time.time;
                    return;
                }

                // Debug: craft one known recipe through the command pipeline.
                if (InputHelper.GetKeyDown(KeyCode.F9))
                {
                    TryDebugCraftKnownRecipe();
                    _lastMoveTime = Time.time;
                    return;
                }

                // Debug: cycle well repair stage (Fouled → Purified → Repaired → Maintained → Fouled).
                if (InputHelper.GetKeyDown(KeyCode.P))
                {
                    TryDebugCycleWellState();
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            // Snapshot only the displayed opportunity. Input still accepts every bearing.
            if (InputHelper.GetKeyDown(KeyCode.C))
            {
                CaptureInteractionSuggestion();
                _inputState = InputState.AwaitingTalkDirection;
                _lastMoveTime = Time.time;
                return;
            }

            int dx = 0, dy = 0;

            // A post-impact tap may step immediately. A different fresh key
            // must not drag a still-held direction through the repeat guard.
            if (repeatPending && !HitStopController.ImpactCoversDelay(_lastMoveTime, MoveRepeatDelay)) return;
            if (repeatPending ? GetKeyboardMoveInput(out dx, out dy, _heldInteractionKeys, pressedOnly: true)
                              : GetMoveInput(out dx, out dy))
            {
                ExecuteMovementStep(dx, dy);

                _lastMoveTime = Time.time;
            }

            // Ability activation (keys 1-9)
            int abilitySlot = GetAbilitySlotInput();
            if (abilitySlot >= 0)
            {
                _selectedHotbarSlot = abilitySlot;
                SyncHotbarState();
                TryActivateAbility(abilitySlot);
                _lastMoveTime = Time.time;
                return;
            }

            // Pickup item (G or bare comma). Shift+Comma belongs to ascent;
            // it must not collect stock or open a pickup modal before travel.
            if (InputHelper.GetKeyDown(KeyCode.G)
                || (InputHelper.GetKeyDown(KeyCode.Comma)
                    && !InputHelper.GetKey(KeyCode.LeftShift)
                    && !InputHelper.GetKey(KeyCode.RightShift)))
            {
                TryPickupItem();
                _lastMoveTime = Time.time;
            }

            // Descend stairs (> key = Shift+Period)
            if ((InputHelper.GetKey(KeyCode.LeftShift) || InputHelper.GetKey(KeyCode.RightShift))
                && InputHelper.GetKeyDown(KeyCode.Period))
            {
                TryUseStairs(goingDown: true);
                _lastMoveTime = Time.time;
                return;
            }

            // Ascend stairs (< key = Shift+Comma)
            if ((InputHelper.GetKey(KeyCode.LeftShift) || InputHelper.GetKey(KeyCode.RightShift))
                && InputHelper.GetKeyDown(KeyCode.Comma))
            {
                TryUseStairs(goingDown: false);
                _lastMoveTime = Time.time;
                return;
            }

            // Wait/skip turn is handled above the rate-limit gate; see the
            // "Wait/skip turn (tap or hold)" block earlier in this function.
            }
        }

        // A held player cannot walk into a foe. Resolve a visible, stationary
        // bump before BeforeMove can veto the step or roll to escape a grip.
        private Entity HeldContact(Cell origin, int dx, int dy)
        {
            if (origin == null || Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1
                || PlayerEntity.GetPart<StatusEffectsPart>()?.CanActWhileHeld() != true
                || !WorldResourceActions.ActorCurrent(PlayerEntity, CurrentZone)) return null;

            var physics = PlayerEntity.GetPart<PhysicsPart>();
            foreach (var cell in CurrentZone.GetOccupiedCells(PlayerEntity, origin.X + dx, origin.Y + dy))
            {
                if (cell == null) return null;
                var other = physics.FirstBlocker(cell, out bool authored);
                if (other == null) continue;
                // Never search behind a wall or choose a different nearby opponent.
                return !authored && physics.IsVisibleMeleeContact(other, CurrentZone, cell) ? other : null;
            }
            return null;
        }

        // Current enforcement permits self-defense without permanent hostility.
        private bool CanBumpAttack(Entity other) =>
            other != null && other.HasTag("Creature") && !CompanionCombat.UnderCalm(other)
            && (FactionManager.IsHostile(PlayerEntity, other)
                || other.GetPart<SpreadTerritoryPart>()?.IsEnforcingAgainst(PlayerEntity, CurrentZone) == true);

        private bool TryBumpAttack(Entity other)
        {
            if (!CanBumpAttack(other)) return false;
            if (!WarnGuestStrike(other, ContactKind.Bump)) StrikeContact(other);
            return true;
        }

        // Shared by keyboard movement and the controller's explicit RT step.
        // Keeps bump combat, paid door actions, breakables and status thawing identical.
        private void ExecuteMovementStep(int dx, int dy)
        {
                if (_rigCrossing) return;
                // A blocked step spends the pending opportunity. Never replay
                // the direction (or a bump attack) on the first free turn.
                if (ResumeBlockedOpportunity()) return;
                var oldCell = CurrentZone.GetEntityCell(PlayerEntity);
                int oldX = oldCell?.X ?? -1;
                int oldY = oldCell?.Y ?? -1;

                if (TryBumpAttack(HeldContact(oldCell, dx, dy))) return;

                int beforeStep = MessageLog.NextSerialValue;
                var move = MovementSystem.TryMoveDetailed(PlayerEntity, CurrentZone, dx, dy);
                var blockedBy = move.BlockedBy;

                // Finish every paid branch here. NPC scheduling can apply a
                // blocking status; that must not turn this same input into
                // another paid wait in the status fallback below.
                if (move.Moved)
                {
                    var newCell = CurrentZone.GetEntityCell(PlayerEntity);

                    // Refresh only the affected cells for efficiency
                    if (ZoneRenderer != null && oldCell != null && newCell != null)
                        ZoneRenderer.RefreshMovement(oldX, oldY, newCell.X, newCell.Y);

                    EndTurnAndProcess();
                    return;
                }
                else if (move.ActionPerformed)
                {
                    // Unlocking/opening is this turn's action. It must not also
                    // strike the owner or walk through it in the same input.
                    EndTurnAndProcess();
                    return;
                }
                else if (TryBumpAttack(blockedBy)) return;
                else if (blockedBy?.HasPart<DoorPart>() == true
                    && WorldInteractionSystem.VisibleDoorBrace(blockedBy, PlayerEntity, CurrentZone.GetEntityCell(blockedBy)) is Entity brace)
                {
                    string name = DoorBraceActions.BraceName(brace);
                    var pack = PlayerEntity.GetPart<InventoryPart>();
                    bool full = pack.MaxWeight >= 0 && (long)pack.GetCarriedWeight() + HandlingService.GetWeight(brace) > pack.MaxWeight;
                    MessageLog.Add(full ? $"The door is braced. Make room for the {name}, then use C to remove it."
                        : $"The door is braced. Use C to remove the {name}.");
                    return;
                }
                else if (DestructionSystem.IsBreakable(blockedBy)
                    && !DestructionSystem.NeedsIntentionalBreak(blockedBy))
                {
                    // A blocked travel step must not dismantle the camp the
                    // player is trying to use. Deliberate C-menu Break retains
                    // its structural-damage path below.
                    if (HeldFixtureActions.IsPlayerHeld(blockedBy))
                    {
                        MessageLog.Add("Your " + blockedBy.GetDisplayName() + " blocks the way. Use C to move, take up or deliberately break it.");
                        Diag.Record("movement", "CampFixtureBumpBlocked", PlayerEntity, blockedBy);
                        return;
                    }
                    // Bump-to-BREAK: the Qud behaviour of smashing through a
                    // barrel or a hedge to make a shortcut.
                    //
                    // Routed through DestructionSystem, NOT
                    // CombatSystem.PerformMeleeAttack: the latter ends in
                    // HandleDeath, which awards kill XP, spawns a corpse,
                    // splatters blood and alerts nearby NPCs. None of that
                    // should happen for a fence.
                    //
                    // IsBreakable requires a
                    // DestructiblePart and refuses Indestructible ones, so
                    // walls and staircases without that Part fall through to
                    // the ordinary "you can't go there" outcome exactly as
                    // before.
                    // Melee-bypass fix: through the TakeDamage seam,
                    // so the hearth's war (and every other prop
                    // listener) sees a sword the same as a spell.
                    DestructionSystem.StrikeStructure(
                        blockedBy, PlayerEntity, CurrentZone, _combatRng);
                    EndTurnAndProcess();
                    return;
                }
                else if (blockedBy == null && ZoneManager != null && WorldMap != null)
                {
                    // Out-of-bounds move — zone transition (no border walls, like Qud)
                    var direction = ZoneTransitionSystem.GetTransitionDirection(oldX, oldY, dx, dy);
                    if (direction.HasValue)
                    {
                        if (TryBlockTravel()) return;
                        if (RigRelocation.IsAttempt(PlayerEntity))
                        {
                            ExecuteRigCrossing(direction.Value, oldX, oldY, dx, dy);
                            return;
                        }
                        var result = ZoneTransitionSystem.TransitionPlayer(
                            PlayerEntity, CurrentZone, direction.Value,
                            oldX, oldY, ZoneManager, WorldMap);

                        if (result.Success)
                        {
                            if (dx == 1 && dy == 0)
                                WestBankFieldRun.TryCross(PlayerEntity, CurrentZone, oldCell, direction.Value, result, TurnManager);
                            RouteRecording.RecordCrossing(PlayerEntity, CurrentZone, oldCell, direction.Value, result);
                            HandleZoneTransition(result);
                            EndTurnAndProcess();
                            return;
                        }
                    }
                    // If there's no transition, fall through to the
                    // status-block fallback below.
                }

                // Status-block fallback: the move wasn't accepted by any
                // of the above paths AND the player has an active
                // action-blocking effect (frozen/stunned/paralyzed). Treat
                // the keypress as a "wait" and advance one turn so the
                // effect thaws at its configured rate. Without this, a
                // frozen player pressing direction keys would produce no
                // turn advance at all — the freeze would never tick down.
                //
                // Pair this with TurnManager.ProcessUntilPlayerTurn's
                // early-return on player-block: one keypress = one
                // blocked-turn thaw, matching player expectation.
                if (!move.Moved && !move.ActionPerformed)
                {
                    var sep = PlayerEntity.GetPart<StatusEffectsPart>();
                    if (sep != null && sep.IsActionBlocked())
                    {
                        EndTurnAndProcess();
                    }
                    else if (blockedBy != null && MessageLog.NextSerialValue == beforeStep)
                    {
                        // Preserve a more specific refusal and keep held movement
                        // from filling the log with the same line.
                        string reason = WorldInteractionSystem.BlockedStepMessage(
                            blockedBy, CurrentZone, CurrentZone.GetCell(oldX+dx,oldY+dy,oldCell.Level), PlayerEntity);
                        if (reason != null && reason != MessageLog.GetLast()) MessageLog.Add(reason);
                    }
                }

        }

        private bool _rigCrossing;

        // Two ordinary rounds of effort are paid in the source zone before
        // atomic relocation. Interruption leaves actual consequences and spent
        // effort intact; it never leaves an unpaid transported pair to serialize.
        private void ExecuteRigCrossing(TransitionDirection direction, int x, int y, int dx, int dy)
        {
            var actor = PlayerEntity; var source = CurrentZone; var turns = TurnManager;
            var zones = ZoneManager; var world = WorldMap;
            if (_rigCrossing || _throwDebtActor != null || System.Math.Abs(dx) + System.Math.Abs(dy) != 1)
            { MessageLog.Add(RigRelocation.Refusal); return; }
            bool SameContext() => this != null && isActiveAndEnabled && actor == PlayerEntity && source == CurrentZone
                && turns == TurnManager && turns != null && zones == ZoneManager && world == WorldMap && _throwDebtActor == null;
            bool Ready() => SameContext()
                && actor != null && actor.SpatialZone == source && turns.CurrentActor == actor
                && turns.IsRegistered(actor) && turns.GetEnergy(actor) >= Core.TurnManager.ActionThreshold;
            var action = ActionResolutionGuard.TryEnterAction(actor);
            if (action == null) { MessageLog.Add(RigRelocation.Refusal); return; }
            _rigCrossing = true;
            try
            {
                var plan = RigRelocation.Prepare(actor, source, direction, x, y, zones);
                if (!Ready() || plan == null || !plan.CheckPermission() || !Ready()) { MessageLog.Add(RigRelocation.Refusal); return; }
                MessageLog.Add(RigRelocation.Effort);
                for (int round = 0; round < 2; round++)
                {
                    if (!Ready() || (round > 0 && (!plan.CheckPermission() || !Ready()))
                        || !EndTurnAndProcessChecked(actor, source, turns))
                    { MessageLog.Add("The crossing is interrupted; the effort already spent remains spent."); return; }
                }
                if (!Ready()) { MessageLog.Add("The crossing is interrupted."); return; }
                var result = plan.Commit(Ready);
                if (!result.Success) { MessageLog.Add("The crossing is interrupted; the rig has not crossed."); return; }
                if (!SameContext() || result.NewZone == null || result.NewZone == source) return;
                CompleteZoneTransition(result, requestAutosave: actor.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(actor));
            }
            finally
            {
                action.Dispose(); _rigCrossing = false;
                SaveGameService.FlushStableRequests();
            }
        }

        // GameBootstrap scenario drivers use this same entry point for ordinary arrivals.
        private void HandleZoneTransition(ZoneTransitionResult result)
            => CompleteZoneTransition(result, requestAutosave: true);

        /// <summary>
        /// Handle all side effects of a zone transition:
        /// rewire TurnManager, BrainParts, ZoneRenderer, and CurrentZone.
        /// </summary>
        private void CompleteZoneTransition(ZoneTransitionResult result, bool requestAutosave)
        {
            if (_inputState == InputState.LookMode)
                ExitLookMode();

            // Remove old zone's non-player creatures from TurnManager
            var oldCreatures = CurrentZone.GetEntitiesWithTag("Creature");
            foreach (var creature in oldCreatures)
            {
                if (creature != PlayerEntity)
                    TurnManager.LeaveActiveZone(creature);
            }

            // Switch to new zone
            CurrentZone = result.NewZone;
            ZoneManager.SetActiveZone(result.NewZone);
            CropTime.ReconcileZone(result.NewZone, TurnManager.TickCount);
            PeatShelfPart.Reconcile(result.NewZone,TurnManager.TickCount);
            FirmMirePart.Reconcile(result.NewZone,TurnManager.TickCount);
            KitchenBatchPart.ReconcileZone(result.NewZone);

            // Entry encounters must exist before scheduler/render registration
            // and before autosave captures their persistent stock and roll receipt.
            WorldTravellers.OnZoneEntered(PlayerEntity, result.NewZone);
            // H1.4: a sworn host may be claimed by a hunted wayfarer.
            ClothClaims.OnZoneEntered(PlayerEntity, result.NewZone);
            // P5: where Urqu is active, its fauna is waiting.
            UrquPressure.OnZoneEntered(PlayerEntity, result.NewZone);
            // C3a: what open concerns stand in this place (a document to read).
            CavesOfOoo.Concerns.ConcernWorld.OnZoneEntered(PlayerEntity, result.NewZone);
            // Home/base: a plain line for whatever the player keeps standing here.
            HeldFixtureReader.OnZoneEntered(result.NewZone);

            // Register new zone's creatures in TurnManager
            var newCreatures = result.NewZone.GetEntitiesWithTag("Creature");
            foreach (var creature in newCreatures)
            {
                if (creature != PlayerEntity)
                    TurnManager.EnterActiveZone(creature, result.NewZone);
            }

            // Update renderer
            if (ZoneRenderer != null)
                ZoneRenderer.SetZone(result.NewZone);

            SettlementRuntime.ActiveZone = result.NewZone;
            WestBankProduceOrderPart.AtCounter(result.NewZone)?.ResumeIndependentWalk(PlayerEntity, result.NewZone, TurnManager);

            // Update camera to follow player in new zone
            if (CameraFollow != null)
            {
                CameraFollow.ClearOverrideTarget();
                CameraFollow.CurrentZone = result.NewZone;
                CameraFollow.SnapToPlayer();
            }

            var overworldZoneManager = ZoneManager as OverworldZoneManager;
            if (overworldZoneManager != null && overworldZoneManager.SettlementManager != null)
            {
                overworldZoneManager.SettlementManager.RefreshActiveZonePresentation(result.NewZone);
                var pendingMessages = overworldZoneManager.SettlementManager.ConsumePendingMessages(result.NewZone.ZoneID);
                for (int i = 0; i < pendingMessages.Count; i++)
                    MessageLog.Add(pendingMessages[i]);
            }

            // Trigger fade-from-black visual transition
            if (ScreenFade != null)
                ScreenFade.FadeFromBlack(0.3f);

            // Arrival memory must be captured by the transition autosave.
            SariAmbience.OnZoneEntered(PlayerEntity, result.NewZone);
            RouteRecording.RecordGapIfMoved(PlayerEntity, result.NewZone);

            // ALPHA economy-renewables SM3: traders the player sold out
            // regain buying power over time (floor top-up, save-safe
            // per-entity turn stamp).
            // EC7: and a Concord debt past its day is found in default when the player travels.
            EconomyUpkeep.OnZoneEntered(PlayerEntity, result.NewZone,
                TurnManager != null ? TurnManager.TickCount : 0);

            // A quick save can capture synchronously. Include the actual
            // arrival and completed economy upkeep in this same snapshot.
            if (requestAutosave && !SaveGameService.RequestQuickSave())
                MessageLog.Add("Autosave failed.");

            Debug.Log($"[Zone] Transitioned to {result.NewZone.ZoneID}");
        }

        private bool ResumeBlockedOpportunity()
        {
            if (_throwDebtActor != null || TurnManager?.TryResumeBlockedInput(PlayerEntity) != true)
                return false;
            EndTurnAndProcessChecked(resumeBlocked: true);
            return true;
        }

        private void WaitOneTurn()
        {
            if (!ResumeBlockedOpportunity()) EndTurnAndProcess();
        }

        private void EndTurnAndProcess() { EndTurnAndProcessChecked(); }

        // A multi-round action must stop after a failed phase, even though the
        // ordinary input path recovers and yields. Never retry a paid observer.
        private bool EndTurnAndProcessChecked(Entity actionActor = null, Zone actionZone = null, TurnManager actionTurns = null,
            bool resumeBlocked = false)
        {
            bool healthy = true;
            var paidActor=actionActor??_throwDebtActor??PlayerEntity;
            var paidZone=actionZone??_throwDebtZone??CurrentZone;
            var paidTurns=actionTurns??_throwDebtTurns??TurnManager;
            try
            {
            // EndTurn owns exception-safe mandatory payment. Even if an
            // observer failed, resume scheduling once before accepting input.
            // A ProcessUntilPlayerTurn failure is not retried: an NPC may have
            // already produced an irreversible world outcome.
            try
            {
                // Resume at Begin. The scheduler owns the one matching End
                // if the action is vetoed. Committed actions always pay here.
                if (!resumeBlocked) paidTurns.EndTurn(paidActor, paidZone);
            }
            catch (System.Exception ex)
            {
                healthy = false;
                Debug.LogError($"[Turn] Exception during turn processing (recovered): {ex}");
                MessageLog.Add("Something went wrong this turn — it was skipped.");
            }
            try
            {
                if (resumeBlocked)
                {
                    paidTurns.ProcessUntilInput(out bool spentBlockedTurn);
                    if (!spentBlockedTurn) return healthy;
                }
                else paidTurns?.ProcessUntilPlayerTurn();
            }
            catch (System.Exception ex)
            {
                healthy = false;
                Debug.LogError($"[Turn] Exception during turn processing (recovered): {ex}");
                MessageLog.Add("Something went wrong this turn — it was skipped.");
                paidTurns?.ForceYieldToPlayer();
            }
            if(paidTurns==null || paidZone==null)return false;
            CropTime.ReconcileZone(paidZone, paidTurns.TickCount);
            KitchenBatchPart.ReconcileZone(paidZone);
            MaterialSimSystem.TickMaterialEntities(paidZone);
            // PALIMPSEST P2 — decay tile state once per PLAYER turn.
            // Deliberately here and not on TickEnd, which fires once per
            // ACTOR: that would make a coating's lifetime depend on how
            // many creatures happen to share the zone.
            ZoneTileStateSystem.OnPlayerTurnEnd(paidZone);
            ReedNurseryPart.OnPlayerTurnEnd(paidZone, paidTurns);
            // FELLING W0.1 — hour-band diff. AFTER the tile tick (band-
            // driven terrain in later phases must see the band the turn
            // ENDED in) and outside TurnManager.EndTurn (which fires per
            // actor and owns the message-log turn divider). A rest's +60
            // or a world-map crossing can jump several bands in this one
            // call; the clock reports one transition either way.
            WorldClock.NotifyPlayerTurnEnd(paidTurns.TickCount);
            // W2.3 — the Height-band glare reads the same tick the clock
            // just reported (WorldClock's first gameplay consumer).
            BeatingGlareSystem.OnPlayerTurnEnd(paidActor, paidZone, paidTurns.TickCount);
            }
            finally
            {
                RouteRecording.RecordGapIfMoved(paidActor, paidZone);
                if (actionActor == null)
                {
                    ActionResolutionGuard.SettlePendingAction(_throwDebtActor);
                    _throwDebtActor=null;_throwDebtZone=null;_throwDebtTurns=null;
                }
                SaveGameService.FlushStableRequests();
            }
            return healthy;
            // No `RequestZoneRedraw("Turn.Advance")` — the per-cell dirty
            // hooks (MovementSystem, CombatSystem) flag exactly the cells
            // that changed during the turn cycle. Player movement upgrades
            // to full-zone dirty inside DirtyForMove, so FOV-changing turns
            // still trigger RenderZone. Avoiding the unconditional full
            // redraw is the bulk of Tier-A Fix #2's perf win.
        }

        // ── Qud-parity stair travel ────────────────────────────────
        // Pressing `>` away from the stairs walks you to them. State
        // lives here because the walk is per-TURN, not per-call; the
        // decisions (which stairs, what path, when to stop) are pure
        // and live in StairTravel.
        private List<(int dx, int dy)> _stairPath;
        private int _stairStep;
        private bool _stairGoingDown;

        /// <summary>Cold-eye 🟡: "any keypress stops it" was sampled
        /// inside the block BELOW the 120ms rate limit, so
        /// Input.anyKeyDown — a single-frame flag — was only read on
        /// roughly one frame in seven. A tap usually did nothing. The
        /// interrupt is latched every frame now and consumed by the
        /// stepper.</summary>
        private bool _stairInterruptRequested;

        /// <summary>Public so the load path can clear it: cold-eye 🔴 —
        /// these are plain MonoBehaviour fields that nothing reset on
        /// load, so a save taken mid-walk resumed auto-walking a stale
        /// path through the RESTORED zone.</summary>
        public void CancelStairTravel(string why)
        {
            CancelControllerTravel(null);
            _stairInterruptRequested = false;
            if (_stairPath == null) return;
            _stairPath = null;
            _stairStep = 0;
            if (!string.IsNullOrEmpty(why)) MessageLog.Add(why);
        }

        private bool TryStairStep(int dx, int dy)
        {
            // A hazard can come into view after the route was planned.
            var from = CurrentZone.GetEntityCell(PlayerEntity);
            return from != null
                && !StairTravel.HasVisibleStepRisk(CurrentZone, PlayerEntity, from.X + dx, from.Y + dy)
                && MovementSystem.TryMove(PlayerEntity, CurrentZone, dx, dy);
        }

        /// <summary>One step of an in-progress walk to the stairs.
        /// Returns true while travel is still running.</summary>
        private bool StepStairTravel()
        {
            if (_stairPath == null) return false;
            if (PlayerEntity == null || CurrentZone == null)
            { CancelStairTravel(null); return false; }

            if (StairTravel.ShouldInterrupt(CurrentZone, PlayerEntity))
            { CancelStairTravel("You stop — you are not alone."); return false; }

            if (_stairStep >= _stairPath.Count)
            {
                // Arrived. Use them, which is what was asked for.
                _stairPath = null;
                _stairStep = 0;
                TryUseStairs(_stairGoingDown);
                return false;
            }

            var (dx, dy) = _stairPath[_stairStep++];
            if (!TryStairStep(dx, dy))
            {
                // Re-plan around both newly visible hazards and stationary creatures.
                StairTravel.Plan(CurrentZone, PlayerEntity, _stairGoingDown, false,
                    out var detour, out bool danger);
                if (detour == null || detour.Count == 0)
                { CancelStairTravel(danger ? StairTravel.DangerMessage : "Something is in the way."); return false; }
                _stairPath = detour;
                _stairStep = 0;
                var (rx, ry) = _stairPath[_stairStep++];
                if (!TryStairStep(rx, ry))
                { CancelStairTravel("Something is in the way."); return false; }
            }
            EndTurnAndProcess();
            return true;
        }

        // Zone exits bypass local BeforeMove. As with a local step, a full
        // action block advances one wait. A hold alone refuses travel for
        // free, without rolling an escape or consuming the next attempt.
        private bool TryBlockTravel()
        {
            var status = PlayerEntity?.GetPart<StatusEffectsPart>();
            if (status?.IsActionBlocked() == true)
            {
                if (PlayerEntity.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(PlayerEntity))
                    WaitOneTurn();
                return true;
            }
            if (status?.CanActWhileHeld() != true) return false;
            if (status.GetEffect<RootedEffect>() is { } roots)
                roots.ExplainHold(PlayerEntity);
            else
            {
                const string message = "You can't travel in this grip. Try a step here to break free, or fight back.";
                if (MessageLog.GetLast() != message) MessageLog.Add(message);
            }
            return true;
        }

        private void TryUseStairs(bool goingDown)
        {
            var cell = CurrentZone.GetEntityCell(PlayerEntity);
            if (cell == null || TryBlockTravel()) return;

            if (HelmwoodPassages.HasPassage(cell))
            {
                var passage = HelmwoodPassages.TryTravel(PlayerEntity, CurrentZone, goingDown, ZoneManager);
                if (passage.Success) { HandleZoneTransition(passage); EndTurnAndProcess(); }
                else MessageLog.Add(passage.ErrorReason);
                return;
            }

            // Check for stairs entity in current cell
            bool hasStairs = false;
            for (int i = 0; i < cell.Objects.Count; i++)
            {
                if (goingDown && cell.Objects[i].GetPart<StairsDownPart>() != null)
                { hasStairs = true; break; }
                if (!goingDown && cell.Objects[i].GetPart<StairsUpPart>() != null)
                { hasStairs = true; break; }
            }

            if (!hasStairs)
            {
                // Qud parity (CmdMoveD): being in the wrong cell is not
                // a refusal. If this chunk HAS the staircase you asked
                // for and you can reach it, walk there and use it.
                // Only when there is no reachable staircase do we fall
                // through to the world map / the honest refusal.
                if (_stairPath == null)
                {
                    StairTravel.Plan(CurrentZone, PlayerEntity, goingDown, true,
                        out var steps, out bool danger);
                    if (danger)
                    {
                        MessageLog.Add(StairTravel.DangerMessage);
                        return;
                    }
                    if (steps != null && steps.Count > 0)
                    {
                        if (StairTravel.ShouldInterrupt(CurrentZone, PlayerEntity))
                        {
                            MessageLog.Add("Not with company this close.");
                            return;
                        }
                        _stairPath = steps;
                        _stairStep = 0;
                        _stairGoingDown = goingDown;
                        MessageLog.Add(goingDown
                            ? "You make for the stairs down."
                            : "You make for the stairs up.");
                        StepStairTravel();
                        return;
                    }
                }

                // No stairs — fall through to world-map traversal,
                // mirroring Qud's CmdMoveU/CmdMoveD unification
                // (XRLCore.cs:1329-1426). `<` from a surface ground
                // zone flies to the world map; `>` from the world map
                // descends back. WorldMapTraversal.TryWorldMapVertical
                // returns a failed result when neither applies, in
                // which case we show the existing "no stairs" message.
                if (ZoneManager != null)
                {
                    var wmResult = WorldMapTraversal.TryWorldMapVertical(
                        PlayerEntity, CurrentZone, goingDown, ZoneManager);
                    if (wmResult.Success)
                    {
                        HandleZoneTransition(wmResult);
                        EndTurnAndProcess();
                        return;
                    }
                }

                MessageLog.Add(goingDown
                    ? "There are no stairs leading down here."
                    : "There are no stairs leading up here.");
                return;
            }

            TravelFromStairs(goingDown, cell);
        }

        // A local selection must never fall through to the shortcuts' path search or world map.
        private void TravelFromStairs(bool goingDown, Cell cell)
        {
            if (ZoneManager == null) return;

            var result = ZoneTransitionSystem.TransitionPlayerVertical(
                PlayerEntity, CurrentZone, goingDown, cell.X, cell.Y, ZoneManager);

            if (result.Success)
            {
                HandleZoneTransition(result);
                EndTurnAndProcess();
            }
            else
            {
                MessageLog.Add(result.ErrorReason ?? "Cannot use stairs.");
            }
        }

        /// <summary>
        /// Debug utility: grant one random valid mutation to the player and log details.
        /// </summary>

        /// <summary>
        /// Debug utility: dump the player's full body part tree to the console.
        /// Press F7 in-game to inspect anatomy, equipped items, and dismemberment status.
        /// </summary>
        private void TryDebugDumpBodyParts()
        {
            if (!DevMode.Enabled) return; // ALPHA strip-debug: dev-only tool
            var body = PlayerEntity.GetPart<Body>();
            if (body == null)
            {
                Debug.Log("[Body/Debug] F7 pressed, but player has no Body part.");
                return;
            }

            var root = body.GetBody();
            if (root == null)
            {
                Debug.Log("[Body/Debug] F7 pressed, but body tree is not initialized.");
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("[Body/Debug] === Body Part Tree ===");
            DumpBodyPartTree(sb, root, 0);

            var dismembered = body.DismemberedParts;
            if (dismembered.Count > 0)
            {
                sb.AppendLine($"  --- Dismembered ({dismembered.Count}) ---");
                for (int i = 0; i < dismembered.Count; i++)
                {
                    var dp = dismembered[i];
                    sb.AppendLine($"    [{dp.Part.Type}] {dp.Part.GetDisplayName()} (was on part #{dp.ParentPartID})");
                }
            }

            var allParts = body.GetParts();
            int hands = 0, arms = 0, equipped = 0;
            for (int i = 0; i < allParts.Count; i++)
            {
                if (allParts[i].Type == "Hand") hands++;
                if (allParts[i].Type == "Arm") arms++;
                if (allParts[i]._Equipped != null && allParts[i].FirstSlotForEquipped) equipped++;
            }
            sb.AppendLine($"  --- Summary: {allParts.Count} parts, {arms} arms, {hands} hands, {equipped} items equipped ---");

            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Debug utility: dismember a random non-mortal appendage from the player.
        /// Press F8 in-game to test severed limb creation and body part loss.
        /// </summary>
        private void TryDebugDismember()
        {
            if (!DevMode.Enabled) return; // ALPHA strip-debug: dev-only tool
            var body = PlayerEntity.GetPart<Body>();
            if (body == null)
            {
                Debug.Log("[Body/Debug] F8 pressed, but player has no Body part.");
                return;
            }

            var parts = body.GetParts();
            CavesOfOoo.Core.Anatomy.BodyPart target = null;

            // Find the first non-mortal, non-abstract appendage to dismember
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                if (!p.Mortal && !p.Abstract && p.Appendage)
                {
                    target = p;
                    break;
                }
            }

            if (target == null)
            {
                Debug.Log("[Body/Debug] F8: No non-mortal appendage left to dismember!");
                return;
            }

            Debug.Log($"[Body/Debug] F8: Dismembering \"{target.GetDisplayName()}\" ({target.Type})...");

            bool success = body.Dismember(target, CurrentZone);

            if (success)
            {
                body.UpdateBodyParts();
                Debug.Log($"[Body/Debug] F8: Successfully dismembered \"{target.GetDisplayName()}\". Severed limb placed in zone.");
                Debug.Log("[Body/Debug] F8: Press F7 to inspect updated body tree.");
            }
            else
            {
                Debug.Log($"[Body/Debug] F8: Dismember failed for \"{target.GetDisplayName()}\".");
            }

            RequestZoneRedraw("Debug.Dismember");
        }

        /// <summary>
        /// Debug utility: craft one known recipe through InventoryCommandExecutor.
        /// If no known recipe exists, learns the first recipe from registry and grants exact bits.
        /// </summary>
        private void TryDebugCraftKnownRecipe()
        {
            if (!DevMode.Enabled) return; // ALPHA strip-debug: dev-only tool
            if (PlayerEntity == null)
            {
                Debug.LogWarning("[Tinkering/Debug] F9 pressed, but PlayerEntity is null.");
                return;
            }

            if (EntityFactory == null)
            {
                Debug.LogWarning("[Tinkering/Debug] F9 pressed, but EntityFactory is null.");
                return;
            }

            var bitLocker = PlayerEntity.GetPart<BitLockerPart>();
            if (bitLocker == null)
            {
                PlayerEntity.AddPart(new BitLockerPart());
                bitLocker = PlayerEntity.GetPart<BitLockerPart>();
                Debug.Log("[Tinkering/Debug] F9: Added BitLockerPart to player.");
            }

            string recipeId = null;
            TinkerRecipe recipe = null;

            foreach (var knownRecipeId in bitLocker.GetKnownRecipes())
            {
                if (TinkerRecipeRegistry.TryGetRecipe(knownRecipeId, out recipe))
                {
                    if (!string.Equals(recipe.Type, "Build", System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (EntityFactory.GetBlueprint(recipe.Blueprint) == null)
                        continue;
                    recipeId = knownRecipeId;
                    break;
                }
            }

            if (recipe == null)
            {
                foreach (var candidate in TinkerRecipeRegistry.GetAllRecipes())
                {
                    if (candidate == null || string.IsNullOrWhiteSpace(candidate.Blueprint))
                        continue;

                    if (!string.Equals(candidate.Type, "Build", System.StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (EntityFactory.GetBlueprint(candidate.Blueprint) == null)
                        continue;

                    recipe = candidate;
                    break;
                }

                if (recipe == null || string.IsNullOrWhiteSpace(recipe.ID))
                {
                    Debug.LogWarning("[Tinkering/Debug] F9: No tinkering recipes are loaded.");
                    return;
                }

                recipeId = recipe.ID;
                bitLocker.LearnRecipe(recipeId);
                Debug.Log($"[Tinkering/Debug] F9: Learned fallback recipe '{recipeId}'.");
            }

            string cost = BitCost.Normalize(recipe.Cost);
            if (!string.IsNullOrEmpty(cost) && !bitLocker.HasBits(cost))
            {
                bitLocker.AddBits(cost);
                Debug.Log($"[Tinkering/Debug] F9: Granted bits '{cost}' for debug craft.");
            }

            var result = InventorySystem.ExecuteCommand(
                new CraftFromRecipeCommand(recipeId, EntityFactory),
                PlayerEntity,
                CurrentZone);

            if (!result.Success)
            {
                Debug.LogWarning(
                    "[Tinkering/Debug] F9 craft command failed. " +
                    $"Code={result.ErrorCode}, Message={result.ErrorMessage}");
                return;
            }

            Debug.Log($"[Tinkering/Debug] F9: Crafted recipe '{recipeId}' successfully.");
            RequestZoneRedraw("Debug.Craft");
        }

        /// <summary>
        /// Debug utility: cycle the main well through all repair stages.
        /// P (DevMode only) advances: Fouled → TemporarilyPurified → StableRepair → ImprovedWithCaretaker → Fouled.
        /// Updates all related state: site stage, settlement conditions, visuals, auras, and ground markers.
        /// </summary>
        private void TryDebugCycleWellState()
        {
            if (!DevMode.Enabled) return; // ALPHA strip-debug: dev-only tool
            if (CurrentZone == null)
            {
                Debug.LogWarning("[Settlement/Debug] P pressed, but CurrentZone is null.");
                return;
            }

            string settlementId = CurrentZone.ZoneID;
            if (SettlementManager.Current == null)
            {
                Debug.LogWarning("[Settlement/Debug] P pressed, but no SettlementManager active.");
                return;
            }

            RepairableSiteState site = SettlementManager.Current.GetSite(
                settlementId, SettlementSiteDefinitions.MainWellSiteId);
            if (site == null)
            {
                Debug.LogWarning("[Settlement/Debug] P pressed, but no MainWell site in this zone.");
                return;
            }

            // Determine next stage in cycle
            RepairStage nextStage;
            switch (site.Stage)
            {
                case RepairStage.Fouled:
                    nextStage = RepairStage.TemporarilyPurified;
                    break;
                case RepairStage.TemporarilyPurified:
                    nextStage = RepairStage.StableRepair;
                    break;
                case RepairStage.StableRepair:
                    nextStage = RepairStage.ImprovedWithCaretaker;
                    break;
                default:
                    nextStage = RepairStage.Fouled;
                    break;
            }

            int currentTurn = SettlementManager.Current.GetCurrentTurn();

            // Apply the new stage with appropriate metadata
            site.Stage = nextStage;
            site.ResolvedAtTurn = currentTurn;
            switch (nextStage)
            {
                case RepairStage.Fouled:
                    site.OutcomeTier = RepairOutcomeTier.None;
                    site.ResolvedByMethod = RepairMethodId.None;
                    site.RelapseAtTurn = null;
                    site.ResolvedAtTurn = -1;
                    break;
                case RepairStage.TemporarilyPurified:
                    site.OutcomeTier = RepairOutcomeTier.Temporary;
                    site.ResolvedByMethod = RepairMethodId.PurifySpell;
                    site.RelapseAtTurn = currentTurn + SettlementRepairDefinitions.PurifyRelapseTurns;
                    break;
                case RepairStage.StableRepair:
                    site.OutcomeTier = RepairOutcomeTier.Stable;
                    site.ResolvedByMethod = RepairMethodId.ManualRepair;
                    site.RelapseAtTurn = null;
                    break;
                case RepairStage.ImprovedWithCaretaker:
                    site.OutcomeTier = RepairOutcomeTier.Improved;
                    site.ResolvedByMethod = RepairMethodId.TeachCaretaker;
                    site.RelapseAtTurn = null;
                    break;
            }

            // Sync settlement conditions (e.g. ImprovedWell condition)
            bool isImproved = nextStage == RepairStage.ImprovedWithCaretaker;
            SettlementManager.Current.SetCondition(
                settlementId, SettlementSiteDefinitions.ImprovedWellCondition, isImproved);

            // Refresh all well-related entity visuals (well + ground markers)
            SettlementManager.Current.RefreshActiveZonePresentation(CurrentZone);

            // Reset proximity messages so the player sees the new ambient text
            foreach (var entity in CurrentZone.GetAllEntities())
            {
                var wellPart = entity.GetPart<WellSitePart>();
                if (wellPart != null)
                    wellPart.ResetProximityMessage();
            }

            // Mark zone dirty so renderer picks up changes
            RequestZoneRedraw("Debug.WellCycle");
            SettlementRuntime.MarkZoneDirty();

            MessageLog.Add($"[Debug] Well stage set to: {nextStage}");
            Debug.Log($"[Settlement/Debug] P: Cycled well to {nextStage} " +
                $"(OutcomeTier={site.OutcomeTier}, Method={site.ResolvedByMethod}, " +
                $"RelapseAt={site.RelapseAtTurn?.ToString() ?? "none"}, " +
                $"Condition:ImprovedWell={isImproved})");
        }

        private void DumpBodyPartTree(System.Text.StringBuilder sb, CavesOfOoo.Core.Anatomy.BodyPart part, int depth)
        {
            string indent = new string(' ', depth * 2);
            string laterality = part.GetLaterality() != 0
                ? $" [{CavesOfOoo.Core.Anatomy.Laterality.GetAdjective(part.GetLaterality())}]"
                : "";
            string equip = "";
            if (part._Equipped != null)
                equip = $" <- {part._Equipped.GetDisplayName()}{(part.FirstSlotForEquipped ? "" : " (secondary slot)")}";
            string defaultBehavior = "";
            if (part._DefaultBehavior != null)
            {
                var wpn = part._DefaultBehavior.GetPart<CavesOfOoo.Core.MeleeWeaponPart>();
                string dmg = wpn != null ? $" {wpn.BaseDamage}" : "";
                defaultBehavior = $" (natural: {part._DefaultBehavior.GetDisplayName()}{dmg})";
            }
            string flags = "";
            if (part.Primary || part.DefaultPrimary) flags += " *primary*";
            if (part.Mortal) flags += " *mortal*";
            if (part.Appendage) flags += " appendage";
            if (part.Abstract) flags += " abstract";
            if (part.Dynamic) flags += " dynamic";
            if (!string.IsNullOrEmpty(part.Manager)) flags += $" mgr={part.Manager}";

            sb.AppendLine($"  {indent}{part.Type}: \"{part.GetDisplayName()}\"{laterality}{flags}{equip}{defaultBehavior}");

            if (part.Parts != null)
            {
                for (int i = 0; i < part.Parts.Count; i++)
                    DumpBodyPartTree(sb, part.Parts[i], depth + 1);
            }
        }

        /// <summary>
        /// Pick up items at the player's feet.
        /// Single item: auto-pickup immediately.
        /// Multiple items: open the pickup popup for individual selection.
        /// </summary>
        private void TryPickupItem()
        {
            var items = InventorySystem.GetTakeableItemsAtFeet(PlayerEntity, CurrentZone);
            if (items.Count == 0)
            {
                var containers = InventorySystem.GetContainersAtFeet(PlayerEntity, CurrentZone);
                if (containers.Count == 0)
                {
                    // BETA AUDIT #16 — feedback belongs in the GAME log.
                    MessageLog.Add("There is nothing here to pick up.");
                }
                else
                {
                    if (containers.Count == 1)
                    {
                        if (TryTakeAllFromContainerViaCommand(containers[0]))
                        {
                            EndTurnAndProcess();
                            RequestZoneRedraw("Inventory.TakeAllFromContainer");
                        }
                    }
                    else
                    {
                        OpenContainerPicker(containers);
                    }
                }
                return;
            }

            if (items.Count == 1)
            {
                // Single item: auto-pickup
                var item = items[0];
                if (TryPickupViaCommand(item))
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("Inventory.Pickup");
                }
                else if (TakeOneCommand.CanOffer(PlayerEntity, CurrentZone, item))
                {
                    // Keep ordinary G immediate. When the whole stack cannot be
                    // taken, offer the explicit smaller choice without taking it.
                    OpenPickup(items);
                }
            }
            else
            {
                // Multiple items: open pickup popup
                OpenPickup(items);
            }
        }

        /// <summary>
        /// Command-first pickup seam.
        /// </summary>
        private bool TryPickupViaCommand(Entity item)
            => ExecutePickupCommand(item, takeOne: false);

        private bool TryTakeOneViaCommand(Entity item)
            => ExecutePickupCommand(item, takeOne: true);

        private bool ExecutePickupCommand(Entity item, bool takeOne)
        {
            if (item == null)
                return false;

            var result = InventorySystem.ExecuteCommand(
                takeOne ? (IInventoryCommand)new TakeOneCommand(item) : new PickupCommand(item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
                return true;

            // BETA AUDIT #6 — a strength-gated pickup was a SILENT
            // no-op (the reason only went to the editor console). The
            // player must see WHY the G key did nothing.
            MessageLog.Add(string.IsNullOrEmpty(result.ErrorMessage)
                ? "You can't pick that up."
                : result.ErrorMessage);
            Debug.LogWarning(
                "[Inventory/Refactor] Pickup command failed. " +
                $"Code={result.ErrorCode}, Message={result.ErrorMessage}");
            return false;
        }

        /// <summary>
        /// Try taking all contents from one container through command execution.
        /// </summary>
        private bool TryTakeAllFromContainerViaCommand(Entity container)
        {
            if (container == null)
                return false;
            var containerPart = container.GetPart<ContainerPart>();
            if (containerPart == null)
                return false;
            if (containerPart.RepairAccessFailure(PlayerEntity, CurrentZone) is string repairFailure)
            {
                MessageLog.Add(repairFailure);
                return false;
            }
            if (containerPart.Contents.Count == 0)
            {
                MessageLog.Add($"The {container.GetDisplayName()} is empty.");
                return false;
            }

            int taken = 0;
            var snapshot = new List<Entity>(containerPart.Contents);
            for (int i = 0; i < snapshot.Count; i++)
            {
                var item = snapshot[i];
                var result = InventorySystem.ExecuteCommand(
                    new TakeFromContainerCommand(container, item),
                    PlayerEntity,
                    CurrentZone);

                if (result.Success)
                {
                    taken++;
                    continue;
                }

                Debug.LogWarning(
                    "[Inventory/Refactor] TakeFromContainer command failed. " +
                    $"Code={result.ErrorCode}, Message={result.ErrorMessage}");

                // Match InventorySystem.TakeAllFromContainer parity: stop on first failure.
                break;
            }

            return taken > 0;
        }

        private void OpenContainerPicker(List<Entity> containers)
        {
            if (ContainerPickerUI == null || containers == null || containers.Count == 0)
                return;

            EnterCenteredPopupOverlayView();
            ContainerPickerUI.Open(containers);
            _inputState = InputState.ContainerPickerOpen;
        }

        private void OpenPickup(List<Entity> items) => OpenPickupAt(items, CurrentZone?.GetEntityCell(PlayerEntity));

        private void OpenPickupAt(List<Entity> items, Cell origin)
        {
            if (PickupUI == null) return;
            EnterCenteredPopupOverlayView();
            PickupUI.PlayerEntity = PlayerEntity;
            PickupUI.CurrentZone = CurrentZone;
            PickupUI.OpenGroundPile(items, origin);
            _inputState = InputState.PickupOpen;
        }

        private void HandlePickupInput()
        {
            if (PickupUI == null || !PickupUI.IsOpen)
            {
                ClosePickup();
                return;
            }

            PickupUI.HandleInput();

            if (!PickupUI.IsOpen)
            {
                _worldActionKeyToRelease = PickupUI.ClosingActivationKey;
                ClosePickup();
            }
        }

        private void ClosePickup()
        {
            if (PickupUI != null && PickupUI.TurnPending)
                EndTurnAndProcess();

            _inputState = InputState.Normal;

            // Chest-loot path enters here from LookMode → WorldActionMenu →
            // PickupOpen, so the world cursor / look snapshot / camera
            // override were set up when look mode opened and are still
            // live. Without tearing them down, closing the chest UI leaves
            // the blue look-mode selection square painted on the chest.
            // Safe to call even when the pickup was the ground-pickup
            // path (G key) — Deactivate / ClearWorldCursor / ClearLookSnapshot
            // are all no-ops when no cursor is active.
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            ZoneRenderer?.ClearLookSnapshot();
            if (CameraFollow != null)
                CameraFollow.ClearOverrideTarget();

            if (TryOpenAnnouncement())
                return;

            ExitCenteredPopupOverlayViewToGameplay();
        }

        private void HandleContainerPickerInput()
        {
            if (ContainerPickerUI == null || !ContainerPickerUI.IsOpen)
            {
                CloseContainerPicker(false);
                return;
            }

            ContainerPickerUI.HandleInput();

            if (ContainerPickerUI.IsOpen)
                return;

            _worldActionKeyToRelease = ContainerPickerUI.SelectedActivationKey;
            bool tookAny = false;
            if (ContainerPickerUI.SelectionMade)
                tookAny = TryTakeAllFromContainerViaCommand(ContainerPickerUI.SelectedContainer);

            CloseContainerPicker(tookAny);
        }

        private void CloseContainerPicker(bool tookAny)
        {
            if (tookAny)
                EndTurnAndProcess();

            _inputState = InputState.Normal;

            if (TryOpenAnnouncement())
                return;

            ExitCenteredPopupOverlayViewToGameplay();
        }

        // ─────────────────────────────────────────────────────────────────
        // ST.7b — skills screen open/handle/close. Mirrors the
        // OpenContainerPicker / HandleContainerPickerInput / Close trio
        // but doesn't consume a turn (skills screen is meta-action).
        // ─────────────────────────────────────────────────────────────────

        private void OpenSkillsScreen()
        {
            if (SkillsScreenUI == null || PlayerEntity == null)
                return;

            EnterCenteredPopupOverlayView();
            SkillsScreenUI.Open(PlayerEntity);
            _inputState = InputState.SkillsScreenOpen;
        }

        private void HandleSkillsScreenInput()
        {
            if (SkillsScreenUI == null || !SkillsScreenUI.IsOpen)
            {
                CloseSkillsScreen();
                return;
            }

            SkillsScreenUI.HandleInput();

            if (!SkillsScreenUI.IsOpen)
                CloseSkillsScreen();
        }

        private void CloseSkillsScreen()
        {
            // Skills screen is meta-action — no turn cost. Just restore
            // input state + camera and pop any pending announcements
            // (e.g. queued from a successful purchase).
            _inputState = InputState.Normal;

            if (TryOpenAnnouncement())
                return;

            ExitCenteredPopupOverlayViewToGameplay();
        }

        // ─────────────────────────────────────────────────────────────────
        // WSP8.0 — Ability manager UI integration. Mirrors the skills-
        // screen open/handle/close trio, with one extra wrinkle: when the
        // user activates an ability from the manager (Enter), the manager
        // closes itself and invokes a callback that re-enters the
        // existing TryActivateAbility direction-targeting flow. So a
        // directional ability like Slam routes correctly through Enter
        // in the manager → close → AwaitingDirection state.
        // ─────────────────────────────────────────────────────────────────

        private void OpenAbilityManager()
        {
            if (AbilityManagerUI == null || PlayerEntity == null) return;

            EnterCenteredPopupOverlayView();
            // Pass the activation callback so the manager can route
            // Enter-on-row through our existing ability-cast pipeline.
            AbilityManagerUI.Open(PlayerEntity, ActivateAbilityFromManager);
            _inputState = InputState.AbilityManagerOpen;
        }

        private void HandleAbilityManagerInput()
        {
            if (AbilityManagerUI == null || !AbilityManagerUI.IsOpen)
            {
                CloseAbilityManager();
                return;
            }

            if (NativeGamepadInput.GetKeyDown(KeyCode.Tab)) { OpenControllerAbilitySlots(); return; }
            if (InputHelper.GetKeyDown(KeyCode.D) || NativeGamepadInput.GetKeyDown(KeyCode.F1)) { OpenAbilityDetailsReader(); return; }
            if (InputHelper.GetKeyDown(KeyCode.P)) { BeginSelectedRitePreview(); return; }
            AbilityManagerUI.HandleInput();

            if (!AbilityManagerUI.IsOpen)
                CloseAbilityManager();
        }

        // Optional readers never enter the normal cast dispatcher. The menus stay
        // logically open, preserving their selected row, scroll and activation callback.
        private void OpenSkillsDetailsReader()
        {
            if (_inputState != InputState.SkillsScreenOpen || SkillsScreenUI?.PlayerEntity != PlayerEntity) return;
            OpenAbilityReader(AbilityDetailsBuilder.BuildForSkill(PlayerEntity, SkillsScreenUI.SelectedClass), false);
        }

        private void OpenAbilityDetailsReader()
        {
            if (_inputState != InputState.AbilityManagerOpen || AbilityManagerUI?.PlayerEntity != PlayerEntity) return;
            OpenAbilityReader(AbilityDetailsBuilder.BuildForAbility(PlayerEntity, AbilityManagerUI.SelectedAbilityID), true);
        }

        private void OpenAbilityReader(string text, bool manager)
        {
            if (AnnouncementUI == null || string.IsNullOrEmpty(text)) return;
            _abilityReaderActor = PlayerEntity;
            if (manager) AbilityManagerUI.HideForReader(); else SkillsScreenUI.HideForReader();
            _stateBeforeAnnouncement = manager ? InputState.AbilityManagerOpen : InputState.SkillsScreenOpen;
            // Optional reading is not a world announcement: keep the combat log,
            // flash stamp and pending world-notice queue untouched.
            EnterCenteredPopupOverlayView();
            AnnouncementUI.Open(text);
            _inputState = InputState.AnnouncementOpen;
        }

        private void BeginSelectedRitePreview()
        {
            if (_inputState != InputState.AbilityManagerOpen || AbilityManagerUI?.PlayerEntity != PlayerEntity
                || AnnouncementUI == null) return;
            var id = AbilityManagerUI.SelectedAbilityID;
            var rite = RitePreviewBuilder.OwnedRite(PlayerEntity, id);
            if (rite == null) { MessageLog.Add("Select a consuming rite to read its marks."); return; }
            _previewRiteId = id; _abilityReaderActor = PlayerEntity; _ritePreviewZone = CurrentZone;
            if (rite.Shape == CavesOfOoo.Skills.ConsumingRiteSkillBase.RiteShape.Self
                || rite.Shape == CavesOfOoo.Skills.ConsumingRiteSkillBase.RiteShape.Radius)
            {
                ShowRitePreviewDirection(0, 0);
                return;
            }
            AbilityManagerUI.HideForReader();
            _inputState = InputState.AwaitingRitePreviewDirection;
            ExitCenteredPopupOverlayViewToGameplay();
            MessageLog.Add(rite.DisplayName + " - read which direction? [Esc] return. This does not cast.");
        }

        private void HandleRitePreviewDirection()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape)) { CancelRitePreview(); return; }
            if (GetDirectionKeyDown(out int dx, out int dy)) ShowRitePreviewDirection(dx, dy);
        }

        private void ShowRitePreviewDirection(int dx, int dy)
        {
            if (_inputState != InputState.AwaitingRitePreviewDirection && _inputState != InputState.AbilityManagerOpen) return;
            string text = PlayerEntity == _abilityReaderActor && CurrentZone == _ritePreviewZone
                ? RitePreviewBuilder.Build(PlayerEntity, CurrentZone, _previewRiteId, dx, dy) : null;
            _previewRiteId = System.Guid.Empty; _ritePreviewZone = null;
            if (string.IsNullOrEmpty(text)) { CancelRitePreview(); return; }
            OpenAbilityReader(text, true);
        }

        private void CancelRitePreview()
        {
            _previewRiteId = System.Guid.Empty; _ritePreviewZone = null;
            RestoreAbilityReader(true);
        }

        private void RestoreAbilityReader(bool manager)
        {
            bool sameActor = PlayerEntity != null && PlayerEntity == _abilityReaderActor;
            _abilityReaderActor = null;
            if (manager && sameActor && AbilityManagerUI?.IsOpen == true && AbilityManagerUI.PlayerEntity == PlayerEntity)
            { _inputState = InputState.AbilityManagerOpen; EnterCenteredPopupOverlayView(); AbilityManagerUI.RestoreAfterReader(); return; }
            if (!manager && sameActor && SkillsScreenUI?.IsOpen == true && SkillsScreenUI.PlayerEntity == PlayerEntity)
            { _inputState = InputState.SkillsScreenOpen; EnterCenteredPopupOverlayView(); SkillsScreenUI.RestoreAfterReader(); return; }
            AbilityManagerUI?.Close(); SkillsScreenUI?.Close();
            _inputState = InputState.Normal; ExitCenteredPopupOverlayViewToGameplay();
        }

        private void CloseAbilityManager()
        {
            // BUG FIX (cold-eye review): the UI's activation callback can
            // transition _inputState to AwaitingDirection (for directional
            // abilities like Slam, Conk, HookAndDrag — see
            // ActivateAbilityFromManager / ActivateAbilityByID). If we
            // unconditionally reset to Normal here, we overwrite that
            // transition and the player can't actually input a direction
            // — the next arrow key goes through normal movement instead
            // of direction targeting. Only reset to Normal if we're still
            // in AbilityManagerOpen at this point (i.e., the user
            // closed without activating).
            if (_inputState == InputState.AbilityManagerOpen)
                _inputState = InputState.Normal;
            // Throwing activation has already opened a replacement modal.
            // Keep its camera and defer notices until that selection closes.
            if (_inputState == InputState.ThrowPopupOpen)
                return;
            if (TryOpenAnnouncement()) return;
            ExitCenteredPopupOverlayViewToGameplay();
        }

        /// <summary>
        /// Callback the AbilityManagerUI fires when the user presses
        /// Enter on a row. The UI closes itself first; this method then
        /// looks up the ability + activates it via the same path that
        /// number-key direct activation uses (TryActivateAbility, with
        /// direction-targeting if needed).
        /// </summary>
        private void ActivateAbilityFromManager(System.Guid abilityID)
        {
            if (PlayerEntity == null) return;
            var abilities = PlayerEntity.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null) return;
            int slot = abilities.GetSlotForAbility(abilityID);
            if (slot < 0)
            {
                // Unbound ability — activate by Guid directly. We can't
                // reuse TryActivateAbility(slot) because that requires a
                // bound slot. Inline the same usability + targeting logic.
                ActivateAbilityByID(abilityID);
                return;
            }
            // Bound ability — reuse the slot-based path so the existing
            // selected-hotbar-slot UI updates fire.
            _selectedHotbarSlot = slot;
            SyncHotbarState();
            TryActivateAbility(slot);
        }

        /// <summary>
        /// Activate an unbound ability by Guid. Matches the behavior of
        /// <see cref="TryActivateAbility"/> but skips the slot lookup
        /// (the manager allows activating abilities that haven't been
        /// hotkey-bound yet).
        /// </summary>
        private void ActivateAbilityByID(System.Guid abilityID)
        {
            var abilities = PlayerEntity.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null) return;
            if (!abilities.AbilityByGuid.TryGetValue(abilityID, out var ability))
                return;
            if (ability == null) return;
            if (!ability.IsUsable)
            {
                MessageLog.Add(GetAbilityDisplayName(ability) + " is on cooldown (" +
                    ability.CooldownRemaining + " turns remaining).");
                return;
            }
            Cell playerCell = CurrentZone?.GetEntityCell(PlayerEntity);
            if (playerCell == null) return;

            if(TryOpenThrowSkill(ability))return;

            if (ability.TargetingMode == AbilityTargetingMode.SelfCentered)
            {
                ResolveAbilityCommand(ability, playerCell, 0, 0, null);
                return;
            }

            if(ability.Command=="CommandVault"){BeginVaultTargeting(ability,playerCell);return;}

            // Directional ability — enter targeting mode. Same as the
            // slot-based TryActivateAbility's directional path.
            BeginDirectionalAbility(ability);
        }

        /// <summary>
        /// Check if a number key 1-0 was pressed. Returns a 0-based slot index, or -1 if none.
        /// </summary>
        private int GetAbilitySlotInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (InputHelper.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (InputHelper.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (InputHelper.GetKeyDown(KeyCode.Alpha4)) return 3;
            if (InputHelper.GetKeyDown(KeyCode.Alpha5)) return 4;
            if (InputHelper.GetKeyDown(KeyCode.Alpha6)) return 5;
            if (InputHelper.GetKeyDown(KeyCode.Alpha7)) return 6;
            if (InputHelper.GetKeyDown(KeyCode.Alpha8)) return 7;
            if (InputHelper.GetKeyDown(KeyCode.Alpha9)) return 8;
            if (InputHelper.GetKeyDown(KeyCode.Alpha0)) return 9;
            return -1;
        }

        private bool EnterLookMode()
        {
            if (_inputState != InputState.Normal || CurrentZone == null || PlayerEntity == null)
                return false;

            Cell playerCell = CurrentZone.GetEntityCell(PlayerEntity);
            if (playerCell == null)
                return false;

            _worldCursorState.Activate(
                WorldCursorMode.Look,
                CurrentZone,
                playerCell.X,
                playerCell.Y,
                playerCell.X,
                playerCell.Y,
                followMouse: true);

            _lastLookMousePosition = Input.mousePosition;
            _inputState = InputState.LookMode;
            ClampLookCursorToVisibleFrame();
            RefreshLookSnapshot();

            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
            return true;
        }

        private void ExitLookMode()
        {
            _worldCursorState.Deactivate();
            _inputState = InputState.Normal;
            ZoneRenderer?.ClearWorldCursor();
            ZoneRenderer?.ClearLookSnapshot();
            if (CameraFollow != null)
            {
                CameraFollow.ClearOverrideTarget();
            }
        }

        private void HandleLookModeInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ExitLookMode();
                _lastMoveTime = Time.time;
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Tab) && _worldCursorState.SwitchSurface(PlayerEntity))
            {
                RefreshLookSnapshot();
                return;
            }
            bool shiftHeld = InputHelper.GetKey(KeyCode.LeftShift) || InputHelper.GetKey(KeyCode.RightShift);
            if (InputHelper.GetKeyDown(KeyCode.Period) && !shiftHeld)
            {
                RecenterLookCursor();
                _lastMoveTime = Time.time;
                return;
            }

            if (TryHandleSidebarLogScrollInput())
                return;

            int dx = 0;
            int dy = 0;
            if (GetDirectionKeyDown(out dx, out dy))
            {
                MoveLookCursor(dx, dy);
                _lastMoveTime = Time.time;
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                OpenWorldActionMenuOrThrow(_worldCursorState.X, _worldCursorState.Y);
                _lastMoveTime = Time.time;
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                // DIAG [Phase4d] — upstream-most log. Click detected in look mode.
                int clickX = -1, clickY = -1;
                Entity sceneOwner = null;
                bool pickedSceneOwner = ZoneRenderer != null &&
                    ZoneRenderer.TryScreenToSceneOwner(Input.mousePosition, Camera.main, out sceneOwner, out clickX, out clickY);
                WalkLevel? pickedLevel=null;
                bool screenResolved = ZoneRenderer != null &&
                    (pickedSceneOwner || ZoneRenderer.PickLookSurface(Input.mousePosition,Camera.main,out clickX,out clickY,out pickedLevel));
                if (screenResolved)
                {
                    _worldCursorState.AimLook(clickX,clickY,pickedLevel);
                    ClampLookCursorToVisibleFrame();
                    RefreshLookSnapshot();
                    if (pickedSceneOwner)
                    {
                        _worldActionMenuReturnState = InputState.LookMode;
                        OpenWorldActionMenuFor(sceneOwner, CurrentZone.GetCell(clickX, clickY), includeBackRow: false);
                    }
                    else OpenWorldActionMenuOrThrow(_worldCursorState.X, _worldCursorState.Y);
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            TryUpdateLookCursorFromMouse();
        }

        private bool TryHandleSidebarLogScrollInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Equals))
                return TryHandleSidebarLogScrollCommand(older: true);

            if (InputHelper.GetKeyDown(KeyCode.Minus))
                return TryHandleSidebarLogScrollCommand(older: false);

            return false;
        }

        private bool TryHandleHotbarInput()
        {
            if (_inputState != InputState.Normal)
                return false;

            if (InputHelper.GetKeyDown(KeyCode.LeftBracket))
            {
                CycleHotbarSelection(-1);
                return true;
            }

            if (InputHelper.GetKeyDown(KeyCode.RightBracket))
            {
                CycleHotbarSelection(1);
                return true;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                ActivateSelectedHotbarSlot();
                return true;
            }

            ReadHotbarPointer(out Vector2 hotbarPointer, out bool hotbarPressed);
            if (hotbarPressed &&
                ZoneRenderer != null &&
                ZoneRenderer.TryGetHotbarSlotAtScreenPosition(hotbarPointer, out int clickedSlot))
            {
                _selectedHotbarSlot = clickedSlot;
                SyncHotbarState();
                TryActivateAbility(clickedSlot);
                return true;
            }

            return false;
        }

        private static void ReadHotbarPointer(out Vector2 position, out bool pressed)
        {
            // Match inventory's pointer policy: never mix a native button edge
            // with a stale legacy position (or the reverse).
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.enabled)
            {
                position = mouse.position.ReadValue();
                pressed = mouse.leftButton.wasPressedThisFrame;
            }
            else
            {
                position = Input.mousePosition;
                pressed = Input.GetMouseButtonDown(0);
            }
        }

        private bool TryHandleSidebarLogScrollCommand(bool older)
        {
            if ((_inputState != InputState.Normal && _inputState != InputState.LookMode) || ZoneRenderer == null)
                return false;

            return older
                ? ZoneRenderer.ScrollSidebarLogOlder()
                : ZoneRenderer.ScrollSidebarLogNewer();
        }

        private void RecenterLookCursor()
        {
            Cell playerCell = CurrentZone?.GetEntityCell(PlayerEntity);
            if (playerCell == null)
                return;

            _worldCursorState.AimLook(playerCell.X,playerCell.Y,null);
            ClampLookCursorToVisibleFrame();
            RefreshLookSnapshot();
        }

        private void MoveLookCursor(int dx, int dy)
        {
            if (!_worldCursorState.Active)
                return;

            _worldCursorState.MoveBy(dx, dy);
            ClampLookCursorToVisibleFrame();
            RefreshLookSnapshot();
        }

        private void TryUpdateLookCursorFromMouse()
        {
            if (!_worldCursorState.Active ||
                !_worldCursorState.FollowMouse ||
                ZoneRenderer == null)
            {
                return;
            }

            Vector3 mouse = Input.mousePosition;
            if (mouse == _lastLookMousePosition)
                return;

            _lastLookMousePosition = mouse;

            if (!ZoneRenderer.PickLookSurface(mouse,Camera.main,out int x,out int y,out var level))
                return;

            if (x==_worldCursorState.X && y==_worldCursorState.Y &&
                (level==null || _worldCursorState.FocusCell(PlayerEntity)?.Level==level)) return;

            _worldCursorState.AimLook(x,y,level);
            ClampLookCursorToVisibleFrame();
            RefreshLookSnapshot();
        }

        private void RefreshLookSnapshot()
        {
            if (!_worldCursorState.Active)
                return;

            LookSnapshot snapshot = LookQueryService.Inspect(PlayerEntity,_worldCursorState);

            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
            ZoneRenderer?.SetLookSnapshot(snapshot);
        }

        private void ClampLookCursorToVisibleFrame()
        {
            if (!_worldCursorState.Active || ZoneRenderer == null)
                return;

            if (!ZoneRenderer.TryGetVisibleZoneBounds(Camera.main, out int minX, out int maxX, out int minY, out int maxY))
                return;

            int clampedX = _worldCursorState.X;
            int clampedY = _worldCursorState.Y;

            if (clampedX < minX)
                clampedX = minX;
            else if (clampedX > maxX)
                clampedX = maxX;

            if (clampedY < minY)
                clampedY = minY;
            else if (clampedY > maxY)
                clampedY = maxY;

            if (clampedX != _worldCursorState.X || clampedY != _worldCursorState.Y)
                _worldCursorState.SetPosition(clampedX, clampedY);
        }

        private bool BeginThrowTargeting(
            Entity item,
            ThrowOriginKind origin,
            int sourceTileX,
            int sourceTileY,
            bool startAtPlayerCell, Entity launcher=null)
        {
            if (item == null || CurrentZone == null || PlayerEntity == null)
                return false;

            Cell playerCell = CurrentZone.GetEntityCell(PlayerEntity);
            if (playerCell == null)
                return false;

            int startX = startAtPlayerCell ? playerCell.X : sourceTileX;
            int startY = startAtPlayerCell ? playerCell.Y : sourceTileY;
            if (!CurrentZone.InBounds(startX, startY))
            {
                startX = playerCell.X;
                startY = playerCell.Y;
            }

            _pendingThrowTarget = new ThrowTargetState
            {
                Item = item,
                Origin = origin,
                Launcher=launcher,
                SourceTileX = sourceTileX,
                SourceTileY = sourceTileY
            };
            _throwSelectionActor=PlayerEntity;_throwSelectionZone=CurrentZone;
            _throwConfirmNeedsRelease=false;

            int maxRange = launcher==null ? HandlingService.GetThrowRange(PlayerEntity, item) : SlingGearPart.Range(PlayerEntity,item);
            _worldCursorState.Activate(
                WorldCursorMode.ThrowTarget,
                CurrentZone,
                startX,
                startY,
                playerCell.X,
                playerCell.Y,
                maxRange,
                followMouse: true);

            _inputState = InputState.ThrowTargeting;
            _lastLookMousePosition = Input.mousePosition;
            ZoneRenderer?.ClearLookSnapshot();
            RefreshThrowPreview(true);
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
            MessageLog.Add($"{(launcher==null?"Throw":"Fire")} {ThrowChoiceName(item)} - choose a target (range {maxRange}).");
            return true;
        }

        private void HandleThrowTargetingInput()
        {
            if(_throwSelectionActor!=PlayerEntity || _throwSelectionZone!=CurrentZone)
            {ExitThrowTargetingToNormal();return;}
            if (_pendingThrowTarget == null)
            {
                ExitThrowTargetingToNormal();
                return;
            }

            RefreshThrowPreview();
            if(_pendingThrowTarget==null)return;
            if(InputHelper.GetKeyDown(KeyCode.Tab)){ToggleThrowAim();return;}
            if(InputHelper.GetKeyDown(KeyCode.F)){ToggleThrowFocus();return;}

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                CancelThrowTargeting();
                _lastMoveTime = Time.time;
                return;
            }

            if(_throwConfirmNeedsRelease)
            {
                if(ThrowConfirmHeld())return;
                _throwConfirmNeedsRelease=false;
            }

            int dx = 0;
            int dy = 0;
            if (GetDirectionKeyDown(out dx, out dy))
            {
                MoveThrowCursor(dx, dy);
                _lastMoveTime = Time.time;
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                ConfirmThrowTarget();
                _lastMoveTime = Time.time;
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (TryUpdateThrowCursorFromMouse(applyOnHover: false))
                {
                    ConfirmThrowTarget();
                    _lastMoveTime = Time.time;
                    return;
                }
            }

            TryUpdateThrowCursorFromMouse(applyOnHover: true);
        }

        private void MoveThrowCursor(int dx, int dy)
        {
            if(IsMeasuredFollowup)return;
            if (!_worldCursorState.Active)
                return;

            int nextX = _worldCursorState.X + dx;
            int nextY = _worldCursorState.Y + dy;
            if (!CurrentZone.InBounds(nextX, nextY))
                return;

            if (!IsWithinThrowRange(nextX, nextY))
                return;

            _worldCursorState.SetPosition(nextX, nextY);
            if(_inputState==InputState.ThrowTargeting)RefreshThrowPreview(true);
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
        }

        private bool TryUpdateThrowCursorFromMouse(bool applyOnHover)
            => TryUpdateTargetFromPointer(applyOnHover, Input.mousePosition);

        private bool TryUpdateTargetFromPointer(bool applyOnHover, Vector3 mouse)
        {
            if(_inputState==InputState.ThrowTargeting && ThrowControlsContainMouse())return false;
            if (!_worldCursorState.Active || ZoneRenderer == null)
                return false;

            if (applyOnHover && mouse == _lastLookMousePosition)
                return false;

            _lastLookMousePosition = mouse;

            int x, y;
            if (_inputState == InputState.ThrowTargeting && CurrentZone.LevelOf(PlayerEntity) == WalkLevel.Upper)
            {
                if (!ZoneRenderer.ScreenToDeckCell(mouse, Camera.main, out x, out y)) return false;
            }
            else if (!ZoneRenderer.ScreenToZoneCell(mouse, Camera.main, out x, out y))
                return false;

            if (!IsWithinThrowRange(x, y))
                return false;

            if(IsMeasuredFollowup)
                return !applyOnHover && x==_worldCursorState.X && y==_worldCursorState.Y;

            if (_worldCursorState.X == x && _worldCursorState.Y == y)
                return true;

            _worldCursorState.SetPosition(x, y);
            if(_inputState==InputState.ThrowTargeting)RefreshThrowPreview(true);
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
            return true;
        }

        private bool IsWithinThrowRange(int x, int y)
        {
            if (!_worldCursorState.Active)
                return false;

            int maxRange = _worldCursorState.MaxRange ?? 0;
            return AIHelpers.ChebyshevDistance(_worldCursorState.AnchorX, _worldCursorState.AnchorY, x, y) <= maxRange;
        }

        private void ConfirmThrowTarget()
        {
            if (_pendingThrowTarget == null)
                return;
            if(_throwConfirmNeedsRelease && ThrowConfirmHeld())return;
            // A quick choice belongs to the pack. The command also supports
            // ground throws, but a moved item needs a fresh choice there.
            if (_pendingThrowTarget.Origin == ThrowOriginKind.ControllerQuick &&
                !CanQuickThrow(_pendingThrowTarget.Item, out string refusal))
            {
                ExitThrowTargetingToNormal();
                MessageLog.Add(refusal);
                return;
            }
            if(IsMeasuredFollowup && !RefreshMeasuredFollowup())return;

            if(_pendingThrowTarget.Mode==ThrowMode.Measured)
            {
                var intent=_pendingThrowTarget.Intent;
                if(!ThrowingRules.Prepare(PlayerEntity,_pendingThrowTarget.Item,CurrentZone,intent?.Target,
                    intent==null?null:CurrentZone.GetCell(intent.X,intent.Y,CurrentZone.LevelOf(PlayerEntity)),out string reason))
                {MessageLog.Add(reason);return;}
                // Preparation pays now; the retained cursor is the next action,
                // not an automatic second command or another preparation.
                _pendingThrowTarget.PreparedTarget=intent.Target;
                _pendingThrowTarget.PreparationSerial=PlayerEntity.GetPart<ThrowingStatePart>().PreparationSerial;
                _pendingThrowTarget.Mode=ThrowMode.Ordinary;
                _throwConfirmNeedsRelease=true;
                HoldThrowAction();EndTurnAndProcess();SyncHotbarState();
                // FOV refreshes in LateUpdate. Resolve the retained owner on the
                // next input frame, not against pre-NPC-turn visibility here.
                _throwPreviewVersion=-1;
                MessageLog.Add("Measured Throw prepared. Confirm again to throw; cancel to back out. No wait needed.");
                return;
            }

            if (ThrowPayloadResolver.HasHarmfulDose(_pendingThrowTarget.Item))
            {
                var request = new ThrowAttackIntent(this);
                if (request.Preview.Bystanders.Count > 0)
                {
                    _throwAttack = request;
                    OpenAttackConfirmation(request.Preview.Bystanders[0].owner);
                    return;
                }
            }
            CommitAimedThrow();
        }

        private void CommitAimedThrow()
        {
            var result = InventorySystem.ExecuteCommand(
                new ThrowItemCommand(_pendingThrowTarget.Item, _pendingThrowTarget.Intent, _combatRng,
                    _pendingThrowTarget.Mode,_pendingThrowTarget.Focused,_pendingThrowTarget.Launcher),
                PlayerEntity,
                CurrentZone);

            if (!result.Success)
            {
                MessageLog.Add(result.ErrorMessage);
                return;
            }

            if(result.ActionCommitted)HoldThrowAction();
            if(!string.IsNullOrEmpty(result.ErrorMessage))MessageLog.Add(result.ErrorMessage);
            ExitThrowTargetingToNormal();
            _inputState = InputState.WaitingForFxResolution;
            _fxWaitStartedAt = Time.realtimeSinceStartup;
        }

        private void CancelThrowTargeting()
        {
            if (_pendingThrowTarget == null)
            {
                ExitThrowTargetingToNormal();
                return;
            }

            var cancelled = _pendingThrowTarget;
            ExitThrowTargetingToNormal();

            if(cancelled.Origin==ThrowOriginKind.Skill){SyncHotbarState();return;}

            if (cancelled.Origin == ThrowOriginKind.ControllerQuick)
            {
                ShowControllerThrowChoices(cancelled.Item);
                return;
            }

            if (cancelled.Origin == ThrowOriginKind.Inventory)
            {
                OpenInventory();
                InventoryUI?.ReopenItemActionPopupFor(cancelled.Item);
                return;
            }

            RestoreLookModeAt(cancelled.SourceTileX, cancelled.SourceTileY);
        }

        private void ExitThrowTargetingToNormal()
        {
            _throwAttack = null;
            _throwConfirmNeedsRelease=false;
            _throwSelectionActor=null;_throwSelectionZone=null;_throwPreviewVersion=-1;_throwControlsRect=default;
            _pendingThrowTarget = null;
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            ZoneRenderer?.ClearLookSnapshot();
            _inputState = InputState.Normal;
        }

        private void RestoreLookModeAt(int x, int y)
        {
            if (CurrentZone == null || PlayerEntity == null)
                return;

            Cell playerCell = CurrentZone.GetEntityCell(PlayerEntity);
            if (playerCell == null)
                return;

            if (!CurrentZone.InBounds(x, y))
            {
                x = playerCell.X;
                y = playerCell.Y;
            }

            _worldCursorState.Activate(
                WorldCursorMode.Look,
                CurrentZone,
                x,
                y,
                playerCell.X,
                playerCell.Y,
                followMouse: true);

            _lastLookMousePosition = Input.mousePosition;
            _inputState = InputState.LookMode;
            ClampLookCursorToVisibleFrame();
            RefreshLookSnapshot();
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
        }

        // ===== World Action Menu (Phase 4d) =====

        /// <summary>
        /// Decide what look-mode Enter/click should do at (tileX, tileY):
        /// - Cell has a throwable adjacent item → legacy throw popup path.
        /// - Otherwise → open the world action menu with the cell's actions.
        /// This preserves the existing "click adjacent throwable to toss it"
        /// UX while adding the generic action menu for everything else.
        /// </summary>
        private void OpenWorldActionMenuOrThrow(int tileX, int tileY)
        {
            // True entry point #1: the look-mode cursor. The chain must
            // land back in LookMode when it closes, matching every caller
            // here (both are inside HandleLookModeInput).
            var focus=_worldCursorState.FocusCell(PlayerEntity);
            if (CurrentZone?.UpperLayout!=null)
            {
                if (focus==null || !focus.IsVisible || !focus.Explored) return;
                if (focus.Level!=CurrentZone.LevelOf(PlayerEntity))
                {
                    MessageLog.Add("Use the steps to reach the other level.");
                    return;
                }
            }
            _worldActionMenuReturnState = InputState.LookMode;

            // The world action menu is now the single entry point for look-
            // mode clicks. Throwable items surface "Throw" as a menu action
            // (declared by HandlingPart's GetInventoryActions handler); the
            // legacy HasAdjacentThrowableAt pre-emption has been removed so
            // adjacent throwable cells no longer skip the menu.
            OpenWorldActionMenu(tileX, tileY);
        }

        /// <summary>
        /// Open the world action menu for the cell at (tileX, tileY).
        /// Resolves target via <see cref="WorldInteractionSystem.ResolveTarget"/>,
        /// gathers actions, and transitions to the WorldActionMenuOpen state.
        /// If no target or no actions, logs a friendly message and stays in
        /// look mode so the player can pick a different cell.
        /// </summary>
        private void OpenWorldActionMenu(int tileX, int tileY)
        {
            // DIAG [Phase4d] — trace every decision branch.
            if (WorldActionMenuUI == null) return;

            Cell cell = CurrentZone?.GetCell(tileX,tileY,CurrentZone.LevelOf(PlayerEntity));
            if (cell == null)
            {
                MessageLog.Add("There's nothing there.");
                return;
            }

            // Contact cells containing real props or loose items retain the
            // normal individual/pile picker. Bare terrain at a large object's
            // side resolves to that footprint's actual owner instead.
            bool hasLocalObject = false;
            foreach (var occupant in cell.Objects)
            {
                if (occupant != null && !WorldInteractionSystem.IsTerrain(occupant))
                {
                    hasLocalObject = true;
                    break;
                }
            }
            var footprintOwner = MorrowfastSceneRuntime.BlockingOwner(cell);
            if (!hasLocalObject && footprintOwner != null && footprintOwner.HasPart<MorrowfastPropPart>())
            {
                OpenWorldActionMenuFor(footprintOwner, CurrentZone.GetEntityCell(footprintOwner), includeBackRow: false);
                return;
            }
            Entity target = WorldInteractionSystem.ResolveTarget(cell, PlayerEntity);
            if (target == null)
            {
                if (WorldInteractionSystem.CanBuildCampfire(PlayerEntity, CurrentZone, cell))
                {
                    WorldActionMenuUI.Open(PlayerEntity, null, cell,
                        new List<InventoryAction> { WorldInteractionSystem.CampfireBuildingRow() }, CurrentZone, title: "Empty ground");
                    _inputState = InputState.WorldActionMenuOpen;
                    EnterCenteredPopupOverlayView();
                    return;
                }
                MessageLog.Add(WorldInteractionSystem.DescribeCell(cell, CurrentZone));
                return;
            }

            // Stacked cell → the PILE SUMMARY: "take items (N)" / examine /
            // "<< everything here". Not the raw one-row-per-object picker,
            // which this used to open directly: a heap of loot is something
            // the player wants to TAKE, and a wall of item names with no
            // take verb on any of them made the commonest case (a dead NPC's
            // drops) the most awkward. The per-object picker is still one
            // keystroke away for the things that are not simple loot.
            if (WorldInteractionSystem.IsPileCell(cell, PlayerEntity))
            {
                var subject = WorldInteractionSystem.SeatedSpeaker(cell, PlayerEntity)
                    ?? WorldInteractionSystem.WorkingResident(cell, PlayerEntity)
                    ?? WorldInteractionSystem.CompostFind(cell, PlayerEntity);
                if (subject != null)
                {
                    OpenWorldActionMenuFor(subject, cell, includeBackRow: true);
                    return;
                }
                var pileRows = WorldMenuLayout.Pile(cell, PlayerEntity);
                if (pileRows.Count > 0)
                {
                    WorldActionMenuUI.Open(PlayerEntity, target, cell, pileRows, CurrentZone,
                        isPileSummary: true);
                    _inputState = InputState.WorldActionMenuOpen;
                    EnterCenteredPopupOverlayView();
                    return;
                }
            }

            OpenWorldActionMenuFor(target, cell, includeBackRow: false);
        }

        private readonly Stack<WorldActionReaderContext> _worldMenuParents = new();
        private const string TakeOneWorldCommand = "TakeOne";

        private void AddTakeOneAction(List<InventoryAction> actions, Entity target, Cell cell)
        {
            int take = actions.FindIndex(action => action.Command == "Take" && !action.IsDisabled);
            if (take < 0 || actions.Exists(action => action.Command == TakeOneWorldCommand)
                || cell?.ParentZone != CurrentZone || CurrentZone?.GetEntityCell(target) != cell
                || !TakeOneCommand.CanOffer(PlayerEntity, CurrentZone, target)) return;
            actions.Insert(take + 1, new InventoryAction("TakeOne", "take one", TakeOneWorldCommand)
            { Hint = "Take one from this stack. The rest stays here." });
        }

        private void LeaveWorldMenuGroup()
        {
            if (_worldMenuParents.Count > 0)
                RestoreWorldActionReader(_worldMenuParents.Pop());
            else
            {
                ExitCenteredPopupOverlayViewToGameplay();
                _inputState = _worldActionMenuReturnState;
            }
        }

        /// <summary>Opens the list of rows a grouped row stands for, titled by its heading, or goes back from that list to the menu it came from.</summary>
        private void OpenToolGroupMenu(InventoryAction action, Entity target, Cell cell)
        {
            if (action.Command.StartsWith(WorldInteractionSystem.ToolGroupBackPrefix, StringComparison.Ordinal))
            {
                LeaveWorldMenuGroup();
                return;
            }
            string heading = WorldInteractionSystem.ToolGroupHeading(action.Command);
            if (WorldActionMenuUI == null) return;
            var previous = BuildReaderContext(WorldActionMenuUI, action);
            var rows = WorldMenuLayout.Children(cell, PlayerEntity, heading, target, previous.GroupFromPile);
            if (rows.Count <= 1)
            {
                MessageLog.Add("There is nothing left to choose here.");
                if (_worldMenuParents.Count > 0)
                    RestoreWorldActionReader(previous);
                else
                {
                    WorldActionMenuUI.HideForReader();
                    _inputState = _worldActionMenuReturnState;
                }
                return;
            }
            _worldMenuParents.Push(previous);
            WorldActionMenuUI.Open(PlayerEntity, target, cell, rows, CurrentZone, false, WorldMenuLayout.Title(heading));
            _inputState = InputState.WorldActionMenuOpen;
            EnterCenteredPopupOverlayView();
        }

        /// <summary>Opens the individual objects in the cell from "everything here".</summary>
        private void OpenTargetPicker(Cell cell)
        {
            if (WorldActionMenuUI == null || cell == null) return;

            Entity target = WorldInteractionSystem.ResolveTarget(cell, PlayerEntity);
            if (target == null)
            {
                MessageLog.Add(WorldInteractionSystem.DescribeCell(cell, CurrentZone));
                _inputState = _worldActionMenuReturnState;
                return;
            }

            var pickerRows = WorldInteractionSystem.BuildTargetPickerActions(cell, PlayerEntity);
            if (pickerRows.Count == 0)
            {
                OpenWorldActionMenuFor(target, cell, includeBackRow: false);
                return;
            }

            WorldActionMenuUI.Open(PlayerEntity, target, cell, pickerRows, CurrentZone);
            _inputState = InputState.WorldActionMenuOpen;
            EnterCenteredPopupOverlayView();
        }

        /// <summary>
        /// Open the world-action menu showing one entity's actions. When
        /// <paramref name="includeBackRow"/> is true (entered from the
        /// "what's here" picker), a bottom row returns to the picker.
        /// </summary>
        private void OpenWorldActionMenuFor(Entity target, Cell cell, bool includeBackRow)
        {
            if (WorldActionMenuUI == null || target == null) return;

            // Actor-aware gather: stations add in-menu crafting toggle rows
            // for the player's carried items (M3-L3 live-playtest finding).
            var actions = WorldMenuLayout.Target(target, cell, PlayerEntity);
            AddTakeOneAction(actions, target, cell);
            if (actions.Count == 0)
            {
                MessageLog.Add(WorldInteractionSystem.DescribeCell(cell, CurrentZone));
                // Land wherever the chain's true entry point said to — see
                // _worldActionMenuReturnState.
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Terrain stacks are not loot piles, but their lower owners can
            // carry the hazard/service the player needs to inspect. Reuse the
            // actual picker rows so one selectable owner stays a direct menu.
            if ((includeBackRow || WorldInteractionSystem.BuildTargetPickerActions(cell, PlayerEntity).Count > 1)
                && !actions.Exists(a => a.Command == WorldInteractionSystem.PickCellCommand))
            {
                actions.Add(new InventoryAction(
                    "PickCell", "<< everything here",
                    WorldInteractionSystem.PickCellCommand, '\0', 0));
            }

            WorldActionMenuUI.Open(PlayerEntity, target, cell, actions, CurrentZone);
            _inputState = InputState.WorldActionMenuOpen;
            EnterCenteredPopupOverlayView(); // swap to popup camera so the menu is actually visible
        }

        /// <summary>
        /// Process input while the world action menu is open. Delegates to
        /// the UI for key handling, polls for a resolved selection or
        /// cancellation, and executes the chosen action on the target.
        /// </summary>
        private void HandleWorldActionMenuInput()
        {
            if (WorldActionMenuUI == null)
            {
                // UI disappeared mid-state — bail cleanly back to wherever
                // this chain started.
                _inputState = _worldActionMenuReturnState;
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.F1))
            {
                OpenWorldActionDetailsReader();
                return;
            }
            WorldActionMenuUI.HandleInput();

            if (WorldActionMenuUI.SelectionCancelled)
            {
                WorldActionMenuUI.ConsumeSelection();
                LeaveWorldMenuGroup();
                return;
            }

            if (!WorldActionMenuUI.SelectionMade) return;

            var action = WorldActionMenuUI.SelectedAction;
            var target = WorldActionMenuUI.SelectedTarget;
            var cell = WorldActionMenuUI.SelectedCell;
            bool isPile = WorldActionMenuUI.SelectedCellIsPile;
            _worldActionKeyToRelease = WorldActionMenuUI.SelectedActivationKey;
            WorldActionMenuUI.ConsumeSelection();

            ExecuteWorldActionSelection(action, target, cell, isPile);
        }

        /// <summary>
        /// Does this world-menu command require the player to actually be
        /// next to (or on) the target? Everything that ACTS does. The
        /// exemptions are looking (Examine — look mode exists to look at
        /// distant things) and the menu's own navigation/inert rows,
        /// plus crafting-mark toggles, which act on CARRIED items.
        /// Public and pure so the contract is pinnable by EditMode tests
        /// without instantiating the input MonoBehaviour.
        /// </summary>
        public static bool ActionRequiresReach(string command)
        {
            if (string.IsNullOrEmpty(command)) return false;
            if (command == "Examine") return false;
            if (command == "CraftNoop") return false;
            if (command == WorldInteractionSystem.PickCellCommand) return false;
            if (command.StartsWith(WorldInteractionSystem.PickTargetCommandPrefix, StringComparison.Ordinal)) return false;
            if (command.StartsWith(CraftingMarkPart.ToggleCommandPrefix, StringComparison.Ordinal)) return false;
            if (WorldInteractionSystem.IsToolGroupCommand(command)) return false;   // opening or leaving a list of tool rows is menu navigation; the rows inside act, and are checked
            return true;
        }

        /// <summary>
        /// Run the selected action. Handles three cases:
        /// - Pile-cell Examine: log cell description instead of target's
        ///   individual Examine (matches user spec: pile summary for piles).
        /// - Chat: fire the command; if ConversationManager.IsActive after,
        ///   open the dialogue UI and transition to DialogueOpen.
        /// - Everything else: fire the InventoryAction event on the target.
        /// After the action runs, returns to LookMode so the player can
        /// keep poking at the world without having to re-enter look mode.
        /// </summary>
        private void ExecuteWorldActionSelection(
            InventoryAction action, Entity target, Cell cell, bool isPileCell)
        {
            if (action?.Command == FieldworkActions.TillCommand && !action.IsDisabled)
            {
                _worldMenuParents.Clear();
                ExitCenteredPopupOverlayViewToGameplay();
                _inputState = _worldActionMenuReturnState;
                var hoe = FieldworkActions.FindHoe(PlayerEntity, CurrentZone);
                if (FieldworkActions.Till(PlayerEntity, hoe, CurrentZone, cell))
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("World.TillSoil");
                }
                else MessageLog.Add("You need a sound hoe and clear, untilled soil beside you.");
                return;
            }
            if (action?.Command == WorldInteractionSystem.BuildCampfireCommand && !action.IsDisabled)
            {
                _worldMenuParents.Clear();
                ExitCenteredPopupOverlayViewToGameplay();
                _inputState = _worldActionMenuReturnState;
                if (WorldInteractionSystem.CanBuildCampfire(PlayerEntity, CurrentZone, cell)
                    && EntityFactory?.CreateEntity("FieldCampfire") is { } fire
                    && WorldInteractionSystem.CanBuildCampfire(PlayerEntity, CurrentZone, cell)
                    && CurrentZone.AddEntity(fire, cell.X, cell.Y))
                {
                    MessageLog.Add("You build an unlit campfire.");
                    EndTurnAndProcess();
                    RequestZoneRedraw("World.BuildCampfire");
                }
                else MessageLog.Add("Build the campfire on empty ground beside you.");
                return;
            }
            if (action == null || target == null)
            {
                _worldMenuParents.Clear();
                ExitCenteredPopupOverlayViewToGameplay();
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Restore gameplay camera BEFORE running the action — some
            // downstream actions (Chat → OpenDialogue, OpenContainer →
            // loot UI, Throw → throw popup) re-enter the overlay view
            // themselves for their own popup.
            ExitCenteredPopupOverlayViewToGameplay();

            // Defensive: the menu never selects a disabled row, but a caller that does must still get the reason and nothing else.
            if (action.IsDisabled)
            {
                WorldActionMenuUI.ReportDisabled(action);
                _inputState = _worldActionMenuReturnState;
                return;
            }

            bool marking = action.Command?.StartsWith(CraftingMarkPart.ToggleCommandPrefix, StringComparison.Ordinal) == true;
            if (!WorldInteractionSystem.IsToolGroupCommand(action.Command) && !marking)
                _worldMenuParents.Clear();

            if (!action.IsWorldTargetAvailable(CurrentZone, cell)
                || action.Drench is { } soak && (soak.Item != action.Via || soak.Contact != cell
                    || soak.Command != action.Command || !soak.IsCurrent(PlayerEntity, CurrentZone)))
            {
                MessageLog.Add(action.Drench == null ? "That target is no longer visible on this tile."
                    : "The situation changed. Choose your target again.");
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // The pile's default owner can be a dropped item or a corpse.
            // Keep the ordinary conversation path, bound to the speaker we showed.
            if (action.Command == "Chat" && action.VisibleWorldTarget is { } speaker)
            {
                if (!isPileCell || WorldInteractionSystem.PileSpeaker(cell, PlayerEntity) != speaker)
                {
                    MessageLog.Add("You can no longer speak with them here.");
                    _inputState = _worldActionMenuReturnState;
                    return;
                }
                target = speaker;
            }
            if (action.Drench is { NeedsConfirmation: true } drench)
            {
                BeginDrenchConfirmation(drench);
                return;
            }
            if (action.Command == LoadoutKeeperPart.Command)
            {
                if (!LoadoutKeeperPart.CanServe(PlayerEntity, target, out string loadoutReason))
                {
                    MessageLog.Add(loadoutReason);
                    _inputState = _worldActionMenuReturnState;
                    return;
                }
                OpenInventory();
                InventoryUI?.OpenLoadouts(target);
                return;
            }

            // Special case: "what's here" picker row — open the picked
            // entity's own action menu, with a back row to the picker.
            if (action.Command.StartsWith(WorldInteractionSystem.PickTargetCommandPrefix, StringComparison.Ordinal))
            {
                string targetId = action.Command.Substring(WorldInteractionSystem.PickTargetCommandPrefix.Length);
                Entity picked = WorldInteractionSystem.FindInCell(cell, targetId);
                if (picked != null)
                {
                    OpenWorldActionMenuFor(picked, cell,
                        includeBackRow: WorldInteractionSystem.IsPileCell(cell, PlayerEntity));
                }
                else
                {
                    _inputState = _worldActionMenuReturnState;
                }
                return;
            }

            // Special case: back row — open the "what's here" picker.
            // OpenTargetPicker, NOT OpenWorldActionMenu: on a pile cell the
            // latter now opens the pile SUMMARY, which is where this row was
            // selected from, so routing there would just reopen the same
            // menu and the row would do nothing.
            if (action.Command == WorldInteractionSystem.PickCellCommand)
            {
                if (cell != null)
                    OpenTargetPicker(cell);
                else
                    _inputState = _worldActionMenuReturnState;
                return;
            }

            // A grouped row ("set down a kit here (6) >>") opens the list of its rows; the list's "back" row returns to the menu it came from.
            if (WorldInteractionSystem.IsToolGroupCommand(action.Command))
            {
                OpenToolGroupMenu(action, target, cell);
                return;
            }

            // Playtest bug: this menu is reachable from LOOK MODE, whose
            // cursor can sit anywhere on the map — and only Break carried
            // a reach check, so the player could open chests, chat, draw
            // water, throw distant items, and pocket loot from across the
            // zone. Everything that ACTS requires being there; menu
            // navigation and Examine stay rangeless (examining at a
            // distance is what look mode IS).
            Entity reachTarget = action.VisibleWorldTarget ?? target;
            if (ActionRequiresReach(action.Command)
                && !DestructionSystem.IsWithinStrikeReach(PlayerEntity, reachTarget, CurrentZone))
            {
                MessageLog.Add($"{reachTarget.GetDisplayName()} is out of reach.");
                _inputState = _worldActionMenuReturnState;
                return;
            }

            if (action.Command is WorldInteractionSystem.AscendStairs or WorldInteractionSystem.DescendStairs)
            {
                _inputState = _worldActionMenuReturnState;
                bool down = action.Command == WorldInteractionSystem.DescendStairs;
                if (cell?.ParentZone != CurrentZone ||
                    !WorldInteractionSystem.CanClimbHere(action.VisibleWorldTarget, cell, PlayerEntity, down))
                {
                    MessageLog.Add("You cannot climb here now.");
                    return;
                }
                if (!TryBlockTravel()) TravelFromStairs(down, cell);
                return;
            }

            // The single "move" row of a set-down kit: choose the cell on the map first (green fits, red does not); the move itself is a declared-time command run on confirm.
            if (action.Command.StartsWith(HeldFixtureActions.PickMovePrefix, StringComparison.Ordinal))
            {
                if (!BeginMoveTargeting(target)) _inputState = _worldActionMenuReturnState;
                return;
            }

            // Declared time (spec S3): a row that states its own turn cost runs in the shared command transaction and bypasses the
            // legacy command chains below, so a new command needs no edit to them. Unspecified rows fall through unchanged.
            if (action.Time != ActionTime.Unspecified && !action.IsDisabled && !string.IsNullOrEmpty(action.Command))
            {
                var declared = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(action.Via ?? target, action.Command, cell), PlayerEntity, CurrentZone);
                if (declared.Success)
                {
                    if (action.Time == ActionTime.OneAction) EndTurnAndProcess();
                    if (!ActionMarkedItsCells(action.Via ?? target,action.Command))
                        RequestZoneRedraw("World.DeclaredAction");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Special case: "take items (N)" → the persistent pickup list.
            // PickupUI already implements exactly the loop wanted here:
            // Enter takes the highlighted item, the item leaves the list,
            // THE LIST STAYS OPEN, and it closes only when empty or on
            // Escape (PickupUI.PickupItem / HandleInput). Tab takes
            // everything at once. Reusing it means the pile flow and the
            // standalone pickup key share one tested implementation.
            if (action.Command == WorldInteractionSystem.ViewPileCommand)
            {
                var pileItems = InventorySystem.GetTakeableItemsInCell(cell, PlayerEntity);
                if (pileItems.Count == 0)
                {
                    MessageLog.Add("There's nothing here to pick up.");
                    _inputState = _worldActionMenuReturnState;
                    return;
                }
                OpenPickupAt(pileItems, cell);
                // OpenPickup transitions to PickupOpen and enters the
                // overlay camera itself; ClosePickup ends the turn if
                // anything was actually taken.
                return;
            }

            // Special case: inert section-header rows in the crafting-station
            // menus — selecting one just reopens the menu unchanged.
            if (action.Command == "CraftNoop")
            {
                // Reopen the STATION's menu directly (not the cell picker —
                // the station may share its cell with loot).
                if (target != null && cell != null)
                    OpenWorldActionMenuFor(target, cell,
                        includeBackRow: WorldInteractionSystem.IsPileCell(cell, PlayerEntity));
                else
                    _inputState = _worldActionMenuReturnState;
                return;
            }

            // Special case: crafting-station toggle rows (M3-L3). Toggle the
            // set-aside mark on the referenced carried item, then REOPEN the
            // menu on the same cell so it behaves as a multi-select picker —
            // the rebuilt rows show the updated [x]/[ ] state.
            if (action.Command.StartsWith(CraftingMarkPart.ToggleCommandPrefix, StringComparison.Ordinal))
            {
                string itemId = action.Command.Substring(CraftingMarkPart.ToggleCommandPrefix.Length);
                Entity carried = PlayerEntity?.GetPart<InventoryPart>()?.Objects
                    .Find(it => it != null && it.ID == itemId);
                if (carried != null)
                {
                    InventorySystem.ExecuteCommand(
                        new ToggleCraftMarkCommand(carried), PlayerEntity, CurrentZone);
                }

                if (target != null && cell != null)
                {
                    if (WorldActionMenuUI.ToolGroupHeading != null)
                    {
                        RestoreWorldActionReader(BuildReaderContext(WorldActionMenuUI, action));
                        return;
                    }
                    // Reopen the STATION's menu with refreshed [x]/[ ] rows —
                    // directly, not via the cell picker (the station may
                    // share its cell with dropped loot).
                    OpenWorldActionMenuFor(target, cell,
                        includeBackRow: WorldInteractionSystem.IsPileCell(cell, PlayerEntity));
                    if (target.HasPart<ForgePart>()) WorldActionMenuUI.RestoreHighlight(action);
                }
                else
                {
                    _inputState = _worldActionMenuReturnState;
                }
                return;
            }

            // Examine is free, but stale menus cannot reveal an old owner or hidden cell.
            // A pile summary and an explicitly selected owner remain distinct snapshots.
            if (action.Command == "Examine")
            {
                OpenWorldExamineReader(target, cell, isPileCell);
                return;
            }

            // Special case: Throw → route to the throw popup with the target
            // item and its cell coords. The throw popup handles aim + confirm;
            // we don't fire an InventoryAction event here because the throw
            // command needs a target cell the player hasn't picked yet.
            if (action.Command == "Throw")
            {
                var pos = CurrentZone.GetEntityPosition(target);
                if (pos.x < 0 || pos.y < 0)
                {
                    MessageLog.Add($"{target.GetDisplayName()} can't be thrown from here.");
                    _inputState = _worldActionMenuReturnState;
                    return;
                }
                OpenWorldThrowActionPopup(target, pos.x, pos.y);
                // OpenWorldThrowActionPopup transitions to ThrowPopupOpen and
                // re-enters the overlay camera itself.
                return;
            }

            // Special case: Take → the exact same command path (and failure
            // messaging: strength gate, "you can't carry that") the
            // standalone pickup key (G / ,) already uses, so picking a sword
            // up through the interact menu behaves identically to standing
            // on it and pressing G. This is what makes PhysicsPart's "Take"
            // row (see PhysicsPart.HandleGetInventoryActions) more than a
            // label — without this branch it would fall into the generic
            // InventoryAction dispatch below, which no Part listens for.
            if (action.Command == "Take" || action.Command == TakeOneWorldCommand)
            {
                bool pickedUp = action.Command == TakeOneWorldCommand
                    ? TryTakeOneViaCommand(target) : TryPickupViaCommand(target);
                if (pickedUp)
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("Inventory.Pickup");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Clearing is a real turn only on successful simulation mutation. The
            // generic inventory event path deliberately has no turn cost, so this
            // belongs beside Take/Break and cannot be dispatched through that path.
            if (EndingSpine.IsWorldCommand(action.Command))
            {
                if (EndingSpine.TryWorldAction(target, PlayerEntity, CurrentZone, action.Command, out int enactCost) && enactCost > 0)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                RequestZoneRedraw("Ending.Enact");
                return;
            }
            if (EndingRoutes.IsWorldCommand(action.Command))
            {
                if (EndingRoutes.TryWorldAction(target, PlayerEntity, CurrentZone, action.Command, out int routeCost) && routeCost > 0)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                RequestZoneRedraw("Ending.Route");
                return;
            }
            if (StillleafCustody.IsWorldCommand(action.Command))
            {
                if (StillleafCustody.TryWorldAction(target, PlayerEntity, CurrentZone, action.Command, out int sealCost) && sealCost > 0)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                RequestZoneRedraw("Stillleaf.Reseal");
                return;
            }
            if (action.Command == WorldInteractionSystem.StrikeCalmedCommand)
            {
                if (cell?.ParentZone == CurrentZone && WorldInteractionSystem.CanStrikeCalmed(PlayerEntity, target, cell))
                {
                    if (WarnGuestStrike(target, ContactKind.BreakCalm, cell)) return;
                    StrikeContact(target);
                }
                else MessageLog.Add("That attack is no longer available.");
                _inputState = _worldActionMenuReturnState;
                return;
            }
            if (MorrowfastQuests.IsWorldCommand(action.Command))
            {
                if (MorrowfastQuests.TryWorldAction(target, PlayerEntity, CurrentZone, action.Command, out int cost) && cost > 0)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                RequestZoneRedraw("Morrowfast.QuestAction");
                return;
            }
            if (action.Command == DoorPart.OpenCommand || action.Command == DoorPart.CloseCommand)
            {
                if (target.GetPart<DoorPart>()?.TrySetOpen(PlayerEntity, CurrentZone, action.Command == DoorPart.OpenCommand) == true)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                return;
            }
            if (action.Command == MorrowfastPropPart.ClearCommand || action.Command == MorrowfastPropPart.RoofCommand
                || action.Command == MorrowfastDoorPart.OpenCommand || action.Command == MorrowfastDoorPart.CloseCommand)
            {
                bool changed = false;
                if (action.Command == MorrowfastPropPart.ClearCommand)
                    changed = target.GetPart<MorrowfastPropPart>()?.TryRemove(PlayerEntity, CurrentZone) == true;
                else if (action.Command == MorrowfastPropPart.RoofCommand)
                {
                    var prop = target.GetPart<MorrowfastPropPart>();
                    changed = prop != null && prop.TrySetRoofLifted(PlayerEntity, CurrentZone, !MorrowfastSceneRuntime.IsRoofLifted(CurrentZone, prop.ComponentId));
                }
                else changed = target.GetPart<MorrowfastDoorPart>()?.TrySetOpen(PlayerEntity, CurrentZone, action.Command == MorrowfastDoorPart.OpenCommand) == true;
                if (changed) EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                return;
            }
            if (action.Command == FellingScenePropPart.ClearCommand)
            {
                if (target.GetPart<FellingScenePropPart>()?.TryClear(PlayerEntity, CurrentZone) == true)
                    EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Special case: Break → one swing at a non-living thing. Needs
            // the zone and the combat RNG, neither of which reaches a Part
            // through the InventoryAction event, so it is dispatched here
            // rather than handled inside DestructiblePart.
            //
            // The menu stays CLOSED afterwards rather than reopening: one
            // press is one swing, so the player can see the message log and
            // decide whether to keep going.
            if (action.Command == DestructiblePart.BreakCommand)
            {
                // Reach is enforced by the unified gate above — Break was
                // the ONLY guarded action until the playtest found the
                // others weren't.
                // Melee-bypass fix: same seam as bump-to-break.
                DestructionSystem.StrikeStructure(
                    target, PlayerEntity, CurrentZone, _combatRng);
                EndTurnAndProcess();
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Seating is a paid action only after the shared transaction commits.
            // Post-action refusals restore the seat/effect and leave time unchanged.
            if (action.Command == PlayerSeatService.SitCommand || action.Command == PlayerSeatService.StandCommand)
            {
                var seatResult = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target, action.Command), PlayerEntity, CurrentZone);
                if (seatResult.Success)
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("Furniture.PlayerSeat");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            if (LocalGatheringClaimPart.IsCommand(action.Command) || CookIntroductionPart.IsCommand(action.Command))
            {
                var social = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target, action.Command), PlayerEntity, CurrentZone);
                if (social.Success && !LocalGatheringClaimPart.IsReadOnlyCommand(action.Command))
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("World.LocalPermission");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Companion inspection is free. Transfers and equipment use the
            // same receipt as ordinary inventory actions and pay only on commit.
            if (CompanionManagementActions.IsCommand(action.Command))
            {
                var result = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target, action.Command), PlayerEntity, CurrentZone);
                if (result.Success && !CompanionManagementActions.IsReadOnlyCommand(action.Command))
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("Companion.Management");
                }
                _inputState = _worldActionMenuReturnState;
                // Look mode handles input before the normal announcement poll.
                // Open this committed read now, preserving its actual return context.
                if (result.Success && CompanionManagementActions.IsReadOnlyCommand(action.Command))
                    TryOpenAnnouncement();
                return;
            }

            // World resource actions join the same inventory transaction.
            // Only committed harvesting, repair, work or watering costs a turn.
            if (action.Command == "Harvest" || action.Command == "HarvestCultivatedCrop"
                || action.Command == RepairablePart.RepairCommand
                || FieldWorkRigRules.IsRig(target) && FieldWorkRigRules.IsWorkshopCommand(action.Command)
                || action.Command == TrapJammingPart.JamCommand
                || action.Command == BotanicalInkDeskPart.PrepareCommand
                || OilStrainingPart.IsCommand(action.Command)
                || ContainedLiquidSourcePart.IsRecovery(action.Command)
                || action.Command == SoddenPreparationPart.PrepareCommand
                || action.Command == KitchenBatchPart.StartCommand
                || CropWateringService.IsCommand(action.Command)
                || WorldResourceActions.IsCommand(action.Command)
                || PreparationActions.IsCommand(action.Command)
                || SecondExplorationActions.IsCommand(action.Command))
            {
                var localRoot=action.Command=="Harvest" && TracksActionCells()
                    && target?.GetPart<HarvestablePart>()?.MarksPlantRemoval(CurrentZone)==true ? CurrentZone : null;
                var harvest = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target, action.Command), PlayerEntity, CurrentZone);
                if (harvest.Success)
                {
                    EndTurnAndProcess();
                    if (localRoot==null || CurrentZone!=localRoot || target.SpatialZone!=null || !TracksActionCells())
                        RequestZoneRedraw("World.Harvest");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // The physical intake counterfoil joins the outer command receipt.
            // Only a committed certification costs a turn; refusal or rollback is free.
            if (action.Command == CurationIntakePart.CertifyCommand)
            {
                var certification = InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target, action.Command), PlayerEntity, CurrentZone);
                if (certification.Success)
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("Curation.Certified");
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Regional deliveries must join the same native command transaction
            // as inventory actions, including AfterInventoryAction rollback.
            // Keep the existing zero-turn C-action policy; ordinary world verbs
            // continue through their unchanged branches below.
            if (action.Command.StartsWith("RegionalRequest:", StringComparison.Ordinal))
            {
                var request = new PerformInventoryActionCommand(target, action.Command);
                if (action.Command == "RegionalRequest:read")
                    request.OnReading = sheet => MessageLog.AddPresentedAnnouncement("Read request · " + sheet.Title, sheet);
                var reader = PlayerEntity;
                var result = InventorySystem.ExecuteCommand(request, reader, CurrentZone);
                if (result.Success)
                {
                    RequestZoneRedraw("RegionalRequest.Action");
                    // The free preview returns to Read. Accepting, delivering and
                    // releasing each require a fresh choice on the rebuilt menu.
                    if (action.Command == "RegionalRequest:read" && _inputState == InputState.WorldActionMenuOpen
                        && WorldActionMenuUI != null && WorldActionMenuUI.SelectedTarget == target
                        && WorldActionMenuUI.SelectedCell == cell && TryOpenAnnouncement())
                    {
                        _worldActionReader = BuildReaderContext(WorldActionMenuUI, action);
                        _worldActionReader.RequestReader = reader;
                        return;
                    }
                }
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // An old Unlock row must still refer to a locked object on this tile.
            // Reach alone also accepts a target that moved to another adjacent tile.
            var worldLock = action.Command == "Unlock" ? target.GetPart<LockPart>() : null;
            if (worldLock != null && (!worldLock.IsLocked || cell?.ParentZone != CurrentZone
                || WorldInteractionSystem.FindInCell(cell, target.ID) != target))
            {
                MessageLog.Add("That lock is no longer available here.");
                _inputState = _worldActionMenuReturnState;
                return;
            }

            // Fire the InventoryAction event on the target. Parts that
            // declared this command handle it: ExaminablePart for Examine,
            // ContainerPart for OpenContainer, ConversationPart for Chat,
            // etc.
            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Command", action.Command);
            e.SetParameter("Actor", (object)PlayerEntity);
            // Zone context for handlers whose commands need adjacency gates
            // (crafting stations, M3-L3). Additive: existing handlers ignore it.
            e.SetParameter("Zone", (object)CurrentZone);
            target.FireEventAndRelease(e);

            // LockPart handles missing keys too. Only an actual unlock costs a turn, as on bump.
            if (worldLock is { IsLocked: false })
            {
                EndTurnAndProcess();
                RequestZoneRedraw("Door.Unlocked");
            }

            // If Chat started a conversation, open the dialogue UI —
            // ConversationPart doesn't open it itself.
            if (ConversationManager.IsActive)
            {
                OpenDialogue();
                return;
            }

            // Open storage even when empty so the player can put things in.
            // ContainerPart has already logged the open message and fired
            // its "OpenContainer" sub-event.
            if (action.Command == "OpenContainer")
            {
                var containerPart = target.GetPart<ContainerPart>();
                if (containerPart != null && !containerPart.IsLocked && containerPart.AllowsCleanAccess
                    && containerPart.RepairAccessFailure(PlayerEntity, CurrentZone) == null
                    && (containerPart.Contents.Count > 0 || containerPart.OffersStorageView))
                {
                    OpenContainerLoot(target, containerPart);
                    return;
                }
            }

            _inputState = _worldActionMenuReturnState;
        }

        /// <summary>
        /// Open the container's contents and pack storage views.
        /// </summary>
        private void OpenContainerLoot(Entity container, ContainerPart containerPart)
        {
            if (PickupUI == null || container == null || containerPart == null) return;
            if (containerPart.Contents.Count == 0 && !containerPart.OffersStorageView) return;

            EnterCenteredPopupOverlayView();
            PickupUI.PlayerEntity = PlayerEntity;
            PickupUI.CurrentZone = CurrentZone;
            PickupUI.Open(containerPart.Contents, container);
            _inputState = InputState.PickupOpen;
        }

        private bool TryOpenWorldThrowPopup(int tileX, int tileY)
        {
            Cell actorCell = CurrentZone?.GetEntityCell(PlayerEntity);
            if (actorCell == null)
                return false;

            if (!IsSameOrCardinalAdjacent(actorCell.X, actorCell.Y, tileX, tileY))
                return false;

            var throwableItems = GetVisibleThrowableWorldItems(tileX, tileY);
            if (throwableItems.Count == 0)
            {
                MessageLog.Add("Nothing here can be thrown.");
                return true;
            }

            if (throwableItems.Count == 1)
            {
                OpenWorldThrowActionPopup(throwableItems[0], tileX, tileY);
                return true;
            }

            OpenWorldThrowSourcePicker(throwableItems, tileX, tileY);
            return true;
        }

        private List<Entity> GetVisibleThrowableWorldItems(int tileX, int tileY)
        {
            var result = new List<Entity>();
            Cell cell = CurrentZone?.GetCell(tileX,tileY,CurrentZone.LevelOf(PlayerEntity));
            if (cell == null || !cell.IsVisible || !cell.Explored)
                return result;

            for (int i = cell.Objects.Count - 1; i >= 0; i--)
            {
                Entity item = cell.Objects[i];
                if (item == null || item == PlayerEntity)
                    continue;

                if (!ThrowTrajectory.IsKnownOwner(cell, item))
                    continue;

                if (HandlingService.CanThrow(PlayerEntity, item, out _))
                    result.Add(item);
            }

            return result;
        }

        private static bool IsSameOrCardinalAdjacent(int x1, int y1, int x2, int y2)
        {
            return Math.Abs(x2 - x1) + Math.Abs(y2 - y1) <= 1;
        }

        private void OpenWorldThrowSourcePicker(List<Entity> items, int tileX, int tileY)
        {
            _throwPopup = new ThrowPopupState
            {
                Kind = ThrowPopupKind.SourcePicker,
                Title = "Choose an object",
                SourceTileX = tileX,
                SourceTileY = tileY,
                CursorIndex = 0,
                ScrollOffset = 0
            };

            for (int i = 0; i < items.Count; i++)
            {
                _throwPopup.Options.Add(new ThrowPopupOption
                {
                    Item = items[i],
                    Label = items[i].GetDisplayName()
                });
            }

            OpenThrowPopup();
        }

        private void OpenWorldThrowActionPopup(Entity item, int tileX, int tileY)
        {
            if (item == null)
                return;

            _throwPopup = new ThrowPopupState
            {
                Kind = ThrowPopupKind.ActionPicker,
                Title = item.GetDisplayName(),
                SourceTileX = tileX,
                SourceTileY = tileY,
                SelectedItem = item,
                CursorIndex = 0,
                ScrollOffset = 0
            };

            _throwPopup.Options.Add(new ThrowPopupOption
            {
                Item = item,
                Label = LocalGatheringClaims.WarningFor(PlayerEntity, item, CurrentZone) != null
                    ? "throw (Nella's tied reserve)" : "throw"
            });

            OpenThrowPopup();
        }

        private void OpenThrowPopup()
        {
            if (_throwPopup == null)
                return;

            _inputState = InputState.ThrowPopupOpen;
            EnterCenteredPopupOverlayView();
            RenderThrowPopup();
        }

        private void HandleThrowPopupInput()
        {
            if (_throwPopup == null)
            {
                CloseThrowPopup();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                CloseThrowPopup();
                return;
            }

            if (UseAuxiliaryLedger ? LedgerModalView.ReadPointer(out _) : Input.GetMouseButtonDown(0))
            {
                int clickedRow = GetThrowPopupRowAtMouse();
                if (clickedRow >= 0)
                {
                    _throwPopup.CursorIndex = clickedRow;
                    ExecuteThrowPopupSelection();
                    return;
                }

                CloseThrowPopup();
                return;
            }

            if ((InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K)) && _throwPopup.CursorIndex > 0)
            {
                _throwPopup.CursorIndex--;
                ClampThrowPopupScroll();
                RenderThrowPopup();
                return;
            }

            if ((InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J)) && _throwPopup.CursorIndex < _throwPopup.Options.Count - 1)
            {
                _throwPopup.CursorIndex++;
                ClampThrowPopupScroll();
                RenderThrowPopup();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                ExecuteThrowPopupSelection();
                return;
            }
        }

        private void ExecuteThrowPopupSelection()
        {
            if (_throwPopup == null || _throwPopup.CursorIndex < 0 || _throwPopup.CursorIndex >= _throwPopup.Options.Count)
                return;

            if(_throwPopup.Launcher!=null)
            {
                var picker=_throwPopup;
                CloseThrowPopup();
                BeginThrowTargeting(picker.Options[picker.CursorIndex].Item,ThrowOriginKind.Skill,
                    picker.SourceTileX,picker.SourceTileY,true,picker.Launcher);
                _throwConfirmNeedsRelease=true;
                return;
            }
            if(_throwPopup.Kind==ThrowPopupKind.SkillPicker){ExecuteThrowSkillSelection();return;}

            if (_throwPopup.Kind == ThrowPopupKind.SourcePicker)
            {
                Entity selectedItem = _throwPopup.Options[_throwPopup.CursorIndex].Item;
                int sourceX = _throwPopup.SourceTileX;
                int sourceY = _throwPopup.SourceTileY;
                OpenWorldThrowActionPopup(selectedItem, sourceX, sourceY);
                return;
            }

            Entity item = _throwPopup.SelectedItem ?? _throwPopup.Options[_throwPopup.CursorIndex].Item;
            int tileX = _throwPopup.SourceTileX;
            int tileY = _throwPopup.SourceTileY;
            ClearThrowPopupTiles();
            ExitCenteredPopupOverlayViewToGameplay();
            _throwPopup = null;
            BeginThrowTargeting(item, ThrowOriginKind.LookWorld, tileX, tileY, startAtPlayerCell: false);
        }

        private void CloseThrowPopup()
        {
            ClearThrowPopupTiles();
            ExitCenteredPopupOverlayViewToGameplay();

            if(_throwPopup?.Kind==ThrowPopupKind.SkillPicker)
                _inputState=InputState.Normal;
            else if (_throwPopup != null)
                RestoreLookModeAt(_throwPopup.SourceTileX, _throwPopup.SourceTileY);
            else
                _inputState = InputState.LookMode;

            _throwPopup = null;
        }

        private void ClampThrowPopupScroll()
        {
            if (_throwPopup == null)
                return;

            const int visibleCount = 10;
            if (_throwPopup.CursorIndex < _throwPopup.ScrollOffset)
                _throwPopup.ScrollOffset = _throwPopup.CursorIndex;
            else if (_throwPopup.CursorIndex >= _throwPopup.ScrollOffset + visibleCount)
                _throwPopup.ScrollOffset = _throwPopup.CursorIndex - visibleCount + 1;
        }

        private void RenderThrowPopup()
        {
            if (UseAuxiliaryLedger) { RenderLedgerThrowPopup(); return; }
            if (_throwPopup == null || ZoneRenderer?.CenteredPopupFgTilemap == null)
                return;

            ClearThrowPopupTiles();

            const int popupWidth = 36;
            const int maxVisible = 10;
            int totalRows = _throwPopup.Options.Count;
            int visibleRows = Math.Min(Math.Max(totalRows, 1), maxVisible);
            ClampThrowPopupScroll();
            int popupHeight = visibleRows + 4;
            int popupX = CenteredPopupLayout.GetCenteredOriginX(popupWidth);
            int popupTopY = CenteredPopupLayout.GetCenteredTopY(popupHeight);
            DrawThrowPopupBackground(popupX, popupTopY, popupWidth, popupHeight);
            DrawThrowPopupBorder(popupX, popupTopY, popupWidth, popupHeight);

            string title = _throwPopup.Title ?? "Throw";
            if (title.Length > popupWidth - 4)
                title = title.Substring(0, popupWidth - 4);
            DrawThrowPopupText(popupX + 2, popupTopY - 1, title, QudColorParser.BrightYellow);

            int contentTopY = popupTopY - 3;
            if (totalRows == 0)
            {
                DrawThrowPopupText(popupX + 2, contentTopY, "(no actions available)", QudColorParser.DarkGray);
                return;
            }

            for (int i = 0; i < visibleRows; i++)
            {
                int rowIndex = _throwPopup.ScrollOffset + i;
                if (rowIndex >= totalRows)
                    break;

                int rowY = contentTopY - i;
                bool selected = rowIndex == _throwPopup.CursorIndex;
                if (selected)
                    DrawThrowPopupChar(popupX + 1, rowY, '>', QudColorParser.White);

                if (rowIndex < 26)
                {
                    char hotkey = (char)('a' + rowIndex);
                    DrawThrowPopupText(popupX + 2, rowY, hotkey + ")", selected ? QudColorParser.White : QudColorParser.Gray);
                }

                string label = _throwPopup.Options[rowIndex].Label ?? string.Empty;
                if (label.Length > popupWidth - 8)
                    label = label.Substring(0, popupWidth - 9) + "~";
                DrawThrowPopupText(popupX + 5, rowY, label, selected ? QudColorParser.White : QudColorParser.Gray);
            }
        }

        private void DrawThrowPopupBorder(int popupX, int popupTopY, int popupWidth, int popupHeight)
        {
            for (int dx = 0; dx < popupWidth; dx++)
            {
                DrawThrowPopupChar(popupX + dx, popupTopY, dx == 0 || dx == popupWidth - 1 ? '+' : '-', QudColorParser.Gray);
                DrawThrowPopupChar(popupX + dx, popupTopY - popupHeight + 1, dx == 0 || dx == popupWidth - 1 ? '+' : '-', QudColorParser.Gray);
            }

            for (int dy = 1; dy < popupHeight - 1; dy++)
            {
                DrawThrowPopupChar(popupX, popupTopY - dy, '|', QudColorParser.Gray);
                DrawThrowPopupChar(popupX + popupWidth - 1, popupTopY - dy, '|', QudColorParser.Gray);
            }
        }

        private void DrawThrowPopupBackground(int popupX, int popupTopY, int popupWidth, int popupHeight)
        {
            var bgTilemap = ZoneRenderer?.CenteredPopupBgTilemap;
            if (bgTilemap == null)
                return;

            var blockTile = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if (blockTile == null)
                return;

            Color bgColor = new Color(0f, 0f, 0f, 1f);
            for (int dy = 0; dy < popupHeight; dy++)
            {
                for (int dx = 0; dx < popupWidth; dx++)
                {
                    var pos = new Vector3Int(popupX + dx, popupTopY - dy, 0);
                    bgTilemap.SetTile(pos, blockTile);
                    bgTilemap.SetTileFlags(pos, UnityEngine.Tilemaps.TileFlags.None);
                    bgTilemap.SetColor(pos, bgColor);
                }
            }
        }

        private void DrawThrowPopupText(int x, int y, string text, Color color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ')
                    continue;
                DrawThrowPopupChar(x + i, y, text[i], color);
            }
        }

        private void DrawThrowPopupChar(int x, int y, char c, Color color)
        {
            var tilemap = ZoneRenderer?.CenteredPopupFgTilemap;
            if (tilemap == null)
                return;

            var tile = CP437TilesetGenerator.GetUiTile(c);
            if (tile == null)
                return;

            var pos = new Vector3Int(x, y, 0);
            tilemap.SetTile(pos, tile);
            tilemap.SetTileFlags(pos, UnityEngine.Tilemaps.TileFlags.None);
            tilemap.SetColor(pos, color);
        }

        private void ClearThrowPopupTiles()
        {
            if (UseAuxiliaryLedger) { _throwLedger?.Hide(); return; }
            ZoneRenderer?.CenteredPopupFgTilemap?.ClearAllTiles();
            ZoneRenderer?.CenteredPopupBgTilemap?.ClearAllTiles();
        }

        private int GetThrowPopupRowAtMouse()
        {
            if (UseAuxiliaryLedger)
            {
                LedgerModalView.ReadPointer(out var pointer);
                if (_throwPopup == null || _throwLedger == null || !_throwLedger.TryPoint(pointer, out var point)) return -1;
                for (int i = 0; i < _throwLedgerRows.Count; i++)
                    if (_throwLedgerRows[i].Contains(point)) return _throwPopup.ScrollOffset + i;
                return -1;
            }
            if (_throwPopup == null ||
                ZoneRenderer?.PopupOverlayCamera == null ||
                ZoneRenderer.CenteredPopupFgTilemap == null ||
                !CenteredPopupLayout.ScreenToGrid(
                    ZoneRenderer.PopupOverlayCamera,
                    ZoneRenderer.CenteredPopupFgTilemap,
                    Input.mousePosition,
                    out int gridX,
                    out int gridY))
            {
                return -1;
            }

            const int popupWidth = 36;
            const int maxVisible = 10;
            int totalRows = _throwPopup.Options.Count;
            int visibleRows = Math.Min(Math.Max(totalRows, 1), maxVisible);
            int popupHeight = visibleRows + 4;
            int popupX = CenteredPopupLayout.GetCenteredOriginX(popupWidth);
            int popupTopY = CenteredPopupLayout.GetCenteredTopY(popupHeight);
            int contentTopY = popupTopY - 3;

            if (gridX < popupX || gridX >= popupX + popupWidth)
                return -1;

            if (gridY > contentTopY || gridY <= contentTopY - visibleRows)
                return -1;

            int visibleIndex = contentTopY - gridY;
            int rowIndex = _throwPopup.ScrollOffset + visibleIndex;
            return rowIndex >= 0 && rowIndex < totalRows ? rowIndex : -1;
        }

        /// <summary>
        /// Try to activate an ability by slot. Directional abilities enter targeting mode;
        /// self-centered abilities resolve immediately.
        /// </summary>
        private void TryActivateAbility(int slot)
        {
            var abilities = PlayerEntity.GetPart<ActivatedAbilitiesPart>();
            var ability = abilities?.GetAbilityBySlot(slot);
            if (ability == null)
            {
                MessageLog.Add(EmptyHotbarHint(slot));
                return;
            }

            if (!ability.IsUsable)
            {
                MessageLog.Add(GetAbilityDisplayName(ability) + " is on cooldown (" + ability.CooldownRemaining + " turns remaining).");
                return;
            }

            Cell playerCell = CurrentZone?.GetEntityCell(PlayerEntity);
            if (playerCell == null)
            {
                MessageLog.Add("You have no valid source cell.");
                return;
            }

            if(TryOpenThrowSkill(ability))return;

            if (ability.TargetingMode == AbilityTargetingMode.SelfCentered)
            {
                ResolveAbilityCommand(ability, playerCell, 0, 0, null);
                return;
            }

            // Recognize the command too: old saved ability rows retain direction metadata.
            if(ability.Command=="CommandVault"){BeginVaultTargeting(ability,playerCell);return;}

            // Enter targeting mode
            BeginDirectionalAbility(ability);
        }

        private void BeginDirectionalAbility(ActivatedAbility ability)
        {
            if (CurrentZone?.LevelOf(PlayerEntity) == WalkLevel.Upper
                && PlayerEntity.GetPart<SkillsPart>()?.FindCommandSkill(ability.Command, out _) is SpellSkillPart spell
                && spell.RequiresGroundLevel)
            {
                CancelDirectionalAttack(SpellSkillPart.GroundRequired);
                return;
            }
            _pendingAbility = ability;
            _inputState = InputState.AwaitingDirection;
            SyncHotbarState();
            if (ability.Command == "CommandDrenchLob")
            {
                MessageLog.Add(NativeGamepadInput.ShowHints
                    ? "Drench Lob - aim and confirm, or Y to pick a landing."
                    : "Drench Lob - direction to cast, or Tab to pick a landing.");
                return;
            }
            MessageLog.Add(GetAbilityDisplayName(ability) + (NativeGamepadInput.ShowHints
                ? " - aim, then confirm." : " - choose a direction."));
        }

        /// <summary>
        /// Handle input while awaiting a direction for ability targeting.
        /// Escape cancels, directional input fires the ability command.
        /// </summary>
        private void HandleAwaitingDirection()
        {
            if (_pour != null) { HandlePourTargeting(); return; }
            if (_panels != null) { HandlePanelTargeting(); return; }
            if (_hoe != null) { HandleHoeTargeting(); return; }
            if(IsMoveTargeting){HandleMoveTargeting();return;}
            if(_pendingAbility?.Command=="CommandVault"){HandleVaultTargeting();return;}
            if (IsLobTargeting) { HandleLobTargeting(); return; }
            if (_pendingAbility?.Command == "CommandDrenchLob" && InputHelper.GetKeyDown(KeyCode.Tab))
            {
                BeginLobTargeting();
                return;
            }
            // Cancel on Escape
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                MessageLog.Add("Cancelled.");
                _inputState = InputState.Normal;
                _pendingAbility = null;
                SyncHotbarState();
                return;
            }

            int dx = 0, dy = 0;
            if (!GetDirectionKeyDown(out dx, out dy))
                return;

            var playerCell = CurrentZone.GetEntityCell(PlayerEntity);
            if (playerCell == null)
            {
                _inputState = InputState.Normal;
                _pendingAbility = null;
                SyncHotbarState();
                return;
            }

            int targetX = playerCell.X + dx;
            int targetY = playerCell.Y + dy;
            if (!CurrentZone.InBounds(targetX, targetY))
            {
                MessageLog.Add("Invalid target.");
                _inputState = InputState.Normal;
                _pendingAbility = null;
                SyncHotbarState();
                return;
            }

            var targetCell = _pendingAbility.TargetingMode == AbilityTargetingMode.AdjacentCell
                ? CurrentZone.GetCell(targetX,targetY,playerCell.Level)
                : null;
            if (_pendingAbility.TargetingMode == AbilityTargetingMode.AdjacentCell && targetCell == null)
            {
                MessageLog.Add("Invalid target.");
                _inputState = InputState.Normal;
                _pendingAbility = null;
                SyncHotbarState();
                return;
            }

            ResolveAbilityCommand(_pendingAbility, playerCell, dx, dy, targetCell);
        }

        private void HandleWaitingForFxResolution()
        {
            bool timedOut = Time.realtimeSinceStartup - _fxWaitStartedAt >= WorldFxPlayback.HardTimeoutSeconds;
            if (!timedOut && ZoneRenderer != null && ZoneRenderer.isActiveAndEnabled && ZoneRenderer.HasBlockingFx)
                return;
            if (timedOut) ZoneRenderer?.CancelWorldFx();

            _inputState = InputState.Normal;
            _pendingAbility = null;
            EndTurnAndProcess();
            _lastMoveTime = Time.time;
        }

        private DirectedAttackIntent _skillAttack;
        private AreaAttackIntent _areaAttack;

        private void CancelDirectionalAttack(string message)
        {
            _pendingAbility = null;
            _inputState = InputState.Normal;
            MessageLog.Add(message);
            SyncHotbarState();
        }

        private void ResolveAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell)
        {
            if (ability == null || sourceCell == null || CurrentZone == null) return;
            DirectedAttackIntent intent = null;
            AreaAttackIntent area = null;
            ActivatedAbility registered = null;
            var skill = PlayerEntity?.GetPart<SkillsPart>()?.FindCommandSkill(ability.Command, out registered);
            if ((skill is IDirectedAttackSkill or SpellSkillPart or Axe_Whirlwind) && registered != ability)
            {
                CancelDirectionalAttack("Choose the skill and direction again.");
                return;
            }
            if (skill is Axe_Whirlwind || (skill is SpellSkillPart && skill is not IDirectedAttackSkill))
            {
                area = new AreaAttackIntent(skill, ability, PlayerEntity, CurrentZone, sourceCell, targetCell, dx, dy);
                if (area.NeedsConfirmation)
                {
                    _areaAttack = area;
                    _pendingAbility = ability; // Includes radius casts with no direction prompt.
                    OpenAttackConfirmation(area.First);
                    return;
                }
            }
            else if (skill is IDirectedAttackSkill attack)
            {
                intent = DirectedAttackIntent.Choose(PlayerEntity, CurrentZone, sourceCell, targetCell, dx, dy,
                    ability, attack, out var reason);
                if (intent == null)
                {
                    CancelDirectionalAttack(reason);
                    return;
                }
                if (intent.NeedsConfirmation)
                {
                    _skillAttack = intent;
                    OpenAttackConfirmation(intent.Target);
                    return;
                }
            }
            DispatchAbilityCommand(ability, sourceCell, dx, dy, targetCell, intent, cast: area);
        }

        private void ResolveSkillAttackConfirmation(bool confirmed, Entity expected)
        {
            var request = _skillAttack;
            _skillAttack = null;
            ExitCenteredPopupOverlayViewToGameplay();
            if (!confirmed)
            {
                CancelDirectionalAttack("You decide against it.");
                return;
            }

            if (expected != request.Target || _pendingAbility != request.Ability
                || !request.IsCurrent(PlayerEntity, CurrentZone, request.Command, request.Source, request.Selection, request.DX, request.DY))
            {
                CancelDirectionalAttack("The situation changed. Choose your target again.");
                return;
            }

            // Never fall through to the dialogue attack. The original command
            // owns equipment checks, provocation, effects, time and cooldown.
            request.Confirm();
            DispatchAbilityCommand(request.Ability, request.Source, request.DX, request.DY, request.Selection, request);
        }

        private void DispatchAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell,
            DirectedAttackIntent intent, VaultIntent vault = null, AreaAttackIntent cast = null)
        {
            var cmd = GameEvent.New(ability.Command);
            if (cast != null) cmd.SetParameter("AreaAttackIntent", (object)cast);
            if (vault != null) cmd.SetParameter("VaultIntent", (object)vault);
            if (intent != null) cmd.SetParameter("DirectedAttackIntent", (object)intent);
            cmd.SetParameter("Zone", (object)CurrentZone);
            cmd.SetParameter("RNG", (object)_combatRng);
            cmd.SetParameter("SourceCell", (object)sourceCell);
            cmd.SetParameter("DirectionX", dx);
            cmd.SetParameter("DirectionY", dy);
            cmd.SetParameter("Range", ability.Range);

            if ((ability.TargetingMode == AbilityTargetingMode.AdjacentCell || ability.TargetingMode == AbilityTargetingMode.CursorCell || ability.Command=="CommandVault" || ability.Command=="CommandDrenchLob") && targetCell != null)
                cmd.SetParameter("TargetCell", (object)targetCell);

            // A command can explain a refusal without spending the turn.
            // Compare revisions because a repeat can print the same reason.
            long logRevision = MessageLog.Revision;
            PlayerEntity.FireEvent(cmd);

            // Capture all post-fire reads before releasing the rented event.
            bool handled = cmd.Handled;
            bool blocksTurnAdvance = cmd.GetParameter<bool>("BlocksTurnAdvance");
            cmd.Release();
            _pendingAbility = null;
            _inputState = InputState.Normal;

            if (!handled)
            {
                if (MessageLog.Revision == logRevision)
                    MessageLog.Add(GetAbilityDisplayName(ability) + " didn't activate. No turn spent.");
                _lastMoveTime = Time.time;
                SyncHotbarState();
                return;
            }

            if (blocksTurnAdvance)
            {
                _inputState = InputState.WaitingForFxResolution;
                _fxWaitStartedAt = Time.realtimeSinceStartup;
                _lastMoveTime = Time.time;
                SyncHotbarState();
                return;
            }

            EndTurnAndProcess();
            _lastMoveTime = Time.time;
            SyncHotbarState();
        }

        private void OpenInventory()
        {
            if (InventoryUI == null) return;
            InventoryUI.PlayerEntity = PlayerEntity;
            InventoryUI.CurrentZone = CurrentZone;
            if (ZoneRenderer != null) ZoneRenderer.Paused = true;
            if (CameraFollow != null) CameraFollow.SetUIView(FullscreenUiGridWidth, FullscreenUiGridHeight);
            InventoryUI.Open();
            _inputState = InputState.InventoryOpen;
        }

        // ── Q1: Quest Log overlay (KeyCode.Q) — mirrors OpenInventory ──
        private void OpenQuestLog()
        {
            if (QuestLogUI == null) return;
            if (ZoneRenderer != null && !QuestLogUI.UseLedgerView) ZoneRenderer.Paused = true;
            if (CameraFollow != null && !QuestLogUI.UseLedgerView) CameraFollow.SetUIView(FullscreenUiGridWidth, FullscreenUiGridHeight);
            QuestLogUI.Open();
            _inputState = InputState.QuestLogOpen;
        }

        private void HandleQuestLogInput()
        {
            if (QuestLogUI == null || !QuestLogUI.IsOpen)
            {
                CloseQuestLog();
                return;
            }
            QuestLogUI.HandleInput();
            if (!QuestLogUI.IsOpen)
                CloseQuestLog();
        }

        private void CloseQuestLog()
        {
            _inputState = InputState.Normal;
            if (ZoneRenderer != null)
            {
                ZoneRenderer.Paused = false;
                ZoneRenderer.MarkDirty("UI.QuestLog.Close");
            }
            if (CameraFollow != null) CameraFollow.RestoreGameView();
        }

        private void HandleInventoryInput()
        {
            if (InventoryUI == null || !InventoryUI.IsOpen)
            {
                CloseInventory();
                return;
            }

            InventoryUI.HandleInput();

            if (InventoryUI.ConsumePendingEverydayTurn())
            {
                _worldActionKeyToRelease = InventoryUI.ConsumeClosingActivationKey();
                var item = InventoryUI.ConsumePendingHealingSelection();
                bool recipe = InventoryUI.ConsumePendingPackRecipeTurn();
                if ((item != null || recipe) && InventoryUI.IsOpen)
                {
                    var actor = PlayerEntity;
                    var zone = CurrentZone;
                    if (EndTurnAndProcessChecked() && PlayerEntity == actor && CurrentZone == zone
                        && actor.GetStatValue("Hitpoints", 1) > 0 && !CombatSystem.IsDeathHandled(actor)
                        && _inputState == InputState.InventoryOpen && InventoryUI.IsOpen
                        && TurnManager.WaitingForInput && TurnManager.CurrentActor == actor)
                    {
                        if (recipe) InventoryUI.RefreshAfterPackRecipe();
                        else InventoryUI.RefreshAfterHealing(item);
                    }
                    else
                    {
                        InventoryUI.Close();
                        CloseInventory();
                    }
                    return;
                }
                CloseInventory();
                EndTurnAndProcess();
                return;
            }

            if (InventoryUI.ConsumePendingDrench() is { } drench)
            {
                CloseInventory();
                BeginDrenchConfirmation(drench);
                return;
            }

            if (InventoryUI.ConsumePendingPour() is { } pour)
            {
                CloseInventory();
                BeginPourTargeting(pour);
                return;
            }

            if (InventoryUI.ConsumePendingPanels() is { } panels)
            {
                CloseInventory();
                BeginPanelTargeting(panels);
                return;
            }

            if (InventoryUI.ConsumePendingHoe() is { } hoe)
            {
                CloseInventory();
                BeginHoeTargeting(hoe);
                return;
            }

            var throwRequest = InventoryUI.ConsumePendingThrowRequest();
            if (throwRequest != null && throwRequest.Item != null)
            {
                CloseInventory();
                BeginThrowTargeting(
                    throwRequest.Item,
                    ThrowOriginKind.Inventory,
                    sourceTileX: -1,
                    sourceTileY: -1,
                    startAtPlayerCell: true);
                return;
            }

            if (InventoryUI.ConsumeToolWorldRequest() is { } toolRequest)
            {
                CloseInventory();
                if (toolRequest.Actor == PlayerEntity && toolRequest.Zone == CurrentZone
                    && InventoryToolsData.CanInspectNearbyTool(PlayerEntity, CurrentZone, toolRequest.Tool, toolRequest.Cell))
                {
                    _worldActionMenuReturnState = InputState.Normal;
                    OpenWorldActionMenuFor(toolRequest.Tool, toolRequest.Cell, includeBackRow: false);
                }
            }
            else if (!InventoryUI.IsOpen)
                CloseInventory();
            else if (InventoryUI.ConsumeStatusRequest())
                OpenPlayerStatusReader();
            else if (InventoryUI.ConsumeDetailsRequest())
                OpenInventoryDetailsReader();
        }

        private void CloseInventory()
        {
            _inputState = InputState.Normal;
            if (ZoneRenderer != null)
            {
                ZoneRenderer.Paused = false;
                ZoneRenderer.MarkDirty("UI.Inventory.Close");
            }
            if (CameraFollow != null) CameraFollow.RestoreGameView();
        }

        private void OpenFaction()
        {
            if (FactionUI == null) return;
            // Fullscreen pages own the main canvas, including reused UI components.
            if (ZoneRenderer != null) FactionUI.Tilemap = ZoneRenderer.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            FactionUI.PlayerEntity = PlayerEntity;
            if (ZoneRenderer != null && !FactionUI.UseLedgerView) ZoneRenderer.Paused = true;
            if (CameraFollow != null && !FactionUI.UseLedgerView) CameraFollow.SetUIView(FullscreenUiGridWidth, FullscreenUiGridHeight);
            FactionUI.Open();
            _inputState = InputState.FactionOpen;
        }

        private void HandleFactionInput()
        {
            if (FactionUI == null || !FactionUI.IsOpen)
            {
                CloseFaction();
                return;
            }

            FactionUI.HandleInput();

            if (!FactionUI.IsOpen)
                CloseFaction();
        }

        private void CloseFaction()
        {
            _inputState = InputState.Normal;
            if (ZoneRenderer != null)
            {
                ZoneRenderer.Paused = false;
                ZoneRenderer.MarkDirty("UI.Faction.Close");
            }
            if (CameraFollow != null) CameraFollow.RestoreGameView();
        }

        /// <summary>
        /// Read directional input (KeyDown only, for single-press targeting).
        /// Returns true if a direction was pressed.
        /// </summary>
        private bool GetDirectionKeyDown(out int dx, out int dy)
        {
            bool cursor = _inputState == InputState.LookMode || _inputState == InputState.ThrowTargeting || IsVaultTargeting || IsLobTargeting || IsMoveTargeting || IsHoeTargeting || IsPanelTargeting || IsPourTargeting;
            if (cursor && NativeGamepadInput.TryDirection(true, out dx, out dy)) return true;
            if (!cursor && NativeGamepadInput.GetKeyDown(KeyCode.Return)
                && NativeGamepadInput.TrySelectedDirection(out dx, out dy)) return true;
            dx = 0;
            dy = 0;

            // Cardinal
            if (InputHelper.GetKeyboardKeyDown(KeyCode.W) || InputHelper.GetKeyboardKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyboardKeyDown(KeyCode.Keypad8) || InputHelper.GetKeyboardKeyDown(KeyCode.K))
            { dy = -1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.S) || InputHelper.GetKeyboardKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyboardKeyDown(KeyCode.Keypad2) || InputHelper.GetKeyboardKeyDown(KeyCode.J))
            { dy = 1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.A) || InputHelper.GetKeyboardKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyboardKeyDown(KeyCode.Keypad4) || InputHelper.GetKeyboardKeyDown(KeyCode.H))
            { dx = -1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.D) || InputHelper.GetKeyboardKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyboardKeyDown(KeyCode.Keypad6) || InputHelper.GetKeyboardKeyDown(KeyCode.L))
            { dx = 1; return true; }

            // Diagonals
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Keypad7) || InputHelper.GetKeyboardKeyDown(KeyCode.Y))
            { dx = -1; dy = -1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.Keypad9) || InputHelper.GetKeyboardKeyDown(KeyCode.U))
            { dx = 1; dy = -1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.Keypad1) || InputHelper.GetKeyboardKeyDown(KeyCode.B))
            { dx = -1; dy = 1; return true; }

            if (InputHelper.GetKeyboardKeyDown(KeyCode.Keypad3) || InputHelper.GetKeyboardKeyDown(KeyCode.N))
            { dx = 1; dy = 1; return true; }

            return false;
        }

        /// <summary>
        /// Read directional input. Returns true if a direction was pressed.
        /// Supports WASD, arrows, numpad, and H/J/K/Y/U/B/N. L is reserved for Look.
        /// Uses GetKey (held) for movement auto-repeat.
        /// </summary>
        private bool GetMoveInput(out int dx, out int dy)
            => NativeGamepadInput.TryMoveDirection(out dx, out dy) || GetKeyboardMoveInput(out dx, out dy, _heldInteractionKeys);

        // Read-only presentation hint. No movement or turn is requested here.
        internal static bool RepeatingTravel => TravelRepeatKeyHeld()
            || NativeGamepadInput.TryMoveDirection(out _, out _);

        private static bool TravelRepeatKeyHeld()
            => InputHelper.GetKeyboardKey(KeyCode.Period) || InputHelper.GetKeyboardKey(KeyCode.Keypad5)
                || GetKeyboardMoveInput(out _, out _);

        private static bool GetKeyboardMoveInput(out int dx, out int dy, List<KeyCode> ignored = null, bool pressedOnly = false)
        {
            bool Held(KeyCode key) => (pressedOnly ? InputHelper.GetKeyboardKeyDown(key) : InputHelper.GetKeyboardKey(key))
                && (ignored == null || !ignored.Contains(key));
            dx = 0;
            dy = 0;

            // Cardinal directions
            // North (W, Up, Numpad8, vi k)
            if (Held(KeyCode.W) || Held(KeyCode.UpArrow) || Held(KeyCode.Keypad8) || Held(KeyCode.K))
            { dy = -1; return true; }

            // South (S, Down, Numpad2, vi j)
            if (Held(KeyCode.S) || Held(KeyCode.DownArrow) || Held(KeyCode.Keypad2) || Held(KeyCode.J))
            { dy = 1; return true; }

            // West (A, Left, Numpad4, vi h)
            if (Held(KeyCode.A) || Held(KeyCode.LeftArrow) || Held(KeyCode.Keypad4) || Held(KeyCode.H))
            { dx = -1; return true; }

            // East (D, Right, Numpad6). L belongs to Look in normal play.
            if (Held(KeyCode.D) || Held(KeyCode.RightArrow) || Held(KeyCode.Keypad6))
            { dx = 1; return true; }

            // Diagonals (numpad + vi keys)
            if (Held(KeyCode.Keypad7) || Held(KeyCode.Y))
            { dx = -1; dy = -1; return true; }

            if (Held(KeyCode.Keypad9) || Held(KeyCode.U))
            { dx = 1; dy = -1; return true; }

            if (Held(KeyCode.Keypad1) || Held(KeyCode.B))
            { dx = -1; dy = 1; return true; }

            if (Held(KeyCode.Keypad3) || Held(KeyCode.N))
            { dx = 1; dy = 1; return true; }

            return false;
        }

        // ===== Dialogue =====

        private void HandleAwaitingTalkDirection()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _inputState = InputState.Normal;
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Period) || InputHelper.GetKeyDown(KeyCode.Keypad5))
            {
                _lastMoveTime = Time.time;
                InteractInDirection(0, 0);
                return;
            }

            int dx = 0, dy = 0;
            if (!GetDirectionKeyDown(out dx, out dy))
                return;

            _lastMoveTime = Time.time;
            InteractInDirection(dx, dy);
        }

        /// <summary>
        /// The 'c' interact key's actual behaviour, separated from
        /// <see cref="HandleAwaitingTalkDirection"/>'s input polling so it is
        /// callable — and testable — without a real keypress
        /// (<c>InputHelper.GetKeyDown</c> has no fake-input seam in this
        /// codebase; every EditMode test in this file family drives
        /// behaviour methods directly, per <c>InputHandlerLookModeTests</c>).
        ///
        /// <para>INTERACT, not talk. This opens the SAME world-action menu
        /// the look-mode cursor opens, so one key reaches everything a thing
        /// can do — examine, take, throw, haul, open, chat — instead of a
        /// hardcoded talk-then-container ladder that could only ever reach
        /// two verbs and silently ignored a sword on the floor.</para>
        ///
        /// <para>Chat is not special-cased: <c>ConversationPart</c> already
        /// contributes a "chat" row (<c>ConversationPart.cs:41</c>), so
        /// talking is one row among the rest — a deliberate extra keystroke
        /// versus the old direct-to-dialogue behaviour.</para>
        /// </summary>
        private void InteractInDirection(int dx, int dy)
        {
            _inputState = InputState.Normal;

            var playerCell = CurrentZone.GetEntityCell(PlayerEntity);
            if (playerCell == null) return;

            int tx = playerCell.X + dx;
            int ty = playerCell.Y + dy;
            if (CurrentZone.GetCell(tx, ty) == null)
            {
                MessageLog.Add("There's nothing there to interact with.");
                return;
            }

            // True entry point #2 of the world-action-menu chain (see
            // _worldActionMenuReturnState). Unlike the cursor path, 'c'
            // never calls EnterLookMode — no world cursor is activated — so
            // the chain must land back in Normal, or Escape from the menu
            // leaves the player one more Escape away from being able to move.
            _worldActionMenuReturnState = InputState.Normal;

            // Delegate to the SAME helper the look-mode cursor uses, rather
            // than resolving a single target directly. OpenWorldActionMenu is
            // where the pile check lives (WorldInteractionSystem.IsPileCell
            // -> BuildTargetPickerActions) — resolving straight to the
            // top-most entity here, as this method originally did, silently
            // hid the rest of a loot pile. A dead NPC's drops would show
            // Examine for whichever single item happened to render on top,
            // with no way to reach the others: exactly the reported bug.
            OpenWorldActionMenu(tx, ty);
        }

        private void OpenDialogue()
        {
            if (DialogueUI == null) return;
            EnterCenteredPopupOverlayView();
            DialogueUI.PlayerEntity = PlayerEntity;
            DialogueUI.CurrentZone = CurrentZone;
            DialogueUI.WorldPresentation = ZoneRenderer;
            DialogueUI.Open();
            _inputState = InputState.DialogueOpen;
        }

        private void HandleDialogueInput()
        {
            if (DialogueUI == null || !DialogueUI.IsOpen)
            {
                CloseDialogue();
                return;
            }

            DialogueUI.HandleInput();

            if (!DialogueUI.IsOpen)
            {
                _worldActionKeyToRelease = DialogueUI.ClosingActivationKey;
                CloseDialogue();
            }
        }

        private void CloseDialogue()
        {
            // Check if conversation triggered an attack
            var attackTarget = ConversationManager.PendingAttackTarget;
            if (attackTarget != null)
            {
                ConversationManager.PendingAttackTarget = null;

                if (WarnGuestStrike(attackTarget, ContactKind.Deliberate)) return;
                if (FactionManager.IsHostile(PlayerEntity, attackTarget) && !CompanionCombat.UnderCalm(attackTarget))
                {
                    // Already hostile — attack immediately, no confirmation
                    ExecuteAttackOnNPC(attackTarget);
                    _inputState = InputState.Normal;
                    if (TryOpenAnnouncement())
                        return;

                    ExitCenteredPopupOverlayViewToGameplay();
                    return;
                }

                // Friendly NPC — show confirmation popup
                OpenAttackConfirmation(attackTarget);
                return;
            }

            // Check if conversation triggered a trade
            var tradePartner = ConversationManager.PendingTradePartner;
            if (tradePartner != null)
            {
                ConversationManager.PendingTradePartner = null;
                OpenTrade(tradePartner);
                return;
            }

            // Check for pending announcements before returning to normal
            if (TryOpenAnnouncement())
                return;

            _inputState = InputState.Normal;
            ExitCenteredPopupOverlayViewToGameplay();
        }

        // ===== Trade =====

        private void OpenTrade(Entity trader)
        {
            if (TradeUI == null) return;
            // Fullscreen pages own the main canvas, including reused UI components.
            if (ZoneRenderer != null) TradeUI.Tilemap = ZoneRenderer.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            if (ZoneRenderer != null) ZoneRenderer.Paused = true;
            if (CameraFollow != null) CameraFollow.SetUIView(FullscreenUiGridWidth, FullscreenUiGridHeight);
            TradeUI.PlayerEntity = PlayerEntity;
            TradeUI.CurrentZone = CurrentZone;
            TradeUI.OpenReceipts = OpenTradeReceipts;
            TradeUI.Open(trader);
            _inputState = InputState.TradeOpen;
        }

        private void HandleTradeInput()
        {
            if (TradeUI == null || !TradeUI.IsOpen)
            {
                CloseTrade();
                return;
            }

            TradeUI.HandleInput();

            if (!TradeUI.IsOpen)
                CloseTrade();
            else if (TradeUI.ConsumeExamineRequest())
                OpenTradeDetailsReader();
        }

        private void CloseTrade()
        {
            _inputState = InputState.Normal;
            if (ZoneRenderer != null)
            {
                ZoneRenderer.Paused = false;
                ZoneRenderer.MarkDirty("UI.Trade.Close");
            }
            if (CameraFollow != null) CameraFollow.RestoreGameView();
        }

        private bool TracksActionCells() => CurrentZone!=null && ZoneRenderer!=null
            && ZoneRenderer.CurrentZone==CurrentZone && ZoneRenderer.FlatPixelModeActive
            && ReferenceEquals(ZoneRenderHooks.CellDirtyCallback?.Target,ZoneRenderer);

        private bool ActionMarkedItsCells(Entity owner,string command)
        {
            if (owner==null || !TracksActionCells())return false;
            if (owner.SpatialZone!=CurrentZone)
            {
                if (owner.SpatialZone!=null || PlayerEntity?.GetPart<InventoryPart>()?.Contains(owner)!=true) return false;
                foreach (var part in owner.Parts)
                    if (part.ParentEntity==owner && part is IMarksToolCells tool && tool.MarksToolCells(command))
                        return true;
                return false;
            }
            foreach (var part in owner.Parts)
                if (part.ParentEntity==owner && part is IMarksActionCells local && local.OwnsInventoryReceipt(command))
                    return true;
            return false;
        }

        private void RequestZoneRedraw(string source)
        {
            if (ZoneRenderer != null)
                ZoneRenderer.MarkDirty(source);
        }

        // ===== Attack Confirmation =====

        private void HandleAttackConfirmInput()
        {
            if (HandleLedgerAttackClick()) return;
            // Y and N are also ordinary diagonal steps.
            bool consent = OathAtRisk
                ? InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyboardKeyDown(KeyCode.KeypadEnter)
                : InputHelper.GetKeyDown(KeyCode.Y) || NativeGamepadInput.GetKeyDown(KeyCode.Return);
            if (consent)
            {
                ResolveAttackConfirmation(true);
            }
            else if ((!OathAtRisk && InputHelper.GetKeyDown(KeyCode.N)) || InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ResolveAttackConfirmation(false);
            }
        }

        private void ExecuteAttackOnNPC(Entity target)
        {
            if (target == null) return;

            var brain = target.GetPart<BrainPart>();
            if (brain != null)
                brain.SetPersonallyHostile(PlayerEntity);

            StrikeContact(target);
        }

        private int _confirmOriginX, _confirmTopY, _confirmW, _confirmH;
        private static readonly Color ConfirmPopupBgColor = new Color(0f, 0f, 0f, 1f);

        private void BeginDrenchConfirmation(EmergencyDousingActions.DrenchIntent intent)
        {
            if (!intent.IsCurrent(PlayerEntity, CurrentZone))
            {
                _inputState = InputState.Normal;
                MessageLog.Add("The situation changed. Choose your target again.");
                return;
            }
            _drenchAttack = intent;
            OpenAttackConfirmation(intent.Target);
        }

        private void OpenAttackConfirmation(Entity target)
        {
            _pendingAttackTarget = target;
            _inputState = InputState.AwaitingAttackConfirm;
            EnterCenteredPopupOverlayView();
            RenderAttackConfirmation(target);
        }

        private void ResolveAttackConfirmation(bool confirmed)
        {
            ClearAttackConfirmation();
            var target = _pendingAttackTarget;
            _pendingAttackTarget = null;
            if (_guestStrike is { } strike)
            {
                ResolveGuestStrike(strike, target, confirmed);
                return;
            }
            if (_drenchAttack is { } drench)
            {
                _drenchAttack = null;
                _inputState = InputState.Normal;
                ExitCenteredPopupOverlayViewToGameplay();
                if (!confirmed) MessageLog.Add("You decide against it.");
                else if (target != drench.Target || !drench.IsCurrent(PlayerEntity, CurrentZone))
                    MessageLog.Add("The situation changed. Choose your target again.");
                else if (InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(drench.Item, drench.Command, drench.Contact), PlayerEntity, CurrentZone).Success)
                {
                    EndTurnAndProcess();
                    RequestZoneRedraw("World.Drench");
                }
                return;
            }
            if (_throwAttack != null)
            {
                ResolveThrowAttackConfirmation(confirmed, target);
                return;
            }

            if (_areaAttack != null)
            {
                var cast = _areaAttack;
                _areaAttack = null;
                ExitCenteredPopupOverlayViewToGameplay();
                if (!confirmed) CancelDirectionalAttack("You decide against it.");
                else if (target != cast.First || _pendingAbility != cast.Ability
                    || !cast.IsCurrent(PlayerEntity, CurrentZone, cast.Ability.Command, cast.Source, cast.Selection, cast.DX, cast.DY))
                    CancelDirectionalAttack("The situation changed. Choose your target again.");
                else
                {
                    cast.Confirm();
                    DispatchAbilityCommand(cast.Ability, cast.Source, cast.DX, cast.DY, cast.Selection, null, cast: cast);
                }
                return;
            }
            if (_skillAttack != null)
            {
                ResolveSkillAttackConfirmation(confirmed, target);
                return;
            }
            if(_vaultAttackConfirmation){ResolveVaultAttackConfirmation(confirmed,target);return;}

            if (confirmed)
                ExecuteAttackOnNPC(target);
            else
                MessageLog.Add("You decide against it.");

            _inputState = InputState.Normal;
            if (TryOpenAnnouncement())
                return;

            ExitCenteredPopupOverlayViewToGameplay();
        }

        private string AttackQuestion(Entity target)
        {
            if (_drenchAttack != null) return _drenchAttack.Question;
            string name = target != null ? target.GetDisplayName() : "this creature";
            if (OathAtRisk) return OathQuestion(name) + " " + OathCost;
            if (_throwAttack != null)
            {
                int count = _throwAttack.Preview.Bystanders.Count;
                string atRisk = count == 1 ? name : $"{count} bystanders";
                return $"Throw anyway? May hurt {atRisk}.";
            }
            if (_areaAttack != null)
            {
                string atRisk = _areaAttack.Count == 1 ? name : $"{_areaAttack.Count} bystanders";
                if (!_areaAttack.IsSpell) return $"Use {GetAbilityDisplayName(_areaAttack.Ability)}? May hit {atRisk}.";
                if (_areaAttack.Ability.Command == "CommandDrenchLob")
                    return $"Cast Drench Lob? May soak {atRisk}.";
                return $"Cast {GetAbilityDisplayName(_areaAttack.Ability)}? May hurt {atRisk}.";
            }
            return _skillAttack == null ? $"Attack {name}?" : $"Use {GetAbilityDisplayName(_skillAttack.Ability)} on {name}?";
        }

        private void RenderAttackConfirmation(Entity target)
        {
            if (UseAuxiliaryLedger) { RenderLedgerAttackConfirmation(target); return; }
            if (DialogueUI == null || DialogueUI.Tilemap == null) return;
            var tilemap = DialogueUI.Tilemap;
            var bgTilemap = DialogueUI.BgTilemap;

            string prompt = AttackQuestion(target) + (NativeGamepadInput.ShowHints ? " (A yes / B no)" : OathAtRisk ? " (Enter/Esc)" : " (y/n)");

            _confirmW = prompt.Length + 4;
            _confirmH = 3;
            _confirmOriginX = CenteredPopupLayout.GetCenteredOriginX(_confirmW);
            _confirmTopY = CenteredPopupLayout.GetCenteredTopY(_confirmH);

            // Clear only the popup region
            for (int dy = 0; dy < _confirmH; dy++)
                for (int dx = 0; dx < _confirmW; dx++)
                {
                    tilemap.SetTile(new Vector3Int(_confirmOriginX + dx, _confirmTopY - dy, 0), null);
                    bgTilemap?.SetTile(new Vector3Int(_confirmOriginX + dx, _confirmTopY - dy, 0), null);
                }

            DrawConfirmBackground(bgTilemap);

            // Border
            DrawConfirmChar(0, 0, '+', QudColorParser.Gray);
            DrawConfirmChar(_confirmW - 1, 0, '+', QudColorParser.Gray);
            DrawConfirmChar(0, 2, '+', QudColorParser.Gray);
            DrawConfirmChar(_confirmW - 1, 2, '+', QudColorParser.Gray);
            for (int i = 1; i < _confirmW - 1; i++)
            {
                DrawConfirmChar(i, 0, '-', QudColorParser.Gray);
                DrawConfirmChar(i, 2, '-', QudColorParser.Gray);
            }
            DrawConfirmChar(0, 1, '|', QudColorParser.Gray);
            DrawConfirmChar(_confirmW - 1, 1, '|', QudColorParser.Gray);

            // Text
            for (int i = 0; i < prompt.Length; i++)
            {
                if (prompt[i] == ' ') continue;
                DrawConfirmChar(2 + i, 1, prompt[i], QudColorParser.BrightYellow);
            }
        }

        private void ClearAttackConfirmation()
        {
            if (UseAuxiliaryLedger) { _attackLedger?.Hide(); return; }
            if (DialogueUI == null || DialogueUI.Tilemap == null) return;
            var tilemap = DialogueUI.Tilemap;
            var bgTilemap = DialogueUI.BgTilemap;
            for (int dy = 0; dy < _confirmH; dy++)
                for (int dx = 0; dx < _confirmW; dx++)
                {
                    tilemap.SetTile(new Vector3Int(_confirmOriginX + dx, _confirmTopY - dy, 0), null);
                    bgTilemap?.SetTile(new Vector3Int(_confirmOriginX + dx, _confirmTopY - dy, 0), null);
                }
        }

        private void DrawConfirmBackground(UnityEngine.Tilemaps.Tilemap bgTilemap)
        {
            if (bgTilemap == null) return;

            var blockTile = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if (blockTile == null) return;

            for (int dy = 0; dy < _confirmH - 1; dy++)
            {
                for (int dx = 0; dx < _confirmW; dx++)
                {
                    var pos = new Vector3Int(_confirmOriginX + dx, _confirmTopY - dy, 0);
                    bgTilemap.SetTile(pos, blockTile);
                    bgTilemap.SetTileFlags(pos, UnityEngine.Tilemaps.TileFlags.None);
                    bgTilemap.SetColor(pos, ConfirmPopupBgColor);
                }
            }
        }

        private void DrawConfirmChar(int gx, int gy, char c, Color color)
        {
            if (DialogueUI == null || DialogueUI.Tilemap == null) return;
            var tilemap = DialogueUI.Tilemap;
            int wx = _confirmOriginX + gx;
            int wy = _confirmTopY - gy;
            var tilePos = new Vector3Int(wx, wy, 0);
            var tile = CP437TilesetGenerator.GetUiTile(c);
            if (tile == null) return;
            tilemap.SetTile(tilePos, tile);
            tilemap.SetTileFlags(tilePos, UnityEngine.Tilemaps.TileFlags.None);
            tilemap.SetColor(tilePos, color);
        }

        private sealed class WorldActionReaderContext
        {
            public Entity Owner;
            public Cell Cell;
            public InventoryAction Identity;
            public Entity RequestReader;
            public bool Pile, Picker, Back, GroupFromPile;
            public string ToolGroup;   // the heading of the opened group the menu is showing, or null
        }
        private WorldActionReaderContext _worldActionReader;

        private List<InventoryAction> GatherActionReaderRows(WorldActionReaderContext context)
        {
            if (context.ToolGroup != null)
                return WorldMenuLayout.Children(context.Cell, PlayerEntity, context.ToolGroup, context.Owner, context.GroupFromPile);
            if (context.Pile) return WorldMenuLayout.Pile(context.Cell, PlayerEntity);
            if (context.Picker) return WorldInteractionSystem.BuildTargetPickerActions(context.Cell, PlayerEntity);
            // The same composition the menu was opened with, so the details reader (and the menu it restores) keeps the tool and ignition rows.
            var actions = WorldMenuLayout.Target(context.Owner, context.Cell, PlayerEntity);
            AddTakeOneAction(actions, context.Owner, context.Cell);
            if ((context.Back || WorldInteractionSystem.BuildTargetPickerActions(context.Cell, PlayerEntity).Count > 1)
                && !actions.Exists(a => a.Command == WorldInteractionSystem.PickCellCommand))
                actions.Add(new InventoryAction("PickCell", "<< everything here", WorldInteractionSystem.PickCellCommand, '\0', 0));
            return actions;
        }

        /// <summary>What the details reader remembers of the open menu so it can rebuild it and put the highlight back: the target, the cell, the kind of menu and the row's identity, which includes the tool that runs it (two flasks fill from one pool with one command).</summary>
        private WorldActionReaderContext BuildReaderContext(WorldActionMenuUI menu, InventoryAction selected)
            => new WorldActionReaderContext { Owner = menu.SelectedTarget, Cell = menu.SelectedCell,
                Identity = new InventoryAction(selected.Name, selected.Display, selected.Command, selected.Key,
                    selected.Priority, selected.FireOnActor) { Via = selected.Via, WorldMenuInput = selected.WorldMenuInput,
                        VisibleWorldTarget = selected.VisibleWorldTarget }, Pile = menu.SelectedCellIsPile,
                Picker = menu.IsTargetPicker, Back = menu.HasBackRow, ToolGroup = menu.ToolGroupHeading,
                GroupFromPile = menu.SelectedCellIsPile || (_worldMenuParents.Count > 0 && _worldMenuParents.Peek().GroupFromPile) };

        /// <summary>The fresh row that is the highlighted row again: same name, command and firing target, and run by the same tool (two flasks fill from one pool with one command). <paramref name="matches"/> counts the rows that fit, so an ambiguous or vanished row can be refused.</summary>
        private static InventoryAction FindReaderRow(List<InventoryAction> rows, InventoryAction selected, out int matches)
        {
            InventoryAction fresh = null;
            int count = 0;
            foreach (var row in rows)
            {
                if (row?.WorldMenuOptions is { } options)
                    foreach (var option in options) Match(option.Action);
                else
                    Match(row);
            }
            matches = count;
            return fresh;

            void Match(InventoryAction row)
            {
                if (WorldActionMenuUI.SameAction(row, selected))
                { fresh = row; count++; }
            }
        }

        private void OpenWorldActionDetailsReader()
        {
            var menu = WorldActionMenuUI;
            var selected = menu?.HighlightedAction;
            if (menu == null || !menu.IsOpen || selected == null || AnnouncementUI == null) return;
            var context = BuildReaderContext(menu, selected);
            if (!IsCurrentExamineOwner(context.Owner, context.Cell))
            {
                RestoreWorldActionReader(context);
                return;
            }
            var rows = GatherActionReaderRows(context);
            var fresh = FindReaderRow(rows, selected, out int matches);
            if (matches != 1 || !IsCurrentExamineOwner(context.Owner, context.Cell))
            {
                MessageLog.Add("That action is no longer available to inspect.");
                RestoreWorldActionReader(context);
                return;
            }
            Entity described = fresh.VisibleWorldTarget ?? context.Owner;
            if (context.Picker)
            {
                described = WorldInteractionSystem.FindInCell(context.Cell,
                    fresh.Command.Substring(WorldInteractionSystem.PickTargetCommandPrefix.Length));
            }
            if (!IsCurrentExamineOwner(described, context.Cell))
            { MessageLog.Add("That selection is no longer available to inspect."); RestoreWorldActionReader(context); return; }
            var part = described.GetPart<ExaminablePart>();
            string action = fresh.Display ?? fresh.Name ?? "";
            if (fresh.IsDisabled && !string.IsNullOrWhiteSpace(fresh.DisabledReason))
                action += "\n" + fresh.DisabledReason;
            else if ((DirectLiquidPumpPart.IsStrokeCommand(fresh.Command) || fresh.Group == ToolGroups.Condense
                || fresh.Command == TakeOneWorldCommand || CivilianAidPart.IsTreatment(fresh.Command)
                || CompanionCareActions.IsCommand(fresh.Command))
                && !string.IsNullOrWhiteSpace(fresh.Hint))
                action += "\n" + fresh.Hint;
            string text = "Selected action (reading only):\n" + action + "\n\n"
                + (FieldWorkRigRules.IsRig(described) ? InventoryDecisionDetails.FieldRigRefit(PlayerEntity, described, CurrentZone, fresh.Command) : "")
                + (part != null && ReferenceEquals(part.ParentEntity, described)
                    ? part.BuildWorldExamineLine(CurrentZone, context.Cell, PlayerEntity) : described.GetDisplayName());
            if (!IsCurrentExamineOwner(context.Owner, context.Cell) || !IsCurrentExamineOwner(described, context.Cell)
                || !fresh.IsWorldTargetAvailable(CurrentZone, context.Cell)
                || !ReferenceEquals(described.GetPart<ExaminablePart>(), part))
            { MessageLog.Add("That selection is no longer available to inspect."); RestoreWorldActionReader(context); return; }
            _worldActionReader = context;
            menu.HideForReader();
            _inputState = InputState.WorldActionMenuOpen;
            MessageLog.AddAnnouncement(text);
            TryOpenAnnouncement();
        }

        private void RestoreWorldActionReader(WorldActionReaderContext context)
        {
            _worldActionReader = null;
            if (context != null && WorldActionMenuUI != null && IsCurrentExamineOwner(context.Owner, context.Cell)
                && (context.RequestReader == null || (context.RequestReader == PlayerEntity
                    && context.Owner.GetPart<RegionalRequestPart>()?.CanAct(PlayerEntity, CurrentZone, "read") == true)))
            {
                var actions = GatherActionReaderRows(context);
                if (IsCurrentExamineOwner(context.Owner, context.Cell)
                    && (context.RequestReader == null ||
                        (FindReaderRow(actions, context.Identity, out int matches) is { IsDisabled: false } && matches == 1)))
                {
                    WorldActionMenuUI.Open(PlayerEntity, context.Owner, context.Cell, actions, CurrentZone, context.Pile,
                        context.ToolGroup == null ? null : WorldMenuLayout.Title(context.ToolGroup));
                    WorldActionMenuUI.RestoreHighlight(context.Identity);
                    _inputState = InputState.WorldActionMenuOpen;
                    EnterCenteredPopupOverlayView();
                    return;
                }
            }
            WorldActionMenuUI?.HideForReader();
            _worldMenuParents.Clear();
            MessageLog.Add("That selection is no longer available.");
            _inputState = _worldActionMenuReturnState;
            ExitCenteredPopupOverlayViewToGameplay();
        }

        private bool IsCurrentExamineOwner(Entity target, Cell cell)
        {
            if (CurrentZone == null || cell == null || !cell.Explored || !cell.IsVisible
                || !ReferenceEquals(CurrentZone.GetCell(cell.X,cell.Y,CurrentZone.LevelOf(PlayerEntity)),cell)
                || target == null || string.IsNullOrEmpty(target.ID)
                || CurrentZone.GetEntityCell(target) == null) return false;
            var render = target.GetPart<RenderPart>();
            if (render == null || !render.Visible || !ReferenceEquals(render.ParentEntity, target)) return false;
            for (int i = 0; i < cell.Occupants.Count; i++)
                if (ReferenceEquals(cell.Occupants[i], target)) return true;
            return false;
        }

        private void OpenWorldExamineReader(Entity target, Cell cell, bool pile)
        {
            _inputState = _worldActionMenuReturnState;
            var examinable = target?.GetPart<ExaminablePart>();
            if (!IsCurrentExamineOwner(target, cell) || (!pile &&
                (examinable == null || !ReferenceEquals(examinable.ParentEntity, target))))
            {
                MessageLog.Add("That selection is no longer available to examine.");
                return;
            }

            string text;
            AnnouncementDocument document = null;
            List<Entity> visible = null;
            if (pile)
            {
                // The summary names visible current objects, never another owner's full prose.
                visible = new List<Entity>();
                for (int i = 0; i < cell.Occupants.Count; i++)
                {
                    var owner = cell.Occupants[i];
                    if (IsCurrentExamineOwner(owner, cell) && !owner.HasTag("Player")
                        && !WorldInteractionSystem.IsTerrain(owner)) visible.Add(owner);
                }
                text = visible.Count > 1 ? WorldInteractionSystem.DescribeGroup(visible)
                    : visible.Count == 1 ? "You see " + visible[0].GetDisplayName() + "." : "There are no visible items in this pile.";
                string ground = CellStatusReadout.GroundLine(CurrentZone, cell);
                if (!string.IsNullOrEmpty(ground)) text += "\n" + ground;
            }
            else
            {
                text = examinable.BuildWorldExamineLine(CurrentZone, cell, PlayerEntity);
                document = ExamineDocumentBuilder.BuildWorld(target, CurrentZone, cell, PlayerEntity);
                if (document == null) { MessageLog.Add("That selection is no longer available to examine."); return; }
            }

            // Both the pile summary and the individual reader already include the ground line.
            string surface = InventoryDecisionDetails.Surface(CurrentZone, cell, PlayerEntity, includeGroundSummary: false);
            if (!pile && CellStatusReadout.TryFireLines(target, out _, out _)) surface = null;
            if (!string.IsNullOrEmpty(surface)) text += "\n\nSurface details\n" + surface;

            if (document != null && !string.IsNullOrEmpty(surface))
            {
                var sections = new List<AnnouncementSection>(document.Sections);
                // Keep current warnings and status ahead of extra surface details and long flavor.
                int position = sections.FindIndex(section => section.Heading == "Description");
                sections.Insert(position < 0 ? sections.Count : position, new AnnouncementSection("Surface details", surface));
                document = new AnnouncementDocument(document.Title,document.Kind,sections,document.Facts,
                    document.BlueprintName,document.Glyph,document.GlyphColor,document.Subject,document.SubjectZone,document.SubjectCell,document.SubjectViewer);
            }

            // Describers may consult parts. Recheck the same selected instance before publication.
            if (!IsCurrentExamineOwner(target, cell) || (!pile &&
                !ReferenceEquals(target.GetPart<ExaminablePart>(), examinable)))
            {
                MessageLog.Add("That selection is no longer available to examine.");
                return;
            }
            // Only the actual reader teaches what was identified. Preparing
            // the menu, hovering a tile or building a preview stays read-only.
            if (!pile) HouseLoss.Remember(PlayerEntity, target);
            else foreach (var owner in visible)
                if (owner.HasTag("Corpse") && IsCurrentExamineOwner(owner, cell))
                    HouseLoss.Remember(PlayerEntity, owner);
            if (AnnouncementUI == null) MessageLog.Add(text);
            else
            {
                MessageLog.AddPresentedAnnouncement(text,document);
                TryOpenAnnouncement();
            }
        }

        // ===== Announcement Modal =====

        private bool TryOpenAnnouncement()
        {
            if (AnnouncementUI == null || !MessageLog.HasPendingAnnouncement)
                return false;

            string msg = MessageLog.ConsumeAnnouncementWithPresentation(out var documentAudio,out var document);
            if (msg == null)
                return false;

            // Remember where we came from so CloseAnnouncement can restore
            // that state (e.g. InventoryOpen) after the whole queue drains.
            // Don't overwrite it when chaining popup→popup — the queue is
            // logically one burst until it reaches empty.
            if (_inputState != InputState.AnnouncementOpen)
                _stateBeforeAnnouncement = _inputState;

            // A page read from an open container returns to the same selection.
            if (_inputState == InputState.PickupOpen && PickupUI?.IsOpen == true)
            {
                _decisionReaderActor = PlayerEntity;
                _decisionReaderZone = CurrentZone;
                PickupUI.HideForDecisionReader();
            }

            // When the announcement is layering over the inventory, use
            // the UI-view overlay path — the normal SetCenteredPopupOverlayView
            // flips the main camera to the cropped gameplay MapRect, which
            // shrinks the inventory underneath with black strips where the
            // sidebar and hotbar would sit in gameplay.
            if (_stateBeforeAnnouncement == InputState.InventoryOpen && CameraFollow != null)
            {
                CameraFollow.SetCenteredPopupOverlayOverUIView();
            }
            else
            {
                EnterCenteredPopupOverlayView();
            }

            AnnouncementUI.Open(msg,documentAudio,document);
            _inputState = InputState.AnnouncementOpen;
            return true;
        }

        private void HandleAnnouncementInput()
        {
            if (AnnouncementUI == null || !AnnouncementUI.IsOpen)
            {
                CloseAnnouncement();
                return;
            }

            AnnouncementUI.HandleInput();

            if (!AnnouncementUI.IsOpen)
                CloseAnnouncement();
        }

        private void CloseAnnouncement()
        {
            // Chain into the next queued announcement if there is one.
            if (TryOpenAnnouncement())
                return;

            // Queue drained — return to whatever state was active before the
            // first announcement popped. If the player was in the inventory
            // (grimoire just read), put the UI camera back on the inventory
            // instead of snapping to the gameplay view.
            var prior = _stateBeforeAnnouncement;
            _stateBeforeAnnouncement = InputState.Normal;
            _inputState = prior;

            if (_decisionReaderActor != null)
            {
                RestoreDecisionReader(prior);
                return;
            }
            if (_abilityReaderActor != null && (prior == InputState.SkillsScreenOpen || prior == InputState.AbilityManagerOpen))
            {
                RestoreAbilityReader(prior == InputState.AbilityManagerOpen);
                return;
            }

            if (prior == InputState.WorldActionMenuOpen && _worldActionReader != null)
            {
                RestoreWorldActionReader(_worldActionReader);
                return;
            }
            if (prior == InputState.InventoryOpen)
            {
                // Disable the popup overlay camera but keep the fullscreen
                // UI camera framing; the inventory's tiles are still on the
                // main tilemap beneath.
                if (CameraFollow != null)
                {
                    if (CameraFollow.PopupOverlayCamera != null)
                        CameraFollow.PopupOverlayCamera.enabled = false;
                    CameraFollow.SetUIView(FullscreenUiGridWidth, FullscreenUiGridHeight);
                }
            }
            else
            {
                ExitCenteredPopupOverlayViewToGameplay();
            }
        }

        private void EnterCenteredPopupOverlayView()
        {
            if (CameraFollow != null)
                CameraFollow.SetCenteredPopupOverlayView();
        }

        private void ExitCenteredPopupOverlayViewToGameplay()
        {
            if (CameraFollow != null)
                CameraFollow.RestoreGameView();
        }

        private string EmptyHotbarHint(int slot = -1)
        {
            var abilities = PlayerEntity?.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null || abilities.AbilityByGuid.Count == 0)
                return "You haven't learned any active abilities yet.";

            // A specific slot comes from a number key or a click, even if a pad is connected.
            if (slot >= 0)
            {
                char key = HotbarStateBuilder.SlotToHotkey(slot);
                return $"Slot [{key}] is empty. Open Abilities with M, choose one and press {key}.";
            }

            return NativeGamepadInput.ShowHints
                ? "No ability assigned. Open Abilities, choose one and press Y."
                : "No ability assigned. Open Abilities with M, choose one and press a number key.";
        }

        private void ActivateSelectedHotbarSlot()
        {
            EnsureHotbarSelectionValid();
            if (_selectedHotbarSlot < 0)
            {
                MessageLog.Add(EmptyHotbarHint());
                return;
            }

            TryActivateAbility(_selectedHotbarSlot);
        }

        private void CycleHotbarSelection(int direction)
        {
            var abilities = PlayerEntity?.GetPart<ActivatedAbilitiesPart>();
            int nextSlot = FindNextOccupiedHotbarSlot(abilities, _selectedHotbarSlot, direction);
            if (nextSlot < 0)
            {
                MessageLog.Add(EmptyHotbarHint());
                return;
            }

            _selectedHotbarSlot = nextSlot;
            SyncHotbarState();
        }

        /// <summary>Captures an occupied hotbar selection, choosing the first
        /// occupied slot when needed or -1 when none exist. Never activates a rite.</summary>
        public int CaptureHotbarSelection()
        {
            EnsureHotbarSelectionValid();
            return _selectedHotbarSlot;
        }

        /// <summary>Restores selection against the currently bound player and
        /// synchronizes its display. Bind the loaded player before calling this;
        /// ability assignments, targeting and action costs are unchanged.</summary>
        public void RestoreHotbarSelection(int selectedSlot)
        {
            _selectedHotbarSlot = selectedSlot;
            EnsureHotbarSelectionValid();
            SyncHotbarState();
        }

        private void EnsureHotbarSelectionValid()
        {
            var abilities = PlayerEntity?.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null)
            {
                _selectedHotbarSlot = -1;
                return;
            }

            if (IsOccupiedHotbarSlot(abilities, _selectedHotbarSlot))
                return;

            _selectedHotbarSlot = FindNextOccupiedHotbarSlot(abilities, -1, 1);
        }

        private void SyncHotbarState()
        {
            ZoneRenderer?.SetHotbarState(_selectedHotbarSlot, _pendingAbility);
        }

        private static bool IsOccupiedHotbarSlot(ActivatedAbilitiesPart abilities, int slot)
        {
            return abilities != null &&
                   slot >= 0 &&
                   slot < ActivatedAbilitiesPart.SlotCount &&
                   abilities.GetAbilityBySlot(slot) != null;
        }

        private static int FindNextOccupiedHotbarSlot(ActivatedAbilitiesPart abilities, int startSlot, int direction)
        {
            if (abilities == null)
                return -1;

            int delta = direction >= 0 ? 1 : -1;
            for (int step = 1; step <= ActivatedAbilitiesPart.SlotCount; step++)
            {
                int slot = Mathf.FloorToInt(Mathf.Repeat(startSlot + step * delta, ActivatedAbilitiesPart.SlotCount));
                if (abilities.GetAbilityBySlot(slot) != null)
                    return slot;
            }

            return -1;
        }

        private static string GetAbilityDisplayName(ActivatedAbility ability)
        {
            if (ability == null)
                return "That ability";

            GrimoireTooltip tooltip = GrimoireTooltipData.GetOrDefault(ability.SourcePowerClass);
            return !string.IsNullOrEmpty(tooltip.DisplayName)
                ? tooltip.DisplayName
                : ability.DisplayName;
        }
    }
}

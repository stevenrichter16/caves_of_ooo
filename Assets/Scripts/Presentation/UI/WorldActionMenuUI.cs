using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Phase 4d of the World Action Menu feature. Renders a centered popup
    /// listing actions the player can take on the entity at a clicked cell
    /// in look mode or through ordinary interaction.
    ///
    /// Lifecycle:
    ///   Open(actor, target, cell, actions)  — caller sets state, menu
    ///                                          appears on next Render
    ///   HandleInput()                       — call per frame while open
    ///   Cancel / Select                     — sets flags, closes menu
    ///   SelectionMade + SelectedAction      — caller polls, executes, and
    ///                                          calls ConsumeSelection
    ///
    /// Action execution is deliberately NOT done here — the caller (input
    /// handler) fires the <c>InventoryAction</c> event and handles side
    /// effects like opening a dialogue UI after a Chat action. This keeps
    /// the UI component dumb and testable.
    ///
    /// "Pile" note: when the target cell has 2+ non-terrain entities
    /// (<see cref="WorldInteractionSystem.IsPileCell"/>), the caller may
    /// want the Examine action to log the cell-level pile summary instead
    /// of the single target's description. The caller detects this by
    /// checking <see cref="SelectedCellIsPile"/> on a resolved Examine
    /// command.
    /// </summary>
    public class WorldActionMenuUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Tilemap BgTilemap;
        public Camera PopupCamera;
        internal bool UseLedgerView;
        private LedgerModalView _ledger;
        private readonly List<Rect> _ledgerRows = new List<Rect>();
        private readonly List<Rect> _ledgerOptions = new List<Rect>();
        private int _optionIndex;
        private bool _choicePinned;
        private bool _controllerHints;
        private Rect _confirmChoice;
        private bool _hasOptions;

        private const int MIN_POPUP_W = 48;
        private const int MAX_POPUP_W = CenteredPopupLayout.GridWidth - 2;
        private int _popupW = MIN_POPUP_W;
        private const int POPUP_MAX_VISIBLE = 12;
        private static readonly Color PopupBgColor = new Color(0f, 0f, 0f, 1f);

        // ---- Open state ----
        private bool _isOpen;
        private Entity _target;
        private Cell _cell;
        private string _titleOverride;
        private readonly List<string> _statusLines = new List<string>();

        /// <summary>Status rows render between the title divider and the
        /// action rows; a second divider closes the block. Every layout
        /// consumer (render, border, hit-test, height) derives from HERE
        /// so the four can never disagree.</summary>
        private int StatusBlockRows => _statusLines.Count > 0 ? _statusLines.Count + 1 : 0;
        private int ContentY => 3 + StatusBlockRows;
        /// <summary>Most lines of small description text the menu reserves under its rows.</summary>
        public const int MaxHintRows = 3;
        private int _hintRows;
        /// <summary>Lines reserved for the highlighted row's description (zero when no row has one, so every other menu keeps its shape), plus the divider above them.</summary>
        private int HintBlockRows => _hintRows > 0 || _hasOptions ? _hintRows + (_hasOptions ? 1 : 0) + 1 : 0;
        /// <summary>How many description lines the menu reserves for these rows at this popup width: the most any one of them needs, at most <see cref="MaxHintRows"/>.</summary>
        public static int HintRowsFor(IEnumerable<InventoryAction> actions, int popupWidth)
        {
            int most = 0;
            if (actions != null)
                foreach (var row in actions)
                    if (row?.WorldMenuOptions is { } options)
                        foreach (var option in options) Measure(option.Action);
                    else
                        Measure(row);
            return most;

            void Measure(InventoryAction action)
            {
                string hint = ActionHint(action);
                if (!string.IsNullOrWhiteSpace(hint))
                    most = Mathf.Max(most, WrapHint(hint, popupWidth - 4, MaxHintRows).Count);
            }
        }

        private static string ActionHint(InventoryAction action) => action?.IsDisabled == true ? action.DisabledReason : action?.Hint;
        /// <summary>Wraps a hint at word boundaries into at most <paramref name="maxLines"/> lines of at most <paramref name="width"/> characters; text past the last line ends in "~".</summary>
        public static List<string> WrapHint(string text, int width, int maxLines)
        {
            var lines = new List<string>(); if (string.IsNullOrWhiteSpace(text) || width < 4 || maxLines < 1) return lines;
            var line = new System.Text.StringBuilder(); bool cut = false;
            foreach (string raw in text.Split(' '))
            {
                string word = raw; if (word.Length == 0) continue;
                while (word.Length > width) { if (line.Length > 0) { lines.Add(line.ToString()); line.Clear(); } lines.Add(word.Substring(0, width)); word = word.Substring(width); if (lines.Count >= maxLines) { cut = true; break; } }
                if (cut || lines.Count >= maxLines) { cut = true; break; }
                if (line.Length > 0 && line.Length + 1 + word.Length > width) { lines.Add(line.ToString()); line.Clear(); if (lines.Count >= maxLines) { cut = true; break; } }
                if (line.Length > 0) line.Append(' '); line.Append(word);
            }
            if (!cut && line.Length > 0) lines.Add(line.ToString());
            if (lines.Count > maxLines) { lines.RemoveRange(maxLines, lines.Count - maxLines); cut = true; }
            if (cut && lines.Count > 0) { string last = lines[lines.Count - 1]; lines[lines.Count - 1] = (last.Length >= width ? last.Substring(0, width - 1) : last) + "~"; }
            return lines;
        }
        private const int MAX_STATUS_ROWS = 6;
        private bool _cellIsPile;
        private readonly List<InventoryAction> _actions = new List<InventoryAction>();
        private char[] _shortcuts = System.Array.Empty<char>();
        private int _cursorIndex;
        private int _scrollOffset;
        private bool _hasForgeFinish;

        // The finish button occupies the last visible row, even as the choices above it scroll.
        private int VisibleActionIndex(int row)
        {
            if (_hasForgeFinish && row == Mathf.Min(_actions.Count, POPUP_MAX_VISIBLE) - 1)
                return _actions.Count - 1;
            return _scrollOffset + row;
        }
        private Vector3 _lastMousePosition;

        // ---- Selection output ----
        private bool _selectionMade;
        private InventoryAction _selectedAction;
        private bool _selectionCancelled;

        // ---- Popup positioning / bg-fill tracking (copied idioms from
        //      ContainerPickerUI so the tilemap clear logic is identical) ----
        private int _worldOriginX;
        private int _worldTopY;
        private int _popupH;
        private bool _fgDrawn;
        private int _fgDrawnW;
        private int _fgDrawnH;
        private int _fgDrawnOriginX;
        private int _fgDrawnTopY;
        private bool _bgDrawn;
        private int _bgDrawnW;
        private int _bgDrawnH;
        private int _bgDrawnOriginX;
        private int _bgDrawnTopY;

        // ---- Public API ----

        public bool IsOpen => _isOpen;
        public bool SelectionMade => _selectionMade;
        public bool SelectionCancelled => _selectionCancelled;
        public InventoryAction SelectedAction => _selectedAction;
        /// <summary>Actual mapped letter that selected this action, never the authored Key.
        /// Mouse/Enter/cancel produce None. Capture before ConsumeSelection resets it.</summary>
        public KeyCode SelectedActivationKey { get; private set; }
        public Entity SelectedTarget => _target;
        public Cell SelectedCell => _cell;
        /// <summary>True only for the whole-pile summary menu. An individual
        /// target may share a pile cell without inheriting summary actions.</summary>
        public bool SelectedCellIsPile => _cellIsPile;

        /// <summary>Lines of small description text the open menu reserves under its rows (zero when none of its rows has one).</summary>
        public int HintRows => _hintRows;
        /// <summary>What the highlighted row says it does, or an empty string.</summary>
        public string HighlightedHint => HighlightedAction?.Hint ?? "";

        private InventoryAction HighlightedRow => _isOpen && _cursorIndex >= 0 && _cursorIndex < _actions.Count ? _actions[_cursorIndex] : null;
        private IReadOnlyList<(string Label, InventoryAction Action)> HighlightedOptions => HighlightedRow?.WorldMenuOptions;
        public InventoryAction HighlightedAction => HighlightedOptions is { } options ? options[_optionIndex].Action : HighlightedRow;
        public bool IsTargetPicker => _actions.Count > 0 && _actions.TrueForAll(a => a != null &&
            a.Command != null && a.Command.StartsWith(WorldInteractionSystem.PickTargetCommandPrefix, System.StringComparison.Ordinal));
        public bool HasBackRow => _actions.Exists(a => a != null && a.Command == WorldInteractionSystem.PickCellCommand);

        /// <summary>The heading of the opened group this menu is showing (it ends in a "back" row that names it), or null for an ordinary menu.</summary>
        public string ToolGroupHeading
        {
            get
            {
                foreach (var a in _actions)
                    if (a?.Command != null && a.Command.StartsWith(WorldInteractionSystem.ToolGroupBackPrefix, System.StringComparison.Ordinal)) return WorldInteractionSystem.ToolGroupHeading(a.Command);
                return null;
            }
        }

        /// <summary>The input owner may layer its reader, then rebuild current actions on return.</summary>
        public void HideForReader() => Close();
        internal static bool SameAction(InventoryAction row, InventoryAction identity) => row != null && identity != null
            && row.Name == identity.Name && row.Command == identity.Command && row.FireOnActor == identity.FireOnActor
            && ReferenceEquals(row.Via, identity.Via) && ReferenceEquals(row.WorldMenuInput, identity.WorldMenuInput)
            && ReferenceEquals(row.VisibleWorldTarget, identity.VisibleWorldTarget);

        public void RestoreHighlight(InventoryAction identity)
        {
            if (!_isOpen || identity == null) return;
            for (int row = 0; row < _actions.Count; row++)
            {
                var action = _actions[row];
                if (action?.WorldMenuOptions is { } options)
                {
                    for (int choice = 0; choice < options.Count; choice++)
                        if (SameAction(options[choice].Action, identity))
                        {
                            Show(row, choice);
                            return;
                        }
                }
                else if (SameAction(action, identity))
                {
                    Show(row, 0);
                    return;
                }
            }

            void Show(int row, int choice)
            {
                _cursorIndex = row;
                _optionIndex = choice;
                _choicePinned = HighlightedOptions != null;
                ScrollIntoView();
                Render();
            }
        }

        /// <summary>
        /// Show the menu. <paramref name="actor"/> is accepted for call-site
        /// symmetry but unused (the menu never needed the actor; the dead
        /// field that stored it was removed in the 2026-08 simplification
        /// pass). <paramref name="zone"/> is REQUIRED — the status section
        /// reads tile state through it. Caller is responsible for having run target
        /// resolution + action gathering (via <see cref="WorldInteractionSystem"/>).
        /// An empty/null actions list means the menu renders a single row
        /// reading "(no actions available)" — caller can check emptiness
        /// beforehand and skip opening if they prefer.
        /// A nonblank <paramref name="title"/> displays generic choices instead
        /// of world-object title/status/pile information. Selection is unchanged.
        /// </summary>
        public void Open(Entity actor, Entity target, Cell cell, List<InventoryAction> actions,
            Zone zone, bool isPileSummary = false, string title = null)
        {
            _isOpen = true;
            _target = target;
            _cell = cell;
            _titleOverride = string.IsNullOrWhiteSpace(title) ? null : title;
            // Physical occupancy cannot distinguish a pile summary from the
            // selected owner's menu after the player chooses an exact target.
            _cellIsPile = _titleOverride == null && isPileSummary;
            _actions.Clear();
            if (actions != null)
                _actions.AddRange(actions);
            _statusLines.Clear();
            if (_titleOverride == null)
                _statusLines.AddRange(BuildStatusLinesFor(target, cell, zone, actor, _cellIsPile || IsTargetPicker));
            else if (_titleOverride == WorldMenuLayout.Title(WorldMenuLayout.Brew))
                _statusLines.AddRange(BrewMenuReadout.Lines(actor));
            int finish = _actions.FindIndex(a => a?.Command == "CraftKit");
            _hasForgeFinish = finish >= 0;
            if (_hasForgeFinish && finish != _actions.Count - 1)
            {
                var action = _actions[finish];
                _actions.RemoveAt(finish);
                _actions.Add(action);
            }
            _shortcuts = MenuShortcutMap.ForActions(_actions);
            // Size from every choice once so scrolling cannot move the popup.
            // Leave the established row/hotkey layout intact. Dynamic names
            // beyond the overlay still use the explicit overflow marker/F1 reader.
            _popupW = MIN_POPUP_W;
            foreach (var action in _actions)
            {
                string label = action.Display ?? action.Name ?? "";
                _popupW = Mathf.Max(_popupW, Mathf.Min(label.Length, MAX_POPUP_W - 7) + 7);
            }

            _hintRows = HintRowsFor(_actions, _popupW);
            _hasOptions = _actions.Exists(row => row?.WorldMenuOptions != null);
            FocusRow(0);
            _scrollOffset = 0;
            ReadPointer(out _lastMousePosition, out _);
            _selectionMade = false;
            _selectionCancelled = false;
            _selectedAction = null;
            SelectedActivationKey = KeyCode.None;
            // DIAG [Phase4d] — confirm Open ran with usable state.
            UnityEngine.Debug.Log($"[ActionMenu:ui-open] actions={_actions.Count} " +
                $"Tilemap={(Tilemap != null ? "set" : "NULL")} " +
                $"BgTilemap={(BgTilemap != null ? "set" : "NULL")}");
            Render();
        }

        /// <summary>
        /// Clear the selection flags after the caller has consumed the
        /// result. Does NOT reset target/actor/cell — those remain readable
        /// until the next Open() call.
        /// </summary>
        public void ConsumeSelection()
        {
            _selectionMade = false;
            _selectionCancelled = false;
            _selectedAction = null;
            SelectedActivationKey = KeyCode.None;
        }

        /// <summary>
        /// Per-frame input processing. Returns after any action is
        /// taken (cursor move / select / cancel) so the caller can
        /// immediately poll SelectionMade / SelectionCancelled.
        /// </summary>
        public void HandleInput()
        {
            if (!_isOpen) return;
            if (_controllerHints != NativeGamepadInput.ShowHints) Render();
            SelectedActivationKey = KeyCode.None;

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                Cancel();
                return;
            }

            ReadPointer(out Vector3 mousePosition, out bool mousePressed);
            bool mouseMoved = mousePosition != _lastMousePosition;
            _lastMousePosition = mousePosition;
            if (mouseMoved && !mousePressed) PointAtRow(GetRowAtMouse(), false);

            if (mousePressed)
            {
                if (UseLedgerView && HighlightedOptions != null && _ledger != null
                    && _ledger.TryPoint(_lastMousePosition, out var point))
                {
                    if (_confirmChoice.Contains(point))
                    {
                        SelectAction(_cursorIndex);
                        return;
                    }
                    int option = _ledgerOptions.FindIndex(bounds => bounds.Contains(point));
                    if (option >= 0)
                    {
                        _choicePinned = true;
                        _optionIndex = option;
                        Render();
                        return;
                    }
                }
                int clickedRow = GetRowAtMouse();
                if (clickedRow >= 0 && clickedRow < _actions.Count)
                {
                    PointAtRow(clickedRow, true);
                    return;
                }
                if (clickedRow < 0)
                {
                    // Click outside menu area: treat as cancel.
                    Cancel();
                    return;
                }
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_cursorIndex > 0)
                {
                    int previous = _hasForgeFinish && _cursorIndex == _actions.Count - 1
                        ? VisibleActionIndex(Mathf.Min(_actions.Count, POPUP_MAX_VISIBLE) - 2)
                        : _cursorIndex - 1;
                    FocusRow(previous);
                    ScrollIntoView();
                    Render();
                }
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_cursorIndex < _actions.Count - 1)
                {
                    FocusRow(_cursorIndex + 1);
                    ScrollIntoView();
                    Render();
                }
                return;
            }

            if (NavigateList()) return;

            if (_hasForgeFinish && HighlightedOptions == null && InputHelper.GetKeyDown(KeyCode.LeftArrow))
            {
                FocusRow(_actions.Count - 1);
                Render();
                return;
            }

            if (HighlightedOptions != null
                && (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.RightArrow)))
            {
                int change = InputHelper.GetKeyDown(KeyCode.LeftArrow) ? -1 : 1;
                _choicePinned = true;
                _optionIndex = Mathf.Clamp(_optionIndex + change, 0, HighlightedOptions.Count - 1);
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                SelectAction(_cursorIndex);
                return;
            }

            // Match the same resolved binding that the row displays.
            for (int i = 0; i < _actions.Count; i++)
            {
                var key = MenuShortcutMap.Key(_shortcuts[i]);
                if (key != KeyCode.None && InputHelper.GetKeyDown(key))
                {
                    // A price may have been hidden while another row was in focus.
                    // The first shortcut reveals it just like clicking the row.
                    if (_actions[i].FocusOptionsOnShortcut && (i != _cursorIndex || !_choicePinned))
                    {
                        FocusRow(i);
                        _choicePinned = true;
                        ScrollIntoView();
                        Render();
                        return;
                    }
                    SelectedActivationKey = key;
                    SelectAction(i);
                    return;
                }
            }
        }

        private bool NavigateList()
        {
            // A forge's finish button stays below the page of materials.
            int fixedRows = _hasForgeFinish ? 1 : 0;
            int rows = _actions.Count - fixedRows;
            if (rows <= 0) return false;
            int page = POPUP_MAX_VISIBLE - fixedRows;
            int next;
            if (InputHelper.GetKeyDown(KeyCode.Home)) next = 0;
            else if (InputHelper.GetKeyDown(KeyCode.End)) next = rows - 1;
            else
            {
                if (rows <= page) return false;
                int step;
                if (InputHelper.GetKeyDown(KeyCode.PageUp)) step = -page;
                else if (InputHelper.GetKeyDown(KeyCode.PageDown)) step = page;
                else return false;

                int from = _cursorIndex < rows ? _cursorIndex : _scrollOffset + page - 1;
                next = Mathf.Clamp(from + step, 0, rows - 1);
                _scrollOffset = Mathf.Clamp(_scrollOffset + step, 0, rows - page);
            }
            if (_cursorIndex != next) FocusRow(next);
            ScrollIntoView();
            Render();
            return true;
        }

        // ---- Selection helpers ----

        private void SelectAction(int index)
        {
            if (index < 0 || index >= _actions.Count) return;
            if (index != _cursorIndex)
            {
                FocusRow(index);
                ScrollIntoView();
            }
            var action = HighlightedAction;
            // A disabled row says why and nothing else: no selection, no turn, no transaction, and the menu stays open.
            if (action?.IsDisabled == true)
            {
                SelectedActivationKey = KeyCode.None;
                ReportDisabled(action);
                Render();
                return;
            }
            _selectionMade = true;
            _selectedAction = action;
            Close();
        }

        // A trip to the choices and back crosses other actions. Once a row
        // or option was chosen explicitly, only a click may change rows.
        private void PointAtRow(int row, bool pressed)
        {
            if (row < 0 || row >= _actions.Count) return;
            if (!pressed && (_choicePinned || row == _cursorIndex)) return;
            if (pressed && (_actions[row]?.WorldMenuOptions == null
                || RowDisabled(_actions[row]) || row == _cursorIndex && _choicePinned))
            {
                SelectAction(row);
                return;
            }
            FocusRow(row);
            _choicePinned = pressed;
            Render();
        }

        private void FocusRow(int index)
        {
            _choicePinned = false;
            _cursorIndex = index;
            _optionIndex = 0;
            if (HighlightedOptions is not { } options) return;
            for (int i = 0; i < options.Count; i++)
                if (!options[i].Action.IsDisabled)
                {
                    _optionIndex = i;
                    return;
                }
        }

        /// <summary>Logs a disabled row's reason and records the refusal (spec S3). Shared by Enter, click, hotkey and controller selection.</summary>
        public static void ReportDisabled(InventoryAction action)
        {
            if (action == null) return;
            MessageLog.Add(action.DisabledReason);
            Diag.Record("event", "ActionDisabled", payload: new { code = action.DisabledCode, command = action.Command, name = action.Name });
        }

        private void Cancel()
        {
            _selectionCancelled = true;
            _selectedAction = null;
            SelectedActivationKey = KeyCode.None;
            Close();
        }

        private void Close()
        {
            _ledger?.Hide();
            ClearFgRegion();
            ClearBgRegion();
            _isOpen = false;
            // Actions kept for the caller; cleared on next Open.
        }

        private void OnDisable()
        {
            if (_isOpen) Cancel();
        }

        private void ScrollIntoView()
        {
            int visible = Mathf.Min(_actions.Count, POPUP_MAX_VISIBLE);
            if (_hasForgeFinish)
            {
                if (_cursorIndex == _actions.Count - 1) return;
                visible--;
            }
            if (visible <= 0) return;

            if (_cursorIndex < _scrollOffset)
                _scrollOffset = _cursorIndex;
            else if (_cursorIndex >= _scrollOffset + visible)
                _scrollOffset = _cursorIndex - visible + 1;
        }

        // ---- Rendering ----
        //
        // Layout (width = _popupW, height = actions + 4 + 1 title line):
        //
        //   ┌──────────────────────────────────────────────┐
        //   │ {title — cell description}                   │
        //   ├──────────────────────────────────────────────┤
        //   │ > a) open                                    │
        //   │   b) examine                                 │
        //   └──────────────────────────────────────────────┘
        //     [Enter]select [Esc]cancel

        /// <summary>
        /// Names the selected entity and shows its health. A pile summary or
        /// target picker instead describes the cell as a whole.
        /// Status remains in its own section (see <see cref="BuildStatusLinesFor"/>).
        /// </summary>
        public static string BuildTitleFor(Cell cell, Entity target, bool summarizeCell = false)
        {
            string title = summarizeCell ? null : WorldInteractionSystem.DescribeEntity(target, cell);
            if (title == null) return WorldInteractionSystem.DescribeCell(cell);

            string health = HealthReadout.Describe(target);
            return health.Length > 0 ? title + "  [" + health + "]" : title;
        }

        /// <summary>
        /// The status SECTION rendered between the title and the action
        /// rows — the 'c'-menu view of the same CellStatusReadout that
        /// feeds look mode ("one snapshot, three renderers").
        ///
        /// <para><b>Attribution rule:</b> statuses are never pooled. The
        /// target's afflictions render under an "Afflicted:" header (on
        /// pile cells the header carries the target's NAME, because the
        /// pile title doesn't), and the CELL's tile state renders as its
        /// own "On the ground:" line — an NPC's frozen status and the
        /// tile's water can share a cell without sharing a line.</para>
        ///
        /// <para>Capped at <see cref="MAX_STATUS_ROWS"/> rows with an
        /// "...and N more" tail — Examine carries the full
        /// list.</para>
        /// </summary>
        public static List<string> BuildStatusLinesFor(Entity target, Cell cell, Zone zone, Entity viewer = null,
            bool? summarizeCell = null)
        {
            var lines = new List<string>();
            CellStatusReadout.AppendAfflictionLines(target, lines, zone, cell);

            if (lines.Count > 0 && cell != null && WorldInteractionSystem.IsPileCell(cell)
                && target != null)
            {
                // Pile titles name the pile, not the target — re-own the
                // header so the afflictions cannot be misattributed.
                lines[0] = target.GetDisplayName() + " - " + lines[0].ToLowerInvariant();
            }

            // A fire or torch always says its fuel and what that is in turns (not on a pile summary, whose lines are not about one thing).
            string fuelLine = null;
            int fuelRows = 0;
            if (CellStatusReadout.TryFireLines(target, out var fireFuel, out var fireTurns)
                || CellStatusReadout.TryTorchLines(target, out fireFuel, out fireTurns, out _))
            {
                fuelLine = null;
                var fireAnchor = zone?.GetEntityCell(target);
                if (zone != null && cell?.ParentZone == zone && cell.Explored && cell.IsVisible
                    && zone.GetCell(cell.X, cell.Y) == cell && target.SpatialZone == zone
                    && fireAnchor?.ParentZone == zone && zone.GetCell(fireAnchor.X, fireAnchor.Y) == fireAnchor
                    && fireAnchor.Objects.Contains(target)
                    && cell.Occupants.Contains(target) && !WorldInteractionSystem.IsPileCell(cell)
                    && target.GetPart<RenderPart>()?.ParentEntity == target && target.GetPart<RenderPart>().Visible
                    && target.GetPart<PhysicsPart>()?.ParentEntity == target
                    && target.GetPart<PhysicsPart>().InInventory == null && target.GetPart<PhysicsPart>().Equipped == null)
                {
                    lines.InsertRange(0, new[] { fireFuel, fireTurns });
                    fuelRows = 2;
                }
            }
            else
            {
                fuelLine = cell != null && WorldInteractionSystem.IsPileCell(cell) ? null : CellStatusReadout.FuelLine(target);
                if (fuelLine != null) { lines.Insert(0, fuelLine); fuelRows = 1; }
            }

            // Without an explicit selection a pile has no single owner. After a pick,
            // recheck the exact visible target before showing its own menu status.
            bool pile = WorldInteractionSystem.IsPileCell(cell);
            if (viewer != null && target != null && summarizeCell != true
                && (!pile || summarizeCell == false && CellStatusReadout.IsDisclosedCell(zone, cell)
                    && WorldResourceActions.DisclosedGroundOccupant(target, zone, cell)
                    && WorldResourceActions.Nearby(viewer, target, zone)))
            {
                var station = new List<string>(); StateReader.CollectMenuStatus(target, zone, cell, viewer, station);
                lines.InsertRange(fuelRows, station);
            }

            if (zone != null && cell != null)
            {
                string air = CellStatusReadout.PoisonGasLine(zone, cell);
                if (!string.IsNullOrEmpty(air))
                    lines.Add(air);
                string ground = CellStatusReadout.GroundLine(zone, cell, includeFishActivity: true, includePoisonGas: false);
                if (!string.IsNullOrEmpty(ground))
                    lines.AddRange(ground.Split('\n'));
            }

            if (lines.Count > MAX_STATUS_ROWS)
            {
                int extra = lines.Count - (MAX_STATUS_ROWS - 1);
                lines.RemoveRange(MAX_STATUS_ROWS - 1, extra);
                lines.Add("...and " + extra + " more (see Examine)");
            }
            return lines;
        }

        private string BuildTitle() => _titleOverride ?? BuildTitleFor(_cell, _target, _cellIsPile || IsTargetPicker);

        private void Render()
        {
            _controllerHints = NativeGamepadInput.ShowHints;
            if (UseLedgerView) { RenderLedger(); return; }
            if (Tilemap == null) return;

            ClearFgRegion();
            ClearBgRegion();
            ComputePopupPosition();

            int totalRows = _actions.Count;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int borderH = visibleCount + 4 + StatusBlockRows + HintBlockRows;

            ClearRegion(0, 0, _popupW, _popupH);
            DrawBgFill(0, 0, _popupW, _popupH);
            DrawPopupBorder(0, 0, _popupW, borderH, _statusLines.Count, visibleCount, HintBlockRows);


            // Generic choices supply their own title; world menus describe the cell.
            string title = BuildTitle();
            int maxTitleLen = _popupW - 4;
            if (!string.IsNullOrEmpty(title) && title.Length > maxTitleLen)
                title = title.Substring(0, maxTitleLen - 1) + "~";
            DrawText(2, 1, title, QudColorParser.BrightYellow);

            // Hint row at the bottom-right of title bar
            bool controller = _controllerHints;
            string hint = controller ? "[A]ok [B]back" : "[Enter]ok [Esc]x";
            int hintX = _popupW - hint.Length - 2;
            if (hintX > title.Length + 4)
                DrawText(hintX, 1, hint, QudColorParser.DarkGray);

            // Status section: the target's afflictions + the cell's
            // ground state, between the title divider and the actions
            // (attribution rule: two owners, two labeled groups).
            for (int si = 0; si < _statusLines.Count; si++)
            {
                string line = _statusLines[si];
                int maxLineLen = _popupW - 4;
                if (line.Length > maxLineLen)
                    line = line.Substring(0, maxLineLen - 1) + "~";
                bool isTerrainCondition = line.StartsWith("On the ground:") || line.StartsWith("Air:");
                DrawText(2, 3 + si, line,
                    isTerrainCondition ? QudColorParser.BrightCyan : QudColorParser.Gray);
            }

            int contentY = ContentY;
            if (totalRows == 0)
            {
                DrawText(2, contentY, "(no actions available)", QudColorParser.DarkGray);
            }
            else
            {
                for (int vi = 0; vi < visibleCount; vi++)
                {
                    int idx = VisibleActionIndex(vi);
                    if (idx >= totalRows) break;

                    int rowY = contentY + vi;
                    bool selected = idx == _cursorIndex;
                    var action = _actions[idx];

                    if (selected)
                        DrawChar(1, rowY, '>', QudColorParser.White);

                    char hotkey = _shortcuts[idx];
                    if (hotkey != '\0')
                    {
                        DrawText(2, rowY, hotkey + ")",
                            selected ? QudColorParser.White : QudColorParser.Gray);
                    }

                    string label = action.Display ?? action.Name ?? "";
                    int maxLabelLen = _popupW - 7;
                    if (label.Length > maxLabelLen)
                        label = label.Substring(0, maxLabelLen - 1) + "~";
                    // A disabled row is listed, but dim even when highlighted.
                    DrawText(5, rowY, label,
                        RowDisabled(action) ? QudColorParser.DarkGray : GuidedLesson.Suggests(CavesOfOoo.Storylets.StoryletPart.LocalPlayer, action, _target, _cell, _cellIsPile) ? QudColorParser.BrightYellow : selected ? QudColorParser.White : QudColorParser.Gray);
                }

                if (_scrollOffset > 0)
                    DrawChar(_popupW - 2, contentY, '^', QudColorParser.Gray);
                if (_scrollOffset + visibleCount < totalRows)
                    DrawChar(_popupW - 2, contentY + visibleCount - (_hasForgeFinish ? 2 : 1), 'v', QudColorParser.Gray);
            }
            // The highlighted row says what it does, in small text under the list.
            int hintY = contentY + visibleCount + 1;
            if (_hasOptions)
            {
                if (HighlightedOptions is { } options)
                {
                    string choice = "[< >] " + options[_optionIndex].Label;
                    DrawText(2, hintY, choice, QudColorParser.BrightYellow);
                }
                hintY++;
            }
            var described = WrapHint(ActionHint(HighlightedAction), _popupW - 4, _hintRows);
            for (int hi = 0; hi < described.Count; hi++) DrawText(2, hintY + hi, described[hi], QudColorParser.Gray);
            string footer = controller
                ? (_titleOverride != null ? "[A]select [B]back" : "[A]select [B]back [LT+RT]details")
                : (_titleOverride != null ? "[Enter]ok [Esc]back" : "[F1]details [Enter]ok [Esc]back");
            if (_hasForgeFinish) footer = "[Left]focus finish  " + footer;
            DrawText(2, borderH, footer, QudColorParser.Gray);
            _fgDrawn = true;
            _fgDrawnW = _popupW;
            _fgDrawnH = _popupH;
            _fgDrawnOriginX = _worldOriginX;
            _fgDrawnTopY = _worldTopY;
        }

        private void RenderLedger()
        {
            const int width = 940, line = 34, step = 39;
            int count = Mathf.Min(_actions.Count, POPUP_MAX_VISIBLE);
            int statusHeight = _statusLines.Count == 0 ? 0 : _statusLines.Count * 20 + 18;
            int hintLines = Mathf.Max(_hintRows, _actions.Exists(RowDisabled) ? 2 : 0);
            if (_actions.Exists(row => row?.BoxGuardReach != null)) hintLines = Mathf.Max(hintLines, 3);
            int hintHeight = (hintLines == 0 ? 0 : 24 + hintLines * 23) + (_hasOptions ? 38 : 0);
            int rangeHeight = _actions.Count > count ? 24 : 0;
            int height = 78 + statusHeight + Mathf.Max(1, count) * step + rangeHeight + hintHeight + 48;
            _ledger ??= LedgerModalView.Create(transform, "WorldActionLedger");
            _ledger.Begin(PopupCamera, width, height);
            bool details = _titleOverride == null || ToolGroupHeading != null;
            string footer = _controllerHints ? "A Select    B Back" : "Enter Select    Esc Back";
            if (_hasOptions) footer = (_controllerHints ? "D-pad ←/→ Change choice    " : "←/→ Change choice    ") + footer;
            if (details) footer += _controllerHints ? "    LT + RT Details" : "    F1 Details";
            if (_hasForgeFinish) footer = (_controllerHints ? "D-pad ← Focus finish    " : "← Focus finish    ") + footer;
            _ledger.Card(BuildTitle(), footer, fitTitle: true);

            int y = 74;
            if (statusHeight > 0)
            {
                _ledger.Box(new Rect(24, y, width - 48, statusHeight - 7), LPanel);
                y += 5;
                foreach (string status in _statusLines)
                {
                    var color = status.StartsWith("On the ground:") || status.StartsWith("Air:") ? LGreen : LMuted;
                    _ledger.Label(new Rect(36, y, width - 72, 20), status, color, 16, fit: true);
                    y += 20;
                }
                y += 13;
            }

            _ledgerRows.Clear();
            _ledgerOptions.Clear();
            _confirmChoice = default;
            if (count == 0)
            {
                _ledger.Label(new Rect(28, y, width - 56, step), "No actions available", LMuted);
                y += step;
            }
            for (int i = 0; i < count && _scrollOffset + i < _actions.Count; i++)
            {
                int index = VisibleActionIndex(i);
                var action = _actions[index];
                var row = new Rect(24, y, width - 48, line);
                _ledgerRows.Add(row);
                string key = _shortcuts[index] == '\0' || _controllerHints ? null : _shortcuts[index].ToString();
                bool disabled = RowDisabled(action);
                bool guided = !disabled && GuidedLesson.Suggests(CavesOfOoo.Storylets.StoryletPart.LocalPlayer, action, _target, _cell, _cellIsPile);
                string aside = disabled ? "Unavailable" : action?.WorldMenuAside;
                if (!disabled && !guided && string.IsNullOrEmpty(aside) && action?.WorldMenuOptions != null
                    && !_controllerHints)
                    aside = index == _cursorIndex && _choicePinned ? "Selected" : "Click to pick";
                if (guided && string.IsNullOrEmpty(aside)) aside = "Quest step";
                _ledger.Row(row, action?.Display ?? action?.Name, index == _cursorIndex, key, aside, disabled);
                if (guided)
                    _ledger.Box(new Rect(row.xMax - 4, row.y + 3, 4, row.height - 6), LGold);
                y += step;
            }
            if (rangeHeight > 0)
            {
                int fixedRows = _hasForgeFinish ? 1 : 0;
                _ledger.Label(new Rect(24, y, width - 236, 20),
                    _controllerHints ? "Right stick ↑/↓  Page" : "PgUp/PgDn  Page     Home/End  First/last",
                    LMuted, 15, TextAnchor.MiddleLeft);
                _ledger.Label(new Rect(width - 212, y, 188, 20),
                    $"{_scrollOffset + 1}–{_scrollOffset + count - fixedRows} of {_actions.Count - fixedRows}",
                    LMuted, 15, TextAnchor.MiddleRight);
                y += rangeHeight;
            }
            if (hintHeight > 0 && HighlightedAction is { } selected)
            {
                string hint = ActionHint(selected);
                if (!string.IsNullOrWhiteSpace(hint))
                {
                    _ledger.Box(new Rect(24, y + 2, width - 48, hintHeight - 3), LPanel);
                    int textY = y + 30, textWidth = width - 72;
                    if (HighlightedOptions is { } options)
                    {
                        bool confirm = _choicePinned && !selected.IsDisabled && !_controllerHints;
                        float stride = Mathf.Min(172f, (width - 72f - (confirm ? 112 : 0)) / options.Count);
                        for (int i = 0; i < options.Count; i++)
                        {
                            var chip = new Rect(36 + stride * i, y + 8, stride - 8, 29);
                            _ledgerOptions.Add(chip);
                            _ledger.Frame(chip, i == _optionIndex ? LGold : LBorder, i == _optionIndex ? LSelected : LBackground);
                            _ledger.Label(chip, options[i].Label, options[i].Action.IsDisabled ? LMuted : LInk, 16, TextAnchor.MiddleCenter, fit: true);
                        }
                        if (confirm)
                        {
                            _confirmChoice = new Rect(width - 140, y + 8, 104, 29);
                            _ledger.Frame(_confirmChoice, LGold, LSelected);
                            _ledger.Label(_confirmChoice, "Confirm", LGold, 16, TextAnchor.MiddleCenter);
                        }
                        textY = y + 46;
                    }
                    else if (!selected.IsDisabled && selected.BoxGuardReach is { } reach)
                    {
                        textWidth -= 136;
                        _ledger.Label(new Rect(36, y + 7, textWidth, 21),
                            "Guard reach     + In reach     − Out of reach     ? Unchecked", LGold, 15, bold: true);
                        DrawGuardReach(reach, width - 152, y + 9);
                    }
                    else
                        _ledger.Label(new Rect(36, y + 7, width - 72, 21),
                            selected.IsDisabled ? "Unavailable" : "Action details", selected.IsDisabled ? LRed : LGold, 15, bold: true);
                    _ledger.Label(new Rect(36, textY, textWidth, y + hintHeight - textY), hint,
                        LInk, 18, TextAnchor.UpperLeft, wrap: true, fit: true);
                }
            }
            _ledger.End();
        }

        // Only the observed positions carried by the chosen action. An absent
        // square may be unapproachable or unseen. Neither is a known gap.
        private void DrawGuardReach(FieldSiteCoverage.Report report, int x, int y)
        {
            Rect Tile(int dx, int dy) => new Rect(x + (dx + 1) * 39, y + (dy + 1) * 25, 37, 23);
            var center = Tile(0, 0);
            _ledger.Box(center, LBackground);
            _ledger.Label(center, "BOX", LGold, 14, TextAnchor.MiddleCenter, bold: true);
            for (int i = 0; i < 8; i++)
            {
                var (dx, dy) = MovementSystem.DirectionToDelta(i);
                var tile = Tile(dx, dy);
                bool? inReach = null;
                foreach (var lane in report.Contacts)
                    if (lane.Bearing == i && lane.Known)
                    {
                        inReach = lane.Strength >= FieldSiteCoverage.RequiredStrength;
                        break;
                    }
                _ledger.Box(tile, inReach == true ? LSelected : LBackground);
                _ledger.Label(tile, inReach switch { true => "+", false => "−", _ => "?" },
                    inReach switch { true => LGreen, false => LInk, _ => LMuted }, 18, TextAnchor.MiddleCenter, bold: true);
            }
        }

        private static bool RowDisabled(InventoryAction row)
        {
            if (row?.WorldMenuOptions is not { } options) return row?.IsDisabled == true;
            foreach (var option in options)
                if (!option.Action.IsDisabled) return false;
            return true;
        }

        private void ComputePopupPosition()
        {
            int totalRows = _actions.Count;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            _popupH = visibleCount + 5 + StatusBlockRows + HintBlockRows;
            _worldOriginX = CenteredPopupLayout.GetCenteredOriginX(_popupW);
            _worldTopY = CenteredPopupLayout.GetCenteredTopY(_popupH);
        }

        // Keep position and edge on the same backend, as inventory/hotbar do.
        // Legacy coordinates can remain stale while native clicks are delivered.
        private static void ReadPointer(out Vector3 position, out bool pressed)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.enabled)
            {
                position = mouse.position.ReadValue();
                pressed = mouse.leftButton.wasPressedThisFrame;
                return;
            }
            position = Input.mousePosition;
            pressed = Input.GetMouseButtonDown(0);
        }

        private int GetRowAtMouse()
        {
            // HandleInput captures this pointer once before hover/click dispatch.
            if (UseLedgerView)
            {
                if (_ledger == null || !_ledger.TryPoint(_lastMousePosition, out var point)) return -1;
                for (int i = 0; i < _ledgerRows.Count; i++)
                    if (_ledgerRows[i].Contains(point)) return VisibleActionIndex(i);
                return -1;
            }
            if (!CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap, _lastMousePosition,
                    out int gridX, out int gridY))
                return -1;

            int gx = gridX - _worldOriginX;
            int gy = _worldTopY - gridY;

            int totalRows = _actions.Count;
            int visibleCount = Mathf.Min(totalRows, POPUP_MAX_VISIBLE);
            int contentY = ContentY;

            if (gx > 0 && gx < _popupW - 1 && gy >= contentY && gy < contentY + visibleCount)
            {
                int vi = gy - contentY;
                int rowIdx = VisibleActionIndex(vi);
                if (rowIdx < totalRows)
                    return rowIdx;
            }

            return -1;
        }

        // ---- Tilemap primitives (identical to ContainerPickerUI) ----

        private void ClearRegion(int gx, int gy, int width, int height)
        {
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int wx = _worldOriginX + gx + dx;
                    int wy = _worldTopY - (gy + dy);
                    Tilemap.SetTile(new Vector3Int(wx, wy, 0), null);
                }
            }
        }

        private void DrawBgFill(int gx, int gy, int width, int height)
        {
            if (BgTilemap == null) return;
            var blockTile = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if (blockTile == null) return;

            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int wx = _worldOriginX + gx + dx;
                    int wy = _worldTopY - (gy + dy);
                    var pos = new Vector3Int(wx, wy, 0);
                    BgTilemap.SetTile(pos, blockTile);
                    BgTilemap.SetTileFlags(pos, TileFlags.None);
                    BgTilemap.SetColor(pos, PopupBgColor);
                }
            }

            _bgDrawn = true;
            _bgDrawnW = width;
            _bgDrawnH = height;
            _bgDrawnOriginX = _worldOriginX + gx;
            _bgDrawnTopY = _worldTopY - gy;
        }

        // Clear where the previous menu was actually drawn, before a new
        // width/height recenters it. This also works without optional backing.
        private void ClearFgRegion()
        {
            if (!_fgDrawn || Tilemap == null) return;
            for (int y = 0; y < _fgDrawnH; y++)
                for (int x = 0; x < _fgDrawnW; x++)
                    Tilemap.SetTile(new Vector3Int(_fgDrawnOriginX + x, _fgDrawnTopY - y, 0), null);
            _fgDrawn = false;
        }

        private void ClearBgRegion()
        {
            if (!_bgDrawn || BgTilemap == null) return;

            for (int dy = 0; dy < _bgDrawnH; dy++)
            {
                for (int dx = 0; dx < _bgDrawnW; dx++)
                {
                    int wx = _bgDrawnOriginX + dx;
                    int wy = _bgDrawnTopY - dy;
                    BgTilemap.SetTile(new Vector3Int(wx, wy, 0), null);
                }
            }

            _bgDrawn = false;
        }

        private void DrawPopupBorder(int x, int y, int w, int h, int statusRows, int contentRows, int hintBlockRows = 0)
        {
            DrawChar(x, y, CP437TilesetGenerator.BoxTopLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, y, CP437TilesetGenerator.BoxTopRight, QudColorParser.Gray);

            DrawChar(x, y + 1, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
            DrawChar(x + w - 1, y + 1, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);

            DrawChar(x, y + 2, CP437TilesetGenerator.BoxTeeLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y + 2, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, y + 2, CP437TilesetGenerator.BoxTeeRight, QudColorParser.Gray);

            int rowY = y + 3;
            for (int r = 0; r < statusRows; r++, rowY++)
            {
                DrawChar(x, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
                DrawChar(x + w - 1, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
            }
            if (statusRows > 0)
            {
                // Second divider closes the status block.
                DrawChar(x, rowY, CP437TilesetGenerator.BoxTeeLeft, QudColorParser.Gray);
                for (int i = 1; i < w - 1; i++)
                    DrawChar(x + i, rowY, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
                DrawChar(x + w - 1, rowY, CP437TilesetGenerator.BoxTeeRight, QudColorParser.Gray);
                rowY++;
            }

            for (int r = 0; r < contentRows; r++, rowY++)
            {
                DrawChar(x, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
                DrawChar(x + w - 1, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
            }

            if (hintBlockRows > 0)
            {
                // A divider, then the lines the highlighted row's description is written on.
                DrawChar(x, rowY, CP437TilesetGenerator.BoxTeeLeft, QudColorParser.Gray);
                for (int i = 1; i < w - 1; i++)
                    DrawChar(x + i, rowY, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
                DrawChar(x + w - 1, rowY, CP437TilesetGenerator.BoxTeeRight, QudColorParser.Gray);
                rowY++;
                for (int r = 1; r < hintBlockRows; r++, rowY++)
                {
                    DrawChar(x, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
                    DrawChar(x + w - 1, rowY, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
                }
            }

            int botY = rowY;
            DrawChar(x, botY, CP437TilesetGenerator.BoxBottomLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, botY, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, botY, CP437TilesetGenerator.BoxBottomRight, QudColorParser.Gray);
        }

        private void DrawChar(int gx, int gy, char c, Color color)
        {
            if (Tilemap == null) return;
            int wx = _worldOriginX + gx;
            int wy = _worldTopY - gy;
            var tilePos = new Vector3Int(wx, wy, 0);
            var tile = CP437TilesetGenerator.GetUiTile(c);
            if (tile == null) return;

            Tilemap.SetTile(tilePos, tile);
            Tilemap.SetTileFlags(tilePos, TileFlags.None);
            Tilemap.SetColor(tilePos, color);
        }

        private void DrawText(int gx, int gy, string text, Color color)
        {
            if (text == null || Tilemap == null) return;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') continue;
                DrawChar(gx + i, gy, c, color);
            }
        }
    }
}

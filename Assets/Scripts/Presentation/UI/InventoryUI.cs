using System.Linq;
using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core.Inventory.Planning;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Owns inventory state and commands across Equipment, Inventory, Tinkering,
    /// Abilities, Crafting and Loadouts. A retained camera-bound ledger paints the view;
    /// the original transactions and input controller retain gameplay authority.
    /// </summary>
    public partial class InventoryUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Entity PlayerEntity;
        public Zone CurrentZone;
        public EntityFactory EntityFactory;

        // Layout constants (80x45 grid)
        private const int W = 80;
        private const int H = 45;
        private const int DIVIDER_X = 30;
        private const int RIGHT_START = 31;
        private const int RIGHT_W = W - RIGHT_START; // 49
        private const int CONTENT_START = 2;
        private const int CONTENT_END = 42;
        private const int VISIBLE_ROWS = CONTENT_END - CONTENT_START;
        private const int BOX_W = 5;
        private const int BOX_H = 3;
        private const int PANEL_EQUIPMENT = 0;
        private const int PANEL_INVENTORY = 1;
        private const int PANEL_TINKERING = 2;
        private const int PANEL_ABILITIES = 3;
        private const int PANEL_CRAFTING = 4;
        private const int PANEL_LOADOUTS = 5;
        private const int PANEL_TOOLS = 6;

        // Abilities tab layout
        private const int ABILITIES_INFO_X = 6;              // where name/flavor/mechanics/signature start
        private const int ABILITIES_ROWS_PER_OCCUPIED = 4;   // name + flavor + mechanics + signature
        private const int ABILITIES_ROWS_PER_EMPTY = 1;      // just a "---" line
        private const int ABILITIES_ROW_SEPARATOR = 1;       // blank row between slots
        private const int STATS_PANEL_X = 1;
        private const int STATS_PANEL_Y = 2;
        private const int STATS_PANEL_ROWS = 7;
        private const int STATS_VALUE_MAX_LEN = 7;
        private static readonly int[] STATS_COLUMN_X = { 1, 17 };

        private const int TINKER_DIVIDER_X = 50;
        private const int TINKER_LIST_START_Y = 3;
        private const int TINKER_LIST_END_Y = 15;
        private const int TINKER_DESC_START_Y = 18;
        private static readonly char[] TinkerBitOrder = { 'R', 'G', 'B', 'C', 'r', 'g', 'b', 'c', 'K', 'W', 'Y', 'M' };

        // Equip popup constants
        private const int POPUP_W = 46;
        private const int POPUP_MAX_VISIBLE = 25;

        private bool _isOpen;
        private int _panel; // Equipment, Inventory, Tinkering, Abilities, Crafting, Loadouts
        private InventoryScreenData.ScreenState _state;

        // Inventory list state (right panel)
        private int _cursorIndex;
        private int _scrollOffset;
        private List<DisplayRow> _rows = new List<DisplayRow>();

        // Equipment paperdoll state (left panel)
        private List<InventoryScreenData.EquipmentSlot> _equipSlots;
        private int _equipCursorIndex;

        // Tinkering tab state
        private enum TinkeringMode { Build, Mod }
        private TinkeringMode _tinkeringMode = TinkeringMode.Build;
        private int _tinkerCursorIndex;
        private int _tinkerScrollOffset;
        private List<TinkeringRecipeRow> _tinkerRows = new List<TinkeringRecipeRow>();

        // Equip-from-slot popup (equipment panel)
        private EquipPopupState _equipPopup;

        // Displacement confirmation popup
        private DisplaceConfirmState _displaceConfirm;

        // Item action popup (inventory panel)
        private ItemActionPopupState _itemActionPopup;

        // Mod target picker popup (tinkering mod panel)
        private ModTargetPopupState _modTargetPopup;

        // Abilities tab state
        private int _abilitiesCursorSlot;    // 0..9, currently highlighted slot
        private int _abilitiesScrollOffset;  // screen-row offset used for scrolling the slot list
        // Cached screen row at which each slot's block starts (pre-scroll); index = slot number.
        // -1 means "slot not laid out this frame". Populated by RenderAbilitiesPanel and read by
        // GetAbilitySlotAtMouse for variable-height row hit testing.
        private readonly int[] _slotScreenRows = new int[ActivatedAbilitiesPart.SlotCount];

        // Grimoire picker popup (abilities panel)
        private GrimoirePickerState _grimoirePicker;
        private PendingThrowRequest _pendingThrowRequest;
        PendingPourRequest _pendingPour;
        EmergencyDousingActions.DrenchIntent _pendingDrench;
        private Entity _pendingHoe;
        HeldFixtureActions.PanelRun _pendingPanels;

        // Action outcomes belong to the current menu/selection, not the message log.
        private string _actionStatus = string.Empty;
        private bool _actionStatusSuccess;
        private object _actionStatusContext;
        private int _actionStatusPanel, _actionStatusMode;

        private object CurrentActionContext()
        {
            if (_panel == PANEL_LOADOUTS) return SelectedLoadout();
            if (_displaceConfirm != null) return _displaceConfirm;
            if (_equipPopup != null) return _equipPopup;
            if (_itemActionPopup != null) return _itemActionPopup;
            if (_modTargetPopup != null) return _modTargetPopup;
            if (_grimoirePicker != null) return _grimoirePicker;
            if (_panel == PANEL_TINKERING && _tinkerCursorIndex >= 0 && _tinkerCursorIndex < _tinkerRows.Count)
                return _tinkerRows[_tinkerCursorIndex].Recipe;
            if (_panel == PANEL_INVENTORY && _cursorIndex >= 0 && _cursorIndex < _rows.Count)
                return _rows[_cursorIndex].Item?.Item;
            return null;
        }

        private int CurrentActionMode()
        {
            if (_itemActionPopup != null) return _itemActionPopup.InBodyPartPicker ? 1 : 0;
            if (_panel == PANEL_CRAFTING) return (int)_craftingMode;
            if (_panel == PANEL_TINKERING) return (int)_tinkeringMode;
            return _panel == PANEL_EQUIPMENT ? _equipCursorIndex : 0;
        }

        private void ClearActionStatus()
        { _actionStatus = string.Empty; _actionStatusContext = null; _actionStatusSuccess = false; }

        private void SetActionFailure(string reason)
        {
            _actionStatusSuccess = false;
            _actionStatus = string.IsNullOrWhiteSpace(reason) ? "That action could not be completed." : reason;
            _actionStatusContext = CurrentActionContext();
            _actionStatusPanel = _panel;
            _actionStatusMode = CurrentActionMode();
        }

        private void ShowActionFailure(string reason)
        { SetActionFailure(reason); MessageLog.Add(_actionStatus); }

        private void SetActionSuccess(string message)
        {
            _actionStatus = message;
            _actionStatusSuccess = true;
            _actionStatusContext = CurrentActionContext();
            _actionStatusPanel = _panel;
            _actionStatusMode = CurrentActionMode();
        }

        private void RefreshActionStatusContext()
        {
            if (!string.IsNullOrEmpty(_actionStatus) && (_actionStatusPanel != _panel
                || _actionStatusMode != CurrentActionMode()
                || !ReferenceEquals(_actionStatusContext, CurrentActionContext()))) ClearActionStatus();
        }

        public bool IsOpen => _isOpen;

        private bool _pendingEverydayTurn;
        private Entity _pendingHealingSelection;
        private KeyCode _closingActivationKey = KeyCode.None;

        /// <summary>Transfers a successful everyday action's turn to the input
        /// controller exactly once. Closing the menu preserves this pending turn.</summary>
        public bool ConsumePendingEverydayTurn()
        {
            bool pending = _pendingEverydayTurn;
            _pendingEverydayTurn = false;
            return pending;
        }

        internal Entity ConsumePendingHealingSelection()
        {
            var item = _pendingHealingSelection;
            _pendingHealingSelection = null;
            return item;
        }

        private void QueueHealingTurn(Entity item, KeyCode activationKey)
        {
            _pendingEverydayTurn = true;
            _pendingHealingSelection = item;
            _closingActivationKey = activationKey;
            _itemActionPopup = null;
        }

        internal void RefreshAfterHealing(Entity item)
        {
            // The final bottled dose can add an empty flask elsewhere in the pack.
            // Keep the next previously visible row (or the preceding one at the end).
            if (TryGetSelectedStorageChild(out var row) && row.Item.Item == item
                && !row.StorageContainer.Contents.Contains(item) && _denseRows.Count > 1)
            {
                int ordinal = DenseOrdinal;
                int neighbor = ordinal + 1 < _denseRows.Count ? ordinal + 1 : ordinal - 1;
                item = _rows[_denseRows[neighbor]].Item.Item;
            }
            RebuildSelecting(item);
            Render();
        }

        /// <summary>Transfers the successful closing action's alphabetic shortcut
        /// to the world release fence. Pointer and selected-row confirmations have
        /// no letter to release. Closing preserves this receipt; opening resets it.</summary>
        public KeyCode ConsumeClosingActivationKey()
        {
            KeyCode key = _closingActivationKey;
            _closingActivationKey = KeyCode.None;
            return key;
        }

        private struct DisplayRow
        {
            public bool IsHeader;
            public string Text;
            public Color Color;
            public InventoryScreenData.ItemDisplay Item;
            public InventoryItemGroup Group;
            public Entity StorageOwner;
            public ContainerPart StorageContainer;
        }

        private struct TinkeringRecipeRow
        {
            public TinkerRecipe Recipe;
            public string Name;
            public string Cost;
            public bool HasBits;
            public bool HasIngredient;
            public bool HasTarget;
            public string TargetPreview;
            public bool Affordable;
        }

        private class EquipPopupState
        {
            public InventoryScreenData.EquipmentSlot TargetSlot;
            public List<Entity> Items;
            public int CursorIndex;
            public int ScrollOffset;
            public bool HasRemoveOption;

            public int TotalRows => (HasRemoveOption ? 1 : 0) + Items.Count;
            public bool CursorOnRemove => HasRemoveOption && CursorIndex == 0;
            public int CursorItemIndex => HasRemoveOption ? CursorIndex - 1 : CursorIndex;
        }

        private class DisplaceConfirmState
        {
            public Entity ItemToEquip;
            public BodyPart TargetPart; // null for auto-equip
            public List<InventorySystem.Displacement> Displacements;
            public bool CursorOnYes; // true = Yes selected, false = No selected
            public EquipPlan EquipmentPlacement;
            public bool PlacementChanged;
        }

        private class ItemActionPopupState
        {
            public Entity Item;
            public InventoryScreenData.ItemDisplay ItemDisplay;
            public List<ItemAction> Actions;
            public int CursorIndex;
            public EquipPlan AutomaticPlacement;
            public BodyPart PreferredPart;

            // Body part picker sub-state (for manual equip)
            public List<BodyPart> BodyParts;
            public int BodyPartCursor;
            public bool InBodyPartPicker;
        }

        public sealed class PendingThrowRequest
        {
            public Entity Item;
        }

        // Own the exact quotes displayed when the player opened this particular
        // flask, including any quantity-dependent cooling and footing warnings.
        internal sealed class PendingPourRequest
        {
            internal readonly Entity Actor, Item;
            internal readonly Zone Zone;
            internal readonly Cell Origin;
            internal readonly string Liquid;
            internal readonly int Volume;
            readonly LiquidVesselService.PourSource _contents;
            readonly int _capacity;
            readonly List<InventoryAction> _quotes = new List<InventoryAction>();

            internal PendingPourRequest(Entity actor, Entity item, Zone zone)
            {
                Actor = actor; Item = item; Zone = zone; Origin = zone.GetEntityCell(actor);
                if (!LiquidVesselService.PourSource.Read(item, out _contents)) return;
                Liquid = _contents.LiquidId;
                Volume = _contents.Volume;
                _capacity = _contents.Capacity;
            }

            internal bool Current(Entity actor, Zone zone) =>
                actor == Actor && zone == Zone && Zone.GetEntityCell(Actor) == Origin
                && _contents.StillAttached(Item) && _contents.Capacity == _capacity
                && _contents.Volume == Volume && _contents.LiquidId == Liquid
                && LiquidVesselService.CanAimPour(actor, Item, zone);

            internal void Add(InventoryAction action) => _quotes.Add(action);

            internal InventoryAction QuoteAt(int x, int y, bool all)
            {
                foreach (var action in _quotes)
                    if (action.ActsOnCell(x,y) && LiquidVesselService.IsGroundPour(action, !all))
                        return action;
                return null;
            }
        }

        internal EmergencyDousingActions.DrenchIntent ConsumePendingDrench()
        {
            var intent = _pendingDrench;
            _pendingDrench = null;
            return intent;
        }

        internal PendingPourRequest ConsumePendingPour()
        {
            var request = _pendingPour;
            _pendingPour = null;
            return request;
        }

        private class ModTargetPopupState
        {
            public TinkerRecipe Recipe;
            public List<Entity> Targets;
            public int CursorIndex;
            public int ScrollOffset;
            public string EmptyReason;

            public int TotalRows => Targets != null ? Targets.Count : 0;
        }

        private struct ItemAction
        {
            public string Label;
            public string Command;
            public ReclamationPreview Recovery;
            public Entity Container;
            public PendingPourRequest Pour;
            public EmergencyDousingActions.DrenchIntent Drench;
            public PutInContainerCommand DepositQuote;
            public ContainerPart StorageContainer;
            public Action Stow;
            // Declared by the producing row (spec S3). A struct defaults to ActionTime 0 (Free), so a separate flag says whether Time was
            // declared at all; undeclared rows keep the legacy charge chain.
            public bool TimeDeclared;
            public ActionTime Time;
            public string DisabledCode;
            public string DisabledReason;
            /// <summary>One line saying what the row does, shown on the detail line while the row is highlighted. Empty for most rows.</summary>
            public string Hint;
            public bool IsDisabled => !string.IsNullOrWhiteSpace(DisabledReason);
            public string Preview => IsDisabled ? DisabledReason : Hint;

            public static ItemAction FromInventoryAction(InventoryAction action, Entity item = null) => new ItemAction
            {
                Label = action.IsDisabled ? action.Display + " (unavailable)"
                    : GuidedLesson.Suggests(CavesOfOoo.Storylets.StoryletPart.LocalPlayer, action, item) ? action.Display + "   ·   Quest" : action.Display,
                Command = action.Command, Drench = action.Drench, TimeDeclared = action.Time != ActionTime.Unspecified,
                Time = action.Time, DisabledCode = action.DisabledCode,
                DisabledReason = action.DisabledReason, Hint = action.Hint
            };
        }

        public void Open()
        {
            _site = null;
            if (PlayerEntity == null) return;
            _pendingEverydayTurn = false;
            _pendingHealingSelection = null;
            _pendingPackRecipeTurn = false;
            ClearIngredientFocus();
            _openRecipeSections.Clear();
            _dropAmountItem = null;
            _closingActivationKey = KeyCode.None;
            _inventoryQuery = ""; _inventorySearchActive = false; _searchReturnItem = null;
            _inventoryCategory = ""; _inventorySort = "Category"; _categoryReturnItem = null;
            ClearActionStatus();
            _isOpen = true;
            _ledgerCommandsOpen = false; _ledgerDetailsRequested = false; _ledgerStatusRequested = false;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            _ledgerLastPointer = mouse != null && mouse.enabled
                ? mouse.position.ReadValue() : (Vector2)Input.mousePosition;
            SetLedgerVisible(true);
            if (Tilemap != null) { Tilemap.ClearAllTiles(); PerformanceDiagnostics.RecordTilemapClear(); }
            // One follow-up redraw binds the settled camera/layout after opening.
            _needsPostOpenRedraw = true;
            _lastPointerGrid = MouseToGrid();
            PerformanceDiagnostics.BeginInventorySession();
            _panel = PANEL_EQUIPMENT;
            _equipmentGearFocus = false;
            _equipmentFitsOnly = false;
            _equipmentGearItem = null;
            _equipmentGearOffset = _equipmentBodyOffset = 0;
            ResetTools();
            ResetLoadoutView();
            _inventoryUngrouped = false;
            _cursorIndex = 0;
            _scrollOffset = 0;
            _equipCursorIndex = 0;
            _tinkerCursorIndex = 0;
            _tinkerScrollOffset = 0;
            _abilitiesCursorSlot = 0;
            _abilitiesScrollOffset = 0;
            _equipPopup = null;
            _displaceConfirm = null;
            _itemActionPopup = null;
            _modTargetPopup = null;
            _grimoirePicker = null;
            _pendingPour = null;
            _pendingDrench = null;
            _pendingThrowRequest = null;
            _pendingPanels = null;
            _pendingHoe = null;
            _storageLabelEdit = null;
            _expandedStorage.Clear();
            Rebuild();
            Render();
        }

        public void Close()
        {
            _site = null;
            _storageLabelEdit = null;
            _expandedStorage.Clear();
            ResetLoadoutView();
            ClearActionStatus();
            _isOpen = false;
            _dropAmountItem = null;
            _ledgerCommandsOpen = false; _ledgerDetailsRequested = false; _ledgerStatusRequested = false;
            SetLedgerVisible(false);
            PerformanceDiagnostics.EndInventorySession();
            _equipPopup = null;
            _displaceConfirm = null;
            _itemActionPopup = null;
            _modTargetPopup = null;
            _grimoirePicker = null;
        }

        public PendingThrowRequest ConsumePendingThrowRequest()
        {
            var request = _pendingThrowRequest;
            _pendingThrowRequest = null;
            return request;
        }

        internal HeldFixtureActions.PanelRun ConsumePendingPanels()
        {
            var panels = _pendingPanels;
            _pendingPanels = null;
            return panels;
        }

        internal Entity ConsumePendingHoe()
        {
            var tool = _pendingHoe;
            _pendingHoe = null;
            return tool;
        }

        public bool ReopenItemActionPopupFor(Entity item)
        {
            if (!_isOpen || item == null)
                return false;

            _panel = PANEL_INVENTORY;
            Rebuild();
            RebuildInventoryRows(item, DenseOrdinal);

            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].IsHeader || _rows[i].StorageOwner != null || _rows[i].Item == null || _rows[i].Item.Item != item)
                    continue;

                _cursorIndex = i;
                if (_cursorIndex < _scrollOffset)
                    _scrollOffset = _cursorIndex;
                else if (_cursorIndex >= _scrollOffset + VISIBLE_ROWS)
                    _scrollOffset = _cursorIndex - VISIBLE_ROWS + 1;

                OpenItemActionPopup(_rows[i].Item);
                return true;
            }

            ClampCursor();
            Render();
            return false;
        }

        // ===== Input =====

        /// <summary>Set by <see cref="Open"/>, consumed on the next
        /// input tick — see the comment there.</summary>
        private bool _needsPostOpenRedraw;
        private Vector2Int _lastPointerGrid = new Vector2Int(-1, -1);

        public bool HandleInput()
        {
            if (!_isOpen) return false;
            RefreshDenseViewport();

            if (_needsPostOpenRedraw)
            {
                _needsPostOpenRedraw = false;
                Render();
            }


            if (StorageLabelEditorOpen)
            {
                if (!HandleLedgerPointer()) HandleStorageLabelInput();
                return true;
            }
            if (_loadoutNameEditing)
            {
                if (!HandleLedgerPointer()) HandleLoadoutNameInput();
                return true;
            }
            if (_inventorySearchActive) { HandleInventorySearchInput(); return true; }

            // Retained geometry exclusively owns pointer input in every mode/modal.
            if (HandleLedgerPointer()) return true;
            if (_site != null) { HandleSiteInput(); return true; }
            if (HandleLedgerCommandsInput()) return true;
            if (NativeGamepadInput.GetKeyDown(KeyCode.I) && !LedgerHasPopup)
            { OpenLedgerCommands(); return true; }

            // Popups intercept all input when active
            if (_displaceConfirm != null)
            {
                HandleDisplaceConfirmInput();
                return true;
            }
            if (_equipPopup != null)
            {
                HandleEquipPopupInput();
                return true;
            }
            if (_itemActionPopup != null)
            {
                HandleItemActionPopupInput();
                return true;
            }
            if (_modTargetPopup != null)
            {
                HandleModTargetPopupInput();
                return true;
            }
            if (_grimoirePicker != null)
            {
                HandleGrimoirePickerInput();
                return true;
            }

            if (_craftWithItem != null && InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ReturnFromCraftWith();
                return true;
            }
            if (_panel != PANEL_TOOLS && InputHelper.GetKeyDown(KeyCode.Escape) && !string.IsNullOrEmpty(_inventoryQuery)) { SetInventoryQuery(""); return true; }
            if (DensePack && InputHelper.GetKeyDown(KeyCode.Escape) && !string.IsNullOrEmpty(_inventoryCategory)) { SetInventoryCategory(""); return true; }
            if (InputHelper.GetKeyDown(KeyCode.Escape) || InputHelper.GetKeyboardKeyDown(KeyCode.I))
            {
                Close();
                return true;
            }

            if (_panel == PANEL_TOOLS)
            {
                if (InputHelper.GetKeyDown(KeyCode.Tab))
                {
                    _panel = PANEL_EQUIPMENT;
                    Render();
                }
                else HandleToolsInput();
                return true;
            }

            // Mouse click on equipment square (works from either panel)
            if (Input.GetMouseButtonDown(0))
            {
                if (_panel == PANEL_CRAFTING)
                {
                    HandleCraftingClick(MouseToGrid());
                    return true;
                }

                if (_panel == PANEL_TINKERING)
                {
                    int clickedTinkerRow = GetTinkeringRowAtMouse();
                    if (clickedTinkerRow >= 0)
                    {
                        _tinkerCursorIndex = clickedTinkerRow;
                        Render();
                    }
                    return true;
                }

                if (_panel == PANEL_ABILITIES)
                {
                    int clickedAbilitySlot = GetAbilitySlotAtMouse();
                    if (clickedAbilitySlot >= 0)
                    {
                        _abilitiesCursorSlot = clickedAbilitySlot;
                        OpenGrimoirePicker(clickedAbilitySlot);
                    }
                    return true;
                }

                int clickedSlot = GetEquipSlotAtMouse();
                if (clickedSlot >= 0)
                {
                    _panel = PANEL_EQUIPMENT;
                    _equipCursorIndex = clickedSlot;
                    OpenEquipPopup(_equipSlots[clickedSlot]);
                    return true;
                }

                // Pointer activation opens either the item menu or its contents.
                int clickedRow = GetInventoryRowAtMouse();
                if (clickedRow >= 0)
                {
                    _panel = PANEL_INVENTORY;
                    _cursorIndex = clickedRow;
                    ActivatePackRow(clickedRow, browseContents: true);
                    return true;
                }
            }

            if (_panel == PANEL_EQUIPMENT)
                HandleEquipPanelInput();
            else if (_panel == PANEL_INVENTORY)
                HandleInventoryPanelInput();
            else if (_panel == PANEL_TINKERING)
                HandleTinkeringPanelInput();
            else if (_panel == PANEL_CRAFTING)
                HandleCraftingPanelInput();
            else if (_panel == PANEL_LOADOUTS)
                HandleLoadoutsInput();
            else
                HandleAbilitiesPanelInput();

            return true;
        }

        private void UpdateMouseHover()
        {
            var grid = MouseToGrid();
            bool pointerMoved = grid != _lastPointerGrid;
            _lastPointerGrid = grid; // Include outside/popup/other-panel frames.
            // Hover follows movement; a parked pointer must not undo keyboard
            // navigation in any panel or popup. Click handlers resolve their own hit.
            if (grid.x < 0 || !pointerMoved) return;

            if (_displaceConfirm != null)
            {
                int button = GetDisplaceConfirmButtonAtMouse();
                if (button == 0 && !_displaceConfirm.CursorOnYes)
                {
                    _displaceConfirm.CursorOnYes = true;
                    Render();
                }
                else if (button == 1 && _displaceConfirm.CursorOnYes)
                {
                    _displaceConfirm.CursorOnYes = false;
                    Render();
                }
                return;
            }

            if (_equipPopup != null)
            {
                int row = GetPopupRowAtMouse();
                if (row >= 0 && row != _equipPopup.CursorIndex)
                {
                    _equipPopup.CursorIndex = row;
                    Render();
                }
                return;
            }

            if (_itemActionPopup != null)
            {
                int row = GetItemActionPopupRowAtMouse();
                if (row >= 0)
                {
                    if (_itemActionPopup.InBodyPartPicker)
                    {
                        if (row != _itemActionPopup.BodyPartCursor)
                        {
                            _itemActionPopup.BodyPartCursor = row;
                            Render();
                        }
                    }
                    else
                    {
                        if (row != _itemActionPopup.CursorIndex)
                        {
                            _itemActionPopup.CursorIndex = row;
                            Render();
                        }
                    }
                }
                return;
            }

            if (_modTargetPopup != null)
            {
                int row = GetModTargetPopupRowAtMouse();
                if (row >= 0 && row != _modTargetPopup.CursorIndex)
                {
                    _modTargetPopup.CursorIndex = row;
                    UpdateModTargetPopupScroll();
                    Render();
                }
                return;
            }

            if (_grimoirePicker != null)
            {
                int row = GetGrimoirePickerRowAtMouse();
                if (row >= 0 && row != _grimoirePicker.CursorIndex)
                {
                    _grimoirePicker.CursorIndex = row;
                    ScrollGrimoirePickerIntoView();
                    Render();
                }
                return;
            }

            if (_panel == PANEL_TINKERING)
            {
                int hoveredTinkerRow = GetTinkeringRowAtMouse();
                if (hoveredTinkerRow >= 0 && hoveredTinkerRow != _tinkerCursorIndex)
                {
                    _tinkerCursorIndex = hoveredTinkerRow;
                    Render();
                }
                return;
            }

            if (_panel == PANEL_ABILITIES)
            {
                int hoveredAbilitySlot = GetAbilitySlotAtMouse();
                if (hoveredAbilitySlot >= 0 && hoveredAbilitySlot != _abilitiesCursorSlot)
                {
                    _abilitiesCursorSlot = hoveredAbilitySlot;
                    Render();
                }
                return;
            }

            if (_panel == PANEL_CRAFTING)
            {
                // A parked pointer must not undo subsequent keyboard navigation.
                int row = GetCraftingRowAtGrid(grid);
                if (row >= 0 && row != _craftCursorIndex)
                { _craftCursorIndex = row; Render(); }
                return; // Inert crafting space also belongs to this panel.
            }

            // Main panels — equipment slots
            int hoveredSlot = GetEquipSlotAtMouse();
            if (hoveredSlot >= 0)
            {
                if (_panel != PANEL_EQUIPMENT || _equipCursorIndex != hoveredSlot)
                {
                    _panel = PANEL_EQUIPMENT;
                    _equipCursorIndex = hoveredSlot;
                    Render();
                }
                return;
            }

            // Main panels — inventory rows
            int hoveredRow = GetInventoryRowAtMouse();
            if (hoveredRow >= 0)
            {
                if (_panel != PANEL_INVENTORY || _cursorIndex != hoveredRow)
                {
                    _panel = PANEL_INVENTORY;
                    _cursorIndex = hoveredRow;
                    Render();
                }
                return;
            }
        }

        private void HandleEquipPanelInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.T))
            {
                _panel = PANEL_TINKERING;
                Render();
                return;
            }


            if (InputHelper.GetKeyboardKeyDown(KeyCode.F)) { ToggleEquipmentGearFilter(); return; }
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Space))
            {
                _equipmentGearFocus = !_equipmentGearFocus;
                Render();
                return;
            }
            if (_equipmentGearFocus && HandleEquipmentGearInput()) return;
            if (InputHelper.GetKeyDown(KeyCode.PageUp) || InputHelper.GetKeyDown(KeyCode.PageDown))
            {
                int direction = InputHelper.GetKeyDown(KeyCode.PageUp) ? -1 : 1;
                for (int row = 0; row < VisibleBodyRows; row++) MoveEquipCursor(0, direction);
                Render();
                return;
            }

            // Up/Down: spatial navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                MoveEquipCursor(0, -1);
                Render();
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                MoveEquipCursor(0, 1);
                Render();
                return;
            }

            // Left: spatial navigation within paperdoll
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H))
            {
                MoveEquipCursor(-1, 0);
                Render();
                return;
            }

            // Right: spatial navigation, or switch to inventory panel if no slot to the right
            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.L))
            {
                int prev = _equipCursorIndex;
                MoveEquipCursor(1, 0);
                if (_equipCursorIndex == prev) _equipmentGearFocus = true;
                Render();
                return;
            }

            // Tab: switch to inventory panel
            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _panel = PANEL_INVENTORY;
                Render();
                return;
            }

            if (_equipSlots != null && _equipSlots.Count > 0
                && _equipCursorIndex < _equipSlots.Count)
            {
                var slot = _equipSlots[_equipCursorIndex];

                // Unequip
                if (slot.EquippedItem != null && InputHelper.GetKeyDown(KeyCode.E))
                {
                    UnequipEquipmentSlot(slot);
                    Rebuild();
                    if (_equipSlots != null && _equipCursorIndex >= _equipSlots.Count)
                        _equipCursorIndex = _equipSlots.Count > 0 ? _equipSlots.Count - 1 : 0;
                    Render();
                    return;
                }

                // Open equip popup
                if (InputHelper.GetKeyDown(KeyCode.Return))
                {
                    OpenEquipPopup(slot);
                    return;
                }
            }
        }

        private void HandleInventoryPanelInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Slash)) { BeginInventorySearch(); return; }
            if (InputHelper.GetKeyDown(KeyCode.Escape) && !string.IsNullOrEmpty(_inventoryQuery)) { SetInventoryQuery(""); return; }
            if (InputHelper.GetKeyboardKeyDown(KeyCode.U)) { SwitchToTools(); return; }
            if (InputHelper.GetKeyDown(KeyCode.T))
            {
                _panel = PANEL_TINKERING;
                Render();
                return;
            }

            if (HandleDensePackKeys()) return;

            // Up/Down: list navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                MoveCursor(-1);
                Render();
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                MoveCursor(1);
                Render();
                return;
            }

            // Left: switch to equipment panel
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H))
            {
                _panel = PANEL_EQUIPMENT;
                Render();
                return;
            }

            // Right: switch to tinkering tab
            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.L))
            {
                _panel = PANEL_TINKERING;
                Render();
                return;
            }

            // Tab: switch to tinkering tab
            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _panel = PANEL_TINKERING;
                Render();
                return;
            }

            if (_rows.Count > 0 && _cursorIndex < _rows.Count)
            {
                var row = _rows[_cursorIndex];
                if (row.Item != null)
                {
                    // Drop (quick shortcut)
                    if (row.StorageOwner == null && InputHelper.GetKeyDown(KeyCode.D))
                    {
                        if (OpenDropAmount(row.Item.Item)) return;
                        TryDropViaCommand(row.Item.Item);
                        Rebuild();
                        ClampCursor();
                        Render();
                        return;
                    }

                    // Open item action popup (equip/unequip/use/etc.)
                    if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.E))
                    {
                        ActivatePackRow(_cursorIndex, browseContents: false);
                        return;
                    }
                }
            }
        }

        private void SwitchToTools()
        {
            _panel = PANEL_TOOLS;
            ClearActionStatus();
            Render();
        }

        private void HandleTinkeringPanelInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H))
            {
                _panel = PANEL_INVENTORY;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.L))
            {
                _panel = PANEL_ABILITIES;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _panel = PANEL_ABILITIES;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.B))
            {
                _tinkeringMode = TinkeringMode.Build;
                _tinkerCursorIndex = 0;
                _tinkerScrollOffset = 0;
                Rebuild();
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.M))
            {
                _tinkeringMode = TinkeringMode.Mod;
                _tinkerCursorIndex = 0;
                _tinkerScrollOffset = 0;
                Rebuild();
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                MoveTinkeringCursor(-1);
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                MoveTinkeringCursor(1);
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                if (_tinkeringMode == TinkeringMode.Mod)
                {
                    OpenModTargetPopupForSelectedRecipe();
                }
                else
                {
                    TryCraftSelectedRecipeViaCommand();
                    Rebuild();
                    Render();
                }
                return;
            }
        }

        // ===== Equip Popup =====

        private void OpenEquipPopup(InventoryScreenData.EquipmentSlot slot)
        {
            var compatible = BuildCompatibleItems(slot);
            _equipPopup = new EquipPopupState
            {
                TargetSlot = slot,
                Items = compatible,
                CursorIndex = 0,
                ScrollOffset = 0,
                HasRemoveOption = slot.EquippedItem != null
            };
            Render();
        }

        private List<Entity> BuildCompatibleItems(InventoryScreenData.EquipmentSlot slot)
        {
            var inventory = PlayerEntity.GetPart<InventoryPart>();
            if (inventory == null) return new List<Entity>();

            string slotType = slot.SlotName;
            var compatible = new List<Entity>();

            for (int i = 0; i < inventory.Objects.Count; i++)
            {
                var item = inventory.Objects[i];
                if (!InventorySystem.IsEquipped(PlayerEntity, item) && GearFits(item, slot)) compatible.Add(item);
            }

            compatible.Sort((a, b) =>
            {
                string catA = ItemCategory.GetCategory(a);
                string catB = ItemCategory.GetCategory(b);
                int catOrdA = ItemCategory.GetSortOrder(catA);
                int catOrdB = ItemCategory.GetSortOrder(catB);
                int cmp = catOrdA.CompareTo(catOrdB);
                if (cmp != 0) return cmp;
                return string.Compare(a.GetDisplayName(), b.GetDisplayName(), StringComparison.Ordinal);
            });

            return compatible;
        }

        private static int ReadPopupShortcut(int count, out KeyCode pressed, bool grimoire = false)
        {
            for (int i = 0; i < count; i++)
            {
                var key = MenuShortcutMap.Key(MenuShortcutMap.InventoryPopup(i, grimoire));
                if (key == KeyCode.None) break;
                if (!InputHelper.GetKeyboardKeyDown(key)) continue;
                pressed = key;
                return i;
            }
            pressed = KeyCode.None;
            return -1;
        }

        private void HandleEquipPopupInput()
        {
            int totalRows = _equipPopup.TotalRows;

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _equipPopup = null;
                Render();
                return;
            }

            // Mouse click: act on popup row or close if outside
            if (Input.GetMouseButtonDown(0))
            {
                int clickedRow = GetPopupRowAtMouse();
                if (clickedRow >= 0 && totalRows > 0)
                {
                    if (_equipPopup.HasRemoveOption && clickedRow == 0)
                    {
                        UnequipFromPopup();
                        return;
                    }
                    int itemIdx = clickedRow - (_equipPopup.HasRemoveOption ? 1 : 0);
                    if (itemIdx >= 0 && itemIdx < _equipPopup.Items.Count)
                    {
                        EquipFromPopup(itemIdx);
                        return;
                    }
                }
                else if (clickedRow < 0)
                {
                    _equipPopup = null;
                    Render();
                    return;
                }
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (totalRows > 0 && _equipPopup.CursorIndex > 0)
                {
                    _equipPopup.CursorIndex--;
                    ScrollPopupIntoView();
                }
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (totalRows > 0 && _equipPopup.CursorIndex < totalRows - 1)
                {
                    _equipPopup.CursorIndex++;
                    ScrollPopupIntoView();
                }
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) && totalRows > 0)
            {
                if (_equipPopup.CursorOnRemove)
                {
                    UnequipFromPopup();
                    return;
                }
                EquipFromPopup(_equipPopup.CursorItemIndex);
                return;
            }

            int shortcut = ReadPopupShortcut(_equipPopup.Items.Count, out _);
            if (shortcut >= 0) EquipFromPopup(shortcut);
        }

        private void ScrollPopupIntoView()
        {
            int visible = Mathf.Min(_equipPopup.TotalRows, POPUP_MAX_VISIBLE);
            if (visible <= 0) return;
            if (_equipPopup.CursorIndex < _equipPopup.ScrollOffset)
                _equipPopup.ScrollOffset = _equipPopup.CursorIndex;
            else if (_equipPopup.CursorIndex >= _equipPopup.ScrollOffset + visible)
                _equipPopup.ScrollOffset = _equipPopup.CursorIndex - visible + 1;
        }

        private void EquipFromPopup(int index)
        {
            if (index < 0 || index >= _equipPopup.Items.Count) return;

            var item = _equipPopup.Items[index];
            var slot = _equipPopup.TargetSlot;

            var targetBodyPart = RealEquipmentPart(slot);
            if (slot.BodyPartID > 0 && targetBodyPart == null)
            {
                _equipPopup = null;
                _actionStatus = "That body slot is no longer available.";
                _actionStatusSuccess = false;
                Rebuild();
                Render();
                return;
            }

            if (TryEquipViaCommand(item, targetBodyPart)) _equipPopup = null;
            Rebuild();
            Render();
        }

        private void UnequipFromPopup()
        {
            var slot = _equipPopup.TargetSlot;
            if (UnequipEquipmentSlot(slot)) _equipPopup = null;
            Rebuild();
            Render();
        }

        // ===== Displacement Confirm Popup =====

        private void HandleDisplaceConfirmInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape) || InputHelper.GetKeyDown(KeyCode.N))
            {
                _displaceConfirm = null;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.RightArrow)
                || InputHelper.GetKeyDown(KeyCode.H) || InputHelper.GetKeyDown(KeyCode.L)
                || InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _displaceConfirm.CursorOnYes = !_displaceConfirm.CursorOnYes;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Y))
            {
                ConfirmDisplacement();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                if (_displaceConfirm.CursorOnYes)
                    ConfirmDisplacement();
                else
                {
                    _displaceConfirm = null;
                    Render();
                }
                return;
            }

            // Mouse click
            if (Input.GetMouseButtonDown(0))
            {
                int button = GetDisplaceConfirmButtonAtMouse();
                if (button == 0) // Yes
                {
                    ConfirmDisplacement();
                    return;
                }
                else if (button == 1) // No
                {
                    _displaceConfirm = null;
                    Render();
                    return;
                }
            }
        }

        private int GetDisplaceConfirmButtonAtMouse()
        {
            var grid = MouseToGrid();
            if (grid.x < 0) return -1;

            var dc = _displaceConfirm;
            int contentRows = dc.Displacements.Count + 1; // +1 for "Will unequip:" header
            int totalRows = contentRows + 2; // +1 blank line, +1 button row
            int popupH = totalRows + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;
            int buttonY = popupY + 3 + contentRows + 1;

            if (grid.y != buttonY) return -1;

            // Yes button area
            int yesX = popupX + 4;
            if (grid.x >= yesX && grid.x < yesX + 5) return 0;

            // No button area
            int noX = popupX + 12;
            if (grid.x >= noX && grid.x < noX + 4) return 1;

            return -1;
        }

        // ===== Item Action Popup =====

        private void OpenItemActionPopup(InventoryScreenData.ItemDisplay itemDisplay)
        {
            if (DensePack && ReferenceEquals(BrowseSelected, itemDisplay.Item)) RememberBrowseSelection();
            var item = itemDisplay.Item;
            var actions = new List<ItemAction>();
            bool storageView = CarriedStorage.TryBrowse(PlayerEntity, item, out var storage);

            var equippable = item.GetPart<EquippablePart>();

            bool materialGuidance = MaterialUseDescription.TryDescribe(PlayerEntity, item, EntityFactory, out _);
            if (materialGuidance)
                actions.Add(new ItemAction { Label = "Examine", Command = "examine_material" });

            // One visible description route. Material guidance retains its
            // contextual priority; ordinary item details reuse world Examine.
            bool tonicGuidance = !materialGuidance && TonicExamineService.TryDescribe(item, out _);
            bool equipmentGuidance = !materialGuidance && !tonicGuidance
                && ItemExamineService.TryDescribeDetails(item, out _);
            if (tonicGuidance)
                actions.Add(new ItemAction { Label = "Examine", Command = "examine_tonic" });
            else if (equipmentGuidance)
                actions.Add(new ItemAction { Label = "Examine", Command = "examine_item" });

            if (item.GetPart<EquippablePart>() != null)
                actions.Add(new ItemAction { Label = "Compare equipment", Command = "compare_equipment" });

            if (itemDisplay.IsEquipped)
            {
                actions.Add(new ItemAction { Label = "Unequip - " + GearTime, Command = "unequip" });
            }
            else if (equippable != null)
            {
                actions.Add(new ItemAction { Label = "Equip (auto) - " + GearTime, Command = "equip_auto" });
                actions.Add(new ItemAction { Label = "Equip (manual) - " + GearTime, Command = "equip_manual" });
            }

            // Lead with discovery on raw inputs. Preserve the order of a
            // receiver's existing actions (e.g. garments that can be coated).
            bool directRecipe = itemDisplay.Actions?.Any(a => a.RecipeCategory != PackRecipeCategory.None) == true;
            int firstUse = actions.Count;

            // Add item-specific actions from the event system.
            // NOTE: HandlingPart's GetInventoryActions declares a "Throw" command
            // (capital T) for the WorldActionMenu flow (InputHandler special-
            // cases Command=="Throw" to open the throw aim popup). The inventory
            // UI's switch in ExecuteItemAction uses the lowercase "throw" case
            // declared below (with a stricter HandlingService.CanThrow gate).
            // Skip HandlingPart's capital-T "Throw" here so it doesn't appear
            // as a duplicate menu entry whose failure mode is falling through
            // to PerformInventoryActionCommand — which lands on an unhandled
            // InventoryAction event and bubbles up as a user-visible warning.
            if (itemDisplay.Actions != null)
            {
                PendingPourRequest pour = null;
                for (int i = 0; i < itemDisplay.Actions.Count; i++)
                {
                    var a = itemDisplay.Actions[i];
                    if (a.Command == "Throw") continue; // handled below via lowercase "throw"
                    if (a.RecipeListOnly) continue; // "Craft with" lists these
                    if (a.Command == "OpenContainer" && storageView) continue;
                    if ((materialGuidance || tonicGuidance || equipmentGuidance)
                        && a.Command == "Examine") continue;
                    if ((LiquidVesselService.IsGroundPour(a, true) || LiquidVesselService.IsGroundPour(a, false))
                        && (pour != null || LiquidVesselService.CanAimPour(PlayerEntity, item, CurrentZone)))
                    {
                        if (pour == null)
                        {
                            pour = new PendingPourRequest(PlayerEntity, item, CurrentZone);
                            actions.Add(new ItemAction { Label = "Pour >>", Command = "pour_target", Pour = pour,
                                Hint = "Choose the ground under you or one tile away. Starts with one unit." });
                        }
                        pour.Add(a);
                        continue;
                    }
                    var choice = ItemAction.FromInventoryAction(a, item);
                    if (a.RecipeCategory == PackRecipeCategory.Reclamation)
                    {
                        choice.Recovery = new ReclamationPreview(this, item, a);
                        choice.Hint = choice.Recovery.Details;
                    }
                    actions.Add(choice);
                }
            }
            if (CanCraftWith(item) && (directRecipe || IngredientRecipes(item).Any()))
                actions.Insert(directRecipe ? firstUse : actions.Count, new ItemAction
                {
                    Label = "Craft with", Command = "craft_with",
                    Hint = "See what this can make, including work that needs a station."
                });
            if (storageView)
            {
                actions.Add(new ItemAction
                {
                    Label = IsStorageExpanded(item, storage) ? "Collapse contents" : "Expand contents",
                    Command = "open_carried_storage",
                    StorageContainer = storage
                });
                if (CarriedStorage.IsCarried(PlayerEntity, item))
                    actions.Add(new ItemAction { Label = "Stow from pack", Command = "stow_in_carried_storage", StorageContainer = storage });
            }

            if (!itemDisplay.IsEquipped &&
                new DisassembleCommand(item).Validate(new InventoryContext(PlayerEntity, CurrentZone)).IsValid)
            {
                actions.Add(new ItemAction { Label = "Disassemble", Command = "disassemble" });
            }

            if (HandlingService.CanThrow(PlayerEntity, item, out _))
                actions.Add(new ItemAction { Label = "Throw", Command = "throw" });

            if (ShelterSite.CanTry(PlayerEntity, CurrentZone, item))
                actions.Add(new ItemAction { Label = "Try plan here", Command = "try_plan" });

            // Crafting seam (M3-L3): toggle the set-aside-for-crafting mark
            // the stations read via CraftingMarkPart.CollectMarked.
            if (new ToggleCraftMarkCommand(item).Validate(new InventoryContext(PlayerEntity, CurrentZone)).IsValid)
            {
                actions.Add(new ItemAction
                {
                    Label = CraftingMarkPart.IsMarked(item)
                        ? "Take back (crafting)"
                        : "Set aside for crafting",
                    Command = "toggle_craftmark"
                });
            }

            AddItemStowAction(item, actions);

            // Container interaction seam: put selected item in a specific nearby container.
            if (CurrentZone != null)
            {
                void AddDeposit(Entity container, string direction, PutInContainerCommand deposit)
                {
                    var quote = deposit?.Validate(new InventoryContext(PlayerEntity, CurrentZone));
                    actions.Add(new ItemAction
                    {
                        Label = $"Put in {container.GetDisplayName()}" + direction,
                        Command = "put_container",
                        Container = container,
                        DepositQuote = deposit,
                        DisabledReason = quote?.ErrorMessage
                    });
                }

                foreach (var container in InventorySystem.GetDepositContainers(PlayerEntity, CurrentZone))
                    AddDeposit(container, "", container.HasPart<PublicCargoStoragePart>() ? new PutInContainerCommand(container, item) : null);
                var at = CurrentZone.GetEntityCell(PlayerEntity);
                foreach (var container in InventorySystem.AdjacentPackStorage(PlayerEntity, CurrentZone))
                {
                    var cell = CurrentZone.GetEntityCell(container);
                    AddDeposit(container, " " + SoundingRodPart.Bearing(cell.X - at.X, cell.Y - at.Y),
                        new PutInContainerCommand(container, item, PlayerEntity, CurrentZone));
                }
            }

            if (StorageLabels.CanEdit(PlayerEntity, item))
                actions.Add(new ItemAction { Label = "Label item", Command = "edit_storage_label" });

            if (new SeparateOneCommand(item).Validate(new InventoryContext(PlayerEntity, CurrentZone)).IsValid)
                actions.Add(new ItemAction { Label = "Separate one", Command = "separate_one" });

            actions.Add(new ItemAction { Label = "Drop", Command = "drop" });

            _itemActionPopup = new ItemActionPopupState
            {
                Item = item,
                ItemDisplay = itemDisplay,
                Actions = actions,
                CursorIndex = 0,
                InBodyPartPicker = false
            };

            Render();
        }

        private void HandleItemActionPopupInput()
        {
            if (_itemActionPopup.InBodyPartPicker)
            {
                HandleBodyPartPickerInput();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _itemActionPopup = null;
                Render();
                return;
            }

            // Mouse click
            if (Input.GetMouseButtonDown(0))
            {
                int clickedRow = GetItemActionPopupRowAtMouse();
                if (clickedRow >= 0 && clickedRow < _itemActionPopup.Actions.Count)
                {
                    ExecuteItemAction(clickedRow);
                    return;
                }
                else if (clickedRow < 0)
                {
                    _itemActionPopup = null;
                    Render();
                    return;
                }
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_itemActionPopup.CursorIndex > 0)
                    _itemActionPopup.CursorIndex--;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_itemActionPopup.CursorIndex < _itemActionPopup.Actions.Count - 1)
                    _itemActionPopup.CursorIndex++;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                ExecuteItemAction(_itemActionPopup.CursorIndex);
                return;
            }

            int shortcut = ReadPopupShortcut(_itemActionPopup.Actions.Count, out var key);
            if (shortcut >= 0) ExecuteItemActionWithActivationKey(shortcut, key);
        }

        private static string BuildItemExaminePopupText(Entity item)
        {
            if (ItemExamineService.TryDescribeDetails(item, out string details))
            {
                var examinable = item.GetPart<ExaminablePart>();
                return examinable != null ? examinable.BuildExamineLine()
                    : item.GetDisplayName() + "\n\n" + details;
            }
            // Preserve the pre-existing tonic route for supported runtime
            // consumables that do not carry the ordinary Item blueprint tag.
            return TonicExamineService.TryDescribe(item, out string tonicText) ? tonicText : null;
        }

        private void RejectItemExamine(Entity item, string reason, string message)
        {
            SetActionFailure(message);
            Diag.Record("event", "ItemExamineRejected", actor: PlayerEntity, target: item,
                payload: new { reason });
            Render();
        }

        private void ExecuteItemAction(int index)
            => ExecuteItemActionWithActivationKey(index, KeyCode.None);

        private void ExecuteItemActionWithActivationKey(int index, KeyCode activationKey)
        {
            if (_itemActionPopup == null || index < 0 || index >= _itemActionPopup.Actions.Count) return;
            ClearActionStatus();
            var action = _itemActionPopup.Actions[index];
            var item = _itemActionPopup.Item;
            if (ShowDisabledItemAction(action, item, index)) return;
            if (action.Recovery != null)
            {
                var popup = _itemActionPopup;
                ReviewReclamation(action.Recovery, () => _itemActionPopup == popup && popup.Item == item
                    && index < popup.Actions.Count && popup.Actions[index].Recovery == action.Recovery, () =>
                {
                    var proof = SelfConsumptionTurnProof.Capture(PlayerEntity, item, action.Command);
                    FinishItemAction(action, item, proof, TryPerformActionViaCommand(item, action.Command), activationKey);
                });
                return;
            }
            if (action.Drench is { } soak && (soak.Item != item || soak.Command != action.Command
                || !soak.IsCurrent(PlayerEntity, CurrentZone)))
            {
                ShowActionFailure("The situation changed. Choose your target again.");
                Rebuild();
                Render();
                return;
            }
            if (action.Drench is { NeedsConfirmation: true } drench)
            {
                _pendingDrench = drench;
                Close();
                return;
            }
            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, item, action.Command);
            bool completed;
            switch (action.Command)
            {
                case "try_plan":
                    if (!ShelterSite.CanTry(PlayerEntity, CurrentZone, item)) { CloseStaleSite(); return; }
                    _itemActionPopup.CursorIndex = index;
                    _site = new ShelterSite(PlayerEntity, CurrentZone, item);
                    Render();
                    return;
                case "craft_with":
                    BeginCraftWith(item);
                    return;
                case "equip_auto":
                    if (_itemActionPopup.AutomaticPlacement != null)
                    {
                        ConfirmAutomaticEquipmentPlacement();
                        return;
                    }
                    completed = TryEquipViaCommand(item);
                    break;
                case "equip_manual":
                    OpenBodyPartPicker();
                    return;
                case "separate_one":
                    var separation = new SeparateOneCommand(item);
                    var splitResult = InventorySystem.ExecuteCommand(separation, PlayerEntity, CurrentZone);
                    completed = splitResult.Success;
                    if (completed && ReopenItemActionPopupFor(separation.SeparatedItem)) return;
                    if (!completed) LogCommandFailure("Separate one", splitResult);
                    break;
                case "unequip": completed = TryUnequipViaCommand(item); break;
                case "drop":
                    if (OpenDropAmount(item)) return;
                    completed = TryDropViaCommand(item);
                    break;
                case "disassemble": completed = TryDisassembleViaCommand(item); break;
                case "toggle_craftmark": completed = TryToggleCraftMarkViaCommand(item); break;
                case "put_container": completed = TryPutInContainerViaCommand(item, action.Container, action.DepositQuote); break;
                case "open_carried_storage":
                    SetStorageExpanded(item, action.StorageContainer, !IsStorageExpanded(item, action.StorageContainer));
                    return;
                case "stow_in_carried_storage":
                    OpenCarriedStorageStow(item, action.StorageContainer);
                    return;
                case "stow_selected_carried_item":
                    _itemActionPopup.CursorIndex = index;
                    action.Stow();
                    return;
                case "edit_storage_label":
                    OpenStorageLabelEditor(item);
                    return;
                case "compare_equipment":
                    if (!EquipmentComparisonService.TryDescribe(PlayerEntity, item,
                        out string comparisonText, out string comparisonReason))
                    {
                        SetActionFailure(comparisonReason);
                        Diag.Record("event", "EquipmentComparisonRejected", actor: PlayerEntity, target: item,
                            payload: new { reason = comparisonReason });
                        Render();
                        return;
                    }
                    MessageLog.AddAnnouncement(comparisonText);
                    Diag.Record("event", "EquipmentCompared", actor: PlayerEntity, target: item,
                        payload: new { blueprint = item.BlueprintName });
                    _itemActionPopup = null;
                    Render();
                    return;
                case "examine_material":
                    // Recheck real carriage after the menu was opened. Inspecting
                    // a description must not operate on a stale ground item.
                    if (!MaterialUseDescription.TryDescribe(PlayerEntity, item, EntityFactory, out string materialText))
                    {
                        SetActionFailure("That material is no longer available in your carried inventory.");
                        Diag.Record("event", "MaterialExamineRejected", actor: PlayerEntity, target: item,
                            payload: new { reason = "unavailable-carried-material" });
                        Render();
                        return;
                    }
                    // A rejected snapshot is not permission to publish stale legacy prose.
                    // Description callbacks can invalidate ownership after the first check;
                    // see ExamineLedgerInventoryTests.
                    var materialDocument = ExamineDocumentBuilder.BuildInventory(item, PlayerEntity);
                    if (materialDocument == null)
                    {
                        SetActionFailure("That material's details are no longer available.");
                        Diag.Record("event", "MaterialExamineRejected", actor: PlayerEntity, target: item,
                            payload: new { reason = "invalid-examine-snapshot" });
                        Render();
                        return;
                    }
                    MessageLog.AddPresentedAnnouncement(materialText, materialDocument);
                    Diag.Record("event", "MaterialExamined", actor: PlayerEntity, target: item,
                        payload: new { blueprint = item.BlueprintName });
                    _itemActionPopup = null;
                    Render();
                    return;
                case "Examine":
                case "examine_tonic":
                case "examine_item":
                    // AnnouncementUI owns the description over the open inventory.
                    // Revalidate the captured item after the menu was opened.
                    // Contains includes both carried and actually equipped items.
                    var examineInventory = PlayerEntity?.GetPart<InventoryPart>();
                    if (item == null || examineInventory == null || !examineInventory.Contains(item))
                    {
                        RejectItemExamine(item, "unavailable-inventory-item",
                            "That item is no longer in your inventory.");
                        return;
                    }
                    // The ordinary Examinable action also opens the shared reader,
                    // even when this item has no specialized mechanics formatter.
                    // Build that snapshot once: its plain text is the accessible
                    // fallback, without invoking description callbacks a second time.
                    bool ordinaryExamine = action.Command == "Examine";
                    var ordinaryDescription = ordinaryExamine ? item.GetPart<ExaminablePart>() : null;
                    if (ordinaryExamine && (ordinaryDescription == null || ordinaryDescription.ParentEntity != item))
                    {
                        RejectItemExamine(item, "invalid-examine-snapshot",
                            "That item's details are no longer available.");
                        return;
                    }
                    string itemText = ordinaryExamine ? null : BuildItemExaminePopupText(item);
                    if (!ordinaryExamine && string.IsNullOrEmpty(itemText))
                    {
                        RejectItemExamine(item, "no-supported-details",
                            "That item's details are no longer available.");
                        return;
                    }
                    var itemDocument = ExamineDocumentBuilder.BuildInventory(item, PlayerEntity);
                    if (itemDocument == null || (ordinaryExamine
                        && (!ReferenceEquals(ordinaryDescription, item.GetPart<ExaminablePart>())
                            || ordinaryDescription.ParentEntity != item)))
                    {
                        RejectItemExamine(item, "invalid-examine-snapshot",
                            "That item's details are no longer available.");
                        return;
                    }
                    if (ordinaryExamine) itemText = itemDocument.ToPlainText();
                    MessageLog.AddPresentedAnnouncement(itemText, itemDocument);
                    Diag.Record("event", "ItemExamined", actor: PlayerEntity, target: item,
                        payload: new { blueprint = item.BlueprintName });
                    _itemActionPopup = null;
                    Render();
                    return;
                case "pour_target":
                    _pendingPour = action.Pour;
                    Close();
                    return;
                case HeldFixtureActions.AimPanels:
                    _pendingPanels = new HeldFixtureActions.PanelRun(PlayerEntity, item);
                    Close();
                    return;
                case HoePart.AimCommand:
                    _pendingHoe = item;
                    Close();
                    return;
                case "throw":
                case "Throw":
                    _pendingThrowRequest = new PendingThrowRequest { Item = item };
                    Close();
                    return;
                default: completed = TryPerformActionViaCommand(item, action.Command); break;
            }
            FinishItemAction(action, item, consumption, completed, activationKey);
        }

        private bool ShowDisabledItemAction(ItemAction action, Entity item, int popupIndex = -1)
        {
            if (!action.IsDisabled) return false;
            // Keep the same reason visible on the chosen row, including letter shortcuts.
            // Recipes and automatic equipment placement keep their own separate footer.
            if (popupIndex >= 0 && _itemActionPopup is { AutomaticPlacement: null })
                _itemActionPopup.CursorIndex = popupIndex;
            else SetActionFailure(action.DisabledReason);
            MessageLog.Add(action.DisabledReason);
            Diag.Record("event", "ActionDisabled", actor: PlayerEntity, target: item,
                payload: new { code = action.DisabledCode, command = action.Command, name = action.Label });
            Render();
            return true;
        }

        private void FinishItemAction(ItemAction action, Entity item, SelfConsumptionTurnProof consumption,
            bool completed, KeyCode activationKey)
        {
            // Declared time (spec S3): the row's own word replaces the legacy chain below, which stays for undeclared rows.
            // The chain is evaluated only for a committed command, exactly as before.
            if (completed && PackActionSpendsTurn(action, item, consumption))
            {
                if (IsSelfHealing(action.Command, item))
                {
                    QueueHealingTurn(item, activationKey);
                    return;
                }
                _pendingEverydayTurn = true;
                _closingActivationKey = activationKey;
                Close();
                return;
            }
            // A refused command retains its exact menu, cursor and item for retry.
            if (completed) _itemActionPopup = null;
            Rebuild();
            ClampCursor();
            Render();
        }

        private static bool PackActionSpendsTurn(ItemAction action, Entity item, SelfConsumptionTurnProof consumption)
            => action.TimeDeclared ? action.Time == ActionTime.OneAction : LegacyPackActionSpendsTurn(action, item, consumption, true);

        private static bool IsSelfHealing(string command, Entity item)
            => command == TonicPart.ApplyCommand && item.GetPart<TonicPart>() is { } tonic
                && (!string.IsNullOrWhiteSpace(tonic.Healing) || item.HasPart<CureTonicPart>())
                || command == SoddenDressingPart.ApplyCommand && item.HasPart<SoddenDressingPart>()
                || command == "Eat" && (item.HasPart<FieldMealPart>()
                    || !string.IsNullOrWhiteSpace(item.GetPart<FoodPart>()?.Healing));

        /// <summary>The pre-S3 pack-menu charge decision, unchanged: the commands that spend one turn when they commit.</summary>
        private static bool LegacyPackActionSpendsTurn(ItemAction action, Entity item, SelfConsumptionTurnProof consumption, bool completed)
        {
            return (action.Command == "FillWaterskin"
                || action.Command == "DrinkWaterskin" || action.Command == "Cook"
                || action.Command == "LightTorch" || action.Command == "ExtinguishTorch"
                || action.Command == "Harvest"
                || consumption.ShouldSpendTurn(completed)
                || (action.Command == SoddenDressingPart.ApplyCommand && item.HasPart<SoddenDressingPart>())
                || action.Command == GrimoireChargePart.ReinkCommand
                || action.Command == BotanicalProcessingPart.Command
                || LiquidVesselService.IsLiquidCommand(action.Command)
                || WorldResourceActions.IsCommand(action.Command)
                || CombatUtilityActions.IsCommand(action.Command)
                || PreparationActions.IsCommand(action.Command)
                || SecondExplorationActions.IsCommand(action.Command));
        }

        /// <summary>
        /// Command-first drop seam.
        /// </summary>
        private bool TryDropViaCommand(Entity item)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            var result = InventorySystem.ExecuteCommand(
                new DropCommand(item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("Drop", result);
            return false;
        }

        /// <summary>
        /// Command-first equip seam.
        /// </summary>
        private bool TryEquipViaCommand(Entity item, BodyPart targetBodyPart = null)
        {
            // Legacy inventories use named slots and have no anatomical plan.
            if (PlayerEntity?.GetPart<Body>() == null)
                return TryEquipWithPlacement(item, targetBodyPart, null);
            var plan = EquipmentPlanner.Build(PlayerEntity, item, targetBodyPart);
            if (!plan.IsValid || plan.Displacements.Count == 0) return TryCommitEquipmentPlacement(plan);
            ShowReplacement(plan);
            return false;
        }

        private bool TryEquipWithPlacement(Entity item, BodyPart targetBodyPart, Func<Entity, bool> validatePreparedChoice)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            var result = InventorySystem.ExecuteCommand(
                new EquipCommand(item, targetBodyPart, validatePreparedChoice),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("Equip", result);
            return false;
        }

        /// <summary>
        /// Command-first unequip seam.
        /// </summary>
        private bool TryUnequipViaCommand(Entity item)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            var result = InventorySystem.ExecuteCommand(
                new UnequipCommand(item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("Unequip", result);
            return false;
        }

        /// <summary>
        /// Command-first item action seam.
        /// </summary>
        private bool TryPerformActionViaCommand(Entity item, string actionCommand)
        {
            ClearActionStatus();
            if (item == null || string.IsNullOrEmpty(actionCommand))
            { SetActionFailure("That item action is no longer available."); return false; }

            // A carried-item popup cannot silently become a world harvest
            // after the owner was dropped or transferred while the menu was open.
            if (actionCommand == "Harvest"
                && (PlayerEntity?.GetPart<InventoryPart>()?.Objects.Contains(item) != true
                    || item.GetPart<PhysicsPart>()?.InInventory != PlayerEntity))
            {
                if (Diag.IsChannelEnabled("loot"))
                    Diag.Record("loot", "HarvestRejected", PlayerEntity, item, new { reason = "not-carried" });
                SetActionFailure("You are no longer carrying that item.");
                return false;
            }

            var result = InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(item, actionCommand)
                {
                    SelectedGearIngredient = GearMaking.IsCommand(actionCommand) && _craftWithItem != item
                        ? _craftWithItem : null
                },
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure($"PerformAction[{actionCommand}]", result);
            return false;
        }

        /// <summary>
        /// Crafting seam (M3-L3): toggle the set-aside-for-crafting mark
        /// through command execution.
        /// </summary>
        private bool TryToggleCraftMarkViaCommand(Entity item)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            var result = InventorySystem.ExecuteCommand(
                new ToggleCraftMarkCommand(item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("ToggleCraftMark", result);
            return false;
        }

        /// <summary>
        /// Tinkering seam: disassemble selected item through command execution.
        /// </summary>
        private bool TryDisassembleViaCommand(Entity item)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            var result = InventorySystem.ExecuteCommand(
                new DisassembleCommand(item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("Disassemble", result);
            return false;
        }

        private bool TryCraftSelectedRecipeViaCommand()
        {
            ClearActionStatus();
            if (_tinkerRows.Count == 0 || _tinkerCursorIndex < 0 || _tinkerCursorIndex >= _tinkerRows.Count)
            { SetActionFailure("Select a recipe to craft."); return false; }

            var selected = _tinkerRows[_tinkerCursorIndex];
            if (selected.Recipe == null || string.IsNullOrWhiteSpace(selected.Recipe.ID))
            { SetActionFailure("Select a recipe to craft."); return false; }

            if (EntityFactory == null)
            {
                ShowActionFailure("Crafting is unavailable.");
                return false;
            }

            if (!selected.HasIngredient)
            {
                ShowActionFailure("Missing required ingredient.");
                return false;
            }

            if (!selected.HasBits)
            {
                ShowActionFailure("Not enough bits.");
                return false;
            }

            var result = InventorySystem.ExecuteCommand(
                new CraftFromRecipeCommand(selected.Recipe.ID, EntityFactory),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }

            LogCommandFailure("CraftFromRecipe", result);
            return false;
        }

        /// <summary>
        /// Container flow seam: put selected item into a chosen nearby container
        /// through command execution.
        /// </summary>
        private bool TryPutInContainerViaCommand(Entity item, Entity container, PutInContainerCommand depositQuote)
        {
            ClearActionStatus();
            if (item == null)
            { SetActionFailure("That item is no longer available."); return false; }

            if (container == null || container.GetPart<ContainerPart>() == null)
            {
                ShowActionFailure("There is no container here.");
                return false;
            }

            var result = InventorySystem.ExecuteCommand(
                depositQuote ?? new PutInContainerCommand(container, item),
                PlayerEntity,
                CurrentZone);

            if (result.Success)
            { ClearActionStatus(); return true; }
            LogCommandFailure("PutInContainer", result);
            return false;
        }

        private void LogCommandFailure(string commandName, InventoryCommandResult result)
        {
            SetActionFailure(result?.ErrorMessage);
            var validation = result?.Validation;
            string validationCode = validation == null
                ? "None"
                : validation.ErrorCode.ToString();

            Debug.LogWarning(
                "[Inventory/Refactor] " +
                $"{commandName} command failed. " +
                $"Code={result?.ErrorCode}, Validation={validationCode}, Message={result?.ErrorMessage}");
        }

        private void OpenBodyPartPicker()
        {
            var item = _itemActionPopup.Item;
            var equippable = item.GetPart<EquippablePart>();
            if (equippable == null) return;

            var body = PlayerEntity.GetPart<Body>();
            if (body == null) return;

            var parts = _itemActionPopup.AutomaticPlacement != null
                ? body.GetParts().Where(part => EquipmentPlanner.Build(PlayerEntity, item, part).IsValid).ToList()
                : body.GetEquippableSlots(equippable.GetSlotArray()[0].Trim());

            if (parts.Count == 0) return;

            _itemActionPopup.BodyParts = parts;
            _itemActionPopup.BodyPartCursor = Math.Max(0, parts.IndexOf(_itemActionPopup.PreferredPart));
            _itemActionPopup.InBodyPartPicker = true;
            Render();
        }

        private void HandleBodyPartPickerInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _itemActionPopup.InBodyPartPicker = false;
                Render();
                return;
            }

            // Mouse click
            if (Input.GetMouseButtonDown(0))
            {
                int clickedRow = GetItemActionPopupRowAtMouse();
                if (clickedRow >= 0 && clickedRow < _itemActionPopup.BodyParts.Count)
                {
                    EquipToBodyPart(clickedRow);
                    return;
                }
                else if (clickedRow < 0)
                {
                    _itemActionPopup.InBodyPartPicker = false;
                    Render();
                    return;
                }
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_itemActionPopup.BodyPartCursor > 0)
                    _itemActionPopup.BodyPartCursor--;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_itemActionPopup.BodyPartCursor < _itemActionPopup.BodyParts.Count - 1)
                    _itemActionPopup.BodyPartCursor++;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                EquipToBodyPart(_itemActionPopup.BodyPartCursor);
                return;
            }

            int shortcut = ReadPopupShortcut(_itemActionPopup.BodyParts.Count, out _);
            if (shortcut >= 0) EquipToBodyPart(shortcut);
        }

        private void EquipToBodyPart(int index)
        {
            if (index < 0 || index >= _itemActionPopup.BodyParts.Count) return;

            var part = _itemActionPopup.BodyParts[index];
            var item = _itemActionPopup.Item;
            if (_itemActionPopup.AutomaticPlacement != null)
            {
                ChooseManualEquipmentPlacement(item, part);
                return;
            }

            if (TryEquipViaCommand(item, part)) _itemActionPopup = null;
            Rebuild();
            ClampCursor();
            Render();
        }

        // ===== Rebuild =====

        private void Rebuild()
        {
            Entity selectedItem = _cursorIndex >= 0 && _cursorIndex < _rows.Count
                ? _rows[_cursorIndex].Item?.Item : null;
            RebuildSelecting(selectedItem);
        }

        private void RebuildSelecting(Entity selectedItem)
        {
            int oldOrdinal = DenseOrdinal;
            int bodyPartId = CurrentEquipmentSlot?.BodyPartID ?? 0;
            _state = InventoryScreenData.Build(PlayerEntity);

            RebuildInventoryRows(selectedItem, oldOrdinal);
            BuildTinkeringRows();
            BuildCraftingRows();
            _equipSlots = _state.Equipment;
            int existing = bodyPartId > 0 ? _equipSlots.FindIndex(slot => slot.BodyPartID == bodyPartId) : -1;
            _equipCursorIndex = existing >= 0 ? existing : Mathf.Clamp(_equipCursorIndex, 0, Mathf.Max(0, _equipSlots.Count - 1));
        }

        private void RebuildInventoryRows(Entity selectedItem, int oldOrdinal)
        {
            _rows.Clear();
            foreach (var entry in _expandedStorage.ToArray())
                if (!CurrentStorageView(entry.Key, entry.Value)) _expandedStorage.Remove(entry.Key);
            BuildItemRows(selectedItem);
            BuildDenseRows();
            // Row positions can change after spending, dropping or filtering items.
            // Preserve the exact carried owner, never an adjacent lookalike.
            _cursorIndex = selectedItem == null ? 0
                : _rows.FindIndex(row => ReferenceEquals(row.Item?.Item, selectedItem));
            if (_cursorIndex < 0 && _denseRows.Count > 0) _cursorIndex = _denseRows[Math.Min(oldOrdinal, _denseRows.Count - 1)];
            ClampCursor();
        }

        private void BuildItemRows(Entity preferred = null)
        {
            if (string.IsNullOrEmpty(_inventoryCategory))
            {
                foreach (var group in _state.Categories)
                    AddPackCategoryRows(group.CategoryName, group.Items, preferred);
                return;
            }

            var items = _state.Categories.SelectMany(group => group.Items)
                .Where(item => item.Category == _inventoryCategory || item.AlternateCategory == _inventoryCategory);
            AddPackCategoryRows(_inventoryCategory, items, preferred);
        }

        private void AddPackCategoryRows(string category, IEnumerable<InventoryScreenData.ItemDisplay> items, Entity preferred)
        {
            var matching = items.Where(item => InventoryBrowseQuery.MatchesDisplay(item, _inventoryQuery));
            var groups = InventoryItemGroups.Project(matching, preferred, !_inventoryUngrouped);
            if (groups.Count == 0) return;
            if (_inventorySort != "Category") groups.Sort(CompareBrowseGroups);
            _rows.Add(new DisplayRow { IsHeader = true, Text = category, Color = QudColorParser.BrightYellow });
            foreach (var group in groups)
            {
                var item = group.Selected;
                string equipped = item.IsEquipped ? " [E]" : "";
                string line = "  " + item.Name;
                int nameWidth = RIGHT_W - 16;
                if (line.Length < nameWidth) line += new string(' ', nameWidth - line.Length);
                else line = line.Substring(0, nameWidth);
                line += item.Weight.ToString().PadLeft(4) + "lb ";
                line += item.Value.ToString().PadLeft(4) + "$" + equipped;
                CarriedStorage.TryBrowse(PlayerEntity, item.Item, out var storage);
                _rows.Add(new DisplayRow
                {
                    IsHeader = false, Text = line,
                    Color = item.IsEquipped ? QudColorParser.BrightCyan : QudColorParser.Gray,
                    Item = item, Group = group, StorageContainer = storage
                });
                if (storage != null) AddInlineStorageRows(item.Item, storage);
            }
        }

        private void BuildTinkeringRows()
        {
            _tinkerRows.Clear();

            if (PlayerEntity == null)
                return;

            var bitLocker = PlayerEntity.GetPart<BitLockerPart>();
            if (bitLocker == null)
                return;

            foreach (var recipe in TinkerRecipeRegistry.GetAllRecipes())
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.ID))
                    continue;

                bool isBuild = string.Equals(recipe.Type, "Build", StringComparison.OrdinalIgnoreCase);
                bool isMod = string.Equals(recipe.Type, "Mod", StringComparison.OrdinalIgnoreCase);

                if (_tinkeringMode == TinkeringMode.Build && !isBuild)
                    continue;
                if (_tinkeringMode == TinkeringMode.Mod && !isMod)
                    continue;

                if (!bitLocker.KnowsRecipe(recipe.ID))
                    continue;

                string cost = BitCost.Normalize(recipe.Cost);
                bool hasBits = bitLocker.HasBits(cost);
                bool hasIngredient = HasAnyIngredient(recipe.Ingredient);
                bool hasTarget = true;
                string targetPreview = string.Empty;
                if (isMod)
                {
                    hasTarget = TryGetPreferredModTarget(recipe, out Entity target, out _);
                    targetPreview = target != null ? target.GetDisplayName() : string.Empty;
                }

                _tinkerRows.Add(new TinkeringRecipeRow
                {
                    Recipe = recipe,
                    Name = !string.IsNullOrWhiteSpace(recipe.DisplayName) ? recipe.DisplayName : recipe.Blueprint,
                    Cost = cost,
                    HasBits = hasBits,
                    HasIngredient = hasIngredient,
                    HasTarget = hasTarget,
                    TargetPreview = targetPreview,
                    Affordable = hasBits && hasIngredient && hasTarget
                });
            }

            _tinkerRows.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

            if (_tinkerRows.Count == 0)
            {
                _tinkerCursorIndex = 0;
                _tinkerScrollOffset = 0;
                return;
            }

            if (_tinkerCursorIndex >= _tinkerRows.Count)
                _tinkerCursorIndex = _tinkerRows.Count - 1;
            if (_tinkerCursorIndex < 0)
                _tinkerCursorIndex = 0;

            int visibleRows = TINKER_LIST_END_Y - TINKER_LIST_START_Y + 1;
            if (_tinkerScrollOffset > _tinkerCursorIndex)
                _tinkerScrollOffset = _tinkerCursorIndex;
            if (_tinkerCursorIndex >= _tinkerScrollOffset + visibleRows)
                _tinkerScrollOffset = _tinkerCursorIndex - visibleRows + 1;
            if (_tinkerScrollOffset < 0)
                _tinkerScrollOffset = 0;
        }

        private bool HasAnyIngredient(string ingredientSpec)
        {
            if (string.IsNullOrWhiteSpace(ingredientSpec))
                return true;

            var inventory = PlayerEntity?.GetPart<InventoryPart>();
            if (inventory == null)
                return false;

            string[] options = ingredientSpec.Split(',');
            for (int i = 0; i < options.Length; i++)
            {
                string blueprint = options[i].Trim();
                if (string.IsNullOrEmpty(blueprint))
                    continue;

                if (PlayerHasIngredientBlueprint(inventory, blueprint))
                    return true;
            }

            return false;
        }

        private static bool PlayerHasIngredientBlueprint(InventoryPart inventory, string blueprint)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(blueprint))
                return false;

            return inventory.FindConsumableByBlueprint(blueprint) != null;
        }

        private bool TryGetPreferredModTarget(TinkerRecipe recipe, out Entity target, out string reason)
        {
            target = null;
            reason = string.Empty;

            if (recipe == null)
            {
                reason = "No mod recipe selected.";
                return false;
            }

            var inventory = PlayerEntity?.GetPart<InventoryPart>();
            if (inventory == null)
            {
                reason = "Cannot apply mods without inventory.";
                return false;
            }

            var considered = new HashSet<Entity>();

            // Prefer equipped items first, then carried.
            var equipped = inventory.GetAllEquipped();
            for (int i = 0; i < equipped.Count; i++)
            {
                Entity item = equipped[i];
                if (item == null || !considered.Add(item))
                    continue;

                if (TinkeringService.CanApplyModificationTarget(recipe, item, out _))
                {
                    target = item;
                    return true;
                }
            }

            for (int i = 0; i < inventory.Objects.Count; i++)
            {
                Entity item = inventory.Objects[i];
                if (item == null || !considered.Add(item))
                    continue;

                if (TinkeringService.CanApplyModificationTarget(recipe, item, out _))
                {
                    target = item;
                    return true;
                }
            }

            reason = "No compatible target item for this mod.";
            return false;
        }

        private void OpenModTargetPopupForSelectedRecipe()
        {
            var selected = GetSelectedTinkeringRow();
            if (!selected.HasValue || selected.Value.Recipe == null)
                return;

            TinkerRecipe recipe = selected.Value.Recipe;
            if (!string.Equals(recipe.Type, "Mod", StringComparison.OrdinalIgnoreCase))
                return;

            List<Entity> targets = BuildCompatibleModTargets(recipe);
            if (targets.Count == 0)
            {
                if (TryGetPreferredModTarget(recipe, out _, out string reason) && string.IsNullOrWhiteSpace(reason))
                    reason = "No compatible target item for this mod.";

                if (string.IsNullOrWhiteSpace(reason))
                    reason = "No compatible target item for this mod.";

                ShowActionFailure(reason);
                Render();
                return;
            }

            _modTargetPopup = new ModTargetPopupState
            {
                Recipe = recipe,
                Targets = targets,
                CursorIndex = 0,
                ScrollOffset = 0,
                EmptyReason = string.Empty
            };

            Render();
        }

        private List<Entity> BuildCompatibleModTargets(TinkerRecipe recipe)
        {
            var result = new List<Entity>();
            var inventory = PlayerEntity?.GetPart<InventoryPart>();
            if (inventory == null || recipe == null)
                return result;

            var seen = new HashSet<Entity>();

            // Keep equipped targets first so the most relevant combat item is easy to choose.
            var equipped = inventory.GetAllEquipped();
            for (int i = 0; i < equipped.Count; i++)
            {
                Entity item = equipped[i];
                if (item == null || !seen.Add(item))
                    continue;

                if (TinkeringService.CanApplyModificationTarget(recipe, item, out _))
                    result.Add(item);
            }

            for (int i = 0; i < inventory.Objects.Count; i++)
            {
                Entity item = inventory.Objects[i];
                if (item == null || !seen.Add(item))
                    continue;

                if (TinkeringService.CanApplyModificationTarget(recipe, item, out _))
                    result.Add(item);
            }

            return result;
        }

        private void HandleModTargetPopupInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                _modTargetPopup = null;
                Render();
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                int clickedRow = GetModTargetPopupRowAtMouse();
                if (clickedRow >= 0)
                {
                    ApplySelectedModToPopupTarget(clickedRow);
                    return;
                }

                _modTargetPopup = null;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_modTargetPopup.TotalRows > 0 && _modTargetPopup.CursorIndex > 0)
                {
                    _modTargetPopup.CursorIndex--;
                    UpdateModTargetPopupScroll();
                    Render();
                }
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_modTargetPopup.TotalRows > 0 && _modTargetPopup.CursorIndex < _modTargetPopup.TotalRows - 1)
                {
                    _modTargetPopup.CursorIndex++;
                    UpdateModTargetPopupScroll();
                    Render();
                }
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                ApplySelectedModToPopupTarget(_modTargetPopup.CursorIndex);
                return;
            }

            int shortcut = ReadPopupShortcut(_modTargetPopup.TotalRows, out _);
            if (shortcut >= 0) ApplySelectedModToPopupTarget(shortcut);
        }

        private void UpdateModTargetPopupScroll()
        {
            if (_modTargetPopup == null)
                return;

            int visible = Mathf.Min(_modTargetPopup.TotalRows > 0 ? _modTargetPopup.TotalRows : 1, POPUP_MAX_VISIBLE);
            if (_modTargetPopup.CursorIndex < _modTargetPopup.ScrollOffset)
                _modTargetPopup.ScrollOffset = _modTargetPopup.CursorIndex;
            else if (_modTargetPopup.CursorIndex >= _modTargetPopup.ScrollOffset + visible)
                _modTargetPopup.ScrollOffset = _modTargetPopup.CursorIndex - visible + 1;

            if (_modTargetPopup.ScrollOffset < 0)
                _modTargetPopup.ScrollOffset = 0;
        }

        private void ApplySelectedModToPopupTarget(int index)
        {
            if (_modTargetPopup == null || _modTargetPopup.Recipe == null)
                return;

            if (index < 0 || index >= _modTargetPopup.TotalRows)
                return;

            ClearActionStatus();
            Entity target = _modTargetPopup.Targets[index];
            var result = InventorySystem.ExecuteCommand(
                new ApplyModificationCommand(_modTargetPopup.Recipe.ID, target),
                PlayerEntity,
                CurrentZone);

            if (!result.Success)
            {
                LogCommandFailure("ApplyModification", result);
                Rebuild();
                Render();
                return;
            }

            ClearActionStatus();
            _modTargetPopup = null;
            Rebuild();
            Render();
        }

        // ===== Navigation =====

        private void MoveCursor(int delta)
        {
            if (_rows.Count == 0) return;

            int next = _cursorIndex + delta;

            while (next >= 0 && next < _rows.Count && _rows[next].IsHeader)
                next += delta;

            if (next >= 0 && next < _rows.Count)
                _cursorIndex = next;

            int viewIndex = _cursorIndex - _scrollOffset;
            if (viewIndex < 0)
                _scrollOffset = _cursorIndex;
            else if (viewIndex >= VISIBLE_ROWS)
                _scrollOffset = _cursorIndex - VISIBLE_ROWS + 1;
        }

        private void MoveTinkeringCursor(int delta)
        {
            if (_tinkerRows.Count == 0)
                return;

            _tinkerCursorIndex += delta;
            if (_tinkerCursorIndex < 0)
                _tinkerCursorIndex = 0;
            if (_tinkerCursorIndex >= _tinkerRows.Count)
                _tinkerCursorIndex = _tinkerRows.Count - 1;

            int visibleRows = TINKER_LIST_END_Y - TINKER_LIST_START_Y + 1;
            if (_tinkerCursorIndex < _tinkerScrollOffset)
                _tinkerScrollOffset = _tinkerCursorIndex;
            else if (_tinkerCursorIndex >= _tinkerScrollOffset + visibleRows)
                _tinkerScrollOffset = _tinkerCursorIndex - visibleRows + 1;

            if (_tinkerScrollOffset < 0)
                _tinkerScrollOffset = 0;
        }

        private void MoveEquipCursor(int dx, int dy)
        {
            if (CurrentEquipmentSlot == null || _anatomicalSlots.Count != _equipSlots.Count) return;
            Vector2Int from = _anatomicalSlots[_equipCursorIndex];
            int best = int.MaxValue;
            int selected = _equipCursorIndex;
            for (int i = 0; i < _anatomicalSlots.Count; i++)
            {
                Vector2Int point = _anatomicalSlots[i];
                if (point.x < 0) continue;
                Vector2Int delta = point - from;
                int ahead = delta.x * dx + delta.y * dy;
                if (ahead <= 0) continue;
                int aside = Mathf.Abs(delta.x * dy - delta.y * dx);
                int score = ahead * 100 + aside;
                if (score < best) { best = score; selected = i; }
            }
            _equipCursorIndex = selected;
        }

        private void ClampCursor()
        {
            if (_rows.Count == 0)
            {
                _cursorIndex = 0;
                _scrollOffset = 0;
                return;
            }

            if (_cursorIndex < 0 || _cursorIndex >= _rows.Count
                || _rows[_cursorIndex].IsHeader || _rows[_cursorIndex].Item == null)
                _cursorIndex = _rows.FindIndex(row => !row.IsHeader && row.Item != null);

            if (_cursorIndex < 0) { _cursorIndex = _scrollOffset = 0; return; }
            _scrollOffset = Mathf.Max(0, _scrollOffset);
            if (_scrollOffset > _cursorIndex)
                _scrollOffset = _cursorIndex;
            else if (_cursorIndex >= _scrollOffset + VISIBLE_ROWS)
                _scrollOffset = _cursorIndex - VISIBLE_ROWS + 1;
        }

        // ===== Rendering =====

        private void Render()
        {
            if (!_isOpen) return;
            if (_craftWithItem != null && _panel != PANEL_CRAFTING)
            {
                ClearIngredientFocus();
                BuildCraftingRows();
            }
            using (PerformanceMarkers.Ui.InventoryRender.Auto())
            {
                PerformanceDiagnostics.RecordInventoryRender();
                RefreshActionStatusContext();
                RenderLedger();
            }
        }

        private void RenderPaperdoll()
        {
            if (_equipSlots == null) return;

            for (int i = 0; i < _equipSlots.Count; i++)
            {
                bool selected = (i == _equipCursorIndex) && _panel == PANEL_EQUIPMENT && _equipPopup == null;
                DrawEquipmentSquare(_equipSlots[i], selected);
            }
        }

        private void RenderPlayerStatsPanel()
        {
            if (_state == null || _state.PlayerStats == null || _state.PlayerStats.Count == 0)
                return;

            DrawText(STATS_PANEL_X, STATS_PANEL_Y, "Stats", QudColorParser.BrightYellow);

            int capacity = STATS_PANEL_ROWS * STATS_COLUMN_X.Length;
            int overflow = Mathf.Max(0, _state.PlayerStats.Count - capacity);
            int visible = overflow > 0 ? capacity - 1 : Mathf.Min(_state.PlayerStats.Count, capacity);

            for (int i = 0; i < visible; i++)
            {
                int column = i / STATS_PANEL_ROWS;
                int row = i % STATS_PANEL_ROWS;
                int x = STATS_COLUMN_X[column];
                int y = STATS_PANEL_Y + 1 + row;

                var stat = _state.PlayerStats[i];
                string label = string.IsNullOrWhiteSpace(stat.Label) ? "?" : stat.Label.ToUpperInvariant();
                if (label.Length > 3)
                    label = label.Substring(0, 3);
                label = label.PadRight(3);

                string value = string.IsNullOrWhiteSpace(stat.Value) ? "0" : stat.Value;
                if (value.Length > STATS_VALUE_MAX_LEN)
                    value = value.Substring(0, STATS_VALUE_MAX_LEN - 1) + "~";

                DrawText(x, y, label, QudColorParser.Gray);
                DrawText(x + 4, y, value, QudColorParser.BrightCyan);
            }

            if (overflow > 0)
            {
                int lastIndex = capacity - 1;
                int column = lastIndex / STATS_PANEL_ROWS;
                int row = lastIndex % STATS_PANEL_ROWS;
                int x = STATS_COLUMN_X[column];
                int y = STATS_PANEL_Y + 1 + row;
                string remaining = "+" + overflow + " more";
                const int maxOverflowLen = 11;
                if (remaining.Length > maxOverflowLen)
                    remaining = remaining.Substring(0, maxOverflowLen - 1) + "~";
                DrawText(x, y, remaining, QudColorParser.DarkGray);
            }
        }

        private void RenderInventoryList()
        {
            int x0 = RIGHT_START;

            // Item count hint
            string countText = _state.TotalItems + " items";
            DrawText(x0 + 1, CONTENT_START, countText, QudColorParser.DarkGray);

            // Content rows
            int y = CONTENT_START + 1;
            int visibleRows = CONTENT_END - CONTENT_START - 1;
            for (int i = _scrollOffset; i < _rows.Count && y < CONTENT_END; i++, y++)
            {
                var row = _rows[i];
                bool selected = (i == _cursorIndex) && _panel == PANEL_INVENTORY;

                if (row.IsHeader)
                {
                    // Same section rule the Crafting panel uses, so the
                    // two lists read as the same kind of thing.
                    DrawSectionRule(x0, y, row.Text, RIGHT_W - 2);
                }
                else if (selected)
                {
                    DrawChar(x0, y, '>', QudColorParser.White);
                    DrawText(x0 + 1, y, row.Text, QudColorParser.White);
                }
                else
                {
                    DrawText(x0 + 1, y, row.Text, row.Color);
                }
            }

            // Scroll indicators
            if (_scrollOffset > 0)
                DrawChar(W - 2, CONTENT_START + 1, '^', QudColorParser.Gray);
            if (_scrollOffset + visibleRows < _rows.Count)
                DrawChar(W - 2, CONTENT_END - 1, 'v', QudColorParser.Gray);
        }

        private void RenderTinkeringPanel()
        {
            for (int y = 2; y < CONTENT_END; y++)
                DrawChar(TINKER_DIVIDER_X, y, '|', QudColorParser.DarkGray);

            bool build = _tinkeringMode == TinkeringMode.Build;
            DrawText(2, 2, build ? "> Build" : "  Build",
                build ? QudColorParser.White : QudColorParser.Gray);
            DrawText(12, 2, build ? "  Mod" : "> Mod",
                build ? QudColorParser.Gray : QudColorParser.White);

            DrawSectionRule(1, 3, build ? "Build recipes" : "Mod recipes",
                TINKER_DIVIDER_X - 3);


            RenderTinkeringRecipeList();
            RenderBitLockerPanel();
            RenderTinkeringDescription();
            RenderTinkeringIngredientPanel();
        }

        private void RenderTinkeringRecipeList()
        {
            int visibleRows = TINKER_LIST_END_Y - TINKER_LIST_START_Y + 1;
            int maxNameWidth = TINKER_DIVIDER_X - 12;

            if (_tinkerRows.Count == 0)
            {
                DrawText(
                    2,
                    TINKER_LIST_START_Y,
                    _tinkeringMode == TinkeringMode.Mod ? "(no known mod recipes)" : "(no known build recipes)",
                    QudColorParser.DarkGray);
                return;
            }

            int rowY = TINKER_LIST_START_Y;
            for (int i = _tinkerScrollOffset; i < _tinkerRows.Count && rowY <= TINKER_LIST_END_Y; i++, rowY++)
            {
                var row = _tinkerRows[i];
                bool selected = i == _tinkerCursorIndex;

                string name = row.Name ?? "(unnamed recipe)";
                if (name.Length > maxNameWidth)
                    name = name.Substring(0, maxNameWidth - 1) + "~";

                string cost = "<" + (string.IsNullOrEmpty(row.Cost) ? "-" : row.Cost) + ">";
                int costX = TINKER_DIVIDER_X - cost.Length - 2;

                Color lineColor = row.Affordable ? QudColorParser.Gray : QudColorParser.BrightRed;
                if (selected)
                {
                    DrawChar(1, rowY, '>', QudColorParser.White);
                    lineColor = QudColorParser.White;
                }

                DrawText(3, rowY, name, lineColor);
                DrawText(costX, rowY, cost, selected ? QudColorParser.BrightYellow : lineColor);
            }

            if (_tinkerScrollOffset > 0)
                DrawChar(TINKER_DIVIDER_X - 2, TINKER_LIST_START_Y, '^', QudColorParser.Gray);
            if (_tinkerScrollOffset + visibleRows < _tinkerRows.Count)
                DrawChar(TINKER_DIVIDER_X - 2, TINKER_LIST_END_Y, 'v', QudColorParser.Gray);
        }

        private void RenderBitLockerPanel()
        {
            int x0 = TINKER_DIVIDER_X + 2;
            // Sized to its contents: rows start at y=3, one per bit, plus
            // the two edges. A fixed height drew the bottom edge THROUGH
            // the last two bit rows.
            DrawTitledBox(TINKER_DIVIDER_X + 1, 1, W - TINKER_DIVIDER_X - 2,
                TinkerBitOrder.Length + 3, "BIT LOCKER");

            var bitLocker = PlayerEntity?.GetPart<BitLockerPart>();
            var selected = GetSelectedTinkeringRow();
            Dictionary<char, int> required = selected.HasValue
                ? BitCost.ToCounts(selected.Value.Cost)
                : new Dictionary<char, int>();

            for (int i = 0; i < TinkerBitOrder.Length; i++)
            {
                char bit = TinkerBitOrder[i];
                int count = bitLocker != null ? bitLocker.GetBitCount(bit) : 0;
                int y = 3 + i;
                if (y >= CONTENT_END - 1)
                    break;

                Color bitColor = QudColorParser.CharToColor(bit);
                DrawText(x0, y, bit.ToString(), bitColor);

                if (required.TryGetValue(bit, out int need) && need > 0)
                {
                    bool hasEnough = count >= need;
                    DrawText(x0 + 2, y, hasEnough ? "v" : "x", hasEnough ? QudColorParser.BrightGreen : QudColorParser.BrightRed);
                    DrawText(W - 9, y, count.ToString().PadLeft(3) + "/" + need.ToString().PadRight(3), QudColorParser.Gray);
                }
                else
                {
                    DrawText(x0 + 2, y, "-", QudColorParser.DarkGray);
                    DrawText(W - 6, y, count.ToString().PadLeft(4), QudColorParser.Gray);
                }
            }
        }

        private void RenderTinkeringDescription()
        {
            var selected = GetSelectedTinkeringRow();
            if (!selected.HasValue || selected.Value.Recipe == null)
                return;

            int x0 = 2;
            int y = TINKER_DESC_START_Y;
            var recipe = selected.Value.Recipe;

            DrawText(x0, y, selected.Value.Name, QudColorParser.BrightYellow);
            y++;
            DrawText(x0, y, "Blueprint: " + recipe.Blueprint, QudColorParser.Gray);
            y++;
            DrawText(x0, y, "Cost: <" + (string.IsNullOrEmpty(selected.Value.Cost) ? "-" : selected.Value.Cost) + ">", QudColorParser.Gray);
            y++;
            if (_tinkeringMode == TinkeringMode.Mod)
                DrawText(x0, y, "Action: apply modification", QudColorParser.Gray);
            else
                DrawText(x0, y, "Produces: " + Mathf.Max(1, recipe.NumberMade), QudColorParser.Gray);
            y++;
            if (_tinkeringMode == TinkeringMode.Mod)
            {
                if (!string.IsNullOrWhiteSpace(recipe.TargetPart))
                    DrawText(x0, y, "Target part: " + recipe.TargetPart, QudColorParser.Gray);
                else if (!string.IsNullOrWhiteSpace(recipe.TargetTag))
                    DrawText(x0, y, "Target tag: " + recipe.TargetTag, QudColorParser.Gray);
                else if (!string.IsNullOrWhiteSpace(recipe.TargetBlueprint))
                    DrawText(x0, y, "Target blueprint: " + recipe.TargetBlueprint, QudColorParser.Gray);
                else
                    DrawText(x0, y, "Target: (any compatible item)", QudColorParser.Gray);
                y++;
            }

            // Effect summary (tier-agnostic). Lands as a player-facing
            // "what does this do?" line under the technical metadata.
            // Empty for recipes that don't declare one — falls through to
            // no extra line.
            if (!string.IsNullOrWhiteSpace(recipe.Description))
            {
                DrawText(x0, y, "Effect: " + recipe.Description,
                    QudColorParser.BrightGreen);
            }
        }

        private void RenderTinkeringIngredientPanel()
        {
            var selected = GetSelectedTinkeringRow();
            if (!selected.HasValue || selected.Value.Recipe == null || string.IsNullOrWhiteSpace(selected.Value.Recipe.Ingredient))
                return;

            int x0 = TINKER_DIVIDER_X + 2;
            int y = 16;
            DrawText(x0, y, "Ingredient", QudColorParser.BrightYellow);
            y++;

            var inventory = PlayerEntity?.GetPart<InventoryPart>();
            string[] options = selected.Value.Recipe.Ingredient.Split(',');
            for (int i = 0; i < options.Length && y < CONTENT_END - 1; i++)
            {
                string blueprint = options[i].Trim();
                if (string.IsNullOrEmpty(blueprint))
                    continue;

                bool owned = PlayerHasIngredientBlueprint(inventory, blueprint);
                DrawText(x0, y, owned ? "v " : "x ", owned ? QudColorParser.BrightGreen : QudColorParser.BrightRed);
                DrawText(x0 + 2, y, blueprint, QudColorParser.Gray);
                y++;
            }
        }

        private TinkeringRecipeRow? GetSelectedTinkeringRow()
        {
            if (_tinkerRows.Count == 0 || _tinkerCursorIndex < 0 || _tinkerCursorIndex >= _tinkerRows.Count)
                return null;
            return _tinkerRows[_tinkerCursorIndex];
        }

        private void DrawEquipmentSquare(InventoryScreenData.EquipmentSlot slot, bool selected)
        {
            int x = slot.GridX;
            int y = slot.GridY;

            Color borderColor = selected ? QudColorParser.White : QudColorParser.DarkGray;

            // Top border: +---+
            DrawChar(x, y, '+', borderColor);
            for (int i = 1; i < BOX_W - 1; i++)
                DrawChar(x + i, y, '-', borderColor);
            DrawChar(x + BOX_W - 1, y, '+', borderColor);

            // Middle row: |   |
            DrawChar(x, y + 1, '|', borderColor);
            DrawChar(x + BOX_W - 1, y + 1, '|', borderColor);

            // Bottom border: +---+
            DrawChar(x, y + 2, '+', borderColor);
            for (int i = 1; i < BOX_W - 1; i++)
                DrawChar(x + i, y + 2, '-', borderColor);
            DrawChar(x + BOX_W - 1, y + 2, '+', borderColor);

            // Item glyph centered in box
            if (slot.EquippedItem != null)
            {
                var render = slot.EquippedItem.GetPart<RenderPart>();
                if (render != null && !string.IsNullOrEmpty(render.RenderString))
                {
                    char glyph = render.RenderString[0];
                    Color glyphColor = QudColorParser.Parse(render.ColorString);
                    DrawChar(x + 2, y + 1, glyph, glyphColor);
                }
            }

            // Label below box, centered on box width
            string label = slot.ShortLabel ?? slot.BodyPartName;
            int labelStart = x + (BOX_W - label.Length) / 2;
            if (labelStart < 0) labelStart = 0;
            Color labelColor = selected ? QudColorParser.BrightYellow : QudColorParser.Gray;
            DrawText(labelStart, y + BOX_H, label, labelColor);

            // Stats line below label (with 1 row gap after label)
            Entity statsEntity = slot.EquippedItem ?? slot.DefaultBehavior;
            if (statsEntity != null)
            {
                string stats = BuildSlotStats(statsEntity);
                if (stats.Length > 0)
                {
                    int statsStart = x + (BOX_W - stats.Length) / 2;
                    if (statsStart < 0) statsStart = 0;
                    DrawText(statsStart, y + BOX_H + 2, stats, QudColorParser.DarkCyan);
                }
            }
        }

        private string BuildSlotStats(Entity item)
        {
            var parts = new List<string>();

            var weapon = item.GetPart<MeleeWeaponPart>();
            if (weapon != null)
            {
                parts.Add(weapon.BaseDamage);
                if (weapon.HitBonus > 0) parts.Add("+" + weapon.HitBonus);
                else if (weapon.HitBonus < 0) parts.Add(weapon.HitBonus.ToString());
                if (weapon.PenBonus > 0) parts.Add(weapon.PenBonus + "PV");
                else if (weapon.PenBonus < 0) parts.Add(weapon.PenBonus + "PV");
            }

            var armor = item.GetPart<ArmorPart>();
            if (armor != null)
            {
                if (armor.AV != 0) parts.Add(armor.AV + "AV");
                if (armor.DV != 0) parts.Add(armor.DV + "DV");
            }

            if (parts.Count == 0)
            {
                var equippable = item.GetPart<EquippablePart>();
                if (equippable != null && !string.IsNullOrEmpty(equippable.EquipBonuses))
                {
                    foreach (var modifier in StatModifiers.Parse(equippable.EquipBonuses))
                    {
                        string stat = modifier.StatName;
                        string val = modifier.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        if (stat.Length > 3) stat = stat.Substring(0, 3);
                        if (!val.StartsWith("-")) val = "+" + val;
                        parts.Add(stat + val);
                    }
                }
            }

            string skillBonuses = ItemExamineService.DescribeSkillBonuses(
                item.GetPart<EquippablePart>()?.EquipSkillBonuses);
            if (!string.IsNullOrEmpty(skillBonuses)) parts.Add(skillBonuses);
            return string.Join(" ", parts);
        }

        private string BuildHandlingLabel(Entity item)
        {
            if (item == null || item.GetPart<HandlingPart>() == null)
                return string.Empty;

            return HandlingService.GetGripType(item) == GripType.TwoHand ? "2H" : "1H";
        }

        private void RenderDetailLine()
        {
            if (_inventorySearchActive || !string.IsNullOrEmpty(_inventoryQuery))
            { DrawText(1, H - 1, "Find: " + _inventoryQuery + (_inventorySearchActive ? "_  [Enter]accept [Esc]clear" : "  [/]edit [Esc]clear") + (_rows.Count == 0 ? "  No matches." : ""), QudColorParser.BrightYellow); return; }

            if (!string.IsNullOrEmpty(_actionStatus))
            { DrawText(1, H - 1, _actionStatus, QudColorParser.BrightRed); return; }
            if (_equipPopup != null)
            {
                if (_equipPopup.CursorOnRemove)
                {
                    string detail = "Remove " + (_equipPopup.TargetSlot.ItemName ?? "item")
                                  + " from " + _equipPopup.TargetSlot.BodyPartName;
                    DrawText(1, H - 1, detail, QudColorParser.BrightRed);
                }
                else if (_equipPopup.CursorItemIndex >= 0
                    && _equipPopup.CursorItemIndex < _equipPopup.Items.Count)
                {
                    var item = _equipPopup.Items[_equipPopup.CursorItemIndex];
                    var equip = item.GetPart<EquippablePart>();
                    string detail = item.GetDisplayName();
                    string handlingLabel = BuildHandlingLabel(item);
                    if (!string.IsNullOrEmpty(handlingLabel))
                        detail += " [" + handlingLabel + "]";
                    if (equip != null && !string.IsNullOrEmpty(equip.EquipBonuses))
                        detail += "  (" + equip.EquipBonuses + ")";
                    string skillBonuses = ItemExamineService.DescribeSkillBonuses(equip?.EquipSkillBonuses);
                    if (!string.IsNullOrEmpty(skillBonuses)) detail += "  (" + skillBonuses + ")";
                    DrawText(1, H - 1, detail, QudColorParser.BrightCyan);
                }
            }
            else if (_itemActionPopup != null)
            {
                if (_itemActionPopup.InBodyPartPicker)
                {
                    if (_itemActionPopup.BodyParts != null
                        && _itemActionPopup.BodyPartCursor < _itemActionPopup.BodyParts.Count)
                    {
                        var part = _itemActionPopup.BodyParts[_itemActionPopup.BodyPartCursor];
                        string detail = part.GetDisplayName();
                        if (part._Equipped != null)
                            detail += ": " + part._Equipped.GetDisplayName() + " (will be unequipped)";
                        else
                            detail += ": (empty)";
                        DrawText(1, H - 1, detail, QudColorParser.BrightCyan);
                    }
                }
                else if (_itemActionPopup.CursorIndex < _itemActionPopup.Actions.Count
                    && !string.IsNullOrWhiteSpace(_itemActionPopup.Actions[_itemActionPopup.CursorIndex].Preview))
                {
                    // A row that says what it does (knap an edge, strike a spark) shows that instead of the item's stat line.
                    DrawText(1, H - 1, Truncate(_itemActionPopup.Actions[_itemActionPopup.CursorIndex].Preview, 78), QudColorParser.BrightCyan);
                }
                else if (_itemActionPopup.CursorIndex < _itemActionPopup.Actions.Count)
                {
                    string detail = _itemActionPopup.Item.GetDisplayName();
                    string handlingLabel = BuildHandlingLabel(_itemActionPopup.Item);
                    if (!string.IsNullOrEmpty(handlingLabel))
                        detail += " [" + handlingLabel + "]";
                    var equip = _itemActionPopup.Item.GetPart<EquippablePart>();
                    if (equip != null && !string.IsNullOrEmpty(equip.EquipBonuses))
                        detail += "  (" + equip.EquipBonuses + ")";
                    string skillBonuses = ItemExamineService.DescribeSkillBonuses(equip?.EquipSkillBonuses);
                    if (!string.IsNullOrEmpty(skillBonuses)) detail += "  (" + skillBonuses + ")";
                    DrawText(1, H - 1, detail, QudColorParser.BrightCyan);
                }
            }
            else if (_modTargetPopup != null)
            {
                if (_modTargetPopup.TotalRows <= 0)
                {
                    string detail = string.IsNullOrWhiteSpace(_modTargetPopup.EmptyReason)
                        ? "No compatible target item for this mod."
                        : _modTargetPopup.EmptyReason;
                    DrawText(1, H - 1, detail, QudColorParser.BrightRed);
                }
                else if (_modTargetPopup.CursorIndex >= 0 && _modTargetPopup.CursorIndex < _modTargetPopup.TotalRows)
                {
                    Entity item = _modTargetPopup.Targets[_modTargetPopup.CursorIndex];
                    string detail = item.GetDisplayName();
                    string handlingLabel = BuildHandlingLabel(item);
                    if (!string.IsNullOrEmpty(handlingLabel))
                        detail += " [" + handlingLabel + "]";
                    string stats = BuildSlotStats(item);
                    if (!string.IsNullOrWhiteSpace(stats))
                        detail += " [" + stats + "]";

                    var inventory = PlayerEntity?.GetPart<InventoryPart>();
                    if (inventory != null && inventory.GetAllEquipped().Contains(item))
                        detail += " [E]";

                    DrawText(1, H - 1, detail, QudColorParser.BrightCyan);
                }
            }
            else if (_panel == PANEL_EQUIPMENT && _equipSlots != null && _equipCursorIndex < _equipSlots.Count)
            {
                var slot = _equipSlots[_equipCursorIndex];
                string detail = slot.BodyPartName + ": " + slot.ItemName;
                string handlingLabel = BuildHandlingLabel(slot.EquippedItem);
                if (!string.IsNullOrEmpty(handlingLabel))
                    detail += " [" + handlingLabel + "]";
                DrawText(1, H - 1, detail, QudColorParser.BrightCyan);
            }
            else if (_panel == PANEL_TINKERING)
            {
                var selected = GetSelectedTinkeringRow();
                if (!selected.HasValue)
                {
                    DrawText(1, H - 1, "No recipe selected.", QudColorParser.DarkGray);
                    return;
                }

                if (_tinkeringMode == TinkeringMode.Mod)
                {
                    if (!selected.Value.HasTarget)
                    {
                        DrawText(1, H - 1, "No valid target item for this mod.", QudColorParser.BrightRed);
                        return;
                    }

                    if (!selected.Value.HasBits)
                    {
                        DrawText(1, H - 1, "Missing required bits.", QudColorParser.BrightRed);
                        return;
                    }

                    if (!selected.Value.HasIngredient)
                    {
                        DrawText(1, H - 1, "Missing ingredient for recipe.", QudColorParser.BrightRed);
                        return;
                    }

                    string targetText = string.IsNullOrWhiteSpace(selected.Value.TargetPreview)
                        ? "selected target"
                        : selected.Value.TargetPreview;
                    DrawText(1, H - 1, "Ready to apply to " + targetText + ". Press Enter.", QudColorParser.BrightGreen);
                    return;
                }

                if (!selected.Value.HasIngredient)
                {
                    DrawText(1, H - 1, "Missing ingredient for recipe.", QudColorParser.BrightRed);
                    return;
                }

                if (!selected.Value.HasBits)
                {
                    DrawText(1, H - 1, "Missing required bits.", QudColorParser.BrightRed);
                    return;
                }

                DrawText(1, H - 1, "Ready to craft. Press Enter.", QudColorParser.BrightGreen);
            }
            else if (_panel == PANEL_INVENTORY && _cursorIndex < _rows.Count && _rows[_cursorIndex].Item != null)
            {
                var item = _rows[_cursorIndex].Item;
                var itemActions = item.Actions;
                if (itemActions != null && itemActions.Count > 0)
                {
                    string actionStr = " Actions:";
                    for (int i = 0; i < itemActions.Count && i < 4; i++)
                    {
                        actionStr += " [" + itemActions[i].Display + "]";
                    }
                    DrawText(0, H - 1, actionStr, QudColorParser.DarkCyan);
                }
            }
        }

        private void RenderEquipPopup()
        {
            int totalRows = _equipPopup.TotalRows;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;

            ClearRegion(popupX, popupY, POPUP_W, popupH);

            // Top border
            DrawChar(popupX, popupY, '+', QudColorParser.Gray);
            for (int i = 1; i < POPUP_W - 1; i++)
                DrawChar(popupX + i, popupY, '-', QudColorParser.Gray);
            DrawChar(popupX + POPUP_W - 1, popupY, '+', QudColorParser.Gray);

            // Title row sides
            DrawChar(popupX, popupY + 1, '|', QudColorParser.Gray);
            DrawChar(popupX + POPUP_W - 1, popupY + 1, '|', QudColorParser.Gray);

            // Separator under title
            int sepY = popupY + 2;
            DrawChar(popupX, sepY, '+', QudColorParser.Gray);
            for (int i = 1; i < POPUP_W - 1; i++)
                DrawChar(popupX + i, sepY, '-', QudColorParser.Gray);
            DrawChar(popupX + POPUP_W - 1, sepY, '+', QudColorParser.Gray);

            // Content row sides
            for (int r = 0; r < visibleCount; r++)
            {
                int ry = popupY + 3 + r;
                DrawChar(popupX, ry, '|', QudColorParser.Gray);
                DrawChar(popupX + POPUP_W - 1, ry, '|', QudColorParser.Gray);
            }

            // Bottom border
            int botY = popupY + 3 + visibleCount;
            DrawChar(popupX, botY, '+', QudColorParser.Gray);
            for (int i = 1; i < POPUP_W - 1; i++)
                DrawChar(popupX + i, botY, '-', QudColorParser.Gray);
            DrawChar(popupX + POPUP_W - 1, botY, '+', QudColorParser.Gray);

            // Title text
            string titleText = "Equip to: " + _equipPopup.TargetSlot.BodyPartName;
            if (titleText.Length > POPUP_W - 4)
                titleText = titleText.Substring(0, POPUP_W - 4);
            DrawText(popupX + 2, popupY + 1, titleText, QudColorParser.BrightYellow);

            // Content rows
            int contentY = popupY + 3;
            if (totalRows == 0)
            {
                DrawText(popupX + 2, contentY, "(no items available)", QudColorParser.DarkGray);
            }
            else
            {
                int removeOffset = _equipPopup.HasRemoveOption ? 1 : 0;

                for (int vi = 0; vi < visibleCount; vi++)
                {
                    int idx = _equipPopup.ScrollOffset + vi;
                    if (idx >= totalRows) break;

                    int rowY = contentY + vi;
                    bool selected = (idx == _equipPopup.CursorIndex);

                    if (selected)
                        DrawChar(popupX + 1, rowY, '>', QudColorParser.White);

                    if (_equipPopup.HasRemoveOption && idx == 0)
                    {
                        string removeName = _equipPopup.TargetSlot.ItemName ?? "item";
                        string removeText = "- Remove " + removeName;
                        int maxLen = POPUP_W - 5;
                        if (removeText.Length > maxLen)
                            removeText = removeText.Substring(0, maxLen - 1) + "~";
                        Color removeColor = selected ? QudColorParser.White : QudColorParser.BrightRed;
                        DrawText(popupX + 2, rowY, removeText, removeColor);
                    }
                    else
                    {
                        int itemIdx = idx - removeOffset;
                        var item = _equipPopup.Items[itemIdx];

                        char hotkey = MenuShortcutMap.InventoryPopup(itemIdx);
                        if (hotkey != '\0')
                        {
                            string hk = hotkey + ")";
                            DrawText(popupX + 2, rowY, hk,
                                selected ? QudColorParser.White : QudColorParser.Gray);
                        }

                        var render = item.GetPart<RenderPart>();
                        if (render != null && !string.IsNullOrEmpty(render.RenderString))
                        {
                            char glyph = render.RenderString[0];
                            Color glyphColor = QudColorParser.Parse(render.ColorString);
                            DrawChar(popupX + 5, rowY, glyph, glyphColor);
                        }

                        string name = item.GetDisplayName();
                        int maxNameLen = POPUP_W - 9;
                        if (name.Length > maxNameLen)
                            name = name.Substring(0, maxNameLen - 1) + "~";
                        Color nameColor = selected ? QudColorParser.White : QudColorParser.Gray;
                        DrawText(popupX + 7, rowY, name, nameColor);
                    }
                }

                if (_equipPopup.ScrollOffset > 0)
                    DrawChar(popupX + POPUP_W - 2, contentY, '^', QudColorParser.Gray);
                if (_equipPopup.ScrollOffset + visibleCount < totalRows)
                    DrawChar(popupX + POPUP_W - 2, contentY + visibleCount - 1, 'v', QudColorParser.Gray);
            }
        }

        // ===== Item Action Popup Rendering =====

        private void RenderItemActionPopup()
        {
            if (_itemActionPopup.InBodyPartPicker)
            {
                RenderBodyPartPicker();
                return;
            }

            int totalRows = _itemActionPopup.Actions.Count;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;

            ClearRegion(popupX, popupY, POPUP_W, popupH);
            DrawPopupBorder(popupX, popupY, POPUP_W, popupH, visibleCount);

            // Title: item name
            string titleText = _itemActionPopup.Item.GetDisplayName();
            if (titleText.Length > POPUP_W - 4)
                titleText = titleText.Substring(0, POPUP_W - 4);
            DrawText(popupX + 2, popupY + 1, titleText, QudColorParser.BrightYellow);

            // Content rows
            int contentY = popupY + 3;
            if (totalRows == 0)
            {
                DrawText(popupX + 2, contentY, "(no actions available)", QudColorParser.DarkGray);
            }
            else
            {
                for (int i = 0; i < visibleCount && i < totalRows; i++)
                {
                    int rowY = contentY + i;
                    bool selected = (i == _itemActionPopup.CursorIndex);

                    if (selected)
                        DrawChar(popupX + 1, rowY, '>', QudColorParser.White);

                    char hotkey = MenuShortcutMap.InventoryPopup(i);
                    if (hotkey != '\0')
                    {
                        string hk = hotkey + ")";
                        DrawText(popupX + 2, rowY, hk,
                            selected ? QudColorParser.White : QudColorParser.Gray);
                    }

                    string label = _itemActionPopup.Actions[i].Label;
                    int maxLen = POPUP_W - 7;
                    if (label.Length > maxLen)
                        label = label.Substring(0, maxLen - 1) + "~";
                    Color labelColor = _itemActionPopup.Actions[i].IsDisabled ? QudColorParser.DarkGray
                        : selected ? QudColorParser.White : QudColorParser.Gray;
                    DrawText(popupX + 5, rowY, label, labelColor);
                }
            }
        }

        private void RenderModTargetPopup()
        {
            int totalRows = _modTargetPopup.TotalRows;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;

            ClearRegion(popupX, popupY, POPUP_W, popupH);
            DrawPopupBorder(popupX, popupY, POPUP_W, popupH, visibleCount);

            string recipeName = _modTargetPopup.Recipe != null
                ? _modTargetPopup.Recipe.DisplayName
                : "Apply Mod";
            if (string.IsNullOrWhiteSpace(recipeName))
                recipeName = "Apply Mod";

            string titleText = recipeName + " -> choose target";
            if (titleText.Length > POPUP_W - 4)
                titleText = titleText.Substring(0, POPUP_W - 5) + "~";
            DrawText(popupX + 2, popupY + 1, titleText, QudColorParser.BrightYellow);

            int contentY = popupY + 3;
            if (totalRows == 0)
            {
                string reason = string.IsNullOrWhiteSpace(_modTargetPopup.EmptyReason)
                    ? "(no compatible targets)"
                    : _modTargetPopup.EmptyReason;
                DrawText(popupX + 2, contentY, reason, QudColorParser.DarkGray);
                return;
            }

            var inventory = PlayerEntity?.GetPart<InventoryPart>();
            var equippedSet = new HashSet<Entity>();
            if (inventory != null)
            {
                var equipped = inventory.GetAllEquipped();
                for (int i = 0; i < equipped.Count; i++)
                {
                    if (equipped[i] != null)
                        equippedSet.Add(equipped[i]);
                }
            }

            for (int vi = 0; vi < visibleCount; vi++)
            {
                int idx = _modTargetPopup.ScrollOffset + vi;
                if (idx >= totalRows)
                    break;

                int rowY = contentY + vi;
                bool selected = idx == _modTargetPopup.CursorIndex;
                Entity item = _modTargetPopup.Targets[idx];

                if (selected)
                    DrawChar(popupX + 1, rowY, '>', QudColorParser.White);

                char hotkey = MenuShortcutMap.InventoryPopup(idx);
                if (hotkey != '\0')
                {
                    DrawText(
                        popupX + 2,
                        rowY,
                        hotkey + ")",
                        selected ? QudColorParser.White : QudColorParser.Gray);
                }

                var render = item.GetPart<RenderPart>();
                if (render != null && !string.IsNullOrEmpty(render.RenderString))
                {
                    DrawChar(
                        popupX + 5,
                        rowY,
                        render.RenderString[0],
                        QudColorParser.Parse(render.ColorString));
                }

                string line = item.GetDisplayName();
                string stats = BuildSlotStats(item);
                if (!string.IsNullOrWhiteSpace(stats))
                    line += " [" + stats + "]";
                if (equippedSet.Contains(item))
                    line += " [E]";

                int maxLen = POPUP_W - 9;
                if (line.Length > maxLen)
                    line = line.Substring(0, maxLen - 1) + "~";

                DrawText(
                    popupX + 7,
                    rowY,
                    line,
                    selected ? QudColorParser.White : QudColorParser.Gray);
            }

            if (_modTargetPopup.ScrollOffset > 0)
                DrawChar(popupX + POPUP_W - 2, contentY, '^', QudColorParser.Gray);
            if (_modTargetPopup.ScrollOffset + visibleCount < totalRows)
                DrawChar(popupX + POPUP_W - 2, contentY + visibleCount - 1, 'v', QudColorParser.Gray);
        }

        private void RenderBodyPartPicker()
        {
            var parts = _itemActionPopup.BodyParts;
            int totalRows = parts.Count;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;

            ClearRegion(popupX, popupY, POPUP_W, popupH);
            DrawPopupBorder(popupX, popupY, POPUP_W, popupH, visibleCount);

            // Title
            string titleText = "Equip to which body part?";
            DrawText(popupX + 2, popupY + 1, titleText, QudColorParser.BrightYellow);

            int contentY = popupY + 3;
            for (int i = 0; i < visibleCount && i < totalRows; i++)
            {
                int rowY = contentY + i;
                var part = parts[i];
                bool selected = (i == _itemActionPopup.BodyPartCursor);

                if (selected)
                    DrawChar(popupX + 1, rowY, '>', QudColorParser.White);

                char hotkey = MenuShortcutMap.InventoryPopup(i);
                if (hotkey != '\0')
                {
                    string hk = hotkey + ")";
                    DrawText(popupX + 2, rowY, hk,
                        selected ? QudColorParser.White : QudColorParser.Gray);
                }

                string partName = part.GetDisplayName();
                string equippedInfo = "";
                if (part._Equipped != null)
                    equippedInfo = " [" + part._Equipped.GetDisplayName() + "]";

                string line = partName + equippedInfo;
                int maxLen = POPUP_W - 7;
                if (line.Length > maxLen)
                    line = line.Substring(0, maxLen - 1) + "~";

                Color lineColor;
                if (selected)
                    lineColor = QudColorParser.White;
                else if (part._Equipped != null)
                    lineColor = QudColorParser.BrightCyan;
                else
                    lineColor = QudColorParser.Gray;

                DrawText(popupX + 5, rowY, line, lineColor);
            }
        }

        // ===== Abilities Panel =====

        private ActivatedAbilitiesPart GetAbilitiesPart()
        {
            return PlayerEntity?.GetPart<ActivatedAbilitiesPart>();
        }

        /// <summary>
        /// Convert a slot index (0..9) to the user-facing number-key character:
        /// slots 0..8 map to '1'..'9', slot 9 maps to '0'.
        /// </summary>
        private static char SlotToHotkey(int slot)
        {
            if (slot >= 0 && slot <= 8)
                return (char)('1' + slot);
            if (slot == 9)
                return '0';
            return '?';
        }

        private void HandleAbilitiesPanelInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H))
            {
                _panel = PANEL_TINKERING;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.L))
            {
                _panel = PANEL_CRAFTING;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _panel = PANEL_CRAFTING;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_abilitiesCursorSlot > 0)
                    _abilitiesCursorSlot--;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_abilitiesCursorSlot < ActivatedAbilitiesPart.SlotCount - 1)
                    _abilitiesCursorSlot++;
                Render();
                return;
            }

            // Clear current slot via Delete / Backspace / X
            if (InputHelper.GetKeyDown(KeyCode.Delete)
                || InputHelper.GetKeyDown(KeyCode.Backspace)
                || InputHelper.GetKeyDown(KeyCode.X))
            {
                var abilities = GetAbilitiesPart();
                if (abilities != null)
                {
                    abilities.AssignAbilityToSlot(System.Guid.Empty, _abilitiesCursorSlot);
                    Render();
                }
                return;
            }

            // Enter / Space opens the grimoire picker for the current slot
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.Space))
            {
                OpenGrimoirePicker(_abilitiesCursorSlot);
                return;
            }

            // Number keys jump to a slot and open its picker
            int slotFromNumber = -1;
            if (InputHelper.GetKeyDown(KeyCode.Alpha1)) slotFromNumber = 0;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha2)) slotFromNumber = 1;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha3)) slotFromNumber = 2;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha4)) slotFromNumber = 3;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha5)) slotFromNumber = 4;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha6)) slotFromNumber = 5;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha7)) slotFromNumber = 6;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha8)) slotFromNumber = 7;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha9)) slotFromNumber = 8;
            else if (InputHelper.GetKeyDown(KeyCode.Alpha0)) slotFromNumber = 9;

            if (slotFromNumber >= 0)
            {
                _abilitiesCursorSlot = slotFromNumber;
                OpenGrimoirePicker(slotFromNumber);
                return;
            }
        }

        /// <summary>
        /// Make sure the currently-selected slot is fully visible in the scrollable
        /// list. Updates <see cref="_abilitiesScrollOffset"/> so that the block for
        /// <see cref="_abilitiesCursorSlot"/> sits within the content window.
        /// </summary>
        private void ScrollAbilitiesCursorIntoView(ActivatedAbilitiesPart abilities)
        {
            int y = CONTENT_START + 1;
            int cursorStart = y;
            int cursorEnd = y;
            for (int slot = 0; slot < ActivatedAbilitiesPart.SlotCount; slot++)
            {
                bool occupied = abilities != null
                    && abilities.SlotAssignments[slot] != System.Guid.Empty
                    && abilities.GetAbilityBySlot(slot) != null;
                int rows = occupied ? ABILITIES_ROWS_PER_OCCUPIED : ABILITIES_ROWS_PER_EMPTY;

                if (slot == _abilitiesCursorSlot)
                {
                    cursorStart = y;
                    cursorEnd = y + rows - 1;
                    break;
                }

                y += rows;
                if (slot < ActivatedAbilitiesPart.SlotCount - 1)
                    y += ABILITIES_ROW_SEPARATOR;
            }

            int visibleTop = CONTENT_START + 1 + _abilitiesScrollOffset;
            int visibleBot = CONTENT_END - 1 + _abilitiesScrollOffset;

            if (cursorStart < visibleTop)
                _abilitiesScrollOffset = cursorStart - (CONTENT_START + 1);
            else if (cursorEnd > visibleBot)
                _abilitiesScrollOffset = cursorEnd - (CONTENT_END - 1);

            if (_abilitiesScrollOffset < 0)
                _abilitiesScrollOffset = 0;
        }

        private void RenderAbilitiesPanel()
        {
            var abilities = GetAbilitiesPart();

            // Reset slot-to-row cache so stale layout from a previous render
            // doesn't leak into mouse hit testing when the layout changes.
            for (int i = 0; i < _slotScreenRows.Length; i++)
                _slotScreenRows[i] = -1;

            // Header
            DrawText(1, CONTENT_START, "Abilities", QudColorParser.BrightYellow);
            DrawText(20, CONTENT_START, "These bindings drive the bottom hotbar.", QudColorParser.DarkGray);
            if (abilities == null)
            {
                DrawText(1, CONTENT_START + 2,
                    "(no activated abilities registered)",
                    QudColorParser.DarkGray);
                return;
            }

            ScrollAbilitiesCursorIntoView(abilities);

            int contentTop = CONTENT_START + 1;
            int contentBot = CONTENT_END - 1;
            int yLogical = contentTop;    // pre-scroll y
            int totalHeight = 0;

            for (int slot = 0; slot < ActivatedAbilitiesPart.SlotCount; slot++)
            {
                var ability = abilities.GetAbilityBySlot(slot);
                bool occupied = ability != null;
                int rows = occupied ? ABILITIES_ROWS_PER_OCCUPIED : ABILITIES_ROWS_PER_EMPTY;

                int yScreen = yLogical - _abilitiesScrollOffset;
                _slotScreenRows[slot] = yScreen;

                char hotkey = SlotToHotkey(slot);
                bool selected = slot == _abilitiesCursorSlot;

                // Name line ---------------------------------------------------
                if (yScreen >= contentTop && yScreen <= contentBot)
                {
                    Color labelColor = selected ? QudColorParser.White : QudColorParser.Gray;
                    DrawText(1, yScreen, "[" + hotkey + "]", labelColor);
                    if (selected)
                        DrawChar(4, yScreen, '>', QudColorParser.White);

                    if (occupied)
                    {
                        GrimoireTooltipData.TryGet(ability.SourcePowerClass, out var tooltip);
                        string displayName = !string.IsNullOrEmpty(tooltip.DisplayName)
                            ? tooltip.DisplayName
                            : ability.DisplayName;
                        Color nameColor;
                        if (selected)
                        {
                            nameColor = QudColorParser.White;
                        }
                        else if (!string.IsNullOrEmpty(tooltip.ColorCode))
                        {
                            nameColor = QudColorParser.Parse(tooltip.ColorCode);
                        }
                        else
                        {
                            nameColor = QudColorParser.White;
                        }

                        DrawText(ABILITIES_INFO_X, yScreen, displayName, nameColor);

                        if (ability.CooldownRemaining > 0)
                        {
                            string cd = "(CD " + ability.CooldownRemaining + ")";
                            DrawText(45, yScreen, cd, QudColorParser.BrightRed);
                        }
                    }
                    else
                    {
                        DrawText(ABILITIES_INFO_X, yScreen, "---", QudColorParser.DarkGray);
                    }
                }

                if (occupied)
                {
                    GrimoireTooltipData.TryGet(ability.SourcePowerClass, out var tooltip);
                    bool anyTooltip = !string.IsNullOrEmpty(tooltip.DisplayName)
                        || !string.IsNullOrEmpty(tooltip.Flavor)
                        || !string.IsNullOrEmpty(tooltip.Mechanics)
                        || !string.IsNullOrEmpty(tooltip.Signature);

                    // Flavor line -------------------------------------------
                    int fy = yScreen + 1;
                    if (fy >= contentTop && fy <= contentBot && !string.IsNullOrEmpty(tooltip.Flavor))
                        DrawText(ABILITIES_INFO_X, fy, tooltip.Flavor, QudColorParser.DarkGray);

                    // Mechanics line ----------------------------------------
                    int my = yScreen + 2;
                    if (my >= contentTop && my <= contentBot && !string.IsNullOrEmpty(tooltip.Mechanics))
                        DrawText(ABILITIES_INFO_X, my, tooltip.Mechanics, QudColorParser.White);

                    // Signature line ----------------------------------------
                    int sy = yScreen + 3;
                    if (sy >= contentTop && sy <= contentBot && !string.IsNullOrEmpty(tooltip.Signature))
                        DrawText(ABILITIES_INFO_X, sy, tooltip.Signature, QudColorParser.BrightCyan);

                    // Fallback: if no tooltip data at all, show a stub on the mechanics row.
                    if (!anyTooltip && my >= contentTop && my <= contentBot)
                    {
                        DrawText(ABILITIES_INFO_X, my,
                            "(no inline description available)",
                            QudColorParser.DarkGray);
                    }
                }

                yLogical += rows;
                if (slot < ActivatedAbilitiesPart.SlotCount - 1)
                    yLogical += ABILITIES_ROW_SEPARATOR;
                totalHeight = yLogical - contentTop;
            }

            // Scroll indicators
            int visibleHeight = contentBot - contentTop + 1;
            if (_abilitiesScrollOffset > 0)
                DrawChar(W - 2, contentTop, '^', QudColorParser.Gray);
            if (_abilitiesScrollOffset + visibleHeight < totalHeight)
                DrawChar(W - 2, contentBot, 'v', QudColorParser.Gray);
        }

        /// <summary>
        /// Map a mouse grid position to a slot index on the Abilities tab.
        /// Uses the cached <see cref="_slotScreenRows"/> array populated during
        /// <see cref="RenderAbilitiesPanel"/>.
        /// </summary>
        private int GetAbilitySlotAtMouse()
        {
            if (_panel != PANEL_ABILITIES)
                return -1;

            var grid = MouseToGrid();
            if (grid.x < 0)
                return -1;

            int contentTop = CONTENT_START + 1;
            int contentBot = CONTENT_END - 1;
            if (grid.y < contentTop || grid.y > contentBot)
                return -1;
            if (grid.x < 1 || grid.x >= W - 1)
                return -1;

            var abilities = GetAbilitiesPart();
            // Find the slot whose screen block contains grid.y. Scan from the
            // last slot backward so we match the last start row that's <= grid.y.
            for (int slot = ActivatedAbilitiesPart.SlotCount - 1; slot >= 0; slot--)
            {
                int yStart = _slotScreenRows[slot];
                if (yStart < 0)
                    continue;
                if (grid.y < yStart)
                    continue;

                bool occupied = abilities != null
                    && abilities.SlotAssignments[slot] != System.Guid.Empty
                    && abilities.GetAbilityBySlot(slot) != null;
                int rows = occupied ? ABILITIES_ROWS_PER_OCCUPIED : ABILITIES_ROWS_PER_EMPTY;
                if (grid.y < yStart + rows)
                    return slot;
                return -1;
            }
            return -1;
        }

        // ===== Grimoire Picker Popup =====

        // Popup geometry — wider than the other popups so the mechanics/signature
        // lines don't truncate. Each grimoire block is 4 content rows + 1 separator;
        // we show up to POPUP_GRIMOIRE_MAX_VISIBLE grimoires at once and scroll.
        private const int POPUP_GRIMOIRE_W = 70;
        private const int POPUP_GRIMOIRE_ROWS_PER_ENTRY = 4;
        private const int POPUP_GRIMOIRE_ENTRY_SEPARATOR = 1;
        private const int POPUP_GRIMOIRE_MAX_VISIBLE = 6;

        private void OpenGrimoirePicker(int targetSlot)
        {
            var abilities = GetAbilitiesPart();
            if (abilities == null)
                return;

            var grimoires = new List<ActivatedAbility>();
            for (int i = 0; i < abilities.AbilityList.Count; i++)
            {
                var ab = abilities.AbilityList[i];
                if (ab == null)
                    continue;
                if (GrimoireTooltipData.IsGrimoirePower(ab.SourcePowerClass))
                    grimoires.Add(ab);
            }

            _grimoirePicker = new GrimoirePickerState
            {
                TargetSlot = targetSlot,
                Grimoires = grimoires,
                CursorIndex = 0,
                ScrollOffset = 0,
                CancelWithoutCallback = false,
                SelectionCallback = (slot, chosenId) =>
                {
                    var ap = GetAbilitiesPart();
                    if (ap == null)
                        return;
                    ap.AssignAbilityToSlot(chosenId, slot);
                }
            };

            // Start the cursor on whatever grimoire (if any) is currently in the slot.
            var current = abilities.GetAbilityBySlot(targetSlot);
            if (current != null)
            {
                int idx = grimoires.IndexOf(current);
                if (idx >= 0)
                    _grimoirePicker.CursorIndex = idx;
            }
            ScrollGrimoirePickerIntoView();
            Render();
        }

        private void CloseGrimoirePicker()
        {
            _grimoirePicker = null;
            Render();
        }

        private void InvokeGrimoirePickerCallback(Guid chosenId)
        {
            var picker = _grimoirePicker;
            if (picker == null)
                return;
            picker.SelectionCallback?.Invoke(picker.TargetSlot, chosenId);
        }

        private void ConfirmGrimoirePickerSelection(int index)
        {
            var picker = _grimoirePicker;
            if (picker == null)
                return;

            if (picker.Grimoires.Count == 0)
            {
                CloseGrimoirePicker();
                return;
            }

            if (index < 0 || index >= picker.Grimoires.Count)
                return;

            var chosen = picker.Grimoires[index];
            InvokeGrimoirePickerCallback(chosen.ID);
            CloseGrimoirePicker();
        }

        private void ClearGrimoirePickerSlot()
        {
            InvokeGrimoirePickerCallback(Guid.Empty);
            CloseGrimoirePicker();
        }

        private void ScrollGrimoirePickerIntoView()
        {
            var picker = _grimoirePicker;
            if (picker == null || picker.Grimoires.Count == 0)
                return;

            if (picker.CursorIndex < picker.ScrollOffset)
                picker.ScrollOffset = picker.CursorIndex;
            else if (picker.CursorIndex >= picker.ScrollOffset + POPUP_GRIMOIRE_MAX_VISIBLE)
                picker.ScrollOffset = picker.CursorIndex - POPUP_GRIMOIRE_MAX_VISIBLE + 1;

            if (picker.ScrollOffset < 0)
                picker.ScrollOffset = 0;
        }

        private void HandleGrimoirePickerInput()
        {
            var picker = _grimoirePicker;
            if (picker == null)
                return;

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                picker.CancelWithoutCallback = true;
                CloseGrimoirePicker();
                return;
            }

            // Explicit unbind: clears the target slot without picking anything.
            if (InputHelper.GetKeyDown(KeyCode.X) || InputHelper.GetKeyDown(KeyCode.Delete))
            {
                ClearGrimoirePickerSlot();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (picker.CursorIndex > 0)
                {
                    picker.CursorIndex--;
                    ScrollGrimoirePickerIntoView();
                }
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (picker.CursorIndex < picker.Grimoires.Count - 1)
                {
                    picker.CursorIndex++;
                    ScrollGrimoirePickerIntoView();
                }
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.Space))
            {
                ConfirmGrimoirePickerSelection(picker.CursorIndex);
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                int row = GetGrimoirePickerRowAtMouse();
                if (row >= 0)
                {
                    ConfirmGrimoirePickerSelection(row);
                }
                else
                {
                    // Click outside the popup = cancel.
                    picker.CancelWithoutCallback = true;
                    CloseGrimoirePicker();
                }
                return;
            }

            int shortcut = ReadPopupShortcut(picker.Grimoires.Count, out _, grimoire: true);
            if (shortcut >= 0) ConfirmGrimoirePickerSelection(shortcut);
        }

        private void RenderGrimoirePicker()
        {
            var picker = _grimoirePicker;
            if (picker == null)
                return;

            int totalEntries = picker.Grimoires.Count;
            int visibleEntries = Mathf.Min(Mathf.Max(totalEntries, 1), POPUP_GRIMOIRE_MAX_VISIBLE);
            int contentRows =
                visibleEntries * POPUP_GRIMOIRE_ROWS_PER_ENTRY
                + (visibleEntries > 1 ? (visibleEntries - 1) * POPUP_GRIMOIRE_ENTRY_SEPARATOR : 0);

            int popupH = contentRows + 4; // top+title+sep + content + bottom
            int popupX = (W - POPUP_GRIMOIRE_W) / 2;
            int popupY = (H - popupH) / 2;
            if (popupY < 0) popupY = 0;

            ClearRegion(popupX, popupY, POPUP_GRIMOIRE_W, popupH);
            DrawPopupBorder(popupX, popupY, POPUP_GRIMOIRE_W, popupH, contentRows);

            // Title
            char hotkeyChar = SlotToHotkey(picker.TargetSlot);
            string title = "Assign to slot [" + hotkeyChar + "]";
            DrawText(popupX + 2, popupY + 1, title, QudColorParser.BrightYellow);
            string hint = "[Enter]pick [X]clear [Esc]cancel";
            DrawText(popupX + POPUP_GRIMOIRE_W - hint.Length - 2, popupY + 1,
                hint, QudColorParser.DarkGray);

            int contentY = popupY + 3;

            if (totalEntries == 0)
            {
                DrawText(popupX + 2, contentY,
                    "(no grimoires learned yet)",
                    QudColorParser.DarkGray);
                return;
            }

            var abilities = GetAbilitiesPart();

            int rowY = contentY;
            for (int vi = 0; vi < POPUP_GRIMOIRE_MAX_VISIBLE; vi++)
            {
                int idx = picker.ScrollOffset + vi;
                if (idx >= totalEntries)
                    break;

                var ability = picker.Grimoires[idx];
                bool selected = idx == picker.CursorIndex;

                GrimoireTooltipData.TryGet(ability.SourcePowerClass, out var tooltip);
                string displayName = !string.IsNullOrEmpty(tooltip.DisplayName)
                    ? tooltip.DisplayName
                    : ability.DisplayName;

                // Name line -------------------------------------------------
                if (selected)
                    DrawChar(popupX + 1, rowY, '>', QudColorParser.White);

                char hk = MenuShortcutMap.InventoryPopup(idx, grimoire: true);
                if (hk != '\0')
                {
                    DrawText(popupX + 3, rowY, hk + ")",
                        selected ? QudColorParser.White : QudColorParser.Gray);
                }

                Color themeColor = !string.IsNullOrEmpty(tooltip.ColorCode)
                    ? QudColorParser.Parse(tooltip.ColorCode)
                    : QudColorParser.White;
                DrawChar(popupX + 6, rowY, '+', themeColor);

                Color nameColor = selected ? QudColorParser.White : themeColor;
                DrawText(popupX + 8, rowY, displayName, nameColor);

                if (ability.CooldownRemaining > 0)
                {
                    string cd = "(CD " + ability.CooldownRemaining + ")";
                    DrawText(popupX + 50, rowY, cd, QudColorParser.BrightRed);
                }

                // "Already bound" marker
                if (abilities != null)
                {
                    int boundSlot = abilities.GetSlotForAbility(ability.ID);
                    if (boundSlot >= 0 && boundSlot != picker.TargetSlot)
                    {
                        char bhk = SlotToHotkey(boundSlot);
                        string mark = "<- slot " + bhk;
                        int mx = popupX + POPUP_GRIMOIRE_W - mark.Length - 2;
                        DrawText(mx, rowY, mark, QudColorParser.DarkGray);
                    }
                }

                // Flavor line -----------------------------------------------
                int fy = rowY + 1;
                if (!string.IsNullOrEmpty(tooltip.Flavor))
                    DrawText(popupX + 8, fy, tooltip.Flavor, QudColorParser.DarkGray);

                // Mechanics line --------------------------------------------
                int my = rowY + 2;
                if (!string.IsNullOrEmpty(tooltip.Mechanics))
                    DrawText(popupX + 8, my, tooltip.Mechanics, QudColorParser.White);

                // Signature line --------------------------------------------
                int sy = rowY + 3;
                if (!string.IsNullOrEmpty(tooltip.Signature))
                    DrawText(popupX + 8, sy, tooltip.Signature, QudColorParser.BrightCyan);

                rowY += POPUP_GRIMOIRE_ROWS_PER_ENTRY;
                if (vi < POPUP_GRIMOIRE_MAX_VISIBLE - 1 && idx < totalEntries - 1)
                    rowY += POPUP_GRIMOIRE_ENTRY_SEPARATOR;
            }

            // Scroll indicators
            if (picker.ScrollOffset > 0)
                DrawChar(popupX + POPUP_GRIMOIRE_W - 2, contentY, '^', QudColorParser.Gray);
            if (picker.ScrollOffset + POPUP_GRIMOIRE_MAX_VISIBLE < totalEntries)
                DrawChar(popupX + POPUP_GRIMOIRE_W - 2, contentY + contentRows - 1, 'v', QudColorParser.Gray);
        }

        /// <summary>
        /// Map a mouse grid position to a grimoire-picker row index, or -1 if
        /// the mouse is outside the popup. Uses the picker's popup geometry.
        /// </summary>
        private int GetGrimoirePickerRowAtMouse()
        {
            var picker = _grimoirePicker;
            if (picker == null)
                return -1;

            var grid = MouseToGrid();
            if (grid.x < 0)
                return -1;

            int totalEntries = picker.Grimoires.Count;
            if (totalEntries == 0)
                return -1;

            int visibleEntries = Mathf.Min(totalEntries, POPUP_GRIMOIRE_MAX_VISIBLE);
            int contentRows =
                visibleEntries * POPUP_GRIMOIRE_ROWS_PER_ENTRY
                + (visibleEntries > 1 ? (visibleEntries - 1) * POPUP_GRIMOIRE_ENTRY_SEPARATOR : 0);
            int popupH = contentRows + 4;
            int popupX = (W - POPUP_GRIMOIRE_W) / 2;
            int popupY = (H - popupH) / 2;
            if (popupY < 0) popupY = 0;
            int contentY = popupY + 3;

            if (grid.x <= popupX || grid.x >= popupX + POPUP_GRIMOIRE_W - 1)
                return -1;
            if (grid.y < contentY || grid.y >= contentY + contentRows)
                return -1;

            int offsetRow = grid.y - contentY;
            int stride = POPUP_GRIMOIRE_ROWS_PER_ENTRY + POPUP_GRIMOIRE_ENTRY_SEPARATOR;
            int vi = offsetRow / stride;
            int withinBlock = offsetRow % stride;
            if (withinBlock >= POPUP_GRIMOIRE_ROWS_PER_ENTRY)
                return -1; // mouse is in a separator row

            int idx = picker.ScrollOffset + vi;
            if (idx >= 0 && idx < totalEntries)
                return idx;
            return -1;
        }

        private void RenderDisplaceConfirm()
        {
            var dc = _displaceConfirm;
            int itemCount = dc.Displacements.Count;
            // Content: "Will unequip:" header + one line per displaced item + blank + button row
            int contentRows = itemCount + 1 + 1 + 1;
            int popupH = contentRows + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;

            ClearRegion(popupX, popupY, POPUP_W, popupH);
            DrawPopupBorder(popupX, popupY, POPUP_W, popupH, contentRows);

            // Title: "Equip <item name>?"
            string title = "Equip " + dc.ItemToEquip.GetDisplayName() + "?";
            if (title.Length > POPUP_W - 4)
                title = title.Substring(0, POPUP_W - 5) + "~?";
            DrawText(popupX + 2, popupY + 1, title, QudColorParser.BrightYellow);

            int cy = popupY + 3;

            // "Will unequip:" header
            DrawText(popupX + 2, cy, "Will unequip:", QudColorParser.Gray);
            cy++;

            // Displaced items
            for (int i = 0; i < itemCount; i++)
            {
                var d = dc.Displacements[i];
                string partName = d.BodyPart.GetDisplayName();
                string itemName = d.Item.GetDisplayName();
                string line = "  " + itemName + " in " + partName;
                int maxLen = POPUP_W - 4;
                if (line.Length > maxLen)
                    line = line.Substring(0, maxLen - 1) + "~";

                // Draw item glyph
                var render = d.Item.GetPart<RenderPart>();
                if (render != null && !string.IsNullOrEmpty(render.RenderString))
                {
                    Color glyphColor = QudColorParser.Parse(render.ColorString);
                    DrawChar(popupX + 3, cy, render.RenderString[0], glyphColor);
                }

                DrawText(popupX + 5, cy, line.Substring(2), QudColorParser.BrightRed);
                cy++;
            }

            // Blank line
            cy++;

            // Yes/No buttons
            bool yesSelected = dc.CursorOnYes;
            string yesText = yesSelected ? "[Yes]" : " Yes ";
            string noText = !yesSelected ? "[No]" : " No ";
            Color yesColor = yesSelected ? QudColorParser.White : QudColorParser.Gray;
            Color noColor = !yesSelected ? QudColorParser.White : QudColorParser.Gray;

            if (yesSelected)
                DrawChar(popupX + 3, cy, '>', QudColorParser.White);
            else
                DrawChar(popupX + 10, cy, '>', QudColorParser.White);

            DrawText(popupX + 4, cy, yesText, yesColor);
            DrawText(popupX + 12, cy, noText, noColor);
        }

        private void DrawPopupBorder(int x, int y, int w, int h, int contentRows)
        {
            // Top border
            DrawChar(x, y, '+', QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y, '-', QudColorParser.Gray);
            DrawChar(x + w - 1, y, '+', QudColorParser.Gray);

            // Title row sides
            DrawChar(x, y + 1, '|', QudColorParser.Gray);
            DrawChar(x + w - 1, y + 1, '|', QudColorParser.Gray);

            // Separator under title
            DrawChar(x, y + 2, '+', QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y + 2, '-', QudColorParser.Gray);
            DrawChar(x + w - 1, y + 2, '+', QudColorParser.Gray);

            // Content row sides
            for (int r = 0; r < contentRows; r++)
            {
                DrawChar(x, y + 3 + r, '|', QudColorParser.Gray);
                DrawChar(x + w - 1, y + 3 + r, '|', QudColorParser.Gray);
            }

            // Bottom border
            int botY = y + 3 + contentRows;
            DrawChar(x, botY, '+', QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, botY, '-', QudColorParser.Gray);
            DrawChar(x + w - 1, botY, '+', QudColorParser.Gray);
        }

        // ===== Mouse Helpers =====

        private Vector2Int MouseToGrid()
        {
            var cam = Camera.main;
            if (cam == null) return new Vector2Int(-1, -1);

            Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
            int tx = Mathf.FloorToInt(world.x);
            int ty = Mathf.FloorToInt(world.y);
            int gx = tx;
            int gy = H - 1 - ty;

            if (gx < 0 || gx >= W || gy < 0 || gy >= H)
                return new Vector2Int(-1, -1);
            return new Vector2Int(gx, gy);
        }

        private int GetEquipSlotAtMouse()
        {
            if (_equipSlots == null) return -1;
            var grid = MouseToGrid();
            if (grid.x < 0) return -1;

            for (int i = 0; i < _equipSlots.Count; i++)
            {
                var s = _equipSlots[i];
                if (grid.x >= s.GridX && grid.x < s.GridX + BOX_W
                    && grid.y >= s.GridY && grid.y <= s.GridY + BOX_H)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Returns the inventory list row index under the mouse, or -1 if none.
        /// </summary>
        private int GetInventoryRowAtMouse()
        {
            var grid = MouseToGrid();
            if (grid.x < 0 || grid.x < RIGHT_START) return -1;

            int contentStart = CONTENT_START + 1;
            if (grid.y < contentStart || grid.y >= CONTENT_END) return -1;

            int vi = grid.y - contentStart;
            int rowIdx = _scrollOffset + vi;
            if (rowIdx >= 0 && rowIdx < _rows.Count && !_rows[rowIdx].IsHeader)
                return rowIdx;
            return -1;
        }

        private int GetTinkeringRowAtMouse()
        {
            if (_panel != PANEL_TINKERING)
                return -1;

            var grid = MouseToGrid();
            if (grid.x < 0)
                return -1;

            if (grid.x < 1 || grid.x >= TINKER_DIVIDER_X)
                return -1;
            if (grid.y < TINKER_LIST_START_Y || grid.y > TINKER_LIST_END_Y)
                return -1;

            int index = _tinkerScrollOffset + (grid.y - TINKER_LIST_START_Y);
            if (index >= 0 && index < _tinkerRows.Count)
                return index;

            return -1;
        }

        private int GetPopupRowAtMouse()
        {
            var grid = MouseToGrid();
            if (grid.x < 0) return -1;

            int totalRows = _equipPopup.TotalRows;
            int visibleCount = Mathf.Min(totalRows, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;
            int contentY = popupY + 3;

            if (grid.x > popupX && grid.x < popupX + POPUP_W - 1
                && grid.y >= contentY && grid.y < contentY + visibleCount)
            {
                int vi = grid.y - contentY;
                int rowIdx = _equipPopup.ScrollOffset + vi;
                if (rowIdx < totalRows)
                    return rowIdx;
            }
            return -1;
        }

        /// <summary>
        /// Returns the row index under the mouse in the item action popup, or -1 if outside.
        /// Works for both the action list and body part picker states.
        /// </summary>
        private int GetItemActionPopupRowAtMouse()
        {
            var grid = MouseToGrid();
            if (grid.x < 0) return -1;

            int totalRows;
            if (_itemActionPopup.InBodyPartPicker)
                totalRows = _itemActionPopup.BodyParts != null ? _itemActionPopup.BodyParts.Count : 0;
            else
                totalRows = _itemActionPopup.Actions.Count;

            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;
            int contentY = popupY + 3;

            if (grid.x > popupX && grid.x < popupX + POPUP_W - 1
                && grid.y >= contentY && grid.y < contentY + visibleCount)
            {
                int vi = grid.y - contentY;
                if (vi < totalRows)
                    return vi;
            }
            return -1;
        }

        private int GetModTargetPopupRowAtMouse()
        {
            if (_modTargetPopup == null)
                return -1;

            var grid = MouseToGrid();
            if (grid.x < 0)
                return -1;

            int totalRows = _modTargetPopup.TotalRows;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int popupH = visibleCount + 4;
            int popupX = (W - POPUP_W) / 2;
            int popupY = (H - popupH) / 2;
            int contentY = popupY + 3;

            if (grid.x <= popupX || grid.x >= popupX + POPUP_W - 1
                || grid.y < contentY || grid.y >= contentY + visibleCount)
            {
                return -1;
            }

            int vi = grid.y - contentY;
            int row = _modTargetPopup.ScrollOffset + vi;
            if (row >= 0 && row < totalRows)
                return row;

            return -1;
        }

        // ===== Drawing Helpers =====

        private void ClearRegion(int x, int y, int width, int height)
        {
            for (int fy = y; fy < y + height; fy++)
            {
                for (int fx = x; fx < x + width; fx++)
                {
                    if (fx < 0 || fx >= W || fy < 0 || fy >= H) continue;
                    var tilePos = new Vector3Int(fx, H - 1 - fy, 0);
                    Tilemap.SetTile(tilePos, null);
                }
            }
        }

        private void DrawChar(int x, int y, char c, Color color)
        {
            if (Tilemap == null || x < 0 || x >= W || y < 0 || y >= H) return;
            var tilePos = new Vector3Int(x, H - 1 - y, 0);
            var tile = CP437TilesetGenerator.GetUiTile(Cp437.Map(c));
            if (tile == null) return;
            Tilemap.SetTile(tilePos, tile);
            Tilemap.SetTileFlags(tilePos, TileFlags.None);
            Tilemap.SetColor(tilePos, color);
        }

        private void DrawText(int x, int y, string text, Color color)
        {
            if (text == null || Tilemap == null) return;

            for (int i = 0; i < text.Length && x + i < W; i++)
            {
                char c = text[i];
                if (c == ' ') continue;

                var tilePos = new Vector3Int(x + i, H - 1 - y, 0);
                // Mapped, not raw: the atlas is byte-indexed, so an
                // unmapped '═' renders as '?'. DrawText has its own loop
                // rather than calling DrawChar, so it needs this too —
                // which is exactly how the section rules shipped broken.
                var tile = CP437TilesetGenerator.GetUiTile(Cp437.Map(c));
                if (tile == null) continue;

                Tilemap.SetTile(tilePos, tile);
                Tilemap.SetTileFlags(tilePos, TileFlags.None);
                Tilemap.SetColor(tilePos, color);
            }
        }

        private void DrawHLine(int x, int y, int width, Color color)
        {
            var tilePos = new Vector3Int(0, H - 1 - y, 0);
            var tile = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.BoxHorizontal);
            if (tile == null) return;

            for (int i = x; i < x + width && i < W; i++)
            {
                tilePos.x = i;
                Tilemap.SetTile(tilePos, tile);
                Tilemap.SetTileFlags(tilePos, TileFlags.None);
                Tilemap.SetColor(tilePos, color);
            }
        }
    }
}

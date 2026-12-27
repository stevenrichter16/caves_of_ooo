using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Renders a pickup popup overlaid on the game view when the player presses G
    /// with multiple items on the ground. Mimics Caves of Qud's PickItem popup.
    /// Single item: auto-pickup (handled by InputHandler).
    /// Multiple items: this popup appears over the game world, allowing individual selection.
    /// The game world remains visible around the popup.
    /// </summary>
    public partial class PickupUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Tilemap BgTilemap;
        public Camera PopupCamera;
        public Entity PlayerEntity;
        public Zone CurrentZone;
        internal bool UseLedgerView;

        private const int POPUP_W = 46;
        private const int POPUP_MAX_VISIBLE = 20;
        private static readonly Color PopupBgColor = new Color(0f, 0f, 0f, 1f);
        private const int LedgerWidth = 760;
        private const int LedgerInset = 24;
        private const int LedgerRowsTop = 68;
        private const int LedgerStorageTabsHeight = 36;
        private const int LedgerRowHeight = 27;
        private const int LedgerCounterHeight = 24;
        private const int LedgerStatusHeight = 48;
        private const int LedgerFooterHeight = 44;

        private bool _isOpen;
        private List<Entity> _items = new List<Entity>();
        private int _cursorIndex;
        private int _scrollOffset;
        private bool _pickedUpAny;
        private string _statusMessage;
        private bool _storedSuccessfully;
        private LedgerModalView _ledgerView;
        private Vector2 _lastLedgerPointer;

        /// <summary>
        /// When non-null, the popup is operating in "container loot" mode —
        /// it pulls items FROM this container via TakeFromContainerCommand
        /// instead of FROM the ground via PickupCommand. Set by the
        /// <see cref="Open(List{Entity}, Entity)"/> overload. Chest-opening
        /// path in InputHandler uses this seam.
        /// </summary>
        private Entity _sourceContainer;
        private ContainerPart _openedStorage;
        private Cell _openedStorageCell;
        private Cell _openedPileCell;
        private Entity _pileViewer;

        private bool PileRowCurrent(Entity item) => _openedPileCell == null ||
            (_pileViewer == PlayerEntity && InventoryDecisionDetails.CanInspectLoot(
                PlayerEntity, CurrentZone, item, null, _openedPileCell));
        private bool _depositing;
        private readonly List<(string Heading, int ItemIndex, int ShortcutIndex)> _storageRows = new();

        private int RowCount => _openedStorage == null ? _items.Count : _storageRows.Count;
        private int RowsTop => LedgerRowsTop + (_openedStorage != null ? LedgerStorageTabsHeight : 0);
        private Rect ContentsTab => new Rect(LedgerInset, LedgerRowsTop, 165, 29);
        private Rect DepositTab => new Rect(ContentsTab.xMax + 8, LedgerRowsTop, 190, 29);
        private Rect SecondaryButton
        {
            get
            {
                int visible = Mathf.Min(RowCount, POPUP_MAX_VISIBLE);
                int top = RowsTop + Mathf.Max(visible, 1) * LedgerRowHeight
                    + (RowCount > visible ? LedgerCounterHeight : 0);
                return new Rect(LedgerWidth - LedgerInset - 150, top + 8, 150, 29);
            }
        }

        // Single documents and divisible stacks share the secondary control.
        // Retain the command shown for this row so a stale read never becomes a take.
        private IInventoryCommand _selectedRead;
        private bool HasSecondaryAction => _selectedRead != null || CanTakeOneSelected();
        private string SecondaryLabel => _selectedRead != null ? "Read" : "Take one";

        private IInventoryCommand SelectedRead()
        {
            if (!_isOpen || _depositing || _openedStorage == null
                || _cursorIndex < 0 || _cursorIndex >= RowCount) return null;
            int index = RowAt(_cursorIndex).ItemIndex;
            if (index < 0 || index >= _items.Count || !_items[index].HasPart<ReadableDocumentPart>()
                || !StorageAccessible()) return null;
            return ReadableDocumentPart.OfferStoredRead(PlayerEntity, CurrentZone, _sourceContainer, _items[index]);
        }

        private bool CanTakeOneSelected()
        {
            if (_depositing || !_isOpen || _cursorIndex < 0 || _cursorIndex >= RowCount
                || _openedStorage != null && !StorageAccessible()) return false;
            int index = RowAt(_cursorIndex).ItemIndex;
            return index >= 0 && index < _items.Count && PileRowCurrent(_items[index])
                && TakeOneCommand.CanOffer(PlayerEntity, CurrentZone, _items[index], _sourceContainer);
        }

        // Popup anchor in centered popup-grid coordinates.
        // All drawing uses popup-local grid coords (0,0 = top-left, Y down)
        // which are converted to overlay grid coords via these anchors.
        private int _worldOriginX;
        private int _worldTopY;
        private int _popupH;
        private bool _bgDrawn;
        private int _bgDrawnW;
        private int _bgDrawnH;
        private int _bgDrawnOriginX;
        private int _bgDrawnTopY;

        // Previously-drawn FG rectangle. Tracked so Render() can erase the
        // tiles painted by the LAST draw even if _popupH/_worldTopY changed
        // in between. Without this, taking an item from a chest shrinks the
        // popup by one row, the centered origin shifts, and the prior
        // render's top border + action-bar row fall outside the new rect
        // and linger — producing the stacked ghost-borders / repeated
        // "close" fragments seen while looting a chest one item at a time.
        private bool _fgDrawn;
        private int _fgDrawnW;
        private int _fgDrawnH;
        private int _fgDrawnOriginX;
        private int _fgDrawnTopY;

        public bool IsOpen => _isOpen;
        public bool PickedUpAny => _pickedUpAny;
        public string SelectedDecisionDetails()
        {
            if (_boxRecipes != null) return BoxRecipeDetails();
            if (!_isOpen || _cursorIndex < 0 || _cursorIndex >= RowCount) return null;
            int itemIndex = RowAt(_cursorIndex).ItemIndex;
            if (itemIndex < 0) return null;
            var item = _items[itemIndex];
            if (!PileRowCurrent(item)) return null;
            string details = _depositing ? InventoryDecisionDetails.Container(PlayerEntity, CurrentZone, _sourceContainer, item)
                : InventoryDecisionDetails.LootFromSource(PlayerEntity, CurrentZone, item, _sourceContainer, _openedPileCell);
            return string.IsNullOrEmpty(details) ? null : details
                + (string.IsNullOrEmpty(_statusMessage) ? "" : "\n\n" + (_depositing ? "" : "Last take result: ") + _statusMessage);
        }
        public void HideForDecisionReader()
        {
            _ledgerView?.Hide();
            ClearFgRegion();
            ClearBgRegion();
        }

        public void RestoreAfterDecisionReader()
        {
            if (!_isOpen) return;
            if (UseLedgerView) _lastLedgerPointer = ReadLedgerPointer(out _);
            Render();
        }

        /// <summary>Actual letter used by the last handled selection; read on close to
        /// suppress held-key movement. Non-letter inputs and Open reset this to None.</summary>
        public KeyCode ClosingActivationKey { get; private set; }

        public void Open(List<Entity> items)
        {
            Open(items, sourceContainer: null);
        }

        /// <summary>
        /// Open in "container loot" mode. Items are taken FROM <paramref name="sourceContainer"/>
        /// via TakeFromContainerCommand instead of from the ground. The passed
        /// item list should typically be <c>container.GetPart&lt;ContainerPart&gt;().Contents</c>.
        /// </summary>
        public void Open(List<Entity> items, Entity sourceContainer) => OpenList(items, sourceContainer, null);

        internal void OpenGroundPile(List<Entity> items, Cell origin) => OpenList(items, null, origin);

        private void OpenList(List<Entity> items, Entity sourceContainer, Cell origin)
        {
            var container = sourceContainer?.GetPart<ContainerPart>();
            var storage = container?.OffersStorageView == true ? container : null;
            if (items == null || (items.Count == 0 && storage == null)) return;
            _isOpen = true;
            _items = new List<Entity>(items);
            _sourceContainer = sourceContainer;
            _openedPileCell = origin;
            _pileViewer = origin == null ? null : PlayerEntity;
            _openedStorage = storage;
            _openedStorageCell = storage != null ? CurrentZone?.GetEntityCell(sourceContainer) : null;
            _depositing = storage != null && storage.Contents.Count == 0 && StorageAccessible();
            _cursorIndex = 0;
            _scrollOffset = 0;
            _pickedUpAny = _craftedAtBox = false;
            ClearBoxRecipes();
            ClosingActivationKey = KeyCode.None;
            _statusMessage = null;
            _storedSuccessfully = false;
            if (_depositing) RefreshStorageItems();
            else RefreshRowsAfterTransfer();
            if (storage != null && items == storage.Contents)
                storage.ObserveStorage(PlayerEntity, CurrentZone, _openedStorageCell);
            if (UseLedgerView) _lastLedgerPointer = ReadLedgerPointer(out _);
            Render();
        }

        public void Close()
        {
            HideForDecisionReader();
            _isOpen = false;
            ClearBoxRecipes();
            _items.Clear();
            _selectedRead = null;
            _sourceContainer = null;
            _openedStorage = null;
            _openedStorageCell = null;
            _openedPileCell = null;
            _pileViewer = null;
            _depositing = false;
            _storageRows.Clear();
        }

        private void OnDisable()
        {
            if (_isOpen) Close();
        }

        public void HandleInput()
        {
            if (!_isOpen) return;
            ClosingActivationKey = KeyCode.None;

            if (_boxRecipes != null) { HandleBoxRecipes(); return; }

            // Close on Escape or G
            if (InputHelper.GetKeyDown(KeyCode.Escape) || InputHelper.GetKeyDown(KeyCode.G))
            {
                Close();
                return;
            }

            // Take all (Tab)
            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                if (!_depositing) TakeAll();
                return;
            }

            // X is the existing menu controller binding for I. Read only the
            // controller binding here so the keyboard's item-letter I stays intact.
            if (InputHelper.GetKeyDown(KeyCode.Alpha1) || NativeGamepadInput.GetKeyDown(KeyCode.I))
            {
                ClosingActivationKey = InputHelper.GetKeyDown(KeyCode.Alpha1) ? KeyCode.Alpha1 : KeyCode.I;
                UseSecondaryAction();
                return;
            }

            if (_openedStorage != null)
            {
                if (UseLedgerView && _showCraftWith && InputHelper.GetKeyDown(KeyCode.LeftArrow))
                {
                    OpenBoxRecipes();
                    return;
                }
                if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) { ShowStorageSide(depositing: false); return; }
                if (InputHelper.GetKeyDown(KeyCode.RightArrow)) { ShowStorageSide(depositing: true); return; }
            }

            int pointerRow;
            bool clicked;
            if (UseLedgerView)
            {
                Vector2 pointer = ReadLedgerPointer(out clicked);
                if (clicked && _openedStorage != null && _ledgerView != null && _ledgerView.TryPoint(pointer, out var point))
                {
                    if (_showCraftWith && CraftWithButton.Contains(point)) { OpenBoxRecipes(); return; }
                    if (ContentsTab.Contains(point)) { ShowStorageSide(depositing: false); return; }
                    if (DepositTab.Contains(point)) { ShowStorageSide(depositing: true); return; }
                }
                if (clicked && HasSecondaryAction && _ledgerView != null
                    && _ledgerView.TryPoint(pointer, out var onePoint) && SecondaryButton.Contains(onePoint))
                {
                    UseSecondaryAction();
                    return;
                }
                pointerRow = clicked || pointer != _lastLedgerPointer ? GetLedgerRow(pointer) : -1;
                _lastLedgerPointer = pointer;
            }
            else
            {
                clicked = Input.GetMouseButtonDown(0);
                if (clicked && HasSecondaryAction && CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                    Input.mousePosition, out int oneX, out int oneY)
                    && oneY == _worldTopY - Mathf.Min(Mathf.Max(RowCount, 1), POPUP_MAX_VISIBLE) - 5
                    && oneX >= _worldOriginX + 1 && oneX < _worldOriginX + 18)
                {
                    UseSecondaryAction();
                    return;
                }
                if (clicked && _openedStorage != null && CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                    Input.mousePosition, out int x, out int y) && y == _worldTopY - 1 && x >= _worldOriginX + POPUP_W - 17
                    && x < _worldOriginX + POPUP_W - 2)
                {
                    ShowStorageSide(depositing: !_depositing);
                    return;
                }
                pointerRow = GetRowAtMouse();
            }

            int pointedItem = pointerRow >= 0 ? RowAt(pointerRow).ItemIndex : -1;
            if (pointedItem >= 0 && pointerRow != _cursorIndex)
            {
                HighlightRow(pointerRow);
                Render();
            }

            if (clicked)
            {
                if (pointedItem >= 0) PickupItem(pointedItem);
                else if (pointerRow < 0) Close();
                return;
            }

            // Up/Down navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                MoveSelection(-1);
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                MoveSelection(1);
                Render();
                return;
            }

            // Enter/Space: pick up selected
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.Space))
            {
                if (_items.Count > 0)
                    PickupItem(RowAt(_cursorIndex).ItemIndex);
                return;
            }

            for (int i = 0; i < RowCount; i++)
            {
                var row = RowAt(i);
                if (row.ItemIndex < 0) continue;
                var key = MenuShortcutMap.Key(MenuShortcutMap.Positional(row.ShortcutIndex, closesWithG: true));
                if (key == KeyCode.None) break;
                if (InputHelper.GetKeyDown(key))
                {
                    ClosingActivationKey = key;
                    HighlightRow(i);
                    PickupItem(row.ItemIndex);
                    return;
                }
            }
        }

        private void PickupItem(int index)
        {
            if (index < 0 || index >= _items.Count) return;

            var item = _items[index];
            if (_depositing)
            {
                StoreItem(item);
                return;
            }
            string error;
            if (TryPickupViaCommand(item, out error))
            {
                _statusMessage = null;
                _pickedUpAny = true;
                _items.RemoveAt(index);

                if (_items.Count == 0)
                {
                    Close();
                    return;
                }

                RefreshRowsAfterTransfer();
            }
            else
            {
                _statusMessage = error ?? $"Can't pick up {item.GetDisplayName()}!";
            }

            Render();
        }

        private void UseSecondaryAction()
        {
            if (_selectedRead != null)
            {
                var result = InventorySystem.ExecuteCommand(_selectedRead, PlayerEntity, CurrentZone);
                if (!result.Success)
                {
                    _statusMessage = "That document is no longer available.";
                    _storedSuccessfully = false;
                    Render();
                }
                return;
            }
            TakeOneSelected();
        }

        private void TakeOneSelected()
        {
            if (!CanTakeOneSelected())
            {
                _statusMessage = "You can't take one from that stack now.";
                Render();
                return;
            }
            var item = _items[RowAt(_cursorIndex).ItemIndex];
            var result = InventorySystem.ExecuteCommand(
                new TakeOneCommand(item, _sourceContainer), PlayerEntity, CurrentZone);
            if (result.Success)
            {
                // End this visit so repeated partial takes cannot share its action.
                // The exact remainder stays at the source for the next visit.
                _pickedUpAny = true;
                Close();
                return;
            }
            _statusMessage = result.ErrorMessage ?? "You can't take one from that stack now.";
            Render();
        }

        private void TakeAll()
        {
            if (_items.Count == 0 && _openedStorage != null) return;
            int taken = 0; var refusals = new List<string>();
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (TryPickupViaCommand(_items[i], out string reason))
                { _pickedUpAny = true; _items.RemoveAt(i); taken++; }
                else if (!string.IsNullOrEmpty(reason) && !refusals.Contains(reason)) refusals.Add(reason);
            }
            if (_items.Count == 0) { Close(); return; }
            RefreshRowsAfterTransfer();
            _statusMessage = "Took " + taken + "; " + _items.Count + " remain. " + string.Join(" ", refusals);
            Render();
        }

        private bool StorageInReach() => _openedStorage?.ParentEntity == _sourceContainer
            && _openedStorage?.InStorageReach(PlayerEntity, CurrentZone, _openedStorageCell) == true;

        private bool StorageAccessible() => StorageInReach() && _openedStorage.OffersStorageView
            && !_openedStorage.IsLocked && _openedStorage.AllowsCleanAccess;

        private string StorageTitle => StorageAccessible()
            ? StorageLabels.WithPlacedMark(_sourceContainer, _openedStorageCell, _sourceContainer.GetDisplayName())
            : _sourceContainer.GetDisplayName();

        private string StorageRefusal() => !StorageInReach() ? "Stand beside the container to reach it."
            : _openedStorage.NeedsRepair ? ContainerPart.RepairAccessMessage
            : _openedStorage.IsLocked ? "This container is locked."
            : "This container is closed to transfers.";

        private void ShowStorageSide(bool depositing)
        {
            _depositing = depositing;
            _storedSuccessfully = false;
            _statusMessage = null;
            _cursorIndex = _scrollOffset = 0;
            if (!StorageAccessible()) _statusMessage = StorageRefusal();
            RefreshStorageItems();
            Render();
        }

        private void RefreshStorageItems()
        {
            _items.Clear();
            if (StorageAccessible())
            {
                if (_depositing && PlayerEntity.GetPart<InventoryPart>() is { } pack)
                {
                    var context = new InventoryContext(PlayerEntity, CurrentZone);
                    foreach (var item in pack.Objects)
                    {
                        if (WorldResourceActions.Carried(PlayerEntity, item, single: false)
                            && new PutInContainerCommand(_sourceContainer, item).Validate(context).IsValid)
                            _items.Add(item);
                    }
                }
                else if (!_depositing) _items.AddRange(_openedStorage.Contents);
            }
            RefreshRowsAfterTransfer();
        }

        private (string Heading, int ItemIndex, int ShortcutIndex) RowAt(int index)
            => _openedStorage == null ? (null, index, index) : _storageRows[index];

        private void RebuildStorageRows()
        {
            _storageRows.Clear();
            if (_openedStorage == null) return;
            var groups = Enumerable.Range(0, _items.Count)
                .GroupBy(index => ItemCategory.GetCategory(_items[index]))
                .OrderBy(group => ItemCategory.GetSortOrder(group.Key))
                .ThenBy(group => group.Key, StringComparer.Ordinal);
            int shortcut = 0;
            foreach (var group in groups)
            {
                _storageRows.Add((group.Key, -1, shortcut));
                foreach (int itemIndex in group)
                    _storageRows.Add((null, itemIndex, shortcut++));
            }
        }

        private void RefreshRowsAfterTransfer()
        {
            RebuildStorageRows();
            SelectAvailableRow();
            ScrollIntoView();
        }

        private void SelectAvailableRow()
        {
            _cursorIndex = Mathf.Clamp(_cursorIndex, 0, Mathf.Max(0, RowCount - 1));
            if (RowCount > 0 && RowAt(_cursorIndex).ItemIndex < 0)
                _cursorIndex++; // A heading is always followed by an item.
        }

        private void MoveSelection(int direction)
        {
            int next = _cursorIndex + direction;
            if (next >= 0 && next < RowCount && RowAt(next).ItemIndex < 0) next += direction;
            if (next < 0 || next >= RowCount) return;
            HighlightRow(next);
        }

        private void HighlightRow(int row)
        {
            if (row == _cursorIndex) return;
            _cursorIndex = row;
            _statusMessage = null;
            _storedSuccessfully = false;
            ScrollIntoView();
        }

        private string ChoiceName(Entity item, bool includeStackCount)
        {
            if (_openedPileCell != null)
                return PileRowCurrent(item) ? StorageLabels.ChoiceName(item, includeStackCount) : "Unavailable";
            bool disclosed = (_openedStorage == null || StorageAccessible()) && (_depositing
                ? WorldResourceActions.Carried(PlayerEntity, item, single: false)
                : InventoryDecisionDetails.CanInspectLoot(PlayerEntity, CurrentZone, item, _sourceContainer));
            return disclosed ? StorageLabels.ChoiceName(item, includeStackCount) : item.GetDisplayName(includeStackCount: includeStackCount);
        }

        private string StatusLine(out bool warning)
        {
            warning = false;
            if (_openedPileCell != null && _cursorIndex >= 0 && _cursorIndex < RowCount &&
                !PileRowCurrent(_items[RowAt(_cursorIndex).ItemIndex]))
            {
                warning = true;
                return "This item is no longer available here.";
            }
            if (!string.IsNullOrEmpty(_statusMessage))
            {
                warning = !_storedSuccessfully;
                return _statusMessage;
            }
            if (_depositing || _cursorIndex < 0 || _cursorIndex >= RowCount
                || PlayerEntity?.GetPart<InventoryPart>() is not { } pack
                || CurrentZone?.GetEntityCell(PlayerEntity) == null) return null;
            int index = RowAt(_cursorIndex).ItemIndex;
            if (index < 0) return null;
            var item = _items[index];
            if (item?.GetPart<PhysicsPart>() is not { Takeable: true } physics
                || item.BlueprintName == "GoldCoin" || (item.GetPart<StackerPart>()?.StackCount ?? 1) <= 0
                || physics.Equipped != null) return null;
            if (_sourceContainer == null)
            {
                if (physics.InInventory != null || CurrentZone.GetEntityCell(item) == null) return null;
            }
            else if ((_openedStorage != null && !StorageAccessible())
                || CurrentZone.GetEntityCell(_sourceContainer) == null || physics.InInventory != _sourceContainer
                || _sourceContainer.GetPart<ContainerPart>() is not { IsLocked: false } source
                || item.SpatialZone != null || !source.Contents.Contains(item)) return null;

            int weight = InventoryPart.GetItemWeight(item);
            int carried = pack.GetCarriedWeight();
            if (weight == int.MaxValue || carried == int.MaxValue) return "Weight unavailable";
            int limit = CarriedStorage.UsesCarriedContents(item) ? CarriedStorage.CombinedWeightLimit(pack) : pack.MaxWeight;
            if (limit < 0) return $"{weight} lb | Pack {carried} lb";
            long excess = (long)carried + weight - limit;
            warning = excess > 0;
            string load = $"{weight} lb | Pack {carried}/{limit} lb";
            return warning ? $"{load} | {excess} lb over" : load;
        }

        private void StoreItem(Entity item)
        {
            _storedSuccessfully = false;
            if (!StorageAccessible()) _statusMessage = StorageRefusal();
            else if (!WorldResourceActions.Carried(PlayerEntity, item, single: false))
                _statusMessage = "That item is no longer available in your pack.";
            else
            {
                string name = item.GetDisplayName();
                // Only mention a newly available offer. Check the real menu on
                // both sides of the transfer without posting anything.
                string service = item.BlueprintName == "SalvagedTimber" ? "Timber"
                    : CompanionCareActions.WorkerMealHealing(item) != null ? "Meal" : null;
                bool checkOffer = service != null && _sourceContainer.GetPart<PackableFixturePart>()?.Kind == CampKinds.Box
                    && !RoadsideActions.CanOffer(PlayerEntity, _sourceContainer, CurrentZone, service);
                var result = InventorySystem.ExecuteCommand(new PutInContainerCommand(_sourceContainer, item), PlayerEntity, CurrentZone);
                _storedSuccessfully = result.Success;
                _statusMessage = result.Success ? $"Stored {name}." : result.ErrorMessage;
                if (result.Success && checkOffer && RoadsideActions.CanOffer(PlayerEntity, _sourceContainer, CurrentZone, service))
                {
                    if (service == "Timber")
                        _statusMessage = UseLedgerView ? _statusMessage + " You can offer two lengths to passing porters."
                            : "Stored timber. Can offer a pair to porters.";
                    else if (UseLedgerView) _statusMessage += " You can offer a roadside meal from this box.";
                    else if (_statusMessage.Length + " Can offer a meal.".Length <= POPUP_W - 2)
                        _statusMessage += " Can offer a meal.";
                }
            }
            RefreshStorageItems();
            Render();
        }

        /// <summary>
        /// Command-first pickup seam. Dispatches to PickupCommand (ground)
        /// or TakeFromContainerCommand (container-loot mode) depending on
        /// whether <see cref="_sourceContainer"/> was set by Open().
        /// </summary>
        private bool TryPickupViaCommand(Entity item, out string errorMessage)
        {
            errorMessage = null;
            if (item == null)
                return false;

            if (!PileRowCurrent(item))
            {
                errorMessage = "This item is no longer available here.";
                return false;
            }
            InventoryCommandResult result;
            if (_sourceContainer != null)
            {
                result = InventorySystem.ExecuteCommand(
                    new TakeFromContainerCommand(_sourceContainer, item),
                    PlayerEntity,
                    CurrentZone);
            }
            else
            {
                result = InventorySystem.ExecuteCommand(
                    new PickupCommand(item, _openedPileCell),
                    PlayerEntity,
                    CurrentZone);
            }

            if (result.Success)
                return true;

            errorMessage = result.ErrorMessage;
            Debug.LogWarning(
                "[Inventory/Refactor] PickupUI command failed. " +
                $"Code={result.ErrorCode}, Message={result.ErrorMessage}");
            return false;
        }

        private void ScrollIntoView()
        {
            int visible = Mathf.Min(RowCount, POPUP_MAX_VISIBLE);
            if (visible <= 0) return;
            _scrollOffset = Mathf.Min(_scrollOffset, RowCount - visible);
            if (_cursorIndex < _scrollOffset)
                _scrollOffset = _cursorIndex;
            else if (_cursorIndex >= _scrollOffset + visible)
                _scrollOffset = _cursorIndex - visible + 1;
        }

        // ===== Rendering =====

        /// <summary>
        /// Compute popup anchor from the fixed centered popup grid.
        /// </summary>
        private void ComputePopupPosition()
        {
            int totalRows = RowCount;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            _popupH = visibleCount + 6 + (HasSecondaryAction ? 1 : 0);
            _worldOriginX = CenteredPopupLayout.GetCenteredOriginX(POPUP_W);
            _worldTopY = CenteredPopupLayout.GetCenteredTopY(_popupH);
        }

        private void Render()
        {
            _selectedRead = SelectedRead();
            // Erase the previous draw FIRST, using the rectangle we recorded
            // when we painted it. Re-computing the popup position below
            // updates _worldOriginX/_worldTopY/_popupH to the NEW values, so
            // clearing after that only wipes the new (smaller) rectangle and
            // leaves stale border/action-bar tiles behind.
            ClearFgRegion();
            ClearBgRegion();
            if (UseLedgerView)
            {
                if (_boxRecipes != null) RenderBoxRecipes();
                else RenderLedger();
                return;
            }

            _ledgerView?.Hide();
            if (Tilemap == null) return;
            ComputePopupPosition();

            int totalRows = RowCount;
            int visibleCount = Mathf.Min(totalRows > 0 ? totalRows : 1, POPUP_MAX_VISIBLE);
            int borderH = visibleCount + 4; // border rows (not including action bar)

            // Back the full owned footprint, including hints and refusal status.
            DrawBgFill(0, 0, POPUP_W, _popupH);

            // Border
            DrawPopupBorder(0, 0, POPUP_W, borderH, visibleCount);

            // Title
            string title = _openedStorage == null
                ? "Pick up (" + totalRows + " item" + (totalRows != 1 ? "s" : "") + ")"
                : _depositing ? "Store from pack" : TruncateStorageTitle(StorageTitle, 25);
            DrawText(2, 1, title, QudColorParser.BrightYellow);

            // Tab hint on right side of title
            string hint = _openedStorage == null ? "[Tab]take all" : _depositing ? "[Left]contents" : "[Right]store";
            DrawText(POPUP_W - 2 - hint.Length, 1, hint, QudColorParser.DarkGray);

            // Content rows
            int contentY = 3;
            if (totalRows == 0)
            {
                DrawText(2, contentY, EmptyText, QudColorParser.DarkGray);
            }
            else
            {
                for (int vi = 0; vi < visibleCount; vi++)
                {
                    int idx = _scrollOffset + vi;
                    if (idx >= totalRows) break;

                    int rowY = contentY + vi;
                    var row = RowAt(idx);
                    if (row.Heading != null)
                    {
                        DrawText(2, rowY, TruncateStorageTitle(row.Heading, POPUP_W - 4), QudColorParser.BrightYellow);
                        continue;
                    }
                    bool selected = (idx == _cursorIndex);
                    var item = _items[row.ItemIndex];

                    if (selected)
                        DrawChar(1, rowY, '>', QudColorParser.White);

                    // Hotkey
                    char hotkey = MenuShortcutMap.Positional(row.ShortcutIndex, closesWithG: true);
                    if (hotkey != '\0')
                    {
                        string hk = hotkey + ")";
                        DrawText(2, rowY, hk,
                            selected ? QudColorParser.White : QudColorParser.Gray);
                    }

                    if (PileRowCurrent(item))
                        InventoryItemIcons.Paint(Tilemap, new Vector3Int(_worldOriginX + 5, _worldTopY - rowY, 0), item);

                    // Item name + stack count
                    string name = ChoiceName(item, includeStackCount: true);

                    int maxNameLen = POPUP_W - 9;
                    if (name.Length > maxNameLen)
                        name = name.Substring(0, maxNameLen - 1) + "~";

                    Color nameColor = selected ? QudColorParser.White : QudColorParser.Gray;
                    DrawText(7, rowY, name, nameColor);
                }

                // Scroll indicators
                if (_scrollOffset > 0)
                    DrawChar(POPUP_W - 2, contentY, '^', QudColorParser.Gray);
                if (_scrollOffset + visibleCount < totalRows)
                    DrawChar(POPUP_W - 2, contentY + visibleCount - 1, 'v', QudColorParser.Gray);
            }

            // Action bar below popup border
            string actions = _depositing ? " [Enter]store [F1]info [Esc/g]close" : " [Enter]take [Tab]all [F1]info [Esc/g]close";
            DrawText(0, borderH, actions, QudColorParser.Gray);

            bool secondary = HasSecondaryAction;
            if (secondary)
                DrawText(1, borderH + 1, (NativeGamepadInput.ShowHints ? "[X] " : "[1] ") + SecondaryLabel, QudColorParser.BrightYellow);

            // An action result takes precedence over the selected load preview.
            string status = StatusLine(out bool warning);
            if (!string.IsNullOrEmpty(status))
            {
                if (status.Length > POPUP_W - 2)
                    status = status.Substring(0, POPUP_W - 2);
                DrawText(1, borderH + 1 + (secondary ? 1 : 0), status, warning ? QudColorParser.BrightRed
                    : _storedSuccessfully ? QudColorParser.BrightGreen : QudColorParser.Gray);
            }

            // Record the full FG footprint we just painted so the NEXT
            // Render/Close can erase it even if _worldOriginX/_worldTopY/
            // _popupH shift when the item count changes.
            _fgDrawn = true;
            _fgDrawnW = POPUP_W;
            _fgDrawnH = _popupH;
            _fgDrawnOriginX = _worldOriginX;
            _fgDrawnTopY = _worldTopY;
        }

        private void RenderLedger()
        {
            int count = RowCount;
            int visible = Mathf.Min(count, POPUP_MAX_VISIBLE);
            int rowsEnd = RowsTop + Mathf.Max(visible, 1) * LedgerRowHeight;
            int counterHeight = count > visible ? LedgerCounterHeight : 0;
            _ledgerView ??= LedgerModalView.Create(transform, "PickupLedger");
            _ledgerView.Begin(PopupCamera, LedgerWidth, rowsEnd + counterHeight + LedgerStatusHeight + LedgerFooterHeight);
            bool controller = NativeGamepadInput.ShowHints;
            string title = _openedStorage != null ? StorageTitle : "Pick up (" + count + " item" + (count == 1 ? "" : "s") + ")";
            string footer = _depositing
                ? controller ? "[A] Store selected   [LT+RT] Info   [B] Close" : "[Enter] Store selected   [F1] Info   [Esc] Close"
                : controller ? "[A] Take   [Y] Take all   [LT+RT] Info   [B] Close" : "[Enter] Take   [Tab] Take all   [F1] Info   [Esc/G] Close";
            if (_openedStorage != null) footer = (_depositing ? "[←] Contents   " : "[→] Store   ") + footer;
            _ledgerView.Card(title, footer);
            if (_openedStorage != null)
            {
                bool empty = StorageAccessible() && _openedStorage.Contents.Count == 0;
                _showCraftWith = CanShowCraftWith();
                string contents = empty ? "←  Contents (empty)" : _depositing ? "←  Contents" : "Contents";
                RenderStorageTab(ContentsTab, contents, !_depositing);
                RenderStorageTab(DepositTab, "→  Store from pack", _depositing);
            }
            if (count == 0)
                _ledgerView.Label(LedgerRowBounds(0), EmptyText, LMuted, 18);

            for (int i = 0; i < visible; i++)
            {
                int index = _scrollOffset + i;
                if (index >= count) break;
                var row = RowAt(index);
                if (row.Heading != null)
                {
                    _ledgerView.Label(LedgerRowBounds(i), row.Heading, LGold, 17, bold: true);
                    continue;
                }
                Entity item = _items[row.ItemIndex];
                bool available = PileRowCurrent(item);
                int units = available ? item.GetPart<StackerPart>()?.StackCount ?? 1 : 0;
                char key = MenuShortcutMap.Positional(row.ShortcutIndex, closesWithG: true);
                var bounds = LedgerRowBounds(i);
                if (_showCraftWith && index == _cursorIndex)
                {
                    bounds.width -= CraftWithButton.width + 4;
                    RenderStorageTab(CraftWithButton, "←  Craft with", true);
                }
                _ledgerView.Row(bounds, ChoiceName(item, includeStackCount: false), index == _cursorIndex,
                    key == '\0' ? null : key.ToString(), units > 1 ? "×" + units : null, icon: available ? InventoryItemIcons.For(item) : null);
            }

            if (counterHeight > 0)
            {
                var last = RowAt(_scrollOffset + visible - 1);
                int end = last.ShortcutIndex + (last.ItemIndex < 0 ? 0 : 1);
                _ledgerView.Label(new Rect(LedgerInset, rowsEnd, LedgerWidth - 2 * LedgerInset, counterHeight),
                    $"{RowAt(_scrollOffset).ShortcutIndex + 1}–{end} of {_items.Count}", LMuted, 16, TextAnchor.MiddleRight);
            }
            string status = StatusLine(out bool warning);
            bool secondary = HasSecondaryAction;
            if (!string.IsNullOrEmpty(status))
                _ledgerView.Label(new Rect(LedgerInset, rowsEnd + counterHeight,
                        LedgerWidth - 2 * LedgerInset - (secondary ? 160 : 0), LedgerStatusHeight),
                    status, warning ? LRed : _storedSuccessfully ? LGreen : LMuted, 18, wrap: true);
            if (secondary)
                RenderStorageTab(SecondaryButton, SecondaryLabel + (controller ? " [X]" : " [1]"), active: false);
            _ledgerView.End();
        }

        private void RenderStorageTab(Rect bounds, string title, bool active)
        {
            _ledgerView.Frame(bounds, active ? LGold : LBorder, LPanel);
            _ledgerView.Label(bounds, title, active ? LGold : LInk, 17, TextAnchor.MiddleCenter);
        }

        private Rect LedgerRowBounds(int row)
            => new Rect(LedgerInset, RowsTop + row * LedgerRowHeight, LedgerWidth - 2 * LedgerInset, LedgerRowHeight);

        private string EmptyText => _openedStorage != null && !StorageAccessible() ? "Contents unavailable."
            : _depositing ? "No items to store." : "This container is empty.";

        private static string TruncateStorageTitle(string title, int width)
            => title.Length > width ? title.Substring(0, width - 1) + "~" : title;

        private int GetLedgerRow(Vector2 screen)
        {
            if (_ledgerView == null || !_ledgerView.TryPoint(screen, out var point)) return -1;
            int row = Mathf.FloorToInt((point.y - RowsTop) / LedgerRowHeight);
            int index = _scrollOffset + row;
            return row >= 0 && row < POPUP_MAX_VISIBLE && index < RowCount && LedgerRowBounds(row).Contains(point) ? index : -1;
        }

        // ===== Mouse =====

        private static Vector2 ReadLedgerPointer(out bool clicked)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.enabled)
            {
                clicked = mouse.leftButton.wasPressedThisFrame;
                return mouse.position.ReadValue();
            }

            clicked = Input.GetMouseButtonDown(0);
            return Input.mousePosition;
        }

        private int GetRowAtMouse()
        {
            if (!CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap, Input.mousePosition, out int gridX, out int gridY))
                return -1;

            int gx = gridX - _worldOriginX;
            int gy = _worldTopY - gridY;

            int totalRows = RowCount;
            int visibleCount = Mathf.Min(totalRows, POPUP_MAX_VISIBLE);
            int contentY = 3;

            if (gx > 0 && gx < POPUP_W - 1
                && gy >= contentY && gy < contentY + visibleCount)
            {
                int vi = gy - contentY;
                int rowIdx = _scrollOffset + vi;
                if (rowIdx < totalRows)
                    return rowIdx;
            }
            return -1;
        }

        // ===== Drawing Helpers =====
        // All coordinates are in popup-local grid space:
        //   (0,0) = top-left of popup, X increases right, Y increases down.
        // Internally converted to world tile positions via _worldOriginX / _worldTopY.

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

        /// <summary>
        /// Erase the FG tiles painted by the previous Render() call, using
        /// the origin/size we recorded at that time — NOT the current
        /// _worldOriginX/_worldTopY/_popupH, which have been reassigned to
        /// the new popup's dimensions by ComputePopupPosition.
        /// </summary>
        private void ClearFgRegion()
        {
            if (!_fgDrawn || Tilemap == null) return;

            for (int dy = 0; dy < _fgDrawnH; dy++)
            {
                for (int dx = 0; dx < _fgDrawnW; dx++)
                {
                    int wx = _fgDrawnOriginX + dx;
                    int wy = _fgDrawnTopY - dy;
                    Tilemap.SetTile(new Vector3Int(wx, wy, 0), null);
                }
            }

            _fgDrawn = false;
        }

        private void DrawPopupBorder(int x, int y, int w, int h, int contentRows)
        {
            // Top border
            DrawChar(x, y, CP437TilesetGenerator.BoxTopLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, y, CP437TilesetGenerator.BoxTopRight, QudColorParser.Gray);

            // Title row sides
            DrawChar(x, y + 1, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
            DrawChar(x + w - 1, y + 1, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);

            // Separator under title
            DrawChar(x, y + 2, CP437TilesetGenerator.BoxTeeLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, y + 2, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, y + 2, CP437TilesetGenerator.BoxTeeRight, QudColorParser.Gray);

            // Content row sides
            for (int r = 0; r < contentRows; r++)
            {
                DrawChar(x, y + 3 + r, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
                DrawChar(x + w - 1, y + 3 + r, CP437TilesetGenerator.BoxVertical, QudColorParser.Gray);
            }

            // Bottom border
            int botY = y + 3 + contentRows;
            DrawChar(x, botY, CP437TilesetGenerator.BoxBottomLeft, QudColorParser.Gray);
            for (int i = 1; i < w - 1; i++)
                DrawChar(x + i, botY, CP437TilesetGenerator.BoxHorizontal, QudColorParser.Gray);
            DrawChar(x + w - 1, botY, CP437TilesetGenerator.BoxBottomRight, QudColorParser.Gray);
        }

        /// <summary>
        /// Draw a character at popup grid coordinates.
        /// Converts to world tile position before setting the tile.
        /// </summary>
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

        /// <summary>
        /// Draw text at popup grid coordinates.
        /// </summary>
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

using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class PickupUI
    {
        private bool _craftedAtBox, _showCraftWith;
        internal bool TurnPending => _pickedUpAny || _craftedAtBox;

        private CampBoxWork.Ingredient _boxSource;
        private List<InventoryAction> _boxRecipes;
        private readonly Dictionary<string, InventoryAction> _boxOffers = new();
        private int _productIndex, _destinationIndex;
        private string _boxRefusal;

        private Rect CraftWithButton => new Rect(LedgerWidth - LedgerInset - 145,
            RowsTop + (_cursorIndex - _scrollOffset) * LedgerRowHeight, 145, LedgerRowHeight);

        private Entity BoxItem()
        {
            if (!_isOpen || _depositing || _openedStorage == null || _cursorIndex < 0
                || _cursorIndex >= RowCount || !StorageAccessible()) return null;
            int index = RowAt(_cursorIndex).ItemIndex;
            return index >= 0 && index < _items.Count ? _items[index] : null;
        }

        private MaterialProcessStock BoxStock(Entity item)
        {
            if (item == null || ForgePart.Factory == null || MaterialProcessService.IsProtected(_sourceContainer)) return null;
            var stock = MaterialProcessStock.Resolve(PlayerEntity, _sourceContainer, CurrentZone);
            return stock != null && stock.ToolBoxAccessible() && stock.Contains(item) && stock.Available(item)
                && InventoryDecisionDetails.CanInspectLoot(PlayerEntity, CurrentZone, item, _sourceContainer) ? stock : null;
        }

        private bool SourceCurrent()
        {
            var item = BoxItem();
            return item != null && _boxSource.Current(item, PlayerEntity, CurrentZone)
                && InventoryDecisionDetails.CanInspectLoot(PlayerEntity, CurrentZone, item, _sourceContainer);
        }

        private bool CanShowCraftWith()
        {
            var item = BoxItem();
            return BoxStock(item) != null && PackRecipeRequirements.ForIngredient(ForgePart.Factory, PlayerEntity, item).Any();
        }

        private bool OpenBoxRecipes()
        {
            var item = BoxItem();
            var stock = BoxStock(item);
            if (stock == null) return false;
            var rows = PackRecipeRequirements.ForIngredient(ForgePart.Factory, PlayerEntity, item)
                .GroupBy(row => row.RecipeId).Select(group => group.First()).ToList();
            if (rows.Count == 0) return false;

            ClearBoxRecipes();
            _boxSource = new CampBoxWork.Ingredient(stock, PlayerEntity, CurrentZone, item);
            foreach (var row in rows)
                _boxOffers[row.RecipeId] = _boxSource.Offer(row.RecipeId);
            _boxRecipes = rows.OrderByDescending(row => _boxOffers[row.RecipeId] is { IsDisabled: false })
                .ThenBy(row => row.RecipeTitle, StringComparer.OrdinalIgnoreCase).ToList();
            SelectBoxRecipe(0);
            return true;
        }

        private void ClearBoxRecipes()
        {
            _boxRecipes = null;
            _boxSource = null;
            _boxOffers.Clear();
            _boxRefusal = null;
            _showCraftWith = false;
        }

        private void BackFromBoxRecipes()
        {
            ClearBoxRecipes();
            _lastLedgerPointer = UseLedgerView ? ReadLedgerPointer(out _) : default;
            Render();
        }

        private void SelectBoxRecipe(int index)
        {
            _productIndex = Mathf.Clamp(index, 0, _boxRecipes.Count - 1);
            _destinationIndex = 0;
            _boxRefusal = null;
            Render();
        }

        private InventoryAction Product => _boxRecipes[_productIndex];
        private IReadOnlyList<(string Label, InventoryAction Action)> Destinations => _boxOffers[Product.RecipeId]?.WorldMenuOptions;
        private InventoryAction BoxChoice => Destinations?[_destinationIndex].Action;

        private void ChangeBoxDestination(int delta)
        {
            if (Destinations == null) return;
            _destinationIndex = (_destinationIndex + delta + Destinations.Count) % Destinations.Count;
            _boxRefusal = null;
            Render();
        }

        private const string BoxChanged = "The supplies or worksite changed. Go back and check the box.";
        private const string PendingTake = "Close the box to finish taking items first.";

        private string BoxRecipeDetails()
        {
            if (!SourceCurrent()) return BoxChanged;
            if (_boxRefusal != null) return _boxRefusal;
            if (_pickedUpAny) return PendingTake;
            var action = BoxChoice;
            var needs = PackRecipeRequirements.Read(ForgePart.Factory, PlayerEntity, Product, null);
            string tools = needs.Tools.Count == 0 ? "" : string.Join(", ", needs.Tools) + "\n";
            if (action != null && !action.IsDisabled) return tools + action.Hint;
            string parts = string.Join(", ", needs.Ingredients.Select(i => $"{i.Need} {i.Name}"));
            var definition = MaterialProcessRegistry.Get(Product.RecipeId);
            string advice = action?.DisabledReason ?? (definition != null && MaterialProcessPlan.SingleStoredTool(ForgePart.Factory, definition)
                ? "Keep all parts in this box and stand beside a working bench or forge."
                : "Take the ingredients into your pack to use this recipe.");
            return tools + (parts.Length == 0 ? "" : "Needs " + parts + ".\n") + advice;
        }

        private void ConfirmBoxRecipe(KeyCode key)
        {
            if (!_isOpen || _boxRecipes == null) return;
            if (_pickedUpAny) _boxRefusal = PendingTake;
            else if (!SourceCurrent()) _boxRefusal = BoxChanged;
            else if (BoxChoice is { IsDisabled: false } choice)
            {
                if (_boxSource.Make(choice))
                {
                    _craftedAtBox = true;
                    ClosingActivationKey = key;
                    Close();
                    return;
                }
                _boxRefusal = BoxChanged;
            }
            Render();
        }

        private int ProductRows => Mathf.Min(_boxRecipes.Count, 10);
        private int FirstProduct => Mathf.Clamp(_productIndex - ProductRows / 2, 0, _boxRecipes.Count - ProductRows);
        private Rect ProductRow(int row) => new Rect(LedgerInset, LedgerRowsTop + row * 30, LedgerWidth - 2 * LedgerInset, 30);
        private float ProductBottom => ProductRow(ProductRows).y + 8;
        // Leave the recipe counter visible even with a box on every side.
        private Rect DestinationButton(int i)
        {
            float stride = Mathf.Min(154f, (LedgerWidth - 180 - 144) / (float)Destinations.Count);
            return new Rect(144 + stride * i, ProductBottom, stride - 6, 30);
        }
        private Rect PreviousDestination => new Rect(144, ProductBottom, 46, 30);
        private Rect NextDestination => new Rect(LedgerWidth - 232, ProductBottom, 46, 30);
        private Rect MakeButton => new Rect(LedgerWidth - LedgerInset - 132, ProductBottom + 134, 132, 32);
        private Rect BackButton => new Rect(LedgerInset, MakeButton.y, 118, 32);

        private void RenderBoxRecipes()
        {
            _ledgerView ??= LedgerModalView.Create(transform, "PickupLedger");
            _ledgerView.Begin(PopupCamera, LedgerWidth, (int)MakeButton.yMax + 12 + LedgerFooterHeight);
            var item = BoxItem();
            bool current = SourceCurrent();
            if (!current) _boxRefusal = BoxChanged;
            bool ready = current && !_pickedUpAny && BoxChoice is { IsDisabled: false } && _boxRefusal == null;
            string footer = NativeGamepadInput.IsConnected ? "[B] Back" : "[Esc] Back";
            if (ready) footer = (NativeGamepadInput.IsConnected ? "[A] Make    " : "[Enter] Make    ") + footer;
            if (current && Destinations != null) footer = "← → Destination    " + footer;
            _ledgerView.Card(current ? "Craft with " + StorageLabels.ChoiceName(item, false) : "Craft with", footer);
            if (current)
            {
                for (int i = 0; i < ProductRows; i++)
                {
                    int index = FirstProduct + i;
                    var row = _boxRecipes[index];
                    bool offered = !_pickedUpAny && _boxOffers[row.RecipeId] is { IsDisabled: false };
                    _ledgerView.Row(ProductRow(i), row.RecipeTitle, index == _productIndex, aside: offered ? "At box" : "Preview");
                }
                if (Destinations != null)
                {
                    _ledgerView.Label(new Rect(LedgerInset, ProductBottom, 114, 30), "Send to", LMuted, 17);
                    if (Destinations.Count <= 3)
                    {
                        for (int i = 0; i < Destinations.Count; i++)
                            RenderStorageTab(DestinationButton(i), Destinations[i].Label, i == _destinationIndex);
                    }
                    else
                    {
                        RenderStorageTab(PreviousDestination, "‹", false);
                        RenderStorageTab(NextDestination, "›", false);
                        var name = Destinations[_destinationIndex].Label;
                        RenderStorageTab(new Rect(196, ProductBottom, NextDestination.x - 202, 30),
                            $"{name}   {_destinationIndex + 1} / {Destinations.Count}", true);
                    }
                }
                if (ProductRows < _boxRecipes.Count)
                    _ledgerView.Label(new Rect(LedgerWidth - 180, ProductBottom, 156, 30),
                        $"{_productIndex + 1} of {_boxRecipes.Count}", LMuted, 16, TextAnchor.MiddleRight);
            }
            _ledgerView.Label(new Rect(LedgerInset, ProductBottom + 34, LedgerWidth - 2 * LedgerInset, 96),
                BoxRecipeDetails(), ready ? LInk : current && BoxChoice == null ? LMuted : LRed, 17, wrap: true);
            RenderStorageTab(BackButton, "Back", false);
            if (ready) RenderStorageTab(MakeButton, "Make", true);
            _ledgerView.End();
        }

        private void HandleBoxRecipes()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape) || InputHelper.GetKeyDown(KeyCode.G)) { BackFromBoxRecipes(); return; }
            var pointer = ReadLedgerPointer(out bool clicked);
            Vector2 point = default;
            bool pressed = clicked && _ledgerView.TryPoint(pointer, out point);
            if (pressed && BackButton.Contains(point)) { BackFromBoxRecipes(); return; }
            // The pickup modal pauses play. Validate on a decision or redraw,
            // without walking all the stock in the zone every idle frame.
            if (_boxRefusal == BoxChanged) return;
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K)) { SelectBoxRecipe(_productIndex - 1); return; }
            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J)) { SelectBoxRecipe(_productIndex + 1); return; }
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) { ChangeBoxDestination(-1); return; }
            if (InputHelper.GetKeyDown(KeyCode.RightArrow)) { ChangeBoxDestination(1); return; }
            if (InputHelper.GetKeyDown(KeyCode.Return)) { ConfirmBoxRecipe(KeyCode.Return); return; }
            if (InputHelper.GetKeyDown(KeyCode.Space)) { ConfirmBoxRecipe(KeyCode.Space); return; }
            if (!pressed) return;
            if (MakeButton.Contains(point)) { ConfirmBoxRecipe(KeyCode.Mouse0); return; }
            for (int i = 0; i < ProductRows; i++)
                if (ProductRow(i).Contains(point)) { SelectBoxRecipe(FirstProduct + i); return; }
            if (Destinations == null) return;
            if (Destinations.Count > 3)
            {
                if (PreviousDestination.Contains(point)) ChangeBoxDestination(-1);
                if (NextDestination.Contains(point)) ChangeBoxDestination(1);
                return;
            }
            for (int i = 0; i < Destinations.Count; i++)
                if (DestinationButton(i).Contains(point)) { ChangeBoxDestination(i - _destinationIndex); return; }
        }
    }
}

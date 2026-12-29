from pathlib import Path
base=Path('Assets/Scripts')
ui=base/'Presentation/UI'
inv=base/'Gameplay/Inventory'
def edit(p,old,new):
 t=p.read_text()
 assert t.count(old)==1,(p,old[:100])
 p.write_text(t.replace(old,new))
p=inv/'InventoryPart.cs'
edit(p, 'internal bool AddStorageWithdrawal(Entity item) => AddObjectCore(item, true, out _);','internal bool AddStorageWithdrawal(Entity item, out Entity recipient) => AddObjectCore(item, true, out recipient);')
p=inv/'CarriedStorage.cs'
edit(p,'=> Move(actor, vessel, item, zone, true, out failure);','=> Move(actor, vessel, item, zone, true, out _, out failure);')
edit(p,'=> Move(actor, vessel, item, zone, false, out failure);','''=> Move(actor, vessel, item, zone, false, out _, out failure);

        // A withdrawal can finish in an existing stack. Only report a recipient after commit.
        internal static bool TryWithdraw(Entity actor, Entity vessel, Entity item, Zone zone,
            out Entity recipient, out string failure)
            => Move(actor, vessel, item, zone, false, out recipient, out failure);''')
edit(p,'''static bool Move(Entity actor, Entity vessel, Entity item, Zone zone, bool depositing, out string failure)
        {
            var result = InventorySystem.ExecuteCommand(new StorageTransfer(vessel, item, depositing), actor, zone);''','''static bool Move(Entity actor, Entity vessel, Entity item, Zone zone, bool depositing,
            out Entity recipient, out string failure)
        {
            var command = new StorageTransfer(vessel, item, depositing);
            var result = InventorySystem.ExecuteCommand(command, actor, zone);
            recipient = result.Success ? command.Recipient : null;''')
edit(p,'            readonly bool depositing;', '''            readonly bool depositing;
            internal Entity Recipient;''')
edit(p,'pack.AddStorageWithdrawal(item)','pack.AddStorageWithdrawal(item, out Recipient)')
for f in ['InventoryUI.cs','InventoryUI.Crafting.cs']:
 p=ui/f
 p.write_text(p.read_text().replace('_craftWithItem = null;', 'ClearIngredientFocus();'))
p=ui/'InventoryUI.CarriedStorage.cs'
edit(p,'using System.Collections.Generic;', 'using System.Collections.Generic;\nusing System.Linq;')
edit(p,'                    () => UseStoredItemAction(actor, zone, row, label: false));','''                    () => UseStoredItemAction(actor, zone, row, label: false));
                if (credit == 0 && AllowedCraftMaterial(item) && IngredientRecipes(item).Any())
                {
                    var preview = new StoredIngredient(actor, zone, row);
                    if (preview.Current(this))
                        AddLedgerCommand("Craft with", () => BeginCraftWith(item, preview), item,
                            "Browse recipes without moving anything.");
                }''')
edit(p,'        void UseStoredConsumable(','''        // Browsing a stored ingredient grants no right to spend another
        // stack. A separate, explicit Take returns the real pack recipient.
        sealed class StoredIngredient
        {
            readonly DisplayRow row;
            readonly Entity actor;
            readonly Zone zone;
            readonly string input, holder;
            internal Entity Item => row.Item.Item;
            internal Entity Vessel => row.StorageOwner;
            internal int Count => row.Item.StackCount;
            internal string Description => input + " in " + holder;

            internal StoredIngredient(Entity actor, Zone zone, DisplayRow row)
            {
                this.row = row;
                this.actor = actor;
                this.zone = zone;
                input = StorageLabels.ChoiceName(Item);
                holder = StorageLabels.ChoiceName(Vessel);
            }

            internal bool Current(InventoryUI ui)
                => actor == ui.PlayerEntity && zone == ui.CurrentZone && ui.CurrentStorageChild(row)
                && (Item.GetPart<StackerPart>()?.StackCount ?? 1) == Count
                && AllowedCraftMaterial(Item) && !Vessel.HasTag("Owned") && !Vessel.HasTag("NoTake")
                && !Vessel.Properties.ContainsKey("Owner") && !Vessel.Properties.ContainsKey("OwnerID")
                && !Vessel.HasPart<RentalPart>() && !Vessel.HasTag("Rentable")
                && !LocalPorterReservationPart.Blocks(Vessel) && !MaterialProcessService.IsProtected(Vessel)
                && CarriedStorage.CanWithdraw(actor, Vessel, Item, zone, out _)
                && input == StorageLabels.ChoiceName(Item) && holder == StorageLabels.ChoiceName(Vessel);
        }

        void UseStoredConsumable(''')
p=ui/'InventoryUI.PackRecipes.cs'
edit(p,'        private Entity _craftWithOutput;', '''        private Entity _craftWithOutput;
        private StoredIngredient _storedCraft;

        private void ClearIngredientFocus()
        {
            _craftWithItem = _craftWithOutput = null;
            _storedCraft = null;
        }
''')
edit(p,'&& PlayerEntity.GetPart<InventoryPart>().CanConsumeOne(item) && LooseStock.IsFree(item)','''&& PlayerEntity.GetPart<InventoryPart>().CanConsumeOne(item) && AllowedCraftMaterial(item);

        private static bool AllowedCraftMaterial(Entity item) => LooseStock.IsFree(item)''')
edit(p,'''private void BeginCraftWith(Entity item)
        {
            _itemActionPopup = null;
            if (!CanCraftWith(item)) { Rebuild(); Render(); return; }
            _craftWithItem = item;''','''private void BeginCraftWith(Entity item, StoredIngredient stored = null)
        {
            _itemActionPopup = null;
            if (!(stored?.Current(this) ?? CanCraftWith(item)))
            {
                SetActionFailure("Those supplies changed. Choose the item again.");
                Rebuild();
                Render();
                return;
            }
            _storedCraft = stored;
            _craftWithItem = item;''')
edit(p,'''            _craftWithItem = null;
            _panel = PANEL_INVENTORY;
            ClearActionStatus();
            var output = _craftWithOutput;
            _craftWithOutput = null;''','''            var output = _craftWithOutput;
            ClearIngredientFocus();
            _panel = PANEL_INVENTORY;
            ClearActionStatus();''')
edit(p,'            if (focused && !CanCraftWith(_craftWithItem)) return;', '            if (focused && !(_storedCraft?.Current(this) ?? CanCraftWith(_craftWithItem))) return;')
edit(p,'''            foreach (var group in _state.Categories)
            foreach (var item in group.Items)''','''            // In storage only show references, even when a matching loose
            // stack is already in the pack.
            foreach (var group in _state.Categories)
            foreach (var item in group.Items)''')
edit(p, '                if (item.Actions == null) continue;', '                if (_storedCraft != null || item.Actions == null) continue;')
edit(p,'if (_craftWithItem == null || row.RecipeAction?.RecipeId is not string id)', 'if (_storedCraft != null || _craftWithItem == null || row.RecipeAction?.RecipeId is not string id)')
edit(p, 'private string PackRecipeCommitLabel => IngredientPicker == CraftingMode.Forge', '''private string PackRecipeCommitLabel => _storedCraft != null ? $"Take {_storedCraft.Count} to pack and review"
            : IngredientPicker == CraftingMode.Forge''')
edit(p, '            return SelectedPackRecipe.Text + "\\n\\n" + tools + ingredients + nearby','''            string stored = _storedCraft == null ? "" : "Stored here\\n" + _storedCraft.Description + "\\n\\n";
            return SelectedPackRecipe.Text + "\\n\\n" + stored + tools + ingredients + nearby''')
edit(p, 'if (nearby && action.DisabledCode == "recipe-reference")', 'if ((_storedCraft != null || nearby) && action.DisabledCode == "recipe-reference")')
edit(p, '        private void ExecutePackRecipe(KeyCode activationKey)', '''        private void TakeIngredientForReview(string recipeId)
        {
            var source = _storedCraft;
            string reason = "That storage selection changed. Choose the item again.";
            if (!source.Current(this) || !CarriedStorage.TryWithdraw(PlayerEntity, source.Vessel, source.Item,
                CurrentZone, out var recipient, out reason))
            {
                ReturnFromCraftWith();
                SetActionFailure(reason);
                Render();
                return;
            }

            // The pack search might still name the container. Let Back
            // select the transferred stack even when it merged on arrival.
            _inventoryQuery = _inventoryCategory = "";
            _searchReturnItem = _categoryReturnItem = null;
            ClearIngredientFocus();
            if (!CanCraftWith(recipient))
            {
                _panel = PANEL_INVENTORY;
                RebuildSelecting(recipient);
                SetActionFailure("Moved to your pack. This stack cannot be used right now.");
            }
            else
            {
                BeginCraftWith(recipient);
                int index = _craftRows.FindIndex(r => r.RecipeAction?.RecipeId == recipeId);
                if (index >= 0) _craftCursorIndex = index;
                ClampCraftCursor();
                SetActionSuccess("In your pack. Review the recipe before making it.");
            }
            Render();
        }

        private void ExecutePackRecipe(KeyCode activationKey)''')
edit(p, '            if (ToggleSelectedRecipeSection()) return;', '''            if (ToggleSelectedRecipeSection()) return;
            if (_storedCraft != null && SelectedPackRecipe.RecipeAction?.RecipeId is string id)
            {
                TakeIngredientForReview(id);
                return;
            }''')
p=ui/'InventoryUI.LedgerModes.cs'
edit(p, 'readyNow ? "Available" : IngredientPickerFor(row)', '_storedCraft != null ? "Stored" : readyNow ? "Available" : IngredientPickerFor(row)')
edit(p, 'false, PackRecipeReady || PackRecipeAtBox || IngredientPicker.HasValue);', 'false, _storedCraft != null || PackRecipeReady || PackRecipeAtBox || IngredientPicker.HasValue);')
edit(p, '            float y = 243;', '''            float y = 243;
            if (_storedCraft != null)
            {
                LLabel(new Rect(left, y, right - left, 20), "STORED INGREDIENT", LGold, 18);
                LSecondaryText(new Rect(left, y + 22, right - left, 40), _storedCraft.Description, LInk, 17);
                y += 69;
            }''')
edit(p, '            if (requirements.Nearby.Count > 0)', '            if (requirements.Nearby.Count > 0 && y + 127 <= bottom)')
p=ui/'InventoryUI.LedgerPopups.cs'
edit(p, 'if (recipes) AddLedgerCommand("Make selected recipe",', 'if (recipes) AddLedgerCommand(_craftWithItem != null ? PackRecipeCommitLabel : "Make selected recipe",')

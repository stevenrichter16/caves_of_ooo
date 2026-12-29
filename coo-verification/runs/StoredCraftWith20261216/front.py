exec(open(__file__.replace("front.py","edit.py")).read().split("s=g/'Stations")[0])
i=u/'InventoryUI.cs'
sub(i,'            _openRecipeSections.Clear();','''            _craftWithItem = null;
            _openRecipeSections.Clear();''')
sub(i,'            if (_panel != PANEL_TOOLS && InputHelper.GetKeyDown(KeyCode.Escape)', '''            if (_craftWithItem != null && InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ReturnFromCraftWith();
                return true;
            }
            if (_panel != PANEL_TOOLS && InputHelper.GetKeyDown(KeyCode.Escape)''')
sub(i,'            // Add item-specific actions from the event system.', '''            if (CanCraftWith(item) && (itemDisplay.Actions?.Any(a => a.RecipeCategory != PackRecipeCategory.None) == true
                || IngredientRecipes(item).Any()))
                actions.Add(new ItemAction { Label = "Craft with", Command = "craft_with",
                    Hint = "See what this can make, including work that needs a station." });

            // Add item-specific actions from the event system.''')
sub(i,'                case "equip_auto":\n                    if (_itemActionPopup.AutomaticPlacement', '''                case "craft_with":
                    BeginCraftWith(item);
                    return;
                case "equip_auto":
                    if (_itemActionPopup.AutomaticPlacement''')
sub(i,'''            if (!_isOpen) return;
            using (PerformanceMarkers.Ui.InventoryRender.Auto())''','''            if (!_isOpen) return;
            if (_craftWithItem != null && _panel != PANEL_CRAFTING)
            {
                _craftWithItem = null;
                BuildCraftingRows();
            }
            using (PerformanceMarkers.Ui.InventoryRender.Auto())''')
sub(u/'InventoryUI.Crafting.cs', '''        private void SwitchCraftingMode(CraftingMode mode)
        {''','''        private void SwitchCraftingMode(CraftingMode mode)
        {
            _craftWithItem = null;''')
p=u/'InventoryUI.PackRecipes.cs'
sub(p,'        private void BuildPackRecipeRows()', '''        private Entity _craftWithItem;
        private readonly HashSet<PackRecipeCategory> _ingredientSections = new();
        private HashSet<PackRecipeCategory> RecipeSections => _craftWithItem == null ? _openRecipeSections : _ingredientSections;

        private bool CanCraftWith(Entity item) => item != null && PlayerEntity != null
            && WorldResourceActions.Carried(PlayerEntity, item, single: false)
            && PlayerEntity.GetPart<InventoryPart>().CanConsumeOne(item) && LooseStock.IsFree(item)
            && !item.HasPart<RentalPart>() && !item.HasTag("Rentable")
            && item.GetPart<ReserveYieldPart>()?.Released != false && !CraftingMarkPart.IsMarked(item);

        private IEnumerable<InventoryAction> IngredientRecipes(Entity item) =>
            PackRecipeCatalog.Build(EntityFactory).Actions.Where(reference =>
                PackRecipeRequirements.UsesIngredient(EntityFactory, PlayerEntity, reference, item));

        private void BeginCraftWith(Entity item)
        {
            _itemActionPopup = null;
            if (!CanCraftWith(item)) { Rebuild(); Render(); return; }
            _craftWithItem = item;
            _ingredientSections.UnionWith((PackRecipeCategory[])Enum.GetValues(typeof(PackRecipeCategory)));
            _panel = PANEL_CRAFTING;
            _craftingMode = CraftingMode.Recipes;
            _craftCursorIndex = _craftScrollOffset = 0;
            ClearActionStatus();
            Rebuild();
            _craftCursorIndex = Math.Max(0, _craftRows.FindIndex(row => row.RecipeAction != null));
            ClampCraftCursor();
            Render();
        }

        private void ReturnFromCraftWith()
        {
            var input = _craftWithItem;
            _craftWithItem = null;
            _panel = PANEL_INVENTORY;
            ClearActionStatus();
            RebuildSelecting(input);
            Render();
        }

        private bool UsesFocus(Entity owner, InventoryAction action)
        {
            if (!CanCraftWith(owner)) return false;
            if (action.RecipePartner != null && !CanCraftWith(action.RecipePartner)) return false;
            if (action.Name == "LoadSpringTrap" && !action.IsDisabled
                && SpringTrapKitPart.FindCarried(PlayerEntity.GetPart<InventoryPart>(), PlayerEntity,
                    action.RecipePartner?.BlueprintName) != action.RecipePartner) return false;
            return owner == _craftWithItem || action.RecipePartner == _craftWithItem
                || MaterialProcessActions.UsesExtra(owner, action.Command, _craftWithItem);
        }

        // The ordinary Cook action chooses the first fire. Bind an ingredient
        // recipe to a legal neighbor, even if another fire is underfoot.
        private InventoryAction BesideFire(InventoryAction action)
        {
            if (action.IsDisabled || !action.RecipeId.StartsWith("cook:", StringComparison.Ordinal)) return action;
            var fire = CookingService.StationsBeside(PlayerEntity, CurrentZone).FirstOrDefault(station =>
                SpatialQuery.Distance(CurrentZone, PlayerEntity, station) == 1
                && (action.Command == "Cook" ? station.HasPart<CampfirePart>()
                    : action.Command == CookingService.CookAt(CurrentZone, station)));
            return fire == null ? action.ForRecipeView(null, "Stand beside a usable fire or oven, one tile away.")
                : action.ForRecipeView(CookingService.CookAt(CurrentZone, fire));
        }

        private void BuildPackRecipeRows()''')
sub(p,'            bool Knows(InventoryAction action) => knowledge == null || knowledge.Knows(action.RecipeId);','''            bool focused = _craftWithItem != null;
            if (focused && !CanCraftWith(_craftWithItem)) return;
            bool Knows(InventoryAction action) => focused || knowledge == null || knowledge.Knows(action.RecipeId);''')
sub(p,'                foreach (var action in item.Actions)\n                {','''                foreach (var original in item.Actions)
                {
                    var action = original;
                    if (focused && item.Item == _craftWithItem && SaltCuring.IsSaltCommand(original.Command))
                        action = original.ForRecipeView(original.Command).AsRecipe(PackRecipeCategory.Food,
                            MaterialProcessActions.Label(EntityFactory, SaltCuring.Product), instructions: original.Hint,
                            recipeId: SaltCuring.Recipe).WithRecipeVariant(original.Display);''')
sub(p,'                    represented.Add(action.RecipeId);','''                    if (focused)
                    {
                        if (!UsesFocus(item.Item, action)) continue;
                        action = BesideFire(action);
                    }
                    represented.Add(action.RecipeId);''')
sub(p,'            if (knowledge != null && (knowledge.KnowsAll || knowledge.KnownIds.Length > 0))','            if (focused || knowledge != null && (knowledge.KnowsAll || knowledge.KnownIds.Length > 0))')
sub(p,'                foreach (var reference in PackRecipeCatalog.Build(EntityFactory).Actions)','''                var references = focused ? IngredientRecipes(_craftWithItem) : PackRecipeCatalog.Build(EntityFactory).Actions;
                foreach (var reference in references)''')
for method in ('Add','Contains','Remove'):
 sub(p,'_openRecipeSections.'+method, 'RecipeSections.'+method,10)
sub(p,'        private string PackRecipeCommitLabel => SelectedPackRecipe.RecipeAction?', '''        private bool PackRecipeAtBox => !PackRecipeReady && _boxRecipes.Contains(SelectedPackRecipe.RecipeAction?.RecipeId);
        private string PackRecipeCommitLabel => PackRecipeAtBox ? "Show directions"
            : SelectedPackRecipe.RecipeAction?''')
sub(p,'''            var action = ItemAction.FromInventoryAction(row.RecipeAction);
            if (action.IsDisabled''','''            var action = ItemAction.FromInventoryAction(row.RecipeAction);
            if (_craftWithItem != null && !action.IsDisabled)
            {
                if (!CanCraftWith(_craftWithItem) || !UsesFocus(row.Item, row.RecipeAction))
                    action.DisabledReason = "Those supplies changed. Choose the item again.";
                else if (BesideFire(row.RecipeAction).IsDisabled)
                    action.DisabledReason = "Stand beside the selected fire or oven, one tile away.";
            }
            if (action.IsDisabled''')
sub(p,'            var previous = SelectedPackRecipe;','''            if (_craftWithItem != null && !CanCraftWith(_craftWithItem))
            {
                ReturnFromCraftWith();
                return;
            }
            var previous = SelectedPackRecipe;''')
l=u/'InventoryUI.LedgerModes.cs'
sub(l,'            string recipeHeading = PlayerEntity?', '''            string recipeHeading = _craftWithItem != null
                ? "CRAFT WITH   " + Truncate(StorageLabels.ChoiceName(_craftWithItem), 33)
                : PlayerEntity?''')
sub(l,'LedgerHitKind.CraftCommit, 0, false, PackRecipeReady);','LedgerHitKind.CraftCommit, 0, false, PackRecipeReady || PackRecipeAtBox);')
l=u/'InventoryUI.LedgerView.cs'
sub(l,'string summary = DensePack ?', 'string summary = DensePack || _panel == PANEL_CRAFTING && hard >= 0 ?')
sub(l,'? "Arrows: browse   Enter: make   F/B/P: subtab   Tab: next panel   F1: details   Esc: close"', '''? "Arrows: browse   Enter: " + (PackRecipeAtBox ? "directions" : "select")
                    + "   F/B/P: subtab   Tab: next panel   F1: details   Esc: " + (_craftWithItem == null ? "close" : "back")''')

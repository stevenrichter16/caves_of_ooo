exec(open(__file__.replace('result.py','edit.py')).read().split("s=g/'Stations")[0])
p=u/'InventoryUI.PackRecipes.cs'
sub(p, '        private Entity _craftWithItem;', '''        private Entity _craftWithItem;
        private Entity _craftWithOutput;''')
sub(p, '            _craftWithItem = item;', '''            _craftWithItem = item;
            _craftWithOutput = null;''')
sub(p,'''            RebuildSelecting(input);
            Render();''','''            var output = _craftWithOutput;
            _craftWithOutput = null;
            if (output != null && PlayerEntity.GetPart<InventoryPart>()?.Contains(output) == true)
            {
                // An ingredient search ("clay") can hide its last unit's
                // product ("steam condenser"). Reveal the actual recipient.
                _inventoryQuery = _inventoryCategory = "";
                _searchReturnItem = _categoryReturnItem = null;
                RebuildSelecting(output);
                SetActionSuccess("In your pack: " + StorageLabels.ChoiceName(output));
            }
            else RebuildSelecting(input);
            Render();''')
sub(p,'            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, row.Item, action.Command);','''            var pack = PlayerEntity?.GetPart<InventoryPart>();
            Dictionary<Entity, int> before = null;
            int Quantity(Entity e) => e.GetPart<StackerPart>()?.StackCount ?? 1;
            if (_craftWithItem != null && pack != null)
            {
                before = new Dictionary<Entity, int>();
                foreach (var e in pack.Objects) if (e != null) before[e] = Quantity(e);
            }
            var consumption = SelfConsumptionTurnProof.Capture(PlayerEntity, row.Item, action.Command);''')
sub(p,'            if (PackActionSpendsTurn(action, row.Item, consumption))','''            // Capture the recipient before the next world turn can grant unrelated items.
            // A merged output stack is as much a recipient as a newly made object.
            if (before != null && !CanCraftWith(_craftWithItem))
                _craftWithOutput = pack.Objects.FirstOrDefault(e => e != null
                    && (!before.TryGetValue(e, out int old) || Quantity(e) > old));
            if (PackActionSpendsTurn(action, row.Item, consumption))''')
sub(p,'''            if (action.IsDisabled && SelectedPackRecipeRequirements()''','''            if (row.RecipeAction.IsDisabled && SelectedPackRecipeRequirements()''')
sub(p,'''        private CraftingMode? IngredientPicker
        {
            get
            {
                if (_craftWithItem == null || SelectedPackRecipe.RecipeAction?.RecipeId is not string id) return null;
                if (id is "forge:assembly" or "forge:quench") return CraftingMode.Forge;
                if (id.StartsWith("brew:", StringComparison.Ordinal)) return CraftingMode.Brew;
                return null;
            }
        }''','''        private CraftingMode? IngredientPickerFor(CraftRow row)
        {
            if (_craftWithItem == null || row.RecipeAction?.RecipeId is not string id) return null;
            if (id is "forge:assembly" or "forge:quench") return CraftingMode.Forge;
            if (id.StartsWith("brew:", StringComparison.Ordinal)) return CraftingMode.Brew;
            return null;
        }

        private CraftingMode? IngredientPicker => IngredientPickerFor(SelectedPackRecipe);''')
l=u/'InventoryUI.LedgerModes.cs'
sub(l,'''_craftWithItem != null && (row.RecipeAction?.RecipeId is "forge:assembly" or "forge:quench"
                                || row.RecipeAction?.RecipeId?.StartsWith("brew:", StringComparison.Ordinal) == true) ? "Choose"''','''IngredientPickerFor(row).HasValue ? "Choose"''')
c=Path('Assets/Tests/EditMode/Presentation/Input/GameAuditCraftingFlowTests.cs')
sub(c,'''            var actions = FocusIngredient(clay);
            var ids =''','''            Set("_inventoryQuery", "clay");
            var actions = FocusIngredient(clay);
            var ids =''')
sub(c,'''            Assert.AreEqual(1, Get("_panel"), "Last unit gone, return to the pack.");''','''            Assert.AreEqual(1, Get("_panel"), "Last unit gone, return to the pack.");
            Assert.AreEqual("", Get("_inventoryQuery"));
            Assert.AreSame(Inventory.Objects.Single(i => i.BlueprintName == "SteamCondenser"), Call("CurrentActionContext"));''')
sub(c,'''            Assert.True(FocusIngredient(wood).Any(a => a.RecipeId == "make_hand_sieve"));
            Call("ReturnFromCraftWith");''','''            Set("_inventoryQuery", "timber");
            Assert.True(FocusIngredient(wood).Any(a => a.RecipeId == "make_hand_sieve"));
            Call("ReturnFromCraftWith");
            Assert.AreEqual("timber", Get("_inventoryQuery"));''')

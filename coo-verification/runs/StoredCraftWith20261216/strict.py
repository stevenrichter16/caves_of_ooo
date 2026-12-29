exec(open(__file__.replace('strict.py','edit.py')).read().split("s=g/'Stations")[0])
a=g/'Alchemy/AlchemyStillPart.cs'
sub(a,'the still keeps its older presence-only rule','crafting needs a working still')
sub(a,'public ReadinessMode Readiness => ReadinessMode.PresenceOnly;', 'public ReadinessMode Readiness => ReadinessMode.Strict;')
sub(a,'''        /// True when <paramref name="actor"/> stands on or orthogonally/
        /// diagonally adjacent to (3×3 box) a cell containing an entity
        /// with an AlchemyStillPart. False when the zone is null or the
        /// actor isn't placed in it.''','''        /// True when a working still is in one of the eight neighboring cells.''')
sub(a,'StationQuery.NearPresence(actor, zone, Kind);','StationQuery.Resolve(actor, zone, Kind) != null;')
s=g/'Stations/StationQuery.cs'
sub(s,'''        /// <summary>The older presence-only rule (the alchemy still): the actor's position is read directly and any object in the 3x3 that provides the kind counts.
        /// The still must be beside the actor and pass its readiness guard.</summary>''','''        /// <summary>Legacy lookup for capabilities that explicitly use presence alone.</summary>''')
t=Path("Assets/Tests/EditMode/Gameplay/Stations/StationQueryParityTests.cs")
sub(t,'// ── the still keeps its presence-only rule ──','// A still for crafting must be both beside the actor and working.')
a=t.read_text(); i=a.index('        [Test] public void StillPresenceOnlyKeepsItsLegacyLeniency');j=a.index('        [Test] public void AForgeIsNotAStill',i)
t.write_text(a[:i]+'''        [Test] public void StillRejectsDamagedOrHauledWorksitesAndFindsAnotherNeighbor()
        {
            var still = scope.Factory.CreateEntity("AlchemyStill");
            Assert.True(zone.AddEntity(still, 11, 10));
            Assert.True(AlchemyStillPart.IsNearStill(actor, zone));
            still.AddPart(new DestructiblePart { HP = 0 });
            Assert.False(AlchemyStillPart.IsNearStill(actor, zone));
            var other = scope.Factory.CreateEntity("AlchemyStill");
            Assert.True(zone.AddEntity(other, 11, 11));
            Assert.True(AlchemyStillPart.IsNearStill(actor, zone));
            Assert.AreSame(other, StationQuery.Resolve(actor, zone, "still"));
            other.AddPart(new DraggedPart());
            Assert.False(AlchemyStillPart.IsNearStill(actor, zone));
        }

'''+a[j:])
sub(t,'Does.Contain("StationQuery.NearPresence")','Does.Contain("StationQuery.Resolve")')
sub(t,'Assert.AreEqual(ReadinessMode.PresenceOnly, still.Readiness);','Assert.AreEqual(ReadinessMode.Strict, still.Readiness);')
p=g/'Inventory/PackRecipeRequirements.cs'
sub(p,'''            foreach (string property in Tags(rule.RequireAll))
                Match("Reagent with " + property, item => item.GetPart<ReagentPart>()?.GetProperties().Any(p => p.Property == property) == true);''','''            var forbidden = Tags(rule.ForbidAny);
            bool CanSupply(Entity item, string property)
            {
                var properties = item.GetPart<ReagentPart>()?.GetProperties();
                return properties != null && properties.Any(p => p.Property == property)
                    && !properties.Any(p => forbidden.Contains(p.Property, StringComparer.OrdinalIgnoreCase));
            }
            foreach (string property in Tags(rule.RequireAll))
                Match("Reagent with " + property, item => CanSupply(item, property));''')
sub(p,"Split(new[] { ',', ' ' },", "Split(new[] { ',', ' ', ';', '|' },")
p=u/'InventoryUI.PackRecipes.cs'
sub(p,'                    if (row.RecipeAction.IsDisabled && EntityFactory != null','                    if (!focused && row.RecipeAction.IsDisabled && EntityFactory != null')
sub(p,'        private bool PackRecipeReady =>', '''        private CraftingMode? IngredientPicker
        {
            get
            {
                if (_craftWithItem == null || SelectedPackRecipe.RecipeAction?.RecipeId is not string id) return null;
                if (id is "forge:assembly" or "forge:quench") return CraftingMode.Forge;
                if (id.StartsWith("brew:", StringComparison.Ordinal)) return CraftingMode.Brew;
                return null;
            }
        }

        // Combinations require the player to choose the other ingredients.
        // Open their existing picker on this ingredient without changing any marks.
        private void OpenIngredientPicker(CraftingMode mode)
        {
            var input = _craftWithItem;
            if (!CanCraftWith(input)) { ReturnFromCraftWith(); return; }
            SwitchCraftingMode(mode);
            int index = _craftRows.FindIndex(row => row.Item == input);
            if (index >= 0) _craftCursorIndex = index;
            ClampCraftCursor();
            Render();
        }

        private bool PackRecipeReady =>''')
sub(p,'        private string PackRecipeCommitLabel => PackRecipeAtBox ?', '''        private string PackRecipeCommitLabel => IngredientPicker == CraftingMode.Forge ? "Choose weapon parts"
            : IngredientPicker == CraftingMode.Brew ? "Choose reagents" : PackRecipeAtBox ?''')
sub(p,'        private static string NearbyStep((string Place, string Contents, string Advice, bool CanWork) hint)\n            => !hint.CanWork', '''        private string NearbyStep((string Place, string Contents, string Advice, bool CanWork) hint)
            => _craftWithItem != null && hint.CanWork ? "Box work uses its own supplies. Take what you need to use this item."
                : !hint.CanWork''')
sub(p,'''            if (ToggleSelectedRecipeSection()) return;
            var row''','''            if (ToggleSelectedRecipeSection()) return;
            if (IngredientPicker is CraftingMode mode) { OpenIngredientPicker(mode); return; }
            var row''')
l=u/'InventoryUI.LedgerModes.cs'
sub(l,'PackRecipeReady || PackRecipeAtBox);','PackRecipeReady || PackRecipeAtBox || IngredientPicker.HasValue);')
sub(l,'readyNow ? "Available" : atBox ?', '''readyNow ? "Available" : _craftWithItem != null && (row.RecipeAction?.RecipeId is "forge:assembly" or "forge:quench"
                                || row.RecipeAction?.RecipeId?.StartsWith("brew:", StringComparison.Ordinal) == true) ? "Choose" : atBox ?''')

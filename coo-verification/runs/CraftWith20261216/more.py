exec(open(__file__.replace('more.py','edit.py')).read().split("s=g/'Stations")[0])
t=Path("Assets/Tests/EditMode/Gameplay/Stations/StationQueryParityTests.cs")
sub(t,"so replacing the scans changed no behaviour.", "with the deliberate same-cell exception for crafting.")
sub(t,"ReadinessNearAndResolveMatchTheLegacyCodeOverTheWholeTable", "CraftingStationsKeepReadinessAndRequireAnotherTileOverTheWholeTable")
sub(t,'Assert.AreEqual(Legacy.Near(a, s, z), StationQuery.Near(a, s, z, "forge"), "Near " + where);','''bool sameCell = dx == 0 && dy == 0;
                    Assert.AreEqual(!sameCell && Legacy.Near(a, s, z), StationQuery.Near(a, s, z, "forge"), "Near " + where);''')
sub(t,'Assert.AreSame(Legacy.Resolve(a, z), StationQuery.Resolve(a, z, "forge"), "Resolve "', 'Assert.AreSame(sameCell ? null : Legacy.Resolve(a, z), StationQuery.Resolve(a, z, "forge"), "Resolve "')
sub(t,'ActorOnTheStationCellAndActorsOutsideTheZoneMatch', 'ActorOnTheStationCellAndActorsOutsideTheZoneCannotWork')
sub(t,'            Assert.AreEqual(Legacy.Near(actor, s, zone), StationQuery.Near(actor, s, zone, "forge"));', '''            Assert.True(Legacy.Near(actor, s, zone));
            Assert.False(StationQuery.Near(actor, s, zone, "forge"));
            Assert.Null(StationQuery.Resolve(actor, zone, "forge"));''')
sub(t,'StillPresenceOnlyMatchesTheLegacyScanOverTheTable','StillRequiresADistinctNeighborOverTheTable')
sub(t,'Assert.AreEqual(Legacy.IsNearStill(a, z), AlchemyStillPart.IsNearStill(a, z),','Assert.AreEqual((dx != 0 || dy != 0) && Legacy.IsNearStill(a, z), AlchemyStillPart.IsNearStill(a, z),')
c=Path("Assets/Tests/EditMode/Presentation/Input/GameAuditCraftingFlowTests.cs")
sub(c,'''            var clay = Carry("FireClay", 1);
            var actions = FocusIngredient(clay);
            var ids =''','''            var clay = Carry("FireClay", 1);
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            var actions = FocusIngredient(clay);
            var ids =''')
m=g/'Preparation/MaterialProcessPlan.cs'
sub(m,'        internal static MaterialProcessPlan TryCreateShelteredWinnow', '''        internal static MaterialProcessPlan FromIngredient(Entity actor, Entity source, string id, Zone zone,
            EntityFactory factory, Entity selected)
            => Create(actor, source, id, zone, factory, null, preferred: selected);
        internal static MaterialProcessPlan TryCreateShelteredWinnow''')
sub(m,'MaterialProcessStock stock,SiftableStockPart sizeStock=null,bool shelteredWinnow=false)', 'MaterialProcessStock stock,SiftableStockPart sizeStock=null,bool shelteredWinnow=false,Entity preferred=null)')
sub(m,'definition.AdditionalInputCounts[i],factory,stock);', 'definition.AdditionalInputCounts[i],factory,stock,preferred);')
sub(m,'string blueprint,int units,EntityFactory factory,MaterialProcessStock stock=null)', 'string blueprint,int units,EntityFactory factory,MaterialProcessStock stock=null,Entity preferred=null)')
sub(m,'''            // Legacy first and unchanged: any single sufficient stack''','''            // A focused recipe may choose among eligible units, never widen
            // their eligibility. Automatic selection keeps its ambiguity rules.
            if (preferred?.BlueprintName == blueprint)
            {
                var selected = choices.FirstOrDefault(e => e.Owner == preferred);
                if (selected != null)
                    return new MaterialProcessIngredient(new[]{new Take(selected.Owner, units, selected.State)}, template, stock);
                if (choices.Length != 0) return null;
            }
            // Legacy first and unchanged: any single sufficient stack''')
m=g/'Preparation/MaterialProcessInputPart.cs'
sub(m,'        // A recipe may be opened from any ingredient,', '''        // When several sufficient stacks exist, a menu opened from the second
        // stack needs its own quote. Never retarget the first menu's command.
        internal static InventoryAction ForIngredient(Entity actor, Entity source, Entity selected, InventoryAction action)
        {
            if (action.IsDisabled || source == selected || !MaterialProcessInputPart.IsCommand(action.Command)
                || UsesExtra(source, action.Command, selected)
                || MaterialProcessRegistry.Get(action.RecipeId) is not { } definition
                || !definition.AdditionalInputBlueprints.Contains(selected.BlueprintName)
                || !Menus.TryGetValue(source, out var menu)) return action;
            var plan = MaterialProcessPlan.FromIngredient(actor, source, definition.Id, actor.SpatialZone, ForgePart.Factory, selected);
            if (plan == null || !plan.ExtraInputs.Any(extra => extra.Takes.Any(take => take.Owner == selected))
                || MaterialProcessService.TryQuote(plan) is not { } quote) return action;
            string token = Guid.NewGuid().ToString("N");
            menu.Quotes[token] = quote;
            return action.ForRecipeView(MaterialProcessInputPart.CommandPrefix + quote.ActionId + "|"
                + Uri.EscapeDataString(plan.StationId) + "|" + token);
        }

        // A recipe may be opened from any ingredient,''')
sub(m,'            return fields.Length == 4 && Menus.TryGetValue(owner, out var menu)', '            return fields.Length == 4 && Menus.TryGetValue(owner, out var menu)')
sub(m,'        sealed class Menu {', '''        internal static bool CanSpendExtras(Entity owner, string command, Func<Entity, bool> permitted)
        {
            if (!MaterialProcessInputPart.IsCommand(command)) return true;
            var fields = command.Split('|');
            return fields.Length == 4 && Menus.TryGetValue(owner, out var menu)
                && menu.Quotes.TryGetValue(fields[3], out var quote)
                && quote.Plan.ExtraInputs.All(input => input.Takes.All(take => permitted(take.Owner)));
        }

        sealed class Menu {''')
p=u/'InventoryUI.PackRecipes.cs'
sub(p,'            if (!CanCraftWith(owner)) return false;', '''            if (!CanCraftWith(owner) || !MaterialProcessActions.CanSpendExtras(owner, action.Command, CanCraftWith)) return false;''')
sub(p,'                        if (!UsesFocus(item.Item, action)) continue;', '''                        action = MaterialProcessActions.ForIngredient(PlayerEntity, item.Item, _craftWithItem, action);
                        if (!UsesFocus(item.Item, action)) continue;''')

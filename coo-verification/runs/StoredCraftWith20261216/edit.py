from pathlib import Path
g=Path('Assets/Scripts/Gameplay')
u=Path('Assets/Scripts/Presentation/UI')
def sub(file,old,new,limit=1):
 t=file.read_text()
 if old not in t: raise ValueError((file,old))
 file.write_text(t.replace(old,new,limit))
s=g/'Stations/StationQuery.cs'
sub(s,'        /// <summary>The first ready provider', '''        // Crafting requires one of the eight other cells. Keep unrelated stations'
        // own reach rules (for example standing on a travel or service point).
        private static bool BesideOnly(string kind) => kind is ForgeWorkReceipt.Kind or AlchemyStillPart.Kind
            or AnvilWorkPart.Kind or SeedFramePart.Kind;

        /// <summary>The first ready provider''')
sub(s,'                var cell = zone.GetCell(at.X + dx, at.Y + dy); if (cell == null) continue;', '''                if (dx == 0 && dy == 0 && BesideOnly(kind)) continue;
                var cell = zone.GetCell(at.X + dx, at.Y + dy); if (cell == null) continue;''',2)
sub(s,'            return provider != null && SpatialQuery.Distance(zone, actor, owner) <= provider.Reach;', '''            int distance = SpatialQuery.Distance(zone, actor, owner);
            return provider != null && distance <= provider.Reach && (!BesideOnly(kind) || distance == 1);''')
sub(s,"No zone-current check and no readiness. Kept bit-for-bit so the still's behaviour is unchanged.",'The still must be beside the actor and pass its readiness guard.')
sub(s,'                Cell cell = zone.GetCell(x + dx, y + dy);','''                if (dx == 0 && dy == 0 && BesideOnly(kind)) continue;
                Cell cell = zone.GetCell(x + dx, y + dy);''')
a=g/'Inventory/InventoryAction.cs'
sub(a,'        internal Entity RecipeTool {', '''        // A second physical input or receiver the provider has already selected.
        // This link only filters the view. The command retains its own transaction.
        internal Entity RecipePartner { get; private set; }
        internal InventoryAction WithRecipePartner(Entity item)
        {
            RecipePartner = item;
            return this;
        }

        internal InventoryAction ForRecipeView(string command, string reason = null)
        {
            var copy = (InventoryAction)MemberwiseClone();
            if (command != null) copy.Command = command;
            if (reason != null) copy.DisabledReason = reason;
            return copy;
        }

        internal Entity RecipeTool {''')
sub(g/'Items/SpringTrapParts.cs','highlights: new[] { "Adds " + c.kind + " on trigger" });','highlights: new[] { "Adds " + c.kind + " on trigger" }).WithRecipePartner(item);')
sub(g/'Items/SpringTrapParts.cs','        static Entity FindCarried(InventoryPart pack','        internal static Entity FindCarried(InventoryPart pack')
sub(g/'Alchemy/ProofingPressActions.cs','                    if (receivers.Length == 1) continue;', '''                    row.WithRecipePartner(receiver.Vessel);
                    if (receivers.Length == 1) continue;''')
sub(g/'Preparation/MineralPreparationPart.cs','recipeId: "infuse:" + mineral.BlueprintName);','recipeId: "infuse:" + mineral.BlueprintName).WithRecipePartner(target);')
sub(g/'Weaponcraft/FieldBindingActions.cs','purpose: "Replace this weapon\'s binding.");','purpose: "Replace this weapon\'s binding.").WithRecipePartner(replacement);')
m=g/'Preparation/MaterialProcessInputPart.cs'
sub(m,'        sealed class Menu {', '''        // A recipe may be opened from any ingredient, including one of
        // several stacks quoted to pay a single requirement.
        internal static bool UsesExtra(Entity owner, string command, Entity item)
        {
            if (owner == null || item == null || !MaterialProcessInputPart.IsCommand(command)) return false;
            var fields = command.Split('|');
            return fields.Length == 4 && Menus.TryGetValue(owner, out var menu)
                && menu.Quotes.TryGetValue(fields[3], out var quote)
                && quote.Plan.ExtraInputs.Any(input => input.Takes.Any(take => take.Owner == item));
        }

        sealed class Menu {''')
q=g/'Inventory/PackRecipeRequirements.cs'
sub(q,'        private readonly Entity _source;', '''        private readonly Entity _source;
        private Entity _probe;
        private bool _matches;

        // Read the very same input predicates as the requirements pane. In
        // discovery mode no stock is pooled, no quote is opened and no recipe is learned.
        internal static bool UsesIngredient(EntityFactory factory, Entity actor, InventoryAction action, Entity item)
        {
            if (item == null || action?.RecipeId == null) return false;
            var result = new PackRecipeRequirements(factory, actor, null) { _probe = item };
            result.Read(action);
            return result._matches;
        }''')
sub(q,'''        private void Match(string label, Func<Entity, bool> match, int need = 1) =>
            Add(label, need, Carries(match).Sum(item => (long)Units(item)));''','''        private void Match(string label, Func<Entity, bool> match, int need = 1)
        {
            if (_probe != null) { _matches |= match(_probe); return; }
            Add(label, need, Carries(match).Sum(item => (long)Units(item)));
        }''')
sub(q,'            var candidates = Carries(item => item.BlueprintName == blueprint', '''            if (_probe != null) { _matches |= _probe.BlueprintName == blueprint && acceptable(_probe); return; }
            var candidates = Carries(item => item.BlueprintName == blueprint''')
sub(q,'            if (action.RecipeTool != null', '''            if (_probe != null)
            {
                _matches = _probe.BlueprintName == process.SourceBlueprint
                    ? MaterialProcessPlan.PermissionPart(_probe, process) != null
                        && (process.Id != SiftableStockPart.ProcessId || _probe.HasPart<SiftableStockPart>())
                    : process.AdditionalInputBlueprints.Contains(_probe.BlueprintName)
                        && MaterialProcessTemplate.Capture(_factory, _probe.BlueprintName)?.Snapshot(_probe, true,
                            allowClayStamp: _probe.BlueprintName == "FireClay") != null;
                return;
            }
            if (action.RecipeTool != null''')
sub(q,'                    "ForgeCold" => "Working forge",','                    "ForgeCold" => "Working forge or installed camp bench",')
sub(q,'Take the missing supplies before crafting here.', 'Take the missing supplies into your pack.')
sub(q,'            if (BrewingService.NeedsVessel(rule.Form)) Add("Empty flask", 1, BrewingService.VesselCount(_actor));','''            if (!BrewingService.NeedsVessel(rule.Form)) return;
            if (_probe != null) _matches |= BrewingService.EmptyVessel(_probe);
            else Add("Empty flask", 1, BrewingService.VesselCount(_actor));''')
sub(q,'            Add("Compatible flask with room", 1, _pack?.Objects.Count(item =>', '''            if (_probe != null)
            {
                _matches |= ProofingPressActions.CompatibleFlask(_actor, _probe, element, needed) != null;
                return;
            }
            Add("Compatible flask with room", 1, _pack?.Objects.Count(item =>''')
sub(q,'            int fuel = brine ?', '''            if (_probe != null)
            {
                _matches = brine ? BrineDistillation.BrineMeasures(_actor, _probe) > 0
                        || BrineDistillation.CanReceive(_actor, _probe, id == "distill-crust")
                    : _probe.GetPart<LiquidVesselPart>() is { Volume: > 0 } vessel && vessel.LiquidId == LiquidSettlingPart.Feed;
                return;
            }
            int fuel = brine ?''')

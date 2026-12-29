from pathlib import Path
import sys,textwrap
bx,mp,ma,req,recipes,pu,ih=map(Path,sys.argv[1:])
def sub(p,a,b):
 s=p.read_text();assert s.count(a)==1,(p,a);p.write_text(s.replace(a,b))
sub(mp,'EntityFactory factory,MaterialProcessStock stock)\n            => stock==null?null:Create(actor,source,id,zone,factory,stock);','EntityFactory factory,MaterialProcessStock stock, Entity preferred=null)\n            => stock==null?null:Create(actor,source,id,zone,factory,stock,preferred:preferred);')
sub(mp,'return Pool(actor,source,tool,blueprint,units,template,stock);','return Pool(actor,source,tool,blueprint,units,template,stock,preferred);')
sub(mp,'MaterialProcessTemplate template,MaterialProcessStock stock=null)\n        {\n            bool allowClayStamp','MaterialProcessTemplate template,MaterialProcessStock stock, Entity preferred)\n        {\n            bool allowClayStamp')
sub(mp,'.OrderBy(e=>Count(e.Owner)).ThenBy(e=>e.Owner.ID,StringComparer.Ordinal).ToArray();','// An explicit choice goes first. Keep the usual order for the rest.\n                .OrderByDescending(e=>e.Owner==preferred).ThenBy(e=>Count(e.Owner)).ThenBy(e=>e.Owner.ID,StringComparer.Ordinal).ToArray();')
sub(req,'        internal static bool UsesIngredient(','''        internal static IEnumerable<InventoryAction> ForIngredient(EntityFactory factory, Entity actor, Entity item)
            => PackRecipeCatalog.Build(factory).Actions.Where(row => UsesIngredient(factory, actor, row, item));

        internal static bool UsesIngredient(''')
sub(recipes,'''PackRecipeCatalog.Build(EntityFactory).Actions.Where(reference =>
                PackRecipeRequirements.UsesIngredient(EntityFactory, PlayerEntity, reference, item))''','PackRecipeRequirements.ForIngredient(EntityFactory, PlayerEntity, item)')
sub(ma,'definition.InputCount + " × " + Label','definition.InputCount + " " + Label')
sub(ma,'definition.AdditionalInputCounts[i] + " × " + Label','definition.AdditionalInputCounts[i] + " " + Label')
s=bx.read_text()
i=s.index('                    void AddToolChoice')
j=s.index('                    string Token',i)
shared=textwrap.indent(textwrap.dedent(s[s.index('                        var definition = plan.Definition;',i):j]),'            ')
shared=shared.replace('Token(plan, false, store)','register(store)').replace('leave == null) return;','leave == null) return null;').replace('actions.Actions.Add(options[0].Item2.WithWorldMenuOptions(name, options));','return options[0].Item2.WithWorldMenuOptions(name, options);')
s=s[:i]+s[j:]
s=s.replace('if (plan.ToolStockAccessible()) AddToolChoice(plan);','''if (plan.ToolStockAccessible() && e.GetParameter<InventoryActionList>("Actions") is {} actions
                                && ToolChoice(plan, store => Token(plan, false, store)) is {} choice)
                                actions.Actions.Add(choice);''')
i=s.index('        internal static bool Handle(Entity box')
s=s[:i]+'''        // Both entry points offer the same destinations, capacity checks and costs.
        static InventoryAction ToolChoice(MaterialProcessPlan plan, Func<bool, string> register)
        {
            var factory = plan.Factory;
'''+shared.rstrip()+'''

        // A recipe opened on a particular stack must keep its own quotes. The
        // ordinary box menu can have a simultaneous quote for another stack.
        internal sealed class Ingredient
        {
            readonly MaterialProcessStock stock;
            readonly Entity actor, item;
            readonly Zone zone;
            readonly int count;
            readonly string label, boxName;
            readonly Dictionary<string, MaterialProcessService.Quote> quotes = new();

            internal Ingredient(MaterialProcessStock stock, Entity actor, Zone zone, Entity item)
            {
                this.stock = stock;
                this.actor = actor;
                this.zone = zone;
                this.item = item;
                count = item.GetPart<StackerPart>()?.StackCount ?? 1;
                label = StorageLabels.ChoiceName(item, false);
                boxName = stock.DisplayName;
            }

            internal bool Current(Entity selected)
                => selected == item && stock.ToolBoxAccessible() && stock.Contains(item) && stock.Available(item)
                    && count == (item.GetPart<StackerPart>()?.StackCount ?? 1)
                    && label == StorageLabels.ChoiceName(item, false) && boxName == stock.DisplayName;

            internal InventoryAction Offer(string recipe)
            {
                var factory = ForgePart.Factory;
                var def = MaterialProcessRegistry.Get(recipe);
                if (factory == null || def == null || !MaterialProcessPlan.SingleStoredTool(factory, def)) return null;
                foreach (var source in stock.Container.Contents)
                {
                    if (source.BlueprintName != def.SourceBlueprint
                        || item.BlueprintName == def.SourceBlueprint && source != item) continue;
                    var plan = MaterialProcessPlan.TryCreateFromStock(actor, source, recipe, zone, factory, stock, item);
                    if (plan == null || !plan.ToolStockAccessible()
                        || source != item && !plan.ExtraInputs.Any(i => i.Takes.Any(t => t.Owner == item))) continue;
                    return ToolChoice(plan, store =>
                    {
                        var quote = MaterialProcessService.TryQuote(plan, storeTool: store);
                        if (quote == null) return null;
                        string token = Guid.NewGuid().ToString("N");
                        quotes.Add(token, quote);
                        return token;
                    });
                }
                return null;
            }

            internal bool Make(InventoryAction action)
            {
                if (action == null || action.IsDisabled || !IsCommand(action.Command) || !Current(item)) return false;
                string token = action.Command.Substring(Prefix.Length);
                if (!quotes.TryGetValue(token, out var quote) || !quote.Current() || !quote.Plan.ToolStockAccessible()) return false;
                quotes.Clear();
                // Hand the exact offer to the normal one-use inventory command.
                var menu = Menus.GetValue(stock.Box, _ => new Menu());
                menu.Quotes.Add(token, quote);
                try
                {
                    var command = new Inventory.Commands.PerformInventoryActionCommand(stock.Box, action.Command);
                    return InventorySystem.ExecuteCommand(command, actor, zone).Success;
                }
                finally { menu.Quotes.Remove(token); }
            }
        }

'''+s[i:]
bx.write_text(s)
sub(ih,'bool pickedUpAny = PickupUI != null && PickupUI.PickedUpAny;\n\n            if (pickedUpAny)','if (PickupUI != null && PickupUI.TurnPending)')
sub(pu,'public class PickupUI : MonoBehaviour','public partial class PickupUI : MonoBehaviour')
sub(pu,'            _pickedUpAny = false;','            _pickedUpAny = _craftedAtBox = false;\n            ClearBoxRecipes();')
sub(pu,'            _isOpen = false;\n            _items.Clear();','            _isOpen = false;\n            ClearBoxRecipes();\n            _items.Clear();')
sub(pu,'public string SelectedDecisionDetails()\n        {','public string SelectedDecisionDetails()\n        {\n            if (_boxRecipes != null) return BoxRecipeDetails();')
sub(pu,'            // Close on Escape or G','''            if (_boxRecipes != null) { HandleBoxRecipes(); return; }

            // Close on Escape or G''')
sub(pu,'                if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) { ShowStorageSide(depositing: false); return; }','''                if (UseLedgerView && _showCraftWith && InputHelper.GetKeyDown(KeyCode.LeftArrow))
                {
                    OpenBoxRecipes();
                    return;
                }
                if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) { ShowStorageSide(depositing: false); return; }''')
sub(pu,'                    if (ContentsTab.Contains(point))','                    if (_showCraftWith && CraftWithButton.Contains(point)) { OpenBoxRecipes(); return; }\n                    if (ContentsTab.Contains(point))')
sub(pu,'                RenderLedger();','                if (_boxRecipes != null) RenderBoxRecipes();\n                else RenderLedger();')
sub(pu,'                RenderStorageTab(ContentsTab, empty ? "←  Contents (empty)" : "←  Contents", !_depositing);','''                _showCraftWith = CanShowCraftWith();
                string contents = empty ? "←  Contents (empty)" : _depositing ? "←  Contents" : "Contents";
                RenderStorageTab(ContentsTab, contents, !_depositing);
                if (_showCraftWith) RenderStorageTab(CraftWithButton, "←  Craft with", true);''')

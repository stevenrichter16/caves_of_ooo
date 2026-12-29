using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Authored inventory recipe; thermal ground recipes remain independent.</summary>
    public sealed class CookablePart : Part, IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        private const string CookNearbyLabel = "cook this stack beside a fire";
        public override string Name => "Cookable";
        public int Order => 30;
        public string Into = "";

        public bool OwnsInventoryReceipt(string command)
            => ParentEntity?.GetPart<CookablePart>() == this
                && (CookingService.IsCookAt(command) || CookingService.IsPortion(command) || SaltCuring.IsCommand(command));

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Choose Cook beside a fire. With a stack, you can cook one or all of it.");
            if (SaltCuring.Accepts(MaterialReactionResolver.Factory, ParentEntity))
            {
                guide.Notes.Add(SaltCuring.Instructions);
                var curing = new InventoryActionList();
                SaltCuring.AddAction(context.Viewer, ParentEntity, MaterialReactionResolver.Factory, curing);
                foreach (var row in curing.Actions)
                    guide.Choices.Add(row.IsDisabled ? "Salt curing needs two fresh perch and one pale-salt." : "Ready to salt-cure: " + row.Hint);
            }
            guide.ReadyText = "Ready to cook.";
            guide.Notes.Add("Stand beside a usable fire. You can also choose Cook from the fire's menu. Camp hearths and coals need heat and fuel.");
            guide.Notes.Add("A burning object such as a cart can cook food while its flames last.");
            guide.WhyNot = UseGuides.PickUpFirst;
        }

        internal static void RestoreLakePerchRecipe(Entity item, EntityFactory factory)
        {
            // Older catches have the original food Parts and no saved recipe.
            // Restore this authored addition once without replacing any saved
            // Parts or granting recipes to other historical food items.
            const string perch = "LakePerch", roasted = "RoastedLakePerch";
            if (item.BlueprintName != perch || item.HasPart<CookablePart>()
                || item.GetPart<FoodPart>()?.ParentEntity != item || !item.HasTag("Item")
                || item.HasTag("Creature") || item.HasTag("Terrain") || factory == null
                || !factory.Blueprints.TryGetValue(perch, out var blueprint)
                || !blueprint.Parts.TryGetValue("Cookable", out var values)
                || !values.TryGetValue(nameof(Into), out string output) || output != roasted
                || !factory.Blueprints.ContainsKey(output)) return;
            item.AddPart(new CookablePart { Into = output });
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == WorldInteractionSystem.WorldCellActionsEvent)
            {
                var actor = e.GetParameter<Entity>("Actor");
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions == null || actor?.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) != true) return true;
                var zone = e.GetParameter<Zone>("Zone");
                var cell = e.GetParameter<Cell>("Cell");
                foreach (var fire in CookingService.AuthoredFiresAt(actor, zone, cell))
                {
                    var row = actions.AddAction("Cook", CookOverLabel(fire), CookingService.CookAt(zone, fire), '\0', 19, time: ActionTime.OneAction)
                        .InGroup(ToolGroups.Cook).AtVisibleEntity(zone, fire);
                    OfferWorldPortions(row);
                }
                return true;
            }
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions == null || actor?.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) != true) return true;
                SaltCuring.AddAction(actor, ParentEntity, MaterialReactionResolver.Factory, actions);
                AddUseRows(actor, actor.SpatialZone, actions);
                return true;
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            if (SaltCuring.IsCommand(command))
            {
                if (!SaltCuring.TryCure(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    MaterialReactionResolver.Factory, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true;
                return false;
            }
            if (command != "Cook" && !CookingService.IsCookAt(command) && !CookingService.IsPortion(command)) return true;
            // Bootstrap already wires the real content factory for food transformations.
            if (!CookingService.TryCook(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                MaterialReactionResolver.Factory, e.GetParameter<InventoryTransaction>("InventoryTransaction"), command)) return true;
            e.Handled = true;
            return false;
        }

        public void AddUseRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor?.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) != true) return;
            string title = MaterialProcessActions.Label(MaterialReactionResolver.Factory, Into);
            int count = ParentEntity.GetPart<StackerPart>()?.StackCount ?? 1;
            string result = count > 1 ? count + " " + title : title;
            var preview = PackRecipeEffects.FromBlueprint(MaterialReactionResolver.Factory, Into);
            var stations = CookingService.StationsBeside(actor, zone);
            if (stations.Count == 0)
                actions.AddDisabled("Cook", CookNearbyLabel, "no_fire", CookingService.NoReadyFire, 'c', 19)
                    .AsRecipe(PackRecipeCategory.Food, title, result, preview.Details,
                        highlights: preview.Highlights, purpose: preview.Purpose, recipeId: "cook:" + ParentEntity.BlueprintName);
            else
            {
                InventoryAction authored = null;
                char key = 'c';
                foreach (var station in stations)
                {
                    if (station.HasPart<CampfirePart>())
                    {
                        if (authored != null) continue;
                        authored = actions.AddAction("Cook", CookNearbyLabel, "Cook", 'c', 19)
                            .AsRecipe(PackRecipeCategory.Food, title, result, preview.Details,
                                highlights: preview.Highlights, purpose: preview.Purpose, recipeId: "cook:" + ParentEntity.BlueprintName);
                        AddPackPortion(authored, null);
                        key = '\0';
                        continue;
                    }
                    var row = actions.AddAction("Cook", CookOverLabel(station),
                        CookingService.CookAt(zone, station), key, 18, time: ActionTime.OneAction)
                        .InGroup(ToolGroups.Cook).AsRecipe(PackRecipeCategory.Food, title, result,
                            preview.Details, highlights: preview.Highlights, purpose: preview.Purpose, recipeId: "cook:" + ParentEntity.BlueprintName);
                    key = '\0';
                    foreach (var cell in zone.GetOccupiedCells(station))
                        if (CookingService.VisibleContact(actor, cell)) row.AtCell(cell.X, cell.Y);
                    OfferWorldPortions(row);
                    AddPackPortion(row, station);
                }
            }

            void AddPackPortion(InventoryAction whole, Entity fire)
            {
                if (count < 2) return;
                whole.WithRecipeVariant("All " + count);
                var one = actions.AddAction("CookOne", fire == null ? "cook one beside a fire" : "cook one over " + fire.GetDisplayName(),
                    CookingService.Portion(whole.Command, count, 1), '\0', 18, time: ActionTime.OneAction);
                one.AsRecipe(PackRecipeCategory.Food, title, title, preview.Details,
                    highlights: preview.Highlights, purpose: preview.Purpose, recipeId: "cook:" + ParentEntity.BlueprintName).WithRecipeVariant("One");
            }
        }

        private static string CookOverLabel(Entity fire) => "cook this stack over " + fire.GetDisplayName();

        private void OfferWorldPortions(InventoryAction whole)
        {
            int count = ParentEntity?.GetPart<StackerPart>()?.StackCount ?? 1;
            if (count < 2) return;
            InventoryAction Portion(int quantity)
                => new InventoryAction("Cook", whole.Display, CookingService.Portion(whole.Command, count, quantity), '\0', whole.Priority)
                {
                    Via = ParentEntity, Time = ActionTime.OneAction, VisibleWorldTarget = whole.VisibleWorldTarget,
                    Hint = quantity == 1 ? "Cook one and keep the rest raw." : $"Cook all {count} together."
                };
            whole.WorldMenuOptions = new[] { ("One", Portion(1)), ("All " + count, Portion(count)) };
        }
    }
}

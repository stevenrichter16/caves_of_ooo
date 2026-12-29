import sys
from pathlib import Path
pp,pa,req,cat,ef,shot,fx,test=map(Path,sys.argv[1:])
def patch(f,a,b):
 s=f.read_text()
 assert s.count(a)==1,(a,s.count(a))
 f.write_text(s.replace(a,b))
patch(fx,'static bool SetDown(Entity actor, Entity kit, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx, int reach = 1)','static bool SetDown(Entity actor, Entity kit, PackableFixturePart part, Zone zone, string command, InventoryTransaction tx, int reach = 1, bool closed = false)')
patch(fx,'new DoorPart { IsOpen = true,','new DoorPart { IsOpen = !closed,')
patch(fx,'== fitted && !fitted.IsClosed','== fitted && fitted.IsClosed == closed')
patch(fx,'            string name = part.CampName ?? "";\n            if (!TakeUp','            bool closed = fixture.GetPart<DoorPart>()?.IsClosed == true;\n            string name = part.CampName ?? "";\n            if (!TakeUp')
patch(fx,'fixture), tx, MoveReach))','fixture), tx, MoveReach, closed))')
patch(pa,'validOutput, string message)','validOutput, string message, Entity partner = null)')
patch(pa,'            var anchor = zone.GetEntityCell(actor);','''            var anchor = zone.GetEntityCell(actor);
            var partnerStack = partner?.GetPart<StackerPart>();
            int partnerCount = partnerStack?.StackCount ?? 1;
            string partnerId = partner?.ID;
            if (partner != null && (partner == input || partnerId == id || !pack.CanConsumeOne(partner)
                || !Begin(actor, partner, zone, tx, command))) return Reject(actor, input, command, "invalid_partner");''')
patch(pa,'|| (stack?.StackCount ?? 1) != count || !stillValid())','''|| (stack?.StackCount ?? 1) != count
                || partner != null && (!Carried(actor, partner) || !pack.CanConsumeOne(partner) || partner.ID != partnerId
                    || partner.GetPart<StackerPart>() != partnerStack || (partnerStack?.StackCount ?? 1) != partnerCount)
                || !stillValid())''')
patch(pa,'                foreach (var product in products) if (!pack.AddCraftedUnit','''                if (partner != null && !pack.TryConsumeOne(partner)) return false;
                foreach (var product in products) if (!pack.AddCraftedUnit''')
patch(pp,'using System;','using System;\nusing System.Linq;')
patch(pp,'        internal const string PanelRecipe','        internal const string DoorRecipe = "make_timber_door";\n        internal const string PanelRecipe')
patch(pp,'Id, Input, Output, Text;', 'Id, Input, Output, Text, Partner;')
patch(pp,'category, bool forge = false)','category, bool forge = false, string partner = null)')
patch(pp,'Category = category; Forge = forge;','Category = category; Forge = forge; Partner = partner;')
patch(pp,'            new Recipe(PanelRecipe,','''            new Recipe(DoorRecipe, "SalvagedTimber", "HingedTimberDoor", 2, false, "make hinged timber door · 2 timber + 1 knotflax cord",
                PackRecipeCategory.FieldSupplies, partner: "KnotflaxCord"),
            new Recipe(PanelRecipe,''')
patch(pp,'=> id is PanelRecipe or','=> id is DoorRecipe or PanelRecipe or')
patch(pp,'        internal static bool SoundTimberReady','''        internal static bool AssemblyStock(Entity item) => item != null && LooseStock.IsFree(item)
            && !item.HasPart<RentalPart>() && !item.HasTag("Rentable") && !CraftingMarkPart.IsMarked(item)
            && item.GetPart<ReserveYieldPart>() is not { Released: false } && SoundTimberReady(item);

        internal static bool UsableStock(Entity actor, Entity item) => AssemblyStock(item)
            && !string.IsNullOrEmpty(item.ID) && PreparationActions.Carried(actor, item)
            && actor.GetPart<InventoryPart>().CanConsumeOne(item);

        internal static bool SoundTimberReady''')
patch(pp,'            else\n                row = actions.AddAction(recipe.Id,',r'''            else if (recipe.Partner != null)
            {
                var partners = actor.GetPart<InventoryPart>().Objects.Where(item => item?.BlueprintName == recipe.Partner
                    && PreparationRecipeService.UsableStock(actor, item)).ToList();
                if (!PreparationRecipeService.UsableStock(actor, ParentEntity))
                    row = actions.AddDisabled(recipe.Id, recipe.Text, "reserved", "Use unclaimed materials from your pack.", '\0', 18);
                else if (partners.Count == 0)
                    row = actions.AddDisabled(recipe.Id, recipe.Text, "missing-partner",
                        "Carry 1 usable " + MaterialProcessActions.Label(SeedPart.Factory, recipe.Partner) + ".", '\0', 18);
                else
                {
                    var output = PackRecipeEffects.FromBlueprint(SeedPart.Factory, recipe.Output);
                    foreach (var partner in partners)
                    {
                        string name = StorageLabels.ChoiceName(partner, includeStackCount: false);
                        var choice = actions.AddAction(recipe.Id, recipe.Text, "PrepareRecipe|" + recipe.Id + "|"
                            + PreparationActions.Escaped(partner), '\0', 18).WithRecipePartner(partner);
                        if (partners.Count > 1) choice.WithRecipeVariant(name);
                        choice.AsRecipe(recipe.Category, MaterialProcessActions.Label(SeedPart.Factory, recipe.Output),
                            effects: output.Details, highlights: output.Highlights, purpose: output.Purpose,
                            instructions: $"Use {recipe.Units} × {StorageLabels.ChoiceName(ParentEntity, false)} and 1 × {name} from your pack. The result goes in your pack. 1 turn.");
                    }
                    return;
                }
            }
            else
                row = actions.AddAction(recipe.Id,''')
patch(pp,'InventoryPart.GetUnitDisplayName(ParentEntity) + "."','''InventoryPart.GetUnitDisplayName(ParentEntity)
                + (recipe.Partner == null ? "" : " and 1 " + MaterialProcessActions.Label(SeedPart.Factory, recipe.Partner)) + "."''')
patch(pp,'            Recipe recipe = null; foreach (var row in Recipes)', '''            string command = "PrepareRecipe|" + id;
            var fields = id.Split('|');
            id = fields[0];
            Recipe recipe = null; foreach (var row in Recipes)''')
patch(pp,'string command = "PrepareRecipe|" + id; var input = part.ParentEntity;', 'var input = part.ParentEntity;')
patch(pp,'if (recipe == null || !part.Allows(recipe)', 'if (recipe == null || fields.Length != (recipe.Partner == null ? 1 : 2) || !part.Allows(recipe)')
patch(pp,'            bool prepared = PreparationActions.Transform', '''            var pack = actor?.GetPart<InventoryPart>();
            var partner = recipe.Partner == null ? null : pack?.Objects.FirstOrDefault(item => item?.BlueprintName == recipe.Partner
                && !string.IsNullOrEmpty(item.ID) && PreparationActions.Escaped(item) == fields[1]);
            bool InputsReady() => recipe.Partner == null || partner != null && zone != null
                && partner.BlueprintName == recipe.Partner && UsableStock(actor, input) && UsableStock(actor, partner)
                && !LooseStock.ListedInGroundedInventory(zone, partner, actor) && !LooseStock.ListedInGroundedInventory(zone, input, actor)
                && pack.Objects.Count(i => i?.ID == partner.ID) == 1 && pack.Objects.Count(i => i?.ID == input.ID) == 1;
            bool prepared = PreparationActions.Transform''')
patch(pp,'() => SeedPart.Factory == factory && part.RecipeIds', '() => InputsReady() && SeedPart.Factory == factory && part.RecipeIds')
patch(pp,'PanelRecipe => PackableFixturePart.IsStructure(product)\n                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 1 }', '''PanelRecipe or DoorRecipe => PackableFixturePart.IsStructure(product)
                        && PackableFixturePart.IsDoorway(product) == (id == DoorRecipe) && !product.HasPart<DoorPart>()
                        && product.GetPart<PhysicsPart>() is { Takeable: true, Solid: false } physics && physics.Weight == recipe.Units''')
patch(pp,'+ MadeNote(factory, recipe.Output) + ".");','''+ (partner == null ? "" : " and 1 " + InventoryPart.GetUnitDisplayName(partner))
                    + MadeNote(factory, recipe.Output) + ".", partner);''')
patch(req,'                    && (!PreparationRecipeService.UsesSoundTimber(id) || PreparationRecipeService.SoundTimberReady(item)));','''                    && (!PreparationRecipeService.UsesSoundTimber(id) || PreparationRecipeService.SoundTimberReady(item))
                    && (preparation.Partner == null || PreparationRecipeService.AssemblyStock(item)));
                if (preparation.Partner != null)
                    Match(Name(preparation.Partner), item => item.BlueprintName == preparation.Partner
                        && PreparationRecipeService.AssemblyStock(item) && (action.RecipePartner == null || item == action.RecipePartner));''')
patch(cat,'$"Uses {recipe.Units} × {Label(recipe.Input)}."','$"Uses {recipe.Units} × {Label(recipe.Input)}"\n                    + (recipe.Partner == null ? "" : " and 1 × " + Label(recipe.Partner)) + "."')
patch(ef,'                "TimberWallPanel" =>','''                "HingedTimberDoor" => "Set it in a gap. Walk through when open. Close it to block movement and sight.",
                "TimberWallPanel" =>''')

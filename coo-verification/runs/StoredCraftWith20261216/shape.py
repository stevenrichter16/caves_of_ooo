from pathlib import Path
base=Path('Assets/Scripts')
ui=base/'Presentation/UI'
g=base/'Gameplay'
inv=g/'Inventory'
def edit(p,old,new):
 t=p.read_text()
 assert t.count(old)==1,(p,old[:94])
 p.write_text(t.replace(old,new))
p=inv/'InventoryPart.cs'
edit(p,'internal bool AddStorageWithdrawal(Entity item, out Entity recipient) => AddObjectCore(item, true, out recipient);','''internal bool AddStorageWithdrawal(Entity item, bool keepTogether, out Entity recipient)
            => AddObjectCore(item, true, out recipient, wholeStackOnly: keepTogether);''')
edit(p,'out Entity recipient, bool merge = true)', 'out Entity recipient, bool merge = true, bool wholeStackOnly = false)')
edit(p,'''                        && (!deferCapacity || existingStacker.StackCount > 0)''','''                        && (!deferCapacity || existingStacker.StackCount > 0)
                        // Do not split an explicitly chosen crafting input into
                        // a full stack and an unusable remainder.
                        && (!wholeStackOnly || (long)existingStacker.StackCount + itemStacker.StackCount <= existingStacker.MaxStack)''')
p=inv/'CarriedStorage.cs'
edit(p,'internal static bool TryWithdraw(Entity actor, Entity vessel, Entity item, Zone zone,','internal static bool TryWithdrawForCraft(Entity actor, Entity vessel, Entity item, Zone zone,')
edit(p,'=> Move(actor, vessel, item, zone, false, out recipient, out failure);','=> Move(actor, vessel, item, zone, false, out recipient, out failure, keepTogether: true);')
edit(p,'''out Entity recipient, out string failure)
        {
            var command = new StorageTransfer(vessel, item, depositing);''','''out Entity recipient, out string failure, bool keepTogether = false)
        {
            var command = new StorageTransfer(vessel, item, depositing, keepTogether);''')
edit(p,'readonly bool depositing;', 'readonly bool depositing, keepTogether;')
edit(p,'public StorageTransfer(Entity vessel, Entity item, bool depositing)', 'public StorageTransfer(Entity vessel, Entity item, bool depositing, bool keepTogether)')
edit(p,'this.depositing = depositing;', 'this.depositing = depositing;\n                this.keepTogether = keepTogether;')
edit(p,'pack.AddStorageWithdrawal(item, out Recipient)','pack.AddStorageWithdrawal(item, keepTogether, out Recipient)')
edit(ui/'InventoryUI.PackRecipes.cs','!CarriedStorage.TryWithdraw(PlayerEntity, source.Vessel','!CarriedStorage.TryWithdrawForCraft(PlayerEntity, source.Vessel')
p=g/'Items/SaltCuring.cs'
edit(p, 'private static bool FreeToCure(Entity item)', 'internal static bool FreeToCure(Entity item)')
p=g/'Alchemy/BrineDistillation.cs'
edit(p,'''            && item.ID != actor.ID
            && item.Parts.Count(p => p is LiquidVesselPart) == 1''','''            && item.ID != actor.ID && SuitableVessel(item);

        // Preview the use of a stored flask without granting a payment path.
        internal static bool FitsRecipe(Entity item, bool keepCrust)
        {
            if (!SuitableVessel(item)) return false;
            var vessel = item.GetPart<LiquidVesselPart>();
            return BrineMeasures(vessel) > 0 || EmptyReceiver(vessel, keepCrust ? CrustWater : Water);
        }

        static bool SuitableVessel(Entity item) => item != null && (item.GetPart<StackerPart>()?.StackCount ?? 1) == 1
            && item.Parts.Count(p => p is LiquidVesselPart) == 1''')
p=g/'Alchemy/ProofingPressActions.cs'
edit(p,'''        internal static LiquidVesselPart CompatibleFlask(Entity actor, Entity item, ProofingElement element, int units = 0)
        {''','''        internal static LiquidVesselPart CompatibleFlask(Entity actor, Entity item, ProofingElement element, int units = 0)
            => WorldResourceActions.Carried(actor, item) ? FlaskForRecipe(item, element, units) : null;

        internal static LiquidVesselPart FlaskForRecipe(Entity item, ProofingElement element, int units)
        {''')
edit(p, 'if (!WorldResourceActions.Carried(actor, item) || (stack != null && stack.StackCount != 1)) return null;', 'if (stack != null && stack.StackCount != 1) return null;')
p=g/'Preparation/MineralPreparationPart.cs'
edit(p, 'internal static bool AcceptsForRecipe(Entity actor, Entity item, string mineral) =>\n            Modification(mineral) is { } modification && Compatible(actor, item, modification, "Enhancement" + mineral);', '''internal static bool FitsRecipe(Entity item, string mineral) =>
            Modification(mineral) is { } modification && Fits(item, modification, "Enhancement" + mineral);''')
edit(p, 'PreparationActions.Carried(actor, item) && (item.GetPart<StackerPart>()?.StackCount ?? 1) == 1','''PreparationActions.Carried(actor, item) && Fits(item, modification, enhancement);

        static bool Fits(Entity item, MineralInfusionTinkerModification modification, string enhancement) =>
            (item.GetPart<StackerPart>()?.StackCount ?? 1) == 1''')
p=inv/'PackRecipeRequirements.cs'
edit(p, '                case "cure" when id == SaltCuring.Recipe:', '''                case "cure" when id == SaltCuring.Recipe:
                    if (_probe != null)
                    {
                        _matches = SaltCuring.FreeToCure(_probe)
                            && (_probe.BlueprintName == SaltCuring.Salt || SaltCuring.Accepts(_factory, _probe));
                        break;
                    }''')
edit(p, 'Match("Compatible equipment", item => MineralPreparationPart.AcceptsForRecipe(_actor, item, key));','''Match("Compatible equipment", item => (_probe != null || PreparationActions.Carried(_actor, item))
                        && MineralPreparationPart.FitsRecipe(item, key));''')
edit(p, 'ProofingPressActions.CompatibleFlask(_actor, _probe, element, needed)', 'ProofingPressActions.FlaskForRecipe(_probe, element, needed)')
edit(p,'''BrineDistillation.BrineMeasures(_actor, _probe) > 0
                        || BrineDistillation.CanReceive(_actor, _probe, id == "distill-crust")''','''BrineDistillation.FitsRecipe(_probe, id == "distill-crust")''')

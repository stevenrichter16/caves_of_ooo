using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;

namespace CavesOfOoo.Rendering
{
    /// <summary>Explicit inspection snapshots. These queries never execute item actions,
    /// apply effects, advance a clock or predict callback approval. Callers revalidate on use.</summary>
    public static class InventoryDecisionDetails
    {
        internal static bool Owned(Entity actor, Entity item)
        {
            var pack = actor?.GetPart<InventoryPart>(); var p = item?.GetPart<PhysicsPart>();
            if (pack == null || pack.ParentEntity != actor || p == null || p.ParentEntity != item
                || item.SpatialZone != null || (item.GetPart<StackerPart>()?.StackCount ?? 1) <= 0) return false;
            return (pack.Objects.Contains(item) && p.InInventory == actor && p.Equipped == null)
                || (pack.EquippedItems.Values.Contains(item) && p.Equipped == actor && p.InInventory == null);
        }
        internal static bool VisibleOwner(Zone zone, Entity item)
        {
            if (item == null || zone == null) return false;
            var cell = zone.GetEntityCell(item); var p = item?.GetPart<PhysicsPart>(); var r = item?.GetPart<RenderPart>();
            return cell != null && cell.ParentZone == zone && cell.IsVisible && cell.Explored && cell.Objects.Contains(item)
                && item.SpatialZone == zone && p != null && p.ParentEntity == item && p.InInventory == null && p.Equipped == null
                && r != null && r.ParentEntity == item && r.Visible && (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0;
        }
        static bool ActorHere(Entity actor, Zone zone) => actor != null && zone != null && actor.SpatialZone == zone
            && zone.GetEntityCell(actor)?.Objects.Contains(actor) == true;
        static bool Near(Entity actor, Zone zone, Entity item)
        {
            if (!ActorHere(actor, zone) || !VisibleOwner(zone, item)) return false;
            var a = zone.GetEntityCell(actor); var b = zone.GetEntityCell(item);
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) <= 1;
        }
        static string Units(Entity item) { int count = item?.GetPart<StackerPart>()?.StackCount ?? 1; return count + (count == 1 ? " unit" : " units"); }
        static string Weight(Entity item) => Units(item) + ". Weight per unit: " + HandlingService.GetWeight(item)
            + ". Total weight: " + InventoryPart.GetItemWeight(item) + ".";
        static string Signed(int value) => (value >= 0 ? "+" : "") + value;
        static string BaseItem(Entity item)
        {
            var examine = item.GetPart<ExaminablePart>();
            if (examine != null) return examine.BuildExamineLine();
            string text = item.GetDisplayName();
            if (ItemExamineService.TryDescribeDetails(item, out string details)) text += "\n\n" + details;
            return text;
        }
        public static string Item(Entity actor, Entity item)
        {
            if (!Owned(actor, item)) return null;
            var lines = new List<string> { BaseItem(item), "", Handling(actor, item) };
            if (item.GetPart<FoodPart>() is { } food)
            {
                var context = FoodContext(actor, food);
                lines.Add(context.Details);
                lines.Add(context.MealChange);
            }
            if (item.HasPart<TinkerItemPart>() || item.HasPart<MeleeWeaponPart>()) lines.Add(Disassembly(actor, item));
            return string.Join("\n", lines.Where(s => !string.IsNullOrEmpty(s)));
        }
        internal static bool CanInspectLoot(Entity actor, Zone zone, Entity item, Entity sourceContainer, Cell offeredCell = null)
        {
            if (!ActorHere(actor, zone) || item == null) return false;
            if (sourceContainer == null)
            {
                // Only an explicitly opened pile grants a view of a neighbor.
                // Movement to another reachable cell invalidates the original row.
                if (offeredCell != null)
                    return item != actor && zone.GetEntityCell(item) == offeredCell && Near(actor, zone, item)
                        && item.GetPart<PhysicsPart>().Takeable;
                return VisibleOwner(zone, item) && zone.GetEntityCell(actor) == zone.GetEntityCell(item);
            }
            var container = sourceContainer.GetPart<ContainerPart>(); var physics = item.GetPart<PhysicsPart>();
            return Near(actor, zone, sourceContainer) && container?.ParentEntity == sourceContainer && !container.IsLocked
                && container.AllowsCleanAccess && container.Contents.Contains(item) && physics?.ParentEntity == item
                && physics.InInventory == sourceContainer && physics.Equipped == null && item.SpatialZone == null
                && item.GetPart<RenderPart>() is { Visible: true } render && render.ParentEntity == item
                && (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0;
        }
        public static string Loot(Entity actor, Zone zone, Entity item, Entity sourceContainer)
        {
            return LootFromSource(actor, zone, item, sourceContainer, null);
        }
        internal static string LootFromSource(Entity actor, Zone zone, Entity item, Entity sourceContainer, Cell offeredCell)
        {
            if (!CanInspectLoot(actor, zone, item, sourceContainer, offeredCell)) return null;
            return BaseItem(item) + "\n\n" + Weight(item) + "\n" + HandlingFacts(actor, item, zone, sourceContainer);
        }
        public static string Handling(Entity actor, Entity item)
        {
            if (!Owned(actor, item) && !VisibleOwner(actor?.SpatialZone, item)) return null;
            return Weight(item) + "\n" + HandlingFacts(actor, item);
        }
        static string HandlingFacts(Entity actor, Entity item, Zone pickupZone = null, Entity sourceContainer = null)
        {
            var lines = new List<string>();
            var pack = actor.GetPart<InventoryPart>();
            bool owned = Owned(actor, item);
            bool storage = CarriedStorage.UsesCarriedContents(item);
            if (pack != null)
                AddPackProjection(lines, actor, item, pack, owned, storage, pickupZone, sourceContainer);
            if (storage)
            {
                lines.Add("The vessel and its contents count toward your pack weight.");
                if (!owned) lines.Add(CarriedStorage.CanAcceptNewLoad(pack, item)
                    ? "The loaded vessel fits your carry limit." : "The loaded vessel exceeds your carry limit or cannot be weighed.");
            }
            else
            {
                bool lift = HandlingService.CanLift(actor, item, out var liftReason);
                lines.Add("Lift Strength: " + HandlingService.GetLiftStrengthRequirement(item) + "; yours: " + actor.GetStatValue("Strength") + ".");
                if (!lift) lines.Add("This item cannot be carried now. " + liftReason);
            }
            lines.Add("Grip: " + (HandlingService.GetGripType(item) == GripType.TwoHand ? "two hands." : "one hand."));
            if (storage && !HandlingService.IsThrowable(item)) lines.Add("This vessel cannot be thrown.");
            else if (HandlingService.CanThrow(actor, item, out var throwReason))
                lines.Add("Throw range: " + HandlingService.GetThrowRange(actor, item) + " cells. Throw Strength: " + HandlingService.GetThrowStrengthRequirement(item) + ".");
            else lines.Add(throwReason);
            if (DragRules.CanDrag(actor, item) == DragVerdict.Ok) lines.Add("You can haul this load from beside it; use its interaction menu.");
            return string.Join("\n", lines.Where(s => !string.IsNullOrEmpty(s)));
        }
        static void AddPackProjection(List<string> lines, Entity actor, Entity item, InventoryPart pack,
            bool owned, bool storage, Zone pickupZone, Entity sourceContainer)
        {
            int carried = pack.GetCarriedWeight();
            int weight = InventoryPart.GetItemWeight(item);
            if (carried == int.MaxValue || weight == int.MaxValue)
            {
                lines.Add("Pack weight unavailable.");
                return;
            }
            int limit = storage ? CarriedStorage.CombinedWeightLimit(pack) : pack.MaxWeight;
            string capacity = limit >= 0 ? "/" + limit : "";
            lines.Add($"Current pack: {carried}{capacity} lb.");
            long after = (long)carried + (owned ? 0 : weight);
            if (!owned)
            {
                int units = item.GetPart<StackerPart>()?.StackCount ?? 1;
                string load = units > 1 ? $"Pack with all {units}" : "Pack with this item";
                bool overLimit = limit >= 0 && after > limit;
                string limitName = storage ? "carry limit" : "hard capacity";
                string excess = overLimit ? $" ({after - limit} lb over {limitName})" : "";
                lines.Add($"{load}: {after}{capacity} lb{excess}.");
                if (overLimit && pickupZone != null && TakeOneCommand.CanOffer(actor, pickupZone, item, sourceContainer))
                {
                    long withOne = (long)carried + Math.Max(0, HandlingService.GetWeight(item));
                    lines.Add($"Take one: your pack would weigh {withOne}{capacity} lb.");
                }
            }
            int burden = pack.GetMaxCarryWeight();
            if (burden >= 0)
                lines.Add(after > burden ? $"Above the {burden} lb burden threshold." : $"Burden threshold: {burden} lb.");
        }

        public static string Container(Entity actor, Zone zone, Entity containerOwner, Entity item)
        {
            if (!Owned(actor, item) || !Near(actor, zone, containerOwner)) return null;
            var box = containerOwner.GetPart<ContainerPart>();
            if (box == null || box.ParentEntity != containerOwner) return null;
            if (box.RepairAccessFailure(actor, zone) is string repairFailure) return repairFailure;
            if (box.IsLocked) return containerOwner.GetDisplayName() + " is locked. Contents are unavailable.";
            string header = containerOwner.GetDisplayName() + " - entries: " + box.Contents.Count + "/" + (box.MaxItems < 0 ? "unlimited" : box.MaxItems.ToString()) + ".\n" + Weight(item);
            bool full = box.MaxItems >= 0 && box.Contents.Count >= box.MaxItems;
            if (!full) return header + "\nThere is room for this item. Transfer rechecks current state.";
            var stack = item.GetPart<StackerPart>(); long remaining = stack?.StackCount ?? 1;
            if (stack != null)
                foreach (var current in box.Contents)
                {
                    var existing = current?.GetPart<StackerPart>();
                    if (existing != null && existing.CanStackWith(item)) remaining -= Math.Max(0, existing.MaxStack - existing.StackCount);
                }
            return header + (remaining <= 0 ? "\nThe entire stack can merge without a new entry." : "\nContainer is full; this stack needs a new entry.");
        }

        internal static string CashLimitText(bool buying, int stock, (int Budget, int Units, bool ReceiverLimited) limit)
        {
            if (limit.Units >= stock) return "";
            string amount = limit.Budget == 1 ? "1 dram" : limit.Budget + " drams";
            if (limit.ReceiverLimited)
                return (buying ? "The trader's purse" : "Your purse") + " can receive only " + amount + ".";
            string payer = buying ? "You" : "The trader";
            return limit.Units == 0
                ? payer + " cannot afford " + (stock > 1 ? "this lot" : "this item") + " (" + amount + " on hand)."
                : payer + " can afford " + limit.Units + " of " + stock + " (" + amount + " on hand).";
        }

        internal static string Pieces(Entity actor, Entity trader, BarterDeal.PieceLot lot, int? marked, int count)
        {
            var item = lot.At(0);
            if (!Owned(lot.Buying ? trader : actor, item)) return null;
            int chosen = marked ?? count;
            string unit = Tender.For(trader) == TenderKind.Barter ? " value" : " drams";
            string action = marked.HasValue ? "In offer" : lot.Buying ? "Buy" : "Sell";
            string source = lot.Buying ? "the merchant" : "your pack";
            string text = BaseItem(item) + $"\n\n{action} {chosen} of {lot.Count} from {source}."
                + $"\n{lot.UnitPrice}{unit} each. Total {lot.Price(chosen)}{unit}."
                + $"\n{chosen * InventoryPart.GetItemWeight(item)} lb. Each piece can be placed separately.";
            if (marked.HasValue) return text + "\nReview your full offer before paying.";
            var limit = lot.CashLimit(actor, trader);
            if (limit.Units < lot.Count) text += "\n" + CashLimitText(lot.Buying, lot.Count, limit);
            return text;
        }

        internal static string TradeLoanTerms(Entity item)
        {
            var loan = item?.GetPart<RentalPart>();
            if (loan == null) return null;
            if (loan.InkPaid < 0 || string.IsNullOrEmpty(loan.LessorBlueprintName)) return "On loan. Cannot be traded.";
            string lender = loan.LessorBlueprintName == "Quartermaster" ? "a quartermaster" : "the lender";
            return $"On loan. Return it to {lender} for {RentalSystem.GetRefund(loan.InkPaid)} Ink back.";
        }

        // Match the load preview for a partial stack or several identical pieces.
        internal static long TradeWeight(Entity item, int count)
            => (long)Math.Max(0, HandlingService.GetWeight(item)) * Math.Max(0, count);

        internal static string SaltPriceNote(Entity trader, Entity item)
        {
            double value = RegionalValue.Modifier(item, trader);
            if (value < 1) return "Nearby salt pans lower its value here";
            if (value > 1) return "Distance from the salt pans raises its value here";
            return null;
        }

        public static string Trade(Entity actor, Entity trader, Entity item, bool buying, int? markedCount = null, int? selectedCount = null,
            BarterDeal deal = null)
        {
            if (actor == null || trader == null || !Owned(buying ? trader : actor, item)) return null;
            string description = item.GetPart<ShelterPlanPart>() is { } plan
                ? item.GetDisplayName() + "\nPlan only. Read it in your pack for the " + plan.Dimensions + " layouts.\n\n" + plan.PackingList(actor)
                : BaseItem(item);
            if (buying && MerchantStockService.WorkshopNote(trader, item) is string note)
                description = note + ".\n" + description;
            if (TradeLoanTerms(item) is string loan) return description + "\n\n" + Weight(item) + "\n" + loan;
            if (SaltPriceNote(trader, item) is string local) description += "\n" + local + ".";
            double perf = TradeSystem.GetTradePerformance(actor);
            if (markedCount.HasValue)
            {
                bool barter = Tender.For(trader) == TenderKind.Barter;
                string tender = barter ? " value" : " drams";
                deal ??= new BarterDeal(actor, trader);
                int unitPrice = deal.QuoteLine(item, buying, 1);
                int count = markedCount.Value;
                int total = deal.QuoteLine(item, buying, count);
                return description + "\n\n" + (buying ? "Take from merchant" : "Give from your pack")
                    + $"\nIn offer: {count} of {BarterDeal.Units(item)}. {TradeWeight(item, count)} lb marked.\n"
                    + Weight(item) + "\nFor one: " + unitPrice + tender + ".\nMarked line: " + total + tender + "."
                    + Shelf(trader, item, Math.Max(1, count), buying)
                    + "\nReview the balance of the whole offer before confirming.";
            }
            int available = Math.Max(1, BarterDeal.Units(item));
            int selected = Math.Clamp(selectedCount ?? available, 1, available);
            int price = buying ? TradeSystem.GetBuyPrice(item, perf, trader, selected) : TradeSystem.GetSellPrice(item, perf, trader, selected);
            int purse = TradeSystem.GetDrams(actor);
            long after = (long)purse + (buying ? -price : price);
            var limit = TradeSystem.GetCashLimit(actor, trader, item, buying);
            string limitText = CashLimitText(buying, available, limit);
            string funds = $"Drams after: {after}.";
            if (price > limit.Budget)
            {
                int missing = price - limit.Budget;
                string drams = missing == 1 ? "dram" : "drams";
                funds = limit.ReceiverLimited ? $"Payment exceeds purse space by {missing} {drams}."
                    : buying ? $"Need {missing} more {drams}." : $"The trader needs {missing} more {drams}.";
            }
            if (limitText.Length > 0) funds += "\n" + limitText;
            var pack = actor.GetPart<InventoryPart>();
            long load = TradeWeight(item, selected);
            long weight = (pack?.GetCarriedWeight() ?? 0L) + (buying ? 1L : -1L) * load;
            string quantity = selected == available ? "the entire stack: " + Units(item) : $"{selected} of {available}. {load} lb selected";
            return description + "\n\n" + (buying ? "Buy " : "Sell ") + quantity + ".\n"
                + Weight(item) + "\nPrice: " + price + " drams." + Shelf(trader, item, selected, buying) + "\nDrams now: " + purse + ". " + funds + "\n"
                + (price <= limit.Budget ? "Pack weight after: " : "Pack weight if funded: ") + weight + "."
                + (pack != null && pack.GetMaxCarryWeight() >= 0 && weight > pack.GetMaxCarryWeight() ? "\nThis leaves you overburdened." : "")
                + (pack != null && pack.MaxWeight >= 0 && weight > pack.MaxWeight ? "\nAbove your inventory's hard capacity." : "")
                + "\nCurrent quote only; the trade rechecks price, stock and permission.";
        }
        static string Shelf(Entity trader, Entity item, int count, bool buying)
            => ShelfPrice.Describe(trader, item, count, buying) is { } why ? "\n" + why : "";
        public static string Haul(Entity actor, Zone zone)
        {
            var grip = actor?.GetPart<DragPart>(); var load = grip?.Dragged;
            if (!ActorHere(actor, zone) || grip?.ParentEntity != actor || !VisibleOwner(zone, load)
                || load.GetPart<DraggedPart>()?.Dragger != actor || load.GetPart<DraggedPart>()?.ParentEntity != load) return null;
            return "Hauling " + load.GetDisplayName() + " (Speed -" + grip.AppliedPenalty + "). C: load menu / let go.";
        }
        public static string Status(Entity actor)
        {
            if (actor == null) return null;
            var effects = actor.GetPart<StatusEffectsPart>()?.GetAllEffects();
            return "Current effects\n\n" + (effects == null || effects.Count == 0 ? "No current effects." : string.Join("\n\n", effects.Where(e => e != null).Select(EffectDescriber.Describe)));
        }
        public static string Surface(Zone zone, Cell cell, Entity viewer = null, bool includeGroundSummary = true)
        {
            if (zone == null || cell == null || cell.ParentZone != zone || zone.GetCell(cell.X, cell.Y) != cell || !cell.IsVisible || !cell.Explored) return null;
            var state = zone.TileState.Get(cell.X, cell.Y); if (state == null) return null;
            var lines = new List<string>();
            // Wicking still needs a disclosed ground state when the caller already printed it.
            string ground = CellStatusReadout.GroundLine(zone, cell);
            if (includeGroundSummary && ground != null) lines.Add(ground);
            var seen = new HashSet<string>();
            foreach (var layer in state.Coatings.Concat(state.Residues))
            {
                if (!seen.Add(layer.Id)) continue;
                var def = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(layer.Id) : null; if (def == null) continue;
                var facts = new List<string>();
                if (def.Slippery) facts.Add(Math.Max(0, Math.Min(100, def.SlipChance)) + "% slip chance on a step; a clear neighboring landing is still required");
                if (def.Conductivity >= LiquidCoveredEffect.CONDUCTIVITY_AMPLIFY_THRESHOLD) facts.Add("conducts and amplifies electrical damage while coated");
                if (def.Combustibility >= LiquidCoveredEffect.COMBUSTIBLE_AMPLIFY_THRESHOLD) facts.Add("makes fire more dangerous while coated");
                if (def.FireDampen > 0) facts.Add("dampens fire damage by " + def.FireDampen + "% while coated");
                if (def.PerTurnDamage?.Amount > 0) facts.Add(def.PerTurnDamage.Amount + " " + def.PerTurnDamage.Type + " damage per turn while the coat persists");
                if (def.Sticky) facts.Add("sticky on contact");
                foreach (var mod in (def.StatModifiers ?? new List<LiquidStatMod>()).Concat(def.ResistanceModifiers ?? new List<LiquidStatMod>()))
                    if (mod.Delta != 0) facts.Add(mod.Stat + " " + Signed(mod.Delta) + " while coated");
                int own = facts.Count; LiquidWords.AppendStrange(def, facts);
                for (int i = own; i < facts.Count; i++) facts[i] += " while coated";
                if (facts.Count > 0) lines.Add((def.DisplayName ?? def.Id) + ": " + string.Join("; ", facts) + ".");
                if (ground != null && MaterialFieldActions.CanWickGround(viewer, zone, cell, layer.Id))
                    lines.Add("Wick this thin " + TileStateCatalog.DisplayName(layer.Id) + " film with one prismreed pith from the ground actions.");
            }
            return lines.Count == 0 ? null : string.Join("\n\n", lines);
        }
        // A free snapshot of the rig's refit branch. Rebuild from the same resolved
        // component metadata as TryReforge, without creating entities or firing hooks.
        internal static string FieldRigRefit(Entity actor, Entity rig, Zone zone, string command)
        {
            if (command != "CraftKit" && command != "ReforgeWeapon") return "";
            var marks = CraftingMarkPart.CollectMarked(actor);
            if (command == "CraftKit" && (marks.Weapons.Count != 1 || marks.Components.Count != 1)) return "";
            const string unavailable = "Refit preview unavailable: pick one available forged weapon and one replacement component.\n\n";
            if (marks.Weapons.Count != 1 || marks.Components.Count != 1 || !ForgeWorkReceipt.Near(actor,rig,zone)) return unavailable;
            var weapon = marks.Weapons[0]; var component = marks.Components[0]; var inventory = actor?.GetPart<InventoryPart>();
            var assembly = weapon.GetPart<WeaponAssemblyPart>(); var replacement = component.GetPart<WeaponComponentPart>();
            if (!WeaponCraftingOperation.CanTransform(inventory,weapon) || !inventory.CanConsumeOne(component)
                || assembly?.ParentEntity != weapon || weapon.GetPart<MeleeWeaponPart>()?.ParentEntity != weapon
                || replacement?.ParentEntity != component || weapon == component) return unavailable;
            string displaced = assembly.GetBlueprintForSlot(replacement.Slot);
            var planned = new WeaponAssemblyPart { BladeBlueprint=assembly.BladeBlueprint, HaftBlueprint=assembly.HaftBlueprint, BindingBlueprint=assembly.BindingBlueprint };
            planned.SetBlueprintForSlot(replacement.Slot,component.BlueprintName);
            var blade = RefitComponent(planned.BladeBlueprint); var haft = RefitComponent(planned.HaftBlueprint); var binding = RefitComponent(planned.BindingBlueprint);
            var factory = ForgePart.Factory;
            if (blade == null || haft == null || binding == null || string.IsNullOrEmpty(displaced)
                || factory == null || !factory.Blueprints.TryGetValue(displaced,out var old)) return unavailable;
            var preview = WeaponForgingService.PreviewForge(blade,haft,binding);
            if (weapon.HasTag(SharpTinkerModification.ModTag))
            { preview.PenBonus += SharpTinkerModification.PenetrationBonus; preview.DisplayName = SharpTinkerModification.Adjective + " " + preview.DisplayName; }
            string returned = old.Parts.TryGetValue("Render",out var render) && render.TryGetValue("DisplayName",out string name) ? name : displaced;
            return "Refit one weapon\n" + Forge(preview)
                + "\nConsume: 1 " + InventoryPart.GetUnitDisplayName(component) + ".\nReturn: 1 " + returned + "."
                + ((weapon.GetPart<WeaponTemperPart>()?.TemperCount ?? 0)>0 ? "\nCurrent temper is removed; its recorded maximum-HP penalty is restored, without healing current HP." : "")
                + "\nExisting permanent modifications stay. Other picked brews are not used by this refit."
                + "\nOne successful refit takes one action. Availability and capacity are checked again when you act.\n\n";
        }
        static WeaponComponentPart RefitComponent(string blueprint)
        {
            var factory = ForgePart.Factory;
            if (factory == null || string.IsNullOrEmpty(blueprint) || !factory.Blueprints.TryGetValue(blueprint,out var bp)
                || !bp.Parts.TryGetValue("WeaponComponent",out var fields)) return null;
            string Text(string key) => fields.TryGetValue(key,out var value) ? value : "";
            int Number(string key,int fallback=0) => int.TryParse(Text(key),System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,out int value) ? value : fallback;
            return new WeaponComponentPart { Slot=Text("Slot"), BaseDamage=Text("BaseDamage"), PenBonus=Number("PenBonus"),
                HitBonus=Number("HitBonus"), MaxStrengthBonus=Number("MaxStrengthBonus",-1), Attributes=Text("Attributes"),
                OnHitEffectSpec=Text("OnHitEffectSpec"), NameFragment=Text("NameFragment") };
        }
        public static string Forge(ForgePreview preview)
        {
            if (!preview.IsComplete) return "Forge result\n\nPick " + preview.Missing + " to finish the weapon.";
            var lines = new List<string> { preview.DisplayName, "Family: " + preview.FamilyDisplayName, "Damage: " + preview.BaseDamage + " per penetration.",
                "Penetration: " + Signed(preview.PenBonus), "Hit: " + Signed(preview.HitBonus), "Strength cap: " + (preview.MaxStrengthBonus < 0 ? "legacy uncapped" : preview.MaxStrengthBonus.ToString()), "Attributes: " + preview.Attributes };
            foreach (var spec in OnHitEffectSpec.Parse(preview.OnHitEffectsRaw))
            {
                var effect = OnHitEffectFactory.Create(spec, null, new System.Random(0));
                lines.Add("On damaging hit (target may resist), " + Math.Max(0, Math.Min(100, spec.ChancePercent)) + "%: "
                    + (effect == null ? "unknown effect " + spec.EffectName : EffectDescriber.Describe(effect)));
            }
            return string.Join("\n", lines);
        }
        public static string Brew(BrewPreview preview)
        {
            if (!preview.IsValid) return "Brew result\n\n" + preview.Reason;
            var lines = new List<string> { preview.DisplayName, "Form: " + preview.Form };
            foreach (var value in preview.Effects ?? Array.Empty<BrewPropertyAmount>())
            {
                if (string.Equals(value.Property, BrewingService.HealingEffectName, StringComparison.OrdinalIgnoreCase))
                    lines.Add("Heals " + Math.Max(1, value.Potency) + "d4 HP immediately.");
                else
                {
                    var effect = TonicEffectFactory.Create(value.Property, 0, "", value.Potency, null);
                    lines.Add(effect == null ? "Unknown effect: " + value.Property : EffectDescriber.Describe(effect));
                }
            }
            lines.Add(preview.Form == "Throwable" ? "Shatters over the target and neighboring cells; companions can be affected."
                : preview.Form == "Coating" ? "Quench a weapon at a forge." : preview.Form == "Food" ? "Eaten when used." : "Used as a tonic; the produced item's details describe delivery.");
            return string.Join("\n", lines);
        }
        public static string Modification(Entity item, TinkerRecipe recipe)
        {
            if (item == null || recipe == null) return null;
            return item.GetDisplayName() + "\n\n" + recipe.Description + "\nCost: " + (recipe.Cost ?? "-") + "."
                + (string.IsNullOrWhiteSpace(recipe.Ingredient) ? "" : " Ingredient: " + recipe.Ingredient + ".")
                + "\n" + TinkerModificationPreview.Describe(item, recipe.Blueprint);
        }
        public static string Disassembly(Entity actor, Entity item)
        {
            if (!Owned(actor, item)) return "Disassembly unavailable: you no longer have this item.";
            if (actor.GetPart<BitLockerPart>() == null) return GearDismantling.Summary(item);
            return TinkeringService.TryDescribeDisassemblyYield(item, out string bits, out string reason)
                ? "Disassemble one unit for <" + bits + ">. The item is destroyed; recovery is deliberately partial."
                : "Disassembly unavailable: " + reason;
        }
        public static string Food(Entity actor, Entity item)
        {
            var food = item?.GetPart<FoodPart>(); if (food == null || !Owned(actor, item)) return null;
            var context = FoodContext(actor, food);
            return item.GetDisplayName() + "\n" + FoodOverview(food, context.MealChange) + "\n" + context.Details;
        }

        internal static string FoodOverview(FoodPart food, string mealChange)
        {
            string eating = "Eat one unit." + (string.IsNullOrWhiteSpace(food.Healing) ? "" : " Heals " + food.Healing + " HP.");
            string meal = mealChange == null ? FoodPart.DescribeMeal(food)
                : FoodPart.DescribeMeal(food.MealStat, food.MealBonus, food.MealDuration, mealChange);
            return string.IsNullOrEmpty(meal) ? eating : eating + "\n" + meal;
        }

        internal static (string Details, string MealChange) FoodContext(Entity actor, FoodPart food)
        {
            var hp = actor.GetStat("Hitpoints"); string text = hp == null ? "" : "HP missing: " + Math.Max(0, hp.Max - hp.Value) + ". Healing rolls are capped at your maximum HP.";
            if (!PreparedMealEffect.Valid(food.MealStat, food.MealBonus, food.MealDuration)) return (text, null);
            var current = actor.GetPart<StatusEffectsPart>()?.GetAllEffects().OfType<PreparedMealEffect>()
                .FirstOrDefault(effect => effect.Owner == actor && effect.Duration != 0);
            if (current == null) return (text, null);
            string change = current.StatName == food.MealStat && current.Bonus == food.MealBonus
                ? "This refreshes your current meal." : "This replaces your current meal.";
            return (text + "\nCurrent meal: " + current.Describe(), change);
        }
    }

    public static class InventoryBrowseQuery
    {
        /// <summary>Literal search of the retained public snapshot. No live item,
        /// action or description providers are invoked by matching.</summary>
        public static bool MatchesDisplay(InventoryScreenData.ItemDisplay item, string query)
            => item != null && (string.IsNullOrEmpty(query) || ((item.Name ?? "") + " " + (item.State ?? ""))
                .IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Literal display-name filter. Input order and owner state remain unchanged.</summary>
        public static List<Entity> Filter(IEnumerable<Entity> items, string query)
        {
            var result = new List<Entity>(); if (items == null) return result;
            foreach (var item in items) if (item != null && (string.IsNullOrEmpty(query)
                || item.GetDisplayName().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)) result.Add(item);
            return result;
        }
    }
}

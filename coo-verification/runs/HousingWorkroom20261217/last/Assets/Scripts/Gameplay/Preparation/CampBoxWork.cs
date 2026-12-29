using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>An explicitly selected, adjacent own box. No remote, nested or town supplies.</summary>
    internal sealed class MaterialProcessStock
    {
        internal readonly Entity Box;
        internal readonly ContainerPart Container;
        readonly Entity actor;readonly Zone zone;readonly Cell actorCell,boxCell;
        readonly Part[] parts;readonly InstallationMarkerPart marker;readonly InstallablePart install;
        readonly string id,installation;readonly int revision;
        MaterialProcessStock(Entity actor,Entity box,Zone zone)
        {
            this.actor=actor;Box=box;this.zone=zone;Container=box.GetPart<ContainerPart>();
            actorCell=zone.GetEntityCell(actor);boxCell=zone.GetEntityCell(box);parts=box.Parts.ToArray();id=box.ID;
            marker=box.GetPart<InstallationMarkerPart>();install=box.GetPart<InstallablePart>();installation=marker.InstallationId;revision=marker.Revision;
        }
        internal static MaterialProcessStock Resolve(Entity actor,Entity box,Zone zone)
        {
            if(!Accessible(actor,box,zone))return null;
            var stock=new MaterialProcessStock(actor,box,zone);return stock.Current()?stock:null;
        }
        static bool Accessible(Entity actor,Entity box,Zone zone)
        {
            if(actor?.HasTag("Player")!=true || box?.BlueprintName!="CampBox" || zone==null
                || !PreparationActions.CurrentActor(actor,zone) || !HeldFixtureActions.IsPlayerHeld(box)
                || box.GetPart<PackableFixturePart>()?.Kind!=CampKinds.Box || box.HasEffect<BrokenEffect>()
                || box.GetPart<DestructiblePart>()?.HP<=0 || box.GetPart<DestructiblePart>()?.Gone==true || box.GetPart<ContainerPart>() is not ContainerPart container
                || box.Parts.Count(p=>p is ContainerPart)!=1 || box.Parts.Count(p=>p is InstallationMarkerPart)!=1
                || box.Parts.Count(p=>p is InstallablePart)!=1 || box.Parts.Count(p=>p is PackableFixturePart)!=1
                || box.Parts.Count(p=>p is PhysicsPart)!=1
                || container.IsLocked || !container.AllowsCleanAccess || box.SpatialZone!=zone
                || box.GetPart<PhysicsPart>() is not PhysicsPart physics || physics.InInventory!=null || physics.Equipped!=null)return false;
            var a=zone.GetEntityCell(actor);var b=zone.GetEntityCell(box);
            return a!=null && b!=null && b.IsVisible && b.Explored && Math.Abs(a.X-b.X)<=1 && Math.Abs(a.Y-b.Y)<=1;
        }
        internal bool Current()
            => Accessible(actor,Box,zone) && Box.ID==id && !string.IsNullOrEmpty(id)
                && Box.Parts.SequenceEqual(parts) && parts.All(p=>p.ParentEntity==Box)
                && Box.GetPart<ContainerPart>()==Container && Box.GetPart<InstallablePart>()==install
                && Box.GetPart<InstallationMarkerPart>()==marker && marker.InstallationId==installation && marker.Revision==revision
                && zone.GetEntityCell(actor)==actorCell && zone.GetEntityCell(Box)==boxCell
                && Container.Contents.All(e=>e!=null && !string.IsNullOrEmpty(e.ID))
                && Container.Contents.Distinct().Count()==Container.Contents.Count
                && Container.Contents.Select(e=>e.ID).Distinct(StringComparer.Ordinal).Count()==Container.Contents.Count
                && actor.GetPart<InventoryPart>().Objects.Concat(actor.GetPart<InventoryPart>().EquippedItems.Values)
                    .Concat(zone.GetReadOnlyEntities()).Where(e=>e!=null && e.ID==id).Distinct().Count()==1
                && actor.ID!=id;
        internal bool Contains(Entity item)
        {
            if(!Current() || item==null || item==actor || item==Box || !item.HasTag("Item") || item.HasTag("Creature") || item.HasTag("Terrain")
                || item.HasPart<CropPart>() || item.HasPart<SpatialFootprintPart>() || item.SpatialZone!=null
                || item.GetPart<PhysicsPart>() is not PhysicsPart p || p.ParentEntity!=item || p.Solid || !p.Takeable
                || p.InInventory!=Box || p.Equipped!=null || Container.Contents.Count(e=>e==item)!=1)return false;
            var stack=item.GetPart<StackerPart>();
            if(stack!=null && (stack.StackCount<1 || stack.StackCount>stack.MaxStack))return false;
            return !ListedOutsideBox(item);
        }
        internal bool HasStoredOutput(Entity item) => ListedOnce(item, Box);
        internal bool CanReattachRefund(Entity item, InventoryTransaction tx)
            => ListedOnce(item, null) && Available(item, tx);
        internal bool ToolBoxAccessible()
            => Current() && WorldResourceActions.DisclosedGroundOccupant(Box, zone, boxCell)
                && !Box.HasPart<RentalPart>() && !Box.HasTag("Rentable")
                && !LocalPorterReservationPart.Blocks(Box);

        internal string DisplayName => StorageLabels.WithMark(Box, InventoryPart.GetUnitDisplayName(Box));

        internal string Bearing => actorCell == boxCell ? "here"
            : SoundingRodPart.Bearing(boxCell.X - actorCell.X, boxCell.Y - actorCell.Y);
        internal string PlaceName => $"{DisplayName} ({Bearing})";

        // Only player-held storage within the same working reach. No authority
        // over the receiver's contents is needed or granted by this delivery.
        internal bool CanReceiveFrom(MaterialProcessStock source)
            => actor == source.actor && zone == source.zone && Box != source.Box && boxCell != source.boxCell
                && ToolBoxAccessible() && Container.OffersStorageView && Container.InStorageReach(actor, zone, boxCell)
                && !Box.HasTag("Creature") && !Box.HasPart<BrainPart>()
                && !Box.HasPart<DeliveryStoragePart>() && !Box.HasPart<PublicCargoStoragePart>()
                && !boxCell.Objects.Any(other => other != Box && other.BlueprintName == "CampBox"
                    && WorldResourceActions.DisclosedGroundOccupant(other, zone, boxCell));

        internal IEnumerable<MaterialProcessStock> OtherToolBoxes()
        {
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
                if (box != Box && box.BlueprintName == "CampBox" && !MaterialProcessService.IsProtected(box)
                    && WorldResourceActions.Nearby(actor, box, zone)
                    && Resolve(actor, box, zone) is { } other && other.CanReceiveFrom(this))
                    yield return other;
        }

        bool ListedOnce(Entity item, Entity expectedHolder)
            => Box.GetPart<ContainerPart>() == Container && Container.ParentEntity == Box
                && Container.Contents.Count(entry => entry == item) == 1
                && Container.Contents.Count(entry => entry?.ID == item.ID) == 1
                && item.SpatialZone == null && item.GetPart<PhysicsPart>() is PhysicsPart physics
                && physics.ParentEntity == item && physics.InInventory == expectedHolder && physics.Equipped == null
                && !ListedOutsideBox(item);
        // Ordinary loose supplies share the same exclusions whether a meal
        // consumes an item or a refill only takes some of its contents.
        internal bool Available(Entity item, InventoryTransaction payment = null, bool carried = false)
            => LooseStock.IsFree(item, payment) && !item.HasPart<RentalPart>()
                && !item.HasTag("Rentable") && !item.HasPart<CraftingMarkPart>()
                && item.GetPart<ReserveYieldPart>() is not { Released: false }
                && !ListedInGroundedContainer(zone, item, carried ? null : Box)
                && !LooseStock.ListedInGroundedInventory(zone, item, carried ? actor : null)
                && !actor.GetPart<InventoryPart>().Objects.Any(owner =>
                    owner?.GetPart<ContainerPart>()?.Contents?.Any(other => other == item || other?.ID == item.ID) == true);

        internal bool ContainsOilFlask(Entity flask, bool allowEmpty)
        {
            if (!Contains(flask) || !LiquidVesselPart.HasOilContents(flask, allowEmpty) || flask.HasPart<ContainerPart>()
                || LocalPorterReservationPart.Blocks(flask)
                || flask.GetPart<StackerPart>() is { } stack && (stack.ParentEntity != flask || stack.StackCount != 1))
                return false;
            return !ListedInGroundedContainer(zone, flask, Box);
        }
        internal static bool ListedInGroundedContainer(Zone zone, Entity item, Entity permitted = null)
            => zone.GetReadOnlyEntitiesWithPart<ContainerPart>().Any(owner => owner != permitted
                && owner.GetPart<ContainerPart>()?.Contents.Any(entry => entry == item || entry?.ID == item.ID) == true);
        bool ListedOutsideBox(Entity item)
        {
            var pack = actor.GetPart<InventoryPart>();
            return pack != null && (HasEntry(pack.Objects, item) || HasEntry(pack.EquippedItems.Values, item))
                || HasEntry(zone.GetReadOnlyEntities(), item);
        }
        static bool HasEntry(IEnumerable<Entity> entries, Entity item)
            => entries.Any(e => e == item || e?.ID == item.ID);
        // Also checked during undo, when the box may have independently broken.
        internal bool ExcludesPaidItem(Entity item)
        {
            var current = Box.GetPart<ContainerPart>();
            return !HasEntry(Container.Contents, item)
                && (current == null || current == Container || !HasEntry(current.Contents, item))
                && !ListedOutsideBox(item);
        }
        internal bool CanRefundRemainingUnit(Entity item)
        {
            var physics = item.GetPart<PhysicsPart>();
            if (physics?.ParentEntity != item || physics.Equipped != null) return false;
            var current = Box.GetPart<ContainerPart>();
            if (physics.InInventory == Box && current == Container && item.SpatialZone == null)
                return Container.Contents.Count(entry => entry == item) == 1
                    && Container.Contents.Count(entry => entry?.ID == item.ID) == 1
                    && !ListedOutsideBox(item);

            // An independent structural spill keeps the original stack on the
            // ground. Refund its own unit there rather than re-opening the box.
            var pack = actor.GetPart<InventoryPart>();
            return WorldResourceActions.Ground(item, zone)
                && zone.GetReadOnlyEntities().Count(entry => entry.ID == item.ID) == 1
                && !HasEntry(Container.Contents, item)
                && (current == null || current == Container || !HasEntry(current.Contents, item))
                && (pack == null || !HasEntry(pack.Objects, item) && !HasEntry(pack.EquippedItems.Values, item));
        }
        internal bool Begin(Entity item,InventoryTransaction tx,string command)
            => Contains(item) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true
                && tx.TryClaim(actor,actor,command) && tx.TryClaim(Box,actor,command) && tx.TryClaim(item,actor,command);
        internal bool Consume(Entity item,InventoryTransaction tx,bool allowClayStamp,Func<bool> refundAllowed=null)
        {
            if(!Contains(item))return false;
            var state=MaterialProcessTemplate.Capture(ForgePart.Factory,item.BlueprintName)?.Snapshot(item,true,allowClayStamp);
            return state!=null && MaterialProcessPayment.Spend(actor,item,Box,zone,tx,state.Matches,
                allowClayStamp?()=>state.MatchesAfterPayment(1):null,refundAllowed);
        }

    }

    internal static class CampBoxWork
    {
        const string Prefix="CampBoxWork|";
        sealed class Menu { internal readonly Dictionary<string,MaterialProcessService.Quote> Quotes=new Dictionary<string,MaterialProcessService.Quote>(); }
        static readonly ConditionalWeakTable<Entity,Menu> Menus=new ConditionalWeakTable<Entity,Menu>();
        internal static bool IsCommand(string command)=>command?.StartsWith(Prefix,StringComparison.Ordinal)==true;
        static string Label(CavesOfOoo.Data.EntityFactory factory,string blueprint)
            =>factory.Blueprints[blueprint].Parts.TryGetValue("Render",out var p) && p.TryGetValue("DisplayName",out var name)?name:blueprint;
        // Both entry points offer the same destinations, capacity checks and costs.
        static InventoryAction ToolChoice(MaterialProcessPlan plan, Func<bool, MaterialProcessStock, string> register)
        {
            var factory = plan.Factory;
            var definition = plan.Definition;
            string name = definition.ActionText;
            string ingredients = definition.InputCount + " " + Label(factory, definition.SourceBlueprint)
                + string.Concat(definition.AdditionalInputBlueprints.Select((bp, i) => " + " + definition.AdditionalInputCounts[i] + " " + Label(factory, bp)));
            var neighbors = plan.Stock.OtherToolBoxes().OrderBy(o => o.Bearing, StringComparer.Ordinal).ToArray();
            bool multiple = neighbors.Length != 0;
            string source = multiple ? plan.Stock.PlaceName : plan.StockName;
            string supplies = $"One turn. Use {ingredients} from the {source}. ";
            var choices = new InventoryActionList();
            InventoryAction Option(bool store, MaterialProcessStock other = null)
            {
                int weight = plan.StoredToolWeight;
                string receiver = other?.PlaceName ?? source;
                if (!plan.RoomForTool(store, other))
                {
                    string reason = multiple
                        ? store ? $"Free one slot in the {receiver} or choose another destination."
                            : $"Free {weight} lb in your pack or choose a box."
                        : !plan.RoomForTool(!store) ? $"Free {weight} lb in your pack or one slot in the {plan.StockName}."
                        : store ? $"Make one free slot in the {plan.StockName} or choose Pack."
                            : $"The tool weighs {weight} lb. Free space in your pack or choose Camp box.";
                    return choices.AddDisabled("box-work", name, store ? "box-tool-full" : "tool-pack-full", reason, '\0', 19);
                }
                var token = register(store, other);
                if (token == null) return null;
                string destination = store ? $"Leave the finished tool in the {receiver}."
                    : $"Put the tool in your pack (+{weight} lb).";
                return choices.AddActionWithHint("box-work", name, Prefix + token,
                    supplies + destination, '\0', 19, false, ActionTime.OneAction);
            }
            var options = new List<(string Label, InventoryAction Action)>
            {
                ("Pack", Option(false)),
                (multiple ? "Box " + plan.Stock.Bearing : "Camp box", Option(true))
            };
            if (options.Any(o => o.Action == null)) return null;
            foreach (var other in neighbors)
                if (Option(true, other) is { } action) options.Add(("Box " + other.Bearing, action));
            // Prefer pack, then the supply box. Expose the first usable choice
            // in both menus even when neither of those has room.
            var ordered = options.OrderBy(o => o.Action.IsDisabled).ToArray();
            return ordered[0].Action.WithWorldMenuOptions(name, ordered);
        }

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

            internal bool Current(Entity selected, Entity viewer, Zone scene)
                => viewer == actor && scene == zone && selected == item && !MaterialProcessService.IsProtected(stock.Box)
                    && stock.ToolBoxAccessible() && stock.Contains(item) && stock.Available(item)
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
                    return ToolChoice(plan, (store, other) =>
                    {
                        var quote = MaterialProcessService.TryQuote(plan, storeTool: store, otherBox: other);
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
                if (action == null || action.IsDisabled || !IsCommand(action.Command) || !Current(item, actor, zone)) return false;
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

        internal static bool Handle(Entity box,GameEvent e)
        {
            if(e.ID!="GetInventoryActions" && e.ID!="InventoryAction")return true;
            if(box?.BlueprintName!="CampBox")return true;
            var actor=e.GetParameter<Entity>("Actor");var zone=PreparationActions.ZoneFor(e,actor);
            if(e.ID=="GetInventoryActions")
            {
                var menu=Menus.GetValue(box,_=>new Menu());
                var stock=MaterialProcessStock.Resolve(actor,box,zone);var factory=ForgePart.Factory;
                if(stock==null || factory==null){menu.Quotes.Clear();return true;}
                var offered=new Dictionary<string,MaterialProcessService.Quote>();
                foreach (var input in stock.Container.Contents.ToArray())
                {
                    var plans = MaterialProcessRegistry.ForSource(input)
                        .Select(d => MaterialProcessPlan.TryCreateFromStock(actor, input, d.Id, zone, factory, stock));
                    if (input.GetPart<SiftableStockPart>() is SiftableStockPart sizeStock)
                        plans = plans.Append(MaterialProcessPlan.TryCreateScreening(actor, input, zone, factory, sizeStock, stock));
                    foreach (var plan in plans)
                    {
                        if (plan == null) continue;
                        if (plan.StoredToolWeight >= 0)
                        {
                            if (plan.ToolStockAccessible() && e.GetParameter<InventoryActionList>("Actions") is {} actions
                                && ToolChoice(plan, (store, other) => Token(plan, false, store, other)) is {} choice)
                                actions.Actions.Add(choice);
                            continue;
                        }
                        AddChoice(plan, false);
                        if (plan.CanKeepGritInStock()) AddChoice(plan, true);
                    }

                    string Token(MaterialProcessPlan plan, bool keepGrit, bool storeTool, MaterialProcessStock other = null)
                    {
                        // Reopening Details retains a live choice, never a different destination.
                        var retained = menu.Quotes.FirstOrDefault(p => p.Value.Plan.Actor == actor && p.Value.Plan.Zone == zone
                            && p.Value.Plan.Stock?.Box == box && p.Value.Plan.Source == input
                            && p.Value.KeepGritInStock == keepGrit && p.Value.StoreTool == storeTool && p.Value.OtherBox?.Box == other?.Box
                            && p.Value.Plan.SameDefinition(plan) && p.Value.Current()
                            && (plan.StoredToolWeight < 0 || p.Value.Plan.ToolStockAccessible()));
                        var quote = retained.Value ?? MaterialProcessService.TryQuote(plan, keepGritInStock: keepGrit, storeTool: storeTool, otherBox: other);
                        if (quote == null) return null;
                        string token = retained.Key ?? Guid.NewGuid().ToString("N");
                        offered[token] = quote;
                        return token;
                    }

                    void AddChoice(MaterialProcessPlan plan, bool keepGrit)
                    {
                        var definition = plan.Definition;
                        var actions = e.GetParameter<InventoryActionList>("Actions");
                        bool sizeGrades = definition.Id == SiftableStockPart.ProcessId;
                        bool screening = definition.WorkKind == "Screening";
                        string label = keepGrit ? $"sieve {Label(factory, definition.SourceBlueprint)} (leave grit in box)"
                            : screening ? $"screen {Label(factory, definition.SourceBlueprint)} from box" : "";
                        int weight = plan.StoredScreeningPackWeight(keepGrit);
                        if (sizeGrades && !plan.RoomForStoredScreening(keepGrit))
                        {
                            actions?.AddDisabled("box-work", label, "box-screening-pack-full",
                                $"Make room for {weight} lb of screened material.", '\0', 19);
                            return;
                        }
                        string token = Token(plan, keepGrit, false);
                        if (token == null) return;
                        string outputs = MaterialProcessActions.Outputs(factory, definition);
                        if (screening)
                        {
                            string toolHint = plan.Station.GetPart<PhysicsPart>()?.InInventory == box
                                ? "The sieve stays in the box." : "Keep the sieve.";
                            string hint = "One action. Makes " + outputs + ". " + toolHint;
                            if (keepGrit) hint += " The fine material goes to your pack and the grit stays here.";
                            if (!sizeGrades && definition.LossText.Length > 0) hint += " You " + definition.LossText + ".";
                            if (sizeGrades) label += $" ({weight} lb to pack)";
                            actions?.AddActionWithHint("box-work", label,
                                Prefix + token, hint, '\0', 19, false, ActionTime.OneAction);
                            return;
                        }
                        string inputs = definition.InputCount + " " + Label(factory, definition.SourceBlueprint)
                            + string.Concat(definition.AdditionalInputBlueprints.Select((bp, i) => " + " + definition.AdditionalInputCounts[i] + " " + Label(factory, bp)));
                        actions?.AddAction("box-work", definition.ActionText + ": " + inputs + " from this box -> " + outputs
                            + (definition.LossText.Length > 0 ? "; " + definition.LossText : "") + " (1 action, output to pack)",
                            Prefix + token, '\0', 19, false, ActionTime.OneAction);
                    }
                }
                menu.Quotes.Clear();foreach(var pair in offered)menu.Quotes.Add(pair.Key,pair.Value);
                return true;
            }
            string command=e.GetStringParameter("Command");
            if (StoredCooking.IsCommand(command))
            {
                if (!StoredCooking.Execute(box, actor, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true;
                return false;
            }
            if(!IsCommand(command) || !Menus.TryGetValue(box,out var current) || !current.Quotes.TryGetValue(command.Substring(Prefix.Length),out var selected))return true;
            current.Quotes.Remove(command.Substring(Prefix.Length));
            if(selected.Plan.Actor!=actor || selected.Plan.Zone!=zone || selected.Plan.Stock?.Box!=box
                || !MaterialProcessService.TryExecute(selected,e.GetParameter<InventoryTransaction>("InventoryTransaction"),command))return true;
            e.Handled=true;return false;
        }
    }
}

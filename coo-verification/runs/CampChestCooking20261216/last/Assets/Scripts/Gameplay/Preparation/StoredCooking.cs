using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Cook one unit in reach and leave it with its source. The box
    /// owns the payment and return, even when opened from the fire's menu.</summary>
    internal static class StoredCooking
    {
        internal static bool UsesBox(InventoryAction row) => row.Group == ToolGroups.Cook
            && row.WorldMenuInput != null && row.Via?.HasPart<ContainerPart>() == true;

        const string Prefix = "CampBoxWork|Cook|";
        static readonly ConditionalWeakTable<Entity, List<Meal>> Offers = new();

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static void Offer(Cell cell, Entity actor, Zone zone, List<(InventoryAction row, Entity item)> rows)
        {
            if (!actor.HasTag("Player") || !CookingService.VisibleContact(actor, cell)) return;
            bool AtCell(Entity e) => WorldResourceActions.DisclosedGroundOccupant(e, zone, cell);
            if (!cell.Occupants.Any(o => o.BlueprintName == "CampBox" || o.HasPart<CampfirePart>()
                || o.HasPart<OvenSitePart>() || o.HasEffect<BurningEffect>())) return;

            var factory = MaterialReactionResolver.Factory;
            if (factory == null) return;
            List<Entity> stations = null;
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
            {
                if (box.BlueprintName != "CampBox" || !WorldResourceActions.Nearby(actor, box, zone)
                    || !WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box))
                    || MaterialProcessStock.Resolve(actor, box, zone) is not { } stock) continue;
                bool atBox = AtCell(box);
                stations ??= CookingService.StationsBeside(actor, zone);
                var menu = Offers.GetValue(box, _ => new List<Meal>());
                // Keep F1 and the two entry points bound to the original choice.
                menu.RemoveAll(m => m.Actor != actor || m.Zone != zone || !stations.Contains(m.Fire) || !m.Ready());
                foreach (var fire in stations)
                {
                    if (fire == box || !atBox && !AtCell(fire) || !VisibleHeat(actor, zone, fire)) continue;
                    foreach (var food in stock.Container.Contents)
                    {
                        if (food.GetPart<CookablePart>() is not { } recipe || string.IsNullOrEmpty(recipe.Into)) continue;
                        var meal = menu.Find(m => m.Food == food && m.Fire == fire);
                        if (meal == null)
                        {
                            meal = new Meal(actor, zone, stock, food, recipe, fire, factory);
                            if (!meal.Ready()) continue;
                            menu.Add(meal);
                        }
                        rows.Add((meal.Row(atBox), food));
                    }
                }
            }
        }

        static bool VisibleHeat(Entity actor, Zone zone, Entity fire)
            => zone.GetOccupiedCells(fire).Any(c => CookingService.VisibleContact(actor, c)
                && WorldResourceActions.DisclosedGroundOccupant(fire, zone, c));

        internal static bool Execute(Entity box, Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx != null && Offers.TryGetValue(box, out var menu)
                && menu.Find(m => m.Command == command && m.Actor == actor && m.Zone == zone) is { } meal)
            {
                menu.Remove(meal);
                if (meal.Cook(tx)) return true;
            }
            MessageLog.Add("Check the food, the box and the heat before cooking again.");
            return false;
        }

        sealed class Meal
        {
            internal readonly Entity Actor, Food, Fire;
            internal readonly Zone Zone;
            internal readonly string Command = Prefix + Guid.NewGuid().ToString("N");
            readonly MaterialProcessStock stock;
            readonly EntityFactory factory;
            readonly CookablePart recipe;
            readonly StackerPart stack;
            readonly PhysicsPart physics;
            readonly Cell fireCell;
            readonly Part[] fireParts;
            readonly BurningEffect flame;
            readonly string foodId, fireId, blueprint, into, source, place, name, product;
            readonly int count;

            internal Meal(Entity actor, Zone zone, MaterialProcessStock stock, Entity food, CookablePart recipe,
                Entity fire, EntityFactory factory)
            {
                Actor = actor; Zone = zone; Food = food; Fire = fire;
                this.stock = stock; this.recipe = recipe; this.factory = factory;
                foodId = food.ID; blueprint = food.BlueprintName; into = recipe.Into;
                stack = food.GetPart<StackerPart>(); physics = food.GetPart<PhysicsPart>();
                count = stack?.StackCount ?? 1;
                fireId = fire.ID; fireCell = zone.GetEntityCell(fire); fireParts = fire.Parts.ToArray();
                if (!fire.HasPart<CampfirePart>() && !fire.HasPart<OvenSitePart>()) flame = fire.GetEffect<BurningEffect>();
                source = Location(stock.Box); place = Location(fire);
                name = StorageLabels.WithMark(food, InventoryPart.GetUnitDisplayName(food));
                product = MaterialProcessActions.Label(factory, into);
            }

            string Location(Entity owner)
            {
                var here = Zone.GetEntityCell(Actor);
                var there = Zone.GetEntityCell(owner);
                string bearing = there == here ? "here" : SoundingRodPart.Bearing(there.X - here.X, there.Y - here.Y);
                return StorageLabels.WithMark(owner, InventoryPart.GetUnitDisplayName(owner)) + " (" + bearing + ")";
            }

            bool FreeSlot => stock.Container.MaxItems < 0
                || stock.Container.Contents.Count - (count == 1 ? 1 : 0) < stock.Container.MaxItems;

            // Check a full box without minting an ID, running the output factory
            // or applying any effects. Only a real product can commit a merge.
            Entity PreviewStack()
            {
                var bp = factory.Blueprints[into];
                if (!bp.Parts.TryGetValue("Food", out var values) || !bp.Parts.ContainsKey("Stacker")) return null;
                string Read(string key) => values.TryGetValue(key, out var value) ? value : "";
                var sample = new Entity { BlueprintName = into };
                foreach (var tag in bp.Tags) sample.Tags[tag.Key] = tag.Value;
                sample.AddPart(new StackerPart());
                sample.AddPart(new RenderPart { DisplayName = product });
                sample.AddPart(new FoodPart
                {
                    Healing = Read("Healing"), Message = Read("Message"), Cooking = Read("Cooking"),
                    MealStat = Read("MealStat"), MealBonus = int.TryParse(Read("MealBonus"), out int bonus) ? bonus : 0,
                    MealDuration = int.TryParse(Read("MealDuration"), out int duration) ? duration : 100
                });
                return sample;
            }

            bool Available(Entity item, InventoryTransaction payment = null)
                => GroundFoodEating.IsLooseEdibleStock(item, payment) && !item.HasPart<RentalPart>()
                    && !item.HasTag("Rentable") && !item.HasPart<CraftingMarkPart>()
                    && item.GetPart<ReserveYieldPart>() is not { Released: false }
                    && !MaterialProcessStock.ListedInGroundedContainer(Zone, item, stock.Box)
                    && !GroundFoodEating.ListedInGroundedInventory(Zone, item)
                    && !Actor.GetPart<InventoryPart>().Objects.Any(owner =>
                        owner?.GetPart<ContainerPart>()?.Contents?.Any(other => other == item || other?.ID == item.ID) == true);

            Entity Match(Entity dish) => dish == null ? null : stock.Container.Contents.FirstOrDefault(item =>
                item != Food && item.BlueprintName == into && item.GetPart<StackerPart>() is { } part
                && part.StackCount < part.MaxStack && stock.Contains(item) && Available(item) && part.CanStackWith(dish));

            internal InventoryAction Row(bool atBox)
            {
                string portion = count == 1 ? "1" : $"1 of {count}";
                string hint = $"Cook {portion} at the {place}. Leave 1 {product} in the {source}. One turn.";
                var row = new InventoryAction("Cook", $"cook [{name} x1] · {source}", Command, '\0', 19)
                {
                    Via = stock.Box, WorldMenuInput = Food, Hint = hint, Time = ActionTime.OneAction,
                    Group = ToolGroups.Cook, WorldMenuItemAside = atBox ? place : source
                };
                if (!FreeSlot && Match(PreviewStack()) == null)
                {
                    row.DisabledCode = "cooked-food-needs-slot";
                    row.DisabledReason = $"Make room in the {source} for the {product}.";
                    row.Command = InventoryAction.DisabledCommandPrefix + row.DisabledCode + "|" + Command;
                }
                return row.AtVisibleEntity(Zone, atBox ? stock.Box : Fire);
            }

            bool SameFood() => Food.ID == foodId && Food.BlueprintName == blueprint && recipe.ParentEntity == Food
                && Food.GetPart<CookablePart>() == recipe && recipe.Into == into
                && Food.GetPart<PhysicsPart>() == physics && physics?.ParentEntity == Food
                && Food.GetPart<StackerPart>() == stack && (stack == null || stack.ParentEntity == Food);

            bool SamePlace() => stock.Current() && WorldResourceActions.ActorCurrent(Actor, Zone)
                && !stock.Box.HasPart<RentalPart>() && !stock.Box.HasTag("Rentable")
                && WorldResourceActions.DisclosedGroundOccupant(stock.Box, Zone, Zone.GetEntityCell(stock.Box))
                && Fire.ID == fireId && Zone.GetEntityCell(Fire) == fireCell && Fire.Parts.SequenceEqual(fireParts)
                && (flame == null || Fire.GetEffect<BurningEffect>() == flame)
                && VisibleHeat(Actor, Zone, Fire) && Location(stock.Box) == source && Location(Fire) == place
                && MaterialReactionResolver.Factory == factory && !LocalPorterReservationPart.Blocks(Fire);

            internal bool Ready(InventoryTransaction payment = null) => SamePlace() && stock.Contains(Food) && SameFood()
                && WorldInteractionSystem.CookCount(Food) == count && Available(Food, payment)
                && StorageLabels.WithMark(Food, InventoryPart.GetUnitDisplayName(Food)) == name
                && factory.Blueprints.ContainsKey(into) && MaterialProcessActions.Label(factory, into) == product;

            bool Heat() => CookingService.StationsBeside(Actor, Zone).Contains(Fire);
            bool CanPay() => Ready() && Heat() && (FreeSlot || Match(PreviewStack()) != null);

            bool Paid() => SameFood() && !MaterialProcessStock.ListedInGroundedContainer(Zone, Food, stock.Box)
                && (count == 1 ? stock.ExcludesPaidItem(Food) && Food.SpatialZone == null
                    && physics.InInventory == null && physics.Equipped == null && (stack?.StackCount ?? 1) == 1
                    : stock.Contains(Food) && stack.StackCount == count - 1);

            internal bool Cook(InventoryTransaction tx)
            {
                if (!CanPay() || !stock.Begin(Food, tx, Command) || !tx.TryClaim(Fire, Actor, Command)
                    || !MaterialProcessService.ReserveInput(Food, tx)) return false;
                var audio = WorldAudioUtility.TakeStation(Actor, Fire, Zone, WorldAudioCue.CookPrepare,
                    () => SamePlace() && Heat() && Paid());
                var cooked = factory.CreateEntity(into);
                if (cooked?.BlueprintName != into || cooked.GetPart<FoodPart>()?.ParentEntity != cooked
                    || cooked.GetPart<StackerPart>()?.StackCount != 1 || cooked.SpatialZone != null
                    || cooked.GetPart<PhysicsPart>() is not { InInventory: null, Equipped: null } output
                    || output.ParentEntity != cooked || cooked.ID == foodId || !Ready(tx) || !Heat()) return false;
                var recipient = Match(cooked);
                if (!FreeSlot && recipient == null) return false;

                // Undo runs in reverse. Only refund if the result was never placed
                // or the exact cooked unit could be retracted.
                InventoryUnitOutputReceipt receipt = null;
                bool Refund() => (receipt == null || receipt.RetractedUnit)
                    && !MaterialProcessStock.ListedInGroundedContainer(Zone, Food, stock.Box)
                    && (count == 1 ? stock.ExcludesPaidItem(Food) : stock.CanRefundRemainingUnit(Food));
                if (!MaterialProcessPayment.Spend(Actor, Food, stock.Box, Zone, tx, SameFood, refundAllowed: Refund)
                    || !Paid() || !InventoryUnitOutputReceipt.TryPlace(stock, Actor, cooked, Zone, tx, Command, out receipt, recipient)
                    // Keep the return identifiable if a listener moves it before commit.
                    || !MaterialProcessService.ReserveInput(receipt.Recipient, tx)) return false;
                tx.BeforeCommit(() => SamePlace() && Heat() && Paid() && Available(Food, tx)
                    && receipt.Current() && Available(receipt.Recipient, tx));
                tx.AfterCommit(() => audio?.Publish());
                tx.AfterCommit(() => Diag.Record("event", "FoodCooked", Actor, Food,
                    new { from = blueprint, into, count = 1, station = Fire.BlueprintName, box = stock.Box.ID }));
                tx.AfterCommit(() => GuidedLesson.Accomplish(Actor, GuidedLesson.Supper));
                tx.AfterCommit(() => MessageLog.Add($"You leave 1 {product} in the {source}."));
                return true;
            }
        }
    }
}

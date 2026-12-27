using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>One meal, one Eat action: 3d4 healing and removal of one
    /// ordinary bleed. Both effects enlist in the caller's inventory receipt.</summary>
    public sealed class FieldMealPart : Part, IInventoryActionReceiptOwner, IFoodServing
    {
        public override string Name => "FieldMeal";
        public bool OwnsInventoryReceipt(string command) => GroundFoodEating.IsCommand(command);
        string IFoodServing.ServingKey() => ParentEntity?.BlueprintName == "FieldMeal" ? Name : null;
        void IFoodServing.ApplyPaidServing(Entity actor, Zone zone, Random rng, ConsumptionOrigin origin) => ApplyMeal(actor, rng, null, origin);

        bool Available(Entity actor)
        {
            var pack = actor?.GetPart<InventoryPart>(); var meal = ParentEntity;
            return actor != null && actor.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(actor)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true && pack?.ParentEntity == actor
                && meal?.GetPart<FieldMealPart>() == this && meal.BlueprintName == "FieldMeal"
                && meal.GetPart<PhysicsPart>()?.InInventory == actor && meal.GetPart<PhysicsPart>().Equipped == null
                && meal.SpatialZone == null && pack.CanConsumeOne(meal) && !pack.EquippedItems.ContainsValue(meal)
                && pack.FindEquippedBodyPart(meal) == null;
        }
        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (Available(actor)) actions?.AddAction("Eat", "eat (3d4 healing; stop bleeding)", "Eat", 'e', 20);
                else GroundFoodEating.AddChoice(actor, this, actions);
                return true;
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            if (GroundFoodEating.IsCommand(command))
            {
                e.Handled = GroundFoodEating.TryStage(this, e, command);
                return !e.Handled;
            }
            if (command != "Eat") return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (tx == null || !Available(actor) || !tx.TryClaim(actor, actor, "EatFieldMeal") || !tx.TryClaim(ParentEntity, actor, "EatFieldMeal")) return true;
            var meal = ParentEntity; var pack = actor.GetPart<InventoryPart>();
            var receipt = InventoryTransferSnapshot.Capture(pack, meal); tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.TryConsumeOne(meal))) return true;
            ApplyMeal(actor, e.GetParameter<Random>("Random"), tx);
            e.Handled = true; return false;
        }

        private void ApplyMeal(Entity actor, Random rng, InventoryTransaction tx, ConsumptionOrigin origin = ConsumptionOrigin.Pack)
        {
            var meal = ParentEntity; var hp = actor.GetStat("Hitpoints");
            var status = actor.GetPart<StatusEffectsPart>(); Effect bleed = null; int bleedIndex = -1;
            if (status != null)
                for (int i = 0; i < status.GetAllEffects().Count; i++)
                    if (status.GetAllEffects()[i].GetType() == typeof(BleedingEffect)) { bleed = status.GetAllEffects()[i]; bleedIndex = i; break; }
            int before = hp.BaseValue, visibleBefore = hp.Value;
            tx?.Do(null, () => hp.BaseValue = before);
            int healing = DiceRoller.Roll("3d4", rng ?? new Random());
            hp.BaseValue = (int)Math.Min((long)hp.Max, (long)hp.BaseValue + healing);
            int visibleAfter = hp.Value, healed = visibleAfter - visibleBefore;
            bool stopped = false;
            if (bleed != null)
            {
                string cause = bleed.LastRemovalCause;
                tx?.Do(null, () => { bleed.LastRemovalCause = cause; status.RestoreRemovedEffectForInventoryUndo(bleed, bleedIndex); });
                // Keep lifecycle callbacks immediate. The player sees the cure and
                // the health gain together, only if the serving is actually spent.
                stopped = actor.HasTag("Player") ? bleed.RemoveQuietly(status) : status.RemoveEffect(bleed);
            }
            CombatHistory.HealingItem(actor, meal, "eat", visibleBefore, visibleAfter, tx, stopped ? bleed : null);
            void Report()
            {
                if (actor.HasTag("Player"))
                    MessageLog.Add("You eat the wrapped field meal."
                        + (healed > 0 ? " You recover " + healed + " HP." : "")
                        + (stopped ? " You stop bleeding." : ""));
                else MessageLog.AddObserved(actor, actor.GetDisplayName() + " eats a wrapped field meal.");
                Diag.Record("event", "FieldMealEaten", actor, meal, new { healed, stoppedBleeding = stopped, fromGround = origin == ConsumptionOrigin.Ground, fromStorage = origin == ConsumptionOrigin.CarriedStorage });
            }
            if (tx != null) tx.AfterCommit(Report);
            else Report();
        }
    }
}

using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Consumable food item. Mirrors Qud's Food part.
    /// Declares an "Eat" inventory action. When eaten, heals HP and is consumed.
    /// Set via blueprint params: Healing (dice), Message, Cooking (flavor tag).
    /// </summary>
    public class FoodPart : Part, IInventoryActionReceiptOwner, IFoodServing
    {
        public override string Name => "Food";
        public bool OwnsInventoryReceipt(string command) => GroundFoodEating.IsCommand(command);

        /// <summary>Healing dice roll (e.g., "2d4", "1d6+2"). Empty = no healing.</summary>
        public string Healing = "";

        /// <summary>Flavor text shown when consumed.</summary>
        public string Message = "";

        /// <summary>Cooking tag for the food system (e.g., "Meal", "Snack").</summary>
        public string Cooking = "";

        /// <summary>Optional expedition preparation; one prepared meal at a time.</summary>
        public string MealStat = "";
        public int MealBonus;
        public int MealDuration = 100;

        public static string DescribeMeal(FoodPart food)
            => food == null ? "" : DescribeMeal(food.MealStat, food.MealBonus, food.MealDuration);

        internal static string DescribeMeal(string stat, int bonus, int duration, string replacement = "Replaces your previous prepared meal.")
        {
            return PreparedMealEffect.Valid(stat, bonus, duration)
                ? "+" + bonus + " " + PreparedMealEffect.Label(stat) + " for "
                    + duration + " of your turns. " + replacement
                : "";
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var actor = e.GetParameter<Entity>("Actor");
                if (actions != null)
                {
                    if (ParentEntity?.SpatialZone == null && (actor == null
                        || actor.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) == true))
                        actions.AddAction("Eat", "eat", "Eat", 'e', 20);
                    else
                        GroundFoodEating.AddChoice(actor, this, actions);
                }
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (GroundFoodEating.IsCommand(command))
                {
                    e.Handled = GroundFoodEating.TryStage(this, e, command);
                    return !e.Handled;
                }
                if (command != "Eat") return true;

                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                return DoEat(actor, e);
            }

            return true;
        }

        private bool DoEat(Entity actor, GameEvent e)
        {
            if (ParentEntity?.SpatialZone != null || CombatSystem.IsDeathHandled(actor)
                || (actor.GetStat("Hitpoints") is Stat alive && alive.Value <= 0))
                return true;
            if (!InventoryPart.TryConsumeOne(actor, ParentEntity))
                return true; // Leave the consuming action unhandled on refusal.

            ApplyNutrition(actor, e.GetParameter<Random>("Random"), e.GetParameter<InventoryTransaction>("InventoryTransaction"));
            e.Handled = true;
            return false;
        }

        string IFoodServing.ServingKey() => FoodServing.ValidHealing(Healing)
            ? FoodServing.Key(Name, Healing, Message, Cooking, MealStat, MealBonus, MealDuration) : null;

        void IFoodServing.ApplyPaidServing(Entity actor, Zone zone, Random rng, ConsumptionOrigin origin)
            => ApplyNutrition(actor, rng, null, origin);

        private void ApplyNutrition(Entity actor, Random rng, InventoryTransaction transaction, ConsumptionOrigin origin = ConsumptionOrigin.Pack)
        {
            // Heal if healing dice specified
            if (!string.IsNullOrEmpty(Healing))
            {
                int healed = DiceRoller.Roll(Healing, rng ?? new Random());
                if (healed > 0)
                {
                    var hp = actor.GetStat("Hitpoints");
                    if (hp != null)
                    {
                        int before = hp.Value;
                        hp.BaseValue = (int)Math.Min((long)hp.BaseValue + healed, hp.Max);
                        int actual = hp.Value - before;
                        CombatHistory.HealingItem(actor, ParentEntity, "eat", before, hp.Value, transaction);
                        if (actual > 0)
                            MessageLog.Add($"{actor.GetDisplayName()} heals {actual} HP.");
                    }
                }
            }

            if (PreparedMealEffect.Valid(MealStat, MealBonus, MealDuration))
            {
                // A failed outer inventory action restores the food and stats.
                // Defer replacing the old meal until that action actually commits.
                string stat = MealStat; int bonus = MealBonus, duration = MealDuration;
                string description = DescribeMeal(this);
                Action prepare = () =>
                {
                    if (!CombatSystem.IsDeathHandled(actor)
                        && !(actor.GetStat("Hitpoints") is Stat hpNow && hpNow.Value <= 0)
                        && actor.ApplyEffect(new PreparedMealEffect(stat, bonus, duration)))
                        MessageLog.Add("Prepared meal: " + description);
                };
                if (transaction != null) transaction.AfterCommit(prepare);
                else prepare();
            }

            // Show flavor message
            string displayMsg = !string.IsNullOrEmpty(Message) ? Message
                : $"{actor.GetDisplayName()} eats {(origin == ConsumptionOrigin.Pack ? ParentEntity.GetDisplayName() : InventoryPart.GetUnitDisplayName(ParentEntity))}.";
            MessageLog.Add(displayMsg);

            CavesOfOoo.Diagnostics.Diag.Record("event", "FoodEaten", actor: actor, target: ParentEntity,
                payload: new { healing = Healing, fromGround = origin == ConsumptionOrigin.Ground, fromStorage = origin == ConsumptionOrigin.CarriedStorage });
        }

    }
}

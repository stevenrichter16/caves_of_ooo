using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A resident who eats at one of their settlement's counters: the downstream end of a
    /// supply trade. Without it a cook who buys fish cooks them once and keeps the dish
    /// for ever, so a shortage closes and never reopens and supplying her is a single sale
    /// rather than a living.
    ///
    /// <para>One meal a day at most, taken in person: the resident only sets out when the
    /// counter actually has a cooked dish, walks there a step per idle turn along the same
    /// idle route a resident already takes to a well, and takes exactly one. A resident who
    /// carries drams pays the dish's own worth — no haggling between neighbours — and a
    /// resident who carries none is fed by the common table, which is what a common table
    /// is for. Nothing is minted: the coin comes out of a resident's finite purse, and the
    /// existing trader restock (<see cref="TraderRestockSystem.DramsFloor"/>) is the only
    /// thing that renews either side.</para>
    ///
    /// <para>They eat only while their zone is loaded, and at most one meal is ever
    /// pending however long the player has been away: arrive at a stocked kitchen after a
    /// week and you watch the neighbours come and clear it, rather than finding it
    /// mysteriously empty. Nothing happens on a tick nobody is there to see.</para>
    /// </summary>
    public sealed class SettlementMealPatronPart : Part, IDescribeState
    {
        public override string Name => "SettlementMealPatron";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 27;

        /// <summary>How often one resident comes back for a meal.</summary>
        public const int MealIntervalTicks = WorldClock.DayLengthTicks;

        /// <summary>How far a resident will walk for supper.</summary>
        private const int Reach = 40;

        /// <summary>The counter they eat at, the dish they take, and its reader name.</summary>
        public Entity Counter;
        public string Meal, MealName;

        /// <summary>The tick they next want a meal (-1: as soon as there is one), and how many they have taken.</summary>
        public int NextMealTick = -1, Meals;

        public string DescribeState(DescribeContext context)
        {
            if (Counter == null || context.Zone == null || context.Zone != ParentEntity?.SpatialZone) return null;
            string counter = Counter.GetDisplayName();
            if (!Hungry(WorldClock.CurrentTick)) return $"Has eaten at {counter}'s counter today.";
            return Coming()
                ? $"On the way to {counter}'s counter for {MealName}."
                : $"Eats at {counter}'s counter whenever there is {MealName}.";
        }

        private bool Hungry(int now) => NextMealTick < 0 || now >= NextMealTick;

        /// <summary>
        /// Whether there is a meal coming: a cooked dish now, or an ingredient the counter
        /// is about to cook. A resident who sets out keeps going while the kitchen has
        /// something, and waits a turn at the counter rather than trudging home between
        /// dishes — otherwise one gap sends a distant neighbour on a pointless round trip
        /// and the far side of a settlement never eats at all.
        /// </summary>
        private bool Coming()
        {
            if (Dish() != null) return true;
            var kitchen = Counter?.GetPart<MerchantKitchenPart>();
            return kitchen != null && kitchen.ParentEntity == Counter && !kitchen.IsOutOfStock();
        }

        /// <summary>The dish on the counter's own shelf that this resident may be served.</summary>
        private Entity Dish()
        {
            var stock = Counter?.GetPart<InventoryPart>();
            if (stock == null || stock.ParentEntity != Counter) return null;
            return stock.Objects.FirstOrDefault(item => item?.BlueprintName == Meal
                && item.GetPart<FoodPart>() is { } food && food.ParentEntity == item
                && !item.HasTag("NoTrade") && stock.CanConsumeOne(item)
                && WorldResourceActions.Carried(Counter, item, single: false)
                && !LocalPorterReservationPart.Blocks(item) && !MaterialProcessService.IsProtected(item));
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || !TryEat(ParentEntity?.SpatialZone)) return true;
            e.Handled = true;
            return false;
        }

        /// <summary>
        /// Why this resident is not on their way to a meal, or null when they are. One
        /// source of truth for the behaviour and for benches that need to say which gate
        /// stopped a settlement from eating.
        /// </summary>
        public string Blocked(Zone zone) => Blocked(zone, out _);

        /// <summary>As <see cref="Blocked(Zone)"/>, handing back the one route search.</summary>
        private string Blocked(Zone zone, out FindPath route)
        {
            route = null;
            var guest = ParentEntity;
            var counter = Counter;
            if (zone == null || guest == null || counter == null || string.IsNullOrEmpty(Meal)) return "unconfigured";
            if (counter == guest) return "own-counter";
            if (!Hungry(WorldClock.CurrentTick)) return "not-hungry";
            if (!LocalGatheringClaims.Alive(counter) || counter.SpatialZone != zone) return "counter-away";
            if (FactionManager.IsHostile(counter, guest) || FactionManager.IsHostile(guest, counter)) return "hostile";
            if (!LocalPorterPart.CanDoLocalWork(guest, zone)) return "cannot-walk";
            if (!Coming()) return "nothing-cooked";
            var at = zone.GetEntityCell(counter);
            var here = zone.GetEntityCell(guest);
            if (at == null || here == null) return "unplaced";
            if (Math.Max(Math.Abs(at.X - here.X), Math.Abs(at.Y - here.Y)) <= 1) return null;
            route = Route(guest, counter, zone);
            if (route == null) return "no-route";
            if (route.Steps.Count > Reach) return "too-far";
            return null;
        }

        /// <summary>
        /// The ordinary idle walk to the counter's contact edge, the same search an idle
        /// resident already uses to visit a well (<see cref="VisitWaterSourceGoal"/>).
        /// Hazards are avoided: nobody walks through a fire for supper.
        /// </summary>
        private static FindPath Route(Entity guest, Entity counter, Zone zone)
        {
            var route = FindPath.ToContact(zone, guest, counter, avoidHazards: true);
            return route.Usable && route.Steps.Count > 0 ? route : null;
        }

        private bool TryEat(Zone zone)
        {
            if (Blocked(zone, out var route) != null) return false;
            var guest = ParentEntity;
            var here = zone.GetEntityCell(guest);
            if (route == null)
            {
                if (Dish() != null) return Serve(zone);
                // At the counter with the next dish still on the stove: wait here for it,
                // which spends the turn through the ordinary wait goal instead of letting
                // BoredGoal send them home mid-meal.
                guest.GetPart<BrainPart>()?.PushGoal(new WaitGoal());
                return true;
            }

            var (dx, dy) = route.Steps[0];
            return MovementSystem.TryMoveChecked(guest, zone, dx, dy,
                () => zone.GetEntityCell(guest) == here && Coming());
        }

        /// <summary>One dish, off the counter's shelf and eaten, paid for if the resident can.</summary>
        private bool Serve(Zone zone)
        {
            var guest = ParentEntity;
            var counter = Counter;
            using var guard = ActionResolutionGuard.TryEnterAction(guest);
            if (guard == null) return false;
            var dish = Dish();
            var stock = counter.GetPart<InventoryPart>();
            var health = guest.GetStat("Hitpoints");
            if (dish == null || stock == null || health == null) return false;

            int worth = Math.Max(0, (int)(TradeSystem.GetItemValue(dish, 1) * RegionalValue.Modifier(dish, counter)));
            int purse = TradeSystem.GetDrams(guest);
            bool pays = worth > 0 && purse >= worth && Tender.For(counter) == TenderKind.Drams;
            int price = pays ? worth : 0;
            int units = dish.GetPart<StackerPart>()?.StackCount ?? 1;
            int priorMeals = Meals, priorNext = NextMealTick;
            var kitchen = counter.GetPart<MerchantKitchenPart>();
            int priorServed = kitchen?.Served ?? 0;

            var tx = new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(guest, guest, Name) || !tx.TryClaim(counter, guest, Name)
                    || !tx.TryClaim(dish, guest, Name)) return false;
                var source = InventoryTransferSnapshot.Capture(stock, dish);
                tx.Do(null, source.Restore);
                if (!source.Apply(() => stock.TryConsumeOne(dish)) || !source.ClaimChanges(tx, guest, Name))
                    return false;

                int healed = 0;
                if (dish.GetPart<FoodPart>() is { } food && !string.IsNullOrEmpty(food.Healing))
                {
                    int before = health.BaseValue;
                    int roll = Math.Max(0, DiceRoller.Roll(food.Healing, new Random(
                        unchecked(WorldClock.CurrentTick * 31 + (guest.ID ?? Name).GetHashCode()))));
                    tx.Do(() => health.BaseValue = Math.Min(health.Max, before + roll), () => health.BaseValue = before);
                    healed = health.Value - before;
                }
                if (price > 0) tx.DeferCurrencyTransfer(guest, counter, price);
                tx.Do(() =>
                {
                    Meals++;
                    NextMealTick = WorldClock.CurrentTick + MealIntervalTicks;
                    if (kitchen != null) kitchen.Served++;
                }, () =>
                {
                    Meals = priorMeals;
                    NextMealTick = priorNext;
                    if (kitchen != null) kitchen.Served = priorServed;
                });

                tx.BeforeCommit(() => guest.GetPart<SettlementMealPatronPart>() == this && Counter == counter
                    && counter.GetPart<InventoryPart>() == stock && guest.GetStat("Hitpoints") == health
                    && LocalGatheringClaims.Alive(counter) && counter.SpatialZone == zone
                    && guest.SpatialZone == zone && (price == 0 || TradeSystem.GetDrams(guest) >= price)
                    && (units > 1 ? WorldResourceActions.Carried(counter, dish, single: false)
                        : !stock.Objects.Contains(dish)));
                tx.AfterCommit(() =>
                {
                    MessageLog.Add(price > 0
                        ? $"{guest.GetDisplayName()} pays {counter.GetDisplayName()} {price} drams for {MealName}."
                        : $"{guest.GetDisplayName()} takes {MealName} from {counter.GetDisplayName()}'s counter.");
                    Diag.Record("trade", "SettlementMealTaken", guest, counter,
                        new { meal = Meal, price, healed, served = kitchen?.Served ?? 0, meals = Meals });
                });
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("trade", "SettlementMealInterrupted", guest, counter, new { error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}

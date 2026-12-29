from pathlib import Path
import sys
mc,ms=map(Path,sys.argv[1:])
s=mc.read_text().replace('!LocalPorterReservationPart.Blocks(item) && item.SpatialZone == null','MealStock(item) && item.SpatialZone == null')
s=s.replace('        static bool AvailableFood(','''        // Same ownership and reservation limits as a meal from camp storage.
        static bool MealStock(Entity item, InventoryTransaction tx = null) =>
            LooseStock.IsFree(item, tx) && !item.HasPart<RentalPart>() && !item.HasTag("Rentable")
            && !item.HasPart<CraftingMarkPart>() && item.GetPart<ReserveYieldPart>() is not { Released: false };

        static bool AvailableFood(''')
s=s.replace('|| string.IsNullOrEmpty(p.Purchase) && (ClayStop(viewer, box, zone) is not { } plan || Draft(plan) != p.Pickup))','''|| CompanionCareActions.WorkerMealHealing(food) != p.Healing
                    || string.IsNullOrEmpty(p.Purchase) && (FieldPickupPlanPart.FindForBox(viewer, box, zone, out _) is not { } plan
                        || Draft(plan) != p.Pickup))''')
s=s.replace('&& !LocalPorterReservationPart.Blocks(food) && CompanionCareActions.WorkerMealHealing(food) == healing;', '''&& MealStock(food, tx) && CompanionCareActions.WorkerMealHealing(food) == healing
                    && !MaterialProcessStock.ListedInGroundedContainer(zone, food, box)
                    && !LooseStock.ListedInGroundedInventory(zone, food);''')
mc.write_text(s)
s=ms.read_text().replace(':{plan.Revision}:{plan.MachinePlacement}',':{plan.MachinePlacement}').replace('        static string Draft(','''        // Guard and approach edits are independent of permission to eat.
        static string Draft(''')
ms.write_text(s)

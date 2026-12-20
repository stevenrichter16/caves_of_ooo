using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A repair workshop offers the bench and two materials. The authorized
    // mechanic brings a working hatchet, bills labor and spends the turn.
    internal sealed class RoadsideWorkshop : IRoadsideOffer
    {
        internal const string Service = "Runners";
        internal const int Labor = 2;
        public string Key => Service;
        public string Label => "runner repair with one timber and one cord";
        public int Units => 1;
        public int Price => 3;

        internal static Entity Supply(Entity box, string kind) => box.GetPart<ContainerPart>().Contents
            .FirstOrDefault(item => item?.BlueprintName == kind && PorterMealCache.PublicSupply(item, box)
                && Sound(item) && !item.HasPart<CargoPermitPart>());

        static bool Sound(Entity item) => !item.HasEffect<FrozenEffect>() && PreparationRecipeService.SoundTimberReady(item);

        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            // Until a yard actually commissions runner work here, don't
            // advertise a service that passing hand carriers cannot use.
            stock = facility = null;
            if (TurnManager.World?.Parts.OfType<BulkFreightPart>().Any(job =>
                !job.Paused && job.RepairFee > 0 && job.Supplier?.SpatialZone == zone
                && job.Box?.GetPart<SledLoadPart>()?.Sled != null) != true) return false;
            stock = Supply(box, "SalvagedTimber");
            facility = stock == null || Supply(box, "KnotflaxCord") == null ? null :
                RoadsideActions.Nearby(box, zone, CampKinds.Bench, bench => ForgeWorkReceipt.Ready(bench, zone));
            return facility != null;
        }

        internal static bool Open(RoadsideOfferPart grant, Entity mechanic)
        {
            var zone = mechanic.SpatialZone;
            return grant.Service == Service && grant.Units == 1 && grant.Current(mechanic, zone)
                && RoadsideActions.Standing(grant.Facility, grant.ParentEntity, zone, CampKinds.Bench)
                && CommercialExchange.Beside(mechanic, grant.Facility) && ForgeWorkReceipt.Ready(grant.Facility, zone);
        }

        internal static bool Materials(RoadsideOfferPart grant, Entity timber, Entity cord) =>
            timber != null && cord != null && grant.Stock == timber && grant.SecondaryID == cord.ID
            && Supply(grant.ParentEntity, "SalvagedTimber") == timber && Supply(grant.ParentEntity, "KnotflaxCord") == cord;

        internal static bool Spend(RoadsideOfferPart grant, Entity mechanic, List<Entity> costs, InventoryTransaction tx)
        {
            var box = grant.ParentEntity;
            if (!Open(grant, mechanic) || !Materials(grant, costs[0], costs[1])
                || !tx.TryClaim(box, mechanic, Service) || !tx.TryClaim(grant.Facility, mechanic, Service)) return false;
            foreach (var item in costs)
            {
                int count = BarterDeal.Units(item);
                if (!MaterialProcessService.ReserveInput(item, tx)
                    || !MaterialProcessPayment.Spend(mechanic, item, box, mechanic.SpatialZone, tx, () => Sound(item))) return false;
                tx.BeforeCommit(() => Sound(item) && LooseStock.IsFree(item, tx)
                    && (count == 1 ? item.GetPart<PhysicsPart>().InInventory == null && item.SpatialZone == null
                        : item.GetPart<PhysicsPart>().InInventory == box && BarterDeal.Units(item) == count - 1
                            && box.GetPart<ContainerPart>().Contents.Contains(item)));
            }
            return true;
        }
    }
}

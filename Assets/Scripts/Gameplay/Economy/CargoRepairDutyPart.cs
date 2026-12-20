using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed class CargoRepairReceiptPart : Part
    {
        public Entity Provider, Equipment, WorkshopHost;
        public string ID;
        public int Amount, Tick, Fault, WorkshopFee;
        public bool Repaired;
    }

    // A single paid opportunity at the equipment. The appointment never
    // substitutes its own materials, location, runner health or work recipe.
    public sealed class CargoRepairDutyPart : Part, IJourneyVisit, IJourneyCompletion
    {
        public Entity Sponsor, Equipment;
        public string ID;
        public int Fee, Fault, Authorization;
        public Entity Workshop, WorkshopHost;
        public string GrantID;
        public int WorkshopFee;

        RoadsideOfferPart Grant() => Workshop?.Parts.OfType<RoadsideOfferPart>()
            .FirstOrDefault(p => p.Service == RoadsideWorkshop.Service && p.GrantID == GrantID
                && p.Host == WorkshopHost && p.Fee == WorkshopFee && p.ParentEntity == Workshop);

        // Compare the delivered repair prices, retaining the existing contract
        // on a tie. An unaffordable or absent bench never blocks self-supply.
        internal static bool TryHireBest(string id, Entity owner, Entity provider, Entity equipment, int ceiling)
        {
            if (ceiling <= 0 || owner == null || provider?.SpatialZone is not { } zone) return false;
            var shops = zone.GetReadOnlyEntitiesWithPart<RoadsideOfferPart>()
                .SelectMany(e => e.Parts.OfType<RoadsideOfferPart>())
                .Where(p => p.Service == RoadsideWorkshop.Service && !string.IsNullOrEmpty(p.GrantID)
                    && p.Fee >= 0 && p.Fee <= ceiling - RoadsideWorkshop.Labor
                    && RoadsideWorkshop.Open(p, provider))
                .OrderBy(p => p.Fee).ThenBy(p => p.Y).ThenBy(p => p.X).ToArray();
            bool triedOwnStock = false;
            foreach (var shop in shops)
            {
                int total = shop.Fee + RoadsideWorkshop.Labor;
                if (total == ceiling && !triedOwnStock)
                {
                    if (TryHire(id, owner, provider, equipment, ceiling)) return true;
                    triedOwnStock = true;
                }
                if (TryHire(id, owner, provider, equipment, total, shop)) return true;
            }
            return !triedOwnStock && TryHire(id, owner, provider, equipment, ceiling);
        }

        RouteWorkMenu.Entry Inspect(Entity actor)
        {
            var sled = Equipment;
            if (sled == null || actor == null || Sponsor == null || Fee < 1
                || !CommercialExchange.Beside(actor, Sponsor) || !CommercialExchange.Willing(actor, Sponsor)
                || !MerchantStockService.CounterAvailable(Sponsor)
                || sled.GetPart<CargoPermitPart>() is not { } permit || permit.Revision != Authorization
                || permit.Principal != Sponsor || !CargoPermitPart.Granted(sled, actor, CargoUse.Repair)
                || sled.GetPart<CargoFittingsPart>() is not { RunnerFault: true } gear
                || gear.RunnerRevision != Fault || !CommercialExchange.Beside(actor, sled)) return null;
            var grant = Grant();
            if ((!string.IsNullOrEmpty(GrantID) || Workshop != null || WorkshopHost != null || WorkshopFee != 0)
                && (grant == null || !RoadsideWorkshop.Open(grant, actor)
                || Fee != (long)WorkshopFee + RoadsideWorkshop.Labor)) return null;
            var row = CargoWorkService.RepairQuote(gear, actor, actor.SpatialZone, grant);
            return row?.Before() == true ? row : null;
        }

        internal static bool TryHire(string id, Entity owner, Entity provider, Entity equipment, int fee)
            => TryHire(id, owner, provider, equipment, fee, null);

        static bool TryHire(string id, Entity owner, Entity provider, Entity equipment, int fee, RoadsideOfferPart grant)
        {
            int tick = WorldClock.CurrentTick;
            if (string.IsNullOrWhiteSpace(id) || owner == null || provider?.SpatialZone?.GetEntityCell(provider) is not { } at
                || equipment?.GetPart<CargoPermitPart>() is not { } permit
                || equipment.GetPart<CargoFittingsPart>() is not { RunnerFault: true } gear
                || provider.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)
                || equipment.HasPart<CargoLeasePart>() || provider.HasPart<JourneyPart>() || fee < 1
                || WorkEscrowPart.Spendable(owner) < fee || tick >= int.MaxValue - WorldClock.DayLengthTicks
                || owner.Parts.Any(p => p is CargoRepairReceiptPart record && record.ID == id)
                || TurnManager.World?.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false } schedule)
                return false;
            var job = new CargoRepairDutyPart
            {
                Sponsor = owner, Equipment = equipment, ID = id, Fee = fee, Fault = gear.RunnerRevision,
                Authorization = permit.Revision, Workshop = grant?.ParentEntity, WorkshopHost = grant?.Host,
                GrantID = grant?.GrantID, WorkshopFee = grant?.Fee ?? 0
            };
            if (job.Inspect(provider) == null) return false;
            var start = CargoRoutePlanner.Point(at);
            return BusinessAction.Try(tx =>
            {
                if (!tx.TryClaim(equipment, provider, "RepairRunners") || !tx.TryClaim(owner, provider, "FundRepair")
                    || !WorkEscrowPart.TryHold(owner, id, fee, tx)
                    || !WorkerCalendarPart.TryReserve(provider, id, owner.ID, tick, tick + WorldClock.DayLengthTicks, tx)
                    || !JourneyPart.TryBind(provider, id, owner.ID, new[] { start }, WalkPlan.PolicyVersion, new[] { 0 }, tx))
                    return false;
                tx.Do(() => provider.AddPart(job), () => provider.RemovePart(job));
                tx.BeforeCommit(() => job.ParentEntity == provider && job.Inspect(provider) != null);
                return schedule.TryEnroll(provider, tx);
            });
        }

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            var actor = ParentEntity;
            var payer = Sponsor;
            if (trip.ParentEntity != actor || occurrence != 0 || trip.WorkID != ID || payer?.ID != trip.OwnerID
                || WorkEscrowPart.Find(payer, ID) is not { } held || !tx.TryClaim(payer, actor, "SettleRepair")) return false;
            var quote = Inspect(actor);
            bool repaired = quote != null;
            if (repaired && !RouteWorkMenu.Stage(Equipment, actor, actor.SpatialZone, quote, tx)) return false;
            var grant = Grant();
            if (repaired && !string.IsNullOrEmpty(GrantID))
            {
                if (grant == null) return false;
                RoadsideActions.Credit(actor, grant, tx);
                tx.BeforeCommit(() => Grant() == grant && RoadsideWorkshop.Open(grant, actor));
            }
            int share = repaired ? WorkshopFee : 0;
            if (!held.TryClose(Fee, WorkshopHost, share, repaired ? actor : null, repaired ? Fee - share : 0, tx)) return false;
            var receipt = new CargoRepairReceiptPart
            {
                ID = ID, Tick = WorldClock.CurrentTick, Equipment = Equipment, Fault = Fault, Provider = actor,
                Amount = Fee, Repaired = repaired, WorkshopHost = WorkshopHost, WorkshopFee = share
            };
            tx.BeforeCommit(() => ParentEntity == actor && Sponsor == payer && Fee == receipt.Amount
                && ID == receipt.ID && Equipment == receipt.Equipment && (!repaired
                    || CommercialExchange.Beside(actor, payer) && CommercialExchange.Willing(actor, payer)
                    && Equipment.GetPart<CargoPermitPart>()?.Revision == Authorization));
            tx.ApplyAtCommit(() => payer.AddPart(receipt), () => payer.RemovePart(receipt));
            return true;
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            if (actor?.GetPart<JourneyPart>() is not { Arrived: true } trip || trip.WorkID != ID
                || !schedule.Workers.Contains(actor) || Sponsor == null
                || !Sponsor.Parts.Any(p => p is CargoRepairReceiptPart record && record.ID == ID)) return false;
            return BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, ID, Sponsor.ID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                return true;
            });
        }
    }
}

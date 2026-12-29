using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The client supplies raw meat. A commercial measure of salt,
    /// the batch of preserved food and the customer fee settle together.</summary>
    public sealed class PreservationPart : Part, IWorldAppointment
    {
        public Entity Counter, Customer, Rack;
        public string Purpose, Sale;
        public int NextTick, Batches;
        public bool RequiresRack;
        string IWorldAppointment.AppointmentID => "preserve." + Purpose;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int tick)
        {
            NextTick = tick > int.MaxValue - WorldClock.DayLengthTicks ? -1 : tick + WorldClock.DayLengthTicks;
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != true)
                BusinessAction.Try(tx => TryPreserve(tick, tx));
        }

        internal bool TryPreserve(int tick, InventoryTransaction tx)
        {
            if (Customer == null || !CommercialExchange.Beside(Customer, Counter) || tx == null
                || Counter.GetPart<PaidCounterWorkPart>() is not { } job || job.Use != Purpose || job.Customer != Customer
                || WorldLocationContext.For(Counter.SpatialZone)?.Factory is not { } factory
                || Customer.GetPart<InventoryPart>() is not { } pack) return false;
            var raw = pack.Objects.FirstOrDefault(i => i.BlueprintName == "RawMeat" && LooseStock.IsFree(i)
                && pack.CanConsumeOne(i) && MerchantStockService.Key(Customer, i) != null);
            if (raw != null && !string.IsNullOrEmpty(Sale))
                return TryCommission(raw,job,tick,tx);
            if (raw == null || !tx.TryClaim(raw, Customer, "Preservation") || !job.TryServe(tick, tx)) return false;
            var food = factory.CreateEntity("DriedMeat");
            if (food == null || !tx.TryClaim(food, Customer, "PreservedFood")) return false;
            var receipt = InventoryTransferSnapshot.Capture(pack, food);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.TryStageConsumeOne(raw,tx) && pack.AddRetrievedObject(food))) return false;
            int count = Batches;
            tx.BeforeCommit(() => Batches == count && pack.Objects.Contains(food) && BarterDeal.Units(food) == 1
                && food.GetPart<PhysicsPart>()?.InInventory == Customer && MerchantStockService.ValidFreshPayload(food));
            tx.ApplyAtCommit(() => Batches++, () => Batches = count);
            return true;
        }

        // The client sells the completed lot at the actual processing charge.
        // Repeat savings pass through to the purchasing shop. Both sides
        // must be able to fund their purchase before either is credited.
        bool TryCommission(Entity raw, PaidCounterWorkPart job, int tick, InventoryTransaction tx)
        {
            // Legacy commissions predate the pen. A new keeper cannot fall
            // back to counter-only work if the rack is missing or destroyed.
            var station = Rack;
            bool AtRack() => station == Rack && (station == null ? !RequiresRack : LocalLabor.AtStation(Customer, station));
            if (!AtRack()) return false;
            var market = LocalExportPart.Find(Counter, Sale);
            var salt = ForwardStockPart.Unused(Counter, Purpose);
            if (market == null || market.Full || market.Goods != "DriedMeat"
                || salt?.Cargo is not { BlueprintName: "PaleSalt" } measure || measure.ID != salt.LotID
                || job.Completed != Batches || Batches == int.MaxValue
                || !LocalLabor.CanTrade(Customer,Counter) || !tx.TryClaimAction(Customer)) return false;
            int prior = job.Tickets, count = Batches;
            if (prior == count) tx.Do(() => job.Tickets++, () => job.Tickets = prior);
            int fee = Counter.GetPart<RepeatCustomerPart>()?.Price(job,tick) ?? job.Fee;
            if (!job.TryServe(tick,tx) || !LocalLabor.Consume(Customer.GetPart<InventoryPart>(),raw,tx)) return false;
            var food = LocalLabor.Make(Customer,market.Goods,tx);
            if (food == null || !market.TrySell(Customer,food,salt.LotID,fee,tx)) return false;
            tx.BeforeCommit(() => AtRack() && Batches == count && job.Tickets == System.Math.Max(prior,count+1)
                && ForwardStockPart.Unused(Counter,Purpose) == salt);
            tx.ApplyAtCommit(() => Batches++, () => Batches = count);
            if (station != null) tx.AfterCommit(() =>
            {
                if (!MessageLog.CanObserve(Customer) || !MessageLog.CanObserve(station)) return;
                MessageLog.Add($"The {Customer.GetDisplayName()} rubs pale salt into the meat and packs a serving of dried meat.");
                var zone = station.SpatialZone;
                EntityVisualHooks.EmitTool(Customer, zone, zone.GetEntityCell(station), ToolGesture.SaltMeat, measure.BlueprintName);
            });
            return true;
        }
    }
}

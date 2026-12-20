using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    internal interface ILocalBatch
    {
        Entity Producer { get; }
        int Finished { get; }
        bool TryProduce(EntityFactory factory, int tick, InventoryTransaction tx);
    }

    /// <summary>Reopen a counter on a calendar even when no traveler is
    /// moving. A real batch makes one customer eligible to commission work.
    /// Payment and use commit independently from the earlier production.</summary>
    public sealed class CounterSchedulePart : Part, IWorldAppointment
    {
        public Entity Merchant, Client;
        public string CounterID, Use;
        public int NextTick, Interval = WorldClock.DayLengthTicks;
        public int LastBatchAt = -1;
        public bool Paused, SingleTicket;
        string IWorldAppointment.AppointmentID => "counter." + CounterID;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int tick)
        {
            NextTick = Interval > 0 && tick <= int.MaxValue - Interval ? tick + Interval : -1;
            if (Paused || ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures == true
                || !MerchantStockService.CounterAvailable(Merchant)
                || WorldLocationContext.For(Merchant.SpatialZone) is not { } map || Client == null) return;
            ILocalBatch supplier = null;
            PaidCounterWorkPart job = null;
            foreach (var part in Merchant.Parts)
            {
                if (part is ILocalBatch batch && batch.Producer == Client)
                {
                    if (supplier != null) return;
                    supplier = batch;
                }
                if (part is PaidCounterWorkPart work && work.Use == Use && work.Customer == Client)
                {
                    if (job != null) return;
                    job = work;
                }
            }
            if (supplier == null) return;
            if (BusinessAction.Try(t => supplier.TryProduce(map.Factory, tick, t))) LastBatchAt = tick;
            if (job == null) return;
            if (!SingleTicket) job.Tickets = Math.Max(job.Tickets, supplier.Finished);
            else if (LastBatchAt == tick && job.Tickets == job.Completed && job.Completed < int.MaxValue)
                job.Tickets++;
            if (job.Completed < job.Tickets) BusinessAction.Try(t => job.TryServe(tick, t));
        }
    }
}

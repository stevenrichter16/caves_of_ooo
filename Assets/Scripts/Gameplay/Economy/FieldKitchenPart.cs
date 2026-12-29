using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One worker runs a field kitchen. A spent pry can be
    /// straightened for the smith. Once all catches are open, the worker
    /// commissions spits instead, one per roast. Repaired cases stay open.</summary>
    public sealed class FieldKitchenPart : Part, IWorldAppointment
    {
        public Entity Cook, Counter, Hearth;
        public string Heating, Iron, FoodExport, MetalExport;
        public int NextTick, Roasts, Reclaimed, OpeningCases;
        string IWorldAppointment.AppointmentID => "kitchen." + Counter?.ID;
        int IWorldAppointment.Due => NextTick;

        internal bool Pending(PaidCounterWorkPart job) => Cook == job.Customer && Counter == job.ParentEntity
            && (job.Use == Iron && Reclaimed < job.Completed || job.Use == Heating && Roasts < job.Completed);

        internal bool NeedsSpit(PaidCounterWorkPart job) => Cook == job.Customer && Counter == job.ParentEntity
            && job.Use == Iron && job.Completed >= OpeningCases && Reclaimed == job.Completed && Heating != null;

        void IWorldAppointment.Review(int tick)
        {
            NextTick = LocalLabor.Tomorrow(tick);
            if (Counter == null || Cook == null || ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return;
            if (Reclaimed < OpeningCases) BusinessAction.Try(t => Recycle(tick, t));
            if (Heating != null) BusinessAction.Try(t => Roast(tick, t));
        }

        PaidCounterWorkPart Job(string use) => Counter.Parts.OfType<PaidCounterWorkPart>()
            .FirstOrDefault(j => j.Use == use && j.Customer == Cook);

        // Earn one future visit only when the corresponding paid input
        // was spent. Do not carry an unlimited backlog of demand.
        bool Commission(PaidCounterWorkPart job, int tick, InventoryTransaction tx)
        {
            var demand = ShopSupplyPart.Find(Counter, job.Use);
            var visit = ParentEntity.Parts.OfType<EquipmentAppointmentPart>()
                .FirstOrDefault(v => v.Customer == Cook && v.Merchant == Counter && v.Use == job.Use);
            if (job.Completed < job.Tickets) return demand?.Target == 1 && visit?.NextTick >= 0;
            if (visit == null || demand == null || job.Completed != job.Tickets || demand.Target != 0
                || job.Tickets == int.MaxValue || visit.NextTick >= 0 || tick >= int.MaxValue - WorldClock.DayLengthTicks)
                return false;
            int tickets = job.Tickets;
            tx.BeforeCommit(() => visit.ParentEntity == ParentEntity && visit.NextTick < 0 && demand.Target == 0
                && Job(job.Use) == job && job.Tickets == tickets && job.Completed == tickets);
            tx.ApplyAtCommit(() =>
            {
                job.Tickets++;
                demand.Target = 1;
                visit.NextTick = LocalLabor.Tomorrow(tick) - tick % WorldClock.DayLengthTicks - 1;
            }, () => { job.Tickets = tickets; demand.Target = 0; visit.NextTick = -1; });
            return true;
        }

        internal bool Recycle(int tick, InventoryTransaction tx)
        {
            var job = Job(Iron);
            var market = LocalExportPart.Find(Counter, MetalExport);
            if (Reclaimed >= OpeningCases || job == null || market == null || market.Full || job.Completed != Reclaimed + 1
                || !LocalLabor.CanTrade(Cook, Counter) || !tx.TryClaimAction(Cook)) return false;
            return Recover(job, market, tick, tx);
        }

        bool Recover(PaidCounterWorkPart job, LocalExportPart market, int tick, InventoryTransaction tx)
        {
            string cause = job.LastLotID;
            var tool = Cook.GetPart<FieldEquipmentOrderPart>();
            if (tool == null || Cook.GetPart<InventoryPart>() == null || market.Goods != "RecoveredIronBlank" || string.IsNullOrEmpty(cause)
                || ShopSupplyPart.Find(Counter, job.Use)?.Goods != "IronSpikeComponent") return false;
            int prior = Reclaimed;
            if (prior < OpeningCases)
            {
                bool Pried() => Cook.GetPart<InventoryPart>().Objects.Any(i => tool.Owned(i)
                    && i.GetPart<RepairablePart>() is { Repaired: true } r && r.RepairedBy == Counter
                    && r.RepairCauseID == cause);
                if (!Pried()) return false;
                tx.BeforeCommit(Pried);
            }
            var pack = Cook.GetPart<InventoryPart>();
            var spike = pack.Objects.FirstOrDefault(i => i.ID == cause && i.BlueprintName == "IronSpikeComponent"
                && i.HasPart<WeaponComponentPart>() && InventoryPart.GetItemWeight(i) == 3 && LooseStock.IsFree(i)
                && LocalGatheringClaims.Carried(i, Cook, pack) && pack.CanConsumeOne(i));
            if (spike == null || !LocalLabor.Consume(pack, spike, tx)) return false;
            var blank = LocalLabor.Make(Cook, market.Goods, tx);
            if (blank == null || !market.TrySell(Cook, blank, cause, job.Fee, tx)) return false;
            tx.BeforeCommit(() => Reclaimed == prior && job.LastLotID == cause && job.Completed == prior + 1);
            tx.ApplyAtCommit(() => Reclaimed++, () => Reclaimed = prior);
            return (prior + 1 == OpeningCases && Heating == null) || Commission(job, tick, tx);
        }

        internal bool Roast(int tick, InventoryTransaction tx)
        {
            // Existing kitchens predate the physical station. New cooks
            // have to bring the portion back to their own working hearth.
            bool AtHearth() => !Cook.HasTag("FieldCook") || LocalLabor.AtStation(Cook, Hearth);
            if (Cook == null || !AtHearth()) return false;
            var job = Job(Heating);
            var market = LocalExportPart.Find(Counter, FoodExport);
            bool spit = Iron != null && Reclaimed >= OpeningCases && Roasts >= OpeningCases;
            var metal = spit ? LocalExportPart.Find(Counter, MetalExport) : null;
            var iron = spit ? Job(Iron) : null;
            if (market == null || market.Full || job == null || job.Completed != Roasts + 1
                || spit && (iron == null || iron.Completed != Reclaimed + 1 || metal == null || metal.Full)
                || !LocalLabor.CanTrade(Cook, Counter) || !tx.TryClaimAction(Cook)) return false;
            var pack = Cook.GetPart<InventoryPart>();
            var tools = Cook.GetPart<FieldEquipmentOrderPart>();
            if (pack == null || tools == null) return false;
            var raw = pack.Objects.FirstOrDefault(i => i.BlueprintName == "RawMeat" && LooseStock.IsFree(i)
                && i.GetPart<CookablePart>()?.Into == market.Goods && pack.CanConsumeOne(i));
            var torch = pack.Objects.FirstOrDefault(i => i.BlueprintName == "Torch" && tools.Owned(i) && !i.HasEffect<BrokenEffect>()
                && i.GetPart<FuelPart>()?.FuelMass >= TorchRefuelPart.FuelPerMeasure);
            if (raw == null || torch == null || !tx.TryClaim(torch, Cook, "Roast")
                || !LocalLabor.Consume(pack, raw, tx)) return false;
            var fuel = torch.GetPart<FuelPart>();
            float before = fuel.FuelMass;
            var food = LocalLabor.Make(Cook, market.Goods, tx);
            if (food == null || !market.TrySell(Cook, food, job.LastLotID, job.Fee, tx)
                || spit && !Recover(iron, metal, tick, tx) || !Commission(job, tick, tx)) return false;
            int count = Roasts;
            tx.BeforeCommit(() => AtHearth() && torch.GetPart<FuelPart>() == fuel && tools.Owned(torch)
                && fuel.FuelMass == before && Roasts == count && job.Completed == count + 1);
            tx.ApplyAtCommit(() => { fuel.FuelMass -= TorchRefuelPart.FuelPerMeasure; Roasts++; },
                () => { fuel.FuelMass = before; Roasts = count; });
            return true;
        }
    }
}

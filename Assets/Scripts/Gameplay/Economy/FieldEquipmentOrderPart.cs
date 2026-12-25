using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>A finite allotment carried by a real customer. A released
    /// catch opens a functional case. A refill adds actual torch fuel.</summary>
    public sealed class FieldEquipmentOrderPart : Part, IDescribeState
    {
        const string Bill = "field-case-catch", Order = "FieldEquipmentOrder";
        public int CaseCount, Measures;
        public ReaderScope Scope => ReaderScope.Both;
        int IDescribeState.Order => 44;
        public string DescribeState(DescribeContext context)
        {
            var pack = ParentEntity?.GetPart<InventoryPart>();
            if (context.Owner != ParentEntity || pack == null) return null;
            var cases = pack.Objects.Where(item => Owned(item) && item.HasPart<RepairablePart>()).ToArray();
            int repaired = cases.Count(item => !item.GetPart<ContainerPart>().IsLocked);
            int fuel = (int)pack.Objects.Where(Owned).Sum(item => item.GetPart<FuelPart>()?.FuelMass ?? 0);
            string stock = $"Field cases open {repaired}/{CaseCount}. Torch fuel {fuel}/{Measures * TorchRefuelPart.FuelPerMeasure}.";
            if (!context.Full || Measures == 0 || TurnManager.World is not { } world) return stock;

            // A full day's work can leave an empty torch. Keep the contents
            // separate from the history of this buyer's paid refills and meals.
            var visit = world.Parts.OfType<EquipmentAppointmentPart>()
                .FirstOrDefault(v => v.Customer == ParentEntity && v.Kind == FieldWorkKind.Refill);
            if (visit?.Merchant is not { } merchant || ShopSupplyPart.Find(merchant, visit.Use)?.Goods != "LampOil"
                || merchant.Parts.OfType<PaidCounterWorkPart>()
                    .FirstOrDefault(j => j.Customer == ParentEntity && j.Use == visit.Use) is not { } job) return stock;
            if (visit.NextTick >= 0) stock += " The merchant refills torches with lamp oil.";
            if (job.Completed == 0) return stock;
            stock += job.Completed == 1 ? " Bought 1 refill." : $" Bought {job.Completed} refills.";
            var kitchen = world.Parts.OfType<FieldKitchenPart>()
                .FirstOrDefault(k => k.Cook == ParentEntity && k.Counter == merchant && k.Heating == visit.Use);
            if (kitchen is { Roasts: > 0 })
                stock += kitchen.Roasts == 1 ? " Cooked 1 roast." : $" Cooked {kitchen.Roasts} roasts.";
            return stock;
        }

        internal static Entity Prepare(EntityFactory factory, int cases, int measures, int purse)
        {
            if (factory == null || cases < 0 || measures < 0 || cases + measures < 1 || purse <= 0) return null;
            var actor = factory.CreateEntity("Creature");
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null || actor.GetPart<BrainPart>() is not { } brain) return null;
            actor.SetTag("Faction", "Villagers");
            var health = actor.GetStat("Hitpoints");
            health.Max = health.BaseValue = 20;
            TradeAppearance.Resident(actor, "equipment buyer", "&g");
            actor.GetPart<ExaminablePart>().Description = "Waiting for field cases and torches to be ready for the road.";
            brain.Passive = brain.Staying = true;
            brain.Wanders = brain.WandersRandomly = false;
            var job = new FieldEquipmentOrderPart { CaseCount = cases, Measures = measures };
            actor.AddPart(job);
            for (int i = 0; i < cases; i++)
            {
                var item = factory.CreateEntity("PhysicalObject");
                item.SetTag("Item");
                item.Properties[Order] = actor.ID;
                var shell = item.GetPart<RenderPart>();
                shell.DisplayName = "iron field case";
                shell.RenderString = "=";
                shell.RenderLayer = 4;
                item.GetPart<ExaminablePart>().Description = "A single-slot travel case with a metal catch.";
                var body = item.GetPart<PhysicsPart>();
                body.Takeable = true; body.Solid = false; body.Weight = 1;
                item.AddPart(new CompositionPart { MaterialsRaw = "Metal" });
                item.AddPart(new ContainerPart { MaxItems = 1 });
                item.AddPart(new RepairablePart { RecipeId = Bill });
                if (!pack.AddRetrievedObject(item)) return null;
            }
            int left = measures;
            while (left > 0)
            {
                var torch = factory.CreateEntity("Torch");
                if (torch?.GetPart<FuelPart>() is not { } fuel || fuel.MaxFuel < TorchRefuelPart.FuelPerMeasure)
                    return null;
                torch.Properties[Order] = actor.ID;
                torch.GetPart<LightSourcePart>().Enabled = false;
                int units = Math.Min(left, (int)(fuel.MaxFuel / TorchRefuelPart.FuelPerMeasure));
                fuel.FuelMass = 0;
                if (!pack.AddRetrievedObject(torch)) return null;
                left -= units;
            }
            TradeSystem.SetDrams(actor, purse);
            return actor;
        }

        internal bool Owned(Entity item) => item != null && item.GetProperty(Order) == ParentEntity.ID
            && WorldResourceActions.Carried(ParentEntity, item) && !LocalPorterReservationPart.Blocks(item)
            && item.GetPart<DestructiblePart>()?.Gone != true && !item.HasEffect<BurningEffect>();

        internal bool TryRepair(PaidCounterWorkPart service, InventoryTransaction tx)
        {
            var bill = RepairRecipeRegistry.Get(Bill);
            if (bill?.MaterialBlueprint != "IronSpikeComponent" || bill.Quantity != 1
                || ShopSupplyPart.Find(service.ParentEntity, service.Use)?.Goods != bill.MaterialBlueprint) return false;
            var shop = service.ParentEntity;
            bool Eligible(Entity e) => Owned(e) && e.GetPart<CompositionPart>()?.Contains(bill.Composition) == true
                && e.GetPart<ContainerPart>() is { Locked: false, NeedsRepair: true }
                && e.GetPart<RepairablePart>() is { Repaired: false, PortableEquipment: false, RecipeId: Bill };
            var target = ParentEntity.GetPart<InventoryPart>().Objects.FirstOrDefault(Eligible);
            if (target == null || !tx.TryClaim(target, shop, "RepairCatch")) return false;
            var fault = target.GetPart<RepairablePart>();
            var before = (fault.RepairedBy, fault.RepairCauseID, fault.RepairedZoneID);
            tx.BeforeCommit(() => service.Customer == ParentEntity && service.ParentEntity == shop && Eligible(target)
                && target.GetPart<RepairablePart>() == fault && RepairRecipeRegistry.Get(Bill) == bill);
            tx.ApplyAtCommit(() =>
            {
                fault.Repaired = true;
                fault.RepairedBy = shop;
                fault.RepairCauseID = service.LastLotID;
                fault.RepairedZoneID = shop.SpatialZone.ZoneID;
            }, () =>
            {
                fault.Repaired = false;
                (fault.RepairedBy, fault.RepairCauseID, fault.RepairedZoneID) = before;
            });
            tx.AfterCommit(() => RoadWearPart.Repair(shop, target));
            return true;
        }

        internal bool TryRefill(PaidCounterWorkPart service, InventoryTransaction tx)
        {
            var shop = service.ParentEntity;
            if (ShopSupplyPart.Find(shop, service.Use)?.Goods != "LampOil") return false;
            bool Eligible(Entity item) => Owned(item) && VesselTorchRefueling.Torch(ParentEntity, item);
            var torch = ParentEntity.GetPart<InventoryPart>().Objects.FirstOrDefault(Eligible);
            if (torch == null || !tx.TryClaim(torch, shop, "RefillOrder")) return false;
            var fuel = torch.GetPart<FuelPart>();
            float old = fuel.FuelMass, result = VesselTorchRefueling.Refueled(fuel);
            if (result <= old) return false;
            tx.BeforeCommit(() => service.Customer == ParentEntity && service.ParentEntity == shop
                && Eligible(torch) && torch.GetPart<FuelPart>() == fuel && fuel.FuelMass == old
                && VesselTorchRefueling.Refueled(fuel) == result);
            tx.ApplyAtCommit(() => fuel.FuelMass = result, () => fuel.FuelMass = old);
            return true;
        }
    }

    public enum FieldWorkKind { Catch, Refill }

    /// <summary>One appointment per line. A missed visit never tops up
    /// a wallet. The last paid job closes the corresponding purchase need.</summary>
    public sealed class EquipmentAppointmentPart : Part, IWorldAppointment
    {
        public Entity Customer, Merchant;
        public string Use;
        public FieldWorkKind Kind;
        public int NextTick;
        string IWorldAppointment.AppointmentID => "equipment." + Use;
        int IWorldAppointment.Due => NextTick;

        // A field order needs the merchant at a specific post, even
        // between visits. Recheck on waking and on restored seats.
        internal static bool NeedsCounter(Entity merchant)
        {
            if (merchant?.HasPart<PaidCounterWorkPart>() != true || merchant.SpatialZone == null
                || TurnManager.World is not { } world) return false;
            foreach (var part in world.Parts)
                if (part is EquipmentAppointmentPart visit && visit.Merchant == merchant
                    && visit.NextTick >= 0 && visit.Customer?.SpatialZone == merchant.SpatialZone)
                    return true;
            return false;
        }

        void IWorldAppointment.Review(int tick)
        {
            NextTick = tick <= int.MaxValue-WorldClock.DayLengthTicks ? tick+WorldClock.DayLengthTicks : -1;
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return;
            if (BusinessAction.Try(tx => TryServe(tick, tx)) && ShopSupplyPart.Find(Merchant, Use)?.Target == 0)
                NextTick = -1;
        }

        internal bool TryServe(int tick, InventoryTransaction tx)
        {
            if (Customer?.GetPart<FieldEquipmentOrderPart>() is not { } work
                || ShopSupplyPart.Find(Merchant, Use) is not { Target: 1 } demand) return false;
            var matching = Merchant.Parts.OfType<PaidCounterWorkPart>()
                .Where(job => job.Use == Use && job.Customer == Customer).Take(2).ToArray();
            if (matching.Length != 1) return false;
            var job = matching[0];
            var kitchens = ParentEntity.Parts.OfType<FieldKitchenPart>();
            if (kitchens.Any(k => k.Pending(job)) || !job.TryServe(tick, tx)) return false;
            if (Kind == FieldWorkKind.Catch)
            {
                if (!kitchens.Any(k => k.NeedsSpit(job)) && !work.TryRepair(job, tx)) return false;
            }
            else if (Kind != FieldWorkKind.Refill || !work.TryRefill(job, tx)) return false;
            int tickets = job.Tickets;
            tx.BeforeCommit(() => Customer.GetPart<FieldEquipmentOrderPart>() == work && Merchant == job.ParentEntity
                && job.Tickets == tickets && demand.Target == 1);
            if (job.Completed+1 == tickets) tx.ApplyAtCommit(() => demand.Target = 0, () => demand.Target = 1);
            return true;
        }
    }
}

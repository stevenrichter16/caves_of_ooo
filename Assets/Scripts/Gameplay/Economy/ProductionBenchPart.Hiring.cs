using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A vacant workshop retains its counter, production history, land and appointments.
    /// A player can pay a signing wage at the bench. Supplies must still be gathered or bought.</summary>
    public sealed partial class ProductionBenchPart : IInventoryActionReceiptOwner, IDescribeQuickWorldState
    {
        public const string HirePrefix = "WorkshopHire|";

        LocalSupplyPart Workshop(Zone zone)
        {
            if (zone == null || ParentEntity?.SpatialZone != zone || LocalRecipe.For(Goods) is not { UsesAnvil: false }
                || string.IsNullOrEmpty(MerchantID) || ParentEntity.GetPart<ProductionBenchPart>() != this) return null;
            foreach (var shop in zone.GetReadOnlyEntitiesWithPart<LocalSupplyPart>())
            {
                if (shop.ID != MerchantID) continue;
                var order = shop.GetPart<LocalSupplyPart>();
                if (order.MerchantID == MerchantID && order.Station == ParentEntity && order.StationID == ParentEntity.ID
                    && order.Goods == Goods && order.Site == zone.ZoneID)
                    return order;
            }
            return null;
        }

        // Only a confirmed death opens this job. A worker walking to the pen, waiting
        // on a blocked path, or simply away from the active zone still holds the post.
        LocalSupplyPart Vacancy(Zone zone) => Workshop(zone) is { Worker: { } worker } job
            && worker.ID == job.WorkerID && CombatSystem.IsDeathHandled(worker) ? job : null;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 48;
        public string DescribeState(DescribeContext context) =>
            context.Owner == ParentEntity && Vacancy(context.Zone) is { } job
                ? $"Vacant. Stand beside the {ParentEntity.GetDisplayName()} and press C to hire a new {LocalRecipe.For(Goods).Occupation} for {job.Price} drams."
                : DescribeOilWork(context);

        IEnumerable<RouteWorkMenu.Entry> Offers(Entity actor, Zone zone, InventoryActionList rows)
        {
            var world = TurnManager.World;
            var turns = TurnManager.Active;
            var station = ParentEntity;
            if (actor?.HasTag("Player") != true || world == null || turns == null
                || !RouteWorkMenu.ActorReady(actor, zone) || Vacancy(zone) is not { } job
                || WorldLocationContext.For(zone) is not { Factory: { } factory } map) yield break;
            var shop = job.ParentEntity;
            var previous = job.Worker;
            var at = zone.GetEntityCell(station);
            var origin = zone.GetEntityCell(actor);
            var recipe = LocalRecipe.For(Goods);
            int fee = job.Price;
            bool Here() => turns == TurnManager.Active && world == TurnManager.World && map.ActiveZone == zone
                && map.Factory == factory && zone.GetEntityCell(actor) == origin && actor.HasTag("Player")
                && RouteWorkMenu.ActorReady(actor, zone) && WorldResourceActions.Nearby(actor, station, zone)
                && WorldResourceActions.DisclosedGroundOccupant(station, zone, at) && LocalLabor.Sound(station)
                && at.Level == WalkLevel.Ground && at.X == job.X && at.Y == job.Y && !at.IsFoundation
                && CommercialExchange.Beside(shop, station) && MerchantStockService.CounterAvailable(shop)
                && CommercialExchange.CanMeet(actor, shop) && job.Price == fee && fee > 0;
            if (!Here()) yield break;
            string label = $"Hire {recipe.Occupation} ({fee} drams)";
            bool canPay = WorkEscrowPart.Spendable(actor) >= fee;
            if (!canPay || at.Occupants.Any(e => e.HasTag("Creature")))
            {
                string reason = !canPay
                    ? $"You need {fee} drams for the signing wage." : $"Clear the {recipe.Bench} tile first.";
                rows.AddDisabled("WorkshopHire", label, "workshop-unavailable", reason, 'h', 19);
                yield break;
            }

            // Transfer only this job's standing appointments. Journey state, carried
            // stock, old balances, and receipts belong to the original employee.
            var shifts = world.Parts.OfType<GatheringShiftPart>().Where(s => s.Workplace == station)
                .Select(s => (shift: s, crop: s.Crop)).ToArray();
            var schedules = world.Parts.OfType<CounterSchedulePart>()
                .Where(s => s.Merchant == shop && s.Client == previous).ToArray();
            var purchases = world.Parts.OfType<LocalPurchasePart>()
                .Where(p => p.Counter == shop && p.Client == previous).ToArray();
            var services = shop.Parts.OfType<PaidCounterWorkPart>().Where(p => p.Customer == previous).ToArray();
            if (schedules.Length == 0) yield break;

            bool Assigned(Entity worker) => job.Worker == worker && job.WorkerID == worker.ID
                && shifts.All(s => s.shift.ParentEntity == world && s.shift.Workplace == station && s.shift.Worker == worker
                    && s.crop != null && s.shift.Crop == s.crop && s.crop.KeeperID == worker.ID)
                && schedules.All(s => s.ParentEntity == world && s.Merchant == shop && s.Client == worker)
                && purchases.All(p => p.ParentEntity == world && p.Counter == shop && p.Client == worker)
                && services.All(p => p.ParentEntity == shop && p.Customer == worker);
            void Assign(Entity worker)
            {
                job.Worker = worker;
                job.WorkerID = worker.ID;
                foreach (var (shift, crop) in shifts)
                {
                    shift.Worker = crop.Keeper = worker;
                    crop.KeeperID = worker.ID;
                }
                foreach (var schedule in schedules) schedule.Client = worker;
                foreach (var purchase in purchases) purchase.Client = worker;
                foreach (var service in services) service.Customer = worker;
            }

            Entity replacement = null;
            yield return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = at, Key = HirePrefix + previous.ID, Label = label,
                Hint = "Pay the new worker once. They take over the scheduled work and bring no supplies.",
                Claims = new[] { shop }.Concat(shifts.Select(s => s.shift.Source)).ToArray(),
                Before = () => Here() && Vacancy(zone) == job && Assigned(previous) && WorkEscrowPart.Spendable(actor) >= fee,
                Apply = tx =>
                {
                    replacement = LocalSupplyPart.CreateWorker(factory, recipe);
                    if (replacement?.GetPart<InventoryPart>() is not { Objects: { Count: 0 }, EquippedItems: { Count: 0 } }
                        || TradeSystem.GetDrams(replacement) != 0 || !tx.TryClaim(replacement, actor, "WorkshopHire")
                        || !LocalPorterPart.ClearStep(replacement, zone, at)) return false;
                    replacement.AddPart(new LocalProducerPart { MerchantID = MerchantID, Goods = Goods, Provisioned = true });
                    if (previous.HasTag("InkMaker"))
                    {
                        replacement.SetTag("InkMaker");
                        replacement.GetPart<RenderPart>().ColorString = "&g";
                    }
                    var brain = replacement.GetPart<BrainPart>();
                    brain.CurrentZone = zone;
                    brain.Stay(at.X, at.Y);
                    bool placed = false;
                    tx.Do(() => placed = zone.AddEntity(replacement, at.X, at.Y),
                        () => { if (placed) replacement.SpatialZone?.RemoveEntity(replacement); });
                    if (!placed) return false;
                    tx.Do(() => Assign(replacement), () => Assign(previous));
                    tx.Do(() => turns.EnterActiveZone(replacement, zone), () => turns.RemoveEntity(replacement));
                    tx.DeferCurrencyTransfer(actor, replacement, fee);
                    tx.AfterCommit(() => MessageLog.Add($"You pay {fee} drams. A new {recipe.Occupation} takes the post."));
                    return true;
                },
                After = () => Here() && Assigned(replacement) && turns.IsRegistered(replacement)
                    && zone.GetEntityCell(replacement) == at && job.Ready(shop, WorldClock.CurrentTick)
                    && WorkEscrowPart.Spendable(actor) >= fee
            };
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(HirePrefix, StringComparison.Ordinal) == true
            && ParentEntity?.GetPart<ProductionBenchPart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" && e.GetParameter<InventoryActionList>("Actions") is { } rows)
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                AddTradeAction(actor, zone, rows);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, Offers(actor, zone, rows), true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, producer: this))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }
    }
}

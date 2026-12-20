using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class ForwardStockPart : IInventoryActionReceiptOwner
    {
        const string Key = "ReturnShipment|";

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<ForwardStockPart>() == this
            && command?.StartsWith(Key, System.StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    ReturnsFrom(actor, zone), true, producer: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, producer: this))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }

        internal IEnumerable<RouteWorkMenu.Entry> ReturnsFrom(Entity actor, Zone zone)
        {
            var shop = ParentEntity;
            if (zone == null || shop?.SpatialZone != zone || actor?.SpatialZone != zone || !RouteWorkMenu.ActorReady(actor, zone))
                yield break;
            var at = zone.GetEntityCell(shop);
            foreach (var part in TurnManager.World.Parts)
            {
                if (part is not BarterCircuitPart line || line.Home != shop || line.RoadID != Exchange
                    || line.Worker?.GetPart<ExchangeDutyPart>() is not { Stage: ExchangeStage.Swapped } order
                    || !CombatSystem.IsDeathHandled(line.Worker) || order.Taken == null) continue;
                var item = order.Taken;
                int wage = order.Wage;
                bool Here() => ParentEntity == shop && line.ParentEntity == TurnManager.World
                    && line.Worker == order.ParentEntity && order.Home == shop && order.Wage == wage
                    && line.LastOrderID == order.ID && order.Taken == item
                    && RouteWorkMenu.ActorReady(actor, zone) && WorldResourceActions.Nearby(actor, shop, zone)
                    && WorldResourceActions.DisclosedGroundOccupant(shop, zone, at) && zone.GetEntityCell(shop) == at
                    && CommercialExchange.CanMeet(actor, shop) && MerchantStockService.CounterAvailable(shop);
                yield return new RouteWorkMenu.Entry
                {
                    Key = Key + order.ID, Label = $"Return the lost salt ({wage} drams)",
                    Hint = "Give Tally the marked load from Wellmeet and collect its outstanding delivery fee.",
                    Actor = actor, Zone = zone, Cell = at, Claims = new[] { item },
                    Before = () => Here() && Waiting?.OrderID == order.SourceID && ReturnRoom()
                        && order.Stage == ExchangeStage.Swapped && WorkEscrowPart.Find(shop, order.ID)?.Amount == wage
                        && CommercialLotPart.Matches(actor, item, order.TakeKey, order.ID, 1),
                    Apply = tx => order.Receive(actor, tx),
                    After = () => Here() && item.GetPart<PhysicsPart>().InInventory == shop,
                    Publish = () => MessageLog.Add($"You return the salt to Tally and earn {wage} drams.")
                };
            }
        }
    }
}

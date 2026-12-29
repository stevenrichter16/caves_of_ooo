using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One local, turn-consuming action. The ordinary save records the
    /// position, while the tile renderer handles the motion between positions.</summary>
    public sealed class MarketWinchPart : Part, IMarksActionCells
    {
        public override string Name => "MarketWinch";
        public bool Raised;
        const string Prefix = "WorkMarketWinch|";
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query = e.ID == "GetInventoryActions";
            if (!query && (e.ID != "InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))
                return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (zone?.ZoneID != MarketLandingSite.ZoneID || !WorldResourceActions.Nearby(actor, ParentEntity, zone))
                return true;
            var cell = zone.GetEntityCell(ParentEntity);
            bool Ready() => WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)
                && WorldResourceActions.Nearby(actor, ParentEntity, zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
            if (!Ready()) return true;
            string command = Prefix + ParentEntity.ID + (Raised ? "|down" : "|up");
            if (query)
            {
                e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint("WorkMarketWinch",
                    Raised ? "lower the sling" : "raise the sling", command,
                    Raised ? "Set the bundle into the skiff." : "Haul the bundle clear of the skiff.",
                    'w', 100, time: ActionTime.OneAction);
                return true;
            }
            if (command != e.GetStringParameter("Command") || e.GetParameter<Entity>("Item") != ParentEntity ||
                e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx ||
                !tx.TryClaim(ParentEntity, actor, command)) return true;
            bool before = Raised;
            tx.Do(() => Raised = !before, () => Raised = before);
            tx.BeforeCommit(() => Raised != before && Ready());
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(cell, "Market winch");
                MessageLog.Add(Raised ? "The ropes creak. The bale rises clear of the gunwale." : "The bale settles into the skiff.");
            });
            e.Handled = true;
            return false;
        }
    }
}

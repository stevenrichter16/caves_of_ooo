using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    internal static class SupperProvision
    {
        internal const string Claimed = "Learn.SillHearthbulbTaken";
        internal const string Command = "TakeSillLessonHearthbulb";

        internal static bool IsVillageOven(Entity owner, Zone zone) =>
            zone?.ZoneID == WorldMap.StartingZoneID && owner?.GetPart<OvenSitePart>() is OvenSitePart oven
            && oven.SettlementId == zone.ZoneID && oven.SiteId == SettlementSiteDefinitions.VillageOvenSiteId
            && WorldResourceActions.Ground(owner, zone);

        static bool Available(Entity actor, Entity oven, Zone zone) => actor != null
            && StoryletPart.LocalPlayer == actor && StoryletPart.Current?.IsQuestActive(GuidedLesson.Supper) == true
            && actor.GetIntProperty(Claimed) == 0 && IsVillageOven(oven, zone)
            && WorldResourceActions.Nearby(actor, oven, zone)
            && WorldResourceActions.DisclosedGroundOccupant(oven, zone, zone.GetEntityCell(oven));

        internal static void Handle(Entity oven, GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (!Available(actor, oven, zone)) return;
            if (e.ID == "GetInventoryActions")
            {
                e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint("SupperProvision", "take a hearthbulb for supper", Command,
                    "One raw hearthbulb from the village kitchen for your cooking lesson.", '\0', 22, false, ActionTime.OneAction);
                return;
            }
            if (e.GetStringParameter("Command") != Command) return;
            var pack = actor.GetPart<InventoryPart>();
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (pack == null || tx == null || !tx.TryClaim(actor, actor, Command) || !tx.TryClaim(oven, actor, Command)) return;
            var bulb = MaterialReactionResolver.Factory?.CreateEntity("Hearthbulb");
            if (bulb?.HasPart<CookablePart>() != true || !tx.TryClaim(bulb, actor, Command)) return;
            var receipt = InventoryTransferSnapshot.Capture(pack, bulb);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.AddCraftedUnit(bulb, out _) && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight))
                || !receipt.ClaimChanges(tx, actor, Command))
            { MessageLog.Add("Make room in your pack for the hearthbulb."); return; }
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(() => Available(actor, oven, zone) && actor.GetPart<InventoryPart>() == pack);
            tx.AfterCommit(() => { actor.SetIntProperty(Claimed, 1); MessageLog.Add("You take one raw hearthbulb from the village kitchen."); });
            e.Handled = true;
        }
    }
}

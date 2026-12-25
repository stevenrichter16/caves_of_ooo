using System.Linq;
namespace CavesOfOoo.Core
{
    /// <summary>A workshop loading spot derived from the actual saved town and its trade service.</summary>
    internal static class CinderholdLoadingVerge
    {
        private const int X = 34, Y = 15;
        internal const string Landmark = "on the marked grass just west of the well square’s southwest corner";

        internal static Cell CellIn(Zone zone) => CinderholdCompositionPlan.IsSupportedZone(zone?.ZoneID) ? zone.GetCell(X, Y) : null;

        internal static bool PermitsBox(Cell cell, Entity fixture) =>
            fixture?.BlueprintName == "CampBox" && fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Box
            && fixture.HasPart<ContainerPart>() && IsMarked(cell);

        internal static bool IsMarked(Cell cell)
        {
            if (cell is not { X: X, Y: Y, IsInterior: false } || cell.ParentZone is not { } zone
                || !CinderholdCompositionPlan.IsSupportedZone(zone.ZoneID) || zone.GetCell(X, Y) != cell
                || WorldLocationContext.For(zone) is not { } manager
                || !AreaCompositionScope.IsCinderholdSite(manager.WorldMap?.GetPOI(6, 6))) return false;

            int grass = 0;
            foreach (var ground in cell.Objects)
            {
                if (!WorldInteractionSystem.IsTerrain(ground)) continue;
                if (ground.BlueprintName != "Grass" || !ground.HasTag("Terrain")
                    || ground.GetPart<PhysicsPart>() is not { Takeable: false, Solid: false, InInventory: null }) return false;
                grass++;
            }
            if (grass != 1) return false;

            foreach (var buyer in zone.GetReadOnlyEntitiesWithPart<MerchantPickupPart>())
            {
                if (buyer.BlueprintName != "Weaponsmith" || buyer.GetProperty("SettlementId") != zone.ZoneID
                    || buyer.GetPart<TraderPart>()?.StockTable != "WeaponsmithStock"
                    || !WorldResourceActions.Ground(buyer, zone) || !LocalGatheringClaims.Alive(buyer)
                    || buyer.GetPart<MerchantPickupPart>() is not { LoadingPost: null, Worker: { } worker } order
                    || !WorkshopQuenchStock.Supported.All(m => order.Accepts(m.Blueprint))
                    || worker.BlueprintName != CinderholdCompositionPlan.WorkshopPorter
                    || worker.GetProperty("SettlementId") != zone.ZoneID
                    || !WorldResourceActions.Ground(worker, zone) || !LocalGatheringClaims.Alive(worker)
                    || worker.GetPart<MerchantPickupCarrierPart>()?.Buyer != buyer) continue;
                return true;
            }
            return false;
        }

        internal static string Notice(Entity owner, Zone zone) =>
            owner?.BlueprintName == "CinderholdNoticeBoard" && owner.GetProperty("SettlementId") == zone?.ZoneID
            && WorldResourceActions.Ground(owner, zone) && IsMarked(zone.GetCell(X, Y))
                ? $"Set a camp box {Landmark}. Leave "
                    + WorkshopQuenchStock.AcceptedNames + " in the box and arrange pickup with the weaponsmith."
                : null;
    }
}

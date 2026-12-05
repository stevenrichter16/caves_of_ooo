namespace CavesOfOoo.Core
{
    internal static class CinderholdWorkshopYard
    {
        private const string Yard = "Eastern forge yard.";

        internal static string Describe(Zone zone, Cell cell)
        {
            if (!CinderholdCompositionPlan.IsSupportedZone(zone?.ZoneID) || !VisiblePaving(zone, cell)
                || !AreaCompositionScope.IsCinderholdSite(WorldLocationContext.For(zone)?.WorldMap?.GetPOI(6, 6))) return null;

            // The part index follows installed owners, including those restored from a save.
            // The forge and anvil occupied the same interior row before the yard had a moss patch.
            var forges = zone.GetReadOnlyEntitiesWithPart<ForgePart>();
            for (int i = 0; i < forges.Count; i++)
            {
                var forge = forges[i];
                var hearth = zone.GetEntityCell(forge);
                if (forge.BlueprintName != "TinkersForge" || forge.GetProperty("SettlementId") != zone.ZoneID
                    || hearth?.IsInterior != true || !WorldResourceActions.Ground(forge, zone)) continue;
                var anvil = zone.GetCell(hearth.X + 5, hearth.Y);
                if (anvil?.IsInterior != true || cell.X < anvil.X || cell.Y <= anvil.Y
                    || OwnerAt(anvil, "SmithAnvil")?.GetProperty("SettlementId") != zone.ZoneID) continue;

                var eastWall = RoofEdge(zone, anvil, 1, 0);
                var southWall = RoofEdge(zone, anvil, 0, 1);
                if (eastWall == null || southWall == null || cell.X >= eastWall.X
                    || cell.Y <= southWall.Y || cell.Y > southWall.Y + 5) continue;

                var bed = zone.GetCell(eastWall.X - 1, southWall.Y + 3);
                if (!VisiblePaving(zone, bed)) return Yard + " Follow the paving to its eastern edge.";
                var patch = OwnerAt(bed, CinderholdCompositionPlan.FireMossPatch);
                if (patch == null || !WorldResourceActions.DisclosedGroundOccupant(patch, zone, bed))
                    return Yard + " No fire-moss is visible on the paving at its edge.";
                if (patch.GetPart<HarvestablePart>() is { Harvested: false, YieldBlueprint: "FireMoss", YieldMin: 3, YieldMax: 3, YieldChance: 100 })
                    return Yard + " Three mats of fire-moss cling to the stone at its edge.";
                return Yard + " A fire-moss patch lies at its edge.";
            }
            return null;
        }

        private static Cell RoofEdge(Zone zone, Cell start, int dx, int dy)
        {
            var current = start;
            while (current?.IsInterior == true)
                current = zone.GetCell(current.X + dx, current.Y + dy);
            return OwnerAt(current, "SandstoneWall") != null ? current : null;
        }

        private static bool VisiblePaving(Zone zone, Cell cell) =>
            cell?.IsInterior == false && CellStatusReadout.IsDisclosedCell(zone, cell)
            && WorldResourceActions.DisclosedGroundOccupant(OwnerAt(cell, "RoadStone"), zone, cell);

        private static Entity OwnerAt(Cell cell, string blueprint)
        {
            if (cell == null) return null;
            foreach (var owner in cell.Objects)
                if (owner.BlueprintName == blueprint && WorldResourceActions.Ground(owner, cell.ParentZone)) return owner;
            return null;
        }
    }
}

using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Fire on the ground reaches what grows there (Docs/SYSTEMIC-DEPTH.md §S20).
    /// One touch dries a watered bed; a dry crop burns away and leaves the bed.
    /// Standing water or ice on the tile takes the heat instead. Called where
    /// flame is written to a tile, never by lingering warmth, so a hearth or a
    /// warm day cannot cook a field.
    /// </summary>
    internal static class CropFire
    {
        internal static void Touch(Zone zone, int x, int y, Entity source)
        {
            var cell = zone?.GetCell(x, y);
            if (cell == null) return;
            for (int i = cell.Objects.Count - 1; i >= 0; i--)
            {
                // Settling growth can drop a finished crop, so the list may have shrunk.
                if (i >= cell.Objects.Count) continue;
                if (cell.Objects[i]?.GetPart<CropPart>() is not { } crop || !CropTime.IsCurrentOwner(crop, zone)) continue;
                if (TileReactionSystem.HasCoatingFamily(zone.TileState, x, y, "water")
                    || zone.TileState.HasCoating(x, y, "ice")) return;
                if (TurnManager.Active != null && (!CropTime.Reconcile(crop, zone, WorldClock.CurrentTick)
                    || !CropTime.IsCurrentOwner(crop, zone))) continue;
                Scorch(crop, zone, cell, source);
            }
        }

        static void Scorch(CropPart crop, Zone zone, Cell cell, Entity source)
        {
            var owner = crop.ParentEntity;
            string name = owner.GetDisplayName();
            bool seen = cell.IsVisible && SettlementRuntime.ActiveZone == zone;
            if (crop.MoistureTicks > 0)
            {
                crop.MoistureTicks = 0;
                crop.GrowthWetTickRemainder = 0;
                crop.OnDriedOut();
                if (seen) MessageLog.Add("Fire dries the soil around the " + name + ". It still stands.");
                Record("CropDriedByFire", source, owner, cell);
                return;
            }
            // Read the claim while the crop still stands in its bed.
            var gathering = source?.HasTag("Player") == true ? LocalGatheringClaims.CaptureHarvest(source, owner, zone) : null;
            if (!zone.RemoveEntity(owner)) return;
            ZoneRenderHooks.MarkCellDirty(cell, "CropBurned");
            if (seen) MessageLog.Add("The dry " + name + " burns away.");
            Record("CropBurned", source, owner, cell);
            if (gathering != null && !gathering.Allowed) gathering.Claim.RecordBreach(source, zone, cell, "burn");
        }

        static void Record(string kind, Entity source, Entity owner, Cell cell)
        {
            if (Diag.IsChannelEnabled("crop"))
                Diag.Record("crop", kind, source, owner, new { x = cell.X, y = cell.Y });
        }
    }
}

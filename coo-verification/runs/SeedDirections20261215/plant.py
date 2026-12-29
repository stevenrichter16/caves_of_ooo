from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Farming/SeedPart.cs');s=p.read_text()
a=s.index('                    // The plain plant')
b=s.index('\n                }\n                return true;',a)
s=s[:a]+'''                    var actor = e.GetParameter<Entity>("Actor") ?? ParentEntity.GetPart<PhysicsPart>()?.InInventory;
                    var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                    var standing = WorldResourceActions.ActorCurrent(actor, zone) ? zone.GetEntityCell(actor) : null;
                    var (code, reason) = GroundRefusal(zone, standing, false);
                    if (reason != null)
                        actions.AddDisabled("Plant", "plant here", code, reason, 'p', 20);
                    else
                        actions.AddActionWithHint("Plant", "plant here", "PlantSeed",
                            "Plant one seed where you're standing.", 'p', 20, false, ActionTime.Free)
                            .AtCell(standing.X, standing.Y).InGroup(ToolGroups.Plant);

                    // An adjacent bed is a different, one-turn action. The player
                    // sees a direction while the command still targets that cell.
                    if (standing == null) return true;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var bed = zone.GetCell(standing.X + dx, standing.Y + dy);
                        if (!CanPlantAt(zone, bed, true)) continue;
                        string bearing = SoundingRodPart.Bearing(dx, dy);
                        actions.AddActionWithHint("PlantAdjacent", "plant in the bed to the " + bearing,
                            AdjacentPrefix + Uri.EscapeDataString(zone.ZoneID) + "|" + bed.X + "|" + bed.Y,
                            "Plant one seed in this prepared bed.", '\\0', 19, false, ActionTime.OneAction)
                            .AtCell(bed.X, bed.Y).InGroup(ToolGroups.Plant);
                    }''' +s[b:]
a=s.index('        /// <summary>Whether a seed')
b=s.index('        private bool DoPlant',a)
s=s[:a]+'''        // Shared by the pack, the cell menu, guided planting and the final
        // payment check. Never inspect an unseen neighbor to suggest a bed.
        internal bool CanPlantAt(Zone zone, Cell cell, bool preparedBedRow)
            => GroundRefusal(zone, cell, preparedBedRow).reason == null;

        private (string code, string reason) GroundRefusal(Zone zone, Cell cell, bool adjacent)
        {
            if (zone == null || cell == null || cell.ParentZone != zone)
                return ("no_cell", "There is no ground here to plant in.");
            if (adjacent && !RouteWorkMenu.Visible(cell))
                return ("out_of_sight", "Move where you can see that spot.");
            if (BarrenGroundRules.IsBarren(cell))
                return ("barren", "This ground is barren. Choose another spot.");
            bool plantable = false;
            foreach (var ground in cell.Objects)
                if (ground.HasTag("Terrain") && ground.HasTag("Plantable")) { plantable = true; break; }
            if (!plantable) return ("not_plantable", "The ground here is too hard to plant in.");
            if (cell.HasObjectWithPart<CropPart>())
                return ("already_planted", "Something is already growing here.");
            if ((RequireCultivatedSoil || adjacent) && !CultivatedSoilPart.IsCultivated(zone, cell))
            {
                if (cell.HasObjectWithPart<LiquidPoolPart>())
                    return ("flooded", "Water covers this spot. Choose a dry bed.");
                return ("not_cultivated", "This seed needs tilled soil. Use a hoe or choose a prepared bed.");
            }
            return (null, null);
        }

''' +s[b:]
a=s.index('            if (cell == null)',s.index('        private bool DoPlant'))
b=s.index('            // Factory initialization',a)
s=s[:a]+'''            var (code, reason) = GroundRefusal(zone, cell, adjacent);
            if (reason != null)
            {
                Reject(actor, code, reason);
                return false;
            }

''' +s[b:]
a=s.index('                    || cell.HasObjectWithPart<CropPart>() || BarrenGroundRules.IsBarren(cell))')
b=s.index('            }\n            if (!Current()',a)
s=s[:a]+'''                    || !CanPlantAt(zone, cell, adjacent)) return false;
                return !(requireSoil || adjacent) || ReferenceEquals(SettlementRuntime.ActiveZone, zone);
'''+s[b:]
p.write_text(s)

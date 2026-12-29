from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Farming/SeedPart.cs')
s=p.read_text()
def rep(x,y):
 global s
 assert s.count(x)==1,x
 s=s.replace(x,y)
rep('public class SeedPart : Part','public class SeedPart : Part, IInventoryActionReceiptOwner')
rep('        public override bool HandleEvent', '''        // Planting records just the seed and the new crop. A refusal must
        // not undo independent damage or other inventory changes.
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<SeedPart>() == this
            && (command == "PlantSeed" || command?.StartsWith(AdjacentPrefix, StringComparison.Ordinal) == true);

        public override bool HandleEvent''')
rep('GroundRefusal(Zone zone, Cell cell, bool adjacent)','GroundRefusal(Zone zone, Cell cell, bool adjacent, Entity planted = null)')
rep('''            if (cell.HasObjectWithPart<CropPart>())
                return ("already_planted", "Something is already growing here.");
            if ((RequireCultivatedSoil || adjacent) && !CultivatedSoilPart.IsCultivated(zone, cell))''','''            foreach (var obj in cell.Objects)
                if (obj != planted && obj.HasPart<CropPart>())
                    return ("already_planted", "Something is already growing here.");
            if ((RequireCultivatedSoil || adjacent) && CultivatedSoilPart.ExactBed(zone, cell) == null)''')
rep('Water covers this spot.', 'This spot is flooded.')
rep('            bool Current()', '''            bool needsBed = requireSoil || adjacent;
            var bed = needsBed ? CultivatedSoilPart.ExactBed(zone, cell) : null;
            bool SiteCurrent(Entity plantedCrop = null) =>
                WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == actorCell
                && actor.GetPart<InventoryPart>() == carrierInv && carrierInv.ParentEntity == actor
                && RequireCultivatedSoil == requireSoil && CropBlueprint == blueprint
                && GroundRefusal(zone, cell, adjacent, plantedCrop).reason == null
                && (!needsBed || (ReferenceEquals(SettlementRuntime.ActiveZone, zone)
                    && bed != null && CultivatedSoilPart.ExactBed(zone, cell) == bed));

            bool Current()''')
rep('''                    || CropBlueprint != blueprint || RequireCultivatedSoil != requireSoil
                    || actor.GetPart<InventoryPart>() != carrierInv || carrierInv.ParentEntity != actor''','''                    || !SiteCurrent()''')
i=s.index('                    || actor.SpatialZone != zone')
j=s.index('\n            }',i)
s=s[:i]+'''                    || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1) return false;
                return true;'''+s[j:]
rep('                ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, "CropPlanted");','''                // Other actions can change the bed before this transaction
                // settles. Ignore only the seedling we placed ourselves.
                transaction.BeforeCommit(() => SiteCurrent(crop) && crop.SpatialZone == zone
                    && zone.GetEntityCell(crop) == cell && cell.Objects.Contains(crop)
                    && crop.GetPart<CropPart>() == planted && planted.ParentEntity == crop);
                ZoneRenderHooks.MarkCellDirty(pos.x, pos.y, "CropPlanted");''')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/FiftyWorldFieldworkTests.cs')
s=p.read_text().replace('[TestCase("flooded", "water")]','[TestCase("flooded", "flooded")] [TestCase("oil", "flooded")]')
rep('                if (why == "flooded") Pool(1, "water", 10, 10);','''                if (why == "flooded" || why == "oil") Pool(1, why == "oil" ? "oil" : "water", 10, 10);''')
p.write_text(s)

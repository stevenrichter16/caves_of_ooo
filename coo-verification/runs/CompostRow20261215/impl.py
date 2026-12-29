from pathlib import Path
import sys
w=Path(sys.argv[1]);test,obj,h,save,pol,art=map(Path,(w/'owned').read_text().splitlines())
def sub(s,a,b):
 assert s.count(a)==1,a
 return s.replace(a,b)
test.write_text(sub(test.read_text(),'Choice(item, Prefix)','Choice(item, "FuelFromPack|")'))
s=obj.read_text()
i=s.index('        {\n          "Name": "Destructible"',s.index('      "Name": "DryBrush",'))
s=s[:i]+'''        {
          "Name": "Harvestable",
          "Params": [
            { "Key": "ActionText", "Value": "gather kindling" },
            { "Key": "YieldBlueprint", "Value": "BrushKindling" },
            { "Key": "YieldMin", "Value": "1" },
            { "Key": "YieldMax", "Value": "1" },
            { "Key": "YieldChance", "Value": "100" }
          ]
        },
'''+s[i:]
i=s.index('    {\n      "Name": "DryKnotflaxChaff"');j=s.index('    {\n      "Name": "KnotflaxSeed"',i)
item=s[i:j].replace('DryKnotflaxChaff','BrushKindling').replace('dry knotflax chaff','brush kindling').replace('A handful of dry husks caught by the winnowing frame. Feed them to the coals of a cooking fire.','Feed one handful to a campfire for 5 fuel. Light the fire separately.')
obj.write_text(s[:j]+item+s[j:])
s=h.read_text()
s=sub(s,'        public override void Initialize()',(w/'brush.snippet').read_text()+'        public override void Initialize()')
s=sub(s,'            if (HasChopDefinition(ParentEntity))','            if (ParentEntity?.BlueprintName == "DryBrush") ParentEntity.IntProperties[BrushSeen] = 1;\n            if (HasChopDefinition(ParentEntity))')
s=sub(s,'            if (context == null || context.Owner != ParentEntity) return null;','''            if (context == null || context.Owner != ParentEntity) return null;
            if (IsBrush) return ReachableBrush(context.Viewer, context.Zone, context.Cell)
                ? BrushBlocker(context.Zone, context.Cell) ?? BrushHint : null;''')
s=sub(s,'                    if (blocker != null) actions?.AddDisabled','''                    if (IsBrush)
                    {
                        var cell = zone?.GetEntityCell(ParentEntity);
                        if (!ReachableBrush(actor, zone, cell)) return true;
                        if (BrushBlocker(zone, cell) is string why)
                            actions?.AddDisabled("Harvest", label, "brush-unavailable", why, 'h', 20);
                        else actions?.AddActionWithHint("Harvest", label, "Harvest", BrushHint, 'h', 20);
                    }
                    else if (blocker != null) actions?.AddDisabled''')
s=sub(s,'            if (TimberBlocker() != null) return "timber-unavailable";','''            if (TimberBlocker() != null) return "timber-unavailable";
            if (IsBrush)
            {
                var patch = zone?.GetEntityCell(ParentEntity);
                if (!ReachableBrush(actor, zone, patch) || BrushBlocker(zone, patch) != null) return "brush-unavailable";
            }''')
s=sub(s,'            var fixedProof = CaptureFixedGathering(actor, zone, sourceCell);','''            bool brush = IsBrush;
            var fixedProof = brush ? CaptureBrush(actor, zone, sourceCell) : CaptureFixedGathering(actor, zone, sourceCell);''')
s=sub(s,'bool exactYield = seasonalYield.HasValue','bool exactYield = brush || seasonalYield.HasValue')
s=sub(s,'var fixedRecipients = fixedStock ?','var fixedRecipients = fixedStock || brush ?')
s=sub(s,'if (removedFromZone && source.SpatialZone == null && source.GetPart<DestructiblePart>()?.Gone != true) zone.AddEntity(source, sourceCell.X, sourceCell.Y);','''if (removedFromZone && source.SpatialZone == null && source.GetPart<DestructiblePart>()?.Gone != true
                    && (!brush || source.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null }))
                    zone.AddEntity(source, sourceCell.X, sourceCell.Y);''')
h.write_text(s)
s=save.read_text();a='            HarvestablePart.RestoreChopSalvage(entity, reader.Factory);';save.write_text(sub(s,a,a+'\n            HarvestablePart.RestoreBrushGathering(entity, reader.Factory);'))
s=pol.read_text().replace('ValidChaff(', 'ValidDryFuel(')
s=sub(s,'if (name == SeedFramePart.Chaff && (!ValidDryFuel', 'bool dryFuel = name is SeedFramePart.Chaff or HarvestablePart.Kindling;\n            if (dryFuel && (!ValidDryFuel')
s=sub(s,'name != SeedFramePart.Chaff && (requireCreationSafe','!dryFuel && (requireCreationSafe')
pol.write_text(s)
s=art.read_text();s=sub(s,'|| owner.BlueprintName == "Saltbriar";','''|| owner.BlueprintName == "Saltbriar"
                || owner.BlueprintName == "DryBrush" && Owned<HarvestablePart>(owner) is
                    { Harvested: false, YieldBlueprint: "BrushKindling", YieldMin: 1, YieldMax: 1, YieldChance: 100 };''')
art.write_text(s)

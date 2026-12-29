from pathlib import Path
import json
p=Path('Assets/Resources/Content/Blueprints/Objects.json')
s=p.read_text()
old=json.loads(s)
names={'BerryBush':'bush','Beehive':'hive','Saltbriar':'briar','GroveRedGrowth':'growth','MendleafPlant':'plant','MushroomRing':'ring','FrostLichenPatch':'patch','StoneburrPatch':'patch','CinderholdFireMossPatch':'patch'}
for name,noun in names.items():
 i=s.index('      "Name": "'+name+'"');end=s.index('\n    }',i)
 tag='{ "Key": "VisibleForage", "Value": "'+noun+'" }'
 a=s[i:end]
 if '"Tags":' not in a:a+=',\n      "Tags": [ '+tag+' ]'
 else:
  j=a.rindex('}')+1
  a=a[:j]+',\n        '+tag+'\n      ]'
 s=s[:i]+a+s[end:]
for b in old['Objects']:
 if b['Name'] in names:b.setdefault('Tags',[]).append(dict(Key='VisibleForage',Value=names[b['Name']]))
assert old==json.loads(s)
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Items/HarvestablePart.cs')
s=p.read_text().replace('string hint = RemainsHint(context.Viewer, context.Zone, context.Cell);','''string hint = RemainsHint(context.Viewer, context.Zone, context.Cell)
                ?? ForageHint(context.Viewer, context.Zone, context.Cell);''')
i=s.index('        // Read the terms saved on these remains.')
s=s[:i]+'''        // Public harvest information comes from the authored source, including
        // for old saves. A changed or hidden product is never a discovery hint.
        private string ForageHint(Entity viewer, Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            if (string.IsNullOrEmpty(owner?.BlueprintName) || viewer == null || viewer.SpatialZone != zone
                || GetType() != typeof(HarvestablePart) || Harvested || RetainsFixedSource || NeedsHatchet
                || owner.HasTag("Creature") || owner.HasTag("Corpse") || owner.HasTag("MineralVein")
                || owner.HasPart<ContainerPart>() || owner.GetPart<HarvestablePart>() != this
                || Factory?.Blueprints.TryGetValue(owner.BlueprintName, out var source) != true
                || !source.Tags.TryGetValue("VisibleForage", out var noun) || string.IsNullOrWhiteSpace(noun)
                || !source.Parts.TryGetValue("Harvestable", out var fields)
                || !fields.TryGetValue(nameof(YieldBlueprint), out var product) || product != YieldBlueprint
                || product == CoinBlueprint || YieldMin < 1 || YieldMax < YieldMin || YieldMax > MaximumYieldCount
                || YieldChance is < 0 or > 100 || owner.Parts.Count(p => p is HarvestablePart) != 1
                || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || !CanCreateYield(Factory, product)) return null;

            string name = Factory.GetBlueprintDisplayName(product);
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (YieldChance == 0) return $"You get nothing. Harvesting removes the {noun}.";
            string amount = YieldMin == YieldMax ? YieldMin.ToString() : $"{YieldMin}–{YieldMax}";
            return YieldChance == 100
                ? $"{name} ×{amount}. Harvesting removes the {noun}."
                : $"{YieldChance}% chance of {name} ×{amount}. Harvesting removes the {noun} either way.";
        }

'''+s[i:]
needle='                    else actions?.AddAction("Harvest", label, "Harvest", \'h\', 20);'
assert s.count(needle)==1
s=s.replace(needle,'''                    else if (actions != null && ForageHint(actor, zone, zone?.GetEntityCell(ParentEntity)) is string forage)
                        actions.AddActionWithHint("Harvest", label, "Harvest", forage, 'h', 20);
'''+needle)
p.write_text(s)

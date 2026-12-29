from pathlib import Path
import sys
o,p,h,t,u=map(Path,Path(sys.argv[1]).read_text().splitlines())
s=o.read_text()
a=s.index('        {\n          "Name": "Harvestable"',s.index('"Name": "FallenBeam"'))
b=s.index('        {\n          "Name": "Examinable"',a)
assert '"Name": "Harvestable"' in s[a:b] and s[a:b].count('"Name"')==1
i=s.index('        {\n          "Name": "Examinable"',s.index('"Name": "OverturnedCart"'))
o.write_text(s[:i]+s[a:b].replace('cut up beam for timber (2)','dismantle for timber (2)')+s[i:])
s=h.read_text()
s=s.replace('        internal (string Glyph, string Color) Appearance(Zone zone)\n            => Current(zone) && !Cut && Unburned() ?', '''        internal bool HasLooseStrap(Zone zone) => Current(zone) && !Cut && Unburned();

        internal (string Glyph, string Color) Appearance(Zone zone)
            => HasLooseStrap(zone) ?''').replace('if (!Current(zone) || Cut || !Unburned() || !RouteWorkMenu.ActorReady','if (!HasLooseStrap(zone) || !RouteWorkMenu.ActorReady')
h.write_text(s)
s=p.read_text()
a=s.index('        private static bool HasChopDefinition')
b=s.index('            && !owner.HasTag("Creature")',a)
s=s[:a]+'''        private static bool IsLooseTimber(Entity owner) => owner?.BlueprintName is "FallenBeam" or "OverturnedCart";
        private static bool HasChopDefinition(Entity owner) => IsLooseTimber(owner)
            || owner?.BlueprintName is "Tree" or "DeadTree" or "HollowLog";
        internal string TimberWarning
        {
            get
            {
                if (ParentEntity?.BlueprintName == "FallenBeam")
                    return "Cutting uses up the whole beam. Haul it to keep it intact.";
                if (ParentEntity?.BlueprintName == "OverturnedCart")
                    return ParentEntity.GetPart<CartHarnessPart>()?.HasLooseStrap(ParentEntity.SpatialZone) == true
                        ? "Dismantling uses up the whole cart. Cut off the leather strap first to keep it."
                        : "Dismantling uses up the whole cart.";
                return ParentEntity?.HasPart<ContainerPart>() == true ? TimberSpillWarning : null;
            }
        }

        // Only the loose roof beam and wreck are stock. Working posts, freight,
        // storage and installations keep their own uses. Check temporary claims at use.
        private static bool LooseTimberShape(Entity owner) => owner?.BlueprintName switch
        {
            "FallenBeam" => owner.GetPart<HandlingPart>() is { Carryable: false, Throwable: false, BulkClass: "Massive" } handling
                && handling.ParentEntity == owner && owner.Parts.Count(p => p is HandlingPart) == 1,
            "OverturnedCart" => !owner.HasPart<HandlingPart>()
                && owner.GetPart<MaterialPart>() is { MaterialID: "Wood" } wood && wood.ParentEntity == owner
                && owner.Parts.Count(p => p is MaterialPart) == 1
                && owner.GetPart<DestructiblePart>() is { Gone: false, HP: > 0, Indestructible: false } wreck
                && wreck.ParentEntity == owner && owner.Parts.Count(p => p is DestructiblePart) == 1,
            _ => false
        };

        private static bool LooseTimberSource(Entity owner) => LooseTimberShape(owner)
            && owner.GetPart<PhysicsPart>() is { Solid: true, Takeable: false, InInventory: null, Equipped: null } body
            && body.ParentEntity == owner && owner.Parts.Count(p => p is PhysicsPart) == 1
'''+s[b:]
s=s.replace('ReachableBeam','ReachableTimber').replace('owner.BlueprintName == "FallenBeam" ? !LooseBeam(owner)', 'IsLooseTimber(owner) ? !LooseTimberSource(owner)').replace('owner.BlueprintName == "FallenBeam" && (count','IsLooseTimber(owner) && (count')
a=s.index('            if (IsBeam)',s.index('private string TimberBlocker()'))
b=s.index('            if (!NeedsHatchet)',a)
s=s[:a]+'''            if (IsLooseTimber(ParentEntity))
            {
                var source = ParentEntity;
                string noun = source.BlueprintName == "FallenBeam" ? "beam" : "cart";
                if (!LooseTimberSource(source) || !NeedsHatchet || YieldMin != 2 || YieldMax != 2 || YieldChance != 100
                    || GetType() != typeof(HarvestablePart) || source.GetPart<HarvestablePart>() != this
                    || source.Parts.Count(p => p is HarvestablePart) != 1)
                    return $"This {noun} cannot be cut up.";
                if (LocalPorterReservationPart.Blocks(source)) return $"This {noun} is reserved for a delivery.";
                if (SecondExplorationActions.Special(source)) return $"This {noun} is set aside and cannot be cut up.";
                if (source.HasPart<DraggedPart>() || source.HasPart<DragPart>()) return $"Let go of the {noun} before cutting it.";
                if (source.HasPart<SledLoadPart>()) return $"Recover the cargo sled before cutting the {noun}.";
            }
'''+s[b:]
s=s.replace('IsBeam','IsLooseTimber(ParentEntity)').replace(' + BeamWarning;', ' + TimberWarning;')
a=s.index('private Func<bool> CaptureLooseSource');b=s.index('public override void Initialize()',a)
s=s[:a]+s[a:b].replace('beam','looseTimber').replace('var id = source.ID;', 'var id = source.ID;\n            var kind = source.BlueprintName;').replace('source.ID == id && source.SpatialZone', 'source.ID == id && source.BlueprintName == kind && source.SpatialZone')+s[b:]
a=s.index('            bool beam = IsLooseTimber')
s=s[:a]+s[a:].replace('beam','looseTimber')
p.write_text(s)

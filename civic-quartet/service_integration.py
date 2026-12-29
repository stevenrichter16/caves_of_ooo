from pathlib import Path
p=Path('/Users/steven/caves-of-ooo/Assets/Scripts/Gameplay/World/Generation/Builders/VillagePopulationBuilder.cs');s=p.read_text()
s=s.replace('        public int Priority => 4000;',r'''        /// <summary>Optional semantic service position on this freshly generated
        /// graph. Invalid/foreign/occupied cells fall back to ordinary placement.
        /// Positions are claimed before decor and other residents are rolled.</summary>
        public Func<Zone,string,Cell> PreferredServiceCell { get; set; }
        private readonly Dictionary<string,Cell> preferredServices=new Dictionary<string,Cell>();
        private static readonly string[] ServiceRoles={"Merchant","Quartermaster","Scribe","Innkeeper","Elder","Tinker","Warden","WellKeeper","Farmer"};
        public int Priority => 4000;''')
s=s.replace('            if (openCells.Count == 0) return true;','            if (openCells.Count == 0) return true;\n            PrepareServiceCells(zone,openCells);',1)
s=s.replace('                if (!cell.IsPassable() || (RespectInteriorReservations && zone.GenReservedCells.Contains((x,y)))) return;', '                if (!cell.IsPassable() || (RespectInteriorReservations && zone.GenReservedCells.Contains((x,y))) || IsPreferredServiceCell(cell)) return;')
needle='            // Try interior first\n'
assert needle in s
s=s.replace(needle,r'''            if(preferredServices.TryGetValue(blueprint,out var preferred))
            {
                preferredServices.Remove(blueprint);
                if(ValidServiceCell(zone,preferred))
                {
                    var placed=TryCreateEntity(factory,blueprint);
                    if(placed!=null&&zone.AddEntity(placed,preferred.X,preferred.Y))
                    {
                        interiorCells.Remove((preferred.X,preferred.Y));openCells.Remove((preferred.X,preferred.Y));WireNPC(placed,settlementId);
                        CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServicePlaced",payload:new{zoneId=zone.ZoneID,blueprint,x=preferred.X,y=preferred.Y});return placed;
                    }
                }
                CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServiceRejected",payload:new{zoneId=zone.ZoneID,blueprint,reason="changed-or-invalid-service-owner"});
            }
            // Try interior first
''')
needle='        /// <summary>\n        /// Apply faction and settlement wiring'
assert needle in s
s=s.replace(needle,r'''        private void PrepareServiceCells(Zone zone,List<(int x,int y)> openCells)
        {
            preferredServices.Clear();if(PreferredServiceCell==null)return;
            foreach(string role in ServiceRoles)
            {
                var cell=PreferredServiceCell(zone,role);if(cell==null)continue;
                if(!ValidServiceCell(zone,cell)||IsPreferredServiceCell(cell))
                {CavesOfOoo.Diagnostics.Diag.Record("worldgen","VillageServiceRejected",payload:new{zoneId=zone.ZoneID,blueprint=role,reason="invalid-preferred-cell"});continue;}
                preferredServices.Add(role,cell);openCells.Remove((cell.X,cell.Y));
            }
        }
        private bool IsPreferredServiceCell(Cell cell)
        {foreach(var claimed in preferredServices.Values)if(ReferenceEquals(claimed,cell))return true;return false;}
        private static bool ValidServiceCell(Zone zone,Cell cell)
        {
            if(zone==null||cell==null||!ReferenceEquals(zone.GetCell(cell.X,cell.Y),cell)||!cell.IsInterior||!cell.IsPassable()||zone.GenReservedCells.Contains((cell.X,cell.Y)))return false;
            bool floor=false;
            foreach(var owner in cell.Objects)
            {
                if(owner.BlueprintName=="StoneFloor")floor=true;
                if(owner.HasTag("Furniture")||owner.HasTag("Creature")||owner.HasPart<BrainPart>()||owner.HasPart<LiquidPoolPart>()||owner.HasPart<StairsUpPart>()||owner.HasPart<StairsDownPart>())return false;
            }
            return floor;
        }

''' + needle)
p.write_text(s)
# Surgical append only new blueprint objects; preserve existing bytes exactly.
import json
p=Path('/Users/steven/caves-of-ooo/Assets/Resources/Content/Blueprints/Objects.json');s=p.read_text();existing={b['Name'] for b in json.loads(s)['Objects']};new=[]
for name in ['Gantry','Quillhold']:
 fragment=json.loads(Path('/Users/steven/.cache/caves-of-ooo-validation/civic-quartet/blueprints/'+name+'.json').read_text());bs=fragment.get('Objects',fragment) if isinstance(fragment,dict) else fragment
 for b in bs:assert b['Name'] not in existing;existing.add(b['Name']);new.append(b)
i=s.rfind('\n  ]');assert i>0
s=s[:i]+',\n'+',\n'.join('    '+json.dumps(b,indent=2).replace('\n','\n    ') for b in new)+s[i:]
json.loads(s);p.write_text(s)
print('Surgically appended',len(new),'new definitions.')

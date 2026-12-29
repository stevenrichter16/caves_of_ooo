from pathlib import Path
import sys
r=Path(sys.argv[1]); a=Path('Assets/Scripts/Gameplay');p=a/'Farming/CropWateringService.cs'
s=p.read_text().replace('using System;', 'using System;\nusing System.Linq;\nusing CavesOfOoo.Concerns;')
i=s.index('        /// <summary>Recognizes');s=s[:i]+(r/'pack-fragment').read_text()+s[i:]
s=s[:s.index('            long added = Math.Min')]+'''            string benefit = Benefit(remaining, UsefulRounds(remaining, moisture));
'''+s[s.index('            foreach (var vessel in actor'):]
s=s.replace('if (rows == null || zone?.GetEntityCell(actor)', 'if (rows == null || actor == null || zone?.GetEntityCell(actor)')
s=s.replace('            string invalid = CropInvalid', '''            return Water(actor, owner, zone, vessel, transaction, null);
        }

        static bool Water(Entity actor, Entity owner, Zone zone, Entity vessel, InventoryTransaction transaction, string packChoice)
        {
            string id = vessel.ID;
            string invalid = CropInvalid''',1)
s=s[:s.index('                int waterBefore =')]+(r/'settle-fragment').read_text()+s[s.index('                transaction.AfterCommit(() => Diag.Record'):]
s=s.replace(' water remain)', ' water left)').replace('Action afterMoistureUndo = null)','Action afterMoistureUndo = null, bool atCommit = false)')
s=s.replace('            transaction.Do(() =>\n            {\n                crop.MoistureTicks', '            void Apply()\n            {\n                crop.MoistureTicks').replace('            }, () =>\n            {\n                var current = owner.GetPart<CropPart>();','            }\n            void Undo()\n            {\n                var current = owner.GetPart<CropPart>();')
s=s.replace('            });\n            transaction.AfterCommit(() =>\n', '            }\n            if (atCommit) transaction.ApplyAtCommit(Apply, Undo);\n            else transaction.Do(Apply, Undo);\n            transaction.AfterCommit(() =>\n')
i=s.index('            var physics = vessel?.');j=s.index('            if (skin != null)',i)
s=s[:i]+'''            if (!WorldResourceActions.Carried(actor, vessel) || !vessel.GetPart<PhysicsPart>().Takeable
                || LocalPorterReservationPart.Blocks(vessel) || ConcernItems.IsConsignment(vessel)
                || MaterialProcessService.IsProtected(vessel) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(vessel))
                return "vessel-unavailable";
            if ((skin == null) == (liquid == null)
                || vessel.Parts.Count(part => part is WaterskinPart || part is LiquidVesselPart) != 1) return "invalid-vessel";
'''+s[j:]
s=s.replace('                "in-progress" =>','                "stale-choice" => "The bed or water supply changed. Choose a crop again.",\n                "in-progress" =>')
s=s.replace(' != null || FindVessel(actor, vessel.ID) != vessel) continue;', ' != null) continue;')
p.write_text(s)
for k in ('Waterskin','LiquidVessel'):
 p=a/('Items/'+k+'Part.cs')
 s=p.read_text().replace(' || HearthDousing.IsCommand(command)', ' || HearthDousing.IsCommand(command)\n                || CropWateringService.IsPackCommand(command)')
 if k=='Waterskin':
  s=s.replace('            string drink =','            CropWateringService.AddPackActions(actor, ParentEntity, zone, rows);\n            string drink =')
 else:
  s=s.replace('                WaterVesselService.AddFlaskDrink', '''                CropWateringService.AddPackActions(actor, ParentEntity, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                WaterVesselService.AddFlaskDrink''')
 s=s.replace('            string command = e.GetStringParameter("Command");','''            string command = e.GetStringParameter("Command");
            if (CropWateringService.IsPackCommand(command))
            {
                if (!CropWateringService.TryFromPack(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }''')
 p.write_text(s)

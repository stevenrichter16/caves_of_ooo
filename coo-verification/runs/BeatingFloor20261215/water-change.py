from pathlib import Path
base=Path('Assets/Scripts/Gameplay/Items')
tool=base/'FieldWorkToolPart.cs'; s=tool.read_text()
a=s.index('            var candidates =',s.index('> WaterReceivers('));b=s.index('        static bool CanReceiveWater',a)
names=s[s.index('            // The world menu collapses',a):b]
s=s[:a]+'''            var candidates = new List<(Entity Vessel, int Initial, int Capacity)>();
            foreach (var vessel in pack.Objects)
                if (CanReceiveWater(actor, vessel, out int initial, out int capacity) && initial < capacity)
                    candidates.Add((vessel, initial, capacity));
            return WaterTransferActions.NameVessels(candidates);
        }

'''+s[b:]
tool.write_text(s)
p=base/'WaterTransferActions.cs';s=p.read_text().replace('using System;','using System;\nusing System.Collections.Generic;\nusing System.Linq;')
a=s.index('        internal static void AddActions');b=s.index('        internal static bool TryAct',a)
s=s[:a]+'''        // Name only the vessels in the choice. Keep labels, and number otherwise identical receivers.
        internal static IEnumerable<(Entity Vessel, int Initial, int Capacity, string Name, int Number)> NameVessels(
            IEnumerable<(Entity Vessel, int Initial, int Capacity)> vessels)
        {
            var candidates = vessels.Select(v => (v.Vessel, v.Initial, v.Capacity,
                Name: StorageLabels.WithMark(v.Vessel, InventoryPart.GetUnitDisplayName(v.Vessel))));
'''+names+'''        internal static void AddActions(Entity actor, Entity source, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !WorldResourceActions.ActorCurrent(actor, zone) || !Vessel(actor, source, out int amount, out _) || amount == 0) return;
            var receivers = new List<(Entity, int, int)>();
            foreach (var other in actor.GetPart<InventoryPart>().Objects)
                if (other != source && Vessel(actor, other, out int filled, out int capacity) && filled < capacity)
                    receivers.Add((other, filled, capacity));

            foreach (var receiver in NameVessels(receivers))
            {
                int before = receiver.Initial, cap = receiver.Capacity;
                int move = Math.Min(amount, cap - before);
                actions.AddActionWithHint("TransferWater", $"transfer water to {receiver.Name} ({before}/{cap} to {before + move}/{cap})",
                    Prefix + Uri.EscapeDataString(receiver.Vessel.ID),
                    $"Move {move} water. This vessel will have {amount - move} left.", priority: before > 0 ? 18 : 17);
            }
        }
'''+s[b:]
p.write_text(s)
for name,key in [('WaterskinPart','Charges'),('LiquidVesselPart','Volume')]:
 p=base/(name+'.cs');s=p.read_text().replace(key+' >= AcidRinseActions.WaterCost',key+' > 0');p.write_text(s)

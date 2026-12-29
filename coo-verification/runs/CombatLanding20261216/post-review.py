from pathlib import Path
import sys
pc,pui,inv=map(Path,sys.argv[1:])
def replace(p,old,new):
 s=p.read_text()
 assert s.count(old)==1,old
 p.write_text(s.replace(old,new))
replace(pc,'        private readonly bool _selfRecovery;', '''        private readonly bool _selfRecovery;
        private readonly Cell _offeredPileCell;

        // Menu pickups belong to one disclosed pile, even across world callbacks.
        // Programmatic transfers and retrieval have their own source rules.
        internal PickupCommand(Entity item, Cell offeredPileCell) : this(item)
        {
            _offeredPileCell = offeredPileCell;
        }''')
replace(pc,'''            var physics = _item.GetPart<PhysicsPart>();
            return context.Zone.GetEntityCell(_item) != null && physics != null''','''            var physics = _item.GetPart<PhysicsPart>();
            if (_offeredPileCell != null && (physics?.Takeable != true
                || context.Zone.GetEntityCell(_item) != _offeredPileCell
                || !WorldResourceActions.DisclosedGroundOccupant(_item, context.Zone, _offeredPileCell)
                || !WorldResourceActions.Nearby(context.Actor, _item, context.Zone))) return false;
            return context.Zone.GetEntityCell(_item) != null && physics != null''')
replace(pui,'                    new PickupCommand(item),','                    new PickupCommand(item, _openedPileCell),')
replace(inv,'            if (obj == null || obj == excludeActor) continue;\n                var physics = obj.GetPart<PhysicsPart>();','            if (obj == null || obj == excludeActor || obj.GetPart<RenderPart>()?.Visible == false) continue;\n                var physics = obj.GetPart<PhysicsPart>();')

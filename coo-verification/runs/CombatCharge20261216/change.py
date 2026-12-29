from pathlib import Path
import sys
em,inv,utility,layout,world,d=map(Path,sys.argv[1:])
def edit(p,old,new):
 s=p.read_text();assert s.count(old)==1,(p,old)
 p.write_text(s.replace(old,new))
edit(inv,'CombatUtilityActions.AddActions(actor, item, actor?.SpatialZone, actionList);','CombatUtilityActions.AddActions(actor, item, actor?.SpatialZone, actionList, worldToolCell);')
for p in [utility,em]:
 edit(p,'void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions)','void AddActions(Entity actor, Entity item, Zone zone, InventoryActionList actions, Cell worldToolCell = null)')
edit(utility,'EmergencyDousingActions.AddActions(actor, item, zone, actions);','EmergencyDousingActions.AddActions(actor, item, zone, actions, worldToolCell);')
edit(em,'''                if (ValidateTarget(actor, target, zone, clay, true) != null
                    || !TryContact(actor, target, zone, out var contact)) continue;''','''                bool creature = target.HasTag("Creature");
                bool rescue = creature && worldToolCell != null;
                // The pack still allows deliberate soaking. On a creature's own
                // menu only offer a rescue, bound to the face the player chose.
                if (rescue && (target == actor || !actor.HasTag("Player") || ActiveBurn(target) == null)) continue;
                if (ValidateTarget(actor, target, zone, clay, true) != null
                    || !TryContact(actor, target, zone, out var contact, worldToolCell)) continue;''')
edit(em,'''                // A burning thing that is not a creature (a fire, a barrel) is the environment, offered on its own menu; a creature, yourself included, stays in the pack.
                if (!target.HasTag("Creature"))''','''                if (rescue)
                {
                    row.Display = "put out fire on " + target.GetDisplayName() + (clay ? " (1 clay)" : " (1 water)");
                    row.Hint = clay ? "Spend one fire clay and one action to put out the flames without adding water."
                        : "Spend one water and one action to put out the flames. Wetness conducts electricity.";
                    row.WorldMenuItemAside = clay ? "1 clay · no water" : "1 water · leaves wet";
                    row.VisibleWorldTarget = target;
                    row.AtCell(contact.X, contact.Y).InGroup(ToolGroups.Extinguish);
                }
                else if (!creature)''')
edit(em,'static bool TryContact(Entity actor, Entity target, Zone zone, out Cell contact)','static bool TryContact(Entity actor, Entity target, Zone zone, out Cell contact, Cell requested = null)')
edit(em,'if (cell == null || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1','if (cell == null || (requested != null && requested != cell)\n                    || SpatialQuery.DistanceToCell(zone, actor, cell.X, cell.Y) > 1')
edit(em,'''            // A rescue must not become an unannounced provocation if the fire goes out.''','''            // If the flames go out, even a friendly drench needs a fresh decision.''')
edit(em,'+ (!clay && Provokes(actor, target) ? "|provoke" : "|safe");','+ (ActiveBurn(target) != null ? "|rescue" : !clay && Provokes(actor, target) ? "|provoke" : "|safe");')
edit(em,'''            if (targetCell == null || !TryContact(actor, target, zone, out var contact)''','''            Cell selected = null;
            if (fields.Length == 11 && (!int.TryParse(fields[8], out int x) || !int.TryParse(fields[9], out int y)
                || (selected = zone.GetCell(x, y)) == null)) return Reject(actor, item, "malformed-selection");
            if (targetCell == null || !TryContact(actor, target, zone, out var contact, selected)''')
edit(em,'TryContact(actor, target, zone, out var currentContact) && currentContact == contact','TryContact(actor, target, zone, out var currentContact, contact) && currentContact == contact')
edit(world,'if (row.Group == ToolGroups.Fill)\n                    row.Display = StorageLabels.WithMark(item, row.Display);','if (row.Group is ToolGroups.Fill or ToolGroups.Extinguish)\n                    row.Display = StorageLabels.WithMark(item, row.Display);')
edit(world,'// fills collapse, even when both vessels hold the same amount.','// supplies collapse, even when both vessels hold the same amount.')
edit(layout,'if (heading == ToolGroups.Cook)\n                    DescribeCookingChoices(cell, choices);','''if (heading == ToolGroups.Cook)
                    DescribeCookingChoices(cell, choices);
                if (heading == ToolGroups.Extinguish)
                    DescribeFireChoices(choices);''')
edit(layout,'        private static void NameItemChoices(List<InventoryAction> rows)','''        // A creature and a burning object can occupy the same square. The
        // compact supply list must still tell the player who receives the dose.
        private static void DescribeFireChoices(List<InventoryAction> rows)
        {
            var choices = rows.Where(row => row.Via != null).ToList();
            bool several = choices.Select(row => row.VisibleWorldTarget).Distinct().Skip(1).Any();
            foreach (var group in choices.GroupBy(row => InventoryPart.GetUnitDisplayName(row.Via)))
            {
                bool compare = group.Select(row => row.Via).Distinct().Skip(1).Any();
                foreach (var row in group)
                {
                    if (compare && row.WorldMenuItemAside != null)
                    {
                        string state = row.Via.Parts.OfType<IToolMenuState>().FirstOrDefault()?.ToolMenuState();
                        if (!string.IsNullOrEmpty(state)) row.WorldMenuItemAside += " · " + state;
                    }
                    if (several && row.VisibleWorldTarget != null)
                        row.WorldMenuItemAside = row.VisibleWorldTarget.GetDisplayName()
                            + (row.WorldMenuItemAside == null ? "" : " · " + row.WorldMenuItemAside);
                }
            }
        }

        private static void NameItemChoices(List<InventoryAction> rows)''')
edit(layout,'row.Group is ToolGroups.Condense or ToolGroups.Cook or ToolGroups.Fill ?','row.Group is ToolGroups.Condense or ToolGroups.Cook or ToolGroups.Fill or ToolGroups.Extinguish ?')
edit(d/'PlayHarnessKeyDriver.cs','p[0]=="aid-click" ? "treat with healing tonic" : "Take one ["','p[0]=="aid-click" ? "put out fire on Kesset" : "Take one ["')

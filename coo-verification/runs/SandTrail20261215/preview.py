from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Items/RouteWorkTools.cs')
s=p.read_text()
i=s.index('        IEnumerable<RouteWorkMenu.Entry> Choices',s.index('public sealed class TrailMarkingPart'))
j=s.index('    public sealed class TrailMarkPart',i)
a=s[i:j]
a=a.replace('Choices(Entity actor,Zone zone)','Choices(Entity actor, Zone zone, InventoryActionList rows)').replace('var origin=zone.GetEntityCell(actor);if(!Floor(zone,origin,actor))yield break;','''var origin = zone.GetEntityCell(actor);
            if (!RouteWorkMenu.Visible(origin)) yield break;''')
pos=a.index('            var pack=actor.GetPart')
a=a[:pos]+'''            // One shared remedy replaces all seven choices on blocked ground.
            // Rows clears any earlier executable quotes before enumerating this.
            if (!Floor(zone, origin, actor))
            {
                string reason = "Move to clear, dry ground to leave a trail note.";
                foreach (var item in origin.Objects)
                {
                    if (!WorldResourceActions.DisclosedGroundOccupant(item, zone, origin)) continue;
                    if (item.HasPart<TrailMarkPart>())
                    {
                        reason = "Brush away the old sand mark first or move to clear, dry ground.";
                        break;
                    }
                    if (item.HasTag("Item") && item.GetPart<PhysicsPart>()?.Takeable == true)
                        reason = "Pick up loose items here or move to clear, dry ground.";
                }
                var blocked = rows.AddDisabled("RouteWork", "mark a trail note here", "trail_ground", reason, '\\0', 19);
                blocked.AtCell(origin.X, origin.Y);
                blocked.Hint = reason;
                yield break;
            }
'''+a[pos:]
i2=a.index('        public override bool HandleEvent')
j2=a.index('        public void DescribeUse',i2)
a=a[:i2]+'''        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                var rows = e.GetParameter<InventoryActionList>("Actions");
                RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, Choices(actor, zone, rows), true);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e))
            {
                e.Handled = true;
                return false;
            }
            return true;
        }
        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
            => RouteWorkMenu.Rows(ParentEntity, actor, zone, rows, Choices(actor, zone, rows), false);
'''+a[j2:]
p.write_text(s[:i]+a+s[j:])

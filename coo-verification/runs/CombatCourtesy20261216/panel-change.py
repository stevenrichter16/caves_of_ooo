from pathlib import Path
import sys
d=Path(sys.argv[1])
ic,ih,cm,ph,sb,zr,lt,cq,tp,hr=map(Path,(d/'owned').read_text().splitlines())
def original(f):
 return (d/'before'/f).read_text()
def change(f,old,new):
 s=original(f);assert s.count(old)==1, f
 f.write_text(s.replace(old,new))
change(cm,'        PlaceTarget\n','''        PlaceTarget,
        /// <summary>Direction prompt owned by another action. It keeps its own preview.</summary>
        DirectionOnly
''')
s=original(ih)
a=s.index('        private bool IsVisibleMeleeContact(')
b=s.index('        private bool TryBumpAttack(',a)
valid=s[a:b].replace('private bool IsVisibleMeleeContact(Entity other, Cell cell)','internal bool IsVisibleMeleeContact(Entity other, Zone zone, Cell cell)').replace('PlayerEntity','ParentEntity').replace('CurrentZone','zone')
ih.write_text((s[:a]+s[b:]).replace('!authored && IsVisibleMeleeContact(other, cell)','!authored && physics.IsVisibleMeleeContact(other, CurrentZone, cell)'))
s=original(ic)
a=s.index('        private Entity PointedEnemyContact(')
b=s.index('        private void ControllerForceAttack',a)
s=s[:a]+s[b:]
s=s.replace('if (!TryBumpAttack(PointedEnemyContact(dx, dy)))','''var at = CurrentZone.GetEntityCell(PlayerEntity);
                var cell = at == null ? null : CurrentZone.GetCell(at.X + dx, at.Y + dy);
                if (!TryBumpAttack(PlayerEntity.GetPart<PhysicsPart>()?.VisibleMeleeContact(CurrentZone, cell)))''')
s=s.replace('_controllerDirectionCue.Activate(WorldCursorMode.InspectTarget, CurrentZone,','''var mode = _inputState == InputState.Normal ? WorldCursorMode.InspectTarget : WorldCursorMode.DirectionOnly;
                    _controllerDirectionCue.Activate(mode, CurrentZone,''')
ic.write_text(s)
idx='        // Same physical contact for walking and a stationary response.'
change(ph,idx,'''        // Pointing and attacking must agree on the body in reach. Choosing a
        // visible contact never decides whether the player may attack it.
        internal Entity VisibleMeleeContact(Zone zone, Cell cell)
        {
            if (zone == null || cell?.IsVisible != true || !cell.Explored || cell.ParentZone != zone
                || ParentEntity == null || ParentEntity.SpatialZone != zone) return null;
            var blocker = FirstBlocker(cell, out bool authored);
            if (blocker != null)
                return !authored && IsVisibleMeleeContact(blocker, zone, cell) ? blocker : null;

            // A creature can be in reach even if it doesn't block movement.
            foreach (var other in cell.Occupants)
                if (IsVisibleMeleeContact(other, zone, cell)) return other;
            return null;
        }

'''+valid+idx)
s=original(tp)
a=s.index('        private static string CreatureCondition(')
b=s.index('        // The first contact',a)
condition=s[a:b].replace('private static string CreatureCondition','public static string CreatureCondition').replace('HealthReadout.Describe(target)','Describe(target)')
tp.write_text((s[:a]+s[b:]).replace('p.Condition = CreatureCondition(', 'p.Condition = HealthReadout.CreatureCondition('))
idx='        /// <summary>True when'
change(hr,idx,'''        /// <summary>Compact HP and current conditions for an already disclosed target.</summary>
'''+condition+idx)
idx='        /// <summary>Read the current sight line'
change(sb,idx,'''        // Resolve from the live board. A held stick is a direction, never a
        // persistent reference to whoever occupied the cell on a prior frame.
        public static LookSnapshot BuildAdjacentFocus(Entity player, Zone zone, WorldCursorState cursor)
        {
            if (cursor?.Active != true || cursor.Mode != WorldCursorMode.InspectTarget
                || zone == null || cursor.Zone != zone || player == null) return null;
            var origin = zone.GetEntityCell(player);
            if (origin == null || origin.X != cursor.AnchorX || origin.Y != cursor.AnchorY) return null;
            int dx = cursor.X - origin.X, dy = cursor.Y - origin.Y;
            foreach (var direction in Compass)
            {
                if (direction.X != dx || direction.Y != dy) continue;
                var cell = zone.GetCell(cursor.X, cursor.Y);
                var contact = player.GetPart<PhysicsPart>()?.VisibleMeleeContact(zone, cell);
                if (contact == null) return null;
                return new LookSnapshot(cell.X, cell.Y, direction.Name + "  " + contact.GetDisplayName(),
                    HealthReadout.CreatureCondition(contact), Array.Empty<string>(), contact, cell);
            }
            return null;
        }

'''+idx)
change(zr,'''                        SidebarStateBuilder.BuildSpellFocus(PlayerEntity, CurrentZone, _pendingHotbarAbility),''','''                        (_pendingHotbarAbility != null
                            ? SidebarStateBuilder.BuildSpellFocus(PlayerEntity, CurrentZone, _pendingHotbarAbility)
                            : ReferenceEquals(_cursorPlayer, PlayerEntity)
                                ? SidebarStateBuilder.BuildAdjacentFocus(PlayerEntity, CurrentZone, _worldCursorState)
                                : null),''')
change(cq,'''            Assert.AreSame(big, probe.First);''','''            Assert.AreSame(big, probe.First);''')
s=original(cq)
idx='            PressAttack(1,0);\n            Assert.AreSame(big, probe.First);'
assert idx in s
s=s.replace(idx,'''            var cue = new WorldCursorState();
            cue.Activate(WorldCursorMode.InspectTarget, zone, 11, 10, 10, 10);
            var focus = SidebarStateBuilder.BuildAdjacentFocus(player, zone, cue);
            Assert.AreSame(big, focus.PrimaryEntity);
            Assert.AreSame(zone.GetCell(11,10), focus.Cell);
            Assert.False(focus.Header.Contains("12,10"));
'''+idx)
idx='            PressAttack(dx, dy);\n            Assert.AreSame(chosen, probe.First);'
assert idx in s
s=s.replace(idx,'''            State(new GamepadState { leftStick = new Vector2(dx, -dy).normalized });
            var cue = (WorldCursorState)typeof(InputHandler).GetField("_controllerDirectionCue",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(input);
            Assert.AreSame(chosen, SidebarStateBuilder.BuildAdjacentFocus(player, zone, cue).PrimaryEntity);
'''+idx)
cq.write_text(s)

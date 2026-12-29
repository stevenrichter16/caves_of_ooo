from pathlib import Path
import sys
p,u=map(Path,sys.argv[1:])
s=p.read_text().replace('if (PackableFixturePart.IsStructure(e) && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell))','''if (PackableFixturePart.IsStructure(e) && e.GetPart<InstallablePart>()?.State == InstallablePart.Installed
                            && WorldResourceActions.DisclosedGroundOccupant(e, zone, cell))''')
s=s.replace('''                    || door.GetPart<DoorPart>()?.IsClosed != true || ObstructedDoor(door, zone, zone.GetEntityCell(door))) return null;
                var at = zone.GetEntityCell(door);''','''                    || door.GetPart<DoorPart>() is not { IsClosed: true } hinge || !hinge.CanOperate(actor, zone)) return null;
                var at = zone.GetEntityCell(door);
                // A visible obstruction is a poor suggestion. Hidden cargo must not change a preview.
                if (at.Occupants.Any(e => e != door && !DoorPart.IsBareGround(e)
                    && WorldResourceActions.DisclosedGroundOccupant(e, zone, at))) return null;''')
assert s.count('hinge.CanOperate(')==1
p.write_text(s)
s=u.read_text().replace('''                NativeGamepadInput.IsConnected ? "A to place | B to finish" : "Enter to place | Esc to finish"''','''                NativeGamepadInput.IsConnected
                    ? (command == null ? "B to finish" : "A to place | B to finish")
                    : (command == null ? "Esc to finish" : "Enter to place | Esc to finish")''')
assert 'command == null ? "B to finish"' in s
u.write_text(s)

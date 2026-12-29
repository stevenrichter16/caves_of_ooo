from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text().replace('if (!CanContinue(back, them) || !MovementSystem.ForceMoveTo(target, zone, me.X, me.Y)) return true;', '''// A landing reaction may have filled the vacated cell.
                    if (!CanContinue(back, them) || me.BlocksMovement() || Occupied(me)
                        || !MovementSystem.ForceMoveTo(target, zone, me.X, me.Y)) return true;''')
s=s.replace('if (SpatialQuery.Distance(zone, self, target) > 1) MovementSystem.TryMoveTo(self, zone, them.X, them.Y);','''if (SpatialQuery.Distance(zone, self, target) > 1 && !them.BlocksMovement() && !Occupied(them))
                        MovementSystem.TryMoveTo(self, zone, them.X, them.Y);''')
s=s.replace('foreach (var o in cell.Objects) if (o.HasTag("Creature")) return true;', 'foreach (var o in cell.Occupants) if (o.HasTag("Creature")) return true;')
p.write_text(s)

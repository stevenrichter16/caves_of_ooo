from pathlib import Path
import sys
a=Path(sys.argv[1]);s=a.read_text()
i=s.index('            if (HasDoorVisit && CellStatusReadout.IsDisclosedCell')
end=s.index('            if (Payout == Price)',i)
a.write_text(s[:i]+'''            if (HasDoorVisit && Entrance(zone) is { } visit
                && WorldResourceActions.DisclosedGroundOccupant(visit.Door.ParentEntity, zone, visit.Sill))
            {
                var brace = DoorBraceActions.InstalledBrace(visit.Door.ParentEntity, zone);
                if (brace != null && WorldResourceActions.DisclosedGroundOccupant(brace, zone, visit.Sill))
                    lines.Add("Remove the brace so Ressa can use the door.");
                else if (LocalPorterPart.ObserveApproachStep(zone, visit.Outside, Buyer) == false)
                    lines.Add("Clear the step outside the door for Ressa.");
            }
'''+s[end:])

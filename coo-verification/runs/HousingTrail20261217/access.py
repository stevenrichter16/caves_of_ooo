from pathlib import Path
import sys
p=Path(sys.argv[1]);s=p.read_text()
a=s.index('        static bool NeighboursOpen(')
s=s[:a]+'''        // A walkable fitting may share an edge with usable storage. Do not make
        // the box itself passable to movement, door checks or detour searches.
        static bool BesideStorage(Zone zone, Cell neighbor, Entity work)
        {
            if (work?.GetPart<PackableFixturePart>() is not { } kit
                || kit.Kind is not (CampKinds.Awning or CampKinds.Bench)
                || PackableFixtureRegistry.Get(kit.Kind)?.Blueprint != work.BlueprintName
                || !RouteWorkMenu.Visible(neighbor)) return false;
            foreach (var e in neighbor.Occupants)
            {
                if (e == work || e?.GetPart<PackableFixturePart>() is not { } part
                    || part.Kind is not (CampKinds.Box or CampKinds.Chest)
                    || PackableFixtureRegistry.Get(part.Kind)?.Blueprint != e.BlueprintName) continue;
                return HeldFixtureActions.IsPlayerHeld(e)
                    && WorldResourceActions.DisclosedGroundOccupant(e, zone, neighbor)
                    && e.GetPart<ContainerPart>() is { IsLocked: false }
                    && !LocalPorterReservationPart.Blocks(e)
                    && !BlocksWithoutCreatures(neighbor, e);
            }
            return false;
        }

'''+s[a:]
s=s.replace('''            bool byPanel = false;
            byStone = false;''','''            bool byPanel = false, byStorage = false;
            byStone = false;''')
s=s.replace('''                        if (!compact || !AlongStoneFace(zone, x, y, dx, dy)) return false;
                        byStone = true;''','''                        if (!solid && BesideStorage(zone, n, self)) byStorage = true;
                        else if (compact && AlongStoneFace(zone, x, y, dx, dy)) byStone = true;
                        else return false;''')
s=s.replace('            if (byStone)\n','            if (byStone || byStorage)\n')
assert s.count('byStorage')==3
p.write_text(s)

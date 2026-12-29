from pathlib import Path
import sys
pl,fx,pk=map(Path,sys.argv[1:])
def patch(p,a,b):
 s=p.read_text()
 assert s.count(a)==1,a
 p.write_text(s.replace(a,b))
patch(pl,'''        static bool Compact(Entity item) => item?.GetPart<PackableFixturePart>()?.Kind
            is CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning;''','''        internal static bool CompactKind(string kind) => kind is CampKinds.Box or CampKinds.Chest or CampKinds.Bench or CampKinds.Awning;
        static bool Compact(Entity item) => CompactKind(item?.GetPart<PackableFixturePart>()?.Kind);

        // A wall is useful as backing only when the builder can see the
        // whole face. A crate or a single boulder does not qualify.
        static bool StoneBacking(Zone zone, Cell cell)
        {
            if (!RouteWorkMenu.Visible(cell) || cell.IsInterior || Hazard(zone, cell)
                || MorrowfastSceneRuntime.BlockingOwner(cell) != null) return false;
            bool found = false;
            foreach (var owner in cell.Occupants)
            {
                if (LocalPorterReservationPart.Blocks(owner) || owner.HasTag("Owned") || owner.HasTag("Quest")
                    || owner.Properties.ContainsKey("Owner") || owner.Properties.ContainsKey("OwnerID")
                    || owner.HasPart<InstallationMarkerPart>() || owner.HasPart<SpatialFootprintPart>()
                    || owner.HasPart<LockPart>() || owner.HasPart<DoorPart>() || owner.HasPart<SealedLibraryBarrierPart>()
                    || owner.HasPart<ContainerPart>() || ReservesGround(owner) || owner.HasPart<CropPart>()
                    || Array.IndexOf(RouteGround, owner.BlueprintName) >= 0) return false;
                if (DoorPart.IsBareGround(owner)) continue;
                if (found || !owner.HasTag("Wall") || !owner.HasTag("Solid") || owner.HasTag("Creature")
                    || owner.GetPart<MaterialPart>()?.MaterialID != "Stone" || owner.GetPart<DestructiblePart>()?.Gone == true
                    || owner.GetPart<PhysicsPart>() is not { Solid: true, Takeable: false }
                    || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)) return false;
                found = true;
            }
            return found;
        }

        static bool AlongStoneFace(Zone zone, int x, int y, int dx, int dy)
        {
            // A solid chest checks all eight neighbours. A diagonal is
            // covered only by a run across one of its two adjoining sides.
            bool Run(int a, int b) => StoneBacking(zone, zone.GetCell(x + a, y + b))
                && StoneBacking(zone, zone.GetCell(x + a - b, y + b + a))
                && StoneBacking(zone, zone.GetCell(x + a + b, y + b - a));
            return dx != 0 && Run(dx, 0) || dy != 0 && Run(0, dy);
        }''')
patch(pl,'            bool byPanel = false;','            bool byPanel = false, byStone = false;')
patch(pl,'''                    if (BlocksWithoutCreatures(n, self, compact) || Hazard(zone, n, self)) return false;''','''                    if (Hazard(zone, n, self)) return false;
                    if (BlocksWithoutCreatures(n, self, compact))
                    {
                        if (!compact || !AlongStoneFace(zone, x, y, dx, dy)) return false;
                        byStone = true;
                    }''')
patch(pl,'''            return !byPanel || KeepsAccess(zone, zone.GetCell(x, y), self);''','''            var target = zone.GetCell(x, y);
            if (byStone)
            {
                if (target.IsInterior || !RouteWorkMenu.Visible(target) || !Cardinal.Any(d =>
                    Approach(zone, x + d.dx, y + d.dy, self, target))) return false;
                foreach (var d in Cardinal)
                    if (zone.GetCell(x + d.dx, y + d.dy).Occupants.Any(o => UsesLanding(o, d.dx, d.dy))) return false;
            }
            return !solid || !(byPanel || byStone) || KeepsAccess(zone, target, self);''')
patch(fx,'''            if (code == PlacementCheck.ClassSpecific && kit?.GroundClass == PlacementCheck.ShoreGround)''','''            if (code == PlacementCheck.OpenNeighbours && PlacementCheck.CompactKind(kit?.Kind))
                return "Leave a clear working side. A timber panel or three visible stone walls in a row can form the back.";
            if (code == PlacementCheck.ClassSpecific && kit?.GroundClass == PlacementCheck.ShoreGround)''')
patch(pk,'''            string sides = def.Solid ? "all eight surrounding cells" : "the four cells beside it";''','''            if (PlacementCheck.CompactKind(def.Kind))
                return "clear, safe ground with space to work. It can stand against your panels or a straight run of at least three visible stone walls. "
                    + location.Replace("from doors,", "from other people's doors,");
            string sides = def.Solid ? "all eight surrounding cells" : "the four cells beside it";''')

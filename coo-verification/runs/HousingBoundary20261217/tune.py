from pathlib import Path
import sys
r,t=map(Path,sys.argv[1:])
s=r.read_text().replace('                        if (!door.IsClosed) { result = Edge.OpenDoor; continue; }','''                        // DoorPart controls passage independently of PhysicsPart.Solid.
                        if (door.IsClosed) return edges[cell] = Edge.Wall;
                        result = Edge.OpenDoor;
                        continue;''')
i=s.index('            foreach (var gap in openings)')
j=s.index('        /// <summary>One cluster',i)
s=s[:i]+'''            bool OutsideVisible(Cell gap)
            {
                for (int x = gap.X - 1; x <= gap.X + 1; ++x)
                for (int y = gap.Y - 1; y <= gap.Y + 1; ++y)
                {
                    var beyond = zone.GetCell(x, y);
                    if (beyond != null && beyond != gap && !path.ContainsKey(beyond) && Read(beyond) == Edge.Floor)
                        return true;
                }
                return false;
            }

            string Direction(Cell cell) => SoundingRodPart.Bearing(cell.X - here.X, cell.Y - here.Y);
            // In a long passage many squares might divide the floor. Prefer
            // the actual door closest to the viewer over a guessed opening.
            for (int i = openings.Count - 1; i >= 0; --i)
            {
                var at = openings[i];
                if (Read(at) == Edge.OpenDoor && Leak(at) == null && OutsideVisible(at))
                    return "Open doorway to the " + Direction(at) + ".";
            }
            Cell gap = null;
            foreach (var at in openings)
            {
                if (Read(at) != Edge.Floor || Leak(at) != null || !OutsideVisible(at)) continue;
                // At a missing corner the same two walls flank the inside
                // square. The real corner has the viewer on the inner diagonal.
                int dx = (Read(zone.GetCell(at.X + 1, at.Y)) == Edge.Wall ? 1 : 0)
                    - (Read(zone.GetCell(at.X - 1, at.Y)) == Edge.Wall ? 1 : 0);
                int dy = (Read(zone.GetCell(at.X, at.Y + 1)) == Edge.Wall ? 1 : 0)
                    - (Read(zone.GetCell(at.X, at.Y - 1)) == Edge.Wall ? 1 : 0);
                if (dx != 0 && dy != 0 && !path.ContainsKey(zone.GetCell(at.X + dx, at.Y + dy))) continue;
                if (gap != null) return null;
                gap = at;
            }
            return gap == null ? null : "Gap in the wall to the " + Direction(gap) + ".";
        }

'''+s[j:]
r.write_text(s)
s=t.read_text()
i=s.index('        [TestCase(false)] [TestCase(true)]\n        public void HousingRoomBuilding')
s=s[:i]+'''        [TestCase(false)] [TestCase(true)]
        public void HousingBoundaryAvoidsInventingAGapInAPassage(bool withDoor)
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "south");
            if (withDoor) Standing("HingedTimberDoor", "north");
            for (int y = -4; y <= 2; ++y)
            {
                Place("StoneWall", AX - 1, AY + y);
                Place("StoneWall", AX + 1, AY + y);
            }
            Place("StoneWall", AX, AY + 2);
            FieldOfView.Compute(Zone, AX, AY, 8);
            if (withDoor) StringAssert.Contains(NorthOpen, HousingLine(bench, true));
            else NoRoomClaim(HousingLine(bench));
        }

'''+s[i:]
s=s.replace('            var bench = Fit("CampBench", 0, 0, "south");\n            Go(0, -1);','''            var bench = Fit("CampBench", 0, 0, "south");
            StringAssert.Contains(NorthOpen, HousingLine(bench));
            Go(0, -1);''').replace('            Assert.False(MovementSystem.TryMove(Actor, Zone, 0, -1));\n            Assert.True(Act(door, DoorPart.OpenCommand));','''            Assert.False(MovementSystem.TryMove(Actor, Zone, 0, -1));
            Go(0, 0);
            StringAssert.Contains(EnclosedRoom, HousingLine(bench, true));
            Go(0, -1);
            Assert.True(Act(door, DoorPart.OpenCommand));''',1)
t.write_text(s)

from pathlib import Path
p=Path('Assets/Scripts/Gameplay/World/ZoneTransitionSystem.cs')
s=p.read_text()
def replace(a,b):
 global s
 assert s.count(a)==1,a
 s=s.replace(a,b)
vertical=s.index('        public static ZoneTransitionResult TransitionPlayerVertical(')
i=s.index('            Zone newZone = zoneManager.GetZone(targetZoneID);',vertical)
j=s.index('            // W6.7:',i)
k=s.index('            // A cave climb-out',j)
setup=s[j:k].replace('            bool physicalStair', '            RopeShortcutPart rope = null;\n            bool physicalStair')
setup=setup.replace('                    if (goingDown ? e.HasPart<StairsDownPart>() : e.HasPart<StairsUpPart>()) physicalStair = true;', '''                    if (goingDown ? e.HasPart<StairsDownPart>() : e.HasPart<StairsUpPart>()) physicalStair = true;
                    if (e.GetPart<RopeShortcutPart>() is { Installed: true } end && end.Down == goingDown)
                    {
                        if (rope != null || end.ParentEntity != e || end.OtherZoneID != targetZoneID
                            || WorldLocationContext.For(currentZone) != zoneManager || !end.Connected(currentZone))
                            return new ZoneTransitionResult { Success = false, ErrorReason = "The rope no longer joins both landings." };
                        rope = end;
                    }''')
s=s[:i]+setup+'\n'+s[i:j]+s[k:]
replace('''            if (physicalStair)
            {
                foreach (var e in newZone.GetAllEntities())
                    if (goingDown ? e.HasPart<StairsUpPart>() : e.HasPart<StairsDownPart>()) { returnStair = true; break; }''','''            if (rope != null)
            {
                // A paid line has one destination. A blocked end must never divert
                // the traveler to an unrelated stair or a nearby open square.
                if (!rope.Connected(currentZone) || !CanArrive(newZone, player, rope.OtherX, rope.OtherY))
                {
                    RecordFootprintArrival(player, currentZone, newZone, rope.OtherX, rope.OtherY, false, "rope-landing-unavailable");
                    return new ZoneTransitionResult { Success = false, ErrorReason = "The other rope landing is blocked." };
                }
            }
            else if (physicalStair)
            {
                foreach (var e in newZone.GetAllEntities())
                    if (!e.HasPart<RopeShortcutPart>() && (goingDown ? e.HasPart<StairsUpPart>() : e.HasPart<StairsDownPart>()))
                    { returnStair = true; break; }''')
replace('''            var (arriveX, arriveY) = openReturn ? (-1, -1) : FindStairsInZone(newZone, player, searchTag, currentX, currentY);''','''            var (arriveX, arriveY) = rope != null ? (rope.OtherX, rope.OtherY)
                : openReturn ? (-1, -1) : FindStairsInZone(newZone, player, searchTag, currentX, currentY, physicalStair);''')
replace('''FindStairsInZone(Zone zone, Entity actor, string stairsTag, int nearX, int nearY)''','''FindStairsInZone(Zone zone, Entity actor, string stairsTag, int nearX, int nearY, bool ordinaryStair)''')
replace('''                        if (cell.Objects[i].HasTag(stairsTag))''','''                        if (cell.Objects[i].HasTag(stairsTag) && (!ordinaryStair || !cell.Objects[i].HasPart<RopeShortcutPart>()))''')
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Exploration/SecondExplorationRoutes.cs')
s=p.read_text().replace('You need two knotflax cord. ', 'You need two lengths of knotflax cord. ').replace('Rigging needs two knotflax cord.', 'Rigging takes two lengths of knotflax cord.').replace('Rig the rope here with two knotflax cord.', 'Use two lengths of knotflax cord here.')
p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/World/SecondExplorationRopeTravelTests.cs')
s=p.read_text()
i=s.index('        private sealed class InterruptRig')
s=s[:i]+'''        [Test]
        public void MarkerFreeVerticalTravelKeepsItsNormalSearch()
        {
            var (lower, top, _, manager) = MakeLandings();
            Carry(Cord).GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(top, RigCommand));
            Assert.True(lower.AddEntity(Factory.CreateEntity("StairsUp"), 40, 10));
            var down = ZoneTransitionSystem.TransitionPlayerVertical(Actor, Zone, true, LandingX - 1, LandingY, manager);
            Assert.True(down.Success);
            Assert.That((down.NewPlayerX, down.NewPlayerY), Is.EqualTo((LandingX, LandingY)));
        }

'''+s[i:]
p.write_text(s)

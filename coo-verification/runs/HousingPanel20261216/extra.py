import sys,pathlib
h=pathlib.Path(__file__).parent
test,pl,fx,pk,pp,obj,data,reader,effects,grey,art=[pathlib.Path(f) for f in (h/'owned').read_text().splitlines()]
s=test.read_text().replace('            var spec = PackableFixtureRegistry.Get(CampKinds.Wall).Spec;', '            Assert.True(Zone.MoveEntity(Actor, AX - 1, AY));\n            var spec = PackableFixtureRegistry.Get(CampKinds.Wall).Spec;')
i=s.index('        void RevealPanelSite()')
s=s[:i]+'''        [Test] public void HousingPanelAllowanceDoesNotSpendOrRaiseTheCampLimit()
        {
            RevealPanelSite();
            for (int i = 0; i < PlacementCheck.ZoneCap; i++)
            {
                var ordinary = Place("CampBox", 1 + i, 3);
                ordinary.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + ordinary.ID });
            }
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
            var wall = Standing("TimberWallPanel", "north");
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
            Assert.IsEmpty(SetDownRows(Carry("CampBench")));
            for (int i = 1; i < PlacementCheck.PanelZoneCap; i++)
            {
                var other = Place("TimberWallPanel", i, 5);
                other.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + other.ID });
            }
            Assert.IsEmpty(SetDownRows(Carry("TimberWallPanel")));
            Assert.True(Act(wall, HeldFixtureActions.MoveCommand(Zone, wall, AX + 1, AY)));
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
        }

        [Test] public void HousingPanelDoesNotJoinAutomaticCampSetup()
        {
            RevealPanelSite();
            var panel = Carry("TimberWallPanel");
            var box = Carry("CampBox");
            Assert.False(Actions(box).Any(a => a.Name == "MakeCamp"));
            Carry("CampBench");
            Assert.False(Actions(panel).Any(a => a.Name == "MakeCamp"));
            Assert.True(Act(box, Actions(box).Single(a => a.Name == "MakeCamp").Command));
            Assert.True(Pack.Contains(panel));
            Assert.False(panel.HasTag("Wall"));
        }

'''+s[i:]
test.write_text(s)
s=pl.read_text().replace('            int? localPanels, totalPanels;', '            int? localPanels, totalPanels;\n            int panelZones;').replace('                totalPanels ??= world?.CachedZones.Values.Sum(CountPanels) ?? 0;', '''                if (!totalPanels.HasValue)
                {
                    totalPanels = 0;
                    if (world != null)
                        foreach (var other in world.CachedZones.Values)
                        {
                            int count = CountPanels(other);
                            totalPanels += count;
                            if (count > 0) panelZones++;
                        }
                }''').replace('return localPanels.Value - occupied >= PanelZoneCap || totalPanels.Value - occupied >= PanelWorldCap;', '''return localPanels.Value - occupied >= PanelZoneCap || totalPanels.Value - occupied >= PanelWorldCap
                    || localPanels.Value == 0 && panelZones >= WorldCap;''')
pl.write_text(s)
# Controlled setup only in an isolated test-build driver. Observe live facts after ordinary input.
p=h/'PlayHarnessKeyDriver.cs'
s=p.read_text()
i=s.index('                else if(p[0]=="timber"')
s=s[:i]+'''                else if(p[0]=="quietwork") {
                    var z = _input.CurrentZone;
                    if (_input.TurnManager.TickCount != 4300 || z.GetEntityCell(_input.PlayerEntity)!=z.GetCell(40,12))
                        throw new Exception("only for the paired Sill fixture");
                    foreach (var id in new[]{"urqu:-1:s0","urqu:-1:s1"}) {
                        var snake = z.GetAllEntities().Single(o=>o.ID==id && o.BlueprintName=="SariSnake");
                        var remote = z.Cells.First(c=>c.X>68 && c.Y>2 && !c.BlocksMovement() && c.Occupants.All(e=>e.BlueprintName=="Grass"));
                        if(!z.MoveEntity(snake,remote.X,remote.Y))throw new Exception("unusable test clearing");
                        File.AppendAllText(Path.Combine(_dir,"controls.txt"),$"{id} relocated to {remote.X},{remote.Y} for construction check\\n");
                    }
                }
'''+s[i:]
i=s.index('                    File.AppendAllText(Path.Combine(_dir,"pantry.txt"),line+')
s=s[:i]+'''                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="TimberWallPanel")){
                        var c=z.GetEntityCell(e);
                        line+=$" panel={e.ID}@{c.X},{c.Y} standing={e.HasTag("Wall")} solid={c.IsSolid()} movement={c.BlocksMovement()} state={e.GetPart<InstallablePart>()?.State} serial={e.GetPart<PackableFixturePart>()?.PlacementSerial}";
                    }
                    if(z.GetEntityCell(h)==z.GetCell(40,12)){
                        var shot=LineTargeting.TraceFirstImpact(z,h,40,12,0,-1,3);
                        line+=$" sightNorth={AIHelpers.HasLineOfSight(z,40,12,40,10)} shotBlocked={shot.BlockedBySolid} impact={shot.ImpactCell?.X},{shot.ImpactCell?.Y} visibleBeyond={z.GetCell(40,10).IsVisible}";
                    }
'''+s[i:]
p.write_text(s)

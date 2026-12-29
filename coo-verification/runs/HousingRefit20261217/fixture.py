from pathlib import Path
p=Path(__file__).parent/'PlayHarnessKeyDriver.cs'
s=p.read_text()
k='                else if(p[0]=="cord") {'
assert s.count(k)==1
s=s.replace(k,'''                else if(p[0]=="house") {
                    var h=_input.PlayerEntity;var z=_input.CurrentZone;var inv=h.GetPart<InventoryPart>();
                    if(_input.TurnManager.TickCount!=4320 || z.GetEntityCell(h)!=z.GetCell(40,12) || inv.Objects.Any(o=>o.BlueprintName=="HingedTimberDoor")
                        || inv.Objects.Count(o=>o.BlueprintName=="TimberWallPanel")!=1 || !(p[1]=="rock"||p[1]=="wood"))throw new Exception("Only the matched Sill clearing.");
                    for(int x=43;x<=47;x++)for(int y=10;y<=15;y++){
                        var cell=z.GetCell(x,y);
                        if(cell.Occupants.Any(e=>e.BlueprintName!="Grass"))throw new Exception("Site not clear at "+x+","+y);
                    }
                    if(p[1]=="rock")
                        for(int x=43;x<=47;x++)
                            if(!z.AddEntity(_input.EntityFactory.CreateEntity("StoneWall"),x,15))throw new Exception("wall");
                    for(int j=0;j<14;j++)if(!inv.AddObject(_input.EntityFactory.CreateEntity("TimberWallPanel")))throw new Exception("panel");
                    if(!inv.AddObject(_input.EntityFactory.CreateEntity("HingedTimberDoor")))throw new Exception("door");
                    z.MarkDoorOcclusionChanged();ZoneRenderHooks.MarkFullDirty("HouseFixture");
                    File.AppendAllText(Path.Combine(_dir,"controls.txt"),"Matched Sill workshop. Supplied 14 more panels and one door to the existing pack. Back row: "+p[1]+"\\n");
                }
'''+k)
k='                    if(z.GetEntityCell(h)==z.GetCell(40,12)){'
assert s.count(k)==1
s=s.replace(k,'''                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="CampBench")){
                        var c=z.GetEntityCell(e);line+=$" bench={e.ID}@{c.X},{c.Y}";
                    }
                    line+=" rock="+Enumerable.Range(43,5).Count(x=>z.GetCell(x,15).Occupants.Any(e=>e.BlueprintName=="StoneWall"));
                    line+=" outside="+z.GetCell(45,10).IsVisible+" covered="+z.GetCell(45,13).IsInterior;
'''+k)
p.write_text(s)

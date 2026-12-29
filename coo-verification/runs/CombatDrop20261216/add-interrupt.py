from pathlib import Path
d=Path(__file__).parent
p=d/'PlayHarnessKeyDriver.cs'
s=(d.parent/'CombatDisarm20261216'/p.name).read_text()
s=s.replace("    private string _dir;",'''    private sealed class DropProbe : Part
    {
        public override string Name => "DropProbe";
        public string Mode, Folder;
        public override bool HandleEvent(GameEvent ev)
        {
            if (ev.ID == "WeaponDisarmed") File.AppendAllText(Path.Combine(Folder,"hook.txt"),"announced\\n");
            if (ev.ID != "AfterUnequip" || Mode == null) return true;
            var target=ParentEntity;var zone=target.SpatialZone;var item=ev.GetParameter<Entity>("Item");
            string which=Mode;Mode=null;
            bool ok=which=="shift"?zone.MoveEntity(target,64,16):
                    which=="handoff"?(target.GetPart<InventoryPart>().RemoveObject(item)&&zone.AddEntity(item,62,16)):true;
            File.AppendAllText(Path.Combine(Folder,"hook.txt"),$"{which} {ok} {item.ID}\\n");
            return true;
        }
    }
    private string _dir;''')
s=s.replace('                else if(p[0]=="points"', '''                else if(p[0]=="drop-probe"||p[0]=="drop-stop"){
                    var z=_input.CurrentZone;var e=z.GetReadOnlyEntities().Single(x=>x.ID=="5070");
                    if(p[0]=="drop-probe") {
                        if(_input.TurnManager.TickCount!=497||z.GetEntityCell(e)!=z.GetCell(63,16))throw new Exception("wrong checkpoint");
                        e.AddPart(new DropProbe { Mode=p[1],Folder=_dir });
                    }else e.RemovePart(e.GetPart<DropProbe>());
                }
                else if(p[0]=="points"''')
s=s.replace('new []{h,z.GetCell(63,16).Objects.FirstOrDefault(x=>x.HasPart<BrainPart>())}', 'new []{h,z.GetReadOnlyEntities().FirstOrDefault(x=>x.ID=="5070")}')
s=s.replace('sb.Append($" actor={u.ID}', 'sb.Append($" at={z.GetEntityCell(u).X},{z.GetEntityCell(u).Y} actor={u.ID}')
s=s.replace('z.GetCell(63,16).Objects.Where(i=>i.HasPart<MeleeWeaponPart>()).Select(i=>i.ID+"/"+i.BlueprintName)', 'z.GetReadOnlyEntities().Where(i=>i.ID=="5071").Select(i=>i.ID+"/"+i.BlueprintName+"@"+z.GetEntityCell(i).X+","+z.GetEntityCell(i).Y)')
p.write_text(s)

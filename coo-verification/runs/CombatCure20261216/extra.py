from pathlib import Path
d=Path(__file__).parent;p=d/'PlayHarnessKeyDriver.cs';s=p.read_text()
k='                else if (p[0]=="cure-case") {'
assert s.count(k)==1
s=s.replace(k,'''                else if (p[0]=="remedy-case") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820)throw new Exception("Wrong field");
                    var mode=p[1];
                    var a=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    var b=z.GetCell(42,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    if(!z.MoveEntity(a,48,13)||!z.MoveEntity(b,49,12))throw new Exception("No room");
                    if(mode=="water"){
                        if(!h.ApplyEffect(new ParchedEffect{Stacks=2},null,z))throw new Exception("Missing parch");
                        z.TileState.WriteCoating(39,12,"water",6);
                    } else if(mode!="away"){
                        var medic=_input.EntityFactory.CreateEntity("MarlbackPatchbearer");
                        if(!z.AddEntity(medic,43,12))throw new Exception("No room for patchbearer");
                        var brain=medic.GetPart<BrainPart>();brain.CurrentZone=z;
                        brain.SetPersonallyHostile(h);brain.Target=h;brain.PushGoal(new KillGoal(h));
                        if(mode.StartsWith("venom")){
                            if(!medic.ApplyEffect(new PoisonedEffect(8,"1d1"),null,z))throw new Exception("No poison");
                        } else medic.GetStat("Hitpoints").BaseValue=4;
                        _input.TurnManager.AddEntity(medic);
                        if(mode.EndsWith("cover") && !z.AddEntity(_input.EntityFactory.CreateEntity("SandstoneWall"),42,12))throw new Exception("Missing pillar");
                    }
                    File.WriteAllText(Path.Combine(_dir,"control.txt"),"Controlled copy. "+mode);
                    _input.ZoneRenderer.MarkDirty();
                }
'''+k)
s=s.replace('x==h||x.ID=="urqu:-1:s1"','x==h||x.BlueprintName=="MarlbackPatchbearer"||x.ID=="urqu:-1:s1"')
k='                       if(cf!=null)sb.Append($"[{EffectDescriber.Describe(cf)}] ");'
s=s.replace(k,k+'''
                       if(e.BlueprintName=="MarlbackPatchbearer"||e==h){
                          sb.Append($"[{e.BlueprintName} {e.GetEffect<ParchedEffect>()?.Stacks} " +string.Join(",",e.GetPart<InventoryPart>().Objects.Select(i=>i.BlueprintName))+" "+string.Join(",",e.GetPart<StatusEffectsPart>().GetAllEffects().Select(t=>t.ClassName))+"] ");
                       }''')
p.write_text(s)

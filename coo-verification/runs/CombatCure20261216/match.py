from pathlib import Path
d=Path(__file__).parent
p=d/'PlayHarnessKeyDriver.cs'
s=(d/'driver-proof.cs').read_text()
a='brain.SetPersonallyHostile(h);brain.Target=h;brain.PushGoal(new KillGoal(h));'
assert s.count(a)==1
s=s.replace(a, '''brain.SetPersonallyHostile(h);brain.Target=h;
                        if(mode.StartsWith("venom")) {
                            if(!AIHelpers.TryGetVisibleTargetCell(medic,h,z,brain.SightRadius,out var remembered))throw new Exception("No prior threat in sight");
                            brain.PushGoal(new KillGoal(h){HasLastSeen=true,LastSeenX=remembered.X,LastSeenY=remembered.Y,SearchRemaining=KillGoal.MaximumSearchActions});
                        } else brain.PushGoal(new KillGoal(h));''')
a='''if(mode.StartsWith("venom")){
                            if(!medic.ApplyEffect(new PoisonedEffect(8,"1d1"),null,z))throw new Exception("No poison");
                        } else medic.GetStat("Hitpoints").BaseValue=4;'''
assert a in s
s=s.replace(a,'''if(!mode.StartsWith("venom")) medic.GetStat("Hitpoints").BaseValue=4;''')
a='                else if (p[0]=="cure-case") {'
assert a in s
s=s.replace(a,'''                else if (p[0]=="medic-dose") {
                    var z=_input.CurrentZone;
                    var medic=z.GetCell(43,12).Objects.Single(e=>e.BlueprintName=="MarlbackPatchbearer");
                    if (z.GetCell(43,12).IsVisible!=(p[1]=="venom"))throw new Exception("Invalid sight comparison");
                    if(!medic.ApplyEffect(new PoisonedEffect(8,"1d1"),null,z))throw new Exception("No poison");
                }
'''+a)
p.write_text(s)
s=(d/'other.py').read_text()
assert "if m=='water':" in s
(d/'medic.py').write_text(s.replace("if m=='water':","if m.startswith('venom'):s,o=step(w,'medic-dose '+m,'exposure',True)\n   if m=='water':"))

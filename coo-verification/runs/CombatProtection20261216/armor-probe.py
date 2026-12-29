from pathlib import Path
p=Path(__file__).parent/'PlayHarnessKeyDriver.cs'
s=p.read_text().replace('using System.Text;', 'using System.Text;\nusing CavesOfOoo.Diagnostics;')
hook='''                else if(p[0]=="aim-roll"){
                    var hero=_input.PlayerEntity;
                    var other=_input.CurrentZone.GetCell(63,16).Objects.Single(t=>t.ID=="5070");
                    var body=hero.GetPart<Body>();
                    string location=p[1].Replace('_',' ');
                    int selected=-1;
                    for(int seed=1;seed<10000;seed++){
                        var probe=new System.Random(seed);
                        int roll=probe.Next(1,21);
                        if(roll<14 || roll>=20)continue;
                        var hit=CombatSystem.SelectHitLocation(body,probe);
                        if(hit.GetDisplayName()!=location && hit.Type!=location)continue;
                        selected=seed;break;
                    }
                    if(selected<0)throw new Exception("no such hit location "+location);
                    if(p.Length>2)selected=int.Parse(p[2]);
                    Diag.SetChannel("damage",true);
                    other.GetPart<BrainPart>().Rng=new System.Random(selected);
                    File.AppendAllText(Path.Combine(_dir,"seed.txt"),location+" "+selected+"\\n");
                }
                else if(p[0]=="read-hits"){
                    var report=new StringBuilder();
                    foreach(var key in new[]{"HitRoll","Penetration"}){
                      var rows=DiagQuery.Apply(new DiagQuery.Filter{Actor="5070",Target=_input.PlayerEntity.ID,Kind=key}).Records;
                      foreach(var row in rows)report.AppendLine(key+" "+row.PayloadJson);
                    }
                    File.WriteAllText(Path.Combine(_dir,"hits.txt"),report.ToString());
                }
'''
s=s.replace('                else if(p[0]=="supply-hand"){',hook+'                else if(p[0]=="supply-hand"){')
pos=s.index('                    File.AppendAllText(Path.Combine(_dir,"order.txt")')
s=s[:pos]+'''                    sb.Append($" av={CombatSystem.GetAV(h)} dv={CombatSystem.GetDV(h)}");
                    foreach(var part in h.GetPart<Body>().GetParts()){
                      var live=!part.Abstract && part.TargetWeight>0;
                      sb.Append($" [{part.Type}|{part.GetDisplayName()}|w{part.TargetWeight}|{part.Equipped?.ID}|{(live?CombatSystem.GetPartAV(h,part):-1)}]");
                    }
'''+s[pos:]
p.write_text(s)

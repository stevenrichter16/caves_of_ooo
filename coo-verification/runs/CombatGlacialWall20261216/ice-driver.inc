                else if (p[0]=="wall-case") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    if(z.ZoneID!="Overworld.12.9.0" || z.GetEntityCell(h)!=z.GetCell(40,12) || _input.TurnManager.TickCount!=3820)throw new Exception("Wrong field");
                    var mode=p[1];var a=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    var b=z.GetCell(42,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                    void Shift(Entity e,int x,int y) {
                       if(!z.CanPlaceFootprint(e,x,y)||!z.MoveEntity(e,x,y))throw new Exception("No room at "+x+","+y);
                    }
                    if(mode!="field") {
                      Shift(a,48,13);
                      if(mode=="center")Shift(b,42,12);
                      else if(mode=="next")Shift(b,41,13);
                      else if(mode=="diag")Shift(b,43,15);
                      else if(mode!="flank")Shift(b,mode=="thaw"?49:43,12);
                      if(mode=="gate" || mode=="pillar" || mode=="corner"){
                         int x=mode=="corner"?41:42,y=mode=="gate"?12:mode=="corner"?13:11;
                         if(!z.AddEntity(_input.EntityFactory.CreateEntity("SandstoneWall"),x,y))throw new Exception("No pillar");
                      }
                    }
                    var skill=new CavesOfOoo.Skills.Cryomancy_GlacialWall();
                    if(!h.GetPart<CavesOfOoo.Skills.SkillsPart>().AddSkill(skill,source:"test"))throw new Exception("no skill");
                    h.GetPart<ActivatedAbilitiesPart>().AssignAbilityToSlot(skill.ActivatedAbilityID,2);
                    File.WriteAllText(Path.Combine(_dir,"control.txt"),"Controlled copy. Added Glacial Wall to key 3. "+mode);
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="read-wall") {
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    string pos(Entity e){var cell=z.GetEntityCell(e);return $"{cell.X},{cell.Y}/{e.GetStatValue("Hitpoints")}";}
                    var ab=h.GetPart<ActivatedAbilitiesPart>().AbilityByGuid.Values.FirstOrDefault(t=>t.Command=="CommandGlacialWall");
                    var sb=new StringBuilder($"{_input.TurnManager.TickCount} player={pos(h)} cooldown={ab?.CooldownRemaining}");
                    foreach(var e in z.GetAllEntities().Where(x=>x.BlueprintName=="SariSnake" && (x.ID=="urqu:-1:s0"||x.ID=="urqu:-1:s1") || x.BlueprintName=="IceWall").OrderBy(x=>x.ID)){
                       if(e.BlueprintName=="IceWall"){var c=z.GetEntityCell(e);sb.Append($" ice={e.ID}@{c.X},{c.Y}/{e.GetPart<LifespanPart>()?.TurnsRemaining}");}
                       else sb.Append($" {e.ID}={pos(e)}");
                    }
                    for(int y=8;y<=16;y++)for(int x=36;x<=44;x++){
                       var wet=z.TileState.CoatingTurns(x,y,"Water");if(wet>0)sb.Append($" wet={x},{y}/{wet}");
                    }
                    File.AppendAllText(Path.Combine(_dir,"wall.txt"),sb.ToString()+"\n");
                }

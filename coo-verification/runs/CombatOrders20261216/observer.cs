                else if (p[0]=="orders-setup") {
                    var z=_input.CurrentZone;var hero=_input.PlayerEntity;
                    if(_input.TurnManager.TickCount!=2260 || z.GetEntityCell(hero)!=z.GetCell(37,9) || !z.GetCell(37,8).Objects.Any(e=>e.ID=="10070"))throw new Exception("not earned scribe");
                    var skills = hero.GetPart<CavesOfOoo.Skills.SkillsPart>();var book=hero.GetPart<ActivatedAbilitiesPart>();
                    var ego=hero.GetStat("Ego");ego.Max=System.Math.Max(ego.Max,40);ego.BaseValue=40;
                    int slot=3;
                    foreach(var skill in new CavesOfOoo.Skills.BaseSkillPart[]{new CavesOfOoo.Skills.Persuasion_Recruit(),new CavesOfOoo.Skills.Galvanism_ArcBolt()}){
                        if(!skills.AddSkill(skill,source:"test"))throw new Exception(skill.Name);
                        book.AssignAbilityToSlot(skill.ActivatedAbilityID,slot++);
                    }
                }
                else if (p[0]=="arrival" || p[0]=="withdraw") {
                    var z=_input.CurrentZone;var tm=_input.TurnManager;
                    int x=int.Parse(p[1]),y=int.Parse(p[2]);
                    if (p[0]=="arrival"){
                        var snake=_input.EntityFactory.CreateEntity("SariSnake");
                        if(!z.CanPlaceFootprint(snake,x,y)|| !z.AddEntity(snake,x,y))throw new Exception("no room");
                        if(!tm.IsRegistered(snake))tm.AddEntity(snake);
                        snake.GetPart<BrainPart>().CurrentZone=z;
                        if(p.Length>=4)snake.GetPart<BrainPart>().PushGoal(new WaitGoal(int.Parse(p[3])));
                    }else{
                        var snake=z.GetAllEntities().Single(e=>e.BlueprintName=="SariSnake" && z.GetEntityCell(e).X>=34 && z.GetEntityCell(e).X<=43 && z.GetEntityCell(e).Y<=12);
                        if(!z.CanPlaceFootprint(snake,x,y)|| !z.MoveEntity(snake,x,y)) throw new Exception("cannot retreat");
                    }
                    _input.ZoneRenderer.MarkDirty();
                }
                else if (p[0]=="read-order"){
                    var z=_input.CurrentZone;var h=_input.PlayerEntity;
                    string pos(Entity a){var c=z.GetEntityCell(a);return $"{c.X},{c.Y}/{a.GetStatValue("Hitpoints")}";}
                    var sb=new StringBuilder($"{_input.TurnManager.TickCount} player={pos(h)}");
                    foreach(var a in z.GetAllEntities().Where(e=>e.ID=="10070" || e.BlueprintName=="SariSnake" && z.GetEntityCell(e).X>=33 && z.GetEntityCell(e).X<=47 && z.GetEntityCell(e).Y<=15).OrderBy(e=>e.ID)) {
                       var br=a.GetPart<BrainPart>();var k=br.FindGoal<KillGoal>();
                       sb.Append($" {a.ID}={pos(a)} link={br.PartyLeader==h} recruited={a.GetEffect<RecruitedEffect>()?.Recruiter==h} stay={CompanionOrders.IsStaying(a)} top={br.PeekGoal()?.GetType().Name} target={k?.Target?.ID} search={k?.Searching} tm={_input.TurnManager.IsRegistered(a)}");
                    }
                    File.AppendAllText(Path.Combine(_dir,"order.txt"),sb.ToString()+"\n");
                }

                else if (p[0] == "rescue") {
                    var z=_input.CurrentZone;var hero=_input.PlayerEntity;var tm=_input.TurnManager;
                    var target=z.GetCell(37,8).Objects.Single(e=>e.ID=="10070");
                    if(tm.TickCount!=2260 || z.GetEntityCell(hero)!=z.GetCell(37,9) || target.GetStatValue("Hitpoints")!=13)throw new Exception("not at the earned scribe");
                    var pack=hero.GetPart<InventoryPart>();
                    var vessel=pack.Objects.Single(a=>a.ID=="9873").GetPart<LiquidVesselPart>();
                    if(vessel.Volume!=0)throw new Exception("flask in use");
                    if(!p.Contains("dry")){vessel.Volume=3;vessel.LiquidId="water";}
                    if(p.Contains("clay"))pack.AddObject(_input.EntityFactory.CreateEntity("FireClay"));
                    if(p.Contains("second")){
                        var skin=_input.EntityFactory.CreateEntity("Waterskin");skin.GetPart<WaterskinPart>().Charges=2;pack.AddObject(skin);
                    }
                    if(!p.Contains("town") && !target.GetPart<BrainPart>().SetPartyLeader(hero))throw new Exception("no party");
                    target.GetPart<BrainPart>().PushGoal(new WaitGoal(6));
                    var crop=_input.EntityFactory.CreateEntity("EmberwheatCrop");
                    if(!z.AddEntity(crop,36,9))throw new Exception("no room for bed");
                    if(p.Contains("pool") && !z.AddEntity(_input.EntityFactory.CreateEntity("WaterPuddle"),38,9))throw new Exception("no room for puddle");
                    var recipient=p.Contains("self")?hero:target;
                    if(!p.Contains("quiet") && !recipient.ApplyEffect(new BurningEffect(.65f,null,new System.Random(321)),null,z))throw new Exception("fire rejected");
                    _input.ZoneRenderer.MarkDirty();
                }
                else if(p[0]=="read-fire"){
                    var z=_input.CurrentZone;var hero=_input.PlayerEntity;var tm=_input.TurnManager;
                    var target=z.GetAllEntities().Single(e=>e.ID=="10070");
                    var crop=z.GetAllEntities().Single(c=>c.BlueprintName=="EmberwheatCrop" && z.GetEntityCell(c)==z.GetCell(36,9)).GetPart<CropPart>();
                    var pack=hero.GetPart<InventoryPart>();
                    string fb(Entity t){
                        var c=z.GetEntityCell(t);var burn=t.GetEffect<BurningEffect>();var wet=t.GetEffect<WetEffect>();var temp=t.GetPart<ThermalPart>();
                        return $"{c.X},{c.Y}/{t.GetStatValue("Hitpoints")}/burn={burn?.Intensity}/{burn?.Duration}/wet={wet?.Moisture}/temperature={temp?.Temperature}/coated={t.HasEffect<LiquidCoveredEffect>()}";
                    }
                    string liquids=string.Join(",",pack.Objects.Where(i=>i.HasPart<LiquidVesselPart>()).Select(i=>i.ID+"="+i.GetPart<LiquidVesselPart>().LiquidId+i.GetPart<LiquidVesselPart>().Volume));
                    var rain=hero.GetPart<ActivatedAbilitiesPart>()?.GetAbilityBySlot(2);
                    var ground=string.Join(",",new[]{z.GetCell(37,8),z.GetCell(38,9)}.SelectMany(c=>c.Objects.Where(i=>i.HasPart<LiquidPoolPart>()).Select(i=>c.X+"="+i.GetPart<LiquidPoolPart>().LiquidId+i.GetPart<LiquidPoolPart>().Volume)));
                    var s=$"{tm.TickCount} hero={fb(hero)} target={fb(target)} friend={BrainPart.ArePartyAligned(hero,target)} water={liquids} skin={pack.Objects.FirstOrDefault(x=>x.HasPart<WaterskinPart>())?.GetPart<WaterskinPart>().Charges} clay={pack.Objects.Any(i=>i.BlueprintName=="FireClay")} bed={crop.MoistureTicks} rain={rain?.CooldownRemaining} pools={ground}";
                    File.AppendAllText(Path.Combine(_dir,"fire.txt"),s+"\n");
                }

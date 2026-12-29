from pathlib import Path
p=Path('PlayHarnessKeyDriver.cs')
s=Path('before-driver.cs').read_text()
s=s.replace('evt.ID!="BeforeApplyEffect" || !(evt.GetParameter<Effect>("Effect") is BerserkEffect);','!Enabled || evt.ID!="BeforeApplyEffect" || !(evt.GetParameter<Effect>("Effect") is BerserkEffect or HibernatingEffect or HearthAuraEffect);\n        public bool Enabled = true;')
s=s.replace('var sk=new CavesOfOoo.Skills.Axe_Berserk();','''CavesOfOoo.Skills.BaseSkillPart sk=mode switch {
                            "hibernate"=>new CavesOfOoo.Skills.Cryomancy_Hibernate(),
                            "warm"=>new CavesOfOoo.Skills.Pyromancy_Hearthwarm(),
                            _=>new CavesOfOoo.Skills.Axe_Berserk()
                        };''').replace('if(mode!="missing"){','if(mode!="missing" && mode!="hibernate" && mode!="warm"){').replace('if(mode=="veto")h.AddPart','if(mode=="veto"||mode=="hibernate"||mode=="warm")h.AddPart')
s=s.replace('                else if(p[0]=="frenzy-read"){','''                else if(p[0]=="allow-buff"){
                    _input.PlayerEntity.GetPart<TrialRefusal>().Enabled=false;
                }
                else if(p[0]=="frenzy-read"){''')
s=s.replace('x=>x.Command=="CommandAxeBerserk"','x=>x.Command=="CommandAxeBerserk"||x.Command=="CommandHibernate"||x.Command=="CommandHearthwarm"')
s=s.replace('if(effect!=null)sb.Append', '''if(a.HasEffect<HibernatingEffect>())sb.Append($" Hibernate={a.GetEffect<HibernatingEffect>().Duration}");
                        if(a.HasEffect<HearthAuraEffect>())sb.Append($" Warm={a.GetEffect<HearthAuraEffect>().Duration}");
                        if(effect!=null)sb.Append''').replace('=="Glacial Wall"', '=="Berserk!"')
p.write_text(s)

from pathlib import Path
d=Path(__file__).parent
s=(d.parent/'CombatFrenzy20261216/PlayHarnessKeyDriver.cs').read_text()
s=s.replace('TrialBerserkRefusal','TrialRendRefusal').replace('BerserkEffect or HibernatingEffect or HearthAuraEffect','ShatterArmorEffect').replace('Axe_Berserk','Axe_RendArmor').replace('CommandAxeBerserk','CommandRendArmor').replace('a.GetEffect<BerserkEffect>()','a.GetEffect<ShatterArmorEffect>()').replace('e.ID=="12619"', 'e.BlueprintName=="SariSnake"').replace('str={a.GetStatValue("Strength")} dv={CombatSystem.GetDV(a)} raw={a.GetStatValue("DV")}', 'av={CombatSystem.GetAV(a)} stacks={effect?.StackCount}').replace('=="Berserk!"','=="Rend Armor"')
s=s.replace('if(mode=="veto"||mode=="hibernate"||mode=="warm")h.AddPart(new TrialRefusal());','''var t=z.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake");
                        if(mode=="veto")t.AddPart(new TrialRefusal());
                        if(mode=="low"||mode=="high"||mode=="stack"||mode=="veto"){
                            if(t.GetPart<ArmorPart>()==null)t.AddPart(new ArmorPart());
                            t.GetPart<ArmorPart>().AV=mode=="low"?2:9;
                        }
                        if(mode=="stack")t.ApplyEffect(new ShatterArmorEffect(4),h,z);''')
s=s.replace('_input.PlayerEntity.GetPart<TrialRefusal>().Enabled=false;', '_input.CurrentZone.GetCell(40,11).Objects.Single(e=>e.BlueprintName=="SariSnake").GetPart<TrialRefusal>().Enabled=false;')
s=s.replace('if (player != null && zone != null)\n            {\n                // A text','if (player != null && zone != null && zone.GetEntityCell(player) != null)\n            {\n                // A text')
s=s.replace('frenzy','rend')
(d/'PlayHarnessKeyDriver.cs').write_text(s)

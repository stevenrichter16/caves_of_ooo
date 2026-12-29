from relief import *
def textof(name,frame,suffix='txt'):
 return (r/name/(frame+'.'+suffix)).read_text().strip()
def obs(mode,frame):
 return textof('proof-'+mode,frame,'obs')
def log(mode,frame='report'):
 return [x[5:] for x in textof('proof-'+mode,frame).splitlines() if x.startswith("log: ")]
def bag(src,owner='2699'):
 a=read(r/src); f=a['field_ref']
 p=next(k for k,(i,bp,b) in a['entries'].items() if i==owner)
 return sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p)
def carried(mode,owner='2699'):
 return bag('proof-'+mode+'-saved',owner)
def check(mode,t):
 w='proof-'+mode
 left=obs(mode,t)
 right=obs(mode+'-check','resume')
 assert left==right,(mode,left,right)
 for owner in (['2699','19790'] if 'MarlbackPatchbearer' in left else ['2699']):
  assert carried(mode,owner)==bag(w+'-resaved',owner),mode
 print('Fresh Continue and pack comparison',mode,left[:58])
def verify():
 prev=textof('before-step','report')
 assert prev.count('log: You are no longer confused')==2
 assert textof('before-step','report','obs')==re.sub(r'\[Player [^]]+\] ', '', obs('step','report'))
 assert bag('before-step-saved')==carried('step')
 assert obs('back','west')==obs('back','canceled')==obs('step','west')==obs('wait','west')
 assert obs('step','west').startswith('3840 2699@38,12/29:agi20:dv8:raw-2:cf3:')
 assert obs('step','report').startswith('3850 2699@38,12/29:agi22:dv11:raw0:cf:')
 assert obs('cloud','fresh').startswith('3860 2699@38,12/29:agi20:dv8:raw-2:cf4:')
 assert obs('wait','clear').startswith('3880 2699@34,12/29:agi22:dv11:raw0:cf:')
 for m in ['step','stay','back']:
  assert textof('proof-'+m,'used').startswith('input=InventoryOpen')
  assert [l for l in log(m) if 'no longer confused' in l or 'absentmint' in l]==['You are no longer confused.','You apply absentmint leaf.']
 assert log('wait','clear').count('You are no longer confused.')==1
 assert stats(textof('proof-cloud','fresh'))==['You are confused!','You are no longer confused.','You apply absentmint leaf.','You are confused!']
 init=bag('../CombatConfusion20261216/new-leaf-save')
 assert init==carried('wait') and len(init)==7
 assert [i for i in init if i[1]!='AbsentmintLeaf']==carried('step')==carried('stay')==carried('back') and len(carried('step'))==6
 assert carried('cloud')==[i for i in carried('step') if i[1]!='MurmurpodBladder']
 for m in ['panacea','antidote','healthy']:
  obslog=log(m)
  assert obslog.count('Returned to pack: tonic flask.')==1
  assert len([i for i in carried(m) if i[1:] == ('TonicFlask',1,0)])==1
  assert [i for i in carried(m) if i[1]!='TonicFlask']==carried('cloud')
  if m!='healthy':
   assert 'StoneskinEffect]' in obs(m,'report')
   assert [l for l in obslog if 'recover' in l or 'no longer' in l]==['You are no longer poisoned.', 'You recover from gas poisoning.']+(['You are no longer charred.'] if m=='panacea' else [])
  else:
   assert [l for l in obslog if 'antidote' in l or 'poison' in l or 'cured' in l or 'recover' in l]==['You drink antidote.']
 assert 'Player 2 ' in obs('water','first') and 'ParchedEffect' not in obs('water','report')
 assert [l for l in log('water') if 'thirst' in l or 'no longer parched' in l]==['The water relieves your thirst.']
 assert carried('open')==carried('cover')==carried('cloud')
 assert carried('open','19790')==[('19794','Antidote',1,None),('19795','TonicFlask',1,0)]
 assert carried('cover','19790')==[('19793','HealingTonic',1,None),('19794','Antidote',1,None)]
 assert log('open','again')[-2:]==['marlback patchbearer heals 16 HP.', 'marlback patchbearer drinks healing tonic.']
 assert not any('patchbearer' in l or 'Returned' in l for l in log('cover','again'))
 for m,t in [('step','report'),('wait','clear'),('cloud','fresh'),('panacea','report'),('open','again'),('cover','again'),('water','report')]:check(m,t)
 print('All seven saved outcomes confirmed.')
if __name__=='__main__':verify()

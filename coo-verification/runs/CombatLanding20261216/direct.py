from reply import *
src='../CombatAim20261216/proof-after'
def one(i):
 w='direct-'+str(i)
 with session(w,src) as j:
  pre=state(j);(r/w/'initial.txt').write_text(pre)
  assert 'actor: sari-snake at 60,10 HP 1/14' in pre and 'tick=3620 hp=17' in pre
  menu=act(w,'padmod RightShoulder','list')
  opt=re.search(r'(\d+)=Throw liquid flask',menu);assert opt
  aim=act(w,'pad DpadDown;wait .19;'*int(opt[1])+'pad South;wait .26;pad DpadDown;wait .21;pad DpadRight','aim',True)
  assert 'cursor=ThrowTarget 60,10' in aim and 'southeast | HP 1/14' in aim and 'First contact: sari-snake' in aim
  assert place(pre)==place(aim) and packline(aim)==packline(pre)
  b=act(w,'watch;pad South;wait 1.13','end')
  print('shot',w,mode(b),watch(b),brief(b)[-10:],flush=True)
  assert mode(b)=='Normal' and 'tick=3630' in b
  capture_scene(w,'impact');n.archive(w,w+'-save')
 back(w)
 a=brief(b);hit='You throw liquid flask at sari-snake (southeast) for 1 damage!'
 if hit not in a:return False
 death='sari-snake (southeast) is killed by you!'
 for text in [b,(r/(w+'-again')/'continued.txt').read_text()]:
  lines=brief(text)
  if hit in lines:
   assert lines.count(hit)==1 and lines.index(hit)<lines.index(death,lines.index(hit))<lines.index('You gain 21 XP.',lines.index(hit))
  assert 'actor: sari-snake at 60,10 ' not in text
 for suffix in ['-save','-again-save']:
  x=read(r/(w+suffix));f=x['field_ref']
  assert any(i=='9873' and x['cells'].get(key)==(60,10) and f(body,'Volume')==11 for key,(i,bp,body) in x['entries'].items())
 return True
if __name__=='__main__':
 for i in range(1,4):
  if one(i):break
 with session('read-counter','fresh-point-save') as j:
  b=state(j);n.step(j,'rep 7 Equals;wait .28');c=state(j)
  assert place(b)==place(c) and packline(b)==packline(c)
  capture_scene(j,'history')

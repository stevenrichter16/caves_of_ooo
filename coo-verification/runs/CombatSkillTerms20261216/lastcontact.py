from reply import *
low='../CombatDamage20261216/low-foe-after1'
def toss(index):
 w='last'+str(index)
 with session(w,low) as j:
  before=state(w)
  assert 'actor: sari-snake at 55,16 HP 1/14' in before and 'tick=3720 hp=16' in before
  (r/w/'initial.txt').write_text(before)
  menu=act(w,'padmod RightShoulder','list')
  assert mode(menu)=='ControllerMenu'
  opt=re.search(r'(\d+)=Throw liquid flask',menu)
  assert opt,menu[:300]
  cmd='pad DpadDown;wait .19;'*int(opt[1])+'pad South;wait .26;pad DpadUp;wait .21;pad DpadRight'
  aim=act(w,cmd,'aim',True)
  assert 'cursor=ThrowTarget 55,16' in aim and 'northeast | HP 1/14' in aim and 'liquid flask' in aim.split('aim=')[0],aim[:400]
  assert place(before)==place(aim) and packline(aim)==packline(before)
  b=act(w,'watch;pad South;wait 1.16','end')
  print('lethal',w,watch(b),brief(b)[-10:],flush=True)
  assert mode(b)=='Normal' and 'tick=3730' in b
  capture_scene(w,'impact')
  n.archive(w,w+'-save')
 back(w)
 withfile=(r/(w+'-again')/'continued.txt').read_text()
 a=brief(b);hit='You throw liquid flask at sari-snake for 1 damage!'
 if hit not in a:return False
 death='sari-snake is killed by you!'
 assert a.index(hit)<a.index(death,a.index(hit))<a.index('You gain 21 XP.',a.index(hit))
 for text in [b,withfile]:
  lines=brief(text);assert lines.count(hit)==1 and lines[lines.index(hit):].count('You gain 21 XP.')==1
  assert 'actor: sari-snake' not in text
 for suffix in ['-save','-again-save']:
  x=read(r/(w+suffix));f=x['field_ref']
  print('landed',suffix,[(key,i,bp,f(body,'Volume'),x['cells'].get(key)) for key,(i,bp,body) in x['entries'].items() if i=='9873'],flush=True)
  assert any(i=='9873' and x['cells'].get(key)==(55,16) for key,(i,bp,body) in x['entries'].items())
 return True
if __name__=='__main__':
 first=int(sys.argv[1])
 for trial in range(first,first+3):
  if toss(trial): break

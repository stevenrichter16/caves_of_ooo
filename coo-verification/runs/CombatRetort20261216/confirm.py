from pathlib import Path
import sys,json
p=Path(__file__).parent
def get(w,name): return (p/w/name).read_text()
for t,cond in [('mix','bleeding'),('manager','bleeding'),('clear',None),('acid','corrosion'),('roots','hobbling'),('stun','the stun')]:
 w='try-'+t
 if not (p/w/'use.roll').exists() and not 'final' in sys.argv:continue
 begin=get(w,'initial.roll')
 detail=get(w,'before.labels.txt')
 assert begin==get(w,'before.roll')==get(w,'before-menu.roll')
 assert ('Would clear '+cond+'.' if cond else 'Nothing to clear. No turn or cooldown spent.') in detail,detail
 z=get(w,'use.txt');stop=get(w,'use.roll');a=get(w,'initial.txt')
 assert 'input=Normal' in z
 assert a.splitlines()[1].split(' tick=')[0]==z.splitlines()[1].split(' tick=')[0]
 if cond:
  assert 'cd=59' in stop and int(stop.split()[0])-int(begin.split()[0])==10, (begin,stop)
  line='log: Evasive Roll cleared '+cond+'.'
  assert z.count(line)==1, (w,line)
  if t in ['mix','manager']:
   assert 'Would clear bleeding.' in get(w,'before-menu.labels.txt')
   assert 'acidic=-1,hobbled=8,poisoned=5' in stop
   if t=='mix':
    assert 'Would clear bleeding.' in get(w,'bar.txt')
    seq=z.split(line)[1]
    assert seq.index('sari-snake (southeast) hits')<seq.index('You are bleeding!')<seq.index('bleed damage.')
    assert 'bleeding=-1' in stop
   if t=='manager':assert 'bleeding=-1' not in stop
 else:
  assert 'You have nothing to roll free of.' in z and stop == begin and 'cd=0' in stop
 print(t,stop.strip(),flush=True)
 if t in ('mix','manager','acid'):
  assert stop==get(w,'repeat.roll') and 'on cooldown (59 turns remaining)' in get(w,'repeat.txt')
 if 'final' in sys.argv:
  v='reload-'+t
  assert (p/v/'matched').exists()
  assert get(v,'attempt.roll')==get(v,'loaded.roll')==stop
  assert ('on cooldown (59 turns remaining)' if cond else 'You have nothing to roll free of.') in get(v,'attempt.txt')
if 'final' in sys.argv:
 save=json.loads((p/'direction-save-compatibility.json').read_text());print(save['tick'],save['hp'],save['drams'],len(save['inventory']), save['tempered'])

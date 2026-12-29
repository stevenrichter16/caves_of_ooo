from playf import *
import hashlib
final='proof' in sys.argv
def obs(w,t,ext='obs'):
 return (r/w/(t+'.'+ext)).read_text().strip()
def text(w,t):return obs(w,t,'txt')
def line(w,t):
 return obs(w,t).split(' 12619@')[0]
def bag(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 return sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume'),f(b,'Equipped')==p) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p or f(b,'Equipped')==p)
def equal(a,b):
 assert a==b,(a,b)
def saved(src,stage,target,arc):
 equal(obs(src,stage),obs(target,'resume'))
 result=bag(arc)
 assert result
 equal(result,bag(target+('-saved' if target.endswith('check') else '-end')))
 print(arc,'loaded with',len(result),'held entries, stats, location, party, timers and observed actors matched.')
def timeline(w,used,reload=False):
 for i,t in enumerate(('commit','wait','turn1','turn2','turn3','turn4','turn5')):
  if reload and i==0:continue
  if reload and i==1:t='resume'
  o=line(w,t);active=used and i<5
  assert o.startswith(str(2290+10*i)+' 2699@'+('37,9' if i<2 else '38,10')+' hp=40 '),o
  assert '10070@38,9 hp=13 ' in o and 'friend=True stay=True' in o,o
  assert ('str=21 dv=9 raw=-2 ' if active else 'str=16 dv=11 raw=0 ') in o,o
  assert ('cd='+str(99-i if used else 0)+' active='+(str(5-i) if active else '')+' seen=True') in o,o
  if active:assert '+5 Strength, -2 dodge. No forced attacks.' in o,o
  if t=='turn4' and used and w.startswith('proof'):
   assert text(w,t).count('log: You calm from the frenzy.')==1
 contacts=r/w/'contacts.txt'
 assert not contacts.exists() or '2699 you' not in contacts.read_text()
 if used and not reload:
  equal(obs(w,'commit'),obs(w,'look'));equal(obs(w,'commit'),obs(w,'retry'))
  assert 'Berserk! is on cooldown (99 turns remaining).' in text(w,'retry')
  assert 'Berserk for 5 turns. +5 Strength, | -2 dodge. No forced attacks.' in text(w,'look')
 print(w,'passed timed comparison and companion check')
assert 'lashing out at anything | near' in text('before-normal','look')
assert 'cd=99 active= seen=True' in obs('before-veto','commit') and obs('before-veto','commit').startswith('2290')
assert 'You calms from the frenzy.' in text('prior-restore','turn4')
assert text('before-npc-wall','npc2').count('frenzy')==2
s='proof-' if final else 'after-'
equal(obs(s+'normal','ready'),obs(s+'wait','ready'))
for v in ['normal','wait']:timeline(s+v,v=='normal')
timeline('after-other',True)
for mode,step in [('mouse','click'),('pad','press')]:equal(line('after-'+mode,step),line(s+'normal','commit'))
equal(obs('after-missing','ready'),obs('after-missing','commit'))
assert 'Equip an axe to use Berserk.' in text('after-missing','commit')
for mode,name,proof in [('veto','Berserk','cd=99 active=5'),('hibernate','Hibernate',' Hibernate='),('warm','Hearthwarm',' Warm=3')]:
 w=s+mode
 equal(obs(w,'ready'),obs(w,'declined'))
 assert text(w,'declined').count(name+' did not take effect. You can still act.')==1
 assert proof in obs(w,'retry')
 if mode=='warm':
  equal(obs(w,'ready'),obs(w,'cancel'))
  if final:assert 'You kindle a gentle hearth aura.' in text(w,'retry')
 print(name,obs(w,'declined')[:4],'declined at no cost, took effect on immediate retry',obs(w,'retry')[:4])
for mode in ['open','wall']:
 w=s+'npc-'+mode
 assert 'str=29 dv=7 raw=-2 cd=0 active=1 seen='+str(mode=='open') in obs(w,'applied')
 assert 'str=24 dv=9 raw=0 cd=0 active= seen='+str(mode=='open') in obs(w,'npc2')
 for msg in ('enters a blood frenzy!','calms from the frenzy.'):
  equal(text(w,'npc2').count(msg),int(mode=='open'))
assert 'str=29 dv=7 raw=-2 cd=99 active=5' in obs(s+'npc-close','npc2')
assert '19790 marlback breacher' in (r/(s+'npc-close')/'contacts.txt').read_text()
print('Observed / hidden pair and independent AI activation passed')
for old,new in [('before-normal','proof-earlier' if final else 'from-before-normal'),(s+'normal','proof-restore' if final else 'from-after-normal')]:
 saved(old if old!='before-normal' else s+'normal','wait',new,old+'-saved')
 timeline(new,True,True)
for v in (['normal'] if final else ['normal','wait']):saved(s+v,'turn5','proof-expiry-check' if final else v+'-end-check',s+v+'-end')
for v in ['npc-close','npc-wall']:saved(s+v,'npc3','proof-'+v+'-check' if final else v+'-saved-check',s+v+'-saved')
if final:
 equal(json.loads((r/'proof-traveler-save-compatibility.json').read_text()),json.loads((r/'live-traveler-save-compatibility.json').read_text()))
print('Verified')

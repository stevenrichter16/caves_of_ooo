from field import *
import time
def start(w,src):
 n.cmd(r/'play.py','start',w,src)
 n.step(w,'wait 0.9;tap C;wait 1.3')
 expected=json.loads(next((r/src).glob('*/Quick.json')).read_text())
 actual=state(w)
 if 'zone='+expected['ActiveZoneID']+' ' not in actual or 'tick='+str(expected['Turn'])+' ' not in actual:
  n.step(w,'quit')
  raise RuntimeError('Wrong private Continue: '+str(expected['Turn'])+' / '+actual[:140])
def remember(w,src):
 start(w,src);a=read(n.cur)
 d=approach(w,entities(a,'FoundingPlaqueTender')[0][0]);rows=n.chat(w,d,'wall')
 assert 'your chip' in ' '.join(rows) and 'Bring one' not in ' '.join(rows) and 'Place one' not in ' '.join(rows),rows
 capture(w,'tender-remembers');n.step(w,'tap Escape;wait 0.22')
 d=approach(w,entities(a,'FoundingListener')[0][0]);rows=n.chat(w,d,'listener')
 rows=n.choose(w,rows,'How may I be trusted','listener-trust');assert 'You stayed' in ' '.join(rows),rows
 n.step(w,'tap Escape;wait 0.25');n.archive(w,'listener-after-continue');n.step(w,'quit')
def itinerary():
 w='directions';start(w,'../SumpholdPeatCounter20261214/quiet-doorstep')
 d=approach(w,'69310');rows=n.chat(w,d,'kelmra');rows=n.choose(w,rows,'Is something wrong','elder-lead');print(rows,flush=True)
 assert 'two atlas squares west of Cinderhold' in ' '.join(rows) and 'Neutral' in rows
 capture(w,'kelmra-gives-landmark');n.step(w,'tap Escape;wait 0.22;tap LeftShift Comma;wait 0.4;rep 10 A;rep 5 S;wait 0.3;tap C;tap Period;wait 0.3')
 rows=n.snap(w,'landmark');assert 'Cinderhold village' in ' '.join(rows),rows
 n.step(w,'tap Escape;wait 0.2;rep 2 A;tap C;tap Period;wait 0.25');rows=n.snap(w,'two-west');assert 'Grovelands' in ' '.join(rows),rows
 n.step(w,'tap Escape;wait 0.2;tap LeftShift Period;wait 0.8');assert 'zone=Overworld.4.6.0' in state(w),state(w)[:160]
 n.archive(w,'found-by-landmark');n.step(w,'quit')
def give():
 w='gift';start(w,'tender-doorstep')
 rows=n.chat(w,'Numpad7','before');assert 'Bring one' in ' '.join(rows) and 'Neutral' in rows
 rows=n.choose(w,rows,'Place one tepuibone','after')
 assert 'your chip' in ' '.join(rows) and 'Allied' in rows and 'Place one tepuibone' not in ' '.join(rows)
 n.step(w,'tap Escape;wait 0.25');a=snap_save(w,'gift-revised');assert not mineral(a);n.step(w,'quit')
if __name__=='__main__':itinerary();give();remember('remembered','gift-revised')

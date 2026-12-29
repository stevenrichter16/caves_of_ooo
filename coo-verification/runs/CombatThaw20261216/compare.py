from chase import *
from pathlib import Path
import json
def body(w,name):return (r/w/(name+'.txt')).read_text()
def signals(z):return [l for l in brief(z) if 'Copperstripe' in l]
def same(w,post='waited'):
 p=w+'-again';a=check(w+'-save');b=check(w+'-resaved');assert a==b
 before=body(w,post);after=body(p,'continued')
 assert snapshots(before)==snapshots(after)
 assert signals(before)==signals(after)
 if post!='east':
  def memory(s):return s.split(' PursuitLostSight=')[0]
  assert memory(body(w,'after').splitlines()[-1])==memory(body(p,'after').splitlines()[0]),(w,body(w,'after'),body(p,'after'))
 return a
def compare(t):
 v='prev-'+t;w='fixed-'+t
 initial=body(v,'scene')
 assert initial==body(w,'scene')
 baseline=body(v,'after').strip();final=body(w,'after').split(' noise=')[0]
 print(w,baseline==final,baseline,final,flush=True)
 assert baseline==final
 old=signals(body(v,'waited'));new=signals(body(w,'waited'));assert old
 if 'hidden' in t:assert not new,new
 else:assert new==old,new
 print(w,old,new)
 k=same(w)
 return dict(inventory=k,baseline=baseline,trial=initial,old=old,new=new)
if __name__=='__main__':
 receipt={}
 for q in ['lost-hidden','regain-hidden','regain-seen']:receipt[q]=compare(q)
 w='checked-beam';first=seen(body(w,'cross'));last=seen(body(w,'east'));print('Encounter',first,last)
 assert first==['marlback scrabbler loses sight of you.'] and last==first+['marlback scrabbler sees you again.']
 receipt[w]=same(w,'east')
 w='checked-sound';print('Sound',brief(body(w,'still'))[-2:]);assert any('can no longer hear you' in l for l in brief(body(w,'still')))
 receipt[w]=same(w,'step')
 (r/'comparisons.json').write_text(json.dumps(receipt,indent=2)+'\n')

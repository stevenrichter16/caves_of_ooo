from panel import *
import sys
def step(w,commands,tag):
 a=show(w,commands,tag)
 print(tag,a[-8:],flush=True)
 return '\n'.join(a)
P='TimberWallPanel'
D='HingedTimberDoor'
def purchase(w,case):
 launch(w,src)
 if case=='all':show(w,'leave-walls;budget 500 41')
 if case=='exact':show(w,'budget 500 9')
 rows=merchant(w,startAt=None)
 j=index(rows,'timber wall panel')
 door=index(rows,'hinged timber door')
 assert j==17 and door==14,(j,door,rows)
 mix=case=='barter'
 if case=='one':
  a=step(w,'rep 17 Down;tap Enter','poor')
  assert 'Short by 5' in a
  a=step(w,'tap Escape;tap Tab;tap Down;tap Enter;tap A','sell')
  assert '5 drams' in a
  a=step(w,'tap Y;wait .24;tap Tab;tap Enter','proof-budget')
  assert 'Buy 1 / 11 · 7 drams' in a and '66 lb carried' in a
  details=step(w,'tap F1','piece')
  assert 'Buy 1 of 11 from the merchant.' in details
  a=step(w,'tap Escape;cook-click Yes, confirm;wait .22','bought')
  assert 'drams=0' in state(w)
 elif case=='all':
  a=step(w,'tap D;rep 14 Down;tap Enter;tap Down;tap Enter;tap Down;tap Enter;tap Down;tap A;tap O','proof-all')
  assert '102 lb' in a and '348 drams.' in a and '11 × timber wall panel' in a and 'camp box' in a and 'Yes, confirm' in a
  a=step(w,'pad South;wait .35','bought')
  assert 'drams=152' in state(w)
 elif mix:
  k=index(rows,'camp bench',False)
  assert index(rows,'watering grimoire',False)==0 and index(rows,'emberwheat sheaf',False)==5
  a=step(w,'tap D;rep 14 Down;tap Enter;rep 3 Down;tap A;rep 4 Left;tap Tab;tap Enter;rep 5 Down;tap Enter;rep %d Down;tap Enter;tap O'%(k-5),'proof-mixed')
  assert '7 × timber wall panel' in a and 'camp bench' in a and 'Yes, confirm' in a
  a=step(w,'tap Y;wait .24','bought')
  assert 'drams=2' in state(w)
 else:
  a=step(w,'tap D;rep 14 Down;tap Enter;rep 3 Down;tap A;rep 3 Left;tap O','proof-over')
  assert '1 lb over the pack limit' in a and 'Edit offer' in a and 'Yes, confirm' not in a
  a=step(w,'tap Enter;tap Left','proof-marked')
  assert '7 lb marked' in a and '49 drams' in a and 'drams=500' in state(w)
  a=step(w,'tap F1','details')
  assert '7 of 11' in a
  a=step(w,'tap Escape;tap O','proof-gap')
  assert '7 × timber wall panel' in a and '1 × hinged timber door' in a and '70 drams.' in a and '74 lb' in a
  a=step(w,'tap Y;wait .25','bought')
  assert 'drams=430' in state(w)
 show(w,'tap Escape;wait .2');n.archive(w,w+'-paid');finish(w)
 return check(w,case)
def check(w,case):
 out=info(w+'-paid')
 me,seller=out['actor'],out['merchant']
 assert me[0]+seller[0]==(821 if case in ['all','exact'] else 323)
 assert not me[1]['TrailHutPlan']
 assert len(me[1][P])==(5 if case=='one' else 11) and len(seller[1][P])=={'one':10,'all':0,'barter':4,'exact':4}[case]
 assert len(me[1][D])==(0 if case=='one' else 1)
 assert len(me[1]['CampBox'])==len(me[1]['CampAwning'])==int(case=='all')
 assert len(set(me[1][P]+seller[1][P]))==(11 if case=='all' else 15)
 w2=w+'-return'
 launch(w2,w+'-paid')
 if case in ('all','exact'):
  rows=merchant(w2,startAt=None)
  offer=rows[:rows.index('Sell from your pack')]
  assert ('timber wall panel' in offer)==(case=='exact'),offer
  if case=='exact':assert offer[offer.index('timber wall panel')+1]=='×4'
  show(w2,'tap Escape;wait .2')
 n.archive(w2,w+'-continued');finish(w2)
 assert out==info(w+'-continued')
 print('OK',case,flush=True)
if __name__=='__main__':
 for c in sys.argv[1:]:purchase('verified-'+c,c)

from store import *
def inspectbuy():
 w='seed-buyer';src='../SillCivilianAid20261128/earlier-checkpoint'
 start(w,src)
 try:
  ident='10062';d=approach(w,ident);m=n.cm(w,d,'target')
  if not any(s.lower()=='chat' for s in m):
   n.pick(w,m,'everything here');m=n.snap(w,'people');n.pick(w,m,'farmer');m=n.snap(w,'contact')
  n.pick(w,m,'chat');n.step(w,'wait 1.0');m=n.dialog(w,'choices');n.pick(w,m,'Trade');n.step(w,'wait .2')
  rows=n.snap(w,'start-market');print(rows[:38],flush=True)
  name=rows[rows.index('Drams')+1];assert rows[rows.index('Drams')+2]=='×3',rows[:27]
  q=quote(w,name,False);print('initial',q[-13:],flush=True);n.step(w,'tap A;wait .15')
  q=n.snap(w,'all');print(q[-15:],flush=True)
  if not any('Max ' in t for t in q):
   n.step(w,'tap Escape;wait .1;tap Tab;wait .1')
   quote(w,'healing tonic');n.step(w,'tap Y;wait .2;tap Tab;wait .2');quote(w,name,False);n.step(w,'tap A;wait .1');q=n.snap(w,'after-funding');print('after selling one dose',q[-16:],flush=True)
  assert any('Max ' in t for t in q),q[-12:]
  n.step(w,'tap M;wait .2');q=n.snap(w,'can-buy');print(q[-15:],flush=True);capture(w,'selected-seeds')
  n.step(w,'tap Y;wait .2');q=n.snap(w,'bought');print(q[-12:],flush=True);assert any('Last trade' in t and 'Bought' in t for t in q),q[-14:]
  game(w);n.archive(w,'paid-for-seeds')
 finally:n.step(w,'quit')
if __name__=='__main__':inspectbuy()

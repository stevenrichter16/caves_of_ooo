from baseline import *
ostrel='52942'
def shop(w,merchant=ostrel):
 d=approach(w,merchant);m=n.cm(w,d,'tile')
 if 'chat' not in m:
  n.pick(w,m,'everything here');m=n.snap(w,'occupants');n.pick(w,m,'Ostrel' if merchant==ostrel else 'merchant');m=n.snap(w,'contact')
 n.pick(w,m,'chat');n.step(w,'wait 1.2');m=n.dialog(w,'choices');n.pick(w,m,'Trade');n.step(w,'wait .28;tap Tab;wait .15')
def quote(w,name,sell=True):
 n.step(w,'rep 35 Up;wait .1')
 origin=0
 for page in range(4):
  a=n.snap(w,'stock-'+str(page));j=a.index('Sell from your pack' if sell else 'Buy from merchant');i=a.index('Drams',j)+1
  rows=[]
  while i+2<len(a) and (a[i+1].startswith('×') or a[i+1]=='Special stock'):
   rows.append(a[i]);i+=4 if a[i+1]=='Special stock' else 3
  if name in rows:
   d=rows.index(name)
   if page==0:
    if d:n.step(w,f'rep {d} Down')
   else:
    # After a page the cursor is the last visible item. Step back to our row.
    delta=d-len(rows)+1
    if delta:n.step(w,f'rep {abs(delta)} Up')
   n.step(w,'tap Enter;wait .19');q=n.snap(w,'quote');assert name in q[-17:],(name,q[-19:]);return q
  n.step(w,'tap PageDown;wait .1')
 raise RuntimeError((name,rows))
def prep():
 w='prior-purse';start(w,'../StoredRemedies20261214/ostrel-18-drams')
 try:
  shop(w);q=quote(w,'fire tonic');print(q[-10:],flush=True);n.step(w,'tap Y;wait .2');rows=n.snap(w,'paid');assert any('they hold 8' in t for t in rows);game(w);n.archive(w,'ostrel-eight')
 finally:n.step(w,'quit')
def attempt():
 w='prior-sap';start(w,'ostrel-eight')
 try:
  shop(w);q=quote(w,'bog sap');print(q[-15:],flush=True);n.step(w,'tap A;wait .15');rows=n.snap(w,'all-sap');print(rows[-16:],flush=True);capture(w,'unfunded-quote')
  n.step(w,'tap Y;wait .25');rows=n.snap(w,'after');print(rows[-14:],flush=True);capture(w,'refused');assert any('afford' in t.lower() for t in rows),rows[-14:]
  game(w);n.archive(w,'after-refusal')
 finally:n.step(w,'quit')
if __name__=='__main__':prep();attempt()

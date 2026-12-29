from browse import *
import sys as system
args=system.argv[1:]
w,kind,src=args
def food(s):
 a=read(r/s);f=a['field_ref'];p=a['pid'];entries=a['entries']
 def description(k,b):
  own=f(b,'InInventory') or 0
  return (f(b,'StackCount') or 1,'pack' if own==p else (entries[own][0] if own in entries else a['cells'].get(k)))
 return {i:description(k,b) for k,(i,bp,b) in entries.items() if bp=='DriedMeat' and (i=='2707' or f(b,'InInventory')==p)}
def menu(q,key):
 index=q.index(key);assert index>=1 and len(q[index-1])==1,q
 return q[index-1].upper()
def checkbits(s,end,whole):
 before=food(src);after=food(s);p0=read(r/src);p1=read(r/s)
 assert p1['metadata']['Turn']==p0['metadata']['Turn']+10, (p0['metadata']['Turn'],p1['metadata']['Turn'])
 print(end,'before',before,'after',after,'HP',p1['metadata']['HPSummary'], flush=True)
 if whole:assert after=={'2707':(2,'pack')},after
 else:
  assert after['2707']==(1,before['2707'][1]) and sum(1 for i,field in after.items() if field==(1,'pack') and i!='2707')==1,after
 return after
start(w,src)
try:
 if kind in ('whole','keyboard','pile','click','pad','c'):
  if kind=='c':
   q=n.cm(w,'Numpad5','underfoot')
   if 'take one' not in q:
    n.pick(w,q,'everything here');q=n.snap(w,'targets');n.pick(w,q,'dried meat');q=n.snap(w,'meat')
   capture(w,'choose-one-in-world')
   n.step(w,'tap '+menu(q,'take one')+';wait .20')
  else:
   if kind in ('click','pad'):
    d=approach(w,'18295');q=n.cm(w,d,'approach-crate')
    if not any(x.lower().startswith('open') for x in q):
     n.pick(w,q,'everything here');q=n.snap(w,'targets');n.pick(w,q,'crate');q=n.snap(w,'crate')
    n.pick(w,q,'open')
   else:n.step(w,'tap G;wait .16')
   if kind!='whole':
    q=n.snap(w,'before-one')
    if kind=='pad':n.step(w,'pad DpadDown;wait .15');q=n.snap(w,'controller-ready')
    if kind=='pile':n.step(w,'tap Down;wait .1');q=n.snap(w,'selected')
    print(kind,q,flush=True)
    assert any('Take one' in x for x in q),q
    capture(w,'take-one')
    n.step(w,{'click':'click-one','pad':'pad West','pile':'tap Digit1','keyboard':'tap Digit1'}[kind]+';wait .20')
  assert 'input=Normal\n' in state(w),state(w)[:950]
  n.archive(w,w+'-saved');checkbits(w+'-saved',kind,kind=='whole')
 elif kind=='resume':
  prev=food(src);n.archive(w,w+'-saved');assert prev==food(w+'-saved');print('Continued',prev,flush=True)
  pack(w);capture(w,'carried-piece');select(w,'dried meat');q=n.snap(w,'actions');print('Food actions',q,flush=True)
  n.cmd(r/'play.py','pick',w,'eat');game(w);n.archive(w,w+'-eaten');current=food(w+'-eaten')
  assert current=={'2707':prev['2707']},current
  print('Ate',current,read(r/(w+'-eaten'))['metadata']['HPSummary'],flush=True)
 elif kind=='cancel':
  n.step(w,'tap G;wait .15;tap Escape;wait .20');n.archive(w,w+'-saved')
  assert food(src)==food(w+'-saved') and read(r/src)['metadata']['Turn']==read(r/(w+'-saved'))['metadata']['Turn']
finally:n.step(w,'quit')

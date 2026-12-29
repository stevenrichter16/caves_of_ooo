from meal import *
def openchoices(w,label):
 rows=look(w,'Numpad9',label)
 assert rows.count('cook >>')==1 and sum(t.lower().startswith("cook ") for t in rows)==1,rows
 n.step(w,'rep 3 Down;wait 0.25');capture(w,label+'-ready')
 n.pick(w,rows,'cook >>');options=n.snap(w,label+'-foods');print('options',options,flush=True)
 assert 'lake perch' in options and 'hearthbulb' in options and 'x2' in options and 'x1' in options and '<< back' in options,options
 return options
def verify(w,food):
 src='earlier-near'
 before=check(src);start(w,src)
 try:
  opts=openchoices(w,'many');n.pick(w,opts,'<< back');assert 'cook >>' in n.snap(w,'back')
  game(w);n.archive(w,w+'-browsed');assert before==check(w+'-browsed')
  opts=openchoices(w,'again');n.pick(w,opts,food);watch(w);game(w);n.archive(w,w+'-cooked')
  after=check(w+'-cooked')
  assert after[0]==before[0]+10
  exp='lake perch x2' if food=='hearthbulb' else 'hearthbulb x1'
  a=look(w,'Numpad9','remaining');assert 'cook ['+exp+']' in a and 'cook >>' not in a
  n.step(w,'rep 3 Down;wait 0.2');capture(w,'only-one');game(w)
 finally:n.step(w,'quit')
def remaining(w,src,do=True):
 start(w,src)
 try:
  before=check(src)
  a=look(w,'Numpad9','one');assert 'cook [lake perch x2]' in a
  if do:
   n.pick(w,a,'cook [lake perch');watch(w);game(w);n.archive(w,w+'-both')
   after=check(w+'-both');assert after[0]==before[0]+10 and any(bp=='RoastedLakePerch' and ct==2 for _,bp,ct in after[2])
   a=look(w,'Numpad9','none');assert not any(t.lower().startswith('cook ') for t in a)
  game(w)
 finally:n.step(w,'quit')
def keep(w,src):
 before=check(src);start(w,src)
 try:
  a=look(w,'Numpad9','back-again');assert not any(t.lower().startswith('cook ') for t in a)
  game(w);n.archive(w,w+'-saved');assert check(w+'-saved')==before
 finally:n.step(w,'quit')

from trial import *
def branch(w,bag):
 start(w,base)
 try:
  before=crop(base)
  if bag:
   pack(w);select(w,'sumpsieve seed')
   menu=itemopts(w);print('pack',menu)
   assert 'unavailable' in menu[0] and 'east' in menu[1]
   print('blocked',capturetext(w,'blocked')[-400:])
   n.step(w,'tap Enter;wait 0.24')
   print('tried',state(w)[:126]);game(w);n.archive(w,w+'-back');assert crop(w+'-back')==before
   pack(w);select(w,'sumpsieve seed');choose(w,'east');print('bed',capturetext(w,'east')[-389:])
   n.step(w,'tap Enter;wait 0.3')
  else:
   rows=n.cm(w,'D','east');print('bed',rows[:16]);n.pick(w,rows,'plant a seed');rows=n.snap(w,'seed')
   print('chooser',rows[:18]);assert 'sumpsieve seed' in rows and 'gladroot seed' in rows and 'emberwheat seed' in rows
   n.step(w,'rep 2 Down;wait 0.25');capturetext(w,'choices');n.pick(w,rows,'sumpsieve')
  print('paid',state(w)[:289]);game(w);n.archive(w,w+'-paid');after=crop(w+'-paid')
  assert after[0]==before[0]+10 and after[1]==before[1] and after[2]==before[2][:-1] and after[3]==[('23330','SumpsieveCrop',0)]
 finally:n.step(w,'quit')
 c=w+'-fresh';start(c,w+'-paid')
 try:
  n.archive(c,w+'-kept');assert crop(w+'-kept')==after
  menu=n.cm(c,'D','planted')
  print('planted',menu[:25])
  assert not any('plant a seed' in s for s in menu)
  n.pick(c,menu,'examine');print('continued',capturetext(c,'seedling')[:415]);game(c)
  pack(c);select(c,'emberwheat seed')
  print('legacy',itemopts(c));assert 'plant here' in itemopts(c) and not any('east' in s for s in itemopts(c))
  game(c)
 finally:n.step(c,'quit')
 return after
if __name__=='__main__':
 import sys
 label=sys.argv[1];a=branch(label+'-bag',True);b=branch(label+'-world',False);assert a==b;print('matched',a)

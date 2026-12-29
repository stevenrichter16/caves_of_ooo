from kitplay import *
wp='workroom plan'
def inv(w,what,tag):
 n.step(w,'tap I;wait .24')
 rows=n.snap(w,'pane-'+tag)
 if 'AVAILABLE GEAR' in rows:n.step(w,'tap Tab;wait .22')
 return show(w,'tap Slash;'+';'.join('tap '+x.upper() for x in what)+';tap Enter;tap Enter;wait .24',tag)
def counter(w,startAt=src,coins=True):
 launch(w,startAt)
 if coins:show(w,'budget 500 25')
 rows=merchant(w,startAt=None)
 if wp not in rows:print('missing workroom',rows[46:75]);return rows
 mark(w,rows,wp)
 return rows
def quick(w,tag,cmd,*words,shot=False):
 a=show(w,cmd,tag,shot)
 print(tag,' '.join(a[-8:])[:205])
 for word in words: assert word in '\n'.join(a),(word,a[-9:])
 return a
def saveclose(w,name):
 assert state(w).startswith('input=Normal'),state(w)[:257]
 n.archive(w,name)
 finish(w)
def facts(s):
 d=summary(s)
 for side in ('player','seller'):
  h=d[side]['held']
  print(s,side,d[side]['drams'], {bp:[i for i,x in h.items() if x[0]==bp] for bp in ('WorkroomPlan','CampBench','CampBox','HingedTimberDoor','TimberWallPanel')},flush=True)
def walkout(w,branch):
 launch(w,branch)
 t=show(w,'tap LeftShift Comma;wait .4');assert 'zone=WorldMap' in t,t[:144]
 t=show(w,'tap Numpad9;wait .2;tap D;wait .3;tap LeftShift Period;wait .7;pantry;scene arrival')
 assert 'zone=Overworld.12.9.0' in t,t[:174]
 n.archive(w,w+'-field')

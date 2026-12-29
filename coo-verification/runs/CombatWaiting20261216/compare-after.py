from rangeplay import *
import contextlib,io
def summary(s):
 with contextlib.redirect_stdout(io.StringIO()):values=proof(s)
 a=read(r/s)
 print(s,values[1:4],len(values[-1]),[(i,bp,a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items() if i in ['42305','74476']][:5])
 return values
with contextlib.redirect_stdout(io.StringIO()):base=proof('../CombatRange20261216/marsh-out')
for s,t in [('choice-command-archived',24417),('choice-controller-with',24427),('check-recovery-recovered',24427),('check-recovery-again-paid',24437),('check-grant-off',24417),('check-grant-on',24427)]:
 values=summary(s)
 assert values[1]==t and values[2]==base[2] and values[-1]==[e for e in base[-1] if not (s=="check-grant-on" and e[0]=="74476")],s
g=summary('choice-missing-ground')
print('on ground',set(base[-1])-set(g[-1]))

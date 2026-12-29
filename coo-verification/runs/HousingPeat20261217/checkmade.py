from kitplay import *
w='made'
show(w,'tap Y;wait .35;tap Escape;wait .28')
assert 'input=Normal' in state(w)
n.archive(w,'made-edited');finish(w)
launch('made-return','made-edited');n.archive('made-return','made-again');finish('made-return')
a=summary('made-edited')
assert a==summary('made-again')
for k in ['player','seller']:
 print(k,a[k]['drams'],{i:d for i,d in a[k]['held'].items() if d[0] in [P,B,T,'SalvagedTimber']})
assert a['player']['drams']==4 and a['seller']['drams']==319
assert a['player']['held']['17652']==(T,1) and a['player']['held']['17603']==('SalvagedTimber',1)
assert a['seller']['held']['17669']==a['seller']['held']['17655']==(B,1)
assert sum(bp==P for bp,q in a['player']['held'].values())==6

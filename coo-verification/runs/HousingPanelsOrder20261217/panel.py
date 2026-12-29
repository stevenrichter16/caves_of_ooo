from game import *
src='../HousingPlan20261217/shop'
def shelf(w,space=0,seed=src):
 launch(w,seed)
 if space: show(w,'budget 500 '+str(space))
 rows=merchant(w,startAt=None)
 print(rows[49:73])
 p=show(w,'tap PageDown;rep 3 Down','shelf')
 print(p[:15],p[50:73],p[-7:])
 return p
def info(seed):
 a=read(r/seed);me=a['pid'];p=next(k for k,(name,bp,b) in a['entries'].items() if k in a['cells'] and bp=='Provisioner')
 goods=('TimberWallPanel','HingedTimberDoor','CampAwning','CampBox','TrailHutPlan','GladrootSeed')
 own=lambda k,bp:[name for name,t,b in a['entries'].values() if t==bp and a['field_ref'](b,'InInventory')==k]
 report={}
 for label,i in [('actor',me),('merchant',p)]:
  report[label]=(a['field_ref'](a['entries'][i][2],'Drams'),{bp:own(i,bp) for bp in goods})
 print(seed,report,flush=True)
 return report
if __name__=='__main__':shelf('first')

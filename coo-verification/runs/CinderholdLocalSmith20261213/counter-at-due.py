from pathlib import Path
import sys,runpy,json
r=Path(__file__).resolve().parent
sys.argv=['','witness']
h=runpy.run_path(str(r/'counter-shift.py'))
t=h['t'];moss=h['moss'];ore=h['ore'];keys=h['keys'];read=h['read'];call=h['call'];start=h['start'];archive=h['archive']
assert (t/ore).exists() and not (t/moss).exists()
(t/ore).rename(r/'witness-ore-slot')
try:
 for j,src in enumerate(['prior-standing-before','prior-standing-due','prior-standing-reopened']):
  w='witness-'+str(j);start(w,r/src)
  snapshot={'before':read(r/src)};result=None
  for i in range(4):
   evidence=keys(w,'tap Period;wait 0.2;labels after-step-'+str(i))
   name=w+'-step-'+str(i);archive(w,name);v=read(r/name);snapshot[name]=v
   print(name,v['tick'],v['smithCell'],v['generation'],flush=True)
   if v['generation']:
    result=name;break
  keys(w,'quit')
  if result:
   w='witness-reload';start(w,r/result)
   archive(w,'witness-after-return');snapshot['after-return']=read(r/'witness-after-return')
   st=keys(w,'tap C;tap A;tap C;wait 2.3;tap C;wait 0.4;labels counter-stock')
   assert 'input=TradeOpen' in st and 'flame-quenched long sword' in st.lower(),st[:1500]
   keys(w,'tap Escape;wait 0.3');archive(w,'witness-after-store');snapshot['after-store']=read(r/'witness-after-store')
   keys(w,'quit');(r/'witness-proof.json').write_text(json.dumps(snapshot,indent=2)+'\n');break
finally:
 if (t/moss).exists():(t/moss).rename(r/'witness-moss-slot')
 (r/'witness-ore-slot').rename(t/ore)

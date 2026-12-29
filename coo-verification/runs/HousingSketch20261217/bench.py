from checkpoint import *
def show(w,name,actions=''):
 if actions: n.step(w,actions+';wait .3;pantry')
 ls=n.snap(w,name)
 text=state(w)
 (r/w/(name+'.txt')).write_text(text)
 print(name,oset(w),[o for o in ls if any(x in o.lower() for x in ('steam','turn','lb','pack','box','iron spike'))][:10],flush=True)
 return ls
def begin_tool(w,source='bench-full'):
 start(w,'../CampBoxWater20261216/'+source)
 n.step(w,'pantry')
 opts=n.cm(w,'A','start')
 print(opts[:28],flush=True)
 idx=next(i for i,x in enumerate(opts) if x.startswith("make steam condenser"))
 steps=sum(1 for x in opts[:idx] if len(x)==1)-1
 rows=show(w,'tool',f'rep {steps} Down')
 print([s for s in state(w).splitlines() if s.startswith('forge menu')][0][:370])
def finish(w,action,expect,name):
 rows=show(w,'paid',action)
 print([s for s in state(w).splitlines() if s.startswith("log:")][-6:],flush=True)
 t=(r/w/'pantry.txt').read_text().splitlines()[-1];print(t[-199:],flush=True)
 assert 'tick=4310' in oset(w) and 'SteamCondenser' in t.split('holds=')[1 if expect else 0] and 'IronSpike' not in t and t.count('FireClayx1')==1
 n.archive(w,name);n.step(w,'quit')

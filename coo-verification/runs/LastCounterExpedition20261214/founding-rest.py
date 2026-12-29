from counter import *
from stairs import take
w='plume';n.step('expedition','quit');start(w,'../StumpFoundingTrust20261214/listener-after-continue')
d=approach(w,'90392');n.step(w,'tap '+d+';wait 0.2');rows=n.cm(w,'Period','plume-menu');print(rows,flush=True)
term=next(l for l in rows if any(k in l.lower() for k in ('sleep','lie down','rest on')));n.pick(w,rows,term);log(w);close(w);a=snap_save(w,'rested-at-the-root');print(a['metadata']['HPSummary'],flush=True);assert a['metadata']['HPSummary'].startswith('43/')
take(w,True,'Overworld.4.6.1','upper');take(w,True,'Overworld.4.6.0','surface')
n.step(w,'tap LeftShift Comma;wait 0.4;rep 14 D;rep 12 S;wait 0.28;tap LeftShift Period;wait 0.85')
assert 'zone=Overworld.18.18.0' in state(w);a=snap_save(w,'post-healthy');who=entities(a,'SaccharineEnvoy')[0][0];d=approach(w,who);n.archive(w,'healthy-envoy');rows=n.chat(w,d,'envoy');rows=n.choose(w,rows,'something wrong','pitch');n.choose(w,rows,"I'll see to it",'agree');close(w)
n.step(w,'tap LeftShift Comma;wait 0.35;tap D;tap LeftShift Period;wait 0.95');a=snap_save(w,'healthy-east');print('ready',a['metadata']['HPSummary'],flush=True);log(w)

from replay import *
w='east-post'
start(w,'traveler-copy');n.step(w,'tap LeftShift Comma;wait 0.48;rep 2 D;rep 16 S;wait 0.32;tap C;tap Period;wait 0.32');rows=n.snap(w,'post');print(rows[:3],flush=True)
assert 'Last Counter' in ' '.join(rows)
n.step(w,'tap Escape;wait 0.25;tap LeftShift Period;wait 1.1')
a=snap_save(w,'last-post-arrival'); print('envoys',entities(a,'SaccharineEnvoy'),flush=True)
who=entities(a,'SaccharineEnvoy')[0][0];d=approach(w,who);a=snap_save(w,'envoy-doorstep')
rows=n.chat(w,d,'envoy');print(rows,flush=True)
for term in ('Is something wrong','What troubles this place'):
 if any(term in t for t in rows):
  rows=n.choose(w,rows,term,'third-retreat');print(rows,flush=True);break
n.step(w,'tap Escape;wait 0.25;quit')
